using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Positions;
using Core.Actors.ActionStage;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.FluxOperations;
using Core.Common;
using Core.Common.Data;
using Core.Conditions;
using Core.Data;
using Core.Feelings;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Logic.Elements.Groups;
using Core.Grids.Pathing;
using Core.Maintenance;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Serialization;
using Core.Sim;
using Core.Sim.Systems;
using Core.Stats;
using Core.Utils;
using Unity.Profiling;
using UnityEngine;
using IG_ActionC = Core.Actors.Modules.ActionsModule.Component;
using IG_Info = Core.Actors.Components.InteractionComponent.Info;
using IG_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using IG_PosC = Core.Actors.Modules.PositionModule.Component;
using IG_RotC = Core.Actors.Modules.RotationModule.Component;
using IG_State = Core.GameLogic.Logic.Elements.LogicElementGroup.StateData;
using IG_Phase = Core.GameLogic.Logic.Elements.LogicElementGroup.StateData.EPhase;
using IG_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;

namespace GGT.Recovery.States {
    // LogicElementGroup_Interact: the group every "go to the owner and do something there" action runs in (the townie
    // idle action ActionDef_PositionBase_Idle is Interact -> LogicElement_Wait). Phases (LogicElementGroup.Execute):
    //  * TrySetup / CanExecute: owner not damaged, actions not disabled, a valid position, optional ConditionSO.
    //  * DoInit: players (actor ids 1..4) take their reserved / preferred position on the spot; everyone else clears the
    //    queue patience and BeginTravel: target position (reserved action position, action stage slot, custom fallback
    //    position or the owner itself) -> RoutingSystem.Component.RouteTo.
    //  * DoSetup: waits for the route (re-validating the position at most s_maxValidatesPerFrame times per frame), handles
    //    the action queue, and on arrival OnTravelEnd(true): active actor + position, optional teleport for players,
    //    locks the agent's action map (pushes a null map) unless m_dontLockActor.
    //  * DoEnd / ExecuteOnTerminate: CleanInteractions undoes what InteractionComponent.Info recorded.
    // T is ILogicOwner (LogicComponent or StageGroupLogicOwner); the native dump mixes both instantiations, so field reads
    // are mapped back to ILogicOwner members (LogicComponent: Owner = SourceActor, Agent = AgentActor;
    // StageGroupLogicOwner: SourceGUID and LogicComponentId are -1).
    // approx (whole file): ProfilerMarker.Auto() scopes are dropped.
    // Not restored (placeholders, called as is): TickPatience (queue patience stat over time: a placeholder returns false,
    // so a queued agent never runs out of patience), TryBeginToolInteract / TryEndToolInteract.
    public static class RestoredInteractGroup {
        const string LEGI = "Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Interact";
        const string IC = "Core.Actors.Components.InteractionComponent";

        static bool IsPlayer(int a_actorId) => a_actorId >= 1 && a_actorId <= 4;

        // UID.IsValid (inlined natively): two non-zero halves.
        static bool IsValidUid(UID a_uid) {
            var data = UID.__f_m_data(ref a_uid);
            return data != null && data.Length == 2 && data[0] != 0 && data[1] != 0;
        }

        static bool OwnerBlocked(int a_ownerId) =>
            MaintenanceSystem.GetActorState(a_ownerId) == MaintenanceState.DAMAGED || !DisabledActors.CanProcessActions(a_ownerId, false);

        // ================================================================ statics / simple members

        [Restores(LEGI, ".cctor")]
        public static void Interact_Cctor() {
            LogicElementGroup_Interact.__f_s_lastValidatedRouteCheck() = new Dictionary<int, float>();
            LogicElementGroup_Interact.__f_s_validatedRouteCheckTime() = 1f;
            LogicElementGroup_Interact.__f_s_maxValidatesPerFrame() = 8;
            LogicElementGroup_Interact.__f_s_validatedCount() = 0;
            LogicElementGroup_Interact.__f_s_HasReservablePosition() = new ProfilerMarker("HasReservablePosition");
            LogicElementGroup_Interact.__f_s_hasValidPositionMarker() = new ProfilerMarker("HasValidPosition");
        }

        [Restores(LEGI, ".ctor")]
        public static void Interact_Ctor(LogicElementGroup_Interact self) =>
            LogicElementGroup_Interact.__f_m_fallbackInteractionDistance(self) = 0.75f;

        [Restores(LEGI, "get_Colour")]
        public static Color Interact_get_Colour(LogicElementGroup_Interact self) => new Color(0.5f, 0.2f, 0.8f, 1f);

        [Restores(LEGI, "get_FallbackInteractionDistance")]
        public static float Interact_get_FallbackInteractionDistance(LogicElementGroup_Interact self) =>
            LogicElementGroup_Interact.__f_m_fallbackInteractionDistance(self);

        [Restores(LEGI, "IsMaintenanceLocked")]
        public static bool Interact_IsMaintenanceLocked(LogicElementGroup_Interact self, int a_actorId) =>
            MaintenanceSystem.GetActorState(a_actorId) == MaintenanceState.DAMAGED;

        // ================================================================ setup checks

