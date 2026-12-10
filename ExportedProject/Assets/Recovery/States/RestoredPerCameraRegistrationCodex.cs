using System.Collections.Generic;
using Core.Managers.Common;
namespace GGT.Recovery.States {
 public static class RestoredPerCameraRegistrationCodex {
  [Restores("Core.Managers.Common.UpdateMonoBehaviour",".ctor")]
  public static void Construct(UpdateMonoBehaviour self){self.m_handleGroup=new UpdateControllerHandleGroup();}
  [Restores("Core.Managers.Common.UpdateManager","Add")]
  public static void Add(UpdateManager self,ref UpdateControllerHandle handle,UpdatableBase behaviour,List<UpdateControllerHandle> list){
   if(handle==null)handle=new UpdateControllerHandle{Behaviour=behaviour,HandleId=-1};
   if(handle.HandleId<0){handle.HandleId=list.Count;list.Add(handle);}
  }
  [Restores("Core.Managers.Common.UpdateManager","Remove")]
  public static void RemoveRef(UpdateManager self,ref UpdateControllerHandle handle,List<UpdateControllerHandle> list){if(handle!=null){self.Remove(handle.HandleId,list);handle=null;}}
  [Restores("Core.Managers.Common.UpdateManager","Remove")]
  public static void RemoveIndex(UpdateManager self,int index,List<UpdateControllerHandle> list){
   if(index<0)return;
   int last=list.Count-1;list[index]=list[last];list.RemoveAt(last);
   if(index<list.Count&&list[index]!=null)list[index].HandleId=index;
  }
  [Restores("PerCameraDrawingOptions","OnEnable")]
  public static void Enable(PerCameraDrawingOptions self){var manager=UpdateManager.Instance;manager.Add(ref ((UpdatableBase)self).HandleGroup.m_perCameraBeginsHandle,self,manager.m_perCameraBegins);}
  [Restores("PerCameraDrawingOptions","OnDisable")]
  public static void Disable(PerCameraDrawingOptions self){var manager=UpdateManager.Instance;manager.Remove(ref ((UpdatableBase)self).HandleGroup.m_perCameraBeginsHandle,manager.m_perCameraBegins);}
  [Restores("PerCameraDrawingOptions","OnDestroy")]
  public static void Destroy(PerCameraDrawingOptions self){var manager=UpdateManager.Instance;manager.Remove(ref ((UpdatableBase)self).HandleGroup.m_perCameraBeginsHandle,manager.m_perCameraBegins);}
 }
}
