using System.Collections.Generic;using Core.Audio;
namespace GGT.Recovery.States {public static class RestoredRadioQueueBuildCodex {
 [Restores("Radio",".cctor")]public static void StaticInit(){Radio.FileName="radio.prefs";}
 [Restores("Radio","BuildNewRadioQueue")]public static void Build(Radio self){Radio.__f_m_stationIsEmpty(self)=false;var station=self.GetCurrentStation();Radio.__f_m_activeRadioData(self)=new Radio.RadioData();using(ThreadSafeListPool<RadioSound>.Get(out List<RadioSound> tracks)){self.BuildFilteredSongList(station,ref tracks);Radio.__f_m_activeRadioData(self).Build(tracks);self.ShuffleStation(station,false,Radio.__f_m_activeRadioData(self));AudioManager.Instance.OnQueueChanged?.Invoke();}}
}}
