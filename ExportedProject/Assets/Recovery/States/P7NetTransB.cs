using System;
using System.Collections.Generic;
using System.IO;
using Core.Debugging;
using Core.Managers;
using Core.Networking;
using Core.Networking.Platforms;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States
{
    // par7 nettrans: FragmentedPacketConnection (fragmenting / lz4 / first-packet ack protocol), UDPConnection .ctor,
    // ILobbyInfo .cctor. Read from objdis of FragmentedPacketConnection::* (BinaryReader / BinaryWriter / MemoryStream
    // vtable slots resolved with VTableDump on mscorlib).
    public static class P7NetTransB
    {
        // ---------------- FragmentedPacketConnection ----------------

        [Restores("Core.Networking.FragmentedPacketConnection", ".cctor")]
        public static void FPC_cctor()
        {
            FragmentedPacketConnection.__f_s_compressedBuffer() = null;
            FragmentedPacketConnection.__f_s_maxFragmentsPerUpdate() = 12;
            FragmentedPacketConnection.__f_s_fragmentsToSend() = new int[FragmentedPacketConnection.__f_s_maxFragmentsPerUpdate()];
        }

        [Restores("Core.Networking.FragmentedPacketConnection", ".ctor")]
        public static void FPC_ctor(FragmentedPacketConnection self, INetwork a_network)
        {
            FragmentedPacketConnection.__f_m_receivedPackets(self) = new Dictionary<int, PacketFragmentAssembler>();
            FragmentedPacketConnection.__f_m_sharedWriter(self) = new SerializerNetworkWrite();
            FragmentedPacketConnection.__f_m_fragmentAssemblersPool(self) = new List<PacketFragmentAssembler>();
            FragmentedPacketConnection.__f_m_firstPacketFragmentsNotAcked(self) = new HashSet<int>();
            FragmentedPacketConnection.__f_m_lastFragmentIdSent(self) = -1;
            FragmentedPacketConnection.__f_m_lastReceivedCompletePacketId(self) = -1;
            FragmentedPacketConnection.__f_m_receivedPackets(self).Clear();
            FragmentedPacketConnection.__f_m_ackedFirstPacket(self) = false;
            FragmentedPacketConnection.__bf_Network(self) = a_network;
        }

        [Restores("Core.Networking.FragmentedPacketConnection", "get_HasAckedFirstPacket")]
        public static bool FPC_get_HasAckedFirstPacket(FragmentedPacketConnection self)
        {
            if (FragmentedPacketConnection.__bf_Mode(self) == IConnection.UpdateMode.SERVER)
            {
                return FragmentedPacketConnection.__f_m_ackedFirstPacket(self);
            }
            return FragmentedPacketConnection.__f_m_completedFirstPacket(self);
        }

        [Restores("Core.Networking.FragmentedPacketConnection", "set_HasReceivedFirstPacket")]
        public static void FPC_set_HasReceivedFirstPacket(FragmentedPacketConnection self, bool value)
        {
            IConnection.UpdateMode mode = FragmentedPacketConnection.__bf_Mode(self);
            if (mode == IConnection.UpdateMode.CLIENT)
            {
                FragmentedPacketConnection.__f_m_completedFirstPacket(self) = value;
                return;
            }
            if (mode == IConnection.UpdateMode.SERVER)
            {
                FragmentedPacketConnection.__f_m_ackedFirstPacket(self) = value;
                if (value)
                {
                    FragmentedPacketConnection.__f_m_firstPacketBuffer(self) = null;
                    FragmentedPacketConnection.__f_m_firstPacketFragmentsNotAcked(self)?.Clear();
                }
            }
        }

        [Restores("Core.Networking.FragmentedPacketConnection", "Dispose")]
        public static void FPC_Dispose(FragmentedPacketConnection self)
        {
            FragmentedPacketConnection.__f_m_sharedReaderBuffer(self) = null;
        }

        [Restores("Core.Networking.FragmentedPacketConnection", "ReceiveLargePacketAcks")]
        public static void FPC_ReceiveLargePacketAcks(FragmentedPacketConnection self, int fragmentId, BinaryReader br)
        {
            int numFragments = FragmentedPacketConnection.__f_m_firstPacketBufferLength(self) / PacketFragmentAssembler.s_maxFragmentSize + 1; // inlined GetNumFragments
            byte bits = 0;
            for (int i = 0; i < numFragments; i++)
            {
                int bit = i % 8;
                if (bit == 0)
                {
                    bits = br.ReadByte();
                }
                if ((bits & (byte)(1 << (bit & 31))) != 0)
                {
                    FragmentedPacketConnection.__f_m_firstPacketFragmentsNotAcked(self).Remove(i);
                }
            }
            if (FragmentedPacketConnection.__f_m_firstPacketFragmentsNotAcked(self).Count == 0)
            {
                FragmentedPacketConnection.__f_m_ackedFirstPacket(self) = true;
                FragmentedPacketConnection.__f_m_firstPacketBuffer(self) = null;
            }
        }

        [Restores("Core.Networking.FragmentedPacketConnection", "Receive")]
        public static bool FPC_Receive(FragmentedPacketConnection self, byte[] a_data, int a_length, out byte[] a_dataOut, out int a_lengthOut)
        {
            a_dataOut = null;
            a_lengthOut = 0;
            byte[] readBuffer = FragmentedPacketConnection.__f_m_sharedReaderBuffer(self);
            if (readBuffer != null && readBuffer.Length >= a_length)
            {
                Serializer.__f_m_ms(FragmentedPacketConnection.__f_m_sharedReader(self)).Position = 0;
            }
            else
            {
                FragmentedPacketConnection.__f_m_sharedReaderBuffer(self) = new byte[a_length];
                byte[] buffer = FragmentedPacketConnection.__f_m_sharedReaderBuffer(self);
                FragmentedPacketConnection.__f_m_sharedReader(self) = new SerializerNetworkRead(buffer, buffer.Length);
            }
            Buffer.BlockCopy(a_data, 0, FragmentedPacketConnection.__f_m_sharedReaderBuffer(self), 0, a_length);
            BinaryReader br = Serializer.__f_m_br(FragmentedPacketConnection.__f_m_sharedReader(self));
            int packetId = br.ReadInt32();
            if (packetId < 0)
            {
                byte[] raw = Singleton<BufferPool>.Instance.Get(a_length);
                Buffer.BlockCopy(a_data, 0, raw, 0, a_length);
                a_dataOut = raw;
                a_lengthOut = a_length;
                return true;
            }
            if (packetId <= FragmentedPacketConnection.__f_m_lastReceivedCompletePacketId(self))
            {
                return false;
            }
            if (FragmentedPacketConnection.__bf_Mode(self) == IConnection.UpdateMode.SERVER && packetId == 0)
            {
                if (!FragmentedPacketConnection.__f_m_ackedFirstPacket(self))
                {
                    self.ReceiveLargePacketAcks(0, br);
                }
                return false;
            }
            short fragmentIndex = br.ReadInt16();
            int packetLength = br.ReadInt32();
            if (FragmentedPacketConnection.__bf_Mode(self) == IConnection.UpdateMode.CLIENT && packetId > 0)
            {
                FragmentedPacketConnection.__f_m_lastFragmentIdSent(self)++;
                FragmentedPacketConnection.__f_m_completedFirstPacket(self) = true;
            }
            if (!FragmentedPacketConnection.__f_m_receivedPackets(self).TryGetValue(packetId, out PacketFragmentAssembler assembler))
            {
                List<PacketFragmentAssembler> pool = FragmentedPacketConnection.__f_m_fragmentAssemblersPool(self);
                if (pool.Count > 0)
                {
                    assembler = pool[pool.Count - 1];
                    pool.RemoveAt(pool.Count - 1);
                }
                else
                {
                    assembler = new PacketFragmentAssembler();
                }
                assembler.Init(packetLength);
                FragmentedPacketConnection.__f_m_receivedPackets(self).Add(packetId, assembler);
            }
            assembler.AddFragment(fragmentIndex, br, a_length - 10);
            if (!assembler.IsComplete) // approx: inlined get_IsComplete (restored in P7NetTransA)
            {
                return false;
            }
            FragmentedPacketConnection.__f_m_lastReceivedCompletePacketId(self) = packetId;
            assembler.GetPacket(out byte[] packet, out int length); // approx: inlined GetPacket (restored in P7NetTransA)
            int decompressedSize = lz4.GetDecompressedSize(packet, length); // approx: inlined lz4.GetDecompressedSize
            byte[] output = Singleton<BufferPool>.Instance.Get(decompressedSize);
            lz4.Decompress(packet, length, output); // approx: inlined lz4.Decompress (result unused natively)
            self.RemoveOldFragments();
            a_dataOut = output;
            a_lengthOut = decompressedSize;
            return true;
        }

        [Restores("Core.Networking.FragmentedPacketConnection", "SendLargePacketAcks")]
        public static void FPC_SendLargePacketAcks(FragmentedPacketConnection self, int a_fragmentId)
        {
            if (!FragmentedPacketConnection.__f_m_receivedPackets(self).TryGetValue(a_fragmentId, out PacketFragmentAssembler assembler))
            {
                return;
            }
            SerializerNetworkWrite writer = FragmentedPacketConnection.__f_m_sharedWriter(self);
            byte bits = 0;
            int numFragments = PacketFragmentAssembler.__f_m_numFragments(assembler); // inlined NumFragments
            Serializer.__f_m_ms(writer).SetLength(0L);
            Serializer.__f_m_ms(writer).Position = 0L;
            Serializer.__f_m_bw(FragmentedPacketConnection.__f_m_sharedWriter(self)).Write(a_fragmentId);
            for (int i = 0; i < numFragments; i++)
            {
                int bit = i & 7;
                if (assembler.HasReceivedFragment(i)) // approx: inlined HasReceivedFragment (restored in P7NetTransA)
                {
                    bits = (byte)(bits | (1 << (bit & 31)));
                }
                if (bit == 7 || i + 1 == numFragments)
                {
                    Serializer.__f_m_bw(FragmentedPacketConnection.__f_m_sharedWriter(self)).Write(bits);
                    bits = 0;
                }
            }
            Serializer.__f_m_bw(FragmentedPacketConnection.__f_m_sharedWriter(self)).Flush();
            byte[] buffer = Serializer.__f_m_ms(FragmentedPacketConnection.__f_m_sharedWriter(self)).GetBuffer();
            int length = (int)Serializer.__f_m_ms(FragmentedPacketConnection.__f_m_sharedWriter(self)).Length;
            if (!FragmentedPacketConnection.__bf_Network(self).Send(self, buffer, length))
            {
                Log.Error((object)string.Format("Failed to send fragment ack for large packet, fragmentId:{0} length:{1}", a_fragmentId, length), null);
            }
        }

        [Restores("Core.Networking.FragmentedPacketConnection", "Update")]
        public static bool FPC_Update(FragmentedPacketConnection self)
        {
            IConnection.UpdateMode mode = FragmentedPacketConnection.__bf_Mode(self);
            if (mode == IConnection.UpdateMode.CLIENT)
            {
                if (FragmentedPacketConnection.__f_m_completedFirstPacket(self))
                {
                    return true;
                }
                self.SendLargePacketAcks(0);
                return false;
            }
            if (mode != IConnection.UpdateMode.SERVER || FragmentedPacketConnection.__f_m_ackedFirstPacket(self)
                || FragmentedPacketConnection.__f_m_firstPacketBuffer(self) == null)
            {
                return true;
            }
            HashSet<int> notAcked = FragmentedPacketConnection.__f_m_firstPacketFragmentsNotAcked(self);
            int toSend = Math.Min(FragmentedPacketConnection.__f_s_maxFragmentsPerUpdate(), notAcked.Count);
            int count = 0;
            while (count < toSend)
            {
                int index = FragmentedPacketConnection.__f_m_firstPacketSendIndex(self);
                FragmentedPacketConnection.__f_m_firstPacketSendIndex(self) = (index + 1) % FragmentedPacketConnection.__f_m_firstPacketNumFragments(self);
                if (FragmentedPacketConnection.__f_m_firstPacketFragmentsNotAcked(self).Contains(index))
                {
                    FragmentedPacketConnection.__f_s_fragmentsToSend()[count++] = index;
                }
            }
            for (int i = 0; i < count; i++)
            {
                int fragment = FragmentedPacketConnection.__f_s_fragmentsToSend()[i];
                int offset = fragment * PacketFragmentAssembler.s_maxFragmentSize;
                int fragmentLength = Math.Min(FragmentedPacketConnection.__f_m_firstPacketBufferLength(self) - offset, PacketFragmentAssembler.s_maxFragmentSize);
                if (fragmentLength <= 0)
                {
                    continue;
                }
                FragmentedPacketConnection.__f_m_sharedWriter(self).Reset();
                Serializer.__f_m_bw(FragmentedPacketConnection.__f_m_sharedWriter(self)).Write(0);
                Serializer.__f_m_bw(FragmentedPacketConnection.__f_m_sharedWriter(self)).Write((short)fragment);
                Serializer.__f_m_bw(FragmentedPacketConnection.__f_m_sharedWriter(self)).Write(FragmentedPacketConnection.__f_m_firstPacketBufferLength(self));
                for (int k = 0; k < fragmentLength; k++)
                {
                    Serializer.__f_m_bw(FragmentedPacketConnection.__f_m_sharedWriter(self)).Write(FragmentedPacketConnection.__f_m_firstPacketBuffer(self)[offset]);
                    offset++;
                }
                Serializer.__f_m_bw(FragmentedPacketConnection.__f_m_sharedWriter(self)).Flush();
                byte[] buffer = Serializer.__f_m_ms(FragmentedPacketConnection.__f_m_sharedWriter(self)).GetBuffer();
                int length = (int)Serializer.__f_m_ms(FragmentedPacketConnection.__f_m_sharedWriter(self)).Length;
                if (!FragmentedPacketConnection.__bf_Network(self).Send(self, buffer, length))
                {
                    Log.Error((object)string.Format("Failed to send fragment {0} frag length:{1}", 0, fragmentLength), null);
                    return false;
                }
            }
            return false;
        }

        [Restores("Core.Networking.FragmentedPacketConnection", "Send")]
        public static bool FPC_Send(FragmentedPacketConnection self, byte[] a_bytesData, int a_bytesLength, IConnection.SendMode a_sendMode)
        {
            if (a_sendMode == IConnection.SendMode.RAW)
            {
                SerializerNetworkWrite writer = FragmentedPacketConnection.__f_m_sharedWriter(self);
                Serializer.__f_m_ms(writer).SetLength(0L);
                Serializer.__f_m_ms(writer).Position = 0L;
                for (int i = 0; i < a_bytesLength; i++)
                {
                    Serializer.__f_m_bw(FragmentedPacketConnection.__f_m_sharedWriter(self)).Write(a_bytesData[i]);
                }
                Serializer.__f_m_bw(FragmentedPacketConnection.__f_m_sharedWriter(self)).Flush();
                byte[] buffer = Serializer.__f_m_ms(FragmentedPacketConnection.__f_m_sharedWriter(self)).GetBuffer();
                int length = (int)Serializer.__f_m_ms(FragmentedPacketConnection.__f_m_sharedWriter(self)).Length;
                if (FragmentedPacketConnection.__bf_Network(self).Send(self, buffer, length))
                {
                    return true;
                }
                Log.Error((object)string.Format("Failed to send init frag length:{0}", length), null);
                return false;
            }
            int maxSize = lz4.GetMaxCompressedSize(a_bytesLength, 3); // approx: inlined lz4.GetMaxCompressedSize
            if (FragmentedPacketConnection.__f_s_compressedBuffer() == null || FragmentedPacketConnection.__f_s_compressedBuffer().Length < maxSize)
            {
                FragmentedPacketConnection.__f_s_compressedBuffer() = new byte[maxSize];
            }
            int compressedLength = lz4.Compress(a_bytesData, a_bytesLength, FragmentedPacketConnection.__f_s_compressedBuffer(), 3);
            if (compressedLength <= 0)
            {
                Log.Error((object)string.Format("Failed to compress packet ({0}) length:{1}", compressedLength, a_bytesLength), null);
                return false;
            }
            int fragmentId = ++FragmentedPacketConnection.__f_m_lastFragmentIdSent(self);
            if (FragmentedPacketConnection.__bf_Mode(self) == IConnection.UpdateMode.SERVER && !FragmentedPacketConnection.__f_m_ackedFirstPacket(self))
            {
                if (FragmentedPacketConnection.__f_m_firstPacketBuffer(self) != null)
                {
                    throw new Exception("m_firstPacketBuffer already set - should be impossible");
                }
                FragmentedPacketConnection.__f_m_firstPacketBuffer(self) = new byte[compressedLength];
                Buffer.BlockCopy(FragmentedPacketConnection.__f_s_compressedBuffer(), 0, FragmentedPacketConnection.__f_m_firstPacketBuffer(self), 0, compressedLength);
                FragmentedPacketConnection.__f_m_firstPacketNumFragments(self) = PacketFragmentAssembler.GetNumFragments(compressedLength);
                for (int i = 0; i < FragmentedPacketConnection.__f_m_firstPacketNumFragments(self); i++)
                {
                    FragmentedPacketConnection.__f_m_firstPacketFragmentsNotAcked(self).Add(i);
                }
                FragmentedPacketConnection.__f_m_firstPacketSendIndex(self) = 0;
                FragmentedPacketConnection.__f_m_firstPacketBufferLength(self) = compressedLength;
                self.Update();
                return true;
            }
            return self.SendFragments(FragmentedPacketConnection.__f_s_compressedBuffer(), compressedLength,
                PacketFragmentAssembler.GetNumFragments(compressedLength), fragmentId, null);
        }

        [Restores("Core.Networking.FragmentedPacketConnection", "SendFragments")]
        public static bool FPC_SendFragments(FragmentedPacketConnection self, byte[] a_bytes, int a_bytesLength, int numFragments, int fragmentId, HashSet<int> a_ackedFragments)
        {
            int offset = 0;
            for (int i = 0; i < numFragments; i++)
            {
                int fragmentLength = Math.Min(a_bytesLength - offset, PacketFragmentAssembler.s_maxFragmentSize);
                if (a_ackedFragments != null && a_ackedFragments.Contains(i))
                {
                    offset += fragmentLength;
                    continue;
                }
                FragmentedPacketConnection.__f_m_sharedWriter(self).Reset();
                Serializer.__f_m_bw(FragmentedPacketConnection.__f_m_sharedWriter(self)).Write(fragmentId);
                Serializer.__f_m_bw(FragmentedPacketConnection.__f_m_sharedWriter(self)).Write((short)i);
                Serializer.__f_m_bw(FragmentedPacketConnection.__f_m_sharedWriter(self)).Write(a_bytesLength);
                for (int k = 0; k < fragmentLength; k++)
                {
                    Serializer.__f_m_bw(FragmentedPacketConnection.__f_m_sharedWriter(self)).Write(a_bytes[offset++]);
                }
                Serializer.__f_m_bw(FragmentedPacketConnection.__f_m_sharedWriter(self)).Flush();
                byte[] buffer = Serializer.__f_m_ms(FragmentedPacketConnection.__f_m_sharedWriter(self)).GetBuffer();
                int length = (int)Serializer.__f_m_ms(FragmentedPacketConnection.__f_m_sharedWriter(self)).Length;
                if (!FragmentedPacketConnection.__bf_Network(self).Send(self, buffer, length))
                {
                    Log.Error((object)string.Format("Failed to send fragment {0} frag length:{1}", fragmentId, fragmentLength), null);
                    return false;
                }
            }
            return true;
        }

        [Restores("Core.Networking.FragmentedPacketConnection", "RemoveOldFragments")]
        public static void FPC_RemoveOldFragments(FragmentedPacketConnection self)
        {
            using (ThreadSafeListPool<int>.Get(out List<int> toRemove))
            {
                foreach (KeyValuePair<int, PacketFragmentAssembler> entry in FragmentedPacketConnection.__f_m_receivedPackets(self))
                {
                    if (entry.Key < FragmentedPacketConnection.__f_m_lastReceivedCompletePacketId(self))
                    {
                        toRemove.Add(entry.Key);
                        entry.Value?.Release();
                        FragmentedPacketConnection.__f_m_fragmentAssemblersPool(self).Add(entry.Value);
                    }
                }
                foreach (int key in toRemove)
                {
                    FragmentedPacketConnection.__f_m_receivedPackets(self).Remove(key);
                }
            }
        }

        // ---------------- UDPConnection ----------------

        [Restores("Core.Networking.UDPConnection", ".ctor")]
        public static void UDPConnection_ctor(UDPConnection self, INetwork a_network)
        {
            // Native: base(a_network). The placeholder chains to the base .ctor with null, whose helper already did the
            // field initialisation; the only argument-dependent part of it is the Network assignment.
            FragmentedPacketConnection.__bf_Network(self) = a_network;
        }

        [Restores("Core.Networking.UDPConnection", "get_SupportsNoPacketReceivedTimeout")]
        public static bool UDPConnection_get_SupportsNoPacketReceivedTimeout(UDPConnection self)
        {
            return false;
        }

        [Restores("Core.Networking.FragmentedPacketConnection", "get_SupportsNoPacketReceivedTimeout")]
        public static bool FPC_get_SupportsNoPacketReceivedTimeout(FragmentedPacketConnection self)
        {
            return false;
        }

        // ---------------- ILobbyInfo ----------------

        [Restores("Core.Networking.Platforms.ILobbyInfo", ".cctor")]
        public static void ILobbyInfo_cctor()
        {
            ILobbyInfo.OnLobbyLoaded = new Callback<ILobbyInfo>();
        }
    }
}
