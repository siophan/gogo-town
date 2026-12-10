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
    // Goal elements of the to-do lists, part 2: TodoElement_CleanSplat, _CreateActor, _DesirePropCount and _DestroyActor
    // with their nested Runtime tasks (ISIL TodoElement_<Name>.txt / TodoElement_<Name>_NestedType_Runtime.txt).
    // Same shape as part 1 (RestoredTodoElemA1): a counter that an event handler advances towards the element's target.
    public static class RestoredTodoElemA2 {
        const string E = "Core.Todo.Elements.TodoElement_";

        // =====================================================================================
        // TodoElement_CleanSplat: "N dirty terrain cells were cleaned"
        // =====================================================================================

        const string CS = E + "CleanSplat";
        const string CSR = E + "CleanSplat/Runtime";

        [Restores(CS, ".ctor")]
        public static void CleanSplat_Ctor(TodoElement_CleanSplat self) { }   // only chains to TodoElementBase..ctor

        [Restores(CS, "CreateItems")]
        public static bool CleanSplat_CreateItems(TodoElement_CleanSplat self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            var task = new TodoElement_CleanSplat.Runtime(a_parentGroup, TodoElement_CleanSplat.__f_m_text(self), a_parent, self);
            return RestoredTodoElemA1.AddToRoot(a_parent, task, a_isLoad);
        }

        [Restores(CSR, ".ctor")]
        public static void CleanSplat_Runtime_Ctor(TodoElement_CleanSplat.Runtime self) { }

        [Restores(CSR, ".ctor")]
        public static void CleanSplat_Runtime_Ctor4(TodoElement_CleanSplat.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(CSR, "get_BaseElement")]
        public static TodoElement_CleanSplat CleanSplat_Runtime_get_BaseElement(TodoElement_CleanSplat.Runtime self) =>
            (TodoElement_CleanSplat)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(CSR, "SerializeDynamicElements")]
        public static void CleanSplat_Runtime_SerializeDynamicElements(TodoElement_CleanSplat.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(83, ref TodoElement_CleanSplat.Runtime.__f_m_value(self), 0);
        }

        [Restores(CSR, "get_IsComplete")]
        public static bool CleanSplat_Runtime_get_IsComplete(TodoElement_CleanSplat.Runtime self) =>
            TodoElement_CleanSplat.Runtime.__f_m_value(self) >= TodoElement_CleanSplat.__f_m_target(self.BaseElement);

        [Restores(CSR, "InitInternal")]
        public static void CleanSplat_Runtime_InitInternal(TodoElement_CleanSplat.Runtime self) {
            TodoElement_CleanSplat.Runtime.__f_m_value(self) = 0;
        }

        [Restores(CSR, "GetText")]
        public static LocalizedString CleanSplat_Runtime_GetText(TodoElement_CleanSplat.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("0", LocalizationUtils.FormatNumber(TodoElement_CleanSplat.Runtime.__f_m_value(self)));
            self.Title.AddParameter("1", LocalizationUtils.FormatNumber(TodoElement_CleanSplat.__f_m_target(self.BaseElement)));
            return self.Title;
        }

        [Restores(CSR, "RegisterEventsInternal")]
        public static void CleanSplat_Runtime_RegisterEventsInternal(TodoElement_CleanSplat.Runtime self) {
            GlobalEvents.OnTerrainStateChanged.AddListener(new Action<LevelData.Level, int, MaintenanceSystem.MaintenanceCell, MaintenanceState>(self.EVENT_OnTerrainStateChanged));
        }

        [Restores(CSR, "DeregisterEventsInternal")]
        public static void CleanSplat_Runtime_DeregisterEventsInternal(TodoElement_CleanSplat.Runtime self) {
            GlobalEvents.OnTerrainStateChanged.RemoveListener(new Action<LevelData.Level, int, MaintenanceSystem.MaintenanceCell, MaintenanceState>(self.EVENT_OnTerrainStateChanged));
        }

        // a_arg4 is the state the cell had before: only a cell that was not clean and is clean now counts.
        [Restores(CSR, "EVENT_OnTerrainStateChanged")]
        public static void CleanSplat_Runtime_EVENT_OnTerrainStateChanged(TodoElement_CleanSplat.Runtime self, LevelData.Level a_arg1,
            int a_arg2, MaintenanceSystem.MaintenanceCell a_arg3, MaintenanceState a_arg4) {
            if (a_arg4 == MaintenanceState.CLEAN) return;
            if (a_arg3.Terrain.State != MaintenanceState.CLEAN) return;
            TodoElement_CleanSplat.Runtime.__f_m_value(self)++;
            self.TriggerTaskUpdate();
        }

        // =====================================================================================
        // TodoElement_CreateActor: "N actors of this type were created"
        // =====================================================================================

        const string CA = E + "CreateActor";
        const string CAR = E + "CreateActor/Runtime";

        [Restores(CA, ".ctor")]
        public static void CreateActor_Ctor(TodoElement_CreateActor self) { }   // only chains to TodoElementBase..ctor

        [Restores(CA, "CreateItems")]
        public static bool CreateActor_CreateItems(TodoElement_CreateActor self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            var task = new TodoElement_CreateActor.Runtime(a_parentGroup, TodoElement_CreateActor.__f_m_text(self), a_parent, self);
            return RestoredTodoElemA1.AddToRoot(a_parent, task, a_isLoad);
        }

        [Restores(CAR, ".ctor")]
        public static void CreateActor_Runtime_Ctor(TodoElement_CreateActor.Runtime self) { }

        [Restores(CAR, ".ctor")]
        public static void CreateActor_Runtime_Ctor4(TodoElement_CreateActor.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(CAR, "get_BaseElement")]
        public static TodoElement_CreateActor CreateActor_Runtime_get_BaseElement(TodoElement_CreateActor.Runtime self) =>
            (TodoElement_CreateActor)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(CAR, "SerializeDynamicElements")]
        public static void CreateActor_Runtime_SerializeDynamicElements(TodoElement_CreateActor.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(83, ref TodoElement_CreateActor.Runtime.__f_m_value(self), 0);
        }

        [Restores(CAR, "get_IsComplete")]
        public static bool CreateActor_Runtime_get_IsComplete(TodoElement_CreateActor.Runtime self) =>
            TodoElement_CreateActor.Runtime.__f_m_value(self) >= TodoElement_CreateActor.__f_m_target(self.BaseElement);

        [Restores(CAR, "InitInternal")]
        public static void CreateActor_Runtime_InitInternal(TodoElement_CreateActor.Runtime self) {
            TodoElement_CreateActor.Runtime.__f_m_value(self) = 0;
        }

        [Restores(CAR, "GetText")]
        public static LocalizedString CreateActor_Runtime_GetText(TodoElement_CreateActor.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("0", LocalizationUtils.FormatNumber(TodoElement_CreateActor.Runtime.__f_m_value(self)));
            self.Title.AddParameter("1", LocalizationUtils.FormatNumber(TodoElement_CreateActor.__f_m_target(self.BaseElement)));
            self.Title.AddParameter("SPECIFIC", TodoElement_CreateActor.__f_m_itemType(self.BaseElement).m_displayName);
            return self.Title;
        }

        [Restores(CAR, "RegisterEventsInternal")]
        public static void CreateActor_Runtime_RegisterEventsInternal(TodoElement_CreateActor.Runtime self) {
            SingletonManager<ActorManager>.Instance.OnActorCreated.AddListener(new Action<Actor>(self.EVENT_OnActorCreated));
        }

        [Restores(CAR, "DeregisterEventsInternal")]
        public static void CreateActor_Runtime_DeregisterEventsInternal(TodoElement_CreateActor.Runtime self) {
            SingletonManager<ActorManager>.Instance.OnActorCreated.RemoveListener(new Action<Actor>(self.EVENT_OnActorCreated));
        }

        [Restores(CAR, "EVENT_OnActorCreated")]
        public static void CreateActor_Runtime_EVENT_OnActorCreated(TodoElement_CreateActor.Runtime self, Actor a_obj) {
            if (TodoElement_CreateActor.__f_m_itemType(self.BaseElement) != Actor.__f_m_actorType(a_obj)) return;
            TodoElement_CreateActor.Runtime.__f_m_value(self)++;
            self.TriggerTaskUpdate();
        }

        // =====================================================================================
        // TodoElement_DesirePropCount: "the town has N props that serve this desire"
        // =====================================================================================

        const string DP = E + "DesirePropCount";
        const string DPR = E + "DesirePropCount/Runtime";

        [Restores(DP, ".ctor")]
        public static void DesirePropCount_Ctor(TodoElement_DesirePropCount self) { }   // only chains to TodoElementBase..ctor

        [Restores(DP, "CreateItems")]
        public static bool DesirePropCount_CreateItems(TodoElement_DesirePropCount self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            var task = new TodoElement_DesirePropCount.Runtime(a_parentGroup, TodoElement_DesirePropCount.__f_m_text(self), a_parent, self);
            return RestoredTodoElemA1.AddToRoot(a_parent, task, a_isLoad);
        }

        [Restores(DPR, ".ctor")]
        public static void DesirePropCount_Runtime_Ctor(TodoElement_DesirePropCount.Runtime self) { }

        [Restores(DPR, ".ctor")]
        public static void DesirePropCount_Runtime_Ctor4(TodoElement_DesirePropCount.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(DPR, "get_BaseElement")]
        public static TodoElement_DesirePropCount DesirePropCount_Runtime_get_BaseElement(TodoElement_DesirePropCount.Runtime self) =>
            (TodoElement_DesirePropCount)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(DPR, "SerializeDynamicElements")]
        public static void DesirePropCount_Runtime_SerializeDynamicElements(TodoElement_DesirePropCount.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(83, ref TodoElement_DesirePropCount.Runtime.__f_m_value(self), 0);
        }

        [Restores(DPR, "get_IsComplete")]
        public static bool DesirePropCount_Runtime_get_IsComplete(TodoElement_DesirePropCount.Runtime self) =>
            TodoElement_DesirePropCount.Runtime.__f_m_value(self) >= TodoElement_DesirePropCount.__f_m_target(self.BaseElement);

        // Number of props that serve the element's desire right now (InputOutput desire-prop data of the town).
        static int DesirePropCount_Tally(TodoElement_DesirePropCount.Runtime self) {
            DesirePropInfoData data = InputOutputSO.Instance.__f_m_desirePropData(SingletonManager<GameDataManager>.Instance.m_inputOutput);
            return data.GetTally(TodoElement_DesirePropCount.__f_m_desireType(self.BaseElement));
        }

        [Restores(DPR, "InitInternal")]
        public static void DesirePropCount_Runtime_InitInternal(TodoElement_DesirePropCount.Runtime self) {
            TodoElement_DesirePropCount.Runtime.__f_m_value(self) = DesirePropCount_Tally(self);
        }

        [Restores(DPR, "GetText")]
        public static LocalizedString DesirePropCount_Runtime_GetText(TodoElement_DesirePropCount.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("VALUE", LocalizationUtils.FormatNumber(TodoElement_DesirePropCount.Runtime.__f_m_value(self)));
            self.Title.AddParameter("TARGET", LocalizationUtils.FormatNumber(TodoElement_DesirePropCount.__f_m_target(self.BaseElement)));
            return self.Title;
        }

        [Restores(DPR, "RegisterEventsInternal")]
        public static void DesirePropCount_Runtime_RegisterEventsInternal(TodoElement_DesirePropCount.Runtime self) {
            if (SingletonManager<GameDataManager>.Instance.m_inputOutput == null) return;
            InputOutputSO.Instance.__f_m_desirePropData(SingletonManager<GameDataManager>.Instance.m_inputOutput)
                .OnDesirePropsChanged.AddListener(new Action(self.EVENT_OnDeisrePropChanged));
        }

        [Restores(DPR, "DeregisterEventsInternal")]
        public static void DesirePropCount_Runtime_DeregisterEventsInternal(TodoElement_DesirePropCount.Runtime self) {
            if (SingletonManager<GameDataManager>.Instance.m_inputOutput == null) return;
            InputOutputSO.Instance.__f_m_desirePropData(SingletonManager<GameDataManager>.Instance.m_inputOutput)
                .OnDesirePropsChanged.RemoveListener(new Action(self.EVENT_OnDeisrePropChanged));
        }

        [Restores(DPR, "EVENT_OnDeisrePropChanged")]
        public static void DesirePropCount_Runtime_EVENT_OnDeisrePropChanged(TodoElement_DesirePropCount.Runtime self) {
            int previous = TodoElement_DesirePropCount.Runtime.__f_m_value(self);
            int current = DesirePropCount_Tally(self);
            TodoElement_DesirePropCount.Runtime.__f_m_value(self) = current;
            if (previous != current) self.TriggerTaskUpdate();
        }

        // =====================================================================================
        // TodoElement_DestroyActor: "N actors of this type were destroyed"
        // =====================================================================================

        const string DA = E + "DestroyActor";
        const string DAR = E + "DestroyActor/Runtime";

        [Restores(DA, ".ctor")]
        public static void DestroyActor_Ctor(TodoElement_DestroyActor self) { }   // only chains to TodoElementBase..ctor

        [Restores(DA, "CreateItems")]
        public static bool DestroyActor_CreateItems(TodoElement_DestroyActor self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            var task = new TodoElement_DestroyActor.Runtime(a_parentGroup, TodoElement_DestroyActor.__f_m_text(self), a_parent, self);
            return RestoredTodoElemA1.AddToRoot(a_parent, task, a_isLoad);
        }

        [Restores(DAR, ".ctor")]
        public static void DestroyActor_Runtime_Ctor(TodoElement_DestroyActor.Runtime self) { }

        [Restores(DAR, ".ctor")]
        public static void DestroyActor_Runtime_Ctor4(TodoElement_DestroyActor.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(DAR, "get_BaseElement")]
        public static TodoElement_DestroyActor DestroyActor_Runtime_get_BaseElement(TodoElement_DestroyActor.Runtime self) =>
            (TodoElement_DestroyActor)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(DAR, "SerializeDynamicElements")]
        public static void DestroyActor_Runtime_SerializeDynamicElements(TodoElement_DestroyActor.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(83, ref TodoElement_DestroyActor.Runtime.__f_m_value(self), 0);
        }

        [Restores(DAR, "get_IsComplete")]
        public static bool DestroyActor_Runtime_get_IsComplete(TodoElement_DestroyActor.Runtime self) =>
            TodoElement_DestroyActor.Runtime.__f_m_value(self) >= TodoElement_DestroyActor.__f_m_target(self.BaseElement);

        [Restores(DAR, "InitInternal")]
        public static void DestroyActor_Runtime_InitInternal(TodoElement_DestroyActor.Runtime self) {
            TodoElement_DestroyActor.Runtime.__f_m_value(self) = 0;
        }

        [Restores(DAR, "GetText")]
        public static LocalizedString DestroyActor_Runtime_GetText(TodoElement_DestroyActor.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("0", LocalizationUtils.FormatNumber(TodoElement_DestroyActor.Runtime.__f_m_value(self)));
            self.Title.AddParameter("1", LocalizationUtils.FormatNumber(TodoElement_DestroyActor.__f_m_target(self.BaseElement)));
            self.Title.AddParameter("SPECIFIC", TodoElement_DestroyActor.__f_m_itemType(self.BaseElement).m_displayName);
            return self.Title;
        }

        [Restores(DAR, "RegisterEventsInternal")]
        public static void DestroyActor_Runtime_RegisterEventsInternal(TodoElement_DestroyActor.Runtime self) {
            SingletonManager<ActorManager>.Instance.OnActorDestroyed.AddListener(new Action<int, ActorType>(self.EVENT_OnActorDestroyed));
        }

        [Restores(DAR, "DeregisterEventsInternal")]
        public static void DestroyActor_Runtime_DeregisterEventsInternal(TodoElement_DestroyActor.Runtime self) {
            SingletonManager<ActorManager>.Instance.OnActorDestroyed.RemoveListener(new Action<int, ActorType>(self.EVENT_OnActorDestroyed));
        }

        [Restores(DAR, "EVENT_OnActorDestroyed")]
        public static void DestroyActor_Runtime_EVENT_OnActorDestroyed(TodoElement_DestroyActor.Runtime self, int a_arg1, ActorType a_arg2) {
            if (TodoElement_DestroyActor.__f_m_itemType(self.BaseElement) != a_arg2) return;
            TodoElement_DestroyActor.Runtime.__f_m_value(self)++;
            self.TriggerTaskUpdate();
        }

        // Never registered by the native RegisterEventsInternal (only EVENT_OnActorDestroyed is); counts created item actors.
        [Restores(DAR, "EVENT_OnActorCreated")]
        public static void DestroyActor_Runtime_EVENT_OnActorCreated(TodoElement_DestroyActor.Runtime self, Actor a_obj) {
            if (!(Actor.__f_m_actorType(a_obj) is ItemActorType item)) return;
            if (TodoElement_DestroyActor.__f_m_itemType(self.BaseElement) != item) return;
            TodoElement_DestroyActor.Runtime.__f_m_value(self)++;
            self.TriggerTaskUpdate();
        }
    }
}
