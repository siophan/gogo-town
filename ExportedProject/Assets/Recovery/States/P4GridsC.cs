using System;
using System.Collections.Generic;
using Core.Grids.Expandable;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Pass par4, area "grids": Core.Grids.Expandable.ExpandableMultiGrid`1 and StackedExpandableGrid`2
    // (shared generic code, read with the type rgctx tables).
    public static class P4GridsC
    {
        const string MULTI = "Core.Grids.Expandable.ExpandableMultiGrid`1";
        const string STACK = "Core.Grids.Expandable.StackedExpandableGrid`2";

        // ---------------- ExpandableMultiGrid<T> ----------------

        [Restores(MULTI, "get_Cells")]
        public static List<ExpandableGrid<T>.Cell> Multi_get_Cells<T>(ExpandableMultiGrid<T> self) {
            return ExpandableMultiGrid<T>.__f_m_activeGrid(self).Cells;
        }

        [Restores(MULTI, "get_Width")]
        public static int Multi_get_Width<T>(ExpandableMultiGrid<T> self) {
            return ExpandableMultiGrid<T>.__f_m_activeGrid(self).Width;
        }

        [Restores(MULTI, "get_Height")]
        public static int Multi_get_Height<T>(ExpandableMultiGrid<T> self) {
            return ExpandableMultiGrid<T>.__f_m_activeGrid(self).Height;
        }

        [Restores(MULTI, "get_ActiveGrid")]
        public static ExpandableGrid<T> Multi_get_ActiveGrid<T>(ExpandableMultiGrid<T> self) {
            return ExpandableMultiGrid<T>.__f_m_activeGrid(self);
        }

        [Restores(MULTI, "get_LastGrid")]
        public static ExpandableGrid<T> Multi_get_LastGrid<T>(ExpandableMultiGrid<T> self) {
            return ExpandableMultiGrid<T>.__f_m_lastGrid(self);
        }

        [Restores(MULTI, ".ctor")]
        public static void Multi_Ctor<T>(ExpandableMultiGrid<T> self, string a_id, int a_width, int a_height) {
            ExpandableMultiGrid<T>.__f_m_activeGrid(self) = new ExpandableGrid<T>(a_id, a_width, a_height);
        }

        [Restores(MULTI, "SetLastGrid")]
        public static void Multi_SetLastGrid<T>(ExpandableMultiGrid<T> self, ExpandableGrid<T> a_lastGrid) {
            ExpandableMultiGrid<T>.__f_m_lastGrid(self) = a_lastGrid;
        }

        [Restores(MULTI, "GetAllInRangeWithValue")]
        public static List<ExpandableGrid<T>.Cell> Multi_GetAllInRangeWithValue<T>(ExpandableMultiGrid<T> self, int a_value, int a_startRow, int a_endRow, int a_startColumn, int a_endColumn) {
            List<ExpandableGrid<T>.Cell> list = new List<ExpandableGrid<T>.Cell>();
            for (int row = a_startRow; row <= a_endRow; row++) {
                for (int col = a_startColumn; col <= a_endColumn; col++) {
                    ExpandableGrid<T> grid = self.GetGrid(col, row, out int modX, out int modY);
                    int index = grid.GetIndex(modX, modY);
                    if (grid.TryGetData(index, out T data)) {
                        if (data.Equals((object)a_value)) {
                            list.Add(grid.Cells[index]);
                        }
                    }
                }
            }
            return list;
        }

        [Restores(MULTI, "GetGrid")]
        public static ExpandableGrid<T> Multi_GetGrid<T>(ExpandableMultiGrid<T> self, int a_x, int a_y, out int a_modX, out int a_modY) {
            if (a_x >= 0 && a_y >= 0) {
                a_modX = a_x;
                a_modY = a_y;
                return self.ActiveGrid;
            }
            if (self.LastGrid != null) {
                a_modX = (a_x < 0) ? (self.Width + a_x) : a_x;
                a_modY = (a_y < 0) ? (a_y + self.Height) : a_y;
                return self.LastGrid;
            }
            a_modX = (a_x < 0) ? 0 : a_x;
            a_modY = (a_y < 0) ? 0 : a_y;
            return self.ActiveGrid;
        }

        // ---------------- StackedExpandableGrid<TKey, TValue> ----------------

        [Restores(STACK, "get_Stacks")]
        public static List<StackedExpandableGrid<TKey, TValue>.GridData> Stack_get_Stacks<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self) {
            return StackedExpandableGrid<TKey, TValue>.__f_m_gridStack(self);
        }

        [Restores(STACK, ".ctor")]
        public static void Stack_Ctor<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, int a_width, int a_height) {
            StackedExpandableGrid<TKey, TValue>.__f_m_gridStack(self) = new List<StackedExpandableGrid<TKey, TValue>.GridData>();
            StackedExpandableGrid<TKey, TValue>.__f_m_height(self) = a_height;
            StackedExpandableGrid<TKey, TValue>.__f_m_width(self) = a_width;
        }

        [Restores(STACK, "AddStack")]
        public static ExpandableGrid<TValue> Stack_AddStack<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, TKey a_key) {
            StackedExpandableGrid<TKey, TValue>.GridData gridData = new StackedExpandableGrid<TKey, TValue>.GridData();
            gridData.Key = a_key;
            gridData.Grid = new ExpandableGrid<TValue>(a_key.ToString(),
                StackedExpandableGrid<TKey, TValue>.__f_m_width(self), StackedExpandableGrid<TKey, TValue>.__f_m_height(self));
            StackedExpandableGrid<TKey, TValue>.__f_m_gridStack(self).Add(gridData);
            return gridData.Grid;
        }

        [Restores(STACK, "AddStack")]
        public static ExpandableGrid<TValue> Stack_AddStack<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, TKey a_key, TValue a_defaultValue) {
            StackedExpandableGrid<TKey, TValue>.GridData gridData = new StackedExpandableGrid<TKey, TValue>.GridData();
            gridData.Key = a_key;
            gridData.Grid = new ExpandableGrid<TValue>(a_key.ToString(),
                StackedExpandableGrid<TKey, TValue>.__f_m_width(self), StackedExpandableGrid<TKey, TValue>.__f_m_height(self),
                a_defaultValue, false);
            StackedExpandableGrid<TKey, TValue>.__f_m_gridStack(self).Add(gridData);
            return gridData.Grid;
        }

        [Restores(STACK, "RemoveStack")]
        public static bool Stack_RemoveStack<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, TKey a_key) {
            List<StackedExpandableGrid<TKey, TValue>.GridData> stack = StackedExpandableGrid<TKey, TValue>.__f_m_gridStack(self);
            for (int i = 0; i < stack.Count; i++) {
                if (stack[i].Key.Equals((object)a_key)) {
                    stack.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        [Restores(STACK, "GetGridForLayer")]
        public static ExpandableGrid<TValue> Stack_GetGridForLayer<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, TKey a_key) {
            List<StackedExpandableGrid<TKey, TValue>.GridData> stack = StackedExpandableGrid<TKey, TValue>.__f_m_gridStack(self);
            for (int i = 0; i < stack.Count; i++) {
                if (stack[i].Key.Equals((object)a_key)) {
                    return stack[i].Grid;
                }
            }
            throw new Exception("Exception: Unable to find grid for " + a_key.ToString());
        }

        [Restores(STACK, "GetFirstGrid")]
        public static ExpandableGrid<TValue> Stack_GetFirstGrid<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self) {
            List<StackedExpandableGrid<TKey, TValue>.GridData> stack = StackedExpandableGrid<TKey, TValue>.__f_m_gridStack(self);
            if (stack.Count == 0) return null;
            return stack[0].Grid;
        }

        [Restores(STACK, "SetValue")]
        public static void Stack_SetValue<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, TKey a_key, int a_index, TValue a_value) {
            self.GetGridForLayer(a_key).Set(a_index, a_value);
        }

        [Restores(STACK, "SetValue")]
        public static void Stack_SetValue<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, TKey a_key, int a_x, int a_y, TValue a_value) {
            self.GetGridForLayer(a_key).Set(a_x, a_y, a_value, true);
        }

        [Restores(STACK, "ClearValue")]
        public static void Stack_ClearValue<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, TKey a_key, int a_index, bool a_clearToDefault) {
            self.GetGridForLayer(a_key).Clear(a_index, a_clearToDefault);
        }

        [Restores(STACK, "GetValue")]
        public static bool Stack_GetValue<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, TKey a_key, int a_index, out TValue a_value) {
            return self.GetGridForLayer(a_key).TryGetData(a_index, out a_value);
        }

        [Restores(STACK, "GetTopMostValue")]
        public static bool Stack_GetTopMostValue<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, int a_index, out TValue a_value, out TKey a_stack) {
            a_value = default(TValue);
            a_stack = default(TKey);
            for (int i = self.Stacks.Count - 1; i >= 0; i--) {
                StackedExpandableGrid<TKey, TValue>.GridData gridData = self.Stacks[i];
                if (gridData.Grid.TryGetData(a_index, out TValue value)) {
                    a_value = value;
                    a_stack = gridData.Key;
                    return true;
                }
            }
            return false;
        }

        [Restores(STACK, "GetValue")]
        public static bool Stack_GetValue<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, TKey a_key, int a_x, int a_y, out TValue a_value) {
            return self.GetGridForLayer(a_key).TryGetData(a_x, a_y, out a_value);
        }

        [Restores(STACK, "GetIndex")]
        public static int Stack_GetIndex<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, int a_x, int a_y) {
            ExpandableGrid<TValue> grid = self.GetFirstGrid();
            if (grid == null) return -1;
            return grid.GetIndex(a_x, a_y);
        }

        [Restores(STACK, "GetIndex")]
        public static int Stack_GetIndex<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, TKey a_key, int a_x, int a_y) {
            return self.GetGridForLayer(a_key).GetIndex(a_x, a_y);
        }

        [Restores(STACK, "GetCoordinates")]
        public static Vector2Int Stack_GetCoordinates<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, int a_index) {
            ExpandableGrid<TValue> grid = self.GetFirstGrid();
            if (grid == null) return new Vector2Int(-1, -1);
            return grid.GetCoordinates(a_index);
        }

        [Restores(STACK, "GetCoordinates")]
        public static Vector2Int Stack_GetCoordinates<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, TKey a_key, int a_index) {
            return self.GetGridForLayer(a_key).GetCoordinates(a_index);
        }

        [Restores(STACK, "AddAndClearAbove")]
        public static void Stack_AddAndClearAbove<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, TKey a_key, int a_index, TValue a_value) {
            List<StackedExpandableGrid<TKey, TValue>.GridData> stack = StackedExpandableGrid<TKey, TValue>.__f_m_gridStack(self);
            bool found = false;
            for (int i = 0; i < stack.Count; i++) {
                if (found) {
                    stack[i].Grid.Clear(a_index, true);
                } else {
                    if (stack[i].Key.Equals((object)a_key)) {
                        found = true;
                    }
                    stack[i].Grid.Set(a_index, a_value);
                }
            }
        }

        [Restores(STACK, "ClearAllAbove")]
        public static void Stack_ClearAllAbove<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, TKey a_key, int a_index, bool a_clearFinal) {
            List<StackedExpandableGrid<TKey, TValue>.GridData> stack = StackedExpandableGrid<TKey, TValue>.__f_m_gridStack(self);
            for (int i = stack.Count - 1; i >= 0; i--) {
                if (stack[i].Key.Equals((object)a_key)) {
                    if (a_clearFinal) {
                        stack[i].Grid.Clear(a_index, true);
                    }
                    return;
                }
                stack[i].Grid.Clear(a_index, true);
            }
        }

        [Restores(STACK, "ClearAll")]
        public static void Stack_ClearAll<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, bool a_clearToDefaults, bool a_clearStacks) {
            List<StackedExpandableGrid<TKey, TValue>.GridData> stack = StackedExpandableGrid<TKey, TValue>.__f_m_gridStack(self);
            for (int i = 0; i < stack.Count; i++) {
                stack[i].Grid.ClearAll(a_clearToDefaults);
            }
            if (a_clearStacks) {
                stack.Clear();
            }
        }

        [Restores(STACK, "ResizeGrid")]
        public static void Stack_ResizeGrid<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self, int a_width, int a_height) {
            StackedExpandableGrid<TKey, TValue>.__f_m_width(self) = a_width;
            StackedExpandableGrid<TKey, TValue>.__f_m_height(self) = a_height;
            List<StackedExpandableGrid<TKey, TValue>.GridData> stack = StackedExpandableGrid<TKey, TValue>.__f_m_gridStack(self);
            for (int i = 0; i < stack.Count; i++) {
                stack[i].Grid.ResizeGrid(a_width, a_height);
            }
        }

        [Restores(STACK, "Rotate")]
        public static void Stack_Rotate<TKey, TValue>(StackedExpandableGrid<TKey, TValue> self) {
            List<StackedExpandableGrid<TKey, TValue>.GridData> stack = StackedExpandableGrid<TKey, TValue>.__f_m_gridStack(self);
            for (int i = 0; i < stack.Count; i++) {
                stack[i].Grid.Rotate();
            }
        }
    }
}
