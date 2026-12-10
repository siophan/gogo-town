using System;
using System.Collections.Generic;
using Core.Common;
using Core.Debugging;
using Core.Events;
using Core.Localization;
using Core.Localization.Components;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Pooling;
using Core.Saving;
using Core.UI;
using Core.UI.GameMenu;
using Core.UI.Help;
using Core.UI.Menus.Credits;
using Core.UI.Menus.ExitSplash;
using Core.UI.Menus.Feedback;
using Core.UI.Menus.LoadSave;
using Core.UI.Menus.Options;
using Core.UI.Menus.Pause;
using Core.UI.Menus.TownSelect;
using Core.UI.Multiplayer;
using Core.UI.PlayerModules;
using Core.UI.Roadmap;
using Core.UI.Selectables;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using Core.Commands;
using Core.States;
using Core.Utils;
using Core.Input.Wrapper;
using UnityEngine;
using UnityEngine.UI;
using EState = Core.UI.UIBehaviour.EState;
using TState = Core.UI.UIBehaviour.ETransitioningState;
using Label = Core.UI.GameMenu.UIV_GameMenu.ELabelButtons;
using Small = Core.UI.GameMenu.UIV_GameMenu.ESmallButtons;

namespace GGT.Recovery.Menus {
    // The front-end / pause "game menu" column (Core.UI.GameMenu.UIV_GameMenu) and the pieces it is
    // built from: button wrappers, label buttons, menu panels, the separator pool and the navigation
    // helpers it uses. Translated from native code (Recovery/isil-annotated/UIV_GameMenu.txt,
    // UIV_ButtonWrapper.txt, UIV_LabelButton.txt, UIV_GameMenuPanel.txt, LocalGameObjectPool.txt,
    // UINavigationHelper.txt, LocalizedString.txt).
    public static class RestoredGameMenu {
        static SelectionManager Selection => SingletonManager<SelectionManager>.Instance;
        static UIManager UI => SingletonManager<UIManager>.Instance;
        static Core.SKUData.SKUDataSetup Sku => SingletonManager<GameManager>.Instance.SKU;

        // ==== Core.Localization.LocalizedString (only what the menus need) =========================

        // Copies the id and both parameter tables (new dictionaries, so later edits are not shared).
        [Restores("Core.Localization.LocalizedString", "Set")]
        public static void StringSet(ref LocalizedString self, LocalizedString a_text) {
            LocalizedString.__f_m_uid(ref self) = LocalizedString.__f_m_uid(ref a_text);
            var strings = LocalizedString.__f_m_stringParameters(ref a_text);
            LocalizedString.__f_m_stringParameters(ref self) = strings == null ? new Dictionary<string, string>() : new Dictionary<string, string>(strings);
            var localized = LocalizedString.__f_m_localizedParameters(ref a_text);
            LocalizedString.__f_m_localizedParameters(ref self) = localized == null
                ? new Dictionary<string, LocalizedString>() : new Dictionary<string, LocalizedString>(localized);
        }

        [Restores("Core.Localization.LocalizedString", "Set")]
        public static void StringSetUid(ref LocalizedString self, UID a_guid) => LocalizedString.__f_m_uid(ref self) = a_guid;

        // ==== Core.Managers.Common.PoolManager / Core.Pooling.PrefabPool<T> ========================
        // One prefab pool per prefab, each with its own "Pool - <name>" holder under the manager.

        [Restores("Core.Managers.Common.PoolManager", ".ctor")]
        public static void PoolManagerCtor(PoolManager self) => self.m_prefabPools = new Dictionary<IPoolItem, IPrefabPool>();

        [Restores("Core.Managers.Common.PoolManager", "OnGameExitInternal")]
        public static void PoolManagerOnGameExitInternal(PoolManager self) { }

        [Restores("Core.Managers.Common.PoolManager", "GetPoolForPrefab")]
        public static PrefabPool<T> GetPoolForPrefab<T>(PoolManager self, T a_prefab) where T : MonoBehaviour, IPoolItem {
            if (self.m_prefabPools.TryGetValue(a_prefab, out var existing)) return existing as PrefabPool<T>;
            var holder = new GameObject("Pool - " + a_prefab.name);
            holder.transform.SetParent(self.transform, false);
            var pool = new PrefabPool<T>(a_prefab, holder.transform);
            self.m_prefabPools.Add(a_prefab, pool);
            return pool;
        }

        [Restores("Core.Managers.Common.PoolManager", "CreatePoolItem")]
        public static void CreatePoolItem(IPrefabPool a_pool, IPoolItem a_item) {
            if (a_item != null) a_item.Owner = a_pool;
        }

        [Restores("Core.Managers.Common.PoolManager", "ReturnItem")]
        public static void ReturnItem(IPoolItem a_item) {
            if (a_item == null) return;
            var owner = a_item.Owner;
            if (owner != null) owner.Return(a_item);
        }

        // m_pool is a Stack<T>; see the LocalGameObjectPool note below for why it goes through reflection.
        static class PrefabPoolStack<T> where T : MonoBehaviour, IPoolItem {
            public static readonly System.Reflection.FieldInfo Field =
                typeof(PrefabPool<T>).GetField("m_pool", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        }

        static Stack<T> PoolStack<T>(PrefabPool<T> self) where T : MonoBehaviour, IPoolItem {
            var stack = (Stack<T>)PrefabPoolStack<T>.Field.GetValue(self);
            if (stack == null) { stack = new Stack<T>(); PrefabPoolStack<T>.Field.SetValue(self, stack); }   // native get_Pool
            return stack;
        }

        [Restores("Core.Pooling.PrefabPool`1", ".ctor")]
        public static void PrefabPoolCtor<T>(PrefabPool<T> self, T a_prefab, Transform a_poolTransform) where T : MonoBehaviour, IPoolItem {
            self.DisableOnReturn = true;
            PrefabPool<T>.__f_m_prefab(self) = a_prefab;
            PrefabPool<T>.__f_m_poolTransform(self) = a_poolTransform;
        }

        [Restores("Core.Pooling.PrefabPool`1", "get_PoolTransform")]
        public static Transform PrefabPoolTransform<T>(PrefabPool<T> self) where T : MonoBehaviour, IPoolItem => PrefabPool<T>.__f_m_poolTransform(self);

