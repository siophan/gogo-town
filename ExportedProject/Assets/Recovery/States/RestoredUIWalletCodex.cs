using Core.Actors;using Core.Actors.Modules;using Core.GameData;using Core.GameData.Data;using Core.Localization;using Core.Player;using Core.UI;using Core.UI.Visuals;using WC=Core.Actors.Modules.WalletModule.Component;
namespace GGT.Recovery.States {public static class RestoredUIWalletCodex {
 const string T="Core.UI.Visuals.UIV_Wallet",B="Core.UI.Visuals.UIV_ActorBind";
 [Restores(T,"OnEnableInternal")]public static void Enable(UIV_Wallet self){if(self.m_autoBindToPlayer)self.Bind(PlayerManager.Instance.HostPlayerWrapper.ActorId);}
 [Restores(T,"BindsChanged")]public static void BindsChanged(UIV_Wallet self)=>self.Refresh();
 [Restores(T,"AddBinds")]public static void Add(UIV_Wallet self){if(self.BindTarget>=1&&self.BindTarget<=4){if(GameDataManager.Instance.TryGetData<GameData_Coins>(out var d))d.OnChanged.AddListener(self.EVENT_OnCoinsChanged);return;}ActorManager.Instance.m_components.Events.AddEventListener<WC>(self.BindTarget,self.OnWalletChanged);}
 // Native non-player branch removes twice; player branch still removes component event once.
 [Restores(T,"RemoveBinds")]public static void Remove(UIV_Wallet self){if(self.BindTarget>=1&&self.BindTarget<=4){if(GameDataManager.Instance.TryGetData<GameData_Coins>(out var d))d.OnChanged.RemoveListener(self.EVENT_OnCoinsChanged);}else ActorManager.Instance.m_components.Events.RemoveEventListener<WC>(self.BindTarget,self.OnWalletChanged);ActorManager.Instance.m_components.Events.RemoveEventListener<WC>(self.BindTarget,self.OnWalletChanged);}
 [Restores(T,"get_Value")]public static (int Count,int Cap) Value(UIV_Wallet self){if(self.BindTarget>=1&&self.BindTarget<=4){if(GameDataManager.Instance.TryGetData<GameData_Coins>(out var d))return(GameData_Currency.__f_m_amount(d),GameData_Currency.__f_m_cap(d));return(0,0);}var c=WC.Components.Get(self.BindTarget);return(WC.__f_m_count(ref c),WC.__f_m_cap(ref c));}
 [Restores(T,"EVENT_OnCoinsChanged")]public static void CoinsChanged(UIV_Wallet self,int value,int change)=>self.Refresh();
 [Restores(T,"OnWalletChanged")]public static void WalletChanged(UIV_Wallet self,int actor)=>self.Refresh();
 [Restores(T,"Refresh")]public static void Refresh(UIV_Wallet self){var v=self.Value;self.m_label.text=LocalizationUtils.FormatCappedNumber(v.Count,v.Cap);}
}}
