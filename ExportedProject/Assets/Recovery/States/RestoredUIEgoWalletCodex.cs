using Core.GameData;using Core.GameData.Data;using Core.Localization;using Core.UI.Visuals;
namespace GGT.Recovery.States {public static class RestoredUIEgoWalletCodex {
 const string T="Core.UI.Visuals.UIV_EgoWallet";
 [Restores(T,"OnEnableInternal")]public static void Enable(UIV_EgoWallet self){if(!GameDataManager.Instance.TryGetData<GameData_EGO>(out var data))return;data.OnChanged.AddListener(self.HandleOnEGOChanged);self.HandleOnEGOChanged(0,0);}
 [Restores(T,"OnDisableInternal")]public static void Disable(UIV_EgoWallet self){if(GameDataManager.Instance.TryGetData<GameData_EGO>(out var data))data.OnChanged.RemoveListener(self.HandleOnEGOChanged);}
 [Restores(T,"HandleOnEGOChanged")]public static void Changed(UIV_EgoWallet self,int value,int change){if(GameDataManager.Instance.TryGetData<GameData_EGO>(out var data))self.m_label.text=LocalizationUtils.FormatCappedNumber(GameData_Currency.__f_m_amount(data),GameData_Currency.__f_m_cap(data));}
}}
