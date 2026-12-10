using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.GameLogic;
using Core.GameLogic.Variables;
using Core.Grids;
using Core.Level;
using Core.Maintenance.Logic;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim.Systems;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using InstData = Core.Sim.Systems.MaintenanceSystem.InstData;

namespace GGT.Recovery.States {
    // par6 "dirty" area, part A: Core.Maintenance.Logic.LogicElement_GetClosestDirtyPosition::Execute (janitor NPC search).
    public static class P6DirtyA {
        // Native: 0x18120c270 (LogicComponent instantiation). Walks every level with dirty cells, keeps the reachable dirty
        // cell with the smallest grid distance to the agent, writes a stand position half a cell back towards the agent and
        // the cell index to the blackboard, and books the cell in PendingCleans.
        [Restores("Core.Maintenance.Logic.LogicElement_GetClosestDirtyPosition", "Execute")]
        public static bool GetClosestDirty_Execute<T>(LogicElement_GetClosestDirtyPosition self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            InstData inst = MaintenanceSystem.Instance.Data as InstData;
            LevelPosition best = default;
            int bestDistance = int.MaxValue;
            int bestCell = -1;
            PositionModule.Component agentPos = PositionModule.Component.Components.Get(a_owner.Agent);
            foreach (LevelData.Level level in InstData.__f_m_dirtyCells(inst).Keys) {
                using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> cells)) {
                    inst.FilteredDirtyCells(a_owner.Agent, level, ref cells);
                    GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[level.LevelIndex];
                    foreach (int cellIndex in cells) {
                        GridCell cell = Grid2D<GridCell>.__f_m_cells(grid)[cellIndex];
                        LevelPosition candidate = new LevelPosition(cell.WorldPosition, level); // approx: inlined LevelPosition(Vector3, Level) ctor (restored helper does the same)
                        if (GridHelper.TryGetDistance(PositionModule.Component.__f_m_levelPosition(ref agentPos), candidate, out int distance)
                            && distance < bestDistance) {
                            bestDistance = distance;
                            bestCell = cellIndex;
                            best = candidate;
                        }
                    }
                }
            }
            if (bestCell == -1) {
                a_success = false;
                return true;
            }
            // inlined LevelPosition.WorldPosition
            Vector3 bestWorld = LevelPosition.__f_m_localOffsetRotation(ref best) == 0
                ? LevelPosition.__bf_RawWorldPosition(ref best)
                : LevelPosition.__bf_RotatedWorldPosition(ref best);
            Vector3 target = new Vector3(bestWorld.x + 0.5f, bestWorld.y + 0f, bestWorld.z + 0.5f);
            PositionModule.Component agentNow = PositionModule.Component.Components.Get(a_owner.Agent);
            LevelPosition agentLevelPos = PositionModule.Component.__f_m_levelPosition(ref agentNow);
            Vector3 agentWorld = LevelPosition.__f_m_localOffsetRotation(ref agentLevelPos) == 0
                ? LevelPosition.__bf_RawWorldPosition(ref agentLevelPos)
                : LevelPosition.__bf_RotatedWorldPosition(ref agentLevelPos);
            // inlined Vector3.normalized (magnitude > 1e-05f, else Vector3.zero)
            Vector3 delta = target - agentWorld;
            float magnitude = Vector3.Magnitude(delta);
            Vector3 direction = magnitude > 1E-05f ? delta / magnitude : Vector3.zero;
            Vector3 stand = new Vector3(-direction.x * 0.5f + target.x, -direction.y * 0.5f + target.y, -direction.z * 0.5f + target.z);
            LevelData.Level bestLevel = LevelPosition.__f_m_level(ref best);
            LevelPosition standPos = new LevelPosition(stand, bestLevel); // approx: inlined LevelPosition(Vector3, Level) ctor (restored helper does the same)
            a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_GetClosestDirtyPosition.__f_m_targetPosition(self)), standPos);
            a_owner.Blackboard.SetValue<int>(VariableRef.__f_m_guid(LogicElement_GetClosestDirtyPosition.__f_m_targetCellIndex(self)), bestCell);
            inst.PendingCleans.TryAdd(bestLevel, new HashSet<int>());
            inst.PendingCleans[bestLevel].Add(bestCell);
            a_success = true;
            return true;
        }
    }
}
