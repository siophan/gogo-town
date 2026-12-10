using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Actions;
using Core.Actors.Components;
using Core.Actors.Dockable;
using Core.Actors.Makers;
using Core.Achievements;
using Core.Actors.Modules.FluxOperations;
using Core.Audio;
using Core.Data;
using Core.Input.Wrapper;
using Core.Level;
using Core.Networking;
using Core.Player;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Events;
using Core.Feelings;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC.Traits;
using Core.Sim.Systems;
using Core.Stats;
using Core.Serialization;
using Core.Utils;
using Unity.Profiling;
using UnityEngine;
using B_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using B_PosC = Core.Actors.Modules.PositionModule.Component;
using B_HoldC = Core.Actors.Modules.HoldModule.Component;
using B_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;

namespace GGT.Recovery.States {
    // Held item and tourist idle logic elements (pass 7, area logicB).
    //
    // approx (whole file): where native reads a component collection through a module-level static getter
    // (PositionModule.Components, ScheduleModule.Components, ...) the component's own static `Components` field is used:
    // the getters return that same object. The element methods are generic over the logic owner; the native bodies read
    // are the LogicComponent instantiations (Agent +48, Owner +44, Blackboard +32).
    public static class R7LogicBHeld {
        const string HOLD = "Core.GameLogic.Logic.Elements.LogicElement_HeldItem_Hold";
        const string STORE = "Core.GameLogic.Logic.Elements.LogicElement_HeldItem_Store";

        // ---------------------------------------------------------------- LogicElement_HeldItem_Hold

        [Restores(HOLD, ".ctor")]
        public static void Hold_Ctor(LogicElement_HeldItem_Hold self) { }

        [Restores(HOLD, "CanExecute")]
        public static bool Hold_CanExecute<T>(LogicElement_HeldItem_Hold self, T a_owner) where T : ILogicOwner => true;

        // The agent takes the top item of its storage into its hands.
        [Restores(HOLD, "Execute")]
        public static bool Hold_Execute<T>(LogicElement_HeldItem_Hold self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            B_HoldC.HoldTopItem(a_owner.Agent);
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- LogicElement_HeldItem_Store

        [Restores(STORE, ".ctor")]
        public static void Store_Ctor(LogicElement_HeldItem_Store self) { }

        // The agent (or one of its children) visibly holds an item that the agent's own storage accepts.
        [Restores(STORE, "CanExecute")]
        public static bool Store_CanExecute<T>(LogicElement_HeldItem_Store self, T a_owner) where T : ILogicOwner {
            if (!B_HoldC.Components.TryGetInChildren(a_owner.Agent, out B_HoldC holdC, out int _)) return false;
            if (!holdC.HasVisibleHeldActor) return false;
            return StorageModule.Component.CanAdd(a_owner.Agent, holdC.HeldActorId, out StorageModule.Component.EAddStatus _);
        }

        [Restores(STORE, "Execute")]
        public static bool Store_Execute<T>(LogicElement_HeldItem_Store self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = B_HoldC.StoreHeldItem(a_owner.Agent);
            return true;
        }
    }

    // Core.GameLogic.Logic.Elements.LogicElement_FindTouristIdleLocation (ISIL is truncated after ~640 lines: the rest of
    // Execute was read from objdis). The comparison lambda of <>c__11`1 is written inline (closure type not restored).
    public static class R7LogicBTouristIdle {
        const string FTIL = "Core.GameLogic.Logic.Elements.LogicElement_FindTouristIdleLocation";
        static int LevelIndexOf(ref B_LevelPosition a_pos) => B_LevelPosition.__f_m_level(ref a_pos).LevelIndex;

        [Restores(FTIL, ".ctor")]
        public static void Ctor(LogicElement_FindTouristIdleLocation self) {
            LogicElement_FindTouristIdleLocation.__f_m_maxDistanceCheck(self) = new VariableInt.Ref();
            LogicElement_FindTouristIdleLocation.__f_m_bestDistance(self) = new VariableInt.Ref();
            LogicElement_FindTouristIdleLocation.__f_m_cellRadiusSearch(self) = new VariableInt.Ref();
            LogicElement_FindTouristIdleLocation.__f_m_posOut(self) = new VariableLevelPosition.Ref();
        }

        [Restores(FTIL, ".cctor")]
        public static void Cctor() {
            LogicElement_FindTouristIdleLocation.__f_s_marker() = new ProfilerMarker("LogicElement_FindTouristIdleLocation.Execute");
        }

        [Restores(FTIL, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_FindTouristIdleLocation self, T a_owner) where T : ILogicOwner => true;

        [Restores(FTIL, "CanTerminateInternal")]
        public static bool CanTerminateInternal<T>(LogicElement_FindTouristIdleLocation self, T a_owner, B_ExecState a_state) where T : ILogicOwner => true;

        // <>c__11`1.<Execute>b__11_0: higher Time first, then smaller Distance first.
        static int CompareTargets(LogicElement_FindTouristIdleLocation.Target a, LogicElement_FindTouristIdleLocation.Target b) {
            if (a.Time != b.Time) return b.Time.CompareTo(a.Time);
            return a.Distance.CompareTo(b.Distance);
        }
        static Comparison<LogicElement_FindTouristIdleLocation.Target> s_compareTargets;

        // A tourist picks where to idle: the action targets the tourist schedule manager offers for the agent's still
        // unmet desires, within m_maxDistanceCheck (when > 0), sorted by last interaction time (latest first) and then
        // by how close their distance is to m_bestDistance; the first target with a free idle cell within
        // m_cellRadiusSearch wins. Otherwise (or without a tourist schedule manager) TryFallback idles near the agent
        // within m_bestDistance (scaled by Trait_WanderDistance). Always finishes; a_success = a position was written.
        [Restores(FTIL, "Execute")]
        public static bool Execute<T>(LogicElement_FindTouristIdleLocation self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            using (LogicElement_FindTouristIdleLocation.__f_s_marker().Auto()) {
                a_success = false;
                int cellRadius = LogicElement_FindTouristIdleLocation.__f_m_cellRadiusSearch(self).GetValue(a_owner);
                int bestDistance = LogicElement_FindTouristIdleLocation.__f_m_bestDistance(self).GetValue(a_owner);
                int maxDistance = LogicElement_FindTouristIdleLocation.__f_m_maxDistanceCheck(self).GetValue(a_owner);
                int wanderRange = bestDistance;
                if (Trait_WanderDistance.TryGetDistance(a_owner.Agent, out float wanderScale)) {
                    wanderRange = Mathf.FloorToInt(bestDistance * wanderScale);
                }
                if (!ScheduleSystem.Instance.TryGetScheduleManager(out TouristScheduleManager.Instance manager)) {
                    a_success = self.TryFallback(wanderRange, a_owner);
                    return true;
                }
                ScheduleModule.Component scheduleC = ScheduleModule.Component.Components.Get(a_owner.Agent);
                using (ThreadSafeListPool<StatType>.Get(out List<StatType> desires)) {
                    // ExitScore.GetRemainingDesires(int, CalendarTime, ...), inlined in native
                    ExitScore.GetRemainingDesires(a_owner.Agent, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref desires, out bool _);
                    using (ThreadSafeListPool<int>.Get(out List<int> actions)) {
                        manager.GetDesiredActions(ref actions, desires, a_time, ref scheduleC);
                        using (ThreadSafeListPool<LogicElement_FindTouristIdleLocation.Target>.Get(out List<LogicElement_FindTouristIdleLocation.Target> targets)) {
                            B_PosC agentPosC = B_PosC.Components.Get(a_owner.Agent);
                            foreach (int actionId in actions) {
                                if (!B_PosC.Components.TryGet(actionId, out B_PosC targetPosC)) continue;
                                if (!GridHelper.TryGetDistanceOnSameLevel(ref agentPosC, ref targetPosC, out float distance)) continue;
                                if (maxDistance > 0 && distance > (float)maxDistance) continue;
                                int time = scheduleC.TryGetLastInteractTime(actionId, out int lastTime) ? lastTime : 0;
                                targets.Add(new LogicElement_FindTouristIdleLocation.Target {
                                    TargetId = actionId,
                                    Position = B_PosC.__f_m_levelPosition(ref targetPosC),
                                    Distance = Math.Abs((float)bestDistance - distance),
                                    Time = time,
                                });
                            }
                            if (s_compareTargets == null) s_compareTargets = CompareTargets;
                            targets.Sort(s_compareTargets);
                            for (int i = 0; i < targets.Count; i++) {
                                LogicElement_FindTouristIdleLocation.Target target = targets[i];
                                GridManager.Grid grid = GridManager.Instance.m_indexToGrid[LevelIndexOf(ref target.Position)];
                                if (grid == null) continue;
                                target = targets[i];
                                if (grid.TryGetRandomIdlePos(B_PosC.__f_m_levelPosition(ref agentPosC), target.Position, out B_LevelPosition position,
                                        PathFilter.WALKABLE, cellRadius, self.IgnoreIdleCheck)) {
                                    a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_FindTouristIdleLocation.__f_m_posOut(self)), position);
                                    a_success = true;
                                    break;
                                }
                            }
                            if (!a_success) a_success = self.TryFallback(wanderRange, a_owner);
                        }
                    }
                }
                return true;
            }
        }

