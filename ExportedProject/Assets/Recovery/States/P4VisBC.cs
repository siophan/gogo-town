using System.Collections.Generic;
using Core.Cameras;
using Core.GLVisuals;
using Core.Managers;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par4, area visB, part C: Core.GLVisuals.GLWorldUtils (world-space immediate-mode GL helpers; whole type, read
    // from objdis). Native multiplies the model-view matrix by hand (GL.modelview = GL.modelview * m), it does not call
    // GL.MultMatrix; the matrix is built before the model-view matrix is read.
    public static class P4VisBC {
        const string GW = "Core.GLVisuals.GLWorldUtils";

        [Restores(GW, "CreateMaterial")]
        public static void GW_CreateMaterial() {
            GLWorldUtils.__f_glMaterial() = new Material(Shader.Find("Hidden/Internal-Colored"));
            GLWorldUtils.__f_glMaterial().SetInt("_SrcBlend", 5);  // BlendMode.SrcAlpha
            GLWorldUtils.__f_glMaterial().SetInt("_DstBlend", 10); // BlendMode.OneMinusSrcAlpha
            GLWorldUtils.__f_glMaterial().SetInt("_Cull", 0);      // CullMode.Off
            GLWorldUtils.__f_glMaterial().SetInt("_ZWrite", 0);
            GLWorldUtils.__f_glMaterial().hideFlags = HideFlags.HideAndDontSave;
        }

        [Restores(GW, "CustomStart")]
        public static void GW_CustomStart() {
            if (GLWorldUtils.__f_glMaterial() == null) GLWorldUtils.CreateMaterial();
            GL.Clear(true, false, Color.black);
            GLWorldUtils.__f_glMaterial().SetPass(0);
        }

        // Native hands (a_left, a_right, a_top, a_bottom) to LoadPixelMatrix(left, right, bottom, top) in that order.
        [Restores(GW, "StartGL")]
        public static void GW_StartGL(Rect a_viewport, float a_left, float a_right, float a_top, float a_bottom) {
            if (GLWorldUtils.__f_glMaterial() == null) GLWorldUtils.CreateMaterial();
            GL.Clear(true, false, Color.black);
            GLWorldUtils.__f_glMaterial().SetPass(0);
            GL.PushMatrix();
            GL.Viewport(a_viewport);
            GL.LoadPixelMatrix(a_left, a_right, a_top, a_bottom);
        }

        // false = no camera to draw with (nothing was pushed, so the caller must not call StopGL).
        [Restores(GW, "StartGL")]
        public static bool GW_StartGL(bool a_useCamera) {
            if (GLWorldUtils.__f_glMaterial() == null) GLWorldUtils.CreateMaterial();
            if (!a_useCamera) {
                GLWorldUtils.__f_glMaterial().SetPass(0);
                GL.PushMatrix();
                GL.LoadPixelMatrix();
                return true;
            }
            Camera camera = SingletonManager<CameraManager>.Instance != null
                ? SingletonManager<CameraManager>.Instance.PrimaryCamera.Camera
                : Camera.main;
            if (camera == null) return false;
            GLWorldUtils.__f_glMaterial().SetPass(0);
            GL.PushMatrix();
            GL.LoadProjectionMatrix(camera.projectionMatrix);
            GL.modelview = camera.worldToCameraMatrix;
            GL.Viewport(camera.pixelRect);
            return true;
        }

        [Restores(GW, "StopGL")]
        public static void GW_StopGL() => GL.PopMatrix();

        // Rectangle centred on a_position in the XY plane. style is the GL mode (-1 = caller already called GL.Begin):
        // LINE_STRIP gets a closed loop, QUADS the four corners, anything else four separate edges.
        [Restores(GW, "DrawRect2D")]
        public static void GW_DrawRect2D(Vector3 a_position, float a_width, float a_height, Color a_color, int style) {
            GL.PushMatrix();
            Matrix4x4 matrix = Matrix4x4.TRS(a_position, Quaternion.identity, Vector3.one);
            GL.modelview = GL.modelview * matrix;
            float halfWidth = a_width * 0.5f;
            float halfHeight = a_height * 0.5f;
            if (style != -1) GL.Begin(style);
            GL.Color(a_color);
            GL.Vertex3(-halfWidth, -halfHeight, 0f);
            GL.Vertex3(halfWidth, -halfHeight, 0f);
            if (style == GL.LINE_STRIP) {
                GL.Vertex3(halfWidth, halfHeight, 0f);
                GL.Vertex3(-halfWidth, halfHeight, 0f);
                GL.Vertex3(-halfWidth, -halfHeight, 0f);
            } else if (style == GL.QUADS) {
                GL.Vertex3(halfWidth, halfHeight, 0f);
                GL.Vertex3(-halfWidth, halfHeight, 0f);
            } else {
                GL.Vertex3(halfWidth, -halfHeight, 0f);
                GL.Vertex3(halfWidth, halfHeight, 0f);
                GL.Vertex3(halfWidth, halfHeight, 0f);
                GL.Vertex3(-halfWidth, halfHeight, 0f);
                GL.Vertex3(-halfWidth, halfHeight, 0f);
                GL.Vertex3(-halfWidth, -halfHeight, 0f);
            }
            if (style != -1) GL.End();
            GL.PopMatrix();
        }

        // Same three styles, corner-anchored on the rect (no matrix change).
        [Restores(GW, "DrawRect2D")]
        public static void GW_DrawRect2D(Rect rect, Color color, int style) {
            GL.PushMatrix();
            if (style != -1) GL.Begin(style);
            GL.Color(color);
            if (style == GL.LINE_STRIP) {
                GL.Vertex3(rect.x, rect.y, 0f);
                GL.Vertex3(rect.x + rect.width, rect.y, 0f);
                GL.Vertex3(rect.x + rect.width, rect.y + rect.height, 0f);
                GL.Vertex3(rect.x, rect.y + rect.height, 0f);
                GL.Vertex3(rect.x, rect.y, 0f);
            } else {
                GL.Vertex3(rect.x, rect.y, 0f);
                GL.Vertex3(rect.x + rect.width, rect.y, 0f);
                if (style == GL.QUADS) {
                    GL.Vertex3(rect.x + rect.width, rect.y + rect.height, 0f);
                    GL.Vertex3(rect.x, rect.y + rect.height, 0f);
                } else {
                    GL.Vertex3(rect.x + rect.width, rect.y, 0f);
                    GL.Vertex3(rect.x + rect.width, rect.y + rect.height, 0f);
                    GL.Vertex3(rect.x + rect.width, rect.y + rect.height, 0f);
                    GL.Vertex3(rect.x, rect.y + rect.height, 0f);
                    GL.Vertex3(rect.x, rect.y + rect.height, 0f);
                    GL.Vertex3(rect.x, rect.y, 0f);
                }
            }
            if (style != -1) GL.End();
            GL.PopMatrix();
        }

        // Wire box: a_scale.x by a_scale.z footprint centred on the origin of the TRS, a_scale.y high (the scale is not
        // put in the matrix).
        [Restores(GW, "DrawRect3D")]
        public static void GW_DrawRect3D(Vector3 a_position, Quaternion a_rotation, Vector3 a_scale, Color a_color) {
            GL.PushMatrix();
            Matrix4x4 matrix = Matrix4x4.TRS(a_position, a_rotation, Vector3.one);
            GL.modelview = GL.modelview * matrix;
            float halfX = a_scale.x * 0.5f;
            float halfZ = a_scale.z * 0.5f;
            Vector3 b0 = new Vector3(-halfX, 0f, -halfZ);
            Vector3 b1 = new Vector3(halfX, 0f, -halfZ);
            Vector3 b2 = new Vector3(halfX, 0f, halfZ);
            Vector3 b3 = new Vector3(-halfX, 0f, halfZ);
            Vector3 t0 = b0 + new Vector3(0f, a_scale.y, 0f);
            Vector3 t1 = b1 + new Vector3(0f, a_scale.y, 0f);
            Vector3 t2 = b2 + new Vector3(0f, a_scale.y, 0f);
            Vector3 t3 = b3 + new Vector3(0f, a_scale.y, 0f);
            GL.Begin(GL.LINES);
            GL.Color(a_color);
            GL.Vertex3(b0.x, b0.y, b0.z); GL.Vertex3(b1.x, b1.y, b1.z);
            GL.Vertex3(b1.x, b1.y, b1.z); GL.Vertex3(b2.x, b2.y, b2.z);
            GL.Vertex3(b2.x, b2.y, b2.z); GL.Vertex3(b3.x, b3.y, b3.z);
            GL.Vertex3(b3.x, b3.y, b3.z); GL.Vertex3(b0.x, b0.y, b0.z);
            GL.Vertex3(b0.x, b0.y, b0.z); GL.Vertex3(t0.x, t0.y, t0.z);
            GL.Vertex3(b1.x, b1.y, b1.z); GL.Vertex3(t1.x, t1.y, t1.z);
            GL.Vertex3(b2.x, b2.y, b2.z); GL.Vertex3(t2.x, t2.y, t2.z);
            GL.Vertex3(b3.x, b3.y, b3.z); GL.Vertex3(t3.x, t3.y, t3.z);
            GL.Vertex3(t0.x, t0.y, t0.z); GL.Vertex3(t1.x, t1.y, t1.z);
            GL.Vertex3(t1.x, t1.y, t1.z); GL.Vertex3(t2.x, t2.y, t2.z);
            GL.Vertex3(t2.x, t2.y, t2.z); GL.Vertex3(t3.x, t3.y, t3.z);
            GL.Vertex3(t3.x, t3.y, t3.z); GL.Vertex3(t0.x, t0.y, t0.z);
            GL.End();
            GL.PopMatrix();
        }

        // Wire cylinder of diameter a_size: per segment a bottom-ring stroke, one upright and a top-ring stroke.
        [Restores(GW, "DrawCylinder3D")]
        public static void GW_DrawCylinder3D(Vector3 a_position, Quaternion a_rotation, float a_height, float a_size, Color a_bottomColour, Color a_midColour, Color a_topColour, int a_segments) {
            GL.PushMatrix();
            Matrix4x4 matrix = Matrix4x4.TRS(a_position, a_rotation, Vector3.one);
            GL.modelview = GL.modelview * matrix;
            float angle = 0f;
            float step = 6.2831855f / a_segments;
            float radius = a_size * 0.5f;
            GL.Begin(GL.LINES);
            for (int i = 0; i < a_segments; i++) {
                float x0 = Mathf.Cos(angle) * radius;
                float z0 = Mathf.Sin(angle) * radius;
                float x1 = Mathf.Cos(angle + step) * radius;
                float z1 = Mathf.Sin(angle + step) * radius;
                GL.Color(a_bottomColour);
                GL.Vertex3(x0, 0f, z0);
                GL.Vertex3(x1, 0f, z1);
                GL.Color(a_midColour);
                GL.Vertex3(x0, 0f, z0);
                GL.Vertex3(x0, a_height + 0f, z0);
                GL.Color(a_topColour);
                GL.Vertex3(x0, a_height + 0f, z0);
                GL.Vertex3(x1, a_height + 0f, z1);
                angle += step;
            }
            GL.End();
            GL.PopMatrix();
        }

        // Circle of diameter a_size in the XY plane around a_centre.
        [Restores(GW, "DrawCircle2D")]
        public static void GW_DrawCircle2D(Vector3 a_centre, float a_size, Color a_color, int a_segments) {
            GL.PushMatrix();
            Matrix4x4 matrix = Matrix4x4.Translate(a_centre);
            GL.modelview = GL.modelview * matrix;
            float angle = 0f;
            float step = 6.2831855f / a_segments;
            float radius = a_size * 0.5f;
            GL.Begin(GL.LINES);
            GL.Color(a_color);
            for (int i = 0; i < a_segments; i++) {
                GL.Vertex3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
                GL.Vertex3(Mathf.Cos(angle + step) * radius, Mathf.Sin(angle + step) * radius, 0f);
                angle += step;
            }
            GL.End();
            GL.PopMatrix();
        }

        [Restores(GW, "DrawRectQuads")]
        public static void GW_DrawRectQuads(Vector3 TL, Vector3 TR, Vector3 BR, Vector3 BL, Color colour) {
            GL.PushMatrix();
            GL.Begin(GL.QUADS);
            GL.Color(colour);
            GL.Vertex3(TL.x, TL.y, TL.z);
            GL.Vertex3(TR.x, TR.y, TR.z);
            GL.Vertex3(BR.x, BR.y, BR.z);
            GL.Vertex3(BL.x, BL.y, BL.z);
            GL.End();
            GL.PopMatrix();
        }

        // Circle of diameter a_size in the local XZ plane of the TRS.
        [Restores(GW, "DrawCircle")]
        public static void GW_DrawCircle(Vector3 a_centre, Quaternion a_rotation, float a_size, Color a_color, int a_segments) {
            GL.PushMatrix();
            Matrix4x4 matrix = Matrix4x4.TRS(a_centre, a_rotation, Vector3.one);
            GL.modelview = GL.modelview * matrix;
            float angle = 0f;
            float step = 6.2831855f / a_segments;
            float radius = a_size * 0.5f;
            GL.Begin(GL.LINES);
            GL.Color(a_color);
            for (int i = 0; i < a_segments; i++) {
                GL.Vertex3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                GL.Vertex3(Mathf.Cos(angle + step) * radius, 0f, Mathf.Sin(angle + step) * radius);
                angle += step;
            }
            GL.End();
            GL.PopMatrix();
        }

        [Restores(GW, "DrawLine")]
        public static void GW_DrawLine(Vector3 a_from, Vector3 a_to, Color a_color) {
            GL.PushMatrix();
            GL.Begin(GL.LINES);
            GL.Color(a_color);
            GL.Vertex3(a_from.x, a_from.y, a_from.z);
            GL.Vertex3(a_to.x, a_to.y, a_to.z);
            GL.End();
            GL.PopMatrix();
        }

        [Restores(GW, "DrawCross")]
        public static void GW_DrawCross(Vector3 a_position, float a_size, Color a_color) {
            GL.PushMatrix();
            GL.Begin(GL.LINES);
            GL.Color(a_color);
            GL.Vertex3(a_position.x - a_size, a_position.y, a_position.z);
            GL.Vertex3(a_position.x + a_size, a_position.y, a_position.z);
            GL.Vertex3(a_position.x, a_position.y - a_size, a_position.z);
            GL.Vertex3(a_position.x, a_position.y + a_size, a_position.z);
            GL.End();
            GL.PopMatrix();
        }

        // Pie outline at y = 0 around (a_centre.x, a_centre.z); the angles are radians.
        [Restores(GW, "DrawArc")]
        public static void GW_DrawArc(Vector3 a_centre, float radiusR, float fromAngleR, float toAngleR, Color a_color, int a_segments) {
            GL.PushMatrix();
            GL.Begin(GL.LINES);
            GL.Color(a_color);
            float angle = fromAngleR;
            float step = (toAngleR - fromAngleR) / a_segments;
            GL.Vertex3(a_centre.x, 0f, a_centre.z);
            GL.Vertex3(Mathf.Cos(angle) * radiusR + a_centre.x, 0f, Mathf.Sin(angle) * radiusR + a_centre.z);
            for (int i = 0; i < a_segments; i++) {
                GL.Vertex3(Mathf.Cos(angle) * radiusR + a_centre.x, 0f, Mathf.Sin(angle) * radiusR + a_centre.z);
                GL.Vertex3(Mathf.Cos(angle + step) * radiusR + a_centre.x, 0f, Mathf.Sin(angle + step) * radiusR + a_centre.z);
                angle += step;
            }
            GL.Vertex3(Mathf.Cos(angle) * radiusR + a_centre.x, 0f, Mathf.Sin(angle) * radiusR + a_centre.z);
            GL.Vertex3(a_centre.x, 0f, a_centre.z);
            GL.End();
            GL.PopMatrix();
        }

        // Auto-ranged overload: x spans the sample count, y spans [min sample, max(0, max sample)].
        [Restores(GW, "DrawGraph")]
        public static void GW_DrawGraph(List<float> values, float graphWidth, float graphHeight, Color color) {
            if (values.Count < 2) return;
            float yMin = float.PositiveInfinity;
            float yMax = 0f;
            for (int i = 0; i < values.Count; i++) {
                if (values[i] > yMax) yMax = values[i];
                if (values[i] < yMin) yMin = values[i];
            }
            GLWorldUtils.DrawGraph(values, values.Count, yMin, yMax, graphWidth, graphHeight, color);
        }

        // Polyline through the samples; returns the last plotted point ((0, yMin) when there are fewer than two samples).
        // y = (value - yMin) * graphHeight / (yMax - yMin) + graphHeight, NaN replaced by graphHeight.
        [Restores(GW, "DrawGraph")]
        public static Vector2 GW_DrawGraph(List<float> values, float xMax, float yMin, float yMax, float graphWidth, float graphHeight, Color color) {
            if (values.Count < 2) return new Vector2(0f, yMin);
            float xScale = graphWidth / xMax;
            float yScale = graphHeight / (yMax - yMin);
            Vector3 previous = new Vector3(0f, (values[0] - yMin) * yScale + graphHeight, 0f);
            Vector2 last = new Vector2(0f, previous.y);
            for (int i = 1; i < values.Count; i++) {
                float y = (values[i] - yMin) * yScale + graphHeight;
                float x = i * xScale;
                if (float.IsNaN(previous.y)) previous.y = graphHeight;
                if (float.IsNaN(y)) y = graphHeight;
                GLWorldUtils.DrawLine(previous, new Vector3(x, y, 0f), color);
                previous = new Vector3(x, y, 0f);
                last = new Vector2(x, y);
            }
            return last;
        }
    }
}
