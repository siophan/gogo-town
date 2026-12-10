using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Actors.Types;
using Core.Calendar;
using Core.Common.Data;
using Core.Feelings;
using Core.Managers.Common;
using Core.NPC.Traits;
using Core.Stats;
using Core.Utils;
using Core.Types;
using Core.Debugging;
using Core.Data;
using Core.GameLogic;
using Core.Actors.Components;
using Core.Sim.Systems;
using TS_Feeling = Core.Common.Data.DataSource<Core.Common.Data.DataSourceValue<Core.Feelings.FeelingsDataSource.Feeling>.Data>.Ref;
using TS_Instance = Core.Actors.Actions.Scheduling.TouristScheduleManager.Instance;
using TS_ScheduleC = Core.Actors.Modules.ScheduleModule.Component;
using TS_ActionMapC = Core.Actors.Modules.ActionMapModule.Component;
using TS_EState = Core.Actors.Actions.Scheduling.TouristTaskCache.EState;

namespace GGT.Recovery.States {
    // TouristScheduleManager.Instance, second part: the action search reached from ScheduleSystem through
    // IScheduleManagerInstance.TryGetAction, and the per-tourist feelings / desire ticks.
    //
    //   TryGetAction (SimThread, may continue over several frames through TouristTaskCache)
    //     Disabled -> handled; LegacyMode -> TryGetActionInternal
    //     Start:        TryGetAction_Init (initial idle, leaving, held item, feelings), GetSelfActions,
    //                   custom trait actions, TouristTaskCache.Begin
    //     Actions_Loop: TouristTaskCache.ProcessActions (time sliced)
    //     Choose_Loop:  TouristTaskCache.ProcessChoice (time sliced)
    //
    // approx (whole file): component collections are read through the component's own static `Components` field where
    // native goes through the module-level getter (FeelingsModule.Components, ...): same object.
    public static class RestoredTouristSchedB {
        const string TSM_I = "Core.Actors.Actions.Scheduling.TouristScheduleManager/Instance";

        static ActionMap ActiveMap(ref TS_ActionMapC a_actionMapC) => TS_ActionMapC.__f_m_activeActionMapInfo(ref a_actionMapC).Map;

        // ================================================================ action search

        [Restores(TSM_I, "TryGetAction")]
        public static bool TryGetAction(TS_Instance self, int a_actorId, TimeManager.LocalTimeTicker a_time, ref TS_ScheduleC a_scheduleC, ref TS_ActionMapC a_actionMapC,
            out bool a_continueNextFrame) {
            using (TS_Instance.__f_s_tryGetAction().Auto()) {
                a_continueNextFrame = false;
                TouristScheduleManager source = self.Source;
                if (source.Disabled) return true;
                if (source.LegacyMode) return self.TryGetActionInternal(a_actorId, a_time, ref a_scheduleC, ref a_actionMapC);

                TouristTaskCache cache = TS_Instance.__f_m_taskCache(self);
                if (cache.TouristId != a_actorId || TouristTaskCache.__f_m_state(cache) == TS_EState.Complete)
                    cache.Set(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time)); // native inlines TouristTaskCache.Set

                if (TouristTaskCache.__f_m_state(TS_Instance.__f_m_taskCache(self)) == TS_EState.Start) {
                    if (self.TryGetAction_Init(a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) {
                        TouristTaskCache.__f_m_state(TS_Instance.__f_m_taskCache(self)) = TS_EState.Complete;
                        return true;
                    }
                    cache = TS_Instance.__f_m_taskCache(self);
                    self.GetSelfActions(ActiveMap(ref a_actionMapC), TouristTaskCache.__f_m_remainingDesires(cache), a_time, ref cache.PotentialActions, ref a_scheduleC);
                    if (!HoldModule.Component.HasHeldItem(a_actorId)) {
                        Trait_CustomAction.GetCustomActions(a_actorId, ActiveMap(ref a_actionMapC), TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time),
                            ref TS_Instance.__f_m_taskCache(self).PotentialActions, ref a_scheduleC);
                        TS_Instance.__f_m_taskCache(self).Begin(TS_Instance.__f_m_touristActions(self));
                        TouristTaskCache.__f_m_state(TS_Instance.__f_m_taskCache(self)) = TS_EState.Actions_Loop;
                    } else {
                        TS_Instance.__f_m_taskCache(self).Begin(TS_Instance.__f_m_touristActions(self));
                        TS_Instance.__f_m_taskCache(self).BeginChoice(self, TS_Instance.__f_m_sorter(self), a_time);
                        TouristTaskCache.__f_m_state(TS_Instance.__f_m_taskCache(self)) = TS_EState.Choose_Loop;
                    }
                }

                cache = TS_Instance.__f_m_taskCache(self);
                if (TouristTaskCache.__f_m_state(cache) == TS_EState.Actions_Loop) {
                    if (!cache.ProcessActions(self, a_time, ref a_scheduleC, ActiveMap(ref a_actionMapC))) {
                        a_continueNextFrame = true;
                        return true;
                    }
                    if (TS_Instance.__f_m_taskCache(self).PotentialActions.Count == 0) {
                        a_continueNextFrame = false;
                        return false;
                    }
                    TS_Instance.__f_m_taskCache(self).BeginChoice(self, TS_Instance.__f_m_sorter(self), a_time);
                    TouristTaskCache.__f_m_state(TS_Instance.__f_m_taskCache(self)) = TS_EState.Choose_Loop;
                }

                cache = TS_Instance.__f_m_taskCache(self);
                if (TouristTaskCache.__f_m_state(cache) == TS_EState.Choose_Loop) {
                    if (!cache.ProcessChoice(self, ref a_scheduleC, out bool isComplete) && !isComplete) {
                        a_continueNextFrame = true;
                        return true;
                    }
                    TouristTaskCache.__f_m_state(TS_Instance.__f_m_taskCache(self)) = TS_EState.Complete;
                }
                return true;
            }
        }

