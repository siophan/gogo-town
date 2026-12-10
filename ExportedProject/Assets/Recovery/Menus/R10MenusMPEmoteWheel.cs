using System;
using System.Collections.Generic;
using Core.Actors.ActionStage;
using Core.Actors.Modules;
using Core.Cameras;
using Core.Common;
using Core.Emotes;
using Core.GameData;
using Core.GameData.Data;
using Core.Input;
using Core.Input.Wrapper;
using Core.Interfaces;
using Core.Localization;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Menus.EmoteWheel;
using Core.UI.Visuals;
using Core.UI.Visuals.Buttons;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGT.Recovery.Menus {
    // Core.UI.Menus.EmoteWheel.* (pass 10, area menusmp): PlayerEmoteCollection, UIV_EmoteItem, UIV_EmoteWheel (HUD wheel visual),
    // UIMenu_EmoteWheel (menu variant). ISIL: PlayerEmoteCollection.txt, UIV_EmoteItem.txt, UIV_EmoteWheel.txt, UIMenu_EmoteWheel.txt.
    // Constants read with pe_read: 0x184807F40 = 0.5f, 0x18480841C = Rad2Deg, 0x1848084F4 = 360f, 0x184808710 = -360f,
    // 0x184807E98 = 0.2f, 0x1848083F4 = 32f, 0x184807ECC = 0.3f. 0x1805749A0 = sinf, 0x180570EA0 = cosf, 0x18056FFC0 = atan2f.
    // Interface stubs: IIconProvider slot 0 = GetSpriteRef, IPlayerEmote slot 3 = CanPerform, IDisplayItem slot 0 = get_DisplayName.
    public static class R10MenusMPEmoteWheel {
        const string PC = "Core.UI.Menus.EmoteWheel.PlayerEmoteCollection";
        const string IT = "Core.UI.Menus.EmoteWheel.UIV_EmoteItem";
        const string VW = "Core.UI.Menus.EmoteWheel.UIV_EmoteWheel";
        const string MW = "Core.UI.Menus.EmoteWheel.UIMenu_EmoteWheel";

        // ---------------- PlayerEmoteCollection (0x30 m_collection) ----------------

        [Restores(PC, "Contains")]
        public static bool Collection_Contains(PlayerEmoteCollection self, ScriptableObjectWithGUID a_value) {
            foreach (ScriptableObjectWithGUID entry in self.m_collection) {
                if (entry == a_value) return true;
            }
            return false;
        }

        // native loop: null array gives -1, null elements are skipped, match by virtual Equals (vtable slot 0)
        static int CollectionIndexOf(ScriptableObjectWithGUID[] a_array, ScriptableObjectWithGUID a_value) {
            if (a_array != null) {
                for (int i = 0; i < a_array.Length; i++) {
                    if ((object)a_array[i] != null && a_array[i].Equals(a_value)) return i;
                }
            }
            return -1;
        }

        [Restores(PC, "Compare")]
        public static int Collection_Compare(PlayerEmoteCollection self, ScriptableObjectWithGUID a, ScriptableObjectWithGUID b) {
            int ia = CollectionIndexOf(self.m_collection, a);
            int ib = CollectionIndexOf(self.m_collection, b);
            if (ia == -1) ia = self.m_collection.Length;
            if (ib == -1) ib = self.m_collection.Length;
            if (ia < ib) return -1;
            return ia > ib ? 1 : 0;
        }

        [Restores(PC, "Sort")]
        public static void Collection_Sort(PlayerEmoteCollection self, ref List<ScriptableObjectWithGUID> a_list) {
            a_list.Sort(new Comparison<ScriptableObjectWithGUID>(self.Compare));
        }

        // ---------------- UIV_EmoteItem (0xD8 m_addressableImage, 0xE0 Emote, 0xE8 Locked) ----------------

        [Restores(IT, "Set")]
        public static void Item_Set(UIV_EmoteItem self, IPlayerEmote a_emote) {
            self.Emote = a_emote;
            var image = self.m_addressableImage;
            if (a_emote != null) {
                image.Load(((IconModule.IIconProvider)a_emote).GetSpriteRef());
            } else {
                image.ReleaseBound(false);
                image.StateHide();
            }
            // native: with a null emote the interface call below throws
            bool locked = !a_emote.CanPerform(self.OwnerActorId);
            UIV_EmoteItem.__bf_Locked(self) = locked;
            self.m_addressableImage.SetGrayscale(locked);
        }

        // ---------------- UIV_EmoteWheel ----------------
        // 0x78 m_wheelSize, 0x80 m_itemContainer, 0x88 m_emoteButtonPrefab, 0x90 m_stickRef, 0x98 m_hoverLabel,
        // 0xA0 m_rotationIndicator, 0xA8 m_emoteOrder, 0xB0 m_controllerType, 0xB8 m_emoteButtonCache, 0xC0 m_activeButtons,
        // 0xC8 m_emoteList, 0xD0 m_startingItem.

        [Restores(VW, ".ctor")]
        public static void Wheel_Ctor(UIV_EmoteWheel self) {
            self.m_emoteButtonCache = new List<UIV_EmoteItem>();
            self.m_activeButtons = new List<UIV_EmoteItem>();
            self.m_emoteList = new List<ScriptableObjectWithGUID>();
        }

        static Vector2 ScreenCentreFor(ELocalPlayerId a_playerId) {
            Rect rect = CameraManager.Instance.GetRectForPlayer(a_playerId);
            float x = Screen.width * rect.x;
            float y = Screen.height * rect.y;
            return new Vector2(Screen.width * rect.width * 0.5f + x, Screen.height * rect.height * 0.5f + y);
        }

        [Restores(VW, "get_ScreenCentre")]
        public static Vector2 Wheel_get_ScreenCentre(UIV_EmoteWheel self) {
            return ScreenCentreFor(self.OwnerPlayerId);
        }

        [Restores(VW, "OnActivateInternal")]
        public static void Wheel_OnActivateInternal(UIV_EmoteWheel self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            self.m_hoverLabel.Hide();
            self.Generate();
        }

        [Restores(VW, "OnDeactivateInternal")]
        public static void Wheel_OnDeactivateInternal(UIV_EmoteWheel self, bool a_saveDesiredState) {
            if (a_saveDesiredState && self.m_desiredActiveState != Core.UI.UIBehaviour.EState.None)
                self.m_desiredActiveState = Core.UI.UIBehaviour.EState.False;
            self.m_startingItem = null;
        }

        [Restores(VW, "RegisterEventsInternal")]
        public static void Wheel_RegisterEventsInternal(UIV_EmoteWheel self) {
            self.OwnerPlayer.GetAction(self.m_stickRef).Enable();
        }

        [Restores(VW, "DeregisterEventsInternal")]
        public static void Wheel_DeregisterEventsInternal(UIV_EmoteWheel self) {
            self.OwnerPlayer.GetAction(self.m_stickRef).Disable();
        }

        [Restores(VW, "DoUpdateInternal")]
        public static void Wheel_DoUpdateInternal(UIV_EmoteWheel self, float a_deltaTime) {
            self.ProcessAngle();
        }

        [Restores(VW, "ProcessAngle")]
        public static void Wheel_ProcessAngle(UIV_EmoteWheel self) {
            self.m_controllerType = self.OwnerPlayer.ActiveControllerType;
            int step = 360 / self.m_activeButtons.Count;
            float radians;
            if (self.m_controllerType != InputManager.EControlType.MKB) {
                Vector2 stick = self.OwnerPlayer.GetAction(self.m_stickRef).ReadValue<Vector2>();
                if (stick.IsBasically(Vector2.zero)) return;
                radians = Mathf.Atan2(stick.y, stick.x);
            } else {
                Vector2 pointer = InputManager.Instance.MouseModule.SystemMouse.position.ReadValue();
                float dy = pointer.y - self.ScreenCentre.y;
                float dx = pointer.x - self.ScreenCentre.x;
                radians = Mathf.Atan2(dy, dx);
            }
            float angle = radians * Mathf.Rad2Deg + 0f;
            float shifted = step * 0.5f + angle;
            while (shifted > 360f) shifted += -360f;
            while (0f > shifted) shifted += 360f;
            while (angle > 360f) angle += -360f;
            while (0f > angle) angle += 360f;
            int index = Mathf.Clamp(Mathf.FloorToInt(shifted / step), 0, self.m_activeButtons.Count - 1);
            if (self.m_activeButtons.Count > 0) self.m_activeButtons[index].Select(false);
            self.m_rotationIndicator.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        [Restores(VW, "SetFocus")]
        public static void Wheel_SetFocus(UIV_EmoteWheel self) {
            self.m_startingItem.Select(true);
        }

        [Restores(VW, "Generate")]
        public static void Wheel_Generate(UIV_EmoteWheel self) {
            self.Clear();
            if (!GameDataManager.Instance.TryGetData(out GameData_Inventory_Emotes inventory))
                throw new Exception("Unable to load emote inventory");
            self.m_emoteList.Clear();
            inventory.GetEntries(ref self.m_emoteList);
            self.m_emoteOrder.Sort(ref self.m_emoteList); // approx: inlined PlayerEmoteCollection.Sort
            foreach (ScriptableObjectWithGUID entry in self.m_emoteList) {
                if (entry is IPlayerEmote emote) self.CreateEmote(emote);
            }
            self.Align();
        }

        [Restores(VW, "CreateEmote")]
        public static void Wheel_CreateEmote(UIV_EmoteWheel self, IPlayerEmote a_emote) {
            UIV_EmoteItem item = self.m_parent.CreatePooledChild(self.m_emoteButtonPrefab, self.m_emoteButtonCache, self.m_itemContainer);
            self.m_activeButtons.Add(item);
            item.Set(a_emote);
            item.Group.interactable = !item.Locked;
            if (item.Locked) return;
            item.OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.EVENT_OnSubmitted));
            item.OnSelected.AddListener(new Action<UIV_ButtonWrapper, bool>(self.EVENT_OnSelected));
            item.OnHover.AddListener(new Action<UIV_ButtonWrapper, bool>(self.EVENT_OnSelected));
        }

        [Restores(VW, "Clear")]
        public static void Wheel_Clear(UIV_EmoteWheel self) {
            foreach (UIV_EmoteItem item in self.m_activeButtons) {
                item.OnSubmitted.RemoveListener(new Action<UIV_ButtonWrapper>(self.EVENT_OnSubmitted)); // approx: inlined CallbackBase.RemoveListener
                item.OnSelected.RemoveListener(new Action<UIV_ButtonWrapper, bool>(self.EVENT_OnSelected)); // approx: inlined CallbackBase.RemoveListener
                item.OnHover.RemoveListener(new Action<UIV_ButtonWrapper, bool>(self.EVENT_OnSelected)); // approx: inlined CallbackBase.RemoveListener
                self.m_parent.ReturnPooledChild(item, self.m_emoteButtonCache);
            }
            self.m_activeButtons.Clear();
        }

        [Restores(VW, "Align")]
        public static void Wheel_Align(UIV_EmoteWheel self) {
            int step = 360 / self.m_activeButtons.Count;
            int angle = 0;
            EmoteProviderModule.Component provider = EmoteProviderModule.Component.Components.Get(self.OwnerActorId);
            provider.TryGetEmote(out IPlayerEmote current);
            self.m_startingItem = null;
            for (int i = 0; i < self.m_activeButtons.Count; i++) {
                float radians = angle * Mathf.Deg2Rad;
                float x = Mathf.Cos(radians) * self.m_wheelSize;
                float y = Mathf.Sin(radians) * self.m_wheelSize;
                self.m_activeButtons[i].RectTransform.anchoredPosition = Vector2.zero;
                self.m_activeButtons[i].RectTransform.DOAnchorPos(new Vector2(x, y), 0.3f, false)
                    .SetEase(Ease.OutBack); // approx: inlined SetEase
                self.m_activeButtons[i].RectTransform.DOPunchScale(Vector3.one * 0.2f, 0.2f, 10, 1f);
                angle += step;
                if ((object)current == self.m_activeButtons[i].Emote) self.m_startingItem = self.m_activeButtons[i];
            }
        }

        [Restores(VW, "EVENT_OnSubmitted")]
        public static void Wheel_EVENT_OnSubmitted(UIV_EmoteWheel self, UIV_ButtonWrapper a_obj) {
            self.OwnerPlayer.m_inputModule.Data.MoveBlocked = 0.25f;
            if (a_obj is UIV_EmoteItem item && !item.Locked) IPlayerEmote.Trigger(self.OwnerActorId, item.Emote);
            UIManager.Instance.Close(self.m_parent); // approx: inlined UIManager.Close
        }

        [Restores(VW, "EVENT_OnSelected")]
        public static void Wheel_EVENT_OnSelected(UIV_EmoteWheel self, UIV_ButtonWrapper a_item, bool a_isSelected) {
            if (!(a_item is UIV_EmoteItem item)) {
                self.m_hoverLabel.Hide();
                return;
            }
            UIV_HoverLabel label = self.m_hoverLabel;
            if (!a_isSelected) {
                label.TryHide(a_item.RectTransform); // approx: inlined UIV_HoverLabel.TryHide
                return;
            }
            LocalizedString name = ((IDisplayItem)item.Emote).DisplayName;
            label.Show(name, a_item.RectTransform, new Vector2(0f, 32f));
        }

        [Restores(VW, "Trigger")]
        public static void Wheel_Trigger(UIV_EmoteWheel self, UIV_ButtonWrapper a_item) {
            if (a_item is UIV_EmoteItem item && !item.Locked) IPlayerEmote.Trigger(self.OwnerActorId, item.Emote);
        }

        // ---------------- UIMenu_EmoteWheel ----------------
        // 0xD8 m_wheelSize, 0xE0 m_itemContainer, 0xE8 m_emoteButtonPrefab, 0xF0 m_closeRef, 0xF8 m_stickRef,
        // 0x100 m_emoteButtonCache, 0x108 m_activeButtons, 0x110 m_list, 0x118 m_currentSelection, 0x120 m_startingItem,
        // 0x128 m_controllerType.

        [Restores(MW, ".ctor")]
        public static void Menu_Ctor(UIMenu_EmoteWheel self) {
            self.m_emoteButtonCache = new List<UIV_EmoteItem>();
            self.m_activeButtons = new List<UIV_EmoteItem>();
            self.m_list = new List<ScriptableObjectWithGUID>();
        }

        [Restores(MW, "get_ScreenCentre")]
        public static Vector2 Menu_get_ScreenCentre(UIMenu_EmoteWheel self) {
            return ScreenCentreFor(self.OwnerPlayerId);
        }

        [Restores(MW, "OnActivateInternal")]
        public static void Menu_OnActivateInternal(UIMenu_EmoteWheel self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            ActionMapMenu.IActionMapMenu.PushMap(self.OwnerActorId, self);
            self.Generate();
        }

        [Restores(MW, "OnDeactivateInternal")]
        public static void Menu_OnDeactivateInternal(UIMenu_EmoteWheel self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            ActionMapMenu.IActionMapMenu.PopMap(self.OwnerActorId, self);
            self.m_startingItem = null;
            self.m_currentSelection = null;
        }

        [Restores(MW, "RegisterEventsInternal")]
        public static void Menu_RegisterEventsInternal(UIMenu_EmoteWheel self) {
            self.__base_RegisterEventsInternal();
            PlayerInputActions actions = self.OwnerPlayer.m_actions;
            actions.AddEventListener(self.m_closeRef.action, new PlayerInputActions.InputDelegate(self.INPUT_OnCancel),
                PlayerInputActions.EEventType.PERFORMED, true);
            self.OwnerPlayer.GetAction(self.m_stickRef).Enable();
        }

        [Restores(MW, "DeregisterEventsInternal")]
        public static void Menu_DeregisterEventsInternal(UIMenu_EmoteWheel self) {
            self.__base_DeregisterEventsInternal();
            PlayerInputActions actions = self.OwnerPlayer.m_actions;
            actions.RemoveEventListener(self.m_closeRef.action, new PlayerInputActions.InputDelegate(self.INPUT_OnCancel),
                PlayerInputActions.EEventType.PERFORMED, true);
        }

        [Restores(MW, "OnFocusSetInternal")]
        public static void Menu_OnFocusSetInternal(UIMenu_EmoteWheel self) {
            if (self.OwnerPlayer.ActiveControllerType == InputManager.EControlType.MKB && self.m_startingItem != null) {
                Vector3 local = self.m_startingItem.transform.localPosition;
                Mouse mouse = InputManager.Instance.MouseModule.SystemMouse;
                Vector2 centre = self.ScreenCentre;
                mouse.WarpCursorPosition(new Vector2(local.x + centre.x, local.y + centre.y));
            }
            self.m_startingItem.Select(true);
        }

        [Restores(MW, "Generate")]
        public static void Menu_Generate(UIMenu_EmoteWheel self) {
            self.Clear();
            if (!GameDataManager.Instance.TryGetData(out GameData_Inventory_Emotes inventory))
                throw new Exception("Unable to load emote inventory");
            self.m_list.Clear();
            inventory.GetEntries(ref self.m_list);
            foreach (ScriptableObjectWithGUID entry in self.m_list) {
                if (entry is IPlayerEmote emote) self.CreateEmote(emote);
            }
            self.Align();
        }

        [Restores(MW, "CreateEmote")]
        public static void Menu_CreateEmote(UIMenu_EmoteWheel self, IPlayerEmote a_emote) {
            UIV_EmoteItem item = self.CreatePooledChild(self.m_emoteButtonPrefab, self.m_emoteButtonCache, self.m_itemContainer);
            self.m_activeButtons.Add(item);
            item.Set(a_emote);
            item.Group.interactable = !item.Locked;
            if (item.Locked) return;
            item.OnSelected.AddListener(new Action<UIV_ButtonWrapper, bool>(self.EVENT_OnSelected));
            item.OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.EVENT_OnSubmitted));
        }

        [Restores(MW, "EVENT_OnSubmitted")]
        public static void Menu_EVENT_OnSubmitted(UIMenu_EmoteWheel self, UIV_ButtonWrapper a_obj) {
            self.SetCurrentItem(a_obj);
            UIManager.Instance.Close(self); // approx: inlined UIManager.Close
        }

        [Restores(MW, "EVENT_OnSelected")]
        public static void Menu_EVENT_OnSelected(UIMenu_EmoteWheel self, UIV_ButtonWrapper a_arg1, bool a_arg2) {
            if (self.OwnerPlayer.ActiveControllerType == InputManager.EControlType.MKB) return;
            if (!a_arg2) return;
            self.SetCurrentItem(a_arg1);
        }

        [Restores(MW, "SetCurrentItem")]
        public static void Menu_SetCurrentItem(UIMenu_EmoteWheel self, UIV_ButtonWrapper a_item) {
            if (self.m_currentSelection == a_item) return;
            if (!(a_item is UIV_EmoteItem item) || item.Locked) return;
            if (self.m_currentSelection != null) {
                self.m_currentSelection.m_toggled = false;
                self.m_currentSelection.RefreshToggleState();
            }
            self.m_currentSelection = item;
            self.m_currentSelection.m_toggled = true;
            self.m_currentSelection.RefreshToggleState();
        }

        [Restores(MW, "Align")]
        public static void Menu_Align(UIMenu_EmoteWheel self) {
            int step = 360 / self.m_activeButtons.Count;
            int angle = 0;
            EmoteProviderModule.Component provider = EmoteProviderModule.Component.Components.Get(self.OwnerActorId);
            provider.TryGetEmote(out IPlayerEmote current);
            self.m_startingItem = null;
            self.m_currentSelection = null;
            for (int i = 0; i < self.m_activeButtons.Count; i++) {
                float radians = angle * Mathf.Deg2Rad;
                float x = Mathf.Cos(radians) * self.m_wheelSize;
                float y = Mathf.Sin(radians) * self.m_wheelSize;
                self.m_activeButtons[i].RectTransform.anchoredPosition = new Vector2(x, y);
                angle += step;
                UIV_EmoteItem item = self.m_activeButtons[i];
                item.m_toggled = (object)current == item.Emote;
                item.RefreshToggleState();
                if ((object)current == self.m_activeButtons[i].Emote) {
                    self.m_currentSelection = self.m_activeButtons[i];
                    self.m_startingItem = self.m_currentSelection;
                }
            }
        }

        [Restores(MW, "Clear")]
        public static void Menu_Clear(UIMenu_EmoteWheel self) {
            foreach (UIV_EmoteItem item in self.m_activeButtons) {
                item.OnSelected.RemoveListener(new Action<UIV_ButtonWrapper, bool>(self.EVENT_OnSelected)); // approx: inlined CallbackBase.RemoveListener
                item.OnSubmitted.RemoveListener(new Action<UIV_ButtonWrapper>(self.EVENT_OnSubmitted)); // approx: inlined CallbackBase.RemoveListener
                self.ReturnPooledChild(item, self.m_emoteButtonCache);
            }
            self.m_activeButtons.Clear();
        }

        [Restores(MW, "DoUpdateInternal")]
        public static void Menu_DoUpdateInternal(UIMenu_EmoteWheel self, float a_deltaTime) {
            self.__base_DoUpdateInternal(a_deltaTime);
            // native tests the controller type stored by the previous update before refreshing it
            if (self.m_controllerType == InputManager.EControlType.MKB) return;
            self.m_controllerType = self.OwnerPlayer.ActiveControllerType;
            int step = 360 / self.m_activeButtons.Count;
            float radians;
            if (self.m_controllerType != InputManager.EControlType.MKB) {
                Vector2 stick = self.OwnerPlayer.GetAction(self.m_stickRef).ReadValue<Vector2>();
                if (stick.IsBasically(Vector2.zero)) return;
                radians = Mathf.Atan2(stick.y, stick.x);
            } else {
                Vector2 pointer = InputManager.Instance.MouseModule.SystemMouse.position.ReadValue();
                float dy = pointer.y - self.ScreenCentre.y;
                float dx = pointer.x - self.ScreenCentre.x;
                radians = Mathf.Atan2(dy, dx);
            }
            float angle = radians * Mathf.Rad2Deg * -1f + 0f + step * 0.5f;
            if (0f > angle) angle += 360f;
            int index = Mathf.FloorToInt(angle / step);
            self.m_activeButtons[index].Select(false);
        }
    }
}
