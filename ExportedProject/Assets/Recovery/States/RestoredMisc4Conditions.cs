using System;
using System.Collections.Generic;
using Core.Conditions;
using Core.Nesting;
using Core.Utils;
using LCElement = Core.GameLogic.Logic.Conditions.LogicConditionElement;
using LCGroup = Core.GameLogic.Logic.Conditions.LogicConditionGroup;
using LCAgent = Core.GameLogic.Logic.Conditions.LogicConditionElement_Agent;
using LCOwner = Core.GameLogic.Logic.Conditions.LogicConditionElement_Owner;
using CElement = Core.Conditions.LogicConditionElement;
using CBase = Core.Conditions.LogicConditionElement_Base;

namespace GGT.Recovery.States
{
    // Native: LogicConditionElement.txt, LogicConditionElement_Agent/_Owner.txt, LogicConditionGroup.txt,
    // LogicConditionElement_Base.txt (Core.Conditions).
    public static class RestoredMisc4Conditions
    {
        const string Element = "Core.GameLogic.Logic.Conditions.LogicConditionElement";
        const string Group = "Core.GameLogic.Logic.Conditions.LogicConditionGroup";
        const string Agent = "Core.GameLogic.Logic.Conditions.LogicConditionElement_Agent";
        const string Owner = "Core.GameLogic.Logic.Conditions.LogicConditionElement_Owner";
        const string Base = "Core.Conditions.LogicConditionElement_Base";

        // ---------------------------------------------------------------- LogicConditionElement

        [Restores(Element, ".ctor")]
        public static void Element_Ctor(LCElement self) { }

        [Restores(Element, "set_ID")]
        public static void Element_SetID(LCElement self, UID value) => LCElement.__f_m_id(self) = value;

        [Restores(Element, "GetNew")]
        public static ConditionElement Element_GetNew(LCElement self)
        {
            ConditionElement created = self.CreateNew();
            ConditionElement.__f_m_id(created) = LCElement.__f_m_id(self);
            created.Invert = self.Invert;
            created.Operation = (ConditionElement.EOperation)(int)self.Operation;
            if (created is CElement logic)
                logic.Target = self.Target != LCElement.ETarget.Agent ? CBase.EAgentType.Owner : CBase.EAgentType.Agent;
            return created;
        }

        [Restores(Element, "GetTarget")]
        public static int Element_GetTarget(LCElement self, int a_agent, int a_owner)
        {
            if (self.Target == LCElement.ETarget.Agent) return a_agent;
            if (self.Target == LCElement.ETarget.Owner) return a_owner;
            throw new ArgumentOutOfRangeException();
        }

        [Restores(Element, "Evaluate")]
        public static bool Element_Evaluate(LCElement self, int a_agent, int a_owner)
        {
            bool result = self.EvaluateInternal(a_agent, a_owner);
            return self.Invert ? !result : result;
        }

        [Restores(Element, "EvaluateInternal")]
        public static bool Element_EvaluateInternal(LCElement self, int a_agent, int a_owner) =>
            self.EvaluateInternal(self.GetTarget(a_agent, a_owner));

        [Restores(Element, "EvaluateInternal")]
        public static bool Element_EvaluateInternalTarget(LCElement self, int a_target) => false;

        // ---------------------------------------------------------------- _Agent / _Owner

        [Restores(Agent, ".ctor")]
        public static void Agent_Ctor(LCAgent self) { }

        [Restores(Agent, "GetTarget")]
        public static int Agent_GetTarget(LCAgent self, int a_agent, int a_owner) => a_agent;

        [Restores(Owner, ".ctor")]
        public static void Owner_Ctor(LCOwner self) { }

        [Restores(Owner, "GetTarget")]
        public static int Owner_GetTarget(LCOwner self, int a_agent, int a_owner) => a_owner;

        // ---------------------------------------------------------------- LogicConditionGroup

        [Restores(Group, ".ctor")]
        public static void Group_Ctor(LCGroup self) => LCGroup.__f_m_elements(self) = new List<LCElement>();

        [Restores(Group, "IndexOf")]
        public static int Group_IndexOf(LCGroup self, INestedElement a_element)
        {
            if (a_element is LCElement element)
                return LCGroup.__f_m_elements(self).IndexOf(element);
            throw new Exception(string.Format("Invalid Element Type. Got:{0}, expected {1}", a_element.GetType(), typeof(LCElement)));
        }

        [Restores(Group, "CreateNew")]
        public static ConditionElement Group_CreateNew(LCGroup self)
        {
            ConditionGroup group = new ConditionGroup();
            foreach (LCElement element in LCGroup.__f_m_elements(self))
                ConditionGroup.__f_m_elements(group).Add(element.GetNew());
            return group;
        }

        [Restores(Group, "EvaluateInternal")]
        public static bool Group_EvaluateInternal(LCGroup self, int a_agent, int a_owner) =>
            Group_EvaluateElements(a_agent, a_owner, LCGroup.__f_m_elements(self), self.Debug);

        [Restores(Group, "FindEndOfGroup")]
        public static int Group_FindEndOfGroup<T>(int a_index, List<T> a_elements) where T : LCElement
        {
            for (int i = a_index + 1; i < a_elements.Count; i++)
                if (a_elements[i].Operation == LCElement.EOperation.Or)
                    return i - 1;
            return a_elements.Count - 1;
        }

        // Elements between two "Or" markers form an AND group; every member of a group is evaluated (no
        // short-circuit inside the group), the first group that passes returns true. a_debug is unused natively.
        [Restores(Group, "EvaluateElements")]
        public static bool Group_EvaluateElements<T>(int a_agent, int a_owner, List<T> a_elements, bool a_debug) where T : LCElement
        {
            if (a_elements == null || a_elements.Count == 0) return true;
            if (a_elements.Count == 1)
            {
                T only = a_elements[0];
                bool single = only.EvaluateInternal(a_agent, a_owner);
                return only.Invert ? !single : single;
            }
            for (int index = 0; index < a_elements.Count; index++)
            {
                int end = Group_FindEndOfGroup(index, a_elements);
                bool result = true;
                for (; index <= end; index++)
                {
                    T element = a_elements[index];
                    bool value = element.EvaluateInternal(a_agent, a_owner);
                    if (element.Invert) value = !value;
                    result &= value;
                }
                index = end;
                if (result) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- Core.Conditions.LogicConditionElement_Base

        [Restores(Base, ".ctor")]
        public static void Base_Ctor(CBase self) { }

        [Restores(Base, "GetTarget")]
        public static int Base_GetTarget(CBase self, ConditionElement.StateData a_owner)
        {
            switch (self.TargetAgent)
            {
                case CBase.EAgentType.PrimaryPlayer: return 1;
                case CBase.EAgentType.Agent: return a_owner.Agent;
                case CBase.EAgentType.Owner: return a_owner.Owner;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(Base, "EvaluateInternal")]
        public static bool Base_EvaluateInternal(CBase self, ConditionElement.StateData a_stateData) =>
            self.EvaluateInternal(self.GetTarget(a_stateData), a_stateData);
    }
}
