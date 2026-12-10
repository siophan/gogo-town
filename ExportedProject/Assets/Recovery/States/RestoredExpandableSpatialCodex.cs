using Core.Grids;
using Core.Grids.Expandable;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredExpandableSpatialCodex
    {
        private const string TypeName = "Core.Grids.Expandable.ExpandableGrid`1";

        [Restores(TypeName, "GetIndex")]
        public static int GetIndex<T>(ExpandableGrid<T> self, int x, int y)
        {
            return y * ExpandableGrid<T>.__f_m_width(self) + x;
        }

        [Restores(TypeName, "GetIndex")]
        public static int GetIndex<T>(ExpandableGrid<T> self, Vector2Int position)
        {
            return position.y * ExpandableGrid<T>.__f_m_width(self) + position.x;
        }

        [Restores(TypeName, "GetCoordinates")]
        public static Vector2Int GetCoordinates<T>(ExpandableGrid<T> self, int index)
        {
            if (index >= 0 && index < ExpandableGrid<T>.__f_m_cells(self).Count)
            {
                return ExpandableGrid<T>.__f_m_cells(self)[index].Coords;
            }
            return new Vector2Int(-1, -1);
        }

        [Restores(TypeName, "IndexInRange")]
        public static bool IndexInRange<T>(ExpandableGrid<T> self, int index)
        {
            return index >= 0 && index < ExpandableGrid<T>.__f_m_cells(self).Count;
        }

        [Restores(TypeName, "CoordinatesInRange")]
        public static bool CoordinatesInRange<T>(ExpandableGrid<T> self, Vector2Int coordinates)
        {
            return coordinates.x >= 0 && coordinates.x < ExpandableGrid<T>.__f_m_width(self)
                && coordinates.y >= 0 && coordinates.y < ExpandableGrid<T>.__f_m_height(self);
        }

        [Restores(TypeName, "IsFilled")]
        public static bool IsFilled<T>(ExpandableGrid<T> self, int index)
        {
            return index >= 0 && index < ExpandableGrid<T>.__f_m_cells(self).Count
                && ExpandableGrid<T>.__f_m_cells(self)[index].Filled;
        }

        [Restores(TypeName, "IsFilled")]
        public static bool IsFilled<T>(ExpandableGrid<T> self, Vector2Int position)
        {
            return self.IsFilled(position.y * ExpandableGrid<T>.__f_m_width(self) + position.x);
        }

        [Restores(TypeName, "GetCellInDirection")]
        public static bool GetCellInDirection<T>(ExpandableGrid<T> self, int index,
            GridHelper.ECardinalDirection direction, out Vector2Int result)
        {
            return self.GetCellInDirection(self.GetCoordinates(index), direction, out result);
        }

        [Restores(TypeName, "GetCellInDirection")]
        public static bool GetCellInDirection<T>(ExpandableGrid<T> self, Vector2Int cell,
            GridHelper.ECardinalDirection direction, out Vector2Int result)
        {
            return GridHelper.GetCellInDirection(cell, direction, ExpandableGrid<T>.__f_m_width(self),
                ExpandableGrid<T>.__f_m_height(self), out result);
        }

        [Restores(TypeName, "HasNeighbour")]
        public static bool HasNeighbour<T>(ExpandableGrid<T> self, ExpandableGrid<T>.Cell cell,
            GridHelper.ECardinalDirection direction, out Vector2Int coordinates)
        {
            return self.GetCellInDirection(cell.Coords, direction, out coordinates)
                && self.IsFilled(coordinates);
        }

        [Restores(TypeName, "HasNeighbour")]
        public static bool HasNeighbour<T>(ExpandableGrid<T> self, Vector2Int cell,
            GridHelper.ECardinalDirection direction, out Vector2Int coordinates, bool ignoreUnfilled)
        {
            if (!self.GetCellInDirection(cell, direction, out coordinates))
            {
                return false;
            }
            return !ignoreUnfilled || self.IsFilled(coordinates);
        }

        [Restores(TypeName, "TryGetNeighbour")]
        public static bool TryGetNeighbour<T>(ExpandableGrid<T> self, ExpandableGrid<T>.Cell cell,
            GridHelper.ECardinalDirection direction, out T result)
        {
            return self.TryGetNeighbour(cell.Coords, direction, out result);
        }

        [Restores(TypeName, "TryGetNeighbour")]
        public static bool TryGetNeighbour<T>(ExpandableGrid<T> self, Vector2Int cell,
            GridHelper.ECardinalDirection direction, out T result)
        {
            if (self.GetCellInDirection(cell, direction, out var neighbour))
            {
                return self.TryGetData(neighbour, out result);
            }
            result = default(T);
            return false;
        }
    }
}
