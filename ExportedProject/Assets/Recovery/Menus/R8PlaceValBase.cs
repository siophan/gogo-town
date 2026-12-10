using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Common;
using Core.Grids;
using Core.Managers;
using Core.UI.Inventory.Modes;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Modules;
using Core.UI.WorldSpace.Placement;
using Core.UI.WorldSpace.Validation;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // Build-menu placement validation: PlacementValidation base, TypePlacementValidation`2, ActorPlacementValidation`2.
    // Translated from isil-annotated/PlacementValidation.txt + objdis (generic types from objdis only).
    public static class R8PlaceValBase {
        const string PV = "Core.UI.WorldSpace.Validation.PlacementValidation";
        const string TPV = "Core.UI.WorldSpace.Validation.TypePlacementValidation`2";
        const string APV = "Core.UI.WorldSpace.Validation.ActorPlacementValidation`2";

        // ================================================================ PlacementValidation

        [Restores(PV, "get_Show3DCursor")]
        public static bool PV_get_Show3DCursor(PlacementValidation self) => false;

        [Restores(PV, "get_ActorVisualisationModule")]
        public static ActorVisualisationModule PV_get_ActorVisualisationModule(PlacementValidation self) {
            if (self.m_actorVisualisationModule == null) {
                PlacementVisual parent = self.Parent;
                Type type = typeof(ActorVisualisationModule);
                parent.TryGetModule(type, out PlacementVisualModuleBase module);
                self.m_actorVisualisationModule = module as ActorVisualisationModule;
            }
            return self.m_actorVisualisationModule;
        }

        [Restores(PV, "Activate")]
        public static void PV_Activate(PlacementValidation self) { }

        [Restores(PV, "Deactivate")]
        public static void PV_Deactivate(PlacementValidation self) {
            self.OnDeactivateInternal();
            self.ClearAll();
        }

        [Restores(PV, "ClearAll")]
        public static void PV_ClearAll(PlacementValidation self) {
            PlacementVisual parent = self.Parent;
            bool show = self.ShowZoneContainer;
            parent.ClearCells(false, show);
            self.ClearCoordinatesInternal();
            self.ClearTargetInternal();
        }

        [Restores(PV, "OnDeactivateInternal")]
        public static void PV_OnDeactivateInternal(PlacementValidation self) { }

        [Restores(PV, "ClearTarget")]
        public static void PV_ClearTarget(PlacementValidation self) {
            self.ClearTargetInternal();
        }

        [Restores(PV, "ClearTargetInternal")]
        public static void PV_ClearTargetInternal(PlacementValidation self) { }

        [Restores(PV, "ClearCoordinates")]
        public static void PV_ClearCoordinates(PlacementValidation self) {
            PlacementVisual parent = self.Parent;
            bool show = self.ShowZoneContainer;
            parent.ClearCells(false, show);
            self.ClearCoordinatesInternal();
        }

        [Restores(PV, "ClearCoordinatesInternal")]
        public static void PV_ClearCoordinatesInternal(PlacementValidation self) { }

        [Restores(PV, "OnSet")]
        public static void PV_OnSet(PlacementValidation self) {
            PlacementVisual parent = self.Parent;
            bool show = self.ShowZoneContainer;
            parent.ClearCells(false, show);
            self.ClearCoordinatesInternal();
            self.OnSetInternal();
            PlacementVisual visual = self.Parent;
            // native: plain reference null check of the active validation (not the Unity overload)
            if ((object)visual.m_activePlacementValidation == null) return;
            visual.BuildPlaceGrid(visual.m_activePlacementValidation.AllCoordinates);
            if (visual.m_activePlacementValidation is PlacementValidation.ISubGridHolder holder) {
                visual.BuildSubGrid(holder);
                visual.BuildRootSubGrid(holder);
            }
        }

        [Restores(PV, "OnSetInternal")]
        public static void PV_OnSetInternal(PlacementValidation self) { }

        [Restores(PV, "UpdateZoneCell")]
        public static void PV_UpdateZoneCell(PlacementValidation self, Vector2Int a_position, PlacementZoneCell a_cell,
                GridManager.Grid a_activeGrid, Vector2Int a_gridPosition) {
            using (ThreadSafeHashSetPool<ZonedPropActorType>.Get(out HashSet<ZonedPropActorType> zones)) {
                PlacementVisual parent = self.Parent;
                ZonedPropActorType.GetConstructionZonesAtPos(parent.m_boundPlayerID, a_gridPosition, ref zones,
                    out bool isStartingLevel, out bool canPlaceAnywhere);
                bool valid;
                if (!a_activeGrid.TryGetCellAtCoord(a_gridPosition, out GridCell cell)) {
                    valid = false;
                } else {
                    InventoryMode mode = self.Parent.m_source.m_activeMode;
                    valid = mode.IsValidZone(mode.CurrentIndex, zones, isStartingLevel, canPlaceAnywhere, ref cell);
                }
                a_cell.gameObject.SetActive(!valid);
                if (!valid) {
                    self.Parent.SetCellColour(a_cell, zones);
                    self.Parent.m_labels.TryAdd(a_position, a_gridPosition, Grid2D.__f_m_level(a_activeGrid));
                }
            }
        }

        [Restores(PV, "GetOffset")]
        public static Vector3 PV_GetOffset(PlacementValidation self) => Vector3.zero;

        [Restores(PV, "SetVisualisation")]
        public static void PV_SetVisualisation<T>(T a_validation, int a_actorToClone, ActorType a_type, ref int a_localRotation,
                int a_parentRotation, int a_variation, bool a_loadVisual) where T : PlacementValidation {
            if (a_actorToClone <= 0) {
                if (!a_loadVisual) return;
                ActorVisualisationModule module = a_validation.ActorVisualisationModule;
                if ((object)module != null) module.m_fakeVisuals.Load(a_type, out ActorVisual _, true, true);
                module = a_validation.ActorVisualisationModule;
                if ((object)module != null) module.m_fakeVisuals.SetVariation(a_variation);
            } else {
                if (a_loadVisual) {
                    ActorVisualisationModule module = a_validation.ActorVisualisationModule;
                    if ((object)module != null) module.m_fakeVisuals.Load(a_actorToClone, true, out ActorVisual _, true);
                }
                if (FootprintModule.Component.Components.TryGet(a_actorToClone, out FootprintModule.Component footprintC))
                    a_localRotation = footprintC.LocalRotation;
                ActorManager manager = SingletonManager<ActorManager>.Instance;
                if (manager.m_actors.TryGetValue(a_actorToClone, out Actor actor)) {
                    if (Actor.__f_m_actorType(actor) is DockableActorType && Actor.__f_m_parentId(actor) > 0) {
                        if (DockModule.Component.Components.TryGet(Actor.__f_m_parentId(actor), out DockModule.Component dockC)
                            && dockC.Source.DockType == DockGrid.EDockType.Floor)
                            a_localRotation = PositionUtils.GetFootprintRotation(a_actorToClone);
                    }
                }
                if (!a_loadVisual) return;
            }
            ActorVisualisationModule rotModule = a_validation.ActorVisualisationModule;
            if ((object)rotModule == null) return;
            FakeActorVisual fake = rotModule.m_fakeVisuals;
            fake.m_localRotation = a_localRotation;
            fake.m_parentRotation = a_parentRotation;
            fake.TryApplyRotation();
        }

        [Restores(PV, ".ctor")]
        public static void PV_Ctor(PlacementValidation self) { }

        // ================================================================ TypePlacementValidation`2

        [Restores(TPV, "get_AllCoordinates")]
        public static HashSet<Vector2Int> TPV_get_AllCoordinates<T, TType>(TypePlacementValidation<T, TType> self)
            where T : CoordinateCollection, new() where TType : ScriptableObjectWithGUID
            => self.Coordinates.AllCoordinates;

        [Restores(TPV, "Set")]
        public static void TPV_Set<T, TType>(TypePlacementValidation<T, TType> self, int a_actorToClone, TType a_type, bool a_forceReset)
                where T : CoordinateCollection, new() where TType : ScriptableObjectWithGUID {
            if (!a_forceReset && self.ActorToClone == a_actorToClone) return;
            self.Type = a_type;
            self.ActorToClone = a_actorToClone;
            self.OnTargetSet();
            self.OnSet();
        }

        [Restores(TPV, "Set")]
        public static void TPV_Set<T, TType>(TypePlacementValidation<T, TType> self, TType a_type, bool a_forceReset)
                where T : CoordinateCollection, new() where TType : ScriptableObjectWithGUID {
            if (!a_forceReset && self.Type == a_type) return;
            self.Type = a_type;
            self.ActorToClone = -1;
            self.OnTargetSet();
            self.OnSet();
        }

        [Restores(TPV, "OnDeactivateInternal")]
        public static void TPV_OnDeactivateInternal<T, TType>(TypePlacementValidation<T, TType> self)
                where T : CoordinateCollection, new() where TType : ScriptableObjectWithGUID {
            self.Type = null;
            self.ActorToClone = -1;
        }

        [Restores(TPV, "OnTargetSet")]
        public static void TPV_OnTargetSet<T, TType>(TypePlacementValidation<T, TType> self)
                where T : CoordinateCollection, new() where TType : ScriptableObjectWithGUID { }

        [Restores(TPV, "OnSetInternal")]
        public static void TPV_OnSetInternal<T, TType>(TypePlacementValidation<T, TType> self)
                where T : CoordinateCollection, new() where TType : ScriptableObjectWithGUID {
            self.PopulateCoordinates();
        }

        [Restores(TPV, "ClearCoordinatesInternal")]
        public static void TPV_ClearCoordinatesInternal<T, TType>(TypePlacementValidation<T, TType> self)
                where T : CoordinateCollection, new() where TType : ScriptableObjectWithGUID {
            self.Coordinates.Clear();
        }

        [Restores(TPV, "ClearTargetInternal")]
        public static void TPV_ClearTargetInternal<T, TType>(TypePlacementValidation<T, TType> self)
                where T : CoordinateCollection, new() where TType : ScriptableObjectWithGUID {
            self.Type = null;
            self.ActorToClone = -1;
        }

        [Restores(TPV, "RefreshCell")]
        public static bool TPV_RefreshCell<T, TType>(TypePlacementValidation<T, TType> self, int a_boundPlayerID, GridCell a_rootCell,
                Vector2Int a_offset, GridCell a_cellToCheck, out bool a_isOpen, out PlacementCell.PlacementCellIcon a_cellIcon,
                out PropActorType.CellTerrainRule a_cellRule)
                where T : CoordinateCollection, new() where TType : ScriptableObjectWithGUID {
            return self.Coordinates.RefreshCell(a_boundPlayerID, a_rootCell, a_offset, a_cellToCheck, out a_isOpen, out a_cellIcon, out a_cellRule);
        }

        [Restores(TPV, ".ctor")]
        public static void TPV_Ctor<T, TType>(TypePlacementValidation<T, TType> self)
                where T : CoordinateCollection, new() where TType : ScriptableObjectWithGUID {
            self.Coordinates = Activator.CreateInstance<T>();
        }

        // ================================================================ ActorPlacementValidation`2

        [Restores(APV, "Set")]
        public static void APV_Set<T, TType>(ActorPlacementValidation<T, TType> self, int a_actorId, TType a_type, bool a_forceReset)
                where T : CoordinateCollection, new() where TType : ScriptableObjectWithGUID {
            if (!a_forceReset && self.ActorId == a_actorId && self.Type == a_type) return;
            self.ActorId = a_actorId;
            self.Type = a_type;
            self.OnTargetSet();
            self.OnSet();
        }

        [Restores(APV, "OnDeactivateInternal")]
        public static void APV_OnDeactivateInternal<T, TType>(ActorPlacementValidation<T, TType> self)
                where T : CoordinateCollection, new() where TType : ScriptableObjectWithGUID {
            self.Type = null;
            self.ActorToClone = -1;
            self.ActorId = -1;
        }

        [Restores(APV, "ClearTargetInternal")]
        public static void APV_ClearTargetInternal<T, TType>(ActorPlacementValidation<T, TType> self)
                where T : CoordinateCollection, new() where TType : ScriptableObjectWithGUID {
            self.Type = null;
            self.ActorToClone = -1;
            self.ActorId = -1;
        }

        // native .ctor only chains to the TypePlacementValidation`2 base ctor
        [Restores(APV, ".ctor")]
        public static void APV_Ctor<T, TType>(ActorPlacementValidation<T, TType> self)
                where T : CoordinateCollection, new() where TType : ScriptableObjectWithGUID { }
    }
}
