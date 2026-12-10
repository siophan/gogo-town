using System.Collections.Generic;
using Core.UI.Groups;
using Core.UI.Visuals.Buttons;
using Core.Utils;
using UnityEngine;
namespace GGT.Recovery.States {
public static class RestoredUIToggleGroupCodex {
 const string T="Core.UI.Groups.UI_ToggleGroup";
 [Restores(T,".ctor")] public static void Init(UI_ToggleGroup self) {self.m_buttonList=new List<UIV_ButtonWrapper>();self.OnChanged=new Callback<int>();}
 // Native counts children but repeatedly queries the supplied transform itself.
 [Restores(T,"Set")] public static void SetTransform(UI_ToggleGroup self,RectTransform transform) {self.Clear();for(int i=0;i<transform.childCount;i++){var button=transform.GetComponent<UIV_ButtonWrapper>();if(button)self.m_buttonList.Add(button);}}
 [Restores(T,"Set")] public static void SetList(UI_ToggleGroup self,IEnumerable<UIV_ButtonWrapper> list) {self.Clear();if(list==null)return;self.m_buttonList.AddRange(list);foreach(var b in self.m_buttonList){b.OnSelected.AddListener(self.INPUT_OnSelected);b.OnSubmitted.AddListener(self.INPUT_OnSubmitted);}if(self.m_buttonList.Count==0){self.m_currentIndex=-1;return;}if(self.m_currentIndex<0||self.m_currentIndex>self.m_buttonList.Count-1)self.m_currentIndex=0;var first=self.m_buttonList[0];first.m_toggled=true;first.RefreshToggleState();}
 [Restores(T,"INPUT_OnSubmitted")] public static void Submitted(UI_ToggleGroup self,UIV_ButtonWrapper button) {self.INPUT_OnSelected(button,true);}
 [Restores(T,"INPUT_OnSelected")] public static void Selected(UI_ToggleGroup self,UIV_ButtonWrapper button,bool selected) {if(!selected)return;int index=self.m_buttonList.IndexOf(button);if(index==-1||index==self.m_currentIndex)return;if(self.m_currentIndex>=0&&self.m_currentIndex<=self.m_buttonList.Count-1){var old=self.m_buttonList[self.m_currentIndex];old.m_toggled=false;old.RefreshToggleState();}var current=self.m_buttonList[index];current.m_toggled=true;current.RefreshToggleState();self.m_currentIndex=index;self.OnChanged?.Invoke(index);}
 [Restores(T,"Clear")] public static void Clear(UI_ToggleGroup self) {foreach(var b in self.m_buttonList){b.OnSelected.RemoveListener(self.INPUT_OnSelected);b.OnSubmitted.RemoveListener(self.INPUT_OnSubmitted);}self.m_buttonList.Clear();self.m_currentIndex=-1;}
 [Restores(T,"Select")] public static void Select(UI_ToggleGroup self,int index,bool dispatch) {if(index==self.m_currentIndex)return;if(self.m_currentIndex>=0&&self.m_currentIndex<self.m_buttonList.Count){var old=self.m_buttonList[self.m_currentIndex];old.m_toggled=false;old.RefreshToggleState();}self.m_currentIndex=index;var current=self.m_buttonList[index];current.m_toggled=true;current.RefreshToggleState();if(dispatch)self.OnChanged?.Invoke(self.m_currentIndex);}
}}
