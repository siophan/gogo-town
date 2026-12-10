using Core.Dialogue;using Core.Localization;using Core.Options;using Core.UI;using Core.UI.Menus.Dialogue;using UnityEngine;using UnityEngine.InputSystem;
namespace GGT.Recovery.States {public static class RestoredStandaloneDialogueFlowCodex {
 [Restores("Core.UI.Menus.Dialogue.UIV_Dialogue","OnActivateInternal")]
 public static void Activate(UIV_Dialogue self,bool save){if(save)self.m_desiredActiveState=UIBehaviour.EState.True;self.m_text.fontFeatures=LocalizationManager.Instance.m_currentLanguage.FontFeatures;self.SetPrompt();}
 [Restores("Core.UI.Menus.Dialogue.UIV_Dialogue","SetPrompt")]
 public static void Prompt(UIV_Dialogue self){if(GameOptions.Options.GetOption((EOptionsKeys)101,1)==1){self.m_generalPrompt.SetActive(true);self.m_specificPrompt.Deactivate(true);}else{self.m_generalPrompt.SetActive(false);self.m_specificPrompt.Activate(true);}}
 [Restores("Core.UI.Menus.Dialogue.UIV_StandaloneDialogue","ShowDialogue")]
 public static void Show(UIV_StandaloneDialogue self,LocalizedString[] strings,LocalizedString speaker,DialogueStyle style){self.m_activeDialogue=strings;self.m_dialogue.SetScreenAttach();self.ShowDialogueInternal(strings,speaker,style);}
 [Restores("Core.UI.Menus.Dialogue.UIV_StandaloneDialogue","ShowDialogue")]
 public static void ShowAt(UIV_StandaloneDialogue self,LocalizedString[] strings,LocalizedString speaker,Vector3 world,DialogueStyle style){self.m_activeDialogue=strings;self.m_dialogue.SetWorldAttach(world);self.ShowDialogueInternal(strings,speaker,style);}
 [Restores("Core.UI.Menus.Dialogue.UIV_StandaloneDialogue","ShowDialogueInternal")]
 public static void Begin(UIV_StandaloneDialogue self,LocalizedString[] strings,LocalizedString speaker,DialogueStyle style){self.m_dialogue.SetSpeaker(speaker);self.m_dialogue.SetStyle(style);self.m_activeDialogueLine=-1;self.m_dialogue.Activate(true);self.NextPage();self.StartListening();}
 [Restores("Core.UI.Menus.Dialogue.UIV_StandaloneDialogue","NextPage")]
 public static void Next(UIV_StandaloneDialogue self){self.m_activeDialogueLine++;if(self.m_activeDialogue!=null&&self.m_activeDialogueLine<self.m_activeDialogue.Length){self.m_dialogue.SetText(self.m_activeDialogue[self.m_activeDialogueLine].GetTranslation());return;}self.m_activeDialogue=null;self.m_activeDialogueLine=-1;self.OnDialogueComplete?.Invoke();self.m_dialogue.Deactivate(true);self.StopListening();}
 [Restores("Core.UI.Menus.Dialogue.UIV_StandaloneDialogue","EndDialogue")]
 public static void End(UIV_StandaloneDialogue self){if(self.m_activeDialogue==null)return;self.m_activeDialogue=null;self.m_dialogue.Deactivate(true);self.StopListening();}
 [Restores("Core.UI.Menus.Dialogue.UIV_StandaloneDialogue","INPUT_OnSubmit")]
 public static bool Submit(UIV_StandaloneDialogue self,InputAction.CallbackContext context){if(!self.m_dialogue.SkipTypeWriter())self.NextPage();return true;}
}}
