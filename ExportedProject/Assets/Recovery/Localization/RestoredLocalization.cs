using System;
using System.Collections.Generic;
using System.Text;
using Core.Debugging;
using Core.Input;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Localization.Components;
using Core.Localization.Libraries;
using Core.Player;
using Core.Utils;

namespace GGT.Recovery.Localization {
    // Text lookup chain (RuntimeLibrary -> LocalizationManager -> LocalizedString), translated from native code
    // (Recovery/isil-annotated/Loc/*.txt). Before this every LocalizedString translated to null, so any text
    // set through LocalizedTextComponent kept its prefab placeholder ("New Text").
    public static class RestoredLocalization {
        const string NO_KEY_MESSAGE = "Unable to find {0}";

        // Native passes ELocalPlayerId.None on as the first local player.
        static ELocalPlayerId ParamPlayer(ELocalPlayerId id) => id == ELocalPlayerId.None ? (ELocalPlayerId)0 : id;

        static RuntimeLibrary Library() {
            var manager = LocalizationManager.Instance;
            return manager ? manager.m_library : null;
        }

        // ---------------- RuntimeLibrary ----------------
        // SHOW_KEYS / SHOW_PATH debug variants (prefix the uid or key) are not reproduced; both default to false.

        [Restores("Core.Localization.Libraries.RuntimeLibrary", "Translate")]
        public static string Translate(RuntimeLibrary self, UID a_key, Func<string, ELocalPlayerId, string> a_getParamFunc, ELocalPlayerId a_playerId) {
            if (!a_key.IsValid()) return "";
            if (RuntimeLibrary.__f_m_text(self).TryGetValue(a_key, out var entry)) {
                string value = entry.Value;
                RuntimeLibrary.ApplyLocalizationParamsRecursively(ref value, a_getParamFunc, a_playerId);
                return value;
            }
            return string.Format(NO_KEY_MESSAGE, a_key);
        }

        [Restores("Core.Localization.Libraries.RuntimeLibrary", "Translate")]
        public static string Translate(RuntimeLibrary self, UID a_key) {
            if (!a_key.IsValid()) return "";
            return RuntimeLibrary.__f_m_text(self).TryGetValue(a_key, out var entry) ? entry.Value : string.Format(NO_KEY_MESSAGE, a_key);
        }

        [Restores("Core.Localization.Libraries.RuntimeLibrary", "Translate")]
        public static string Translate(RuntimeLibrary self, LocalizedString a_localizedString, ELocalPlayerId a_playerId) {
            var copy = a_localizedString;
            return self.Translate(LocalizedString.__f_m_uid(ref a_localizedString), copy.GetParam, ParamPlayer(a_playerId));
        }

        [Restores("Core.Localization.Libraries.RuntimeLibrary", "ApplyLocalizationParamsRecursively")]
        public static void ApplyLocalizationParamsRecursively(ref string a_value, Func<string, ELocalPlayerId, string> a_getParamFunc, ELocalPlayerId a_playerId) {
            while (!string.IsNullOrEmpty(a_value)) {
                int open = a_value.IndexOf('{');
                int close = a_value.IndexOf('}');
                if (open == -1 || close == -1) return;
                string param = a_getParamFunc(a_value.Substring(open + 1, close - open - 1), a_playerId);
                ref var shared = ref RuntimeLibrary.__f_s_locBuilder();
                if (shared == null) shared = new StringBuilder();
                var builder = shared;
                builder.Length = 0;
                builder.Append(a_value.Substring(0, open));
                builder.Append(param);
                builder.Append(a_value.Substring(close + 1));
                a_value = builder.ToString();
            }
        }

        [Restores("Core.Localization.Libraries.RuntimeLibrary", "GetKeyForUID")]
        public static string GetKeyForUID(RuntimeLibrary self, UID a_key) {
            if (a_key.IsValid() && RuntimeLibrary.__f_m_text(self).TryGetValue(a_key, out var entry)) return entry.Key;
            return string.Empty;
        }

        [Restores("Core.Localization.Libraries.RuntimeLibrary", "GetUIDForKey")]
        public static UID GetUIDForKey(RuntimeLibrary self, string a_key) {
            if (RuntimeLibrary.__f_m_quickLookup(self).TryGetValue(a_key, out var uid)) return uid;
            foreach (var pair in RuntimeLibrary.__f_m_text(self)) {
                if (pair.Value.Key == a_key) {
                    RuntimeLibrary.__f_m_quickLookup(self)[a_key] = pair.Key;
                    return pair.Key;
                }
            }
            return UID.Invalid;
        }

        // ---------------- LocalizationManager ----------------

        [Restores("Core.Localization.LocalizationManager", "get_GlobalVariables")]
        public static LocalizationVariables get_GlobalVariables(LocalizationManager self) => self.m_globalVariables;

