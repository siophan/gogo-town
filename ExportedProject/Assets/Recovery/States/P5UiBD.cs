using System;
using Core.GameData;
using Core.Level;
using Core.Managers.Common;
using Core.States;
using Core.UI;
using Core.UI.Menus;
using Core.UI.Menus.WhatsNew;
using Core.UI.Prompts;
using Core.UI.Roadmap;
using Core.UISelection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace GGT.Recovery.States {
    // Pass par5, area "uiB" (part D): the "what's new" menu, the roadmap menu and a few leaves.
    // Translated from the native ISIL.
    public static class P5UiBD {
        // ---------------- Core.UI.Menus.WhatsNew.UIMenu_WhatsNew ----------------

        // Target = m_default unless the active world data supplies its own entry (a_ignoreCustomisationCheck = true);
        // the entry fills the menu and is marked seen; input is ignored for m_inputDelayTime seconds.
        [Restores("Core.UI.Menus.WhatsNew.UIMenu_WhatsNew", "OnActivateInternal")]
        public static void WhatsNew_OnActivateInternal(UIMenu_WhatsNew self, bool a_saveDesiredState) {
            WhatsNewSO found = null;
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.m_target = self.m_default;
            WorldData world = GameModeData.Instance.__f_m_activeWorldData(GameDataManager.Instance.m_worldInstanceData);
            if (world.TryGetWhatsNew(out found, true)) self.m_target = found;
            self.m_target.Load(self);
            self.m_target.IsSeen = true;
            self.m_openTime = self.m_inputDelayTime;
            self.m_exiting = false;
        }

        [Restores("Core.UI.Menus.WhatsNew.UIMenu_WhatsNew", "RegisterEventsInternal")]
        public static void WhatsNew_RegisterEventsInternal(UIMenu_WhatsNew self) {
            self.__base_RegisterEventsInternal();
            self.m_eventListener = InputSystem.onAnyButtonPress.Call(new Action<InputControl>(self.EVENT_OnInputEvent));
        }

        [Restores("Core.UI.Menus.WhatsNew.UIMenu_WhatsNew", "DeregisterEventsInternal")]
        public static void WhatsNew_DeregisterEventsInternal(UIMenu_WhatsNew self) {
            self.__base_DeregisterEventsInternal();
            self.m_eventListener.Dispose();
        }

        // Any button press while the continue prompt is showing requests the exit (handled in DoUpdateInternal).
        [Restores("Core.UI.Menus.WhatsNew.UIMenu_WhatsNew", "EVENT_OnInputEvent")]
        public static void WhatsNew_EVENT_OnInputEvent(UIMenu_WhatsNew self, InputControl a_control) {
            if (self.m_isDestroyed) return;
            if (!self.m_continuePrompt.IsActive()) return;
            if (self.m_exiting) return;
            self.m_exiting = true;
        }

        [Restores("Core.UI.Menus.WhatsNew.UIMenu_WhatsNew", "DoUpdateInternal")]
        public static void WhatsNew_DoUpdateInternal(UIMenu_WhatsNew self, float a_deltaTime) {
            self.__base_DoUpdateInternal(a_deltaTime);
            UIBehaviour.ETransitioningState promptState = self.m_continuePrompt.m_active;
            if (promptState != UIBehaviour.ETransitioningState.FalseToTrue && promptState != UIBehaviour.ETransitioningState.True) {
                if (self.m_openTime > 0f) self.m_openTime = self.m_openTime - a_deltaTime;
                else self.m_continuePrompt.Activate(true);
            }
            if (self.m_exiting) {
                self.m_exiting = false;
                GameManager.Instance.StateMachine.SetState<GameState_Run>();
            }
        }

        // ---------------- Core.UI.Roadmap.UIMenu_Roadmap ----------------

        // Title, then one section prefab per data section (title, background colour) with one item prefab per line.
        [Restores("Core.UI.Roadmap.UIMenu_Roadmap", "CreateInternal")]
        public static void Roadmap_CreateInternal(UIMenu_Roadmap self) {
            self.__base_CreateInternal();
            self.m_title.text = self.m_roadmapData.Title;
            RoadmapDataSO.RoadmapSection[] sections = self.m_roadmapData.Sections;
            for (int i = 0; i < sections.Length; i++) {
                RoadmapDataSO.RoadmapSection data = sections[i];
                UIV_RoadmapSection section = UnityEngine.Object.Instantiate<UIV_RoadmapSection>(self.m_roadmapSectionPrefab, self.m_sectionContainer);
                section.m_title.text = data.Title;
                section.m_bgImage.color = data.Colour;
                string[] items = data.Items;
                for (int j = 0; j < items.Length; j++) {
                    string line = items[j];
                    UIV_RoadmapSectionItem item = UnityEngine.Object.Instantiate<UIV_RoadmapSectionItem>(section.m_itemPrefab, section.m_itemContainer);
                    item.m_label.text = line;
                }
            }
        }

        // ---------------- Core.UI.Menus.ResolvePlayers.UIV_PlayerResolver ----------------

        // Banner colour = the player colour set of this player slot (actor id - 1), or a hashed random colour when
        // the colour data has no entry for it; the label shows the actor id.
        [Restores("Core.UI.Menus.ResolvePlayers.UIV_PlayerResolver", "Set")]
        public static void PlayerResolver_Set(Core.UI.Menus.ResolvePlayers.UIV_PlayerResolver self, Core.Actors.Actor a_actor) {
            self.m_actor = a_actor;
            UnityEngine.UI.Image banner = self.m_banner;
            Core.Player.PlayerManager playerManager = Core.Player.PlayerManager.Instance;
            int index = a_actor.Id - 1;
            Color colour = index < playerManager.m_playerColourData.Colours.Length
                ? playerManager.m_playerColourData.Colours[index].BaseColour
                : Core.Utils.ColourUtils.GetRandomColour(index, 0f, 1f);
            banner.color = colour;
            self.m_bannerLabel.text = a_actor.Id.ToString();
        }

        // Toggled: slide up by the rect height; untoggled: slide back to y = 0 (0.3 s, no snapping).
        [Restores("Core.UI.Menus.ResolvePlayers.UIV_PlayerResolver", "RefreshToggleState")]
        public static void PlayerResolver_RefreshToggleState(Core.UI.Menus.ResolvePlayers.UIV_PlayerResolver self) {
            self.__base_RefreshToggleState();
            if (self.m_toggled) {
                DG.Tweening.DOTween.Kill(self.RectTransform, false); // approx: inlined DOTween.Kill (TweenManager.FilteredOperation is internal)
                RectTransform target = self.RectTransform;
                DG.Tweening.ShortcutExtensions.DOMoveY(target, self.RectTransform.rect.height, 0.3f, false);
                return;
            }
            DG.Tweening.DOTween.Kill(self.RectTransform, false); // approx: inlined DOTween.Kill (TweenManager.FilteredOperation is internal)
            DG.Tweening.ShortcutExtensions.DOMoveY(self.RectTransform, 0f, 0.3f, false);
        }

        // ---------------- constructors with field initialisers ----------------

        // BindTarget = -1 (the UIMenu_ActorBind initialiser, inlined).
        [Restores("Core.UI.ActionMapBindableMenu", ".ctor")]
        public static void ActionMapBindableMenu_Ctor(ActionMapBindableMenu self) {
            UIMenu_ActorBind.__bf_BindTarget(self) = -1;
        }

        // ShowBacking = true.
        [Restores("Core.UI.Prompts.UIPromptStyle", ".ctor")]
        public static void PromptStyle_Ctor(UIPromptStyle self) {
            self.ShowBacking = true;
        }

        // ---------------- Core.UISelection.UISelectionGroupBase ----------------

        // ~UISelectionGroupBase() { DeregisterEvents(); } (the compiler's try/finally base.Finalize() is Object's).
        [Restores("Core.UISelection.UISelectionGroupBase", "Finalize")]
        public static void SelectionGroupBase_Finalize(UISelectionGroupBase self) {
            self.DeregisterEvents();
        }

        // ---------------- Core.UI.Menus.TownSelect.UIV_TownSelectItem_Vertical ----------------

        // The lambda EVENT_OnRename hands to the opened menu: m => (m as UIMenu_TownCreate)?.SetEdit(m_profileInfo).
        [Restores("Core.UI.Menus.TownSelect.UIV_TownSelectItem_Vertical", "<EVENT_OnRename>b__35_0")]
        public static void TownSelectItemVertical_OnRenameOpened(Core.UI.Menus.TownSelect.UIV_TownSelectItem_Vertical self, UIMenuController m) {
            Core.UI.Menus.TownCreate.UIMenu_TownCreate townCreate = m as Core.UI.Menus.TownCreate.UIMenu_TownCreate;
            if (townCreate != null) townCreate.SetEdit(self.m_profileInfo);
        }

        // ---------------- Core.Options.UI.Controls.UIV_OptionsControl_Rebind.DebugWindow ----------------

        [Restores("Core.Options.UI.Controls.UIV_OptionsControl_Rebind/DebugWindow", ".ctor")]
        public static void RebindDebugWindow_Ctor(Core.Options.UI.Controls.UIV_OptionsControl_Rebind.DebugWindow self) {
            Core.Options.UI.Controls.UIV_OptionsControl_Rebind.DebugWindow.__f_m_mapScrollPos(self) = new System.Collections.Generic.Dictionary<InputActionMap, Vector2>();
        }

        [Restores("Core.Options.UI.Controls.UIV_OptionsControl_Rebind/DebugWindow", "GetBindings")]
        public static ReadOnlyArray<InputBinding> RebindDebugWindow_GetBindings(Core.Options.UI.Controls.UIV_OptionsControl_Rebind.DebugWindow self, InputAction a_action) {
            return a_action.bindings;
        }
    }
}
