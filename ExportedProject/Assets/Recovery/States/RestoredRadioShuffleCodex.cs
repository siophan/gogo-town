using System.Collections.Generic;using Core.Audio;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredRadioShuffleCodex {
 [Restores("Core.Utils.BaseExtensions","ShuffleSeeded")]public static void Seeded<T>(IList<T> list,int seed){if(BaseExtensions.__f_s_randoTrans()==null)BaseExtensions.__f_s_randoTrans()=new Rando();int count=list.Count;while(count>1){int bound=count;--count;BaseExtensions.__f_s_randoTrans().Reinitialise(unchecked(seed+count));int index=BaseExtensions.__f_s_randoTrans().Next(0,bound);T first=list[index];T last=list[count];list[index]=last;list[count]=first;}}
 [Restores("Radio/RadioData","Shuffle")]public static void Shuffle(Radio.RadioData self,int seed){Radio.RadioData.__f_m_tracks(self).Clear();Radio.RadioData.__f_m_tracks(self).AddRange(Radio.RadioData.__f_m_unsortedTracks(self));BaseExtensions.ShuffleSeeded(Radio.RadioData.__f_m_tracks(self),seed);}
 [Restores("Core.Audio.RadioStation","GetTracks")]public static void Tracks(RadioStation self,Radio unused,ref List<RadioSound> tracks)=>tracks.AddRange(self.m_songList);
}}
