using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Types;
using Core.Assets;
using Core.Calendar;
using Core.Calendar.Agenda;
using Core.Calendar.Agenda.Events;
using Core.Debugging;
using Core.GameData;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Sim.Systems.Agenda;
using Core.Story;
using Core.Tools.Extensions;
using Core.Types;
using Core.Utils;
using Unity.Profiling;

namespace GGT.Recovery.States {
    // NPC agenda / event scheduling (Recovery/isil-annotated/AgendaSystem_Host.txt, AgendaSystemBase`1.txt,
    // AgendaSystemBaseData.txt, AgendaSystem_Host_NestedType__Data.txt; float/branch detail from objdis).
    // Shared notes:
    //  * "today/now" is the system's local calendar time (SimSystem.InstanceData.LocalTime.m_calendarTime).
    //  * Native builds day/minute times as a fresh CalendarTime { TotalTimeInSeconds = int product } + Refresh
    //    (all other fields zero); DayStart / MinuteTime below reproduce that, including int overflow.
    //  * UnityEngine.Object == / != are the Unity operators, as in native (inlined CompareBaseObjects).
    public static class RestoredAgendaSystem {
        const string H = "Core.Sim.Systems.Agenda.AgendaSystem_Host";
        const string HD = "Core.Sim.Systems.Agenda.AgendaSystem_Host/_Data";
        const string B = "Core.Sim.Systems.Agenda.AgendaSystemBase`1";
        const string BD = "Core.Sim.Systems.Agenda.AgendaSystemBaseData";

        // ------------------------------------------------------------------ shared helpers

        static AgendaSystem_Host._Data D(AgendaSystem_Host self) => SimSystem<AgendaSystem_Host._Data>.__f_m_instanceData(self);

        static CalendarTime LocalNow(SimSystem.InstanceData data) => TimeManager.LocalTimeTicker.__f_m_calendarTime(data.LocalTime);

        static CalendarTime DayStart(CalendarData cd, int day) {
            var t = new CalendarTime { TotalTimeInSeconds = (double)unchecked(cd.SecondsPerMinute * cd.MinutesPerHour * cd.HoursPerDay * day) };
            t.Refresh(cd);
            return t;
        }

        static CalendarTime MinuteTime(CalendarData cd, int minutes) {
            var t = new CalendarTime { TotalTimeInSeconds = (double)unchecked(minutes * cd.SecondsPerMinute) };
            t.Refresh(cd);
            return t;
        }

        static AgendaSO WorldAgendaFrom(GameDataManager gdm) => gdm.m_worldInstanceData.ActiveWorldData.m_agenda;

        // Interval test shared by both IsFreeTime overloads (comisd/jb chains: NaN never counts as overlap).
        static bool Overlaps(double s, double e, double itemStart, double itemEnd) {
            if (s >= itemStart && itemEnd >= s) return true;
            if (e >= itemStart && itemEnd >= e) return true;
            if (itemStart >= s && e >= itemStart) return true;
            if (itemEnd >= s && e >= itemEnd) return true;
            return false;
        }

        // ================================================================== AgendaSystemBaseData

        [Restores(BD, ".ctor")]
        public static void BaseData_Ctor(AgendaSystemBaseData self) {
            self.Agenda = new List<AgendaItem>();
            self.ActiveAgenda = new List<AgendaItem>();
            self.DailyAgendaHistory = new List<AgendaItem>();
        }

        [Restores(BD, "Clear")]
        public static void BaseData_Clear(AgendaSystemBaseData self) {
            self.Agenda.Clear();
            self.ActiveAgenda.Clear();
            self.DailyAgendaHistory.Clear();
            self.ClearInternal();
        }

        // Native: Clear() then the inlined CalendarTimeSystemData.ResetInternal (PrevTime = default).
        [Restores(BD, "ResetInternal")]
        public static void BaseData_ResetInternal(AgendaSystemBaseData self) {
            self.Clear();
            self.PrevTime = default;
        }

        [Restores(BD, "OnAgendaUpdate")]
        public static void BaseData_OnAgendaUpdate(AgendaSystemBaseData self, AgendaItem a_item, AgendaSystemBaseData.ETarget a_target, bool a_isAdd) {
            List<AgendaItem> list;
            switch (a_target) {
                case AgendaSystemBaseData.ETarget.Agenda: list = self.Agenda; break;
                case AgendaSystemBaseData.ETarget.ActiveAgenda: list = self.ActiveAgenda; break;
                case AgendaSystemBaseData.ETarget.DailyAgendaHistory: list = self.DailyAgendaHistory; break;
                default: throw new ArgumentOutOfRangeException("a_target", a_target, null);
            }
            if (a_isAdd) {
                list.Add(a_item);
                if (a_target == AgendaSystemBaseData.ETarget.ActiveAgenda) self.OnActiveItemStarted(a_item);
            } else {
                list.Remove(a_item);
                if (a_target == AgendaSystemBaseData.ETarget.ActiveAgenda) self.OnActiveItemEnded(a_item);
            }
        }

        // ================================================================== AgendaSystem_Host._Data

        [Restores(HD, ".ctor")]
        public static void HostData_Ctor(AgendaSystem_Host._Data self) {
            self.EndingAgenda = new List<AgendaItem>();
            self.RecentHistory = new Dictionary<UID, List<int>>();
        }

        [Restores(HD, "ClearInternal")]
        public static void HostData_ClearInternal(AgendaSystem_Host._Data self) {
            self.EndingAgenda.Clear();
            self.RecentHistory.Clear();
            self.QueueData = new AgendaQueueSO.ActiveAgendaQueues();
        }

        [Restores(HD, "SerializeChild")]
        public static void HostData_SerializeChild(AgendaSystem_Host._Data self, Serializer a_serializer) {
            self.__base_SerializeChild(a_serializer); // CalendarTimeSystemData.SerializeChild
            a_serializer.AddChildList(14, ref self.Agenda, new List<AgendaItem>());
            a_serializer.AddChildList(14, ref self.ActiveAgenda, new List<AgendaItem>());
            a_serializer.AddChildList(14, ref self.EndingAgenda, new List<AgendaItem>());
            a_serializer.AddInt(14, ref self.LastPlannedDay, 0);
            a_serializer.AddBool(14, ref self.AutoDisabled, false);
            a_serializer.AddChildList(14, ref self.DailyAgendaHistory, new List<AgendaItem>());
            a_serializer.AddUIDIntListDictionary(16, ref self.RecentHistory, new Dictionary<UID, List<int>>());
            a_serializer.AddChildSerialize(96, ref self.QueueData);
        }

        // ================================================================== AgendaSystemBase<TData>

        // Placeholder base chain passes a null id; redo what SimSystem..ctor derives from "Agenda".
        [Restores(B, ".ctor")]
        public static void Base_Ctor<TData>(AgendaSystemBase<TData> self) where TData : AgendaSystemBaseData, new() {
            SimSystem.__bf_Id(self) = "Agenda";
            self.ProfileMarker = new ProfilerMarker("Agenda System");
        }

