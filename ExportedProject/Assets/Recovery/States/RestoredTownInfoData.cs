using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Actors.Permissions;
using Core.Actors.Types;
using Core.Alerts;
using Core.Data;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Tools.Extensions;
using Core.TownInfo;
using Core.TownInfo.DataTables;
using Core.UI.DataTable;
using Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets;
using Core.Utils;
using UnityEngine.AddressableAssets;
using Core.GameData;
using Core.InputOutput;
using Core.Actors.Categories;
using Core.Recipes;
using Core.Actors.Modules.Interaction;
using Core.Assets;
using Core.Couriers;

namespace GGT.Recovery.States {
    // The per-section data types behind the phone's Town Info app (outer object, SectionData and ActorData live in
    // RestoredActorInfoData.cs). Each `Build` scans the live actors and produces one entry per house / stall / townie / ...;
    // `AddExtendedInfo` adds the widgets shown when an entry is expanded.
    // Where native code inlined a widget's `Set(...)` or a table-data constructor, the same field writes are done here.
    // Translated from isil-annotated/TownInfoRuntimeData_NestedType_*.txt.
    public static class RestoredTownInfoData {
        const string HD = "Core.TownInfo.TownInfoRuntimeData/HouseData";
        const string STD = "Core.TownInfo.TownInfoRuntimeData/StallData";
        const string TD = "Core.TownInfo.TownInfoRuntimeData/TownieData";
        const string ID = "Core.TownInfo.TownInfoRuntimeData/IndustryData";
        const string OD = "Core.TownInfo.TownInfoRuntimeData/IndustryData/OutputData";

        // ================================================================ HouseData

        [Restores(HD, ".ctor")]
        public static void HD_Ctor(TownInfoRuntimeData.HouseData self, int a_actorId) => self.Id = a_actorId;