        [Restores(LEGI, "TrySetup")]
        public static bool Interact_TrySetup<T>(LogicElementGroup_Interact self, T a_owner) where T : ILogicOwner {
            if (OwnerBlocked(a_owner.Owner)) return false;
            if (!LogicElementGroup_Interact.HasValidPosition(a_owner.SourceGUID, a_owner.Agent, a_owner.Owner)) return false;
            ConditionSO condition = LogicElementGroup_Interact.__f_m_condition(self);
            if (condition != null) {
                if (!RestoredNpcWander.LogicElementGroup_TrySetup(self, a_owner)) return false;
                // ConditionSO.Evaluate (inlined natively)
                return condition.Condition.Group.Evaluate(a_owner.Agent, a_owner.Owner);
            }
            return RestoredNpcWander.LogicElementGroup_TrySetup(self, a_owner);
        }

        [Restores(LEGI, "CanExecute")]
        public static bool Interact_CanExecute<T>(LogicElementGroup_Interact self, T a_owner) where T : ILogicOwner {
            if (OwnerBlocked(a_owner.Owner)) return false;
            ConditionSO condition = LogicElementGroup_Interact.__f_m_condition(self);
            if (condition != null) {
                if (!RestoredLogicElements.LogicElementGroup_CanExecute(self, a_owner)) return false;
                return condition.Condition.Group.Evaluate(a_owner.Agent, a_owner.Owner);
            }
            return RestoredLogicElements.LogicElementGroup_CanExecute(self, a_owner);
        }

        [Restores(LEGI, "CanTerminateInternal")]
        public static bool Interact_CanTerminateInternal<T>(LogicElementGroup_Interact self, T a_owner, IG_ExecState a_state) where T : ILogicOwner {
            if (LogicElementGroup_Interact.__f_m_dontTerminate(self)) return false;
            return RestoredLogicElements.LogicElementGroup_CanTerminateInternal(self, a_owner, a_state);
        }

        // Terminated while travelling: the travel ends as a failure; terminated while executing: the interaction is undone.
        [Restores(LEGI, "ExecuteOnTerminate")]
        public static void Interact_ExecuteOnTerminate<T>(LogicElementGroup_Interact self, T a_owner, IG_ExecState a_state) where T : ILogicOwner {
            if (a_state == IG_ExecState.Executing) {
                IG_State stateData = (IG_State)a_owner.Blackboard.GetStateData(LogicElementBase.__f_m_id(self));
                if (stateData.Phase == IG_Phase.Setup) self.OnTravelEnd(a_owner, false);
                else if (stateData.Phase == IG_Phase.Execute) self.CleanInteractions(a_owner, true);
            }
            RestoredLogicElements.LogicElementGroup_ExecuteOnTerminate(self, a_owner, a_state);
        }

        // ================================================================ phases

        [Restores(LEGI, "DoInit")]
        public static bool Interact_DoInit<T>(LogicElementGroup_Interact self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success,
            ref IG_State a_stateData) where T : ILogicOwner {
            if (IsPlayer(a_owner.Agent)) {
                if (LogicElementGroup_Interact.HasReservablePosition(a_owner.Owner, a_owner.SourceGUID)) {
                    IG_ActionC actionsC = IG_ActionC.Components.Get(a_owner.Owner);
                    if (!self.TrySetPreferredPosition(a_owner, ref actionsC)
                        && !actionsC.GetOrCreateMapPosition(a_owner.SourceGUID, a_owner.Agent, out IActionPosition _)
                        && !actionsC.GetOrCreateQueuePosition(a_owner.SourceGUID, a_owner.Agent, out IActionPosition _)) {
                        a_success = false;
                        return true;
                    }
                    if (LogicElementGroup_Interact.__f_m_markAsInUse(self)) {
                        actionsC.MarkPositionActive(a_owner.SourceGUID, a_owner.Agent);
                        InteractionComponent interactionC = self.GetInteractionComponent(a_owner.Agent);
                        IG_Info info = interactionC.GetOrCreateInfo(a_owner.LogicComponentId, LogicElementBase.__f_m_id(self));
                        info.HasReservedLocation = true;
                        info.HasActivePosition = true;
                        interactionC.SetInfo(a_owner.LogicComponentId, LogicElementBase.__f_m_id(self), info);
                        InteractionComponent.Components.Commit(interactionC, true);
                    }
                    IG_ActionC.Components.Commit(actionsC, true);
                }
            } else {
                self.ReducePatience(a_owner, 0f);
                if (!self.BeginTravel(a_owner)) {
                    a_success = false;
                    return true;
                }
            }
            a_stateData.ActiveElementGUID = LogicElementBase.__f_m_id(LogicElementGroup.__f_m_elements(self)[0]);
            a_stateData.Phase = IG_Phase.Setup;
            a_success = true;
            return true;
        }

