using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Common;
using Core.GameData;
using Core.GameData.Data;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Recipes;
using Core.UI.Components;
using Core.UI.Menus.Manage;
using Core.UI.Menus.Recipes;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using Hover = Core.UI.Menus.Manage.UIV_ManageHoverInfo;

namespace GGT.Recovery.Menus {
    // Core.UI.Menus.Manage.UIV_ManageHoverInfo (ISIL Core/UI/Menus/Manage/UIV_ManageHoverInfo.txt): the tooltip of the
    // first-generation Manage menu. It is attached above the hovered slot (Group mode), inventory item (Item mode) or
    // courier priority button (Courier mode). The ManageV2 counterpart is in RestoredManageHoverInfo.cs.
    // Fields: 0x78 m_testAttach, 0x80 m_title, 0x88 m_subTitle, 0x90 m_gridContainer, 0x98 m_addressableImagePrefab,
    // 0xA0 m_recipeItemPrefab, 0xA8 m_footerElements, 0xB0 m_footerPrompt, 0xB8 m_buttonReference, 0xC0 m_hirePrompt,
    // 0xD8 m_selectPrompt, 0xF0 m_changePrompt, 0x108 m_noneDisplayName, 0x120 m_mode, 0x128 m_groupTarget,
    // 0x130 m_itemTarget, 0x138 m_manageItem, 0x140 m_courierItem, 0x148 m_itemList, 0x150 m_recipeItemList.
    // IManaged interface slots used: 3 IsSlotManaged, 5 GetSlotHeaderLabel, 6 GetEquippedLabel, 7 GetEquippedSubLabel.
    public static class R9ManageHoverInfo {
        const string HI = "Core.UI.Menus.Manage.UIV_ManageHoverInfo";

        [Restores(HI, ".ctor")]
        public static void Ctor(Hover self) {
            self.m_itemList = new List<UIC_AddressableImage>();
            self.m_recipeItemList = new List<UIV_RecipeItem>();
        }

