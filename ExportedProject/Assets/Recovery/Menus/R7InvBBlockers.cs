using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Commands;
using Core.Grids;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Sandbox;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Validation;
using Core.Zones;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // Build menu "buy blocker zone" mode: InventoryMode_Blockers. Translated from isil-annotated/InventoryMode_Blockers.txt.
    public static class R7InvBBlockers {
        const string B = "Core.UI.Inventory.Modes.InventoryMode_Blockers";

        static void ResetVisualOffsets(PlacementVisual a_visual) {
            a_visual.m_rawPosOffset = Vector3.zero;
            a_visual.m_posOffset = Vector3.zero;
            a_visual.m_rawRotation = 0;
        }

        [Restores(B, "get_HasTarget")]
        public static bool get_HasTarget(InventoryMode_Blockers self) =>
            SingletonManager<ActorManager>.Instance.HasActor(self.m_activeTarget, true);

        [Restores(B, "GetName")]
        public static LocalizedString GetName(InventoryMode_Blockers self, int a_index) =>
            new LocalizedString("UI/PlaceStructure/PurchaseBlockerTitle");

        [Restores(B, "GetDescription")]
        public static LocalizedString GetDescription(InventoryMode_Blockers self, int a_index) =>
            new LocalizedString("UI/PlaceStructure/PurchaseBlockerDescription");

        [Restores(B, "GetCost")]
        public static int GetCost(InventoryMode_Blockers self, int a_index) {
            if (!self.HasTarget) return -1;
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData<ZoneBlockerCache>(out ZoneBlockerCache cache);
            return cache.GetCost(self.m_activeTarget);
        }

        [Restores(B, "OnActivateInternal")]
        public static void OnActivateInternal(InventoryMode_Blockers self) {
            self.m_activeTarget = -1;
            self.m_activeTargetType = null;
            self.Inventory.ValidVisual.SetValidationMode<PlacementValidation_BlockerZone>().Set(-1, null, false);
            self.Inventory.ShowInfo(0);
        }

        [Restores(B, "OnSelect")]
        public static bool OnSelect(InventoryMode_Blockers self, int a_index) {
            if (!self.HasTarget) return false;
            if (!(self.m_activeTargetType is ZonedPropActorType zone)) return false;
            if (!CMD_Build_Blockers.Run(self.Inventory.OwnerActorId, self.m_activeTarget)) return false;
            var alerts = self.Inventory.SpendAlerts;
            Vector3 position = self.Inventory.ValidVisual.CursorVisualPosition;
            int cost = SandboxModeHelper.IsSandboxMode ? 0 : zone.m_placementCost;
            alerts.ShowCostAlert(position, -cost);
            self.ClearTarget();
            return true;
        }

        [Restores(B, "ClearTarget")]
        public static void ClearTarget(InventoryMode_Blockers self) {
            if (self.m_activeTarget <= 0) return;
            self.m_activeTarget = -1;
            self.m_activeTargetType = null;
            self.Inventory.ValidVisual.SetValidationMode<PlacementValidation_BlockerZone>()
                .Set(self.m_activeTarget, self.m_activeTargetType, false);
            ResetVisualOffsets(self.Inventory.ValidVisual);
            self.Inventory.ShowInfo(0);
            self.Inventory.m_promptGroup.Clear();
        }

        [Restores(B, "OnNewWorldPosition")]
        public static void OnNewWorldPosition(InventoryMode_Blockers self) {
            if (self.m_activeTarget > 0
                && FootprintModule.Component.Components.TryGet(self.m_activeTarget, out FootprintModule.Component footprintC)
                && footprintC.Footprint.Count > 0) {
                Vector3 raw = self.Inventory.ValidVisual.RawGridPosition;
                Vector2Int first = footprintC.Footprint[0];
                float x = raw.x - first.x;
                float z = raw.z - first.y;
                PlacementVisual visual = self.Inventory.ValidVisual;
                visual.m_rawRotation = 0;
                visual.m_rawPosOffset = new Vector3(x, 0f, z);
                visual.m_posOffset = new Vector3(x, 0f, z);
                return;
            }
            ResetVisualOffsets(self.Inventory.ValidVisual);
        }

        [Restores(B, "SetHoverVisual")]
        public static void SetHoverVisual(InventoryMode_Blockers self, int a_index) { }

        [Restores(B, "IsValidZone")]
        public static bool IsValidZone(InventoryMode_Blockers self, int a_index, HashSet<ZonedPropActorType> a_constructionZones,
                                       bool a_isStartingLevel, bool a_canPlaceAnywhere, ref GridCell a_cell) => false;
    }
}
