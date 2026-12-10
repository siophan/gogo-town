using System.Collections.Generic;
using Core.Grids;
using Core.SpawnZoning;
using Core.Tools.Extensions;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredSpatialCellsCodex
    {
        private const string TypeName = "Core.SpawnZoning.SpatialCells";

        [Restores(TypeName, ".ctor")]
        public static void Construct(ref SpatialCells self, HashSet<int> indexes,
            int totalWidth, int totalHeight, GridManager.Grid grid)
        {
            self.Indexes = new List<int>();
            self.Indexes.AddRange(indexes);
            self.TotalWidth = totalWidth;
            self.TotalHeight = totalHeight;
            self.Cells = new List<GridCell>();
            foreach (int index in self.Indexes)
            {
                self.Cells.Add(Grid2D<GridCell>.__f_m_cells(grid)[index]);
            }
        }

        [Restores(TypeName, "get_Item")]
        public static GridCell GetCell(ref SpatialCells self, int index)
        {
            var cells = self.Cells;
            return cells[self.Indexes.IndexOf(index)];
        }

        [Restores(TypeName, "Encapsulate")]
        public static Vector2Int Encapsulate(ref SpatialCells self, HashSet<int> indexes)
        {
            var bounds = default(RectInt);
            for (int i = self.Indexes.Count - 1; i >= 0; i--)
            {
                if (indexes.Contains(self.Indexes[i]))
                {
                    bounds = RectExtensions.Encapsulate(bounds, self.Cells[i].Coordinates);
                    var upperCorner = new Vector2Int(self.Cells[i].Coordinates.x + 1,
                        self.Cells[i].Coordinates.y + 1);
                    bounds = RectExtensions.Encapsulate(bounds, upperCorner);
                }
            }
            return bounds.size;
        }

        [Restores(TypeName, "TryGetCellAtPosition")]
        public static bool TryGetCellAtPosition(ref SpatialCells self, int x, int y,
            out int index, out bool inSample)
        {
            bool valid = GridHelper.GetIndexForCoordinates(x, y, self.TotalWidth,
                self.TotalHeight, self.TotalWidth * self.TotalHeight, out index);
            inSample = self.Indexes.Contains(index);
            return valid && inSample;
        }

        [Restores(TypeName, "TryGetNeighbours")]
        public static bool TryGetNeighbours(ref SpatialCells self, int index, ref List<int> neighbours)
        {
            if (!GridHelper.GetCoordinatesAtIndex(index, self.TotalWidth * self.TotalHeight,
                self.TotalWidth, out _))
            {
                return false;
            }
            // The native code reads absolute direction coordinates; it does not add the cell origin.
            foreach (var direction in GridHelper.Directions)
            {
                if (self.TryGetCellAtPosition(direction.x, direction.y, out int neighbour, out bool inSample)
                    && inSample)
                {
                    neighbours.Add(neighbour);
                }
            }
            return true;
        }

        [Restores(TypeName, "HasFreeSpace")]
        public static bool HasFreeSpace(ref SpatialCells self, List<Vector2Int> pointCache,
            int cellIndex, int size)
        {
            if (size == 0)
            {
                return true;
            }
            var origin = self[cellIndex].Coordinates;
            pointCache.Clear();
            pointCache.Add(origin);
            for (int radius = 1; radius <= size; radius++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    for (int x = -radius; x <= radius; x++)
                    {
                        var point = new Vector2Int(origin.x + x, origin.y + y);
                        if (pointCache.Contains(point))
                        {
                            continue;
                        }
                        pointCache.Add(point);
                        if (self.TryGetCellAtPosition(point.x, point.y, out int index, out bool inSample)
                            && inSample && !self[index].IsFreeFromProps())
                        {
                            return false;
                        }
                    }
                }
            }
            return true;
        }
    }
}
