using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Common;
using Core.GameData;
using Core.GameData.Data;
using Core.InputOutput;
using Core.Localization;
using Core.Managers;
using Core.Produce;
using Core.Recipes;
using Core.Seeds;
using Core.Tools.Extensions;
using Core.UI.Menus.Manage;
using Core.UI.Visuals;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // Info panels of the Manage menu (ISIL Core/UI/Menus/Manage/UIV_ManageInfo*.txt, Core/UI/Visuals/UIV_AssetBind`1.txt):
    // - UIV_ManageInfo: name + paginated recipe rows for a building fitout (planter items deactivate it).
    // - UIV_ManageInfo_Storage: row per item a seed / fitout / recipe produces or consumes, with the stored quantity.
    // - UIV_ManageInfo_StorageItem: one such row; UIV_AssetBind`1 is its bind base class.
    public static class RestoredManageInfoPanels {
        const string MI = "Core.UI.Menus.Manage.UIV_ManageInfo";
        const string MS = "Core.UI.Menus.Manage.UIV_ManageInfo_Storage";
        const string AB = "Core.UI.Visuals.UIV_AssetBind`1";

        // ---------------- UIV_ManageInfo ----------------
        // Fields: 0x78 m_label, 0x80 m_subLabel, 0x88 m_gridContainer, 0x90 m_elementPrefab, 0x98 m_paginated,
        // 0x9C m_pageSize, 0xA0 m_pageContainer, 0xA8 m_pips, 0xB0 m_leftPrompt, 0xB8 m_rightPrompt, 0xC0 m_itemTarget,
        // 0xC8 m_currentPage, 0xCC m_totalPages, 0xD0 m_pipsSet, 0xD8 m_itemList.

        [Restores(MI, ".ctor")]
        public static void Info_Ctor(UIV_ManageInfo self) => self.m_itemList = new List<UIV_ActorTypeRow>();

        [Restores(MI, "CreateInternal")]
        public static void Info_CreateInternal(UIV_ManageInfo self) {
            self.__base_CreateInternal();
            self.m_pageContainer.SetActive(self.m_paginated);
        }

        [Restores(MI, "RegisterEventsInternal")]
        public static void Info_RegisterEventsInternal(UIV_ManageInfo self) {
            if (!self.m_paginated) return;
            self.m_leftPrompt.OnSubmitted.AddListener(new Action(self.EVENT_OnLeft));
            self.m_rightPrompt.OnSubmitted.AddListener(new Action(self.EVENT_OnRight));
        }

        [Restores(MI, "DeregisterEventsInternal")]
        public static void Info_DeregisterEventsInternal(UIV_ManageInfo self) {
            if (!self.m_paginated) return;
            self.m_leftPrompt.OnSubmitted.RemoveListener(new Action(self.EVENT_OnLeft));
            self.m_rightPrompt.OnSubmitted.RemoveListener(new Action(self.EVENT_OnRight));
        }

        [Restores(MI, "SetTarget")]
        public static bool Info_SetTarget(UIV_ManageInfo self, IManageItem a_item) {
            self.m_itemTarget = a_item;
            self.m_pipsSet = false;
            self.m_currentPage = 0;
            self.ClearPage();
            return self.Refresh();
        }

        [Restores(MI, "Clear")]
        public static void Info_Clear(UIV_ManageInfo self) {
            self.m_pipsSet = false;
            self.m_currentPage = 0;
            self.ClearPage();
        }

        [Restores(MI, "ClearPage")]
        public static void Info_ClearPage(UIV_ManageInfo self) =>
            self.m_parent.ReturnAllChildren(self.m_elementPrefab, ref self.m_itemList);

        // Only fitout items are displayed; anything else (planter seeds included) deactivates the panel and returns false.
        [Restores(MI, "Refresh")]
        public static bool Info_Refresh(UIV_ManageInfo self) {
            self.ClearPage();
            self.m_label.Set(self.m_itemTarget.DisplayName);
            self.m_subLabel.Clear();
            if (!(self.m_itemTarget is FitoutModule.Component.DisplayItem fitout)) {
                self.Deactivate(true);
                return false;
            }
            self.DisplayFitout(fitout.Item);

            int page = self.m_currentPage;
            if (page < 0) page = 0;
            else if (page > self.m_totalPages - 1) page = self.m_totalPages - 1;
            self.m_currentPage = page;
            if (!self.m_pipsSet) {
                self.m_pips.Set(self.m_totalPages, self.m_currentPage, null);
                self.m_pipsSet = true;
            }
            if (!self.m_paginated) {
                self.m_pageContainer.SetActive(false);
                return true;
            }
            self.m_pips.SetIndex(self.m_currentPage);
            self.m_pageContainer.SetActive(self.m_totalPages > 1);
            self.RefreshButtons();
            return true;
        }

        [Restores(MI, "RefreshButtons")]
        public static void Info_RefreshButtons(UIV_ManageInfo self) {
            self.m_rightPrompt.gameObject.SetActive(self.m_currentPage + 1 < self.m_totalPages);
            self.m_leftPrompt.gameObject.SetActive(self.m_currentPage > 0);
        }

        // Subtitle "UI/ManageMenu/SomeFitouts" with the number of placed fitouts of this type; one row per valid recipe
        // of its RecipeInventoryModule on the current page (rows are marked discovered or not).
        [Restores(MI, "DisplayFitout")]
        public static void Info_DisplayFitout(UIV_ManageInfo self, BuildingFitoutActorType a_fitout) {
            if (a_fitout == null) return;
            int count = SingletonManager<ActorManager>.Instance.GetNumberOfActors(a_fitout);
            LocalizedString sub = new LocalizedString("UI/ManageMenu/SomeFitouts");
            sub.SetParameter("VALUE", LocalizationUtils.FormatNumber(count));
            self.m_subLabel.Set(sub);

            SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Recipes recipesData);
            RecipeInventoryModule module = a_fitout.GetModule<RecipeInventoryModule>();
            if (module == null) {
                self.m_totalPages = 1;
                self.m_currentPage = 0;
                return;
            }
            Recipe[] recipes = module.ValidRecipes.m_collection;
            int length = recipes.Length;
            self.m_totalPages = self.m_paginated ? Mathf.CeilToInt(length / (float)self.m_pageSize) : 1;
            int start = self.m_paginated ? self.m_currentPage * self.m_pageSize : 0;
            int end = self.m_paginated ? (self.m_currentPage + 1) * self.m_pageSize : length;
            for (int i = 0; i < recipes.Length; i++) {
                if (i < start || i >= end) continue;
                Recipe recipe = recipes[i];
                UIV_ActorTypeRow row = self.m_parent.CreatePooledChild(self.m_elementPrefab, self.m_gridContainer);
                row.Bind(recipe);
                row.SetIsDiscovered(recipesData != null && recipesData.IsDiscovered(recipe.GUID));
                self.m_itemList.Add(row);
            }
        }

        [Restores(MI, "EVENT_OnRight")]
        public static void Info_EVENT_OnRight(UIV_ManageInfo self) {
            if (!self.m_paginated || self.m_totalPages <= 1 || self.m_currentPage + 1 >= self.m_totalPages) return;
            self.m_currentPage++;
            self.Refresh();
        }

        [Restores(MI, "EVENT_OnLeft")]
        public static void Info_EVENT_OnLeft(UIV_ManageInfo self) {
            if (!self.m_paginated || self.m_totalPages <= 1 || self.m_currentPage <= 0) return;
            self.m_currentPage--;
            self.Refresh();
        }

        [Restores(MI, "DisplayNPC")]
        public static void Info_DisplayNPC(UIV_ManageInfo self, Actor a_actor) {
            ActorComponent comp = ActorComponent.Components.Get(a_actor.Id);
            self.m_label.Set(comp.DisplayName);
            self.m_subLabel.Clear();
        }

        [Restores(MI, "DisplayPlanter")]
        public static void Info_DisplayPlanter(UIV_ManageInfo self, SeedType a_seed) {
            if (a_seed == null) return;
            self.m_label.Set(a_seed.m_displayName);
            self.m_subLabel.Clear();
        }

        // ---------------- UIV_ManageInfo_Storage ----------------
        // Fields: 0x78 m_rowPrefab, 0x80 m_container, 0x88 m_visuals.

        [Restores(MS, ".ctor")]
        public static void Storage_Ctor(UIV_ManageInfo_Storage self) => self.m_visuals = new List<UIV_ManageInfo_StorageItem>();

        [Restores(MS, "Clear")]
        public static void Storage_Clear(UIV_ManageInfo_Storage self) =>
            self.m_parent.ReturnAllChildren(self.m_rowPrefab, ref self.m_visuals);

        [Restores(MS, "SetTarget")]
        public static void Storage_SetTarget(UIV_ManageInfo_Storage self, IManageItem a_item) {
            if (a_item is FitoutModule.Component.DisplayItem fitout) self.Set((ActorType)fitout.Item);
            else if (a_item is PlanterModule.Component.DisplayItem planter) self.Set(planter.Item);
            else self.Deactivate(false);
        }

        // Every item the seed can grow into (ProduceBase interface slot 18 = GetAllPotentialOutputs, agent 1).
        [Restores(MS, "Set")]
        public static void Storage_SetSeed(UIV_ManageInfo_Storage self, SeedType a_seedType) {
            var produces = new List<IProduce>();
            if (a_seedType != null && a_seedType.m_produce != null)
                a_seedType.m_produce.GetAllPotentialOutputs(1, ref produces);
            var items = new List<ItemActorType>();
            foreach (IProduce produce in produces)
                if (produce is ItemActorType item && item != null) items.AddUnique(item);
            self.Set(items);
        }

        // Every input of the fitout's discovered valid recipes.
        [Restores(MS, "Set")]
        public static void Storage_SetFitout(UIV_ManageInfo_Storage self, ActorType a_fitout) {
            RecipeInventoryModule module = a_fitout != null ? a_fitout.GetModule<RecipeInventoryModule>() : null;
            if (module == null) {
                self.Deactivate(false);
                return;
            }
            var items = new List<ItemActorType>();
            bool hasData = SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Recipes recipesData);
            foreach (Recipe recipe in module.ValidRecipes.m_collection) {
                if (hasData && !recipesData.IsDiscovered(recipe.GUID)) continue;
                foreach (Recipe.Ingredient input in recipe.m_inputs) items.AddUnique(input.Item);
            }
            self.Set(items);
        }

        // Inputs of one recipe; hidden while the recipe is undiscovered.
        [Restores(MS, "Set")]
        public static void Storage_SetRecipe(UIV_ManageInfo_Storage self, Recipe a_recipe) {
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Recipes recipesData)
                && !recipesData.IsDiscovered(a_recipe.GUID)) {
                self.Deactivate(false);
                return;
            }
            var items = new List<ItemActorType>();
            foreach (Recipe.Ingredient input in a_recipe.m_inputs) items.AddUnique(input.Item);
            self.Set(items);
        }

        // Native sorts with the cached <>c.<Set>b__8_0 lambda: ordinal compare of the thread-safe names.
        static readonly Comparison<ItemActorType> s_byName =
            (a, b) => string.CompareOrdinal(a.m_threadSafeName, b.m_threadSafeName);

        [Restores(MS, "Set")]
        public static void Storage_SetItems(UIV_ManageInfo_Storage self, List<ItemActorType> a_items) {
            a_items.Sort(s_byName);
            self.Clear();
            foreach (ItemActorType item in a_items) {
                UIV_ManageInfo_StorageItem row = self.m_parent.CreatePooledChild(self.m_rowPrefab, self.m_container);
                row.Bind(item);
                self.m_visuals.Add(row);
            }
            if (self.m_visuals.Count > 0) self.Activate(false);
            else self.Deactivate(false);
        }

        // ---------------- UIV_ManageInfo_StorageItem ----------------
        // Fields: 0x78 BindTarget, 0x80 m_tint, 0x88 m_icon, 0x90 m_label, 0x98 m_positiveBGColour, 0xA0 m_negativeBGColour.
        // Quantity = what the worker storages hold (StorageInfoData.GetQuantities, clamped to 0..99); the tint uses the
        // negative colour when there is none.
        [Restores("Core.UI.Menus.Manage.UIV_ManageInfo_StorageItem", "AddBinds")]
        public static void StorageItem_AddBinds(UIV_ManageInfo_StorageItem self) {
            ItemActorType item = self.BindTarget;
            self.m_icon.Load(IconModule.GetIcon(item));
            StorageInfoData storage = InputOutputSO.Instance.__f_m_storageData(SingletonManager<GameDataManager>.Instance.m_inputOutput);
            int quantity = storage.GetQuantities(item, storage.WorkerStorage, out int _);
            quantity = Mathf.Clamp(quantity, 0, 99);
            self.m_label.text = LocalizationUtils.FormatNumber(quantity);
            var colour = quantity == 0 ? self.m_negativeBGColour : self.m_positiveBGColour;
            self.m_tint.color = colour.GetOrElse(Color.white);
        }

        [Restores("Core.UI.Menus.Manage.UIV_ManageInfo_StorageItem", "RemoveBinds")]
        public static void StorageItem_RemoveBinds(UIV_ManageInfo_StorageItem self) { }

        // ---------------- UIV_AssetBind`1 ----------------
        // vtable: 50 AddBinds, 51 RemoveBinds, 52 BindsChanged.
        [Restores(AB, "Bind")]
        public static void AssetBind_Bind<T>(UIV_AssetBind<T> self, T a_target) where T : ScriptableObjectWithGUID {
            if (self.BindTarget == a_target) return;
            if (self.BindTarget != null) self.RemoveBinds();
            self.BindTarget = a_target;
            if (self.BindTarget != null) {
                self.AddBinds();
                self.BindsChanged();
            }
        }

        [Restores(AB, "Clear")]
        public static void AssetBind_Clear<T>(UIV_AssetBind<T> self) where T : ScriptableObjectWithGUID => self.Bind(null);

        // Native does not call the UIVisualBase implementation here; it only unbinds.
        [Restores(AB, "OnDeactivateInternal")]
        public static void AssetBind_OnDeactivateInternal<T>(UIV_AssetBind<T> self, bool a_saveDesiredState) where T : ScriptableObjectWithGUID =>
            self.Bind(null);

        // ---------------- ActorManager ----------------
        [Restores("Core.Actors.ActorManager", "GetNumberOfActors")]
        public static int GetNumberOfActors(ActorManager self, ActorType a_type) =>
            self.m_actorsByType != null && self.m_actorsByType.TryGetValue(a_type, out HashSet<int> ids) ? ids.Count : 0;
    }
}
