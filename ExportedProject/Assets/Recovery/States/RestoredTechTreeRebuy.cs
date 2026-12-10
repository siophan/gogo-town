using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.ActionStage;
using Core.Actors.Dockable;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Colours;
using Core.Common;
using Core.Common.Data;
using Core.Common.UIDValidation;
using Core.Data;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.Items;
using Core.KeyItems;
using Core.Level;
using Core.Managers;
using Core.Mascot;
using Core.Networking;
using Core.NPC;
using Core.Phone;
using Core.Recipes;
using Core.Seeds;
using Core.Serialization;
using Core.TechTree;
using Core.Tools.Extensions;
using Core.Utils;
using Entry = Core.TechTree.TechTreeRebuySO.Entry;
using RebuyInstance = Core.TechTree.TechTreeRebuySO.Instance;

namespace GGT.Recovery.States {
    // Tech tree "rebuy" shop (ISIL TechTreeRebuySO.txt, TechTreeRebuySO_NestedType_{Entry,Instance,HostInstance,ClientInstance}.txt):
    // entries that sell more copies of an already discovered prop / dockable for EGO, with a per-purchase price ramp.
    public static class RestoredTechTreeRebuy {
        const string SO = "Core.TechTree.TechTreeRebuySO";
        const string ENTRY = SO + "/Entry";
        const string INST = SO + "/Instance";
        const string HOST = SO + "/HostInstance";
        const string CLIENT = SO + "/ClientInstance";

        static GameDataManager GameData => SingletonManager<GameDataManager>.Instance;

        // ---- TechTreeRebuySO ----

        [Restores(SO, ".ctor")]
        public static void SO_Ctor(TechTreeRebuySO self) { }

        [Restores(SO, "UIDSourceCount")]
        public static int SO_UIDSourceCount(TechTreeRebuySO self, int a_validatorIndex) => self.m_entries.Length;

        [Restores(SO, "GetUIDSourceAt")]
        public static IUIDSource SO_GetUIDSourceAt(TechTreeRebuySO self, int a_validatorIndex, int a_index) => self.m_entries[a_index];

        [Restores(SO, "SetUIDSourceAt")]
        public static void SO_SetUIDSourceAt(TechTreeRebuySO self, int a_validatorIndex, int a_index, UID a_uid) {
            self.m_entries[a_index].ID = a_uid;
        }

        [Restores(SO, "OnBeforeSerializeInternal")]
        public static void SO_OnBeforeSerializeInternal(TechTreeRebuySO self, bool a_isNewOrDupe) { }

        [Restores(SO, "GetPurchaseDetails")]
        public static void SO_GetPurchaseDetails(Entry a_entry, out int a_numPurchases, out bool a_hasReachedMaxPurchases, out int a_cost) {
            a_numPurchases = 0;
            a_hasReachedMaxPurchases = false;
            a_cost = 0;
            if (GameData.TechTree == null) return;
            RebuyInstance rebuy = GameData.TechTree.TechTreeRebuy;
            if (rebuy == null) return;
            a_numPurchases = RebuyInstance.__f_m_purchasedEntries(rebuy).GetValueOrDefault(a_entry.ID);
            rebuy.GetPurchaseDetails(a_entry, a_numPurchases, out a_hasReachedMaxPurchases, out a_cost);
        }

        [Restores(SO, "HasPurchased")]
        public static bool SO_HasPurchased(Entry a_data) {
            if (GameData.TechTree == null) return false;
            RebuyInstance rebuy = GameData.TechTree.TechTreeRebuy;
            if (rebuy == null) return false;
            return RebuyInstance.__f_m_purchasedEntries(rebuy).ContainsKey(a_data.ID);
        }

        [Restores(SO, "TryResolveEntry")]
        public static bool SO_TryResolveEntry(TechTreeRebuySO self, UID a_id, out Entry a_entry) {
            Entry[] entries = self.m_entries;
            for (int i = 0; i < entries.Length; i++) {
                Entry entry = entries[i];
                if (entry.ID == a_id) {
                    a_entry = entry;
                    return true;
                }
            }
            a_entry = null;
            return false;
        }

        [Restores(SO, "IsInRebuy")]
        public static bool SO_IsInRebuy(TechTreeRebuySO self, ActorType a_type) {
            Entry[] entries = self.m_entries;
            for (int i = 0; i < entries.Length; i++)
                if (Entry.__f_m_item(entries[i]) == a_type) return true;
            return false;
        }

