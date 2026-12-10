using System;
using Core.Assets;
using Core.Level;
namespace GGT.Recovery.States {
    public static class RestoredAssetLevelQueriesCodex {
        [Restores("Core.Assets.AssetManager","GetNetworkIndexForLevelSO")]
        public static int LevelIndex<T>(AssetManager self,T a_so) where T:LevelData {
            if(a_so==null)return -1;
            if(self.m_levelSoToIndex.TryGetValue(a_so,out int index))return index;
            throw new Exception(string.Format("Unable to find index for {0}",a_so));
        }
    }
}