        [Restores(HD, "Build")]
        public static void HD_Build(ref List<TownInfoRuntimeData.HouseData> a_data) {
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                OwnerModule.Component.Components.GetActors(actors);
                GlobalVars_Permissions permissions = GlobalVariableManager.Get<GlobalVars_Permissions>();
                foreach (int actorId in actors) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                    if (!Actor.__f_m_actorType(actor).m_tags.Contains(EActorTag.TownieHousing)) continue;
                    OwnerModule.Component owner = OwnerModule.Component.Components.Get(actorId);
                    if (!owner.Source.HasPermission(permissions.HomeCategory)) continue;
                    a_data.Add(new TownInfoRuntimeData.HouseData(actorId));
                }
            }
        }

        [Restores(HD, "AddExtendedInfo")]
        public static void HD_AddExtendedInfo(TownInfoRuntimeData.HouseData self, IWidgetHolder a_holder, TownInfoWidgetRegistry a_registry) {
            a_registry.AddWidget<TIW_Owner>(a_holder).m_actorId = self.Id;
        }

        // ================================================================ StallData

        [Restores(STD, ".ctor")]
        public static void STD_Ctor(TownInfoRuntimeData.StallData self) { }   // base constructor only

        [Restores(STD, "Build")]
        public static void STD_Build(ref List<TownInfoRuntimeData.StallData> a_data) {
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                InventoryModuleBase<ItemActorType>.Components.GetActors(actors);
                foreach (int actorId in actors) {
                    if (!OwnerModule.Component.Components.TryGetInParents(actorId, out OwnerModule.Component _, out int ownerId)) continue;
                    a_data.Add(new TownInfoRuntimeData.StallData { ItemId = actorId, Id = ownerId });
                }
            }
        }

        [Restores(STD, "AddExtendedInfo")]
        public static void STD_AddExtendedInfo(TownInfoRuntimeData.StallData self, IWidgetHolder a_holder, TownInfoWidgetRegistry a_registry) { }

        // ================================================================ TownieData

        [Restores(TD, ".ctor")]
        public static void TD_Ctor(TownInfoRuntimeData.TownieData self) { }   // base constructor only

        [Restores(TD, "Build")]
        public static void TD_Build(ref List<TownInfoRuntimeData.TownieData> a_data) {
            ActorType townieType = GlobalVars.Get<GlobalVars_Actors>().TownieActorType;
            if (!SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(townieType, out HashSet<int> townies)) return;
            GlobalVars_Permissions permissions = GlobalVars.Get<GlobalVars_Permissions>();
            foreach (int actorId in townies) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor _)) continue;
                if (SpawnedActorComponent.Components.Has(actorId)) continue;
                PermissionsModule.Component component = PermissionsModule.Component.Components.Get(actorId);
                if (!component.Source.AllowedPermissionCategories.Contains(permissions.HomeCategory)) continue;
                a_data.Add(new TownInfoRuntimeData.TownieData { Id = actorId });
            }
        }

        [Restores(TD, "AddExtendedInfo")]
        public static void TD_AddExtendedInfo(TownInfoRuntimeData.TownieData self, IWidgetHolder a_holder, TownInfoWidgetRegistry a_registry) {
            GlobalVars_Permissions permissions = GlobalVars.Get<GlobalVars_Permissions>();
            a_registry.AddWidget<TIW_AlertHistory>(a_holder).m_id = self.Id;
            TIW_Permissions home = a_registry.AddWidget<TIW_Permissions>(a_holder);
            home.m_actorId = self.Id;
            home.m_category = permissions.HomeCategory;
            TIW_Permissions work = a_registry.AddWidget<TIW_Permissions>(a_holder);
            work.m_actorId = self.Id;
            work.m_category = permissions.WorkCategory;
        }

        // ================================================================ IndustryData

        // Manager (owner) of an industry anchor, or -1 when the industry resource data is not registered.
        static int IndustryOwner(int a_anchorId) {
            if (SingletonManager<RuntimeDataManager>.Instance.TryGetData(out IndustryResourceData data)) return data.GetOrCreateData(a_anchorId).ManagerId;
            return -1;
        }

        [Restores(ID, "GetRelevantActors")]
        public static void ID_GetRelevantActors(TownInfoRuntimeData.IndustryData self, ref HashSet<int> a_actorIds) {
            a_actorIds.Add(self.Id);   // base.GetRelevantActors, inlined natively
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData(out IndustryResourceData data)) return;
            IndustryResourceData.Data industry = data.GetOrCreateData(self.Id);
            a_actorIds.AddAllKeys(industry.Makers);
            a_actorIds.AddAll(industry.AutoForagers);
        }

        [Restores(ID, ".ctor")]
        public static void ID_Ctor(TownInfoRuntimeData.IndustryData self, int a_actorId) {
            self.Id = a_actorId;
            self.OwnerId = IndustryOwner(self.Id);   // TryGetOwner(), inlined natively
            self.ItemOutput = new TownInfoRuntimeData.IndustryData.OutputData(self.Id);
            // new IndustryMachineData(Id), inlined natively (the three assignments are that constructor's body)
            IndustryMachineData machines = new IndustryMachineData(self.Id);
            IndustryMachineData.__f_m_alertStateCache(machines) = new Dictionary<int, bool>();
            machines.Rows = new List<int>();
            machines.AnchorId = self.Id;
            self.MachineData = machines;
        }

        [Restores(ID, "TryGetOwner")]
        public static int ID_TryGetOwner(TownInfoRuntimeData.IndustryData self) => IndustryOwner(self.Id);

        [Restores(ID, "Build")]
        public static void ID_Build(ref List<TownInfoRuntimeData.IndustryData> a_data) {
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                ZoneAnchorModule.Component.Components.GetActors(actors);
                foreach (int actorId in actors) a_data.Add(new TownInfoRuntimeData.IndustryData(actorId));
            }
        }

        [Restores(ID, "OnAlertStateChangeInternal")]
        public static void ID_OnAlertStateChangeInternal(TownInfoRuntimeData.IndustryData self) {
            if (self.MachineData == null) return;
            for (int row = 0; row < self.MachineData.Rows.Count; row++) {
                int actorId = self.MachineData.Rows[row];
                IndustryMachineData machines = self.MachineData;
                bool state = AlertManager.HasActiveAlert(actorId);
                // machines.TriggerStateChange(row, state), inlined natively
                Dictionary<int, bool> cache = IndustryMachineData.__f_m_alertStateCache(machines);
                if (!cache.TryGetValue(row, out bool cached) || cached != state) machines.OnAlertStateChanged?.Invoke(row, state);
                IndustryMachineData.__f_m_alertStateCache(machines)[row] = state;
            }
        }

        [Restores(ID, "AddExtendedInfo")]
        public static void ID_AddExtendedInfo(TownInfoRuntimeData.IndustryData self, IWidgetHolder a_holder, TownInfoWidgetRegistry a_registry) {
            if (self.OwnerId > 0) a_registry.AddWidget<TIW_Owner>(a_holder).m_actorId = self.OwnerId;
            // TIW_IndustryOutput.Set(this), inlined natively
            TIW_IndustryOutput output = a_registry.AddWidget<TIW_IndustryOutput>(a_holder);
            output.Unsubscribe();
            output.m_activeData = self;
            output.m_activeData.ItemOutput.Data.OnDataUpdated.AddListener(new Action(output.EVENT_OnDataUpdated));
            output.m_subscribed = true;
            if (IndustryMachineData.Schema == null) IndustryMachineData.BuildSchema();
            self.MachineData.Refresh();
            a_registry.AddWidget<TIW_DataTable>(a_holder).Set(self.MachineData, IndustryMachineData.Schema);
        }

        // ================================================================ IndustryData.OutputData

        [Restores(OD, ".ctor")]
        public static void OD_Ctor(TownInfoRuntimeData.IndustryData.OutputData self, int a_id) {
            self.Rows = new List<ItemActorType>();
            TownInfoRuntimeData.IndustryData.OutputData.__f_m_headings(self) = new LocalizedString[] {
                new LocalizedString("IndustryData/Outputs/Item"),
                new LocalizedString("IndustryData/Outputs/Storage"),
                new LocalizedString("IndustryData/Outputs/Capacity"),
                new LocalizedString("IndustryData/Outputs/Inputs"),
            };
            self.AnchorId = a_id;
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData(out IndustryResourceData data)) return;
            self.Data = data.GetOrCreateData(self.AnchorId);
            self.Rows.AddRange(self.Data.AllResources);
        }

        [Restores(OD, "get_RowCount")]
        public static int OD_get_RowCount(TownInfoRuntimeData.IndustryData.OutputData self) => self.Rows.Count;

        [Restores(OD, "get_OnAlertStateChanged")]
        public static Callback<int, bool> OD_get_OnAlertStateChanged(TownInfoRuntimeData.IndustryData.OutputData self) => null;

        [Restores(OD, "RegisterPrefabs")]
        public static void OD_RegisterPrefabs(TownInfoRuntimeData.IndustryData.OutputData self, UI_DataTable a_table) { }

        // ================================================================ ItemData

        const string ITD = "Core.TownInfo.TownInfoRuntimeData/ItemData";

        [Restores(ITD, ".ctor")]
        public static void ITD_Ctor(TownInfoRuntimeData.ItemData self) {
            self.Demand = new BindableValue<int>();
            self.Stock = new BindableValue<int>();
            self.Sources = new BindableValue<int>();
        }

        [Restores(ITD, "get_Icon")]
        public static AssetReferenceSprite ITD_get_Icon(TownInfoRuntimeData.ItemData self) => IconModule.GetIcon(self.Item);

        [Restores(ITD, "get_DisplayName")]
        public static LocalizedString ITD_get_DisplayName(TownInfoRuntimeData.ItemData self) => self.Item.m_displayName;

        [Restores(ITD, "DataEquals")]
        public static bool ITD_DataEquals(TownInfoRuntimeData.ItemData self, TownInfoRuntimeData.SectionData a_data) =>
            a_data is TownInfoRuntimeData.ItemData other && other.Item == self.Item;

        [Restores(ITD, "Build")]
        public static void ITD_Build(ref List<TownInfoRuntimeData.ItemData> a_data) {
            InputOutputData inputOutput = InputOutputSO.Instance.__f_m_inputOutputData(SingletonManager<GameDataManager>.Instance.m_inputOutput);
            using (ThreadSafeHashSetPool<ItemActorType>.Get(out HashSet<ItemActorType> items)) {
                inputOutput.GetKnownItems(ref items);
                foreach (ItemActorType item in items) {
                    if (item is ClothingItemActorType) continue;
                    if (item is GarbageItemActorType) continue;
                    if (!item.ItemCategory.TryResolve(out ActorCategoryCollection_Items.Data category)) continue;
                    if (!category.DisplayInTownInfo) continue;
                    TownInfoRuntimeData.ItemData data = new TownInfoRuntimeData.ItemData();
                    data.Item = item;
                    data.CalculateDesire();
                    a_data.Add(data);
                }
            }
        }

        [Restores(ITD, "GetRelevantActors")]
        public static void ITD_GetRelevantActors(TownInfoRuntimeData.ItemData self, ref HashSet<int> a_actorIds) { }

        [Restores(ITD, "AddExtendedInfo")]
        public static void ITD_AddExtendedInfo(TownInfoRuntimeData.ItemData self, IWidgetHolder a_holder, TownInfoWidgetRegistry a_registry) {
            if (ItemInputData.Schema == null) ItemInputData.BuildSchema();
            if (ItemStorageData.Schema == null) ItemStorageData.BuildSchema();
            if (self.ItemInputData == null) {
                // new ItemInputData(Item), inlined natively (the three assignments are that constructor's body)
                ItemActorType item = self.Item;
                ItemInputData input = new ItemInputData(item);
                input.InputTypes = new List<ItemInputData.EInputType>();
                input.Rows = new List<int>();
                input.Item = item;
                self.ItemInputData = input;
            }
            if (self.ItemStorageData == null) {
                // new ItemStorageData(Item), inlined natively
                ItemActorType item = self.Item;
                ItemStorageData storage = new ItemStorageData(item);
                ItemStorageData.__f_Rows(storage) = new List<int>();
                storage.Item = item;
                self.ItemStorageData = storage;
            }

            self.ItemStorageData.Refresh();
            TIW_Group storageGroup = a_registry.AddWidget<TIW_Group>(a_holder);
            a_registry.AddWidget<TIW_Label>(storageGroup).Set(new LocalizedString("Data/Categories/Inventory/InventoryCategorySO_Storage/Title"));
            a_registry.AddWidget<TIW_DataTable>(storageGroup).Set(self.ItemStorageData, ItemStorageData.Schema);

            self.ItemInputData.Refresh();
            TIW_Group inputGroup = a_registry.AddWidget<TIW_Group>(a_holder);
            a_registry.AddWidget<TIW_Label>(inputGroup).Set(new LocalizedString("TownInfoRuntimeData/Items/InputHeading"));
            if (self.ItemInputData.Rows.Count > 0) a_registry.AddWidget<TIW_DataTable>(inputGroup).Set(self.ItemInputData, ItemInputData.Schema);
            else a_registry.AddWidget<TIW_Label>(inputGroup).SetWarning(new LocalizedString("TownInfoRuntimeData/Items/NoInputs"));

            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData(out IndustryResourceData industries)) return;
            using (ThreadSafeListPool<int>.Get(out List<int> anchors)) {
                ZoneAnchorModule.Component.Components.GetActors(anchors);
                if (self.ItemOutputDataList == null) self.ItemOutputDataList = new List<ItemOutputData>();
                self.ItemOutputDataList.Clear();
                bool hasOutput = false;
                a_registry.AddWidget<TIW_Heading>(a_holder).m_localizedString = new LocalizedString("TownInfoRuntimeData/Items/OutputHeading");   // TIW_Heading.Set, inlined natively
                foreach (int anchorId in anchors) {
                    IndustryResourceData.Data industry = industries.GetOrCreateData(anchorId);
                    if (!industry.AllResources.Contains(self.Item)) continue;
                    if (industry.IsExcludedResource(self.Item)) continue;
                    TIW_Group group = a_registry.AddWidget<TIW_Group>(a_holder);
                    group.m_data = self;   // TIW_Group.Set, inlined natively
                    a_registry.AddWidget<TIW_LocationHeading>(group).m_actorId = anchorId;   // TIW_LocationHeading.Set, inlined natively
                    if (ItemOutputData.Schema == null) ItemOutputData.BuildSchema();
                    ItemOutputData output = new ItemOutputData(industry, self.Item);
                    self.ItemOutputDataList.Add(output);
                    a_registry.AddWidget<TIW_DataTable>(group).Set(output, ItemOutputData.Schema);
                    group.Refresh();
                    hasOutput = true;
                }
                if (!hasOutput) a_registry.AddWidget<TIW_Label>(a_holder).SetWarning(new LocalizedString("TownInfoRuntimeData/Items/NoOutputs"));
            }
        }

        [Restores(ITD, "OnStartWatching")]
        public static void ITD_OnStartWatching(TownInfoRuntimeData.ItemData self) {
            StorageInfoData.OnItemUpdated.AddListener(new Action<ItemActorType>(self.EVENT_OnItemUpdated));
            InputOutputData.OnDesiresUpdated.AddListener(new Action<InputOutputData>(self.EVENT_OnDesiresUpdated));
        }

        [Restores(ITD, "OnStopWatching")]
        public static void ITD_OnStopWatching(TownInfoRuntimeData.ItemData self) {
            StorageInfoData.OnItemUpdated.RemoveListener(new Action<ItemActorType>(self.EVENT_OnItemUpdated));
            InputOutputData.OnDesiresUpdated.RemoveListener(new Action<InputOutputData>(self.EVENT_OnDesiresUpdated));
        }

        [Restores(ITD, "EVENT_OnDesiresUpdated")]
        public static void ITD_EVENT_OnDesiresUpdated(TownInfoRuntimeData.ItemData self, InputOutputData a_obj) => self.CalculateDesire();

        [Restores(ITD, "EVENT_OnItemUpdated")]
        public static void ITD_EVENT_OnItemUpdated(TownInfoRuntimeData.ItemData self, ItemActorType a_obj) {
            if (self.Item == a_obj) self.CalculateDesire();
        }

        [Restores(ITD, "CalculateActiveAlerts")]
        public static bool ITD_CalculateActiveAlerts(TownInfoRuntimeData.ItemData self) {
            if (self.Demand.Value > 0 && self.Sources.Value <= 0) return true;
            if (self.Stock.Value > 0) return false;
            return self.Demand.Value > 0;
        }

        [Restores(ITD, "CalculateDesire")]
        public static void ITD_CalculateDesire(TownInfoRuntimeData.ItemData self) {
            StorageInfoData storage = InputOutputSO.Instance.__f_m_storageData(SingletonManager<GameDataManager>.Instance.m_inputOutput);
            InputOutputData inputOutput = InputOutputSO.Instance.__f_m_inputOutputData(SingletonManager<GameDataManager>.Instance.m_inputOutput);
            bool demandChanged = self.Demand.TrySet(inputOutput.RawNeed.GetValueOrDefault(self.Item, 0));
            bool stockChanged = self.Stock.TrySet(storage.GetQuantities(self.Item, out int _));
            bool sourcesChanged = self.Sources.TrySet(inputOutput.GetIndustryOutputCount(self.Item));
            self.CalculateActiveAlerts();   // result unused natively
            if (demandChanged | stockChanged | sourcesChanged) self.OnDataUpdated?.Invoke();
        }

        // ================================================================ FitoutData

        const string FD = "Core.TownInfo.TownInfoRuntimeData/FitoutData";

        [Restores(FD, ".ctor")]
        public static void FD_Ctor(TownInfoRuntimeData.FitoutData self) { }   // base constructor only

        [Restores(FD, "Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_SlotStatusWidget.ISlotOwner.get_OwnerRootId")]
        public static int FD_get_OwnerRootId(TownInfoRuntimeData.FitoutData self) => Actor.GetRootActor(self.Id);

        [Restores(FD, "get_DisplayName")]
        public static LocalizedString FD_get_DisplayName(TownInfoRuntimeData.FitoutData self) => ActorUtils.GetActorName(self.RecipeId, false);

        [Restores(FD, "get_Icon")]
        public static AssetReferenceSprite FD_get_Icon(TownInfoRuntimeData.FitoutData self) => IconModule.GetIconOrElse(self.RecipeId, null);

        [Restores(FD, "OnStartWatching")]
        public static void FD_OnStartWatching(TownInfoRuntimeData.FitoutData self) => self.HasActiveAlert = self.CalculateAlertState();

        // True when the fitout's input storage is missing, holds less of an ingredient than its recipes need, or nothing in
        // town outputs that ingredient.
        [Restores(FD, "CalculateAlertState")]
        public static bool FD_CalculateAlertState(TownInfoRuntimeData.FitoutData self) {
            InputOutputData inputOutput = InputOutputSO.Instance.__f_m_inputOutputData(SingletonManager<GameDataManager>.Instance.m_inputOutput);
            InventoryModuleBase<Recipe>.Component component = InventoryModuleBase<Recipe>.Components.Get(self.RecipeId);
            using (ThreadSafeListPool<ActorType>.Get(out List<ActorType> inputs)) {
                component.Source.GetInputs(component, ref inputs, false);
                using (ThreadSafeDictionaryPool<ActorType, int>.Get(out Dictionary<ActorType, int> required)) {
                    required.AddTally(inputs);
                    Actor inputStorage = component.GetInputStorage();
                    if (!StorageModule.Component.Components.TryGet(Actor.__f_m_id(inputStorage), out StorageModule.Component storage)) return true;
                    foreach (ActorType type in inputs) {
                        if (!(type is ItemActorType item)) continue;
                        if (!required.TryGetValue(type, out int quantity)) continue;
                        if (storage.StoredItems.GetQuantity(item) < quantity) return true;
                        if (inputOutput.GetOutputCount(item) > 0) continue;
                        return true;
                    }
                    return false;
                }
            }
        }

        [Restores(FD, "Build")]
        public static void FD_Build(ref List<TownInfoRuntimeData.FitoutData> a_data) {
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                InventoryModuleBase<Recipe>.Components.GetActors(actors);
                foreach (int actorId in actors) {
                    if (!OwnerModule.Component.Components.TryGetInParents(actorId, out OwnerModule.Component _, out int ownerId)) continue;
                    a_data.Add(new TownInfoRuntimeData.FitoutData { RecipeId = actorId, Id = ownerId });
                }
            }
        }

        [Restores(FD, "AddExtendedInfo")]
        public static void FD_AddExtendedInfo(TownInfoRuntimeData.FitoutData self, IWidgetHolder a_holder, TownInfoWidgetRegistry a_registry) {
            a_registry.AddWidget<TIW_AlertHistory>(a_holder).m_id = self.Id;
            a_registry.AddWidget<TIW_Owner>(a_holder).m_actorId = self.Id;
            a_registry.AddWidget<TIW_Recipes>(a_holder).m_actorId = self.Id;
            if (IngredientData.Schema == null) IngredientData.BuildSchema();
            if (self.Ingredients == null) self.Ingredients = new IngredientData(self.Id);
            a_registry.AddWidget<TIW_DataTable>(a_holder).Set(self.Ingredients, IngredientData.Schema);
        }

        // ================================================================ ServicesData

        const string SVD = "Core.TownInfo.TownInfoRuntimeData/ServicesData";
        const string MD = "Core.TownInfo.TownInfoRuntimeData/ServicesData/MaintenanceData";
        const string CD = "Core.TownInfo.TownInfoRuntimeData/ServicesData/CourierData";

        [Restores(SVD, ".cctor")]
        public static void SVD_Cctor() {
            TownInfoRuntimeData.ServicesData.__f_MAINT_TYPES() = new string[] { "ActorType_Building_Council", "ActorType_Building_GarbageArea" };
            TownInfoRuntimeData.ServicesData.__f_COURIER_TYPES() = new string[] { "ActorType_Building_Courier" };
        }

        [Restores(SVD, ".ctor")]
        public static void SVD_Ctor(TownInfoRuntimeData.ServicesData self) => TownInfoRuntimeData.ServicesData.__f_m_actors(self) = new List<int>();

        [Restores(SVD, "get_Icon")]
        public static AssetReferenceSprite SVD_get_Icon(TownInfoRuntimeData.ServicesData self) =>
            IconModule.GetIconOrElse(TownInfoRuntimeData.ServicesData.__f_m_actors(self)[0], null);

        [Restores(SVD, "GetRelevantActors")]
        public static void SVD_GetRelevantActors(TownInfoRuntimeData.ServicesData self, ref HashSet<int> a_actorIds) =>
            a_actorIds.AddAll(TownInfoRuntimeData.ServicesData.__f_m_actors(self));

        [Restores(SVD, "DataEquals")]
        public static bool SVD_DataEquals(TownInfoRuntimeData.ServicesData self, TownInfoRuntimeData.SectionData a_data) =>
            a_data is TownInfoRuntimeData.ServicesData other
            && TownInfoRuntimeData.ServicesData.__f_m_actors(other).SequenceEqual(TownInfoRuntimeData.ServicesData.__f_m_actors(self));

        [Restores(SVD, "Build")]
        public static void SVD_Build(ref List<TownInfoRuntimeData.ServicesData> a_data) {
            if (TownInfoRuntimeData.ServicesData.__f_s_actorTypes() == null) {
                TownInfoRuntimeData.ServicesData.__f_s_actorTypes() = new Dictionary<Type, List<ActorType>>();
                TownInfoRuntimeData.ServicesData.Cache(typeof(TownInfoRuntimeData.ServicesData.MaintenanceData), TownInfoRuntimeData.ServicesData.__f_MAINT_TYPES());
                TownInfoRuntimeData.ServicesData.Cache(typeof(TownInfoRuntimeData.ServicesData.CourierData), TownInfoRuntimeData.ServicesData.__f_COURIER_TYPES());
            }
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                foreach (Type type in TownInfoRuntimeData.ServicesData.__f_s_actorTypes().Keys) {
                    actors.Clear();
                    if (!TownInfoRuntimeData.ServicesData.HasService(type, ref actors)) continue;
                    if (!(Activator.CreateInstance(type) is TownInfoRuntimeData.ServicesData data)) continue;
                    TownInfoRuntimeData.ServicesData.__f_m_actors(data).AddRange(actors);
                    a_data.Add(data);
                }
            }
        }

        [Restores(SVD, "HasService")]
        public static bool SVD_HasService(Type a_type, ref List<int> a_actors) {
            if (!TownInfoRuntimeData.ServicesData.__f_s_actorTypes().TryGetValue(a_type, out List<ActorType> types)) return false;
            foreach (ActorType type in types) {
                if (!SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(type, out HashSet<int> actors)) continue;
                if (actors.Count <= 0) continue;
                a_actors.AddRange(actors);
            }
            return a_actors.Count > 0;
        }

        [Restores(SVD, "Cache")]
        public static void SVD_Cache(Type a_type, string[] a_types) {
            for (int i = 0; i < a_types.Length; i++) {
                string name = a_types[i];
                ActorType type = AssetManager.GetAssetWithName<ActorType>(name);
                if (type == null) throw new Exception("Unable to find ActorType with name " + name);
                TownInfoRuntimeData.ServicesData.__f_s_actorTypes().TryAdd(a_type, new List<ActorType>());
                TownInfoRuntimeData.ServicesData.__f_s_actorTypes()[a_type].Add(type);
            }
        }

        // ================================================================ ServicesData.MaintenanceData

        [Restores(MD, ".ctor")]
        public static void MD_Ctor(TownInfoRuntimeData.ServicesData.MaintenanceData self) { }   // base constructor only

        [Restores(MD, "get_DisplayName")]
        public static LocalizedString MD_get_DisplayName(TownInfoRuntimeData.ServicesData.MaintenanceData self) => new LocalizedString("Data/Guide/Maintenance/Title");

        [Restores(MD, "AddExtendedInfo")]
        public static void MD_AddExtendedInfo(TownInfoRuntimeData.ServicesData.MaintenanceData self, IWidgetHolder a_holder, TownInfoWidgetRegistry a_registry) {
            foreach (int actorId in TownInfoRuntimeData.ServicesData.__f_m_actors(self)) {
                TIW_Group group = a_registry.AddWidget<TIW_Group>(a_holder);
                a_registry.AddWidget<TIW_LocationHeading>(group).m_actorId = actorId;
                a_registry.AddWidget<TIW_Owner>(group).m_actorId = actorId;
            }
        }

        // ================================================================ ServicesData.CourierData

        [Restores(CD, ".ctor")]
        public static void CD_Ctor(TownInfoRuntimeData.ServicesData.CourierData self) { }   // base constructor only

        [Restores(CD, "get_DisplayName")]
        public static LocalizedString CD_get_DisplayName(TownInfoRuntimeData.ServicesData.CourierData self) => new LocalizedString("Data/Guide/Courier/Title");

        [Restores(CD, "AddExtendedInfo")]
        public static void CD_AddExtendedInfo(TownInfoRuntimeData.ServicesData.CourierData self, IWidgetHolder a_holder, TownInfoWidgetRegistry a_registry) {
            foreach (int actorId in TownInfoRuntimeData.ServicesData.__f_m_actors(self)) {
                TIW_Group group = a_registry.AddWidget<TIW_Group>(a_holder);
                a_registry.AddWidget<TIW_LocationHeading>(group).m_actorId = actorId;
                a_registry.AddWidget<TIW_Owner>(group).m_actorId = actorId;
            }
            if (!Singleton<CourierOrderDistribution>.Instance.HasOutstandingOrders()) {
                a_registry.AddWidget<TIW_Label>(a_holder).Set(new LocalizedString("UI/TownInfo/NoOrders"));
                return;
            }
            if (TownInfoRuntimeData.ServicesData.CourierData.__f_m_courierData(self) == null) {
                // new CourierTableData(), inlined natively (the two statements are that constructor's body)
                CourierTableData table = new CourierTableData();
                CourierTableData.__f_m_rows(table) = new List<CourierTableData.Info>();
                if (CourierTableData.Schema == null) CourierTableData.BuildSchema();
                TownInfoRuntimeData.ServicesData.CourierData.__f_m_courierData(self) = table;
            }
            TownInfoRuntimeData.ServicesData.CourierData.__f_m_courierData(self).Refresh();
            a_registry.AddWidget<TIW_DataTable>(a_holder).Set(TownInfoRuntimeData.ServicesData.CourierData.__f_m_courierData(self), CourierTableData.Schema);
        }
    }
}
