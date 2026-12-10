using System;
using System.Collections.Generic;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Placement;
using Core.Actors.Types;
using Core.Commands;
using Core.Data;
using Core.Debugging;
using Core.Events;
using Core.GameData.Data;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Sandbox;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Core.UI.WorldSpace.Placement;
using UnityEngine;

namespace GGT.Recovery.States {
    // Build-mode commands, part 2: CMD_Build_Place (MsgType 34).
    // Translated from the annotated ISIL + Ghidra pseudocode of GameAssembly.dll.
    public static class RestoredBuildCmdB {
        const string PLACE = "Core.Commands.CMD_Build_Place";

        [Restores(PLACE, "Run")]
        public static bool Place_Run(int a_playerId, PropActorType a_prop, Vector2Int a_position, int a_rotation, int a_variationIndex, Dictionary<VisualSpiceBind.SpiceBindMapping, CustomisationComponent.Data> a_customisationData) {
            using (CommandPool<CMD_Build_Place>.Get(a_playerId, out CMD_Build_Place command)) {
                command.Prop = a_prop;
                command.Rotation = a_rotation;
                command.Position = a_position;
                command.VariationIndex = a_variationIndex;
                command.CustomisationData.Clear();
                if (a_customisationData != null) command.CustomisationData.AddRange(a_customisationData);
                return command.Execute();
            }
        }

        [Restores(PLACE, "SerializeInternal")]
        public static void Place_SerializeInternal(CMD_Build_Place self, ref SerializerNetworkWrite a_writer) {
            BinaryExtensions.WriteSO(a_writer.BinaryWriter, self.Prop);
            a_writer.BinaryWriter.Write(self.Position.x);
            a_writer.BinaryWriter.Write(self.Position.y);
            RestoredBuildCmd.WriteCompactInt(a_writer.BinaryWriter, self.Rotation);
            RestoredBuildCmd.WriteCompactInt(a_writer.BinaryWriter, self.VariationIndex);
            CustomisationComponent.SerializeCustomisationData(a_writer, ref self.CustomisationData);
        }

        // BinaryExtensions.ReadSO<PropActorType> inlined: ReadInt32 then AssetManager.GetSOByNetworkIndex(index, null).
        [Restores(PLACE, "DeserializeMessageInternal")]
        public static void Place_DeserializeMessageInternal(CMD_Build_Place self, ref SerializerNetworkRead a_reader) {
            int index = a_reader.BinaryReader.ReadInt32();
            self.Prop = SingletonManager<Core.Assets.AssetManager>.Instance.GetSOByNetworkIndex<PropActorType>(index, null);
            int x = a_reader.BinaryReader.ReadInt32();
            int y = a_reader.BinaryReader.ReadInt32();
            self.Position = new Vector2Int(x, y);
            self.Rotation = RestoredBuildCmd.ReadCompactInt(a_reader.BinaryReader);
            self.VariationIndex = RestoredBuildCmd.ReadCompactInt(a_reader.BinaryReader);
            CustomisationComponent.SerializeCustomisationData(a_reader, ref self.CustomisationData);
        }

        [Restores(PLACE, "ValidateInternal")]
        public static bool Place_ValidateInternal(CMD_Build_Place self) =>
            self.Prop != null && (self.Position.x != 0 || self.Position.y != 0);

        // The target cell is looked up on the placing player's grid (PositionModule of PlayerId).
        [Restores(PLACE, "CanExecute")]
        public static bool Place_CanExecute(CMD_Build_Place self) {
            (int, int) quantity = PropPlacementUtils.GetAvailableQuantity(self.Prop);
            if (!DebugOptions.IgnoreBuildLimits && quantity.Item2 != -1 && quantity.Item2 < quantity.Item1 + 1) return false;
            bool ignoreCosts = DebugOptions.IgnoreBuildingCosts;
            if (!PositionModule.Component.Components.TryGet(self.PlayerId, out PositionModule.Component playerPosC)) return false;
            if (!playerPosC.GetGridRef().TryGetCellAtCoord(self.Position, out GridCell _)) return false;
            CoordinateCollection_ActorMove collection = CMD_Build_Place.__f_s_collection();
            collection.Clear();
            collection.Rotation = self.Rotation;
            collection.Populate(self.Prop);
            if (!collection.TestValidation(self.PlayerId, self.Position)) return false;
            if (!ignoreCosts && !GameData_Coins.CanAfford(SandboxModeHelper.IsSandboxMode ? 0 : self.Prop.m_placementCost)) return false;
            return true;
        }

