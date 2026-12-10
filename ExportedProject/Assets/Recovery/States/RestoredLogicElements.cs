using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Permissions;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Actors.Wander;
using Core.Calendar;
using Core.Data;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC.Traits;
using Core.Serialization;
using Core.Transitions;
using Core.Types;
using Core.Utils;
using UnityEngine;
using LE_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using LE_PosC = Core.Actors.Modules.PositionModule.Component;
using LE_GroupState = Core.GameLogic.Logic.Elements.LogicElementGroup.StateData;
using LE_Phase = Core.GameLogic.Logic.Elements.LogicElementGroup.StateData.EPhase;
using LE_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;

namespace GGT.Recovery.States {
    // Element side of the logic framework for LogicGroup_IdleWander_Variable (the story NPC idle action):
    //
    //   LogicElementGroup (sequential)             phase machine + DoInit/DoSetup/DoExecute: RestoredNpcWander.cs
    //     LogicElement_FindIdleLocation            picks a LevelPosition and writes it to the blackboard (m_posOut)
    //     LogicElement_ReserveActorIdleLocation    GridManager.m_reservedGridPositions.Add(cell of the position)
    //     LogicElement_MoveTo                      RestoredRoutingComponent.cs
    //     LogicElement_WaitRange                   waits a random number of game minutes from a FloatRange
    //     LogicElement_RemoveReserveActorIdleLocation
    //
    // Here: what the group needs besides its phase machine (AllElements / GetAllElements, CanExecute, ClearStateData,
    // ResetAllChildData, termination), the four elements above plus LogicElement_Wait, the variable definitions of the
    // group's blackboard (GetInstance / GetExposed and the Instance / Ref constructors), and the grid leaves that
    // store idle reservations and produce candidate idle cells (GridManager.GridPos, GridManager.*ReserveActorIdle*,
    // Grid.CanIdleAtIndex / CheckIdlePosition / TryGetRandomIdlePos,
    // ZonedPropActorType.GetZonesAtPosition, FloatRange.RandomInRange_IncludeToNearestFloat).
    //
    // approx (whole file): where native reads a component collection through a module-level static getter
    // (PositionModule.Components, PermissionsModule.Components, ...) the component's own static `Components` field is
    // used: the getters return that same object.
    // approx (whole file): the element methods are generic over the logic owner; the native bodies read here are the
    // LogicComponent instantiations (owner fields read directly) or the fully shared ones, where calls on the owner /
    // on other generic methods go through rgctx slots whose targets cannot be read from the code. Each such call is
    // marked where it is used.
    public static class RestoredLogicElements {
        const string LEB = "Core.GameLogic.Logic.Elements.LogicElementBase";
        const string LEG = "Core.GameLogic.Logic.Elements.LogicElementGroup";
        const string LEGSD = "Core.GameLogic.Logic.Elements.LogicElementGroup/StateData";
        const string FIL = "Core.GameLogic.Logic.Elements.LogicElement_FindIdleLocation";
        const string RES = "Core.GameLogic.Logic.Elements.LogicElement_ReserveActorIdleLocation";
        const string RRES = "Core.GameLogic.Logic.Elements.LogicElement_RemoveReserveActorIdleLocation";
        const string WR = "Core.GameLogic.Logic.Elements.LogicElement_WaitRange";
        const string WRSD = "Core.GameLogic.Logic.Elements.LogicElement_WaitRange/StateData";
        const string WAIT = "Core.GameLogic.Logic.Elements.LogicElement_Wait";
        const string WAITSD = "Core.GameLogic.Logic.Elements.LogicElement_Wait/LogicStateData";
        const string GM = "Core.Grids.GridManager";
        const string GPOS = "Core.Grids.GridManager/GridPos";
        const string GRID = "Core.Grids.GridManager/Grid";
        const string ZONED = "Core.Actors.Types.ZonedPropActorType";

        static int LevelIndexOf(ref LE_LevelPosition a_pos) => LE_LevelPosition.__f_m_level(ref a_pos).LevelIndex;

        // ================================================================ LogicElementBase (defaults)

        [Restores(LEB, "get_Colour")]
        public static Color LogicElementBase_get_Colour(LogicElementBase self) => new Color(0.7f, 0.37f, 0.47f, 1f);

        // Compiler-generated iterator <get_AllElements>d__16 in native: yields the element itself.
        [Restores(LEB, "get_AllElements")]
        public static IEnumerable<ILogicElement> LogicElementBase_get_AllElements(LogicElementBase self) {
            yield return self;
        }

        [Restores(LEB, "GetAllElements")]
        public static void LogicElementBase_GetAllElements(LogicElementBase self, List<ILogicElement> a_elements) => a_elements.Add(self);

        [Restores(LEB, "CanTerminateInternal")]
        public static bool LogicElementBase_CanTerminateInternal<T>(LogicElementBase self, T a_owner, LE_ExecState a_state)
            where T : ILogicOwner => false;

        [Restores(LEB, "ExecuteOnTerminate")]
        public static void LogicElementBase_ExecuteOnTerminate<T>(LogicElementBase self, T a_owner, LE_ExecState a_state) where T : ILogicOwner { }

        [Restores(LEB, "ExecuteOnTerminate_ExecutionStateNone")]
        public static void LogicElementBase_ExecuteOnTerminate_ExecutionStateNone<T>(LogicElementBase self, T a_owner, LogicElementGroup a_group,
            int a_currentActiveIndex) where T : ILogicOwner { }

        [Restores(LEB, "GetLogicData")]
        public static ILogicStateData LogicElementBase_GetLogicData(LogicElementBase self) => null;

        [Restores(LEB, "DebugLog")]
        public static void LogicElementBase_DebugLog<T>(LogicElementBase self, T a_owner, string a_value) where T : ILogicOwner { }

        // ================================================================ LogicElementGroup (beyond the phase machine)

        // Compiler-generated iterator <get_AllElements>d__2 in native: the group, then every child's AllElements.
        [Restores(LEG, "get_AllElements")]
        public static IEnumerable<ILogicElement> LogicElementGroup_get_AllElements(LogicElementGroup self) {
            yield return self;
            foreach (LogicElementBase element in LogicElementGroup.__f_m_elements(self)) {
                foreach (ILogicElement child in element.AllElements) yield return child;
            }
        }

        [Restores(LEG, "GetAllElements")]
        public static void LogicElementGroup_GetAllElements(LogicElementGroup self, List<ILogicElement> a_elements) {
            a_elements.Add(self);
            foreach (LogicElementBase element in LogicElementGroup.__f_m_elements(self)) element.GetAllElements(a_elements);
        }

        // approx: two rgctx-resolved void(T) calls on the group, in this order; read as base.ClearStateData (reset the
        // group's own state) followed by ResetAllChildData. No __base_ClearStateData accessor is generated for the
        // generic override, so the restored base body is called directly.
        [Restores(LEG, "ClearStateData")]
        public static void LogicElementGroup_ClearStateData<T>(LogicElementGroup self, T a_owner) where T : ILogicOwner {
            RestoredNpcWander.LogicElementBase_ClearStateData(self, a_owner);
            self.ResetAllChildData(a_owner);
        }

        // approx: the per-child call is an rgctx-resolved interface call void(T) on ILogicElement: ClearStateData is
        // the only ILogicElement method with that shape.
        [Restores(LEG, "ResetAllChildData")]
        public static void LogicElementGroup_ResetAllChildData<T>(LogicElementGroup self, T a_owner) where T : ILogicOwner {
            foreach (ILogicElement element in self.AllElements) {
                if (element == self) continue;
                element.ClearStateData(a_owner);
            }
        }

