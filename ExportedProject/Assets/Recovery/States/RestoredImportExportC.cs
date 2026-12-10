using System.Collections.Generic;
using Core.Calendar;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.ImportExport;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim.Systems;
using Core.Story;
using Core.Utils;
using Unity.Profiling;
using Host = Core.ImportExport.ImportExportSO.HostInstance;
using DroneC = Core.ImportExport.ImportDroneModule.Component;
using MiniC = Core.ImportExport.MiniExportModule.Component;
using IES = Core.ImportExport.ImportExportSystem;

namespace GGT.Recovery.States {
    // ImportExportSystem (+_Data). Translated from the Ghidra pseudocode + annotated ISIL of GameAssembly.dll.
    public static class RestoredImportExportC {
        const string SYS = "Core.ImportExport.ImportExportSystem";
        const string DATA = "Core.ImportExport.ImportExportSystem/_Data";

        static IES._Data Data(IES self) => SimSystem<IES._Data>.__f_m_instanceData(self);

        // base("Import Export"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
        [Restores(SYS, ".ctor")]
        public static void Ctor(IES self) {
            SimSystem.__bf_Id(self) = "Import Export";
            self.ProfileMarker = new ProfilerMarker("Import Export System");
        }

        [Restores(SYS, "get_ImportExportData")]
        public static Host GetImportExportData(IES self) => SingletonManager<GameDataManager>.Instance.m_importExport as Host;

        [Restores(SYS, "TickInternal")]
        public static void TickInternal(IES self) {
            self.__base_TickInternal();
            if (self.ImportExportData == null) return;
            self.TickDrones();
            self.ProcessMiniExport();
        }

        // Same body as Ensure, behind the IsImportExportActive gate.
        [Restores(SYS, "OnNewMinuteInternal")]
        public static void OnNewMinuteInternal(IES self, int a_old, int a_new, CalendarTime a_newTime) {
            if (!IES.IsImportExportActive()) return;
            EnsureBody(self);
        }

        [Restores(SYS, "OnNewHourInternal")]
        public static void OnNewHourInternal(IES self, int a_old, int a_new, CalendarTime a_newTime) {
            if (!IES.IsImportExportActive()) return;
            self.OnNewHour(a_new);
        }

        [Restores(SYS, "Ensure")]
        public static void Ensure(IES self) => EnsureBody(self);

        // UID.IsValid inlined natively (two non-zero halves).
        static void EnsureBody(IES self) {
            if (ImportExportSO.Instance.__f_m_nextRefreshHour(self.ImportExportData) < 1) self.OnNewHour(-1);
            UID sale = ImportExportSO.Instance.__f_m_currentImportSaleItem(self.ImportExportData);
            if (!sale.IsValid()) self.ImportExportData.RollImportSaleSlot();
        }

        // Total hours = floor(local time in seconds / seconds per hour); IsTimeForRefresh inlined.
        [Restores(SYS, "OnNewHour")]
        public static void OnNewHour(IES self, int a_newHour) {
            double seconds = TimeManager.LocalTimeTicker.__f_m_calendarTime(((IES._Data)self.Data).LocalTime).TotalTimeInSeconds;
            CalendarData calendar = SingletonManager<CalendarManager>.Instance.m_data;
            int hours = (int)System.Math.Floor(seconds / (calendar.SecondsPerMinute * calendar.MinutesPerHour));
            Host host = self.ImportExportData;
            int next = ImportExportSO.Instance.__f_m_nextRefreshHour(host);
            if (next > 0 && hours < next) return;
            host.CalculateNextRefreshTime(hours);
            host = self.ImportExportData;
            host.RollImportSaleSlot();
            ImportExportSO.Instance.__f_m_currentImportData(host).Clear();
            SingletonManager<GameEventManager>.Instance.Trigger<GameEventCollection_Trigger, GameEvent_Trigger>("IMPORTEXPORTUPDATED", default(GameEvent_Trigger));
        }

