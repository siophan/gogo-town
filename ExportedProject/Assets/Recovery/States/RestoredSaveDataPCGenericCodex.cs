using System;
using System.IO;
using System.Reflection;
using Core.Platform;
using Core.Platform.PC;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredSaveDataPCGenericCodex
    {
        private const string TargetType = "Core.Platform.PC.SaveDataPC";

        private static string GetMagicSignature()
        {
            // Preserve the native field load instead of Mono's readonly string folding.
            return (string)typeof(SerializationVersion).GetField(nameof(SerializationVersion.MagicSignature), BindingFlags.Public | BindingFlags.Static).GetValue(null);
        }

        [Restores(TargetType, ".cctor")]
        public static void Initialize()
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            typeof(SaveDataPC).GetField("s_profileFileName", flags).SetValue(null, "profile.json");
            typeof(SaveDataPC).GetField("s_persistentDataPath", flags).SetValue(null, Application.persistentDataPath);
        }

        [Restores(TargetType, "get_SavePath")]
        public static string GetSavePath()
        {
            return string.Concat(SaveDataPC.__f_s_persistentDataPath(), "/DemoSaves");
        }

        [Restores(TargetType, "GetFullPath")]
        public static string GetFullPath(SaveDataPC self, string filename, TownProfileInfo profile)
        {
            if (profile != null && !string.IsNullOrEmpty(profile.DirName))
            {
                return string.Concat(new[] { SaveDataPC.SavePath, "/", profile.DirName, "/", filename });
            }

            return string.Concat(SaveDataPC.SavePath, "/", filename);
        }

        [Restores(TargetType, "SaveGenericAsync")]
        public static void SaveGenericAsync(SaveDataPC self, string filename, TownProfileInfo profile, byte[] data, Action<bool> onFailed, Action onSuccess)
        {
            bool saved = false;
            try
            {
                string path = GetFullPath(self, filename, profile);
                int separator = path.LastIndexOf("/", path.Length - 1, path.Length, StringComparison.CurrentCulture);
                Directory.CreateDirectory(path.Substring(0, separator));
                using (var stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read, 4096, FileOptions.None))
                using (var writer = new BinaryWriter(stream))
                {
                    writer.Write(GetMagicSignature());
                    writer.Write(data.Length);
                    writer.Write(data);
                    saved = true;
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }

            if (saved)
            {
                onSuccess?.Invoke();
            }
            else
            {
                onFailed?.Invoke(true);
            }
        }

        [Restores(TargetType, "LoadGenericAsync")]
        public static void LoadGenericAsync(SaveDataPC self, string filename, TownProfileInfo profile, Action onFailed, Action<byte[]> onSuccess)
        {
            string path = GetFullPath(self, filename, profile);
            if (File.Exists(path))
            {
                byte[] data = null;
                bool readFailed = false;
                try
                {
                    using (var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read, 4096, FileOptions.None))
                    using (var reader = new BinaryReader(stream))
                    {
                        if (reader.ReadString() == GetMagicSignature())
                        {
                            data = reader.ReadBytes(reader.ReadInt32());
                        }
                    }
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    readFailed = true;
                }

                if (!readFailed && data != null)
                {
                    onSuccess?.Invoke(data);
                    return;
                }
            }

            onFailed?.Invoke();
        }
    }
}
