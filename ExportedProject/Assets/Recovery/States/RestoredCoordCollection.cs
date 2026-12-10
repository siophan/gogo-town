using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Placement;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Common;
using Core.Debugging;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Placement;
using UnityEngine;
using CellIcon = Core.UI.WorldSpace.PlacementCell.PlacementCellIcon;
using CellRule = Core.Actors.Types.PropActorType.CellTerrainRule;
using FootC = Core.Actors.Modules.FootprintModule.Component;
using PosC = Core.Actors.Modules.PositionModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using ActorCoordinates = Core.UI.WorldSpace.Placement.CoordinateCollection_ActorMove.ActorCoordinates;

namespace GGT.Recovery.States {
    // Placement coordinate collections (Core.UI.WorldSpace.Placement.CoordinateCollection and subclasses):
    // base validation chain, generic Populate/Clear, actor move/inspect/blocker-zone/terrain/zone collections.
    public static class RestoredCoordCollection {
        const string CC = "Core.UI.WorldSpace.Placement.CoordinateCollection";
        const string CC1 = "Core.UI.WorldSpace.Placement.CoordinateCollection`1";
        const string ACC1 = "Core.UI.WorldSpace.Placement.ActorCoordinateCollection`1";
        const string MOVE = "Core.UI.WorldSpace.Placement.CoordinateCollection_ActorMove";
        const string MOVE_AC = "Core.UI.WorldSpace.Placement.CoordinateCollection_ActorMove/ActorCoordinates";
        const string INSPECT = "Core.UI.WorldSpace.Placement.CoordinateCollection_ActorInspect";
        const string BLOCKER = "Core.UI.WorldSpace.Placement.CoordinateCollection_BlockerZone";
        const string TERRAIN = "Core.UI.WorldSpace.Placement.CoordinateCollection_Terrain";
        const string ZONES = "Core.UI.WorldSpace.Placement.CoordinateCollection_Zones";

        // ================= CoordinateCollection =================
        [Restores(CC, ".ctor")]
        public static void CC_Ctor(CoordinateCollection self) {
            self.AllCoordinates = new HashSet<Vector2Int>();
            self.RootCoordinates = new HashSet<Vector2Int>();
            self.RootFootprint = new HashSet<Vector2Int>();
        }

        [Restores(CC, "Clear")]
        public static void CC_Clear(CoordinateCollection self) {
            self.AllCoordinates.Clear();
            self.RootFootprint.Clear();
            self.RootCoordinates.Clear();
            self.ClearInternal();
        }

        [Restores(CC, "TestValidation")]
        public static bool CC_TestValidation(CoordinateCollection self, int a_ownerPlayer, Vector2Int a_position) {
            if (!GridHelper.TryGetGrid(a_ownerPlayer, out GridManager.Grid grid)) return false;
            if (!grid.TryGetCellAtCoord(a_position, out GridCell rootCell)) return false;
            foreach (Vector2Int offset in self.AllCoordinates) {
                if (!grid.TryGetCellAtCoord(rootCell.Coordinates + offset, out GridCell cell)) return false;
                if (!self.RefreshCell(a_ownerPlayer, rootCell, offset, cell, out bool _, out CellIcon _, out CellRule _)) return false;
            }
            return true;
        }

        // ================= CoordinateCollection<T> =================
        // Native .ctor only chains to CoordinateCollection..ctor.
        [Restores(CC1, ".ctor")]
        public static void CC1_Ctor<T>(CoordinateCollection<T> self) { }

        [Restores(CC1, "Populate")]
        public static void CC1_Populate<T>(CoordinateCollection<T> self, T a_value) {
            self.Source = a_value;
            self.PopulateInternal();
        }

        [Restores(CC1, "ClearInternal")]
        public static void CC1_ClearInternal<T>(CoordinateCollection<T> self) {
            self.Source = default;
        }