        // Setup phase = travelling. Returns true with a_success true while still on the way (or arrived: Phase -> Execute).
        [Restores(LEGI, "DoSetup")]
        public static bool Interact_DoSetup<T>(LogicElementGroup_Interact self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success,
            ref IG_State a_stateData) where T : ILogicOwner {
            int agent = a_owner.Agent;
            bool isPlayer = IsPlayer(agent);
            RoutingSystem.Component routeC = RoutingSystem.Component.Components.Get(agent);
            if (!isPlayer) {
                RoutingSystem.Component.ERouteStatus status = routeC.Status;
                if (status == RoutingSystem.Component.ERouteStatus.Failed) {
                    self.OnTravelEnd(a_owner, false);
                    a_success = false;
                    return false;
                }
                if (status != RoutingSystem.Component.ERouteStatus.None && status != RoutingSystem.Component.ERouteStatus.Complete) {
                    // Still routing: re-validate now and then.
                    if (self.UpdateDoValidateOnRoute(a_owner)) {
                        if (!self.IsPositionStillValid(a_owner)) return self.OnInvalidPosition(a_owner, out a_success);
                        // approx: rgctx-resolved bool(T) call, read as HasValidPosition(T).
                        if (!self.HasValidPosition(a_owner)) {
                            self.OnTravelEnd(a_owner, false);
                            a_success = false;
                            return false;
                        }
                    }
                    a_success = true;
                    return true;
                }
            }
            if (!self.IsPositionStillValid(a_owner)) return self.OnInvalidPosition(a_owner, out a_success);
            if (!self.HasValidPosition(a_owner)) { // approx: as above
                self.OnTravelEnd(a_owner, false);
                a_success = false;
                return false;
            }
            if (LogicElementGroup_Interact.HasReservablePosition(a_owner.Owner, a_owner.SourceGUID) && !IsPlayer(a_owner.Agent)) {
                IG_ActionC actionsC = IG_ActionC.Components.Get(a_owner.Owner);
                if (actionsC.IsInQueue(a_owner.SourceGUID, a_owner.Agent)) return self.OnQueueProcess(a_owner, a_time, out a_success);
            }
            self.OnTravelEnd(a_owner, true);
            a_stateData.Phase = IG_Phase.Execute;
            a_success = true;
            return true;
        }

        [Restores(LEGI, "DoEnd")]
        public static void Interact_DoEnd<T>(LogicElementGroup_Interact self, T a_owner, bool a_success, ref IG_State a_stateData) where T : ILogicOwner {
            self.CleanInteractions(a_owner, !a_success);
            self.ProcessMaintenanceInteractions(a_owner, a_success); // inlined natively; the base DoEnd is empty
        }

        // ================================================================ travel

        [Restores(LEGI, "BeginTravel")]
        public static bool Interact_BeginTravel<T>(LogicElementGroup_Interact self, T a_owner) where T : ILogicOwner {
            float distance = LogicElementGroup_Interact.__f_m_fallbackInteractionDistance(self);
            int agent = a_owner.Agent;
            if (!LogicElementGroup_Interact.CalculateTargetPosition_Init(agent, a_owner.Owner, ref distance, out Vector3 heading, out Vector3 centre,
                    out Vector3 lookAt)) return false;
            if (!self.BeginTravel_ReservePosition(a_owner, ref distance, ref heading, ref centre, ref lookAt)) return false;
            IG_PosC agentPos = IG_PosC.Components.Get(agent);
            IG_PosC ownerPos = IG_PosC.Components.Get(a_owner.Owner);
            IG_LevelPosition target = new IG_LevelPosition(centre + Vector3.zero, IG_PosC.__f_m_levelPosition(ref ownerPos).Level);
            PathDestination destination = new PathDestination(IG_PosC.__f_m_levelPosition(ref agentPos), target, lookAt, PathFilter.NONE, PathFilter.NONE, distance);
            RoutingSystem.Component.RouteTo(agent, destination);
            return true;
        }

        // Where to go: a reserved action position, the action stage slot, a custom fallback position, or (unchanged) the
        // owner's centre. Same shape as AdjustByReservablePosition (RestoredActionsRuntime.cs), which only looks.
        [Restores(LEGI, "BeginTravel_ReservePosition")]
        public static bool Interact_BeginTravel_ReservePosition<T>(LogicElementGroup_Interact self, T a_owner, ref float a_fallbackMinInteractionDistance,
            ref Vector3 a_heading, ref Vector3 a_centrePosition, ref Vector3 a_lookAt) where T : ILogicOwner {
            int ownerId = a_owner.Owner;
            ActorType ownerType = SingletonManager<ActorManager>.Instance.GetActorType(ownerId);
            IG_PosC ownerPos = IG_PosC.Components.Get(ownerId);
            if (LogicElementGroup_Interact.HasReservablePosition(ownerId, a_owner.SourceGUID)) {
                if (!self.ReservePosition(a_owner, IG_PosC.__f_m_levelPosition(ref ownerPos).WorldPosition, ref a_heading, ref a_centrePosition,
                        out float minDistance)) return false;
                a_lookAt = a_centrePosition + a_heading;
                a_fallbackMinInteractionDistance = minDistance;
                return true;
            }
            if (ownerType is ActionStageActorType && ActionStageActorType.Component.Components.TryGet(ownerId, out ActionStageActorType.Component stageC)) {
                IG_PosC stagePos = IG_PosC.Components.Get(stageC.Owner);
                IG_RotC stageRot = IG_RotC.Components.Get(stageC.Owner);
                ActionStagePosition positions = stageC.Source.StagePositions;
                int count = stageC.Performers.Count;
                Vector3 world = IG_PosC.__f_m_levelPosition(ref stagePos).WorldPosition;
                Vector3 stageHeading = stageRot.Heading;
                positions.GetPosition(count, count, new Vector2(world.x, world.z), new Vector2(stageHeading.x, stageHeading.z),
                    out Vector2 position, out Vector2 heading);
                a_centrePosition = new Vector3(position.x, 0f, position.y);
                a_heading = new Vector3(heading.x, 0f, heading.y);
                a_lookAt = a_centrePosition + a_heading;
                a_fallbackMinInteractionDistance = 0f;
                return true;
            }
            CustomFallbackPositionModule fallback = ownerType.GetModule<CustomFallbackPositionModule>();
            if (fallback == null) return true;
            fallback.Position.GetBestInteractPosition(IG_PosC.__f_m_levelPosition(ref ownerPos).WorldPosition, a_owner.Agent, ownerId,
                out a_centrePosition, out a_heading, out a_fallbackMinInteractionDistance);
            a_lookAt = a_centrePosition + a_heading;
            return true;
        }

