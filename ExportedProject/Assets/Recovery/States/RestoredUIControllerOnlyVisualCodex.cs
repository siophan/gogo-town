using Core.Input;using Core.Input.Wrapper;using Core.UI;using Core.UI.Visuals.Prompts;
namespace GGT.Recovery.States {public static class RestoredUIControllerOnlyVisualCodex {
 const string T="Core.UI.Visuals.Prompts.UIV_ControllerOnlyVisual";
 [Restores(T,"OnActivateInternal")]public static void Activate(UIV_ControllerOnlyVisual self,bool save){if(save)self.m_desiredActiveState=UIBehaviour.EState.True;self.m_container.SetActive((int)self.OwnerPlayer.ActiveControllerType==2);}
 [Restores(T,"RegisterEventsInternal")]public static void Register(UIV_ControllerOnlyVisual self){InputManager.Instance.OnGlyphChange.AddListener(self.EVENT_OnGlyphChange);}
 [Restores(T,"DeregisterEventsInternal")]public static void Deregister(UIV_ControllerOnlyVisual self){InputManager.Instance.OnGlyphChange.RemoveListener(self.EVENT_OnGlyphChange);}
 [Restores(T,"EVENT_OnGlyphChange")]public static void Changed(UIV_ControllerOnlyVisual self,ELocalPlayerId player){if(self.OwnerPlayerId==player)self.m_container.SetActive((int)self.OwnerPlayer.ActiveControllerType==2);}
 [Restores(T,"RefreshState")]public static void Refresh(UIV_ControllerOnlyVisual self){self.m_container.SetActive((int)self.OwnerPlayer.ActiveControllerType==2);}
}}
