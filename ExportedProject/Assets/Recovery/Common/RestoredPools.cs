using System;
using System.Collections.Generic;
using System.Reflection;

namespace GGT.Recovery.Common {
    // Thread-safe object pools (LockedObjectPool<T> and the ThreadSafe*Pool wrappers). Every body and the static
    // s_pool initialisers are placeholders in the baseline DLL; the native pools are a locked Stack<T> with
    // create / onGet / onRelease / onDestroy callbacks, and the collection pools Clear() on release.
    public static class RestoredPools {
        // Stack<T> cannot be named from GGT.Recovery (CS7069), so the _stack field is driven through reflection.
        static class StackOps<T> where T : class {
            public static readonly FieldInfo Field = typeof(LockedObjectPool<T>).GetField("_stack", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            public static readonly PropertyInfo CountProp = Field.FieldType.GetProperty("Count");
            public static readonly MethodInfo Push = Field.FieldType.GetMethod("Push");
            public static readonly MethodInfo Pop = Field.FieldType.GetMethod("Pop");

            public static object Get(LockedObjectPool<T> pool) {
                var stack = Field.GetValue(pool);
                if (stack == null) { stack = Activator.CreateInstance(Field.FieldType); Field.SetValue(pool, stack); }
                return stack;
            }
            public static int Count(LockedObjectPool<T> pool) => (int)CountProp.GetValue(Get(pool));
        }

        static object Lock<T>(LockedObjectPool<T> self) where T : class {
            ref var gate = ref LockedObjectPool<T>.__f__lock(self);
            return gate ??= new object();
        }

        [Restores("LockedObjectPool`1", ".ctor")]
        public static void LockedObjectPool_Ctor<T>(LockedObjectPool<T> self, Func<T> createFunc, Action<T> actionOnGet, Action<T> actionOnRelease,
            Action<T> actionOnDestroy, int initialCapacity, int maxSize, bool collectionCheck) where T : class {
            if (createFunc == null) throw new ArgumentNullException(nameof(createFunc));
            if (maxSize <= 0) throw new ArgumentException("Max size must be greater than 0", nameof(maxSize));
            LockedObjectPool<T>.__f__lock(self) = new object();
            StackOps<T>.Field.SetValue(self, Activator.CreateInstance(StackOps<T>.Field.FieldType, initialCapacity));
            LockedObjectPool<T>.__f__create(self) = createFunc;
            LockedObjectPool<T>.__f__onGet(self) = actionOnGet;
            LockedObjectPool<T>.__f__onRelease(self) = actionOnRelease;
            LockedObjectPool<T>.__f__onDestroy(self) = actionOnDestroy;
            LockedObjectPool<T>.__f__maxSize(self) = maxSize;
        }

        [Restores("LockedObjectPool`1", "get_Count")]
        public static int LockedObjectPool_Count<T>(LockedObjectPool<T> self) where T : class {
            lock (Lock(self)) return StackOps<T>.Count(self);
        }

        [Restores("LockedObjectPool`1", "Get")]
        public static T LockedObjectPool_Get<T>(LockedObjectPool<T> self) where T : class {
            T value;
            lock (Lock(self)) {
                value = StackOps<T>.Count(self) > 0
                    ? (T)StackOps<T>.Pop.Invoke(StackOps<T>.Get(self), null)
                    : LockedObjectPool<T>.__f__create(self)();
            }
            LockedObjectPool<T>.__f__onGet(self)?.Invoke(value);
            return value;
        }

        [Restores("LockedObjectPool`1", "Get")]
        public static LockedObjectPool<T>.PooledObject LockedObjectPool_GetPooled<T>(LockedObjectPool<T> self, out T value) where T : class {
            value = LockedObjectPool_Get(self);
            return new LockedObjectPool<T>.PooledObject(self, value);
        }

        [Restores("LockedObjectPool`1", "Release")]
        public static void LockedObjectPool_Release<T>(LockedObjectPool<T> self, T element) where T : class {
            if (element == null) return;
            LockedObjectPool<T>.__f__onRelease(self)?.Invoke(element);
            lock (Lock(self)) {
                if (StackOps<T>.Count(self) < LockedObjectPool<T>.__f__maxSize(self)) {
                    StackOps<T>.Push.Invoke(StackOps<T>.Get(self), new object[] { element });
                    return;
                }
            }
            LockedObjectPool<T>.__f__onDestroy(self)?.Invoke(element);
        }

