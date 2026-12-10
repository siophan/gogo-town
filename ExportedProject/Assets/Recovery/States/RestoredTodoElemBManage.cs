using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Inventories;
using Core.Actors.Permissions;
using Core.Data;
using Core.Debugging;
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
using SlotType = Core.Todo.Elements.TodoElement_ManageBuilding.ESlotType;

namespace GGT.Recovery.States {
    // Goal elements of the to-do lists, part 4: TodoElement_ManageBuilding ("fill N worker / resident / fitout /
    // recipe slots of this building"; the building is the list owner).
    // ISIL TodoElement_ManageBuilding.txt, TodoElement_ManageBuilding_NestedType_Runtime.txt.
    public static class RestoredTodoElemBManage {
        const string M = "Core.Todo.Elements.TodoElement_ManageBuilding";
        const string MR = "Core.Todo.Elements.TodoElement_ManageBuilding/Runtime";

        static GameEventManager Events => SingletonManager<GameEventManager>.Instance;

        [Restores(M, ".ctor")]
        public static void ManageBuilding_Ctor(TodoElement_ManageBuilding self) {
            TodoElement_ManageBuilding.__f_m_numSlotsFilled(self) = 1;
        }

        [Restores(M, "get_DEFAULT_RESIDENT_STRING")]
        public static LocalizedString ManageBuilding_get_DEFAULT_RESIDENT_STRING(TodoElement_ManageBuilding self) =>
            new LocalizedString("Todo/ManageBuilding/Resident");

        [Restores(M, "get_DEFAULT_WORKER_STRING")]
        public static LocalizedString ManageBuilding_get_DEFAULT_WORKER_STRING(TodoElement_ManageBuilding self) =>
            new LocalizedString("Todo/ManageBuilding/Worker");

        [Restores(M, "get_DEFAULT_FITOUT_STRING")]
        public static LocalizedString ManageBuilding_get_DEFAULT_FITOUT_STRING(TodoElement_ManageBuilding self) =>
            new LocalizedString("Todo/ManageBuilding/Fitout");

        [Restores(M, "get_DEFAULT_RECIPE_STRING")]
        public static LocalizedString ManageBuilding_get_DEFAULT_RECIPE_STRING(TodoElement_ManageBuilding self) =>
            new LocalizedString("Todo/ManageBuilding/Recipe");

        // The authored override text, else the default text of the slot type (the DEFAULT_* getters are inlined).
        [Restores(M, "get_Text")]
        public static LocalizedString ManageBuilding_get_Text(TodoElement_ManageBuilding self) {
            ref Core.Common.OverrideValue<LocalizedString> text = ref TodoElement_ManageBuilding.__f_m_text(self);
            if (text.Override) return text.Value;
            switch (TodoElement_ManageBuilding.__f_m_slotType(self)) {
                case SlotType.Worker: return new LocalizedString("Todo/ManageBuilding/Worker");
                case SlotType.Fitout: return new LocalizedString("Todo/ManageBuilding/Fitout");
                case SlotType.Recipe: return new LocalizedString("Todo/ManageBuilding/Recipe");
                case SlotType.Resident: return new LocalizedString("Todo/ManageBuilding/Resident");
                default: throw new ArgumentOutOfRangeException();
            }
        }

        // The task goes into a_parentGroup (inlined RuntimeTodoTask_Group.AddTask), not into the root group.
        [Restores(M, "CreateItems")]
        public static bool ManageBuilding_CreateItems(TodoElement_ManageBuilding self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            TodoElement_ManageBuilding.Runtime task = new TodoElement_ManageBuilding.Runtime(a_parentGroup, self.Text, a_parent, self);
            task.Init(a_isLoad);
            RuntimeTodoTask_Group.__f_m_tasks(a_parentGroup).Add(task);
            return true;
        }

        [Restores(M, "get_ElementEditorDescription")]
        public static string ManageBuilding_get_ElementEditorDescription(TodoElement_ManageBuilding self) =>
            TodoElement_ManageBuilding.__f_m_slotType(self).ToString();

