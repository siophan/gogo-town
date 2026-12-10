using System.Collections.Generic;
using Core.Grids.Expandable;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredExpandableCopyResizeCodex
    {
        private const string TypeName = "Core.Grids.Expandable.ExpandableGrid`1";

        [Restores(TypeName, "ResizeGrid")]
        public static Vector2Int Resize<T>(ExpandableGrid<T> self, int left, int top, int right, int bottom)
        {
            var saved = new List<ExpandableGrid<T>.Cell>();
            foreach (var cell in ExpandableGrid<T>.__f_m_cells(self))
            {
                if (cell.Filled)
                {
                    saved.Add(ExpandableGrid<T>.Cell.Clone(cell));
                }
            }
            int dx = right - left;
            int dy = bottom - top;
            if (dx > 0)
            {
                self.AddColumns(dx);
            }
            else if (dx < 0)
            {
                self.RemoveColumns(unchecked(-dx));
            }
            if (dy > 0)
            {
                self.AddRows(dy);
            }
            else if (dy < 0)
            {
                self.RemoveRows(unchecked(-dy));
            }
            var offset = new Vector2Int(-left, bottom);
            if (offset == Vector2Int.zero)
            {
                return Vector2Int.zero;
            }
            foreach (var cell in saved)
            {
                cell.Coords += offset;
            }
            self.ClearAll(true);
            foreach (var cell in saved)
            {
                self.Set(cell.Coords, cell.Data, false);
            }
            ExpandableGrid<T>.__f_m_filledCountDirty(self) = true;
            return offset;
        }

        [Restores(TypeName, "CopyFrom")]
        public static void CopyFrom<T>(ExpandableGrid<T> self, ExpandableGrid<T> source, bool overwrite, bool expand)
        {
            for (int i = 0; i < ExpandableGrid<T>.__f_m_cells(source).Count; i++)
            {
                var cell = ExpandableGrid<T>.__f_m_cells(source)[i];
                if (!cell.Filled)
                {
                    continue;
                }
                if (expand)
                {
                    self.ExpandToFit(cell.Coords.x - 1, cell.Coords.y - 1);
                }
                int index = cell.Coords.y * ExpandableGrid<T>.__f_m_width(self) + cell.Coords.x;
                if (index < 0 || index >= ExpandableGrid<T>.__f_m_cells(self).Count)
                {
                    continue;
                }
                if (cell.Coords.x < 0 || cell.Coords.x >= ExpandableGrid<T>.__f_m_width(self)
                    || cell.Coords.y < 0 || cell.Coords.y >= ExpandableGrid<T>.__f_m_height(self))
                {
                    continue;
                }
                if (overwrite || !ExpandableGrid<T>.__f_m_cells(self)[index].Filled)
                {
                    self.Set(cell.Coords, cell.Data, true);
                }
            }
        }

        [Restores(TypeName, "CopyFrom")]
        public static void CopyFrom<T>(ExpandableGrid<T> self, ExpandableGrid<T> source,
            int fromRowMin, int fromRowMax, int fromColumnMin, int fromColumnMax,
            int toRow, int toColumn, bool overwrite)
        {
            if (fromRowMin == -1)
            {
                fromRowMin = 0;
            }
            if (fromRowMax == -1)
            {
                fromRowMax = ExpandableGrid<T>.__f_m_width(self) - 1;
            }
            if (fromColumnMin == -1)
            {
                fromColumnMin = 0;
            }
            if (fromColumnMax == -1)
            {
                fromColumnMax = ExpandableGrid<T>.__f_m_height(self) - 1;
            }
            var offset = new Vector2Int(fromRowMin - toRow, fromColumnMin - toColumn);
            for (int i = 0; i < ExpandableGrid<T>.__f_m_cells(source).Count; i++)
            {
                var cell = ExpandableGrid<T>.__f_m_cells(source)[i];
                if (!cell.Filled || cell.Coords.x < fromRowMin || cell.Coords.x > fromRowMax
                    || cell.Coords.y < fromColumnMin || cell.Coords.y > fromColumnMax)
                {
                    continue;
                }
                Vector2Int position = cell.Coords - offset;
                int index = position.y * ExpandableGrid<T>.__f_m_width(self) + position.x;
                if (index < 0 || index >= ExpandableGrid<T>.__f_m_cells(self).Count)
                {
                    continue;
                }
                if (position.x < 0 || position.x >= ExpandableGrid<T>.__f_m_width(self)
                    || position.y < 0 || position.y >= ExpandableGrid<T>.__f_m_height(self))
                {
                    continue;
                }
                if (overwrite || !ExpandableGrid<T>.__f_m_cells(self)[index].Filled)
                {
                    self.Set(position, cell.Data, true);
                }
            }
        }
    }
}
