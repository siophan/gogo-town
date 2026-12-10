using System;
using System.IO;
using System.Text;
using Core.Platform;
using Core.Platform.PC;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredSaveDataPCOptionsRawCodex
    {
        private const string TargetType = "Core.Platform.PC.SaveDataPC";

        [Restores(TargetType, "IsValidDirectory")]
        public static bool IsValidDirectory(SaveDataPC self, bool hasProfileFile, bool hasSaveFiles, bool isRootDirectory)
        {
            return hasSaveFiles && !isRootDirectory;
        }

        [Restores(TargetType, "DeleteFile")]
        public static void DeleteFile(SaveDataPC self, string filename, TownProfileInfo profile)
        {
            try
            {
                string path = RestoredSaveDataPCGenericCodex.GetFullPath(self, filename, profile);
                File.Delete(path);
            }
            catch
            {
            }
        }

        [Restores(TargetType, "LoadAsyncRaw")]
        public static void LoadAsyncRaw(SaveDataPC self, string filename, TownProfileInfo profile, Action onFailed, Action<byte[]> onSuccess)
        {
            string path = RestoredSaveDataPCGenericCodex.GetFullPath(self, filename, profile);
            try
            {
                byte[] data = File.ReadAllBytes(path);
                onSuccess(data);
            }
            catch
            {
                onFailed();
            }
        }

        [Restores(TargetType, "SaveOptionsAsync")]
        public static void SaveOptionsAsync(SaveDataPC self, string filename, string text, Action<bool> onFailed, Action onSuccess)
        {
            bool saved = false;
            try
            {
                string path = string.Concat(SaveDataPC.SavePath, "/", filename);
                int separator = path.LastIndexOf("/", path.Length - 1, path.Length, StringComparison.CurrentCulture);
                Directory.CreateDirectory(path.Substring(0, separator));
                using (var writer = new StreamWriter(path))
                {
                    writer.Write(text);
                }

                saved = true;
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

        [Restores(TargetType, "LoadOptionsAsync")]
        public static void LoadOptionsAsync(SaveDataPC self, string filename, Action<bool> onFailed, Action<string> onSuccess)
        {
            string path = string.Concat(SaveDataPC.SavePath, "/", filename);
            if (File.Exists(path))
            {
                string text = string.Empty;
                try
                {
                    using (var reader = new StreamReader(path, Encoding.UTF8, true, 1024))
                    {
                        text = reader.ReadToEnd();
                    }
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    text = string.Empty;
                }

                if (!string.IsNullOrEmpty(text))
                {
                    onSuccess?.Invoke(text);
                    return;
                }
            }

            onFailed?.Invoke(true);
        }
    }
}
