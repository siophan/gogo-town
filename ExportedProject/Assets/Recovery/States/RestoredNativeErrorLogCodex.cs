using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredNativeErrorLogCodex {
  // Native 0x180BC7360 / 0x180BC7430. Error does not consult disabled filters.
  // Format with the current culture before forwarding; preserve context and exceptions.
  [Restores("Core.Debugging.Log","Error")]
  public static void Error(object a_message,Object a_context){
   Debug.LogError(string.Format("{0}",a_message),a_context);
  }
  [Restores("Core.Debugging.Log","Error")]
  public static void FilteredError(string a_filter,object a_message,Object a_context){
   Debug.LogError(string.IsNullOrEmpty(a_filter)?string.Format("{0}",a_message):string.Format("!#{0}#! {1}",a_filter,a_message),a_context);
  }
 }
}
