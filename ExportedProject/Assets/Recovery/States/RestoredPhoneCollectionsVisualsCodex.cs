using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Data;
using Core.GameData;
using Core.GameData.Data;
using Core.Localization;
using Core.NPC;
using Core.Recipes;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Menus.Phone.AppMenus.Collections;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using GGT.Recovery.UI;
using Menu = Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Collections;
using Category = Core.UI.Menus.Phone.AppMenus.Collections.CollectionsData.Category;

namespace GGT.Recovery.States
{
    public static class RestoredPhoneCollectionsVisualsCodex
    {
        const string App = "Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Collections";
        const string Row = "Core.UI.Menus.Phone.AppMenus.Collections.UIS_CollectionCategoryItem";
        const string Grid = "Core.UI.Menus.Phone.AppMenus.Collections.UIV_CollectionItemTable";
        const string Cell = "Core.UI.Menus.Phone.AppMenus.Collections.UIV_CollectionItem";

        [Restores(App, ".ctor")]
        public static void Construct(Menu self)
        {
            self.m_categoryVisuals = new List<UIS_CollectionCategoryItem>();
            self.m_activeDiscoveryList = new List<IDiscoverable>();
        }

        [Restores(App, "CreateInternal")]
        public static void Create(Menu self)
        {
            RestoredUIMenuController.CreateInternal(self);
            self.m_categorySelection = new UISelectionGroup<UIS_CollectionCategoryItem, Category>(
                self.OwnerPlayerId, self.m_categoryListContainer, row => row.Category, false, null);
            var catalog = GameDataManager.Instance.Discoveries;
            if (catalog == null) return;
            foreach (var category in catalog.Categories)
            {
                var row = self.CreatePooledChild(self.m_categoryPrefab, self.m_categoryListContainer);
                row.Set(category);
                self.m_categoryVisuals.Add(row);
                row.OnSubmitted.AddListener(self.EVENT_OnSubmitCategory);
            }
            UINavigationHelper.VerticalNavigation(self.m_categoryVisuals, row => row.Button, 1, true);
        }

        [Restores(App, "RegisterEventsInternal")]
        public static void Register(Menu self)
        {
            RestoredUIMenuController.RegisterEventsInternal(self);
            self.m_categorySelection.RegisterEvents(true);
            self.m_table.OnHover.AddListener(self.EVENT_OnItemHovered);
        }

        [Restores(App, "DeregisterEventsInternal")]
        public static void Deregister(Menu self)
        {
            RestoredUIMenuController.DeregisterEventsInternal(self);
            self.m_categorySelection.DeregisterEvents();
            self.m_table.OnHover.RemoveListener(self.EVENT_OnItemHovered);
        }

        [Restores(App, "EVENT_OnItemHovered")]
        public static void Hover(Menu self, UIV_CollectionItem visual, IDiscoverable data, bool hover)
        {
            if (hover) self.m_hoverInfo.SetTarget(visual, false);
            else self.m_hoverInfo.TryClear(visual);
        }

        [Restores(App, "OnActivateInternal")]
        public static void Activate(Menu self, bool saveDesiredState)
        {
            RestoredUIMenuController.OnActivateInternal(self, saveDesiredState);
            foreach (var row in self.m_categoryVisuals) row.Refresh(true);
            if (self.m_activeCategory != null) self.m_table.RefreshVisuals();
        }

        [Restores(App, "OnDeactivateInternal")]
        public static void Deactivate(Menu self, bool saveDesiredState)
        {
            RestoredUIMenuController.OnDeactivateInternal(self, saveDesiredState);
            self.m_table.Clear(false);
        }

        [Restores(App, "EVENT_OnSubmitCategory")]
        public static void Submit(Menu self, UIV_ButtonWrapper visual)
        {
            if (visual is UIS_CollectionCategoryItem row) self.ShowDiscoveries(row.Category);
        }

        [Restores(App, "TryBack")]
        public static bool Back(Menu self)
        {
            if (self.m_activeCategory == null) return true;
            self.m_table.Clear(false);
            self.m_categorySelection.ResumeSelection();
            self.m_activeCategory = null;
            self.m_hoverInfo.Clear();
            self.Toggle(null);
            return false;
        }

        [Restores(App, "OnFocusSetInternal")]
        public static void Focus(Menu self)
        {
            if (self.m_categorySelection.SelectedData != null) self.m_categorySelection.ClearAll();
            self.m_categorySelection.ResumeSelection();
            self.ShowDiscoveries(self.m_categorySelection.SelectedData);
        }

