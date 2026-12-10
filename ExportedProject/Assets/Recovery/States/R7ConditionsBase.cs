using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Calendar.Agenda;
using Core.Calendar.Agenda.Events;
using Core.Conditions;
using Core.Conditions.Calendar;
using Core.GameLogic;
using Core.Managers;
using Core.Nesting;
using Core.Sim.Systems.Agenda;
using Core.Utils;
using Unity.Profiling;
using State = Core.Conditions.ConditionElement.StateData;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/{ConditionElement,ConditionElement_NestedType_StateData,ConditionGroup,ConditionSO,
    // CalendarConditionElement,CalendarConditions,ConditionCollection,CollectionType*Attribute}.txt and Calendar/Condition_Agenda*,
    // Condition_WeatherIsScheduled.txt. Core.Conditions base types and the calendar conditions.
    public static class R7ConditionsBase
    {
        const string NS = "Core.Conditions.";

        // ---------------------------------------------------------------- ConditionElement

        [Restores(NS + "ConditionElement", "set_ID")]
        public static void Element_SetID(ConditionElement self, UID value) => ConditionElement.__f_m_id(self) = value;

        [Restores(NS + "ConditionElement", "get_GUI_Description")]
        public static string Element_GUI_Description(ConditionElement self) => self.GetType().Name;

        [Restores(NS + "ConditionElement", "GUI_DrawState")]
        public static void Element_GUI_DrawState(ConditionElement self, UnityEngine.Rect a_rect, UID a_runtimeSource) { }

        [Restores(NS + "ConditionElement", ".ctor")]
        public static void Element_Ctor(ConditionElement self) { }

        [Restores(NS + "ConditionElement/StateData", ".ctor")]
        public static void State_Ctor(State self) { }

        [Restores(NS + "ConditionElement/StateData", "Set")]
        public static void State_SetAll(State self, int a_agent, int a_owner, CalendarTime a_time, CalendarData a_data)
        {
            self.Agent = a_agent;
            self.Owner = a_owner;
            self.Time = a_time;
            self.Data = a_data;
        }

        // ---------------------------------------------------------------- ConditionGroup

        [Restores(NS + "ConditionGroup", "IndexOf")]
        public static int Group_IndexOf(ConditionGroup self, INestedElement a_element)
        {
            if (a_element is ConditionElement element)
                return ConditionGroup.__f_m_elements(self).IndexOf(element);
            throw new Exception(string.Format("Invalid Element Type. Got:{0}, expected {1}", a_element.GetType(), typeof(ConditionElement)));
        }

        [Restores(NS + "ConditionGroup", ".cctor")]
        public static void Group_Cctor() => ConditionGroup.__f_s_profilerMarker() = new ProfilerMarker("ConditionGroup.EvaluateElements");

        // ---------------------------------------------------------------- ConditionSO

        [Restores(NS + "ConditionSO", "Evaluate")]
        public static bool SO_EvaluateActor(ConditionSO self, int a_actorId) => self.Condition.Group.Evaluate(a_actorId, a_actorId);

        [Restores(NS + "ConditionSO", "Evaluate")]
        public static bool SO_EvaluateActorOwner(ConditionSO self, int a_actorId, int a_ownerId) => self.Condition.Group.Evaluate(a_actorId, a_ownerId);

        [Restores(NS + "ConditionSO", "Evaluate")]
        public static bool SO_EvaluateOwner<T>(ConditionSO self, T a_owner) where T : ILogicOwner
        {
            ConditionGroup group = self.Condition.Group;
            int agent = a_owner.Agent;
            int owner = a_owner.Owner;
            return group.Evaluate(agent, owner);
        }

        [Restores(NS + "ConditionSO", "Evaluate")]
        public static bool SO_EvaluateTime(ConditionSO self, CalendarTime a_time, CalendarData a_data) => self.Condition.Group.Evaluate(a_time, a_data);

        [Restores(NS + "ConditionSO", "Evaluate")]
        public static bool SO_EvaluateOwnerTime<T>(ConditionSO self, T a_owner, CalendarTime a_time, CalendarData a_data) where T : ILogicOwner
        {
            ConditionGroup group = self.Condition.Group;
            int agent = a_owner.Agent;
            int owner = a_owner.Owner;
            return group.Evaluate(agent, owner, a_time, a_data);
        }

        [Restores(NS + "ConditionSO", ".ctor")]
        public static void SO_Ctor(ConditionSO self) => self.Condition = new ConditionCollection();

        [Restores(NS + "ConditionSO", ".cctor")]
        public static void SO_Cctor() => ConditionSO.s_evaluateMarker = new ProfilerMarker("ConditionSO.Evaluate");

        // ---------------------------------------------------------------- collections / attributes

        [Restores(NS + "CalendarConditionElement", ".ctor")]
        public static void CalendarElement_Ctor(CalendarConditionElement self) { }

        [Restores(NS + "CalendarConditions", ".ctor")]
        public static void CalendarConditions_Ctor(CalendarConditions self) { }

        [Restores(NS + "ConditionCollection", ".ctor")]
        public static void Collection_Ctor(ConditionCollection self) { }

        [Restores(NS + "CollectionTypeIgnoreAttribute", ".ctor")]
        public static void IgnoreAttribute_Ctor(CollectionTypeIgnoreAttribute self, Type[] a_types) => self.Types = a_types;

        [Restores(NS + "CollectionTypeRestrictionAttribute", ".ctor")]
        public static void RestrictionAttribute_Ctor(CollectionTypeRestrictionAttribute self, Type[] a_types) => self.Types = a_types;

        // ---------------------------------------------------------------- Calendar conditions

        const string CAL = NS + "Calendar.";

        [Restores(CAL + "Condition_AgendaCategoryIsScheduled", "EvaluateInternal")]
        public static bool AgendaCategory_EvaluateInternal(Condition_AgendaCategoryIsScheduled self, CalendarTime a_time, CalendarData a_data)
        {
            List<AgendaItem> list = Condition_AgendaCategoryIsScheduled.__f_s_tempList();
            list.Clear();
            IAgendaSystem.Get.GetEventsForDay(a_time, ref Condition_AgendaCategoryIsScheduled.__f_s_tempList());
            foreach (AgendaItem item in Condition_AgendaCategoryIsScheduled.__f_s_tempList())
            {
                if (item.Event.Category == Condition_AgendaCategoryIsScheduled.__f_m_category(self))
                    return true;
            }
            return false;
        }

        [Restores(CAL + "Condition_AgendaCategoryIsScheduled", ".ctor")]
        public static void AgendaCategory_Ctor(Condition_AgendaCategoryIsScheduled self) { }

        [Restores(CAL + "Condition_AgendaCategoryIsScheduled", ".cctor")]
        public static void AgendaCategory_Cctor() => Condition_AgendaCategoryIsScheduled.__f_s_tempList() = new List<AgendaItem>();

        [Restores(CAL + "Condition_AgendaEventIsScheduled", "EvaluateInternal")]
        public static bool AgendaEvent_EvaluateInternal(Condition_AgendaEventIsScheduled self, CalendarTime a_time, CalendarData a_data)
        {
            List<AgendaItem> list = Condition_AgendaEventIsScheduled.__f_s_tempList();
            list.Clear();
            IAgendaSystem.Get.GetEventsForDay(a_time, ref Condition_AgendaEventIsScheduled.__f_s_tempList());
            foreach (AgendaItem item in Condition_AgendaEventIsScheduled.__f_s_tempList())
            {
                if (item.Event == Condition_AgendaEventIsScheduled.__f_m_agendaEvent(self))
                    return true;
            }
            return false;
        }

        [Restores(CAL + "Condition_AgendaEventIsScheduled", ".ctor")]
        public static void AgendaEvent_Ctor(Condition_AgendaEventIsScheduled self) { }

        [Restores(CAL + "Condition_AgendaEventIsScheduled", ".cctor")]
        public static void AgendaEvent_Cctor() => Condition_AgendaEventIsScheduled.__f_s_tempList() = new List<AgendaItem>();

        [Restores(CAL + "Condition_WeatherIsScheduled", "EvaluateInternal")]
        public static bool Weather_EvaluateInternal(Condition_WeatherIsScheduled self, CalendarTime a_time, CalendarData a_data)
        {
            List<AgendaItem> list = Condition_WeatherIsScheduled.__f_s_tempList();
            list.Clear();
            IAgendaSystem.Get.GetEventsForDay(a_time, ref Condition_WeatherIsScheduled.__f_s_tempList());
            foreach (AgendaItem item in Condition_WeatherIsScheduled.__f_s_tempList())
            {
                if (item.Event is AgendaEvent_Weather weather
                    && weather.m_weatherDataRef == Condition_WeatherIsScheduled.__f_m_weatherType(self))
                    return true;
            }
            return false;
        }

        [Restores(CAL + "Condition_WeatherIsScheduled", ".ctor")]
        public static void Weather_Ctor(Condition_WeatherIsScheduled self) { }

        [Restores(CAL + "Condition_WeatherIsScheduled", ".cctor")]
        public static void Weather_Cctor() => Condition_WeatherIsScheduled.__f_s_tempList() = new List<AgendaItem>();

        [Restores(CAL + "Condition_SpecificDate", ".ctor")]
        public static void SpecificDate_Ctor(Condition_SpecificDate self) { }
    }
}
