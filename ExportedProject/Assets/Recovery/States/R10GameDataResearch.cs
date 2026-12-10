using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Common.UIDValidation;
using Core.GameData.Data;
using Core.GameEvents.Collections;
using Core.Input.Wrapper;
using Core.Networking;
using Core.ResearchTree;
using Core.Serialization;
using Core.TechTree.Package;
using Core.Tools.Extensions;
using Core.Utils;

namespace GGT.Recovery.States {
    // Research tree (ISIL ResearchTreeSO.txt, ResearchTreeSO_NestedType_{Instance,HostInstance,ClientInstance,TreeEntry}.txt,
    // ResearchStreamRef.txt, ResearchStreamCategories_NestedType_Category.txt).
    public static class R10GameDataResearch {
        const string SO = "Core.ResearchTree.ResearchTreeSO";
        const string INST = SO + "/Instance";
        const string HOST = SO + "/HostInstance";
        const string CLIENT = SO + "/ClientInstance";
        const string ENTRY = SO + "/TreeEntry";

        // ---- ResearchTreeSO ----

        [Restores(SO, "get_TotalTreeEntries")]
        public static int SO_get_TotalTreeEntries(ResearchTreeSO self) {
            if (self.Tree == null) return 0;
            int total = 0;
            foreach (ResearchTreeSO.ResearchStream stream in self.Tree) {
                if (stream.Entries == null) continue;
                total += stream.Entries.Count;
            }
            return total;
        }

        [Restores(SO, "TryResolveEntry")]
        public static bool SO_TryResolveEntry(ResearchTreeSO self, UID a_id, out ResearchTreeSO.ResearchStream a_stream,
            out ResearchTreeSO.TreeEntry a_entry) {
            foreach (ResearchTreeSO.ResearchStream stream in self.Tree) {
                foreach (ResearchTreeSO.TreeEntry entry in stream.Entries) {
                    if (ResearchTreeSO.TreeEntry.__f_m_id(entry) == a_id) {
                        a_stream = stream;
                        a_entry = entry;
                        return true;
                    }
                }
            }
            a_stream = null;
            a_entry = null;
            return false;
        }

        [Restores(SO, "GetTreeEntryAt")]
        public static ResearchTreeSO.TreeEntry SO_GetTreeEntryAt(ResearchTreeSO self, int a_index) {
            foreach (ResearchTreeSO.ResearchStream stream in self.Tree) {
                foreach (ResearchTreeSO.TreeEntry entry in stream.Entries) {
                    if (a_index == 0) return entry;
                    a_index--;
                }
            }
            throw new IndexOutOfRangeException();
        }

        [Restores(SO, "OnBeforeSerializeInternal")]
        public static void SO_OnBeforeSerializeInternal(ResearchTreeSO self, bool a_isNewOrDupe) { }

        [Restores(SO, "UIDSourceCount")]
        public static int SO_UIDSourceCount(ResearchTreeSO self, int a_validatorIndex) {
            if (a_validatorIndex == 0) return self.Tree.Count;
            if (a_validatorIndex == 1) return self.TotalTreeEntries;
            throw new IndexOutOfRangeException();
        }

        [Restores(SO, "GetUIDSourceAt")]
        public static IUIDSource SO_GetUIDSourceAt(ResearchTreeSO self, int a_validatorIndex, int a_index) {
            if (a_validatorIndex == 0) return self.Tree[a_index];
            if (a_validatorIndex == 1) return self.GetTreeEntryAt(a_index);
            throw new IndexOutOfRangeException();
        }

        [Restores(SO, "SetUIDSourceAt")]
        public static void SO_SetUIDSourceAt(ResearchTreeSO self, int a_validatorIndex, int a_index, UID a_uid) {
            if (a_validatorIndex == 0) {
                ResearchTreeSO.ResearchStream.__f_m_id(self.Tree[a_index]) = a_uid;
                return;
            }
            if (a_validatorIndex == 1) {
                ResearchTreeSO.TreeEntry.__f_m_id(self.GetTreeEntryAt(a_index)) = a_uid;
                return;
            }
            throw new IndexOutOfRangeException();
        }

