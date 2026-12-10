using System.Collections.Generic;
using Core.Grids.Expandable;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredExpandableTransformCodex
    {
        private const string TypeName = "Core.Grids.Expandable.ExpandableGrid`1";

        [Restores(TypeName, "RemoveRow")]
        public static void RemoveRow<T>(ExpandableGrid<T> self, int row)
        {
            for (int y = row + 1; y < ExpandableGrid<T>.__f_m_height(self); y++)
            {
                for (int x = 0; x < ExpandableGrid<T>.__f_m_width(self); x++)
                {
                    ExpandableGrid<T>.__f_m_cells(self)[y * ExpandableGrid<T>.__f_m_width(self) + x].Coords
                        = new Vector2Int(x, y - 1);
                }
            }
            var cells = ExpandableGrid<T>.__f_m_cells(self);
            int width = ExpandableGrid<T>.__f_m_width(self);
            cells.RemoveRange(row * width, width);
            ExpandableGrid<T>.__f_m_height(self)--;
        }

        [Restores(TypeName, "RemoveColumn")]
        public static void RemoveColumn<T>(ExpandableGrid<T> self, int column)
        {
            for (int y = 0; y < ExpandableGrid<T>.__f_m_height(self); y++)
            {
                for (int x = column + 1; x < ExpandableGrid<T>.__f_m_width(self); x++)
                {
                    ExpandableGrid<T>.__f_m_cells(self)[y * ExpandableGrid<T>.__f_m_width(self) + x].Coords
                        = new Vector2Int(x - 1, y);
                }
            }
            for (int y = ExpandableGrid<T>.__f_m_height(self) - 1; y >= 0; y--)
            {
                ExpandableGrid<T>.__f_m_cells(self).RemoveAt(y * ExpandableGrid<T>.__f_m_width(self) + column);
            }
            ExpandableGrid<T>.__f_m_width(self)--;
        }

        [Restores(TypeName, "Shift")]
        public static void Shift<T>(ExpandableGrid<T> self, Vector2Int offset, bool expand)
        {
            var saved = new List<ExpandableGrid<T>.Cell>();
            for (int i = 0; i < ExpandableGrid<T>.__f_m_cells(self).Count; i++)
            {
                var source = ExpandableGrid<T>.__f_m_cells(self)[i];
                if (source.Filled)
                {
                    var cell = new ExpandableGrid<T>.Cell();
                    cell.Coords = source.Coords;
                    cell.Filled = true;
                    cell.Data = source.Data;
                    saved.Add(cell);
                }
            }
            self.ClearAll(true);
            for (int i = 0; i < saved.Count; i++)
            {
                Vector2Int position = saved[i].Coords + offset;
                bool inRange = position.x >= 0 && position.x < ExpandableGrid<T>.__f_m_width(self)
                    && position.y >= 0 && position.y < ExpandableGrid<T>.__f_m_height(self);
                if (inRange || expand)
                {
                    self.Set(position, saved[i].Data, expand);
                }
            }
        }

        [Restores(TypeName, "Rotate")]
        public static void Rotate<T>(ExpandableGrid<T> self)
        {
            int width = ExpandableGrid<T>.__f_m_width(self);
            int height = ExpandableGrid<T>.__f_m_height(self);
            var saved = new List<ExpandableGrid<T>.Cell>();
            for (int i = 0; i < ExpandableGrid<T>.__f_m_cells(self).Count; i++)
            {
                if (ExpandableGrid<T>.__f_m_cells(self)[i].Filled)
                {
                    var cell = new ExpandableGrid<T>.Cell();
                    int y = ExpandableGrid<T>.__f_m_cells(self)[i].Coords.y;
                    int x = ExpandableGrid<T>.__f_m_cells(self)[i].Coords.x;
                    cell.Coords = new Vector2Int(height - 1 - y, x);
                    cell.Data = ExpandableGrid<T>.__f_m_cells(self)[i].Data;
                    saved.Add(cell);
                }
            }
            self.ClearAll(true);
            self.ResizeGrid(height, width);
            for (int i = 0; i < saved.Count; i++)
            {
                self.Set(saved[i].Coords, saved[i].Data, true);
            }
        }
    }
}
