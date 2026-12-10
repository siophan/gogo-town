using System;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.Managers.Common;
using UnityEngine;
using R7C_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;

namespace GGT.Recovery.States {
    // Round 7, area logicC: LogicElement_Sit, the small methods (ISIL LogicElement_Sit.txt). Execute (1336 lines) and
    // OnStand (1360 lines, flux / seat placement) are still placeholders.
    public static class R7LogicCSit {
        const string SIT = "Core.GameLogic.Logic.Elements.LogicElement_Sit";

        // m_fluxType = Jump, m_eulerRotation = (0, 0, 180) (0x1848084A8 = 180f).
        [Restores(SIT, ".ctor")]
        public static void Ctor(LogicElement_Sit self) {
            LogicElement_Sit.__f_m_fluxType(self) = LogicElement_Sit.FluxType.Jump;
            LogicElement_Sit.__f_m_eulerRotation(self) = new Vector3(0f, 0f, 180f);
        }

        [Restores(SIT, "get_ElementEditorDescription")]
        public static string get_ElementEditorDescription(LogicElement_Sit self) => LogicElement_Sit.__f_m_enter(self) ? "Sit" : "Stand";

        [Restores(SIT, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_Sit self, T a_owner) where T : ILogicOwner => true;

        [Restores(SIT, "CanTerminateInternal")]
        public static bool CanTerminateInternal<T>(LogicElement_Sit self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner => true;

        // A terminated sit stands the agent up again; with m_checkPartnerBeforeCancel the partner (stand) element does
        // it instead, unless that element already ran.
        [Restores(SIT, "ExecuteOnTerminate")]
        public static void ExecuteOnTerminate<T>(LogicElement_Sit self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner {
            if (!LogicElement_Sit.__f_m_enter(self)) return;
            if (!LogicElement_Sit.__f_m_checkPartnerBeforeCancel(self)) {
                self.OnStand(a_owner);
                return;
            }
            if (!(self.ResolveElement(a_owner, LogicElement_Sit.__f_m_partnerElement(self)) is LogicElement_Sit partner)) return;
            if (a_owner.Source.Group.HasExecuted(a_owner, partner)) return;
            partner.OnStand(a_owner);
        }
    }
}
