using System;using Core.Audio;
namespace GGT.Recovery.States {public static class RestoredRadioPreferencesCodex {
 const string T="Radio/SerializedData";
 [Restores(T,"get_CurrentStation")]public static int Station(Radio.SerializedData self)=>Radio.SerializedData.__f_m_currentStation(self);
 [Restores(T,"set_CurrentStation")]public static void Station(Radio.SerializedData self,int value){Radio.SerializedData.__f_m_currentStation(self)=value;Radio.SerializedData.__f_m_isDirty(self)=true;}
 [Restores(T,"get_IsDirty")]public static bool Dirty(Radio.SerializedData self)=>Radio.SerializedData.__f_m_isDirty(self);
 [Restores(T,"ClearDirtyState")]public static void Clear(Radio.SerializedData self)=>Radio.SerializedData.__f_m_isDirty(self)=false;
 [Restores(T,"IsLiked")]public static bool Liked(Radio.SerializedData self,RadioSound sound){if(ReferenceEquals(sound,null))throw new NullReferenceException();return self.LikedTracks.Contains(sound.GUID);}
 [Restores(T,"IsThumbsDown")]public static bool Disliked(Radio.SerializedData self,RadioSound sound){if(ReferenceEquals(sound,null))throw new NullReferenceException();return self.ThumbsDownTracks.Contains(sound.GUID);}
 [Restores(T,"SetLikedStatus")]public static void Like(Radio.SerializedData self,RadioSound sound,bool add){Radio.SerializedData.__f_m_isDirty(self)=true;if(ReferenceEquals(sound,null))throw new NullReferenceException();if(add){self.LikedTracks.Add(sound.GUID);self.ThumbsDownTracks.Remove(sound.GUID);}else self.LikedTracks.Remove(sound.GUID);}
 [Restores(T,"SetThumbsDownStatus")]public static bool Dislike(Radio.SerializedData self,RadioSound sound,bool add){Radio.SerializedData.__f_m_isDirty(self)=true;if(ReferenceEquals(sound,null))throw new NullReferenceException();if(add){self.ThumbsDownTracks.Add(sound.GUID);self.LikedTracks.Remove(sound.GUID);return true;}self.ThumbsDownTracks.Remove(sound.GUID);return false;}
}}
