using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Calendar;
using Core.Common;
using Core.Conditions;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC.Traits;
using Core.Reactions;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Utils;
using Unity.Profiling;

namespace GGT.Recovery.States {
    // par5 "story" area, part B: Core.Reactions (ReactionSO, ReactionSO.Ref, ReactionSystem, ReactionsModule.Component).
    // Translated from isil-annotated/ReactionSO.txt / ReactionSystem.txt and objdis of Core.Reactions.ReactionSystem.
    public static class P5StoryB {
        const string SO = "Core.Reactions.ReactionSO";
        const string SYS = "Core.Reactions.ReactionSystem";

        // ================================================================ ReactionSO

        [Restores(SO, "get_HasResetCondition")]
        public static bool SO_get_HasResetCondition(ReactionSO self) {
            if (!self.m_resetCondition.Override) return false;
            return OverrideValue<ConditionSO>.__f_m_value(ref self.m_resetCondition) != null;
        }

        [Restores(SO, "CanReset")]
        public static bool SO_CanReset(ReactionSO self, ReactionsModule.Component a_component) {
            if (!self.m_resetCondition.Override) return true;
            // inlined ConditionSO body: Condition.Group.Evaluate(agent, owner)
            return OverrideValue<ConditionSO>.__f_m_value(ref self.m_resetCondition).Condition.Group
                .Evaluate(a_component.ActorId, a_component.ActorId);
        }

        [Restores(SO, "CanTrigger")]
        public static bool SO_CanTrigger(ReactionSO self, ref ReactionsModule.Component a_component, UID a_sourceId, int a_timeInMinutes) {
            if (a_component.LastTriggerTime != null && a_component.LastTriggerTime.TryGetValue(a_sourceId, out int lastTime)) {
                if (self.m_triggerOnce) return false;
                if (self.m_delayBeforeReset.Override
                    && OverrideValue<int>.__f_m_value(ref self.m_delayBeforeReset) + lastTime >= a_timeInMinutes) return false;
                if (a_component.ResetChecks != null && a_component.ResetChecks.Contains(a_sourceId)) return false;
                if (!self.TriggerCondition.Condition.Group.Evaluate(a_component.ActorId, a_component.ActorId)) return false;
                if (self.m_triggerMode != ReactionSO.ETriggerMode.Cancel) return true;
                return LogicSystem.CanInterrupt(a_component.ActorId);
            }
            if (!self.TriggerCondition.Condition.Group.Evaluate(a_component.ActorId, a_component.ActorId)) return false;
            if (self.m_triggerMode != ReactionSO.ETriggerMode.Cancel) return true;
            return LogicSystem.CanInterrupt(a_component.ActorId);
        }

        [Restores(SO, "Trigger")]
        public static void SO_Trigger(ReactionSO self, ref ReactionsModule.Component a_component, UID a_sourceId, int a_timeInMinutes) {
            int actorId = a_component.ActorId;
            if (self.m_triggerMode == ReactionSO.ETriggerMode.Cancel) LogicSystem.TerminateAll(actorId, true, true);
            int logicId = LogicSystem.Execute(0, actorId, actorId, self.Logic.VariableGroup);
            if (a_component.LastTriggerTime == null) a_component.LastTriggerTime = new Dictionary<UID, int>();
            a_component.LastTriggerTime[a_sourceId] = a_timeInMinutes;
            if (a_component.LastReactionIds == null) a_component.LastReactionIds = new Dictionary<UID, int>();
            a_component.LastReactionIds[a_sourceId] = logicId;
        }

        [Restores("Core.Reactions.ReactionSO/Ref", "set_ID")]
        public static void Ref_set_ID(ref ReactionSO.Ref self, UID value) => ReactionSO.Ref.__f_m_id(ref self) = value;

        // ================================================================ ReactionsModule.Component

        [Restores("Core.Reactions.ReactionsModule/Component", "SerializeChild")]
        public static void Component_SerializeChild(ref ReactionsModule.Component self, Serializer a_serializer) {
            a_serializer.AddTallyDictionary(14, ref self.LastTriggerTime, self.LastTriggerTime);
            a_serializer.AddTallyDictionary(14, ref self.LastReactionIds, self.LastReactionIds);
            a_serializer.AddHashSet(14, ref self.ResetChecks, new HashSet<UID>());
        }

