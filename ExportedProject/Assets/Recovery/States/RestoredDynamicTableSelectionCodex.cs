using System.Collections.Generic;
using Core.UI;
using Core.UI.Selectables;
using Core.UI.Visuals.Buttons;
using UnityEngine.UI;
using Core.UI.Visuals.Tables;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredDynamicTableSelectionCodex
    {
        private const string Owner = "Core.UI.Visuals.Tables.UIC_DynamicTable`2";
        [Restores(Owner, "TryGetActiveItem")]
        public static bool ByIndex<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, int value, out UIC_DynamicTable<TData, TVisual>.Item result)
            where TData : class where TVisual : UIVisualBase
        {
            if (value == -1)
            {
                result = default;
                return false;
            }
            foreach (var item in self.m_activeItems)
            {
                if (item.DataIndex == value)
                {
                    result = item;
                    return true;
                }
            }
            result = default;
            return false;
        }

        [Restores(Owner, "TryGetActiveItem")]
        public static bool ByData<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, TData value, out UIC_DynamicTable<TData, TVisual>.Item result)
            where TData : class where TVisual : UIVisualBase
        {
            foreach (var item in self.m_activeItems)
            {
                if (ReferenceEquals(item.Data, value))
                {
                    result = item;
                    return true;
                }
            }
            result = default;
            return false;
        }

        [Restores(Owner, "TryGetActiveItem")]
        public static bool ByVisual<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, TVisual value, out UIC_DynamicTable<TData, TVisual>.Item result)
            where TData : class where TVisual : UIVisualBase
        {
            foreach (var item in self.m_activeItems)
            {
                if (item.Visual == value)
                {
                    result = item;
                    return true;
                }
            }
            result = default;
            return false;
        }

        [Restores(Owner, "TryGetActiveItemForSelectable")]
        public static bool ByButton<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, Selectable value, out UIC_DynamicTable<TData, TVisual>.Item result)
            where TData : class where TVisual : UIVisualBase
        {
            if (!value)
            {
                result = default;
                return false;
            }
            foreach (var item in self.m_activeItems)
            {
                if (item.Visual is IButtonHolder holder && holder.Button == value)
                {
                    result = item;
                    return true;
                }
            }
            result = default;
            return false;
        }

        [Restores(Owner, "TryGetActiveItemForSelectable")]
        public static bool ByObject<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, GameObject obj, out UIC_DynamicTable<TData, TVisual>.Item item)
            where TData : class where TVisual : UIVisualBase
        {
            if (obj && obj.TryGetComponent<UIVisualButton>(out var button) && button)
                return self.TryGetActiveItemForSelectable(button.Button, out item);
            item = default;
            return false;
        }

        [Restores(Owner, "TryGetVisualForData")]
        public static bool VisualForData<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, TData data, out TVisual visual)
            where TData : class where TVisual : UIVisualBase
        {
            if (self.TryGetActiveItem(data, out var item))
            {
                visual = item.Visual;
                return visual;
            }
            visual = null;
            return false;
        }

        [Restores(Owner, "TryGetSelectedVisual")]
        public static bool SelectedVisual<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, out TVisual visual)
            where TData : class where TVisual : UIVisualBase
        {
            if (self.m_selectedVisual)
            {
                visual = self.m_selectedVisual;
                return true;
            }
            if (self.m_selectedData != null && self.TryGetActiveItem(self.m_selectedData, out var item))
            {
                visual = item.Visual;
                return true;
            }
            visual = null;
            return false;
        }

        [Restores(Owner, "RefreshInteractionState")]
        public static void RefreshInteraction<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase
        {
            if (self.m_interactionCanvas)
                self.m_interactionCanvas.interactable = self.IsInteractable;
        }

        [Restores(Owner, "EnableSelection")]
        public static void Enable<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, bool enabled)
            where TData : class where TVisual : UIVisualBase
        {
            self.m_isInteractable = enabled;
            self.RefreshInteractionState();
        }

        [Restores(Owner, "SetElementNavigation")]
        public static void SetNavigation<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, Selectable left, Selectable right, Selectable up, Selectable down)
            where TData : class where TVisual : UIVisualBase
        {
            self.m_navigateElementLeft = left;
            self.m_navigateElementRight = right;
            self.m_navigateElementUp = up;
            self.m_navigateElementDown = down;
            self.RebuildNavigation();
        }

    }
}
