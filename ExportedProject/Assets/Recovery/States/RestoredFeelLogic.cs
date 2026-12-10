using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Categories;
using Core.Actors.Types;
using Core.Calendar;
using Core.Common.Data;
using Core.Feelings;
using Core.Feelings.ExitChecks;
using Core.Feelings.Logic;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables.Types;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC;
using Core.NPC.Traits;
using Core.Progression;
using Core.Serialization;
using Core.Stats;
using UnityEngine;
using FL_FeelingRef = Core.Common.Data.DataSource<Core.Common.Data.DataSourceValue<Core.Feelings.FeelingsDataSource.Feeling>.Data>.Ref;
using FL_FeelingsC = Core.Feelings.FeelingsModule.Component;
using FL_EFeeling = Core.Feelings.FeelingsDataSource.EFeeling;
using FL_State = Core.Feelings.Logic.FeelingsLogic.LogicStateData;
using FL_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using FL_MoveC = Core.Actors.Modules.MoveableModule.Component;
using FL_PosC = Core.Actors.Modules.PositionModule.Component;
using FL_EventC = Core.Actors.Modules.ActorEventModule.Component;

namespace GGT.Recovery.States {
    // How a visitor's stay is scored when they leave town, and the logic elements that drive feelings.
    //
    //   LogicElement_AddFeeling       FeelingsModule.Component.AddFeeling (+ optional FeelingsLogic.ProcessFeelings)
    //   LogicElement_ProcessFeelings  FeelingsLogic.ProcessFeelings
    //   LogicElement_DoExitScore      FeelingsLogic.ProcessExitScore -> GameData_Feelings.GetExitScore -> ExitScore.IsPass
    //                                 (ExitScore.GetMetDesires -> CheckExitValue -> IExitValue.IsMet -> the exit checks)
    //
    // All three elements share FeelingsLogic.LogicStateData: once FeelingsLogic.DoProcessData has started an emote
    // (a delay) and / or an actor event, the element keeps returning "not finished" until the delay ran out and the
    // event is no longer bound on the agent.
    //
    // approx (whole file): where native reads a component collection through a module-level static getter
    // (MoveableModule / PositionModule / ActorEventModule `Components`) the component's own static `Components` field
    // is used: the getters return that same object.

    // Core.Feelings.ExitScore (ISIL ExitScore.txt). ToString (debug text, 2251 lines) is not restored.
    public static class RestoredFeelLogicExitScore {
        const string ES = "Core.Feelings.ExitScore";

        // A capped mood decides on its own (bottom of the range fails, top passes). Otherwise more than half of the
        // checked desires must be met (0x184807F40 = 0.5f) and the overall feeling must not be negative.
        [Restores(ES, "get_IsPass")]
        public static bool get_IsPass(ref ExitScore self) {
            if (self.MoodCapReached) {
                if (self.MoodRange.Min >= self.Mood) return false;
                if (self.Mood >= self.MoodRange.Max) return true;
            }
            (int met, int total) = self.GetMetDesires();
            if (met == 0 && total > 0) return false;
            if ((float)total * 0.5f >= (float)met) return false;
            return self.OverallFeeling >= FL_EFeeling.Neutral;
        }

        [Restores(ES, "GetRemainingDesires", IsStatic = true)]
        public static void GetRemainingDesires(int a_actorId, CalendarTime a_time, ref List<StatType> a_remainingDesires, out bool a_allEarlyDesiresMet) {
            if (GameData_Feelings.Data.GetExitScore(a_actorId, a_time, out ExitScore score)) {
                score.GetRemainingDesires(ref a_remainingDesires, out a_allEarlyDesiresMet);
                return;
            }
            a_remainingDesires.AddRange(GlobalVars_Stats.GetDesireStats(a_actorId));
            a_allEarlyDesiresMet = false;
        }

        // The value that decides a desire: the archetype's override for that stat if it has one, else the stat itself
        // (StatType_Desire implements IExitValue). With a_checkExitValue the result is the value's CheckExitValue flag.
        [Restores(ES, "CheckExitValue")]
        public static bool CheckExitValue(ref ExitScore self, StatType a_stat, bool a_checkExitValue, out IExitValue a_value) {
            a_value = null;
            bool found = false;
            if (self.Archetype != null && self.Archetype.ExitCheckOverrides != null) {
                ExitCheckOverride[] overrides = self.Archetype.ExitCheckOverrides;
                for (int i = 0; i < overrides.Length; i++) {
                    ExitCheckOverride entry = overrides[i];
                    if (entry.Stat == a_stat) {
                        a_value = entry;
                        found = true;
                        break;
                    }
                }
            }
            if (!found) {
                IExitValue value = a_stat as IExitValue;
                if (value == null) return false;
                a_value = value;
            }
            if (!a_checkExitValue) return true;
            return a_value.CheckExitValue;
        }

