using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Actors.Wander;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Logic.Elements.Groups;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC.Traits;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using NPC_State = LogicElement_NPC_Wander.NPC_State;

namespace GGT.Recovery.States {
    // NPC wander driver, translated from native code:
    //  * LogicElement_NPC_Wander (the logic element that picks a vehicle / wander target and starts the path),
    //  * WanderModule.Component target list, WanderTargetModule, Trait_Wander, Trait_WanderDistance,
    //  * the tick side of the logic framework that runs an element once a LogicComponent exists:
    //    LogicSystem.TickInternal -> ExecuteLogic -> LogicElementGroup.Execute -> element.Execute,
    //    with the state-data plumbing (Blackboard.Instance state dictionary, LogicElementBase`1.GetStateDataRef).
    // Not here (still placeholders): everything that CREATES a LogicComponent (ScheduleSystem, ActionsSystem,
    // LogicSystem.Execute / TrySetupLogic, LogicComponent..ctor, Blackboard.Instance.InitLogicData) and
    // LogicSystem.OnLogicComplete / Terminate*.
    public static class RestoredNpcWander {
        const string W = "LogicElement_NPC_Wander";
        const string WSD = "LogicElement_NPC_Wander/StateData";
        const string WC = "Core.Actors.Wander.WanderModule/Component";
        const string WT = "Core.Actors.Wander.WanderModule/Component/WanderTarget";
        const string LS = "Core.Sim.Systems.LogicSystem";
        const string LC = "Core.Actors.Components.LogicComponent";
        const string LEB = "Core.GameLogic.Logic.Elements.LogicElementBase";
        const string LEB1 = "Core.GameLogic.Logic.Elements.LogicElementBase`1";
        const string LEG = "Core.GameLogic.Logic.Elements.LogicElementGroup";
        const string BBI = "Core.GameLogic.Blackboard/Instance";
        const string LG = "Core.GameLogic.LogicGroup";

        // ================================================================ LogicElement_NPC_Wander

        // Field initialiser (the element is created by Unity's SerializeReference deserialisation).
        [Restores(W, ".ctor")]
        public static void Wander_Ctor(LogicElement_NPC_Wander self) {
            LogicElement_NPC_Wander.__f_m_actorsCache(self) = new List<int>();
        }

        [Restores(W, "CanExecute")]
        public static bool Wander_CanExecute<T>(LogicElement_NPC_Wander self, T a_owner) where T : ILogicOwner => true;

        [Restores(W, "CanTerminateInternal")]
        public static bool Wander_CanTerminateInternal<T>(LogicElement_NPC_Wander self, T a_owner, LogicElementBase.ExecutionState a_state)
            where T : ILogicOwner => false;

        [Restores(W, "SetState")]
        public static void Wander_SetState<T>(LogicElement_NPC_Wander self, T a_owner, NPC_State a_state, int a_targetActorId, NPC_State a_nextNPCState)
            where T : ILogicOwner {
            ref LogicElement_NPC_Wander.StateData state = ref self.GetStateDataRef(a_owner);
            state.TargetActorId = a_targetActorId;
            state.NPCState = a_state;
            state.NextNPCState = a_nextNPCState;
        }

        [Restores(W, "InitState")]
        public static void Wander_InitState<T>(LogicElement_NPC_Wander self, T a_owner) where T : ILogicOwner {
            ref LogicElement_NPC_Wander.StateData state = ref self.GetStateDataRef(a_owner);
            if (!state.Started) {
                state.NPCState = NPC_State.FIND_VEHICLE;
                state.Started = true;
            }
        }

        // Never completes (always returns false with a_success = false); the state machine keeps stepping
        // within one tick for as long as a step reports that it changed state.
        [Restores(W, "Execute")]
        public static bool Wander_Execute<T>(LogicElement_NPC_Wander self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int npcActorId = a_owner.Agent;
            self.InitState(a_owner); // inlined in native
            bool stepped;
            do {
                // approx: native reads a copy of the state here, (StateData)a_owner.Blackboard.m_logicStateData[ID]
                // (inlined Blackboard.Instance.GetStateData + unbox); reading through the ref gives the same value.
                switch (self.GetStateDataRef(a_owner).NPCState) {
                    case NPC_State.FIND_VEHICLE:
                        stepped = self.UpdateFindVehicle(npcActorId, a_owner);
                        break;
                    case NPC_State.MOVE_TO_VEHICLE:
                    case NPC_State.MOVE_TO_WANDER_TARGET:
                        stepped = self.UpdateMoveToTarget(npcActorId, a_owner);
                        break;
                    case NPC_State.WAIT_FOR_MOVE_TO_VEHICLE:
                        stepped = self.UpdateWaitForMoveToTarget(npcActorId, a_owner, new Action<int, int>(VehicleSystem.AttachDriver));
                        break;
                    case NPC_State.FIND_WANDER_TARGET:
                        stepped = self.UpdateFindWanderTarget(npcActorId, a_owner);
                        break;
                    case NPC_State.WAIT_FOR_MOVE_TO_WANDER_TARGET:
                        stepped = self.UpdateWaitForMoveToTarget(npcActorId, a_owner, null);
                        break;
                    default: // NONE, WAIT
                        stepped = false;
                        break;
                }
            } while (stepped);
            a_success = false;
            return false;
        }