        // Takes (or creates) the agent's map or queue position at the owner and records it in the agent's interaction info.
        [Restores(LEGI, "ReservePosition")]
        public static bool Interact_ReservePosition<T>(LogicElementGroup_Interact self, T a_owner, Vector3 a_ownerPosition, ref Vector3 a_heading,
            ref Vector3 a_centrePosition, out float a_minDistance) where T : ILogicOwner {
            int agent = a_owner.Agent;
            int ownerId = a_owner.Owner;
            IG_ActionC actionsC = IG_ActionC.Components.Get(ownerId);
            IActionPosition position = null;
            if (!actionsC.GetOrCreateMapPosition(a_owner.SourceGUID, agent, out position)
                && !actionsC.GetOrCreateQueuePosition(a_owner.SourceGUID, agent, out position)) {
                a_minDistance = 0f;
                return false;
            }
            IG_ActionC.Components.Commit(actionsC, true);
            position.GetBestInteractPosition(a_ownerPosition, agent, ownerId, out a_centrePosition, out a_heading, out a_minDistance);
            InteractionComponent interactionC = self.GetInteractionComponent(agent);
            IG_Info info = interactionC.GetOrCreateInfo(a_owner.LogicComponentId, LogicElementBase.__f_m_id(self));
            info.HasReservedLocation = true;
            interactionC.SetInfo(a_owner.LogicComponentId, LogicElementBase.__f_m_id(self), info);
            InteractionComponent.Components.Commit(interactionC, true);
            return true;
        }

        [Restores(LEGI, "GetBestInteractPosition")]
        public static bool Interact_GetBestInteractPosition(int a_agentId, int a_ownerId, Vector3 a_ownerPosition, int a_sourceGUID, ref Vector3 a_heading,
            ref Vector3 a_centrePosition, out float a_minDistance) {
            IG_ActionC actionsC = IG_ActionC.Components.Get(a_ownerId);
            if (!actionsC.GetProspectivePosition(a_sourceGUID, a_agentId, a_ownerPosition, out Vector3 centre, out Vector3 heading, out a_minDistance)) {
                a_minDistance = 0f;
                return false;
            }
            a_centrePosition = centre;
            a_heading = heading;
            return true;
        }

        // Player only (DoInit): the position the player targeted (ActionTargetModule.BestPositions) if it is still free.
        [Restores(LEGI, "TrySetPreferredPosition")]
        public static bool Interact_TrySetPreferredPosition<T>(LogicElementGroup_Interact self, T a_owner, ref IG_ActionC a_ownerActionsC) where T : ILogicOwner {
            int agent = a_owner.Agent;
            ActionTargetModule.Component targetC = ActionTargetModule.Component.Components.Get(agent);
            if (targetC.BestPositions == null || !targetC.BestPositions.TryGetValue(a_owner.SourceGUID, out PotentialPosition potential)) return false;
            if (potential.ActionPos == null) return false;
            UID positionId = ActionPosition.__f_m_uid(potential.ActionPos);
            if (!IsValidUid(positionId)) return false;
            if (!a_ownerActionsC.Source.TryGetPositionWithGUID(positionId, out IActionPosition position)) return false;
            if (a_ownerActionsC.TryResolveActivePosition(a_owner.SourceGUID, agent, out IActionPosition _)) return true;
            ActionPositionRuntimeData runtime = ActionPositionRuntimeData.Instance;
            UID id = position.UID;
            ActionPositionRuntimeData.Data data = runtime.TryRegenerate(agent); // native passes the agent here
            List<UID> available = data.ActionMap.AvailablePositions;
            if (available.Count == 0) return false;
            if (available.IndexOf(id) == -1) return false;
            a_ownerActionsC.Map.CreateActivePosition(a_ownerActionsC.Source, position.UID, agent, a_owner.SourceGUID, out IActionPosition _);
            return true;
        }

