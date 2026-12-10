using System.Collections.Generic;
using Core.Common;
using Core.GameData.Data;
using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Types;
using Core.Assets;
using Core.Managers;
using Core.Sandbox;
using GD=Core.GameData.GameData;

namespace GGT.Recovery.States {
    public static class RestoredGenericInventoryCodex {
        // GameData_Inventory_GenericCollection.txt: assigns Instance, rents/populates a list,
        // then releases it without iterating. Preserve the lookup/exception effects of GetEntries.
        [Restores("Core.GameData.Data.GameData_Inventory_GenericCollection","PostInitInternal")]
        public static void PostInit(GameData_Inventory_GenericCollection self) {
            GameData_Inventory_GenericCollection.Instance=self;
            using(ThreadSafeCollectionPool<List<ScriptableObjectWithGUID>,ScriptableObjectWithGUID>.Get(out var values))
                self.GetEntries(ref values);
        }
        [Restores("Core.GameData.Data.GameData_Inventory_GenericCollection","AddAll")]
        public static void AddAll<TType>(GameData_Inventory_GenericCollection self) where TType:ActorType {
            using(ThreadSafeCollectionPool<List<TType>,TType>.Get(out var values)) {
                SingletonManager<AssetManager>.Instance.GetAssetsOfType(ref values);
                foreach(var value in values)if(!value.m_isHiddenContent)self.AddNonSerializedStartingValue(value,-1);
            }
        }
        [Restores("Core.GameData.Data.GameData_Inventory_GenericCollection","InitStartingDataInternal")]
        public static void Init(GameData_Inventory_GenericCollection self,bool a_isNewGame,GD.IStartingData a_data) {
            // Global method metadata 0x184CF1878 and 0x184CF1898 resolve these exact type arguments.
            if(!SandboxModeHelper.IsSandboxMode)return;
            self.AddAll<VehicleActorType>();
            self.AddAll<DockableActorType>();
        }
    }
}
