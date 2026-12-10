using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors.ActionStage.Logic;
using Core.Actors.Modules;
using Core.Actors.Modules.FluxOperations;
using Core.Common;
using Core.GameLogic;
using Core.GameLogic.Logic.Comparisons;
using Core.GameLogic.Logic.Conditions;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Nesting;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using C_PosC = Core.Actors.Modules.PositionModule.Component;
using C_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using C_FootC = Core.Actors.Modules.FootprintModule.Component;
using C_MoveC = Core.Actors.Modules.MoveableModule.Component;

namespace GGT.Recovery.States {
    // Pass 4, area "logic": JumpAway, the stage group's ClearStateData, the global action GUID check and the editor
    // text / GUI members of the logic elements and conditions.
    public static class P4LogicC {
        const string EL = "Core.GameLogic.Logic.Elements.";
        const string JA = EL + "LogicElement_JumpAway";
        const string LEB = EL + "LogicElementBase";
        const string LCE = "Core.GameLogic.Logic.Conditions.LogicConditionElement";

        // inlined LevelPosition.WorldPosition
        static Vector3 World(ref C_LevelPosition a_pos) =>
            C_LevelPosition.__f_m_localOffsetRotation(ref a_pos) == 0
                ? C_LevelPosition.__bf_RawWorldPosition(ref a_pos)
                : C_LevelPosition.__bf_RotatedWorldPosition(ref a_pos);

        // ================================================================ LogicElement_JumpAway

        [Restores(JA, ".ctor")]
        public static void JumpAway_Ctor(LogicElement_JumpAway self) {
            LogicElement_JumpAway.__f_m_actorSource(self) = new VariableActor.Ref();
            LogicElement_JumpAway.__f_m_actorTarget(self) = new VariableActor.Ref();
            LogicElement_JumpAway.__f_m_distance(self) = 1f;
        }

        // Shared walk of both terrain checks: the terrain of each cell under the target actor's footprint is tested
        // against a_types; a_found is the result on the first hit, a_notFound when no cell matched.
        static bool JumpAway_FootprintTerrain(int a_actor, C_FootC a_footC, C_PosC a_posC, GridManager.Grid a_grid, TerrainType[] a_types,
            bool a_found, bool a_notFound) {
            C_LevelPosition levelPos = C_PosC.__f_m_levelPosition(ref a_posC);
            Vector3 world = World(ref levelPos);
            // inlined world position -> clamped cell index
            float cx = Mathf.Clamp(world.x, 0f, (float)(a_grid.Width - 1));
            float cy = Mathf.Clamp(world.z, 0f, (float)(a_grid.Height - 1));
            int index = (int)cy * a_grid.Width + (int)cx;
            if (index < 0 || index >= a_grid.TotalCells) return false;
            int y = Mathf.FloorToInt((float)index / (float)a_grid.Width);
            int x = index - y * a_grid.Width;
            foreach (Vector2Int offset in a_footC.Footprint) {
                float fx = Mathf.Clamp((float)(offset.x + x), 0f, (float)(a_grid.Width - 1));
                float fy = Mathf.Clamp((float)(offset.y + y), 0f, (float)(a_grid.Height - 1));
                int cellIndex = (int)fy * a_grid.Width + (int)fx;
                if (cellIndex < 0 || cellIndex >= a_grid.TotalCells) continue;
                if (!a_grid.TryGetCellAtIndex(cellIndex, out GridCell cell)) continue;
                if (a_types.Contains(cell.Terrain)) return a_found;
            }
            return a_notFound;
        }

        // True when no include list is set, or the target actor's footprint touches one of the listed terrains.
        [Restores(JA, "IsSourceIncludeTerrainTypesValid")]
        public static bool JumpAway_IsSourceIncludeTerrainTypesValid<T>(LogicElement_JumpAway self, T a_owner) where T : ILogicOwner {
            TerrainType[] types = LogicElement_JumpAway.__f_m_sourceAgentsOnWalkableTypes(self);
            if (types == null || types.Length == 0) return true;
            int actor = LogicElement_JumpAway.__f_m_actorTarget(self).GetValue(a_owner);
            if (actor <= 0) return false;
            if (!C_FootC.Components.TryGet(actor, out C_FootC footC)) return false;
            if (!C_PosC.Components.TryGet(actor, out C_PosC posC)) return false;
            C_LevelPosition levelPos = C_PosC.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[C_LevelPosition.__f_m_level(ref levelPos).LevelIndex];
            if (grid == null) return false;
            return JumpAway_FootprintTerrain(actor, footC, posC, grid, types, true, false);
        }

