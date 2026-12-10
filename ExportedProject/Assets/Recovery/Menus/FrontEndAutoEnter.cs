using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Core.Managers;
using Core.Saving;
using Core.States;
using Core.UI;
using Core.UI.Menus.FrontEnd;
using Core.UI.Menus.TownCreate;
using Core.Managers.Common;
using UnityEngine;
using UnityEngine.UI;
using MC = Core.UI.UIMenuController;
using CMenu = Core.UI.Customisation.UIMenu_Customisation;
using CSH = Core.UI.Customisation.CustomisationSequenceHelper;

namespace GGT.Recovery.Menus {
    // Batch mode only (the Play probe has no user): once the native front end is up, press "New",
    // type the default town name and submit, the way a player would, so the probe reaches the town
    // through the restored menus. What it observes is recorded for UIFrameworkCheck. In the Editor
    // (not batch mode) this does nothing and the menus wait for real input.
    public class FrontEndAutoEnter : MonoBehaviour {
        public static readonly List<(string label, bool ok, string detail)> Results = new List<(string, bool, string)>();
        public static bool Ran;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install() {
            if (!Application.isBatchMode) return;
            var host = new GameObject("[Recovery] FrontEndAutoEnter");
            DontDestroyOnLoad(host);
            host.AddComponent<FrontEndAutoEnter>();
        }

        static void Record(string label, bool ok, string detail) => Results.Add((label, ok, detail));

        static string PathOf(Transform t) {
            if (t == null) return "<null>";
            var parts = new List<string>();
            for (; t != null; t = t.parent) parts.Add(t.name);
            parts.Reverse();
            return string.Join("/", parts);
        }

        // Why does a real mouse click not reach the front-end buttons in the Editor? Log what the
        // UI input path sees for the first button: event systems, player root, module actions,
        // canvas/raycaster and an actual raycast at the button's centre.
        static void LogPointerDiagnostics(Selectable button) {
            var sb = new System.Text.StringBuilder("[Recovery] Pointer diagnostics\n");
            sb.Append("  EventSystem.current=").Append(UnityEngine.EventSystems.EventSystem.current ? PathOf(UnityEngine.EventSystems.EventSystem.current.transform) : "<null>").Append('\n');
            foreach (var es in FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                sb.Append("  ES ").Append(PathOf(es.transform)).Append(" type=").Append(es.GetType().Name)
                  .Append(" enabled=").Append(es.isActiveAndEnabled)
                  .Append(" module=").Append(es.currentInputModule ? es.currentInputModule.GetType().Name : "<null>");
                if (es is UnityEngine.InputSystem.UI.MultiplayerEventSystem mp)
                    sb.Append(" playerRoot=").Append(mp.playerRoot ? PathOf(mp.playerRoot.transform) : "<null>")
                      .Append(" buttonUnderRoot=").Append(mp.playerRoot && button.transform.IsChildOf(mp.playerRoot.transform));
                sb.Append('\n');
            }
            foreach (var m in FindObjectsByType<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                string A(UnityEngine.InputSystem.InputActionReference r) =>
                    r == null || r.action == null ? "<null>" : r.action.actionMap?.name + "/" + r.action.name + (r.action.enabled ? "(on)" : "(off)");
                sb.Append("  Module ").Append(PathOf(m.transform)).Append(" enabled=").Append(m.isActiveAndEnabled)
                  .Append(" asset=").Append(m.actionsAsset ? m.actionsAsset.name : "<null>")
                  .Append(" point=").Append(A(m.point)).Append(" leftClick=").Append(A(m.leftClick))
                  .Append(" submit=").Append(A(m.submit)).Append(" move=").Append(A(m.move)).Append('\n');
            }
            sb.Append("  Button ").Append(PathOf(button.transform)).Append(" interactable=").Append(button.interactable)
              .Append(" active=").Append(button.gameObject.activeInHierarchy).Append('\n');
            var canvas = button.GetComponentInParent<Canvas>();
            if (canvas != null) {
                var root = canvas.rootCanvas;
                sb.Append("  Canvas ").Append(PathOf(root.transform)).Append(" mode=").Append(root.renderMode)
                  .Append(" camera=").Append(root.worldCamera ? root.worldCamera.name : "<null>")
                  .Append(" raycasters=").Append(string.Join(",", root.GetComponentsInChildren<UnityEngine.EventSystems.BaseRaycaster>(true)
                      .Select(r => r.GetType().Name + (r.isActiveAndEnabled ? "" : "(off)")))).Append('\n');
            }
            foreach (var g in button.GetComponentsInParent<CanvasGroup>(true))
                if (!g.blocksRaycasts || !g.interactable || g.alpha <= 0f)
                    sb.Append("  CanvasGroup ").Append(PathOf(g.transform)).Append(" alpha=").Append(g.alpha)
                      .Append(" blocks=").Append(g.blocksRaycasts).Append(" interactable=").Append(g.interactable).Append('\n');
            var es0 = UnityEngine.EventSystems.EventSystem.current ?? FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (es0 != null && canvas != null) {
                var rt = (RectTransform)button.transform;
                var cam = canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
                var screen = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
                var data = new UnityEngine.EventSystems.PointerEventData(es0) { position = screen };
                var hits = new List<UnityEngine.EventSystems.RaycastResult>();
                es0.RaycastAll(data, hits);
                sb.Append("  Raycast at ").Append(screen).Append(" screen=").Append(Screen.width).Append('x').Append(Screen.height)
                  .Append(" hits=").Append(hits.Count).Append('\n');
                foreach (var h in hits.Take(6)) sb.Append("    ").Append(PathOf(h.gameObject.transform)).Append('\n');
            }
            Debug.Log(sb.ToString());
        }

