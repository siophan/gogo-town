using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Assets;

namespace GGT.Recovery.States
{
    public static class RestoredSaveVehicleRepairCodex
    {
        [Restores("Core.Serialization.RepairOperations", "RepairVehicleDriverMismatch")]
        public static void RepairVehicleDriverMismatch()
        {
            using (ThreadSafeListPool<int>.Get(out List<int> actorIds))
            {
                var vehicles = VehicleModule.Component.Components;
                RequireStore(vehicles);
                vehicles.GetActors(actorIds);
                foreach (int actorId in actorIds)
                {
                    vehicles = VehicleModule.Component.Components;
                    if (!RequireStore(vehicles).TryGetValue(actorId, out var vehicle) || !vehicle.IsDriving)
                    {
                        continue;
                    }

                    if (ActorManager.Instance.HasActor(vehicle.DriverActorId, true) &&
                        RequireStore(VehicleDriverModule.Components).TryGetValue(vehicle.DriverActorId, out var driver) &&
                        driver.VehicleActorId == actorId)
                    {
                        continue;
                    }

                    vehicle.DriverActorId = 0;
                    vehicle.IsDriving = false;
                    vehicle.Accelerate = false;
                    vehicle.Commit(true);
                }
            }
        }

        [Restores("Core.Serialization.RepairOperations", "RepairImproperVehicleDetach")]
        public static void RepairImproperVehicleDetach()
        {
            if (!RequireStore(ActionMapModule.Components).TryGetValue(1, out var actionMaps))
            {
                return;
            }
            if (!RequireStore(VehicleDriverModule.Components).TryGetValue(1, out var driver))
            {
                return;
            }

            ActionMap vehicleMap = AssetManager.Instance.GetAssetWithName<ActionMap>("ActionMap_Vehicle", false);
            if (!vehicleMap || driver.IsDriving || driver.IsPassenger || actionMaps.ActiveActionMapInfo.Map != vehicleMap)
            {
                return;
            }

            actionMaps.PopMap(vehicleMap);
            ActionMapModule.Component.__f_m_pendingActionMap(ref actionMaps) = actionMaps.ActiveActionMapInfo.Map;
            ActionMapModule.Component.__f_m_pendingActionMapId(ref actionMaps) = actionMaps.ActiveActionMapInfo.Provider;
            actionMaps.Commit(true);
        }

        private static Dictionary<int, T> RequireStore<T>(ComponentCollection<T> collection) where T : struct, IActorComponent
        {
            // Native callers check the collection object before directly reading its static store.
            // Preserve that order instead of using the legacy lazy-allocation collection adapter.
            if (collection == null)
            {
                throw new NullReferenceException();
            }
            Dictionary<int, T> store = ComponentCollection<T>.__f_s_actorIdToComponent();
            if (store == null)
            {
                throw new NullReferenceException();
            }
            return store;
        }
    }
}