        // ================= ActorCoordinateCollection<T> =================
        // Native .ctor only chains to CoordinateCollection..ctor.
        [Restores(ACC1, ".ctor")]
        public static void ACC1_Ctor<T>(ActorCoordinateCollection<T> self) { }

        [Restores(ACC1, "Populate")]
        public static void ACC1_Populate<T>(ActorCoordinateCollection<T> self, T a_value, int a_sourceActor) {
            self.ActorId = a_sourceActor;
            ((CoordinateCollection<T>)self).Populate(a_value);
        }

        [Restores(ACC1, "ClearInternal")]
        public static void ACC1_ClearInternal<T>(ActorCoordinateCollection<T> self) {
            // base.ClearInternal(), inlined.
            self.Source = default;
            self.ActorId = -1;
        }

        // ================= CoordinateCollection_ActorMove =================
        [Restores(MOVE, ".ctor")]
        public static void Move_Ctor(CoordinateCollection_ActorMove self) {
            self.Coordinates = new List<ActorCoordinates>();
        }

        [Restores(MOVE, "ClearInternal")]
        public static void Move_ClearInternal(CoordinateCollection_ActorMove self) {
            self.Rotation = 0;
            self.Coordinates.Clear();
        }

        [Restores(MOVE, "PopulateInternal")]
        public static void Move_PopulateInternal(CoordinateCollection_ActorMove self) {
            self.RootCoordinates.Clear();
            self.Coordinates.Clear();
            self.AllCoordinates.Clear();
            using (ThreadSafeListPool<Vector2Int>.Get(out List<Vector2Int> footprint)) {
                if (!FootC.Components.TryGet(self.ActorId, out FootC footprintC)) {
                    FootprintModule module = self.Source.GetModule<FootprintModule>();
                    if (module != null) footprint = module.GetRotatedFootprint(self.Rotation);
                } else if (footprintC.LocalRotation == self.Rotation) {
                    footprint = footprintC.Footprint;
                } else {
                    FootC.GetFootprintWithRotation(self.ActorId, self.Rotation, ref footprint);
                }

                if (footprint == null) {
                    Log.Error((object)string.Format("Unable to build a footprint for {0} / {1}", self.ActorId, self.Source), (UnityEngine.Object)null);
                    self.RootCoordinates.Add(Vector2Int.zero);
                    self.AllCoordinates.Add(Vector2Int.zero);
                } else {
                    foreach (Vector2Int coordinate in footprint) {
                        self.RootCoordinates.Add(coordinate);
                        self.AllCoordinates.Add(coordinate);
                    }
                }

                self.RootFootprint = new HashSet<Vector2Int>(self.RootCoordinates);
                if (self.Source is PropActorType prop) {
                    prop.GetRuleCells(prop, ref self.RootCoordinates, ref self.AllCoordinates, self.Rotation);
                    // HasModule<SprinklerModule>(out sprinkler), inlined.
                    SprinklerModule sprinkler = prop.GetModule<SprinklerModule>();
                    if (sprinkler != null) {
                        // SprinklerModule.GetRuleCells(ref RootCoordinates, ref AllCoordinates, Rotation), inlined.
                        int rotation = self.Rotation;
                        Vector2Int[] cells = sprinkler.Cells;
                        for (int i = 0; i < cells.Length; i++) {
                            Vector2Int rotated = FootC.RotateCoordAround(cells[i], rotation, Vector2Int.zero);
                            self.RootCoordinates.Add(rotated);
                            self.AllCoordinates.Add(rotated);
                        }
                    }
                }
                self.CollateSubActors(self.Source, Vector2Int.zero, ref self.Coordinates, ref self.AllCoordinates);
            }
        }

