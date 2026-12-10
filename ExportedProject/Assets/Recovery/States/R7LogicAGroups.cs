using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Common.UIDValidation;
using Core.Data;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Logic.Elements.Groups;
using Core.Managers;
using Core.Managers.Common;
using Core.Nesting;
using Core.Stats;
using Core.Utils;
using UnityEngine;
using R7G_GroupState = Core.GameLogic.Logic.Elements.LogicElementGroup.StateData;
using R7G_Phase = Core.GameLogic.Logic.Elements.LogicElementGroup.StateData.EPhase;
using R7G_ParState = Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Parallel.StateData;

namespace GGT.Recovery.States {
    // Pass 7 (logicA): the parts of the logic-element framework every NPC logic tree runs through that were still
    // placeholders: LogicElementBase.ResolveElement, the INestedElementGroup list API of LogicElementGroup,
    // LogicElementGroup_Parallel (runs all children at once until each one finished successfully),
    // LogicElementGroup_ForTime.DoEnd (restarts the group while its time is not used up), the Conditional / While
    // condition names and LogicElementGroup_Interact's tool / patience helpers.
    //
    // approx (whole file): the element methods are generic over the logic owner (LogicComponent or StageGroupLogicOwner);
    // calls on the owner and on other generic methods go through rgctx slots in the shared native body. They are read
    // as the ILogicOwner member / the element virtual with the matching shape and marked where it matters.
    // approx (whole file): where native reads a component collection through a module-level static getter
    // (ToolModule / ToolInteractorModule `Components`) the component's own static `Components` field is used: the
    // getters return that same object.
    public static class R7LogicAGroups {
        const string LEB = "Core.GameLogic.Logic.Elements.LogicElementBase";
        const string LEB1 = "Core.GameLogic.Logic.Elements.LogicElementBase`1";
        const string LEG = "Core.GameLogic.Logic.Elements.LogicElementGroup";
        const string COLL = "Core.GameLogic.Logic.Elements.LogicCollection";
        const string PAR = "Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Parallel";
        const string COND = "Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Conditional";
        const string WHILE = "Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_While";
        const string FORT = "Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_ForTime";
        const string INTER = "Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Interact";

        static Exception InvalidElementType(INestedElement a_element) =>
            new Exception(string.Format("Invalid Element Type. Got:{0}, expected {1}", ((IUIDSource)a_element).GetUniqueType(), typeof(LogicElementBase)));

        // ================================================================ LogicElementBase

        // The element of the owner's logic group whose ID matches (only LogicElementBase entries count).
        [Restores(LEB, "ResolveElement")]
        public static LogicElementBase LogicElementBase_ResolveElement<T>(LogicElementBase self, T a_owner, UID a_elementId) where T : ILogicOwner {
            foreach (ILogicElement element in a_owner.Source.Group.AllElements) {
                if (((IUIDSource)element).ID == a_elementId && element is LogicElementBase result) return result;
            }
            return null;
        }

        [Restores(LEB1, ".ctor")]
        public static void LogicElementBase1_Ctor<T>(LogicElementBase<T> self) where T : struct, ILogicStateData { }

        [Restores(COLL, ".ctor")]
        public static void LogicCollection_Ctor(LogicCollection self) { }

        // ================================================================ LogicElementGroup (INestedElementGroup list API)

        [Restores(LEG, "GetElementAtIndex")]
        public static INestedElement LogicElementGroup_GetElementAtIndex(LogicElementGroup self, int a_index) => LogicElementGroup.__f_m_elements(self)[a_index];

        // Searches the group itself and every descendant (AllElements) for the ID.
        [Restores(LEG, "GetElementWithUID")]
        public static ILogicElement LogicElementGroup_GetElementWithUID(LogicElementGroup self, UID a_uid) {
            foreach (ILogicElement element in self.AllElements) {
                if (((IUIDSource)element).ID == a_uid) return element;
            }
            return null;
        }

