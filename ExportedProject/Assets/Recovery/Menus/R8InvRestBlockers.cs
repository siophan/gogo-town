using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Commands;
using Core.GameData.Data;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Sandbox;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.Style;
using Core.UI.Visuals.Prompts;
using Core.UI.WorldSpace.Validation;
using Core.Zones;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // InventoryMode_Blockers leftovers of pass 7 (ISIL InventoryMode_Blockers.txt + objdis).
    // Fields: +0x30 m_activeTarget, +0x38 m_activeTargetType. Virtual slots: 4 get_HasTarget, 56 GetSelectedActor(bool, ...).
    public static class R8InvRestBlockers {
        const string B = "Core.UI.Inventory.Modes.InventoryMode_Blockers";

        [Restores(B, ".ctor")]
        public static void Ctor(InventoryMode_Blockers self) {
            // native body is empty (ret)
        }

        [Restores(B, "GetZoneColour")]
        public static Color GetZoneColour(int a_zone) {
            UIStyleManager style = SingletonManager<UIStyleManager>.Instance;
            if (ZoneBlockerModule.Component.Components.TryGet(a_zone, out ZoneBlockerModule.Component _)
                && SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_zone, out Actor actor)
                && Actor.__f_m_actorType(actor) is ZonedPropActorType zoneType) {
                int cost = SandboxModeHelper.IsSandboxMode ? 0 : zoneType.m_placementCost;
                if (GameData_Coins.CanAfford(cost)) return style.PositiveColour; // inlined: m_positiveColour.GetOrElse(green)
                return style.NegativeColour;
            }
            return style.NegativeColour; // inlined: m_negativeColour.GetOrElse(red)
        }

        [Restores(B, "CanDisplayMode")]
        public static bool CanDisplayMode(int a_ownerPlayerId, LevelData.Level a_activeLevelData) {
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData<ZoneBlockerCache>(out ZoneBlockerCache cache);
            foreach (int blocker in cache.BuildMenuBlockers) {
                if (!PositionModule.Component.Components.TryGet(blocker, out PositionModule.Component positionC)) continue;
                LevelData.Level level = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref positionC));
                if (level.LevelIndex == a_activeLevelData.LevelIndex) return true;
            }
            return false;
        }

        [Restores(B, "GetSelectedActor")]
        public static bool GetSelectedActor(InventoryMode_Blockers self, Vector3 a_worldPosition, ref LevelData.Level a_level, bool a_resolveConstruction,
                                            out int a_actorId, out ActorType a_type) {
            GridManager gridManager = SingletonManager<GridManager>.Instance;
            GridManager.Grid grid = gridManager.m_indexToGrid[a_level.LevelIndex];
            HashSet<int> actors = SingletonManager<GridManager>.Instance.GetActorsAtPos(a_worldPosition, grid);
            if (actors != null) {
                foreach (int id in actors) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                    if (SingletonManager<ActorManager>.Instance.IsAwaitingDestruction(id)) continue;
                    // Inlined ActorType.HasModule<ZoneBlockerModule>().
                    if ((object)Actor.__f_m_actorType(actor).GetModule<ZoneBlockerModule>() == null) continue;
                    if (!CMD_Build_Blockers.CanUnlockZone(id)) continue;
                    a_type = Actor.__f_m_actorType(actor);
                    a_actorId = id;
                    return true;
                }
            }
            a_type = null;
            a_actorId = -1;
            return false;
        }

        [Restores(B, "GetOverrideGridPosition")]
        public static bool GetOverrideGridPosition(InventoryMode_Blockers self, Vector3 a_worldPosition, ref LevelData.Level a_level, out Vector2Int a_gridPosOut) {
            a_gridPosOut = default;
            if (self.GetSelectedActor(false, out int actorId, out ActorType type)) {
                if (actorId != self.m_activeTarget) {
                    self.m_activeTarget = actorId;
                    self.m_activeTargetType = type;
                    self.Inventory.ValidVisual.SetValidationMode<PlacementValidation_BlockerZone>().Set(self.m_activeTarget, self.m_activeTargetType, false);
                    self.Inventory.ShowInfo(0);
                }
            } else {
                self.ClearTarget(); // inlined in native
            }
            if (!self.HasTarget) return false;
            UIV_Prompt.Data[] prompts = new UIV_Prompt.Data[1];
            prompts[0] = self.Inventory.m_unlockInternalZonePrompt;
            self.Inventory.m_promptGroup.Set(prompts);
            PositionModule.Component positionC = PositionModule.Component.Components.Get(self.m_activeTarget);
            ref PositionModule.Component.LevelPosition levelPosition = ref PositionModule.Component.__f_m_levelPosition(ref positionC);
            // Inlined LevelPosition.WorldPosition.
            Vector3 world = PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref levelPosition) == 0
                ? levelPosition.RawWorldPosition : levelPosition.RotatedWorldPosition;
            PositionModule.Component.TryGetGridPosition(world, a_level, out a_gridPosOut);
            FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(self.m_activeTarget);
            if (footprintC.Footprint.Count > 0) a_gridPosOut = footprintC.Footprint[0];
            return true;
        }
    }
}
