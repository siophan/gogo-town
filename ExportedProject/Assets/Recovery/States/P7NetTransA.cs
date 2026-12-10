using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Core.Debugging;
using Core.Managers;
using Core.Networking;


namespace GGT.Recovery.States
{
    // par7 nettrans: buffer pools, encoding utils, packet cache, fragment assembler.
    public static class P7NetTransA
    {
        // ---------------- BufferPool ----------------

        [Restores("Core.Networking.BufferPool", ".ctor")]
        public static void BufferPool_ctor(BufferPool self)
        {
            BufferPool.__f_m_buckets(self) = new Dictionary<int, Stack<byte[]>>();
            BufferPool.__f_m_lock(self) = new object();
        }

        [Restores("Core.Networking.BufferPool", "FreeMemory")]
        public static void BufferPool_FreeMemory(BufferPool self)
        {
            lock (BufferPool.__f_m_lock(self))
            {
                BufferPool.__f_m_buckets(self).Clear();
            }
        }

        [Restores("Core.Networking.BufferPool", "DebugGetNumBytesAllocated")]
        public static int BufferPool_DebugGetNumBytesAllocated(BufferPool self)
        {
            int total = 0;
            lock (BufferPool.__f_m_lock(self))
            {
                foreach (Stack<byte[]> stack in BufferPool.__f_m_buckets(self).Values)
                {
                    foreach (byte[] array in stack)
                    {
                        total += array.Length;
                    }
                }
            }
            return total;
        }

        [Restores("Core.Networking.BufferPool", "Get")]
        public static byte[] BufferPool_Get(BufferPool self, int a_minLength)
        {
            int bucket = 16; // inlined GetBucketSize
            if (a_minLength > bucket)
            {
                do { bucket += bucket; } while (bucket < a_minLength);
            }
            lock (BufferPool.__f_m_lock(self))
            {
                if (BufferPool.__f_m_buckets(self).TryGetValue(bucket, out Stack<byte[]> stack) && stack.Count > 0)
                {
                    return stack.Pop();
                }
            }
            return new byte[bucket];
        }

        [Restores("Core.Networking.BufferPool", "Release")]
        public static void BufferPool_Release(BufferPool self, byte[] a_array)
        {
            if (a_array == null)
            {
                return;
            }
            int bucket = 16; // inlined GetBucketSize(a_array.Length)
            if (a_array.Length > bucket)
            {
                do { bucket += bucket; } while (bucket < a_array.Length);
            }
            lock (BufferPool.__f_m_lock(self))
            {
                if (!BufferPool.__f_m_buckets(self).TryGetValue(bucket, out Stack<byte[]> stack))
                {
                    stack = new Stack<byte[]>();
                    BufferPool.__f_m_buckets(self)[bucket] = stack;
                }
                stack.Push(a_array);
            }
        }

        [Restores("Core.Networking.BufferPool", "GetBucketSize")]
        public static int BufferPool_GetBucketSize(int a_length)
        {
            int size = 16;
            if (a_length > size)
            {
                do { size += size; } while (size < a_length);
            }
            return size;
        }

        // ---------------- ScopedBufferPoolRelease ----------------

        [Restores("Core.Networking.ScopedBufferPoolRelease", ".ctor")]
        public static void ScopedBufferPoolRelease_ctor(ref ScopedBufferPoolRelease self, byte[] a_buffer)
        {
            ScopedBufferPoolRelease.__f_m_buffer(ref self) = a_buffer;
        }

        [Restores("Core.Networking.ScopedBufferPoolRelease", "Dispose")]
        public static void ScopedBufferPoolRelease_Dispose(ref ScopedBufferPoolRelease self)
        {
            if (ScopedBufferPoolRelease.__f_m_buffer(ref self) != null)
            {
                Singleton<BufferPool>.Instance.Release(ScopedBufferPoolRelease.__f_m_buffer(ref self));
                ScopedBufferPoolRelease.__f_m_buffer(ref self) = null;
            }
        }

        // ---------------- DatagramBufferPool ----------------

