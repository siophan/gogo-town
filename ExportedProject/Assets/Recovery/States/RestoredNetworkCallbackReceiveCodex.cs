using Core.Utils;
using Core.Serialization;
namespace GGT.Recovery.States {
 public static class RestoredNetworkCallbackReceiveCodex {
  [Restores("Core.Utils.NetworkCallback`4","OnClientMsgInternal")]
  public static void Receive<T1,T2,T3,T4>(NetworkCallback<T1,T2,T3,T4> self,byte[] bytes){
   if(NetworkCallback<T1,T2,T3,T4>.__f_m_serializer(self)==null)return;
   var reader=new SerializerNetworkRead(bytes);
   var values=NetworkCallback<T1,T2,T3,T4>.__f_m_serializer(self).Read(reader);
   NetworkCallback<T1,T2,T3,T4>.__f_m_callback(self).Invoke(values.Item1,values.Item2,values.Item3,values.Item4);
  }
 }
}
