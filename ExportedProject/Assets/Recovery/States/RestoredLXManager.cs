using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Cameras;
using Core.Debugging;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers.Common;
using Core.Player;
using Core.Tools.Extensions;
using Unity.Collections;
using UnityEngine;

namespace GGT.Recovery.States {
    // LX ("loxel") lighting data, translated from native code. The GPU side (LXDraw.CustomRenderPass) lives in
    // GGT.Recovery.Rendering.LXDriver; this file fills the per-grid loxel lists it uploads.
    //
    // Per frame:
    //   LXProbe.OnUpdate (day probes) / LightDataLXRadiosityInjectionSO.PostTick -> LXInjection.Apply
    //     -> LXManager.SetInjection -> AddInjectionLoxel                         (direct light sources)
    //   CameraManager.DoLateUpdate -> LXManager.ResetAllLXGridCullOp (once per frame)
    //     -> per camera LXManager.BeginUpdateGridData -> UpdateGridData -> AddGridLoxel
    //        (one loxel per LX-visible grid cell: GridCell.RadiosityColHeight = terrain LX colour + height)
    //   per camera begin (UpdateManager.DoPerCameraBegin) -> LXProbe.OnPerCameraBegin (night probes)
    //   GridManager.Grid.UpdateDirtyCell -> GridCell.UpdateRadiosityParams     (cell colour/height source)
    public static class RestoredLXManager {
        // ================= LXManager =================
        [Restores("Core.Managers.Common.LXManager", "GetLoxelGridOps")]
        public static List<LXManager.LoxelGridOps> LX_GetLoxelGridOps(LXManager self, GridManager.Grid a_gridRef) {
            if (!self.m_loxelGridOpsDict.TryGetValue(a_gridRef, out var ops)) {
                ops = new List<LXManager.LoxelGridOps>();
                self.m_loxelGridOpsDict.Add(a_gridRef, ops);
            }
            if (ops.Count == 0) ops.Add(new LXManager.LoxelGridOps());
            return ops;
        }

        [Restores("Core.Managers.Common.LXManager", "AddGridLoxel")]
        public static void LX_AddGridLoxel(LXManager self, List<LXManager.LoxelGridOps> a_gridOps, ref LXManager.Loxel a_loxel) {
            LXManager.LoxelGridOps target = null;
            foreach (var op in a_gridOps) {
                if (op.m_activeLoxelNum < LXManager.s_baseMaxOps) { target = op; break; }
            }
            if (target == null) {
                target = new LXManager.LoxelGridOps();
                a_gridOps.Add(target);
            }
            target.loxelGridData[target.m_activeLoxelNum++] = a_loxel;
        }

        [Restores("Core.Managers.Common.LXManager", "AddInjectionLoxel")]
        public static void LX_AddInjectionLoxel(LXManager self, GridManager.Grid a_destGrid, ref LXManager.Loxel a_loxel) {
            var ops = self.GetLoxelGridOps(a_destGrid);
            if (ops == null) return;
            LXManager.LoxelGridOps target = null;
            foreach (var op in ops) {
                if (op.m_injectionLoxelNum < LXManager.s_baseMaxOps) { target = op; break; }
            }
            if (target == null) {
                target = new LXManager.LoxelGridOps();
                ops.Add(target);
            }
            target.loxelInjectData[target.m_injectionLoxelNum++] = a_loxel;
        }

        [Restores("Core.Managers.Common.LXManager", "SetInjection")]
        public static void LX_SetInjection(LXManager self, GridManager.Grid a_destGrid, Vector3 a_worldPosition, Vector4 a_inputColorHeight) {
            self.ResetAllLXGridCullOp();
            Vector3 gridPos = GridHelper.UnityWorldToGridSpace(a_destGrid, a_worldPosition);
            if (0f > gridPos.x || gridPos.x >= a_destGrid.Width) return;
            if (0f > gridPos.z || gridPos.z >= a_destGrid.Height) return;
            int index = (int)gridPos.z * a_destGrid.Width + (int)gridPos.x;
            if (index < 0 || index >= a_destGrid.TotalCells) return;
            var loxel = new LXManager.Loxel { colorHeight = a_inputColorHeight, destIndex = index };
            self.AddInjectionLoxel(a_destGrid, ref loxel);
        }