        // True when the player may buy another copy of a_propActor right now (cost / quantity are filled in as soon as
        // the entry is found and unlocked, even when its purchase limit is reached).
        [Restores(SO, "IsPotentialRebuy")]
        public static bool SO_IsPotentialRebuy(int a_playerId, ActorType a_propActor, out int a_cost, out int a_quantity) {
            a_cost = 0;
            a_quantity = 0;
            TechTreeSO.Instance techTree = GameData.TechTree;
            if (techTree == null) return false;
            if (!PlayerPermissionSO.HasPermission(a_playerId, PlayerPermissionSO.EMPPermission.Purchase_EGO)) return false;
            if (techTree.Source.m_techTreeApp != null && GameData.TryGetData(out GameData_Inventory_Apps apps)) {
                if (!apps.IsInstalled(a_playerId, techTree.Source.m_techTreeApp)) return false;
            }
            RebuyInstance rebuy = GameData.TechTree.TechTreeRebuy;
            if (rebuy == null) return false;
            if (!rebuy.TryGetEntry(a_propActor, out Entry entry)) return false;
            if (!entry.IsUnlocked()) return false;
            int purchases = RebuyInstance.__f_m_purchasedEntries(rebuy).GetValueOrDefault(entry.ID);
            a_cost = entry.GetCost(purchases);
            bool canBuy = !entry.HasReachedMaxPurchases(purchases);
            a_quantity = Entry.__f_m_amountToUnlock(entry);
            return canBuy;
        }

        // ---- TechTreeRebuySO.Entry ----

        static int Resolve(ref DataSource<DataSourceValue<int>.Data>.Ref a_ref) =>
            a_ref.TryResolve(out DataSourceValue<int>.Data data, true) ? data.Value : 0;

        [Restores(ENTRY, "get_Cost")]
        public static int Entry_get_Cost(Entry self) => Resolve(ref Entry.__f_m_cost(self));

        [Restores(ENTRY, "get_IncreasedCostPerPurchase")]
        public static int Entry_get_IncreasedCostPerPurchase(Entry self) => Resolve(ref Entry.__f_m_increasedCostPerPurchase(self));

        [Restores(ENTRY, "get_MaxCost")]
        public static int Entry_get_MaxCost(Entry self) => Resolve(ref Entry.__f_m_maxCost(self));

        [Restores(ENTRY, "OnBeforeSerialize")]
        public static void Entry_OnBeforeSerialize(Entry self) { }

        [Restores(ENTRY, "OnAfterDeserialize")]
        public static void Entry_OnAfterDeserialize(Entry self) { }

        [Restores(ENTRY, "GetRawCosts")]
        public static (int, int, int) Entry_GetRawCosts(Entry self) {
            int cost = self.Cost;
            int increase = self.IncreasedCostPerPurchase;
            int max = self.MaxCost;
            return (cost, increase, max);
        }

        // Base cost, plus the increase per earlier purchase when one is set, capped by the max cost when one is set.
        [Restores(ENTRY, "GetCost")]
        public static int Entry_GetCost(Entry self, int a_numPurchases) {
            int increase = self.IncreasedCostPerPurchase;
            int cost = self.Cost;
            if (increase <= 0) return cost;
            int max = self.MaxCost;
            int ramped = increase * a_numPurchases + cost;
            if (max <= 0) return ramped;
            return ramped < max ? ramped : max;
        }

        [Restores(ENTRY, "IsUnlocked")]
        public static bool Entry_IsUnlocked(Entry self) {
            if (!IDiscoverable.IsDiscovered(Entry.__f_m_item(self))) return false;
            ScriptableObjectWithGUID[] required = Entry.__f_m_requiresAdditionalDiscoveries(self);
            for (int i = 0; i < required.Length; i++) {
                if (required[i] is IDiscoverable discoverable && !IDiscoverable.IsDiscovered(discoverable)) return false;
            }
            return true;
        }

        [Restores(ENTRY, "HasReachedMaxPurchases")]
        public static bool Entry_HasReachedMaxPurchases(Entry self, int a_numPurchases) {
            int max = Entry.__f_m_maxPurchaseCount(self);
            return max >= 0 && a_numPurchases >= max;
        }