        // Waits for the mover's path (the vehicle when driving, else the NPC) to finish, then goes back to
        // FIND_WANDER_TARGET. Always returns false (ends the Execute loop for this tick).
        [Restores(W, "UpdateWaitForMoveToTarget")]
        public static bool Wander_UpdateWaitForMoveToTarget<T>(LogicElement_NPC_Wander self, int a_npcActorId, T a_owner, Action<int, int> OnMoveToTargetCompletion)
            where T : ILogicOwner {
            VehicleDriverModule.Component driverC = VehicleDriverModule.Component.Components.Get(a_npcActorId);
            int moverId = VehicleDriverModule.Component.__f_m_isDriving(ref driverC) ? driverC.VehicleActorId : a_npcActorId;
            PathingComponent pathingC = PathingComponent.Components.Get(moverId);
            if (!pathingC.IsMoveInProgress) {
                OnMoveToTargetCompletion?.Invoke(driverC.VehicleActorId, a_npcActorId);
                self.SetState(a_owner, NPC_State.FIND_WANDER_TARGET, 0, NPC_State.NONE); // inlined in native
            }
            return false;
        }

        // Issues the move request: writes a new destination (current position -> target actor position) into the
        // mover's PathingComponent with IsMoveInProgress = true; MoveSystem picks it up from there.
        [Restores(W, "UpdateMoveToTarget")]
        public static bool Wander_UpdateMoveToTarget<T>(LogicElement_NPC_Wander self, int npcActorId, T a_owner) where T : ILogicOwner {
            VehicleDriverModule.Component driverC = VehicleDriverModule.Component.Components.Get(npcActorId);
            ref LogicElement_NPC_Wander.StateData state = ref self.GetStateDataRef(a_owner);
            PositionModule.Component targetPosC = PositionModule.Component.Components.Get(state.TargetActorId);
            int moverId = VehicleDriverModule.Component.__f_m_isDriving(ref driverC) ? driverC.VehicleActorId : npcActorId;
            PositionModule.Component moverPosC = PositionModule.Component.Components.Get(moverId);
            PathingComponent pathingC = PathingComponent.Components.Get(moverId);
            // PathingComponent.SetNewDestination(from, to) with the default path filters, inlined in native
            pathingC.IsMoveInProgress = true;
            pathingC.LastResultStatus = default;
            pathingC.From = PositionModule.Component.__f_m_levelPosition(ref moverPosC);
            pathingC.To = PositionModule.Component.__f_m_levelPosition(ref targetPosC);
            pathingC.Path = new List<LevelPosition>();
            pathingC.StepIndex = 0;
            pathingC.m_hasDestinationLookAt = false;
            pathingC.OverridePathFilter = default;
            pathingC.OverridePathFilterEndGoal = default;
            PathingComponent.Components.Commit(pathingC, true);
            ref LogicElement_NPC_Wander.StateData next = ref self.GetStateDataRef(a_owner);
            next.NPCState = next.NextNPCState;
            next.TargetActorId = 0;
            next.NextNPCState = NPC_State.NONE;
            return true;
        }

        // Picks a random actor that has a position (not the NPC itself, not its vehicle, not a zoned prop) and
        // heads for it. Returns false (retry next tick) when nothing qualifies.
        [Restores(W, "UpdateFindWanderTarget")]
        public static bool Wander_UpdateFindWanderTarget<T>(LogicElement_NPC_Wander self, int a_npcActorId, T a_owner) where T : ILogicOwner {
            List<int> cache = LogicElement_NPC_Wander.__f_m_actorsCache(self);
            cache.Clear();
            PositionModule.Component.Components.GetActors(cache);
            int vehicleId = 0;
            VehicleDriverModule.Component driverC = VehicleDriverModule.Component.Components.Get(a_npcActorId);
            if (driverC.VehicleActorId > 0) vehicleId = driverC.VehicleActorId;
            int start = Rando.transitory.Next(0, cache.Count);
            Actor found = null;
            for (int i = 0; i < cache.Count; i++) {
                if (found != null) break;
                int id = cache[(start + i) % cache.Count];
                if (id == a_npcActorId || id == vehicleId) continue;
                if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) {
                    if (!(Actor.__f_m_actorType(actor) is ZonedPropActorType)) found = actor;
                }
            }
            if (found == null) return false;
            self.SetState(a_owner, NPC_State.MOVE_TO_WANDER_TARGET, Actor.__f_m_id(found), NPC_State.WAIT_FOR_MOVE_TO_WANDER_TARGET); // inlined
            return true;
        }