        [Restores(B, "OnCreatedInternal")]
        public static void Base_OnCreatedInternal<TData>(AgendaSystemBase<TData> self) where TData : AgendaSystemBaseData, new() {
            self.InitNetworking();
            IAgendaSystem.Get = self;
        }

        [Restores(B, "ResetSystemInternal")]
        public static void Base_ResetSystemInternal<TData>(AgendaSystemBase<TData> self) where TData : AgendaSystemBaseData, new() {
            // Inlined DisposeNetworking.
            var msgs = AgendaSystemBase<TData>.__f_m_networkMessages(self);
            if (msgs != null) {
                msgs.Unsubscribe();
                AgendaSystemBase<TData>.__f_m_networkMessages(self) = null;
            }
            IAgendaSystem.Get = null;
        }

        [Restores(B, "WriteHostData")]
        public static void Base_WriteHostData<TData>(AgendaSystemBase<TData> self, SerializerNetworkWrite a_writer) where TData : AgendaSystemBaseData, new() {
            a_writer.AddChildList(0, ref SimSystem<TData>.__f_m_instanceData(self).Agenda, new List<AgendaItem>());
            a_writer.AddChildList(0, ref SimSystem<TData>.__f_m_instanceData(self).ActiveAgenda, new List<AgendaItem>());
            a_writer.AddChildList(0, ref SimSystem<TData>.__f_m_instanceData(self).DailyAgendaHistory, new List<AgendaItem>());
        }

        [Restores(B, "ReadHostData")]
        public static void Base_ReadHostData<TData>(AgendaSystemBase<TData> self, SerializerNetworkRead a_reader) where TData : AgendaSystemBaseData, new() {
            a_reader.AddChildList(0, ref SimSystem<TData>.__f_m_instanceData(self).Agenda, new List<AgendaItem>());
            a_reader.AddChildList(0, ref SimSystem<TData>.__f_m_instanceData(self).ActiveAgenda, new List<AgendaItem>());
            a_reader.AddChildList(0, ref SimSystem<TData>.__f_m_instanceData(self).DailyAgendaHistory, new List<AgendaItem>());
        }

        [Restores(B, "InitNetworking")]
        public static void Base_InitNetworking<TData>(AgendaSystemBase<TData> self) where TData : AgendaSystemBaseData, new() {
            AgendaSystemBase<TData>.__f_m_networkMessages(self) =
                new NetworkStatusMessage<AgendaSystemBase<TData>.ENetworkMessage>((NetworkMessage.MessageType)105, typeof(AgendaSystemBaseData));
            AgendaSystemBase<TData>.__f_m_networkMessages(self).Register(AgendaSystemBase<TData>.ENetworkMessage.ClearAgenda, self.NetworkRead_OnClearAgenda);
            AgendaSystemBase<TData>.__f_m_networkMessages(self).Register(AgendaSystemBase<TData>.ENetworkMessage.ClearDailyAgenda, self.NetworkRead_OnClearDailyAgenda);
            AgendaSystemBase<TData>.__f_m_networkMessages(self).Register(AgendaSystemBase<TData>.ENetworkMessage.AgendaUpdate, self.NetworkRead_OnAgendaUpdate);
            AgendaSystemBase<TData>.__f_m_networkMessages(self).Subscribe();
        }

        [Restores(B, "DisposeNetworking")]
        public static void Base_DisposeNetworking<TData>(AgendaSystemBase<TData> self) where TData : AgendaSystemBaseData, new() {
            var msgs = AgendaSystemBase<TData>.__f_m_networkMessages(self);
            if (msgs == null) return;
            msgs.Unsubscribe();
            AgendaSystemBase<TData>.__f_m_networkMessages(self) = null;
        }

        [Restores(B, "NetworkWrite_Generic")]
        public static void Base_NetworkWrite_Generic<TData>(AgendaSystemBase<TData> self, AgendaSystemBase<TData>.ENetworkMessage a_msg) where TData : AgendaSystemBaseData, new() {
            // Native has no CanSend check here.
            var packet = AgendaSystemBase<TData>.__f_m_networkMessages(self).PrepareSend((int)a_msg);
            AgendaSystemBase<TData>.__f_m_networkMessages(self).Send(packet);
        }

        [Restores(B, "NetworkRead_OnClearAgenda")]
        public static void Base_NetworkRead_OnClearAgenda<TData>(AgendaSystemBase<TData> self, SerializerNetworkRead a_obj) where TData : AgendaSystemBaseData, new() =>
            SimSystem<TData>.__f_m_instanceData(self).Agenda.Clear();

        [Restores(B, "NetworkRead_OnClearDailyAgenda")]
        public static void Base_NetworkRead_OnClearDailyAgenda<TData>(AgendaSystemBase<TData> self, SerializerNetworkRead a_obj) where TData : AgendaSystemBaseData, new() =>
            SimSystem<TData>.__f_m_instanceData(self).DailyAgendaHistory.Clear();

        [Restores(B, "NetworkRead_OnAgendaUpdate")]
        public static void Base_NetworkRead_OnAgendaUpdate<TData>(AgendaSystemBase<TData> self, SerializerNetworkRead a_obj) where TData : AgendaSystemBaseData, new() {
            var target = a_obj.BinaryReader.ReadEnum<AgendaSystemBaseData.ETarget>();
            bool isAdd = a_obj.BinaryReader.ReadBoolean();
            var item = default(AgendaItem);
            item.Serialize(a_obj);
            // Native inlines AgendaSystemBaseData.OnAgendaUpdate.
            SimSystem<TData>.__f_m_instanceData(self).OnAgendaUpdate(item, target, isAdd);
        }

        [Restores(B, "NetworkWrite_AgendaUpdate")]
        public static void Base_NetworkWrite_AgendaUpdate<TData>(AgendaSystemBase<TData> self, AgendaItem a_item, bool a_isAdd, AgendaSystemBaseData.ETarget a_target) where TData : AgendaSystemBaseData, new() {
            var msgs = AgendaSystemBase<TData>.__f_m_networkMessages(self);
            if (msgs == null || !msgs.CanSend) return;
            var packet = AgendaSystemBase<TData>.__f_m_networkMessages(self).PrepareSend((int)AgendaSystemBase<TData>.ENetworkMessage.AgendaUpdate);
            packet.BinaryWriter.WriteEnum(a_target);
            packet.BinaryWriter.Write(a_isAdd);
            a_item.Serialize(packet);
            AgendaSystemBase<TData>.__f_m_networkMessages(self).Send(packet);
        }

        [Restores(B, "get_CurrentTime")]
        public static CalendarTime Base_get_CurrentTime<TData>(AgendaSystemBase<TData> self) where TData : AgendaSystemBaseData, new() =>
            LocalNow(SimSystem<TData>.__f_m_instanceData(self));

        [Restores(B, "get_AgendaList")]
        public static List<AgendaItem> Base_get_AgendaList<TData>(AgendaSystemBase<TData> self) where TData : AgendaSystemBaseData, new() =>
            SimSystem<TData>.__f_m_instanceData(self).Agenda;