        [Restores(ENTRY, "Apply")]
        public static void Entry_Apply(Entry self, int a_quantity) {
            ActorType item = Entry.__f_m_item(self);
            if (item == null) return;
            int amount = a_quantity * Entry.__f_m_amountToUnlock(self);
            if (item is PropActorType prop) {
                GameData.GetData<GameData_Inventory_Props>().Add(-1, false, prop, amount, true);
                return;
            }
            if (item is DockableActorType dockable) {
                GameData.GetData<GameData_Dockable_Inventory>().Add(-1, false, dockable, amount, true);
                return;
            }
            Log.Error(string.Format("Unknown Entry Type {0}", item), null);
        }

        // ---- TechTreeRebuySO.Instance ----

        [Restores(INST, ".ctor")]
        public static void Instance_Ctor(RebuyInstance self) {
            RebuyInstance.__f_m_purchasedEntries(self) = new Dictionary<UID, int>();
            RebuyInstance.__f_m_appliedEntries(self) = new Dictionary<UID, int>();
            RebuyInstance.__f_m_actorToEntry(self) = new Dictionary<ActorType, Entry>();
            RebuyInstance.__f_OnNetworkEntryUnlocked(self) =
                new NetworkCallback<UID>((NetworkMessage.MessageType)58, NetworkSerializers.UID, false);
            self.OnEntryUnlocked = new Callback<Entry>();
        }

        [Restores(INST, "Serialize")]
        public static void Instance_Serialize(RebuyInstance self, Serializer a_serializer) {
            a_serializer.SerializeClass(self);
        }

        [Restores(INST, "SerializeChild")]
        public static void Instance_SerializeChild(RebuyInstance self, Serializer a_serializer) {
            a_serializer.AddTallyDictionary(78, ref RebuyInstance.__f_m_purchasedEntries(self), new Dictionary<UID, int>());
        }

        [Restores(INST, "OnCreatedInternal")]
        public static void Instance_OnCreatedInternal(RebuyInstance self) {
            Entry[] entries = self.Source.m_entries;
            for (int i = 0; i < entries.Length; i++) {
                Entry entry = entries[i];
                RebuyInstance.__f_m_actorToEntry(self)[Entry.__f_m_item(entry)] = entry;
            }
        }

        // Native shares one body with OnCreatedInternal.
        [Restores(INST, "BuildLookupCache")]
        public static void Instance_BuildLookupCache(RebuyInstance self) => Instance_OnCreatedInternal(self);

        [Restores(INST, "OnDisposeInternal")]
        public static void Instance_OnDisposeInternal(RebuyInstance self) {
            RebuyInstance.__f_m_appliedEntries(self).Clear();
        }

        [Restores(INST, "PostSerialize")]
        public static void Instance_PostSerialize(RebuyInstance self) {
            foreach (KeyValuePair<UID, int> purchased in RebuyInstance.__f_m_purchasedEntries(self)) {
                if (!self.Source.TryResolveEntry(purchased.Key, out Entry entry)) continue;
                entry.Apply(purchased.Value);
                RebuyInstance.__f_m_appliedEntries(self).AddTally(entry.ID, purchased.Value);
            }
        }

        [Restores(INST, "ApplyEntry")]
        public static void Instance_ApplyEntry(RebuyInstance self, UID a_entryId, int a_quantity) {
            if (!self.Source.TryResolveEntry(a_entryId, out Entry entry)) return;
            entry.Apply(a_quantity);
            RebuyInstance.__f_m_appliedEntries(self).AddTally(entry.ID, a_quantity);
        }

        [Restores(INST, "ApplyEntry")]
        public static void Instance_ApplyEntry(RebuyInstance self, Entry a_entry, int a_quantity) {
            a_entry.Apply(a_quantity);
            RebuyInstance.__f_m_appliedEntries(self).AddTally(a_entry.ID, a_quantity);
        }

        [Restores(INST, "CanPurchase")]
        public static bool Instance_CanPurchase(RebuyInstance self, Entry a_entry) {
            if (!a_entry.IsUnlocked()) return false;
            int purchases = RebuyInstance.__f_m_purchasedEntries(self).GetValueOrDefault(a_entry.ID);
            self.GetPurchaseDetails(a_entry, purchases, out bool hasReachedMaxPurchases, out int cost);
            if (hasReachedMaxPurchases) return false;
            return GameData_EGO.CanAfford(cost);
        }

