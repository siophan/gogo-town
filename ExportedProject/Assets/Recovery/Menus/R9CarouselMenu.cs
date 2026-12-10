using System;
using System.Collections.Generic;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers.Common;
using Core.Pooling;
using Core.Types;
using Core.UI;
using Core.UI.Visuals.Buttons;
using Core.UI.Visuals.Carousel;
using Core.UISelection;
using Core.Utils;
using DG.Tweening;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;

namespace GGT.Recovery.Menus {
    // Core.UI.Visuals.Carousel.UIV_CarouselMenu (pass 9, area carousel).
    // Auto-property accessors (Index, RootIndex, Items and the delegate properties) already work in the baseline.
    public static class R9CarouselMenu {
        const string T = "Core.UI.Visuals.Carousel.UIV_CarouselMenu";

        [Restores(T, ".ctor")]
        public static void Ctor(UIV_CarouselMenu self) {
            self.m_repeatRate.Min = 0.05f;
            self.m_repeatRate.Max = 0.2f;
            self.m_repeatCount = 5;
            UIV_CarouselMenu.__bf_Items(self) = new List<UIV_CarouselItem>();
            self.OnItemSelected = new Callback<int>();
            self.OnItemSubmittedBegin = new Callback<int>();
            self.OnItemSubmittedEnd = new Callback<int>();
            self.OnItemHovered = new Callback<int, bool>();
            self.OnRotateRightSubmitted = new Callback<int>();
            self.OnRotateLeftSubmitted = new Callback<int>();
            self.OnDeleteSubmitted = new Callback<int>();
            self.OnButtonSubmit = new Callback<int>();
        }

        [Restores(T, "get_NumVisibleItems")]
        public static int get_NumVisibleItems(UIV_CarouselMenu self) {
            float size = self.ItemSize + self.m_itemPadding;
            Rect rect = self.RectTransform.rect;
            return Mathf.FloorToInt((rect.width - self.m_itemPadding * 2f) / size);
        }