        [Restores(B, "get_ActiveCount")]
        public static int Base_get_ActiveCount<TData>(AgendaSystemBase<TData> self) where TData : AgendaSystemBaseData, new() =>
            SimSystem<TData>.__f_m_instanceData(self).ActiveAgenda.Count;

        [Restores(B, "IsActive")]
        public static bool Base_IsActive<TData>(AgendaSystemBase<TData> self, AgendaEventSO a_event) where TData : AgendaSystemBaseData, new() {
            for (int i = SimSystem<TData>.__f_m_instanceData(self).ActiveAgenda.Count - 1; i >= 0; i--)
                if (SimSystem<TData>.__f_m_instanceData(self).ActiveAgenda[i].Event == a_event) return true;
            return false;
        }

        [Restores(B, "GetEventsOfTypeOnDay")]
        public static bool Base_GetEventsOfTypeOnDay<TData, T>(AgendaSystemBase<TData> self, CalendarTime a_time, ref List<T> a_value)
            where TData : AgendaSystemBaseData, new() where T : AgendaEventSO {
            using (ThreadSafeListPool<AgendaItem>.Get(out List<AgendaItem> items)) {
                AgendaSystemBase<TData>.GetEventsForDay(a_time, SimSystem<TData>.__f_m_instanceData(self).DailyAgendaHistory, ref items);
                self.GetEventsForDay(a_time, ref items);
                foreach (var item in items)
                    if (item.Event is T typed) a_value.Add(typed);
                return a_value.Count > 0;
            }
        }

        [Restores(B, "GetFirstEventOfType")]
        public static bool Base_GetFirstEventOfType<TData, T>(AgendaSystemBase<TData> self, CalendarTime a_time, out T a_out)
            where TData : AgendaSystemBaseData, new() where T : AgendaEventSO {
            using (ThreadSafeListPool<AgendaItem>.Get(out List<AgendaItem> items)) {
                AgendaSystemBase<TData>.GetEventsForDay(a_time, SimSystem<TData>.__f_m_instanceData(self).DailyAgendaHistory, ref items);
                self.GetEventsForDay(a_time, ref items);
                foreach (var item in items) {
                    if (item.Event is T typed) { a_out = typed; return true; }
                }
                a_out = null;
                return false;
            }
        }

        [Restores(B, "GetEventsForDay")]
        public static void Base_GetEventsForDay<TData>(AgendaSystemBase<TData> self, CalendarTime a_time, ref List<AgendaItem> a_agendaScratch) where TData : AgendaSystemBaseData, new() {
            AgendaSystemBase<TData>.GetEventsForDay(a_time, SimSystem<TData>.__f_m_instanceData(self).ActiveAgenda, ref a_agendaScratch);
            AgendaSystemBase<TData>.GetEventsForDay(a_time, SimSystem<TData>.__f_m_instanceData(self).Agenda, ref a_agendaScratch);
        }

        // Static overload: items overlapping a_day's DayCount; an item ending exactly at a_day's time (same day,
        // |diff| < Mathf.Epsilon) is skipped.
        [Restores(B, "GetEventsForDay")]
        public static void Base_GetEventsForDayStatic<TData>(CalendarTime a_day, List<AgendaItem> a_items, ref List<AgendaItem> a_agendaItems) where TData : AgendaSystemBaseData, new() {
            foreach (var item in a_items) {
                var end = item.EndTime;
                if (end.DayCount == a_day.DayCount && (double)UnityEngine.Mathf.Epsilon > Math.Abs(end.TotalTimeInSeconds - a_day.TotalTimeInSeconds)) continue;
                if (item.StartTime.DayCount > a_day.DayCount) continue;
                if (end.DayCount < a_day.DayCount) continue;
                a_agendaItems.Add(item);
            }
        }

        [Restores(B, "IsEnqueuedOrActive")]
        public static bool Base_IsEnqueuedOrActive<TData>(AgendaSystemBase<TData> self, AgendaEventSO a_sourceSpawnEvent) where TData : AgendaSystemBaseData, new() {
            foreach (var item in SimSystem<TData>.__f_m_instanceData(self).Agenda)
                if (item.Event == a_sourceSpawnEvent) return true;
            foreach (var item in SimSystem<TData>.__f_m_instanceData(self).ActiveAgenda)
                if (item.Event == a_sourceSpawnEvent) return true;
            return false;
        }

        [Restores(B, "IsEnqueued")]
        public static bool Base_IsEnqueued<TData>(AgendaSystemBase<TData> self, AgendaEventSO a_sourceSpawnEvent) where TData : AgendaSystemBaseData, new() {
            foreach (var item in SimSystem<TData>.__f_m_instanceData(self).Agenda)
                if (item.Event == a_sourceSpawnEvent) return true;
            return false;
        }

        // ================================================================== IAgendaSystem

        // Same chain as AgendaSystem_Host.GetWorldAgenda (direct SingletonManager<GameDataManager>.s_instance read).
        [Restores("Core.Sim.Systems.Agenda.IAgendaSystem", "get_Agenda", IsStatic = true)]
        public static AgendaSO IAgendaSystem_get_Agenda() => WorldAgendaFrom(SingletonManager<GameDataManager>.s_instance);

        // ================================================================== AgendaSystem_Host

        [Restores(H, ".ctor")]
        public static void Host_Ctor(AgendaSystem_Host self) {
            self.LookAheadTime = 7;
            AgendaSystem_Host.__f_m_categoryScratch(self) = new List<AgendaSO.CategoryRule>();
            AgendaSystem_Host.__f_m_eventScratch(self) = new List<AgendaSO.EventRule>();
            AgendaSystem_Host.__f_m_pendingEventScratch(self) = new List<AgendaSO.EventRule>();
            AgendaSystem_Host.__f_m_costScratch(self) = new Dictionary<UID, int>();
            // base("Agenda"): the placeholder chain passes a null id.
            SimSystem.__bf_Id(self) = "Agenda";
            self.ProfileMarker = new ProfilerMarker("Agenda System");
        }

        [Restores(H, "OnGameStartInternal")]
        public static void OnGameStartInternal(AgendaSystem_Host self, bool a_isNewGame) {
            self.__base_OnGameStartInternal(a_isNewGame);
            // Inlined ActorManager.HasNonDestroyedActor(5): make sure the system actor exists.
            if ((object)SingletonManager<ActorManager>.s_instance == null) throw new NullReferenceException();
            if (!ActorComponent.Components.TryGet(5, out ActorComponent comp) || comp.IsDestroyed) {
                var type = AssetManager.Instance.GetFirstAssetOfType<SystemActorType>();
                ActorManager.Instance.CreateActor(type, -1, true, 5);
            }
            var data = D(self);
            if (!a_isNewGame) {
                // Loaded game: re-run the load hook of every active item (inlined AgendaEventSO.OnLoadEvent).
                // A null ActiveAgenda list just returns natively.
                if (data.ActiveAgenda == null) return;
                foreach (var item in data.ActiveAgenda) {
                    if (item.Event == null) continue;
                    item.Event.OnLoadEventInternal();
                }
                return;
            }
            data.LastPlannedDay = -1;
            int oldDay = CalendarManager.Instance.m_time.DayCount;
            int newDay = CalendarManager.Instance.m_time.DayCount;
            self.OnNewDayInternal(oldDay, newDay, CalendarManager.Instance.m_time);
        }

