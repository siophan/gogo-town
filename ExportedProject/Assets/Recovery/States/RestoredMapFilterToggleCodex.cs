using Core.UI;using Core.UI.Map;using UnityEngine.InputSystem;
namespace GGT.Recovery.States {public static class RestoredMapFilterToggleCodex {
 [Restores("Core.UI.Map.UIV_Map","ToggleFilters")]
 public static void Toggle(UIV_Map self){var panel=self.m_filters;if(panel.m_active==UIBehaviour.ETransitioningState.True)panel.Deactivate(false);else panel.Activate(false);}
 [Restores("Core.UI.Map.UIV_Map","EVENT_OnToggleFilters")]
 public static void Prompt(UIV_Map self)=>self.ToggleFilters();
 [Restores("Core.UI.Map.UIV_Map","EVENT_OnToggleFilters")]
 public static bool Input(UIV_Map self,InputAction.CallbackContext a_context){self.ToggleFilters();return true;}
}}