        // DoFlux, BootActors, TryApplyVisualVariation and TryApplyCustomisation are inlined natively (same code).
        [Restores(PLACE, "ExecuteInternal")]
        public static void Place_ExecuteInternal(CMD_Build_Place self) {
            bool ignoreCosts = DebugOptions.IgnoreBuildingCosts;
            CoordinateCollection_ActorMove collection = new CoordinateCollection_ActorMove();
            collection.Rotation = self.Rotation;
            collection.Populate(self.Prop);
            if (!collection.TestValidation(self.PlayerId, self.Position)) return;
            List<Vector2Int> gridFootprint = self.Prop.GetModule<FootprintModule>().GridFootprint;
            if (!PositionModule.Component.Components.TryGet(self.PlayerId, out PositionModule.Component playerPosC)) return;
            GridManager.Grid grid = playerPosC.GetGridRef();
            Actor actor = ConstructionActorType.CreateConstruction(grid, self.Prop, self.Position, gridFootprint, collection.AllCoordinates, self.Rotation, out bool isConstruction);
            if (actor == null) return;
            if (!ignoreCosts) GameData_Coins.AddCoins(-(SandboxModeHelper.IsSandboxMode ? 0 : self.Prop.m_placementCost));
            LogicSystem.TerminateAbsolutelyEverything(actor.Id);
            CMD_Build_Place.DoPositioning(actor, self.Rotation);
            CMD_Build_Place.DoFlux(actor);
            if (!isConstruction) CMD_Build_Place.DoAchievements(actor);
            CMD_Build_Place.BootActors(actor);
            ActorUtils.TryReplace(actor.Id, out int _);
            if (!isConstruction) {
                CMD_Build_Place.TryApplyVisualVariation(actor, self.VariationIndex);
            } else {
                CMD_Build_Place.TryApplyVisualVariationForConstruction(actor, self.Prop, self.VariationIndex);
            }
            CMD_Build_Place.TryApplyCustomisation(actor, self.CustomisationData);
            ZoneAnchorModule zoneAnchor = self.Prop.GetModule<ZoneAnchorModule>(); // HasModule<T>(out T) inlined
            if (zoneAnchor != null) CMD_Build_Place.CreateZone(self.PlayerId, actor, self.Position, zoneAnchor);
        }

