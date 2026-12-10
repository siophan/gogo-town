using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace GGT.Recovery {
    public static class BootAssets {
        public static readonly List<UnityEngine.Object> Objects=new List<UnityEngine.Object>();
        static IDictionary Dict(object o,string name)=>(IDictionary)R.Ensure(o,name);
        static long[] Data(object value)=>value==null?null:R.Get(value,"m_data") as long[];
        static bool ValidUidData(long[] data) => data != null && data.Length == 2 && data[0] != 0 && data[1] != 0;
        public static bool UidValid(object value) => ValidUidData(Data(value));
        public static bool UidEquals(object a, object b)
        {
            var x = Data(a);
            var y = Data(b);
            bool validX = ValidUidData(x), validY = ValidUidData(y);
            if (!validX || !validY) return validX == validY;
            return x[0] == y[0] && x[1] == y[1];
        }
        public static bool UidEqualsObject(object a,object b)=>b!=null&&b.GetType()==a.GetType()&&UidEquals(a,b);
        public static bool UidNotEquals(object a,object b)=>!UidEquals(a,b);
        public static int UidHash(object value){var d=Data(value);return d==null||d.Length!=2?0:unchecked((int)(d[0]^(d[0]>>32)^d[1]^(d[1]>>32)));}
        public static int UidCompare(object a,object b){var x=Data(a);var y=Data(b);if(x==null||x.Length!=2)return y==null||y.Length!=2?0:-1;if(y==null||y.Length!=2)return 1;int c=x[0].CompareTo(y[0]);return c!=0?c:x[1].CompareTo(y[1]);}
        public static bool UidLess(object a,object b)=>UidCompare(a,b)<0;
        public static bool UidGreater(object a,object b)=>UidCompare(a,b)>0;
        public static IEnumerator Preload(object owner) {
            var root=R.Type("Core.Common.ScriptableObjectWithGUID");
            var byType=Dict(owner,"m_scriptableObjects");var byUid=Dict(owner,"m_uidToSO");
            byType.Clear();byUid.Clear();Objects.Clear();var seen=new HashSet<UnityEngine.Object>();
            var labels=(string[])R.Get(owner,"m_addressableIdsToLoad");R.Set(owner,"m_loadingCount",labels.Length);
            int count=0;
            foreach(var label in labels) {
                foreach(var path in ExportedAssets.Paths(label,root)) {
                    var asset=ExportedAssets.Load(path,root);if(!seen.Add(asset))continue;
                    var type=asset.GetType();if(!byType.Contains(type))byType[type]=Activator.CreateInstance(byType.GetType().GetGenericArguments()[1]);
                    ((IList)byType[type]).Add(asset);Objects.Add(asset);
                    R.Set(asset,"m_threadSafeName",asset.name);var uid=R.Get(asset,"GUID");
                    if(UidValid(uid)&&!byUid.Contains(uid))byUid.Add(uid,asset);
                    if(++count%64==0)yield return null;
                }
                R.Set(owner,"m_loadingCount",(int)R.Get(owner,"m_loadingCount")-1);
            }
            Sort(owner);Debug.Log("[Recovery] AssetManager loaded "+Objects.Count+" real assets across "+labels.Length+" labels; GUID index="+byUid.Count);
        }
        public static void Sort(object owner) {
            var all=Dict(owner,"m_uidToSO").Values.Cast<UnityEngine.Object>().OrderBy(x=>x,Comparer<UnityEngine.Object>.Create((a,b)=>UidCompare(R.Get(a,"GUID"),R.Get(b,"GUID")))).ToList();
            var index=Dict(owner,"m_indexToSO");var reverse=Dict(owner,"m_soToIndex");var levels=Dict(owner,"m_indexToLevelSO");var reverseLevels=Dict(owner,"m_levelSoToIndex");
            index.Clear();reverse.Clear();levels.Clear();reverseLevels.Clear();
            for(int i=0;i<all.Count;i++){index[i]=all[i];reverse[all[i]]=i;if(R.Type("Core.Level.LevelData").IsInstanceOfType(all[i])){int n=(int)R.Get(all[i],"LevelIndex");levels[n]=all[i];reverseLevels[all[i]]=n;}}
        }
        public static List<T> GetTyped<T>(object owner)=>Objects.OfType<T>().ToList();
        public static T FirstTyped<T>(object owner)=>Objects.OfType<T>().FirstOrDefault();
        public static T GuidTyped<T>(object owner,object guid)=>Objects.Where(o=>UidEquals(R.Get(o,"GUID"),guid)).OfType<T>().FirstOrDefault();
    }
}
