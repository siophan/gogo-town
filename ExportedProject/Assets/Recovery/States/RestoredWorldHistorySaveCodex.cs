using System.Collections.Generic;
using Core.Colours;
using Core.Items;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredWorldHistorySaveCodex
    {
        [Restores("Core.Colours.GameData_ColourPaletteHistory", "SerializeChild")]
        public static void SerializeHistory(GameData_ColourPaletteHistory self, Serializer serializer)
        {
            self.UID.AddSerialize(serializer, 14);
            serializer.AddChildList(43, ref self.PaletteHistory, new List<ColourPalette>());
        }

        [Restores("Core.Items.GameData_ItemDropTime", "SerializeChild")]
        public static void SerializeDropTimes(GameData_ItemDropTime self, Serializer serializer)
        {
            self.UID.AddSerialize(serializer, 14);
            serializer.AddIntIntDictionary(92, ref GameData_ItemDropTime.__f_m_droppedItemTimes(self), new Dictionary<int, int>());
        }

        [Restores("Core.Serialization.SerializationExtensions", "AddIntIntDictionary")]
        public static void AddIntIntDictionary(Serializer serializer, int version, ref Dictionary<int, int> values, Dictionary<int, int> defaults)
        {
            serializer.AddDictionary(version, ref values, defaults, SerializationExtensions.__f_s_serializeIntInt());
        }

        [Restores("Core.Serialization.SerializationExtensions", ".cctor")]
        public static void InitializeCallbacks()
        {
            SerializationExtensions.__f_s_readUIDElement() = ReadUid;
            SerializationExtensions.__f_s_writeUIDElement() = (value, version, serializer) => value.AddSerialize(serializer, version);
            SerializationExtensions.__f_s_serializeTallyUID() = SerializationExtensions.SerializeAddTallyDictionaryUID;
            SerializationExtensions.__f_s_serializeUIDIntList() = SerializeUidList;
            SerializationExtensions.__f_s_serializeIntInt() = SerializePair;
            SerializationExtensions.__f_s_serializeIntDouble() = SerializeDoublePair;
        }

        static UID ReadUid(Serializer serializer, int version)
        {
            UID value = default;
            value.AddSerialize(serializer, version);
            return value;
        }

        static void SerializeUidList(ref UID key, ref List<int> value, int version, Serializer serializer)
        {
            key.AddSerialize(serializer, version);
            serializer.AddListInt(version, ref value, serializer.IsReading ? new List<int>() : null);
        }

        static void SerializeDoublePair(ref int key, ref double value, int version, Serializer serializer)
        {
            serializer.AddInt(version, ref key, 0);
            serializer.AddDouble(version, ref value, 0);
        }

        [Restores("Core.Serialization.SerializationExtensions", "AddDictionary")]
        public static void AddIntDictionary(Serializer serializer, int version, ref Dictionary<int, int> values, Dictionary<int, int> defaults)
        {
            serializer.AddDictionary(version, ref values, defaults, SerializationExtensions.__f_s_serializeIntInt());
        }

        [Restores("Core.Serialization.SerializationExtensions", "AddDictionary")]
        public static void AddDoubleDictionary(Serializer serializer, int version, ref Dictionary<int, double> values, Dictionary<int, double> defaults)
        {
            serializer.AddDictionary(version, ref values, defaults, SerializationExtensions.__f_s_serializeIntDouble());
        }

        // SerializationExtensions.<>c.<.cctor>b__40_3 shares the dictionary's version with both integers.
        static void SerializePair(ref int key, ref int value, int version, Serializer serializer)
        {
            serializer.AddInt(version, ref key, 0);
            serializer.AddInt(version, ref value, 0);
        }
    }
}
