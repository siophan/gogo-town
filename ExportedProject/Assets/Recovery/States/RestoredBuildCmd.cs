using System.Collections.Generic;
using System.IO;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Components;
using Core.Actors.Dockable;
using Core.Actors.Placement;
using Core.Actors.Types;
using Core.Actors.Modules;
using Core.Colours;
using Core.Common.Data;
using Core.Commands;
using Core.Debugging;
using Core.Grids;
using Core.Level;
using Core.UI.WorldSpace.Placement;
using Core.GameData.Data;
using Core.Managers;
using Core.Managers.Common;
using Core.Sandbox;
using Core.Serialization;
using Core.Zones;
using Core.Data;
using Core.Actors.Vehicles;
using Core.Events;
using Core.Sim.Systems;
using Core.Utils;

namespace GGT.Recovery.States {
    // Build-mode commands, part 1: CMD_Build_SetVariation / _Colour / _Wallpaper / _Blockers.
    // Translated from the annotated ISIL (+ Ghidra pseudocode) of GameAssembly.dll.
    public static class RestoredBuildCmd {
        const string SETVAR = "Core.Commands.CMD_Build_SetVariation";
        const string COLOUR = "Core.Commands.CMD_Build_Colour";
        const string WALLPAPER = "Core.Commands.CMD_Build_Wallpaper";
        const string BLOCKERS = "Core.Commands.CMD_Build_Blockers";
        const string DELETE = "Core.Commands.CMD_Build_Delete";
        const string TERRAIN = "Core.Commands.CMD_Build_Terrain";
        const string EDITZONE = "Core.Commands.CMD_Build_EditZone";
        const string MOVE = "Core.Commands.CMD_Build_Move";
        const string PLACEDOCK = "Core.Commands.CMD_Build_PlaceDockable";

        // Compact int encoding inlined by the game's serializer: -1..253 as one byte (value + 1), else 0xFF + int.
        internal static void WriteCompactInt(BinaryWriter a_writer, int a_value) {
            if (a_value >= -1 && a_value < 254) {
                a_writer.Write((byte)(a_value + 1));
            } else {
                a_writer.Write((byte)0xFF);
                a_writer.Write(a_value);
            }
        }

        internal static int ReadCompactInt(BinaryReader a_reader) {
            int value = a_reader.ReadByte() - 1;
            if (value == 254) value = a_reader.ReadInt32();
            return value;
        }

        // ActorManager.TryGetActor inlined natively (Instance static read + m_actors.TryGetValue).
        internal static bool TryGetActorInline(int a_id, out Actor a_actor) =>
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_id, out a_actor);

        // ---------------- CMD_Build_SetVariation (MsgType 35) ----------------

        [Restores(SETVAR, "Run")]
        public static void SetVariation_Run(int a_playerId, int a_target, int a_variationIndex) {
            using (CommandPool<CMD_Build_SetVariation>.Get(a_playerId, out CMD_Build_SetVariation command)) {
                command.Target = a_target;
                command.VariationIndex = a_variationIndex;
                command.Execute();
            }
        }

        [Restores(SETVAR, "SerializeInternal")]
        public static void SetVariation_SerializeInternal(CMD_Build_SetVariation self, ref SerializerNetworkWrite a_writer) {
            a_writer.BinaryWriter.Write(self.Target);
            a_writer.BinaryWriter.Write(self.VariationIndex);
        }

        [Restores(SETVAR, "DeserializeMessageInternal")]
        public static void SetVariation_DeserializeMessageInternal(CMD_Build_SetVariation self, ref SerializerNetworkRead a_reader) {
            self.Target = a_reader.BinaryReader.ReadInt32();
            self.VariationIndex = a_reader.BinaryReader.ReadInt32();
        }

        [Restores(SETVAR, "ValidateInternal")]
        public static bool SetVariation_ValidateInternal(CMD_Build_SetVariation self) =>
            SingletonManager<ActorManager>.Instance.HasActor(self.Target, true);

        [Restores(SETVAR, "ExecuteInternal")]
        public static void SetVariation_ExecuteInternal(CMD_Build_SetVariation self) =>
            Core.Actors.Modules.VisualModule.VisualModeSelectable.TrySetIndex(self.Target, self.VariationIndex);

        [Restores(SETVAR, ".ctor")]
        public static void SetVariation_Ctor(CMD_Build_SetVariation self) { }

        // ---------------- CMD_Build_Colour (MsgType 37) ----------------

        [Restores(COLOUR, "Run")]
        public static void Colour_Run(int a_playerId, int a_target, ColourPalette a_palette, VisualSpiceBind.SpiceBindMapping a_mapping) {
            using (CommandPool<CMD_Build_Colour>.Get(a_playerId, out CMD_Build_Colour command)) {
                command.Target = a_target;
                command.Palette = a_palette;
                command.Mapping = a_mapping;
                command.Execute();
            }
        }

        [Restores(COLOUR, "SerializeInternal")]
        public static void Colour_SerializeInternal(CMD_Build_Colour self, ref SerializerNetworkWrite a_writer) {
            WriteCompactInt(a_writer.BinaryWriter, self.Target);
            BinaryExtensions.WriteEnum(a_writer.BinaryWriter, self.Mapping);
            self.Palette.Serialize(a_writer);
        }

        [Restores(COLOUR, "DeserializeMessageInternal")]
        public static void Colour_DeserializeMessageInternal(CMD_Build_Colour self, ref SerializerNetworkRead a_reader) {
            self.Target = ReadCompactInt(a_reader.BinaryReader);
            self.Mapping = BinaryExtensions.ReadEnum<VisualSpiceBind.SpiceBindMapping>(a_reader.BinaryReader);
            self.Palette.Serialize(a_reader);
        }

