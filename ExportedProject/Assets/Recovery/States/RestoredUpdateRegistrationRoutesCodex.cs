using Core.Managers.Common;
namespace GGT.Recovery.States {
 public static class RestoredUpdateRegistrationRoutesCodex {
  [Restores("Core.Managers.Common.UpdateManager","Add")]
  public static void AddSimple(UpdateManager self,IUpdateable value){self.m_updateables.Add(value);}
  [Restores("Core.Managers.Common.UpdateManager","Remove")]
  public static void RemoveSimple(UpdateManager self,IUpdateable value){self.m_updateables.Remove(value);}
  [Restores("Core.Managers.Common.UpdateManager","Add")]
  public static void AddFlags(UpdateManager self,UpdatableBase behaviour,UpdateManager.UpdateType flags){
   int bits=(int)flags;
   if((bits&1)!=0)self.Add(ref behaviour.HandleGroup.m_updateHandle,behaviour,self.m_updates);
   if((bits&2)!=0)self.Add(ref behaviour.HandleGroup.m_lateUpdateHandle,behaviour,self.m_lateUpdates);
   if((bits&16)!=0)self.Add(ref behaviour.HandleGroup.m_physicsSafeJobHandle,behaviour,self.m_physicsSafeJobs);
   if((bits&32)!=0)self.Add(ref behaviour.HandleGroup.m_perCameraBeginsHandle,behaviour,self.m_perCameraBegins);
  }
  [Restores("Core.Managers.Common.UpdateManager","Remove")]
  public static void RemoveFlags(UpdateManager self,UpdatableBase behaviour,UpdateManager.UpdateType flags){
   int bits=(int)flags;
   if((bits&1)!=0)self.Remove(ref behaviour.HandleGroup.m_updateHandle,self.m_updates);
   if((bits&2)!=0)self.Remove(ref behaviour.HandleGroup.m_lateUpdateHandle,self.m_lateUpdates);
   if((bits&16)!=0)self.Remove(ref behaviour.HandleGroup.m_physicsSafeJobHandle,self.m_physicsSafeJobs);
   if((bits&32)!=0)self.Remove(ref behaviour.HandleGroup.m_perCameraBeginsHandle,self.m_perCameraBegins);
  }
  [Restores("Core.Managers.Common.UpdateManager","Add")]
  public static void AddRefFlags(UpdateManager self,ref UpdateControllerHandle handle,UpdatableBase behaviour,UpdateManager.UpdateType flags){
   int bits=(int)flags;
   if((bits&1)!=0)self.Add(ref handle,behaviour,self.m_updates);
   else if((bits&2)!=0)self.Add(ref handle,behaviour,self.m_lateUpdates);
   else if((bits&16)!=0)self.Add(ref handle,behaviour,self.m_physicsSafeJobs);
   else if((bits&32)!=0)self.Add(ref handle,behaviour,self.m_perCameraBegins);
  }
  [Restores("Core.Managers.Common.UpdateManager","Remove")]
  public static void RemoveRefFlags(UpdateManager self,ref UpdateControllerHandle handle,UpdateManager.UpdateType flags){
   int bits=(int)flags;
   if((bits&1)!=0)self.Remove(ref handle,self.m_updates);
   else if((bits&2)!=0)self.Remove(ref handle,self.m_lateUpdates);
   else if((bits&16)!=0)self.Remove(ref handle,self.m_physicsSafeJobs);
   else if((bits&32)!=0)self.Remove(ref handle,self.m_perCameraBegins);
  }
 }
}
