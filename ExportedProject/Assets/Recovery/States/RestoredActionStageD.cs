using System;
using System.Collections.Generic;
using Core.Achievements;
using Core.Actors;
using Core.Actors.ActionStage;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC;
using Core.Player;
using Core.Sim.Systems;
using Core.Utils;
using StageC = Core.Actors.ActionStage.ActionStageActorType.Component;
using EPhase = Core.Actors.ActionStage.ActionStagePerformer.EPerformerPhase;
using EExit = Core.Actors.ActionStage.ActionStagePerformer.EExitReason;
using EStagePhase = Core.Actors.ActionStage.ActionStageActorType.Component.EStagePhase;

namespace GGT.Recovery.States {
    // Core.Actors.ActionStage.ActionStageSystem: per-tick phase machine of every action stage (performers joining,
    // the stage beginning / running / completing, NPCs being attracted), translated from native code.
    //
    // approx (whole file): where native reads a component collection through a module-level static getter
    // (PositionModule.Components, ActionsModule.Components, ...) the component's own static `Components` field is used:
    // the getters return that same object.
    public static class RestoredActionStageD {
        const string SYS = "Core.Actors.ActionStage.ActionStageSystem";

        static bool IsPlayer(int a_actorId) => a_actorId >= 1 && a_actorId <= 4;

        // CalendarTime.GetTotalTimeInMinutes of the system's local time (inlined natively).
        static int LocalMinutes(ActionStageSystem self) =>
            (int)Math.Floor(TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).TotalTimeInSeconds
                / (double)SingletonManager<CalendarManager>.Instance.m_data.SecondsPerMinute);

        [Restores(SYS, ".ctor")]
        public static void Ctor(ActionStageSystem self) => RestoredWorldInit.SimSystem_Ctor(self, "ActionStage");

        [Restores(SYS, "TickInternal")]
        public static void TickInternal(ActionStageSystem self) {
            self.Data.ActorCache.Clear();
            StageC.Components.GetActors(self.Data.ActorCache);
            foreach (int actorId in self.Data.ActorCache) self.ProcessInteraction(actorId);
        }