        [Restores(HI, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(Hover self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.SetManageGroup(null);
            self.m_itemTarget = null;
            self.m_mode = Hover.EMode.None;
        }

        [Restores(HI, "Clear")]
        public static void Clear(Hover self) {
            self.m_parent.ReturnAllChildren(self.m_addressableImagePrefab, ref self.m_itemList);
            self.m_parent.ReturnAllChildren(self.m_recipeItemPrefab, ref self.m_recipeItemList);
            self.m_gridContainer.gameObject.SetActive(false);
            self.m_subTitle.gameObject.SetActive(false);
        }

        [Restores(HI, "SetManageGroup")]
        public static void SetManageGroup(Hover self, ManageGroup a_group) {
            if (self.m_groupTarget != null) {
                self.m_groupTarget.OnChanged.RemoveListener(new Action(self.EVENT_OnGroupChanged));
                self.m_groupTarget = null;
            }
            self.m_groupTarget = a_group;
            if (self.m_groupTarget != null)
                self.m_groupTarget.OnChanged.AddListener(new Action(self.EVENT_OnGroupChanged));
        }

        [Restores(HI, "EVENT_OnGroupChanged")]
        public static void EVENT_OnGroupChanged(Hover self) => self.RefreshGroup();

        [Restores(HI, "ClearTarget")]
        public static void ClearTarget(Hover self) {
            self.Clear();
            self.Deactivate(true);
            self.m_mode = Hover.EMode.None;
        }

        // The tooltip always snaps when the mode changes; a_snap only matters when the mode stays the same.
        [Restores(HI, "SetTarget")]
        public static void SetTarget(Hover self, UIV_ManageItem a_manageItem, ManageGroup a_target, RectTransform a_transform, bool a_snap) {
            self.Clear();
            self.m_manageItem = a_manageItem;
            bool snap = self.m_mode != Hover.EMode.Group ? true : a_snap;
            self.m_mode = Hover.EMode.Group;
            self.SetManageGroup(a_target);
            self.Attach(a_transform, snap);
            self.Refresh();
        }

        // Native compares the previous mode with Item here (not Courier).
        [Restores(HI, "SetTarget")]
        public static void SetTarget(Hover self, UIV_ManageItemCourierPriority a_courierPriority, RectTransform a_transform, bool a_snap) {
            self.Clear();
            bool snap = self.m_mode != Hover.EMode.Item ? true : a_snap;
            self.m_mode = Hover.EMode.Courier;
            self.m_itemTarget = null;
            self.m_manageItem = null;
            self.m_courierItem = a_courierPriority;
            self.Attach(a_transform, snap);
            self.Refresh();
        }

        [Restores(HI, "SetTarget")]
        public static void SetTarget(Hover self, IManageItem a_target, RectTransform a_transform, bool a_snap) {
            self.Clear();
            bool snap = self.m_mode != Hover.EMode.Item ? true : a_snap;
            self.m_mode = Hover.EMode.Item;
            self.m_itemTarget = a_target;
            self.SetManageGroup(null);
            self.Attach(a_transform, snap);
            self.Refresh();
        }

        // World position of the top centre of the target rect.
        [Restores(HI, "GetTargetPosition")]
        public static Vector3 GetTargetPosition(Hover self, RectTransform a_transform) {
            Rect rect = a_transform.rect;
            float half = rect.height * 0.5f;
            Vector3 local = new Vector3(rect.width * 0.5f + rect.x, half + rect.y + half, 0f);
            return a_transform.TransformPoint(local);
        }

        // Kills running tweens of the tooltip, then either snaps to the target or moves there in 0.3 s (OutExpo).
        [Restores(HI, "Attach")]
        public static void Attach(Hover self, RectTransform a_transform, bool a_snap) {
            DOTween.Kill(self.RectTransform, false); // approx: inlined DOTween.Kill(target, false): TweenManager.FilteredOperation(Despawn, TargetOrId, target, false, 0f) when target != null
            if (!a_snap) {
                RectTransform rect = self.RectTransform;
                rect.DOMove(self.GetTargetPosition(a_transform), 0.3f, false).SetEase(Ease.OutExpo); // approx: inlined SetEase(OutExpo): easeType = 18, customEase = null on a non-null active tween
            } else {
                Transform transform = self.transform;
                transform.position = self.GetTargetPosition(a_transform);
            }
        }

        // Courier mode inlines RefreshCourier.
        [Restores(HI, "Refresh")]
        public static void Refresh(Hover self) {
            switch (self.m_mode) {
                case Hover.EMode.Group: self.RefreshGroup(); break;
                case Hover.EMode.Item: self.RefreshItem(); break;
                case Hover.EMode.Courier: RefreshCourier(self); break;
            }
            self.Activate(true);
        }

        // Slot tooltip. Locked: fixed title. Managed slot: equipped label as title, equipped sub label (or the style's
        // "N available" label) as subtitle, footer = hire prompt with the cost per day for a hired owner slot, else the
        // change prompt unless the slot is blocked. Empty slot: header label, "N available", select prompt.
        [Restores(HI, "RefreshGroup")]
        public static void RefreshGroup(Hover self) {
            self.ShowFooter(false);
            ManageGroup group = self.m_groupTarget;
            if (group.IsLocked) {
                self.m_title.Set(new LocalizedString("UI/Menus/Manage/LockedSlot"), ELocalPlayerId.None);
                self.m_subTitle.gameObject.SetActive(false);
                return;
            }
            if (!group.TryGetManaged(out IManaged managed)) return;

            if (managed.IsSlotManaged(self.m_groupTarget.SlotId)) {
                UIV_ManageItem.StyleData style = self.m_manageItem.m_style;
                LocalizedString prompt = style.CallToActionLabel.Override
                    ? OverrideValue<LocalizedString>.__f_m_value(ref style.CallToActionLabel)
                    : self.m_changePrompt;
                self.m_title.Set(managed.GetEquippedLabel(self.m_groupTarget.SlotId), ELocalPlayerId.None);
                LocalizedString sub = managed.GetEquippedSubLabel(self.m_groupTarget.SlotId);
                if (!self.m_groupTarget.IsBlocked && sub.IsEmpty) {
                    style = self.m_manageItem.m_style;
                    if (!style.AvailableLabel.IsEmpty) {
                        sub = self.m_manageItem.m_style.AvailableLabel;
                        sub.ClearParameters();
                        sub.AddParameter("0", self.m_manageItem.AvailableCount.ToString());
                    }
                }
                if (!sub.IsEmpty) {
                    self.m_subTitle.gameObject.SetActive(true);
                    self.m_subTitle.Set(sub, ELocalPlayerId.None);
                } else {
                    self.m_subTitle.gameObject.SetActive(false);
                }
                bool blocked = self.m_groupTarget.IsBlocked;
                if (managed is OwnerModule.Component owner && owner.GetHiredTime(self.m_groupTarget.SlotId, out int _) >= 0) {
                    self.m_hirePrompt.ClearParameters();
                    OwnerModule.OwnerSlot slot = owner.Source.GetSlot(self.m_groupTarget.SlotId);
                    int cost = -1;
                    if (slot.Definition.HasPaidSchedule) cost = slot.Definition.CostPerDay;
                    self.m_hirePrompt.AddParameter("0", cost.ToString());
                    self.SetFooterAction(self.m_buttonReference, self.m_hirePrompt);
                    return;
                }
                if (blocked) return;
                self.SetFooterAction(self.m_buttonReference, prompt);
                return;
            }

            self.m_title.Set(managed.GetSlotHeaderLabel(self.m_groupTarget.SlotId), ELocalPlayerId.None);
            UIV_ManageItem.StyleData emptyStyle = self.m_manageItem.m_style;
            if (emptyStyle.AvailableLabel.IsEmpty) {
                self.m_subTitle.gameObject.SetActive(false);
            } else {
                LocalizedString available = self.m_manageItem.m_style.AvailableLabel;
                available.ClearParameters();
                available.AddParameter("0", self.m_manageItem.AvailableCount.ToString());
                self.m_subTitle.gameObject.SetActive(true);
                self.m_subTitle.Set(available, ELocalPlayerId.None);
            }
            InputActionReference reference = self.m_buttonReference;
            UIV_ManageItem.StyleData promptStyle = self.m_manageItem.m_style;
            self.SetFooterAction(reference, promptStyle.CallToActionLabel.Override
                ? OverrideValue<LocalizedString>.__f_m_value(ref promptStyle.CallToActionLabel)
                : self.m_selectPrompt);
        }

        // One recipe item per ingredient, with a 0 / quantity tally.
        [Restores(HI, "DisplayRecipe")]
        public static void DisplayRecipe(Hover self, Recipe a_recipe) {
            if (a_recipe != null) {
                Recipe.Ingredient[] inputs = a_recipe.m_inputs;
                for (int i = 0; i < inputs.Length; i++) {
                    Recipe.Ingredient ingredient = inputs[i];
                    UIV_RecipeItem item = self.m_parent.CreatePooledChild(self.m_recipeItemPrefab, (Transform)self.m_gridContainer);
                    item.Set(ingredient.Item, ingredient.Quantity);
                    item.m_notifyCount.Set(0, ingredient.Quantity);
                    self.m_recipeItemList.Add(item);
                }
            }
            self.m_gridContainer.gameObject.SetActive(true);
        }

        // One icon per valid recipe of the fitout (its output's icon); undiscovered recipes are grey at 60 % alpha.
        [Restores(HI, "DisplayFitout")]
        public static void DisplayFitout(Hover self, BuildingFitoutActorType a_fitout) {
            if (a_fitout == null) return;
            bool hasData = SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Recipes recipesData);
            RecipeInventoryModule module = a_fitout.GetModule<RecipeInventoryModule>();
            if (module == null) return;
            Recipe[] recipes = module.ValidRecipes.m_collection;
            for (int i = 0; i < recipes.Length; i++) {
                Recipe recipe = recipes[i];
                UIC_AddressableImage image = self.m_parent.CreatePooledChild(self.m_addressableImagePrefab, (Transform)self.m_gridContainer);
                IconModule iconModule = recipe.m_output.GetModule<IconModule>();
                image.Load(iconModule != null ? iconModule.m_iconSprite : null);
                bool discovered = hasData ? recipesData.IsDiscovered(recipe.GUID) : false;
                image.SetGrayscale(!discovered);
                image.Image.canvasRenderer.SetAlpha(discovered ? 1f : 0.6f);
                self.m_itemList.Add(image);
            }
            self.m_gridContainer.gameObject.SetActive(true);
        }

        // Item tooltip: display name (or m_noneDisplayName), the fitout's recipe icons or the recipe's ingredients,
        // and the select prompt.
        [Restores(HI, "RefreshItem")]
        public static void RefreshItem(Hover self) {
            LocalizedString name = self.m_itemTarget.DisplayName;
            if (name.IsEmpty) name = self.m_noneDisplayName;
            self.m_title.Set(name, ELocalPlayerId.None);
            if (self.m_itemTarget is FitoutModule.Component.DisplayItem fitout) {
                self.DisplayFitout(fitout.Item);
            } else if (self.m_itemTarget is InventoryModuleBase<Recipe>.DisplayItem recipeItem) {
                self.DisplayRecipe(recipeItem.Value);
            }
            self.SetFooterAction(self.m_buttonReference, self.m_selectPrompt);
        }

        [Restores(HI, "RefreshCourier")]
        public static void RefreshCourier(Hover self) {
            self.m_title.Set(self.m_courierItem.HoverTitle, ELocalPlayerId.None);
            self.SetFooterAction(self.m_buttonReference, self.m_courierItem.HoverAction);
        }

        // The footer is never shown while the owning player uses control type 1.
        [Restores(HI, "ShowFooter")]
        public static void ShowFooter(Hover self, bool a_visible) {
            bool visible = (int)self.OwnerPlayer.ActiveControllerType == 1 ? false : a_visible;
            GameObject[] elements = self.m_footerElements;
            for (int i = 0; i < elements.Length; i++) elements[i].SetActive(visible);
        }

        [Restores(HI, "SetFooterAction")]
        public static void SetFooterAction(Hover self, InputActionReference a_reference, LocalizedString a_customLabel) {
            if (a_reference != null) {
                self.ShowFooter(true);
                self.m_footerPrompt.Set(a_reference, a_customLabel, false);
                return;
            }
            self.ShowFooter(false);
        }
    }
}