        [Restores("Core.Localization.LocalizationManager", "get_CurrentLanguage")]
        public static Core.Localization.Data.LocalizedDataItem get_CurrentLanguage(LocalizationManager self) => self.m_currentLanguage;

        [Restores("Core.Localization.LocalizationManager", "get_ActiveLanguageCode")]
        public static string get_ActiveLanguageCode(LocalizationManager self) => self.m_activeLanguageCode;

        [Restores("Core.Localization.LocalizationManager", "GetParam_Common")]
        public static string GetParam_Common(LocalizationManager self, string a_key, ELocalPlayerId a_playerId) {
            if (a_key.StartsWith("=")) return LocalizationManager.Instance.m_globalVariables.ProcessFormula(a_key, a_playerId);
            if (a_key.IndexOf('/') == -1) return string.Empty;
            UID uid = LocalizationManager.Instance.m_library.GetUIDForKey(a_key);
            if (!uid.IsValid()) return string.Empty;
            return LocalizationManager.Instance.m_library.Translate(uid, self.GetParam_Common, a_playerId);
        }

        [Restores("Core.Localization.LocalizationManager", "TranslateKey")]
        public static string TranslateKey(LocalizationManager self, string a_key, ELocalPlayerId a_playerId) {
            UID uid = self.m_library.GetUIDForKey(a_key);
            return self.m_library.Translate(uid, self.GetParam_Common, a_playerId);
        }

        [Restores("Core.Localization.LocalizationManager", "Translate")]
        public static string Translate(LocalizationManager self, LocalizedString a_string, ELocalPlayerId a_playerId) {
            var copy = a_string;
            return self.m_library.Translate(LocalizedString.__f_m_uid(ref a_string), copy.GetParam, ParamPlayer(a_playerId));
        }

        [Restores("Core.Localization.LocalizationManager", "Translate")]
        public static string Translate(LocalizationManager self, UID a_uid, Func<string, ELocalPlayerId, string> a_getParam, ELocalPlayerId a_playerId)
            => self.m_library.Translate(a_uid, a_getParam, a_playerId);

        [Restores("Core.Localization.LocalizationManager", "GetUIDForKey")]
        public static UID GetUIDForKey(LocalizationManager self, string a_key) => self.m_library.GetUIDForKey(a_key);

        [Restores("Core.Localization.LocalizationManager", "GetKeyForUID")]
        public static string GetKeyForUID(LocalizationManager self, UID a_key) => self.m_library.GetKeyForUID(a_key);

        // ---------------- LocalizedString ----------------

        [Restores("Core.Localization.LocalizedString", ".ctor")]
        public static void Ctor(ref LocalizedString self, UID a_guid) {
            LocalizedString.__f_m_uid(ref self) = a_guid;
            LocalizedString.__f_m_stringParameters(ref self) = new Dictionary<string, string>();
            LocalizedString.__f_m_localizedParameters(ref self) = new Dictionary<string, LocalizedString>();
        }

        [Restores("Core.Localization.LocalizedString", ".ctor")]
        public static void Ctor(ref LocalizedString self, string a_key) {
            LocalizedString.__f_m_uid(ref self) = LocalizationManager.Instance.m_library.GetUIDForKey(a_key);
            if (!LocalizedString.__f_m_uid(ref self).IsValid()) Log.Error("Unable to find UID for Key " + a_key + ", loc string will be blank");
            LocalizedString.__f_m_stringParameters(ref self) = new Dictionary<string, string>();
            LocalizedString.__f_m_localizedParameters(ref self) = new Dictionary<string, LocalizedString>();
        }

        [Restores("Core.Localization.LocalizedString", "get_GUID")]
        public static UID get_GUID(ref LocalizedString self) => LocalizedString.__f_m_uid(ref self);

        [Restores("Core.Localization.LocalizedString", "get_IsEmpty")]
        public static bool get_IsEmpty(ref LocalizedString self) => !LocalizedString.__f_m_uid(ref self).IsValid();

        [Restores("Core.Localization.LocalizedString", "get_HasParams")]
        public static bool get_HasParams(ref LocalizedString self)
            => (LocalizedString.__f_m_stringParameters(ref self) != null && LocalizedString.__f_m_stringParameters(ref self).Count > 0)
            || (LocalizedString.__f_m_localizedParameters(ref self) != null && LocalizedString.__f_m_localizedParameters(ref self).Count > 0);

        [Restores("Core.Localization.LocalizedString", "GetTranslation")]
        public static string GetTranslation(ref LocalizedString self, ELocalPlayerId a_ownerIdentifier) {
            var manager = LocalizationManager.Instance;
            if (!manager) return "LOCALIZATION MANAGER NOT FOUND";
            var copy = self;
            return manager.m_library.Translate(LocalizedString.__f_m_uid(ref self), copy.GetParam, ParamPlayer(a_ownerIdentifier));
        }

