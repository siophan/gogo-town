using System;
using System.Collections.Generic;
using Core.Actors.Debugging;
using Core.Audio;
using Core.Managers;
using UnityEngine;

namespace GGT.Recovery.States
{
    // par7 dbgwin3: AudioDebugWindow (IMGUI).
    public static class P7DbgWin3B
    {
        [Restores("Core.Actors.Debugging.AudioDebugWindow", "SetInspectAudio")]
        public static void AudioDebugWindow_SetInspectAudio(AudioDebugWindow self, AudioManager.AudioObject a_ao)
        {
            AudioDebugWindow.__f_inspectAudioRowToColumn(self).Clear();
            List<string[]> rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            if (a_ao == null)
            {
                rows.Add(new string[] { "State:", "NULL" });
                return;
            }
            rows.Add(new string[] { "AudioObject:" });

            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            string[] row = new string[2];
            row[0] = "State:";
            string state;
            if (a_ao.m_audioSource != null)
                state = a_ao.m_audioSource.isPlaying ? "Playing" : "Stopped/Paused";
            else
                state = "AudioSource == NULL";
            row[1] = state;
            rows.Add(row);

            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            row = new string[2];
            row[0] = "Transform:";
            string transform;
            if (a_ao.m_transform != null)
                transform = string.Format("{0}\n({1})", a_ao.m_transform.gameObject.name, a_ao.m_transform.position);
            else
                transform = "None";
            row[1] = transform;
            rows.Add(row);

            if (!(a_ao.m_audioSource != null))
                return;

            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            rows.Add(new string[] { "AudioSource params:" });
            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            rows.Add(new string[] { "Virtual:", a_ao.m_audioSource.isVirtual.ToString() });
            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            rows.Add(new string[] { "Loop:", string.Format("{0}", a_ao.m_audioSource.loop) });
            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            rows.Add(new string[] { "Volume:", string.Format("{0}", a_ao.m_audioSource.volume) });
            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            rows.Add(new string[] { "Mute:", string.Format("{0}", a_ao.m_audioSource.mute) });
            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            rows.Add(new string[] { "Pitch:", string.Format("{0}", a_ao.m_audioSource.pitch) });
            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            rows.Add(new string[] { "Doppler:", string.Format("{0}", a_ao.m_audioSource.dopplerLevel) });
            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            rows.Add(new string[] { "GamePad Speaker:", "NOT SUPPORTED" });
            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            rows.Add(new string[] { "Mixer:", string.Format("{0}", a_ao.m_audioSource.outputAudioMixerGroup) });
            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            rows.Add(new string[] { "Clip Info:" });

            AudioClip clip = a_ao.m_audioSource.clip;
            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            if (!(clip != null))
            {
                rows.Add(new string[] { "Clip:", "NULL" });
                return;
            }
            rows.Add(new string[] { "Clip:", clip.name });
            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            rows.Add(new string[] { "Load State:", clip.loadState.ToString() });
            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            rows.Add(new string[] { "Load Type:", clip.loadType.ToString() });
            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            rows.Add(new string[] { "Load In Background:", clip.loadInBackground.ToString() });
            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            rows.Add(new string[] { "Time/Length:", string.Format("{0} / {1}", a_ao.m_audioSource.time, clip.length) });
            rows = AudioDebugWindow.__f_inspectAudioRowToColumn(self);
            rows.Add(new string[] { "Channels:", clip.channels.ToString() });
        }
        [Restores("Core.Actors.Debugging.AudioDebugWindow", "Draw")]
        public static void AudioDebugWindow_Draw(AudioDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
            AudioDebugWindow.__f_m_listScrollPosition(self) = GUILayout.BeginScrollView(AudioDebugWindow.__f_m_listScrollPosition(self), Array.Empty<GUILayoutOption>());
            if (SingletonManager<AudioManager>.Instance != null)
            {
                // ---------------------------------------------------------------- sound pool
                if (global::Core.Utils.GUIHelper.GUILayoutDrawFoldout("Sound pool", ref AudioDebugWindow.__f_m_foldOutSoundPool(self)))
                {
                    List<AudioManager.AudioEvent> activeEvents = SingletonManager<AudioManager>.Instance.m_activeEvents;
                    List<AudioManager.AudioObject> pooled = SingletonManager<AudioManager>.Instance.m_pooledAO;
                    List<AudioManager.AudioObject> active = SingletonManager<AudioManager>.Instance.m_activeAO;
                    GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
                    GUILayout.BeginVertical("box", new GUILayoutOption[] { GUILayout.Width(512f), GUILayout.ExpandHeight(true) });
                    GUILayout.Label("Sound Pool Overview:", "SubHeader", Array.Empty<GUILayoutOption>());
                    if (global::Core.Utils.GUIHelper.GUILayoutDrawFoldout(string.Format("In-flight Audio Events: <color=red>{0}</color>", activeEvents.Count), ref AudioDebugWindow.__f_m_foldOutSoundPoolEvents(self)))
                    {
                        for (int i = 0; i < activeEvents.Count; i++)
                        {
                            AudioClip clip = AudioManager.AudioEvent.__f_m_clip(activeEvents[i]);
                            GUILayout.BeginHorizontal(global::Core.Utils.GUIStyleHelper.GetStyle("SolidBoxBlack"), Array.Empty<GUILayoutOption>());
                            GUILayout.Box(clip != null ? clip.name : "NULL clip", Array.Empty<GUILayoutOption>());
                            string state;
                            if (AudioManager.AudioEvent.__f_m_pauseState(activeEvents[i]))
                                state = AudioDebugWindow.__f_string_paused();
                            else if (activeEvents[i].IsActivelyPlaying())
                                state = AudioDebugWindow.__f_string_isPlaying();
                            else
                                state = AudioDebugWindow.__f_string_notPlaying();
                            GUILayout.Box(state, Array.Empty<GUILayoutOption>());
                            GUILayout.EndHorizontal();
                        }
                    }
                    GUILayout.Label(string.Format("Pooled Audio Objects: <color=red>{0}</color>", pooled.Count), Array.Empty<GUILayoutOption>());
                    if (global::Core.Utils.GUIHelper.GUILayoutDrawFoldout(string.Format("Active Audio Objects: <color=red>{0}</color>", active.Count), ref AudioDebugWindow.__f_m_foldOutSoundPoolAudioObjects(self)))
                    {
                        for (int i = 0; i < active.Count; i++)
                        {
                            AudioManager.AudioObject ao = active[i];
                            GUILayout.BeginHorizontal(global::Core.Utils.GUIStyleHelper.GetStyle("SolidBoxBlack"), Array.Empty<GUILayoutOption>()); // approx: inlined as BeginHorizontal(GUIContent.none, style, options)
                            string clipName;
                            if (ao.m_audioSource != null && !(ao.m_audioSource.clip == null))
                                clipName = ao.m_audioSource.clip.name;
                            else
                                clipName = "NULL";
                            GUILayout.Box(clipName, Array.Empty<GUILayoutOption>());
                            string state;
                            if (ao.m_audioSource != null && ao.m_audioSource.isPlaying)
                                state = AudioDebugWindow.__f_string_isPlaying();
                            else
                                state = AudioDebugWindow.__f_string_notPlaying();
                            GUILayout.Box(state, Array.Empty<GUILayoutOption>());
                            if (GUILayout.Button(">>", new GUILayoutOption[] { GUILayout.Width(24f) }))
                                self.SetInspectAudio(ao);
                            GUILayout.EndHorizontal();
                        }
                    }
                    GUILayout.FlexibleSpace();
                    GUILayout.EndVertical();

                    GUILayout.BeginVertical("box", new GUILayoutOption[] { GUILayout.ExpandHeight(false) }); // approx: inlined as BeginVertical(GUIContent.none, style, options)
                    foreach (string[] row in AudioDebugWindow.__f_inspectAudioRowToColumn(self))
                    {
                        GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
                        if (row.Length == 1)
                        {
                            GUILayout.Label(row[0], "Header", Array.Empty<GUILayoutOption>());
                        }
                        else
                        {
                            for (int i = 0; i < row.Length; i++)
                            {
                                if (i == 0)
                                    GUILayout.Label(row[0], "SubHeader", new GUILayoutOption[] { GUILayout.Width(200f) });
                                else
                                    GUILayout.Label(row[i], Array.Empty<GUILayoutOption>());
                            }
                        }
                        GUILayout.EndHorizontal();
                    }
                    GUILayout.EndVertical();
                    GUILayout.EndHorizontal();
                }

                // ---------------------------------------------------------------- music
                if (global::Core.Utils.GUIHelper.GUILayoutDrawFoldout("Music", ref AudioDebugWindow.__f_m_foldOutMusic(self)))
                {
                    GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
                    AudioManager am = SingletonManager<AudioManager>.Instance;
                    if (GUILayout.Button("Music: " + (am.bMusicDisabled ? "Disabled" : "Enabled"), Array.Empty<GUILayoutOption>()))
                    {
                        am = SingletonManager<AudioManager>.Instance;
                        am.bMusicDisabled = !am.bMusicDisabled;
                        am.SetVolumes(am.cachedSoundVolume, am.cachedMusicVolume, 1f);
                    }
                    global::Radio radio = SingletonManager<AudioManager>.Instance.m_radio;
                    if (radio != null)
                    {
                        global::Core.Audio.RadioStationBase station = radio.GetCurrentStation();
                        GUILayout.Label("Radio station: " + (station == null ? "NULL" : station.name), Array.Empty<GUILayoutOption>());
                        if (global::Radio.__f_m_activeRadioData(radio) != null)
                        {
                            GUILayout.BeginHorizontal("box", Array.Empty<GUILayoutOption>());
                            if (GUILayout.Button("►►┃", new GUILayoutOption[] { GUILayout.MaxWidth(64f) }))
                                radio.SkipToNext(true);
                            GUILayout.EndHorizontal();
                            var tracks = global::Radio.RadioData.__f_m_tracks(global::Radio.__f_m_activeRadioData(radio));
                            GUILayout.Label(tracks.Count.ToString() + " Tracks", Array.Empty<GUILayoutOption>());
                            for (int i = 0; ; i++)
                            {
                                if (i >= global::Radio.RadioData.__f_m_tracks(global::Radio.__f_m_activeRadioData(radio)).Count)
                                {
                                    GUI.color = new Color(1f, 1f, 1f, 1f);
                                    break;
                                }
                                if (global::Radio.RadioData.__f_m_currentIndex(global::Radio.__f_m_activeRadioData(radio)) == i)
                                    GUI.color = Color.yellow;
                                else
                                    GUI.color = new Color(1f, 1f, 1f, 1f);
                                var track = global::Radio.RadioData.__f_m_tracks(global::Radio.__f_m_activeRadioData(radio))[i];
                                GUILayout.Label(" - " + i.ToString() + " :: " + track.name, Array.Empty<GUILayoutOption>());
                            }
                        }
                        else
                        {
                            GUILayout.Label("ActiveRadioData: Null", Array.Empty<GUILayoutOption>());
                        }
                    }
                    GUILayout.EndVertical();
                }

                // ---------------------------------------------------------------- ambience
                if (global::Core.Utils.GUIHelper.GUILayoutDrawFoldout("Environmental Ambience", ref AudioDebugWindow.__f_m_foldOutAmbience(self)))
                {
                    Dictionary<global::Core.Audio.SoundData_Ambience, AudioManager.AmbienceData> stack = SingletonManager<AudioManager>.Instance.ambienceStack;
                    int count = stack.Count;
                    while (!(count + 1 < AudioDebugWindow.__f_ambRowToColumn(self).Count))
                        AudioDebugWindow.__f_ambRowToColumn(self).Add(new string[AudioDebugWindow.__f_ambColumnNum()]);
                    int rowIndex = 1;
                    foreach (KeyValuePair<global::Core.Audio.SoundData_Ambience, AudioManager.AmbienceData> pair in stack)
                    {
                        string[] row = AudioDebugWindow.__f_ambRowToColumn(self)[rowIndex];
                        AudioManager.AmbienceData data = pair.Value;
                        row[0] = pair.Key.name;
                        row[1] = data.m_currentWeight.ToString() + " / " + data.m_targetWeight.ToString();
                        row[2] = data.m_isPriority ? "☒" : "☐";
                        row[3] = data.HasSource() ? "☒" : "☐";
                        row[4] = data.m_spiceTick.ToString();
                        rowIndex++;
                    }
                    GUILayout.Label("Ambience: " + (stack.Count.ToString() + " entries"), Array.Empty<GUILayoutOption>());
                    float columnWidth = a_windowWidth / (float)AudioDebugWindow.__f_ambColumnNum();
                    GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>()); // approx: inlined as BeginVertical(GUIContent.none, style, options)
                    for (int r = 0; r < count + 1; r++)
                    {
                        string[] row = AudioDebugWindow.__f_ambRowToColumn(self)[r];
                        GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
                        GUIStyle style = r == 0 ? "SubHeader" : "Box";
                        for (int c = 0; c < AudioDebugWindow.__f_ambColumnNum(); c++)
                            GUILayout.Box(row[c], style, new GUILayoutOption[] { GUILayout.Width(columnWidth), GUILayout.ExpandWidth(false) });
                        GUILayout.EndHorizontal();
                    }
                    GUILayout.EndVertical();
                }
            }
            else
            {
                GUILayout.Label("NO REGISTERED AUDIOMANAGER.", Array.Empty<GUILayoutOption>());
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }
    }
}
