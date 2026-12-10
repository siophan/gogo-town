using Core.Assets;
using Core.Common.Data;
using Core.Managers;
namespace GGT.Recovery.States {
    // GlobalDataCollection native Get/GetFirstSource. Delegates asset lookup to its existing
    // original entry point; does not replace AssetManager.GetFirstAssetOfType implementation.
    public static class RestoredGlobalDataQueriesCodex {
        [Restores("Core.Common.Data.GlobalDataCollection","Get")]
        public static GlobalDataCollection Get() {
            if(GlobalDataCollection.s_collection==null)GlobalDataCollection.s_collection=SingletonManager<AssetManager>.Instance.GetFirstAssetOfType<GlobalDataCollection>();
            return GlobalDataCollection.s_collection;
        }
        [Restores("Core.Common.Data.GlobalDataCollection","GetFirstSource")]
        public static T First<T>(GlobalDataCollection self)where T:DataSource {
            foreach(var source in self.m_dataSources)if(source is T typed)return typed;return null;
        }
    }
}
