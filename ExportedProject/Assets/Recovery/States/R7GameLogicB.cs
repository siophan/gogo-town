using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Common;
using Core.GameLogic;
using Core.GameLogic.Attributes;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Serialization;

namespace GGT.Recovery.States {
    // Core.GameLogic core types (round 7, gamelogicB): ILogicOwner default methods, LogicGroup.IsExposed, variable path
    // resolution (VariablePath / ExposedValue / ExposedComponent / VariableActor.Exposed), VariableRef<T>.GetValueFromModule,
    // attribute constructors and the trivial constructors of the logic data types.
    public static class R7GameLogicB {
        const string ILO = "Core.GameLogic.ILogicOwner";
        const string LG = "Core.GameLogic.LogicGroup";
        const string VP = "Core.GameLogic.Variables.VariablePath";
        const string VR1 = "Core.GameLogic.Variables.VariableRef`1";
        const string EVAL = "Core.GameLogic.Variables.ExposedValue`1";
        const string ECOMP = "Core.GameLogic.Variables.ExposedComponent`1";
        const string VACTE = "Core.GameLogic.Variables.Types.VariableActor/Exposed";

        // ---- ILogicOwner default interface methods (interface slots: 5 GetLogicAgent, 6 Owner, 7 Parent, 8 Agent) ----

        [Restores(ILO, "TryGetLogicAgent")]
        public static bool ILogicOwner_TryGetLogicAgent(ILogicOwner self, ILogicOwner.LogicAgentType a_logicAgentType, out int a_id) {
            a_id = self.GetLogicAgent(a_logicAgentType);
            return a_id > 0;
        }

        [Restores(ILO, "GetLogicAgent")]
        public static int ILogicOwner_GetLogicAgent(ILogicOwner self, ILogicOwner.LogicAgentType logicAgentType) {
            switch (logicAgentType) {
                case ILogicOwner.LogicAgentType.Agent: return self.Agent;
                case ILogicOwner.LogicAgentType.Owner: return self.Owner;
                case ILogicOwner.LogicAgentType.Parent: return self.Parent;
                default: return 0; // None included
            }
        }

        // ---- LogicGroup ----

        // True when any element of the group exposes a variable reference with the variable's guid.
        [Restores(LG, "IsExposed")]
        public static bool LogicGroup_IsExposed(LogicGroup self, Variable a_variable) {
            foreach (ILogicElement element in self.AllElements) {
                if (element is IVariableSource source) {
                    foreach (VariableRef variableRef in source.ExposedVariables) {
                        if (VariableRef.__f_m_guid(variableRef) == Variable.__f_m_guid(a_variable)) return true;
                    }
                }
            }
            return false;
        }

        // ---- VariablePath ----

