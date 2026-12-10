using System.Collections.Generic;using Core.Cinematics;using SE=Core.Cinematics.CinematicSequence.SequenceEvent;using SB=Core.Cinematics.CinematicSequence.SequenceBeat;
namespace GGT.Recovery.States {public static class RestoredCinematicSequenceContainersCodex {
 [Restores("Core.Cinematics.CinematicSequence/SequenceEvent",".ctor")]
 public static void EventInit(SE self){SE.__f_m_waitUntilEnded(self)=true;}
 [Restores("Core.Cinematics.CinematicSequence/SequenceEvent","Trigger")]
 public static bool Trigger(SE self,CinematicController controller){var source=SE.__f_m_event(self);SE.__f_m_activeEvent(self)=source?source.GetEvent(controller):null;var active=SE.__f_m_activeEvent(self);return active==null||active.TriggerEvent(controller,SE.__f_m_waitUntilEnded(self),SE.__f_m_triggerDelay(self));}
 [Restores("Core.Cinematics.CinematicSequence/SequenceEvent","Tick")]
 public static bool EventTick(SE self,float delta){var active=SE.__f_m_activeEvent(self);return active==null||active.Tick(delta);}
 [Restores("Core.Cinematics.CinematicSequence/SequenceEvent","OnEventComplete")]
 public static void Complete(SE self){var active=SE.__f_m_activeEvent(self);if(active!=null)active.OnEventComplete();}
 [Restores("Core.Cinematics.CinematicSequence/SequenceEvent","ToString")]
 public static string Describe(SE self){var source=SE.__f_m_event(self);return source?source.ToString():"<NULL EVENT>";}
 [Restores("Core.Cinematics.CinematicSequence/SequenceBeat",".ctor")]
 public static void BeatInit(SB self){SB.__f_activeEvents(self)=new List<SE>();}
 [Restores("Core.Cinematics.CinematicSequence/SequenceBeat","Begin")]
 public static void Begin(SB self,CinematicController controller){var events=self.m_events;foreach(var item in events)if(!item.Trigger(controller))SB.__f_activeEvents(self).Add(item);}
 [Restores("Core.Cinematics.CinematicSequence/SequenceBeat","Tick")]
 public static void BeatTick(SB self,float delta){for(int i=SB.__f_activeEvents(self).Count-1;i>=0;i--){if(!SB.__f_activeEvents(self)[i].Tick(delta))continue;SB.__f_activeEvents(self)[i].OnEventComplete();SB.__f_activeEvents(self).Remove(SB.__f_activeEvents(self)[i]);}}
 [Restores("Core.Cinematics.CinematicSequence/SequenceBeat","IsWaiting")]
 public static bool Waiting(SB self)=>SB.__f_activeEvents(self).Count>0;
}}