        // LegacyMode search, all in one frame: like TryGetAction_Init, then self, tracked and custom trait actions
        // into a pooled collection, ChooseItem, else the TryGetAction_End fallbacks.
        [Restores(TSM_I, "TryGetActionInternal")]
        public static bool TryGetActionInternal(TS_Instance self, int a_actorId, TimeManager.LocalTimeTicker a_time, ref TS_ScheduleC a_scheduleC, ref TS_ActionMapC a_actionMapC) {
            if (self.Source.Disabled) return true;
            using (TS_Instance.__f_s_tryGetAction().Auto())
            using (PotentialAction.Collection.Get(out PotentialAction.Collection collection)) {
                if (self.Source.m_tickStatsBetweenActions && self.DoFeelingTick(a_actorId, a_time))
                    self.TickTourist(a_actorId, a_time);
                bool leaving = self.IsLeaving(a_actorId);
                if (leaving && TS_Instance.LeaveTown(a_actorId, ref TS_Instance.__f_m_leavingTourists(self), ref a_scheduleC, ref a_actionMapC))
                    return true;
                CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
                if (self.TryConsumeHeldItem(a_actorId, time, ref a_scheduleC, ref a_actionMapC, ref collection)) return true;
                if (self.TryProcessFeelings(a_actorId, ref a_scheduleC)) return true;
                using (ThreadSafeListPool<StatType>.Get(out List<StatType> desires)) {
                    if (!GameData_Feelings.Data.GetExitScore(a_actorId, time, out ExitScore score)) {
                        desires.AddRange(GlobalVars_Stats.GetDesireStats(a_actorId));
                    } else {
                        score.GetRemainingDesires(ref desires, out bool allMet);
                        if (allMet && !leaving) {
                            FeelingsModule.Component feelC = FeelingsModule.Component.Components.Get(a_actorId);
                            FeelingsModule.Component.__f_m_isLeaving(ref feelC) = true;
                            feelC.Commit(true);
                        }
                    }
                    self.GetSelfActions(ActiveMap(ref a_actionMapC), desires, a_time, ref collection, ref a_scheduleC);
                    self.GetAvailableActions(ActiveMap(ref a_actionMapC), desires, a_time, ref collection, ref a_scheduleC);
                    Trait_CustomAction.GetCustomActions(a_actorId, ActiveMap(ref a_actionMapC), time, ref collection, ref a_scheduleC);
                    if (!self.ChooseItem(a_actorId, time, ref a_scheduleC, ref a_actionMapC, collection)) {
                        TS_Feeling feeling = self.GetNothingToDoFeeling(a_actorId, desires);
                        if (!FeelingsModule.Component.HasFeltAnythingRecently(a_actorId, time.TotalTimeInSeconds, self.Source.m_nothingToDoTimeInSeconds, out double _)) {
                            FeelingsModule.Component.AddFeeling(a_actorId, a_actorId, time, feeling);
                            self.TryProcessFeelings(a_actorId, ref a_scheduleC);
                        } else {
                            ActionArchetype idle = GlobalVars_Actions.Instance.Archetype_Idle;
                            if (self.CanPerform(a_actorId, a_actorId, idle))
                                idle.TryExecute(a_actorId, a_actorId, time, ref a_scheduleC, ref a_actionMapC, false, true);
                        }
                    }
                }
                return true;
            }
        }