        [Restores(MOVE, "RefreshCell")]
        public static bool Move_RefreshCell(CoordinateCollection_ActorMove self, int a_boundPlayerId, GridCell a_rootCell, Vector2Int a_offset,
            GridCell a_cellToCheck, out bool a_isOpen, out CellIcon a_cellIcon, out CellRule a_rule) {
            // new PotentialActorProxy(Source, Rotation, a_rootCell.ToLevelPosition(a_boundPlayerId), ActorId), inlined.
            PotentialActorProxy proxy = default;
            PotentialActorProxy.__f_m_type(ref proxy) = self.Source;
            PotentialActorProxy.__f_m_rotation(ref proxy) = self.Rotation;
            PotentialActorProxy.__f_m_position(ref proxy) = a_rootCell.ToLevelPosition(a_boundPlayerId);
            PotentialActorProxy.__bf_SourceActorId(ref proxy) = self.ActorId;

            a_isOpen = !self.RootFootprint.Contains(a_offset);
            a_cellIcon = CellIcon.NONE;
            a_rule = default;
            if (self.RootCoordinates.Contains(a_offset)) {
                if (self.Source is PropActorType prop) {
                    if (prop.AdditivePropTag == EAdditivePropTag.Wall
                        && !AdditiveProp.IsAtLeastOneCellWalkable(ref proxy, a_offset, out bool localIsWalkable) && !localIsWalkable)
                        return false;
                    // HasModule<SprinklerModule>(out sprinkler), inlined.
                    SprinklerModule sprinkler = prop.GetModule<SprinklerModule>();
                    if (sprinkler != null) {
                        // SprinklerModule.IsSprinklerWetCell(Source, a_offset, Rotation), inlined.
                        int rotation = self.Rotation;
                        if ((Vector2)a_offset != Vector2.zero) {
                            Vector2Int[] cells = sprinkler.Cells;
                            for (int i = 0; i < cells.Length; i++) {
                                if (FootC.RotateCoordAround(cells[i], rotation, Vector2Int.zero) == a_offset) {
                                    a_cellIcon = CellIcon.SPRINKLER;
                                    return true;
                                }
                            }
                        }
                    }
                    if (prop.TryGetCellRule(self.Source, a_offset, out a_rule, self.Rotation)) {
                        a_cellIcon = CoordinateCollection_ActorMove.GetIconForRule(a_rule, a_isOpen);
                        if (!ActorUtils.CanPlaceActorInCell(ref proxy, a_cellToCheck, true, true, -1, a_rule.RequiredActorType)) return false;
                        if (!PropPlacementUtils.IsTerrainValid(self.Source, a_cellToCheck, !a_isOpen)) return false;
                        // PropActorType.IsRuleMet(a_cellToCheck.Terrain, a_rule, false), inlined.
                        return prop.IsRuleMet(a_cellToCheck.Terrain, a_rule, false);
                    }
                }
                if (!ActorUtils.CanPlaceActorInCell(ref proxy, a_cellToCheck, true, true, -1, null)) return false;
                if (!PropPlacementUtils.IsTerrainValid(self.Source, a_cellToCheck, !a_isOpen)) return false;
            }
            foreach (ActorCoordinates coordinates in self.Coordinates) {
                if (!coordinates.RefreshCell(a_offset, a_cellToCheck)) return false;
            }
            return true;
        }

        [Restores(MOVE, "CollateSubActors")]
        public static void Move_CollateSubActors(CoordinateCollection_ActorMove self, ActorType a_actorType, Vector2Int a_rootOffset,
            ref List<ActorCoordinates> a_coordinates, ref HashSet<Vector2Int> a_allCoordinates) {
            ActorType.SubActor[] subActors = a_actorType.m_subActors;
            for (int i = 0; i < subActors.Length; i++) {
                self.CollateSubActor(subActors[i], a_rootOffset, ref a_coordinates, ref a_allCoordinates);
            }
        }