        [Restores(T, "get_ItemSize")]
        public static float get_ItemSize(UIV_CarouselMenu self) {
            UIV_CarouselMenu.EDirection direction = self.m_direction;
            UIV_CarouselItem prefab = self.m_prefab;
            if (direction == UIV_CarouselMenu.EDirection.Horizontal)
                return prefab.RectTransform.rect.width;
            return prefab.RectTransform.rect.height;
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIV_CarouselMenu self, bool a_saveDesiredState) {
            // native inlines UIVisualBase.OnActivateInternal: no base call
            if (a_saveDesiredState)
                self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            if (self.m_resizeContainer != null) {
                RectTransform container = self.m_resizeContainer;
                Vector2 size = container.sizeDelta;
                container.sizeDelta = new Vector2(size.x, 0f);
            }
            self.m_prevHeld = false;
            self.m_nextHeld = false;
            self.RefreshContainerSize();
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIV_CarouselMenu self) {
            PlayerInputActions actions = self.OwnerPlayer.m_actions;
            if (self.m_prevAction != null) {
                InputAction action = self.OwnerPlayer.GetAction(self.m_prevAction);
                action.Enable();
                action.started += self.INPUT_OnPrevious;
                action.canceled += self.INPUT_OnPrevious;
                if (self.m_altPrevAction != null) {
                    action = self.OwnerPlayer.GetAction(self.m_altPrevAction);
                    action.Enable();
                    action.started += self.INPUT_OnPrevious;
                    action.canceled += self.INPUT_OnPrevious;
                }
            } else {
                DWC_Input.__f_m_UI_LeftTab(PlayerInputActions.__bf_InputActions(actions)).performed += self.INPUT_OnPrevious;
            }
            if (self.m_nextAction != null) {
                InputAction action = self.OwnerPlayer.GetAction(self.m_nextAction);
                action.Enable();
                action.started += self.INPUT_OnNext;
                action.canceled += self.INPUT_OnNext;
                if (self.m_altNextAction != null) {
                    action = self.OwnerPlayer.GetAction(self.m_altNextAction);
                    action.Enable();
                    action.started += self.INPUT_OnNext;
                    action.canceled += self.INPUT_OnNext;
                }
            } else {
                DWC_Input.__f_m_UI_RightTab(PlayerInputActions.__bf_InputActions(actions)).performed += self.INPUT_OnNext;
            }
            actions.AddEventListener(DWC_Input.__f_m_UI_PlaceStructure_Action(PlayerInputActions.__bf_InputActions(actions)), self.INPUT_OnAction, PlayerInputActions.EEventType.ANY, true);
            actions.AddEventListener(DWC_Input.__f_m_UI_PlaceStructure_Rotate(PlayerInputActions.__bf_InputActions(actions)), self.INPUT_OnRotate, PlayerInputActions.EEventType.ANY, true);
            actions.AddEventListener(DWC_Input.__f_m_UI_PlaceStructure_Delete(PlayerInputActions.__bf_InputActions(actions)), self.INPUT_OnDelete, PlayerInputActions.EEventType.ANY, true);
            actions.AddEventListener(DWC_Input.__f_m_UI_ScrollWheel(PlayerInputActions.__bf_InputActions(actions)), self.INPUT_OnScroll, PlayerInputActions.EEventType.PERFORMED, false);
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIV_CarouselMenu self) {
            PlayerInputActions actions = self.OwnerPlayer.m_actions;
            if (self.m_prevAction != null) {
                InputAction action = self.OwnerPlayer.GetAction(self.m_prevAction);
                action.Disable();
                action.started -= self.INPUT_OnPrevious;
                action.canceled -= self.INPUT_OnPrevious;
                if (self.m_altPrevAction != null) {
                    action = self.OwnerPlayer.GetAction(self.m_altPrevAction);
                    action.Disable();
                    action.started -= self.INPUT_OnPrevious;
                    action.canceled -= self.INPUT_OnPrevious;
                }
            } else {
                DWC_Input.__f_m_UI_LeftTab(PlayerInputActions.__bf_InputActions(actions)).performed -= self.INPUT_OnPrevious;
            }
            if (self.m_nextAction != null) {
                InputAction action = self.OwnerPlayer.GetAction(self.m_nextAction);
                action.Disable();
                action.started -= self.INPUT_OnNext;
                action.canceled -= self.INPUT_OnNext;
                if (self.m_altNextAction != null) {
                    action = self.OwnerPlayer.GetAction(self.m_altNextAction);
                    action.Disable();
                    action.started -= self.INPUT_OnNext;
                    action.canceled -= self.INPUT_OnNext;
                }
            } else {
                DWC_Input.__f_m_UI_RightTab(PlayerInputActions.__bf_InputActions(actions)).performed -= self.INPUT_OnNext;
            }
            actions.RemoveEventListener(DWC_Input.__f_m_UI_PlaceStructure_Action(PlayerInputActions.__bf_InputActions(actions)), self.INPUT_OnAction, PlayerInputActions.EEventType.ANY, true);
            actions.RemoveEventListener(DWC_Input.__f_m_UI_PlaceStructure_Rotate(PlayerInputActions.__bf_InputActions(actions)), self.INPUT_OnRotate, PlayerInputActions.EEventType.ANY, true);
            actions.RemoveEventListener(DWC_Input.__f_m_UI_PlaceStructure_Delete(PlayerInputActions.__bf_InputActions(actions)), self.INPUT_OnDelete, PlayerInputActions.EEventType.ANY, true);
            actions.RemoveEventListener(DWC_Input.__f_m_UI_ScrollWheel(PlayerInputActions.__bf_InputActions(actions)), self.INPUT_OnScroll, PlayerInputActions.EEventType.PERFORMED, false);
        }

