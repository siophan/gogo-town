using System;using System.Collections.Generic;using Core.Managers.Common;
namespace GGT.Recovery.States {public static class RestoredUpdateInternalDispatchCodex {
 [Restores("Core.Managers.Common.UpdateManager","InternalUpdate")]
 public static void Dispatch(UpdateManager self,List<UpdateControllerHandle> handles,Action<UpdatableBase> update){
  for(int i=0;i<handles.Count;i++){
   var handle=handles[i];
   if(handle==null){self.Remove(i,handles);i--;continue;}
   var behaviour=handle.Behaviour;var state=behaviour.GetUpdatableState();
   if(state==UpdateableState.READY)update(behaviour);
   else if(state==UpdateableState.DESTROYED){self.Remove(i,handles);i--;}
  }
 }
}}
