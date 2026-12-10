using System;
using System.Collections.Concurrent;
using System.Threading;
using Core.Actors;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Native evidence: UnityMainThreadDispatcher.txt and CustomPlayerLoopSystem.txt.
    // Typed static field access avoids reflection assigning readonly static queues after initialization.
    public static class RestoredDispatcherCodex {
        const string D = "UnityMainThreadDispatcher";
        [Restores(D, ".cctor")]
        public static void Construct() {
            // 0x1809E3E60: both queues are allocated; the thread id remains its zero default until Init.
            UnityMainThreadDispatcher.__f_m_executionQueue() = new ConcurrentQueue<Action>();
            UnityMainThreadDispatcher.__f_m_subscribers() = new ConcurrentQueue<IThreadDispatchSubscriber>();
        }
        [Restores("CustomPlayerLoopSystem", ".cctor")]
        public static void ConstructLoop() {
            // 0x1809E3620: independent callback containers, with no engine-loop injection here.
            CustomPlayerLoopSystem.OnBeforeEverythingUpdate = new Callback();
            CustomPlayerLoopSystem.OnPostLateUpdate = new Callback();
        }
        [Restores(D, "Init")]
        public static void Init() {
            // 0x1809E37B0: native AddListener is unconditional (repeated Init adds another listener).
            UnityMainThreadDispatcher.__f_m_mainThreadId() = Thread.CurrentThread.ManagedThreadId;
            CustomPlayerLoopSystem.OnBeforeEverythingUpdate.AddListener(UnityMainThreadDispatcher.OnUpdate);
        }
        [Restores(D, "IsMainThread")]
        public static bool IsMainThread() => Thread.CurrentThread.ManagedThreadId == UnityMainThreadDispatcher.__f_m_mainThreadId();
        [Restores(D, "Enqueue")]
        public static void Enqueue(Action action) {
            // 0x1809E3BE0: null action ignored; main-thread action runs immediately inside a logging catch.
            if (action == null) return;
            if (!UnityMainThreadDispatcher.IsMainThread()) {
                UnityMainThreadDispatcher.__f_m_executionQueue().Enqueue(action);
                return;
            }
            try { action(); } catch (Exception exception) { Debug.LogException(exception); }
        }
        [Restores(D, "Subscribe")]
        public static void Subscribe(IThreadDispatchSubscriber a_subscriber) => UnityMainThreadDispatcher.__f_m_subscribers().Enqueue(a_subscriber);
        [Restores(D, "OnUpdate")]
        public static void OnUpdate() {
            // 0x1809E3930: component changes first, drain all actions, then drain all subscribers.
            // Native loops return to TryDequeue after BOTH success and catch/log; no re-enqueue/rotation.
            ComponentManagerEvents.ProcessPendingChanges();
            while (UnityMainThreadDispatcher.__f_m_executionQueue().TryDequeue(out var action)) {
                try { action(); } catch (Exception exception) { Debug.LogException(exception); }
            }
            while (UnityMainThreadDispatcher.__f_m_subscribers().TryDequeue(out var subscriber)) {
                try { subscriber.Process(); } catch (Exception exception) { Debug.LogException(exception); }
            }
        }
    }
}
