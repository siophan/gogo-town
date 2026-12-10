// Round 10 (menusmisc): Core.UI.Menus.SeedBank.* (UIMenu_SeedBank, UIV_SeedBankItem, UIMenu_Dialogue ctor) restored from native code.
using System.Collections.Generic;
using Core.Assets;
using Core.GameData;
using Core.GameData.Data;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Seeds;
using Core.UI.Menus;
using Core.UI.Menus.SeedBank;

namespace GGT.Recovery.Menus
{
    public static class R10MenusMiscSeedBank
    {
        const string T = "Core.UI.Menus.SeedBank.UIMenu_SeedBank";

        [Restores(T, ".ctor")]
        public static void Ctor(UIMenu_SeedBank self)
        {
            UIMenu_ActorBind.__bf_BindTarget(self) = -1;
        }

        [Restores("Core.UI.Menus.SeedBank.UIMenu_Dialogue", ".ctor")]
        public static void Dialogue_Ctor(UIMenu_Dialogue self)
        {
            UIMenu_ActorBind.__bf_BindTarget(self) = -1;
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_SeedBank self, bool a_saveDesiredState)
        {
            GameData_Inventory_SeedType data = null;
            self.__base_OnActivateInternal(a_saveDesiredState);
            List<SeedType> seeds = SingletonManager<AssetManager>.Instance.GetAssetsOfType<SeedType>();
            SingletonManager<GameDataManager>.Instance.TryGetData(out data);
            // <>c__DisplayClass3_0.<OnActivateInternal>b__0
            seeds.Sort((SeedType a, SeedType b) =>
            {
                bool discoveredA = data.IsDiscovered(a.GUID); // approx: inlined IsDiscovered
                bool discoveredB = data.IsDiscovered(b.GUID); // approx: inlined IsDiscovered
                int countA = data.GetCount(a.GUID);
                int countB = data.GetCount(b.GUID);
                bool readyA = discoveredA ? false : countA > 0;
                bool readyB = discoveredB ? false : countB > 0;
                if (readyA != readyB)
                    return readyB ? 1 : -1;
                if (discoveredA != discoveredB)
                    return discoveredB ? 1 : -1;
                if (countA != countB)
                    return countA > countB ? -1 : 1;
                string nameA = a.m_displayName.GetTranslation(ELocalPlayerId.None);
                string nameB = b.m_displayName.GetTranslation(ELocalPlayerId.None);
                return string.CompareOrdinal(nameA, nameB); // approx: inlined String.CompareOrdinal (ref-equal 0, null checks, first char diff, CompareOrdinalHelper)
            });
            self.m_itemList.Populate(seeds, true);
        }

        [Restores("Core.UI.Menus.SeedBank.UIV_SeedBankItem", "AddBinds")]
        public static void Item_AddBinds(UIV_SeedBankItem self)
        {
            SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_SeedType data);
            int count = data.GetCount(self.BindTarget.GUID);
            bool identified = data.IsIdentified(self.BindTarget);
            self.m_discoveredContainer.SetActive(data.IsDiscovered(self.BindTarget.GUID)); // approx: inlined IsDiscovered
            if (identified)
                self.m_seedTitleLabel.text = self.BindTarget.m_displayName.GetTranslation(ELocalPlayerId.None);
            else
                self.m_seedTitleLabel.text = "????";
            self.m_seedQuantityLabel.text = count.ToString();
        }
    }
}
