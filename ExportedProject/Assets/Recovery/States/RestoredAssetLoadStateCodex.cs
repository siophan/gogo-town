using Core.Assets;
namespace GGT.Recovery.States {
    public static class RestoredAssetLoadStateCodex {
        [Restores("Core.Assets.AssetManager","get_IsDone")]
        public static bool IsDone(AssetManager self)=>self.m_loadingCount==0;
    }
}
