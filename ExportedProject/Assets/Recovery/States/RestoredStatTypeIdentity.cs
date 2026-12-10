using Core.Common;
using Core.Stats;

namespace GGT.Recovery.States {
    // StatType equality/hash (Recovery/isil-annotated/StatType.txt). They were placeholders returning
    // false/0, so every Dictionary/HashSet keyed by StatType treated all stats as one bucket with no match.
    public static class RestoredStatTypeIdentity {
        const string T = "Core.Stats.StatType";

        [Restores(T, "Equals")]
        public static bool Equals(StatType self, StatType a_other) {
            if (ReferenceEquals(self, a_other)) return true;
            if (ReferenceEquals(a_other, null)) return false;
            return self.GUID == a_other.GUID;
        }

        // Native: StatType and any other ScriptableObjectWithGUID compare by GUID; anything else falls back to
        // UnityEngine.Object.Equals, which is false for a non-Object argument.
        [Restores(T, "Equals")]
        public static bool Equals(StatType self, object a_obj) {
            if (a_obj is ScriptableObjectWithGUID other) return ReferenceEquals(self, other) || self.GUID == other.GUID;
            return false;
        }

        // Inlined UID hash, cached in the ScriptableObjectWithGUID hash fields.
        [Restores(T, "GetHashCode")]
        public static int GetHashCode(StatType self) {
            if (!self.m_hashCached) {
                self.m_cachedHashCode = self.GUID.GetHashCode();
                self.m_hashCached = true;
            }
            return self.m_cachedHashCode;
        }
    }
}
