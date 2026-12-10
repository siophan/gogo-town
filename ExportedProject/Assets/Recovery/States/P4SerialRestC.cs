using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Actors.Permissions;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Assets;
using Core.Calendar.Agenda.Events;
using Core.Data;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.Grids;
using Core.KeyItems;
using Core.Level;
using Core.Managers;
using Core.Networking;
using Core.Player;
using Core.Serialization;
using Core.Sim.Systems.Agenda;
using Core.Story;
using Core.Story.Elements;
using Core.Story.Elements.Triggers;
using Core.ToolActions;
using Core.Tools.Extensions;
using Core.Types;
using Core.Utils;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States
{
    // Core.Serialization.RepairOperations: the save-repair passes that were still placeholders.
    public static class P4SerialRestC
    {
        const string RO = "Core.Serialization.RepairOperations";

        // ================================================================ entry points

        [Restores(RO, "DoGameDataRepair")]
        public static void DoGameDataRepair(int a_readVersion)
        {
            if (a_readVersion < 69)
                RepairOperations.EA_Networking_RemoveCoinWallet();
        }

        [Restores(RO, "PreStartOperations")]
        public static void PreStartOperations()
        {
            RepairOperations.HookUpZoneActors();
        }

        [Restores(RO, "PostStartOperations")]
        public static void PostStartOperations()
        {
            if (SerializationManager.__f_m_serializerReadVersion(Singleton<SerializationManager>.Instance) < 103)
                RepairOperations.TryRepairTutorial();
        }

        [Restores(RO, "TryRepairTutorial")]
        public static void TryRepairTutorial()
        {
            Debug.Log("ATTEMPT TUTORIAL REPAIR");
            if (!NetworkState.IsHostMachine)
                return;
            Story story = AssetManager.GetAssetWithName<Story>("Story_GGT_V1");
            if (!story)
                return;
            if (SingletonManager<StoryManager>.Instance.IsComplete(story, null, -1))
                return;
            StoryManager storyManager = SingletonManager<StoryManager>.Instance;
            PlayerActorType owner = SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayer.ActorType as PlayerActorType;
            if (!storyManager.TryGetStoryExecutor(story, owner, 1, out StoryExecutor executor))
                return;
            StoryElementBase first = story.GetElement(UID.CreateFromUnityGUID("44fcc61f09b8e00b2433813a9dc58aab"));
            if (first == null)
                return;
            if (executor.GetState(first) != StoryExecutor.EState.Active)
                return;
            StoryElementBase second = story.GetElement(UID.CreateFromUnityGUID("4b469e111892e9e8607c54202f859faa"));
            if (second == null)
                return;
            if (executor.GetState(second) != StoryExecutor.EState.Complete)
                return;
            AgendaSystem_Host agenda = IAgendaSystem.Get as AgendaSystem_Host;
            if (agenda == null)
                return;
            if (agenda.AgendaList.Count != 0)
                return;
            if (agenda.ActiveCount != 0)
                return;
            StoryElement_Trigger_Spawn spawn = second as StoryElement_Trigger_Spawn;
            if (spawn == null)
                return;
            Debug.Log("Ok, Forcing a Spawn");
            AgendaSystem_Host host = IAgendaSystem.Get as AgendaSystem_Host;
            if (host == null)
                return;
            AgendaEvent_Spawn spawnEvent = StoryElement_Trigger_Spawn.__f_m_spawnEvent(spawn);
            if (!StoryElement_Trigger_Spawn.__f_m_immediately(spawn))
                host.AddEventToNextAvailableTime(spawnEvent, default(IntRange));
            else
                host.AddEventImmediately(spawnEvent);
        }

        // ================================================================ V1 rotation

        [Restores(RO, "V1_Rotation_FixLighthouseEtc")]
        public static void V1_Rotation_FixLighthouseEtc()
        {
            RepairOperations.FixRotatedPosition("ActorType_Building_POI_Conservatory", 0, 0, 0, 0, 0, 0);
            RepairOperations.FixRotatedPosition("ActorType_Building_POI_HotSpring", 0, 0, 0, 0, 0, 0);
            RepairOperations.FixRotatedPosition("ActorType_Building_POI_LightHouse", -1, 0, -1, 0, -1, 1);
            RepairOperations.FixRotatedPosition("ActorType_Building_POI_Stadium", 1, -2, -1, 0, 1, -1);
            RepairOperations.FixRotatedPosition("ActorType_Prop_Fairy_StumpFountain", 0, 0, 0, 0, 0, 0);
            RepairOperations.FixRotatedPosition("ActorType_Prop_Fountain_01", 0, 0, 0, 0, 0, 0);
            RepairOperations.FixRotatedPosition("ActorType_Prop_Metro_Fountain", 0, 0, 0, 0, 0, 0);
            RepairOperations.FixRotatedPosition("ActorType_Prop_Statue_02", 0, 0, 0, 0, 0, 0);
        }

        [Restores(RO, "FixRotatedPosition")]
        public static void FixRotatedPosition(string a_actorName, int a_extra90X, int a_extra90Z, int a_extra180X, int a_extra180Z, int a_extra270X, int a_extra270Z)
        {
            PropActorType type = SingletonManager<AssetManager>.Instance.GetAssetWithName<PropActorType>(a_actorName, false);
            if (!type)
                return;
            if (!SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(type, out HashSet<int> actors))
                return;
            foreach (int actorId in actors)
            {
                if (!FootprintModule.Component.Components.TryGet(actorId, out FootprintModule.Component footprint))
                    continue;
                if (footprint.LocalRotation == 0)
                    continue;
                RectInt bounds = FootprintModule.GetBounds(footprint.Footprint, true);
                int width = bounds.width;
                int height = bounds.height;
                int rotation = footprint.LocalRotation % 360;
                if (rotation < 0)
                    rotation += 360;
                PositionModule.Component position = PositionModule.Component.Components.Get(actorId);
                LevelPosition levelPosition = PositionModule.Component.__f_m_levelPosition(ref position);
                Vector3 world = levelPosition.WorldPosition;
                if (rotation == 90)
                {
                    world.x += a_extra90X;
                    world.z += height - 1 + a_extra90Z;
                }
                else if (rotation == 180)
                {
                    world.x += a_extra180X - 1 + width;
                    world.z += height - 1 + a_extra180Z;
                }
                else if (rotation == 270)
                {
                    world.x += width - 1 + a_extra270X;
                    world.z += a_extra270Z;
                }
                PositionModule.Component.SetPosition(actorId, new LevelPosition(world, levelPosition.Level), true, false, false);
            }
        }

        // ================================================================ EA repairs

        [Restores(RO, "EA_M1_RepairStuckVehicles")]
        public static void EA_M1_RepairStuckVehicles()
        {
            using (ThreadSafeListPool<int>.Get(out List<int> actors))
            {
                VehicleModule.Component.Components.GetActors(actors);
                foreach (int actorId in actors)
                {
                    if (!VehicleModule.Component.Components.TryGet(actorId, out VehicleModule.Component vehicle))
                        continue;
                    if (vehicle.GarageId <= 0)
                        continue;
                    // The native code compares the garage's reserved vehicle id with the vehicle's GarageId (not its actor id).
                    if (GarageModule.Component.Components.TryGet(vehicle.GarageId, out GarageModule.Component garage)
                        && garage.ReservedVehicleActorId == vehicle.GarageId)
                        continue;
                    vehicle.GarageId = 0;
                    vehicle.Commit(true);
                }
            }
        }

        [Restores(RO, "EA_V6_RepairKeyItems")]
        public static void EA_V6_RepairKeyItems(WorldData a_data)
        {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData<GameData_Inventory_KeyItem>(out GameData_Inventory_KeyItem inventory))
                return;
            List<UID> oilCans = new List<UID>();
            List<UID> canopicJars = new List<UID>();
            List<UID> redBalloons = new List<UID>();
            foreach (KeyValuePair<LevelData.Level, GridManager.Grid> grid in SingletonManager<GridManager>.Instance.m_grids)
            {
                LevelData level = SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(grid.Key.LevelIndex, null);
                if (!level)
                    continue;
                foreach (LevelData.ActorData actorData in level.m_actorData)
                {
                    if (actorData == null)
                        continue;
                    if (!actorData.ActorType)
                        continue;
                    string name = actorData.ActorType.name;
                    if (name == "ActorType_Prop_OilCan")
                        oilCans.Add(actorData.InstanceUID);
                    else if (name == "ActorType_Prop_CanopicJar")
                        canopicJars.Add(actorData.InstanceUID);
                    else if (name == "ActorType_Prop_Sewer_RedBalloon")
                        redBalloons.Add(actorData.InstanceUID);
                }
            }
            RepairOperations.UpdateKeyItemTallies("KeyItem_OilCan", oilCans, inventory);
            RepairOperations.UpdateKeyItemTallies("KeyItem_CanopicJar", canopicJars, inventory);
            RepairOperations.UpdateKeyItemTallies("KeyItem_RedBalloon", redBalloons, inventory);
        }

        [Restores(RO, "UpdateKeyItemTallies")]
        public static void UpdateKeyItemTallies(string a_keyItemName, List<UID> a_actorIds, GameData_Inventory_KeyItem a_data)
        {
            KeyItem keyItem = SingletonManager<AssetManager>.Instance.GetAssetWithName<KeyItem>(a_keyItemName, false);
            if (!keyItem)
                return;
            int destroyed = RepairOperations.GetDestroyedCount(a_actorIds);
            if (a_data.GetCount(keyItem.GUID) != destroyed)
                a_data.SetSerializedValue(keyItem, destroyed); // approx: the native code has SetSerializedValue inlined here
        }

        [Restores(RO, "GetDestroyedCount")]
        public static int GetDestroyedCount(List<UID> a_uids)
        {
            int count = 0;
            foreach (UID uid in a_uids)
            {
                if (SingletonManager<ActorManager>.Instance.m_deletedSourceActors.Contains(uid))
                    count++;
            }
            return count;
        }

        [Restores(RO, "EA_V7_RepairFishWorkers")]
        public static void EA_V7_RepairFishWorkers()
        {
            using (ThreadSafeListPool<int>.Get(out List<int> actors))
            {
                NPCDefinitionModule.Component.Components.GetActors(actors);
                ActionMap bobberMap = SingletonManager<AssetManager>.Instance.GetAssetWithName<ActionMap>("ActionMap_FishingRodBobber", false);
                if (!bobberMap)
                    return;
                ActionMap rodMap = SingletonManager<AssetManager>.Instance.GetAssetWithName<ActionMap>("ActionMap_FishingRod", false);
                if (!rodMap)
                    return;
                ActorSchedule fisher = SingletonManager<AssetManager>.Instance.GetAssetWithName<ActorSchedule>("ActorSchedule_NPC_Job_Fisher", false);
                if (!fisher)
                    return;
                ToolActorType rodType = SingletonManager<AssetManager>.Instance.GetAssetWithName<ToolActorType>("ActorType_Tool_FishingRod", false);
                if (!rodType)
                    return;
                foreach (int actorId in actors)
                {
                    if (!ActionMapModule.Component.Components.TryGet(actorId, out ActionMapModule.Component actionMaps))
                        continue;
                    if (ToolUtils.IsHoldingTool(actorId, rodType, out int _))
                        continue;
                    bool changed = false;
                    if (ActionMapModule.Component.__f_m_activeActionMapInfo(ref actionMaps).Map == bobberMap
                        && !ActorSchedule.Component.HasSchedule(actorId, fisher))
                    {
                        actionMaps.PopMap(bobberMap);
                        changed = true;
                    }
                    if (ActionMapModule.Component.__f_m_activeActionMapInfo(ref actionMaps).Map == rodMap
                        && !ActorSchedule.Component.HasSchedule(actorId, fisher))
                    {
                        actionMaps.PopMap(rodMap);
                        changed = true;
                    }
                    if (!changed)
                        continue;
                    actionMaps.SetActiveAsPending(); // approx: the native code has SetActiveAsPending inlined here
                    actionMaps.Commit(true);
                }
            }
        }

        [Restores(RO, "EA_V8_RepairFishWorkersAgain")]
        public static void EA_V8_RepairFishWorkersAgain()
        {
            using (ThreadSafeListPool<int>.Get(out List<int> tools))
            {
                ToolModule.Component.Components.GetActors(tools);
                using (ThreadSafeListPool<int>.Get(out List<int> interactors))
                {
                    ToolInteractorModule.Component.Components.GetActors(interactors);
                    ToolActorType rodType = SingletonManager<AssetManager>.Instance.GetAssetWithName<ToolActorType>("ActorType_Tool_FishingRod", false);
                    if (!rodType)
                        return;
                    ActionMap bobberMap = SingletonManager<AssetManager>.Instance.GetAssetWithName<ActionMap>("ActionMap_FishingRodBobber", false);
                    if (!bobberMap)
                        return;
                    ActionMap rodMap = SingletonManager<AssetManager>.Instance.GetAssetWithName<ActionMap>("ActionMap_FishingRod", false);
                    if (!rodMap)
                        return;
                    foreach (int actorId in interactors)
                    {
                        if (!ActionMapModule.Component.Components.TryGet(actorId, out ActionMapModule.Component actionMaps))
                            continue;
                        if (!ToolUtils.IsHoldingTool(actorId, rodType, out int toolId))
                            continue;
                        if (actionMaps.HasMap(rodMap, toolId))
                            continue;
                        if (actionMaps.HasMap(bobberMap, toolId))
                            continue;
                        RepairOperations.DropTool(actorId, toolId);
                    }
                    foreach (int toolId in tools)
                    {
                        if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(toolId, out Actor toolActor))
                            continue;
                        if (!(toolActor.ActorType == rodType))
                            continue;
                        ToolModule.Component tool = ToolModule.Component.Components.Get(toolId);
                        int interactorId = tool.InteractorId;
                        if (interactorId <= 0)
                            continue;
                        if (ToolInteractorModule.Component.Components.TryGet(interactorId, out ToolInteractorModule.Component interactor)
                            && interactor.ToolActorId == toolId)
                            continue;
                        RepairOperations.DropTool(toolId);
                    }
                }
            }
        }

        [Restores(RO, "EA_M1_ZoneCustomisation_FixTransitions")]
        public static void EA_M1_ZoneCustomisation_FixTransitions(WorldData a_data)
        {
            using (ThreadSafeListPool<int>.Get(out List<int> actors))
            {
                TransitionModule.Component.Components.GetActors(actors);
                foreach (int actorId in actors)
                {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor))
                        continue;
                    if (!SingletonManager<GridManager>.Instance.TryGetCellForActor(actorId, out GridCell cell))
                        continue;
                    foreach (int otherId in cell.Actors)
                    {
                        if (otherId == actorId)
                            continue;
                        if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(otherId, out Actor other))
                            continue;
                        PropActorType prop = other.ActorType as PropActorType;
                        if (prop == null)
                            continue;
                        if (!actor.ActorType.HasSubActor(prop))
                            continue;
                        if (Actor.IsChildOf(otherId, actorId))
                            continue;
                        Actor.AddChild(actorId, otherId, false, true, true);
                    }
                }
            }
        }

        [Restores(RO, "EA_M1_ZoneCustomisation_MoveTimeclocks")]
        public static void EA_M1_ZoneCustomisation_MoveTimeclocks(WorldData a_data)
        {
            List<PropActorType> managements = new List<PropActorType>();
            List<PropActorType> signs = new List<PropActorType>();
            managements.Add(SingletonManager<AssetManager>.Instance.GetAssetWithName<PropActorType>("ActorType_Prop_ZoneManagement_Farm", false));
            signs.Add(SingletonManager<AssetManager>.Instance.GetAssetWithName<PropActorType>("ActorType_Prop_ZoneSign_Farm", false));
            managements.Add(SingletonManager<AssetManager>.Instance.GetAssetWithName<PropActorType>("ActorType_Prop_ZoneManagement_Fishing", false));
            signs.Add(SingletonManager<AssetManager>.Instance.GetAssetWithName<PropActorType>("ActorType_Prop_ZoneSign_Fishing", false));
            managements.Add(SingletonManager<AssetManager>.Instance.GetAssetWithName<PropActorType>("ActorType_Prop_ZoneManagement_Forest", false));
            signs.Add(SingletonManager<AssetManager>.Instance.GetAssetWithName<PropActorType>("ActorType_Prop_ZoneSign_Forestry", false));
            managements.Add(SingletonManager<AssetManager>.Instance.GetAssetWithName<PropActorType>("ActorType_Prop_ZoneManagement_Mine", false));
            signs.Add(SingletonManager<AssetManager>.Instance.GetAssetWithName<PropActorType>("ActorType_Prop_ZoneSign_Mining", false));
            LevelData primaryLevel = SingletonManager<GameDataManager>.Instance.m_worldInstanceData.PrimaryLevelData;
            for (int i = 0; i < managements.Count; i++)
            {
                PropActorType management = managements[i];
                if (!SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(management, out HashSet<int> clocks))
                    continue;
                if (clocks.Count >= 2)
                {
                    Debug.LogException(new Exception(string.Format("Oh man, not sure what to do - we have {0} {1}", clocks.Count, management)));
                    continue;
                }
                foreach (int clockId in clocks)
                {
                    PositionModule.Component clockPosition = PositionModule.Component.Components.Get(clockId);
                    if (PositionModule.Component.__f_m_levelPosition(ref clockPosition).Level.LevelIndex == primaryLevel.LevelIndex)
                        continue;
                    if (!SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(signs[i], out HashSet<int> signActors))
                    {
                        Debug.LogException(new Exception(string.Format("Oh man, can't find {0}", signs[i])));
                        continue;
                    }
                    int signId = signActors.First();
                    PositionModule.Component signPosition = PositionModule.Component.Components.Get(signId);
                    PositionModule.Component.SetPosition(clockId, PositionModule.Component.__f_m_levelPosition(ref signPosition), true, false, false);
                }
            }
        }

        [Restores(RO, "EA_M1_FixCourierSpeeds")]
        public static void EA_M1_FixCourierSpeeds()
        {
            using (ThreadSafeListPool<int>.Get(out List<int> actors))
            {
                ActorSchedule.Component.Components.GetActors(actors);
                foreach (int actorId in actors)
                {
                    if (!ActorSchedule.Component.Components.TryGet(actorId, out ActorSchedule.Component schedule))
                        continue;
                    if (schedule.SpeedBoostHandle == 0)
                        continue;
                    if (!MoveableModule.Component.Components.TryGet(actorId, out MoveableModule.Component moveable))
                        continue;
                    moveable.RemoveSpeedMultiplier(schedule.SpeedBoostHandle);
                    moveable.Commit(true);
                    schedule.SpeedBoostHandle = 0;
                    schedule.Commit(true);
                }
            }
        }

        [Restores(RO, "EA_M1_RepairStuckTools")]
        public static void EA_M1_RepairStuckTools()
        {
            foreach (int actorId in SingletonManager<PlayerManager>.Instance.ActiveActorIds)
            {
                if (!ToolInteractorModule.Component.Components.TryGet(actorId, out ToolInteractorModule.Component interactor))
                    continue;
                if (!ActionMapModule.Component.Components.TryGet(actorId, out ActionMapModule.Component actionMaps))
                    continue;
                if (!actionMaps.Activated)
                    continue;
                if (interactor.ToolActorId > 0
                    && ToolModule.Component.Components.TryGet(interactor.ToolActorId, out ToolModule.Component tool)
                    && tool.State == ToolModule.ToolState.INTERACTING)
                    continue;
                actionMaps.Activated = false;
                actionMaps.Commit(true);
            }
        }

        [Restores(RO, "RepairDrills")]
        public static void RepairDrills()
        {
            RepairOperations.DropToolIfNoMap(SingletonManager<AssetManager>.Instance.GetAssetWithName<ToolActorType>("ActorType_Tool_Drill", false));
            RepairOperations.DropToolIfNoMap(SingletonManager<AssetManager>.Instance.GetAssetWithName<ToolActorType>("ActorType_Tool_Evictor", false));
        }

        [Restores(RO, "EA_Networking_RemoveCoinWallet")]
        public static void EA_Networking_RemoveCoinWallet()
        {
            WalletModule.Component wallet = WalletModule.Component.Components.Get(1);
            if (!SingletonManager<GameDataManager>.Instance.TryGetData<GameData_Coins>(out GameData_Coins coins))
                return;
            GameData_Currency.__f_m_amount(coins) = WalletModule.Component.__f_m_count(ref wallet);
            WalletModule.Component.Components.Remove(1, false);
            WalletModule.Component.Components.Remove(2, false);
            WalletModule.Component.Components.Remove(3, false);
            WalletModule.Component.Components.Remove(4, false);
        }

        [Restores(RO, "RepairOwnership")]
        public static void RepairOwnership(int a_id)
        {
            HashSet<int> owners = new HashSet<int>();
            OwnerModule.Component.Components.GetActors(owners);
            foreach (int ownerId in owners)
            {
                OwnerModule.Component owner = OwnerModule.Component.Components.Get(ownerId);
                foreach (KeyValuePair<int, int> slot in OwnerModule.Component.__f_m_managedSlots(ref owner))
                {
                    if (slot.Value != a_id)
                        continue;
                    owner.TryGetPermissionForGUID(slot.Key, out PermissionsDef permission);
                    PermissionsModule.Component permissions = PermissionsModule.Component.Components.Get(a_id);
                    if (permissions.AssignedPermissions == null)
                        permissions.AssignedPermissions = new Dictionary<PermissionsDef, HashSet<int>>();
                    permissions.AssignedPermissions.CreateAndAdd(permission, ownerId);
                    permissions.Commit(true);
                    ActorSchedule injected = owner.Source.GetInjectedSchedule(slot.Key);
                    if (injected)
                        ActorSchedule.Component.InjectSchedule(a_id, injected, false);
                    OwnerScheduleModule.ProcessSchedulesFromChildren(true, ownerId, -1);
                    if (permission.AppliedComponents == null || permission.AppliedComponents.Length == 0)
                        continue;
                    TypeRef[] applied = permission.AppliedComponents;
                    for (int i = 0; i < applied.Length; i++)
                    {
                        TypeRef typeRef = applied[i];
                        try
                        {
                            IActorComponent component = Activator.CreateInstance(typeRef.Type) as IActorComponent;
                            if (component != null)
                                component.Add(a_id, false);
                        }
                        catch (Exception exception)
                        {
                            Log.Error((object)string.Format("Unable to add component '{0}' to actor:\n{1}", typeRef.Type, exception), null);
                        }
                    }
                }
            }
        }
    }
}
