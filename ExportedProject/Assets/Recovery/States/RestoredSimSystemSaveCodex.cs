using System;
using System.Collections.Generic;
using Core.Managers.Common;
using Core.Serialization;
using Core.Sim;
using Core.Sim.Systems;
using Core.Utils;
using Data = Core.Sim.Systems.SimSystem.InstanceData;

namespace GGT.Recovery.States
{
    public static class RestoredSimSystemSaveCodex
    {
        const string Manager="Core.Sim.SimManager";
        const string SerializerType="Core.Serialization.Serializer";

        [Restores(Manager,"GetSystemIds")]
        public static List<UID> GetIds(SimManager self)
        {
            var ids=new List<UID>();
            foreach(var system in self.Systems) ids.Add(system.UID);
            return ids;
        }

        [Restores(Manager,"GetSystem")]
        public static SimSystem GetSystem(SimManager self,UID id)
        {
            foreach(var system in self.Systems) if(system.UID==id) return system;
            return null;
        }

        [Restores(Manager,"GetSerializedSystems")]
        public static List<SimSystem> Resolve(SimManager self,List<UID> ids)
        {
            var systems=new List<SimSystem>();
            foreach(var id in ids)
            {
                var system=self.GetSystem(id);
                if(system!=null) systems.Add(system);
            }
            return systems;
        }

        [Restores(Manager,"GetSystemData")]
        public static List<Data> GetData(SimManager self,List<SimSystem> systems)
        {
            var data=new List<Data>();
            foreach(var system in systems) data.Add(system.Data);
            return data;
        }

        [Restores(Manager,"SetSystemData")]
        public static void SetData(SimManager self,List<SimSystem> systems,List<Data> data)
        {
            for(int i=0;i<data.Count;i++) systems[i].Data=data[i];
        }

        [Restores(Manager,"Serialize")]
        public static void SerializeSystems(SimManager self,Serializer serializer)
        {
            var ids=self.GetSystemIds();
            serializer.AddList(14,ref ids,ids);
            var systems=self.GetSerializedSystems(ids);
            var data=self.GetSystemData(systems);
            serializer.AddChildIndexedList(14,ref data,new List<Data>(),index=>systems[index].CreateData(),null);
            self.SetSystemData(systems,data);
        }

        [Restores(SerializerType,"AddChildIndexedList")]
        public static void AddIndexed<T>(Serializer serializer,int version,ref List<T> items,List<T> fallback,Func<int,T> createAt,Func<T> create) where T:IChildSerializer
        {
            if(serializer.IsReading) serializer.AddChildIndexedListRead(version,ref items,fallback,createAt,create);
            else serializer.WriteListNullable(items,version,(item,v,writer)=>SerializationManager.AddChildSerialize(writer,v,ref item,null));
        }

        [Restores(SerializerType,"AddChildIndexedListRead")]
        public static void AddIndexedRead<T>(Serializer serializer,int version,ref List<T> items,List<T> fallback,Func<int,T> createAt,Func<T> create) where T:IChildSerializer
        {
            if(!serializer.IsReading)
                serializer.WriteListNullableElements(items,item=>SerializationManager.AddChildSerialize(serializer,version,ref item,create));
            else if(serializer.Version<version)
                items=fallback;
            else
                items=serializer.ReadListNullableIndexedElements(index=>{
                    var item=createAt(index);
                    SerializationManager.AddChildSerialize(serializer,version,ref item,create);
                    return item;
                });
        }

        [Restores(SerializerType,"ReadListNullableIndexedElements")]
        public static List<T> ReadNullable<T>(Serializer serializer,Func<int,T> read)
        {
            int length=serializer.ReadEncodedInt();
            if(length==-1) return null;
            var items=new List<T>(length);
            for(int i=0;i<length;i++) items.Add(serializer.BinaryReader.ReadBoolean()?read(i):default);
            return items;
        }

        [Restores("Core.Sim.Systems.SimSystem/InstanceData","Serialize")]
        public static void SerializeData(Data data,Serializer serializer) => serializer.SerializeClass(data);

        [Restores("Core.Sim.Systems.SimSystem/InstanceData","SerializeChild")]
        public static void SerializeDataChild(Data data,Serializer serializer)
        {
            serializer.AddInt(14,ref data.TimeUntilNextTick,0);
            serializer.AddChildSerialize(14,ref data.LocalTime);
        }

        [Restores("Core.Managers.Common.TimeManager/LocalTimeTicker","Serialize")]
        public static void SerializeTime(TimeManager.LocalTimeTicker time,Serializer serializer) => serializer.SerializeClass(time);

        [Restores("Core.Managers.Common.TimeManager/LocalTimeTicker","SerializeChild")]
        public static void SerializeTimeChild(TimeManager.LocalTimeTicker time,Serializer serializer)
        {
            serializer.AddChildSerialize(14,ref TimeManager.LocalTimeTicker.__f_m_calendarTime(time));
        }
    }
}
