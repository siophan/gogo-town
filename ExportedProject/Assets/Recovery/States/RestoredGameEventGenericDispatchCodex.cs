using System;using Core.GameEvents;using Core.Utils;
namespace GGT.Recovery.States {
public static class RestoredGameEventGenericDispatchCodex {
 [Restores("Core.GameEvents.GameEventCollection`1","TriggerGeneric")]
 public static void Trigger<E>(GameEventCollection<E> self,UID id,IGameEvent data)where E:IGameEvent {
  if(data is E typed)self.Trigger(id,typed);
  // Native error path calls Get(), then formats this literal, including its escaped braces.
  // Preserve both the lazy processor allocation and the original diagnostic typo.
  else throw new Exception(string.Format("Attempting to trigger {{a_data.GetType()}} from {0}",self.Get()));
 }
}
}