        [Restores(MOVE, "CollateSubActor")]
        public static void Move_CollateSubActor(CoordinateCollection_ActorMove self, ActorType.SubActor a_subActor, Vector2Int a_rootOffset,
            ref List<ActorCoordinates> a_coordinates, ref HashSet<Vector2Int> a_allCoordinates) {
            Vector2Int offset = a_rootOffset + a_subActor.GetPositionOffset();
            List<Vector2Int> footprint = a_subActor.Type.GetModule<FootprintModule>().GetRotatedFootprint(self.Rotation);
            ActorCoordinates coordinates = new ActorCoordinates {
                Type = a_subActor.Type,
                RootOffset = offset,
                Coordinates = footprint,
            };
            a_coordinates?.Add(coordinates);
            foreach (Vector2Int coordinate in footprint) a_allCoordinates.Add(coordinate);
            self.CollateSubActors(a_subActor.Type, offset, ref a_coordinates, ref a_allCoordinates);
        }

        [Restores(MOVE, "GetIconForRule")]
        public static CellIcon Move_GetIconForRule(CellRule a_cellTerrainRule, bool a_isOpen) {
            if (a_cellTerrainRule.RequiredCategory.Override) {
                switch (OverrideValue<TerrainType.ECategory>.__f_m_value(ref a_cellTerrainRule.RequiredCategory)) {
                    case TerrainType.ECategory.None:
                    case TerrainType.ECategory.Land:
                        break;
                    case TerrainType.ECategory.Water:
                        return CellIcon.WATER;
                    case TerrainType.ECategory.Wall:
                        return CellIcon.WALL;
                    case TerrainType.ECategory.Road:
                        return CellIcon.ROAD;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            if (a_isOpen && a_cellTerrainRule.MustBeWalkable) return CellIcon.OPEN_WALKABLE;
            return a_cellTerrainRule.CustomMaterial != null ? CellIcon.FROM_RULE : CellIcon.NONE;
        }

        [Restores(MOVE_AC, "RefreshCell")]
        public static bool MoveAC_RefreshCell(ref ActorCoordinates self, Vector2Int a_rootLocalCoordinates, GridCell a_worldCell) {
            foreach (Vector2Int coordinate in self.Coordinates) {
                if (coordinate + self.RootOffset == a_rootLocalCoordinates)
                    return PropPlacementUtils.IsTerrainValid(self.Type, a_worldCell, true);
            }
            return true;
        }

        // ================= CoordinateCollection_ActorInspect =================
        // Native .ctor only chains to CoordinateCollection..ctor.
        [Restores(INSPECT, ".ctor")]
        public static void Inspect_Ctor(CoordinateCollection_ActorInspect self) { }

        // Native override is empty (does not call base).
        [Restores(INSPECT, "ClearInternal")]
        public static void Inspect_ClearInternal(CoordinateCollection_ActorInspect self) { }

        [Restores(INSPECT, "PopulateInternal")]
        public static void Inspect_PopulateInternal(CoordinateCollection_ActorInspect self) {
            self.RootCoordinates.Clear();
            self.AllCoordinates.Clear();
            if (self.Source != null) {
                FootprintModule module = self.Source.GetModule<FootprintModule>();
                if (module != null) {
                    List<Vector2Int> footprint;
                    if (self.ActorId >= 1 && FootC.Components.TryGet(self.ActorId, out FootC footprintC)) footprint = footprintC.Footprint;
                    else footprint = module.GridFootprint;
                    foreach (Vector2Int coordinate in footprint) {
                        self.RootCoordinates.Add(coordinate);
                        self.AllCoordinates.Add(coordinate);
                    }
                }
            }
            self.RootFootprint = new HashSet<Vector2Int>(self.RootCoordinates);
        }

        [Restores(INSPECT, "RefreshCell")]
        public static bool Inspect_RefreshCell(CoordinateCollection_ActorInspect self, int a_boundPlayerId, GridCell a_rootCell, Vector2Int a_offset,
            GridCell a_cellToCheck, out bool a_isOpen, out CellIcon a_cellIcon, out CellRule a_rule) {
            a_isOpen = !self.RootFootprint.Contains(a_offset);
            a_cellIcon = CellIcon.NONE;
            a_rule = default;
            return true;
        }

        // ================= CoordinateCollection_BlockerZone =================
        // Native .ctor only chains to CoordinateCollection..ctor.
        [Restores(BLOCKER, ".ctor")]
        public static void Blocker_Ctor(CoordinateCollection_BlockerZone self) { }

        // Native override is empty (does not call base).
        [Restores(BLOCKER, "ClearInternal")]
        public static void Blocker_ClearInternal(CoordinateCollection_BlockerZone self) { }

        [Restores(BLOCKER, "PopulateInternal")]
        public static void Blocker_PopulateInternal(CoordinateCollection_BlockerZone self) {
            self.RootCoordinates.Clear();
            self.AllCoordinates.Clear();
            List<Vector2Int> footprint = new List<Vector2Int>();
            Vector2Int origin = Vector2Int.zero;
            if (self.ActorId > 0 && FootC.Components.TryGet(self.ActorId, out FootC footprintC) && footprintC.Footprint.Count > 0) {
                origin = footprintC.Footprint[0];
                footprint.AddRange(footprintC.Footprint);
            }
            foreach (Vector2Int coordinate in footprint) {
                Vector2Int local = coordinate - origin;
                self.RootCoordinates.Add(local);
                self.AllCoordinates.Add(local);
            }
            self.RootFootprint = new HashSet<Vector2Int>(self.RootCoordinates);
        }

        [Restores(BLOCKER, "RefreshCell")]
        public static bool Blocker_RefreshCell(CoordinateCollection_BlockerZone self, int a_boundPlayerId, GridCell a_rootCell, Vector2Int a_offset,
            GridCell a_cellToCheck, out bool a_isOpen, out CellIcon a_cellIcon, out CellRule a_rule) {
            a_isOpen = !self.RootFootprint.Contains(a_offset);
            a_cellIcon = CellIcon.NONE;
            a_rule = default;
            return true;
        }

        // ================= CoordinateCollection_Zones =================
        // Native .ctor only chains to CoordinateCollection..ctor.
        [Restores(ZONES, ".ctor")]
        public static void Zones_Ctor(CoordinateCollection_Zones self) { }

        // Native override is empty (does not call base).
        [Restores(ZONES, "ClearInternal")]
        public static void Zones_ClearInternal(CoordinateCollection_Zones self) { }

        [Restores(ZONES, "PopulateInternal")]
        public static void Zones_PopulateInternal(CoordinateCollection_Zones self) {
            self.RootFootprint.Add(Vector2Int.zero);
            self.RootCoordinates.Add(Vector2Int.zero);
            self.AllCoordinates.Add(Vector2Int.zero);
        }

        [Restores(ZONES, "RefreshCell")]
        public static bool Zones_RefreshCell(CoordinateCollection_Zones self, int a_boundPlayerId, GridCell a_rootCell, Vector2Int a_offset,
            GridCell a_cellToCheck, out bool a_isOpen, out CellIcon a_cellIcon, out CellRule a_rule) {
            a_isOpen = !self.RootFootprint.Contains(a_offset);
            a_cellIcon = CellIcon.NONE;
            a_rule = default;
            return self.RootCoordinates.Contains(a_offset);
        }

        // ================= CoordinateCollection_Terrain =================
        // Native .ctor only chains to CoordinateCollection..ctor.
        [Restores(TERRAIN, ".ctor")]
        public static void Terrain_Ctor(CoordinateCollection_Terrain self) { }

        // Native override is empty (does not call base).
        [Restores(TERRAIN, "ClearInternal")]
        public static void Terrain_ClearInternal(CoordinateCollection_Terrain self) { }

        [Restores(TERRAIN, "PopulateInternal")]
        public static void Terrain_PopulateInternal(CoordinateCollection_Terrain self) {
            self.RootFootprint.Add(Vector2Int.zero);
            self.RootCoordinates.Add(Vector2Int.zero);
            self.AllCoordinates.Add(Vector2Int.zero);
        }

        [Restores(TERRAIN, "GetCoordinates")]
        public static void Terrain_GetCoordinates(CoordinateCollection_Terrain self, int a_actorId, HashSet<Vector2Int> a_allCoordinates) {
            if (!FootC.Components.TryGet(a_actorId, out FootC footprintC)) return;
            if (!(SingletonManager<ActorManager>.Instance.GetActorType(a_actorId) is PropActorType prop)) return;
            List<FootprintModule.FootprintData<CellRule>> rules = prop.GetTerrainRules(a_actorId, footprintC.LocalRotation);
            if (rules == null) return;
            foreach (FootprintModule.FootprintData<CellRule> rule in rules) a_allCoordinates.Add(rule.Coordinate);
        }

        // Land or road terrain usable by walking agents but not a road (inlined native check).
        static bool IsWalkableNotRoad(TerrainType a_terrain) {
            TerrainType.ECategory category = a_terrain.m_category;
            if (category != TerrainType.ECategory.Land && category != TerrainType.ECategory.Road) return false;
            if ((a_terrain.m_allowedPathingAgents & Core.Grids.Pathing.PathFilter.WALKABLE) == 0) return false;
            return (a_terrain.m_allowedPathingAgents & Core.Grids.Pathing.PathFilter.ROAD) == 0;
        }

        [Restores(TERRAIN, "IsTerrainValid")]
        public static bool Terrain_IsTerrainValid(ActorType a_type, GridCell a_cell, bool a_isFootprintCell, TerrainType a_newTerrain) {
            if (DebugOptions.IgnorePlacementRestrictions) return true;
            if (a_type is PropActorType prop && prop.WholeFootprintMustBeWalkable) {
                if (!IsWalkableNotRoad(a_newTerrain)) return false;
            }
            return true;
        }

        [Restores(TERRAIN, "CheckTerrainPlacementOnPropRules")]
        public static bool Terrain_CheckTerrainPlacementOnPropRules(CoordinateCollection_Terrain self, int a_boundPlayerId, GridCell a_cell, TerrainType a_newTerrain) {
            int minX = a_cell.Coordinates.x - 3;
            int maxX = a_cell.Coordinates.x + 3;
            int minY = a_cell.Coordinates.y - 3;
            int maxY = a_cell.Coordinates.y + 3;
            if (!GridHelper.TryGetGrid(a_boundPlayerId, out GridManager.Grid grid)) return false;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> checkedActors)) {
                for (int y = minY; y <= maxY; y++) {
                    for (int x = minX; x <= maxX; x++) {
                        if (!grid.TryGetCellAtCoord(new Vector2Int(x, y), out GridCell nearCell)) continue;
                        foreach (int actorId in nearCell.Actors) {
                            int rootId = Actor.GetRootActor(actorId);
                            if (checkedActors.Contains(rootId)) continue;
                            checkedActors.Add(rootId);
                            if (!PosC.Components.TryGet(rootId, out PosC posC)) continue;
                            Vector3 worldPosition = PosC.__f_m_levelPosition(ref posC).WorldPosition;
                            if (!grid.TryGetCellAtCoord(new Vector2Int(Mathf.FloorToInt(worldPosition.x), Mathf.FloorToInt(worldPosition.z)), out GridCell rootCell)) continue;
                            PropActorType prop = SingletonManager<ActorManager>.Instance.GetActorType(rootId) as PropActorType;
                            if (prop == null) continue;
                            if (prop is ZonedPropActorType) continue;
                            using (ThreadSafeHashSetPool<Vector2Int>.Get(out HashSet<Vector2Int> coordinates)) {
                                self.GetCoordinates(rootId, coordinates);
                                Vector2Int localCell = a_cell.Coordinates - rootCell.Coordinates;
                                if (!FootC.Components.TryGet(rootId, out FootC footprintC)) return false;
                                if (prop.TryGetCellRule(rootId, localCell, out CellRule rule, footprintC.LocalRotation)) {
                                    // PropActorType.IsRuleMet(a_newTerrain, rule, true), inlined.
                                    if (!prop.IsRuleMet(a_newTerrain, rule, true)) return false;
                                }
                                foreach (Vector2Int coordinate in coordinates) {
                                    Vector2Int world = coordinate + rootCell.Coordinates;
                                    if (world != a_cell.Coordinates) continue;
                                    // grid.TryGetCellAtCoord + IsTerrainValid, both inlined; native ignores a_isFootprintCell.
                                    if (grid.TryGetCellAtCoord(world, out GridCell footprintCell)
                                        && !CoordinateCollection_Terrain.IsTerrainValid(prop, footprintCell, true, a_newTerrain))
                                        return false;
                                }
                            }
                        }
                    }
                }
                return true;
            }
        }