        // Arrival (a_success) or the end of a failed travel.
        [Restores(LEGI, "OnTravelEnd")]
        public static void Interact_OnTravelEnd<T>(LogicElementGroup_Interact self, T a_owner, bool a_success) where T : ILogicOwner {
            int agent = a_owner.Agent;
            int ownerId = a_owner.Owner;
            LogicElementGroup_Interact.__f_s_lastValidatedRouteCheck().Remove(agent);
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(ownerId, out Actor _)) return;
            IG_ActionC.Components.TryGet(ownerId, out IG_ActionC actionsC);
            bool success = MaintenanceSystem.GetActorState(ownerId) != MaintenanceState.DAMAGED && a_success;
            if (!success) {
                RoutingSystem.Component routeC = RoutingSystem.Component.Components.Get(agent);
                RoutingSystem.Component.ERouteStatus status = routeC.Status;
                if (status != RoutingSystem.Component.ERouteStatus.None && status != RoutingSystem.Component.ERouteStatus.Complete
                    && status != RoutingSystem.Component.ERouteStatus.Failed) RoutingSystem.Component.Terminate(agent);
                if (a_owner.SourceGUID != 0) {
                    actionsC.ClearPosition(a_owner.SourceGUID, agent);
                    IG_ActionC.Components.Commit(actionsC, true);
                }
                return;
            }
            actionsC.AddActiveActor(agent);
            if (LogicElementGroup_Interact.__f_m_markAsInUse(self) && a_owner.SourceGUID != 0) actionsC.MarkPositionActive(a_owner.SourceGUID, agent);
            IG_ActionC.Components.Commit(actionsC, true);

            InteractionComponent interactionC = self.GetInteractionComponent(agent);
            IG_Info info = interactionC.GetOrCreateInfo(a_owner.LogicComponentId, LogicElementBase.__f_m_id(self));
            if (!LogicElementGroup_Interact.__f_m_dontMoveToInteract(self) && IsPlayer(agent)
                && actionsC.TryResolveActivePosition(a_owner.SourceGUID, agent, out IActionPosition position)) {
                MoveableModule.Component moveC = MoveableModule.Component.Components.Get(agent);
                moveC.ClearMovement();
                MoveableModule.Component.Components.Commit(moveC, true);
                IG_PosC ownerPos = IG_PosC.Components.Get(ownerId);
                IG_LevelPosition ownerLevelPos = IG_PosC.__f_m_levelPosition(ref ownerPos);
                position.GetBestInteractPosition(ownerLevelPos.WorldPosition, agent, ownerId, out Vector3 standAt, out Vector3 heading, out float _);
                FluxOp_Jump.Create(agent);
                // approx: the level of the new position is read as the owner's.
                IG_PosC.SetPosition(agent, new IG_LevelPosition(standAt + Vector3.zero, ownerLevelPos.Level), true, false, false);
                IG_RotC.SetRotation(agent, Quaternion.LookRotation(heading));
            }
            if (!LogicElementGroup_Interact.__f_m_dontLockActor(self)) {
                ActionMapModule.Component mapC = ActionMapModule.Component.Components.Get(agent);
                mapC.PushMap(null, ownerId, true);
                ActionMapModule.Component.Components.Commit(mapC, true);
                info.HasPushedActionMap = true;
            }
            info.HasActivePosition = true;
            interactionC.SetInfo(a_owner.LogicComponentId, LogicElementBase.__f_m_id(self), info);
            InteractionComponent.Components.Commit(interactionC, true);
        }

        [Restores(LEGI, "OnInvalidPosition")]
        public static bool Interact_OnInvalidPosition<T>(LogicElementGroup_Interact self, T a_owner, out bool a_success) where T : ILogicOwner {
            self.OnTravelEnd(a_owner, false);
            if (LogicElementGroup_Interact.HasValidPosition(a_owner.SourceGUID, a_owner.Agent, a_owner.Owner) && self.BeginTravel(a_owner)) {
                a_success = true;
                return true;
            }
            a_success = false;
            return false;
        }

        // ================================================================ route re-validation throttle

        // approx: native reads Time.unscaledTime; this runs on the SimThread, where the Editor refuses it, so the value
        // the main thread publishes for the SimThread is used.
        static float UnscaledTime() => SimThreadSafeVars.UnscaledTime;

        [Restores(LEGI, "UpdateDoValidateOnRoute")]
        public static bool Interact_UpdateDoValidateOnRoute<T>(LogicElementGroup_Interact self, T a_owner) where T : ILogicOwner {
            if (LogicElementGroup_Interact.__f_s_validatedCount() >= LogicElementGroup_Interact.__f_s_maxValidatesPerFrame()) return false;
            int agent = a_owner.Agent;
            float now = UnscaledTime();
            Dictionary<int, float> lastChecks = LogicElementGroup_Interact.__f_s_lastValidatedRouteCheck();
            if (lastChecks.TryGetValue(agent, out float last)) {
                if (UnscaledTime() - last <= LogicElementGroup_Interact.__f_s_validatedRouteCheckTime()) return false;
            }
            LogicElementGroup_Interact.__f_s_validatedCount()++;
            lastChecks[agent] = now;
            return true;
        }

        [Restores(LEGI, "RemoveValidateOnRoute")]
        public static void Interact_RemoveValidateOnRoute<T>(LogicElementGroup_Interact self, T a_owner) where T : ILogicOwner =>
            LogicElementGroup_Interact.__f_s_lastValidatedRouteCheck().Remove(a_owner.Agent);