        [Restores(H, "TickInternal")]
        public static void TickInternal(AgendaSystem_Host self) {
            var world = SingletonManager<GameDataManager>.s_instance.m_worldInstanceData.ActiveWorldData;
            if ((object)world == null) throw new NullReferenceException();
            bool enabled = false;
            if (!AgendaSystem_Host.DisableAgenda) {
                var agenda = world.m_agenda;
                enabled = !agenda.EnableFlag.HasValue || StoryManager.Instance.IsFlagActive(agenda.EnableFlag);
            }
            var data = D(self);
            if (enabled) {
                if (data.AutoDisabled) {
                    data.AutoDisabled = false;
                    self.Regenerate(false);
                }
            } else if (!data.AutoDisabled) {
                data.AutoDisabled = true;
                self.ClearAgenda();
            }
            self.__base_TickInternal();
        }

        [Restores(H, "OnNewDayInternal")]
        public static void OnNewDayInternal(AgendaSystem_Host self, int a_old, int a_new, CalendarTime a_newTime) {
            var data = D(self);
            if (data.AutoDisabled) return;
            data.DailyAgendaHistory.Clear();
            self.NetworkWrite_Generic(AgendaSystemBase<AgendaSystem_Host._Data>.ENetworkMessage.ClearDailyAgenda);
            int lastPlanned = D(self).LastPlannedDay;
            int count = unchecked(self.LookAheadTime - D(self).LastPlannedDay + a_new);
            for (int i = 1; i <= count; i++) self.PlanNewAgenda(lastPlanned + i);
        }

        [Restores(H, "OnNewMinuteInternal")]
        public static void OnNewMinuteInternal(AgendaSystem_Host self, int a_old, int a_new, CalendarTime a_newTime) =>
            self.ProcessActiveAgendaItems(a_newTime, CalendarManager.Instance.m_data);

        [Restores(H, "RebuildQueue")]
        public static void RebuildQueue(AgendaQueueSO a_queue) {
            if (IAgendaSystem.Get is AgendaSystem_Host host) host.RebuildQueueInternal(a_queue);
        }

        [Restores(H, "RebuildQueueInternal")]
        public static void RebuildQueueInternal(AgendaSystem_Host self, AgendaQueueSO a_queue) {
            if (a_queue == null) return;
            bool canSchedule = a_queue.CanSchedule();
            var data = D(self);
            bool hasData = data.QueueData != null && data.QueueData.HasQueueData(a_queue);
            if (canSchedule) {
                if (hasData) return;
                var agenda = GameDataManager.Instance.m_worldInstanceData.ActiveWorldData.m_agenda;
                int day = LocalNow(self.Data).DayCount;
                for (; day <= D(self).LastPlannedDay; day++) {
                    var cd = SingletonManager<CalendarManager>.s_instance.m_data;
                    if ((object)cd == null) throw new NullReferenceException();
                    self.PlanQueue(day, a_queue, agenda, DayStart(cd, day), cd);
                }
                return;
            }
            // Queue can no longer schedule: drop its planned items and end its active ones.
            for (int i = D(self).Agenda.Count - 1; i >= 0; i--)
                if (a_queue.Contains(D(self).Agenda[i].Event)) D(self).Agenda.RemoveAt(i);
            for (int i = D(self).ActiveAgenda.Count - 1; i >= 0; i--) {
                var item = D(self).ActiveAgenda[i];
                if (a_queue.Contains(item.Event)) self.EndEvent(ref item);
            }
            if (hasData) D(self).QueueData.Clear(a_queue);
        }

        [Restores(H, "ClearAgenda")]
        public static void ClearAgenda(AgendaSystem_Host self) {
            // Native ends every *planned* (Data.Agenda) item, walking backwards with re-checked indices.
            for (int i = D(self).Agenda.Count - 1; i >= 0; i--) {
                var item = D(self).Agenda[i];
                self.EndEvent(ref item);
            }
            D(self).Clear();
            D(self).LastPlannedDay = -1;
            self.NetworkWrite_Generic(AgendaSystemBase<AgendaSystem_Host._Data>.ENetworkMessage.ClearAgenda);
        }

        [Restores(H, "Regenerate")]
        public static void Regenerate(AgendaSystem_Host self, bool a_clearExisting) {
            if (a_clearExisting) self.ClearAgenda();
            D(self).LastPlannedDay = -1;
            int oldDay = CalendarManager.Instance.m_time.DayCount;
            int newDay = CalendarManager.Instance.m_time.DayCount;
            self.OnNewDayInternal(oldDay, newDay, CalendarManager.Instance.m_time);
        }

        [Restores(H, "PlanNewAgenda")]
        public static void PlanNewAgenda(AgendaSystem_Host self, int a_dayIndex) {
            var agenda = WorldAgendaFrom(SingletonManager<GameDataManager>.s_instance);
            D(self).LastPlannedDay = a_dayIndex;
            var cd = CalendarManager.Instance.m_data;
            if ((object)cd == null) throw new NullReferenceException();
            var time = DayStart(cd, a_dayIndex);
            AgendaSystem_Host.__f_m_categoryScratch(self).Clear();
            AgendaSystem_Host.__f_m_eventScratch(self).Clear();
            AgendaSystem_Host.__f_m_costScratch(self).Clear();
            AgendaSystem_Host.__f_m_pendingEventScratch(self).Clear();
            agenda.GetValidCategoryRules(time, cd, ref AgendaSystem_Host.__f_m_categoryScratch(self));
            // Inlined AgendaSO.GetValidEvents: auto-schedulable rules of a valid category that are valid today.
            var categories = AgendaSystem_Host.__f_m_categoryScratch(self);
            var rules = agenda.EventRules;
            for (int i = 0; i < rules.Length; i++) {
                var rule = rules[i];
                if (!AgendaSO.IsCategoryValid(categories, rule.Event.Category)) continue;
                if (!rule.CanAutoSchedule) continue;
                if (!rule.IsValid(time, cd)) continue;
                AgendaSystem_Host.__f_m_eventScratch(self).Add(rule);
            }
            self.CalculateCosts(time, cd, AgendaSystem_Host.__f_m_eventScratch(self), ref AgendaSystem_Host.__f_m_costScratch(self));
            AgendaSystem_Host.__f_m_eventScratch(self).Sort(self.SortEvents);
            foreach (var category in AgendaSystem_Host.__f_m_categoryScratch(self))
                AgendaSO.SelectCategoryEvents(time, cd, category.Category, AgendaSystem_Host.__f_m_eventScratch(self), ref AgendaSystem_Host.__f_m_pendingEventScratch(self));
            self.PlanAndManageEventHistory(AgendaSystem_Host.__f_m_pendingEventScratch(self), time, cd);
            var queues = agenda.AutoAgendaQueues;
            for (int i = 0; i < queues.Length; i++) self.PlanQueue(a_dayIndex, queues[i], agenda, time, cd);
            var data = D(self);
            if (data.QueueData != null) data.QueueData.Clean(a_dayIndex);
        }

