using System.Collections.Generic;
using Core.UI;
using Core.Input;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using UnityEngine.UI;
using Core.UI.Visuals.Tables;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredDynamicTableEventsCodex
    {
        private const string Owner = "Core.UI.Visuals.Tables.UIC_DynamicTable`2";
        [Restores(Owner, "Clear")]
        public static void Clear<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, bool trigger)
            where TData : class where TVisual : UIVisualBase
        {
            self.m_prevLast = -1;
            self.m_prevFirst = -1;
            self.m_itemsPerRow = -1;
            self.m_selectedData = null;
            self.m_selectedVisual = null;
            self.m_scrolling = false;
            self.m_scrollRect.normalizedPosition = Vector2.zero;
            self.m_data.Clear();
            foreach (var item in self.m_activeItems) self.ReturnItemToPool(item.Visual);
            self.m_activeItems.Clear();
            var content = self.m_scrollRect.content;
            content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 0f);
            content.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 0f);
            content.transform.localPosition = Vector3.zero;
            self.ClearSelection(trigger);
        }

        [Restores(Owner, "SelectItem")]
        public static void SelectByData<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, TData data, bool scroll)
            where TData : class where TVisual : UIVisualBase => self.TrySelectData(data, scroll);

        [Restores(Owner, "OnItemHoverInternal")]
        public static void Hover<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, Selectable selectable, bool hover)
            where TData : class where TVisual : UIVisualBase
        {
            if (self.TryGetActiveItemForSelectable(selectable, out var item))
                self.OnHover?.Invoke(item.Visual, item.Data, hover);
        }

        [Restores(Owner, "TriggerVisualSelectionChange")]
        public static void SelectionChanged<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self)
            where TData : class where TVisual : UIVisualBase
        {
            var selection = SelectionManager.Instance.Get(self.OwnerPlayerId);
            var go = selection.ActiveModule?.CurrentSelectedObject;
            if (!self.TryGetActiveItemForSelectable(go, out var item)) self.m_selectedVisual = null;
            self.OnSelect?.Invoke(self.m_selectedVisual, self.m_selectedData);
            self.OnSelectionChangeInternal();
        }

        [Restores(Owner, "OnItemSelectInternal")]
        public static void Select<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, Selectable selectable, bool selected)
            where TData : class where TVisual : UIVisualBase
        {
            if (self.m_data != null && self.m_data.Count == 0)
            {
                self.m_selectedData = null;
                self.m_selectedVisual = null;
                self.TriggerVisualSelectionChange();
                return;
            }
            var previous = self.m_selectedData;
            bool found = self.TryGetActiveItemForSelectable(selectable, out var item);
            if (selected && found)
            {
                if (ReferenceEquals(previous, item.Data) && self.m_selectedVisual == item.Visual) return;
                self.m_selectedData = item.Data;
                self.m_selectedVisual = item.Visual;
                if (!InputManager.Instance.MouseModule.IsMouseVisible) self.ScrollToIndex(item.DataIndex);
            }
            else
            {
                self.m_selectedData = null;
                self.m_selectedVisual = null;
            }
            if (!ReferenceEquals(previous, self.m_selectedData)) self.TriggerVisualSelectionChange();
        }

        [Restores(Owner, "OnItemSelect")]
        public static void OnItemSelectButton<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, UIVisualButton button, bool selected)
            where TData : class where TVisual : UIVisualBase => self.OnItemSelectInternal(button.Button, selected);

        [Restores(Owner, "OnItemHover")]
        public static void OnItemHoverButton<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, UIVisualButton button, bool hover)
            where TData : class where TVisual : UIVisualBase => self.OnItemHoverInternal(button.Button, hover);

        [Restores(Owner, "OnItemSubmit")]
        public static void OnItemSubmitButton<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, UIVisualButton button)
            where TData : class where TVisual : UIVisualBase => self.OnItemSubmitInternal(button.Button);

        [Restores(Owner, "OnItemSelect")]
        public static void OnItemSelectWrapper<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, UIV_ButtonWrapper button, bool selected)
            where TData : class where TVisual : UIVisualBase => self.OnItemSelectInternal(button.Button, selected);

        [Restores(Owner, "OnItemHover")]
        public static void OnItemHoverWrapper<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, UIV_ButtonWrapper button, bool hover)
            where TData : class where TVisual : UIVisualBase => self.OnItemHoverInternal(button.Button, hover);

        [Restores(Owner, "OnItemSubmit")]
        public static void OnItemSubmitWrapper<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self, UIV_ButtonWrapper button)
            where TData : class where TVisual : UIVisualBase => self.OnItemSubmitInternal(button.Button);


        [Restores(Owner, "OnItemSubmitInternal")]
        public static void Submit<TData,TVisual>(UIC_DynamicTable<TData,TVisual> self, Selectable selectable)
            where TData : class where TVisual : UIVisualBase
        {
            if (!self.TryGetActiveItemForSelectable(selectable, out var item)) return;
            self.SelectItem(item.Data, true);
            self.OnSubmit?.Invoke(item.Visual, item.Data);
            self.RefreshVisuals();
        }

        [Restores(Owner, "SelectItem")]
        public static bool SelectVisual<TData,TVisual>(UIC_DynamicTable<TData,TVisual> self, TVisual visual)
            where TData : class where TVisual : UIVisualBase
        {
            if (!self.IsInteractable || !(visual is Core.UI.Selectables.IButtonHolder holder)) return false;
            SelectionManager.Instance.Get(self.OwnerPlayerId).SetSelectedObject(holder.Button.gameObject, !self.m_defaultSelectionSet);
            self.m_defaultSelectionSet = true;
            return true;
        }

        [Restores(Owner, "OnActivateInternal")]
        public static void Activate<TData,TVisual>(UIC_DynamicTable<TData,TVisual> self, bool saveDesiredState)
            where TData : class where TVisual : UIVisualBase
        {
            GGT.Recovery.UI.RestoredUIVisualBase.OnActivateInternal(self, saveDesiredState);
            self.m_scrollRect.onValueChanged.AddListener(self.HandleOnScrollPositionChanged);
            self.m_scrolling = false;
            self.RefreshInteractionState();
        }

        [Restores(Owner, "OnDeactivateInternal")]
        public static void Deactivate<TData,TVisual>(UIC_DynamicTable<TData,TVisual> self, bool saveDesiredState)
            where TData : class where TVisual : UIVisualBase
        {
            GGT.Recovery.UI.RestoredUIVisualBase.OnDeactivateInternal(self, saveDesiredState);
            self.m_scrollRect.onValueChanged.RemoveListener(self.HandleOnScrollPositionChanged);
            self.m_scrolling = false;
        }
    }
}