        [Restores("Core.Managers.Common.LXManager", "CleanInactiveResources")]
        public static void LX_CleanInactiveResources(LXManager self) {
            if (self.m_loxelGridOpsDict.Count <= 0) return;
            using (ThreadSafeHashSetPool<GridManager.Grid>.Get(out HashSet<GridManager.Grid> inactive)) {
                foreach (var grid in self.m_loxelGridOpsDict.Keys)
                    if (!grid.IsActiveGrid()) inactive.Add(grid);
                foreach (var grid in inactive) self.m_loxelGridOpsDict.Remove(grid);
            }
        }

        [Restores("Core.Managers.Common.LXManager", "ResetAllLXGridCullOp")]
        public static void LX_ResetAllLXGridCullOp(LXManager self) {
            int frame = Time.frameCount;
            if (frame == self.m_lastFrameUpdate) return;
            self.m_lastFrameUpdate = frame;
            foreach (var ops in self.m_loxelGridOpsDict.Values) {
                foreach (var op in ops) {
                    // native: one 8-byte store clears both counters (inlined ResetLXGridCullOp)
                    op.m_activeLoxelNum = 0;
                    op.m_injectionLoxelNum = 0;
                }
            }
        }

        [Restores("Core.Managers.Common.LXManager", "BeginUpdateGridData")]
        public static void LX_BeginUpdateGridData(LXManager self, PlayerCamera a_camera) {
            self.ResetAllLXGridCullOp();
            using (LXManager.s_beginGridData.Auto()) {
                NativeParallelHashMap<int, int> visible = CameraGridCull.__f_m_visibleCells(PlayerCamera.__f_m_LXGridCull(a_camera));
                if (!visible.IsCreated || visible.IsEmpty) return;
                var grids = GridManager.Instance;
                if (grids == null) return;
                var localId = PlayerWrapper_Local.__bf_LocalId(a_camera.LocalSource);
                if (grids.m_activeGrids.TryGetValue(localId, out var grid))
                    self.UpdateGridData(visible, grid);
            }
        }

        [Restores("Core.Managers.Common.LXManager", "UpdateGridData")]
        public static void LX_UpdateGridData(LXManager self, NativeParallelHashMap<int, int> a_visibilityList, GridManager.Grid a_grid) {
            var ops = self.GetLoxelGridOps(a_grid);
            if (ops == null) return;
            if (!a_visibilityList.IsCreated || a_visibilityList.IsEmpty) return;
            GridCell[] cells = Grid2D<GridCell>.__f_m_cells(a_grid);
            foreach (var pair in a_visibilityList) {
                int index = pair.Key;
                if (index < 0 || index >= cells.Length) continue;
                var loxel = new LXManager.Loxel { colorHeight = cells[index].RadiosityColHeight, destIndex = index };
                self.AddGridLoxel(ops, ref loxel);
            }
        }

