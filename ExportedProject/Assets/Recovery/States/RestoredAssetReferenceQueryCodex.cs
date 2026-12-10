using UnityEngine.AddressableAssets;
namespace GGT.Recovery.States {
    public static class RestoredAssetReferenceQueryCodex {
        [Restores("Core.Tools.Extensions.AssetReferenceExtensions","IsValidAsset")]
        public static bool Valid(AssetReference a_reference)=>a_reference!=null&&a_reference.RuntimeKeyIsValid();
    }
}
