using System;
using Core.Common;
using Core.Serialization;
using Core.Utils;
namespace GGT.Recovery.States {
    public static class RestoredUIDCollectionRefsCodex {
        const string R="Core.Common.UIDCollectionBase`1/Ref";
        [Restores(R,".ctor")]
        public static void Construct<T>(ref UIDCollectionBase<T>.Ref self,UID a_collection,UID a_item,string a_debugName) where T:IUIDCollectionData {
            self.CollectionId=a_collection;self.ItemId=a_item;self.DebugName=a_debugName;
        }
        [Restores(R,"IsValid")]
        public static bool Valid<T>(ref UIDCollectionBase<T>.Ref self) where T:IUIDCollectionData => self.CollectionId.IsValid()&&self.ItemId.IsValid();
        [Restores(R,"Equals")]
        public static bool TypedEquals<T>(ref UIDCollectionBase<T>.Ref self,UIDCollectionBase<T>.Ref other) where T:IUIDCollectionData => self.CollectionId==other.CollectionId&&self.ItemId.Equals(other.ItemId);
        [Restores(R,"Equals")]
        public static bool ObjectEquals<T>(ref UIDCollectionBase<T>.Ref self,object obj) where T:IUIDCollectionData {
            // Native calls ValueType.DefaultEquals: unlike the typed overload it includes DebugName.
            return obj is UIDCollectionBase<T>.Ref other && object.Equals(self.CollectionId,other.CollectionId)
                && object.Equals(self.ItemId,other.ItemId) && object.Equals(self.DebugName,other.DebugName);
        }
        [Restores(R,"GetHashCode")]
        public static int Hash<T>(ref UIDCollectionBase<T>.Ref self) where T:IUIDCollectionData => HashCode.Combine(self.CollectionId,self.ItemId);
        [Restores(R,"Serialize")]
        public static void Serialize<T>(ref UIDCollectionBase<T>.Ref self,Serializer a_serializer) where T:IUIDCollectionData => a_serializer.SerializeStruct(ref self);
        [Restores(R,"SerializeChild")]
        public static void Child<T>(ref UIDCollectionBase<T>.Ref self,Serializer a_serializer) where T:IUIDCollectionData {
            self.CollectionId.AddSerialize(a_serializer,14);self.ItemId.AddSerialize(a_serializer,14);
        }
    }
}