        // Per frame: forget agents that are no longer routing, reset the per-frame budget.
        [Restores(LEGI, "RemoveOldRouteValidates")]
        public static void Interact_RemoveOldRouteValidates() {
            using (ThreadSafeListPool<int>.Get(out List<int> stale)) {
                foreach (int actorId in LogicElementGroup_Interact.__f_s_lastValidatedRouteCheck().Keys) {
                    if (RoutingSystem.Component.Components.TryGet(actorId, out RoutingSystem.Component routeC)) {
                        RoutingSystem.Component.ERouteStatus status = routeC.Status;
                        if (status != RoutingSystem.Component.ERouteStatus.None && status != RoutingSystem.Component.ERouteStatus.Complete
                            && status != RoutingSystem.Component.ERouteStatus.Failed) continue;
                    }
                    stale.Add(actorId);
                }
                foreach (int actorId in stale) LogicElementGroup_Interact.__f_s_lastValidatedRouteCheck().Remove(actorId);
            }
            LogicElementGroup_Interact.__f_s_validatedCount() = 0;
        }

        // ================================================================ position checks

        [Restores(LEGI, "HasReservablePosition")]
        public static bool Interact_HasReservablePositionT<T>(LogicElementGroup_Interact self, T a_owner) where T : ILogicOwner =>
            LogicElementGroup_Interact.HasReservablePosition(a_owner.Owner, a_owner.SourceGUID);

        [Restores(LEGI, "HasValidPosition")]
        public static bool Interact_HasValidPositionT<T>(LogicElementGroup_Interact self, T a_owner) where T : ILogicOwner =>
            LogicElementGroup_Interact.HasValidPosition(a_owner.SourceGUID, a_owner.Agent, a_owner.Owner);

        // Reservable positions: players always fit, everyone else needs a position; otherwise the multi-action limit.
        [Restores(LEGI, "HasValidPosition")]
        public static bool Interact_HasValidPosition(int a_sourceGUID, int a_agentId, int a_ownerId) {
            if (!IG_ActionC.Components.TryGet(a_ownerId, out IG_ActionC actionsC)) return false;
            if (LogicElementGroup_Interact.HasReservablePosition(a_sourceGUID, ref actionsC)) {
                if (IsPlayer(a_agentId)) return true;
                return actionsC.HasValidPosition(a_sourceGUID, a_agentId);
            }
            return actionsC.CheckMultiActions(a_sourceGUID, a_agentId);
        }

        [Restores(LEGI, "IsPositionStillValid")]
        public static bool Interact_IsPositionStillValid<T>(LogicElementGroup_Interact self, T a_owner) where T : ILogicOwner {
            if (!IG_ActionC.Components.TryGet(a_owner.Owner, out IG_ActionC actionsC)) return true;
            if (LogicElementGroup_Interact.HasReservablePosition(a_owner.Owner, a_owner.SourceGUID)) {
                if (IsPlayer(a_owner.Agent)) return true;
                IG_ActionC.Components.Get(a_owner.Owner); // native fetches a second copy and does not use it
                return actionsC.IsPositionFree(a_owner.SourceGUID, a_owner.Agent);
            }
            if (!IG_ActionC.Components.TryGet(a_owner.Owner, out actionsC)) return false;
            return actionsC.CheckMultiActions(a_owner.SourceGUID, a_owner.Agent);
        }

        // ================================================================ queue

        [Restores(LEGI, "IsInQueue")]
        public static bool Interact_IsInQueue<T>(LogicElementGroup_Interact self, T a_owner) where T : ILogicOwner {
            if (!LogicElementGroup_Interact.HasReservablePosition(a_owner.Owner, a_owner.SourceGUID)) return false;
            if (IsPlayer(a_owner.Agent)) return false;
            IG_ActionC actionsC = IG_ActionC.Components.Get(a_owner.Owner);
            return actionsC.IsInQueue(a_owner.SourceGUID, a_owner.Agent);
        }

        [Restores(LEGI, "OnQueue")]
        public static bool Interact_OnQueue<T>(LogicElementGroup_Interact self, T a_owner) where T : ILogicOwner {
            IG_ActionC actionsC = IG_ActionC.Components.Get(a_owner.Owner);
            if (!actionsC.OnQueueBegin(a_owner.SourceGUID, a_owner.Agent)) return false;
            IG_ActionC.Components.Commit(actionsC, true);
            self.ReducePatience(a_owner, -0.5f);
            return true;
        }