        [Restores(COLOUR, "ValidateInternal")]
        public static bool Colour_ValidateInternal(CMD_Build_Colour self) {
            if (!SingletonManager<ActorManager>.Instance.HasActor(self.Target, true)) return false;
            return self.Palette.IsValid;
        }

        [Restores(COLOUR, "ExecuteInternal")]
        public static void Colour_ExecuteInternal(CMD_Build_Colour self) {
            if (CustomisationComponent.SetColourPalette(self.Target, self.Palette, self.Mapping)) {
                Singleton<AchievementStats>.Instance.AddValue(self.PlayerId, AchievementStatUnlock.ECode.PAINT_OBJECT, 1, 1);
            }
        }

        [Restores(COLOUR, ".ctor")]
        public static void Colour_Ctor(CMD_Build_Colour self) { }

        // ---------------- CMD_Build_Wallpaper (MsgType 38) ----------------

        [Restores(WALLPAPER, "Run")]
        public static void Wallpaper_Run(int a_playerId, int a_target, WallpaperSO a_wallpaper, VisualSpiceBind.SpiceBindMapping a_mapping) {
            using (CommandPool<CMD_Build_Wallpaper>.Get(a_playerId, out CMD_Build_Wallpaper command)) {
                command.Target = a_target;
                command.Wallpaper = a_wallpaper;
                command.Mapping = a_mapping;
                command.Execute();
            }
        }

        [Restores(WALLPAPER, "SerializeInternal")]
        public static void Wallpaper_SerializeInternal(CMD_Build_Wallpaper self, ref SerializerNetworkWrite a_writer) {
            WriteCompactInt(a_writer.BinaryWriter, self.Target);
            BinaryExtensions.WriteSO(a_writer.BinaryWriter, self.Wallpaper);
            BinaryExtensions.WriteEnum(a_writer.BinaryWriter, self.Mapping);
        }

        // BinaryExtensions.ReadSO<WallpaperSO> inlined: ReadInt32 then AssetManager.GetSOByNetworkIndex(index, null).
        [Restores(WALLPAPER, "DeserializeMessageInternal")]
        public static void Wallpaper_DeserializeMessageInternal(CMD_Build_Wallpaper self, ref SerializerNetworkRead a_reader) {
            self.Target = ReadCompactInt(a_reader.BinaryReader);
            int index = a_reader.BinaryReader.ReadInt32();
            self.Wallpaper = SingletonManager<Core.Assets.AssetManager>.Instance.GetSOByNetworkIndex<WallpaperSO>(index, null);
            self.Mapping = BinaryExtensions.ReadEnum<VisualSpiceBind.SpiceBindMapping>(a_reader.BinaryReader);
        }

        [Restores(WALLPAPER, "ValidateInternal")]
        public static bool Wallpaper_ValidateInternal(CMD_Build_Wallpaper self) =>
            SingletonManager<ActorManager>.Instance.HasActor(self.Target, true);

        [Restores(WALLPAPER, "ExecuteInternal")]
        public static void Wallpaper_ExecuteInternal(CMD_Build_Wallpaper self) =>
            CustomisationComponent.SetWallpaper(self.Target, self.Wallpaper, self.Mapping);

        [Restores(WALLPAPER, ".ctor")]
        public static void Wallpaper_Ctor(CMD_Build_Wallpaper self) { }

        // ---------------- CMD_Build_Blockers (MsgType 43) ----------------

        [Restores(BLOCKERS, "Run")]
        public static bool Blockers_Run(int a_playerId, int a_zoneId) {
            using (CommandPool<CMD_Build_Blockers>.Get(a_playerId, out CMD_Build_Blockers command)) {
                command.ZoneId = a_zoneId;
                return command.Execute();
            }
        }

        [Restores(BLOCKERS, "SerializeInternal")]
        public static void Blockers_SerializeInternal(CMD_Build_Blockers self, ref SerializerNetworkWrite a_writer) =>
            a_writer.BinaryWriter.Write(self.ZoneId);

        [Restores(BLOCKERS, "DeserializeMessageInternal")]
        public static void Blockers_DeserializeMessageInternal(CMD_Build_Blockers self, ref SerializerNetworkRead a_reader) =>
            self.ZoneId = a_reader.BinaryReader.ReadInt32();

        [Restores(BLOCKERS, "ExecuteInternal")]
        public static void Blockers_ExecuteInternal(CMD_Build_Blockers self) =>
            CMD_Build_Blockers.RemoveBlockerZone(self.ZoneId);

        [Restores(BLOCKERS, "CanExecute")]
        public static bool Blockers_CanExecute(CMD_Build_Blockers self) {
            if (!TryGetActorInline(self.ZoneId, out Actor actor)) return false;
            if (!(actor.ActorType is ZonedPropActorType zoneType)) return false;
            if (SingletonManager<ActorManager>.Instance.IsAwaitingDestruction(self.ZoneId)) return false;
            if (actor.ActorType.GetModule<ZoneBlockerModule>() == null) return false; // HasModule<T>() inlined
            if (!CMD_Build_Blockers.CanUnlockZone(self.ZoneId)) return false;
            int cost = SandboxModeHelper.IsSandboxMode ? 0 : zoneType.m_placementCost;
            return GameData_Coins.CanAfford(cost);
        }

        [Restores(BLOCKERS, "CanUnlockZone")]
        public static bool Blockers_CanUnlockZone(int a_actorId) {
            if (a_actorId <= 0) return false;
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData<ZoneBlockerCache>(out ZoneBlockerCache cache);
            if (ZoneBlockerCache.__f_m_buildMenuBlockersDirty(cache)) cache.RebuildAvailableMenuBlockers();
            return ZoneBlockerCache.__f_m_availableBuildMenuBlockers(cache).Contains(a_actorId);
        }