        [Restores("Core.Pooling.PrefabPool`1", "Get")]
        public static T PrefabPoolGet<T>(PrefabPool<T> self, Transform a_parent) where T : MonoBehaviour, IPoolItem {
            var stack = PoolStack(self);
            if (stack.Count <= 0) return self.Create(a_parent);
            var item = stack.Pop();
            if (a_parent != null) item.transform.SetParent(a_parent, false);
            if (self.DisableOnReturn) item.gameObject.SetActive(true);
            ((IPoolItem)item).OnTakenFromPool();
            self.OnItemTaken(item);
            return item;
        }

        [Restores("Core.Pooling.PrefabPool`1", "Create")]
        public static T PrefabPoolCreate<T>(PrefabPool<T> self, Transform a_parent) where T : MonoBehaviour, IPoolItem {
            var item = UnityEngine.Object.Instantiate(PrefabPool<T>.__f_m_prefab(self));
            ((IPoolItem)item).Owner = self;
            if (a_parent != null) item.transform.SetParent(a_parent, false);
            if (self.DisableOnReturn) item.gameObject.SetActive(true);
            ((IPoolItem)item).OnTakenFromPool();
            self.OnItemTaken(item);
            return item;
        }

        [Restores("Core.Pooling.PrefabPool`1", "Return")]
        public static void PrefabPoolReturnItem<T>(PrefabPool<T> self, IPoolItem a_item) where T : MonoBehaviour, IPoolItem {
            if (a_item is T value) self.Return(value);
        }

        [Restores("Core.Pooling.PrefabPool`1", "Return")]
        public static void PrefabPoolReturn<T>(PrefabPool<T> self, T a_returnValue) where T : MonoBehaviour, IPoolItem {
            if (a_returnValue == null) return;
            ((IPoolItem)a_returnValue).OnReturnToPool();
            PoolStack(self).Push(a_returnValue);
            if (self.DisableOnReturn) a_returnValue.gameObject.SetActive(false);
            var poolTransform = PrefabPool<T>.__f_m_poolTransform(self);
            if (poolTransform != null) a_returnValue.transform.SetParent(poolTransform, false);
            self.OnItemReturned(a_returnValue);
        }

        [Restores("Core.Pooling.PrefabPool`1", "OnItemTaken")]
        public static void OnItemTaken<T>(PrefabPool<T> self, T a_item) where T : MonoBehaviour, IPoolItem { }

        [Restores("Core.Pooling.PrefabPool`1", "OnItemReturned")]
        public static void OnItemReturned<T>(PrefabPool<T> self, T a_item) where T : MonoBehaviour, IPoolItem { }

        // ==== Core.Pooling.LocalGameObjectPool =====================================================
        // m_pool is read through reflection: its Stack<> type reference in the publicized DLL points at
        // mscorlib, which the compiler cannot resolve (the runtime DLL is already retargeted).

        static readonly System.Reflection.FieldInfo s_poolField =
            typeof(LocalGameObjectPool).GetField("m_pool", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        static Stack<GameObject> Pool(LocalGameObjectPool self) => (Stack<GameObject>)s_poolField.GetValue(self);

        [Restores("Core.Pooling.LocalGameObjectPool", ".ctor")]
        public static void PoolCtor(LocalGameObjectPool self, GameObject a_prefab) {
            s_poolField.SetValue(self, new Stack<GameObject>());
            LocalGameObjectPool.__f_m_activeItems(self) = new List<GameObject>();
            LocalGameObjectPool.__f_m_prefab(self) = a_prefab;
        }

        [Restores("Core.Pooling.LocalGameObjectPool", "Get")]
        public static GameObject PoolGet(LocalGameObjectPool self, Transform a_transform) {
            if (!Pool(self).TryPop(out var item)) {
                item = UnityEngine.Object.Instantiate(LocalGameObjectPool.__f_m_prefab(self), a_transform);
                LocalGameObjectPool.__f_m_activeItems(self).Add(item);
                return item;
            }
            item.transform.SetParent(a_transform, true);
            item.SetActive(true);
            LocalGameObjectPool.__f_m_activeItems(self).Add(item);
            return item;
        }

        [Restores("Core.Pooling.LocalGameObjectPool", "Return")]
        public static void PoolReturn(LocalGameObjectPool self, GameObject a_item) {
            if ((object)a_item == null) return;
            a_item.SetActive(false);
            if (LocalGameObjectPool.__f_m_activeItems(self).Remove(a_item)) Pool(self).Push(a_item);
        }

        [Restores("Core.Pooling.LocalGameObjectPool", "ReturnAll")]
        public static void PoolReturnAll(LocalGameObjectPool self) {
            foreach (var item in LocalGameObjectPool.__f_m_activeItems(self)) {
                Pool(self).Push(item);
                item.SetActive(false);
            }
            LocalGameObjectPool.__f_m_activeItems(self).Clear();
        }

        // ==== Core.UI.UINavigationHelper (the parts the game menu uses) ============================

        // Explicit up/down (and left/right inside a row) links for a grid laid out row by row.
        [Restores("Core.UI.UINavigationHelper", "VerticalNavigation")]
        public static void VerticalNavigation<T>(IList<T> selectables, int columns, bool clearExisting) where T : Selectable {
            int count = selectables.Count;
            if (count <= 0) return;
            int lastRow = count / columns;
            for (int i = 0; i < count; i++) {
                int row = i / columns, column = i % columns;
                var nav = clearExisting ? new Navigation() : selectables[i].navigation;
                nav.mode = Navigation.Mode.Explicit;
                if (i >= columns) nav.selectOnUp = selectables[i - columns];
                if (row != lastRow && i + columns < count) nav.selectOnDown = selectables[i + columns];
                if (column != 0) nav.selectOnLeft = selectables[i - 1];
                if (column != columns - 1 && i + 1 < count) nav.selectOnRight = selectables[i + 1];
                selectables[i].navigation = nav;
            }
        }

        // A left-to-right chain; each item only keeps the link back to its left neighbour.
        [Restores("Core.UI.UINavigationHelper", "HorizontalNavigation")]
        public static void HorizontalNavigation<T>(IList<T> selectables) where T : Selectable {
            int count = selectables.Count;
            if (count == 0) return;
            Selectable previous = selectables[0];
            previous.navigation = new Navigation { mode = Navigation.Mode.Explicit };
            for (int i = 1; i < count; i++) {
                Selectable current = selectables[i];
                var previousNav = previous.navigation;
                previousNav.selectOnRight = current;
                previous.navigation = previousNav;
                current.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = previous };
                previous = current;
            }
        }

