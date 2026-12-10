using Core.Cameras.Solvers;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredCameraClearColorsCodex {
 [Restores("Core.Cameras.Solvers.FreeCameraSolver", "GetCameraClearColor")]
 public static Color Free(FreeCameraSolver self)=>CameraSolver<FreeCameraSolverPreferences>.__bf_Preferences(self).cameraClearColor;
 [Restores("Core.Cameras.Solvers.CineCameraSolver", "GetCameraClearColor")]
 public static Color Cine(CineCameraSolver self)=>CameraSolver<CineCameraPreferences>.__bf_Preferences(self).cameraClearColor;
 [Restores("Core.Cameras.Solvers.LookAtGroupSolverPreferences/Solver", "GetCameraClearColor")]
 public static Color Group(LookAtGroupSolverPreferences.Solver self)=>CameraSolver<LookAtGroupSolverPreferences>.__bf_Preferences(self).cameraClearColor;
 [Restores("Core.Cameras.Solvers.FixedPositionCamera/Solver", "GetCameraClearColor")]
 public static Color Fixed(FixedPositionCamera.Solver self)=>CameraSolver<FixedPositionCamera>.__bf_Preferences(self).cameraClearColor;
}}
