using System;
using System.Runtime.CompilerServices;
using Core.Assets;
using Core.Grids;
using Core.Level;
using Core.Networking;
using Core.Serialization;
using Core.Utils;
using UnityObject = UnityEngine.Object;

namespace GGT.Recovery.States
{
    public static class RestoredLevelGridSerializationCodex
    {
        private const string LevelType = "Core.Level.LevelData/Level";

        [Restores(LevelType, ".ctor")]
        public static void Construct(ref LevelData.Level self, int index)
        {
            self.LevelIndex = index;
        }

        [Restores(LevelType, "Serialize")]
        public static void Serialize(ref LevelData.Level self, Serializer serializer)
        {
            // Preserve the original inlined SerializeStruct initialization order.
            RuntimeHelpers.RunClassConstructor(typeof(SerializationExtensions).TypeHandle);
            if (SerializationManager.Instance == null)
            {
                throw new NullReferenceException();
            }

            self.SerializeChild(serializer);
        }

        [Restores(LevelType, "SerializeChild")]
        public static void SerializeChild(ref LevelData.Level self, Serializer serializer)
        {
            if (serializer.IsReading && serializer.Version < 86)
            {
                UID legacyId = default;
                legacyId.AddSerialize(serializer, 14);
                int legacyInstance = 0;
                serializer.AddInt(14, ref legacyInstance, 0);
                LevelData level = AssetManager.Instance.GetAssetWithGuid<LevelData>(legacyId);
                if ((UnityObject)level != null)
                {
                    self.LevelIndex = level.LevelIndex;
                }

                return;
            }

            serializer.AddInt(86, ref self.LevelIndex, 0);
        }

        [Restores("Core.Networking.NetworkValue_Grid", "Write")]
        public static void WriteGrid(NetworkValue_Grid self, SerializerNetworkWrite writer, GridManager.Grid value)
        {
            LevelData.Level level = Grid2D.__f_m_level(value);
            level.Serialize(writer);
        }

        [Restores("Core.Networking.NetworkValue_Grid", "Read")]
        public static GridManager.Grid ReadGrid(NetworkValue_Grid self, SerializerNetworkRead reader)
        {
            LevelData.Level level = default;
            level.Serialize(reader);
            return GridManager.Instance.m_indexToGrid[level.LevelIndex];
        }
    }
}
