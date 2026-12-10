using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Common;
namespace GGT.Recovery.States {
    public static class RestoredListCollectionsCodex {
        const string L = "Core.Tools.Extensions.ListExtensions";
        [Restores(L,"RemoveMultiple")]
        public static void RemoveMultiple<T>(List<T> a_list, HashSet<T> a_value) {
            foreach (var value in a_value) a_list.Remove(value);
        }
        [Restores(L,"RemoveTop")]
        public static bool RemoveTop<T>(List<T> a_list,T a_value) {
            int top = a_list.Count - 1;
            for(int i = top; i >= 0; i--) {
                object item = a_list[i], value = a_value;
                if ((item == null && value == null) || (item != null && value != null && item.Equals(value))) {
                    a_list.RemoveAt(i);
                    return i == top; // Native return reports whether removed match WAS top, not removal success.
                }
            }
            return false;
        }
        [Restores(L,"AddMultiple")]
        public static void AddMultiple<T>(List<T> a_list,T a_value,int a_quantity) {
            for(int i=0;i<a_quantity;i++) a_list.Add(a_value);
        }
        [Restores(L,"SetValueAtIndex")]
        public static void SetValueAtIndex<T>(List<T> a_list,T a_value,int a_index) where T:IActorComponent {
            int count = a_list.Count;
            if(a_index < 0 || a_index >= count) {
                int missing = unchecked(a_index - count + 1);
                for(int i=0;i<missing;i++) a_list.Add(default);
            }
            a_list[a_index] = a_value;
        }
        [Restores(L,"TryGetIndex")]
        public static bool TryGetIndex<T>(List<T> a_list,int a_index,out T a_value) {
            if(a_index < 0 || a_index > a_list.Count - 1) { a_value=default;return false; }
            a_value=a_list[a_index];return true;
        }
        [Restores(L,"AddAll")]
        public static void AddAll<T>(HashSet<T> a_hashSet,HashSet<T> a_value) {
            if(a_value == null) return;
            foreach(var item in a_value) a_hashSet.Add(item);
        }
        [Restores(L,"RemoveAll")]
        public static void RemoveAll<T>(HashSet<T> a_hashSet,HashSet<T> a_value) {
            if(a_value == null) return;
            foreach(var item in a_value) a_hashSet.Remove(item);
        }
        [Restores(L,"AddAll")]
        public static void AddAll<T>(HashSet<T> a_hashSet,T[] a_value) {
            if(a_value == null) return;
            foreach(var item in a_value) a_hashSet.Add(item);
        }
        [Restores(L,"AddAllKeys")]
        public static void AddAllKeys<K,V>(HashSet<K> a_hashSet,Dictionary<K,V> a_dictionary) {
            if(a_dictionary == null) return;
            foreach(var key in a_dictionary.Keys) a_hashSet.Add(key);
        }
        [Restores(L,"AddCommon")]
        public static void AddCommon<T>(HashSet<T> a_hashSet,T[] a_listA,T[] a_listB) {
            foreach(var item in a_listA) if(a_listB.Contains(item)) a_hashSet.Add(item);
        }
        [Restores(L,"Tally")]
        public static int Tally<T>(List<T> a_list,T a_value) where T:ScriptableObjectWithGUID {
            int count=0;
            foreach(var item in a_list) if(item == a_value) count++;
            return count;
        }
        [Restores(L,"TallyBool")]
        public static int TallyBool(List<bool> a_list) {
            int count=0;foreach(bool item in a_list) if(item) count++;return count;
        }
        [Restores(L,"IsInRange")]
        public static bool IsInRange(IList a_list,int a_index) => a_index >= 0 && a_index <= a_list.Count - 1;
        [Restores(L,"IndexOf")]
        public static int IndexOf<T>(List<T> a_list,T a_value) {
            if(a_list == null) return -1;
            for(int i=0;i<a_list.Count;i++) {
                object item=a_list[i];
                if(item != null && item.Equals(a_value)) return i;
            }
            return -1;
        }
        [Restores(L,"EnqueueUnique")]
        public static void EnqueueUnique<T>(Queue<T> a_queue,T a_value) {
            if(!a_queue.Contains(a_value)) a_queue.Enqueue(a_value);
        }
    }
}