        // True when no exclude list is set, or the target actor's footprint touches none of the listed terrains.
        [Restores(JA, "IsSourceExcludeTerrainTypesValid")]
        public static bool JumpAway_IsSourceExcludeTerrainTypesValid<T>(LogicElement_JumpAway self, T a_owner) where T : ILogicOwner {
            TerrainType[] types = LogicElement_JumpAway.__f_m_ignoreSourceAgentsOnWalkableTypes(self);
            if (types == null) return true;
            if (types.Length == 0) return true;
            int actor = LogicElement_JumpAway.__f_m_actorTarget(self).GetValue(a_owner);
            if (actor < 1) return false;
            if (!C_FootC.Components.TryGet(actor, out C_FootC footC)) return true;
            if (!C_PosC.Components.TryGet(actor, out C_PosC posC)) return true;
            C_LevelPosition levelPos = C_PosC.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[C_LevelPosition.__f_m_level(ref levelPos).LevelIndex];
            if (grid == null) return false;
            return JumpAway_FootprintTerrain(actor, footC, posC, grid, types, false, true);
        }

        [Restores(JA, "CanExecute")]
        public static bool JumpAway_CanExecute<T>(LogicElement_JumpAway self, T a_owner) where T : ILogicOwner {
            if (!self.IsSourceIncludeTerrainTypesValid(a_owner)) return false;
            return self.IsSourceExcludeTerrainTypesValid(a_owner);
        }

