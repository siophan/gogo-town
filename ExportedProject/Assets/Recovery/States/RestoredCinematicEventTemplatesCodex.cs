using System;using Core.Cinematics;
namespace GGT.Recovery.States {public static class RestoredCinematicEventTemplatesCodex {
 [Restores("Core.Cinematics.DynamicCinematicEvent`2","GetEvent")]
 public static ICinematicEvent DynamicGet<E,I>(DynamicCinematicEvent<E,I> self,CinematicController controller) where E:CinematicEventBase<E,I> where I:CinematicEventBase<E,I>._Instance,new()=>self.GetEventInternal(controller);
 [Restores("Core.Cinematics.DynamicCinematicEvent`2","InternalTriggerEvent")]
 public static bool DynamicInternalTriggerEvent<E,I>(DynamicCinematicEvent<E,I> self) where E:CinematicEventBase<E,I> where I:CinematicEventBase<E,I>._Instance,new(){throw new Exception("Shouldn't be called on the Event, should be called on m_event");}
 [Restores("Core.Cinematics.DynamicCinematicEvent`2","Tick")]
 public static bool DynamicTick<E,I>(DynamicCinematicEvent<E,I> self,float delta) where E:CinematicEventBase<E,I> where I:CinematicEventBase<E,I>._Instance,new(){throw new Exception("Shouldn't be called on the Event, should be called on m_event");}
 [Restores("Core.Cinematics.CinematicEvent`2","GetEvent")]
 public static ICinematicEvent StaticGet<E,I>(CinematicEvent<E,I> self,CinematicController controller) where E:CinematicEventBase<E,I> where I:CinematicEventBase<E,I>._Instance,new()=>self.m_event.GetEvent(controller);
 [Restores("Core.Cinematics.CinematicEvent`2","InternalTriggerEvent")]
 public static bool StaticInternalTriggerEvent<E,I>(CinematicEvent<E,I> self) where E:CinematicEventBase<E,I> where I:CinematicEventBase<E,I>._Instance,new(){throw new Exception("Shouldn't be called on the Event, should be called on m_event");}
 [Restores("Core.Cinematics.CinematicEvent`2","Tick")]
 public static bool StaticTick<E,I>(CinematicEvent<E,I> self,float delta) where E:CinematicEventBase<E,I> where I:CinematicEventBase<E,I>._Instance,new(){throw new Exception("Shouldn't be called on the Event, should be called on m_event");}
}}
