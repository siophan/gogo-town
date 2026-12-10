using Core.Audio;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredRadioStationQueriesCodex {
 [Restores("Radio","TryGetStationIndex")]public static bool Index(Radio self,RadioStationBase station,out int index){for(int i=0;i<Radio.__f_m_radioStationsData(self).Length;i++){if((UnityEngine.Object)Radio.__f_m_radioStationsData(self)[i]==(UnityEngine.Object)station){index=i;return true;}}index=-1;return false;}
 [Restores("Radio","GetCurrentStation")]public static RadioStationBase Current(Radio self){if(Radio.__f_m_activeCustomStation(self))return Radio.__f_m_activeCustomStation(self);if(self.CurrentStation<0||self.CurrentStation>=Radio.__f_m_radioStationsData(self).Length)return null;return Radio.__f_m_radioStationsData(self)[self.CurrentStation];}
}}
