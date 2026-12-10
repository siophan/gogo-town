using System;
using Core.Audio;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredAmbientStatePoolCodex
    {
        [Restores("Core.Audio.AudioManager", "PrepAmbienceData")]
        public static void Prepare(AudioManager self)
        {
            if (self.m_ambientSkipIndex != 0)
                return;

            foreach (var entry in self.ambienceStack)
            {
                var data = entry.Value;
                data.m_subPrevTemporalSumWeight = data.m_prevTemporalSumWeight;
                data.m_prevTemporalSumWeight = data.m_temporalSumWeight;
                data.m_temporalSumWeight = 0f;
            }
        }

        [Restores("Core.Audio.AudioManager", "CrossNormalizeAmbienceData")]
        public static float Normalize(AudioManager self)
        {
            float total = 1f;
            foreach (var entry in self.ambienceStack)
                total += entry.Value.m_currentWeight;
            return 1f / total;
        }

        [Restores("Core.Audio.AudioManager", "SetAmbienceData")]
        public static void Accumulate(AudioManager self, SoundData_Ambience ambience, float weight)
        {
            if (!ambience)
                return;

            if (self.ambienceStack.TryGetValue(ambience, out var data))
            {
                data.m_temporalSumWeight = weight + data.m_temporalSumWeight;
                return;
            }

            data = new AudioManager.AmbienceData
            {
                m_prevTemporalSumWeight = weight,
                m_subPrevTemporalSumWeight = weight,
                m_temporalSumWeight = weight,
                m_currentWeight = 0f,
                m_isPriority = true
            };
            self.ambienceStack.Add(ambience, data);
        }

        [Restores("Core.Audio.AudioManager", "GetAmbientSource")]
        public static AudioSource Rent(AudioManager self)
        {
            var available = self.m_availableAmbientSources;
            if (available.Count == 0)
                return null;

            var source = available.Pop();
            self.m_activeAmbientSources.Add(source);
            return source;
        }

        [Restores("Core.Audio.AudioManager", "ReturnAmbientSource")]
        public static void Return(AudioManager self, AudioSource source)
        {
            bool wasActive = self.m_activeAmbientSources.Remove(source);
            if (ReferenceEquals(source, null))
                throw new NullReferenceException();
            if (!wasActive)
                Core.Debugging.Log.Error("Attempting to return Non active ambient source: " + source.name);

            // Native continues after the diagnostic, including duplicate returns.
            source.Stop();
            self.m_availableAmbientSources.Push(source);
        }
    }
}
