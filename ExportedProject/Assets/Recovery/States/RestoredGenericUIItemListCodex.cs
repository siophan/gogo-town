using System.Collections.Generic;
using Core.UI;
using Core.UI.Visuals.ItemList;
using Core.UISelection;
using Core.Utils;
using UnityEngine.UI;

namespace GGT.Recovery.States
{
    public static class RestoredGenericUIItemListCodex
    {
        private const string Target = "Core.UI.Visuals.ItemList.UIV_ItemList`1";

        [Restores(Target, ".ctor")]
        public static void Construct<T>(UIV_ItemList<T> self) where T : class
        {
            self.OnItemSubmitted = new Callback<T>();
        }

        [Restores(Target, "get_Selected")]
        public static T Selected<T>(UIV_ItemList<T> self) where T : class
        {
            var selected = self.Items.Selected;
            return selected ? selected.BindTarget : null;
        }

        [Restores(Target, "ResumeSelection")]
        public static void ResumeSelection<T>(UIV_ItemList<T> self) where T : class
        {
            self.Items?.ResumeSelection();
        }

        [Restores(Target, "RegisterEventsInternal")]
        public static void Register<T>(UIV_ItemList<T> self) where T : class
        {
            self.Items.RegisterEvents(true);
        }

        [Restores(Target, "DeregisterEventsInternal")]
        public static void Deregister<T>(UIV_ItemList<T> self) where T : class
        {
            self.Items.DeregisterEvents();
        }

        [Restores(Target, "CreateInternal")]
        public static void Create<T>(UIV_ItemList<T> self) where T : class
        {
            self.Items = new UISelectionGroupList<UIV_Item<T>>(self.OwnerPlayerId, true, false);
            GGT.Recovery.UI.RestoredUIVisualBase.CreateInternal(self);
        }

        [Restores(Target, "Clear")]
        public static void Clear<T>(UIV_ItemList<T> self) where T : class
        {
            foreach (var item in self.Items.Group)
            {
                item.OnSubmitted.RemoveListener(self.OnSubmitted);
                self.m_parent.ReturnPooledChild(self.m_itemPrefab, item);
            }
            self.Items.Clear(false);
        }

        [Restores(Target, "Populate")]
        public static void Populate<T>(UIV_ItemList<T> self, List<T> items, bool clear) where T : class
        {
            if (clear)
            {
                self.Clear();
            }
            for (int index = 0; index < items.Count; index++)
            {
                T target = items[index];
                if (!clear && self.HasVisualFor(target))
                {
                    continue;
                }
                var item = self.m_parent.CreatePooledChild(self.m_itemPrefab, self.m_container);
                item.Bind(target);
                item.OnSubmitted.AddListener(self.OnSubmitted);
                self.Items.Add(item);
            }
            self.AlignItems();
            self.Items.ResumeSelection();
            self.Height = self.m_container.rect.height;
        }

        [Restores(Target, "HasVisualFor")]
        public static bool HasVisual<T>(UIV_ItemList<T> self, T target) where T : class
        {
            foreach (var item in self.Items.Group)
            {
                if (ReferenceEquals(item.BindTarget, target))
                {
                    return true;
                }
            }
            return false;
        }

        [Restores(Target, "AlignItems")]
        public static void Align<T>(UIV_ItemList<T> self) where T : class
        {
            UILayoutHelper.AlignVertically(self.m_container, self.m_spacing, 0f, false, true);
            List<Selectable> buttons = self.Items.Group.ConvertAll<Selectable>(item => item.Button);
            UINavigationHelper.VerticalNavigation(buttons, 1, true);
        }

        [Restores(Target, "OnSubmitted")]
        public static void Submitted<T>(UIV_ItemList<T> self, UIV_Item<T> item) where T : class
        {
            self.OnItemSubmitted?.Invoke(item.BindTarget);
        }
    }
}