        [Restores(H, "PlanQueue")]
        public static void PlanQueue(AgendaSystem_Host self, int a_dayIndex, AgendaQueueSO a_queue, AgendaSO a_agendaData, CalendarTime a_time, CalendarData a_data) {
            if (!a_queue.CanSchedule()) return;
            var data = D(self);
            if (data.QueueData == null) data.QueueData = new AgendaQueueSO.ActiveAgendaQueues();
            var queues = D(self).QueueData;
            AgendaEventSO evt = null;
            // Inlined AgendaQueueSO.TryGetEventForDay.
            if (!a_queue.CanSchedule()) return;
            if (!queues.GetOrCreateData(a_queue, a_dayIndex).GetEventForDay(queues, a_dayIndex, out evt)) return;
            if (evt == null) return;
            var category = evt.Category;
            if (category != null) {
                if ((object)a_agendaData == null) throw new NullReferenceException();
                if (!a_agendaData.IsValidCategory(evt.Category, a_time, a_data)) return;
            }
            if (self.GetFreeTime(a_time, a_data, evt, out CalendarTime freeTime)) self.AddEvent(evt, freeTime);
            else Log.Error(string.Format("Unable to schedule {0}", evt));
        }

        [Restores(H, "PlanAndManageEventHistory")]
        public static void PlanAndManageEventHistory(AgendaSystem_Host self, List<AgendaSO.EventRule> a_rules, CalendarTime a_time, CalendarData a_data) {
            foreach (var rule in a_rules) {
                if (!self.GetFreeTime(a_time, a_data, rule, out CalendarTime start)) continue;
                self.AddEvent(rule, start);
                var history = D(self).RecentHistory;
                var evt = rule.Event;
                if ((object)evt == null) throw new NullReferenceException();
                UID key = evt.GUID;
                var fresh = new List<int>();
                history.TryAdd(key, fresh);
                int durationHours = evt.Duration / a_data.MinutesPerHour;
                D(self).RecentHistory[evt.GUID].AddUnique(unchecked(start.HourCount + durationHours));
                // RECENT_HISTORY_SIZE = LookAheadTime * 3.
                if (D(self).RecentHistory[evt.GUID].Count > unchecked(self.LookAheadTime * 3))
                    D(self).RecentHistory[evt.GUID].RemoveAt(0);
            }
        }

        // Random free slot of the day for a queue event: candidate start minutes 0..(minutesPerDay - Duration - 1)
        // in shuffled order (inlined ListExtensions.Shuffle with Rando.global).
        [Restores(H, "GetFreeTime")]
        public static bool GetFreeTime_Event(AgendaSystem_Host self, CalendarTime a_dayTime, CalendarData a_data, AgendaEventSO a_event, out CalendarTime a_time) {
            if ((object)a_event == null || (object)a_data == null) throw new NullReferenceException();
            int lastStart = unchecked(a_data.MinutesPerHour * a_data.HoursPerDay - a_event.Duration);
            int dayMinutes = (int)Math.Floor(a_dayTime.TotalTimeInSeconds / a_data.SecondsPerMinute);
            using (ThreadSafeListPool<int>.Get(out List<int> minutes)) {
                for (int m = 0; m < lastStart; m++) minutes.Add(m);
                int n = minutes.Count;
                while (n > 1) {
                    int bound = n;
                    n--;
                    int k = Rando.global.Next(bound);
                    int picked = minutes[k];
                    minutes[k] = minutes[n];
                    minutes[n] = picked;
                }
                while (minutes.Count > 0) {
                    int minute = minutes[0];
                    minutes.RemoveAt(0);
                    var start = MinuteTime(a_data, unchecked(minute + dayMinutes));
                    var end = MinuteTime(a_data, unchecked(a_event.Duration + minute + dayMinutes));
                    if (AgendaSystem_Host.IsFreeTime(a_event, ref start, ref end)) {
                        a_time = start;
                        return true;
                    }
                }
                a_time = default;
                return false;
            }
        }

        [Restores(H, "IsBeforeNow")]
        public static bool IsBeforeNow(CalendarTime a_dayTime, CalendarTime a_startTime, CalendarTime a_endTime) {
            double now = CalendarManager.Instance.m_time.TotalTimeInSeconds;
            if (now > a_startTime.TotalTimeInSeconds + a_dayTime.TotalTimeInSeconds) return true;
            if (now > a_endTime.TotalTimeInSeconds + a_dayTime.TotalTimeInSeconds) return true;
            return false;
        }

        // Rule overload. No PotentialStartTimes -> the day time itself is accepted unchecked. Otherwise the
        // start times are tried from a random offset (Rando.transitory). An empty PotentialStartTimes array
        // tries the day time itself (the end time below double-counts the day minutes; native quirk kept).
        [Restores(H, "GetFreeTime")]
        public static bool GetFreeTime_Rule(AgendaSystem_Host self, CalendarTime a_dayTime, CalendarData a_data, AgendaSO.EventRule a_event, out CalendarTime a_time) {
            if (a_event.PotentialStartTimes == null) {
                a_time = a_dayTime;
                return true;
            }
            int dayMinutes = (int)Math.Floor(a_dayTime.TotalTimeInSeconds / a_data.SecondsPerMinute);
            var agenda = GameDataManager.Instance.m_worldInstanceData.ActiveWorldData.m_agenda;
            if (a_event.PotentialStartTimes.Length != 0) {
                int offset = Rando.transitory.Next(0, a_event.PotentialStartTimes.Length - 1);
                for (int i = 0; i < a_event.PotentialStartTimes.Length; i++) {
                    int startMinute = a_event.PotentialStartTimes[unchecked(i + offset) % a_event.PotentialStartTimes.Length];
                    var start = MinuteTime(a_data, unchecked(dayMinutes + startMinute));
                    var end = MinuteTime(a_data, unchecked(a_event.Event.Duration + startMinute + dayMinutes));
                    if (self.IsOnCooldown(start, a_event)) continue;
                    var list = D(self).Agenda;
                    if (AgendaSystem_Host.IsFreeTime(a_event, a_data, agenda, start, end, list, a_event.Event.Category)) {
                        a_time = start;
                        return true;
                    }
                }
                a_time = default;
                return false;
            }
            var evt = a_event.Event;
            if ((object)evt == null) throw new NullReferenceException();
            int floorMinutes = (int)Math.Floor(a_dayTime.TotalTimeInSeconds / a_data.SecondsPerMinute);
            var dayEnd = MinuteTime(a_data, unchecked(floorMinutes + evt.Duration + dayMinutes));
            // Inlined IsBeforeNow(a_dayTime, a_dayTime, dayEnd).
            double now = CalendarManager.Instance.m_time.TotalTimeInSeconds;
            if (now > a_dayTime.TotalTimeInSeconds + a_dayTime.TotalTimeInSeconds || now > dayEnd.TotalTimeInSeconds + a_dayTime.TotalTimeInSeconds) {
                a_time = default;
                return false;
            }
            if (self.IsOnCooldown(a_dayTime, a_event)) {
                a_time = default;
                return false;
            }
            var agendaList = D(self).Agenda;
            if (AgendaSystem_Host.IsFreeTime(a_event, a_data, agenda, a_dayTime, dayEnd, agendaList, a_event.Event.Category)) {
                a_time = a_dayTime;
                return true;
            }
            a_time = default;
            return false;
        }

