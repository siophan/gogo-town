using Core.Achievements;
using Core.Actors;
using Core.Data;
using Core.GameData;
using Core.GameData.Data;
using Core.Items;
using Core.Localization;
using Core.Managers;
using Core.Utils;
using UnityEngine.AddressableAssets;
namespace GGT.Recovery.States {
    // Native item ownership, pickup and presentation queries, not crafting execution.
    public static class RestoredClothingItemsCodex {
        const string C = "Core.Items.ItemTemplateClothing";
        [Restores(C,".ctor")]
        public static void Construct(ItemTemplateClothing self) {
            self.m_showInCollections = true;
            self.m_showInCustomisationMenu = true;
        }
        [Restores(C,"GetActorType")]
        public static ActorType GetActorType(ItemTemplateClothing self) => GlobalVars.Get<GlobalVars_Actors>().ClothingActorType;
        [Restores(C,"Core.GameData.Data.IDiscoverable.get_ShowInCollections")]
        public static bool ShowInCollections(ItemTemplateClothing self) => self.m_showInCollections;
        [Restores(C,"Core.GameData.Data.IDiscoverable.get_CustomAchievementCode")]
        public static AchievementStatUnlock.ECode CustomAchievementCode(ItemTemplateClothing self) => self.m_customAchievementCode;
        [Restores(C,"GetDisplayName")]
        public static LocalizedString GetDisplayName(ItemTemplateClothing self) => self.m_displayName.GetOrElse(LocalizedString.Empty);
        [Restores(C,"CanProduce")]
        public static bool CanProduce(ItemTemplateClothing self) {
            return !SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Clothing inventory) || !inventory.HasAny(self);
        }
        [Restores(C,"Collect")]
        public static void Collect(ItemTemplateClothing self, int a_sourceActor, int a_targetActor, int a_quantity, out int a_actualQuantity, out UID a_uid) {
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Clothing inventory))
                inventory.Add(a_targetActor,true,self,1,false);
            a_actualQuantity = -1;
            a_uid = self.GUID;
        }
        [Restores(C,"TryGetSprite")]
        public static bool TryGetSprite(ItemTemplateClothing self, out AssetReferenceSprite a_sprite) {
            a_sprite = self.GetSprite();
            return a_sprite != null;
        }
    }
}