        [Restores(SYS, "ProcessInteraction")]
        public static void ProcessInteraction(ActionStageSystem self, int a_id) {
            StageC stageC = StageC.Components.Get(a_id);
            bool changed = ActionStageHelper.ValidatePerformers(ref stageC);
            if (stageC.Performers.Count == 0) {
                // Everyone left: the stage actor is destroyed (unless it never started).
                if (stageC.StagePhase != EStagePhase.NONE) SingletonManager<ActorManager>.Instance.DestroyActor(a_id, false);
                return;
            }
            switch (stageC.StagePhase) {
                case EStagePhase.NONE:
                    stageC.StagePhase = EStagePhase.WaitingForPerformers;
                    stageC.Commit(true);
                    return;
                case EStagePhase.WaitingForPerformers: {
                    for (int i = stageC.Performers.Count - 1; i >= 0; i--) changed |= self.UpdatePerformer_OnWait(ref stageC, i);
                    bool attracted = self.TryAttractNPC(ref stageC);
                    changed = attracted || changed;
                    break;
                }
                case EStagePhase.Ready: {
                    for (int i = 0; i < stageC.Performers.Count; i++) {
                        ActionStagePerformer performer = stageC.Performers[i];
                        performer.Phase = EPhase.Running;
                        stageC.Performers[i] = performer;
                    }
                    stageC.StagePhase = EStagePhase.Running;
                    stageC.Commit(true);
                    LogicSystem.Execute(0, stageC.ActorId, stageC.ActorId, stageC.Source.OnBeginLogic_Global.VariableGroup);
                    break;
                }
                case EStagePhase.Running: {
                    if (!LogicSystem.IsIdle(stageC.ActorId)) break;
                    stageC.StagePhase = EStagePhase.Completing;
                    for (int i = 0; i < stageC.Performers.Count; i++) {
                        ActionStagePerformer performer = stageC.Performers[i];
                        if (performer.Phase == EPhase.Exit) continue;
                        performer.Phase = EPhase.Exiting;
                        performer.ExitReason = EExit.Complete_Success;
                        stageC.Performers[i] = performer;
                    }
                    stageC.Commit(true);
                    using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> players)) {
                        for (int i = 0; i < stageC.Performers.Count; i++) {
                            int performerId = stageC.Performers[i].ActorId;
                            if ((uint)(performerId - 1) <= 3u) players.Add(performerId);
                        }
                        for (int i = 0; i < stageC.Performers.Count; i++) {
                            ActionStagePerformer performer = stageC.Performers[i];
                            if (stageC.Source.OnCompleteLogic_Target == null) continue;
                            LogicSystem.Execute(0, stageC.ActorId, performer.ActorId, stageC.Source.OnCompleteLogic_Target.VariableGroup);
                        }
                        AchievementSO[] achievements = stageC.Source.OnComplete_AchievementApply;
                        if (achievements != null && achievements.Length > 0) {
                            // Every player gets each achievement once per other participant (by townie definition when the
                            // participant is a townie, else by actor id).
                            foreach (int player in players) {
                                for (int j = 0; j < stageC.Performers.Count; j++) {
                                    ActionStagePerformer other = stageC.Performers[j];
                                    if (other.ActorId == player) continue;
                                    bool isTownie = NPCDefSO.TryGetTownie(other.ActorId, out NPCDefSO townie);
                                    for (int k = 0; k < achievements.Length; k++) {
                                        AchievementSO achievement = achievements[k];
                                        AchievementStats stats = Singleton<AchievementStats>.Instance;
                                        if (!isTownie) stats.AddValue(player, achievement, other.ActorId, 1);
                                        else stats.AddValue(player, achievement, townie, 1);
                                    }
                                }
                            }
                        }
                    }
                    break;
                }
                case EStagePhase.Completing:
                    for (int i = stageC.Performers.Count - 1; i >= 0; i--) {
                        if (self.UpdatePerformer_OnWait(ref stageC, i)) changed = true;
                    }
                    break;
                case EStagePhase.Finished:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            if (changed) stageC.Commit(true);
        }

        // Prefers nearby NPCs flagged as priority stage participants, then tries the rest starting at a random index.
        [Restores(SYS, "TryAttractNPC")]
        public static bool TryAttractNPC(ActionStageSystem self, ref StageC a_stageC) {
            if (!self.CanAttractNPC(ref a_stageC)) return false;
            PositionModule.Component stagePos = PositionModule.Component.Components.Get(a_stageC.ActorId);
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                SingletonManager<ActorManager>.Instance.GetActorsSpatial(PositionModule.Component.__f_m_levelPosition(ref stagePos),
                    a_stageC.Source.ValidNPCPerformers, a_stageC.Source.AttractDistance, ref actors, true);
                if (actors.Count == 0) return false;
                foreach (int actorId in actors) {
                    if (!NPCDefinitionModule.Component.Components.TryGet(actorId, out NPCDefinitionModule.Component npcC)) continue;
                    NPCDefSO def = npcC.m_npcDef;
                    if (def == null) continue;
                    if (!def.m_isPriorityStageParticipant) continue;
                    if (!ActionStageSystem.CanAttractNPC(ref a_stageC, actorId)) continue;
                    if (self.AttractNPC(ref a_stageC, actorId)) return true;
                }
                int start = Rando.transitory.Next(0, actors.Count);
                for (int i = 0; i < actors.Count; i++) {
                    int actorId = actors[(i + start) % actors.Count];
                    if (!ActionStageSystem.CanAttractNPC(ref a_stageC, actorId)) continue;
                    if (self.AttractNPC(ref a_stageC, actorId)) return true;
                }
                return false;
            }
        }

        [Restores(SYS, "CanAttractNPC", IsStatic = true)]
        public static bool CanAttractNPC(ref StageC a_stageC, int a_targetId) {
            if (IsPlayer(a_targetId)) return false;
            if (Actor.ActorHasParent(a_targetId)) return false;
            if (!ActionsModule.Component.Components.TryGet(a_targetId, out ActionsModule.Component _)) return false;
            if (!ActionMapModule.Component.Components.TryGet(a_targetId, out ActionMapModule.Component mapC)) return false;
            var activeMap = ActionMapModule.Component.__f_m_activeActionMapInfo(ref mapC).Map;
            if (activeMap == null) return false;
            if (!activeMap.CanInteractionStage) return false;
            if (ActionStageHelper.IsPerformer(ref a_stageC, a_targetId, false)) return false;
            if (!LogicSystem.CanInterrupt(a_targetId)) return false;
            if (HoldModule.Component.HasHeldItem(a_targetId)) return false;
            return true;
        }

        [Restores(SYS, "AttractNPC")]
        public static bool AttractNPC(ActionStageSystem self, ref StageC a_stageC, int a_targetId) {
            if (!ActionStageHelper.TryAttractPerformer(ref a_stageC, a_targetId, out ActionStagePotentialPerformer potential)) return false;
            if (a_stageC.PotentialPerformers == null) a_stageC.PotentialPerformers = new List<ActionStagePotentialPerformer>();
            a_stageC.PotentialPerformers.Add(potential);
            a_stageC.LastAttractTime = LocalMinutes(self);
            return true;
        }

        // At most one NPC per game minute, only while a player is ready and NPC slots remain.
        [Restores(SYS, "CanAttractNPC", IsStatic = false)]
        public static bool CanAttractNPC(ActionStageSystem self, ref StageC a_stageC) {
            if (!ActionStageHelper.HasActivePlayer(ref a_stageC)) return false;
            if (a_stageC.Source.NonPlayerPerformers.Max == 0) return false;
            if (a_stageC.Source.OnlyAttractNPCsWhenSinglePlayer && SingletonManager<PlayerManager>.Instance.HasMultiplePlayers) return false;
            if (a_stageC.ActiveAndPotentialNPCCount >= a_stageC.Source.NonPlayerPerformers.Max) return false;
            return LocalMinutes(self) - a_stageC.LastAttractTime >= 1;
        }

        // One step of a performer's join / exit sequence; returns true when the performer list changed.
        [Restores(SYS, "UpdatePerformer_OnWait")]
        public static bool UpdatePerformer_OnWait(ActionStageSystem self, ref StageC a_stageC, int a_performerIndex) {
            ActionStagePerformer performer = a_stageC.Performers[a_performerIndex];
            switch (performer.Phase) {
                case EPhase.NONE:
                    LogicSystem.Execute(0, a_stageC.ActorId, performer.ActorId, a_stageC.Source.OnEnterLogic_Target.VariableGroup);
                    performer.Phase = EPhase.Joining;
                    a_stageC.Performers[a_performerIndex] = performer;
                    return true;
                case EPhase.Joining:
                    if (!LogicSystem.IsIdle(performer.ActorId)) return false;
                    performer.Phase = EPhase.Ready;
                    a_stageC.Performers[a_performerIndex] = performer;
                    return true;
                case EPhase.Ready:
                    // NPCs are sent away when no player takes part any more.
                    if (a_stageC.PlayerCount != 0) return false;
                    if ((uint)(performer.ActorId - 1) <= 3u) return false;
                    return ActionStageHelper.TryExitPerformer(ref a_stageC, performer.ActorId, EExit.Cancel);
                case EPhase.Running:
                    return false;
                case EPhase.Exit:
                    if (!LogicSystem.IsIdle(performer.ActorId)) return false;
                    LogicSystem.Execute(0, a_stageC.ActorId, performer.ActorId, a_stageC.Source.OnLeaveLogic_Target.VariableGroup);
                    performer.Phase = EPhase.Exiting;
                    a_stageC.Performers[a_performerIndex] = performer;
                    return true;
                case EPhase.Exiting:
                    if (!LogicSystem.IsIdle(performer.ActorId)) return false;
                    ActionStageHelper.DetachPerformer(ref a_stageC, performer.ActorId);
                    a_stageC.CalculateCounts(false);
                    return true;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}
