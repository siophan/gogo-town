using System.Collections.Generic;
using Core.UI;
using Core.UI.Visuals.Tables;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredDynamicTableLayoutCodex
    {
        private const string Owner = "Core.UI.Visuals.Tables.UIC_DynamicTable`2";
        [Restores(Owner, ".cctor")]
        public static void CreateScrollCurve<TData, TVisual>()
            where TData : class where TVisual : UIVisualBase =>
            UIC_DynamicTable<TData, TVisual>.m_scrollCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        [Restores(Owner, ".ctor")]
        public static void Create<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase
        {
            self.m_data = new List<TData>();
            self.m_activeItems = new List<UIC_DynamicTable<TData, TVisual>.Item>();
            self.m_isInteractable = true;
            self.OnSubmit = new Callback<TVisual, TData>();
            self.OnHover = new Callback<TVisual, TData, bool>();
            self.OnSelect = new Callback<TVisual, TData>();
        }

        [Restores(Owner, "get_ItemsPerRow")]
        public static int ItemsPerRow<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase => self.m_itemsPerRow;

        [Restores(Owner, "get_NumOverflowItems")]
        public static int NumOverflowItems<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase => self.m_itemsPerRow * self.m_numOverflowRows;

        [Restores(Owner, "get_IsInteractable")]
        public static bool IsInteractable<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase => self.m_hasNavigation && self.m_isInteractable && self.m_data.Count > 0 && self.m_activeItems.Count > 0;

        [Restores(Owner, "get_HasData")]
        public static bool HasData<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase => self.m_data == null || self.m_data.Count > 0;

        [Restores(Owner, "get_Data")]
        public static List<TData> Data<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase => self.m_data;

        [Restores(Owner, "get_ScrollRect")]
        public static UnityEngine.UI.ScrollRect ScrollRect<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase => self.m_scrollRect;

        [Restores(Owner, "get_ScrollRectTransform")]
        public static RectTransform ScrollRectTransform<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase => self.m_scrollRect.transform as RectTransform;

        [Restores(Owner, "get_SelectedData")]
        public static TData SelectedData<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase => self.m_selectedData;

        [Restores(Owner, "get_ItemTransform")]
        public static RectTransform ItemTransform<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase
        {
            if (!self.itemTransform) self.itemTransform = self.m_itemPrefab.transform as RectTransform;
            return self.itemTransform;
        }

        [Restores(Owner, "SetData")]
        public static void SetData<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, List<TData> data)
            where TData : class where TVisual : UIVisualBase
        {
            self.m_data = data;
            if (self.m_emptyContainer) self.m_emptyContainer.SetActive(data.Count == 0);
            if (self.m_contentContainer) self.m_contentContainer.SetActive(data.Count > 0);
            self.Reposition();
        }

        [Restores(Owner, "GetCoords")]
        public static (int, int) GetCoords<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, int index)
            where TData : class where TVisual : UIVisualBase
        {
            int row = Mathf.FloorToInt((float)index / self.m_itemsPerRow);
            return (index - row * self.m_itemsPerRow, row);
        }

        [Restores(Owner, "GetIndex")]
        public static int GetIndex<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, (int x, int y) coords)
            where TData : class where TVisual : UIVisualBase
        {
            int columns = self.m_itemsPerRow;
            if (coords.x < 0 || coords.x >= columns || coords.y < 0 || coords.y >= Mathf.CeilToInt((float)self.m_data.Count / columns)) return -1;
            return Mathf.Clamp(coords.y * columns + coords.x, 0, self.m_data.Count - 1);
        }

        [Restores(Owner, "CalculateItemPosition")]
        public static Vector2 Position<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, int index)
            where TData : class where TVisual : UIVisualBase
        {
            int columns = Mathf.Max(1, self.m_itemsPerRow);
            int row = Mathf.FloorToInt((float)index / columns);
            int col = index - row * columns;
            int x = (int)self.direction == 0 ? col : row;
            int y = (int)self.direction == 0 ? row : col;
            return new Vector2(self.m_itemPadding.x + x * self.m_itemDimensions.x, -self.m_itemPadding.y - y * self.m_itemDimensions.y);
        }

        [Restores(Owner, "ClearSelection")]
        public static void ClearSelection<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, bool trigger)
            where TData : class where TVisual : UIVisualBase
        {
            self.m_defaultSelectionSet = false;
            if (trigger) self.OnItemSelectInternal(null, false);
            else
            {
                self.m_selectedData = null;
                self.m_selectedVisual = null;
            }
        }

        [Restores(Owner, "MoveLeft")]
        public static void MoveLeft<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase => self.MoveSelection(-1, 0);

        [Restores(Owner, "MoveRight")]
        public static void MoveRight<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase => self.MoveSelection(1, 0);

        [Restores(Owner, "MoveUp")]
        public static void MoveUp<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase => self.MoveSelection(0, 1);

        [Restores(Owner, "MoveDown")]
        public static void MoveDown<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase => self.MoveSelection(0, -1);

        [Restores(Owner, "HandleOnScrollPositionChanged")]
        public static void Scrolled<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, Vector2 position)
            where TData : class where TVisual : UIVisualBase => self.Reposition();

        [Restores(Owner, "SetCustomNavigation")]
        public static void SetCustomNavigation<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase
        {
            self.m_customNavigation = true;
            self.RebuildNavigation();
        }

        [Restores(Owner, "ClearCustomNavigation")]
        public static void ClearCustomNavigation<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase
        {
            self.m_customNavigation = false;
            self.RebuildNavigation();
        }

    }
}