        [Restores(BLOCKERS, "RemoveBlockerZone")]
        public static void Blockers_RemoveBlockerZone(int a_zoneId) {
            if (TryGetActorInline(a_zoneId, out Actor actor) && actor.ActorType is ZonedPropActorType zoneType
                && !DebugOptions.IgnoreBuildingCosts) {
                GameData_Coins.AddCoins(-(SandboxModeHelper.IsSandboxMode ? 0 : zoneType.m_placementCost));
            }
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData<ZoneBlockerCache>(out ZoneBlockerCache cache);
            if (cache is ZoneBlockerCache.Host host) host.RemoveZoneBlocker(a_zoneId);
        }

        [Restores(BLOCKERS, ".ctor")]
        public static void Blockers_Ctor(CMD_Build_Blockers self) { }

        // ---------------- CMD_Build_Delete (MsgType 41) ----------------

        [Restores(DELETE, "Run")]
        public static void Delete_Run(int a_playerId, int a_actorId) {
            using (CommandPool<CMD_Build_Delete>.Get(a_playerId, out CMD_Build_Delete command)) {
                command.ActorId = a_actorId;
                command.Execute();
            }
        }

        [Restores(DELETE, "SerializeInternal")]
        public static void Delete_SerializeInternal(CMD_Build_Delete self, ref SerializerNetworkWrite a_writer) =>
            WriteCompactInt(a_writer.BinaryWriter, self.ActorId);

        [Restores(DELETE, "DeserializeMessageInternal")]
        public static void Delete_DeserializeMessageInternal(CMD_Build_Delete self, ref SerializerNetworkRead a_reader) =>
            self.ActorId = ReadCompactInt(a_reader.BinaryReader);

        // Only players (ids 1..4) may delete.
        [Restores(DELETE, "ValidateInternal")]
        public static bool Delete_ValidateInternal(CMD_Build_Delete self) {
            if (self.PlayerId < 1 || self.PlayerId > 4) return false;
            return SingletonManager<ActorManager>.Instance.HasActor(self.ActorId, true);
        }

        // DeleteProp / DeleteDockable are inlined natively (same code).
        [Restores(DELETE, "ExecuteInternal")]
        public static void Delete_ExecuteInternal(CMD_Build_Delete self) {
            if (!TryGetActorInline(self.ActorId, out Actor actor)) return;
            if (!PropModifyUtils.CanDelete(self.PlayerId, self.ActorId)) return;
            ActorType displayedType = null;
            ActorType type = actor.ActorType;
            if (type != null) {
                if (type is PropActorType || type is ConstructionActorType) {
                    CMD_Build_Delete.DeleteProp(self.PlayerId, actor, out displayedType);
                } else if (type is DockableActorType) {
                    CMD_Build_Delete.DeleteDockable(actor, out displayedType);
                }
            }
            SingletonManager<ActorManager>.Instance.DeleteActor(actor.Id);
        }

        [Restores(DELETE, "DeleteDockable")]
        public static void Delete_DeleteDockable(Actor a_actor, out ActorType a_displayedType) {
            a_displayedType = a_actor.ActorType;
            int dock = Actor.__f_m_parentId(a_actor);
            if (dock > 0 && DockModule.Component.Components.Has(dock)) {
                DockModule.Component.RemoveDockedItem(dock, a_actor.Id);
            }
        }

        // Props with a static (level) UID go back to the inventory instead of refunding coins.
        [Restores(DELETE, "DeleteProp")]
        public static void Delete_DeleteProp(int a_playerId, Actor a_actor, out ActorType a_displayedType) {
            ActorType type = a_actor.ActorType;
            a_displayedType = type;
            GameData_Coins.AddCoins(CMD_Build_Delete.CalculateRefund(a_actor.Id));
            if (type is PropActorType prop && Actor.__f_m_staticUID(a_actor).IsValid() && prop.m_appearsInInventory) {
                PropActorType.CollectProp(a_playerId, prop, 1);
            }
        }

        [Restores(DELETE, "CalculateRefund")]
        public static int Delete_CalculateRefund(int a_actorId) {
            if (!TryGetActorInline(a_actorId, out Actor actor)) return 0;
            ActorType type = actor.ActorType;
            if (type == null) return 0;
            if (type is ConstructionActorType) {
                if (ConstructionActorType.Component.Components.TryGet(a_actorId, out ConstructionActorType.Component construction)) {
                    type = construction.Target;
                }
                if (type == null) return 0;
            }
            if (!(type is PropActorType prop)) return 0;
            if (Actor.__f_m_staticUID(actor).IsValid()) return 0;
            float percentage = GlobalVars_Actions.Instance.DeleteBuildingCostReturnPercentage;
            int cost = SandboxModeHelper.IsSandboxMode ? 0 : prop.m_placementCost;
            return UnityEngine.Mathf.FloorToInt(cost * percentage);
        }

        [Restores(DELETE, ".ctor")]
        public static void Delete_Ctor(CMD_Build_Delete self) { }

        // ---------------- CMD_Build_Terrain (MsgType 36) ----------------

        [Restores(TERRAIN, "Run")]
        public static void Terrain_Run(int a_playerId, TerrainType a_terrain, int a_cellIndex) {
            using (CommandPool<CMD_Build_Terrain>.Get(a_playerId, out CMD_Build_Terrain command)) {
                command.Terrain = a_terrain;
                command.CellIndex = a_cellIndex;
                command.Execute();
            }
        }

        [Restores(TERRAIN, "SerializeInternal")]
        public static void Terrain_SerializeInternal(CMD_Build_Terrain self, ref SerializerNetworkWrite a_writer) {
            BinaryExtensions.WriteSO(a_writer.BinaryWriter, self.Terrain);
            a_writer.BinaryWriter.Write(self.CellIndex);
        }

