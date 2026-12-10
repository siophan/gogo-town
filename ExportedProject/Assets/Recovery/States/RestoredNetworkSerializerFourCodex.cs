using Core.Utils;
using Core.Serialization;
namespace GGT.Recovery.States {
 public static class RestoredNetworkSerializerFourCodex {
  const string T="Core.Utils.NetworkSerializer`4";
  // Native Write skips null slot serializers; Read requires each slot in sequence.
  [Restores(T,"Write")]
  public static void Write<T1,T2,T3,T4>(NetworkSerializer<T1,T2,T3,T4> self,SerializerNetworkWrite writer,T1 a,T2 b,T3 c,T4 d){
   NetworkSerializer<T1,T2,T3,T4>.__f_m_serializer1(self)?.Write(writer,a);
   NetworkSerializer<T1,T2,T3,T4>.__f_m_serializer2(self)?.Write(writer,b);
   NetworkSerializer<T1,T2,T3,T4>.__f_m_serializer3(self)?.Write(writer,c);
   NetworkSerializer<T1,T2,T3,T4>.__f_m_serializer4(self)?.Write(writer,d);
  }
  [Restores(T,"Read")]
  public static (T1,T2,T3,T4) Read<T1,T2,T3,T4>(NetworkSerializer<T1,T2,T3,T4> self,SerializerNetworkRead reader){
   var a=NetworkSerializer<T1,T2,T3,T4>.__f_m_serializer1(self).Read(reader);
   var b=NetworkSerializer<T1,T2,T3,T4>.__f_m_serializer2(self).Read(reader);
   var c=NetworkSerializer<T1,T2,T3,T4>.__f_m_serializer3(self).Read(reader);
   var d=NetworkSerializer<T1,T2,T3,T4>.__f_m_serializer4(self).Read(reader);
   return (a,b,c,d);
  }
 }
}