        [Restores("Core.UI.UINavigationHelper", "Clear")]
        public static void NavClear(Selectable a_selectable) {
            if ((object)a_selectable == null) return;
            a_selectable.navigation = new Navigation();
        }

        [Restores("Core.UI.UINavigationHelper", "Connect")]
        public static void Connect(Selectable from, Selectable to, UINavigationHelper.EDirection direction, bool a_oneWay) {
            if (from == null || to == null) return;
            var fromNav = from.navigation; fromNav.mode = Navigation.Mode.Explicit;
            var toNav = to.navigation; toNav.mode = Navigation.Mode.Explicit;
            switch (direction) {
                case UINavigationHelper.EDirection.Left: fromNav.selectOnLeft = to; toNav.selectOnRight = from; break;
                case UINavigationHelper.EDirection.Right: fromNav.selectOnRight = to; toNav.selectOnLeft = from; break;
                case UINavigationHelper.EDirection.Up: fromNav.selectOnUp = to; toNav.selectOnDown = from; break;
                case UINavigationHelper.EDirection.Down: fromNav.selectOnDown = to; toNav.selectOnUp = from; break;
                default: throw new ArgumentOutOfRangeException("direction", direction, null);
            }
            from.navigation = fromNav;
            if (!a_oneWay) to.navigation = toNav;
        }

        [Restores("Core.UI.UINavigationHelper", "FlipDirection")]
        public static UINavigationHelper.EDirection FlipDirection(UINavigationHelper.EDirection a_direction) {
            switch (a_direction) {
                case UINavigationHelper.EDirection.Left: return UINavigationHelper.EDirection.Right;
                case UINavigationHelper.EDirection.Right: return UINavigationHelper.EDirection.Left;
                case UINavigationHelper.EDirection.Up: return UINavigationHelper.EDirection.Down;
                case UINavigationHelper.EDirection.Down: return UINavigationHelper.EDirection.Up;
                default: throw new ArgumentOutOfRangeException("a_direction", a_direction, null);
            }
        }

        [Restores("Core.UI.UINavigationHelper", "IsHorizontal")]
        public static bool IsHorizontal(UINavigationHelper.EDirection a_direction) =>
            a_direction == UINavigationHelper.EDirection.Left || a_direction == UINavigationHelper.EDirection.Right;

        // ==== Core.UI.Visuals.Buttons.UIV_ButtonWrapper ============================================

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", ".ctor")]
        public static void WrapperCtor(UIV_ButtonWrapper self) {
            self.OnSelected = new Callback<UIV_ButtonWrapper, bool>();
            self.OnSubmitted = new Callback<UIV_ButtonWrapper>();
            self.OnHover = new Callback<UIV_ButtonWrapper, bool>();
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "get_Button")]
        public static UIS_Button WrapperButton(UIV_ButtonWrapper self) {
            if (self.m_button == null) self.m_button = self.GetComponent<UIS_Button>();
            return self.m_button;
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "get_IsToggled")]
        public static bool get_IsToggled(UIV_ButtonWrapper self) => self.m_toggled;

