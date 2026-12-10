using System;
using System.Collections.Generic;
using Core.Assets;
using Core.Common;
using Core.Level;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredPromptAssetCollectionsCodex
    {
        // Native AssetManager::.ctor: six empty dictionaries in field order.
        [Restores("Core.Assets.AssetManager", ".ctor")]
        public static void Construct(AssetManager self)
        {
            self.m_scriptableObjects = new Dictionary<Type, List<ScriptableObjectWithGUID>>();
            self.m_uidToSO = new Dictionary<UID, ScriptableObjectWithGUID>();
            self.m_indexToSO = new Dictionary<int, ScriptableObjectWithGUID>();
            self.m_soToIndex = new Dictionary<ScriptableObjectWithGUID, int>();
            self.m_indexToLevelSO = new Dictionary<int, LevelData>();
            self.m_levelSoToIndex = new Dictionary<LevelData, int>();
        }
    }
}
