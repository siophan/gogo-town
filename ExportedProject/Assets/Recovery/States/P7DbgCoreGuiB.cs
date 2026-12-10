using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Debugging;
using Core.Debugging.AssetStatus;
using Core.Actors;
using Core.Data;
using Core.Tools.Extensions;
using Core.Debugging.Attributes;
using Core.Debugging.UI;
using Core.Debugging.UI.Window;
using Core.Debugging.UI.Overlay.Window;
using Core.Utils;
using GGT.Recovery;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Core.Debugging.UI.DebugStyle (+ColourChoice, GUIColor, GUIColorDef) and the reflection-driven DebugProperty_* controls.
    public static class P7DbgCoreGuiB
    {
        // ---------------------------------------------------------------- DebugStyle
        const string DS = "Core.Debugging.UI.DebugStyle";

        [Restores(DS, "get_Skin")]
        public static GUISkin DS_get_Skin(DebugStyle self)
        {
            if (self.m_skin == null)
                self.m_skin = Resources.Load("Skin_Editor_Skin_Scene") as GUISkin;
            return self.m_skin;
        }

        [Restores(DS, "LoadTextures")]
        public static void DS_LoadTextures(DebugStyle self)
        {
            DebugStyle.GUIColorDef[] defs = self.m_colorDefs;
            for (int i = 0; i < defs.Length; i++)
            {
                DebugStyle.GUIColorDef def = defs[i];
                DebugStyle.GUIColorDef.__f_m_activeColours(def) = new DebugStyle.GUIColor(def); // inlined GUIColorDef.Init
            }
        }

        [Restores(DS + "/ColourChoice", "GetColour")]
        public static Color CC_GetColour(ref DebugStyle.ColourChoice self, Color a_baseColour)
        {
            switch (DebugStyle.ColourChoice.__f_m_colourType(ref self))
            {
                case DebugStyle.EColourType.AutoLight:
                    return ColourUtils.Lighten(a_baseColour, 0.25f);
                case DebugStyle.EColourType.AutoDark:
                    return ColourUtils.Darken(a_baseColour, 0.25f);
                case DebugStyle.EColourType.AutoText:
                {
                    Color.RGBToHSV(a_baseColour, out float h, out float s, out float v);
                    if (v > 0.25f)
                    {
                        s *= 0.25f;
                        v *= 0.25f;
                    }
                    else
                    {
                        s *= 1.25f;
                        v *= 1.25f;
                    }
                    return Color.HSVToRGB(h, s, v, true);
                }
                case DebugStyle.EColourType.Custom:
                    return DebugStyle.ColourChoice.__f_m_customColour(ref self);
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // ---------------------------------------------------------------- GUIColor
        const string GC = DS + "/GUIColor";

        [Restores(GC, ".ctor")]
        public static void GC_ctor(DebugStyle.GUIColor self, DebugStyle.GUIColorDef a_def)
        {
            DebugStyle.GUIColor.__f_m_colourDef(self) = a_def;
            self.Texture = new Texture2D(1, 1);
            self.Texture_Hover = new Texture2D(1, 1);
            Color baseColour = DebugStyle.GUIColorDef.__f_m_colour(a_def);
            DebugStyle.GUIColor.__f_m_cachedColour(self) = baseColour; // inlined get_NormalColour
            DebugStyle.GUIColor.__f_m_cachedColour_Hover(self) = DebugStyle.GUIColorDef.__f_m_hoverColour(a_def).GetColour(DebugStyle.GUIColorDef.__f_m_colour(a_def)); // inlined get_HoverColour
            DebugStyle.GUIColor.__f_m_cachedFontColour(self) = DebugStyle.GUIColorDef.__f_m_textColour(a_def).GetColour(DebugStyle.GUIColorDef.__f_m_colour(a_def)); // inlined get_NormalColour_Text
            Color hover = DebugStyle.GUIColorDef.__f_m_hoverColour(a_def).GetColour(DebugStyle.GUIColorDef.__f_m_colour(a_def));
            DebugStyle.GUIColor.__f_m_cachedFontColour_Hover(self) = DebugStyle.GUIColorDef.__f_m_textHoverColour(a_def).GetColour(hover); // inlined get_HoverColour_Text
            self.Refresh(true);
        }

        [Restores(GC, "Refresh")]
        public static bool GC_Refresh(DebugStyle.GUIColor self, bool a_force)
        {
            if (self.Texture == null)
                return false;
            bool changed = false;
            DebugStyle.GUIColorDef def = DebugStyle.GUIColor.__f_m_colourDef(self);

            if (DebugStyle.GUIColor.__f_m_cachedColour(self) != DebugStyle.GUIColorDef.__f_m_colour(def) || a_force)
            {
                DebugStyle.GUIColor.__f_m_cachedColour(self) = DebugStyle.GUIColorDef.__f_m_colour(def);
                self.Texture.SetPixel(0, 0, DebugStyle.GUIColor.__f_m_cachedColour(self));
                self.Texture.Apply(true, false);
                changed = true;
            }

            Color hover = DebugStyle.GUIColorDef.__f_m_hoverColour(def).GetColour(DebugStyle.GUIColorDef.__f_m_colour(def));
            if (DebugStyle.GUIColor.__f_m_cachedColour_Hover(self) != hover || a_force)
            {
                DebugStyle.GUIColor.__f_m_cachedColour_Hover(self) = DebugStyle.GUIColorDef.__f_m_hoverColour(def).GetColour(DebugStyle.GUIColorDef.__f_m_colour(def));
                self.Texture_Hover.SetPixel(0, 0, DebugStyle.GUIColor.__f_m_cachedColour_Hover(self));
                self.Texture_Hover.Apply(true, false);
                changed = true;
            }

            Color font = DebugStyle.GUIColorDef.__f_m_textColour(def).GetColour(DebugStyle.GUIColorDef.__f_m_colour(def));
            if (DebugStyle.GUIColor.__f_m_cachedFontColour(self) != font || a_force)
                DebugStyle.GUIColor.__f_m_cachedFontColour(self) = DebugStyle.GUIColorDef.__f_m_textColour(def).GetColour(DebugStyle.GUIColorDef.__f_m_colour(def));

            Color fontHover = DebugStyle.GUIColorDef.__f_m_textHoverColour(def).GetColour(DebugStyle.GUIColorDef.__f_m_hoverColour(def).GetColour(DebugStyle.GUIColorDef.__f_m_colour(def)));
            if (DebugStyle.GUIColor.__f_m_cachedFontColour_Hover(self) != fontHover || a_force)
                DebugStyle.GUIColor.__f_m_cachedFontColour_Hover(self) = DebugStyle.GUIColorDef.__f_m_textHoverColour(def).GetColour(DebugStyle.GUIColorDef.__f_m_hoverColour(def).GetColour(DebugStyle.GUIColorDef.__f_m_colour(def)));

            return changed;
        }

        // ---------------------------------------------------------------- GUIColorDef
        const string GCD = DS + "/GUIColorDef";

        [Restores(GCD, "get_NormalColour_Text")]
        public static Color GCD_get_NormalColour_Text(DebugStyle.GUIColorDef self)
            => DebugStyle.GUIColorDef.__f_m_textColour(self).GetColour(DebugStyle.GUIColorDef.__f_m_colour(self));

        [Restores(GCD, "get_HoverColour")]
        public static Color GCD_get_HoverColour(DebugStyle.GUIColorDef self)
            => DebugStyle.GUIColorDef.__f_m_hoverColour(self).GetColour(DebugStyle.GUIColorDef.__f_m_colour(self));

        [Restores(GCD, "get_HoverColour_Text")]
        public static Color GCD_get_HoverColour_Text(DebugStyle.GUIColorDef self)
        {
            Color hover = DebugStyle.GUIColorDef.__f_m_hoverColour(self).GetColour(DebugStyle.GUIColorDef.__f_m_colour(self));
            return DebugStyle.GUIColorDef.__f_m_textHoverColour(self).GetColour(hover);
        }

        [Restores(GCD, "Init")]
        public static void GCD_Init(DebugStyle.GUIColorDef self)
        {
            DebugStyle.GUIColorDef.__f_m_activeColours(self) = new DebugStyle.GUIColor(self);
        }

        [Restores(GCD, "TryRefresh")]
        public static bool GCD_TryRefresh(DebugStyle.GUIColorDef self)
        {
            if (DebugStyle.GUIColorDef.__f_m_activeColours(self) == null)
                self.Init();
            return DebugStyle.GUIColorDef.__f_m_activeColours(self).Refresh(false);
        }

        [Restores(GCD, "TryApply")]
        public static void GCD_TryApply(DebugStyle.GUIColorDef self)
        {
            foreach (string style in DebugStyle.GUIColorDef.__f_m_textStyles(self))
                self.SetTextStyle(style);
            foreach (string style in DebugStyle.GUIColorDef.__f_m_styles(self))
                self.SetStyle(style);
        }

        [Restores(GCD, "TryAdd")]
        public static void GCD_TryAdd(DebugStyle.GUIColorDef self, string a_style)
        {
            if (!DebugStyle.GUIColorDef.__f_m_styles(self).Contains(a_style))
                DebugStyle.GUIColorDef.__f_m_styles(self).Add(a_style);
            if (!DebugStyle.GUIColorDef.__f_m_textStyles(self).Contains(a_style))
                DebugStyle.GUIColorDef.__f_m_textStyles(self).Add(a_style);
        }

        [Restores(GCD, "SetTextStyle")]
        public static void GCD_SetTextStyle(DebugStyle.GUIColorDef self, string a_style)
        {
            GUIStyle style = GUI.skin.GetStyle(a_style);
            if (style == null)
                return;
            style.normal.textColor = DebugStyle.GUIColorDef.__f_m_activeColours(self).FontColour;
            style.hover.textColor = DebugStyle.GUIColorDef.__f_m_activeColours(self).FontColour_Hover;
            style.focused.textColor = DebugStyle.GUIColorDef.__f_m_activeColours(self).FontColour_Hover;
            style.active.textColor = DebugStyle.GUIColorDef.__f_m_activeColours(self).FontColour_Hover;
            style.onNormal.textColor = DebugStyle.GUIColorDef.__f_m_activeColours(self).FontColour_Hover;
            style.onHover.textColor = DebugStyle.GUIColorDef.__f_m_activeColours(self).FontColour_Hover;
            style.onFocused.textColor = DebugStyle.GUIColorDef.__f_m_activeColours(self).FontColour_Hover;
            style.onActive.textColor = DebugStyle.GUIColorDef.__f_m_activeColours(self).FontColour_Hover;
        }

        [Restores(GCD, "SetStyle")]
        public static void GCD_SetStyle(DebugStyle.GUIColorDef self, string a_style)
        {
            GUIStyle style = GUI.skin.GetStyle(a_style);
            if (style == null)
                return;
            style.normal.background = DebugStyle.GUIColorDef.__f_m_activeColours(self).Texture;
            style.hover.background = DebugStyle.GUIColorDef.__f_m_activeColours(self).Texture_Hover;
            style.focused.background = DebugStyle.GUIColorDef.__f_m_activeColours(self).Texture_Hover;
            style.active.background = DebugStyle.GUIColorDef.__f_m_activeColours(self).Texture_Hover;
            style.onNormal.background = DebugStyle.GUIColorDef.__f_m_activeColours(self).Texture_Hover;
            style.onHover.background = DebugStyle.GUIColorDef.__f_m_activeColours(self).Texture_Hover;
            style.onFocused.background = DebugStyle.GUIColorDef.__f_m_activeColours(self).Texture_Hover;
            style.onActive.background = DebugStyle.GUIColorDef.__f_m_activeColours(self).Texture_Hover;
        }

        // ---------------------------------------------------------------- DebugProperty (abstract base)
        // Placeholder constructors of the derived types chain to these base constructors with default (null) arguments,
        // so the base work is done by DP_Init / DPI_Init from each concrete type's .ctor helper with the real arguments.
        static void DP_Init(DebugProperty self, string a_parentPath, DebugPropertyAttribute attr, PropertyInfo propertyInfo)
        {
            self.Attr = attr;
            self.Info = propertyInfo;
            DebugProperty.__f_m_path(self) = string.Concat(new string[] { a_parentPath, ".", self.Info.DeclaringType.Name, ".", self.Info.Name });
            self.DoLoad();
        }

        static void DPI_Init(DebugProperty_Interval self, string a_parentPath, DebugPropertyAttribute attr, PropertyInfo propertyInfo)
        {
            DP_Init(self, a_parentPath, attr, propertyInfo);
            DebugIntervalAttribute interval = AttributeUtils.GetAttribute<DebugIntervalAttribute>(propertyInfo);
            if (interval == null)
            {
                DebugProperty_Interval.__f_m_interval(self) = self.fallbackInterval;
                DebugProperty_Interval.__f_m_min(self) = -1f;
                DebugProperty_Interval.__f_m_max(self) = -1f;
            }
            else
            {
                DebugProperty_Interval.__f_m_interval(self) = interval.Interval;
                DebugProperty_Interval.__f_m_min(self) = interval.Min;
                DebugProperty_Interval.__f_m_max(self) = interval.Max;
            }
        }

        [Restores("Core.Debugging.UI.Window.DebugProperty", ".ctor")]
        public static void DP_ctor(DebugProperty self, string a_parentPath, DebugPropertyAttribute attr, PropertyInfo propertyInfo)
        {
            if (propertyInfo == null) // approx: only reached through derived placeholder ctors with default args; the derived helpers redo this
                return;
            DP_Init(self, a_parentPath, attr, propertyInfo);
        }

        [Restores("Core.Debugging.UI.Window.DebugProperty", "Create")]
        public static DebugProperty DP_Create(string a_parentPath, DebugPropertyAttribute attr, PropertyInfo propertyInfo)
        {
            if (propertyInfo.PropertyType == typeof(string))
                return new DebugProperty_String(a_parentPath, attr, propertyInfo);
            if (propertyInfo.PropertyType == typeof(bool))
                return new DebugProperty_Bool(a_parentPath, attr, propertyInfo);
            if (propertyInfo.PropertyType == typeof(int))
                return new DebugProperty_Int(a_parentPath, attr, propertyInfo);
            if (propertyInfo.PropertyType == typeof(float))
                return new DebugProperty_Float(a_parentPath, attr, propertyInfo);
            return null;
        }

        [Restores("Core.Debugging.UI.Window.DebugProperty", "Draw")]
        public static void DP_Draw(DebugProperty self, float a_width)
        {
            self.DrawInternal(a_width);
            GUILayout.Label(self.Attr.Description, Array.Empty<GUILayoutOption>());
        }

        // ---------------------------------------------------------------- DebugProperty_Bool
        const string DPB = "Core.Debugging.UI.Window.DebugProperty_Bool";

        [Restores(DPB, ".ctor")]
        public static void DPB_ctor(DebugProperty_Bool self, string a_parentPath, DebugPropertyAttribute attr, PropertyInfo propertyInfo)
        {
            DP_Init(self, a_parentPath, attr, propertyInfo); // approx: base ctor work redone with the real arguments
        }

        [Restores(DPB, "DrawInternal")]
        public static void DPB_DrawInternal(DebugProperty_Bool self, float a_width)
        {
            bool value = (bool)self.Info.GetValue(null, null);
            bool result = GUILayout.Toggle(value, self.Attr.Name, new GUILayoutOption[] { GUILayout.Width(a_width) });
            if (result != value)
            {
                self.Info.SetValue(null, result, null);
                self.DoSave();
            }
        }

        [Restores(DPB, "DoLoad")]
        public static void DPB_DoLoad(DebugProperty_Bool self)
        {
            bool current = (bool)self.Info.GetValue(null, null);
            int stored = PlayerPrefs.GetInt(DebugProperty.__f_m_path(self), current ? 1 : 0);
            self.Info.SetValue(null, stored == 1, null);
        }

        [Restores(DPB, "DoSave")]
        public static void DPB_DoSave(DebugProperty_Bool self)
        {
            PlayerPrefs.SetInt(DebugProperty.__f_m_path(self), (bool)self.Info.GetValue(null, null) ? 1 : 0);
        }

        // ---------------------------------------------------------------- DebugProperty_String
        const string DPS = "Core.Debugging.UI.Window.DebugProperty_String";

        [Restores(DPS, ".ctor")]
        public static void DPS_ctor(DebugProperty_String self, string a_parentPath, DebugPropertyAttribute attr, PropertyInfo propertyInfo)
        {
            DP_Init(self, a_parentPath, attr, propertyInfo); // approx: base ctor work redone with the real arguments
        }

        [Restores(DPS, "DrawInternal")]
        public static void DPS_DrawInternal(DebugProperty_String self, float a_width)
        {
            string value = (string)self.Info.GetValue(null, null);
            string result = GUILayout.TextField(value, new GUILayoutOption[] { GUILayout.Width(a_width) });
            if (result != value)
            {
                self.Info.SetValue(null, result, null);
                self.DoSave();
            }
        }

        [Restores(DPS, "DoLoad")]
        public static void DPS_DoLoad(DebugProperty_String self)
        {
            string path = DebugProperty.__f_m_path(self);
            string stored = PlayerPrefs.GetString(path, (string)self.Info.GetValue(null, null));
            self.Info.SetValue(null, stored, null);
        }

        [Restores(DPS, "DoSave")]
        public static void DPS_DoSave(DebugProperty_String self)
        {
            string path = DebugProperty.__f_m_path(self);
            PlayerPrefs.SetString(path, (string)self.Info.GetValue(null, null));
        }

        // ---------------------------------------------------------------- DebugProperty_Interval
        const string DPI = "Core.Debugging.UI.Window.DebugProperty_Interval";

        [Restores(DPI, ".ctor")]
        public static void DPI_ctor(DebugProperty_Interval self, string a_parentPath, DebugPropertyAttribute attr, PropertyInfo propertyInfo)
        {
            if (propertyInfo == null) // approx: only reached through derived placeholder ctors with default args; the derived helpers redo this
                return;
            DPI_Init(self, a_parentPath, attr, propertyInfo);
        }

        [Restores(DPI, "get_StringValue")]
        public static string DPI_get_StringValue(DebugProperty_Interval self) => self.Info.GetValue(null, null).ToString();

        [Restores(DPI, "get_Interval")]
        public static float DPI_get_Interval(DebugProperty_Interval self)
        {
            float interval = DebugProperty_Interval.__f_m_interval(self);
            if (interval == -1f)
                return self.fallbackInterval;
            return interval;
        }

        static float DPI_IntervalInline(DebugProperty_Interval self)
        {
            float interval = DebugProperty_Interval.__f_m_interval(self);
            return interval == -1f ? self.fallbackInterval : interval; // inlined get_Interval
        }

        // ---------------------------------------------------------------- DebugProperty_Float
        const string DPF = "Core.Debugging.UI.Window.DebugProperty_Float";

        [Restores(DPF, ".ctor")]
        public static void DPF_ctor(DebugProperty_Float self, string a_parentPath, DebugPropertyAttribute attr, PropertyInfo propertyInfo)
        {
            DPI_Init(self, a_parentPath, attr, propertyInfo); // approx: base ctor work redone with the real arguments
        }

        [Restores(DPF, "get_Value")]
        public static float DPF_get_Value(DebugProperty_Float self) => (float)self.Info.GetValue(null, null);

        [Restores(DPF, "get_canIncrease")]
        public static bool DPF_get_canIncrease(DebugProperty_Float self)
        {
            float value = (float)self.Info.GetValue(null, null);
            return DebugProperty_Interval.__f_m_max(self) > value;
        }

        [Restores(DPF, "get_canDecrease")]
        public static bool DPF_get_canDecrease(DebugProperty_Float self)
        {
            float value = (float)self.Info.GetValue(null, null);
            return value > DebugProperty_Interval.__f_m_min(self);
        }

        [Restores(DPF, "TryCastFromString")]
        public static void DPF_TryCastFromString(DebugProperty_Float self, string val)
        {
            if (float.TryParse(val, out float result))
            {
                self.Info.SetValue(null, result, null);
                self.DoSave();
            }
        }

        [Restores(DPF, "Increase")]
        public static void DPF_Increase(DebugProperty_Float self)
        {
            float value = (float)self.Info.GetValue(null, null);
            float next = DPI_IntervalInline(self) + value;
            float max = DebugProperty_Interval.__f_m_max(self);
            if (max != -1f && next > max)
                next = max;
            self.Info.SetValue(null, next, null);
            self.DoSave();
        }

        [Restores(DPF, "Decrease")]
        public static void DPF_Decrease(DebugProperty_Float self)
        {
            float value = (float)self.Info.GetValue(null, null);
            float next = value - DPI_IntervalInline(self);
            float min = DebugProperty_Interval.__f_m_min(self);
            if (min != -1f && !(next >= min))
                next = min;
            self.Info.SetValue(null, next, null);
            self.DoSave();
        }

        [Restores(DPF, "DoLoad")]
        public static void DPF_DoLoad(DebugProperty_Float self)
        {
            string path = DebugProperty.__f_m_path(self);
            float stored = PlayerPrefs.GetFloat(path, (float)self.Info.GetValue(null, null));
            self.Info.SetValue(null, stored, null);
        }

        [Restores(DPF, "DoSave")]
        public static void DPF_DoSave(DebugProperty_Float self)
        {
            string path = DebugProperty.__f_m_path(self);
            PlayerPrefs.SetFloat(path, (float)self.Info.GetValue(null, null));
        }

        // ---------------------------------------------------------------- DebugProperty_Int
        const string DPN = "Core.Debugging.UI.Window.DebugProperty_Int";

        [Restores(DPN, ".ctor")]
        public static void DPN_ctor(DebugProperty_Int self, string a_parentPath, DebugPropertyAttribute attr, PropertyInfo propertyInfo)
        {
            DPI_Init(self, a_parentPath, attr, propertyInfo); // approx: base ctor work redone with the real arguments
        }

        [Restores(DPN, "get_Value")]
        public static int DPN_get_Value(DebugProperty_Int self) => (int)self.Info.GetValue(null, null);

        [Restores(DPN, "get_canIncrease")]
        public static bool DPN_get_canIncrease(DebugProperty_Int self)
        {
            int value = (int)self.Info.GetValue(null, null);
            return DebugProperty_Interval.__f_m_max(self) > (float)value;
        }

        [Restores(DPN, "get_canDecrease")]
        public static bool DPN_get_canDecrease(DebugProperty_Int self)
        {
            int value = (int)self.Info.GetValue(null, null);
            return (float)value > DebugProperty_Interval.__f_m_min(self);
        }

        [Restores(DPN, "TryCastFromString")]
        public static void DPN_TryCastFromString(DebugProperty_Int self, string val)
        {
            if (int.TryParse(val, out int result))
            {
                self.Info.SetValue(null, result, null);
                self.DoSave();
            }
        }

        [Restores(DPN, "Increase")]
        public static void DPN_Increase(DebugProperty_Int self)
        {
            int value = (int)self.Info.GetValue(null, null);
            float next = (float)value + DPI_IntervalInline(self);
            float max = DebugProperty_Interval.__f_m_max(self);
            if (max != -1f && next > max)
                next = max;
            self.Info.SetValue(null, Mathf.FloorToInt(next), null);
            self.DoSave();
        }

        [Restores(DPN, "Decrease")]
        public static void DPN_Decrease(DebugProperty_Int self)
        {
            int value = (int)self.Info.GetValue(null, null);
            float next = (float)value - DPI_IntervalInline(self);
            float min = DebugProperty_Interval.__f_m_min(self);
            if (min != -1f && !(next >= min))
                next = min;
            self.Info.SetValue(null, Mathf.FloorToInt(next), null);
            self.DoSave();
        }

        [Restores(DPN, "DoLoad")]
        public static void DPN_DoLoad(DebugProperty_Int self)
        {
            string path = DebugProperty.__f_m_path(self);
            int stored = PlayerPrefs.GetInt(path, (int)self.Info.GetValue(null, null));
            self.Info.SetValue(null, stored, null);
        }

        [Restores(DPN, "DoSave")]
        public static void DPN_DoSave(DebugProperty_Int self)
        {
            string path = DebugProperty.__f_m_path(self);
            PlayerPrefs.SetInt(path, (int)self.Info.GetValue(null, null));
        }
    }

    // Core.Debugging.UI.Window.DebugWindowTabControl
    public static class P7DbgCoreGuiBTabs
    {
        const string TC = "Core.Debugging.UI.Window.DebugWindowTabControl";

        [Restores(TC, ".ctor")]
        public static void TC_ctor(DebugWindowTabControl self, List<(DebugWindowAttribute Attribute, IDebugWindow Window)> a_windows)
        {
            DebugWindowTabControl.__f_m_availableWindowNames(self) = new List<string>();
            self.CurrentWindowIndex = new PlayerPrefInt(null, null, 0, false); // approx: native inlines the ctor (only m_default = 0); key strings are compiled out
            DebugWindowTabControl.__bf_AvailableWindows(self) = new List<IDebugWindow>();
            self.HasPerformedLayout = new Dictionary<IDebugWindow, bool>();
            self.OnWindowChanged = new Callback<int>();
            DebugWindowTabControl.__f_m_windows(self) = a_windows;
            self.UpdateAvailableWindows();
        }

        [Restores(TC, "PausesGame")]
        public static bool TC_PausesGame(DebugWindowTabControl self)
        {
            IDebugWindow current = DebugWindowTabControl.__bf_CurrentWindow(self);
            if (current == null)
                return true;
            return current.PausesGame();
        }

        [Restores(TC, "OnSelected")]
        public static void TC_OnSelected(DebugWindowTabControl self) { }

        [Restores(TC, "HandleInputInternal")]
        public static void TC_HandleInputInternal(DebugWindowTabControl self) { }

        [Restores(TC, "Enable")]
        public static void TC_Enable(DebugWindowTabControl self)
        {
            IDebugWindow current = DebugWindowTabControl.__bf_CurrentWindow(self);
            if (current != null && !current.Enabled)
                current.OnEnabled();
        }

        [Restores(TC, "Disable")]
        public static void TC_Disable(DebugWindowTabControl self)
        {
            IDebugWindow current = DebugWindowTabControl.__bf_CurrentWindow(self);
            if (current != null && current.Enabled)
                current.OnDisabled();
        }

        [Restores(TC, "DrawInternal")]
        public static void TC_DrawInternal(DebugWindowTabControl self)
        {
            self.UpdateAvailableWindows();
            GUILayout.BeginVertical(Array.Empty<GUILayoutOption>());
            List<string> names = DebugWindowTabControl.__f_m_availableWindowNames(self);
            int selected = PlayerPrefValue<int>.__f_m_value(self.CurrentWindowIndex);
            for (int i = 0; i < names.Count; i++)
            {
                string label = names[i];
                if (i == PlayerPrefValue<int>.__f_m_value(self.CurrentWindowIndex))
                    label = "[" + label + "]";
                if (DebugGUILayout.Button(label))
                    selected = i;
            }
            if (selected != PlayerPrefValue<int>.__f_m_value(self.CurrentWindowIndex))
            {
                self.CurrentWindowIndex.Value = selected;
                if (self.OnWindowChanged != null)
                    self.OnWindowChanged.Invoke(PlayerPrefValue<int>.__f_m_value(self.CurrentWindowIndex));
            }
            GUILayout.EndVertical();
        }

        static void TC_ClampInline(DebugWindowTabControl self)
        {
            if (PlayerPrefValue<int>.__f_m_value(self.CurrentWindowIndex) < 0)
                self.CurrentWindowIndex.Value = DebugWindowTabControl.__bf_AvailableWindows(self).Count - 1;
            else if (PlayerPrefValue<int>.__f_m_value(self.CurrentWindowIndex) >= DebugWindowTabControl.__f_m_availableWindowNames(self).Count)
                self.CurrentWindowIndex.Value = 0;
        }

        [Restores(TC, "UpdateAvailableWindows")]
        public static void TC_UpdateAvailableWindows(DebugWindowTabControl self)
        {
            List<string> names = DebugWindowTabControl.__f_m_availableWindowNames(self);
            List<IDebugWindow> available = DebugWindowTabControl.__bf_AvailableWindows(self);
            names.Clear();
            available.Clear();
            List<(DebugWindowAttribute Attribute, IDebugWindow Window)> windows = DebugWindowTabControl.__f_m_windows(self);
            for (int i = 0; i < windows.Count; i++)
            {
                if (windows[i].Window.IsAvailable())
                {
                    names.Add(windows[i].Attribute.Name);
                    available.Add(windows[i].Window);
                }
            }
            TC_ClampInline(self); // inlined ClampCurrentWindow
            if (available.Count == 0)
                return;
            IDebugWindow next = available[PlayerPrefValue<int>.__f_m_value(self.CurrentWindowIndex)];
            if (DebugWindowTabControl.__bf_CurrentWindow(self) == next)
                return;
            if (DebugWindowTabControl.__bf_CurrentWindow(self) != null)
                DebugWindowTabControl.__bf_CurrentWindow(self).OnDisabled();
            DebugWindowTabControl.__bf_CurrentWindow(self) = available[PlayerPrefValue<int>.__f_m_value(self.CurrentWindowIndex)];
            if (DebugWindowTabControl.__bf_CurrentWindow(self) != null)
                DebugWindowTabControl.__bf_CurrentWindow(self).OnEnabled();
            if (self.OnWindowChanged != null)
                self.OnWindowChanged.Invoke(PlayerPrefValue<int>.__f_m_value(self.CurrentWindowIndex));
        }

        [Restores(TC, "ClampCurrentWindow")]
        public static void TC_ClampCurrentWindow(DebugWindowTabControl self) => TC_ClampInline(self);
    }

    // Core.Debugging.UI.Window.DebugWindow_Generated (+DebugCommand)
    public static class P7DbgCoreGuiBGen
    {
        const string DWG = "Core.Debugging.UI.Window.DebugWindow_Generated";

        [Restores(DWG, ".ctor")]
        public static void DWG_ctor(DebugWindow_Generated self)
        {
            DebugWindow_Generated.__f_Elements(self) = new List<DebugWindow_Generated.IDebugElement>();
        }

        [Restores(DWG, "Init")]
        public static void DWG_Init(DebugWindow_Generated self) { }

        [Restores(DWG, "SetCategory")]
        public static void DWG_SetCategory(DebugWindow_Generated self, string category, List<MemberInfo> members)
        {
            DebugWindow_Generated.__f_Category(self) = category;
            for (int i = 0; i < members.Count; i++)
            {
                DebugMethodAttribute method = AttributeUtils.GetAttribute<DebugMethodAttribute>(members[i]);
                if (method != null)
                    DebugWindow_Generated.__f_Elements(self).Add(new DebugWindow_Generated.DebugCommand(method, members[i] as MethodInfo));
                DebugPropertyAttribute property = AttributeUtils.GetAttribute<DebugPropertyAttribute>(members[i]);
                if (property != null)
                {
                    DebugProperty created = DebugProperty.Create("debug." + category, property, members[i] as PropertyInfo);
                    if (created != null)
                        DebugWindow_Generated.__f_Elements(self).Add(created);
                }
            }
        }

        [Restores(DWG, "Draw")]
        public static void DWG_Draw(DebugWindow_Generated self, float a_windowWidth, float a_windowHeight)
        {
            DebugWindow_Generated.__f_m_scrollPosition(self) = GUILayout.BeginScrollView(DebugWindow_Generated.__f_m_scrollPosition(self), Array.Empty<GUILayoutOption>());
            GUILayout.BeginVertical(Array.Empty<GUILayoutOption>());
            List<DebugWindow_Generated.IDebugElement> elements = DebugWindow_Generated.__f_Elements(self);
            for (int i = 0; i < elements.Count; i++)
            {
                GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
                elements[i].Draw(150f);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
        }

        const string DC = DWG + "/DebugCommand";

        [Restores(DC, ".ctor")]
        public static void DC_ctor(ref DebugWindow_Generated.DebugCommand self, DebugMethodAttribute attr, MethodInfo methodInfo)
        {
            self.Attr = attr;
            self.Info = methodInfo;
        }

        [Restores(DC, "Run")]
        public static void DC_Run(ref DebugWindow_Generated.DebugCommand self)
        {
            try
            {
                self.Info.Invoke(null, null);
            }
            catch (Exception e)
            {
                Log.Error("Command Failed: " + e.ToString(), null);
            }
        }

        [Restores(DC, "Draw")]
        public static void DC_Draw(ref DebugWindow_Generated.DebugCommand self, float a_width)
        {
            if (GUILayout.Button(self.Attr.Name, new GUILayoutOption[] { GUILayout.Width(a_width) }))
                self.Run();
            GUILayout.Label(self.Attr.Description, Array.Empty<GUILayoutOption>());
        }
    }

    // Core.Debugging.AssetStatus.AssetStatusCollection`2 and ActorTypeStatusCollection
    public static class P7DbgCoreGuiBAsset
    {
        const string ASC = "Core.Debugging.AssetStatus.AssetStatusCollection`2";

        [Restores(ASC, "GetStatusNames")]
        public static string[] ASC_GetStatusNames<TType, TStatus>(AssetStatusCollection<TType, TStatus> self)
            where TType : ScriptableObject where TStatus : struct, Enum
            => Enum.GetNames(typeof(TStatus));

        [Restores(ASC, "GetStatus")]
        public static string ASC_GetStatus<TType, TStatus>(AssetStatusCollection<TType, TStatus> self, ScriptableObject a_object)
            where TType : ScriptableObject where TStatus : struct, Enum
        {
            foreach (AssetStatusCollection<TType, TStatus>.Entry entry in self.m_entries)
            {
                if (entry.Type == a_object)
                    return entry.Status.ToString();
            }
            return string.Empty;
        }

        [Restores(ASC, "Set")]
        public static void ASC_Set<TType, TStatus>(AssetStatusCollection<TType, TStatus> self, ScriptableObject a_target, string a_value)
            where TType : ScriptableObject where TStatus : struct, Enum
        {
            for (int i = 0; i < self.m_entries.Count; i++)
            {
                AssetStatusCollection<TType, TStatus>.Entry entry = self.m_entries[i];
                if (entry.Type == a_target && Enum.TryParse<TStatus>(a_value, false, out TStatus status))
                {
                    entry.Status = status;
                    self.m_entries[i] = entry;
                    self.TriggerOnChange(); // inlined in native: OnChange?.Invoke()
                    return;
                }
            }
        }

        [Restores(ASC, "OnEnable")]
        public static void ASC_OnEnable<TType, TStatus>(AssetStatusCollection<TType, TStatus> self)
            where TType : ScriptableObject where TStatus : struct, Enum { }

        [Restores(ASC, "Refresh")]
        public static void ASC_Refresh<TType, TStatus>(AssetStatusCollection<TType, TStatus> self)
            where TType : ScriptableObject where TStatus : struct, Enum { }

        [Restores(ASC, "Contains")]
        public static bool ASC_Contains<TType, TStatus>(AssetStatusCollection<TType, TStatus> self, TType a_type)
            where TType : ScriptableObject where TStatus : struct, Enum
        {
            foreach (AssetStatusCollection<TType, TStatus>.Entry entry in self.m_entries)
            {
                if (entry.Type == a_type)
                    return true;
            }
            return false;
        }

        [Restores(ASC, "HasValue")]
        public static bool ASC_HasValue<TType, TStatus>(AssetStatusCollection<TType, TStatus> self, TType a_type)
            where TType : ScriptableObject where TStatus : struct, Enum
        {
            foreach (AssetStatusCollection<TType, TStatus>.Entry entry in self.m_entries)
            {
                if (entry.Type == a_type)
                    return true;
            }
            return false;
        }

        [Restores(ASC, "Clean")]
        public static void ASC_Clean<TType, TStatus>(AssetStatusCollection<TType, TStatus> self)
            where TType : ScriptableObject where TStatus : struct, Enum
        {
            List<TType> seen = new List<TType>();
            for (int i = self.m_entries.Count - 1; i >= 0; i--)
            {
                TType type = self.m_entries[i].Type;
                if (type != null && self.CanAutoAdd(type) && !seen.Contains(type))
                {
                    seen.Add(type);
                    continue;
                }
                self.m_entries.RemoveAt(i);
            }
        }

        [Restores(ASC, "CanAutoAdd")]
        public static bool ASC_CanAutoAdd<TType, TStatus>(AssetStatusCollection<TType, TStatus> self, TType a_object)
            where TType : ScriptableObject where TStatus : struct, Enum => true;

        [Restores("Core.Debugging.AssetStatus.ActorTypeStatusCollection", "CanAutoAdd")]
        public static bool ATS_CanAutoAdd(ActorTypeStatusCollection self, ActorType a_object)
        {
            if (self.m_includedTypes.Length != 0)
            {
                Type type = a_object.GetType();
                bool included = false;
                for (int i = 0; i < self.m_includedTypes.Length; i++)
                {
                    Type candidate = TypeRef.__f_m_type(self.m_includedTypes[i]); // inlined TypeRef.Type
                    if (candidate == type || type.InheritsFrom(candidate))
                    {
                        included = true;
                        break;
                    }
                }
                if (!included)
                    return false;
            }
            if (self.m_excludedTypes.Length == 0)
                return true;
            Type objectType = a_object.GetType();
            for (int i = 0; i < self.m_excludedTypes.Length; i++)
            {
                Type candidate = TypeRef.__f_m_type(self.m_excludedTypes[i]); // inlined TypeRef.Type
                if (candidate == objectType || objectType.InheritsFrom(candidate))
                    return false;
            }
            return true;
        }
    }

    // DebugProperty_Interval.DrawInternal and PlayerPrefInt.Draw (IMGUI)
    public static class P7DbgCoreGuiBDraw
    {
        [Restores("Core.Debugging.UI.Window.DebugProperty_Interval", "DrawInternal")]
        public static void DPI_DrawInternal(DebugProperty_Interval self, float a_width)
        {
            GUILayout.BeginHorizontal(new GUILayoutOption[] { GUILayout.Width(a_width) });
            bool changed = false;
            GUI.enabled = self.canDecrease;
            if (GUILayout.Button("-", new GUILayoutOption[] { GUILayout.Width(20f) }))
            {
                self.Decrease();
                changed = true;
            }
            GUI.enabled = true;
            string text = GUILayout.TextField(self.Info.GetValue(null, null).ToString(), Array.Empty<GUILayoutOption>());
            GUI.enabled = self.canIncrease;
            if (GUILayout.Button("+", new GUILayoutOption[] { GUILayout.Width(20f) }))
            {
                self.Increase();
                changed = true;
            }
            GUI.enabled = true;
            if (!changed && text != self.Info.GetValue(null, null).ToString())
                self.TryCastFromString(text);
            GUILayout.EndHorizontal();
        }

        [Restores("Core.Debugging.PlayerPrefInt", "Draw")]
        public static bool PI_Draw(PlayerPrefInt self, int a_min, int a_max, int a_interval, GUIStyle a_buttonStyle, GUIStyle a_textStyle)
        {
            if (a_buttonStyle == null)
                a_buttonStyle = GUIStyleHelper.GetStyle("Button");
            if (a_textStyle == null)
                a_textStyle = GUIStyleHelper.GetStyle("Label");
            int original = PlayerPrefValue<int>.__f_m_value(self);
            GUILayout.Label(self.Label, a_textStyle, Array.Empty<GUILayoutOption>());
            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
            float size = a_buttonStyle.CalcHeight(new GUIContent("-"), 15f);
            bool minus = GUILayout.Button("-", a_buttonStyle, new GUILayoutOption[] { GUILayout.Width(size) });
            string text = GUILayout.TextField(PlayerPrefValue<int>.__f_m_value(self).ToString(), a_textStyle, Array.Empty<GUILayoutOption>());
            bool plus = GUILayout.Button("+", a_buttonStyle, new GUILayoutOption[] { GUILayout.Width(size) });
            GUILayout.EndHorizontal();
            int value = PlayerPrefValue<int>.__f_m_value(self);
            if (text != null && int.TryParse(text, out int parsed) && parsed != PlayerPrefValue<int>.__f_m_value(self))
                value = parsed;
            else if (plus)
                value = PlayerPrefValue<int>.__f_m_value(self) + a_interval;
            else if (minus)
                value = PlayerPrefValue<int>.__f_m_value(self) - a_interval;
            if (value < a_min)
                value = a_min;
            else if (value > a_max)
                value = a_max;
            self.Value = value;
            return original != PlayerPrefValue<int>.__f_m_value(self);
        }
    }

    // Core.Debugging.UI.Overlay.Window.OverlayWindow (layout and outer draw; DrawWindow/TryMove/TryResize stay placeholders)
    public static class P7DbgCoreGuiBOverlay
    {
        const string OW = "Core.Debugging.UI.Overlay.Window.OverlayWindow";

        [Restores(OW, ".cctor")]
        public static void OW_cctor()
        {
            OverlayWindow.__f_s_minWindowWidth() = 60f;
            OverlayWindow.__f_s_minWindowHeight() = 60f;
        }

        [Restores(OW, "get_s_maxWindowWidth")]
        public static float OW_get_s_maxWindowWidth() => (float)Screen.width;

        [Restores(OW, "get_s_maxWindowHeight")]
        public static float OW_get_s_maxWindowHeight() => (float)Screen.height;

        [Restores(OW, "get_ContentPosition")]
        public static Vector2 OW_get_ContentPosition(OverlayWindow self)
        {
            Vector2 position = PlayerPrefSerializedValue<Vector2, string>.__f_m_value(OverlayWindow.__f_m_position(self));
            return new Vector2(position.x + 5f, position.y + 25f);
        }

        [Restores(OW, "get_Viewport")]
        public static Rect OW_get_Viewport(OverlayWindow self)
        {
            Rect content = OverlayWindow.__f_m_contentRect(self);
            return new Rect(0f, 0f, content.width, content.height);
        }

        [Restores(OW, ".ctor")]
        public static void OW_ctor(OverlayWindow self, string a_id, string a_title, Rect a_rect, OverlayWindow.OverlayDelegate a_drawControlsDelegate, OverlayWindow.OverlayDelegate a_processInputDelegate, OverlayWindow.OverlayDelegate a_processRepaintDelegate, OverlayWindow.OverlayDelegate a_processGUIDelegate)
        {
            OverlayWindow.__bf_Id(self) = a_id;
            OverlayWindow.__f_m_rect(self) = a_rect;
            OverlayWindow.__f_m_title(self) = a_title;
            OverlayWindow.__bf_DrawControlsDelegate(self) = a_drawControlsDelegate;
            OverlayWindow.__bf_ProcessInputDelegate(self) = a_processInputDelegate;
            OverlayWindow.__bf_ProcessRepaintDelegate(self) = a_processRepaintDelegate;
            OverlayWindow.__bf_ProcessGUIDelegate(self) = a_processGUIDelegate;
            self.TryLoadLayout();
        }

        [Restores(OW, "TryLoadLayout")]
        public static void OW_TryLoadLayout(OverlayWindow self)
        {
            ref Rect rect = ref OverlayWindow.__f_m_rect(self);
            OverlayWindow.__f_m_position(self) = new PlayerPrefVector2("window." + self.Id + ".position", string.Empty, rect.position, false);
            OverlayWindow.__f_m_size(self) = new PlayerPrefVector2("window." + self.Id + ".size", string.Empty, rect.size, false);
            rect.size = PlayerPrefSerializedValue<Vector2, string>.__f_m_value(OverlayWindow.__f_m_size(self));
            rect.position = PlayerPrefSerializedValue<Vector2, string>.__f_m_value(OverlayWindow.__f_m_position(self));
            Vector2 position = PlayerPrefSerializedValue<Vector2, string>.__f_m_value(OverlayWindow.__f_m_position(self));
            float x = position.x;
            float y = position.y;
            float maxX = (float)Screen.width - PlayerPrefSerializedValue<Vector2, string>.__f_m_value(OverlayWindow.__f_m_size(self)).x;
            if (0f > x)
                x = 0f;
            else if (x > maxX)
                x = maxX;
            float maxY = (float)Screen.height - PlayerPrefSerializedValue<Vector2, string>.__f_m_value(OverlayWindow.__f_m_size(self)).y;
            if (0f > y)
                y = 0f;
            else if (y > maxY)
                y = maxY;
            OverlayWindow.__f_m_position(self).Value = new Vector2(x, y);
        }

        [Restores(OW, "DrawWindows")]
        public static void OW_DrawWindows(OverlayWindow self)
        {
            OverlayWindow.__bf_ProcessInputDelegate(self)?.Invoke(self);
            ref Rect rect = ref OverlayWindow.__f_m_rect(self);
            float y = rect.y;
            float maxY = (float)Screen.height + rect.height - 40f;
            if (0f > y)
                y = 0f;
            else if (y > maxY)
                y = maxY;
            rect.y = y;
            float x = rect.x;
            float maxX = (float)Screen.width + rect.width - 40f;
            float minX = 40f - rect.width;
            if (minX > x)
                x = minX;
            else if (x > maxX)
                x = maxX;
            rect.x = x;
            Vector2 size = PlayerPrefSerializedValue<Vector2, string>.__f_m_value(OverlayWindow.__f_m_size(self));
            OverlayWindow.__f_m_unscaledRect(self) = new Rect(rect.x, rect.y, size.x, size.y);
            using (new GUI.GroupScope(OverlayWindow.__f_m_rect(self)))
            {
                self.DrawWindow();
            }
            self.TryMove();
        }

        [Restores(OW, "Close")]
        public static void OW_Close(OverlayWindow self)
        {
            OverlayWindow.__bf_ToRemove(self) = true;
        }
    }
}
