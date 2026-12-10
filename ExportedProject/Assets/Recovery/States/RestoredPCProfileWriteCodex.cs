using System;
using System.Collections.Generic;
using System.IO;
using Core.Platform;
using Core.Platform.PC;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredPCProfileWriteCodex
    {
        private const string Target = "Core.Platform.PC.SaveDataPC";

        [Restores(Target, "GetDirName")]
        public static string GetDirectoryName(SaveDataPC self, string profileName)
        {
            foreach (char invalidCharacter in Path.GetInvalidFileNameChars())
            {
                profileName = profileName.Replace(invalidCharacter, '_');
            }
            if (string.IsNullOrEmpty(profileName))
            {
                return null;
            }

            string directoryName = profileName;
            string path = SaveDataPC.SavePath + "/" + directoryName;
            int suffix = 0;
            while (Directory.Exists(path))
            {
                suffix++;
                directoryName = string.Format("{0}_{1}", profileName, suffix);
                path = SaveDataPC.SavePath + "/" + directoryName;
            }
            return directoryName;
        }

        [Restores(Target, "CreateTownProfile")]
        public static void Create(SaveDataPC self, TownProfileInfo profile,
            Action failed, Action<TownProfileInfo> succeeded)
        {
            if (profile == null || string.IsNullOrEmpty(profile.DisplayName))
            {
                failed();
                return;
            }

            using (ThreadSafeListPool<TownProfileInfo>.Get(out List<TownProfileInfo> profiles))
            {
                self.GetProfileListInternal(profiles);
                string directoryName = self.GetDirName("Town");
                if (string.IsNullOrEmpty(directoryName))
                {
                    failed();
                    return;
                }
                string directory = SaveDataPC.SavePath + "/" + directoryName;
                Directory.CreateDirectory(directory);
                profile.DirName = directoryName;
                string json = JsonUtility.ToJson(profile);
                File.WriteAllText(directory + "/" + SaveDataPC.__f_s_profileFileName(), json);
                succeeded(profile);
            }
        }

        [Restores(Target, "SaveTownProfile")]
        public static void Save(SaveDataPC self, TownProfileInfo profile,
            Action failed, Action succeeded)
        {
            if (profile == null)
            {
                return;
            }
            string directory = string.IsNullOrEmpty(profile.DirName)
                ? SaveDataPC.SavePath ?? string.Empty
                : SaveDataPC.SavePath + "/" + profile.DirName;
            if (!Directory.Exists(directory))
            {
                failed?.Invoke();
                return;
            }
            string json = JsonUtility.ToJson(profile);
            File.WriteAllText(directory + "/" + SaveDataPC.__f_s_profileFileName(), json);
            succeeded?.Invoke();
        }
    }
}