        // The target actor jumps m_distance further along the line source -> target (optionally snapped to the best
        // reachable cell), with an optional look-at for either actor.
        [Restores(JA, "Execute")]
        public static bool JumpAway_Execute<T>(LogicElement_JumpAway self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            int source = LogicElement_JumpAway.__f_m_actorSource(self).GetValue(a_owner);
            int target = LogicElement_JumpAway.__f_m_actorTarget(self).GetValue(a_owner);
            if (source < 1 || target < 1) {
                a_success = false;
                return true;
            }
            if (!C_PosC.Components.TryGet(source, out C_PosC sourcePosC)) {
                a_success = false;
                return true;
            }
            if (!C_PosC.Components.TryGet(target, out C_PosC targetPosC)) {
                a_success = false;
                return true;
            }
            C_LevelPosition sourcePos = C_PosC.__f_m_levelPosition(ref sourcePosC);
            C_LevelPosition targetPos = C_PosC.__f_m_levelPosition(ref targetPosC);
            Vector3 sourceWorld = World(ref sourcePos);
            Vector3 targetWorld = World(ref targetPos);
            Vector3 direction = new Vector3(targetWorld.x - sourceWorld.x, 0f, targetWorld.z - sourceWorld.z).normalized;
            Vector3 offset = direction * LogicElement_JumpAway.__f_m_distance(self);
            C_LevelPosition jumpPos = new C_LevelPosition(targetWorld + offset, C_LevelPosition.__f_m_level(ref targetPos));
            C_LevelPosition finalPos = jumpPos;
            if (LogicElement_JumpAway.__f_m_nearestWalkableTarget(self)) {
                GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[C_LevelPosition.__f_m_level(ref targetPos).LevelIndex];
                if (grid != null) {
                    if (grid.TryGetBestHitPos(targetPos, out jumpPos, new Vector2(offset.x, offset.z))) finalPos = jumpPos;
                    else finalPos = targetPos;
                }
            }
            LogicElement_JumpAway.EDirection lookDirection = LogicElement_JumpAway.__f_m_direction(self);
            if (lookDirection != LogicElement_JumpAway.EDirection.Unchanged) {
                if (lookDirection == LogicElement_JumpAway.EDirection.LookAtTarget && C_MoveC.Components.TryGet(target, out C_MoveC targetMoveC)) {
                    // inlined MoveableModule.Component.SetLookAt
                    C_MoveC.__f_m_lookAtInput(ref targetMoveC) = sourceWorld;
                    targetMoveC.m_moveType = C_MoveC.MoveType.LOOKAT;
                    targetMoveC.LookState = C_MoveC.ELookState.InProgress;
                    C_MoveC.Components.Commit(targetMoveC, true);
                } else if (LogicElement_JumpAway.__f_m_direction(self) == LogicElement_JumpAway.EDirection.LookAtOrigin
                           && C_MoveC.Components.TryGet(source, out C_MoveC sourceMoveC)) {
                    C_MoveC.__f_m_lookAtInput(ref sourceMoveC) = targetWorld;
                    sourceMoveC.m_moveType = C_MoveC.MoveType.LOOKAT;
                    sourceMoveC.LookState = C_MoveC.ELookState.InProgress;
                    C_MoveC.Components.Commit(sourceMoveC, true);
                }
            }
            if (!LogicElement_JumpAway.__f_m_useCustomFluxParams(self)) FluxOp_Jump.Create(target);
            else FluxOp_Jump.Create(target, LogicElement_JumpAway.__f_m_customFluxParams(self), 0f);
            C_PosC.SetPosition(target, finalPos, true, false, false);
            if (LogicElement_JumpAway.__f_m_dropHeldItems(self)) HoldModule.Component.TerminateHold(target, false);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElementGroup_Stage

        // LogicElementGroup_Stage.ClearStateData<T>: the identical helper lives in P4ActorsCB (StageGroup_ClearStateData).

        // ================================================================ GlobalVars_Logic

        [Restores("Core.GameLogic.GlobalVars_Logic", "CheckIfDirty")]
        public static bool GlobalVars_CheckIfDirty(GlobalVars_Logic self) {
            List<int> used = new List<int>();
            bool a = ValidationHelper.ValidateGUID(ref self.PickUpAction.GUID, ref used);
            bool b = ValidationHelper.ValidateGUID(ref self.Storage_Take.GUID, ref used);
            bool c = ValidationHelper.ValidateGUID(ref self.Storage_Place.GUID, ref used);
            bool d = ValidationHelper.ValidateGUID(ref self.Storage_Sort.GUID, ref used);
            bool e = ValidationHelper.ValidateGUID(ref self.ForageAction.GUID, ref used);
            bool f = ValidationHelper.ValidateGUID(ref self.LootAction.GUID, ref used);
            bool g = ValidationHelper.ValidateGUID(ref self.ManageAction.GUID, ref used);
            bool h = ValidationHelper.ValidateGUID(ref self.Maker_Place.GUID, ref used);
            bool i = ValidationHelper.ValidateGUID(ref self.Maker_Take.GUID, ref used);
            bool j = ValidationHelper.ValidateGUID(ref self.ActionStage_Join.GUID, ref used);
            bool k = ValidationHelper.ValidateGUID(ref self.ActionStage_Cancel.GUID, ref used);
            bool l = ValidationHelper.ValidateGUID(ref self.ActionStage_Begin.GUID, ref used);
            bool m = ValidationHelper.ValidateGUID(ref self.CollectTreasureAction.GUID, ref used);
            return a | b | c | d | e | f | g | h | i | j | k | l | m;
        }

        // ================================================================ editor text

        [Restores(LEB, "get_ElementEditorTitle")]
        public static string LogicElementBase_get_ElementEditorTitle(LogicElementBase self) {
            string typeName = self.GetType().GetFriendlyName();
            return string.Concat("[", typeName, "] ", string.IsNullOrEmpty(self.ElementEditorDescription) ? "" : self.ElementEditorDescription);
        }

        [Restores(LEB, "DebugLogPrefix")]
        public static string LogicElementBase_DebugLogPrefix<T>(T a_owner) where T : ILogicOwner =>
            string.Format("[{0}] [A:{1}/O:{2}]", a_owner.LogicComponentId, a_owner.Agent, a_owner.Owner);

        [Restores("Core.GameLogic.Logic.Comparisons.IntComparison", "ToString")]
        public static string IntComparison_ToString(IntComparison self) => string.Format("{0} {1}", self.ComparisonType, self.Target);

        [Restores("Core.GameLogic.Variables.VariableRef`1", "ToString")]
        public static string VariableRefT_ToString<T>(VariableRef<T> self) {
            if (VariableRef.__f_m_useBlackboard(self)) return string.Format("Blackboard : {0}", VariableRef.__f_m_guid(self));
            if ((object)VariableRef<T>.__f_m_value(self) is ScriptableObjectWithGUID asset) {
                // inlined UID validity check
                long[] data = UID.__f_m_data(ref asset.GUID);
                if (data == null || data.Length != 2 || data[0] == 0 || data[1] == 0) return "Invalid UID";
                return asset.name;
            }
            return VariableRef<T>.__f_m_value(self).ToString();
        }

        // ================================================================ LogicConditionElement (editor GUI)

        [Restores(LCE, "GUI_DrawState")]
        public static void Condition_GUI_DrawState(LogicConditionElement self, Rect a_rect, UID a_runtimeSource) { }

        [Restores(LCE, "GUI_DrawGUI")]
        public static void Condition_GUI_DrawGUI(LogicConditionElement self, INestedElementGroup a_parent, Rect a_rect, ref bool a_isDirty,
            bool a_isExpanded) => self.GUI_DrawGUIInternal(a_rect, ref a_isDirty);

        [Restores(LCE, "GUI_DrawGUIInternal")]
        public static void Condition_GUI_DrawGUIInternal(LogicConditionElement self, Rect a_rect, ref bool a_isDirty) {
            float[] sizes = new float[2];
            sizes[0] = 100f;
            Rect[] rects = GUIHelper.GetHorizontalRects(a_rect, 5f, sizes);
            self.Target = (LogicConditionElement.ETarget)GUIHelper.EditorSafePopup(rects[0], self.Target);
            self.GUI_DrawGUIContentInternal(rects[1], ref a_isDirty);
        }

        [Restores(LCE, "GUI_DrawGUIContentInternal")]
        public static void Condition_GUI_DrawGUIContentInternal(LogicConditionElement self, Rect a_rect, ref bool a_isDirty) =>
            GUIHelper.Label(a_rect, self.GetType().Name);

        // The invert toggle and, for every element but the first of its group, the and / or operation.
        [Restores(LCE, "GUI_DrawOptions")]
        public static void Condition_GUI_DrawOptions(LogicConditionElement self, ref Rect a_rect, float a_buttonSize, INestedElementGroup a_parent,
            ref bool a_isDirty) {
            Rect optionsRect = new Rect(a_rect.x, a_rect.y, 80f, a_rect.height);
            float[] sizes = new float[2];
            sizes[0] = a_buttonSize;
            Rect[] rects = GUIHelper.GetHorizontalRects(optionsRect, 5f, sizes);
            if (GUIHelper.Button(rects[0], self.Invert ? "!" : "")) {
                self.Invert = !self.Invert;
                a_isDirty = true;
            }
            if (a_parent != null && a_parent.IndexOf(self) != 0) {
                LogicConditionElement.EOperation previous = self.Operation;
                self.Operation = (LogicConditionElement.EOperation)GUIHelper.EditorSafePopup(rects[1], previous);
                if (previous != self.Operation) a_isDirty = true;
            }
            a_rect.width -= 85f;
            a_rect.x += 85f;
        }

        [Restores(LCE + "_Agent", "GUI_DrawGUIInternal")]
        public static void ConditionAgent_GUI_DrawGUIInternal(LogicConditionElement_Agent self, Rect a_rect, ref bool a_isDirty) =>
            self.GUI_DrawGUIContentInternal(a_rect, ref a_isDirty);

        [Restores(LCE + "_Owner", "GUI_DrawGUIInternal")]
        public static void ConditionOwner_GUI_DrawGUIInternal(LogicConditionElement_Owner self, Rect a_rect, ref bool a_isDirty) =>
            self.GUI_DrawGUIContentInternal(a_rect, ref a_isDirty);
    }
}