        [Restores(T, "INPUT_OnScroll")]
        public static bool INPUT_OnScroll(UIV_CarouselMenu self, InputAction.CallbackContext a_obj) {
            if (!a_obj.performed)
                return false;
            PlayerSelection selection = SelectionManager.Instance.Get(self.OwnerPlayerId);
            if (!PlayerSelection.__bf_WasMouseBlockedLastFrame(selection))
                return false;
            Vector2 scroll = a_obj.ReadValue<Vector2>();
            if (scroll.y > 0f) {
                self.MoveIndex(-1);
                return true;
            }
            if (0f > scroll.y)
                self.MoveIndex(1);
            return true;
        }

        [Restores(T, "GetRepeatRate")]
        public static float GetRepeatRate(UIV_CarouselMenu self) {
            int count = Mathf.Clamp(self.m_holdCount, 0, self.m_repeatCount);
            return self.m_repeatRate.Evaluate(1f - (float)count / (float)self.m_repeatCount);
        }

        [Restores(T, "DoLateUpdateInternal")]
        public static void DoLateUpdateInternal(UIV_CarouselMenu self, float a_deltaTime) {
            if (self.m_parent.m_focus != Core.UI.UIBehaviour.EState.True) {
                self.m_prevHeld = false;
                self.m_nextHeld = false;
                return;
            }
            if (self.m_nextHeld) {
                float held = a_deltaTime + self.m_heldTime;
                self.m_heldTime = held;
                if (held >= self.GetRepeatRate()) {
                    self.MoveIndex(1);
                    self.m_holdCount++;
                    self.m_heldTime = 0f;
                }
            }
            if (self.m_prevHeld) {
                float held = a_deltaTime + self.m_heldTime;
                self.m_heldTime = held;
                if (held >= self.GetRepeatRate()) {
                    self.MoveIndex(-1);
                    self.m_holdCount++;
                    self.m_heldTime = 0f;
                }
            }
        }

        [Restores(T, "INPUT_OnNext")]
        public static void INPUT_OnNext(UIV_CarouselMenu self, InputAction.CallbackContext a_context) {
            if (self.m_prevHeld)
                return;
            if (a_context.started) {
                self.m_nextHeld = true;
                self.MoveIndex(1);
                self.m_heldTime = 0f;
                self.m_holdCount = 0;
                return;
            }
            if (a_context.canceled)
                self.m_nextHeld = false;
        }

        [Restores(T, "INPUT_OnPrevious")]
        public static void INPUT_OnPrevious(UIV_CarouselMenu self, InputAction.CallbackContext a_context) {
            if (self.m_nextHeld)
                return;
            if (a_context.started) {
                self.m_prevHeld = true;
                self.MoveIndex(-1);
                self.m_heldTime = 0f;
                self.m_holdCount = 0;
                return;
            }
            if (a_context.canceled)
                self.m_prevHeld = false;
        }

        [Restores(T, "INPUT_OnDelete")]
        public static bool INPUT_OnDelete(UIV_CarouselMenu self, InputAction.CallbackContext a_context) {
            if (self.m_active != Core.UI.UIBehaviour.ETransitioningState.True)
                return false;
            if (!a_context.performed)
                return false;
            self.OnDeleteSubmitted?.Invoke(self.Index);
            return true;
        }

        [Restores(T, "INPUT_OnRotate")]
        public static bool INPUT_OnRotate(UIV_CarouselMenu self, InputAction.CallbackContext a_context) {
            if (self.m_active != Core.UI.UIBehaviour.ETransitioningState.True)
                return false;
            if (!a_context.performed)
                return false;
            float value = a_context.ReadValue<float>();
            Callback<int> callback;
            if (0f > value)
                callback = self.OnRotateLeftSubmitted;
            else if (value > 0f)
                callback = self.OnRotateRightSubmitted;
            else
                return true;
            callback?.Invoke(self.Index);
            return true;
        }

