using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Inventories;
using Core.Actors.Permissions;
using Core.Actors.Types;
using Core.Alerts;
using Core.Alerts.AlertTypes;
using Core.Calendar;
using Core.Debugging;
using Core.GameData;
using Core.InputOutput;
using Core.Localization;
using Core.Managers;
using Core.Recipes;
using Core.TownInfo;
using Core.UI.DataTable;
using Core.UI.DataTable.Elements;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets;
using Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.Elements;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.Menus {
    // The TIW_* widgets of the phone's Town Info app (the blocks shown when a section entry is expanded) plus the one
    // TownInfoWidgetBase leaf they need. Translated from isil-annotated/TIW_*.txt.
    public static class RestoredTownTablesWidgets {
        const string W = "Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.";

        static InputOutputData IOData => InputOutputSO.Instance.__f_m_inputOutputData(SingletonManager<GameDataManager>.Instance.m_inputOutput);
        static StorageInfoData StorageData => InputOutputSO.Instance.__f_m_storageData(SingletonManager<GameDataManager>.Instance.m_inputOutput);

        // ================================================================ TownInfoWidgetBase (leaf used by TIW_Permissions)

        [Restores(W + "TownInfoWidgetBase", "get_ComponentEvents")]
        public static ComponentManagerEvents TIWB_get_ComponentEvents(TownInfoWidgetBase self) =>
            SingletonManager<ActorManager>.Instance.m_components.Events;

        // Leaf used by TIW_Group (UIMenu_PhoneApp_TownInfo belongs to no area of this pass): lazily cached component.
        [Restores("Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_TownInfo", "get_Registry")]
        public static TownInfoWidgetRegistry TownInfoApp_get_Registry(UIMenu_PhoneApp_TownInfo self) {
            if ((object)self.m_registry == null) self.m_registry = self.GetComponent<TownInfoWidgetRegistry>();   // plain reference check natively
            return self.m_registry;
        }

        // ================================================================ constructors that only chain to the base

        [Restores(W + "TIW_DataTable", ".ctor")] public static void DataTable_Ctor(TIW_DataTable self) { }
        [Restores(W + "TIW_Heading", ".ctor")] public static void Heading_Ctor(TIW_Heading self) { }
        [Restores(W + "TIW_Label", ".ctor")] public static void Label_Ctor(TIW_Label self) { }
        [Restores(W + "TIW_LocationHeading", ".ctor")] public static void LocationHeading_Ctor(TIW_LocationHeading self) { }
        [Restores(W + "TIW_Group", ".ctor")] public static void Group_Ctor(TIW_Group self) { }
        [Restores(W + "TIW_IndustryOutput", ".ctor")] public static void IndustryOutput_Ctor(TIW_IndustryOutput self) { }
        [Restores(W + "TIW_InputOutput", ".ctor")] public static void InputOutput_Ctor(TIW_InputOutput self) { }
        [Restores(W + "TIW_ItemStorage", ".ctor")] public static void ItemStorage_Ctor(TIW_ItemStorage self) { }
        [Restores(W + "TIW_Permissions", ".ctor")] public static void Permissions_Ctor(TIW_Permissions self) { }
        [Restores(W + "TIW_Workers", ".ctor")] public static void Workers_Ctor(TIW_Workers self) { }
        [Restores(W + "TIW_AlertHistory", ".ctor")] public static void AlertHistory_Ctor(TIW_AlertHistory self) { }
        [Restores(W + "TIW_Owner", ".ctor")] public static void Owner_Ctor(TIW_Owner self) { }
        [Restores(W + "TIW_Recipes", ".ctor")] public static void Recipes_Ctor(TIW_Recipes self) { }

        // ================================================================ TIW_LocationHeading

        [Restores(W + "TIW_LocationHeading", "RefreshInternal")]
        public static void LocationHeading_RefreshInternal(TIW_LocationHeading self) => self.m_buildingTitle.Bind(self.m_actorId);

        // ================================================================ TIW_AlertHistory
        // Alert events of an actor that were displayed within the last 5 in-game minutes.

        [Restores(W + "TIW_AlertHistory", "OnReturnToPoolInternal")]
        public static void AlertHistory_OnReturnToPoolInternal(TIW_AlertHistory self) => self.__base_OnReturnToPoolInternal();

        [Restores(W + "TIW_AlertHistory", "RefreshInternal")]
        public static void AlertHistory_RefreshInternal(TIW_AlertHistory self) {
            self.ReturnAllElements();
            if (SingletonManager<AlertManager>.Instance.m_activeAlerts.TryGetValue(self.m_id, out AlertGroup group)) {
                foreach (AlertEvent alert in group.AlertEvents) {
                    CalendarTime now = SingletonManager<CalendarManager>.Instance.m_time;
                    if (now.DiffInMinutes(alert.DisplayTime) > 5) continue;
                    self.GetElement().Set(alert);
                }
            }
            self.AlignElements();
        }

        // ================================================================ TIW_Group

        [Restores(W + "TIW_Group", "Set")]
        public static void Group_Set(TIW_Group self, TownInfoRuntimeData.SectionData a_data) => self.m_data = a_data;

        [Restores(W + "TIW_Group", "OnReturnToPoolInternal")]
        public static void Group_OnReturnToPoolInternal(TIW_Group self) {
            self.__base_OnReturnToPoolInternal();
            if (self.m_parent is UIMenu_PhoneApp_TownInfo app) {
                app.Registry.ClearWidgets(self);
                return;
            }
            Log.Error((object)"Unable to refresh, this is not the town info app :'(");
        }

        // Lays out the child widgets, then sizes the indent container to the contents (+10) and itself to the indent (+5).
        [Restores(W + "TIW_Group", "RefreshInternal")]
        public static void Group_RefreshInternal(TIW_Group self) {
            if (!(self.m_parent is UIMenu_PhoneApp_TownInfo app)) {
                Log.Error((object)"Unable to refresh, this is not the town info app :'(");
                return;
            }
            app.Registry.ActivateAndAlignWidgets(self);
            RectTransform contents = self.m_contentsContainer;
            RectTransform indent = self.m_indentContainer;
            indent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contents.rect.height + 10f);
            RectTransform own = self.RectTransform;
            own.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, self.m_indentContainer.rect.height + 5f);
        }

        // ================================================================ TIW_IndustryOutput
        // Output table of an industry: item icon, number of zone actors outputting it, storage, town input demand.

        const string IO = W + "TIW_IndustryOutput";

        [Restores(IO, "Set")]
        public static void IndustryOutput_Set(TIW_IndustryOutput self, TownInfoRuntimeData.IndustryData a_data) {
            self.Unsubscribe();
            self.m_activeData = a_data;
            self.m_activeData.ItemOutput.Data.OnDataUpdated.AddListener(new Action(self.EVENT_OnDataUpdated));
            self.m_subscribed = true;
        }

        [Restores(IO, "Unsubscribe")]
        public static void IndustryOutput_Unsubscribe(TIW_IndustryOutput self) {
            if (!self.m_subscribed) return;
            self.m_activeData.ItemOutput.Data.OnDataUpdated.RemoveListener(new Action(self.EVENT_OnDataUpdated));
            self.m_subscribed = false;
        }

        [Restores(IO, "OnReturnToPoolInternal")]
        public static void IndustryOutput_OnReturnToPoolInternal(TIW_IndustryOutput self) {
            self.__base_OnReturnToPoolInternal();
            self.Unsubscribe();
            self.m_activeData = null;
        }

        [Restores(IO, "RefreshInternal")]
        public static void IndustryOutput_RefreshInternal(TIW_IndustryOutput self) {
            if (TIW_IndustryOutput.s_outputDataTableSchema == null) {
                TIW_IndustryOutput.s_outputDataTableSchema = new DataTableSchema<TownInfoRuntimeData.IndustryData.OutputData>();
                TIW_IndustryOutput.s_outputDataTableSchema.SetColumnGetter<AssetReferenceSprite>(0, TIW_IndustryOutput.GetIcon, -1f);
                TIW_IndustryOutput.s_outputDataTableSchema.SetColumnGetter<string>(1, TIW_IndustryOutput.GetOutputs, 5f);
                TIW_IndustryOutput.s_outputDataTableSchema.SetColumnGetter<string>(2, TIW_IndustryOutput.GetStorage, 5f);
                TIW_IndustryOutput.s_outputDataTableSchema.SetColumnGetter<string>(3, TIW_IndustryOutput.GetInputs, 5f);
            }
            self.m_table.Clear();
            self.m_table.RegisterPrefabType<UI_DataTableElement_Icon>(0);
            self.m_table.RegisterPrefabType<UI_DataTableElement_String>(1);
            self.m_table.RegisterPrefabType<UI_DataTableElement_String>(2);
            self.m_table.RegisterPrefabType<UI_DataTableElement_String>(3);
            self.m_table.Set(TIW_IndustryOutput.s_outputDataTableSchema, self.m_activeData.ItemOutput);
            RectTransform own = self.RectTransform;
            own.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, self.m_table.RectTransform.rect.height);
        }

        // Re-populates every cell of the table in place.
        [Restores(IO, "EVENT_OnDataUpdated")]
        public static void IndustryOutput_EVENT_OnDataUpdated(TIW_IndustryOutput self) {
            UI_DataTable table = self.m_table;
            for (int row = 0; row < table.m_rows.Count; row++) {
                UI_DataTableRow rowView = table.m_rows[row];
                for (int column = 0; column < rowView.m_elements.Count; column++)
                    rowView.m_elements[column].Populate(table, row, column);
            }
        }

        [Restores(IO, "GetIcon")]
        public static AssetReferenceSprite IndustryOutput_GetIcon(TownInfoRuntimeData.IndustryData.OutputData a_contents, int a_row) =>
            IconModule.GetIcon(a_contents.Rows[a_row]);

        // Number of actors of this industry zone that output the item.
        [Restores(IO, "GetOutputs")]
        public static string IndustryOutput_GetOutputs(TownInfoRuntimeData.IndustryData.OutputData a_contents, int a_row) {
            ItemActorType item = a_contents.Rows[a_row];
            InputOutputData inputOutput = IOData;
            int count = 0;
            using (ThreadSafeListPool<IOSummary>.Get(out List<IOSummary> summaries)) {
                inputOutput.GetSummariesWithOutput(item, ref summaries, out int _);
                foreach (IOSummary summary in summaries)
                    if (a_contents.Data.AllZoneActors.Contains(summary.Actor)) count++;
                return count.ToString();
            }
        }

        [Restores(IO, "GetInputs")]
        public static string IndustryOutput_GetInputs(TownInfoRuntimeData.IndustryData.OutputData a_contents, int a_row) {
            ItemActorType item = a_contents.Rows[a_row];
            return IOData.GetInputQuantity(item).ToString();
        }

        // Quantity stored in the industry's deposit storages.
        [Restores(IO, "GetStorage")]
        public static string IndustryOutput_GetStorage(TownInfoRuntimeData.IndustryData.OutputData a_contents, int a_row) {
            ItemActorType item = a_contents.Rows[a_row];
            return StorageData.GetQuantities(item, a_contents.Data.CanDepositStorage, out int _).ToString();
        }

        // ================================================================ TIW_InputOutput

        [Restores(W + "TIW_InputOutput", "Set")]
        public static void InputOutput_Set(TIW_InputOutput self, ItemActorType a_item, int a_actorId, bool a_isInput) {
            self.m_item = a_item;
            self.m_actorId = a_actorId;
            self.m_isInput = a_isInput;
        }

        [Restores(W + "TIW_InputOutput", "RefreshInternal")]
        public static void InputOutput_RefreshInternal(TIW_InputOutput self) {
            ActorComponent actor = ActorComponent.Components.Get(self.m_actorId);
            string prefix = self.m_isInput ? "Input" : "Output";
            self.m_label.text = prefix + ": " + actor.DisplayName.GetTranslation();
        }

        // ================================================================ TIW_ItemStorage
        // Worker storage / fitout storage / loose (floor) quantity of one item.

        [Restores(W + "TIW_ItemStorage", "Set")]
        public static void ItemStorage_Set(TIW_ItemStorage self, ItemActorType a_itemActorType) => self.m_item = a_itemActorType;

        [Restores(W + "TIW_ItemStorage", "RefreshInternal")]
        public static void ItemStorage_RefreshInternal(TIW_ItemStorage self) {
            StorageInfoData storage = StorageData;
            int stored = 0;
            if (!storage.ItemToStorageCache.TryGetValue(self.m_item, out HashSet<int> _)) {
                self.m_workerStorageLabel.text = "0";
                self.m_fitoutStorageLabel.text = "0";
            } else {
                stored = storage.GetQuantities(self.m_item, out int workerQuantity);
                self.m_workerStorageLabel.text = LocalizationUtils.FormatNumber(workerQuantity);
                self.m_fitoutStorageLabel.text = LocalizationUtils.FormatNumber(stored - workerQuantity);
            }
            int total = SingletonManager<ActorManager>.Instance.GetNumberOfActors(self.m_item);
            self.m_floorStorageLabel.text = LocalizationUtils.FormatNumber(total - stored);
        }

        // ================================================================ TIW_Owner
        // One element per assignable owner slot of the actor.

        [Restores(W + "TIW_Owner", "RefreshInternal")]
        public static void Owner_RefreshInternal(TIW_Owner self) {
            if (!OwnerModule.Component.Components.TryGet(self.m_actorId, out OwnerModule.Component owner)) return;
            for (int i = 0; i < owner.Source.AssignableSlots.Length; i++) {
                int guid = owner.Source.AssignableSlots[i].GUID;
                self.GetElement().Set(self.m_actorId, guid);
            }
            self.AlignElements();
        }

        // ================================================================ TIW_Recipes
        // One element per recipe slot of the fitout's recipe inventory (empty slots shown as such).

        [Restores(W + "TIW_Recipes", "RefreshInternal")]
        public static void Recipes_RefreshInternal(TIW_Recipes self) {
            self.ReturnAllElements();
            if (!InventoryModuleHelper.TryGetRecipeInventory(self.m_actorId, out InventoryModuleBase<Recipe>.Component inventory)) return;
            InventoryModuleBase<Recipe>.Slot[] slots = InventoryModuleBase<Recipe>.__f_m_slots(inventory.Source);
            for (int i = 0; i < slots.Length; i++) {
                InventoryModuleBase<Recipe>.Slot slot = slots[i];
                TIWE_Recipe element = self.GetElement();
                Dictionary<int, Recipe> equipped = InventoryModuleBase<Recipe>.Component.__f_m_slots(ref inventory);
                if (equipped != null && equipped.TryGetValue(slot.GUID, out Recipe recipe) && recipe != null) element.Set(recipe);
                else element.SetEmpty();
            }
            self.AlignElements();
        }

        // ================================================================ TIW_Permissions
        // Home / work assignment of a townie: category title, then the assigned building or the "empty" container.

        const string PM = W + "TIW_Permissions";

        [Restores(PM, "Set")]
        public static void Permissions_Set(TIW_Permissions self, int a_actorId, PermissionsCategory a_category) {
            self.m_actorId = a_actorId;
            self.m_category = a_category;
        }

        [Restores(PM, "RegisterEventsInternal")]
        public static void Permissions_RegisterEventsInternal(TIW_Permissions self) {
            ComponentManagerEvents events = self.ComponentEvents;
            events.AddEventListener<PermissionsModule.Component>(self.m_actorId, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPermissionsChanged));
        }

        [Restores(PM, "DeregisterEventsInternal")]
        public static void Permissions_DeregisterEventsInternal(TIW_Permissions self) {
            ComponentManagerEvents events = self.ComponentEvents;
            events.RemoveEventListener<PermissionsModule.Component>(self.m_actorId, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPermissionsChanged));
        }

        [Restores(PM, "EVENT_OnPermissionsChanged")]
        public static void Permissions_EVENT_OnPermissionsChanged(TIW_Permissions self, int a_actorId) {
            self.BeforeRefreshInternal();
            self.RefreshInternal();
        }

        [Restores(PM, "RefreshInternal")]
        public static void Permissions_RefreshInternal(TIW_Permissions self) {
            PermissionsModule.Component permissions = PermissionsModule.Component.Components.Get(self.m_actorId);
            int source = permissions.GetFirstPermissionSource(self.m_category);
            self.m_headingLabel.Set(self.m_category.Title);
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(source, out Actor _)) {
                self.m_buildingTitle.Bind(source);
                self.m_buildingTitle.Activate(true);
                self.m_emptyContainer.SetActive(false);
            } else {
                self.m_buildingTitle.Deactivate(true);
                self.m_emptyContainer.SetActive(true);
            }
        }

        // ================================================================ TIW_Workers
        // One label per owner slot ("<permission>: Locked / Free / <worker name>"), as many as there are labels.

        [Restores(W + "TIW_Workers", "HideAll")]
        public static void Workers_HideAll(TIW_Workers self) {
            foreach (TextMeshProUGUI label in self.m_labels) label.gameObject.SetActive(false);
            RectTransform own = self.RectTransform;
            own.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 0f);
        }

        [Restores(W + "TIW_Workers", "RefreshInternal")]
        public static void Workers_RefreshInternal(TIW_Workers self) {
            if (!OwnerModule.Component.Components.TryGetInParents(self.m_actorId, out OwnerModule.Component owner, out int _)) {
                self.HideAll();
                return;
            }
            OwnerModule.OwnerSlot[] slots = owner.Source.AssignableSlots;
            int count = 0;
            for (int i = 0; i < slots.Length; i++) {
                OwnerModule.OwnerSlot slot = slots[i];
                bool locked = owner.IsSlotLocked(slot.GUID);
                string prefix = slot.Definition.Value.DisplayTitle.GetTranslation() + ": ";
                string state;
                if (locked) state = "Locked";
                else {
                    Dictionary<int, int> managed = OwnerModule.Component.__f_m_managedSlots(ref owner);
                    if (managed != null && managed.TryGetValue(slot.GUID, out int worker))
                        state = ActorComponent.Components.Get(worker).DisplayName.GetTranslation();
                    else state = "Free";
                }
                self.m_labels[count].text = prefix + state;
                self.m_labels[count].gameObject.SetActive(true);
                count++;
                if (count >= self.m_labels.Length) break;
            }
            RectTransform own = self.RectTransform;
            own.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, count * self.m_labels[0].rectTransform.rect.height);
            for (int i = count; i < self.m_labels.Length; i++) self.m_labels[i].gameObject.SetActive(false);
        }
    }
}
