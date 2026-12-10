using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Alerts;
using Core.Couriers;
using Core.GameData;
using Core.InputOutput;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Recipes;
using Core.TownInfo.DataTables;
using Core.UI.DataTable;
using Core.UI.DataTable.Elements;
using Core.Utils;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.Menus {
    // The expanded tables of the phone's Town Info app (Core.TownInfo.DataTables.*): each type is an IDataTableContents
    // (headings, rows, element prefabs per column) plus a static DataTableSchema whose column getters produce the cell values.
    // Translated from isil-annotated/{IndustryMachineData,CourierTableData,IngredientData,ItemInputData,ItemOutputData,
    // ItemStorageData}.txt.
    public static class RestoredTownTables {
        // GameDataManager.m_inputOutput -> the live InputOutputData / StorageInfoData (inlined field chains natively).
        static InputOutputData IOData => InputOutputSO.Instance.__f_m_inputOutputData(SingletonManager<GameDataManager>.Instance.m_inputOutput);
        static StorageInfoData StorageData => InputOutputSO.Instance.__f_m_storageData(SingletonManager<GameDataManager>.Instance.m_inputOutput);

        // ================================================================ IndustryMachineData
        // One row per maker / auto forager of an industry anchor: position, maker icon, output icon, status (every 2 s).

        const string IMD = "Core.TownInfo.DataTables.IndustryMachineData";

        [Restores(IMD, ".cctor")]
        public static void IMD_Cctor() {
            IndustryMachineData.__f_m_headings() = new LocalizedString[] {
                new LocalizedString("DataTables/Common/Location"),
                new LocalizedString("DataTables/IndustryMachineData/Column2"),
                new LocalizedString("DataTables/IndustryMachineData/Column3"),
                new LocalizedString("DataTables/IndustryMachineData/Column4"),
            };
        }

        [Restores(IMD, ".ctor")]
        public static void IMD_Ctor(IndustryMachineData self, int a_anchorId) {
            IndustryMachineData.__f_m_alertStateCache(self) = new Dictionary<int, bool>();
            self.Rows = new List<int>();
            self.AnchorId = a_anchorId;
        }

        [Restores(IMD, "get_Headings")]
        public static LocalizedString[] IMD_get_Headings(IndustryMachineData self) => IndustryMachineData.__f_m_headings();

        [Restores(IMD, "get_RowCount")]
        public static int IMD_get_RowCount(IndustryMachineData self) => self.Rows.Count;

        // Natively a fresh (empty) callback on every read, so nothing can stay subscribed to it.
        [Restores(IMD, "get_OnAlertStateChanged")]
        public static Callback<int, bool> IMD_get_OnAlertStateChanged(IndustryMachineData self) => new Callback<int, bool>();

        [Restores(IMD, "TriggerStateChange")]
        public static void IMD_TriggerStateChange(IndustryMachineData self, int a_row, bool a_value) {
            Dictionary<int, bool> cache = IndustryMachineData.__f_m_alertStateCache(self);
            if (!cache.TryGetValue(a_row, out bool cached) || cached != a_value) self.OnAlertStateChanged?.Invoke(a_row, a_value);
            IndustryMachineData.__f_m_alertStateCache(self)[a_row] = a_value;
        }

        [Restores(IMD, "RegisterPrefabs")]
        public static void IMD_RegisterPrefabs(IndustryMachineData self, UI_DataTable a_table) {
            a_table.RegisterPrefabType<UI_DataTableElement_ActorPosition>(0);
            a_table.RegisterPrefabType<UI_DataTableElement_Icon>(1);
            a_table.RegisterPrefabType<UI_DataTableElement_Icon>(2);
            a_table.RegisterPrefabType<UI_DataTableElement_LocalizedString>(3);
        }

        [Restores(IMD, "BuildSchema")]
        public static void IMD_BuildSchema() {
            IndustryMachineData.Schema = new DataTableSchema<IndustryMachineData>();
            IndustryMachineData.Schema.SetColumnGetter<int>(0, IndustryMachineData.Schema_GetTarget, -1f);
            IndustryMachineData.Schema.SetColumnGetter<AssetReferenceSprite>(1, IndustryMachineData.Schema_GetMakerIcon, -1f);
            IndustryMachineData.Schema.SetColumnGetter<AssetReferenceSprite>(2, IndustryMachineData.Schema_GetOutputIcon, -1f);
            IndustryMachineData.Schema.SetColumnGetter<LocalizedString>(3, IndustryMachineData.Schema_GetStatus, 2f);
            IndustryMachineData.Schema.m_rowStateGetter = IndustryMachineData.Schema_GetRowState;   // SetRowStateGetter, inlined natively
        }

        [Restores(IMD, "Schema_GetRowState")]
        public static bool IMD_Schema_GetRowState(IndustryMachineData a_contents, int a_row) =>
            CollectionExtensions.GetValueOrDefault(IndustryMachineData.__f_m_alertStateCache(a_contents), a_row);

        [Restores(IMD, "Schema_GetTarget")]
        public static int IMD_Schema_GetTarget(IndustryMachineData a_contents, int a_row) => a_contents.Rows[a_row];

        [Restores(IMD, "Schema_GetMakerIcon")]
        public static AssetReferenceSprite IMD_Schema_GetMakerIcon(IndustryMachineData a_contents, int a_row) =>
            IconModule.GetIconOrElse(a_contents.Rows[a_row], null);

        // Icon of the first item the machine can output (IOSummary.OutputPotential with a positive quantity).
        [Restores(IMD, "Schema_GetOutputIcon")]
        public static AssetReferenceSprite IMD_Schema_GetOutputIcon(IndustryMachineData a_contents, int a_row) {
            int actorId = a_contents.Rows[a_row];
            if (!IOData.Summaries.TryGetValue(actorId, out IOSummary summary)) return null;
            if (summary.OutputPotential.Count <= 0) return null;
            foreach (KeyValuePair<ItemActorType, int> output in summary.OutputPotential)
                if (output.Value > 0) return IconModule.GetIcon(output.Key);
            return null;
        }

        [Restores(IMD, "Schema_GetStatus")]
        public static LocalizedString IMD_Schema_GetStatus(IndustryMachineData a_contents, int a_row) {
            int actorId = a_contents.Rows[a_row];
            if (AutoForagerModule.Component.Components.TryGet(actorId, out AutoForagerModule.Component forager)) {
                switch (forager.State) {
                    case AutoForagerModule.Component.EState.Idle: return new LocalizedString("DataTables/IndustryMachineData/Status/AutoProcessor_Idle");
                    case AutoForagerModule.Component.EState.Processing: return new LocalizedString("DataTables/IndustryMachineData/Status/AutoProcessor_Processing");
                    case AutoForagerModule.Component.EState.Full: return new LocalizedString("DataTables/IndustryMachineData/Status/AutoProcessor_Full");
                    case AutoForagerModule.Component.EState.NoForageTarget: return new LocalizedString("DataTables/IndustryMachineData/Status/AutoProcessor_NoForage");
                    default: throw new ArgumentOutOfRangeException();
                }
            }
            if (!ActorStateModule.Components.TryGet(actorId, out ActorStateModule.Component state)) return LocalizedString.Empty;
            return state.States.Contains(ActorStateModule.EState.Working)
                ? new LocalizedString("DataTables/IndustryMachineData/Status/ActorState_Working")
                : new LocalizedString("DataTables/IndustryMachineData/Status/ActorState_Idle");
        }

        // Makers first, then auto foragers; the alert cache is rebuilt per row.
        [Restores(IMD, "Refresh")]
        public static void IMD_Refresh(IndustryMachineData self) {
            IndustryMachineData.__f_m_alertStateCache(self).Clear();
            self.Rows.Clear();
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData(out IndustryResourceData data)) return;
            IndustryResourceData.Data industry = data.GetOrCreateData(self.AnchorId);
            foreach (KeyValuePair<int, Core.Actors.Makers.MakerModule.Ref> maker in industry.Makers) self.Rows.Add(maker.Key);
            foreach (int forager in industry.AutoForagers) self.Rows.Add(forager);
            for (int row = 0; row < self.Rows.Count; row++)
                IndustryMachineData.__f_m_alertStateCache(self)[row] = AlertManager.HasActiveAlert(self.Rows[row]);
        }

        // ================================================================ CourierTableData
        // One row per (client, item) with outstanding courier requests: icon, client position, required / en route / available.

        const string CTD = "Core.TownInfo.DataTables.CourierTableData";

        [Restores(CTD, ".cctor")]
        public static void CTD_Cctor() {
            CourierTableData.__f_m_headings() = new LocalizedString[] {
                new LocalizedString("FitoutData/IngredientsTable/Column1"),
                new LocalizedString("DataTables/Common/Location"),
                new LocalizedString("CourierTableData/IngredientsTable/Column3"),
                new LocalizedString("CourierTableData/IngredientsTable/Column4"),
                new LocalizedString("FitoutData/IngredientsTable/Column3"),
            };
        }

        [Restores(CTD, ".ctor")]
        public static void CTD_Ctor(CourierTableData self) {
            CourierTableData.__f_m_rows(self) = new List<CourierTableData.Info>();
            if (CourierTableData.Schema == null) CourierTableData.BuildSchema();
        }

        [Restores(CTD, "get_Headings")]
        public static LocalizedString[] CTD_get_Headings(CourierTableData self) => CourierTableData.__f_m_headings();

        [Restores(CTD, "get_RowCount")]
        public static int CTD_get_RowCount(CourierTableData self) => CourierTableData.__f_m_rows(self).Count;

        [Restores(CTD, "RegisterPrefabs")]
        public static void CTD_RegisterPrefabs(CourierTableData self, UI_DataTable a_table) {
            a_table.RegisterPrefabType<UI_DataTableElement_Icon>(0);
            a_table.RegisterPrefabType<UI_DataTableElement_ActorPosition>(1);
            a_table.RegisterPrefabType<UI_DataTableElement_String>(2);
            a_table.RegisterPrefabType<UI_DataTableElement_String>(3);
            a_table.RegisterPrefabType<UI_DataTableElement_String>(4);
        }

        [Restores(CTD, "BuildSchema")]
        public static void CTD_BuildSchema() {
            CourierTableData.Schema = new DataTableSchema<CourierTableData>();
            CourierTableData.Schema.SetColumnGetter<AssetReferenceSprite>(0, CourierTableData.Schema_GetIcon, -1f);
            CourierTableData.Schema.SetColumnGetter<int>(1, CourierTableData.Schema_GetLocation, -1f);
            CourierTableData.Schema.SetColumnGetter<string>(2, CourierTableData.Schema_GetRequired, 5f);
            CourierTableData.Schema.SetColumnGetter<string>(3, CourierTableData.Schema_GetEnRoute, 5f);
            CourierTableData.Schema.SetColumnGetter<string>(4, CourierTableData.Schema_GetAvailable, 5f);
        }

        [Restores(CTD, "Schema_GetIcon")]
        public static AssetReferenceSprite CTD_Schema_GetIcon(CourierTableData a_contents, int a_row) =>
            IconModule.GetIcon(CourierTableData.__f_m_rows(a_contents)[a_row].Type);

        [Restores(CTD, "Schema_GetLocation")]
        public static int CTD_Schema_GetLocation(CourierTableData a_contents, int a_row) => CourierTableData.__f_m_rows(a_contents)[a_row].Client;

        // Outstanding (still requested) quantity of the item at that client.
        [Restores(CTD, "Schema_GetRequired")]
        public static string CTD_Schema_GetRequired(CourierTableData a_contents, int a_row) {
            int client = CourierTableData.__f_m_rows(a_contents)[a_row].Client;
            ItemActorType type = CourierTableData.__f_m_rows(a_contents)[a_row].Type;
            CourierClientModule.Component component = CourierClientModule.Component.Components.Get(client);
            if (component.Requests != null && component.Requests.OutstandingItemTotals.TryGetValue(type, out int quantity))
                return LocalizationUtils.FormatNumber(quantity);
            return LocalizationUtils.FormatNumber(0);
        }

        // Quantity of the item in the client's active courier orders.
        [Restores(CTD, "Schema_GetEnRoute")]
        public static string CTD_Schema_GetEnRoute(CourierTableData a_contents, int a_row) {
            int client = CourierTableData.__f_m_rows(a_contents)[a_row].Client;
            ItemActorType type = CourierTableData.__f_m_rows(a_contents)[a_row].Type;
            CourierClientModule.Component component = CourierClientModule.Component.Components.Get(client);
            if (component.ActiveOrders == null) return LocalizationUtils.FormatNumber(0);
            int total = 0;
            foreach (CourierOrder order in component.ActiveOrders)
                if (order.ItemsToCollect.TryGetValue(type, out int quantity)) total += quantity;
            return LocalizationUtils.FormatNumber(total);
        }

        // Quantity of the item stored in the storages the courier system knows hold it.
        [Restores(CTD, "Schema_GetAvailable")]
        public static string CTD_Schema_GetAvailable(CourierTableData a_contents, int a_row) {
            ItemActorType type = CourierTableData.__f_m_rows(a_contents)[a_row].Type;
            int total = 0;
            if (!CourierSystem.__f_s_itemToStorageLocationsCache().TryGetValue(type, out List<int> storages)) return LocalizationUtils.FormatNumber(0);
            foreach (int storage in storages) total += StorageModule.Component.GetStoredQuantity(storage, type);
            return LocalizationUtils.FormatNumber(total);
        }

        [Restores(CTD, "Refresh")]
        public static void CTD_Refresh(CourierTableData self) {
            CourierTableData.__f_m_rows(self).Clear();
            using (ThreadSafeListPool<int>.Get(out List<int> clients)) {
                CourierClientModule.Component.Components.GetActors(clients);
                foreach (int clientId in clients) {
                    if (!CourierClientModule.Component.Components.TryGet(clientId, out CourierClientModule.Component component)) continue;
                    if (component.Requests == null || component.Requests.OutstandingItemTotals == null) continue;
                    foreach (KeyValuePair<ItemActorType, int> request in component.Requests.OutstandingItemTotals) {
                        if (request.Value == 0) continue;
                        CourierTableData.__f_m_rows(self).Add(new CourierTableData.Info { Client = clientId, Type = request.Key });
                    }
                }
            }
        }

        // ================================================================ IngredientData
        // One row per input item of a fitout's recipes: icon, stored / required, available to workers, produced in town.

        const string IGD = "Core.TownInfo.DataTables.IngredientData";

        [Restores(IGD, ".cctor")]
        public static void IGD_Cctor() {
            IngredientData.__f_m_headings() = new LocalizedString[] {
                new LocalizedString("FitoutData/IngredientsTable/Column1"),
                new LocalizedString("FitoutData/IngredientsTable/Column2"),
                new LocalizedString("FitoutData/IngredientsTable/Column3"),
                new LocalizedString("FitoutData/IngredientsTable/Column4"),
            };
        }

        [Restores(IGD, ".ctor")]
        public static void IGD_Ctor(IngredientData self, int a_fitoutId) {
            self.Rows = new List<ItemActorType>();
            if (!InventoryModuleHelper.TryGetRecipeInventory(a_fitoutId, out InventoryModuleBase<Recipe>.Component inventory)) return;
            self.InventoryId = inventory.ActorId;
            self.StorageInId = Actor.__f_m_id(inventory.GetInputStorage());
            if (InventoryModuleBase<Recipe>.Component.__f_m_slots(ref inventory) == null) return;
            using (ThreadSafeListPool<ActorType>.Get(out List<ActorType> inputs)) {
                inventory.Source.GetInputs(inventory, ref inputs, true);
                foreach (ActorType input in inputs)
                    if (input is ItemActorType item) self.Rows.Add(item);
            }
        }

        [Restores(IGD, "get_Headings")]
        public static LocalizedString[] IGD_get_Headings(IngredientData self) => IngredientData.__f_m_headings();

        [Restores(IGD, "get_RowCount")]
        public static int IGD_get_RowCount(IngredientData self) => self.Rows.Count;

        [Restores(IGD, "get_OnAlertStateChanged")]
        public static Callback<int, bool> IGD_get_OnAlertStateChanged(IngredientData self) => null;

        [Restores(IGD, "RegisterPrefabs")]
        public static void IGD_RegisterPrefabs(IngredientData self, UI_DataTable a_table) {
            a_table.RegisterPrefabType<UI_DataTableElement_Icon>(0);
            a_table.RegisterPrefabType<UI_DataTableElement_String>(1);
            a_table.RegisterPrefabType<UI_DataTableElement_String>(2);
            a_table.RegisterPrefabType<UI_DataTableElement_LocalizedString>(3);
        }

        [Restores(IGD, "BuildSchema")]
        public static void IGD_BuildSchema() {
            IngredientData.Schema = new DataTableSchema<IngredientData>();
            IngredientData.Schema.SetColumnGetter<AssetReferenceSprite>(0, IngredientData.Schema_GetIcon, -1f);
            IngredientData.Schema.SetColumnGetter<string>(1, IngredientData.Schema_GetStores, -1f);
            IngredientData.Schema.SetColumnGetter<string>(2, IngredientData.Schema_GetAvailable, -1f);
            IngredientData.Schema.SetColumnGetter<LocalizedString>(3, IngredientData.Schema_GetProduced, -1f);
            IngredientData.Schema.m_rowStateGetter = IngredientData.Schema_GetRowState;   // SetRowStateGetter, inlined natively
        }

        // Alert row: nothing in town outputs the item, or the input storage holds less than the recipes need.
        [Restores(IGD, "Schema_GetRowState")]
        public static bool IGD_Schema_GetRowState(IngredientData a_contents, int a_row) {
            ItemActorType item = a_contents.Rows[a_row];
            InputOutputData inputOutput = IOData;
            int required = inputOutput.GetRawInputCount(item, a_contents.InventoryId);
            if (inputOutput.GetOutputCount(item) <= 0) return true;
            return StorageModule.Component.GetStoredQuantity(a_contents.StorageInId, item) < required;
        }

        [Restores(IGD, "Schema_GetIcon")]
        public static AssetReferenceSprite IGD_Schema_GetIcon(IngredientData a_contents, int a_row) => IconModule.GetIcon(a_contents.Rows[a_row]);

        [Restores(IGD, "Schema_GetStores")]
        public static string IGD_Schema_GetStores(IngredientData a_contents, int a_row) {
            ItemActorType item = a_contents.Rows[a_row];
            int stored = StorageModule.Component.GetStoredQuantity(a_contents.StorageInId, item);
            int required = IOData.GetRawInputCount(item, a_contents.InventoryId);
            return string.Format("{0} / {1}", stored, required);
        }

        // Natively the return value of GetQuantities is dropped and its out value (the worker quantity) is shown.
        [Restores(IGD, "Schema_GetAvailable")]
        public static string IGD_Schema_GetAvailable(IngredientData a_contents, int a_row) {
            ItemActorType item = a_contents.Rows[a_row];
            StorageData.GetQuantities(item, out int workerQuantity);
            return string.Format("{0}", workerQuantity);
        }

        [Restores(IGD, "Schema_GetProduced")]
        public static LocalizedString IGD_Schema_GetProduced(IngredientData a_contents, int a_row) {
            ItemActorType item = a_contents.Rows[a_row];
            if (IOData.GetOutputCount(item) > 0) return new LocalizedString("FitoutData/IngredientsTable/GetProduced/Yes");
            return new LocalizedString("FitoutData/IngredientsTable/GetProduced/No");
        }

        // ================================================================ ItemInputData
        // Every place that consumes an item: construction sites, maintenance, then inventories (recipes / shops).

        const string IID = "Core.TownInfo.DataTables.ItemInputData";

        [Restores(IID, ".cctor")]
        public static void IID_Cctor() {
            ItemInputData.__f_m_inputTypeHeadings() = new LocalizedString[] {
                new LocalizedString("DataTables/ItemInputData/EInputType/Default"),
                new LocalizedString("DataTables/ItemInputData/EInputType/Maintenance"),
                new LocalizedString("DataTables/ItemInputData/EInputType/Construction"),
            };
            ItemInputData.__f_m_headings() = new LocalizedString[] {
                new LocalizedString("DataTables/ItemInputData/Column1"),
                new LocalizedString("DataTables/Common/Name"),
                new LocalizedString("DataTables/Common/Location"),
                new LocalizedString("DataTables/Common/Count"),
            };
        }

        [Restores(IID, ".ctor")]
        public static void IID_Ctor(ItemInputData self, ItemActorType a_item) {
            self.InputTypes = new List<ItemInputData.EInputType>();
            self.Rows = new List<int>();
            self.Item = a_item;
        }

        [Restores(IID, "get_Headings")]
        public static LocalizedString[] IID_get_Headings(ItemInputData self) => ItemInputData.__f_m_headings();

        [Restores(IID, "get_RowCount")]
        public static int IID_get_RowCount(ItemInputData self) => self.Rows.Count;

        [Restores(IID, "get_OnAlertStateChanged")]
        public static Callback<int, bool> IID_get_OnAlertStateChanged(ItemInputData self) => null;

        [Restores(IID, "RegisterPrefabs")]
        public static void IID_RegisterPrefabs(ItemInputData self, UI_DataTable a_table) {
            a_table.RegisterPrefabType<UI_DataTableElement_LocalizedString>(0);
            a_table.RegisterPrefabType<UI_DataTableElement_LocalizedString>(1);
            a_table.RegisterPrefabType<UI_DataTableElement_ActorPosition>(2);
            a_table.RegisterPrefabType<UI_DataTableElement_String>(3);
        }

        [Restores(IID, "BuildSchema")]
        public static void IID_BuildSchema() {
            ItemInputData.Schema = new DataTableSchema<ItemInputData>();
            ItemInputData.Schema.SetColumnGetter<LocalizedString>(0, ItemInputData.Schema_GetType, -1f);
            ItemInputData.Schema.SetColumnGetter<LocalizedString>(1, ItemInputData.Schema_GetName, -1f);
            ItemInputData.Schema.SetColumnGetter<int>(2, ItemInputData.Schema_GetTarget, -1f);
            ItemInputData.Schema.SetColumnGetter<string>(3, ItemInputData.Schema_GetCount, -1f);
        }

        [Restores(IID, "Schema_GetTarget")]
        public static int IID_Schema_GetTarget(ItemInputData a_contents, int a_row) => a_contents.Rows[a_row];

        [Restores(IID, "Schema_GetType")]
        public static LocalizedString IID_Schema_GetType(ItemInputData a_contents, int a_row) =>
            ItemInputData.__f_m_inputTypeHeadings()[(int)a_contents.InputTypes[a_row]];

        [Restores(IID, "Schema_GetName")]
        public static LocalizedString IID_Schema_GetName(ItemInputData a_contents, int a_row) => ActorUtils.GetActorName(a_contents.Rows[a_row], true);

        [Restores(IID, "Schema_GetCount")]
        public static string IID_Schema_GetCount(ItemInputData a_contents, int a_row) {
            int actorId = a_contents.Rows[a_row];
            ItemInputData.EInputType type = a_contents.InputTypes[a_row];
            InputOutputData inputOutput = IOData;
            switch (type) {
                case ItemInputData.EInputType.Default: {
                    if (!inputOutput.Summaries.TryGetValue(actorId, out IOSummary summary)) return "0";
                    if (!summary.TryGetDesiredInput(a_contents.Item, out int _, out int rawValue, true)) return "0";
                    return rawValue.ToString();
                }
                case ItemInputData.EInputType.Maintenance: {
                    if (!inputOutput.MaintenanceSummary.TryGetValue(actorId, out Dictionary<ItemActorType, int> items)) return "0";
                    return CollectionExtensions.GetValueOrDefault(items, a_contents.Item).ToString();
                }
                case ItemInputData.EInputType.Construction: {
                    if (!inputOutput.ConstructionSummary.TryGetValue(actorId, out Dictionary<ItemActorType, int> items)) return "0";
                    return CollectionExtensions.GetValueOrDefault(items, a_contents.Item).ToString();
                }
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(IID, "Refresh")]
        public static void IID_Refresh(ItemInputData self) {
            self.InputTypes.Clear();
            self.Rows.Clear();
            using (ThreadSafeListPool<IOSummary>.Get(out List<IOSummary> summaries)) {
                InputOutputData inputOutput = IOData;
                using (ThreadSafeListPool<int>.Get(out List<int> locations)) {
                    inputOutput.GetLocations(self.Item, inputOutput.ConstructionSummary, ref locations);
                    foreach (int actorId in locations) {
                        self.Rows.Add(actorId);
                        self.InputTypes.Add(ItemInputData.EInputType.Construction);
                    }
                    locations.Clear();
                    inputOutput.GetLocations(self.Item, inputOutput.MaintenanceSummary, ref locations);
                    foreach (int actorId in locations) {
                        self.Rows.Add(actorId);
                        self.InputTypes.Add(ItemInputData.EInputType.Maintenance);
                    }
                    inputOutput.GetSummariesWithInput(self.Item, ref summaries, out int _);
                    foreach (IOSummary summary in summaries) {
                        if (!summary.IsInventory) continue;
                        self.Rows.Add(summary.Actor);
                        self.InputTypes.Add(ItemInputData.EInputType.Default);
                    }
                }
            }
        }

        // ================================================================ ItemOutputData
        // Actor types of an industry zone that output the item, with how many of each there are.

        const string IOD = "Core.TownInfo.DataTables.ItemOutputData";

        [Restores(IOD, ".cctor")]
        public static void IOD_Cctor() {
            ItemOutputData.__f_m_headings() = new LocalizedString[] {
                new LocalizedString("DataTables/Common/Name"),
                new LocalizedString("DataTables/Common/Count"),
            };
        }

        [Restores(IOD, ".ctor")]
        public static void IOD_Ctor(ItemOutputData self, IndustryResourceData.Data a_industryAnchor, ItemActorType a_item) {
            self.Rows = new List<ActorType>();
            self.IndustryAnchor = a_industryAnchor;
            self.Item = a_item;
            using (ThreadSafeListPool<IOSummary>.Get(out List<IOSummary> _)) {   // taken but unused natively
                InputOutputData inputOutput = IOData;
                foreach (int actorId in self.IndustryAnchor.AllZoneActors) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                    if (self.Rows.Contains(Actor.__f_m_actorType(actor))) continue;
                    if (!inputOutput.DoesActorOutput(actorId, self.Item)) continue;
                    self.Rows.Add(Actor.__f_m_actorType(actor));
                }
            }
        }

        [Restores(IOD, "get_Headings")]
        public static LocalizedString[] IOD_get_Headings(ItemOutputData self) => ItemOutputData.__f_m_headings();

        [Restores(IOD, "get_RowCount")]
        public static int IOD_get_RowCount(ItemOutputData self) => self.Rows.Count;

        [Restores(IOD, "get_OnAlertStateChanged")]
        public static Callback<int, bool> IOD_get_OnAlertStateChanged(ItemOutputData self) => null;

        [Restores(IOD, "RegisterPrefabs")]
        public static void IOD_RegisterPrefabs(ItemOutputData self, UI_DataTable a_table) {
            a_table.RegisterPrefabType<UI_DataTableElement_LocalizedString>(0);
            a_table.RegisterPrefabType<UI_DataTableElement_String>(1);
        }

        [Restores(IOD, "BuildSchema")]
        public static void IOD_BuildSchema() {
            ItemOutputData.Schema = new DataTableSchema<ItemOutputData>();
            ItemOutputData.Schema.SetColumnGetter<LocalizedString>(0, ItemOutputData.Schema_GetName, -1f);
            ItemOutputData.Schema.SetColumnGetter<string>(1, ItemOutputData.Schema_GetCount, -1f);
        }

        // Zone anchors show their zone type's name.
        [Restores(IOD, "Schema_GetName")]
        public static LocalizedString IOD_Schema_GetName(ItemOutputData a_contents, int a_row) {
            ActorType type = a_contents.Rows[a_row];
            ZoneAnchorModule anchor = type.GetModule<ZoneAnchorModule>();   // HasModule<ZoneAnchorModule>(out), inlined natively
            if (anchor != null && anchor.ZoneType != null) return anchor.ZoneType.m_displayName;
            return type.m_displayName;
        }

        [Restores(IOD, "Schema_GetCount")]
        public static string IOD_Schema_GetCount(ItemOutputData a_contents, int a_row) {
            ActorType type = a_contents.Rows[a_row];
            InputOutputData inputOutput = IOData;
            int count = 0;
            foreach (int actorId in a_contents.IndustryAnchor.AllZoneActors) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                if (Actor.__f_m_actorType(actor) != type) continue;
                if (!inputOutput.DoesActorOutput(actorId, a_contents.Item)) continue;
                count++;
            }
            return count.ToString();
        }

        // ================================================================ ItemStorageData
        // Where an item is: storages that hold it, grow plots growing it, and a final "ground" row (-1) for loose items.

        const string ISD = "Core.TownInfo.DataTables.ItemStorageData";

        [Restores(ISD, ".cctor")]
        public static void ISD_Cctor() {
            ItemStorageData.__f_m_headings() = new LocalizedString[] {
                new LocalizedString("DataTables/Common/Name"),
                new LocalizedString("DataTables/Common/Location"),
                new LocalizedString("DataTables/Common/Count"),
            };
        }

        [Restores(ISD, ".ctor")]
        public static void ISD_Ctor(ItemStorageData self, ItemActorType a_item) {
            ItemStorageData.__f_Rows(self) = new List<int>();
            self.Item = a_item;
        }

        [Restores(ISD, "get_Headings")]
        public static LocalizedString[] ISD_get_Headings(ItemStorageData self) => ItemStorageData.__f_m_headings();

        [Restores(ISD, "get_RowCount")]
        public static int ISD_get_RowCount(ItemStorageData self) => ItemStorageData.__f_Rows(self).Count;

        [Restores(ISD, "get_OnAlertStateChanged")]
        public static Callback<int, bool> ISD_get_OnAlertStateChanged(ItemStorageData self) => null;

        [Restores(ISD, "RegisterPrefabs")]
        public static void ISD_RegisterPrefabs(ItemStorageData self, UI_DataTable a_table) {
            a_table.RegisterPrefabType<UI_DataTableElement_LocalizedString>(0);
            a_table.RegisterPrefabType<UI_DataTableElement_ActorPosition>(1);
            a_table.RegisterPrefabType<UI_DataTableElement_String>(2);
        }

        [Restores(ISD, "BuildSchema")]
        public static void ISD_BuildSchema() {
            ItemStorageData.Schema = new DataTableSchema<ItemStorageData>();
            ItemStorageData.Schema.SetColumnGetter<LocalizedString>(0, ItemStorageData.Schema_GetName, -1f);
            ItemStorageData.Schema.SetColumnGetter<int>(1, ItemStorageData.Schema_GetTarget, -1f);
            ItemStorageData.Schema.SetColumnGetter<string>(2, ItemStorageData.Schema_GetCount, -1f);
        }

        [Restores(ISD, "Refresh")]
        public static void ISD_Refresh(ItemStorageData self) {
            List<int> rows = ItemStorageData.__f_Rows(self);
            rows.Clear();
            if (StorageData.ItemToStorageCache.TryGetValue(self.Item, out HashSet<int> storages))
                foreach (int storageId in storages) ItemStorageData.__f_Rows(self).Add(storageId);
            using (ThreadSafeListPool<int>.Get(out List<int> growers)) {
                GrowModule.Component.Components.GetActors(growers);
                foreach (int actorId in growers) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                    if (!actor.TryGetChild<ItemActorType>(out Actor child)) continue;
                    if (Actor.__f_m_actorType(child) == self.Item) ItemStorageData.__f_Rows(self).Add(actorId);
                }
                ItemStorageData.__f_Rows(self).Add(-1);
            }
        }

        [Restores(ISD, "Schema_GetName")]
        public static LocalizedString ISD_Schema_GetName(ItemStorageData a_contents, int a_row) {
            int actorId = ItemStorageData.__f_Rows(a_contents)[a_row];
            if (actorId == -1) return new LocalizedString("UI/Storage/Ground");
            if (actorId >= 1 && actorId <= 4) return new LocalizedString("Options/OptionsCollection/Rebind_Player");
            return ActorUtils.GetActorName(Actor.GetRootActor(actorId), true);
        }

        [Restores(ISD, "Schema_GetTarget")]
        public static int ISD_Schema_GetTarget(ItemStorageData a_contents, int a_row) => ItemStorageData.__f_Rows(a_contents)[a_row];

        // Storage: stored quantity; grow plot: item children of the plot; otherwise (the ground row): loose items in town.
        [Restores(ISD, "Schema_GetCount")]
        public static string ISD_Schema_GetCount(ItemStorageData a_contents, int a_row) {
            int actorId = ItemStorageData.__f_Rows(a_contents)[a_row];
            if (StorageModule.Component.Components.TryGet(actorId, out StorageModule.Component storage))
                return LocalizationUtils.FormatNumber(storage.StoredItems.GetQuantity(a_contents.Item));
            if (GrowModule.Components.TryGet(actorId, out GrowModule.Component _)
                && SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor))
                return LocalizationUtils.FormatNumber(actor.TallyChildren(a_contents.Item, false));
            return LocalizationUtils.FormatNumber(ItemStorageData.GetLeftoverItems(a_contents.Item));
        }

        // Actors of the type that have no parent (lying loose in the world).
        [Restores(ISD, "GetLeftoverItems")]
        public static int ISD_GetLeftoverItems(ItemActorType a_type) {
            int count = 0;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                SingletonManager<ActorManager>.Instance.GetActorsOfType(a_type, ref actors, false);
                foreach (int actorId in actors) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                    if (Actor.__f_m_parentId(actor) > 0) continue;
                    count++;
                }
            }
            return count;
        }
    }
}
