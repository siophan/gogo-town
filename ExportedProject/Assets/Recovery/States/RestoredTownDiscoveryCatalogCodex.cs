using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Assets;
using Core.Common;
using Core.GameData.Data;
using Core.NPC;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Menus.Phone.AppMenus.Collections;
using Data = Core.UI.Menus.Phone.AppMenus.Collections.CollectionsData;
using Bespoke = Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Collections.BespokeCollection;

namespace GGT.Recovery.States
{
    public static class RestoredTownDiscoveryCatalogCodex
    {
        const string Category = "Core.UI.Menus.Phone.AppMenus.Collections.CollectionsData/";
        const string Menu = "Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Collections/";
        const string Instance = "Core.UI.Menus.Phone.AppMenus.Collections.DiscoveryCacheSO/Instance";

        [Restores(Category + "ActorTypeCategory`1", "Cache")]
        public static void CacheActors<T>(Data.ActorTypeCategory<T> self, ref List<IDiscoverable> output) where T : ActorType
        {
            using (ThreadSafeListPool<T>.Get(out var types))
            {
                AssetManager.Instance.GetAssetsOfType(ref types);
                foreach (var type in types)
                    if (!type.m_isHiddenContent && ((IDiscoverable)type).ShowInCollections && self.IsValid(type))
                        output.Add(type);
            }
        }

        [Restores(Category + "ActorTypeCategory`1", "IsValid")]
        public static bool ValidActor<T>(Data.ActorTypeCategory<T> self, T type) where T : ActorType => true;

        [Restores(Category + "ItemCategory", "IsValid")]
        public static bool ValidItem(Data.ItemCategory self, ItemActorType type) =>
            !(type is GarbageItemActorType) && !(type is ClothingItemActorType);

        [Restores(Category + "PropCategory", "IsValid")]
        public static bool ValidProp(Data.PropCategory self, PropActorType type) => type.m_appearsInInventory;

        [Restores(Category + "NPCCategory", "Cache")]
        public static void CacheNPC(Data.NPCCategory self, ref List<IDiscoverable> output)
        {
            using (ThreadSafeListPool<NPCDefSO>.Get(out var definitions))
            {
                AssetManager.Instance.GetAssetsOfType(ref definitions);
                foreach (var definition in definitions)
                    if (((IDiscoverable)definition).ShowInCollections && definition.m_npcType == self.Type)
                        output.Add(definition);
            }
        }

        [Restores(Category + "TreasureCategory", ".ctor")]
        public static void Treasure(Data.TreasureCategory self, UIDCollectionBase<ActorCategoryCollection_Treasure.Data>.Ref category)
        {
            self.m_category = category;
            if (category.TryResolve(out var data)) self.Init(data.DisplayName, data.CustomIcon);
        }

        [Restores(Category + "TreasureCategory", "IsValid")]
        public static bool ValidTreasure(Data.TreasureCategory self, TreasureActorType type) =>
            type.TreasureCategory.Equals(self.m_category);

        [Restores(Menu + "Collection", "Create")]
        public static Data.Category Create(UIMenu_PhoneApp_Collections.Collection self)
        {
            var category = (Data.Category)Activator.CreateInstance(Core.Data.TypeRef.__f_m_type(self.CollectionType));
            category.Init(self.Title, self.Icon);
            return category;
        }

        [Restores(Menu + "BespokeCollection", "Create")]
        public static Data.Category CreateBespoke(Bespoke self) => new Bespoke.Category(self);

        [Restores(Menu + "BespokeCollection/Category", ".ctor")]
        public static void NewBespoke(Bespoke.Category self, Bespoke source)
        {
            self.Source = source;
            self.Init(source.Title, source.Icon);
        }

        [Restores(Menu + "BespokeCollection/Category", "Cache")]
        public static void CacheBespoke(Bespoke.Category self, ref List<IDiscoverable> output)
        {
            foreach (var entry in self.Source.List)
                if (entry is IDiscoverable item) output.Add(item);
        }

        [Restores(Instance, ".ctor")]
        public static void NewInstance(DiscoveryCacheSO.Instance self) => self.m_categories = new List<Data.Category>();

        [Restores(Instance, "OnCreatedInternal")]
        public static void Created(DiscoveryCacheSO.Instance self) => self.BuildCategories();

        [Restores(Instance, "BuildCategories")]
        public static void Build(DiscoveryCacheSO.Instance self)
        {
            foreach (var item in self.Source.m_collections) self.m_categories.Add(item.Create());
            foreach (var item in self.Source.m_bespokeCollections) self.m_categories.Add(item.Create());
            foreach (var item in self.Source.m_treasureCategories) self.m_categories.Add(new Data.TreasureCategory(item));
            foreach (var category in self.m_categories) category.Build();
        }
    }
}
