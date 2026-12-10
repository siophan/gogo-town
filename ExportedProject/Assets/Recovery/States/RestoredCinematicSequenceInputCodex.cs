using Core.Actors.Modules;using Core.Cinematics;using Core.Player;using Core.UI.Menus.OverlayFX;
namespace GGT.Recovery.States {public static class RestoredCinematicSequenceInputCodex {
 [Restores("Core.Cinematics.CinematicSequence","SetPlayerOverrideActionMap")]
 public static void Set(CinematicSequence self,bool activate){if(self.OverridePlayerActionMap){var component=ActionMapModule.Component.Components.Get(PlayerManager.Instance.LocalPrimaryPlayer.Id);if(activate)component.PushMap(self.OverridePlayerActionMap,-1,true);else component.PopMap(self.OverridePlayerActionMap);ActionMapModule.Component.Components.Commit(component,true);}foreach(var pair in PlayerManager.Instance.m_localPlayers){if(PlayerManager.Instance.HostPlayerWrapper==pair.Value)continue;var overlay=UIMenu_OverlayFX.Instance;if(activate)overlay.m_fadeTransitions.TransitionIn(pair.Value.LocalId);else overlay.m_fadeTransitions.TransitionOut(pair.Value.LocalId);}}
}}