        // ================= GridCell radiosity source =================
        // RadiosityColHeight = (terrain LX colour, height). Height starts at the terrain height basis and is
        // raised by actors on the cell whose ActorType samples radiosity height.
        [Restores("Core.Grids.GridCell", "UpdateRadiosityParams")]
        public static void GridCell_UpdateRadiosityParams(ref GridCell self) {
            var terrain = GridCell.__bf_Terrain(ref self);
            Vector3 lx = terrain.m_colorLX_V3;
            self.RadiosityColHeight = new Vector4(lx.x, lx.y, lx.z, terrain.m_heightBasis);
            foreach (int actorId in GridCell.__bf_Actors(ref self)) {
                if (!ActorManager.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                if (GhostingModule.Component.Components.Has(actor.Id)) continue;
                ActorType type = actor.ActorType;
                switch (type.m_radiositySampleType) {
                    case ActorType.RadiositySampleType.NONE:
                        continue;
                    case ActorType.RadiositySampleType.ACTOR_SINGLE_HEIGHT:
                        self.RadiosityColHeight.w = Mathf.Max(self.RadiosityColHeight.w,
                            GridCell.__bf_Terrain(ref self).m_heightBasis + type.m_radiositySingleHeight);
                        continue;
                    case ActorType.RadiositySampleType.ACTOR_HEIGHT_WITH_CEL_OCCLUSION:
                        break;
                    default:
                        continue;
                }
                // Footprint sampling: the footprint rule on this cell decides whether the actor height applies.
                if (FootprintModule.Component.Components.TryGet(actor.Id, out FootprintModule.Component footprint)
                    && PositionModule.Component.TryGetGridPosition(actor.Id, out Vector2Int origin, out LevelData.Level _)) {
                    Vector2Int offset = GridCell.__bf_Coordinates(ref self) - origin;
                    foreach (var rule in footprint.TerrainRules) {
                        if (rule.Coordinate.x != offset.x || rule.Coordinate.y != offset.y) continue;
                        float height = rule.Data.OccludeRadiosityHeight
                            ? GridCell.__bf_Terrain(ref self).m_heightBasis
                            : GridCell.__bf_Terrain(ref self).m_heightBasis + type.m_radiositySingleHeight;
                        self.RadiosityColHeight.w = Mathf.Max(self.RadiosityColHeight.w, height);
                        return; // native returns here: the remaining actors on the cell are not sampled
                    }
                }
                self.RadiosityColHeight.w = Mathf.Max(self.RadiosityColHeight.w,
                    GridCell.__bf_Terrain(ref self).m_heightBasis + type.m_radiositySingleHeight);
            }
        }

        [Restores("Core.Actors.ActorType", "get_RadiositySampleTypeMode")]
        public static ActorType.RadiositySampleType ActorType_get_RadiositySampleTypeMode(ActorType self) => self.m_radiositySampleType;

        [Restores("Core.Actors.ActorType", "get_RadiositySingleHeight")]
        public static float ActorType_get_RadiositySingleHeight(ActorType self) => self.m_radiositySingleHeight;

        // ================= leaf dependencies =================
        [Restores("Core.Level.LevelData", "get_IsInterior")]
        public static bool LevelData_get_IsInterior(LevelData self) {
            if (self.m_enviro == null) return false;
            return self.m_enviro.m_isInterior;
        }

        [Restores("Core.Managers.Common.EnviroManager", "GetActiveEnviro")]
        public static EnviroDataSO Enviro_GetActiveEnviro(EnviroManager self, ELocalPlayerId a_playerId) {
            if (!PlayerManager.Instance.m_localPlayers.TryGetValue(a_playerId, out var wrapper)) return null;
            return PlayerEnviro.__f_m_activeEnviroData(wrapper.m_enviroModule);
        }

        // ================= LXInjection =================
        [Restores("LXInjection", "Set")]
        public static void LXInjection_Set(LXInjection self, Color a_color, float a_weight) {
            LXInjection.__f_m_opColHeight(self) = new Vector4(a_color.r * a_weight, a_color.g * a_weight, a_color.b * a_weight, 0f);
        }

        [Restores("LXInjection", "Set")]
        public static void LXInjection_Set(LXInjection self, Color a_color) {
            LXInjection.__f_m_opColHeight(self) = new Vector4(a_color.r, a_color.g, a_color.b, 0f);
        }

        // Native inlines LXManager.SetInjection here; calling it is the same code.
        [Restores("LXInjection", "Apply")]
        public static void LXInjection_Apply(LXInjection self, GridManager.Grid a_gridDest, Vector3 a_worldPosition) {
            LXManager.Instance.SetInjection(a_gridDest, a_worldPosition, LXInjection.__f_m_opColHeight(self));
        }

        // ================= LXProbe (local light sources) =================
        // Day probes (m_isNightLighting false) inject their colour every Update; night probes inject per camera,
        // scaled by the camera's day/night value unless they are always-on indoors.
        [Restores("LXProbe", ".ctor")]
        public static void LXProbe_Ctor(LXProbe self) {
            self.m_isNightLighting = true;
            self.m_alwaysOnIndoors = true;
            self.m_lxInjection = new LXInjection();
        }

        [Restores("LXProbe", "OnSetBindsInternal")]
        public static void LXProbe_OnSetBindsInternal(LXProbe self, bool a_isFreshlyCreated) {
            if (!PositionModule.Component.Components.TryGet(self.m_actorId, out PositionModule.Component position)) return;
            LevelData.Level level = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref position));
            self.m_gridRef = GridManager.Instance.m_indexToGrid[level.LevelIndex];
            if (GridManager.Instance.TryGetLevelData(level, out LevelData data))
                self.m_isInterior = data.IsInterior;
        }

