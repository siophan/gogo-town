using System;
using System.Collections.Generic;
using Core.Common;
using Core.Managers;
using Core.Platform;
using Core.Saving;
using Core.Serialization;
using Core.Utils;
using UnityEngine.Pool;

namespace GGT.Recovery.States
{
    // Core.Serialization (everything but Serializer itself) + Core.Saving: interfaces, pooling, SerializationManager generics,
    // SerializationExtensions generics and their static delegate caches, LoadSaveManager leftovers.
    public static class P4SerialRestA
    {
        const string EXT = "Core.Serialization.SerializationExtensions";
        const string MGR = "Core.Serialization.SerializationManager";
        const string POOL = "Core.Serialization.SerializationPooling/Pool`1";
        const string READ = "Core.Serialization.SerializationPooling/Read";
        const string LSM = "Core.Saving.LoadSaveManager";

        // ================================================================ interfaces (default implementations)

        // native: ret
        [Restores("Core.Serialization.IChildSerializer", "SetDefaultValues")]
        public static void IChildSerializer_SetDefaultValues(IChildSerializer self)
        {
        }

        // native: interface call ISerializableModule slot 1 (Serialize) on this
        [Restores("Core.Serialization.INetworkSerializableModule", "NetworkSerialize")]
        public static void INetworkSerializableModule_NetworkSerialize(INetworkSerializableModule self, Serializer a_serializer)
        {
            ((ISerializableModule)self).Serialize(a_serializer);
        }

        // The export gives these five managers a private, empty explicit copy of the default interface method (it shadows the
        // interface default, which no native type overrides). Four of them belong to no area of this pass; MascotManager (mgr) is left alone.
        [Restores("Core.Todo.TodoManager", "Core.Serialization.INetworkSerializableModule.NetworkSerialize")]
        public static void TodoManager_NetworkSerialize(Core.Todo.TodoManager self, Serializer a_serializer)
        {
            ((ISerializableModule)self).Serialize(a_serializer);
        }

        [Restores("Core.GameData.GameDataManager", "Core.Serialization.INetworkSerializableModule.NetworkSerialize")]
        public static void GameDataManager_NetworkSerialize(Core.GameData.GameDataManager self, Serializer a_serializer)
        {
            ((ISerializableModule)self).Serialize(a_serializer);
        }

        [Restores("Core.Calendar.CalendarManager", "Core.Serialization.INetworkSerializableModule.NetworkSerialize")]
        public static void CalendarManager_NetworkSerialize(Core.Calendar.CalendarManager self, Serializer a_serializer)
        {
            ((ISerializableModule)self).Serialize(a_serializer);
        }

        [Restores("Core.Achievements.AchievementManager", "Core.Serialization.INetworkSerializableModule.NetworkSerialize")]
        public static void AchievementManager_NetworkSerialize(Core.Achievements.AchievementManager self, Serializer a_serializer)
        {
            ((ISerializableModule)self).Serialize(a_serializer);
        }

        // ================================================================ SerializationPooling.Pool<T> / Read

        // rgctx: +64 Pool_OnCreate, +88 Pool_OnGet, +112 Pool_OnRelease, +120 Pool_OnDestroy, +128 ObjectPool<T>..ctor
        // stack args: collectionCheck = 1, defaultCapacity = 10, maxSize = 0x2710
        [Restores(POOL, ".cctor")]
        public static void Pool_Cctor<T>() where T : Serializer, new()
        {
            SerializationPooling.Pool<T>.__f_s_pool() = new ObjectPool<T>(
                new Func<T>(SerializationPooling.Pool<T>.Pool_OnCreate),
                new Action<T>(SerializationPooling.Pool<T>.Pool_OnGet),
                new Action<T>(SerializationPooling.Pool<T>.Pool_OnRelease),
                new Action<T>(SerializationPooling.Pool<T>.Pool_OnDestroy),
                true, 10, 10000);
        }

        // rgctx +0: Activator.CreateInstance<T>
        [Restores(POOL, "Pool_OnCreate")]
        public static T Pool_OnCreate<T>() where T : Serializer, new()
        {
            return Activator.CreateInstance<T>();
        }

        [Restores(POOL, "Pool_OnGet")]
        public static void Pool_OnGet<T>(T a_value) where T : Serializer, new()
        {
        }

