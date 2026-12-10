using System.Collections.Generic;
using Core.GLVisuals;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par4, area visB, part B: Core.GLVisuals.GLUtils (immediate-mode GL helpers; whole type, read from objdis).
    // Native inlines GL.Color (ImmediateColor), GL.Vertex (Vertex3) and Material.SetInt/SetTexture(string): the Unity
    // wrappers are called here.
    public static class P4VisBB {
        const string GU = "Core.GLVisuals.GLUtils";

        [Restores(GU, ".cctor")]
        public static void GU_Cctor() {
            GLUtils.__f_CUBE_CENTRE_VERTS() = new Vector3[8] {
                new Vector3(-0.5f, -0.5f, -0.5f), new Vector3(0.5f, -0.5f, -0.5f), new Vector3(0.5f, 0.5f, -0.5f), new Vector3(-0.5f, 0.5f, -0.5f),
                new Vector3(-0.5f, -0.5f, 0.5f), new Vector3(0.5f, -0.5f, 0.5f), new Vector3(0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f),
            };
            GLUtils.__f_CUBE_VERTS() = new Vector3[8] {
                new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(1f, 1f, 0f), new Vector3(0f, 1f, 0f),
                new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 1f), new Vector3(1f, 1f, 1f), new Vector3(0f, 1f, 1f),
            };
        }

        [Restores(GU, "CreateLineMaterial")]
        public static void GU_CreateLineMaterial() {
            if (GLUtils.__f_s_lineMaterial() != null) return;
            GLUtils.__f_s_lineMaterial() = new Material(Shader.Find("Hidden/GL_TexturedTransparent"));
            GLUtils.__f_s_lineMaterial().SetInt("_SrcBlend", 5);  // BlendMode.SrcAlpha
            GLUtils.__f_s_lineMaterial().SetInt("_DstBlend", 10); // BlendMode.OneMinusSrcAlpha
            GLUtils.__f_s_lineMaterial().SetInt("_Cull", 0);      // CullMode.Off
            GLUtils.__f_s_lineMaterial().SetInt("_ZWrite", 0);
            GLUtils.__f_s_lineMaterial().SetInt("_ZTest", 8);     // CompareFunction.Always
            GLUtils.__f_s_lineMaterial().hideFlags = HideFlags.HideAndDontSave;
            GLUtils.__f_s_lineMaterial().SetTexture("_MainTex", Texture2D.whiteTexture);
        }

        [Restores(GU, "SetTexturedMode")]
        public static void GU_SetTexturedMode(Texture2D a_texture) {
            GLUtils.__f_s_lineMaterial().SetTexture("_MainTex", a_texture);
            GLUtils.__f_s_lineMaterial().SetPass(0);
        }

        [Restores(GU, "EndTexturedMode")]
        public static void GU_EndTexturedMode() {
            GLUtils.__f_s_lineMaterial().SetTexture("_MainTex", Texture2D.whiteTexture);
            GLUtils.__f_s_lineMaterial().SetPass(0);
        }

        [Restores(GU, "GL_Start")]
        public static void GU_GL_Start(Camera a_camera) {
            if (GLUtils.__f_s_lineMaterial() == null) GLUtils.CreateLineMaterial();
            GL.Clear(true, false, Color.black);
            GLUtils.__f_s_lineMaterial().SetPass(0);
            GL.PushMatrix();
            GL.LoadProjectionMatrix(a_camera.projectionMatrix);
            GL.modelview = a_camera.worldToCameraMatrix;
        }

        [Restores(GU, "GL_Start")]
        public static void GU_GL_Start(Rect a_viewport, float a_left, float a_right, float a_bottom, float a_top) {
            if (GLUtils.__f_s_lineMaterial() == null) GLUtils.CreateLineMaterial();
            GL.Clear(true, false, Color.black);
            GL.PushMatrix();
            GLUtils.__f_s_lineMaterial().SetPass(0);
            GL.LoadPixelMatrix(a_left, a_right, a_bottom, a_top);
            GL.Viewport(a_viewport);
        }

        [Restores(GU, "GL_Start")]
        public static void GU_GL_Start() {
            if (GLUtils.__f_s_lineMaterial() == null) GLUtils.CreateLineMaterial();
            GL.Clear(true, false, Color.black);
            GL.PushMatrix();
            GLUtils.__f_s_lineMaterial().SetPass(0);
            GL.LoadPixelMatrix();
        }

        [Restores(GU, "GL_Start_OrthoViewport")]
        public static void GU_GL_Start_OrthoViewport() {
            if (GLUtils.__f_s_lineMaterial() == null) GLUtils.CreateLineMaterial();
            GL.Clear(true, false, Color.black);
            GLUtils.__f_s_lineMaterial().SetPass(0);
            GL.PushMatrix();
            GL.LoadOrtho();
        }

        // Native passes a_top as Ortho's bottom and a_bottom as its top.
        [Restores(GU, "GL_Start_Ortho")]
        public static void GU_GL_Start_Ortho(float a_left, float a_right, float a_top, float a_bottom, float a_near, float a_far) {
            if (GLUtils.__f_s_lineMaterial() == null) GLUtils.CreateLineMaterial();
            GL.Clear(true, false, Color.black);
            GLUtils.__f_s_lineMaterial().SetPass(0);
            GL.PushMatrix();
            GL.LoadIdentity();
            GL.LoadProjectionMatrix(Matrix4x4.Ortho(a_left, a_right, a_top, a_bottom, a_near, a_far));
        }

        [Restores(GU, "GL_End")]
        public static void GU_GL_End() => GL.PopMatrix();

        // Textured quad (no Begin / End of its own); a_topDown lays it on the XZ plane.
        [Restores(GU, "GL_DrawRect")]
        public static void GU_GL_DrawRect(float a_x, float a_y, float a_width, float a_height, Color a_color, bool a_centred, bool a_topDown) {
            GL.Color(a_color);
            if (a_centred) {
                a_x -= a_width * 0.5f;
                a_y -= a_height * 0.5f;
            }
            GL.TexCoord3(0f, 1f, 0f);
            if (!a_topDown) {
                GL.Vertex3(a_x, a_y, 0f);
                GL.TexCoord3(1f, 1f, 0f);
                GL.Vertex3(a_x + a_width, a_y, 0f);
                GL.TexCoord3(1f, 0f, 0f);
                GL.Vertex3(a_x + a_width, a_y + a_height, 0f);
                GL.TexCoord3(0f, 0f, 0f);
                GL.Vertex3(a_x, a_y + a_height, 0f);
            } else {
                GL.Vertex3(a_x, 0f, a_y);
                GL.TexCoord3(1f, 1f, 0f);
                GL.Vertex3(a_x + a_width, 0f, a_y);
                GL.TexCoord3(1f, 0f, 0f);
                GL.Vertex3(a_x + a_width, 0f, a_y + a_height);
                GL.TexCoord3(0f, 0f, 0f);
                GL.Vertex3(a_x, 0f, a_y + a_height);
            }
        }

        // GL.End is unconditional natively (only Begin depends on a_startEnd).
        [Restores(GU, "GL_DrawRect")]
        public static void GU_GL_DrawRect(float a_x, float a_y, float a_z, float a_width, float a_height, float a_depth, Color a_color, bool a_centred, bool a_startEnd) {
            if (a_startEnd) GL.Begin(GL.QUADS);
            GL.Color(a_color);
            if (a_centred) {
                a_x -= a_width * 0.5f;
                a_z -= a_depth * 0.5f;
                a_y -= a_height * 0.5f;
            }
            GL.Vertex3(a_x, a_y, a_z);
            GL.Vertex3(a_x + a_width, a_y, a_z);
            GL.Vertex3(a_x + a_width, a_y + a_height, a_z + a_depth);
            GL.Vertex3(a_x, a_y + a_height, a_z + a_depth);
            GL.End();
        }

        [Restores(GU, "GL_DrawPoly")]
        public static void GU_GL_DrawPoly(IEnumerable<Vector3> a_verts, float a_scale, Color a_color) {
            GL.Color(a_color);
            foreach (Vector3 vert in a_verts) GL.Vertex(vert * a_scale);
        }

        [Restores(GU, "GL_DrawRect_Lines")]
        public static void GU_GL_DrawRect_Lines(float a_x, float a_y, float a_width, float a_height, Color a_color, bool a_centred, bool a_startEnd) {
            GLUtils.GL_DrawRect_Lines(a_x, a_y, 0f, a_width, a_height, 0f, a_color, a_centred, a_startEnd);
        }

        [Restores(GU, "GL_DrawRect_Lines")]
        public static void GU_GL_DrawRect_Lines(float a_x, float a_y, float a_z, float a_width, float a_height, float a_depth, Color a_color, bool a_centred, bool a_startEnd) {
            if (a_startEnd) GL.Begin(GL.LINES);
            GL.Color(a_color);
            if (a_centred) {
                a_x -= a_width * 0.5f;
                a_z -= a_depth * 0.5f;
                a_y -= a_height * 0.5f;
            }
            GL.Vertex3(a_x, a_y, a_z);
            GL.Vertex3(a_x + a_width, a_y, a_z);
            GL.Vertex3(a_x + a_width, a_y, a_z);
            GL.Vertex3(a_x + a_width, a_y + a_height, a_z + a_depth);
            GL.Vertex3(a_x + a_width, a_y + a_height, a_z + a_depth);
            GL.Vertex3(a_x, a_y + a_height, a_z + a_depth);
            GL.Vertex3(a_x, a_y + a_height, a_z + a_depth);
            GL.Vertex3(a_x, a_y, a_z);
            if (a_startEnd) GL.End();
        }

        [Restores(GU, "GL_DrawLine")]
        public static void GU_GL_DrawLine(float p1X, float p1Y, float p2X, float p2Y, Color a_color, bool a_startStop) {
            if (a_startStop) GL.Begin(GL.LINES);
            GL.Color(a_color);
            GL.Vertex3(p1X, p1Y, 0f);
            GL.Vertex3(p2X, p2Y, 0f);
            if (a_startStop) GL.End();
        }

        [Restores(GU, "GL_DrawCircle_Lines3D")]
        public static void GU_GL_DrawCircle_Lines3D(Vector3 a_position, Vector3 a_rightAxis, Vector3 a_upAxis, float a_radius, Color a_color, int a_segments, bool a_startStop) {
            if (a_startStop) GL.Begin(GL.LINES);
            GL.Color(a_color);
            float step = 6.2831855f / a_segments;
            for (int i = 0; i < a_segments; i++) {
                float angle = i * step;
                float nextAngle = (i + 1) * step;
                Vector3 from = a_position + a_rightAxis * Mathf.Cos(angle) * a_radius + a_upAxis * Mathf.Sin(angle) * a_radius;
                Vector3 to = a_position + a_rightAxis * Mathf.Cos(nextAngle) * a_radius + a_upAxis * Mathf.Sin(nextAngle) * a_radius;
                GL.Vertex(from);
                GL.Vertex(to);
            }
            if (a_startStop) GL.End();
        }

        [Restores(GU, "GL_DrawCircle_Filled")]
        public static void GU_GL_DrawCircle_Filled(float a_x, float a_y, float a_radius, Color a_color, int a_segments, bool a_startStop) {
            if (a_startStop) GL.Begin(GL.TRIANGLES);
            GL.Color(a_color);
            float step = 6.2831855f / a_segments;
            for (int i = 0; i < a_segments; i++) {
                float angle = i * step;
                float nextAngle = (i + 1) * step;
                GL.Vertex3(a_x, a_y, 0f);
                GL.Vertex3(a_x + Mathf.Cos(angle) * a_radius, a_y + Mathf.Sin(angle) * a_radius, 0f);
                GL.Vertex3(a_x + Mathf.Cos(nextAngle) * a_radius, a_y + Mathf.Sin(nextAngle) * a_radius, 0f);
            }
            if (a_startStop) GL.End();
        }

        [Restores(GU, "GL_DrawBounds_3D")]
        public static void GU_GL_DrawBounds_3D(Bounds a_bounds, Color a_color) {
            GLUtils.GL_DrawCube_Lines(a_bounds.center, Quaternion.identity, a_bounds.size, a_color, true, true);
        }

        [Restores(GU, "GL_DrawCube_Lines")]
        public static void GU_GL_DrawCube_Lines(Vector3 a_position, Quaternion a_rotation, Vector3 a_scale, Color a_colour, bool a_centred, bool a_beginLines) {
            GL.PushMatrix();
            GL.MultMatrix(Matrix4x4.TRS(a_position, a_rotation, a_scale));
            if (a_beginLines) GL.Begin(GL.LINES);
            GL.Color(a_colour);
            Vector3[] verts = a_centred ? GLUtils.__f_CUBE_CENTRE_VERTS() : GLUtils.__f_CUBE_VERTS();
            GL.Vertex(verts[0]); GL.Vertex(verts[1]);
            GL.Vertex(verts[1]); GL.Vertex(verts[2]);
            GL.Vertex(verts[2]); GL.Vertex(verts[3]);
            GL.Vertex(verts[3]); GL.Vertex(verts[0]);
            GL.Vertex(verts[4]); GL.Vertex(verts[5]);
            GL.Vertex(verts[5]); GL.Vertex(verts[6]);
            GL.Vertex(verts[6]); GL.Vertex(verts[7]);
            GL.Vertex(verts[7]); GL.Vertex(verts[4]);
            GL.Vertex(verts[0]); GL.Vertex(verts[4]);
            GL.Vertex(verts[1]); GL.Vertex(verts[5]);
            GL.Vertex(verts[2]); GL.Vertex(verts[6]);
            GL.Vertex(verts[3]); GL.Vertex(verts[7]);
            if (a_beginLines) GL.End();
            GL.PopMatrix();
        }

        [Restores(GU, "DrawLine")]
        public static void GU_DrawLine(Vector3 a_start, Vector3 a_end) {
            GL.Vertex(a_start);
            GL.Vertex(a_end);
        }

        [Restores(GU, "GL_DrawLine_3D")]
        public static void GU_GL_DrawLine_3D(Vector3 a_from, Vector3 a_to, Color a_colour) {
            GL.PushMatrix();
            GL.Begin(GL.LINES);
            GL.Color(a_colour);
            GL.Vertex(a_from);
            GL.Vertex(a_to);
            GL.End();
            GL.PopMatrix();
        }

        // Despite the name this draws a wire box one unit high: the base rectangle, the four uprights, the top rectangle.
        [Restores(GU, "GL_DrawRect_3D")]
        public static void GU_GL_DrawRect_3D(Vector3 a_position, Quaternion a_rotation, Vector3 a_scale, Color a_color, bool a_centred) {
            GL.PushMatrix();
            GL.MultMatrix(Matrix4x4.TRS(a_position, a_rotation, a_scale));
            Vector3 b0, b1, b2, b3;
            if (a_centred) {
                b0 = new Vector3(-0.5f, 0f, -0.5f);
                b1 = new Vector3(0.5f, 0f, -0.5f);
                b2 = new Vector3(0.5f, 0f, 0.5f);
                b3 = new Vector3(-0.5f, 0f, 0.5f);
            } else {
                b0 = new Vector3(0f, 0f, 0f);
                b1 = new Vector3(1f, 0f, 0f);
                b2 = new Vector3(1f, 0f, 1f);
                b3 = new Vector3(0f, 0f, 1f);
            }
            Vector3 t0 = b0 + Vector3.up;
            Vector3 t1 = b1 + Vector3.up;
            Vector3 t2 = b2 + Vector3.up;
            Vector3 t3 = b3 + Vector3.up;
            GL.Begin(GL.LINES);
            GL.Color(a_color);
            GL.Vertex(b0); GL.Vertex(b1);
            GL.Vertex(b1); GL.Vertex(b2);
            GL.Vertex(b2); GL.Vertex(b3);
            GL.Vertex(b3); GL.Vertex(b0);
            GL.Vertex(b0); GL.Vertex(t0);
            GL.Vertex(b1); GL.Vertex(t1);
            GL.Vertex(b2); GL.Vertex(t2);
            GL.Vertex(b3); GL.Vertex(t3);
            GL.Vertex(t0); GL.Vertex(t1);
            GL.Vertex(t1); GL.Vertex(t2);
            GL.Vertex(t2); GL.Vertex(t3);
            GL.Vertex(t3); GL.Vertex(t0);
            GL.End();
            GL.PopMatrix();
        }

        [Restores(GU, "DrawLine")]
        public static void GU_DrawLine(Vector3 a_from, Vector3 a_to, Color a_color, bool a_beginEnd) {
            if (a_beginEnd) GL.Begin(GL.LINES);
            GL.Color(a_color);
            GL.Vertex(a_from);
            GL.Vertex(a_to);
            if (a_beginEnd) GL.End();
        }

        [Restores(GU, "DrawLineFlipped")]
        public static void GU_DrawLineFlipped(Vector3 a_from, Vector3 a_to, Color a_color, bool a_beginEnd) {
            if (a_beginEnd) GL.Begin(GL.LINES);
            GL.Color(a_color);
            GL.Vertex(a_to);
            GL.Vertex(a_from);
            if (a_beginEnd) GL.End();
        }

        // Shaft plus two head strokes; the three DrawLine(from, to, color, false) calls are inlined natively.
        [Restores(GU, "DrawArrow")]
        public static void GU_DrawArrow(Vector3 a_from, Vector3 a_to, float a_arrowHeadSize, Color a_color, bool a_beginEnd) {
            if (a_beginEnd) GL.Begin(GL.LINES);
            GL.Color(a_color);
            GL.Vertex(a_from);
            GL.Vertex(a_to);

            Vector3 back = (a_from - a_to).normalized;
            Vector3 headBase = a_to + back * a_arrowHeadSize;
            Vector3 side = new Vector3(-back.z, 0f, back.x);
            if (a_from.z == 0f) side.x = -back.y;

            GL.Color(a_color);
            GL.Vertex(a_to);
            GL.Vertex(headBase + side * a_arrowHeadSize);

            GL.Color(a_color);
            GL.Vertex(a_to);
            GL.Vertex(headBase - side * a_arrowHeadSize);
            if (a_beginEnd) GL.End();
        }

        [Restores(GU, "DrawSelectionBox")]
        public static void GU_DrawSelectionBox(RectInt a_rect, float a_scale, float a_thickness, Color a_color, double a_time, bool a_beginEnd) {
            if (a_beginEnd) GL.Begin(GL.QUADS);
            Vector3 p0 = new Vector3(a_rect.xMin, a_rect.yMin);
            Vector3 p1 = new Vector3(a_rect.xMax, a_rect.yMin);
            Vector3 p2 = new Vector3(a_rect.xMax, a_rect.yMax);
            Vector3 p3 = new Vector3(a_rect.xMin, a_rect.yMax);
            GLUtils.DrawDottedLine(p0 * a_scale, p1 * a_scale, a_thickness, a_color, a_time, false);
            GLUtils.DrawDottedLine(p1 * a_scale, p2 * a_scale, a_thickness, a_color, a_time, false);
            GLUtils.DrawDottedLine(p2 * a_scale, p3 * a_scale, a_thickness, a_color, a_time, false);
            GLUtils.DrawDottedLine(p3 * a_scale, p0 * a_scale, a_thickness, a_color, a_time, false);
            if (a_beginEnd) GL.End();
        }

        // Quad of width a_thickness around the segment; the side vector is Cross(to - from, up), not normalised natively.
        [Restores(GU, "DrawLine_3D")]
        public static void GU_DrawLine_3D(Vector3 a_from, Vector3 a_to, Vector3 a_up, Color a_colour, float a_thickness, bool a_beginEnd) {
            if (a_beginEnd) GL.Begin(GL.QUADS);
            GL.Color(a_colour);
            float half = a_thickness * 0.5f;
            Vector3 side = Vector3.Cross(a_to - a_from, a_up);
            Vector3 v0 = a_from - side * half;
            Vector3 v1 = a_from + side * half;
            Vector3 v2 = a_to + side * half;
            Vector3 v3 = a_to - side * half;
            GL.Vertex(v0);
            GL.Vertex(v1);
            GL.Vertex(v2);
            GL.Vertex(v3);
            if (a_beginEnd) GL.End();
        }

        // Flat (z = 0) quad of half-width a_thickness; the caps extend each end by a_thickness along the line.
        [Restores(GU, "DrawLine")]
        public static void GU_DrawLine(Vector3 a_from, Vector3 a_to, float a_thickness, Color a_color, bool a_beginEnd, bool a_startCap, bool a_endCap) {
            if (a_beginEnd) GL.Begin(GL.QUADS);
            Vector3 dir = (a_to - a_from).normalized;
            float px = -dir.y * a_thickness;
            float py = dir.x * a_thickness;
            float ax = a_from.x + px, ay = a_from.y + py;
            float bx = a_to.x + px, by = a_to.y + py;
            float cx = a_to.x - px, cy = a_to.y - py;
            float dx = a_from.x - px, dy = a_from.y - py;
            if (a_startCap | a_endCap) {
                float ex = dir.x * a_thickness;
                float ey = dir.y * a_thickness;
                if (a_startCap) {
                    ax -= ex; ay -= ey;
                    dx -= ex; dy -= ey;
                }
                if (a_endCap) {
                    bx += ex; by += ey;
                    cx += ex; cy += ey;
                }
            }
            GL.Color(a_color);
            GL.Vertex3(ax, ay, 0f);
            GL.Vertex3(bx, by, 0f);
            GL.Vertex3(cx, cy, 0f);
            GL.Vertex3(dx, dy, 0f);
            if (a_beginEnd) GL.End();
        }

        // Dashes of length 2 * a_thickness with equal gaps (a_time is not used natively).
        [Restores(GU, "DrawDottedLine")]
        public static void GU_DrawDottedLine(Vector3 a_from, Vector3 a_to, float a_thickness, Color a_color, double a_time, bool a_beginEnd) {
            if (a_beginEnd) GL.Begin(GL.QUADS);
            float dash = a_thickness + a_thickness;
            Vector3 dir = (a_to - a_from).normalized;
            int count = Mathf.FloorToInt((a_from - a_to).magnitude / dash * 0.5f);
            Vector3 pos = a_from;
            if (count > 0) {
                Vector3 step = dir * dash;
                for (int i = 0; i < count; i++) {
                    Vector3 next = pos + step;
                    GLUtils.DrawLine(pos, next, a_thickness, a_color, false, false, false);
                    pos = next + step;
                }
            }
            if (a_beginEnd) GL.End();
        }

        [Restores(GU, "DrawLine")]
        public static void GU_DrawLine(Vector2 a_point1, Vector2 a_point2, Color a_colour) {
            GL.Color(a_colour);
            GL.Vertex3(a_point1.x, a_point1.y, 0f);
            GL.Vertex3(a_point2.x, a_point2.y, 0f);
        }

        // DrawBox(corner1..4, colour) inlined natively.
        [Restores(GU, "DrawBox")]
        public static void GU_DrawBox(Vector2 a_position, float a_width, float a_height, Color a_colour) {
            float halfWidth = a_width * 0.5f;
            float halfHeight = a_height * 0.5f;
            float left = a_position.x - halfWidth, right = a_position.x + halfWidth;
            float bottom = a_position.y - halfHeight, top = a_position.y + halfHeight;
            GL.Color(a_colour);
            GL.Vertex3(left, bottom, 0f);
            GL.Vertex3(right, bottom, 0f);
            GL.Vertex3(right, bottom, 0f);
            GL.Vertex3(right, top, 0f);
            GL.Vertex3(right, top, 0f);
            GL.Vertex3(left, top, 0f);
            GL.Vertex3(left, top, 0f);
            GL.Vertex3(left, bottom, 0f);
        }

        [Restores(GU, "DrawBox")]
        public static void GU_DrawBox(Vector2 a_corner1, Vector2 a_corner2, Vector2 a_corner3, Vector2 a_corner4, Color a_colour) {
            GL.Color(a_colour);
            GL.Vertex3(a_corner1.x, a_corner1.y, 0f);
            GL.Vertex3(a_corner2.x, a_corner2.y, 0f);
            GL.Vertex3(a_corner2.x, a_corner2.y, 0f);
            GL.Vertex3(a_corner3.x, a_corner3.y, 0f);
            GL.Vertex3(a_corner3.x, a_corner3.y, 0f);
            GL.Vertex3(a_corner4.x, a_corner4.y, 0f);
            GL.Vertex3(a_corner4.x, a_corner4.y, 0f);
            GL.Vertex3(a_corner1.x, a_corner1.y, 0f);
        }

        [Restores(GU, "TransformPoint")]
        public static Vector2 GU_TransformPoint(Vector3 a_point, Vector3 a_pivot, Quaternion a_rotation) {
            Vector3 result = a_rotation * (a_point - a_pivot) + a_pivot;
            return new Vector2(result.x, result.y);
        }

        [Restores(GU, "GLVertex")]
        public static void GU_GLVertex(Vector3 a_vertex) => GL.Vertex(a_vertex);

        // Pie outline on the XZ plane, a_arc degrees wide and centred on a_startAngle.
        [Restores(GU, "GL_TopDownArc")]
        public static void GU_GL_TopDownArc(Vector2 a_centre, float a_startAngle, float a_radius, float a_arc, Color a_color, int a_segments) {
            float halfArc = a_arc * 0.017453292f * 0.5f;
            float mid = a_startAngle * 0.017453292f;
            float angle = mid - halfArc;
            GL.Begin(GL.LINES);
            GL.Color(a_color);
            float step = (mid + halfArc - angle) / a_segments;
            GL.Vertex3(a_centre.x, 0f, a_centre.y);
            GL.Vertex3(a_centre.x + Mathf.Cos(angle) * a_radius, 0f, a_centre.y + Mathf.Sin(angle) * a_radius);
            for (int i = 0; i < a_segments; i++) {
                GL.Vertex3(a_centre.x + Mathf.Cos(angle) * a_radius, 0f, a_centre.y + Mathf.Sin(angle) * a_radius);
                GL.Vertex3(a_centre.x + Mathf.Cos(angle + step) * a_radius, 0f, a_centre.y + Mathf.Sin(angle + step) * a_radius);
                angle += step;
            }
            GL.Vertex3(a_centre.x + Mathf.Cos(angle) * a_radius, 0f, a_centre.y + Mathf.Sin(angle) * a_radius);
            GL.Vertex3(a_centre.x, 0f, a_centre.y);
            GL.End();
        }

        [Restores(GU, "GL_Arc")]
        public static void GU_GL_Arc(Vector2 a_centre, float a_startAngle, float a_radius, float a_arc, Color a_color, int a_segments, bool a_drawArms) {
            float halfArc = a_arc * 0.017453292f * 0.5f;
            float mid = a_startAngle * 0.017453292f;
            float angle = mid - halfArc;
            GL.Begin(GL.LINES);
            GL.Color(a_color);
            float step = (mid + halfArc - angle) / a_segments;
            if (a_drawArms) {
                GL.Vertex3(a_centre.x, a_centre.y, 0f);
                GL.Vertex3(a_centre.x + Mathf.Cos(angle) * a_radius, a_centre.y + Mathf.Sin(angle) * a_radius, 0f);
            }
            for (int i = 0; i < a_segments; i++) {
                GL.Vertex3(a_centre.x + Mathf.Cos(angle) * a_radius, a_centre.y + Mathf.Sin(angle) * a_radius, 0f);
                GL.Vertex3(a_centre.x + Mathf.Cos(angle + step) * a_radius, a_centre.y + Mathf.Sin(angle + step) * a_radius, 0f);
                angle += step;
            }
            if (a_drawArms) {
                GL.Vertex3(a_centre.x + Mathf.Cos(angle) * a_radius, a_centre.y + Mathf.Sin(angle) * a_radius, 0f);
                GL.Vertex3(a_centre.x, a_centre.y, 0f);
            }
            GL.End();
        }
    }
}
