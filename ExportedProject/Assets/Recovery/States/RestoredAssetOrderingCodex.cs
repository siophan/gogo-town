using Core.Assets;
using Core.Common;
namespace GGT.Recovery.States {
    public static class RestoredAssetOrderingCodex {
        // Native 0x180CEDDA0 eagerly loads both signed Int64 halves of both IDs.
        [Restores("Core.Assets.AssetManager","SortSOList")]
        public static int Compare(ScriptableObjectWithGUID a,ScriptableObjectWithGUID b) {
            var left=a.GUID.Data;long a0=left[0],a1=left[1];
            var right=b.GUID.Data;long b0=right[0],b1=right[1];
            if(a0<b0)return -1;if(a0>b0)return 1;
            return a1<b1?-1:a1>b1?1:0;
        }
    }
}
