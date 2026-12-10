using System.IO;
using Core.Tools.Extensions;
namespace GGT.Recovery.States {
 public static class RestoredBinaryWriterHelpersCodex {
  [Restores("Core.Tools.Extensions.BinaryWriterExtensions","WriteFloat")]
  public static void Float(BinaryWriter writer,float value){BinaryWriterExtensions.__f_s_converter().FloatValue=value;writer.Write(BinaryWriterExtensions.__f_s_converter().IntValue);}
  [Restores("Core.Tools.Extensions.BinaryWriterExtensions","WriteString")]
  public static void String(BinaryWriter writer,string value)=>writer.Write(value);
 }
}
