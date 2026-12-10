using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions.Scheduling.Components;
using Core.Actors.Modules;
using Core.GameEvents;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Managers;
using Core.Managers.Common;
using UnityEngine;
using M_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using M_StateC = Core.Actors.Modules.ActorStateModule.Component;
using M_RemoteC = Core.Actors.Modules.RemoteLogicModule.Component;

namespace GGT.Recovery.States {
    // Small logic elements of LogicElement_[T-Z]* (ISIL LogicElement_<name>.txt): actor state toggles, game event
    // triggers, starting sub logic on other actors, the work resource lookup.
    //
    // approx (whole file): where native reads a component collection through a module-level static getter
    // (ActorStateModule.Components, ...) the component's own static `Components` field is used: the getters return
    // that same object. The bodies read are the LogicComponent instantiations (Owner +44, Agent +48, Blackboard +32),
    // except TriggerLogic / TriggerLogicRemote whose only bodies are the fully shared ones (calls on the owner go
    // through constrained-call rgctx slots; each reading is marked).
    public static class R7LogicDMisc {
        const string TAS = "Core.GameLogic.Logic.Elements.LogicElement_ToggleActorState";
        const string TTS = "Core.GameLogic.Logic.Elements.LogicElement_TransitionToState";
        const string TE = "Core.GameLogic.Logic.Elements.LogicElement_TriggerEvent";
        const string TL = "Core.GameLogic.Logic.Elements.LogicElement_TriggerLogic";
        const string TLR = "Core.GameLogic.Logic.Elements.LogicElement_TriggerLogicRemote";
        const string TGWR = "Core.GameLogic.Logic.Elements.LogicElement_TryGetWorkResource";

        // ================================================================ LogicElement_ToggleActorState

        [Restores(TAS, ".ctor")]
        public static void ToggleState_Ctor(LogicElement_ToggleActorState self) { }

        [Restores(TAS, "CanExecute")]
        public static bool ToggleState_CanExecute<T>(LogicElement_ToggleActorState self, T a_owner) where T : ILogicOwner => true;

        [Restores(TAS, "CanTerminateInternal")]
        public static bool ToggleState_CanTerminateInternal<T>(LogicElement_ToggleActorState self, T a_owner, M_ExecState a_state)
            where T : ILogicOwner => true;