        // Desires still to be satisfied: every checked desire that is not an early-exit value, or is not met yet.
        [Restores(ES, "GetRemainingDesires", IsStatic = false)]
        public static void GetRemainingDesires(ref ExitScore self, ref List<StatType> a_remainingDesires, out bool a_allEarlyDesiresMet) {
            a_allEarlyDesiresMet = false;
            int checkedCount = 0;
            int metCount = 0;
            StatType[] desires = self.CustomDesires;
            for (int i = 0; i < desires.Length; i++) {
                StatType stat = desires[i];
                if (!self.CheckExitValue(stat, true, out IExitValue value)) continue;
                checkedCount++;
                if (value.IsEarlyExitValue && value.IsMet(stat, ref self)) {
                    metCount++;
                    continue;
                }
                a_remainingDesires.Add(stat);
            }
            a_allEarlyDesiresMet = checkedCount == metCount;
        }

        // (met, checked) over the desires whose exit value is checked.
        [Restores(ES, "GetMetDesires")]
        public static ValueTuple<int, int> GetMetDesires(ref ExitScore self) {
            int met = 0;
            int checkedCount = 0;
            StatType[] desires = self.CustomDesires;
            for (int i = 0; i < desires.Length; i++) {
                StatType stat = desires[i];
                if (!self.CheckExitValue(stat, true, out IExitValue value)) continue;
                checkedCount++;
                if (value.IsMet(stat, ref self)) met++;
            }
            return (met, checkedCount);
        }
    }

    // Core.Feelings.Logic.FeelingsLogic and FeelingsLogic+LogicStateData (ISIL FeelingsLogic.txt,
    // FeelingsLogic_NestedType_LogicStateData.txt).
    public static class RestoredFeelLogic {
        const string FL = "Core.Feelings.Logic.FeelingsLogic";
        const string LSD = FL + "/LogicStateData";

        [Restores(FL, ".cctor")]
        public static void Cctor() {
            FeelingsLogic.DEFAULT_DATA = new FeelingsLogic.ProcessData { FaceFront = true, DoEvent = true, DoEmote = true };
        }

        [Restores(FL, "get_ADD_COLOUR")]
        public static Color get_ADD_COLOUR() => new Color(0.42f, 0.56f, 0.24f, 1f);

        [Restores(FL, "get_PROCESS_COLOUR")]
        public static Color get_PROCESS_COLOUR() => new Color(0.56f, 0.75f, 0.33f, 1f);

        // A tourist leaves: EGO from the share of positive feelings, a leaderboard rank for a passed stay (host only),
        // otherwise the unmet desires are turned into feelings; then the day's stats, the TOURIST_EXIT event and the
        // thumbs up / down reaction.
        [Restores(FL, "ProcessExitScore")]
        public static bool ProcessExitScore(int a_day, int a_agentId, CalendarTime a_time, out FL_State a_logicData) {
            a_logicData = default;
            if (!GameData_Feelings.Data.GetExitScore(a_agentId, a_time, out ExitScore score)) return false;
            float positiveRatio = score.Tally == 0 ? 0f : (float)score.PositiveTally / (float)score.Tally;
            int ego = SingletonManager<GameDataManager>.Instance.m_leaderboard.GetEGO(positiveRatio);
            GameData_EGO.AddEgo(ego);
            if (score.IsPass && SingletonManager<GameDataManager>.Instance.m_leaderboard is LeaderboardSO.HostInstance host) {
                host.AddRank(1);
            } else {
                // FeelingsDataSource.DataSource, inlined in native
                GlobalDataCollection.Get().GetFirstSource<FeelingsDataSource>().ProcessUnmetDesires(a_agentId, a_time, ref score);
            }
            FL_EFeeling result = score.IsPass ? FL_EFeeling.Positive : FL_EFeeling.Negative;
            DailyStats.OnExitScore(a_day, score, ego); // inlined in native
            GameEvent_ActorAction.Trigger(GameEventTypes.GGT_GameEvents_ActorAction.TOURIST_EXIT, a_agentId, a_agentId, a_agentId, (int)result);
            a_logicData = default;
            FeelingsLogic.DoProcessData(a_agentId, FeelingsLogic.DEFAULT_DATA, result, ref a_logicData);
            return true;
        }

