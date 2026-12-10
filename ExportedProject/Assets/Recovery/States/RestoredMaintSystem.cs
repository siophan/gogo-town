using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Calendar;
using Core.Grids;
using Core.Level;
using Core.Maintenance;
using Core.Managers;
using Core.Networking;
using Core.Networking.Messages;
using Core.Sim.Systems;
using Core.States;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using CellKey = Core.Sim.Systems.MaintenanceSystem.InstData.MaintenanceCellKey;
using InstData = Core.Sim.Systems.MaintenanceSystem.InstData;

namespace GGT.Recovery.States {
    // Core.Sim.Systems.MaintenanceSystem: tick chain (decay, mounds, cleaning, repair props, distribution patches,
    // dirty-cell bookkeeping) and the network senders. The framework parts (ctor/cctor, grids, cell state getters,
    // InitDistributionTime, InstData ctor/Clear) live in RestoredMaintenance.cs.
    public static partial class RestoredMaintSystem {
        const string MS = "Core.Sim.Systems.MaintenanceSystem";
        const string ID = "Core.Sim.Systems.MaintenanceSystem/InstData";

        static InstData Inst(MaintenanceSystem self) => SimSystem<InstData>.__f_m_instanceData(self);

        // ---------------------------------------------------------------- empty natives

        [Restores(MS, "OnStateChange")]
        public static void OnStateChange(MaintenanceSystem self, LevelData.Level a_level, int a_cellIndex, MaintenanceState a_maintenanceState) { }

        [Restores(MS, "OnActorStateChange")]
        public static void OnActorStateChange(MaintenanceSystem self, int a_actorId, MaintenanceState a_maintenanceState) { }

        [Restores("Core.Sim.Systems.MaintenanceSystem/MaintenanceGrid", ".ctor")]
        public static void MaintenanceGrid_Ctor(MaintenanceSystem.MaintenanceGrid self) { }

        [Restores("Core.Sim.Systems.MaintenanceSystem/MaintenanceInfo", ".ctor")]
        public static void MaintenanceInfo_Ctor(MaintenanceSystem.MaintenanceInfo self) { }

        // ---------------------------------------------------------------- small helpers

