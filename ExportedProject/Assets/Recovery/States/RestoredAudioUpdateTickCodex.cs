using Core.Audio;
using Core.Cameras;
using Core.Calendar;
using Core.Enviro;
using Core.Grids;
using Core.Managers.Common;
using Core.Player;
using Unity.Collections;

namespace GGT.Recovery.States
{
    public static class RestoredAudioUpdateTickCodex
    {
        [Restores("Core.Audio.AudioManager", "DoUnscaledUpdate")]
        public static void UnscaledUpdate(AudioManager self, float deltaTime, float unscaledDeltaTime)
        {
            var cameras = CameraManager.Instance;
            if (!cameras || cameras.PrimaryCamera == null || TimeManager.Instance.AppTime_Paused)
                self.AudioUpdateTick();
        }

        [Restores("Core.Audio.AudioManager", "PostCameraUpdate")]
        public static void PostCameraUpdate(AudioManager self)
        {
            if (!TimeManager.Instance.AppTime_Paused)
                self.AudioUpdateTick();
        }

        [Restores("Core.Audio.AudioManager", "AudioUpdateTick")]
        public static void Tick(AudioManager self)
        {
            float deltaTime = TimeManager.Instance.AppTime_LastDelta;
            bool paused = TimeManager.Instance.AppTime_Paused;
            float pitch = TimeManager.Instance.AppTime_CurrentScale;
            if (0.2f > pitch)
                pitch = 0.2f;
            else if (pitch > 1f)
                pitch = 1f;

            self.musicAutoDuckVolume = 1f;
            self.PrepAmbienceData();
            for (int i = self.m_activeEvents.Count - 1; i >= 0; i--)
                self.m_activeEvents[i].TickInternal(ref self.musicAutoDuckVolume, deltaTime, paused, pitch);

            using (AudioManager.s_ambientUpdate.Auto())
            {
                foreach (var player in PlayerManager.Instance.ActiveLocalActors)
                {
                    var camera = player.m_cameraModule;
                    if (camera == null)
                        continue;
                    var listener = self.m_masterListener.UpdateVirtualListenerTransform(camera);
                    var worldPosition = listener.position;
                    var visibleCells = CameraGridCull.__f_m_visibleCells(PlayerCamera.__f_m_cameraGridCull(camera));
                    if (visibleCells.IsCreated && !visibleCells.IsEmpty)
                    {
                        var grids = GridManager.Instance;
                        if (!grids.m_activeGrids.TryGetValue(player.LocalId, out var grid))
                            continue;
                        var localPosition = worldPosition - grids.GetGridUnityOffset(grid);
                        bool night = CalendarManager.Instance.IsInTimeWindow(self.m_nightAudioWindow);
                        int count = visibleCells.GetKeyArraySkipPatternNoAlloc(self.m_ambientUpdateCells,
                            self.m_ambientSkipIndex, AudioManager.s_ambientSkipStride);
                        for (int i = 0; i < count; i++)
                        {
                            var cell = Grid2D<GridCell>.__f_m_cells(grid)[self.m_ambientUpdateCells[i]];
                            float x = cell.WorldPosition.x - localPosition.x;
                            float z = cell.WorldPosition.z - localPosition.z;
                            float squaredDistance = x * x + z * z;
                            float weight = 1f / (squaredDistance + squaredDistance + 1f);
                            var sound = night ? cell.Terrain.m_ambienceNight : cell.Terrain.m_ambienceDay;
                            self.SetAmbienceData(sound, weight);
                        }
                    }
                    self.m_ambientSkipIndex = (self.m_ambientSkipIndex + 1) % AudioManager.s_ambientSkipStride;
                    for (int i = self.m_activeEvents.Count - 1; i >= 0; i--)
                        self.m_activeEvents[i].CheckBestVirtualListener(player.ActorId, worldPosition, listener);
                }
            }

            for (int i = self.m_activeEvents.Count - 1; i >= 0; i--)
            {
                var audioEvent = self.m_activeEvents[i];
                if (!audioEvent.CulledByListener())
                {
                    if (audioEvent.m_assignedAudioObject != null)
                        audioEvent.UpdateAssignedAudioObject();
                    else if (self.GetAudioObject(audioEvent, out var audioObject))
                    {
                        audioEvent.BindAudioObject(audioObject);
                        audioEvent.UpdateAssignedAudioObject();
                    }
                }
                else if (audioEvent.m_assignedAudioObject != null)
                {
                    self.ReturnToPool(audioEvent.m_assignedAudioObject);
                    audioEvent.m_assignedAudioObject = null;
                }
                if (audioEvent.IsConsumed())
                {
                    if (audioEvent.m_assignedAudioObject != null)
                    {
                        self.ReturnToPool(audioEvent.m_assignedAudioObject);
                        audioEvent.m_assignedAudioObject = null;
                    }
                    self.m_activeEvents.Remove(audioEvent);
                }
            }

            if (WeatherDataSO.IsAnyPlayerOnWeatherLevel())
            {
                foreach (var weather in EnviroManager.Instance.m_weatherStack)
                {
                    if (!weather.m_boundWeatherDataSO.m_ambientWeatherSound)
                        continue;
                    float weight = weather.timer;
                    if (0f > weight)
                        weight = -weight;
                    if (0f > weight)
                        weight = 0f;
                    else if (weight > 1f)
                        weight = 1f;
                    self.SetAmbienceData(weather.m_boundWeatherDataSO.m_ambientWeatherSound, weight);
                }
            }
            self.UpdateRadio(TimeManager.Instance.AppTime_LastUnscaledDelta);
            self.ImmediateUpdateMusicVolume();
            self.UpdateAmbience(deltaTime);
        }
    }
}
