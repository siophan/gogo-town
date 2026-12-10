using System;
using System.Collections.Generic;
using System.IO;
using Core.Commands;
using Core.Common;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States
{
    // Core.Commands: network (de)serialisation of CMD_MarkAsSeen, CMD_Customisation_ClearCustomClothing,
    // CMD_Customisation_Colour.
    public static class P5EventsC
    {
        // Native inlines this id packing in every command: one byte (id + 1) for -1..253, else 255 followed by the int.
        static void WritePackedId(BinaryWriter a_writer, int a_id)
        {
            if (a_id >= -1 && a_id < 254)
            {
                a_writer.Write((byte)(a_id + 1));
            }
            else
            {
                a_writer.Write((byte)255);
                a_writer.Write(a_id);
            }
        }

        static int ReadPackedId(BinaryReader a_reader)
        {
            int id = a_reader.ReadByte() - 1;
            if (id == 254)
                id = a_reader.ReadInt32();
            return id;
        }

        static void ReadEnumInto<T>(BinaryReader a_reader, ref T a_field) where T : Enum, IConvertible
        {
            a_field = a_reader.ReadEnum<T>();
        }

        // ---------------------------------------------------------------- CMD_MarkAsSeen

        static void MarkAsSeen_SerializeEntry(ref UID a_key, ref HashSet<ScriptableObjectWithGUID> a_value, int a_version, Serializer a_serializer)
        {
            a_key.AddSerialize(a_serializer, a_version);
            a_serializer.AddHashSetSO(a_version, ref a_value, new HashSet<ScriptableObjectWithGUID>());
        }

        [Restores("Core.Commands.CMD_MarkAsSeen", "SerializeInternal")]
        public static void MarkAsSeen_SerializeInternal(CMD_MarkAsSeen self, ref SerializerNetworkWrite a_writer)
        {
            SerializerNetworkWrite writer = a_writer;
            Dictionary<UID, HashSet<ScriptableObjectWithGUID>> defaultValue = new Dictionary<UID, HashSet<ScriptableObjectWithGUID>>();
            // lambda <SerializeInternal>b__8_0
            Serializer.ActionRefT_AddedVersion<UID, HashSet<ScriptableObjectWithGUID>> serialize =
                (ref UID a_key, ref HashSet<ScriptableObjectWithGUID> a_value, int a_version, Serializer a_serializer) =>
                    MarkAsSeen_SerializeEntry(ref a_key, ref a_value, a_version, a_serializer);
            writer.AddDictionary(0, ref CMD_MarkAsSeen.__f_m_objects(self), defaultValue, serialize);
        }

        [Restores("Core.Commands.CMD_MarkAsSeen", "DeserializeMessageInternal")]
        public static void MarkAsSeen_DeserializeMessageInternal(CMD_MarkAsSeen self, ref SerializerNetworkRead a_reader)
        {
            SerializerNetworkRead reader = a_reader;
            Dictionary<UID, HashSet<ScriptableObjectWithGUID>> defaultValue = new Dictionary<UID, HashSet<ScriptableObjectWithGUID>>();
            // lambda <DeserializeMessageInternal>b__9_0 (same body as b__8_0)
            Serializer.ActionRefT_AddedVersion<UID, HashSet<ScriptableObjectWithGUID>> serialize =
                (ref UID a_key, ref HashSet<ScriptableObjectWithGUID> a_value, int a_version, Serializer a_serializer) =>
                    MarkAsSeen_SerializeEntry(ref a_key, ref a_value, a_version, a_serializer);
            reader.AddDictionary(0, ref CMD_MarkAsSeen.__f_m_objects(self), defaultValue, serialize);
        }

        // ---------------------------------------------------------------- CMD_Customisation_ClearCustomClothing

        [Restores("Core.Commands.CMD_Customisation_ClearCustomClothing", "SerializeInternal")]
        public static void ClearCustomClothing_SerializeInternal(CMD_Customisation_ClearCustomClothing self, ref SerializerNetworkWrite a_writer)
        {
            WritePackedId(Serializer.__f_m_bw(a_writer), self.ActorId);
            Serializer.__f_m_bw(a_writer).WriteEnum(CMD_Customisation_ClearCustomClothing.__f_m_type(self));
            switch (CMD_Customisation_ClearCustomClothing.__f_m_type(self))
            {
                case CMD_Customisation_ClearCustomClothing.EType.BodyType:
                    Serializer.__f_m_bw(a_writer).WriteEnum(self.BodyType);
                    break;
                case CMD_Customisation_ClearCustomClothing.EType.BodyMaterialType:
                    Serializer.__f_m_bw(a_writer).WriteEnum(self.MaterialType);
                    break;
                case CMD_Customisation_ClearCustomClothing.EType.MascotType:
                    Serializer.__f_m_bw(a_writer).WriteEnum(self.MascotType);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.Commands.CMD_Customisation_ClearCustomClothing", "DeserializeMessageInternal")]
        public static void ClearCustomClothing_DeserializeMessageInternal(CMD_Customisation_ClearCustomClothing self, ref SerializerNetworkRead a_reader)
        {
            self.ActorId = ReadPackedId(Serializer.__f_m_br(a_reader));
            CMD_Customisation_ClearCustomClothing.__f_m_type(self) = Serializer.__f_m_br(a_reader).ReadEnum<CMD_Customisation_ClearCustomClothing.EType>();
            switch (CMD_Customisation_ClearCustomClothing.__f_m_type(self))
            {
                case CMD_Customisation_ClearCustomClothing.EType.BodyType:
                    ReadEnumInto(Serializer.__f_m_br(a_reader), ref self.BodyType);
                    break;
                case CMD_Customisation_ClearCustomClothing.EType.BodyMaterialType:
                    ReadEnumInto(Serializer.__f_m_br(a_reader), ref self.MaterialType);
                    break;
                case CMD_Customisation_ClearCustomClothing.EType.MascotType:
                    ReadEnumInto(Serializer.__f_m_br(a_reader), ref self.MascotType);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // ---------------------------------------------------------------- CMD_Customisation_Colour

        [Restores("Core.Commands.CMD_Customisation_Colour", "SerializeInternal")]
        public static void Colour_SerializeInternal(CMD_Customisation_Colour self, ref SerializerNetworkWrite a_writer)
        {
            WritePackedId(Serializer.__f_m_bw(a_writer), self.TargetId);
            Serializer.__f_m_bw(a_writer).WriteEnum(self.ColourType);
            Serializer.__f_m_bw(a_writer).WriteEnum(self.ColouredElement);
            WritePackedId(Serializer.__f_m_bw(a_writer), self.PaletteIndex);
            Serializer.__f_m_bw(a_writer).Write(self.IsClear);
            if (!self.IsClear)
            {
                Serializer.__f_m_bw(a_writer).WriteUID(self.Colour.CollectionId);
                Serializer.__f_m_bw(a_writer).WriteUID(self.Colour.ItemId);
            }
        }

        [Restores("Core.Commands.CMD_Customisation_Colour", "DeserializeMessageInternal")]
        public static void Colour_DeserializeMessageInternal(CMD_Customisation_Colour self, ref SerializerNetworkRead a_reader)
        {
            self.TargetId = ReadPackedId(Serializer.__f_m_br(a_reader));
            ReadEnumInto(Serializer.__f_m_br(a_reader), ref self.ColourType);
            ReadEnumInto(Serializer.__f_m_br(a_reader), ref self.ColouredElement);
            self.PaletteIndex = ReadPackedId(Serializer.__f_m_br(a_reader));
            self.IsClear = Serializer.__f_m_br(a_reader).ReadBoolean();
            if (!self.IsClear)
            {
                UID collectionId = Serializer.__f_m_br(a_reader).ReadUID();
                UID itemId = Serializer.__f_m_br(a_reader).ReadUID();
                self.Colour = new UIDCollectionBase<Core.GFX.Colours.ColourSwatchCollectionSO.Swatch>.Ref(collectionId, itemId, "");
            }
        }
    }
}