        // m_ms (+40): vslot 33 SetLength(0), vslot 14 set_Position(0)
        [Restores(POOL, "Pool_OnRelease")]
        public static void Pool_OnRelease<T>(T a_value) where T : Serializer, new()
        {
            Serializer.__f_m_ms(a_value).SetLength(0L);
            Serializer.__f_m_ms(a_value).Position = 0L;
        }

        [Restores(POOL, "Pool_OnDestroy")]
        public static void Pool_OnDestroy<T>(T a_value) where T : Serializer, new()
        {
        }

        [Restores(POOL, "Get")]
        public static PooledObject<T> Pool_Get<T>(out T a_value) where T : Serializer, new()
        {
            // approx: inlined ObjectPool<T>.Get(out T) (a_value = pool.Get(); new PooledObject<T>(a_value, pool))
            return SerializationPooling.Pool<T>.__f_s_pool().Get(out a_value);
        }

        [Restores(READ, "Get")]
        public static SerializerNetworkRead Read_Get(byte[] a_bytes)
        {
            SerializerNetworkRead reader = SerializationPooling.Pool<SerializerNetworkRead>.__f_s_pool().Get();
            reader.Init(a_bytes);
            return reader;
        }

        [Restores(READ, "Get")]
        public static PooledObject<SerializerNetworkRead> Read_Get(byte[] a_bytes, out SerializerNetworkRead a_value)
        {
            // approx: inlined ObjectPool<T>.Get(out T)
            PooledObject<SerializerNetworkRead> pooled = SerializationPooling.Pool<SerializerNetworkRead>.__f_s_pool().Get(out a_value);
            a_value.Init(a_bytes);
            return pooled;
        }

        // ================================================================ SerializationManager generics

        // rgctx: +32 Func<T>.Invoke, +40 constrained IChildSerializer.Serialize, +48 constrained IChildSerializer.SetDefaultValues
        [Restores(MGR, "RemoveChildSerialize")]
        public static void Manager_RemoveChildSerialize<T>(SerializationManager self, Serializer a_serializer, int addedVersion, int removedVersion, ref T childSerializer, Func<T> getNew) where T : IChildSerializer
        {
            if (!a_serializer.IsReading)
                return;
            if (a_serializer.Version >= addedVersion && a_serializer.Version < removedVersion)
            {
                if (!a_serializer.BinaryReader.ReadBoolean())
                {
                    childSerializer = default(T);
                }
                else
                {
                    if (!typeof(T).IsValueType && (object)childSerializer == null)
                        childSerializer = getNew();
                    childSerializer.Serialize(a_serializer);
                }
            }
            if (!typeof(T).IsValueType && (object)childSerializer == null)
                return;
            childSerializer.SetDefaultValues();
        }

        // rgctx: <>c__13<T>.<>9__13_0 (cached Func<T> = b__13_0: new T()), then RemoveChildSerialize<T>(…, getNew)
        [Restores(MGR, "RemoveChildSerialize")]
        public static void Manager_RemoveChildSerialize<T>(SerializationManager self, Serializer a_serializer, int addedVersion, int removedVersion, ref T childSerializer) where T : IChildSerializer, new()
        {
            self.RemoveChildSerialize(a_serializer, addedVersion, removedVersion, ref childSerializer, NewCache<T>.Get);
        }

        static class NewCache<T> where T : new()
        {
            public static readonly Func<T> Get = () => new T();
        }

        // rgctx +16: constrained IChildSerializer.SerializeChild
        [Restores(MGR, "Serialize")]
        public static void Manager_Serialize<T>(SerializationManager self, Serializer serializer, ref T childSerializer) where T : IChildSerializer
        {
            childSerializer.SerializeChild(serializer);
        }

        // ================================================================ SerializationExtensions

        [Restores(EXT, "AddUID")]
        public static void AddUID(Serializer a_serializer, int a_addedVersion, ref UID a_uid)
        {
            a_uid.AddSerialize(a_serializer, a_addedVersion);
        }

        [Restores(EXT, "RemoveUID")]
        public static void RemoveUID(Serializer a_serializer, int a_addedVersion, int a_removedVersion, ref UID a_uid)
        {
            a_uid.RemoveSerialize(a_serializer, a_addedVersion, a_removedVersion);
        }

