using System;
using System.Collections.Generic;
using Core.Common.UIDValidation;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Logic.Interfaces;
using Core.Managers.Common;
using Core.Utils;
using UnityEngine;
using R7C_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;

namespace GGT.Recovery.States {
    // Round 7, area logicC: LogicElement_PushPop (abstract push element base) and LogicElement_PopElement (the element
    // that pops a push element by its UID) (ISIL LogicElement_PushPop.txt, LogicElement_PopElement.txt). Most bodies
    // are fully shared generic code: the calls through the rgctx are ExecutePopInternal<T>, ExecuteOnTerminatePopInternal<T>,
    // ResolveElement<T> and the IPushPopElement generic interface methods.
    // LogicElement_PushPop.ExecutePopInternal is abstract (no native body).
    public static class R7LogicCPushPop {
        const string PP = "Core.GameLogic.Logic.Elements.LogicElement_PushPop";
        const string POP = "Core.GameLogic.Logic.Elements.LogicElement_PopElement";

        // ---------------------------------------------------------------- LogicElement_PushPop

        [Restores(PP, ".ctor")]
        public static void PushPop_Ctor(LogicElement_PushPop self) { }

        [Restores(PP, "get_PushPopElementDescription")]
        public static string PushPop_get_PushPopElementDescription(LogicElement_PushPop self) =>
            string.Format("{0} {1} ({2})", self.ElementEditorTitle, self.ElementEditorDescription, LogicElementBase.__f_m_id(self));

        [Restores(PP, "ExecutePop")]
        public static bool PushPop_ExecutePop<T>(LogicElement_PushPop self, T a_owner, out bool a_success) where T : ILogicOwner =>
            self.ExecutePopInternal(a_owner, out a_success);

        [Restores(PP, "ExecuteOnTerminatePop")]
        public static void PushPop_ExecuteOnTerminatePop<T>(LogicElement_PushPop self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner {
            if (a_state == R7C_ExecState.None) return;
            self.ExecuteOnTerminatePopInternal(a_owner, a_state);
        }

        // Default: undo the push by running the pop.
        [Restores(PP, "ExecuteOnTerminatePopInternal")]
        public static void PushPop_ExecuteOnTerminatePopInternal<T>(LogicElement_PushPop self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner {
            self.ExecutePopInternal(a_owner, out bool _);
        }

        // ---------------------------------------------------------------- LogicElement_PopElement

        [Restores(POP, ".ctor")]
        public static void Pop_Ctor(LogicElement_PopElement self) { }

        [Restores(POP, "CanExecute")]
        public static bool Pop_CanExecute<T>(LogicElement_PopElement self, T a_owner) where T : ILogicOwner {
            if (!LogicElement_PopElement.__f_m_popElementId(self).IsValid()) return false;
            return self.ResolveElement(a_owner) != null;
        }

        [Restores(POP, "CanTerminateInternal")]
        public static bool Pop_CanTerminateInternal<T>(LogicElement_PopElement self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner => true;

        // The push element of the owner's logic group whose UID is m_popElementId.
        [Restores(POP, "ResolveElement")]
        public static IPushPopElement Pop_ResolveElement<T>(LogicElement_PopElement self, T a_owner) where T : ILogicOwner {
            foreach (ILogicElement element in a_owner.Source.Group.AllElements) {
                if (((IUIDSource)element).ID == LogicElement_PopElement.__f_m_popElementId(self) && element is IPushPopElement pushPop) {
                    return pushPop;
                }
            }
            return null;
        }

        [Restores(POP, "Execute")]
        public static bool Pop_Execute<T>(LogicElement_PopElement self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            IPushPopElement pushPop = self.ResolveElement(a_owner);
            if (pushPop == null) {
                a_success = false;
                return true;
            }
            return pushPop.ExecutePop(a_owner, out a_success);
        }

        // The group is terminating this pop element before it ran: if its push element already ran (or is the one
        // running) the push is undone through ExecuteOnTerminatePop.
        [Restores(POP, "ExecuteOnTerminate_ExecutionStateNone")]
        public static void Pop_ExecuteOnTerminate_ExecutionStateNone<T>(LogicElement_PopElement self, T a_owner, LogicElementGroup a_group,
            int a_currentActiveIndex) where T : ILogicOwner {
            IPushPopElement pushPop = self.ResolveElement(a_owner);
            if (pushPop == null) return;
            int index = a_group.GetElementIndexWithGUID(((IUIDSource)pushPop).ID);
            if (index > a_currentActiveIndex) return;
            R7C_ExecState state = index == a_currentActiveIndex ? R7C_ExecState.Executing : R7C_ExecState.AlreadyExecuted;
            pushPop.ExecuteOnTerminatePop(a_owner, state);
        }
    }
}
