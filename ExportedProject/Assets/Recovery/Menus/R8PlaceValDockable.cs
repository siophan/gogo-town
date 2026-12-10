using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Items;
using Core.Level;
using Core.Managers;
using Core.Player;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Inventory.Modes;
using Core.UI.Menus.PlaceStructure;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Modules;
using Core.UI.WorldSpace.Validation;
using Core.Utils;
using Core.Visuals;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.Menus {
    // PlacementValidation_Dockable (placing dockable items on shelves / walls). Translated from objdis of the type.
    public static class R8PlaceValDockable {
        const string DK = "Core.UI.WorldSpace.Validation.PlacementValidation_Dockable";

        static int Mod360(int a_value) {
            int m = a_value % 360;
            return m < 0 ? m + 360 : m;
        }

        // inlined FakeActorVisual rotation update used by several methods
        static void ApplyFakeRotation(PlacementValidation_Dockable self) {
            ActorVisualisationModule module = self.ActorVisualisationModule;
            if ((object)module == null) return;
            FakeActorVisual fake = module.m_fakeVisuals;
            int rotation = self.m_rotation;
            int parentRotation = self.ParentRotation;
            fake.m_localRotation = rotation;
            fake.m_parentRotation = parentRotation;
            fake.TryApplyRotation();
        }

        [Restores(DK, "get_UpdateZoneCells")]
        public static bool DK_get_UpdateZoneCells(PlacementValidation_Dockable self) => false;

        [Restores(DK, "get_ShowZoneContainer")]
        public static bool DK_get_ShowZoneContainer(PlacementValidation_Dockable self) => false;

        [Restores(DK, "get_DockType")]
        public static DockGrid.EDockType DK_get_DockType(PlacementValidation_Dockable self) => DockHelper.GetDockType(self.m_type);

        [Restores(DK, "get_WorldRotation")]
        public static int DK_get_WorldRotation(PlacementValidation_Dockable self) {
            int rotation = self.m_rotation;
            if (self.m_currentDock > 0) {
                if (DockHelper.GetDockType(self.m_type) == DockGrid.EDockType.Wall)
                    return PositionUtils.GetFootprintRotation(self.m_currentDock);
                rotation += PositionUtils.GetFootprintRotation(self.m_currentDock);
            }
            return Mod360(rotation);
        }

        [Restores(DK, "get_ParentRotation")]
        public static int DK_get_ParentRotation(PlacementValidation_Dockable self) {
            if (self.m_currentDock > 0
                && DockModule.Component.Components.TryGet(self.m_currentDock, out DockModule.Component dockC)
                && DockHelper.GetDockType(self.m_type) == DockGrid.EDockType.Wall) {
                int dockRotation = DockModule.__f_m_rotation(dockC.Source);
                return Mod360(PositionUtils.GetFootprintRotation(self.m_currentDock) + dockRotation);
            }
            return 0;
        }

        [Restores(DK, "OnRotationUpdated")]
        public static void DK_OnRotationUpdated(PlacementValidation_Dockable self, int a_rotation) {
            self.m_rotation = a_rotation;
            ApplyFakeRotation(self);
            self.OnSet();
        }

        [Restores(DK, "ClearRotationNoUpdate")]
        public static void DK_ClearRotationNoUpdate(PlacementValidation_Dockable self) {
            self.m_rotation = 0;
        }

        [Restores(DK, "get_VariationIndex")]
        public static int DK_get_VariationIndex(PlacementValidation_Dockable self) {
            if (self.ActorVisualisationModule != null && self.ActorVisualisationModule.m_fakeVisuals != null)
                return self.ActorVisualisationModule.m_fakeVisuals.m_variationIndex;
            return -1;
        }

        [Restores(DK, "OnVariationUpdated")]
        public static void DK_OnVariationUpdated(PlacementValidation_Dockable self, int a_variationIndex) {
            ActorVisualisationModule module = self.ActorVisualisationModule;
            if ((object)module == null) return;
            module.m_fakeVisuals.SetVariation(a_variationIndex);
        }

        [Restores(DK, "OnCustomisationUpdate")]
        public static void DK_OnCustomisationUpdate(PlacementValidation_Dockable self,
                Dictionary<VisualSpiceBind.SpiceBindMapping, CustomisationComponent.Data> a_data, int a_colourId) {
            ActorVisualisationModule module = self.ActorVisualisationModule;
            if ((object)module == null) return;
            module.m_fakeVisuals.SetCustomisation(a_data, a_colourId);
        }

        [Restores(DK, "get_CustomisationData")]
        public static Dictionary<VisualSpiceBind.SpiceBindMapping, CustomisationComponent.Data> DK_get_CustomisationData(PlacementValidation_Dockable self) {
            ActorVisualisationModule module = self.ActorVisualisationModule;
            if ((object)module == null) return null;
            return module.m_fakeVisuals.m_customisation;
        }

        [Restores(DK, "get_HasTarget")]
        public static bool DK_get_HasTarget(PlacementValidation_Dockable self) => self.m_type != null;

        [Restores(DK, "get_Size2D")]
        public static Vector2Int DK_get_Size2D(PlacementValidation_Dockable self) {
            Vector3Int size = DockHelper.GetItemDockSize(self.m_type, self.m_rotation, out Vector3Int rawSize, out DockGrid.EDockType _,
                out Vector2Int _, out int _, out Vector3Int _) ? rawSize : Vector3Int.zero;
            // inlined DockHelper.GetItemDockSize(Vector3Int, EDockType, int, ...) (only size2D is used)
            DockHelper.GetItemDockSize(size, DockHelper.GetDockType(self.m_type), self.m_rotation, out Vector2Int size2D, out int _, out Vector3Int _);
            return size2D;
        }

        [Restores(DK, "get_Bounds")]
        public static Bounds DK_get_Bounds(PlacementValidation_Dockable self) {
            Vector3 position = self.m_lastPosition;
            DockableActorType type = self.m_type;
            int parentRotation = self.ParentRotation;
            return DockHelper.GetRaycastBoundsInUnitySpace(type, position, parentRotation, self.m_rotation);
        }

        [Restores(DK, "get_IsHorizontal")]
        public static bool DK_get_IsHorizontal(PlacementValidation_Dockable self) =>
            DockHelper.GetDockType(self.m_type) == DockGrid.EDockType.Floor;

        [Restores(DK, "get_RootGridSize")]
        public static Vector2Int DK_get_RootGridSize(PlacementValidation_Dockable self) {
            if (!DockModule.Component.Components.TryGet(self.m_currentDock, out DockModule.Component dockC)) return Vector2Int.zero;
            return DockModule.__f_m_storageSize(dockC.Source);
        }

        [Restores(DK, "IsCellValid")]
        public static bool DK_IsCellValid(PlacementValidation_Dockable self, int a_ownerPlayer, Vector3 a_gridPosition, PlacementCell a_cell) {
            if (self.m_type == null) return false;
            if (self.m_currentDock > 0 && self.m_targetIndex >= 0) {
                if (!self.HasQuantity(self.m_type)) return false;
                DockModule.Component dockC = DockModule.Component.Components.Get(self.m_currentDock);
                PositionModule.Component positionC = PositionModule.Component.Components.Get(self.m_currentDock);
                Vector3 cellPosition = a_cell.transform.position;
                Vector3 gridPos = positionC.ToGridSpace(cellPosition);
                float unit = GlobalVars_Items.GetDockableUnitSize();
                float half = unit * 0.5f;
                Vector3 offset = new Vector3(half, half, half)
                    .RotatePointAroundPivot(Vector3.zero, a_cell.transform.rotation);
                float bx = gridPos.x + offset.x;
                float by = gridPos.y + offset.y;
                float bz = gridPos.z + offset.z;
                float s = half * 0.5f;
                Vector3 p1, p2, p3, p4;
                if (DockHelper.GetDockType(self.m_type) == DockGrid.EDockType.Floor) {
                    p1 = new Vector3(bx + -s, by + 0f, -s + bz);
                    p2 = new Vector3(-s + bx, by + 0f, bz + s);
                    p3 = new Vector3(bx + s, by + 0f, bz + s);
                    p4 = new Vector3(bx + s, by + 0f, -s + bz);
                } else {
                    Vector3 o1 = new Vector3(-s, -s, 0f).RotatePointAroundPivot(Vector3.zero, a_cell.transform.rotation);
                    p1 = new Vector3(bx + o1.x, by + o1.y, bz + o1.z);
                    Vector3 o2 = new Vector3(-s, s, 0f).RotatePointAroundPivot(Vector3.zero, a_cell.transform.rotation);
                    p2 = new Vector3(bx + o2.x, by + o2.y, bz + o2.z);
                    Vector3 o3 = new Vector3(s, s, 0f).RotatePointAroundPivot(Vector3.zero, a_cell.transform.rotation);
                    p3 = new Vector3(bx + o3.x, by + o3.y, bz + o3.z);
                    Vector3 o4 = new Vector3(s, -s, 0f).RotatePointAroundPivot(Vector3.zero, a_cell.transform.rotation);
                    p4 = new Vector3(bx + o4.x, by + o4.y, bz + o4.z);
                }
                return self.IsCellValid(ref dockC, p1) && self.IsCellValid(ref dockC, p2)
                    && self.IsCellValid(ref dockC, p3) && self.IsCellValid(ref dockC, p4);
            }
            if (DockHelper.GetDockType(self.m_type) != DockGrid.EDockType.Floor) return false;
            if (!GridHelper.TryGetGrid(a_ownerPlayer, out GridManager.Grid grid)) return false;
            int x = Mathf.FloorToInt(a_gridPosition.x);
            int z = Mathf.FloorToInt(a_gridPosition.z);
            if (!grid.TryGetCellAtCoord(new Vector2Int(x, z), out GridCell cell)) return false;
            TerrainType terrain = cell.Terrain;
            TerrainType.ECategory category = terrain.m_category;
            if (category != TerrainType.ECategory.Land && category != TerrainType.ECategory.Road) return false;
            return (terrain.m_allowedPathingAgents & Core.Grids.Pathing.PathFilter.WALKABLE) != 0;
        }

        [Restores(DK, "IsSubCellValid")]
        public static bool DK_IsSubCellValid(PlacementValidation_Dockable self, Vector2Int a_coord) {
            if (!DockModule.Component.Components.TryGet(self.m_currentDock, out DockModule.Component dockC)) return false;
            // inlined DockGrid.IsCellValid(Vector2Int)
            DockGrid grid = dockC.Grid;
            HashSet<int> invalid = DockGrid.__f_m_invalidCells(grid);
            if (invalid == null || invalid.Count <= 0) return true;
            int x = a_coord.x;
            int y = a_coord.y;
            if (x < 0) x = 0;
            else if (x > DockGrid.__f_m_realWidth(grid) * 2 - 1) x = DockGrid.__f_m_realWidth(grid) * 2 - 1;
            int index = x;
            if (y >= 0) {
                if (y > DockGrid.__f_m_realHeight(grid) * 2 - 1) y = DockGrid.__f_m_realHeight(grid) * 2 - 1;
                index = x + y * DockGrid.__f_m_realWidth(grid) * 2;
            }
            return !DockGrid.__f_m_invalidCells(grid).Contains(index);
        }

        [Restores(DK, "Set")]
        public static void DK_Set(PlacementValidation_Dockable self, int a_existingActor, ActorType a_type, bool a_isStationary) {
            if (a_existingActor <= 0) {
                self.Set(a_type, a_isStationary);
                return;
            }
            SetExisting(self, a_existingActor, a_isStationary);
        }

        static void SetExisting(PlacementValidation_Dockable self, int a_existingActor, bool a_isStationary) {
            ActorManager manager = SingletonManager<ActorManager>.Instance;
            if (!(manager.GetActorType(a_existingActor) is DockableActorType type)) return;
            bool wasStationary = self.IsStationary;
            self.IsStationary = a_isStationary;
            if (self.m_existingId != a_existingActor) {
                self.m_type = type;
                self.m_existingId = a_existingActor;
                self.OnTargetSet();
                self.OnSet();
                return;
            }
            if (wasStationary && !a_isStationary) self.OnTargetSet();
        }

        [Restores(DK, "Set")]
        public static void DK_Set(PlacementValidation_Dockable self, ActorType a_type, bool a_isStationary) {
            if (!(a_type is DockableActorType type)) return;
            bool wasStationary = self.IsStationary;
            self.IsStationary = a_isStationary;
            if (self.m_type != type) {
                self.m_type = type;
                self.OnTargetSet();
                self.OnSet();
                return;
            }
            if (wasStationary && !self.IsStationary) self.OnTargetSet();
        }

        [Restores(DK, "Set")]
        public static void DK_Set(PlacementValidation_Dockable self, int a_existingActor, bool a_isStationary) {
            SetExisting(self, a_existingActor, a_isStationary);
        }

        [Restores(DK, "OnTargetSet")]
        public static void DK_OnTargetSet(PlacementValidation_Dockable self) {
            int existing = self.m_existingId;
            DockableActorType type = self.m_type;
            int parentRotation = self.ParentRotation;
            PlacementValidation.SetVisualisation(self, existing, type, ref self.m_rotation, parentRotation, 0, !self.IsStationary);
        }

        [Restores(DK, "SetDock")]
        public static void DK_SetDock(PlacementValidation_Dockable self, int a_dockId, int a_targetIndex) {
            self.m_currentDock = a_dockId;
            self.m_targetIndex = a_targetIndex;
            if (!self.HasTarget) return;
            ApplyFakeRotation(self);
            self.Parent.BuildRootSubGrid(self);
        }

        [Restores(DK, "ClearDock")]
        public static void DK_ClearDock(PlacementValidation_Dockable self) {
            self.m_currentDock = -1;
            self.m_targetIndex = -1;
            if (!self.HasTarget) return;
            ApplyFakeRotation(self);
            self.Parent.BuildRootSubGrid(self);
        }

        [Restores(DK, "IsCellValid")]
        public static bool DK_IsCellValidDock(PlacementValidation_Dockable self, ref DockModule.Component a_dockC, Vector3 a_gridPosition) {
            Vector3 local = PositionUtils.WorldToLocal(a_gridPosition, self.m_currentDock);
            if (!a_dockC.FloorToIndex(local, out int index)) return false;
            if (!a_dockC.Grid.IsCellValid(index)) return false;
            // inlined DockGrid.IsCellEmpty(index, m_existingId)
            DockGrid grid = a_dockC.Grid;
            int ignore = self.m_existingId;
            if (index < 0 || index > DockGrid.__f_m_realHeight(grid) * DockGrid.__f_m_realWidth(grid) * 4) return false;
            grid.RefreshCellCache();
            if (DockGrid.__f_m_cellCache(grid) == null) return true;
            grid.RefreshCellCache();
            if (!DockGrid.__f_m_cellCache(grid).TryGetValue(index, out List<int> actors)) return true;
            if (actors.Contains(ignore)) return true;
            return actors.Count == 0;
        }

        [Restores(DK, "HasQuantity")]
        public static bool DK_HasQuantity(PlacementValidation_Dockable self, ActorType a_type) {
            InventoryMode mode = self.Parent.m_source.m_activeMode;
            if (mode == null) return true;
            if (mode is InventoryMode_Move) return true;
            if (!(mode is InventoryMode_Generic_Dockables dockables)) return true;
            if (!(a_type is DockableActorType type)) return false;
            if (!dockables.Quantities.TryGetValue(type, out ValueTuple<int, int> quantity)) return false;
            if (quantity.Item1 < quantity.Item2) return true;
            return quantity.Item2 == -1;
        }

        [Restores(DK, "ClearTargetInternal")]
        public static void DK_ClearTargetInternal(PlacementValidation_Dockable self) {
            self.m_rotation = 0;
            self.m_type = null;
            self.m_existingId = -1;
            self.ClearDock();
            ActorVisualisationModule module = self.ActorVisualisationModule;
            if ((object)module == null) return;
            module.m_fakeVisuals.Clear();
        }

        [Restores(DK, "GetPotentialDocks")]
        public static void DK_GetPotentialDocks(PlacementValidation_Dockable self, ref HashSet<int> a_bounds) {
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> visible)) {
                VisualRaycastHelper.TryGetVisibleActorsWithComponent<DockModule.Component>(self.Parent.m_boundPlayerID, ref visible);
                PlayerWrapper_Local owner = self.Parent.m_source.OwnerPlayer;
                Vector2 cursor = (self.Parent.m_source.m_parent as UIMenu_PlaceStructure).m_cursorScreenPos;
                Vector3 perspective = InventoryMode_Generic_Dockables.GetPerspectiveVector(owner, new Vector3(cursor.x, cursor.y, 0f));
                foreach (int dockId in visible) {
                    if (!DockModule.Component.Components.TryGet(dockId, out DockModule.Component dockC)) continue;
                    if (dockC.Source.DockType != DockHelper.GetDockType(self.m_type)) continue;
                    if (!PlacementValidation_Dockable.IsDockFacing(ref dockC, perspective, 0f)) continue;
                    a_bounds.Add(dockId);
                }
            }
        }

        [Restores(DK, "OnWorldPositionSet")]
        public static Vector3 DK_OnWorldPositionSet(PlacementValidation_Dockable self, ELocalPlayerId a_ownerPlayerId, Vector3 a_gridPosition,
                Vector3 a_unityPosition) {
            if (self.IsStationary && self.m_existingId > 0) {
                Vector3 position = PositionUtils.GetPosition(self.m_existingId);
                PositionModule.Component positionC = PositionModule.Component.Components.Get(self.m_existingId);
                LevelData.Level level = LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref positionC));
                Vector3 world = SingletonManager<GridManager>.Instance.GridToUnityWorldSpace(level, position);
                self.m_lastPosition = world;
                return world;
            }
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.GetActiveGrid(a_ownerPlayerId);
            float unit = GlobalVars_Items.GetDockableUnitSize();
            DockHelper.GetItemDockSize(self.m_type, self.m_rotation, out Vector3Int _, out DockGrid.EDockType dockType,
                out Vector2Int _, out int _, out Vector3Int _);
            if (!PlacementValidation_Dockable.TryRaycastDock(a_ownerPlayerId, dockType, out int boundsHit, out Vector3 hitPoint)) {
                // inlined PositionModule.Component.SampleY(m_type, Vector3.zero, grid level, a_gridPosition)
                float y = PositionModule.Component.SampleY(self.m_type, Vector3.zero, Grid2D.__f_m_level(grid), a_gridPosition);
                Vector3 unity = a_unityPosition;
                self.ClearDock();
                Vector3 result = new Vector3(unity.x, y, unity.z);
                self.m_lastPosition = result;
                return result;
            }
            DockModule.Component dockC = DockModule.Component.Components.Get(boundsHit);
            Vector3 gridHit = GridHelper.UnityWorldToGridSpace(grid, hitPoint);
            Vector3 local = PositionUtils.WorldToLocal(gridHit, boundsHit);
            Vector3Int itemSize = DockHelper.GetItemSizeInDock(self.m_type, self.m_rotation, dockC.ActorId);
            Vector3 clamped = dockC.Grid.ClampLocalPositionToGrid(local, itemSize, unit);
            Vector3 snapped = PositionUtils.LocalToWorld(clamped, boundsHit);
            if (PlacementValidation_Dockable.TryGetDockIndex(ref dockC, snapped, itemSize, out int index))
                self.SetDock(boundsHit, index);
            else
                self.ClearDock();
            Vector3 unityPos = GridHelper.GridToUnityWorldSpace(grid, snapped);
            self.m_lastPosition = unityPos;
            return unityPos;
        }

        [Restores(DK, "TryGetDockIndex")]
        public static bool DK_TryGetDockIndex(ref DockModule.Component a_dockC, Vector3 a_worldPosition, Vector3Int a_itemSize, out int a_index) {
            float unit = GlobalVars_Items.GetDockableUnitSize();
            Vector3 half = new Vector3(a_itemSize.x * unit * 0.5f, a_itemSize.y * unit * 0.5f, a_itemSize.z * unit * 0.5f);
            // inlined DockHelper.SetUnusedAxis(half, dockType, 0)
            half = DockHelper.SetUnusedAxis(half, a_dockC.Source.DockType, 0f);
            Vector3 local = PositionUtils.WorldToLocal(a_worldPosition, a_dockC.ActorId);
            return a_dockC.RoundToIndex(new Vector3(local.x - half.x, local.y - half.y, local.z - half.z), out a_index);
        }

        [Restores(DK, "TryRaycastDock")]
        public static bool DK_TryRaycastDock(ELocalPlayerId a_ownerPlayerId, DockGrid.EDockType a_dockType, out int a_boundsHit, out Vector3 a_hitPoint) {
            a_boundsHit = -1;
            a_hitPoint = Vector3.zero;
            if (!SingletonManager<PlayerManager>.Instance.m_localPlayers.TryGetValue(a_ownerPlayerId, out PlayerWrapper_Local wrapper)) return false;
            UIMenu_PlaceStructure menu = SingletonManager<UIManager>.Instance.GetStackForPlayer(a_ownerPlayerId).GetTopInstance<UIMenu_PlaceStructure>();
            if (menu == null) return false;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> visible)) {
                VisualRaycastHelper.TryGetVisibleActorsWithComponent<DockModule.Component>(wrapper.ActorId, ref visible);
                Camera camera = wrapper.m_cameraModule.Camera;
                float closest = float.PositiveInfinity;
                Ray ray = camera.ScreenPointToRay(menu.m_cursorScreenPos);
                Vector3 perspective = (camera.transform.position - ray.origin).normalized;
                foreach (int dockId in visible) {
                    if (!DockModule.Component.Components.TryGet(dockId, out DockModule.Component dockC)) continue;
                    if (dockC.Source.DockType != a_dockType) continue;
                    if (!PlacementValidation_Dockable.IsDockFacing(ref dockC, perspective, 0f)) continue;
                    Bounds bounds = dockC.GetRaycastBoundsInUnitySpace();
                    if (!bounds.IntersectRay(ray, out float distance)) continue;
                    if (!(distance < closest)) continue;
                    a_hitPoint = ray.GetPoint(distance);
                    a_boundsHit = dockId;
                    closest = distance;
                }
                return a_boundsHit > 0;
            }
        }

        [Restores(DK, "IsDockFacing")]
        public static bool DK_IsDockFacing(ref DockModule.Component a_dockC, Vector3 a_perspectiveVector, float a_threshold) {
            Quaternion rotation = PositionUtils.GetRotation(a_dockC.ActorId);
            Vector3 heading = DockHelper.GetHeading(a_dockC.Source.DockType, rotation);
            return Vector3.Dot(a_perspectiveVector, heading) >= a_threshold;
        }

        [Restores(DK, ".ctor")]
        public static void DK_Ctor(PlacementValidation_Dockable self) {
            self.m_currentDock = -1;
            self.m_targetIndex = -1;
        }
    }
}
