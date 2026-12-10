using Core.UI.Components;
using TMPro;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredUIFitTextCodex {
  const string T="Core.UI.Components.UIC_FitText";
  [Restores(T,"CreateInternal")]
  public static void Create(UIC_FitText self)=>self.Refresh();
  [Restores(T,"OnActivateInternal")]
  public static void Activate(UIC_FitText self,bool a_saveDesiredState)=>self.Refresh();
  [Restores(T,"DoUpdateInternal")]
  public static void Update(UIC_FitText self,float a_deltaTime){if(self.m_refreshNextFrame)self.Refresh();}
  [Restores(T,"HandleOnTextChanged")]
  public static void Changed(UIC_FitText self,Object a_obj){if(a_obj==self.m_text)self.m_refreshNextFrame=true;}
  [Restores(T,"RegisterEventsInternal")]
  public static void Register(UIC_FitText self)=>TMPro_EventManager.TEXT_CHANGED_EVENT.Add(self.HandleOnTextChanged);
  [Restores(T,"DeregisterEventsInternal")]
  public static void Deregister(UIC_FitText self)=>TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(self.HandleOnTextChanged);
  [Restores(T,"Refresh")]
  public static void Refresh(UIC_FitText self){var preferred=self.m_text.GetPreferredValues();self.RectTransform.anchorMin=self.m_text.rectTransform.anchorMin;self.RectTransform.anchorMax=self.m_text.rectTransform.anchorMax;self.RectTransform.pivot=self.m_text.rectTransform.pivot;float width=(self.m_horizontalPadding+self.m_horizontalPadding)+preferred.x;float height=(self.m_verticalPadding+self.m_verticalPadding)+preferred.y;var position=self.m_text.rectTransform.position;self.RectTransform.sizeDelta=new Vector2(width,height);float x=self.RectTransform.pivot.x-.5f;float y=self.RectTransform.pivot.y-.5f;position.x=(x+x)*self.m_horizontalPadding+position.x;position.y=(y+y)*self.m_verticalPadding+position.y;self.RectTransform.position=position;self.m_refreshNextFrame=false;}
 }
}
