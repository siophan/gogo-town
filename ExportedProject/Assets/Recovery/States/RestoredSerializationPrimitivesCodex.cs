using System;
using System.IO;
using System.Text;
using Core.Serialization;

namespace GGT.Recovery.States {
    // Native evidence: Core/Serialization/Serializer{,Read,Write}.txt in Recovery/native-analysis/IsilDump/DWC.Core.
    // Version gates affect reading only: writers always emit the field. Encoded ints use one byte for -1..253,
    // otherwise 0xFF followed by a signed little-endian Int32 (not .NET's seven-bit integer encoding).
    public static class RestoredSerializationPrimitivesCodex {
        const string S = "Core.Serialization.Serializer";
        const string R = "Core.Serialization.SerializerRead";
        const string W = "Core.Serialization.SerializerWrite";
        [Restores(S, ".ctor")]
        public static void Construct(Serializer self, bool isReading) => Serializer.__f_m_isReading(self) = isReading;
        [Restores(S, "Reset")]
        public static void Reset(Serializer self) { self.MemoryStream.SetLength(0); self.MemoryStream.Position = 0; }
        [Restores(S, "get_BinaryReader")]
        public static BinaryReader GetBinaryReader(Serializer self) => Serializer.__f_m_br(self);
        [Restores(S, "get_BinaryWriter")]
        public static BinaryWriter GetBinaryWriter(Serializer self) => Serializer.__f_m_bw(self);
        [Restores(S, "get_MemoryStream")]
        public static MemoryStream GetMemoryStream(Serializer self) => Serializer.__f_m_ms(self);
        [Restores(S, "get_IsReading")]
        public static bool GetIsReading(Serializer self) => Serializer.__f_m_isReading(self);
        [Restores(S, "get_IsWriting")]
        public static bool GetIsWriting(Serializer self) => !Serializer.__f_m_isReading(self);
        [Restores(S, "get_DontSendOverNetwork")]
        public static Serializer GetDontSendOverNetwork(Serializer self) => self.IsNetworking ? null : self;
        [Restores(S, "get_OnlySendOverNetwork")]
        public static Serializer GetOnlySendOverNetwork(Serializer self) => self.IsNetworking ? self : null;
        [Restores(S, "get_ReadInt16")]
        public static Func<short> GetReadInt16(Serializer self) {
            ref var cached = ref Serializer.__f_m_readInt16(self);
            if (cached == null && Serializer.__f_m_br(self) != null) cached = Serializer.__f_m_br(self).ReadInt16;
            return cached;
        }
        [Restores(S, "get_WriteInt16")]
        public static Action<short> GetWriteInt16(Serializer self) {
            ref var cached = ref Serializer.__f_m_writeInt16(self);
            if (cached == null && Serializer.__f_m_bw(self) != null) cached = Serializer.__f_m_bw(self).Write;
            return cached;
        }
        [Restores(S, "get_ReadFloat")]
        public static Func<float> GetReadFloat(Serializer self) {
            ref var cached = ref Serializer.__f_m_readFloat(self);
            if (cached == null && Serializer.__f_m_br(self) != null) cached = Serializer.__f_m_br(self).ReadSingle;
            return cached;
        }
        [Restores(S, "get_WriteFloat")]
        public static Action<float> GetWriteFloat(Serializer self) {
            ref var cached = ref Serializer.__f_m_writeFloat(self);
            if (cached == null && Serializer.__f_m_bw(self) != null) cached = Serializer.__f_m_bw(self).Write;
            return cached;
        }
        [Restores(S, "get_ReadByte")]
        public static Func<byte> GetReadByte(Serializer self) {
            ref var cached = ref Serializer.__f_m_readByte(self);
            if (cached == null && Serializer.__f_m_br(self) != null) cached = Serializer.__f_m_br(self).ReadByte;
            return cached;
        }
        [Restores(S, "get_WriteByte")]
        public static Action<byte> GetWriteByte(Serializer self) {
            ref var cached = ref Serializer.__f_m_writeByte(self);
            if (cached == null && Serializer.__f_m_bw(self) != null) cached = Serializer.__f_m_bw(self).Write;
            return cached;
        }
        [Restores(S, "get_ReadEncodedInt")]
        public static Func<int> GetReadEncodedInt(Serializer self) {
            ref var cached = ref Serializer.__f_m_readInt(self);
            if (cached == null && Serializer.__f_m_br(self) != null) cached = self.ReadEncodedIntInternal;
            return cached;
        }
        [Restores(S, "get_WriteEncodedInt")]
        public static Action<int> GetWriteEncodedInt(Serializer self) {
            ref var cached = ref Serializer.__f_m_writeInt(self);
            if (cached == null && Serializer.__f_m_bw(self) != null) cached = self.WriteEncodedIntInternal;
            return cached;
        }
        [Restores(S, "get_ReadDouble")]
        public static Func<double> GetReadDouble(Serializer self) {
            ref var cached = ref Serializer.__f_m_readDouble(self);
            if (cached == null && Serializer.__f_m_br(self) != null) cached = Serializer.__f_m_br(self).ReadDouble;
            return cached;
        }
        [Restores(S, "get_WriteDouble")]
        public static Action<double> GetWriteDouble(Serializer self) {
            ref var cached = ref Serializer.__f_m_writeDouble(self);
            if (cached == null && Serializer.__f_m_bw(self) != null) cached = Serializer.__f_m_bw(self).Write;
            return cached;
        }
        [Restores(S, "get_ReadLong")]
        public static Func<long> GetReadLong(Serializer self) {
            ref var cached = ref Serializer.__f_m_readLong(self);
            if (cached == null && Serializer.__f_m_br(self) != null) cached = Serializer.__f_m_br(self).ReadInt64;
            return cached;
        }
        [Restores(S, "get_WriteLong")]
        public static Action<long> GetWriteLong(Serializer self) {
            ref var cached = ref Serializer.__f_m_writeLong(self);
            if (cached == null && Serializer.__f_m_bw(self) != null) cached = Serializer.__f_m_bw(self).Write;
            return cached;
        }
        [Restores(S, "get_ReadBool")]
        public static Func<bool> GetReadBool(Serializer self) {
            ref var cached = ref Serializer.__f_m_readBool(self);
            if (cached == null && Serializer.__f_m_br(self) != null) cached = Serializer.__f_m_br(self).ReadBoolean;
            return cached;
        }
        [Restores(S, "get_WriteBool")]
        public static Action<bool> GetWriteBool(Serializer self) {
            ref var cached = ref Serializer.__f_m_writeBool(self);
            if (cached == null && Serializer.__f_m_bw(self) != null) cached = Serializer.__f_m_bw(self).Write;
            return cached;
        }
        [Restores(S, "get_ReadString")]
        public static Func<string> GetReadString(Serializer self) {
            ref var cached = ref Serializer.__f_m_readString(self);
            if (cached == null && Serializer.__f_m_br(self) != null) cached = Serializer.__f_m_br(self).ReadString;
            return cached;
        }
        [Restores(S, "get_WriteString")]
        public static Action<string> GetWriteString(Serializer self) {
            ref var cached = ref Serializer.__f_m_writeString(self);
            if (cached == null && Serializer.__f_m_bw(self) != null) cached = Serializer.__f_m_bw(self).Write;
            return cached;
        }
        [Restores(S, "ReadEncodedIntInternal")]
        public static int ReadEncodedInt(Serializer self) {
            int value = Serializer.__f_m_br(self).ReadByte() - 1;
            return value == 254 ? Serializer.__f_m_br(self).ReadInt32() : value;
        }
        [Restores(S, "WriteEncodedIntInternal")]
        public static void WriteEncodedInt(Serializer self, int val) {
            var writer = Serializer.__f_m_bw(self);
            uint encoded = unchecked((uint)(val + 1));
            if (encoded <= 254) writer.Write((byte)encoded);
            else { writer.Write((byte)255); writer.Write(val); }
        }
        [Restores(S, "WriteVersion")]
        public static void WriteVersion(Serializer self, int a_version) { self.WriteEncodedInt(a_version); self.Version = a_version; }
        [Restores(S, "ReadVersion")]
        public static int ReadVersion(Serializer self) { int version = self.ReadEncodedInt(); self.Version = version; return version; }
        [Restores(S, "AddInternal")]
        public static void AddInternal<T>(Serializer self, int addedVersion, ref T value, T defaultValue, Func<T> readValue, Action<T> writeValue) {
            if (!self.IsReading) writeValue(value);
            else value = self.Version < addedVersion ? defaultValue : readValue();
        }
        [Restores(S, "RemoveInternal")]
        public static void RemoveInternal<T>(Serializer self, int addedVersion, int removedVersion, Func<T> readValue) {
            if (self.IsReading && self.Version >= addedVersion && self.Version < removedVersion) readValue();
        }
        [Restores(S, "AddFloat")]
        public static void AddFloat(Serializer self, int addedVersion, ref float value, float defaultValue) =>
            AddInternal(self, addedVersion, ref value, defaultValue, self.ReadFloat, self.WriteFloat);
        [Restores(S, "AddDouble")]
        public static void AddDouble(Serializer self, int addedVersion, ref double value, double defaultValue) =>
            AddInternal(self, addedVersion, ref value, defaultValue, self.ReadDouble, self.WriteDouble);
        [Restores(S, "AddByte")]
        public static void AddByte(Serializer self, int addedVersion, ref byte value, byte defaultValue) =>
            AddInternal(self, addedVersion, ref value, defaultValue, self.ReadByte, self.WriteByte);
        [Restores(S, "AddLong")]
        public static void AddLong(Serializer self, int addedVersion, ref long value, long defaultValue) =>
            AddInternal(self, addedVersion, ref value, defaultValue, self.ReadLong, self.WriteLong);
        [Restores(S, "AddInternalLong")]
        public static void AddInternalLong(Serializer self, int addedVersion, ref long value, long defaultValue) =>
            AddInternal(self, addedVersion, ref value, defaultValue, self.ReadLong, self.WriteLong);
        [Restores(S, "AddBool")]
        public static void AddBool(Serializer self, int addedVersion, ref bool value, bool defaultValue) =>
            AddInternal(self, addedVersion, ref value, defaultValue, self.ReadBool, self.WriteBool);
        [Restores(S, "AddInt")]
        public static void AddInt(Serializer self, int addedVersion, ref int value, int defaultValue) =>
            AddInternal(self, addedVersion, ref value, defaultValue, self.ReadEncodedInt, self.WriteEncodedInt);
        [Restores(S, "AddShort")]
        public static void AddShort(Serializer self, int addedVersion, ref short value, short defaultValue) =>
            AddInternal(self, addedVersion, ref value, defaultValue, self.ReadInt16, self.WriteInt16);
        [Restores(S, "AddString")]
        public static void AddString(Serializer self, int addedVersion, ref string value, string defaultValue) =>
            AddInternal(self, addedVersion, ref value, defaultValue, self.ReadString, self.WriteString);
        [Restores(S, "RemoveFloat")]
        public static void RemoveFloat(Serializer self, int addedVersion, int removedVersion) =>
            RemoveInternal(self, addedVersion, removedVersion, self.ReadFloat);
        [Restores(S, "RemoveDouble")]
        public static void RemoveDouble(Serializer self, int addedVersion, int removedVersion) =>
            RemoveInternal(self, addedVersion, removedVersion, self.ReadDouble);
        [Restores(S, "RemoveByte")]
        public static void RemoveByte(Serializer self, int addedVersion, int removedVersion) =>
            RemoveInternal(self, addedVersion, removedVersion, self.ReadByte);
        [Restores(S, "RemoveLong")]
        public static void RemoveLong(Serializer self, int addedVersion, int removedVersion) =>
            RemoveInternal(self, addedVersion, removedVersion, self.ReadLong);
        [Restores(S, "RemoveULong")]
        public static void RemoveULong(Serializer self, int addedVersion, int removedVersion) =>
            RemoveInternal(self, addedVersion, removedVersion, self.ReadLong);
        [Restores(S, "RemoveBool")]
        public static void RemoveBool(Serializer self, int addedVersion, int removedVersion) =>
            RemoveInternal(self, addedVersion, removedVersion, self.ReadBool);
        [Restores(S, "RemoveInt")]
        public static void RemoveInt(Serializer self, int addedVersion, int removedVersion) =>
            RemoveInternal(self, addedVersion, removedVersion, self.ReadEncodedInt);
        [Restores(S, "RemoveString")]
        public static void RemoveString(Serializer self, int addedVersion, int removedVersion) =>
            RemoveInternal(self, addedVersion, removedVersion, self.ReadString);
        [Restores(S, "AddInternalFloat")]
        public static void AddInternalFloat(Serializer self, int addedVersion, ref float value, float defaultValue) {
            // Native writes the float's exact bits using BinaryWriter.Write(Int32).
            if (!self.IsReading) self.BinaryWriter.Write(BitConverter.SingleToInt32Bits(value));
            else value = self.Version < addedVersion ? defaultValue : self.BinaryReader.ReadSingle();
        }
        [Restores(R, ".ctor")]
        public static void ReaderConstruct(SerializerRead self) => Construct(self, true);
        [Restores(R, ".ctor")]
        public static void ReaderConstruct(SerializerRead self, MemoryStream ms) {
            Construct(self, true);
            Serializer.__f_m_ms(self) = ms;
            Serializer.__f_m_br(self) = new BinaryReader(ms, Encoding.Default, true);
        }
        [Restores(R, "Init")]
        public static void ReaderInit(SerializerRead self, byte[] a_bytes) {
            Serializer.__f_m_br(self)?.Dispose();
            Serializer.__f_m_br(self) = null;
            var stream = new MemoryStream(a_bytes, true);
            Serializer.__f_m_ms(self) = stream;
            Serializer.__f_m_br(self) = new BinaryReader(stream, Encoding.Default, true);
            // Native does not clear cached delegates here; callers must observe its reuse contract.
        }
        [Restores(W, ".ctor")]
        public static void WriterConstruct(SerializerWrite self) => WriterConstruct(self, 0);
        [Restores(W, ".ctor")]
        public static void WriterConstruct(SerializerWrite self, int a_capacity) {
            Construct(self, false);
            var stream = a_capacity > 0 ? new MemoryStream(a_capacity) : new MemoryStream();
            Serializer.__f_m_ms(self) = stream;
            Serializer.__f_m_bw(self) = new BinaryWriter(stream, Encoding.Default, true);
        }
        [Restores(W, "get_Offset")]
        public static int WriterOffset(SerializerWrite self) => unchecked((int)self.MemoryStream.Position);
        static void DisposeStreams(Serializer self) {
            Serializer.__f_m_bw(self)?.Dispose(); Serializer.__f_m_bw(self) = null;
            Serializer.__f_m_br(self)?.Dispose(); Serializer.__f_m_br(self) = null;
            Serializer.__f_m_ms(self)?.Close(); Serializer.__f_m_ms(self) = null;
        }
        [Restores(R, "Dispose")]
        public static void ReaderDispose(SerializerRead self) => DisposeStreams(self);
        [Restores(W, "Dispose")]
        public static void WriterDispose(SerializerWrite self) => DisposeStreams(self);
        // ReadArray/WriteArray and AddArrayLong native layout: encoded count (-1 for null), then values.
        [Restores(S, "ReadArray")]
        public static T[] ReadArray<T>(Serializer self, Func<T> readValue) {
            int count = self.ReadEncodedInt();
            if (count == -1) return null;
            var values = new T[count];
            for (int i = 0; i < count; i++) values[i] = readValue();
            return values;
        }
        [Restores(S, "WriteArray")]
        public static void WriteArray<T>(Serializer self, T[] value, Action<T> writeValue) {
            self.WriteEncodedInt(value == null ? -1 : value.Length);
            if (value != null) foreach (var item in value) writeValue(item);
        }
        [Restores(S, "AddArrayLong")]
        public static void AddArrayLong(Serializer self, int addedVersion, ref long[] value, long[] defaultValue) {
            if (!self.IsReading) self.WriteArray(value, self.WriteLong);
            else value = self.Version < addedVersion ? defaultValue : self.ReadArray(self.ReadLong);
        }
        // UID.AddSerialize native 0x180D27FC0: pre-59 reads an encoded array, modern layout is two Int64s.
        // Writes ALWAYS use the modern layout, irrespective of Serializer.Version (same rule as scalars).
        [Restores("Core.Utils.UID", "AddSerialize")]
        public static void UIDSerialize(ref Core.Utils.UID self, Serializer a_serializer, int a_version) {
            ref var data = ref Core.Utils.UID.__f_m_data(ref self);
            if (a_serializer.IsReading && a_serializer.Version < 59) {
                a_serializer.AddArrayLong(a_version, ref data, new long[2]);
                return;
            }
            if (a_serializer.IsReading) data = new long[2];
            if (data == null || data.Length != 2) {
                long zero = 0;
                a_serializer.AddLong(a_version, ref zero, 0);
                a_serializer.AddLong(a_version, ref zero, 0);
                return;
            }
            a_serializer.AddLong(a_version, ref data[0], 0);
            a_serializer.AddLong(a_version, ref data[1], 0);
        }
        // Native wraps these calls in a profiler marker; only that instrumentation is omitted.
        [Restores("Core.Serialization.SerializationExtensions", "SerializeClass")]
        public static void SerializeClass<T>(Serializer a_serializer, T childSerializer) where T : IChildSerializer => childSerializer.SerializeChild(a_serializer);
        [Restores("Core.Serialization.SerializationExtensions", "SerializeStruct")]
        public static void SerializeStruct<T>(Serializer a_serializer, ref T childSerializer) where T : IChildSerializer => childSerializer.SerializeChild(a_serializer);
    }
}
