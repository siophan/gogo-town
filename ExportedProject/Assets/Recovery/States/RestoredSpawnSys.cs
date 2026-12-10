using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Managed;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Calendar;
using Core.Calendar.Agenda.Events;
using Core.Common;
using Core.Data;
using Core.Debugging;
using Core.EvalActions;
using Core.EvalActions.Actions;
using Core.Level;
using Core.GameData;
using Core.GameEvents.Collections;
using Core.GameLogic;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim.Systems;
using Core.Spawning;
using Core.Utils;
using Unity.Profiling;
using UnityEngine;
using HubC = Core.Actors.Modules.Spawning.SpawnHubModule.Component;
using SpawnerC = Core.Actors.Modules.Spawning.SpawnerModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States
{
    // Core.Sim.Systems.SpawningSystem, translated from the native disassembly (GameAssembly 0x180c54210..0x180c583f0,
    // isil-annotated/SpawningSystem.txt). Per tick: continuous hubs top themselves up, then every spawner actor moves
    // (In/Out progress, evaluated actions), and the hub it serves advances (calculate candidates, spawn one per
    // TimeBetweenSpawns, wait for visitors to leave, finish). Data = CalendarTimeSystemData (ActorCache +0x10,
    // LocalTime +0x18; LocalTime.m_calendarTime +0x10).
    public static class RestoredSpawnSys
    {
        const string T = "Core.Sim.Systems.SpawningSystem";

        static CalendarTimeSystemData Data(SpawningSystem self) => SimSystem<CalendarTimeSystemData>.__f_m_instanceData(self);

        // Inlined LocalTimeTicker.get_CalendarTime.
        static CalendarTime Now(SpawningSystem self) => TimeManager.LocalTimeTicker.__f_m_calendarTime(Data(self).LocalTime);

        // Inlined LevelPosition.WorldPosition + LevelPosition(Vector3, Level).
        static LevelPosition OffsetFrom(ref PositionModule.Component posC, Vector3 a_offset)
        {
            ref LevelPosition lp = ref PositionModule.Component.__f_m_levelPosition(ref posC);
            Vector3 world = LevelPosition.__f_m_localOffsetRotation(ref lp) == 0
                ? LevelPosition.__bf_RawWorldPosition(ref lp)
                : LevelPosition.__bf_RotatedWorldPosition(ref lp);
            return new LevelPosition(world + a_offset, LevelPosition.__f_m_level(ref lp));
        }

        // Inlined SingletonManager<GameDataManager>.Instance.m_worldInstanceData.ActiveWorldData (field read).
        static WorldData ActiveWorld() =>
            GameModeData.Instance.__f_m_activeWorldData(SingletonManager<GameDataManager>.Instance.m_worldInstanceData);

        // ---------------------------------------------------------------- lifecycle

        // base("Spawning"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
        [Restores(T, ".ctor")]
        public static void Ctor(SpawningSystem self)
        {
            SimSystem.__bf_Id(self) = "Spawning";
            self.ProfileMarker = new ProfilerMarker("Spawning System");
        }

        [Restores(T, "TickInternal")]
        public static void TickInternal(SpawningSystem self)
        {
            self.__base_TickInternal();
            self.TickSpawners();
        }

        // Native loads the base method ref but never calls it (the base body is empty and was inlined away).
        [Restores(T, "OnNewMinuteInternal")]
        public static void OnNewMinuteInternal(SpawningSystem self, int a_old, int a_new, CalendarTime a_newTime)
        {
            self.TickWorldProviders(a_old, a_new);
        }

        // ---------------------------------------------------------------- tick

        [Restores(T, "TickSpawners")]
        public static void TickSpawners(SpawningSystem self)
        {
            Data(self).ActorCache.Clear();
            HubC.Components.GetActors(Data(self).ActorCache);
            foreach (int hubId in Data(self).ActorCache)
            {
                if (!HubC.Components.TryGet(hubId, out HubC hub)) continue;
                if (hub.Source.ContinuousSpawn) self.TryContinuousSpawn(ref hub);
            }

            Data(self).ActorCache.Clear();
            SpawnerC.Components.GetActors(Data(self).ActorCache);
            foreach (int spawnerId in Data(self).ActorCache)
            {
                SpawnerC spawner = SpawnerC.Components.Get(spawnerId);
                self.ProcessSpawner(ref spawner);
                if (!HubC.Components.TryGet(spawner.SpawnHubId, out HubC hub)) continue;
                if (hub.State == HubC.EState.Finishing)
                {
                    self.ProcessHubSpawn(ref hub);
                    continue;
                }
                if (spawner.State != SpawnerC.EState.Spawn) continue;
                self.ProcessHubSpawn(ref hub);
                if (hub.State == HubC.EState.Idle || hub.State == HubC.EState.Finishing)
                {
                    spawner.SpawnOut(); // inlined natively
                    SpawnerC.Components.Commit(spawner, true);
                }
            }
        }

        [Restores(T, "ProcessHubSpawn")]
        public static void ProcessHubSpawn(SpawningSystem self, ref HubC a_spawnHub)
        {
            bool changed = false;
            switch (a_spawnHub.State)
            {
                case HubC.EState.Idle:
                    return;
                case HubC.EState.In:
                    if (!a_spawnHub.CalculatedSpawns)
                    {
                        self.CalculateSpawns(ref a_spawnHub);
                        HubC.Components.Commit(a_spawnHub, true);
                    }
                    if (self.ProcessSpawn(ref a_spawnHub, out changed))
                    {
                        a_spawnHub.State = HubC.EState.Idle;
                        a_spawnHub.CalculatedSpawns = false;
                    }
                    else if (!changed)
                        return;
                    break;
                case HubC.EState.Out:
                {
                    // inlined LocalTimeTicker.GameTimeDelta (LastDeltaMinutes, never negative)
                    float delta = TimeManager.LocalTimeTicker.__f_m_calendarTime(Data(self).LocalTime).LastDeltaMinutes;
                    if (0f > delta) delta = 0f;
                    a_spawnHub.SpawnOutTimer -= delta;
                    if (!SpawnedActorComponent.HasExitingActors(a_spawnHub) || !(a_spawnHub.SpawnOutTimer > 0f))
                        a_spawnHub.State = HubC.EState.Finishing;
                    break;
                }
                case HubC.EState.Finishing:
                    if (a_spawnHub.ActiveSpawner > 0
                        && SpawnerC.Components.TryGet(a_spawnHub.ActiveSpawner, out SpawnerC spawnerC)
                        && spawnerC.State != SpawnerC.EState.Idle)
                        return;
                    if (a_spawnHub.ActiveSpawnEvent != null && a_spawnHub.ActiveSpawnEvent.DestroyHubOnComplete)
                    {
                        ActorManager.Instance.DestroyActor(a_spawnHub.ActorId, false);
                        return;
                    }
                    a_spawnHub.ActiveSpawnEvent = null;
                    a_spawnHub.State = HubC.EState.Idle;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            HubC.Components.Commit(a_spawnHub, true);
        }

        [Restores(T, "HasExitingActors")]
        public static bool HasExitingActors(SpawningSystem self, HubC a_spawnHub) => SpawnedActorComponent.HasExitingActors(a_spawnHub);

        // Fills the hub's pending list from every valid pool of its event, then from the world's spawn pool providers.
        [Restores(T, "CalculateSpawns")]
        public static void CalculateSpawns(SpawningSystem self, ref HubC a_spawnHub)
        {
            using (ThreadSafeListPool<ISpawnPool>.Get(out List<ISpawnPool> pools))
            {
                if (a_spawnHub.PendingSpawnables == null) a_spawnHub.PendingSpawnables = new List<ChosenSpawnable>();
                a_spawnHub.PendingSpawnables.Clear();
                SpawningSystem.GetValidPools(ref pools, a_spawnHub.ActiveSpawnEvent, Now(self));
                if (pools.Count == 0) return;
                float scale = self.GetSpawnRateScale(a_spawnHub.ActorId); // inlined natively
                foreach (ISpawnPool pool in pools)
                    pool.GetCandidates(ref a_spawnHub.PendingSpawnables, scale, a_spawnHub.ActiveSpawnEvent, Now(self));
                a_spawnHub.LastSpawnTime = 0.0;
                a_spawnHub.CalculatedSpawns = true;
                CalendarTime time = Now(self);
                // inlined TryProcessPools over the active world's spawn pools
                self.TryProcessPools(ref a_spawnHub, scale, time,
                    ActiveWorld().m_spawnPools);
            }
        }

        [Restores(T, "TryProcessPools")]
        public static void TryProcessPools(SpawningSystem self, ref HubC a_spawnHub, float a_spawnRateScale, CalendarTime a_time,
            ScriptableObjectWithGUID[] a_spawnPools)
        {
            for (int i = 0; i < a_spawnPools.Length; i++)
            {
                if (a_spawnPools[i] is ISpawnPoolProvider provider)
                    self.TryProcessPool(ref a_spawnHub, a_spawnRateScale, a_time, provider);
            }
        }

        // The hub's managed output slider (if any) scales the spawn rate: its value, or its default, normalised to 0..1.
        [Restores(T, "GetSpawnRateScale")]
        public static float GetSpawnRateScale(SpawningSystem self, int a_actorId)
        {
            if (!ManagedOutputModule.Component.Components.TryGet(a_actorId, out ManagedOutputModule.Component outputC))
                return 1f;
            if (outputC.Data.HasValue) return outputC.Data.Value;
            OutputSO output = outputC.Source.OutputData;
            int value = output.OutputDefault;
            if (value < output.OutputRange.Min) value = output.OutputRange.Min;
            else if (value > output.OutputRange.Max) value = output.OutputRange.Max;
            return (float)(value - output.OutputRange.Min) / (float)(output.OutputRange.Max - output.OutputRange.Min);
        }

        // Adds up to Count * scale of the provider's spawnables to the hub's pending list.
        [Restores(T, "TryProcessPool")]
        public static void TryProcessPool(SpawningSystem self, ref HubC a_spawnHub, float a_spawnRateScale, CalendarTime a_time,
            ISpawnPoolProvider a_provider)
        {
            if (!a_provider.CanSpawnIn) return;
            using (ThreadSafeListPool<ISpawnable>.Get(out List<ISpawnable> spawnables))
            {
                a_provider.GetSpawnables(a_time, a_spawnHub.ActiveSpawnEvent, ref spawnables);
                if (spawnables.Count == 0) return;
                float amount = spawnables.Count * a_spawnRateScale;
                int added = 0;
                foreach (ISpawnable spawnable in spawnables)
                {
                    // Native uses the (UID, UID, ISpawnable) ctor with UID.Invalid for both ids here.
                    a_spawnHub.PendingSpawnables.Add(new ChosenSpawnable(UID.Invalid, UID.Invalid, spawnable));
                    added++;
                    if (!((float)added < amount)) break;
                }
            }
        }

        // Spawns the next candidate once TimeBetweenSpawns (in game minutes) has passed; true when nothing is left.
        [Restores(T, "ProcessSpawn")]
        public static bool ProcessSpawn(SpawningSystem self, ref HubC a_spawnHub, out bool a_changed)
        {
            if (!a_spawnHub.HasPendingSpawns) // inlined natively
            {
                a_changed = false;
                return true;
            }
            if (a_spawnHub.LastSpawnTime > 0.0)
            {
                float wait = SingletonManager<CalendarManager>.Instance.m_data.SecondsPerMinute * a_spawnHub.ActiveSpawnEvent.TimeBetweenSpawns;
                if ((double)wait + a_spawnHub.LastSpawnTime > Now(self).TotalTimeInSeconds)
                {
                    a_changed = false;
                    return false;
                }
            }
            a_spawnHub.LastSpawnTime = Now(self).TotalTimeInSeconds;
            Rando rng = Rando.transitory;
            List<ActorPosition> positions = a_spawnHub.Source.LocalSpawnPositions;
            // inlined Rando.TryGetRandomElement
            if (positions == null || positions.Count == 0)
            {
                a_changed = false;
                return true;
            }
            ActorPosition position = positions[rng.Next(0, positions.Count)];
            ChosenSpawnable candidate = a_spawnHub.GetNextCandidate();
            self.SpawnCandidate(ref a_spawnHub, candidate, position);
            a_changed = true;
            return !a_spawnHub.HasPendingSpawns;
        }

        // Creates the candidate's actor at the hub-relative position, tags it as spawned, lets its pool initialise it,
        // turns it, starts its spawn-in logic and raises the SPAWN game event.
        [Restores(T, "SpawnCandidate")]
        public static void SpawnCandidate(SpawningSystem self, ref HubC a_spawnHub, ChosenSpawnable a_candidate, ActorPosition a_position)
        {
            Quaternion heading = default;
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_spawnHub.ActorId);
            a_position.GetPositionAndHeading(a_spawnHub.ActorId, out Vector3 offset, out heading);
            LevelPosition spawnPos = OffsetFrom(ref posC, offset);
            Actor actor = a_candidate.Spawnable.Spawn(spawnPos);
            int actorId = actor.Id;
            SpawnedActorComponent spawnedC = SpawnedActorComponent.Create(Now(self), a_spawnHub, a_candidate);
            SpawnedActorComponent.Components.Add(actorId, spawnedC, false, false);
            ISpawnPool source = SpawningSystem.GetSource(a_candidate.SourceId);
            if (source != null) source.InitSpawnedActor(a_spawnHub.ActorId, a_candidate, actor);
            RotationModule.Component.SetRotation(actor.Id, heading);
            GlobalVars.Get<GlobalVars_Logic>().TriggerSpawnIn(actor.Id);
            GameEvent_SOAction.Trigger("SPAWN", actor.Id, a_spawnHub.ActorId, a_candidate.Spawnable as ScriptableObjectWithGUID);
        }

        // Moves a spawner through its In/Out stage (progress 0..1 drives the evaluated actions); docked spawners snap.
        [Restores(T, "ProcessSpawner")]
        public static void ProcessSpawner(SpawningSystem self, ref SpawnerC a_spawnerC)
        {
            switch (a_spawnerC.State)
            {
                case SpawnerC.EState.In:
                case SpawnerC.EState.Out:
                {
                    float prevPercent = a_spawnerC.Progress.GetPercentComplete(Now(self));
                    float percent = 1f;
                    bool complete = a_spawnerC.Progress.TryTick(Now(self));
                    if (!complete) percent = a_spawnerC.Progress.GetPercentComplete(Now(self));
                    if (0f > percent) percent = 0f;
                    else if (percent > 1f) percent = 1f;
                    self.EvaluateSpawnerPosition(a_spawnerC.ActorId, a_spawnerC.State, a_spawnerC.Source, prevPercent, percent);
                    if (complete) a_spawnerC.StageComplete();
                    SpawnerC.Components.Commit(a_spawnerC, true);
                    return;
                }
                case SpawnerC.EState.Spawn:
                    a_spawnerC.SnapToDock();
                    return;
                default:
                    return;
            }
        }

        [Restores(T, "EvaluateSpawnerPosition")]
        public static void EvaluateSpawnerPosition(SpawningSystem self, int a_spawnerId, SpawnerC.EState a_state, SpawnerModule a_spawnerModule,
            float a_prevPercent, float a_percent)
        {
            EvaluatedActionSO action;
            if (a_state == SpawnerC.EState.In) action = a_spawnerModule.InAction;
            else if (a_state == SpawnerC.EState.Out) action = a_spawnerModule.OutAction;
            else throw new IndexOutOfRangeException(string.Format("Only In/Out are acceptable. Not {0}", a_state));
            if (action == null) return;
            // inlined EvaluatedActionSO.Evaluate
            EvaluatedAction[] actions = action.m_actions;
            for (int i = 0; i < actions.Length; i++)
                actions[i].Evaluate(a_spawnerId, a_prevPercent, a_percent);
        }

        [Restores(T, "GetValidPools")]
        public static void GetValidPools(ref List<ISpawnPool> a_pool, AgendaEvent_Spawn a_spawnEvent, CalendarTime a_time)
        {
            var world = ActiveWorld();
            if (world == null)
            {
                Log.Error("ERROR: GetValidPools, worldData == null", null);
                return;
            }
            ScriptableObjectWithGUID[] pools = world.m_spawnPools;
            for (int i = 0; i < pools.Length; i++)
            {
                if (pools[i] is ISpawnPool pool && pool.IsValid(a_spawnEvent, a_time))
                    a_pool.Add(pool);
            }
        }

        [Restores(T, "TryGetLeaderboardCap")]
        public static bool TryGetLeaderboardCap(CalendarTime a_time, out int a_amountPerSpawn)
        {
            a_amountPerSpawn = 0;
            var leaderboard = SingletonManager<GameDataManager>.Instance.m_leaderboard;
            if (leaderboard == null) return false;
            a_amountPerSpawn = leaderboard.GetTouristsPerSpawn();
            return true;
        }

        // Once per minute: world-level providers try to spawn in (every SpawnInAttemptFrequency minutes) and out.
        [Restores(T, "TickWorldProviders")]
        public static void TickWorldProviders(SpawningSystem self, int a_prevTime, int a_newTime)
        {
            var world = ActiveWorld();
            if (world == null) return;
            ScriptableObjectWithGUID[] providers = ActiveWorld().m_spawnProviders;
            if (providers == null || providers.Length == 0) return;
            for (int i = 0; i < providers.Length; i++)
            {
                if (!(providers[i] is IWorldSpawnProvider provider)) continue;
                int frequency = provider.SpawnInAttemptFrequency;
                if (a_prevTime % frequency - a_prevTime + a_newTime >= provider.SpawnInAttemptFrequency && provider.CanSpawnIn)
                    provider.TrySpawnIn(Now(self));
                if (provider.CanSpawnOut)
                    provider.TrySpawnOut(Now(self));
            }
        }

        // Continuous hubs (no agenda wave): while active and under cap, every valid pool of the hub's continuous event
        // offers candidates, each spawned straight away at a random local spawn position.
        [Restores(T, "TryContinuousSpawn")]
        public static void TryContinuousSpawn(SpawningSystem self, ref HubC a_hubC)
        {
            if (ActorComponent.Components.TryGet(a_hubC.ActorId, out ActorComponent actorC) && !actorC.IsActive) return;
            if (SpawnedActorComponent.IsAtCapForContinuous(ref a_hubC)) return;
            using (ThreadSafeListPool<ISpawnPool>.Get(out List<ISpawnPool> pools))
            {
                SpawningSystem.GetValidPools(ref pools, a_hubC.Source.ContinuousSpawnEvent, Now(self));
                if (pools.Count == 0) return;
                using (ThreadSafeListPool<ChosenSpawnable>.Get(out List<ChosenSpawnable> chosen))
                {
                    foreach (ISpawnPool pool in pools)
                        pool.GetCandidates(ref chosen, 1f, a_hubC.Source.ContinuousSpawnEvent, Now(self));
                    foreach (ChosenSpawnable candidate in chosen)
                    {
                        Rando rng = Rando.transitory;
                        List<ActorPosition> positions = a_hubC.Source.LocalSpawnPositions;
                        // inlined Rando.TryGetRandomElement
                        if (positions == null || positions.Count == 0) continue;
                        ActorPosition position = positions[rng.Next(0, positions.Count)];
                        self.SpawnCandidate(ref a_hubC, candidate, position);
                    }
                }
            }
        }
    }
}
