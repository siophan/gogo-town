using Core.Cameras.Solvers;
namespace GGT.Recovery.States {public static class RestoredFreeCameraInputLifecycleCodex {
 [Restores("Core.Cameras.Solvers.FreeCameraSolver","OnActivateInternal")]
 public static void Enable(FreeCameraSolver self){CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self).MoveAction.Enable();CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self).LookAction.Enable();CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self).HeightAction.Enable();CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self).FastSpeedAction.Enable();}
 [Restores("Core.Cameras.Solvers.FreeCameraSolver","OnDeactivateInternal")]
 public static void Disable(FreeCameraSolver self){CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self).MoveAction.Disable();CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self).LookAction.Disable();CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self).HeightAction.Disable();CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self).FastSpeedAction.Disable();}
}}