        IEnumerator Start() {
            UIStack stack = null;
            UIMenu_FrontEnd front = null;
            float waited = 0f;
            while (front == null || !MC.__bf_IsOpen(front)) {
                var ui = SingletonManager<UIManager>.Instance;
                stack = ui != null ? ui.m_primaryStack : null;
                front = stack?.GetTopInstance<UIMenu_FrontEnd>();
                waited += Time.unscaledDeltaTime;
                if (waited > 120f) { Record("front end opened", false, "UIMenu_FrontEnd never opened"); yield break; }
                yield return null;
            }
            Ran = true;
            yield return new WaitForSecondsRealtime(1f);

            var menu = front.m_gameMenu;
            var labels = menu.m_buttonVisuals.Select(b => b.CurrentText).ToList();
            Record("front end opened natively", stack.IsMenuActive(typeof(UIMenu_FrontEndBase), false) && stack.IsMenuActive(typeof(UIMenu_FrontEnd), false),
                   "base+menu on primary stack");
            Record("game menu built buttons", labels.Count >= 2 && labels.All(l => !string.IsNullOrEmpty(l)), labels.Count + ": " + string.Join(" | ", labels));
            Record("buttons parented in container", menu.m_buttonVisuals.All(b => b.transform.parent == menu.m_buttonContainer && b.gameObject.activeInHierarchy),
                   "container=" + menu.m_buttonContainer.name);
            if (menu.m_buttonVisuals.Count >= 2) {
                var first = menu.m_buttonVisuals[0].Button; var second = menu.m_buttonVisuals[1].Button;
                var order = menu.m_buttonVisuals.OrderBy(b => b.transform.GetSiblingIndex()).ToList();
                var top = order[0].Button; var next = order[1].Button;
                Record("vertical navigation", top.navigation.mode == Navigation.Mode.Explicit && top.navigation.selectOnDown == next && next.navigation.selectOnUp == top,
                       top.name + " -> " + (top.navigation.selectOnDown ? top.navigation.selectOnDown.name : "<null>"));
            }
            Record("menu remembers a selection group", menu.m_menuSelectionGroup != null && menu.m_providerStack.Count == 1 && menu.m_providerStack[0] == (object)front,
                   "providers=" + menu.m_providerStack.Count);
            if (menu.m_buttonVisuals.Count > 0) LogPointerDiagnostics(menu.m_buttonVisuals[0].Button);

            // "New"
            front.INPUT_OnNewGame(null);
            yield return null;
            var create = stack.GetTopInstance<UIMenu_TownCreate>();
            Record("New opens the town dialog", create != null && MC.__bf_IsOpen(create) && create.m_mode == UIMenu_TownCreate.EMode.Create,
                   create == null ? "<null>" : "open=" + MC.__bf_IsOpen(create) + " mode=" + create.m_mode);
            if (create == null) yield break;
            yield return new WaitForSecondsRealtime(0.5f);

            string name = BootMenus.LocalizedKey("UI/DefaultTownName");
            create.m_textInput.m_inputField.text = name;
            create.EVENT_OnSubmit(null);
            var profile = SingletonManager<LoadSaveManager>.Instance.ActiveTownProfile;
            Record("submit creates a pending profile", profile != null && profile.DisplayName == name && profile.IsPendingProfile,
                   profile == null ? "<null>" : profile.DisplayName + " pending=" + profile.IsPendingProfile + " world=" + (profile.Data ? profile.Data.name : "<null>"));
            var current = SingletonManager<GameManager>.Instance.StateMachine.CurrentState;
            Record("submit enters GameState_Run_In", current is GameState_Run_In, current?.GetType().Name ?? "<null>");
            yield return null;
            Record("front end closed on exit", !stack.IsMenuActive(typeof(UIMenu_FrontEndBase), false), "base active=" + stack.IsMenuActive(typeof(UIMenu_FrontEndBase), false));

            // Customisation stage: wait for the native menu (GameState_Run_In opens it through
            // CustomisationSequenceHelper.OpenMenu), walk its tabs, then confirm the way a player does: cancel
            // jumps to the confirm tab, and the confirm button's handler closes the menu, which runs the native
            // OnCustomisationComplete + LevelChangeSequence. The direct OnCustomisationComplete call is only a
            // fallback (recorded as a failure) so the run still reaches the town.
            float waitedRun = 0f;
            while (!(SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Run)) {
                waitedRun += Time.unscaledDeltaTime;
                if (waitedRun > 180f) yield break;
                yield return null;
            }
            yield return new WaitForSecondsRealtime(2f);
            var players = SingletonManager<Core.Player.PlayerManager>.Instance;
            var wrapper = players.LocalPrimaryPlayerWrapper;
            if (wrapper == null || !CSH.IsOnCustomisationLevel(wrapper.LocalId)) yield break;

            CMenu customise = null;
            float waitedMenu = 0f;
            while (waitedMenu < 15f) {
                customise = FindCustomisationMenu();
                if (customise != null && MC.__bf_IsOpen(customise) && customise.m_active == UIBehaviour.ETransitioningState.True) break;
                waitedMenu += Time.unscaledDeltaTime;
                yield return null;
            }
            bool menuOpen = customise != null && MC.__bf_IsOpen(customise) && customise.m_active == UIBehaviour.ETransitioningState.True;
            Record("customisation menu opened", menuOpen, DescribeCustomisationMenu(customise) + " waited=" + waitedMenu.ToString("0.0") + "s");

            bool completed = true;
            string failure = null;
            if (menuOpen) {
                yield return new WaitForSecondsRealtime(0.5f);
                var tabs = customise.m_tabGroup;
                Record("customisation menu bound to the player", customise.BindTarget == wrapper.ActorId && customise.CustomisationTarget == wrapper.ActorId,
                       "bind=" + customise.BindTarget + " target=" + customise.CustomisationTarget + " player=" + wrapper.ActorId);
                Record("customisation tabs built", tabs.m_tabs.Count >= 2 && tabs.m_tabs[tabs.m_tabs.Count - 1].Data == customise.m_confirmSection,
                       "tabs=" + tabs.m_tabs.Count + " current=" + tabs.m_currentIndex + " focus=" + customise.m_focus);

                // Walk every section tab: each must fill the sub tab strip or the item grid.
                var walked = new List<string>();
                bool walkOk = true;
                string walkFailure = null;
                for (int i = 0; i < tabs.m_tabs.Count - 1; i++) {
                    try { tabs.SetTab(i); }
                    catch (System.Exception e) { walkOk = false; walkFailure = "tab " + i + ": " + e.GetType().Name + ": " + e.Message; Debug.LogException(e); break; }
                    yield return null;
                    int subTabs = customise.m_groupContainer.IsActiveOrTransitioningIn ? customise.m_subTabGroup.m_tabs.Count : 0;
                    int items = customise.m_customisationInventory.m_visuals.Count;
                    var section = (tabs.m_tabs[i].Data as CMenu.TabData)?.Section;
                    walked.Add((section != null ? section.GetType().Name : "?") + ":sub=" + subTabs + ",items=" + items);
                    if (tabs.m_currentIndex != i || (subTabs == 0 && items == 0)) walkOk = false;
                }
                Record("customisation tabs switch", walkOk, walkFailure ?? string.Join(" | ", walked));

                // Cancel never closes this menu: it jumps to the confirm tab.
                try { customise.INPUT_OnCancel(default); }
                catch (System.Exception e) { failure = e.GetType().Name + ": " + e.Message; Debug.LogException(e); }
                yield return null;
                Record("cancel jumps to the confirm tab", failure == null && customise.m_confirmContainer.activeSelf && tabs.m_currentIndex == tabs.m_tabs.Count - 1,
                       failure ?? ("confirmContainer=" + customise.m_confirmContainer.activeSelf + " current=" + tabs.m_currentIndex));

                // The confirm button's own handler.
                failure = null;
                try { customise.EVENT_OnConfirm(customise.m_confirmButton); }
                catch (System.Exception e) { completed = false; failure = e.GetType().Name + ": " + e.Message; Debug.LogException(e); }
                Record("confirm closes the customisation menu", completed && !MC.__bf_IsOpen(customise),
                       failure ?? ("open=" + MC.__bf_IsOpen(customise) + " focus=" + customise.m_focus));
            } else {
                // Fallback: the menu never finished opening.
                try { CSH.OnCustomisationComplete(wrapper.LocalId, wrapper.ActorId); }
                catch (System.Exception e) { completed = false; failure = e.GetType().Name + ": " + e.Message; Debug.LogException(e); }
            }
            Record("customisation complete runs", completed && menuOpen, failure ?? (menuOpen ? "through the menu" : "menu did not open: direct OnCustomisationComplete fallback"));
            float waitedLevel = 0f;
            while (completed && CSH.IsOnCustomisationLevel(wrapper.LocalId) && waitedLevel < 20f) {
                waitedLevel += Time.unscaledDeltaTime;
                yield return null;
            }
            bool left = !CSH.IsOnCustomisationLevel(wrapper.LocalId);
            Record("player leaves the customisation level", left, "waited=" + waitedLevel.ToString("0.0") + "s");
            Debug.Log("[Recovery] Customisation complete: leftCustomisation=" + left + " after " + waitedLevel.ToString("0.0") + "s" + (menuOpen ? " (menu)" : " (fallback)"));

            if (menuOpen && !left) {
                // The menu path did not move the player (already recorded above): do not leave the run stuck here.
                try { CSH.OnCustomisationComplete(wrapper.LocalId, wrapper.ActorId); }
                catch (System.Exception e) { Debug.LogException(e); }
                Debug.Log("[Recovery] Customisation complete: menu confirm had no effect, used the direct fallback");
            } else if (!menuOpen && left && customise != null && MC.__bf_IsOpen(customise)) {
                // A half-opened menu would keep hiding the other layers in the town: close it now that
                // closing can no longer complete the sequence a second time.
                try { wrapper.UIStack.CloseTopInstance(typeof(CMenu), !SingletonManager<UIManager>.Instance.IsPlayerOwnedMenu(typeof(CMenu))); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
        }

        static CMenu FindCustomisationMenu() {
            CMenu found = null;
            foreach (var menu in FindObjectsByType<CMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
                if (MC.__bf_IsOpen(menu)) return menu;
                found = menu;
            }
            return found;
        }

        static string DescribeCustomisationMenu(CMenu menu) {
            if (menu == null) return "no UIMenu_Customisation instance";
            return "open=" + MC.__bf_IsOpen(menu) + " active=" + menu.m_active + " focus=" + menu.m_focus
                 + " tabs=" + (menu.m_tabGroup != null && menu.m_tabGroup.m_tabs != null ? menu.m_tabGroup.m_tabs.Count : -1);
        }
    }
}
