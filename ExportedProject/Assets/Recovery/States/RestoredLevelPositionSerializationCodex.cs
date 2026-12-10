using System;
using System.Runtime.CompilerServices;
using Core.Networking;
using Core.Serialization;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States
{
    public static class RestoredLevelPositionSerializationCodex
    {
        private const string PositionType = "Core.Actors.Modules.PositionModule/Component/LevelPosition";

        [Restores(PositionType, "Serialize")]
        public static void Serialize(ref LevelPosition self, Serializer serializer)
        {
            RuntimeHelpers.RunClassConstructor(typeof(SerializationExtensions).TypeHandle);
            if (SerializationManager.Instance == null)
            {
                throw new NullReferenceException();
            }

            self.SerializeChild(serializer);
        }

        [Restores(PositionType, "SerializeChild")]
        public static void SerializeChild(ref LevelPosition self, Serializer serializer)
        {
            if (!serializer.IsNetworking)
            {
                ref Vector3 position = ref LevelPosition.__f_m_position(ref self);
                serializer.AddInternalFloat(14, ref position.x, 0f);
                serializer.AddInternalFloat(14, ref position.y, 0f);
                serializer.AddInternalFloat(14, ref position.z, 0f);

                ref Vector3 offsets = ref LevelPosition.__f_m_localOffsets(ref self);
                serializer.AddInternalFloat(14, ref offsets.x, 0f);
                serializer.AddInternalFloat(14, ref offsets.y, 0f);
                serializer.AddInternalFloat(14, ref offsets.z, 0f);
            }
            else
            {
                byte flags = 0;
                Vector3 values;
                if (serializer.IsReading)
                {
                    values = Vector3.zero;
                }
                else
                {
                    Vector3 position = LevelPosition.__f_m_position(ref self);
                    // Original PE constant 0x184807D90 is 0.01f, inclusive.
                    if (Math.Abs(position.x) >= 0.01f)
                    {
                        flags |= 0x10;
                    }
                    if (Math.Abs(position.y) >= 0.01f)
                    {
                        flags |= 0x20;
                    }
                    if (Math.Abs(position.z) >= 0.01f)
                    {
                        flags |= 0x40;
                    }

                    values = LevelPosition.__f_m_localOffsets(ref self);
                    if (Math.Abs(values.x) >= 0.01f)
                    {
                        flags |= 2;
                    }
                    if (Math.Abs(values.y) >= 0.01f)
                    {
                        flags |= 4;
                    }
                    if (Math.Abs(values.z) >= 0.01f)
                    {
                        flags |= 8;
                    }
                }

                serializer.AddByte(14, ref flags, 0);
                if ((flags & 2) != 0)
                {
                    serializer.AddFloatQuantised(14, ref values.x, 0f);
                }
                if ((flags & 4) != 0)
                {
                    serializer.AddFloatQuantised(14, ref values.y, 0f);
                }
                if ((flags & 8) != 0)
                {
                    serializer.AddFloatQuantised(14, ref values.z, 0f);
                }

                // Commit each vector only after all of its selected components.
                if (serializer.IsReading)
                {
                    LevelPosition.__f_m_localOffsets(ref self) = values;
                    values = Vector3.zero;
                }
                else
                {
                    values = LevelPosition.__f_m_position(ref self);
                }

                if ((flags & 0x10) != 0)
                {
                    serializer.AddFloatQuantised(14, ref values.x, 0f);
                }
                if ((flags & 0x20) != 0)
                {
                    serializer.AddFloatQuantised(14, ref values.y, 0f);
                }
                if ((flags & 0x40) != 0)
                {
                    serializer.AddFloatQuantised(14, ref values.z, 0f);
                }
                if (serializer.IsReading)
                {
                    LevelPosition.__f_m_position(ref self) = values;
                }
            }

            serializer.AddChildSerialize(14, ref LevelPosition.__f_m_level(ref self));
            serializer.AddInt(73, ref LevelPosition.__f_m_localOffsetRotation(ref self), 0);
            if (serializer.IsReading)
            {
                self.RawWorldPosition = LevelPosition.__f_m_localOffsets(ref self) + LevelPosition.__f_m_position(ref self);
                self.RotatedWorldPosition = self.GetRotatedWorldPosition();
            }
        }

        [Restores("Core.Networking.NetworkValue_LevelPosition", "Write")]
        public static void Write(NetworkValue_LevelPosition self, SerializerNetworkWrite writer, LevelPosition value)
        {
            value.Serialize(writer);
        }

        [Restores("Core.Networking.NetworkValue_LevelPosition", "Read")]
        public static LevelPosition Read(NetworkValue_LevelPosition self, SerializerNetworkRead reader)
        {
            LevelPosition value = default;
            value.Serialize(reader);
            return value;
        }
    }
}
