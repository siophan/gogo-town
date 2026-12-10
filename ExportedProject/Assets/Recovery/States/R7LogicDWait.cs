using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Events;
using Core.Actors.Modules;
using Core.Calendar;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Managers;
using Core.Managers.Common;
using Core.Serialization;
using UnityEngine;
using W_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using W_BeatState = Core.GameLogic.Logic.Elements.LogicElement_WaitGameBeat.LogicStateData;
using W_TimeState = Core.GameLogic.Logic.Elements.LogicElement_WaitUntilTime.LogicStateData;
using W_EventC = Core.Actors.Modules.ActorEventModule.Component;

namespace GGT.Recovery.States {
    // Waiting logic elements (ISIL LogicElement_WaitGameBeat / _WaitUntilTime / _WaitActorEventsComplete / _Wait.txt).
    // The bodies read are the LogicComponent instantiations (Owner +44, Agent +48, Blackboard +32).
    public static class R7LogicDWait {
        const string WGB = "Core.GameLogic.Logic.Elements.LogicElement_WaitGameBeat";
        const string WGBSD = WGB + "/LogicStateData";
        const string WUT = "Core.GameLogic.Logic.Elements.LogicElement_WaitUntilTime";
        const string WUTSD = WUT + "/LogicStateData";
        const string WAE = "Core.GameLogic.Logic.Elements.LogicElement_WaitActorEventsComplete";
        const string WAIT = "Core.GameLogic.Logic.Elements.LogicElement_Wait";

        // Editor text shared by Wait / WaitGameBeat: the literal value, or "variable" when the ref reads a blackboard
        // variable.
        static string FloatRefText(string a_format, VariableFloat.Ref a_ref) {
            object value = VariableRef.__f_m_guid(a_ref) > 0 ? (object)"variable" : (object)VariableRef<float>.__f_m_value(a_ref);
            return string.Format(a_format, value);
        }

        // ================================================================ LogicElement_Wait (rest is in RestoredLogicElements.cs)

        [Restores(WAIT, "get_ElementEditorDescription")]
        public static string Wait_get_ElementEditorDescription(LogicElement_Wait self) =>
            FloatRefText("Wait {0}", LogicElement_Wait.__f_m_waitTime(self));

        // ================================================================ LogicElement_WaitGameBeat

        [Restores(WGB, ".ctor")]
        public static void Beat_Ctor(LogicElement_WaitGameBeat self) {
            LogicElement_WaitGameBeat.__f_m_waitBeatTime(self) = new VariableFloat.Ref();
        }

        [Restores(WGB, "get_ElementEditorDescription")]
        public static string Beat_get_ElementEditorDescription(LogicElement_WaitGameBeat self) =>
            FloatRefText("WaitGameBeat {0}", LogicElement_WaitGameBeat.__f_m_waitBeatTime(self));

        [Restores(WGB, "GetLogicData")]
        public static ILogicStateData Beat_GetLogicData(LogicElement_WaitGameBeat self) => default(W_BeatState);

        [Restores(WGB, "CanExecute")]
        public static bool Beat_CanExecute<T>(LogicElement_WaitGameBeat self, T a_owner) where T : ILogicOwner => true;

        [Restores(WGB, "CanTerminateInternal")]
        public static bool Beat_CanTerminateInternal<T>(LogicElement_WaitGameBeat self, T a_owner, W_ExecState a_state) where T : ILogicOwner => true;

