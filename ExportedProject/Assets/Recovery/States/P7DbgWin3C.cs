using System;
using System.Collections.Generic;
using Core.Actors.Debugging;
using Core.Managers;
using UnityEngine;

namespace GGT.Recovery.States
{
    // par7 dbgwin3: GraphicsDebugWindow.Draw (IMGUI).
    public static class P7DbgWin3C
    {
        [Restores("Core.Actors.Debugging.GraphicsDebugWindow", "Draw")]
        public static void GraphicsDebugWindow_Draw(GraphicsDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            self.ValidateRT();
            GraphicsDebugWindow.__f_m_listScrollPosition(self) = GUILayout.BeginScrollView(GraphicsDebugWindow.__f_m_listScrollPosition(self), Array.Empty<GUILayoutOption>());

            // auto screenshot timer
            GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
            GUILayout.Label("Auto Screenshot Timer", Array.Empty<GUILayoutOption>());
            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
            string autoText = GraphicsDebugWindow.__f_m_autoTimedScreenshots(self) ? "Auto Screenshot: ON" : "Auto Screenshot: OFF";
            if (GUILayout.Button(autoText, Array.Empty<GUILayoutOption>()))
            {
                bool wasOn = GraphicsDebugWindow.__f_m_autoTimedScreenshots(self);
                GraphicsDebugWindow.__f_m_autoTimedScreenshots(self) = !wasOn;
                if (!wasOn)
                {
                    global::Core.Debugging.DebugManager dm = SingletonManager<global::Core.Debugging.DebugManager>.Instance;
                    dm.OnDebugTick = (Action<float>)Delegate.Remove(dm.OnDebugTick, new Action<float>(self.UpdateScreenshotTicker));
                    dm = SingletonManager<global::Core.Debugging.DebugManager>.Instance;
                    dm.OnDebugTick = (Action<float>)Delegate.Combine(dm.OnDebugTick, new Action<float>(self.UpdateScreenshotTicker));
                }
                else
                {
                    global::Core.Debugging.DebugManager dm = SingletonManager<global::Core.Debugging.DebugManager>.Instance;
                    dm.OnDebugTick = (Action<float>)Delegate.Remove(dm.OnDebugTick, new Action<float>(self.UpdateScreenshotTicker));
                }
            }
            string cycleText = GUILayout.TextField(GraphicsDebugWindow.__f_m_screenshotCycleString(self), Array.Empty<GUILayoutOption>());
            if (cycleText != GraphicsDebugWindow.__f_m_screenshotCycleString(self))
            {
                GraphicsDebugWindow.__f_m_screenshotCycleString(self) = System.Text.RegularExpressions.Regex.Replace(cycleText, "[^a-zA-Z0-9 ]", "");
                float cycle = float.Parse(GraphicsDebugWindow.__f_m_screenshotCycleString(self));
                float clamped = 1f;
                if (!(cycle < 1f))
                {
                    clamped = 99f;
                    if (!(99f < cycle))
                        clamped = cycle;
                }
                GraphicsDebugWindow.__f_m_screenshotCycle(self) = clamped;
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            GUILayout.Space(22f);

            // registered render targets
            GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
            List<GraphicsDebugWindow.TrackedRT> registered = GraphicsDebugWindow.__f_s_registeredRTs();
            if (registered.Count == 0)
            {
                GUILayout.Label("NO REGISTERED RENDER TARGETS.", Array.Empty<GUILayoutOption>());
            }
            else
            {
                GraphicsDebugWindow.TrackedRT entry = GraphicsDebugWindow.__f_s_registeredRTs()[GraphicsDebugWindow.__f_m_currentSelectionIdx(self)];
                GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
                if (GUILayout.Button("◀", Array.Empty<GUILayoutOption>()))
                {
                    GraphicsDebugWindow.__f_m_currentSelectionIdx(self)--;
                    self.CheckSelection();
                    GraphicsDebugWindow.__f_m_zoomFactor(self) = 1f;
                    GraphicsDebugWindow.__f_m_rttDrawMode(self) = 0;
                }
                string[] parts = new string[6];
                parts[0] = "RT ";
                parts[1] = GraphicsDebugWindow.__f_m_currentSelectionIdx(self).ToString();
                parts[2] = "/";
                parts[3] = GraphicsDebugWindow.__f_s_registeredRTs().Count.ToString();
                parts[4] = " :: ";
                string entryText;
                if (entry == null)
                    entryText = "NULL ENTRY";
                else
                {
                    entryText = entry.name;
                    if (!(bool)entry.rt)
                        entryText = entry.name + "(NULL RT)";
                }
                parts[5] = entryText;
                GUILayout.Box(string.Concat(parts), new GUILayoutOption[] { GUILayout.MinWidth(196f) });
                if (GUILayout.Button("▶", Array.Empty<GUILayoutOption>()))
                {
                    GraphicsDebugWindow.__f_m_currentSelectionIdx(self)++;
                    self.CheckSelection();
                    GraphicsDebugWindow.__f_m_zoomFactor(self) = 1f;
                    GraphicsDebugWindow.__f_m_rttDrawMode(self) = 0;
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
                GUI.color = new Color(1f, 1f, 1f, 1f);
                if (GUILayout.Toggle(GraphicsDebugWindow.__f_m_rttDrawMode(self) == 0, "RGB", new GUILayoutOption[] { GUILayout.ExpandWidth(false) }))
                    GraphicsDebugWindow.__f_m_rttDrawMode(self) = 0;
                GUI.color = new Color(1f, 0f, 0f, 1f);
                if (GUILayout.Toggle(GraphicsDebugWindow.__f_m_rttDrawMode(self) == 1, "R", new GUILayoutOption[] { GUILayout.ExpandWidth(false) }))
                    GraphicsDebugWindow.__f_m_rttDrawMode(self) = 1;
                GUI.color = new Color(0f, 1f, 0f, 1f);
                if (GUILayout.Toggle(GraphicsDebugWindow.__f_m_rttDrawMode(self) == 2, "G", new GUILayoutOption[] { GUILayout.ExpandWidth(false) }))
                    GraphicsDebugWindow.__f_m_rttDrawMode(self) = 2;
                GUI.color = new Color(0f, 0f, 1f, 1f);
                if (GUILayout.Toggle(GraphicsDebugWindow.__f_m_rttDrawMode(self) == 3, "B", new GUILayoutOption[] { GUILayout.ExpandWidth(false) }))
                    GraphicsDebugWindow.__f_m_rttDrawMode(self) = 3;
                GUI.color = new Color(1f, 1f, 1f, 1f);
                if (GUILayout.Toggle(GraphicsDebugWindow.__f_m_rttDrawMode(self) == 4, "A (Inverted)", new GUILayoutOption[] { GUILayout.ExpandWidth(false) }))
                    GraphicsDebugWindow.__f_m_rttDrawMode(self) = 4;
                GUILayout.EndHorizontal();

                GraphicsDebugWindow.__f_m_zoomFactor(self) = GUILayout.HorizontalSlider(GraphicsDebugWindow.__f_m_zoomFactor(self), 0.01f, 16f, new GUILayoutOption[] { GUILayout.Width(256f) });

                if (entry != null && (bool)entry.rt)
                {
                    GUIContent content = new GUIContent(string.Empty, Texture2D.whiteTexture, string.Empty);
                    GUIStyle none = GUIStyle.none;
                    GUILayoutOption[] options = new GUILayoutOption[2];
                    options[0] = GUILayout.Width((float)entry.rt.width * GraphicsDebugWindow.__f_m_zoomFactor(self));
                    options[1] = GUILayout.Height((float)entry.rt.height * GraphicsDebugWindow.__f_m_zoomFactor(self));
                    Rect rect = GUILayoutUtility.GetRect(content, none, options);
                    Color[] masks = GraphicsDebugWindow.__f_s_drawColMask();
                    if (GraphicsDebugWindow.__f_m_rttDrawMode(self) == 4)
                    {
                        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.ScaleAndCrop, false, 0f, new Color(1f, 1f, 1f, 1f), 0f, 0f);
                        GUI.DrawTexture(rect, entry.rt, ScaleMode.ScaleAndCrop, true, 0f, GraphicsDebugWindow.__f_s_drawColMask()[GraphicsDebugWindow.__f_m_rttDrawMode(self)], 0f, 0f);
                    }
                    else
                    {
                        GUI.DrawTexture(rect, entry.rt, ScaleMode.ScaleAndCrop, false, 0f, masks[GraphicsDebugWindow.__f_m_rttDrawMode(self)], 0f, 0f);
                    }
                    GUILayout.Label("Format: " + entry.rt.format.ToString(), Array.Empty<GUILayoutOption>());
                    GUILayout.Label("Size: " + entry.rt.width.ToString() + " x " + entry.rt.height.ToString(), Array.Empty<GUILayoutOption>());
                }
            }
            GUILayout.EndVertical();
            GUILayout.Space(22f);

            // render feature activity
            GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
            if (global::Core.Utils.GUIHelper.GUILayoutDrawFoldout("Render Feature Activity", ref GraphicsDebugWindow.__f_m_foldOutRenderFeature(self)))
            {
                foreach (KeyValuePair<Type, UnityEngine.Rendering.Universal.ScriptableRendererFeature> pair in SingletonManager<global::Core.GFX.GFXManager>.Instance.m_featureCache)
                {
                    UnityEngine.Rendering.Universal.ScriptableRendererFeature feature = pair.Value;
                    string text = feature.name + " :: " + (feature.isActive ? "ACTIVE" : "DISABLED");
                    if (GUILayout.Button(text, Array.Empty<GUILayoutOption>()))
                        feature.SetActive(!feature.isActive); // approx: native writes m_Active directly (inlined SetActive)
                }
            }
            GUILayout.EndVertical();

            if (SingletonManager<global::Core.GFX.GFXManager>.Instance != null && SingletonManager<global::Core.GFX.GFXManager>.Instance.m_gfxSyncTimer != null)
            {
                GUILayout.Space(22f);
                GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
                GUILayout.EndVertical();
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndScrollView();
        }
    }
}
