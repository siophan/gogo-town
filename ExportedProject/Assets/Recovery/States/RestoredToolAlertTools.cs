using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions.Scheduling.Components;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Grids;
using Core.Managers;
using Core.Sim.Systems;
using Core.ToolActions;
using TA_ETask = Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager.ETask;
using TA_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using TA_PosC = Core.Actors.Modules.PositionModule.Component;
using TA_ToolC = Core.Actors.Modules.ToolModule.Component;
using TA_StationC = Core.Actors.Modules.ToolStationModule.Component;

namespace GGT.Recovery.States {
    // Core.ToolActions.ToolUtils (ISIL ToolUtils.txt): which tools belong to a tool station, where a tool can be docked,
    // and whether a worker holds / can reach / is already walking to a tool.
    public static class RestoredToolAlertTools {
        const string TU = "Core.ToolActions.ToolUtils";

        [Restores(TU, "GetLastDockedTools")]
        public static void GetLastDockedTools(int a_toolStationId, ref List<int> a_id, bool a_ignorePocketTools) {
            foreach (int toolId in TA_ToolC.Components.Actors.Keys) {
                if (!TA_ToolC.Components.TryGet(toolId, out TA_ToolC toolC)) continue;
                if (toolC.LastToolStationId != a_toolStationId) continue;
                if (a_ignorePocketTools && LimboComponent.Components.Has(toolId)) continue;
                a_id.Add(toolC.ActorId);
            }
        }

        [Restores(TU, "TryFindLastDockedTool")]
        public static bool TryFindLastDockedTool(int a_toolStationId, out int a_id, bool a_ignorePocketTools) {
            foreach (int toolId in TA_ToolC.Components.Actors.Keys) {
                if (!TA_ToolC.Components.TryGet(toolId, out TA_ToolC toolC)) continue;
                if (toolC.LastToolStationId != a_toolStationId) continue;
                if (a_ignorePocketTools && LimboComponent.Components.Has(toolId)) continue;
                a_id = toolC.ActorId;
                return true;
            }
            a_id = -1;
            return false;
        }

        [Restores(TU, "IsToolFree")]
        public static bool IsToolFree(int a_toolId) {
            if (!TA_ToolC.Components.TryGet(a_toolId, out TA_ToolC toolC)) return false;
            return toolC.InteractorId <= 0;
        }

        [Restores(TU, "TryFindDockForTool")]
        public static bool TryFindDockForTool(int a_toolId, out int a_dockId) {
            a_dockId = -1;
            if (!TA_ToolC.Components.TryGet(a_toolId, out TA_ToolC toolC)) return false;
            if (ToolStationModule.Components.TryGet(toolC.LastToolStationId, out TA_StationC lastStationC) && lastStationC.CanDock(a_toolId)) {
                a_dockId = toolC.LastToolStationId;
                return true;
            }
            foreach (int stationId in ToolStationModule.Components.Actors.Keys) {
                if (!TA_StationC.Components.TryGet(stationId, out TA_StationC stationC)) continue;
                if (!stationC.CanDock(a_toolId)) continue;
                a_dockId = stationId;
                return true;
            }
            return false;
        }

        [Restores(TU, "TryFindDockForTool")]
        public static bool TryFindDockForTool(int a_agentId, int a_toolId, HashSet<int> a_toolDocks, ref List<int> a_sortedDocks) {
            if (!TA_ToolC.Components.TryGet(a_toolId, out TA_ToolC toolC)) return false;
            int lastDock = -1;
            if (a_toolDocks.Contains(toolC.LastToolStationId)
                && ToolStationModule.Components.TryGet(toolC.LastToolStationId, out TA_StationC lastStationC)
                && lastStationC.CanDock(a_toolId))
                lastDock = toolC.LastToolStationId;
            foreach (int dockId in a_toolDocks) {
                if (!TA_StationC.Components.TryGet(dockId, out TA_StationC stationC)) continue;
                if (!stationC.CanDock(a_toolId)) continue;
                if (a_sortedDocks.Contains(dockId)) continue;
                if (dockId == lastDock) continue;
                a_sortedDocks.Add(dockId);
            }
            ActorUtils.SortByDistance(a_agentId, ref a_sortedDocks);
            if (lastDock > 0) a_sortedDocks.Insert(0, lastDock);
            return a_sortedDocks.Count > 0;
        }

