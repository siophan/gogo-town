using System;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States {
    // Evidence: Core/Utils/UID.txt. Unsigned seta/jbe against zero means nonzero,
    // including negative Int64 halves; ISIL's signed <= rendering is not authoritative.
    public static class RestoredUIDCodex {
        const string U = "Core.Utils.UID";
        static bool Valid(long[] data) => data != null && data.Length == 2 && data[0] != 0 && data[1] != 0;
        [Restores(U,"get_Data")]
        public static long[] Data(ref UID self) => UID.__f_m_data(ref self);
        [Restores(U,"Create")]
        public static UID Create(long a_a,long a_b) { UID value=default;UID.__f_m_data(ref value)=new[]{a_a,a_b};return value; }
        [Restores(U,"Create")]
        public static UID Create(long[] a_longs) => UID.Create(a_longs[0],a_longs[1]);
        [Restores(U,"Create")]
        public static UID Create(string hex) {
            UID value=default;var data=new long[2];UID.__f_m_data(ref value)=data;
            if(hex.Length==32) { data[0]=Convert.ToInt64(hex.Substring(0,16),16);data[1]=Convert.ToInt64(hex.Substring(16),16); }
            return value;
        }
        [Restores(U,"Create")]
        public static UID Create() {
            // Native is Guid.NewGuid().ToByteArray(), then big-endian packing of each eight bytes.
            // Guid's internal little-endian fields are intentionally not normalized to its textual form.
            byte[] bytes=Guid.NewGuid().ToByteArray();ulong first=0,second=0;
            for(int i=0;i<8;i++) { first=(first<<8)|bytes[i];second=(second<<8)|bytes[i+8]; }
            return UID.Create(unchecked((long)first),unchecked((long)second));
        }
        [Restores(U,"CreateFromUnityGUID")]
        public static UID CreateUnity(string a_value) { UID uid=UID.Create(a_value);uid.SwapEndianness();return uid; }
        [Restores(U,"SwapEndianBytes")]
        public static ulong Swap(ref UID self,ulong x) {
            x=(x>>32)|(x<<32);
            x=((x&0xFFFF0000FFFF0000UL)>>16)|((x&0x0000FFFF0000FFFFUL)<<16);
            return ((x&0xFF00FF00FF00FF00UL)>>8)|((x&0x00FF00FF00FF00FFUL)<<8);
        }
        [Restores(U,"SwapEndianness")]
        public static void SwapInPlace(ref UID self) {
            var data=UID.__f_m_data(ref self);if(!Valid(data))return;
            data[0]=unchecked((long)self.SwapEndianBytes((ulong)data[0]));
            data[1]=unchecked((long)self.SwapEndianBytes((ulong)data[1]));
        }
        [Restores(U,"ToString")]
        public static string Format(ref UID self) {
            var data=UID.__f_m_data(ref self);return Valid(data)?string.Format("{0:x16}{1:x16}",data[0],data[1]):"Invalid UID";
        }
        [Restores(U,"ToStringSwapEndianness")]
        public static string FormatSwapped(ref UID self) {
            var data=UID.__f_m_data(ref self);
            return Valid(data)?string.Format("{0:x16}{1:x16}",self.SwapEndianBytes((ulong)data[0]),self.SwapEndianBytes((ulong)data[1])):"Invalid UID";
        }
        [Restores(U,"RemoveSerialize")]
        public static void Remove(ref UID self,Serializer a_serializer,int a_addedVersion,int a_removedVersion) {
            if(a_serializer.Version>=59) {a_serializer.RemoveLong(a_addedVersion,a_removedVersion);a_serializer.RemoveLong(a_addedVersion,a_removedVersion);}
            else if(a_serializer.IsReading&&a_serializer.Version>=a_addedVersion&&a_serializer.Version<a_removedVersion)
                a_serializer.ReadArray(a_serializer.ReadLong);
        }
        [Restores(U,"Read")]
        public static UID Read(Serializer a_read,int a_version) {
            UID value=UID.Create(0,0);value.AddSerialize(a_read,a_version);return value;
        }
    }
}
