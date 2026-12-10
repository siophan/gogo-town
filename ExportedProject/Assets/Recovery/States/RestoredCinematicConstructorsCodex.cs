using System.Collections.Generic;using Core.Cinematics;using Core.GFX.Cinematics;using Core.Managers.Common;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredCinematicConstructorsCodex {
 [Restores("Core.Managers.Common.CinematicManager",".ctor")]
 public static void Manager(CinematicManager self){self.m_queuedCinematics=new Queue<CinematicManager.QueuedCinematic>();self.OnCinematicComplete=new Callback<ICinematicSource,bool>();CinematicManager.__bf_CinematicState(self)=new CinematicState();}
 [Restores("Core.GFX.Cinematics.CinematicState",".ctor")]
 public static void State(CinematicState self){CinematicState.__f_m_remotePlayersInCinematics(self)=new HashSet<int>();}
}}
