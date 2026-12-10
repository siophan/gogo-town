using System.Collections.Generic;
using Core.Grids;
using Core.Grids.Expandable;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredExpandableMatchingCodex
    {
        private const string TypeName = "Core.Grids.Expandable.ExpandableGrid`1";

        [Restores(TypeName, "IsMatching")]
        public static bool IsMatching<T>(ExpandableGrid<T> self, Vector2Int first, Vector2Int second)
        {
            return self.TryGetData(first, out var firstValue)
                && self.TryGetData(second, out var secondValue)
                && firstValue.Equals(secondValue);
        }

        [Restores(TypeName, "HasMatchingNeighbour")]
        public static bool HasMatchingNeighbour<T>(ExpandableGrid<T> self, ExpandableGrid<T>.Cell cell,
            GridHelper.ECardinalDirection direction, out Vector2Int coordinates)
        {
            return self.GetCellInDirection(cell.Coords, direction, out coordinates)
                && self.IsFilled(coordinates)
                && self.IsMatching(cell.Coords, coordinates);
        }

        [Restores(TypeName, "GetNeighboursWithData")]
        public static void GetNeighboursWithData<T>(ExpandableGrid<T> self, Vector2Int cell,
            T data, ref HashSet<Vector2Int> values)
        {
            if (values.Contains(cell))
            {
                return;
            }
            values.Add(cell);
            var neighbours = new HashSet<Vector2Int>();
            self.GetSurroundingCells(cell, ref neighbours, false);
            foreach (var neighbour in neighbours)
            {
                if (self.TryGetData(neighbour, out var neighbourValue) && neighbourValue.Equals(data))
                {
                    self.GetNeighboursWithData(neighbour, data, ref values);
                }
            }
        }

        [Restores(TypeName, "AreaAllCellsInRangeEqualTo")]
        public static bool AreaAllCellsInRangeEqualTo<T>(ExpandableGrid<T> self, T value,
            int startY, int endY, int startX, int endX)
        {
            if (startY == -1)
            {
                startY = 0;
            }
            if (endY == -1)
            {
                endY = ExpandableGrid<T>.__f_m_height(self) - 1;
            }
            if (endX == -1)
            {
                endX = ExpandableGrid<T>.__f_m_width(self) - 1;
            }
            for (int y = startY; y <= endY; y++)
            {
                for (int x = startX; x <= endX; x++)
                {
                    if (self.TryGetData(x, y, out var found))
                    {
                        if (!found.Equals(value))
                        {
                            return false;
                        }
                    }
                    else if (!value.Equals(self.DefaultValue))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        [Restores(TypeName, "GetAllInRangeWithValue")]
        public static List<ExpandableGrid<T>.Cell> GetAllInRangeWithValue<T>(ExpandableGrid<T> self, T value,
            int startRow, int endRow, int startColumn, int endColumn)
        {
            var result = new List<ExpandableGrid<T>.Cell>();
            if (endRow == -1)
            {
                endRow = ExpandableGrid<T>.__f_m_height(self) - 1;
            }
            if (endColumn == -1)
            {
                endColumn = ExpandableGrid<T>.__f_m_width(self) - 1;
            }
            for (int row = startRow; row <= endRow; row++)
            {
                for (int column = startColumn; column <= endColumn; column++)
                {
                    int index = row * ExpandableGrid<T>.__f_m_width(self) + column;
                    if (self.TryGetData(index, out var found) && found.Equals(value))
                    {
                        result.Add(ExpandableGrid<T>.__f_m_cells(self)[index]);
                    }
                }
            }
            return result;
        }
    }
}
