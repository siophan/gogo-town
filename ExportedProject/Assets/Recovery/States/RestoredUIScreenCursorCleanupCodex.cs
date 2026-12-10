using UnityEngine.InputSystem;using Core.UI.Components;using Core.UI;
namespace GGT.Recovery.States {public static class RestoredUIScreenCursorCleanupCodex {
 const string T="Core.UI.Components.UIV_ScreenCursor";
 [Restores(T,"OnDeactivateInternal")]
 public static void Deactivate(UIV_ScreenCursor self,bool a_saveDesiredState){if(a_saveDesiredState&&self.m_desiredActiveState!=UIBehaviour.EState.None)self.m_desiredActiveState=UIBehaviour.EState.False;if(self.m_virtualMouse!=null)InputSystem.DisableDevice(self.m_virtualMouse,false);}
 [Restores(T,"OnDestroy")]
 public static void Destroy(UIV_ScreenCursor self){self.__base_OnDestroy();if(self.m_virtualMouse!=null){InputSystem.RemoveDevice(self.m_virtualMouse);self.m_virtualMouse=null;}}
}}
