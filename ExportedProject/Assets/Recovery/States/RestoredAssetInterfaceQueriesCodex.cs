using System.Collections.Generic;
using Core.Assets;
using Core.Common;
using Core.Managers;
namespace GGT.Recovery.States {
    public static class RestoredAssetInterfaceQueriesCodex {
        [Restores("Core.Assets.AssetManager","GetAssetsWithInterface")]
        public static HashSet<T> Interfaces<T>(AssetManager self) {
            var result=new HashSet<T>();
            foreach(var type in self.m_scriptableObjects.Keys)
                foreach(var asset in self.m_scriptableObjects[type])
                    if(asset is T typed)result.Add(typed);
            return result;
        }
        [Restores("Core.Assets.AssetManager","GetFirstAsset")]
        public static T First<T>() where T:ScriptableObjectWithGUID => SingletonManager<AssetManager>.Instance.GetFirstAssetOfType<T>();
    }
}
