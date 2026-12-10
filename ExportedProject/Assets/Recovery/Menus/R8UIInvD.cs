using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Cameras.Solvers;
using Core.Categories;
using Core.Commands;
using Core.GameData;
using Core.GameData.Data;
using Core.Grids;
using Core.Localization;
using Core.TechTree;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.Menus.PlaceStructure;
using Core.UI.Visuals.Prompts;
using Core.Utils;
using Core.Zones;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using RebuyInstance = Core.TechTree.TechTreeRebuySO.Instance;

namespace GGT.Recovery.Menus {
    // UIV_Inventory, part D: info panels, zone prompts, group input, jump-to targets, quantities and rebuy.
    public static class R8UIInvD {
        const string T = "Core.UI.Inventory.UIV_Inventory";

        [Restores(T, "EVENT_OnBuildPermissionsChanged")]
        public static void EVENT_OnBuildPermissionsChanged(UIV_Inventory self, bool a_hasPermissions) {
            if (self.m_activeMode != null) {
                while (!self.m_activeMode.TryCancel()) { }
            }
            self.CreateModes();
        }

        [Restores(T, "EVENT_OnWalletChanged")]
        public static void EVENT_OnWalletChanged(UIV_Inventory self, int a, int b) {
            self.m_carousel.RefreshItems();
            self.RefreshVisualPosition();
        }

        [Restores(T, "INPUT_OnEditMode")]
        public static bool INPUT_OnEditMode(UIV_Inventory self) {
            if (self.m_activeMode is InventoryMode_Move) return false;
            self.m_categoryTabGroup.SetTab(0);
            return true;
        }

        [Restores(T, "INPUT_OnTryExitGroup")]
        public static bool INPUT_OnTryExitGroup(UIV_Inventory self, InputAction.CallbackContext a_context) {
            InventoryMode mode = self.m_activeMode;
            if (mode is InventoryMode_Generic_Props props) {
                if (props.TryExitGroup()) return false;
            } else if (mode is InventoryMode_Generic_Terrain terrain) {
                if (terrain.TryExitGroup()) return false;
            } else if (mode is InventoryMode_Generic_Dockables dockables) {
                if (dockables.TryExitGroup()) return false;
            }
            if (!self.m_activeMode.TryCancel()) return false;
            if (self.m_activeMode is InventoryMode_Move) return false;
            self.m_categoryTabGroup.SetTab(0);
            return false;
        }

        [Restores(T, "INPUT_OnTryEnterGroup")]
        public static bool INPUT_OnTryEnterGroup(UIV_Inventory self, InputAction.CallbackContext a_context) {
            InventoryMode mode = self.m_activeMode;
            if (mode == null) return false;
            // InventoryMode_Grouped`3.TryEnterGroup() is inlined for the three grouped modes
            if (mode is InventoryMode_Generic_Props props) return props.TryEnterGroup();
            if (mode is InventoryMode_Generic_Terrain terrain) return terrain.TryEnterGroup();
            if (mode is InventoryMode_Generic_Dockables dockables) return dockables.TryEnterGroup();
            if (mode is InventoryMode_Paint paint) {
                if (paint.m_mode != InventoryMode_Paint.EMode.Section) return false;
                if (!paint.GetItem<InventoryMode_Paint.SectionItem>(paint.m_activeIndex, out InventoryMode_Paint.SectionItem section)) return false;
                paint.SetMode(section.m_value.Mode);
                return true;
            }
            return false;
        }

        [Restores(T, "AlignPanels")]
        public static void AlignPanels(UIV_Inventory self) {
            Core.UI.UIBehaviour.ETransitioningState rebuyState = self.m_rebuyPanel.m_active;
            bool rebuyActive = rebuyState == Core.UI.UIBehaviour.ETransitioningState.FalseToTrue || rebuyState == Core.UI.UIBehaviour.ETransitioningState.True;
            Core.UI.UIBehaviour.ETransitioningState resourceState = self.m_resourcePanel.m_active;
            bool resourceActive = resourceState == Core.UI.UIBehaviour.ETransitioningState.FalseToTrue || resourceState == Core.UI.UIBehaviour.ETransitioningState.True;
            RectTransform rebuyRect = self.m_rebuyPanel.RectTransform;
            if (!rebuyActive) rebuyRect.DOAnchorPosY(-60f, 0.3f, false).SetEase(Ease.InQuad);
            else rebuyRect.DOAnchorPosY(0f, 0.3f, false).SetEase(Ease.OutQuad);
            if (!resourceActive) {
                self.m_resourcePanel.RectTransform.DOAnchorPosY(-60f, 0.3f, false).SetEase(Ease.InQuad);
            } else {
                self.m_resourcePanel.RectTransform.DOAnchorPosY(rebuyActive ? 55f : 0f, 0.3f, false).SetEase(Ease.OutQuad);
            }
        }

