using Core.Common;
using Core.Common.UIDValidation;
using Core.Utils;
namespace GGT.Recovery.States {
    public static class RestoredUIDCollectionQueriesCodex {
        // UIDCollectionBase`1.txt: ordered virtual GetItemAt scan, including null faults and
        // explicit cast faults for a matching ID whose element does not implement T.
        const string C="Core.Common.UIDCollectionBase`1";
        [Restores(C,"TryGetUID")]
        public static bool UIDByName<T>(UIDCollectionBase<T> self,string a_name,out UID a_value) where T:IUIDCollectionData {
            for(int i=0;i<self.NumItems;i++) {
                var item=self.GetItemAt(i);
                if(item.DebugName==a_name){a_value=item.ID;return true;}
            }
            a_value=default;return false;
        }
        [Restores(C,"TryGetValue")]
        public static bool Value<T>(UIDCollectionBase<T> self,UID a_uid,out T a_value) where T:IUIDCollectionData {
            for(int i=0;i<self.NumItems;i++) {
                var item=self.GetItemAt(i);
                if(item.ID==a_uid){a_value=(T)item;return true;}
            }
            a_value=default;return false;
        }
        [Restores(C,"TryGetIndex")]
        public static bool Index<T>(UIDCollectionBase<T> self,UID a_uid,out int a_index) where T:IUIDCollectionData {
            for(int i=0;i<self.NumItems;i++)if(self.GetItemAt(i).ID==a_uid){a_index=i;return true;}
            a_index=-1;return false;
        }
        [Restores(C,"get_UIDValidatorCount")]
        public static int ValidatorCount<T>(UIDCollectionBase<T> self) where T:IUIDCollectionData => 1;
        [Restores(C,"UIDSourceCount")]
        public static int SourceCount<T>(UIDCollectionBase<T> self,int a_validatorIndex) where T:IUIDCollectionData => self.NumItems;
        [Restores(C,"GetUIDSourceAt")]
        public static IUIDSource Source<T>(UIDCollectionBase<T> self,int a_validatorIndex,int a_index) where T:IUIDCollectionData => self.GetItemAt(a_index);
        [Restores(C,"SetUIDSourceAt")]
        public static void SetSource<T>(UIDCollectionBase<T> self,int a_validatorIndex,int a_index,UID a_uid) where T:IUIDCollectionData {
            // Write the boxed item back via the virtual setter; T can be a value type.
            var item=self.GetItemAt(a_index);item.ID=a_uid;self.SetItemAt(a_index,item);
        }
        [Restores("Core.Common.UIDCollection`1","SetItemAt")]
        public static void SetItem<T>(UIDCollection<T> self,int a_index,IUIDCollectionData a_collectionData) where T:IUIDCollectionData {
            var values=self.m_values;
            if(values==null)throw new System.NullReferenceException();
            values[a_index]=(T)a_collectionData;
        }
    }
}
