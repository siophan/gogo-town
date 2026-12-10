using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Events;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.Localization;
using Core.Managers;
using Core.Serialization;
using Core.Todo;
using Core.Todo.Elements;
using Core.Todo.Tasks;
using Core.Utils;
using TodoInstance = Core.Todo.TodoList.Instance;

namespace GGT.Recovery.States {
    // Goal elements of the to-do lists, part 1: the small counter-style elements
    // (ISIL TodoElement_<Name>.txt and TodoElement_<Name>_NestedType_Runtime.txt).
    // Every element asset class creates one Runtime task in CreateItems; the Runtime keeps the progress value,
    // listens to the game events that change it and calls TriggerTaskUpdate.
    // Runtime constructors redo the RuntimeTodoTask constructor work (RestoredTodoTasks.BaseCtor4): the placeholder
    // constructors chain to the parameterless base constructor.
    public static class RestoredTodoElemB {
        const string E = "Core.Todo.Elements.TodoElement_";

        // Shared tail of every CreateItems of this file: Init the new task, then the inlined
        // TodoList.Instance.AddTaskToRoot (the task goes to the root group of the list, not to a_parentGroup).
        static bool Common_InitAndAddToRoot(RuntimeTodoTask a_task, TodoInstance a_parent, bool a_isLoad) {
            a_task.Init(a_isLoad);
            RuntimeTodoTask_Group.__f_m_tasks(TodoInstance.__f_m_rootGroup(a_parent)).Add(a_task);
            return true;
        }

        // =====================================================================================
        // TodoElement_Stub
        // =====================================================================================

        [Restores(E + "Stub", ".ctor")]
        public static void Stub_Ctor(TodoElement_Stub self) { }

        [Restores(E + "Stub", "CreateItems")]
        public static bool Stub_CreateItems(TodoElement_Stub self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            TodoElement_Stub.Runtime task = new TodoElement_Stub.Runtime(a_parentGroup, TodoElement_Stub.__f_m_text(self), a_parent, self);
            return Common_InitAndAddToRoot(task, a_parent, a_isLoad);
        }

        [Restores(E + "Stub/Runtime", "SerializeDynamicElements")]
        public static void Stub_Runtime_SerializeDynamicElements(TodoElement_Stub.Runtime self, Serializer a_serializer) { }

        [Restores(E + "Stub/Runtime", ".ctor")]
        public static void Stub_Runtime_Ctor(TodoElement_Stub.Runtime self) { }

        [Restores(E + "Stub/Runtime", ".ctor")]
        public static void Stub_Runtime_Ctor(TodoElement_Stub.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(E + "Stub/Runtime", "InitInternal")]
        public static void Stub_Runtime_InitInternal(TodoElement_Stub.Runtime self) { }

        [Restores(E + "Stub/Runtime", "RegisterEventsInternal")]
        public static void Stub_Runtime_RegisterEventsInternal(TodoElement_Stub.Runtime self) { }

        [Restores(E + "Stub/Runtime", "DeregisterEventsInternal")]
        public static void Stub_Runtime_DeregisterEventsInternal(TodoElement_Stub.Runtime self) { }

        // =====================================================================================
        // TodoElement_GrowCrops: counts GlobalEvents.OnSeedGrown.
        // =====================================================================================

        [Restores(E + "GrowCrops", ".ctor")]
        public static void GrowCrops_Ctor(TodoElement_GrowCrops self) { }

        [Restores(E + "GrowCrops", "CreateItems")]
        public static bool GrowCrops_CreateItems(TodoElement_GrowCrops self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            TodoElement_GrowCrops.Runtime task = new TodoElement_GrowCrops.Runtime(a_parentGroup, TodoElement_GrowCrops.__f_m_text(self), a_parent, self);
            return Common_InitAndAddToRoot(task, a_parent, a_isLoad);
        }