        // ---- ResearchTreeSO.TreeEntry ----

        [Restores(ENTRY, "GetCost")]
        public static int Entry_GetCost(ResearchTreeSO.TreeEntry self, int a_numPurchases) {
            int cost = ResearchTreeSO.TreeEntry.__f_Cost(self);
            if (self.IncreasedCostPerPurchase > 0) {
                cost += a_numPurchases * self.IncreasedCostPerPurchase;
                if (self.MaxCost > 0 && cost >= self.MaxCost) cost = self.MaxCost;
            }
            return cost;
        }

        [Restores(ENTRY, "HasMissingRequirements")]
        public static bool Entry_HasMissingRequirements(ResearchTreeSO.TreeEntry self) {
            using (ThreadSafeHashSetPool<ActorType>.Get(out HashSet<ActorType> construction))
            using (ThreadSafeHashSetPool<ActorType>.Get(out HashSet<ActorType> usage)) {
                foreach (PackageContents contents in ResearchTreeSO.TreeEntry.__f_m_contentsList(self)) {
                    if (!(contents is IPackageRequirements requirements)) continue;
                    construction.Clear();
                    usage.Clear();
                    requirements.GetConstructionRequirements(ref construction);
                    requirements.GetUsageRequirements(ref usage);
                    foreach (ActorType type in construction) {
                        if (!IDiscoverable.IsDiscovered(type)) return true;
                    }
                    foreach (ActorType type in usage) {
                        if (!IDiscoverable.IsDiscovered(type)) return true;
                    }
                }
                return false;
            }
        }

        // Native behaviour (objdis 0x1808f43a0): the requirement getters receive the CALLER's sets (0x1808f4760 r9 = r14 = rdx =
        // a_construction, 0x1808f476d r9 = rsi = r8 = a_usage; leaf getters such as PackageContents_Prop add into their argument),
        // while the two pooled sets (stack 0x68 / 0x70, distinct objects from ThreadSafeHashSetPool.Get) are only cleared and
        // then iterated, so the "not discovered" filter never runs: the caller gets every requirement, and the result is
        // "any requirement at all". HasMissingRequirements differs: there the getters do receive the pooled sets.
        [Restores(ENTRY, "TryGetMissingRequirements")]
        public static bool Entry_TryGetMissingRequirements(ResearchTreeSO.TreeEntry self, ref HashSet<ActorType> a_construction,
            ref HashSet<ActorType> a_usage) {
            using (ThreadSafeHashSetPool<ActorType>.Get(out HashSet<ActorType> construction))
            using (ThreadSafeHashSetPool<ActorType>.Get(out HashSet<ActorType> usage)) {
                foreach (PackageContents contents in ResearchTreeSO.TreeEntry.__f_m_contentsList(self)) {
                    if (!(contents is IPackageRequirements requirements)) continue;
                    construction.Clear();
                    usage.Clear();
                    requirements.GetConstructionRequirements(ref a_construction);
                    requirements.GetUsageRequirements(ref a_usage);
                    foreach (ActorType type in construction) {
                        if (IDiscoverable.IsDiscovered(type)) continue;
                        a_construction.Add(type);
                    }
                    foreach (ActorType type in usage) {
                        if (IDiscoverable.IsDiscovered(type)) continue;
                        a_usage.Add(type);
                    }
                }
                return a_construction.Count > 0 || a_usage.Count > 0;
            }
        }

        // ---- ResearchTreeSO.Instance ----

        [Restores(INST, ".ctor")]
        public static void Instance_Ctor(ResearchTreeSO.Instance self) {
            ResearchTreeSO.Instance.__f_m_purchasedEntries(self) = new Dictionary<UID, int>();
            ResearchTreeSO.Instance.__f_m_availableStreams(self) = new HashSet<UID>();
            ResearchTreeSO.Instance.__f_m_appliedEntries(self) = new Dictionary<UID, int>();
            ResearchTreeSO.Instance.__f_OnNetworkPackageUnlocked(self) =
                new NetworkCallback<UID>(NetworkMessage.MessageType.TECH_TREE_UNLOCK, NetworkSerializers.UID, false);
            self.OnPackageUnlocked = new Callback<UID>();
            self.OnStreamUnlocked = new Callback<UID>();
        }

