using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors.Modules;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using Core.Tools.Extensions;
using UnityEngine;
using Dir = Core.Grids.GridHelper.ECardinalDirection;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using PosC = Core.Actors.Modules.PositionModule.Component;
using RotC = Core.Actors.Modules.RotationModule.Component;

namespace GGT.Recovery.States {
    // The rest of Core.Grids.GridHelper: directions, neighbour / adjacency queries, cell collection,
    // distances between actors, contiguity checks and CellGroup flood fill.
    public static class RestoredGridHelperRest {
        const string GH = "Core.Grids.GridHelper";

        // ================= directions =================
        [Restores(GH, "DirectionToValue")]
        public static Vector2Int GridHelper_DirectionToValue(Dir a_heading) {
            switch (a_heading) {
                case Dir.East: return GridHelper.MR;
                case Dir.SouthEast: return GridHelper.BR;
                case Dir.South: return GridHelper.BC;
                case Dir.SouthWest: return GridHelper.BL;
                case Dir.West: return GridHelper.ML;
                case Dir.NorthWest: return GridHelper.TL;
                case Dir.North: return GridHelper.TC;
                case Dir.NorthEast: return GridHelper.TR;
                default: throw new ArgumentOutOfRangeException("a_heading", a_heading, null);
            }
        }

        // approx: the compiler-generated iterator type <GetPriorityDirections>d__12 is replaced by a C# iterator.
        [Restores(GH, "GetPriorityDirections")]
        public static IEnumerable<Dir> GridHelper_GetPriorityDirections(float a_signedAngle) {
            Dir startingDirection = GridHelper.GetDirectionFromSignedAngle(a_signedAngle);
            yield return startingDirection;
            int d = (int)startingDirection;
            int length = Enum.GetValues(typeof(Dir)).Length;
            int count = Mathf.FloorToInt((length - 1) * 0.5f);
            for (int i = 1; i <= count; i++) {
                int left = d - i;
                while (left < 0) left += length;
                int right = d + i;
                while (right >= length) right -= length;
                yield return (Dir)left;
                yield return (Dir)right;
            }
            if (count * 2 + 1 < length) {
                // Native adds count (not count + 1) here.
                int last = count + d;
                while (last >= length) last -= length;
                yield return (Dir)last;
            }
        }

        [Restores(GH, "GetDirection")]
        public static Dir GridHelper_GetDirection(float a_angle) {
            if (a_angle >= 337.5f || a_angle < 22.5f) return Dir.East;
            if (a_angle >= 22.5f && a_angle < 67.5f) return Dir.SouthEast;
            if (a_angle >= 67.5f && a_angle < 112.5f) return Dir.South;
            if (a_angle >= 112.5f && a_angle < 157.5f) return Dir.SouthWest;
            if (a_angle >= 157.5f && a_angle < 202.5f) return Dir.West;
            if (a_angle >= 202.5f && a_angle < 247.5f) return Dir.NorthWest;
            if (a_angle >= 247.5f && a_angle < 292.5f) return Dir.North;
            return Dir.NorthEast;
        }

        [Restores(GH, "GetDirectionFromSignedAngle")]
        public static Dir GridHelper_GetDirectionFromSignedAngle(float a_angle) =>
            GridHelper.GetDirection(a_angle < 0f ? Mathf.Abs(a_angle) : 360f - a_angle);

