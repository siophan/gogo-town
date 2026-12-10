using System;
using System.Collections.Generic;
using Core.Assets;
using Core.Debugging;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Player;
using Core.Tools.Extensions;
using Core.Utils;
using Core.Visuals;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Core.Cameras;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace GGT.Recovery.States {
    // Terrain rendering: TerrainVisuals (tile instantiation per grid cell / soft-map-edge ring),
    // TerrainVisibility (camera-cull driven show/hide), and the TileVisGroup / TerrainType helpers
    // that pick a tile prefab + rotation for a cell's 2x2 corner mask.
    public static class RestoredTerrainVisuals {
        // ---------------------------------------------------------------- TerrainVisuals

        [Restores("Core.Visuals.TerrainVisuals", ".ctor")]
        public static void TerrainVisuals_Ctor(TerrainVisuals self) {
            self.m_tileLookup = new Dictionary<object, AsyncOperationHandle<GameObject>>();
        }

        [Restores("Core.Visuals.TerrainVisuals", ".cctor")]
        public static void TerrainVisuals_Cctor() {
            TerrainVisuals.OnGridPopulated = new Callback<GridManager.Grid>();
        }

        [Restores("Core.Visuals.TerrainVisuals", "get_RootTransformName")]
        public static string get_RootTransformName(TerrainVisuals self) => "Terrain";

        [Restores("Core.Visuals.TerrainVisuals", "ClearData")]
        public static void ClearData(TerrainVisuals self, TerrainVisuals.GridData a_data) {
            self.ClearGridVisual(a_data);
        }

        [Restores("Core.Visuals.TerrainVisuals", "OnGameExitInternal")]
        public static void OnGameExitInternal(TerrainVisuals self) {
            self.__base_OnGameExitInternal();
            foreach (var handle in self.m_tileLookup.Values)
                if (handle.IsValid()) Addressables.Release(handle);
            self.m_tileLookup.Clear();
            TileVisGroupMaterialOverriderSO.ReleaseAll();
        }

        [Restores("Core.Visuals.TerrainVisuals", "PostInit")]
        public static void PostInit(TerrainVisuals self) {
            GridManager.Instance.OnCellUpdated.AddListener(new Action<LevelData.Level, int>(self.HandleOnCellUpdated));
        }

        [Restores("Core.Visuals.TerrainVisuals", "OnLevelChangedInternal")]
        public static void OnLevelChangedInternal(TerrainVisuals self, ELocalPlayerId a_playerId) {
            self.__base_OnLevelChangedInternal(a_playerId);
            var grid = GridManager.Instance.GetActiveGrid(a_playerId);
            PopulateFromGrid(self, grid); // inlined in native
        }

        [Restores("Core.Visuals.TerrainVisuals", "PopulateFromGrid")]
        public static void PopulateFromGrid(TerrainVisuals self, GridManager.Grid a_grid) {
            // TryGetActiveGrid inlined: already populated for this level -> nothing to do.
            if (self.m_data.TryGetValue(Grid2D.__f_m_level(a_grid), out _)) return;
            var data = self.CreateGridData(a_grid);
            data.Source.OnBeforeUpdateDirtyCells.AddListener(
                new Action<Grid2D, HashSet<Grid2D<GridCell>.CellUpdateInfo>>(self.DirtyCellRepopulate));
            self.PopulateAll(data);
            TerrainVisuals.OnGridPopulated.Invoke(a_grid);
        }

        [Restores("Core.Visuals.TerrainVisuals", "HandleOnCellUpdated")]
        public static void HandleOnCellUpdated(TerrainVisuals self, LevelData.Level a_level, int a_cellIndex) { }

        [Restores("Core.Visuals.TerrainVisuals", "HideTerrain")]
        public static bool HideTerrain(TerrainVisuals self, int a_index) => false;

        [Restores("Core.Visuals.TerrainVisuals", "ClearGridVisual")]
        public static void ClearGridVisual(TerrainVisuals self, TerrainVisuals.GridData a_data) {
            a_data.Source.OnBeforeUpdateDirtyCells.RemoveListener(
                new Action<Grid2D, HashSet<Grid2D<GridCell>.CellUpdateInfo>>(self.DirtyCellRepopulate));
            // approx: native null-checks Grid entries only implicitly (NRE); ring entries are skipped when null.
            if (a_data.Grid != null) {
                foreach (var cell in a_data.Grid) if (cell != null) cell.GO.SafeDestroy();
                a_data.Grid = null;
            }
            if (a_data.RingBottom != null) {
                foreach (var cell in a_data.RingBottom) if (cell != null) cell.GO.SafeDestroy();
                a_data.RingBottom = null;
            }
            if (a_data.RingLeft != null) {
                foreach (var cell in a_data.RingLeft) if (cell != null) cell.GO.SafeDestroy();
                a_data.RingLeft = null;
            }
        }

        [Restores("Core.Visuals.TerrainVisuals", "PopulateAll")]
        public static void PopulateAll(TerrainVisuals self, TerrainVisuals.GridData a_data) {
            var grid = a_data.Source;
            a_data.Grid = new TerrainVisuals.GridCellInfo[grid.TotalCells];
            int h = grid.Height, w = grid.Width;
            var levelSO = AssetManager.Instance.GetLevelSOByLevelIndex(Grid2D.__f_m_level(grid), null);
            if (levelSO != null && !levelSO.m_softMapEdge) {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        self.Populate(a_data, y * w + x);
                return;
            }

            // Soft map edge: inner cells as usual, border cells (and a ring outside the grid) as edge tiles.
            a_data.RingBottom = new TerrainVisuals.GridCellInfo[grid.Width + 1];
            a_data.RingLeft = new TerrainVisuals.GridCellInfo[grid.Height];
            for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                    self.Populate(a_data, y * w + x);
            for (int x = 0; x < w; x++) {
                self.PopulateEdge(a_data, x, 0);
                if (h > 1) self.PopulateEdge(a_data, x, h - 1);
            }
            for (int y = 1; y < h - 1; y++) {
                self.PopulateEdge(a_data, 0, y);
                if (w > 1) self.PopulateEdge(a_data, w - 1, y);
            }
            for (int x = -1; x < w; x++) self.PopulateEdge(a_data, x, -1);
            for (int y = 0; y < h; y++) self.PopulateEdge(a_data, -1, y);
        }

        // approx: native calls LoadAssetAsync<T>().WaitForCompletion(); the export has no Addressables catalog,
        // so the asset comes from the exported-asset provider, wrapped in an already-completed handle.
        static AsyncOperationHandle<T> LoadExported<T>(AssetReference a_reference) where T : UnityEngine.Object =>
            Addressables.ResourceManager.CreateCompletedOperation(ExportedAssets.Load<T>(a_reference), null);

        // Loads (cached) and instantiates one tile for a terrain; returns the instance.
        static GameObject InstantiateTile(TerrainVisuals self, TerrainType a_terrain, AssetReferenceGameObject a_prefab) {
            if (!self.m_tileLookup.TryGetValue(a_prefab.RuntimeKey, out _)) {
                AsyncOperationHandle<GameObject> handle;
                try { handle = LoadExported<GameObject>(a_prefab); }
                catch (Exception e) { throw new Exception(string.Format("Error loading terrain tile : {0}", a_terrain), e); }
                self.m_tileLookup[a_prefab.RuntimeKey] = handle;
            }
            var go = UnityEngine.Object.Instantiate(self.m_tileLookup[a_prefab.RuntimeKey].Result);
            a_terrain.ApplyVisualPostOp(go);
            return go;
        }

        // First tile becomes the cell root (local to the grid transform); the rest are parented under it
        // but placed in world space relative to the grid transform.
        static void PlaceTile(TerrainVisuals.GridData a_data, GameObject a_tile, ref GameObject a_root,
                              float a_x, float a_z, TerrainType a_terrain, Vector2 a_offset, Quaternion a_rotation) {
            if (a_root == null) {
                a_root = a_tile;
                var t = a_tile.transform;
                t.SetParent(a_data.Transform, true);
                t.localPosition = new Vector3(a_x + a_offset.x, a_terrain.m_heightOffset, a_z + a_offset.y);
                t.rotation = a_rotation;
            } else {
                var t = a_tile.transform;
                t.SetParent(a_root.transform, true);
                var basePos = a_data.Transform.position;
                t.position = new Vector3(a_x + a_offset.x + basePos.x, basePos.y + a_terrain.m_heightOffset, a_z + a_offset.y + basePos.z);
                t.rotation = a_rotation;
            }
        }

        static TerrainVisuals.GridCellInfo MakeCellInfo(GameObject a_root) {
            var renderers = new List<Renderer>();
            a_root.GetComponentsInChildren(true, renderers);
            return new TerrainVisuals.GridCellInfo { GO = a_root, Renderers = renderers };
        }

        [Restores("Core.Visuals.TerrainVisuals", "Populate")]
        public static void Populate(TerrainVisuals self, TerrainVisuals.GridData a_data, int a_cellIndex) {
            var grid = a_data.Source;
            if (!grid.TryGetCellAtIndex(a_cellIndex, out GridCell cellLL)) return;
            GridCell cellUL = grid.GetCellOffsetSafe(a_cellIndex, 0, 1);
            GridCell cellUR = grid.GetCellOffsetSafe(a_cellIndex, 1, 1);
            GridCell cellLR = grid.GetCellOffsetSafe(a_cellIndex, 1, 0);
            var terrains = new HashSet<TerrainType> { cellLL.Terrain, cellUL.Terrain, cellUR.Terrain, cellLR.Terrain };
            GameObject root = null;
            foreach (var terrain in terrains) {
                self.DeriveEdgeBitMask(terrain, cellLL, cellUL, cellUR, cellLR, out var visDef);
                if (terrain == cellLL.Terrain) Grid2D<GridCell>.__f_m_cells(a_data.Source)[a_cellIndex].TerrainColliderVisDef = visDef;
                if (visDef == TileVisGroupSO.TileVisDef.FLOOR && self.DetectFloorRim(a_data.Source, terrain, cellLL, cellUL, cellUR, cellLR))
                    visDef = TileVisGroupSO.TileVisDef.FLOOR_RIM;
                terrain.GetTilePrefab(a_cellIndex, visDef, out var prefab, out var rotation, out var offset);
                var tile = InstantiateTile(self, terrain, prefab);
                PlaceTile(a_data, tile, ref root, cellLL.Coordinates.x, cellLL.Coordinates.y, terrain, offset, rotation);
            }
            if (root != null) {
                var info = MakeCellInfo(root);
                a_data.Grid[a_cellIndex] = info;
                TerrainVisibility.SetVisible(ref info, false);
            }
        }

        [Restores("Core.Visuals.TerrainVisuals", "PopulateEdge")]
        public static void PopulateEdge(TerrainVisuals self, TerrainVisuals.GridData a_data, int a_xBase, int a_yBase) {
            var grid = a_data.Source;
            // Return values ignored natively: missing cells stay default (Terrain == null).
            grid.TryGetCellAtCoord(new Vector2Int(a_xBase, a_yBase), out GridCell cellLL);
            grid.TryGetCellAtCoord(new Vector2Int(a_xBase, a_yBase + 1), out GridCell cellUL);
            grid.TryGetCellAtCoord(new Vector2Int(a_xBase + 1, a_yBase + 1), out GridCell cellUR);
            grid.TryGetCellAtCoord(new Vector2Int(a_xBase + 1, a_yBase), out GridCell cellLR);
            bool hasLL = cellLL.Terrain != null, hasUL = cellUL.Terrain != null;
            bool hasUR = cellUR.Terrain != null, hasLR = cellLR.Terrain != null;

            if (!hasLL && !hasUL && !hasUR && !hasLR) {
                if (a_yBase == -1 && a_xBase >= -1 && a_xBase < grid.Width) a_data.RingBottom[a_xBase + 1] = null;
                else if (a_xBase == -1 && a_yBase >= 0 && a_yBase < grid.Height) a_data.RingLeft[a_yBase] = null;
                return;
            }

            var terrains = new HashSet<TerrainType>();
            if (hasLL) terrains.Add(cellLL.Terrain);
            if (hasUL) terrains.Add(cellUL.Terrain);
            if (hasUR) terrains.Add(cellUR.Terrain);
            if (hasLR) terrains.Add(cellLR.Terrain);
            int hash = hasLL ? cellLL.Index : (a_xBase * 0x466F45D) ^ (a_yBase * 0x127409F);

            GameObject root = null;
            foreach (var terrain in terrains) {
                self.DeriveEdgeBitMask(terrain, cellLL, cellUL, cellUR, cellLR, out var visDef);
                if (hasLL && terrain == cellLL.Terrain) Grid2D<GridCell>.__f_m_cells(grid)[cellLL.Index].TerrainColliderVisDef = visDef;
                if (visDef == TileVisGroupSO.TileVisDef.FLOOR && self.DetectFloorRim(grid, terrain, cellLL, cellUL, cellUR, cellLR))
                    visDef = TileVisGroupSO.TileVisDef.FLOOR_RIM;
                terrain.GetTilePrefab(hash, visDef, out var prefab, out var rotation, out var offset);
                var tile = InstantiateTile(self, terrain, prefab);
                PlaceTile(a_data, tile, ref root, a_xBase, a_yBase, terrain, offset, rotation);
            }
            if (root != null) {
                var info = MakeCellInfo(root);
                if (hasLL && a_xBase >= 0 && a_yBase >= 0) a_data.Grid[cellLL.Index] = info;
                else if (a_yBase == -1) a_data.RingBottom[a_xBase + 1] = info;
                else a_data.RingLeft[a_yBase] = info;
                TerrainVisibility.SetVisible(ref info, false);
            }
        }

        [Restores("Core.Visuals.TerrainVisuals", "DirtyCellRepopulate")]
        public static void DirtyCellRepopulate(TerrainVisuals self, Grid2D a_grid, HashSet<Grid2D<GridCell>.CellUpdateInfo> DirtyCells) {
            // TryGetActiveGrid(Grid2D) inlined.
            if (!(a_grid is GridManager.Grid g)) throw new Exception("TryGetActiveGrid Requires GridManager.Grid, not Grid2D");
            if (!self.m_data.TryGetValue(Grid2D.__f_m_level(g), out var data)) throw new Exception("Unable to find data for grid");
            var src = data.Source;
            int w = src.Width, h = src.Height;
            var levelSO = AssetManager.Instance.GetLevelSOByLevelIndex(Grid2D.__f_m_level(src), null);
            bool softEdge = levelSO == null || levelSO.m_softMapEdge;
            using (ThreadSafeHashSetPool<Vector2Int>.Get(out HashSet<Vector2Int> coords)) {
                // Every dirty cell invalidates the four tiles that share its lower-left corner.
                foreach (var info in DirtyCells) {
                    var c = Grid2D<GridCell>.__f_m_cells(src)[info.Index].Coordinates;
                    coords.Add(new Vector2Int(c.x, c.y));
                    coords.Add(new Vector2Int(c.x - 1, c.y));
                    coords.Add(new Vector2Int(c.x - 1, c.y - 1));
                    coords.Add(new Vector2Int(c.x, c.y - 1));
                }
                foreach (var p in coords) {
                    int x = p.x, y = p.y;
                    bool inBounds = x >= 0 && y >= 0 && x < w && y < h;
                    if (!softEdge) {
                        if (!inBounds) continue;
                        var cell = data.Grid[y * w + x];
                        if (cell != null && cell.GO != null) cell.GO.SafeDestroy();
                        self.Populate(data, y * w + x);
                        continue;
                    }
                    bool inner = inBounds && x > 0 && y > 0 && x < w - 1 && y < h - 1;
                    TerrainVisuals.GridCellInfo old = null;
                    if (inBounds) old = data.Grid[y * w + x];
                    else if (y == -1 && x >= -1 && x < w) old = data.RingBottom[x + 1];
                    else if (x == -1 && y >= 0 && y < h) old = data.RingLeft[y];
                    if (old != null && old.GO != null) old.GO.SafeDestroy();
                    if (inner) self.Populate(data, y * w + x);
                    else self.PopulateEdge(data, x, y);
                }
            }
        }

        [Restores("Core.Visuals.TerrainVisuals", "DetectFloorRim")]
        public static bool DetectFloorRim(TerrainVisuals self, GridManager.Grid a_grid, TerrainType a_refType,
                                          GridCell a_cellLL, GridCell a_cellUL, GridCell a_cellUR, GridCell a_cellLR) {
            return self.CellHasHigherCardinalNeighbour(a_grid, a_refType, a_cellLL)
                || self.CellHasHigherCardinalNeighbour(a_grid, a_refType, a_cellUL)
                || self.CellHasHigherCardinalNeighbour(a_grid, a_refType, a_cellUR)
                || self.CellHasHigherCardinalNeighbour(a_grid, a_refType, a_cellLR);
        }

        [Restores("Core.Visuals.TerrainVisuals", "CellHasHigherCardinalNeighbour")]
        public static bool CellHasHigherCardinalNeighbour(TerrainVisuals self, GridManager.Grid a_grid, TerrainType a_refType, GridCell a_cell) {
            if (a_cell.Terrain == null) return false;
            var c = a_cell.Coordinates;
            return self.CardinalIsHigher(a_grid, a_refType, c.x - 1, c.y)
                || self.CardinalIsHigher(a_grid, a_refType, c.x + 1, c.y)
                || self.CardinalIsHigher(a_grid, a_refType, c.x, c.y - 1)
                || self.CardinalIsHigher(a_grid, a_refType, c.x, c.y + 1);
        }

        [Restores("Core.Visuals.TerrainVisuals", "CardinalIsHigher")]
        public static bool CardinalIsHigher(TerrainVisuals self, GridManager.Grid a_grid, TerrainType a_refType, int a_x, int a_y) {
            if (!a_grid.TryGetCellAtCoord(new Vector2Int(a_x, a_y), out GridCell cell)) return false;
            if (cell.Terrain == null) return false;
            return cell.Terrain.m_sortingIndex > a_refType.m_sortingIndex;
        }

        [Restores("Core.Visuals.TerrainVisuals", "CompareCellMask")]
        public static bool CompareCellMask(TerrainVisuals self, TerrainType a_terrainA, TerrainType a_terrainB) {
            if (a_terrainA == a_terrainB) return true;
            return a_terrainB.CheckSameSubType(a_terrainA);
        }

        [Restores("Core.Visuals.TerrainVisuals", "CompareCellMaskWithSortingIndex")]
        public static bool CompareCellMaskWithSortingIndex(TerrainVisuals self, TerrainType a_terrainA, TerrainType a_terrainB) {
            if (a_terrainA == a_terrainB) return true;
            if (a_terrainB.m_sortingIndex < a_terrainA.m_sortingIndex) return true;
            return a_terrainB.CheckSameSubType(a_terrainA);
        }

        // Corner mask: LL=1, UL=2, UR=4, LR=8 (matches TileVisDef 1..15). Terrains that "expand under
        // neighbour tiles" also claim corners of lower-sorted neighbours. Full mask -> FLOOR, or
        // FLOOR_FLAT when a corner is higher-sorted or any cell needs a flat visual.
        [Restores("Core.Visuals.TerrainVisuals", "DeriveEdgeBitMask")]
        public static void DeriveEdgeBitMask(TerrainVisuals self, TerrainType a_refType, GridCell a_cellLL, GridCell a_cellUL,
                                             GridCell a_cellUR, GridCell a_cellLR, out TileVisGroupSO.TileVisDef a_tileVisDef) {
            bool expand = a_refType.m_expandUnderNeighbourTiles;
            int mask = 0;
            bool higher = false;
            void Corner(TerrainType t, int bit) {
                if (t == null) return;
                bool match = expand ? self.CompareCellMaskWithSortingIndex(t, a_refType) : self.CompareCellMask(t, a_refType);
                if (!match) return;
                mask += bit;
                higher |= a_refType.m_sortingIndex < t.m_sortingIndex;
            }
            Corner(a_cellLL.Terrain, 1);
            Corner(a_cellUL.Terrain, 2);
            Corner(a_cellUR.Terrain, 4);
            Corner(a_cellLR.Terrain, 8);
            a_tileVisDef = (TileVisGroupSO.TileVisDef)mask;
            if (mask == 15 && (higher || a_cellLL.RequiresFlatTerrainVisual() || a_cellUL.RequiresFlatTerrainVisual()
                               || a_cellUR.RequiresFlatTerrainVisual() || a_cellLR.RequiresFlatTerrainVisual()))
                a_tileVisDef = TileVisGroupSO.TileVisDef.FLOOR_FLAT;
        }

        // ---------------------------------------------------------------- TerrainVisibility

        [Restores("Core.Visuals.TerrainVisibility", ".cctor")]
        public static void TerrainVisibility_Cctor() {
            TerrainVisibility.__f_s_visible() = new Dictionary<GridManager.Grid, HashSet<int>>();
            TerrainVisibility.__f_s_visibleNew() = new Dictionary<GridManager.Grid, HashSet<int>>();
            TerrainVisibility.__f_s_becameVisible() = new List<TerrainVisibility.CellVisibilityChange>();
            TerrainVisibility.__f_s_becameHidden() = new List<TerrainVisibility.CellVisibilityChange>();
            TerrainVisibility.__f_s_profileMarkerRecalculateActiveTiles() = new Unity.Profiling.ProfilerMarker("RecalculateActiveTiles");
        }

        [Restores("Core.Visuals.TerrainVisibility", "get_BecameVisible")]
        public static List<TerrainVisibility.CellVisibilityChange> get_BecameVisible() => TerrainVisibility.__f_s_becameVisible();

        [Restores("Core.Visuals.TerrainVisibility", "get_BecameHidden")]
        public static List<TerrainVisibility.CellVisibilityChange> get_BecameHidden() => TerrainVisibility.__f_s_becameHidden();

        [Restores("Core.Visuals.TerrainVisibility", "Clear")]
        public static void TerrainVisibility_Clear() {
            TerrainVisibility.__f_s_visible().Clear();
            TerrainVisibility.__f_s_visibleNew().Clear();
            TerrainVisibility.__f_s_becameVisible().Clear();
            TerrainVisibility.__f_s_becameHidden().Clear();
        }

        [Restores("Core.Visuals.TerrainVisibility", "SetVisible")]
        public static void SetVisible(ref TerrainVisuals.GridCellInfo a_cellGrid, bool a_visible) {
            a_cellGrid.Visible = a_visible;
            foreach (var r in a_cellGrid.Renderers) r.forceRenderingOff = !a_visible;
        }

        [Restores("Core.Visuals.TerrainVisibility", "IsVisible")]
        public static bool IsVisible(GridManager.Grid a_grid, int a_cellIndex) {
            if (!TerrainVisibility.__f_s_visible().TryGetValue(a_grid, out var set)) return false;
            return set.Contains(a_cellIndex);
        }

        [Restores("Core.Visuals.TerrainVisibility", "RecalculateActiveTiles")]
        public static void RecalculateActiveTiles() {
            if (!VisualManager.Instance.TryGetModule<TerrainVisuals>(out var terrain)) return;
            var becameVisible = TerrainVisibility.__f_s_becameVisible();
            var becameHidden = TerrainVisibility.__f_s_becameHidden();
            becameVisible.Clear();
            becameHidden.Clear();
            foreach (var set in TerrainVisibility.__f_s_visibleNew().Values) set.Clear();

            // Show every cell any (non-preloading) local player's camera cull reports.
            foreach (PlayerWrapper_Local player in PlayerManager.Instance.ActiveLocalActors) {
                var playerId = player.LocalId;
                if (ActorVisibility.GetVisibilityState(playerId) == ActorVisibility.VisibleState.PRELOAD) continue;
                var visibleMap = CameraGridCull.__f_m_visibleCells(PlayerCamera.__f_m_cameraGridCull(player.m_cameraModule));
                if (!visibleMap.IsCreated || visibleMap.IsEmpty) continue;
                if (!GridManager.Instance.m_activeGrids.TryGetValue(playerId, out var grid) || grid == null) continue;
                if (!TerrainVisibility.__f_s_visibleNew().TryGetValue(grid, out var newSet)) {
                    newSet = new HashSet<int>();
                    TerrainVisibility.__f_s_visibleNew().Add(grid, newSet);
                }
                if (!terrain.m_data.TryGetValue(Grid2D.__f_m_level(grid), out var data)) continue;
                TerrainVisibility.__f_s_visible().TryGetValue(grid, out var prevSet);
                var cells = data.Grid;
                var visibleCells = visibleMap.GetKeyArray(Unity.Collections.Allocator.Temp);
                foreach (int index in visibleCells) {
                    if (index < 0 || index >= cells.Length) continue;
                    newSet.Add(index);
                    var info = cells[index];
                    if (!info.Visible) {
                        TerrainVisibility.SetVisible(ref info, true);
                        becameVisible.Add(new TerrainVisibility.CellVisibilityChange { Grid = grid, CellIndex = index });
                    }
                    prevSet?.Remove(index);
                }
                visibleCells.Dispose();
            }

            // Whatever was visible last pass and wasn't re-seen gets hidden.
            foreach (var kv in TerrainVisibility.__f_s_visible()) {
                var grid = kv.Key;
                if (!terrain.m_data.TryGetValue(Grid2D.__f_m_level(grid), out var data)) continue;
                foreach (int index in kv.Value) {
                    if (index < 0) continue;
                    var cells = data.Grid;
                    if (index >= cells.Length) continue;
                    var info = cells[index];
                    if (!info.Visible) continue;
                    TerrainVisibility.SetVisible(ref info, false);
                    becameHidden.Add(new TerrainVisibility.CellVisibilityChange { Grid = grid, CellIndex = index });
                }
            }

            (TerrainVisibility.__f_s_visible(), TerrainVisibility.__f_s_visibleNew()) = (TerrainVisibility.__f_s_visibleNew(), TerrainVisibility.__f_s_visible()); // CoreUtils.Swap
            foreach (var data in terrain.m_data.Values) UpdateRingVisibility(data);
        }

        [Restores("Core.Visuals.TerrainVisibility", "UpdateRingVisibility")]
        public static void UpdateRingVisibility(TerrainVisuals.GridData a_gridData) {
            var grid = a_gridData.Grid;
            if (grid == null) return;
            int w = a_gridData.Source.Width;
            var bottom = a_gridData.RingBottom;
            if (bottom != null) {
                for (int i = 0; i < bottom.Length; i++) {
                    var info = bottom[i];
                    if (info == null) continue;
                    bool vis = IsAnchorVisible(grid, i - 1, w) || IsAnchorVisible(grid, i, w);
                    if (info.Visible != vis) TerrainVisibility.SetVisible(ref info, vis);
                }
            }
            var left = a_gridData.RingLeft;
            if (left != null) {
                int h = a_gridData.Source.Height;
                for (int i = 0, idx = 0; i < left.Length; i++, idx += w) {
                    var info = left[i];
                    if (info == null) continue;
                    bool vis = IsAnchorVisible(grid, idx) || (i + 1 < h && IsAnchorVisible(grid, idx + w));
                    if (info.Visible != vis) TerrainVisibility.SetVisible(ref info, vis);
                }
            }
        }

        [Restores("Core.Visuals.TerrainVisibility", "IsAnchorVisible")]
        public static bool IsAnchorVisible(TerrainVisuals.GridCellInfo[] a_cells, int a_x, int a_w) {
            if (a_x < 0 || a_x >= a_w || a_x >= a_cells.Length) return false;
            var c = a_cells[a_x];
            return c != null && c.Visible;
        }

        [Restores("Core.Visuals.TerrainVisibility", "IsAnchorVisible")]
        public static bool IsAnchorVisible(TerrainVisuals.GridCellInfo[] a_cells, int a_index) {
            if (a_index < 0 || a_index >= a_cells.Length) return false;
            var c = a_cells[a_index];
            return c != null && c.Visible;
        }

        // ---------------------------------------------------------------- TileVisGroup*

        // ---------------- TerrainVisibilitySubModule (drives the per-frame tile visibility pass) ----------------
        [Restores("TerrainVisibilitySubModule", "OnGameStart")]
        public static void VisibilityModule_OnGameStart(TerrainVisibilitySubModule self, bool a_isNewGame) {
            // Native has this guard too (cmp [MaintenanceSystem.Instance], 0 / je ret): no instance, no splat pool.
            if (Core.Sim.Systems.MaintenanceSystem.Instance == null) return;
            self.m_splatPool = new MaintenanceSplatPool(Core.Sim.Systems.MaintenanceSystem.Instance.MaintenanceData);
            self.m_splatPool.Register();
        }

        [Restores("TerrainVisibilitySubModule", "OnGameExitInternal")]
        public static void VisibilityModule_OnGameExitInternal(TerrainVisibilitySubModule self) {
            self.m_splatPool?.Dispose();
            self.m_splatPool = null;
            TerrainVisibility_Clear();
        }

        [Restores("TerrainVisibilitySubModule", "DoLateUpdate")]
        public static void VisibilityModule_DoLateUpdate(TerrainVisibilitySubModule self, float a_deltaTime) {
            TerrainVisibility.RecalculateActiveTiles();
            self.m_splatPool?.UpdateVisibility();
        }

        [Restores("TerrainVisibilitySubModule", "OnLevelChangedInternal")]
        public static void VisibilityModule_OnLevelChangedInternal(TerrainVisibilitySubModule self, Core.Input.Wrapper.ELocalPlayerId a_playerId) =>
            TerrainVisibility.RecalculateActiveTiles();

        [Restores("Core.Level.TileVisGroupSO", ".cctor")]
        public static void TileVisGroupSO_Cctor() {
            TileVisGroupSO.s_cardinalRotations = new[] {
                Quaternion.LookRotation(Vector3.forward, Vector3.up),
                Quaternion.LookRotation(Vector3.right, Vector3.up),
                Quaternion.LookRotation(Vector3.back, Vector3.up),
                Quaternion.LookRotation(Vector3.left, Vector3.up),
            };
            // Indexed by TileVisDef (corner mask 0..15); yaw in degrees.
            float[] yaw = { 0, 90, 180, 180, -90, -90, -90, 180, 0, 90, 0, 90, 0, 0, -90, 0 };
            var rots = new Quaternion[16];
            rots[0] = Quaternion.identity;
            for (int i = 1; i < 15; i++) rots[i] = Quaternion.Euler(0f, yaw[i], 0f);
            rots[15] = Quaternion.identity;
            TileVisGroupSO.s_edgeMaskRotations = rots;
            TileVisGroupSO.s_halfStepOffset = new Vector2(1f, 1f);
        }

        [Restores("Core.Level.TileVisGroupSO", "GetVis")]
        public static void GetVis(TileVisGroupSO self, int a_hash, TileVisGroupSO.TileVisDef a_tileVisDef,
                                  out AssetReferenceGameObject a_prefabOut, out Quaternion a_rotationOut, out Vector2 a_posOffsetOut) {
            a_prefabOut = self.GetPrefab(a_hash, a_tileVisDef);
            a_rotationOut = self.GetTileRotation(a_hash, a_tileVisDef);
            a_posOffsetOut = TileVisGroupSO.s_halfStepOffset;
        }

        static void LogNoGroup(TileVisGroupSO.TileVisDef a_def) {
            Log.Error(string.Format("ERROR: no group for TileVisDef :: {0} - THIS WILL CRASH IN BUILDS.", a_def), null);
        }

        [Restores("Core.Level.TileVisGroupCardinalSO", "GetPrefab")]
        public static AssetReferenceGameObject Cardinal_GetPrefab(TileVisGroupCardinalSO self, int a_hash, TileVisGroupSO.TileVisDef a_tileVisDef) {
            AssetReferenceGameObject[] group = null;
            switch (a_tileVisDef) {
                case TileVisGroupSO.TileVisDef.CONVEX_LL: group = self.m_tileConvexLLPrefab; break;
                case TileVisGroupSO.TileVisDef.CONVEX_UL: group = self.m_tileConvexULPrefab; break;
                case TileVisGroupSO.TileVisDef.STRAIGHT_L: group = self.m_tileStraightLPrefab; break;
                case TileVisGroupSO.TileVisDef.CONVEX_UR: group = self.m_tileConvexURPrefab; break;
                case TileVisGroupSO.TileVisDef.DUALCORNER_LL_UR: group = self.m_tileDualCornerLLURPrefab; break;
                case TileVisGroupSO.TileVisDef.STRAIGHT_T: group = self.m_tileStraightTPrefab; break;
                case TileVisGroupSO.TileVisDef.CONCAVE_UL: group = self.m_tileConcaveULPrefab; break;
                case TileVisGroupSO.TileVisDef.CONVEX_LR: group = self.m_tileConvexLRPrefab; break;
                case TileVisGroupSO.TileVisDef.STRAIGHT_B: group = self.m_tileStraightBPrefab; break;
                case TileVisGroupSO.TileVisDef.DUALCORNER_UL_LR: group = self.m_tileDualCornerULLRPrefab; break;
                case TileVisGroupSO.TileVisDef.CONCAVE_LL: group = self.m_tileConcaveLLPrefab; break;
                case TileVisGroupSO.TileVisDef.STRAIGHT_R: group = self.m_tileStraightRPrefab; break;
                case TileVisGroupSO.TileVisDef.CONCAVE_LR: group = self.m_tileConcaveLRPrefab; break;
                case TileVisGroupSO.TileVisDef.CONCAVE_UR: group = self.m_tileConcaveURPrefab; break;
                case TileVisGroupSO.TileVisDef.FLOOR: group = self.m_tileFloorPrefab; break;
                case TileVisGroupSO.TileVisDef.FLOOR_FLAT:
                case TileVisGroupSO.TileVisDef.FLOOR_RIM: group = self.m_tileFloorFlatPrefab; break;
                default: LogNoGroup(a_tileVisDef); break;
            }
            return group[Rando.SeededNext(0, group.Length, a_hash)];
        }

        [Restores("Core.Level.TileVisGroupCardinalSO", "GetTileRotation")]
        public static Quaternion Cardinal_GetTileRotation(TileVisGroupCardinalSO self, int a_hash, TileVisGroupSO.TileVisDef a_tileVisDef) {
            if (a_tileVisDef >= TileVisGroupSO.TileVisDef.FLOOR && a_tileVisDef <= TileVisGroupSO.TileVisDef.FLOOR_RIM && self.m_allowFloorRandomRotation)
                return TileVisGroupSO.s_cardinalRotations[Rando.SeededNext(4, a_hash)];
            return Quaternion.identity;
        }

        // Simple/Rimmed share one prefab per shape class; rotation comes from s_edgeMaskRotations.
        static AssetReferenceGameObject[] SimpleGroup(TileVisGroupSimpleSO self, TileVisGroupSO.TileVisDef a_def, out int a_bias) {
            a_bias = 0;
            switch (a_def) {
                case TileVisGroupSO.TileVisDef.CONVEX_LL:
                case TileVisGroupSO.TileVisDef.CONVEX_UL:
                case TileVisGroupSO.TileVisDef.CONVEX_UR:
                case TileVisGroupSO.TileVisDef.CONVEX_LR: return self.m_tileConvexPrefab;
                case TileVisGroupSO.TileVisDef.STRAIGHT_L:
                case TileVisGroupSO.TileVisDef.STRAIGHT_T:
                case TileVisGroupSO.TileVisDef.STRAIGHT_B:
                case TileVisGroupSO.TileVisDef.STRAIGHT_R: return self.m_tileStraightPrefab;
                case TileVisGroupSO.TileVisDef.DUALCORNER_LL_UR:
                case TileVisGroupSO.TileVisDef.DUALCORNER_UL_LR: return self.m_tileDualCornerPrefab;
                case TileVisGroupSO.TileVisDef.CONCAVE_UL:
                case TileVisGroupSO.TileVisDef.CONCAVE_LL:
                case TileVisGroupSO.TileVisDef.CONCAVE_LR:
                case TileVisGroupSO.TileVisDef.CONCAVE_UR: return self.m_tileConcavePrefab;
                case TileVisGroupSO.TileVisDef.FLOOR: a_bias = self.m_tileFloorRandBiasOffset; return self.m_tileFloorPrefab;
                case TileVisGroupSO.TileVisDef.FLOOR_FLAT:
                case TileVisGroupSO.TileVisDef.FLOOR_RIM: return self.m_tileFloorFlatPrefab;
                default: LogNoGroup(a_def); return null;
            }
        }

        static AssetReferenceGameObject PickBiased(AssetReferenceGameObject[] a_group, int a_bias, int a_hash) {
            int i = Rando.SeededNext(-a_bias, a_group.Length, a_hash);
            if (i < 0) i = 0;
            return a_group[i];
        }

        [Restores("Core.Level.TileVisGroupSimpleSO", "GetPrefab")]
        public static AssetReferenceGameObject Simple_GetPrefab(TileVisGroupSimpleSO self, int a_hash, TileVisGroupSO.TileVisDef a_tileVisDef) {
            var group = SimpleGroup(self, a_tileVisDef, out int bias);
            return PickBiased(group, bias, a_hash);
        }

        [Restores("Core.Level.TileVisGroupSimpleSO", "GetTileRotation")]
        public static Quaternion Simple_GetTileRotation(TileVisGroupSimpleSO self, int a_hash, TileVisGroupSO.TileVisDef a_tileVisDef) {
            if (a_tileVisDef >= TileVisGroupSO.TileVisDef.CONVEX_LL && a_tileVisDef <= TileVisGroupSO.TileVisDef.CONCAVE_UR)
                return TileVisGroupSO.s_edgeMaskRotations[(int)a_tileVisDef];
            if (a_tileVisDef >= TileVisGroupSO.TileVisDef.FLOOR && a_tileVisDef <= TileVisGroupSO.TileVisDef.FLOOR_RIM)
                return TileVisGroupSO.s_cardinalRotations[Rando.SeededNext(4, a_hash)];
            return Quaternion.identity;
        }

        [Restores("Core.Level.TileVisGroupRimmedSO", "GetPrefab")]
        public static AssetReferenceGameObject Rimmed_GetPrefab(TileVisGroupRimmedSO self, int a_hash, TileVisGroupSO.TileVisDef a_tileVisDef) {
            var rim = self.m_tileFloorEdgeRimPrefab;
            if (a_tileVisDef == TileVisGroupSO.TileVisDef.FLOOR_RIM && rim != null && rim.Length != 0)
                return PickBiased(rim, self.m_tileFloorEdgeRimRandBiasOffset, a_hash);
            var group = SimpleGroup(self, a_tileVisDef, out int bias);
            return PickBiased(group, bias, a_hash);
        }

        [Restores("Core.Level.TileVisGroupMaterialOverriderSO", ".cctor")]
        public static void MaterialOverrider_Cctor() {
            TileVisGroupMaterialOverriderSO.m_materialLookup = new Dictionary<object, AsyncOperationHandle<Material>>();
        }

        [Restores("Core.Level.TileVisGroupMaterialOverriderSO", "GetPrefab")]
        public static AssetReferenceGameObject MaterialOverrider_GetPrefab(TileVisGroupMaterialOverriderSO self, int a_hash, TileVisGroupSO.TileVisDef a_tileVisDef)
            => self.m_baseTileType.GetPrefab(a_hash, a_tileVisDef);

        [Restores("Core.Level.TileVisGroupMaterialOverriderSO", "GetTileRotation")]
        public static Quaternion MaterialOverrider_GetTileRotation(TileVisGroupMaterialOverriderSO self, int a_hash, TileVisGroupSO.TileVisDef a_tileVisDef)
            => self.m_baseTileType.GetTileRotation(a_hash, a_tileVisDef);

        [Restores("Core.Level.TileVisGroupMaterialOverriderSO", "DoPostPrefabOperation")]
        public static void MaterialOverrider_DoPostPrefabOperation(TileVisGroupMaterialOverriderSO self, GameObject a_tileVisualGO) {
            var renderer = a_tileVisualGO.GetComponent<MeshRenderer>();
            var lookup = TileVisGroupMaterialOverriderSO.m_materialLookup;
            if (!lookup.TryGetValue(self.m_materialOverride.RuntimeKey, out _)) {
                AsyncOperationHandle<Material> handle;
                try { handle = LoadExported<Material>(self.m_materialOverride); }
                catch (Exception e) { throw new Exception("Error loading material for " + self.name, e); }
                lookup[self.m_materialOverride.RuntimeKey] = handle;
            }
            renderer.material = lookup[self.m_materialOverride.RuntimeKey].Result;
        }

        [Restores("Core.Level.TileVisGroupMaterialOverriderSO", "ReleaseAll")]
        public static void MaterialOverrider_ReleaseAll() {
            var lookup = TileVisGroupMaterialOverriderSO.m_materialLookup;
            foreach (var handle in lookup.Values)
                if (handle.IsValid()) Addressables.Release(handle);
            lookup.Clear();
        }

        // ---------------------------------------------------------------- TerrainType (visual-side members)

        [Restores("Core.Level.TerrainType", "get_SortingIndex")]
        public static int TerrainType_get_SortingIndex(TerrainType self) => self.m_sortingIndex;

        [Restores("Core.Level.TerrainType", "get_HeightSortOffset")]
        public static float TerrainType_get_HeightSortOffset(TerrainType self) => self.m_heightOffset;

        [Restores("Core.Level.TerrainType", "get_ExpandUnderNeighbour")]
        public static bool TerrainType_get_ExpandUnderNeighbour(TerrainType self) => self.m_expandUnderNeighbourTiles;

        [Restores("Core.Level.TerrainType", "get_FloorHeight")]
        public static float TerrainType_get_FloorHeight(TerrainType self) => self.m_heightBasis;

        [Restores("Core.Level.TerrainType", "get_SubTypeComp")]
        public static TerrainType TerrainType_get_SubTypeComp(TerrainType self)
            => self.m_visualSubTypeOf != null ? self.m_visualSubTypeOf : self;

        [Restores("Core.Level.TerrainType", "CheckSameSubType")]
        public static bool TerrainType_CheckSameSubType(TerrainType self, TerrainType m_compareTerrain) {
            if (m_compareTerrain == null) return false;
            return m_compareTerrain.SubTypeComp == self.SubTypeComp;
        }

        [Restores("Core.Level.TerrainType", "GetTilePrefab")]
        public static void TerrainType_GetTilePrefab(TerrainType self, int a_hash, TileVisGroupSO.TileVisDef a_tileVisDef,
                                                     out AssetReferenceGameObject a_prefabOut, out Quaternion a_rotationOut, out Vector2 a_posOffsetOut) {
            self.m_TileVisGroupRef.GetVis(a_hash, a_tileVisDef, out a_prefabOut, out a_rotationOut, out a_posOffsetOut);
        }

        [Restores("Core.Level.TerrainType", "ApplyVisualPostOp")]
        public static void TerrainType_ApplyVisualPostOp(TerrainType self, GameObject a_tileVisualGO) {
            self.m_TileVisGroupRef.DoPostPrefabOperation(a_tileVisualGO);
        }
    }
}
