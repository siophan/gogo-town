using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Modules.Inventories;
using Core.Actors.Modules.PlayerModules;
using Core.Actors.Types;
using Core.Common;
using Core.GameData;
using Core.GameData.Data;
using Core.Level;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Phone;
using Core.Recipes;
using Core.ResearchTree;
using Core.RuntimeData;
using Core.Seeds;
using Core.Story;
using Core.TechTree;
using Core.TechTree.Package;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.States {
    // Tech tree package contents (ISIL PackageContents*.txt): what a purchased package actually unlocks.
    // PackageContents vtable: Tag 4, GetQuantity 5, IsHidden 6, SortOrder 7, GetDebugDescription 8, Apply 9,
    // GetSpriteInternal 10, GetNameInternal 11, GetDescriptionInternal 12, GetUnseenRebuyQuantity 13, TryGetCategory 14,
    // then GetInventory 15 and PostApplyInternal 16 on the inventory item bases.
    public static class RestoredTechTreeContents {
        const string P = "Core.TechTree.Package.";
        const string PC = P + "PackageContents";
        const string ITEM = P + "PackageContents_InventoryItem`1";
        const string ITEMQ = P + "PackageContents_InventoryItemWithQuantity`1";

        static GameDataManager GameData => SingletonManager<GameDataManager>.Instance;

        // ---- PackageContents ----

        [Restores(PC, ".ctor")]
        public static void Contents_Ctor(PackageContents self) { }

        [Restores(PC, "get_Name")]
        public static LocalizedString Contents_get_Name(PackageContents self) =>
            PackageContents.__f_m_overrideName(self).GetOrElse(self.GetNameInternal());

        [Restores(PC, "get_Description")]
        public static LocalizedString Contents_get_Description(PackageContents self) =>
            PackageContents.__f_m_overrideDescription(self).GetOrElse(self.GetDescriptionInternal());

        [Restores(PC, "get_Tag")]
        public static LocalizedString Contents_get_Tag(PackageContents self) => LocalizedString.Empty;

        [Restores(PC, "get_IsHidden")]
        public static bool Contents_get_IsHidden(PackageContents self) => false;

        [Restores(PC, "ToString")]
        public static string Contents_ToString(PackageContents self) => self.GetDebugDescription();

        [Restores(PC, "GetUnseenRebuyQuantity")]
        public static int Contents_GetUnseenRebuyQuantity(PackageContents self, int a_playerId, TechTreeRebuySO.Instance a_techTreeRebuy) => 0;

        [Restores(PC, "TryGetCategory")]
        public static bool Contents_TryGetCategory(PackageContents self, out PackageCategory a_category) {
            a_category = null;
            return false;
        }

        [Restores(PC, "get_Sprite")]
        public static AssetReferenceSprite Contents_get_Sprite(PackageContents self) {
            if (self.OptionalSprite != null && self.OptionalSprite.RuntimeKeyIsValid()) return self.OptionalSprite;
            return self.GetSpriteInternal();
        }

        // ---- PackageContents_InventoryItem<T> ----

        [Restores(ITEM, ".ctor")]
        public static void Item_Ctor<T>(PackageContents_InventoryItem<T> self) where T : ScriptableObjectWithGUID { }

        [Restores(ITEM, "get_Item")]
        public static T Item_get_Item<T>(PackageContents_InventoryItem<T> self) where T : ScriptableObjectWithGUID =>
            PackageContents_InventoryItem<T>.__f_m_item(self);

        [Restores(ITEM, "get_GetQuantity")]
        public static int Item_get_GetQuantity<T>(PackageContents_InventoryItem<T> self) where T : ScriptableObjectWithGUID => -1;

        [Restores(ITEM, "Apply")]
        public static void Item_Apply<T>(PackageContents_InventoryItem<T> self, int a_purchaseCount, bool a_silent)
                where T : ScriptableObjectWithGUID {
            self.GetInventory().SetInfinite(-1, PackageContents_InventoryItem<T>.__f_m_item(self), a_silent);
            self.PostApplyInternal(a_silent);
        }

        [Restores(ITEM, "PostApplyInternal")]
        public static void Item_PostApplyInternal<T>(PackageContents_InventoryItem<T> self, bool a_silent)
                where T : ScriptableObjectWithGUID { }

        // ---- PackageContents_InventoryItemWithQuantity<T> ----

        [Restores(ITEMQ, ".ctor")]
        public static void ItemQ_Ctor<T>(PackageContents_InventoryItemWithQuantity<T> self) where T : ScriptableObjectWithGUID {
            PackageContents_InventoryItemWithQuantity<T>.__f_m_quantity(self) = -1;
        }

        [Restores(ITEMQ, "get_Item")]
        public static T ItemQ_get_Item<T>(PackageContents_InventoryItemWithQuantity<T> self) where T : ScriptableObjectWithGUID =>
            PackageContents_InventoryItemWithQuantity<T>.__f_m_item(self);

        [Restores(ITEMQ, "get_Quantity")]
        public static int ItemQ_get_Quantity<T>(PackageContents_InventoryItemWithQuantity<T> self) where T : ScriptableObjectWithGUID =>
            PackageContents_InventoryItemWithQuantity<T>.__f_m_quantity(self);

        [Restores(ITEMQ, "get_GetQuantity")]
        public static int ItemQ_get_GetQuantity<T>(PackageContents_InventoryItemWithQuantity<T> self) where T : ScriptableObjectWithGUID =>
            PackageContents_InventoryItemWithQuantity<T>.__f_m_quantity(self);

        [Restores(ITEMQ, "get_IsHidden")]
        public static bool ItemQ_get_IsHidden<T>(PackageContents_InventoryItemWithQuantity<T> self) where T : ScriptableObjectWithGUID =>
            PackageContents_InventoryItemWithQuantity<T>.__f_m_item(self) is IGameContent content && content.IsHiddenContent;

        // A quantity of -1 marks the item as infinite; otherwise that many are added to the (serialized) inventory.
        [Restores(ITEMQ, "Apply")]
        public static void ItemQ_Apply<T>(PackageContents_InventoryItemWithQuantity<T> self, int a_purchaseCount, bool a_silent)
                where T : ScriptableObjectWithGUID {
            GameData_Inventory<T> inventory = self.GetInventory();
            int quantity = PackageContents_InventoryItemWithQuantity<T>.__f_m_quantity(self);
            T item = PackageContents_InventoryItemWithQuantity<T>.__f_m_item(self);
            if (quantity != -1) inventory.Add(-1, false, item, quantity, a_silent);
            else inventory.SetInfinite(-1, item, a_silent);
        }

        // Shared by the Dockable and Prop contents: 1 when the item is a rebuy item the player has not seen yet.
        static int UnseenRebuyQuantity<T>(T a_item, int a_playerId, TechTreeRebuySO.Instance a_techTreeRebuy) where T : ActorType {
            if (!a_techTreeRebuy.IsRebuyItem(a_item)) return 0;
            return SeenDataModule.Component.IsSeen(a_playerId, a_techTreeRebuy.Source.GUID, a_item) ? 0 : 1;
        }

        // ---- PackageContents_Dockable ----

        static DockableActorType Item(PackageContents_Dockable self) =>
            PackageContents_InventoryItemWithQuantity<DockableActorType>.__f_m_item(self);

        [Restores(P + "PackageContents_Dockable", ".ctor")]
        public static void Dockable_Ctor(PackageContents_Dockable self) {
            PackageContents_InventoryItemWithQuantity<DockableActorType>.__f_m_quantity(self) = -1;
        }

        [Restores(P + "PackageContents_Dockable", "GetInventory")]
        public static GameData_Inventory<DockableActorType> Dockable_GetInventory(PackageContents_Dockable self) {
            GameData.TryGetData(out GameData_Dockable_Inventory inventory);
            return inventory;
        }

        [Restores(P + "PackageContents_Dockable", "GetSpriteInternal")]
        public static AssetReferenceSprite Dockable_GetSpriteInternal(PackageContents_Dockable self) => IconModule.GetIcon(Item(self));

        [Restores(P + "PackageContents_Dockable", "GetNameInternal")]
        public static LocalizedString Dockable_GetNameInternal(PackageContents_Dockable self) => Item(self).m_displayName;

        [Restores(P + "PackageContents_Dockable", "GetDescriptionInternal")]
        public static LocalizedString Dockable_GetDescriptionInternal(PackageContents_Dockable self) => Item(self).m_displayDescription;

        [Restores(P + "PackageContents_Dockable", "GetUnseenRebuyQuantity")]
        public static int Dockable_GetUnseenRebuyQuantity(PackageContents_Dockable self, int a_playerId, TechTreeRebuySO.Instance a_techTreeRebuy) =>
            UnseenRebuyQuantity(Item(self), a_playerId, a_techTreeRebuy);

        // ---- PackageContents_Terrain ----

        static TerrainType Item(PackageContents_Terrain self) =>
            PackageContents_InventoryItemWithQuantity<TerrainType>.__f_m_item(self);

        [Restores(P + "PackageContents_Terrain", ".ctor")]
        public static void Terrain_Ctor(PackageContents_Terrain self) {
            PackageContents_InventoryItemWithQuantity<TerrainType>.__f_m_quantity(self) = -1;
        }

        [Restores(P + "PackageContents_Terrain", "GetInventory")]
        public static GameData_Inventory<TerrainType> Terrain_GetInventory(PackageContents_Terrain self) {
            GameData.TryGetData(out GameData_Inventory_Terrain inventory);
            return inventory;
        }

        [Restores(P + "PackageContents_Terrain", "GetSpriteInternal")]
        public static AssetReferenceSprite Terrain_GetSpriteInternal(PackageContents_Terrain self) => Item(self).UISprite;

        [Restores(P + "PackageContents_Terrain", "GetNameInternal")]
        public static LocalizedString Terrain_GetNameInternal(PackageContents_Terrain self) => Item(self).DisplayName;

        [Restores(P + "PackageContents_Terrain", "GetDescriptionInternal")]
        public static LocalizedString Terrain_GetDescriptionInternal(PackageContents_Terrain self) => Item(self).DisplayDescription;

        // ---- PackageContents_Seeds ----

        static SeedType Item(PackageContents_Seeds self) =>
            PackageContents_InventoryItemWithQuantity<SeedType>.__f_m_item(self);

        [Restores(P + "PackageContents_Seeds", ".ctor")]
        public static void Seeds_Ctor(PackageContents_Seeds self) {
            PackageContents_InventoryItemWithQuantity<SeedType>.__f_m_quantity(self) = -1;
        }

        [Restores(P + "PackageContents_Seeds", "GetInventory")]
        public static GameData_Inventory<SeedType> Seeds_GetInventory(PackageContents_Seeds self) {
            GameData.TryGetData(out GameData_Inventory_SeedType inventory);
            return inventory;
        }

        [Restores(P + "PackageContents_Seeds", "GetSpriteInternal")]
        public static AssetReferenceSprite Seeds_GetSpriteInternal(PackageContents_Seeds self) => Item(self).m_icon;

        [Restores(P + "PackageContents_Seeds", "GetNameInternal")]
        public static LocalizedString Seeds_GetNameInternal(PackageContents_Seeds self) {
            LocalizedString name = new LocalizedString("UI/TechTree/Package/Seeds");
            name.AddParameter("VALUE", Item(self).m_displayName);
            return name;
        }

        [Restores(P + "PackageContents_Seeds", "GetDescriptionInternal")]
        public static LocalizedString Seeds_GetDescriptionInternal(PackageContents_Seeds self) =>
            new LocalizedString("Data/Actors/Items/FarmPlotItem/DisplayDescription");

        // ---- PackageContents_Prop ----

        static PropActorType Item(PackageContents_Prop self) =>
            PackageContents_InventoryItemWithQuantity<PropActorType>.__f_m_item(self);

        [Restores(P + "PackageContents_Prop", ".ctor")]
        public static void Prop_Ctor(PackageContents_Prop self) {
            PackageContents_InventoryItemWithQuantity<PropActorType>.__f_m_quantity(self) = -1;
        }

        [Restores(P + "PackageContents_Prop", "get_SortOrder")]
        public static int Prop_get_SortOrder(PackageContents_Prop self) {
            PropActorType item = Item(self);
            if (item is BuildingFitoutActorType) return 20;
            return item is ZonedPropActorType ? 30 : 40;
        }

        [Restores(P + "PackageContents_Prop", "GetInventory")]
        public static GameData_Inventory<PropActorType> Prop_GetInventory(PackageContents_Prop self) {
            GameData.TryGetData(out GameData_Inventory_Props inventory);
            return inventory;
        }

        [Restores(P + "PackageContents_Prop", "GetSpriteInternal")]
        public static AssetReferenceSprite Prop_GetSpriteInternal(PackageContents_Prop self) => IconModule.GetIcon(Item(self));

        [Restores(P + "PackageContents_Prop", "GetNameInternal")]
        public static LocalizedString Prop_GetNameInternal(PackageContents_Prop self) => Item(self).m_displayName;

        [Restores(P + "PackageContents_Prop", "GetDescriptionInternal")]
        public static LocalizedString Prop_GetDescriptionInternal(PackageContents_Prop self) => Item(self).m_displayDescription;

        [Restores(P + "PackageContents_Prop", "get_Tag")]
        public static LocalizedString Prop_get_Tag(PackageContents_Prop self) => Item(self).DisplayTag;

        [Restores(P + "PackageContents_Prop", "GetUnseenRebuyQuantity")]
        public static int Prop_GetUnseenRebuyQuantity(PackageContents_Prop self, int a_playerId, TechTreeRebuySO.Instance a_techTreeRebuy) =>
            UnseenRebuyQuantity(Item(self), a_playerId, a_techTreeRebuy);

        [Restores(P + "PackageContents_Prop", "GetConstructionRequirements")]
        public static void Prop_GetConstructionRequirements(PackageContents_Prop self, ref HashSet<ActorType> a_ingredients) {
            if (Item(self) is BuildingFitoutActorType fitout) {
                BuildingShellActorType shell = fitout.FindShellForFitout();
                if (shell != null) a_ingredients.Add(shell);
            }
            Recipe.Ingredient[] cost = Item(self).ConstructionCost;
            for (int i = 0; i < cost.Length; i++) {
                ItemActorType ingredient = cost[i].Item;
                if (ingredient != null) a_ingredients.Add(ingredient);
            }
        }

        [Restores(P + "PackageContents_Prop", "GetUsageRequirements")]
        public static void Prop_GetUsageRequirements(PackageContents_Prop self, ref HashSet<ActorType> a_ingredients) {
            RecipeInventoryModule module = Item(self).GetModule<RecipeInventoryModule>();
            if (ReferenceEquals(module, null)) return;
            if (module.ValidRecipes == null) return;
            Recipe[] recipes = module.ValidRecipes.m_collection;
            for (int i = 0; i < recipes.Length; i++) {
                Recipe.Ingredient[] inputs = recipes[i].m_inputs;
                for (int j = 0; j < inputs.Length; j++)
                    a_ingredients.Add(inputs[j].Item);
            }
        }

        // ---- PackageContents_Recipe ----

        static Recipe Item(PackageContents_Recipe self) => PackageContents_InventoryItem<Recipe>.__f_m_item(self);

        [Restores(P + "PackageContents_Recipe", ".ctor")]
        public static void Recipe_Ctor(PackageContents_Recipe self) { }

        [Restores(P + "PackageContents_Recipe", "GetInventory")]
        public static GameData_Inventory<Recipe> Recipe_GetInventory(PackageContents_Recipe self) {
            GameData.TryGetData(out GameData_Inventory_Recipes inventory);
            return inventory;
        }

        [Restores(P + "PackageContents_Recipe", "GetSpriteInternal")]
        public static AssetReferenceSprite Recipe_GetSpriteInternal(PackageContents_Recipe self) {
            IconModule icon = Item(self).m_output.GetModule<IconModule>();
            return ReferenceEquals(icon, null) ? null : icon.m_iconSprite;
        }

        [Restores(P + "PackageContents_Recipe", "GetNameInternal")]
        public static LocalizedString Recipe_GetNameInternal(PackageContents_Recipe self) => Item(self).m_displayName;

        [Restores(P + "PackageContents_Recipe", "GetDescriptionInternal")]
        public static LocalizedString Recipe_GetDescriptionInternal(PackageContents_Recipe self) {
            if (SingletonManager<RuntimeDataManager>.Instance != null
                && SingletonManager<RuntimeDataManager>.Instance.TryGetData(out RecipeCacheRuntimeData cache)
                && Item(self).m_output is ItemActorType output
                && RecipeCacheRuntimeData.__f_m_recipeLocation(cache).TryGetValue(Item(self), out PropActorType location)) {
                LocalizedString description = location is BuildingFitoutActorType
                    ? new LocalizedString("Content/Recipes/Recipe_Sell/DisplayDescription")
                    : new LocalizedString("Content/Recipes/Recipe_Craft/DisplayDescription");
                description.SetParameter("TIER", output.Tier + 1);
                description.SetParameter("LOCATION", location.m_displayName);
                return description;
            }
            return LocalizedString.Empty;
        }

        [Restores(P + "PackageContents_Recipe", "PostApplyInternal")]
        public static void Recipe_PostApplyInternal(PackageContents_Recipe self, bool a_silent) {
            if (Item(self).m_output is ClothingItemActorType)
                GameData_Inventory_Recipes.DiscoverAssociatedInputs(-1, Item(self), a_silent, true);
        }

        // ---- PackageContents_GameFlag (not used by the shipped tech tree data) ----

        [Restores(P + "PackageContents_GameFlag", ".ctor")]
        public static void GameFlag_Ctor(PackageContents_GameFlag self) {
            self.Enable = true;
        }

        [Restores(P + "PackageContents_GameFlag", "GetDebugDescription")]
        public static string GameFlag_GetDebugDescription(PackageContents_GameFlag self) =>
            (self.Enable ? "Enable" : "Disable") + " " + self.GameFlag.Name;

        [Restores(P + "PackageContents_GameFlag", "Apply")]
        public static void GameFlag_Apply(PackageContents_GameFlag self, int a_purchaseCount, bool a_silent) {
            SingletonManager<StoryManager>.Instance.SetFlag(self.GameFlag, self.Enable);
        }

        [Restores(P + "PackageContents_GameFlag", "GetSpriteInternal")]
        public static AssetReferenceSprite GameFlag_GetSpriteInternal(PackageContents_GameFlag self) => null;

        [Restores(P + "PackageContents_GameFlag", "TryGetCategory")]
        public static bool GameFlag_TryGetCategory(PackageContents_GameFlag self, out PackageCategory a_category) {
            a_category = PackageContents_GameFlag.__f_m_category(self);
            return a_category != null;
        }

        // Native shares its body with PackageContents.get_Description.
        [Restores(P + "PackageContents_GameFlag", "GetNameInternal")]
        public static LocalizedString GameFlag_GetNameInternal(PackageContents_GameFlag self) => self.Description;

        [Restores(P + "PackageContents_GameFlag", "GetDescriptionInternal")]
        public static LocalizedString GameFlag_GetDescriptionInternal(PackageContents_GameFlag self) => LocalizedString.Empty;

        // ---- PackageContents_PhoneApp ----

        [Restores(P + "PackageContents_PhoneApp", ".ctor")]
        public static void PhoneApp_Ctor(PackageContents_PhoneApp self) { }

        [Restores(P + "PackageContents_PhoneApp", "get_SortOrder")]
        public static int PhoneApp_get_SortOrder(PackageContents_PhoneApp self) => 0;

        [Restores(P + "PackageContents_PhoneApp", "GetDebugDescription")]
        public static string PhoneApp_GetDebugDescription(PackageContents_PhoneApp self) =>
            self.PhoneApp != null ? "Add: " + self.PhoneApp.name : "";

        [Restores(P + "PackageContents_PhoneApp", "Apply")]
        public static void PhoneApp_Apply(PackageContents_PhoneApp self, int a_purchaseCount, bool a_silent) {
            if (GameData.TryGetData(out GameData_Inventory_Apps apps))
                apps.AddEntry(-1, self.PhoneApp, a_silent);
        }

        [Restores(P + "PackageContents_PhoneApp", "GetSpriteInternal")]
        public static AssetReferenceSprite PhoneApp_GetSpriteInternal(PackageContents_PhoneApp self) => null;

        [Restores(P + "PackageContents_PhoneApp", "GetNameInternal")]
        public static LocalizedString PhoneApp_GetNameInternal(PackageContents_PhoneApp self) => self.PhoneApp.AppName;

        [Restores(P + "PackageContents_PhoneApp", "GetDescriptionInternal")]
        public static LocalizedString PhoneApp_GetDescriptionInternal(PackageContents_PhoneApp self) => LocalizedString.Empty;

        // ---- PackageContents_Slots ----

        [Restores(P + "PackageContents_Slots", ".ctor")]
        public static void Slots_Ctor(PackageContents_Slots self) { }

        [Restores(P + "PackageContents_Slots", "GetDebugDescription")]
        public static string Slots_GetDebugDescription(PackageContents_Slots self) {
            if (self.Prop != null && self.SlotType != null)
                return "Add 1 " + self.SlotType.name + " on " + self.Prop.name;
            return "";
        }

        [Restores(P + "PackageContents_Slots", "Apply")]
        public static void Slots_Apply(PackageContents_Slots self, int a_purchaseCount, bool a_silent) {
            if (!GameData.TryGetData(out GameData_SlotUnlocks unlocks))
                throw new Exception("Unable to find slot unlocks");
            unlocks.AddUnlock(self);
        }

        [Restores(P + "PackageContents_Slots", "GetSpriteInternal")]
        public static AssetReferenceSprite Slots_GetSpriteInternal(PackageContents_Slots self) => IconModule.GetIcon(self.Prop);

        [Restores(P + "PackageContents_Slots", "GetNameInternal")]
        public static LocalizedString Slots_GetNameInternal(PackageContents_Slots self) => self.Prop.m_displayName;

        [Restores(P + "PackageContents_Slots", "GetDescriptionInternal")]
        public static LocalizedString Slots_GetDescriptionInternal(PackageContents_Slots self) => LocalizedString.Empty;

        // ---- PackageContents_Runtime ----

        [Restores(P + "PackageContents_Runtime", ".ctor")]
        public static void Runtime_Ctor(PackageContents_Runtime self, LocalizedString a_name, LocalizedString a_description,
            AssetReferenceSprite a_sprite) {
            PackageContents_Runtime.__f_m_name(self) = a_name;
            PackageContents_Runtime.__f_m_description(self) = a_description;
            PackageContents_Runtime.__f_m_sprite(self) = a_sprite;
        }

        [Restores(P + "PackageContents_Runtime", "get_SortOrder")]
        public static int Runtime_get_SortOrder(PackageContents_Runtime self) => 0;

        [Restores(P + "PackageContents_Runtime", "Apply")]
        public static void Runtime_Apply(PackageContents_Runtime self, int a_purchaseCount, bool a_silent) { }

        // ---- PackageContents_ResearchStreamUnlock (not used by the shipped tech tree data) ----

        [Restores(P + "PackageContents_ResearchStreamUnlock", ".ctor")]
        public static void Research_Ctor(PackageContents_ResearchStreamUnlock self) { }

        [Restores(P + "PackageContents_ResearchStreamUnlock", "get_SortOrder")]
        public static int Research_get_SortOrder(PackageContents_ResearchStreamUnlock self) => 0;

        [Restores(P + "PackageContents_ResearchStreamUnlock", "Apply")]
        public static void Research_Apply(PackageContents_ResearchStreamUnlock self, int a_purchaseCount, bool a_silent) {
            ResearchTreeSO.Instance tree = GameData.ResearchTree;
            if (tree == null) return;
            ResearchStreamRef[] streams = PackageContents_ResearchStreamUnlock.__f_m_streams(self);
            for (int i = 0; i < streams.Length; i++) {
                ResearchStreamRef stream = streams[i];
                if (stream.Tree == tree.Source) tree.UnlockStream(stream.Stream);
            }
        }

        [Restores(P + "PackageContents_ResearchStreamUnlock", "GetSpriteInternal")]
        public static AssetReferenceSprite Research_GetSpriteInternal(PackageContents_ResearchStreamUnlock self) => null;

        // Native shares its body with PackageContents.get_Name, which calls GetNameInternal again (it recurses without
        // end in the shipped game too; no package uses this contents type).
        [Restores(P + "PackageContents_ResearchStreamUnlock", "GetNameInternal")]
        public static LocalizedString Research_GetNameInternal(PackageContents_ResearchStreamUnlock self) => self.Name;

        [Restores(P + "PackageContents_ResearchStreamUnlock", "GetDescriptionInternal")]
        public static LocalizedString Research_GetDescriptionInternal(PackageContents_ResearchStreamUnlock self) => LocalizedString.Empty;

        // ---- PackageContents_Group ----

        [Restores(P + "PackageContents_Group", ".ctor")]
        public static void Group_Ctor(PackageContents_Group self) { }

        [Restores(P + "PackageContents_Group", "Apply")]
        public static void Group_Apply(PackageContents_Group self, int a_purchaseCount, bool a_silent) {
            foreach (PackageContents contents in PackageContents_Group.__f_m_contentsList(self)) {
                if (contents == null) continue;
                contents.Apply(0, a_silent);
            }
        }

        [Restores(P + "PackageContents_Group", "GetUnseenRebuyQuantity")]
        public static int Group_GetUnseenRebuyQuantity(PackageContents_Group self, int a_playerId, TechTreeRebuySO.Instance a_techTreeRebuy) {
            int total = 0;
            List<PackageContents> list = PackageContents_Group.__f_m_contentsList(self);
            if (list == null) return total;
            foreach (PackageContents contents in list)
                total += contents.GetUnseenRebuyQuantity(a_playerId, a_techTreeRebuy);
            return total;
        }

        [Restores(P + "PackageContents_Group", "GetSpriteInternal")]
        public static AssetReferenceSprite Group_GetSpriteInternal(PackageContents_Group self) => null;

        [Restores(P + "PackageContents_Group", "GetNameInternal")]
        public static LocalizedString Group_GetNameInternal(PackageContents_Group self) => LocalizedString.Empty;

        [Restores(P + "PackageContents_Group", "GetDescriptionInternal")]
        public static LocalizedString Group_GetDescriptionInternal(PackageContents_Group self) => LocalizedString.Empty;

        [Restores(P + "PackageContents_Group", "GetConstructionRequirements")]
        public static void Group_GetConstructionRequirements(PackageContents_Group self, ref HashSet<ActorType> a_ingredients) {
            foreach (PackageContents contents in PackageContents_Group.__f_m_contentsList(self))
                if (contents is IPackageRequirements requirements) requirements.GetConstructionRequirements(ref a_ingredients);
        }

        [Restores(P + "PackageContents_Group", "GetUsageRequirements")]
        public static void Group_GetUsageRequirements(PackageContents_Group self, ref HashSet<ActorType> a_ingredients) {
            foreach (PackageContents contents in PackageContents_Group.__f_m_contentsList(self))
                if (contents is IPackageRequirements requirements) requirements.GetUsageRequirements(ref a_ingredients);
        }

        // ---- PackageContents_CycleGroup: each purchase applies the next entry, the last one repeats ----

        [Restores(P + "PackageContents_CycleGroup", ".ctor")]
        public static void CycleGroup_Ctor(PackageContents_CycleGroup self) { }

        [Restores(P + "PackageContents_CycleGroup", "Apply")]
        public static void CycleGroup_Apply(PackageContents_CycleGroup self, int a_purchaseCount, bool a_silent) {
            List<PackageContents> list = PackageContents_CycleGroup.__f_m_contentsList(self);
            PackageContents contents = list[Mathf.Clamp(a_purchaseCount, 0, list.Count - 1)];
            if (contents == null) return;
            contents.Apply(0, a_silent);
        }

        [Restores(P + "PackageContents_CycleGroup", "GetSpriteInternal")]
        public static AssetReferenceSprite CycleGroup_GetSpriteInternal(PackageContents_CycleGroup self) {
            List<PackageContents> list = PackageContents_CycleGroup.__f_m_contentsList(self);
            if (list.Count == 0) return null;
            foreach (PackageContents contents in list) {
                if (contents == null) continue;
                AssetReferenceSprite sprite = contents.Sprite;
                if (sprite != null) return sprite;
            }
            return null;
        }

        [Restores(P + "PackageContents_CycleGroup", "GetDescriptionInternal")]
        public static LocalizedString CycleGroup_GetDescriptionInternal(PackageContents_CycleGroup self) {
            List<PackageContents> list = PackageContents_CycleGroup.__f_m_contentsList(self);
            if (list.Count != 0) {
                foreach (PackageContents contents in list)
                    if (contents != null) return contents.Description;
            }
            return LocalizedString.Empty;
        }

        [Restores(P + "PackageContents_CycleGroup", "GetNameInternal")]
        public static LocalizedString CycleGroup_GetNameInternal(PackageContents_CycleGroup self) {
            List<PackageContents> list = PackageContents_CycleGroup.__f_m_contentsList(self);
            if (list.Count != 0) {
                foreach (PackageContents contents in list)
                    if (contents != null) return contents.Name;
            }
            return LocalizedString.Empty;
        }

        [Restores(P + "PackageContents_CycleGroup", "GetConstructionRequirements")]
        public static void CycleGroup_GetConstructionRequirements(PackageContents_CycleGroup self, ref HashSet<ActorType> a_ingredients) {
            foreach (PackageContents contents in PackageContents_CycleGroup.__f_m_contentsList(self))
                if (contents is IPackageRequirements requirements) requirements.GetConstructionRequirements(ref a_ingredients);
        }

        [Restores(P + "PackageContents_CycleGroup", "GetUsageRequirements")]
        public static void CycleGroup_GetUsageRequirements(PackageContents_CycleGroup self, ref HashSet<ActorType> a_ingredients) {
            foreach (PackageContents contents in PackageContents_CycleGroup.__f_m_contentsList(self))
                if (contents is IPackageRequirements requirements) requirements.GetUsageRequirements(ref a_ingredients);
        }

        // ---- small data types ----

        [Restores("Core.TechTree.PackageCategory", ".ctor")]
        public static void PackageCategory_Ctor(PackageCategory self) { }

        [Restores("Core.TechTree.TechTreePackageRef", ".ctor")]
        public static void PackageRef_Ctor(TechTreePackageRef self) { }
    }
}