        // a_data / a_agenda are unused natively. a_category filters the compared items; an event rule with
        // AllowCategoryOverlap ignores every item.
        [Restores(H, "IsFreeTime")]
        public static bool IsFreeTime_Rule(AgendaSO.EventRule? a_event, CalendarData a_data, AgendaSO a_agenda, CalendarTime a_startTime, CalendarTime a_endTime, List<AgendaItem> a_list, AgendaCategorySO a_category) {
            var now = IAgendaSystem.Get.CurrentTime;
            if (now.TotalTimeInSeconds > a_startTime.TotalTimeInSeconds) return false;
            if (now.TotalTimeInSeconds > a_endTime.TotalTimeInSeconds) return false;
            foreach (var item in a_list) {
                var evt = item.Event;
                if (a_category != null) {
                    if ((object)evt == null) throw new NullReferenceException();
                    if (evt.Category != a_category) continue;
                }
                if (a_event.HasValue && a_event.Value.Event.AllowCategoryOverlap) continue;
                var itemEnd = item.EndTime;
                if (Overlaps(a_startTime.TotalTimeInSeconds, a_endTime.TotalTimeInSeconds, item.StartTime.TotalTimeInSeconds, itemEnd.TotalTimeInSeconds)) return false;
            }
            return true;
        }

        [Restores(H, "IsFreeTime")]
        public static bool IsFreeTime_Event(AgendaEventSO a_event, ref CalendarTime a_startTime, ref CalendarTime a_endTime) {
            var now = IAgendaSystem.Get.CurrentTime;
            if (now.TotalTimeInSeconds > a_startTime.TotalTimeInSeconds) return false;
            if (now.TotalTimeInSeconds > a_endTime.TotalTimeInSeconds) return false;
            foreach (var item in IAgendaSystem.Get.AgendaList) {
                var evt = item.Event;
                if ((object)a_event == null) throw new NullReferenceException();
                if (a_event.Category != null) {
                    if ((object)evt == null) throw new NullReferenceException();
                    if (evt.Category != a_event.Category) continue;
                }
                var itemEnd = item.EndTime;
                if (Overlaps(a_startTime.TotalTimeInSeconds, a_endTime.TotalTimeInSeconds, item.StartTime.TotalTimeInSeconds, itemEnd.TotalTimeInSeconds)) return false;
            }
            return true;
        }

        // Lower cost first, then higher Priority first.
        [Restores(H, "SortEvents")]
        public static int SortEvents(AgendaSystem_Host self, AgendaSO.EventRule a_x, AgendaSO.EventRule a_y) {
            int costX = AgendaSystem_Host.__f_m_costScratch(self)[AgendaSO.EventRule.__f_m_id(ref a_x)];
            int costY = AgendaSystem_Host.__f_m_costScratch(self)[AgendaSO.EventRule.__f_m_id(ref a_y)];
            if (costX < costY) return -1;
            if (costX > costY) return 1;
            if (a_y.Priority < a_x.Priority) return -1;
            return a_y.Priority > a_x.Priority ? 1 : 0;
        }

        // Native adds a metric's Cost when its condition evaluates FALSE.
        [Restores(H, "CalculateCosts")]
        public static void CalculateCosts(AgendaSystem_Host self, CalendarTime a_time, CalendarData a_data, List<AgendaSO.EventRule> a_eventScratch, ref Dictionary<UID, int> a_costScratch) {
            foreach (var rule in a_eventScratch) {
                var costs = a_costScratch;
                var r = rule;
                int cost = 0;
                var metrics = r.CostMetrics;
                for (int i = 0; i < metrics.Length; i++) {
                    var metric = metrics[i];
                    if (!metric.Condition.Group.Evaluate(a_time, a_data)) cost = unchecked(cost + metric.Cost);
                }
                costs[AgendaSO.EventRule.__f_m_id(ref r)] = cost;
            }
        }

        [Restores(H, "ProcessActiveAgendaItems")]
        public static void ProcessActiveAgendaItems(AgendaSystem_Host self, CalendarTime a_time, CalendarData a_data) {
            // Ending items move to the daily history once their event reports HasEnded.
            for (int i = D(self).EndingAgenda.Count - 1; i >= 0; i--) {
                var item = D(self).EndingAgenda[i];
                if (item.Event.HasEndedInternal(item)) {
                    D(self).DailyAgendaHistory.Add(item);
                    self.NetworkWrite_AgendaUpdate(item, true, AgendaSystemBaseData.ETarget.DailyAgendaHistory);
                    D(self).EndingAgenda.RemoveAt(i);
                }
            }
            // Planned items whose start time has come: begin them (unless already over) and drop them from the plan.
            for (int i = D(self).Agenda.Count - 1; i >= 0; i--) {
                var item = D(self).Agenda[i];
                // Inlined IsReadyToActivate (comisd/setb: NaN counts as not ready).
                if (!(LocalNow(D(self)).TotalTimeInSeconds >= item.StartTime.TotalTimeInSeconds)) continue;
                if (!self.IsComplete(item)) {
                    if (self.BeginEvent(a_time, a_data, ref item)) {
                        D(self).ActiveAgenda.Add(item);
                        self.NetworkWrite_AgendaUpdate(item, true, AgendaSystemBaseData.ETarget.ActiveAgenda);
                    }
                }
                self.NetworkWrite_AgendaUpdate(item, false, AgendaSystemBaseData.ETarget.Agenda);
                D(self).Agenda.RemoveAt(i);
            }
            // Active items that are complete end (inlined IsComplete).
            for (int i = D(self).ActiveAgenda.Count - 1; i >= 0; i--) {
                var item = D(self).ActiveAgenda[i];
                if (self.IsComplete(item)) self.EndEvent(ref item);
            }
        }

        [Restores(H, "IsReadyToActivate")]
        public static bool IsReadyToActivate(AgendaSystem_Host self, AgendaItem a_item) =>
            LocalNow(D(self)).TotalTimeInSeconds >= a_item.StartTime.TotalTimeInSeconds;

        [Restores(H, "GetWorldAgenda")]
        public static AgendaSO GetWorldAgenda() => WorldAgendaFrom(SingletonManager<GameDataManager>.s_instance);

        [Restores(H, "TryGetEvent")]
        public static bool TryGetEvent(UID a_id, out AgendaEventSO a_event) {
            a_event = null;
            if (!a_id.IsValid()) return false;
            var rules = GameDataManager.Instance.m_worldInstanceData.ActiveWorldData.m_agenda.EventRules;
            for (int i = 0; i < rules.Length; i++) {
                var rule = rules[i];
                if (AgendaSO.EventRule.__f_m_id(ref rule) == a_id) {
                    a_event = rule.Event;
                    return true;
                }
            }
            return false;
        }