        [Restores(TERRAIN, "DeserializeMessageInternal")]
        public static void Terrain_DeserializeMessageInternal(CMD_Build_Terrain self, ref SerializerNetworkRead a_reader) {
            self.Terrain = BinaryExtensions.ReadSO<TerrainType>(a_reader.BinaryReader);
            self.CellIndex = a_reader.BinaryReader.ReadInt32();
        }

        [Restores(TERRAIN, "ValidateInternal")]
        public static bool Terrain_ValidateInternal(CMD_Build_Terrain self) =>
            self.Terrain != null && self.CellIndex >= 0;

        [Restores(TERRAIN, "ExecuteInternal")]
        public static void Terrain_ExecuteInternal(CMD_Build_Terrain self) {
            if (!GridHelper.TryGetGrid(self.PlayerId, out GridManager.Grid grid)) return;
            if (self.CellIndex < 0 || self.CellIndex >= grid.TotalCells) return;
            GridCell cell = Grid2D<GridCell>.__f_m_cells(grid)[self.CellIndex];
            if (self.Terrain == cell.Terrain) return;
            if (!DebugOptions.IgnoreBuildingCosts) {
                if (!GameData_Coins.CanAfford(SandboxModeHelper.IsSandboxMode ? 0 : self.Terrain.m_placementCost)) return;
            }
            int cost = CMD_Build_Terrain.CalculateCost(self.PlayerId, self.CellIndex, self.Terrain);
            CoordinateCollection_Terrain collection = CMD_Build_Terrain.__f_m_coordCollection();
            collection.Clear();
            collection.Populate(self.Terrain);
            if (!collection.TestValidation(self.PlayerId, cell.Coordinates)) return;
            ActorUtils.ClearVegetation(cell);
            if (cell.Terrain.m_category == TerrainType.ECategory.Wall) {
                Singleton<AchievementStats>.Instance.AddValue(self.PlayerId, AchievementStatUnlock.ECode.REMOVE_CLIFF, 1, 1);
            }
            grid.SetCellTerrainType(self.Terrain, cell.Index, true, true);
            if (!DebugOptions.IgnoreBuildingCosts && cost != 0) GameData_Coins.AddCoins(cost);
        }

        // Returns (refund for the painted-over terrain) - (cost of the new terrain); 0 when the change is not possible.
        [Restores(TERRAIN, "CalculateCost")]
        public static int Terrain_CalculateCost(int a_ownerId, int a_cellIndex, TerrainType a_terrainType) {
            if (DebugOptions.IgnoreBuildingCosts) return 0;
            if (!GridHelper.TryGetGrid(a_ownerId, out GridManager.Grid grid)) return 0;
            if (a_cellIndex < 0 || a_cellIndex >= grid.TotalCells) return 0;
            GridCell cell = Grid2D<GridCell>.__f_m_cells(grid)[a_cellIndex];
            if (cell.Terrain == a_terrainType) return 0;
            if (!GameData_Coins.CanAfford(SandboxModeHelper.IsSandboxMode ? 0 : a_terrainType.m_placementCost)) return 0;
            CoordinateCollection_Terrain collection = CMD_Build_Terrain.__f_m_coordCollection();
            collection.Clear();
            collection.Populate(a_terrainType);
            if (!collection.TestValidation(a_ownerId, cell.Coordinates)) return 0;
            TerrainType current = cell.Terrain;
            TerrainType original = cell.LevelData.GetTerrainData(cell.Index);
            int refund = 0;
            if (!(current == original) && !SandboxModeHelper.IsSandboxMode) {
                refund = current.m_placementCost;
                if (refund != 0) {
                    refund = UnityEngine.Mathf.FloorToInt(refund * GlobalVars_Actions.Instance.DeleteTerrainCostReturnPercentage);
                }
            }
            return refund - (SandboxModeHelper.IsSandboxMode ? 0 : a_terrainType.m_placementCost);
        }

        [Restores(TERRAIN, ".ctor")]
        public static void Terrain_Ctor(CMD_Build_Terrain self) { }

        [Restores(TERRAIN, ".cctor")]
        public static void Terrain_Cctor() {
            CMD_Build_Terrain.__f_m_coordCollection() = new CoordinateCollection_Terrain();
        }

        // ---------------- CMD_Build_EditZone (MsgType 39) ----------------

        [Restores(EDITZONE, "Run")]
        public static void EditZone_Run(int a_playerId, int a_zoneId, int a_cellIndex, bool a_isAdd) {
            using (CommandPool<CMD_Build_EditZone>.Get(a_playerId, out CMD_Build_EditZone command)) {
                command.ZoneId = a_zoneId;
                command.CellIndex = a_cellIndex;
                command.IsAdd = a_isAdd;
                command.Execute();
            }
        }

        [Restores(EDITZONE, "SerializeInternal")]
        public static void EditZone_SerializeInternal(CMD_Build_EditZone self, ref SerializerNetworkWrite a_writer) {
            WriteCompactInt(a_writer.BinaryWriter, self.ZoneId);
            WriteCompactInt(a_writer.BinaryWriter, self.CellIndex);
            a_writer.BinaryWriter.Write(self.IsAdd);
        }

        [Restores(EDITZONE, "DeserializeMessageInternal")]
        public static void EditZone_DeserializeMessageInternal(CMD_Build_EditZone self, ref SerializerNetworkRead a_reader) {
            self.ZoneId = ReadCompactInt(a_reader.BinaryReader);
            self.CellIndex = ReadCompactInt(a_reader.BinaryReader);
            self.IsAdd = a_reader.BinaryReader.ReadBoolean();
        }

