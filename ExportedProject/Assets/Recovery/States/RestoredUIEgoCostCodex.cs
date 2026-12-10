using Core.GameData;using Core.GameData.Data;using Core.Input.Wrapper;using Core.Localization;using Core.UI.Visuals;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredUIEgoCostCodex {
 const string T="Core.UI.Visuals.UIV_EgoCostDisplay";
 [Restores("Core.GameData.Data.GameData_EGO","CanAfford")]public static bool CanAfford(int value)=>!GameDataManager.Instance.TryGetData<GameData_EGO>(out var data)||GameData_Currency.__f_m_amount(data)>=value;
 [Restores(T,"RegisterEventsInternal")]public static void Register(UIV_EgoCostDisplay self){if(GameDataManager.Instance.TryGetData<GameData_EGO>(out var data))data.OnChanged.AddListener(self.EVENT_OnChanged);}
 [Restores(T,"DeregisterEventsInternal")]public static void Deregister(UIV_EgoCostDisplay self){if(GameDataManager.Instance.TryGetData<GameData_EGO>(out var data))data.OnChanged.RemoveListener(self.EVENT_OnChanged);}
 [Restores(T,"EVENT_OnChanged")]public static void Changed(UIV_EgoCostDisplay self,int x,int y)=>self.Refresh();
 [Restores(T,"SetCost")]public static void Set(UIV_EgoCostDisplay self,int value){self.m_value=value;self.Refresh();}
 [Restores(T,"Refresh")]public static void Refresh(UIV_EgoCostDisplay self){self.CanAfford=GameData_EGO.CanAfford(self.m_value);var colour=(self.CanAfford?self.m_canPurchaseColour:self.m_noEgoColour).GetOrElse(Color.white);if(self.m_value>0)self.m_egoValue.text=LocalizationUtils.FormatNumber(self.m_value);else{colour=self.m_freeColour.GetOrElse(Color.white);self.m_egoValue.text=new LocalizedString("UI/StockItems/Free").GetTranslation(ELocalPlayerId.None);}self.m_egoImage.color=colour;}
}}
