using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Core.Debugging;
using Core.Grids;
using Core.UI.Inventory.Modes;
using Unity.Profiling;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // ThreadedZoneContiguousCheck (+Request) (ISIL ThreadedZoneContiguousCheck*.txt + objdis): works out, on a thread-pool
    // thread, which cells of a zone cannot be removed without splitting it.
    // Fields: +0x10 m_requests, +0x18 m_activeRequest (Interlocked), +0x1C m_cancelRequests. Statics: +0x0 s_requestPool,
    // +0x8/+0x10/+0x18 profiler markers, +0x20 s_listCache, +0x28 s_queueCache, +0x30 s_visitedCache.
    // Request: +0x10 Data, +0x18 NonRemovable, +0x20 Callback.
    public static class R8InvRestZoneCheck {
        const string T = "Core.UI.Inventory.Modes.ThreadedZoneContiguousCheck";
        const string R = "Core.UI.Inventory.Modes.ThreadedZoneContiguousCheck/Request";

        // ---------------- Request ----------------

        [Restores(R, ".ctor")]
        public static void Request_Ctor(ThreadedZoneContiguousCheck.Request self, List<Vector2Int> a_data, Action<List<Vector2Int>> a_callback) {
            self.Data = new List<Vector2Int>();
            self.NonRemovable = new List<Vector2Int>();
            self.Set(a_data, a_callback);
        }

        [Restores(R, "Set")]
        public static void Request_Set(ThreadedZoneContiguousCheck.Request self, List<Vector2Int> a_data, Action<List<Vector2Int>> a_callback) {
            self.Data.AddRange(a_data);
            self.Callback = a_callback;
        }

        [Restores(R, "OnReturn")]
        public static void Request_OnReturn(ThreadedZoneContiguousCheck.Request self) {
            self.Callback = null;
            self.Data.Clear();
            self.NonRemovable.Clear();
        }

        // ---------------- ThreadedZoneContiguousCheck ----------------

        [Restores(T, ".cctor")]
        public static void Cctor() {
            ThreadedZoneContiguousCheck.s_requestPool = new Stack<ThreadedZoneContiguousCheck.Request>();
            ThreadedZoneContiguousCheck.s_CalculateNonRemovableCells = new ProfilerMarker("CalculateNonRemovableCells");
            ThreadedZoneContiguousCheck.s_Dispose = new ProfilerMarker("Dispose");
            ThreadedZoneContiguousCheck.s_Calculate = new ProfilerMarker("Calculate");
            ThreadedZoneContiguousCheck.s_listCache = new List<Vector2Int>();
            ThreadedZoneContiguousCheck.s_queueCache = new List<Vector2Int>();
            ThreadedZoneContiguousCheck.s_visitedCache = new HashSet<Vector2Int>();
        }

        [Restores(T, ".ctor")]
        public static void Ctor(ThreadedZoneContiguousCheck self) {
            // native body is empty (ret)
        }

        [Restores(T, "get_HasActiveRequest")]
        public static bool get_HasActiveRequest(ThreadedZoneContiguousCheck self) {
            if (self.m_requests == null) return false;
            return !self.m_requests.IsEmpty;
        }

        [Restores(T, "GetRequest")]
        public static ThreadedZoneContiguousCheck.Request GetRequest(List<Vector2Int> a_data, Action<List<Vector2Int>> a_callback) {
            if (ThreadedZoneContiguousCheck.s_requestPool.TryPop(out ThreadedZoneContiguousCheck.Request request)) {
                request.Set(a_data, a_callback);
                return request;
            }
            return new ThreadedZoneContiguousCheck.Request(a_data, a_callback);
        }

        [Restores(T, "ReturnRequest")]
        public static void ReturnRequest(ThreadedZoneContiguousCheck.Request a_request) {
            // Inlined Request.OnReturn.
            a_request.Callback = null;
            a_request.Data.Clear();
            a_request.NonRemovable.Clear();
            ThreadedZoneContiguousCheck.s_requestPool.Push(a_request);
        }

        [Restores(T, "CalculateNonRemovableCells")]
        public static void CalculateNonRemovableCells(ThreadedZoneContiguousCheck self, List<Vector2Int> a_points, Action<List<Vector2Int>> a_callback) {
            using (ThreadedZoneContiguousCheck.s_CalculateNonRemovableCells.Auto()) {
                if (self.m_cancelRequests) return;
                ThreadedZoneContiguousCheck.Request request = ThreadedZoneContiguousCheck.GetRequest(a_points, a_callback);
                if (self.m_requests == null) {
                    self.m_requests = new ConcurrentQueue<ThreadedZoneContiguousCheck.Request>();
                    ThreadPool.QueueUserWorkItem(new WaitCallback(self.ProcessRequest));
                }
                Interlocked.Increment(ref self.m_activeRequest);
                self.m_requests.Enqueue(request);
            }
        }

        [Restores(T, "Dispose")]
        public static void Dispose(ThreadedZoneContiguousCheck self) {
            using (ThreadedZoneContiguousCheck.s_Dispose.Auto()) {
                if (self.m_requests == null) return;
                self.m_cancelRequests = true;
                while (!self.m_requests.IsEmpty) {
                    if (!self.m_requests.TryDequeue(out ThreadedZoneContiguousCheck.Request request)) continue;
                    request.OnReturn();
                    ThreadedZoneContiguousCheck.s_requestPool.Push(request);
                    Interlocked.Decrement(ref self.m_activeRequest);
                }
                while (Interlocked.CompareExchange(ref self.m_activeRequest, 0, 0) >= 1)
                    Thread.Sleep(1); // approx: native inlines the runtime sleep call; the 1 ms argument is read from the inlined code
                self.m_cancelRequests = false;
            }
        }

        [Restores(T, "ProcessRequest")]
        public static void ProcessRequest(ThreadedZoneContiguousCheck self, object a_obj) {
            while (true) {
                if (!self.m_requests.TryDequeue(out ThreadedZoneContiguousCheck.Request request)) {
                    Thread.Sleep(1);
                    continue;
                }
                try {
                    if (self.Calculate(ref request)) request.Callback?.Invoke(request.NonRemovable);
                } catch (Exception e) {
                    Log.Error((object)"Error", (UnityEngine.Object)null);
                    Debug.LogException(e);
                } finally {
                    ThreadedZoneContiguousCheck.ReturnRequest(request);
                    Interlocked.Decrement(ref self.m_activeRequest);
                }
            }
        }

        [Restores(T, "Calculate")]
        public static bool Calculate(ThreadedZoneContiguousCheck self, ref ThreadedZoneContiguousCheck.Request a_result) {
            using (ThreadedZoneContiguousCheck.s_Calculate.Auto()) {
                for (int i = 0; i < a_result.Data.Count; i++) {
                    if (self.m_cancelRequests) return false;
                    Vector2Int removed = a_result.Data[i];
                    List<Vector2Int> data = a_result.Data;
                    if (data == null || data.Count == 0 || data.Count == 1) continue;
                    List<Vector2Int> remaining = ThreadedZoneContiguousCheck.s_listCache;
                    remaining.Clear();
                    for (int j = 0; j < a_result.Data.Count; j++) {
                        if (i == j) continue;
                        ThreadedZoneContiguousCheck.s_listCache.Add(a_result.Data[j]);
                    }
                    ThreadedZoneContiguousCheck.s_queueCache.Clear();
                    ThreadedZoneContiguousCheck.s_visitedCache.Clear();
                    ThreadedZoneContiguousCheck.s_queueCache.Add(ThreadedZoneContiguousCheck.s_listCache[0]);
                    ThreadedZoneContiguousCheck.s_visitedCache.Add(ThreadedZoneContiguousCheck.s_listCache[0]);
                    while (ThreadedZoneContiguousCheck.s_queueCache.Count > 0) {
                        if (self.m_cancelRequests) return false;
                        Vector2Int current = ThreadedZoneContiguousCheck.s_queueCache[0];
                        ThreadedZoneContiguousCheck.s_queueCache.RemoveAt(0);
                        Vector2Int[] directions = GridHelper.Directions_NoDiagonal;
                        for (int d = 0; d < directions.Length; d++) {
                            Vector2Int neighbour = current + directions[d];
                            if (!ThreadedZoneContiguousCheck.s_listCache.Contains(neighbour)) continue;
                            if (ThreadedZoneContiguousCheck.s_visitedCache.Contains(neighbour)) continue;
                            ThreadedZoneContiguousCheck.s_queueCache.Add(neighbour);
                            ThreadedZoneContiguousCheck.s_visitedCache.Add(neighbour);
                        }
                    }
                    if (ThreadedZoneContiguousCheck.s_visitedCache.Count != ThreadedZoneContiguousCheck.s_listCache.Count)
                        a_result.NonRemovable.Add(removed);
                }
                return true;
            }
        }

        [Restores(T, "TryGetContiguousWhenRemoved")]
        public static bool TryGetContiguousWhenRemoved(ThreadedZoneContiguousCheck self, Vector2Int a_cellRefCoordinates, out bool a_o) {
            a_o = false;
            return false;
        }
    }
}
