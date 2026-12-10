using Core.Cinematics;
namespace GGT.Recovery.States {public static class RestoredCinematicEventBaseCodex {
 [Restores("Core.Cinematics.CinematicEventBase`2","GetEvent")]
 public static ICinematicEvent Get<S,I>(CinematicEventBase<S,I> self,CinematicController controller) where S:CinematicEventBase<S,I>,ICinematicEventSource where I:CinematicEventBase<S,I>._Instance,new(){var instance=new I();instance.Source=(S)self;return instance;}
 [Restores("Core.Cinematics.CinematicEventBase`2/_Instance","get_WaitUntilEventEnded")]
 public static bool Wait<S,I>(CinematicEventBase<S,I>._Instance self) where S:CinematicEventBase<S,I>,ICinematicEventSource where I:CinematicEventBase<S,I>._Instance,new(){return CinematicEventBase<S,I>._Instance.__f_m_waitUntilEnded(self);}
 [Restores("Core.Cinematics.CinematicEventBase`2/_Instance","get_IsDelayWaiting")]
 public static bool Delayed<S,I>(CinematicEventBase<S,I>._Instance self) where S:CinematicEventBase<S,I>,ICinematicEventSource where I:CinematicEventBase<S,I>._Instance,new(){return CinematicEventBase<S,I>._Instance.__f_m_triggerDelay(self)>0;}
 [Restores("Core.Cinematics.CinematicEventBase`2/_Instance","TriggerEvent")]
 public static bool Trigger<S,I>(CinematicEventBase<S,I>._Instance self,CinematicController controller,bool wait,float delay) where S:CinematicEventBase<S,I>,ICinematicEventSource where I:CinematicEventBase<S,I>._Instance,new(){CinematicEventBase<S,I>._Instance.__f_m_controller(self)=controller;CinematicEventBase<S,I>._Instance.__f_m_triggerDelay(self)=delay;CinematicEventBase<S,I>._Instance.__f_m_waitUntilEnded(self)=wait;if(delay>0)return false;return self.InternalTriggerEvent();}
 [Restores("Core.Cinematics.CinematicEventBase`2/_Instance","Tick")]
 public static bool Tick<S,I>(CinematicEventBase<S,I>._Instance self,float delta) where S:CinematicEventBase<S,I>,ICinematicEventSource where I:CinematicEventBase<S,I>._Instance,new(){ref float delay=ref CinematicEventBase<S,I>._Instance.__f_m_triggerDelay(self);if(delay>0){delay-=delta;if(!(delay>0))self.InternalTriggerEvent();return false;}return self.TickInternal(delta);}
}}