        [Restores(E + "GrowCrops/Runtime", "SerializeDynamicElements")]
        public static void GrowCrops_Runtime_SerializeDynamicElements(TodoElement_GrowCrops.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(83, ref TodoElement_GrowCrops.Runtime.__f_m_value(self), 0);
        }

        [Restores(E + "GrowCrops/Runtime", "get_IsComplete")]
        public static bool GrowCrops_Runtime_get_IsComplete(TodoElement_GrowCrops.Runtime self) {
            int value = TodoElement_GrowCrops.Runtime.__f_m_value(self);
            return value >= TodoElement_GrowCrops.__f_m_target(self.BaseElement);
        }

        [Restores(E + "GrowCrops/Runtime", "get_BaseElement")]
        public static TodoElement_GrowCrops GrowCrops_Runtime_get_BaseElement(TodoElement_GrowCrops.Runtime self) =>
            (TodoElement_GrowCrops)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(E + "GrowCrops/Runtime", ".ctor")]
        public static void GrowCrops_Runtime_Ctor(TodoElement_GrowCrops.Runtime self) { }

        [Restores(E + "GrowCrops/Runtime", ".ctor")]
        public static void GrowCrops_Runtime_Ctor(TodoElement_GrowCrops.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(E + "GrowCrops/Runtime", "InitInternal")]
        public static void GrowCrops_Runtime_InitInternal(TodoElement_GrowCrops.Runtime self) {
            TodoElement_GrowCrops.Runtime.__f_m_value(self) = 0;
        }

        [Restores(E + "GrowCrops/Runtime", "GetText")]
        public static LocalizedString GrowCrops_Runtime_GetText(TodoElement_GrowCrops.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("VALUE", LocalizationUtils.FormatNumber(TodoElement_GrowCrops.Runtime.__f_m_value(self)));
            self.Title.AddParameter("TARGET", LocalizationUtils.FormatNumber(TodoElement_GrowCrops.__f_m_target(self.BaseElement)));
            return self.Title;
        }

        [Restores(E + "GrowCrops/Runtime", "RegisterEventsInternal")]
        public static void GrowCrops_Runtime_RegisterEventsInternal(TodoElement_GrowCrops.Runtime self) {
            GlobalEvents.OnSeedGrown.AddListener(new Action<int>(self.EVENT_OnSeedGrown));
        }

        [Restores(E + "GrowCrops/Runtime", "DeregisterEventsInternal")]
        public static void GrowCrops_Runtime_DeregisterEventsInternal(TodoElement_GrowCrops.Runtime self) {
            GlobalEvents.OnSeedGrown.RemoveListener(new Action<int>(self.EVENT_OnSeedGrown));   // inlined RemoveListener
        }

        [Restores(E + "GrowCrops/Runtime", "EVENT_OnSeedGrown")]
        public static void GrowCrops_Runtime_EVENT_OnSeedGrown(TodoElement_GrowCrops.Runtime self, int a_obj) {
            TodoElement_GrowCrops.Runtime.__f_m_value(self)++;
            self.TriggerTaskUpdate();
        }

        // =====================================================================================
        // TodoElement_SpendCurrency: sums every decrease of one currency.
        // =====================================================================================

        [Restores(E + "SpendCurrency", ".ctor")]
        public static void SpendCurrency_Ctor(TodoElement_SpendCurrency self) { }

        [Restores(E + "SpendCurrency", "CreateItems")]
        public static bool SpendCurrency_CreateItems(TodoElement_SpendCurrency self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            TodoElement_SpendCurrency.Runtime task = new TodoElement_SpendCurrency.Runtime(a_parentGroup, TodoElement_SpendCurrency.__f_m_text(self), a_parent, self);
            return Common_InitAndAddToRoot(task, a_parent, a_isLoad);
        }

        [Restores(E + "SpendCurrency/Runtime", "SerializeDynamicElements")]
        public static void SpendCurrency_Runtime_SerializeDynamicElements(TodoElement_SpendCurrency.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(83, ref TodoElement_SpendCurrency.Runtime.__f_m_value(self), 0);
        }

