using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.ActionStage;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.FluxOperations;
using Core.Cameras;
using Core.Cameras.Solvers;
using Core.Data;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Player;
using Core.Sim.Systems;
using Core.Utils;
using UnityEngine;
using StageC = Core.Actors.ActionStage.ActionStageActorType.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using EPhase = Core.Actors.ActionStage.ActionStagePerformer.EPerformerPhase;
using EExit = Core.Actors.ActionStage.ActionStagePerformer.EExitReason;

namespace GGT.Recovery.States {
    // Core.Actors.ActionStage.ActionStageHelper: performer bookkeeping of an action stage (join / exit / detach,
    // potential performers being attracted, participant positions and the player camera), translated from native code.
    //
    // approx (whole file): where native reads a component collection through a module-level static getter
    // (PositionModule.Components, ActionMapModule.Components, ScheduleModule.Components, ...) the component's own
    // static `Components` field is used: the getters return that same object.
    public static class RestoredActionStageC {
        const string H = "Core.Actors.ActionStage.ActionStageHelper";

        static bool IsPlayer(int a_actorId) => a_actorId >= 1 && a_actorId <= 4;

        // Removes performers and potential performers whose actor no longer exists; when any was removed the stage may
        // end (one participant left) and loses its potential performers if no player is ready any more.
        [Restores(H, "ValidatePerformers")]
        public static bool ValidatePerformers(ref StageC a_stage) {
            bool changed = false;
            if (a_stage.Performers != null) {
                for (int i = a_stage.Performers.Count - 1; i >= 0; i--) {
                    ActionStagePerformer performer = a_stage.Performers[i];
                    if (SingletonManager<ActorManager>.Instance.HasActor(performer.ActorId, true)) continue;
                    a_stage.Performers.RemoveAt(i);
                    changed = true;
                }
            }
            if (a_stage.PotentialPerformers != null) {
                for (int i = a_stage.PotentialPerformers.Count - 1; i >= 0; i--) {
                    ActionStagePotentialPerformer potential = a_stage.PotentialPerformers[i];
                    if (SingletonManager<ActorManager>.Instance.HasActor(potential.ActorId, true)) continue;
                    a_stage.PotentialPerformers.RemoveAt(i);
                    changed = true;
                }
            }
            if (changed) {
                TryEndStage(ref a_stage);
                if (!HasActivePlayer(ref a_stage)) ClearPotentialPerformers(ref a_stage);
            }
            return changed;
        }

        // A player leaving the game is terminated out of the stage it is parented to.
        [Restores(H, "OnBootPlayer")]
        public static void OnBootPlayer(int a_playerId) {
            int parent = Actor.GetParentActor(a_playerId);
            if (parent == a_playerId) return;
            if (!StageC.Components.TryGet(parent, out StageC stageC)) return;
            if (!TryExitPerformer(ref stageC, a_playerId, EExit.TERMINATE)) return;
            DetachPerformer(ref stageC, a_playerId);
            stageC.Commit(true);
        }

        // Creates the stage actor at the agent's position (ActorManager.CreateActorWithPosition with a_sampleY, inlined
        // natively), optionally copies the agent's rotation and adds the agent as its first participant.
        [Restores(H, "SpawnStage")]
        public static void SpawnStage(int a_agent, ActionStageActorType a_stage) {
            PositionModule.Component agentPos = PositionModule.Component.Components.Get(a_agent);
            LevelPosition agentLevelPos = PositionModule.Component.__f_m_levelPosition(ref agentPos);
            Vector3 worldPosition = LevelPosition.__f_m_localOffsetRotation(ref agentLevelPos) == 0
                ? agentLevelPos.RawWorldPosition : agentLevelPos.RotatedWorldPosition;
            var position = new LevelPosition(worldPosition, LevelPosition.__f_m_level(ref agentLevelPos));
            Actor actor = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(a_stage, position, -1, null, "", -1, true, false, false, 0);
            if (a_stage.UseOwnerRotation) {
                RotationModule.Component agentRot = RotationModule.Component.Components.Get(a_agent);
                RotationModule.Component.SetRotation(actor.Id, agentRot.WorldRotation);
            }
            StageC.AddParticipant(actor.Id, a_agent);
        }