        [Restores(EDITZONE, "ValidateInternal")]
        public static bool EditZone_ValidateInternal(CMD_Build_EditZone self) =>
            SingletonManager<ActorManager>.Instance.HasActor(self.ZoneId, true);

        // TryAddCell and Grid2D.SetCellDirty are inlined natively.
        [Restores(EDITZONE, "ExecuteInternal")]
        public static void EditZone_ExecuteInternal(CMD_Build_EditZone self) {
            if (!PositionModule.Component.Components.TryGet(self.ZoneId, out PositionModule.Component posC)) return;
            GridManager.Grid grid = posC.GetGridRef();
            if (grid == null) return;
            if (self.CellIndex < 0 || self.CellIndex >= grid.TotalCells) return;
            GridCell cell = Grid2D<GridCell>.__f_m_cells(grid)[self.CellIndex];
            FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(self.ZoneId);
            bool modified = self.IsAdd
                ? CMD_Build_EditZone.TryAddCell(self.ZoneId, grid, ref footprintC, ref cell, out _)
                : CMD_Build_EditZone.TryRemoveCell(self.ZoneId, grid, ref footprintC, ref cell, out _);
            if (!modified) return;
            bool isAdd = false;
            if (SingletonManager<ActorManager>.Instance.TryGetNonDestroyedActor(self.ZoneId, out Actor _)) {
                footprintC.Commit(true);
                isAdd = self.IsAdd;
            }
            grid.DirtyCells.Add(new Grid2D<GridCell>.CellUpdateInfo { Index = cell.Index, UpdateMode = Grid2D<GridCell>.UpdateCellMode.NO_PATHING });
            ZoneUtils.OnZoneCellModified_HOST(self.ZoneId, grid, self.CellIndex, isAdd);
        }

        [Restores(EDITZONE, "TryAddCell")]
        public static bool EditZone_TryAddCell(int a_actorId, GridManager.Grid a_grid, ref FootprintModule.Component a_footprintC, ref GridCell a_cell, out ZonePlacementUtils.EFailReason a_failReason) {
            a_failReason = default;
            if (!ZonePlacementUtils.CanAddCell(a_actorId, ref a_cell, out a_failReason)) return false;
            if (!(SingletonManager<ActorManager>.Instance.GetActorType(a_actorId) is ZonedPropActorType)) return false;
            a_footprintC.AddToCustomFootprint(a_cell.Coordinates);
            SingletonManager<GridManager>.Instance.InsertZoneIntoCell(a_grid, a_actorId, ref a_cell);
            GameData_Coins.AddCoins(-CMD_Build_EditZone.CalculateCost(a_actorId, a_cell.Index, true));
            return true;
        }

        // Removing the last cell destroys the zone and its anchor; the last cell of a ghosted (unbuilt) anchor cannot be removed.
        [Restores(EDITZONE, "TryRemoveCell")]
        public static bool EditZone_TryRemoveCell(int a_actorId, GridManager.Grid a_grid, ref FootprintModule.Component a_footprintC, ref GridCell a_cell, out ZonePlacementUtils.EFailReason a_failReason) {
            a_failReason = default;
            if (!ZonePlacementUtils.CanRemoveCell(a_actorId, ref a_cell, out a_failReason)) return false;
            if (!(SingletonManager<ActorManager>.Instance.GetActorType(a_actorId) is ZonedPropActorType)) return false;
            if (a_footprintC.Footprint.Count == 1) {
                if (!ZoneUtils.TryGetZoneAnchor(a_actorId, out int anchor)) return false;
                if (GhostingModule.Component.Components.Has(anchor)) return false;
            }
            a_footprintC.RemoveFromCustomFootprint(a_cell.Coordinates);
            SingletonManager<GridManager>.Instance.RemoveZoneFromCell(a_grid, a_actorId, ref a_cell);
            if (a_footprintC.Footprint.Count == 0 && TryGetActorInline(a_actorId, out Actor _)) {
                if (!ZoneUtils.TryGetZoneAnchor(a_actorId, out int zoneAnchor)) {
                    Log.Error(string.Format("Unable to find anchor for {0}", a_actorId));
                } else {
                    SingletonManager<ActorManager>.Instance.DestroyActor(zoneAnchor, false);
                }
                SingletonManager<ActorManager>.Instance.DestroyActor(a_actorId, false);
            }
            GameData_Coins.AddCoins(CMD_Build_EditZone.CalculateCost(a_actorId, a_cell.Index, false));
            return true;
        }

        // Cost per tile; removing the very last cell refunds the zone anchor's placement cost instead.
        [Restores(EDITZONE, "CalculateCost")]
        public static int EditZone_CalculateCost(int a_zoneId, int a_cellIndex, bool a_isAdd) {
            if (DebugOptions.IgnoreBuildingCosts) return 0;
            if (!(SingletonManager<ActorManager>.Instance.GetActorType(a_zoneId) is ZonedPropActorType zoneType)) return 0;
            if (!a_isAdd) {
                if (!FootprintModule.Component.Components.TryGet(a_zoneId, out FootprintModule.Component footprintC)) return 0;
                if (!PositionModule.Component.Components.TryGet(a_zoneId, out PositionModule.Component posC)) return 0;
                if (!posC.GetGridRef().TryGetCellAtIndex(a_cellIndex, out GridCell cell)) return 0;
                if (footprintC.Footprint.Count == 1 && footprintC.Footprint[0] == cell.Coordinates) {
                    PropActorType anchor = zoneType.ZoneAnchor;
                    if (SandboxModeHelper.IsSandboxMode) return 0;
                    return anchor.m_placementCost;
                }
            }
            return DataSourceValue<int>.GetOrElse(zoneType.CostPerTile, 0);
        }

