using System;
using System.Collections.Generic;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Spawning;
using Core.Actors.Types;
using Core.Common;
using Core.Data;
using Core.GameLogic;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.Sim.Systems;
using Core.Utils;
using UnityEngine;
using SMb_ActionMapC = Core.Actors.Modules.ActionMapModule.Component;
using SMb_GarbirdInstance = Core.Actors.Actions.Scheduling.GarbirdScheduleManager.Instance;
using SMb_History = Core.Actors.Actions.Scheduling.GarbirdScheduleManager.Instance.History;
using SMb_EAction = Core.Actors.Actions.Scheduling.GarbirdScheduleManager.Instance.EAction;
using SMb_ScheduleC = Core.Actors.Modules.ScheduleModule.Component;

namespace GGT.Recovery.States {
    // GarbirdScheduleManager (the garbage bird pest).
    //
    //   InitInternal: caches GlobalVars_Logic, the grid level of GameModeData.ExpectedPrimaryLevel, then BuildAll:
    //     m_touristCache    = spawned agent actors tagged 8 (EActorTag) on the target level
    //     m_garbageBinCache = garbage bins with StorageMethod.STORAGE on the target level
    //     (kept up to date by ActorManager.OnActorCreated / OnActorDestroying)
    //   TryGetAction (per bird, one History each):
    //     1. shooed often enough (PestModule ShooCount >= NumShoosUntilLeaveTown): SHOO_GARBIRD stat, Archetype_LeaveTown
    //     2. first action ever, or a player within m_playerDistanceCheck: Archetype_Idle
    //     3. TryMessWithBin (Garbird_Bins VR on the nearest non-empty bin), else TryMessWithTourist (Garbird_Scare VR
    //        on a random agent within m_touristSearchRange cells, never twice in a row), else Archetype_Idle
    //     every outcome is appended to History.ActionHistory; always reports "handled".
    //
    // Note: m_hasTargetLevel is never set by the native code of this type, so IsValidLevel always returns true.
    public static class RestoredSchedMiscB {
        const string GSM = "Core.Actors.Actions.Scheduling.GarbirdScheduleManager";
        const string GSM_I = "Core.Actors.Actions.Scheduling.GarbirdScheduleManager/Instance";
        const string GSM_H = "Core.Actors.Actions.Scheduling.GarbirdScheduleManager/Instance/History";
        const string ISMI_SETOWNER = "Core.Actors.Actions.Scheduling.IScheduleManagerInstance.SetOwnerId";

        // ================================================================ GarbirdScheduleManager (SO side)

        [Restores(GSM, ".ctor")]
        public static void Garbird_Ctor(GarbirdScheduleManager self) {
            self.m_touristSearchRange = 5;
            self.m_playerDistanceCheck = 3;
        }

        [Restores(GSM, "GetManagerInstance")]
        public static IScheduleManagerInstance Garbird_GetManagerInstance(GarbirdScheduleManager self) => self.CreateInstance();

        // ================================================================ GarbirdScheduleManager.Instance.History

        [Restores(GSM_H, "get_GetLastAction")]
        public static (int targetId, SMb_EAction action) History_get_GetLastAction(SMb_History self) {
            if (self.ActionHistory.Count == 0) return (-1, SMb_EAction.None);
            return self.ActionHistory[self.ActionHistory.Count - 1];
        }

        [Restores(GSM_H, "get_LastAction")]
        public static SMb_EAction History_get_LastAction(SMb_History self) {
            if (self.ActionHistory.Count == 0) return SMb_EAction.None;
            return self.ActionHistory[self.ActionHistory.Count - 1].action;
        }

        // ================================================================ GarbirdScheduleManager.Instance

        [Restores(GSM_I, ".ctor")]
        public static void GarbirdInstance_Ctor(SMb_GarbirdInstance self) {
            SMb_GarbirdInstance.__f_m_garbageBinCache(self) = new HashSet<int>();
            SMb_GarbirdInstance.__f_m_touristCache(self) = new HashSet<int>();
            SMb_GarbirdInstance.__f_m_garbirdHistory(self) = new Dictionary<int, SMb_History>();
        }

