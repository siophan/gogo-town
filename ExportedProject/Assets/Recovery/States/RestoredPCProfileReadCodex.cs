using System;
using System.Collections.Generic;
using System.IO;
using Core.Managers;
using Core.Platform;
using Core.Platform.PC;
using Core.Saving;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredPCProfileReadCodex
    {
        [Restores("Core.Platform.PC.SaveDataPC", "GetProfile")]
        public static TownProfileInfo GetProfile(SaveDataPC self, string directory)
        {
            string path = SaveDataPC.SavePath + "/" + directory;
            string extension = SingletonManager<LoadSaveManager>.Instance.Extension;
            string[] saves = Directory.Exists(path) ? Directory.GetFiles(path, "*" + extension) : null;
            string profileFile = path + "/" + SaveDataPC.__f_s_profileFileName();
            bool hasProfile = File.Exists(profileFile);
            if (!self.IsValidDirectory(hasProfile, saves != null && saves.Length > 0, string.IsNullOrEmpty(directory)))
            {
                return null;
            }
            TownProfileInfo profile = null;
            try
            {
                if (File.Exists(profileFile))
                {
                    string json = File.ReadAllText(profileFile);
                    if (!string.IsNullOrEmpty(json))
                    {
                        profile = JsonUtility.FromJson<TownProfileInfo>(json);
                    }
                }
            }
            catch
            {
                // The original JSON/file-read region falls back to a new profile.
            }
            if (profile == null)
            {
                profile = new TownProfileInfo();
            }
            profile.DirName = directory;
            if (string.IsNullOrEmpty(profile.DisplayName) && !string.IsNullOrEmpty(directory))
            {
                profile.DisplayName = directory;
            }
            self.LoadLatestWriteTime(saves, profile);
            return profile;
        }

        [Restores("Core.Platform.PC.SaveDataPC", "GetProfileListInternal")]
        public static void GetProfiles(SaveDataPC self, List<TownProfileInfo> profiles)
        {
            TownProfileInfo rootProfile = self.GetProfile(string.Empty);
            if (rootProfile != null)
            {
                profiles.Add(rootProfile);
            }
            if (!Directory.Exists(SaveDataPC.SavePath))
            {
                return;
            }
            string[] directories = Directory.GetDirectories(SaveDataPC.SavePath);
            foreach (string directory in directories)
            {
                TownProfileInfo profile = self.GetProfile(new DirectoryInfo(directory).Name);
                if (profile != null)
                {
                    profiles.Add(profile);
                }
            }
        }

        [Restores("Core.Platform.PC.SaveDataPC", "GetTownProfile")]
        public static void GetTownProfile(SaveDataPC self, string name, Action failed, Action<TownProfileInfo> succeeded)
        {
            using (ThreadSafeListPool<TownProfileInfo>.Get(out List<TownProfileInfo> profiles))
            {
                self.GetProfileListInternal(profiles);
                foreach (TownProfileInfo profile in profiles)
                {
                    if (profile.DirName == name)
                    {
                        succeeded?.Invoke(profile);
                        return;
                    }
                }
                failed();
            }
        }

        [Restores("Core.Platform.PC.SaveDataPC", "LoadLatestWriteTime")]
        public static void LoadLatest(SaveDataPC self, string[] paths, TownProfileInfo profile)
        {
            using (ThreadSafeListPool<string>.Get(out List<string> existingPaths))
            {
                foreach (string path in paths)
                {
                    if (File.Exists(path))
                    {
                        existingPaths.Add(path);
                    }
                }
                int pending = existingPaths.Count;
                byte[] latestMetadata = null;
                Texture2D latestIcon = null;
                DateTime latestDate = DateTime.MinValue;
                Action<byte[], Texture2D> onMetadata = (data, icon) =>
                {
                    profile.OnLoadMetaData(data, icon);
                    if (latestMetadata == null || profile.LastSaveMeta.DateTime > latestDate)
                    {
                        latestMetadata = data;
                        latestIcon = icon;
                        latestDate = profile.LastSaveMeta.DateTime;
                    }
                    pending--;
                    if (pending == 0)
                    {
                        profile.OnMetaLoadSuccess(latestMetadata, latestIcon);
                    }
                };
                foreach (string path in existingPaths)
                {
                    self.LoadMetaDataAsync(path, null, onMetadata);
                }
            }
        }
    }
}