        [Restores("Core.Networking.DatagramBufferPool", ".ctor")]
        public static void DatagramBufferPool_ctor(DatagramBufferPool self, int blockSize, int preallocate, int maxBlocks)
        {
            DatagramBufferPool.__f_m_free(self) = new Stack<IntPtr>();
            DatagramBufferPool.__f_m_inFlight(self) = new HashSet<IntPtr>();
            if (blockSize <= 0)
            {
                throw new ArgumentOutOfRangeException("blockSize");
            }
            if (preallocate < 0)
            {
                throw new ArgumentOutOfRangeException("preallocate");
            }
            DatagramBufferPool.__bf_BlockSize(self) = blockSize;
            DatagramBufferPool.__bf_MaxBlocks(self) = maxBlocks;
            for (int i = 0; i < preallocate; i++)
            {
                DatagramBufferPool.__f_m_free(self).Push(Marshal.AllocHGlobal(DatagramBufferPool.__bf_BlockSize(self)));
                DatagramBufferPool.__f_m_totalBlocksAllocated(self)++;
            }
        }

        [Restores("Core.Networking.DatagramBufferPool", "get_FreeCount")]
        public static int DatagramBufferPool_get_FreeCount(DatagramBufferPool self)
        {
            return DatagramBufferPool.__f_m_free(self).Count;
        }

        [Restores("Core.Networking.DatagramBufferPool", "get_InFlightCount")]
        public static int DatagramBufferPool_get_InFlightCount(DatagramBufferPool self)
        {
            return DatagramBufferPool.__f_m_inFlight(self).Count;
        }

        [Restores("Core.Networking.DatagramBufferPool", "GetDebugInfo")]
        public static string DatagramBufferPool_GetDebugInfo(DatagramBufferPool self)
        {
            Stack<IntPtr> free = DatagramBufferPool.__f_m_free(self);
            HashSet<IntPtr> inFlight = DatagramBufferPool.__f_m_inFlight(self);
            int blockSize = DatagramBufferPool.__bf_BlockSize(self);
            return string.Format("FreeSize:{0} InFlight:{1}, FreeSizeBytes:{2} InFlightBytes:{3}",
                new object[] { free.Count, inFlight.Count, free.Count * blockSize, inFlight.Count * blockSize });
        }

        [Restores("Core.Networking.DatagramBufferPool", "GetBuffer")]
        public static IntPtr DatagramBufferPool_GetBuffer(DatagramBufferPool self)
        {
            IntPtr ptr;
            if (DatagramBufferPool.__f_m_free(self).Count > 0)
            {
                ptr = DatagramBufferPool.__f_m_free(self).Pop();
            }
            else
            {
                if (DatagramBufferPool.__bf_MaxBlocks(self) > 0
                    && DatagramBufferPool.__f_m_totalBlocksAllocated(self) >= DatagramBufferPool.__bf_MaxBlocks(self))
                {
                    throw new InvalidOperationException("UnmanagedBufferPool exhausted (MaxBlocks reached).");
                }
                ptr = Marshal.AllocHGlobal(DatagramBufferPool.__bf_BlockSize(self));
                DatagramBufferPool.__f_m_totalBlocksAllocated(self)++;
            }
            DatagramBufferPool.__f_m_inFlight(self).Add(ptr);
            return ptr;
        }

        [Restores("Core.Networking.DatagramBufferPool", "Return")]
        public static bool DatagramBufferPool_Return(DatagramBufferPool self, IntPtr a_ptr)
        {
            if (DatagramBufferPool.__f_m_inFlight(self).Remove(a_ptr))
            {
                DatagramBufferPool.__f_m_free(self).Push(a_ptr);
                return true;
            }
            return false;
        }

        [Restores("Core.Networking.DatagramBufferPool", "Dispose")]
        public static void DatagramBufferPool_Dispose(DatagramBufferPool self)
        {
            foreach (IntPtr ptr in DatagramBufferPool.__f_m_inFlight(self))
            {
                Marshal.FreeHGlobal(ptr);
            }
            DatagramBufferPool.__f_m_inFlight(self).Clear();
            while (DatagramBufferPool.__f_m_free(self).Count > 0)
            {
                Marshal.FreeHGlobal(DatagramBufferPool.__f_m_free(self).Pop());
            }
            DatagramBufferPool.__f_m_totalBlocksAllocated(self) = 0;
        }

