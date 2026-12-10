using System.Collections.Generic;
using Core.Managers.Common;

namespace GGT.Recovery.States
{
    public static class RestoredAudioWeatherInitializationCodex
    {
        [Restores("Core.Managers.Common.EnviroManager", ".ctor")]
        public static void Construct(EnviroManager self)
        {
            self.m_weatherStack = new List<EnviroManager.WeatherState>();
        }
    }
}
