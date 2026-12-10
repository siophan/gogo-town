using Core.Player;
using Core.Utils;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapCoopColourCodex {
  // Native 0x180913EE0: signed index comparison then array access. Negative ids throw;
  // only high indices use independent seeded random color. Null authored arrays throw.
  [Restores("Core.Player.PlayerManager","GetCoopColor")]
  public static Color Colour(PlayerManager self,int a_playerId){
   int index=unchecked(a_playerId-1);var colours=self.m_playerColourData.Colours;
   return index<colours.Length?colours[index].BaseColour:ColourUtils.GetRandomColour(index,0f,1f);
  }
 }
}
