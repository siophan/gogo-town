using System;
using System.Collections.Generic;
using Core.Common.Data;
using Core.GameData;
using Core.Managers;
using Core.Utils;
namespace GGT.Recovery.States {
    // DataSource`1, RuntimeCache and GlobalDataCollection native bodies + metadata RGCTX.
    // Cache stores successful globally-overridden results, and is keyed only by item UID.
    public static class RestoredDataSourceCacheCodex {
        const string S="Core.Common.Data.DataSource`1",C="Core.Common.Data.DataSource`1/RuntimeCache";
        [Restores(S,"GetCache")]
        public static DataSource.IRuntimeCache GetCache<T>(DataSource<T> self)where T:IData=>new DataSource<T>.RuntimeCache();
        [Restores(C,".ctor")]
        public static void Construct<T>(DataSource<T>.RuntimeCache self)where T:IData=>self.Cache=new Dictionary<UID,T>();
        [Restores(C,"TryGet")]
        public static bool TryCache<T>(DataSource<T>.RuntimeCache self,DataSource<T> source,UID id,out T value)where T:IData {
            if(self.Cache.TryGetValue(id,out value))return true;
            if(!source.TryGetValue(id,out value))return false;
            self.Cache[id]=value;return true;
        }
        [Restores(S,"TryGetValue")]
        public static bool TryValue<T>(DataSource<T> self,UID id,out T value)where T:IData {
            foreach(var item in self.m_values)if(item.ID==id){value=GlobalDataCollection.GetOrElse(self,item);return true;}
            value=default;return false;
        }
        [Restores("Core.Common.Data.GlobalDataCollection","GetOrElse")]
        public static T GlobalOverride<T>(DataSource<T> source,T fallback)where T:IData {
            if(SingletonManager<GameDataManager>.s_instance==null)return fallback;
            var manager=SingletonManager<GameDataManager>.Instance;
            if(!GameDataManager.__bf_GlobalData(manager).RegisteredInstances.TryGetValue(source.GUID,out var instance))return fallback;
            UID id=fallback.ID;
            if(instance.RootSource!=source)throw new Exception(string.Format("Data override has an incompatible source: {0}",instance));
            if(instance.TryGetOverride(id,out IData value)&&value is T typed)return typed;
            return fallback;
        }
    }
}