        [Restores(LEG, "Add")]
        public static void LogicElementGroup_Add(LogicElementGroup self, INestedElement a_element) {
            if (a_element is LogicElementBase element) {
                LogicElementGroup.__f_m_elements(self).Add(element);
                return;
            }
            throw InvalidElementType(a_element);
        }

        [Restores(LEG, "Remove")]
        public static void LogicElementGroup_Remove(LogicElementGroup self, INestedElement a_element) {
            if (a_element is LogicElementBase element) {
                LogicElementGroup.__f_m_elements(self).Remove(element);
                return;
            }
            throw InvalidElementType(a_element);
        }

        [Restores(LEG, "RemoveAt")]
        public static void LogicElementGroup_RemoveAt(LogicElementGroup self, int a_index) => LogicElementGroup.__f_m_elements(self).RemoveAt(a_index);

        [Restores(LEG, "IndexOf")]
        public static int LogicElementGroup_IndexOf(LogicElementGroup self, INestedElement a_element) {
            if (a_element is LogicElementBase element) return LogicElementGroup.__f_m_elements(self).IndexOf(element);
            throw InvalidElementType(a_element);
        }

        [Restores(LEG, "Swap")]
        public static void LogicElementGroup_Swap(LogicElementGroup self, int a_indexA, int a_indexB) {
            List<LogicElementBase> elements = LogicElementGroup.__f_m_elements(self);
            LogicElementBase b = elements[a_indexB];
            LogicElementBase a = elements[a_indexA];
            elements[a_indexA] = b;
            elements[a_indexB] = a;
        }

        // ================================================================ LogicElementGroup_Parallel

        [Restores(PAR, ".ctor")]
        public static void Parallel_Ctor(LogicElementGroup_Parallel self) {
            LogicElementGroup_Parallel.__f_m_elements(self) = new List<LogicElementBase>();
        }

        // Compiler-generated iterator <get_AllElements>d__9 in native: the group, then every child's AllElements.
        // approx: C# iterator
        [Restores(PAR, "get_AllElements")]
        public static IEnumerable<ILogicElement> Parallel_get_AllElements(LogicElementGroup_Parallel self) {
            yield return self;
            foreach (LogicElementBase element in LogicElementGroup_Parallel.__f_m_elements(self)) {
                foreach (ILogicElement child in element.AllElements) yield return child;
            }
        }

        [Restores(PAR, "GetAllElements")]
        public static void Parallel_GetAllElements(LogicElementGroup_Parallel self, List<ILogicElement> a_elements) {
            a_elements.Add(self);
            foreach (LogicElementBase element in LogicElementGroup_Parallel.__f_m_elements(self)) element.GetAllElements(a_elements);
        }

        [Restores(PAR, "GetLogicData")]
        public static ILogicStateData Parallel_GetLogicData(LogicElementGroup_Parallel self) => default(R7G_ParState);

        // The group's own state (base ClearStateData), then every descendant's.
        // approx: both calls are rgctx-resolved void(T): read as LogicElementBase.ClearStateData (restored helper, no
        // __base_ accessor exists for the generic override) and ILogicElement.ClearStateData.
        [Restores(PAR, "ClearStateData")]
        public static void Parallel_ClearStateData<T>(LogicElementGroup_Parallel self, T a_owner) where T : ILogicOwner {
            RestoredNpcWander.LogicElementBase_ClearStateData(self, a_owner);
            foreach (ILogicElement element in self.AllElements) {
                if (element == self) continue;
                element.ClearStateData(a_owner);
            }
        }

        // approx: the per-child call is rgctx-resolved (bool(T)): read as the child's TrySetup.
        [Restores(PAR, "TrySetup")]
        public static bool Parallel_TrySetup<T>(LogicElementGroup_Parallel self, T a_owner) where T : ILogicOwner {
            foreach (LogicElementBase element in LogicElementGroup_Parallel.__f_m_elements(self)) {
                if (!element.TrySetup(a_owner)) return false;
            }
            return true;
        }