        [Restores(T, "INPUT_OnAction")]
        public static bool INPUT_OnAction(UIV_CarouselMenu self, InputAction.CallbackContext a_context) {
            if (self.m_active != Core.UI.UIBehaviour.ETransitioningState.True)
                return false;
            Callback<int> callback;
            if (a_context.performed)
                callback = self.OnItemSubmittedBegin;
            else if (a_context.canceled)
                callback = self.OnItemSubmittedEnd;
            else
                return false;
            callback?.Invoke(self.Index);
            return true;
        }

        [Restores(T, "Refresh")]
        public static void Refresh(UIV_CarouselMenu self, int a_selectedIndex) {
            self.m_prevHeld = false;
            self.m_nextHeld = false;
            PrefabPool<UIV_CarouselItem> pool = PoolManager.Instance.GetPoolForPrefab(self.m_prefab);
            foreach (UIV_CarouselItem item in self.Items)
                pool.Return(item);
            self.RootIndex = 0;
            self.Items.Clear();
            if (self.GetCount == null || self.GetItemName == null) {
                self.Index = 0;
                return;
            }
            self.CreateItems(self.GetCount());
            int index = a_selectedIndex == -1 ? 0 : a_selectedIndex;
            index = Mathf.Clamp(index, 0, self.Items.Count - 1);
            self.SetIndex(index, true);
            self.RefreshContainerSize();
            self.m_noItemsContainer.SetActive(self.Items.Count == 0);
        }

        [Restores(T, "RefreshItems")]
        public static void RefreshItems(UIV_CarouselMenu self) {
            for (int i = 0; i < self.Items.Count; i++)
                self.RefreshItem(i);
            self.RefreshContainerSize();
        }

        [Restores(T, "CreateItems")]
        public static void CreateItems(UIV_CarouselMenu self, int a_count) {
            PrefabPool<UIV_CarouselItem> pool = PoolManager.Instance.GetPoolForPrefab(self.m_prefab);
            for (int i = 0; i < a_count; i++) {
                UIV_CarouselItem item = pool.Get(self.transform);
                self.Items.Add(item);
                item.OnSubmitted.AddListener(self.EVENT_OnItemSubmitted);
                item.OnHover.AddListener(self.EVENT_OnItemHovered);
                self.RefreshItem(i);
            }
        }

        [Restores(T, "RefreshContainerSize")]
        public static void RefreshContainerSize(UIV_CarouselMenu self) {
            if (self.m_resizeContainer == null)
                return;
            float size = (self.ItemSize + self.m_itemPadding) * (float)self.Items.Count;
            size = self.m_resizeRange.Clamp(size);
            Rect rect = self.m_resizeContainer.rect;
            if (Mathf.Epsilon > Mathf.Abs(rect.height - size))
                return;
            self.m_resizeContainer.DOKill(false);
            self.m_resizeContainer.DOSizeDelta(new Vector2(0f, size), 0.5f, false);
        }

        [Restores(T, "RefreshItem")]
        public static void RefreshItem(UIV_CarouselMenu self, int a_index) {
            UIV_CarouselItem item = self.Items[a_index];
            LocalizedString name = self.GetItemName(a_index);
            AssetReferenceSprite icon = self.GetItemIcon(a_index);
            item.Set(self, name, icon, a_index);
            if (self.GetItemColour != null)
                item.Set(self.GetItemColour(a_index)); // inlined UIV_CarouselItem.Set(Color)
            if (self.GetItemQuantity != null)
                item.Set(self.GetItemQuantity(a_index)); // inlined UIV_CarouselItem.Set(int)
            item.RefreshIfDirty(); // inlined
        }

        [Restores(T, "RefreshSeenState")]
        public static void RefreshSeenState(UIV_CarouselMenu self, int a_index) {
            if (a_index < 0 || a_index >= self.Items.Count)
                return;
            self.Items[a_index].RefreshSeenState(a_index);
        }

