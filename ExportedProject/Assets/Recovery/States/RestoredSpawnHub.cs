using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Calendar.Agenda;
using Core.Calendar.Agenda.Events;
using Core.Debugging;
using Core.GameLogic;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Spawning;
using Core.Utils;
using UnityEngine;
using HubC = Core.Actors.Modules.Spawning.SpawnHubModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States
{
    // Native: SpawnHubModule_NestedType_Component.txt (0x180e3e750..), AgendaEvent_Spawn.txt, AgendaEventSO.txt.
    // SpawnHubModule.Component layout: ActorId +0, Source +8, ActiveSpawner +0x10, ActiveSpawnEvent +0x18, State +0x20,
    // LastSpawnTime +0x28, PendingSpawnables +0x30, CalculatedSpawns +0x38, ForcedSpawns +0x40, SpawnOutTimer +0x48.
    // The per-frame work (spawner movement, candidate creation) is SpawningSystem's; Spawn() only arms the hub.
    public static class RestoredSpawnHub
    {
        const string C = "Core.Actors.Modules.Spawning.SpawnHubModule/Component";
        const string Spawn = "Core.Calendar.Agenda.Events.AgendaEvent_Spawn";
        const string Ev = "Core.Calendar.Agenda.AgendaEventSO";

        const float SPAWN_OUT_MAX_WAIT_TIME = 30f;

        // ---------------------------------------------------------------- SpawnHubModule.Component

        [Restores(C, "SerializeChild")]
        public static void SerializeChild(ref HubC self, Serializer a_serializer)
        {
            a_serializer.AddInt(14, ref self.ActiveSpawner, 0);
            a_serializer.AddSO(14, ref self.ActiveSpawnEvent, null);
            a_serializer.AddEnum(14, ref self.State, HubC.EState.Idle); // inlined natively
            // approx: native passes no visible version to these two calls (dead-argument elimination); 14 like the rest
            a_serializer.AddChildList(14, ref self.PendingSpawnables, new List<ChosenSpawnable>());
            a_serializer.AddChildList(14, ref self.ForcedSpawns, new List<ChosenSpawnable>());
            a_serializer.AddDouble(14, ref self.LastSpawnTime, 0.0);
            a_serializer.AddBool(14, ref self.CalculatedSpawns, false);
            a_serializer.AddFloat(14, ref self.SpawnOutTimer, 0f);
        }

        [Restores(C, "SetDefaultValues")]
        public static void SetDefaultValues(ref HubC self) { }

        // Removes the hub's spawner; a hub whose event asks for it is destroyed, otherwise it goes back to idle.
        [Restores(C, "Terminate")]
        public static void Terminate(int a_id)
        {
            if (!HubC.Components.TryGet(a_id, out HubC hub)) return;
            if (hub.ActiveSpawner > 0)
            {
                ActorManager.Instance.DestroyActor(hub.ActiveSpawner, false);
                hub.ActiveSpawner = 0;
            }
            if (hub.ActiveSpawnEvent != null && hub.ActiveSpawnEvent.DestroyHubOnComplete)
            {
                ActorManager.Instance.DestroyActor(hub.ActorId, false);
                return;
            }
            hub.ActiveSpawnEvent = null;
            hub.State = HubC.EState.Idle;
            HubC.Components.Commit(hub, true);
        }

        // Arms the hub for a spawn wave (In) or the departure (Out): makes sure the right spawner actor exists at the
        // hub's spawn-in position and starts it.
        [Restores(C, "Spawn")]
        public static bool SpawnHub_Spawn(int a_id, AgendaEvent_Spawn a_sourceEvent, HubC.EState a_state)
        {
            ActorComponent actorC = ActorComponent.Components.Get(a_id);
            if (!actorC.IsActive && a_state == HubC.EState.In) return false;
            if (a_state != HubC.EState.In && a_state != HubC.EState.Out)
            {
                Log.Error(LogFilters.NPC_Spawner, string.Format("{0} is not a valid param, only In/Out are accepted", a_state), null);
                return false;
            }
            if (!HubC.Components.TryGet(a_id, out HubC hub))
            {
                Log.Error(LogFilters.NPC_Spawner, string.Format("Unable to find SpawnHubModule on {0}", a_id), null);
                return false;
            }
            if (hub.State != HubC.EState.Idle)
            {
                Log.Error(LogFilters.NPC_Spawner, string.Format("Only one spawner at a time. {0} is currently in state {1}, not Idle", a_id, hub.State), null);
                return false;
            }
            if (a_state == HubC.EState.In)
            {
                if (hub.ActiveSpawnEvent != null)
                {
                    Log.Error(LogFilters.NPC_Spawner, string.Format("Unable to spawn in, {0} already has an active spawner: {1}", a_id, hub.ActiveSpawnEvent), null);
                    return false;
                }
            }
            else if (hub.ActiveSpawnEvent == null)
                return false;

            hub.ActiveSpawnEvent = a_sourceEvent;
            hub.State = a_state;
            ActorType spawnerType = a_sourceEvent.CustomSpawner != null
                ? a_sourceEvent.CustomSpawner
                : SpawnHubModule.__f_m_spawnerType(hub.Source);

            if (hub.ActiveSpawner > 0)
            {
                ActorType current = ActorManager.Instance.GetActorType(hub.ActiveSpawner);
                if (current != spawnerType)
                {
                    ActorManager.Instance.DestroyActor(hub.ActiveSpawner, false);
                    hub.ActiveSpawner = 0;
                }
            }
            if (hub.ActiveSpawner <= 0)
            {
                PositionModule.Component posC = PositionModule.Component.Components.Get(a_id);
                hub.Source.SpawnInPosition.GetPositionAndHeading(a_id, out Vector3 offset, out Quaternion _);
                ref LevelPosition lp = ref PositionModule.Component.__f_m_levelPosition(ref posC);
                // inlined LevelPosition.WorldPosition and LevelPosition(Vector3, Level)
                Vector3 world = LevelPosition.__f_m_localOffsetRotation(ref lp) == 0
                    ? LevelPosition.__bf_RawWorldPosition(ref lp)
                    : LevelPosition.__bf_RotatedWorldPosition(ref lp);
                LevelPosition spawnPos = new LevelPosition(world + offset, LevelPosition.__f_m_level(ref lp));
                Actor spawner = ActorManager.Instance.CreateActorWithPosition(spawnerType, spawnPos, a_id, null, "", -1, false, false, false, 0);
                hub.ActiveSpawner = spawner.Id;
            }

            if (!SpawnerModule.Component.Components.TryGet(hub.ActiveSpawner, out SpawnerModule.Component spawnerC))
            {
                Log.Error(LogFilters.NPC_Spawner, string.Format("Unable to find Spawner on {0}", hub.ActiveSpawner), null);
                return false;
            }
            if (a_state == HubC.EState.Out) hub.SpawnOutTimer = SPAWN_OUT_MAX_WAIT_TIME;
            hub.ActiveSpawner = spawnerC.ActorId;
            spawnerC.SpawnIn(hub.ActorId);
            SpawnerModule.Component.Components.Commit(spawnerC, true);
            HubC.Components.Commit(hub, true);
            return true;
        }

        // Forced spawns first, then the calculated ones; each call consumes the head of the list.
        [Restores(C, "GetNextCandidate")]
        public static ChosenSpawnable GetNextCandidate(ref HubC self)
        {
            if (self.ForcedSpawns != null && self.ForcedSpawns.Count > 0)
            {
                ChosenSpawnable forced = self.ForcedSpawns[0];
                self.ForcedSpawns.RemoveAt(0);
                return forced;
            }
            if (self.PendingSpawnables != null && self.PendingSpawnables.Count > 0)
            {
                ChosenSpawnable pending = self.PendingSpawnables[0];
                self.PendingSpawnables.RemoveAt(0);
                return pending;
            }
            throw new Exception(string.Format("No candidates left in {0}", self.ActorId));
        }

        // A random local despawn position of the hub, else the hub's own position.
        [Restores(C, "GetExitPosition")]
        public static LevelPosition GetExitPosition(ref HubC self)
        {
            PositionModule.Component posC = PositionModule.Component.Components.Get(self.ActorId);
            Rando rng = Rando.transitory;
            List<ActorPosition> positions = self.Source.LocalDespawnPositions;
            // inlined Rando.TryGetRandomElement
            if (positions != null && positions.Count != 0)
            {
                ActorPosition chosen = positions[rng.Next(0, positions.Count)];
                chosen.GetPositionAndHeading(self.ActorId, out Vector3 offset, out Quaternion _);
                ref LevelPosition lp = ref PositionModule.Component.__f_m_levelPosition(ref posC);
                Vector3 world = LevelPosition.__f_m_localOffsetRotation(ref lp) == 0
                    ? LevelPosition.__bf_RawWorldPosition(ref lp)
                    : LevelPosition.__bf_RotatedWorldPosition(ref lp);
                return new LevelPosition(world + offset, LevelPosition.__f_m_level(ref lp));
            }
            return PositionModule.Component.__f_m_levelPosition(ref posC);
        }

        // A random optional end position after despawning, else the exit position.
        [Restores(C, "GetOptionalEndPosition")]
        public static LevelPosition GetOptionalEndPosition(ref HubC self)
        {
            PositionModule.Component posC = PositionModule.Component.Components.Get(self.ActorId);
            Rando rng = Rando.transitory;
            List<ActorPosition> positions = self.Source.LocalOptionalDespawnEndPositions;
            // inlined Rando.TryGetRandomElement
            if (positions != null && positions.Count != 0)
            {
                ActorPosition chosen = positions[rng.Next(0, positions.Count)];
                chosen.GetPositionAndHeading(self.ActorId, out Vector3 offset, out Quaternion _);
                ref LevelPosition lp = ref PositionModule.Component.__f_m_levelPosition(ref posC);
                Vector3 world = LevelPosition.__f_m_localOffsetRotation(ref lp) == 0
                    ? LevelPosition.__bf_RawWorldPosition(ref lp)
                    : LevelPosition.__bf_RotatedWorldPosition(ref lp);
                return new LevelPosition(world + offset, LevelPosition.__f_m_level(ref lp));
            }
            return self.GetExitPosition();
        }

        // ---------------------------------------------------------------- AgendaEvent_Spawn

        [Restores(Spawn, ".ctor")]
        public static void Spawn_Ctor(AgendaEvent_Spawn self) => self.TimeBetweenSpawns = 1f;

        // Only schedulable while the town has a hub of the event's type.
        [Restores(Spawn, "CanSchedule")]
        public static bool Spawn_CanSchedule(AgendaEvent_Spawn self) => ActorManager.Instance.HasActorOfType(self.SpawnHub);

        // The custom exit logic while the actor's hub is sending its spawner out, otherwise the emergency exit.
        [Restores(Spawn, "GetExitLogic")]
        public static VariableGroupSO Spawn_GetExitLogic(AgendaEvent_Spawn self, SpawnedActorComponent a_spawnedActor)
        {
            int hubId = a_spawnedActor.SourceHub;
            // inlined ActorManager.TryGetActor
            if (ActorManager.Instance.m_actors.TryGetValue(hubId, out Actor _)
                && HubC.Components.TryGet(hubId, out HubC hub)
                && hub.ActiveSpawnEvent != null
                && hub.State == HubC.EState.Out
                && self.CustomExitLogic != null)
                return self.CustomExitLogic;
            return self.EmergencyExitLogic;
        }

        [Restores(Spawn, "GetEnterLogic")]
        public static VariableGroupSO Spawn_GetEnterLogic(AgendaEvent_Spawn self, SpawnedActorComponent a_spawnedActor) =>
            self.CustomEnterLogic;

        [Restores(Spawn, "OnBeginEventInternal")]
        public static bool Spawn_OnBeginEventInternal(AgendaEvent_Spawn self, int a_logicId)
        {
            Actor hub = ActorManager.Instance.GetFirstActorOfType(self.SpawnHub);
            if (hub == null) return false;
            return HubC.Spawn(hub.Id, self, HubC.EState.In);
        }

        // Sends the spawner back out, or (NoExitSpawn) lets the hub finish without one.
        [Restores(Spawn, "OnEndEventInternal")]
        public static void Spawn_OnEndEventInternal(AgendaEvent_Spawn self, int a_logicId, bool a_isTerminate)
        {
            Actor hub = ActorManager.Instance.GetFirstActorOfType(self.SpawnHub);
            if (hub == null) return;
            if (self.NoExitSpawn)
            {
                if (!HubC.Components.TryGet(hub.Id, out HubC hubC)) return;
                hubC.State = HubC.EState.Finishing;
                hubC.SpawnOutTimer = 0f;
                hubC.Commit(true);
                return;
            }
            HubC.Spawn(hub.Id, self, HubC.EState.Out);
        }

        [Restores(Spawn, "OnTerminateEventInternal")]
        public static void Spawn_OnTerminateEventInternal(AgendaEvent_Spawn self)
        {
            Actor hub = ActorManager.Instance.GetFirstActorOfType(self.SpawnHub);
            if (hub == null) return;
            HubC.Terminate(hub.Id);
        }

        // Ended once the hub no longer runs this event, or has gone back to idle.
        [Restores(Spawn, "HasEndedInternal")]
        public static bool Spawn_HasEndedInternal(AgendaEvent_Spawn self, AgendaItem a_event)
        {
            Actor hub = ActorManager.Instance.GetFirstActorOfType(self.SpawnHub);
            if (hub == null) return true;
            HubC hubC = HubC.Components.Get(hub.Id);
            if (hubC.ActiveSpawnEvent == self) return hubC.State == HubC.EState.Idle;
            return true;
        }

        // ---------------------------------------------------------------- AgendaEventSO (base)

        [Restores(Ev, ".ctor")]
        public static void Event_Ctor(AgendaEventSO self) { }

        [Restores(Ev, "OnLoadEvent")]
        public static void Event_OnLoadEvent(AgendaEventSO self) => self.OnLoadEventInternal();

        [Restores(Ev, "OnLoadEventInternal")]
        public static void Event_OnLoadEventInternal(AgendaEventSO self) { }

        // Runs the event's EndLogic (if any), then the subclass end; returns the logic id (-1 without logic).
        [Restores(Ev, "OnEndEvent")]
        public static int Event_OnEndEvent(AgendaEventSO self)
        {
            int logicId = -1;
            if (self.EndLogic != null)
                logicId = LogicSystem.Execute(-1, 5, 5, self.EndLogic.VariableGroup);
            self.OnEndEventInternal(logicId, false);
            return logicId;
        }

        [Restores(Ev, "OnEndEventInternal")]
        public static void Event_OnEndEventInternal(AgendaEventSO self, int a_logicId, bool a_isTerminate) { }

        [Restores(Ev, "TerminateEvent")]
        public static void Event_TerminateEvent(AgendaEventSO self) => self.OnTerminateEventInternal();

        [Restores(Ev, "OnTerminateEventInternal")]
        public static void Event_OnTerminateEventInternal(AgendaEventSO self) => self.OnEndEventInternal(-1, true);

        [Restores(Ev, "HasEnded")]
        public static bool Event_HasEnded(AgendaEventSO self, AgendaItem a_event) => self.HasEndedInternal(a_event);

        [Restores(Ev, "OnLoad_Client")]
        public static void Event_OnLoad_Client(AgendaEventSO self) { }

        [Restores(Ev, "OnBegin_Client")]
        public static void Event_OnBegin_Client(AgendaEventSO self) { }

        [Restores(Ev, "OnEnd_Client")]
        public static void Event_OnEnd_Client(AgendaEventSO self) { }
    }
}
