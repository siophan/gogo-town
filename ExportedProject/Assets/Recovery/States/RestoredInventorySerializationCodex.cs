using System.Collections.Generic;
using Core.Assets;
using Core.Common;
using Core.GameData.Data;
using Core.Serialization;
using Core.Utils;
using Seen = Core.Actors.Modules.PlayerModules.SeenDataModule.Component;

namespace GGT.Recovery.States {
    // Native: GameData_Inventory`1.txt and its __c.<SerializeChild>b__1_0.
    public static class RestoredInventorySerializationCodex {
        const string G = "Core.GameData.Data.GameData_Inventory`1";
        [Restores(G, "Serialize")]
        public static void Serialize<T>(GameData_Inventory<T> self, Serializer a_serializer) where T : ScriptableObjectWithGUID =>
            a_serializer.SerializeClass(self);
        [Restores(G, "SerializeChild")]
        public static void SerializeChild<T>(GameData_Inventory<T> self, Serializer a_serializer) where T : ScriptableObjectWithGUID {
            // Native inlines GameData.UID.AddSerialize, then uses the ActionRefT overload (not
            // ActionRefT_AddedVersion), with a fresh empty dictionary as the pre-version-14 default.
            self.UID.AddSerialize(a_serializer, 14);
            a_serializer.AddDictionary(14, ref GameData_Inventory<T>.__f_m_entries(self),
                new Dictionary<UID, GameData_Inventory<T>.Entry>(), SerializePair<T>);
        }
        static void SerializePair<T>(ref UID key, ref GameData_Inventory<T>.Entry value, Serializer serializer) where T : ScriptableObjectWithGUID {
            key.AddSerialize(serializer, 14);
            serializer.AddChildSerialize(14, ref value);
        }
        [Restores(G, "GetEntries")]
        public static void GetEntries<T>(GameData_Inventory<T> self, ref List<T> a_values) where T : ScriptableObjectWithGUID {
            foreach (var pair in GameData_Inventory<T>.__f_m_entries(self)) {
                T asset = AssetManager.GetAssetWithUID<T>(pair.Value.ID);
                if (asset && !self.IsBlockedEntry(asset)) a_values.Add(asset);
            }
        }
        [Restores(G, "GetSeenEntries")]
        public static void GetSeenEntries<T>(GameData_Inventory<T> self, int a_playerId, ref List<T> a_values) where T : ScriptableObjectWithGUID {
            bool hasSeenComponent = Seen.Components.TryGet(a_playerId, out var seen);
            var seenIds = Seen.__f_m_seenSO(ref seen);
            foreach (var pair in GameData_Inventory<T>.__f_m_entries(self)) {
                // Native uses Entry.ID here; with no seen component it includes all valid entries.
                // Unlike GetEntries this method deliberately does not consult the blocked collection.
                if (hasSeenComponent && (seenIds == null || !seenIds.Contains(pair.Value.ID))) continue;
                T asset = AssetManager.GetAssetWithUID<T>(pair.Value.ID);
                if (asset) a_values.Add(asset);
            }
        }
        [Restores(G, "HasUnseen")]
        public static bool HasUnseen<T>(GameData_Inventory<T> self, int a_playerId) where T : ScriptableObjectWithGUID {
            if (!Seen.Components.TryGet(a_playerId, out var seen)) return false;
            var seenIds = Seen.__f_m_seenSO(ref seen);
            // Despite the method name, native 0x181752B50 returns true when a dictionary KEY IS
            // present in m_seenSO (jz continues; nonzero returns 1). Preserve that behavior.
            foreach (var pair in GameData_Inventory<T>.__f_m_entries(self))
                if (seenIds != null && seenIds.Contains(pair.Key)) return true;
            return false;
        }
    }
}
