using System.Collections.Generic;
using System.Text;
using Core.Profiling;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par7, area "utils" (part C): Core.Profiling.GetProfilerStats, Unity.Collections.NativeCollectionExtensions.
    // Translated from Ghidra pseudocode / ISIL of the native code.
    public static class P7UtilsC {
        const string NCE = "Unity.Collections.NativeCollectionExtensions";

        [Restores("Core.Profiling.GetProfilerStats", "EnumerateProfilerStats")]
        public static void GetProfilerStats_EnumerateProfilerStats() {
            List<ProfilerRecorderHandle> handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            List<GetProfilerStats.StatInfo> stats = new List<GetProfilerStats.StatInfo>(handles.Count);
            foreach (ProfilerRecorderHandle handle in handles) {
                ProfilerRecorderDescription desc = ProfilerRecorderHandle.GetDescription(handle);
                GetProfilerStats.StatInfo info = new GetProfilerStats.StatInfo {
                    Cat = desc.Category,
                    Name = desc.Name,
                    Unit = desc.UnitType
                };
                stats.Add(info);
            }
            stats.Sort((a, b) => {
                int result = string.Compare(a.Cat.Name, b.Cat.Name);
                if (result != 0) return result;
                return string.Compare(a.Name, b.Name);
            });
            StringBuilder sb = new StringBuilder("Available stats:\n");
            foreach (GetProfilerStats.StatInfo s in stats) {
                sb.AppendLine(string.Format("{0}\t\t - {1}\t\t - {2}", s.Cat.Name, s.Name, s.Unit));
            }
            GUIUtility.systemCopyBuffer = sb.ToString();
        }

        [Restores(NCE, "GetKeyArrayNoAlloc")]
        public static unsafe int NativeCollectionExtensions_GetKeyArrayNoAlloc<TKey>(ref UnsafeParallelHashMapBucketData a_bucketData, TKey[] a_result, int a_startingOffset) where TKey : struct {
            int written = 0;
            int visited = 0;
            for (int bucket = 0; bucket <= a_bucketData.bucketCapacityMask && written < a_result.Length; bucket++) {
                for (int entry = ((int*)a_bucketData.buckets)[bucket]; entry != -1; entry = ((int*)a_bucketData.next)[entry]) {
                    if (visited >= a_startingOffset) {
                        a_result[written++] = UnsafeUtility.ReadArrayElement<TKey>(a_bucketData.keys, entry);
                    }
                    visited++;
                }
            }
            return written;
        }

        [Restores(NCE, "GetKeyArrayNoAlloc")]
        public static int NativeCollectionExtensions_GetKeyArrayNoAlloc<TKey>(NativeParallelHashMap<int, int> a_map, TKey[] a_result, int a_startingOffset) where TKey : struct {
            UnsafeParallelHashMapBucketData bucketData = a_map.GetUnsafeBucketData();
            return NativeCollectionExtensions.GetKeyArrayNoAlloc(ref bucketData, a_result, a_startingOffset);
        }
    }
}
