using System;
using Core.UI;
using Core.UI.Components;
using Core.UI.Visuals.Tables;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredDynamicTableScrollCodex
    {
        private const string Owner = "Core.UI.Visuals.Tables.UIC_DynamicTable`2";

        [Restores(Owner, "CalculateItemDimensions")]
        public static void CalculateItemDimensions<TData,TVisual>(UIC_DynamicTable<TData,TVisual> self)
            where TData : class where TVisual : UIVisualBase
        {
            var item = self.ItemTransform;
            if (!item) return;
            Rect viewport = self.m_scrollRect.viewport.rect;
            Vector2 size = item.rect.size;
            bool vertical = (int)self.direction == 0;
            bool stretchX = vertical && item.anchorMin.x == 0f && Mathf.Approximately(item.anchorMax.x, 1f);
            bool stretchY = (int)self.direction == 1 && item.anchorMin.y == 0f && Mathf.Approximately(item.anchorMax.y, 1f);
            if (stretchX) size.x = viewport.width;
            if (stretchY) size.y = viewport.height;
            self.m_rawItemDimensions = size;
            float span = vertical ? viewport.width : viewport.height;
            float itemSpan = vertical ? size.x : size.y;
            int perRow = itemSpan == 0f ? 1 : Mathf.FloorToInt(span / itemSpan);
            self.m_itemsPerRow = perRow;
            int rowCount = Mathf.CeilToInt((float)self.m_data.Count / perRow);
            float gap = (span - perRow * itemSpan) / (perRow + 1);
            self.m_itemPadding = new Vector2(stretchX ? 0f : gap, stretchY ? 0f : gap);
            self.m_itemDimensions = size + self.m_itemPadding;
            float width = viewport.width;
            float height = viewport.height;
            if (vertical) height = rowCount * self.m_itemDimensions.y + self.m_itemPadding.y;
            else if ((int)self.direction == 1) width = rowCount * self.m_itemDimensions.x + self.m_itemPadding.x;
            var content = self.m_scrollRect.content;
            content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            content.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }

        [Restores(Owner, "Reposition")]
        public static void Reposition<TData,TVisual>(UIC_DynamicTable<TData,TVisual> self)
            where TData : class where TVisual : UIVisualBase
        {
            if (self.m_data == null || self.m_data.Count == 0) return;
            if (self.m_isRepositioning)
                Debug.LogException(new Exception("Trying to reposition while we are already repositioning! This is bad. Make sure you're not trying to scroll to a newly created item"));
            self.m_isRepositioning = true;
            try
            {
                self.CalculateItemDimensions();
                int perRow = Mathf.Max(1, self.m_itemsPerRow);
                bool vertical = (int)self.direction == 0;
                var scroll = self.m_scrollRect;
                float start = vertical ? scroll.content.anchoredPosition.y : -scroll.content.anchoredPosition.x;
                float extent = vertical ? scroll.viewport.rect.height : scroll.viewport.rect.width;
                float pitch = vertical ? self.m_itemDimensions.y : self.m_itemDimensions.x;
                int overflow = self.m_itemsPerRow * self.m_numOverflowRows;
                int first = Mathf.Max(0, Mathf.FloorToInt(start / pitch) * perRow - overflow);
                int last = Mathf.Min(self.m_data.Count, Mathf.CeilToInt((start + extent) / pitch) * perRow + overflow);
                if (first >= self.m_prevFirst && last <= self.m_prevLast) return;
                if (self.m_prevFirst >= 0)
                    for (int i = self.m_prevFirst; i < first; ++i)
                        self.ReturnItemToPool(self.m_data[i]);
                for (int i = last; i < self.m_prevLast; ++i)
                    self.ReturnItemToPool(self.m_data[i]);
                if (first <= self.m_prevFirst)
                {
                    self.m_prevFirst = Mathf.Min(Mathf.Max(self.m_prevFirst, 0), last);
                    self.AddNewItems(first, self.m_prevFirst);
                }
                if (last > self.m_prevLast)
                {
                    self.m_prevLast = Mathf.Max(Mathf.Max(self.m_prevLast, 0), first);
                    self.AddNewItems(self.m_prevLast, last);
                }
                self.m_prevFirst = first;
                self.m_prevLast = last;
                if (self.m_activeItems.Count != last - first)
                    Core.Debugging.Log.Error(string.Format("#LIST# Expecting: {0}, Got: {1}", last - first, self.m_activeItems.Count), null, null);
                self.RebuildNavigation();
            }
            finally
            {
                self.m_isRepositioning = false;
            }
        }

        [Restores(Owner, "DoUpdateInternal")]
        public static void UpdateScroll<TData,TVisual>(UIC_DynamicTable<TData,TVisual> self, float deltaTime)
            where TData : class where TVisual : UIVisualBase
        {
            if (!self.m_scrolling) return;
            self.m_scrollTime += deltaTime;
            var content = self.m_scrollRect.content;
            if (self.m_scrollTime >= UIC_DynamicTable<TData,TVisual>.m_scrollDuration)
            {
                content.anchoredPosition = self.m_scrollTarget;
                self.m_scrolling = false;
                return;
            }
            float t = UIC_DynamicTable<TData,TVisual>.m_scrollCurve.Evaluate(self.m_scrollTime);
            content.anchoredPosition = Vector2.Lerp(content.anchoredPosition, self.m_scrollTarget, t);
        }

        [Restores(Owner, "ScrollToIndex")]
        public static void ScrollToIndex<TData,TVisual>(UIC_DynamicTable<TData,TVisual> self, int index)
            where TData : class where TVisual : UIVisualBase
        {
            var scroll = self.m_scrollRect;
            if (self.m_data.Count == 0)
            {
                scroll.normalizedPosition = Vector2.zero;
            }
            else if (!self.TryGetActiveItem(index, out var item) ||
                !UIC_ScrollToSelection.IsFullyVisible(UIC_ScrollToSelection.EDirection.Vertical, item.Visual.gameObject, scroll))
            {
                var content = scroll.content;
                var position = content.anchoredPosition;
                float top = -self.CalculateItemPosition(index).y;
                float bottom = Mathf.Ceil(scroll.viewport.rect.height + position.y);
                self.m_scrollTarget = new Vector3(position.x,
                    Mathf.Floor(position.y) > top ? top : position.y + top + self.m_itemDimensions.y - bottom, 0f);
                content.anchoredPosition = self.m_scrollTarget;
                self.Reposition();
                return;
            }
            self.m_scrolling = false;
            self.m_scrollTime = 0f;
        }
    }
}
