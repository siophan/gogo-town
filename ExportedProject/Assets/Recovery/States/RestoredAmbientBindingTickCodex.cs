using System;
using Core.Audio;
using UnityEngine;
using Data = Core.Audio.AudioManager.AmbienceData;

namespace GGT.Recovery.States
{
    public static class RestoredAmbientBindingTickCodex
    {
        private const string TypeName = "Core.Audio.AudioManager/AmbienceData";

        [Restores(TypeName, ".cctor")]
        public static void Initialize()
        {
            typeof(Data).GetField("s_ambienceFadeSpeed",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .SetValue(null, 2f / 3f);
        }

        [Restores(TypeName, "HasSource")]
        public static bool HasSource(Data self)
        {
            return self.m_boundAudioSource;
        }

        [Restores(TypeName, "BindSource")]
        public static void Bind(Data self, AudioSource source)
        {
            self.m_currentWeight = 0f;
            self.m_boundAudioSource = source;
        }

        [Restores(TypeName, "TryBindSource")]
        public static void TryBind(Data self)
        {
            var source = AudioManager.Instance.GetAmbientSource();
            self.BindSource(source);
        }

        [Restores(TypeName, "DetachBoundSource")]
        public static void Detach(Data self)
        {
            if (self.HasSource())
                AudioManager.Instance.ReturnAmbientSource(self.m_boundAudioSource);
            self.m_boundAudioSource = null;
        }

        [Restores(TypeName, "Tick")]
        public static bool Tick(Data self, float deltaTime, float skipAlpha)
        {
            self.m_spiceTick -= deltaTime;
            if (skipAlpha < 0f)
                skipAlpha = 0f;
            else if (skipAlpha > 1f)
                skipAlpha = 1f;

            float target = self.m_subPrevTemporalSumWeight
                + (self.m_prevTemporalSumWeight - self.m_subPrevTemporalSumWeight) * skipAlpha;
            self.m_targetWeight = target;
            float desired = self.m_isPriority ? Mathf.Clamp01(target) : 0f;

            // Native compares the unscaled delta before applying its fade speed.
            if (deltaTime >= Mathf.Abs(desired - self.m_currentWeight))
            {
                self.m_currentWeight = desired;
                return target <= float.Epsilon;
            }

            float direction = desired - self.m_currentWeight >= 0f ? 1f : -1f;
            self.m_currentWeight += deltaTime * Data.s_ambienceFadeSpeed * direction;
            if (!self.m_isPriority && self.m_currentWeight <= float.Epsilon)
                self.DetachBoundSource();
            return false;
        }
    }
}
