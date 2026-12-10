using System;
using System.Collections.Generic;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.UI;
using Core.UI.Customisation;
using Core.UI.Hover;
using Core.UI.Menus.Manage;
using Core.UI.Visuals;
using Core.UI.Visuals.Buttons;
using Core.UI.Visuals.ItemList;
using Core.UISelection;
using Core.Utils;
using DG.Tweening;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;
using Contents = Core.UI.Customisation.CustomisationDataSO.ContentsSection.Contents;

namespace GGT.Recovery.Menus {
    // Widgets of the character customisation menu, translated from native code
    // (Recovery/native-analysis/IsilDump/DWC.Core/Core/UI/...):
    //   Core.UI.Visuals.ItemList.UIV_Group<TSource,TData,TVisual> / UIV_GroupItem<T,TSource>  (pooled item grid)
    //   Core.UI.Customisation.UIV_CustomisationInventory / UIV_CustomisationInventoryItem / UIV_CustomisationIcon
    //   Core.UI.Hover.UIV_HoverInfo<T> / UIV_HoverInfo_Customisation                          (name tooltip)
    //   Core.UI.Visuals.UIV_CommonIcon                                                        (sprite / palette icon)
    //   Core.Utils.UIHelper.GetWorldRect(RectTransform) + .cctor                              (leaf used by the tooltip)
    // UIV_CommonIcon's addressable image (UIC_AddressableImage, AddressableLoad<,>) is in RestoredCustomisationMenu4.cs.
    // The menu itself (UIMenu_Customisation, tabs) is in RestoredCustomisationMenu.cs, the data sections
    // (CustomisationDataSO.*) in RestoredCustomisationMenu3.cs.
    public static class RestoredCustomisationMenu2 {
        // Unity "alive" test on a generic or plain reference (native inlines Object.op_Implicit).
        static bool Alive(UnityEngine.Object a_object) => a_object != null;

        // ================================================================ UIV_GroupItem<T, TSource>

        [Restores("Core.UI.Visuals.ItemList.UIV_GroupItem`2", "get_Source")]
        public static TSource GroupItem_get_Source<T, TSource>(UIV_GroupItem<T, TSource> self) => self.m_source;

        [Restores("Core.UI.Visuals.ItemList.UIV_GroupItem`2", "Set")]
        public static void GroupItem_Set<T, TSource>(UIV_GroupItem<T, TSource> self, TSource a_source, T a_data) {
            self.m_source = a_source;
            self.Data = a_data;
            self.OnSetInternal();
        }