        // ================================================================ ReactionSystem

        [Restores(SYS, ".ctor")]
        public static void Sys_Ctor(ReactionSystem self) {
            // base("Reactions"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Reactions";
            self.ProfileMarker = new ProfilerMarker("Reactions System");
        }

        [Restores(SYS, ".cctor")]
        public static void Sys_Cctor() => ReactionSystem.__f_s_traitReactionCache() = new HashSet<ReactionSO.Ref>();

        [Restores(SYS, "TickInternal")]
        public static void Sys_TickInternal(ReactionSystem self) {
            self.Data.ActorCache.Clear();
            ReactionsModule.Component.Components.GetActors(self.Data.ActorCache);
            double totalSeconds = TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).TotalTimeInSeconds;
            int minutes = (int)Math.Floor(totalSeconds / (double)SingletonManager<CalendarManager>.Instance.m_data.SecondsPerMinute);
            foreach (int actorId in self.Data.ActorCache) ReactionSystem.ProcessReactions(actorId, minutes);
        }

        [Restores(SYS, "ProcessReactions")]
        public static void Sys_ProcessReactions(int a_actorId, int a_timeInMinutes) {
            ReactionsModule.Component component = ReactionsModule.Component.Components.Get(a_actorId);
            ReactionSystem.__f_s_traitReactionCache().Clear();
            Trait_Reaction.TryGetReactions(a_actorId, ref ReactionSystem.__f_s_traitReactionCache());
            ReactionSO.Ref[] sourceReactions = component.Source.Reactions;
            if ((sourceReactions == null || sourceReactions.Length == 0) && ReactionSystem.__f_s_traitReactionCache().Count == 0) return;
            bool changed = false;
            if (component.ResetChecks != null) {
                ReactionSystem.ProcessResetChecks(component, ReactionSystem.__f_s_traitReactionCache(), ref changed);
                ReactionSystem.ProcessResetChecks(component, component.Source.Reactions, ref changed);
            }
            if (ReactionSystem.IsExclusiveReactionActive(ref component)) return;
            ReactionSO.Ref[] reactions = component.Source.Reactions;
            if (ReactionSystem.ProcessReactions(true, a_timeInMinutes, ReactionSystem.__f_s_traitReactionCache(), ref component)) return;
            if (ReactionSystem.ProcessReactions(true, a_timeInMinutes, reactions, ref component)) return;
            bool traitChanged = ReactionSystem.ProcessReactions(false, a_timeInMinutes, ReactionSystem.__f_s_traitReactionCache(), ref component);
            bool sourceChanged = ReactionSystem.ProcessReactions(false, a_timeInMinutes, reactions, ref component);
            if (traitChanged || changed || sourceChanged) ReactionsModule.Component.Components.Commit(component, true);
        }

        [Restores(SYS, "ProcessReactions")]
        public static bool Sys_ProcessReactions(bool a_processExclusive, int a_timeInMinutes, HashSet<ReactionSO.Ref> a_reactions,
            ref ReactionsModule.Component a_component) {
            bool changed = false;
            foreach (ReactionSO.Ref reaction in a_reactions) {
                if (ReactionSystem.ProcessReaction(a_processExclusive, a_timeInMinutes, ref a_component, reaction, ref changed)) return true;
            }
            return changed;
        }

        [Restores(SYS, "ProcessReactions")]
        public static bool Sys_ProcessReactions(bool a_processExclusive, int a_timeInMinutes, ReactionSO.Ref[] a_reactions,
            ref ReactionsModule.Component a_component) {
            bool changed = false;
            for (int i = 0; i < a_reactions.Length; i++) {
                if (ReactionSystem.ProcessReaction(a_processExclusive, a_timeInMinutes, ref a_component, a_reactions[i], ref changed)) return true;
            }
            return changed;
        }

