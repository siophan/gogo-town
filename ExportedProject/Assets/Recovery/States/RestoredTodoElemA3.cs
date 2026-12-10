using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Common.Data;
using Core.Events;
using Core.Feelings;
using Core.GameData;
using Core.InputOutput;
using Core.Items;
using Core.Level;
using Core.Localization;
using Core.Maintenance;
using Core.Managers;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Todo;
using Core.Todo.Elements;
using Core.Todo.Tasks;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using TodoInstance = Core.Todo.TodoList.Instance;

namespace GGT.Recovery.States {
    // Goal elements of the to-do lists, part 3: TodoElement_EarnMoneyFromSource, _EarnMoneyFromStarValue, _Feelings,
    // _FillStorage and _Forage with their nested Runtime tasks (ISIL TodoElement_<Name>.txt /
    // TodoElement_<Name>_NestedType_Runtime.txt). Same shape as part 1 (RestoredTodoElemA1).
    public static class RestoredTodoElemA3 {
        const string E = "Core.Todo.Elements.TodoElement_";

        // =====================================================================================
        // TodoElement_EarnMoneyFromSource: "earn N money (or make N sales) at props of these root actor types"
        // =====================================================================================

        const string ES = E + "EarnMoneyFromSource";
        const string ESR = E + "EarnMoneyFromSource/Runtime";

        [Restores(ES, ".ctor")]
        public static void EarnMoneyFromSource_Ctor(TodoElement_EarnMoneyFromSource self) { }   // only chains to TodoElementBase..ctor

        [Restores(ES, "CreateItems")]
        public static bool EarnMoneyFromSource_CreateItems(TodoElement_EarnMoneyFromSource self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            var task = new TodoElement_EarnMoneyFromSource.Runtime(a_parentGroup, TodoElement_EarnMoneyFromSource.__f_m_text(self), a_parent, self);
            return RestoredTodoElemA1.AddToRoot(a_parent, task, a_isLoad);
        }

        [Restores(ESR, ".ctor")]
        public static void EarnMoneyFromSource_Runtime_Ctor(TodoElement_EarnMoneyFromSource.Runtime self) { }

        [Restores(ESR, ".ctor")]
        public static void EarnMoneyFromSource_Runtime_Ctor4(TodoElement_EarnMoneyFromSource.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(ESR, "get_BaseElement")]
        public static TodoElement_EarnMoneyFromSource EarnMoneyFromSource_Runtime_get_BaseElement(TodoElement_EarnMoneyFromSource.Runtime self) =>
            (TodoElement_EarnMoneyFromSource)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(ESR, "SerializeDynamicElements")]
        public static void EarnMoneyFromSource_Runtime_SerializeDynamicElements(TodoElement_EarnMoneyFromSource.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(83, ref TodoElement_EarnMoneyFromSource.Runtime.__f_m_value(self), 0);
        }

        [Restores(ESR, "get_IsComplete")]
        public static bool EarnMoneyFromSource_Runtime_get_IsComplete(TodoElement_EarnMoneyFromSource.Runtime self) =>
            TodoElement_EarnMoneyFromSource.Runtime.__f_m_value(self) >= TodoElement_EarnMoneyFromSource.__f_m_target(self.BaseElement);

        [Restores(ESR, "InitInternal")]
        public static void EarnMoneyFromSource_Runtime_InitInternal(TodoElement_EarnMoneyFromSource.Runtime self) {
            TodoElement_EarnMoneyFromSource.Runtime.__f_m_value(self) = 0;
        }

        [Restores(ESR, "GetText")]
        public static LocalizedString EarnMoneyFromSource_Runtime_GetText(TodoElement_EarnMoneyFromSource.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("VALUE", LocalizationUtils.FormatNumber(TodoElement_EarnMoneyFromSource.Runtime.__f_m_value(self)));
            self.Title.AddParameter("TARGET", LocalizationUtils.FormatNumber(TodoElement_EarnMoneyFromSource.__f_m_target(self.BaseElement)));
            return self.Title;
        }