        [Restores(H, "HasRunningPerformer")]
        public static bool HasRunningPerformer(ref StageC a_component) {
            foreach (ActionStagePerformer performer in a_component.Performers) {
                if (performer.Phase == EPhase.Running) return true;
            }
            return false;
        }

        [Restores(H, "TryGetPerformer")]
        public static bool TryGetPerformer(ref StageC a_component, int a_targetId, out ActionStagePerformer a_performer) {
            if (a_component.Performers != null) {
                foreach (ActionStagePerformer performer in a_component.Performers) {
                    if (performer.ActorId != a_targetId) continue;
                    a_performer = performer;
                    return true;
                }
            }
            a_performer = default;
            return false;
        }

        [Restores(H, "IsPerformer")]
        public static bool IsPerformer(ref StageC a_component, int a_targetId, bool a_checkPotentials) {
            if (a_component.Performers != null) {
                foreach (ActionStagePerformer performer in a_component.Performers) {
                    if (performer.ActorId == a_targetId) return true;
                }
            }
            if (a_checkPotentials) return IsPotentialPerformer(ref a_component, a_targetId);
            return false;
        }

        [Restores(H, "IsPotentialPerformer")]
        public static bool IsPotentialPerformer(ref StageC a_component, int a_targetId) {
            if (a_component.PotentialPerformers == null) return false;
            foreach (ActionStagePotentialPerformer potential in a_component.PotentialPerformers) {
                if (potential.ActorId == a_targetId) return true;
            }
            return false;
        }

        // Adds the actor as a performer: parented to the stage, camera / action map / schedule switched to the stage.
        [Restores(H, "TryAddPerformer")]
        public static bool TryAddPerformer(ref StageC a_component, int a_targetId) {
            if (IsPerformer(ref a_component, a_targetId, false)) return false;
            if (a_component.Performers == null) a_component.Performers = new List<ActionStagePerformer>();
            a_component.Performers.Add(new ActionStagePerformer(a_targetId));
            TryRemovePotentialPerformer(ref a_component, a_targetId);
            Actor.AddChild(a_component.ActorId, a_targetId, true, true, true);
            PositionModule.Component.ForceResampleY(a_targetId);
            EnterCamera(ref a_component, a_targetId);
            if (a_component.Source.ActionMap != null) {
                ActionMapModule.Component mapC = ActionMapModule.Component.Components.Get(a_targetId);
                mapC.PushMap(a_component.Source.ActionMap, a_component.ActorId, true);
                mapC.Commit(true);
            }
            if (ScheduleModule.Component.Components.TryGet(a_targetId, out ScheduleModule.Component scheduleC)) {
                scheduleC.Disabled = true;
                scheduleC.Commit(true);
            }
            return true;
        }

        // Natively "active" means a player (actor 1..4) in the Ready phase.
        [Restores(H, "HasActivePlayer")]
        public static bool HasActivePlayer(ref StageC a_stageC) {
            foreach (ActionStagePerformer performer in a_stageC.Performers) {
                if (IsPlayer(performer.ActorId) && performer.Phase == EPhase.Ready) return true;
            }
            return false;
        }

        // Counts every Ready performer (natively no player check).
        [Restores(H, "GetReadyPlayerCount")]
        public static int GetReadyPlayerCount(ref StageC a_stageC) {
            int count = 0;
            foreach (ActionStagePerformer performer in a_stageC.Performers) {
                if (performer.Phase == EPhase.Ready) count++;
            }
            return count;
        }

        [Restores(H, "TryExitPerformer")]
        public static bool TryExitPerformer(ref StageC a_component, int a_targetId, EExit a_exitReason) {
            for (int i = 0; i < a_component.Performers.Count; i++) {
                if (a_component.Performers[i].ActorId != a_targetId) continue;
                ActionStagePerformer performer = a_component.Performers[i];
                performer.Phase = EPhase.Exit;
                performer.ExitReason = a_exitReason;
                a_component.Performers[i] = performer;
                TryEndStage(ref a_component);
                if (!HasActivePlayer(ref a_component)) ClearPotentialPerformers(ref a_component);
                return true;
            }
            return false;
        }

