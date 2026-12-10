using System.Collections.Generic;
using Core.Actors.Types;
using Core.Assets;
using Core.Common;
using Core.Items;
using Core.KeyItems;
using Core.Recipes;
using Data = Core.UI.Menus.Phone.AppMenus.Collections.CollectionsData;
using Core.GameData.Data;
using Core.Localization;
using UnityEngine.AddressableAssets;
using Category = Core.UI.Menus.Phone.AppMenus.Collections.CollectionsData.Category;

namespace GGT.Recovery.States
{
    public static class RestoredCollectionCategoryCodex
    {
        private const string Owner = "Core.UI.Menus.Phone.AppMenus.Collections.CollectionsData/Category";

        [Restores(Owner, "get_Total")]
        public static int Total(Category self) => self.m_list.Count;

        [Restores(Owner, "Init")]
        public static void Init(Category self, LocalizedString title, AssetReferenceSprite icon)
        {
            self.Title = title;
            self.Icon = icon;
        }

        [Restores(Owner, "Build")]
        public static void Build(Category self)
        {
            ref var entries = ref self.m_list;
            if (entries != null) return;
            entries = new List<IDiscoverable>();
            self.Cache(ref entries);
        }

        [Restores(Owner, "Refresh")]
        public static void Refresh(Category self)
        {
            if (self.m_list != null) self.RefreshDiscoveredCount();
        }

        [Restores(Owner, "RefreshDiscoveredCount")]
        public static void RefreshDiscoveredCount(Category self)
        {
            int count = 0;
            foreach (var item in self.m_list)
                if (IDiscoverable.IsDiscovered(item)) count++;
            self.Discovered = count;
        }

        [Restores(Owner, "GetList")]
        public static void GetList(Category self, ref List<IDiscoverable> output)
        {
            self.Build();
            var entries = self.m_list;
            if (self.m_shouldSort) entries.Sort(self.SortList);
            output.AddRange(entries);
        }

        [Restores(Owner, "SortList")]
        public static int SortList(Category self, IDiscoverable x, IDiscoverable y) => IDiscoverable.Sort(x, y);

        [Restores("Core.GameData.Data.IDiscoverable", "Sort")]
        public static int Sort(IDiscoverable x, IDiscoverable y)
        {
            if (x is ScriptableObjectWithGUID left && y is ScriptableObjectWithGUID right)
                return string.CompareOrdinal(left.m_threadSafeName, right.m_threadSafeName);
            return string.CompareOrdinal(x.GetDisplayName().GetTranslation(), y.GetDisplayName().GetTranslation());
        }

        private const string Categories = "Core.UI.Menus.Phone.AppMenus.Collections.CollectionsData/";

        [Restores(Categories + "KeyItemCategory", "Cache")]
        public static void CacheKeys(Data.KeyItemCategory self, ref List<IDiscoverable> output)
        {
            using (ThreadSafeListPool<KeyItem>.Get(out var assets))
            {
                AssetManager.Instance.GetAssetsOfType(ref assets);
                foreach (IDiscoverable asset in assets)
                    if (asset.ShowInCollections) output.Add(asset);
            }
        }

        [Restores(Categories + "ClothingCategory", "Cache")]
        public static void CacheClothes(Data.ClothingCategory self, ref List<IDiscoverable> output)
        {
            using (ThreadSafeListPool<ItemTemplateClothing>.Get(out var assets))
            {
                AssetManager.Instance.GetAssetsOfType(ref assets);
                foreach (IDiscoverable asset in assets)
                    if (asset.ShowInCollections) output.Add(asset);
            }
        }

        [Restores(Categories + "RecipeCategory", "Cache")]
        public static void CacheRecipes(Data.RecipeCategory self, ref List<IDiscoverable> output)
        {
            using (ThreadSafeListPool<Recipe>.Get(out var assets))
            {
                AssetManager.Instance.GetAssetsOfType(ref assets);
                foreach (var recipe in assets)
                    if (((IDiscoverable)recipe).ShowInCollections && !(recipe.m_output is ClothingItemActorType))
                        output.Add(recipe);
            }
        }

        [Restores(Categories + "RecipeCategory", "SortList")]
        public static int SortRecipes(Data.RecipeCategory self, IDiscoverable x, IDiscoverable y)
        {
            if (x is Recipe first && y is Recipe second &&
                first.m_output is ItemActorType left && second.m_output is ItemActorType right &&
                left.Tier != right.Tier)
                return left.Tier.CompareTo(right.Tier);
            return IDiscoverable.Sort(x, y);
        }
    }
}
