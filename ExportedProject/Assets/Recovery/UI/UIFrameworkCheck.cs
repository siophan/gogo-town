using System;
using System.Collections;
using System.Linq;
using System.Text;
using Core.Input.Wrapper;
using Core.Managers;
using Core.UI;
using Core.UISelection;
using Core.UISelection.Modules;
using Core.UI.Selectables;
using Core.UI.Selectables.Handlers;
using UnityEngine;
using MC = Core.UI.UIMenuController;
using TState = Core.UI.UIBehaviour.ETransitioningState;

namespace GGT.Recovery.UI {
    // Play-mode check for the restored UI framework: opens and closes real menu prefabs through
    // UIManager.Open / UIManager.Close and records the resulting state. Started by RecoveryProbe.
    public class UIFrameworkCheck : MonoBehaviour {
        public static readonly StringBuilder Report = new StringBuilder("not run\n");
        public static bool Started, Finished;
        static readonly string[] Candidates = { "UIMenu_Credits", "UIMenu_Roadmap", "UIMenu_WhatsNew", "UIMenu_Help" };
        int passed, failed;

        public static void Begin() {
            if (Started) return;
            Started = true;
            Report.Clear();
            var host = new GameObject("[Recovery] UIFrameworkCheck");
            DontDestroyOnLoad(host);
            host.AddComponent<UIFrameworkCheck>();
        }

        void Expect(string label, bool ok, string detail) {
            if (ok) passed++; else failed++;
            Report.AppendLine((ok ? "  PASS " : "  FAIL ") + label + " : " + detail);
        }

        static string Describe(MC menu, UIStack stack, UILayer layer) {
            if (menu is null) return "<null>";
            if (!menu) return "<destroyed>";
            var group = menu.GetComponent<CanvasGroup>();
            return "isOpen=" + MC.__bf_IsOpen(menu) + " active=" + menu.m_active + " focus=" + menu.m_focus +
                   " stackFocus=" + (stack.m_focusMenu == menu) + " inLayer=" + (layer.Menus.Contains(menu) || layer.LayerMenuInstance == menu) +
                   " pooled=" + layer.PooledMenus.Contains(menu) + " goActive=" + menu.gameObject.activeInHierarchy + " self=" + menu.gameObject.activeSelf +
                   " inactiveAncestor=" + InactiveAncestor(menu.transform) + " canvasVis=" + menu.ControlVisibilityFromCanvas +
                   " alpha=" + (group ? group.alpha.ToString("0.00") : "n/a");
        }

        static string InactiveAncestor(Transform t) {
            for (t = t.parent; t != null; t = t.parent) if (!t.gameObject.activeSelf) return t.name;
            return "none";
        }

        bool Try(string label, Action action) {
            try { action(); return true; }
            catch (Exception e) { failed++; Report.AppendLine("  FAIL " + label + " threw: " + e); return false; }
        }