        [Restores("LockedObjectPool`1/PooledObject", ".ctor")]
        public static void PooledObject_Ctor<T>(ref LockedObjectPool<T>.PooledObject self, LockedObjectPool<T> pool, T value) where T : class {
            LockedObjectPool<T>.PooledObject.__f__pool(ref self) = pool;
            // Value is a public readonly field: set it on a boxed copy.
            object boxed = self;
            typeof(LockedObjectPool<T>.PooledObject).GetField("Value").SetValue(boxed, value);
            self = (LockedObjectPool<T>.PooledObject)boxed;
        }

        [Restores("LockedObjectPool`1/PooledObject", "Dispose")]
        public static void PooledObject_Dispose<T>(ref LockedObjectPool<T>.PooledObject self) where T : class =>
            LockedObjectPool<T>.PooledObject.__f__pool(ref self)?.Release(self.Value);

        // ---------------- collection pools ----------------
        static LockedObjectPool<TCollection> CollectionPool<TCollection, TItem>() where TCollection : class, ICollection<TItem>, new() {
            ref var pool = ref ThreadSafeCollectionPool<TCollection, TItem>.__f_s_pool();
            return pool ??= new LockedObjectPool<TCollection>(() => new TCollection(), null, c => c.Clear(), null, 0, 1024, false);
        }

        [Restores("ThreadSafeCollectionPool`2", "Get")]
        public static TCollection CollectionPool_Get<TCollection, TItem>() where TCollection : class, ICollection<TItem>, new() =>
            CollectionPool<TCollection, TItem>().Get();

        [Restores("ThreadSafeCollectionPool`2", "Get")]
        public static LockedObjectPool<TCollection>.PooledObject CollectionPool_GetPooled<TCollection, TItem>(out TCollection value) where TCollection : class, ICollection<TItem>, new() =>
            CollectionPool<TCollection, TItem>().Get(out value);

        [Restores("ThreadSafeCollectionPool`2", "Release")]
        public static void CollectionPool_Release<TCollection, TItem>(TCollection toRelease) where TCollection : class, ICollection<TItem>, new() =>
            CollectionPool<TCollection, TItem>().Release(toRelease);

        [Restores("ThreadSafeListPool`1", "Get")]
        public static List<T> ListPool_Get<T>() => ThreadSafeCollectionPool<List<T>, T>.Get();

        [Restores("ThreadSafeListPool`1", "Get")]
        public static LockedObjectPool<List<T>>.PooledObject ListPool_GetPooled<T>(out List<T> value) => ThreadSafeCollectionPool<List<T>, T>.Get(out value);

        [Restores("ThreadSafeListPool`1", "Release")]
        public static void ListPool_Release<T>(List<T> toRelease) => ThreadSafeCollectionPool<List<T>, T>.Release(toRelease);

        [Restores("ThreadSafeHashSetPool`1", "Get")]
        public static HashSet<T> HashSetPool_Get<T>() => ThreadSafeCollectionPool<HashSet<T>, T>.Get();

        [Restores("ThreadSafeHashSetPool`1", "Get")]
        public static LockedObjectPool<HashSet<T>>.PooledObject HashSetPool_GetPooled<T>(out HashSet<T> value) => ThreadSafeCollectionPool<HashSet<T>, T>.Get(out value);

        [Restores("ThreadSafeHashSetPool`1", "Release")]
        public static void HashSetPool_Release<T>(HashSet<T> toRelease) => ThreadSafeCollectionPool<HashSet<T>, T>.Release(toRelease);

        static LockedObjectPool<Dictionary<TKey, TValue>> DictionaryPool<TKey, TValue>() {
            ref var pool = ref ThreadSafeDictionaryPool<TKey, TValue>.__f_s_pool();
            return pool ??= new LockedObjectPool<Dictionary<TKey, TValue>>(() => new Dictionary<TKey, TValue>(), null, d => d.Clear(), null, 0, 1024, false);
        }

        [Restores("ThreadSafeDictionaryPool`2", "Get")]
        public static Dictionary<TKey, TValue> DictionaryPool_Get<TKey, TValue>() => DictionaryPool<TKey, TValue>().Get();

        [Restores("ThreadSafeDictionaryPool`2", "Get")]
        public static LockedObjectPool<Dictionary<TKey, TValue>>.PooledObject DictionaryPool_GetPooled<TKey, TValue>(out Dictionary<TKey, TValue> value) =>
            DictionaryPool<TKey, TValue>().Get(out value);

        [Restores("ThreadSafeDictionaryPool`2", "Release")]
        public static void DictionaryPool_Release<TKey, TValue>(Dictionary<TKey, TValue> toRelease) => DictionaryPool<TKey, TValue>().Release(toRelease);
    }
}