        // First step of a new search: stats tick (when configured), the initial idle of a tourist that just arrived,
        // leaving, consuming a held item and feelings. Marks the tourist as leaving once all desires are met.
        [Restores(TSM_I, "TryGetAction_Init")]
        public static bool TryGetAction_Init(TS_Instance self, int a_actorId, TimeManager.LocalTimeTicker a_time, ref TS_ScheduleC a_scheduleC, ref TS_ActionMapC a_actionMapC) {
            if (self.Source.m_tickStatsBetweenActions && self.DoFeelingTick(a_actorId, a_time))
                self.TickTourist(a_actorId, a_time);
            CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
            // native inlines HasJustArrived here
            if (self.HasJustArrived(a_actorId, time) && TS_Instance.DoInitialIdle(a_actorId, ref a_scheduleC, ref a_actionMapC))
                return true;
            bool leaving = self.IsLeaving(a_actorId);
            if (leaving && TS_Instance.LeaveTown(a_actorId, ref TS_Instance.__f_m_leavingTourists(self), ref a_scheduleC, ref a_actionMapC))
                return true;
            TS_Instance.__f_m_taskCache(self).PotentialActions.Clear();
            if (self.TryConsumeHeldItem(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC,
                    ref TS_Instance.__f_m_taskCache(self).PotentialActions))
                return true;
            if (self.TryProcessFeelings(a_actorId, ref a_scheduleC)) return true;
            if (TouristTaskCache.__f_m_allDesiresMet(TS_Instance.__f_m_taskCache(self)) && !leaving) {
                FeelingsModule.Component feelC = FeelingsModule.Component.Components.Get(a_actorId);
                FeelingsModule.Component.__f_m_isLeaving(ref feelC) = true;
                feelC.Commit(true);
            }
            return false;
        }

