using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Calendar;
using Core.Events;
using Core.Grids;
using Core.Managers.Common;
using Unity.Profiling;
using TS_Instance = Core.Actors.Actions.Scheduling.TouristScheduleManager.Instance;
using TS_ActionDefinition = Core.Actors.Modules.ActionsModule.ActionDefinition;

namespace GGT.Recovery.States {
    // TouristScheduleManager (SO side) and TouristScheduleManager.Instance, first part: construction, lifetime, event
    // listeners and the tracking of tourist targets (props / vehicles outside every zone in a tourist level whose
    // ActionsModule has actions open to the tourist permission; tourist spawn points go to m_tourists).
    // The action search (TryGetAction ...) is in RestoredTouristSchedB.cs.
    //
    // approx (whole file): component collections are read through the component's own static `Components` field where
    // native goes through the module-level getter (ActionsModule.Components, ...): same object, the module-level getters
    // are placeholders.
    public static class RestoredTouristSched {
        const string TSM = "Core.Actors.Actions.Scheduling.TouristScheduleManager";
        const string TSM_I = "Core.Actors.Actions.Scheduling.TouristScheduleManager/Instance";
        const string ISMI_SETOWNER = "Core.Actors.Actions.Scheduling.IScheduleManagerInstance.SetOwnerId";

        // ================================================================ TouristScheduleManager (SO)

        [Restores(TSM, ".ctor")]
        public static void Ctor(TouristScheduleManager self) {
            self.m_nothingToDoTimeInSeconds = 300.0;
            self.m_unmetDesireBarkInSeconds = 300.0;
            self.m_leavePauseTime = 10;
            self.m_leaveTimePerTick = 0.05f;
            self.m_desireUnmetThreshold = 0.75f;
            self.m_timeBeforeDistanceBlending = 15;
            self.MSPerIteration = 2.0;
        }

        [Restores(TSM, "GetManagerInstance")]
        public static IScheduleManagerInstance GetManagerInstance(TouristScheduleManager self) => self.CreateInstance();

        // ================================================================ Instance: construction

        [Restores(TSM_I, ".ctor")]
        public static void InstanceCtor(TS_Instance self) {
            TS_Instance.__f_m_touristActions(self) = new Dictionary<int, List<TS_ActionDefinition>>();
            TS_Instance.__f_m_actorCache(self) = new List<int>();
            TS_Instance.__f_m_tourists(self) = new List<int>();
            TS_Instance.__f_m_scheduleHistory(self) = new Stack<string>();
            TS_Instance.__f_m_lastLeaveTick(self) = new Dictionary<int, CalendarTime>();
            TS_Instance.__f_m_leavingTourists(self) = new Dictionary<int, int>();
            // native inlines the TouristSorter constructor (two Dictionary<StatType, float>)
            TS_Instance.__f_m_sorter(self) = new TouristSorter();
            TS_Instance.__f_m_taskCache(self) = new TouristTaskCache();
        }

        // approx: markers are created with `new ProfilerMarker(name)` (native: ProfilerUnsafeUtility.CreateMarker with
        // category 1 (Scripts), no flags: what that constructor does).
        [Restores(TSM_I, ".cctor")]
        public static void InstanceCctor() {
            TS_Instance.__f_s_tryGetAction() = new ProfilerMarker("TouristScheduleManager.TryGetAction");
            TS_Instance.__f_s_chooseAction() = new ProfilerMarker("TouristScheduleManager.TryGetAction - Choose");
            TS_Instance.__f_s_getSelfActions() = new ProfilerMarker("TouristScheduleManager.GetSelfActions");
            TS_Instance.__f_s_getDesiredActions() = new ProfilerMarker("TouristScheduleManager.GetDesiredActions");
            TS_Instance.__f_s_getAvailableActions() = new ProfilerMarker("TouristScheduleManager.GetAvailableActions");
            // native uses the GetAvailableActions name for this marker too
            TS_Instance.__f_s_isOnCooldown() = new ProfilerMarker("TouristScheduleManager.GetAvailableActions");
            TS_Instance.__f_s_filterAvailableActions() = new ProfilerMarker("TouristScheduleManager.FilterAvailableActions");
        }

        [Restores(TSM_I, "get_TouristActions")]
        public static Dictionary<int, List<TS_ActionDefinition>> get_TouristActions(TS_Instance self) => TS_Instance.__f_m_touristActions(self);

