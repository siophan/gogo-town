using System.Collections.Generic;
using Core.Common;
namespace GGT.Recovery.States {
    public static class RestoredAssetCollectionsCodex {
        const string C="Core.Common.ScriptableObjectCollection`1";
        const string Tally="Core.Common.ScriptableObjectTallyCollection`1";
        [Restores(C,"get_Collection")]
        public static T[] Collection<T>(ScriptableObjectCollection<T> self) where T:ScriptableObjectWithGUID => self.m_collection;
        [Restores(C,"Contains")]
        public static bool Contains<T>(ScriptableObjectCollection<T> self,T a_value) where T:ScriptableObjectWithGUID {
            // Native uses Unity Object equality, including destroyed-object/null semantics.
            foreach(var value in self.m_collection)if(value==a_value)return true;
            return false;
        }
        static int Index<T>(T[] values,T item) where T:ScriptableObjectWithGUID {
            if(values==null)return -1;
            // Compare uses virtual Equals and skips CLR-null entries; Contains uses operator ==.
            for(int i=0;i<values.Length;i++)if((object)values[i]!=null&&values[i].Equals(item))return i;
            return -1;
        }
        [Restores(C,"Compare")]
        public static int Compare<T>(ScriptableObjectCollection<T> self,T a,T b) where T:ScriptableObjectWithGUID {
            int first=Index(self.m_collection,a),second=Index(self.m_collection,b);
            if(first==-1)first=self.m_collection.Length;
            if(second==-1)second=self.m_collection.Length;
            return first.CompareTo(second);
        }
        [Restores(C,"Sort")]
        public static void Sort<T>(ScriptableObjectCollection<T> self,ref List<T> a_list) where T:ScriptableObjectWithGUID => a_list.Sort(self.Compare);
        [Restores(Tally,"get_ItemData")]
        public static ScriptableObjectTallyCollection<T>.Data[] Data<T>(ScriptableObjectTallyCollection<T> self) where T:ScriptableObjectWithGUID => self.m_data;
        [Restores(Tally,"GetQuantity")]
        public static int Quantity<T>(ScriptableObjectTallyCollection<T> self,T a_item) where T:ScriptableObjectWithGUID {
            foreach(var value in self.m_data)if(value.Item==a_item)return value.Quantity;
            return 0;
        }
        [Restores(Tally,"Contains")]
        public static bool TallyContains<T>(ScriptableObjectTallyCollection<T> self,T a_item) where T:ScriptableObjectWithGUID {
            foreach(var value in self.m_data)if(value.Item==a_item)return true;
            return false;
        }
    }
}