        [Restores(INST, "GetPurchaseDetails")]
        public static void Instance_GetPurchaseDetails(RebuyInstance self, Entry a_entry, out bool a_hasReachedMaxPurchases, out int a_cost) {
            int purchases = RebuyInstance.__f_m_purchasedEntries(self).GetValueOrDefault(a_entry.ID);
            self.GetPurchaseDetails(a_entry, purchases, out a_hasReachedMaxPurchases, out a_cost);
        }

        [Restores(INST, "GetPurchaseDetails")]
        public static void Instance_GetPurchaseDetails(RebuyInstance self, Entry a_entry, int a_numPurchases,
            out bool a_hasReachedMaxPurchases, out int a_cost) {
            a_cost = a_entry.GetCost(a_numPurchases);
            a_hasReachedMaxPurchases = a_entry.HasReachedMaxPurchases(a_numPurchases);
        }

        [Restores(INST, "TryPurchaseEntry")]
        public static void Instance_TryPurchaseEntry(RebuyInstance self, UID a_entry) {
            if (!self.Source.TryResolveEntry(a_entry, out Entry entry)) return;
            if (!entry.IsUnlocked()) return;
            int purchases = RebuyInstance.__f_m_purchasedEntries(self).GetValueOrDefault(a_entry);
            int cost = entry.GetCost(purchases);
            if (entry.HasReachedMaxPurchases(purchases)) return;
            if (!GameData_EGO.CanAfford(cost)) return;
            GameData_EGO.SpendEGO(cost);
            self.UnlockEntry(entry);
        }

        [Restores(INST, "UnlockEntry")]
        public static void Instance_UnlockEntry(RebuyInstance self, Entry a_entry) {
            RebuyInstance.__f_m_purchasedEntries(self).AddTally(a_entry.ID, 1);
            self.UnlockEntryInternal(a_entry);
            if (self.OnEntryUnlocked != null) self.OnEntryUnlocked.Invoke(a_entry);
        }

        [Restores(INST, "UnlockEntryInternal")]
        public static void Instance_UnlockEntryInternal(RebuyInstance self, Entry a_enty) { }

        [Restores(INST, "GetItemsToDisplay")]
        public static void Instance_GetItemsToDisplay(RebuyInstance self, ref List<Entry> a_value) {
            Entry[] entries = self.Source.m_entries;
            for (int i = 0; i < entries.Length; i++) {
                Entry entry = entries[i];
                if (entry.IsUnlocked()) a_value.Add(entry);
            }
        }

        [Restores(INST, "TryGetEntry")]
        public static bool Instance_TryGetEntry(RebuyInstance self, ActorType a_actorType, out Entry a_entry) {
            if (a_actorType != null) return RebuyInstance.__f_m_actorToEntry(self).TryGetValue(a_actorType, out a_entry);
            a_entry = null;
            return false;
        }

        [Restores(INST, "IsRebuyItem")]
        public static bool Instance_IsRebuyItem(RebuyInstance self, ActorType a_actorType) {
            if (a_actorType != null) return RebuyInstance.__f_m_actorToEntry(self).ContainsKey(a_actorType);
            return false;
        }

        // ---- TechTreeRebuySO.HostInstance ----

        [Restores(HOST, ".ctor")]
        public static void Host_Ctor(TechTreeRebuySO.HostInstance self) { }

        [Restores(HOST, "UnlockEntryInternal")]
        public static void Host_UnlockEntryInternal(TechTreeRebuySO.HostInstance self, Entry a_entry) {
            self.ApplyEntry(a_entry, 1);
            NetworkCallback<UID> callback = RebuyInstance.__f_OnNetworkEntryUnlocked(self);
            if (callback != null) callback.Invoke(a_entry.ID);
        }

        // ---- TechTreeRebuySO.ClientInstance ----

        [Restores(CLIENT, ".ctor")]
        public static void Client_Ctor(TechTreeRebuySO.ClientInstance self) { }

        [Restores(CLIENT, "OnCreatedInternal")]
        public static void Client_OnCreatedInternal(TechTreeRebuySO.ClientInstance self) {
            self.__base_OnCreatedInternal();
            RebuyInstance.__f_OnNetworkEntryUnlocked(self).AddListener(new Action<UID>(self.NETWORK_OnUnlockPackage));
        }

