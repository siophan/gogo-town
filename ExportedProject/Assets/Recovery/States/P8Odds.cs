// par8 "odds": OverlayWindow DrawWindow / TryMove / TryResize, AssetStatusCollection`2.GetItemsWithStatus,
// NetworkProfileStats..cctor, ClientNetworking.IsWhitelistedComponent<T>, TwitchCommandRouter.IsCommandOnCooldown<T>,
// TwitchCommandRouter.History.IsOnCooldown<T>. Translated from Ghidra pseudocode + ISIL.
using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Debugging;
using Core.Debugging.AssetStatus;
using Core.Debugging.UI.Overlay.Window;
using Core.Managers;
using Core.Networking;
using Core.Twitch;
using Core.Twitch.Commands;
using Unity.Profiling;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Core.Debugging.UI.Overlay.Window.OverlayWindow (the rest of the type is in P7DbgCoreGuiB.cs)
    public static class P8OddsOverlay
    {
        const string OW = "Core.Debugging.UI.Overlay.Window.OverlayWindow";

        [Restores(OW, "DrawWindow")]
        public static void OW_DrawWindow(OverlayWindow self)
        {
            Rect rect = OverlayWindow.__f_m_rect(self);
            float width = rect.width;
            float height = rect.height;
            GUI.Box(new Rect(0f, 0f, width, height), GUIContent.none, GUI.skin.box);
            GUI.Box(new Rect(0f, 0f, width, 20f), OverlayWindow.__f_m_title(self));
            if (GUI.Button(new Rect(width - 20f, 0f, 20f, 20f), "x"))
                OverlayWindow.__bf_ToRemove(self) = true; // native inlines Close()
            else
                _ = Event.current.type; // native reads the event type here and discards it
            self.TryResize();
            Rect content = new Rect(5f, 25f, width - 10f, height - 20f - 10f);
            OverlayWindow.__f_m_contentRect(self) = content;
            using (new GUI.GroupScope(content))
            {
                if (Event.current.type == EventType.Repaint)
                    self.ProcessRepaintDelegate?.Invoke(self);
                self.ProcessGUIDelegate?.Invoke(self);
                self.DrawControlsDelegate?.Invoke(self);
            }
        }

        [Restores(OW, "TryMove")]
        public static void OW_TryMove(OverlayWindow self)
        {
            Event current = Event.current;
            if (!current.isMouse)
                return;
            bool down = current.type == EventType.MouseDown && current.button == 0;
            bool up = current.type == EventType.MouseUp && current.button == 0;
            Vector2 mouse = current.mousePosition;
            ref Rect rect = ref OverlayWindow.__f_m_rect(self);
            if (down && rect.x <= mouse.x && mouse.x < rect.x + rect.width && rect.y <= mouse.y && mouse.y < rect.y + 20f)
            {
                OverlayWindow.__f_m_dragging(self) = true;
                OverlayWindow.__f_m_clickedPosition(self) = mouse;
                OverlayWindow.__f_m_originalWindow(self) = rect;
                Event.current.Use();
            }
            if (OverlayWindow.__f_m_dragging(self))
            {
                if (current.type == EventType.MouseDrag)
                {
                    Vector3 clicked = OverlayWindow.__f_m_clickedPosition(self);
                    Rect original = OverlayWindow.__f_m_originalWindow(self);
                    rect.x = mouse.x - clicked.x + original.x;
                    rect.y = mouse.y - clicked.y + original.y;
                }
                if (up)
                {
                    OverlayWindow.__f_m_dragging(self) = false;
                    OverlayWindow.__f_m_position(self).Value = new Vector2(rect.x, rect.y);
                }
            }
        }

        [Restores(OW, "TryResize")]
        public static void OW_TryResize(OverlayWindow self)
        {
            Event current = Event.current;
            if (!current.isMouse)
                return;
            bool down = current.type == EventType.MouseDown && current.button == 0;
            bool up = current.type == EventType.MouseUp && current.button == 0;
            Vector2 mouse = current.mousePosition;
            ref Rect rect = ref OverlayWindow.__f_m_rect(self);
            float handleX = rect.width - 25f;
            float handleY = rect.height - 25f;
            if (down && handleX <= mouse.x && mouse.x < handleX + 25f && handleY <= mouse.y && mouse.y < handleY + 25f)
            {
                OverlayWindow.__f_m_resizing(self) = true;
                OverlayWindow.__f_m_clickedPosition(self) = mouse;
                OverlayWindow.__f_m_originalWindow(self) = rect;
            }
            if (OverlayWindow.__f_m_resizing(self))
            {
                if (current.type == EventType.MouseDrag)
                {
                    Vector3 clicked = OverlayWindow.__f_m_clickedPosition(self);
                    Rect original = OverlayWindow.__f_m_originalWindow(self);
                    rect.width = Mathf.Clamp(mouse.x - clicked.x + original.width, OverlayWindow.__f_s_minWindowWidth(), (float)Screen.width);
                    rect.height = Mathf.Clamp(mouse.y - clicked.y + original.height, OverlayWindow.__f_s_minWindowHeight(), (float)Screen.height);
                }
                if (up)
                {
                    OverlayWindow.__f_m_resizing(self) = false;
                    OverlayWindow.__f_m_size(self).Value = new Vector2(rect.width, rect.height);
                }
            }
        }
    }

    public static class P8OddsMisc
    {
        const string ASC = "Core.Debugging.AssetStatus.AssetStatusCollection`2";

        // Body of the compiler-generated <GetItemsWithStatus>d__6 iterator, written as a C# iterator.
        [Restores(ASC, "GetItemsWithStatus")]
        public static IEnumerable<ScriptableObject> ASC_GetItemsWithStatus<TType, TStatus>(AssetStatusCollection<TType, TStatus> self, string a_name)
            where TType : ScriptableObject where TStatus : struct, Enum
        {
            if (Enum.TryParse<TStatus>(a_name, out TStatus enumValue))
            {
                foreach (AssetStatusCollection<TType, TStatus>.Entry entry in self.m_entries)
                {
                    if (entry.Type != null)
                    {
                        if (entry.Status.Equals(enumValue))
                            yield return entry.Type;
                    }
                    else
                    {
                        Log.Error((object)string.Format("entry type #{0} is null in {1}", self.m_entries.IndexOf(entry), a_name), self);
                    }
                }
            }
        }

        [Restores("Core.Networking.NetworkProfileStats", ".cctor")]
        public static void NetworkProfileStats_cctor()
        {
            // approx: static readonly field is not assignable from the helper; set through reflection
            typeof(NetworkProfileStats).GetField("Category", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .SetValue(null, ProfilerCategory.Network);
            // Native then stores default values into SendUncompressedCount / SentCompressedCount / MessageBytesSentCount /
            // CompBytesSentCount (the ProfilerCounterValue constructor body is compiled out in the shipped build). The fields
            // are already default, and GGT.Recovery does not reference Unity.Profiling.Core, so nothing is written here.
        }

        [Restores("Core.Networking.ClientNetworking", "IsWhitelistedComponent")]
        public static bool ClientNetworking_IsWhitelistedComponent<T>() where T : IActorComponent
        {
            Type type = typeof(T);
            return type == typeof(ItemSizeModule.Component)
                || type == typeof(ActorEventModule.Component)
                || type == typeof(FluxModule.Component)
                || type == typeof(ActionsModule.Component);
        }

        [Restores("Core.Twitch.TwitchCommandRouter", "IsCommandOnCooldown")]
        public static bool Router_IsCommandOnCooldown<T>(TwitchCommandRouter self, string a_userId, string a_keyword, T a_command)
            where T : TwitchCommandsSO.CommandDefBase
        {
            int minuteCount = SingletonManager<CalendarManager>.Instance.m_time.MinuteCount; // native reads m_time.MinuteCount directly
            if (!TwitchCommandRouter.__f_m_commandHistory(self).TryGetValue(a_userId, out List<TwitchCommandRouter.History> histories))
                return false;
            foreach (TwitchCommandRouter.History history in histories)
            {
                if (history.Command == a_keyword)
                {
                    // native inlines History.IsOnCooldown<T>
                    if (0 < a_command.MaxTriggerCount && a_command.MaxTriggerCount <= history.TotalTriggerCount)
                        return true;
                    return minuteCount < a_command.TimeBetweenCommands + history.LastTriggerMinute;
                }
            }
            return false;
        }

        [Restores("Core.Twitch.TwitchCommandRouter/History", "IsOnCooldown")]
        public static bool History_IsOnCooldown<T>(ref TwitchCommandRouter.History self, int a_minuteCount, T a_command)
            where T : TwitchCommandsSO.CommandDefBase
        {
            if (a_command.MaxTriggerCount > 0 && self.TotalTriggerCount >= a_command.MaxTriggerCount)
                return true;
            return a_minuteCount < self.LastTriggerMinute + a_command.TimeBetweenCommands;
        }
    }
}