        // The exported class carries an empty explicit implementation that hides the default interface method
        // (native: the vtable slot points at IScheduleManagerInstance.SetOwnerId itself).
        [Restores(GSM_I, ISMI_SETOWNER)]
        public static void GarbirdInstance_SetOwnerId(SMb_GarbirdInstance self, string a_name, int a_ownerId) {
            self.Name = a_name;
            self.OwnerId = a_ownerId;
            self.InitInternal();
        }

        [Restores(GSM_I, "OnCreatedInternal")]
        public static void GarbirdInstance_OnCreatedInternal(SMb_GarbirdInstance self) => self.RegisterEventListeners();

        [Restores(GSM_I, "OnDisposeInternal")]
        public static void GarbirdInstance_OnDisposeInternal(SMb_GarbirdInstance self) => self.DeregisterEventListeners();

        [Restores(GSM_I, "Tick")]
        public static void GarbirdInstance_Tick(SMb_GarbirdInstance self, TimeManager.LocalTimeTicker a_time) { }

        [Restores(GSM_I, "InitInternal")]
        public static void GarbirdInstance_InitInternal(SMb_GarbirdInstance self) {
            SMb_GarbirdInstance.__f_m_logicCache(self) = GlobalVariableManager.Get<GlobalVars_Logic>();
            LevelData expected = GameModeData.ExpectedPrimaryLevel;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[expected.LevelIndex];
            if (grid == null) {
                Debug.LogError(string.Format("Unable to find instance of {0}", expected));
            } else {
                SMb_GarbirdInstance.__f_m_targetLevel(self) = Grid2D.__f_m_level(grid);
            }
            self.BuildAll();
        }

        [Restores(GSM_I, "RegisterEventListeners")]
        public static void GarbirdInstance_RegisterEventListeners(SMb_GarbirdInstance self) {
            SingletonManager<ActorManager>.Instance.OnActorCreated.AddListener(new Action<Actor>(self.EVENT_OnActorCreated));
            SingletonManager<ActorManager>.Instance.OnActorDestroying.AddListener(new Action<int>(self.EVENT_OnActorDestroyed));
        }

        [Restores(GSM_I, "DeregisterEventListeners")]
        public static void GarbirdInstance_DeregisterEventListeners(SMb_GarbirdInstance self) {
            SingletonManager<ActorManager>.Instance.OnActorCreated.RemoveListener(new Action<Actor>(self.EVENT_OnActorCreated));
            SingletonManager<ActorManager>.Instance.OnActorDestroying.RemoveListener(new Action<int>(self.EVENT_OnActorDestroyed));
        }

        [Restores(GSM_I, "EVENT_OnActorCreated")]
        public static void GarbirdInstance_EVENT_OnActorCreated(SMb_GarbirdInstance self, Actor a_obj) => self.TryAddActor(a_obj);

        [Restores(GSM_I, "EVENT_OnActorDestroyed")]
        public static void GarbirdInstance_EVENT_OnActorDestroyed(SMb_GarbirdInstance self, int a_obj) {
            SMb_GarbirdInstance.__f_m_garbageBinCache(self).Remove(a_obj);
            SMb_GarbirdInstance.__f_m_touristCache(self).Remove(a_obj);
            SMb_GarbirdInstance.__f_m_garbirdHistory(self).Remove(a_obj);
        }

