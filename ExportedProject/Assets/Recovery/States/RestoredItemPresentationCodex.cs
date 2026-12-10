using Core.Actors.Categories;
using Core.Actors.Types;
using Core.Categories;
using Core.Common;
using Core.Localization;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;
namespace GGT.Recovery.States {
    public static class RestoredItemPresentationCodex {
        [Restores("Core.Actors.Types.ItemActorType","GetItemTagStrings")]
        public static string GetItemTagStrings(ItemActorType self) {
            string text = string.Empty;
            int index = 0;
            foreach (var tag in self.ItemTags) {
                var colour = ColorUtility.ToHtmlStringRGBA(tag.m_colour);
                text = string.Concat(text,"<color=#",colour,">",tag.DisplayName,"</color>");
                // Native appends separator AFTER each item from index1 onward, not between all tags.
                if (index > 0) text += " | ";
                index++;
            }
            return text;
        }
        [Restores("Core.Categories.InventoryCategorySO","get_Sprite")]
        public static AssetReferenceSprite CategorySprite(InventoryCategorySO self) => self.Icon;
        [Restores("Core.Categories.InventoryCategorySO","get_Colour")]
        public static Color CategoryColour(InventoryCategorySO self) => self.m_colour;
        [Restores("Core.Actors.Types.PropActorType","get_DisplayTag")]
        public static LocalizedString PropDisplayTag(PropActorType self) {
            if (!self.m_displayTag.IsEmpty) return self.m_displayTag;
            if (self.PropCategory.TryResolve(out var category) && !category.DisplayTag.IsEmpty) return category.DisplayTag;
            return LocalizedString.Empty;
        }
        [Restores("Core.Actors.Categories.ActorCategoryCollection`1","get_NumItems")]
        public static int CategoryCount<T>(ActorCategoryCollection<T> self) where T:ActorCategory => self.m_values?.Count ?? 0;
        [Restores("Core.Actors.Categories.ActorCategoryCollection`1","GetItemAt")]
        public static IUIDCollectionData CategoryItem<T>(ActorCategoryCollection<T> self, int a_index) where T:ActorCategory => self.m_values[a_index];
        [Restores("Core.Actors.Categories.ActorCategoryCollection`1","SetItemAt")]
        public static void SetCategoryItem<T>(ActorCategoryCollection<T> self, int a_index, IUIDCollectionData a_collectionData) where T:ActorCategory {
            var values=self.m_values;
            if(values==null)throw new System.NullReferenceException();
            values[a_index]=(T)a_collectionData;
        }
        [Restores("Core.Actors.Categories.ActorCategory","get_ID")]
        public static UID CategoryID(ActorCategory self) => ActorCategory.__f_m_uid(self);
        [Restores("Core.Actors.Categories.ActorCategory","set_ID")]
        public static void SetCategoryID(ActorCategory self, UID value) => ActorCategory.__f_m_uid(self) = value;
    }
}