        // Duration > 0: past its end time; otherwise (all-day) once the local day has moved past its start day.
        [Restores(H, "IsComplete")]
        public static bool IsComplete(AgendaSystem_Host self, AgendaItem a_item) {
            int duration = a_item.Event.Duration;
            var now = LocalNow(D(self));
            if (duration > 0) return now.TotalTimeInSeconds > a_item.EndTime.TotalTimeInSeconds;
            return now.DayCount > a_item.StartTime.DayCount;
        }

        [Restores(H, "AddEvent")]
        public static void AddEvent_Rule(AgendaSystem_Host self, AgendaSO.EventRule a_event, CalendarTime a_startTime) {
            var item = new AgendaItem(a_event, a_startTime);
            D(self).Agenda.Add(item);
            self.NetworkWrite_AgendaUpdate(item, true, AgendaSystemBaseData.ETarget.Agenda);
        }

        [Restores(H, "AddEvent")]
        public static void AddEvent_Event(AgendaSystem_Host self, AgendaEventSO a_event, CalendarTime a_startTime) {
            if (a_event == null) throw new Exception("Attempting to add NULL event");
            var item = new AgendaItem(a_event, a_startTime);
            D(self).Agenda.Add(item);
            self.NetworkWrite_AgendaUpdate(item, true, AgendaSystemBaseData.ETarget.Agenda);
        }

        // Inlined AgendaEventSO.OnEndEvent: run EndLogic (source -1, owner/agent = system actor 5), then
        // OnEndEventInternal(logicId, false). Items whose event has not ended yet go to EndingAgenda.
        [Restores(H, "EndEvent")]
        public static void EndEvent(AgendaSystem_Host self, ref AgendaItem a_event) {
            var evt = a_event.Event;
            if ((object)evt == null) throw new NullReferenceException();
            int logicId = -1;
            if (evt.EndLogic != null) logicId = LogicSystem.Execute(-1, 5, 5, evt.EndLogic.VariableGroup);
            evt.OnEndEventInternal(logicId, false);
            a_event.ActiveLogicID = logicId;
            if (!evt.HasEndedInternal(a_event)) D(self).EndingAgenda.Add(a_event);
            D(self).ActiveAgenda.Remove(a_event);
            self.NetworkWrite_AgendaUpdate(a_event, false, AgendaSystemBaseData.ETarget.ActiveAgenda);
        }

        [Restores(H, "TerminateEvent")]
        public static void TerminateEvent(AgendaSystem_Host self, ref AgendaItem a_event) {
            a_event.Event.OnTerminateEventInternal();
            D(self).ActiveAgenda.Remove(a_event);
            self.NetworkWrite_AgendaUpdate(a_event, false, AgendaSystemBaseData.ETarget.ActiveAgenda);
        }

        [Restores(H, "BeginEvent")]
        public static bool BeginEvent(AgendaSystem_Host self, CalendarTime a_time, CalendarData a_data, ref AgendaItem a_event) {
            var evt = a_event.Event;
            if ((object)evt == null) throw new NullReferenceException();
            if (!evt.CanBegin(a_time, a_data)) return false;
            if (evt.OnBeginEvent(out int logicId)) {
                a_event.ActiveLogicID = logicId;
                return true;
            }
            self.EndEvent(ref a_event);
            return false;
        }

        [Restores(H, "IsEnding")]
        public static bool IsEnding(AgendaSystem_Host self, AgendaEventSO a_event) {
            for (int i = D(self).EndingAgenda.Count - 1; i >= 0; i--)
                if (D(self).EndingAgenda[i].Event == a_event) return true;
            return false;
        }

        [Restores(H, "RemoveEvent")]
        public static void RemoveEvent_Active(AgendaSystem_Host self, AgendaEventSO a_event) =>
            self.RemoveEvent(a_event, ref D(self).ActiveAgenda);

        [Restores(H, "RemoveEvent")]
        public static void RemoveEvent_List(AgendaSystem_Host self, AgendaEventSO a_event, ref List<AgendaItem> a_items) {
            for (int i = a_items.Count - 1; i >= 0; i--) {
                var item = a_items[i];
                if (item.Event == a_event) self.TerminateEvent(ref item);
            }
        }

        [Restores(H, "GetActiveItemForRule")]
        public static AgendaItem? GetActiveItemForRule(AgendaSystem_Host self, AgendaSO.EventRule a_rule) {
            foreach (var item in D(self).ActiveAgenda)
                if (item.EventRuleID == AgendaSO.EventRule.__f_m_id(ref a_rule)) return item;
            return null;
        }

        [Restores(H, "CanScheduleOnDay")]
        public static bool CanScheduleOnDay(AgendaSystem_Host self, int a_day, AgendaEventSO a_event) {
            var cd = CalendarManager.Instance.m_data;
            if ((object)cd == null) throw new NullReferenceException();
            var time = DayStart(cd, a_day);
            if (!self.TryGetEventRule(a_event, out AgendaSO.EventRule rule)) {
                // Native re-reads CalendarManager.Instance here (null -> NRE) and returns true.
                if ((object)CalendarManager.Instance == null) throw new NullReferenceException();
                return true;
            }
            return self.GetFreeTime(time, cd, rule, out _);
        }

        // Plans an auto-schedulable rule of this event on every already planned day (today..LastPlannedDay).
        [Restores(H, "AddAutoSchedule")]
        public static void AddAutoSchedule_Event(AgendaSystem_Host self, AgendaEventSO a_agendaEvent) {
            if (self.IsEnqueuedOrActive(a_agendaEvent)) return;
            var now = CalendarManager.Instance.m_time;
            var cd = CalendarManager.Instance.m_data;
            int today = now.DayCount;
            int lastPlanned = D(self).LastPlannedDay;
            if (lastPlanned == today) return;
            using (ThreadSafeListPool<AgendaSO.EventRule>.Get(out List<AgendaSO.EventRule> scratch)) {
                var rules = IAgendaSystem.Agenda.EventRules;
                for (int i = 0; i < rules.Length; i++) {
                    var rule = rules[i];
                    if (rule.Event != a_agendaEvent) continue;
                    if (!rule.CanAutoSchedule) continue;
                    if (!rule.IsValid(now, cd)) continue;
                    for (int day = today; day <= lastPlanned; day++) {
                        if ((object)cd == null) throw new NullReferenceException();
                        var time = DayStart(cd, day);
                        if (!rule.IsValid(time, cd)) continue;
                        scratch.Clear();
                        scratch.Add(rule);
                        self.PlanAndManageEventHistory(scratch, time, cd);
                    }
                }
            }
        }

        [Restores(H, "FindEventsWithSpawner")]
        public static void FindEventsWithSpawner(AgendaSystem_Host self, ActorType a_type, ref HashSet<AgendaEvent_Spawn> a_events) {
            using (ThreadSafeListPool<AgendaEvent_Spawn>.Get(out List<AgendaEvent_Spawn> spawns)) {
                AssetManager.Instance.GetAssetsOfType(ref spawns);
                foreach (var spawn in spawns)
                    if (spawn.SpawnHub == a_type) a_events.Add(spawn);
            }
        }

