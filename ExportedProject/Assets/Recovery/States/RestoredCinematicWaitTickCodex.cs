using Core.Cinematics;
namespace GGT.Recovery.States {public static class RestoredCinematicWaitTickCodex {
 [Restores("Core.Cinematics.CinematicEvent_Wait","Tick")]
 public static bool Tick(CinematicEvent_Wait self,float delta)=>!self.m_isDelayWaiting;
}}
