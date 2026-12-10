using System.Collections.Generic;using Core.Audio;using Core.Options;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredRadioFilterCodex {
 [Restores("Radio","BuildFilteredSongList")]public static void Filter(Radio self,RadioStationBase station,ref List<RadioSound> tracks){int streamer=GameOptions.Options.GetOption((EOptionsKeys)10,0);station.GetTracks(self,ref tracks);if(streamer==1){for(int i=tracks.Count-1;i>=0;i--){if(tracks[i] is MusicData music&&!music.songIsStreamerSafe)tracks.RemoveAt(i);}}}
 [Restores("Core.Audio.RadioStation_Liked","GetTracks")]public static void Liked(RadioStation_Liked self,Radio radio,ref List<RadioSound> tracks){using(ThreadSafeListPool<RadioSound>.Get(out List<RadioSound> gathered)){foreach(var station in radio.Stations){if((UnityEngine.Object)station!=(UnityEngine.Object)self)station.GetTracks(radio,ref gathered);}foreach(var sound in gathered){if(!tracks.Contains(sound)&&radio.IsLiked(sound))tracks.Add(sound);}}}
}}
