using System;
using System.Collections.Generic;
using Core.Tools.Extensions;
namespace GGT.Recovery.States {
    // Native Core/Tools/Extensions/DictionaryExtensions.txt; already-restored CreateAndAdd,
    // plain Clone and AddTally(key,quantity) remain owned by their existing files.
    public static class RestoredDictionaryCollectionsCodex {
        const string D = "Core.Tools.Extensions.DictionaryExtensions";
        [Restores(D, "TryRemove")]
        public static bool TryRemove<K,V>(Dictionary<K,List<V>> a_dictionary, K a_key, V a_value) {
            if (a_dictionary == null || !a_dictionary.TryGetValue(a_key, out var values)) return false;
            bool removed = values.Remove(a_value);
            if (values.Count == 0) a_dictionary.Remove(a_key);
            return removed;
        }
        [Restores(D, "TryRemove")]
        public static bool TryRemove<K,V>(Dictionary<K,HashSet<V>> a_dictionary, K a_key, V a_value) {
            if (a_dictionary == null || !a_dictionary.TryGetValue(a_key, out var values)) return false;
            bool removed = values.Remove(a_value);
            if (values.Count == 0) a_dictionary.Remove(a_key);
            return removed;
        }
        [Restores(D, "CloneDictionaryHashset")]
        public static Dictionary<K,HashSet<V>> CloneDictionaryHashset<K,V>(Dictionary<K,HashSet<V>> a_dictionary) {
            var result = new Dictionary<K,HashSet<V>>();
            foreach (var pair in a_dictionary) result[pair.Key] = new HashSet<V>(pair.Value, EqualityComparer<V>.Default);
            return result;
        }
        [Restores(D, "CloneNested")]
        public static Dictionary<K,Dictionary<K2,V2>> CloneNested<K,K2,V2>(Dictionary<K,Dictionary<K2,V2>> a_dictionary,
            Dictionary<K,Dictionary<K2,V2>> a_dictionaryOut) {
            if (a_dictionaryOut == null) a_dictionaryOut = new Dictionary<K,Dictionary<K2,V2>>();
            foreach (var pair in a_dictionary) a_dictionaryOut[pair.Key] = DictionaryExtensions.Clone(pair.Value);
            return a_dictionaryOut;
        }
        [Restores(D, "AddRange")]
        public static void AddRange<K,V>(Dictionary<K,V> source, Dictionary<K,V> a_collection) {
            // Literal strings recovered from 0x184D4F328 and 0x184D4F330.
            if (a_collection == null) throw new ArgumentNullException("collection dictionary is null");
            if (source == null) return;
            foreach (var pair in a_collection) {
                if (source.ContainsKey(pair.Key)) throw new Exception(string.Format("Duplicate Key {0}", pair.Key));
                source.Add(pair.Key, pair.Value);
            }
        }
        [Restores(D, "AddTally")]
        public static void AddTally<K>(Dictionary<K,int> a_dictionary, List<K> a_values) {
            foreach (var key in a_values) {
                a_dictionary.TryAdd(key, 0);
                a_dictionary[key] = unchecked(a_dictionary[key] + 1);
            }
        }
        [Restores(D, "AddMax")]
        public static void AddMax<K>(Dictionary<K,int> a_dictionary, K a_key, int a_value) {
            a_dictionary.TryAdd(a_key, 0);
            a_dictionary[a_key] = Math.Max(a_dictionary[a_key], a_value);
        }
        [Restores(D, "RemoveTally")]
        public static void RemoveTally<K>(Dictionary<K,int> a_dictionary, K a_key, int a_quantity) {
            if (!a_dictionary.TryGetValue(a_key, out int count)) return;
            count = unchecked(count - a_quantity);
            if (count <= 0) a_dictionary.Remove(a_key);
            else a_dictionary[a_key] = count;
        }
        [Restores(D, "Tally")]
        public static int Tally<K>(Dictionary<K,int> a_dictionary, K a_key) => a_dictionary.TryGetValue(a_key, out int count) ? count : 0;
        [Restores(D, "TallyTotal")]
        public static int TallyTotal<K>(Dictionary<K,int> a_dictionary, bool a_ignoreNegatives) {
            int result = 0;
            // Raw x64 shr ecx,31; test sil,cl; jne skip. ISIL incorrectly renders test as Compare.
            foreach (int value in a_dictionary.Values)
                if (!a_ignoreNegatives || value >= 0) result = unchecked(result + value);
            return result;
        }
        [Restores(D, "AreEqual")]
        public static bool AreEqual<K,V>(Dictionary<K,V> a_dictionary, Dictionary<K,V> a_dict2, IEqualityComparer<V> a_valueComparer) {
            if (a_dictionary.Count != a_dict2.Count) return false;
            if (a_valueComparer == null) a_valueComparer = EqualityComparer<V>.Default;
            foreach (var pair in a_dictionary)
                if (!a_dict2.TryGetValue(pair.Key, out V other) || !a_valueComparer.Equals(pair.Value, other)) return false;
            return true;
        }
    }
}