        // The exported class carries an empty explicit implementation that hides the default interface method
        // (native: the vtable slot points at IScheduleManagerInstance.SetOwnerId itself: Name, OwnerId, InitInternal).
        [Restores(TSM_I, ISMI_SETOWNER)]
        public static void SetOwnerId(TS_Instance self, string a_name, int a_ownerId) {
            self.Name = a_name;
            self.OwnerId = a_ownerId;
            self.InitInternal();
        }

        // ================================================================ Instance: lifetime

        // Offers every actor with an ActionsModule component to TryAddActor (newest first); the cache keeps the ones
        // that were added. Then registers the actor created / destroying and zone cell listeners.
        [Restores(TSM_I, "InitInternal")]
        public static void InitInternal(TS_Instance self) {
            List<int> cache = TS_Instance.__f_m_actorCache(self);
            cache.Clear();
            ActionsModule.Component.Components.GetActors(TS_Instance.__f_m_actorCache(self));
            for (int i = TS_Instance.__f_m_actorCache(self).Count - 1; i >= 0; i--) {
                int actorId = TS_Instance.__f_m_actorCache(self)[i];
                bool keep = false;
                if (!TS_Instance.__f_m_touristActions(self).ContainsKey(actorId)
                    && ActorManager.Instance.m_actors.TryGetValue(actorId, out Actor actor)
                    && self.TryAddActor(actor))
                    keep = true;
                if (!keep) TS_Instance.__f_m_actorCache(self).RemoveAt(i);
            }
            ActorManager.Instance.OnActorCreated.AddListener(new Action<Actor>(self.EVENT_OnActorCreated));
            ActorManager.Instance.OnActorDestroying.AddListener(new Action<int>(self.EVENT_OnActorDestroyed));
            GlobalEvents.OnZoneCellModified.AddListener(new Action<int, GridManager.Grid, int, bool>(self.EVENT_OnZoneFootprintModified));
        }

        [Restores(TSM_I, "OnCreatedInternal")]
        public static void OnCreatedInternal(TS_Instance self) { }

        [Restores(TSM_I, "OnDisposeInternal")]
        public static void OnDisposeInternal(TS_Instance self) {
            TS_Instance.__f_m_touristActions(self).Clear();
            TS_Instance.__f_m_actorCache(self).Clear();
            TS_Instance.__f_m_leavingTourists(self).Clear();
            TS_Instance.__f_m_lastLeaveTimeTick(self) = default;
            TS_Instance.__f_m_lastLeaveTick(self).Clear();
            // native inlines TouristTaskCache.Dispose: return the potential action collection to its pool
            TouristTaskCache cache = TS_Instance.__f_m_taskCache(self);
            cache.PotentialActions.Return();
            cache.PotentialActions = null;
            TS_Instance.__f_m_taskCache(self) = null;
            ActorManager.Instance.OnActorCreated.RemoveListener(new Action<Actor>(self.EVENT_OnActorCreated));
            ActorManager.Instance.OnActorDestroying.RemoveListener(new Action<int>(self.EVENT_OnActorDestroyed));
            GlobalEvents.OnZoneCellModified.RemoveListener(new Action<int, GridManager.Grid, int, bool>(self.EVENT_OnZoneFootprintModified));
        }

        // ================================================================ Instance: events

        [Restores(TSM_I, "EVENT_OnActorDestroyed")]
        public static void EVENT_OnActorDestroyed(TS_Instance self, int a_actorId) {
            TS_Instance.__f_m_touristActions(self).Remove(a_actorId);
            TS_Instance.__f_m_tourists(self).Remove(a_actorId);
            TS_Instance.__f_m_leavingTourists(self).Remove(a_actorId);
        }

        [Restores(TSM_I, "EVENT_OnActorCreated")]
        public static void EVENT_OnActorCreated(TS_Instance self, Actor a_obj) {
            self.TryAddActor(a_obj);
        }

        [Restores(TSM_I, "EVENT_OnZoneFootprintModified")]
        public static void EVENT_OnZoneFootprintModified(TS_Instance self, int a_zoneId, GridManager.Grid a_grid, int a_cellIndex, bool a_isAdd) {
            if (a_isAdd) self.EVENT_OnZoneFootprintAdded(a_zoneId, a_grid, a_cellIndex);
            else self.EVENT_OnZoneFootprintRemoved(a_zoneId, a_grid, a_cellIndex);
        }

