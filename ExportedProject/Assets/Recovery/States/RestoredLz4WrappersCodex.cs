using System;
using System.Runtime.InteropServices;

namespace GGT.Recovery.States
{
    public static class RestoredLz4WrappersCodex
    {
        // The native API was linked inside GameAssembly. The replacement plugin
        // preserves its four exported ABI contracts; these declarations are not
        // additional recovered managed methods.
        private const string NativeLibrary = "ggt_lz4";

        [DllImport(NativeLibrary, EntryPoint = "Unity_LZ4_compressSize", CallingConvention = CallingConvention.Cdecl)]
        private static extern int CompressSize(int length, int level);

        [DllImport(NativeLibrary, EntryPoint = "Unity_LZ4_compress", CallingConvention = CallingConvention.Cdecl)]
        private static extern int CompressNative(IntPtr input, int length, IntPtr output, int capacity, int level);

        [DllImport(NativeLibrary, EntryPoint = "Unity_LZ4_uncompressSize", CallingConvention = CallingConvention.Cdecl)]
        private static extern int DecompressedSizeNative(IntPtr input, int length);

        [DllImport(NativeLibrary, EntryPoint = "Unity_LZ4_decompress", CallingConvention = CallingConvention.Cdecl)]
        private static extern int DecompressNative(IntPtr input, int length, IntPtr output, int capacity);

        [Restores("lz4", "GetMaxCompressedSize")]
        public static int GetMaxCompressedSize(int length, int level)
        {
            return unchecked(CompressSize(length, level) + 19);
        }

        [Restores("lz4", "Compress")]
        public static int Compress(byte[] input, int length, byte[] output, int level)
        {
            if (input == null || length <= 0)
            {
                return 0;
            }

            int capacity = GetMaxCompressedSize(length, level);
            if (capacity <= 0 || output.Length < capacity)
            {
                return 0;
            }

            GCHandle inputHandle = GCHandle.Alloc(input, GCHandleType.Pinned);
            GCHandle outputHandle = GCHandle.Alloc(output, GCHandleType.Pinned);
            int result = CompressNative(inputHandle.AddrOfPinnedObject(), length,
                outputHandle.AddrOfPinnedObject(), capacity, level);
            inputHandle.Free();
            outputHandle.Free();
            return result < 0 ? 0 : result;
        }

        [Restores("lz4", "Compress_Alloc")]
        public static byte[] CompressAlloc(byte[] input, int level)
        {
            if (input == null || input.Length == 0)
            {
                return null;
            }

            int capacity = GetMaxCompressedSize(input.Length, level);
            if (capacity <= 0)
            {
                return null;
            }

            byte[] scratch = new byte[capacity];
            GCHandle inputHandle = GCHandle.Alloc(input, GCHandleType.Pinned);
            GCHandle outputHandle = GCHandle.Alloc(scratch, GCHandleType.Pinned);
            int length = CompressNative(inputHandle.AddrOfPinnedObject(), input.Length,
                outputHandle.AddrOfPinnedObject(), capacity, level);
            byte[] result = null;
            if (length > 0)
            {
                result = new byte[length];
                Array.Copy(scratch, result, length);
            }

            inputHandle.Free();
            outputHandle.Free();
            return result;
        }

        [Restores("lz4", "GetDecompressedSize")]
        public static int GetDecompressedSize(byte[] input, int length)
        {
            GCHandle inputHandle = GCHandle.Alloc(input, GCHandleType.Pinned);
            int size = DecompressedSizeNative(inputHandle.AddrOfPinnedObject(), length);
            inputHandle.Free();
            return size;
        }

        [Restores("lz4", "Decompress")]
        public static bool Decompress(byte[] input, int length, byte[] output)
        {
            if (input == null || input.Length == 0)
            {
                return true;
            }

            GCHandle inputHandle = GCHandle.Alloc(input, GCHandleType.Pinned);
            int capacity = DecompressedSizeNative(inputHandle.AddrOfPinnedObject(), length);
            GCHandle outputHandle = GCHandle.Alloc(output, GCHandleType.Pinned);
            bool result = DecompressNative(inputHandle.AddrOfPinnedObject(), length,
                outputHandle.AddrOfPinnedObject(), capacity) == 0;
            inputHandle.Free();
            outputHandle.Free();
            return result;
        }

        [Restores("lz4", "Decompress_Alloc")]
        public static byte[] DecompressAlloc(byte[] input, int length)
        {
            if (input == null || input.Length == 0)
            {
                return null;
            }

            GCHandle inputHandle = GCHandle.Alloc(input, GCHandleType.Pinned);
            int capacity = DecompressedSizeNative(inputHandle.AddrOfPinnedObject(), length);
            byte[] output = new byte[capacity];
            GCHandle outputHandle = GCHandle.Alloc(output, GCHandleType.Pinned);
            int status = DecompressNative(inputHandle.AddrOfPinnedObject(), length,
                outputHandle.AddrOfPinnedObject(), output.Length);
            byte[] result = status == 0 ? output : null;
            inputHandle.Free();
            outputHandle.Free();
            return result;
        }
    }
}
