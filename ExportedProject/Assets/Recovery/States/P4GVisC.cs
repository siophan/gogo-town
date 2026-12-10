using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Cameras;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Options;
using Core.Visuals.Types;
using UnityEngine;
using Dyn = ActorVisualDynamic;
using FootC = Core.Actors.Modules.FootprintModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using PosC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States {
    // ActorVisualDynamic: the visual of footprint-defined actors (zones / dynamic areas). Builds floor cells for the
    // footprint and corner / mid poles (or buoys on water) along the actor's bounds edges from small object pools, tints
    // the floor with the actor colour and hides "build mode only" renderers per camera.
    // Translated from the native disassembly (objdis).
    public static class P4GVisC {
        const string D = "ActorVisualDynamic";
        const string P = "ActorVisualDynamic/Pool";
        const string PCD = "ActorVisualDynamic/PerCameraDraw";

        static LevelData.Level LevelOf(ref PosC a_posC) => LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref a_posC));

        // ---------------------------------------------------------------- Pool
        [Restores(P, ".ctor")]
        public static void Pool_Ctor(Dyn.Pool self) {
            Dyn.Pool.__f_m_active(self) = new List<GameObject>();
            Dyn.Pool.__f_m_pool(self) = new List<GameObject>();
        }

        [Restores(P, "get_IsValid")]
        public static bool Pool_get_IsValid(Dyn.Pool self) {
            if (Dyn.Pool.__f_m_prefab(self) == null) return false;
            return Dyn.Pool.__f_m_parent(self) != null;
        }

        [Restores(P, "Init")]
        public static void Pool_Init(Dyn.Pool self) {
            if (!Dyn.Pool.__f_m_init(self)) Dyn.Pool.__f_m_init(self) = true;
        }

        // Native inlines Init.
        [Restores(P, "Clear")]
        public static void Pool_Clear(Dyn.Pool self) {
            if (!Dyn.Pool.__f_m_init(self)) Dyn.Pool.__f_m_init(self) = true;
            foreach (GameObject go in Dyn.Pool.__f_m_active(self)) {
                go.SetActive(false);
                Dyn.Pool.__f_m_pool(self).Add(go);
            }
            Dyn.Pool.__f_m_active(self).Clear();
        }

        // Native inlines Init.
        [Restores(P, "Get")]
        public static GameObject Pool_Get(Dyn.Pool self) {
            if (!Dyn.Pool.__f_m_init(self)) Dyn.Pool.__f_m_init(self) = true;
            List<GameObject> pool = Dyn.Pool.__f_m_pool(self);
            GameObject go;
            if (pool.Count > 0) {
                go = pool[0];
                pool.RemoveAt(0);
            }
            else go = UnityEngine.Object.Instantiate(Dyn.Pool.__f_m_prefab(self), Dyn.Pool.__f_m_parent(self));
            go.SetActive(true);
            Dyn.Pool.__f_m_active(self).Add(go);
            return go;
        }

        // ---------------------------------------------------------------- PerCameraDraw
        [Restores(PCD, "Bind")]
        public static void PerCameraDraw_Bind(Dyn.PerCameraDraw self, Dyn a_parentActorVisual) {
            Dyn.PerCameraDraw.__f_m_parentActorVisualRef(self) = a_parentActorVisual;
            UpdateManager updates = UpdateManager.Instance;
            updates.Add(ref ((UpdatableBase)self).HandleGroup.m_perCameraBeginsHandle, self, updates.m_perCameraBegins);
        }

        [Restores(PCD, "Clear")]
        public static void PerCameraDraw_Clear(Dyn.PerCameraDraw self) {
            Dyn.PerCameraDraw.__f_m_parentActorVisualRef(self) = null;
            UpdateManager updates = UpdateManager.Instance;
            updates.Remove(ref ((UpdatableBase)self).HandleGroup.m_perCameraBeginsHandle, updates.m_perCameraBegins);
        }

        [Restores(PCD, "OnPerCameraBegin")]
        public static void PerCameraDraw_OnPerCameraBegin(Dyn.PerCameraDraw self, PlayerCamera a_playerCamera) {
            Dyn.PerCameraDraw.__f_m_parentActorVisualRef(self).SetPerCameraDraw(a_playerCamera);
        }

        // ---------------------------------------------------------------- ActorVisualDynamic
        [Restores(D, ".ctor")]
        public static void Ctor(Dyn self) {
            self.m_activeCellIndexes = new List<Vector3Int>();
            self.m_perCameraDraw = new Dyn.PerCameraDraw();
            self.m_allActive = new List<GameObject>();
            self.m_hideCandidates = new List<Renderer>();
        }

        [Restores(D, ".cctor")]
        public static void Cctor() {
            // native stores the folded radians (pi/2, pi, 3pi/2, 0) and calls Internal_FromEulerRad
            Dyn.s_poleRotations = new Quaternion[4] {
                Quaternion.Euler(0f, 90f, 0f),
                Quaternion.Euler(0f, 180f, 0f),
                Quaternion.Euler(0f, 270f, 0f),
                Quaternion.Euler(0f, 0f, 0f),
            };
        }

        // Native does not call base.ReturnVisualInternal; it inlines PerCameraDraw.Clear and Callback.RemoveListener.
        [Restores(D, "ReturnVisualInternal")]
        public static void ReturnVisualInternal(Dyn self) {
            self.m_perCameraDraw.Clear();
            self.ClearPoles();
            if (self.m_cachedActor != null)
                self.m_cachedActor.OnBoundsEdgeDirtied.RemoveListener(new Action<Actor>(self.EVENT_OnBoundsUpdated));
            self.m_cachedActor = null;
        }

        // Native does not call base.SetActorBindInternal; it inlines PerCameraDraw.Bind, Pool.Init and the
        // ActorManager actor lookup.
        [Restores(D, "SetActorBindInternal")]
        public static void SetActorBindInternal(Dyn self, bool a_isFreshlyCreated) {
            self.m_perCameraDraw.Bind(self);
            self.m_cornerPole.Init();
            self.m_midPole.Init();
            self.m_cornerBuoys.Init();
            self.m_midBuoys.Init();
            if (!ColourModule.Component.Components.TryGet(self.Id, out ColourModule.Component colourC)) self.m_colour = new Color(1f, 1f, 1f, 1f);
            else self.m_colour = colourC.Source.Colour;
            if (self.m_block == null) self.m_block = new MaterialPropertyBlock();
            self.RefreshVisuals(a_isFreshlyCreated);
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.Id, out Actor actor)) return;
            self.m_cachedActor = actor;
            self.m_cachedActor.OnBoundsEdgeDirtied.AddListener(new Action<Actor>(self.EVENT_OnBoundsUpdated));
        }

        // Native inlines Pool.Init.
        [Restores(D, "EVENT_OnBoundsUpdated")]
        public static void EVENT_OnBoundsUpdated(Dyn self, Actor a_actor) {
            self.ClearPoles();
            self.m_cornerPole.Init();
            self.m_midPole.Init();
            self.m_cornerBuoys.Init();
            self.m_midBuoys.Init();
            self.RefreshVisuals(false);
        }

        // Native inlines the ActorManager actor lookup and the Actor bounds-edges getter (refresh when dirty).
        [Restores(D, "RefreshVisuals")]
        public static void RefreshVisuals(Dyn self, bool a_isFreshlyCreated) {
            if (!FootC.Components.TryGet(self.Id, out FootC footC)) return;
            if (!PosC.Components.TryGet(self.Id, out PosC posC)) return;
            self.CreateFloor(LevelOf(ref posC), footC.Footprint);
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.Id, out Actor actor);
            if (Actor.__f_m_boundsDirty(actor)) actor.RefreshBounds();
            self.UpdatePolesVisual(Actor.__f_m_boundsEdges(actor), !a_isFreshlyCreated);
        }

        [Restores(D, "CreateFloor")]
        public static void CreateFloor(Dyn self, LevelData.Level a_level, List<Vector2Int> a_footprint) {
            self.m_cells.Clear();
            if (!self.m_displayCells) return;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[a_level.LevelIndex];
            SingletonManager<GridManager>.Instance.TryGetCellForActor(self.Id, out GridCell actorCell);
            foreach (Vector2Int offset in a_footprint) {
                Vector2Int origin = actorCell.Coordinates;
                Vector2Int coord = new Vector2Int(origin.x + offset.x, origin.y + offset.y);
                if (!grid.TryGetCellAtCoord(coord, out GridCell cell)) continue;
                if (cell.Terrain.m_category == TerrainType.ECategory.Water) continue;
                GameObject go = self.m_cells.Get();
                MaterialPropertyBlock block = self.m_block;
                Color colour = self.m_colour;
                block.SetColor(Shader.PropertyToID("_BaseColor"), colour);
                Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
                for (int i = 0; i < renderers.Length; i++) renderers[i].SetPropertyBlock(self.m_block);
                go.transform.localPosition = new Vector3(offset.x, 0f, offset.y);
            }
        }

        [Restores(D, "CreatePole")]
        public static bool CreatePole(Dyn self, GridManager.Grid a_grid, Vector3Int a_cellEdge, bool a_isInstant, int a_animOffsetIDX) {
            if (self.m_activeCellIndexes.Contains(a_cellEdge)) return false;
            self.m_activeCellIndexes.Add(a_cellEdge);
            bool isCorner = a_cellEdge.z > 3;
            if (isCorner) a_cellEdge.z -= 4;
            float x = a_cellEdge.x;
            float z = a_cellEdge.y;
            Quaternion rotation = Dyn.s_poleRotations[a_cellEdge.z];
            Dyn.Pool pool = self.GetPoleForTerrain(a_grid, new Vector2Int(a_cellEdge.x, a_cellEdge.y), new Vector3(x, 0f, z), isCorner, out float y);
            GameObject go = pool.Get();
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localRotation = rotation;
            self.m_allActive.Add(go);
            if (Dyn.Pool.__f_m_optionalBuildModeOnlyVis(pool))
                self.m_hideCandidates.AddRange(go.GetComponentsInChildren<Renderer>());
            if (go.TryGetComponent<TransformAnimator>(out TransformAnimator animator)) {
                if (!a_isInstant) animator.AnimateIn(true, a_animOffsetIDX * 0.1f, null);
                else animator.SnapToActive();
            }
            return true;
        }

        // Native inlines IsSurroundedByWater.
        [Restores(D, "GetPoleForTerrain")]
        public static Dyn.Pool GetPoleForTerrain(Dyn self, GridManager.Grid a_grid, Vector2Int a_cell, Vector3 a_pos, bool a_isCorner, out float a_y) {
            Dyn.Pool pool;
            if (self.m_displayBuoys
                && self.IsWater(a_grid, a_cell)
                && self.IsWater(a_grid, a_cell + Vector2Int.left)
                && self.IsWater(a_grid, a_cell + Vector2Int.down)
                && self.IsWater(a_grid, a_cell + Vector2Int.down + Vector2Int.left))
                pool = a_isCorner ? self.m_cornerBuoys : self.m_midBuoys;
            else pool = a_isCorner ? self.m_cornerPole : self.m_midPole;
            if (Dyn.Pool.__f_m_requiresHeightSampling(pool))
                a_y = SingletonManager<GridManager>.Instance.SampleFloorHeight(a_grid.Level, a_pos);
            else a_y = 0f;
            return pool;
        }

        [Restores(D, "IsSurroundedByWater")]
        public static bool IsSurroundedByWater(Dyn self, GridManager.Grid a_grid, Vector2Int a_cell) {
            if (!self.IsWater(a_grid, a_cell)) return false;
            if (!self.IsWater(a_grid, a_cell + Vector2Int.left)) return false;
            if (!self.IsWater(a_grid, a_cell + Vector2Int.down)) return false;
            return self.IsWater(a_grid, a_cell + Vector2Int.down + Vector2Int.left);
        }

        [Restores(D, "IsWater")]
        public static bool IsWater(Dyn self, GridManager.Grid a_grid, Vector2Int a_cell) {
            if (!a_grid.TryGetCellAtCoord(a_cell, out GridCell cell)) return false;
            return cell.Terrain.m_category == TerrainType.ECategory.Water;
        }

        [Restores(D, "ClearPoles")]
        public static void ClearPoles(Dyn self) {
            self.m_cornerBuoys.Clear();
            self.m_midBuoys.Clear();
            self.m_cornerPole.Clear();
            self.m_midPole.Clear();
            self.m_activeCellIndexes.Clear();
            self.m_allActive.Clear();
            self.m_hideCandidates.Clear();
        }

        [Restores(D, "PolesAnimateOut")]
        public static void PolesAnimateOut(Dyn self, bool a_isInstant) {
            int index = 0;
            foreach (GameObject go in self.m_allActive) {
                if (go == null) continue;
                if (go.TryGetComponent<TransformAnimator>(out TransformAnimator animator)) {
                    if (!a_isInstant) animator.AnimateOut(false, index * 0.1f, null);
                    else animator.SnapToInactive();
                }
                index++;
            }
        }

        [Restores(D, "SetPerCameraDraw")]
        public static void SetPerCameraDraw(Dyn self, PlayerCamera a_playerCamera) {
            bool forceOff = false;
            if (GameOptions.Options.GetOption(EOptionsKeys.zoneBorders, 1) == 1) forceOff = !a_playerCamera.IsBuildCamera();
            foreach (Renderer renderer in self.m_hideCandidates) renderer.forceRenderingOff = forceOff;
        }

        [Restores(D, "UpdatePolesVisual")]
        public static void UpdatePolesVisual(Dyn self, HashSet<Vector3Int> a_boundsCellEdges, bool a_isInstant) {
            self.ClearPoles();
            if (!self.DisplayPoles) return;
            int index = 0;
            PosC.Components.TryGet(self.Id, out PosC posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelOf(ref posC).LevelIndex];
            foreach (Vector3Int edge in a_boundsCellEdges) {
                if (self.CreatePole(grid, edge, a_isInstant, index)) index++;
            }
        }
    }
}
