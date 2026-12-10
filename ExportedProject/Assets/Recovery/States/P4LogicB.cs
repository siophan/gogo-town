using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Couriers;
using Core.GameData;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Logic.Elements.Groups;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Grids;
using Core.Grids.Pathing;
using Core.InputOutput;
using Core.Managers;
using Core.Managers.Common;
using Core.Serialization;
using Core.Stats;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using B_PosC = Core.Actors.Modules.PositionModule.Component;
using B_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using B_StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;
using B_ClientC = Core.Couriers.CourierClientModule.Component;
using B_DriverC = Core.Actors.Modules.VehicleDriverModule.Component;
using B_VehicleC = Core.Actors.Modules.VehicleModule.Component;
using B_RotC = Core.Actors.Modules.RotationModule.Component;
using B_ParState = Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Parallel.StateData;

namespace GGT.Recovery.States {
    // Pass 4, area "logic": Parallel group state data, courier collect / deliver elements and the "find a place"
    // elements (random actor, idle near desire props, tourist idle ahead of the heading). Read from the Ghidra
    // pseudocode of the LogicComponent instantiations; ILogicOwner getters per the methods' RGCTX tables.
    public static class P4LogicB {
        const string EL = "Core.GameLogic.Logic.Elements.";
        const string PARSD = EL + "Groups.LogicElementGroup_Parallel/StateData";
        const string CC = EL + "LogicElement_Courier_Collect";
        const string CD = EL + "LogicElement_Courier_Deliver";
        const string FIND = EL + "LogicElement_FindIdleNearDesires";
        const string FRA = EL + "LogicElement_FindRandomActor";
        const string FTH = EL + "LogicElement_FindTouristIdleInHeading";

        // ================================================================ LogicElementGroup_Parallel.StateData

        [Restores(PARSD, "Serialize")]
        public static void ParState_Serialize(ref B_ParState self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(PARSD, "SerializeChild")]
        public static void ParState_SerializeChild(ref B_ParState self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Setup, false);
            a_serializer.AddList(14, ref self.ActiveElements, new List<UID>());
        }

        [Restores(PARSD, "SetDefaultValues")]
        public static void ParState_SetDefaultValues(ref B_ParState self) { }

        // ================================================================ LogicElement_FindRandomActor

        [Restores(FRA, ".ctor")]
        public static void FindRandom_Ctor(LogicElement_FindRandomActor self) {
            LogicElement_FindRandomActor.__f_m_actorOut(self) = new VariableActor.Ref();
        }