        [Restores(INST, "Serialize")]
        public static void Instance_Serialize(ResearchTreeSO.Instance self, Serializer a_serializer) {
            a_serializer.SerializeClass(self);
        }

        [Restores(INST, "SerializeChild")]
        public static void Instance_SerializeChild(ResearchTreeSO.Instance self, Serializer a_serializer) {
            a_serializer.AddTallyDictionary(76, ref ResearchTreeSO.Instance.__f_m_purchasedEntries(self), new Dictionary<UID, int>());
            a_serializer.AddHashSet(76, ref ResearchTreeSO.Instance.__f_m_availableStreams(self), new HashSet<UID>());
        }

        [Restores(INST, "SetDefaultValues")]
        public static void Instance_SetDefaultValues(ResearchTreeSO.Instance self) { }

        [Restores(INST, "OnCreatedInternal")]
        public static void Instance_OnCreatedInternal(ResearchTreeSO.Instance self) { }

        [Restores(INST, "OnDisposeInternal")]
        public static void Instance_OnDisposeInternal(ResearchTreeSO.Instance self) { }

        [Restores(INST, "PostSerialize")]
        public static void Instance_PostSerialize(ResearchTreeSO.Instance self) {
            foreach (KeyValuePair<UID, int> pair in ResearchTreeSO.Instance.__f_m_purchasedEntries(self)) {
                for (int i = 0; i < pair.Value; i++) {
                    if (!self.Source.TryResolveEntry(pair.Key, out ResearchTreeSO.ResearchStream _, out ResearchTreeSO.TreeEntry entry))
                        continue;
                    self.ApplyPackage(pair.Key, entry, true);
                }
            }
        }

        [Restores(INST, "GetEntryState")]
        public static bool Instance_GetEntryState(ResearchTreeSO.Instance self, UID a_id, out ResearchTreeSO.TreeEntry a_entry,
            out bool a_isUnlocked, out bool a_canPurchase, out int a_numPurchased, out int a_max) {
            a_entry = null;
            a_isUnlocked = false;
            a_canPurchase = false;
            a_numPurchased = 0;
            a_max = 0;
            if (!self.Source.TryResolveEntry(a_id, out ResearchTreeSO.ResearchStream stream, out a_entry)) return false;
            a_isUnlocked = self.IsUnlocked(stream, a_entry);
            a_canPurchase = a_isUnlocked && !self.HasReachedLimit(a_id);
            self.GetPurchaseQuantities(a_id, out a_numPurchased, out a_max); // approx: inlined GetPurchaseQuantities
            return true;
        }

        [Restores(INST, "IsEntryUnlocked")]
        public static bool Instance_IsEntryUnlocked(ResearchTreeSO.Instance self, UID a_id) {
            return ResearchTreeSO.Instance.__f_m_purchasedEntries(self).TryGetValue(a_id, out int count) && count > 0;
        }

        [Restores(INST, "GetPurchaseQuantities")]
        public static void Instance_GetPurchaseQuantities(ResearchTreeSO.Instance self, UID a_id, out int a_purchased, out int a_max) {
            a_purchased = 0;
            a_max = 0;
            if (!self.Source.TryResolveEntry(a_id, out ResearchTreeSO.ResearchStream _, out ResearchTreeSO.TreeEntry entry)) return;
            a_purchased = ResearchTreeSO.Instance.__f_m_purchasedEntries(self).GetValueOrDefault(a_id);
            a_max = entry.NumPurchases;
        }

        [Restores(INST, "HasReachedLimit")]
        public static bool Instance_HasReachedLimit(ResearchTreeSO.Instance self, UID a_id) {
            if (!self.Source.TryResolveEntry(a_id, out ResearchTreeSO.ResearchStream _, out ResearchTreeSO.TreeEntry entry)) return false;
            if (entry.NumPurchases <= 0) return false;
            return entry.NumPurchases <= ResearchTreeSO.Instance.__f_m_purchasedEntries(self).GetValueOrDefault(a_id);
        }

