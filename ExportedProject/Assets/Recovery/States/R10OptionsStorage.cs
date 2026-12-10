using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Core.Options;
using Core.Options.OptionTypes;
using Core.Serialization;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Option storage back-ends, translated from Recovery/isil-annotated/PlatformOptions_PlainText.txt and
    // PlatformOptions_PlayerPrefs.txt. Same file name ("options.txt"), same PlayerPrefs keys ("Options." + key), same text format
    // as native. GameOptions.Log is an empty method natively, so its (compiled away) calls are not translated.
    public static class R10OptionsStorage
    {
        private const string PT = "Core.Options.OptionTypes.PlatformOptions_PlainText";
        private const string PP = "Core.Options.OptionTypes.PlatformOptions_PlayerPrefs";

        // ---- PlatformOptions_PlainText ----

        [Restores(PT, ".ctor")]
        public static void PlainText_ctor(PlatformOptions_PlainText self)
        {
            PlatformOptions_PlainText.__f_m_parsedData(self) = new Dictionary<EOptionsKeys, string>();
            PlatformOptions_PlainText.__f_m_builder(self) = new StringBuilder();
        }

        [Restores(PT, "WriteToDisk")]
        public static void PlainText_WriteToDisk(PlatformOptions_PlainText self)
        {
            self.BuildOutput();
            SerializationManager manager = SerializationManager.Instance;
            string data = PlatformOptions_PlainText.__f_m_builder(self).ToString();
            manager.SaveOptionsAsync("options.txt", data, self.OnSaveFailed, self.OnSaveSuccess);
        }

        [Restores(PT, "ReadFromDisk")]
        public static void PlainText_ReadFromDisk(PlatformOptions_PlainText self)
        {
            SerializationManager manager = SerializationManager.Instance;
            manager.LoadOptionsAsync("options.txt", self.OnLoadFailed, self.OnLoadSuccess);
        }

        [Restores(PT, "OnLoadFailed")]
        public static void PlainText_OnLoadFailed(PlatformOptions_PlainText self, bool a_obj)
        {
            self.OnReadComplete();
        }

        [Restores(PT, "OnFailed")]
        public static void PlainText_OnFailed(PlatformOptions_PlainText self, string msg)
        {
            self.OnReadComplete();
        }

        [Restores(PT, "OnLoadSuccess")]
        public static void PlainText_OnLoadSuccess(PlatformOptions_PlainText self, string data)
        {
            Dictionary<EOptionsKeys, string> parsed = PlatformOptions_PlainText.__f_m_parsedData(self);
            parsed.Clear();
            string[] lines = data.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                int split = line.IndexOf("=", StringComparison.Ordinal);
                if (split == -1)
                {
                    continue;
                }
                string keyText = lines[i].Substring(0, split);
                string valueText = lines[i].Substring(split + 1);
                if (Enum.TryParse(keyText, out EOptionsKeys key))
                {
                    parsed[key] = valueText;
                }
            }

            foreach (EOptionsKeys key in PlatformOptions.__f_m_stringKeys(self))
            {
                if (parsed.TryGetValue(key, out string text))
                {
                    self.LoadOption(key, text);
                }
            }
            foreach (EOptionsKeys key in PlatformOptions.__f_m_intKeys(self))
            {
                if (parsed.TryGetValue(key, out string text))
                {
                    if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
                    {
                        self.LoadOption(key, value);
                    }
                }
            }
            foreach (EOptionsKeys key in PlatformOptions.__f_m_floatKeys(self))
            {
                if (parsed.TryGetValue(key, out string text))
                {
                    if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
                    {
                        self.LoadOption(key, value);
                    }
                }
            }

            // inlined OnReadComplete
            self.InformParamsOfLoad();
            ref Action onLoadComplete = ref PlatformOptions.__f_m_onLoadComplete(self);
            if (onLoadComplete != null)
            {
                onLoadComplete();
            }
            onLoadComplete = null;
        }

        [Restores(PT, "BuildOutput")]
        public static void PlainText_BuildOutput(PlatformOptions_PlainText self)
        {
            PlatformOptions_PlainText.__f_m_builder(self).Length = 0;
            foreach (KeyValuePair<EOptionsKeys, string> pair in PlatformOptions.__f_m_stringValues(self))
            {
                if (pair.Key == EOptionsKeys.NONE)
                {
                    continue;
                }
                PlatformOptions_PlainText.__f_m_builder(self).Append(pair.Key.ToString()).Append("=").Append(pair.Value)
                    .Append(Environment.NewLine);
            }
            foreach (KeyValuePair<EOptionsKeys, int> pair in PlatformOptions.__f_m_intValues(self))
            {
                if (pair.Key == EOptionsKeys.NONE)
                {
                    continue;
                }
                PlatformOptions_PlainText.__f_m_builder(self).Append(pair.Key.ToString()).Append("=")
                    .Append(pair.Value.ToString(CultureInfo.InvariantCulture)).Append(Environment.NewLine);
            }
            foreach (KeyValuePair<EOptionsKeys, float> pair in PlatformOptions.__f_m_floatValues(self))
            {
                if (pair.Key == EOptionsKeys.NONE)
                {
                    continue;
                }
                PlatformOptions_PlainText.__f_m_builder(self).Append(pair.Key.ToString()).Append("=")
                    .Append(pair.Value.ToString(CultureInfo.InvariantCulture)).Append(Environment.NewLine);
            }
        }

        // ---- PlatformOptions_PlayerPrefs ----

        [Restores(PP, "GetKey")]
        public static string PlayerPrefs_GetKey(PlatformOptions_PlayerPrefs self, EOptionsKeys a_key)
        {
            return string.Format("{0}{1}", "Options.", a_key);
        }

        [Restores(PP, "ReadFromDisk")]
        public static void PlayerPrefs_ReadFromDisk(PlatformOptions_PlayerPrefs self)
        {
            self.Load(PlatformOptions.__f_m_stringKeys(self), ref PlatformOptions.__f_m_stringValues(self));
            self.Load(PlatformOptions.__f_m_floatKeys(self), ref PlatformOptions.__f_m_floatValues(self));
            self.Load(PlatformOptions.__f_m_intKeys(self), ref PlatformOptions.__f_m_intValues(self));
            self.OnReadComplete();
        }

        [Restores(PP, "WriteToDisk")]
        public static void PlayerPrefs_WriteToDisk(PlatformOptions_PlayerPrefs self)
        {
            self.Save(PlatformOptions.__f_m_stringValues(self));
            self.Save(PlatformOptions.__f_m_floatValues(self));
            self.Save(PlatformOptions.__f_m_intValues(self));
        }

        [Restores(PP, "Save")]
        public static void PlayerPrefs_SaveString(PlatformOptions_PlayerPrefs self, Dictionary<EOptionsKeys, string> cache)
        {
            foreach (KeyValuePair<EOptionsKeys, string> pair in cache)
            {
                PlayerPrefs.SetString(self.GetKey(pair.Key), pair.Value); // approx: inlined PlayerPrefs.SetString
            }
        }

        [Restores(PP, "Load")]
        public static void PlayerPrefs_LoadString(PlatformOptions_PlayerPrefs self, List<EOptionsKeys> keys,
            ref Dictionary<EOptionsKeys, string> cache)
        {
            foreach (EOptionsKeys key in keys)
            {
                string prefKey = self.GetKey(key);
                if (PlayerPrefs.HasKey(prefKey))
                {
                    cache[key] = PlayerPrefs.GetString(prefKey);
                }
            }
        }

        [Restores(PP, "Save")]
        public static void PlayerPrefs_SaveFloat(PlatformOptions_PlayerPrefs self, Dictionary<EOptionsKeys, float> cache)
        {
            foreach (KeyValuePair<EOptionsKeys, float> pair in cache)
            {
                PlayerPrefs.SetFloat(self.GetKey(pair.Key), pair.Value); // approx: inlined PlayerPrefs.SetFloat
            }
        }

        [Restores(PP, "Load")]
        public static void PlayerPrefs_LoadFloat(PlatformOptions_PlayerPrefs self, List<EOptionsKeys> keys,
            ref Dictionary<EOptionsKeys, float> cache)
        {
            foreach (EOptionsKeys key in keys)
            {
                string prefKey = self.GetKey(key);
                if (PlayerPrefs.HasKey(prefKey))
                {
                    cache[key] = PlayerPrefs.GetFloat(prefKey);
                }
            }
        }

        [Restores(PP, "Save")]
        public static void PlayerPrefs_SaveInt(PlatformOptions_PlayerPrefs self, Dictionary<EOptionsKeys, int> cache)
        {
            foreach (KeyValuePair<EOptionsKeys, int> pair in cache)
            {
                PlayerPrefs.SetInt(self.GetKey(pair.Key), pair.Value); // approx: inlined PlayerPrefs.SetInt
            }
        }

        [Restores(PP, "Load")]
        public static void PlayerPrefs_LoadInt(PlatformOptions_PlayerPrefs self, List<EOptionsKeys> keys,
            ref Dictionary<EOptionsKeys, int> cache)
        {
            foreach (EOptionsKeys key in keys)
            {
                string prefKey = self.GetKey(key);
                if (PlayerPrefs.HasKey(prefKey))
                {
                    cache[key] = PlayerPrefs.GetInt(prefKey);
                }
            }
        }
    }
}
