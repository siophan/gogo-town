using System;
using Core.Utils;
namespace GGT.Recovery.States {
 public static class RestoredNetworkCallbackLocalCodex {
  const string C="Core.Utils.NetworkCallback`4",S="Core.Utils.NetworkSerializer`4";
  // Native Core/Utils/NetworkCallback`4.txt: callback @+32, msg @+20, serializer @+40.
  // No registration or network transmission in either constructor or InvokeLocal.
  [Restores(S,".ctor")]
  public static void Serializer<T1,T2,T3,T4>(NetworkSerializer<T1,T2,T3,T4> self,INetworkSerializer<T1> s1,INetworkSerializer<T2> s2,INetworkSerializer<T3> s3,INetworkSerializer<T4> s4){
   NetworkSerializer<T1,T2,T3,T4>.__f_m_serializer1(self)=s1;NetworkSerializer<T1,T2,T3,T4>.__f_m_serializer2(self)=s2;NetworkSerializer<T1,T2,T3,T4>.__f_m_serializer3(self)=s3;NetworkSerializer<T1,T2,T3,T4>.__f_m_serializer4(self)=s4;
  }
  [Restores(C,".ctor")]
  public static void Ctor<T1,T2,T3,T4>(NetworkCallback<T1,T2,T3,T4> self,NetworkMessage.MessageType message,INetworkSerializer<T1> s1,INetworkSerializer<T2> s2,INetworkSerializer<T3> s3,INetworkSerializer<T4> s4){
   NetworkCallback<T1,T2,T3,T4>.__f_m_callback(self)=new Callback<T1,T2,T3,T4>();NetworkCallbackBase.__f_m_msg(self)=message;NetworkCallback<T1,T2,T3,T4>.__f_m_serializer(self)=new NetworkSerializer<T1,T2,T3,T4>(s1,s2,s3,s4);
  }
  [Restores(C,"AddListener")]
  public static void Add<T1,T2,T3,T4>(NetworkCallback<T1,T2,T3,T4> self,Action<T1,T2,T3,T4> listener){self.TryRegister();NetworkCallback<T1,T2,T3,T4>.__f_m_callback(self).AddListener(listener);}
  [Restores(C,"RemoveListener")]
  public static void Remove<T1,T2,T3,T4>(NetworkCallback<T1,T2,T3,T4> self,Action<T1,T2,T3,T4> listener)=>NetworkCallback<T1,T2,T3,T4>.__f_m_callback(self).RemoveListener(listener);
  [Restores(C,"InvokeLocal")]
  public static void Local<T1,T2,T3,T4>(NetworkCallback<T1,T2,T3,T4> self,T1 p1,T2 p2,T3 p3,T4 p4)=>NetworkCallback<T1,T2,T3,T4>.__f_m_callback(self).Invoke(p1,p2,p3,p4);
 }
}
