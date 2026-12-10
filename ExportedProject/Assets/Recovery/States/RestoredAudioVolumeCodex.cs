using System.Collections.Generic;using Core.Audio;using Core.Options;using Core.Utils;using UnityEngine;
namespace GGT.Recovery.States {
public static class RestoredAudioVolumeCodex {
 const string A="Core.Audio.AudioManager";
 [Restores("Radio/SerializedData",".ctor")]public static void Data(Radio.SerializedData self){self.LikedTracks=new HashSet<UID>();self.ThumbsDownTracks=new HashSet<UID>();}
 [Restores("Radio",".ctor")]public static void RadioInit(Radio self){Radio.__f_m_data(self)=new Radio.SerializedData();Radio.__f_m_currentFadeVolume(self)=1;Radio.__f_m_fadeTargetVolume(self)=1;Radio.__f_m_fadeSpeed(self)=-1;Radio.__f_m_shuffleSeeds(self)=new Dictionary<RadioStationBase,int>();}
 [Restores("Radio","SetVolumeLocal")]public static void Local(Radio self,float value){Radio.__f_m_currentLocalVolume(self)=value;Radio.__f_m_musicSource(self).volume=(value*Radio.__f_m_currentGlobalVolume(self))*Radio.__f_m_currentFadeVolume(self);}
 [Restores("Radio","SetVolumeGlobal")]public static void Global(Radio self,float value){Radio.__f_m_currentGlobalVolume(self)=value;Radio.__f_m_musicSource(self).volume=(value*Radio.__f_m_currentLocalVolume(self))*Radio.__f_m_currentFadeVolume(self);}
 [Restores("Radio","UpdateInternalVolume")]public static void Update(Radio self)=>Radio.__f_m_musicSource(self).volume=(Radio.__f_m_currentGlobalVolume(self)*Radio.__f_m_currentLocalVolume(self))*Radio.__f_m_currentFadeVolume(self);
 [Restores(A,"ImmediateUpdateMusicVolume")]public static void Immediate(AudioManager self){if(self.m_radio!=null)self.m_radio.SetVolumeGlobal(AudioManager.s_musicVolumeOffset*self.musicAutoDuckVolume);}
 [Restores(A,"SetVolumes")]public static void Volumes(AudioManager self){float master=GameOptions.Options.GetOption((EOptionsKeys)3,1f);float music=GameOptions.Options.GetOption((EOptionsKeys)2,1f);float sound=GameOptions.Options.GetOption((EOptionsKeys)1,1f);self.SetVolumes(sound,music,master);}
 [Restores(A,"SetVolumes")]public static void Volumes(AudioManager self,float sound,float music,float master){
  self.cachedSoundVolume=sound*master;self.cachedMusicVolume=music*master;
  var soundMixer=self.gameSoundMixerGroup.audioMixer;
  // PE constants: 0x184807D70 = 0.001f; 0x18480837C = 20f.
  soundMixer.SetFloat("SoundMasterVolume",Mathf.Log10(Mathf.Max(.001f,self.cachedSoundVolume))*20f);
  var musicMixer=self.musicMixerGroup.audioMixer;
  musicMixer.SetFloat("MusicMasterVolume",Mathf.Log10(Mathf.Max(.001f,self.bMusicDisabled?0:self.cachedMusicVolume))*20f);
 }
 [Restores(A,"OnVolumeChange")]public static void Changed(AudioManager self,EOptionsKeys unused)=>self.SetVolumes();
 [Restores(A,"ToggleMusicDisabled")]public static void Toggle(AudioManager self){self.bMusicDisabled=!self.bMusicDisabled;self.SetVolumes(self.cachedSoundVolume,self.cachedMusicVolume,1);}
}
}
