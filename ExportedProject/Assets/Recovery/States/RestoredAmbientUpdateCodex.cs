using Core.Audio;

namespace GGT.Recovery.States
{
    public static class RestoredAmbientUpdateCodex
    {
        [Restores("Core.Audio.AudioManager", "UpdateAmbience")]
        public static void Update(AudioManager self, float deltaTime)
        {
            self.ambienceKeyList.Clear();
            float skipAlpha = (self.m_ambientSkipIndex + 1) * AudioManager.s_rcpAmbientSkipStride;
            int boundCount = 0;
            foreach (var entry in self.ambienceStack)
            {
                if (entry.Value.Tick(deltaTime, skipAlpha))
                    self.ambienceKeyList.Add(entry.Key);
                else if (entry.Value.HasSource())
                    boundCount++;
            }

            foreach (var key in self.ambienceKeyList)
            {
                if (self.ambienceStack.TryGetValue(key, out var data))
                    data.DetachBoundSource();
                self.ambienceStack.Remove(key);
            }

            if (self.ambienceStack.Count < self.maxAmbienceSources)
            {
                float normalizeFactor = self.CrossNormalizeAmbienceData();
                foreach (var entry in self.ambienceStack)
                {
                    if (!entry.Value.HasSource())
                        entry.Value.TryBindSource();
                    entry.Value.UpdateBoundSource(entry.Key, normalizeFactor);
                }
                return;
            }

            int availableCount = self.maxAmbienceSources - boundCount;
            foreach (var entry in self.ambienceStack)
                entry.Value.m_isPriority = false;

            float previousWeight = float.PositiveInfinity;
            SoundData_Ambience selectedKey = null;
            for (int i = 0; i < self.maxAmbienceSources; i++)
            {
                float bestWeight = float.NegativeInfinity;
                foreach (var entry in self.ambienceStack)
                {
                    float weight = entry.Value.m_targetWeight;
                    if (weight > bestWeight && previousWeight > weight)
                    {
                        bestWeight = weight;
                        selectedKey = entry.Key;
                    }
                }

                // The native search retains its previous key when no lower distinct weight exists.
                previousWeight = bestWeight;
                self.ambienceStack[selectedKey].m_isPriority = true;
                if (availableCount > 0 && !self.ambienceStack[selectedKey].HasSource())
                {
                    availableCount--;
                    self.ambienceStack[selectedKey].TryBindSource();
                }
            }

            float normalization = self.CrossNormalizeAmbienceData();
            foreach (var entry in self.ambienceStack)
                entry.Value.UpdateBoundSource(entry.Key, normalization);
        }
    }
}