        [Restores(CLIENT, "OnDisposeInternal")]
        public static void Client_OnDisposeInternal(TechTreeRebuySO.ClientInstance self) {
            self.__base_OnDisposeInternal();
            RebuyInstance.__f_OnNetworkEntryUnlocked(self).RemoveListener(new Action<UID>(self.NETWORK_OnUnlockPackage));
        }

        [Restores(CLIENT, "NETWORK_OnUnlockPackage")]
        public static void Client_NETWORK_OnUnlockPackage(TechTreeRebuySO.ClientInstance self, UID a_obj) {
            if (NetworkState.IsHostMachine) return;
            if (!self.Source.TryResolveEntry(a_obj, out Entry entry)) return;
            self.UnlockEntry(entry);
        }

        // ---- leaves outside Core.TechTree that the tech tree / rebuy shop depend on ----

        // GameData_EGO (ISIL GameData_EGO.txt): static helpers over the EGO wallet; native inlines the
        // GameData_Currency.Value setter / SetCap.
        [Restores("Core.GameData.Data.GameData_EGO", ".ctor")]
        public static void EGO_Ctor(GameData_EGO self) { }

        [Restores("Core.GameData.Data.GameData_EGO", "AddEgo")]
        public static void EGO_AddEgo(int a_value) {
            if (!GameData.TryGetData(out GameData_EGO ego)) return;
            ego.Value = ego.Value + a_value;
            GlobalVars_Achievements achievements = GlobalVariableManager.Get<GlobalVars_Achievements>();
            Singleton<AchievementStats>.Instance.SetValue(-1, achievements.EGO, 0, ego.Value, false);
        }

        [Restores("Core.GameData.Data.GameData_EGO", "SetEGOCap")]
        public static void EGO_SetEGOCap(int a_egoCap) {
            if (!GameData.TryGetData(out GameData_EGO ego)) return;
            ego.SetCap(a_egoCap);
        }

        [Restores("Core.GameData.Data.GameData_EGO", "SpendEGO")]
        public static void EGO_SpendEGO(int a_ego) {
            if (!GameData.TryGetData(out GameData_EGO ego)) return;
            ego.Value = ego.Value - a_ego;
        }

        // IDiscoverable.IsDiscovered (ISIL IDiscoverable.txt): which inventory answers for each kind of discoverable.
        [Restores("Core.GameData.Data.IDiscoverable", "IsDiscovered")]
        public static bool Discoverable_IsDiscovered(IDiscoverable a_discoverable) {
            switch (a_discoverable) {
                case PropActorType prop: return GameData.GetData<GameData_Inventory_Props>().IsDiscovered(prop);
                case SeedType seed: return GameData.GetData<GameData_Inventory_SeedType>().IsDiscovered(seed);
                case PhoneAppDef app: return GameData.GetData<GameData_Inventory_Apps>().IsDiscovered(app);
                case ItemTemplateClothing clothing: return GameData.GetData<GameData_Inventory_Clothing>().IsDiscovered(clothing);
                case MascotElementSO mascot: return GameData.GetData<GameData_Inventory_MascotClothing>().IsDiscovered(mascot);
                case Recipe recipe: return GameData.GetData<GameData_Inventory_Recipes>().IsDiscovered(recipe);
                case TerrainType terrain: return GameData.GetData<GameData_Inventory_Terrain>().IsDiscovered(terrain);
                case KeyItem keyItem: return GameData.GetData<GameData_Inventory_KeyItem>().IsDiscovered(keyItem);
                case ActionStageActorType emote: return GameData.GetData<GameData_Inventory_Emotes>().IsDiscovered(emote);
                case DockableActorType dockable: return GameData.GetData<GameData_Dockable_Inventory>().IsDiscovered(dockable);
                case WallpaperSO wallpaper: return GameData.GetData<GameData_Inventory_Wallpapers>().IsDiscovered(wallpaper);
                case TreasureActorType treasure: return TreasureInventory.IsDiscovered(treasure);
                case NPCDefSO npc:
                    if (GameData_Inventory_GenericCollection.Instance.IsDiscovered(npc)) return true;
                    return NPCUtils.HasJoinedTown(npc, out int _);
            }
            return GameData.GetData<GameData_Inventory_GenericCollection>().IsDiscovered((ScriptableObjectWithGUID)a_discoverable);
        }
    }
}
