using System.IO;
using Core.Assets;
using Core.Common;
using Core.Managers;
using Core.Networking;
using Core.Serialization;
namespace GGT.Recovery.States {
 public static class RestoredNetworkAssetValuesCodex {
  [Restores("Core.Serialization.BinaryExtensions","WriteSO")]
  public static void Write<T>(BinaryWriter writer,T value)where T:ScriptableObjectWithGUID{
   int index=SingletonManager<AssetManager>.Instance.GetNetworkIndexForSO(value);writer.Write(index);
  }
  [Restores("Core.Serialization.BinaryExtensions","ReadSO")]
  public static T Read<T>(BinaryReader reader)where T:ScriptableObjectWithGUID{
   int index=reader.ReadInt32();return SingletonManager<AssetManager>.Instance.GetSOByNetworkIndex<T>(index,null);
  }
  [Restores("Core.Networking.NetworkValue_SO`1","Write")]
  public static void AdapterWrite<T>(NetworkValue_SO<T> self,SerializerNetworkWrite writer,T value)where T:ScriptableObjectWithGUID=>BinaryExtensions.WriteSO(writer.BinaryWriter,value);
  [Restores("Core.Networking.NetworkValue_SO`1","Read")]
  public static T AdapterRead<T>(NetworkValue_SO<T> self,SerializerNetworkRead reader)where T:ScriptableObjectWithGUID=>BinaryExtensions.ReadSO<T>(reader.BinaryReader);
 }
}
