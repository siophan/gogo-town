using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Actors.Permissions;
using Core.Actors.Types;
using Core.Data;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Queries;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using Core.Nesting;
using Core.NPC.Traits;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Utils;
using Unity.Profiling;
using LQ_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using LQ_Flags = Core.Actors.ActorLocations.ELocateFlags;
using LQ_FlagOption = Core.Actors.ActorLocations.LocateFlagOption;
using LQ_PosC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States {
    // Locate flags, logic queries and the "run another logic" element.
    //
    //   ActorLocations            where an agent may look for a target: anywhere, its work / home zone, its own zone,
    //                             or within a cell range of home / work / itself (IsValidLocation, GetActorsWithLocation)
    //   LogicQuery*               nested AND/OR element tree evaluated per candidate actor; Execute returns the first
    //                             actor of the locate set that passes
    //   LogicElement_Logic        base of the elements that start a sub logic on another owner/agent pair
    //   Trait_IgnoreActions       NPC trait that hides actions by actor type, logic group or archetype
    //   VariableLogicQuerySO      blackboard variable holding a LogicQuerySO
    //
    // The generic methods were read from the LogicComponent instantiations (Owner +44, Agent +48) or, for
    // LogicElement_Logic and LogicQueryGroup, from the fully shared bodies with the callees taken from the rgctx tables.
    // approx (whole file): where native reads a module-level static component getter (PositionModule, PermissionsModule)
    // the component's own static `Components` field is used: the getter returns that same object.
    public static class RestoredLocQuery {
        const string AL = "Core.Actors.ActorLocations";
        const string LFO = "Core.Actors.ActorLocations/LocateFlagOption";
        const string LQ = "Core.GameLogic.Queries.LogicQuery";
        const string LQE = "Core.GameLogic.Queries.LogicQueryElement";
        const string LQG = "Core.GameLogic.Queries.LogicQueryGroup";
        const string LQO = "Core.GameLogic.Queries.LogicQueryOperation";
        const string LQSO = "Core.GameLogic.Queries.LogicQuerySO";
        const string LEL = "Core.GameLogic.Logic.Elements.LogicElement_Logic";
        const string TIA = "Core.NPC.Traits.Trait_IgnoreActions";
        const string VLQ = "Core.GameLogic.Variables.Types.VariableLogicQuerySO";

        // ================================================================ ActorLocations

        // Work flags use the job permission group, home flags the home permission group; other flags have none.
        [Restores(AL, "GetPermissionGroup")]
        public static PermissionsGroupDef ActorLocations_GetPermissionGroup(LQ_Flags a_flag) {
            GlobalVariableManager.TryGet(out GlobalVars_Permissions vars);
            switch (a_flag) {
                case LQ_Flags.InWorkZone:
                case LQ_Flags.WithinRangeOfWork:
                    return vars.JobPermissions;
                case LQ_Flags.InHomeZone:
                case LQ_Flags.WithinRangeOfHome:
                    return vars.HomePermissions;
                default:
                    return null;
            }
        }

        [Restores(AL, "get_LocateFlags")]
        public static LQ_Flags[] ActorLocations_get_LocateFlags() {
            if (ActorLocations.__f_s_locateFlagsCache() == null) ActorLocations.CacheLocateFlags();
            return ActorLocations.__f_s_locateFlagsCache();
        }

        [Restores(AL, "CacheLocateFlags")]
        public static void ActorLocations_CacheLocateFlags() {
            Array values = Enum.GetValues(typeof(LQ_Flags));
            ActorLocations.__f_s_locateFlagsCache() = new LQ_Flags[values.Length];
            int index = 0;
            foreach (object value in values) {
                ActorLocations.__f_s_locateFlagsCache()[index] = (LQ_Flags)value;
                index++;
            }
        }

        // True when the target satisfies any set flag. The permission-source flags (work / home zone or range) decide
        // on their own: once one of them is reached and no source matches, the result is false without looking at the
        // flags after it.
        [Restores(AL, "IsValidLocation")]
        public static bool ActorLocations_IsValidLocation(LQ_FlagOption a_flags, int a_agentId, int a_targetActor) {
            if ((a_flags.FlagOptions & LQ_Flags.Anywhere) != 0) return true;
            LQ_Flags[] flags = ActorLocations.LocateFlags;
            for (int i = 0; i < flags.Length; i++) {
                LQ_Flags flag = flags[i];
                if ((flag & a_flags.FlagOptions) != flag) continue;
                switch (flag) {
                    case LQ_Flags.WithinRangeOfHome:
                    case LQ_Flags.WithinRangeOfWork: {
                        int range = flag == LQ_Flags.WithinRangeOfHome ? a_flags.LocateHomeRange : a_flags.LocateWorkRange;
                        foreach (int source in ActorLocations.GetPermissionGroup(flag).GetPermissionSources(a_agentId)) {
                            if (GridHelper.TryGetDistance(a_targetActor, source, out int distance) && distance < range) return true;
                        }
                        return false;
                    }
                    case LQ_Flags.WithinRangeOfAgent: {
                        if (GridHelper.TryGetDistance(a_targetActor, a_agentId, out int distance) && distance < a_flags.LocateAgentRange)
                            return true;
                        break;
                    }
                    case LQ_Flags.InSameZone:
                        if (ZonedPropActorType.IsInSameZone(a_agentId, a_targetActor, true)) return true;
                        break;
                    case LQ_Flags.Anywhere:
                        return true;
                    case LQ_Flags.InWorkZone:
                    case LQ_Flags.InHomeZone:
                        foreach (int source in ActorLocations.GetPermissionGroup(flag).GetPermissionSources(a_agentId)) {
                            if (ZonedPropActorType.IsInSameZone(source, a_targetActor, true)) return true;
                        }
                        return false;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            return false;
        }

        // Anywhere: every actor. Otherwise the union of the range and zone sets of the flags that are set.
        [Restores(AL, "GetActorsWithLocation")]
        public static void ActorLocations_GetActorsWithLocation(LQ_FlagOption a_flags, int a_agentId, ref List<Actor> a_actorCache) {
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> pool)) {
                if ((a_flags.FlagOptions & LQ_Flags.Anywhere) != 0) {
                    a_actorCache.AddRange(SingletonManager<ActorManager>.Instance.m_actors.Values);
                    return;
                }
                ActorLocations.TryGetActorsInLocationRange(LQ_Flags.WithinRangeOfAgent, a_flags, a_agentId, ref pool);
                ActorLocations.TryGetActorsInLocationRange(LQ_Flags.WithinRangeOfHome, a_flags, a_agentId, ref pool);
                ActorLocations.TryGetActorsInLocationRange(LQ_Flags.WithinRangeOfWork, a_flags, a_agentId, ref pool);
                ActorLocations.TryGetActorsInZone(LQ_Flags.InSameZone, a_flags, a_agentId, ref pool);
                ActorLocations.TryGetActorsInZone(LQ_Flags.InHomeZone, a_flags, a_agentId, ref pool);
                ActorLocations.TryGetActorsInZone(LQ_Flags.InWorkZone, a_flags, a_agentId, ref pool);
                foreach (int id in pool) {
                    if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) a_actorCache.Add(actor);
                }
            }
        }

        // Spatial query around the agent (WithinRangeOfAgent) or around every permission source of the flag's group.
        [Restores(AL, "TryGetActorsInLocationRange")]
        public static void ActorLocations_TryGetActorsInLocationRange(LQ_Flags a_flag, LQ_FlagOption a_flags, int a_agentId,
            ref HashSet<int> a_actorPool) {
            if ((a_flags.FlagOptions & a_flag) != a_flag) return;
            int range = a_flags.LocateAgentRange;
            if (a_flag == LQ_Flags.WithinRangeOfHome) {
                range = a_flags.LocateHomeRange;
            } else if (a_flag == LQ_Flags.WithinRangeOfWork) {
                range = a_flags.LocateWorkRange;
            } else if (a_flag == LQ_Flags.WithinRangeOfAgent) {
                LQ_PosC agentPosC = LQ_PosC.Components.Get(a_agentId);
                SingletonManager<ActorManager>.Instance.GetActorsSpatial(LQ_PosC.__f_m_levelPosition(ref agentPosC), range, ref a_actorPool);
                return;
            }
            foreach (int source in ActorLocations.GetPermissionGroup(a_flag).GetPermissionSources(a_agentId)) {
                if (!LQ_PosC.Components.TryGet(source, out LQ_PosC sourcePosC)) continue;
                SingletonManager<ActorManager>.Instance.GetActorsSpatial(LQ_PosC.__f_m_levelPosition(ref sourcePosC), range, ref a_actorPool);
            }
        }

        // Every actor the action-knowledge system lists for the zones (linked ones included) of the agent (InSameZone)
        // or of the permission sources of the flag's group.
        [Restores(AL, "TryGetActorsInZone")]
        public static void ActorLocations_TryGetActorsInZone(LQ_Flags a_flag, LQ_FlagOption a_flags, int a_agentId,
            ref HashSet<int> a_actorPool) {
            if ((a_flags.FlagOptions & a_flag) != a_flag) return;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> zones)) {
                if (a_flag == LQ_Flags.InSameZone) {
                    ZonedPropActorType.GetZones(a_agentId, true, ref zones);
                } else {
                    foreach (int source in ActorLocations.GetPermissionGroup(a_flag).GetPermissionSources(a_agentId))
                        ZonedPropActorType.GetZones(source, true, ref zones);
                }
                foreach (int zone in zones) ActionKnowledgeSystem.Instance.GetActorsInZone(zone, ref a_actorPool);
            }
        }

        // ---------------------------------------------------------------- LocateFlagOption

        [Restores(LFO, "Serialize")]
        public static void LocateFlagOption_Serialize(ref LQ_FlagOption self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(LFO, "SerializeChild")]
        public static void LocateFlagOption_SerializeChild(ref LQ_FlagOption self, Serializer a_serializer) {
            a_serializer.AddFlags(14, ref self.FlagOptions, (LQ_Flags)0);
            a_serializer.AddInt(14, ref self.LocateHomeRange, 0);
            a_serializer.AddInt(14, ref self.LocateWorkRange, 0);
            a_serializer.AddInt(14, ref self.LocateAgentRange, 0);
        }

        [Restores(LFO, "SetDefaultValues")]
        public static void LocateFlagOption_SetDefaultValues(ref LQ_FlagOption self) { }

        // ================================================================ LogicQuery

        // The base constructor INestedCollection<TGroup, TElement>..ctor creates the root group
        // (Activator.CreateInstance<TGroup>()); redone here because the placeholder base constructor is empty.
        [Restores(LQ, ".ctor")]
        public static void LogicQuery_Ctor(LogicQuery self) {
            self.Group = new LogicQueryGroup();
        }

        // First actor of the locate set that passes the root group, -1 when none does. With a_ignoreParticipants the
        // logic's own agent and owner (and anything they are a child of) are skipped.
        [Restores(LQ, "Execute")]
        public static int LogicQuery_Execute<T>(LogicQuery self, T a_owner, LQ_FlagOption a_flags, bool a_ignoreParticipants)
            where T : ILogicOwner {
            List<Actor> actors = new List<Actor>();
            ActorLocations.GetActorsWithLocation(a_flags, a_owner.Agent, ref actors);
            foreach (Actor actor in actors) {
                if (a_ignoreParticipants && LogicQuery.IsIgnored(actor, a_owner)) continue;
                if (self.Group.Evaluate(a_owner, Actor.__f_m_id(actor))) return Actor.__f_m_id(actor);
            }
            return -1;
        }

        // IsIgnored(a_actor, agent) || IsIgnored(a_actor, owner), both inlined in native.
        [Restores(LQ, "IsIgnored")]
        public static bool LogicQuery_IsIgnored<T>(Actor a_actor, T a_owner) where T : ILogicOwner {
            int agent = a_owner.Agent;
            if (Actor.__f_m_id(a_actor) == agent) return true;
            if (Actor.IsChildOf(agent, Actor.__f_m_id(a_actor))) return true;
            int owner = a_owner.Owner;
            if (Actor.__f_m_id(a_actor) == owner) return true;
            return Actor.IsChildOf(owner, Actor.__f_m_id(a_actor));
        }

        [Restores(LQ, "IsIgnored")]
        public static bool LogicQuery_IsIgnored(Actor a_actor, int a_toCheck) {
            if (Actor.__f_m_id(a_actor) == a_toCheck) return true;
            return Actor.IsChildOf(a_toCheck, Actor.__f_m_id(a_actor));
        }

        // ---------------------------------------------------------------- LogicQueryElement / LogicQueryOperation

        [Restores(LQE, ".ctor")]
        public static void LogicQueryElement_Ctor(LogicQueryElement self) { }

        [Restores(LQE, "set_ID")]
        public static void LogicQueryElement_set_ID(LogicQueryElement self, UID value) {
            LogicQueryElement.__f_m_id(self) = value;
        }

        [Restores(LQE, "Evaluate")]
        public static bool LogicQueryElement_Evaluate<T>(LogicQueryElement self, T a_owner, int a_actor) where T : ILogicOwner {
            bool result = self.EvaluateInternal(a_owner, a_actor);
            return self.Invert ? !result : result;
        }

        [Restores(LQO, ".ctor")]
        public static void LogicQueryOperation_Ctor(LogicQueryOperation self) { }

        // ---------------------------------------------------------------- LogicQueryGroup

        [Restores(LQG, ".ctor")]
        public static void LogicQueryGroup_Ctor(LogicQueryGroup self) {
            LogicQueryGroup.__f_m_elements(self) = new List<LogicQueryElement>();
        }

        // The elements form runs separated by Or: a run passes when all its elements pass (every element of a run is
        // evaluated, no short circuit inside it), the group passes with its first passing run. Empty group: true.
        [Restores(LQG, "EvaluateInternal")]
        public static bool LogicQueryGroup_EvaluateInternal<T>(LogicQueryGroup self, T a_owner, int a_actor) where T : ILogicOwner {
            List<LogicQueryElement> elements = LogicQueryGroup.__f_m_elements(self);
            if (elements == null || elements.Count == 0) return true;
            if (elements.Count == 1) return elements[0].Evaluate(a_owner, a_actor);
            for (int i = 0; i < LogicQueryGroup.__f_m_elements(self).Count; i++) {
                int end = self.FindEndOfGroup(i); // inlined in native
                bool result = true;
                if (i == end) {
                    result = LogicQueryGroup.__f_m_elements(self)[i].Evaluate(a_owner, a_actor);
                } else {
                    for (int k = i; k <= end; k++) result &= LogicQueryGroup.__f_m_elements(self)[k].Evaluate(a_owner, a_actor);
                    i = end;
                }
                if (result) return true;
            }
            return false;
        }

        // Index of the last element before the next Or element after a_index (the last element when there is none).
        [Restores(LQG, "FindEndOfGroup")]
        public static int LogicQueryGroup_FindEndOfGroup(LogicQueryGroup self, int a_index) {
            List<LogicQueryElement> elements = LogicQueryGroup.__f_m_elements(self);
            for (int i = a_index + 1; i < elements.Count; i++) {
                if (elements[i].Operation == LogicQueryElement.EOperation.Or) return i - 1;
            }
            return elements.Count - 1;
        }

        [Restores(LQG, "IndexOf")]
        public static int LogicQueryGroup_IndexOf(LogicQueryGroup self, INestedElement a_element) {
            if (a_element is LogicQueryElement element) return LogicQueryGroup.__f_m_elements(self).IndexOf(element);
            throw new Exception(string.Format("Invalid Element Type. Got:{0}, expected {1}", a_element.GetType(), typeof(LogicQueryElement)));
        }

        // ---------------------------------------------------------------- LogicQuerySO

        [Restores(LQSO, ".ctor")]
        public static void LogicQuerySO_Ctor(LogicQuerySO self) {
            self.Query = new LogicQuery();
        }

        [Restores(LQSO, "Run")]
        public static void LogicQuerySO_Run(LogicQuerySO self) { }

        // ================================================================ LogicElement_Logic
        // CanExecute is restored in RestoredHaulElements.cs.

        [Restores(LEL, ".ctor")]
        public static void Logic_Ctor(LogicElement_Logic self) { }

        // No sub logic: true. Otherwise the sub logic group's own "can terminate" setting.
        [Restores(LEL, "CanTerminateInternal")]
        public static bool Logic_CanTerminateInternal<T>(LogicElement_Logic self, T a_owner, LQ_ExecState a_state) where T : ILogicOwner {
            LogicGroup.VariableGroup group = self.GetVariableGroup(a_owner);
            if (group == null) return true;
            return group.Group.m_canTerminate == LogicGroup.ETerminateState.Yes;
        }

        // Starts the sub logic for GetOwner / GetAgent and stores its id in the element state. With m_waitForComplete
        // the element stays active until that logic actor is gone. OnLogicComplete runs on every waiting tick, as in
        // native.
        [Restores(LEL, "Execute")]
        public static bool Logic_Execute<T>(LogicElement_Logic self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (self.GetVariableGroup(a_owner) == null) {
                a_success = true;
                return true;
            }
            ref LogicElement_Logic.StateData state = ref self.GetStateDataRef(a_owner); // inlined in native
            if (state.LogicId > 0) {
                a_success = true;
                bool running = SingletonManager<ActorManager>.Instance.HasActor(state.LogicId, true);
                self.OnLogicComplete(a_owner, a_time);
                return !running;
            }
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            int agent = self.GetAgent(a_owner);
            int owner = self.GetOwner(a_owner);
            if (!SingletonManager<ActorManager>.Instance.HasActor(agent, true) || !SingletonManager<ActorManager>.Instance.HasActor(owner, true)) {
                a_success = false;
                return true;
            }
            if (LogicElement_Logic.__f_m_terminateTargetLogic(self) && agent != a_owner.Agent) LogicSystem.TerminateAll(agent, true, true);
            self.OnLogicBegin(a_owner, a_time);
            LogicGroup.VariableGroup group = self.GetVariableGroup(a_owner);
            int logicId = LogicSystem.Execute(0, owner, agent, group);
            state.LogicId = logicId;
            if (logicId > 0 && LogicElement_Logic.__f_m_waitForComplete(self)) {
                a_success = true;
                return false;
            }
            a_success = logicId > 0;
            if (logicId > 0) self.OnLogicComplete(a_owner, a_time);
            return true;
        }

        [Restores(LEL, "OnLogicBegin")]
        public static void Logic_OnLogicBegin<T>(LogicElement_Logic self, T a_owner, TimeManager.LocalTimeTicker a_time) where T : ILogicOwner { }

        [Restores(LEL, "OnLogicComplete")]
        public static void Logic_OnLogicComplete<T>(LogicElement_Logic self, T a_owner, TimeManager.LocalTimeTicker a_time) where T : ILogicOwner { }

        // Terminating while this element executes also terminates the sub logic it started.
        [Restores(LEL, "ExecuteOnTerminate")]
        public static void Logic_ExecuteOnTerminate<T>(LogicElement_Logic self, T a_owner, LQ_ExecState a_state) where T : ILogicOwner {
            if (a_state != LQ_ExecState.Executing) return;
            ref LogicElement_Logic.StateData state = ref self.GetStateDataRef(a_owner); // inlined in native
            LogicSystem.Terminate(state.LogicId, true);
        }

        // ================================================================ Trait_IgnoreActions

        [Restores(TIA, ".cctor")]
        public static void IgnoreActions_Cctor() {
            Trait_IgnoreActions.__f_s_IsActionIgnored() = new ProfilerMarker("Trait_IgnoreActions.IsActionIgnored");
        }

        [Restores(TIA, ".ctor")]
        public static void IgnoreActions_Ctor(Trait_IgnoreActions self) { }

        // Owner types on the allow list are never ignored; with a non-empty ignore list only listed owner types can
        // be. ByLogic compares the action logic's NPC logic group, ByArchetype the action's archetype; ByActorType
        // ends false here.
        [Restores(TIA, "IsActionIgnored", IsStatic = false)]
        public static bool IgnoreActions_IsActionIgnored(Trait_IgnoreActions self, int a_ownerId, ActionsModule.ActionDefinition a_actionDefinition,
            ActionDef.ActionLogic a_logic) {
            ActorType ownerType = SingletonManager<ActorManager>.Instance.GetActorType(a_ownerId);
            if (Trait_IgnoreActions.__f_m_allowOnSpecificActors(self).Contains(ownerType)) return false;
            ActorType[] ignoreOn = Trait_IgnoreActions.__f_m_ignoreOnSpecificActors(self);
            if (ignoreOn.Length != 0 && !ignoreOn.Contains(ownerType)) return false;
            switch (Trait_IgnoreActions.__f_m_mode(self)) {
                case Trait_IgnoreActions.EMode.ByActorType:
                    return false;
                case Trait_IgnoreActions.EMode.ByLogic:
                    if (!a_logic.TryGetNPCLogicGroup(out LogicGroup group)) return false;
                    return group == Trait_IgnoreActions.__f_m_logicGroup(self);
                case Trait_IgnoreActions.EMode.ByArchetype:
                    return a_actionDefinition.Action.Archetype == Trait_IgnoreActions.__f_m_actionArchetype(self);
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // Without an action logic only ByLogic can match: it compares the definition's own variable group logic.
        [Restores(TIA, "IsActionIgnored", IsStatic = false)]
        public static bool IgnoreActions_IsActionIgnored(Trait_IgnoreActions self, int a_ownerId, ActionsModule.ActionDefinition a_actionDefinition) {
            ActorType ownerType = SingletonManager<ActorManager>.Instance.GetActorType(a_ownerId);
            if (Trait_IgnoreActions.__f_m_allowOnSpecificActors(self).Contains(ownerType)) return false;
            ActorType[] ignoreOn = Trait_IgnoreActions.__f_m_ignoreOnSpecificActors(self);
            if (ignoreOn.Length != 0 && !ignoreOn.Contains(ownerType)) return false;
            switch (Trait_IgnoreActions.__f_m_mode(self)) {
                case Trait_IgnoreActions.EMode.ByActorType:
                    return false;
                case Trait_IgnoreActions.EMode.ByLogic:
                    return a_actionDefinition.VariableGroup.Group == Trait_IgnoreActions.__f_m_logicGroup(self);
                case Trait_IgnoreActions.EMode.ByArchetype:
                    return false;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // Any Trait_IgnoreActions of the agent ignoring the action.
        [Restores(TIA, "IsActionIgnored", IsStatic = true)]
        public static bool IgnoreActions_IsActionIgnoredStatic(int a_agentId, int a_ownerId, ActionsModule.ActionDefinition a_actionDefinition,
            ActionDef.ActionLogic a_logic) {
            using (Trait_IgnoreActions.__f_s_IsActionIgnored().Auto()) {
                if (!RuntimeTraitData.Instance[a_agentId].HasTrait<Trait_IgnoreActions>(out List<Trait> traits)) return false;
                foreach (Trait trait in traits) {
                    if (trait is Trait_IgnoreActions ignore && ignore.IsActionIgnored(a_ownerId, a_actionDefinition, a_logic)) return true;
                }
                return false;
            }
        }

        [Restores(TIA, "IsActionIgnored", IsStatic = true)]
        public static bool IgnoreActions_IsActionIgnoredStatic(int a_agentId, int a_ownerId, ActionsModule.ActionDefinition a_actionDefinition) {
            if (!RuntimeTraitData.Instance[a_agentId].HasTrait<Trait_IgnoreActions>(out List<Trait> traits)) return false;
            using (Trait_IgnoreActions.__f_s_IsActionIgnored().Auto()) {
                foreach (Trait trait in traits) {
                    if (trait is Trait_IgnoreActions ignore && ignore.IsActionIgnored(a_ownerId, a_actionDefinition)) return true;
                }
            }
            return false;
        }

        // ================================================================ VariableLogicQuerySO
        // The Exposed / Ref constructors redo the base-class work: the placeholder constructors chain to the base
        // constructor with default arguments.

        [Restores(VLQ, ".ctor")]
        public static void VariableLogicQuerySO_Ctor(VariableLogicQuerySO self) { }

        [Restores(VLQ, "GetExposed")]
        public static ExposedVariable VariableLogicQuerySO_GetExposed(VariableLogicQuerySO self) {
            var exposed = new VariableLogicQuerySO.Exposed();
            ExposedVariable.__f_m_guid(exposed) = Variable.__f_m_guid(self);
            ExposedVariable<LogicQuerySO>.__f_m_value(exposed) = Variable<LogicQuerySO>.__f_m_value(self);
            return exposed;
        }

        [Restores(VLQ + "/Exposed", ".ctor")]
        public static void VariableLogicQuerySOExposed_Ctor(VariableLogicQuerySO.Exposed self) { }

        [Restores(VLQ + "/Ref", ".ctor")]
        public static void VariableLogicQuerySORef_Ctor(VariableLogicQuerySO.Ref self) { }

        [Restores(VLQ + "/Ref", ".ctor")]
        public static void VariableLogicQuerySORef_Ctor(VariableLogicQuerySO.Ref self, int a_guid, LogicQuerySO a_value) {
            VariableRef.__f_m_guid(self) = a_guid;
            VariableRef<LogicQuerySO>.__f_m_value(self) = a_value;
        }

        // ================================================================ Leaves outside the area
        // Two small methods no area of this pass owns, restored because the methods above cannot work without them.

        // The agent's assigned-permission sources (the actors a permission was granted by: job site, home, ...) for
        // every permission of this group. Native is a compiler-generated iterator (<GetPermissionSources>d__6);
        // approx: written as a C# iterator instead.
        [Restores("Core.Actors.Permissions.PermissionsGroupDef", "GetPermissionSources")]
        public static IEnumerable<int> PermissionsGroupDef_GetPermissionSources(PermissionsGroupDef self, int a_agentId) {
            PermissionsModule.Component permissionsC = PermissionsModule.Component.Components.Get(a_agentId);
            if (permissionsC.AssignedPermissions == null) yield break;
            foreach (KeyValuePair<PermissionsDef, HashSet<int>> assigned in permissionsC.AssignedPermissions) {
                if (!self.m_permissions.Contains(assigned.Key)) continue;
                foreach (int source in assigned.Value) yield return source;
            }
        }

        // The logic group NPCs run for this action logic: the NPC variant when set, else the player one.
        [Restores("Core.Actors.Actions.ActionDef/ActionLogic", "TryGetNPCLogicGroup")]
        public static bool ActionLogic_TryGetNPCLogicGroup(ActionDef.ActionLogic self, out LogicGroup a_group) {
            a_group = null;
            VariableGroupSO source = ActionDef.ActionLogic.__f_m_npcLogic(self);
            if (source == null) source = ActionDef.ActionLogic.__f_m_logic(self);
            if (source == null) return false;
            if (source.VariableGroup == null) return false;
            a_group = source.VariableGroup.Group;
            return a_group != null;
        }
    }
}
