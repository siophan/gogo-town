using System.Collections.Generic;
using Core.Serialization;
using Core.Utils;
using UnityEngine;
using WildlifeData=Core.Sim.Systems.WildlifeSystem.IData;
using Observer=Core.Sim.Systems.WildlifeSystem.IData.ObserverData;

namespace GGT.Recovery.States
{
    public static class RestoredWildlifeSaveCodex
    {
        const string Owner="Core.Sim.Systems.WildlifeSystem/IData";
        const string Entry=Owner+"/ObserverData";

        [Restores(Owner,".ctor")]
        public static void Construct(WildlifeData self)
        {
            self.m_observerData=new Dictionary<int,Observer>();
            self.m_managedActorIds=new List<int>();
            self.m_pooledActorIds=new Dictionary<UID,List<int>>();
        }

        [Restores(Owner,"GetObserverData")]
        public static Observer GetObserver(WildlifeData self,int id)
        {
            if(!self.m_observerData.TryGetValue(id,out var observer))
            {
                observer=new Observer();
                self.m_observerData.Add(id,observer);
            }
            return observer;
        }

        [Restores(Owner,"ResetInternal")]
        public static void Reset(WildlifeData self)
        {
            self.m_pooledActorIds.Clear();
            self.m_managedActorIds.Clear();
            self.m_observerData.Clear();
        }

        [Restores(Owner,"SerializeChild")]
        public static void Serialize(WildlifeData self,Serializer serializer)
        {
            self.__base_SerializeChild(serializer);
            serializer.AddUIDIntListDictionary(14,ref self.m_pooledActorIds,new Dictionary<UID,List<int>>());
            serializer.AddListInt(14,ref self.m_managedActorIds,new List<int>());
            serializer.AddDictionary(14,ref self.m_observerData,new Dictionary<int,Observer>(),ObserverPair);
        }

        static void ObserverPair(ref int key,ref Observer value,Serializer serializer)
        {
            serializer.AddInt(14,ref key,0);
            serializer.AddChildSerialize(14,ref value);
        }

        [Restores(Entry,"Serialize")]
        public static void SerializeObserver(Observer self,Serializer serializer) => serializer.SerializeClass(self);

        [Restores(Entry,"SerializeChild")]
        public static void SerializeObserverFields(Observer self,Serializer serializer)
        {
            serializer.AddInternalFloat(14,ref self.LastUpdatePos.x,float.PositiveInfinity);
            serializer.AddInternalFloat(14,ref self.LastUpdatePos.y,float.PositiveInfinity);
            serializer.AddInternalFloat(14,ref self.LastUpdatePos.z,float.PositiveInfinity);
            serializer.AddFloat(14,ref self.MinTimer,0);
        }

        [Restores(Entry,"SetDefaultValues")]
        public static void DefaultObserver(Observer self)
        {
            self.LastUpdatePos=Vector3.positiveInfinity;
            self.MinTimer=0;
        }

        [Restores("Core.Serialization.SerializationExtensions","AddUIDIntListDictionary",IsStatic=true)]
        public static void AddUIDLists(Serializer serializer,int version,ref Dictionary<UID,List<int>> value,Dictionary<UID,List<int>> fallback)
        {
            var callback=SerializationExtensions.__f_s_serializeUIDIntList() ?? UIDList;
            serializer.AddDictionary(version,ref value,fallback,callback);
        }

        static void UIDList(ref UID key,ref List<int> value,int version,Serializer serializer)
        {
            key.AddSerialize(serializer,version);
            serializer.AddListInt(version,ref value,serializer.IsReading ? new List<int>() : null);
        }

        [Restores("Core.Serialization.Serializer","AddDictionary")]
        public static void AddVersioned<K,V>(Serializer serializer,int version,ref Dictionary<K,V> value,Dictionary<K,V> fallback,Serializer.ActionRefT_AddedVersion<K,V> callback)
        {
            serializer.AddDictionary(version,ref value,fallback,(ref K key,ref V item,Serializer child)=>callback(ref key,ref item,version,child));
        }
    }
}
