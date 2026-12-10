using System;
using System.Collections;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Calendar;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Sim;
using Core.Sim.Systems;
using Core.Vegetation;
using UnityEngine;

namespace GGT.Recovery.States {
    // EnviroDataSO (wildlife critter pick), Core.Sim.Systems.VegetationSystem and Core.Sim.SimActorQueue
    // (isil-annotated EnviroDataSO.txt, VegetationSystem.txt, SimActorQueue.txt + objdis).
    public static class R8ProduceSim {
        // ---------------- EnviroDataSO ----------------

        [Restores("EnviroDataSO", ".ctor")]
        public static void EnviroDataSO_Ctor(EnviroDataSO self) {
            self.m_lxEdgeColor = new Color(0f, 0f, 0f, 1f);
        }

        [Restores("EnviroDataSO", "get_DisableCritters")]
        public static bool EnviroDataSO_get_DisableCritters(EnviroDataSO self) => self.wildLifeActors.Length == 0;

        // Starts at a random critter and walks the array once, returning the first whose time window is active and
        // whose spawn terrain group (if any) contains the destination terrain.
        [Restores("EnviroDataSO", "GetRandomWildlifeAsset")]
        public static PooledAgentActorType EnviroDataSO_GetRandomWildlifeAsset(EnviroDataSO self, TerrainType a_terrainTypeDest) {
            if (self.wildLifeActors.Length == 0) return null;
            int index = UnityEngine.Random.Range(0, self.wildLifeActors.Length);
            for (int i = 0; i < self.wildLifeActors.Length; i++) {
                index = (index + 1) % self.wildLifeActors.Length;
                WildlifeActorModule module = self.wildLifeActors[index].GetModule<WildlifeActorModule>();
                if (module.m_validInTimeWindow != null
                    && !SingletonManager<CalendarManager>.Instance.IsInTimeWindow(module.m_validInTimeWindow)) continue;
                if (module.m_validSpawnTerrainType == null) return self.wildLifeActors[index];
                TerrainType[] tiles = module.m_validSpawnTerrainType.Tiles;
                for (int t = 0; t < tiles.Length; t++) {
                    if (tiles[t] == a_terrainTypeDest) return self.wildLifeActors[index];
                }
            }
            return null;
        }

        // ---------------- VegetationSystem ----------------

        const string VS = "Core.Sim.Systems.VegetationSystem";

        // No base call natively.
        [Restores(VS, "ResetSystemInternal")]
        public static void Vegetation_ResetSystemInternal(VegetationSystem self) {
            VegetationSystem.__f_m_prevLevel(self) = default;
            VegetationSystem.__f_m_lastCellIndex(self) = -1;
            VegetationSystem.__f_m_levelVisitedCache(self).Clear();
        }

        // A level seen for the first time is processed whole; afterwards one cell per tick.
        [Restores(VS, "TickInternal")]
        public static void Vegetation_TickInternal(VegetationSystem self) {
            if (!SingletonManager<GridManager>.Instance.HasActiveGrids()) return;
            foreach (GridManager.Grid grid in SingletonManager<GridManager>.Instance.m_activeGrids.Values) {
                if (grid == null) continue;
                LevelData.Level level = Grid2D.__f_m_level(grid);
                if (level.LevelIndex != VegetationSystem.__f_m_prevLevel(self).LevelIndex
                    && !VegetationSystem.__f_m_levelVisitedCache(self).Contains(level.LevelIndex)) {
                    VegetationSystem.__f_m_levelVisitedCache(self).Add(level.LevelIndex);
                    VegetationSystem.__f_m_prevLevel(self) = level;
                    self.ProcessWholeLevel(grid, level);
                } else {
                    self.ProcessNextCell(grid, level);
                }
            }
        }

        [Restores(VS, "ProcessWholeLevel")]
        public static void Vegetation_ProcessWholeLevel(VegetationSystem self, GridManager.Grid a_grid, LevelData.Level a_level) {
            GridCell[] cells = Grid2D<GridCell>.__f_m_cells(a_grid);
            for (int i = 0; i < cells.Length; i++) self.ProcessCell(cells[i], a_level);
        }

        [Restores(VS, "ProcessNextCell")]
        public static void Vegetation_ProcessNextCell(VegetationSystem self, GridManager.Grid a_grid, LevelData.Level a_level) {
            VegetationSystem.__f_m_lastCellIndex(self)++;
            GridCell[] cells = Grid2D<GridCell>.__f_m_cells(a_grid);
            if (VegetationSystem.__f_m_lastCellIndex(self) >= cells.Length) VegetationSystem.__f_m_lastCellIndex(self) = 0;
            self.ProcessCell(Grid2D<GridCell>.__f_m_cells(a_grid)[VegetationSystem.__f_m_lastCellIndex(self)], a_level);
        }

