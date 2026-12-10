using Core.Managers;using Core.Map;using Core.UI.Map;using UnityEngine;
using PlayerDraw=Core.Map.MapManager.PlayerDrawResources;
namespace GGT.Recovery.States {
 public static class RestoredMapPositionCodex {
  [Restores("Core.UI.Map.UIV_Map","SetPosition")]
  public static void SetPosition(UIV_Map self,Vector2 a_pos){self.m_currentPosition=a_pos;self.ClampPosition();}
  [Restores("Core.UI.Map.UIV_Map","Pan")]
  public static void Pan(UIV_Map self,Vector2 a_mapPanValue){var x=a_mapPanValue.x+self.m_currentPosition.x;var y=a_mapPanValue.y+self.m_currentPosition.y;self.m_trackMode=(UIV_Map.ETrackMode)1;self.m_currentPosition=new Vector2(x,y);self.ClampPosition();}
  // Native 0x180778B60 captures singleton before virtual owner callback; both dimensions read before writes.
  [Restores("Core.UI.Map.UIV_Map","ClampPosition")]
  public static void Clamp(UIV_Map self){var manager=SingletonManager<MapManager>.Instance;var id=self.OwnerPlayerId;var resource=manager.GetPlayerDrawResources(id);var h=PlayerDraw.__f_currentHeight(resource);var w=PlayerDraw.__f_currentWidth(resource);self.m_currentPosition.x=Mathf.Clamp(self.m_currentPosition.x,0,w);self.m_currentPosition.y=Mathf.Clamp(self.m_currentPosition.y,0,h);}
 }
}