        [Restores(FL, "ProcessFeelings")]
        public static bool ProcessFeelings(int a_agent, int a_owner, FeelingsLogic.ProcessData a_data, CalendarTime a_time, out FL_State a_logicData) {
            a_logicData = default;
            if (!FL_FeelingsC.ProcessFeelings(a_agent, a_owner, a_time, out FL_EFeeling result, out FL_FeelingRef _)) return false;
            DailyStats.AddInteraction(a_time.DayCount, result, true); // inlined in native
            GameEvent_ActorAction.Trigger(GameEventTypes.GGT_GameEvents_ActorAction.PROCESS_FEELINGS, a_agent, a_agent, a_owner, (int)result);
            FeelingsLogic.DoProcessData(a_agent, a_data, result, ref a_logicData);
            return true;
        }

        // The visible reaction to a feeling: turn to face the camera (look one unit towards -z), play a random emote
        // of the feeling (the element then waits at least 1 second, 0x184808048) and bind the feeling's actor event.
        [Restores(FL, "DoProcessData")]
        public static void DoProcessData(int a_agent, FeelingsLogic.ProcessData a_data, FL_EFeeling a_result, ref FL_State a_logicData) {
            if (a_data.FaceFront && ActionMapModule.IsInRootMap(a_agent)) {
                FL_MoveC moveC = FL_MoveC.Components.Get(a_agent);
                FL_PosC posC = FL_PosC.Components.Get(a_agent);
                if (moveC.m_moveType != FL_MoveC.MoveType.STATIONARY) {
                    moveC.ClearMovement();
                    moveC.Commit(true);
                }
                Vector3 position = posC.GridWorldPosition;
                moveC.SetLookAt(new Vector3(position.x, position.y, position.z - 1f)); // SetLookAt is inlined in native
                moveC.Commit(true);
            }
            if (a_data.DoEmote) {
                FeelingsDataSource source = GlobalDataCollection.Get().GetFirstSource<FeelingsDataSource>();
                if (source.TryGetEmote(a_result, out NPCEmoteSO emote)) { // inlined in native
                    emote.TriggerEmoteEvent(a_agent, -1f, -1f);
                    a_logicData.SetDelay(1f); // inlined in native
                }
            }
            if (a_data.DoEvent) {
                FeelingsDataSource source = GlobalDataCollection.Get().GetFirstSource<FeelingsDataSource>();
                if (source.TryGetEvent(a_result, out ActorEventSO actorEvent) // inlined in native
                    && FL_EventC.Components.TryGet(a_agent, out FL_EventC eventC)) {
                    eventC.BindNewAction(actorEvent, actorEvent.DefaultFadeValue, false);
                    a_logicData.SetEvent(actorEvent);
                }
            }
        }

        // The feeling an actor really gets for a_feeling: a trait may replace it, then the archetype's custom feelings.
        [Restores(FL, "GetFeelingForActor")]
        public static FL_FeelingRef GetFeelingForActor(int a_agentId, int a_ownerId, FL_FeelingRef a_feeling) {
            if (Trait_ModifyFeeling.TryModifyFeeling(a_agentId, a_ownerId, a_feeling, out FL_FeelingRef modified)) return modified;
            if (NPCArchetypeSO.TryGetArchetype(a_agentId, out NPCArchetypeSO archetype) && archetype.CustomFeelings != null) {
                PersonalisedFeeling[] custom = archetype.CustomFeelings;
                for (int i = 0; i < custom.Length; i++) {
                    if (custom[i].TryModifyFeeling(a_agentId, a_ownerId, a_feeling, out modified)) return modified;
                }
            }
            return a_feeling;
        }

        [Restores(FL, "TryModifyFeeling")]
        public static bool TryModifyFeeling(int a_agentId, int a_ownerId, FL_FeelingRef a_feeling, out FL_FeelingRef a_modifiedFeeling) {
            if (Trait_ModifyFeeling.TryModifyFeeling(a_agentId, a_ownerId, a_feeling, out a_modifiedFeeling)) return true;
            if (NPCArchetypeSO.TryGetArchetype(a_agentId, out NPCArchetypeSO archetype) && archetype.CustomFeelings != null) {
                PersonalisedFeeling[] custom = archetype.CustomFeelings;
                for (int i = 0; i < custom.Length; i++) {
                    if (custom[i].TryModifyFeeling(a_agentId, a_ownerId, a_feeling, out a_modifiedFeeling)) return true;
                }
            }
            a_modifiedFeeling = default;
            return false;
        }

        // ---------------------------------------------------------------- FeelingsLogic.LogicStateData