        // Note: y grows towards "South" here, the opposite of DirectionToValue.
        [Restores(GH, "GetCellInDirection")]
        public static bool GridHelper_GetCellInDirection(Vector2Int a_cell, Dir a_direction, int a_maxWidth, int a_maxHeight, out Vector2Int a_result) {
            a_result = a_cell;
            switch (a_direction) {
                case Dir.East:
                    if (a_cell.x >= a_maxWidth - 1) return false;
                    a_result.x += 1;
                    return true;
                case Dir.SouthEast:
                    if (a_cell.y >= a_maxHeight - 1) return false;
                    if (a_cell.x >= a_maxWidth - 1) return false;
                    a_result.x += 1;
                    a_result.y += 1;
                    return true;
                case Dir.South:
                    if (a_cell.y >= a_maxHeight - 1) return false;
                    a_result.y += 1;
                    return true;
                case Dir.SouthWest:
                    if (a_cell.y >= a_maxHeight - 1) return false;
                    if (a_cell.x <= 0) return false;
                    a_result.x -= 1;
                    a_result.y += 1;
                    return true;
                case Dir.West:
                    if (a_cell.x <= 0) return false;
                    a_result.x -= 1;
                    return true;
                case Dir.NorthWest:
                    if (a_cell.y <= 0) return false;
                    if (a_cell.x <= 0) return false;
                    a_result.x -= 1;
                    a_result.y -= 1;
                    return true;
                case Dir.North:
                    if (a_cell.y <= 0) return false;
                    a_result.y -= 1;
                    return true;
                case Dir.NorthEast:
                    if (a_cell.y <= 0) return false;
                    if (a_cell.x >= a_maxWidth - 1) return false;
                    a_result.y -= 1;
                    a_result.x += 1;
                    return true;
                default:
                    return false;
            }
        }

        [Restores(GH, "HasNeighbour")]
        public static bool GridHelper_HasNeighbour(IEnumerable<Vector2Int> a_cells, Vector2Int a_origin, Dir a_direction) {
            if (!GridHelper.GetCellInDirection(a_origin, a_direction, int.MaxValue, int.MaxValue, out Vector2Int cell)) return false;
            return Enumerable.Contains(a_cells, cell);
        }

        // ================= neighbour checks on coordinate lists =================
        [Restores(GH, "ContainsNeighbour")]
        public static bool GridHelper_ContainsNeighbour(List<Vector2Int> a_coordinates, Vector2Int a_position) {
            Vector2Int[] directions = GridHelper.Directions;
            for (int i = 0; i < directions.Length; i++) {
                if (a_coordinates.Contains(a_position + directions[i])) return true;
            }
            return false;
        }

        [Restores(GH, "ContainsNeighbourCardinal")]
        public static bool GridHelper_ContainsNeighbourCardinal(List<Vector2Int> a_coordinates, Vector2Int a_position) {
            if (a_coordinates.Contains(a_position + GridHelper.TC)) return true;
            if (a_coordinates.Contains(a_position + GridHelper.BC)) return true;
            if (a_coordinates.Contains(a_position + GridHelper.ML)) return true;
            if (a_coordinates.Contains(a_position + GridHelper.MR)) return true;
            return false;
        }

        [Restores(GH, "IsSurrounded")]
        public static bool GridHelper_IsSurrounded(List<Vector2Int> a_points, Vector2Int a_point) {
            Vector2Int[] directions = GridHelper.Directions;
            for (int i = 0; i < directions.Length; i++) {
                if (!a_points.Contains(a_point + directions[i])) return false;
            }
            return true;
        }

        [Restores(GH, "IsContiguous")]
        public static bool GridHelper_IsContiguous(List<Vector2Int> a_points) {
            using (GridHelper.__f_s_isContiguous().Auto()) {
                if (a_points == null || a_points.Count == 0) return false;
                if (a_points.Count == 1) return true;
                using (ThreadSafeHashSetPool<Vector2Int>.Get(out HashSet<Vector2Int> all))
                using (ThreadSafeListPool<Vector2Int>.Get(out List<Vector2Int> queue))
                using (ThreadSafeHashSetPool<Vector2Int>.Get(out HashSet<Vector2Int> visited)) {
                    all.AddAll(a_points);
                    queue.Add(a_points[0]);
                    visited.Add(a_points[0]);
                    while (queue.Count > 0) {
                        Vector2Int current = queue[0];
                        queue.RemoveAt(0);
                        Vector2Int[] directions = GridHelper.Directions_NoDiagonal;
                        for (int i = 0; i < directions.Length; i++) {
                            Vector2Int next = current + directions[i];
                            if (!all.Contains(next)) continue;
                            if (visited.Contains(next)) continue;
                            queue.Add(next);
                            visited.Add(next);
                        }
                    }
                    return visited.Count == a_points.Count;
                }
            }
        }

