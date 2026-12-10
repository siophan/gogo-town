using System.Collections.Generic;
using Core.GameData.Data;
using Core.Serialization;
using Core.Utils;
namespace GGT.Recovery.States {
    public static class RestoredSeedSerializationCodex {
        [Restores("Core.GameData.Data.GameData_Inventory_SeedType","SerializeChild")]
        public static void SerializeChild(GameData_Inventory_SeedType self,Serializer a_serializer) {
            self.__base_SerializeChild(a_serializer);
            a_serializer.AddList(14,ref GameData_Inventory_SeedType.__f_m_identified(self),new List<UID>());
        }
    }
}
