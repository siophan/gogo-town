using Core.Debugging;
namespace GGT.Recovery.States {public static class RestoredGuideDebugUnlockFoundationCodex {
 [Restores("Core.Debugging.DebugOptions",".cctor")]public static void Constructor(){
  // Release native creates ten independent values, all false. Its bool constructor does
  // not store id/label/editor arguments or access PlayerPrefs; only serializedDefault is set.
  DebugOptions.__f_m_ignoreBuildingCosts()=new PlayerPrefBool(null,null,false);
  DebugOptions.__f_m_ignoreBuildLimits()=new PlayerPrefBool(null,null,false);
  DebugOptions.__f_m_ignorePlacementRestrictions()=new PlayerPrefBool(null,null,false);
  DebugOptions.__f_m_ignoreNPCHouse()=new PlayerPrefBool(null,null,false);
  DebugOptions.__f_m_infiniteSeeds()=new PlayerPrefBool(null,null,false);
  DebugOptions.__f_m_infiniteBattery()=new PlayerPrefBool(null,null,false);
  DebugOptions.__f_m_unlockEverything()=new PlayerPrefBool(null,null,false);
  DebugOptions.__f_m_rapidFarmGrowth()=new PlayerPrefBool(null,null,false);
  DebugOptions.__f_m_rapidFarmDeath()=new PlayerPrefBool(null,null,false);
  DebugOptions.__f_m_instantGrow()=new PlayerPrefBool(null,null,false);
 }
 [Restores("Core.Debugging.DebugOptions","get_UnlockEverything")]public static bool Unlock()=>PlayerPrefSerializedValue<bool,int>.__f_m_value(DebugOptions.__f_m_unlockEverything());
 [Restores("Core.Debugging.PlayerPrefBool",".ctor")]public static void BoolConstructor(PlayerPrefBool self,string a_id,string a_label,bool a_default,bool a_editor)=>PlayerPrefSerializedValue<bool,int>.__f_m_serializedDefault(self)=self.SerializeValue(a_default);
 [Restores("Core.Debugging.PlayerPrefBool","SerializeValue")]public static int Serialize(PlayerPrefBool self,bool a_value)=>a_value?1:0;
}}
