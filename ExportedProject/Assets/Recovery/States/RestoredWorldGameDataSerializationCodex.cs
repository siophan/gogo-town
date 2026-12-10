using System;
using System.Collections.Generic;
using System.IO;
using Core.GameData;
using Core.Guide;
using Core.Level;
using Core.Progression;
using Core.Serialization;
using Core.States;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredWorldGameDataSerializationCodex
    {
        [Restores("Core.GameData.GameDataManager", "Serialize")]
        public static void Serialize(GameDataManager self, Serializer serializer)
        {
            WorldData world = self.m_worldInstanceData?.ActiveWorldData;
            serializer.AddSO(14, ref world, null);
            if (serializer.IsReading)
            {
                if (self.m_worldInstanceData == null)
                    self.m_worldInstanceData = new GameModeData.Instance(world);
                else
                    self.m_worldInstanceData.SetMode(world);
                self.m_worldInstanceData.ValidateExpected(GameState_Run_In.GetActiveGameMode());
            }

            if (serializer.Version < 93 || GameModeData.ExpectedWorldData.m_gameDataSetup.TechTree)
                serializer.AddChildSerialize(14, ref self.m_techTree);
            serializer.AddChildSerialize(14, ref self.m_guideInstance,
                () => new GuideCollection.Instance(GameModeData.ExpectedWorldData.m_gameDataSetup.GuideCollection));

            var values = new Dictionary<UID, GameData>();
            if (!serializer.IsReading)
                foreach (var entry in self.m_gameData)
                    values.Add(entry.UID, entry);
            bool foundLegacyEmptyHistory = false;
            serializer.AddDictionary(14, ref values, new Dictionary<UID, GameData>(),
                (ref UID key, ref GameData data, Serializer child) =>
                {
                    if (child.IsReading && !child.IsNetworking && child.Version >= 59
                        && TryReadLegacyEntry(self, child, ref key, ref data, ref foundLegacyEmptyHistory))
                        return;
                    SerializeEntry(self, ref key, ref data, child);
                });

            serializer.AddChildSerialize(14, ref self.m_importExport);
            if (GameModeData.ExpectedWorldData.m_gameDataSetup.Leaderboard is LeaderboardSO)
            {
                var leaderboard = self.m_leaderboard as LeaderboardSO.Instance;
                serializer.AddChildSerialize(14, ref leaderboard);
                self.m_leaderboard = leaderboard;
            }
            if (GameModeData.ExpectedWorldData.m_gameDataSetup.Jailbreak)
                serializer.AddChildSerialize(18, ref self.m_jailbreak);
            if (serializer.IsNetworking)
            {
                bool present = self.m_researchTree != null;
                serializer.AddBool(76, ref present, false);
                if (present) serializer.AddChildSerialize(76, ref self.m_researchTree);
            }
            else
                serializer.AddChildSerialize(76, ref self.m_researchTree);
            if (GameModeData.ExpectedWorldData.m_gameDataSetup.TownSettings)
                serializer.AddChildSerialize(18, ref self.m_townSettings);

            if (serializer.IsReading)
            {
                self.m_gameData.Clear();
                foreach (var entry in values) self.m_gameData.Add(entry.Value);
            }
        }

        // Earlier recovery builds wrote the dictionary key and presence flag for these two
        // classes but their empty SerializeChild methods wrote no payload. The file has
        // no per-entry lengths. The next registered key, presence flag and repeated child
        // UID together identify the historical layout without consuming any lookahead.
        static bool TryReadLegacyEntry(GameDataManager self, Serializer reader, ref UID key, ref GameData data, ref bool legacy)
        {
            BinaryReader binary = reader.BinaryReader;
            var stream = binary.BaseStream;
            if (!stream.CanSeek || stream.Length - stream.Position < 33) return false;
            long start = stream.Position;
            UID outer;
            bool emptyHistory = false;
            bool emptyDropTimes = false;
            try
            {
                outer = UID.Create(binary.ReadInt64(), binary.ReadInt64());
                if (binary.ReadByte() != 1) return false;
                UID following = UID.Create(binary.ReadInt64(), binary.ReadInt64());
                if (outer == following) return false;
                var refs = self.m_worldInstanceData.ActiveWorldData.m_gameDataSetup.GameDataRefs;
                Type type = null;
                bool followingRegistered = false;
                foreach (var entry in refs)
                {
                    if (outer == entry.UID) type = entry.GameDataType.Type;
                    if (following == entry.UID) followingRegistered = true;
                }
                if (type == typeof(Core.Colours.GameData_ColourPaletteHistory) && followingRegistered
                    && stream.Length - stream.Position >= 17 && binary.ReadByte() == 1)
                    emptyHistory = following == UID.Create(binary.ReadInt64(), binary.ReadInt64());
                emptyDropTimes = legacy && type == typeof(Core.Items.GameData_ItemDropTime);
            }
            finally { stream.Position = start; }
            if (!emptyHistory && !emptyDropTimes) return false;
            key.AddSerialize(reader, 14);
            binary.ReadBoolean();
            data = self.CreateDataWithUID(key);
            data.UID = key;
            legacy |= emptyHistory;
            return true;
        }

        [Restores("Core.GameData.GameDataManager", "<Serialize>b__2_1")]
        public static void SerializeEntry(GameDataManager self, ref UID key, ref GameData data, Serializer serializer)
        {
            key.AddSerialize(serializer, 14);
            UID storedKey = key;
            serializer.AddChildSerialize(14, ref data, () => self.CreateDataWithUID(storedKey));
        }
    }
}