        [Restores(GH, "IsContiguousWithoutPoint")]
        public static bool GridHelper_IsContiguousWithoutPoint(List<Vector2Int> a_points, Vector2Int a_point) {
            using (GridHelper.__f_s_isContiguousWithoutPoint().Auto()) {
                if (a_points == null || a_points.Count == 0) return false;
                if (a_points.Count == 1) return false;
                // Inlined IsSurrounded.
                if (GridHelper_IsSurrounded(a_points, a_point)) return true;
                using (ThreadSafeListPool<Vector2Int>.Get(out List<Vector2Int> remaining)) {
                    foreach (Vector2Int point in a_points) {
                        if (point == a_point) continue;
                        remaining.Add(point);
                    }
                    return GridHelper.IsContiguous(remaining);
                }
            }
        }

        // ================= adjacency on grid cell indexes =================
        [Restores(GH, "ContainsOrIsAdjacentTo")]
        public static bool GridHelper_ContainsOrIsAdjacentToSet(LevelData.Level a_level, HashSet<int> a_cells, HashSet<int> a_toCheck) {
            if (a_cells == null) return false;
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[a_level.LevelIndex];
            if (a_cells.ContainsAny(a_toCheck)) return true;
            foreach (int cell in a_toCheck) {
                if (GridHelper.IsAdjacentTo(grid, a_cells, cell)) return true;
            }
            return false;
        }

        [Restores(GH, "ContainsOrIsAdjacentTo")]
        public static bool GridHelper_ContainsOrIsAdjacentToCell(LevelData.Level a_level, HashSet<int> a_cells, int a_toCheck) {
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[a_level.LevelIndex];
            if (a_cells.Contains(a_toCheck)) return true;
            return GridHelper.IsAdjacentTo(grid, a_cells, a_toCheck);
        }

        [Restores(GH, "GetNeighbourIndexes")]
        public static void GridHelper_GetNeighbourIndexes(GridManager.Grid a_grid, int a_index, ref List<int> a_pool) {
            if (!a_grid.TryGetCellAtIndex(a_index, out GridCell cell)) return;
            Vector2Int[] directions = GridHelper.Directions;
            for (int i = 0; i < directions.Length; i++) {
                if (a_grid.TryGetCellAtCoord(cell.Coordinates + directions[i], out GridCell neighbour)) a_pool.Add(neighbour.Index);
            }
        }

        [Restores(GH, "IsAdjacentTo")]
        public static bool GridHelper_IsAdjacentTo(GridManager.Grid a_grid, HashSet<int> a_cells, int a_toCheck) {
            if (a_toCheck < 0 || a_toCheck >= a_grid.Cells.Length) return false;
            GridCell cell = a_grid.Cells[a_toCheck];
            foreach (int index in a_cells) {
                if (index < 0 || index >= a_grid.Cells.Length) continue;
                GridCell other = a_grid.Cells[index];
                Vector2Int delta = other.Coordinates - cell.Coordinates;
                if (Mathf.Abs(delta.x) <= 1 && Mathf.Abs(delta.y) <= 1) return true;
            }
            return false;
        }

        // Land or road terrain that walking agents may use.
        static bool IsWalkableGround(TerrainType a_terrain) =>
            (a_terrain.m_category == TerrainType.ECategory.Land || a_terrain.m_category == TerrainType.ECategory.Road)
            && (a_terrain.m_allowedPathingAgents & PathFilter.WALKABLE) != 0;

        [Restores(GH, "GetAdjacentWalkable")]
        public static void GridHelper_GetAdjacentWalkable(GridManager.Grid a_grid, HashSet<int> a_potentialCells, ref HashSet<int> a_validCells) {
            foreach (int cell in a_potentialCells) {
                if (GridHelper.IsAdjacentWalkable(a_grid, cell)) a_validCells.Add(cell);
            }
        }