        [Restores(TERRAIN, "RefreshCell")]
        public static bool Terrain_RefreshCell(CoordinateCollection_Terrain self, int a_boundPlayerId, GridCell a_rootCell, Vector2Int a_offset,
            GridCell a_cellToCheck, out bool a_isOpen, out CellIcon a_cellIcon, out CellRule a_rule) {
            a_isOpen = !self.RootFootprint.Contains(a_offset);
            a_cellIcon = CellIcon.NONE;
            a_rule = default;
            if (!self.RootCoordinates.Contains(a_offset)) return false;
            if (!GridHelper.TryGetGrid(a_boundPlayerId, out GridManager.Grid grid)) return false;
            if (SingletonManager<GridManager>.Instance.TryGetLevelData(grid.Level, out LevelData levelData)
                && levelData.m_defaultTerrainRules == null)
                return false;
            TerrainTypeRuleset ruleset = levelData.GetTerrainRulesAtPos(new LevelPosition(a_rootCell.WorldPosition, grid.Level));
            if (ruleset == null) return false;
            if (!ruleset.CanPlace(a_rootCell.Terrain, self.Source)) return false;

            TerrainType.ECategory category = self.Source.m_category;
            if (category != TerrainType.ECategory.Land && category != TerrainType.ECategory.Road) {
                foreach (int actorId in a_rootCell.Actors) {
                    // ActorManager.TryGetActor, inlined.
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) return false;
                    if (Actor.__f_m_actorType(actor) is TreasureProxyActorType) return false;
                    if (Actor.__f_m_actorType(actor).IsAny(EActorTag.CanBuildOn, EActorTag.BuildDrone)) continue;
                    ActorType type = SingletonManager<ActorManager>.Instance.GetActorType(actorId);
                    if ((object)type != null) {
                        if (type is PositionActorType) continue;
                        if (type is ModuleActorType || type is ZonedPropActorType
                            || (type is PropActorType wallProp && wallProp.AdditivePropTag == EAdditivePropTag.Wall && AdditiveProp.IsFullyWalkable(actorId)))
                            continue;
                    }
                    if (Actor.__f_m_actorType(actor) is DockableActorType && Actor.__f_m_parentId(actor) > 0) continue;
                    // ActorUtils.CanBlatActor(actor, true), inlined.
                    if (ActorUtils.CanBlatActor(actor, true)) continue;
                    if (DisabledActors.CanShowVisual(actorId)) return false;
                }
            }

            if (!self.CheckTerrainPlacementOnPropRules(a_boundPlayerId, a_rootCell, self.Source)) return false;
            foreach (int actorId in a_rootCell.Actors) {
                ActorType type = SingletonManager<ActorManager>.Instance.GetActorType(actorId);
                if ((object)type == null) continue;
                if (type is ConstructionActorType) return false;
                if (type is ZonedPropActorType) continue;
                if (!(type is PropActorType prop) || prop.m_allowTerraform) continue;
                if (!prop.IsAny(EActorTag.Vegetation)) return false;
            }
            return true;
        }
    }
}