        // native calls RemoveSerialize on the static UID.Invalid in place
        [Restores(EXT, "RemoveSO")]
        public static void RemoveSO(Serializer a_serializer, int a_addedVersion, int a_removedVersion)
        {
            if (!a_serializer.IsNetworking)
                UID.Invalid.RemoveSerialize(a_serializer, a_addedVersion, a_removedVersion);
        }

        [Restores(EXT, "RemoveTallyDictionary")]
        public static void RemoveTallyDictionary<TSO>(Serializer a_serializer, int a_addedVersion, int a_removedVersion) where TSO : ScriptableObjectWithGUID
        {
            if (a_serializer.IsReading)
                SerializationExtensions.RemoveTallyDictionaryRead<TSO>(a_serializer, a_addedVersion, a_removedVersion); // inlined in native
        }

        // closure <>c__DisplayClass16_0<TSO>.b__0: AddSO(ser, a_addedVersion, ref Key, null); ser.AddInt(a_addedVersion, ref val, 0)
        [Restores(EXT, "RemoveTallyDictionaryRead")]
        public static void RemoveTallyDictionaryRead<TSO>(Serializer a_serializer, int a_addedVersion, int a_removedVersion) where TSO : ScriptableObjectWithGUID
        {
            a_serializer.RemoveDictionary<TSO, int>(a_addedVersion, a_removedVersion, new Serializer.ActionRefT<TSO, int>((ref TSO Key, ref int val, Serializer ser) =>
            {
                ser.AddSO(a_addedVersion, ref Key, null);
                ser.AddInt(a_addedVersion, ref val, 0);
            }));
        }

        [Restores(EXT, "AddChildTallyDictionary")]
        public static void AddChildTallyDictionary<TChildSerializer>(Serializer a_serializer, int a_addedVersion, ref Dictionary<TChildSerializer, int> a_dictionary, Dictionary<TChildSerializer, int> a_defaultValue) where TChildSerializer : IChildSerializer, new()
        {
            if (a_serializer.IsReading)
                SerializationExtensions.AddChildTallyDictionaryRead(a_serializer, a_addedVersion, ref a_dictionary, a_defaultValue);
            else
                a_serializer.AddDictionary(a_addedVersion, ref a_dictionary, a_defaultValue, SerializationExtensions.ChildTallySerializeCache<TChildSerializer>.Int);
        }

        // closure <>c__DisplayClass22_0.b__0: AddChildSerialize(ser, a_addedVersion, ref Key, <>c__22.<>9__22_1 ??= () => new T()); ser.AddInt(a_addedVersion, ref val, 0)
        [Restores(EXT, "AddChildTallyDictionaryRead")]
        public static void AddChildTallyDictionaryRead<TChildSerializer>(Serializer a_serializer, int a_addedVersion, ref Dictionary<TChildSerializer, int> a_dictionary, Dictionary<TChildSerializer, int> a_defaultValue) where TChildSerializer : IChildSerializer, new()
        {
            a_serializer.AddDictionary(a_addedVersion, ref a_dictionary, a_defaultValue, new Serializer.ActionRefT<TChildSerializer, int>((ref TChildSerializer Key, ref int val, Serializer ser) =>
            {
                ser.AddChildSerialize(a_addedVersion, ref Key, NewCache<TChildSerializer>.Get);
                ser.AddInt(a_addedVersion, ref val, 0);
            }));
        }

        [Restores(EXT, "AddChildTallyDictionary")]
        public static void AddChildTallyDictionary<TChildSerializer>(Serializer a_serializer, int a_addedVersion, ref Dictionary<TChildSerializer, double> a_dictionary, Dictionary<TChildSerializer, double> a_defaultValue) where TChildSerializer : IChildSerializer, new()
        {
            if (a_serializer.IsReading)
                SerializationExtensions.AddChildTallyDictionaryRead(a_serializer, a_addedVersion, ref a_dictionary, a_defaultValue);
            else
                a_serializer.AddDictionary(a_addedVersion, ref a_dictionary, a_defaultValue, SerializationExtensions.ChildTallySerializeCache<TChildSerializer>.Double);
        }