        [Restores(GH, "IsAdjacentWalkable")]
        public static bool GridHelper_IsAdjacentWalkable(GridManager.Grid a_grid, int a_cell) {
            if (!a_grid.TryGetCellAtIndex(a_cell, out GridCell cell)) return false;
            if (IsWalkableGround(cell.Terrain)) return true;
            using (ThreadSafeListPool<int>.Get(out List<int> neighbours)) {
                GridHelper.GetNeighbourIndexes(a_grid, a_cell, ref neighbours);
                foreach (int index in neighbours) {
                    if (!a_grid.TryGetCellAtIndex(index, out GridCell neighbour)) continue;
                    if (IsWalkableGround(neighbour.Terrain)) return true;
                }
                return false;
            }
        }

        [Restores(GH, "SplitIntoAdjacentGroups")]
        public static bool GridHelper_SplitIntoAdjacentGroups(List<int> a_availableIndexes, GridManager.Grid a_grid, ref List<GridHelper.CellGroup> a_cellIndexGroups) {
            if (a_availableIndexes == null || a_availableIndexes.Count == 0) return false;
            while (a_availableIndexes.Count > 0) {
                using (ThreadSafeListPool<int>.Get(out List<int> checkedIndexes))
                using (ThreadSafeListPool<int>.Get(out List<int> toCheckIndexes)) {
                    int first = a_availableIndexes[0];
                    a_availableIndexes.RemoveAt(0);
                    toCheckIndexes.Add(first);
                    GridHelper.CellGroup group = default;
                    group.Flood(a_grid, ref a_availableIndexes, ref checkedIndexes, ref toCheckIndexes);
                    a_cellIndexGroups.Add(group);
                }
            }
            return a_cellIndexGroups.Count > 1;
        }

        [Restores("Core.Grids.GridHelper/CellGroup", "Flood")]
        public static void CellGroup_Flood(ref GridHelper.CellGroup self, GridManager.Grid a_grid, ref List<int> a_availableIndexes,
            ref List<int> a_checkedIndexes, ref List<int> a_toCheckIndexes) {
            if (self.Cells == null) self.Cells = new HashSet<int>();
            while (a_toCheckIndexes.Count > 0) {
                int index = a_toCheckIndexes[0];
                a_toCheckIndexes.RemoveAt(0);
                a_checkedIndexes.Add(index);
                self.Cells.Add(index);
                using (ThreadSafeListPool<int>.Get(out List<int> neighbours)) {
                    GridHelper.GetNeighbourIndexes(a_grid, index, ref neighbours);
                    foreach (int neighbour in neighbours) {
                        if (!a_availableIndexes.Contains(neighbour)) continue;
                        if (self.Cells.Contains(neighbour)) continue;
                        if (a_toCheckIndexes.Contains(neighbour)) continue;
                        if (a_checkedIndexes.Contains(neighbour)) continue;
                        a_toCheckIndexes.Add(neighbour);
                    }
                }
            }
            a_availableIndexes.RemoveMultiple(self.Cells);
        }

        // ================= cell collection =================
        // Rows a_minY..a_maxY-1, columns a_minX..a_maxX-1, cells off the grid skipped.
        static void AddCellsInRange(Grid2D a_grid, int a_minX, int a_minY, int a_maxX, int a_maxY, List<int> a_cells) {
            for (int y = a_minY; y < a_maxY; y++) {
                if (y < 0 || y >= a_grid.Height) continue;
                for (int x = a_minX; x < a_maxX; x++) {
                    if (x < 0 || x >= a_grid.Width) continue;
                    if (GridHelper.GetIndexForCoordinates(a_grid, new Vector2Int(x, y), out int index)) a_cells.Add(index);
                }
            }
        }

        [Restores(GH, "GetCellsInRadius")]
        public static void GridHelper_GetCellsInRadius(Grid2D a_grid, Vector3 a_worldPosition, float a_radius, ref List<int> a_cells) {
            float left = a_worldPosition.x - a_radius;
            float bottom = a_worldPosition.z - a_radius;
            float size = a_radius + a_radius;
            int minX = Mathf.FloorToInt(left);
            int minY = Mathf.FloorToInt(bottom);
            int maxX = Mathf.CeilToInt(left + size);
            int maxY = Mathf.CeilToInt(size + bottom);
            AddCellsInRange(a_grid, minX, minY, maxX, maxY, a_cells);
        }

