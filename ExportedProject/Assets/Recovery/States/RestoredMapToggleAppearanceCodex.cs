using Core.UI.Visuals.Buttons;using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapToggleAppearanceCodex {
  [Restores("Core.UI.Visuals.Buttons.UIV_ToggleButton","SetToggleSprite")]
  public static void Sprite(UIV_ToggleButton self,Sprite a_sprite){if(a_sprite){self.m_defaultToggleSprite.gameObject.SetActive(false);self.m_customToggleSprite.gameObject.SetActive(true);self.m_customToggleSprite.sprite=a_sprite;}else{self.m_defaultToggleSprite.gameObject.SetActive(true);self.m_customToggleSprite.gameObject.SetActive(false);}}
  [Restores("Core.UI.Visuals.Buttons.UIV_ToggleButton","SetToggleMaterial")]
  public static void Material(UIV_ToggleButton self,Material a_material){self.m_defaultToggleSprite.material=a_material;self.m_customToggleSprite.material=a_material;}
 }
}
