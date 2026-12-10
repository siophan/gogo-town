using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Actors.Schedules;
using Core.Actors.Wander;
using Core.Calendar;
using Core.Calendar.Agenda;
using Core.Calendar.Agenda.Events;
using Core.Common.UIDValidation;
using Core.Data;
using Core.GameLogic;
using Core.Grids;
using Core.Managers.Common;
using Core.NPC;
using Core.RNG;
using Core.Serialization;
using Core.Spawning;
using Core.Stats;
using Core.Utils;
using RNG;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States
{
    // Native: AgendaEvent_CreateActor.txt, AgendaEvent_CreateSpawnable.txt, AgendaEvent_Weather.txt,
    // AgendaEventActorComponent.txt (ActorId +0, EventId +8), AgendaSO.txt, AgendaQueueSO*.txt, AgendaUtils.txt.
    public static class RestoredSpawnHubAgenda
    {
        const string CreateActor = "Core.Calendar.Agenda.Events.AgendaEvent_CreateActor";
        const string CreateSpawnable = "Core.Calendar.Agenda.Events.AgendaEvent_CreateSpawnable";
        const string Weather = "Core.Calendar.Agenda.Events.AgendaEvent_Weather";
        const string EvC = "Core.Calendar.Agenda.Events.AgendaEventActorComponent";
        const string Agenda = "Core.Calendar.Agenda.AgendaSO";
        const string Queue = "Core.Calendar.Agenda.AgendaQueueSO";

        // ---------------------------------------------------------------- AgendaEvent_CreateActor

        [Restores(CreateActor, ".ctor")]
        public static void CreateActor_Ctor(AgendaEvent_CreateActor self) { }

        [Restores(CreateActor, ".cctor")]
        public static void CreateActor_Cctor() => AgendaEvent_CreateActor.s_actorCache = new List<int>();

        // Creates the event's actor on the first free cell of the main grid and tags it with the event.
        [Restores(CreateActor, "OnBeginEventInternal")]
        public static bool CreateActor_OnBeginEventInternal(AgendaEvent_CreateActor self, int a_logicId)
        {
            if (!GridManager.Instance.TryGetMainGrid(out GridManager.Grid grid)) return false;
            GridCell[] cells = Grid2D<GridCell>.__f_m_cells(grid);
            for (int i = 0; i < cells.Length; i++)
            {
                GridCell cell = cells[i];
                if (!ActorUtils.IsFreeLocation(self.Actor, cell, Grid2D.__f_m_level(grid))) continue;
                Actor actor = ActorManager.Instance.CreateActorWithPosition(self.Actor,
                    new LevelPosition(cell.WorldPosition, Grid2D.__f_m_level(grid)), -1, null, "", -1, false, false, false, 0);
                AgendaEventActorComponent eventC = default;
                eventC.EventId = self.GUID;
                AgendaEventActorComponent.Components.Add(actor.Id, eventC, false, false);
                return true;
            }
            return false;
        }

        [Restores(CreateActor, "OnEndEventInternal")]
        public static void CreateActor_OnEndEventInternal(AgendaEvent_CreateActor self, int a_logicId, bool a_isTerminate)
        {
            if (!self.DestroyOnComplete) return;
            int actorId = self.TryGetSpawnedActor();
            if (actorId <= 0) return;
            ActorManager.Instance.DestroyActor(actorId, false);
        }

        // The actor tagged with this event, or -1.
        [Restores(CreateActor, "TryGetSpawnedActor")]
        public static int CreateActor_TryGetSpawnedActor(AgendaEvent_CreateActor self)
        {
            List<int> cache = AgendaEvent_CreateActor.s_actorCache;
            cache.Clear();
            AgendaEventActorComponent.Components.GetActors(cache);
            foreach (int actorId in AgendaEvent_CreateActor.s_actorCache)
            {
                AgendaEventActorComponent eventC = AgendaEventActorComponent.Components.Get(actorId);
                if (eventC.EventId == self.GUID) return actorId;
            }
            return -1;
        }

        // ---------------------------------------------------------------- AgendaEvent_CreateSpawnable

        [Restores(CreateSpawnable, ".ctor")]
        public static void CreateSpawnable_Ctor(AgendaEvent_CreateSpawnable self) { }

        [Restores(CreateSpawnable, "CanSchedule")]
        public static bool CreateSpawnable_CanSchedule(AgendaEvent_CreateSpawnable self)
        {
            if (self.m_onlyOneInstanceOfSpawnable && self.HasSpawned()) return false;
            return SpawnableTargetModule.HasSpawnableTargets(self.m_spawnable);
        }

        [Restores(CreateSpawnable, "CanBegin")]
        public static bool CreateSpawnable_CanBegin(AgendaEvent_CreateSpawnable self, CalendarTime a_time, CalendarData a_data)
        {
            if (!self.CanSchedule()) return false;
            if (self.m_spawnCondition == null) return true;
            // inlined ConditionSO.Evaluate(CalendarTime, CalendarData)
            return self.m_spawnCondition.Condition.Group.Evaluate(a_time, a_data);
        }

        // Spawns the spawnable at a random spawnable target, keeps it wandering there and tags it with the event.
        [Restores(CreateSpawnable, "OnBeginEventInternal")]
        public static bool CreateSpawnable_OnBeginEventInternal(AgendaEvent_CreateSpawnable self, int a_logicId)
        {
            if (!(self.m_spawnable is ISpawnable spawnable)) return false;
            using (ThreadSafeListPool<int>.Get(out List<int> targets))
            {
                if (!SpawnableTargetModule.TryGetSpawnableTargets(self.m_spawnable, ref targets)) return false;
                // inlined Rando.TryGetRandomElement
                Rando rng = Rando.transitory;
                if (targets == null || targets.Count == 0) return false;
                int target = targets[rng.Next(0, targets.Count)];
                PositionModule.Component posC = PositionModule.Component.Components.Get(target);
                Actor actor = spawnable.Spawn(PositionModule.Component.__f_m_levelPosition(ref posC));
                if (self.m_schedule != null)
                    ActorSchedule.Component.InjectSchedule(actor.Id, self.m_schedule, true);
                AgendaEventActorComponent eventC = default;
                eventC.EventId = self.GUID;
                AgendaEventActorComponent.Components.Add(actor.Id, eventC, false, false);
                SpawnedActorComponent.Components.Add(actor.Id, default(SpawnedActorComponent), false, false);
                WanderModule.Component.AddWanderTarget(actor.Id, target, 3);
                GlobalVars.Get<GlobalVars_Logic>().TriggerSpawnIn(actor.Id);
                return true;
            }
        }

        // With m_despawnOnComplete the spawned actor's leave stat is raised by its cap, so it heads home.
        [Restores(CreateSpawnable, "OnEndEventInternal")]
        public static void CreateSpawnable_OnEndEventInternal(AgendaEvent_CreateSpawnable self, int a_logicId, bool a_isTerminate)
        {
            if (!self.m_despawnOnComplete) return;
            int actorId = self.TryGetSpawnedActor();
            if (actorId <= 0) return;
            StatType leaveStat = GlobalVars_Stats.Instance.LeaveStat;
            StatModule.Component statC = StatModule.Component.Components.Get(actorId);
            int cap = statC.GetCap(leaveStat, true); // inlined natively
            statC.SetRawStatValue(leaveStat, statC.GetRawStatValue(leaveStat, true) + cap, true);
        }

        [Restores(CreateSpawnable, "TryGetSpawnedActor")]
        public static int CreateSpawnable_TryGetSpawnedActor(AgendaEvent_CreateSpawnable self)
        {
            using (ThreadSafeListPool<int>.Get(out List<int> actors))
            {
                AgendaEventActorComponent.Components.GetActors(actors);
                foreach (int actorId in actors)
                {
                    AgendaEventActorComponent eventC = AgendaEventActorComponent.Components.Get(actorId);
                    if (eventC.EventId == self.GUID) return actorId;
                }
                return -1;
            }
        }

        // NPC definitions: any live NPC using it; archetypes: any spawned actor from it.
        [Restores(CreateSpawnable, "HasSpawned")]
        public static bool CreateSpawnable_HasSpawned(AgendaEvent_CreateSpawnable self)
        {
            using (ThreadSafeListPool<int>.Get(out List<int> actors))
            {
                if (self.m_spawnable is NPCDefSO)
                {
                    NPCDefinitionModule.Component.Components.GetActors(actors);
                    foreach (int actorId in actors)
                    {
                        NPCDefinitionModule.Component defC = NPCDefinitionModule.Component.Components.Get(actorId);
                        if (defC.m_npcDef == self.m_spawnable) return true;
                    }
                    return false;
                }
                if (self.m_spawnable is NPCArchetypeSO)
                {
                    SpawnedActorComponent.Components.GetActors(actors);
                    foreach (int actorId in actors)
                    {
                        SpawnedActorComponent spawnedC = SpawnedActorComponent.Components.Get(actorId);
                        if (spawnedC.SourceSpawnable == self.m_spawnable) return true;
                    }
                }
                return false;
            }
        }

        // ---------------------------------------------------------------- AgendaEvent_Weather

        [Restores(Weather, ".ctor")]
        public static void Weather_Ctor(AgendaEvent_Weather self) { }

        [Restores(Weather, "CanSchedule")]
        public static bool Weather_CanSchedule(AgendaEvent_Weather self)
        {
            if (self.m_weatherCondition == null) return true;
            // inlined ConditionSO.Evaluate(int)
            return self.m_weatherCondition.Condition.Group.Evaluate(1, 1);
        }

        [Restores(Weather, "OnLoadEventInternal")]
        public static void Weather_OnLoadEventInternal(AgendaEvent_Weather self) =>
            EnviroManager.Instance.BeginWeather(self.m_weatherDataRef, true);

        [Restores(Weather, "OnBeginEventInternal")]
        public static bool Weather_OnBeginEventInternal(AgendaEvent_Weather self, int a_logicId)
        {
            EnviroManager.Instance.BeginWeather(self.m_weatherDataRef, false);
            return true;
        }

        [Restores(Weather, "OnEndEventInternal")]
        public static void Weather_OnEndEventInternal(AgendaEvent_Weather self, int a_logicId, bool a_isTerminate) =>
            EnviroManager.Instance.EndWeather(self.m_weatherDataRef);

        [Restores(Weather, "OnLoad_Client")]
        public static void Weather_OnLoad_Client(AgendaEvent_Weather self) =>
            EnviroManager.Instance.BeginWeather(self.m_weatherDataRef, true);

        [Restores(Weather, "OnBegin_Client")]
        public static void Weather_OnBegin_Client(AgendaEvent_Weather self) =>
            EnviroManager.Instance.BeginWeather(self.m_weatherDataRef, false);

        [Restores(Weather, "OnEnd_Client")]
        public static void Weather_OnEnd_Client(AgendaEvent_Weather self) =>
            EnviroManager.Instance.EndWeather(self.m_weatherDataRef);

        // ---------------------------------------------------------------- AgendaEventActorComponent

        [Restores(EvC, "TryGet")]
        public static bool EvC_TryGet(ref AgendaEventActorComponent self, int a_actorId) =>
            AgendaEventActorComponent.Components.TryGet(a_actorId, out self);

        [Restores(EvC, "Add")]
        public static void EvC_Add(ref AgendaEventActorComponent self, int a_actorId, bool a_replaceIfExists) =>
            AgendaEventActorComponent.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(EvC, "Commit")]
        public static void EvC_Commit(ref AgendaEventActorComponent self, bool a_triggerChangeEvent) =>
            AgendaEventActorComponent.Components.Commit(self, a_triggerChangeEvent);

        [Restores(EvC, "TryGetInChildren")]
        public static bool EvC_TryGetInChildren(ref AgendaEventActorComponent self, int a_parentId, out IActorComponent a_component, out int a_actorId)
        {
            bool found = AgendaEventActorComponent.Components.TryGetInChildren(a_parentId, out AgendaEventActorComponent child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(EvC, "ClearComponents")]
        public static void EvC_ClearComponents(ref AgendaEventActorComponent self) => AgendaEventActorComponent.Components.ClearComponents();

        [Restores(EvC, "Dispose")]
        public static void EvC_Dispose(ref AgendaEventActorComponent self) => self.Commit(true);

        [Restores(EvC, "Serialize")]
        public static void EvC_Serialize(ref AgendaEventActorComponent self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(EvC, "SerializeChild")]
        public static void EvC_SerializeChild(ref AgendaEventActorComponent self, Serializer a_serializer) =>
            self.EventId.AddSerialize(a_serializer, 14);

        [Restores(EvC, "SetDefaultValues")]
        public static void EvC_SetDefaultValues(ref AgendaEventActorComponent self) { }

        // ---------------------------------------------------------------- AgendaSO

        [Restores(Agenda, ".ctor")]
        public static void Agenda_Ctor(AgendaSO self) { }

        [Restores(Agenda, ".cctor")]
        public static void Agenda_Cctor() => AgendaSO.s_tempList = new List<AgendaSO.EventRule>();

        // Every rule of the category gets one roll of its chance per potential start time (each success adds it once);
        // the result is trimmed at random to the category's MaxPerDay and appended to a_outList.
        [Restores(Agenda, "SelectCategoryEvents")]
        public static void Agenda_SelectCategoryEvents(CalendarTime a_time, CalendarData a_data, AgendaCategorySO a_category,
            List<AgendaSO.EventRule> a_inList, ref List<AgendaSO.EventRule> a_outList)
        {
            AgendaSO.s_tempList.Clear();
            for (int i = 0; i < a_inList.Count; i++)
            {
                AgendaSO.EventRule rule = a_inList[i];
                if (rule.Event.Category != a_category) continue;
                for (int s = 0; s < rule.PotentialStartTimes.Length; s++)
                    if (rule.Chance.GetTransitoryChance())
                        AgendaSO.s_tempList.Add(rule);
            }
            if (a_category.MaxPerDay > 0)
            {
                // inlined Rando.ClampList
                Rando rng = Rando.transitory;
                int max = a_category.MaxPerDay;
                while (AgendaSO.s_tempList.Count > max)
                    AgendaSO.s_tempList.RemoveAt(rng.Next(AgendaSO.s_tempList.Count));
            }
            a_outList.AddRange(AgendaSO.s_tempList);
        }

        [Restores(Agenda, "UIDSourceCount")]
        public static int Agenda_UIDSourceCount(AgendaSO self, int a_validatorIndex)
        {
            if (a_validatorIndex == 0) return self.CategoryRules.Length;
            if (a_validatorIndex == 1) return self.EventRules.Length;
            throw new IndexOutOfRangeException();
        }

        [Restores(Agenda, "GetUIDSourceAt")]
        public static IUIDSource Agenda_GetUIDSourceAt(AgendaSO self, int a_validatorIndex, int a_index)
        {
            if (a_validatorIndex == 0) return self.CategoryRules[a_index];
            if (a_validatorIndex == 1) return self.EventRules[a_index];
            throw new IndexOutOfRangeException();
        }

        [Restores(Agenda, "SetUIDSourceAt")]
        public static void Agenda_SetUIDSourceAt(AgendaSO self, int a_validatorIndex, int a_index, UID a_uid)
        {
            if (a_validatorIndex == 0)
            {
                AgendaSO.CategoryRule rule = self.CategoryRules[a_index];
                AgendaSO.CategoryRule.__f_m_id(ref rule) = a_uid; // inlined set_ID
                self.CategoryRules[a_index] = rule;
                return;
            }
            if (a_validatorIndex == 1)
            {
                AgendaSO.EventRule rule = self.EventRules[a_index];
                AgendaSO.EventRule.__f_m_id(ref rule) = a_uid; // inlined set_ID
                self.EventRules[a_index] = rule;
                return;
            }
            throw new IndexOutOfRangeException();
        }

        [Restores("Core.Calendar.Agenda.AgendaCategorySO", ".ctor")]
        public static void Category_Ctor(AgendaCategorySO self) { }

        [Restores("Core.Calendar.Agenda.Events.LeaderboardChallenge", ".ctor")]
        public static void LeaderboardChallenge_Ctor(LeaderboardChallenge self) { }

        [Restores("Core.Calendar.Agenda.AgendaItem", "SetDefaultValues")]
        public static void AgendaItem_SetDefaultValues(ref AgendaItem self) { }

        [Restores("Core.Calendar.Agenda.AgendaUtils", "GetPrintableAgenda")]
        public static AgendaUtils.AgendaDisplay GetPrintableAgenda(CalendarTime a_time, bool a_showAll) =>
            new AgendaUtils.AgendaDisplay(CalendarManager.Instance.m_data, a_time, a_showAll);

        // ---------------------------------------------------------------- AgendaQueueSO (+ nested)

        [Restores(Queue, ".ctor")]
        public static void Queue_Ctor(AgendaQueueSO self) { }

        [Restores(Queue + "/AgendaQueue", ".ctor")]
        public static void QueueAgendaQueue_Ctor(AgendaQueueSO.AgendaQueue self) { }

        [Restores(Queue + "/AgendaQueueData", ".ctor")]
        public static void QueueData_Ctor(AgendaQueueSO.AgendaQueueData self) { }

        [Restores(Queue + "/AgendaQueueItem", ".ctor")]
        public static void QueueItem_Ctor(AgendaQueueSO.AgendaQueueItem self) { }

        [Restores(Queue + "/Empty", ".ctor")]
        public static void QueueEmpty_Ctor(AgendaQueueSO.Empty self) { }

        [Restores(Queue + "/TriggerEvent", ".ctor")]
        public static void QueueTriggerEvent_Ctor(AgendaQueueSO.TriggerEvent self) { }

        [Restores(Queue + "/TriggerEventChance", ".ctor")]
        public static void QueueTriggerEventChance_Ctor(AgendaQueueSO.TriggerEventChance self) { }

        [Restores(Queue + "/TriggerEventChance", "GetEvent")]
        public static AgendaEventSO TriggerEventChance_GetEvent(AgendaQueueSO.TriggerEventChance self, AgendaQueueSO a_source) =>
            self.Chance.GetChance() ? self.Event : null;

        [Restores(Queue + "/TriggerEventChance", "Contains")]
        public static bool TriggerEventChance_Contains(AgendaQueueSO.TriggerEventChance self, AgendaEventSO a_event) =>
            self.Event == a_event;

        [Restores(Queue + "/TriggerRandomEvent", ".ctor")]
        public static void QueueTriggerRandomEvent_Ctor(AgendaQueueSO.TriggerRandomEvent self) { }

        // Rolls a copy of the table biased by the queue's round-robin group and records the pick in that group.
        [Restores(Queue + "/TriggerRandomEvent", "GetEvent")]
        public static AgendaEventSO TriggerRandomEvent_GetEvent(AgendaQueueSO.TriggerRandomEvent self, AgendaQueueSO a_source)
        {
            if (self.Events == null) return null;
            WeightedOptionTable<AgendaEventSO> table = self.Events.Clone(); // inlined natively
            RandoGameData.Instance.GetHistory(a_source.RoundRobinGroupSource).RoundRobin(table);
            if (!table.TryRoll(Rando.transitory, out AgendaEventSO result)) return null;
            RandoGameData.Instance.GetHistory(a_source.RoundRobinGroupSource).AddHistory(((IUIDSource)result).ID);
            return result;
        }

        [Restores(Queue + "/TriggerRandomEvent", "Contains")]
        public static bool TriggerRandomEvent_Contains(AgendaQueueSO.TriggerRandomEvent self, AgendaEventSO a_event)
        {
            if (self.Events == null) return false;
            foreach (WeightedOption<AgendaEventSO> option in self.Events.Options)
                if (option.Option == a_event) return true;
            return false;
        }
    }
}
