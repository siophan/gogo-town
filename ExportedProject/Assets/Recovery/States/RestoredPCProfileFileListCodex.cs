using System;
using System.Collections.Generic;
using System.IO;
using Core.Platform;
using Core.Platform.PC;
using Core.Saving;

namespace GGT.Recovery.States
{
    public static class RestoredPCProfileFileListCodex
    {
        [Restores("Core.Platform.PC.SaveDataPC", "GetTownProfileFileList")]
        public static void GetFiles(SaveDataPC self, TownProfileInfo profile, Action failed, Action<List<string>> success)
        {
            if (profile == null)
            {
                failed();
                return;
            }

            string directory = SaveDataPC.SavePath + "/" + profile.DirName;
            string extension = LoadSaveManager.Instance.Extension;
            var names = new List<string>();
            if (Directory.Exists(directory))
                foreach (string file in Directory.GetFiles(directory, "*" + extension))
                    names.Add(new FileInfo(file).Name);
            success(names);
        }
    }
}