        [Restores(App, "ShowDiscoveries")]
        public static void Show(Menu self, Category category)
        {
            if (category == null || self.m_activeCategory == category) return;
            self.Toggle(category);
            self.m_table.Clear(false);
            self.m_activeCategory = category;
            category.GetList(ref self.m_activeDiscoveryList);
            self.m_table.SetData(self.m_activeDiscoveryList);
            self.m_table.SelectItemAtIndex(0, true);
        }

        [Restores(App, "Toggle")]
        public static void Toggle(Menu self, Category category)
        {
            foreach (var row in self.m_categoryVisuals) row.Toggle(row.Category == category);
        }

        [Restores(Row, "Set")]
        public static void SetCategory(UIS_CollectionCategoryItem self, Category category)
        {
            self.Category = category;
            self.Label.Set(category.Title);
            self.Icon.Load(category.Icon);
            self.Refresh(false);
        }

        [Restores(Row, "Refresh")]
        public static void RefreshCategory(UIS_CollectionCategoryItem self, bool refreshSource)
        {
            var category = self.Category;
            if (category == null) return;
            if (refreshSource) category.Refresh();
            self.m_discoveredLabel.ClearParameters();
            self.m_discoveredLabel.SetParameter("DISCOVERED", LocalizationUtils.FormatNumber(category.Discovered));
            self.m_discoveredLabel.SetParameter("TOTAL", LocalizationUtils.FormatNumber(category.Total));
            self.SubLabel.Set(self.m_discoveredLabel);
            self.m_unseenImage.gameObject.SetActive(false);
        }

        [Restores(Grid, "PopulateItem")]
        public static void Populate(UIV_CollectionItemTable self, UIV_CollectionItem cell, IDiscoverable entry) => cell.Set(entry);

        [Restores(Grid, "RefreshVisual")]
        public static void RefreshVisual(UIV_CollectionItemTable self, UIV_CollectionItem cell) => cell.Refresh();

        [Restores(Cell, "Set")]
        public static void SetItem(UIV_CollectionItem self, IDiscoverable entry)
        {
            self.m_discoverable = entry;
            self.Refresh();
        }

        [Restores(Cell, "SetQuantity")]
        public static void SetQuantity(UIV_CollectionItem self, int count) => self.m_quantity.Set(count);

        [Restores(Cell, "Refresh")]
        public static void RefreshItem(UIV_CollectionItem self)
        {
            self.IsDiscovered = IDiscoverable.IsDiscovered(self.m_discoverable);
            self.m_discoveredContainer.SetActive(self.IsDiscovered);
            self.m_hiddenContainer.SetActive(!self.IsDiscovered);
            if (!self.IsDiscovered)
            {
                self.m_treasureTint.gameObject.SetActive(false);
                return;
            }
            if (!(self.m_discoverable is IconModule.IIconProvider icon))
                throw new Exception(string.Format("Found a discoverable that is not an icon provider :'( -> {0}", self.m_discoverable));
            self.m_icon.SetGrayscale(false);
            self.m_icon.SetSprite(icon.GetSpriteRef());
            if (self.m_discoverable is NPCDefSO npc && (int)npc.m_npcType == 1 && !NPCUtils.HasJoinedTown(npc, out _))
                self.m_icon.SetGrayscale(true);
            if (self.m_discoverable is Recipe recipe)
            {
                self.m_tagIcons.EvaluateFromActorItemType((ItemActorType)recipe.m_output);
                self.m_tagIcons.Activate(true);
            }
            else self.m_tagIcons.Deactivate(true);
            int quantity = -1;
            if (self.m_discoverable is TreasureActorType treasure)
            {
                self.m_treasureTint.gameObject.SetActive(true);
                self.m_treasureTint.color = GlobalVariableManager.Get<GlobalVars_Treasures>().GetDef(treasure.Rarity).Colour;
                quantity = IDiscoverable.GetNumDiscovered(treasure);
                self.m_treasureMaxVisual.SetActive(treasure.HasModule<TreasureVariableRangeModule>(out var range) && TreasureInventory.HasMaxRange(treasure, range));
            }
            else
            {
                self.m_treasureMaxVisual.SetActive(false);
                self.m_treasureTint.gameObject.SetActive(false);
            }
            self.m_quantity.Set(quantity);
        }
    }
}