        [Restores("LXProbe", "OnClearBindsInternal")]
        public static void LXProbe_OnClearBindsInternal(LXProbe self) {
            self.m_gridRef = null;
            self.m_isInterior = false;
        }

        static bool LXProbe_IsGhostCreate(LXProbe self) =>
            GhostingModule.Component.Components.TryGet(self.m_actorId, out GhostingModule.Component ghost) && ghost.IsCreateMode;

        [Restores("LXProbe", "OnEnable")]
        public static void LXProbe_OnEnable(LXProbe self) {
            if (LXProbe_IsGhostCreate(self)) return;
            if (!self.m_isNightLighting) {
                self.m_lxInjection.Set(self.m_color);
                var updates = UpdateManager.Instance;
                updates.Add(ref self.HandleGroup.m_updateHandle, self, updates.m_updates);
            } else {
                var updates = UpdateManager.Instance;
                updates.Add(ref self.HandleGroup.m_perCameraBeginsHandle, self, updates.m_perCameraBegins);
            }
        }

        [Restores("LXProbe", "OnDisable")]
        public static void LXProbe_OnDisable(LXProbe self) {
            if (LXProbe_IsGhostCreate(self)) return;
            var updates = UpdateManager.Instance;
            if (!self.m_isNightLighting) updates.Remove(ref self.HandleGroup.m_updateHandle, updates.m_updates);
            else updates.Remove(ref self.HandleGroup.m_perCameraBeginsHandle, updates.m_perCameraBegins);
        }

        [Restores("LXProbe", "OnUpdate")]
        public static void LXProbe_OnUpdate(LXProbe self) {
            if (self.m_actorId <= 0) return;
            if (!PositionModule.Component.Components.TryGet(self.m_actorId, out PositionModule.Component position)) {
                Log.Error("ERROR: could not update LXProbe with pos module");
                return;
            }
            LevelData.Level level = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref position));
            var grid = GridManager.Instance.m_indexToGrid[level.LevelIndex];
            self.m_lxInjection.Apply(grid, self.transform.position);
        }

        [Restores("LXProbe", "OnPerCameraBegin")]
        public static void LXProbe_OnPerCameraBegin(LXProbe self, PlayerCamera a_playerCamera) {
            if (self.m_actorId <= 0) return;
            var shared = PlayerCamera.__f_m_sharedRenderParamsInstance(a_playerCamera);
            if (self.m_gridRef == null) {
                Log.Error("ERROR: could not update LXProbe with pos module");
                return;
            }
            float scale = self.m_alwaysOnIndoors && self.m_isInterior ? 1f : shared.m_timeOfDayParams.dayNightValue;
            self.m_lxInjection.Set(self.m_color * scale);
            self.m_lxInjection.Apply(self.m_gridRef, self.transform.position);
        }

        // ================= LightDataLXRadiosityInjectionSO (light-mod driven injection) =================
        [Restores("LightDataLXRadiosityInjectionSO", ".ctor")]
        public static void LightDataLX_Ctor(LightDataLXRadiosityInjectionSO self) {
            self.m_lxInjection = new LXInjection();
        }

        [Restores("LightDataLXRadiosityInjectionSO", "get_m_orderOfOperation")]
        public static int LightDataLX_get_m_orderOfOperation(LightDataLXRadiosityInjectionSO self) => 100;

        [Restores("LightDataLXRadiosityInjectionSO", "PostTick")]
        public static void LightDataLX_PostTick(LightDataLXRadiosityInjectionSO self, LightMod a_lightMod, float a_timeDelta, float a_instanceRandVal) {
            if (!a_lightMod.enabled || !a_lightMod.ModVals.bEnabled) return;
            if (a_lightMod.m_gridRef == null) {
                string message = string.Format("ERROR: could not update LX a_lightMod with pos module on ActorID {0}, {1}",
                    a_lightMod.m_actorId, a_lightMod.gameObject.GetFullName());
                Log.Error(message, a_lightMod.transform);
                return;
            }
            self.m_lxInjection.Set(a_lightMod.ModVals.color, a_lightMod.ModVals.intensity * self.m_weightAmount);
            Vector3 position = a_lightMod.m_lightRef.transform.TransformPoint(self.m_posOffset);
            self.m_lxInjection.Apply(a_lightMod.m_gridRef, position);
        }
    }
}
