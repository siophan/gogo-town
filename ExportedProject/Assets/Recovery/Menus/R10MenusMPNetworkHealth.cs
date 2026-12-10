using System;
using System.Collections.Generic;
using Core.Managers.Common;
using Core.Networking;
using Core.Options;
using Core.Player;
using Core.UI;
using Core.UI.Multiplayer;
using DG.Tweening;
using Thunderlib.Pooling;
using TMPro;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // Core.UI.Multiplayer.UIV_NetworkHealth / UIV_NetworkHealthGroup (pass 10, area menusmp): ping label + lag warning icon
    // per connection. ISIL: UIV_NetworkHealth.txt, UIV_NetworkHealthGroup.txt.
    // EOptionsKeys 135 = display_mp_ping (ilspy). 0x184808140 = 2f, 0x184807F40 = 0.5f, 0x1805BFD50 = Mathf.RoundToInt.
    // NetworkLatency +0x20 m_smoothedLatency: native inlines LatencyAverageMS. IConnection slot 5 = get_PlayerId.
    public static class R10MenusMPNetworkHealth {
        const string NH = "Core.UI.Multiplayer.UIV_NetworkHealth";
        const string NG = "Core.UI.Multiplayer.UIV_NetworkHealthGroup";

        // approx: inlined NetworkLatency.LatencyAverageMS (placeholder): Mathf.RoundToInt(m_smoothedLatency) written out.
        static int AverageMS(NetworkLatency a_latency) => Mathf.RoundToInt(NetworkLatency.__f_m_smoothedLatency(a_latency));

        // ---------------- UIV_NetworkHealth ----------------
        // 0x78 m_visibilityContainer, 0x80 m_pingLabel, 0x88 m_warningGroup, 0x90 m_refreshRate, 0x94 m_warningCutoff,
        // 0x98 m_timeInWarningUntilWeDisplayIcon, 0x9C m_warningSpikeThreshold, 0xA0 m_targetTexture, 0xA8 m_warningState,
        // 0xAC m_warningStateTimer, 0xB0 m_prevLatency, 0xB4 m_refreshTimer, 0xB8 TargetId, 0xC0 Latency.

        [Restores(NH, ".ctor")]
        public static void Health_Ctor(UIV_NetworkHealth self) {
            self.m_refreshRate = 1f;
            self.m_prevLatency = -1f;
        }

        [Restores(NH, "get_OptionEnabled")]
        public static bool Health_get_OptionEnabled(UIV_NetworkHealth self) {
            return GameOptions.Options.GetOption(EOptionsKeys.display_mp_ping, 0) == 1;
        }

        [Restores(NH, "get_IsPingTextActive")]
        public static bool Health_get_IsPingTextActive(UIV_NetworkHealth self) {
            if (!self.m_visibilityContainer.activeSelf) return false;
            return self.OptionEnabled;
        }

        [Restores(NH, "SetPing")]
        public static void Health_SetPing(UIV_NetworkHealth self, NetworkLatency a_latency, int a_targetId) {
            self.m_prevLatency = -1f;
            self.Latency = a_latency;
            self.TargetId = a_targetId;
            self.TryRefreshAvatar();
        }

        [Restores(NH, "OnActivateInternal")]
        public static void Health_OnActivateInternal(UIV_NetworkHealth self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            self.Clear();
            self.RefreshPingState();
        }

        [Restores(NH, "OnDeactivateInternal")]
        public static void Health_OnDeactivateInternal(UIV_NetworkHealth self, bool a_saveDesiredState) {
            if (a_saveDesiredState && self.m_desiredActiveState != Core.UI.UIBehaviour.EState.None)
                self.m_desiredActiveState = Core.UI.UIBehaviour.EState.False;
            UIV_NetworkHealth.EndNetworkWarning(self.m_warningGroup);
        }

        [Restores(NH, "RegisterEventsInternal")]
        public static void Health_RegisterEventsInternal(UIV_NetworkHealth self) {
            GameOptions.AddEventListener(EOptionsKeys.display_mp_ping, new Action<EOptionsKeys>(self.EVENT_OnPingOptionChanged));
            NetworkState.OnNetworkStateChanged.AddListener(
                new Action<NetworkState.ENetworkState, NetworkState.ENetworkState>(self.EVENT_OnNetworkStateChanged));
            PlayerManager.Instance.OnPlayerInfoUpdated.AddListener(new Action<int>(self.EVENT_OnPlayerInfoUpdated));
        }

        [Restores(NH, "DeregisterEventsInternal")]
        public static void Health_DeregisterEventsInternal(UIV_NetworkHealth self) {
            GameOptions.RemoveEventListener(EOptionsKeys.display_mp_ping, new Action<EOptionsKeys>(self.EVENT_OnPingOptionChanged));
            NetworkState.OnNetworkStateChanged.RemoveListener(
                new Action<NetworkState.ENetworkState, NetworkState.ENetworkState>(self.EVENT_OnNetworkStateChanged)); // approx: inlined CallbackBase.RemoveListener
            PlayerManager.Instance.OnPlayerInfoUpdated.RemoveListener(new Action<int>(self.EVENT_OnPlayerInfoUpdated)); // approx: inlined CallbackBase.RemoveListener
        }

        [Restores(NH, "EVENT_OnPlayerInfoUpdated")]
        public static void Health_EVENT_OnPlayerInfoUpdated(UIV_NetworkHealth self, int a_obj) {
            if (a_obj == self.TargetId) self.TryRefreshAvatar();
        }

        [Restores(NH, "EVENT_OnPingOptionChanged")]
        public static void Health_EVENT_OnPingOptionChanged(UIV_NetworkHealth self, EOptionsKeys a_obj) => self.RefreshPingState();

        [Restores(NH, "EVENT_OnNetworkStateChanged")]
        public static void Health_EVENT_OnNetworkStateChanged(UIV_NetworkHealth self, NetworkState.ENetworkState a_arg1,
            NetworkState.ENetworkState a_arg2) => self.RefreshPingState();

        [Restores(NH, "DoLateUpdateInternal")]
        public static void Health_DoLateUpdateInternal(UIV_NetworkHealth self, float a_deltaTime) {
            if (!NetworkState.IsOnlineCoop) return;
            if (self.Latency == null) return;
            self.m_refreshTimer -= a_deltaTime;
            if (self.m_refreshTimer > 0f) return;
            self.m_refreshTimer = self.m_refreshRate;
            if (self.IsPingTextActive) // approx: inlined IsPingTextActive
                UIV_NetworkHealth.UpdatePingText(self.m_pingLabel, self.Latency); // approx: inlined UpdatePingText
            self.UpdatePingWarning();
            self.m_prevLatency = AverageMS(self.Latency);
        }

        [Restores(NH, "TryRefreshAvatar")]
        public static void Health_TryRefreshAvatar(UIV_NetworkHealth self) {
            Texture2D avatar = PlayerManager.Instance.GetAvatar(self.TargetId);
            if (avatar != null) {
                self.m_targetTexture.texture = avatar;
                self.m_targetTexture.gameObject.SetActive(true);
            } else {
                self.m_targetTexture.gameObject.SetActive(false);
            }
        }

        [Restores(NH, "Clear")]
        public static void Health_Clear(UIV_NetworkHealth self) {
            self.m_pingLabel.text = "";
            self.m_visibilityContainer.SetActive(false);
        }

        [Restores(NH, "RefreshPingState")]
        public static void Health_RefreshPingState(UIV_NetworkHealth self) {
            if (NetworkState.IsOnlineCoop) self.m_visibilityContainer.SetActive(self.OptionEnabled);
            else self.Clear();
        }

        [Restores(NH, "UpdatePingText")]
        public static void Health_UpdatePingText(TextMeshProUGUI a_label, NetworkLatency a_latency) {
            a_label.text = string.Format("{0}", AverageMS(a_latency));
        }

        [Restores(NH, "UpdatePingWarning")]
        public static void Health_UpdatePingWarning(UIV_NetworkHealth self) {
            if ((float)AverageMS(self.Latency) < self.m_warningCutoff) {
                self.m_warningState = UIV_NetworkHealth.EWarningState.None;
            } else if (self.m_prevLatency > 0f && (float)AverageMS(self.Latency) / self.m_prevLatency > 2f) {
                self.m_warningState = UIV_NetworkHealth.EWarningState.Warning;
            } else {
                switch (self.m_warningState) {
                    case UIV_NetworkHealth.EWarningState.None:
                        // native: one 8-byte store `mov qword [rbx+0xA8], 1` covering m_warningState (+0xA8) = PreWarning
                        // and m_warningStateTimer (+0xAC) = 0
                        self.m_warningState = UIV_NetworkHealth.EWarningState.PreWarning;
                        self.m_warningStateTimer = 0f;
                        break;
                    case UIV_NetworkHealth.EWarningState.PreWarning:
                        self.m_warningStateTimer += self.m_refreshTimer;
                        if (self.m_warningStateTimer >= self.m_timeInWarningUntilWeDisplayIcon)
                            self.m_warningState = UIV_NetworkHealth.EWarningState.Warning;
                        break;
                    case UIV_NetworkHealth.EWarningState.Warning:
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            if (self.m_warningState == UIV_NetworkHealth.EWarningState.Warning)
                UIV_NetworkHealth.ShowNetworkWarning(self.m_warningGroup); // approx: inlined ShowNetworkWarning
            else
                UIV_NetworkHealth.EndNetworkWarning(self.m_warningGroup);
        }

        [Restores(NH, "ShowNetworkWarning")]
        public static void Health_ShowNetworkWarning(CanvasGroup a_group) {
            if (a_group.gameObject.activeSelf) return;
            a_group.gameObject.SetActive(true);
            a_group.alpha = 1f;
            a_group.DOFade(0f, 0.5f).SetLoops(-1, LoopType.Yoyo); // approx: inlined SetLoops
        }

        [Restores(NH, "EndNetworkWarning")]
        public static void Health_EndNetworkWarning(CanvasGroup a_group) {
            if (!a_group.gameObject.activeSelf) return;
            DOTween.Kill(a_group, false); // approx: inlined DOTween.Kill
            a_group.gameObject.SetActive(false);
        }

        // ---------------- UIV_NetworkHealthGroup (0x78 m_networkHealthPrefab, 0x80 m_activePingItems) ----------------

        static List<UIV_NetworkHealth> Tracked(UIV_NetworkHealthGroup self) =>
            self.m_activePingItems.TrackedItems; // approx: inlined TrackedPrefabPool.TrackedItems

        [Restores(NG, "CreateInternal")]
        public static void Group_CreateInternal(UIV_NetworkHealthGroup self) {
            self.__base_CreateInternal();
            self.m_activePingItems = new TrackedPrefabPool<UIV_NetworkHealth>(self.m_networkHealthPrefab, self.RectTransform);
        }

        [Restores(NG, "OnActivateInternal")]
        public static void Group_OnActivateInternal(UIV_NetworkHealthGroup self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            self.BuildPingTree();
        }

        [Restores(NG, "OnDeactivateInternal")]
        public static void Group_OnDeactivateInternal(UIV_NetworkHealthGroup self, bool a_saveDesiredState) {
            if (a_saveDesiredState && self.m_desiredActiveState != Core.UI.UIBehaviour.EState.None)
                self.m_desiredActiveState = Core.UI.UIBehaviour.EState.False;
            self.ClearPingTree();
        }

        // RegisterEventsInternal / DeregisterEventsInternal are deliberately NOT bound (needs integration decision): the group
        // sits on UIMenu_OverlayFX (opened at boot, m_startingState True) and native adds a listener to
        // RuntimeManager.OnRuntimeStateReady, which nothing creates in this project (RuntimeManager..ctor is a placeholder), and
        // to ServerManager.Instance.OnConnectionClosed. Native order: PlayerManager.OnPlayerJoined, OnPlayerLeft,
        // NetworkState.OnNetworkStateChanged, ServerManager.OnConnectionClosed, RuntimeManager.OnRuntimeStateReady
        // (AddListener in Register; inlined CallbackBase.RemoveListener in the same order in Deregister).

        [Restores(NG, "EVENT_OnRuntimeStateReady")]
        public static void Group_EVENT_OnRuntimeStateReady(UIV_NetworkHealthGroup self) => self.BuildPingTree();

        [Restores(NG, "EVENT_OnNetworkStateChanged")]
        public static void Group_EVENT_OnNetworkStateChanged(UIV_NetworkHealthGroup self, NetworkState.ENetworkState a_arg1,
            NetworkState.ENetworkState a_arg2) => self.BuildPingTree();

        [Restores(NG, "EVENT_OnPlayerJoined")]
        public static void Group_EVENT_OnPlayerJoined(UIV_NetworkHealthGroup self, int a_obj) => self.BuildPingTree();

        [Restores(NG, "EVENT_OnPlayerLeft")]
        public static void Group_EVENT_OnPlayerLeft(UIV_NetworkHealthGroup self, int a_obj) => self.BuildPingTree();

        [Restores(NG, "EVENT_OnConnectionRemoved")]
        public static void Group_EVENT_OnConnectionRemoved(UIV_NetworkHealthGroup self) => self.BuildPingTree();

        [Restores(NG, "BuildPingTree")]
        public static void Group_BuildPingTree(UIV_NetworkHealthGroup self) {
            if (!NetworkState.IsOnlineCoop || RuntimeManager.Instance.RuntimeState != RuntimeManager.ERuntimeState.Ready) {
                self.ClearPingTree();
                return;
            }
            if (!NetworkState.IsOnlineCoopHost) {
                if (!NetworkState.IsOnlineCoopClient) return;
                NetworkLatency latency = ClientNetworking.Instance.m_latency;
                if (self.TryGetPing(latency, out UIV_NetworkHealth _)) return;
                UIV_NetworkHealth item = self.m_parent.CreatePooledChild(self.m_activePingItems); // approx: inlined UIMenuController.CreatePooledChild
                item.SetPing(latency, -1);
                item.RectTransform.anchoredPosition = Vector2.zero;
                return;
            }
            List<UIV_NetworkHealth> used = new List<UIV_NetworkHealth>();
            foreach (ServerManager.ConnectionInfo connection in ServerManager.Instance.m_connections) {
                if (!self.TryGetPing(connection.Latency, out UIV_NetworkHealth visual)) {
                    UIV_NetworkHealth created = self.m_parent.CreatePooledChild(self.m_activePingItems);
                    created.SetPing(connection.Latency, connection.Connection.PlayerId);
                    used.Add(created);
                } else {
                    used.Add(visual);
                }
            }
            for (int i = Tracked(self).Count - 1; i >= 0; i--) {
                UIV_NetworkHealth item = Tracked(self)[i];
                if (!used.Contains(item)) self.m_parent.ReturnPooledChild(item, self.m_activePingItems); // approx: inlined UIMenuController.ReturnPooledChild
            }
            UILayoutHelper.AlignVertically(self.RectTransform, 0f, 0f, false, true);
        }

        [Restores(NG, "TryGetPing")]
        public static bool Group_TryGetPing(UIV_NetworkHealthGroup self, NetworkLatency a_latency, out UIV_NetworkHealth a_healthVisual) {
            foreach (UIV_NetworkHealth item in Tracked(self)) {
                if (item.Latency == a_latency) {
                    a_healthVisual = item;
                    return true;
                }
            }
            a_healthVisual = null;
            return false;
        }

        [Restores(NG, "ClearPingTree")]
        public static void Group_ClearPingTree(UIV_NetworkHealthGroup self) {
            for (int i = Tracked(self).Count - 1; i >= 0; i--)
                self.m_parent.ReturnPooledChild(Tracked(self)[i], self.m_activePingItems); // approx: inlined UIMenuController.ReturnPooledChild
        }
    }
}