        [Restores(H, "OnPerformerLeft")]
        public static void OnPerformerLeft(ref StageC a_component) {
            TryEndStage(ref a_component);
            if (!HasActivePlayer(ref a_component)) ClearPotentialPerformers(ref a_component);
        }

        [Restores(H, "HasSinglePerformer")]
        public static bool HasSinglePerformer(ref StageC a_component, out int a_performerIndex) {
            a_performerIndex = -1;
            if (GetReadyPlayerCount(ref a_component) != 1) return false;
            int count = a_component.Performers.Count;
            for (int i = 0; i < count; i++) {
                if (a_component.Performers[i].Phase != EPhase.Ready) continue;
                a_performerIndex = i;
                return true;
            }
            return false;
        }

        // With CancelIfOneParticipantRemains, the last Ready performer is sent out with Cancel_Negative.
        [Restores(H, "TryEndStage")]
        public static bool TryEndStage(ref StageC a_component) {
            if (!a_component.Source.CancelIfOneParticipantRemains) return false;
            if (!HasSinglePerformer(ref a_component, out int index)) return false;
            ActionStagePerformer performer = a_component.Performers[index];
            performer.Phase = EPhase.Exit;
            performer.ExitReason = EExit.Cancel_Negative;
            a_component.Performers[index] = performer;
            return true;
        }

        // Removes the performer and, if its actor still exists, undoes what TryAddPerformer set up.
        [Restores(H, "DetachPerformer")]
        public static bool DetachPerformer(ref StageC a_component, int a_targetId) {
            for (int i = 0; i < a_component.Performers.Count; i++) {
                if (a_component.Performers[i].ActorId != a_targetId) continue;
                a_component.Performers.RemoveAt(i);
                if (!SingletonManager<ActorManager>.Instance.HasActor(a_targetId, true)) return true;
                Actor.DetachChild(a_targetId, true, false);
                PositionModule.Component.ForceResampleY(a_targetId);
                ExitCamera(ref a_component, a_targetId);
                if (a_component.Source.ActionMap != null) {
                    ActionMapModule.Component mapC = ActionMapModule.Component.Components.Get(a_targetId);
                    mapC.PopMap(a_component.Source.ActionMap);
                    mapC.Commit(true);
                }
                if (ScheduleModule.Component.Components.TryGet(a_targetId, out ScheduleModule.Component scheduleC)) {
                    scheduleC.Disabled = false;
                    scheduleC.Commit(true);
                }
                return true;
            }
            return false;
        }

        [Restores(H, "CanJoinStage")]
        public static bool CanJoinStage(ref StageC a_component, int a_targetId) {
            if (a_component.StagePhase != StageC.EStagePhase.WaitingForPerformers) return false;
            if (!HasActivePlayer(ref a_component)) return false;
            if (IsPerformer(ref a_component, a_targetId, false)) return false;
            if (a_component.Performers.Count + 1 > a_component.Source.TotalPerformers.Max) return false;
            if (IsPlayer(a_targetId)) return a_component.PlayerCount + 1 <= a_component.Source.PlayerPerformers.Max;
            return a_component.NPCCount + 1 <= a_component.Source.NonPlayerPerformers.Max;
        }

        // Only the owner, while it is Ready and every count is inside the type's ranges, and every performer exists
        // and is idle.
        [Restores(H, "CanBeginStage")]
        public static bool CanBeginStage(ref StageC a_component, int a_targetId) {
            if (a_component.Owner != a_targetId) return false;
            if (a_component.StagePhase != StageC.EStagePhase.WaitingForPerformers) return false;
            if (!TryGetPerformer(ref a_component, a_targetId, out ActionStagePerformer owner) || owner.Phase != EPhase.Ready) return false;
            ActionStageActorType source = a_component.Source;
            int count = a_component.Performers.Count;
            if (count < source.TotalPerformers.Min) return false;
            if (a_component.Performers.Count > source.TotalPerformers.Max) return false;
            if (a_component.PlayerCount < a_component.Source.PlayerPerformers.Min) return false;
            if (a_component.PlayerCount > a_component.Source.PlayerPerformers.Max) return false;
            if (a_component.NPCCount < a_component.Source.NonPlayerPerformers.Min) return false;
            if (a_component.NPCCount > a_component.Source.NonPlayerPerformers.Max) return false;
            foreach (ActionStagePerformer performer in a_component.Performers) {
                if (!SingletonManager<ActorManager>.Instance.HasActor(performer.ActorId, true)) return false;
                if (!LogicSystem.IsIdle(performer.ActorId)) return false;
            }
            return true;
        }

