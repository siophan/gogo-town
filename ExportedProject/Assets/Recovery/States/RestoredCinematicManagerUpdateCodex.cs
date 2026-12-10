using Core.Managers.Common;
namespace GGT.Recovery.States { public static class RestoredCinematicManagerUpdateCodex {
 [Restores("Core.Managers.Common.CinematicManager","DoUpdate")]
 public static void Update(CinematicManager self,float delta){GGT.Recovery.Common.RestoredGameLoop.DoUpdate(self,delta);if(self.m_activeCinematic!=null){self.m_activeCinematic.TickSequence(delta);return;}if(self.CinematicState.TryProcess())return;if(self.CanPlayCinematic)self.ActivateNextCinematic(true);}
}}
