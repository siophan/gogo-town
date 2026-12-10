using System;
using System.Reflection;
using Core.Attributes;
using Core.Common;
namespace GGT.Recovery.States {
    // DWC.Core UIDTableCollection`1.txt calls DWC.Core.Attributes.Table<T>.Data.
    // The external DLL getter is still a stub. Its native implementation is exactly
    // `return m_data` (+0x10); inline that field read here without claiming that DLL restored.
    public static class RestoredUIDTableCollectionCodex {
        const string C="Core.Common.UIDTableCollection`1";
        static class Field<T> where T:new() {
            internal static readonly FieldInfo Data=typeof(Table<T>).GetField("m_data",BindingFlags.Instance|BindingFlags.NonPublic)
                ??throw new MissingFieldException(typeof(Table<T>).FullName,"m_data");
        }
        static T[] Data<T>(Table<T> table) where T:new() {
            if(table==null)throw new NullReferenceException();
            return (T[])Field<T>.Data.GetValue(table);
        }
        [Restores(C,"get_NumItems")]
        public static int Count<T>(UIDTableCollection<T> self)where T:IUIDCollectionData,new() {
            return self.m_values==null?0:Data(self.m_values)?.Length??0;
        }
        [Restores(C,"get_Values")]
        public static T[] Values<T>(UIDTableCollection<T> self)where T:IUIDCollectionData,new()=>Data(self.m_values);
        [Restores(C,"GetItemAt")]
        public static IUIDCollectionData Get<T>(UIDTableCollection<T> self,int index)where T:IUIDCollectionData,new()=>Data(self.m_values)[index];
        [Restores(C,"SetItemAt")]
        public static void Set<T>(UIDTableCollection<T> self,int index,IUIDCollectionData value)where T:IUIDCollectionData,new() {
            var data=Data(self.m_values);data[index]=(T)value;
        }
    }
}
