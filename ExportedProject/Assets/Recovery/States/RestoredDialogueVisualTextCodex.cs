using System.Text.RegularExpressions;using Core.Audio;using Core.Localization;using Core.UI;using Core.UI.Anims;using Core.UI.Menus.Dialogue;using System;using System.Reflection;using System.Runtime.ExceptionServices;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredDialogueVisualTextCodex {
 const float MeasureHeight=2147483648f;
 static bool SteamDeck(){try{var manager=Type.GetType("SteamManager, Steamworks.NET",true);if(!(bool)manager.GetProperty("Initialized").GetValue(null))return false;return (bool)Type.GetType("Steamworks.SteamUtils, com.rlabrecque.steamworks.net",true).GetMethod("IsSteamRunningOnSteamDeck").Invoke(null,null);}catch(TargetInvocationException error) when(error.InnerException!=null){ExceptionDispatchInfo.Capture(error.InnerException).Throw();throw;}}

 [Restores("Core.UI.Menus.Dialogue.UIV_Dialogue",".ctor")]
 public static void Init(UIV_Dialogue self){self.m_maxBubbleWidth=200f;self.m_timeToResize=.3f;self.m_useTypeWriterEffect=true;}
 [Restores("Core.UI.Menus.Dialogue.UIV_Dialogue",".cctor",IsStatic=true)]
 public static void StaticInit(){UIV_Dialogue.s_sizeRegex=new Regex(@"<size=(\d{1,2})%>(.*?)<size=100%>");UIV_Dialogue.s_sizeReplace="<i>$2</i>";}
 [Restores("Core.UI.Menus.Dialogue.UIV_Dialogue","StripIfRequired")]
 public static string Strip(UIV_Dialogue self,string text)=>SteamDeck()?UIV_Dialogue.s_sizeRegex.Replace(text,UIV_Dialogue.s_sizeReplace):text;
 [Restores("Core.UI.Typewriter","PreAnimate")]
 public static AnimableText Pre(Typewriter self)=>self.GetAnimableText(self._targetTextMesh.text);
 [Restores("Core.UI.Typewriter","GetAnimableText")]
 public static AnimableText Parse(Typewriter self,string text){if(text==string.Empty)return new AnimableText();var tokens=self._tokenizer.Tokenize(text);self._parser.Parse(tokens);return self._parser.GetParsedText();}
 [Restores("Core.UI.Menus.Dialogue.UIV_Dialogue","SetText")]
 public static void Text(UIV_Dialogue self,string text){self.m_text.text=self.StripIfRequired(text);self.m_text.gameObject.SetActive(false);self.m_oldSize=self.m_preferredValues;if(self.m_useTypeWriterEffect){self.m_animatableText=self.m_typeWriterEffect.PreAnimate();self.m_preferredValues=self.m_text.GetPreferredValues(self.m_animatableText.GetRichText(),self.m_maxBubbleWidth,MeasureHeight);}else self.m_preferredValues=self.m_text.GetPreferredValues(self.m_maxBubbleWidth,MeasureHeight);self.m_preferredValues+=new Vector2(self.m_textPadding*2,self.m_textPadding*2);self.m_preferredValues.x=Mathf.Clamp(self.m_preferredValues.x,40,self.m_maxBubbleWidth+self.m_textPadding*2);self.m_resizeTime=0;self.m_sizeSet=false;if(self.m_appearSound)AudioManager.Instance.PlaySoundGlobal(self.m_appearSound,false,false);}
 [Restores("Core.UI.Menus.Dialogue.UIV_Dialogue","BeginDialogue")]
 public static bool Begin(UIV_Dialogue self,LocalizedString[] strings){self.m_currentDialogueIndex=0;self.m_currentDialogue=strings;if(self.m_currentDialogue.Length==0)return false;var line=self.m_currentDialogue[self.m_currentDialogueIndex];self.SetText(line.GetTranslation());return true;}
 [Restores("Core.UI.Menus.Dialogue.UIV_Dialogue","NextLine")]
 public static bool Next(UIV_Dialogue self){self.m_currentDialogueIndex++;if(self.m_currentDialogueIndex>=self.m_currentDialogue.Length)return false;var line=self.m_currentDialogue[self.m_currentDialogueIndex];self.SetText(line.GetTranslation());return true;}
 [Restores("Core.UI.Menus.Dialogue.UIV_Dialogue","UpdateText")]
 public static void Update(UIV_Dialogue self){var line=self.m_currentDialogue[self.m_currentDialogueIndex];self.SetText(line.GetTranslation());}
 [Restores("Core.UI.Menus.Dialogue.UIV_Dialogue","SetSpeaker")]
 public static void Speaker(UIV_Dialogue self,LocalizedString speaker)=>self.m_speakerName.Set(speaker);
 [Restores("Core.UI.Menus.Dialogue.UIV_Dialogue","DoLateUpdateInternal")]
 public static void Late(UIV_Dialogue self,float delta){if(self.m_mode==UIV_Dialogue.EMode.WorldAttach){self.TryGetVisualToScreenPoint(self.m_worldAttach,out var point);self.transform.position=new Vector3(point.x,point.y,0);}self.m_resizeTime+=delta;if(!(self.m_timeToResize>self.m_resizeTime)){if(!self.m_sizeSet){self.m_speechBubbleContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,self.m_preferredValues.x);self.m_speechBubbleContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,self.m_preferredValues.y);self.m_text.gameObject.SetActive(true);self.m_sizeSet=true;if(self.m_useTypeWriterEffect&&self.m_animatableText!=null)self.m_typeWriterEffect.Animate(self.m_animatableText);}return;}var amount=self.m_resizeTime/self.m_timeToResize;self.m_speechBubbleContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,Mathf.Lerp(self.m_oldSize.x,self.m_preferredValues.x,amount));self.m_speechBubbleContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Mathf.Lerp(self.m_oldSize.y,self.m_preferredValues.y,amount));}
}}
