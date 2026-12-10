using System.Reflection;
namespace GGT.Recovery.States {
 public static class RestoredSerializationVersionCodex {
  [Restores("SerializationVersion",".cctor")]
  public static void Initialize(){
   // Native InitializeArray blob SHA256 BFFE1EACFF0C940C1089FF7F93551E1D98E48E589F29213302B2B7A49209B4D6.
   SerializationVersion.__f_ValidBetaVersions()=new SerializationVersion.MasterVersion[]{
    (SerializationVersion.MasterVersion)25,(SerializationVersion.MasterVersion)26,(SerializationVersion.MasterVersion)27,(SerializationVersion.MasterVersion)28,(SerializationVersion.MasterVersion)29,(SerializationVersion.MasterVersion)30,(SerializationVersion.MasterVersion)31,(SerializationVersion.MasterVersion)32,(SerializationVersion.MasterVersion)33,(SerializationVersion.MasterVersion)34,(SerializationVersion.MasterVersion)35,(SerializationVersion.MasterVersion)36,(SerializationVersion.MasterVersion)37,(SerializationVersion.MasterVersion)38,(SerializationVersion.MasterVersion)39,(SerializationVersion.MasterVersion)40,(SerializationVersion.MasterVersion)41,(SerializationVersion.MasterVersion)43,(SerializationVersion.MasterVersion)44,(SerializationVersion.MasterVersion)51,(SerializationVersion.MasterVersion)52,(SerializationVersion.MasterVersion)55,(SerializationVersion.MasterVersion)56,(SerializationVersion.MasterVersion)57,(SerializationVersion.MasterVersion)56,(SerializationVersion.MasterVersion)57,(SerializationVersion.MasterVersion)58,(SerializationVersion.MasterVersion)59,(SerializationVersion.MasterVersion)60,(SerializationVersion.MasterVersion)61,(SerializationVersion.MasterVersion)62,(SerializationVersion.MasterVersion)63,(SerializationVersion.MasterVersion)64,(SerializationVersion.MasterVersion)65,(SerializationVersion.MasterVersion)66,(SerializationVersion.MasterVersion)67,(SerializationVersion.MasterVersion)68,(SerializationVersion.MasterVersion)69,(SerializationVersion.MasterVersion)70,(SerializationVersion.MasterVersion)71,(SerializationVersion.MasterVersion)72,(SerializationVersion.MasterVersion)73};
   // The public readonly fields have no generated ref accessor. The helper is called from the
   // actual DWC .cctor, while CLR static initialization is still in progress (legal readonly write).
   typeof(SerializationVersion).GetField("LatestMasterVersion",BindingFlags.Public|BindingFlags.Static).SetValue(null,(SerializationVersion.MasterVersion)103);
   typeof(SerializationVersion).GetField("MagicSignature",BindingFlags.Public|BindingFlags.Static).SetValue(null,"GGT");
  }
  [Restores("SerializationVersion","get_MinMasterVersion")]
  public static SerializationVersion.MasterVersion Minimum()=>(SerializationVersion.MasterVersion)93;
  [Restores("SerializationVersion","IsValidVersion")]
  public static bool Valid(int version,int releaseMode){
   if(version<93||version>(int)SerializationVersion.LatestMasterVersion)return false;
   if(releaseMode==1){foreach(var allowed in SerializationVersion.__f_ValidBetaVersions())if((int)allowed==version)return true;return false;}
   return true;
  }
 }
}
