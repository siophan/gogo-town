using Core.Actors.Modules;using Core.Cameras;using Core.Cameras.Solvers;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredGroupCameraTargetTickCodex {
 [Restores("Core.Cameras.Solvers.LookAtGroupSolverPreferences/Solver","GetTargetPosition")]
 public static Vector3 Target(LookAtGroupSolverPreferences.Solver self){if(LookAtGroupSolverPreferences.Solver.__f_m_targets(self).Count==0)return Vector3.zero;var sum=Vector3.zero;int count=0;for(int i=0;i<LookAtGroupSolverPreferences.Solver.__f_m_targets(self).Count;i++){if(PositionModule.Component.Components.TryGet(LookAtGroupSolverPreferences.Solver.__f_m_targets(self)[i],out var position)){sum+=position.UnityWorldPosition;count++;}}return sum/count;}
 [Restores("Core.Cameras.Solvers.LookAtGroupSolverPreferences/Solver","Tick")]
 public static void Tick(LookAtGroupSolverPreferences.Solver self,float delta){var target=self.GetTargetPosition();var direction=Quaternion.Euler(Vector3.zero)*Vector3.back;var pos=target-direction*self.Distance;pos-=Vector3.up*self.Height;var rotation=Quaternion.LookRotation(target-pos,Vector3.up);var prefs=CameraSolver<LookAtGroupSolverPreferences>.__bf_Preferences(self);pos+=prefs.Offset;CameraSolver.__bf_Position(self)=pos;CameraSolver.__bf_Rotation(self)=rotation;LookAtGroupSolverPreferences.Solver.__f_m_prevTargetPos(self)=target;CameraSolver.__bf_FoV(self)=prefs.FOV.Min;}
}}