        // ---------------- EncodingUtils ----------------

        [Restores("Core.Networking.EncodingUtils", "PackIntsToLong")]
        public static long EncodingUtils_PackIntsToLong(int a, int b)
        {
            return ((long)a << 32) | (uint)b;
        }

        [Restores("Core.Networking.EncodingUtils", "UnpackLongToInts")]
        public static void EncodingUtils_UnpackLongToInts(long a_long, out int a, out int b)
        {
            a = (int)(a_long >> 32);
            b = (int)a_long;
        }

        [Restores("Core.Networking.EncodingUtils", "CreateDelta")]
        public static byte[] EncodingUtils_CreateDelta(byte[] oldData, byte[] newData)
        {
            byte[] delta = new byte[newData.Length];
            for (int i = 0; i < newData.Length; i++)
            {
                if (i < oldData.Length)
                {
                    delta[i] = (byte)(oldData[i] ^ newData[i]);
                }
                else
                {
                    delta[i] = newData[i];
                }
            }
            return delta;
        }

        [Restores("Core.Networking.EncodingUtils", "ApplyDelta")]
        public static byte[] EncodingUtils_ApplyDelta(byte[] oldData, byte[] delta)
        {
            byte[] result = new byte[delta.Length];
            for (int i = 0; i < delta.Length; i++)
            {
                if (i < oldData.Length)
                {
                    result[i] = (byte)(oldData[i] ^ delta[i]);
                }
                else
                {
                    result[i] = delta[i];
                }
            }
            return result;
        }

        [Restores("Core.Networking.EncodingUtils", "DecodeDeltaPatch")]
        public static void EncodingUtils_DecodeDeltaPatch(byte[] a_previousData, List<byte> a_patch, List<byte> a_patchHeader,
            int a_headerBitLength, ref int a_patchIndex, ref int a_headerBitIndex, out byte[] a_newData)
        {
            a_newData = null;
            List<byte> data = new List<byte>();
            int end = a_headerBitIndex + a_headerBitLength;
            int i = 0;
            while (a_headerBitIndex < end)
            {
                byte header = a_patchHeader[a_headerBitIndex / 8];
                if ((header & (byte)(1 << (a_headerBitIndex % 8))) != 0)
                {
                    data.Add(a_previousData[i]);
                }
                else
                {
                    data.Add(a_patch[a_patchIndex++]);
                }
                a_headerBitIndex++;
                i++;
            }
            a_newData = data.ToArray();
        }

        [Restores("Core.Networking.EncodingUtils", "EncodeDeltaPatch")]
        public static int EncodingUtils_EncodeDeltaPatch(byte[] a_previousData, byte[] a_newData, List<byte> a_patch,
            List<byte> a_patchHeader, ref int a_patchHeaderBitIndex, bool a_forceFullUpdate)
        {
            if (a_previousData == a_newData)
            {
                return 0;
            }
            int headerBitIndex = a_patchHeaderBitIndex;
            int startBit = headerBitIndex % 8;
            int startByte = headerBitIndex / 8;
            byte current = startBit > 0 ? a_patchHeader[startByte] : (byte)0;
            using (ThreadSafeListPool<byte>.Get(out List<byte> patch))
            using (ThreadSafeListPool<byte>.Get(out List<byte> header))
            {
                int bit = startBit;
                bool changed = false;
                for (int i = 0; i < a_newData.Length; i++)
                {
                    if (!a_forceFullUpdate && a_previousData != null && i < a_previousData.Length && a_previousData[i] == a_newData[i])
                    {
                        current = (byte)(current | (1 << (bit & 31)));
                    }
                    else
                    {
                        changed = true;
                        patch.Add(a_newData[i]);
                        current = (byte)(current & ~(1 << (bit & 31)));
                    }
                    bit++;
                    if (bit == 8)
                    {
                        header.Add(current);
                        current = 0;
                        bit = 0;
                    }
                    headerBitIndex++;
                }
                if (!changed)
                {
                    return 0;
                }
                int previousBitIndex = a_patchHeaderBitIndex;
                a_patchHeaderBitIndex = headerBitIndex;
                if (bit != 0)
                {
                    header.Add(current);
                }
                a_patch.AddRange(patch);
                if (startBit > 0)
                {
                    if (a_patchHeader.Count > 0)
                    {
                        a_patchHeader.RemoveAt(a_patchHeader.Count - 1);
                    }
                }
                a_patchHeader.AddRange(header);
                return a_patchHeaderBitIndex - previousBitIndex;
            }
        }