        // Always true; when a check is set it only updates whether the button is interactable.
        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "get_CanSubmit")]
        public static bool get_CanSubmit(UIV_ButtonWrapper self) {
            if (self.CanSubmitCheck != null) self.Button.interactable = self.CanSubmitCheck();
            return true;
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "SetToggleAndHighlight")]
        public static void SetToggleAndHighlight(UIV_ButtonWrapper self, GameObject a_object, Image a_highlight) {
            if (self.m_toggleObject != null) self.m_toggleObject.SetActive(false);
            self.m_toggleObject = a_object;
            self.m_toggleObject.SetActive(self.m_toggled);
            self.Button.SetHighlight(a_highlight);
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "Toggle")]
        public static void Toggle(UIV_ButtonWrapper self, bool a_active) {
            self.m_toggled = a_active;
            self.RefreshToggleState();
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "RefreshToggleState")]
        public static void RefreshToggleState(UIV_ButtonWrapper self) {
            if (self.m_toggleObject != null) self.m_toggleObject.SetActive(self.m_toggled);
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "RemoveAllCallbacks")]
        public static void WrapperRemoveAllCallbacks(UIV_ButtonWrapper self) {
            self.OnSelected.Clear();
            self.OnSubmitted.Clear();
            self.OnHover.Clear();
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "OnReturnToPoolInternal")]
        public static void WrapperOnReturnToPoolInternal(UIV_ButtonWrapper self) {
            self.__base_OnReturnToPoolInternal();
            self.m_toggled = false;
            self.RefreshToggleState();
            self.OnSelected.Clear();
            self.OnSubmitted.Clear();
            self.OnHover.Clear();
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "OnActivateInternal")]
        public static void WrapperOnActivateInternal(UIV_ButtonWrapper self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.RefreshToggleState();
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "RegisterEventsInternal")]
        public static void WrapperRegisterEventsInternal(UIV_ButtonWrapper self) {
            self.Button.OnSubmitted.AddListener(self.INPUT_OnSubmit);
            self.Button.OnHover.AddListener(self.INPUT_OnHover);
            self.Button.OnSelected.AddListener(self.INPUT_OnSelected);
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "DeregisterEventsInternal")]
        public static void WrapperDeregisterEventsInternal(UIV_ButtonWrapper self) {
            self.Button.OnSubmitted.RemoveListener(self.INPUT_OnSubmit);
            self.Button.OnHover.RemoveListener(self.INPUT_OnHover);
            self.Button.OnSelected.RemoveListener(self.INPUT_OnSelected);
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "INPUT_OnSelected")]
        public static void WrapperOnSelected(UIV_ButtonWrapper self, UIS_Button a_button, bool a_isSelected) {
            self.OnSelected?.Invoke(self, a_isSelected);
            if (a_isSelected) UIS_Button.TriggerSelectAudio(a_button.gameObject, self.OwnerPlayer, self.m_hoverAudioOverride);
            self.INPUT_OnSelectedInternal(a_isSelected);
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "INPUT_OnHover")]
        public static void WrapperOnHover(UIV_ButtonWrapper self, UIS_Button a_button, bool a_isHovered) {
            self.OnHover?.Invoke(self, a_isHovered);
            if (a_isHovered) UIS_Button.TriggerHoverAudio(self.OwnerPlayer, self.m_hoverAudioOverride);
            self.INPUT_OnHoverInternal(a_isHovered);
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "INPUT_OnSubmit")]
        public static void WrapperOnSubmit(UIV_ButtonWrapper self, UIS_Button a_obj) {
            _ = self.CanSubmit;
            self.INPUT_OnPreSubmitInternal();
            self.OnSubmitted?.Invoke(self);
            var ui = UI;
            ui.PlaySound(self.m_submitAudioOverride.GetOrElse(ui.m_submitAudio));
            self.INPUT_OnSubmitInternal();
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "Select")]
        public static void WrapperSelect(UIV_ButtonWrapper self, bool a_setDefault) {
            var manager = Selection;
            var playerId = self.OwnerPlayerId;
            var button = self.Button;
            manager.Get(playerId).SetSelectedObject(button.gameObject, a_setDefault);
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "IsSelected")]
        public static bool WrapperIsSelected(UIV_ButtonWrapper self) {
            var manager = Selection;
            var playerId = self.OwnerPlayerId;
            var buttonObject = self.Button.gameObject;
            var module = manager.Get(playerId).ActiveModule;
            var current = module != null ? module.CurrentSelectedObject : null;
            return buttonObject == current;
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "DoLateUpdateInternal")]
        public static void WrapperDoLateUpdateInternal(UIV_ButtonWrapper self, float a_deltaTime) {
            if (self.CanSubmitCheck != null) self.Button.interactable = self.CanSubmitCheck();
        }

        // ==== Core.UI.Visuals.Buttons.UIV_LabelButton ==============================================

        [Restores("Core.UI.Visuals.Buttons.UIV_LabelButton", "get_CurrentText")]
        public static string get_CurrentText(UIV_LabelButton self) => self.m_label.text;

        // A plain string switches the label's localisation component off.
        [Restores("Core.UI.Visuals.Buttons.UIV_LabelButton", "SetLabel")]
        public static void SetLabelText(UIV_LabelButton self, string a_text) {
            var localized = self.m_label.GetComponent<LocalizedTextComponent>();
            if (localized != null) localized.enabled = false;
            self.m_label.text = a_text;
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_LabelButton", "SetLabel")]
        public static void SetLabelLocalized(UIV_LabelButton self, LocalizedString a_text) {
            var localized = self.m_label.GetComponent<LocalizedTextComponent>();
            if (localized != null) {
                localized.enabled = true;
                localized.m_ownerIdentifier = ELocalPlayerId.None;
                localized.m_text.Set(a_text);
                localized.RefreshText();
                return;
            }
            self.m_label.text = a_text.GetTranslation(ELocalPlayerId.None);
        }

        [Restores("Core.UI.Visuals.Buttons.UIV_LabelButton", "SetPrefab")]
        public static void SetPrefab(UIV_LabelButton self, UIV_LabelButton a_prefabIn) => self.a_prefabRef = a_prefabIn;

        [Restores("Core.UI.Visuals.Buttons.UIV_LabelButton", "GetPrefab")]
        public static UIV_LabelButton GetPrefab(UIV_LabelButton self) => self.a_prefabRef;

        // ==== Core.UI.GameMenu.UIV_GameMenuPanel ===================================================

        [Restores("Core.UI.GameMenu.UIV_GameMenuPanel", "InitPanel")]
        public static void InitPanel(UIV_GameMenuPanel self, UIV_GameMenu a_gameMenu) {
            UIV_GameMenuPanel.__bf_GameMenu(self) = a_gameMenu;
            self.InitPanelInternal();
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenuPanel", "InitPanelInternal")]
        public static void InitPanelInternal(UIV_GameMenuPanel self) { }

        [Restores("Core.UI.GameMenu.UIV_GameMenuPanel", "SetGameMenuButtons")]
        public static void PanelSetGameMenuButtons(UIV_GameMenuPanel self, UIV_GameMenu a_gameMenu) { }

        [Restores("Core.UI.GameMenu.UIV_GameMenuPanel", "GetGameMenuSelectionMode")]
        public static UIV_GameMenu.EMode PanelSelectionMode(UIV_GameMenuPanel self) => UIV_GameMenu.EMode.Select;

        [Restores("Core.UI.GameMenu.UIV_GameMenuPanel", "ConsumeCancel")]
        public static bool ConsumeCancel(UIV_GameMenuPanel self) => false;

        [Restores("Core.UI.GameMenu.UIV_GameMenuPanel", "get_UseProvider")]
        public static bool PanelUseProvider(UIV_GameMenuPanel self) => true;

        [Restores("Core.UI.GameMenu.UIV_GameMenuPanel", "get_CloseOnGameMenuDeactivated")]
        public static bool CloseOnGameMenuDeactivated(UIV_GameMenuPanel self) => true;

        // ==== Core.UI.GameMenu.UIV_GameMenu ========================================================

        [Restores("Core.UI.GameMenu.UIV_GameMenu", ".ctor")]
        public static void MenuCtor(UIV_GameMenu self) {
            self.m_providerStack = new List<IGameMenuButtonProvider>();
            self.m_buttonVisuals = new List<UIV_LabelButton>();
            self.m_socialButtonVisuals = new List<UIV_ImageButton>();
            self.m_buttonData = new List<int>();
            self.m_smallButtonData = new List<int>();
            self.OnCancel = new Callback();
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "get_Panel")]
        public static UIVisualBase get_Panel(UIV_GameMenu self) => self.m_panel;

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "CreateInternal")]
        public static void MenuCreateInternal(UIV_GameMenu self) {
            self.__base_CreateInternal();
            if (self.m_menuSelectionGroup == null)
                self.m_menuSelectionGroup = new UISelectionGroup<UIV_ButtonWrapper>(self.OwnerPlayerId, self.m_buttonContainer, false, null);
            if (self.m_separatorPool == null) self.m_separatorPool = new LocalGameObjectPool(self.m_separatorPrefab);
            foreach (var panel in self.m_registeredPanels) {
                panel.Deactivate(true);
                panel.InitPanel(self);
            }
            self.m_socialsButtonContainer.gameObject.SetActive(self.m_socialButtonVisuals.Count != 0);
            self.SetSubHeader();
            self.SetLogo();
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "LateUpdate")]
        public static void MenuLateUpdate(UIV_GameMenu self) => self.TryFixSelection();

        // While the menu is transitioning and focused, a controller user whose selection vanished gets
        // the menu's remembered button back.
        [Restores("Core.UI.GameMenu.UIV_GameMenu", "TryFixSelection")]
        public static void TryFixSelection(UIV_GameMenu self) {
            if (!self.IsActive()) return;
            if (self.m_active != TState.FalseToTrue && self.m_active != TState.TrueToFalse) return;
            if (self.m_parent.m_focus != EState.True) return;
            if (self.m_activePanel != null || self.m_menuSelectionGroup == null) return;
            if (self.OwnerPlayer.ActiveControllerType != Core.Input.InputManager.EControlType.Controller) return;
            var module = Selection.Get(self.OwnerPlayerId).ActiveModule;
            var current = module != null ? module.CurrentSelectedObject : null;
            if (current != null && current.activeInHierarchy) return;
            Debug.Log("#UIV_GameMenu# Force Reselect");
            self.m_menuSelectionGroup.ResumeSelection();
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "TrySetSocialState")]
        public static void TrySetSocialState(UIV_GameMenu self, bool a_show) {
            int count = self.m_socialButtonVisuals.Count;
            self.m_socialsButtonContainer.gameObject.SetActive(count != 0 && a_show);
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "OnActivateInternal")]
        public static void MenuOnActivateInternal(UIV_GameMenu self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.RefreshProfile();
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "OnDeactivateInternal")]
        public static void MenuOnDeactivateInternal(UIV_GameMenu self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.ClearButtons();
            self.m_providerStack.Clear();
            if (self.m_activePanel != null && self.m_activePanel.CloseOnGameMenuDeactivated) self.ActivatePanel((UIV_GameMenuPanel)null, false, null);
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "RegisterEventsInternal")]
        public static void MenuRegisterEventsInternal(UIV_GameMenu self) {
            if (self.m_roadmapButton != null) self.m_roadmapButton.OnSubmitted.AddListener(self.INPUT_OnRoadmapPressed);
            var actions = self.OwnerPlayer.m_actions;
            var cancel = DWC_Input.__f_m_UI_Cancel(PlayerInputActions.__bf_InputActions(actions));
            actions.AddEventListener(cancel, self.INPUT_OnCancel, PlayerInputActions.EEventType.ANY, true);
            GlobalEvents.OnTownProfileRenamed.AddListener(self.EVENT_OnProfileRenamed);
            self.m_menuSelectionGroup.RegisterEvents(true);
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "DeregisterEventsInternal")]
        public static void MenuDeregisterEventsInternal(UIV_GameMenu self) {
            if (self.m_roadmapButton != null) self.m_roadmapButton.OnSubmitted.RemoveListener(self.INPUT_OnRoadmapPressed);
            var actions = self.OwnerPlayer.m_actions;
            var cancel = DWC_Input.__f_m_UI_Cancel(PlayerInputActions.__bf_InputActions(actions));
            actions.RemoveEventListener(cancel, self.INPUT_OnCancel, PlayerInputActions.EEventType.ANY, true);
            GlobalEvents.OnTownProfileRenamed.RemoveListener(self.EVENT_OnProfileRenamed);
            self.m_menuSelectionGroup.DeregisterEvents();
        }

        // Picks the subheader text that matches the SKU's app type, or hides the subheader.
        [Restores("Core.UI.GameMenu.UIV_GameMenu", "SetSubHeader")]
        public static void SetSubHeader(UIV_GameMenu self) {
            var appType = Sku.AppType;
            foreach (var entry in self.subHeadersToAppType) {
                if (entry.m_appType != appType) continue;
                self.m_logoSubheaderText.Set(entry.m_subHeaderString, ELocalPlayerId.None);
                return;
            }
            self.m_logoSubheaderGO.SetActive(false);
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "SetLogo")]
        public static void SetLogo(UIV_GameMenu self) {
            var appType = Sku.AppType;
            foreach (var entry in self.logoToAppType) {
                if (entry.m_appType != appType) continue;
                self.m_logoImage.texture = entry.m_logoType;
                return;
            }
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "EVENT_OnProfileRenamed")]
        public static void EVENT_OnProfileRenamed(UIV_GameMenu self) => self.RefreshProfile();

        // Shows the active town's name and world icon; hidden for network clients.
        [Restores("Core.UI.GameMenu.UIV_GameMenu", "RefreshProfile")]
        public static void RefreshProfile(UIV_GameMenu self) {
            if (NetworkState.CurrentState == NetworkState.ENetworkState.Client) {
                self.m_profileContainer.SetActive(false);
                return;
            }
            var profile = SingletonManager<LoadSaveManager>.Instance.ActiveTownProfile;
            if (profile == null) {
                self.m_profileContainer.SetActive(false);
                return;
            }
            self.m_profileContainer.SetActive(true);
            self.m_profileLabel.text = profile.UIName;
            self.m_gameModeIcon.sprite = profile.Data.WorldDataIcon;
        }

        // Cancel first goes to the open panel, then closes it, and only then closes the menu.
        [Restores("Core.UI.GameMenu.UIV_GameMenu", "TryClose")]
        public static bool TryClose(UIV_GameMenu self) {
            if (self.m_activePanel != null && self.m_activePanel.ConsumeCancel()) return false;
            if (self.m_activePanel != null) {
                self.ActivatePanel((UIV_GameMenuPanel)null, false, null);
                self.Select(false);
                return false;
            }
            self.OnCancel?.Invoke();
            return true;
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "INPUT_OnCancel")]
        public static bool INPUT_OnCancel(UIV_GameMenu self, UnityEngine.InputSystem.InputAction.CallbackContext a_context) {
            if (!a_context.performed) return false;
            if (self.m_parent.m_focus != EState.True) return false;
            self.TryClose();
            return true;
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "SetMode")]
        public static void SetMode(UIV_GameMenu self, UIV_GameMenu.EMode a_mode) {
            self.m_mode = a_mode;
            if (a_mode != UIV_GameMenu.EMode.Select) return;
            if (self.m_activeSelection != null) self.m_activeSelection.Toggle(false);
            self.m_activeSelection = null;
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "PushProvider")]
        public static void PushProvider(UIV_GameMenu self, IGameMenuButtonProvider a_provider, bool a_andSelect) {
            if (a_provider == null) throw new NullReferenceException();
            self.m_providerStack.Add(a_provider);
            self.RefreshProvider(a_andSelect);
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "PopProvider")]
        public static void PopProvider(UIV_GameMenu self, IGameMenuButtonProvider a_provider, bool a_refresh, bool a_andSelect) {
            if (a_provider == null) throw new NullReferenceException();
            self.m_providerStack.Remove(a_provider);
            if (a_refresh) self.RefreshProvider(a_andSelect);
        }

        // Rebuilds the buttons from the top provider.
        [Restores("Core.UI.GameMenu.UIV_GameMenu", "RefreshProvider")]
        public static void RefreshProvider(UIV_GameMenu self, bool a_andSelect) {
            self.ClearButtons();
            self.AddSocials();
            var provider = self.m_providerStack[self.m_providerStack.Count - 1];
            provider.SetGameMenuButtons(self);
            self.LayoutMenu();
            self.SetMode(provider.GetGameMenuSelectionMode());
            self.TrySetSocialState(self.m_providerStack.Count == 1);
            if (a_andSelect) self.Select(true);
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "AddSocials")]
        public static void AddSocials(UIV_GameMenu self) {
            if (!Sku.ShowSocials) return;
            self.AddButton(Small.Twitter);
            self.AddButton(Small.TikTok);
            self.AddButton(Small.Discord);
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "Select")]
        public static void Select(UIV_GameMenu self, bool a_recalculateNavigation) {
            if (a_recalculateNavigation) self.SetNavigation();
            if (self.m_activePanel != null) { self.m_activePanel.Select(); return; }
            if (self.m_activeSelection != null) { self.m_activeSelection.Select(true); return; }
            self.m_menuSelectionGroup.ResumeSelection();
        }

        // Orders the label buttons group by group, with a separator after every non-empty group but the last.
        [Restores("Core.UI.GameMenu.UIV_GameMenu", "LayoutMenu")]
        public static void LayoutMenu(UIV_GameMenu self) {
            for (int g = 0; g < self.m_groups.Length; g++) {
                bool any = false;
                foreach (var id in self.m_groups[g].Buttons) {
                    if (!self.TryGetActiveButton(id, out var label)) continue;
                    label.RectTransform.SetAsLastSibling();
                    any = true;
                }
                if (any && g < self.m_groups.Length - 1) self.AddSeparator();
            }
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "AddSeparator")]
        public static void AddSeparator(UIV_GameMenu self) => self.m_separatorPool.Get(self.m_buttonContainer).transform.SetAsLastSibling();

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "GetDef")]
        public static bool GetLabelDef(UIV_GameMenu self, Label a_key, out int a_index) {
            for (int i = 0; i < self.m_largeButtonDefs.Length; i++) {
                var def = self.m_largeButtonDefs[i];
                if (def.Type == a_key && !def.Disabled) { a_index = i; return true; }
            }
            a_index = -1;
            return false;
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "GetDef")]
        public static bool GetSmallDef(UIV_GameMenu self, Small a_key, out int a_index) {
            for (int i = 0; i < self.m_smallButtonDefs.Length; i++) {
                var def = self.m_smallButtonDefs[i];
                if (def.Type == a_key && !def.Disabled) { a_index = i; return true; }
            }
            a_index = -1;
            return false;
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "GetButton")]
        public static UIV_LabelButton GetButton(UIV_GameMenu self, UIV_LabelButton a_buttonPrefabIn) {
            var button = self.m_parent.CreatePooledChild(a_buttonPrefabIn, (Transform)self.m_buttonContainer);
            button.SetPrefab(a_buttonPrefabIn);
            button.OnSubmitted.AddListener(self.EVENT_OnButtonSubmitted);
            return button;
        }

        // In toggle mode the submitted button stays highlighted until another one is submitted.
        [Restores("Core.UI.GameMenu.UIV_GameMenu", "EVENT_OnButtonSubmitted")]
        public static void EVENT_OnButtonSubmitted(UIV_GameMenu self, UIV_ButtonWrapper a_obj) {
            if (self.m_mode != UIV_GameMenu.EMode.Toggle) return;
            if (self.m_activeSelection != null) self.m_activeSelection.Toggle(false);
            self.m_activeSelection = a_obj;
            self.m_activeSelection.Toggle(true);
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "AddButton")]
        public static void AddButtonText(UIV_GameMenu self, LocalizedString a_string, Action<UIV_ButtonWrapper> a_callback) {
            var button = self.GetButton(self.m_labelPrefab);
            button.SetLabel(a_string);
            button.OnSubmitted.AddListener(a_callback);
            self.m_buttonVisuals.Add(button);
            self.m_buttonData.Add(-1);
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "AddButton")]
        public static void AddButtonCallback(UIV_GameMenu self, Label a_id, Action<UIV_ButtonWrapper> a_callback) {
            if (!self.GetDef(a_id, out int index)) return;
            var def = self.m_largeButtonDefs[index];
            var button = self.GetButton(def.m_overridePrefab != null ? def.m_overridePrefab : self.m_labelPrefab);
            button.SetLabel(def.Title);
            button.OnSubmitted.AddListener(a_callback);
            self.m_buttonVisuals.Add(button);
            self.m_buttonData.Add(index);
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "AddButton")]
        public static void AddButtonSmall(UIV_GameMenu self, Small a_id) {
            if (!self.GetDef(a_id, out int index)) return;
            var def = self.m_smallButtonDefs[index];
            var button = self.m_parent.CreatePooledChild(self.m_spritePrefab, (Transform)self.m_socialsButtonContainer);
            button.m_image.sprite = def.Sprite;
            button.OnSubmitted.AddListener(self.OnSocialButtonPressed);
            self.m_socialButtonVisuals.Add(button);
            self.m_smallButtonData.Add(index);
        }

        // Without a callback the button runs the UnityEvent configured on its definition.
        [Restores("Core.UI.GameMenu.UIV_GameMenu", "AddButton")]
        public static void AddButtonDefault(UIV_GameMenu self, Label a_id) {
            if (!self.GetDef(a_id, out int index)) return;
            var def = self.m_largeButtonDefs[index];
            var button = self.GetButton(def.m_overridePrefab != null ? def.m_overridePrefab : self.m_labelPrefab);
            button.SetLabel(def.Title);
            button.OnSubmitted.AddListener(self.OnButtonPressed);
            self.m_buttonVisuals.Add(button);
            self.m_buttonData.Add(index);
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "TryGetActiveButton")]
        public static bool TryGetActiveButton(UIV_GameMenu self, Label a_id, out UIV_LabelButton a_label) {
            a_label = null;
            if (!self.GetDef(a_id, out int index)) return false;
            int visual = self.m_buttonData.IndexOf(index);
            if (visual == -1) return false;
            a_label = self.m_buttonVisuals[visual];
            return true;
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "OnButtonPressed")]
        public static void OnButtonPressed(UIV_GameMenu self, UIV_ButtonWrapper a_obj) {
            int visual = self.m_buttonVisuals.IndexOf((UIV_LabelButton)a_obj);
            self.m_largeButtonDefs[self.m_buttonData[visual]].DefaultEvent?.Invoke();
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "OnSocialButtonPressed")]
        public static void OnSocialButtonPressed(UIV_GameMenu self, UIV_ButtonWrapper a_obj) {
            int visual = self.m_socialButtonVisuals.IndexOf((UIV_ImageButton)a_obj);
            self.m_smallButtonDefs[self.m_smallButtonData[visual]].DefaultEvent?.Invoke();
        }

        // Returns every button to its pool. m_smallButtonData is not cleared by the native code.
        [Restores("Core.UI.GameMenu.UIV_GameMenu", "ClearButtons")]
        public static void ClearButtons(UIV_GameMenu self) {
            self.m_menuSelectionGroup.PrevSelectedObject = null;
            if (self.m_activeSelection != null) {
                var manager = Selection;
                var playerId = self.OwnerPlayerId;
                var buttonObject = self.m_activeSelection.Button.gameObject;
                manager.Get(playerId).ClearSelectedObject(buttonObject);
                self.m_activeSelection = null;
            }
            foreach (var button in self.m_buttonVisuals) {
                button.OnSubmitted.Clear();
                button.m_toggled = false;
                button.RefreshToggleState();
                self.m_parent.ReturnPooledChild(button.a_prefabRef, button);
            }
            foreach (var button in self.m_socialButtonVisuals) {
                button.OnSubmitted.Clear();
                button.m_toggled = false;
                button.RefreshToggleState();
                self.m_parent.ReturnPooledChild(self.m_spritePrefab, button);
            }
            self.m_separatorPool.ReturnAll();
            self.TrySetSocialState(false);
            self.m_buttonData.Clear();
            self.m_buttonVisuals.Clear();
            self.m_socialButtonVisuals.Clear();
        }

        // The last active social button in the row (searched from the right).
        [Restores("Core.UI.GameMenu.UIV_GameMenu", "GetLeftMostSelectable")]
        public static Selectable GetLeftMostSelectable(UIV_GameMenu self) {
            for (int i = self.m_socialsButtonContainer.transform.childCount - 1; i >= 0; i--) {
                var child = self.m_socialsButtonContainer.transform.GetChild(i);
                if (child.gameObject.activeSelf) return child.GetComponent<UIV_ImageButton>().Button;
            }
            return null;
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "GetTopMostSelectable")]
        public static Selectable GetTopMostSelectable(UIV_GameMenu self) {
            foreach (var group in self.m_groups)
                foreach (var id in group.Buttons)
                    if (self.TryGetActiveButton(id, out var label)) return label.Button;
            return null;
        }

        // Label buttons form a vertical column, social buttons a horizontal row; both are linked to
        // each other. The native code uses pooled lists here; plain lists behave the same.
        [Restores("Core.UI.GameMenu.UIV_GameMenu", "SetNavigation")]
        public static void SetNavigation(UIV_GameMenu self) {
            var vertical = new List<Selectable>();
            var horizontal = new List<Selectable>();
            foreach (var group in self.m_groups)
                foreach (var id in group.Buttons)
                    if (self.TryGetActiveButton(id, out var label)) vertical.Add(label.Button);
            UINavigationHelper.VerticalNavigation<Selectable>(vertical, 1, true);
            for (int i = self.m_socialButtonVisuals.Count - 1; i >= 0; i--) horizontal.Add(self.m_socialButtonVisuals[i].Button);
            UINavigationHelper.HorizontalNavigation<Selectable>(horizontal);
            if (horizontal.Count <= 0 || self.m_buttonData.Count <= 0) return;
            var leftMost = self.GetLeftMostSelectable();
            foreach (var selectable in vertical) UINavigationHelper.Connect(selectable, leftMost, UINavigationHelper.EDirection.Right, true);
            var top = self.GetTopMostSelectable();
            foreach (var selectable in horizontal) {
                UINavigationHelper.Connect(selectable, top, UINavigationHelper.EDirection.Up, true);
                UINavigationHelper.Connect(selectable, top, UINavigationHelper.EDirection.Down, true);
            }
            UINavigationHelper.Connect(top, leftMost, UINavigationHelper.EDirection.Right, false);
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "ActivatePanel")]
        public static void ActivatePanelOfType<T>(UIV_GameMenu self, bool a_andSelect, Action<UIV_GameMenuPanel> a_customInit) where T : UIV_GameMenuPanel {
            foreach (var panel in self.m_registeredPanels) {
                if (!(panel is T)) continue;
                self.ActivatePanel(panel, a_andSelect, a_customInit);
                return;
            }
            Log.Error((object)string.Format("Unable to find panel {0}", typeof(T)), (UnityEngine.Object)null);
        }

        // Swaps the side panel: the old one is deactivated and dropped as a button provider, the new
        // one is activated, becomes the provider, and sizes the panel area to its contents.
        [Restores("Core.UI.GameMenu.UIV_GameMenu", "ActivatePanel")]
        public static void ActivatePanel(UIV_GameMenu self, UIV_GameMenuPanel a_panel, bool a_andSelect, Action<UIV_GameMenuPanel> a_customInit) {
            if (self.m_activePanel == a_panel) return;
            if (self.m_activePanel != null) {
                self.m_activePanel.Deactivate(true);
                bool refresh = a_panel == null;
                self.m_providerStack.Remove(self.m_activePanel);
                if (refresh) self.RefreshProvider(a_andSelect);
            }
            self.m_activePanel = a_panel;
            if (self.m_activePanel == null) {
                self.m_panel.Deactivate(true);
                self.TrySetSocialState(true);
                return;
            }
            a_customInit?.Invoke(self.m_activePanel);
            self.m_activePanel.Activate(true);
            self.PushProvider(self.m_activePanel, a_andSelect);
            self.m_panel.Activate(true);
            float height = self.m_activePanel.ContentsHeight;
            var rect = self.m_panelContentsRect;
            var size = rect.sizeDelta;
            var parent = rect.parent as RectTransform;
            var parentSize = parent != null ? parent.rect.size : Vector2.zero;   // RectTransform.GetParentSize
            rect.sizeDelta = new Vector2(size.x, height - (rect.anchorMax.y - rect.anchorMin.y) * parentSize.y);
            self.TrySetSocialState(false);
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "DeactivatePanel")]
        public static void DeactivatePanel(UIV_GameMenu self, UIV_GameMenuPanel a_panel) => self.ActivatePanel((UIV_GameMenuPanel)null, false, null);

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "INPUT_NewGame")]
        public static void INPUT_NewGame(UIV_GameMenu self) { }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "INPUT_Continue")]
        public static void INPUT_Continue(UIV_GameMenu self) { }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "INPUT_Quit")]
        public static void INPUT_Quit(UIV_GameMenu self) {
            if (Sku.ShowExitSplash && PlayerPrefs.GetInt("HasSubscribedToNewsletter", 0) != 1) {
                IUIStack.OpenPrimary<UIMenu_ExitSplash>(null);
                return;
            }
            Application.Quit();
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "INPUT_Credits")]
        public static void INPUT_Credits(UIV_GameMenu self) => IUIStack.OpenPrimary<UIMenu_Credits>(null);

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "INPUT_Load")]
        public static void INPUT_Load(UIV_GameMenu self) {
            if (self.m_activePanel is UIV_LoadSavePanel open && open.m_mode != UIV_LoadSavePanel.EMode.Load)
                self.ActivatePanel((UIV_GameMenuPanel)null, false, null);
            self.ActivatePanel<UIV_LoadSavePanel>(true, p => {
                var panel = (UIV_LoadSavePanel)p;
                panel.m_mode = UIV_LoadSavePanel.EMode.Load;
                panel.Refresh();
            });
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "INPUT_Save")]
        public static void INPUT_Save(UIV_GameMenu self) {
            if (self.m_activePanel is UIV_LoadSavePanel open && open.m_mode != UIV_LoadSavePanel.EMode.Save)
                self.ActivatePanel((UIV_GameMenuPanel)null, false, null);
            self.ActivatePanel<UIV_LoadSavePanel>(true, p => {
                var panel = (UIV_LoadSavePanel)p;
                panel.m_mode = UIV_LoadSavePanel.EMode.Save;
                panel.Refresh();
            });
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "INPUT_OnProfilePressed")]
        public static void INPUT_OnProfilePressed(UIV_GameMenu self) {
            if (self.m_activePanel is UIV_TownSelectPanel) {
                self.ActivatePanel((UIV_GameMenuPanel)null, false, null);
                return;
            }
            self.ActivatePanel<UIV_TownSelectPanel>(true, null);
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "INPUT_Options")]
        public static void INPUT_Options(UIV_GameMenu self) => IUIStack.OpenPrimary<UIMenu_Options>(null);

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "INPUT_Feedback")]
        public static void INPUT_Feedback(UIV_GameMenu self) {
            if (Sku.EnableFeedback) IUIStack.OpenPrimary<UIMenu_Feedback>(null);
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "INPUT_Help")]
        public static void INPUT_Help(UIV_GameMenu self) => IUIStack.OpenPrimary<UIMenu_Help>(null);

        // Only from the pause menu while the runtime is ready.
        [Restores("Core.UI.GameMenu.UIV_GameMenu", "INPUT_Unstuck")]
        public static void INPUT_Unstuck(UIV_GameMenu self) {
            if (!(self.m_parent is UIMenu_Pause)) return;
            if (RuntimeManager.__bf_RuntimeState(SingletonManager<RuntimeManager>.Instance) != RuntimeManager.ERuntimeState.Ready) return;
            CMD_Unstuck.Run(self.OwnerActorId);
            SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_Run>();
        }

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "INPUT_JoinMP")]
        public static void INPUT_JoinMP(UIV_GameMenu self) => IUIStack.OpenPrimary<UIMenu_JoinGame>(null);

        // NOT RESTORED: INPUT_Wishlist / INPUT_OpenURL open the Steam overlay through
        // com.rlabrecque.steamworks.net.dll, which is disabled for the Editor in this project.

        [Restores("Core.UI.GameMenu.UIV_GameMenu", "INPUT_OnRoadmapPressed")]
        public static void INPUT_OnRoadmapPressed(UIV_GameMenu self, UIV_ButtonWrapper a_obj) => IUIStack.OpenPrimary<UIMenu_Roadmap>(null);
    }
}
