using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.GameData;
using Core.Guide;
using Core.Input.Wrapper;
using Core.Localization.Components;
using Core.Options;
using Core.Options.UI;
using Core.Recipes;
using Core.UI;
using Core.UI.Help;
using Core.UI.Interfaces;
using Core.UI.Map.IconFilters;
using Core.UI.Menus.Recipes;
using Core.UI.Visuals.Buttons;
using Core.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace GGT.Recovery.States {
    // Pass par5, area "uiB" (part B): the help menu (UIMenu_Help), recipe items, the options panel, the vehicle map
    // filter and the IBindable<T>.Bind default implementation. Translated from the native ISIL / disassembly.
    public static class P5UiBB {
        // ---------------- Core.UI.Help.UIMenu_Help ----------------

        // Field initialiser: m_buttons = new List<UIV_LabelButton>() (m_entries is assigned in CreateButtons).
        [Restores("Core.UI.Help.UIMenu_Help", ".ctor")]
        public static void Help_Ctor(UIMenu_Help self) {
            self.m_buttons = new List<UIV_LabelButton>();
        }

        [Restores("Core.UI.Help.UIMenu_Help", "OnActivateInternal")]
        public static void Help_OnActivateInternal(UIMenu_Help self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.CreateButtons();
        }

        [Restores("Core.UI.Help.UIMenu_Help", "OnDeactivateInternal")]
        public static void Help_OnDeactivateInternal(UIMenu_Help self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            // approx: native passes m_labelPrefab (not the created buttons) as the item of ReturnPooledChild(T, List<T>), an
            // original-game slip: it deactivates / unparents the prefab and logs "Unable to find child". In the Editor the
            // prefab is an asset, so that would alter the asset itself; the call is skipped unless the item is a scene object.
            // The buttons are not returned to their pool in native either (they are destroyed with the menu).
            if (self.m_labelPrefab != null && self.m_labelPrefab.gameObject.scene.IsValid())
                self.ReturnPooledChild<UIV_LabelButton>(self.m_labelPrefab, self.m_buttons);
            self.m_buttons.Clear();
        }

        [Restores("Core.UI.Help.UIMenu_Help", "OnFocusSetInternal")]
        public static void Help_OnFocusSetInternal(UIMenu_Help self) {
            self.m_buttons[0].Select(true);
            self.SetEntry(self.m_entries[0]);
        }

        // m_entries = the guide collection's value list; one pooled label button per entry (label = entry title,
        // OnSubmitted -> OnChildSubmit), then vertical navigation over the buttons' selectables (1 column, clear
        // existing). Native inlines UINavigationHelper.VerticalNavigation<T>(List<T>, Converter, int, bool) into
        // ConvertAll + VerticalNavigation<Selectable>(IList, int, bool).
        [Restores("Core.UI.Help.UIMenu_Help", "CreateButtons")]
        public static void Help_CreateButtons(UIMenu_Help self) {
            self.m_entries = GameDataManager.Instance.m_guideInstance.Source.m_values;
            foreach (GuideCollection.GuideEntry entry in self.m_entries) {
                UIV_LabelButton button = self.CreatePooledChild<UIV_LabelButton>(self.m_labelPrefab, self.m_buttonContainer);
                button.SetLabel(entry.Title);
                button.OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.OnChildSubmit));
                self.m_buttons.Add(button);
            }
            List<Selectable> selectables = self.m_buttons.ConvertAll<Selectable>(s => s.Button);
            UINavigationHelper.VerticalNavigation<Selectable>(selectables, 1, true);
        }

        // (UIV_LabelButton) is a castclass in native (InvalidCastException on another wrapper type, null passes).
        [Restores("Core.UI.Help.UIMenu_Help", "OnChildSubmit")]
        public static void Help_OnChildSubmit(UIMenu_Help self, UIV_ButtonWrapper a_button) {
            int index = self.m_buttons.IndexOf((UIV_LabelButton)a_button);
            self.SetEntry(self.m_entries[index]);
        }

        // Native inlines LocalizedTextComponent.Set(LocalizedString, ELocalPlayerId.None) twice:
        // m_ownerIdentifier = None; m_text.Set(text); RefreshText().
        [Restores("Core.UI.Help.UIMenu_Help", "SetEntry")]
        public static void Help_SetEntry(UIMenu_Help self, GuideCollection.GuideEntry a_entry) {
            self.m_contentImage.Load(a_entry.Image);
            SetLocalizedText(self.m_contentTitle, a_entry.Title);
            SetLocalizedText(self.m_contentText, a_entry.Text);
        }

        static void SetLocalizedText(LocalizedTextComponent a_component, Core.Localization.LocalizedString a_text) {
            a_component.m_ownerIdentifier = ELocalPlayerId.None;
            a_component.m_text.Set(a_text);
            a_component.RefreshText();
        }

        // ---------------- Core.UI.Menus.Recipes.UIV_RecipeItem ----------------

        [Restores("Core.UI.Menus.Recipes.UIV_RecipeItem", "Set")]
        public static void RecipeItem_Set(UIV_RecipeItem self, Recipe.Ingredient a_item) {
            self.Set(a_item.Item, a_item.Quantity);
            self.m_notifyCount.Set(0, a_item.Quantity);
        }

        // The label is only written when m_text is assigned (Unity null check); it gets the item type's display name.
        [Restores("Core.UI.Menus.Recipes.UIV_RecipeItem", "Set")]
        public static void RecipeItem_Set(UIV_RecipeItem self, ItemActorType a_item, int a_quantity) {
            self.m_item = a_item;
            self.m_quantity = a_quantity;
            self.m_recipeImage.Load(a_item.GetModule<IconModule>().m_iconSprite);
            if (self.m_text != null) SetLocalizedText(self.m_text, a_item.m_displayName);
        }

        [Restores("Core.UI.Menus.Recipes.UIV_RecipeItem", "SetCount")]
        public static void RecipeItem_SetCount(UIV_RecipeItem self, int a_count) {
            self.m_notifyCount.Set(a_count, self.m_quantity);
        }

        // ---------------- Core.Options.UI.UIV_OptionsPanel ----------------

        // Native inlines UIVisualBase.OnDeactivateInternal (desired state True/False -> False when saving it), then
        // saves the options.
        [Restores("Core.Options.UI.UIV_OptionsPanel", "OnDeactivateInternal")]
        public static void OptionsPanel_OnDeactivateInternal(UIV_OptionsPanel self, bool a_saveDesiredState) {
            if (a_saveDesiredState && self.m_desiredActiveState != UIBehaviour.EState.None)
                self.m_desiredActiveState = UIBehaviour.EState.False;
            GameOptions.Save();
        }

        // ---------------- Core.UI.Map.IconFilters.VehicleFilter ----------------

        // Vehicles only; not when the actor type is in m_exclude; a vehicle placed by the level (valid static UID,
        // inlined UID.IsValid: two non-zero longs) only matches once it has been driven.
        [Restores("Core.UI.Map.IconFilters.VehicleFilter", "MatchesInternal")]
        public static bool VehicleFilter_MatchesInternal(VehicleFilter self, Actor a_actor) {
            if (!VehicleModule.Component.Components.Has(a_actor.Id)) return false;
            if (self.m_exclude != null) {
                ActorType type = a_actor.ActorType;
                for (int i = 0; i < self.m_exclude.Length; i++) {
                    if (self.m_exclude[i] == type) return false;
                }
            }
            long[] data = UID.__f_m_data(ref Actor.__f_m_staticUID(a_actor));
            if (data == null || data.Length != 2 || data[0] == 0 || data[1] == 0) return true;
            return VehicleModule.Component.Components.Get(a_actor.Id).HasBeenDriven;
        }

        // ---------------- Core.UI.Interfaces.IBindable`1 ----------------

        // Default interface implementation: BindTarget = a_id; OnBindInternal();
        [Restores("Core.UI.Interfaces.IBindable`1", "Bind")]
        public static void IBindable_Bind<T>(IBindable<T> self, T a_id) {
            self.BindTarget = a_id;
            self.OnBindInternal();
        }
    }
}