        [Restores(EDITZONE, ".ctor")]
        public static void EditZone_Ctor(CMD_Build_EditZone self) { }

        // ---------------- CMD_Build_Move (MsgType 40) ----------------

        [Restores(MOVE, "Run")]
        public static void Move_Run(int a_playerId, int a_actorId, int a_cellIndex, int a_rotation, int a_variation) {
            using (CommandPool<CMD_Build_Move>.Get(a_playerId, out CMD_Build_Move command)) {
                command.ActorId = a_actorId;
                command.CellIndex = a_cellIndex;
                command.Rotation = a_rotation;
                command.Variation = a_variation;
                command.Execute();
            }
        }

        [Restores(MOVE, "SerializeInternal")]
        public static void Move_SerializeInternal(CMD_Build_Move self, ref SerializerNetworkWrite a_writer) {
            WriteCompactInt(a_writer.BinaryWriter, self.ActorId);
            WriteCompactInt(a_writer.BinaryWriter, self.CellIndex);
            WriteCompactInt(a_writer.BinaryWriter, self.Rotation);
            WriteCompactInt(a_writer.BinaryWriter, self.Variation);
        }

        [Restores(MOVE, "DeserializeMessageInternal")]
        public static void Move_DeserializeMessageInternal(CMD_Build_Move self, ref SerializerNetworkRead a_reader) {
            self.ActorId = ReadCompactInt(a_reader.BinaryReader);
            self.CellIndex = ReadCompactInt(a_reader.BinaryReader);
            self.Rotation = ReadCompactInt(a_reader.BinaryReader);
            self.Variation = ReadCompactInt(a_reader.BinaryReader);
        }

        [Restores(MOVE, "ValidateInternal")]
        public static bool Move_ValidateInternal(CMD_Build_Move self) =>
            SingletonManager<ActorManager>.Instance.HasActor(self.ActorId, true);

        // The target cell is looked up on the moving player's grid (PositionModule of PlayerId).
        [Restores(MOVE, "CanExecute")]
        public static bool Move_CanExecute(CMD_Build_Move self) {
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData<ActorInfoRuntimeData>(out ActorInfoRuntimeData info);
            if (info.IsInUseByPlayer(self.ActorId)) return false;
            if (!TryGetActorInline(self.ActorId, out Actor actor)) return false;
            ActorType type = actor.ActorType;
            if (!(type is PropActorType) && !(type is ConstructionActorType)) return false;
            if (!PositionModule.Component.Components.TryGet(self.PlayerId, out PositionModule.Component playerPosC)) return false;
            if (!playerPosC.GetGridRef().TryGetCellAtIndex(self.CellIndex, out GridCell cell)) return false;
            CoordinateCollection_ActorMove collection = CMD_Build_Move.__f_s_collection();
            collection.Clear();
            collection.Rotation = self.Rotation;
            collection.Populate(actor.ActorType, self.ActorId);
            return collection.TestValidation(self.PlayerId, cell.Coordinates);
        }