        // Rolls random actors until one that is not the owner, is not a zoned prop and has a position; its id goes to
        // the blackboard.
        [Restores(FRA, "Execute")]
        public static bool FindRandom_Execute<T>(LogicElement_FindRandomActor self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int owner = a_owner.Owner;
            B_PosC.Components.TryGet(owner, out B_PosC _);
            Actor found = null;
            while (found == null || Actor.__f_m_id(found) == owner) {
                Rando rando = Rando.transitory;
                List<Actor> actors = SingletonManager<ActorManager>.Instance.m_actors.Values.ToList();
                rando.TryGetRandomElement(actors, out Actor candidate);
                if (Actor.__f_m_actorType(candidate) is ZonedPropActorType) continue;
                if (!B_PosC.Components.TryGet(Actor.__f_m_id(candidate), out B_PosC _)) continue;
                found = candidate;
            }
            a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_FindRandomActor.__f_m_actorOut(self)), Actor.__f_m_id(found));
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_Courier_Collect

        // Moves what the courier still has to collect for its active order from the owner's storage (a child of the
        // owner) into the courier's own storage, capped by the client's outstanding totals.
        [Restores(CC, "Execute")]
        public static bool CourierCollect_Execute<T>(LogicElement_Courier_Collect self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            using (ThreadSafeDictionaryPool<ItemActorType, int>.Get(out Dictionary<ItemActorType, int> remaining)) {
                B_DriverC driver = B_DriverC.Components.Get(a_owner.Agent);
                bool ownerIsVehicle = driver.ReservedVehicleId > 0 && driver.ReservedVehicleId == a_owner.Owner;
                if (CourierSystem.GetRemainingItemsToCollect(a_owner.Agent, ownerIsVehicle, remaining) == 0) {
                    a_success = false;
                    return true;
                }
                if (!B_StorageC.Components.TryGetInChildren(a_owner.Owner, out B_StorageC _, out int sourceStorageId)) {
                    a_success = false;
                    return true;
                }
                CourierComponent courier = CourierComponent.Components.Get(a_owner.Agent);
                if (!B_ClientC.Components.TryGet(courier.ActiveOrderClient, out B_ClientC client)) {
                    a_success = false;
                    return true;
                }
                B_StorageC agentStorage = B_StorageC.Components.Get(a_owner.Agent);
                foreach (KeyValuePair<ItemActorType, int> entry in remaining) {
                    ItemActorType item = entry.Key;
                    int count = entry.Value;
                    if (client.Requests == null || client.Requests.OutstandingItemTotals == null) continue;
                    if (!client.Requests.OutstandingItemTotals.TryGetValue(item, out int outstanding)) continue;
                    if (outstanding <= count) count = outstanding;
                    for (int i = 0; i < count; i++) {
                        if (!agentStorage.CanAdd(item, out _, true)) break;
                        if (!B_StorageC.Transfer(item, sourceStorageId, a_owner.Agent, 1)) break;
                    }
                }
                a_success = true;
                return true;
            }
        }

        // ================================================================ LogicElement_Courier_Deliver

        // At a client: hand the order over. At a vehicle with storage: unload into the vehicle.
        [Restores(CD, "Execute")]
        public static bool CourierDeliver_Execute<T>(LogicElement_Courier_Deliver self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = true;
            CourierComponent courier = CourierComponent.Components.Get(a_owner.Agent);
            Singleton<CourierOrderDistribution>.Instance.UpdateCourierClient(a_owner.Owner);
            bool changed;
            if (B_ClientC.Components.TryGet(a_owner.Owner, out B_ClientC client)) {
                changed = self.ProcessClient(a_owner, ref courier, client);
            } else if (B_VehicleC.Components.TryGet(a_owner.Owner, out B_VehicleC _)
                       && B_StorageC.Components.TryGetInChildren(a_owner.Owner, out B_StorageC storage, out int _)) {
                changed = self.ProcessStorage(a_owner, ref courier, storage);
            } else {
                a_success = false;
                return true;
            }
            if (changed) CourierComponent.Components.Commit(courier, true);
            return true;
        }

        // Unloads every item type of the courier's order into the given storage while it fits. Always false.
        [Restores(CD, "ProcessStorage")]
        public static bool CourierDeliver_ProcessStorage<T>(LogicElement_Courier_Deliver self, T a_owner, ref CourierComponent a_courierC,
            B_StorageC a_storageC) where T : ILogicOwner {
            if (B_ClientC.Components.TryGet(a_courierC.ActiveOrderClient, out B_ClientC client)) {
                CourierOrder order = client.GetOrderForCourier(a_owner.Agent);
                foreach (KeyValuePair<ItemActorType, int> entry in order.ItemsToCollect) {
                    ItemActorType item = entry.Key;
                    int stored = B_StorageC.GetStoredQuantity(a_owner.Agent, item);
                    if (stored == 0) continue;
                    for (; stored > 0; stored--) {
                        if (!a_storageC.CanAdd(item, out _, true)) break;
                        B_StorageC.Transfer(item, a_owner.Agent, a_storageC.ActorId, 1);
                    }
                }
            }
            return false;
        }

        // Transfers the ordered items the courier carries into the client's storage, takes them off the order and
        // closes the order once nothing is outstanding. True when anything was delivered.
        [Restores(CD, "ProcessClient")]
        public static bool CourierDeliver_ProcessClient<T>(LogicElement_Courier_Deliver self, T a_owner, ref CourierComponent a_courierC,
            B_ClientC a_clientC) where T : ILogicOwner {
            int agent = a_owner.Agent;
            int owner = a_owner.Owner;
            if (!a_clientC.HasOrder(agent)) return false;
            CourierOrder order = a_clientC.GetOrderForCourier(agent);
            if (!StorageModule.GetStorage(owner, out B_StorageC storage)) return false;
            bool delivered = false;
            using (ThreadSafeDictionaryPool<ItemActorType, int>.Get(out Dictionary<ItemActorType, int> tally)) {
                Dictionary<ItemActorType, int> items = order.ItemsToCollect;
                foreach (KeyValuePair<ItemActorType, int> entry in items) {
                    ItemActorType item = entry.Key;
                    int wanted = entry.Value;
                    int stored = B_StorageC.GetStoredQuantity(agent, item);
                    if (stored == 0) continue;
                    if (wanted < stored) stored = wanted;
                    for (int i = 0; i < stored; i++) {
                        if (!storage.CanAdd(item, out _, true)) break;
                        if (B_StorageC.Transfer(item, agent, owner, 1)) {
                            tally.TryAdd(item, 0); // inlined AddTally(item, 1)
                            tally[item] = tally[item] + 1;
                            delivered = true;
                        }
                    }
                }
                if (delivered) {
                    foreach (KeyValuePair<ItemActorType, int> entry in tally) items.RemoveTally(entry.Key, entry.Value);
                    Singleton<CourierOrderDistribution>.Instance.UpdateCourierClient(owner);
                    if (items.TallyTotal(true) == 0) B_ClientC.CloseOrder(order.ClientId, order.CourierId);
                }
                return delivered;
            }
        }

        // ================================================================ LogicElement_FindIdleNearDesires

        [Restores(FIND, ".ctor")]
        public static void FindDesires_Ctor(LogicElement_FindIdleNearDesires self) {
            LogicElement_FindIdleNearDesires.__f_m_posOut(self) = new VariableLevelPosition.Ref();
            LogicElement_FindIdleNearDesires.__f_m_cellRadiusSearch(self) = new VariableInt.Ref();
        }

        // Tries the desire props in a random rotation for an idle cell near one of them, then near the agent itself.
        [Restores(FIND, "Execute")]
        public static bool FindDesires_Execute<T>(LogicElement_FindIdleNearDesires self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = false;
            if (!B_PosC.Components.TryGet(a_owner.Agent, out B_PosC agentPos)) return true;
            DesirePropInfoData desireData = InputOutputSO.Instance.__f_m_desirePropData(SingletonManager<GameDataManager>.Instance.m_inputOutput);
            int radius = LogicElement_FindIdleNearDesires.__f_m_cellRadiusSearch(self).GetValue(a_owner);
            using (ThreadSafeListPool<int>.Get(out List<int> props)) {
                props.AddRange(DesirePropInfoData.__f_m_propsToDesire(desireData).Keys);
                B_LevelPosition agentLevelPos = B_PosC.__f_m_levelPosition(ref agentPos);
                if (props.Count >= 1) {
                    int start = Rando.transitory.Next(props.Count);
                    for (int i = 0; i < props.Count; i++) {
                        int propId = props[(i + start) % props.Count];
                        if (!B_PosC.Components.TryGet(propId, out B_PosC propPos)) continue;
                        B_LevelPosition propLevelPos = B_PosC.__f_m_levelPosition(ref propPos);
                        GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[B_LevelPosition.__f_m_level(ref propLevelPos).LevelIndex];
                        if (grid == null) continue;
                        if (grid.TryGetRandomIdlePos(agentLevelPos, propLevelPos, out B_LevelPosition position, PathFilter.WALKABLE, radius, false)) {
                            a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_FindIdleNearDesires.__f_m_posOut(self)), position);
                            a_success = true;
                            return true;
                        }
                    }
                }
                GridManager.Grid agentGrid = SingletonManager<GridManager>.Instance.m_indexToGrid[B_LevelPosition.__f_m_level(ref agentLevelPos).LevelIndex];
                if (agentGrid != null
                    && agentGrid.TryGetRandomIdlePos(agentLevelPos, agentLevelPos, out B_LevelPosition fallback, PathFilter.WALKABLE, radius, false)) {
                    a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_FindIdleNearDesires.__f_m_posOut(self)), fallback);
                    a_success = true;
                    return true;
                }
                return false;
            }
        }

        // ================================================================ LogicElement_FindTouristIdleInHeading

        [Restores(FTH, ".ctor")]
        public static void FindHeading_Ctor(LogicElement_FindTouristIdleInHeading self) {
            LogicElement_FindTouristIdleInHeading.__f_m_posOut(self) = new VariableLevelPosition.Ref();
            LogicElement_FindTouristIdleInHeading.__f_m_maxTotalSearchDepth(self) = 8;
            LogicElement_FindTouristIdleInHeading.__f_m_depthPerSearchGroup(self) = 2;
            LogicElement_FindTouristIdleInHeading.__f_m_startDistance(self) = 1;
        }

        [Restores(FTH, "Execute")]
        public static bool FindHeading_Execute<T>(LogicElement_FindTouristIdleInHeading self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = false;
            if (self.TryLocatePosition(a_owner.Agent, out B_LevelPosition position)) {
                a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_FindTouristIdleInHeading.__f_m_posOut(self)), position);
                a_success = true;
            }
            return true;
        }

        // Searches rings of cells ahead of the agent (heading snapped to a cardinal direction), one search group of
        // m_depthPerSearchGroup rings at a time, and picks a random idle cell of the first group that has any.
        [Restores(FTH, "TryLocatePosition")]
        public static bool FindHeading_TryLocatePosition(LogicElement_FindTouristIdleInHeading self, int a_agentId, out B_LevelPosition a_position) {
            a_position = default;
            if (!B_PosC.Components.TryGet(a_agentId, out B_PosC posC)) return false;
            B_LevelPosition levelPos = B_PosC.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[B_LevelPosition.__f_m_level(ref levelPos).LevelIndex];
            if (grid == null) return false;
            // inlined LevelPosition.WorldPosition
            Vector3 world = B_LevelPosition.__f_m_localOffsetRotation(ref levelPos) == 0
                ? B_LevelPosition.__bf_RawWorldPosition(ref levelPos)
                : B_LevelPosition.__bf_RotatedWorldPosition(ref levelPos);
            Vector2Int coord = new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.z));
            if (!grid.TryGetCellAtCoord(coord, out GridCell cell)) return false;
            Vector2 heading = Vector2.zero;
            if (B_RotC.Components.TryGet(a_agentId, out B_RotC rotC)) {
                Vector3 facing = rotC.Heading;
                heading = new Vector2(facing.x, facing.z);
            }
            Vector2Int fwd;
            if (heading.x * heading.x + heading.y * heading.y > 0.0001f) {
                heading.Normalize();
                fwd = Vector2Int.zero;
                if (Mathf.Abs(heading.x) < Mathf.Abs(heading.y)) fwd = new Vector2Int(0, (int)(heading.y < 0f ? -1f : 1f));
                else fwd = heading.x < 0f ? new Vector2Int(-1, 0) : new Vector2Int(1, 0);
            } else {
                fwd = Vector2Int.zero;
            }
            if (fwd == Vector2Int.zero) return false;
            Vector2Int right = new Vector2Int(fwd.y, -fwd.x);
            Vector2Int origin = cell.Coordinates;
            using (ThreadSafeListPool<int>.Get(out List<int> candidates)) {
                int groups = LogicElement_FindTouristIdleInHeading.__f_m_maxTotalSearchDepth(self)
                             / LogicElement_FindTouristIdleInHeading.__f_m_depthPerSearchGroup(self);
                for (int group = 0; group < groups; group++) {
                    candidates.Clear();
                    for (int d = 0; d < LogicElement_FindTouristIdleInHeading.__f_m_depthPerSearchGroup(self); d++) {
                        int depth = group * LogicElement_FindTouristIdleInHeading.__f_m_depthPerSearchGroup(self)
                                    + LogicElement_FindTouristIdleInHeading.__f_m_startDistance(self) + d;
                        int lateral = depth + 1;
                        for (int l = -lateral; l <= lateral; l++)
                            LogicElement_FindTouristIdleInHeading.TryCollect(grid, origin, fwd, right, depth + 1, l, ref candidates);
                        for (int k = 0; k < depth; k++) {
                            LogicElement_FindTouristIdleInHeading.TryCollect(grid, origin, fwd, right, k + 1, -lateral, ref candidates);
                            LogicElement_FindTouristIdleInHeading.TryCollect(grid, origin, fwd, right, k + 1, lateral, ref candidates);
                        }
                    }
                    if (candidates.Count > 0) {
                        Rando rando = Rando.transitory;
                        if (candidates != null && candidates.Count != 0) {
                            int index = candidates[rando.Next(0, candidates.Count)];
                            GridCell chosen = Grid2D<GridCell>.__f_m_cells(grid)[index];
                            a_position = new B_LevelPosition(chosen.WorldPosition, Grid2D.__f_m_level(grid)); // inlined in native
                            return true;
                        }
                    }
                }
                return false;
            }
        }

        // Adds the cell at origin + fwd * depth + right * lateral when it is on the grid and can be idled at.
        [Restores(FTH, "TryCollect")]
        public static void FindHeading_TryCollect(GridManager.Grid a_grid, Vector2Int a_origin, Vector2Int a_fwd, Vector2Int a_right, int a_depth,
            int a_lateral, ref List<int> a_candidates) {
            int x = a_right.x * a_lateral + a_origin.x + a_fwd.x * a_depth;
            int y = a_right.y * a_lateral + a_origin.y + a_fwd.y * a_depth;
            int width = a_grid.Width;
            int height = a_grid.Height;
            int total = a_grid.TotalCells;
            if (x < 0 || y < 0 || x >= width || y >= height) return;
            int index = y * width + x;
            if (index < 0 || index >= total) return;
            if (a_grid.CanIdleAtIndex(index)) a_candidates.Add(index);
        }
    }
}