        [Restores(INST, "IsStreamUnlocked")]
        public static bool Instance_IsStreamUnlocked(ResearchTreeSO.Instance self, ResearchTreeSO.ResearchStream a_stream) {
            if (!a_stream.StreamStartsLocked) return true;
            return ResearchTreeSO.Instance.__f_m_availableStreams(self).Contains(ResearchTreeSO.ResearchStream.__f_m_id(a_stream));
        }

        [Restores(INST, "IsUnlocked")]
        public static bool Instance_IsUnlocked(ResearchTreeSO.Instance self, UID a_id) {
            if (!self.Source.TryResolveEntry(a_id, out ResearchTreeSO.ResearchStream stream, out ResearchTreeSO.TreeEntry entry)) return false;
            return self.IsUnlocked(stream, entry);
        }

        [Restores(INST, "IsUnlocked")]
        public static bool Instance_IsUnlocked(ResearchTreeSO.Instance self, ResearchTreeSO.ResearchStream a_stream,
            ResearchTreeSO.TreeEntry a_entry) {
            if (a_stream.StreamStartsLocked
                && !ResearchTreeSO.Instance.__f_m_availableStreams(self).Contains(ResearchTreeSO.ResearchStream.__f_m_id(a_stream)))
                return false;
            foreach (ResearchTreeSO.TreeEntry entry in a_stream.Entries) {
                if (entry == a_entry) return true;
                if (!self.IsEntryUnlocked(ResearchTreeSO.TreeEntry.__f_m_id(entry))) return false;
            }
            return false;
        }

        // Native passes a_isSilent = false to UnlockPackageInternal whatever the argument is.
        [Restores(INST, "UnlockEntry")]
        public static void Instance_UnlockEntry(ResearchTreeSO.Instance self, UID a_id, bool a_isSilent) {
            if (!self.Source.TryResolveEntry(a_id, out ResearchTreeSO.ResearchStream _, out ResearchTreeSO.TreeEntry entry)) return;
            ResearchTreeSO.Instance.__f_m_purchasedEntries(self).AddTally(a_id, 1);
            self.UnlockPackageInternal(a_id, entry, false);
            if (self.OnPackageUnlocked != null) self.OnPackageUnlocked.Invoke(a_id);
        }

        [Restores(INST, "UnlockPackageInternal")]
        public static void Instance_UnlockPackageInternal(ResearchTreeSO.Instance self, UID a_id, ResearchTreeSO.TreeEntry a_entry,
            bool a_isSilent) { }

        // Contents are applied with (purchase count = applications so far, silent = false); a_isSilent is not read.
        [Restores(INST, "ApplyPackage")]
        public static void Instance_ApplyPackage(ResearchTreeSO.Instance self, UID a_id, ResearchTreeSO.TreeEntry a_container,
            bool a_isSilent) {
            int applied = ResearchTreeSO.Instance.__f_m_appliedEntries(self).GetValueOrDefault(a_id);
            int purchased = ResearchTreeSO.Instance.__f_m_purchasedEntries(self).GetValueOrDefault(a_id);
            if (applied >= purchased) return;
            ResearchTreeSO.Instance.__f_m_appliedEntries(self).AddTally(a_id, 1);
            foreach (PackageContents contents in ResearchTreeSO.TreeEntry.__f_m_contentsList(a_container))
                contents.Apply(applied, false);
        }

        [Restores(INST, "UnlockStream")]
        public static void Instance_UnlockStream(ResearchTreeSO.Instance self, UID a_stream) {
            ResearchTreeSO.Instance.__f_m_availableStreams(self).Add(a_stream);
            if (self.OnStreamUnlocked != null) self.OnStreamUnlocked.Invoke(a_stream);
        }

