using System.Collections.Generic;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.States;
using Core.UI;
using Core.UI.Menus.ModeSelect;
using Core.UI.Menus.TownCreate;
using Core.UI.PlayerModules;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using GGT.Recovery.UI;

namespace GGT.Recovery.States
{
    public static class RestoredFullTownModeMenuCodex
    {
        const string Menu = "Core.UI.Menus.ModeSelect.UIMenu_ModeSelect";
        static GameManager Game => SingletonManager<GameManager>.Instance;

        [Restores(Menu, ".ctor")]
        public static void Construct(UIMenu_ModeSelect self) => self.m_activeItems = new List<UIV_ModeSelectItem>();

        [Restores(Menu, "OnActivateInternal")]
        public static void Activate(UIMenu_ModeSelect self, bool save)
        {
            RestoredUIMenuController.OnActivateInternal(self, save);
            self.Build(Game.SKU.AvailableGameModes);
        }

        [Restores(Menu, "OnDeactivateInternal")]
        public static void Deactivate(UIMenu_ModeSelect self, bool save)
        {
            RestoredUIMenuController.OnDeactivateInternal(self, save);
            self.ReturnAllChildren(self.m_modeSelectPrefab, ref self.m_activeItems);
        }

        [Restores(Menu, "Build")]
        public static void Build(UIMenu_ModeSelect self, GameModeData data)
        {
            foreach (var world in data.m_availableWorlds)
            {
                if (world.m_isTutorial) continue;
                var row = self.CreatePooledChild(self.m_modeSelectPrefab, self.m_container);
                row.Set(world);
                self.m_activeItems.Add(row);
                row.OnSubmitted.AddListener(self.EVENT_OnSubmitted);
            }
            UINavigationHelper.HorizontalNavigation(self.m_activeItems, row => row.Button);
        }

        [Restores(Menu, "OnFocusSetInternal")]
        public static void Focus(UIMenu_ModeSelect self) =>
            SingletonManager<SelectionManager>.Instance.Get(self.OwnerPlayerId).SetSelectedObject(self.m_activeItems[0].gameObject, true);

        [Restores(Menu, "EVENT_OnSubmitted")]
        public static void Submit(UIMenu_ModeSelect self, UIV_ButtonWrapper item)
        {
            if (!(item is UIV_ModeSelectItem row)) return;
            GameState_Run_In.GetActiveGameMode().SetMode(row.WorldData);
            self.OnModeSelected();
        }

        [Restores(Menu, "OnModeSelected")]
        public static void Selected(UIMenu_ModeSelect self)
        {
            if (GameModeData.ExpectedWorldData.m_isTutorial) Game.StateMachine.SetState<GameState_Run_In>();
            else IUIStack.OpenPrimary<UIMenu_TownCreate>(menu => {
                if (menu is UIMenu_TownCreate create) create.m_mode = UIMenu_TownCreate.EMode.Create;
            });
        }

        [Restores("Core.UI.Menus.ModeSelect.UIV_ModeSelectItem", "Set")]
        public static void Set(UIV_ModeSelectItem self, WorldData world)
        {
            self.WorldData = world;
            self.m_texture.texture = world.WorldDataTexture;
            self.m_typeIcon.sprite = world.WorldDataIcon;
            self.m_titleLabel.Set(world.WorldDataName);
            self.m_descriptionLabel.Set(world.WorldDataDescription);
            self.m_achievementsDisabled.SetActive(Game.SKU.DisableAchievements || !world.SupportsAchievements);
        }
    }
}
