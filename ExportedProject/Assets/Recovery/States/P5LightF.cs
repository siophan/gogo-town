using System;
using System.Collections.Generic;
using Core.Managers;
using Core.Networking.Chat;
using Core.Player;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par5, area "light": multiplayer chat entry and its pooled table. Translated from Ghidra pseudocode.
    public static class P5LightF {
        // ==== UIV_ChatEntry =======================================================================
        // @ 0x1809DFBF0: shows / hides the avatar block and indents the text container next to it.
        [Restores("UIV_ChatEntry", "ShowAvatar")]
        public static void ChatEntry_ShowAvatar(UIV_ChatEntry self, bool a_showAvatar) {
            if (!a_showAvatar) {
                self.m_playerInfo.Deactivate(true);
                Vector2 offsetMin = self.m_textContainer.offsetMin;
                self.m_textContainer.offsetMin = new Vector2(0f, offsetMin.y);
            } else {
                self.m_playerInfo.Activate(true);
                Vector2 offsetMin = self.m_textContainer.offsetMin;
                self.m_textContainer.offsetMin = new Vector2(self.m_playerInfo.RectTransform.rect.width + 5f, offsetMin.y);
            }
        }

        // @ 0x1809DFD60
        [Restores("UIV_ChatEntry", "Set")]
        public static void ChatEntry_Set(UIV_ChatEntry self, ChatHistory.Entry a_entry, bool a_showAvatar) {
            if (!a_showAvatar) {
                self.ShowAvatar(false);
            } else {
                self.m_playerInfo.Bind(a_entry.Player);
                self.ShowAvatar(a_showAvatar);
            }
            // approx: native inlines PlayerManager.GetCoopColours (same table lookup)
            self.m_bg.color = SingletonManager<PlayerManager>.Instance.GetCoopColours(a_entry.Player).BGColour;
            self.m_text.text = a_entry.Message;
            self.m_fitToText.Refresh();
        }

        // @ 0x1809DFF10
        [Restores("UIV_ChatEntry", "CacheHeight")]
        public static float ChatEntry_CacheHeight(UIV_ChatEntry self, ChatHistory.Entry a_entry) {
            string message = a_entry.Message;
            return self.m_text.GetPreferredValues(message, self.m_text.rectTransform.rect.width, 2.1474836E+09f).y + 20f;
        }

        // ==== UIV_ChatEntryTable ==================================================================
        // @ 0x1809E0E80
        [Restores("UIV_ChatEntryTable", ".ctor")]
        public static void ChatEntryTable_ctor(UIV_ChatEntryTable self) {
            self.m_entryHeights = new List<(float avatarHeight, float noAvatarHeight)>();
            self.m_entries = new List<ChatHistory.Entry>();
            self.m_activeEntries = new List<UIV_ChatEntry>();
            self.m_pool = new Stack<UIV_ChatEntry>();
        }

        // @ 0x1809E0030
        [Restores("UIV_ChatEntryTable", "get_ScrollRectTransform")]
        public static RectTransform ChatEntryTable_get_ScrollRectTransform(UIV_ChatEntryTable self) {
            return self.m_scrollRect.transform as RectTransform;
        }

        // @ 0x1809E00A0: two hidden entries (with / without avatar) are kept only to measure heights.
        [Restores("UIV_ChatEntryTable", "CreateInternal")]
        public static void ChatEntryTable_CreateInternal(UIV_ChatEntryTable self) {
            self.__base_CreateInternal();
            self.m_avatarEntry = self.m_parent.CreatePooledChild(self.m_entryPrefab, self.m_scrollRect.content);
            self.m_noAvatarEntry = self.m_parent.CreatePooledChild(self.m_entryPrefab, self.m_scrollRect.content);
            self.m_avatarEntry.ShowAvatar(true);
            self.m_noAvatarEntry.ShowAvatar(false);
            self.m_avatarEntry.Group.alpha = 0f;
            self.m_noAvatarEntry.Group.alpha = 0f;
        }

        // @ 0x1809E0280. Native inlines CacheHeight(entry) and Display().
        [Restores("UIV_ChatEntryTable", "SetData")]
        public static void ChatEntryTable_SetData(UIV_ChatEntryTable self, List<ChatHistory.Entry> a_entries) {
            self.m_entries = a_entries;
            self.m_entryHeights.Clear();
            for (int i = 0; i < self.m_entries.Count; i++) {
                self.m_entryHeights.Add(self.CacheHeight(self.m_entries[i]));
            }
            self.Clear();
            self.Display();
        }

        // @ 0x1809E0560
        [Restores("UIV_ChatEntryTable", "Clear")]
        public static void ChatEntryTable_Clear(UIV_ChatEntryTable self) {
            foreach (UIV_ChatEntry entry in self.m_activeEntries) {
                self.m_pool.Push(entry);
                entry.Deactivate(true);
            }
            self.m_activeEntries.Clear();
        }

        // @ 0x1809E0740
        [Restores("UIV_ChatEntryTable", "Display")]
        public static void ChatEntryTable_Display(UIV_ChatEntryTable self) {
            float position = 0f;
            for (int i = 0; i < self.m_entries.Count; i++) {
                self.DisplayEntry(i, ref position);
            }
            self.SetCurrentHeight(position - 5f);
        }

        // @ 0x1809E07E0. Native inlines GetItem() and TryGetItem(a_index - 1).
        [Restores("UIV_ChatEntryTable", "DisplayEntry")]
        public static void ChatEntryTable_DisplayEntry(UIV_ChatEntryTable self, int a_index, ref float a_position) {
            ChatHistory.Entry entry = self.m_entries[a_index];
            (float avatarHeight, float noAvatarHeight) heights = self.m_entryHeights[a_index];
            UIV_ChatEntry item = self.GetItem();
            ChatHistory.Entry previous = self.TryGetItem(a_index - 1);
            bool showAvatar = previous == null || previous.Player != entry.Player;
            item.Set(entry, showAvatar);
            self.m_activeEntries.Add(item);
            item.RectTransform.anchoredPosition = new Vector2(0f, 0f - a_position);
            item.Activate(true);
            a_position += showAvatar ? heights.avatarHeight : heights.noAvatarHeight;
            a_position += 5f;
        }

        // @ 0x1809E0B10. RectTransform.SetSizeWithCurrentAnchors(Vertical, a_height) is inlined in native.
        [Restores("UIV_ChatEntryTable", "SetCurrentHeight")]
        public static void ChatEntryTable_SetCurrentHeight(UIV_ChatEntryTable self, float a_height) {
            self.m_currentHeight = a_height;
            self.m_scrollRect.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, a_height);
        }

        // @ 0x1809E0BC0
        [Restores("UIV_ChatEntryTable", "GetItem")]
        public static UIV_ChatEntry ChatEntryTable_GetItem(UIV_ChatEntryTable self) {
            if (self.m_pool.TryPop(out UIV_ChatEntry pooled)) return pooled;
            return self.m_parent.CreatePooledChild(self.m_entryPrefab, self.m_scrollRect.content);
        }

        // @ 0x1809E0C70: the caller has already appended the entry to the shared list.
        [Restores("UIV_ChatEntryTable", "AddEntry")]
        public static void ChatEntryTable_AddEntry(UIV_ChatEntryTable self, ChatHistory.Entry a_entry) {
            self.m_entryHeights.Add(self.CacheHeight(a_entry));
            float position = self.m_currentHeight + 5f;
            self.DisplayEntry(self.m_entries.Count - 1, ref position);
            self.SetCurrentHeight(position - 5f);
        }

        // @ 0x1809E0D50
        [Restores("UIV_ChatEntryTable", "TryGetItem")]
        public static ChatHistory.Entry ChatEntryTable_TryGetItem(UIV_ChatEntryTable self, int a_index) {
            if (a_index < 0) return null;
            if (a_index >= self.m_entries.Count) return null;
            return self.m_entries[a_index];
        }

        // @ 0x1809E0DF0
        [Restores("UIV_ChatEntryTable", "CacheHeight")]
        public static (float, float) ChatEntryTable_CacheHeight(UIV_ChatEntryTable self, ChatHistory.Entry a_entry) {
            float avatarHeight = self.m_avatarEntry.CacheHeight(a_entry);
            float noAvatarHeight = self.m_noAvatarEntry.CacheHeight(a_entry);
            return (avatarHeight, noAvatarHeight);
        }
    }
}
