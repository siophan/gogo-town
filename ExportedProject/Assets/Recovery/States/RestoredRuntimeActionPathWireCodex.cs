using System.IO;
using Core.Actors.Actions;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredRuntimeActionPathWireCodex
    {
        [Restores("Core.Serialization.BinaryExtensions", "WriteUID")]
        public static void WriteUid(BinaryWriter writer, UID id)
        {
            var data = UID.__f_m_data(ref id);
            if (data != null && data.Length == 2 && data[0] != 0 && data[1] != 0)
            {
                writer.Write(data[0]);
                writer.Write(data[1]);
            }
            else
            {
                writer.Write(0L);
                writer.Write(0L);
            }
        }

        [Restores("Core.Serialization.BinaryExtensions", "ReadUID")]
        public static UID ReadUid(BinaryReader reader) => UID.Create(reader.ReadInt64(), reader.ReadInt64());

        [Restores("Core.Actors.Actions.RuntimeActionPath", "Serialize")]
        public static void Write(ref RuntimeActionPath self, ref SerializerNetworkWrite writer)
        {
            writer.BinaryWriter.Write(self.OwnerId);
            writer.BinaryWriter.Write(self.SourceGUID);
            writer.BinaryWriter.Write(unchecked((byte)RuntimeActionPath.__f_m_pathType(ref self)));
            writer.BinaryWriter.Write(unchecked((byte)self.LogicIndex));
            BinaryExtensions.WriteUID(writer.BinaryWriter, self.VariableGroupUID);
        }

        [Restores("Core.Actors.Actions.RuntimeActionPath", "Deserialize")]
        public static void Read(ref SerializerNetworkRead reader, ref RuntimeActionPath path)
        {
            path.OwnerId = reader.BinaryReader.ReadInt32();
            path.SourceGUID = reader.BinaryReader.ReadInt32();
            RuntimeActionPath.__f_m_pathType(ref path) = (RuntimeActionPath.EPathType)reader.BinaryReader.ReadByte();
            path.LogicIndex = reader.BinaryReader.ReadByte();
            path.VariableGroupUID = BinaryExtensions.ReadUID(reader.BinaryReader);
        }
    }
}