        [Restores(H, "CanEndStage")]
        public static bool CanEndStage(ref StageC a_component, int a_targetId) {
            if (a_component.StagePhase != StageC.EStagePhase.WaitingForPerformers) return false;
            return TryGetPerformer(ref a_component, a_targetId, out ActionStagePerformer performer) && performer.Phase == EPhase.Ready;
        }

        // Before the stage begins, every performer jumps to its slot of the stage's position layout (relative to the
        // stage actor's position and heading). GetPosition3 is inlined natively.
        [Restores(H, "RearrangeParticipants")]
        public static void RearrangeParticipants(StageC a_component) {
            if ((uint)a_component.StagePhase > 1u) return;
            if (!HasActivePlayer(ref a_component)) return;
            ActionStagePosition positions = a_component.Source.StagePositions;
            if (positions == null) return;
            PositionModule.Component stagePos = PositionModule.Component.Components.Get(a_component.ActorId);
            RotationModule.Component stageRot = RotationModule.Component.Components.Get(a_component.ActorId);
            LevelPosition stageLevelPos = PositionModule.Component.__f_m_levelPosition(ref stagePos);
            for (int i = 0; i < a_component.Performers.Count; i++) {
                ActionStagePerformer performer = a_component.Performers[i];
                int total = a_component.Performers.Count;
                Vector3 worldPosition = LevelPosition.__f_m_localOffsetRotation(ref stageLevelPos) == 0
                    ? stageLevelPos.RawWorldPosition : stageLevelPos.RotatedWorldPosition;
                positions.GetPosition3(i, total, worldPosition, stageRot.Heading, out Vector3 position, out Vector3 heading);
                FluxOp_Jump.JumpToPosition(performer.ActorId, position, heading, true, true);
            }
        }

        [Restores(H, "Begin")]
        public static void Begin(ref StageC a_component) {
            a_component.StagePhase = StageC.EStagePhase.Ready;
            ClearPotentialPerformers(ref a_component);
        }

        // Makes the NPC walk to the stage with the global join action; its schedule is paused and it may get a speed
        // multiplier while it is attracted.
        [Restores(H, "TryAttractPerformer")]
        public static bool TryAttractPerformer(ref StageC a_component, int a_targetId, out ActionStagePotentialPerformer a_performer) {
            a_performer = default;
            if (!GlobalVariableManager.TryGet<GlobalVars_Actions>(out GlobalVars_Actions vars))
                throw new Exception("Unable to find logic vars");
            if (!ActionMapModule.Component.Components.TryGet(a_targetId, out ActionMapModule.Component mapC)) return false;
            ActionArchetype archetype = vars.Archetype_JoinAction;
            if (!archetype.TrySetup(a_targetId, a_component.ActorId, ActionMapModule.Component.__f_m_activeActionMapInfo(ref mapC).Map,
                    out LogicComponent logic)) {
                if (logic.Blackboard != null) logic.Blackboard.ReturnToPool();
                return false;
            }
            LogicSystem.TerminateAll(a_targetId, true, true);
            LogicSystem.Execute(a_component.ActorId, a_targetId, logic);
            if (ScheduleModule.Component.Components.TryGet(a_targetId, out ScheduleModule.Component scheduleC)) {
                scheduleC.Disabled = true;
                scheduleC.Commit(true);
            }
            int speedHandle = -1;
            if (a_component.Source.AttractSpeedModifier > 0f
                && MoveableModule.Component.Components.TryGet(a_targetId, out MoveableModule.Component moveC)) {
                speedHandle = moveC.AddSpeedMultiplier(a_component.Source.AttractSpeedModifier);
                moveC.Commit(true);
            }
            a_performer = new ActionStagePotentialPerformer { ActorId = a_targetId, SpeedHandle = speedHandle };
            return true;
        }