        // ResampleHeight is inlined natively.
        [Restores(MOVE, "ExecuteInternal")]
        public static void Move_ExecuteInternal(CMD_Build_Move self) {
            if (!TryGetActorInline(self.ActorId, out Actor actor)) return;
            ActorType type = actor.ActorType;
            if (!(type is PropActorType) && !(type is ConstructionActorType)) return;
            if (!PositionModule.Component.Components.TryGet(self.ActorId, out PositionModule.Component posC)) return;
            GridManager.Grid grid = posC.GetGridRef();
            if (grid == null) return;
            if (self.CellIndex < 0 || self.CellIndex >= grid.TotalCells) return;
            GridCell cell = Grid2D<GridCell>.__f_m_cells(grid)[self.CellIndex];
            PropActorType prop = actor.ActorType as PropActorType;
            if (prop != null) prop.ClearTerrainPlacement(self.ActorId, true);
            int vehicle = VehicleSystem.Instance.GetVehicleAtGarageOrDriveway(self.ActorId, true);
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> dockedVehicles)) {
                VehicleDockUtils.GetVehicleAtDockRecursive(self.ActorId, ref dockedVehicles);
                FluxOp_GenericTouchSquish squish = new FluxOp_GenericTouchSquish();
                squish.Init(0f);
                FluxSystem.DoFlux(squish, self.ActorId, false, false);
                if (FootprintModule.Component.Components.TryGet(self.ActorId, out FootprintModule.Component footprintC)
                    && footprintC.LocalRotation != self.Rotation) {
                    ActorUtils.SetRotation(self.ActorId, self.Rotation, false);
                }
                if (self.Variation != -1) VisualModule.VisualModeSelectable.TrySetIndex(self.ActorId, self.Variation);
                PositionModule.Component.LevelPosition oldPosition = PositionModule.Component.__f_m_levelPosition(ref posC);
                PositionModule.Component.LevelPosition newPosition =
                    new PositionModule.Component.LevelPosition(cell.WorldPosition, PositionModule.Component.LevelPosition.__f_m_level(ref oldPosition));
                PositionModule.Component.SetPosition(self.ActorId, newPosition, true, true, true);
                if (prop != null) prop.RefreshTerrainPlacement(self.ActorId, true);
                CMD_Build_Move.ResampleHeight(actor);
                CMD_Build_Move.OnActorPlaced(self.ActorId, oldPosition, newPosition, self.PlayerId);
                ActorUtils.TryReplace(self.ActorId, out int _);
                if (dockedVehicles.Count > 0) {
                    foreach (int dock in dockedVehicles) VehicleDockUtils.PositionDockedVehicle(dock, false);
                }
                if (vehicle > 0) {
                    if (GarageModule.Component.Components.TryGetInChildren(self.ActorId, out GarageModule.Component garageC, out int _)
                        && VehicleModule.Component.Components.TryGet(vehicle, out VehicleModule.Component vehicleC)) {
                        VehicleSystem.ReturnVehicleToGarage(ref vehicleC, ref garageC);
                    }
                }
            }
        }

        [Restores(MOVE, "ResampleHeight")]
        public static void Move_ResampleHeight(Actor a_actor) {
            if (!a_actor.ActorType.SampleY) return;
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_actor.Id);
            posC.ResampleY(false);
            PositionModule.Component.SetPosition(a_actor.Id, PositionModule.Component.__f_m_levelPosition(ref posC), true, false, true);
        }

        [Restores(MOVE, "OnActorPlaced")]
        public static void Move_OnActorPlaced(int a_actorId, PositionModule.Component.LevelPosition a_oldPosition, PositionModule.Component.LevelPosition a_newPosition, int a_playerId) {
            DisabledActors.SetActions(a_actorId, false, true);
            GridManager gridManager = SingletonManager<GridManager>.Instance;
            if (gridManager.HasColliderShapes(a_actorId) || SingletonManager<GridManager>.Instance.HasFootprintColliderShapes(a_actorId)) {
                SingletonManager<GridManager>.Instance.m_bootFootprintActorId = a_actorId;
            }
            if (!a_oldPosition.Equals(a_newPosition)) {
                TryGetActorInline(a_actorId, out Actor actor);
                ActionKnowledgeSystem.__f_m_data(ActionKnowledgeSystem.Instance).UpdateRequired.Add(actor.Id);
            }
            CMD_Build_Move.TriggerPropMoved(a_actorId, a_newPosition);
        }

        // Raises GlobalEvents.OnPropMoved for the actor and, recursively, for its children.
        [Restores(MOVE, "TriggerPropMoved")]
        public static void Move_TriggerPropMoved(int a_actorId, PositionModule.Component.LevelPosition a_newPosition) {
            if (!TryGetActorInline(a_actorId, out Actor actor)) return;
            ActorType type = actor.ActorType;
            if (type == null) return;
            if (!(type is ModuleActorType) && !(type is PropActorType)) return;
            GlobalEvents.OnPropMoved?.Invoke(a_actorId, a_newPosition);
            foreach (int child in Actor.__f_m_children(actor)) {
                if (PositionModule.Component.Components.TryGet(child, out PositionModule.Component childPosC)) {
                    CMD_Build_Move.TriggerPropMoved(child, PositionModule.Component.__f_m_levelPosition(ref childPosC));
                }
            }
        }

        [Restores(MOVE, ".ctor")]
        public static void Move_Ctor(CMD_Build_Move self) { }

        [Restores(MOVE, ".cctor")]
        public static void Move_Cctor() {
            CMD_Build_Move.__f_s_collection() = new CoordinateCollection_ActorMove();
        }

        // ---------------- CMD_Build_PlaceDockable (MsgType 42) ----------------

        [Restores(PLACEDOCK, "Run")]
        public static void PlaceDockable_Run(int a_playerId, int a_existingId, DockableActorType a_type, int a_prevDock, int a_targetDock, int a_targetDockIndex, UnityEngine.Vector3 a_position, int a_rotation, int a_variation, Dictionary<VisualSpiceBind.SpiceBindMapping, CustomisationComponent.Data> a_customisationData) {
            using (CommandPool<CMD_Build_PlaceDockable>.Get(a_playerId, out CMD_Build_PlaceDockable command)) {
                command.ExistingActorId = a_existingId;
                command.Type = a_type;
                command.PrevDock = a_prevDock;
                command.TargetDock = a_targetDock;
                command.TargetDockIndex = a_targetDockIndex;
                command.Position = a_position;
                command.Rotation = a_rotation;
                command.Variation = a_variation;
                command.Customisation = a_customisationData ?? new Dictionary<VisualSpiceBind.SpiceBindMapping, CustomisationComponent.Data>();
                command.Execute();
            }
        }

        // approx: native caches these two delegates in CMD_Build_PlaceDockable.<>c (<>9__12_0 / <>9__13_0); both bodies are identical.
        static readonly Serializer.ActionRefT<VisualSpiceBind.SpiceBindMapping, CustomisationComponent.Data> s_dockCustomisationEntry = DockCustomisationEntry;

        static void DockCustomisationEntry(ref VisualSpiceBind.SpiceBindMapping a_key, ref CustomisationComponent.Data a_value, Serializer a_serializer) {
            a_serializer.AddEnum(0, ref a_key, default(VisualSpiceBind.SpiceBindMapping));
            a_serializer.AddChildSerialize(0, ref a_value);
        }

        [Restores(PLACEDOCK, "SerializeInternal")]
        public static void PlaceDockable_SerializeInternal(CMD_Build_PlaceDockable self, ref SerializerNetworkWrite a_writer) {
            BinaryWriter writer = a_writer.BinaryWriter;
            writer.Write(self.ExistingActorId);
            BinaryExtensions.WriteSO(a_writer.BinaryWriter, self.Type);
            a_writer.BinaryWriter.Write(self.PrevDock);
            a_writer.BinaryWriter.Write(self.TargetDock);
            WriteCompactInt(a_writer.BinaryWriter, self.TargetDockIndex);
            UnityEngine.Vector3 zero = UnityEngine.Vector3.zero; // AddVec3 inlined
            a_writer.AddInternalFloat(0, ref self.Position.x, zero.x);
            a_writer.AddInternalFloat(0, ref self.Position.y, zero.y);
            a_writer.AddInternalFloat(0, ref self.Position.z, zero.z);
            a_writer.BinaryWriter.Write(self.Rotation);
            a_writer.BinaryWriter.Write(self.Variation);
            a_writer.AddDictionary(0, ref self.Customisation, new Dictionary<VisualSpiceBind.SpiceBindMapping, CustomisationComponent.Data>(), s_dockCustomisationEntry);
        }

        [Restores(PLACEDOCK, "DeserializeMessageInternal")]
        public static void PlaceDockable_DeserializeMessageInternal(CMD_Build_PlaceDockable self, ref SerializerNetworkRead a_reader) {
            self.ExistingActorId = a_reader.BinaryReader.ReadInt32();
            int typeIndex = a_reader.BinaryReader.ReadInt32();
            self.Type = SingletonManager<Core.Assets.AssetManager>.Instance.GetSOByNetworkIndex<DockableActorType>(typeIndex, null);
            self.PrevDock = a_reader.BinaryReader.ReadInt32();
            self.TargetDock = a_reader.BinaryReader.ReadInt32();
            self.TargetDockIndex = ReadCompactInt(a_reader.BinaryReader);
            UnityEngine.Vector3 zero = UnityEngine.Vector3.zero; // AddVec3 inlined
            a_reader.AddInternalFloat(0, ref self.Position.x, zero.x);
            a_reader.AddInternalFloat(0, ref self.Position.y, zero.y);
            a_reader.AddInternalFloat(0, ref self.Position.z, zero.z);
            self.Rotation = a_reader.BinaryReader.ReadInt32();
            self.Variation = a_reader.BinaryReader.ReadInt32();
            a_reader.AddDictionary(0, ref self.Customisation, new Dictionary<VisualSpiceBind.SpiceBindMapping, CustomisationComponent.Data>(), s_dockCustomisationEntry);
        }

        [Restores(PLACEDOCK, "ValidateInternal")]
        public static bool PlaceDockable_ValidateInternal(CMD_Build_PlaceDockable self) => self.Type != null;

        // Placing a new dockable (no existing actor) needs a free inventory quantity unless the type is unlimited (-1).
        [Restores(PLACEDOCK, "CanExecute")]
        public static bool PlaceDockable_CanExecute(CMD_Build_PlaceDockable self) {
            if (self.ExistingActorId > 0) return true;
            (int, int) quantity = PropPlacementUtils.GetAvailableQuantity(self.Type);
            if (DebugOptions.IgnoreBuildLimits) return true;
            if (quantity.Item2 == -1) return true;
            return quantity.Item1 + 1 <= quantity.Item2;
        }

        [Restores(PLACEDOCK, "DoAchievements")]
        public static void PlaceDockable_DoAchievements(int a_playerId, int a_actor) {
            GlobalVariableManager.Get<GlobalVars_Achievements>();
            Singleton<AchievementStats>.Instance.AddValue(a_playerId, AchievementStatUnlock.ECode.BUILD_DOCKABLE, a_actor, 1);
        }

        [Restores(PLACEDOCK, "CanPlace")]
        public static bool PlaceDockable_CanPlace(int a_playerId, DockableActorType a_type, int a_rotation, UnityEngine.Vector3 a_position, int a_existingActor, int a_targetDock, int a_targetDockIndex) {
            if (a_targetDock > 0 && a_targetDockIndex >= 0) {
                return CMD_Build_PlaceDockable.CanPlaceInDock(a_existingActor, a_type, a_rotation, a_targetDock, a_targetDockIndex);
            }
            return CMD_Build_PlaceDockable.CanPlaceOnFloor(a_playerId, a_type, a_position);
        }

        [Restores(PLACEDOCK, "CanPlaceInDock")]
        public static bool PlaceDockable_CanPlaceInDock(int a_existingActor, DockableActorType a_actorType, int a_rotation, int a_targetDock, int a_targetDockIndex) {
            if (a_targetDock <= 0 || a_targetDockIndex < 0) return false;
            if (!DockModule.Component.Components.TryGet(a_targetDock, out DockModule.Component dockC)) return false;
            if (!PositionModule.Component.Components.TryGet(a_targetDock, out PositionModule.Component _)) return false;
            UnityEngine.Vector3Int size = DockHelper.GetItemSizeInDock(a_actorType, a_rotation, dockC.ActorId);
            return dockC.Grid.CanAdd(size, a_targetDockIndex, a_existingActor);
        }

        [Restores(PLACEDOCK, "SetCustomisation")]
        public static void PlaceDockable_SetCustomisation(int a_newActorId, Dictionary<VisualSpiceBind.SpiceBindMapping, CustomisationComponent.Data> a_customisation) {
            if (!CustomisationComponent.TryGetComponent(a_newActorId, out CustomisationComponent customisationC)) return;
            if (a_customisation == null || a_customisation.Count == 0) return;
            customisationC.SetData(a_customisation);
            customisationC.Commit(true);
        }

        // a_rotation is a world rotation; docks of a non-zero DockType take it as is, otherwise it is made relative to the dock.
        [Restores(PLACEDOCK, "SetRotation")]
        public static void PlaceDockable_SetRotation(int a_dockable, int a_dock, int a_rotation) {
            if (!DockModule.Component.Components.TryGet(a_dock, out DockModule.Component dockC)) return;
            int dockRotation = PositionUtils.GetFootprintRotation(a_dock);
            if (dockC.Source.DockType != 0) {
                ActorUtils.SetRotation(a_dockable, a_rotation, true);
                return;
            }
            int relative = a_rotation - dockRotation;
            int rotation = ((1 - relative / 360) * 360 + relative) % 360;
            ActorUtils.SetRotation(a_dockable, rotation, true);
        }

        [Restores(PLACEDOCK, ".ctor")]
        public static void PlaceDockable_Ctor(CMD_Build_PlaceDockable self) { }
    }
}
