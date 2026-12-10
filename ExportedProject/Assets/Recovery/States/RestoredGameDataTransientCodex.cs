using System.Collections.Generic;
using Core.Calendar;
using Core.Common.Data;
using Core.Events;
using Core.Items;
using Core.Networking;
using Core.RNG;
using RandomDataType=Core.RNG.RandoGameData;
using D=Core.Items.GameData_ItemDropTime;
using Key=Core.Common.Data.DataSource<Core.Common.Data.DataSourceValue<string>.Data>.Ref;
namespace GGT.Recovery.States {
    // Evidence: IsilDump/DWC.Core/Core/RNG/RandoGameData.txt and Core/Items/GameData_ItemDropTime.txt.
    // Scope is registry lifecycle and drop-time storage. RNG selection/weight algorithms, BloodMoon,
    // item actor removal and EVENT_OnItemEnterStorage's StorageModule dependency are not restored.
    // GlobalEvents plain callbacks already come from RestoredFrontEnd; no network callback fabrication.
    public static class RestoredGameDataTransientCodex {
        const string RandomType="Core.RNG.RandoGameData";
        const string DropType="Core.Items.GameData_ItemDropTime";
        [Restores(RandomType,".ctor")]
        public static void RandomCtor(RandomDataType self) {
            RandomDataType.__f_m_history(self)=new Dictionary<Key,RandomDataType.History>();
            RandomDataType.__f_m_chances(self)=new Dictionary<string,List<bool>>();
        }
        [Restores(RandomType,"get_Instance")]
        public static RandomDataType RandomInstance()=>RandomDataType.__f_s_instance();
        [Restores(RandomType,"PostInitInternal")]
        public static void RandomPostInit(RandomDataType self)=>RandomDataType.__f_s_instance()=self;
        [Restores(RandomType,"OnGameExit")]
        public static void RandomExit(RandomDataType self){self.__base_OnGameExit();RandomDataType.__f_s_instance()=null;}
        [Restores(DropType,".ctor")]
        public static void DropCtor(D self)=>D.__f_m_droppedItemTimes(self)=new Dictionary<int,int>();
        [Restores(DropType,"GetDroppedTime")]
        public static int DroppedTime(D self,int a_actorId)=>D.__f_m_droppedItemTimes(self).TryGetValue(a_actorId,out int time)?time:-1;
        [Restores(DropType,"PostInitInternal")]
        public static void DropPostInit(D self) {
            GlobalEvents.OnItemEnterStorage.AddListener(self.EVENT_OnItemEnterStorage);
            GlobalEvents.OnItemDropped.AddListener(self.EVENT_OnItemDropped);
        }
        [Restores(DropType,"OnGameExit")]
        public static void DropExit(D self) {
            self.__base_OnGameExit();
            GlobalEvents.OnItemEnterStorage.RemoveListener(self.EVENT_OnItemEnterStorage);
            GlobalEvents.OnItemDropped.RemoveListener(self.EVENT_OnItemDropped);
        }
        [Restores(DropType,"EVENT_OnItemDropped")]
        public static void ItemDropped(D self,int a_itemId,int a_arg2)=>self.MarkItemAsDropped(a_itemId,CalendarManager.Instance.m_time);
        [Restores(DropType,"MarkItemAsDropped")]
        public static void Drop(D self,int a_item,CalendarTime a_time) {
            // Native movups [time+0x10], psrldq 8, movd selects HourCount (+0x18), not seconds/day.
            if(NetworkState.IsHostMachine)D.__f_m_droppedItemTimes(self)[a_item]=a_time.HourCount;
        }
        [Restores(DropType,"MarkItemAsPickedUp")]
        public static void PickUp(D self,int a_item) {
            if(NetworkState.IsHostMachine)D.__f_m_droppedItemTimes(self).Remove(a_item);
        }
    }
}
