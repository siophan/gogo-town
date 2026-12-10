using System;
using Core.Assets;
using Core.Common;
namespace GGT.Recovery.States {
    // UIDCollectionBase`1_NestedType_Ref.txt: lookup is always against self.CollectionId;
    // the argument's CollectionId and both TryGetIndex return booleans are intentionally ignored.
    public static class RefOrderingCodex {
        const string R="Core.Common.UIDCollectionBase`1/Ref";
        [Restores(R,"CompareOrder")]
        public static int Compare<T>(ref UIDCollectionBase<T>.Ref self,UIDCollectionBase<T>.Ref other) where T:IUIDCollectionData {
            self.TryGetIndex(self,out int left);self.TryGetIndex(other,out int right);
            return left.CompareTo(right);
        }
        [Restores(R,"TryGetIndex")]
        public static bool Index<T>(ref UIDCollectionBase<T>.Ref self,UIDCollectionBase<T>.Ref other,out int index) where T:IUIDCollectionData {
            var collection=AssetManager.GetAssetWithUID<UIDCollectionBase<T>>(self.CollectionId);
            if(collection==null)throw new Exception(string.Format("Unable to find collection {0}",self.CollectionId));
            for(int i=0;i<collection.NumItems;i++) {
                if(collection.GetItemAt(i).ID==other.ItemId){index=i;return true;}
            }
            index=-1;return false;
        }
    }
}
