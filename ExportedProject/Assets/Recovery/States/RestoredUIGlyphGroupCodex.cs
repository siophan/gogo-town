using System;
using System.Collections.Generic;
using Core.Actors.InputActions;
using Core.Input;
using Core.Input.Modules;
using Core.Input.Wrapper;
using Core.UI;
using Core.UI.Visuals.Prompts;
using UnityEngine;
using UnityEngine.InputSystem;
namespace GGT.Recovery.States {
 public static class RestoredUIGlyphGroupCodex {
  const string T="Core.UI.Visuals.Prompts.UIV_GlyphGroup";
  [Restores(T,".ctor")] public static void Ctor(UIV_GlyphGroup self){self.m_activePrompts=new List<UIV_Glyph>();}
  [Restores(T,"RegisterEventsInternal")] public static void Register(UIV_GlyphGroup self){InputManager.Instance.OnGlyphChange.AddListener(self.EVENT_OnGlyphChange);}
  [Restores(T,"DeregisterEventsInternal")] public static void Deregister(UIV_GlyphGroup self){InputManager.Instance.OnGlyphChange.RemoveListener(self.EVENT_OnGlyphChange);}
  [Restores(T,"EVENT_OnGlyphChange")] public static void GlyphChanged(UIV_GlyphGroup self,ELocalPlayerId owner){if(self.m_mode==0)return;if(owner!=self.OwnerPlayerId&&(int)self.OwnerPlayerId!=-1)return;if((int)self.m_mode==1)self.Set(self.m_controlType,self.m_action);else if((int)self.m_mode==2)self.Set(self.m_controlType,self.m_action,self.m_bindIndex);}
  [Restores(T,"PrepareSet")] public static void Prepare(UIV_GlyphGroup self,InputManager.EControlType type,InputAction action,out string group,out InputGlyphDef def){self.m_activeContainer.gameObject.SetActive(true);self.m_inactiveContainer.SetActive(false);self.m_parent.ReturnAllChildren(self.m_promptPrefab,ref self.m_activePrompts);self.m_controlType=type;self.m_action=action;switch((int)type){case 1:group="Keyboard&Mouse";break;case 2:group="Gamepad";break;default:throw new ArgumentOutOfRangeException("a_controlType",type,null);}switch((int)type){case 1:def=self.OwnerPlayer.m_glyphModule.GetMKBDef();break;case 2:def=self.OwnerPlayer.m_glyphModule.GetLastControllerDef();break;default:throw new ArgumentOutOfRangeException();}}
  [Restores(T,"Set")] public static void Action(UIV_GlyphGroup self,InputManager.EControlType type,InputAction action){self.m_mode=(UIV_GlyphGroup.EMode)1;self.PrepareSet(type,action,out string group,out InputGlyphDef def);foreach(var binding in action.bindings){if(!binding.groups.Contains(group)||!InputGlyphModule.HasGlyph(def,type,binding))continue;var glyph=self.m_parent.CreatePooledChild(self.m_promptPrefab,(Transform)self.m_activeContainer);glyph.Set(type,action,binding);self.m_activePrompts.Add(glyph);}UILayoutHelper.AlignHorizontally(self.m_activeContainer,5,0,true,false);}
  [Restores(T,"Set")] public static void Index(UIV_GlyphGroup self,InputManager.EControlType type,InputAction action,int index){if(!InputActionBindingReference.TryGetBinding(action,index,out InputBinding binding)){self.Clear();return;}self.m_mode=(UIV_GlyphGroup.EMode)2;self.m_bindIndex=index;self.PrepareSet(type,action,out string group,out InputGlyphDef def);if(InputGlyphModule.HasGlyph(def,type,binding)){var glyph=self.m_parent.CreatePooledChild(self.m_promptPrefab,(Transform)self.m_activeContainer);glyph.Set(type,action,binding);self.m_activePrompts.Add(glyph);}UILayoutHelper.AlignHorizontally(self.m_activeContainer,5,0,true,false);}
  [Restores(T,"Clear")] public static void Clear(UIV_GlyphGroup self){self.m_mode=0;self.m_parent.ReturnAllChildren(self.m_promptPrefab,ref self.m_activePrompts);self.m_activeContainer.gameObject.SetActive(false);self.m_inactiveContainer.SetActive(true);}
 }
 public static class RestoredInputBindingIndexCodex {
  [Restores("Core.Actors.InputActions.InputActionBindingReference","TryGetBinding")]
  public static bool TryGetBinding(InputAction action,int index,out InputBinding binding){binding=default;if(index<0)return false;var bindings=action.bindings;if(index>=bindings.Count){Debug.LogException(new ArgumentOutOfRangeException("bindings",string.Format("Binding index {0} is out of range for action '{1}' with {2} bindings",index,action,bindings.Count)));return false;}if(bindings[index].isComposite){Debug.LogException(new InvalidOperationException(string.Format("Cannot perform rebinding on composite binding '{0}' of '{1}'",bindings[index],action)));return false;}binding=bindings[index];return true;}
 }
}