        [Restores(H, "AddAutoSchedule")]
        public static void AddAutoSchedule_ActorType(AgendaSystem_Host self, ActorType a_actorType) {
            using (ThreadSafeHashSetPool<AgendaEvent_Spawn>.Get(out HashSet<AgendaEvent_Spawn> events)) {
                self.FindEventsWithSpawner(a_actorType, ref events);
                foreach (var spawn in events) self.AddAutoSchedule(spawn);
            }
        }

        [Restores(H, "AddEventToNextAvailableTime")]
        public static bool AddEventToNextAvailableTime(AgendaSystem_Host self, AgendaEventSO a_agendaEvent, IntRange a_dayRange) {
            var rules = IAgendaSystem.Agenda.EventRules;
            for (int i = 0; i < rules.Length; i++) {
                var rule = rules[i];
                if (rule.Event != a_agendaEvent) continue;
                var cd = CalendarManager.Instance.m_data;
                int span = unchecked(a_dayRange.Max - a_dayRange.Min);
                for (int j = 0; j < span; j++) {
                    int today = LocalNow(self.Data).DayCount;
                    if ((object)cd == null) throw new NullReferenceException();
                    var time = DayStart(cd, unchecked(today + a_dayRange.Min + j));
                    if (self.GetFreeTime(time, cd, rule, out CalendarTime free)) {
                        self.AddEvent(rule, free);
                        return true;
                    }
                }
            }
            Log.Error(LogFilters.Agenda, string.Format("Unable to enqueue {0}", a_agendaEvent));
            return false;
        }

        // Schedules the event one game second from now, replacing an active/ending instance first.
        [Restores(H, "AddEventImmediately")]
        public static bool AddEventImmediately(AgendaSystem_Host self, AgendaEventSO a_agendaEvent) {
            if (!self.TryGetEventRule(a_agendaEvent, out AgendaSO.EventRule rule)) {
                Log.Error(LogFilters.Agenda, string.Format("Unable to find rule for {0}", a_agendaEvent));
                return false;
            }
            var cd = CalendarManager.Instance.m_data;
            var time = new CalendarTime { TotalTimeInSeconds = LocalNow(self.Data).TotalTimeInSeconds + 1.0 };
            time.Refresh(cd);
            if (self.IsActive(a_agendaEvent)) {
                Log.Error(LogFilters.Agenda, string.Format("Removing active event: {0}", a_agendaEvent));
                self.RemoveEvent(a_agendaEvent, ref D(self).ActiveAgenda);
            } else if (self.IsEnding(a_agendaEvent)) {
                Log.Error(LogFilters.Agenda, string.Format("Removing ending event: {0}", a_agendaEvent));
                self.RemoveEvent(a_agendaEvent, ref D(self).EndingAgenda);
            }
            self.AddEvent(rule, time);
            return true;
        }

        [Restores(H, "AddEventAtTime")]
        public static bool AddEventAtTime(AgendaSystem_Host self, AgendaEventSO a_agendaEvent, CalendarTime a_time) {
            if (self.IsActive(a_agendaEvent)) {
                Log.Error(LogFilters.Agenda, string.Format("Removing active event: {0}", a_agendaEvent));
                self.RemoveEvent(a_agendaEvent, ref D(self).ActiveAgenda);
            } else if (self.IsEnding(a_agendaEvent)) {
                Log.Error(LogFilters.Agenda, string.Format("Removing ending event: {0}", a_agendaEvent));
                self.RemoveEvent(a_agendaEvent, ref D(self).EndingAgenda);
            }
            self.AddEvent(a_agendaEvent, a_time);
            return true;
        }

        [Restores(H, "TryGetEventRule")]
        public static bool TryGetEventRule(AgendaSystem_Host self, AgendaEventSO a_event, out AgendaSO.EventRule a_rule) {
            var rules = IAgendaSystem.Agenda.EventRules;
            for (int i = 0; i < rules.Length; i++) {
                if (rules[i].Event == a_event) {
                    a_rule = rules[i];
                    return true;
                }
            }
            a_rule = default;
            return false;
        }

        // NoRepeating: on cooldown while it is the most recent event of its category. CooldownInHours > 0:
        // on cooldown while the hours since its last recorded run are <= CooldownInHours.
        [Restores(H, "IsOnCooldown")]
        public static bool IsOnCooldown(AgendaSystem_Host self, CalendarTime a_time, AgendaSO.EventRule a_evt) {
            var evt = a_evt.Event;
            if ((object)evt == null) throw new NullReferenceException();
            if (evt.NoRepeating) {
                var last = self.GetLastEventInCategory(a_time, evt.Category);
                if (last == a_evt.Event) return true;
            }
            if (a_evt.CooldownInHours > 0)
                return a_evt.CooldownInHours >= self.GetHoursSince(a_evt.Event, a_time.HourCount);
            return false;
        }

        // Picks the history entry with the smallest value of the list overload of GetHoursSince (which natively
        // returns an index into the history list, see below).
        [Restores(H, "GetLastEventInCategory")]
        public static AgendaEventSO GetLastEventInCategory(AgendaSystem_Host self, CalendarTime a_time, AgendaCategorySO a_categorySo) {
            AgendaEventSO best = null;
            int bestHours = int.MaxValue;
            foreach (var entry in D(self).RecentHistory) {
                var evt = AssetManager.GetAssetWithUID<AgendaEventSO>(entry.Key);
                if (evt == null) continue;
                if (evt.Category != a_categorySo) continue;
                int hours = self.GetHoursSince(entry.Value, a_time.HourCount);
                if (hours < bestHours) {
                    bestHours = hours;
                    best = evt;
                }
            }
            return best;
        }

        [Restores(H, "GetHoursSince")]
        public static int GetHoursSince_Event(AgendaSystem_Host self, AgendaEventSO a_event, int a_timeHourCount) {
            List<int> history = null;
            var data = D(self);
            if ((object)data == null || (object)a_event == null) throw new NullReferenceException();
            if (data.RecentHistory.TryGetValue(a_event.GUID, out history)) {
                if (history.Count != 0) {
                    // Inlined list overload: index of the matching hour, else the last entry before it, else 0.
                    int index = history.IndexOf(a_timeHourCount);
                    if (index == -1) {
                        index = 0;
                        for (int i = history.Count - 1; i >= 0; i--) {
                            if (history[i] < a_timeHourCount) { index = i; break; }
                        }
                    }
                    int hour = history[index];
                    if (a_timeHourCount >= hour) return unchecked(a_timeHourCount - hour);
                }
            }
            return int.MaxValue;
        }

        // Native returns an INDEX (not hours): the index of a_timeHourCount, else the highest index whose hour
        // is below it, else 0.
        [Restores(H, "GetHoursSince")]
        public static int GetHoursSince_List(AgendaSystem_Host self, List<int> a_recentHistory, int a_timeHourCount) {
            int index = a_recentHistory.IndexOf(a_timeHourCount);
            if (index != -1) return index;
            for (int i = a_recentHistory.Count - 1; i >= 0; i--)
                if (a_recentHistory[i] < a_timeHourCount) return i;
            return 0;
        }
    }
}
