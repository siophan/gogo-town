using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Cameras;
using Core.Cameras.Solvers;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Items;
using Core.Managers;
using Core.Managers.Common;
using Core.Pooling;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Modules;
using Core.UI.WorldSpace.Validation;
using Core.Utils;
using Unity.Profiling;
using UnityEngine;
using PosC = Core.Actors.Modules.PositionModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.Menus {
    // Core.UI.WorldSpace.PlacementVisual: the build-mode cursor / placement preview (cells, sub grids, zone cells, modules,
    // validation modes). Translated from isil-annotated/PlacementVisual.txt; float-heavy methods (RotatePosOffset,
    // BuildSubGrid, BuildPlaceGrid, AttachRootSubGrid, AttachSubGrid, UpdateZoneCells, RefreshValidity) checked against objdis.
    // Inlined PlacementVisualModuleBase.Activate/Deactivate/Create and PlacementValidation.Deactivate/Create are written out
    // the way native inlines them (field write + virtual call).
    public static class R8PlaceVisMain {
        const string PV = "Core.UI.WorldSpace.PlacementVisual";

        // ---------------- construction ----------------

        [Restores(PV, ".cctor")]
        public static void Cctor() {
            PlacementVisual.pm_ClearCells = new ProfilerMarker("PlacementVisual.ClearCells");
            PlacementVisual.pm_SetWorldPosition = new ProfilerMarker("PlacementVisual.SetWorldPosition");
            PlacementVisual.pm_RefreshGridPosition = new ProfilerMarker("PlacementVisual.RefreshGridPosition");
            PlacementVisual.pm_UpdateZoneCells = new ProfilerMarker("PlacementVisual.UpdateZoneCells");
            PlacementVisual.pm_RefreshValidity = new ProfilerMarker("PlacementVisual.RefreshValidity");
        }

        [Restores(PV, ".ctor")]
        public static void Ctor(PlacementVisual self) {
            self.m_zoneVisCellDist = 4;
            self.m_subGridCells = new List<PlacementCell>();
            self.m_placeCells = new List<PlacementCell>();
            self.m_zoneCells = new List<PlacementZoneCell>();
            self.m_rootSubGridCells = new List<PlacementSubGridCell>();
            self.m_zoneCellsMap = new Dictionary<Vector2Int, PlacementZoneCell>();
            self.m_activeModules = new List<PlacementVisualModuleBase>();
            // Native inlines each validation's field initialisers + base ctor; calling the ctors does the same work.
            self.m_registeredValidationModes = new List<PlacementValidation> {
                new PlacementValidation_ActorMove(),
                new PlacementValidation_Terrain(),
                new PlacementValidation_ActorInspect(),
                new PlacementValidation_Zone(),
                new PlacementValidation_BlockerZone(),
                new PlacementValidation_Dockable(),
                new PlacementValidation_BoundsSelect(),
            };
        }

        // ---------------- activation ----------------

        [Restores(PV, "Activate")]
        public static void Activate(PlacementVisual self) {
            if (self.IsActive) return;
            self.IsActive = true;
            self.gameObject.SetActive(true);
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref self.HandleGroup.m_perCameraBeginsHandle, self, updates.m_perCameraBegins);
            updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref self.HandleGroup.m_lateUpdateHandle, self, updates.m_lateUpdates);
            foreach (PlacementVisualModuleBase module in self.m_activeModules) {
                // Inlined PlacementVisualModuleBase.Activate.
                if (!module.IsActive) {
                    module.IsActive = true;
                    module.ActivateInternal();
                }
            }
        }

        [Restores(PV, "Deactivate")]
        public static void Deactivate(PlacementVisual self) {
            if (!self.IsActive) return;
            self.IsActive = false;
            self.gameObject.SetActive(false);
            self.ClearCells(true, true);
            if (self.m_activePlacementValidation != null) self.m_activePlacementValidation.ClearAll();
            self.ClearValidationMode();
            self.IsValid = false;
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref self.HandleGroup.m_perCameraBeginsHandle, updates.m_perCameraBegins);
            updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref self.HandleGroup.m_lateUpdateHandle, updates.m_lateUpdates);
            PlacementVisualModuleBase[] modules = self.m_modules;
            for (int i = 0; i < modules.Length; i++) {
                PlacementVisualModuleBase module = modules[i];
                // Inlined PlacementVisualModuleBase.Deactivate.
                if (module.IsActive) {
                    module.IsActive = false;
                    module.DeactivateInternal();
                }
            }
        }

        [Restores(PV, "OnSuccessAction")]
        public static void OnSuccessAction(PlacementVisual self, InventoryMode a_mode) {
            foreach (PlacementVisualModuleBase module in self.m_activeModules) module.OnSuccessAction(a_mode);
        }

        // No base call natively.
        [Restores(PV, "OnLateUpdate")]
        public static void OnLateUpdate(PlacementVisual self) {
            foreach (PlacementVisualModuleBase module in self.m_activeModules) module.OnLateUpdate();
        }

        // ---------------- modules ----------------

        [Restores(PV, "ActivateModule")]
        public static void ActivateModule<T>(PlacementVisual self) where T : PlacementVisualModuleBase {
            PlacementVisualModuleBase[] modules = self.m_modules;
            for (int i = 0; i < modules.Length; i++) {
                PlacementVisualModuleBase module = modules[i];
                T typed = module as T;
                if (typed == null || self.m_activeModules.Contains(module)) continue;
                self.m_activeModules.Add(typed);
                if (self.IsActive && !typed.IsActive) {
                    typed.IsActive = true;
                    typed.ActivateInternal();
                }
                return;
            }
        }

        [Restores(PV, "DeactivateModule")]
        public static void DeactivateModule<T>(PlacementVisual self) where T : PlacementVisualModuleBase {
            foreach (PlacementVisualModuleBase module in self.m_activeModules) {
                T typed = module as T;
                if (typed == null) continue;
                self.m_activeModules.Remove(typed);
                if (self.IsActive && typed.IsActive) {
                    typed.IsActive = false;
                    typed.DeactivateInternal();
                }
                break;
            }
        }

        [Restores(PV, "SetActiveModules")]
        public static void SetActiveModules(PlacementVisual self, List<Type> a_types) {
            using (ThreadSafeListPool<Type>.Get(out List<Type> toAdd))
            using (ThreadSafeListPool<PlacementVisualModuleBase>.Get(out List<PlacementVisualModuleBase> toRemove)) {
                foreach (Type type in a_types) {
                    if (!self.HasActiveModule(type)) toAdd.Add(type);
                }
                foreach (PlacementVisualModuleBase module in self.m_activeModules) {
                    if (!self.ContainsType(a_types, module.GetType())) toRemove.Add(module);
                }
                foreach (PlacementVisualModuleBase module in toRemove) {
                    self.m_activeModules.Remove(module);
                    if (module.IsActive) {
                        module.IsActive = false;
                        module.DeactivateInternal();
                    }
                }
                foreach (Type type in toAdd) {
                    if (!self.TryGetModule(type, out PlacementVisualModuleBase module)) continue;
                    self.m_activeModules.Add(module);
                    if (!module.IsActive) {
                        module.IsActive = true;
                        module.ActivateInternal();
                    }
                }
            }
        }

        [Restores(PV, "TryGetModule")]
        public static bool TryGetModule(PlacementVisual self, Type a_type, out PlacementVisualModuleBase a_module) {
            PlacementVisualModuleBase[] modules = self.m_modules;
            for (int i = 0; i < modules.Length; i++) {
                PlacementVisualModuleBase module = modules[i];
                if (module.GetType() == a_type) {
                    a_module = module;
                    return true;
                }
            }
            a_module = null;
            return false;
        }

        [Restores(PV, "ContainsType")]
        public static bool ContainsType(PlacementVisual self, List<Type> a_types, Type a_type) {
            foreach (Type type in a_types) {
                if (type == a_type) return true;
            }
            return false;
        }

        [Restores(PV, "HasActiveModule")]
        public static bool HasActiveModule(PlacementVisual self, Type a_type) {
            foreach (PlacementVisualModuleBase module in self.m_activeModules) {
                if (module.GetType() == a_type) return true;
            }
            return false;
        }

        // ---------------- validation modes ----------------

        [Restores(PV, "SetValidationMode")]
        public static T SetValidationMode<T>(PlacementVisual self) where T : PlacementValidation {
            T current = self.m_activePlacementValidation as T;
            if (current != null) return current;
            if (self.m_activePlacementValidation != null) {
                // Inlined PlacementValidation.Deactivate.
                PlacementValidation old = self.m_activePlacementValidation;
                old.OnDeactivateInternal();
                old.ClearAll();
            }
            if (!self.TryGetValidationMode<T>(out T mode))
                throw new Exception(string.Format("Unable to find validation mode of type {0}", typeof(T)));
            self.m_activePlacementValidation = mode;
            self.m_cursorContainer.gameObject.SetActive(mode.Show3DCursor);
            self.m_gridReference.gameObject.SetActive(mode.ShowPlacementGrid);
            return mode;
        }

        [Restores(PV, "ClearValidationMode")]
        public static void ClearValidationMode(PlacementVisual self) {
            if (self.m_activePlacementValidation != null) {
                // Inlined PlacementValidation.Deactivate.
                PlacementValidation old = self.m_activePlacementValidation;
                old.OnDeactivateInternal();
                old.ClearAll();
            }
            self.m_activePlacementValidation = null;
            self.m_cursorContainer.gameObject.SetActive(false);
            PlacementVisualModuleBase[] modules = self.m_modules;
            for (int i = 0; i < modules.Length; i++) modules[i].ClearValidationMode();
        }

        [Restores(PV, "TryGetValidationMode")]
        public static bool TryGetValidationMode<T>(PlacementVisual self, out T a_mode) where T : PlacementValidation {
            foreach (PlacementValidation validation in self.m_registeredValidationModes) {
                if (validation is T typed) {
                    a_mode = typed;
                    return true;
                }
            }
            a_mode = null;
            return false;
        }

        // ---------------- source / rotation / variation ----------------

        [Restores(PV, "RefreshSource")]
        public static void RefreshSource(PlacementVisual self, UIV_Inventory a_source, PlayerWrapper_Local a_playerWrapperLocal) {
            if (a_playerWrapperLocal == null) return;
            self.m_boundPlayerID = a_playerWrapperLocal.ActorId;
            self.BoundLocalPlayerId = a_playerWrapperLocal.LocalId;
            self.m_source = a_source;
        }

        [Restores(PV, "SetSource")]
        public static void SetSource(PlacementVisual self, UIV_Inventory a_source, PlayerWrapper_Local a_playerWrapperLocal) {
            self.m_boundPlayerID = a_playerWrapperLocal.ActorId;
            self.BoundLocalPlayerId = a_playerWrapperLocal.LocalId;
            self.m_source = a_source;
            // Inlined PlacementValidation.Create.
            foreach (PlacementValidation validation in self.m_registeredValidationModes) validation.Parent = self;
            PlacementVisualModuleBase[] modules = self.m_modules;
            for (int i = 0; i < modules.Length; i++) {
                // Inlined PlacementVisualModuleBase.Create.
                PlacementVisualModuleBase module = modules[i];
                module.Parent = self;
                module.CreateInternal();
            }
        }

        [Restores(PV, "GetCurrentRotation")]
        public static int GetCurrentRotation(PlacementVisual self) {
            if (self.m_activePlacementValidation is PlacementValidation.IRotateable rotateable) return rotateable.Rotation;
            return 0;
        }

        [Restores(PV, "OnRotationUpdated")]
        public static void OnRotationUpdated(PlacementVisual self, int a_currentRotation) {
            if (self.m_activePlacementValidation is PlacementValidation.IRotateable rotateable) rotateable.OnRotationUpdated(a_currentRotation);
            if (self.m_activePlacementValidation is PlacementValidation.ISubGridHolder holder) self.AttachSubGrid(holder);
        }

        [Restores(PV, "OnVariationChanged")]
        public static void OnVariationChanged(PlacementVisual self, int a_variationIndex) {
            if (self.m_activePlacementValidation is PlacementValidation.IVariation variation) variation.OnVariationUpdated(a_variationIndex);
        }

        // ---------------- clearing ----------------

        [Restores(PV, "ClearCells")]
        public static void ClearCells(PlacementVisual self, bool a_returnZoneCells, bool a_showZoneContainer) {
            using (PlacementVisual.pm_ClearCells.Auto()) {
                PrefabPool<PlacementCell> pool = SingletonManager<PoolManager>.Instance.GetPoolForPrefab(self.m_cellPrefab);
                foreach (PlacementCell cell in self.m_placeCells) pool.Return(cell);
                self.m_placeCells.Clear();
                foreach (PlacementCell cell in self.m_subGridCells) pool.Return(cell);
                self.m_subGridCells.Clear();
                self.ClearRootSubGrid();
                self.m_zoneContainer.gameObject.SetActive(a_showZoneContainer);
                if (a_returnZoneCells) {
                    PrefabPool<PlacementZoneCell> zonePool = SingletonManager<PoolManager>.Instance.GetPoolForPrefab(self.m_zoneCellPrefab);
                    foreach (PlacementZoneCell cell in self.m_zoneCells) zonePool.Return(cell);
                    self.m_zoneCells.Clear();
                    self.m_zoneCellsMap.Clear();
                }
            }
        }

        [Restores(PV, "Clear")]
        public static void Clear(PlacementVisual self, bool a_returnZoneCells, bool a_showZoneContainer) {
            self.ClearCells(a_returnZoneCells, a_showZoneContainer);
            if (self.m_activePlacementValidation != null) self.m_activePlacementValidation.ClearAll();
            self.ClearValidationMode();
            self.IsValid = false;
        }

        // ---------------- positions ----------------

        [Restores(PV, "get_UnityPosition")]
        public static Vector3 get_UnityPosition(PlacementVisual self) {
            return self.RawUnityPosition - self.PosOffset;
        }

        [Restores(PV, "get_GridPosition")]
        public static Vector3 get_GridPosition(PlacementVisual self) {
            int offX = Mathf.FloorToInt(self.PosOffset.x);
            int offZ = Mathf.FloorToInt(self.PosOffset.z);
            Vector3 raw = self.RawGridPosition;
            return new Vector3(raw.x - offX, 0f, raw.z - offZ);
        }

        [Restores(PV, "get_GridCoordinates")]
        public static Vector2Int get_GridCoordinates(PlacementVisual self) {
            int offX = Mathf.FloorToInt(self.PosOffset.x);
            int offZ = Mathf.FloorToInt(self.PosOffset.z);
            int x = Mathf.FloorToInt(self.RawGridPosition.x - offX);
            offX = Mathf.FloorToInt(self.PosOffset.x);
            offZ = Mathf.FloorToInt(self.PosOffset.z);
            int y = Mathf.FloorToInt(self.RawGridPosition.z - offZ);
            return new Vector2Int(x, y);
        }

        [Restores(PV, "get_CursorVisualPosition")]
        public static Vector3 get_CursorVisualPosition(PlacementVisual self) {
            return self.m_cursorContainer.transform.position;
        }

        [Restores(PV, "get_PosOffset")]
        public static Vector3 get_PosOffset(PlacementVisual self) {
            if (self.m_activePlacementValidation == null) return self.m_posOffset;
            return self.m_posOffset + self.m_activePlacementValidation.GetOffset();
        }

        [Restores(PV, "SetPosOffset")]
        public static void SetPosOffset(PlacementVisual self, Vector3 a_posOffset, int a_rotation) {
            self.m_rawPosOffset = a_posOffset;
            self.m_posOffset = a_posOffset;
            self.m_rawRotation = a_rotation;
        }

        // Rotates the raw offset about the cell centre (0.5, 0.5); 0x1805749A0 = sinf, 0x180570EA0 = cosf.
        [Restores(PV, "RotatePosOffset")]
        public static void RotatePosOffset(PlacementVisual self, int a_rotation) {
            float angle = a_rotation - self.m_rawRotation;
            float sin = MathF.Sin(angle * Mathf.Deg2Rad);
            float cos = MathF.Cos(angle * Mathf.Deg2Rad);
            Vector3 raw = self.m_rawPosOffset;
            float dx = raw.x - 0.5f;
            float dz = raw.z - 0.5f;
            float x = dx * cos + dz * sin + 0.5f;
            float z = -dx * sin + dz * cos + 0.5f;
            self.m_posOffset = new Vector3(x, raw.y, z);
        }

        [Restores(PV, "SetWorldPosition")]
        public static void SetWorldPosition(PlacementVisual self, Vector3 a_gridPosition, Vector3 a_unityPosition, Vector3 a_unityCellPosition) {
            using (PlacementVisual.pm_SetWorldPosition.Auto()) {
                self.RawGridPosition = a_gridPosition;
                self.RawUnityPosition = a_unityPosition;
                self.m_cursorContainer.gameObject.SetActive(false);
                self.m_cursorContainer.transform.position = a_unityPosition;
                self.m_gridReference.SetPosition(self.UnityPosition, self.m_boundPlayerID);
                foreach (PlacementZoneCell cell in self.m_zoneCells) {
                    // approx: native inlines PlacementZoneCell.SetPosition, which ignores its argument, so the value it
                    // passed is not recoverable; PosOffset is still read once per cell as native does.
                    cell.SetPosition(self.UnityPosition);
                }
                PlacementVisualModuleBase[] modules = self.m_modules;
                for (int i = 0; i < modules.Length; i++) modules[i].OnWorldPositionSet();
                if (self.m_activePlacementValidation is PlacementValidation.ISubGridHolder holder) self.AttachSubGrid(holder);
            }
        }

        [Restores(PV, "RefreshSubGrid")]
        public static void RefreshSubGrid(PlacementVisual self) {
            if (self.m_activePlacementValidation is PlacementValidation.ISubGridHolder holder) self.AttachSubGrid(holder);
        }

        [Restores(PV, "RefreshGridPosition")]
        public static void RefreshGridPosition(PlacementVisual self, bool a_forceZoneUpdate) {
            using (PlacementVisual.pm_RefreshGridPosition.Auto()) {
                GridManager.Grid grid = SingletonManager<GridManager>.Instance[self.BoundLocalPlayerId];
                Vector2Int coords = self.GridCoordinates;
                Vector3 position = grid.GridToUnityWorldSpace(new Vector3(coords.x, 0f, coords.y));
                self.m_gridContainer.transform.position = position;
                self.RefreshValidity();
                self.UpdateZoneCells(self.GridCoordinates, position, a_forceZoneUpdate);
                PlacementVisualModuleBase[] modules = self.m_modules;
                for (int i = 0; i < modules.Length; i++) modules[i].OnGridPositionSet(position);
            }
        }

        [Restores(PV, "SetAllInvalid")]
        public static void SetAllInvalid(PlacementVisual self) {
            foreach (PlacementCell cell in self.m_placeCells) {
                PlacementCellVisual visual = cell.m_isHorizontal ? cell.m_horizontalVisual : cell.m_verticalVisual;
                visual.BaseCell.sharedMaterial = cell.m_matFootprintInvalidCel;
            }
        }

        [Restores(PV, "OnModeSet")]
        public static void OnModeSet(PlacementVisual self) {
            if (self.m_activePlacementValidation == null) return;
            self.BuildPlaceGrid(self.m_activePlacementValidation.AllCoordinates);
            if (self.m_activePlacementValidation is PlacementValidation.ISubGridHolder holder) {
                self.BuildSubGrid(holder);
                self.BuildRootSubGrid(holder);
            }
        }

        // ---------------- grids ----------------

        [Restores(PV, "BuildPlaceGrid")]
        public static void BuildPlaceGrid(PlacementVisual self, HashSet<Vector2Int> a_coordinates) {
            if (a_coordinates == null || a_coordinates.Count == 0) return;
            PrefabPool<PlacementCell> pool = SingletonManager<PoolManager>.Instance.GetPoolForPrefab(self.m_cellPrefab);
            foreach (Vector2Int coord in a_coordinates) {
                PlacementCell cell = pool.Get(self.m_gridContainer.transform);
                cell.transform.localPosition = new Vector3(coord.x, 0f, coord.y);
                cell.gameObject.SetActive(true);
                self.m_placeCells.Add(cell);
            }
        }

        [Restores(PV, "BuildSubGrid")]
        public static void BuildSubGrid(PlacementVisual self, PlacementValidation.ISubGridHolder a_subGridHolder) {
            if (!a_subGridHolder.HasTarget) return;
            PrefabPool<PlacementCell> pool = SingletonManager<PoolManager>.Instance.GetPoolForPrefab(self.m_cellPrefab);
            float unit = GlobalVars_Items.GetDockableUnitSize();
            bool isHorizontal = a_subGridHolder.IsHorizontal;
            for (int y = 0; y < a_subGridHolder.Size2D.y; y++) {
                for (int x = 0; x < a_subGridHolder.Size2D.x; x++) {
                    PlacementCell cell = pool.Get(self.m_subGridContainer.transform);
                    cell.m_coordinates = new Vector2Int(x, y);
                    cell.SetOrientation(isHorizontal);
                    cell.transform.localScale = Vector3.one * unit;
                    cell.transform.localRotation = Quaternion.identity;
                    float posY = y * unit;
                    float posZ = y * unit;
                    if (isHorizontal) posY = 0f;
                    else posZ = 0f;
                    cell.transform.localPosition = new Vector3(x * unit, posY, posZ);
                    cell.gameObject.SetActive(true);
                    self.m_subGridCells.Add(cell);
                }
            }
            self.AttachSubGrid(a_subGridHolder);
        }

        [Restores(PV, "ClearRootSubGrid")]
        public static void ClearRootSubGrid(PlacementVisual self) {
            self.m_rootGridTarget = -1;
            PrefabPool<PlacementSubGridCell> pool = SingletonManager<PoolManager>.Instance.GetPoolForPrefab(self.m_rootSubGridPrefab);
            foreach (PlacementSubGridCell cell in self.m_rootSubGridCells) pool.Return(cell);
            self.m_rootSubGridCells.Clear();
        }

        [Restores(PV, "BuildRootSubGrid")]
        public static void BuildRootSubGrid(PlacementVisual self, PlacementValidation.ISubGridHolder a_subGridHolder) {
            if (a_subGridHolder.RootGridTarget <= 0) return;
            if (a_subGridHolder.RootGridTarget == self.m_rootGridTarget) return;
            self.ClearRootSubGrid();
            self.m_rootGridTarget = a_subGridHolder.RootGridTarget;
            PrefabPool<PlacementSubGridCell> pool = SingletonManager<PoolManager>.Instance.GetPoolForPrefab(self.m_rootSubGridPrefab);
            float half = GlobalVars_Items.GetDockableUnitSize() * 0.5f;
            for (int y = 0; y < a_subGridHolder.RootGridSize.y * 2; y++) {
                for (int x = 0; x < a_subGridHolder.RootGridSize.x * 2; x++) {
                    if (!a_subGridHolder.IsSubCellValid(new Vector2Int(x, y))) continue;
                    PlacementSubGridCell cell = pool.Get(self.m_rootSubGridContainer.transform);
                    cell.transform.localScale = Vector3.one * half;
                    cell.transform.localRotation = Quaternion.identity;
                    cell.transform.localPosition = new Vector3(x * half, half * 0f, y * half);
                    cell.gameObject.SetActive(true);
                    self.m_rootSubGridCells.Add(cell);
                }
            }
            self.AttachRootSubGrid(a_subGridHolder);
        }

        [Restores(PV, "AttachRootSubGrid")]
        public static void AttachRootSubGrid(PlacementVisual self, PlacementValidation.ISubGridHolder a_subGridHolder) {
            if (a_subGridHolder.RootGridTarget <= 0) return;
            RotationModule.Component rotC = RotationModule.Component.Components.Get(a_subGridHolder.RootGridTarget);
            Quaternion rotation = rotC.WorldRotation;
            // Euler(-90, 0, 0) is inlined as Internal_FromEulerRad((-PI/2, 0, 0)).
            if (!a_subGridHolder.IsHorizontal) rotation = rotation * Quaternion.Euler(-90f, 0f, 0f);
            self.m_rootSubGridContainer.transform.rotation = rotation;
            PosC posC = PositionModule.Component.Components.Get(a_subGridHolder.RootGridTarget);
            Transform container = self.m_rootSubGridContainer.transform;
            Vector3 position = PositionUtils.GetPosition(a_subGridHolder.RootGridTarget);
            container.position = SingletonManager<GridManager>.Instance.GridToUnityWorldSpace(
                LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref posC)), position);
        }

        [Restores(PV, "AttachSubGrid")]
        public static void AttachSubGrid(PlacementVisual self, PlacementValidation.ISubGridHolder a_subGridHolder) {
            if (!a_subGridHolder.HasTarget) return;
            Bounds bounds = a_subGridHolder.Bounds;
            Vector3 c = bounds.center;
            Vector3 e = bounds.extents;
            self.m_subGridContainer.transform.position = new Vector3(c.x - e.x, c.y - e.y, c.z - e.z);
            if (a_subGridHolder.IsHorizontal) {
                self.m_subGridContainer.transform.rotation = Quaternion.identity;
                return;
            }
            self.m_subGridContainer.transform.rotation = Quaternion.Euler(0f, a_subGridHolder.ParentRotation, 0f);
            switch (a_subGridHolder.ParentRotation) {
                case 0:
                case 360:
                    self.m_subGridContainer.transform.position = new Vector3(c.x - e.x, c.y - e.y, c.z - e.z);
                    break;
                case 90:
                    self.m_subGridContainer.transform.position = new Vector3(c.x - e.x, c.y - e.y, e.z + c.z);
                    break;
                case 180:
                    self.m_subGridContainer.transform.position = new Vector3(e.x + c.x, c.y - e.y, e.z + c.z);
                    break;
                case 270:
                    self.m_subGridContainer.transform.position = new Vector3(e.x + c.x, c.y - e.y, c.z - e.z);
                    break;
            }
        }

        // ---------------- zone cells ----------------

        [Restores(PV, "UpdateZoneCells")]
        public static void UpdateZoneCells(PlacementVisual self) {
            GridManager.Grid grid = SingletonManager<GridManager>.Instance[self.BoundLocalPlayerId];
            Vector2Int coords = self.GridCoordinates;
            Vector3 position = grid.GridToUnityWorldSpace(new Vector3(coords.x, 0f, coords.y));
            self.UpdateZoneCells(self.GridCoordinates, position, true);
        }

        [Restores(PV, "UpdateZoneCell")]
        public static void UpdateZoneCell(PlacementVisual self, Vector2Int a_position) {
            if (self.m_activePlacementValidation == null) return;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance[self.BoundLocalPlayerId];
            if (!self.m_zoneCellsMap.TryGetValue(a_position, out PlacementZoneCell cell)) return;
            PlacementValidation validation = self.m_activePlacementValidation;
            validation.UpdateZoneCell(self.GridCoordinates, cell, grid, a_position);
        }

        [Restores(PV, "UpdateZoneCells")]
        public static void UpdateZoneCells(PlacementVisual self, Vector2Int a_position, Vector3 a_visualPosition, bool a_forcedUpdate) {
            using (PlacementVisual.pm_UpdateZoneCells.Auto()) {
                int side = self.m_zoneVisCellDist * 2 + 1;
                int total = side * side;
                if (self.m_activePlacementValidation == null || !self.m_activePlacementValidation.UpdateZoneCells) return;
                if (!a_forcedUpdate && self.prevZoneCoord == a_position && self.m_zoneCells.Count == total) return;
                self.m_zoneCellsMap.Clear();
                self.prevZoneCoord = a_position;
                PrefabPool<PlacementZoneCell> pool = SingletonManager<PoolManager>.Instance.GetPoolForPrefab(self.m_zoneCellPrefab);
                while (self.m_zoneCells.Count < total) self.m_zoneCells.Add(pool.Get(self.m_zoneContainer.transform));
                int index = 0;
                GridManager.Grid grid = SingletonManager<GridManager>.Instance[self.BoundLocalPlayerId];
                Vector2Int unused = self.GridCoordinates;
                // Inlined PlacementVisualLabels.Clear.
                PlacementVisualLabels labels = self.m_labels;
                labels.m_zoneCache.Clear();
                labels.m_zoneShapes.Clear();
                for (int x = -self.m_zoneVisCellDist; x <= self.m_zoneVisCellDist; x++) {
                    for (int y = -self.m_zoneVisCellDist; y <= self.m_zoneVisCellDist; y++) {
                        PlacementZoneCell cell = self.m_zoneCells[index];
                        cell.transform.localPosition = new Vector3(x, 0f, y);
                        Vector2Int cellPosition = new Vector2Int(self.GridCoordinates.x + x, self.GridCoordinates.y + y);
                        self.m_zoneCellsMap[cellPosition] = cell;
                        self.m_activePlacementValidation.UpdateZoneCell(a_position, cell, grid, cellPosition);
                        index++;
                    }
                }
                self.m_zoneContainer.transform.position = a_visualPosition;
                CameraSolver solver = self.m_source.m_parent.OwnerPlayer.m_cameraModule.Solver.ActiveSolver;
                if (solver is LookAtCameraSolver lookAt) {
                    Vector3 target = grid.UnityWorldToGridSpace(LookAtCameraSolver.__f_m_prevTargetPos(lookAt));
                    int gx = Mathf.FloorToInt(target.x);
                    int gz = Mathf.FloorToInt(target.z);
                    int maxX = grid.Width - 1;
                    gx = gx < 0 ? 0 : (gx > maxX ? maxX : gx);
                    int maxZ = grid.Height - 1;
                    gz = gz < 0 ? 0 : (gz > maxZ ? maxZ : gz);
                    self.m_labels.TryShowZoneNames(self.BoundLocalPlayerId, new Vector2Int(gx, gz));
                }
            }
        }

        [Restores(PV, "SetCellColour")]
        public static void SetCellColour(PlacementVisual self, PlacementZoneCell a_cell, HashSet<ZonedPropActorType> a_constructionZones) {
            if (a_constructionZones.Count != 0) {
                foreach (ZonedPropActorType zone in a_constructionZones) {
                    a_cell.SetColour(zone.ZoneBaseColour, zone.ZoneSymbolColour);
                    break;
                }
                return;
            }
            // Inlined PlacementZoneCell.ResetColour.
            if (a_cell.m_mpb != null) a_cell.SetColour(a_cell.DefaultBaseColour, a_cell.DefaultSymbolColour);
        }

        // ---------------- validity ----------------

        // Native stores the value read back after RefreshCellValidation; RefreshCellSubValidation never writes a_isValid.
        [Restores(PV, "RefreshValidity")]
        public static void RefreshValidity(PlacementVisual self) {
            using (PlacementVisual.pm_RefreshValidity.Auto()) {
                bool isValid = true;
                if (self.m_activePlacementValidation is PlacementValidation.ICellValidator validator) self.RefreshCellValidation(validator, ref isValid);
                if (self.m_activePlacementValidation is PlacementValidation.ISubGridHolder holder) self.RefreshCellSubValidation(holder, ref isValid);
                self.IsValid = isValid;
            }
        }

        [Restores(PV, "RefreshCellValidation")]
        public static void RefreshCellValidation(PlacementVisual self, PlacementValidation.ICellValidator a_validator, ref bool a_isValid) {
            GridManager.Grid grid = SingletonManager<GridManager>.Instance[self.BoundLocalPlayerId];
            int index = 0;
            foreach (Vector2Int offset in self.m_activePlacementValidation.AllCoordinates) {
                bool isOpen = false;
                PlacementCell.PlacementCellIcon icon = PlacementCell.PlacementCellIcon.NONE;
                PropActorType.CellTerrainRule rule = default;
                Vector2Int checkPosition = self.GridCoordinates + offset;
                bool valid = false;
                if (grid.TryGetCellAtCoord(self.GridCoordinates, out GridCell rootCell)
                    && grid.TryGetCellAtCoord(checkPosition, out GridCell checkCell)) {
                    valid = a_validator.RefreshCell(self.m_boundPlayerID, rootCell, offset, checkCell, out isOpen, out icon, out rule);
                }
                self.m_placeCells[index].SetValid(valid, isOpen);
                self.m_placeCells[index].SetIcon(icon, rule);
                a_isValid &= valid;
                index++;
            }
        }

        [Restores(PV, "RefreshCellSubValidation")]
        public static void RefreshCellSubValidation(PlacementVisual self, PlacementValidation.ISubGridHolder a_validator, ref bool a_isValid) {
            foreach (PlacementCell cell in self.m_subGridCells) {
                bool valid = a_validator.IsCellValid(self.m_boundPlayerID, self.GridPosition, cell);
                // Inlined PlacementCell.SetValid(valid, false) and PlacementCell.ClearIcon().
                PlacementCellVisual visual = cell.m_isHorizontal ? cell.m_horizontalVisual : cell.m_verticalVisual;
                visual.BaseCell.sharedMaterial = valid ? cell.m_matFootprintValidCel : cell.m_matFootprintInvalidCel;
                (cell.m_isHorizontal ? cell.m_horizontalVisual : cell.m_verticalVisual).Icon.enabled = false;
            }
        }

        // ---------------- per camera visibility ----------------

        // No base call natively.
        [Restores(PV, "OnPerCameraBegin")]
        public static void OnPerCameraBegin(PlacementVisual self, PlayerCamera a_playerCamera) {
            PlayerCamera.__f_m_placementPosition(a_playerCamera) = self.UnityPosition;
            ELocalPlayerId cameraPlayer = a_playerCamera.LocalSource.LocalId;
            ELocalPlayerId boundPlayer = self.BoundLocalPlayerId;
            bool visible = cameraPlayer == boundPlayer;
            // Inlined PlacementGrid.SetVisible.
            self.m_gridReference.m_gridMR.forceRenderingOff = cameraPlayer != boundPlayer;
            foreach (PlacementCell cell in self.m_placeCells) cell.SetVisible(visible);
            // Inlined PlacementSubGridCell.SetVisible.
            foreach (PlacementSubGridCell cell in self.m_rootSubGridCells) cell.m_meshRenderer.forceRenderingOff = cameraPlayer != boundPlayer;
            foreach (PlacementCell cell in self.m_subGridCells) cell.SetVisible(visible);
            // Inlined PlacementZoneCell.SetVisible.
            foreach (PlacementZoneCell cell in self.m_zoneCells) cell.m_zoneCellMR.forceRenderingOff = cameraPlayer != boundPlayer;
            foreach (PlacementVisualModuleBase module in self.m_activeModules) module.SetVisible(visible);
            self.m_labels.SetVisible(visible);
            self.m_cursorRenderer.forceRenderingOff = cameraPlayer != boundPlayer;
        }
    }
}
