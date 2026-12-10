using System.Collections.Generic;
using Core.Platform.PC;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredSerializationManagerConstructionCodex
    {
        [Restores("Core.Serialization.SerializationManager", ".ctor")]
        public static void Construct(SerializationManager self)
        {
            SerializationManager.__f_m_tocGuidToOffset(self) = new Dictionary<int, int>();
            SerializationManager.__f_m_writeCapacityHint(self) = 0x400000;
            SerializationManager.__f_m_saveLoad(self) = new SaveDataPC();
        }
    }
}
