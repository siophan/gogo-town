using System.Collections.Generic;
using Core.Grids;
using Core.Grids.Expandable;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredExpandableBlocksCodex
    {
        private const string TypeName = "Core.Grids.Expandable.ExpandableGrid`1";

        [Restores(TypeName, "IsRowEmpty")]
        public static bool IsRowEmpty<T>(ExpandableGrid<T> self, int row)
        {
            int width = ExpandableGrid<T>.__f_m_width(self);
            int start = width * row;
            for (int offset = 0; offset < width; offset++)
            {
                if (ExpandableGrid<T>.__f_m_cells(self)[start + offset].Filled)
                {
                    return false;
                }
            }
            return true;
        }

        [Restores(TypeName, "IsColumnEmpty")]
        public static bool IsColumnEmpty<T>(ExpandableGrid<T> self, int column)
        {
            int height = ExpandableGrid<T>.__f_m_height(self);
            int width = ExpandableGrid<T>.__f_m_width(self);
            int index = column;
            for (int row = 0; row < height; row++, index += width)
            {
                if (ExpandableGrid<T>.__f_m_cells(self)[index].Filled)
                {
                    return false;
                }
            }
            return true;
        }

        [Restores(TypeName, "GetFilledPoints")]
        public static IEnumerable<ExpandableGrid<T>.Cell> GetFilledPoints<T>(ExpandableGrid<T> self,
            bool ignoreDefault)
        {
            for (int index = 0; index < ExpandableGrid<T>.__f_m_cells(self).Count; index++)
            {
                if (ExpandableGrid<T>.__f_m_cells(self)[index].Filled
                    && (ignoreDefault || !ExpandableGrid<T>.__f_m_cells(self)[index].Data.Equals(self.DefaultValue)))
                {
                    yield return ExpandableGrid<T>.__f_m_cells(self)[index];
                }
            }
        }

        [Restores(TypeName, "GetSurroundingCells")]
        public static void GetSurroundingCells<T>(ExpandableGrid<T> self, Vector2Int cell,
            ref HashSet<Vector2Int> values, bool ignoreUnfilled)
        {
            AddSurrounding(self, cell, GridHelper.ECardinalDirection.North, ref values, ignoreUnfilled);
            AddSurrounding(self, cell, GridHelper.ECardinalDirection.South, ref values, ignoreUnfilled);
            AddSurrounding(self, cell, GridHelper.ECardinalDirection.East, ref values, ignoreUnfilled);
            AddSurrounding(self, cell, GridHelper.ECardinalDirection.West, ref values, ignoreUnfilled);
        }

        private static void AddSurrounding<T>(ExpandableGrid<T> self, Vector2Int cell,
            GridHelper.ECardinalDirection direction, ref HashSet<Vector2Int> values, bool ignoreUnfilled)
        {
            if (self.GetCellInDirection(cell, direction, out var neighbour)
                && (!ignoreUnfilled || self.IsFilled(neighbour)) && !values.Contains(neighbour))
            {
                values.Add(neighbour);
            }
        }

        [Restores(TypeName, "GetFilledNeighbours")]
        public static void GetFilledNeighbours<T>(ExpandableGrid<T> self, ExpandableGrid<T>.Cell cell,
            ref HashSet<Vector2Int> values)
        {
            AddConnected(self, cell, GridHelper.ECardinalDirection.North, ref values);
            AddConnected(self, cell, GridHelper.ECardinalDirection.South, ref values);
            AddConnected(self, cell, GridHelper.ECardinalDirection.East, ref values);
            AddConnected(self, cell, GridHelper.ECardinalDirection.West, ref values);
        }

        private static void AddConnected<T>(ExpandableGrid<T> self, ExpandableGrid<T>.Cell cell,
            GridHelper.ECardinalDirection direction, ref HashSet<Vector2Int> values)
        {
            if (self.GetCellInDirection(cell.Coords, direction, out var neighbour)
                && self.IsFilled(neighbour) && !values.Contains(neighbour))
            {
                values.Add(neighbour);
                int index = neighbour.y * ExpandableGrid<T>.__f_m_width(self) + neighbour.x;
                self.GetFilledNeighbours(ExpandableGrid<T>.__f_m_cells(self)[index], ref values);
            }
        }

        [Restores(TypeName, "GetNeighbourBlock")]
        public static List<ExpandableGrid<T>.Cell> GetNeighbourBlock<T>(ExpandableGrid<T> self, int startingPoint)
        {
            var result = new List<ExpandableGrid<T>.Cell>();
            var coordinates = new HashSet<Vector2Int>();
            self.GetFilledNeighbours(ExpandableGrid<T>.__f_m_cells(self)[startingPoint], ref coordinates);
            foreach (var coordinate in coordinates)
            {
                int index = coordinate.y * ExpandableGrid<T>.__f_m_width(self) + coordinate.x;
                result.Add(ExpandableGrid<T>.__f_m_cells(self)[index]);
            }
            return result;
        }

        [Restores(TypeName, "GetAllBlocks")]
        public static List<List<ExpandableGrid<T>.Cell>> GetAllBlocks<T>(ExpandableGrid<T> self)
        {
            var result = new List<List<ExpandableGrid<T>.Cell>>();
            var visited = new List<Vector2Int>();
            foreach (var cell in self.GetFilledPoints(true))
            {
                if (visited.Contains(cell.Coords))
                {
                    continue;
                }
                int index = cell.Coords.y * ExpandableGrid<T>.__f_m_width(self) + cell.Coords.x;
                var block = self.GetNeighbourBlock(index);
                if (!block.Contains(cell))
                {
                    block.Add(cell);
                }
                foreach (var member in block)
                {
                    if (!visited.Contains(member.Coords))
                    {
                        visited.Add(member.Coords);
                    }
                }
                result.Add(block);
            }
            return result;
        }
    }
}
