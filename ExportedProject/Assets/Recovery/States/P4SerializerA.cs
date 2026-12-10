using System;
using System.Collections.Generic;
using System.IO;
using Core.Serialization;
using Core.Tools.Extensions;
using Core.Types;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Core.Serialization.Serializer, non-generic part (pass 4, area ser1).
    // Native evidence: Recovery/isil-annotated/Serializer.txt. Field offsets: m_isReading +0x10, m_br +0x18, m_bw +0x20,
    // Version +0x34. Vtable slots (mscorlib): BinaryReader 9 = ReadBoolean, 19 = ReadSingle; BinaryWriter 10 = Write(bool),
    // 19 = Write(int).
    // Native inlines the generic helpers RemoveInternal<T>, AddInternal<T>, RemoveCollectionInternal<,>, WriteList<T>,
    // WriteArray<T>, WriteArrayNullableElements<T> and BinaryWriterExtensions.WriteFloat into these methods; the private
    // *Inl helpers below are those inlined statements written out once.
    public static class P4SerializerA
    {
        const string S = "Core.Serialization.Serializer";

        // ---- inlined statements shared by several methods -------------------------------------------------------------

        // Serializer.RemoveInternal<T> as inlined by native.
        static void RemoveInl<T>(Serializer self, int addedVersion, int removedVersion, Func<T> readValue)
        {
            if (Serializer.__f_m_isReading(self) && self.Version >= addedVersion && self.Version < removedVersion)
                readValue();
        }

        // Serializer.RemoveCollectionInternal<TElement, TCollection> as inlined by native.
        static void RemoveCollInl<TElement, TCollection>(Serializer self, int addedVersion, int removedVersion,
            Func<Func<TElement>, TCollection> readCollection, Func<TElement> readValue)
        {
            if (Serializer.__f_m_isReading(self) && self.Version >= addedVersion && self.Version < removedVersion)
                readCollection(readValue);
        }

        // Serializer.WriteList<T> as inlined for value-type T (the per-element typeof(T).IsValueType test is always true).
        static void WriteListInl<T>(Serializer self, List<T> value, Action<T> writeValue) where T : struct
        {
            if (value == null)
            {
                self.WriteEncodedInt(-1);
                return;
            }
            int count = value.Count;
            self.WriteEncodedInt(count);
            for (int i = 0; i < count; i++)
                writeValue(value[i]);
        }

        // Serializer.WriteArray<T> as inlined for value-type T.
        static void WriteArrayInl<T>(Serializer self, T[] value, Action<T> writeValue) where T : struct
        {
            if (value == null)
            {
                self.WriteEncodedInt(-1);
                return;
            }
            int length = value.Length;
            self.WriteEncodedInt(length);
            for (int i = 0; i < length; i++)
                writeValue(value[i]);
        }

        // BinaryWriterExtensions.WriteFloat as inlined: the float goes through the static converter union, written as int.
        static void WriteFloatInl(BinaryWriter writer, float a_value)
        {
            BinaryWriterExtensions.__f_s_converter().FloatValue = a_value;
            writer.Write(BinaryWriterExtensions.__f_s_converter().IntValue);
        }

        // ---- scalar removes ---------------------------------------------------------------------------------------------

        [Restores(S, "RemoveVec2Int")]
        public static void RemoveVec2Int(Serializer self, int addedVersion, int removedVersion)
        {
            RemoveInl(self, addedVersion, removedVersion, self.ReadEncodedInt);
            RemoveInl(self, addedVersion, removedVersion, self.ReadEncodedInt);
        }

        [Restores(S, "RemoveVec3")]
        public static void RemoveVec3(Serializer self, int addedVersion, int removedVersion)
        {
            RemoveInl(self, addedVersion, removedVersion, self.ReadFloat);
            RemoveInl(self, addedVersion, removedVersion, self.ReadFloat);
            RemoveInl(self, addedVersion, removedVersion, self.ReadFloat);
        }

        [Restores(S, "RemoveColor32")]
        public static void RemoveColor32(Serializer self, int addedVersion, int removedVersion)
        {
            RemoveInl(self, addedVersion, removedVersion, self.ReadByte);
            RemoveInl(self, addedVersion, removedVersion, self.ReadByte);
            RemoveInl(self, addedVersion, removedVersion, self.ReadByte);
            RemoveInl(self, addedVersion, removedVersion, self.ReadByte);
        }

        [Restores(S, "AddIntRange")]
        public static void AddIntRange(Serializer self, int addedVersion, ref IntRange value, IntRange defaultValue)
        {
            int min = value.Min;
            int max = value.Max;

            // AddInternal<int>(addedVersion, ref min, defaultValue.Min, ReadEncodedInt, WriteEncodedInt), inlined.
            Func<int> read = self.ReadEncodedInt;
            Action<int> write = self.WriteEncodedInt;
            if (!Serializer.__f_m_isReading(self)) write(min);
            else if (self.Version < addedVersion) min = defaultValue.Min;
            else min = read();

            read = self.ReadEncodedInt;
            write = self.WriteEncodedInt;
            if (!Serializer.__f_m_isReading(self)) write(max);
            else if (self.Version < addedVersion) max = defaultValue.Max;
            else max = read();

            value.Max = max;
            value.Min = min;
        }

        // ---- int collections ----------------------------------------------------------------------------------------------

        [Restores(S, "RemoveListInt")]
        public static void RemoveListInt(Serializer self, int addedVersion, int removeVersion)
        {
            if (!Serializer.__f_m_isReading(self)) return;
            Func<Func<int>, List<int>> readCollection = self.ReadList<int>;
            RemoveCollInl(self, addedVersion, removeVersion, readCollection, self.ReadEncodedInt);
        }

        [Restores(S, "RemoveHashSet")]
        public static void RemoveHashSet(Serializer self, int addedVersion, int removeVersion)
        {
            if (!Serializer.__f_m_isReading(self)) return;
            Func<Func<int>, HashSet<int>> readCollection = self.ReadHashSet<int>;
            RemoveCollInl(self, addedVersion, removeVersion, readCollection, self.ReadEncodedInt);
        }

        [Restores(S, "RemoveHashSetInt")]
        public static void RemoveHashSetInt(Serializer self, int addedVersion, int removeVersion)
        {
            if (!Serializer.__f_m_isReading(self)) return;
            Func<Func<int>, HashSet<int>> readCollection = self.ReadHashSet<int>;
            RemoveCollInl(self, addedVersion, removeVersion, readCollection, self.ReadEncodedInt);
        }

        [Restores(S, "AddArrayInt")]
        public static void AddArrayInt(Serializer self, int addedVersion, ref int[] value, int[] defaultValue)
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddCollectionInternal<int, int[]>(addedVersion, ref value, defaultValue,
                    self.ReadArray<int>, self.WriteArray<int>, self.ReadEncodedInt, self.WriteEncodedInt);
                return;
            }
            int[] array = value;
            WriteArrayInl(self, array, self.WriteEncodedInt);
        }

        [Restores(S, "RemoveArrayLong")]
        public static void RemoveArrayLong(Serializer self, int addedVersion, int removedVersion)
        {
            if (!Serializer.__f_m_isReading(self)) return;
            Func<Func<long>, long[]> readCollection = self.ReadArray<long>;
            RemoveCollInl(self, addedVersion, removedVersion, readCollection, self.ReadLong);
        }

        [Restores(S, "RemoveArrayInt")]
        public static void RemoveArrayInt(Serializer self, int addedVersion, int removeVersion)
        {
            if (!Serializer.__f_m_isReading(self)) return;
            Func<Func<int>, int[]> readCollection = self.ReadArray<int>;
            RemoveCollInl(self, addedVersion, removeVersion, readCollection, self.ReadEncodedInt);
        }

        // ---- float collections --------------------------------------------------------------------------------------------

        [Restores(S, "AddListFloat")]
        public static void AddListFloat(Serializer self, int addedVersion, ref List<float> value, List<float> defaultValue)
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddCollectionInternal<float, List<float>>(addedVersion, ref value, defaultValue,
                    self.ReadList<float>, self.WriteList<float>, self.ReadFloat, self.WriteFloat);
                return;
            }
            List<float> list = value;
            WriteListInl(self, list, self.WriteFloat);
        }

        [Restores(S, "RemoveListFloat")]
        public static void RemoveListFloat(Serializer self, int addedVersion, int removeVersion)
        {
            if (!Serializer.__f_m_isReading(self)) return;
            Func<Func<float>, List<float>> readCollection = self.ReadList<float>;
            RemoveCollInl(self, addedVersion, removeVersion, readCollection, self.ReadFloat);
        }

        [Restores(S, "AddArrayFloat")]
        public static void AddArrayFloat(Serializer self, int addedVersion, ref float[] value, float[] defaultValue)
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddCollectionInternal<float, float[]>(addedVersion, ref value, defaultValue,
                    self.ReadArray<float>, self.WriteArray<float>, self.ReadFloat, self.WriteFloat);
                return;
            }
            float[] array = value;
            WriteArrayInl(self, array, self.WriteFloat);
        }

        [Restores(S, "RemoveArrayFloat")]
        public static void RemoveArrayFloat(Serializer self, int addedVersion, int removeVersion)
        {
            if (!Serializer.__f_m_isReading(self)) return;
            Func<Func<float>, float[]> readCollection = self.ReadArray<float>;
            RemoveCollInl(self, addedVersion, removeVersion, readCollection, self.ReadFloat);
        }

        // ---- double collections -------------------------------------------------------------------------------------------

        [Restores(S, "AddListDouble")]
        public static void AddListDouble(Serializer self, int addedVersion, ref List<double> value, List<double> defaultValue)
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddCollectionInternal<double, List<double>>(addedVersion, ref value, defaultValue,
                    self.ReadList<double>, self.WriteList<double>, self.ReadDouble, self.WriteDouble);
                return;
            }
            List<double> list = value;
            WriteListInl(self, list, self.WriteDouble);
        }

        // value / defaultValue are unused by native.
        [Restores(S, "RemoveListDouble")]
        public static void RemoveListDouble(Serializer self, int addedVersion, int removeVersion, ref List<double> value, List<double> defaultValue)
        {
            if (!Serializer.__f_m_isReading(self)) return;
            Func<Func<double>, List<double>> readCollection = self.ReadList<double>;
            RemoveCollInl(self, addedVersion, removeVersion, readCollection, self.ReadDouble);
        }

        [Restores(S, "AddArrayDouble")]
        public static void AddArrayDouble(Serializer self, int addedVersion, ref double[] value, double[] defaultValue)
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddCollectionInternal<double, double[]>(addedVersion, ref value, defaultValue,
                    self.ReadArray<double>, self.WriteArray<double>, self.ReadDouble, self.WriteDouble);
                return;
            }
            double[] array = value;
            WriteArrayInl(self, array, self.WriteDouble);
        }

        [Restores(S, "RemoveArrayDouble")]
        public static void RemoveArrayDouble(Serializer self, int addedVersion, int removeVersion)
        {
            if (!Serializer.__f_m_isReading(self)) return;
            Func<Func<double>, double[]> readCollection = self.ReadArray<double>;
            RemoveCollInl(self, addedVersion, removeVersion, readCollection, self.ReadDouble);
        }

        // ---- bool collections ---------------------------------------------------------------------------------------------

        [Restores(S, "AddListBool")]
        public static void AddListBool(Serializer self, int addedVersion, ref List<bool> value, List<bool> defaultValue)
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddCollectionInternal<bool, List<bool>>(addedVersion, ref value, defaultValue,
                    self.ReadList<bool>, self.WriteList<bool>, self.ReadBool, self.WriteBool);
                return;
            }
            List<bool> list = value;
            WriteListInl(self, list, self.WriteBool);
        }

        [Restores(S, "RemoveListBool")]
        public static void RemoveListBool(Serializer self, int addedVersion, int removeVersion)
        {
            if (!Serializer.__f_m_isReading(self)) return;
            Func<Func<bool>, List<bool>> readCollection = self.ReadList<bool>;
            RemoveCollInl(self, addedVersion, removeVersion, readCollection, self.ReadBool);
        }

        [Restores(S, "AddArrayBool")]
        public static void AddArrayBool(Serializer self, int addedVersion, ref bool[] value, bool[] defaultValue)
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddCollectionInternal<bool, bool[]>(addedVersion, ref value, defaultValue,
                    self.ReadArray<bool>, self.WriteArray<bool>, self.ReadBool, self.WriteBool);
                return;
            }
            bool[] array = value;
            WriteArrayInl(self, array, self.WriteBool);
        }

        // value / defaultValue are unused by native.
        [Restores(S, "RemoveArrayBool")]
        public static void RemoveArrayBool(Serializer self, int addedVersion, int removeVersion, ref bool[] value, bool[] defaultValue)
        {
            if (!Serializer.__f_m_isReading(self)) return;
            Func<Func<bool>, bool[]> readCollection = self.ReadArray<bool>;
            RemoveCollInl(self, addedVersion, removeVersion, readCollection, self.ReadBool);
        }

        // ---- byte collections ---------------------------------------------------------------------------------------------

        [Restores(S, "AddListByte")]
        public static void AddListByte(Serializer self, int addedVersion, ref List<byte> value, List<byte> defaultValue)
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddCollectionInternal<byte, List<byte>>(addedVersion, ref value, defaultValue,
                    self.ReadList<byte>, self.WriteList<byte>, self.ReadByte, self.WriteByte);
                return;
            }
            List<byte> list = value;
            WriteListInl(self, list, self.WriteByte);
        }

        [Restores(S, "RemoveListByte")]
        public static void RemoveListByte(Serializer self, int addedVersion, int removeVersion)
        {
            if (!Serializer.__f_m_isReading(self)) return;
            Func<Func<byte>, List<byte>> readCollection = self.ReadList<byte>;
            RemoveCollInl(self, addedVersion, removeVersion, readCollection, self.ReadByte);
        }

        [Restores(S, "AddArrayByte")]
        public static void AddArrayByte(Serializer self, int addedVersion, ref byte[] value, byte[] defaultValue)
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddCollectionInternal<byte, byte[]>(addedVersion, ref value, defaultValue,
                    self.ReadArray<byte>, self.WriteArray<byte>, self.ReadByte, self.WriteByte);
                return;
            }
            byte[] array = value;
            WriteArrayInl(self, array, self.WriteByte);
        }

        [Restores(S, "RemoveArrayByte")]
        public static void RemoveArrayByte(Serializer self, int addedVersion, int removeVersion)
        {
            if (!Serializer.__f_m_isReading(self)) return;
            Func<Func<byte>, byte[]> readCollection = self.ReadArray<byte>;
            RemoveCollInl(self, addedVersion, removeVersion, readCollection, self.ReadByte);
        }

        // ---- string list ----------------------------------------------------------------------------------------------------

        [Restores(S, "RemoveListString")]
        public static void RemoveListString(Serializer self, int addedVersion, int removeVersion)
        {
            if (!Serializer.__f_m_isReading(self)) return;
            Func<Func<string>, List<string>> readCollection = self.ReadList<string>;
            RemoveCollInl(self, addedVersion, removeVersion, readCollection, self.ReadString);
        }

        // ---- Vector3 collections ------------------------------------------------------------------------------------------

        [Restores(S, "AddListVector3")]
        public static void AddListVector3(Serializer self, int addedVersion, ref List<Vector3> value, List<Vector3> defaultValue)
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddCollectionInternal<Vector3, List<Vector3>>(addedVersion, ref value, defaultValue,
                    self.ReadList<Vector3>, self.WriteList<Vector3>,
                    () => ReadVector3(self), val => WriteVector3(self, val));
                return;
            }
            // WriteList<Vector3>(value, <AddListVector3>b__210_1), both inlined.
            List<Vector3> list = value;
            if (list == null)
            {
                self.WriteEncodedInt(-1);
                return;
            }
            int count = list.Count;
            self.WriteEncodedInt(count);
            for (int i = 0; i < count; i++)
            {
                Vector3 val = list[i];
                BinaryWriter writer = Serializer.__f_m_bw(self);
                WriteFloatInl(writer, val.x);
                WriteFloatInl(writer, val.y);
                WriteFloatInl(writer, val.z);
            }
        }

        [Restores(S, "RemoveListVector3")]
        public static void RemoveListVector3(Serializer self, int addedVersion, int removeVersion)
        {
            if (!Serializer.__f_m_isReading(self)) return;
            Func<Func<Vector3>, List<Vector3>> readCollection = self.ReadList<Vector3>;
            Func<Vector3> readValue = () => ReadVector3(self);
            RemoveCollInl(self, addedVersion, removeVersion, readCollection, readValue);
        }

        // Native really uses ReadArray<Vector3> here (no per-element presence byte), although AddArrayVector3 writes one.
        [Restores(S, "RemoveArrayVector3")]
        public static void RemoveArrayVector3(Serializer self, int addedVersion, int removeVersion)
        {
            if (!Serializer.__f_m_isReading(self)) return;
            Func<Func<Vector3>, Vector3[]> readCollection = self.ReadArray<Vector3>;
            Func<Vector3> readValue = () => ReadVector3(self);
            RemoveCollInl(self, addedVersion, removeVersion, readCollection, readValue);
        }

        [Restores(S, "AddArrayVector3")]
        public static void AddArrayVector3(Serializer self, int addedVersion, ref Vector3[] value, Vector3[] defaultValue)
        {
            if (Serializer.__f_m_isReading(self))
            {
                self.AddCollectionInternal<Vector3, Vector3[]>(addedVersion, ref value, defaultValue,
                    self.ReadArrayNullableElements<Vector3>, self.WriteArrayNullableElements<Vector3>,
                    () => ReadVector3(self), val => WriteVector3(self, val));
                return;
            }
            // WriteArrayNullableElements<Vector3>(value, <AddArrayVector3>b__213_1), both inlined.
            Vector3[] array = value;
            if (array == null)
            {
                self.WriteEncodedInt(-1);
                return;
            }
            int length = array.Length;
            self.WriteEncodedInt(length);
            for (int i = 0; i < length; i++)
            {
                Serializer.__f_m_bw(self).Write(true);
                Vector3 val = array[i];
                BinaryWriter writer = Serializer.__f_m_bw(self);
                WriteFloatInl(writer, val.x);
                WriteFloatInl(writer, val.y);
                WriteFloatInl(writer, val.z);
            }
        }

        // ---- the compiler-generated instance lambdas of the Vector3 methods -------------------------------------------------

        // <AddListVector3>b__210_0 (the same native body serves b__211_0, b__212_0 and b__213_0).
        static Vector3 ReadVector3(Serializer self)
        {
            float x = Serializer.__f_m_br(self).ReadSingle();
            float y = Serializer.__f_m_br(self).ReadSingle();
            float z = Serializer.__f_m_br(self).ReadSingle();
            return new Vector3(x, y, z);
        }

        // <AddListVector3>b__210_1 / <AddArrayVector3>b__213_1.
        static void WriteVector3(Serializer self, Vector3 val)
        {
            BinaryWriter writer = Serializer.__f_m_bw(self);
            WriteFloatInl(writer, val.x);
            WriteFloatInl(writer, val.y);
            WriteFloatInl(writer, val.z);
        }

        [Restores(S, "<AddListVector3>b__210_0")]
        public static Vector3 AddListVector3_b__210_0(Serializer self) => ReadVector3(self);

        [Restores(S, "<AddListVector3>b__210_1")]
        public static void AddListVector3_b__210_1(Serializer self, Vector3 val) => WriteVector3(self, val);

        [Restores(S, "<RemoveListVector3>b__211_0")]
        public static Vector3 RemoveListVector3_b__211_0(Serializer self) => ReadVector3(self);

        [Restores(S, "<RemoveArrayVector3>b__212_0")]
        public static Vector3 RemoveArrayVector3_b__212_0(Serializer self) => ReadVector3(self);

        [Restores(S, "<AddArrayVector3>b__213_0")]
        public static Vector3 AddArrayVector3_b__213_0(Serializer self) => ReadVector3(self);

        [Restores(S, "<AddArrayVector3>b__213_1")]
        public static void AddArrayVector3_b__213_1(Serializer self, Vector3 val) => WriteVector3(self, val);
    }
}