        // A beat is m_waitBeatTime game minutes. On the first tick the start is snapped down to the current beat, so the
        // element ends on the next beat boundary.
        [Restores(WGB, "Execute")]
        public static bool Beat_Execute<T>(LogicElement_WaitGameBeat self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            ref W_BeatState state = ref a_owner.Blackboard.GetStateDataRef<W_BeatState>(LogicElementBase.__f_m_id(self));
            float beatMinutes = LogicElement_WaitGameBeat.__f_m_waitBeatTime(self).GetValue(a_owner);
            float beat = (float)CalendarManager.Instance.m_data.SecondsPerMinute * beatMinutes;
            if (!state.Started) {
                state.Started = true;
                double now = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).TotalTimeInSeconds;
                state.StartTime = Math.Floor(now / (double)beat) * (double)beat;
            }
            double total = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).TotalTimeInSeconds;
            a_success = true;
            return (double)beat + state.StartTime <= total;
        }

        [Restores(WGBSD, "Serialize")]
        public static void BeatState_Serialize(ref W_BeatState self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(WGBSD, "SerializeChild")]
        public static void BeatState_SerializeChild(ref W_BeatState self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Started, false);
            a_serializer.AddDouble(14, ref self.StartTime, 0.0);
        }

        [Restores(WGBSD, "SetDefaultValues")]
        public static void BeatState_SetDefaultValues(ref W_BeatState self) { }

        // ================================================================ LogicElement_WaitUntilTime

        [Restores(WUT, ".ctor")]
        public static void Until_Ctor(LogicElement_WaitUntilTime self) {
            LogicElement_WaitUntilTime.__f_m_hours(self) = new VariableInt.Ref();
            LogicElement_WaitUntilTime.__f_m_minutes(self) = new VariableInt.Ref();
        }

        [Restores(WUT, "CanExecute")]
        public static bool Until_CanExecute<T>(LogicElement_WaitUntilTime self, T a_owner) where T : ILogicOwner => true;

        // Waits until the time of day m_hours:m_minutes, tomorrow if that time has already passed when the element
        // starts.
        // approx: the bool(T) call at the start is an rgctx-resolved virtual call; read as this element's CanExecute<T>.
        [Restores(WUT, "Execute")]
        public static bool Until_Execute<T>(LogicElement_WaitUntilTime self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            float timeOfDay = CalendarManager.Instance.m_time.TimeOfDayInSeconds;
            ref W_TimeState state = ref self.GetStateDataRef(a_owner);
            if (!state.Started) {
                int hours = LogicElement_WaitUntilTime.__f_m_hours(self).GetValue(a_owner);
                int minutes = LogicElement_WaitUntilTime.__f_m_minutes(self).GetValue(a_owner);
                CalendarData data = CalendarManager.Instance.m_data;
                state.TargetTime = (hours * data.MinutesPerHour + minutes) * data.SecondsPerMinute;
                if (timeOfDay > (float)state.TargetTime) state.TargetDay = CalendarManager.Instance.m_time.DayCount + 1;
                else state.TargetDay = CalendarManager.Instance.m_time.DayCount;
                state.Started = true;
            }
            a_success = true;
            if (timeOfDay > (float)state.TargetTime) return CalendarManager.Instance.m_time.DayCount >= state.TargetDay;
            return false;
        }

        [Restores(WUTSD, "Serialize")]
        public static void UntilState_Serialize(ref W_TimeState self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(WUTSD, "SerializeChild")]
        public static void UntilState_SerializeChild(ref W_TimeState self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Started, false);
            a_serializer.AddInt(14, ref self.TargetTime, 0);
            a_serializer.AddInt(14, ref self.TargetDay, 0);
        }

        [Restores(WUTSD, "SetDefaultValues")]
        public static void UntilState_SetDefaultValues(ref W_TimeState self) { }

        // ================================================================ LogicElement_WaitActorEventsComplete

        [Restores(WAE, ".ctor")]
        public static void Events_Ctor(LogicElement_WaitActorEventsComplete self) {
            LogicElement_WaitActorEventsComplete.__f_m_actorRef(self) = new VariableActor.Ref();
            LogicElement_WaitActorEventsComplete.__f_m_actorEvents(self) = new List<ActorEventProxy>();
        }

        [Restores(WAE, "CanExecute")]
        public static bool Events_CanExecute<T>(LogicElement_WaitActorEventsComplete self, T a_owner) where T : ILogicOwner => true;

        [Restores(WAE, "CanTerminateInternal")]
        public static bool Events_CanTerminateInternal<T>(LogicElement_WaitActorEventsComplete self, T a_owner, W_ExecState a_state)
            where T : ILogicOwner => true;

        // m_actorRef, or the agent when it is not set.
        [Restores(WAE, "GetTargetActor")]
        public static int Events_GetTargetActor<T>(LogicElement_WaitActorEventsComplete self, T a_owner) where T : ILogicOwner {
            int actor = LogicElement_WaitActorEventsComplete.__f_m_actorRef(self).GetValue(a_owner);
            if (actor > 0) return actor;
            return a_owner.Agent;
        }

        // Done once the target plays none of m_actorEvents, or (without a list) has no running or queued event.
        [Restores(WAE, "Execute")]
        public static bool Events_Execute<T>(LogicElement_WaitActorEventsComplete self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            a_success = true;
            int target = self.GetTargetActor(a_owner); // inlined in native
            if (!W_EventC.Components.TryGet(target, out W_EventC events)) return true;
            List<ActorEventProxy> list = LogicElement_WaitActorEventsComplete.__f_m_actorEvents(self);
            if (list != null && list.Count != 0) {
                foreach (ActorEventProxy proxy in list) {
                    if (events.HasEvent(proxy)) return false;
                }
                return true;
            }
            if (events.Events.Count != 0) return false;
            return events.QueuedEvents.Count == 0;
        }
    }
}