        // Uses the vehicle the NPC already has, else reserves the nearest free vehicle; without one it goes
        // straight to FIND_WANDER_TARGET (on foot). Always returns true.
        [Restores(W, "UpdateFindVehicle")]
        public static bool Wander_UpdateFindVehicle<T>(LogicElement_NPC_Wander self, int npcActorId, T a_owner) where T : ILogicOwner {
            VehicleDriverModule.Component driverC = VehicleDriverModule.Component.Components.Get(npcActorId);
            if (driverC.VehicleActorId > 0) {
                self.SetState(a_owner, NPC_State.MOVE_TO_VEHICLE, driverC.VehicleActorId, NPC_State.WAIT_FOR_MOVE_TO_VEHICLE);
                return true;
            }
            float bestSqrDistance = float.MaxValue;
            PositionModule.Component npcPosC = PositionModule.Component.Components.Get(npcActorId);
            // approx: native goes through the PositionModule.Components / VehicleModule.Components static getters,
            // which return these same static collections.
            Vector3 npcPos = PositionModule.Component.__f_m_levelPosition(ref npcPosC).WorldPosition; // inlined getter
            int bestVehicleId = -1;
            List<int> cache = LogicElement_NPC_Wander.__f_m_actorsCache(self);
            cache.Clear();
            VehicleModule.Component.Components.GetActors(cache);
            foreach (int vehicleId in cache) {
                if (!VehicleModule.Component.Components.TryGet(vehicleId, out VehicleModule.Component vehicleC)) continue;
                if (vehicleC.DriverActorId != 0) continue;
                if (!vehicleC.CanAttachDriver(vehicleId)) continue;
                PositionModule.Component.Components.TryGet(vehicleId, out PositionModule.Component vehiclePosC);
                Vector3 delta = PositionModule.Component.__f_m_levelPosition(ref vehiclePosC).WorldPosition - npcPos;
                float sqrDistance = delta.x * delta.x + delta.y * delta.y + delta.z * delta.z;
                if (bestSqrDistance > sqrDistance) {
                    bestSqrDistance = sqrDistance;
                    bestVehicleId = vehicleId;
                }
            }
            if (bestVehicleId <= 0) {
                self.SetState(a_owner, NPC_State.FIND_WANDER_TARGET, 0, NPC_State.NONE);
                return true;
            }
            driverC.VehicleActorId = bestVehicleId;
            VehicleDriverModule.Component.Components.Commit(driverC, true);
            VehicleModule.Component.Components.TryGet(bestVehicleId, out VehicleModule.Component bestVehicleC);
            bestVehicleC.DriverActorId = npcActorId;
            VehicleModule.Component.Components.Commit(bestVehicleC, true);
            self.SetState(a_owner, NPC_State.MOVE_TO_VEHICLE, bestVehicleId, NPC_State.WAIT_FOR_MOVE_TO_VEHICLE);
            return true;
        }

        [Restores(WSD, "Serialize")]
        public static void WanderState_Serialize(ref LogicElement_NPC_Wander.StateData self, Serializer a_serializer) =>
            a_serializer.SerializeStruct(ref self);