        [Restores(LEGI, "OnQueueProcess")]
        public static bool Interact_OnQueueProcess<T>(LogicElementGroup_Interact self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = true;
            IG_ActionC actionsC = IG_ActionC.Components.Get(a_owner.Owner);
            if (actionsC.OnQueueBegin(a_owner.SourceGUID, a_owner.Agent)) {
                IG_ActionC.Components.Commit(actionsC, true);
                self.ReducePatience(a_owner, -0.5f);
                return true;
            }
            if (self.OnQueueTick(a_owner, a_time)) return true;
            // Out of patience: the agent remembers it and gives up.
            FeelingsDataSource feelings = GlobalDataCollection.Get().GetFirstSource<FeelingsDataSource>();
            FeelingsModule.Component.AddFeeling(a_owner.Agent, a_owner.Owner, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), feelings.FeelingRef_Patience);
            self.OnTravelEnd(a_owner, false);
            a_success = false;
            return false;
        }

        // True while the agent is still waiting patiently (moving up the queue starts the travel to the next spot).
        [Restores(LEGI, "OnQueueTick")]
        public static bool Interact_OnQueueTick<T>(LogicElementGroup_Interact self, T a_owner, TimeManager.LocalTimeTicker a_time) where T : ILogicOwner {
            IG_ActionC actionsC = IG_ActionC.Components.Get(a_owner.Owner);
            if (actionsC.TryMoveUpQueue(a_owner.SourceGUID, a_owner.Agent, out bool _)) {
                IG_ActionC.Components.Commit(actionsC, true);
                return self.BeginTravel(a_owner);
            }
            return !self.TickPatience(a_owner, a_time);
        }

        // a_multiplier 0 clears the queue patience stat.
        // approx: for other multipliers native computes -RoundToInt(RoundToInt(value * a_multiplier) * 1000) and does not
        // store it anywhere (only the commit follows); kept as is.
        [Restores(LEGI, "ReducePatience")]
        public static void Interact_ReducePatience<T>(LogicElementGroup_Interact self, T a_owner, float a_multiplier) where T : ILogicOwner {
            GlobalVariableManager.TryGet(out GlobalVars_Stats stats);
            if (!StatModule.Component.Components.TryGet(a_owner.Agent, out StatModule.Component statC)) return;
            StatType patience = stats.QueuePatience_Default.Stat;
            if (a_multiplier == 0f) {
                statC.ClearStat(patience);
            } else {
                int reduced = Mathf.RoundToInt(statC.GetStatValue(patience, false) * a_multiplier);
                Mathf.RoundToInt(-reduced * 1000f);
            }
            StatModule.Component.Components.Commit(statC, true);
        }

        // ================================================================ interaction info

        [Restores(LEGI, "GetInteractionComponent")]
        public static InteractionComponent Interact_GetInteractionComponent(LogicElementGroup_Interact self, int a_actorId) {
            if (InteractionComponent.Components.TryGet(a_actorId, out InteractionComponent interactionC)) return interactionC;
            InteractionComponent.Components.Add(a_actorId, default(InteractionComponent), false, false);
            return InteractionComponent.Components.Get(a_actorId);
        }

        [Restores(LEGI, "GetInteractionInfo")]
        public static IG_Info Interact_GetInteractionInfo<T>(LogicElementGroup_Interact self, T a_owner, out InteractionComponent a_interactionComponent)
            where T : ILogicOwner {
            a_interactionComponent = self.GetInteractionComponent(a_owner.Agent);
            return a_interactionComponent.GetOrCreateInfo(a_owner.LogicComponentId, LogicElementBase.__f_m_id(self));
        }

        [Restores(LEGI, "SetInteractionInfo")]
        public static void Interact_SetInteractionInfo<T>(LogicElementGroup_Interact self, T a_owner, InteractionComponent a_interactionComponent, IG_Info a_info)
            where T : ILogicOwner {
            a_interactionComponent.SetInfo(a_owner.LogicComponentId, LogicElementBase.__f_m_id(self), a_info);
            InteractionComponent.Components.Commit(a_interactionComponent, true);
        }

        [Restores(LEGI, "ProcessMaintenanceInteractions")]
        public static void Interact_ProcessMaintenanceInteractions<T>(LogicElementGroup_Interact self, T a_owner, bool a_success) where T : ILogicOwner {
            if (MaintenanceModule.Component.Components.TryGet(a_owner.Owner, out MaintenanceModule.Component maintenanceC)) maintenanceC.OnInteract();
        }

        // Undoes what the interaction info recorded: active actor / reserved position (unless the group keeps the
        // position on completion), the pushed action map; drops the info (and the component when it was the last one).
        [Restores(LEGI, "CleanInteractions")]
        public static void Interact_CleanInteractions<T>(LogicElementGroup_Interact self, T a_owner, bool a_isTerminate) where T : ILogicOwner {
            int agent = a_owner.Agent;
            if (!InteractionComponent.Components.TryGet(agent, out InteractionComponent interactionC)) return;
            UID elementId = LogicElementBase.__f_m_id(self);
            if (!interactionC.TryGetInfo(a_owner.LogicComponentId, elementId, out IG_Info info)) return;
            if (info.HasReservedLocation || info.HasActivePosition) {
                if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.Owner, out Actor _)
                    && (a_isTerminate || !LogicElementGroup_Interact.__f_m_dontFreePositionOnComplete(self))) {
                    IG_ActionC actionsC = IG_ActionC.Components.Get(a_owner.Owner);
                    if (info.HasActivePosition) actionsC.RemoveActiveActor(agent);
                    if (info.HasReservedLocation && a_owner.SourceGUID != 0) actionsC.ClearPosition(a_owner.SourceGUID, agent);
                    IG_ActionC.Components.Commit(actionsC, true);
                }
            }
            if (info.HasPushedActionMap) {
                ActionMapModule.Component mapC = ActionMapModule.Component.Components.Get(agent);
                mapC.PopMap(null);
                ActionMapModule.Component.Components.Commit(mapC, true);
            }
            if (interactionC.RemoveInfo(a_owner.LogicComponentId, elementId)) InteractionComponent.Components.Remove(agent);
            else InteractionComponent.Components.Commit(interactionC, true);
        }

        // ================================================================ InteractionComponent

        [Restores(IC, ".cctor")]
        public static void IC_Cctor() {
            var collection = new ComponentCollection<InteractionComponent>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            InteractionComponent.Components = collection;
        }
        [Restores(IC, "get_SystemType")]
        public static Type IC_SystemType(ref InteractionComponent self) => typeof(InteractionComponent);
        [Restores(IC, "get_ActorId")]
        public static int IC_get_ActorId(ref InteractionComponent self) => InteractionComponent.__bf_ActorId(ref self);
        [Restores(IC, "set_ActorId")]
        public static void IC_set_ActorId(ref InteractionComponent self, int value) => InteractionComponent.__bf_ActorId(ref self) = value;
        [Restores(IC, "TryGet")]
        public static bool IC_TryGet(ref InteractionComponent self, int a_actorId) => InteractionComponent.Components.TryGet(a_actorId, out self);
        [Restores(IC, "Remove")]
        public static void IC_Remove(ref InteractionComponent self, int a_actorId) => InteractionComponent.Components.Remove(a_actorId);
        [Restores(IC, "Add")]
        public static void IC_Add(ref InteractionComponent self, int a_actorId, bool a_replaceIfExists) =>
            InteractionComponent.Components.Add(a_actorId, self, a_replaceIfExists, false);
        [Restores(IC, "Commit")]
        public static void IC_Commit(ref InteractionComponent self, bool a_triggerChangeEvent) => InteractionComponent.Components.Commit(self, a_triggerChangeEvent);
        [Restores(IC, "TryGetInChildren")]
        public static bool IC_TryGetInChildren(ref InteractionComponent self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = InteractionComponent.Components.TryGetInChildren(a_parentId, out InteractionComponent child, out a_actorId);
            a_component = child;
            return found;
        }
        [Restores(IC, "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> IC_GetComponentsCopy(ref InteractionComponent self) =>
            ComponentCollection<InteractionComponent>.GetComponentsCopy(InteractionComponent.Components);
        [Restores(IC, "WriteComponents")]
        public static void IC_WriteComponents(ref InteractionComponent self, Serializer a_serializer, int a_version) =>
            ComponentCollection<InteractionComponent>.WriteComponents(InteractionComponent.Components, a_serializer, a_version);
        [Restores(IC, "SetComponents")]
        public static void IC_SetComponents(ref InteractionComponent self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<InteractionComponent>.SetComponents(InteractionComponent.Components, a_components);
        [Restores(IC, "ClearComponents")]
        public static void IC_ClearComponents(ref InteractionComponent self) => InteractionComponent.Components.ClearComponents();
        [Restores(IC, "Dispose")]
        public static void IC_Dispose(ref InteractionComponent self) => self.Commit(true);
        [Restores(IC, "Serialize")]
        public static void IC_Serialize(ref InteractionComponent self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);
        [Restores(IC, "SetDefaultValues")]
        public static void IC_SetDefaultValues(ref InteractionComponent self) { }

        static bool Matches(IG_Info a_info, int a_id, UID a_element) => a_info.LogicId == a_id && a_info.LogicElement == a_element;

        [Restores(IC, "TryGetInfo")]
        public static bool IC_TryGetInfo(ref InteractionComponent self, int a_id, UID a_element, out IG_Info a_info) {
            List<IG_Info> list = InteractionComponent.__f_m_infoList(ref self);
            if (list != null) {
                foreach (IG_Info info in list) {
                    if (!Matches(info, a_id, a_element)) continue;
                    a_info = info;
                    return true;
                }
            }
            a_info = default;
            return false;
        }

        [Restores(IC, "GetOrCreateInfo")]
        public static IG_Info IC_GetOrCreateInfo(ref InteractionComponent self, int a_id, UID a_element) {
            if (self.TryGetInfo(a_id, a_element, out IG_Info info)) return info;
            info = new IG_Info { LogicId = a_id, LogicElement = a_element };
            if (InteractionComponent.__f_m_infoList(ref self) == null) InteractionComponent.__f_m_infoList(ref self) = new List<IG_Info>();
            InteractionComponent.__f_m_infoList(ref self).Add(info);
            return info;
        }

        // True when no info is left.
        [Restores(IC, "RemoveInfo")]
        public static bool IC_RemoveInfo(ref InteractionComponent self, int a_id, UID a_element) {
            List<IG_Info> list = InteractionComponent.__f_m_infoList(ref self);
            for (int i = 0; i < list.Count; i++) {
                if (!Matches(list[i], a_id, a_element)) continue;
                list.RemoveAt(i);
                break;
            }
            return list.Count == 0;
        }

        [Restores(IC, "SetInfo")]
        public static void IC_SetInfo(ref InteractionComponent self, int a_id, UID a_element, IG_Info a_info) {
            List<IG_Info> list = InteractionComponent.__f_m_infoList(ref self);
            for (int i = 0; i < list.Count; i++) {
                if (Matches(list[i], a_id, a_element)) list[i] = a_info;
            }
        }
    }
}
