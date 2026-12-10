using Core.Cinematics;using Core.Cameras.Solvers;using Core.Grids;using Core.Player;using LP=Core.Actors.Modules.PositionModule.Component.LevelPosition;
namespace GGT.Recovery.States {public static class RestoredCinematicSequenceLevelsCodex {
 [Restores("Core.Cinematics.CinematicSequence","IsLevelChangeRequired")]
 public static bool Required(CinematicSequence self,LP position){var grids=GridManager.Instance;var player=PlayerManager.Instance.LocalPrimaryPlayerWrapper;return Grid2D.__f_m_level(grids.GetActiveGrid(player.LocalId)).LevelIndex!=LP.__f_m_level(ref position).LevelIndex;}
 [Restores("Core.Cinematics.CinematicSequence","LevelChangeInProgress")]
 public static bool Progress(CinematicSequence self){var follow=PlayerManager.Instance.LocalPrimaryPlayerWrapper.m_cameraModule.Solver.ActiveSolver as IActorFollowCamera;return follow!=null&&follow.CameraTarget.IsChangingLevel;}
 [Restores("Core.Cinematics.CinematicSequence","ChangeLevel")]
 public static void Change(CinematicSequence self,LP position,bool snap){var follow=PlayerManager.Instance.LocalPrimaryPlayerWrapper.m_cameraModule.Solver.ActiveSolver as IActorFollowCamera;if(follow!=null)follow.SetWorldTarget(position,snap);}
}}
