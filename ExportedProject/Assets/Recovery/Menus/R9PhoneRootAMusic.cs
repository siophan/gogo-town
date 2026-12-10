using System;
using System.Collections.Generic;
using Core.Audio;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Options;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Menus.Phone.AppMenus.Music;
using Core.UISelection;
using Core.Utils;
using DG.Tweening;
using UnityEngine;

namespace GGT.Recovery.Menus
{
    // Native: UIMenu_PhoneApp_Music.txt (objdis 0x1806c57e0..0x1806c8580).
    public static class R9PhoneRootAMusic
    {
        const string MU = "Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Music";

        static Radio GetRadio() => SingletonManager<AudioManager>.Instance.m_radio;

        [Restores(MU, ".ctor")]
        public static void Ctor(UIMenu_PhoneApp_Music self)
        {
            self.m_currentTrackList = new List<MusicData>();
        }

        [Restores(MU, "CreateInternal")]
        public static void CreateInternal(UIMenu_PhoneApp_Music self)
        {
            self.__base_CreateInternal();
            self.m_musicSelectionGroup = new UISelectionGroup<UIV_MusicAppItem>(self.OwnerPlayerId, self.m_scrollRect.content, false, null);
        }

        [Restores(MU, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_PhoneApp_Music self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.Clear();
            self.Refresh();
            self.m_streamerMode.SetActive(GameOptions.Options.GetOption(EOptionsKeys.streamer_mode, 0) == 1);
        }

        [Restores(MU, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIMenu_PhoneApp_Music self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.Clear();
            GetRadio().Save();
        }

        [Restores(MU, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_PhoneApp_Music self)
        {
            self.__base_RegisterEventsInternal();
            self.m_musicSelectionGroup.RegisterEvents(true);
            SingletonManager<AudioManager>.Instance.OnMusicChanged.AddListener(self.HandleOnMusicChanged);
            SingletonManager<AudioManager>.Instance.OnQueueChanged.AddListener(self.EVENT_OnNewQueue);
            self.m_leftStationButton.OnSubmitted.AddListener(self.EVENT_OnLeftStation);
            self.m_rightStationButton.OnSubmitted.AddListener(self.EVENT_OnRightStation);
            self.m_shuffleButton.OnSubmitted.AddListener(self.EVENT_OnShuffle);
            self.m_thumbsDownButton.OnSubmitted.AddListener(self.EVENT_OnThumbsDown);
            self.m_thumbsUpButton.OnSubmitted.AddListener(self.EVENT_OnThumbsUp);
            self.m_itemTable.OnSubmit.AddListener(self.EVENT_OnSubmitted);
            self.m_itemTable.OnSelect.AddListener(self.EVENT_OnSelect);
        }

        [Restores(MU, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_PhoneApp_Music self)
        {
            self.__base_DeregisterEventsInternal();
            self.m_musicSelectionGroup.DeregisterEvents();
            SingletonManager<AudioManager>.Instance.OnMusicChanged.RemoveListener(self.HandleOnMusicChanged);
            SingletonManager<AudioManager>.Instance.OnQueueChanged.RemoveListener(self.EVENT_OnNewQueue);
            self.m_leftStationButton.OnSubmitted.RemoveListener(self.EVENT_OnLeftStation);
            self.m_rightStationButton.OnSubmitted.RemoveListener(self.EVENT_OnRightStation);
            self.m_shuffleButton.OnSubmitted.RemoveListener(self.EVENT_OnShuffle);
            self.m_thumbsDownButton.OnSubmitted.RemoveListener(self.EVENT_OnThumbsDown);
            self.m_thumbsUpButton.OnSubmitted.RemoveListener(self.EVENT_OnThumbsUp);
            self.m_itemTable.OnSubmit.RemoveListener(self.EVENT_OnSubmitted);
            self.m_itemTable.OnSelect.RemoveListener(self.EVENT_OnSelect);
        }

        [Restores(MU, "DoLateUpdateInternal")]
        public static void DoLateUpdateInternal(UIMenu_PhoneApp_Music self, float a_deltaTime)
        {
            self.__base_DoLateUpdateInternal(a_deltaTime);
            if (self.m_currentPlayingItem) self.RefreshProgress();
        }

        static void SkipTo(MusicData a_data)
        {
            Radio radio = GetRadio();
            if (Radio.__f_m_activeRadioData(radio).TrySkipTo(a_data, out RadioSound sound))
            {
                Radio.__f_m_musicSource(radio).Stop();
                radio.PlaySoundData(sound, false);
            }
        }

        [Restores(MU, "EVENT_OnSelect")]
        public static void EVENT_OnSelect(UIMenu_PhoneApp_Music self, UIV_MusicAppItem a_arg1, MusicData a_arg2)
        {
            if ((int)self.OwnerPlayer.ActiveControllerType != 2) return;
            SkipTo(a_arg2);
        }

        [Restores(MU, "EVENT_OnSubmitted")]
        public static void EVENT_OnSubmitted(UIMenu_PhoneApp_Music self, UIV_MusicAppItem a_item, MusicData a_data)
        {
            SkipTo(a_data);
        }

        [Restores(MU, "EVENT_OnNewQueue")]
        public static void EVENT_OnNewQueue(UIMenu_PhoneApp_Music self)
        {
            self.Clear();
            self.Refresh();
        }

        [Restores(MU, "HandleOnMusicChanged")]
        public static void HandleOnMusicChanged(UIMenu_PhoneApp_Music self, MusicData a_obj)
        {
            self.SetPlaying(a_obj);
        }

        [Restores(MU, "RebuildPlaylist")]
        public static void RebuildPlaylist(UIMenu_PhoneApp_Music self)
        {
            self.Clear();
            self.Refresh();
        }

        [Restores(MU, "Clear")]
        public static void Clear(UIMenu_PhoneApp_Music self)
        {
            self.m_currentPlayingItem = null;
            self.m_itemTable.Clear(false);
            self.m_currentTrackList.Clear();
        }

        // shared shape of EVENT_OnRightStation / EVENT_OnLeftStation (inlined station index validation + WrapInt)
        static void StepStation(int a_direction)
        {
            Radio radio = GetRadio();
            Radio.SerializedData data = Radio.__f_m_data(radio);
            if (Radio.SerializedData.__f_m_currentStation(data) < 0
                || Radio.SerializedData.__f_m_currentStation(data) >= Radio.__f_m_radioStationsData(radio).Length)
            {
                data = Radio.__f_m_data(radio);
                Radio.SerializedData.__f_m_currentStation(data) = 0;
                Radio.SerializedData.__f_m_isDirty(data) = true;
            }
            int index = Radio.SerializedData.__f_m_currentStation(Radio.__f_m_data(radio));
            int count = Radio.__f_m_radioStationsData(radio).Length;
            int next = index + a_direction;
            if (next < 0) next = next % count + count;
            data = Radio.__f_m_data(radio);
            Radio.SerializedData.__f_m_isDirty(data) = true;
            Radio.SerializedData.__f_m_currentStation(data) = next % count;
            radio.ForceRadioRebuild(true);
        }

        [Restores(MU, "EVENT_OnRightStation")]
        public static void EVENT_OnRightStation(UIMenu_PhoneApp_Music self) => StepStation(1);

        [Restores(MU, "EVENT_OnLeftStation")]
        public static void EVENT_OnLeftStation(UIMenu_PhoneApp_Music self) => StepStation(-1);

        [Restores(MU, "EVENT_OnShuffle")]
        public static void EVENT_OnShuffle(UIMenu_PhoneApp_Music self)
        {
            Radio radio = GetRadio();
            Radio.__f_m_musicSource(radio).Stop();
            radio.ShuffleStation(radio.GetCurrentStation(), true, Radio.__f_m_activeRadioData(radio));
            Radio.RadioData.__f_m_currentIndex(Radio.__f_m_activeRadioData(radio)) = -1;
            SingletonManager<AudioManager>.Instance.OnQueueChanged?.Invoke();
            radio.SkipToNext(false);
        }

        [Restores(MU, "EVENT_OnRightTrack")]
        public static void EVENT_OnRightTrack(UIMenu_PhoneApp_Music self)
        {
            GetRadio().SkipToNext(false);
        }

        [Restores(MU, "EVENT_OnLeftTrack")]
        public static void EVENT_OnLeftTrack(UIMenu_PhoneApp_Music self)
        {
            // inlined Radio.Previous(false)
            Radio radio = GetRadio();
            if (Radio.__f_m_isRadioPaused(radio)) return;
            if (!Radio.__f_m_isRadioPlaying(radio)) return;
            if (Radio.__f_m_stationIsEmpty(radio)) return;
            Radio.__f_m_musicSource(radio).Stop();
            if (Radio.__f_m_activeRadioData(radio).TrySkip(radio, -1, out RadioSound sound, out int _))
                radio.PlaySoundData(sound, false);
        }

        [Restores(MU, "Refresh")]
        public static void Refresh(UIMenu_PhoneApp_Music self)
        {
            // Native try range (FH4 ip-to-state map of 0x1806c6d00): state 0 from 0x1806c6dcf (first statement, m_itemTable.Clear)
            // to the last call of both paths (TrySelectData / SetPlaying(null)); the catch funclet 0x183c59330 continues at
            // 0x1806c7009 = Debug.LogException(e), then returns. So the try block is the whole body.
            try
            {
                self.m_itemTable.Clear(false);
                Radio radio = GetRadio();
                RadioStationBase station = radio.GetCurrentStation();
                self.SetStation(station);
                Radio.RadioData data = Radio.__f_m_activeRadioData(radio);
                if (data == null)
                {
                    self.SetPlaying(null);
                    return;
                }
                bool found = false;
                for (int i = 0; i < Radio.RadioData.__f_m_tracks(data).Count; i++)
                {
                    if (!(Radio.RadioData.__f_m_tracks(data)[i] is MusicData music)) continue;
                    self.m_currentTrackList.Add(music);
                    if (!found && Radio.__f_m_activeRadioData(radio).IsActive(music))
                    {
                        self.m_currentPlayingItem = music;
                        found = true;
                    }
                }
                self.m_itemTable.SetData(self.m_currentTrackList);
                if (found) self.SetPlaying(self.m_currentPlayingItem);
                else self.SetPlaying(null);
                self.m_itemTable.TrySelectData(self.m_currentPlayingItem, true);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        [Restores(MU, "SetStation")]
        public static void SetStation(UIMenu_PhoneApp_Music self, RadioStationBase a_station)
        {
            bool hadStation = false;
            if (self.m_station != a_station) hadStation = self.m_station;
            self.m_station = a_station;
            self.m_stationImage.Load(a_station.StationIcon);
            self.m_stationLabel.Set(a_station.StationName, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
            if (!hadStation) self.m_stationColourTint.color = a_station.Colour;
            else self.m_stationColourTint.DOColor(a_station.Colour, 0.3f);
        }

        [Restores(MU, "SetPlaying")]
        public static void SetPlaying(UIMenu_PhoneApp_Music self, MusicData a_item)
        {
            if (self.m_currentPlayingItem && self.m_itemTable.TryGetVisualForData(self.m_currentPlayingItem, out UIV_MusicAppItem oldVisual))
                oldVisual.SetPlaying(false);
            self.m_currentPlayingItem = a_item;
            if (!self.m_currentPlayingItem)
            {
                self.m_nowPlayingContainer.SetActive(false);
                return;
            }
            self.m_nowPlayingContainer.SetActive(true);
            self.m_nowPlayingArtist.text = a_item.GetArtistString();
            // inlined MusicData.GetTrackString()
            string title = a_item.TrackName;
            if (title == null || title.Length == 0) title = a_item.name;
            self.m_nowPlayingTitle.text = title;
            self.RefreshThumbsStatus();
            self.m_itemTable.TrySelectData(self.m_currentPlayingItem, true);
            if (self.m_itemTable.TryGetVisualForData(self.m_currentPlayingItem, out UIV_MusicAppItem visual))
                visual.SetPlaying(true);
        }

        static void Punch(RectTransform a_rect)
        {
            a_rect.DOComplete(false);
            a_rect.localScale = Vector3.one;
            a_rect.DOPunchScale(Vector3.one * 0.2f, 0.3f, 10, 1f);
        }

        [Restores(MU, "EVENT_OnThumbsUp")]
        public static void EVENT_OnThumbsUp(UIMenu_PhoneApp_Music self)
        {
            if (!self.m_currentPlayingItem) return;
            Radio radio = GetRadio();
            MusicData item = self.m_currentPlayingItem;
            // inlined Radio.IsLiked + Radio.SetLikedStatus(item, !liked)
            bool liked = Radio.__f_m_data(radio).LikedTracks.Contains(item.GUID);
            Radio.SerializedData data = Radio.__f_m_data(radio);
            Radio.SerializedData.__f_m_isDirty(data) = true;
            if (!liked)
            {
                data.LikedTracks.Add(item.GUID);
                data.ThumbsDownTracks.Remove(item.GUID);
            }
            else data.LikedTracks.Remove(item.GUID);
            if (self.m_itemTable.TryGetVisualForData(self.m_currentPlayingItem, out UIV_MusicAppItem visual))
                visual.Refresh();
            Punch(self.m_thumbsUpButton.ImageButton.RectTransform);
            self.RefreshThumbsStatus();
        }

        [Restores(MU, "EVENT_OnThumbsDown")]
        public static void EVENT_OnThumbsDown(UIMenu_PhoneApp_Music self)
        {
            if (!self.m_currentPlayingItem) return;
            Radio radio = GetRadio();
            MusicData item = self.m_currentPlayingItem;
            // inlined Radio.IsThumbsDown + SerializedData.SetThumbsDownStatus(item, !down)
            bool down = Radio.__f_m_data(radio).ThumbsDownTracks.Contains(item.GUID);
            Radio.SerializedData data = Radio.__f_m_data(radio);
            Radio.SerializedData.__f_m_isDirty(data) = true;
            if (!down)
            {
                data.ThumbsDownTracks.Add(item.GUID);
                data.LikedTracks.Remove(item.GUID);
            }
            else data.ThumbsDownTracks.Remove(item.GUID);
            if (self.m_itemTable.TryGetVisualForData(self.m_currentPlayingItem, out UIV_MusicAppItem visual))
                visual.Refresh();
            Punch(self.m_thumbsDownButton.ImageButton.RectTransform);
            self.RefreshThumbsStatus();
            radio.SkipToNext(true);
        }

        [Restores(MU, "RefreshThumbsStatus")]
        public static void RefreshThumbsStatus(UIMenu_PhoneApp_Music self)
        {
            Radio radio = GetRadio();
            bool liked = Radio.__f_m_data(radio).LikedTracks.Contains(self.m_currentPlayingItem.GUID);
            bool down = Radio.__f_m_data(radio).ThumbsDownTracks.Contains(self.m_currentPlayingItem.GUID);
            self.m_thumbsUpButton.ImageButton.m_image.enabled = liked;
            self.m_thumbsDownButton.ImageButton.SetGrayscale(!down);
        }

        [Restores(MU, "RefreshProgress")]
        public static void RefreshProgress(UIMenu_PhoneApp_Music self)
        {
            Radio radio = GetRadio();
            if (Radio.__f_m_musicSource(radio).clip)
            {
                float progress = Radio.__f_m_musicSource(radio).time / Radio.__f_m_musicSource(radio).clip.length;
                if (!self.m_nowPlayingParent)
                    self.m_nowPlayingParent = self.m_nowPlayingRect.parent as RectTransform;
                self.m_nowPlayingRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, self.m_nowPlayingParent.rect.width * progress);
            }
            else
            {
                self.m_nowPlayingRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 0f); // approx: inlined RectTransform.SetSizeWithCurrentAnchors
            }
        }
    }
}
