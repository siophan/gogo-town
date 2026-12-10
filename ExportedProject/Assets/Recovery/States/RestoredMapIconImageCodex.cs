using Core.UI.Map;using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapIconImageCodex {
  [Restores("Core.UI.Map.UIV_Map","RefreshIconImage")]
  public static void Refresh(UIV_Map self){
   if(!self.m_iconImage){Debug.LogError("UIV_Map: m_iconImage is not assigned! Wire it in the prefab.");return;}
   if(self.m_iconRenderer==null)return;
   var texture=self.m_iconRenderer.Texture;
   if(texture){self.m_iconImage.texture=texture;self.m_iconImage.gameObject.SetActive(self.m_hasSignal);}
  }
 }
}
