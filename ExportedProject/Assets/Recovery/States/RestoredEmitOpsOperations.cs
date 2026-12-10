using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.GridEmit;
using Core.Actors.GridEmit.Operations;
using Core.Actors.GridEmit.PassiveOperations;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Common;
using Core.Common.Data;
using Core.Feelings;
using Core.Feelings.Logic;
using Core.Grids;
using Core.Managers;
using Core.Sim.Systems;
using Core.Stats;
using Core.Tools.Extensions;
using Core.Visuals;
using UnityEngine;
using FeelingRef = Core.Common.Data.DataSource<Core.Common.Data.DataSourceValue<Core.Feelings.FeelingsDataSource.Feeling>.Data>.Ref;

namespace GGT.Recovery.States {
    // Core.Actors.GridEmit.Operations.GridEmit_* and PassiveOperations.GridEmitPassive_* Apply methods, translated from
    // isil-annotated/GridEmit_*.txt / GridEmitPassive_*.txt and their objdis output.
    public static class RestoredEmitOpsOperations {
        const string Ops = "Core.Actors.GridEmit.Operations.";
        const string Passive = "Core.Actors.GridEmit.PassiveOperations.";

        // Player-driven emissions may overfill: the source is a player, or a tool held by a player.
        static bool ClampForSource(bool a_allowPlayerToOverfill, int a_sourceActorId) {
            if (!a_allowPlayerToOverfill) return true;
            if (a_sourceActorId >= 1 && a_sourceActorId <= 4) return false;
            if (ToolModule.Component.Components.TryGet(a_sourceActorId, out ToolModule.Component toolC)
                && (uint)(toolC.InteractorId - 1) <= 3u) return false;
            return true;
        }

        // ---------------- operations ----------------

        [Restores(Ops + "GridEmit_Stink", "Apply")]
        public static bool Stink_Apply(GridEmit_Stink self, CalendarTime a_time, int a_targetActorId, int a_sourceActorId, Vector2 a_heading, float a_strength) {
            if (!StinkReceiverModule.Component.Components.TryGet(a_targetActorId, out StinkReceiverModule.Component receiverC)) return false;
            if (!StinkProviderModule.Component.Components.TryGet(a_sourceActorId, out StinkProviderModule.Component providerC)) return false;
            if (receiverC.TryStink(a_time.MinuteCount, ref providerC, out bool _, out int _))
                receiverC.Commit(true);
            return true;
        }

        // Native inlines StinkReceiverModule.Component.TryClean(minute, source).
        [Restores(Ops + "GridEmit_Clean", "Apply")]
        public static bool Clean_Apply(GridEmit_Clean self, CalendarTime a_time, int a_targetActorId, int a_sourceActorId, Vector2 a_heading, float a_strength) {
            if (!StinkReceiverModule.Component.Components.TryGet(a_targetActorId, out StinkReceiverModule.Component receiverC)) return false;
            int minute = a_time.MinuteCount;
            var state = receiverC.CleanState;
            bool pendingOrClean = state == StinkReceiverModule.Component.ECleanState.PendingClean || state == StinkReceiverModule.Component.ECleanState.Clean;
            if (pendingOrClean && receiverC.LastCleanTime == minute) return true;
            receiverC.LastCleanTime = minute;
            receiverC.LastCleanSource = a_sourceActorId;
            receiverC.CleanState = state != StinkReceiverModule.Component.ECleanState.Clean
                ? StinkReceiverModule.Component.ECleanState.PendingClean : state;
            receiverC.Commit(true);
            return true;
        }

        [Restores(Ops + "GridEmit_Wet", "Apply")]
        public static bool Wet_Apply(GridEmit_Wet self, CalendarTime a_time, int a_targetActorId, int a_sourceActorId, Vector2 a_heading, float a_strength) {
            if (!WetModule.Component.Components.TryGet(a_targetActorId, out WetModule.Component wetC)) return false;
            if (!wetC.IsWet) {
                wetC.IsWet = true;
                wetC.Commit(true);
            }
            return true;
        }

        [Restores(Ops + "GridEmit_DestroyActors", "Apply")]
        public static bool DestroyActors_Apply(GridEmit_DestroyActors self, CalendarTime a_time, int a_targetActorId, int a_sourceActorId, Vector2 a_heading, float a_strength) {
            if (GridEmit_DestroyActors.__f_m_usePFX(self))
                PFXHelper.TriggerAtActorPosition(GridEmit_DestroyActors.__f_m_particleAsset(self), a_targetActorId, GridEmit_DestroyActors.__f_m_localPosOffset(self), null);
            SingletonManager<ActorManager>.Instance.DestroyActor(a_targetActorId, false);
            return true;
        }