        // Native rgctx entries: This and Owner use the same getter entry (Owner), Parent -> Parent, Agent -> Agent.
        [Restores(VP, "GetLogicAgent")]
        public static int VariablePath_GetLogicAgent<TOwner>(ref VariablePath self, TOwner a_logicOwner) where TOwner : ILogicOwner {
            switch (self.PathType) {
                case VariablePath.EPath.This: return a_logicOwner.Owner;
                case VariablePath.EPath.Parent: return a_logicOwner.Parent;
                case VariablePath.EPath.Agent: return a_logicOwner.Agent;
                case VariablePath.EPath.Owner: return a_logicOwner.Owner;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(VP, "ResolveCommand")]
        public static T VariablePath_ResolveCommand<T, TOwner>(ref VariablePath self, TOwner a_logicOwner, T a_default) where TOwner : ILogicOwner {
            int agent = self.GetLogicAgent(a_logicOwner);
            return ActorLogicAgentHelper.ResolveCommand(self, agent, a_default);
        }

        [Restores(VP, "TryResolveComponent")]
        public static bool VariablePath_TryResolveComponent<TComponent, TOwner>(ref VariablePath self, TOwner a_logicOwner,
            out TComponent a_component, out int a_actor) where TComponent : IActorComponent, new() where TOwner : ILogicOwner {
            int agent = self.GetLogicAgent(a_logicOwner);
            return ActorLogicAgentHelper.TryResolveComponent(self, agent, out a_component, out a_actor);
        }

        // ---- Exposed variables resolved through their path ----

        [Restores(EVAL, "ResolvePath")]
        public static T ExposedValue_ResolvePath<T, TOwner>(ExposedValue<T> self, TOwner a_logicOwner) where TOwner : ILogicOwner {
            T value = self.Value;
            return ExposedVariable.__f_m_path(self).ResolveCommand(a_logicOwner, value);
        }

        [Restores(ECOMP, "ResolvePath")]
        public static ActorComponentGroup<TComponent> ExposedComponent_ResolvePath<TComponent, TOwner>(ExposedComponent<TComponent> self,
            TOwner a_logicOwner) where TComponent : IActorComponent, new() where TOwner : ILogicOwner {
            if (!ExposedVariable.__f_m_path(self).TryResolveComponent(a_logicOwner, out TComponent component, out int actor)) return null;
            return new ActorComponentGroup<TComponent> { Actor = actor, Component = component };
        }

        // The component type of the shared TryResolveComponent call is a 72-byte struct = ActorComponent (any actor).
        [Restores(VACTE, "ResolvePath")]
        public static int VariableActorExposed_ResolvePath<TOwner>(VariableActor.Exposed self, TOwner a_logicOwner) where TOwner : ILogicOwner {
            if (ExposedVariable.__f_m_path(self).TryResolveComponent(a_logicOwner, out ActorComponent _, out int actor)) return actor;
            return 0;
        }

        // ---- VariableRef<T> ----

        [Restores(VR1, "GetValueFromModule")]
        public static T VariableRef_GetValueFromModule<T>(VariableRef<T> self, int a_actorId) {
            BlackboardComponent blackboardC = BlackboardComponent.Components.Get(a_actorId);
            return blackboardC.Blackboard.GetOrDefault(VariableRef.__f_m_guid(self), VariableRef<T>.__f_m_value(self));
        }

        // ---- attributes ----

        [Restores("Core.GameLogic.Attributes.BlackboardOnlyAttribute", ".ctor")]
        public static void BlackboardOnlyAttribute_Ctor(BlackboardOnlyAttribute self, bool a_hiddenOnly) =>
            BlackboardOnlyAttribute.__bf_HiddenOnly(self) = a_hiddenOnly;

        [Restores("Core.GameLogic.Attributes.BlackboardOnlyAttribute", ".ctor")]
        public static void BlackboardOnlyAttribute_Ctor(BlackboardOnlyAttribute self) { }

        [Restores("Core.GameLogic.Attributes.StoryBlackboardOnlyAttribute", ".ctor")]
        public static void StoryBlackboardOnlyAttribute_Ctor(StoryBlackboardOnlyAttribute self, bool a_hiddenOnly) =>
            StoryBlackboardOnlyAttribute.__bf_HiddenOnly(self) = a_hiddenOnly;

        [Restores("Core.GameLogic.Attributes.StoryBlackboardOnlyAttribute", ".ctor")]
        public static void StoryBlackboardOnlyAttribute_Ctor(StoryBlackboardOnlyAttribute self) { }

        // The PropertyAttribute base fields are cleared by the (real Unity) base constructor.
        [Restores("Core.GameLogic.Attributes.LogicElementRefAttribute", ".ctor")]
        public static void LogicElementRefAttribute_Ctor(LogicElementRefAttribute self) { }

        [Restores("Core.GameLogic.Attributes.LogicElementRefAttribute", ".ctor")]
        public static void LogicElementRefAttribute_Ctor(LogicElementRefAttribute self, Type a_type) => self.OptionalType = a_type;

        [Restores("Core.GameLogic.Attributes.ComponentSourceAttribute", ".ctor")]
        public static void ComponentSourceAttribute_Ctor(ComponentSourceAttribute self, Type[] a_types) => self.Types = a_types;

        [Restores("Core.GameLogic.Attributes.LogicVariableAttribute", ".ctor")]
        public static void LogicVariableAttribute_Ctor(LogicVariableAttribute self, Type a_componentType, Type a_outputType) {
            self.m_componentType = a_componentType;
            self.m_outputType = a_outputType;
        }

        [Restores("Core.GameLogic.Attributes.VariableSourceAttribute", ".ctor")]
        public static void VariableSourceAttribute_Ctor(VariableSourceAttribute self) { }

        // ---- constructors that natively only call the base constructor (no field initialisers) ----

        [Restores("Core.GameLogic.Blackboard", ".ctor")]
        public static void Blackboard_Ctor(Blackboard self) { }

        [Restores("Core.GameLogic.LogicGroup/VariableGroup", ".ctor")]
        public static void VariableGroup_Ctor(LogicGroup.VariableGroup self) { }

        [Restores("Core.GameLogic.VariableGroupSO", ".ctor")]
        public static void VariableGroupSO_Ctor(VariableGroupSO self) { }

        // Native override is empty (does not call the base implementation).
        [Restores("Core.GameLogic.VariableGroupSO", "OnBeforeSerializeInternal")]
        public static void VariableGroupSO_OnBeforeSerializeInternal(VariableGroupSO self, bool a_isNewOrDupe) { }

        [Restores("Core.GameLogic.InteractionDefinition", ".ctor")]
        public static void InteractionDefinition_Ctor(InteractionDefinition self) { }

        [Restores("Core.GameLogic.TestExposed", ".ctor")]
        public static void TestExposed_Ctor(TestExposed self) { }

        [Restores("Core.GameLogic.Variables.ExposedVariables", ".ctor")]
        public static void ExposedVariables_Ctor(ExposedVariables self) { }

        [Restores("Core.GameLogic.Variables.ExposedVariable", ".ctor")]
        public static void ExposedVariable_Ctor(ExposedVariable self) { }

        [Restores("Core.GameLogic.Variables.ExposedVariable`1", ".ctor")]
        public static void ExposedVariableT_Ctor<T>(ExposedVariable<T> self) { }

        [Restores(EVAL, ".ctor")]
        public static void ExposedValue_Ctor<T>(ExposedValue<T> self) { }

        [Restores(ECOMP, ".ctor")]
        public static void ExposedComponent_Ctor<TComponent>(ExposedComponent<TComponent> self) where TComponent : IActorComponent, new() { }

        [Restores("Core.GameLogic.Variables.ExposedActor", ".ctor")]
        public static void ExposedActor_Ctor(ExposedActor self) { }

        [Restores("Core.GameLogic.Variables.VariableRef", ".ctor")]
        public static void VariableRef_Ctor(VariableRef self) { }

        [Restores("Core.GameLogic.Variables.Variable`1", ".ctor")]
        public static void VariableT_Ctor<T>(Variable<T> self) { }

        [Restores("Core.GameLogic.Variables.Types.ActorComponentGroup`1", ".ctor")]
        public static void ActorComponentGroup_Ctor<T>(ActorComponentGroup<T> self) where T : IActorComponent, new() { }

        [Restores("Core.GameLogic.Variables.Types.VariableSO`1", ".ctor")]
        public static void VariableSO_Ctor<TSO>(VariableSO<TSO> self) where TSO : ScriptableObjectWithGUID { }

        [Restores("Core.GameLogic.Variables.Types.VariableActorComponent`2", ".ctor")]
        public static void VariableActorComponent2_Ctor<TComponent, TData>(VariableActorComponent<TComponent, TData> self)
            where TComponent : IActorComponent, new() where TData : ActorComponentGroup<TComponent> { }

        // Base virtuals, empty natively.
        [Restores("Core.GameLogic.Variables.VariableInstance`1", "Serialize")]
        public static void VariableInstanceT_Serialize<T>(VariableInstance<T> self, Serializer a_serializer) { }

        [Restores("Core.GameLogic.Variables.VariableInstance`1", "SerializeChild")]
        public static void VariableInstanceT_SerializeChild<T>(VariableInstance<T> self, Serializer a_serializer) { }
    }
}
