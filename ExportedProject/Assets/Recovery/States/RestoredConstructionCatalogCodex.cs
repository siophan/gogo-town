using System.Linq;
using Core.Actors;
using Core.Actors.Categories;
using Core.Actors.Dockable;
using Core.Actors.Permissions;
using Core.Actors.Types;
using Core.GameData;
using Core.GameData.Data;
using Core.Recipes;
using Core.Unlockables;
using Core.Unlockables.Types;

namespace GGT.Recovery.States
{
    public static class RestoredConstructionCatalogCodex
    {
        [Restores("Core.Actors.Categories.PropCategoryGroup", "CanPlaceInLevel")]
        public static bool CanPlace(PropCategoryGroup rules, PropActorType prop)
        {
            return !rules.HiddenCategories.Contains(prop.PropCategory);
        }

        [Restores("Core.Actors.Dockable.DockableStorage", "GetQuantityKey")]
        public static ActorType QuantityKey(DockableStorage storage, int actorId)
        {
            var manager = ActorManager.Instance;
            return manager ? manager.GetActorType(actorId) : null;
        }

        [Restores("Core.Unlockables.Types.UnlockableProp", "GetInventory")]
        public static GameData_Inventory<PropActorType> PropInventory(UnlockableProp unlock)
        {
            GameDataManager.Instance.TryGetData(out GameData_Inventory_Props inventory);
            return inventory;
        }

        [Restores("Core.Unlockables.Types.UnlockableRecipe", "GetInventory")]
        public static GameData_Inventory<Recipe> RecipeInventory(UnlockableRecipe unlock)
        {
            GameDataManager.Instance.TryGetData(out GameData_Inventory_Recipes inventory);
            return inventory;
        }

        [Restores("Core.Unlockables.Unlockable", "get_CanAfford")]
        public static bool CanAffordUnlock(Unlockable unlock)
        {
            return GameDataManager.Instance.TryGetData(out GameData_EGO currency) && GameData_Currency.__f_m_amount(currency) >= unlock.Cost;
        }

        [Restores("Core.Unlockables.Types.UnlockableSlot", "IsMatch")]
        public static bool IsSlotMatch(UnlockableSlot unlock, ActorType type, OwnerSlotDef slot)
        {
            return (UnityEngine.Object)unlock.m_prop == type && (UnityEngine.Object)unlock.m_slotType == slot;
        }
    }
}