        [Restores(T, "EVENT_OnItemHovered")]
        public static void EVENT_OnItemHovered(UIV_CarouselMenu self, UIV_ButtonWrapper a_button, bool a_hover) {
            int index = self.Items.IndexOf(a_button as UIV_CarouselItem);
            self.OnItemHovered?.Invoke(index, a_hover);
        }

        [Restores(T, "EVENT_OnItemSubmitted")]
        public static void EVENT_OnItemSubmitted(UIV_CarouselMenu self, UIV_ButtonWrapper a_button) {
            int index = self.Items.IndexOf(a_button as UIV_CarouselItem);
            self.SetIndex(index, false);
            self.OnButtonSubmit?.Invoke(index);
        }

        [Restores(T, "MoveIndex")]
        public static void MoveIndex(UIV_CarouselMenu self, int a_direction) {
            if (self.Items.Count == 0)
                return;
            int index = self.Index + a_direction;
            if (!self.m_wrap) {
                index = Mathf.Clamp(index, 0, self.Items.Count - 1);
            } else {
                while (index < 0)
                    index += self.Items.Count;
                while (index >= self.Items.Count)
                    index -= self.Items.Count;
            }
            if (self.Index != index)
                self.SetIndex(index, false);
        }

        [Restores(T, "SetIndex")]
        public static void SetIndex(UIV_CarouselMenu self, int a_index, bool a_snap) {
            if (a_index == self.Index && !a_snap)
                return;
            if (self.Items.Count == 0)
                return;
            float padding = self.m_itemPadding;
            Vector3 direction = self.m_direction == UIV_CarouselMenu.EDirection.Horizontal ? Vector3.right : Vector3.down;
            int root = a_index;
            if (!self.m_scrollSelectedToIndex0)
                root = TargetIndex(self, a_index); // inlined GetTargetIndex
            for (int i = 0; i < self.Items.Count; i++) {
                UIV_CarouselItem item = self.Items[i];
                float offset = (self.ItemSize + self.m_itemSpacing) * (float)(i - root);
                float x = direction.x * offset + padding;
                float y = direction.y * offset + padding;
                float z = direction.z * offset + 0f;
                RectTransform rect = item.RectTransform;
                DOTween.Kill(rect, false); // approx: inlined TweenManager.FilteredOperation written as DOTween.Kill
                if (!a_snap)
                    rect.DOLocalMove(new Vector3(x, y, z), 0.15f, false);
                else
                    rect.transform.localPosition = new Vector3(x, y, z);
                item.m_toggled = false;
                item.RefreshToggleState();
                item.Activate(true);
            }
            self.RootIndex = root;
            self.Index = a_index;
            self.OnItemSelected?.Invoke(a_index);
            List<UIV_CarouselItem> items = self.Items;
            int index = self.Index;
            if (index >= 0 && index <= items.Count - 1) {
                UIV_CarouselItem selected = self.Items[self.Index];
                selected.m_toggled = true;
                selected.RefreshToggleState();
            }
        }

        [Restores(T, "GetTargetIndex")]
        public static int GetTargetIndex(UIV_CarouselMenu self, int a_index) {
            return TargetIndex(self, a_index);
        }

        static int TargetIndex(UIV_CarouselMenu self, int a_index) {
            if (a_index >= self.RootIndex) {
                int root = self.RootIndex;
                if (a_index - root <= self.NumVisibleItems)
                    return self.RootIndex;
            }
            int target = a_index - self.NumVisibleItems;
            return target <= 0 ? 0 : target;
        }

        [Restores(T, "IsFullyVisible")]
        public static bool IsFullyVisible(UIV_CarouselMenu self, int a_index) {
            if (a_index >= self.RootIndex) {
                int root = self.RootIndex;
                if (a_index - root <= self.NumVisibleItems)
                    return true;
            }
            return false;
        }
    }
}
