using System.Collections.Generic;
using Core.Common;
using Core.GameData.Data;
using Core.Commands;
using Core.Networking;
using Core.Utils;
using Core.Serialization;
using Seen = Core.Actors.Modules.PlayerModules.SeenDataModule.Component;

namespace GGT.Recovery.States {
    // Native SeenDataModule_NestedType_Component.txt and GameData_Inventory`1.txt.
    // These are UID collection operations; actor component registration and events remain owned
    // by ComponentCollection/ComponentManager. No scene actors or readiness flags are synthesized.
    public static class RestoredSeenDataCodex {
        const string S = "Core.Actors.Modules.PlayerModules.SeenDataModule/Component";
        const string G = "Core.GameData.Data.GameData_Inventory`1";
        [Restores(S, "SerializeChild")]
        public static void SerializeChild(ref Seen self, Serializer a_serializer) {
            a_serializer.AddHashSet(63, ref Seen.__f_m_seenSO(ref self), new HashSet<UID>());
            a_serializer.AddDictionary(80, ref Seen.__f_m_seenCollection(ref self),
                new Dictionary<UID, HashSet<UID>>(), SerializeSeenGroup);
        }
        // Equivalent to native Component/<>c.<SerializeChild>b__14_0; compiler-generated
        // singleton/cache plumbing is not separately counted as a restored DWC method.
        static void SerializeSeenGroup(ref UID key, ref HashSet<UID> values, Serializer serializer) {
            key.AddSerialize(serializer, 80);
            serializer.AddHashSet(80, ref values, new HashSet<UID>());
        }
        [Restores(S, "IsSeen")]
        public static bool IsSeen(ref Seen self, UID a_uid) => Seen.__f_m_seenSO(ref self)?.Contains(a_uid) ?? false;
        [Restores(S, "TryAddUID")]
        public static bool TryAddUID(ref Seen self, UID a_id) {
            ref var set = ref Seen.__f_m_seenSO(ref self);
            if (set != null && set.Contains(a_id)) return false;
            if (set == null) set = new HashSet<UID>();
            set.Add(a_id);
            return true;
        }
        [Restores(S, "TryAddUID")]
        public static bool TryAddUID(ref Seen self, UID a_key, UID a_id) {
            ref var groups = ref Seen.__f_m_seenCollection(ref self);
            if (groups == null) groups = new Dictionary<UID, HashSet<UID>>();
            if (!groups.ContainsKey(a_key)) groups.Add(a_key, new HashSet<UID>());
            return groups[a_key].Add(a_id);
        }
        [Restores(S, "BulkAdd")]
        public static bool BulkAdd(ref Seen self, List<UID> a_id) {
            bool changed = false;
            foreach (var id in a_id) changed |= self.TryAddUID(id);
            return changed;
        }
        [Restores(S, "BulkAdd")]
        public static bool BulkAdd<T>(ref Seen self, UID a_key, HashSet<T> a_so) where T : ScriptableObjectWithGUID {
            bool global = !a_key.IsValid(), changed = false;
            foreach (var obj in a_so)
                changed |= global ? self.TryAddUID(obj.GUID) : self.TryAddUID(a_key, obj.GUID);
            return changed;
        }
        [Restores(S, "MarkAsSeen")]
        public static void MarkAsSeen<T>(int a_playerId, Dictionary<UID, HashSet<T>> a_obj) where T : ScriptableObjectWithGUID {
            if (!Seen.Components.TryGet(a_playerId, out var seen)) return;
            bool changed = false;
            foreach (var pair in a_obj) changed |= seen.BulkAdd(pair.Key, pair.Value);
            if (changed) seen.Commit(true);
        }
        [Restores(S, "MarkAsSeen")]
        public static void MarkAsSeen<T>(int a_playerId, T a_obj) where T : ScriptableObjectWithGUID {
            if (!Seen.Components.TryGet(a_playerId, out var seen)) return;
            if (!seen.TryAddUID(a_obj.GUID)) return;
            seen.Commit(true);
            if (NetworkState.CurrentState == NetworkState.ENetworkState.Client) CMD_MarkAsSeen.AddToPendingSeen(a_playerId, UID.Invalid, a_obj);
        }
        [Restores(S, "IsSeen")]
        public static bool IsSeen<T>(int a_playerId, T a_obj) where T : ScriptableObjectWithGUID {
            // Native absent-component default is true only for this ungrouped overload.
            if (!Seen.Components.TryGet(a_playerId, out var seen)) return true;
            var set = Seen.__f_m_seenSO(ref seen);
            return set != null && set.Contains(a_obj.GUID);
        }
        [Restores(S, "GetSeenCount")]
        public static int GetSeenCount<T>(int a_playerId, HashSet<T> a_list) where T : ScriptableObjectWithGUID {
            if (!Seen.Components.TryGet(a_playerId, out var seen)) return 0;
            var set = Seen.__f_m_seenSO(ref seen);
            if (set == null || set.Count == 0) return 0;
            int count = 0;
            foreach (var obj in a_list) if (set.Contains(obj.GUID)) count++;
            return count;
        }
        [Restores(S, "MarkAsSeen")]
        public static void MarkAsSeen<T>(int a_playerId, UID a_sourceId, T a_obj) where T : ScriptableObjectWithGUID {
            if (!Seen.Components.TryGet(a_playerId, out var seen)) return;
            // Unlike BulkAdd, this overload always uses the grouped dictionary, even for Invalid.
            if (!seen.TryAddUID(a_sourceId, a_obj.GUID)) return;
            seen.Commit(true);
            if (NetworkState.CurrentState == NetworkState.ENetworkState.Client) CMD_MarkAsSeen.AddToPendingSeen(a_playerId, a_sourceId, a_obj);
        }
        [Restores(S, "IsSeen")]
        public static bool IsSeen<T>(int a_playerId, UID a_sourceId, T a_obj) where T : ScriptableObjectWithGUID {
            if (!Seen.Components.TryGet(a_playerId, out var seen)) return false;
            var groups = Seen.__f_m_seenCollection(ref seen);
            return groups != null && groups.TryGetValue(a_sourceId, out var values) && values.Contains(a_obj.GUID);
        }
        [Restores(G, "MarkAsSeen")]
        public static void InventoryMarkAsSeen<T>(GameData_Inventory<T> self, int a_playerId, T a_object) where T : ScriptableObjectWithGUID {
            self.TryCreateEntry(a_object, out _);
            Seen.MarkAsSeen(a_playerId, a_object);
        }
        [Restores(G, "InitializeLoadedPlayer")]
        public static void InitializeLoadedPlayer<T>(GameData_Inventory<T> self, int a_actorId) where T : ScriptableObjectWithGUID {
            if (a_actorId != 1 || !Seen.Components.TryGet(a_actorId, out var seen)) return;
            bool changed = false;
            foreach (var entry in GameData_Inventory<T>.__f_m_entries(self).Values)
                if (entry.Seen_old) changed |= seen.TryAddUID(entry.ID);
            if (changed) seen.Commit(true);
        }
    }
}
