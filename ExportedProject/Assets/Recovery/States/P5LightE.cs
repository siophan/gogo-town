using System;
using System.Collections.Generic;
using Core.Achievements;
using Core.Common;
using Core.GFX.Cinematics;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Player;
using Core.Serialization;
using Steamworks;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par5, area "light": host side of the networked cinematic handshake and the Steam floating
    // software keyboard hook. Translated from Ghidra pseudocode / disassembly.
    public static class P5LightE {
        // ==== Core.GFX.Cinematics.CinematicState (host requests) ==================================
        // @ 0x180B38C00: closes the UI of every other player, then acknowledges the requester.
        [Restores("Core.GFX.Cinematics.CinematicState", "HOST_ProcessUIRequest")]
        public static void CinematicState_HOST_ProcessUIRequest(CinematicState self, int a_playerId, List<int> a_totalPlayerIds) {
            if (!SingletonManager<PlayerManager>.Instance.m_players.TryGetValue(a_playerId, out PlayerWrapperBase player)) return;
            CinematicState.__f_m_remotePlayersInCinematics(self).Add(a_playerId);
            player.UIStack.CloseForCinematic();
            foreach (int playerId in a_totalPlayerIds) {
                if (playerId == a_playerId) continue;
                if (SingletonManager<PlayerManager>.Instance.m_players.TryGetValue(playerId, out PlayerWrapperBase other)) {
                    other.UIStack.CloseForCinematic();
                }
            }
            NetworkMessage.SendMessage(a_playerId, NetworkMessage.MessageType.CINEMATIC_REQUEST_UI_CLOSE, null, false, false, -1);
        }

        // @ 0x180B39030
        [Restores("Core.GFX.Cinematics.CinematicState", "HOST_ProcessMapRequest")]
        public static void CinematicState_HOST_ProcessMapRequest(CinematicState self, int a_playerId) {
            CinematicState.__f_m_manager(self).PopPlayerMap(a_playerId);
            NetworkMessage.SendMessage(a_playerId, NetworkMessage.MessageType.CINEMATIC_REQUEST_MAP_SETUP, null, false, false, -1);
        }

        // @ 0x180B390D0
        [Restores("Core.GFX.Cinematics.CinematicState", "HOST_ProcessEndRequest")]
        public static void CinematicState_HOST_ProcessEndRequest(CinematicState self, int a_playerId) {
            CinematicState.__f_m_remotePlayersInCinematics(self).Remove(a_playerId);
            NetworkMessage.SendMessage(a_playerId, NetworkMessage.MessageType.CINEMATIC_REQUEST_END, null, false, false, -1);
        }

        // ==== SoftwareKeyboard (Steam floating gamepad text input) ================================
        // @ 0x1809DF510. Native inlines TryShowSoftKeyboard / TryHideSoftKeyboard.
        [Restores("SoftwareKeyboard", "LateUpdate")]
        public static void SoftwareKeyboard_LateUpdate(SoftwareKeyboard self) {
            if (self.m_inputField.isFocused) self.TryShowSoftKeyboard();
            else self.TryHideSoftKeyboard();
        }

        // @ 0x1809DF720
        [Restores("SoftwareKeyboard", "TryShowSoftKeyboard")]
        public static void SoftwareKeyboard_TryShowSoftKeyboard(SoftwareKeyboard self) {
            if (!self.m_keyboardActive) self.ShowSoftKeyboard();
        }

        // @ 0x1809DF870
        [Restores("SoftwareKeyboard", "TryHideSoftKeyboard")]
        public static void SoftwareKeyboard_TryHideSoftKeyboard(SoftwareKeyboard self) {
            if (self.m_keyboardActive) self.HideSoftKeyboard();
        }

        // @ 0x1809DF930 (same native body as EnableSteamGamepadTextInput)
        [Restores("SoftwareKeyboard", "ShowSoftKeyboard")]
        public static void SoftwareKeyboard_ShowSoftKeyboard(SoftwareKeyboard self) {
            self.EnableSteamGamepadTextInput();
        }

        // @ 0x1809DFA70 (same native body as DisableSteamGamepadTextInput)
        [Restores("SoftwareKeyboard", "HideSoftKeyboard")]
        public static void SoftwareKeyboard_HideSoftKeyboard(SoftwareKeyboard self) {
            self.DisableSteamGamepadTextInput();
        }

        // @ 0x1809DF930
        [Restores("SoftwareKeyboard", "EnableSteamGamepadTextInput")]
        public static void SoftwareKeyboard_EnableSteamGamepadTextInput(SoftwareKeyboard self) {
            if (!SteamManager.Initialized) return;
            self.mTextCallback = Callback<FloatingGamepadTextInputDismissed_t>.Create(self.OnGamepadTextInputDismissed);
            EFloatingGamepadTextInputMode mode = self.m_inputField.multiLine
                ? EFloatingGamepadTextInputMode.k_EFloatingGamepadTextInputModeModeMultipleLines
                : EFloatingGamepadTextInputMode.k_EFloatingGamepadTextInputModeModeSingleLine;
            SteamUtils.ShowFloatingGamepadTextInput(mode, 0, 0, 640, 480);
            self.m_keyboardActive = true;
        }

        // @ 0x1809DFB20
        [Restores("SoftwareKeyboard", "OnGamepadTextInputDismissed")]
        public static void SoftwareKeyboard_OnGamepadTextInputDismissed(SoftwareKeyboard self, FloatingGamepadTextInputDismissed_t pCallback) {
            self.m_inputField.OnDeselect(null);
            if (!SteamManager.Initialized) return;
            if (self.mTextCallback == null) return;
            self.mTextCallback.Dispose();
            self.mTextCallback = null;
            self.m_keyboardActive = false;
        }

        // @ 0x1809DFA70
        [Restores("SoftwareKeyboard", "DisableSteamGamepadTextInput")]
        public static void SoftwareKeyboard_DisableSteamGamepadTextInput(SoftwareKeyboard self) {
            if (SteamManager.Initialized) {
                if (self.mTextCallback != null) {
                    self.mTextCallback.Dispose();
                    self.mTextCallback = null;
                }
                SteamUtils.DismissFloatingGamepadTextInput();
            }
            self.m_keyboardActive = false;
        }

        // ==== AchievementStats ====================================================================
        // @ 0x18066EBE0. Saves older than version 100 stored the stat table keyed by the enum name; those are
        // read into a temporary table and converted. Lambdas are <>c__DisplayClass0_0/0_1/0_2 b__0..b__3.
        [Restores("AchievementStats", "Serialize")]
        public static void AchievementStats_Serialize(AchievementStats self, Serializer a_serializer, int a_version) {
            if (!a_serializer.IsNetworking && a_serializer.IsReading && a_serializer.Version < 100) {
                Dictionary<string, Dictionary<ScriptableObjectWithGUID, int>> legacyStats = new Dictionary<string, Dictionary<ScriptableObjectWithGUID, int>>();
                a_serializer.AddDictionary(a_version, ref legacyStats,
                    a_serializer.IsReading ? new Dictionary<string, Dictionary<ScriptableObjectWithGUID, int>>() : null,
                    (ref string a_key, ref Dictionary<ScriptableObjectWithGUID, int> a_value, Serializer a_serializer1) => {
                        a_serializer1.AddString(a_version, ref a_key, "");
                        a_serializer1.AddDictionary(a_version, ref a_value, new Dictionary<ScriptableObjectWithGUID, int>(),
                            (ref ScriptableObjectWithGUID a_actorTypeKey, ref int a_count, Serializer a_serializer2) => {
                                a_serializer1.AddSO(a_version, ref a_actorTypeKey, null);
                                a_serializer1.AddInt(a_version, ref a_count, 0);
                            });
                    });
                AchievementStats.__f_m_actorTypeStats(self) = new Dictionary<AchievementStatUnlock.ECode, Dictionary<ScriptableObjectWithGUID, int>>();
                foreach (KeyValuePair<string, Dictionary<ScriptableObjectWithGUID, int>> legacyEntry in legacyStats) {
                    if (!Enum.TryParse(legacyEntry.Key, out AchievementStatUnlock.ECode code)) {
                        Debug.LogError("Unable to parse achievement key " + legacyEntry.Key);
                        continue;
                    }
                    AchievementStats.__f_m_actorTypeStats(self)[code] = new Dictionary<ScriptableObjectWithGUID, int>();
                    foreach (KeyValuePair<ScriptableObjectWithGUID, int> countEntry in legacyEntry.Value) {
                        AchievementStats.__f_m_actorTypeStats(self)[code].Add(countEntry.Key, countEntry.Value);
                    }
                }
                return;
            }
            a_serializer.AddDictionary(100, ref AchievementStats.__f_m_actorTypeStats(self),
                a_serializer.IsReading ? new Dictionary<AchievementStatUnlock.ECode, Dictionary<ScriptableObjectWithGUID, int>>() : null,
                (ref AchievementStatUnlock.ECode a_key, ref Dictionary<ScriptableObjectWithGUID, int> a_value, Serializer a_serializer1) => {
                    a_serializer1.AddEnum(a_version, ref a_key, AchievementStatUnlock.ECode.NONE);
                    a_serializer1.AddDictionary(a_version, ref a_value, new Dictionary<ScriptableObjectWithGUID, int>(),
                        (ref ScriptableObjectWithGUID a_actorTypeKey, ref int a_count, Serializer a_serializer2) => {
                            a_serializer1.AddSO(a_version, ref a_actorTypeKey, null);
                            a_serializer1.AddInt(a_version, ref a_count, 0);
                        });
                });
        }

        // ==== ThreadSafeCollectionPool`2 / ThreadSafeDictionaryPool`2 static pools ================
        // Lambdas are <>c.<.cctor>b__4_0 (create) and b__4_1 (clear on release).
        [Restores("ThreadSafeCollectionPool`2", ".cctor")]
        public static void ThreadSafeCollectionPool_cctor<TCollection, TItem>() where TCollection : class, ICollection<TItem>, new() {
            ThreadSafeCollectionPool<TCollection, TItem>.__f_s_pool() =
                new LockedObjectPool<TCollection>(() => new TCollection(), null, c => c.Clear(), null, 0, 1024, false);
        }

        [Restores("ThreadSafeDictionaryPool`2", ".cctor")]
        public static void ThreadSafeDictionaryPool_cctor<TKey, TValue>() {
            ThreadSafeDictionaryPool<TKey, TValue>.__f_s_pool() =
                new LockedObjectPool<Dictionary<TKey, TValue>>(() => new Dictionary<TKey, TValue>(), null, d => d.Clear(), null, 0, 512, false);
        }
    }
}