        [Restores(H, "ClearPotentialPerformers")]
        public static void ClearPotentialPerformers(ref StageC a_component) {
            if (a_component.PotentialPerformers == null) return;
            for (int i = a_component.PotentialPerformers.Count - 1; i >= 0; i--)
                TryRemovePotentialPerformer(ref a_component, a_component.PotentialPerformers[i].ActorId);
            a_component.PotentialPerformers.Clear();
        }

        [Restores(H, "TryRemovePotentialPerformer")]
        public static void TryRemovePotentialPerformer(ref StageC a_component, int a_targetId) {
            if (!IsPotentialPerformer(ref a_component, a_targetId)) return;
            int count = a_component.PotentialPerformers.Count;
            for (int i = 0; i < count; i++) {
                ActionStagePotentialPerformer potential = a_component.PotentialPerformers[i];
                if (potential.ActorId != a_targetId) continue;
                LogicSystem.TerminateAll(a_targetId, true, true);
                if (ScheduleModule.Component.Components.TryGet(a_targetId, out ScheduleModule.Component scheduleC)) {
                    scheduleC.Disabled = false;
                    scheduleC.Commit(true);
                }
                if (MoveableModule.Component.Components.TryGet(a_targetId, out MoveableModule.Component moveC)) {
                    moveC.RemoveSpeedMultiplier(potential.SpeedHandle);
                    moveC.Commit(true);
                }
                a_component.PotentialPerformers.RemoveAt(i);
                return;
            }
        }

        // Local players only: push the stage's custom camera solver (if any), then point the orbit camera at the
        // actor / owner / stage and zoom to the stage's zoom level.
        [Restores(H, "EnterCamera")]
        public static void EnterCamera(ref StageC a_component, int a_targetId) {
            if (!IsPlayer(a_targetId)) return;
            if (!SingletonManager<PlayerManager>.Instance.TryGetActorIdToLocalWrapper(a_targetId, out PlayerWrapper_Local wrapper)) return;
            bool pushedCustom;
            string customCamera = a_component.Source.CustomCameraType;
            if (customCamera != null && customCamera.Length > 0) {
                pushedCustom = true;
                PlayerCameraSolver solver = wrapper.m_cameraModule.Solver;
                string id = a_component.Source.CustomCameraType;
                CameraTransition transition = CameraTransition.EaseInOut_1;
                if (PlayerCameraSolver.__f_m_solvers(solver).TryGetValue(id, out CameraSolver cameraSolver))
                    solver.PushSolver(cameraSolver, transition);
            } else {
                pushedCustom = false;
            }
            var orbit = wrapper.m_cameraModule.Solver.ActiveSolver as OrbitCameraPreferences.Solver;
            if (orbit == null) return;
            switch (a_component.Source.CameraMode) {
                case ActionStageActorType.ECameraMode.Target_Actor:
                    break;
                case ActionStageActorType.ECameraMode.Target_Owner:
                    orbit.SetEntityTarget(a_component.Owner, true);
                    break;
                case ActionStageActorType.ECameraMode.Target_Stage:
                    orbit.SetEntityTarget(a_component.ActorId, true);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            orbit.SetZoom(a_component.Source.ZoomLevel, CurveHelper.CurveType.InOut, pushedCustom ? 0f : 0.5f);
        }

        [Restores(H, "ExitCamera")]
        public static void ExitCamera(ref StageC a_component, int a_targetId) {
            if (!IsPlayer(a_targetId)) return;
            if (!SingletonManager<PlayerManager>.Instance.TryGetActorIdToLocalWrapper(a_targetId, out PlayerWrapper_Local wrapper)) return;
            string customCamera = a_component.Source.CustomCameraType;
            if (customCamera != null && customCamera.Length > 0) {
                wrapper.m_cameraModule.Solver.TryPopSolver(a_component.Source.CustomCameraType, CameraTransition.EaseInOut_1);
                return;
            }
            var orbit = wrapper.m_cameraModule.Solver.ActiveSolver as OrbitCameraPreferences.Solver;
            if (orbit == null) return;
            orbit.SetEntityTarget(a_targetId, false);
            orbit.SetZoom(1f, CurveHelper.CurveType.InOut, 0.5f);
        }
    }
}