        [Restores(INST, "TryPurchaseEntry")]
        public static void Instance_TryPurchaseEntry(ResearchTreeSO.Instance self, UID a_entry) {
            if (!self.Source.TryResolveEntry(a_entry, out ResearchTreeSO.ResearchStream _, out ResearchTreeSO.TreeEntry entry)) return;
            if (!self.IsUnlocked(a_entry)) return; // approx: inlined IsUnlocked(UID)
            if (self.HasReachedLimit(a_entry)) return;
            int cost = entry.GetCost(ResearchTreeSO.Instance.__f_m_purchasedEntries(self).GetValueOrDefault(a_entry)); // approx: inlined GetCost
            if (!GameData_EGO.CanAfford(cost)) return;
            GameData_EGO.SpendEGO(cost);
            self.UnlockEntry(a_entry, false);
        }

        [Restores(INST, "GetCurrentCost")]
        public static int Instance_GetCurrentCost(ResearchTreeSO.Instance self, ResearchTreeSO.TreeEntry a_entry) {
            int purchased = ResearchTreeSO.Instance.__f_m_purchasedEntries(self).GetValueOrDefault(ResearchTreeSO.TreeEntry.__f_m_id(a_entry));
            return a_entry.GetCost(purchased); // approx: inlined GetCost
        }

        // ---- ResearchTreeSO.HostInstance / ClientInstance ----

        [Restores(HOST, "UnlockPackageInternal")]
        public static void Host_UnlockPackageInternal(ResearchTreeSO.HostInstance self, UID a_id, ResearchTreeSO.TreeEntry a_entry,
            bool a_isSilent) {
            GameEvent_Tally.Trigger("TECHTREE_PACKAGE_UNLOCKED", 1, 1, a_id);
            self.ApplyPackage(a_id, a_entry, a_isSilent);
            NetworkCallback<UID> callback = ResearchTreeSO.Instance.__f_OnNetworkPackageUnlocked(self);
            if (callback != null) callback.Invoke(a_id); // approx: inlined NetworkCallback`1.Invoke
        }

        [Restores(CLIENT, "OnCreatedInternal")]
        public static void Client_OnCreatedInternal(ResearchTreeSO.ClientInstance self) {
            ResearchTreeSO.Instance.__f_OnNetworkPackageUnlocked(self)
                .AddListener(new Action<UID>(self.NETWORK_OnUnlockPackage)); // approx: inlined NetworkCallback`1.AddListener
        }

        [Restores(CLIENT, "OnDisposeInternal")]
        public static void Client_OnDisposeInternal(ResearchTreeSO.ClientInstance self) {
            ResearchTreeSO.Instance.__f_OnNetworkPackageUnlocked(self)
                .RemoveListener(new Action<UID>(self.NETWORK_OnUnlockPackage)); // approx: inlined NetworkCallback`1.RemoveListener
        }

        [Restores(CLIENT, "NETWORK_OnUnlockPackage")]
        public static void Client_NETWORK_OnUnlockPackage(ResearchTreeSO.ClientInstance self, UID a_obj) {
            if (NetworkState.IsHostMachine) return;
            if (!self.Source.TryResolveEntry(a_obj, out ResearchTreeSO.ResearchStream _, out ResearchTreeSO.TreeEntry _)) return;
            self.UnlockEntry(a_obj, false);
        }

        // ---- ResearchStreamRef / ResearchStreamCategories.Category ----

        [Restores("Core.ResearchTree.ResearchStreamRef", "TryResolveStream")]
        public static bool StreamRef_TryResolveStream(ref ResearchStreamRef self, out ResearchTreeSO.ResearchStream a_stream) {
            a_stream = null;
            if (self.Tree == null) return false;
            foreach (ResearchTreeSO.ResearchStream stream in self.Tree.Tree) {
                if (ResearchTreeSO.ResearchStream.__f_m_id(stream) == self.Stream) {
                    a_stream = stream;
                    return true;
                }
            }
            return false;
        }

        [Restores("Core.ResearchTree.ResearchStreamCategories/Category", "get_DebugName")]
        public static string Category_get_DebugName(ResearchStreamCategories.Category self) {
            return ResearchStreamCategories.Category.__f_m_title(self).GetTranslation(ELocalPlayerId.None);
        }
    }
}
