using UnityEngine;using Core.UI.Style.Components;
namespace GGT.Recovery.States {public static class RestoredUIStyleComponentsCodex {
 [Restores("Core.UI.Style.Components.UIStyleComponent","CreateInternal")]public static void Create(UIStyleComponent self)=>self.ApplyStyle();
 [Restores("Core.UI.Style.Components.UIStyleComponent","Update")]public static void Update(UIStyleComponent self){if(!Application.isPlaying)self.ApplyStyle();}
 [Restores("Core.UI.Style.Components.UIStyleComponent`1","get_Target")]public static T Target<T>(UIStyleComponent<T> self)where T:MonoBehaviour=>self.GetComponent<T>();
 [Restores("Core.UI.Style.Components.UIStyle_ImageColour","ApplyStyle")]public static void Image(UIStyle_ImageColour self){Color colour;if(self.m_colour.TryGetValue(out colour)){if(self.m_applyLocalModifier)colour*=self.m_localColMultiply;self.Target.color=colour;}}
 [Restores("Core.UI.Style.Components.UIStyle_LabelColour","ApplyStyle")]public static void Label(UIStyle_LabelColour self){Color colour;if(self.m_colour.TryGetValue(out colour)){if(self.m_applyLocalModifier)colour*=self.m_localColMultiply;self.Target.color=colour;}}
 [Restores("Core.UI.Style.Components.UIStyle_ImageColour",".ctor")]public static void ImageCtor(UIStyle_ImageColour self){self.m_localColMultiply=Color.white;self.m_activateOnEnable=true;self.m_deactivateOnDisable=true;}
 [Restores("Core.UI.Style.Components.UIStyle_LabelColour",".ctor")]public static void LabelCtor(UIStyle_LabelColour self){self.m_localColMultiply=Color.white;self.m_activateOnEnable=true;self.m_deactivateOnDisable=true;}
}}