        [Restores(SYS, "ProcessReaction")]
        public static bool Sys_ProcessReaction(bool a_processExclusive, int a_timeInMinutes, ref ReactionsModule.Component a_component,
            ReactionSO.Ref a_reaction, ref bool a_changed) {
            if (a_reaction.Exclusive != a_processExclusive) return false;
            if (!ReactionSystem.ProcessReaction(ref a_component, ReactionSO.Ref.__f_m_id(ref a_reaction), a_reaction.Reaction, a_timeInMinutes))
                return false;
            if (!a_processExclusive) {
                a_changed = true;
                return false;
            }
            ReactionsModule.Component.Components.Commit(a_component, true);
            return true;
        }

        [Restores(SYS, "ProcessResetChecks")]
        public static void Sys_ProcessResetChecks(ref ReactionsModule.Component a_reactionComponent, ref bool a_changed) {
            if (a_reactionComponent.ResetChecks == null) return;
            ReactionSystem.ProcessResetChecks(a_reactionComponent, ReactionSystem.__f_s_traitReactionCache(), ref a_changed);
            ReactionSystem.ProcessResetChecks(a_reactionComponent, a_reactionComponent.Source.Reactions, ref a_changed);
        }

        [Restores(SYS, "ProcessResetChecks")]
        public static void Sys_ProcessResetChecks(ReactionsModule.Component a_reactionComponent, IEnumerable<ReactionSO.Ref> a_reactions,
            ref bool a_changed) {
            foreach (ReactionSO.Ref entry in a_reactions) {
                ReactionSO.Ref reaction = entry;
                UID id = ReactionSO.Ref.__f_m_id(ref reaction);
                if (!a_reactionComponent.ResetChecks.Contains(id)) continue;
                if (!reaction.Reaction.CanReset(a_reactionComponent)) continue;
                a_reactionComponent.ResetChecks.Remove(id);
                a_changed = true;
            }
        }

        [Restores(SYS, "IsExclusiveReactionActive")]
        public static bool Sys_IsExclusiveReactionActive(ref ReactionsModule.Component a_component) {
            if (a_component.LastReactionIds == null) return false;
            foreach (ReactionSO.Ref reaction in ReactionSystem.__f_s_traitReactionCache()) {
                if (ReactionSystem.IsExclusiveReactionActive(ref a_component, reaction)) return true;
            }
            ReactionSO.Ref[] reactions = a_component.Source.Reactions;
            for (int i = 0; i < reactions.Length; i++) {
                if (ReactionSystem.IsExclusiveReactionActive(ref a_component, reactions[i])) return true;
            }
            return false;
        }

        [Restores(SYS, "IsExclusiveReactionActive")]
        public static bool Sys_IsExclusiveReactionActive(ref ReactionsModule.Component a_component, ReactionSO.Ref a_reaction) {
            if (!a_reaction.Exclusive) return false;
            if (!a_component.LastReactionIds.TryGetValue(ReactionSO.Ref.__f_m_id(ref a_reaction), out int logicId)) return false;
            // inlined ActorManager.HasActor(logicId)
            if (SingletonManager<ActorManager>.Instance == null) throw new NullReferenceException();
            if (logicId <= 0) return false;
            if (!ActorComponent.Components.TryGet(logicId, out ActorComponent actorComponent)) return false;
            return !actorComponent.IsDestroyed;
        }

        [Restores(SYS, "ProcessReaction")]
        public static bool Sys_ProcessReaction(ref ReactionsModule.Component a_component, UID a_sourceId, ReactionSO a_reaction,
            int a_timeInMinutes) {
            if (!a_reaction.CanTrigger(ref a_component, a_sourceId, a_timeInMinutes)) return false;
            if (!Trait_Reaction.TryModifyReaction(a_component.ActorId, a_reaction, out bool isModified, out ReactionSO modified)) return false;
            if (!isModified) a_reaction.Trigger(ref a_component, a_sourceId, a_timeInMinutes);
            else modified.Trigger(ref a_component, a_sourceId, a_timeInMinutes);
            // inlined ReactionSO.HasResetCondition
            if (a_reaction.m_resetCondition.Override && OverrideValue<ConditionSO>.__f_m_value(ref a_reaction.m_resetCondition) != null) {
                if (a_component.ResetChecks == null) a_component.ResetChecks = new HashSet<UID>();
                a_component.ResetChecks.Add(a_sourceId);
            }
            return true;
        }
    }
}