        // ================================================================ UIV_Group<TSource, TData, TVisual>

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", ".ctor")]
        public static void Group_Ctor<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self) where TVisual : UIV_GroupItem<TData, TSource> {
            self.m_visuals = new List<TVisual>();
            self.m_isInteractable = true;
            self.OnItemSubmitted = new Callback<TVisual, TData>();
            self.OnItemSelected = new Callback<TVisual, TData>();
        }

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "get_IsInteractable")]
        public static bool Group_get_IsInteractable<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self) where TVisual : UIV_GroupItem<TData, TSource> =>
            self.m_hasNavigation && self.m_isInteractable && self.m_visuals.Count > 0;

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "get_ItemContainer")]
        public static RectTransform Group_get_ItemContainer<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self) where TVisual : UIV_GroupItem<TData, TSource> =>
            self.m_container;

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "get_Visuals")]
        public static List<TVisual> Group_get_Visuals<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self) where TVisual : UIV_GroupItem<TData, TSource> =>
            self.m_visuals;

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "OnActivateInternal")]
        public static void Group_OnActivateInternal<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self, bool a_saveDesiredState)
                where TVisual : UIV_GroupItem<TData, TSource> {
            self.__base_OnActivateInternal(a_saveDesiredState);   // native inlines UIVisualBase.OnActivateInternal
            self.TryRefreshSelection();
        }

        // Shows the item container (or the "empty" one) and selects the first selectable item; items whose
        // data is an IManageItem with an empty display name are skipped. With no items the player's selection is cleared.
        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "TryRefreshSelection")]
        public static void Group_TryRefreshSelection<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self) where TVisual : UIV_GroupItem<TData, TSource> {
            int count = self.m_visuals.Count;
            self.m_itemContainer.SetActive(count > 0);
            if (Alive(self.m_emptyContainer)) self.m_emptyContainer.SetActive(count <= 0);
            if (count <= 0) {
                SingletonManager<SelectionManager>.Instance.ClearSelection(self.OwnerPlayerId);
                return;
            }
            foreach (var visual in self.m_visuals) {
                if ((object)visual.Data is IManageItem manage && manage.DisplayName.IsEmpty) continue;
                self.OnItemSelected?.Invoke(visual, visual.Data);
                visual.Button.Select();
                return;
            }
        }

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "Clear")]
        public static void Group_Clear<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self, bool a_clearActiveSource) where TVisual : UIV_GroupItem<TData, TSource> {
            foreach (var visual in self.m_visuals) {
                visual.OnSubmitted.RemoveListener(self.INPUT_OnSubmitted);   // native inlines m_listeners?.Remove(handler)
                visual.OnHover.RemoveListener(self.INPUT_OnHovered);
            }
            self.m_parent.ReturnAllChildren(self.m_itemPrefab, ref self.m_visuals);
            if (a_clearActiveSource) self.ActiveSource = default;
        }

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "TryGetVisualForData")]
        public static bool Group_TryGetVisualForData<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self, TData a_data, out TVisual a_visual)
                where TVisual : UIV_GroupItem<TData, TSource> {
            foreach (var visual in self.m_visuals) {
                if (!visual.Data.Equals(a_data)) continue;
                a_visual = visual;
                return true;
            }
            a_visual = null;
            return false;
        }

        // Rebuilds the pooled item visuals for a_data and lays them out.
        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "Set")]
        public static void Group_Set<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self, TSource a_source, List<TData> a_data)
                where TVisual : UIV_GroupItem<TData, TSource> {
            self.ActiveSource = a_source;
            self.Clear(false);
            foreach (var data in a_data) {
                var visual = self.m_parent.CreatePooledChild(self.m_itemPrefab, (Transform)self.m_container);
                visual.Set(a_source, data);   // native inlines UIV_GroupItem.Set
                self.m_visuals.Add(visual);
                visual.OnSubmitted.AddListener(self.INPUT_OnSubmitted);
                visual.OnHover.AddListener(self.INPUT_OnHovered);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(self.m_container);
            self.Reposition();
            int count = self.m_visuals.Count;
            self.m_itemContainer.SetActive(count > 0);
            if (Alive(self.m_emptyContainer)) self.m_emptyContainer.SetActive(count <= 0);
        }

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "EDITOR_Reposition")]
        public static void Group_EDITOR_Reposition<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self) where TVisual : UIV_GroupItem<TData, TSource> {
            LayoutRebuilder.ForceRebuildLayoutImmediate(self.m_container);
            self.Reposition();
        }

        // Hovering an item reports it through OnItemSelected (whatever a_isHovered is), then the virtual hook.
        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "INPUT_OnHovered")]
        public static void Group_INPUT_OnHovered<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self, UIV_ButtonWrapper a_button, bool a_isHovered)
                where TVisual : UIV_GroupItem<TData, TSource> {
            var visual = a_button as TVisual;
            if (self.OnItemSelected != null) self.OnItemSelected.Invoke(visual, visual.Data);
            self.OnHoveredInternal(visual, a_isHovered);
        }

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "OnHoveredInternal")]
        public static void Group_OnHoveredInternal<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self, TVisual a_visual, bool a_isHovered)
                where TVisual : UIV_GroupItem<TData, TSource> { }

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "INPUT_OnSubmitted")]
        public static void Group_INPUT_OnSubmitted<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self, UIV_ButtonWrapper a_button)
                where TVisual : UIV_GroupItem<TData, TSource> {
            var visual = a_button as TVisual;
            if (self.OnItemSubmitted != null) self.OnItemSubmitted.Invoke(visual, visual.Data);
            self.OnSubmittedInternal(visual);
        }

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "OnSubmittedInternal")]
        public static void Group_OnSubmittedInternal<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self, TVisual a_visual)
                where TVisual : UIV_GroupItem<TData, TSource> { }

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "Reposition")]
        public static void Group_Reposition<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self) where TVisual : UIV_GroupItem<TData, TSource> {
            self.CalculateItemDimensions();
            for (int i = 0; i < self.m_visuals.Count; i++)
                self.m_visuals[i].RectTransform.anchoredPosition = ItemPosition(self, i);   // native inlines CalculateItemPosition
            self.RebuildNavigation();
        }

        // Works out how many items fit across the scroll view (down it for a horizontal list), the padding that
        // spreads them evenly, and resizes the scroll content to hold every row.
        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "CalculateItemDimensions")]
        public static void Group_CalculateItemDimensions<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self) where TVisual : UIV_GroupItem<TData, TSource> {
            var scrollTransform = self.m_scrollRect.transform as RectTransform;
            Rect view = self.m_scrollRect.viewport.rect;
            var prefabTransform = self.m_itemPrefab.RectTransform;
            Rect item = prefabTransform.rect;
            self.m_rawItemDimensions = new Vector2(item.width, item.height);
            prefabTransform = self.m_itemPrefab.RectTransform;
            // A prefab that stretches across its parent has no size of its own on that axis.
            if (prefabTransform.anchorMin.x == 0f && prefabTransform.anchorMax.x >= 1f) self.m_rawItemDimensions.x = 0f;
            if (prefabTransform.anchorMin.y == 0f && prefabTransform.anchorMax.y >= 1f) self.m_rawItemDimensions.y = 0f;

            bool vertical = self.m_direction == UIV_Group<TSource, TData, TVisual>.EDirection.VERTICAL;
            float available;
            if (vertical) available = view.width == 0f ? scrollTransform.rect.width : view.width;
            else available = view.height == 0f ? scrollTransform.rect.height : view.height;

            float itemSize = vertical ? self.m_rawItemDimensions.x : self.m_rawItemDimensions.y;
            if (itemSize == 0f) {
                itemSize = available;
                self.m_itemsPerRow = available == 0f ? 1 : Mathf.FloorToInt(available / itemSize);
            } else {
                self.m_itemsPerRow = Mathf.FloorToInt(available / itemSize);
            }
            int rows = Mathf.CeilToInt((float)self.m_visuals.Count / self.m_itemsPerRow);
            self.m_itemPadding = (available - self.m_itemsPerRow * itemSize) / (self.m_itemsPerRow + 1);
            self.m_itemDimensions.y = self.m_itemPadding + self.m_rawItemDimensions.y;
            self.m_itemDimensions.x = self.m_itemPadding + self.m_rawItemDimensions.x;

            float height, width;
            if (vertical) {
                height = rows * self.m_itemDimensions.y + self.m_itemPadding;
                width = view.width;
            } else {
                height = view.height;
                width = self.m_direction == UIV_Group<TSource, TData, TVisual>.EDirection.HORIZONTAL
                    ? rows * self.m_itemDimensions.x + self.m_itemPadding : view.width;
            }
            // Native inlines RectTransform.SetSizeWithCurrentAnchors for both axes (it uses the private GetParentSize).
            self.m_scrollRect.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            self.m_scrollRect.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }

        static Vector2 ItemPosition<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self, int a_index) where TVisual : UIV_GroupItem<TData, TSource> {
            int perRow = Mathf.Max(1, self.m_itemsPerRow);
            int line = Mathf.FloorToInt((float)a_index / perRow);
            int inLine = a_index - perRow * line;
            // VERTICAL fills left to right and wraps downwards; HORIZONTAL fills top to bottom and wraps to the right.
            bool vertical = self.m_direction == UIV_Group<TSource, TData, TVisual>.EDirection.VERTICAL;
            int column = vertical ? inLine : line;
            int row = vertical ? line : inLine;
            return new Vector2(column * self.m_itemDimensions.x + self.m_itemPadding, -self.m_itemPadding - row * self.m_itemDimensions.y);
        }

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "CalculateItemPosition")]
        public static Vector2 Group_CalculateItemPosition<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self, int a_index)
                where TVisual : UIV_GroupItem<TData, TSource> => ItemPosition(self, a_index);

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "GetSelectable")]
        public static Selectable Group_GetSelectable<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self, (int x, int y) a_coords)
                where TVisual : UIV_GroupItem<TData, TSource> {
            int index = Index(self, a_coords);   // native inlines GetIndex
            return index < 0 ? null : self.m_visuals[index].Button;
        }

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "GetCoords")]
        public static (int, int) Group_GetCoords<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self, int index) where TVisual : UIV_GroupItem<TData, TSource> {
            int row = Mathf.FloorToInt((float)index / self.m_itemsPerRow);
            return (index - row * self.m_itemsPerRow, row);
        }

        static int Index<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self, (int x, int y) a_coords) where TVisual : UIV_GroupItem<TData, TSource> {
            if (a_coords.x < 0 || a_coords.x >= self.m_itemsPerRow || a_coords.y < 0) return -1;
            if (a_coords.y >= Mathf.CeilToInt((float)self.m_visuals.Count / self.m_itemsPerRow)) return -1;
            int x = Mathf.Min(a_coords.x, self.m_itemsPerRow - 1);
            return Mathf.Clamp(a_coords.y * self.m_itemsPerRow + x, 0, self.m_visuals.Count - 1);
        }

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "GetIndex")]
        public static int Group_GetIndex<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self, (int x, int y) a_coords)
                where TVisual : UIV_GroupItem<TData, TSource> => Index(self, a_coords);

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "SetEdgeNavigation")]
        public static void Group_SetEdgeNavigation<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self, Selectable left, Selectable right, Selectable up, Selectable down)
                where TVisual : UIV_GroupItem<TData, TSource> {
            self.m_navigateElementLeft = left;
            self.m_navigateElementRight = right;
            self.m_navigateElementUp = up;
            self.m_navigateElementDown = down;
            self.RebuildNavigation();
        }

        // Explicit navigation between grid neighbours; the outer edges fall through to the edge elements.
        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "RebuildNavigation")]
        public static void Group_RebuildNavigation<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self) where TVisual : UIV_GroupItem<TData, TSource> {
            if (!self.m_hasNavigation) return;
            for (int i = 0; i < self.m_visuals.Count; i++) {
                var button = self.m_visuals[i].Button;
                var navigation = default(Navigation);
                navigation.mode = Navigation.Mode.Explicit;
                int y = Mathf.FloorToInt((float)i / self.m_itemsPerRow);
                int x = i - y * self.m_itemsPerRow;
                navigation.selectOnLeft = self.GetSelectable((x - 1, y));
                navigation.selectOnRight = self.GetSelectable((x + 1, y));
                navigation.selectOnUp = self.GetSelectable((x, y - 1));
                navigation.selectOnDown = self.GetSelectable((x, y + 1));
                if (x == 0 && navigation.selectOnLeft == null && self.m_navigateElementLeft != null)
                    navigation.selectOnLeft = self.m_navigateElementLeft;
                if (x == self.m_itemsPerRow - 1 && navigation.selectOnRight == null && self.m_navigateElementRight != null)
                    navigation.selectOnRight = self.m_navigateElementRight;
                if (y == 0 && navigation.selectOnUp == null && self.m_navigateElementUp != null)
                    navigation.selectOnUp = self.m_navigateElementUp;
                if (navigation.selectOnDown == null && self.m_navigateElementDown != null
                        && Mathf.FloorToInt((float)self.m_visuals.Count / self.m_itemsPerRow) == Mathf.FloorToInt((float)i / self.m_itemsPerRow))
                    navigation.selectOnDown = self.m_navigateElementDown;
                button.navigation = navigation;
            }
            self.RefreshInteractionState();   // native inlines it
        }

        [Restores("Core.UI.Visuals.ItemList.UIV_Group`3", "RefreshInteractionState")]
        public static void Group_RefreshInteractionState<TSource, TData, TVisual>(UIV_Group<TSource, TData, TVisual> self) where TVisual : UIV_GroupItem<TData, TSource> {
            if (!Alive(self.m_interactionCanvas)) return;
            self.m_interactionCanvas.interactable = self.m_hasNavigation && self.m_isInteractable && self.m_visuals.Count > 0;
        }

        // ================================================================ UIV_CustomisationInventory

        [Restores("Core.UI.Customisation.UIV_CustomisationInventory", ".ctor")]
        public static void Inventory_Ctor(UIV_CustomisationInventory self) => self.m_dataList = new List<int>();

        // One item per entry of the section's contents (the item data is the entry index). Returns the item
        // that is currently equipped on the customisation target, if any.
        [Restores("Core.UI.Customisation.UIV_CustomisationInventory", "Set")]
        public static UIV_CustomisationInventoryItem Inventory_Set(UIV_CustomisationInventory self, Contents a_currentContentsSection) {
            self.m_dataList.Clear();
            int count = a_currentContentsSection.Count;
            for (int i = 0; i < count; i++) self.m_dataList.Add(i);
            self.Set(a_currentContentsSection, self.m_dataList);
            foreach (var item in self.m_visuals)
                if (item.IsEquipped) return item;
            return null;
        }

        [Restores("Core.UI.Customisation.UIV_CustomisationInventory", "Fill")]
        public static void Inventory_Fill(UIV_CustomisationInventory self, ref List<int> a_value, int a_count) {
            for (int i = 0; i < a_count; i++) a_value.Add(i);
        }

        // ================================================================ UIV_CustomisationInventoryItem

        [Restores("Core.UI.Customisation.UIV_CustomisationInventoryItem", "get_CustomisationMenu")]
        public static UIMenu_Customisation Item_get_CustomisationMenu(UIV_CustomisationInventoryItem self) => self.m_parent as UIMenu_Customisation;

        [Restores("Core.UI.Customisation.UIV_CustomisationInventoryItem", "get_Icon")]
        public static UIV_CommonIcon Item_get_Icon(UIV_CustomisationInventoryItem self) => self.m_icon;

        [Restores("Core.UI.Customisation.UIV_CustomisationInventoryItem", "get_IsEquipped")]
        public static bool Item_get_IsEquipped(UIV_CustomisationInventoryItem self) {
            var source = self.m_source;
            return source.IsEquipped(self.CustomisationMenu.CustomisationTarget, self.Data);
        }

        [Restores("Core.UI.Customisation.UIV_CustomisationInventoryItem", "OnReturnToPoolInternal")]
        public static void Item_OnReturnToPoolInternal(UIV_CustomisationInventoryItem self) {
            self.Title = LocalizedString.Empty;
            self.__base_OnReturnToPoolInternal();
        }

        [Restores("Core.UI.Customisation.UIV_CustomisationInventoryItem", "OnSetInternal")]
        public static void Item_OnSetInternal(UIV_CustomisationInventoryItem self) {
            self.Title = LocalizedString.Empty;
            self.Refresh();
        }

        // Submit applies the entry to the customisation target; submitting the equipped entry again clears
        // the section when its data allows that.
        [Restores("Core.UI.Customisation.UIV_CustomisationInventoryItem", "INPUT_OnSubmitInternal")]
        public static void Item_INPUT_OnSubmitInternal(UIV_CustomisationInventoryItem self) {
            var source = self.m_source;
            bool equipped = source.IsEquipped(self.CustomisationMenu.CustomisationTarget, self.Data);
            source = self.m_source;
            if (!equipped) {
                int owner = self.OwnerActorId;
                var menu = (UIMenu_Customisation)self.m_parent;
                source.ApplyUI(owner, menu.CustomisationTarget, self.Data);
                return;
            }
            if (!(source.SectionSource is CustomisationDataSO.ContentsSection section) || !section.CanClear) return;
            source = self.m_source;
            int ownerId = self.OwnerActorId;
            source.ClearUI(ownerId, self.CustomisationMenu.CustomisationTarget);
        }

        static void MarkSeen(UIV_CustomisationInventoryItem self) {
            if (!self.m_source.IsUnseen(self.OwnerActorId, self.Data)) return;
            self.m_source.MarkAsSeen(self.OwnerActorId, self.Data);
        }

        [Restores("Core.UI.Customisation.UIV_CustomisationInventoryItem", "INPUT_OnSelectedInternal")]
        public static void Item_INPUT_OnSelectedInternal(UIV_CustomisationInventoryItem self, bool a_isSelected) {
            if (a_isSelected) MarkSeen(self);
        }

        [Restores("Core.UI.Customisation.UIV_CustomisationInventoryItem", "INPUT_OnHoverInternal")]
        public static void Item_INPUT_OnHoverInternal(UIV_CustomisationInventoryItem self, bool a_isHovered) {
            if (a_isHovered) MarkSeen(self);
        }

        [Restores("Core.UI.Customisation.UIV_CustomisationInventoryItem", "Refresh")]
        public static void Item_Refresh(UIV_CustomisationInventoryItem self) {
            self.m_source.PopulateItem(self, self.Data);
            self.m_equippedContainer.SetActive(self.IsEquipped);
            self.m_unseenIcon.SetActive(self.m_source.IsUnseen(self.OwnerActorId, self.Data));
        }

        // ================================================================ UIV_CustomisationIcon

        [Restores("Core.UI.Customisation.UIV_CustomisationIcon", "get_CustomisationMenu")]
        public static UIMenu_Customisation Icon_get_CustomisationMenu(UIV_CustomisationIcon self) => (UIMenu_Customisation)self.m_parent;

        [Restores("Core.UI.Customisation.UIV_CustomisationIcon", "get_Icon")]
        public static UIV_CommonIcon Icon_get_Icon(UIV_CustomisationIcon self) => self.m_icon;

        [Restores("Core.UI.Customisation.UIV_CustomisationIcon", "get_TargetId")]
        public static int Icon_get_TargetId(UIV_CustomisationIcon self) => ((UIMenu_Customisation)self.m_parent).CustomisationTarget;

        [Restores("Core.UI.Customisation.UIV_CustomisationIcon", "get_IsUnseen")]
        public static bool Icon_get_IsUnseen(UIV_CustomisationIcon self) {
            var section = self.Section;
            return section.IsUnseen(self.OwnerActorId);
        }

        [Restores("Core.UI.Customisation.UIV_CustomisationIcon", "SetSection")]
        public static void Icon_SetSection(UIV_CustomisationIcon self, CustomisationDataSO.Section a_section, CustomisationDataSO.GroupSection a_group) {
            self.GroupSection = a_group;
            self.Section = a_section;
            self.m_unseenIcon.SetActive(self.Section.IsUnseen(self.OwnerActorId));   // native inlines Refresh
        }

        [Restores("Core.UI.Customisation.UIV_CustomisationIcon", "INPUT_OnSubmitInternal")]
        public static void Icon_INPUT_OnSubmitInternal(UIV_CustomisationIcon self) { }

        [Restores("Core.UI.Customisation.UIV_CustomisationIcon", "IsChildOf")]
        public static bool Icon_IsChildOf(UIV_CustomisationIcon self, CustomisationDataSO.GroupSection a_currentGroup) => self.GroupSection == a_currentGroup;

        [Restores("Core.UI.Customisation.UIV_CustomisationIcon", "Refresh")]
        public static void Icon_Refresh(UIV_CustomisationIcon self) => self.m_unseenIcon.SetActive(self.Section.IsUnseen(self.OwnerActorId));

        // ================================================================ UIV_HoverInfo<T>

        [Restores("Core.UI.Hover.UIV_HoverInfo`1", ".cctor")]
        public static void Hover_Cctor<T>() where T : UIVisualBase {
            UIV_HoverInfo<T>.s_targetCorners = new Vector3[4];
            UIV_HoverInfo<T>.s_boundsCorners = new Vector3[4];
        }

        [Restores("Core.UI.Hover.UIV_HoverInfo`1", ".ctor")]
        public static void Hover_Ctor<T>(UIV_HoverInfo<T> self) where T : UIVisualBase {
            self.m_bottomOffset = 32f;
            self.m_delayDuration = 0.15f;
            self.m_fadeDuration = 0.2f;
            self.m_fadeCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        }

        static void ForgetTarget<T>(UIV_HoverInfo<T> self) where T : UIVisualBase {
            self.m_targetVisual = null;
            self.m_targetTransform = null;
            self.m_targetPosition = Vector3.zero;
        }

        [Restores("Core.UI.Hover.UIV_HoverInfo`1", "OnDeactivateInternal")]
        public static void Hover_OnDeactivateInternal<T>(UIV_HoverInfo<T> self, bool a_saveDesiredState) where T : UIVisualBase {
            self.__base_OnDeactivateInternal(a_saveDesiredState);   // native inlines UIVisualBase.OnDeactivateInternal
            ForgetTarget(self);
        }

        [Restores("Core.UI.Hover.UIV_HoverInfo`1", "Clear")]
        public static void Hover_Clear<T>(UIV_HoverInfo<T> self) where T : UIVisualBase {
            ForgetTarget(self);
            self.Deactivate(true);
        }

        [Restores("Core.UI.Hover.UIV_HoverInfo`1", "TryClear")]
        public static void Hover_TryClear<T>(UIV_HoverInfo<T> self, T a_target) where T : UIVisualBase {
            if ((UnityEngine.Object)self.m_targetVisual == (UnityEngine.Object)a_target) self.Clear();
        }

        [Restores("Core.UI.Hover.UIV_HoverInfo`1", "SetTarget")]
        public static void Hover_SetTarget<T>(UIV_HoverInfo<T> self, T a_target, bool a_snap) where T : UIVisualBase {
            if (!Alive(a_target)) { self.TryClear(self.m_targetVisual); return; }
            self.m_targetVisual = a_target;
            self.SetTargetInternal();
            self.RefreshInternal();
            self.Attach(a_snap);
            self.Activate(true);
        }

        [Restores("Core.UI.Hover.UIV_HoverInfo`1", "Refresh")]
        public static void Hover_Refresh<T>(UIV_HoverInfo<T> self) where T : UIVisualBase => self.RefreshInternal();

        [Restores("Core.UI.Hover.UIV_HoverInfo`1", "RefreshInternal")]
        public static void Hover_RefreshInternal<T>(UIV_HoverInfo<T> self) where T : UIVisualBase { }

        // Follows the target while it moves (re-attaching without the appear delay) and runs the delay / fade timers.
        [Restores("Core.UI.Hover.UIV_HoverInfo`1", "DoLateUpdateInternal")]
        public static void Hover_DoLateUpdateInternal<T>(UIV_HoverInfo<T> self, float a_deltaTime) where T : UIVisualBase {
            if (!Alive(self.m_targetVisual)) return;
            Vector3 position = self.GetTargetPosition(self.m_targetVisual.RectTransform);
            Vector3 current = self.m_targetPosition;
            if (Math.Abs(position.x - current.x) > 0.01f || Math.Abs(position.y - current.y) > 0.01f || Math.Abs(position.z - current.z) > 0.01f)
                self.Attach(true);
            self.ProcessDelay(a_deltaTime);   // native inlines it
        }

        // Binds the tooltip to the target's rect: restarts the appear delay (or shows at once without one)
        // and moves the tooltip to its position next to the target.
        [Restores("Core.UI.Hover.UIV_HoverInfo`1", "Attach")]
        public static void Hover_Attach<T>(UIV_HoverInfo<T> self, bool a_snap) where T : UIVisualBase {
            var previous = self.m_targetTransform;
            var target = self.m_targetVisual.RectTransform;
            if (previous == target && !a_snap) return;
            self.m_targetTransform = self.m_targetVisual.RectTransform;
            if (self.m_delayDuration > 0f) {
                self.m_delayTime = self.m_delayDuration;
                self.m_isDelaying = true;
                self.m_isFading = false;
                self.Group.alpha = 0f;
            } else {
                self.m_isDelaying = false;
                self.TryDisplay();
            }
            DOTween.Kill(self.RectTransform);   // stub DOTween: no tween ever runs on it, so nothing to kill
            self.m_targetPosition = self.GetTargetPosition(self.m_targetVisual.RectTransform);
            self.transform.position = self.m_targetPosition;
        }

        [Restores("Core.UI.Hover.UIV_HoverInfo`1", "TryDisplay")]
        public static void Hover_TryDisplay<T>(UIV_HoverInfo<T> self) where T : UIVisualBase {
            if (self.m_fadeDuration > 0f) {
                self.m_fadeTime = self.m_fadeDuration;
                self.m_isFading = true;
                self.Group.alpha = 0f;
            } else {
                self.m_isFading = false;
                self.Group.alpha = 1f;
            }
        }

        [Restores("Core.UI.Hover.UIV_HoverInfo`1", "ProcessDelay")]
        public static void Hover_ProcessDelay<T>(UIV_HoverInfo<T> self, float a_deltaTime) where T : UIVisualBase {
            if (self.m_isDelaying) {
                if (self.m_delayTime > 0f) { self.m_delayTime -= a_deltaTime; return; }
                self.m_isDelaying = false;
                self.TryDisplay();
            }
            if (!self.m_isFading) return;
            if (self.m_fadeTime > 0f) {
                float progress = 1f - self.m_fadeTime / self.m_fadeDuration;
                var group = self.Group;
                group.alpha = self.m_fadeCurve.Evaluate(progress);
                self.m_fadeTime -= a_deltaTime;
            } else {
                self.m_isFading = false;
                self.Group.alpha = 1f;
            }
        }

        // Below the target's bottom-left corner, pushed back inside the visibility bounds: shifted left when it
        // would cross the right edge, flipped above the target when it would cross the bottom edge.
        [Restores("Core.UI.Hover.UIV_HoverInfo`1", "GetTargetPosition")]
        public static Vector3 Hover_GetTargetPosition<T>(UIV_HoverInfo<T> self, RectTransform a_target) where T : UIVisualBase {
            Rect own = UIHelper.GetWorldRect(self.m_selfBoundsContainer);
            a_target.GetWorldCorners(UIV_HoverInfo<T>.s_targetCorners);
            self.m_visibilityBounds.GetWorldCorners(UIV_HoverInfo<T>.s_boundsCorners);
            var targetCorners = UIV_HoverInfo<T>.s_targetCorners;
            var boundsCorners = UIV_HoverInfo<T>.s_boundsCorners;
            var result = new Vector3(targetCorners[0].x, targetCorners[0].y - self.m_bottomOffset, 0f);
            if (result.x + own.width > boundsCorners[2].x) result.x = boundsCorners[2].x - own.width;
            if (boundsCorners[0].y > result.y - own.height) result.y = own.height + targetCorners[1].y;
            return result;
        }

        // ================================================================ UIV_HoverInfo_Customisation

        [Restores("Core.UI.Hover.UIV_HoverInfo_Customisation", "SetTargetInternal")]
        public static void HoverCustomisation_SetTargetInternal(UIV_HoverInfo_Customisation self) {
            var target = self.m_targetVisual;
            // Native inlines LocalizedTextComponent.Set(text, ELocalPlayerId.None).
            self.m_label.Set(target.Title, ELocalPlayerId.None);
        }

        // ================================================================ UIHelper (leaf)

        [Restores("Core.Utils.UIHelper", ".cctor")]
        public static void UIHelper_Cctor() => UIHelper.__f_cornerCache() = new Vector3[4];

        // World-space rect of a RectTransform: bottom-left world corner plus the local size times the lossy scale.
        [Restores("Core.Utils.UIHelper", "GetWorldRect")]
        public static Rect UIHelper_GetWorldRect(RectTransform a_transform) {
            var corners = UIHelper.__f_cornerCache();
            a_transform.GetWorldCorners(corners);
            Vector3 corner = corners[0];
            float width = a_transform.rect.width * a_transform.lossyScale.x;
            float height = a_transform.rect.height * a_transform.lossyScale.y;
            return new Rect(corner.x, corner.y, width, height);
        }

        // ================================================================ UIV_CommonIcon

        const float HdrThreshold = 1.1f;

        [Restores("Core.UI.Visuals.UIV_CommonIcon", ".cctor")]
        public static void CommonIcon_Cctor() {
            UIV_CommonIcon.s_SVTriColorR = Shader.PropertyToID("_TriColorR");
            UIV_CommonIcon.s_SVTriColorG = Shader.PropertyToID("_TriColorG");
            UIV_CommonIcon.s_SVTriColorB = Shader.PropertyToID("_TriColorB");
            UIV_CommonIcon.s_SVPaletteMask = Shader.PropertyToID("_TriColorMask");
        }

        [Restores("Core.UI.Visuals.UIV_CommonIcon", "CreateInternal")]
        public static void CommonIcon_CreateInternal(UIV_CommonIcon self) {
            self.__base_CreateInternal();
            self.HideAll();
        }

        [Restores("Core.UI.Visuals.UIV_CommonIcon", "SetSprite")]
        public static void CommonIcon_SetSprite(UIV_CommonIcon self, Sprite a_sprite, Color a_colour) {
            if (!Alive(self.m_image)) throw new Exception("No Image on " + self.name);
            self.m_image.material = self.m_sharedIconMaterial;
            self.m_image.sprite = a_sprite;
            var image = self.m_image;
            image.color = self.SetHDRPreview(a_colour, true);
            self.SetVisible(self.m_image);
        }

        // UI images cannot show colours brighter than 1: an HDR colour is scaled down by its largest channel
        // and flagged with the HDR badge instead.
        [Restores("Core.UI.Visuals.UIV_CommonIcon", "SetHDRPreview")]
        public static Color CommonIcon_SetHDRPreview(UIV_CommonIcon self, Color a_colour, bool a_showHDRIcon) {
            bool isHdr = a_colour.r > HdrThreshold || a_colour.g > HdrThreshold || a_colour.b > HdrThreshold;
            self.m_hdrIconImage.gameObject.SetActive(isHdr && a_showHDRIcon);
            if (isHdr) {
                float max = Mathf.Max(new[] { a_colour.r, a_colour.g, a_colour.b });
                a_colour.r /= max;
                a_colour.g /= max;
                a_colour.b /= max;
            }
            return a_colour;
        }

        [Restores("Core.UI.Visuals.UIV_CommonIcon", "SetSprite")]
        public static void CommonIcon_SetSprite(UIV_CommonIcon self, Sprite a_sprite) => self.SetSprite(a_sprite, Color.white);

        [Restores("Core.UI.Visuals.UIV_CommonIcon", "SetSprite")]
        public static void CommonIcon_SetSprite(UIV_CommonIcon self, AssetReferenceSprite a_assetReferenceSprite) {
            if (!Alive(self.m_addressableImage)) throw new Exception("No Addressable Image on " + self.name);
            self.m_addressableImage.Load(a_assetReferenceSprite);
            self.SetVisible(self.m_addressableImage);
        }

        [Restores("Core.UI.Visuals.UIV_CommonIcon", "SetSprite")]
        public static void CommonIcon_SetSprite(UIV_CommonIcon self, Texture2D a_texture) {
            if (!Alive(self.m_rawImage)) throw new Exception("No Raw Image on " + self.name);
            self.m_rawImage.texture = a_texture;
            self.m_rawImage.material = self.m_sharedIconMaterial;
            self.SetVisible(self.m_rawImage);
        }

        [Restores("Core.UI.Visuals.UIV_CommonIcon", "SetGrayscale")]
        public static void CommonIcon_SetGrayscale(UIV_CommonIcon self, bool a_isGreyscale) {
            if (Alive(self.m_addressableImage)) self.m_addressableImage.SetGrayscale(a_isGreyscale);
        }

        static Texture2D MaskTexture(Sprite a_paletteMask) => Alive(a_paletteMask) ? a_paletteMask.texture : Texture2D.whiteTexture;

        // The palette material is put on the main image itself.
        [Restores("Core.UI.Visuals.UIV_CommonIcon", "SetLargeSpriteWithPalette")]
        public static void CommonIcon_SetLargeSpriteWithPalette(UIV_CommonIcon self, Sprite a_sprite, Sprite a_paletteMask, Color a_colorA, Color a_colorB, Color a_colorC) {
            self.SetSprite(a_sprite, Color.white);
            self.SetPaletteInternal(self.m_image, MaskTexture(a_paletteMask), a_colorA, a_colorB, a_colorC);
            self.HideAll();
            self.m_paletteImage.gameObject.SetActive(false);
            self.m_image.gameObject.SetActive(true);
        }

        // The palette material is put on the separate palette image shown next to the main image.
        [Restores("Core.UI.Visuals.UIV_CommonIcon", "SetSpriteWithPalette")]
        public static void CommonIcon_SetSpriteWithPalette(UIV_CommonIcon self, Sprite a_sprite, Sprite a_paletteMask, Color a_colorA, Color a_colorB, Color a_colorC) {
            self.SetSprite(a_sprite, Color.white);
            self.SetPaletteInternal(self.m_paletteImage, MaskTexture(a_paletteMask), a_colorA, a_colorB, a_colorC);
            self.HideAll();
            self.m_paletteImage.gameObject.SetActive(true);
            self.m_image.gameObject.SetActive(true);
        }

        [Restores("Core.UI.Visuals.UIV_CommonIcon", "SetPalette")]
        public static void CommonIcon_SetPalette(UIV_CommonIcon self, Color a_colorA, Color a_colorB, Color a_colorC) {
            if (!Alive(self.m_defaultPaletteImage) || !Alive(self.m_defaultPaletteMask))
                throw new Exception("Must have a default image and mask set up for this to work!");
            self.SetLargeSpriteWithPalette(self.m_defaultPaletteImage, self.m_defaultPaletteMask, a_colorA, a_colorB, a_colorC);
        }

        [Restores("Core.UI.Visuals.UIV_CommonIcon", "SetPaletteInternal")]
        public static void CommonIcon_SetPaletteInternal(UIV_CommonIcon self, Image a_destImage, Texture2D a_paletteMask, Color a_colorA, Color a_colorB, Color a_colorC) {
            if (!Alive(a_destImage)) throw new Exception("No Palette Image on " + self.name);
            if (!Alive(self.m_paletteMaterial)) self.m_paletteMaterial = new Material(self.m_paletteMaterialPrefab);
            a_destImage.material = self.m_paletteMaterial;
            self.m_paletteMaterial.SetColor(UIV_CommonIcon.s_SVTriColorR, self.SetHDRPreview(a_colorA, false));
            self.m_paletteMaterial.SetColor(UIV_CommonIcon.s_SVTriColorG, self.SetHDRPreview(a_colorB, false));
            self.m_paletteMaterial.SetColor(UIV_CommonIcon.s_SVTriColorB, self.SetHDRPreview(a_colorC, false));
            self.m_paletteMaterial.SetTexture(UIV_CommonIcon.s_SVPaletteMask, a_paletteMask);
        }

        [Restores("Core.UI.Visuals.UIV_CommonIcon", "DisposeInternal")]
        public static void CommonIcon_DisposeInternal(UIV_CommonIcon self) {
            self.__base_DisposeInternal();   // native inlines it (DeregisterTransition)
            if (!Alive(self.m_paletteMaterial)) return;
            UnityEngine.Object.Destroy(self.m_paletteMaterial);
            self.m_paletteMaterial = null;
        }

        // Shows exactly one of the icon's renderers. Every renderer slot must be assigned (native dereferences all four).
        [Restores("Core.UI.Visuals.UIV_CommonIcon", "SetVisible")]
        public static void CommonIcon_SetVisible(UIV_CommonIcon self, Component a_component) {
            self.m_paletteImage.gameObject.SetActive(false);
            self.m_image.gameObject.SetActive(false);
            self.m_rawImage.gameObject.SetActive(false);
            self.m_addressableImage.gameObject.SetActive(false);
            a_component.gameObject.SetActive(true);
        }

        [Restores("Core.UI.Visuals.UIV_CommonIcon", "HideAll")]
        public static void CommonIcon_HideAll(UIV_CommonIcon self) {
            if (Alive(self.m_paletteImage)) self.m_paletteImage.gameObject.SetActive(false);
            if (Alive(self.m_hdrIconImage)) self.m_hdrIconImage.gameObject.SetActive(false);
            if (Alive(self.m_image)) self.m_image.gameObject.SetActive(false);
            if (Alive(self.m_rawImage)) self.m_rawImage.gameObject.SetActive(false);
            if (Alive(self.m_addressableImage)) self.m_addressableImage.gameObject.SetActive(false);
        }
    }
}
