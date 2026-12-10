using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Audio;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers.Common;
using Core.Networking.Chat;
using Core.Options;
using Core.Player;
using Core.UI.Menus.MP;
using Core.Utils;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GGT.Recovery.Menus {
    // Core.UI.Menus.MP.* (pass 10, area menusmp): player name tags, owner / hover info, player location row, chat bubble,
    // "..." typing label. ISIL: UIV_DotDotDot.txt, UIV_PlayerOwnerInfo.txt, UIV_PlayerHoverInfo.txt, UIV_PlayerInfoBase.txt,
    // UIV_PlayerLocation.txt, UIV_PlayerNameTags.txt, UIV_PlayerChatBubble.txt.
    // Constants read with pe_read: 0x1848080A8 = 1.5f, 0x184807E28 = 0.1f, 0x184807ECC = 0.3f, 0x184808588 = 2147483648f,
    // 0x184808404 = 40f, 0x184807F40 = 0.5f. EOptionsKeys 137 = show_player_nametags (ilspy).
    public static class R10MenusMPPlayerInfo {
        const string DD = "Core.UI.Menus.MP.UIV_DotDotDot";
        const string OI = "Core.UI.Menus.MP.UIV_PlayerOwnerInfo";
        const string HI = "Core.UI.Menus.MP.UIV_PlayerHoverInfo";
        const string IB = "Core.UI.Menus.MP.UIV_PlayerInfoBase";
        const string PL = "Core.UI.Menus.MP.UIV_PlayerLocation";
        const string NT = "Core.UI.Menus.MP.UIV_PlayerNameTags";
        const string CB = "Core.UI.Menus.MP.UIV_PlayerChatBubble";

        // ---------------- UIV_DotDotDot (0x20 m_label, 0x28 m_strings, 0x30 m_rate) ----------------

        [Restores(DD, ".ctor")]
        public static void Dot_Ctor(UIV_DotDotDot self) {
            self.m_rate = 0.5f;
        }

        [Restores(DD, "OnEnable")]
        public static void Dot_OnEnable(UIV_DotDotDot self) => self.RefreshText();

        [Restores(DD, "LateUpdate")]
        public static void Dot_LateUpdate(UIV_DotDotDot self) => self.RefreshText();

        [Restores(DD, "RefreshText")]
        public static void Dot_RefreshText(UIV_DotDotDot self) {
            if (self.m_strings.Length == 0) {
                self.m_label.text = "";
                return;
            }
            int index = (int)(Time.realtimeSinceStartup / self.m_rate) % self.m_strings.Length;
            self.m_label.text = self.m_strings[index];
        }

        // ---------------- UIV_PlayerOwnerInfo ----------------

        [Restores(OI, "get_DesiredActiveState")]
        public static bool Owner_get_DesiredActiveState(UIV_PlayerOwnerInfo self) {
            return PlayerManager.Instance.m_localPlayers.Count > 1;
        }

        [Restores(OI, "OnActivateInternal")]
        public static void Owner_OnActivateInternal(UIV_PlayerOwnerInfo self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            self.Bind(self.OwnerActorId);
        }

        // ---------------- UIV_PlayerHoverInfo (0x80 m_nameLabel, 0x88 m_bubble) ----------------

        [Restores(HI, "AddBinds")]
        public static void Hover_AddBinds(UIV_PlayerHoverInfo self) {
            if (self.m_bubble != null) self.m_bubble.Bind(self.BindTarget);
            if (self.m_nameLabel == null) return;
            if (!PlayerManager.Instance.IsRemotePlayer(self.BindTarget)) {
                self.m_nameLabel.Deactivate(true);
                return;
            }
            self.m_nameLabel.Activate(true);
            self.m_nameLabel.Bind(self.BindTarget);
        }

        [Restores(HI, "RemoveBinds")]
        public static void Hover_RemoveBinds(UIV_PlayerHoverInfo self) {
            if (self.m_nameLabel != null) self.m_nameLabel.Clear(); // approx: inlined UIV_ActorBind.Clear
            if (self.m_bubble != null) self.m_bubble.Clear(); // approx: inlined UIV_ActorBind.Clear
        }

        [Restores(HI, "ShowTag")]
        public static void Hover_ShowTag(UIV_PlayerHoverInfo self) {
            self.Group.alpha = 1f;
        }

        [Restores(HI, "HideTag")]
        public static void Hover_HideTag(UIV_PlayerHoverInfo self) {
            self.Group.alpha = 0f;
        }

        // ---------------- UIV_PlayerInfoBase ----------------
        // 0x80 m_visibilityContainer, 0x88 m_nameContainer, 0x90 m_numberContainer, 0x98 m_soloImageContainer, 0xA0 m_images,
        // 0xA8 m_names, 0xB0 m_tintables.

        [Restores(IB, "AddBinds")]
        public static void Info_AddBinds(UIV_PlayerInfoBase self) {
            PlayerManager.Instance.OnLocalPlayerJoined.AddListener(new Action<ELocalPlayerId>(self.EVENT_OnPlayerJoined));
            PlayerManager.Instance.OnLocalPlayerLeft.AddListener(new Action<ELocalPlayerId>(self.EVENT_OnPlayerLeft));
            ActorManager.Instance.m_components.Events.AddEventListener<PlayerActorType.Component>(self.BindTarget,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPlayerChanged));
            GameOptions.AddEventListener(EOptionsKeys.show_player_nametags, new Action<EOptionsKeys>(self.EVENT_OnOptionChanged));
            if (PlayerManager.Instance.m_players.TryGetValue(self.BindTarget, out PlayerWrapperBase wrapper))
                wrapper.OnPlayerResolved.AddListener(new Action(self.EVENT_OnPlayerResolved));
            self.Refresh();
        }

        [Restores(IB, "RemoveBinds")]
        public static void Info_RemoveBinds(UIV_PlayerInfoBase self) {
            PlayerManager.Instance.OnLocalPlayerJoined.RemoveListener(new Action<ELocalPlayerId>(self.EVENT_OnPlayerJoined)); // approx: inlined CallbackBase.RemoveListener
            PlayerManager.Instance.OnLocalPlayerLeft.RemoveListener(new Action<ELocalPlayerId>(self.EVENT_OnPlayerLeft)); // approx: inlined CallbackBase.RemoveListener
            ActorManager.Instance.m_components.Events.RemoveEventListener<PlayerActorType.Component>(self.BindTarget,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPlayerChanged));
            GameOptions.RemoveEventListener(EOptionsKeys.show_player_nametags, new Action<EOptionsKeys>(self.EVENT_OnOptionChanged));
            if (PlayerManager.Instance.m_players.TryGetValue(self.BindTarget, out PlayerWrapperBase wrapper))
                wrapper.OnPlayerResolved.RemoveListener(new Action(self.EVENT_OnPlayerResolved)); // approx: inlined CallbackBase.RemoveListener
        }

        [Restores(IB, "get_ShouldHideNameTags")]
        public static bool Info_get_ShouldHideNameTags(UIV_PlayerInfoBase self) {
            return GameOptions.Options.GetOption(EOptionsKeys.show_player_nametags, 1) != 1;
        }

        [Restores(IB, "EVENT_OnPlayerJoined")]
        public static void Info_EVENT_OnPlayerJoined(UIV_PlayerInfoBase self, ELocalPlayerId a_obj) => self.Refresh();

        [Restores(IB, "EVENT_OnPlayerLeft")]
        public static void Info_EVENT_OnPlayerLeft(UIV_PlayerInfoBase self, ELocalPlayerId a_obj) => self.Refresh();

        [Restores(IB, "EVENT_OnPlayerResolved")]
        public static void Info_EVENT_OnPlayerResolved(UIV_PlayerInfoBase self) => self.Refresh();

        [Restores(IB, "EVENT_OnPlayerChanged")]
        public static void Info_EVENT_OnPlayerChanged(UIV_PlayerInfoBase self, int a_actorId) => self.Refresh();

        [Restores(IB, "EVENT_OnOptionChanged")]
        public static void Info_EVENT_OnOptionChanged(UIV_PlayerInfoBase self, EOptionsKeys a_obj) => self.Refresh();

        [Restores(IB, "Refresh")]
        public static void Info_Refresh(UIV_PlayerInfoBase self) {
            if (self.ShouldHideNameTags // approx: inlined ShouldHideNameTags
                || !PlayerManager.Instance.m_players.TryGetValue(self.BindTarget, out PlayerWrapperBase wrapper)) {
                self.m_visibilityContainer.SetActive(false);
                return;
            }
            if (wrapper.m_identity == null) {
                self.m_visibilityContainer.SetActive(false);
                return;
            }
            self.m_visibilityContainer.SetActive(true);
            string name;
            if (!PlayerActorType.Component.Components.TryGet(self.BindTarget, out PlayerActorType.Component component)) {
                self.m_nameContainer.SetActive(false);
                self.m_numberContainer.SetActive(true);
                if (self.m_soloImageContainer != null) self.m_soloImageContainer.SetActive(false);
                name = self.BindTarget.ToString();
            } else {
                self.m_numberContainer.SetActive(false);
                string displayed = component.DisplayedName;
                if (self.m_soloImageContainer != null) {
                    bool hasName = !string.IsNullOrEmpty(displayed);
                    self.m_nameContainer.SetActive(hasName);
                    self.m_soloImageContainer.SetActive(!hasName);
                } else {
                    self.m_nameContainer.SetActive(true);
                }
                name = component.DisplayedName;
            }
            self.SetName(name);
            Texture2D avatar = PlayerManager.Instance.GetAvatar(self.BindTarget);
            RawImage[] images = self.m_images;
            for (int i = 0; i < images.Length; i++) images[i].texture = avatar;
            PlayerColourSO.PlayerColours colours = PlayerManager.Instance.GetCoopColours(wrapper.ActorId); // approx: inlined PlayerManager.GetCoopColours
            Image[] tintables = self.m_tintables;
            for (int i = 0; i < tintables.Length; i++) tintables[i].color = colours.UIColour;
        }

        [Restores(IB, "SetTint")]
        public static void Info_SetTint(UIV_PlayerInfoBase self, Color a_colour) {
            Image[] tintables = self.m_tintables;
            for (int i = 0; i < tintables.Length; i++) tintables[i].color = a_colour;
        }

        [Restores(IB, "SetName")]
        public static void Info_SetName(UIV_PlayerInfoBase self, string a_value) {
            TextMeshProUGUI[] names = self.m_names;
            for (int i = 0; i < names.Length; i++) names[i].text = a_value;
        }

        // ---------------- UIV_PlayerLocation ----------------
        // 0x78 m_playerId, 0x80 m_locationWidget, 0x88 m_activeContainer, 0x90 m_inactiveContainer, 0x98 m_tintableElements,
        // 0xA0 m_avatar.

        [Restores(PL, "get_DesiredActiveState")]
        public static bool Loc_get_DesiredActiveState(UIV_PlayerLocation self) {
            return self.OwnerActorId != self.m_playerId;
        }

        [Restores(PL, "OnActivateInternal")]
        public static void Loc_OnActivateInternal(UIV_PlayerLocation self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            self.TryBindPlayer();
        }

        [Restores(PL, "RegisterEventsInternal")]
        public static void Loc_RegisterEventsInternal(UIV_PlayerLocation self) {
            PlayerManager.Instance.OnPlayerJoined.AddListener(new Action<int>(self.EVENT_OnPlayerJoined));
            PlayerManager.Instance.OnPlayerLeft.AddListener(new Action<int>(self.EVENT_OnPlayerLeft));
        }

        [Restores(PL, "DeregisterEventsInternal")]
        public static void Loc_DeregisterEventsInternal(UIV_PlayerLocation self) {
            PlayerManager.Instance.OnPlayerJoined.RemoveListener(new Action<int>(self.EVENT_OnPlayerJoined)); // approx: inlined CallbackBase.RemoveListener
            PlayerManager.Instance.OnPlayerLeft.RemoveListener(new Action<int>(self.EVENT_OnPlayerLeft)); // approx: inlined CallbackBase.RemoveListener
        }

        [Restores(PL, "TryBindPlayer")]
        public static void Loc_TryBindPlayer(UIV_PlayerLocation self) {
            if (!PlayerManager.Instance.ActiveActorIds.Contains(self.m_playerId)) {
                self.m_activeContainer.SetActive(false);
                self.m_inactiveContainer.SetActive(true);
                self.m_locationWidget.Deactivate(true);
                return;
            }
            self.m_activeContainer.SetActive(true);
            self.m_inactiveContainer.SetActive(false);
            if (self.m_playerId != self.OwnerActorId) self.m_locationWidget.Activate(true);
            else self.m_locationWidget.Deactivate(true);
            PlayerColourSO.PlayerColours colours = PlayerManager.Instance.GetCoopColours(self.m_playerId);
            Image[] tintables = self.m_tintableElements;
            for (int i = 0; i < tintables.Length; i++) tintables[i].color = colours.UIColour;
            self.m_avatar.texture = PlayerManager.Instance.GetAvatar(self.m_playerId);
            self.m_locationWidget.Bind(self.m_playerId); // approx: inlined UIV_ActorBind.Bind
        }

        [Restores(PL, "SetFilled")]
        public static void Loc_SetFilled(UIV_PlayerLocation self, bool a_isFull) {
            self.m_activeContainer.SetActive(a_isFull);
            self.m_inactiveContainer.SetActive(!a_isFull);
            if (!a_isFull) self.m_locationWidget.Deactivate(true);
        }

        [Restores(PL, "EVENT_OnPlayerLeft")]
        public static void Loc_EVENT_OnPlayerLeft(UIV_PlayerLocation self, int a_id) {
            if (a_id == self.m_playerId) self.TryBindPlayer();
        }

        [Restores(PL, "EVENT_OnPlayerJoined")]
        public static void Loc_EVENT_OnPlayerJoined(UIV_PlayerLocation self, int a_id) {
            if (a_id == self.m_playerId) self.TryBindPlayer();
        }

        // ---------------- UIV_PlayerNameTags (0x78 m_nameTagPrefab, 0x80 m_nameTags) ----------------

        [Restores(NT, ".ctor")]
        public static void Tags_Ctor(UIV_PlayerNameTags self) {
            self.m_nameTags = new List<UIV_PlayerHoverInfo>();
        }

        [Restores(NT, "OnActivateInternal")]
        public static void Tags_OnActivateInternal(UIV_PlayerNameTags self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            self.m_parent.ReturnAllChildren(self.m_nameTagPrefab, ref self.m_nameTags);
            foreach (int actorId in PlayerManager.Instance.ActiveActorIds) self.GetOrCreateNameTag(actorId);
        }

        [Restores(NT, "RegisterEventsInternal")]
        public static void Tags_RegisterEventsInternal(UIV_PlayerNameTags self) {
            PlayerManager.Instance.OnPlayerJoined.AddListener(new Action<int>(self.EVENT_OnPlayerJoined));
            PlayerManager.Instance.OnPlayerLeft.AddListener(new Action<int>(self.EVENT_OnPlayerLeft));
        }

        [Restores(NT, "OnDeactivateInternal")]
        public static void Tags_OnDeactivateInternal(UIV_PlayerNameTags self, bool a_saveDesiredState) {
            if (a_saveDesiredState && self.m_desiredActiveState != Core.UI.UIBehaviour.EState.None)
                self.m_desiredActiveState = Core.UI.UIBehaviour.EState.False;
            self.m_parent.ReturnAllChildren(self.m_nameTagPrefab, ref self.m_nameTags);
        }

        [Restores(NT, "DeregisterEventsInternal")]
        public static void Tags_DeregisterEventsInternal(UIV_PlayerNameTags self) {
            PlayerManager.Instance.OnPlayerJoined.RemoveListener(new Action<int>(self.EVENT_OnPlayerJoined)); // approx: inlined CallbackBase.RemoveListener
            PlayerManager.Instance.OnPlayerLeft.RemoveListener(new Action<int>(self.EVENT_OnPlayerLeft)); // approx: inlined CallbackBase.RemoveListener
        }

        [Restores(NT, "DoLateUpdateInternal")]
        public static void Tags_DoLateUpdateInternal(UIV_PlayerNameTags self, float a_deltaTime) {
            foreach (UIV_PlayerHoverInfo tag in self.m_nameTags) {
                if (self.UpdateTagPosition(tag)) tag.ShowTag(); // approx: inlined UIV_PlayerHoverInfo.ShowTag
                else tag.HideTag(); // approx: inlined UIV_PlayerHoverInfo.HideTag
            }
        }

        [Restores(NT, "UpdateTagPosition")]
        public static bool Tags_UpdateTagPosition(UIV_PlayerNameTags self, UIV_PlayerHoverInfo a_tag) {
            int actorId = a_tag.BindTarget;
            if (!PositionModule.Component.Components.Has(actorId)) return false;
            if (!self.TryGetVisualPosition(actorId, out Vector3 position)) return false; // approx: inlined TryGetVisualPosition
            if (!self.TryGetVisualToScreenPoint(position, out Vector2 screen)) return false;
            a_tag.RectTransform.position = new Vector3(screen.x, screen.y, 0f);
            return true;
        }

        [Restores(NT, "TryGetVisualPosition")]
        public static bool Tags_TryGetVisualPosition(UIV_PlayerNameTags self, int a_id, out Vector3 a_position) {
            if (!self.TryGetActorVisualUnityPosition(a_id, false, out a_position)) return false;
            a_position.y += 1.5f;
            return true;
        }

        [Restores(NT, "Clear")]
        public static void Tags_Clear(UIV_PlayerNameTags self) {
            self.m_parent.ReturnAllChildren(self.m_nameTagPrefab, ref self.m_nameTags);
        }

        [Restores(NT, "GetOrCreateNameTag")]
        public static UIV_PlayerHoverInfo Tags_GetOrCreateNameTag(UIV_PlayerNameTags self, int a_playerId) {
            foreach (UIV_PlayerHoverInfo tag in self.m_nameTags) {
                if (tag.BindTarget == a_playerId) return tag;
            }
            UIV_PlayerHoverInfo created = self.m_parent.CreatePooledChild(self.m_nameTagPrefab, (Transform)self.RectTransform);
            created.Bind(a_playerId);
            self.m_nameTags.Add(created);
            return created;
        }

        [Restores(NT, "EVENT_OnPlayerJoined")]
        public static void Tags_EVENT_OnPlayerJoined(UIV_PlayerNameTags self, int a_obj) {
            if (PlayerManager.Instance.IsRemotePlayer(a_obj)) self.GetOrCreateNameTag(a_obj);
        }

        [Restores(NT, "EVENT_OnPlayerLeft")]
        public static void Tags_EVENT_OnPlayerLeft(UIV_PlayerNameTags self, int a_obj) {
            foreach (UIV_PlayerHoverInfo tag in self.m_nameTags) {
                if (tag.BindTarget != a_obj) continue;
                self.m_parent.ReturnPooledChild(self.m_nameTagPrefab, tag);
                self.m_nameTags.Remove(tag);
                break;
            }
        }

        // ---------------- UIV_PlayerChatBubble ----------------
        // 0x80 m_text, 0x88 m_messageDisplayTime, 0x8C m_maxBubbleWidth, 0x90 m_textPadding, 0x94 m_timeToResize,
        // 0x98 m_speechBubbleContainer, 0xA0 m_visibility, 0xA8 m_thinkingContainer, 0xB0 m_currentDisplayTime,
        // 0xB8 m_currentChatMessage, 0xC0 m_oldSize, 0xC8 m_preferredValues, 0xD0 m_resizeTime, 0xD4 m_sizeSet,
        // 0xD5 m_useTypeWriterEffect, 0xD8 m_typingTime, 0xDC m_isTyping, 0xE0 m_appearSound, 0xE8 m_disappearSound,
        // 0xF0 m_queue, 0xF8 r_dotStates. AddBinds / RemoveBinds are empty natively (not restored).

        [Restores(CB, ".ctor")]
        public static void Bubble_Ctor(UIV_PlayerChatBubble self) {
            self.m_messageDisplayTime = 5f;
            self.m_maxBubbleWidth = 200f;
            self.m_timeToResize = 0.3f;
            self.m_useTypeWriterEffect = true;
            self.m_queue = new Queue<ChatHistory.Entry>();
            self.r_dotStates = new string[] { ".", "..", "..." };
        }

        [Restores(CB, "OnActivateInternal")]
        public static void Bubble_OnActivateInternal(UIV_PlayerChatBubble self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            self.m_thinkingContainer.gameObject.SetActive(false);
            self.m_text.fontFeatures = LocalizationManager.Instance.m_currentLanguage.FontFeatures;
            self.m_visibility.alpha = 0f;
        }

        [Restores(CB, "OnDeactivateInternal")]
        public static void Bubble_OnDeactivateInternal(UIV_PlayerChatBubble self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState); // approx: inlined UIV_ActorBind.OnDeactivateInternal
            self.m_isTyping = false;
            DOTween.Kill(self.m_thinkingContainer, false); // approx: inlined DOTween.Kill
            self.m_thinkingContainer.gameObject.SetActive(false);
            self.m_queue.Clear();
            self.m_visibility.alpha = 0f;
        }

        [Restores(CB, "RegisterEventsInternal")]
        public static void Bubble_RegisterEventsInternal(UIV_PlayerChatBubble self) {
            if (RuntimeDataManager.Instance.TryGetData(out ChatHistory history)) history.AddListener(self);
            ChatHistory.OnChatStatus.AddListener(new Action<int, ChatHistory.EChatStatus>(self.EVENT_OnChatStatus)); // approx: inlined NetworkCallback.AddListener
        }

        [Restores(CB, "DeregisterEventsInternal")]
        public static void Bubble_DeregisterEventsInternal(UIV_PlayerChatBubble self) {
            if (RuntimeDataManager.Instance.TryGetData(out ChatHistory history)) history.RemoveListener(self); // approx: inlined ChatHistory.RemoveListener
            ChatHistory.OnChatStatus.RemoveListener(new Action<int, ChatHistory.EChatStatus>(self.EVENT_OnChatStatus)); // approx: inlined NetworkCallback.RemoveListener
        }

        [Restores(CB, "EVENT_OnChatStatus")]
        public static void Bubble_EVENT_OnChatStatus(UIV_PlayerChatBubble self, int a_obj, ChatHistory.EChatStatus a_status) {
            if (a_obj != self.BindTarget) return;
            if (self.BindTarget == self.OwnerActorId) return;
            if (a_status == ChatHistory.EChatStatus.Typing) {
                if (self.m_queue.Count == 0) self.ShowTypingStatus();
                return;
            }
            if (a_status == ChatHistory.EChatStatus.Stopped) {
                self.HideTypingStatus(true);
                return;
            }
            throw new ArgumentOutOfRangeException("a_status", a_status, null);
        }

        [Restores(CB, "ShowTypingStatus")]
        public static void Bubble_ShowTypingStatus(UIV_PlayerChatBubble self) {
            self.m_isTyping = true;
            self.m_typingTime = Time.realtimeSinceStartup;
            if (self.m_thinkingContainer.gameObject.activeSelf) return;
            self.m_thinkingContainer.gameObject.SetActive(true);
            self.m_thinkingContainer.localScale = Vector3.one;
            self.m_thinkingContainer.DOPunchScale(new Vector3(0.1f, 0.1f, 0.1f), 0.3f, 10, 1f);
        }

        [Restores(CB, "HideTypingStatus")]
        public static void Bubble_HideTypingStatus(UIV_PlayerChatBubble self, bool a_andHideChat) {
            self.m_isTyping = false;
            if (self.m_thinkingContainer.gameObject.activeSelf) {
                self.m_thinkingContainer.DOScale(Vector3.zero, 0.3f)
                    .OnComplete(() => self.m_thinkingContainer.gameObject.SetActive(false)); // approx: inlined OnComplete; lambda is <HideTypingStatus>b__28_0
            }
            if (a_andHideChat) self.m_visibility.DOFade(0f, 0.3f);
        }

        [Restores(CB, "<HideTypingStatus>b__28_0")]
        public static void Bubble_HideTypingStatus_b__28_0(UIV_PlayerChatBubble self) {
            self.m_thinkingContainer.gameObject.SetActive(false);
        }

        [Restores(CB, "IsPlayerChatVisible")]
        public static bool Bubble_IsPlayerChatVisible(UIV_PlayerChatBubble self) {
            Rect rect = self.RectTransform.GetWorldRect();
            Rect container = self.Stack.m_container.GetWorldRect();
            // Both rects are world-space (UIHelper.GetWorldRect). Native inlines Rect.Contains(Vector2) three times with the
            // inlined Rect.center / min / max of the bubble rect; comparisons match UnityEngine.CoreModule Rect.Contains
            // (x >= xMin && x < xMin + width && y >= yMin && y < yMin + height).
            if (!container.Contains(rect.center)) return false; // approx: inlined Rect.Contains / Rect.center
            if (!container.Contains(rect.min)) return false; // approx: inlined Rect.Contains / Rect.min
            return container.Contains(rect.max); // approx: inlined Rect.Contains / Rect.max
        }

        [Restores(CB, "TryProcessQueue")]
        public static void Bubble_TryProcessQueue(UIV_PlayerChatBubble self) {
            if (self.m_currentChatMessage != null) return;
            self.HideTypingStatus(false);
            if (self.m_queue.Count == 0) {
                self.m_visibility.DOFade(0f, 0.3f);
                return;
            }
            self.m_currentChatMessage = self.m_queue.Dequeue();
            self.m_currentDisplayTime = self.m_messageDisplayTime;
            self.SetText(self.m_currentChatMessage.Message);
            self.m_visibility.DOFade(1f, 0.3f);
        }

        [Restores(CB, "SetText")]
        public static void Bubble_SetText(UIV_PlayerChatBubble self, string a_text) {
            bool same = self.m_text.text == a_text;
            self.m_text.text = a_text;
            if (!same) {
                self.m_text.gameObject.SetActive(false);
                self.m_oldSize = self.m_preferredValues;
                Vector2 preferred = self.m_text.GetPreferredValues(self.m_maxBubbleWidth, 2147483648f); // approx: inlined TMP_Text.GetPreferredValues(float width, float height) (body checked in the project's Unity.TextMeshPro.dll)
                float width = self.m_textPadding + self.m_textPadding + preferred.x;
                self.m_preferredValues.y = self.m_textPadding + self.m_textPadding + preferred.y;
                self.m_preferredValues.x = width;
                self.m_preferredValues.x = Mathf.Clamp(width, 40f, self.m_textPadding + self.m_textPadding + self.m_maxBubbleWidth);
                self.m_resizeTime = 0f;
                self.m_sizeSet = false;
            }
            if (self.m_appearSound != null) AudioManager.Instance.PlaySoundGlobal(self.m_appearSound, false, false);
        }

        [Restores(CB, "DoLateUpdateInternal")]
        public static void Bubble_DoLateUpdateInternal(UIV_PlayerChatBubble self, float a_deltaTime) {
            if (self.m_currentChatMessage == null) return;
            if (!self.DoResize(a_deltaTime)) return;
            self.m_currentDisplayTime -= a_deltaTime;
            if (0f < self.m_currentDisplayTime) return;
            self.m_currentChatMessage = null;
            self.TryProcessQueue();
        }

        [Restores(CB, "DoResize")]
        public static bool Bubble_DoResize(UIV_PlayerChatBubble self, float a_deltaTime) {
            self.m_resizeTime += a_deltaTime;
            RectTransform container = self.m_speechBubbleContainer;
            if (self.m_timeToResize > self.m_resizeTime) {
                float t = self.m_resizeTime / self.m_timeToResize;
                container.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                    Mathf.Lerp(self.m_oldSize.x, self.m_preferredValues.x, t));
                self.m_speechBubbleContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                    Mathf.Lerp(self.m_oldSize.y, self.m_preferredValues.y, t)); // approx: inlined RectTransform.SetSizeWithCurrentAnchors
            } else if (!self.m_sizeSet) {
                container.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, self.m_preferredValues.x);
                self.m_speechBubbleContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, self.m_preferredValues.y); // approx: inlined RectTransform.SetSizeWithCurrentAnchors
                self.m_text.gameObject.SetActive(true);
                self.m_sizeSet = true;
            }
            return self.m_sizeSet;
        }

        [Restores(CB, "OnChatMessage")]
        public static void Bubble_OnChatMessage(UIV_PlayerChatBubble self, ChatHistory a_history, ChatHistory.Entry a_entry,
            out bool a_wasSeen) {
            if (a_entry.Player != self.BindTarget || !self.IsPlayerChatVisible()) {
                a_wasSeen = false;
                return;
            }
            if (self.BindTarget == self.OwnerActorId) {
                self.m_currentChatMessage = null;
                self.m_queue.Clear();
            }
            self.m_queue.Enqueue(a_entry);
            self.TryProcessQueue();
            a_wasSeen = true;
        }
    }
}
