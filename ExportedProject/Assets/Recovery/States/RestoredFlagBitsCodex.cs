namespace GGT.Recovery.States { public static class RestoredFlagBitsCodex {
const string T="Core.Utils.FlagHelper";
[Restores(T,"IsAllSet")] public static bool AllInt(int flags,int mask)=>(flags&mask)==mask;
[Restores(T,"IsAllSet")] public static bool AllUInt(uint flags,uint mask)=>(flags&mask)==mask;
[Restores(T,"IsAnySet")] public static bool AnyInt(int flags,int mask)=>(flags&mask)!=0;
[Restores(T,"IsAnySet")] public static bool AnyUInt(uint flags,uint mask)=>(flags&mask)!=0;
[Restores(T,"IsAnySet")] public static bool AnyByte(byte flags,byte mask)=>(flags&mask)!=0;
[Restores(T,"IsAnySet")] public static bool AnyULong(ulong flags,ulong mask)=>(flags&mask)!=0;
[Restores(T,"IsAnySet")] public static bool AnyMixed(int flags,uint mask)=>((long)flags&(long)mask)!=0;
[Restores(T,"Set")] public static void SetInt(ref int flags,int mask){flags|=mask;}
[Restores(T,"Set")] public static void SetUInt(ref uint flags,uint mask){flags|=mask;}
[Restores(T,"Set")] public static void SetByte(ref byte flags,byte mask){flags|=mask;}
[Restores(T,"Unset")] public static void UnsetInt(ref int flags,int mask){flags&=~mask;}
[Restores(T,"Unset")] public static void UnsetUInt(ref uint flags,uint mask){flags&=~mask;}
[Restores(T,"Unset")] public static void UnsetULong(ref ulong flags,ulong mask){flags&=~mask;}
}}