        [Restores("Core.Localization.LocalizedString", "ToString")]
        public static string ToString(ref LocalizedString self) => self.GetTranslation(ELocalPlayerId.None);

        [Restores("Core.Localization.LocalizedString", "GetParam")]
        public static string GetParam(ref LocalizedString self, string a_key, ELocalPlayerId a_playerId) {
            if (a_key.Length > 0 && a_key[0] == '=')
                return LocalizationManager.Instance.m_globalVariables.ProcessFormula(a_key, a_playerId);
            if (a_key.Length > 0 && a_key[0] == '@') {
                // Glyph parameter: "@Action" -> the player's glyph markup for that action.
                string glyphKey = a_key.Substring(1, a_key.Length - 1);
                var players = PlayerManager.Instance;
                if (players.m_localPlayers.TryGetValue(a_playerId, out var wrapper))
                    return wrapper.m_glyphModule.GetGlyphForText(glyphKey);
                return glyphKey;
            }
            if (LocalizedString.__f_m_stringParameters(ref self) != null && LocalizedString.__f_m_stringParameters(ref self).TryGetValue(a_key, out var text)) return text;
            if (LocalizedString.__f_m_localizedParameters(ref self) != null && LocalizedString.__f_m_localizedParameters(ref self).TryGetValue(a_key, out var localized))
                return localized.GetTranslation(ELocalPlayerId.None);
            if (a_key.IndexOf('/') == -1) return string.Empty;
            UID uid = LocalizationManager.Instance.m_library.GetUIDForKey(a_key);
            if (!uid.IsValid()) return string.Empty;
            var copy = self;
            return LocalizationManager.Instance.m_library.Translate(uid, copy.GetParam, a_playerId);
        }

        [Restores("Core.Localization.LocalizedString", "GetKey")]
        public static string GetKey(ref LocalizedString self) {
            var library = Library();
            if (library != null && LocalizedString.__f_m_uid(ref self).IsValid() && RuntimeLibrary.__f_m_text(library).TryGetValue(LocalizedString.__f_m_uid(ref self), out var entry)) return entry.Key;
            return string.Empty;
        }

        [Restores("Core.Localization.LocalizedString", "GetHashCode")]
        public static int GetHashCode(ref LocalizedString self) {
            var data = UID.__f_m_data(ref LocalizedString.__f_m_uid(ref self));
            if (data == null || data.Length != 2) return 0;
            long a = data[0], b = data[1];
            return (int)((a >> 32) ^ (b >> 32) ^ a ^ b);
        }

        [Restores("Core.Localization.LocalizedString", "Equals")]
        public static bool Equals(ref LocalizedString self, LocalizedString a_other)
            => LocalizedString.__f_m_uid(ref self) == LocalizedString.__f_m_uid(ref a_other) && self.CompareParams(a_other);

        [Restores("Core.Localization.LocalizedString", "Equals")]
        public static bool Equals(ref LocalizedString self, object a_obj)
            => a_obj is LocalizedString other && self.Equals(other);

        [Restores("Core.Localization.LocalizedString", "CompareParams")]
        public static bool CompareParams(ref LocalizedString self, LocalizedString a_other) {
            if (LocalizedString.__f_m_stringParameters(ref self) != null && LocalizedString.__f_m_stringParameters(ref a_other) != null
                && !SameEntries(LocalizedString.__f_m_stringParameters(ref self), LocalizedString.__f_m_stringParameters(ref a_other), (x, y) => x == y)) return false;
            if (LocalizedString.__f_m_localizedParameters(ref self) != null && LocalizedString.__f_m_localizedParameters(ref a_other) != null)
                return SameEntries(LocalizedString.__f_m_localizedParameters(ref self), LocalizedString.__f_m_localizedParameters(ref a_other), (x, y) => x.Equals(y));
            return true;
        }

        [Restores("Core.Localization.LocalizedString", "op_Equality")]
        public static bool op_Equality(LocalizedString a_levelA, LocalizedString a_levelB) => a_levelA.Equals(a_levelB);

        [Restores("Core.Localization.LocalizedString", "op_Inequality")]
        public static bool op_Inequality(LocalizedString a_levelA, LocalizedString a_levelB) => !a_levelA.Equals(a_levelB);

        // DictionaryExtensions.AreEqual (still a placeholder): same count and every key maps to an equal value.
        static bool SameEntries<T>(Dictionary<string, T> a, Dictionary<string, T> b, Func<T, T, bool> equal) {
            if (ReferenceEquals(a, b)) return true;
            if (a.Count != b.Count) return false;
            foreach (var pair in a)
                if (!b.TryGetValue(pair.Key, out var other) || !equal(pair.Value, other)) return false;
            return true;
        }
    }
}
