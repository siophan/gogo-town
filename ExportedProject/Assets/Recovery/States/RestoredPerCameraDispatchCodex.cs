using System.Collections.Generic;
using Core.Cameras;
using Core.Managers.Common;
namespace GGT.Recovery.States {
 public static class RestoredPerCameraDispatchCodex {
  [Restores("Core.Managers.Common.UpdateManager",".ctor")]
  public static void Construct(UpdateManager self){self.m_updates=new List<UpdateControllerHandle>(1024);self.m_lateUpdates=new List<UpdateControllerHandle>(1024);self.m_physicsSafeJobs=new List<UpdateControllerHandle>(1024);self.m_perCameraBegins=new List<UpdateControllerHandle>(1024);self.m_updateables=new List<IUpdateable>();}
  [Restores("Core.Managers.Common.UpdateMonoBehaviour","GetUpdatableState")]
  public static UpdateableState State(UpdateMonoBehaviour self){if(!self)return UpdateableState.DESTROYED;return self.isActiveAndEnabled?UpdateableState.READY:UpdateableState.DISABLED;}
  [Restores("Core.Managers.Common.UpdateManager","DoPerCameraBegin")]
  public static void Dispatch(UpdateManager self,PlayerCamera camera){
   foreach(var handle in self.m_perCameraBegins){if(handle==null)continue;var behaviour=handle.Behaviour;if(behaviour.GetUpdatableState()==UpdateableState.READY)behaviour.OnPerCameraBegin(camera);}
  }
 }
}
