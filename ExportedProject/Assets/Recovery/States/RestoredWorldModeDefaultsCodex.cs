using System.Collections.Generic;
using Core.Assets;
using Core.Level;
using Core.Story;

namespace GGT.Recovery.States
{
    public static class RestoredWorldModeDefaultsCodex
    {
        [Restores("Core.Level.GameModeData", "get_DefaultWorldData", IsStatic = true)]
        public static WorldData DefaultWorld()
        {
            using (ThreadSafeListPool<WorldData>.Get(out List<WorldData> worlds))
            {
                AssetManager.Instance.GetAssetsOfType(ref worlds);
                foreach (var world in worlds)
                    if (world.IsDefault) return world;
                return AssetManager.Instance.GetAssetWithName<WorldData>("WorldData_GGT", false);
            }
        }

        [Restores("Core.Level.GameModeData", "GetMainStory", IsStatic = true)]
        public static Story MainStory() => GameModeData.ExpectedWorldData.m_startingLevelStory;
    }
}
