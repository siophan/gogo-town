using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables.Types;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.UI;
using Core.UI.PlayerModules;

namespace GGT.Recovery.Menus {
    // Core.GameLogic.Logic.Elements.LogicElement_OpenMenu, LogicComponent instantiations (objdump 0x18123d570..0x18123e610).
    // Field layout: 0x30 m_menuType, 0x38 m_waitForDismiss, 0x39 m_primaryPlayerOnly, 0x3a m_oneMenuPerTarget, 0x40 m_customTarget.
    // Opens the farm-plot / building Manage menu (UIMenu_ManageV2) among others.
    public static class RestoredOpenMenuElement {
        const string OM = "Core.GameLogic.Logic.Elements.LogicElement_OpenMenu";

        static System.Type MenuType(LogicElement_OpenMenu self) => LogicElement_OpenMenu.__f_m_menuType(self).Type;

        [Restores(OM, ".ctor")]
        public static void Ctor(LogicElement_OpenMenu self) {
            LogicElement_OpenMenu.__f_m_primaryPlayerOnly(self) = true;
            LogicElement_OpenMenu.__f_m_customTarget(self) = new VariableActor.Ref();
        }

        // Custom target wins when it resolves to a valid actor; otherwise the logic's source actor (the plot/building).
        // Native dereferences m_customTarget unconditionally; a null target falls back to the owner here.
        [Restores(OM, "GetTargetId")]
        public static int GetTargetId<T>(LogicElement_OpenMenu self, T a_owner) where T : ILogicOwner {
            var custom = LogicElement_OpenMenu.__f_m_customTarget(self);
            if (custom != null) {
                int id = custom.GetValue(a_owner);
                if (id > 0) return id;
            }
            return a_owner.Owner;
        }

        [Restores(OM, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_OpenMenu self, T a_owner) where T : ILogicOwner {
            if (LogicElement_OpenMenu.__f_m_oneMenuPerTarget(self) &&
                SingletonManager<UIManager>.Instance.IsOpen(MenuType(self), GetTargetId(self, a_owner)))
                return false;
            if (LogicElement_OpenMenu.__f_m_primaryPlayerOnly(self))
                return a_owner.Agent == SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayer.Id;
            int agent = a_owner.Agent;
            return agent >= 1 && agent <= 4;
        }

        [Restores(OM, "CanOpen")]
        public static bool CanOpen<T>(LogicElement_OpenMenu self, T a_owner) where T : ILogicOwner {
            if (!LogicElement_OpenMenu.__f_m_oneMenuPerTarget(self)) return true;
            return !SingletonManager<UIManager>.Instance.IsOpen(MenuType(self), GetTargetId(self, a_owner));
        }

        // With m_waitForDismiss the element stays running (returns false) until the menu is no longer active.
        [Restores(OM, "Execute")]
        public static bool Execute<T>(LogicElement_OpenMenu self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            ref LogicElement_OpenMenu.LogicData data = ref self.GetStateDataRef(a_owner);
            a_success = true;
            System.Type type = MenuType(self);
            int stackPlayer = -1;
            if (SingletonManager<UIManager>.Instance.IsPlayerOwnedMenu(type)) stackPlayer = a_owner.Agent;
            int target = GetTargetId(self, a_owner);
            bool wait = LogicElement_OpenMenu.__f_m_waitForDismiss(self);

            if (!(wait && data.Initialised)) {
                if (!CanOpen(self, a_owner) && wait) {
                    a_success = true;
                    return true;
                }
                if (IUIStack.IsPauseMenuOpen(a_owner.Agent)) {
                    a_success = false;
                    return true;
                }
                IUIStack.OpenAndBind(type, a_owner.Agent, target);
                if (wait) data.Initialised = true;
                a_success = true;
                if (!wait) return true;
            }
            return !IUIStack.IsActive(type, stackPlayer, true);
        }
    }
}
