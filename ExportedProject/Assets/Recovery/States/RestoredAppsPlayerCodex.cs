using Core.GameData;
using Core.GameData.Data;
using Core.Managers;
using Core.Phone;
using Core.Widgets;
namespace GGT.Recovery.States {
    public static class RestoredAppsPlayerCodex {
        const string A = "Core.GameData.Data.GameData_Inventory_Apps";
        [Restores(A,"InitializeNewPlayer")]
        public static void InitializeNewPlayer(GameData_Inventory_Apps self, int a_actorId) {
            foreach (var app in GameData_Inventory_Apps.__f_m_startingData(self)) self.MarkAsSeen(a_actorId,app);
            if (a_actorId == 1) self.TryRecalculateWidgets();
        }
        [Restores(A,"InitializeLoadedPlayer")]
        public static void InitializeLoadedPlayer(GameData_Inventory_Apps self, int a_actorId) {
            self.__base_InitializeLoadedPlayer(a_actorId);
            foreach (var app in GameData_Inventory_Apps.__f_m_startingData(self)) self.MarkAsSeen(a_actorId,app);
            if (a_actorId == 1) self.TryRecalculateWidgets();
        }
        [Restores(A,"OnItemDiscoveredInternal")]
        public static void OnItemDiscovered(GameData_Inventory_Apps self, int a_discoveredBy, PhoneAppDef a_object, bool a_silent) {
            var widgets = a_object.UnlockedWidgets;
            if (widgets != null && widgets.Length > 0) self.TryRecalculateWidgets();
        }
        [Restores(A,"TryRecalculateWidgets")]
        public static void TryRecalculateWidgets(GameData_Inventory_Apps self) {
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_WidgetData widgets)) widgets.RecalculateAvailableWidgets();
        }
    }
}