        // closure <>c__DisplayClass24_0.b__0: same as the int one with AddDouble(a_addedVersion, ref val, 0.0)
        [Restores(EXT, "AddChildTallyDictionaryRead")]
        public static void AddChildTallyDictionaryRead<TChildSerializer>(Serializer a_serializer, int a_addedVersion, ref Dictionary<TChildSerializer, double> a_dictionary, Dictionary<TChildSerializer, double> a_defaultValue) where TChildSerializer : IChildSerializer, new()
        {
            a_serializer.AddDictionary(a_addedVersion, ref a_dictionary, a_defaultValue, new Serializer.ActionRefT<TChildSerializer, double>((ref TChildSerializer Key, ref double val, Serializer ser) =>
            {
                ser.AddChildSerialize(a_addedVersion, ref Key, NewCache<TChildSerializer>.Get);
                ser.AddDouble(a_addedVersion, ref val, 0.0);
            }));
        }

        [Restores(EXT, "AddSOIntListDictionary")]
        public static void AddSOIntListDictionary<TSO>(Serializer a_serializer, int a_addedVersion, ref Dictionary<TSO, List<int>> a_dictionary, Dictionary<TSO, List<int>> a_defaultValue) where TSO : ScriptableObjectWithGUID
        {
            if (a_serializer.IsReading)
                SerializationExtensions.AddSOIntListDictionaryRead(a_serializer, a_addedVersion, ref a_dictionary, a_defaultValue); // inlined in native
            else
                a_serializer.AddDictionary(a_addedVersion, ref a_dictionary, a_defaultValue, SerializationExtensions.SOIntListSerializeCache<TSO>.Serialize);
        }

        // closure <>c__DisplayClass27_0.b__0
        [Restores(EXT, "AddSOIntListDictionaryRead")]
        public static void AddSOIntListDictionaryRead<TSO>(Serializer a_serializer, int a_addedVersion, ref Dictionary<TSO, List<int>> a_dictionary, Dictionary<TSO, List<int>> a_defaultValue) where TSO : ScriptableObjectWithGUID
        {
            a_serializer.AddDictionary(a_addedVersion, ref a_dictionary, a_defaultValue, new Serializer.ActionRefT<TSO, List<int>>((ref TSO Key, ref List<int> val, Serializer ser) =>
            {
                ser.AddSO(a_addedVersion, ref Key, null);
                ser.AddListInt(a_addedVersion, ref val, ser.IsReading ? new List<int>() : null);
            }));
        }

        // rgctx +8: SerializationManager.RemoveChildSerialize<T> (overload without getNew)
        [Restores(EXT, "RemoveChildSerialize")]
        public static void RemoveChildSerialize<T>(Serializer a_serializer, int a_addedVersion, int a_removedVersion, ref T a_childSerializer) where T : IChildSerializer, new()
        {
            Singleton<SerializationManager>.Instance.RemoveChildSerialize(a_serializer, a_addedVersion, a_removedVersion, ref a_childSerializer);
        }

        // ================================================================ static delegate caches (lambdas live in the nested <>c types)

        static void SetStaticReadonly(Type a_type, string a_name, object a_value) =>
            a_type.GetField(a_name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).SetValue(null, a_value);

        // Int (+0) = <>c.b__2_0, Double (+8) = <>c.b__2_1
        [Restores(EXT + "/ChildTallySerializeCache`1", ".cctor")]
        public static void ChildTallySerializeCache_Cctor<T>() where T : IChildSerializer, new()
        {
            Serializer.ActionRefT_AddedVersion<T, int> forInt = (ref T a_key, ref int a_value, int a_version, Serializer a_serializer) =>
            {
                a_serializer.AddChildSerialize(a_version, ref a_key);
                a_serializer.AddInt(a_version, ref a_value, 0);
            };
            Serializer.ActionRefT_AddedVersion<T, double> forDouble = (ref T a_key, ref double a_value, int a_version, Serializer a_serializer) =>
            {
                a_serializer.AddChildSerialize(a_version, ref a_key);
                a_serializer.AddDouble(a_version, ref a_value, 0.0);
            };
            SetStaticReadonly(typeof(SerializationExtensions.ChildTallySerializeCache<T>), "Int", forInt); // approx: public static readonly, written through reflection
            SetStaticReadonly(typeof(SerializationExtensions.ChildTallySerializeCache<T>), "Double", forDouble); // approx: as above
        }

