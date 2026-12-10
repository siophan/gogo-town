using System;
using System.Collections.Generic;
using System.IO;
using Core.Common;
using Core.Serialization;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Core.Serialization.Serializer, generic part (pass 4, area ser1).
    // Native evidence: the shared / fully-shared bodies in Recovery/isil-annotated/Serializer.txt and the closure types
    // Serializer_NestedType___c__*.txt, with every rgctx slot resolved from the IL2CPP metadata (method-level rgctx of each
    // generic method, type-level rgctx of each closure type), plus the reference-type instantiations
    // WriteList<object> 0x181387520, ReadList<object> 0x18137E930, WriteArrayNullable<object,..> 0x181384620,
    // AddTallyDictionary<object> 0x18137BF50, RemoveChildListRead<object> 0x181383120 and the fully-shared
    // WriteArrayNullableElements 0x181384F60.
    // Closures that native keeps in <>c / <>c__DisplayClass types are written as C# lambdas.
    public static class P4SerializerB
    {
        const string S = "Core.Serialization.Serializer";

        // ---- collection cores -----------------------------------------------------------------------------------------

        [Restores(S, "AddCollectionInternal")]
        public static void AddCollectionInternal<TCollectionElement, TCollection>(Serializer self, int addedVersion,
            ref TCollection value, TCollection defaultValue,
            Func<Func<TCollectionElement>, TCollection> readCollection,
            Action<TCollection, Action<TCollectionElement>> writeCollection,
            Func<TCollectionElement> readValue, Action<TCollectionElement> writeValue)
        {
            if (!Serializer.__f_m_isReading(self))
            {
                writeCollection(value, writeValue);
                return;
            }
            if (self.Version < addedVersion)
            {
                value = defaultValue;
                return;
            }
            value = readCollection(readValue);
        }

        [Restores(S, "AddCollectionInternal2")]
        public static void AddCollectionInternal2<TCollectionElement, TCollection>(Serializer self, int addedVersion,
            ref TCollection value, TCollection defaultValue,
            Func<Func<TCollectionElement>, TCollection> readCollection,
            Action<TCollection, Action<TCollectionElement>> writeCollection,
            Func<TCollectionElement> readValue, Action<TCollectionElement> writeValue)
        {
            if (!Serializer.__f_m_isReading(self))
            {
                writeCollection(value, writeValue);
                return;
            }
            if (self.Version < addedVersion)
            {
                value = defaultValue;
                return;
            }
            value = readCollection(readValue);
        }

        [Restores(S, "AddCollectionIndexedInternal")]
        public static void AddCollectionIndexedInternal<TCollectionElement, TCollection>(Serializer self, int addedVersion,
            ref TCollection value, TCollection defaultValue,
            Func<Func<int, TCollectionElement>, TCollection> readCollection,
            Action<TCollection, Action<TCollectionElement>> writeCollection,
            Func<int, TCollectionElement> readValue, Action<TCollectionElement> writeValue)
        {
            if (!Serializer.__f_m_isReading(self))
            {
                writeCollection(value, writeValue);
                return;
            }
            if (self.Version < addedVersion)
            {
                value = defaultValue;
                return;
            }
            value = readCollection(readValue);
        }

        [Restores(S, "RemoveCollectionInternal")]
        public static void RemoveCollectionInternal<TCollectionElement, TCollection>(Serializer self, int addedVersion,
            int removedVersion, Func<Func<TCollectionElement>, TCollection> readCollection, Func<TCollectionElement> readValue)
        {
            if (Serializer.__f_m_isReading(self) && self.Version >= addedVersion && self.Version < removedVersion)
                readCollection(readValue);
        }

        // ---- element readers / writers --------------------------------------------------------------------------------

        [Restores(S, "ReadList")]
        public static List<T> ReadList<T>(Serializer self, Func<T> readValue)
        {
            int count = self.ReadEncodedInt();
            if (count == -1) return null;
            List<T> list = new List<T>(count);
            for (int i = 0; i < count; i++)
                list.Add(readValue());
            return list;
        }

        // A null element of a reference-type list is skipped: nothing is written for it (the count still includes it).
        [Restores(S, "WriteList")]
        public static void WriteList<T>(Serializer self, List<T> value, Action<T> writeValue)
        {
            if (value == null)
            {
                self.WriteEncodedInt(-1);
                return;
            }
            int count = value.Count;
            self.WriteEncodedInt(count);
            for (int i = 0; i < count; i++)
            {
                T item = value[i];
                if (typeof(T).IsValueType || (object)item != null)
                    writeValue(value[i]);
            }
        }

        [Restores(S, "ReadArrayNullableElements")]
        public static T[] ReadArrayNullableElements<T>(Serializer self, Func<T> readValue)
        {
            int count = self.ReadEncodedInt();
            if (count == -1) return null;
            T[] array = new T[count];
            for (int i = 0; i < count; i++)
            {
                if (!Serializer.__f_m_br(self).ReadBoolean())
                    array[i] = default;
                else
                    array[i] = readValue();
            }
            return array;
        }

        [Restores(S, "WriteArrayNullableElements")]
        public static void WriteArrayNullableElements<T>(Serializer self, T[] value, Action<T> writeValue)
        {
            if (value == null)
            {
                self.WriteEncodedInt(-1);
                return;
            }
            int length = value.Length;
            self.WriteEncodedInt(length);
            for (int i = 0; i < length; i++)
            {
                if (!typeof(T).IsValueType && (object)value[i] == null)
                {
                    Serializer.__f_m_bw(self).Write(false);
                }
                else
                {
                    Serializer.__f_m_bw(self).Write(true);
                    writeValue(value[i]);
                }
            }
        }

        [Restores(S, "WriteArrayNullable")]
        public static void WriteArrayNullable<T, TCtx>(Serializer self, T[] a_value, TCtx a_ctx, Action<T, TCtx, Serializer> a_writeValue)
        {
            if (a_value == null)
            {
                self.WriteEncodedInt(-1);
                return;
            }
            int length = a_value.Length;
            self.WriteEncodedInt(length);
            for (int i = 0; i < length; i++)
            {
                T item = a_value[i];
                if (!typeof(T).IsValueType && (object)item == null)
                {
                    Serializer.__f_m_bw(self).Write(false);
                }
                else
                {
                    Serializer.__f_m_bw(self).Write(true);
                    a_writeValue(item, a_ctx, self);
                }
            }
        }

        // Unlike ReadDictionary this uses Dictionary.Add: a duplicate key throws.
        [Restores(S, "ReadDictionaryExisting")]
        public static Dictionary<K, V> ReadDictionaryExisting<K, V>(Serializer self, Func<KeyValuePair<K, V>> readValue)
        {
            int count = self.ReadEncodedInt();
            if (count == -1) return null;
            Dictionary<K, V> dictionary = new Dictionary<K, V>(count);
            for (int i = 0; i < count; i++)
            {
                KeyValuePair<K, V> kvp = readValue();
                dictionary.Add(kvp.Key, kvp.Value);
            }
            return dictionary;
        }

        // ---- AddInt<T> with converters ----------------------------------------------------------------------------------

        [Restores(S, "AddInt")]
        public static void AddInt<T>(Serializer self, int addedVersion, ref T value, T defaultValue,
            Serializer.SerializeConvert<int, T> a_read, Serializer.SerializeConvert<T, int> a_write)
        {
            if (!Serializer.__f_m_isReading(self))
            {
                self.WriteEncodedIntInternal(a_write(value));
                return;
            }
            if (self.Version < addedVersion)
            {
                value = defaultValue;
                return;
            }
            value = a_read(self.ReadEncodedIntInternal());
        }

        // ---- dictionaries with read / write delegates -------------------------------------------------------------------

        [Restores(S, "AddDictionaryRead")]
        public static void AddDictionaryRead<K, V>(Serializer self, int addedVersion, ref Dictionary<K, V> value,
            Dictionary<K, V> defaultValue, Func<Serializer, KeyValuePair<K, V>> readValueT,
            Action<KeyValuePair<K, V>, Serializer> writeValueT)
        {
            self.AddCollectionInternal<KeyValuePair<K, V>, Dictionary<K, V>>(addedVersion, ref value, defaultValue,
                self.ReadDictionary<K, V>, self.WriteDictionary<K, V>,
                () => readValueT(self), val => writeValueT(val, self));
        }

        [Restores(S, "RemoveDictionary")]
        public static void RemoveDictionary<K, V>(Serializer self, int addedVersion, int removeVersion,
            Func<Serializer, KeyValuePair<K, V>> readValueT)
        {
            if (Serializer.__f_m_isReading(self))
                self.RemoveDictionaryRead<K, V>(addedVersion, removeVersion, readValueT);
        }

        [Restores(S, "RemoveDictionaryRead")]
        public static void RemoveDictionaryRead<K, V>(Serializer self, int addedVersion, int removeVersion,
            Func<Serializer, KeyValuePair<K, V>> readValueT)
        {
            self.RemoveCollectionInternal<KeyValuePair<K, V>, Dictionary<K, V>>(addedVersion, removeVersion,
                self.ReadDictionary<K, V>, () => readValueT(self));
        }

        // ---- dictionaries with a by-ref element serializer ----------------------------------------------------------------

        [Restores(S, "RemoveDictionary")]
        public static void RemoveDictionary<K, V>(Serializer self, int addedVersion, int removeVersion,
            Serializer.ActionRefT<K, V> serializeT)
        {
            if (Serializer.__f_m_isReading(self))
                self.RemoveDictionaryRead<K, V>(addedVersion, removeVersion, serializeT);
        }

        [Restores(S, "RemoveDictionaryRead")]
        public static void RemoveDictionaryRead<K, V>(Serializer self, int addedVersion, int removeVersion,
            Serializer.ActionRefT<K, V> serializeT)
        {
            self.RemoveCollectionInternal<KeyValuePair<K, V>, Dictionary<K, V>>(addedVersion, removeVersion,
                self.ReadDictionary<K, V>,
                () =>
                {
                    K key = default;
                    V val = default;
                    serializeT(ref key, ref val, self);
                    return new KeyValuePair<K, V>(key, val);
                });
        }

        [Restores(S, "AddDictionaryUseExisting")]
        public static void AddDictionaryUseExisting<K, V>(Serializer self, int addedVersion, ref Dictionary<K, V> value,
            Dictionary<K, V> defaultValue, Serializer.ActionRefT<K, V> serializeT)
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddDictionaryUseExistingRead<K, V>(addedVersion, ref value, defaultValue, serializeT);
                return;
            }
            if (value == null)
            {
                self.WriteEncodedInt(-1);
                return;
            }
            self.WriteEncodedInt(value.Count);
            foreach (KeyValuePair<K, V> kvp in value)
            {
                K key = kvp.Key;
                V val = kvp.Value;
                serializeT(ref key, ref val, self);
            }
        }

        [Restores(S, "AddDictionaryUseExistingRead")]
        public static void AddDictionaryUseExistingRead<K, V>(Serializer self, int addedVersion, ref Dictionary<K, V> value,
            Dictionary<K, V> defaultValue, Serializer.ActionRefT<K, V> serializeT)
        {
            self.AddCollectionInternal<KeyValuePair<K, V>, Dictionary<K, V>>(addedVersion, ref value, defaultValue,
                self.ReadDictionaryExisting<K, V>, self.WriteDictionary<K, V>,
                () =>
                {
                    K key = default;
                    V val = default;
                    serializeT(ref key, ref val, self);
                    return new KeyValuePair<K, V>(key, val);
                },
                kvp =>
                {
                    K key = kvp.Key;
                    V val = kvp.Value;
                    serializeT(ref key, ref val, self);
                });
        }

        // ---- tally dictionary (ScriptableObject key -> int) ---------------------------------------------------------------

        [Restores(S, "SerializeAddTallyDictionaryElement")]
        public static void SerializeAddTallyDictionaryElement<TSO>(ref TSO Key, ref int val, int a_addedVersion, Serializer ser)
            where TSO : ScriptableObjectWithGUID
        {
            ser.AddSO<TSO>(a_addedVersion, ref Key, null);
            ser.AddInt(a_addedVersion, ref val, 0);
        }

        // The new dictionary is assigned to a_value before the elements are read. A read element whose key did not
        // resolve to an asset (Unity null) is dropped; a duplicate key is reported with Debug.LogException and dropped.
        [Restores(S, "AddTallyDictionary")]
        public static void AddTallyDictionary<TSO>(Serializer self, int a_addedVersion, ref Dictionary<TSO, int> a_value,
            Dictionary<TSO, int> a_defaultValue) where TSO : ScriptableObjectWithGUID
        {
            if (Serializer.__f_m_isReading(self))
            {
                if (self.Version < a_addedVersion)
                {
                    a_value = a_defaultValue;
                    return;
                }
                int count = self.ReadEncodedInt();
                if (count == -1)
                {
                    a_value = null;
                    return;
                }
                a_value = new Dictionary<TSO, int>(count);
                for (int i = 0; i < count; i++)
                {
                    TSO key = null;
                    int val = 0;
                    SerializeAddTallyDictionaryElement(ref key, ref val, a_addedVersion, self);
                    KeyValuePair<TSO, int> kvp = new KeyValuePair<TSO, int>(key, val);
                    if ((UnityEngine.Object)kvp.Key != null)
                    {
                        if (!a_value.ContainsKey(kvp.Key))
                            a_value.Add(kvp.Key, kvp.Value);
                        else
                            Debug.LogException(new Exception(string.Format("Key already exists Key:{0} Value:{1}", kvp.Key, kvp.Value)));
                    }
                }
                return;
            }
            if (a_value == null)
            {
                self.WriteEncodedInt(-1);
                return;
            }
            self.WriteEncodedInt(a_value.Count);
            foreach (KeyValuePair<TSO, int> kvp in a_value)
            {
                TSO key = kvp.Key;
                int val = kvp.Value;
                SerializeAddTallyDictionaryElement(ref key, ref val, a_addedVersion, self);
            }
        }

        [Restores(S, "AddChildDictionary")]
        public static void AddChildDictionary<V>(Serializer self, int a_addedVersion, ref Dictionary<int, V> a_value,
            Dictionary<int, V> a_defaultValue) where V : IChildSerializer, new()
        {
            self.AddDictionary<int, V>(a_addedVersion, ref a_value, a_defaultValue, Serializer.ChildDictionarySerialize<V>.Cached);
        }

        // ---- lists / arrays with read / write delegates -------------------------------------------------------------------

        [Restores(S, "AddArray")]
        public static void AddArray<T>(Serializer self, int addedVersion, ref T[] value, T[] defaultValue,
            Func<Serializer, T> readValueT, Action<T, Serializer> writeValueT)
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddArrayRead<T>(addedVersion, ref value, defaultValue, readValueT, writeValueT);
                return;
            }
            self.WriteArrayNullable<T, Action<T, Serializer>>(value, writeValueT,
                (a_val, a_write, a_serializer) => a_write(a_val, a_serializer));
        }

        [Restores(S, "AddArrayRead")]
        public static void AddArrayRead<T>(Serializer self, int addedVersion, ref T[] value, T[] defaultValue,
            Func<Serializer, T> readValueT, Action<T, Serializer> writeValueT)
        {
            self.AddCollectionInternal<T, T[]>(addedVersion, ref value, defaultValue,
                self.ReadArrayNullableElements<T>, self.WriteArrayNullableElements<T>,
                () => readValueT(self), val => writeValueT(val, self));
        }

        [Restores(S, "RemoveList")]
        public static void RemoveList<T>(Serializer self, int addedVersion, int removeVersion, Func<Serializer, T> readValueT)
        {
            if (Serializer.__f_m_isReading(self))
                self.RemoveListRead<T>(addedVersion, removeVersion, readValueT);
        }

        [Restores(S, "RemoveListRead")]
        public static void RemoveListRead<T>(Serializer self, int addedVersion, int removeVersion, Func<Serializer, T> readValueT)
        {
            self.RemoveCollectionInternal<T, List<T>>(addedVersion, removeVersion,
                self.ReadListNullableElements<T>, () => readValueT(self));
        }

        [Restores(S, "RemoveArray")]
        public static void RemoveArray<T>(Serializer self, int addedVersion, int removeVersion, Func<Serializer, T> readValueT)
        {
            if (Serializer.__f_m_isReading(self))
                self.RemoveArrayRead<T>(addedVersion, removeVersion, readValueT);
        }

        [Restores(S, "RemoveArrayRead")]
        public static void RemoveArrayRead<T>(Serializer self, int addedVersion, int removeVersion, Func<Serializer, T> readValueT)
        {
            self.RemoveCollectionInternal<T, T[]>(addedVersion, removeVersion,
                self.ReadArrayNullableElements<T>, () => readValueT(self));
        }

        // ---- lists with a by-ref element serializer -----------------------------------------------------------------------

        [Restores(S, "AddList")]
        public static void AddList<T>(Serializer self, int addedVersion, ref List<T> value, List<T> defaultValue,
            Serializer.ActionRefListT<T> serializeT)
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddListRead<T>(addedVersion, ref value, defaultValue, serializeT);
                return;
            }
            self.WriteListNullable<T, Serializer.ActionRefListT<T>>(value, serializeT,
                (a_val, a_serialize, a_serializer) => a_serialize(ref a_val, a_serializer));
        }

        [Restores(S, "AddListRead")]
        public static void AddListRead<T>(Serializer self, int addedVersion, ref List<T> value, List<T> defaultValue,
            Serializer.ActionRefListT<T> serializeT)
        {
            self.AddCollectionInternal<T, List<T>>(addedVersion, ref value, defaultValue,
                self.ReadListNullableElements<T>, self.WriteListNullableElements<T>,
                () =>
                {
                    T val = default;
                    serializeT(ref val, self);
                    return val;
                },
                kvp => serializeT(ref kvp, self));
        }

        // ---- lists / arrays of ISerializer elements -----------------------------------------------------------------------

        [Restores(S, "AddList")]
        public static void AddList<T>(Serializer self, int addedVersion, ref List<T> value, List<T> defaultValue)
            where T : ISerializer, new()
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddListRead<T>(addedVersion, ref value, defaultValue);
                return;
            }
            self.WriteListNullable<T, int>(value, addedVersion,
                (a_val, a_version, a_serializer) => a_val.Serialize(a_version, a_serializer));
        }

        [Restores(S, "AddListRead")]
        public static void AddListRead<T>(Serializer self, int addedVersion, ref List<T> value, List<T> defaultValue)
            where T : ISerializer, new()
        {
            self.AddCollectionInternal<T, List<T>>(addedVersion, ref value, defaultValue,
                self.ReadListNullableElements<T>, self.WriteListNullableElements<T>,
                () =>
                {
                    T val = new T();
                    val.Serialize(addedVersion, self);
                    return val;
                },
                val => val.Serialize(addedVersion, self));
        }

        [Restores(S, "RemoveList")]
        public static void RemoveList<T>(Serializer self, int addedVersion, int removeVersion) where T : ISerializer, new()
        {
            if (Serializer.__f_m_isReading(self))
                self.RemoveListRead<T>(addedVersion, removeVersion);
        }

        [Restores(S, "RemoveListRead")]
        public static void RemoveListRead<T>(Serializer self, int addedVersion, int removeVersion) where T : ISerializer, new()
        {
            self.RemoveCollectionInternal<T, List<T>>(addedVersion, removeVersion,
                self.ReadListNullableElements<T>,
                () =>
                {
                    T val = new T();
                    val.Serialize(addedVersion, self);
                    return val;
                });
        }

        [Restores(S, "AddArray")]
        public static void AddArray<T>(Serializer self, int addedVersion, ref T[] value, T[] defaultValue)
            where T : ISerializer, new()
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddArrayRead<T>(addedVersion, ref value, defaultValue);
                return;
            }
            self.WriteArrayNullable<T, int>(value, addedVersion,
                (a_val, a_version, a_serializer) => a_val.Serialize(a_version, a_serializer));
        }

        [Restores(S, "AddArrayRead")]
        public static void AddArrayRead<T>(Serializer self, int addedVersion, ref T[] value, T[] defaultValue)
            where T : ISerializer, new()
        {
            self.AddCollectionInternal<T, T[]>(addedVersion, ref value, defaultValue,
                self.ReadArrayNullableElements<T>, self.WriteArrayNullableElements<T>,
                () =>
                {
                    T val = new T();
                    val.Serialize(addedVersion, self);
                    return val;
                },
                val => val.Serialize(addedVersion, self));
        }

        [Restores(S, "RemoveArray")]
        public static void RemoveArray<T>(Serializer self, int addedVersion, int removeVersion) where T : ISerializer, new()
        {
            if (Serializer.__f_m_isReading(self))
                self.RemoveArrayRead<T>(addedVersion, removeVersion);
        }

        [Restores(S, "RemoveArrayRead")]
        public static void RemoveArrayRead<T>(Serializer self, int addedVersion, int removeVersion) where T : ISerializer, new()
        {
            self.RemoveCollectionInternal<T, T[]>(addedVersion, removeVersion,
                self.ReadArrayNullableElements<T>,
                () =>
                {
                    T val = new T();
                    val.Serialize(addedVersion, self);
                    return val;
                });
        }

        // ---- lists / arrays of IChildSerializer elements ------------------------------------------------------------------

        [Restores(S, "RemoveChildList")]
        public static void RemoveChildList<T>(Serializer self, int addedVersion, int removeVersion) where T : IChildSerializer, new()
        {
            if (Serializer.__f_m_isReading(self))
                self.RemoveChildListRead<T>(addedVersion, removeVersion);
        }

        [Restores(S, "RemoveChildListRead")]
        public static void RemoveChildListRead<T>(Serializer self, int addedVersion, int removeVersion) where T : IChildSerializer, new()
        {
            self.RemoveCollectionInternal<T, List<T>>(addedVersion, removeVersion,
                self.ReadListNullableElements<T>,
                () =>
                {
                    T val = new T();
                    SerializationManager.AddChildSerialize<T>(self, addedVersion, ref val);
                    return val;
                });
        }

        [Restores(S, "AddChildArray")]
        public static void AddChildArray<T>(Serializer self, int addedVersion, ref T[] value, T[] defaultValue)
            where T : IChildSerializer, new()
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddChildArrayRead<T>(addedVersion, ref value, defaultValue);
                return;
            }
            self.WriteArrayNullable<T, int>(value, addedVersion,
                (a_val, a_version, a_serializer) => SerializationManager.AddChildSerialize<T>(a_serializer, a_version, ref a_val));
        }

        [Restores(S, "AddChildArrayRead")]
        public static void AddChildArrayRead<T>(Serializer self, int addedVersion, ref T[] value, T[] defaultValue)
            where T : IChildSerializer, new()
        {
            self.AddCollectionInternal<T, T[]>(addedVersion, ref value, defaultValue,
                self.ReadArrayNullableElements<T>, self.WriteArrayNullableElements<T>,
                () =>
                {
                    T val = new T();
                    SerializationManager.AddChildSerialize<T>(self, addedVersion, ref val);
                    return val;
                },
                val => SerializationManager.AddChildSerialize<T>(self, addedVersion, ref val));
        }

        [Restores(S, "RemoveChildArray")]
        public static void RemoveChildArray<T>(Serializer self, int addedVersion, int removeVersion) where T : IChildSerializer, new()
        {
            if (Serializer.__f_m_isReading(self))
                self.RemoveChildArrayRead<T>(addedVersion, removeVersion);
        }

        [Restores(S, "RemoveChildArrayRead")]
        public static void RemoveChildArrayRead<T>(Serializer self, int addedVersion, int removeVersion) where T : IChildSerializer, new()
        {
            self.RemoveCollectionInternal<T, T[]>(addedVersion, removeVersion,
                self.ReadArrayNullableElements<T>,
                () =>
                {
                    T val = new T();
                    SerializationManager.AddChildSerialize<T>(self, addedVersion, ref val);
                    return val;
                });
        }
    }
}
