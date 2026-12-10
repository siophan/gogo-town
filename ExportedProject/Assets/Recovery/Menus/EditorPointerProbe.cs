#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace GGT.Recovery.Menus {
    // Interactive Editor only (not batch mode): logs what the UI input path sees from the real mouse,
    // so "clicks do nothing" can be diagnosed from Logs/Editor.log. Every 3 s: frame count, focus,
    // mouse position and the top UI hit; on every left press: the top hits and the selection.
    public class EditorPointerProbe : MonoBehaviour {
        float m_next;
        int m_lastFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install() {
            if (Application.isBatchMode) return;
            var host = new GameObject("[Recovery] EditorPointerProbe");
            DontDestroyOnLoad(host);
            host.AddComponent<EditorPointerProbe>();
        }

        static string PathOf(Transform t) {
            if (t == null) return "<null>";
            var parts = new List<string>();
            for (; t != null && parts.Count < 4; t = t.parent) parts.Add(t.name);
            parts.Reverse();
            return string.Join("/", parts);
        }

        static string TopHits(Vector2 pos, int max) {
            var es = EventSystem.current ?? FindAnyObjectByType<EventSystem>();
            if (es == null) return "no EventSystem";
            var hits = new List<RaycastResult>();
            es.RaycastAll(new PointerEventData(es) { position = pos }, hits);
            var parts = new List<string>();
            for (int i = 0; i < hits.Count && i < max; i++) parts.Add(PathOf(hits[i].gameObject.transform));
            return hits.Count + " [" + string.Join(" ; ", parts) + "]";
        }

        static string CursorState() {
            var sb = new System.Text.StringBuilder();
            sb.Append("lock=").Append(Cursor.lockState).Append(" visible=").Append(Cursor.visible);
            try {
                var input = Core.Managers.SingletonManager<Core.Input.InputManager>.Instance;
                var mm = input != null ? input.MouseModule : null;
                if (mm == null) sb.Append(" mouseModule=<null>");
                else sb.Append(" mm.enabled=").Append(mm.m_enabled).Append(" mm.focused=").Append(mm.m_focused)
                       .Append(" mm.idle=").Append(mm.m_mouseIdle).Append(" mm.locked=").Append(mm.IsCursorLocked)
                       .Append(" mm.force=").Append(mm.ForceShowCursor != null && mm.ForceShowCursor.GetValue())
                       .Append(" mm.sysMouse=").Append(mm.SystemMouse != null ? mm.SystemMouse.name : "<null>");
                var ui = Core.Managers.SingletonManager<Core.UI.UIManager>.Instance;
                if (ui != null) {
                    sb.Append(" ui.mouse=").Append(ui.HasMouseInteraction);
                    var st = ui.m_primaryStack;
                    sb.Append(" primary.focus=").Append(st != null && st.m_focusMenu ? st.m_focusMenu.GetType().Name + "(mouse=" + st.m_focusMenu.m_hasMouseInteraction + ")" : "<none>");
                }
            } catch (System.Exception e) { sb.Append(" err=").Append(e.GetType().Name).Append(':').Append(e.Message); }
            return sb.ToString();
        }

        void Update() {
            var mouse = Mouse.current;
            var es = EventSystem.current ?? FindAnyObjectByType<EventSystem>();
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) {
                var pos = mouse.position.ReadValue();
                Debug.Log("[Recovery] Probe click at " + pos + " frame=" + Time.frameCount + " hits=" + TopHits(pos, 3)
                          + " selected=" + (es && es.currentSelectedGameObject ? PathOf(es.currentSelectedGameObject.transform) : "<none>")
                          + " overUI=" + (es && es.IsPointerOverGameObject()));
            }
            if (Time.realtimeSinceStartup < m_next) return;
            m_next = Time.realtimeSinceStartup + 3f;
            Debug.Log("[Recovery] Probe frame=" + Time.frameCount + " (+" + (Time.frameCount - m_lastFrame) + ") focused=" + Application.isFocused
                      + " timeScale=" + Time.timeScale
                      + " mouse=" + (mouse != null ? mouse.position.ReadValue().ToString() + (mouse.enabled ? "" : "(disabled)") : "<none>")
                      + " screen=" + Screen.width + "x" + Screen.height
                      + " es=" + (es ? es.name + (es.isActiveAndEnabled ? "" : "(off)") + " module=" + (es.currentInputModule ? es.currentInputModule.GetType().Name : "<null>") : "<none>")
                      + " hover=" + (mouse != null ? TopHits(mouse.position.ReadValue(), 1) : "-")
                      + " " + CursorState());
            m_lastFrame = Time.frameCount;
        }
    }
}
#endif