        [Restores(MS, "PruneOrphanedActorData")]
        public static void PruneOrphanedActorData(MaintenanceSystem self) {
            if (Inst(self) == null) return;
            var orphans = new List<int>();
            foreach (var kv in InstData.__f_m_actorToCells(Inst(self))) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(kv.Key, out _)) orphans.Add(kv.Key);
            }
            foreach (int id in orphans) InstData.__f_m_actorToCells(Inst(self)).Remove(id);
            orphans.Clear();
            foreach (var kv in InstData.__f_m_actorSendCache(Inst(self))) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(kv.Key, out _)) orphans.Add(kv.Key);
            }
            foreach (int id in orphans) InstData.__f_m_actorSendCache(Inst(self)).Remove(id);
        }

        // Stand point half a cell short of the dirty cell's centre, on the side facing the agent.
        [Restores(MS, "GetNPCPositionForDirtyCell")]
        public static bool GetNPCPositionForDirtyCell(int a_agentId, LevelData.Level a_level, int a_dirtyCellIndex, out Vector3 a_dirtyCellPos) {
            var grid = GridManager.Instance.m_indexToGrid[a_level.LevelIndex];
            if (!grid.TryGetCellAtIndex(a_dirtyCellIndex, out GridCell cell)) {
                a_dirtyCellPos = Vector3.zero;
                return false;
            }
            // native: cell.WorldPosition + (0.5, 0, 0.5) with the 0.5 read from a constant
            Vector3 centre = cell.WorldPosition + new Vector3(0.5f, 0f, 0.5f);
            var posC = PositionModule.Component.Components.Get(a_agentId);
            Vector3 dir = (centre - posC.Position.WorldPosition).normalized;
            a_dirtyCellPos = centre - dir * 0.5f;
            return true;
        }

        [Restores(MS, "AddCleanEmitter")]
        public static void AddCleanEmitter(MaintenanceSystem self, int a_sourceActorId) =>
            InstData.__f_m_mounds(Inst(self)).Add(a_sourceActorId);

        [Restores(MS, "RemoveCleanEmitter")]
        public static void RemoveCleanEmitter(MaintenanceSystem self, int a_sourceActorId) =>
            InstData.__f_m_mounds(Inst(self)).Remove(a_sourceActorId);

        [Restores(MS, "IsFloorTerrain")]
        public static bool IsFloorTerrain(GridManager.Grid a_grid, int a_cellIndex) {
            var vis = Grid2D<GridCell>.__f_m_cells(a_grid)[a_cellIndex].TerrainColliderVisDef;
            return vis == TileVisGroupSO.TileVisDef.FLOOR || vis == TileVisGroupSO.TileVisDef.FLOOR_FLAT ||
                   vis == TileVisGroupSO.TileVisDef.FLOOR_RIM;
        }

        // Per-cell, per-day random weighting in [MinDecayWeighting, 1].
        [Restores(MS, "GetDecayMultiplier")]
        public static float GetDecayMultiplier(MaintenanceSystem self, int a_cellIndex) {
            float min = self.MaintenanceData.MinDecayWeighting;
            if (!(min > 0f)) return 1f;
            var ticker = self.Data.LocalTime;
            int day = Core.Managers.Common.TimeManager.LocalTimeTicker.__f_m_calendarTime(ticker).DayCount;
            return Rando.SeededNextFloat(min, 1f, day + a_cellIndex);
        }

        [Restores(MS, "UpdateDirtyCells")]
        public static void UpdateDirtyCells(MaintenanceSystem self) {
            self.IncrementalCalculateDirtyCells();
            self.ValidateDirtyCells();
        }

        // Damages the footprint cells an actor newly stepped onto, then remembers its current footprint.
        [Restores(MS, "UpdateActorPosition")]
        public static void UpdateActorPosition(MaintenanceSystem self, int a_actorId, GridManager.Grid a_grid, List<GridCell> a_footprintCells) {
            if (MaintenanceSystem.__f_m_grids(self) == null || Inst(self) == null) return;
            if (!MaintenanceModule.Component.Components.TryGet(a_actorId, out MaintenanceModule.Component maintenanceC)) return;
            if (!maintenanceC.Source.DamageTerrainOnMovement) return; // inlined Component.DamageTerrainOnMovement
            if (VehicleDriverModule.Component.Components.TryGet(a_actorId, out VehicleDriverModule.Component driverC) && driverC.IsDriving) return;
            if (!MaintenanceSystem.__f_m_grids(self).TryGetValue(Grid2D.__f_m_level(a_grid), out var maintenanceGrid)) return;
            var actorToCells = InstData.__f_m_actorToCells(Inst(self));
            if (!actorToCells.TryGetValue(a_actorId, out HashSet<int> previous)) {
                previous = new HashSet<int>();
                InstData.__f_m_actorToCells(Inst(self))[a_actorId] = previous;
            }
            if (a_footprintCells == null) return;
            foreach (GridCell cell in a_footprintCells) {
                if (!previous.Contains(cell.Index)) self.ApplyTerrainDamage(cell.Index, maintenanceGrid, a_grid, ref maintenanceC);
            }
            previous.Clear();
            foreach (GridCell cell in a_footprintCells) previous.Add(cell.Index);
        }

        // ---------------------------------------------------------------- network

        [Restores(MS, "NetworkSendFullState")]
        public static void NetworkSendFullState(MaintenanceSystem self, ServerManager.ConnectionInfo a_connectionInfo) {
            foreach (LevelData.Level level in MaintenanceSystem.__f_m_grids(self).Keys) {
                var grid = GridManager.Instance.m_indexToGrid[level.LevelIndex];
                if (grid == null || !grid.IsMaintenanceGrid) continue;
                var cells = MaintenanceSystem.__f_m_grids(self)[level].Cells;
                for (int i = 0; i < cells.Length; i++) {
                    MaintenanceState state = self.GetMaintenanceCellState(grid, i); // direct (non-virtual) call natively
                    if (state == MaintenanceState.CLEAN) continue;
                    var msg = new NetworkMessage_MaintenanceState { Level = level, CellIndex = i, State = state };
                    a_connectionInfo.Messages.AddMessage(NetworkMessage.MessageType.MAINTENANCE_STATE, msg.Serialize(), -1);
                }
            }
        }

        [Restores(MS, "NetworkSendActorMaintenanceFullState")]
        public static void NetworkSendActorMaintenanceFullState(MaintenanceSystem self, ServerManager.ConnectionInfo a_connectionInfo) {
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                MaintenanceModule.Component.Components.GetActors(actors);
                foreach (int actorId in actors) {
                    if (!MaintenanceModule.Component.Components.TryGet(actorId, out MaintenanceModule.Component maintenanceC)) continue;
                    MaintenanceState state = maintenanceC.MaintenanceInfo.State;
                    if (state == MaintenanceState.CLEAN) continue;
                    var msg = new NetworkMessage_MaintenanceState { Level = default, CellIndex = 0, State = state, ActorId = actorId };
                    a_connectionInfo.Messages.AddMessage(NetworkMessage.MessageType.MAINTENANCE_STATE, msg.Serialize(), -1);
                }
            }
        }

        [Restores(MS, "SendNetworkStateUpdate")]
        public static void SendNetworkStateUpdate(MaintenanceSystem self, GridManager.Grid a_grid, int a_cellIndex, MaintenanceState a_visualState) {
            if (!NetworkState.IsOnlineCoopHost) return;
            var key = new CellKey { Grid = a_grid, CellIndex = a_cellIndex };
            if (InstData.__f_m_sendCache(Inst(self)).TryGetValue(key, out MaintenanceState sent) && sent == a_visualState) return;
            InstData.__f_m_sendCache(Inst(self))[key] = a_visualState;
            var msg = new NetworkMessage_MaintenanceState {
                Level = Grid2D.__f_m_level(a_grid), CellIndex = a_cellIndex, State = a_visualState,
            };
            NetworkMessage.SendMessage(NetworkMessage.MessageType.MAINTENANCE_STATE, ((INetworkMessage)msg).Serialize(), false);
        }

        [Restores(MS, "SendNetworkActorStateUpdate")]
        public static void SendNetworkActorStateUpdate(MaintenanceSystem self, int a_actorId, MaintenanceState a_state) {
            if (!NetworkState.IsOnlineCoopHost || a_actorId <= 0) return;
            if (InstData.__f_m_actorSendCache(Inst(self)).TryGetValue(a_actorId, out MaintenanceState sent) && sent == a_state) return;
            InstData.__f_m_actorSendCache(Inst(self))[a_actorId] = a_state;
            var msg = new NetworkMessage_MaintenanceState { Level = default, CellIndex = 0, State = a_state, ActorId = a_actorId };
            NetworkMessage.SendMessage(NetworkMessage.MessageType.MAINTENANCE_STATE, ((INetworkMessage)msg).Serialize(), false);
        }

        [Restores(MS, "IsIndexRootCell")]
        public static bool IsIndexRootCell(MaintenanceSystem self, int a_actorId, GridManager.Grid a_grid, int a_index) {
            if (!PositionModule.Component.Components.TryGet(a_actorId, out PositionModule.Component posC)) return false;
            if (!GridManager.Instance.TryGetCellForWorldPosition(a_grid, posC.Position.WorldPosition, out GridCell cell)) return false;
            return cell.Index == a_index;
        }

        // One footstep worth of damage on a floor cell, sized by the actor's terrain damage type.
        [Restores(MS, "ApplyTerrainDamage")]
        public static void ApplyTerrainDamage(MaintenanceSystem self, int a_cellIndex, MaintenanceSystem.MaintenanceGrid a_maintenanceGrid,
                                              GridManager.Grid a_grid, ref MaintenanceModule.Component a_maintenanceC) {
            var cells = Grid2D<GridCell>.__f_m_cells(a_grid);
            if (!cells[a_cellIndex].Terrain.CanDamage) return;
            if (!MaintenanceSystem.IsFloorTerrain(a_grid, a_cellIndex)) return; // inlined natively
            var cell = a_maintenanceGrid.Cells[a_cellIndex];
            if (!cell.ValidZone) return;
            var info = cell.Terrain;
            var so = self.MaintenanceData;
            int dirtyHits, damageHits;
            switch (a_maintenanceC.Source.TerainDamageType) { // inlined Component.TerrainDamageType
                case TerrainDamageType.LIGHT:
                    dirtyHits = so.NumDamageHitsToDirtyTerrainLight; damageHits = so.NumDamageHitsToDamageTerrainLight; break;
                case TerrainDamageType.MEDIUM:
                    dirtyHits = so.NumDamageHitsToDirtyTerrainMedium; damageHits = so.NumDamageHitsToDamageTerrainMedium; break;
                case TerrainDamageType.HEAVY:
                    dirtyHits = so.NumDamageHitsToDirtyTerrainHeavy; damageHits = so.NumDamageHitsToDamageTerrainHeavy; break;
                default: return;
            }
            if (damageHits <= 0 && dirtyHits <= 0) return;
            int hits;
            if (info.State == MaintenanceState.CLEAN) {
                if (dirtyHits <= 0) return;
                hits = dirtyHits;
            } else if (info.State == MaintenanceState.DIRTY) {
                if (damageHits <= 0) return;
                hits = damageHits;
            } else return;
            float damage = 1f / hits;
            if (!(damage > 0f)) return;
            damage *= self.GetDecayMultiplier(a_cellIndex);
            if (!self.CanApplyDamage(info, cell, a_grid, a_cellIndex, damage, true, -1)) return;
            info.DecayPercentage = damage + info.DecayPercentage;
            self.UpdateDamageState(info, a_grid, a_cellIndex, -1, false, false);
        }

        [Restores(MS, "AreAllResourcesAdded")]
        public static bool AreAllResourcesAdded(MaintenanceSystem self, ref MaintenanceRepairModule.Component a_maintenanceRepairC) {
            if (!StorageModule.Component.Components.TryGet(a_maintenanceRepairC.ActorId, out StorageModule.Component storageC)) return false;
            foreach (MaintenanceRepairModule.Ingredient ingredient in a_maintenanceRepairC.Ingredients) {
                if (storageC.StoredItems.GetQuantity(ingredient.Item) < ingredient.Quantity) return false;
            }
            return true;
        }

        // ---------------------------------------------------------------- tick

        // Inlined natively: GameModeData.Instance -> active WorldData (Unity null check) -> m_isTutorial.
        static bool IsTutorialMode() {
            var mode = GameState_Run_In.GetActiveGameMode();
            if (mode == null) return false;
            var world = GameModeData.Instance.__f_m_activeWorldData(mode);
            return world && world.m_isTutorial;
        }

        // Current game time in calendar minutes (inlined natively from Data.LocalTime + CalendarManager data).
        static double NowMinutes(MaintenanceSystem self) {
            var ticker = self.Data.LocalTime;
            var calendar = SingletonManager<CalendarManager>.Instance;
            return Core.Managers.Common.TimeManager.LocalTimeTicker.__f_m_calendarTime(ticker).TotalTimeInSeconds /
                   (double)calendar.m_data.SecondsPerMinute;
        }

        // Inlined natively (index -> coordinates, Vector2Int.zero when out of range).
        static Vector2Int IndexToCoord(Grid2D a_grid, int a_index) {
            if (a_index < 0 || a_index >= a_grid.TotalCells) return Vector2Int.zero;
            int y = Mathf.FloorToInt(a_index / (float)a_grid.Width);
            return new Vector2Int(a_index - y * a_grid.Width, y);
        }

        [Restores(MS, "CanApplyDamage")]
        public static bool CanApplyDamage(MaintenanceSystem self, MaintenanceSystem.MaintenanceInfo a_maintenanceInfo, MaintenanceSystem.MaintenanceCell a_maintenanceCell,
                                          GridManager.Grid a_grid, int a_cellIndex, float damage, bool a_checkMinDistance, int a_actorId) {
            if (!a_maintenanceCell.ValidZone) return false;
            if (a_actorId < 1) {
                // terrain damage: blocked by actors that get dirty themselves, by props (zoned props excepted) and constructions
                foreach (int actorId in Grid2D<GridCell>.__f_m_cells(a_grid)[a_cellIndex].Actors) {
                    if (MaintenanceModule.Component.Components.TryGet(actorId, out MaintenanceModule.Component maintenanceC) &&
                        maintenanceC.Source.DamageActorOnInteract) return false; // inlined Component.DamageActorOnInteract
                    ActorType type = SingletonManager<ActorManager>.Instance.GetActorType(actorId);
                    if (type == null) continue;
                    if (type is Core.Actors.Types.PropActorType) {
                        if (!(type is Core.Actors.Types.ZonedPropActorType)) return false;
                    } else if (type is Core.Actors.Types.ConstructionActorType) {
                        return false;
                    }
                }
            }
            if (a_maintenanceCell.CooldownTime > 0.0) {
                if (self.Data.LocalTime.GameTimeD < a_maintenanceCell.CooldownTime) return false;
                a_maintenanceCell.CooldownTime = 0.0;
            }
            if (a_maintenanceInfo.State == MaintenanceState.DIRTY) {
                var so = self.MaintenanceData;
                if (so.MinShowDistributionPatch > -1 && so.MaxShowDistributionPatch > 0 && so.DistributionPatchCellRadius > 0 &&
                    !a_maintenanceCell.Visible) return false;
                if (damage + a_maintenanceInfo.DecayPercentage >= 1f && a_maintenanceCell.RepairActorId > 0) return false;
            }
            if (!a_checkMinDistance) return true;
            if (a_maintenanceCell.Terrain.State != MaintenanceState.DIRTY) return true;
            int radius = self.MaintenanceData.MinRadiusBetweenDamagedTerrain;
            if (radius < 1) return true;
            // no damaged cell may lie within the radius
            Vector2Int coord = IndexToCoord(a_grid, a_cellIndex);
            int minX = Math.Max(0, coord.x - radius);
            int maxX = Math.Min(a_grid.Width - 1, coord.x + radius);
            int minY = coord.y - radius;
            int maxY = Math.Min(a_grid.Height - 1, coord.y + radius);
            if (!MaintenanceSystem.__f_m_grids(self).TryGetValue(Grid2D.__f_m_level(a_grid), out var maintenanceGrid)) return false;
            for (int y = Math.Max(0, minY); y <= maxY; y++) {
                for (int x = minX; x <= maxX; x++) {
                    if (maintenanceGrid.Cells[y * a_grid.Width + x].Terrain.State == MaintenanceState.DAMAGED) return false;
                }
            }
            return true;
        }

        // Leaf outside this area (blocks UpdateDamageState): calendar minutes of the ticker's game time.
        [Restores("Core.Managers.Common.TimeManager/LocalTimeTicker", "get_GameTimeD")]
        public static double LocalTimeTicker_get_GameTimeD(Core.Managers.Common.TimeManager.LocalTimeTicker self) =>
            Core.Managers.Common.TimeManager.LocalTimeTicker.__f_m_calendarTime(self).TotalTimeInSeconds /
            (double)SingletonManager<CalendarManager>.Instance.m_data.SecondsPerMinute;

        [Restores(MS, "UpdateDamageState")]
        public static bool UpdateDamageState(MaintenanceSystem self, MaintenanceSystem.MaintenanceInfo a_maintenanceInfo, GridManager.Grid a_grid,
                                             int a_cellIndex, int a_actorId, bool a_forceUpdate, bool a_forceVisible) {
            if (!MaintenanceSystem.__f_m_grids(self).TryGetValue(Grid2D.__f_m_level(a_grid), out var maintenanceGrid)) return false;
            var cell = maintenanceGrid.Cells[a_cellIndex];
            MaintenanceState newState = a_maintenanceInfo.State;
            if ((a_maintenanceInfo.State == MaintenanceState.DIRTY || a_maintenanceInfo.State == MaintenanceState.CLEAN) &&
                a_maintenanceInfo.CleanedPercentage >= 1f) {
                // fully cleaned: start the cooldown and go back to clean
                int cooldown = cell.RepairActorId > 0 ? self.MaintenanceData.ActorCooldown : self.MaintenanceData.TerrainCooldown;
                cell.CooldownTime = cooldown + self.Data.LocalTime.GameTimeD;
                newState = MaintenanceState.CLEAN;
                a_maintenanceInfo.DecayPercentage = 0f;
                a_maintenanceInfo.CleanedPercentage = 0f;
                bool wasVisible = cell.Visible;
                if (a_actorId < 1) {
                    bool otherUnclean = false;
                    foreach (int actorId in Grid2D<GridCell>.__f_m_cells(a_grid)[a_cellIndex].Actors) {
                        if (!MaintenanceModule.Component.Components.TryGet(actorId, out MaintenanceModule.Component maintenanceC)) continue;
                        if (maintenanceC.MaintenanceInfo.State != MaintenanceState.CLEAN) { otherUnclean = true; break; }
                    }
                    if (!otherUnclean) cell.Visible = false;
                } else {
                    cell.Visible = false;
                }
                if (wasVisible != cell.Visible) a_forceUpdate = true;
            }
            if (a_maintenanceInfo.DecayPercentage >= 1f) {
                a_maintenanceInfo.DecayPercentage = 0f;
                if (a_maintenanceInfo.State == MaintenanceState.CLEAN) {
                    newState = MaintenanceState.DIRTY;
                } else if (a_maintenanceInfo.State == MaintenanceState.DIRTY) {
                    newState = MaintenanceState.DAMAGED;
                    var so = self.MaintenanceData;
                    bool distributionOn = so.MinShowDistributionPatch >= 0 && so.MaxShowDistributionPatch >= 1 && so.DistributionPatchCellRadius >= 1;
                    if ((!distributionOn || cell.Visible) && cell.RepairActorId < 1)
                        self.SpawnRepairProp(a_grid, a_cellIndex, cell, a_actorId);
                }
            }
            MaintenanceState oldState = a_maintenanceInfo.State;
            if (newState != oldState) a_forceUpdate = true;
            if (!a_forceUpdate) return false;
            if (a_forceVisible && newState != MaintenanceState.CLEAN) cell.Visible = true;
            a_maintenanceInfo.State = newState;
            // inlined GetMaintenanceCellState (distribution check reads MaintenanceSystem.Instance)
            MaintenanceState visualState = MaintenanceState.CLEAN;
            if (cell.Visible || !MaintenanceSystem.Instance.IsDistributionOn()) visualState = cell.Terrain.State;
            self.SendNetworkStateUpdate(a_grid, a_cellIndex, visualState);
            if (a_actorId > 0) self.SendNetworkActorStateUpdate(a_actorId, newState);
            Inst(self).TerrainStateChanged?.Invoke(a_grid, a_cellIndex, visualState);
            Core.Events.GlobalEvents.OnTerrainStateChanged?.Invoke(Grid2D.__f_m_level(a_grid), a_cellIndex, cell, oldState);
            return true;
        }

        // Time decay of one cell per call (round robin over all maintenance grids): actors standing on the cell get
        // dirtier, actors that dirty their area dirty the floor, and the floor itself decays over time.
        [Restores(MS, "IncrementalUpdateSingleCell")]
        public static void IncrementalUpdateSingleCell(MaintenanceSystem self) {
            double now = NowMinutes(self);
            var data = Inst(self);
            var levels = self.m_levelList;
            LevelData.Level level = levels[data.m_currentTimeUpdateGridIndex];
            var grid = GridManager.Instance.m_indexToGrid[level.LevelIndex];
            if (Grid2D<GridCell>.__f_m_cells(grid).Length <= data.m_currentTimeUpdateCellIndex) {
                data.m_currentTimeUpdateCellIndex = 0;
                data.m_currentTimeUpdateGridIndex++;
                if (data.m_currentTimeUpdateGridIndex >= self.m_levelList.Count) data.m_currentTimeUpdateGridIndex = 0;
                level = self.m_levelList[data.m_currentTimeUpdateGridIndex];
                grid = GridManager.Instance.m_indexToGrid[level.LevelIndex];
            }
            int cellIndex = data.m_currentTimeUpdateCellIndex;
            var grids = MaintenanceSystem.__f_m_grids(self);
            if (grids[level].Cells.Length != Grid2D<GridCell>.__f_m_cells(grid).Length) return;
            var cell = grids[level].Cells[cellIndex];
            bool valid = grid.IsMaintenanceGrid;
            cell.ValidZone = valid;
            grids[level].ValidZone = valid;
            if (cell.ValidZone) {
                HashSet<int> cellActors = Grid2D<GridCell>.__f_m_cells(grid)[cellIndex].Actors;
                if (cellActors != null) {
                    foreach (int actorId in cellActors) {
                        ActorType type = SingletonManager<ActorManager>.Instance.GetActorType(actorId);
                        if (type == null) continue;
                        if (type is Core.Actors.Types.ZonedPropActorType) {
                            cell.ValidZone = false;
                            break;
                        }
                    }
                }
            }
            if (!cell.ValidZone) {
                var info = cell.Terrain;
                if (info.State == MaintenanceState.DIRTY || info.DecayPercentage > 0f) {
                    info.DecayPercentage = 0f;
                    cell.Terrain.CleanedPercentage = 1f;
                    cell.Terrain.State = MaintenanceState.CLEAN;
                    self.UpdateDamageState(cell.Terrain, grid, cellIndex, -1, true, false);
                }
            } else {
                var so = self.MaintenanceData;
                if (grids.TryGetValue(Grid2D.__f_m_level(grid), out var maintenanceGrid)) {
                    if (cell.LastGameTimeDecayActorsUpdate <= 0.0) cell.LastGameTimeDecayActorsUpdate = now;
                    HashSet<int> cellActors = Grid2D<GridCell>.__f_m_cells(grid)[cellIndex].Actors;
                    using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                        actors.AddAll(cellActors);
                        foreach (int actorId in actors) {
                            if (!MaintenanceModule.Component.Components.TryGet(actorId, out MaintenanceModule.Component maintenanceC)) continue;
                            if (!self.IsIndexRootCell(actorId, grid, cellIndex)) continue;
                            var actorInfo = maintenanceC.MaintenanceInfo;
                            if (!(actorInfo.DecayPercentage < 1f)) continue;
                            float elapsed = (float)(now - cell.LastGameTimeDecayActorsUpdate);
                            // the actor itself gets dirtier (inlined Component.DamageActorOnInteract)
                            if (maintenanceC.Source.DamageActorOnInteract) {
                                int time = 0;
                                if (actorInfo.State == MaintenanceState.CLEAN) time = self.MaintenanceData.TimeToDirtyActors;
                                else if (actorInfo.State == MaintenanceState.DIRTY) time = self.MaintenanceData.TimeToDamageActors;
                                if (time > 0) {
                                    float damage = (1f / time) * elapsed + 0f;
                                    if (damage > 0f) {
                                        damage = self.GetDecayMultiplier(cellIndex) * damage;
                                        if (self.CanApplyDamage(actorInfo, maintenanceGrid.Cells[cellIndex], grid, cellIndex, damage, false, actorId)) {
                                            actorInfo.DecayPercentage = Mathf.Clamp01(damage + actorInfo.DecayPercentage);
                                            self.UpdateDamageState(actorInfo, grid, cellIndex, actorId, false, false);
                                            maintenanceC.Commit(true);
                                        }
                                    }
                                }
                            }
                            // child actors do not dirty the floor
                            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor) && Actor.__f_m_parentId(actor) > 0) continue;
                            if (!MaintenanceSystem.IsFloorTerrain(grid, cellIndex)) continue;
                            int dirtyTime = maintenanceC.Source.DirtyTime;
                            var terrain = cell.Terrain;
                            if (dirtyTime <= 0 && maintenanceC.Source.DamageTime <= 0) continue;
                            int t;
                            if (terrain.State == MaintenanceState.CLEAN) t = dirtyTime;
                            else if (terrain.State == MaintenanceState.DIRTY) t = maintenanceC.Source.DamageTime;
                            else continue;
                            if (t <= 0) continue;
                            float floorDamage = (1f / t) * elapsed + 0f;
                            if (!(floorDamage > 0f)) continue;
                            floorDamage = self.GetDecayMultiplier(cellIndex) * floorDamage;
                            if (!self.CanApplyDamage(terrain, cell, grid, cellIndex, floorDamage, false, -1)) continue;
                            terrain.DecayPercentage = Mathf.Clamp01(floorDamage + terrain.DecayPercentage);
                            self.UpdateDamageState(terrain, grid, cellIndex, -1, false, true);
                        }
                        cell.LastGameTimeDecayActorsUpdate = now;
                    }
                }
                so = self.MaintenanceData;
                if (so.TimeToDirtyTerrain > 0 || so.TimeToDamageTerrain > 0) {
                    var info = cell.Terrain;
                    if (cell.LastGameTimeDecayUpdate <= 0.0) cell.LastGameTimeDecayUpdate = now;
                    if (Grid2D<GridCell>.__f_m_cells(grid)[cellIndex].Terrain.CanDamage) {
                        var vis = Grid2D<GridCell>.__f_m_cells(grid)[cellIndex].TerrainColliderVisDef; // inlined IsFloorTerrain
                        if ((vis == TileVisGroupSO.TileVisDef.FLOOR || vis == TileVisGroupSO.TileVisDef.FLOOR_FLAT ||
                             vis == TileVisGroupSO.TileVisDef.FLOOR_RIM) && info.DecayPercentage < 1f) {
                            int t = 0;
                            if (info.State == MaintenanceState.CLEAN) t = self.MaintenanceData.TimeToDirtyTerrain;
                            else if (info.State == MaintenanceState.DIRTY) t = self.MaintenanceData.TimeToDamageTerrain;
                            if (t > 0) {
                                float damage = (1f / t) * (float)(now - cell.LastGameTimeDecayUpdate);
                                if (damage > 0f) {
                                    damage *= self.GetDecayMultiplier(cellIndex);
                                    if (self.CanApplyDamage(info, cell, grid, cellIndex, damage, true, -1)) {
                                        info.DecayPercentage = Mathf.Clamp01(damage + info.DecayPercentage);
                                        self.UpdateDamageState(info, grid, cellIndex, -1, false, false);
                                    }
                                }
                            }
                        }
                    }
                    cell.LastGameTimeDecayUpdate = now;
                }
            }
            Inst(self).m_currentTimeUpdateCellIndex++;
        }

        [Restores(MS, "IncrementalUpdateCells")]
        public static void IncrementalUpdateCells(MaintenanceSystem self) {
            if (IsTutorialMode()) return;
            for (int i = 0; i < MaintenanceSystem.TimeDecayNumCellsPerFrame; i++) self.IncrementalUpdateSingleCell();
        }

        [Restores(MS, "UpdateRepairModules")]
        public static void UpdateRepairModules(MaintenanceSystem self) {
            self.Data.ActorCache.Clear();
            MaintenanceRepairModule.Component.Components.GetActors(self.Data.ActorCache);
            foreach (int actorId in self.Data.ActorCache) {
                if (!MaintenanceRepairModule.Component.Components.TryGet(actorId, out MaintenanceRepairModule.Component repairC)) continue;
                if (!self.ValidateRepairModule(ref repairC)) continue;
                if (!self.AreAllResourcesAdded(ref repairC)) continue;
                self.Repaired(ref repairC);
            }
        }

        // Adds visible dirty cells (and cells whose rooted, self-dirtying actor is dirty) to InstData.DirtyCells, a
        // few cells per grid per frame.
        [Restores(MS, "IncrementalCalculateDirtyCells")]
        public static void IncrementalCalculateDirtyCells(MaintenanceSystem self) {
            using (MaintenanceSystem.__f_s_calculateDirtyCells().Auto()) {
                var dirtyCells = InstData.__f_m_dirtyCells(Inst(self));
                if (dirtyCells == null) return;
                foreach (var kv in MaintenanceSystem.__f_m_grids(self)) {
                    LevelData.Level level = kv.Key;
                    var maintenanceGrid = kv.Value;
                    if (!maintenanceGrid.ValidZone) continue;
                    var grid = GridManager.Instance.m_indexToGrid[level.LevelIndex];
                    if (!dirtyCells.TryGetValue(level, out HashSet<int> set)) {
                        set = new HashSet<int>();
                        dirtyCells[level] = set;
                    }
                    int count = MaintenanceSystem.NumDirtyCellUpdates;
                    for (int i = 0; i < count; i++) {
                        int index = (Inst(self).UpdateDirtyCellsIndex + i) % maintenanceGrid.Cells.Length;
                        var cell = maintenanceGrid.Cells[index];
                        if (cell != null) {
                            // inlined GetMaintenanceCellState (distribution check reads MaintenanceSystem.Instance)
                            bool hidden = !cell.Visible && MaintenanceSystem.Instance.IsDistributionOn();
                            if (!hidden && cell.Terrain.State == MaintenanceState.DIRTY) {
                                set.Add(index);
                                continue;
                            }
                        }
                        foreach (int actorId in Grid2D<GridCell>.__f_m_cells(grid)[index].Actors) {
                            if (!MaintenanceModule.Component.Components.TryGet(actorId, out MaintenanceModule.Component maintenanceC)) continue;
                            if (!self.IsIndexRootCell(actorId, grid, index)) continue;
                            if (!maintenanceC.Source.DamageActorOnInteract) continue;
                            if (maintenanceC.MaintenanceInfo.State != MaintenanceState.DIRTY) continue;
                            set.Add(index);
                            break;
                        }
                    }
                    Inst(self).UpdateDirtyCellsIndex = (Inst(self).UpdateDirtyCellsIndex + count) % maintenanceGrid.Cells.Length;
                }
            }
        }

        // Keeps a repair prop attached to the actor it repairs (moves it along); destroys it when that actor is gone.
        [Restores(MS, "ValidateRepairModule")]
        public static bool ValidateRepairModule(MaintenanceSystem self, ref MaintenanceRepairModule.Component a_repairC) {
            if (a_repairC.ActorToRepairId < 1) return true;
            if (!MaintenanceModule.Component.Components.TryGet(a_repairC.ActorToRepairId, out MaintenanceModule.Component maintenanceC)) {
                SingletonManager<ActorManager>.Instance.DestroyActor(a_repairC.ActorId, false);
                return false;
            }
            if (!PositionModule.Component.Components.TryGet(a_repairC.ActorToRepairId, out PositionModule.Component repairedPosC)) return false;
            LevelData.Level level = repairedPosC.Position.Level;
            var grid = GridManager.Instance.m_indexToGrid[level.LevelIndex];
            if (grid == null) return false;
            Vector3 repairedPos = repairedPosC.Position.WorldPosition;
            if (!grid.TryGetCellAtCoord(new Vector2Int(Mathf.FloorToInt(repairedPos.x), Mathf.FloorToInt(repairedPos.z)), out GridCell gridCell)) return false;
            var grids = MaintenanceSystem.__f_m_grids(self);
            if (!grids.ContainsKey(level)) return false;
            var cell = grids[level].Cells[gridCell.Index];
            if (!cell.Visible) {
                cell.Visible = true;
                maintenanceC.Commit(true);
            }
            if (!maintenanceC.Source.DamageActorOnInteract) return true;
            if (!self.TryGetRepairPropPosition(a_repairC.ActorToRepairId, out PositionModule.Component.LevelPosition propPos)) return true;
            if (!PositionModule.Component.Components.TryGet(a_repairC.ActorId, out PositionModule.Component propPosC)) return true;
            Vector3 target = propPos.WorldPosition;
            Vector3 current = propPosC.Position.WorldPosition;
            if (propPosC.Position.Level == propPos.Level) {
                float distSqr = (target.z - current.z) * (target.z - current.z) + (target.x - current.x) * (target.x - current.x);
                if (distSqr <= MaintenanceSystem.__f_RepairRepositionThresholdSqr()) return true;
            }
            PositionModule.Component.SetPosition(a_repairC.ActorId, propPos, true, true, true);
            if (cell.RepairActorId != a_repairC.ActorId) {
                self.ClearRepairActorFromCell(a_repairC.ActorId, propPosC.Position.Level, current, maintenanceC.Source.RepairActorOffset.magnitude);
                cell.RepairActorId = a_repairC.ActorId;
            }
            return true;
        }

        // A cleaning NPC finished a dirty cell: the floor and the dirty self-dirtying actors on it become clean.
        [Restores(MS, "CleanCell")]
        public static void CleanCell(MaintenanceSystem self, LevelData.Level a_level, int a_cellIndex) {
            var grid = GridManager.Instance.m_indexToGrid[a_level.LevelIndex];
            var info = self.GetMaintenanceCell(grid, a_cellIndex).Terrain;
            if (info.State == MaintenanceState.DIRTY) {
                info.CleanedPercentage = 1f;
                info.DecayPercentage = 0f;
                self.UpdateDamageState(info, grid, a_cellIndex, -1, false, false);
            }
            foreach (int actorId in Grid2D<GridCell>.__f_m_cells(grid)[a_cellIndex].Actors) {
                if (!MaintenanceModule.Component.Components.TryGet(actorId, out MaintenanceModule.Component maintenanceC)) continue;
                if (!maintenanceC.Source.DamageActorOnInteract) continue;
                if (maintenanceC.MaintenanceInfo.State != MaintenanceState.DIRTY) continue;
                maintenanceC.MaintenanceInfo.CleanedPercentage = 1f;
                maintenanceC.MaintenanceInfo.DecayPercentage = 0f;
                self.UpdateDamageState(maintenanceC.MaintenanceInfo, grid, a_cellIndex, actorId, false, false);
                maintenanceC.Commit(true);
            }
            if (Inst(self).PendingCleans != null && Inst(self).PendingCleans.TryGetValue(a_level, out HashSet<int> pending))
                pending.Remove(a_cellIndex);
        }

        // Inlined natively: clamped coordinates -> cell index.
        static int ClampedIndex(GridManager.Grid a_grid, float a_x, float a_y) {
            if (a_x < 0f) a_x = 0f;
            else if (a_grid.Width - 1 < a_x) a_x = a_grid.Width - 1;
            if (a_y < 0f) a_y = 0f;
            else if (a_grid.Height - 1 < a_y) a_y = a_grid.Height - 1;
            return (int)a_y * a_grid.Width + (int)a_x;
        }

        // Makes a clean floor cell of the local primary player's grid fully dirty.
        [Restores(MS, "DirtyCell", IsStatic = false)]
        public static void DirtyCell(MaintenanceSystem self, int a_x, int a_y) {
            var gridManager = GridManager.Instance;
            var playerManager = SingletonManager<Core.Player.PlayerManager>.Instance;
            var grid = gridManager.GetActiveGrid(playerManager.LocalPrimaryPlayerWrapper.LocalId);
            int index = ClampedIndex(grid, a_x, a_y);
            if (!MaintenanceSystem.IsFloorTerrain(grid, index)) return; // inlined
            var info = self.GetMaintenanceCell(grid, index).Terrain;
            if (info.State != MaintenanceState.CLEAN) return;
            info.DecayPercentage = 1f;
            self.UpdateDamageState(info, grid, index, -1, false, true);
        }

        [Restores(MS, "DirtyCell", IsStatic = false)]
        public static void DirtyCell(MaintenanceSystem self, LevelData.Level a_level, Vector3 a_position, float a_percentage) {
            var grid = GridManager.Instance.m_indexToGrid[a_level.LevelIndex];
            if (grid == null) return;
            int index = ClampedIndex(grid, a_position.x, a_position.z);
            if (!MaintenanceSystem.IsFloorTerrain(grid, index)) return; // inlined
            MaintenanceSystem.__f_m_grids(self).TryGetValue(Grid2D.__f_m_level(grid), out var maintenanceGrid);
            var info = maintenanceGrid.Cells[index].Terrain; // native: a missing grid NREs here
            if (info.State != MaintenanceState.CLEAN) return;
            info.DecayPercentage = Mathf.Clamp01(a_percentage + info.DecayPercentage);
            self.UpdateDamageState(info, grid, index, -1, false, true);
        }

        // One interaction worth of damage on an actor that gets dirty when used.
        [Restores(MS, "ApplyActorDamage")]
        public static bool ApplyActorDamage(MaintenanceSystem self, int a_actorId, MaintenanceSystem.MaintenanceInfo a_maintenanceInfo) {
            int dirtyInteracts = self.MaintenanceData.NumInteractsToDirtyActors;
            int damageInteracts = self.MaintenanceData.NumInteractsToDamageActors;
            if (MaintenanceModule.Component.Components.TryGet(a_actorId, out MaintenanceModule.Component maintenanceC)) {
                var source = maintenanceC.Source;
                if (source.DamageActorOnInteract) {
                    // inlined OverrideValue<int>.GetOrElse
                    if (source.NumInteractsToDirtyActors.Override) dirtyInteracts = Core.Common.OverrideValue<int>.__f_m_value(ref source.NumInteractsToDirtyActors);
                    if (source.NumInteractsToDamageActors.Override) damageInteracts = Core.Common.OverrideValue<int>.__f_m_value(ref source.NumInteractsToDamageActors);
                }
            }
            int interacts;
            if (a_maintenanceInfo.State == MaintenanceState.CLEAN) interacts = dirtyInteracts;
            else if (a_maintenanceInfo.State == MaintenanceState.DIRTY) interacts = damageInteracts;
            else return false;
            if (interacts <= 0) return false;
            float damage = 1f / interacts + 0f;
            if (!(damage > 0f)) return false;
            if (!PositionModule.Component.Components.TryGet(a_actorId, out PositionModule.Component posC)) return false;
            LevelData.Level level = posC.Position.Level;
            var grid = GridManager.Instance.m_indexToGrid[level.LevelIndex];
            if (grid == null) return false;
            Vector3 pos = posC.Position.WorldPosition;
            if (!grid.TryGetCellAtCoord(new Vector2Int(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.z)), out GridCell gridCell)) return false;
            var grids = MaintenanceSystem.__f_m_grids(self);
            if (!grids.ContainsKey(level)) return false;
            var cell = grids[level].Cells[gridCell.Index];
            if (!cell.ValidZone) return false;
            damage = self.GetDecayMultiplier(gridCell.Index) * damage;
            if (!self.CanApplyDamage(a_maintenanceInfo, cell, grid, gridCell.Index, damage, false, a_actorId)) return false;
            a_maintenanceInfo.DecayPercentage = damage + a_maintenanceInfo.DecayPercentage;
            self.UpdateDamageState(a_maintenanceInfo, grid, gridCell.Index, a_actorId, false, false);
            return true;
        }

        // Spawns the repair prop (on the damaged cell, or next to the damaged actor) and links it to the cell.
        [Restores(MS, "SpawnRepairProp")]
        public static void SpawnRepairProp(MaintenanceSystem self, GridManager.Grid a_grid, int a_cellIndex, MaintenanceSystem.MaintenanceCell a_cell, int a_actorToRepair) {
            PositionModule.Component.LevelPosition levelPos;
            if (a_actorToRepair < 1) {
                GridCell gridCell = Grid2D<GridCell>.__f_m_cells(a_grid)[a_cellIndex];
                levelPos = new PositionModule.Component.LevelPosition(gridCell.WorldPosition, Grid2D.__f_m_level(a_grid)); // inlined ctor
            } else if (!self.TryGetRepairPropPosition(a_actorToRepair, out levelPos)) {
                return;
            }
            Actor prop = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(self.MaintenanceData.RepairActorType, levelPos, -1, null, "", -1,
                                                                                       false, false, false, 0);
            if (a_actorToRepair > 0 &&
                MaintenanceRepairModule.Component.Components.TryGet(prop.Id, out MaintenanceRepairModule.Component repairC)) {
                repairC.ActorToRepairId = a_actorToRepair;
                repairC.Commit(true);
                PositionModule.Component.SetPosition(prop.Id, levelPos, true, true, true);
            }
            a_cell.RepairActorId = prop.Id;
        }

        // The actor's position shifted by its module's RepairActorOffset (rotated by its footprint rotation).
        [Restores(MS, "TryGetRepairPropPosition")]
        public static bool TryGetRepairPropPosition(MaintenanceSystem self, int a_actorToRepair, out PositionModule.Component.LevelPosition a_levelPos) {
            a_levelPos = default;
            if (!PositionModule.Component.Components.TryGet(a_actorToRepair, out PositionModule.Component posC)) return false;
            var levelPos = posC.Position;
            if (MaintenanceModule.Component.Components.TryGet(a_actorToRepair, out MaintenanceModule.Component maintenanceC)) {
                Vector2 offset = maintenanceC.Source.RepairActorOffset;
                if (FootprintModule.Component.Components.TryGet(a_actorToRepair, out FootprintModule.Component footprintC))
                    offset = offset.RotateAroundPoint(Vector2.zero, footprintC.LocalRotation);
                Vector3 world = levelPos.WorldPosition;
                levelPos.Set(new Vector3(world.x + offset.x, world.y + 0f, world.z + offset.y)); // inlined Set: offsets and rotation kept
            }
            a_levelPos = levelPos;
            return true;
        }

        // All repair ingredients delivered: the cell (and the repaired actor) become clean, dirt around it is reset,
        // and the repair prop is destroyed.
        [Restores(MS, "Repaired")]
        public static void Repaired(MaintenanceSystem self, ref MaintenanceRepairModule.Component a_maintenanceRepairC) {
            int targetId = a_maintenanceRepairC.ActorToRepairId < 1 ? a_maintenanceRepairC.ActorId : a_maintenanceRepairC.ActorToRepairId;
            if (PositionModule.Component.Components.TryGet(targetId, out PositionModule.Component posC)) {
                var grid = GridManager.Instance.m_indexToGrid[posC.Position.Level.LevelIndex];
                if (grid != null && GridManager.Instance.TryGetCellForWorldPosition(grid, posC.Position.WorldPosition, out GridCell gridCell) &&
                    MaintenanceSystem.__f_m_grids(self).TryGetValue(Grid2D.__f_m_level(grid), out var maintenanceGrid)) {
                    var cell = maintenanceGrid.Cells[gridCell.Index];
                    cell.Terrain.DecayPercentage = 0f;
                    cell.Terrain.CleanedPercentage = 1f;
                    cell.Terrain.State = MaintenanceState.CLEAN;
                    cell.RepairActorId = -1;
                    self.UpdateDamageState(cell.Terrain, grid, gridCell.Index, -1, true, false);
                    int radius = self.MaintenanceData.MinRadiusBetweenDamagedTerrain;
                    if (radius > 0) {
                        Vector2Int coord = IndexToCoord(grid, gridCell.Index);
                        int minX = Math.Max(0, coord.x - radius);
                        int maxX = Math.Min(grid.Width - 1, coord.x + radius);
                        int maxY = Math.Min(grid.Height - 1, coord.y + radius);
                        for (int y = Math.Max(0, coord.y - radius); y <= maxY; y++) {
                            for (int x = minX; x <= maxX; x++) {
                                var info = maintenanceGrid.Cells[y * grid.Width + x].Terrain;
                                if (info.State == MaintenanceState.DIRTY) info.DecayPercentage = 0f;
                            }
                        }
                    }
                    if (a_maintenanceRepairC.ActorToRepairId > 0 &&
                        MaintenanceModule.Component.Components.TryGet(targetId, out MaintenanceModule.Component maintenanceC) &&
                        maintenanceC.Source.DamageActorOnInteract) {
                        maintenanceC.MaintenanceInfo.DecayPercentage = 0f;
                        maintenanceC.MaintenanceInfo.CleanedPercentage = 1f;
                        maintenanceC.MaintenanceInfo.State = MaintenanceState.CLEAN;
                        self.UpdateDamageState(maintenanceC.MaintenanceInfo, grid, gridCell.Index, targetId, true, false);
                        maintenanceC.Commit(true);
                    }
                }
            }
            var actorManager = SingletonManager<ActorManager>.Instance;
            if (actorManager != null) actorManager.DestroyActor(a_maintenanceRepairC.ActorId, false);
        }

        // Unlinks a repair prop from the cell around its old position that still references it.
        [Restores(MS, "ClearRepairActorFromCell")]
        public static void ClearRepairActorFromCell(MaintenanceSystem self, int a_repairActorId, LevelData.Level a_level, Vector3 a_propWorldPos, float a_offsetMagnitude) {
            if (!MaintenanceSystem.__f_m_grids(self).TryGetValue(a_level, out var maintenanceGrid)) return;
            var grid = GridManager.Instance.m_indexToGrid[a_level.LevelIndex];
            if (grid == null) return;
            if (!grid.TryGetCellAtCoord(new Vector2Int(Mathf.FloorToInt(a_propWorldPos.x), Mathf.FloorToInt(a_propWorldPos.z)), out GridCell cell)) return;
            Vector2Int coord = IndexToCoord(grid, cell.Index);
            int range = Mathf.CeilToInt(a_offsetMagnitude) + 1;
            int minX = Math.Max(0, coord.x - range);
            int maxX = Math.Min(grid.Width - 1, coord.x + range);
            int maxY = Math.Min(grid.Height - 1, coord.y + range);
            for (int y = Math.Max(0, coord.y - range); y <= maxY; y++) {
                for (int x = minX; x <= maxX; x++) {
                    var mcell = maintenanceGrid.Cells[y * grid.Width + x];
                    if (mcell.RepairActorId == a_repairActorId) {
                        mcell.RepairActorId = 0;
                        return;
                    }
                }
            }
        }

        // Load-time consistency pass: drops stale repair-prop links and resets damaged actors that lost their repair prop.
        [Restores(MS, "ValidateCells")]
        public static void ValidateCells(MaintenanceSystem self) {
            foreach (var maintenanceGrid in MaintenanceSystem.__f_m_grids(self).Values) {
                var cells = maintenanceGrid.Cells;
                for (int i = 0; i < cells.Length; i++) {
                    var cell = cells[i];
                    if (cell.RepairActorId <= 0) continue;
                    if (!MaintenanceRepairModule.Component.Components.TryGet(cell.RepairActorId, out MaintenanceRepairModule.Component repairC)) {
                        cell.RepairActorId = 0;
                        continue;
                    }
                    if (MaintenanceModule.Component.Components.TryGet(repairC.ActorToRepairId, out MaintenanceModule.Component repairedC) &&
                        repairedC.Source.DamageActorOnInteract) continue;
                    repairC.ActorToRepairId = 0;
                    repairC.Commit(true);
                }
            }
            foreach (int actorId in MaintenanceModule.Component.Components.Actors.Keys) {
                if (!MaintenanceModule.Component.Components.TryGet(actorId, out MaintenanceModule.Component maintenanceC)) continue;
                if (!maintenanceC.Source.DamageActorOnInteract) continue;
                if (maintenanceC.MaintenanceInfo.State != MaintenanceState.DAMAGED) continue;
                bool hasRepairProp = false;
                foreach (int repairId in MaintenanceRepairModule.Component.Components.Actors.Keys) {
                    if (!MaintenanceRepairModule.Component.Components.TryGet(repairId, out MaintenanceRepairModule.Component repairC)) continue;
                    if (repairC.ActorToRepairId == maintenanceC.ActorId) { hasRepairProp = true; break; }
                }
                if (hasRepairProp) continue;
                maintenanceC.MaintenanceInfo.State = MaintenanceState.CLEAN;
                maintenanceC.MaintenanceInfo.DecayPercentage = 0f;
                maintenanceC.MaintenanceInfo.CleanedPercentage = 1f;
                if (!PositionModule.Component.Components.TryGet(actorId, out PositionModule.Component posC)) continue;
                var grid = GridManager.Instance.m_indexToGrid[posC.Position.Level.LevelIndex];
                if (grid == null) continue;
                Vector3 pos = posC.Position.WorldPosition;
                if (grid.TryGetCellAtCoord(new Vector2Int(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.z)), out GridCell cell))
                    self.UpdateDamageState(maintenanceC.MaintenanceInfo, grid, cell.Index, actorId, true, false);
            }
        }

        // Inlined natively: indices of the cells overlapped by the square [centre - r, centre + r] on the x/z plane.
        static void CellsInSquare(GridManager.Grid a_grid, Vector3 a_centre, float a_halfSize, List<int> a_cells) {
            float left = a_centre.x - a_halfSize;
            float bottom = a_centre.z - a_halfSize;
            int minX = Mathf.FloorToInt(left);
            int minY = Mathf.FloorToInt(bottom);
            int maxX = Mathf.CeilToInt(left + (a_halfSize + a_halfSize));
            int maxY = Mathf.CeilToInt(bottom + (a_halfSize + a_halfSize));
            for (int y = minY; y < maxY; y++) {
                if (y < 0 || y >= a_grid.Height) continue;
                for (int x = minX; x < maxX; x++) {
                    if (x < 0 || x >= a_grid.Width) continue;
                    if (a_grid.GetIndexForCoordinates(new Vector2Int(x, y), out int index)) a_cells.Add(index);
                }
            }
        }

        // A bubble mound cleans the floor and the self-dirtying actors within its radius.
        [Restores(MS, "ApplyClean")]
        public static void ApplyClean(MaintenanceSystem self, int a_actorId) {
            if (!PositionModule.Component.Components.TryGet(a_actorId, out PositionModule.Component posC)) return;
            if (!BubbleMoundModule.Component.Components.TryGet(a_actorId, out BubbleMoundModule.Component moundC)) return;
            var grid = GridManager.Instance.m_indexToGrid[posC.Position.Level.LevelIndex];
            if (grid == null) return;
            if (!MaintenanceSystem.__f_m_grids(self).TryGetValue(Grid2D.__f_m_level(grid), out var maintenanceGrid)) return;
            using (ThreadSafeListPool<int>.Get(out List<int> cells)) {
                Vector3 pos = posC.Position.WorldPosition;
                var source = moundC.Source;
                float radius = (source.MaxRadius - source.MinRadius) * Mathf.Clamp01(moundC.GrowthPercentage) + source.MinRadius; // inlined Component.Radius
                CellsInSquare(grid, pos, radius, cells);
                float deltaMinutes = Mathf.Max(0f, Core.Managers.Common.TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).LastDeltaMinutes);
                foreach (int index in cells) {
                    var cell = maintenanceGrid.Cells[index];
                    if (cell == null) continue;
                    TryIndexToCoord(grid, index, out Vector2Int coord);
                    float dz = (coord.y + 0.5f) - pos.z;
                    float dx = (coord.x + 0.5f) - pos.x;
                    if (dx * dx + (0f - pos.y) * (0f - pos.y) + dz * dz > (radius + 0.5f) * (radius + 0.5f)) continue;
                    var info = cell.Terrain;
                    if (info.State == MaintenanceState.DIRTY || info.State == MaintenanceState.CLEAN) {
                        info.CleanedPercentage = (1f / self.MaintenanceData.CleanTime) * deltaMinutes + info.CleanedPercentage;
                        self.UpdateDamageState(info, grid, index, -1, false, false);
                    }
                    foreach (int actorId in Grid2D<GridCell>.__f_m_cells(grid)[index].Actors) {
                        if (!MaintenanceModule.Component.Components.TryGet(actorId, out MaintenanceModule.Component maintenanceC)) continue;
                        if (!maintenanceC.Source.DamageActorOnInteract) continue;
                        var actorInfo = maintenanceC.MaintenanceInfo;
                        if (actorInfo.State != MaintenanceState.DIRTY && actorInfo.State != MaintenanceState.CLEAN) continue;
                        actorInfo.CleanedPercentage = (1f / self.MaintenanceData.CleanTime) * deltaMinutes + actorInfo.CleanedPercentage;
                        self.UpdateDamageState(actorInfo, grid, index, actorId, false, false);
                        maintenanceC.Commit(true);
                    }
                }
            }
        }

        // Drops cells from InstData.DirtyCells that are no longer (visibly) dirty and hold no dirty rooted actor.
        [Restores(MS, "ValidateDirtyCells")]
        public static void ValidateDirtyCells(MaintenanceSystem self) {
            using (MaintenanceSystem.__f_s_validateDirtyCells().Auto()) {
                var dirtyCells = InstData.__f_m_dirtyCells(Inst(self));
                if (dirtyCells == null || dirtyCells.Count == 0) return;
                using (ThreadSafeDictionaryPool<LevelData.Level, HashSet<int>>.Get(out Dictionary<LevelData.Level, HashSet<int>> toRemove)) {
                    foreach (var kv in dirtyCells) {
                        LevelData.Level level = kv.Key;
                        if (!MaintenanceSystem.__f_m_grids(self).TryGetValue(level, out var maintenanceGrid)) continue;
                        var grid = GridManager.Instance.m_indexToGrid[level.LevelIndex];
                        if (kv.Value == null) continue;
                        foreach (int index in kv.Value) {
                            if (index < 0 || index >= maintenanceGrid.Cells.Length) continue;
                            var cell = maintenanceGrid.Cells[index];
                            if (cell != null) {
                                // inlined GetMaintenanceCellState (distribution check reads MaintenanceSystem.Instance)
                                bool hidden = !cell.Visible && MaintenanceSystem.Instance.IsDistributionOn();
                                if (!hidden && cell.Terrain.State == MaintenanceState.DIRTY) continue;
                            }
                            if (!toRemove.TryGetValue(level, out HashSet<int> remove)) {
                                remove = new HashSet<int>();
                                toRemove[level] = remove;
                            }
                            bool actorDirty = false;
                            foreach (int actorId in Grid2D<GridCell>.__f_m_cells(grid)[index].Actors) {
                                if (!MaintenanceModule.Component.Components.TryGet(actorId, out MaintenanceModule.Component maintenanceC)) continue;
                                if (!self.IsIndexRootCell(actorId, grid, index)) continue;
                                if (!maintenanceC.Source.DamageActorOnInteract) continue;
                                if (maintenanceC.MaintenanceInfo.State != MaintenanceState.DIRTY) continue;
                                actorDirty = true;
                                break;
                            }
                            if (!actorDirty) remove.Add(index);
                        }
                    }
                    foreach (var kv in toRemove) {
                        if (!dirtyCells.TryGetValue(kv.Key, out HashSet<int> set)) continue;
                        foreach (int index in kv.Value) set.Remove(index);
                    }
                }
            }
        }

        // The dirty cells of a level that the agent can reach (not already pending a clean), for cleaning NPCs.
        [Restores(ID, "FilteredDirtyCells")]
        public static void FilteredDirtyCells(InstData self, int a_actorId, LevelData.Level a_level, ref HashSet<int> a_dirtyCells) {
            if (!InstData.__f_m_dirtyCells(self).TryGetValue(a_level, out HashSet<int> cells)) return;
            if (!MaintenanceSystem.__f_m_grids(MaintenanceSystem.Instance).TryGetValue(a_level, out var maintenanceGrid)) return;
            var grid = GridManager.Instance.m_indexToGrid[a_level.LevelIndex];
            int maxDistance = RoutingSystem.GetPartialPathMaxDistance(a_actorId);
            var posC = PositionModule.Component.Components.Get(a_actorId);
            var from = posC.Position;
            foreach (int dirtyIndex in cells) {
                if (self.PendingCleans.TryGetValue(a_level, out HashSet<int> pending) && pending.Contains(dirtyIndex)) continue;
                if (!MaintenanceSystem.GetNPCPositionForDirtyCell(a_actorId, a_level, dirtyIndex, out Vector3 standPos)) continue;
                var coord = new Vector2Int(Mathf.FloorToInt(standPos.x), Mathf.FloorToInt(standPos.z));
                if (!grid.TryGetCellAtCoord(coord, out GridCell cell)) continue;
                int index = cell.Index;
                var to = new PositionModule.Component.LevelPosition(standPos, a_level); // inlined ctor
                if (!GridManager.Instance.CanPathTo(ref from, ref to, 0, maxDistance, out _)) continue;
                if (maintenanceGrid.Cells[index].Terrain.State == MaintenanceState.DIRTY) {
                    a_dirtyCells.Add(index);
                    continue;
                }
                foreach (int actorId in Grid2D<GridCell>.__f_m_cells(grid)[index].Actors) {
                    if (!MaintenanceModule.Component.Components.TryGet(actorId, out MaintenanceModule.Component maintenanceC)) continue;
                    if (!MaintenanceSystem.Instance.IsIndexRootCell(actorId, grid, index)) continue;
                    if (!maintenanceC.Source.DamageActorOnInteract) continue;
                    if (maintenanceC.MaintenanceInfo.State != MaintenanceState.DIRTY) continue;
                    a_dirtyCells.Add(index);
                    break;
                }
            }
        }

        // Inlined natively (index -> coordinates; false and Vector2Int.zero when out of range).
        static bool TryIndexToCoord(Grid2D a_grid, int a_index, out Vector2Int a_coord) {
            if (a_index < 0 || a_index >= a_grid.TotalCells) { a_coord = Vector2Int.zero; return false; }
            int y = Mathf.FloorToInt(a_index / (float)a_grid.Width);
            a_coord = new Vector2Int(a_index - y * a_grid.Width, y);
            return true;
        }

        // "Distribution patches": while distribution is on, dirt only shows inside revealed patches. After a countdown the
        // system sweeps all cells (a few per frame) for the patch with the highest unclean share, then reveals that patch.
        [Restores(MS, "UpdateDistribution")]
        public static void UpdateDistribution(MaintenanceSystem self) {
            var so = self.MaintenanceData;
            if (so.MinShowDistributionPatch < 0 || so.MaxShowDistributionPatch < 1 || so.DistributionPatchCellRadius < 1) return;
            float deltaMinutes = Mathf.Max(0f, Core.Managers.Common.TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).LastDeltaMinutes);
            var data = Inst(self);
            if (!data.SearchingForDistributionPatch) {
                data.CurrentDistributionCountDown -= deltaMinutes;
                if (!(Inst(self).CurrentDistributionCountDown > 0f)) {
                    Inst(self).SearchingForDistributionPatch = true;
                    self.InitDistributionTime();
                }
                return;
            }
            var grids = MaintenanceSystem.__f_m_grids(self);
            for (int n = 0; n < MaintenanceSystem.DistributionNumCellsToSearchPerFrame; n++) {
                data = Inst(self);
                if (!data.SearchingForDistributionPatch) return;
                LevelData.Level level = self.m_levelList[data.SearchingForDistributionGridIndex];
                var grid = GridManager.Instance.m_indexToGrid[level.LevelIndex];
                if (Grid2D<GridCell>.__f_m_cells(grid).Length <= data.SearchingForDistributionCellIndex) {
                    data.SearchingForDistributionCellIndex = 0;
                    data.SearchingForDistributionGridIndex++;
                    if (data.SearchingForDistributionGridIndex >= self.m_levelList.Count) data.SearchingForDistributionGridIndex = 0;
                    level = self.m_levelList[data.SearchingForDistributionGridIndex];
                    grid = GridManager.Instance.m_indexToGrid[level.LevelIndex];
                }
                int cellIndex = data.SearchingForDistributionCellIndex;
                int gridIndex = data.SearchingForDistributionGridIndex;
                if (grids[level].Cells.Length != Grid2D<GridCell>.__f_m_cells(grid).Length) return;

                if (cellIndex == data.StartingSearchingForDistributionCellIndex && gridIndex == data.StartingSearchingForDistributionGridIndex &&
                    data.DistributionSearchCount > 0 && data.BestDistributionCellIndex >= 0) {
                    // full sweep done: reveal the best patch
                    int radius = self.MaintenanceData.DistributionPatchCellRadius;
                    var bestGrid = GridManager.Instance.m_indexToGrid[self.m_levelList[data.BestDistributionGridIndex].LevelIndex];
                    TryIndexToCoord(bestGrid, data.BestDistributionCellIndex, out Vector2Int centre);
                    grids.TryGetValue(Grid2D.__f_m_level(bestGrid), out var bestMaintenanceGrid);
                    int minX = Math.Max(0, centre.x - radius);
                    int maxX = Math.Min(bestGrid.Width - 1, centre.x + radius);
                    int maxY = Math.Min(bestGrid.Height - 1, centre.y + radius);
                    for (int y = Math.Max(0, centre.y - radius); y <= maxY; y++) {
                        for (int x = minX; x <= maxX; x++) {
                            if ((float)((x - (float)centre.x) * (x - (float)centre.x) + (y - (float)centre.y) * (y - (float)centre.y)) > radius) continue;
                            int index = y * bestGrid.Width + x;
                            var cell = bestMaintenanceGrid.Cells[index];
                            cell.Visible = true;
                            cell.Terrain.DecayPercentage = 0f;
                            cell.Terrain.CleanedPercentage = 0f;
                            if (cell.Terrain.State != MaintenanceState.CLEAN) {
                                self.UpdateDamageState(cell.Terrain, bestGrid, index, -1, true, false);
                                if (cell.Terrain.State == MaintenanceState.DAMAGED && cell.RepairActorId < 1)
                                    self.SpawnRepairProp(bestGrid, index, cell, -1);
                            }
                            HashSet<int> cellActors = Grid2D<GridCell>.__f_m_cells(bestGrid)[index].Actors;
                            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                                actors.AddAll(cellActors);
                                foreach (int actorId in actors) {
                                    if (!MaintenanceModule.Component.Components.TryGet(actorId, out MaintenanceModule.Component maintenanceC)) continue;
                                    // native passes the grid being searched here, not the best grid
                                    if (!self.IsIndexRootCell(actorId, grid, index)) continue;
                                    if (!maintenanceC.Source.DamageActorOnInteract) continue;
                                    MaintenanceState state = maintenanceC.MaintenanceInfo.State;
                                    if (state == MaintenanceState.CLEAN) {
                                        maintenanceC.MaintenanceInfo.DecayPercentage = 0f;
                                        maintenanceC.MaintenanceInfo.CleanedPercentage = 0f;
                                    } else {
                                        self.UpdateDamageState(maintenanceC.MaintenanceInfo, bestGrid, index, -1, true, false);
                                        maintenanceC.Commit(true);
                                        if (state == MaintenanceState.DAMAGED && cell.RepairActorId < 1)
                                            self.SpawnRepairProp(bestGrid, index, cell, actorId);
                                    }
                                }
                            }
                        }
                    }
                    Inst(self).SearchingForDistributionPatch = false;
                }
                Inst(self).DistributionSearchCount++;
                var searchCell = grids[level].Cells[cellIndex];
                if (searchCell.ValidZone && TryIndexToCoord(grid, cellIndex, out Vector2Int coord) &&
                    grids.TryGetValue(Grid2D.__f_m_level(grid), out var maintenanceGrid)) {
                    int radius = self.MaintenanceData.DistributionPatchCellRadius;
                    int minX = Math.Max(0, coord.x - radius);
                    int maxX = Math.Min(grid.Width - 1, coord.x + radius);
                    int minY = Math.Max(0, coord.y - radius);
                    int maxY = Math.Min(grid.Height - 1, coord.y + radius);
                    if (radius <= maxX - minX && radius < maxY - minY) {
                        int unclean = 0, total = 0;
                        for (int y = minY; y <= maxY; y++) {
                            for (int x = minX; x <= maxX; x++) {
                                int index = y * grid.Width + x;
                                float dx = x - (float)coord.x;
                                if (dx * dx + (y - (float)coord.y) * (y - (float)coord.y) > radius) continue;
                                total++;
                                var cell = maintenanceGrid.Cells[index];
                                if (cell.Visible) continue;
                                if (cell.Terrain.State != MaintenanceState.CLEAN) { unclean++; continue; }
                                foreach (int actorId in Grid2D<GridCell>.__f_m_cells(grid)[index].Actors) {
                                    if (!MaintenanceModule.Component.Components.TryGet(actorId, out MaintenanceModule.Component maintenanceC)) continue;
                                    if (!self.IsIndexRootCell(actorId, grid, index)) continue;
                                    if (!maintenanceC.Source.DamageActorOnInteract) continue;
                                    if (maintenanceC.MaintenanceInfo.State == MaintenanceState.CLEAN) continue;
                                    unclean++;
                                    break;
                                }
                            }
                        }
                        if (total > 0) {
                            float share = unclean / (float)total;
                            if (self.MaintenanceData.RequiredUncleanPercentage <= share && Inst(self).BestPercentageDirtyOrDamaged < share) {
                                Inst(self).BestPercentageDirtyOrDamaged = share;
                                Inst(self).BestDistributionCellIndex = cellIndex;
                                Inst(self).BestDistributionGridIndex = gridIndex;
                            }
                        }
                    }
                }
                Inst(self).SearchingForDistributionCellIndex++;
            }
        }

        // Clean emitters (m_mounds) grow the bubble mound in front of them, or spawn a new one there.
        [Restores(MS, "MoundSpawning")]
        public static void MoundSpawning(MaintenanceSystem self) {
            float deltaMinutes = Mathf.Max(0f, Core.Managers.Common.TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).LastDeltaMinutes);
            foreach (int emitterId in InstData.__f_m_mounds(Inst(self))) {
                if (!PositionModule.Component.Components.TryGet(emitterId, out PositionModule.Component posC)) continue;
                if (!RotationModule.Component.Components.TryGet(emitterId, out RotationModule.Component rotC)) continue;
                Vector3 pos = posC.Position.WorldPosition + rotC.Rotation.QuaternionToVector3();
                var grid = GridManager.Instance.m_indexToGrid[posC.Position.Level.LevelIndex];
                if (grid == null) continue;
                using (ThreadSafeListPool<int>.Get(out List<int> cells)) {
                    bool found = false;
                    // inlined: cells overlapped by a one-cell square centred on pos
                    int minX = Mathf.FloorToInt(pos.x - 0.5f);
                    int minY = Mathf.FloorToInt(pos.z - 0.5f);
                    int maxX = Mathf.CeilToInt(pos.x - 0.5f + 1f);
                    int maxY = Mathf.CeilToInt(pos.z - 0.5f + 1f);
                    for (int y = minY; y < maxY; y++) {
                        if (y < 0 || y >= grid.Height) continue;
                        for (int x = minX; x < maxX; x++) {
                            if (x < 0 || x >= grid.Width) continue;
                            if (grid.GetIndexForCoordinates(new Vector2Int(x, y), out int index)) cells.Add(index);
                        }
                    }
                    foreach (int index in cells) {
                        if (!grid.TryGetCellAtIndex(index, out GridCell cell)) continue;
                        foreach (int actorId in cell.Actors) {
                            if (PositionModule.Component.Components.TryGet(actorId, out PositionModule.Component otherPosC)) {
                                Vector3 other = otherPosC.Position.WorldPosition;
                                if ((other.x - pos.x) * (other.x - pos.x) + 0f + (other.z - pos.z) * (other.z - pos.z) > 0.25f) continue;
                            }
                            if (!BubbleMoundModule.Component.Components.TryGet(actorId, out BubbleMoundModule.Component moundC)) continue;
                            if (moundC.GrowthPercentage < 1f && moundC.Source.TimeLength > 0f) {
                                moundC.LastGrowthTime = self.Data.LocalTime.GameTimeD;
                                moundC.GrowthPercentage = Mathf.Clamp01(deltaMinutes / moundC.Source.TimeLength + moundC.GrowthPercentage);
                                moundC.Commit(true);
                            }
                            found = true;
                            break;
                        }
                        if (found) break;
                    }
                    if (!found) {
                        var levelPos = posC.Position;
                        levelPos.Set(pos);
                        Actor mound = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(self.MaintenanceData.MoundActorType, levelPos, -1, null, "", -1,
                                                                                                    false, false, false, 0);
                        if (BubbleMoundModule.Component.Components.TryGet(mound.Id, out BubbleMoundModule.Component newMoundC)) {
                            newMoundC.LastGrowthTime = self.Data.LocalTime.GameTimeD;
                            newMoundC.Commit(true);
                        }
                    }
                }
            }
        }

        // Bubble mounds shrink once their (growth dependent) decay delay has passed and are destroyed below zero.
        [Restores(MS, "MoundDecay")]
        public static void MoundDecay(MaintenanceSystem self) {
            float deltaMinutes = Mathf.Max(0f, Core.Managers.Common.TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).LastDeltaMinutes); // inlined GameTimeDelta
            double now = self.Data.LocalTime.GameTimeD;           // inlined
            foreach (int actorId in self.Data.ActorCache) {
                if (!BubbleMoundModule.Component.Components.TryGet(actorId, out BubbleMoundModule.Component moundC)) continue;
                if (moundC.GrowthPercentage >= 0f) {
                    var source = moundC.Source;
                    if (source.TimeLength > 0f) {
                        float delay = Mathf.Lerp(source.MinDecayDelay, source.MaxDecayDelay, moundC.GrowthPercentage);
                        if (now > delay + moundC.LastGrowthTime) {
                            moundC.GrowthPercentage -= deltaMinutes / source.TimeLength;
                            moundC.Commit(true);
                        }
                    }
                }
                if (moundC.GrowthPercentage < 0f) SingletonManager<ActorManager>.Instance.DestroyActor(moundC.ActorId, false);
            }
        }

        // ActorCache holds the bubble-mound actors (filled in TickInternal).
        [Restores(MS, "UpdateCleaning")]
        public static void UpdateCleaning(MaintenanceSystem self) {
            foreach (int actorId in self.Data.ActorCache) self.ApplyClean(actorId);
        }

        [Restores(MS, "TickInternal")]
        public static void TickInternal(MaintenanceSystem self) {
            var data = Inst(self);
            if (data == null || !data.Enabled) return;
            self.UpdateRepairModules();
            self.Data.ActorCache.Clear();
            BubbleMoundModule.Component.Components.GetActors(self.Data.ActorCache);
            using (MaintenanceSystem.__f_s_timeDecay().Auto()) {
                if (!IsTutorialMode()) {
                    for (int i = 0; i < MaintenanceSystem.TimeDecayNumCellsPerFrame; i++) self.IncrementalUpdateSingleCell();
                }
            }
            using (MaintenanceSystem.__f_s_moundProcessing().Auto()) {
                self.MoundSpawning();
                self.MoundDecay();
                self.UpdateCleaning();
            }
            self.UpdateDistribution();
            self.IncrementalCalculateDirtyCells();
            self.ValidateDirtyCells();
        }
    }
}
