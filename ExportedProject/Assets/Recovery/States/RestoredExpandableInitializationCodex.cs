using System;
using System.Collections.Generic;
using Core.Grids.Expandable;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredExpandableInitializationCodex
    {
        private const string TypeName = "Core.Grids.Expandable.ExpandableGrid`1";

        [Restores(TypeName, ".ctor")]
        public static void Construct<T>(ExpandableGrid<T> self, ExpandableGrid<T> source)
        {
            ExpandableGrid<T>.__f_m_filledCountDirty(self) = true;
            ExpandableGrid<T>.__f_m_identifier(self) = ExpandableGrid<T>.__f_m_identifier(source);
            ExpandableGrid<T>.__f_m_cells(self) = new List<ExpandableGrid<T>.Cell>();
            for (int i = 0; i < ExpandableGrid<T>.__f_m_cells(source).Count; i++)
            {
                var cells = ExpandableGrid<T>.__f_m_cells(self);
                var cell = new ExpandableGrid<T>.Cell();
                cell.Coords = ExpandableGrid<T>.__f_m_cells(source)[i].Coords;
                cell.Data = ExpandableGrid<T>.__f_m_cells(source)[i].Data;
                cell.Filled = ExpandableGrid<T>.__f_m_cells(source)[i].Filled;
                cells.Add(cell);
            }
            ExpandableGrid<T>.__f_m_width(self) = ExpandableGrid<T>.__f_m_width(source);
            ExpandableGrid<T>.__f_m_height(self) = ExpandableGrid<T>.__f_m_height(source);
            ExpandableGrid<T>.__f_m_clearOnDefault(self) = ExpandableGrid<T>.__f_m_clearOnDefault(source);
            ExpandableGrid<T>.__f_m_hasDefaultValue(self) = ExpandableGrid<T>.__f_m_hasDefaultValue(source);
            ExpandableGrid<T>.__f_m_defaultValue(self) = ExpandableGrid<T>.__f_m_defaultValue(source);
        }

        [Restores(TypeName, ".ctor")]
        public static void Construct<T>(ExpandableGrid<T> self, string identifier, int width, int height)
        {
            ExpandableGrid<T>.__f_m_filledCountDirty(self) = true;
            ExpandableGrid<T>.__f_m_identifier(self) = identifier;
            ExpandableGrid<T>.__f_m_cells(self) = new List<ExpandableGrid<T>.Cell>();
            self.ResizeGrid(width, height);
        }

        [Restores(TypeName, ".ctor")]
        public static void Construct<T>(ExpandableGrid<T> self, string identifier, int width, int height,
            T defaultValue, bool clearOnDefault)
        {
            ExpandableGrid<T>.__f_m_filledCountDirty(self) = true;
            ExpandableGrid<T>.__f_m_clearOnDefault(self) = clearOnDefault;
            ExpandableGrid<T>.__f_m_defaultValue(self) = defaultValue;
            ExpandableGrid<T>.__f_m_hasDefaultValue(self) = true;
            ExpandableGrid<T>.__f_m_identifier(self) = identifier;
            ExpandableGrid<T>.__f_m_cells(self) = new List<ExpandableGrid<T>.Cell>();
            self.ResizeGrid(width, height);
        }

        [Restores(TypeName, "GetNewCell")]
        public static ExpandableGrid<T>.Cell GetNewCell<T>(ExpandableGrid<T> self, int x, int y)
        {
            var cell = new ExpandableGrid<T>.Cell();
            cell.Coords = new Vector2Int(x, y);
            cell.Data = ExpandableGrid<T>.__f_m_hasDefaultValue(self)
                ? ExpandableGrid<T>.__f_m_defaultValue(self) : default;
            cell.Filled = ExpandableGrid<T>.__f_m_hasDefaultValue(self);
            return cell;
        }

        [Restores(TypeName, "ResizeGrid")]
        public static void Resize<T>(ExpandableGrid<T> self, int width, int height)
        {
            int dx = width - ExpandableGrid<T>.__f_m_width(self);
            int dy = height - ExpandableGrid<T>.__f_m_height(self);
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
            ExpandableGrid<T>.__f_m_filledCountDirty(self) = true;
        }

        [Restores(TypeName, "ExpandToFit")]
        public static void ExpandToFit<T>(ExpandableGrid<T> self, int x, int y)
        {
            int width = ExpandableGrid<T>.__f_m_width(self);
            int height = ExpandableGrid<T>.__f_m_height(self);
            self.ResizeGrid(x >= width ? x + 1 : width, y >= height ? y + 1 : height);
        }

        [Restores(TypeName, "AddRows")]
        public static void AddRows<T>(ExpandableGrid<T> self, int count)
        {
            for (int y = ExpandableGrid<T>.__f_m_height(self);
                y < ExpandableGrid<T>.__f_m_height(self) + count; y++)
            {
                for (int x = 0; x < ExpandableGrid<T>.__f_m_width(self); x++)
                {
                    var cells = ExpandableGrid<T>.__f_m_cells(self);
                    var cell = self.GetNewCell(x, y);
                    cells.Add(cell);
                }
            }
            ExpandableGrid<T>.__f_m_height(self) += count;
        }

        [Restores(TypeName, "AddColumns")]
        public static void AddColumns<T>(ExpandableGrid<T> self, int count)
        {
            int oldWidth = ExpandableGrid<T>.__f_m_width(self);
            for (int y = 0; y < ExpandableGrid<T>.__f_m_height(self); y++)
            {
                int rowStart = (ExpandableGrid<T>.__f_m_width(self) + count) * y;
                for (int x = oldWidth; x < oldWidth + count; x++)
                {
                    var cells = ExpandableGrid<T>.__f_m_cells(self);
                    var cell = self.GetNewCell(x, y);
                    cells.Insert(rowStart + x, cell);
                }
            }
            ExpandableGrid<T>.__f_m_width(self) += count;
        }

        [Restores(TypeName, "RemoveRows")]
        public static void RemoveRows<T>(ExpandableGrid<T> self, int count)
        {
            if (count <= 0)
            {
                return;
            }
            int row = ExpandableGrid<T>.__f_m_height(self) - 1;
            for (int i = 0; i < count; i++, row--)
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
        }

        [Restores(TypeName, "RemoveColumns")]
        public static void RemoveColumns<T>(ExpandableGrid<T> self, int count)
        {
            if (count <= 0)
            {
                return;
            }
            int column = ExpandableGrid<T>.__f_m_width(self) - 1;
            for (int i = 0; i < count; i++, column--)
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
        }
    }
}
