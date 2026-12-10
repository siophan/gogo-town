using Core.Input;using Core.Localization;using Core.UI.Visuals.Buttons;using Core.UI.Visuals.Prompts;using UnityEngine;using UnityEngine.InputSystem;
namespace GGT.Recovery.States {public static class RestoredUILabelPromptButtonCodex {
 const string T="Core.UI.Visuals.Buttons.UIV_LabelPromptButton";
 [Restores(T,"RegisterEventsInternal")]public static void Register(UIV_LabelPromptButton self){self.__base_RegisterEventsInternal();self.m_prompt.OnSubmitted.AddListener(self.EVENT_OnSubmitted);}
 [Restores(T,"DeregisterEventsInternal")]public static void Deregister(UIV_LabelPromptButton self){self.__base_DeregisterEventsInternal();self.m_prompt.OnSubmitted.RemoveListener(self.EVENT_OnSubmitted);}
 [Restores(T,"EVENT_OnSubmitted")]public static void Submit(UIV_LabelPromptButton self,UIV_Prompt ignored){if((int)self.OwnerPlayer.ActiveControllerType==1||self.IsSelected())self.Button.OnSubmit(null);else self.Select(true);}
 [Restores(T,"SetAction")]public static void Set(UIV_LabelPromptButton self,InputActionReference action){if(action){self.m_prompt.SetInternal(null,action,LocalizedString.Empty,default);self.m_prompt.Activate(true);}else self.m_prompt.Deactivate(true);var offset=self.m_label.rectTransform.offsetMin;float width=self.m_prompt.Active?self.m_prompt.RectTransform.rect.width:-self.m_label.rectTransform.offsetMax.x;self.m_label.rectTransform.offsetMin=new Vector2(width,offset.y);}
}}
