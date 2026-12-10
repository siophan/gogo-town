using System.Collections.Generic;using Core.Audio;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredRadioStateCodex {
 const string R="Radio",D="Radio/RadioData";
 [Restores(R,"get_ActiveRadioData")]public static Radio.RadioData Active(Radio self)=>Radio.__f_m_activeRadioData(self);
 [Restores(R,"get_Stations")]public static RadioStationBase[] Stations(Radio self)=>Radio.__f_m_radioStationsData(self);
 [Restores(R,"get_MusicSource")]public static AudioSource Source(Radio self)=>Radio.__f_m_musicSource(self);
 [Restores(R,"get_CurrentStation")]public static int Station(Radio self)=>Radio.__f_m_data(self).CurrentStation;
 [Restores(R,"set_CurrentStation")]public static void Station(Radio self,int value)=>Radio.__f_m_data(self).CurrentStation=value;
 [Restores(R,"IsPlaying")]public static bool Playing(Radio self,MusicData music)=>Radio.__f_m_activeRadioData(self).IsActive(music);
 [Restores(R,"get_IsFading")]public static bool Fading(Radio self)=>Radio.__f_m_fadeSpeed(self)>0||Radio.__f_m_pendingFadeIn(self)||Radio.__f_m_hasPendingStationSwitch(self)||Radio.__f_m_hasPendingCustomStationSwap(self);
 [Restores(R,"ClearPendingStationSwitch")]public static void ClearStation(Radio self){Radio.__f_m_hasPendingStationSwitch(self)=false;Radio.__f_m_pendingStationSwitchStartingTrack(self)=null;}
 [Restores(R,"ClearPendingCustomStationSwap")]public static void ClearCustom(Radio self){Radio.__f_m_hasPendingCustomStationSwap(self)=false;Radio.__f_m_pendingCustomStationValue(self)=null;}
 [Restores(R,"ResetFadeForPlayback")]public static void Reset(Radio self){Radio.__f_m_currentFadeVolume(self)=1;Radio.__f_m_fadeTargetVolume(self)=1;Radio.__f_m_fadeSpeed(self)=-1;Radio.__f_m_fadeStopWhenSilent(self)=false;}
 [Restores(R,"CanPlay")]public static bool CanPlay(Radio self)=>!Radio.__f_m_isRadioPaused(self)&&Radio.__f_m_isRadioPlaying(self)&&!Radio.__f_m_stationIsEmpty(self);
 [Restores(R,"IsLiked")]public static bool Liked(Radio self,RadioSound sound)=>Radio.__f_m_data(self).IsLiked(sound);
 [Restores(R,"IsThumbsDown")]public static bool Disliked(Radio self,RadioSound sound)=>Radio.__f_m_data(self).IsThumbsDown(sound);
 [Restores(D,"get_Tracks")]public static List<RadioSound> Tracks(Radio.RadioData self)=>Radio.RadioData.__f_m_tracks(self);
 [Restores(D,"get_UnsortedTracks")]public static List<RadioSound> Unsorted(Radio.RadioData self)=>Radio.RadioData.__f_m_unsortedTracks(self);
 [Restores(D,"get_CurrentIndex")]public static int Index(Radio.RadioData self)=>Radio.RadioData.__f_m_currentIndex(self);
 [Restores(D,"ResetIndex")]public static void ResetIndex(Radio.RadioData self)=>Radio.RadioData.__f_m_currentIndex(self)=-1;
 [Restores(D,"IsActive")]public static bool IsActive(Radio.RadioData self,RadioSound sound){int index=Radio.RadioData.__f_m_tracks(self).IndexOf(sound);return index!=-1&&index==Radio.RadioData.__f_m_currentIndex(self);}
}}
