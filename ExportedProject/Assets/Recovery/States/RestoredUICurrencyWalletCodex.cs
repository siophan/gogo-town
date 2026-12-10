using Core.Localization;using Core.UI;using Core.UI.Visuals;
namespace GGT.Recovery.States {public static class RestoredUICurrencyWalletCodex {
 const string T="Core.UI.Visuals.UIV_CurrencyWallet";
 [Restores(T,".ctor")]public static void Ctor(UIV_CurrencyWallet self)=>self.m_usePrimaryPlayerWallet=true;
 [Restores(T,"get_BindTarget")]public static int Target(UIV_CurrencyWallet self)=>self.m_usePrimaryPlayerWallet?1:self.OwnerActorId;
 [Restores(T,"CreateInternal")]public static void Create(UIV_CurrencyWallet self){self.__base_CreateInternal();self.m_image.Load(self.m_type.m_icon);self.m_bgImage.color=self.m_type.m_colour;}
 [Restores(T,"OnActivateInternal")]public static void Activate(UIV_CurrencyWallet self,bool save){if(save)self.m_desiredActiveState=UIBehaviour.EState.True;self.EVENT_OnChanged(0,0);}
 [Restores(T,"RegisterEventsInternal")]public static void Register(UIV_CurrencyWallet self)=>self.m_type.AddOnChangedListener(self.EVENT_OnChanged);
 [Restores(T,"DeregisterEventsInternal")]public static void Deregister(UIV_CurrencyWallet self)=>self.m_type.RemoveOnChangedListener(self.EVENT_OnChanged);
 [Restores(T,"EVENT_OnCoinsChanged")]public static void ActorChanged(UIV_CurrencyWallet self,int actor)=>self.EVENT_OnChanged(0,0);
 [Restores(T,"EVENT_OnChanged")]public static void Changed(UIV_CurrencyWallet self,int value,int delta){int count=self.m_type.GetCount();bool capped=self.m_type.TryGetCap(out var cap);self.m_label.text=capped?LocalizationUtils.FormatCappedNumber(count,cap):LocalizationUtils.FormatNumber(count);}
}}
