using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Managers.Common;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredActorManagerSerializationCodex
    {
        [Restores("Core.Serialization.SerializationExtensions", "SerializeAddTallyDictionaryUID")]
        public static void SerializeReservedId(ref UID key, ref int value, int version, Serializer serializer)
        {
            key.AddSerialize(serializer, version);
            serializer.AddInt(version, ref value, 0);
        }

        [Restores("Core.Serialization.SerializationExtensions", "AddTallyDictionary")]
        public static void AddReservedIds(Serializer serializer, int version, ref Dictionary<UID,int> values, Dictionary<UID,int> fallback)
        {
            serializer.AddDictionary(version, ref values, fallback, SerializationExtensions.SerializeAddTallyDictionaryUID);
        }

        private static void SerializeActor(ref int key, ref Actor actor, Serializer serializer)
        {
            serializer.AddInt(14, ref key, 0);
            serializer.AddChildSerialize(14, ref actor);
            if (serializer.IsReading) ActorManager.s_actorId = Math.Max(ActorManager.s_actorId, key);
        }

        [Restores("Core.Actors.ActorManager", "Serialize")]
        public static void Serialize(ActorManager manager, Serializer serializer)
        {
            if (serializer.IsReading && !serializer.IsNetworking && manager.m_actors.Count > 0)
                throw new Exception("ActorManager has actors already! Something was added too soon");
            serializer.AddInt(27, ref ActorManager.s_actorId, 6);
            serializer.AddListInt(14, ref manager.m_actorsToDestroy, new List<int>());
            serializer.AddList(14, ref manager.m_deletedSourceActors, new List<UID>());
            serializer.AddDictionary(14, ref manager.m_actors, new Dictionary<int,Actor>(), SerializeActor);
            if (serializer.IsReading)
            {
                manager.m_uidToActors.Clear();
                foreach (var actor in manager.m_actors.Values)
                {
                    if (actor.StaticUID.IsValid()) manager.m_uidToActors[actor.StaticUID] = actor;
                }
                manager.InitLoadedActors();
            }
            serializer.AddChildSerialize(14, ref manager.m_components, null);
            serializer.AddTallyDictionary(14, ref manager.m_reservedIds, new Dictionary<UID,int>());
            if (!serializer.IsReading) manager.CalculateTouchedActors();
            serializer.AddList(14, ref manager.m_touchedSourceActors, new List<UID>());
            if (serializer.IsReading)
            {
                ActorManager.s_actorId++;
                RuntimeManager.Instance.LoadingWorld.LoadLevels_Post();
                RuntimeManager.Instance.FinaliseActorModules();
            }
        }
    }
}