        [Restores(ESR, "RegisterEventsInternal")]
        public static void EarnMoneyFromSource_Runtime_RegisterEventsInternal(TodoElement_EarnMoneyFromSource.Runtime self) {
            GlobalEvents.OnItemPurchased.AddListener(new Action<int, int, int, ItemActorType>(self.EVENT_OnPurchase));
        }

        [Restores(ESR, "DeregisterEventsInternal")]
        public static void EarnMoneyFromSource_Runtime_DeregisterEventsInternal(TodoElement_EarnMoneyFromSource.Runtime self) {
            GlobalEvents.OnItemPurchased.RemoveListener(new Action<int, int, int, ItemActorType>(self.EVENT_OnPurchase));
        }

        [Restores(ESR, "EVENT_OnPurchase")]
        public static void EarnMoneyFromSource_Runtime_EVENT_OnPurchase(TodoElement_EarnMoneyFromSource.Runtime self, int a_agent, int a_owner,
            int a_amount, ItemActorType a_item) {
            if (!self.IsValid(a_owner)) return;
            if (TodoElement_EarnMoneyFromSource.__f_m_tallyPurchaseCountNotMoneyMade(self.BaseElement)) a_amount = 1;
            TodoElement_EarnMoneyFromSource.Runtime.__f_m_value(self) += a_amount;
            self.TriggerTaskUpdate();
        }

