using Core.Networking;
using Core.Serialization;
using Core.Tools.Extensions;
namespace GGT.Recovery.States {
 public static class RestoredNetworkValuePrimitivesCodex {
  const string I="Core.Networking.NetworkValue_Int",F="Core.Networking.NetworkValue_Float",B="Core.Networking.NetworkValue_Bool";
  [Restores(I,".ctor")]public static void Ctor(NetworkValue_Int self,bool encoded)=>NetworkValue_Int.__f_m_isEncoded(self)=encoded;
  [Restores(I,"Write")]public static void IntWrite(NetworkValue_Int self,SerializerNetworkWrite writer,int value){
   if(writer==null)throw new System.NullReferenceException();var w=writer.BinaryWriter;
   if(!NetworkValue_Int.__f_m_isEncoded(self)){w.Write(value);return;}
   uint shifted=unchecked((uint)(value+1));if(shifted<=254){w.Write((byte)shifted);return;}w.Write((byte)255);w.Write(value);
  }
  [Restores(I,"Read")]public static int IntRead(NetworkValue_Int self,SerializerNetworkRead reader){
   if(reader==null)throw new System.NullReferenceException();var r=reader.BinaryReader;if(!NetworkValue_Int.__f_m_isEncoded(self))return r.ReadInt32();int first=r.ReadByte()-1;return first==254?r.ReadInt32():first;
  }
  [Restores(F,"Write")]public static void FloatWrite(NetworkValue_Float self,SerializerNetworkWrite writer,float value)=>BinaryWriterExtensions.WriteFloat(writer.BinaryWriter,value);
  [Restores(F,"Read")]public static float FloatRead(NetworkValue_Float self,SerializerNetworkRead reader)=>reader.BinaryReader.ReadSingle();
  [Restores(B,"Write")]public static void BoolWrite(NetworkValue_Bool self,SerializerNetworkWrite writer,bool value)=>writer.BinaryWriter.Write(value);
  [Restores(B,"Read")]public static bool BoolRead(NetworkValue_Bool self,SerializerNetworkRead reader)=>reader.BinaryReader.ReadBoolean();
 }
}