        [Restores(E + "SpendCurrency/Runtime", "get_IsComplete")]
        public static bool SpendCurrency_Runtime_get_IsComplete(TodoElement_SpendCurrency.Runtime self) {
            int value = TodoElement_SpendCurrency.Runtime.__f_m_value(self);
            return value >= TodoElement_SpendCurrency.__f_m_target(self.BaseElement);
        }

        [Restores(E + "SpendCurrency/Runtime", "get_BaseElement")]
        public static TodoElement_SpendCurrency SpendCurrency_Runtime_get_BaseElement(TodoElement_SpendCurrency.Runtime self) =>
            (TodoElement_SpendCurrency)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(E + "SpendCurrency/Runtime", ".ctor")]
        public static void SpendCurrency_Runtime_Ctor(TodoElement_SpendCurrency.Runtime self) { }

        [Restores(E + "SpendCurrency/Runtime", ".ctor")]
        public static void SpendCurrency_Runtime_Ctor(TodoElement_SpendCurrency.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(E + "SpendCurrency/Runtime", "InitInternal")]
        public static void SpendCurrency_Runtime_InitInternal(TodoElement_SpendCurrency.Runtime self) {
            TodoElement_SpendCurrency.Runtime.__f_m_value(self) = 0;
        }

        [Restores(E + "SpendCurrency/Runtime", "GetText")]
        public static LocalizedString SpendCurrency_Runtime_GetText(TodoElement_SpendCurrency.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("VALUE", LocalizationUtils.FormatNumber(TodoElement_SpendCurrency.Runtime.__f_m_value(self)));
            self.Title.AddParameter("TARGET", LocalizationUtils.FormatNumber(TodoElement_SpendCurrency.__f_m_target(self.BaseElement)));
            return self.Title;
        }

        [Restores(E + "SpendCurrency/Runtime", "RegisterEventsInternal")]
        public static void SpendCurrency_Runtime_RegisterEventsInternal(TodoElement_SpendCurrency.Runtime self) {
            TodoElement_SpendCurrency.__f_m_currencyType(self.BaseElement).AddOnChangedListener(new Action<int, int>(self.EVENT_OnChanged));
        }

        [Restores(E + "SpendCurrency/Runtime", "DeregisterEventsInternal")]
        public static void SpendCurrency_Runtime_DeregisterEventsInternal(TodoElement_SpendCurrency.Runtime self) {
            TodoElement_SpendCurrency.__f_m_currencyType(self.BaseElement).RemoveOnChangedListener(new Action<int, int>(self.EVENT_OnChanged));
        }

        [Restores(E + "SpendCurrency/Runtime", "EVENT_OnChanged")]
        public static void SpendCurrency_Runtime_EVENT_OnChanged(TodoElement_SpendCurrency.Runtime self, int a_currentValue, int a_changedAmount) {
            if (a_changedAmount > 0) return;
            TodoElement_SpendCurrency.Runtime.__f_m_value(self) += Math.Abs(a_changedAmount);
            self.TriggerTaskUpdate();
        }

        // =====================================================================================
        // TodoElement_TouristExit: counts "TOURIST_EXIT" events by reaction (Quantity 1 = positive, -1 = negative).
        // =====================================================================================

        [Restores(E + "TouristExit", ".ctor")]
        public static void TouristExit_Ctor(TodoElement_TouristExit self) { }

        [Restores(E + "TouristExit", "CreateItems")]
        public static bool TouristExit_CreateItems(TodoElement_TouristExit self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            TodoElement_TouristExit.Runtime task = new TodoElement_TouristExit.Runtime(a_parentGroup, TodoElement_TouristExit.__f_m_text(self), a_parent, self);
            return Common_InitAndAddToRoot(task, a_parent, a_isLoad);
        }

        [Restores(E + "TouristExit/Runtime", "SerializeDynamicElements")]
        public static void TouristExit_Runtime_SerializeDynamicElements(TodoElement_TouristExit.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref TodoElement_TouristExit.Runtime.__f_m_value(self), 0);
        }

        [Restores(E + "TouristExit/Runtime", "get_BaseElement")]
        public static TodoElement_TouristExit TouristExit_Runtime_get_BaseElement(TodoElement_TouristExit.Runtime self) =>
            (TodoElement_TouristExit)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(E + "TouristExit/Runtime", "get_IsComplete")]
        public static bool TouristExit_Runtime_get_IsComplete(TodoElement_TouristExit.Runtime self) {
            int value = TodoElement_TouristExit.Runtime.__f_m_value(self);
            return value >= TodoElement_TouristExit.__f_m_target(self.BaseElement);
        }

        [Restores(E + "TouristExit/Runtime", ".ctor")]
        public static void TouristExit_Runtime_Ctor(TodoElement_TouristExit.Runtime self) { }

        [Restores(E + "TouristExit/Runtime", ".ctor")]
        public static void TouristExit_Runtime_Ctor(TodoElement_TouristExit.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(E + "TouristExit/Runtime", "InitInternal")]
        public static void TouristExit_Runtime_InitInternal(TodoElement_TouristExit.Runtime self) {
            TodoElement_TouristExit.Runtime.__f_m_value(self) = 0;
        }

        [Restores(E + "TouristExit/Runtime", "GetText")]
        public static LocalizedString TouristExit_Runtime_GetText(TodoElement_TouristExit.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("0", LocalizationUtils.FormatNumber(TodoElement_TouristExit.Runtime.__f_m_value(self)));
            self.Title.AddParameter("1", LocalizationUtils.FormatNumber(TodoElement_TouristExit.__f_m_target(self.BaseElement)));
            return self.Title;
        }

        [Restores(E + "TouristExit/Runtime", "RegisterEventsInternal")]
        public static void TouristExit_Runtime_RegisterEventsInternal(TodoElement_TouristExit.Runtime self) {
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_ActorAction, GameEvent_ActorAction>(
                "TOURIST_EXIT", new GameEventManager.EventGroup<GameEvent_ActorAction>.Delegate(self.EVENT_OnTouristLeft));
        }

        [Restores(E + "TouristExit/Runtime", "DeregisterEventsInternal")]
        public static void TouristExit_Runtime_DeregisterEventsInternal(TodoElement_TouristExit.Runtime self) {
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_ActorAction, GameEvent_ActorAction>(
                "TOURIST_EXIT", new GameEventManager.EventGroup<GameEvent_ActorAction>.Delegate(self.EVENT_OnTouristLeft));
        }

        [Restores(E + "TouristExit/Runtime", "EVENT_OnTouristLeft")]
        public static void TouristExit_Runtime_EVENT_OnTouristLeft(TodoElement_TouristExit.Runtime self, UID a_eventId, GameEvent_ActorAction a_data) {
            if (!(a_data.Quantity == 1 && TodoElement_TouristExit.__f_m_positiveReaction(self.BaseElement))) {
                if (a_data.Quantity != -1) return;
                if (!TodoElement_TouristExit.__f_m_negativeReaction(self.BaseElement)) return;
            }
            TodoElement_TouristExit.Runtime.__f_m_value(self)++;
            self.TriggerTaskUpdate();
        }

        // =====================================================================================
        // TodoElement_UseMakers: counts GlobalEvents.OnMakerOutputProduced, optionally only from some maker types.
        // =====================================================================================

        [Restores(E + "UseMakers", ".ctor")]
        public static void UseMakers_Ctor(TodoElement_UseMakers self) { }

        [Restores(E + "UseMakers", "CreateItems")]
        public static bool UseMakers_CreateItems(TodoElement_UseMakers self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            TodoElement_UseMakers.Runtime task = new TodoElement_UseMakers.Runtime(a_parentGroup, TodoElement_UseMakers.__f_m_text(self), a_parent, self);
            return Common_InitAndAddToRoot(task, a_parent, a_isLoad);
        }

        // No source filter = every maker counts; otherwise the maker actor's type must be one of the listed types.
        // a_produce is not looked at.
        [Restores(E + "UseMakers", "MeetsRequirements")]
        public static bool UseMakers_MeetsRequirements(TodoElement_UseMakers self, int a_sourceID, ActorType a_produce) {
            ActorType[] sources = TodoElement_UseMakers.__f_m_specificSources(self);
            if (sources == null || sources.Length == 0) return true;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_sourceID, out Actor actor)) return false;   // inlined TryGetActor
            sources = TodoElement_UseMakers.__f_m_specificSources(self);
            for (int i = 0; i < sources.Length; i++) {
                if (sources[i] == Actor.__f_m_actorType(actor)) return true;
            }
            return false;
        }

        [Restores(E + "UseMakers/Runtime", "SerializeDynamicElements")]
        public static void UseMakers_Runtime_SerializeDynamicElements(TodoElement_UseMakers.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(83, ref TodoElement_UseMakers.Runtime.__f_m_value(self), 0);
        }

        [Restores(E + "UseMakers/Runtime", "get_IsComplete")]
        public static bool UseMakers_Runtime_get_IsComplete(TodoElement_UseMakers.Runtime self) {
            int value = TodoElement_UseMakers.Runtime.__f_m_value(self);
            return value >= TodoElement_UseMakers.__f_m_target(self.BaseElement);
        }

        [Restores(E + "UseMakers/Runtime", "get_BaseElement")]
        public static TodoElement_UseMakers UseMakers_Runtime_get_BaseElement(TodoElement_UseMakers.Runtime self) =>
            (TodoElement_UseMakers)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(E + "UseMakers/Runtime", ".ctor")]
        public static void UseMakers_Runtime_Ctor(TodoElement_UseMakers.Runtime self) { }

        [Restores(E + "UseMakers/Runtime", ".ctor")]
        public static void UseMakers_Runtime_Ctor(TodoElement_UseMakers.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(E + "UseMakers/Runtime", "InitInternal")]
        public static void UseMakers_Runtime_InitInternal(TodoElement_UseMakers.Runtime self) {
            TodoElement_UseMakers.Runtime.__f_m_value(self) = 0;
        }

        [Restores(E + "UseMakers/Runtime", "GetText")]
        public static LocalizedString UseMakers_Runtime_GetText(TodoElement_UseMakers.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("VALUE", LocalizationUtils.FormatNumber(TodoElement_UseMakers.Runtime.__f_m_value(self)));
            self.Title.AddParameter("TARGET", LocalizationUtils.FormatNumber(TodoElement_UseMakers.__f_m_target(self.BaseElement)));
            return self.Title;
        }

        [Restores(E + "UseMakers/Runtime", "RegisterEventsInternal")]
        public static void UseMakers_Runtime_RegisterEventsInternal(TodoElement_UseMakers.Runtime self) {
            GlobalEvents.OnMakerOutputProduced.AddListener(new Action<int, ActorType>(self.EVENT_OnMakerComplete));
        }

        [Restores(E + "UseMakers/Runtime", "DeregisterEventsInternal")]
        public static void UseMakers_Runtime_DeregisterEventsInternal(TodoElement_UseMakers.Runtime self) {
            GlobalEvents.OnMakerOutputProduced.RemoveListener(new Action<int, ActorType>(self.EVENT_OnMakerComplete));   // inlined RemoveListener
        }

        [Restores(E + "UseMakers/Runtime", "EVENT_OnMakerComplete")]
        public static void UseMakers_Runtime_EVENT_OnMakerComplete(TodoElement_UseMakers.Runtime self, int a_sourceId, ActorType a_produce) {
            if (!self.BaseElement.MeetsRequirements(a_sourceId, a_produce)) return;
            TodoElement_UseMakers.Runtime.__f_m_value(self)++;
            self.TriggerTaskUpdate();
        }
    }
}
