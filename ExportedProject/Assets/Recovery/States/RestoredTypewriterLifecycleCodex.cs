using System;using System.Collections.Generic;using Core.UI;using Core.UI.Anims;using Core.UI.Notifiables;using Core.UI.Parsing;using Core.UI.Tokens;using TMPro;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredTypewriterLifecycleCodex {
 const string T="Core.UI.Typewriter";
 [Restores(T,".ctor")]public static void Init(Typewriter self){self.charRevealTime=.05f;self.defaultCaretDelay=.02f;self._tokenizer=new TextTokenizer();self._parser=new TextParser();self._typingNotifiables=new List<ITypingNotifiable>();}
 [Restores(T,"Start")]public static void Start(Typewriter self){if(!self._targetTextMesh)throw new InvalidOperationException(string.Format("{0} of {1} ({2}) is null. ","_targetTextMesh","Typewriter",self.gameObject)+"Did you forget to set a target?");foreach(var value in self.typingNotifiables)self._typingNotifiables.Add((ITypingNotifiable)value);}
 [Restores(T,"SetTargetTextMesh")]public static void Target(Typewriter self,TMP_Text textMesh){self.Stop();if(ReferenceEquals(textMesh,null))throw new ArgumentNullException("textMesh");self._targetTextMesh=textMesh;}
 [Restores(T,"Stop")]public static void Stop(Typewriter self){if(self._animationCoroutine!=null){self.StopCoroutine(self._animationCoroutine);self._animationCoroutine=null;}}
 [Restores(T,"get_IsCaretAtEnd")]public static bool AtEnd(Typewriter self)=>self._targetTextMesh&&self._targetTextMesh.textInfo!=null&&self._caretIndex>=self._targetTextMesh.textInfo.characterCount;
 [Restores(T,"SkipToEnd")]public static void Skip(Typewriter self)=>self._skipToEnd=true;
 [Restores(T,"ApplyCaretEffectsForCurrentIndex")]public static void Caret(Typewriter self,IDictionary<int,CaretEffect> effects){if(effects.TryGetValue(self._caretIndex,out var value)){self._lastCaretMoveTime=Time.unscaledTime+value.Delay;self._caretDelay=self.defaultCaretDelay/value.Speed;}}
 [Restores(T,"ShouldMoveCaret")]public static bool ShouldMove(Typewriter self)=>Time.unscaledTime>self._caretDelay+self._lastCaretMoveTime;
 [Restores(T,"OnTypingBegin")]public static void Begin(Typewriter self){foreach(var item in self._typingNotifiables)try{item.OnTypingBegin();}catch(Exception error){Debug.LogException(error);}}
 [Restores(T,"OnCaretMove")]public static void Move(Typewriter self){foreach(var item in self._typingNotifiables)try{item.OnCaretMove();}catch(Exception error){Debug.LogException(error);}}
 [Restores(T,"OnTypingEnd")]public static void End(Typewriter self){foreach(var item in self._typingNotifiables)try{item.OnTypingEnd();}catch(Exception error){Debug.LogException(error);}}
}}