        [Restores(T, "RefreshDescription")]
        public static void RefreshDescription(UIV_Inventory self, int a_index) {
            LocalizedString description = self.m_activeMode.GetDescription(a_index);
            self.m_itemDescriptionLabel.Set(description, Core.Input.Wrapper.ELocalPlayerId.None);
            self.m_itemDescriptionLabel.gameObject.SetActive(LocalizedString.__f_m_uid(ref description).IsValid());
            LocalizedString tag = self.m_activeMode.GetTag(a_index);
            self.m_itemTagLabel.Set(tag, Core.Input.Wrapper.ELocalPlayerId.None);
            self.m_itemTagLabel.gameObject.SetActive(LocalizedString.__f_m_uid(ref tag).IsValid());
        }

        [Restores(T, "ShowJumpToZonePrompt")]
        public static bool ShowJumpToZonePrompt(UIV_Inventory self) {
            if (self.m_activeMode is InventoryMode_Generic_Zones zones) return zones.CurrentItem.ActorId > 0;
            if (self.m_activeCategory == null) return false;
            if (!(self.m_activeCategory is Zone_InventoryCategorySO zoneCategory)) return false;
            ZonedPropActorType[] validZones = zoneCategory.ValidZones;
            for (int i = 0; i < validZones.Length; i++) {
                if (self.m_currentZoneTypes.Contains(validZones[i])) return false;
            }
            return true;
        }

        [Restores(T, "ShowZonePropsPrompt")]
        public static bool ShowZonePropsPrompt(UIV_Inventory self, out ZonedPropActorType a_zone) {
            a_zone = null;
            if (self.m_currentZoneTypes.Count > 0) a_zone = self.m_currentZoneTypes.First();
            if (a_zone == null) return false;
            if (self.m_activeMode is InventoryMode_Generic_Zones) return false;
            if (self.m_activeCategory == null) return false;
            if (self.m_activeCategory is Zone_InventoryCategorySO zoneCategory) {
                foreach (ZonedPropActorType zone in self.m_currentZoneTypes) {
                    if (zoneCategory.ValidZones.Contains(zone)) return false;
                }
            }
            return true;
        }

        [Restores(T, "EVENT_OnShowZoneProps")]
        public static void EVENT_OnShowZoneProps(UIV_Inventory self, UIV_Prompt a_obj) {
            foreach (InventoryCategorySO category in self.m_inventoryCategoryList) {
                if (!(category is Zone_InventoryCategorySO zoneCategory)) continue;
                foreach (ZonedPropActorType zone in self.m_currentZoneTypes) {
                    if (zoneCategory.ValidZones.Contains(zone)) {
                        self.m_categoryTabGroup.SetTab(self.FindTabForCategory(category));
                        return;
                    }
                }
            }
        }

        [Restores(T, "EVENT_OnJumpToZone")]
        public static void EVENT_OnJumpToZone(UIV_Inventory self, UIV_Prompt a_obj) {
            if (self.m_activeMode is InventoryMode_Generic_Zones zones) {
                zones.JumpTo(zones.ActiveList[zones.m_selectedIndex]);
                return;
            }
            if (!(self.m_activeCategory is Zone_InventoryCategorySO zoneCategory)) return;
            using (ThreadSafeListPool<int>.Get(out List<int> zoneActors)) {
                ZoneModule.Component.Components.GetActors(zoneActors);
                if (!(self.OwnerPlayer.m_cameraModule.Solver.ActiveSolver is OrbitCameraPreferences.Solver)) return;
                ZonedPropActorType[] validZones = zoneCategory.ValidZones;
                for (int i = 0; i < validZones.Length; i++) {
                    ZonedPropActorType zoneType = validZones[i];
                    foreach (int actorId in zoneActors) {
                        if (ActorManager.Instance.GetActorType(actorId) != zoneType) continue;
                        if (!self.TryGetTarget(actorId, out Vector3 target)) continue;
                        UIMenu_PlaceStructure placeStructure = self.m_parent as UIMenu_PlaceStructure;
                        // inlined UIMenu_PlaceStructure.SetWorldTarget(target, false)
                        placeStructure.m_cameraTargetPosition = target;
                        placeStructure.m_cursorTargetPosition = target;
                        return;
                    }
                }
            }
        }

