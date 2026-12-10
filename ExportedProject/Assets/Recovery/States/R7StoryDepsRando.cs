using System.Collections.Generic;
using Core.Common.UIDValidation;
using Core.RNG;
using Core.Serialization;
using Core.Types;
using Core.Utils;
using RNG;
using Key = Core.Common.Data.DataSource<Core.Common.Data.DataSourceValue<string>.Data>.Ref;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/RandoGameData.txt, RandoGameData_NestedType_History.txt,
    // RandoGameData_NestedType___c.txt.
    public static class R7StoryDepsRando
    {
        const string RGD = "Core.RNG.RandoGameData";
        const string HIS = "Core.RNG.RandoGameData/History";

        // Native caches these in <>c.<>9__2_0 / <>9__2_1 (<SerializeChild>b__2_0 / b__2_1).
        static readonly Serializer.ActionRefT<Key, RandoGameData.History> s_serializeHistory =
            (ref Key a_key, ref RandoGameData.History a_value, Serializer a_dictSerializer) =>
            {
                a_dictSerializer.AddChildSerialize(44, ref a_key);
                a_dictSerializer.AddChildSerialize(44, ref a_value);
            };

        static readonly Serializer.ActionRefT<string, List<bool>> s_serializeChances =
            (ref string a_key, ref List<bool> a_value, Serializer a_dictSerializer) =>
            {
                a_dictSerializer.AddString(44, ref a_key, "");
                a_dictSerializer.AddListBool(44, ref a_value, new List<bool>());
            };

        // =====================================================================================
        // RandoGameData
        // =====================================================================================
        [Restores(RGD, "SerializeChild")]
        public static void Rgd_SerializeChild(RandoGameData self, Serializer a_serializer)
        {
            // GameData.SerializeChild inlined natively
            self.UID.AddSerialize(a_serializer, 14);
            a_serializer.AddDictionary(44, ref RandoGameData.__f_m_history(self), new Dictionary<Key, RandoGameData.History>(), s_serializeHistory);
            a_serializer.AddDictionary(45, ref RandoGameData.__f_m_chances(self), new Dictionary<string, List<bool>>(), s_serializeChances);
        }

        [Restores(RGD, "GetHistory")]
        public static RandoGameData.History Rgd_GetHistory(RandoGameData self, Key a_key)
        {
            Dictionary<Key, RandoGameData.History> history = RandoGameData.__f_m_history(self);
            if (history.TryGetValue(a_key, out RandoGameData.History found)) return found;
            RandoGameData.History created = new RandoGameData.History();
            RandoGameData.__f_m_history(self)[a_key] = created;
            return created;
        }

        [Restores(RGD, "ModifyTable")]
        public static void Rgd_ModifyTable<T>(RandoGameData self, WeightedOptionTable<T> a_table, Key a_group, WeightedOptionTable<T>.Modification a_operation) where T : IUIDSource
        {
            self.GetHistory(a_group).ModifyTable(a_table, a_operation);
        }

        [Restores(RGD, "ReportResult")]
        public static void Rgd_ReportResult<T>(RandoGameData self, T a_value, Key a_group) where T : IUIDSource
        {
            RandoGameData.History history = self.GetHistory(a_group);
            history.AddHistory(a_value.ID);
        }

        [Restores(RGD, "ReportMiss")]
        public static void Rgd_ReportMiss(RandoGameData self, Key a_group)
        {
            // History.AddMiss inlined natively
            self.GetHistory(a_group).AddMiss();
        }

        [Restores(RGD, "RoundRobin")]
        public static void Rgd_RoundRobin<T>(RandoGameData self, WeightedOptionTable<T> a_table, Key a_group) where T : IUIDSource
        {
            self.GetHistory(a_group).RoundRobin(a_table);
        }

        [Restores(RGD, "RoundRobinRoll")]
        public static bool Rgd_RoundRobinRoll<T>(RandoGameData self, WeightedOptionTable<T> a_table, Key a_group, out T a_result) where T : IUIDSource
        {
            return self.GetHistory(a_group).RoundRobinRoll(a_table, out a_result);
        }

        [Restores(RGD, "GetChance", IsStatic = false)]
        public static bool Rgd_GetChance(RandoGameData self, ref PreRollRandomChance a_chance)
        {
            if (!string.IsNullOrEmpty(a_chance.Id))
                return self.GetChance(a_chance.Id, a_chance.Value, a_chance.Chance);
            return Rando.transitory.Next(0, a_chance.Chance) + 1 <= a_chance.Value;
        }

        // Pre-rolled chance: the first call for an id builds a shuffled bag of a_chance results with exactly
        // clamp(a_value, 0, a_chance) hits (reservoir sampling), later calls pop the next entry.
        [Restores(RGD, "GetChance", IsStatic = false)]
        public static bool Rgd_GetChance(RandoGameData self, string a_id, int a_value, int a_chance)
        {
            Dictionary<string, List<bool>> chances = RandoGameData.__f_m_chances(self);
            chances.TryAdd(a_id, new List<bool>());
            if (RandoGameData.__f_m_chances(self)[a_id].Count == 0)
            {
                int count = a_value;
                if (count < 0) count = 0;
                else if (count > a_chance) count = a_chance;
                using (ThreadSafeListPool<int>.Get(out List<int> reservoir))
                {
                    Rando rando = Rando.transitory;
                    for (int i = 0; i < count; i++)
                        reservoir.Add(i % a_chance);
                    for (int i = count; i < a_chance; i++)
                    {
                        int j = rando.Next(0, i + 1);
                        if (j < count) reservoir[j] = i;
                    }
                    for (int i = 0; i < a_chance; i++)
                    {
                        List<bool> bag = RandoGameData.__f_m_chances(self)[a_id];
                        bag.Add(reservoir.Count != 0 && reservoir.Contains(i));
                    }
                }
            }
            bool result = RandoGameData.__f_m_chances(self)[a_id][0];
            RandoGameData.__f_m_chances(self)[a_id].RemoveAt(0);
            return result;
        }

        // =====================================================================================
        // RandoGameData.History
        // =====================================================================================
        [Restores(HIS, ".ctor")]
        public static void His_Ctor(RandoGameData.History self)
        {
            RandoGameData.History.__f_m_lastSpawnOld(self) = new Dictionary<Core.Common.ScriptableObjectWithGUID, int>();
            RandoGameData.History.__f_m_lastSpawn(self) = new Dictionary<UID, int>();
            RandoGameData.History.__f_m_lastNullSpawn(self) = -1;
        }

        [Restores(HIS, "Serialize")]
        public static void His_Serialize(RandoGameData.History self, Serializer a_serializer) => a_serializer.SerializeClass(self);

        [Restores(HIS, "SerializeChild")]
        public static void His_SerializeChild(RandoGameData.History self, Serializer a_serializer)
        {
            a_serializer.AddInt(44, ref RandoGameData.History.__f_m_numRolls(self), 0);
            a_serializer.RemoveTallyDictionary<Core.Common.ScriptableObjectWithGUID>(44, 50);
            a_serializer.AddInt(45, ref RandoGameData.History.__f_m_lastNullSpawn(self), 0);
            a_serializer.AddTallyDictionary(50, ref RandoGameData.History.__f_m_lastSpawn(self), new Dictionary<UID, int>());
        }

        [Restores(HIS, "GetLastSpawnOrDefault")]
        public static int His_GetLastSpawnOrDefault(RandoGameData.History self, UID a_source, int a_default)
        {
            if (self.GetLastSpawn(a_source, out int value)) return value;
            return a_default;
        }

        [Restores(HIS, "GetLastSpawn")]
        public static bool His_GetLastSpawn(RandoGameData.History self, UID a_source, out int a_value)
        {
            if (a_source.IsValid())
                return RandoGameData.History.__f_m_lastSpawn(self).TryGetValue(a_source, out a_value);
            a_value = RandoGameData.History.__f_m_lastNullSpawn(self);
            return RandoGameData.History.__f_m_lastNullSpawn(self) >= 0;
        }

        [Restores(HIS, "SetLastSpawn")]
        public static void His_SetLastSpawn(RandoGameData.History self, UID a_source, int a_value)
        {
            if (a_source.IsValid())
                RandoGameData.History.__f_m_lastSpawn(self)[a_source] = a_value;
            else
                RandoGameData.History.__f_m_lastNullSpawn(self) = a_value;
        }

        [Restores(HIS, "AddHistory")]
        public static void His_AddHistory(RandoGameData.History self, UID a_value)
        {
            int roll = RandoGameData.History.__f_m_numRolls(self);
            if (a_value.IsValid())
            {
                RandoGameData.History.__f_m_lastSpawn(self)[a_value] = roll;
                RandoGameData.History.__f_m_numRolls(self)++;
            }
            else
            {
                RandoGameData.History.__f_m_numRolls(self)++;
                RandoGameData.History.__f_m_lastNullSpawn(self) = roll;
            }
        }

        [Restores(HIS, "AddMiss")]
        public static void His_AddMiss(RandoGameData.History self)
        {
            int roll = RandoGameData.History.__f_m_numRolls(self);
            RandoGameData.History.__f_m_numRolls(self) = roll + 1;
            RandoGameData.History.__f_m_lastNullSpawn(self) = roll;
        }

        // Weights every option by how many rolls ago it last came up (never-seen options use the full roll count).
        [Restores(HIS, "ModifyTable")]
        public static void His_ModifyTable<T>(RandoGameData.History self, WeightedOptionTable<T> a_table, WeightedOptionTable<T>.Modification a_operation) where T : IUIDSource
        {
            using (ThreadSafeListPool<T>.Get(out List<T> options))
            {
                a_table.GetOptions(ref options);
                foreach (T option in options)
                {
                    int diff = RandoGameData.History.__f_m_numRolls(self);
                    if (option != null)
                    {
                        if (self.GetLastSpawn(option.ID, out int last)) diff -= last;
                    }
                    else
                    {
                        int lastNull = RandoGameData.History.__f_m_lastNullSpawn(self);
                        diff -= lastNull > 0 ? lastNull : 0;
                    }
                    if (diff != 0)
                        a_table.ModifyOption(option, diff, a_operation);
                }
            }
        }

        // Keeps only the options with the oldest (lowest) last-spawn index in the table.
        [Restores(HIS, "RoundRobin")]
        public static void His_RoundRobin<T>(RandoGameData.History self, WeightedOptionTable<T> a_table) where T : IUIDSource
        {
            int min = int.MaxValue;
            using (ThreadSafeListPool<T>.Get(out List<T> options))
            {
                a_table.GetOptions(ref options);
                foreach (T option in options)
                {
                    int last = self.GetLastSpawn(option.ID, out int value) ? value : -1;
                    if (last < min) min = last;
                }
                foreach (T option in options)
                {
                    int last = self.GetLastSpawn(option.ID, out int value) ? value : -1;
                    if (last <= min) continue;
                    for (int i = a_table.Options.Count - 1; i >= 0; i--)
                    {
                        T current = a_table.Options[i].Option;
                        bool equal = current == null ? option == null : current.Equals(option);
                        if (equal) a_table.Options.RemoveAt(i);
                    }
                }
            }
        }

        [Restores(HIS, "RoundRobinRoll")]
        public static bool His_RoundRobinRoll<T>(RandoGameData.History self, WeightedOptionTable<T> a_table, out T a_result) where T : IUIDSource
        {
            a_result = default;
            using (WeightedOptionTablePool<T>.Get(out WeightedOptionTable<T> copy))
            {
                a_table.CloneInto(ref copy);
                self.RoundRobin(copy);
                return copy.TryRoll(Rando.transitory, out a_result);
            }
        }
    }
}
