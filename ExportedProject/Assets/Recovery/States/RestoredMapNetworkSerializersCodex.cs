using Core.Networking;
namespace GGT.Recovery.States {public static class RestoredMapNetworkSerializersCodex {
 // Native NetworkSerializers.cctor allocates these eight instances in serialized field order.
 // Value object constructors other than Int are native empty; their read/write methods are separate.
 [Restores("Core.Networking.NetworkSerializers",".cctor")]
 public static void Constructor(){NetworkSerializers.__bf_Int()=new NetworkValue_Int(false);NetworkSerializers.__bf_EncodedInt()=new NetworkValue_Int(true);NetworkSerializers.__bf_Float()=new NetworkValue_Float();NetworkSerializers.__bf_Grid()=new NetworkValue_Grid();NetworkSerializers.__bf_Bool()=new NetworkValue_Bool();NetworkSerializers.__bf_Vec3()=new NetworkValue_Vec3();NetworkSerializers.__bf_LevelPosition()=new NetworkValue_LevelPosition();NetworkSerializers.__bf_UID()=new NetworkValue_UID();}
}}