        // An idle cell within a_maxWanderRange cells of the agent itself.
        [Restores(FTIL, "TryFallback")]
        public static bool TryFallback<T>(LogicElement_FindTouristIdleLocation self, int a_maxWanderRange, T a_owner) where T : ILogicOwner {
            if (!B_PosC.Components.TryGet(a_owner.Agent, out B_PosC posC)) return false;
            B_LevelPosition levelPosition = B_PosC.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[LevelIndexOf(ref levelPosition)];
            if (grid == null) return false;
            if (!grid.TryGetRandomIdlePos(levelPosition, levelPosition, out B_LevelPosition position, PathFilter.WALKABLE, a_maxWanderRange,
                    self.IgnoreIdleCheck)) {
                return false;
            }
            a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_FindTouristIdleLocation.__f_m_posOut(self)), position);
            return true;
        }

        [Restores(FTIL, "Contains")]
        public static bool Contains(LogicElement_FindTouristIdleLocation self, List<LogicElement_FindTouristIdleLocation.Target> a_list, int a_id) {
            foreach (LogicElement_FindTouristIdleLocation.Target target in a_list) {
                if (target.TargetId == a_id) return true;
            }
            return false;
        }
    }

    // Core.GameLogic.Logic.Elements.LogicElement_Forage (+StateData): a visitor forages the logic owner (a bush, ...).
    public static class R7LogicBForage {
        const string FOR = "Core.GameLogic.Logic.Elements.LogicElement_Forage";
        const string FORSD = "Core.GameLogic.Logic.Elements.LogicElement_Forage/StateData";

        [Restores(FOR, ".ctor")]
        public static void Ctor(LogicElement_Forage self) {
            self.Target = ILogicOwner.LogicAgentType.Agent;
        }

        [Restores(FOR, "GetLogicData")]
        public static ILogicStateData GetLogicData(LogicElement_Forage self) => new LogicElement_Forage.StateData();

        [Restores(FOR, "CanTerminateInternal")]
        public static bool CanTerminateInternal<T>(LogicElement_Forage self, T a_owner, B_ExecState a_state) where T : ILogicOwner =>
            a_state != B_ExecState.Executing;

        // The owner must still have something to forage (ForageModule.Component.CanForage, inlined in native). Without a
        // forage component the element cannot run (CANT_EXECUTE) or runs and skips its logic (CAN_EXECUTE_SKIP_LOGIC).
        [Restores(FOR, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_Forage self, T a_owner) where T : ILogicOwner {
            switch (LogicElement_Forage.__f_m_missingForageComponent(self)) {
                case LogicElement_Forage.OnMissingComponent.CANT_EXECUTE: {
                    if (!ForageModule.Component.Components.TryGet(a_owner.Owner, out ForageModule.Component forageC)) return false;
                    return forageC.Count < forageC.Total || forageC.Total == 0;
                }
                case LogicElement_Forage.OnMissingComponent.CAN_EXECUTE_SKIP_LOGIC: {
                    if (!ForageModule.Component.Components.TryGet(a_owner.Owner, out ForageModule.Component forageC)) return true;
                    return forageC.Count < forageC.Total || forageC.Total == 0;
                }
                default:
                    return false;
            }
        }

        // The actor that receives the produce: the logic agent of type Target, else the agent.
        [Restores(FOR, "GetTarget")]
        public static int GetTarget<T>(LogicElement_Forage self, T a_owner) where T : ILogicOwner {
            if (a_owner.TryGetLogicAgent(self.Target, out int id)) return id;
            return a_owner.Agent;
        }

        // The storage (the target or one of its children) that accepts a_item, or -1.
        [Restores(FOR, "GetTarget")]
        public static int GetTargetStorage<T>(LogicElement_Forage self, T a_owner, ItemActorType a_item) where T : ILogicOwner {
            int target = self.GetTarget(a_owner);
            if (StorageModule.Component.Components.TryGetInChildren(target, out StorageModule.Component storageC, out int storageId)
                && storageC.CanAdd(a_item, out StorageModule.Component.EAddStatus _, true)) {
                return storageId;
            }
            return -1;
        }

        // Counts the owner's collect time down in game minutes (seconds / SecondsPerMinute) while it shows the progress
        // on the forage component; when it ran out the produce goes to the target and OnForage is told. With
        // m_doForagesBackToBack a forage that is not the last one restarts the countdown instead of finishing.
        [Restores(FOR, "Execute")]
        public static bool Execute<T>(LogicElement_Forage self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            // approx: an rgctx-resolved virtual bool(T) call on the element: read as CanExecute.
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            if (!ForageModule.Component.Components.TryGet(a_owner.Owner, out ForageModule.Component forageC)) {
                a_success = true;
                return true;
            }
            ref LogicElement_Forage.StateData state = ref self.GetStateDataRef(a_owner);
            double now = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).TotalTimeInSeconds
                / (double)SingletonManager<Core.Calendar.CalendarManager>.Instance.m_data.SecondsPerMinute;
            if (!state.Started) {
                state.LastTimeChecked = now;
                state.Started = true;
                state.TimeUntilCollect = (float)forageC.CollectTime;
                forageC.PlayOnForageBeginAudio();
            } else if (state.LastTimeChecked >= now) {
                a_success = true;
                return false;
            }
            float elapsed = (float)(now - state.LastTimeChecked);
            state.LastTimeChecked = now;
            state.TimeUntilCollect -= elapsed;
            ForageModule.Component.SetCurrentForageTime(ref forageC, (float)forageC.CollectTime - state.TimeUntilCollect);
            forageC.Commit(true);
            if (state.TimeUntilCollect > 0f) {
                a_success = true;
                return false;
            }
            int target = a_owner.TryGetLogicAgent(self.Target, out int agentId) ? agentId : a_owner.Agent; // GetTarget, inlined in native
            ForageModule source = forageC.Source;
            ForageModule.Component.ProduceQuantity(target, a_owner.Owner, ForageModule.__f_m_forageProduce(source), source);
            if (ForageModule.Component.OnForage(a_owner.LogicComponentId, a_owner.Owner)) {
                forageC.PlayOnForageEndAudio();
                a_success = true;
                return true;
            }
            if (!LogicElement_Forage.__f_m_doForagesBackToBack(self)) {
                a_success = true;
                return true;
            }
            state.TimeUntilCollect = (float)forageC.CollectTime;
            a_success = true;
            return false;
        }

        [Restores(FORSD, "Serialize")]
        public static void State_Serialize(ref LogicElement_Forage.StateData self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // Saves before version 98 stored LastTimeChecked as a float.
        [Restores(FORSD, "SerializeChild")]
        public static void State_SerializeChild(ref LogicElement_Forage.StateData self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Started, false);
            a_serializer.AddFloat(14, ref self.TimeUntilCollect, 0f);
            if (Serializer.__f_m_isReading(a_serializer) && a_serializer.Version < 98) {
                float lastTime = 0f;
                a_serializer.AddFloat(14, ref lastTime, 0f);
                self.LastTimeChecked = lastTime;
                return;
            }
            a_serializer.AddDouble(98, ref self.LastTimeChecked, 0.0);
        }

        [Restores(FORSD, "SetDefaultValues")]
        public static void State_SetDefaultValues(ref LogicElement_Forage.StateData self) { }
    }

    // Core.GameLogic.Logic.Elements.LogicElement_Fishing (+LogicStateData). Execute read from objdis (float state).
    // Phases on FishingModule.Component: CASTING (cast animation time) -> NIBBLE (bobber map pushed; pulling now fails)
    // -> HOOK_PHASE (pull within the hook window; NPCs pull at once) -> success / trophy / failed logic, which runs
    // as a separate logic (LogicId) that the element waits for.
    public static class R7LogicBFishing {
        const string FISH = "Core.GameLogic.Logic.Elements.LogicElement_Fishing";
        const string FISHSD = "Core.GameLogic.Logic.Elements.LogicElement_Fishing/LogicStateData";
        static bool IsPlayer(int a_actorId) => a_actorId >= 1 && a_actorId <= 4;

        [Restores(FISH, ".ctor")]
        public static void Ctor(LogicElement_Fishing self) { }

        [Restores(FISH, "GetLogicData")]
        public static ILogicStateData GetLogicData(LogicElement_Fishing self) => new LogicElement_Fishing.LogicStateData();

        // A fishing agent that already fishes may go on; otherwise the spot (owner) must still have something to forage
        // (ForageModule.Component.CanForage, inlined in native).
        [Restores(FISH, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_Fishing self, T a_owner) where T : ILogicOwner {
            if (!FishingModule.Component.Components.TryGet(a_owner.Agent, out FishingModule.Component fishC)) return false;
            if (fishC.FishingState != FishingModule.FishingState.NONE) return true;
            if (!ForageModule.Component.Components.TryGet(a_owner.Owner, out ForageModule.Component forageC)) return false;
            return forageC.Count < forageC.Total || forageC.Total == 0;
        }

        // Interrupted while running: pop the bobber map and reset the fishing state.
        [Restores(FISH, "ExecuteOnTerminate")]
        public static void ExecuteOnTerminate<T>(LogicElement_Fishing self, T a_owner, B_ExecState a_state) where T : ILogicOwner {
            if (a_state != B_ExecState.Executing) return;
            ref LogicElement_Fishing.LogicStateData data = ref self.GetStateDataRef(a_owner);
            if (!data.Started) return;
            FishingModule.Component fishC = FishingModule.Component.Components.Get(a_owner.Agent);
            if (ActionMapModule.Component.Components.TryGet(a_owner.Agent, out ActionMapModule.Component mapC)) {
                mapC.PopMap(LogicElement_Fishing.__f_ActionMap_Bobber(self));
                ActionMapModule.Component.Components.Commit(mapC, true);
            }
            fishC.FishingState = FishingModule.FishingState.NONE;
            fishC.Commit(true);
        }

        // Stores the end state and starts a_logic; while that logic runs (LogicId > 0) the element waits for it.
        // Without a logic the bobber map is popped and the element fails.
        [Restores(FISH, "ExecuteCompletionLogic")]
        public static bool ExecuteCompletionLogic<T>(LogicElement_Fishing self, FishingModule.FishingState state,
            ref LogicElement_Fishing.LogicStateData stateData, VariableGroupSO a_logic, T a_owner, int a_ownerId, int a_agentId, out bool a_success)
            where T : ILogicOwner {
            FishingModule.Component fishC = FishingModule.Component.Components.Get(a_agentId);
            fishC.FishingState = state;
            FishingModule.Component.Components.Commit(fishC, true);
            stateData.LogicId = LogicSystem.Execute(a_owner.SourceGUID, a_ownerId, a_agentId, a_logic.VariableGroup);
            if (stateData.LogicId > 0) {
                a_success = true;
                return false;
            }
            if (ActionMapModule.Component.Components.TryGet(a_agentId, out ActionMapModule.Component mapC)) {
                mapC.PopMap(LogicElement_Fishing.__f_ActionMap_Bobber(self));
                ActionMapModule.Component.Components.Commit(mapC, true);
            }
            a_success = false;
            return true;
        }

        [Restores(FISH, "Execute")]
        public static bool Execute<T>(LogicElement_Fishing self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            // approx: an rgctx-resolved virtual bool(T) call on the element: read as CanExecute.
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            ref LogicElement_Fishing.LogicStateData data = ref self.GetStateDataRef(a_owner);
            int agent = a_owner.Agent;
            int ownerId = a_owner.Owner;
            FishingModule.Component fishC = FishingModule.Component.Components.Get(agent);
            if (data.Started) {
                if (data.LogicId > 0) {
                    // The end logic was started: wait for it, then clean up; a spot that is used up is destroyed.
                    a_success = true;
                    if (SingletonManager<ActorManager>.Instance.HasActor(data.LogicId, true)) return false;
                    fishC.FishingState = FishingModule.FishingState.NONE;
                    FishingModule.Component.Components.Commit(fishC, true);
                    if (ActionMapModule.Component.Components.TryGet(agent, out ActionMapModule.Component mapC)) {
                        mapC.PopMap(LogicElement_Fishing.__f_ActionMap_Bobber(self));
                        ActionMapModule.Component.Components.Commit(mapC, true);
                    }
                    if (ForageModule.Component.Components.TryGet(a_owner.Owner, out ForageModule.Component forageC)
                        && forageC.Count >= forageC.Total && forageC.Total != 0) {
                        LogicSystem.Execute(a_owner.SourceGUID, fishC.FishingSpotActorId, fishC.FishingSpotActorId,
                            LogicElement_Fishing.__f_m_destroyFishingSpotLogic(self).VariableGroup);
                    }
                    return true;
                }
            } else {
                data.Started = true;
                float nibble = Rando.global.NextFloat(LogicElement_Fishing.__f_m_nibbleWaitTimeMin(self), LogicElement_Fishing.__f_m_nibbleWaitTimeMax(self));
                fishC.NibbleWaitTimeRemaining = nibble;
                fishC.NibbleWaitTime = nibble;
                float hook = Rando.global.NextFloat(LogicElement_Fishing.__f_m_hookFishWaitTimeMin(self), LogicElement_Fishing.__f_m_hookFishWaitTimeMax(self));
                fishC.HookWaitTime = hook;
                fishC.HookWaitTimeRemaining = hook;
                fishC.FishingSpotActorId = ownerId;
                fishC.FishingState = FishingModule.FishingState.CASTING_PHASE;
                if (ActorEventModule.Component.Components.TryGet(agent, out ActorEventModule.Component eventC)) {
                    eventC.BindNewAction(agent, LogicElement_Fishing.__f_m_fishingCastLoopAnim(self), true);
                    float castTime = eventC.BindNewAction(agent, LogicElement_Fishing.__f_m_fishingCastEnterAnim(self), true);
                    fishC.CastingWaitTime = castTime;
                    fishC.CastingWaitTimeRemaining = castTime;
                    ActorEventModule.Component.Components.Commit(eventC, true);
                }
                FishingModule.Component.Components.Commit(fishC, true);
            }
            FishingModule.FishingState fishingState = fishC.FishingState;
            float delta = Math.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).LastDeltaMinutes);
            if (fishingState == FishingModule.FishingState.HOOK_FAILED) {
                return self.ExecuteCompletionLogic(FishingModule.FishingState.HOOK_FAILED, ref data, LogicElement_Fishing.__f_m_onFailedLogic(self),
                    a_owner, a_owner.Owner, agent, out a_success);
            }
            if (fishingState == FishingModule.FishingState.CASTING_PHASE) {
                if (!(fishC.CastingWaitTimeRemaining > 0f)) {
                    fishC.FishingState = FishingModule.FishingState.NIBBLE_PHASE;
                    FishingModule.Component.Components.Commit(fishC, true);
                    if (ActionMapModule.Component.Components.TryGet(agent, out ActionMapModule.Component mapC)) {
                        mapC.PushMap(LogicElement_Fishing.__f_ActionMap_Bobber(self), a_owner.Owner, true);
                        ActionMapModule.Component.Components.Commit(mapC, true);
                    }
                }
                fishC.CastingWaitTimeRemaining -= delta;
                FishingModule.Component.Components.Commit(fishC, true);
                a_success = true;
                return false;
            }
            ActionMap bobber = LogicElement_Fishing.__f_ActionMap_Bobber(self);
            if (fishC.NibbleWaitTimeRemaining > 0f) {
                // Nibbling: the hook action stays hidden and pulling now fails.
                bobber.HideMapping(LogicElement_Fishing.__f_m_hookFishArchetype(self), true);
                if (fishingState == FishingModule.FishingState.HOOK_ATTEMPTED) {
                    return self.ExecuteCompletionLogic(FishingModule.FishingState.HOOK_FAILED, ref data, LogicElement_Fishing.__f_m_onFailedLogic(self),
                        a_owner, a_owner.Owner, agent, out a_success);
                }
                fishC.NibbleWaitTimeRemaining -= delta;
                if (0f >= fishC.NibbleWaitTimeRemaining) fishingState = FishingModule.FishingState.HOOK_PHASE;
                fishC.FishingState = fishingState;
                FishingModule.Component.Components.Commit(fishC, true);
                a_success = true;
                return false;
            }
            if (!(fishC.HookWaitTimeRemaining > 0f)) {
                return self.ExecuteCompletionLogic(FishingModule.FishingState.HOOK_FAILED, ref data, LogicElement_Fishing.__f_m_onFailedLogic(self),
                    a_owner, a_owner.Owner, agent, out a_success);
            }
            bobber.HideMapping(LogicElement_Fishing.__f_m_hookFishArchetype(self), false);
            if (!IsPlayer(fishC.ActorId)) {
                fishingState = FishingModule.FishingState.HOOK_ATTEMPTED;
                fishC.FishingState = fishingState;
                FishingModule.Component.Components.Commit(fishC, true);
            }
            if (fishingState != FishingModule.FishingState.HOOK_ATTEMPTED) {
                fishC.HookWaitTimeRemaining -= delta;
                FishingModule.Component.Components.Commit(fishC, true);
                a_success = true;
                return false;
            }
            // Hooked: a player may catch a treasure (trophy) when the spot can spawn one.
            VariableGroupSO logic = LogicElement_Fishing.__f_m_onSuccessLogic(self);
            if (IsPlayer(agent) && TreasureSpawnSourceModule.CanSpawn(a_owner.Owner, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), false, true)) {
                GlobalEvents.ForageFish?.Invoke(a_owner.Owner);
                logic = LogicElement_Fishing.__f_m_onTrophySuccessLogic(self);
            }
            return self.ExecuteCompletionLogic(FishingModule.FishingState.HOOK_SUCCEEDED, ref data, logic, a_owner, a_owner.Owner, agent, out a_success);
        }

        [Restores(FISHSD, "Serialize")]
        public static void State_Serialize(ref LogicElement_Fishing.LogicStateData self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(FISHSD, "SerializeChild")]
        public static void State_SerializeChild(ref LogicElement_Fishing.LogicStateData self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Started, false);
            a_serializer.AddInt(14, ref self.LogicId, 0);
        }

        [Restores(FISHSD, "SetDefaultValues")]
        public static void State_SetDefaultValues(ref LogicElement_Fishing.LogicStateData self) { }
    }

    // Core.GameLogic.Logic.Elements.LogicElement_HeldItem_Throw: the agent throws its held item at the best target in
    // front of it (actors scored by distance along the heading and lateral offset, props by where the throw line hits
    // their footprint), into a storage when the target has one, or onto the ground. Read from objdis (float code).
    public static class R7LogicBThrow {
        const string THR = "Core.GameLogic.Logic.Elements.LogicElement_HeldItem_Throw";
        static bool IsPlayer(int a_actorId) => a_actorId >= 1 && a_actorId <= 4;

        [Restores(THR, ".ctor")]
        public static void Ctor(LogicElement_HeldItem_Throw self) { }

        [Restores(THR, "get_FluxVars")]
        public static GlobalVars_Flux get_FluxVars() {
            if (LogicElement_HeldItem_Throw.__f_m_fluxVars() == null) {
                GlobalVariableManager.TryGet(out LogicElement_HeldItem_Throw.__f_m_fluxVars());
            }
            return LogicElement_HeldItem_Throw.__f_m_fluxVars();
        }

        [Restores(THR, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_HeldItem_Throw self, T a_owner) where T : ILogicOwner {
            if (!B_HoldC.Components.TryGetInChildren(a_owner.Agent, out B_HoldC holdC, out int _)) return false;
            return holdC.HasVisibleHeldActor;
        }

        // Position and throw heading of an actor: the facing (x, z), or for a player the move input (the networked
        // move value for a remote player), falling back to the facing when the input is zero; normalized.
        [Restores(THR, "GetTransform")]
        public static ValueTuple<B_LevelPosition, Vector2> GetTransform(int a_actorId) {
            B_PosC posC = B_PosC.Components.Get(a_actorId);
            RotationModule.Component rotC = RotationModule.Component.Components.Get(a_actorId);
            Vector3 facing = rotC.Heading;
            Vector2 heading = new Vector2(facing.x, facing.z);
            if (IsPlayer(a_actorId)) {
                if (SingletonManager<PlayerManager>.Instance.IsRemotePlayer(a_actorId)) {
                    // CollectionExtensions.GetValueOrDefault(ServerManager.MoveValues, id, Vector2.zero), inlined in native
                    heading = ServerManager.MoveValues.TryGetValue(a_actorId, out Vector2 moveValue) ? moveValue : Vector2.zero;
                } else if (SingletonManager<PlayerManager>.Instance.TryGetActorIdToLocalWrapper(a_actorId, out PlayerWrapper_Local wrapper)) {
                    heading = wrapper.m_inputModule.Data.LastMoveValue;
                }
            }
            if (heading == Vector2.zero) {
                Vector3 rotHeading = rotC.Heading;
                heading = new Vector2(rotHeading.x, rotHeading.z);
            }
            heading = heading.normalized; // Vector2.normalized, inlined in native
            return (B_PosC.__f_m_levelPosition(ref posC), heading);
        }

        // Drops the held item and throws it: at a target (into its storage: launched into a maker, else added with the
        // backpack-throw achievement) or to a random spot in an arc around the target, or forward onto safe ground.
        [Restores(THR, "Execute")]
        public static bool Execute<T>(LogicElement_HeldItem_Throw self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = true;
            int itemId = B_HoldC.ClearHeldActor(a_owner.Agent, false, false);
            if (itemId <= 0 || !SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(itemId, out Actor itemActor)
                || !(Actor.__f_m_actorType(itemActor) is ItemActorType itemType)) {
                a_success = false;
                return true;
            }
            (B_LevelPosition position, Vector2 heading) = LogicElement_HeldItem_Throw.GetTransform(a_owner.Agent);
            GlobalVars_Flux fluxVars = LogicElement_HeldItem_Throw.FluxVars;
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            audio.TriggerSoundActor(a_owner.Agent, Vector3.zero, LogicElement_HeldItem_Throw.FluxVars.GetThrowAudio(itemId, SoundData_Item.ItemSoundType.THROW));
            Singleton<AchievementStats>.Instance.AddValue(a_owner.Agent, AchievementStatUnlock.ECode.THROW_ITEM, 1, 1);
            if (!LogicElement_HeldItem_Throw.TryGetThrowingTarget(a_owner.Agent, position, heading, itemType, out int targetId, out float distance,
                    out int storageId, out float throwAngle)) {
                FluxOp_Throw.ToGround(itemId, a_owner.Agent, (float)fluxVars.Throw_MaxThrowDistance);
                Actor.DetachChild(itemId, false, false);
                Vector3 safe = LogicElement_HeldItem_Throw.GetSafePosition(a_owner.Agent, new Vector3(heading.x, 0f, heading.y), 0.25f);
                B_LevelPosition groundPosition = new B_LevelPosition(safe + Vector3.zero, B_LevelPosition.__f_m_level(ref position)); // inlined in native
                B_PosC.SetPosition(itemId, groundPosition, true, false, false);
                return true;
            }
            B_PosC targetPosC = B_PosC.Components.Get(targetId);
            Vector3 targetWorld = B_PosC.__f_m_levelPosition(ref targetPosC).WorldPosition;
            if (storageId <= 0) {
                FluxOp_Throw.ToActor(itemId, a_owner.Agent, targetId, distance);
                Actor.DetachChild(itemId, false, false);
                B_LevelPosition targetPosition = new B_LevelPosition(targetWorld + Vector3.zero, B_LevelPosition.__f_m_level(ref position)); // inlined in native
                Vector3 sourceWorld = position.WorldPosition;
                B_LevelPosition landing = B_PosC.ShufflePositionInArc(targetPosition, 0.15f, 0.35f, sourceWorld - targetWorld, throwAngle, 0f, 90f, true);
                B_PosC.SetPosition(itemId, landing, true, false, false);
                return true;
            }
            if (!MakerModule.Component.Components.HasInParent(targetId)) {
                FluxOp_Throw.ToGround(itemId, targetId, distance);
                StorageModule.Component.Add(targetId, itemId);
                Singleton<AchievementStats>.Instance.AddValue(a_owner.Agent, AchievementStatUnlock.ECode.BACKPACK_THROW, 1, 1);
                return true;
            }
            FluxOp_ItemLaunch.FromToDestination(itemId, storageId, Vector3.zero, true);
            StorageModule.Component.Add(targetId, itemId);
            B_PosC.SetLocalPosition(itemId, Vector3.zero, false);
            return true;
        }

        [Restores(THR, "CalculateScore")]
        public static float CalculateScore(float a_distance, float a_maxDistance, float a_distanceWeight, float a_lateralOffset, float a_maxLateralOffset,
            float a_lateralWeight) {
            float distanceScore = 0f;
            if (a_maxDistance > 0f) distanceScore = 1f - a_distance / a_maxDistance;
            float lateralScore = 0f;
            if (a_maxLateralOffset > 0f) lateralScore = 1f - a_lateralOffset / a_maxLateralOffset;
            return distanceScore * a_distanceWeight + lateralScore * a_lateralWeight;
        }

        // The best scoring valid actor within Throw_MaxThrowDistance cells. a_distance is the distance to it (for a prop
        // the square root of the hit distance, as native stores the plain distance there), a_throwAngle the angle
        // between the heading and the direction to it, a_storageTarget its storage when the item can be thrown in.
        [Restores(THR, "TryGetThrowingTarget")]
        public static bool TryGetThrowingTarget(int a_sourceActorId, B_LevelPosition a_position, Vector2 a_heading, ItemActorType a_itemType,
            out int a_targetId, out float a_distance, out int a_storageTarget, out float a_throwAngle) {
            a_targetId = -1;
            a_distance = 0f;
            a_storageTarget = -1;
            a_throwAngle = 0f;
            GlobalVars_Flux fluxVars = LogicElement_HeldItem_Throw.FluxVars;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                SingletonManager<ActorManager>.Instance.GetActorsSpatial(a_position, fluxVars.Throw_MaxThrowDistance, ref actors);
                Vector3 sourceWorld = a_position.WorldPosition;
                Vector2 source = new Vector2(sourceWorld.x, sourceWorld.z);
                float bestScore = -1f;
                int bestId = -1;
                float bestDistance = float.PositiveInfinity;
                int maxDistSquared = fluxVars.Throw_MaxThrowDistance * fluxVars.Throw_MaxThrowDistance;
                foreach (int actorId in actors) {
                    if (!LogicElement_HeldItem_Throw.IsValidTarget(a_sourceActorId, actorId, a_itemType, out ActorType targetType)) continue;
                    if (targetType is PropActorType) {
                        Rect bounds = FootprintModule.GetGridSpaceBounds(actorId);
                        float maxDistance = (float)fluxVars.Throw_MaxThrowDistance;
                        Vector2 end = new Vector2(a_heading.x * maxDistance + sourceWorld.x, a_heading.y * maxDistance + sourceWorld.z);
                        if (!LogicElement_HeldItem_Throw.LineIntersectsRect(source, end, bounds, out Vector2 hit)) continue;
                        float hitDistance = new Vector2(hit.x - sourceWorld.x, hit.y - sourceWorld.z).magnitude;
                        // CalculateScore(hitDistance, maxDistance, 0.6f, 0, 0, ...), inlined in native
                        float propScore = 0f;
                        if ((float)fluxVars.Throw_MaxThrowDistance > 0f) propScore = 1f - hitDistance / (float)fluxVars.Throw_MaxThrowDistance;
                        propScore = propScore * 0.6f + 0f;
                        if (!(propScore > bestScore)) continue;
                        bestScore = propScore;
                        bestDistance = hitDistance;
                        bestId = actorId;
                        continue;
                    }
                    if (!LogicElement_HeldItem_Throw.CheckPoint(actorId, source, maxDistSquared, a_heading, out float score, out float distanceSquared)) continue;
                    if (!(score > bestScore)) continue;
                    bestScore = score;
                    bestDistance = distanceSquared;
                    bestId = actorId;
                }
                if (bestId <= 0) return false;
                a_targetId = bestId;
                a_distance = Mathf.Sqrt(bestDistance);
                B_PosC targetPosC = B_PosC.Components.Get(a_targetId);
                Vector3 targetWorld = B_PosC.__f_m_levelPosition(ref targetPosC).WorldPosition;
                Vector3 fromWorld = a_position.WorldPosition;
                Vector2 direction = new Vector2(targetWorld.x - fromWorld.x, targetWorld.z - fromWorld.z).normalized;
                a_throwAngle = Vector2.Angle(a_heading, direction);
                if (LogicElement_HeldItem_Throw.CanThrowIntoStorage(a_heading, a_targetId, a_itemType, out int storageId)) {
                    a_storageTarget = storageId;
                }
                return true;
            }
        }

        // A storage of the target that accepts the item; a player only catches it when facing the throw (dot >= 0.25),
        // other storages must belong to a module or prop actor.
        [Restores(THR, "CanThrowIntoStorage")]
        public static bool CanThrowIntoStorage(Vector2 a_heading, int a_targetId, ItemActorType a_itemType, out int storageId) {
            storageId = 0;
            if (!StorageModule.Component.Components.TryGetInChildren(a_targetId, out StorageModule.Component storageC, out storageId)) return false;
            if (!storageC.CanAdd(a_itemType, out StorageModule.Component.EAddStatus _, true)) return false;
            ActorType type = SingletonManager<ActorManager>.Instance.GetActorType(a_targetId);
            if (type == null) return false;
            if (type is PlayerActorType) {
                RotationModule.Component rotC = RotationModule.Component.Components.Get(a_targetId);
                Vector3 facing = rotC.Heading;
                Vector2 targetHeading = new Vector2(facing.x, facing.z).normalized;
                return Vector2.Dot(targetHeading, a_heading) >= 0.25f;
            }
            return type is ModuleActorType || type is PropActorType;
        }

        // The throw line against the four sides of the rectangle (top, right, bottom, left).
        [Restores(THR, "LineIntersectsRect")]
        public static bool LineIntersectsRect(Vector2 p1, Vector2 p2, Rect rect, out Vector2 intersectionPoint) {
            intersectionPoint = Vector2.zero;
            float xMin = rect.x;
            float yMin = rect.y;
            float xMax = rect.x + rect.width;
            float yMax = rect.y + rect.height;
            if (LogicElement_HeldItem_Throw.LineIntersectsLine(p1, p2, new Vector2(xMin, yMax), new Vector2(xMax, yMax), out intersectionPoint)) return true;
            if (LogicElement_HeldItem_Throw.LineIntersectsLine(p1, p2, new Vector2(xMax, yMax), new Vector2(xMax, yMin), out intersectionPoint)) return true;
            if (LogicElement_HeldItem_Throw.LineIntersectsLine(p1, p2, new Vector2(xMax, yMin), new Vector2(xMin, yMin), out intersectionPoint)) return true;
            return LogicElement_HeldItem_Throw.LineIntersectsLine(p1, p2, new Vector2(xMin, yMin), new Vector2(xMin, yMax), out intersectionPoint);
        }

        // Segment a1-a2 against segment b1-b2.
        [Restores(THR, "LineIntersectsLine")]
        public static bool LineIntersectsLine(Vector2 a1, Vector2 a2, Vector2 b1, Vector2 b2, out Vector2 intersection) {
            intersection = Vector2.zero;
            float denominator = (b2.y - b1.y) * (a2.x - a1.x) - (b2.x - b1.x) * (a2.y - a1.y);
            if (Mathf.Approximately(denominator, 0f)) return false;
            float ua = ((b1.x - a1.x) * (b2.y - b1.y) - (b2.x - b1.x) * (b1.y - a1.y)) / denominator;
            float ub = ((a2.y - a1.y) * (b1.x - a1.x) - (b1.y - a1.y) * (a2.x - a1.x)) / denominator;
            if (!(ua >= 0f) || !(1f >= ua) || !(ub >= 0f) || !(1f >= ub)) return false;
            intersection = new Vector2((a2.x - a1.x) * ua + a1.x, (a2.y - a1.y) * ua + a1.y);
            return true;
        }

        // An actor within a_maxDistSquared, ahead along the heading (not beyond Throw_MaxThrowDistance) and within the
        // lateral spread of Throw_Curve between Throw_CloseDistance and Throw_FarDistance; score 0.6 forward + 0.4 lateral.
        [Restores(THR, "CheckPoint")]
        public static bool CheckPoint(int a_id, Vector2 a_sourcePos, int a_maxDistSquared, Vector2 a_heading, out float a_score, out float a_distanceSquared) {
            a_score = 0f;
            B_PosC posC = B_PosC.Components.Get(a_id);
            Vector3 world = B_PosC.__f_m_levelPosition(ref posC).WorldPosition;
            float dx = world.x - a_sourcePos.x;
            float dy = world.z - a_sourcePos.y;
            a_distanceSquared = dx * dx + dy * dy;
            if (a_distanceSquared > (float)a_maxDistSquared) return false;
            GlobalVars_Flux fluxVars = LogicElement_HeldItem_Throw.FluxVars;
            float forward = dy * a_heading.y + dx * a_heading.x;
            float lateral = new Vector2(dx - forward * a_heading.x, dy - forward * a_heading.y).magnitude;
            if (0f > forward) return false;
            if (forward > (float)fluxVars.Throw_MaxThrowDistance) return false;
            float t = Mathf.Sqrt(a_distanceSquared) / Mathf.Sqrt((float)a_maxDistSquared);
            float maxLateral = Mathf.Lerp(fluxVars.Throw_CloseDistance, fluxVars.Throw_FarDistance, fluxVars.Throw_Curve.Evaluate(t));
            if (lateral > maxLateral) return false;
            // CalculateScore(forward, Throw_MaxThrowDistance, 0.6f, lateral, maxLateral, 0.4f), inlined in native
            a_score = LogicElement_HeldItem_Throw.CalculateScore(forward, (float)fluxVars.Throw_MaxThrowDistance, 0.6f, lateral, maxLateral, 0.4f);
            return true;
        }

        // Another actor (not part of the thrower) that is not an item, dockable or vegetation: agents and players
        // always, anything else only when it can store the item.
        [Restores(THR, "IsValidTarget")]
        public static bool IsValidTarget(int a_throwerId, int a_actorId, ItemActorType a_itemType, out ActorType a_targetType) {
            a_targetType = null;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            if (a_throwerId == a_actorId) return false;
            if (Actor.GetRootActor(a_throwerId) == Actor.GetRootActor(a_actorId)) return false;
            a_targetType = Actor.__f_m_actorType(actor);
            if (a_targetType is ItemActorType) return false;
            if (a_targetType is DockableActorType) return false;
            if (a_targetType is PlayerActorType || a_targetType is AgentActorType) return true;
            if (a_targetType.Is(EActorTag.Vegetation)) return false;
            if (a_itemType == null) return false;
            return StorageModule.Component.CanAdd(a_actorId, a_itemType, out StorageModule.Component.EAddStatus _);
        }

        // The farthest point up to Throw_MaxThrowDistance along the heading that is walkable ground, stepping back by
        // a_increments; the player's own position when none is.
        [Restores(THR, "GetSafePosition")]
        public static Vector3 GetSafePosition(int a_playerId, Vector3 a_heading, float a_increments) {
            GlobalVars_Flux fluxVars = LogicElement_HeldItem_Throw.FluxVars;
            B_PosC posC = B_PosC.Components.Get(a_playerId);
            B_LevelPosition levelPosition = B_PosC.__f_m_levelPosition(ref posC);
            Vector3 origin = levelPosition.WorldPosition;
            float distance = (float)fluxVars.Throw_MaxThrowDistance;
            Vector3 candidate = a_heading.normalized * distance + origin;
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[LevelIndexOf(ref levelPosition)];
            while (!LogicElement_HeldItem_Throw.IsValidGroundPosition(grid, candidate)) { // inlined in native
                distance -= a_increments;
                if (0f >= distance) return origin;
                candidate = a_heading.normalized * distance + origin;
            }
            return candidate;
        }
        static int LevelIndexOf(ref B_LevelPosition a_pos) => B_LevelPosition.__f_m_level(ref a_pos).LevelIndex;

        // Land or road terrain that is walkable.
        [Restores(THR, "IsValidGroundPosition")]
        public static bool IsValidGroundPosition(GridManager.Grid a_grid, Vector3 a_gridPosition) {
            if (!a_grid.TryGetCellAtWorldPos(a_gridPosition, out GridCell cell)) return false;
            TerrainType terrain = cell.Terrain;
            if (terrain.m_category != TerrainType.ECategory.Land && terrain.m_category != TerrainType.ECategory.Road) return false;
            return (terrain.m_allowedPathingAgents & PathFilter.WALKABLE) != 0;
        }
    }

    // Small logic elements of logicB (D-L): DestroyActor, DiscoverTrader, ExportItem, GrowHarvest / DespawnActor ctors,
    // LogicElement_Logic.StateData.
    public static class R7LogicBMisc {
        const string DESTROY = "Core.GameLogic.Logic.Elements.LogicElement_DestroyActor";
        const string DISC = "Core.GameLogic.Logic.Elements.LogicElement_DiscoverTrader";
        const string EXPORT = "Core.GameLogic.Logic.Elements.LogicElement_ExportItem";
        const string GROWH = "Core.GameLogic.Logic.Elements.LogicElement_GrowHarvest";
        const string DESPAWN = "Core.GameLogic.Logic.Elements.LogicElement_DespawnActor";
        const string LOGICSD = "Core.GameLogic.Logic.Elements.LogicElement_Logic/StateData";

        // ---------------------------------------------------------------- LogicElement_DestroyActor

        [Restores(DESTROY, ".ctor")]
        public static void Destroy_Ctor(LogicElement_DestroyActor self) {
            LogicElement_DestroyActor.__f_m_actor(self) = new VariableActor.Ref();
        }

        [Restores(DESTROY, "CanExecute")]
        public static bool Destroy_CanExecute<T>(LogicElement_DestroyActor self, T a_owner) where T : ILogicOwner {
            if (LogicElement_DestroyActor.__f_m_ignoreCanExecuteInSetup(self)) return true;
            return LogicElement_DestroyActor.__f_m_actor(self).GetValue(a_owner) > 0;
        }

        [Restores(DESTROY, "CanTerminateInternal")]
        public static bool Destroy_CanTerminateInternal<T>(LogicElement_DestroyActor self, T a_owner, B_ExecState a_state) where T : ILogicOwner => true;

        // Destroys m_actor. Deferred: when the logic actor itself is a child of m_actor, the logic component is told to
        // destroy its owner when it completes instead.
        [Restores(DESTROY, "Execute")]
        public static bool Destroy_Execute<T>(LogicElement_DestroyActor self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int target = LogicElement_DestroyActor.__f_m_actor(self).GetValue(a_owner);
            if (target <= 0) {
                a_success = false;
                return true;
            }
            // approx: native reads the owner's first field here (LogicComponent.ActorId == its LogicComponentId).
            if (self.Deferred && SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.LogicComponentId, out Actor logicActor)
                && Actor.__f_m_parentId(logicActor) == target
                && LogicComponent.Components.TryGet(a_owner.LogicComponentId, out LogicComponent logicC)) {
                logicC.DestroyOwnerOnComplete = true;
                LogicComponent.Components.Commit(logicC, true);
                a_success = true;
                return true;
            }
            SingletonManager<ActorManager>.Instance.DestroyActor(target, false);
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- LogicElement_DiscoverTrader

        [Restores(DISC, ".ctor")]
        public static void Disc_Ctor(LogicElement_DiscoverTrader self) {
            LogicElement_DiscoverTrader.__f_m_sourceRef(self) = new Core.Stock.StockItem.SourceRef();
        }

        [Restores(DISC, "CanExecute")]
        public static bool Disc_CanExecute<T>(LogicElement_DiscoverTrader self, T a_owner) where T : ILogicOwner => true;

        // The agent discovers the trader that runs the stock display (owner), if that trader is a Trader NPC.
        [Restores(DISC, "Execute")]
        public static bool Disc_Execute<T>(LogicElement_DiscoverTrader self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int displayId = a_owner.Owner;
            if (Core.Stock.StockDisplayModule.Component.Components.TryGet(displayId, out Core.Stock.StockDisplayModule.Component displayC)) {
                Core.Stock.StockItem.SourceRef sourceRef = LogicElement_DiscoverTrader.__f_m_sourceRef(self);
                sourceRef.FromStockDisplay(displayC.ActorId);
                int traderId = Core.Stock.StockItem.SourceRef.__f_m_traderId(LogicElement_DiscoverTrader.__f_m_sourceRef(self));
                if (NPCDefinitionModule.Component.Components.TryGet(traderId, out NPCDefinitionModule.Component npcC)
                    && npcC.m_npcDef.m_npcType == Core.NPC.NPCDefSO.ENPCType.Trader) {
                    Core.GameData.Data.GameData_Inventory_GenericCollection.Instance.Discover(a_owner.Agent, npcC.m_npcDef, true);
                }
            }
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- LogicElement_ExportItem

        [Restores(EXPORT, ".ctor")]
        public static void Export_Ctor(LogicElement_ExportItem self) { }

        [Restores(EXPORT, "CanExecute")]
        public static bool Export_CanExecute<T>(LogicElement_ExportItem self, T a_owner) where T : ILogicOwner =>
            throw new Exception("Export Has Been Removed");

        [Restores(EXPORT, "Execute")]
        public static bool Export_Execute<T>(LogicElement_ExportItem self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner => throw new Exception("Export Has Been Removed");

        // ---------------------------------------------------------------- constructors that only chain to the base

        [Restores(GROWH, ".ctor")]
        public static void GrowHarvest_Ctor(LogicElement_GrowHarvest self) { }

        [Restores(DESPAWN, ".ctor")]
        public static void Despawn_Ctor(LogicElement_DespawnActor self) { }

        // ---------------------------------------------------------------- LogicElement_Logic.StateData

        [Restores(LOGICSD, "Serialize")]
        public static void LogicState_Serialize(ref LogicElement_Logic.StateData self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(LOGICSD, "SerializeChild")]
        public static void LogicState_SerializeChild(ref LogicElement_Logic.StateData self, Serializer a_serializer) =>
            a_serializer.AddInt(14, ref self.LogicId, 0);

        [Restores(LOGICSD, "SetDefaultValues")]
        public static void LogicState_SetDefaultValues(ref LogicElement_Logic.StateData self) { }
    }

    // Core.GameLogic.Logic.Elements.LogicElement_FindDespawnLocation: where a visitor walks to when it leaves (ISIL
    // truncated; Execute read from objdis).
    public static class R7LogicBDespawnLoc {
        const string FDL = "Core.GameLogic.Logic.Elements.LogicElement_FindDespawnLocation";

        [Restores(FDL, ".ctor")]
        public static void Ctor(LogicElement_FindDespawnLocation self) {
            LogicElement_FindDespawnLocation.__f_m_targetPosition(self) = new VariableLevelPosition.Ref();
        }

        // Spawned actors may leave unless the flag check fails or their NPC definition never leaves town.
        [Restores(FDL, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_FindDespawnLocation self, T a_owner) where T : ILogicOwner {
            if (LogicElement_FindDespawnLocation.__f_m_checkFlag(self) && !SingletonManager<Core.Story.StoryManager>.Instance.IsFlagActive(self.m_flag)) {
                return false;
            }
            if (NPCDefinitionModule.Component.Components.TryGet(a_owner.Agent, out NPCDefinitionModule.Component npcC)
                && npcC.m_npcDef != null && npcC.m_npcDef.m_neverLeaveTown) {
                return false;
            }
            return Core.Actors.Modules.Spawning.SpawnedActorComponent.Components.TryGet(a_owner.Agent, out Core.Actors.Modules.Spawning.SpawnedActorComponent _);
        }

        [Restores(FDL, "CanTerminateInternal")]
        public static bool CanTerminateInternal<T>(LogicElement_FindDespawnLocation self, T a_owner, B_ExecState a_state) where T : ILogicOwner => true;

        // The exit (or optional end) position of the spawn hub that spawned the agent, else the agent's own position;
        // the agent is marked as leaving.
        [Restores(FDL, "Execute")]
        public static bool Execute<T>(LogicElement_FindDespawnLocation self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            Core.Actors.Modules.Spawning.SpawnedActorComponent spawnedC = Core.Actors.Modules.Spawning.SpawnedActorComponent.Components.Get(a_owner.Agent);
            Actor hub = self.TryFindSourceHub(spawnedC);
            int positionGuid = VariableRef.__f_m_guid(LogicElement_FindDespawnLocation.__f_m_targetPosition(self));
            if (hub != null && Core.Actors.Modules.Spawning.SpawnHubModule.Component.Components.TryGet(Actor.__f_m_id(hub),
                    out Core.Actors.Modules.Spawning.SpawnHubModule.Component hubC)) {
                switch (LogicElement_FindDespawnLocation.__f_m_locationChoice(self)) {
                    case LogicElement_FindDespawnLocation.DespawnLocationChoice.ExitPosition:
                        a_owner.Blackboard.SetValue(positionGuid, hubC.GetExitPosition());
                        break;
                    case LogicElement_FindDespawnLocation.DespawnLocationChoice.OptionalEndPosition:
                        a_owner.Blackboard.SetValue(positionGuid, hubC.GetOptionalEndPosition());
                        break;
                }
            } else {
                B_PosC posC = B_PosC.Components.Get(a_owner.Agent);
                a_owner.Blackboard.SetValue(positionGuid, B_PosC.__f_m_levelPosition(ref posC));
            }
            spawnedC.Leaving = true;
            Core.Actors.Modules.Spawning.SpawnedActorComponent.Components.Commit(spawnedC, true);
            a_success = true;
            return true;
        }

        [Restores(FDL, "TryFindSourceHub")]
        public static Actor TryFindSourceHub(LogicElement_FindDespawnLocation self, Core.Actors.Modules.Spawning.SpawnedActorComponent a_component) {
            if (a_component.SourceHub > 0 && SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_component.SourceHub, out Actor hub)) return hub;
            return null;
        }

        // Interrupted: the agent is no longer leaving.
        [Restores(FDL, "ExecuteOnTerminate")]
        public static void ExecuteOnTerminate<T>(LogicElement_FindDespawnLocation self, T a_owner, B_ExecState a_state) where T : ILogicOwner {
            Core.Actors.Modules.Spawning.SpawnedActorComponent spawnedC = Core.Actors.Modules.Spawning.SpawnedActorComponent.Components.Get(a_owner.Agent);
            spawnedC.Leaving = false;
            Core.Actors.Modules.Spawning.SpawnedActorComponent.Components.Commit(spawnedC, true);
        }
    }

    // Core.GameLogic.Logic.Elements.LogicElement_ForceIdle / LogicElement_EnableSchedule: switch an actor's schedule
    // off (forced idle) or on.
    public static class R7LogicBSchedule {
        const string FI = "Core.GameLogic.Logic.Elements.LogicElement_ForceIdle";
        const string ES = "Core.GameLogic.Logic.Elements.LogicElement_EnableSchedule";

        // ---------------------------------------------------------------- LogicElement_ForceIdle

        [Restores(FI, ".ctor")]
        public static void ForceIdle_Ctor(LogicElement_ForceIdle self) {
            LogicElement_ForceIdle.__f_m_targetActorRef(self) = new VariableActor.Ref();
            self.TargetActorType = ILogicOwner.LogicAgentType.Agent;
        }

        [Restores(FI, "get_ElementEditorDescription")]
        public static string ForceIdle_get_ElementEditorDescription(LogicElement_ForceIdle self) =>
            (self.Idle ? "Idle Force Enabled" : "Forced Idle Disabled") ?? "";

        [Restores(FI, "CanExecute")]
        public static bool ForceIdle_CanExecute<T>(LogicElement_ForceIdle self, T a_owner) where T : ILogicOwner {
            int target = self.GetTargetActor(a_owner);
            if (!ScheduleModule.Component.Components.Has(target)) return false;
            return MoveableModule.Component.Components.Has(target);
        }

        // m_targetActorRef when set, else the logic agent of type TargetActorType.
        [Restores(FI, "GetTargetActor")]
        public static int ForceIdle_GetTargetActor<T>(LogicElement_ForceIdle self, T a_owner) where T : ILogicOwner {
            int id = LogicElement_ForceIdle.__f_m_targetActorRef(self).GetValue(a_owner);
            if (id > 0) return id;
            return a_owner.GetLogicAgent(self.TargetActorType);
        }

        [Restores(FI, "CanTerminateInternal")]
        public static bool ForceIdle_CanTerminateInternal<T>(LogicElement_ForceIdle self, T a_owner, B_ExecState a_state) where T : ILogicOwner => true;

        // Disables the target's schedule (Idle) or enables it again. Forcing idle also cancels the running scheduled
        // logic when it may be cancelled and stops the logic owner's movement.
        [Restores(FI, "Execute")]
        public static bool ForceIdle_Execute<T>(LogicElement_ForceIdle self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = true;
            int target = self.GetTargetActor(a_owner);
            if (!ScheduleModule.Component.Components.TryGet(target, out ScheduleModule.Component scheduleC)) return true;
            scheduleC.Disabled = self.Idle;
            if (self.Idle) {
                if (scheduleC.ActiveLogicId > 0 && LogicSystem.CanCancelLogic(scheduleC.ActiveLogicId)) {
                    LogicSystem.Terminate(scheduleC.ActiveLogicId, true);
                    scheduleC.ActiveLogicId = -1;
                }
                MoveableModule.Component moveC = MoveableModule.Component.Components.Get(a_owner.Owner);
                moveC.ClearMovement();
                MoveableModule.Component.Components.Commit(moveC, true);
            }
            ScheduleModule.Component.Components.Commit(scheduleC, true);
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- LogicElement_EnableSchedule

        [Restores(ES, ".ctor")]
        public static void Enable_Ctor(LogicElement_EnableSchedule self) {
            LogicElement_EnableSchedule.__f_m_targetActorRef(self) = new VariableActor.Ref();
            self.TargetActorType = ILogicOwner.LogicAgentType.Agent;
        }

        [Restores(ES, "get_ElementEditorDescription")]
        public static string Enable_get_ElementEditorDescription(LogicElement_EnableSchedule self) => (self.Enable ? "Enable" : "Disable") ?? "";

        [Restores(ES, "CanExecute")]
        public static bool Enable_CanExecute<T>(LogicElement_EnableSchedule self, T a_owner) where T : ILogicOwner =>
            ScheduleModule.Component.Components.Has(self.GetTargetActor(a_owner));

        [Restores(ES, "CanTerminateInternal")]
        public static bool Enable_CanTerminateInternal<T>(LogicElement_EnableSchedule self, T a_owner, B_ExecState a_state) where T : ILogicOwner => true;

        [Restores(ES, "GetTargetActor")]
        public static int Enable_GetTargetActor<T>(LogicElement_EnableSchedule self, T a_owner) where T : ILogicOwner {
            int id = LogicElement_EnableSchedule.__f_m_targetActorRef(self).GetValue(a_owner);
            if (id > 0) return id;
            return a_owner.GetLogicAgent(self.TargetActorType);
        }

        [Restores(ES, "Execute")]
        public static bool Enable_Execute<T>(LogicElement_EnableSchedule self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = true;
            int target = self.GetTargetActor(a_owner);
            if (!ScheduleModule.Component.Components.TryGet(target, out ScheduleModule.Component scheduleC)) return true;
            scheduleC.Disabled = !self.Enable;
            ScheduleModule.Component.Components.Commit(scheduleC, true);
            a_success = true;
            return true;
        }
    }

    // Core.GameLogic.Logic.Elements.LogicElement_FindPlayer / LogicElement_GetInventoryStorage.
    public static class R7LogicBFind {
        const string FP = "Core.GameLogic.Logic.Elements.LogicElement_FindPlayer";
        const string GIS = "Core.GameLogic.Logic.Elements.LogicElement_GetInventoryStorage";

        // ---------------------------------------------------------------- LogicElement_FindPlayer

        [Restores(FP, ".ctor")]
        public static void FindPlayer_Ctor(LogicElement_FindPlayer self) {
            LogicElement_FindPlayer.__f_m_actorOut(self) = new VariableActor.Ref();
        }

        [Restores(FP, "CanExecute")]
        public static bool FindPlayer_CanExecute<T>(LogicElement_FindPlayer self, T a_owner) where T : ILogicOwner => true;

        [Restores(FP, "CanTerminateInternal")]
        public static bool FindPlayer_CanTerminateInternal<T>(LogicElement_FindPlayer self, T a_owner, B_ExecState a_state) where T : ILogicOwner => true;

        // Writes the host player's actor id to m_actorOut.
        [Restores(FP, "Execute")]
        public static bool FindPlayer_Execute<T>(LogicElement_FindPlayer self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int guid = VariableRef.__f_m_guid(LogicElement_FindPlayer.__f_m_actorOut(self));
            a_owner.Blackboard.SetValue(guid, SingletonManager<PlayerManager>.Instance.HostPlayerWrapper.ActorId);
            a_success = true;
            return true;
        }

        // approx: a virtual generic call on the element through an rgctx slot with (owner, null, out bool): read as Execute.
        [Restores(FP, "ExecuteOnTerminate")]
        public static void FindPlayer_ExecuteOnTerminate<T>(LogicElement_FindPlayer self, T a_owner, B_ExecState a_state) where T : ILogicOwner {
            self.Execute(a_owner, null, out bool _);
        }

        // ---------------------------------------------------------------- LogicElement_GetInventoryStorage

        [Restores(GIS, ".ctor")]
        public static void GetInv_Ctor(LogicElement_GetInventoryStorage self) {
            LogicElement_GetInventoryStorage.__f_m_storageOut(self) = new VariableStorageComponent.Ref();
        }

        // approx: an rgctx-resolved virtual bool(T) call on the element: read as CanExecute (which writes the output).
        [Restores(GIS, "TrySetup")]
        public static bool GetInv_TrySetup<T>(LogicElement_GetInventoryStorage self, T a_owner) where T : ILogicOwner => self.CanExecute(a_owner);

        // The owner's input or output storage (recipe or item inventory owners only), written to m_storageOut.
        [Restores(GIS, "CanExecute")]
        public static bool GetInv_CanExecute<T>(LogicElement_GetInventoryStorage self, T a_owner) where T : ILogicOwner {
            int ownerId = a_owner.Owner;
            if (!Core.Actors.Modules.Inventories.InventoryModuleHelper.TryGetRecipeInventory(ownerId, out var _)
                && !Core.Actors.Modules.Inventories.InventoryModuleHelper.TryGetItemInventory(ownerId, out var _)) {
                return false;
            }
            int storageId;
            switch (LogicElement_GetInventoryStorage.__f_m_type(self)) {
                case LogicElement_GetInventoryStorage.EType.Input:
                    storageId = Core.Actors.Modules.Inventories.InventoryModuleHelper.GetInputStorage(ownerId);
                    break;
                case LogicElement_GetInventoryStorage.EType.Output:
                    storageId = Core.Actors.Modules.Inventories.InventoryModuleHelper.GetOutputStorage(ownerId);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            if (storageId <= 0) return false;
            ActorComponentGroup<StorageModule.Component> group = new ActorComponentGroup<StorageModule.Component>();
            group.Actor = storageId;
            group.Component = StorageModule.Component.Components.Get(storageId);
            a_owner.Blackboard.SetValue(VariableRef.__f_m_guid(LogicElement_GetInventoryStorage.__f_m_storageOut(self)), group);
            return true;
        }

        [Restores(GIS, "Execute")]
        public static bool GetInv_Execute<T>(LogicElement_GetInventoryStorage self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = true;
            return true;
        }
    }

    // Core.GameLogic.Logic.Elements.LogicElement_LookAt (+StateData): turn m_actorTarget towards a point (read from
    // objdis: float code).
    public static class R7LogicBLookAt {
        const string LA = "Core.GameLogic.Logic.Elements.LogicElement_LookAt";
        const string LASD = "Core.GameLogic.Logic.Elements.LogicElement_LookAt/StateData";

        [Restores(LA, ".ctor")]
        public static void Ctor(LogicElement_LookAt self) {
            LogicElement_LookAt.__f_m_lookAtTarget(self) = new VariableActor.Ref();
            LogicElement_LookAt.__f_m_actorTarget(self) = new VariableActor.Ref();
        }

        [Restores(LA, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_LookAt self, T a_owner) where T : ILogicOwner => true;

        [Restores(LA, "CanTerminateInternal")]
        public static bool CanTerminateInternal<T>(LogicElement_LookAt self, T a_owner, B_ExecState a_state) where T : ILogicOwner =>
            a_state != B_ExecState.Executing;

        // The point: the actor's position offset by m_heading (Custom), the m_lookAtTarget actor (optionally its
        // footprint centre), or the active provider of m_statType (StatSource; Vector3.forward without a stat module).
        // The moveable component is switched to LOOKAT with the look in progress.
        [Restores(LA, "Execute")]
        public static bool Execute<T>(LogicElement_LookAt self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int actorId = LogicElement_LookAt.__f_m_actorTarget(self).GetValue(a_owner);
            if (!B_PosC.Components.TryGet(actorId, out B_PosC posC)
                || !MoveableModule.Component.Components.TryGet(actorId, out MoveableModule.Component moveC)) {
                a_success = false;
                return true;
            }
            Vector3 target = Vector3.forward;
            switch (LogicElement_LookAt.__f_m_type(self)) {
                case LogicElement_LookAt.EType.Custom: {
                    Vector3 world = B_PosC.__f_m_levelPosition(ref posC).WorldPosition;
                    Vector2 heading = LogicElement_LookAt.__f_m_heading(self);
                    target = new Vector3(world.x + heading.x, world.y + 0f, world.z + heading.y);
                    break;
                }
                case LogicElement_LookAt.EType.LookAtActor: {
                    int lookId = LogicElement_LookAt.__f_m_lookAtTarget(self).GetValue(a_owner);
                    if (!B_PosC.Components.TryGet(lookId, out B_PosC lookPosC)) {
                        a_success = false;
                        return true;
                    }
                    target = B_PosC.__f_m_levelPosition(ref lookPosC).WorldPosition;
                    if (LogicElement_LookAt.__f_m_lookAtBoundsCentre(self)) {
                        Vector2 offset = FootprintModule.GetCentreOffset(lookId);
                        target = new Vector3(target.x + offset.x, target.y + 0f, target.z + offset.y);
                    }
                    break;
                }
                case LogicElement_LookAt.EType.StatSource: {
                    if (StatModule.Component.Components.TryGet(actorId, out StatModule.Component statC)) {
                        int provider = statC.GetActiveProviders(LogicElement_LookAt.__f_m_statType(self));
                        if (provider <= 0 || !B_PosC.Components.TryGet(provider, out B_PosC providerPosC)) {
                            a_success = false;
                            return true;
                        }
                        target = B_PosC.__f_m_levelPosition(ref providerPosC).WorldPosition;
                    }
                    break;
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
            MoveableModule.Component.__f_m_lookAtInput(ref moveC) = target;
            moveC.m_moveType = MoveableModule.Component.MoveType.LOOKAT;
            moveC.LookState = MoveableModule.Component.ELookState.InProgress;
            MoveableModule.Component.Components.Commit(moveC, true);
            a_success = true;
            return true;
        }

        [Restores(LASD, "Serialize")]
        public static void State_Serialize(ref LogicElement_LookAt.StateData self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(LASD, "SerializeChild")]
        public static void State_SerializeChild(ref LogicElement_LookAt.StateData self, Serializer a_serializer) =>
            a_serializer.AddBool(14, ref self.Started, false);

        [Restores(LASD, "SetDefaultValues")]
        public static void State_SetDefaultValues(ref LogicElement_LookAt.StateData self) { }
    }

    // Core.GameLogic.Logic.Elements.LogicElement_GetExitPosition: a random exit point of the owner (ExitPositionModule,
    // local x/z offsets), else the owner's own position, written to m_targetPosition.
    public static class R7LogicBExitPos {
        const string GEP = "Core.GameLogic.Logic.Elements.LogicElement_GetExitPosition";

        [Restores(GEP, ".ctor")]
        public static void Ctor(LogicElement_GetExitPosition self) {
            LogicElement_GetExitPosition.__f_m_targetPosition(self) = new VariableLevelPosition.Ref();
        }

        [Restores(GEP, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_GetExitPosition self, T a_owner) where T : ILogicOwner => true;

        [Restores(GEP, "Execute")]
        public static bool Execute<T>(LogicElement_GetExitPosition self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            B_PosC posC = B_PosC.Components.Get(a_owner.Owner);
            int guid = VariableRef.__f_m_guid(LogicElement_GetExitPosition.__f_m_targetPosition(self));
            if (ExitPositionModule.TryGet(a_owner.Owner, out ExitPositionModule exitModule)
                && exitModule.ExitPositions != null && exitModule.ExitPositions.Length != 0) {
                Vector2[] exits = exitModule.ExitPositions;
                int index = Rando.transitory.Next(0, exits.Length) % exits.Length;
                Vector2 local = exits[index];
                Vector3 world = PositionUtils.LocalToWorld(new Vector3(local.x, 0f, local.y), a_owner.Owner);
                B_LevelPosition exitPosition = new B_LevelPosition(world + Vector3.zero, B_LevelPosition.__f_m_level(ref B_PosC.__f_m_levelPosition(ref posC))); // inlined in native
                a_owner.Blackboard.SetValue(guid, exitPosition);
            } else {
                a_owner.Blackboard.SetValue(guid, B_PosC.__f_m_levelPosition(ref posC));
            }
            a_success = true;
            return true;
        }
    }

    // Dropping and dumping items: LogicElement_DropHeldItem, LogicElement_DropFirstStoredItem,
    // LogicElement_DumpStoredPlayerContents.
    public static class R7LogicBDrop {
        const string DHI = "Core.GameLogic.Logic.Elements.LogicElement_DropHeldItem";
        const string DFS = "Core.GameLogic.Logic.Elements.LogicElement_DropFirstStoredItem";
        const string DSP = "Core.GameLogic.Logic.Elements.LogicElement_DumpStoredPlayerContents";

        // ---------------------------------------------------------------- LogicElement_DropHeldItem

        [Restores(DHI, ".ctor")]
        public static void DropHeld_Ctor(LogicElement_DropHeldItem self) { }

        // The agent (or a child) holds an item, of ActorTypeFilter when one is set.
        [Restores(DHI, "CanExecute")]
        public static bool DropHeld_CanExecute<T>(LogicElement_DropHeldItem self, T a_owner) where T : ILogicOwner {
            if (!B_HoldC.Components.TryGetInChildren(a_owner.Agent, out B_HoldC holdC, out int _) || holdC.HeldActorId <= 0) return false;
            if (LogicElement_DropHeldItem.__f_ActorTypeFilter(self) == null) return true;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(holdC.HeldActorId, out Actor held)) return false;
            return Actor.__f_m_actorType(held) == LogicElement_DropHeldItem.__f_ActorTypeFilter(self);
        }

        [Restores(DHI, "Execute")]
        public static bool DropHeld_Execute<T>(LogicElement_DropHeldItem self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            B_HoldC.DropHeldItem(a_owner.Agent);
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- LogicElement_DropFirstStoredItem

        [Restores(DFS, ".ctor")]
        public static void DropFirst_Ctor(LogicElement_DropFirstStoredItem self) { }

        [Restores(DFS, "CanExecute")]
        public static bool DropFirst_CanExecute<T>(LogicElement_DropFirstStoredItem self, T a_owner) where T : ILogicOwner {
            if (self.DropHeldItemIfPossible && B_HoldC.HasHeldItem(a_owner.Agent)) return true;
            if (!StorageModule.Component.Components.TryGet(a_owner.Agent, out StorageModule.Component storageC)) return false;
            return storageC.StoredItems.Count != 0; // ItemStorage`1.get_Count, inlined in native
        }

        [Restores(DFS, "CanTerminateInternal")]
        public static bool DropFirst_CanTerminateInternal<T>(LogicElement_DropFirstStoredItem self, T a_owner, B_ExecState a_state) where T : ILogicOwner => true;

        // Drops the held item if there is one, else the top stored item.
        [Restores(DFS, "Execute")]
        public static bool DropFirst_Execute<T>(LogicElement_DropFirstStoredItem self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            int agent = a_owner.Agent;
            if (!B_HoldC.DropHeldItem(agent)) StorageModule.Component.DropTopItem(agent);
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- LogicElement_DumpStoredPlayerContents

        [Restores(DSP, ".ctor")]
        public static void Dump_Ctor(LogicElement_DumpStoredPlayerContents self) { }

        [Restores(DSP, "CanExecute")]
        public static bool Dump_CanExecute<T>(LogicElement_DumpStoredPlayerContents self, T a_owner) where T : ILogicOwner {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.Owner, out Actor actor)) return false;
            return Actor.__f_m_actorType(actor) is StoredPlayerActorType;
        }

        // Empties the stored player (owner); with m_andDestroy it is then sent to limbo.
        [Restores(DSP, "Execute")]
        public static bool Dump_Execute<T>(LogicElement_DumpStoredPlayerContents self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            if (StoredPlayerActorType.DumpContents(a_owner.Owner) && LogicElement_DumpStoredPlayerContents.__f_m_andDestroy(self)) {
                LimboComponent.SendToLimbo(a_owner.Owner, true);
            }
            a_success = true;
            return true;
        }
    }
}