        [Restores("Core.Networking.EncodingUtils", "EncodeRLE")]
        public static List<byte> EncodingUtils_EncodeRLE(List<byte> a_data)
        {
            if (a_data == null || a_data.Count == 0)
            {
                return null;
            }
            List<byte> result = new List<byte>();
            byte count = 1;
            for (int i = 1; i < a_data.Count; i++)
            {
                byte previous = a_data[i - 1];
                if (a_data[i] == previous && count < byte.MaxValue)
                {
                    count++;
                }
                else
                {
                    result.Add(count);
                    result.Add(previous);
                    count = 1;
                }
            }
            result.Add(count);
            result.Add(a_data[a_data.Count - 1]);
            return result;
        }

        [Restores("Core.Networking.EncodingUtils", "DecodeRLE")]
        public static List<byte> EncodingUtils_DecodeRLE(List<byte> a_data)
        {
            List<byte> result = new List<byte>();
            for (int i = 0; i < a_data.Count; i += 2)
            {
                byte count = a_data[i];
                byte value = a_data[i + 1];
                for (int j = 0; j < count; j++)
                {
                    result.Add(value);
                }
            }
            return result;
        }

        // ---------------- PacketFragmentAssembler ----------------

        [Restores("Core.Networking.PacketFragmentAssembler", ".cctor")]
        public static void PacketFragmentAssembler_cctor()
        {
            // approx: static readonly field is not assignable from the helper; set through reflection
            typeof(PacketFragmentAssembler).GetField("s_maxFragmentSize", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .SetValue(null, 1190);
        }

        [Restores("Core.Networking.PacketFragmentAssembler", "Init")]
        public static void PacketFragmentAssembler_Init(PacketFragmentAssembler self, int a_numBytes)
        {
            int numFragments = a_numBytes / PacketFragmentAssembler.s_maxFragmentSize + 1;
            PacketFragmentAssembler.__f_m_numFragments(self) = numFragments;
            if (PacketFragmentAssembler.__f_m_receivedFragments(self) == null)
            {
                PacketFragmentAssembler.__f_m_receivedFragments(self) = new HashSet<int>(numFragments);
            }
            else
            {
                PacketFragmentAssembler.__f_m_receivedFragments(self).Clear();
            }
            PacketFragmentAssembler.__f_m_packetLength(self) = a_numBytes;
            if (PacketFragmentAssembler.__f_m_packet(self) != null)
            {
                Singleton<BufferPool>.Instance.Release(PacketFragmentAssembler.__f_m_packet(self));
            }
            PacketFragmentAssembler.__f_m_packet(self) = Singleton<BufferPool>.Instance.Get(a_numBytes);
        }

        [Restores("Core.Networking.PacketFragmentAssembler", "Release")]
        public static void PacketFragmentAssembler_Release(PacketFragmentAssembler self)
        {
            if (PacketFragmentAssembler.__f_m_packet(self) != null)
            {
                Singleton<BufferPool>.Instance.Release(PacketFragmentAssembler.__f_m_packet(self));
            }
            PacketFragmentAssembler.__f_m_packet(self) = null;
            PacketFragmentAssembler.__f_m_receivedFragments(self).Clear();
            PacketFragmentAssembler.__f_m_numFragments(self) = 0;
            PacketFragmentAssembler.__f_m_packetLength(self) = 0;
        }

        [Restores("Core.Networking.PacketFragmentAssembler", "get_NumReceivedFragments")]
        public static int PacketFragmentAssembler_get_NumReceivedFragments(PacketFragmentAssembler self)
        {
            return PacketFragmentAssembler.__f_m_receivedFragments(self).Count;
        }

        [Restores("Core.Networking.PacketFragmentAssembler", "get_IsComplete")]
        public static bool PacketFragmentAssembler_get_IsComplete(PacketFragmentAssembler self)
        {
            return PacketFragmentAssembler.__f_m_receivedFragments(self).Count == PacketFragmentAssembler.__f_m_numFragments(self);
        }

        [Restores("Core.Networking.PacketFragmentAssembler", "HasReceivedFragment")]
        public static bool PacketFragmentAssembler_HasReceivedFragment(PacketFragmentAssembler self, int a_index)
        {
            return PacketFragmentAssembler.__f_m_receivedFragments(self).Contains(a_index);
        }

        [Restores("Core.Networking.PacketFragmentAssembler", "GetNumFragments")]
        public static int PacketFragmentAssembler_GetNumFragments(int a_numBytes)
        {
            return a_numBytes / PacketFragmentAssembler.s_maxFragmentSize + 1;
        }

        [Restores("Core.Networking.PacketFragmentAssembler", "AddFragment")]
        public static bool PacketFragmentAssembler_AddFragment(PacketFragmentAssembler self, int a_index, BinaryReader a_fragment, int a_fragmentLength)
        {
            if (a_index < 0 || a_index >= PacketFragmentAssembler.__f_m_numFragments(self) || a_fragment == null
                || a_fragmentLength > PacketFragmentAssembler.s_maxFragmentSize)
            {
                return false;
            }
            if (!PacketFragmentAssembler.__f_m_receivedFragments(self).Add(a_index))
            {
                return false;
            }
            int offset = a_index * PacketFragmentAssembler.s_maxFragmentSize;
            try // approx: protected range and catch type inferred from the handler (it only logs and rethrows)
            {
                for (int i = 0; i < a_fragmentLength; i++)
                {
                    PacketFragmentAssembler.__f_m_packet(self)[i + offset] = a_fragment.ReadByte();
                }
            }
            catch (Exception)
            {
                Log.Error((object)string.Format("Error - 0 {0} {1} {2}", PacketFragmentAssembler.__f_m_packet(self).Length, offset, a_fragmentLength), null);
                throw;
            }
            return true;
        }

        [Restores("Core.Networking.PacketFragmentAssembler", "GetPacket")]
        public static bool PacketFragmentAssembler_GetPacket(PacketFragmentAssembler self, out byte[] a_packet, out int a_packetLength)
        {
            if (PacketFragmentAssembler.__f_m_receivedFragments(self).Count == PacketFragmentAssembler.__f_m_numFragments(self))
            {
                a_packetLength = PacketFragmentAssembler.__f_m_packetLength(self);
                a_packet = PacketFragmentAssembler.__f_m_packet(self);
                return true;
            }
            a_packet = null;
            a_packetLength = 0;
            return false;
        }

        // ---------------- PacketCache ----------------

        [Restores("Core.Networking.PacketCache", ".ctor")]
        public static void PacketCache_ctor(PacketCache self, int maxPackets, int slabSize)
        {
            PacketCache.__f_m_maxPackets(self) = maxPackets;
            PacketCache.__f_m_slabSize(self) = slabSize;
            PacketCache.__f_m_items(self) = new PacketCache.CacheItem[maxPackets];
            PacketCache.__f_m_slab(self) = new byte[slabSize];
        }

        [Restores("Core.Networking.PacketCache", "AddToCache")]
        public static void PacketCache_AddToCache(PacketCache self, SerializedComponentId a_compId, byte[] a_bytes, int a_bytesLength, int a_packetId)
        {
            if (a_bytesLength > PacketCache.__f_m_slabSize(self))
            {
                return;
            }
            PacketCache.CacheItem[] items = PacketCache.__f_m_items(self);
            PacketCache.__f_m_head(self) = (PacketCache.__f_m_head(self) + 1) % PacketCache.__f_m_maxPackets(self);
            if (PacketCache.__f_m_count(self) < PacketCache.__f_m_maxPackets(self))
            {
                PacketCache.__f_m_count(self)++;
            }
            int head = PacketCache.__f_m_head(self);
            if (PacketCache.__f_m_slabHead(self) + a_bytesLength > PacketCache.__f_m_slabSize(self))
            {
                PacketCache.__f_m_slabHead(self) = 0;
            }
            int offset = PacketCache.__f_m_slabHead(self);
            Buffer.BlockCopy(a_bytes, 0, PacketCache.__f_m_slab(self), offset, a_bytesLength);
            PacketCache.__f_m_slabHead(self) += a_bytesLength;
            items[head] = new PacketCache.CacheItem
            {
                CompId = a_compId,
                PacketId = a_packetId,
                Offset = offset,
                BytesLength = a_bytesLength
            };
        }

        [Restores("Core.Networking.PacketCache", "HasMatchingPacket")]
        public static bool PacketCache_HasMatchingPacket(PacketCache self, SerializedComponentId a_compId, int a_packetId, byte[] a_bytes, int a_bytesLength)
        {
            ReadOnlySpan<byte> bytes = new ReadOnlySpan<byte>(a_bytes, 0, a_bytesLength);
            int count = PacketCache.__f_m_count(self);
            for (int i = 0; i < count; i++)
            {
                int index = (PacketCache.__f_m_head(self) - i + PacketCache.__f_m_maxPackets(self) - 1) % PacketCache.__f_m_maxPackets(self);
                PacketCache.CacheItem item = PacketCache.__f_m_items(self)[index];
                if (item.PacketId <= a_packetId && item.CompId == a_compId)
                {
                    if (item.BytesLength != a_bytesLength)
                    {
                        return false;
                    }
                    return new ReadOnlySpan<byte>(PacketCache.__f_m_slab(self), item.Offset, item.BytesLength).SequenceEqual(bytes);
                }
            }
            return false;
        }

        // ---------------- PacketCacheManager ----------------

        [Restores("Core.Networking.PacketCacheManager", ".ctor")]
        public static void PacketCacheManager_ctor(PacketCacheManager self, int maxPacketsPerActor, int slabSizePerActor)
        {
            PacketCacheManager.__f_m_actorCaches(self) = new Dictionary<int, PacketCache>();
            PacketCacheManager.__f_m_slabSizePerActor(self) = slabSizePerActor;
            PacketCacheManager.__f_m_maxPacketsPerActor(self) = maxPacketsPerActor;
        }

        [Restores("Core.Networking.PacketCacheManager", "GetOrCreateCache")]
        public static PacketCache PacketCacheManager_GetOrCreateCache(PacketCacheManager self, int actorId)
        {
            if (!PacketCacheManager.__f_m_actorCaches(self).TryGetValue(actorId, out PacketCache cache))
            {
                cache = new PacketCache(PacketCacheManager.__f_m_maxPacketsPerActor(self), PacketCacheManager.__f_m_slabSizePerActor(self)); // approx: inlined PacketCache .ctor (restored above)
                PacketCacheManager.__f_m_actorCaches(self)[actorId] = cache;
            }
            return cache;
        }

        [Restores("Core.Networking.PacketCacheManager", "AddToCache")]
        public static void PacketCacheManager_AddToCache(PacketCacheManager self, int actorId, SerializedComponentId compId, byte[] bytes, int bytesLength, int packetId)
        {
            self.GetOrCreateCache(actorId).AddToCache(compId, bytes, bytesLength, packetId); // approx: inlined PacketCache.AddToCache (restored above)
        }

        [Restores("Core.Networking.PacketCacheManager", "HasMatchingPacket")]
        public static bool PacketCacheManager_HasMatchingPacket(PacketCacheManager self, int actorId, SerializedComponentId compId, int packetId, byte[] bytes, int bytesLength)
        {
            if (PacketCacheManager.__f_m_actorCaches(self).TryGetValue(actorId, out PacketCache cache))
            {
                return cache.HasMatchingPacket(compId, packetId, bytes, bytesLength);
            }
            return false;
        }
    }
}
