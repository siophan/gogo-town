using System;
using UnityEngine;
namespace GGT.Recovery {
    // Recovered from ScriptableObjectWithGUID Equals/GetHashCode native implementations.
    public static class TownDataSemantics {
        public static bool EqualsTyped(object owner,object other) {
            if(ReferenceEquals(owner,other))return true;
            return other!=null&&BootAssets.UidEquals(R.Get(owner,"GUID"),R.Get(other,"GUID"));
        }
        public static bool EqualsObject(object owner,object other) {
            if(other!=null&&R.Type("Core.Common.ScriptableObjectWithGUID").IsInstanceOfType(other))return EqualsTyped(owner,other);
            // Native implementation falls back to UnityEngine.Object.Equals for non-data objects.
            if(other!=null&&!(other is UnityEngine.Object))return false;
            return (UnityEngine.Object)owner==(UnityEngine.Object)other;
        }
        public static int Hash(object owner) {
            if(!R.Flag(owner,"m_hashCached")){R.Set(owner,"m_cachedHashCode",BootAssets.UidHash(R.Get(owner,"GUID")));R.Set(owner,"m_hashCached",true);}
            return (int)R.Get(owner,"m_cachedHashCode");
        }
        // Same xorshift32 step and seed initialisation used by Rando.SeededNext(lower,upper,seed).
        public static int SeededNext(int lower,int upper,int seed) {
            if(lower>upper)throw new ArgumentOutOfRangeException(nameof(upper));if(lower==upper)return lower;
            uint x=unchecked((uint)seed*0xD523648A),y=0x32378FC7,z=0xD55F8767,w=0x104AA1AD;
            int sample;
            do {uint t=x^(x<<11);x=y;y=z;z=w;w=((w>>11)^t)>>8^w^t;sample=(int)(w&0x7FFFFFFF);}while(sample==int.MaxValue);
            return lower+sample%(upper-lower);
        }
    }
}
