using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Permissions;
using Core.Actors.Types;
using Core.Assets;
using Core.GameData;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.Saving;
using Core.Serialization;
using Core.Sim;
using Core.States;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredColdTownLoadCodex
    {
        [Restores("Core.Actors.Types.PlayerActorType", "Core.Story.IStoryOwner.get_SOSourceId")]
        public static UID PlayerStoryOwnerId(PlayerActorType self)
        {
            return self.GUID;
        }

        [Restores("Core.States.GameState_Run_In", "LoadGame")]
        public static void LoadGame(GameState_Run_In self, LoadSaveManager.SlotRef slot, byte[] bytes)
        {
            self.m_isNewGame = false;
            var metadata = SingletonManager<LoadSaveManager>.Instance.GetSaveMeta(slot);
            var world = AssetManager.GetAssetWithUID<WorldData>(metadata.WorldDataGUID);
            var mode = GameState_Run_In.GetActiveGameMode();
            if (GameModeData.Instance.__f_m_activeWorldData(mode) != world)
            {
                mode.SetMode(world);
            }
            RuntimeManager.__bf_LoadingWorld(SingletonManager<RuntimeManager>.Instance) = world;
            SingletonManager<SimManager>.Instance.Init(world.m_simConfig);
            SingletonManager<GameDataManager>.Instance.SetWorldData(world);
            world.Init(false, GameModeData.ExpectedPrimaryLevel);
            var version = SingletonManager<RuntimeManager>.Instance.LoadData(bytes);
            RepairOperations.TryRepairOperations(world, version);
            if (world != GameModeData.Instance.__f_m_activeWorldData(SingletonManager<GameDataManager>.Instance.m_worldInstanceData))
            {
                Singleton<SerializationManager>.Instance.OnFinishLoad();
                throw new Exception(string.Format(
                    "World mismatch.  Meta was saved with {0}, GameDataManager was saved with {1}",
                    world, SingletonManager<GameDataManager>.Instance.ActiveWorldData));
            }
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(1, out Actor player);
            if (player == null)
            {
                throw new Exception("Unable to find player actor.  Oh dear");
            }
            SingletonManager<PlayerManager>.Instance.TryAssignPrimaryPlayer();
            PositionModule.Components.TryGet(player.Id, out PositionModule.Component position);
            self.OnSetupComplete(position.Level, world, false);
            Singleton<SerializationManager>.Instance.Clear();
        }

        [Restores("Core.Serialization.RepairOperations", "TryRepairOperations")]
        public static void TryRepairOperations(WorldData world, SerializationVersion.MasterVersion version)
        {
            int savedVersion = (int)version;
            if (savedVersion < 19)
            {
                RepairOperations.EA_V6_RepairKeyItems(world);
            }
            if (savedVersion < 20)
            {
                RepairOperations.EA_V7_RepairFishWorkers();
            }
            if (savedVersion == 20)
            {
                RepairOperations.EA_V8_RepairFishWorkersAgain();
            }
            RepairOperations.RepairAgentPermissions();
            if (savedVersion < 32)
            {
                RepairOperations.EA_M1_ZoneCustomisation_FixTransitions(world);
                RepairOperations.EA_M1_ZoneCustomisation_MoveTimeclocks(world);
                RepairOperations.EA_M1_RepairStuckTools();
                RepairOperations.EA_M1_FixCourierSpeeds();
            }
            else if (savedVersion < 33)
            {
                RepairOperations.EA_M1_RepairStuckTools();
                RepairOperations.EA_M1_FixCourierSpeeds();
            }
            else if (savedVersion < 35)
            {
                RepairOperations.EA_M1_FixCourierSpeeds();
            }
            if (savedVersion < 39)
            {
                RepairOperations.EA_M1_RepairStuckVehicles();
            }
            RepairOperations.RepairBrokenForage_Always();
            RepairOperations.RepairWorkerTools_Always();
            if (savedVersion < 73)
            {
                RepairOperations.V1_Rotation_FixLighthouseEtc();
            }
            RepairOperations.RepairVehicleDriverMismatch();
            RepairOperations.RepairImproperVehicleDetach();
            RepairOperations.DropToolIfNoMap(SingletonManager<AssetManager>.Instance.GetAssetWithName<ToolActorType>("ActorType_Tool_Drill", false));
            RepairOperations.DropToolIfNoMap(SingletonManager<AssetManager>.Instance.GetAssetWithName<ToolActorType>("ActorType_Tool_Evictor", false));
            RepairOperations.RepairHeldItems();
        }

        [Restores("Core.Serialization.RepairOperations", "RepairAgentPermissions")]
        public static void RepairAgentPermissions()
        {
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actorIds))
            {
                var collection = PermissionsModule.Component.Components;
                if (collection == null || ComponentCollection<PermissionsModule.Component>.__f_s_actorIdToComponent() == null)
                {
                    throw new NullReferenceException();
                }
                collection.GetActors(actorIds);
                foreach (int actorId in actorIds)
                {
                    var current = PermissionsModule.Component.Components;
                    if (current == null || ComponentCollection<PermissionsModule.Component>.__f_s_actorIdToComponent() == null)
                    {
                        throw new NullReferenceException();
                    }
                    if (!current.TryGet(actorId, out PermissionsModule.Component permissions) || permissions.AssignedPermissions == null)
                    {
                        continue;
                    }
                    int maximumAttempts = permissions.AssignedPermissions.Count;
                    bool removed = true;
                    for (int attempt = 0; removed && attempt < maximumAttempts; attempt++)
                    {
                        removed = false;
                        foreach (var assignment in permissions.AssignedPermissions)
                        {
                            foreach (int ownerId in assignment.Value)
                            {
                                var owners = OwnerModule.Components;
                                if (owners == null || ComponentCollection<OwnerModule.Component>.__f_s_actorIdToComponent() == null)
                                {
                                    throw new NullReferenceException();
                                }
                                if (!owners.TryGet(ownerId, out OwnerModule.Component owner) || !owner.TryGetSlotForActor(actorId, out int slotId))
                                {
                                    continue;
                                }
                                foreach (var slot in owner.Source.AssignableSlots)
                                {
                                    if (slot.GUID != slotId)
                                    {
                                        continue;
                                    }
                                    var category = slot.Definition.Value.Category;
                                    removed = category && category.MaxAssignedPerActor > 0 &&
                                        permissions.GetPermissionsWithCategory(category) > category.MaxAssignedPerActor;
                                    break;
                                }
                                if (removed)
                                {
                                    Debug.LogException(new Exception(string.Format(
                                        "Agent had too many jobs, remove agent: {0} from owner:{1}", actorId, owner.ActorId)));
                                    owner.RemoveActorFromSlot(actorId);
                                    break;
                                }
                            }
                            if (removed)
                            {
                                break;
                            }
                        }
                    }
                }
            }
        }
    }
}
