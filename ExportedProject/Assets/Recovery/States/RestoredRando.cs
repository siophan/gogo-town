using System;
using System.Collections.Generic;
using System.Linq;
using Core.Types;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Utils.Rando: xorshift128 "FastRandom" (x/y/z/w, seed * 0xD523648A, Y/Z/W constants),
    // plus its ShuffleBag<T> and Core.Types.RandomChance. Bit-exact with the native ISIL.
    public static class RestoredRando {
        const double REAL_UNIT_INT = 4.656612873077393E-10;
        const uint Y = 842502087u, Z = 3579807591u, W = 273326509u;

        // One xorshift step; returns the new w.
        static uint Step(Rando r) {
            ref uint x = ref Rando.__f__x(r);
            ref uint y = ref Rando.__f__y(r);
            ref uint z = ref Rando.__f__z(r);
            ref uint w = ref Rando.__f__w(r);
            uint t = x ^ (x << 11);
            x = y; y = z; z = w;
            w = w ^ (w >> 19) ^ (t ^ (t >> 8));
            return w;
        }

        static void Seed(Rando r, int seed) {
            Rando.__f_baseSeed(r) = seed;
            Rando.__f__x(r) = unchecked((uint)seed * 0xD523648Au);
            Rando.__f__y(r) = Y;
            Rando.__f__z(r) = Z;
            Rando.__f__w(r) = W;
        }

        static Rando TransitoryInternal => Rando.__f_transitoryInternal();

        // ---- statics / ctors ----
        [Restores("Core.Utils.Rando", ".cctor")]
        public static void Cctor() {
            Rando.__f___seedRng() = new Rando(Guid.NewGuid().GetHashCode());
            Rando.global = new Rando(true);
            Rando.transitory = new Rando(false);
            Rando.globalEditor = new Rando(true);
            Rando.__f_transitoryInternal() = new Rando(false);
            Rando.__f_floatSeedRange() = 16777215f;
        }

        [Restores("Core.Utils.Rando", ".ctor")]
        public static void Ctor(Rando self) {
            Seed(self, (int)(Step(Rando.__f___seedRng()) & 0x7FFFFFFF));
        }

        [Restores("Core.Utils.Rando", ".ctor")]
        public static void Ctor(Rando self, bool bIsGlobal) {
            Seed(self, (int)(Step(Rando.__f___seedRng()) & 0x7FFFFFFF));
            if (bIsGlobal) Rando.__f_bIsGlobalStatic(self) = true;
        }

        [Restores("Core.Utils.Rando", ".ctor")]
        public static void Ctor(Rando self, int seed) => Seed(self, seed);

        [Restores("Core.Utils.Rando", "GetBaseSeed")]
        public static int GetBaseSeed(Rando self) => Rando.__f_baseSeed(self);

        [Restores("Core.Utils.Rando", "Reinitialise")]
        public static Rando Reinitialise(Rando self) {
            Seed(self, UnityEngine.Random.Range(0, int.MaxValue));
            return self;
        }

        [Restores("Core.Utils.Rando", "Reinitialise")]
        public static Rando Reinitialise(Rando self, float seed) {
            Seed(self, Mathf.FloorToInt(seed * Rando.__f_floatSeedRange()));
            return self;
        }

        [Restores("Core.Utils.Rando", "Reinitialise")]
        public static Rando Reinitialise(Rando self, int seed) {
            Seed(self, seed);
            return self;
        }

        // ---- core samplers ----
        [Restores("Core.Utils.Rando", "Next")]
        public static int Next(Rando self) {
            while (true) {
                uint rtn = Step(self) & 0x7FFFFFFF;
                if (rtn != 0x7FFFFFFF) return (int)rtn;
            }
        }

        [Restores("Core.Utils.Rando", "Next")]
        public static int Next(Rando self, int upperBound) {
            if (upperBound < 0) throw new ArgumentOutOfRangeException("upperBound", upperBound, "upperBound must be >=0");
            if (upperBound == 0) return 0;
            return self.Next() % upperBound;
        }

        [Restores("Core.Utils.Rando", "Next")]
        public static int Next(Rando self, IntRange a_range) => self.Next(a_range.Min, a_range.Max + 1);

        [Restores("Core.Utils.Rando", "Next")]
        public static int Next(Rando self, int lowerBound, int upperBound) {
            if (lowerBound > upperBound) throw new ArgumentOutOfRangeException("upperBound", upperBound, "upperBound must be >=lowerBound");
            int range = unchecked(upperBound - lowerBound);
            if (range == 0) return lowerBound;
            return unchecked(lowerBound + self.Next() % range);
        }

        [Restores("Core.Utils.Rando", "NextDouble")]
        public static double NextDouble(Rando self) => REAL_UNIT_INT * (int)(Step(self) & 0x7FFFFFFF);

        [Restores("Core.Utils.Rando", "NextBytes")]
        public static void NextBytes(Rando self, byte[] buffer) {
            uint x = Rando.__f__x(self), y = Rando.__f__y(self), z = Rando.__f__z(self), w = Rando.__f__w(self);
            int i = 0, len = buffer.Length;
            while (i < len - 3) {
                uint t = x ^ (x << 11); x = y; y = z; z = w;
                w = w ^ (w >> 19) ^ (t ^ (t >> 8));
                buffer[i++] = (byte)w;
                buffer[i++] = (byte)(w >> 8);
                buffer[i++] = (byte)(w >> 16);
                buffer[i++] = (byte)(w >> 24);
            }
            if (i < len) {
                uint t = x ^ (x << 11); x = y; y = z; z = w;
                w = w ^ (w >> 19) ^ (t ^ (t >> 8));
                buffer[i++] = (byte)w;
                if (i < len) {
                    buffer[i++] = (byte)(w >> 8);
                    if (i < len) {
                        buffer[i++] = (byte)(w >> 16);
                        if (i < len) buffer[i] = (byte)(w >> 24);
                    }
                }
            }
            Rando.__f__x(self) = x; Rando.__f__y(self) = y; Rando.__f__z(self) = z; Rando.__f__w(self) = w;
        }

        [Restores("Core.Utils.Rando", "NextUInt")]
        public static uint NextUInt(Rando self) => Step(self);

        [Restores("Core.Utils.Rando", "NextInt")]
        public static int NextInt(Rando self) => (int)(Step(self) & 0x7FFFFFFF);

        [Restores("Core.Utils.Rando", "NextDoubleNonZero")]
        public static double NextDoubleNonZero(Rando self) => REAL_UNIT_INT * (int)((Step(self) & 0x7FFFFFFE) + 1);

        [Restores("Core.Utils.Rando", "NextBool")]
        public static bool NextBool(Rando self) => (float)(REAL_UNIT_INT * (int)(Step(self) & 0x7FFFFFFF)) > 0.5f;

        // Native shifts the cached word and the state counter by one bit per call (not by a byte).
        [Restores("Core.Utils.Rando", "NextByte")]
        public static byte NextByte(Rando self) {
            ref byte state = ref Rando.__f__byteBufferState(self);
            ref uint buffer = ref Rando.__f__byteBuffer(self);
            if (state != 0) {
                state = (byte)(state >> 1);
                buffer >>= 1;
                return (byte)buffer;
            }
            uint w = Step(self);
            state = 4;
            buffer = w;
            return (byte)w;
        }

        [Restores("Core.Utils.Rando", "NextFloat")]
        public static float NextFloat(Rando self) => (float)(REAL_UNIT_INT * (int)(Step(self) & 0x7FFFFFFF));

        [Restores("Core.Utils.Rando", "NextFloat")]
        public static float NextFloat(Rando self, float lowerBound, float upperBound) {
            float range = upperBound - lowerBound;
            return NextFloat(self) * range + lowerBound;
        }

        [Restores("Core.Utils.Rando", "NextVector3")]
        public static Vector3 NextVector3(Rando self) {
            float a = NextFloat(self), b = NextFloat(self), c = NextFloat(self);
            return new Vector3(a, b, c);
        }

        [Restores("Core.Utils.Rando", "NextVector3")]
        public static Vector3 NextVector3(Rando self, Vector3 lowerBound, Vector3 upperBound) {
            float a = NextFloat(self), b = NextFloat(self), c = NextFloat(self);
            return new Vector3(a * (upperBound.x - lowerBound.x) + lowerBound.x,
                               b * (upperBound.y - lowerBound.y) + lowerBound.y,
                               c * (upperBound.z - lowerBound.z) + lowerBound.z);
        }

        // ---- shuffles / indices ----
        [Restores("Core.Utils.Rando", "RandomizeArray")]
        public static void RandomizeArray<T>(Rando self, T[] items) {
            for (int i = 0; i < items.Length - 1; i++) {
                int j = self.Next(i, items.Length);
                T tmp = items[i];
                items[i] = items[j];
                items[j] = tmp;
            }
        }

        [Restores("Core.Utils.Rando", "RandomizeList")]
        public static void RandomizeList<T>(Rando self, List<T> items) {
            for (int i = 0; i < items.Count - 1; i++) {
                int j = self.Next(i, items.Count);
                T tmp = items[i];
                items[i] = items[j];
                items[j] = tmp;
            }
        }

        [Restores("Core.Utils.Rando", "RandomIndices")]
        public static int[] RandomIndices(Rando self, int count) => self.RandomIndices(count, count);

        [Restores("Core.Utils.Rando", "RandomIndices")]
        public static int[] RandomIndices(Rando self, int count, int maxValue) {
            var result = new int[count];
            for (int i = 0; i < count; i++) result[i] = i % maxValue;
            for (int i = count; i < maxValue; i++) {
                int r = self.Next(0, i + 1);
                if (r < count) result[r] = i;
            }
            for (int k = 0, remaining = count; k < count; k++, remaining--) {
                int j = self.Next(0, remaining) + k;
                int tmp = result[j];
                result[j] = result[k];
                result[k] = tmp;
            }
            return result;
        }

        [Restores("Core.Utils.Rando", "RandomIndices")]
        public static void RandomIndices(Rando self, int a_maxValue, ref List<int> a_indices) {
            for (int i = 0; i < a_maxValue; i++) a_indices.Add(i);
            for (int i = a_maxValue - 1; i >= 0; i--) {
                int j = self.Next(0, i + 1);
                int tmp = a_indices[i];
                a_indices[i] = a_indices[j];
                a_indices[j] = tmp;
            }
        }

        [Restores("Core.Utils.Rando", "RandomIndices")]
        public static void RandomIndices(Rando self, int a_count, int a_maxValue, ref List<int> a_indices) {
            for (int i = 0; i < a_count; i++) a_indices.Add(i % a_maxValue);
            for (int i = a_count; i < a_maxValue; i++) {
                int r = self.Next(0, i + 1);
                if (r < a_count) a_indices[r] = i;
            }
        }

        [Restores("Core.Utils.Rando", "RandomUniqueIndices")]
        public static int[] RandomUniqueIndices(Rando self, int count, int maxValue) =>
            self.RandomIndices(count >= maxValue ? maxValue : count, maxValue);

        // ---- chances ----
        [Restores("Core.Utils.Rando", "GetChance")]
        public static bool GetChance(Rando self, RandomChance a_chance) => self.Next(0, a_chance.Chance) + 1 <= a_chance.Value;

        [Restores("Core.Utils.Rando", "GetChance")]
        public static bool GetChance(Rando self, Vector2Int a_chance) => self.Next(0, a_chance.y) + 1 <= a_chance.x;

        [Restores("Core.Utils.Rando", "SeededGetChance")]
        public static bool SeededGetChance(int seed, Vector2Int a_chance) {
            var r = TransitoryInternal;
            Seed(r, seed);
            return r.Next(0, a_chance.y) + 1 <= a_chance.x;
        }

        [Restores("Core.Utils.Rando", "GetChance")]
        public static bool GetChance(Rando self, int a_value, int a_inChances) => self.Next(0, a_inChances) + 1 <= a_value;

        [Restores("Core.Utils.Rando", "GetIndexByChance")]
        public static int GetIndexByChance(Rando self, int[] args) {
            int total = 0;
            for (int i = 0; i < args.Length; i++) total += args[i];
            int roll = self.Next(total);
            for (int i = 0; i < args.Length; i++) {
                if (roll < args[i]) return i;
                roll -= args[i];
            }
            return -1;
        }

        // ---- element picks ----
        [Restores("Core.Utils.Rando", "TryGetRandomElement")]
        public static bool TryGetRandomElement<T>(Rando self, T[] array, out T value) {
            if (array == null) { value = default; return false; }
            value = array[self.Next(0, array.Length)];
            return true;
        }

        [Restores("Core.Utils.Rando", "TryGetRandomElement")]
        public static bool TryGetRandomElement<T>(Rando self, List<T> list, out T value) {
            if (list == null || list.Count == 0) { value = default; return false; }
            value = list[self.Next(0, list.Count)];
            return true;
        }

        [Restores("Core.Utils.Rando", "TryGetRandomElement")]
        public static bool TryGetRandomElement<TKey, TValue>(Rando self, Dictionary<TKey, TValue>.KeyCollection a_entriesKeys, out TKey a_value) {
            int pick = self.Next(0, a_entriesKeys.Count);
            int i = 0;
            foreach (var key in a_entriesKeys) {
                if (i == pick) { a_value = key; return true; }
                i++;
            }
            a_value = default;
            return false;
        }

        [Restores("Core.Utils.Rando", "SeededTryGetRandomElement")]
        public static bool SeededTryGetRandomElement<T>(T[] array, int a_seed, out T value) {
            if (array == null) { value = default; return false; }
            value = array[Rando.SeededNext(0, array.Length, a_seed)];
            return true;
        }

        [Restores("Core.Utils.Rando", "SeededTryGetRandomElement")]
        public static bool SeededTryGetRandomElement<T>(List<T> list, int a_seed, out T value) {
            if (list == null || list.Count == 0) { value = default; return false; }
            value = list[Rando.SeededNext(0, list.Count, a_seed)];
            return true;
        }

        [Restores("Core.Utils.Rando", "SeededTryGetRandomElement")]
        public static bool SeededTryGetRandomElement<TKey, TValue>(Dictionary<TKey, TValue>.KeyCollection a_entriesKeys, int a_seed, out TKey a_value) {
            if (a_entriesKeys == null) { a_value = default; return false; }
            int pick = Rando.SeededNext(0, a_entriesKeys.Count, a_seed);
            int i = 0;
            foreach (var key in a_entriesKeys) {
                if (i == pick) { a_value = key; return true; }
                i++;
            }
            a_value = default;
            return false;
        }

        [Restores("Core.Utils.Rando", "ClampList")]
        public static void ClampList<T>(Rando self, ref List<T> a_outList, int a_maxCount) {
            while (a_outList.Count > a_maxCount) a_outList.RemoveAt(self.Next(a_outList.Count));
        }

        // ---- seeded statics (reseed transitoryInternal, then sample) ----
        [Restores("Core.Utils.Rando", "SeededNext")]
        public static int SeededNext(int seed) {
            var r = TransitoryInternal; Seed(r, seed); return r.Next();
        }

        [Restores("Core.Utils.Rando", "SeededNext")]
        public static int SeededNext(int upperBound, int seed) {
            var r = TransitoryInternal; Seed(r, seed); return r.Next(upperBound);
        }

        [Restores("Core.Utils.Rando", "SeededNext")]
        public static int SeededNext(int lowerBound, int upperBound, int seed) {
            var r = TransitoryInternal; Seed(r, seed); return r.Next(lowerBound, upperBound);
        }

        [Restores("Core.Utils.Rando", "SeededNextFloat")]
        public static float SeededNextFloat(int seed) {
            var r = TransitoryInternal; Seed(r, seed); return NextFloat(r);
        }

        [Restores("Core.Utils.Rando", "SeededNextFloat")]
        public static float SeededNextFloat(float lowerBound, float upperBound, int seed) {
            var r = TransitoryInternal; Seed(r, seed); return NextFloat(r, lowerBound, upperBound);
        }

        [Restores("Core.Utils.Rando", "SeededBool")]
        public static bool SeededBool(int seed) {
            var r = TransitoryInternal; Seed(r, seed); return NextBool(r);
        }

        [Restores("Core.Utils.Rando", "SeededRandomUniqueIndices")]
        public static int[] SeededRandomUniqueIndices(int seed, int count, int maxValue) {
            var r = TransitoryInternal; Seed(r, seed);
            return r.RandomIndices(count >= maxValue ? maxValue : count, maxValue);
        }

        // ---- ShuffleBag<T> ----
        [Restores("Core.Utils.Rando/ShuffleBag`1", ".ctor")]
        public static void ShuffleBag_Ctor<T>(Rando.ShuffleBag<T> self) {
            Rando.ShuffleBag<T>.__f_entries(self) = new List<Rando.ShuffleBagMember<T>>();
        }

        [Restores("Core.Utils.Rando/ShuffleBag`1", ".ctor")]
        public static void ShuffleBag_Ctor<T>(Rando.ShuffleBag<T> self, Rando.ShuffleBagMember<T>[] a_members) {
            var entries = Rando.ShuffleBag<T>.__f_entries(self) = new List<Rando.ShuffleBagMember<T>>();
            ref float acc = ref Rando.ShuffleBag<T>.__f_accumulatedWeight(self);
            foreach (var m in a_members) {
                var member = m;
                acc += member.weight;
                member.accumulatedWeight = acc;
                entries.Add(member);
            }
        }

        [Restores("Core.Utils.Rando/ShuffleBag`1", "GetAtIndex")]
        public static T ShuffleBag_GetAtIndex<T>(Rando.ShuffleBag<T> self, int index) =>
            Rando.ShuffleBag<T>.__f_entries(self)[index].item;

        [Restores("Core.Utils.Rando/ShuffleBag`1", "GetCount")]
        public static int ShuffleBag_GetCount<T>(Rando.ShuffleBag<T> self) => Rando.ShuffleBag<T>.__f_entries(self).Count;

        [Restores("Core.Utils.Rando/ShuffleBag`1", "AddEntry")]
        public static void ShuffleBag_AddEntry<T>(Rando.ShuffleBag<T> self, T item, float a_weight) {
            ref float acc = ref Rando.ShuffleBag<T>.__f_accumulatedWeight(self);
            acc += a_weight;
            Rando.ShuffleBag<T>.__f_entries(self).Add(new Rando.ShuffleBagMember<T> { item = item, weight = a_weight, accumulatedWeight = acc });
        }

        [Restores("Core.Utils.Rando/ShuffleBag`1", "AddEntry")]
        public static void ShuffleBag_AddEntry<T>(Rando.ShuffleBag<T> self, Rando.ShuffleBagMember<T> item) {
            ref float acc = ref Rando.ShuffleBag<T>.__f_accumulatedWeight(self);
            acc += item.weight;
            item.accumulatedWeight = acc;
            Rando.ShuffleBag<T>.__f_entries(self).Add(item);
        }

        [Restores("Core.Utils.Rando/ShuffleBag`1", "RemoveEntry")]
        public static void ShuffleBag_RemoveEntry<T>(Rando.ShuffleBag<T> self, int index) {
            var entries = Rando.ShuffleBag<T>.__f_entries(self);
            float weight = entries[index].weight;
            entries.RemoveAt(index);
            for (int i = index; i < entries.Count; i++) {
                var m = entries[i];
                m.accumulatedWeight -= weight;
                entries[i] = m;
            }
            Rando.ShuffleBag<T>.__f_accumulatedWeight(self) -= weight;
        }

        [Restores("Core.Utils.Rando/ShuffleBag`1", "Clear")]
        public static void ShuffleBag_Clear<T>(Rando.ShuffleBag<T> self) {
            Rando.ShuffleBag<T>.__f_entries(self).Clear();
            Rando.ShuffleBag<T>.__f_accumulatedWeight(self) = 0f;
        }

        [Restores("Core.Utils.Rando/ShuffleBag`1", "GetRandomSeeded")]
        public static T ShuffleBag_GetRandomSeeded<T>(Rando.ShuffleBag<T> self, int a_seed) =>
            self.GetRandom(Rando.SeededNextFloat(a_seed));

        [Restores("Core.Utils.Rando/ShuffleBag`1", "GetRandom")]
        public static T ShuffleBag_GetRandom<T>(Rando.ShuffleBag<T> self) => self.GetRandom(UnityEngine.Random.value);

        [Restores("Core.Utils.Rando/ShuffleBag`1", "GetRandomIndex")]
        public static int ShuffleBag_GetRandomIndex<T>(Rando.ShuffleBag<T> self) => self.GetRandomIndex(UnityEngine.Random.value);

        [Restores("Core.Utils.Rando/ShuffleBag`1", "GetRandomIndex")]
        public static int ShuffleBag_GetRandomIndex<T>(Rando.ShuffleBag<T> self, float a_normWeight) {
            float target = a_normWeight * Rando.ShuffleBag<T>.__f_accumulatedWeight(self);
            var entries = Rando.ShuffleBag<T>.__f_entries(self);
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].accumulatedWeight >= target) return i;
            return -1;
        }

        [Restores("Core.Utils.Rando/ShuffleBag`1", "GetRandom")]
        public static T ShuffleBag_GetRandom<T>(Rando.ShuffleBag<T> self, float a_normWeight) {
            int index = self.GetRandomIndex(a_normWeight);
            if (index < 0) return default;
            return Rando.ShuffleBag<T>.__f_entries(self)[index].item;
        }

        [Restores("Core.Utils.Rando/ShuffleBag`1", "GetRandom")]
        public static T ShuffleBag_GetRandom<T>(Rando.ShuffleBag<T> self, bool bFallbackOnFail, T[] invalidChoices) =>
            self.GetRandom(UnityEngine.Random.value, bFallbackOnFail, invalidChoices);

        // Skips invalid choices; the first valid entry at/above the target wins, otherwise the closest valid
        // entry below it (within 1.0 of accumulated weight, native's -1 start). Falls back to a plain roll.
        [Restores("Core.Utils.Rando/ShuffleBag`1", "GetRandom")]
        public static T ShuffleBag_GetRandom<T>(Rando.ShuffleBag<T> self, float a_normWeight, bool bFallbackOnFail, T[] invalidChoices) {
            if (invalidChoices == null) return self.GetRandom(a_normWeight);
            float target = a_normWeight * Rando.ShuffleBag<T>.__f_accumulatedWeight(self);
            T best = default;
            float bestDiff = -1f;
            foreach (var member in Rando.ShuffleBag<T>.__f_entries(self)) {
                if (invalidChoices.Contains(member.item)) continue;
                if (member.accumulatedWeight >= target) return member.item;
                float diff = member.accumulatedWeight - target;
                if (diff > bestDiff) { bestDiff = diff; best = member.item; }
            }
            if (best == null && bFallbackOnFail) return self.GetRandom(UnityEngine.Random.value);
            return best;
        }

        [Restores("Core.Utils.Rando/ShuffleBag`1", "DebugDump")]
        public static string ShuffleBag_DebugDump<T>(Rando.ShuffleBag<T> self) {
            var entries = Rando.ShuffleBag<T>.__f_entries(self);
            if (entries == null || entries.Count <= 0) return "Shufflebag: EMPTY";
            string result = string.Format("Shufflebag: {0} entries", entries.Count);
            for (int i = 0; i < entries.Count; i++) {
                string name = entries[i].item == null ? "NULL ITEM" : entries[i].item.ToString();
                result += string.Format("\n {0} :: {1}  @  {2}", i, name, entries[i].weight);
            }
            return result;
        }

        // ---- Core.Types.RandomChance ----
        [Restores("Core.Types.RandomChance", "get_Always")]
        public static bool RandomChance_get_Always(ref RandomChance self) => self.Value >= self.Chance;

        [Restores("Core.Types.RandomChance", "get_Never")]
        public static bool RandomChance_get_Never(ref RandomChance self) => self.Value == 0 || self.Chance == 0;

        [Restores("Core.Types.RandomChance", "GetTransitoryChance")]
        public static bool RandomChance_GetTransitoryChance(ref RandomChance self) =>
            Rando.transitory.Next(0, self.Chance) + 1 <= self.Value;
    }
}