        // ---------------------------------------------------------------- Runtime

        [Restores(MR, "GetText")]
        public static LocalizedString ManageBuilding_Runtime_GetText(TodoElement_ManageBuilding.Runtime self) {
            LocalizedString text = self.Title;
            text.ClearParameters();
            text.SetParameter("NUM_REQUIRED", LocalizationUtils.FormatNumber(TodoElement_ManageBuilding.__f_m_numSlotsFilled(self.Element)));
            text.SetParameter("NUM_FILLED", LocalizationUtils.FormatNumber(self.NumSlotsFilled));
            return text;
        }

        [Restores(MR, "SerializeDynamicElements")]
        public static void ManageBuilding_Runtime_SerializeDynamicElements(TodoElement_ManageBuilding.Runtime self, Serializer a_serializer) { }

        [Restores(MR, "get_IsComplete")]
        public static bool ManageBuilding_Runtime_get_IsComplete(TodoElement_ManageBuilding.Runtime self) {
            int filled = self.NumSlotsFilled;
            return filled >= TodoElement_ManageBuilding.__f_m_numSlotsFilled(self.Element);
        }

        [Restores(MR, "get_NumSlotsFilled")]
        public static int ManageBuilding_Runtime_get_NumSlotsFilled(TodoElement_ManageBuilding.Runtime self) {
            switch (TodoElement_ManageBuilding.__f_m_slotType(self.Element)) {
                case SlotType.Worker: {
                    PermissionsCategory category = GlobalVars.Get<GlobalVars_Actors>().WorkPermission;
                    if (!OwnerModule.Component.Components.TryGet(self.Owner, out OwnerModule.Component ownerC)) return 0;
                    return ownerC.GetPermissionCount(category);
                }
                case SlotType.Fitout: {
                    if (!FitoutModule.Component.Components.TryGet(self.Owner, out FitoutModule.Component fitoutC)) return 0;
                    return fitoutC.HasFitout ? 1 : 0;
                }
                case SlotType.Recipe:
                    return InventoryModuleHelper.GetFilledSlotCount(self.Owner);
                case SlotType.Resident: {
                    PermissionsCategory category = GlobalVars.Get<GlobalVars_Actors>().HomePermission;
                    if (!OwnerModule.Component.Components.TryGet(self.Owner, out OwnerModule.Component ownerC)) return 0;
                    return ownerC.GetPermissionCount(category);
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(MR, "get_Element")]
        public static TodoElement_ManageBuilding ManageBuilding_Runtime_get_Element(TodoElement_ManageBuilding.Runtime self) =>
            (TodoElement_ManageBuilding)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(MR, ".ctor")]
        public static void ManageBuilding_Runtime_Ctor(TodoElement_ManageBuilding.Runtime self) { }

        [Restores(MR, ".ctor")]
        public static void ManageBuilding_Runtime_Ctor(TodoElement_ManageBuilding.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(MR, "RegisterEventsInternal")]
        public static void ManageBuilding_Runtime_RegisterEventsInternal(TodoElement_ManageBuilding.Runtime self) {
            switch (TodoElement_ManageBuilding.__f_m_slotType(self.Element)) {
                case SlotType.Worker:
                case SlotType.Resident: {
                    if (!OwnerModule.Component.Components.TryGet(self.Owner, out OwnerModule.Component _)) {
                        Log.Error(string.Format("Unable to find owner module on {0}", self.Owner), null);
                        break;
                    }
                    ComponentManagerEvents componentEvents = ComponentManager.Instance.Events;
                    componentEvents.AddEventListener<OwnerModule.Component>(self.Owner,
                        new ComponentManagerEvents.ComponentEvents.Delegate(self.OnComponentEvent));
                    if (TodoElement_ManageBuilding.__f_m_slotType(self.Element) != SlotType.Worker) break;
                    if (!TodoElement_ManageBuilding.__f_m_requireHireIfApplicable(self.Element)) break;
                    Events.AddEventListener<GameEventCollection_Tally, GameEvent_Tally>(
                        "HIRE_WORKER", new GameEventManager.EventGroup<GameEvent_Tally>.Delegate(self.OnHireWorkerEvent));
                    break;
                }
                case SlotType.Fitout: {
                    if (!FitoutModule.Component.Components.TryGet(self.Owner, out FitoutModule.Component _)) {
                        Log.Error(string.Format("Unable to find fitout module on {0}", self.Owner), null);
                        break;
                    }
                    ComponentManagerEvents componentEvents = ComponentManager.Instance.Events;
                    componentEvents.AddEventListener<FitoutModule.Component>(self.Owner,
                        new ComponentManagerEvents.ComponentEvents.Delegate(self.OnComponentEvent));
                    break;
                }
                case SlotType.Recipe:
                    Events.AddEventListener<GameEventCollection_SOAction, GameEvent_SOAction>(
                        "EQUIP_RECIPE", new GameEventManager.EventGroup<GameEvent_SOAction>.Delegate(self.OnEquipRecipeEvent));
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(MR, "OnHireWorkerEvent")]
        public static void ManageBuilding_Runtime_OnHireWorkerEvent(TodoElement_ManageBuilding.Runtime self, UID a_eventid, GameEvent_Tally a_data) =>
            self.TriggerTaskUpdate();

        [Restores(MR, "OnEquipRecipeEvent")]
        public static void ManageBuilding_Runtime_OnEquipRecipeEvent(TodoElement_ManageBuilding.Runtime self, UID a_eventid, GameEvent_SOAction a_data) =>
            self.TriggerTaskUpdate();

        [Restores(MR, "OnComponentEvent")]
        public static void ManageBuilding_Runtime_OnComponentEvent(TodoElement_ManageBuilding.Runtime self, int a_actorId) =>
            self.TriggerTaskUpdate();

        [Restores(MR, "DeregisterEventsInternal")]
        public static void ManageBuilding_Runtime_DeregisterEventsInternal(TodoElement_ManageBuilding.Runtime self) {
            switch (TodoElement_ManageBuilding.__f_m_slotType(self.Element)) {
                case SlotType.Worker:
                case SlotType.Resident: {
                    if (!OwnerModule.Component.Components.TryGet(self.Owner, out OwnerModule.Component _)) break;
                    ComponentManagerEvents componentEvents = ComponentManager.Instance.Events;
                    componentEvents.RemoveEventListener<OwnerModule.Component>(self.Owner,
                        new ComponentManagerEvents.ComponentEvents.Delegate(self.OnComponentEvent));
                    if (TodoElement_ManageBuilding.__f_m_slotType(self.Element) != SlotType.Worker) break;
                    if (!TodoElement_ManageBuilding.__f_m_requireHireIfApplicable(self.Element)) break;
                    Events.RemoveEventListener<GameEventCollection_Tally, GameEvent_Tally>(
                        "HIRE_WORKER", new GameEventManager.EventGroup<GameEvent_Tally>.Delegate(self.OnHireWorkerEvent));
                    break;
                }
                case SlotType.Fitout: {
                    if (!FitoutModule.Component.Components.TryGet(self.Owner, out FitoutModule.Component _)) break;
                    ComponentManagerEvents componentEvents = ComponentManager.Instance.Events;
                    componentEvents.RemoveEventListener<FitoutModule.Component>(self.Owner,
                        new ComponentManagerEvents.ComponentEvents.Delegate(self.OnComponentEvent));
                    break;
                }
                case SlotType.Recipe:
                    Events.RemoveEventListener<GameEventCollection_SOAction, GameEvent_SOAction>(
                        "EQUIP_RECIPE", new GameEventManager.EventGroup<GameEvent_SOAction>.Delegate(self.OnEquipRecipeEvent));
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}
