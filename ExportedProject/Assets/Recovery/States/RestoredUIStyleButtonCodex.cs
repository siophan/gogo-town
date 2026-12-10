using UnityEngine.UI;using Core.UI.Style;using Core.UI.Style.Components;using Core.UI.Selectables;using Core.UI.Visuals.Buttons;
namespace GGT.Recovery.States {public static class RestoredUIStyleButtonCodex {
 [Restores("Core.UI.Style.UIStyleProperty_Button/Style","get_Colours_Immediate")]public static ColorBlock Immediate(ref UIStyleProperty_Button.Style self){var value=self.Colours;value.fadeDuration=0;return value;}
 [Restores("Core.UI.Style.Components.UIStyle_Button","ApplyStyle")]public static void Apply(UIStyle_Button self){UIStyleProperty_Button.Style value;if(self.m_style.TryGetValue(out value))self.Target.colors=value.Colours;}
 [Restores("Core.UI.Style.Components.UIStyle_Button","Apply")]public static void Label(UIStyleProperty<UIStyleProperty_Button.Style>.Ref a_style,UIV_LabelButton a_confirmButton){UIStyleProperty_Button.Style value;if(a_style.TryGetValue(out value))a_confirmButton.Button.colors=value.Colours;}
 [Restores("Core.UI.Style.Components.UIStyle_Button","Apply")]public static void Button(UIStyleProperty<UIStyleProperty_Button.Style>.Ref a_style,UIS_Button a_confirmButton){UIStyleProperty_Button.Style value;if(a_style.TryGetValue(out value))a_confirmButton.colors=value.Colours;}
}}