        // A tourist-level cell became part of a zone: tracked targets standing on it are no longer valid.
        [Restores(TSM_I, "EVENT_OnZoneFootprintAdded")]
        public static void EVENT_OnZoneFootprintAdded(TS_Instance self, int a_zoneId, GridManager.Grid a_grid, int a_cellIndex) {
            if (!ActorUtils.IsInTouristLevel(a_zoneId)) return;
            foreach (int actorId in Grid2D<GridCell>.__f_m_cells(a_grid)[a_cellIndex].Actors) {
                if (!ActorManager.Instance.m_actors.TryGetValue(actorId, out Actor _)) continue;
                if (!TS_Instance.__f_m_touristActions(self).ContainsKey(actorId)) continue;
                self.EVENT_OnActorDestroyed(actorId);
            }
        }

        // A tourist-level cell left a zone: untracked props / vehicles standing on it are offered again.
        [Restores(TSM_I, "EVENT_OnZoneFootprintRemoved")]
        public static void EVENT_OnZoneFootprintRemoved(TS_Instance self, int a_zoneId, GridManager.Grid a_grid, int a_cellIndex) {
            if (!ActorUtils.IsInTouristLevel(a_zoneId)) return;
            foreach (int actorId in Grid2D<GridCell>.__f_m_cells(a_grid)[a_cellIndex].Actors) {
                if (!ActorManager.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                if (TS_Instance.__f_m_touristActions(self).ContainsKey(actorId)) continue;
                ActorType type = Actor.__f_m_actorType(actor);
                if (!(type is PropActorType) && !(type is VehicleActorType)) continue;
                // native inlines TryAddActor(Actor) here
                self.TryAddActor(actor);
            }
        }

        // ================================================================ Instance: tracking

        [Restores(TSM_I, "TryAddActor")]
        public static bool TryAddActorById(TS_Instance self, int a_actorId) {
            if (TS_Instance.__f_m_touristActions(self).ContainsKey(a_actorId)) return false;
            if (!ActorManager.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            return self.TryAddActor(actor);
        }

        // Tourist spawn points are remembered in m_tourists. Props and vehicles (not vegetation) outside every zone of
        // a tourist level get their tourist actions built.
        [Restores(TSM_I, "TryAddActor")]
        public static bool TryAddActor(TS_Instance self, Actor a_actor) {
            ActorType type = Actor.__f_m_actorType(a_actor);
            int actorId = Actor.__f_m_id(a_actor);
            if (type.Is(EActorTag.TouristSpawn)) {
                TS_Instance.__f_m_tourists(self).Add(actorId);
                return false;
            }
            if (TS_Instance.__f_m_touristActions(self).ContainsKey(actorId)) return false;
            if (!(type is PropActorType) && !(type is VehicleActorType)) return false;
            if (type.Is(EActorTag.Vegetation)) return false;
            // native inlines IsInValidLocation here
            if (!self.IsInValidLocation(a_actor)) return false;
            if (!ActionsModule.Component.Components.TryGet(actorId, out ActionsModule.Component actionsC)) return false;
            return self.BuildActions(ref actionsC);
        }

        // Outside every zone and in a tourist level.
        [Restores(TSM_I, "IsInValidLocation")]
        public static bool IsInValidLocation(TS_Instance self, Actor a_actor) {
            if (Actor.__f_m_zonesDirty(a_actor)) a_actor.RefreshZones(true);
            HashSet<int> zones = Actor.__f_m_zones(a_actor);
            if (zones != null && zones.Count > 0) return false;
            return ActorUtils.IsInTouristLevel(Actor.__f_m_id(a_actor));
        }

        // Collects the enabled actions of the module that list the tourist permission.
        [Restores(TSM_I, "BuildActions")]
        public static bool BuildActions(TS_Instance self, ref ActionsModule.Component a_component) {
            bool added = false;
            for (int i = 0; i < ActionsModule.__f_m_actions(a_component.Source).Length; i++) {
                TS_ActionDefinition def = ActionsModule.__f_m_actions(a_component.Source)[i];
                if (def.Disabled) continue;
                if (!def.Permissions.Contains(self.Source.m_touristPermission)) continue;
                Dictionary<int, List<TS_ActionDefinition>> actions = TS_Instance.__f_m_touristActions(self);
                actions.TryAdd(a_component.ActorId, new List<TS_ActionDefinition>());
                TS_Instance.__f_m_touristActions(self)[a_component.ActorId].Add(def);
                added = true;
                switch (def.Mode) {
                    case TS_ActionDefinition.EMode.Action:
                    case TS_ActionDefinition.EMode.VariableGroup:
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            return added;
        }
    }
}
