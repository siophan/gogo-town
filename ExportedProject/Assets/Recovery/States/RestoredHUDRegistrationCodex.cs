using System.Collections.Generic;
using Core.Actors;
using Core.GameData;
using Core.GameData.Data;
using Core.Localization;
using Core.Seeds;
using Core.UI.Menus;

namespace GGT.Recovery.States
{
    public static class RestoredHUDRegistrationCodex
    {
        private const string TargetType = "Core.UI.Menus.UIMenu_HUD";

        [Restores(TargetType, "RegisterEventsInternal")]
        public static void Register(UIMenu_HUD self)
        {
            self.m_disableHudAction.Enable();
            self.m_disableHudAction.performed += self.OnDisableHudAction;
            if (GameDataManager.Instance.TryGetData(out self.m_seedTypeInventory))
            {
                self.m_seedTypeInventory.OnAdded.AddListener(self.HandleOnSeedAdded);
            }

            var seedBanks = new List<Actor>();
            ActorManager.Instance.GetActorsWithTag(ref seedBanks, new[] { EActorTag.SeedBank });
            if (seedBanks.Count > 0)
            {
                self.m_seedBankAttach.Bind(seedBanks[0].Id);
            }
        }

        [Restores(TargetType, "DeregisterEventsInternal")]
        public static void Deregister(UIMenu_HUD self)
        {
            self.m_disableHudAction.Disable();
            self.m_disableHudAction.performed -= self.OnDisableHudAction;
            if (self.m_seedTypeInventory != null)
            {
                self.m_seedTypeInventory.OnAdded.RemoveListener(self.HandleOnSeedAdded);
            }
            self.m_seedTypeInventory = null;
        }

        [Restores(TargetType, "HandleOnSeedAdded")]
        public static void SeedAdded(UIMenu_HUD self, SeedType seed, int quantity)
        {
            if (self.m_seedTypeInventory == null)
            {
                return;
            }

            var entries = GameData_Inventory<SeedType>.__f_m_entries(self.m_seedTypeInventory);
            if (!entries.TryGetValue(seed.GUID, out _))
            {
                var newSeedText = new LocalizedString("Notifications/FoundNewSeed");
                return;
            }

            var foundSeedText = new LocalizedString("Notifications/FoundSeed");
            foundSeedText.AddParameter("0", seed.m_displayName);
            foundSeedText.AddParameter("1", quantity.ToString());
            // The shipped native method stops after building this local text; it does not enqueue it.
        }
    }
}