        // Flips m_state on the owner.
        [Restores(TAS, "Execute")]
        public static bool ToggleState_Execute<T>(LogicElement_ToggleActorState self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (M_StateC.Components.TryGet(a_owner.Owner, out M_StateC state)) {
                ActorStateModule.EState value = LogicElement_ToggleActorState.__f_m_state(self);
                if (state.States.Contains(value)) state.States.Remove(value);
                else state.States.Add(value);
                M_StateC.Components.Commit(state, true);
            }
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_TransitionToState

        [Restores(TTS, ".ctor")]
        public static void ToState_Ctor(LogicElement_TransitionToState self) { }

        [Restores(TTS, "CanExecute")]
        public static bool ToState_CanExecute<T>(LogicElement_TransitionToState self, T a_owner) where T : ILogicOwner => true;

        [Restores(TTS, "CanTerminateInternal")]
        public static bool ToState_CanTerminateInternal<T>(LogicElement_TransitionToState self, T a_owner, M_ExecState a_state)
            where T : ILogicOwner => true;

        // Sets (m_setState) or clears m_state on the agent.
        [Restores(TTS, "Execute")]
        public static bool ToState_Execute<T>(LogicElement_TransitionToState self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (M_StateC.Components.TryGet(a_owner.Agent, out M_StateC state)) {
                ActorStateModule.EState value = LogicElement_TransitionToState.__f_m_state(self);
                if (LogicElement_TransitionToState.__f_m_setState(self)) state.States.Add(value);
                else state.States.Remove(value);
                M_StateC.Components.Commit(state, true);
            }
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_TriggerEvent

        [Restores(TE, ".ctor")]
        public static void TriggerEvent_Ctor(LogicElement_TriggerEvent self) { }

        [Restores(TE, "CanExecute")]
        public static bool TriggerEvent_CanExecute<T>(LogicElement_TriggerEvent self, T a_owner) where T : ILogicOwner => true;

        [Restores(TE, "Execute")]
        public static bool TriggerEvent_Execute<T>(LogicElement_TriggerEvent self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            LogicElement_TriggerEvent.__f_m_gameEvent(self).Trigger(a_owner);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_TriggerLogic

        [Restores(TL, ".ctor")]
        public static void TriggerLogic_Ctor(LogicElement_TriggerLogic self) {
            self.TargetActorOwnerType = ILogicOwner.LogicAgentType.Agent;
            self.TargetActorAgentType = ILogicOwner.LogicAgentType.Agent;
            LogicElement_TriggerLogic.__f_m_customTarget(self) = new VariableActor.Ref();
        }

        // approx: the owner call is a constrained interface call through the rgctx taking TargetActorAgentType and
        // returning int; read as ILogicOwner.GetLogicAgent.
        // A custom target (when it resolves to an actor) replaces the agent.
        [Restores(TL, "GetAgent")]
        public static int TriggerLogic_GetAgent<T>(LogicElement_TriggerLogic self, T a_owner) where T : ILogicOwner {
            int agent = a_owner.GetLogicAgent(self.TargetActorAgentType);
            int custom = LogicElement_TriggerLogic.__f_m_customTarget(self).GetValue(a_owner);
            if (custom > 0) return custom;
            return agent;
        }

        // approx: constrained interface call as in GetAgent, with TargetActorOwnerType.
        [Restores(TL, "GetOwner")]
        public static int TriggerLogic_GetOwner<T>(LogicElement_TriggerLogic self, T a_owner) where T : ILogicOwner =>
            a_owner.GetLogicAgent(self.TargetActorOwnerType);

        [Restores(TL, "GetVariableGroup")]
        public static LogicGroup.VariableGroup TriggerLogic_GetVariableGroup<T>(LogicElement_TriggerLogic self, T a_owner) where T : ILogicOwner {
            VariableGroupSO group = LogicElement_TriggerLogic.__f_m_group(self);
            if (group == null) return null;
            return group.VariableGroup;
        }

        // ================================================================ LogicElement_TriggerLogicRemote

        [Restores(TLR, ".ctor")]
        public static void Remote_Ctor(LogicElement_TriggerLogicRemote self) { }

        // The owner has a remote logic target that still exists; then the LogicElement_Logic checks (base call).
        [Restores(TLR, "CanExecute")]
        public static bool Remote_CanExecute<T>(LogicElement_TriggerLogicRemote self, T a_owner) where T : ILogicOwner {
            if (!M_RemoteC.Components.TryGet(a_owner.Owner, out M_RemoteC remote)) return false;
            if (!SingletonManager<ActorManager>.Instance.HasActor(remote.Target, true)) return false;
            return RestoredHaulCollectElements.Logic_CanExecute(self, a_owner); // base.CanExecute (LogicElement_Logic)
        }

        // approx: the owner id is a parameterless constrained interface call through the rgctx; read as
        // ILogicOwner.Owner. The remote logic runs on the owner's RemoteLogicModule target (-1 without one).
        [Restores(TLR, "GetOwner")]
        public static int Remote_GetOwner<T>(LogicElement_TriggerLogicRemote self, T a_owner) where T : ILogicOwner {
            int owner = a_owner.Owner;
            if (M_RemoteC.Components.TryGet(owner, out M_RemoteC remote)) return remote.Target;
            return -1;
        }

        // approx: parameterless constrained interface call through the rgctx; read as ILogicOwner.Agent.
        [Restores(TLR, "GetAgent")]
        public static int Remote_GetAgent<T>(LogicElement_TriggerLogicRemote self, T a_owner) where T : ILogicOwner => a_owner.Agent;

        // approx: owner read as in GetOwner. The logic of the owner's RemoteLogicModule.
        [Restores(TLR, "GetVariableGroup")]
        public static LogicGroup.VariableGroup Remote_GetVariableGroup<T>(LogicElement_TriggerLogicRemote self, T a_owner) where T : ILogicOwner {
            int owner = a_owner.Owner;
            if (!M_RemoteC.Components.TryGet(owner, out M_RemoteC remote)) return null;
            return remote.Source.Logic.VariableGroup;
        }

        // ================================================================ LogicElement_TryGetWorkResource

        [Restores(TGWR, ".ctor")]
        public static void WorkResource_Ctor(LogicElement_TryGetWorkResource self) {
            LogicElement_TryGetWorkResource.__f_m_resource(self) = new VariableActorType.Ref();
        }

        // The item the agent's industry work targets is written to m_resource.
        [Restores(TGWR, "TrySetup")]
        public static bool WorkResource_TrySetup<T>(LogicElement_TryGetWorkResource self, T a_owner) where T : ILogicOwner {
            if (IndustryWorkComponent.Components.TryGet(a_owner.Agent, out IndustryWorkComponent work) && work.TargetItem != null) {
                // inlined Blackboard.Instance.SetValue(VariableRef<T>, T)
                a_owner.Blackboard.SetValue<ActorType>(VariableRef.__f_m_guid(LogicElement_TryGetWorkResource.__f_m_resource(self)), work.TargetItem);
            }
            return true;
        }

        [Restores(TGWR, "CanExecute")]
        public static bool WorkResource_CanExecute<T>(LogicElement_TryGetWorkResource self, T a_owner) where T : ILogicOwner => true;

        [Restores(TGWR, "Execute")]
        public static bool WorkResource_Execute<T>(LogicElement_TryGetWorkResource self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = true;
            return true;
        }
    }
}
