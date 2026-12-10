using Core.Saving;
using Core.Platform;
using Core.Localization;

namespace GGT.Recovery.States
{
    public static class RestoredSaveErrorsCodex
    {
        [Restores("Core.Saving.LoadSaveManager", "OnSaveFail")]
        public static void Failed(LoadSaveManager self, bool displayMessage)
        {
            self.m_saving = false;
            self.SaveComplete?.Invoke(false);
        }

        [Restores("Core.Saving.LoadSaveManager", "GetStringForErrorCode")]
        public static LocalizedString ErrorText(LoadSaveManager self, SaveErrorCode code)
        {
            string key;
            switch ((int)code)
            {
                case 1: key = "LoadSave/ErrorCodes/Error_Corrupted"; break;
                case 2: key = "LoadSave/ErrorCodes/Error_Invalid_Version"; break;
                case 3: key = "LoadSave/ErrorCodes/Error_File_Not_Found"; break;
                default: key = "LoadSave/ErrorCodes/Default"; break;
            }
            return new LocalizedString(key);
        }
    }
}
