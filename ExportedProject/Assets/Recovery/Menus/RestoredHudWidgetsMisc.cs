using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Common;
using Core.Localization;
using Core.Recipes;
using Core.RuntimeData;
using Core.Tools.Extensions;
using Core.UI.Components;
using Core.UI.Menus;
using Core.UI.Menus.Manage;
using Core.UI.Visuals.Actions;
using Core.UI.Visuals.Pips;
using Unity.Profiling;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // Small HUD / manage widgets:
    // - UIV_Pips (ISIL Core/UI/Visuals/Pips/UIV_Pips.txt): page dots with scroll arrows and "unseen" markers.
    // - UIV_ActorTypeRow (Core/UI/Menus/Manage): one recipe row of the manage info panel.
    // - BlockedManageRuntimeData (Core/RuntimeData): per root actor, the managed types the manage menu must not offer.
    // - UIMenu_HUD.RefreshActions / .cctor.
    public static class RestoredHudWidgetsMisc {
        const string PP = "Core.UI.Visuals.Pips.UIV_Pips";
        const string AR = "Core.UI.Menus.Manage.UIV_ActorTypeRow";
        const string BM = "Core.RuntimeData.BlockedManageRuntimeData";
        const string HUD = "Core.UI.Menus.UIMenu_HUD";

        // ================================================================ UIV_Pips
        // Fields: 0x78 m_pipPrefab, 0x80 m_maxPips, 0x84 m_numPips, 0x88 m_activePip, 0x90 m_unseenPips,
        // 0x98 m_activePips, 0xA0 m_leftArrow, 0xA8 m_rightArrow.

        [Restores(PP, ".ctor")]
        public static void Pips_Ctor(UIV_Pips self) {
            self.m_unseenPips = new List<int>();
            self.m_activePips = new List<UIV_PipItem>();
        }

        // Index shown by the first dot: the active pip is kept in the middle of the window while there is room to scroll.
        [Restores(PP, "get_LeftMostPipIndex")]
        public static int Pips_get_LeftMostPipIndex(UIV_Pips self) {
            if (self.m_numPips <= self.m_maxPips) return 0;
            int left = Mathf.Max(self.m_activePip - Mathf.FloorToInt(self.m_maxPips * 0.5f), 0);
            return Mathf.Clamp(left, 0, self.m_numPips - self.m_activePips.Count);
        }

        [Restores(PP, "Set")]
        public static void Pips_Set(UIV_Pips self, int a_numPips, int a_activePip, List<int> a_unseenPips) {
            self.m_numPips = a_numPips;
            self.m_activePip = a_activePip;
            self.m_unseenPips = a_unseenPips;
            self.Clear();
            self.Build();
        }

        // The arrow references are not cleared; Build replaces them.
        [Restores(PP, "Clear")]
        public static void Pips_Clear(UIV_Pips self) {
            self.m_parent.ReturnAllChildren(self.m_pipPrefab, ref self.m_activePips);
            if (self.m_leftArrow != null) self.m_parent.ReturnPooledChild(self.m_pipPrefab, self.m_leftArrow);
            if (self.m_rightArrow != null) self.m_parent.ReturnPooledChild(self.m_pipPrefab, self.m_rightArrow);
        }

        [Restores(PP, "MarkAsSeen")]
        public static void Pips_MarkAsSeen(UIV_Pips self, int a_pipIndex) {
            if (self.m_unseenPips != null) self.m_unseenPips.Remove(a_pipIndex);
        }

        // Left arrow, min(m_numPips, m_maxPips) dots, right arrow (native inlines SetMode(ScrollR) for the latter).
        [Restores(PP, "Build")]
        public static void Pips_Build(UIV_Pips self) {
            self.m_leftArrow = self.m_parent.CreatePooledChild(self.m_pipPrefab, (Transform)self.RectTransform);
            self.m_leftArrow.TargetIndex = UIV_PipItem.LEFT_ARROW;
            self.m_leftArrow.SetMode(UIV_PipItem.EMode.ScrollL);
            int count = Mathf.Min(self.m_numPips, self.m_maxPips);
            for (int i = 0; i < count; i++)
                self.m_activePips.Add(self.m_parent.CreatePooledChild(self.m_pipPrefab, (Transform)self.RectTransform));
            self.m_rightArrow = self.m_parent.CreatePooledChild(self.m_pipPrefab, (Transform)self.RectTransform);
            self.m_rightArrow.TargetIndex = UIV_PipItem.RIGHT_ARROW;
            self.m_rightArrow.SetMode(UIV_PipItem.EMode.ScrollR);
            self.RefreshPips();
        }

        [Restores(PP, "HasUnseenBefore")]
        public static bool Pips_HasUnseenBefore(UIV_Pips self, int a_index) {
            if (self.m_unseenPips == null) return false;
            foreach (int pip in self.m_unseenPips)
                if (pip < a_index) return true;
            return false;
        }

        [Restores(PP, "HasUnseenAfter")]
        public static bool Pips_HasUnseenAfter(UIV_Pips self, int a_index) {
            if (self.m_unseenPips == null) return false;
            foreach (int pip in self.m_unseenPips)
                if (pip > a_index) return true;
            return false;
        }

        [Restores(PP, "IsUnseen")]
        public static bool Pips_IsUnseen(UIV_Pips self, int a_index) =>
            self.m_unseenPips != null && self.m_unseenPips.Contains(a_index);

        // Arrows are hidden through their canvas group when there is nothing to scroll to on that side; otherwise they
        // show the plain or "unseen" scroll sprite. Dots: Active for the current pip, Unseen / Default for the others.
        [Restores(PP, "RefreshPips")]
        public static void Pips_RefreshPips(UIV_Pips self) {
            if (self.LeftMostPipIndex <= 0) {
                self.m_leftArrow.Group.alpha = 0f;
            } else {
                self.m_leftArrow.Group.alpha = 1f;
                self.m_leftArrow.SetMode(self.HasUnseenBefore(self.LeftMostPipIndex)
                    ? UIV_PipItem.EMode.ScrollL_Unseen : UIV_PipItem.EMode.ScrollL);
            }
            for (int i = 0; i < self.m_activePips.Count; i++) {
                int index = self.LeftMostPipIndex + i;
                self.m_activePips[i].TargetIndex = index;
                if (index == self.m_activePip) {
                    self.m_activePips[i].SetMode(UIV_PipItem.EMode.Active);
                } else {
                    UIV_PipItem pip = self.m_activePips[i];
                    pip.SetMode(self.IsUnseen(index) ? UIV_PipItem.EMode.Unseen : UIV_PipItem.EMode.Default);
                }
            }
            int end = self.LeftMostPipIndex + self.m_activePips.Count;
            if (end >= self.m_numPips) {
                self.m_rightArrow.Group.alpha = 0f;
            } else {
                self.m_rightArrow.Group.alpha = 1f;
                self.m_rightArrow.SetMode(self.HasUnseenAfter(end)
                    ? UIV_PipItem.EMode.ScrollR_Unseen : UIV_PipItem.EMode.ScrollR);
            }
        }

        [Restores(PP, "SetIndex")]
        public static void Pips_SetIndex(UIV_Pips self, int a_currentEntryIndex) {
            if (self.m_unseenPips != null) self.m_unseenPips.Remove(a_currentEntryIndex);
            self.m_activePip = a_currentEntryIndex;
            self.RefreshPips();
        }

        // ================================================================ UIV_ActorTypeRow
        // Fields: 0x78 BindTarget (Recipe), 0x80 m_imagePrefab, 0x88 m_recipeGridContainer, 0x90 m_image, 0x98 m_text,
        // 0xA0 m_itemTagIcons, 0xA8 m_contentGroup, 0xB0 m_ingredients.

        [Restores(AR, ".ctor")]
        public static void Row_Ctor(UIV_ActorTypeRow self) => self.m_ingredients = new List<UIC_AddressableImage>();

        // Name of the recipe output (clothing uses its template's name override when set), its tag icons and icon, then
        // one small icon per ingredient.
        [Restores(AR, "AddBinds")]
        public static void Row_AddBinds(UIV_ActorTypeRow self) {
            if (self.BindTarget == null) return;
            if (self.BindTarget.m_output is ClothingItemActorType clothing && clothing.Template.m_displayName.Override)
                self.m_text.Set(OverrideValue<LocalizedString>.__f_m_value(ref clothing.Template.m_displayName));
            else
                self.m_text.Set(self.BindTarget.m_output.m_displayName);
            self.m_itemTagIcons.EvaluateFromActorItemType(self.BindTarget.m_output as ItemActorType);
            IconModule icon = self.BindTarget.m_output.GetModule<IconModule>();
            self.m_image.Load(icon != null ? icon.m_iconSprite : null);
            Recipe.Ingredient[] inputs = self.BindTarget.m_inputs;
            for (int i = 0; i < inputs.Length; i++) {
                Recipe.Ingredient ingredient = inputs[i];
                UIC_AddressableImage image = self.m_parent.CreatePooledChild(self.m_imagePrefab, (Transform)self.m_recipeGridContainer);
                image.Load(IconModule.GetIcon(ingredient.Item));
                self.m_ingredients.Add(image);
            }
        }

        [Restores(AR, "RemoveBinds")]
        public static void Row_RemoveBinds(UIV_ActorTypeRow self) =>
            self.m_parent.ReturnAllChildren(self.m_imagePrefab, ref self.m_ingredients);

        // Undiscovered recipes are greyed out: icon grayscale at 60 % alpha, content at 50 %.
        [Restores(AR, "SetIsDiscovered")]
        public static void Row_SetIsDiscovered(UIV_ActorTypeRow self, bool a_isDiscovered) {
            self.m_image.SetGrayscale(!a_isDiscovered);
            self.m_image.Image.canvasRenderer.SetAlpha(a_isDiscovered ? 1f : 0.6f);
            self.m_contentGroup.alpha = a_isDiscovered ? 1f : 0.5f;
        }

        // ================================================================ BlockedManageRuntimeData
        // Field: 0x10 m_blockedManage (root actor id -> blocked component types).

        [Restores(BM, "Dispose")]
        public static void Blocked_Dispose(BlockedManageRuntimeData self) =>
            BlockedManageRuntimeData.__f_m_blockedManage(self).Clear();

        [Restores(BM, "Block")]
        public static void Blocked_Block(BlockedManageRuntimeData self, int a_actorId, Type a_type) {
            int root = Actor.GetRootActor(a_actorId);
            BlockedManageRuntimeData.__f_m_blockedManage(self).TryAdd(root, new HashSet<Type>());
            BlockedManageRuntimeData.__f_m_blockedManage(self)[root].Add(a_type);
        }

        [Restores(BM, "Unblock")]
        public static void Blocked_Unblock(BlockedManageRuntimeData self, int a_actorId, Type a_type) {
            int root = Actor.GetRootActor(a_actorId);
            if (BlockedManageRuntimeData.__f_m_blockedManage(self).TryGetValue(root, out HashSet<Type> types)) types.Remove(a_type);
        }

        [Restores(BM, "IsBlocked")]
        public static bool Blocked_IsBlocked(BlockedManageRuntimeData self, int a_actorId, Type a_type) {
            int root = Actor.GetRootActor(a_actorId);
            if (!BlockedManageRuntimeData.__f_m_blockedManage(self).TryGetValue(root, out HashSet<Type> types)) return false;
            return self.ContainsCheck(types, a_type);
        }

        // The two generic inventory components (recipes, items) also count as blocked when any blocked type is an inventory.
        [Restores(BM, "ContainsCheck")]
        public static bool Blocked_ContainsCheck(BlockedManageRuntimeData self, HashSet<Type> a_types, Type a_type) {
            if (a_types.Contains(a_type)) return true;
            if (a_type == typeof(InventoryModuleBase<Recipe>.Component) || a_type == typeof(InventoryModuleBase<ItemActorType>.Component)) {
                foreach (Type type in a_types)
                    if (type.InheritsFrom(typeof(IInventory))) return true;
            }
            return false;
        }

        // ================================================================ UIMenu_HUD
        // Fields: 0xE0 m_promptGroups, 0x100 m_dynamicActionLists.

        [Restores(HUD, ".cctor")]
        public static void HUD_Cctor() => UIMenu_HUD.s_marker = new ProfilerMarker("Process Prompt Groups");

        // Points every prompt group (static ones, then the registered dynamic ones back to front) at the actor the
        // player's ActionTargetModule currently targets.
        [Restores(HUD, "RefreshActions")]
        public static void HUD_RefreshActions(UIMenu_HUD self, int a_actorId) {
            using (UIMenu_HUD.s_marker.Auto()) {
                ActionTargetModule.Component target = ActionTargetModule.Component.Components.Get(a_actorId);
                if (target.Source == null) {
                    Debug.LogException(new Exception(string.Format("ActionTargetModule has no source for player id {0}", a_actorId)));
                    return;
                }
                switch (target.Source.ActionMode) {
                    case ActionTargetModule.EMode.Legacy:
                        throw new Exception("Legacy mode is no longer supported");
                    case ActionTargetModule.EMode.Closest:
                    case ActionTargetModule.EMode.Closest_And_Disabled:
                        foreach (UIV_Action_PromptGroup group in self.m_promptGroups)
                            group.SetTarget(self.OwnerActorId, target.TargetActorId);
                        for (int i = self.m_dynamicActionLists.Count - 1; i >= 0; i--)
                            self.m_dynamicActionLists[i].SetTarget(self.OwnerActorId, target.TargetActorId);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
        }
    }
}