        [Restores(VS, "ProcessCell")]
        public static void Vegetation_ProcessCell(VegetationSystem self, GridCell a_cell, LevelData.Level a_level) {
            Vector2Int coords = a_cell.Coordinates;
            var levelPosition = new PositionModule.Component.LevelPosition(new Vector3(coords.x, 0f, coords.y), a_level);
            VegetationRules rules = VegetationSystem.__f_m_rules(self);
            VegetationRules.Rule[] ruleList = rules.m_rules;
            for (int i = 0; i < ruleList.Length; i++) rules.TryAdd(ruleList[i], a_cell, levelPosition);
        }

        // Removes vegetation of every rule whose terrain list no longer contains the cell's terrain.
        [Restores(VS, "RemoveIfNecessary")]
        public static void Vegetation_RemoveIfNecessary(VegetationSystem self, GridCell a_cell, LevelData.Level a_level) {
            VegetationRules rules = VegetationSystem.__f_m_rules(self);
            VegetationRules.Rule[] ruleList = rules.m_rules;
            for (int i = 0; i < ruleList.Length; i++) {
                VegetationRules.Rule rule = ruleList[i];
                if (!((IList)rule.TerrainTypes).Contains(a_cell.Terrain)) rules.TryRemove(rule, a_cell);
            }
        }

        // ---------------- SimActorQueue ----------------

        const string Q = "Core.Sim.SimActorQueue";

        [Restores(Q, ".ctor")]
        public static void Queue_Ctor(SimActorQueue self) {
            SimActorQueue.__f_m_queuedActorIds(self) = new HashSet<int>();
            SimActorQueue.__f_m_queue(self) = new Queue<int>();
        }

        [Restores(Q, "GetAmountToProcess")]
        public static int Queue_GetAmountToProcess(SimActorQueue self, int a_minAmount, float a_divisor) {
            if (a_divisor <= 0f) throw new Exception("Don't use 0 you silly goose");
            int amount = Mathf.FloorToInt(SimActorQueue.__f_m_queue(self).Count / a_divisor);
            if (a_minAmount > amount) amount = a_minAmount;
            int count = SimActorQueue.__f_m_queue(self).Count;
            return amount < 0 ? 0 : (amount > count ? count : amount);
        }

        [Restores(Q, "GetAmountToProcess")]
        public static int Queue_GetAmountToProcess(SimActorQueue self, int a_minAmount) {
            int count = SimActorQueue.__f_m_queue(self).Count;
            return a_minAmount < 0 ? 0 : (a_minAmount > count ? count : a_minAmount);
        }

        [Restores(Q, "AddNewToQueue")]
        public static void Queue_AddNewToQueue<T>(SimActorQueue self, Dictionary<int, T> a_list) where T : IActorComponent {
            foreach (int id in a_list.Keys) {
                if (SimActorQueue.__f_m_queuedActorIds(self).Add(id)) SimActorQueue.__f_m_queue(self).Enqueue(id);
            }
        }

        [Restores(Q, "AddNewToQueue")]
        public static void Queue_AddNewToQueue(SimActorQueue self, List<int> a_list) {
            foreach (int id in a_list) {
                if (SimActorQueue.__f_m_queuedActorIds(self).Add(id)) SimActorQueue.__f_m_queue(self).Enqueue(id);
            }
        }

        [Restores(Q, "TryGetNext")]
        public static bool Queue_TryGetNext(SimActorQueue self, out int a_id) {
            Queue<int> queue = SimActorQueue.__f_m_queue(self);
            if (queue.Count == 0) {
                a_id = 0;
                return false;
            }
            a_id = queue.Dequeue();
            SimActorQueue.__f_m_queuedActorIds(self).Remove(a_id);
            return true;
        }

        [Restores(Q, "Add")]
        public static void Queue_Add(SimActorQueue self, int a_id) {
            if (SimActorQueue.__f_m_queuedActorIds(self).Add(a_id)) SimActorQueue.__f_m_queue(self).Enqueue(a_id);
        }

        [Restores(Q, "Clear")]
        public static void Queue_Clear(SimActorQueue self) {
            SimActorQueue.__f_m_queue(self).Clear();
            SimActorQueue.__f_m_queuedActorIds(self).Clear();
        }
    }
}
