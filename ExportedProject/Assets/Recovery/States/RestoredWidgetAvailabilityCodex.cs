using Core.Assets;
using Core.GameData;
using Core.GameData.Data;
using Core.Phone;
using Core.Tools.Extensions;
using WidgetDataType=Core.Widgets.GameData_WidgetData;
namespace GGT.Recovery.States {
    // Native Core/Widgets/GameData_WidgetData.txt PostInitInternal / RecalculateAvailableWidgets.
    // App UID and UnlockedWidgets(+0x80) relationship verified with objdis and PhoneAppDef typeinfo.
    // Original registry/inventory/asset lookup APIs are reused; no player component or work action edits.
    public static class RestoredWidgetAvailabilityCodex {
        const string WidgetType="Core.Widgets.GameData_WidgetData";
        [Restores(WidgetType,"PostInitInternal")]
        public static void PostInit(WidgetDataType self)=>self.RecalculateAvailableWidgets();
        [Restores(WidgetType,"RecalculateAvailableWidgets")]
        public static void Recalculate(WidgetDataType self) {
            var available=WidgetDataType.__f_m_allAvailableWidgets(self);
            available.Clear();
            available.AddAll(WidgetDataType.__f_m_startingWidgets(self));
            available.AddAll(WidgetDataType.__f_m_widgetsFromStories(self));
            if(GameDataManager.Instance.TryGetData<GameData_Inventory_Apps>(out var apps)) {
                foreach(var uid in apps.GetAvailable(false)) {
                    var app=AssetManager.GetAssetWithUID<PhoneAppDef>(uid);
                    if(app)available.AddAll(app.UnlockedWidgets);
                }
            }
        }
    }
}
