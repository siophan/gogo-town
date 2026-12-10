using System;
using System.Collections.Generic;
using Core.Assets;
using Core.Common;
namespace GGT.Recovery.States {
    public static class RestoredAssetTypeQueriesCodex {
        [Restores("Core.Assets.AssetManager","GetAssetsOfType")]
        public static List<T> Assets<T>(AssetManager self) where T:ScriptableObjectWithGUID {
            var result=new List<T>();var wanted=typeof(T);
            foreach(var type in self.m_scriptableObjects.Keys) {
                if(type!=wanted&&!type.IsSubclassOf(wanted))continue;
                foreach(var asset in self.m_scriptableObjects[type]) {
                    var typed=asset as T;
                    if(typed!=null)result.Add(typed);
                }
            }
            return result;
        }
        [Restores("Core.Assets.AssetManager","GetFirstAssetOfType")]
        public static T First<T>(AssetManager self) where T:ScriptableObjectWithGUID {
            var wanted=typeof(T);
            foreach(var type in self.m_scriptableObjects.Keys)
                if(type==wanted||type.IsSubclassOf(wanted))return self.m_scriptableObjects[type][0] as T;
            return null;
        }
    }
}
