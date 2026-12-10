using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules.Spawning;
using Core.Calendar;
using Core.Calendar.Agenda.Events;
using Core.Common;
using Core.GameLogic;
using Core.Managers;
using Core.Managers.Common;
using Core.Serialization;
using Core.Spawning;
using Core.Utils;

namespace GGT.Recovery.States
{
    // Native: SpawnedActorComponent.txt (0x180e38e00..0x180e3d010). Layout: ActorId +0, SourceHub +4, SpawnSource +8,
    // SourceSpawnable +0x10, ArrivalTime +0x18, PoolId +0x68, PoolInfoId +0x70, SourceSO +0x78, Leaving +0x80.
    public static class RestoredSpawnBaseActors
    {
        const string C = "Core.Actors.Modules.Spawning.SpawnedActorComponent";

        // ---------------------------------------------------------------- collection plumbing

        [Restores(C, "TryGet")]
        public static bool TryGet(ref SpawnedActorComponent self, int a_actorId) =>
            SpawnedActorComponent.Components.TryGet(a_actorId, out self);

        [Restores(C, "Add")]
        public static void Add(ref SpawnedActorComponent self, int a_actorId, bool a_replaceIfExists) =>
            SpawnedActorComponent.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(C, "Commit")]
        public static void Commit(ref SpawnedActorComponent self, bool a_triggerChangeEvent) =>
            SpawnedActorComponent.Components.Commit(self, a_triggerChangeEvent);