        IEnumerator Start() {
            UIManager ui = null; UIStack stack = null;
            if (!Try("locate UIManager", () => {
                ui = UIManager.Instance;
                Report.AppendLine("UIManager=" + (ui ? ui.name : "<null>") + " menus=" + ui.m_registry.m_menus.Count +
                                  " primaryLayers=" + ui.m_primaryStack.m_layers.Count + " playerStacks=" + ui.m_playerStacks.Count);
            })) { Finish(); yield break; }

            // Native front end, driven in batch mode by Menus.FrontEndAutoEnter before the town loaded.
            Report.AppendLine("FRONT END");
            if (!GGT.Recovery.Menus.FrontEndAutoEnter.Ran) Expect("front end driven", false, "FrontEndAutoEnter did not run");
            foreach (var (label, ok, detail) in GGT.Recovery.Menus.FrontEndAutoEnter.Results) Expect(label, ok, detail);

            foreach (var name in Candidates) {
                Type type = null; MC prefab = null; MC menu = null; UILayer layer = null;
                Report.AppendLine("MENU " + name);
                if (!Try("resolve", () => {
                    type = ui.m_registry.m_menus.FirstOrDefault(t => t.Name == name);
                    if (type == null) throw new InvalidOperationException("not registered");
                    prefab = ui.m_registry.GetMenu(type);
                    var player = prefab.m_layer.IsGlobal ? (ELocalPlayerId)(-1) : (ELocalPlayerId)0;
                    stack = ui.GetStackForPlayer(player);
                    layer = stack.GetLayer(prefab.m_layer);
                    Report.AppendLine("  type=" + prefab.m_type + " layer=" + prefab.m_layer.name + " global=" + prefab.m_layer.IsGlobal +
                                      " stackShared=" + stack.m_isShared + " layerFound=" + (layer != null));
                    if (layer == null) throw new InvalidOperationException("layer missing on stack");
                })) continue;

                var target = prefab.m_layer.IsGlobal ? (ELocalPlayerId)(-1) : (ELocalPlayerId)0;
                if (!Try("open", () => { menu = ui.Open(type, null, target); })) continue;
                Report.AppendLine("  after Open        : " + Describe(menu, stack, layer));
                Expect("open returns instance", menu, menu ? menu.name : "null");
                yield return new WaitForSecondsRealtime(2f);
                Report.AppendLine("  after 2 seconds   : " + Describe(menu, stack, layer));
                Try("opened state", () => {
                    Expect("IsOpen", MC.__bf_IsOpen(menu), MC.__bf_IsOpen(menu).ToString());
                    Expect("active==True", menu.m_active == TState.True, menu.m_active.ToString());
                    Expect("IsMenuActive", stack.IsMenuActive(type, false), "stack.IsMenuActive");
                    Expect("GetTopInstance", stack.GetTopInstance(type) == menu, "same instance");
                });

                var first = menu;
                if (!Try("close", () => ui.Close(menu))) continue;
                Report.AppendLine("  after Close       : " + Describe(menu, stack, layer));
                yield return new WaitForSecondsRealtime(2f);
                Report.AppendLine("  after 2 seconds   : " + Describe(menu, stack, layer));
                Try("closed state", () => {
                    if (prefab.m_type == MC.EType.InstancedMenu) { Expect("instanced menu destroyed", !menu, (!menu).ToString()); return; }
                    Expect("!IsOpen", !MC.__bf_IsOpen(menu), MC.__bf_IsOpen(menu).ToString());
                    Expect("active==False", menu.m_active == TState.False, menu.m_active.ToString());
                    Expect("pooled", layer.PooledMenus.Contains(menu), "PooledMenus");
                    Expect("!IsMenuActive", !stack.IsMenuActive(type, false), "stack.IsMenuActive");
                });

                if (prefab.m_type != MC.EType.InstancedMenu) {
                    if (!Try("reopen", () => { menu = ui.Open(type, null, target); })) continue;
                    Expect("reopen reuses pooled instance", menu == first, (menu == first).ToString());
                    yield return new WaitForSecondsRealtime(1f);
                    Try("reclose", () => ui.Close(menu));
                    yield return new WaitForSecondsRealtime(1f);
                    Report.AppendLine("  after reopen/close: " + Describe(menu, stack, layer));
                }
            }
            Try("selection", SelectionChecks);
            Try("buttons", ButtonChecks);
            Finish();
        }

