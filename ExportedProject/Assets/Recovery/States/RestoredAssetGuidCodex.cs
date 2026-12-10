using Core.Assets;
using Core.Common;
using Core.Utils;
namespace GGT.Recovery.States {
    public static class RestoredAssetGuidCodex {
        // Native 0x18108B2A0: valid UID -> owner +0x68 dictionary TryGetValue -> CLR isinst T.
        // No Unity object validity test or fallback scan is performed.
        [Restores("Core.Assets.AssetManager","GetAssetWithGuid")]
        public static T GetAssetWithGuid<T>(AssetManager self, UID a_guid) where T:ScriptableObjectWithGUID {
            if (!a_guid.IsValid()) return null;
            return self.m_uidToSO.TryGetValue(a_guid,out var asset) ? asset as T : null;
        }
    }
}
