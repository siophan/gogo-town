using Core.UI;
using Core.UI.Components;
using Core.Input;
using Core.Input.Wrapper;
using Core.Managers;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredUIInputModeCodex {
  const string T="Core.UI.Components.UIC_InputModeSwitch";
  [Restores(T,"RegisterEventsInternal")]
  public static void Register(UIC_InputModeSwitch self)=>SingletonManager<InputManager>.Instance.OnControllerChange.AddListener(self.HandleOnControllerChange);
  [Restores(T,"DeregisterEventsInternal")]
  public static void Deregister(UIC_InputModeSwitch self)=>SingletonManager<InputManager>.Instance.OnControllerChange.RemoveListener(self.HandleOnControllerChange);
  [Restores(T,"OnActivateInternal")]
  public static void Activate(UIC_InputModeSwitch self,bool a_saveDesiredState)=>self.Refresh();
  [Restores(T,"HandleOnControllerChange")]
  public static void Changed(UIC_InputModeSwitch self,ELocalPlayerId a_playerId,InputManager.EControlType a_obj){if(self.m_parent.OwnerPlayerId==a_playerId&&self.m_currentType!=a_obj){self.m_currentType=a_obj;self.Refresh();}}
  [Restores(T,"Refresh")]
  public static void Refresh(UIC_InputModeSwitch self){var objects=self.m_mkb;self.TryActivate(objects,PlayerWrapper_Local.__bf_ActiveControllerType(self.OwnerPlayer)==InputManager.EControlType.MKB);objects=self.m_controller;self.TryActivate(objects,PlayerWrapper_Local.__bf_ActiveControllerType(self.OwnerPlayer)==InputManager.EControlType.Controller);}
  [Restores(T,"TryActivate")]
  public static void TryActivate(UIC_InputModeSwitch self,GameObject[] a_objects,bool a_active){foreach(var obj in a_objects){var visual=obj.GetComponent<UIVisualBase>();if(visual){if(a_active)visual.Activate(true);else visual.Deactivate(true);}else obj.SetActive(a_active);}}
 }
}
