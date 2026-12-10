using System;
using System.Collections.Generic;
using Core.Common;
using Core.GameData;
using Core.GameData.Data;
using Core.Localization;
using Core.Localization.Components;
using Core.Managers;
using Core.TechTree;
using Core.TechTree.Package;
using Core.UI;
using Core.UI.Components;
using Core.UI.Groups;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Menus.Phone.AppMenus.Tech;
using Core.UI.Menus.Phone.AppMenus.Tech.Explorer;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;

namespace GGT.Recovery.Menus
{
    // Native: UIV_TechMode.txt, UIS_PackageListItem.txt, UIV_PackageListDivider.txt, UIV_PackageDescriptionItem.txt,
    // UIV_PackageContentsItem.txt. Auto-property accessors (TechMenu, Package, Tier) already work in the baseline.
    public static class R9PhoneTechItems
    {
        const string Mode = "Core.UI.Menus.Phone.AppMenus.Tech.UIV_TechMode";
        const string ListItem = "Core.UI.Menus.Phone.AppMenus.Tech.UIS_PackageListItem";
        const string Divider = "Core.UI.Menus.Phone.AppMenus.Tech.UIV_PackageListDivider";
        const string DescItem = "Core.UI.Menus.Phone.AppMenus.Tech.UIV_PackageDescriptionItem";
        const string ContItem = "Core.UI.Menus.Phone.AppMenus.Tech.UIV_PackageContentsItem";

        // ================================================================ UIV_TechMode

        [Restores(Mode, "get_TechTree")]
        public static TechTreeSO.Instance Mode_get_TechTree(UIV_TechMode self) =>
            SingletonManager<GameDataManager>.Instance.TechTree;

        [Restores(Mode, "InitializeMode")]
        public static void Mode_InitializeMode(UIV_TechMode self, UIMenu_PhoneApp_Tech a_techMenu)
        {
            self.TechMenu = a_techMenu;
        }

        [Restores(Mode, "OnModeFocused")]
        public static void Mode_OnModeFocused(UIV_TechMode self) { }

        [Restores(Mode, ".ctor")]
        public static void Mode_Ctor(UIV_TechMode self) { }

        // ================================================================ UIS_PackageListItem

        [Restores(ListItem, "Set")]
        public static void ListItem_Set(UIS_PackageListItem self, int a_tierIndex, TechTreeSO.Tier a_tier, TechTreeSO.Package a_package)
        {
            self.Package = a_package;
            self.Tier = a_tier;
            self.m_tierTintImage.color = a_tier.UIColour;
            self.m_packageIcon.sprite = a_package.Icon;
            self.m_tierLocString.ClearParameters();
            self.m_tierLocString.AddParameter("VALUE", a_tierIndex.ToString());
            self.m_tierLabel.Set(self.m_tierLocString); // LocalizedTextComponent.Set inlined natively
            self.m_nameLabel.Set(a_package.Name);
            self.RefreshState();
        }

