using System;
using Core.Assets;
using Core.Common.Data;
using Core.GameData;
using Core.Managers;
using Core.Utils;
namespace GGT.Recovery.States {
    // Native GlobalDataCollection.Instance and DataSource<T>.Ref query paths only.
    // Source cache and runtime result cache are distinct and have different failure policies.
    public static class RestoredDataSourceResolutionCodex {
        const string G="Core.Common.Data.GlobalDataCollection/Instance",R="Core.Common.Data.DataSource`1/Ref";
        [Restores(G,"TryResolve")]
        public static bool ResolveIDs<T>(GlobalDataCollection.Instance self,UID collectionId,UID itemId,out T value,bool freakOut)where T:IData {
            value=default;if(!itemId.IsValid()||!collectionId.IsValid())return false;
            if(!self.DataSourceCache.TryGetValue(collectionId,out var source)) {
                source=AssetManager.GetAssetWithUID<DataSource>(collectionId);
                if(source==null){if(freakOut)throw new Exception(string.Format("Unable to find collection {0}",collectionId));return false;}
                self.DataSourceCache[collectionId]=source;
                self.RuntimeCache[collectionId]=source.GetCache();
            }
            if(source is DataSource<T> typed)return self.TryResolve(typed,itemId,out value);
            Core.Debugging.Log.Error(string.Format("Unable to cast collection {0} as DataSource<{1}>",collectionId,typeof(T)),null,null);
            return false;
        }
        [Restores(G,"TryResolve")]
        public static bool ResolveSource<T>(GlobalDataCollection.Instance self,DataSource<T> source,UID itemId,out T value)where T:IData {
            value=default;if(!itemId.IsValid())return false;
            if(!self.RuntimeCache.TryGetValue(source.GUID,out var cache)){cache=source.GetCache();self.RuntimeCache[source.GUID]=cache;}
            if(cache is DataSource<T>.RuntimeCache typed)return typed.TryGet(source,itemId,out value);
            // Native format literal 0x184D03B68 resolved from original metadata.
            throw new Exception(string.Format("Unable to cast collection {0} cache as DataSource<{1}>.RuntimeCache",source,typeof(T)));
        }
        [Restores(R,"TryResolve")]
        public static bool RefSource<T>(ref DataSource<T>.Ref self,DataSource<T> source,out T value)where T:IData {
            if(!self.ItemId.IsValid()){value=default;return false;}
            if(source.GUID!=self.CollectionId)throw new Exception("Invalid collection id");
            return GameDataManager.__bf_GlobalData(SingletonManager<GameDataManager>.Instance).TryResolve(source,self.ItemId,out value);
        }
        [Restores(R,"TryResolve")]
        public static bool RefIDs<T>(ref DataSource<T>.Ref self,out T value,bool freakOut)where T:IData =>
            GameDataManager.__bf_GlobalData(SingletonManager<GameDataManager>.s_instance).TryResolve(self.CollectionId,self.ItemId,out value,freakOut);
    }
}