        // Custom amount scales with strength (x1000 = stat decimal units); provides-based amounts come from the source.
        [Restores(Ops + "GridEmit_Stat", "Apply")]
        public static bool Stat_Apply(GridEmit_Stat self, CalendarTime a_time, int a_targetActorId, int a_sourceActorId, Vector2 a_heading, float a_strength) {
            if (!StatModule.Component.Components.TryGet(a_targetActorId, out StatModule.Component statC)) return false;
            int amount = !GridEmit_Stat.__f_m_useProvides(self)
                ? Mathf.FloorToInt(GridEmit_Stat.__f_m_customAmount(self) * a_strength * 1000f)
                : StatHelpers.GetProvides(a_sourceActorId, self.Stat, true);
            bool clamp = ClampForSource(GridEmit_Stat.__f_m_allowPlayerToOverfill(self), a_sourceActorId);
            if (!GridEmit_Stat.__f_m_applyAllAtOnce(self)) {
                StatCalculator.AddRawValueOverTime(ref statC, a_sourceActorId, a_time, self.Stat, amount, out int _, clamp);
            } else {
                int raw = statC.GetRawStatValue(self.Stat, true);
                statC.SetRawStatValue(self.Stat, raw + amount, true);
            }
            StatModule.Component.Components.Commit(statC, true);
            return true;
        }

        [Restores(Ops + "GridEmit_StatCollection", "Apply")]
        public static bool StatCollection_Apply(GridEmit_StatCollection self, CalendarTime a_time, int a_targetActorId, int a_sourceActorId, Vector2 a_heading, float a_strength) {
            if (!StatModule.Component.Components.TryGet(a_targetActorId, out StatModule.Component statC)) return false;
            StatType[] stats = GridEmit_StatCollection.__f_m_statTypeCollection(self).m_collection;
            int change = 0;
            for (int i = 0; i < stats.Length; i++) {
                StatType stat = stats[i];
                int provides = StatHelpers.GetProvides(a_sourceActorId, stat, true);
                if (provides == 0) continue;
                bool clamp = ClampForSource(GridEmit_StatCollection.__f_m_allowPlayerToOverfill(self), a_sourceActorId);
                StatCalculator.AddRawValueOverTime(ref statC, a_sourceActorId, a_time, stat, provides, out change, clamp);
                StatModule.Component.Components.Commit(statC, true);
            }
            return true;
        }

        // Cooldown: a feeling already felt within m_cooldownInMinutes is not added again.
        [Restores(Ops + "GridEmit_Feeling", "Apply")]
        public static bool Feeling_Apply(GridEmit_Feeling self, CalendarTime a_time, int a_targetActorId, int a_sourceActorId, Vector2 a_heading, float a_strength) {
            if (!FeelingsModule.Component.Components.TryGet(a_targetActorId, out FeelingsModule.Component _)) return false;
            FeelingRef feeling = GridEmit_Feeling.__f_m_feeling(self);
            if (GridEmit_Feeling.__f_m_useFeelingsProvider(self)
                && SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_sourceActorId, out Actor source)) {
                FeelingsProviderModule provider = Actor.__f_m_actorType(source).GetModule<FeelingsProviderModule>();
                if (provider != null && provider.TryGetFeeling(FeelingsProviderModule.EEventType.OnSuccess, out FeelingRef providerFeeling))
                    feeling = providerFeeling;
            }
            int cooldownSeconds = GridEmit_Feeling.__f_m_cooldownInMinutes(self) * 60;
            if (FeelingsModule.Component.HasFelt(a_targetActorId, a_time.TotalTimeInSeconds, feeling, out double timeSince)
                && (double)cooldownSeconds >= timeSince)
                return false;
            FeelingsModule.Component.AddFeeling(a_targetActorId, a_sourceActorId, a_time, feeling);
            if (GridEmit_Feeling.__f_m_andProcess(self))
                FeelingsLogic.ProcessFeelings(a_targetActorId, a_sourceActorId, GridEmit_Feeling.__f_m_data(self), a_time, out _);
            return true;
        }

        // Runs the variable group's logic on the target (owner = target when SendFromTarget, else the source).
        [Restores(Ops + "GridEmit_Action", "Apply")]
        public static bool Action_Apply(GridEmit_Action self, CalendarTime a_time, int a_targetActorId, int a_sourceActorId, Vector2 a_heading, float a_strength) {
            if (!self.IsValidTarget(a_targetActorId)) return false;
            if (Actor.IsChildOf(a_targetActorId, a_sourceActorId)) return false;
            if (Actor.IsChildOf(a_sourceActorId, a_targetActorId)) return false;
            if (self.Condition != null && !self.Condition.Condition.Group.Evaluate(a_sourceActorId, a_targetActorId)) return false;
            if (!self.CanStack && LogicSystem.IsExecuting(self.VariableGroup, a_targetActorId)) return false;
            if (!self.Additive && !LogicSystem.CanInterrupt(a_targetActorId)) return false;
            int owner = self.SendFromTarget ? a_targetActorId : a_sourceActorId;
            if (LogicSystem.TrySetupLogic(-1, owner, a_targetActorId, self.VariableGroup.VariableGroup, out Core.Actors.Components.LogicComponent logicC)) {
                if (!self.Additive) LogicSystem.TerminateAll(a_targetActorId, true, true);
                LogicSystem.Execute(owner, a_targetActorId, logicC);
                return true;
            }
            if (logicC.Blackboard != null) logicC.Blackboard.ReturnToPool();
            return false;
        }