        [Restores(TU, "IfHasToolOrToolAvailable")]
        public static bool IfHasToolOrToolAvailable(int a_agentId, HashSet<int> a_toolIds, out int a_currentToolId, ref List<int> a_availableTools) {
            a_currentToolId = -1;
            if (!ToolInteractorModule.Component.Components.TryGet(a_agentId, out ToolInteractorModule.Component interactorC)) return false;
            if (a_toolIds.Contains(interactorC.ToolActorId)) {
                a_currentToolId = interactorC.ToolActorId;
                return true;
            }
            TA_PosC agentPosC = PositionModule.Components.Get(a_agentId);
            TA_LevelPosition from = TA_PosC.__f_m_levelPosition(ref agentPosC);
            foreach (int toolId in a_toolIds) {
                if (!TA_ToolC.Components.TryGet(toolId, out TA_ToolC toolC)) continue;
                if (!toolC.CanPickUp) continue;
                if (!PositionModule.Components.TryGet(toolId, out TA_PosC toolPosC)) continue;
                ref TA_LevelPosition toolPos = ref TA_PosC.__f_m_levelPosition(ref toolPosC);
                GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[toolPos.Level.LevelIndex];
                if (grid == null) continue;
                // inlined Grid2D.TryGetCellAtWorldPos: the tool must stand on a cell of its grid
                if (!grid.TryGetCellAtWorldPos(toolPos.WorldPosition, out GridCell _)) continue;
                if (ToolUtils.IsWorkerMovingToUseTool(toolId)) continue;
                TA_LevelPosition to = toolPos;
                GridManager gridManager = SingletonManager<GridManager>.Instance;
                if (!gridManager.CanPathTo(ref from, ref to, 0, RoutingSystem.GetPartialPathMaxDistance(a_agentId), out int _)) continue;
                a_availableTools.Add(toolId);
            }
            return a_availableTools.Count > 0;
        }

        [Restores(TU, "IsWorkerMovingToUseTool")]
        public static bool IsWorkerMovingToUseTool(int a_toolId) {
            using (ThreadSafeListPool<int>.Get(out List<int> workers)) {
                IndustryWorkComponent.Components.GetActors(workers);
                foreach (int workerId in workers) {
                    IndustryWorkComponent workC = IndustryWorkComponent.Components.Get(workerId);
                    if (workC.CurrentTask != TA_ETask.ToolUse) continue;
                    if (!ScheduleModule.Component.Components.TryGet(workerId, out ScheduleModule.Component scheduleC)) continue;
                    if (scheduleC.ActiveLogicId <= 0) continue;
                    if (!LogicComponent.Components.TryGet(scheduleC.ActiveLogicId, out LogicComponent logicC)) continue;
                    if (logicC.OwnerId != a_toolId) continue;
                    return true;
                }
                return false;
            }
        }

        [Restores(TU, "GetActiveAndPendingToolUseCount")]
        public static int GetActiveAndPendingToolUseCount(HashSet<int> a_availableTools) {
            int count = 0;
            foreach (int toolId in a_availableTools) {
                if (TA_ToolC.Components.TryGet(toolId, out TA_ToolC toolC) && toolC.InteractorId > 0) {
                    count++;
                    continue;
                }
                if (ToolUtils.IsWorkerMovingToUseTool(toolId)) count++;
            }
            return count;
        }

        // ---- leaf predicates the queries above depend on (outside the ToolUtils type) ----

        // ISIL ToolStationModule_NestedType_Component.txt
        [Restores("Core.Actors.Modules.ToolStationModule/Component", "CanDock")]
        public static bool Station_CanDock(ref TA_StationC self, int a_toolId) {
            if (self.ToolId > 0) return false;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_toolId, out Actor tool)) return false;
            ToolActorType toolType = Actor.__f_m_actorType(tool) as ToolActorType;
            if (toolType == null) return false;
            ToolActorType[] validTypes = ToolStationModule.__f_m_validToolTypes(self.Source);
            if (validTypes != null && validTypes.Length > 0
                && !System.Linq.Enumerable.Contains(ToolStationModule.__f_m_validToolTypes(self.Source), toolType))
                return false;
            if (ToolStationModule.__f_m_lockTool(self.Source) && self.LockedToolId > 0) return self.LockedToolId == a_toolId;
            return true;
        }

        // ISIL ToolModule_NestedType_Component.txt
        [Restores("Core.Actors.Modules.ToolModule/Component", "get_CanPickUp")]
        public static bool Tool_get_CanPickUp(ref TA_ToolC self) {
            if (self.State != ToolModule.ToolState.NONE && self.State != ToolModule.ToolState.DOCKED) return false;
            return !LimboComponent.Components.Has(self.ActorId);
        }
    }
}