        [Restores(LSD, "Serialize")]
        public static void State_Serialize(ref FL_State self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // The bound actor event is not saved.
        [Restores(LSD, "SerializeChild")]
        public static void State_SerializeChild(ref FL_State self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.LogicId, 0);
            a_serializer.AddBool(14, ref self.IsSet, false);
            a_serializer.AddFloat(14, ref self.DelayTime, 0f);
        }

        [Restores(LSD, "SetDefaultValues")]
        public static void State_SetDefaultValues(ref FL_State self) { }

        [Restores(LSD, "CopyFrom")]
        public static void State_CopyFrom(ref FL_State self, ref FL_State a_data) {
            self.IsSet = a_data.IsSet;
            self.LogicId = a_data.LogicId;
            self.DelayTime = a_data.DelayTime;
            self.ActorEvent = a_data.ActorEvent;
        }

        // Only ever raises the delay.
        [Restores(LSD, "SetDelay")]
        public static void State_SetDelay(ref FL_State self, float a_value) {
            if (self.DelayTime > a_value) return;
            self.DelayTime = a_value;
            self.IsSet = true;
        }

        [Restores(LSD, "SetEvent")]
        public static void State_SetEvent(ref FL_State self, ActorEventSO a_event) {
            if (a_event == null) return;
            self.ActorEvent = a_event;
            self.IsSet = true;
        }

