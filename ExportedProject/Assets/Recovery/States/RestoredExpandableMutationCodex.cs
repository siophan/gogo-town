using System;
using System.Threading;
using Core.Grids.Expandable;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredExpandableMutationCodex
    {
        private const string TypeName = "Core.Grids.Expandable.ExpandableGrid`1";

        [Restores(TypeName, "add_OnCellChanged")]
        public static void AddListener<T>(ExpandableGrid<T> self, Action value)
        {
            ref Action field = ref ExpandableGrid<T>.__f_OnCellChanged(self);
            Action current = field;
            Action before;
            do
            {
                before = current;
                Action combined = (Action)Delegate.Combine(before, value);
                current = Interlocked.CompareExchange(ref field, combined, before);
            }
            while (!ReferenceEquals(current, before));
        }

        [Restores(TypeName, "remove_OnCellChanged")]
        public static void RemoveListener<T>(ExpandableGrid<T> self, Action value)
        {
            ref Action field = ref ExpandableGrid<T>.__f_OnCellChanged(self);
            Action current = field;
            Action before;
            do
            {
                before = current;
                Action removed = (Action)Delegate.Remove(before, value);
                current = Interlocked.CompareExchange(ref field, removed, before);
            }
            while (!ReferenceEquals(current, before));
        }

        [Restores(TypeName, "Set")]
        public static void Set<T>(ExpandableGrid<T> self, Vector2Int position, T value, bool expand)
        {
            self.Set(position.x, position.y, value, expand);
        }

        [Restores(TypeName, "Set")]
        public static void Set<T>(ExpandableGrid<T> self, int x, int y, T value, bool expand)
        {
            if (x >= ExpandableGrid<T>.__f_m_width(self) || y >= ExpandableGrid<T>.__f_m_height(self))
            {
                if (!expand)
                {
                    return;
                }
                self.ExpandToFit(x, y);
            }
            self.Set(y * ExpandableGrid<T>.__f_m_width(self) + x, value);
        }

        [Restores(TypeName, "Set")]
        public static bool Set<T>(ExpandableGrid<T> self, int index, T value)
        {
            if (index < 0 || index >= ExpandableGrid<T>.__f_m_cells(self).Count)
            {
                return false;
            }
            var cell = ExpandableGrid<T>.__f_m_cells(self)[index];
            if (cell.Filled && cell.Data.Equals(value))
            {
                return false;
            }
            if (ExpandableGrid<T>.__f_m_clearOnDefault(self) && value.Equals(self.DefaultValue))
            {
                self.Clear(index, true);
                return true;
            }
            ExpandableGrid<T>.__f_m_cells(self)[index].Data = value;
            ExpandableGrid<T>.__f_m_cells(self)[index].Filled = true;
            ExpandableGrid<T>.__f_m_filledCountDirty(self) = true;
            ExpandableGrid<T>.__f_OnCellChanged(self)?.Invoke();
            return true;
        }

        [Restores(TypeName, "Clear")]
        public static bool Clear<T>(ExpandableGrid<T> self, Vector2Int position, bool clearToDefault)
        {
            return self.Clear(position.y * ExpandableGrid<T>.__f_m_width(self) + position.x, clearToDefault);
        }

        [Restores(TypeName, "Clear")]
        public static bool Clear<T>(ExpandableGrid<T> self, int x, int y, bool clearToDefault)
        {
            return self.Clear(y * ExpandableGrid<T>.__f_m_width(self) + x, clearToDefault);
        }

        [Restores(TypeName, "Clear")]
        public static bool Clear<T>(ExpandableGrid<T> self, int index, bool clearToDefault)
        {
            if (index < 0 || index >= ExpandableGrid<T>.__f_m_cells(self).Count)
            {
                return false;
            }
            var cell = ExpandableGrid<T>.__f_m_cells(self)[index];
            if (!cell.Filled)
            {
                return false;
            }
            cell.Filled = false;
            cell.Data = clearToDefault && ExpandableGrid<T>.__f_m_hasDefaultValue(self)
                ? ExpandableGrid<T>.__f_m_defaultValue(self) : default;
            ExpandableGrid<T>.__f_m_filledCountDirty(self) = true;
            ExpandableGrid<T>.__f_OnCellChanged(self)?.Invoke();
            return true;
        }

        [Restores(TypeName, "ClearAll")]
        public static void ClearAll<T>(ExpandableGrid<T> self, bool clearToDefault)
        {
            for (int i = 0; i < ExpandableGrid<T>.__f_m_cells(self).Count; i++)
            {
                self.Clear(i, clearToDefault);
            }
        }

        [Restores(TypeName, "Fill")]
        public static void Fill<T>(ExpandableGrid<T> self, T value, bool overwrite)
        {
            for (int i = 0; i < ExpandableGrid<T>.__f_m_cells(self).Count; i++)
            {
                if (overwrite || !ExpandableGrid<T>.__f_m_cells(self)[i].Filled)
                {
                    self.Set(i, value);
                }
            }
        }
    }
}
