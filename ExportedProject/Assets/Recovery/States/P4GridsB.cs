using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Common;
using Core.GameData;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Networking;
using Core.Recipes;
using Core.UI.Menus.WhatsNew;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Pass par4, area "grids": Core.Level.WorldData.
    public static class P4GridsB
    {
        const string WD = "Core.Level.WorldData";

        [Restores(WD, "TryGetOverrideTownieStory")]
        public static bool TryGetOverrideTownieStory(WorldData self, out Core.Story.Story a_story) {
            a_story = self.m_overrideTownieStory;
            return a_story != null;
        }

        [Restores(WD, "TryGetWhatsNew")]
        public static bool TryGetWhatsNew(WorldData self, out WhatsNewSO a_whatsNewSO, bool a_ignoreCustomisationCheck) {
            a_whatsNewSO = null;
            if (self.WhatsNew == null) return false;
            bool wasNewGame = SingletonManager<GameDataManager>.Instance.WasNewGame;
            if (!a_ignoreCustomisationCheck) {
                if (SingletonManager<GridManager>.Instance.m_activeGrids.TryGetValue(ELocalPlayerId.Primary, out GridManager.Grid grid)) {
                    int levelIndex = Grid2D.__f_m_level(grid).LevelIndex;
                    if (levelIndex == SingletonManager<GridManager>.Instance.Customisation.LevelIndex) return false;
                }
            }
            WhatsNewSO[] whatsNew = self.WhatsNew;
            for (int i = 0; i < whatsNew.Length; i++) {
                WhatsNewSO so = whatsNew[i];
                bool isClient = NetworkState.IsOnlineCoopClient;
                if (so.ShouldDisplay(wasNewGame, isClient)) { // approx: inlined WhatsNewSO.ShouldDisplay (same statements)
                    a_whatsNewSO = so;
                    return true;
                }
            }
            return false;
        }

        [Restores(WD, "CanPlacePropsAnywhere")]
        public static bool CanPlacePropsAnywhere(WorldData self, LevelData a_data) {
            if (a_data == null) return false;
            if (a_data.CanPlacePropsAnywhere) return true;
            return SingletonManager<GameDataManager>.Instance.IsStartingLevel(a_data);
        }

        // Leaf outside all areas (not in any todo list), needed by WorldData.CanPlacePropsAnywhere above.
        [Restores("Core.GameData.GameDataManager", "IsStartingLevel")]
        public static bool GameDataManager_IsStartingLevel(GameDataManager self, LevelData a_data) {
            return GameModeData.Instance.__f_m_primaryLevelData(self.m_worldInstanceData) == a_data;
        }

        [Restores("Core.GameData.GameDataManager", "IsStartingLevel")]
        public static bool GameDataManager_IsStartingLevel(GameDataManager self, LevelData.Level a_level) {
            return GameModeData.Instance.__f_m_primaryLevelData(self.m_worldInstanceData).LevelIndex == a_level.LevelIndex;
        }

        [Restores(WD, "GetLevelIndex")]
        public static int GetLevelIndex(WorldData self, List<LevelData> a_data, UID a_guid) {
            for (int i = 0; i < a_data.Count; i++) {
                if (a_data[i].GUID == a_guid) return i;
            }
            return -1;
        }

        // a_levelInstance is not read by the native code.
        [Restores(WD, "AssignFitouts")]
        public static void AssignFitouts(LevelData.Level a_levelInstance, LevelData a_level) {
            foreach (LevelData.FitoutData fitoutData in a_level.m_fitoutData) {
                if (fitoutData.Fitout == null) continue;
                if (fitoutData.Target.LevelData != a_level) continue;
                int actorId = SingletonManager<ActorManager>.Instance.GetActorWithStaticID(fitoutData.Target.StaticTarget);
                if (actorId == -1) continue;
                if (!FitoutModule.Component.Components.TryGet(actorId, out FitoutModule.Component fitoutC)) continue;
                foreach (int slot in fitoutC.AllSlotGuids) {
                    if (fitoutC.IsSlotManaged(slot)) continue;
                    int itemId = fitoutC.EquipItem(slot, fitoutData.Fitout);
                    FitoutModule.Component.Components.Commit(fitoutC, true);
                    if (InventoryModuleBase<Recipe>.Components.TryGet(itemId, out InventoryModuleBase<Recipe>.Component recipeC)) {
                        WorldData.TryApplyInventories<Recipe>(fitoutData.DefaultInventorySlots, recipeC, fitoutData.PercentageFull);
                        InventoryModuleBase<Recipe>.Components.Commit(recipeC, true);
                    }
                    else if (InventoryModuleBase<ItemActorType>.Components.TryGet(itemId, out InventoryModuleBase<ItemActorType>.Component itemC)) {
                        WorldData.TryApplyInventories<ItemActorType>(fitoutData.DefaultInventorySlots, itemC, fitoutData.PercentageFull);
                        InventoryModuleBase<ItemActorType>.Components.Commit(itemC, true);
                    }
                    break;
                }
            }
        }

        [Restores(WD, "TryApplyInventories")]
        public static void TryApplyInventories<T>(List<ScriptableObjectWithGUID> a_slots, InventoryModuleBase<T>.Component a_component, float a_percentFull)
            where T : ScriptableObjectWithGUID, IInventoryItem {
            for (int i = 0; i < a_slots.Count; i++) {
                T item = a_slots[i] as T;
                if ((object)item == null) continue;
                a_component.EquipItem(InventoryModuleBase<T>.__f_m_slots(a_component.Source)[i].GUID, 0, item);
            }
            if (!(a_percentFull > 0f)) return;
            Actor inputStorage = a_component.GetInputStorage();
            if (inputStorage == null) return;
            StorageModule.Component storageC = StorageModule.Component.Components.Get(inputStorage.Id);
            PositionModule.Component posC = PositionModule.Component.Components.Get(inputStorage.Id);
            List<ItemActorType> allowed = new List<ItemActorType>();
            // approx: inlined Component.GetAllowedItems (= Source.GetAllowedItems(component, type, items, out allowAnything)); result unused
            a_component.GetAllowedItems(a_component, StorageModule.EStorageType.Inventory_Input, ref allowed, out bool allowAnything);
            PositionModule.Component.LevelPosition pos = PositionModule.Component.__f_m_levelPosition(ref posC);
            int index = 0;
            while (a_percentFull > storageC.PercentageFull) {
                if (allowed.Count <= 0) return;
                ItemActorType itemType = allowed[index];
                if (storageC.CanAdd(itemType, out StorageModule.Component.EAddStatus status, true)) {
                    ActorManager actorManager = SingletonManager<ActorManager>.Instance;
                    Actor item = actorManager.CreateActorWithPosition(allowed[index], pos, -1, null, "", -1, false, false, false, 0);
                    StorageModule.Component.Add(inputStorage.Id, item.Id);
                    storageC = StorageModule.Component.Components.Get(storageC.ActorId);
                    index++;
                }
                else {
                    allowed.RemoveAt(index);
                }
                if (index >= allowed.Count) index = 0;
            }
        }
    }
}
