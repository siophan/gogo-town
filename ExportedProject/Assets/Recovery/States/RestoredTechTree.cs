using System;
using System.Collections.Generic;
using Core.Common;
using Core.Common.UIDValidation;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Progression;
using Core.Serialization;
using Core.TechTree;
using Core.TechTree.Package;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Tech tree (ISIL TechTreeSO.txt, TechTreeSO_NestedType_{Package,PackageCategoryMap,Instance,HostInstance,ClientInstance}.txt):
    // the asset side (tiers -> packages lookups, UID validation), the runtime instance (purchased / applied packages,
    // current tier = leaderboard bracket) and its host / client variants.
    public static class RestoredTechTree {
        const string SO = "Core.TechTree.TechTreeSO";
        const string PKG = SO + "/Package";
        const string INST = SO + "/Instance";
        const string HOST = SO + "/HostInstance";
        const string CLIENT = SO + "/ClientInstance";

        // ---- TechTreeSO ----

        [Restores(SO, ".ctor")]
        public static void SO_Ctor(TechTreeSO self) { }

        [Restores(SO, "get_TotalPackages")]
        public static int SO_get_TotalPackages(TechTreeSO self) {
            if (self.Tiers == null) return 0;
            int total = 0;
            foreach (TechTreeSO.Tier tier in self.Tiers)
                total += tier.Packages != null ? tier.Packages.Count : 0;
            return total;
        }

        [Restores(SO, "GetGlobalPackagePosition")]
        public static (int, int) SO_GetGlobalPackagePosition(TechTreeSO self, int a_globalIndex) {
            int tier = 0;
            while (self.Tiers[tier].Packages.Count <= a_globalIndex) {
                a_globalIndex -= self.Tiers[tier].Packages.Count;
                tier++;
            }
            return (tier, a_globalIndex);
        }

        [Restores(SO, "TryGetPackage")]
        public static bool SO_TryGetPackage(TechTreeSO self, UID a_packageId, out TechTreeSO.Package a_package, out int a_tierIndex) {
            for (int i = 0; i < self.Tiers.Count; i++) {
                foreach (TechTreeSO.Package package in self.Tiers[i].Packages) {
                    if (package.ID == a_packageId) {
                        a_package = package;
                        a_tierIndex = i;
                        return true;
                    }
                }
            }
            a_package = null;
            a_tierIndex = 0;
            return false;
        }

        [Restores(SO, "GetGlobalPackage")]
        public static TechTreeSO.Package SO_GetGlobalPackage(TechTreeSO self, int a_globalIndex) {
            (int tier, int index) = self.GetGlobalPackagePosition(a_globalIndex);
            return self.Tiers[tier].Packages[index];
        }

        [Restores(SO, "SetGlobalPackage")]
        public static void SO_SetGlobalPackage(TechTreeSO self, int a_globalIndex, TechTreeSO.Package a_package) {
            (int tier, int index) = self.GetGlobalPackagePosition(a_globalIndex);
            self.Tiers[tier].Packages[index] = a_package;
        }

        [Restores(SO, "GetPackageCategory")]
        public static PackageCategory SO_GetPackageCategory(TechTreeSO self, PackageContents a_packageContents) {
            if (a_packageContents.TryGetCategory(out PackageCategory category)) return category;
            foreach (TechTreeSO.PackageCategoryMap map in self.m_categoryMaps) {
                for (int i = 0; i < map.Types.Length; i++) {
                    if (a_packageContents.GetType().InheritsFrom(map.Types[i].Type))
                        return map.Category;
                }
            }
            return self.m_defaultCategory;
        }

        [Restores(SO, "OnBeforeSerializeInternal")]
        public static void SO_OnBeforeSerializeInternal(TechTreeSO self, bool a_isNewOrDupe) { }

        [Restores(SO, "UIDSourceCount")]
        public static int SO_UIDSourceCount(TechTreeSO self, int a_validatorIndex) {
            if (a_validatorIndex == 0) return self.Tiers != null ? self.Tiers.Count : 0;
            if (a_validatorIndex == 1) return self.TotalPackages;
            throw new IndexOutOfRangeException();
        }

        [Restores(SO, "GetUIDSourceAt")]
        public static IUIDSource SO_GetUIDSourceAt(TechTreeSO self, int a_validatorIndex, int a_index) {
            if (a_validatorIndex == 0) return self.Tiers[a_index];
            if (a_validatorIndex == 1) return self.GetGlobalPackage(a_index);
            throw new IndexOutOfRangeException();
        }

        [Restores(SO, "SetUIDSourceAt")]
        public static void SO_SetUIDSourceAt(TechTreeSO self, int a_validatorIndex, int a_index, UID a_uid) {
            if (a_validatorIndex == 0) {
                TechTreeSO.Tier tier = self.Tiers[a_index];
                tier.ID = a_uid;
                self.Tiers[a_index] = tier;
                return;
            }
            if (a_validatorIndex == 1) {
                TechTreeSO.Package package = self.GetGlobalPackage(a_index);
                package.ID = a_uid;
                self.SetGlobalPackage(a_index, package);
                return;
            }
            throw new IndexOutOfRangeException();
        }

        // ---- TechTreeSO.Package / PackageCategoryMap ----

        [Restores(PKG, ".ctor")]
        public static void Package_Ctor(TechTreeSO.Package self) {
            self.Contents = new List<PackageContents>();
        }

        // Contents are always applied with (purchaseCount 0, silent true); only the boss call honours a_isSilent.
        [Restores(PKG, "Apply")]
        public static void Package_Apply(TechTreeSO.Package self, bool a_isSilent) {
            foreach (PackageContents contents in self.Contents) {
                if (contents.IsHidden) continue;
                contents.Apply(0, true);
            }
            if (a_isSilent) return;
            if (self.PostPurchaseBossCall != null)
                SingletonManager<CinematicManager>.Instance.QueueAndPlayIfUnseen(self.PostPurchaseBossCall);
        }

        [Restores(SO + "/PackageCategoryMap", ".ctor")]
        public static void PackageCategoryMap_Ctor(TechTreeSO.PackageCategoryMap self) { }

        // ---- TechTreeSO.Instance ----

        [Restores(INST, ".ctor")]
        public static void Instance_Ctor(TechTreeSO.Instance self) {
            TechTreeSO.Instance.__f_m_purchasedPackages(self) = new List<UID>();
            TechTreeSO.Instance.__f_m_currentTier(self) = -1;
            TechTreeSO.Instance.__f_m_appliedPackages(self) = new List<UID>();
            TechTreeSO.Instance.__f_OnNetworkPackageUnlocked(self) =
                new NetworkCallback<UID>((NetworkMessage.MessageType)56, NetworkSerializers.UID, false);
            self.OnPackageUnlocked = new Callback<UID>();
        }

        [Restores(INST, "Serialize")]
        public static void Instance_Serialize(TechTreeSO.Instance self, Serializer a_serializer) {
            a_serializer.SerializeClass(self);
        }

        [Restores(INST, "SerializeChild")]
        public static void Instance_SerializeChild(TechTreeSO.Instance self, Serializer a_serializer) {
            a_serializer.AddList(14, ref TechTreeSO.Instance.__f_m_purchasedPackages(self), new List<UID>());
            a_serializer.AddChildSerialize(78, ref TechTreeSO.Instance.__f_m_techTreeRebuy(self));
        }

        [Restores(INST, "SetDefaultValues")]
        public static void Instance_SetDefaultValues(TechTreeSO.Instance self) { }

        static GameEventManager.EventGroup<GameEvent_Trigger>.Delegate BracketChangeDelegate(TechTreeSO.Instance self) =>
            new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.OnLeaderboardBracketChange);

        [Restores(INST, "OnCreatedInternal")]
        public static void Instance_OnCreatedInternal(TechTreeSO.Instance self) {
            SingletonManager<GameEventManager>.Instance
                .AddEventListener<GameEventCollection_Trigger, GameEvent_Trigger, GameEventTypes.GGT_GameEvents_Trigger>(
                    GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_BRACKET_CHANGED, BracketChangeDelegate(self));
            TechTreeSO.Instance.__f_m_techTreeRebuy(self) = self.Source.m_techTreeRebuy.CreateInstance();
        }

        [Restores(INST, "OnDisposeInternal")]
        public static void Instance_OnDisposeInternal(TechTreeSO.Instance self) {
            SingletonManager<GameEventManager>.Instance
                .RemoveEventListener<GameEventCollection_Trigger, GameEvent_Trigger, GameEventTypes.GGT_GameEvents_Trigger>(
                    GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_BRACKET_CHANGED, BracketChangeDelegate(self));
        }

        [Restores(INST, "OnLeaderboardBracketChange")]
        public static void Instance_OnLeaderboardBracketChange(TechTreeSO.Instance self, UID a_eventId, GameEvent_Trigger a_data) {
            self.CalculateCurrentTier(false);
        }

        [Restores(INST, "IsUnlocked")]
        public static bool Instance_IsUnlocked(TechTreeSO.Instance self, UID a_packageId) {
            return TechTreeSO.Instance.__f_m_purchasedPackages(self).Contains(a_packageId);
        }

        [Restores(INST, "IsUnlocked")]
        public static bool Instance_IsUnlocked(TechTreeSO.Instance self, TechTreeSO.Tier a_tier) {
            return self.Source.Tiers.IndexOf(a_tier) <= TechTreeSO.Instance.__f_m_currentTier(self);
        }

        [Restores(INST, "IsUnlocked")]
        public static bool Instance_IsUnlocked(TechTreeSO.Instance self, TechTreePackageRef a_techTreePackageRef) {
            return self.IsUnlocked(a_techTreePackageRef.PackageSO);
        }

        [Restores(INST, "IsUnlocked")]
        public static bool Instance_IsUnlocked(TechTreeSO.Instance self, TechTreeSO.Package a_package) {
            return self.IsUnlocked(a_package.ID);
        }

        [Restores(INST, "MarkPackageAsPurchased")]
        public static bool Instance_MarkPackageAsPurchased(TechTreeSO.Instance self, UID a_packageId) {
            List<UID> purchased = TechTreeSO.Instance.__f_m_purchasedPackages(self);
            if (purchased.Contains(a_packageId)) return false;
            purchased.Add(a_packageId);
            return true;
        }

        // a_subtractCost only decides whether the wallet amount is compared at all; nothing is subtracted here.
        [Restores(INST, "CanAfford")]
        public static bool Instance_CanAfford(TechTreeSO.Package a_package, bool a_subtractCost, out GameData_EGO a_wallet) {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out a_wallet)) return false;
            if (!a_subtractCost) return true;
            return a_package.EGOCost <= GameData_Currency.__f_m_amount(a_wallet);
        }

        [Restores(INST, "CanPurchasePackage")]
        public static bool Instance_CanPurchasePackage(TechTreeSO.Instance self, UID a_packageId, bool a_subtractCost,
            out TechTreeSO.Package a_package, out GameData_EGO a_wallet) {
            a_wallet = null;
            if (!self.Source.TryGetPackage(a_packageId, out a_package, out int tierIndex)) {
                Log.Error(LogFilters.TechTree, string.Format("Unable to find package with id {0}", a_packageId), null);
                return false;
            }
            int currentTier = TechTreeSO.Instance.__f_m_currentTier(self);
            if (tierIndex > currentTier) {
                Log.Error(LogFilters.TechTree,
                    string.Format("Tier {0} is not unlocked (Current tier: {1})", tierIndex, currentTier), null);
                return false;
            }
            if (TechTreeSO.Instance.__f_m_purchasedPackages(self).Contains(a_packageId)) {
                Log.Error(LogFilters.TechTree, string.Format("Package {0} is already unlocked", a_packageId), null);
                return false;
            }
            return TechTreeSO.Instance.CanAfford(a_package, a_subtractCost, out a_wallet);
        }

        [Restores(INST, "UnlockPackage")]
        public static void Instance_UnlockPackage(TechTreeSO.Instance self, TechTreeSO.Package a_package, bool a_isSilent) {
            UID id = a_package.ID;
            List<UID> purchased = TechTreeSO.Instance.__f_m_purchasedPackages(self);
            if (purchased.Contains(id)) return;
            purchased.Add(id);
            self.UnlockPackageInternal(a_package, a_isSilent);
            if (self.OnPackageUnlocked != null) self.OnPackageUnlocked.Invoke(a_package.ID);
            if (a_isSilent) return;
            if (self.Source.m_packageUnlockedStyle == null) return;
            LocalizedString text = self.Source.m_packageUnlockedText;
            text.AddParameter("VALUE", a_package.Name);
            self.Source.m_packageUnlockedStyle.Trigger(text);
        }

        [Restores(INST, "UnlockPackageInternal")]
        public static void Instance_UnlockPackageInternal(TechTreeSO.Instance self, TechTreeSO.Package a_package, bool a_isSilent) { }

        [Restores(INST, "PostSerialize")]
        public static void Instance_PostSerialize(TechTreeSO.Instance self) {
            TechTreeSO.Instance.__f_m_currentTier(self) = -1;
            self.CalculateCurrentTier(true);
            TechTreeRebuySO.Instance rebuy = TechTreeSO.Instance.__f_m_techTreeRebuy(self);
            if (rebuy != null) rebuy.PostSerialize();
        }

        [Restores(INST, "CalculateCurrentTier")]
        public static void Instance_CalculateCurrentTier(TechTreeSO.Instance self, bool a_isLoad) {
            if (!(SingletonManager<GameDataManager>.Instance.m_leaderboard is LeaderboardSO.Instance leaderboard))
                throw new Exception("TechTree requires LeaderboardSO.Instance");
            self.SetCurrentTier(LeaderboardSO.Instance.__f_m_currentBracket(leaderboard), a_isLoad);
        }

        [Restores(INST, "SetCurrentTier")]
        public static void Instance_SetCurrentTier(TechTreeSO.Instance self, int a_tier, bool a_isLoad) {
            ref int currentTier = ref TechTreeSO.Instance.__f_m_currentTier(self);
            if (a_tier == currentTier) return;
            a_tier = Mathf.Clamp(a_tier, 0, self.Source.Tiers.Count - 1);
            int previous = currentTier;
            currentTier = a_tier;
            for (int i = previous + 1; i <= currentTier; i++) {
                foreach (TechTreeSO.Package package in self.Source.Tiers[i].Packages) {
                    if (!TechTreeSO.Instance.__f_m_purchasedPackages(self).Contains(package.ID)) continue;
                    if (NetworkState.IsHostMachine | a_isLoad)
                        self.Apply(package, true);
                }
            }
            if (!a_isLoad) self.OnTierSet(a_tier);
        }

        [Restores(INST, "Apply")]
        public static void Instance_Apply(TechTreeSO.Instance self, TechTreeSO.Package a_package, bool a_isSilent) {
            List<UID> applied = TechTreeSO.Instance.__f_m_appliedPackages(self);
            if (applied.Contains(a_package.ID)) return;
            a_package.Apply(a_isSilent);
            applied.Add(a_package.ID);
        }

        [Restores(INST, "OnTierSet")]
        public static void Instance_OnTierSet(TechTreeSO.Instance self, int a_tier) {
            if (self.Source.m_tierUnlockAchievement != null)
                Singleton<AchievementStats>.Instance.SetValue(-1, self.Source.m_tierUnlockAchievement, 1,
                    TechTreeSO.Instance.__f_m_currentTier(self), false);
            if (self.Source.m_tierUnlockedStyle != null) {
                LocalizedString text = self.Source.m_tierUnlockedText;
                text.AddParameter("VALUE", a_tier.ToString());
                self.Source.m_tierUnlockedStyle.Trigger(text);
            }
            GameEvent_Tally.Trigger("TECHTREE_TIER_UNLOCKED", 1, 1,
                self.Source.Tiers[TechTreeSO.Instance.__f_m_currentTier(self)].ID);
        }

        [Restores(INST, "HasUnseenRebuyItems")]
        public static bool Instance_HasUnseenRebuyItems(TechTreeSO.Instance self, int a_playerId, UID a_packageId, out int a_count) {
            a_count = 0;
            if (!self.Source.TryGetPackage(a_packageId, out TechTreeSO.Package package, out int _)) return false;
            foreach (PackageContents contents in package.Contents)
                a_count += contents.GetUnseenRebuyQuantity(a_playerId, TechTreeSO.Instance.__f_m_techTreeRebuy(self));
            return a_count > 0;
        }

        // ---- TechTreeSO.HostInstance ----

        [Restores(HOST, ".ctor")]
        public static void Host_Ctor(TechTreeSO.HostInstance self) { }

        [Restores(HOST, "UnlockPackageInternal")]
        public static void Host_UnlockPackageInternal(TechTreeSO.HostInstance self, TechTreeSO.Package a_package, bool a_isSilent) {
            GameEvent_Tally.Trigger("TECHTREE_PACKAGE_UNLOCKED", 1, 1, a_package.ID);
            self.Apply(a_package, a_isSilent);
            NetworkCallback<UID> callback = TechTreeSO.Instance.__f_OnNetworkPackageUnlocked(self);
            if (callback != null) callback.Invoke(a_package.ID);
        }

        [Restores(HOST, "DEBUG_UnlockAll")]
        public static void Host_DEBUG_UnlockAll(TechTreeSO.HostInstance self) {
            for (int i = 0; i < self.Source.Tiers.Count; i++) {
                foreach (TechTreeSO.Package package in self.Source.Tiers[i].Packages) {
                    if (self.IsUnlocked(package.ID)) continue;
                    self.UnlockPackage(package, true);
                }
            }
        }

        // ---- TechTreeSO.ClientInstance ----

        [Restores(CLIENT, ".ctor")]
        public static void Client_Ctor(TechTreeSO.ClientInstance self) { }

        [Restores(CLIENT, "OnCreatedInternal")]
        public static void Client_OnCreatedInternal(TechTreeSO.ClientInstance self) {
            self.__base_OnCreatedInternal();
            TechTreeSO.Instance.__f_OnNetworkPackageUnlocked(self).AddListener(new Action<UID>(self.NETWORK_OnUnlockPackage));
        }

        [Restores(CLIENT, "OnDisposeInternal")]
        public static void Client_OnDisposeInternal(TechTreeSO.ClientInstance self) {
            self.__base_OnDisposeInternal();
            TechTreeSO.Instance.__f_OnNetworkPackageUnlocked(self).RemoveListener(new Action<UID>(self.NETWORK_OnUnlockPackage));
        }

        [Restores(CLIENT, "NETWORK_OnUnlockPackage")]
        public static void Client_NETWORK_OnUnlockPackage(TechTreeSO.ClientInstance self, UID a_obj) {
            if (NetworkState.IsHostMachine) return;
            if (!self.Source.TryGetPackage(a_obj, out TechTreeSO.Package package, out int _)) return;
            self.UnlockPackage(package, false);
        }
    }
}