        // Same rules as ActorTypeSelector.IsValid plus: no child actors, needs an ActionsModule, IgnoreTargets win.
        [Restores(Ops + "GridEmit_Action", "IsValidTarget")]
        public static bool Action_IsValidTarget(GridEmit_Action self, int a_targetActorId) {
            if (Actor.ActorHasParent(a_targetActorId)) return false;
            if (!ActionsModule.Component.Components.TryGet(a_targetActorId, out ActionsModule.Component _)) return false;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_targetActorId, out Actor actor)) return false;
            if (self.IgnoreTargets != null && self.IgnoreTargets.Length != 0
                && System.Linq.Enumerable.Contains(self.IgnoreTargets, Actor.__f_m_actorType(actor))) return false;
            if (self.SpecificTargets != null && self.SpecificTargets.Length != 0)
                return System.Linq.Enumerable.Contains(self.SpecificTargets, Actor.__f_m_actorType(actor));
            Type type = SingletonManager<ActorManager>.Instance.GetActorType(a_targetActorId).GetType();
            if (self.ExcludeTargets != null && self.ExcludeTargets.Length != 0) {
                for (int i = 0; i < self.ExcludeTargets.Length; i++) {
                    Type excluded = self.ExcludeTargets[i].Type; // approx: native reads the cached m_type field
                    if (type == excluded || type.InheritsFrom(excluded)) return false;
                }
            }
            if (self.ValidTargets != null && self.ValidTargets.Length != 0) {
                for (int i = 0; i < self.ValidTargets.Length; i++) {
                    Type valid = self.ValidTargets[i].Type; // approx: native reads the cached m_type field
                    if (type == valid || type.InheritsFrom(valid)) return true;
                }
                return false;
            }
            return true;
        }

        // ---------------- passive operations ----------------

        // Dirties the maintenance cell m_projectDistance ahead of the source.
        [Restores(Passive + "GridEmitPassive_DirtyCells", "Apply")]
        public static bool DirtyCells_Apply(GridEmitPassive_DirtyCells self, CalendarTime a_time, int a_sourceActorId, Vector3 a_heading) {
            if (!PositionModule.Component.Components.TryGet(a_sourceActorId, out PositionModule.Component posC)) return false;
            ref PositionModule.Component.LevelPosition levelPos = ref PositionModule.Component.__f_m_levelPosition(ref posC);
            Vector3 position = levelPos.WorldPosition + a_heading.normalized * GridEmitPassive_DirtyCells.__f_m_projectDistance(self);
            MaintenanceSystem.Instance.DirtyCell(PositionModule.Component.LevelPosition.__f_m_level(ref levelPos), position, GridEmitPassive_DirtyCells.__f_m_dirtyAmount(self));
            return true;
        }

        // Destroys every actor of ActorType in the cell one unit ahead of the source (heading normalised, y ignored).
        [Restores(Passive + "GridEmitPassive_DestroyActor", "Apply")]
        public static bool DestroyActor_Apply(GridEmitPassive_DestroyActor self, CalendarTime a_time, int a_sourceActorId, Vector3 a_heading) {
            if (!PositionModule.Component.Components.TryGet(a_sourceActorId, out PositionModule.Component posC)) return false;
            ref PositionModule.Component.LevelPosition levelPos = ref PositionModule.Component.__f_m_levelPosition(ref posC);
            Vector3 world = levelPos.WorldPosition;
            Vector3 direction = a_heading.normalized;
            float x = world.x + direction.x;
            float z = world.z + direction.z;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[PositionModule.Component.LevelPosition.__f_m_level(ref levelPos).LevelIndex];
            if (!grid.TryGetCellAtCoord(new Vector2Int(Mathf.FloorToInt(x), Mathf.FloorToInt(z)), out GridCell cell)) return false;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> toDestroy)) {
                foreach (int actorId in cell.Actors) {
                    if (toDestroy.Contains(actorId)) continue;
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                    if (Actor.__f_m_actorType(actor) == GridEmitPassive_DestroyActor.__f_ActorType(self)) toDestroy.Add(actorId);
                }
                foreach (int actorId in toDestroy) {
                    if (GridEmitPassive_DestroyActor.__f_m_usePFX(self))
                        PFXHelper.TriggerAtActorPosition(GridEmitPassive_DestroyActor.__f_m_particleAsset(self), actorId, GridEmitPassive_DestroyActor.__f_m_localPosOffset(self), null);
                    SingletonManager<ActorManager>.Instance.DestroyActor(actorId, false);
                }
            }
            return true;
        }
    }
}
