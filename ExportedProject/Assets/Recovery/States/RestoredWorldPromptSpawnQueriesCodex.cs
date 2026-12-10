using Core.Actors.Modules.Spawning;
using Core.Assets;
using Core.Common;
using Core.Common.UIDValidation;
using Core.GameData;
using Core.Level;
using Core.Sim.Systems;
using Core.Spawning;
using Core.UI.Prompts;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredWorldPromptSpawnQueriesCodex
    {
        [Restores("Core.Actors.Modules.Spawning.SpawnedActorComponent", ".cctor")]
        public static void ConstructCollection()
        {
            SpawnedActorComponent.Components = new Core.Actors.ComponentCollection<SpawnedActorComponent>
            {
                SerializedComponentId = (Core.Networking.SerializedComponentId)(-1)
            };
            SpawnedActorComponent.__f_s_listScratch() = new System.Collections.Generic.List<int>();
        }

        [Restores("Core.Actors.Modules.Spawning.SpawnedActorComponent", "TryGetCustomPromptStyle")]
        public static bool CustomPrompt(int actorId, out UIPromptStyle style)
        {
            style = null;
            if (!SpawnedActorComponent.Components.TryGet(actorId, out SpawnedActorComponent component))
            {
                return false;
            }
            ISpawnPool pool = SpawningSystem.GetSource(component.PoolId);
            if (pool == null)
            {
                return false;
            }
            style = pool.CustomPrompt;
            return style;
        }

        [Restores("Core.Sim.Systems.SpawningSystem", "GetSource")]
        public static ISpawnPool GetSource(UID poolId)
        {
            WorldData world = GameDataManager.Instance.m_worldInstanceData.ActiveWorldData;
            if (!world)
            {
                return null;
            }
            foreach (ScriptableObjectWithGUID source in GameDataManager.Instance.m_worldInstanceData.ActiveWorldData.m_spawnPools)
            {
                ISpawnPool pool = source as ISpawnPool;
                if (pool != null && ((IUIDSource)pool).ID == poolId)
                {
                    return pool;
                }
            }
            return AssetManager.GetAssetWithUID<ScriptableObjectWithGUID>(poolId) as ISpawnPool;
        }
        [Restores("Core.Spawning.NPCJoinRequest", "CanComplete")]
        public static bool CanComplete(NPCJoinRequest self, int playerId, int ownerId, Core.Calendar.CalendarTime time)
        {
            NPCJoinRequest.Request worldOverride = GameDataManager.Instance.m_worldInstanceData.ActiveWorldData.m_overrideJoinRequest;
            if (worldOverride != null)
            {
                return GameDataManager.Instance.m_worldInstanceData.ActiveWorldData.m_overrideJoinRequest.CanMeetRequest(playerId, ownerId, time);
            }
            if (self.Requests != null)
            {
                foreach (NPCJoinRequest.Request request in self.Requests)
                {
                    if (!request.CanMeetRequest(playerId, ownerId, time))
                    {
                        return false;
                    }
                }
            }
            return true;
        }
    }
}
