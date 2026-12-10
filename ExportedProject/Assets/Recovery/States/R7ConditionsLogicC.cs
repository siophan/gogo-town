using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Actors.Permissions;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Common;
using Core.Conditions;
using Core.Conditions.Common;
using Core.Conditions.Logic;
using Core.Data;
using Core.GameData.Data;
using Core.Grids;
using Core.Managers;
using Core.NPC;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using State = Core.Conditions.ConditionElement.StateData;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/Condition_<Name>.txt for each condition below (Core.Conditions.Logic / .Common).
    public static class R7ConditionsLogicC
    {
        const string L = "Core.Conditions.Logic.";
        const string C = "Core.Conditions.Common.";

        // ---- HasSpawnHub
        [Restores(C + "Condition_HasSpawnHub", "EvaluateInternal")]
        public static bool HasSpawnHub_Eval(Condition_HasSpawnHub self, State a_stateData)
        {
            using (ThreadSafeListPool<int>.Get(out List<int> hubs))
            {
                SpawnHubModule.Component.Components.GetActors(hubs);
                foreach (int id in hubs)
                {
                    if (SingletonManager<ActorManager>.Instance.GetActorType(id) == Condition_HasSpawnHub.__f_m_actorType(self))
                        return true;
                }
            }
            return false;
        }

        [Restores(C + "Condition_HasSpawnHub", ".ctor")]
        public static void HasSpawnHub_Ctor(Condition_HasSpawnHub self) { }

        // ---- HasToolPermissions
        [Restores(C + "Condition_HasToolPermissions", "EvaluateInternal")]
        public static bool HasToolPermissions_Eval(Condition_HasToolPermissions self, State a_stateData)
        {
            if (!ToolInteractorModule.Component.Components.TryGet(a_stateData.Agent, out ToolInteractorModule.Component interactorC))
                return false;
            if (!(SingletonManager<ActorManager>.Instance.GetActorType(a_stateData.Owner) is ToolActorType tool))
                return false;
            return interactorC.HasToolPermission(tool);
        }

        [Restores(C + "Condition_HasToolPermissions", ".ctor")]
        public static void HasToolPermissions_Ctor(Condition_HasToolPermissions self) { }

        // ---- HasTownieWithSchedule
        [Restores(L + "Condition_HasTownieWithSchedule", "EvaluateInternal")]
        public static bool HasTownieWithSchedule_Eval(Condition_HasTownieWithSchedule self, State a_stateData)
        {
            using (ThreadSafeListPool<int>.Get(out List<int> actors))
            {
                ActorSchedule.Component.Components.GetActors(actors);
                foreach (int id in actors)
                {
                    if (!ActorSchedule.Component.Components.TryGet(id, out ActorSchedule.Component scheduleC))
                        continue;
                    // ActorSchedule.Component.UniqueSchedules, inlined natively.
                    if (ActorSchedule.Component.__f_m_uniqueSchedules(ref scheduleC) == null)
                        scheduleC.RefreshUniqueSchedules();
                    if (ActorSchedule.Component.__f_m_uniqueSchedules(ref scheduleC).Contains(self.Schedule))
                        return true;
                }
            }
            return false;
        }

        [Restores(L + "Condition_HasTownieWithSchedule", ".ctor")]
        public static void HasTownieWithSchedule_Ctor(Condition_HasTownieWithSchedule self) { }

        // ---- HasTownies
        [Restores(C + "Condition_HasTownies", "EvaluateInternal")]
        public static bool HasTownies_Eval(Condition_HasTownies self, State a_stateData)
        {
            NPCDefSO[] townies = self.Townies;
            for (int i = 0; i < townies.Length; i++)
            {
                if (!NPCUtils.HasJoinedTown(townies[i], out int _))
                    return false;
            }
            return true;
        }

        [Restores(C + "Condition_HasTownies", ".ctor")]
        public static void HasTownies_Ctor(Condition_HasTownies self) { }

        // ---- IsActionMap
        [Restores(L + "Condition_IsActionMap", "EvaluateInternal")]
        public static bool IsActionMap_Eval(Condition_IsActionMap self, int a_target, State a_stateData)
        {
            ActionMapModule.Component mapC = ActionMapModule.Component.Components.Get(a_target);
            if (ActionMapModule.Component.__f_m_activeActionMapInfo(ref mapC).Map == self.ActionMap)
                return true;
            List<ActionMapModule.Component.ActionMapInfo> infos = ActionMapModule.Component.__f_m_actionMapInfo(ref mapC);
            for (int i = infos.Count - 1; i >= 0; i--)
            {
                ActionMap map = infos[i].Map;
                if (map == self.ActionMap)
                    return true;
                if (!self.ActionMapsToIgnore.Contains(map))
                    return false;
            }
            return false;
        }

        [Restores(L + "Condition_IsActionMap", ".ctor")]
        public static void IsActionMap_Ctor(Condition_IsActionMap self) { }

        // ---- IsActiveActor
        [Restores(L + "Condition_IsActiveActor", "EvaluateInternal")]
        public static bool IsActiveActor_EvalState(Condition_IsActiveActor self, State a_stateData)
        {
            if (!ActionsModule.Component.Components.TryGet(a_stateData.Owner, out ActionsModule.Component actionsC))
                return false;
            int target = self.GetTarget(a_stateData);
            return actionsC.Map.IsActivelyUsedBy(target);
        }

        [Restores(L + "Condition_IsActiveActor", "EvaluateInternal")]
        public static bool IsActiveActor_EvalTarget(Condition_IsActiveActor self, int a_target, State a_stateData) =>
            throw new NotImplementedException();

        [Restores(L + "Condition_IsActiveActor", ".ctor")]
        public static void IsActiveActor_Ctor(Condition_IsActiveActor self) { }

        // ---- IsChildOf
        [Restores(L + "Condition_IsChildOf", "EvaluateInternal")]
        public static bool IsChildOf_EvalState(Condition_IsChildOf self, State a_stateData)
        {
            int target = self.GetTarget(a_stateData);
            int parent = target == a_stateData.Agent ? a_stateData.Owner : a_stateData.Agent;
            return Actor.IsChildOf(target, parent);
        }

        [Restores(L + "Condition_IsChildOf", "EvaluateInternal")]
        public static bool IsChildOf_EvalTarget(Condition_IsChildOf self, int a_target, State a_stateData) =>
            throw new NotImplementedException();

        [Restores(L + "Condition_IsChildOf", ".ctor")]
        public static void IsChildOf_Ctor(Condition_IsChildOf self) { }

        // ---- IsClean / IsCleanedWhileStinky / IsStinky
        [Restores(L + "Condition_IsClean", "EvaluateInternal")]
        public static bool IsClean_Eval(Condition_IsClean self, int a_target, State a_stateData)
        {
            if (!StinkReceiverModule.Component.Components.TryGet(a_target, out StinkReceiverModule.Component stinkC))
                return false;
            if (stinkC.CleanState == StinkReceiverModule.Component.ECleanState.Clean)
                return true;
            return stinkC.CleanState == StinkReceiverModule.Component.ECleanState.PendingClean;
        }

        [Restores(L + "Condition_IsClean", ".ctor")]
        public static void IsClean_Ctor(Condition_IsClean self) { }

        [Restores(L + "Condition_IsCleanedWhileStinky", "EvaluateInternal")]
        public static bool IsCleanedWhileStinky_Eval(Condition_IsCleanedWhileStinky self, int a_target, State a_stateData)
        {
            if (!StinkReceiverModule.Component.Components.TryGet(a_target, out StinkReceiverModule.Component stinkC))
                return false;
            // IsCleaned (PendingClean or Clean), inlined natively.
            if ((uint)(stinkC.CleanState - StinkReceiverModule.Component.ECleanState.PendingClean) > 1u)
                return false;
            return StinkReceiverModule.Component.__f_m_stinkAmount(ref stinkC) > 0;
        }

        [Restores(L + "Condition_IsCleanedWhileStinky", ".ctor")]
        public static void IsCleanedWhileStinky_Ctor(Condition_IsCleanedWhileStinky self) { }

        [Restores(L + "Condition_IsStinky", "EvaluateInternal")]
        public static bool IsStinky_Eval(Condition_IsStinky self, int a_target, State a_stateData)
        {
            if (!StinkReceiverModule.Component.Components.TryGet(a_target, out StinkReceiverModule.Component stinkC))
                return false;
            if ((uint)(stinkC.CleanState - StinkReceiverModule.Component.ECleanState.PendingClean) <= 1u)
                return false;
            int threshold = self.UseCustomStinkThreshold ? self.CustomStinkThreshold : 0;
            int value;
            if (self.UseRawValue)
            {
                value = StinkReceiverModule.Component.__f_m_stinkAmount(ref stinkC);
            }
            else
            {
                // TotalStinkAmount, inlined natively.
                value = 0;
                if (stinkC.CleanState == StinkReceiverModule.Component.ECleanState.RequiresClean
                    || stinkC.CleanState == StinkReceiverModule.Component.ECleanState.None)
                {
                    int stink = StinkReceiverModule.Component.__f_m_stinkAmount(ref stinkC);
                    value = StinkReceiverModule.Component.__f_m_minStinkAmount(ref stinkC);
                    if (value <= stink)
                        value = stink;
                }
            }
            return value > threshold;
        }

        [Restores(L + "Condition_IsStinky", ".ctor")]
        public static void IsStinky_Ctor(Condition_IsStinky self) { }

        // ---- IsDriving
        [Restores(L + "Condition_IsDriving", "EvaluateInternal")]
        public static bool IsDriving_Eval(Condition_IsDriving self, int a_target, State a_stateData)
        {
            if (!VehicleDriverModule.Component.Components.TryGet(a_target, out VehicleDriverModule.Component driverC))
                return false;
            return VehicleDriverModule.Component.__f_m_isDriving(ref driverC);
        }

        [Restores(L + "Condition_IsDriving", ".ctor")]
        public static void IsDriving_Ctor(Condition_IsDriving self) { }

        // ---- IsInBuilding
        [Restores(L + "Condition_IsInBuilding", "EvaluateInternal")]
        public static bool IsInBuilding_Eval(Condition_IsInBuilding self, int a_target, State a_stateData)
        {
            if (!PositionModule.Component.Components.TryGet(a_target, out PositionModule.Component posC))
                return false;
            ref LevelPosition levelPos = ref PositionModule.Component.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref levelPos).LevelIndex];
            GridManager gridManager = SingletonManager<GridManager>.Instance;
            HashSet<int> actors = gridManager.GetActorsAtPos(levelPos.WorldPosition, grid);
            if (actors == null)
                return false;
            foreach (int id in actors)
            {
                if (SingletonManager<ActorManager>.Instance.GetActorType(id) == self.BuildingActorType)
                    return true;
            }
            return false;
        }

        [Restores(L + "Condition_IsInBuilding", ".ctor")]
        public static void IsInBuilding_Ctor(Condition_IsInBuilding self) { }

        // ---- IsInWorkZone
        [Restores(L + "Condition_IsInWorkZone", "EvaluateInternal")]
        public static bool IsInWorkZone_Eval(Condition_IsInWorkZone self, int a_target, State a_stateData)
        {
            if (!PermissionsModule.Component.Components.TryGet(a_stateData.Agent, out PermissionsModule.Component permissionsC))
                return false;
            if (permissionsC.AssignedPermissions == null)
                return false;
            GlobalVariableManager.TryGet(out GlobalVars_Permissions permissions);
            foreach (KeyValuePair<PermissionsDef, HashSet<int>> pair in permissionsC.AssignedPermissions)
            {
                if (pair.Key.Category != permissions.WorkCategory)
                    continue;
                foreach (int owned in pair.Value)
                {
                    if (IsInWorkZone_CheckInZone(self, a_stateData.Agent, owned, a_target))
                        return true;
                }
            }
            return false;
        }

        [Restores(L + "Condition_IsInWorkZone", "CheckInZone")]
        public static bool IsInWorkZone_CheckInZone(Condition_IsInWorkZone self, int a_agent, int a_owned, int a_target)
        {
            if (!OwnerModule.Component.Components.TryGet(a_owned, out OwnerModule.Component ownerC))
                return false;
            if (!ownerC.Source.OwnZoneTasks)
                return false;
            return ZonedPropActorType.IsInSameZone(a_owned, a_target, true);
        }

        [Restores(L + "Condition_IsInWorkZone", ".ctor")]
        public static void IsInWorkZone_Ctor(Condition_IsInWorkZone self) { }

        // ---- IsItemDiscovered
        [Restores(C + "Condition_IsItemDiscovered", "EvaluateInternal")]
        public static bool IsItemDiscovered_Eval(Condition_IsItemDiscovered self, State a_stateData)
        {
            ScriptableObjectWithGUID asset = Condition_IsItemDiscovered.__f_m_asset(self);
            if (!asset)
                return false;
            if (!(Condition_IsItemDiscovered.__f_m_asset(self) is IDiscoverable discoverable))
                return false;
            return IDiscoverable.IsDiscovered(discoverable);
        }

        [Restores(C + "Condition_IsItemDiscovered", ".ctor")]
        public static void IsItemDiscovered_Ctor(Condition_IsItemDiscovered self) { }

        // ---- IsLogicIdle
        [Restores(L + "Condition_IsLogicIdle", "EvaluateInternal")]
        public static bool IsLogicIdle_Eval(Condition_IsLogicIdle self, int a_target, State a_stateData)
        {
            return !Actor.HasChild<LogicActorType>(a_target, out Actor _);
        }

        [Restores(L + "Condition_IsLogicIdle", ".ctor")]
        public static void IsLogicIdle_Ctor(Condition_IsLogicIdle self) { }

        // ---- IsPlayer
        [Restores(L + "Condition_IsPlayer", "EvaluateInternal")]
        public static bool IsPlayer_Eval(Condition_IsPlayer self, int a_target, State a_stateData) => a_target >= 1 && a_target <= 4;

        [Restores(L + "Condition_IsPlayer", ".ctor")]
        public static void IsPlayer_Ctor(Condition_IsPlayer self) { }

        // ---- IsToolDocked
        [Restores(L + "Condition_IsToolDocked", "EvaluateInternal")]
        public static bool IsToolDocked_Eval(Condition_IsToolDocked self, int a_target, State a_stateData)
        {
            if (!ToolModule.Component.Components.TryGet(a_target, out ToolModule.Component toolC))
                return false;
            return toolC.ToolStationId != 0;
        }

        [Restores(L + "Condition_IsToolDocked", ".ctor")]
        public static void IsToolDocked_Ctor(Condition_IsToolDocked self) { }

        // ---- IsWet
        [Restores(L + "Condition_IsWet", "EvaluateInternal")]
        public static bool IsWet_Eval(Condition_IsWet self, int a_target, State a_stateData)
        {
            return WetModule.Component.Components.TryGet(a_target, out WetModule.Component wetC) && wetC.IsWet;
        }

        [Restores(L + "Condition_IsWet", ".ctor")]
        public static void IsWet_Ctor(Condition_IsWet self) { }

        // ---- constructors of types whose other methods were restored earlier
        [Restores(L + "Condition_CanHarvestGrow", ".ctor")]
        public static void CanHarvestGrow_Ctor(Condition_CanHarvestGrow self) { }

        [Restores(C + "Condition_CanReplant", ".ctor")]
        public static void CanReplant_Ctor(Condition_CanReplant self) { }

        [Restores(C + "Condition_IsAppInstalled", ".ctor")]
        public static void IsAppInstalled_Ctor(Condition_IsAppInstalled self) { }

        [Restores(L + "Condition_IsPlantDead", ".ctor")]
        public static void IsPlantDead_Ctor(Condition_IsPlantDead self) { }

        [Restores(C + "Condition_PlantIsEmpty", ".ctor")]
        public static void PlantIsEmpty_Ctor(Condition_PlantIsEmpty self) { }

        [Restores(L + "Condition_IsOnTerrain", ".ctor")]
        public static void IsOnTerrain_Ctor(Condition_IsOnTerrain self) { }
    }
}