        // The owner actor must still exist, and every child that is not flagged ContinueOnFail must be executable.
        // approx: the per-child call is rgctx-resolved (bool(T)): read as the child's CanExecute.
        [Restores(PAR, "CanExecute")]
        public static bool Parallel_CanExecute<T>(LogicElementGroup_Parallel self, T a_owner) where T : ILogicOwner {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.Owner, out Actor _)) return false;
            foreach (LogicElementBase element in LogicElementGroup_Parallel.__f_m_elements(self)) {
                if (!element.CanExecute(a_owner) && !LogicElementBase.__f_m_continueOnFail(element)) return false;
            }
            return true;
        }

        [Restores(PAR, "CanTerminateInternal")]
        public static bool Parallel_CanTerminateInternal<T>(LogicElementGroup_Parallel self, T a_owner, LogicElementBase.ExecutionState a_state)
            where T : ILogicOwner => false;

        // Runs every still-active child each tick (last to first). A child leaves the active list once it finished
        // successfully (or its element no longer exists); the group finishes when none is left. a_success ends true.
        // approx: the per-child call is rgctx-resolved (bool(T, LocalTimeTicker, out bool)): read as the child's Execute.
        [Restores(PAR, "Execute")]
        public static bool Parallel_Execute<T>(LogicElementGroup_Parallel self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            ref R7G_ParState stateData = ref a_owner.Blackboard.GetStateDataRef<R7G_ParState>(LogicElementBase.__f_m_id(self));
            a_success = true;
            if (LogicElementGroup_Parallel.__f_m_elements(self).Count == 0) return true;
            if (!stateData.Setup) self.DoSetup(ref stateData);
            for (int i = stateData.ActiveElements.Count - 1; i >= 0; i--) {
                int index = self.GetElementIndexWithGUID(stateData.ActiveElements[i]);
                if (index != -1) {
                    bool finished = LogicElementGroup_Parallel.__f_m_elements(self)[index].Execute(a_owner, a_time, out bool success);
                    if (!(finished && success)) {
                        a_success &= success;
                        continue;
                    }
                }
                stateData.ActiveElements.RemoveAt(i);
            }
            a_success = true;
            return stateData.ActiveElements.Count == 0;
        }

        [Restores(PAR, "DoSetup")]
        public static void Parallel_DoSetup(LogicElementGroup_Parallel self, ref R7G_ParState a_stateData) {
            a_stateData.ActiveElements = new List<UID>();
            foreach (LogicElementBase element in LogicElementGroup_Parallel.__f_m_elements(self)) a_stateData.ActiveElements.Add(LogicElementBase.__f_m_id(element));
            a_stateData.Setup = true;
        }

        [Restores(PAR, "IndexOf")]
        public static int Parallel_IndexOf(LogicElementGroup_Parallel self, INestedElement a_element) {
            if (a_element is LogicElementBase element) return LogicElementGroup_Parallel.__f_m_elements(self).IndexOf(element);
            throw InvalidElementType(a_element);
        }

        [Restores(PAR, "GetElementIndexWithGUID")]
        public static int Parallel_GetElementIndexWithGUID(LogicElementGroup_Parallel self, UID a_guid) {
            for (int i = 0; i < LogicElementGroup_Parallel.__f_m_elements(self).Count; i++) {
                if (LogicElementBase.__f_m_id(LogicElementGroup_Parallel.__f_m_elements(self)[i]) == a_guid) return i;
            }
            return -1;
        }

        // ================================================================ Conditional / While / ForTime

        [Restores(COND, ".ctor")]
        public static void Conditional_Ctor(LogicElementGroup_Conditional self) { }

        [Restores(COND, "get_ConditionName")]
        public static string Conditional_get_ConditionName(LogicElementGroup_Conditional self) =>
            self.Condition ? self.Condition.name : "TRUE";

        [Restores(WHILE, "get_ConditionName")]
        public static string While_get_ConditionName(LogicElementGroup_While self) =>
            self.Condition ? self.Condition.name : "TRUE";

        [Restores(FORT, ".ctor")]
        public static void ForTime_Ctor(LogicElementGroup_ForTime self) { }

        // While the group's time is not used up and the run succeeded: reset every descendant's state data and start
        // the group over (Init phase, no active element).
        [Restores(FORT, "DoEnd")]
        public static void ForTime_DoEnd<T>(LogicElementGroup_ForTime self, T a_owner, bool a_success, ref R7G_GroupState a_stateData)
            where T : ILogicOwner {
            if (a_stateData.ActiveTime >= self.Duration || !a_success) return;
            foreach (ILogicElement element in self.AllElements) {
                if (element == self) continue;
                a_owner.Blackboard.SetStateData(((IUIDSource)element).ID, element.GetLogicData());
            }
            a_stateData.ActiveElementGUID = UID.Invalid;
            a_stateData.Phase = R7G_Phase.Init;
        }

        // ================================================================ LogicElementGroup_Interact (tool / patience)

        // A held tool starts interacting when the agent starts the interaction.
        // approx: the actor id comes from an rgctx-resolved int(T) owner getter: read as Agent (the tool interactor).
        [Restores(INTER, "TryBeginToolInteract")]
        public static void Interact_TryBeginToolInteract<T>(LogicElementGroup_Interact self, T a_owner) where T : ILogicOwner {
            int agent = a_owner.Agent;
            if (!ToolInteractorModule.Component.Components.TryGet(agent, out ToolInteractorModule.Component interactorC)) return;
            if (!ToolModule.Component.Components.TryGet(interactorC.ToolActorId, out ToolModule.Component toolC)) return;
            if (toolC.State != ToolModule.ToolState.HELD) return;
            interactorC.BeginInteract();
            ToolInteractorModule.Component.Components.Commit(interactorC, true);
        }

        // approx: as TryBeginToolInteract.
        [Restores(INTER, "TryEndToolInteract")]
        public static void Interact_TryEndToolInteract<T>(LogicElementGroup_Interact self, T a_owner) where T : ILogicOwner {
            int agent = a_owner.Agent;
            if (!ToolInteractorModule.Component.Components.TryGet(agent, out ToolInteractorModule.Component interactorC)) return;
            if (!ToolModule.Component.Components.TryGet(interactorC.ToolActorId, out ToolModule.Component toolC)) return;
            if (toolC.State != ToolModule.ToolState.INTERACTING) return;
            interactorC.EndInteract();
            ToolInteractorModule.Component.Components.Commit(interactorC, true);
        }

        // Applies the queue patience stat over time (GlobalVars_Stats.QueuePatience_Default) to the waiting agent; true
        // once the stat is above 80% of its cap (0x184807FC4 = 0.8f), i.e. the agent ran out of patience.
        [Restores(INTER, "TickPatience")]
        public static bool Interact_TickPatience<T>(LogicElementGroup_Interact self, T a_owner, TimeManager.LocalTimeTicker a_time) where T : ILogicOwner {
            GlobalVariableManager.TryGet(out GlobalVars_Stats stats);
            StatModule.Component statC = StatModule.Component.Components.Get(a_owner.Agent);
            float delta = Mathf.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).LastDeltaMinutes); // inlined GameTimeDelta
            StatCalculator.AddValueOverTime(ref statC, a_owner.Agent, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time),
                stats.QueuePatience_Default, delta);
            StatModule.Component.Components.Commit(statC, true);
            StatType stat = stats.QueuePatience_Default.Stat;
            int raw = statC.GetRawStatValue(stat, false);
            int cap = statC.GetCap(stat, true); // inlined
            return (float)raw / (float)cap > 0.8f;
        }
    }
}
