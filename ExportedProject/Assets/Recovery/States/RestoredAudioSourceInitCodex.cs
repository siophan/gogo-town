using System.Collections.Generic;
using Core.Audio;
using Core.Cameras;
using Core.Managers;
using Core.Networking;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredAudioSourceInitCodex
    {
        [Restores("Core.Audio.AudioManager", ".ctor")]
        public static void Construct(AudioManager self)
        {
            self.m_musicFadeInTime = 1f;
            self.m_musicFadeOutTime = 1f;
            self.m_musicCrossfadeOutTime = 1.5f;
            self.m_musicCrossfadeInTime = 2f;
            self.m_activeEvents = new List<AudioManager.AudioEvent>();
            self.m_pooledAO = new List<AudioManager.AudioObject>();
            self.m_activeAO = new List<AudioManager.AudioObject>();
            self.m_availableAmbientSources = new Stack<AudioSource>();
            self.m_activeAmbientSources = new List<AudioSource>();
            self.TriggerActor = new NetworkCallback<int, Vector3, SoundData>(
                (NetworkMessage.MessageType)106, NetworkSerializers.Int,
                NetworkSerializers.Vec3, new NetworkValue_SO<SoundData>());
            self.TriggerPositional = new NetworkCallback<Vector3, SoundData, bool, bool>(
                (NetworkMessage.MessageType)108, NetworkSerializers.Vec3,
                new NetworkValue_SO<SoundData>(), NetworkSerializers.Bool, NetworkSerializers.Bool);
            self.TriggerGlobal = new NetworkCallback<SoundData, bool, bool>(
                (NetworkMessage.MessageType)107, new NetworkValue_SO<SoundData>(),
                NetworkSerializers.Bool, NetworkSerializers.Bool);
            self.OnMusicChanged = new Callback<MusicData>();
            self.OnQueueChanged = new Callback();
            self.m_ambientUpdateCells = new int[AudioManager.s_ambientSkipStride];
            self.cachedSoundVolume = 1f;
            self.cachedMusicVolume = 1f;
            self.maxAmbienceSources = 5;
            self.ambienceStack = new Dictionary<SoundData_Ambience, AudioManager.AmbienceData>();
            self.ambienceKeyList = new List<SoundData_Ambience>();
        }

        [Restores("Core.Audio.AudioManager", "InitInternal")]
        public static void Init(AudioManager self)
        {
            SingletonManager<AudioManager>.Instance = self;
            self.CreateSources();
            CameraManager.Instance.OnActiveCameraMove.AddListener(self.PostCameraUpdate);
        }

        [Restores("Core.Audio.AudioManager", "CreateSources")]
        public static void CreateSources(AudioManager self)
        {
            var listener = Object.Instantiate(self.listenerPrefab, Vector3.zero, Quaternion.identity);
            listener.name = "MasterAudioListener";
            Object.DontDestroyOnLoad(listener);
            self.m_masterListener = listener.GetComponent<AudioListenerPosition>();
            self.m_masterListener.Init();

            var poolTemplate = Object.Instantiate(self.m_audioPoolPrefabPrefab);
            var templateSource = poolTemplate.GetComponent<AudioSource>();
            templateSource.dopplerLevel = 0f;
            templateSource.spatialBlend = AudioManager.s_defaultSpatialBlend;
            templateSource.outputAudioMixerGroup = self.gameSoundMixerGroup;
            for (int i = 0; i < AudioManager.s_audioPoolNum; i++)
            {
                var instance = Object.Instantiate(poolTemplate);
                instance.transform.SetParent(self.transform, true);
                instance.name = "AudioPool_" + i;
                var audioObject = new AudioManager.AudioObject(instance.GetComponent<AudioSource>());
                audioObject.Reset();
                self.m_pooledAO.Add(audioObject);
            }

            var music = new GameObject("MusicPlayer");
            music.transform.SetParent(self.transform, true);
            self.m_musicAudioSource = music.AddComponent<AudioSource>();
            self.m_musicAudioSource.spatialBlend = 0f;
            self.m_musicAudioSource.spread = 0f;
            self.m_musicAudioSource.outputAudioMixerGroup = self.musicMixerGroup;

            self.m_availableAmbientSources = new Stack<AudioSource>(self.maxAmbienceSources);
            for (int i = 0; i < self.maxAmbienceSources; i++)
            {
                var ambience = new GameObject("AmbienceSource_" + i);
                ambience.transform.SetParent(self.transform, true);
                var source = ambience.AddComponent<AudioSource>();
                source.spatialBlend = 0f;
                source.spread = 0f;
                source.loop = true;
                source.volume = 0f;
                source.outputAudioMixerGroup = self.gameSoundMixerGroup;
                self.m_availableAmbientSources.Push(source);
            }

            Object.Destroy(poolTemplate);
            self.m_radio = new Radio();
            self.m_radio.InitRadio(self.m_radioStationsData, self.m_musicAudioSource);
        }
    }
}