        // The owner actor must still exist, and every child that is not flagged ContinueOnFail must be executable.
        // approx: the per-child call is rgctx-resolved (bool(T)): read as the child's CanExecute.
        [Restores(LEG, "CanExecute")]
        public static bool LogicElementGroup_CanExecute<T>(LogicElementGroup self, T a_owner) where T : ILogicOwner {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.Owner, out Actor _)) return false;
            foreach (LogicElementBase element in LogicElementGroup.__f_m_elements(self)) {
                if (!element.CanExecute(a_owner) && !LogicElementBase.__f_m_continueOnFail(element)) return false;
            }
            return true;
        }

        [Restores(LEG, "DoEnd")]
        public static void LogicElementGroup_DoEnd<T>(LogicElementGroup self, T a_owner, bool a_success, ref LE_GroupState a_stateData)
            where T : ILogicOwner { }

        // While executing: every child must agree, each asked with its own state (already executed / executing / not
        // reached yet). approx: the per-child call is rgctx-resolved (bool(T, ExecutionState)): read as CanTerminate.
        [Restores(LEG, "CanTerminateInternal")]
        public static bool LogicElementGroup_CanTerminateInternal<T>(LogicElementGroup self, T a_owner, LE_ExecState a_state)
            where T : ILogicOwner {
            LE_GroupState stateData = (LE_GroupState)a_owner.Blackboard.GetStateData(LogicElementBase.__f_m_id(self));
            List<LogicElementBase> elements = LogicElementGroup.__f_m_elements(self);
            if (elements.Count == 0 || stateData.Phase != LE_Phase.Execute) return true;
            int activeIndex = self.GetElementIndexWithGUID(stateData.ActiveElementGUID);
            if (activeIndex == -1) return true;
            for (int i = 0; i < elements.Count; i++) {
                LE_ExecState state = i == activeIndex ? LE_ExecState.Executing : (i < activeIndex ? LE_ExecState.AlreadyExecuted : LE_ExecState.None);
                if (!elements[i].CanTerminate(a_owner, state)) return false;
            }
            return true;
        }

        // Termination is forwarded to every child. Outside the Execute phase all children are told AlreadyExecuted;
        // while executing, children before the active one get AlreadyExecuted, the active one Executing and the ones
        // after it ExecuteOnTerminate_ExecutionStateNone(owner, this, activeIndex).
        [Restores(LEG, "ExecuteOnTerminate")]
        public static void LogicElementGroup_ExecuteOnTerminate<T>(LogicElementGroup self, T a_owner, LE_ExecState a_state)
            where T : ILogicOwner {
            LE_GroupState stateData = (LE_GroupState)a_owner.Blackboard.GetStateData(LogicElementBase.__f_m_id(self));
            List<LogicElementBase> elements = LogicElementGroup.__f_m_elements(self);
            if (elements.Count == 0) return;
            if (stateData.Phase != LE_Phase.Execute) {
                for (int i = 0; i < elements.Count; i++) {
                    LogicElementBase element = elements[i];
                    if (element != null) element.ExecuteOnTerminate(a_owner, LE_ExecState.AlreadyExecuted);
                }
                return;
            }
            int activeIndex = self.GetElementIndexWithGUID(stateData.ActiveElementGUID);
            if (activeIndex == -1) return;
            for (int i = 0; i < elements.Count; i++) {
                LogicElementBase element = elements[i];
                if (element == null) continue;
                if (i < activeIndex) element.ExecuteOnTerminate(a_owner, LE_ExecState.AlreadyExecuted);
                else if (i == activeIndex) element.ExecuteOnTerminate(a_owner, LE_ExecState.Executing);
                else element.ExecuteOnTerminate_ExecutionStateNone(a_owner, self, activeIndex);
            }
        }

        [Restores(LEG, "HasExecuted")]
        public static bool LogicElementGroup_HasExecuted<T>(LogicElementGroup self, T a_owner, LogicElementBase a_element) where T : ILogicOwner {
            LE_GroupState stateData = (LE_GroupState)a_owner.Blackboard.GetStateData(LogicElementBase.__f_m_id(self));
            if (stateData.Phase != LE_Phase.Execute) return true;
            int index = LogicElementGroup.__f_m_elements(self).IndexOf(a_element);
            if (index == -1) return false;
            int activeIndex = self.GetElementIndexWithGUID(stateData.ActiveElementGUID);
            if (activeIndex == -1) return false;
            return index < activeIndex;
        }

        [Restores(LEGSD, "Serialize")]
        public static void GroupState_Serialize(ref LE_GroupState self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(LEGSD, "SerializeChild")]
        public static void GroupState_SerializeChild(ref LE_GroupState self, Serializer a_serializer) {
            a_serializer.AddEnum(14, ref self.Phase, LE_Phase.Pending); // inlined in native
            self.ActiveElementGUID.AddSerialize(a_serializer, 14);
            a_serializer.AddFloat(14, ref self.ActiveTime, 0f);
        }

        [Restores(LEGSD, "SetDefaultValues")]
        public static void GroupState_SetDefaultValues(ref LE_GroupState self) { }

        // ================================================================ LogicElement_FindIdleLocation

        // Field initialisers (the element is created by Unity's SerializeReference deserialisation).
        [Restores(FIL, ".ctor")]
        public static void FindIdle_Ctor(LogicElement_FindIdleLocation self) {
            LogicElement_FindIdleLocation.__f_m_cellRadiusSearch(self) = new VariableInt.Ref();
            LogicElement_FindIdleLocation.__f_m_posOut(self) = new VariableLevelPosition.Ref();
        }

        // Compiler-generated iterator <get_ExposedVariables>d__4 in native: yields the search radius reference only.
        [Restores(FIL, "get_ExposedVariables")]
        public static IEnumerable<VariableRef> FindIdle_get_ExposedVariables(LogicElement_FindIdleLocation self) {
            yield return LogicElement_FindIdleLocation.__f_m_cellRadiusSearch(self);
        }

        [Restores(FIL, "CanExecute")]
        public static bool FindIdle_CanExecute<T>(LogicElement_FindIdleLocation self, T a_owner) where T : ILogicOwner => true;

        [Restores(FIL, "CanTerminateInternal")]
        public static bool FindIdle_CanTerminateInternal<T>(LogicElement_FindIdleLocation self, T a_owner, LE_ExecState a_state)
            where T : ILogicOwner => true;

        // Always finishes in one tick (returns true); a_success tells whether a position was written to m_posOut.
        // Order of the sources, all relative to the logic OWNER (a_owner.Owner):
        //   1. its current wander target (WanderModule): a random idle cell around the target (the target's
        //      WanderTargetModule.Position rotated by the footprint rotation when the target type has that module),
        //      radius = the target's own Range when set (!= -1);
        //   2. any actor Trait_Wander lists for it: GetIdlePosition(list) with radius 2;
        //   3. a zone cell of a permission target of the Work category (only while the Work schedule goal is active);
        //   4. the same for the Home category (no goal check);
        //   5. a random idle cell within the search radius around the owner itself (the element then finishes even
        //      when nothing was found, a_success false).
        // The search radius is m_cellRadiusSearch scaled by Trait_WanderDistance (floored) when the owner has one.
        [Restores(FIL, "Execute")]
        public static bool FindIdle_Execute<T>(LogicElement_FindIdleLocation self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = false;
            int ownerId = a_owner.Owner;
            int radius = LogicElement_FindIdleLocation.__f_m_cellRadiusSearch(self).GetValue(a_owner);
            if (Trait_WanderDistance.TryGetDistance(ownerId, out float wanderDistance)) {
                radius = Mathf.FloorToInt(radius * wanderDistance);
            }
            if (WanderModule.Component.TryGetWanderTarget(ownerId, out WanderModule.Component.WanderTarget wanderTarget)) {
                LE_PosC targetPosC = LE_PosC.Components.Get(wanderTarget.Id);
                LE_LevelPosition targetPos = LE_PosC.__f_m_levelPosition(ref targetPosC);
                if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(wanderTarget.Id, out Actor targetActor)) {
                    WanderTargetModule targetModule = Actor.__f_m_actorType(targetActor).GetModule<WanderTargetModule>();
                    if (targetModule != null) {
                        FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(wanderTarget.Id);
                        // Rotation of the module's local cell around Vector2.zero by the footprint rotation
                        // (helper inlined in native; sinf / cosf on degrees * 0.017453292f).
                        Vector2 pivot = Vector2.zero;
                        float radians = footprintC.LocalRotation * 0.017453292f;
                        float sin = Mathf.Sin(radians);
                        float cos = Mathf.Cos(radians);
                        float dx = targetModule.Position.x - pivot.x;
                        float dy = targetModule.Position.y - pivot.y;
                        float localX = cos * dx + sin * dy + pivot.x;
                        float localZ = -dx * sin + cos * dy + pivot.y;
                        Vector3 targetWorld = targetPos.WorldPosition;
                        // LevelPosition(Vector3, Level), inlined in native
                        targetPos = new LE_LevelPosition(new Vector3(localX + targetWorld.x, targetWorld.y + 0f, localZ + targetWorld.z),
                            LE_LevelPosition.__f_m_level(ref targetPos));
                    }
                }
                int targetRadius = wanderTarget.Range != -1 ? wanderTarget.Range : radius;
                if (self.GetIdlePosition(a_owner, targetRadius, targetPos, ref a_success)) return true;
            }
            using (ThreadSafeListPool<int>.Get(out List<int> wanderActors)) {
                if (Trait_Wander.HasWanderTargets(ownerId, ref wanderActors) && self.GetIdlePosition(a_owner, 2, wanderActors, ref a_success)) {
                    return true;
                }
                GlobalVariableManager.TryGet(out GlobalVars_Permissions permissions);
                GlobalVariableManager.TryGet(out GlobalVars_Schedules schedules);
                if (LogicElement_FindIdleLocation.TryGetIdle(a_owner, schedules.WorkGoal, permissions.WorkCategory, self.IgnoreIdleCheck,
                        out LE_LevelPosition workPosition)) {
                    a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_FindIdleLocation.__f_m_posOut(self)), workPosition);
                    a_success = true;
                    return true;
                }
                if (LogicElement_FindIdleLocation.TryGetIdle(a_owner, null, permissions.HomeCategory, self.IgnoreIdleCheck,
                        out LE_LevelPosition homePosition)) {
                    a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_FindIdleLocation.__f_m_posOut(self)), homePosition);
                    a_success = true;
                    return true;
                }
                if (LE_PosC.Components.TryGet(ownerId, out LE_PosC ownerPosC)) {
                    self.GetIdlePosition(a_owner, radius, LE_PosC.__f_m_levelPosition(ref ownerPosC), ref a_success);
                }
                return true;
            }
        }

        // Wander-target variant: the candidates sorted by distance from the owner, skipping the last (up to 3) targets
        // already used (WanderModule.Component.LastWanderTargets); the first one that yields an idle cell is recorded
        // there. When none does, the history is cleared so the next attempt may reuse them.
        [Restores(FIL, "GetIdlePosition")]
        public static bool FindIdle_GetIdlePositionActors<T>(LogicElement_FindIdleLocation self, T a_owner, int a_radius, List<int> a_actorList,
            ref bool a_success) where T : ILogicOwner {
            if (!WanderModule.Component.Components.TryGet(a_owner.Owner, out WanderModule.Component wanderC)) return false;
            LE_PosC ownerPosC = LE_PosC.Components.Get(a_owner.Owner);
            ActorUtils.SortByDistance(LE_PosC.__f_m_levelPosition(ref ownerPosC), ref a_actorList);
            foreach (int actorId in a_actorList) {
                if (wanderC.LastWanderTargets != null && wanderC.LastWanderTargets.Contains(actorId)) continue;
                LE_PosC targetPosC = LE_PosC.Components.Get(actorId);
                bool found = self.GetIdlePosition(a_owner, a_radius, LE_PosC.__f_m_levelPosition(ref targetPosC), ref a_success);
                if (!(found & a_success)) continue;
                if (wanderC.LastWanderTargets == null) wanderC.LastWanderTargets = new List<int>();
                wanderC.LastWanderTargets.Add(actorId);
                if (wanderC.LastWanderTargets.Count > 3) wanderC.LastWanderTargets.RemoveAt(0);
                wanderC.Commit(true);
                return true;
            }
            if (wanderC.LastWanderTargets != null) {
                wanderC.LastWanderTargets.Clear();
                wanderC.Commit(true);
            }
            a_success = false;
            return false;
        }

        // A random walkable idle cell within a_radius cells of a_levelPosition, reachable from it; written to m_posOut.
        [Restores(FIL, "GetIdlePosition")]
        public static bool FindIdle_GetIdlePosition<T>(LogicElement_FindIdleLocation self, T a_owner, int a_radius, LE_LevelPosition a_levelPosition,
            ref bool a_success) where T : ILogicOwner {
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[LevelIndexOf(ref a_levelPosition)];
            if (grid == null) return false;
            if (!grid.TryGetRandomIdlePos(a_levelPosition, a_levelPosition, out LE_LevelPosition position, PathFilter.WALKABLE, a_radius,
                    self.IgnoreIdleCheck)) {
                return false;
            }
            a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_FindIdleLocation.__f_m_posOut(self)), position);
            a_success = true;
            return true;
        }

        // Idle cell at one of the AGENT's assigned permission targets of the given category. The schedule is read from
        // the logic owner, the permissions from the agent. a_goal (when set) must be active in the owner's schedule.
        [Restores(FIL, "TryGetIdle")]
        public static bool FindIdle_TryGetIdleOwner<T>(T a_owner, ScheduleGoal a_goal, PermissionsCategory a_category, bool a_ignoreIdleCheck,
            out LE_LevelPosition a_positionOut) where T : ILogicOwner {
            a_positionOut = default;
            if (!ActorSchedule.Component.Components.TryGet(a_owner.Owner, out ActorSchedule.Component scheduleC)) return false;
            if (!PermissionsModule.Component.Components.TryGet(a_owner.Agent, out PermissionsModule.Component permissionsC)) return false;
            if (permissionsC.AssignedPermissions == null) return false;
            if (a_goal != null && !scheduleC.IsGoalActive(a_goal)) return false;
            foreach (KeyValuePair<PermissionsDef, HashSet<int>> assigned in permissionsC.AssignedPermissions) {
                if (assigned.Key.Category != a_category) continue;
                foreach (int targetId in assigned.Value) {
                    if (LogicElement_FindIdleLocation.TryGetIdle(a_owner.Agent, targetId, a_ignoreIdleCheck, out a_positionOut)) return true;
                }
            }
            return false;
        }

        // Candidate cells: every footprint cell of every zone that covers the target's position (the target must have
        // an OwnerModule). They are tried from a random start index; the first one the agent can path to and that
        // passes Grid.CheckIdlePosition wins.
        [Restores(FIL, "TryGetIdle")]
        public static bool FindIdle_TryGetIdle(int a_agentId, int a_targetOwner, bool a_ignoreIdleCheck, out LE_LevelPosition a_positionOut) {
            a_positionOut = default;
            if (!OwnerModule.Component.Components.TryGet(a_targetOwner, out OwnerModule.Component _)) return false;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> zones)) {
                LE_PosC targetPosC = LE_PosC.Components.Get(a_targetOwner);
                ZonedPropActorType.GetZonesAtPosition(LE_PosC.__f_m_levelPosition(ref targetPosC), false, ref zones, false);
                using (ThreadSafeListPool<LE_LevelPosition>.Get(out List<LE_LevelPosition> positions)) {
                    foreach (int zoneId in zones) {
                        FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(zoneId);
                        LE_PosC zonePosC = LE_PosC.Components.Get(zoneId);
                        LevelData.Level zoneLevel = LE_LevelPosition.__f_m_level(ref LE_PosC.__f_m_levelPosition(ref zonePosC));
                        foreach (Vector2Int cell in footprintC.Footprint) { // getter inlined in native
                            // LevelPosition(Vector3, Level), inlined in native
                            positions.Add(new LE_LevelPosition(new Vector3(cell.x, 0f, cell.y), zoneLevel));
                        }
                    }
                    LE_PosC agentPosC = LE_PosC.Components.Get(a_agentId);
                    LE_LevelPosition agentPos = LE_PosC.__f_m_levelPosition(ref agentPosC);
                    int start = Rando.transitory.Next(positions.Count);
                    for (int i = 0; i < positions.Count; i++) {
                        LE_LevelPosition candidate = positions[(i + start) % positions.Count];
                        if (!GridManager.Instance.CanPathTo(ref agentPos, ref candidate, 0, 0, out int _)) continue;
                        GridManager.Grid grid = GridManager.Instance.m_indexToGrid[LevelIndexOf(ref candidate)];
                        if (!grid.CheckIdlePosition(candidate, out LE_LevelPosition result, PathFilter.WALKABLE, a_ignoreIdleCheck)) continue;
                        a_positionOut = result;
                        return true;
                    }
                    return false;
                }
            }
        }

        // ================================================================ LogicElement_ReserveActorIdleLocation

        [Restores(RES, ".ctor")]
        public static void Reserve_Ctor(LogicElement_ReserveActorIdleLocation self) {
            LogicElement_ReserveActorIdleLocation.__f_m_pos(self) = new VariableLevelPosition.Ref();
        }

        [Restores(RES, "CanExecute")]
        public static bool Reserve_CanExecute<T>(LogicElement_ReserveActorIdleLocation self, T a_owner) where T : ILogicOwner => true;

        [Restores(RES, "CanTerminateInternal")]
        public static bool Reserve_CanTerminateInternal<T>(LogicElement_ReserveActorIdleLocation self, T a_owner, LE_ExecState a_state)
            where T : ILogicOwner => true;

        // Whatever the state: the reservation is dropped when the logic is terminated.
        [Restores(RES, "ExecuteOnTerminate")]
        public static void Reserve_ExecuteOnTerminate<T>(LogicElement_ReserveActorIdleLocation self, T a_owner, LE_ExecState a_state)
            where T : ILogicOwner {
            LE_LevelPosition position = LogicElement_ReserveActorIdleLocation.__f_m_pos(self).GetValue(a_owner);
            GridManager.Instance.RemoveReserveActorIdleLocation(position);
        }

        [Restores(RES, "Execute")]
        public static bool Reserve_Execute<T>(LogicElement_ReserveActorIdleLocation self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            LE_LevelPosition position = LogicElement_ReserveActorIdleLocation.__f_m_pos(self).GetValue(a_owner);
            GridManager.Instance.ReserveActorIdleLocation(position);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_RemoveReserveActorIdleLocation

        [Restores(RRES, ".ctor")]
        public static void RemoveReserve_Ctor(LogicElement_RemoveReserveActorIdleLocation self) {
            LogicElement_RemoveReserveActorIdleLocation.__f_m_pos(self) = new VariableLevelPosition.Ref();
        }

        [Restores(RRES, "CanExecute")]
        public static bool RemoveReserve_CanExecute<T>(LogicElement_RemoveReserveActorIdleLocation self, T a_owner) where T : ILogicOwner => true;

        [Restores(RRES, "CanTerminateInternal")]
        public static bool RemoveReserve_CanTerminateInternal<T>(LogicElement_RemoveReserveActorIdleLocation self, T a_owner, LE_ExecState a_state)
            where T : ILogicOwner => true;

        [Restores(RRES, "Execute")]
        public static bool RemoveReserve_Execute<T>(LogicElement_RemoveReserveActorIdleLocation self, T a_owner, TimeManager.LocalTimeTicker a_time,
            out bool a_success) where T : ILogicOwner {
            LE_LevelPosition position = LogicElement_RemoveReserveActorIdleLocation.__f_m_pos(self).GetValue(a_owner);
            GridManager.Instance.RemoveReserveActorIdleLocation(position);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_WaitRange

        [Restores(WR, ".ctor")]
        public static void WaitRange_Ctor(LogicElement_WaitRange self) {
            LogicElement_WaitRange.__f_m_waitRangeInMinutes(self) = new VariableFloatRange.Ref();
        }

        // Compiler-generated iterator <get_ExposedVariables>d__2 in native.
        [Restores(WR, "get_ExposedVariables")]
        public static IEnumerable<VariableRef> WaitRange_get_ExposedVariables(LogicElement_WaitRange self) {
            yield return LogicElement_WaitRange.__f_m_waitRangeInMinutes(self);
        }

        [Restores(WR, "CanExecute")]
        public static bool WaitRange_CanExecute<T>(LogicElement_WaitRange self, T a_owner) where T : ILogicOwner => true;

        [Restores(WR, "CanTerminateInternal")]
        public static bool WaitRange_CanTerminateInternal<T>(LogicElement_WaitRange self, T a_owner, LE_ExecState a_state)
            where T : ILogicOwner => true;

        // First tick: remember the calendar time and roll the duration (game minutes) from the range. Finished once
        // StartTime + Duration * SecondsPerMinute <= the ticker's total calendar seconds. Always succeeds.
        [Restores(WR, "Execute")]
        public static bool WaitRange_Execute<T>(LogicElement_WaitRange self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            ref LogicElement_WaitRange.StateData state = ref self.GetStateDataRef(a_owner); // inlined in native
            if (!state.Started) {
                state.Started = true;
                state.StartTime = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).TotalTimeInSeconds;
                FloatRange range = LogicElement_WaitRange.__f_m_waitRangeInMinutes(self).GetValue(a_owner);
                state.Duration = range.RandomInRange_IncludeToNearestFloat(Rando.transitory);
            }
            double startTime = state.StartTime;
            float seconds = CalendarManager.Instance.m_data.SecondsPerMinute * state.Duration;
            a_success = true;
            return seconds + startTime <= TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).TotalTimeInSeconds;
        }

        [Restores(WRSD, "Serialize")]
        public static void WaitRangeState_Serialize(ref LogicElement_WaitRange.StateData self, Serializer a_serializer) =>
            a_serializer.SerializeStruct(ref self);

        [Restores(WRSD, "SerializeChild")]
        public static void WaitRangeState_SerializeChild(ref LogicElement_WaitRange.StateData self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Started, false);
            a_serializer.AddDouble(14, ref self.StartTime, 0.0);
            a_serializer.AddFloat(14, ref self.Duration, 0f);
        }

        [Restores(WRSD, "SetDefaultValues")]
        public static void WaitRangeState_SetDefaultValues(ref LogicElement_WaitRange.StateData self) { }

        // ================================================================ LogicElement_Wait

        [Restores(WAIT, ".ctor")]
        public static void Wait_Ctor(LogicElement_Wait self) {
            LogicElement_Wait.__f_m_waitTime(self) = new VariableFloat.Ref();
        }

        // Compiler-generated iterator <get_ExposedVariables>d__2 in native.
        [Restores(WAIT, "get_ExposedVariables")]
        public static IEnumerable<VariableRef> Wait_get_ExposedVariables(LogicElement_Wait self) {
            yield return LogicElement_Wait.__f_m_waitTime(self);
        }

        [Restores(WAIT, "GetLogicData")]
        public static ILogicStateData Wait_GetLogicData(LogicElement_Wait self) => default(LogicElement_Wait.LogicStateData);

        [Restores(WAIT, "CanExecute")]
        public static bool Wait_CanExecute<T>(LogicElement_Wait self, T a_owner) where T : ILogicOwner => true;

        [Restores(WAIT, "CanTerminateInternal")]
        public static bool Wait_CanTerminateInternal<T>(LogicElement_Wait self, T a_owner, LE_ExecState a_state) where T : ILogicOwner => true;

        // Same as WaitRange with a fixed number of game minutes (read every tick).
        [Restores(WAIT, "Execute")]
        public static bool Wait_Execute<T>(LogicElement_Wait self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            ref LogicElement_Wait.LogicStateData state =
                ref a_owner.Blackboard.GetStateDataRef<LogicElement_Wait.LogicStateData>(LogicElementBase.__f_m_id(self));
            if (!state.Started) {
                state.Started = true;
                state.StartTime = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).TotalTimeInSeconds;
            }
            float waitMinutes = LogicElement_Wait.__f_m_waitTime(self).GetValue(a_owner);
            double startTime = state.StartTime;
            float seconds = CalendarManager.Instance.m_data.SecondsPerMinute * waitMinutes;
            a_success = true;
            return seconds + startTime <= TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).TotalTimeInSeconds;
        }

        [Restores(WAITSD, "Serialize")]
        public static void WaitState_Serialize(ref LogicElement_Wait.LogicStateData self, Serializer a_serializer) =>
            a_serializer.SerializeStruct(ref self);

        [Restores(WAITSD, "SerializeChild")]
        public static void WaitState_SerializeChild(ref LogicElement_Wait.LogicStateData self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Started, false);
            a_serializer.AddDouble(14, ref self.StartTime, 0.0);
        }

        [Restores(WAITSD, "SetDefaultValues")]
        public static void WaitState_SetDefaultValues(ref LogicElement_Wait.LogicStateData self) { }

        // ================================================================ GridManager: idle reservations (leaves)

        [Restores(GPOS, "Equals")]
        public static bool GridPos_Equals(ref GridManager.GridPos self, GridManager.GridPos other) =>
            object.Equals(self.Grid, other.Grid) && self.GridIndex == other.GridIndex;

        [Restores(GPOS, "Equals")]
        public static bool GridPos_EqualsObject(ref GridManager.GridPos self, object obj) => obj is GridManager.GridPos other && self.Equals(other);

        [Restores(GPOS, "GetHashCode")]
        public static int GridPos_GetHashCode(ref GridManager.GridPos self) => HashCode.Combine(self.Grid, self.GridIndex);

        // The cell under the position (no clamping: positions outside the grid are ignored). The grid is looked up
        // through the singleton, the set is this manager's.
        [Restores(GM, "ReserveActorIdleLocation")]
        public static void GridManager_ReserveActorIdleLocation(GridManager self, LE_LevelPosition a_pos) {
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[LevelIndexOf(ref a_pos)];
            if (grid == null) return;
            if (!GridHelper.GetClosestIndexAtWorldPosition(grid, a_pos.WorldPosition, false, out int index)) return; // inlined in native
            self.m_reservedGridPositions.Add(new GridManager.GridPos { Grid = grid, GridIndex = index });
        }

        [Restores(GM, "RemoveReserveActorIdleLocation")]
        public static void GridManager_RemoveReserveActorIdleLocation(GridManager self, LE_LevelPosition a_pos) {
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[LevelIndexOf(ref a_pos)];
            if (grid == null) return;
            if (!GridHelper.GetClosestIndexAtWorldPosition(grid, a_pos.WorldPosition, false, out int index)) return; // inlined in native
            self.m_reservedGridPositions.Remove(new GridManager.GridPos { Grid = grid, GridIndex = index });
        }

        [Restores(GM, "RemoveReserveActorIdleLocation")]
        public static void GridManager_RemoveReserveActorIdleLocationIndex(GridManager self, GridManager.Grid a_grid, int a_gridIndex) {
            self.m_reservedGridPositions.Remove(new GridManager.GridPos { Grid = a_grid, GridIndex = a_gridIndex });
        }

        [Restores(GM, "IsReservedActorIdleLocation")]
        public static bool GridManager_IsReservedActorIdleLocation(GridManager self, GridManager.Grid a_grid, int a_gridIndex) =>
            self.m_reservedGridPositions.Contains(new GridManager.GridPos { Grid = a_grid, GridIndex = a_gridIndex });

        // GridManager.CanPathTo(ref from, ref to, minDistance, maxDistance, out cellIndex) (path-island reachability,
        // used below and by FindIdleLocation) is restored in RestoredActionsRuntime.cs.

        // ================================================================ GridManager.Grid: idle cells (leaves)

        // An NPC may idle on a cell whose terrain allows it, that is not reserved by another idler and that holds no
        // actor other than zones.
        [Restores(GRID, "CanIdleAtIndex")]
        public static bool Grid_CanIdleAtIndex(GridManager.Grid self, int gridIndex) {
            GridCell cell = Grid2D<GridCell>.__f_m_cells(self)[gridIndex];
            if (!cell.Terrain.m_NPCCanIdle) return false;
            // GridManager.IsReservedActorIdleLocation, inlined in native
            if (GridManager.Instance.m_reservedGridPositions.Contains(new GridManager.GridPos { Grid = self, GridIndex = gridIndex })) return false;
            foreach (int actorId in cell.Actors) {
                if (!ActorComponent.Components.TryGet(actorId, out ActorComponent actorC)) continue;
                if (!(actorC.Type is ZonedPropActorType)) return false;
            }
            return true;
        }

        // Every cell of the (2 * cellsRadius + 1) square around a_pos (the square is shifted to stay on the grid) whose
        // node passes pathFilter, is reachable from a_from and may be idled on; one of them at random (Rando.global).
        // On failure posOut is a_pos.
        [Restores(GRID, "TryGetRandomIdlePos")]
        public static bool Grid_TryGetRandomIdlePos(GridManager.Grid self, LE_LevelPosition a_from, LE_LevelPosition a_pos, out LE_LevelPosition posOut,
            PathFilter pathFilter, int cellsRadius, bool a_ignoreIdleCheck) {
            if (!GridHelper.GetClosestIndexAtWorldPosition(self, a_pos.WorldPosition, false, out int centreIndex)) { // inlined in native
                posOut = a_pos;
                return false;
            }
            Vector2Int centre = CoordinatesAtIndex(self, centreIndex);
            int diameter = cellsRadius + cellsRadius;
            int minX = centre.x - cellsRadius;
            if (minX < 0) minX = 0;
            else if (minX > self.Width - diameter - 1) minX = self.Width - diameter - 1;
            int minY = centre.y - cellsRadius;
            if (minY < 0) minY = 0;
            else if (minY > self.Height - diameter - 1) minY = self.Height - diameter - 1;
            int maxX = minX + diameter;
            int maxY = minY + diameter;
            List<PathNode> candidates = GridManager.Grid.__f_m_searchPosScratch(self);
            candidates.Clear();
            for (int x = minX; x <= maxX; x++) {
                for (int y = minY; y <= maxY; y++) {
                    if (x == 0 && y == 0) continue;
                    if (!GridHelper.GetIndexForCoordinates(self, new Vector2Int(x, y), out int index)) continue;
                    PathNode node = PathGrid.__f_m_nodes(self.PathGrid)[index];
                    if (!node.IsPathableType(pathFilter)) continue;
                    LE_LevelPosition nodePosition = node.LevelPosition;
                    if (!GridManager.Instance.CanPathTo(ref a_from, ref nodePosition, 0, 0, out int _)) continue;
                    if (!a_ignoreIdleCheck && !self.CanIdleAtIndex(index)) continue;
                    candidates.Add(node);
                }
            }
            if (candidates.Count <= 0) {
                posOut = a_pos;
                return false;
            }
            // ListExtensions.Random<PathNode>, inlined in native
            posOut = candidates[Rando.global.Next(candidates.Count)].LevelPosition;
            return true;
        }

        // The cell under a_pos when its node passes pathFilter and (unless a_ignoreIdleCheck) may be idled on;
        // posOut is the node's own position (cell centre).
        [Restores(GRID, "CheckIdlePosition")]
        public static bool Grid_CheckIdlePosition(GridManager.Grid self, LE_LevelPosition a_pos, out LE_LevelPosition posOut, PathFilter pathFilter,
            bool a_ignoreIdleCheck) {
            posOut = default;
            if (!GridHelper.GetClosestIndexAtWorldPosition(self, a_pos.WorldPosition, false, out int cellIndex)) return false; // inlined in native
            Vector2Int coordinates = CoordinatesAtIndex(self, cellIndex);
            if (!GridHelper.GetIndexForCoordinates(coordinates.x, coordinates.y, self.Width, self.Height, self.TotalCells, out int index)) {
                return false; // inlined in native
            }
            PathNode node = PathGrid.__f_m_nodes(self.PathGrid)[index];
            if (!node.IsPathableType(pathFilter)) return false;
            if (!a_ignoreIdleCheck && !self.CanIdleAtIndex(index)) return false;
            posOut = node.LevelPosition;
            return true;
        }

        // GridHelper.GetGridCoordinatesAtIndex as inlined in the two methods above (Vector2Int.zero past the last cell).
        static Vector2Int CoordinatesAtIndex(Grid2D a_grid, int a_index) {
            if (a_index >= a_grid.TotalCells) return Vector2Int.zero;
            int y = Mathf.FloorToInt((float)a_index / (float)a_grid.Width);
            return new Vector2Int(a_index - y * a_grid.Width, y);
        }

        // ================================================================ ZonedPropActorType.GetZonesAtPosition (leaves)

        // Every zone actor (ZonedPropActorType) registered in the cell; optionally only construction zones, optionally
        // followed through transitions (TransitionManager.AddLinkedZones).
        [Restores(ZONED, "GetZonesAtPosition")]
        public static void Zoned_GetZonesAtPosition(Vector2Int a_coords, LevelData.Level a_level, bool a_includeLinkedZones, ref HashSet<int> a_zones,
            bool a_constructionZonesOnly) {
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[a_level.LevelIndex];
            if (!grid.TryGetCellAtCoord(a_coords, out GridCell cell)) return;
            foreach (int actorId in cell.Actors) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                if (!(Actor.__f_m_actorType(actor) is ZonedPropActorType)) continue;
                if (a_constructionZonesOnly) {
                    ZoneModule.Component zoneC = ZoneModule.Component.Components.Get(actorId);
                    if (!ZoneModule.__f_m_isConstructionZone(zoneC.Source)) continue;
                }
                a_zones.Add(actorId);
                if (a_includeLinkedZones) {
                    RuntimeDataManager.Instance.TryGetModule(out TransitionManager transitions);
                    transitions.AddLinkedZones(actorId, ref a_zones);
                }
            }
        }

        [Restores(ZONED, "GetZonesAtPosition")]
        public static void Zoned_GetZonesAtLevelPosition(LE_LevelPosition a_gridPosition, bool a_includeLinkedZones, ref HashSet<int> a_zones,
            bool a_constructionZonesOnly) {
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[LevelIndexOf(ref a_gridPosition)];
            Vector3 world = a_gridPosition.WorldPosition;
            // WorldToGridCoordinates with clamping, inlined in native
            int x = Mathf.Clamp(Mathf.FloorToInt(world.x), 0, grid.Width - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(world.z), 0, grid.Height - 1);
            ZonedPropActorType.GetZonesAtPosition(new Vector2Int(x, y), LE_LevelPosition.__f_m_level(ref a_gridPosition), a_includeLinkedZones,
                ref a_zones, a_constructionZonesOnly);
        }

        // ================================================================ FloatRange (leaf)

        // Min / Max are put in order (Validate, inlined), then a float in [Min - 1e-5, Max + 1e-5) from the generator.
        [Restores("Core.Types.FloatRange", "RandomInRange_IncludeToNearestFloat")]
        public static float FloatRange_RandomInRange_IncludeToNearestFloat(ref FloatRange self, Rando a_rando) {
            if (self.Min > self.Max) {
                float min = self.Max;
                self.Max = self.Min;
                self.Min = min;
            }
            float lower = self.Min - 1E-05f;
            return a_rando.NextFloat(lower, self.Max + 1E-05f); // inlined in native
        }
    }

    // Variable definitions of the idle-wander blackboard: what Blackboard / Blackboard.Instance (RestoredLogicCore.cs)
    // need to create per-logic variable instances (Variable.GetInstance) and per-group overrides (Variable.GetExposed).
    // The read side (VariableRef.GetValue, ExposedVariable.GetValue, VariableInstance.Value) is in
    // RestoredRoutingComponent.cs.
    public static class RestoredLogicElementsVars {
        const string V = "Core.GameLogic.Variables.Variable";
        const string VI1 = "Core.GameLogic.Variables.VariableInstance`1";
        const string VINT = "Core.GameLogic.Variables.Types.VariableInt";
        const string VFR = "Core.GameLogic.Variables.Types.VariableFloatRange";
        const string VLF = "Core.GameLogic.Variables.Types.VariableLocateFlags";
        const string VLP = "Core.GameLogic.Variables.Types.VariableLevelPosition";
        const string VACT = "Core.GameLogic.Variables.Types.VariableActor";
        const string VSC = "Core.GameLogic.Variables.Types.VariableStorageComponent";
        const string VAC2 = "Core.GameLogic.Variables.Types.VariableActorComponent`2";

        // ---- base classes ----

        // A fresh random guid (Guid.NewGuid().GetHashCode(), both inlined in native); deserialisation overwrites it
        // for variables that come from assets.
        [Restores(V, ".ctor")]
        public static void Variable_Ctor(Variable self) {
            Variable.__f_m_guid(self) = Guid.NewGuid().GetHashCode();
        }

        [Restores(VI1, ".ctor")]
        public static void VariableInstanceT_Ctor<T>(VariableInstance<T> self, Variable<T> a_variable, T a_value) {
            VariableInstance<T>.__f_m_variable(self) = a_variable;
            VariableInstance<T>.__f_m_value(self) = a_value;
        }

        // The Exposed / Instance / Ref constructors below redo the base-class work: the placeholder constructors chain
        // to the base constructor with default arguments.
        static void InitExposed<T>(ExposedVariable<T> a_exposed, Variable<T> a_variable) {
            ExposedVariable.__f_m_guid(a_exposed) = Variable.__f_m_guid(a_variable);
            ExposedVariable<T>.__f_m_value(a_exposed) = Variable<T>.__f_m_value(a_variable);
        }

        static void InitRef<T>(VariableRef<T> a_ref, int a_guid, T a_value) {
            VariableRef.__f_m_guid(a_ref) = a_guid;
            VariableRef<T>.__f_m_value(a_ref) = a_value;
        }

        // ---- VariableInt ----

        [Restores(VINT, "GetExposed")]
        public static ExposedVariable VariableInt_GetExposed(VariableInt self) {
            var exposed = new VariableInt.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(VINT, "GetInstance")]
        public static IVariableInstance VariableInt_GetInstance(VariableInt self) => new VariableInt.Instance(self, Variable<int>.__f_m_value(self));

        [Restores(VINT + "/Instance", ".ctor")]
        public static void VariableIntInstance_Ctor(VariableInt.Instance self, Variable<int> a_variable, int a_value) =>
            VariableInstanceT_Ctor(self, a_variable, a_value);

        [Restores(VINT + "/Instance", "Serialize")]
        public static void VariableIntInstance_Serialize(VariableInt.Instance self, Serializer a_serializer) => a_serializer.SerializeClass(self);

        [Restores(VINT + "/Instance", "SerializeChild")]
        public static void VariableIntInstance_SerializeChild(VariableInt.Instance self, Serializer a_serializer) =>
            a_serializer.AddInt(14, ref VariableInstance<int>.__f_m_value(self), 0);

        [Restores(VINT + "/Ref", ".ctor")]
        public static void VariableIntRef_Ctor(VariableInt.Ref self, int a_guid, int a_value) => InitRef(self, a_guid, a_value);

        // ---- VariableFloatRange ----

        [Restores(VFR, "GetExposed")]
        public static ExposedVariable VariableFloatRange_GetExposed(VariableFloatRange self) {
            var exposed = new VariableFloatRange.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(VFR, "GetInstance")]
        public static IVariableInstance VariableFloatRange_GetInstance(VariableFloatRange self) =>
            new VariableFloatRange.Instance(self, Variable<FloatRange>.__f_m_value(self));

        [Restores(VFR + "/Instance", ".ctor")]
        public static void VariableFloatRangeInstance_Ctor(VariableFloatRange.Instance self, Variable<FloatRange> a_variable, FloatRange a_value) =>
            VariableInstanceT_Ctor(self, a_variable, a_value);

        [Restores(VFR + "/Instance", "Serialize")]
        public static void VariableFloatRangeInstance_Serialize(VariableFloatRange.Instance self, Serializer a_serializer) =>
            a_serializer.SerializeClass(self);

        [Restores(VFR + "/Instance", "SerializeChild")]
        public static void VariableFloatRangeInstance_SerializeChild(VariableFloatRange.Instance self, Serializer a_serializer) =>
            a_serializer.AddChildSerialize(14, ref VariableInstance<FloatRange>.__f_m_value(self)); // inlined in native

        [Restores(VFR + "/Ref", ".ctor")]
        public static void VariableFloatRangeRef_Ctor(VariableFloatRange.Ref self, int a_guid, FloatRange a_value) => InitRef(self, a_guid, a_value);

        // ---- VariableLocateFlags ----

        [Restores(VLF, "GetExposed")]
        public static ExposedVariable VariableLocateFlags_GetExposed(VariableLocateFlags self) {
            var exposed = new VariableLocateFlags.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(VLF, "GetInstance")]
        public static IVariableInstance VariableLocateFlags_GetInstance(VariableLocateFlags self) =>
            new VariableLocateFlags.Instance(self, Variable<ActorLocations.LocateFlagOption>.__f_m_value(self));

        [Restores(VLF + "/Instance", ".ctor")]
        public static void VariableLocateFlagsInstance_Ctor(VariableLocateFlags.Instance self, Variable<ActorLocations.LocateFlagOption> a_variable,
            ActorLocations.LocateFlagOption a_value) => VariableInstanceT_Ctor(self, a_variable, a_value);

        [Restores(VLF + "/Instance", "Serialize")]
        public static void VariableLocateFlagsInstance_Serialize(VariableLocateFlags.Instance self, Serializer a_serializer) =>
            a_serializer.SerializeClass(self);

        [Restores(VLF + "/Instance", "SerializeChild")]
        public static void VariableLocateFlagsInstance_SerializeChild(VariableLocateFlags.Instance self, Serializer a_serializer) =>
            a_serializer.AddChildSerialize(14, ref VariableInstance<ActorLocations.LocateFlagOption>.__f_m_value(self)); // inlined in native

        [Restores(VLF + "/Ref", ".ctor")]
        public static void VariableLocateFlagsRef_Ctor(VariableLocateFlags.Ref self, int a_guid, ActorLocations.LocateFlagOption a_value) =>
            InitRef(self, a_guid, a_value);

        // ---- VariableLevelPosition ----

        [Restores(VLP, "GetExposed")]
        public static ExposedVariable VariableLevelPosition_GetExposed(VariableLevelPosition self) {
            var exposed = new VariableLevelPosition.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(VLP, "GetInstance")]
        public static IVariableInstance VariableLevelPosition_GetInstance(VariableLevelPosition self) =>
            new VariableLevelPosition.Instance(self, Variable<LE_LevelPosition>.__f_m_value(self));

        [Restores(VLP + "/Instance", ".ctor")]
        public static void VariableLevelPositionInstance_Ctor(VariableLevelPosition.Instance self, Variable<LE_LevelPosition> a_variable,
            LE_LevelPosition a_value) => VariableInstanceT_Ctor(self, a_variable, a_value);

        [Restores(VLP + "/Instance", "Serialize")]
        public static void VariableLevelPositionInstance_Serialize(VariableLevelPosition.Instance self, Serializer a_serializer) =>
            a_serializer.SerializeClass(self);

        // ---- VariableActor ----

        [Restores(VACT, "GetExposed")]
        public static ExposedVariable VariableActor_GetExposed(VariableActor self) {
            var exposed = new VariableActor.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(VACT, "GetInstance")]
        public static IVariableInstance VariableActor_GetInstance(VariableActor self) => new VariableActor.Instance(self, Variable<int>.__f_m_value(self));

        [Restores(VACT + "/Instance", ".ctor")]
        public static void VariableActorInstance_Ctor(VariableActor.Instance self, Variable<int> a_variable, int a_value) =>
            VariableInstanceT_Ctor(self, a_variable, a_value);

        [Restores(VACT + "/Instance", "Serialize")]
        public static void VariableActorInstance_Serialize(VariableActor.Instance self, Serializer a_serializer) => a_serializer.SerializeClass(self);

        [Restores(VACT + "/Instance", "SerializeChild")]
        public static void VariableActorInstance_SerializeChild(VariableActor.Instance self, Serializer a_serializer) =>
            a_serializer.AddInt(14, ref VariableInstance<int>.__f_m_value(self), 0);

        // ---- VariableStorageComponent / VariableActorComponent<TComponent, TData> ----

        [Restores(VSC, "GetExposed")]
        public static ExposedVariable VariableStorageComponent_GetExposed(VariableStorageComponent self) {
            var exposed = new VariableStorageComponent.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(VSC + "/Ref", ".ctor")]
        public static void VariableStorageComponentRef_Ctor(VariableStorageComponent.Ref self, int a_guid,
            ActorComponentGroup<StorageModule.Component> a_value) => InitRef(self, a_guid, a_value);

        [Restores(VAC2, "GetInstance")]
        public static IVariableInstance VariableActorComponent_GetInstance<TComponent, TData>(VariableActorComponent<TComponent, TData> self)
            where TComponent : IActorComponent, new() where TData : ActorComponentGroup<TComponent> =>
            new VariableActorComponent<TComponent, TData>.Instance(self, Variable<TData>.__f_m_value(self));

        [Restores(VAC2 + "/Instance", ".ctor")]
        public static void VariableActorComponentInstance_Ctor<TComponent, TData>(VariableActorComponent<TComponent, TData>.Instance self,
            Variable<TData> a_variable, TData a_value) where TComponent : IActorComponent, new() where TData : ActorComponentGroup<TComponent> =>
            VariableInstanceT_Ctor(self, a_variable, a_value);
    }

    // Conditional / looping variants of the sequential group (not used by the idle-wander group).
    // approx (both): base.X(...) calls on generic overrides have no generated __base_ accessor, so the restored base
    // bodies (RestoredNpcWander / RestoredLogicElements helpers) are called directly; native calls
    // LogicElementGroup::X non-virtually in the same places.
    public static class RestoredLogicElementsGroups {
        const string COND = "Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Conditional";
        const string WHILE = "Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_While";

        // UID.IsValid(), inlined in native: two non-zero halves.
        static bool IsValid(ref UID a_uid) {
            long[] data = UID.__f_m_data(ref a_uid);
            return data != null && data.Length == 2 && data[0] != 0 && data[1] != 0;
        }

        // ---- LogicElementGroup_Conditional: the children only run while Condition holds for (agent, owner) ----

        [Restores(COND, "GetLogicData")]
        public static ILogicStateData Conditional_GetLogicData(Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Conditional self) =>
            default(LE_GroupState);

        // No condition asset = always true.
        [Restores(COND, "CheckCondition")]
        public static bool Conditional_CheckCondition<T>(Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Conditional self, T a_owner)
            where T : ILogicOwner {
            if (self.Condition == null) return true;
            return self.Condition.Condition.Group.Evaluate(a_owner.Agent, a_owner.Owner);
        }

        [Restores(COND, "TrySetup")]
        public static bool Conditional_TrySetup<T>(Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Conditional self, T a_owner)
            where T : ILogicOwner {
            if (!self.CheckCondition(a_owner)) return true;
            return RestoredNpcWander.LogicElementGroup_TrySetup(self, a_owner);
        }

        [Restores(COND, "CanExecute")]
        public static bool Conditional_CanExecute<T>(Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Conditional self, T a_owner)
            where T : ILogicOwner {
            if (!self.CheckCondition(a_owner)) return true;
            return RestoredLogicElements.LogicElementGroup_CanExecute(self, a_owner);
        }

        [Restores(COND, "CanTerminateInternal")]
        public static bool Conditional_CanTerminateInternal<T>(Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Conditional self, T a_owner,
            LE_ExecState a_state) where T : ILogicOwner {
            if (!self.CheckCondition(a_owner)) return true;
            return RestoredLogicElements.LogicElementGroup_CanTerminateInternal(self, a_owner, a_state);
        }

        [Restores(COND, "ExecuteOnTerminate")]
        public static void Conditional_ExecuteOnTerminate<T>(Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Conditional self, T a_owner,
            LE_ExecState a_state) where T : ILogicOwner {
            if (self.CheckCondition(a_owner)) RestoredLogicElements.LogicElementGroup_ExecuteOnTerminate(self, a_owner, a_state);
        }

        // The condition is re-evaluated every tick: when it is (or becomes) false the group finishes successfully.
        [Restores(COND, "Execute")]
        public static bool Conditional_Execute<T>(Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Conditional self, T a_owner,
            TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            if (!self.CheckCondition(a_owner)) {
                a_success = true;
                return true;
            }
            // base.Execute, inlined in native
            ref LE_GroupState stateData = ref a_owner.Blackboard.GetStateDataRef<LE_GroupState>(LogicElementBase.__f_m_id(self));
            return LogicElementGroup.Execute(ref stateData, self, a_owner, a_time, out a_success);
        }

        // ---- LogicElementGroup_While: repeats the children while Condition holds (optional timeout in game minutes) ----

        // Field initialiser.
        [Restores(WHILE, ".ctor")]
        public static void While_Ctor(Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_While self) {
            self.Timeout = -1f;
        }

        [Restores(WHILE, "GetLogicData")]
        public static ILogicStateData While_GetLogicData(Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_While self) => default(LE_GroupState);

        [Restores(WHILE, "CheckCondition")]
        public static bool While_CheckCondition<T>(Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_While self, T a_owner) where T : ILogicOwner {
            if (self.Condition == null) return true;
            return self.Condition.Condition.Group.Evaluate(a_owner.Agent, a_owner.Owner);
        }

        [Restores(WHILE, "HasTimedOut")]
        public static bool While_HasTimedOut(Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_While self, LE_GroupState a_stateData) =>
            self.Timeout > 0f && a_stateData.ActiveTime >= self.Timeout;

        // Does not use the group phase machine: ActiveElementGUID alone tracks the iteration (invalid = between
        // iterations). Between iterations the loop ends (true, success) when the condition is false or the timeout has
        // passed; otherwise the first child becomes active. One child runs per tick; a failed child without
        // ContinueOnFail ends the loop (true, failure). After the last child every child's state is reset and the
        // next tick starts a new iteration. While looping the result is (false, a_success = true).
        [Restores(WHILE, "Execute")]
        public static bool While_Execute<T>(Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_While self, T a_owner,
            TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            ref LE_GroupState stateData = ref a_owner.Blackboard.GetStateDataRef<LE_GroupState>(LogicElementBase.__f_m_id(self));
            stateData.ActiveTime += Mathf.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).LastDeltaMinutes);
            List<LogicElementBase> elements = LogicElementGroup.__f_m_elements(self);
            if (!IsValid(ref stateData.ActiveElementGUID)) {
                // CheckCondition and HasTimedOut, both inlined in native
                if (!self.CheckCondition(a_owner) || self.HasTimedOut(stateData)) {
                    a_success = true;
                    return true;
                }
                if (elements.Count == 0) {
                    a_success = true;
                    return false;
                }
                stateData.ActiveElementGUID = LogicElementBase.__f_m_id(elements[0]);
            }
            int index = self.GetElementIndexWithGUID(stateData.ActiveElementGUID);
            if (index == -1) {
                a_success = false;
                return true;
            }
            LogicElementBase element = elements[index];
            // approx: rgctx-resolved bool(T, LocalTimeTicker, out bool) call on the child: read as Execute.
            if (!element.Execute(a_owner, a_time, out a_success)) {
                a_success = true;
                return false;
            }
            if (!a_success && !LogicElementBase.__f_m_continueOnFail(element)) {
                a_success = false;
                return true;
            }
            if (index + 1 < elements.Count) {
                stateData.ActiveElementGUID = LogicElementBase.__f_m_id(elements[index + 1]);
                a_success = true;
                return false;
            }
            stateData.ActiveElementGUID = UID.Invalid;
            self.ResetAllChildData(a_owner);
            a_success = true;
            return false;
        }
    }
}
