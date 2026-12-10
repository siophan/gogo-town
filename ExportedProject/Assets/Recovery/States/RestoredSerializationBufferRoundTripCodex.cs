using System;
using System.IO;
using System.Threading;
using Core.Platform;
using Core.Serialization;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredSerializationBufferRoundTripCodex
    {
        private const string ManagerType = "Core.Serialization.SerializationManager";

        [Restores(ManagerType, "GetSerializer")]
        public static Serializer GetSerializer(SerializationManager self, int id, bool write)
        {
            return write ? (Serializer)self.GetWriteSerializer(id) : self.GetReadSerializer(id);
        }

        [Restores(ManagerType, "GetWriteSerializer")]
        public static SerializerWrite GetWriteSerializer(SerializationManager self, int id)
        {
            self.InitWriter();
            int offset = unchecked((int)SerializationManager.__f_m_serializerWrite(self).MemoryStream.Position);
            SerializationManager.__f_m_tocGuidToOffset(self).Add(id, offset);
            SerializationManager.__f_m_serializerWrite(self).Version = (int)SerializationVersion.LatestMasterVersion;
            return SerializationManager.__f_m_serializerWrite(self);
        }

        [Restores(ManagerType, "GetReadSerializer")]
        public static SerializerRead GetReadSerializer(SerializationManager self, int id)
        {
            if (!SerializationManager.__f_m_tocGuidToOffset(self).TryGetValue(id, out int offset))
            {
                return null;
            }

            // Both virtual Position assignments occur in the original native body.
            SerializationManager.__f_m_serializerRead(self).MemoryStream.Position = offset;
            SerializationManager.__f_m_serializerRead(self).MemoryStream.Position = offset;
            SerializationManager.__f_m_serializerRead(self).Version = SerializationManager.__f_m_serializerReadVersion(self);
            SerializationManager.__f_m_serializerRead(self).ReleaseMode = SerializationManager.__f_m_serializerReleaseMode(self);
            return SerializationManager.__f_m_serializerRead(self);
        }

        [Restores(ManagerType, "SetReadVersion")]
        public static void SetReadVersion(SerializationManager self, int version)
        {
            SerializationManager.__f_m_serializerReadVersion(self) = version;
            if (SerializationManager.__f_m_serializerRead(self) != null)
            {
                SerializationManager.__f_m_serializerRead(self).Version = version;
            }
        }

        [Restores(ManagerType, "SetReadReleaseMode")]
        public static void SetReadReleaseMode(SerializationManager self, int releaseMode)
        {
            SerializationManager.__f_m_serializerReleaseMode(self) = releaseMode;
            if (SerializationManager.__f_m_serializerRead(self) != null)
            {
                SerializationManager.__f_m_serializerRead(self).ReleaseMode = releaseMode;
            }
        }

        [Restores(ManagerType, "SetBuildVersion")]
        public static void SetBuildVersion(SerializationManager self, string buildVersion)
        {
            SerializationManager.__f_m_serializerBuildVersion(self) = buildVersion;
            if (SerializationManager.__f_m_serializerRead(self) != null)
            {
                SerializationManager.__f_m_serializerRead(self).BuildVersion = buildVersion;
            }
        }

        [Restores(ManagerType, "InitWriter")]
        public static void InitWriter(SerializationManager self)
        {
            if (SerializationManager.__f_m_serializerWrite(self) != null)
            {
                return;
            }

            self.Clear();
            SerializationManager.__f_m_serializerWrite(self) = Interlocked.Exchange(ref SerializationManager.__f_m_pooledWriter(self), null);
            if (SerializationManager.__f_m_serializerWrite(self) == null)
            {
                SerializationManager.__f_m_serializerWrite(self) = new SerializerWrite(SerializationManager.__f_m_writeCapacityHint(self));
            }

            SerializationManager.__f_m_serializerWrite(self).BinaryWriter.Write(0);
        }

        [Restores(ManagerType, "Clear")]
        public static void Clear(SerializationManager self)
        {
            SerializationManager.__f_m_tocGuidToOffset(self).Clear();
            if (SerializationManager.__f_m_serializerWrite(self) != null)
            {
                self.ReleaseWriter(SerializationManager.__f_m_serializerWrite(self));
                SerializationManager.__f_m_serializerWrite(self) = null;
            }

            SerializerRead reader = SerializationManager.__f_m_serializerRead(self);
            if (reader != null)
            {
                // Native Clear inlines reader disposal and leaves its MemoryStream field intact.
                if (Serializer.__f_m_bw(reader) != null)
                {
                    Serializer.__f_m_bw(reader).Dispose();
                    Serializer.__f_m_bw(reader) = null;
                }
                if (Serializer.__f_m_br(reader) != null)
                {
                    Serializer.__f_m_br(reader).Dispose();
                    Serializer.__f_m_br(reader) = null;
                }

                SerializationManager.__f_m_serializerRead(self) = null;
            }
        }

        [Restores(ManagerType, "ReleaseWriter")]
        public static void ReleaseWriter(SerializationManager self, SerializerWrite writer)
        {
            if (writer == null)
            {
                return;
            }

            writer.MemoryStream.SetLength(0);
            writer.MemoryStream.Position = 0;
            if (Interlocked.CompareExchange(ref SerializationManager.__f_m_pooledWriter(self), writer, null) != null)
            {
                writer.Dispose();
            }
        }

        [Restores(ManagerType, "DetachSaveWriter")]
        public static SerializerWrite DetachSaveWriter(SerializationManager self, ref byte[] buffer, ref int length)
        {
            self.InitWriter();
            BinaryWriter binary = SerializationManager.__f_m_serializerWrite(self).BinaryWriter;
            binary.Flush();
            int tocOffset = unchecked((int)SerializationManager.__f_m_serializerWrite(self).MemoryStream.Position);
            binary.Write(SerializationManager.__f_m_tocGuidToOffset(self).Count);
            foreach (var entry in SerializationManager.__f_m_tocGuidToOffset(self))
            {
                binary.Write(entry.Key);
                binary.Write(entry.Value);
            }

            binary.Seek(0, SeekOrigin.Begin);
            binary.Write(tocOffset);
            binary.Flush();
            SerializerWrite writer = SerializationManager.__f_m_serializerWrite(self);
            SerializationManager.__f_m_serializerWrite(self) = null;
            buffer = writer.MemoryStream.GetBuffer();
            length = unchecked((int)writer.MemoryStream.Length);
            if (length > SerializationManager.__f_m_writeCapacityHint(self))
            {
                SerializationManager.__f_m_writeCapacityHint(self) = unchecked(length + length / 4);
            }

            return writer;
        }

        [Restores(ManagerType, "LoadAsync")]
        public static void LoadAsync(SerializationManager self, string filename, TownProfileInfo profile, Action<SaveErrorCode> onFailed, Action<byte[], Texture2D> onSuccess)
        {
            // The two native display-class callbacks are represented locally; no extra original method count.
            SerializationManager.__f_m_saveLoad(self).LoadAsync(filename, profile,
                error =>
                {
                    self.Clear();
                    onFailed(error);
                },
                (meta, bytes, icon) =>
                {
                    var stream = new MemoryStream(bytes, true);
                    self.Clear();
                    SerializationManager.__f_m_serializerRead(self) = new SerializerRead(stream);
                    BinaryReader binary = SerializationManager.__f_m_serializerRead(self).BinaryReader;
                    int tocOffset = binary.ReadInt32();
                    long dataOffset = stream.Position;
                    stream.Position = tocOffset;
                    int entries = binary.ReadInt32();
                    for (int i = 0; i < entries; i++)
                    {
                        int id = binary.ReadInt32();
                        int offset = binary.ReadInt32();
                        SerializationManager.__f_m_tocGuidToOffset(self).Add(id, offset);
                    }

                    stream.Position = dataOffset;
                    onSuccess(meta, icon);
                });
        }
    }
}
