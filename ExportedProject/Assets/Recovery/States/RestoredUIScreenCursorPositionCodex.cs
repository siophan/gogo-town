using UnityEngine;using UnityEngine.InputSystem.LowLevel;using Core.UI.Components;
namespace GGT.Recovery.States {public static class RestoredUIScreenCursorPositionCodex {
 const string T="Core.UI.Components.UIV_ScreenCursor";
 [Restores(T,"get_ScreenPosition")]
 public static Vector2 Get(UIV_ScreenCursor self){return new Vector2(self.transform.position.x,self.transform.position.y);}
 [Restores(T,"set_ScreenPosition")]
 public static void Set(UIV_ScreenCursor self,Vector2 value){var transform=self.transform;var position=transform.position;position.x=value.x;position.y=value.y;transform.position=position;InputState.Change<Vector3>(self.m_virtualMouse.position,position);}
}}
