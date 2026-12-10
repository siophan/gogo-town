using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Categories;
using Core.GameData;
using Core.GameData.Data;
using Core.Localization;
using Core.Managers;
using Core.Utils;
using UnityEngine.AddressableAssets;
namespace GGT.Recovery.States {
    // Ownership/UI queries and inventory grants only; no placement/build execution.
    public static class RestoredPropInventoryCodex {
        const string P = "Core.Actors.Types.PropActorType";
        [Restores(P,"CollectProp")]
        public static int CollectProp(int a_playerId, PropActorType a_prop, int a_quantity) {
            SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Props inventory);
            int amount = a_prop is BuildingFitoutActorType ? -1 : a_quantity;
            inventory.Add(a_playerId,true,a_prop,amount,false);
            return amount;
        }
        [Restores(P,"Core.Collectables.ICollectable.Collect")]
        public static void Collect(PropActorType self, int a_sourceActor, int a_targetActor, int a_quantity, out int a_actualQuantity, out UID a_uid) {
            a_actualQuantity = PropActorType.CollectProp(a_targetActor,self,a_quantity);
            a_uid = self.GUID;
        }
        [Restores(P,"CanProduce")]
        public static bool CanProduce(PropActorType self) {
            if (!(self is BuildingFitoutActorType)) return true;
            SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Props inventory);
            return !inventory.IsDiscovered(self);
        }
        [Restores(P,"Core.Collectables.ICollectable.TryGetSprite")]
        public static bool TryGetSprite(PropActorType self, out AssetReferenceSprite a_sprite) {
            var module = self.GetModule<IconModule>();
            a_sprite = (object)module != null ? module.m_iconSprite : null;
            return a_sprite != null;
        }
        [Restores(P,"get_AppearsInInventory")]
        public static bool AppearsInInventory(PropActorType self) => self.m_appearsInInventory;
        [Restores(P,"get_Category")]
        public static InventoryCategorySO Category(PropActorType self) => self.m_inventoryCategory;
        [Restores(P,"get_DisplayCategory")]
        public static LocalizedString DisplayCategory(PropActorType self) => self.m_inventoryCategory ? self.m_inventoryCategory.Title : LocalizedString.Empty;
    }
}