        // Nothing worth doing: an item from the pool, else the "nothing to do" feeling (or the highest unmet desire's
        // feeling) once nothing was felt for m_nothingToDoTimeInSeconds, else the global idle archetype.
        [Restores(TSM_I, "TryGetAction_End")]
        public static bool TryGetAction_End(TS_Instance self, int a_actorId, TimeManager.LocalTimeTicker a_time, ref TS_ScheduleC a_scheduleC, ref TS_ActionMapC a_actionMapC) {
            if (self.ChooseItem(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC, TS_Instance.__f_m_taskCache(self).PotentialActions))
                return true;
            TS_Feeling feeling = self.GetNothingToDoFeeling(a_actorId, TouristTaskCache.__f_m_remainingDesires(TS_Instance.__f_m_taskCache(self)));
            CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
            if (!FeelingsModule.Component.HasFeltAnythingRecently(a_actorId, time.TotalTimeInSeconds, self.Source.m_nothingToDoTimeInSeconds, out double _)) {
                FeelingsModule.Component.AddFeeling(a_actorId, a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), feeling);
                self.TryProcessFeelings(a_actorId, ref a_scheduleC);
            } else {
                ActionArchetype idle = GlobalVars_Actions.Instance.Archetype_Idle;
                if (self.CanPerform(a_actorId, a_actorId, idle))
                    idle.TryExecute(a_actorId, a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC, false, true);
            }
            return true;
        }

        // ================================================================ feelings / held item

        // The unmet feeling of the highest remaining desire, else the configured "nothing to do" feeling.
        [Restores(TSM_I, "GetNothingToDoFeeling")]
        public static TS_Feeling GetNothingToDoFeeling(TS_Instance self, int a_actorId, List<StatType> a_remainingDesires) {
            StatType highest = StatModule.GetHighestStat(a_actorId, a_remainingDesires, true);
            if (highest is StatType_Desire desire) return desire.m_unmetFeeling;
            return self.Source.m_nothingToDoFeeling;
        }

        // Pending feelings run the global ProcessFeelings logic on the tourist.
        [Restores(TSM_I, "TryProcessFeelings")]
        public static bool TryProcessFeelings(TS_Instance self, int a_actorId, ref TS_ScheduleC a_scheduleC) {
            if (!FeelingsModule.Component.Components.TryGet(a_actorId, out FeelingsModule.Component feelC)) return false;
            List<FeelingHistory> feelings = FeelingsModule.Component.__f_m_currentFeelings(ref feelC);
            if (feelings == null || feelings.Count <= 0) return false;
            GlobalVars_Logic logicVars = GlobalVars.Get<GlobalVars_Logic>();
            var logicC = new LogicComponent(0, a_actorId, a_actorId, logicVars.ProcessFeelings);
            int logicId = LogicSystem.Execute(a_actorId, a_actorId, logicC);
            if (TS_ScheduleC.Components.TryGet(a_actorId, out TS_ScheduleC scheduleC)) {
                scheduleC.ActiveLogicId = logicId;
                TS_ScheduleC.Components.Commit(scheduleC, true);
            }
            a_scheduleC.ActiveLogicId = logicId;
            a_scheduleC.OnCompleteId = logicId;
            if (a_scheduleC.OnCompleteStats != null) a_scheduleC.OnCompleteStats.Clear();
            return true;
        }

        // The actor (or one of its children) holds an item actor.
        [Restores(TSM_I, "HasHeldItem")]
        public static bool HasHeldItem(int a_actorId) {
            if (!HoldModule.Component.Components.TryGetInChildren(a_actorId, out HoldModule.Component holdC, out int _)) return false;
            if (holdC.HeldActorId <= 0) return false;
            if (!ActorManager.Instance.m_actors.TryGetValue(holdC.HeldActorId, out Actor held)) return false;
            return Actor.__f_m_actorType(held) is ItemActorType;
        }

        // ================================================================ leaving / arrival

        // Counts the attempts; after 10 the tourist is destroyed. A tourist holding an item does not leave yet.
        [Restores(TSM_I, "LeaveTown")]
        public static bool LeaveTownCounted(int a_actorId, ref Dictionary<int, int> a_leavingTourists, ref TS_ScheduleC a_scheduleC, ref TS_ActionMapC a_actionMapC) {
            if (!a_leavingTourists.ContainsKey(a_actorId)) a_leavingTourists[a_actorId] = 0;
            a_leavingTourists[a_actorId] = a_leavingTourists[a_actorId] + 1;
            if (a_leavingTourists[a_actorId] > 10) {
                ActorManager.Instance.DestroyActorDeferred(a_actorId);
                return true;
            }
            if (TS_Instance.HasHeldItem(a_actorId)) return false;
            return TS_Instance.LeaveTown(a_actorId, ref a_scheduleC, ref a_actionMapC);
        }

        // Runs the global LeaveTown logic; a tourist whose leave logic cannot be set up is destroyed.
        [Restores(TSM_I, "LeaveTown")]
        public static bool LeaveTown(int a_actorId, ref TS_ScheduleC a_scheduleC, ref TS_ActionMapC a_actionMapC) {
            GlobalVariableManager.TryGet(out GlobalVars_Logic logicVars);
            if (!LogicSystem.TrySetupLogic(0, a_actorId, a_actorId, logicVars.LeaveTown, out LogicComponent logicC)) {
                Log.Error(string.Format("Tourist {0} is unable to leave town - destroying", a_actorId));
                if (logicC.Blackboard != null) logicC.Blackboard.ReturnToPool();
                ActorManager.Instance.DestroyActorDeferred(a_actorId);
                return true;
            }
            int logicId = LogicSystem.Execute(a_actorId, a_actorId, logicC);
            a_scheduleC.ActiveLogicId = logicId;
            a_scheduleC.OnCompleteId = logicId;
            if (a_scheduleC.OnCompleteStats == null) a_scheduleC.OnCompleteStats = new List<StatValueCollection.ApplyValue>();
            a_scheduleC.OnCompleteStats.Clear();
            a_scheduleC.LastActiveAction = SerializedAction.Create(logicC, null);
            a_scheduleC.LastActiveAction.CanRepeat = true;
            return true;
        }

        // Runs the global InitialTouristSpawn logic.
        [Restores(TSM_I, "DoInitialIdle")]
        public static bool DoInitialIdle(int a_actorId, ref TS_ScheduleC a_scheduleC, ref TS_ActionMapC a_actionMapC) {
            GlobalVariableManager.TryGet(out GlobalVars_Logic logicVars);
            if (!LogicSystem.TrySetupLogic(0, a_actorId, a_actorId, logicVars.InitialTouristSpawn, out LogicComponent logicC)) {
                if (logicC.Blackboard != null) logicC.Blackboard.ReturnToPool();
                return false;
            }
            int logicId = LogicSystem.Execute(a_actorId, a_actorId, logicC);
            a_scheduleC.ActiveLogicId = logicId;
            a_scheduleC.OnCompleteId = logicId;
            if (a_scheduleC.OnCompleteStats == null) a_scheduleC.OnCompleteStats = new List<StatValueCollection.ApplyValue>();
            a_scheduleC.OnCompleteStats.Clear();
            a_scheduleC.LastActiveAction = SerializedAction.Create(logicC, null);
            a_scheduleC.LastActiveAction.CanRepeat = false;
            return true;
        }

        // ================================================================ ticks

        [Restores(TSM_I, "Tick")]
        public static void Tick(TS_Instance self, TimeManager.LocalTimeTicker a_time) {
            if (!self.DoFeelingTick(a_time)) return;
            if (self.Source.m_tickStatsBetweenActions) return;
            for (int i = TS_Instance.__f_m_tourists(self).Count - 1; i >= 0; i--)
                self.TickTourist(TS_Instance.__f_m_tourists(self)[i], a_time);
        }

        [Restores(TSM_I, "TickTourist")]
        public static void TickTourist(TS_Instance self, int a_actorId, TimeManager.LocalTimeTicker a_time) {
            FeelingsModule.Component feelC = FeelingsModule.Component.Components.Get(a_actorId);
            if (FeelingsModule.Component.__f_m_isLeaving(ref feelC)) return;
            using (ThreadSafeListPool<StatType>.Get(out List<StatType> desires)) {
                bool allMet = false;
                if (!GameData_Feelings.Data.GetExitScore(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), out ExitScore score))
                    desires.AddRange(GlobalVars_Stats.GetDesireStats(a_actorId));
                else
                    score.GetRemainingDesires(ref desires, out allMet);
                self.TickFeelings(a_actorId, a_time);
                self.TickDesires(a_actorId, desires);
                self.TickUnmetDesires(a_actorId, desires);
            }
        }

        // Every LeaveTick (5) minutes of game time; the first call only starts the clock.
        [Restores(TSM_I, "DoFeelingTick")]
        public static bool DoFeelingTick(TS_Instance self, TimeManager.LocalTimeTicker a_time) {
            CalendarData data = CalendarManager.Instance.m_data;
            CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
            if (TS_Instance.__f_m_lastLeaveTimeTick(self).TotalTimeInSeconds == 0.0) {
                TS_Instance.__f_m_lastLeaveTimeTick(self) = CalendarTime.FromCalendarTime(data, time); // inlined natively
                return false;
            }
            int now = (int)Math.Floor(time.TotalTimeInSeconds / data.SecondsPerMinute);
            int last = (int)Math.Floor(TS_Instance.__f_m_lastLeaveTimeTick(self).TotalTimeInSeconds / data.SecondsPerMinute);
            if (now - last < TouristScheduleManager.LeaveTick) return false;
            TS_Instance.__f_m_lastLeaveTimeTick(self) = CalendarTime.FromCalendarTime(data, time);
            return true;
        }

        // Per tourist variant of the above, clock kept in m_lastLeaveTick.
        [Restores(TSM_I, "DoFeelingTick")]
        public static bool DoFeelingTickActor(TS_Instance self, int a_actorId, TimeManager.LocalTimeTicker a_time) {
            CalendarTime last = TS_Instance.__f_m_lastLeaveTick(self).GetValueOrDefault(a_actorId);
            CalendarData data = CalendarManager.Instance.m_data;
            CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
            if (last.TotalTimeInSeconds == 0.0) {
                TS_Instance.__f_m_lastLeaveTick(self)[a_actorId] = CalendarTime.FromCalendarTime(data, time);
                return false;
            }
            int now = (int)Math.Floor(time.TotalTimeInSeconds / data.SecondsPerMinute);
            int lastMinutes = (int)Math.Floor(last.TotalTimeInSeconds / data.SecondsPerMinute);
            if (now - lastMinutes < TouristScheduleManager.LeaveTick) {
                TS_Instance.__f_m_lastLeaveTick(self)[a_actorId] = last;
                return false;
            }
            TS_Instance.__f_m_lastLeaveTick(self)[a_actorId] = CalendarTime.FromCalendarTime(data, time);
            return true;
        }

        // The leave timer grows once nothing positive was felt for m_leavePauseTime minutes (outside the initial
        // cooldown); a full timer or a mood outside the mood range marks the tourist as leaving.
        [Restores(TSM_I, "TickFeelings")]
        public static bool TickFeelings(TS_Instance self, int a_actorId, TimeManager.LocalTimeTicker a_time) {
            FeelingsModule.Component feelC = FeelingsModule.Component.Components.Get(a_actorId);
            if (FeelingsModule.Component.__f_m_isLeaving(ref feelC)) return true;
            float mood = FeelingsModule.Component.__f_m_mood(ref feelC);
            CalendarData data = CalendarManager.Instance.m_data;
            bool dirty = false;
            int now = (int)Math.Floor(TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).TotalTimeInSeconds / data.SecondsPerMinute);
            int lastPositive = (int)Math.Floor(FeelingsModule.Component.__f_m_lastPositiveFeeling(ref feelC).TotalTimeInSeconds / data.SecondsPerMinute);
            if (now - lastPositive > self.Source.m_leavePauseTime && !self.IsInInitialCooldownPeriod(a_actorId, a_time)) {
                feelC.LeaveTimer = feelC.LeaveTimer + self.Source.m_leaveTimePerTick;
                dirty = true;
            }
            bool leave = feelC.LeaveTimer >= 1f;
            if (!leave) {
                FloatRange range = feelC.GetMoodRange();
                leave = range.Min >= mood || mood >= range.Max;
            }
            if (leave) {
                FeelingsModule.Component.__f_m_isLeaving(ref feelC) = true;
                feelC.Commit(true);
            } else if (dirty) {
                feelC.Commit(true);
            }
            return FeelingsModule.Component.__f_m_isLeaving(ref feelC);
        }

        // Desires not satisfied by the current action's on-complete stats grow by m_desireTickAmount (scaled by the
        // stat weight, and by the stat's cap when m_scaleDesireTickByCap).
        [Restores(TSM_I, "TickDesires")]
        public static void TickDesires(TS_Instance self, int a_actorId, List<StatType> a_desireStats) {
            TS_ScheduleC scheduleC = TS_ScheduleC.Components.Get(a_actorId);
            List<StatValueCollection.ApplyValue> onComplete = scheduleC.OnCompleteStats;
            StatModule.Component statC = StatModule.Component.Components.Get(a_actorId);
            bool dirty = false;
            if (scheduleC.OnCompleteStats == null) return;
            foreach (StatType stat in a_desireStats) {
                bool provided = false;
                foreach (StatValueCollection.ApplyValue value in onComplete) {
                    if (value.Stat == stat) { provided = true; break; }
                }
                if (provided) continue;
                TouristScheduleManager source = self.Source;
                if (!source.m_scaleDesireTickByCap) {
                    statC.AddValue(stat, statC.GetStatWeight(stat) * source.m_desireTickAmount);
                } else {
                    int cap = stat.Cap;
                    float tick = source.m_desireTickAmount;
                    statC.AddValue(stat, (float)cap * tick * statC.GetStatWeight(stat));
                }
                dirty = true;
            }
            if (dirty) statC.Commit(true);
        }

        // Tracks which desires are above their unmet threshold; newly unmet desires change the mood (archetype
        // override or the desire's own value) and the longest-unfelt "inform player" desire is barked as a feeling
        // while the tourist idles.
        [Restores(TSM_I, "TickUnmetDesires")]
        public static void TickUnmetDesires(TS_Instance self, int a_actorId, List<StatType> a_desireStats) {
            bool hasArchetype = NPCArchetypeSO.TryGetArchetype(a_actorId, out NPCArchetypeSO archetype);
            StatModule.Component statC = StatModule.Component.Components.Get(a_actorId);
            FeelingsModule.Component feelC = FeelingsModule.Component.Components.Get(a_actorId);
            double now = CalendarManager.Instance.m_time.TotalTimeInSeconds;
            bool dirty = false;
            double longest = 0.0;
            StatType_Desire barkDesire = null;
            foreach (StatType stat in a_desireStats) {
                int value = statC.GetStatValue(stat, false);
                int cap = statC.GetCap(stat, false); // inlined natively
                float threshold = self.Source.m_desireUnmetThreshold;
                if (hasArchetype) threshold = archetype.GetUnmetThreshold(stat, threshold);
                if (threshold < 0f) continue;
                if (!feelC.DesireIsUnmet(stat, (float)value > (float)cap * threshold)) continue;
                if (hasArchetype && stat is StatType_Desire desire) {
                    if (!archetype.TryGetMoodChange(desire, out float moodChange)) moodChange = desire.m_moodChangeOnUnmet;
                    feelC.AddMood(moodChange);
                    if (desire.m_informPlayerOfUnmet) {
                        if (!FeelingsModule.Component.HasFelt(a_actorId, now, desire.m_unmetFeeling, out double since)) since = double.MaxValue;
                        if (since > longest) {
                            longest = since;
                            barkDesire = desire;
                        }
                    }
                }
                dirty = true;
            }
            if (!dirty) return;
            feelC.Commit(true);
            if (barkDesire == null) return;
            if (FeelingsModule.Component.HasFeltAnythingRecently(a_actorId, now, self.Source.m_unmetDesireBarkInSeconds, out double _)) return;
            if (!TS_ScheduleC.Components.TryGet(a_actorId, out TS_ScheduleC scheduleC)) return;
            if (scheduleC.LastActiveAction.Archetype != GlobalVars_Actions.Instance.Archetype_Idle) return;
            FeelingsModule.Component.AddFeeling(a_actorId, a_actorId, CalendarManager.Instance.m_time, barkDesire.m_unmetFeeling);
        }

        // ================================================================ predicates

        [Restores(TSM_I, "HasJustArrived")]
        public static bool HasJustArrived(TS_Instance self, int a_actorId, CalendarTime a_time) {
            if (!SpawnedActorComponent.Components.TryGet(a_actorId, out SpawnedActorComponent spawnedC)) return false;
            return spawnedC.ArrivalTime.MinuteCount + 3 >= a_time.MinuteCount;
        }

        [Restores(TSM_I, "IsLeaving")]
        public static bool IsLeaving(TS_Instance self, int a_actorId) {
            FeelingsModule.Component feelC = FeelingsModule.Component.Components.Get(a_actorId);
            return FeelingsModule.Component.__f_m_isLeaving(ref feelC);
        }

        [Restores(TSM_I, "IsInInitialCooldownPeriod")]
        public static bool IsInInitialCooldownPeriod(TS_Instance self, int a_actorId, TimeManager.LocalTimeTicker a_time) {
            double total = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).TotalTimeInSeconds;
            int minutes = (int)Math.Floor(total / CalendarManager.Instance.m_data.SecondsPerMinute);
            return self.IsInInitialCooldownPeriod(a_actorId, minutes);
        }

        // Still within m_timeBeforeDistanceBlending minutes of the arrival.
        [Restores(TSM_I, "IsInInitialCooldownPeriod")]
        public static bool IsInInitialCooldownPeriodMinutes(TS_Instance self, int a_actorId, int a_totalTimeInMinutes) {
            if (!SpawnedActorComponent.Components.TryGet(a_actorId, out SpawnedActorComponent spawnedC)) return false;
            int arrival = (int)Math.Floor(spawnedC.ArrivalTime.TotalTimeInSeconds / CalendarManager.Instance.m_data.SecondsPerMinute);
            return a_totalTimeInMinutes - arrival < self.Source.m_timeBeforeDistanceBlending;
        }
    }
}
