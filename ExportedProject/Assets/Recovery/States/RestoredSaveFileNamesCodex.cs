using System.Runtime.CompilerServices;
using Core.Common;
using Core.Managers;
using Core.Managers.Common;
using Core.Saving;

namespace GGT.Recovery.States
{
    public static class RestoredSaveFileNamesCodex
    {
        [Restores("Core.Saving.LoadSaveManager", "get_Extension")]
        public static string Extension(LoadSaveManager self)
        {
            RuntimeHelpers.RunClassConstructor(typeof(SerializationVersion).TypeHandle);
            var sku = SingletonManager<GameManager>.Instance.SKU;
            string extension = ".sav";
            if (sku.SaveExtension.Override)
                extension = OverrideValue<string>.__f_m_value(ref sku.SaveExtension);
            if (extension.Length != 0 && extension[0] == '.') return extension;
            return "." + extension;
        }

        [Restores("Core.Saving.LoadSaveManager", "GetFileName")]
        public static string Name(LoadSaveManager self, int index, bool autoSave)
        {
            string format = autoSave ? "DWC_Autosave_{0}{1}" : "DWC_Save_{0}{1}";
            string slot = index.ToString();
            return string.Format(format, slot, self.Extension);
        }

        [Restores("Core.Saving.LoadSaveManager", "GetFileName")]
        public static string NameRef(LoadSaveManager self, LoadSaveManager.SlotRef slot)
            => self.GetFileName(slot.Index, slot.IsAutoSave);
    }
}