        [Restores(GH, "GetCellsInRect")]
        public static void GridHelper_GetCellsInRectInt(Grid2D a_grid, RectInt a_rect, bool a_inclusiveOfMax, ref List<int> a_cells) =>
            GridHelper.GetCellsInRect(a_grid, a_rect.min, a_rect.max, a_inclusiveOfMax, ref a_cells);

        [Restores(GH, "GetCellsInRect")]
        public static void GridHelper_GetCellsInRect(Grid2D a_grid, Vector2Int a_min, Vector2Int a_max, bool a_inclusiveOfMax, ref List<int> a_cells) {
            int maxX = a_max.x, maxY = a_max.y;
            if (a_inclusiveOfMax) {
                maxX++;
                maxY++;
            }
            AddCellsInRange(a_grid, a_min.x, a_min.y, maxX, maxY, a_cells);
        }

        // Every cell whose unit square comes within a_radius of the position.
        [Restores(GH, "GetCellsInRadiusOverlap")]
        public static void GridHelper_GetCellsInRadiusOverlap(GridManager.Grid a_grid, Vector3 a_unityWorldPos, float a_radius, ref List<int> a_cells) {
            Vector3 pos = GridHelper.UnityWorldToGridSpace(a_grid, a_unityWorldPos);
            float px = pos.x, pz = pos.z;
            int minX = Mathf.FloorToInt(px - a_radius);
            int minY = Mathf.FloorToInt(pz - a_radius);
            int maxX = Mathf.CeilToInt(px + a_radius);
            int maxY = Mathf.CeilToInt(pz + a_radius);
            float radiusSqr = a_radius * a_radius;
            for (int y = minY; y <= maxY; y++) {
                for (int x = minX; x <= maxX; x++) {
                    float dx = Mathf.Clamp(px, x, x + 1) - px;
                    float dz = Mathf.Clamp(pz, y, y + 1) - pz;
                    if (dz * dz + dx * dx > radiusSqr) continue;
                    if (GridHelper.GetIndexForCoordinates(a_grid, new Vector2Int(x, y), out int index)) a_cells.Add(index);
                }
            }
        }

        // ================= distances / angles between positions =================
        [Restores(GH, "TryGetDistance")]
        public static bool GridHelper_TryGetDistance(LevelPosition a_aPosition, LevelPosition a_bPosition, out int a_distance) {
            a_distance = int.MaxValue;
            GridManager.Grid gridA = GridManager.Instance.m_indexToGrid[a_aPosition.Level.LevelIndex];
            if (!GridHelper.GetClosestIndexAtWorldPosition(gridA, a_aPosition.WorldPosition, true, out int indexA)) return false;
            GridManager.Grid gridB = GridManager.Instance.m_indexToGrid[a_bPosition.Level.LevelIndex];
            if (!GridHelper.GetClosestIndexAtWorldPosition(gridB, a_bPosition.WorldPosition, true, out int indexB)) return false;
            PathNode nodeA = PathGrid.__f_m_nodes(gridA.PathGrid)[indexA];
            PathNode nodeB = PathGrid.__f_m_nodes(gridB.PathGrid)[indexB];
            return PathingUtils.TryGetShortestDistance(nodeA, nodeB, out a_distance, PathingUtils.__f_s_mainThreadPathData());
        }

        [Restores(GH, "TryGetDistance")]
        public static bool GridHelper_TryGetDistanceActors(int a_actorA, int a_actorB, out int a_distance) {
            a_distance = int.MaxValue;
            if (!PosC.Components.TryGet(a_actorA, out PosC posA)) return false;
            if (!PosC.Components.TryGet(a_actorB, out PosC posB)) return false;
            return GridHelper.TryGetDistance(posA.Position, posB.Position, out a_distance);
        }

