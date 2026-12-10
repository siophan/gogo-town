using Core.Achievements;
using Core.Actors.ActionStage;
using Core.Actors.Dockable;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Colours;
using Core.Common;
using Core.GameData;
using Core.GameData.Data;
using Core.Items;
using Core.KeyItems;
using Core.Level;
using Core.Mascot;
using Core.Networking;
using Core.NPC;
using Core.Phone;
using Core.Recipes;
using Core.Seeds;

namespace GGT.Recovery.States
{
    public static class RestoredDiscoveryQuantitiesCodex
    {
        [Restores("Core.GameData.Data.IDiscoverable", "GetNumDiscovered", IsStatic = true)]
        public static int GetNumDiscovered(IDiscoverable a_discoverable)
        {
            switch (a_discoverable) {
                case PropActorType prop: return GameDataManager.Instance.GetData<GameData_Inventory_Props>().GetCount(prop.GUID);
                case SeedType seed: return GameDataManager.Instance.GetData<GameData_Inventory_SeedType>().GetCount(seed.GUID);
                case PhoneAppDef app: return GameDataManager.Instance.GetData<GameData_Inventory_Apps>().GetCount(app.GUID);
                case ItemTemplateClothing clothing: return GameDataManager.Instance.GetData<GameData_Inventory_Clothing>().GetCount(clothing.GUID);
                case MascotElementSO mascot: return GameDataManager.Instance.GetData<GameData_Inventory_MascotClothing>().GetCount(mascot.GUID);
                case Recipe recipe: return GameDataManager.Instance.GetData<GameData_Inventory_Recipes>().GetCount(recipe.GUID);
                case TerrainType terrain: return GameDataManager.Instance.GetData<GameData_Inventory_Terrain>().GetCount(terrain.GUID);
                case KeyItem keyItem: return GameDataManager.Instance.GetData<GameData_Inventory_KeyItem>().GetCount(keyItem.GUID);
                case ActionStageActorType emote: return GameDataManager.Instance.GetData<GameData_Inventory_Emotes>().GetCount(emote.GUID);
                case DockableActorType dockable: return GameDataManager.Instance.GetData<GameData_Dockable_Inventory>().GetCount(dockable.GUID);
                case WallpaperSO wallpaper: return GameDataManager.Instance.GetData<GameData_Inventory_Wallpapers>().GetCount(wallpaper.GUID);
                case TreasureActorType treasure: return TreasureInventory.GetNumDiscovered(treasure);
                case NPCDefSO npc:
                    if (GameData_Inventory_GenericCollection.Instance.IsDiscovered(npc.GUID)) return 1;
                    return NPCUtils.HasJoinedTown(npc, out _) ? 1 : 0;
            }
            return GameDataManager.Instance.GetData<GameData_Inventory_GenericCollection>().GetCount(((ScriptableObjectWithGUID)a_discoverable).GUID);
        }

        [Restores("Core.GameData.Data.IDiscoverable", "TryAchievement", IsStatic = true)]
        public static void TryAchievement(IDiscoverable discoverable)
        {
            if (!NetworkState.IsHostMachine) return;
            if (discoverable.CustomAchievementCode != AchievementStatUnlock.ECode.NONE)
                AchievementStats.Instance.SetValue(-1, discoverable.CustomAchievementCode, 1, false);
            if (discoverable.TypeAchievementCode != AchievementStatUnlock.ECode.NONE)
                AchievementStats.Instance.AddValue(-1, discoverable.TypeAchievementCode, 1, 1);
        }
    }
}
