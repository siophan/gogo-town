using System;
using System.Reflection;
using Core.Debugging;
using Core.Debugging.AssetStatus;
using Core.Debugging.Attributes;
using Core.Debugging.UI;
using Core.Debugging.UI.QuickInfo;
using Core.Debugging.UI.Window;
using Core.Utils;
using GGT.Recovery;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    // Core.Debugging: attributes, small debug-UI helpers (DebugGUILayout / DebugGUIHelper / DebugGUIInput),
    // BaseDebugControl / DebugWindowBase and the IMGUI drawing of the PlayerPref* wrappers.
    public static class P7DbgCoreGuiA
    {
        // ---------------------------------------------------------------- attributes
        [Restores("Core.Debugging.Attributes.DebugIntervalAttribute", ".ctor")]
        public static void DebugIntervalAttribute_ctor(DebugIntervalAttribute self, float a_interval)
        {
            DebugIntervalAttribute.__bf_Interval(self) = a_interval;
            DebugIntervalAttribute.__bf_Min(self) = -1f;
            DebugIntervalAttribute.__bf_Max(self) = -1f;
        }

        [Restores("Core.Debugging.Attributes.DebugIntervalAttribute", ".ctor")]
        public static void DebugIntervalAttribute_ctor(DebugIntervalAttribute self, float a_interval, float a_min, float a_max)
        {
            DebugIntervalAttribute.__bf_Interval(self) = a_interval;
            DebugIntervalAttribute.__bf_Min(self) = a_min;
            DebugIntervalAttribute.__bf_Max(self) = a_max;
        }

        [Restores("Core.Debugging.Attributes.DebugMethodAttribute", ".ctor")]
        public static void DebugMethodAttribute_ctor(DebugMethodAttribute self, string a_category, string a_name, string a_description)
        {
            DebugMethodAttribute.__bf_Category(self) = a_category;
            DebugMethodAttribute.__bf_Name(self) = a_name;
            DebugMethodAttribute.__bf_Description(self) = a_description;
        }

        [Restores("Core.Debugging.Attributes.DebugPropertyAttribute", ".ctor")]
        public static void DebugPropertyAttribute_ctor(DebugPropertyAttribute self, string a_category, string a_name, string a_description)
        {
            DebugPropertyAttribute.__bf_Category(self) = a_category;
            DebugPropertyAttribute.__bf_Name(self) = a_name;
            DebugPropertyAttribute.__bf_Description(self) = a_description;
        }

        [Restores("Core.Debugging.Attributes.DebugWindowAttribute", ".ctor")]
        public static void DebugWindowAttribute_ctor(DebugWindowAttribute self)
        {
            DebugWindowAttribute.__bf_Name(self) = null;
            DebugWindowAttribute.__bf_Order(self) = 0;
        }

        [Restores("Core.Debugging.Attributes.DebugWindowAttribute", ".ctor")]
        public static void DebugWindowAttribute_ctor(DebugWindowAttribute self, string a_name)
        {
            DebugWindowAttribute.__bf_Name(self) = a_name;
            DebugWindowAttribute.__bf_Order(self) = 0;
        }

        [Restores("Core.Debugging.Attributes.DebugWindowAttribute", ".ctor")]
        public static void DebugWindowAttribute_ctor(DebugWindowAttribute self, string a_name, int a_order)
        {
            DebugWindowAttribute.__bf_Name(self) = a_name;
            DebugWindowAttribute.__bf_Order(self) = a_order;
        }

        [Restores("Core.Debugging.Attributes.FloatingDebugWindowAttribute", ".ctor")]
        public static void FloatingDebugWindowAttribute_ctor(FloatingDebugWindowAttribute self)
        {
            FloatingDebugWindowAttribute.__bf_Name(self) = null;
        }

        [Restores("Core.Debugging.Attributes.FloatingDebugWindowAttribute", ".ctor")]
        public static void FloatingDebugWindowAttribute_ctor(FloatingDebugWindowAttribute self, string a_name)
        {
            FloatingDebugWindowAttribute.__bf_Name(self) = a_name;
        }

        // ---------------------------------------------------------------- DebugQuickInfo
        [Restores("Core.Debugging.UI.QuickInfo.DebugQuickInfo", ".ctor")]
        public static void DebugQuickInfo_ctor(DebugQuickInfo self, IDebugQuickInfo a_info)
        {
            DebugQuickInfo.__bf_QuickInfo(self) = a_info;
            DebugQuickInfo.__bf_QuickInfo(self).SetSource(self);
        }

        // ---------------------------------------------------------------- AssetStatusCollection (event OnChange)
        // approx: the event's backing field has the same name as the event, so it is read/written through reflection
        // (native: Interlocked.CompareExchange loop on the field)
        static readonly FieldInfo s_onChangeField = typeof(AssetStatusCollection).GetField("OnChange", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        [Restores("Core.Debugging.AssetStatus.AssetStatusCollection", "add_OnChange")]
        public static void AssetStatusCollection_add_OnChange(AssetStatusCollection self, Action value)
        {
            s_onChangeField.SetValue(self, (Action)Delegate.Combine((Action)s_onChangeField.GetValue(self), value));
        }

        [Restores("Core.Debugging.AssetStatus.AssetStatusCollection", "remove_OnChange")]
        public static void AssetStatusCollection_remove_OnChange(AssetStatusCollection self, Action value)
        {
            s_onChangeField.SetValue(self, (Action)Delegate.Remove((Action)s_onChangeField.GetValue(self), value));
        }

        [Restores("Core.Debugging.AssetStatus.AssetStatusCollection", "TriggerOnChange")]
        public static void AssetStatusCollection_TriggerOnChange(AssetStatusCollection self)
        {
            var onChange = (Action)s_onChangeField.GetValue(self);
            if (onChange != null)
                onChange();
        }

        // ---------------------------------------------------------------- BaseDebugControl / DebugWindowBase
        [Restores("Core.Debugging.UI.Window.BaseDebugControl", "Draw")]
        public static void BaseDebugControl_Draw(BaseDebugControl self)
        {
            GUILayout.BeginVertical((GUIStyle)"box_nopadding", GUILayout.ExpandHeight(true));
            self.DrawInternal();
            GUILayout.EndVertical();
        }

        [Restores("Core.Debugging.UI.Window.BaseDebugControl", "HandleInput")]
        public static void BaseDebugControl_HandleInput(BaseDebugControl self)
        {
            self.HandleInputInternal();
        }

        [Restores("Core.Debugging.UI.Window.DebugWindowBase", "Update")]
        public static void DebugWindowBase_Update(DebugWindowBase self) { }

        [Restores("Core.Debugging.UI.Window.DebugWindowBase", "OnSelected")]
        public static void DebugWindowBase_OnSelected(DebugWindowBase self) { }

        [Restores("Core.Debugging.UI.Window.DebugWindowBase", "HandleInput")]
        public static bool DebugWindowBase_HandleInput(DebugWindowBase self) => false;

        [Restores("Core.Debugging.UI.Window.DebugWindowBase", "OnEnabled")]
        public static void DebugWindowBase_OnEnabled(DebugWindowBase self) => DebugWindowBase.__bf_Enabled(self) = true;

        [Restores("Core.Debugging.UI.Window.DebugWindowBase", "OnDisabled")]
        public static void DebugWindowBase_OnDisabled(DebugWindowBase self) => DebugWindowBase.__bf_Enabled(self) = false;

        // ---------------------------------------------------------------- DebugGUILayout
        const string DGL = "Core.Debugging.UI.DebugGUILayout";

        [Restores(DGL, "Button")]
        public static bool DGL_Button(Rect a_rect, string a_text)
        {
            if (GUI.Button(a_rect, a_text))
                return true;
            return DGL_TryHit(a_rect); // approx: inlined TryHit
        }

        [Restores(DGL, "Button")]
        public static bool DGL_Button(string a_text, GUILayoutOption[] a_options)
        {
            if (GUILayout.Button(a_text, a_options))
                return true;
            return DebugGUILayout.TryLayoutHit();
        }

        [Restores(DGL, "Button")]
        public static bool DGL_Button(string a_text)
        {
            if (GUILayout.Button(a_text, Array.Empty<GUILayoutOption>()))
                return true;
            return DebugGUILayout.TryLayoutHit();
        }

        [Restores(DGL, "Toggle")]
        public static bool DGL_Toggle(bool a_value, string a_text)
        {
            bool result = GUILayout.Toggle(a_value, a_text, Array.Empty<GUILayoutOption>());
            if (result != a_value)
                return result;
            return DebugGUILayout.TryLayoutHit() ? !a_value : a_value;
        }

        [Restores(DGL, "Toggle")]
        public static bool DGL_Toggle(bool a_value, string a_text, GUILayoutOption[] a_options)
        {
            bool result = GUILayout.Toggle(a_value, a_text, a_options);
            if (result != a_value)
                return result;
            return DebugGUILayout.TryLayoutHit() ? !a_value : a_value;
        }

        [Restores(DGL, "TryHit")]
        public static bool DGL_TryHit(Rect a_rect)
        {
            EventType type = Event.current.type; // native reads the event type; TryTouchscreenTest (inlined) is always false
            return false;
        }

        [Restores(DGL, "TryLayoutHit")]
        public static bool DGL_TryLayoutHit()
        {
            if (Event.current.type == EventType.Repaint)
                GUILayoutUtility.GetLastRect();
            return false;
        }

        [Restores(DGL, "TryTouchscreenTest")]
        public static bool DGL_TryTouchscreenTest(Rect a_rect) => false;

        // ---------------------------------------------------------------- DebugGUIHelper
        const string DGH = "Core.Debugging.UI.DebugGUIHelper";

        [Restores(DGH, "Button")]
        public static bool DGH_Button(string a_text, GUILayoutOption[] a_options)
        {
            if (GUILayout.Button(a_text, a_options))
                return true;
            return DebugGUILayout.TryLayoutHit();
        }

        [Restores(DGH, "Button")]
        public static void DGH_Button(PlayerPrefBool m_pref)
        {
            string label = m_pref.Label;
            if (GUILayout.Button(label, Array.Empty<GUILayoutOption>()) || DebugGUILayout.TryLayoutHit()) // approx: inlined Button(string)
                m_pref.Value = !PlayerPrefSerializedValue<bool, int>.__f_m_value(m_pref);
        }

        [Restores(DGH, "Toggle")]
        public static bool DGH_Toggle(bool a_value, string a_text, GUILayoutOption[] a_options)
        {
            bool result = GUILayout.Toggle(a_value, a_text, a_options);
            if (result == a_value && DebugGUILayout.TryLayoutHit())
                result = !a_value;
            return result;
        }

        [Restores(DGH, "Toggle")]
        public static bool DGH_Toggle(PlayerPrefBool a_pref)
        {
            string label = a_pref.Label;
            bool value = PlayerPrefSerializedValue<bool, int>.__f_m_value(a_pref);
            bool result = GUILayout.Toggle(value, label, Array.Empty<GUILayoutOption>());
            bool next;
            if (value != result)
                next = result;
            else if (DebugGUILayout.TryLayoutHit())
                next = !value;
            else
                next = value; // approx: inlined DebugGUIHelper.Toggle(bool, string)
            a_pref.Value = next;
            return value != PlayerPrefSerializedValue<bool, int>.__f_m_value(a_pref);
        }

        [Restores(DGH, "ToggleButton")]
        public static bool DGH_ToggleButton(PlayerPrefBool a_pref)
        {
            string label = a_pref.Label;
            bool value = PlayerPrefSerializedValue<bool, int>.__f_m_value(a_pref);
            bool result = GUILayout.Toggle(value, label, (GUIStyle)"Button", Array.Empty<GUILayoutOption>());
            if (PlayerPrefSerializedValue<bool, int>.__f_m_value(a_pref) == result)
                return false;
            a_pref.Value = result;
            return true;
        }

        [Restores(DGH, "Slider")]
        public static bool DGH_Slider(PlayerPrefFloat a_pref, float a_min, float a_max)
        {
            float before = PlayerPrefValue<float>.__f_m_value(a_pref);
            GUILayout.BeginVertical((GUIStyle)"box", Array.Empty<GUILayoutOption>());
            GUILayout.Label("<b>" + a_pref.Label + "</b>", Array.Empty<GUILayoutOption>());
            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
            string text = string.Format("{0:00.00}", PlayerPrefValue<float>.__f_m_value(a_pref));
            GUILayout.Label(text, new GUILayoutOption[] { GUILayout.Width(40f), GUILayout.Height(20f) });
            a_pref.Value = GUILayout.HorizontalSlider(PlayerPrefValue<float>.__f_m_value(a_pref), a_min, a_max, Array.Empty<GUILayoutOption>());
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            return before != PlayerPrefValue<float>.__f_m_value(a_pref);
        }

        [Restores(DGH, "BeginColumnGroup")]
        public static void DGH_BeginColumnGroup(ref Vector2 a_horizontalScrollPosition)
        {
            a_horizontalScrollPosition = GUILayout.BeginScrollView(a_horizontalScrollPosition, Array.Empty<GUILayoutOption>());
            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
        }

        [Restores(DGH, "BeginColumn")]
        public static void DGH_BeginColumn(float a_columnWidth)
        {
            GUILayout.BeginVertical(new GUILayoutOption[] { GUILayout.Width(a_columnWidth) });
        }

        [Restores(DGH, "EndColumn")]
        public static void DGH_EndColumn()
        {
            GUILayout.EndVertical();
        }

        [Restores(DGH, "EndColumnGroup")]
        public static void DGH_EndColumnGroup()
        {
            GUILayout.EndHorizontal();
            GUILayout.EndScrollView();
        }

        [Restores(DGH, "TryEndColumn")]
        public static void DGH_TryEndColumn(float a_windowHeight, float a_columnWidth)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            Rect last = GUILayoutUtility.GetLastRect();
            if (last.height + last.y + last.height > a_windowHeight)
            {
                GUILayout.EndVertical();
                GUILayout.BeginVertical(new GUILayoutOption[] { GUILayout.Width(a_columnWidth) });
            }
        }

        // ---------------------------------------------------------------- DebugGUIInput
        const string DGI = "Core.Debugging.UI.DebugGUIInput";

        [Restores(DGI, "OnDestroy")]
        public static void DGI_OnDestroy(DebugGUIInput self)
        {
            self.m_toggleDebugAction.performed -= self.OnToggleDebug;
            self.m_toggleMouseLockAction.performed -= self.OnToggleMouseLock;
            self.m_timeIncrease.performed -= self.OnTimeIncrease;
            self.m_timeDecrease.performed -= self.OnTimeDecrease;
            self.m_timeReset.performed -= self.OnTimeReset;
            self.m_toggleQuickInfo.performed -= self.OnToggleQuickInfo;
            self.m_resetPlayerSkin.performed -= self.OnNewPlayerVisual;
            self.m_disableAllUI.performed -= self.OnDisableAllUI;
            self.m_disableCoopIndicators.performed -= self.OnDisableCoopIndicators;
            self.m_rebuildVisuals.performed -= self.OnRebuildVisuals;
        }

        [Restores(DGI, "OnTakeScreenshot")]
        public static void DGI_OnTakeScreenshot(DebugGUIInput self, InputAction.CallbackContext obj)
        {
            if (DebugManager.Instance != null)
                DebugManager.Instance.TakeScreenshot(1, true);
        }

        // natively empty in the shipped build
        [Restores(DGI, "Awake")] public static void DGI_Awake(DebugGUIInput self) { }
        [Restores(DGI, "InitHandle")] public static void DGI_InitHandle(DebugGUIInput self) { }
        [Restores(DGI, "OnNewPlayerVisual")] public static void DGI_OnNewPlayerVisual(DebugGUIInput self, InputAction.CallbackContext obj) { }
        [Restores(DGI, "OnDisableAllUI")] public static void DGI_OnDisableAllUI(DebugGUIInput self, InputAction.CallbackContext obj) { }
        [Restores(DGI, "OnDisableCoopIndicators")] public static void DGI_OnDisableCoopIndicators(DebugGUIInput self, InputAction.CallbackContext obj) { }
        [Restores(DGI, "OnRebuildVisuals")] public static void DGI_OnRebuildVisuals(DebugGUIInput self, InputAction.CallbackContext obj) { }
        [Restores(DGI, "OnTimeIncrease")] public static void DGI_OnTimeIncrease(DebugGUIInput self, InputAction.CallbackContext obj) { }
        [Restores(DGI, "OnTimeDecrease")] public static void DGI_OnTimeDecrease(DebugGUIInput self, InputAction.CallbackContext obj) { }
        [Restores(DGI, "OnTimeReset")] public static void DGI_OnTimeReset(DebugGUIInput self, InputAction.CallbackContext obj) { }
        [Restores(DGI, "OnTimePause")] public static void DGI_OnTimePause(DebugGUIInput self, InputAction.CallbackContext obj) { }
        [Restores(DGI, "OnToggleQuickInfo")] public static void DGI_OnToggleQuickInfo(DebugGUIInput self, InputAction.CallbackContext obj) { }
        [Restores(DGI, "OnToggleDebug")] public static void DGI_OnToggleDebug(DebugGUIInput self, InputAction.CallbackContext obj) { }
        [Restores(DGI, "OnToggleMouseLock")] public static void DGI_OnToggleMouseLock(DebugGUIInput self, InputAction.CallbackContext obj) { }

        // ---------------------------------------------------------------- PlayerPrefValue / Bool / Float / String drawing
        [Restores("Core.Debugging.PlayerPrefValue", "Draw")]
        public static void PV_Draw(PlayerPrefValue self)
        {
            GUILayout.Label(string.Format("Not Implemented on {0}", self.GetType()), Array.Empty<GUILayoutOption>());
        }

        const string PB = "Core.Debugging.PlayerPrefBool";
        static bool PB_Value(PlayerPrefBool self) => PlayerPrefSerializedValue<bool, int>.__f_m_value(self);

        [Restores(PB, "GetLabel")]
        public static string PB_GetLabel(bool a_value, string a_label, bool a_showState)
        {
            if (!a_showState)
                return a_label;
            if (a_value)
                return "[" + a_label + "]";
            return a_label ?? "";
        }

        [Restores(PB, "GetLabel")]
        public static string PB_GetLabel(PlayerPrefBool self, bool a_showState)
        {
            return PlayerPrefBool.GetLabel(PB_Value(self), self.Label, a_showState);
        }

        [Restores(PB, "Draw_Button")]
        public static bool PB_Draw_Button(PlayerPrefBool self, string a_customLabel, bool a_showState)
        {
            if (!GUILayout.Button(PlayerPrefBool.GetLabel(PB_Value(self), a_customLabel, a_showState), Array.Empty<GUILayoutOption>()))
                return false;
            self.Value = !PB_Value(self);
            return true;
        }

        [Restores(PB, "Draw_Button")]
        public static bool PB_Draw_Button(PlayerPrefBool self, bool a_showState)
        {
            if (!GUILayout.Button(PlayerPrefBool.GetLabel(PB_Value(self), self.Label, a_showState), Array.Empty<GUILayoutOption>()))
                return false;
            self.Value = !PB_Value(self);
            return true;
        }

        [Restores(PB, "Draw_Toggle")]
        public static bool PB_Draw_Toggle(PlayerPrefBool self, GUIStyle a_style, bool a_showState)
        {
            bool result;
            if (a_style != null)
            {
                bool value = PB_Value(self);
                result = GUILayout.Toggle(value, PlayerPrefBool.GetLabel(PB_Value(self), self.Label, a_showState), a_style, Array.Empty<GUILayoutOption>());
            }
            else
            {
                bool value = PB_Value(self);
                result = GUILayout.Toggle(value, PlayerPrefBool.GetLabel(PB_Value(self), self.Label, a_showState), Array.Empty<GUILayoutOption>());
            }
            bool before = PB_Value(self);
            self.Value = result;
            return result != before;
        }

        [Restores("Core.Debugging.PlayerPrefFloat", "Draw_Slider")]
        public static void PF_Draw_Slider(PlayerPrefFloat self, float a_min, float a_max, GUIStyle a_style)
        {
            GUILayout.BeginVertical((GUIStyle)"box", Array.Empty<GUILayoutOption>());
            GUILayout.Label("<b>" + self.Label + "</b>", a_style, Array.Empty<GUILayoutOption>());
            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
            string text = string.Format("{0:00.00}", PlayerPrefValue<float>.__f_m_value(self));
            GUILayout.Label(text, a_style, new GUILayoutOption[] { GUILayout.Width(40f), GUILayout.Height(20f) });
            self.Value = GUILayout.HorizontalSlider(PlayerPrefValue<float>.__f_m_value(self), a_min, a_max, Array.Empty<GUILayoutOption>());
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        [Restores("Core.Debugging.PlayerPrefString", "Draw")]
        public static void PS_Draw(PlayerPrefString self)
        {
            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
            GUILayout.Label(self.Label, new GUILayoutOption[] { GUILayout.ExpandWidth(false) });
            GUILayout.Space(5f);
            string current = PlayerPrefValue<string>.__f_m_value(self);
            string text = GUILayout.TextField(current, new GUILayoutOption[] { GUILayout.ExpandWidth(true) });
            if (text != current)
                self.Value = text; // approx: inlined set_Value
            GUILayout.EndHorizontal();
        }
    }
}
