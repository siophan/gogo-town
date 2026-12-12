using Core.Visuals.Types;
using UnityEngine;

namespace GGT.Recovery.Common {
    // Editor only. The item-sorting worker (VisualItemSorting.StorageCachedInfo.ProcessThread) is a ThreadPool
    // loop that natively ends when the player returns to the front end or when the process exits. Stopping
    // Play in the Editor does neither, so the loop kept spinning in edit mode and the next domain reload had
    // to abort it; its catch block then logged from the dying thread while the domain was unloading.
    // Ask it to finish when Play stops. (PathFindingManager's worker is already stopped by the quit path.)
    static class PlayModeWorkerShutdown {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register() {
            Application.quitting -= StopWorkers;
            Application.quitting += StopWorkers;
        }

        static void StopWorkers() => VisualItemSorting.StorageCachedInfo.OnExit();
    }
}
