using Core.UI;
using Core.UI.Selectables;
using Core.UI.Visuals.Tables;
using Core.UISelection;
using UnityEngine;
using UnityEngine.UI;

namespace GGT.Recovery.States
{
    public static class RestoredDynamicTableNavigationCodex
    {
        private const string Owner = "Core.UI.Visuals.Tables.UIC_DynamicTable`2";

        [Restores(Owner, "GetSelectable")]
        public static Selectable GetSelectable<TData,TVisual>(UIC_DynamicTable<TData,TVisual> self, (int x, int y) coords)
            where TData : class where TVisual : UIVisualBase
        {
            int index = self.GetIndex(coords);
            while (coords.x >= 0 && index >= self.m_data.Count)
                index = self.GetIndex((--coords.x, coords.y));
            return index != -1 && self.TryGetActiveItem(index, out var item) && item.Visual is IButtonHolder holder
                ? holder.Button : null;
        }

        [Restores(Owner, "RebuildNavigation")]
        public static void RebuildNavigation<TData,TVisual>(UIC_DynamicTable<TData,TVisual> self)
            where TData : class where TVisual : UIVisualBase
        {
            if (!self.m_hasNavigation) return;
            foreach (var item in self.m_activeItems)
            {
                if (!(item.Visual is IButtonHolder holder)) continue;
                var button = holder.Button;
                var nav = button.navigation;
                var (x,y) = self.GetCoords(item.DataIndex);
                if (self.m_customNavigation)
                {
                    nav.mode = Navigation.Mode.None;
                }
                else
                {
                    nav.mode = Navigation.Mode.Explicit;
                    nav.selectOnLeft = self.GetSelectable((x-1,y));
                    nav.selectOnRight = self.GetSelectable((x+1,y));
                    nav.selectOnUp = self.GetSelectable((x,y-1));
                    nav.selectOnDown = self.GetSelectable((x,y+1));
                    if (x == 0 && !nav.selectOnLeft && self.m_navigateElementLeft)
                        nav.selectOnLeft = self.m_navigateElementLeft;
                    if (x == self.m_itemsPerRow-1 && !nav.selectOnRight && self.m_navigateElementRight)
                        nav.selectOnRight = self.m_navigateElementRight;
                    if (y == 0 && !nav.selectOnUp && self.m_navigateElementUp)
                        nav.selectOnUp = self.m_navigateElementUp;
                    if (!nav.selectOnDown && self.m_navigateElementDown && y == Mathf.FloorToInt((float)self.m_data.Count / self.m_itemsPerRow))
                        nav.selectOnDown = self.m_navigateElementDown;
                }
                button.navigation = nav;
            }
            self.RefreshInteractionState();
        }

        [Restores(Owner, "SelectItemAtIndex")]
        public static void SelectIndex<TData,TVisual>(UIC_DynamicTable<TData,TVisual> self, int index, bool scroll)
            where TData : class where TVisual : UIVisualBase
        {
            if (index == -1 || self.m_data.Count == 0) return;
            TData previous = self.m_selectedData;
            TData data = self.m_data[index];
            self.m_selectedData = data;
            if (self.TryGetActiveItem(data, out var item))
            {
                if (ReferenceEquals(self.m_selectedData, data) && self.m_selectedVisual == item.Visual) return;
                if (self.IsInteractable && item.Visual is IButtonHolder holder)
                {
                    var manager = SelectionManager.Instance.Get(self.OwnerPlayerId);
                    manager.SetSelectedObject(holder.Button.gameObject, !self.m_defaultSelectionSet);
                    self.m_defaultSelectionSet = true;
                }
                self.m_selectedVisual = item.Visual;
                self.TriggerVisualSelectionChange();
            }
            if (!ReferenceEquals(previous, data) && scroll)
                self.ScrollToIndex(index);
        }

        [Restores(Owner, "MoveSelection")]
        public static void MoveSelection<TData,TVisual>(UIC_DynamicTable<TData,TVisual> self, int x, int y)
            where TData : class where TVisual : UIVisualBase
        {
            if (!self.IsInteractable) return;
            if (self.m_selectedData == null)
                self.SelectItemAtIndex(0,true);
            else if (!self.m_selectedVisual)
                self.SelectItem(self.m_selectedData,true);
            if (!self.TryGetActiveItem(self.m_selectedVisual, out var item)) return;
            var (column,row) = self.GetCoords(item.DataIndex);
            self.SelectItemAtIndex(self.GetIndex((column+x,row+y)),true);
        }
    }
}
