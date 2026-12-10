using Core.Actors.Modules;
using Core.Enviro;
using Core.Grids;
using Core.Level;
using Core.Managers.Common;
using Core.Player;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;

namespace GGT.Recovery.States
{
    public static class RestoredAudioTickDependenciesCodex
    {
        [Restores("Unity.Collections.NativeCollectionExtensions", "GetKeyArraySkipPatternNoAlloc")]
        public static unsafe int SampleBuckets<TKey>(ref UnsafeParallelHashMapBucketData buckets,
            TKey[] result, int offset, int stride) where TKey : struct
        {
            int capacity = result.Length;
            int visited = 0;
            int written = 0;
            for (int bucket = 0; bucket <= buckets.bucketCapacityMask && written < capacity; bucket++)
            {
                for (int entry = ((int*)buckets.buckets)[bucket]; entry != -1;
                    entry = ((int*)buckets.next)[entry])
                {
                    if (visited % stride == offset)
                        result[written++] = UnsafeUtility.ReadArrayElement<TKey>(buckets.keys, entry);
                    visited++;
                }
            }
            return written;
        }

        [Restores("Unity.Collections.NativeCollectionExtensions", "GetKeyArraySkipPatternNoAlloc")]
        public static int SampleMap<TKey>(NativeParallelHashMap<int, int> map,
            TKey[] result, int offset, int stride) where TKey : struct
        {
            var buckets = map.GetUnsafeBucketData();
            return NativeCollectionExtensions.GetKeyArraySkipPatternNoAlloc(ref buckets, result, offset, stride);
        }

        [Restores("Core.Enviro.WeatherDataSO", "IsActorOnWeatherLevel")]
        public static bool ActorOnWeatherLevel(int actorId)
        {
            if (!PositionModule.Components.TryGet(actorId, out var position))
                return false;
            if (!GridManager.Instance.TryGetLevelData(position.Level, out var level))
                return false;
            return level.m_canHaveWeather;
        }

        [Restores("Core.Enviro.WeatherDataSO", "IsAnyPlayerOnWeatherLevel")]
        public static bool AnyPlayerOnWeatherLevel()
        {
            if ((int)RuntimeManager.Instance.RuntimeState != 2)
                return false;
            foreach (int actorId in PlayerManager.Instance.ActiveActorIds)
                if (WeatherDataSO.IsActorOnWeatherLevel(actorId))
                    return true;
            return false;
        }
    }
}