        [Restores(T, "TryGetTarget")]
        public static bool TryGetTarget(UIV_Inventory self, int a_actorId, out Vector3 a_targetPosition) {
            a_targetPosition = Vector3.zero;
            PositionModule.Component owner = PositionModule.Component.Components.Get(self.OwnerActorId);
            PositionModule.Component target = PositionModule.Component.Components.Get(a_actorId);
            ref PositionModule.Component.LevelPosition ownerPosition = ref PositionModule.Component.__f_m_levelPosition(ref owner);
            ref PositionModule.Component.LevelPosition targetPosition = ref PositionModule.Component.__f_m_levelPosition(ref target);
            if (PositionModule.Component.LevelPosition.__f_m_level(ref ownerPosition).LevelIndex
                != PositionModule.Component.LevelPosition.__f_m_level(ref targetPosition).LevelIndex) return false;
            FootprintModule.Component footprint = FootprintModule.Component.Components.Get(a_actorId);
            float bestDistance = float.MaxValue;
            Vector3 best = Vector3.zero;
            foreach (Vector2Int cell in footprint.Footprint) {
                // LevelPosition.WorldPosition inlined: raw when unrotated, else rotated
                Vector3 targetWorld = targetPosition.WorldPosition;
                Vector3 candidate = new Vector3(cell.x + targetWorld.x, targetWorld.y + 0f, cell.y + targetWorld.z);
                Vector3 ownerWorld = ownerPosition.WorldPosition;
                float dx = candidate.x - ownerWorld.x;
                float dy = candidate.y - ownerWorld.y;
                float dz = candidate.z - ownerWorld.z;
                float distance = dy * dy + dx * dx + dz * dz;
                if (bestDistance > distance) {
                    bestDistance = distance;
                    best = candidate;
                }
            }
            GridManager.Grid grid = GridManager.Instance[self.OwnerPlayerId];
            a_targetPosition = GridHelper.GridToUnityWorldSpace(grid, best);
            return true;
        }

        [Restores(T, "RefreshQuantities")]
        public static void RefreshQuantities(UIV_Inventory self, ActorType a_actorType) {
            if (!(a_actorType is PropActorType prop)) return;
            foreach (InventoryMode_Generic_Props mode in self.m_propModes) {
                if (mode.Contains(prop)) mode.RefreshQuantities((bool)prop);
            }
        }

        [Restores(T, "OnRebuyAttempt")]
        public static bool OnRebuyAttempt(UIV_Inventory self, PropActorType a_target) {
            if (GameDataManager.Instance.TechTree == null) return false;
            RebuyInstance rebuy = GameDataManager.Instance.TechTree.TechTreeRebuy;
            if (rebuy == null) return false;
            if (!rebuy.TryGetEntry(a_target, out TechTreeRebuySO.Entry entry)) return false;
            if (!entry.IsUnlocked()) return false;
            // inlined TechTreeRebuySO.Instance.GetPurchaseDetails(entry, out reachedMax, out cost)
            int purchases = RebuyInstance.__f_m_purchasedEntries(rebuy).GetValueOrDefault(entry.ID);
            int increase = entry.IncreasedCostPerPurchase;
            int cost = entry.Cost;
            if (increase > 0) {
                int maxCost = entry.MaxCost;
                int scaled = purchases * increase + cost;
                cost = maxCost > 0 ? (scaled < maxCost ? scaled : maxCost) : scaled;
            }
            if (TechTreeRebuySO.Entry.__f_m_maxPurchaseCount(entry) >= 0 && purchases >= TechTreeRebuySO.Entry.__f_m_maxPurchaseCount(entry)) return false;
            if (!GameData_EGO.CanAfford(cost)) return false;
            CMD_TechMode_Rebuy.Run(self.OwnerActorId, entry);
            return true;
        }
    }
}
