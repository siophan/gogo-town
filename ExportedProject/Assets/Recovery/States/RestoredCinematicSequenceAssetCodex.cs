using System.Collections.Generic;using Core.Cinematics;
namespace GGT.Recovery.States {public static class RestoredCinematicSequenceAssetCodex {
 [Restores("Core.Cinematics.CinematicSequenceSO/Instance","Begin")]
 public static void Begin(CinematicSequenceSO.Instance self,CinematicController controller){CinematicSequenceSO.Instance.__f_m_events(self)=new List<ICinematicEvent>();foreach(var item in self.Source.m_events){if(item.Event==null)continue;var ev=item.Event.GetEvent(controller);if(ev!=null&&!ev.TriggerEvent(controller,item.WaitUntilEnded,item.TriggerDelay))CinematicSequenceSO.Instance.__f_m_events(self).Add(ev);}}
 [Restores("Core.Cinematics.CinematicSequenceSO/Instance","Tick")]
 public static void Tick(CinematicSequenceSO.Instance self,float delta){for(int i=CinematicSequenceSO.Instance.__f_m_events(self).Count-1;i>=0;i--){var ev=CinematicSequenceSO.Instance.__f_m_events(self)[i];if(ev.Tick(delta)){ev.OnEventComplete();CinematicSequenceSO.Instance.__f_m_events(self).RemoveAt(i);}}}
 [Restores("Core.Cinematics.CinematicSequenceSO/Instance","get_IsWaiting")]
 public static bool Waiting(CinematicSequenceSO.Instance self)=>CinematicSequenceSO.Instance.__f_m_events(self).Count>0;
}}