        // Every MiniExportTimeInMinutes game minutes, auto-mode mini export buildings consume and reward.
        [Restores(SYS, "ProcessMiniExport")]
        public static void ProcessMiniExport(IES self) {
            if (ImportExportSO.Instance.__f_m_minutesUntilMiniExport(self.ImportExportData) <= 0f) {
                ImportExportSO.Instance.__f_m_minutesUntilMiniExport(self.ImportExportData) = self.ImportExportData.Source.MiniExportTimeInMinutes;
            }
            Host host = self.ImportExportData;
            float remaining = ImportExportSO.Instance.__f_m_minutesUntilMiniExport(host);
            float delta = TimeManager.LocalTimeTicker.__f_m_calendarTime(((IES._Data)self.Data).LocalTime).LastDeltaMinutes;
            if (delta < 0f) delta = 0f;
            ImportExportSO.Instance.__f_m_minutesUntilMiniExport(host) = remaining - delta;
            if (ImportExportSO.Instance.__f_m_minutesUntilMiniExport(self.ImportExportData) > 0f) return;
            ImportExportSO.Instance.__f_m_minutesUntilMiniExport(self.ImportExportData) = self.ImportExportData.Source.MiniExportTimeInMinutes;
            List<int> actors = ((IES._Data)self.Data).ActorCache;
            actors.Clear();
            MiniC.Components.GetActors(((IES._Data)self.Data).ActorCache);
            foreach (int id in ((IES._Data)self.Data).ActorCache) {
                MiniC miniC = MiniC.Components.Get(id);
                if (miniC.IsAutoMode) MiniC.ConsumeAndReward(-1, id);
            }
        }

        [Restores(SYS, "TickDrones")]
        public static void TickDrones(IES self) {
            using (ThreadSafeListPool<int>.Get(out List<int> drones)) {
                DroneC.Components.GetActors(drones);
                foreach (int id in drones) {
                    DroneC droneC = DroneC.Components.Get(id);
                    if (self.TickDrone(ref droneC)) droneC.Commit(true);
                }
            }
        }

        // Returns true while the drone lives (caller commits); on the final state the drone is destroyed (DestroyDrone inlined).
        [Restores(SYS, "TickDrone")]
        public static bool TickDrone(IES self, ref DroneC a_droneC) {
            CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(Data(self).LocalTime);
            if (a_droneC.DroneSpawnTime > 0f) {
                a_droneC.DroneSpawnTime -= time.LastDeltaMinutes;
                return true;
            }
            Host host = self.ImportExportData;
            CalendarTime now = TimeManager.LocalTimeTicker.__f_m_calendarTime(Data(self).LocalTime);
            if (!DroneC.ProcessDroneState(ref a_droneC, host, now)) return true;
            host = self.ImportExportData;
            int droneId = a_droneC.ActorId;
            int owner = 1;
            if (DroneC.Components.TryGet(droneId, out DroneC existing) && existing.OwnerPlayerId != 0) owner = existing.OwnerPlayerId;
            SingletonManager<Core.Actors.ActorManager>.Instance.DestroyActor(droneId, false);
            if (host.HasPendingOrders(owner)) host.SpawnImportDrone(owner);
            return false;
        }

        [Restores(SYS, "HasSystem")]
        public static bool HasSystem() {
            if (SingletonManager<StoryManager>.Instance == null) return false;
            if (SingletonManager<GameDataManager>.Instance == null) return false;
            return SingletonManager<GameDataManager>.Instance.m_importExport != null;
        }

        [Restores(SYS, "IsImportExportActive")]
        public static bool IsImportExportActive() {
            if (!IES.HasSystem()) return false;
            StoryManager story = SingletonManager<StoryManager>.Instance;
            ImportExportSO source = SingletonManager<GameDataManager>.Instance.m_importExport.Source;
            return story.IsFlagActive(source.ImportExportGameFlag);
        }

        // StoryManager.SetFlag(Ref, true) inlined natively; then both phone apps are added silently for all players.
        [Restores(SYS, "EnableSystem")]
        public static void EnableSystem() {
            if (!IES.HasSystem()) return;
            StoryManager story = SingletonManager<StoryManager>.Instance;
            story.SetFlag(SingletonManager<GameDataManager>.Instance.m_importExport.Source.ImportExportGameFlag, true);
            if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Apps apps)) return;
            apps.AddEntry(-1, SingletonManager<GameDataManager>.Instance.m_importExport.Source.ImportPhoneApp, true);
            apps.AddEntry(-1, SingletonManager<GameDataManager>.Instance.m_importExport.Source.ExportPhoneApp, true);
        }

        // Type 0 always counts as present.
        [Restores(SYS, "HasBuilding")]
        public static bool HasBuilding(ImportExportModule.EImportExportType a_type) {
            if (a_type == 0) return true;
            foreach (KeyValuePair<int, ImportExportModule.Component> pair in ImportExportModule.Component.Components.Actors) {
                if (pair.Value.Source.ImportExportType == a_type) return true;
            }
            return false;
        }

        // ---------------- _Data ----------------
        [Restores(DATA, "ResetInternal")]
        public static void DataResetInternal(IES._Data self) {
            self.PrevTime = default;
            self.IsActive = false;
        }

        // Natively only the base constructor call.
        [Restores(DATA, ".ctor")]
        public static void DataCtor(IES._Data self) { }
    }
}