        // No source list = every sale counts; otherwise the root actor of the seller must be of one of the listed types.
        [Restores(ESR, "IsValid")]
        public static bool EarnMoneyFromSource_Runtime_IsValid(TodoElement_EarnMoneyFromSource.Runtime self, int a_owner) {
            if (TodoElement_EarnMoneyFromSource.__f_m_rootActorSource(self.BaseElement) == null
                || TodoElement_EarnMoneyFromSource.__f_m_rootActorSource(self.BaseElement).Length == 0) return true;
            int rootId = Actor.GetRootActor(a_owner);
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(rootId, out Actor root)) return false;   // inlined TryGetActor
            ActorType[] sources = TodoElement_EarnMoneyFromSource.__f_m_rootActorSource(self.BaseElement);
            for (int i = 0; i < sources.Length; i++)
                if (sources[i] == Actor.__f_m_actorType(root)) return true;
            return false;
        }

        // =====================================================================================
        // TodoElement_EarnMoneyFromStarValue: "earn N money (or make N sales) with items of this tier and these tags"
        // =====================================================================================

        const string EV = E + "EarnMoneyFromStarValue";
        const string EVR = E + "EarnMoneyFromStarValue/Runtime";

        [Restores(EV, ".ctor")]
        public static void EarnMoneyFromStarValue_Ctor(TodoElement_EarnMoneyFromStarValue self) { }   // only chains to TodoElementBase..ctor

        [Restores(EV, "CreateItems")]
        public static bool EarnMoneyFromStarValue_CreateItems(TodoElement_EarnMoneyFromStarValue self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            var task = new TodoElement_EarnMoneyFromStarValue.Runtime(a_parentGroup, TodoElement_EarnMoneyFromStarValue.__f_m_text(self), a_parent, self);
            return RestoredTodoElemA1.AddToRoot(a_parent, task, a_isLoad);
        }

        [Restores(EVR, ".ctor")]
        public static void EarnMoneyFromStarValue_Runtime_Ctor(TodoElement_EarnMoneyFromStarValue.Runtime self) { }

        [Restores(EVR, ".ctor")]
        public static void EarnMoneyFromStarValue_Runtime_Ctor4(TodoElement_EarnMoneyFromStarValue.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(EVR, "get_BaseElement")]
        public static TodoElement_EarnMoneyFromStarValue EarnMoneyFromStarValue_Runtime_get_BaseElement(TodoElement_EarnMoneyFromStarValue.Runtime self) =>
            (TodoElement_EarnMoneyFromStarValue)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(EVR, "SerializeDynamicElements")]
        public static void EarnMoneyFromStarValue_Runtime_SerializeDynamicElements(TodoElement_EarnMoneyFromStarValue.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(83, ref TodoElement_EarnMoneyFromStarValue.Runtime.__f_m_value(self), 0);
        }

        [Restores(EVR, "get_IsComplete")]
        public static bool EarnMoneyFromStarValue_Runtime_get_IsComplete(TodoElement_EarnMoneyFromStarValue.Runtime self) =>
            TodoElement_EarnMoneyFromStarValue.Runtime.__f_m_value(self) >= TodoElement_EarnMoneyFromStarValue.__f_m_target(self.BaseElement);

        [Restores(EVR, "InitInternal")]
        public static void EarnMoneyFromStarValue_Runtime_InitInternal(TodoElement_EarnMoneyFromStarValue.Runtime self) {
            TodoElement_EarnMoneyFromStarValue.Runtime.__f_m_value(self) = 0;
        }

        [Restores(EVR, "GetText")]
        public static LocalizedString EarnMoneyFromStarValue_Runtime_GetText(TodoElement_EarnMoneyFromStarValue.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("VALUE", LocalizationUtils.FormatNumber(TodoElement_EarnMoneyFromStarValue.Runtime.__f_m_value(self)));
            self.Title.AddParameter("TARGET", LocalizationUtils.FormatNumber(TodoElement_EarnMoneyFromStarValue.__f_m_target(self.BaseElement)));
            return self.Title;
        }

        [Restores(EVR, "RegisterEventsInternal")]
        public static void EarnMoneyFromStarValue_Runtime_RegisterEventsInternal(TodoElement_EarnMoneyFromStarValue.Runtime self) {
            GlobalEvents.OnItemPurchased.AddListener(new Action<int, int, int, ItemActorType>(self.EVENT_OnPurchase));
        }

        [Restores(EVR, "DeregisterEventsInternal")]
        public static void EarnMoneyFromStarValue_Runtime_DeregisterEventsInternal(TodoElement_EarnMoneyFromStarValue.Runtime self) {
            GlobalEvents.OnItemPurchased.RemoveListener(new Action<int, int, int, ItemActorType>(self.EVENT_OnPurchase));
        }

        [Restores(EVR, "EVENT_OnPurchase")]
        public static void EarnMoneyFromStarValue_Runtime_EVENT_OnPurchase(TodoElement_EarnMoneyFromStarValue.Runtime self, int a_agent,
            int a_owner, int a_amount, ItemActorType a_item) {
            if (!self.IsValid(a_item)) return;   // inlined
            if (TodoElement_EarnMoneyFromStarValue.__f_m_tallyPurchaseCountNotMoneyMade(self.BaseElement)) a_amount = 1;
            TodoElement_EarnMoneyFromStarValue.Runtime.__f_m_value(self) += a_amount;
            self.TriggerTaskUpdate();
        }

        [Restores(EVR, "IsValid")]
        public static bool EarnMoneyFromStarValue_Runtime_IsValid(TodoElement_EarnMoneyFromStarValue.Runtime self, ItemActorType a_item) {
            if (TodoElement_EarnMoneyFromStarValue.__f_m_tier(self.BaseElement) != a_item.Tier) return false;
            if (TodoElement_EarnMoneyFromStarValue.__f_m_requiredTags(self.BaseElement) == null
                || TodoElement_EarnMoneyFromStarValue.__f_m_requiredTags(self.BaseElement).Length == 0) return true;
            return a_item.ItemTags.ContainsAll(TodoElement_EarnMoneyFromStarValue.__f_m_requiredTags(self.BaseElement));
        }

        // =====================================================================================
        // TodoElement_Feelings: "N feelings of this kind (negative / neutral / positive) were lodged"
        // =====================================================================================

        const string FE = E + "Feelings";
        const string FER = E + "Feelings/Runtime";

        [Restores(FE, ".ctor")]
        public static void Feelings_Ctor(TodoElement_Feelings self) { }   // only chains to TodoElementBase..ctor

        [Restores(FE, "CreateItems")]
        public static bool Feelings_CreateItems(TodoElement_Feelings self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            var task = new TodoElement_Feelings.Runtime(a_parentGroup, TodoElement_Feelings.__f_m_text(self), a_parent, self);
            return RestoredTodoElemA1.AddToRoot(a_parent, task, a_isLoad);
        }

        [Restores(FER, ".ctor")]
        public static void Feelings_Runtime_Ctor(TodoElement_Feelings.Runtime self) { }

        [Restores(FER, ".ctor")]
        public static void Feelings_Runtime_Ctor4(TodoElement_Feelings.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(FER, "get_BaseElement")]
        public static TodoElement_Feelings Feelings_Runtime_get_BaseElement(TodoElement_Feelings.Runtime self) =>
            (TodoElement_Feelings)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(FER, "SerializeDynamicElements")]
        public static void Feelings_Runtime_SerializeDynamicElements(TodoElement_Feelings.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref TodoElement_Feelings.Runtime.__f_m_value(self), 0);
        }

        [Restores(FER, "get_IsComplete")]
        public static bool Feelings_Runtime_get_IsComplete(TodoElement_Feelings.Runtime self) =>
            TodoElement_Feelings.Runtime.__f_m_value(self) >= TodoElement_Feelings.__f_m_target(self.BaseElement);

        [Restores(FER, "InitInternal")]
        public static void Feelings_Runtime_InitInternal(TodoElement_Feelings.Runtime self) {
            TodoElement_Feelings.Runtime.__f_m_value(self) = 0;
        }

        [Restores(FER, "GetText")]
        public static LocalizedString Feelings_Runtime_GetText(TodoElement_Feelings.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("0", LocalizationUtils.FormatNumber(TodoElement_Feelings.Runtime.__f_m_value(self)));
            self.Title.AddParameter("1", LocalizationUtils.FormatNumber(TodoElement_Feelings.__f_m_target(self.BaseElement)));
            return self.Title;
        }

        [Restores(FER, "RegisterEventsInternal")]
        public static void Feelings_Runtime_RegisterEventsInternal(TodoElement_Feelings.Runtime self) {
            GameData_Feelings.Data.OnFeelingsUpdated.AddListener(new Action<int, int, FeelingHistory>(self.EVENT_OnFeelingsUpdated));
        }

        [Restores(FER, "DeregisterEventsInternal")]
        public static void Feelings_Runtime_DeregisterEventsInternal(TodoElement_Feelings.Runtime self) {
            GameData_Feelings.Data.OnFeelingsUpdated.RemoveListener(new Action<int, int, FeelingHistory>(self.EVENT_OnFeelingsUpdated));
        }

        // A feeling whose definition cannot be resolved counts as Neutral (0).
        [Restores(FER, "EVENT_OnFeelingsUpdated")]
        public static void Feelings_Runtime_EVENT_OnFeelingsUpdated(TodoElement_Feelings.Runtime self, int a_obj, int a_i, FeelingHistory a_arg3) {
            FeelingsDataSource.Feeling feeling = DataSourceValue<FeelingsDataSource.Feeling>.GetOrElse(a_arg3.Source, null);
            FeelingsDataSource.EFeeling value = feeling != null ? feeling.m_defaultFeeling : FeelingsDataSource.EFeeling.Neutral;
            if (value != TodoElement_Feelings.__f_m_feeling(self.BaseElement)) return;
            TodoElement_Feelings.Runtime.__f_m_value(self)++;
            self.TriggerTaskUpdate();
        }

        // Leaf outside the area (Core.Feelings.GameData_Feelings.Data, still a placeholder returning null): the Feelings
        // task registers on its OnFeelingsUpdated callback.
        [Restores("Core.Feelings.GameData_Feelings", "get_Data")]
        public static GameData_Feelings GameDataFeelings_get_Data() {
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Feelings data)) return data;
            throw new Exception("Unable to find feelings");
        }

        // =====================================================================================
        // TodoElement_FillStorage: "the storage of the list owner holds N items (of one type, or of any type)"
        // =====================================================================================

        const string FS = E + "FillStorage";
        const string FSR = E + "FillStorage/Runtime";

        [Restores(FS, ".ctor")]
        public static void FillStorage_Ctor(TodoElement_FillStorage self) { }   // only chains to TodoElementBase..ctor

        [Restores(FS, "CreateItems")]
        public static bool FillStorage_CreateItems(TodoElement_FillStorage self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            var task = new TodoElement_FillStorage.Runtime(a_parentGroup, TodoElement_FillStorage.__f_m_text(self), a_parent, self);
            return RestoredTodoElemA1.AddToRoot(a_parent, task, a_isLoad);
        }

        [Restores(FSR, ".ctor")]
        public static void FillStorage_Runtime_Ctor(TodoElement_FillStorage.Runtime self) { }

        [Restores(FSR, ".ctor")]
        public static void FillStorage_Runtime_Ctor4(TodoElement_FillStorage.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(FSR, "get_BaseElement")]
        public static TodoElement_FillStorage FillStorage_Runtime_get_BaseElement(TodoElement_FillStorage.Runtime self) =>
            (TodoElement_FillStorage)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(FSR, "SerializeDynamicElements")]
        public static void FillStorage_Runtime_SerializeDynamicElements(TodoElement_FillStorage.Runtime self, Serializer a_serializer) { }

        [Restores(FSR, "get_IsComplete")]
        public static bool FillStorage_Runtime_get_IsComplete(TodoElement_FillStorage.Runtime self) {
            int current = self.Current;
            return current >= TodoElement_FillStorage.__f_m_target(self.BaseElement);
        }

        // Works on a copy of the title (SetParameter, not ClearParameters + AddParameter like the other elements).
        [Restores(FSR, "GetText")]
        public static LocalizedString FillStorage_Runtime_GetText(TodoElement_FillStorage.Runtime self) {
            LocalizedString text = self.Title;
            text.SetParameter("TARGET", LocalizationUtils.FormatNumber(TodoElement_FillStorage.__f_m_target(self.BaseElement)));
            text.SetParameter("VALUE", LocalizationUtils.FormatNumber(self.Current));
            if (TodoElement_FillStorage.__f_m_itemActorType(self.BaseElement) != null)
                text.SetParameter("ITEM", TodoElement_FillStorage.__f_m_itemActorType(self.BaseElement).DisplayNameWithIcon);
            return text;
        }

        // Quantity of the element's item in the storage among the owner's children; with no item set, the number of
        // stored stacks. 0 when the owner has no storage.
        [Restores(FSR, "get_Current")]
        public static int FillStorage_Runtime_get_Current(TodoElement_FillStorage.Runtime self) {
            if (!StorageModule.Component.Components.TryGetInChildren(self.Owner, out StorageModule.Component storageC, out int _)) return 0;
            if (TodoElement_FillStorage.__f_m_itemActorType(self.BaseElement) != null)
                return storageC.StoredItems.GetQuantity(TodoElement_FillStorage.__f_m_itemActorType(self.BaseElement));
            return storageC.StoredItems.Count;
        }

        [Restores(FSR, "RegisterEventsInternal")]
        public static void FillStorage_Runtime_RegisterEventsInternal(TodoElement_FillStorage.Runtime self) {
            if (!StorageModule.Component.Components.TryGetInChildren(self.Owner, out StorageModule.Component _, out int storageId)) return;
            SingletonManager<ActorManager>.Instance.m_components.Events.AddEventListener<StorageModule.Component>(
                storageId, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnStorageUpdated));
        }

        [Restores(FSR, "DeregisterEventsInternal")]
        public static void FillStorage_Runtime_DeregisterEventsInternal(TodoElement_FillStorage.Runtime self) {
            if (!StorageModule.Component.Components.TryGetInChildren(self.Owner, out StorageModule.Component _, out int storageId)) return;
            SingletonManager<ActorManager>.Instance.m_components.Events.RemoveEventListener<StorageModule.Component>(
                storageId, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnStorageUpdated));
        }

        [Restores(FSR, "EVENT_OnStorageUpdated")]
        public static void FillStorage_Runtime_EVENT_OnStorageUpdated(TodoElement_FillStorage.Runtime self, int a_actorId) {
            self.TriggerTaskUpdate();
        }

        // =====================================================================================
        // TodoElement_Forage: "forage (or fish) N times, optionally only from these source types"
        // =====================================================================================

        const string FO = E + "Forage";
        const string FOR = E + "Forage/Runtime";

        [Restores(FO, ".ctor")]
        public static void Forage_Ctor(TodoElement_Forage self) { }   // only chains to TodoElementBase..ctor

        [Restores(FO, "CreateItems")]
        public static bool Forage_CreateItems(TodoElement_Forage self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            var task = new TodoElement_Forage.Runtime(a_parentGroup, TodoElement_Forage.__f_m_text(self), a_parent, self);
            return RestoredTodoElemA1.AddToRoot(a_parent, task, a_isLoad);
        }

        [Restores(FOR, ".ctor")]
        public static void Forage_Runtime_Ctor(TodoElement_Forage.Runtime self) { }

        [Restores(FOR, ".ctor")]
        public static void Forage_Runtime_Ctor4(TodoElement_Forage.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(FOR, "get_BaseElement")]
        public static TodoElement_Forage Forage_Runtime_get_BaseElement(TodoElement_Forage.Runtime self) =>
            (TodoElement_Forage)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(FOR, "SerializeDynamicElements")]
        public static void Forage_Runtime_SerializeDynamicElements(TodoElement_Forage.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(83, ref TodoElement_Forage.Runtime.__f_m_value(self), 0);
        }

        [Restores(FOR, "get_IsComplete")]
        public static bool Forage_Runtime_get_IsComplete(TodoElement_Forage.Runtime self) =>
            TodoElement_Forage.Runtime.__f_m_value(self) >= TodoElement_Forage.__f_m_target(self.BaseElement);

        [Restores(FOR, "InitInternal")]
        public static void Forage_Runtime_InitInternal(TodoElement_Forage.Runtime self) {
            TodoElement_Forage.Runtime.__f_m_value(self) = 0;
        }

        // No source list = every forage source counts.
        [Restores(FO, "MeetsRequirements")]
        public static bool Forage_MeetsRequirements(TodoElement_Forage self, int a_sourceID) {
            if (TodoElement_Forage.__f_m_specificSources(self) == null || TodoElement_Forage.__f_m_specificSources(self).Length == 0) return true;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_sourceID, out Actor source)) return false;   // inlined TryGetActor
            ActorType[] sources = TodoElement_Forage.__f_m_specificSources(self);
            for (int i = 0; i < sources.Length; i++)
                if (sources[i] == Actor.__f_m_actorType(source)) return true;
            return false;
        }

        [Restores(FOR, "GetText")]
        public static LocalizedString Forage_Runtime_GetText(TodoElement_Forage.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("VALUE", LocalizationUtils.FormatNumber(TodoElement_Forage.Runtime.__f_m_value(self)));
            self.Title.AddParameter("TARGET", LocalizationUtils.FormatNumber(TodoElement_Forage.__f_m_target(self.BaseElement)));
            return self.Title;
        }

        [Restores(FOR, "RegisterEventsInternal")]
        public static void Forage_Runtime_RegisterEventsInternal(TodoElement_Forage.Runtime self) {
            GlobalEvents.OnForageComplete.AddListener(new Action<int, ActorType>(self.EVENT_OnForageComplete));
            GlobalEvents.ForageFish.AddListener(new Action<int>(self.EVENT_OnForageFish));
        }

        [Restores(FOR, "DeregisterEventsInternal")]
        public static void Forage_Runtime_DeregisterEventsInternal(TodoElement_Forage.Runtime self) {
            GlobalEvents.OnForageComplete.RemoveListener(new Action<int, ActorType>(self.EVENT_OnForageComplete));
            GlobalEvents.ForageFish.RemoveListener(new Action<int>(self.EVENT_OnForageFish));
        }

        [Restores(FOR, "EVENT_OnForageFish")]
        public static void Forage_Runtime_EVENT_OnForageFish(TodoElement_Forage.Runtime self, int a_sourceId) {
            if (!self.BaseElement.MeetsRequirements(a_sourceId)) return;
            TodoElement_Forage.Runtime.__f_m_value(self)++;
            self.TriggerTaskUpdate();
        }

        [Restores(FOR, "EVENT_OnForageComplete")]
        public static void Forage_Runtime_EVENT_OnForageComplete(TodoElement_Forage.Runtime self, int a_sourceId, ActorType a_produce) {
            if (!self.BaseElement.MeetsRequirements(a_sourceId)) return;
            TodoElement_Forage.Runtime.__f_m_value(self)++;
            self.TriggerTaskUpdate();
        }
    }
}
