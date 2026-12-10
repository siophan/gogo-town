using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredRuntimeWorldReadCodex
    {
        [Restores("Core.Managers.Common.RuntimeManager", "LoadData")]
        public static SerializationVersion.MasterVersion LoadData(RuntimeManager runtime, byte[] bytes)
        {
            // LoadAsync already installed the section reader before the runtime callback.
            var reader = Singleton<SerializationManager>.Instance.GetReadSerializer(0);
            var version = (SerializationVersion.MasterVersion)reader.Version;
            runtime.Serialize(reader, false);
            runtime.RemoveInvalidComponents();
            if (!SerializationValidation.Validate_Actors())
                throw new Exception("Deserialization Validation Failed");
            runtime.OnDeserializeComplete?.Invoke();
            return version;
        }

        [Restores("Core.Managers.Common.RuntimeManager", "LoadStaticData_Pre")]
        public static void LoadStaticPre(RuntimeManager runtime) => runtime.LoadingWorld.LoadLevels_Pre();

        [Restores("Core.Managers.Common.RuntimeManager", "LoadStaticData_Post")]
        public static void LoadStaticPost(RuntimeManager runtime) => runtime.LoadingWorld.LoadLevels_Post();

        [Restores("Core.Level.WorldData", "LoadLevels_Pre")]
        public static void LoadLevelsPre(WorldData world)
        {
            var levels = new Dictionary<int, LevelData>();
            WorldData.BuildLevelData(GameModeData.ExpectedPrimaryLevel, ref levels);
            foreach (var grid in GridManager.Instance.m_grids)
                ActorManager.Instance.LoadLevel_Pre(levels[grid.Key.LevelIndex], grid.Key, grid.Value);
        }
    }
}
