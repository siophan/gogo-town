using System.Collections.Generic;using Core.Actors;using Core.Cameras;using Core.Cameras.Solvers;
namespace GGT.Recovery.States {public static class RestoredGroupCameraContainersCodex {
 [Restores("Core.Cameras.Solvers.LookAtGroupSolverPreferences/Solver","get_Height")]
 public static float Height(LookAtGroupSolverPreferences.Solver self)=>CameraSolver<LookAtGroupSolverPreferences>.__bf_Preferences(self).Height.Min;
 [Restores("Core.Cameras.Solvers.LookAtGroupSolverPreferences/Solver","get_Distance")]
 public static float Distance(LookAtGroupSolverPreferences.Solver self)=>CameraSolver<LookAtGroupSolverPreferences>.__bf_Preferences(self).Distance.Min;
 [Restores("Core.Cameras.Solvers.LookAtGroupSolverPreferences/Solver","GetActiveListenerType")]
 public static CameraPreferences.AudioListenerType Listener(LookAtGroupSolverPreferences.Solver self)=>CameraSolver<LookAtGroupSolverPreferences>.__bf_Preferences(self).audioListenerType;
 [Restores("Core.Cameras.Solvers.LookAtGroupSolverPreferences/Solver","AddTarget")]
 public static void Add(LookAtGroupSolverPreferences.Solver self,int id){if(!LookAtGroupSolverPreferences.Solver.__f_m_targets(self).Contains(id))LookAtGroupSolverPreferences.Solver.__f_m_targets(self).Add(id);}
 [Restores("Core.Cameras.Solvers.LookAtGroupSolverPreferences/Solver","AddTargets")]
 public static void AddMany(LookAtGroupSolverPreferences.Solver self,List<Actor> players){foreach(var actor in players)self.AddTarget(Actor.__f_m_id(actor));}
 [Restores("Core.Cameras.Solvers.LookAtGroupSolverPreferences/Solver","RemoveTarget")]
 public static void Remove(LookAtGroupSolverPreferences.Solver self,int id){LookAtGroupSolverPreferences.Solver.__f_m_targets(self).Remove(id);}
 [Restores("Core.Cameras.Solvers.LookAtGroupSolverPreferences/Solver","CopyInternal")]
 public static void Copy(LookAtGroupSolverPreferences.Solver self,CameraSolver source){if(source is LookAtCameraSolver look)LookAtGroupSolverPreferences.Solver.__f_m_prevTargetPos(self)=LookAtCameraSolver.__f_m_prevTargetPos(look);}
}}
