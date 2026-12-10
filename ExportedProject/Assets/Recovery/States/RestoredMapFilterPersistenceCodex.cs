using System.Collections.Generic;
using Core.Serialization;
using Core.Utils;
using MC=Core.Actors.Modules.PlayerModules.MapFilterDataModule.Component;
namespace GGT.Recovery.States {
    // Native MapFilterDataModule.Component.SerializeChild and <>c callback:
    // v63 Dictionary<UID,bool>; null is preserved on disk, pre-v63 reads get a fresh empty map.
    public static class RestoredMapFilterPersistenceCodex {
        [Restores("Core.Actors.Modules.PlayerModules.MapFilterDataModule/Component","SerializeChild")]
        public static void SerializeChild(ref MC self,Serializer a_serializer)=>
            a_serializer.AddDictionary(63,ref MC.__f_m_filterStates(ref self),new Dictionary<UID,bool>(),SerializeEntry);
        static void SerializeEntry(ref UID key,ref bool value,Serializer serializer) {
            key.AddSerialize(serializer,63);
            serializer.AddBool(63,ref value,false);
        }
    }
}