        static bool DistanceOnSameLevel(LevelPosition a_positionA, LevelPosition a_positionB, out float a_distance) {
            if (a_positionA.Level.LevelIndex != a_positionB.Level.LevelIndex) {
                a_distance = 0f;
                return false;
            }
            Vector3 a = a_positionA.WorldPosition, b = a_positionB.WorldPosition;
            a_distance = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
            return true;
        }

        [Restores(GH, "TryGetDistanceOnSameLevel")]
        public static bool GridHelper_TryGetDistanceOnSameLevelActors(int a_actorA, int a_actorB, out float a_distance) {
            a_distance = 0f;
            if (!PosC.Components.TryGet(a_actorA, out PosC posA)) return false;
            if (!PosC.Components.TryGet(a_actorB, out PosC posB)) return false;
            return DistanceOnSameLevel(posA.Position, posB.Position, out a_distance);
        }

        [Restores(GH, "TryGetDistanceOnSameLevel")]
        public static bool GridHelper_TryGetDistanceOnSameLevel(ref PosC a_actorA, ref PosC a_actorB, out float a_distance) =>
            DistanceOnSameLevel(a_actorA.Position, a_actorB.Position, out a_distance);

        // Despite the name this is a dot product: 1 = target straight ahead of the source, -1 = behind.
        [Restores(GH, "TryGetQuickAngle")]
        public static bool GridHelper_TryGetQuickAngle(int a_source, int a_target, out float a_angle) {
            a_angle = 0f;
            if (!RotC.Components.TryGet(a_source, out RotC rotation)) return false;
            if (!PosC.Components.TryGet(a_source, out PosC sourcePos)) return false;
            if (!PosC.Components.TryGet(a_target, out PosC targetPos)) return false;
            LevelPosition source = sourcePos.Position, target = targetPos.Position;
            if (source.Level.LevelIndex != target.Level.LevelIndex) return false;
            Vector3 direction = (target.WorldPosition - source.WorldPosition).normalized;
            Vector3 heading = rotation.Heading;
            a_angle = direction.x * heading.x + heading.y * 0f + direction.z * heading.z;
            return true;
        }

        [Restores(GH, "IsInSameCell")]
        public static bool GridHelper_IsInSameCell(LevelPosition a_positionA, LevelPosition a_positionB) {
            if (a_positionA.Level.LevelIndex != a_positionB.Level.LevelIndex) return false;
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[a_positionA.Level.LevelIndex];
            if (grid == null) return false;
            if (!grid.TryGetCellAtWorldPos(a_positionA.WorldPosition, out GridCell cellA)) return false;
            if (!grid.TryGetCellAtWorldPos(a_positionB.WorldPosition, out GridCell cellB)) return false;
            return cellA.Index == cellB.Index;
        }

        [Restores(GH, "GetSafePosition")]
        public static bool GridHelper_GetSafePosition(LevelPosition a_position, out LevelPosition a_safePosition, PathFilter a_filter) {
            a_safePosition = a_position;
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[a_position.Level.LevelIndex];
            if (!grid.TryGetNearestPathablePos(a_position.Position, out Vector3 safe, a_filter)) return false;
            a_safePosition = new LevelPosition(safe, a_position.Level);
            return true;
        }

        [Restores(GH, "ScreenToGridSize")]
        public static float GridHelper_ScreenToGridSize(float a_size) => a_size / (Screen.height / 10f);

        // Editor-only handles drawing: both bodies are empty in the shipped build.
        [Restores(GH, "DrawOutlineHandles")]
        public static void GridHelper_DrawOutlineHandles(List<Vector2Int> a_cells, float a_size, float a_thickness, float padding, Color a_colour,
            GridHelper.Vector2IntDelegate a_coordsToScreen) { }

        [Restores(GH, "DrawDottedOutlineHandles")]
        public static void GridHelper_DrawDottedOutlineHandles(List<Vector2Int> a_cells, float a_size, float a_dottedLength, float padding, Color a_colour,
            GridHelper.Vector2IntDelegate a_coordsToScreen) { }
    }
}
