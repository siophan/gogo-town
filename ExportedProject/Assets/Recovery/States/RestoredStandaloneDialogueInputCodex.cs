using Core.Input.Wrapper;using Core.Options;using Core.UI.Menus.Dialogue;using Core.UI.Menus.SeedBank;using Core.Utils;using UnityEngine.InputSystem;
namespace GGT.Recovery.States {public static class RestoredStandaloneDialogueInputCodex {
 [Restores("Core.UI.Menus.Dialogue.UIV_StandaloneDialogue",".ctor")]
 public static void Init(UIV_StandaloneDialogue self){self.OnDialogueComplete=new Callback();}
 [Restores("Core.UI.Menus.Dialogue.UIV_StandaloneDialogue","get_HasActiveDialogue")]
 public static bool Active(UIV_StandaloneDialogue self)=>self.m_activeDialogue!=null&&self.m_activeDialogueLine>=0&&self.m_activeDialogueLine<self.m_activeDialogue.Length;
 [Restores("Core.UI.Menus.SeedBank.UIMenu_Dialogue","GetDialogueAction",IsStatic=true)]
 public static InputAction Action(PlayerInputActions actions)=>GameOptions.Options.GetOption((EOptionsKeys)101,1)==1?DWC_Input.__f_m_UI_Dialogue_Continue(actions.InputActions):DWC_Input.__f_m_UI_Dialogue_Continue_Specific(actions.InputActions);
 [Restores("Core.UI.Menus.Dialogue.UIV_StandaloneDialogue","StartListening")]
 public static void Start(UIV_StandaloneDialogue self){if(self.m_subscribed)return;var actions=self.OwnerPlayer.m_actions;actions.AddEventListener(UIMenu_Dialogue.GetDialogueAction(actions),self.INPUT_OnSubmit,PlayerInputActions.EEventType.PERFORMED,false);actions.EnableMap(DWC_Input.__f_m_UI_Dialogue(actions.InputActions).id);self.m_subscribed=true;}
 [Restores("Core.UI.Menus.Dialogue.UIV_StandaloneDialogue","StopListening")]
 public static void Stop(UIV_StandaloneDialogue self){if(!self.m_subscribed)return;var actions=self.OwnerPlayer.m_actions;actions.RemoveEventListener(UIMenu_Dialogue.GetDialogueAction(actions),self.INPUT_OnSubmit,PlayerInputActions.EEventType.PERFORMED,false);actions.DisableMap(DWC_Input.__f_m_UI_Dialogue(actions.InputActions).id);self.m_subscribed=false;}
}}
