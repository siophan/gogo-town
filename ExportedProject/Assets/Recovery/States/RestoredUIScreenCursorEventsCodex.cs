using UnityEngine.InputSystem;using UnityEngine.InputSystem.LowLevel;using Core.UI.Components;
namespace GGT.Recovery.States {public static class RestoredUIScreenCursorEventsCodex {
 const string T="Core.UI.Components.UIV_ScreenCursor";
 [Restores(T,"RegisterEventsInternal")]
 public static void Register(UIV_ScreenCursor self){
  if(self.m_submitReference&&self.m_submitReference.action!=null){var action=self.OwnerPlayer.GetAction(self.m_submitReference);action.started+=self.INPUT_OnButton;action.canceled+=self.INPUT_OnButton;action.Enable();}
  if(self.m_moveAxisReference&&self.m_moveAxisReference.action!=null)self.OwnerPlayer.GetAction(self.m_moveAxisReference).Enable();
  if(self.m_cancelReference&&self.m_cancelReference.action!=null){var action=self.OwnerPlayer.GetAction(self.m_cancelReference);action.started+=self.INPUT_OnButton;action.canceled+=self.INPUT_OnButton;action.Enable();}
 }
 [Restores(T,"DeregisterEventsInternal")]
 public static void Deregister(UIV_ScreenCursor self){
  if(self.m_submitReference&&self.m_submitReference.action!=null){var action=self.OwnerPlayer.GetAction(self.m_submitReference);action.started-=self.INPUT_OnButton;action.canceled-=self.INPUT_OnButton;action.Disable();}
  if(self.m_moveAxisReference&&self.m_moveAxisReference.action!=null)self.OwnerPlayer.GetAction(self.m_moveAxisReference).Disable();
  if(self.m_cancelReference&&self.m_cancelReference.action!=null){var action=self.OwnerPlayer.GetAction(self.m_cancelReference);action.started-=self.INPUT_OnButton;action.canceled-=self.INPUT_OnButton;action.Disable();}
 }
 [Restores(T,"INPUT_OnButton")]
 public static void Button(UIV_ScreenCursor self,InputAction.CallbackContext a_obj){
  if(self.m_virtualMouse==null||!self.m_virtualMouse.enabled)return;
  MouseButton button;if(a_obj.action.id==self.m_submitReference.action.id)button=MouseButton.Left;else if(a_obj.action.id==self.m_cancelReference.action.id)button=MouseButton.Forward;else return;
  bool pressed=a_obj.control.IsPressed(0);
  if(button==MouseButton.Left){if(a_obj.started)self.Tap(true);else if(a_obj.canceled)self.Tap(false);}
  if(a_obj.control.device is Mouse&&button==MouseButton.Left)return;
  MouseState state;self.m_virtualMouse.CopyState(out state);state=state.WithButton(button,pressed);InputState.Change(self.m_virtualMouse,state);
 }
}}