        // Serialize = <>c.b__1_0
        [Restores(EXT + "/SOIntListSerializeCache`1", ".cctor")]
        public static void SOIntListSerializeCache_Cctor<TSO>() where TSO : ScriptableObjectWithGUID
        {
            Serializer.ActionRefT_AddedVersion<TSO, List<int>> serialize = (ref TSO a_key, ref List<int> a_value, int a_version, Serializer a_serializer) =>
            {
                a_serializer.AddSO(a_version, ref a_key, null);
                a_serializer.AddListInt(a_version, ref a_value, a_serializer.IsReading ? new List<int>() : null);
            };
            SetStaticReadonly(typeof(SerializationExtensions.SOIntListSerializeCache<TSO>), "Serialize", serialize); // approx: public static readonly, written through reflection
        }

        // Read = <>c.b__2_0 (ReadSO<T>(s, version, null)), Write = <>c.b__2_1 (WriteSO<T>(s, version, value))
        [Restores(EXT + "/SOSerializeCache`1", ".cctor")]
        public static void SOSerializeCache_Cctor<T>() where T : ScriptableObjectWithGUID
        {
            Func<Serializer, int, T> read = (Serializer a_serializer, int a_version) => a_serializer.ReadSO<T>(a_version, null);
            Action<T, int, Serializer> write = (T a_value, int a_version, Serializer a_serializer) => a_serializer.WriteSO(a_version, a_value);
            SetStaticReadonly(typeof(SerializationExtensions.SOSerializeCache<T>), "Read", read); // approx: public static readonly, written through reflection
            SetStaticReadonly(typeof(SerializationExtensions.SOSerializeCache<T>), "Write", write); // approx: as above
        }

        // Cached = <>c.b__1_0: AddInt(a_version, ref a_key, 0); SerializationExtensions.AddChildSerialize<V>(a_serializer, a_version, ref a_value)
        [Restores("Core.Serialization.Serializer/ChildDictionarySerialize`1", ".cctor")]
        public static void ChildDictionarySerialize_Cctor<V>() where V : IChildSerializer, new()
        {
            Serializer.ActionRefT_AddedVersion<int, V> cached = (ref int a_key, ref V a_value, int a_version, Serializer a_serializer) =>
            {
                a_serializer.AddInt(a_version, ref a_key, 0);
                a_serializer.AddChildSerialize(a_version, ref a_value);
            };
            SetStaticReadonly(typeof(Serializer.ChildDictionarySerialize<V>), "Cached", cached); // approx: public static readonly, written through reflection
        }

        // ================================================================ LoadSaveManager / LoadSaveDebugWindow

        [Restores(LSM, "OnGameExitInternal")]
        public static void LoadSaveManager_OnGameExitInternal(LoadSaveManager self)
        {
        }

        [Restores(LSM, "DeleteTownProfile")]
        public static void LoadSaveManager_DeleteTownProfile(LoadSaveManager self, TownProfileInfo a_townProfileInfo, Action a_onFail, Action a_onSuccess)
        {
            if (a_townProfileInfo == null)
                return;
            TownProfileInfo active = self.ActiveTownProfile;
            if (active != null)
            {
                if ((object)a_townProfileInfo == (object)active)
                    return;
                if (a_townProfileInfo.DirName == active.DirName)
                    return;
            }
            self.m_townProfiles.Remove(a_townProfileInfo);
            SerializationManager.__f_m_saveLoad(Singleton<SerializationManager>.Instance).DeleteTownProfile(a_townProfileInfo, a_onFail, a_onSuccess);
        }

        // native: only the "manual" literal is left of the inlined (empty) DumpOutput(string)
        [Restores(LSM, "DumpOutput")]
        public static void LoadSaveManager_DumpOutput(LoadSaveManager self)
        {
            self.DumpOutput("manual");
        }

        [Restores(LSM, "DumpOutput")]
        public static void LoadSaveManager_DumpOutput(LoadSaveManager self, string a_fileName)
        {
        }

        [Restores("Core.Saving.LoadSaveDebugWindow", "Init")]
        public static void LoadSaveDebugWindow_Init(LoadSaveDebugWindow self)
        {
        }
    }
}
