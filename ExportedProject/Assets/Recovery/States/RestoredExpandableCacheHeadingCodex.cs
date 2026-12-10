using System.Collections.Generic;
using Core.Grids;
using Core.Grids.Expandable;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredExpandableCacheHeadingCodex
    {
        [Restores("Core.Grids.Expandable.ExpandableGrid`1", "get_FilledCellCount")]
        public static int FilledCellCount<T>(ExpandableGrid<T> self)
        {
            if (ExpandableGrid<T>.__f_m_filledCountDirty(self) || ExpandableGrid<T>.__f_m_filledCount(self) == 0)
            {
                ExpandableGrid<T>.__f_m_filledCount(self) = 0;
                foreach (var cell in ExpandableGrid<T>.__f_m_cells(self))
                {
                    if (cell.Filled)
                    {
                        ExpandableGrid<T>.__f_m_filledCount(self)++;
                    }
                }
            }
            return ExpandableGrid<T>.__f_m_filledCount(self);
        }

        [Restores("Core.Grids.Expandable.ExpandableGrid`1/Cell", "Clone")]
        public static ExpandableGrid<T>.Cell Clone<T>(ExpandableGrid<T>.Cell cell)
        {
            var result = new ExpandableGrid<T>.Cell();
            result.Coords = cell.Coords;
            result.Filled = cell.Filled;
            result.Data = cell.Data;
            return result;
        }

        [Restores("Core.Grids.Expandable.ExpandableGrid`1", "TryGetNeighboursInDirection")]
        public static void TryGetNeighboursInDirection<T>(ExpandableGrid<T> self, Vector2 heading,
            float width, ref List<GridHelper.ECardinalDirection> output)
        {
            // Native code uses the zero vector as Angle's first argument, including its degenerate behavior.
            float center = Vector2.Angle(Vector2.zero, heading.normalized);
            float first = center - width * 0.5f;
            float last = center + width * 0.5f;
            if (first < 0f)
            {
                first += 360f;
            }
            if (last >= 360f)
            {
                last = 360f - last;
            }
            AddDirection(GridHelper.GetDirection(first), ref output);
            AddDirection(GridHelper.GetDirection(center), ref output);
            AddDirection(GridHelper.GetDirection(last), ref output);
        }

        private static void AddDirection(GridHelper.ECardinalDirection direction,
            ref List<GridHelper.ECardinalDirection> output)
        {
            if (!output.Contains(direction))
            {
                output.Add(direction);
            }
        }
    }
}
