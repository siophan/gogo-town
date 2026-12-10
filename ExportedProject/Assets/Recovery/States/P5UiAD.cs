using Core.GUIVisuals;
using Core.UI.Components;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par5, area "uiA": Core.GUIVisuals.GUIVisualUtils, the immediate-mode drawing helpers (1x1 texture lines,
    // rectangles, boxed text) used by the game's OnGUI overlays. Translated from the native disassembly.
    public static class P5UiAD {
        const string GV = "Core.GUIVisuals.GUIVisualUtils";

        // Lazily built copy of the skin's "label" style: rich text, size 12, padding 5/5/2/2, light grey text.
        [Restores(GV, "get_TextStyle")]
        public static GUIStyle get_TextStyle() {
            if (GUIVisualUtils.__f_s_textStyle() == null) {
                GUIVisualUtils.__f_s_textStyle() = new GUIStyle("label");
                GUIVisualUtils.__f_s_textStyle().richText = true;
                GUIVisualUtils.__f_s_textStyle().fontSize = 12;
                GUIVisualUtils.__f_s_textStyle().padding = new RectOffset(5, 5, 2, 2);
                GUIVisualUtils.__f_s_textStyle().normal.textColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            }
            return GUIVisualUtils.__f_s_textStyle();
        }

        [Restores(GV, "get_OnePixelTexture")]
        public static Texture2D get_OnePixelTexture() {
            if (GUIVisualUtils.__f_s_onePixelTexture() == null)
                GUIVisualUtils.__f_s_onePixelTexture() = new Texture2D(1, 1);
            return GUIVisualUtils.__f_s_onePixelTexture();
        }

        [Restores(GV, "DrawRectangle")]
        public static void DrawRectangle(Rect a_rect, Color a_colour) {
            Color colour = GUI.color;
            GUI.color = a_colour;
            GUI.DrawTexture(a_rect, GUIVisualUtils.OnePixelTexture);
            GUI.color = colour;
        }

        // Outline: top, right, bottom and left edge, each as one line.
        [Restores(GV, "DrawRectangleLines")]
        public static void DrawRectangleLines(Rect a_rect, Color a_colour, float a_width) {
            GUIVisualUtils.DrawLine(new Vector2(a_rect.x, a_rect.y), new Vector2(a_rect.width + a_rect.x, a_rect.y), a_colour, a_width);
            GUIVisualUtils.DrawLine(new Vector2(a_rect.width + a_rect.x, a_rect.y), new Vector2(a_rect.width + a_rect.x, a_rect.height + a_rect.y), a_colour, a_width);
            GUIVisualUtils.DrawLine(new Vector2(a_rect.width + a_rect.x, a_rect.height + a_rect.y), new Vector2(a_rect.x, a_rect.height + a_rect.y), a_colour, a_width);
            GUIVisualUtils.DrawLine(new Vector2(a_rect.x, a_rect.height + a_rect.y), new Vector2(a_rect.x, a_rect.y), a_colour, a_width);
        }

        [Restores(GV, "DrawText")]
        public static void DrawText(string a_text, Vector2 a_position, GUIStyle a_style) {
            GUIVisualUtils.DrawText(new GUIContent(a_text, null, string.Empty), a_position, a_style);
        }

        // Text on a skin box sized to the text.
        [Restores(GV, "DrawText")]
        public static void DrawTextContent(GUIContent a_text, Vector2 a_position, GUIStyle a_style) {
            GUIContent content = new GUIContent(a_text);
            Vector2 size = a_style.CalcSize(content);
            GUI.Box(new Rect(a_position.x, a_position.y, size.x, size.y), GUIContent.none);
            a_style.Draw(new Rect(a_position.x, a_position.y, size.x, size.y), content, false, false, false, false);
        }

        // Line from A to B plus the two arrow-head strokes at B.
        [Restores(GV, "DrawLineArrow")]
        public static void DrawLineArrow(Vector2 a_pointA, Vector2 a_pointB, float arrowLength, Color a_colour, float a_width) {
            GUIVisualUtils.DrawLine(a_pointA, a_pointB, a_colour, a_width);
            Vector2 diff = a_pointB - a_pointA;
            Vector2 normal = diff.normalized;
            Vector2 perp = new Vector2(-normal.y, normal.x);
            Vector2 mid = diff * 0.5f + a_pointA;
            Vector2 left = (perp * diff.magnitude + mid - a_pointB).normalized;
            GUIVisualUtils.DrawLine(a_pointB, left * arrowLength + a_pointB, a_colour, a_width);
            Vector2 right = (mid - perp * diff.magnitude - a_pointB).normalized;
            GUIVisualUtils.DrawLine(a_pointB, right * arrowLength + a_pointB, a_colour, a_width);
        }

        // Stretches and rotates the 1x1 texture through GUI.matrix so that it covers the segment.
        [Restores(GV, "DrawLine")]
        public static void DrawLine(Vector2 a_pointA, Vector2 a_pointB, Color a_colour, float a_width) {
            if ((a_pointA - a_pointB).sqrMagnitude < 1E-10f) return;
            Matrix4x4 matrix = GUI.matrix;
            Color colour = GUI.color;
            GUI.color = a_colour;
            float angle = Vector3.Angle(a_pointB - a_pointA, Vector2.right);
            if (a_pointA.y > a_pointB.y) angle = -angle;
            GUIUtility.ScaleAroundPivot(new Vector2((a_pointB - a_pointA).magnitude, a_width), new Vector2(a_pointA.x, a_pointA.y + 0.5f));
            GUIUtility.RotateAroundPivot(angle, a_pointA);
            GUI.DrawTexture(new Rect(a_pointA.x, a_pointA.y, 1f, 1f), GUIVisualUtils.OnePixelTexture);
            GUI.matrix = matrix;
            GUI.color = colour;
        }

        // ---------------- UIV_ScreenCursor ----------------

        // Editor gizmo: the cursor bounds in cyan and the current pan area in magenta.
        [Restores("Core.UI.Components.UIV_ScreenCursor", "OnDrawGizmos")]
        public static void ScreenCursor_OnDrawGizmos(UIV_ScreenCursor self) {
            if (self.m_panContainer == null) return;
            Rect bounds = UIHelper.GetWorldRect(self.m_bounds);
            Gizmos.color = new Color(0f, 1f, 1f, 1f);
            Gizmos.DrawWireCube(new Vector3(bounds.width * 0.5f + bounds.x, bounds.height * 0.5f + bounds.y, 0f), new Vector3(bounds.width, bounds.height, 0f));
            Vector3 position = self.m_panContainer.localPosition;
            Rect area = self.m_panArea;
            float x = area.x - (self.m_panOffset.x - (position.x - self.m_panArea.x));
            float y = area.y - (self.m_panOffset.y - (position.y - self.m_panArea.y));
            Gizmos.color = new Color(1f, 0f, 1f, 1f);
            Gizmos.DrawWireCube(new Vector3(area.width * 0.5f + x, area.height * 0.5f + y, 0f), new Vector3(area.width, area.height, 0f));
        }
    }
}
