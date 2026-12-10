using System.Collections.Generic;
using Core.UI;
using Core.UI.Visuals.Buttons;
using Core.UI.Visuals.Tables;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredDynamicTableItemsCodex
    {
        private const string Owner = "Core.UI.Visuals.Tables.UIC_DynamicTable`2";
        [Restores(Owner, "AddNewItems")]
        public static void AddNewItems<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, int from, int to)
            where TData : class where TVisual : UIVisualBase
        {
            for (int i = from; i < to; i++)
            {
                var visual = self.m_parent.CreatePooledChild(self.m_itemPrefab, self.m_scrollRect.content);
                if (visual is UIVisualButton button)
                {
                    button.OnSelected.AddListener(self.OnItemSelect);
                    button.OnSubmitted.AddListener(self.OnItemSubmit);
                    button.OnHovered.AddListener(self.OnItemHover);
                }
                else if (visual is UIV_ButtonWrapper wrapper)
                {
                    wrapper.OnSelected.AddListener(self.OnItemSelect);
                    wrapper.OnSubmitted.AddListener(self.OnItemSubmit);
                    wrapper.OnHover.AddListener(self.OnItemHover);
                }
                self.DisplaySpecificItem(visual, i, self.CalculateItemPosition(i));
            }
        }

        [Restores(Owner, "ReturnItemToPool")]
        public static void ReturnVisual<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, TVisual visual)
            where TData : class where TVisual : UIVisualBase
        {
            if (visual is UIVisualButton button)
            {
                button.OnSelected.RemoveListener(self.OnItemSelect);
                button.OnSubmitted.RemoveListener(self.OnItemSubmit);
                button.OnHovered.RemoveListener(self.OnItemHover);
            }
            else if (visual is UIV_ButtonWrapper wrapper)
            {
                wrapper.OnSelected.RemoveListener(self.OnItemSelect);
                wrapper.OnSubmitted.RemoveListener(self.OnItemSubmit);
                wrapper.OnHover.RemoveListener(self.OnItemHover);
            }
            self.m_parent.ReturnPooledChild(self.m_itemPrefab, visual);
        }

        [Restores(Owner, "ReturnItemToPool")]
        public static bool ReturnData<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, TData data)
            where TData : class where TVisual : UIVisualBase
        {
            for (int i = 0; i < self.m_activeItems.Count; i++)
            {
                var item = self.m_activeItems[i];
                if (!ReferenceEquals(item.Data, data)) continue;
                self.ReturnItemToPool(item.Visual);
                self.m_activeItems.RemoveAt(i);
                return true;
            }
            return false;
        }

        [Restores(Owner, "DisplaySpecificItem")]
        public static void Display<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, TVisual visual, int index, Vector2 position)
            where TData : class where TVisual : UIVisualBase
        {
            var item = new UIC_DynamicTable<TData,TVisual>.Item(index, self.m_data[index], visual);
            self.PopulateItem(visual, self.m_data[index]);
            if (visual.transform is RectTransform rect) rect.anchoredPosition = position;
            else visual.transform.localPosition = new Vector3(position.x, position.y, 0);
            self.m_activeItems.Add(item);
            if (ReferenceEquals(self.m_selectedData, self.m_data[index])) self.SelectItemAtIndex(index, false);
        }

        [Restores(Owner, "RefreshVisuals")]
        public static void RefreshVisuals<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase
        {
            foreach (var item in self.m_activeItems)
                self.RefreshVisual(item.Visual);
        }

        [Restores(Owner, "TrySelectData")]
        public static bool TrySelect<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, TData data, bool scroll)
            where TData : class where TVisual : UIVisualBase
        {
            for (int i = 0; i < self.m_data.Count; i++)
            {
                if (!ReferenceEquals(self.m_data[i], data)) continue;
                self.SelectItemAtIndex(i, scroll);
                return true;
            }
            return false;
        }

        [Restores(Owner + "/Item", ".ctor")]
        public static void MakeItem<TData,TVisual>(ref UIC_DynamicTable<TData,TVisual>.Item self, int index, TData data, TVisual visual)
            where TData : class where TVisual : UIVisualBase
        {
            self.DataIndex = index;
            self.Data = data;
            self.Visual = visual;
        }
    }
}
