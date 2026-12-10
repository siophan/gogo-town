using System;using UnityEngine;using Core.UI.Style;
namespace GGT.Recovery.States {public static class RestoredUIStyleValuesCodex {
 [Restores("Core.UI.Style.UIStyleDef","GetColour")]public static Color Colour(UIStyleDef self,string a_name){foreach(var p in self.Colours)if(p.Name==a_name)return p.Value;return Color.white;}
 [Restores("Core.UI.Style.UIStyleDef","GetColour")]public static Color ColourRef(UIStyleDef self,UIStyleProperty<Color>.Ref a_ref){foreach(var p in self.Colours)if(p.Name==a_ref.Name)return p.Value;return Color.white;}
 [Restores("Core.UI.Style.UIStyleDef","GetFloat")]public static float Float(UIStyleDef self,string a_name,float a_default){foreach(var p in self.Floats)if(p.Name==a_name)return p.Value;return a_default;}
 [Restores("Core.UI.Style.UIStyleDef","TryGetFloat")]public static float FloatRef(UIStyleDef self,UIStyleProperty<float>.Ref a_ref,float a_default){foreach(var p in self.Floats)if(p.Name==a_ref.Name)return p.Value;return a_default;}
 [Restores("Core.UI.Style.UIStyleProperty`1","get_ValueType")]public static Type ValueType<T>(UIStyleProperty<T> self)=>typeof(T);
 [Restores("Core.UI.Style.UIStyleManager","get_PositiveColour")]public static Color Positive(UIStyleManager self)=>self.m_positiveColour.GetOrElse(Color.green);
 [Restores("Core.UI.Style.UIStyleManager","get_NegativeColour")]public static Color Negative(UIStyleManager self)=>self.m_negativeColour.GetOrElse(Color.red);
}}