        // Finished once the delay ran out, the started logic's actor is gone and the agent no longer plays the event.
        [Restores(LSD, "Execute")]
        public static bool State_Execute<T>(ref FL_State self, T a_owner, TimeManager.LocalTimeTicker a_time) where T : ILogicOwner {
            if (self.DelayTime > 0f) {
                self.DelayTime -= Mathf.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).LastDeltaMinutes);
                return false;
            }
            if (self.LogicId > 0 && SingletonManager<ActorManager>.Instance.HasActor(self.LogicId, true)) return false;
            if (self.ActorEvent != null
                && FL_EventC.Components.TryGet(a_owner.Agent, out FL_EventC eventC)
                && eventC.HasEvent(self.ActorEvent)) return false;
            return true;
        }
    }

    // Core.Feelings.Logic.LogicElement_AddFeeling / _DoExitScore / _ProcessFeelings (ISIL LogicElement_*.txt). The
    // Execute bodies read are the LogicComponent instantiations (Agent +48, Owner +44).
    public static class RestoredFeelLogicElements {
        const string AF = "Core.Feelings.Logic.LogicElement_AddFeeling";
        const string DES = "Core.Feelings.Logic.LogicElement_DoExitScore";
        const string PF = "Core.Feelings.Logic.LogicElement_ProcessFeelings";

        // ---------------------------------------------------------------- LogicElement_AddFeeling

        [Restores(AF, ".ctor")]
        public static void AddFeeling_Ctor(LogicElement_AddFeeling self) {
            LogicElement_AddFeeling.__f_m_owner(self) = new VariableActor.Ref(VariableActor.Ref.EType.Owner);
        }

        [Restores(AF, "get_Colour")]
        public static Color AddFeeling_get_Colour(LogicElement_AddFeeling self) =>
            LogicElement_AddFeeling.__f_m_andProcess(self) ? FeelingsLogic.PROCESS_COLOUR : FeelingsLogic.ADD_COLOUR;

        [Restores(AF, "CanTerminateInternal")]
        public static bool AddFeeling_CanTerminateInternal<T>(LogicElement_AddFeeling self, T a_owner, FL_ExecState a_state) where T : ILogicOwner => false;

        [Restores(AF, "CanExecute")]
        public static bool AddFeeling_CanExecute<T>(LogicElement_AddFeeling self, T a_owner) where T : ILogicOwner => true;

        // Adds a feeling about m_owner to the agent: the element's own feeling, or the consume feeling of the item's
        // category, or the feeling of the owner type's FeelingsProviderModule (success event).
        [Restores(AF, "Execute")]
        public static bool AddFeeling_Execute<T>(LogicElement_AddFeeling self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!FL_FeelingsC.Components.TryGet(a_owner.Agent, out FL_FeelingsC _)) {
                a_success = true;
                return true;
            }
            ref FL_State state = ref self.GetStateDataRef(a_owner);
            if (state.IsSet) {
                bool finished = state.Execute(a_owner, a_time);
                a_success = true;
                return finished;
            }
            FL_FeelingRef feeling = LogicElement_AddFeeling.__f_m_feeling(self);
            int ownerId = LogicElement_AddFeeling.__f_m_owner(self).GetValue(a_owner);
            if (LogicElement_AddFeeling.__f_m_getFeelingsFromItem(self)) {
                if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(ownerId, out Actor actor)
                    && Actor.__f_m_actorType(actor) is ItemActorType itemType
                    && itemType.ItemCategory.TryResolve(out ActorCategoryCollection_Items.Data category)
                    && category.OverrideConsumeFeeling) {
                    feeling = category.ConsumeFeeling;
                }
            }
            if (LogicElement_AddFeeling.__f_m_useFeelingsProvider(self)) {
                FeelingsProviderModule provider = SingletonManager<ActorManager>.Instance.GetActorType(ownerId).GetModule<FeelingsProviderModule>();
                if ((object)provider != null && provider.TryGetFeeling(FeelingsProviderModule.EEventType.OnSuccess, out FL_FeelingRef provided)) {
                    feeling = provided;
                }
            }
            FL_FeelingsC.AddFeeling(a_owner.Agent, ownerId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), feeling);
            if (LogicElement_AddFeeling.__f_m_andProcess(self)) {
                if (FeelingsLogic.ProcessFeelings(a_owner.Agent, ownerId, LogicElement_AddFeeling.__f_m_data(self),
                        TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), out FL_State data) && data.IsSet) {
                    state = data;
                    a_success = true;
                    return false;
                }
            }
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- LogicElement_DoExitScore

        // Native constructor only chains to LogicElementBase..ctor.
        [Restores(DES, ".ctor")]
        public static void DoExitScore_Ctor(LogicElement_DoExitScore self) { }

        [Restores(DES, "get_Colour")]
        public static Color DoExitScore_get_Colour(LogicElement_DoExitScore self) => FeelingsLogic.PROCESS_COLOUR;

        [Restores(DES, "CanExecute")]
        public static bool DoExitScore_CanExecute<T>(LogicElement_DoExitScore self, T a_owner) where T : ILogicOwner => true;

        [Restores(DES, "CanTerminateInternal")]
        public static bool DoExitScore_CanTerminateInternal<T>(LogicElement_DoExitScore self, T a_owner, FL_ExecState a_state) where T : ILogicOwner => false;

        // Scores the agent's stay; the reaction is held for at least 1.5 seconds (0x3FC00000).
        [Restores(DES, "Execute")]
        public static bool DoExitScore_Execute<T>(LogicElement_DoExitScore self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!FL_FeelingsC.Components.TryGet(a_owner.Agent, out FL_FeelingsC _)) {
                a_success = true;
                return true;
            }
            ref FL_State state = ref self.GetStateDataRef(a_owner);
            if (state.IsSet) {
                bool finished = state.Execute(a_owner, a_time);
                a_success = true;
                return finished;
            }
            CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
            if (!FeelingsLogic.ProcessExitScore(time.DayCount, a_owner.Agent, time, out FL_State data)) {
                a_success = true;
                return true;
            }
            data.DelayTime = 1.5f;
            state = data;
            a_success = true;
            return false;
        }

        // ---------------------------------------------------------------- LogicElement_ProcessFeelings

        // Native constructor only chains to LogicElementBase..ctor.
        [Restores(PF, ".ctor")]
        public static void ProcessFeelings_Ctor(LogicElement_ProcessFeelings self) { }

        [Restores(PF, "get_Colour")]
        public static Color ProcessFeelings_get_Colour(LogicElement_ProcessFeelings self) => FeelingsLogic.PROCESS_COLOUR;

        [Restores(PF, "CanExecute")]
        public static bool ProcessFeelings_CanExecute<T>(LogicElement_ProcessFeelings self, T a_owner) where T : ILogicOwner => true;

        [Restores(PF, "CanTerminateInternal")]
        public static bool ProcessFeelings_CanTerminateInternal<T>(LogicElement_ProcessFeelings self, T a_owner, FL_ExecState a_state) where T : ILogicOwner => false;

        [Restores(PF, "Execute")]
        public static bool ProcessFeelings_Execute<T>(LogicElement_ProcessFeelings self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!FL_FeelingsC.Components.TryGet(a_owner.Agent, out FL_FeelingsC _)) {
                a_success = true;
                return true;
            }
            ref FL_State state = ref self.GetStateDataRef(a_owner);
            if (state.IsSet) {
                bool finished = state.Execute(a_owner, a_time);
                a_success = true;
                return finished;
            }
            if (FeelingsLogic.ProcessFeelings(a_owner.Agent, a_owner.Owner, LogicElement_ProcessFeelings.__f_m_data(self),
                    TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), out FL_State data) && data.IsSet) {
                state = data;
                a_success = true;
                return false;
            }
            a_success = true;
            return true;
        }
    }
}