        [Restores(ListItem, "RefreshState")]
        public static void ListItem_RefreshState(UIS_PackageListItem self)
        {
            TechTreeSO.Instance techTree = SingletonManager<GameDataManager>.Instance.m_techTree;
            if (techTree == null) return;
            if (techTree.IsUnlocked(self.Package.ID))
            {
                self.m_statusImage.sprite = self.m_purchasedSprite;
                self.m_backingImage.color = self.m_backingCol_purchased;
            }
            else if (!techTree.IsUnlocked(self.Tier))
            {
                self.m_statusImage.sprite = self.m_lockedSprite;
                self.m_backingImage.color = self.m_backingCol_locked;
            }
            else
            {
                TechTreeSO.Package package = self.Package;
                if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_EGO ego) &&
                    package.EGOCost <= GameData_Currency.__f_m_amount(ego))
                {
                    self.m_statusImage.sprite = self.m_availableSprite;
                    self.m_backingImage.color = self.m_backingCol_canBuy;
                }
                else
                {
                    self.m_statusImage.sprite = self.m_cantAffordSprite;
                    self.m_backingImage.color = self.m_backingCol_cantAfford;
                }
            }
        }

        [Restores(ListItem, ".ctor")]
        public static void ListItem_Ctor(UIS_PackageListItem self) { }

        // ================================================================ UIV_PackageListDivider

        [Restores(Divider, "SetDivider")]
        public static void Divider_SetDivider(UIV_PackageListDivider self)
        {
            self.m_dividerContainer.SetActive(true);
            self.m_tierContainer.SetActive(false);
        }

        [Restores(Divider, "SetTier")]
        public static void Divider_SetTier(UIV_PackageListDivider self, int a_tierIndex, TechTreeSO.Tier a_tier)
        {
            self.m_dividerContainer.SetActive(false);
            self.m_tierContainer.SetActive(true);
            self.m_tierLocString.ClearParameters();
            self.m_tierLocString.AddParameter("VALUE", a_tierIndex.ToString());
            self.m_label.Set(self.m_tierLocString);
            Image[] tintables = self.m_tierTintables;
            for (int i = 0; i < tintables.Length; i++)
            {
                tintables[i].color = a_tier.UIColour;
            }
        }

        [Restores(Divider, ".ctor")]
        public static void Divider_Ctor(UIV_PackageListDivider self) { }

        // ================================================================ UIV_PackageDescriptionItem

        [Restores(DescItem, "Set")]
        public static void DescItem_Set(UIV_PackageDescriptionItem self, AssetReferenceSprite a_sprite, LocalizedString a_text)
        {
            if (a_sprite != null && a_sprite.RuntimeKeyIsValid())
            {
                self.m_defaultIcon.SetActive(false);
                self.m_image.gameObject.SetActive(true);
                self.m_image.Load(a_sprite);
            }
            else
            {
                self.m_defaultIcon.SetActive(true);
                self.m_image.gameObject.SetActive(false);
            }
            self.m_text.Set(a_text);
        }

        [Restores(DescItem, ".ctor")]
        public static void DescItem_Ctor(UIV_PackageDescriptionItem self) { }

        // ================================================================ UIV_PackageContentsItem

        [Restores(ContItem, "Set")]
        public static void ContItem_Set(UIV_PackageContentsItem self, PackageContents a_contents, bool a_claimed)
        {
            if (self.m_claimedContainer != null) self.m_claimedContainer.SetActive(a_claimed);
            // PackageContents.Sprite is inlined three times natively
            if (a_contents.Sprite != null && a_contents.Sprite.RuntimeKeyIsValid())
            {
                self.m_defaultIcon.SetActive(false);
                self.m_image.gameObject.SetActive(true);
                self.m_image.Load(a_contents.Sprite);
            }
            else
            {
                self.m_defaultIcon.SetActive(true);
                self.m_image.gameObject.SetActive(false);
            }
            self.m_nameLabel.Set(a_contents.Name);
            self.m_descriptionLabel.Set(a_contents.Description);
            ContItem_TrySetDesires(self, a_contents); // both inlined natively
            ContItem_TrySetTag(self, a_contents);
        }

        [Restores(ContItem, "TrySetTag")]
        public static void ContItem_TrySetTag(UIV_PackageContentsItem self, PackageContents a_contents)
        {
            if (self.m_tagLabel != null)
            {
                self.m_tagLabel.Set(a_contents.Tag);
            }
        }

        [Restores(ContItem, "TrySetDesires")]
        public static void ContItem_TrySetDesires(UIV_PackageContentsItem self, PackageContents a_contents)
        {
            if (self.m_desirePanel != null)
            {
                if (a_contents is PackageContents_Prop prop) self.m_desirePanel.Set(PackageContents_InventoryItemWithQuantity<Core.Actors.Types.PropActorType>.__f_m_item(prop));
                else self.m_desirePanel.Set(null);
            }
        }

        [Restores(ContItem, ".ctor")]
        public static void ContItem_Ctor(UIV_PackageContentsItem self) { }
    }

    // Native: UIV_TechMode_Packages.txt. Fields: m_packageListContainer +144, m_packageListItemPrefab +152,
    // m_packageListDividerPrefab +160, m_packageExplorer +168, m_purchasePrompt +176, m_packageContainer +184,
    // m_packageTitle +192, m_contentsItemPrefab +200, m_packageToggleGroup +208, m_packageButtons +216,
    // m_dividers +224, m_contentsItems +232, m_packageSelection +240. The <>c lambdas are written inline.
    public static class R9PhoneTechPackages
    {
        const string T = "Core.UI.Menus.Phone.AppMenus.Tech.UIV_TechMode_Packages";

        [Restores(T, ".ctor")]
        public static void Ctor(UIV_TechMode_Packages self)
        {
            self.m_packageToggleGroup = new UI_ToggleGroup();
            self.m_packageButtons = new List<UIS_PackageListItem>();
            self.m_dividers = new List<UIV_PackageListDivider>();
            self.m_contentsItems = new List<UIV_PackageContentsItem>();
        }

        [Restores(T, "CreateInternal")]
        public static void CreateInternal(UIV_TechMode_Packages self)
        {
            self.__base_CreateInternal();
            self.m_packageSelection = new UISelectionGroup<UIS_PackageListItem, TechTreeSO.Package>(
                self.OwnerPlayerId, self.m_packageListContainer, p => p.Package, false, null);
            self.m_packageToggleGroup.OnChanged.AddListener(self.EVENT_OnPackageChanged);
            self.m_purchasePrompt.OnPurchaseComplete.AddListener(self.EVENT_OnPurchaseComplete);
            self.m_packageContainer.gameObject.SetActive(false);
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIV_TechMode_Packages self, bool a_saveDesiredState)
        {
            if (a_saveDesiredState) self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            self.RefreshMenu();
        }

        [Restores(T, "OnDeactivateAction")]
        public static void OnDeactivateAction(UIV_TechMode_Packages self)
        {
            self.__base_OnDeactivateAction();
            ReturnButtons(self); // inlined natively
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIV_TechMode_Packages self)
        {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_EGO ego)) return;
            ego.OnChanged.AddListener(self.EVENT_HandleOnEGOChanged);
            self.TechTree.OnPackageUnlocked.AddListener(self.EVENT_OnPackageUnlocked);
            self.m_packageSelection.RegisterEvents(true);
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIV_TechMode_Packages self)
        {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_EGO ego)) return;
            ego.OnChanged.RemoveListener(self.EVENT_HandleOnEGOChanged);
            self.TechTree.OnPackageUnlocked.RemoveListener(self.EVENT_OnPackageUnlocked);
            self.m_packageSelection.DeregisterEvents();
        }

        [Restores(T, "EVENT_OnPackageUnlocked")]
        public static void EVENT_OnPackageUnlocked(UIV_TechMode_Packages self, UID a_obj)
        {
            self.FullRefresh();
        }

        [Restores(T, "OnModeFocused")]
        public static void OnModeFocused(UIV_TechMode_Packages self)
        {
            if (self.m_packageSelection.m_selectedData != null)
            {
                TechTreeSO.Instance techTree = self.TechTree;
                if (techTree.IsUnlocked(self.m_packageSelection.m_selectedData.ID))
                {
                    self.m_packageSelection.m_selectedData = null;
                    self.m_packageSelection.PrevSelectedObject = null;
                }
            }
            self.m_packageSelection.ResumeSelection();
        }

        [Restores(T, "ReturnButtons")]
        public static void ReturnButtons(UIV_TechMode_Packages self)
        {
            self.m_parent.ReturnAllChildren(self.m_packageListDividerPrefab, ref self.m_dividers);
            self.m_parent.ReturnAllChildren(self.m_packageListItemPrefab, ref self.m_packageButtons);
            self.m_parent.ReturnAllChildren(self.m_contentsItemPrefab, ref self.m_contentsItems);
        }

        [Restores(T, "RefreshMenu")]
        public static void RefreshMenu(UIV_TechMode_Packages self)
        {
            for (int tierIndex = 0; tierIndex < self.TechTree.Source.Tiers.Count; tierIndex++)
            {
                TechTreeSO.Tier tier = self.TechTree.Source.Tiers[tierIndex];
                bool hasDivider = false;
                foreach (TechTreeSO.Package package in tier.Packages)
                {
                    if (self.TechTree.IsUnlocked(package.ID)) continue;
                    if (!hasDivider)
                    {
                        UIV_PackageListDivider divider =
                            self.m_parent.CreatePooledChild(self.m_packageListDividerPrefab, self.m_packageListContainer);
                        divider.SetTier(tierIndex, tier);
                        self.m_dividers.Add(divider);
                        hasDivider = true;
                    }
                    self.AddPackageItem(tierIndex, tier, package);
                }
            }

            List<UID> purchased = self.TechTree.PurchasedPackages;
            if (purchased != null && purchased.Count > 0)
            {
                UIV_PackageListDivider divider =
                    self.m_parent.CreatePooledChild(self.m_packageListDividerPrefab, self.m_packageListContainer);
                divider.SetDivider(); // inlined natively
                self.m_dividers.Add(divider);
                for (int i = self.TechTree.PurchasedPackages.Count - 1; i >= 0; i--)
                {
                    TechTreeSO source = self.TechTree.Source;
                    if (source.TryGetPackage(self.TechTree.PurchasedPackages[i], out TechTreeSO.Package package, out int tierIndex))
                    {
                        self.AddPackageItem(tierIndex, self.TechTree.Source.Tiers[tierIndex], package);
                    }
                }
            }

            self.m_packageToggleGroup.Set(self.m_packageButtons);
            UINavigationHelper.VerticalNavigation(self.m_packageButtons, g => (Selectable)g.Button, 1, true);
            if (self.m_packageToggleGroup.m_currentIndex != -1)
            {
                self.m_packageButtons[self.m_packageToggleGroup.m_currentIndex].Select(true);
                self.m_packageButtons[self.m_packageToggleGroup.m_currentIndex].Toggle(true);
                self.PopulatePackage(self.m_packageToggleGroup.m_currentIndex);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(self.RectTransform);
        }

        [Restores(T, "AddPackageItem")]
        public static void AddPackageItem(UIV_TechMode_Packages self, int a_tierIndex, TechTreeSO.Tier a_tier, TechTreeSO.Package a_package)
        {
            UIS_PackageListItem item = self.m_parent.CreatePooledChild(self.m_packageListItemPrefab, self.m_packageListContainer);
            item.Set(a_tierIndex, a_tier, a_package);
            self.m_packageButtons.Add(item);
        }

        [Restores(T, "EVENT_OnPackageChanged")]
        public static void EVENT_OnPackageChanged(UIV_TechMode_Packages self, int a_index)
        {
            self.PopulatePackage(a_index);
        }

        [Restores(T, "PopulatePackage")]
        public static void PopulatePackage(UIV_TechMode_Packages self, int a_packageIndex)
        {
            if (a_packageIndex < 0 || a_packageIndex > self.m_packageButtons.Count - 1) return;
            UIS_PackageListItem item = self.m_packageButtons[a_packageIndex];
            TechTreeSO.Package package = item.Package;
            self.m_packageTitle.Set(package.Name);
            // UIV_PackageExplorer.SetPackage and UIV_PurchasePrompt.SetPackage are inlined natively
            self.m_packageExplorer.SetPackage(self.TechTree.Source, package);
            self.m_purchasePrompt.SetPackage(self.TechTree, item.Tier, package);
            self.m_packageContainer.gameObject.SetActive(true);
        }

        [Restores(T, "EVENT_OnPurchaseComplete")]
        public static void EVENT_OnPurchaseComplete(UIV_TechMode_Packages self)
        {
            Core.Commands.CMD_TechTree_UnlockPackage.Run(self.OwnerActorId, self.m_packageExplorer.Package.ID);
        }

        [Restores(T, "EVENT_HandleOnEGOChanged")]
        public static void EVENT_HandleOnEGOChanged(UIV_TechMode_Packages self, int a_value, int a_change)
        {
            self.FullRefresh();
        }

        [Restores(T, "FullRefresh")]
        public static void FullRefresh(UIV_TechMode_Packages self)
        {
            foreach (UIS_PackageListItem item in self.m_packageButtons)
            {
                item.RefreshState();
            }
            self.m_purchasePrompt.Refresh();
        }
    }
}
