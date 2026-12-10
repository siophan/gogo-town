using System;
using System.Collections.Generic;
using Core.Common.Data;
using Core.Utils;
namespace GGT.Recovery.States {
    // Pure list containers only. DataSource.TryGetValue/RuntimeCache are separate because
    // native successful reads apply GlobalDataCollection overrides, never just return the list item.
    public static class RestoredDataContainersCodex {
        const string S="Core.Common.Data.DataSource`1",I="Core.Common.Data.DataInstance`2";
        [Restores(S,".ctor")]
        public static void SourceCtor<T>(DataSource<T> self)where T:IData=>self.m_values=new List<T>();
        [Restores(S,"get_NumItems")]
        public static int Count<T>(DataSource<T> self)where T:IData=>self.m_values?.Count??0;
        [Restores(S,"get_Values")]
        public static List<T> Values<T>(DataSource<T> self)where T:IData=>self.m_values;
        [Restores(S,"GetItemAt")]
        public static IData Item<T>(DataSource<T> self,int index)where T:IData=>self.m_values[index];
        [Restores(S,"SetItemAt")]
        public static void SetItem<T>(DataSource<T> self,int index,IData value)where T:IData {
            var values=self.m_values;if(values==null)throw new NullReferenceException();values[index]=(T)value;
        }
        [Restores(S,"GetItemWithID")]
        public static IData ItemByID<T>(DataSource<T> self,UID id)where T:IData {
            foreach(var item in self.m_values)if(item.ID==id)return item;return null;
        }
        [Restores(I,".ctor")]
        public static void InstanceCtor<TSource,TValue>(DataInstance<TSource,TValue> self)where TSource:DataSource<TValue> where TValue:IData,new()=>self.Overrides=new List<TValue>();
        [Restores(I,"get_RootSource")]
        public static DataSource Root<TSource,TValue>(DataInstance<TSource,TValue> self)where TSource:DataSource<TValue> where TValue:IData,new()=>self.Source;
        [Restores(I,"HasOverride")]
        public static bool HasOverride<TSource,TValue>(DataInstance<TSource,TValue> self,UID id)where TSource:DataSource<TValue> where TValue:IData,new() {
            if(self.Overrides==null)return false;foreach(var item in self.Overrides)if(item.ID==id)return true;return false;
        }
        [Restores(I,"TryGetOverride")]
        public static bool TryOverride<TSource,TValue>(DataInstance<TSource,TValue> self,UID id,out IData value)where TSource:DataSource<TValue> where TValue:IData,new() {
            foreach(var item in self.Overrides)if(item.ID==id){value=item;return true;}value=null;return false;
        }
    }
}
