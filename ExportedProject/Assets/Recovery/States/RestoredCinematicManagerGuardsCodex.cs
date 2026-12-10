using System;using Core.Actors.Modules;using Core.Cinematics;using Core.Localization;using Core.Managers.Common;using Core.Player;using Core.States;
namespace GGT.Recovery.States {public static class RestoredCinematicManagerGuardsCodex {
 [Restores("Core.Managers.Common.CinematicManager","get_CanPlayCinematic")]
 public static bool Can(CinematicManager self){var state=GameManager.Instance.StateMachine.CurrentState;if(state==null)return false;if(state is GameState_Run){if(!ActionMapModule.Component.Components.TryGet(PlayerManager.Instance.LocalPrimaryPlayer.Id,out var component))return false;var map=ActionMapModule.Component.__f_m_activeActionMapInfo(ref component).Map;if(!map||!map.AllowCinematic||component.Activated)return false;}return (state is GameState_Run||state is GameState_Cinematic)&&self.m_queuedCinematics.Count>0&&self.m_activeCinematic==null;}
 [Restores("Core.Managers.Common.CinematicManager","AssignController")]
 public static void Assign(CinematicManager self,ICinematicController controller){if(self.m_activeCinematic!=null)throw new Exception("Unable to assign controller, we already have an active cinematic");self.m_activeCinematic=controller;}
 [Restores("Core.Managers.Common.CinematicManager","GetNextStrings")]
 public static LocalizedString[] Strings(CinematicManager self){if(self.m_activeCinematic==null)throw new Exception("No queued dialogue!");var dialogue=self.m_activeCinematic.ActiveSequence as DialogueCinematic.Sequence;if(dialogue==null)throw new Exception("Active cinematic is not a dialogue sequence!");return DialogueCinematic.Sequence.__f_m_strings(dialogue);}
}}
