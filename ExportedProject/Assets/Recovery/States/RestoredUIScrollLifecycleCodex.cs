using UnityEngine;using UnityEngine.InputSystem;using Core.UI.Components;using Core.UISelection;
namespace GGT.Recovery.States {public static class RestoredUIScrollLifecycleCodex {
 const string T="Core.UI.Components.UIC_ScrollToSelection";
 static InputAction Action(UIC_ScrollToSelection self){var actions=self.OwnerPlayer.m_actions;var asset=self.OwnerPlayer.PlayerInput.actions;return asset.FindAction(DWC_Input.__f_m_UI_ControllerScroll(actions.InputActions).id);}
 [Restores(T,"RegisterEventsInternal")]
 public static void Register(UIC_ScrollToSelection self){if(self.m_enableRightStickScroll)Action(self).Enable();}
 [Restores(T,"DeregisterEventsInternal")]
 public static void Deregister(UIC_ScrollToSelection self){if(self.m_enableRightStickScroll)Action(self).Disable();}
 [Restores(T,"OnEnableInternal")]
 public static void Enable(UIC_ScrollToSelection self){if(self.m_activateOnEnable)self.Activate(true);self.m_cachedControllerScroll=null;self.m_justBecameActive=true;if(self.m_autoScroll){SelectionManager.Instance.OnSelectionChanged.AddListener(self.HandleOnSelectionChanged);self.TryScroll(self.OwnerPlayer.m_eventSystem.currentSelectedGameObject,true,false);}}
 [Restores(T,"OnDisableInternal")]
 public static void Disable(UIC_ScrollToSelection self){if(self.m_deactivateOnDisable)self.Deactivate(true);self.m_cachedControllerScroll=null;if(self.m_autoScroll)SelectionManager.Instance.OnSelectionChanged.RemoveListener(self.HandleOnSelectionChanged);}
}}