        // Spawned actors first, then every garbage bin (native inlines TryAddActor in both loops).
        [Restores(GSM_I, "BuildAll")]
        public static void GarbirdInstance_BuildAll(SMb_GarbirdInstance self) {
            foreach (KeyValuePair<int, SpawnedActorComponent> pair in SpawnedActorComponent.Components.Actors) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(pair.Key, out Actor actor)) continue;
                self.TryAddActor(actor);
            }
            foreach (KeyValuePair<int, GarbageBinModule.Component> pair in GarbageBinModule.Component.Components.Actors) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(pair.Key, out Actor actor)) continue;
                self.TryAddActor(actor);
            }
        }

        // Agents tagged 8 go to the tourist cache, storing garbage bins to the bin cache (both only on the target level).
        [Restores(GSM_I, "TryAddActor")]
        public static void GarbirdInstance_TryAddActor(SMb_GarbirdInstance self, Actor a_obj) {
            int id = Actor.__f_m_id(a_obj);
            if (Actor.__f_m_actorType(a_obj) is AgentActorType agentType && agentType.Is((EActorTag)8) && self.IsValidLevel(id)) {
                SMb_GarbirdInstance.__f_m_touristCache(self).Add(id);
                return;
            }
            if (!GarbageBinModule.Component.Components.TryGet(id, out GarbageBinModule.Component binC)) return;
            if (binC.Source.Storage != GarbageBinModule.StorageMethod.STORAGE) return;
            if (!self.IsValidLevel(id)) return;
            SMb_GarbirdInstance.__f_m_garbageBinCache(self).Add(id);
        }

        [Restores(GSM_I, "IsValidLevel")]
        public static bool GarbirdInstance_IsValidLevel(SMb_GarbirdInstance self, int a_actorId) {
            if (!SMb_GarbirdInstance.__f_m_hasTargetLevel(self)) return true;
            if (!PositionModule.Component.Components.TryGet(a_actorId, out PositionModule.Component positionC)) return false;
            return PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref positionC)).LevelIndex
                == SMb_GarbirdInstance.__f_m_targetLevel(self).LevelIndex;
        }

        [Restores(GSM_I, "PlayerIsNearby")]
        public static bool GarbirdInstance_PlayerIsNearby(SMb_GarbirdInstance self, int a_actorId) {
            foreach (KeyValuePair<int, Core.Input.Wrapper.PlayerWrapperBase> pair in SingletonManager<PlayerManager>.Instance.m_players) {
                if (!GridHelper.TryGetDistanceOnSameLevel(pair.Key, a_actorId, out float distance)) continue;
                if ((float)self.Source.m_playerDistanceCheck > distance) return true;
            }
            return false;
        }

        [Restores(GSM_I, "TryGetAction")]
        public static bool GarbirdInstance_TryGetAction(SMb_GarbirdInstance self, int a_actorId, TimeManager.LocalTimeTicker a_time, ref SMb_ScheduleC a_scheduleC,
            ref SMb_ActionMapC a_actionMapC, out bool a_continueNextFrame) {
            if (!SMb_GarbirdInstance.__f_m_garbirdHistory(self).TryGetValue(a_actorId, out SMb_History history)) {
                history = new SMb_History();
                history.LastCheckedActivity = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).MinuteCount;
                SMb_GarbirdInstance.__f_m_garbirdHistory(self)[a_actorId] = history;
            }
            a_continueNextFrame = false;

            if (PestModule.Component.Components.TryGet(a_actorId, out PestModule.Component pestC) && pestC.ShooCount >= pestC.Source.NumShoosUntilLeaveTown) {
                Singleton<AchievementStats>.Instance.AddValue(-1, AchievementStatUnlock.ECode.SHOO_GARBIRD, 1, 1);
                ActionArchetype leave = GlobalVars_Actions.Instance.Archetype_LeaveTown;
                if (IndustryWorkExtensions.CanPerform(self, a_actorId, a_actorId, leave))
                    leave.TryExecute(a_actorId, a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC, false, true);
                return true;
            }

            if (history.ActionHistory.Count != 0 && !self.PlayerIsNearby(a_actorId)) {
                if (self.TryMessWithBin(history, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC, out int target)) {
                    history.ActionHistory.Add((target, SMb_EAction.Bin));
                    return true;
                }
                if (self.TryMessWithTourist(history, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC, out target)) {
                    history.ActionHistory.Add((target, SMb_EAction.Scare));
                    return true;
                }
            }

            ActionArchetype idle = GlobalVars_Actions.Instance.Archetype_Idle;
            if (IndustryWorkExtensions.CanPerform(self, a_actorId, a_actorId, idle))
                idle.TryExecute(a_actorId, a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC, false, true);
            history.ActionHistory.Add((-1, SMb_EAction.Idle));
            return true;
        }

        // Nearest non-empty bin first; when the last action was a bin that is no longer a candidate, nothing.
        [Restores(GSM_I, "TryMessWithBin")]
        public static bool GarbirdInstance_TryMessWithBin(SMb_GarbirdInstance self, SMb_History a_history, int a_actorId, TimeManager.LocalTimeTicker a_time,
            ref SMb_ScheduleC a_scheduleC, ref SMb_ActionMapC a_actionMapC, out int a_target) {
            a_target = -1;
            (int targetId, SMb_EAction action) last = a_history.GetLastAction;
            using (ThreadSafeListPool<int>.Get(out List<int> bins)) {
                Core.GameLogic.LogicGroup.VariableGroup group = SMb_GarbirdInstance.__f_m_logicCache(self).Garbird_Bins;
                if (!self.GetPotentialBins(a_actorId, ref bins)) return false;
                if (last.action == SMb_EAction.Bin && !bins.Contains(last.targetId)) return false;
                for (int i = 0; i < bins.Count; i++) {
                    if (ScheduleSystem.TryExecuteVR(a_actorId, bins[i], group, ref a_scheduleC, null, false)) {
                        a_target = bins[i];
                        return true;
                    }
                }
                return false;
            }
        }

        [Restores(GSM_I, "GetPotentialBins")]
        public static bool GarbirdInstance_GetPotentialBins(SMb_GarbirdInstance self, int a_actorId, ref List<int> a_sortedLocations) {
            foreach (int bin in SMb_GarbirdInstance.__f_m_garbageBinCache(self)) {
                StorageModule.Component storageC = StorageModule.Component.Components.Get(bin);
                if (storageC.StoredItems.Count == 0) continue;
                a_sortedLocations.Add(bin);
            }
            ActorUtils.SortByDistance(a_actorId, ref a_sortedLocations);
            return a_sortedLocations.Count > 0;
        }

        // A random agent (tag 8) within m_touristSearchRange cells; never two scares in a row.
        [Restores(GSM_I, "TryMessWithTourist")]
        public static bool GarbirdInstance_TryMessWithTourist(SMb_GarbirdInstance self, SMb_History a_history, int a_actorId, TimeManager.LocalTimeTicker a_time,
            ref SMb_ScheduleC a_scheduleC, ref SMb_ActionMapC a_actionMapC, out int a_target) {
            a_target = -1;
            if (a_history.ActionHistory.Count != 0 && a_history.ActionHistory[a_history.ActionHistory.Count - 1].action == SMb_EAction.Scare) return false;
            PositionModule.Component positionC = PositionModule.Component.Components.Get(a_actorId);
            using (ThreadSafeListPool<int>.Get(out List<int> agents)) {
                SingletonManager<ActorManager>.Instance.GetAgentsSpatial(PositionModule.Component.__f_m_levelPosition(ref positionC), self.Source.m_touristSearchRange, ref agents, true);
                BaseExtensions.Shuffle(agents, 0); // inlined natively
                foreach (int agent in agents) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(agent, out Actor actor)) continue;
                    if (!Actor.__f_m_actorType(actor).Is((EActorTag)8)) continue;
                    Core.GameLogic.LogicGroup.VariableGroup group = SMb_GarbirdInstance.__f_m_logicCache(self).Garbird_Scare;
                    if (ScheduleSystem.TryExecuteVR(a_actorId, agent, group, ref a_scheduleC, null, false)) {
                        a_target = agent;
                        return true;
                    }
                }
                return false;
            }
        }

        // ================================================================ leaf outside the areas (rule 4)

        // Fisher-Yates from the end down to a_startIndex + 1, using the thread-static s_rando.
        [Restores("Core.Utils.BaseExtensions", "Shuffle")]
        public static void BaseExtensions_Shuffle<T>(IList<T> a_list, int a_startIndex) {
            int count = a_list.Count;
            int min = Math.Max(a_startIndex + 1, 2);
            if (BaseExtensions.__f_s_rando() == null) BaseExtensions.__f_s_rando() = new Rando();
            while (count >= min) {
                int bound = count;
                count--;
                int index = BaseExtensions.__f_s_rando().Next(a_startIndex, bound);
                T first = a_list[index];
                T last = a_list[count];
                a_list[index] = last;
                a_list[count] = first;
            }
        }
    }
}
