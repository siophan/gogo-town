using System;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Debugging;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables.Types;
using Core.Managers.Common;
using Core.Utils;
using UnityEngine;
using R7C_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using R7C_SAM = Core.GameLogic.Logic.Elements.LogicElement_SetActionMap;

namespace GGT.Recovery.States {
    // Round 7, area logicC: LogicElement_SetActionMap (ISIL LogicElement_SetActionMap.txt). The generic bodies read are
    // the LogicComponent instantiations (Owner +44, Source +8).
    // approx (whole file): module-level static `Components` getters (ActionMapModule.Components,
    // ActionMapProviderModule.Components) are replaced by the component's own static field.
    public static class R7LogicCActionMap {
        const string SAM = "Core.GameLogic.Logic.Elements.LogicElement_SetActionMap";

        [Restores(SAM, ".ctor")]
        public static void Ctor(R7C_SAM self) {
            R7C_SAM.__f_m_targetActorRef(self) = new VariableActor.Ref();
            self.TargetActorType = ILogicOwner.LogicAgentType.Agent;
        }

        [Restores(SAM, "get_ElementEditorDescription")]
        public static string get_ElementEditorDescription(R7C_SAM self) {
            if (R7C_SAM.__f_m_source(self) == R7C_SAM.ESource.FromProvider) {
                return string.Format("{0} <b>from provider</b>", R7C_SAM.__f_m_mode(self));
            }
            ActionMap map = R7C_SAM.__f_m_customMap(self);
            string name = map ? R7C_SAM.__f_m_customMap(self).name : "Empty Map";
            return string.Format("{0} <b>{1}</b>", R7C_SAM.__f_m_mode(self), name);
        }

        [Restores(SAM, "CanExecute")]
        public static bool CanExecute<T>(R7C_SAM self, T a_owner) where T : ILogicOwner => true;

        [Restores(SAM, "CanTerminateInternal")]
        public static bool CanTerminateInternal<T>(R7C_SAM self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner => true;

        // A push that already ran is undone on termination by its paired pop element (m_popElement), unless that
        // pop already executed itself.
        [Restores(SAM, "ExecuteOnTerminate")]
        public static void ExecuteOnTerminate<T>(R7C_SAM self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner {
            if (a_state != R7C_ExecState.AlreadyExecuted) return;
            if (R7C_SAM.__f_m_mode(self) == R7C_SAM.EMode.Pop) return;
            if (R7C_SAM.__f_m_popElement(self) == UID.Invalid) return;
            if (!(self.ResolveElement(a_owner, R7C_SAM.__f_m_popElement(self)) is R7C_SAM pop)) return;
            if (R7C_SAM.__f_m_mode(pop) != R7C_SAM.EMode.Pop) return;
            if (a_owner.Source.Group.HasExecuted(a_owner, pop)) return;
            int target = pop.GetTargetActor(a_owner);
            if (!ActionMapModule.Component.Components.TryGet(target, out ActionMapModule.Component mapC)) return;
            pop.DoPop(a_owner, ref mapC);
            mapC.Commit(true);
        }

        [Restores(SAM, "GetTargetActor")]
        public static int GetTargetActor<T>(R7C_SAM self, T a_owner) where T : ILogicOwner {
            int target = R7C_SAM.__f_m_targetActorRef(self).GetValue(a_owner);
            if (target > 0) return target;
            return ((ILogicOwner)a_owner).GetLogicAgent(self.TargetActorType);
        }

        // Pushes the custom (or owner-provided) action map onto the target, or pops it.
        [Restores(SAM, "Execute")]
        public static bool Execute<T>(R7C_SAM self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            a_success = true;
            int target = self.GetTargetActor(a_owner);
            if (!ActionMapModule.Component.Components.TryGet(target, out ActionMapModule.Component mapC)) return true;
            switch (R7C_SAM.__f_m_mode(self)) {
                case R7C_SAM.EMode.Push:
                    switch (R7C_SAM.__f_m_source(self)) {
                        case R7C_SAM.ESource.Custom:
                            mapC.PushMap(R7C_SAM.__f_m_customMap(self), a_owner.Owner, true);
                            break;
                        case R7C_SAM.ESource.FromProvider:
                            if (ActionMapProviderModule.Component.Components.TryGet(a_owner.Owner, out ActionMapProviderModule.Component providerC)) {
                                mapC.PushMap(providerC.Source.ActionMap, a_owner.Owner, true);
                            } else {
                                Log.Error((object)string.Format("Unable to find ActionMapProvider {0}", a_owner.Owner), (UnityEngine.Object)null);
                            }
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                    break;
                case R7C_SAM.EMode.Pop:
                    self.DoPop(a_owner, ref mapC);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            ActionMapModule.Component.Components.Commit(mapC, true);
            a_success = true;
            return true;
        }

        [Restores(SAM, "DoPop")]
        public static void DoPop<T>(R7C_SAM self, T a_owner, ref ActionMapModule.Component a_agentMap) where T : ILogicOwner {
            switch (R7C_SAM.__f_m_source(self)) {
                case R7C_SAM.ESource.Custom:
                    a_agentMap.PopMap(R7C_SAM.__f_m_customMap(self));
                    return;
                case R7C_SAM.ESource.FromProvider:
                    if (!ActionMapProviderModule.Component.Components.TryGet(a_owner.Owner, out ActionMapProviderModule.Component providerC)) {
                        Log.Error((object)string.Format("Unable to find ActionMapProvider {0}", a_owner.Owner), (UnityEngine.Object)null);
                        return;
                    }
                    a_agentMap.PopMap(providerC.Source.ActionMap);
                    return;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}