        // Creates the zone actor of a zone anchor prop on its single starting cell.
        [Restores(PLACE, "CreateZone")]
        public static void Place_CreateZone(int a_createdBy, Actor a_actor, Vector2Int a_position, ZoneAnchorModule a_zoneAnchor) {
            if (!ZoneAnchorModule.Component.Components.TryGet(a_actor.Id, out ZoneAnchorModule.Component anchorC)) {
                throw new Exception(string.Format("{0} does not have an anchor component", a_actor.Id));
            }
            PositionModule.Component anchorPosC = PositionModule.Component.Components.Get(a_actor.Id);
            LevelData.Level level = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref anchorPosC));
            PositionModule.Component.LevelPosition zonePosition = new PositionModule.Component.LevelPosition(Vector3.zero, level);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[level.LevelIndex];
            if (grid == null) return;
            if (!grid.TryGetCellAtCoord(a_position, out GridCell _)) return;
            Actor zone = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(a_zoneAnchor.ZoneType, zonePosition, -1, null, "", -1, false, false, false, 0);
            FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(zone.Id);
            List<Vector2Int> footprint = new List<Vector2Int>();
            footprint.Add(a_position);
            FootprintModule.Component.__f_m_hasCustomFootprint(ref footprintC) = true;
            FootprintModule.Component.__f_m_customFootprint(ref footprintC) = footprint;
            footprintC.Commit(true);
            PositionModule.Component zonePosC = PositionModule.Component.Components.Get(zone.Id);
            SingletonManager<GridManager>.Instance.MoveActor(zone.ActorType, level, level, zone.Id, ref zonePosC, ref footprintC, false);
            anchorC.AnchoredZone = zone.Id;
            anchorC.Commit(true);
            GlobalEvents.OnZoneCreated?.Invoke(a_createdBy, zone.Id, a_zoneAnchor.ZoneType);
        }

        [Restores(PLACE, "DoPositioning")]
        public static void Place_DoPositioning(Actor a_actor, int a_rotation) {
            if (!PositionModule.Component.Components.TryGet(a_actor.Id, out PositionModule.Component posC)) return;
            ActorType type = a_actor.ActorType;
            PropActorType prop = type as PropActorType;
            if (prop != null && a_rotation == 0) {
                prop.ClearTerrainPlacement(a_actor.Id, true);
            } else if (a_rotation != 0) {
                ActorUtils.SetRotation(a_actor.Id, a_rotation, false);
            }
            PositionModule.Component.LevelPosition position = PositionModule.Component.__f_m_levelPosition(ref posC);
            PositionModule.Component.SetPosition(a_actor.Id, position, true, false, true);
            if (prop != null) prop.RefreshTerrainPlacement(a_actor.Id, true);
            PositionModule.Component.SetPosition(a_actor.Id, position, true, type.SampleY, false);
            a_actor.DirtyZones();
        }

        // Adds a touch-squish flux to every placed prop except construction sites.
        [Restores(PLACE, "DoFlux")]
        public static void Place_DoFlux(Actor a_actor) {
            if (a_actor.ActorType is ConstructionActorType) return;
            FluxModule.Component fluxC = default;
            fluxC.FluxId = FluxModule.NEXT_FLUX_ID++;
            FluxOp_GenericTouchSquish squish = new FluxOp_GenericTouchSquish();
            squish.Init(0f);
            fluxC.ActivateFluxOperator(squish, a_actor.Id);
            FluxModule.Component.Components.Add(a_actor.Id, fluxC, true, false);
        }

        [Restores(PLACE, "DoAchievements")]
        public static void Place_DoAchievements(Actor a_actor) {
            GlobalVars_Achievements vars = GlobalVariableManager.Get<GlobalVars_Achievements>();
            Singleton<AchievementStats>.Instance.AddValue(-1, vars.PropsBuilt, a_actor.Id, 1);
        }

        [Restores(PLACE, "BootActors")]
        public static void Place_BootActors(Actor a_actor) {
            if (SingletonManager<GridManager>.Instance.HasColliderShapes(a_actor.Id)
                || SingletonManager<GridManager>.Instance.HasFootprintColliderShapes(a_actor.Id)) {
                SingletonManager<GridManager>.Instance.m_bootFootprintActorId = a_actor.Id;
            }
        }

        [Restores(PLACE, "TryReplace")]
        public static void Place_TryReplace(Actor a_actor, ref int a_placementCost) {
            if (ActorUtils.TryReplace(a_actor.Id, out int refund)) a_placementCost += refund;
        }

        [Restores(PLACE, "TryApplyVisualVariationForConstruction")]
        public static void Place_TryApplyVisualVariationForConstruction(Actor a_actor, PropActorType a_prop, int a_variationIndex) {
            if (!ConstructionActorType.Component.Components.TryGet(a_actor.Id, out ConstructionActorType.Component constructionC)) return;
            if (!VisualModule.VisualModeSelectable.HasVisualVariants(a_prop)) return;
            VisualModule visualModule = a_prop.GetModule<VisualModule>();
            if (visualModule == null) return;
            UnityEngine.AddressableAssets.AssetReferenceGameObject visual = null;
            if (visualModule.VisualModeType is VisualModule.VisualModeSelectable selectable) {
                VisualModule.VisualModeSelectable.Data[] visuals = selectable.Visuals;
                int index = a_variationIndex < 0 ? 0 : Math.Min(a_variationIndex, visuals.Length - 1);
                visual = visuals[index].Visual;
            }
            constructionC.VisualSelectionOverrideRef = visual;
            constructionC.Commit(true);
        }

        [Restores(PLACE, "TryApplyVisualVariation")]
        public static void Place_TryApplyVisualVariation(Actor a_actor, int a_variationIndex) {
            if (!VisualModule.VisualModeSelectable.HasVisualVariants(a_actor.ActorType)) return;
            VisualModule.Component visualC = VisualModule.Component.Components.Get(a_actor.Id);
            visualC.Override = VisualModule.VisualModeSelectable.GetVisual(visualC.Source, a_variationIndex);
            visualC.Commit(true);
        }

        [Restores(PLACE, "TryApplyCustomisation")]
        public static void Place_TryApplyCustomisation(Actor a_actor, Dictionary<VisualSpiceBind.SpiceBindMapping, CustomisationComponent.Data> a_data) {
            if (a_data.Count == 0) return;
            if (!CustomisationComponent.Components.TryGet(a_actor.Id, out CustomisationComponent customisationC)) {
                customisationC = default;
                CustomisationComponent.__bf_ActorId(ref customisationC) = a_actor.Id;
                CustomisationComponent.Components.Add(a_actor.Id, customisationC, false, false);
            }
            customisationC.SetData(a_data);
            customisationC.Commit(true);
        }

        [Restores(PLACE, ".ctor")]
        public static void Place_Ctor(CMD_Build_Place self) {
            self.CustomisationData = new Dictionary<VisualSpiceBind.SpiceBindMapping, CustomisationComponent.Data>();
        }

        [Restores(PLACE, ".cctor")]
        public static void Place_Cctor() {
            CMD_Build_Place.__f_s_collection() = new CoordinateCollection_ActorMove();
        }

        // Cost shown for placing a_prop at a_position: placement cost minus the refund for whatever it replaces (negated).
        [Restores(PLACE, "GetExpectedCost")]
        public static int Place_GetExpectedCost(int a_ownerPlayer, PropActorType a_prop, Vector2Int a_position, int a_rotation) {
            if (!GridHelper.TryGetGrid(a_ownerPlayer, out GridManager.Grid grid)) return 0;
            if (!TryGetCellAtCoordInline(grid, a_position.x, a_position.y, out GridCell cell)) return 0;
            if (a_prop == null) return 0;
            int cost = SandboxModeHelper.IsSandboxMode ? 0 : a_prop.m_placementCost;
            PositionModule.Component.LevelPosition position = new PositionModule.Component.LevelPosition(cell.WorldPosition, Grid2D.__f_m_level(grid));
            return ActorUtils.GetExpectedReplacementRefund(a_prop, a_rotation, position) - cost;
        }

        // Grid2D<GridCell>.TryGetCellAtCoord / TryGetCellAtWorldPos inlined natively.
        internal static bool TryGetCellAtCoordInline(GridManager.Grid a_grid, int a_x, int a_y, out GridCell a_cell) {
            a_cell = default;
            int width = a_grid.Width;
            int height = a_grid.Height;
            int total = a_grid.TotalCells;
            if (a_x < 0 || a_y < 0 || a_x >= width || a_y >= height) return false;
            int index = a_y * width + a_x;
            if (index < 0 || index >= total) return false;
            a_cell = Grid2D<GridCell>.__f_m_cells(a_grid)[index];
            return true;
        }

        // ---------------- CMD_Build_PlaceDockable (rest; MsgType 42) ----------------
        const string PLACEDOCK = "Core.Commands.CMD_Build_PlaceDockable";

        // SetCustomisation and DoAchievements are inlined natively.
        [Restores(PLACEDOCK, "ExecuteInternal")]
        public static void PlaceDockable_ExecuteInternal(CMD_Build_PlaceDockable self) {
            if (!CMD_Build_PlaceDockable.CanPlace(self.PlayerId, self.Type, self.Rotation, self.Position, self.ExistingActorId, self.TargetDock, self.TargetDockIndex)) return;
            int newActorId;
            bool placed;
            if (self.TargetDock < 1 || self.TargetDockIndex < 0) {
                placed = CMD_Build_PlaceDockable.PlaceOnFloor(self.PlayerId, self.Type, self.ExistingActorId, self.PrevDock, self.Position, self.Rotation, out newActorId);
            } else {
                placed = CMD_Build_PlaceDockable.PlaceInDock(self.Type, self.ExistingActorId, self.PrevDock, self.TargetDock, self.TargetDockIndex, self.Rotation, out newActorId);
            }
            if (self.ExistingActorId < 1) CMD_Build_PlaceDockable.SetCustomisation(newActorId, self.Customisation);
            if (self.Variation != -1) VisualModule.VisualModeSelectable.TrySetIndex(newActorId, self.Variation);
            if (placed) {
                FluxOp_GenericTouchSquish squish = new FluxOp_GenericTouchSquish();
                squish.Init(0f);
                FluxSystem.DoFlux(squish, newActorId, false, false);
                CMD_Build_PlaceDockable.DoAchievements(self.PlayerId, newActorId);
            }
        }

        [Restores(PLACEDOCK, "PlaceInDock")]
        public static bool PlaceDockable_PlaceInDock(DockableActorType a_actorType, int a_existingActor, int a_prevDock, int a_targetDock, int a_targetDockIndex, int a_rotation, out int a_newActorId) {
            a_newActorId = a_existingActor;
            DockModule.Component dockC = DockModule.Component.Components.Get(a_targetDock);
            PositionModule.Component dockPosC = PositionModule.Component.Components.Get(a_targetDock);
            int dockId = dockC.ActorId;
            Vector3Int size = DockHelper.GetItemSizeInDock(a_actorType, a_rotation, dockId);
            if (!dockC.Grid.CanAdd(size, a_targetDockIndex, a_existingActor)) return false;
            if (a_existingActor < 1) {
                Actor actor = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(a_actorType,
                    PositionModule.Component.__f_m_levelPosition(ref dockPosC), -1, null, "", -1, false, false, false, 0);
                a_newActorId = actor.Id;
                CMD_Build_PlaceDockable.SetRotation(a_newActorId, dockId, a_rotation);
            } else {
                if (a_prevDock >= 1) {
                    Actor.DetatchDockable(a_newActorId);
                    DockModule.Component.RemoveDockedItem(a_prevDock, a_newActorId);
                }
                DockModule.Component.SetRotation(a_newActorId, dockId, a_rotation);
            }
            return DockModule.Component.TryDockItem(dockId, a_newActorId, a_targetDockIndex);
        }

        // Dockables that must sit in a dock (DockableType 1) cannot go on the floor; the floor cell must be walkable land or road.
        [Restores(PLACEDOCK, "CanPlaceOnFloor")]
        public static bool PlaceDockable_CanPlaceOnFloor(int a_playerId, DockableActorType a_actorType, Vector3 a_position) {
            DockableModule dockable = a_actorType.GetModule<DockableModule>(); // HasModule<T>(out T) inlined
            if (dockable != null && (int)dockable.DockableType == 1) return false;
            if (!GridHelper.TryGetGrid(a_playerId, out GridManager.Grid grid)) return false;
            return IsFloorCell(grid, a_position);
        }

        static bool IsFloorCell(GridManager.Grid a_grid, Vector3 a_position) {
            int x = Mathf.FloorToInt(a_position.x);
            int y = Mathf.FloorToInt(a_position.z);
            if (!TryGetCellAtCoordInline(a_grid, x, y, out GridCell cell)) return false;
            TerrainType terrain = cell.Terrain;
            if (terrain.m_category != TerrainType.ECategory.Land && terrain.m_category != TerrainType.ECategory.Road) return false;
            return ((int)terrain.m_allowedPathingAgents & 1) != 0;
        }

        [Restores(PLACEDOCK, "PlaceOnFloor")]
        public static bool PlaceDockable_PlaceOnFloor(int a_playerId, DockableActorType a_actorType, int a_existingId, int a_prevDock, Vector3 a_position, int a_rotation, out int a_newActorId) {
            a_newActorId = a_existingId;
            if (!GridHelper.TryGetGrid(a_playerId, out GridManager.Grid grid)) return false;
            PositionModule.Component.LevelPosition position = new PositionModule.Component.LevelPosition(a_position, Grid2D.__f_m_level(grid));
            if (!IsFloorCell(grid, a_position)) return false;
            if (a_existingId > 0) {
                if (a_prevDock > 0) {
                    Actor.DetatchDockable(a_existingId);
                    DockModule.Component.RemoveDockedItem(a_prevDock, a_existingId);
                }
                PositionModule.Component.SetPosition(a_existingId, position, true, true, false);
            } else {
                Actor actor = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(a_actorType, position, -1, null, "", -1, true, false, false, 0);
                a_newActorId = actor.Id;
            }
            ActorUtils.SetRotation(a_newActorId, a_rotation, true);
            return true;
        }
    }
}