        [Restores(WSD, "SerializeChild")]
        public static void WanderState_SerializeChild(ref LogicElement_NPC_Wander.StateData self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Started, false);
            a_serializer.AddEnum(14, ref self.NPCState, NPC_State.NONE);
            a_serializer.AddInt(14, ref self.TargetActorId, 0);
            a_serializer.AddEnum(14, ref self.NextNPCState, NPC_State.NONE);
        }

        // ================================================================ WanderModule.Component / WanderTargetModule

        [Restores(WC, "SerializeChild")]
        public static void WanderC_SerializeChild(ref WanderModule.Component self, Serializer a_serializer) {
            a_serializer.AddChildList(14, ref WanderModule.Component.__f_Targets(ref self),
                Serializer.__f_m_isReading(a_serializer) ? new List<WanderModule.Component.WanderTarget>() : null);
            a_serializer.AddListInt(14, ref self.LastWanderTargets, Serializer.__f_m_isReading(a_serializer) ? new List<int>() : null);
        }

        [Restores(WC, "GetOrModifyTarget")]
        public static void WanderC_GetOrModifyTarget(ref WanderModule.Component self, int a_id, int a_range) {
            ref List<WanderModule.Component.WanderTarget> targets = ref WanderModule.Component.__f_Targets(ref self);
            if (targets == null) targets = new List<WanderModule.Component.WanderTarget>();
            for (int i = 0; i < targets.Count; i++) {
                WanderModule.Component.WanderTarget target = targets[i];
                if (target.Id == a_id) {
                    target.Range = a_range;
                    targets[i] = target;
                    return;
                }
            }
            targets.Add(new WanderModule.Component.WanderTarget {
                Range = a_range,
                Id = a_id,
                Type = SingletonManager<ActorManager>.Instance.GetActorType(a_id),
            });
        }

        [Restores(WC, "ClearWanderTarget")]
        public static bool WanderC_ClearWanderTarget(ref WanderModule.Component self, int a_id) {
            List<WanderModule.Component.WanderTarget> targets = WanderModule.Component.__f_Targets(ref self);
            if (targets == null) return false;
            bool removed = false;
            for (int i = targets.Count - 1; i >= 0; i--) {
                if (targets[i].Id == a_id) {
                    targets.RemoveAt(i);
                    removed = true;
                }
            }
            return removed;
        }

        [Restores(WC, "AddWanderTarget")]
        public static void WanderC_AddWanderTarget(int a_agent, int a_id, int a_range) {
            if (WanderModule.Component.Components.TryGet(a_agent, out WanderModule.Component wanderC)) {
                wanderC.GetOrModifyTarget(a_id, a_range);
                wanderC.Commit(true);
            }
        }

        [Restores(WC, "TryGetWanderTarget")]
        public static bool WanderC_TryGetWanderTarget(int a_agent, out WanderModule.Component.WanderTarget a_target) {
            a_target = default;
            if (!WanderModule.Component.Components.TryGet(a_agent, out WanderModule.Component wanderC)) return false;
            return Rando.transitory.TryGetRandomElement(WanderModule.Component.__f_Targets(ref wanderC), out a_target); // inlined in native
        }

        [Restores(WC, "ClearWanderTarget")]
        public static void WanderC_ClearWanderTargetStatic(int a_agent, int a_id) {
            if (WanderModule.Component.Components.TryGet(a_agent, out WanderModule.Component wanderC) && wanderC.ClearWanderTarget(a_id)) {
                wanderC.Commit(true);
            }
        }

        [Restores(WC, "ClearAllWanderTargets")]
        public static void WanderC_ClearAllWanderTargets(int a_agent) {
            if (!WanderModule.Component.Components.TryGet(a_agent, out WanderModule.Component wanderC)) return;
            List<WanderModule.Component.WanderTarget> targets = WanderModule.Component.__f_Targets(ref wanderC);
            if (targets == null) return;
            targets.Clear();
            wanderC.Commit(true);
        }

        [Restores(WT, "Serialize")]
        public static void WanderTarget_Serialize(ref WanderModule.Component.WanderTarget self, Serializer a_serializer) =>
            a_serializer.SerializeStruct(ref self);

        [Restores(WT, "SerializeChild")]
        public static void WanderTarget_SerializeChild(ref WanderModule.Component.WanderTarget self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.Range, 0);
            a_serializer.AddInt(14, ref self.Id, 0);
            a_serializer.AddSO(14, ref self.Type, null);
        }

        [Restores("Core.Actors.Wander.WanderTargetModule", ".ctor")]
        public static void WanderTargetModule_Ctor(WanderTargetModule self) {
            self.Name = "Wander Target";
        }

        [Restores("Core.Actors.Wander.WanderTargetModule", "get_Id")]
        public static string WanderTargetModule_Id(WanderTargetModule self) => self.Name;

        // ================================================================ traits

        // Collects every actor whose type is listed by one of the actor's Trait_Wander entries.
        // Trait.HasTraitInternal (RuntimeTraitData) is still a placeholder: until it is restored this returns false.
        [Restores("Core.NPC.Traits.Trait_Wander", "HasWanderTargets")]
        public static bool Trait_Wander_HasWanderTargets(int a_actorId, ref List<int> a_targets) {
            using (ThreadSafeListPool<Trait_Wander>.Get(out List<Trait_Wander> traits)) {
                if (!Trait.HasTraitInternal(a_actorId, ref traits)) return false;
                using (ThreadSafeHashSetPool<ActorType>.Get(out HashSet<ActorType> types)) {
                    foreach (Trait_Wander trait in traits) {
                        ActorType[] targetTypes = Trait_Wander.__f_m_targetTypes(trait);
                        if (targetTypes == null) continue;
                        for (int i = 0; i < targetTypes.Length; i++) types.Add(targetTypes[i]); // ListExtensions.AddAll, inlined
                    }
                    if (types.Count == 0) return false;
                    foreach (ActorType type in types) {
                        if (SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(type, out HashSet<int> ids)) {
                            a_targets.AddUnique(ids);
                        }
                    }
                    return a_targets.Count > 0;
                }
            }
        }

        // First Trait_WanderDistance with a positive multiplier; -1 when the actor has none.
        [Restores("Core.NPC.Traits.Trait_WanderDistance", "TryGetDistance")]
        public static bool Trait_WanderDistance_TryGetDistance(int a_owner, out float a_distance) {
            a_distance = -1f;
            using (ThreadSafeListPool<Trait_WanderDistance>.Get(out List<Trait_WanderDistance> traits)) {
                if (!Trait.HasTraitInternal(a_owner, ref traits)) return false;
                foreach (Trait_WanderDistance trait in traits) {
                    float multiplier = Trait_WanderDistance.__f_m_distanceMultiplier(trait);
                    if (multiplier > 0f) {
                        a_distance = multiplier;
                        return true;
                    }
                }
                return false;
            }
        }

        // Leaf dependencies (Core.Tools.Extensions.ListExtensions), used by Trait_Wander.HasWanderTargets.
        [Restores("Core.Tools.Extensions.ListExtensions", "AddUnique")]
        public static void ListExtensions_AddUnique<T>(List<T> a_list, T a_value) {
            if (!a_list.Contains(a_value)) a_list.Add(a_value);
        }

        [Restores("Core.Tools.Extensions.ListExtensions", "AddUnique")]
        public static void ListExtensions_AddUniqueRange<T>(List<T> a_list, IEnumerable<T> a_value) {
            foreach (T value in a_value) {
                if (!a_list.Contains(value)) a_list.Add(value);
            }
        }

        // ================================================================ LogicSystem (tick side)

        // The placeholder ctor chains to SimSystem..ctor(null): redo the base work with the native id.
        [Restores(LS, ".ctor")]
        public static void LogicSystem_Ctor(LogicSystem self) {
            SimSystem.__bf_Id(self) = "Logic";
            self.ProfileMarker = new Unity.Profiling.ProfilerMarker("Logic System");
        }

        [Restores(LS, ".cctor")]
        public static void LogicSystem_Cctor() {
            LogicSystem.OnScheduledLogicTerminated = new Callback<int, int>();
        }

        // Runs every running logic (one logic actor per LogicComponent) once per tick, on the main thread.
        [Restores(LS, "TickInternal")]
        public static void LogicSystem_TickInternal(LogicSystem self) {
            self.Data.ActorCache.Clear();
            LogicComponent.Components.GetActors(self.Data.ActorCache);
            foreach (int logicActorId in self.Data.ActorCache) {
                self.ExecuteLogic(logicActorId);
            }
            LogicElementGroup_Interact.RemoveOldRouteValidates();
            LogicSystem.DestroyDeferredActors();
            Blackboard.Instance.TryReturnToPool();
        }

        [Restores(LS, "ExecuteLogic")]
        public static void LogicSystem_ExecuteLogic(LogicSystem self, int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor _)) return;
            LogicComponent.Components.TryGet(a_actorId, out LogicComponent logicC);
            LogicElementGroup group = logicC.VariableGroup.Group.BaseGroup; // getter inlined in native
            TimeManager.LocalTimeTicker time = self.Data.LocalTime;
            if (group.Execute(logicC, time, out bool success)) {
                self.OnLogicComplete(a_actorId, success, TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime));
            }
        }

        // ================================================================ LogicComponent

        [Restores(LC, ".cctor")]
        public static void LogicComponent_Cctor() {
            var collection = new ComponentCollection<LogicComponent>();
            collection.SerializedComponentId = (Core.Networking.SerializedComponentId)(-1);
            LogicComponent.Components = collection;
        }

        [Restores(LC, "get_SystemType")]
        public static Type LogicComponent_SystemType(ref LogicComponent self) => typeof(LogicComponent);

        [Restores(LC, "get_ComponentId")]
        public static string LogicComponent_ComponentId(ref LogicComponent self) => "LogicComponent";

        [Restores(LC, "TryGet")]
        public static bool LogicComponent_TryGet(ref LogicComponent self, int a_actorId) => LogicComponent.Components.TryGet(a_actorId, out self);

        [Restores(LC, "Remove")]
        public static void LogicComponent_Remove(ref LogicComponent self, int a_actorId) => LogicComponent.Components.Remove(a_actorId);

        [Restores(LC, "Add")]
        public static void LogicComponent_Add(ref LogicComponent self, int a_actorId, bool a_replaceIfExists) =>
            LogicComponent.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(LC, "Commit")]
        public static void LogicComponent_Commit(ref LogicComponent self, bool a_triggerChangeEvent) =>
            LogicComponent.Components.Commit(self, a_triggerChangeEvent);

        [Restores(LC, "TryGetInChildren")]
        public static bool LogicComponent_TryGetInChildren(ref LogicComponent self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = LogicComponent.Components.TryGetInChildren(a_parentId, out LogicComponent child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(LC, "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> LogicComponent_GetComponentsCopy(ref LogicComponent self) =>
            ComponentCollection<LogicComponent>.GetComponentsCopy(LogicComponent.Components);

        [Restores(LC, "WriteComponents")]
        public static void LogicComponent_WriteComponents(ref LogicComponent self, Serializer a_serializer, int a_version) =>
            ComponentCollection<LogicComponent>.WriteComponents(LogicComponent.Components, a_serializer, a_version);

        [Restores(LC, "SetComponents")]
        public static void LogicComponent_SetComponents(ref LogicComponent self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<LogicComponent>.SetComponents(LogicComponent.Components, a_components);

        [Restores(LC, "ClearComponents")]
        public static void LogicComponent_ClearComponents(ref LogicComponent self) => LogicComponent.Components.ClearComponents();

        [Restores(LC, "Dispose")]
        public static void LogicComponent_Dispose(ref LogicComponent self) => self.Commit(true);

        [Restores(LC, "Serialize")]
        public static void LogicComponent_Serialize(ref LogicComponent self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(LC, "get_LogicComponentId")]
        public static int LogicComponent_LogicComponentId(ref LogicComponent self) => self.ActorId;

        [Restores(LC, "get_IsAdditive")]
        public static bool LogicComponent_IsAdditive(ref LogicComponent self) => self.VariableGroup.IsAdditive;

        [Restores(LC, "MarkToDestroy")]
        public static void LogicComponent_MarkToDestroy(int a_logicId) {
            LogicComponent logicC = LogicComponent.Components.Get(a_logicId);
            logicC.DestroyOwnerOnComplete = true;
            LogicComponent.Components.Commit(logicC, true);
        }

        [Restores(LC, "Release")]
        public static void LogicComponent_Release(ref LogicComponent self) {
            if (self.Blackboard != null) self.Blackboard.ReturnToPool();
        }

        [Restores(LC, "Core.GameLogic.ILogicOwner.get_Blackboard")]
        public static Blackboard.Instance LogicComponent_Owner_Blackboard(ref LogicComponent self) => self.Blackboard;

        [Restores(LC, "Core.GameLogic.ILogicOwner.get_Debugging")]
        public static bool LogicComponent_Owner_Debugging(ref LogicComponent self) => self.VariableGroup.Debug;

        [Restores(LC, "Core.GameLogic.ILogicOwner.get_Source")]
        public static LogicGroup.VariableGroup LogicComponent_Owner_Source(ref LogicComponent self) => self.VariableGroup;

        [Restores(LC, "Core.GameLogic.ILogicOwner.get_SourceGUID")]
        public static int LogicComponent_Owner_SourceGUID(ref LogicComponent self) => self.SourceGUID;

        [Restores(LC, "Core.GameLogic.ILogicOwner.get_Owner")]
        public static int LogicComponent_Owner_Owner(ref LogicComponent self) => self.SourceActor;

        [Restores(LC, "Core.GameLogic.ILogicOwner.get_Agent")]
        public static int LogicComponent_Owner_Agent(ref LogicComponent self) => self.AgentActor;

        [Restores(LC, "Core.GameLogic.ILogicOwner.get_Parent")]
        public static int LogicComponent_Owner_Parent(ref LogicComponent self) => self.ParentActor;

        // ================================================================ LogicGroup

        [Restores(LG, "get_BaseGroup")]
        public static LogicElementGroup LogicGroup_BaseGroup(LogicGroup self) => self.m_collection.Group;

        [Restores(LG, "get_Blackboard")]
        public static Blackboard LogicGroup_Blackboard(LogicGroup self) => self.m_blackboard;

        [Restores(LG, "get_CanTerminate")]
        public static bool LogicGroup_CanTerminate(LogicGroup self) => self.m_canTerminate == LogicGroup.ETerminateState.Yes;

        // ================================================================ Blackboard.Instance (element state data)

        [Restores(BBI, "GetStateData")]
        public static ILogicStateData BlackboardInstance_GetStateData(Blackboard.Instance self, UID a_guid) {
            if (Blackboard.Instance.__f_m_group(self) == null) {
                Debug.LogException(new SystemException("BB: Should not be getting state data (" + a_guid.ToStringSwapEndianness() + ") when group is null!!"));
            }
            return Blackboard.Instance.__f_m_logicStateData(self)[a_guid];
        }

        // Reference into the boxed state struct stored in the dictionary, so elements mutate it in place.
        [Restores(BBI, "GetStateDataRef")]
        public static ref T BlackboardInstance_GetStateDataRef<T>(Blackboard.Instance self, UID a_guid) where T : struct, ILogicStateData =>
            ref Unsafe.Unbox<T>(Blackboard.Instance.__f_m_logicStateData(self)[a_guid]);

        [Restores(BBI, "SetStateData")]
        public static void BlackboardInstance_SetStateData(Blackboard.Instance self, UID a_guid, ILogicStateData a_data) {
            if (Blackboard.Instance.__f_m_group(self) == null) {
                Debug.LogException(new SystemException("BB: Should not be setting state data (" + a_guid.ToStringSwapEndianness() + ") when group is null!!"));
            }
            Blackboard.Instance.__f_m_logicStateData(self)[a_guid] = a_data;
        }

        // ================================================================ LogicElementBase / LogicElementBase<T>

        [Restores(LEB, ".ctor")]
        public static void LogicElementBase_Ctor(LogicElementBase self) {
            LogicElementBase.__bf_ElementEditorDescription(self) = "";
        }

        [Restores(LEB, "get_ID")]
        public static UID LogicElementBase_get_ID(LogicElementBase self) => LogicElementBase.__f_m_id(self);

        [Restores(LEB, "set_ID")]
        public static void LogicElementBase_set_ID(LogicElementBase self, UID value) => LogicElementBase.__f_m_id(self) = value;

        [Restores(LEB, "get_ContinueOnFail")]
        public static bool LogicElementBase_get_ContinueOnFail(LogicElementBase self) => LogicElementBase.__f_m_continueOnFail(self);

        // The callee is a virtual generic call resolved through the method's rgctx (signature bool(T)); CanExecute is
        // the only LogicElementBase method with that shape besides TrySetup itself.
        [Restores(LEB, "TrySetup")]
        public static bool LogicElementBase_TrySetup<T>(LogicElementBase self, T a_owner) where T : ILogicOwner => self.CanExecute(a_owner);

        [Restores(LEB, "CanTerminate")]
        public static bool LogicElementBase_CanTerminate<T>(LogicElementBase self, T a_owner, LogicElementBase.ExecutionState a_state)
            where T : ILogicOwner {
            if (a_state == LogicElementBase.ExecutionState.None) return true;
            return self.CanTerminateInternal(a_owner, a_state);
        }

        [Restores(LEB, "ClearStateData")]
        public static void LogicElementBase_ClearStateData<T>(LogicElementBase self, T a_owner) where T : ILogicOwner {
            a_owner.Blackboard.SetStateData(LogicElementBase.__f_m_id(self), self.GetLogicData());
        }

        // A fresh (zeroed) state struct, boxed; Blackboard.Instance stores one per element id.
        [Restores(LEB1, "GetLogicData")]
        public static ILogicStateData LogicElementBaseT_GetLogicData<T>(LogicElementBase<T> self) where T : struct, ILogicStateData => default(T);

        [Restores(LEB1, "GetStateDataRef")]
        public static ref T LogicElementBaseT_GetStateDataRef<T, TOwner>(LogicElementBase<T> self, TOwner a_owner)
            where T : struct, ILogicStateData where TOwner : ILogicOwner =>
            ref a_owner.Blackboard.GetStateDataRef<T>(LogicElementBase.__f_m_id(self));

        // ================================================================ LogicElementGroup (sequential group)

        [Restores(LEG, ".ctor")]
        public static void LogicElementGroup_Ctor(LogicElementGroup self) {
            LogicElementGroup.__f_m_elements(self) = new List<LogicElementBase>();
        }

        [Restores(LEG, "get_Elements")]
        public static List<LogicElementBase> LogicElementGroup_get_Elements(LogicElementGroup self) => LogicElementGroup.__f_m_elements(self);

        [Restores(LEG, "get_Count")]
        public static int LogicElementGroup_get_Count(LogicElementGroup self) => LogicElementGroup.__f_m_elements(self).Count;

        [Restores(LEG, "GetLogicData")]
        public static ILogicStateData LogicElementGroup_GetLogicData(LogicElementGroup self) => default(LogicElementGroup.StateData);

        [Restores(LEG, "GetElementIndexWithGUID")]
        public static int LogicElementGroup_GetElementIndexWithGUID(LogicElementGroup self, UID a_guid) {
            List<LogicElementBase> elements = LogicElementGroup.__f_m_elements(self);
            for (int i = 0; i < elements.Count; i++) {
                if (LogicElementBase.__f_m_id(elements[i]) == a_guid) return i;
            }
            return -1;
        }

        // Same rgctx-resolved bool(T) call per child: read as the child's TrySetup (LogicElementGroup.CanExecute has
        // its own separate loop). Only reached from LogicSystem.TrySetupLogic, which is still a placeholder.
        [Restores(LEG, "TrySetup")]
        public static bool LogicElementGroup_TrySetup<T>(LogicElementGroup self, T a_owner) where T : ILogicOwner {
            foreach (LogicElementBase element in LogicElementGroup.__f_m_elements(self)) {
                if (!element.TrySetup(a_owner)) return false;
            }
            return true;
        }

        [Restores(LEG, "DoInit")]
        public static bool LogicElementGroup_DoInit<T>(LogicElementGroup self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success,
            ref LogicElementGroup.StateData a_stateData) where T : ILogicOwner {
            a_stateData.ActiveElementGUID = LogicElementBase.__f_m_id(LogicElementGroup.__f_m_elements(self)[0]);
            a_stateData.Phase = LogicElementGroup.StateData.EPhase.Setup;
            a_success = true;
            return true;
        }

        [Restores(LEG, "DoSetup")]
        public static bool LogicElementGroup_DoSetup<T>(LogicElementGroup self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success,
            ref LogicElementGroup.StateData a_stateData) where T : ILogicOwner {
            a_stateData.Phase = LogicElementGroup.StateData.EPhase.Execute;
            a_success = true;
            return true;
        }

        // Runs the active child element; the caller advances to the next child when this returns true.
        [Restores(LEG, "DoExecute")]
        public static bool LogicElementGroup_DoExecute<T>(LogicElementGroup self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success,
            ref LogicElementGroup.StateData a_stateData) where T : ILogicOwner {
            int index = self.GetElementIndexWithGUID(a_stateData.ActiveElementGUID);
            LogicElementBase element = LogicElementGroup.__f_m_elements(self)[index];
            a_stateData.ActiveTime += Mathf.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).LastDeltaMinutes);
            return element.Execute(a_owner, a_time, out a_success);
        }

        [Restores(LEG, "Execute")]
        public static bool LogicElementGroup_Execute<T>(LogicElementGroup self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            ref LogicElementGroup.StateData stateData = ref a_owner.Blackboard.GetStateDataRef<LogicElementGroup.StateData>(LogicElementBase.__f_m_id(self));
            return LogicElementGroup.Execute(ref stateData, self, a_owner, a_time, out a_success);
        }

        // Phase machine shared by every group type: Pending -> Init -> Setup -> Execute (children in order) -> End.
        // Returns true when the group has finished (a_success tells how).
        [Restores(LEG, "Execute")]
        public static bool LogicElementGroup_ExecuteStatic<T>(ref LogicElementGroup.StateData a_stateData, LogicElementGroup.IGroup a_group, T a_owner,
            TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            a_success = true;
            if (a_group.Elements.Count == 0) return true;
            if (a_stateData.Phase == LogicElementGroup.StateData.EPhase.Pending) a_stateData.Phase = LogicElementGroup.StateData.EPhase.Init;
            if (a_stateData.Phase == LogicElementGroup.StateData.EPhase.Init) {
                a_group.DoInit(a_owner, a_time, out a_success, ref a_stateData);
                if (!a_success) return true;
            }
            if (a_stateData.Phase == LogicElementGroup.StateData.EPhase.Setup) {
                if (!a_group.DoSetup(a_owner, a_time, out a_success, ref a_stateData) && !a_success) {
                    a_group.DoEnd(a_owner, false, ref a_stateData);
                    return true;
                }
            }
            if (a_stateData.Phase == LogicElementGroup.StateData.EPhase.Execute) {
                int index = a_group.GetElementIndexWithGUID(a_stateData.ActiveElementGUID);
                if (index == -1) {
                    a_success = false;
                    a_stateData.Phase = LogicElementGroup.StateData.EPhase.End;
                }
                LogicElementBase element = a_group.Elements[index]; // native indexes with -1 too (throws)
                if (a_group.DoExecute(a_owner, a_time, out a_success, ref a_stateData)) {
                    if (!a_success && !LogicElementBase.__f_m_continueOnFail(element)) {
                        a_success = false;
                        if (a_stateData.Phase == LogicElementGroup.StateData.EPhase.Execute && a_group is LogicElementBase groupElement) {
                            groupElement.ExecuteOnTerminate(a_owner, LogicElementBase.ExecutionState.Executing);
                        }
                        a_stateData.Phase = LogicElementGroup.StateData.EPhase.End;
                    } else {
                        index++;
                        if (index >= a_group.Elements.Count) {
                            a_stateData.Phase = LogicElementGroup.StateData.EPhase.End;
                        } else {
                            a_stateData.ActiveElementGUID = LogicElementBase.__f_m_id(a_group.Elements[index]);
                        }
                    }
                }
            }
            if (a_stateData.Phase != LogicElementGroup.StateData.EPhase.End) return false;
            a_group.DoEnd(a_owner, a_success, ref a_stateData);
            return a_stateData.Phase == LogicElementGroup.StateData.EPhase.End;
        }
    }
}
