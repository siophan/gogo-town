using UnityEngine;using Core.UI.Components;using Core.Input.Wrapper;
namespace GGT.Recovery.States {public static class RestoredUIScrollRoutingCodex {
 const string T="Core.UI.Components.UIC_ScrollToSelection";
 [Restores(T,"TryScroll")]
 public static void TryScroll(UIC_ScrollToSelection self,GameObject a_target,bool a_snap,bool a_scrollToTop){
  if(!a_target||!a_target.transform.IsChildOf(self.m_childContainer)){self.m_currentTarget=null;return;}
  if(self.m_justBecameActive){self.m_currentTarget=a_target.transform as RectTransform;self.m_pendingScroll=true;self.m_pendingScrollWaitTime=2;return;}
  // Native entry always passes false here: its a_scrollToTop parameter is unused.
  self.ScrollToItem(a_target,a_snap,false);
 }
 [Restores(T,"HandleOnSelectionChanged")]
 public static void SelectionChanged(UIC_ScrollToSelection self,ELocalPlayerId a_playerId,GameObject a_from,GameObject a_to){if(self.OwnerPlayerId==a_playerId)self.TryScroll(a_to,false,false);}
}}
