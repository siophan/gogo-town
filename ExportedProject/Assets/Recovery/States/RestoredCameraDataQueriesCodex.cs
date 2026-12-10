using System;
using Core.Common;
using Core.Cameras.Solvers;
using Core.Level;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredCameraDataQueriesCodex {
  [Restores("Core.Level.LevelData","TryGetCustomCamera")]
  public static bool CustomCamera(LevelData self,out string camera){ref var custom=ref self.m_customBuildCamera;if(!custom.Override){camera=string.Empty;return false;}camera=OverrideValue<string>.__f_m_value(ref custom);return true;}
  [Restores("Core.Cameras.Solvers.LookAtCameraSolver","get_CameraTarget")]
  public static CameraTargetHolder Holder(LookAtCameraSolver self){ref var holder=ref LookAtCameraSolver.__f_m_cameraTarget(self);if(holder==null)holder=new CameraTargetHolder(self);return holder;}
  [Restores("Core.Cameras.Solvers.LookAtCameraSolver","GetTargetPosition")]
  public static Vector3 Target(LookAtCameraSolver self){switch((int)LookAtCameraSolver.__f_m_mode(self)){case 0:return LookAtCameraSolver.__f_m_worldTarget(self);case 1:case 2:return self.CameraTarget.GetWorldTarget();default:throw new ArgumentOutOfRangeException();}}
 }
}