        [Restores(C, "TryGetInChildren")]
        public static bool TryGetInChildren(ref SpawnedActorComponent self, int a_parentId, out IActorComponent a_component, out int a_actorId)
        {
            bool found = SpawnedActorComponent.Components.TryGetInChildren(a_parentId, out SpawnedActorComponent child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(C, "ClearComponents")]
        public static void ClearComponents(ref SpawnedActorComponent self) => SpawnedActorComponent.Components.ClearComponents();

        [Restores(C, "Dispose")]
        public static void Dispose(ref SpawnedActorComponent self) => self.Commit(true);

        [Restores(C, "Serialize")]
        public static void Serialize(ref SpawnedActorComponent self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(C, "SerializeChild")]
        public static void SerializeChild(ref SpawnedActorComponent self, Serializer a_serializer)
        {
            a_serializer.AddInt(14, ref self.SourceHub, 0);
            a_serializer.AddSO(14, ref self.SpawnSource, null);
            a_serializer.AddSO(14, ref self.SourceSpawnable, null);
            self.PoolId.AddSerialize(a_serializer, 14);
            self.PoolInfoId.AddSerialize(a_serializer, 14);
            self.SourceSO.AddSerialize(a_serializer, 14);
            a_serializer.AddBool(14, ref self.Leaving, false);
            a_serializer.AddChildSerialize(14, ref self.ArrivalTime);
        }

        [Restores(C, "SetDefaultValues")]
        public static void SetDefaultValues(ref SpawnedActorComponent self) { }

        // ---------------------------------------------------------------- enter / exit logic of the spawn event

        [Restores(C, "GetExitLogic")]
        public static VariableGroupSO GetExitLogic(ref SpawnedActorComponent self, SpawnedActorComponent a_spawnedActor)
        {
            if (self.SpawnSource is AgendaEvent_Spawn spawnEvent) return spawnEvent.GetExitLogic(a_spawnedActor);
            return null;
        }

        [Restores(C, "GetEnterLogic")]
        public static VariableGroupSO GetEnterLogic(ref SpawnedActorComponent self)
        {
            if (self.SpawnSource is AgendaEvent_Spawn spawnEvent) return spawnEvent.CustomEnterLogic;
            return null;
        }

        // ---------------------------------------------------------------- factories

        [Restores(C, "Create")]
        public static SpawnedActorComponent Create(CalendarTime a_time, ScriptableObjectWithGUID a_source, ISpawnable a_spawnable)
        {
            SpawnedActorComponent c = default;
            c.SpawnSource = a_source;
            c.SourceHub = -1;
            c.ArrivalTime = a_time;
            c.SourceSpawnable = a_spawnable as ScriptableObjectWithGUID;
            c.PoolId = UID.Invalid;
            c.PoolInfoId = UID.Invalid;
            c.SourceSO = a_spawnable.SpawnableSourceSO.GUID;
            return c;
        }

        [Restores(C, "Create")]
        public static SpawnedActorComponent CreateFromHub(CalendarTime a_time, SpawnHubModule.Component a_spawnHub, ChosenSpawnable a_candidate)
        {
            SpawnedActorComponent c = default;
            c.SpawnSource = a_spawnHub.ActiveSpawnEvent;
            c.SourceHub = a_spawnHub.ActorId;
            c.ArrivalTime = a_time;
            c.SourceSpawnable = a_candidate.Spawnable as ScriptableObjectWithGUID;
            c.PoolId = a_candidate.SourceId;
            c.PoolInfoId = a_candidate.SpawnPool_InfoId;
            c.SourceSO = a_candidate.Spawnable.SpawnableSourceSO.GUID;
            return c;
        }

        [Restores(C, "CreateDebug")]
        public static SpawnedActorComponent CreateDebug(ISpawnable a_spawnable)
        {
            SpawnedActorComponent c = default;
            c.SourceHub = -1;
            c.ArrivalTime = CalendarManager.Instance.m_time;
            c.SourceSpawnable = a_spawnable as ScriptableObjectWithGUID;
            c.PoolId = UID.Invalid;
            c.PoolInfoId = UID.Invalid;
            c.SourceSO = UID.Invalid;
            return c;
        }

        // ---------------------------------------------------------------- queries over every spawned actor

        static List<int> Scratch()
        {
            List<int> scratch = SpawnedActorComponent.__f_s_listScratch();
            scratch.Clear();
            SpawnedActorComponent.Components.GetActors(scratch);
            return scratch;
        }

        // True once the hub's continuous spawn already has ContinuousSpawnCap actors alive.
        [Restores(C, "IsAtCapForContinuous")]
        public static bool IsAtCapForContinuous(ref SpawnHubModule.Component a_hubC)
        {
            int remaining = a_hubC.Source.ContinuousSpawnCap;
            foreach (int actorId in Scratch())
            {
                SpawnedActorComponent c = SpawnedActorComponent.Components.Get(actorId);
                if (c.SourceHub != a_hubC.ActorId) continue;
                remaining--;
                if (remaining <= 0) return true;
            }
            return false;
        }

        [Restores(C, "GetActiveCountFromPool")]
        public static int GetActiveCountFromPool(UID a_poolUID, List<ChosenSpawnable> a_list)
        {
            int count = 0;
            foreach (int actorId in Scratch())
            {
                SpawnedActorComponent c = SpawnedActorComponent.Components.Get(actorId);
                if (c.PoolId == a_poolUID) count++;
            }
            if (a_list != null)
                foreach (ChosenSpawnable chosen in a_list)
                    if (chosen.SourceId == a_poolUID)
                        count++;
            return count;
        }

        [Restores(C, "GetActiveCountFromInfo")]
        public static int GetActiveCountFromInfo(UID a_poolUID, UID a_infoUID, List<ChosenSpawnable> a_list)
        {
            int count = 0;
            foreach (int actorId in Scratch())
            {
                SpawnedActorComponent c = SpawnedActorComponent.Components.Get(actorId);
                if (c.PoolId == a_poolUID && c.PoolInfoId == a_infoUID) count++;
            }
            if (a_list != null)
                foreach (ChosenSpawnable chosen in a_list)
                    if (chosen.SourceId == a_poolUID && chosen.SpawnPool_InfoId == a_infoUID)
                        count++;
            return count;
        }

        [Restores(C, "HasSpawned")]
        public static bool HasSpawned(UID a_poolUID, UID a_infoUID, UID a_sourceUID, List<ChosenSpawnable> a_list)
        {
            foreach (int actorId in Scratch())
            {
                SpawnedActorComponent c = SpawnedActorComponent.Components.Get(actorId);
                if (c.PoolId == a_poolUID && c.PoolInfoId == a_infoUID && c.SourceSO == a_sourceUID) return true;
            }
            if (a_list != null)
                foreach (ChosenSpawnable chosen in a_list)
                    if (chosen.SourceId == a_poolUID && chosen.SpawnPool_InfoId == a_infoUID
                        && chosen.Spawnable.SpawnableSourceSO.GUID == a_sourceUID)
                        return true;
            return false;
        }

        [Restores(C, "HasExitingActors")]
        public static bool HasExitingActors(SpawnHubModule.Component a_spawnHub)
        {
            foreach (int actorId in Scratch())
            {
                SpawnedActorComponent c = SpawnedActorComponent.Components.Get(actorId);
                if (!c.Leaving) continue;
                if (c.SourceHub != a_spawnHub.ActorId) continue;
                if (c.SpawnSource == a_spawnHub.ActiveSpawnEvent) return true;
            }
            return false;
        }

        [Restores(C, "GetSpawnedActorCount")]
        public static int GetSpawnedActorCount(ISpawnable a_spawnable, ScriptableObjectWithGUID a_source)
        {
            using (ThreadSafeListPool<int>.Get(out List<int> actors))
            {
                SpawnedActorComponent.Components.GetActors(actors);
                int count = 0;
                foreach (int actorId in actors)
                {
                    SpawnedActorComponent c = SpawnedActorComponent.Components.Get(actorId);
                    if (a_source != null && c.SpawnSource != a_source) continue;
                    if (a_spawnable != null && !(c.SourceSpawnable == (ScriptableObjectWithGUID)a_spawnable)) continue;
                    count++;
                }
                return count;
            }
        }

        [Restores(C, "GetSpawnedActors")]
        public static int GetSpawnedActors(ISpawnable a_spawnable, ScriptableObjectWithGUID a_source, ref List<int> a_actors)
        {
            using (ThreadSafeListPool<int>.Get(out List<int> actors))
            {
                SpawnedActorComponent.Components.GetActors(actors);
                foreach (int actorId in actors)
                {
                    if (!ActorManager.Instance.HasActor(actorId, true)) continue;
                    SpawnedActorComponent c = SpawnedActorComponent.Components.Get(actorId);
                    if (a_source != null && c.SpawnSource != a_source) continue;
                    if (a_spawnable != null && c.SourceSpawnable != (ScriptableObjectWithGUID)a_spawnable) continue;
                    a_actors.Add(actorId);
                }
                return a_actors.Count;
            }
        }
    }
}