        // Restored buttons: UIS_Button + UIVisualButton + a TransitionCanvasAlphaHandler on throw-away
        // objects, driven through pointer events and the selection system.
        void ButtonChecks() {
            Report.AppendLine("BUTTONS");
            var manager = SingletonManager<SelectionManager>.Instance;
            var selection = manager.Get(ELocalPlayerId.Primary);
            var events = selection.EventSystem;
            var originalModule = selection.ActiveModule;
            var controller = selection.m_selectionModules.First(m => m is ControllerModule);

            var root = new GameObject("[Recovery] ButtonCheck", typeof(RectTransform));
            root.SetActive(false);
            var go = new GameObject("Button", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(root.transform, false);
            var button = go.AddComponent<UIS_Button>();
            var visual = go.AddComponent<UIVisualButton>();
            var highlight = new GameObject("Highlight", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
            highlight.transform.SetParent(go.transform, false);
            var highlight2 = new GameObject("Highlight2", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
            highlight2.transform.SetParent(go.transform, false);
            button.m_highlightTarget = highlight;
            var panel = new GameObject("Panel", typeof(RectTransform), typeof(CanvasGroup));
            panel.transform.SetParent(root.transform, false);
            var handler = panel.AddComponent<TransitionCanvasAlphaHandler>();
            handler.m_selectables = new UnityEngine.UI.Selectable[] { button };
            handler.m_reactToMouseHover = true;
            handler.m_canvas = panel.GetComponent<CanvasGroup>();
            handler.m_horizontalMovement = 50f;

            int submitted = 0, visualSubmitted = 0, hovered = 0, visualSelected = 0; bool lastHover = false, lastDown = false;
            try {
                Expect("button callbacks created", button.OnSubmitted != null && button.OnHover != null && button.OnDown != null, "ctor");
                Expect("visual finds button", visual.Button == button, visual.Button ? visual.Button.name : "null");
                visual.Create(null);
                Expect("visual wired to button", button.OnSubmitted.ListenerCount == 1 && button.OnHover.ListenerCount == 1 && button.OnSelected.ListenerCount == 1,
                       "submit=" + button.OnSubmitted.ListenerCount + " hover=" + button.OnHover.ListenerCount + " selected=" + button.OnSelected.ListenerCount);
                button.OnSubmitted.AddListener(b => submitted++);
                button.OnHover.AddListener((b, on) => { hovered++; lastHover = on; });
                button.OnDown.AddListener((b, on) => lastDown = on);
                visual.OnSubmitted.AddListener(v => visualSubmitted++);
                visual.OnSelected.AddListener((v, on) => { if (on) visualSelected++; });

                selection.ActivateModule(controller);
                root.SetActive(true);
                float baseX = panel.transform.localPosition.x;
                Expect("handler subscribed on enable", !handler.IsSelected && handler.m_activateOnEnable, "selected=" + handler.IsSelected);

                var click = new UnityEngine.EventSystems.PointerEventData(events) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left };
                button.OnPointerClick(click);
                Expect("click submits", submitted == 1 && visualSubmitted == 1, "button=" + submitted + " visual=" + visualSubmitted);
                button.BlockRightClick = true;
                click.button = UnityEngine.EventSystems.PointerEventData.InputButton.Right;
                button.OnPointerClick(click);
                Expect("blocked right click ignored", submitted == 1, submitted.ToString());
                click.button = UnityEngine.EventSystems.PointerEventData.InputButton.Left;

                button.OnPointerEnter(click);
                Expect("hover in", hovered == 1 && lastHover && handler.IsSelected, "hovered=" + hovered + " handler=" + handler.IsSelected);
                Expect("handler slides in from the left", Mathf.Approximately(panel.transform.localPosition.x, baseX - 50f), panel.transform.localPosition.x.ToString("0.0"));
                button.OnPointerExit(click);
                Expect("hover out", hovered == 2 && !lastHover && !handler.IsSelected, "hovered=" + hovered + " handler=" + handler.IsSelected);
                Expect("handler slide resets", Mathf.Approximately(panel.transform.localPosition.x, baseX), panel.transform.localPosition.x.ToString("0.0"));

                button.OnPointerDown(click);
                Expect("pointer down", button.IsDown && lastDown, button.IsDown.ToString());
                button.OnPointerUp(click);
                Expect("pointer up", !button.IsDown && !lastDown, button.IsDown.ToString());
                manager.ClearSelection(ELocalPlayerId.Primary);

                visualSelected = 0;
                visual.Select(false);
                Expect("visual.Select selects button", events.currentSelectedGameObject == go, Name(events.currentSelectedGameObject));
                Expect("button OnSelect reaches visual", visualSelected == 1, visualSelected.ToString());
                Expect("handler follows selection", handler.IsSelected, handler.IsSelected.ToString());
                Expect("selection state is Selected", SelectableAccess.CurrentSelectionState(button) == SelectableAccess.Selected, SelectableAccess.CurrentSelectionState(button).ToString());
                for (int i = 0; i < 3; i++) button.LateUpdate();
                Expect("highlight fades in while selected", highlight.color.a > 0f || Time.unscaledDeltaTime == 0f,
                       "alpha=" + highlight.color.a.ToString("0.000") + " dt=" + Time.unscaledDeltaTime.ToString("0.000"));
                // All of this runs inside one frame, so unscaledDeltaTime barely moves the timer; push it
                // past the end instead. The native code stores the unclamped timer and clamps the alpha.
                button.m_selTimer = 5f;
                button.LateUpdate();
                Expect("highlight clamps at 1", Mathf.Approximately(highlight.color.a, 1f) && button.m_selTimer >= 5f,
                       "alpha=" + highlight.color.a.ToString("0.000") + " timer=" + button.m_selTimer.ToString("0.00"));
                button.SetHighlight(highlight2);
                Expect("SetHighlight moves a fully shown highlight", highlight.color.a == 0f && !highlight.gameObject.activeSelf && Mathf.Approximately(highlight2.color.a, 1f) && highlight2.gameObject.activeSelf,
                       "old=" + highlight.color.a.ToString("0.00") + " new=" + highlight2.color.a.ToString("0.00"));
                // PlayerSelection.ClearSelection raises no change event in the native code either, so
                // move the selection to another object to see the handler drop it.
                var other = new GameObject("Other", typeof(RectTransform), typeof(UnityEngine.UI.Button));
                other.transform.SetParent(root.transform, false);
                manager.SetSelectedObject(ELocalPlayerId.Primary, other, false);
                Expect("selecting another object deselects", !handler.IsSelected && SelectableAccess.CurrentSelectionState(button) != SelectableAccess.Selected,
                       "handler=" + handler.IsSelected + " state=" + SelectableAccess.CurrentSelectionState(button));
                manager.ClearSelection(ELocalPlayerId.Primary);
                button.LateUpdate();
                Expect("highlight hidden when not selected", highlight2.color.a == 0f, highlight2.color.a.ToString("0.000"));

                button.m_visual = visual;
                visual.m_active = TState.False;
                button.TriggerOnSubmit();
                Expect("hidden visual blocks submit", submitted == 1, submitted.ToString());
                visual.m_active = TState.True;
                button.TriggerOnSubmit();
                Expect("visible visual allows submit", submitted == 2, submitted.ToString());

                int hoverListeners = button.OnHover.ListenerCount;
                root.SetActive(false);
                Expect("handler unsubscribed on disable", hoverListeners == 3 && button.OnHover.ListenerCount == 2,
                       "before=" + hoverListeners + " after=" + button.OnHover.ListenerCount);

                visual.OnReturnToPoolInternal();
                Expect("return to pool clears callbacks", button.OnSubmitted.ListenerCount == 0 && visual.OnSubmitted.ListenerCount == 0 && !button.BlockRightClick,
                       "button=" + button.OnSubmitted.ListenerCount + " visual=" + visual.OnSubmitted.ListenerCount);
            } finally {
                manager.ClearSelection(ELocalPlayerId.Primary);
                selection.ActiveModule?.Deactivate();
                PlayerSelection.__bf_ActiveModule(selection) = null;
                if (originalModule != null) selection.ActivateModule(originalModule);
                DestroyFixture(root);
            }
        }

        // Restored selection system: drives SelectionManager / PlayerSelection / the two modules /
        // UISelectionGroup against throw-away buttons and checks what the EventSystem ends up with.
        void SelectionChecks() {
            Report.AppendLine("SELECTION");
            var manager = SingletonManager<SelectionManager>.Instance;
            var selection = manager.Get(ELocalPlayerId.None);
            var events = selection.EventSystem;
            var modules = selection.m_selectionModules;
            Report.AppendLine("  controlType=" + selection.m_wrapperLocal.ActiveControllerType + " activeModule=" + (selection.ActiveModule?.Name ?? "<none>") +
                              " modules=" + string.Join(",", modules.Select(m => m.Name)) + " eventSystem=" + (events ? events.name : "<null>"));
            Expect("module types resolved", modules.Count == 2 && modules.Any(m => m is ControllerModule) && modules.Any(m => m is MKBModule), modules.Count.ToString());
            Expect("event system present", events, events ? events.GetType().Name : "null");

            var originalModule = selection.ActiveModule;
            var root = new GameObject("[Recovery] SelectionCheck", typeof(RectTransform));
            GameObject MakeButton(string name) {
                var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Button));
                go.transform.SetParent(root.transform, false);
                return go;
            }
            var a = MakeButton("A"); var b = MakeButton("B");
            int fired = 0; GameObject firedPrev = null, firedNew = null;
            Action<ELocalPlayerId, GameObject, GameObject> listener = (id, prev, cur) => { fired++; firedPrev = prev; firedNew = cur; };
            manager.OnSelectionChanged.AddListener(listener);
            try {
                var controller = modules.First(m => m is ControllerModule);
                var mkb = modules.First(m => m is MKBModule);
                selection.ActivateModule(controller);
                Expect("controller module active", selection.ActiveModule == controller && controller.Active && !mkb.Active, "active=" + selection.ActiveModule?.Name);
                // Activating resumes whatever the module last had (the front-end menu selected its
                // buttons through it), which raises its own change event; count from here.
                Report.AppendLine("  resumed on activate: " + Name(firedNew) + " events=" + fired);
                fired = 0; firedPrev = firedNew = null;

                manager.SetSelectedObject(ELocalPlayerId.Primary, a, false);
                Expect("select A: module", controller.CurrentSelectedObject == a, Name(controller.CurrentSelectedObject));
                Expect("select A: EventSystem", events.currentSelectedGameObject == a, Name(events.currentSelectedGameObject));
                Expect("select A: OnSelectionChanged", fired == 1 && firedNew == a, "fired=" + fired + " new=" + Name(firedNew));
                Expect("IsSelected / indexer", manager.IsSelected(ELocalPlayerId.Primary, a) && manager[ELocalPlayerId.Primary] == a, Name(manager[ELocalPlayerId.Primary]));

                var group = new UISelectionGroup(ELocalPlayerId.Primary, (RectTransform)root.transform, true);
                manager.SetSelectedObject(ELocalPlayerId.Primary, b, false);
                Expect("select B: prev reported", fired == 2 && firedPrev == a && firedNew == b, "fired=" + fired + " prev=" + Name(firedPrev));
                Expect("group remembers B", group.PrevSelectedObject == b && group.IsActive, Name(group.PrevSelectedObject));
                manager.ClearSelection(ELocalPlayerId.Primary);
                Expect("clear selection", events.currentSelectedGameObject == null && controller.CurrentSelectedObject == null, Name(events.currentSelectedGameObject));
                Expect("group inactive after clear", !group.IsActive && group.PrevSelectedObject == b, Name(group.PrevSelectedObject));
                group.ResumeSelection();
                Expect("group resumes B", events.currentSelectedGameObject == b, Name(events.currentSelectedGameObject));
                group.ClearPrevious();
                manager.ClearSelection(ELocalPlayerId.Primary);
                group.ResumeSelection();
                Expect("group falls back to first selectable", events.currentSelectedGameObject == a, Name(events.currentSelectedGameObject));
                group.DeregisterEvents();

                selection.ActivateModule(mkb);
                Expect("mouse module clears selection on activate", selection.ActiveModule == mkb && events.currentSelectedGameObject == null, Name(events.currentSelectedGameObject));
                selection.HoverObject(b);
                Expect("mouse hover selects", events.currentSelectedGameObject == b && mkb.CurrentSelectedObject == b, Name(events.currentSelectedGameObject));
                manager.ClearSelectedObject(ELocalPlayerId.Primary, b);
                Expect("mouse leave deselects", events.currentSelectedGameObject == null, Name(events.currentSelectedGameObject));

                var pause = selection.PauseState.Set(true);
                manager.SetSelectedObject(ELocalPlayerId.Primary, a, false);
                Expect("paused: selection ignored", events.currentSelectedGameObject == null && !events.sendNavigationEvents, Name(events.currentSelectedGameObject));
                selection.PauseState.Remove(pause);
                Expect("unpaused: navigation events back on", events.sendNavigationEvents && !selection.IsPaused, events.sendNavigationEvents.ToString());
            } finally {
                manager.OnSelectionChanged.RemoveListener(listener);
                manager.ClearSelection(ELocalPlayerId.Primary);
                selection.ActiveModule?.Deactivate();
                PlayerSelection.__bf_ActiveModule(selection) = null;
                if (originalModule != null) selection.ActivateModule(originalModule);
                DestroyFixture(root);
            }
        }

        // Dispose only test-owned animations before deferred GameObject destruction. Real DOTween
        // now executes these animations; leaving them alive would pollute the next frame's scene log.
        static void DestroyFixture(GameObject root) {
            if (!root) return;
            root.SetActive(false);
            int killed = 0;
            foreach (var component in root.GetComponentsInChildren<Component>(true))
                if (component) killed += DG.Tweening.DOTween.Kill(component, false);
            Report.AppendLine("fixture tween cleanup=" + killed + " root=" + root.name);
            Destroy(root);
        }

        static string Name(GameObject go) => go ? go.name : "<null>";

        void Finish() {
            Report.Insert(0, "RESULT " + (failed == 0 && passed > 0 ? "PASS" : "FAIL") + " passed=" + passed + " failed=" + failed + "\n");
            Finished = true;
        }
    }
}
