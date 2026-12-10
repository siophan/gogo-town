using System.Collections.Generic;
using System.IO;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredRadioDataSerializationCodex
    {
        [Restores("Radio/SerializedData", "Serialize")]
        public static void Serialize(Radio.SerializedData self, Serializer serializer)
        {
            serializer.SerializeClass(self);
        }

        [Restores("Radio/SerializedData", "SerializeChild")]
        public static void SerializeChild(Radio.SerializedData self, Serializer serializer)
        {
            serializer.AddInt(48, ref Radio.SerializedData.__f_m_currentStation(self), 0);
            serializer.AddHashSet(48, ref self.LikedTracks, new HashSet<UID>());
            serializer.AddHashSet(48, ref self.ThumbsDownTracks, new HashSet<UID>());
        }

        [Restores("Radio", "CALLBACK_OnLoadSuccess")]
        public static void LoadSuccess(Radio self, byte[] bytes)
        {
            var reader = new SerializerRead(new MemoryStream(bytes, true));
            int version = reader.ReadEncodedInt();
            reader.Version = version;
            reader.AddChildSerialize(version, ref Radio.__f_m_data(self));
            Radio.__bf_Loaded(self) = true;
        }
    }
}
