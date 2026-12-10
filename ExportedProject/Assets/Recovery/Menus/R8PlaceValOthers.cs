using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using Core.UI.Inventory.Modes;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Modules;
using Core.UI.WorldSpace.Placement;
using Core.UI.WorldSpace.Validation;
using Core.Utils;
using Core.Visuals;
using Core.Zones;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // PlacementValidation_ActorMove / _ActorInspect / _Zone / _Terrain / _BlockerZone. Translated from objdis of each type.
    public static class R8PlaceValOthers {
        const string AM = "Core.UI.WorldSpace.Validation.PlacementValidation_ActorMove";
        const string AI = "Core.UI.WorldSpace.Validation.PlacementValidation_ActorInspect";
        const string ZN = "Core.UI.WorldSpace.Validation.PlacementValidation_Zone";
        const string TR = "Core.UI.WorldSpace.Validation.PlacementValidation_Terrain";
        const string BZ = "Core.UI.WorldSpace.Validation.PlacementValidation_BlockerZone";

        // ================================================================ ActorMove

        [Restores(AM, "OnTargetSet")]
        public static void AM_OnTargetSet(PlacementValidation_ActorMove self) {
            PlacementValidation.SetVisualisation(self, self.ActorToClone, self.Type, ref self.m_rotation, 0, 0, true);
        }

        [Restores(AM, "ClearTargetInternal")]
        public static void AM_ClearTargetInternal(PlacementValidation_ActorMove self) {
            // inlined TypePlacementValidation`2.ClearTargetInternal
            self.Type = null;
            self.ActorToClone = -1;
            PlacementValidation_ActorMove.__bf_IsCreate(self) = true;
            self.m_rotation = 0;
            ActorVisualisationModule module = self.ActorVisualisationModule;
            if ((object)module == null) return;
            module.m_fakeVisuals.Clear();
        }

        [Restores(AM, "PopulateCoordinates")]
        public static void AM_PopulateCoordinates(PlacementValidation_ActorMove self) {
            self.Coordinates.Rotation = self.m_rotation;
            // inlined ActorCoordinateCollection`1.Populate(Type, ActorToClone)
            CoordinateCollection_ActorMove coordinates = self.Coordinates;
            ActorType type = self.Type;
            coordinates.ActorId = self.ActorToClone;
            ((CoordinateCollection<ActorType>)coordinates).Populate(type);
            if (!self.IsCreate) {
                self.m_staticOffset = Vector3.zero;
                return;
            }
            self.m_staticOffset = Vector3.zero;
            RectInt bounds = FootprintModule.GetBounds(self.Coordinates.AllCoordinates, true);
            self.m_staticOffset.x = bounds.width * 0.5f + bounds.x;
            self.m_staticOffset.z = bounds.height * 0.5f + bounds.y;
        }

        [Restores(AM, "GetOffset")]
        public static Vector3 AM_GetOffset(PlacementValidation_ActorMove self) =>
            self.IsCreate ? self.m_staticOffset : Vector3.zero;

        [Restores(AM, "OnRotationUpdated")]
        public static void AM_OnRotationUpdated(PlacementValidation_ActorMove self, int a_rotation) {
            self.m_rotation = a_rotation;
            ActorVisualisationModule module = self.ActorVisualisationModule;
            if ((object)module != null) {
                FakeActorVisual fake = module.m_fakeVisuals;
                fake.m_localRotation = self.m_rotation;
                fake.m_parentRotation = 0;
                fake.TryApplyRotation();
            }
            self.OnSet();
        }

        [Restores(AM, "ClearRotationNoUpdate")]
        public static void AM_ClearRotationNoUpdate(PlacementValidation_ActorMove self) {
            self.m_rotation = 0;
        }

        [Restores(AM, "get_VariationIndex")]
        public static int AM_get_VariationIndex(PlacementValidation_ActorMove self) {
            if (self.ActorVisualisationModule != null && self.ActorVisualisationModule.m_fakeVisuals != null)
                return self.ActorVisualisationModule.m_fakeVisuals.m_variationIndex;
            return -1;
        }

        [Restores(AM, "OnVariationUpdated")]
        public static void AM_OnVariationUpdated(PlacementValidation_ActorMove self, int a_variationIndex) {
            ActorVisualisationModule module = self.ActorVisualisationModule;
            if ((object)module == null) return;
            module.m_fakeVisuals.SetVariation(a_variationIndex);
        }

        [Restores(AM, "OnCustomisationUpdate")]
        public static void AM_OnCustomisationUpdate(PlacementValidation_ActorMove self,
                Dictionary<VisualSpiceBind.SpiceBindMapping, CustomisationComponent.Data> a_data, int a_colourId) {
            PlacementValidation_ActorMove.__bf_ColourId(self) = a_colourId;
            self.Customisation.Clear();
            foreach (KeyValuePair<VisualSpiceBind.SpiceBindMapping, CustomisationComponent.Data> entry in a_data)
                self.Customisation.Add(entry.Key, entry.Value);
            ActorVisualisationModule module = self.ActorVisualisationModule;
            if ((object)module == null) return;
            module.m_fakeVisuals.SetCustomisation(self.Customisation, self.ColourId);
        }

        [Restores(AM, ".ctor")]
        public static void AM_Ctor(PlacementValidation_ActorMove self) {
            PlacementValidation_ActorMove.__bf_Customisation(self) = new Dictionary<VisualSpiceBind.SpiceBindMapping, CustomisationComponent.Data>();
            PlacementValidation_ActorMove.__bf_IsCreate(self) = true;
        }

        // ================================================================ ActorInspect

        [Restores(AI, "get_UpdateZoneCells")]
        public static bool AI_get_UpdateZoneCells(PlacementValidation_ActorInspect self) => false;

        [Restores(AI, "get_ShowZoneContainer")]
        public static bool AI_get_ShowZoneContainer(PlacementValidation_ActorInspect self) => false;

        [Restores(AI, "PopulateCoordinates")]
        public static void AI_PopulateCoordinates(PlacementValidation_ActorInspect self) {
            // inlined ActorCoordinateCollection`1.Populate(Type, ActorId)
            CoordinateCollection_ActorInspect coordinates = self.Coordinates;
            ActorType type = self.Type;
            coordinates.ActorId = self.ActorId;
            ((CoordinateCollection<ActorType>)coordinates).Populate(type);
            VisualModule.VisualModeSelectable.TryGetVariationIndex(self.ActorId, out self.m_variationIndex);
        }

        // native .ctor only chains to the base ctor
        [Restores(AI, ".ctor")]
        public static void AI_Ctor(PlacementValidation_ActorInspect self) { }

        // ================================================================ Zone

        [Restores(ZN, "UpdateZoneCell")]
        public static void ZN_UpdateZoneCell(PlacementValidation_Zone self, Vector2Int a_position, PlacementZoneCell a_cell,
                GridManager.Grid a_activeGrid, Vector2Int a_gridPosition) {
            bool show = InventoryMode_Generic_Zones.TrySetCellColour(a_cell, self.Parent.m_source, a_activeGrid, a_gridPosition);
            a_cell.gameObject.SetActive(show);
        }

        [Restores(ZN, "PopulateCoordinates")]
        public static void ZN_PopulateCoordinates(PlacementValidation_Zone self) {
            // inlined CoordinateCollection`1<int>.Populate(ActorId)
            CoordinateCollection_Zones coordinates = self.Coordinates;
            coordinates.Source = self.ActorId;
            coordinates.PopulateInternal();
        }

        [Restores(ZN, ".ctor")]
        public static void ZN_Ctor(PlacementValidation_Zone self) { }

        // ================================================================ Terrain

        [Restores(TR, "PopulateCoordinates")]
        public static void TR_PopulateCoordinates(PlacementValidation_Terrain self) {
            self.Coordinates.Populate(self.Type);
        }

        [Restores(TR, ".ctor")]
        public static void TR_Ctor(PlacementValidation_Terrain self) { }

        // ================================================================ BlockerZone

        [Restores(BZ, "PopulateCoordinates")]
        public static void BZ_PopulateCoordinates(PlacementValidation_BlockerZone self) {
            if (self.Type == null) return;
            // inlined ActorCoordinateCollection`1.Populate(Type, ActorId)
            CoordinateCollection_BlockerZone coordinates = self.Coordinates;
            ActorType type = self.Type;
            coordinates.ActorId = self.ActorId;
            ((CoordinateCollection<ActorType>)coordinates).Populate(type);
        }

        [Restores(BZ, "UpdateZoneCell")]
        public static void BZ_UpdateZoneCell(PlacementValidation_BlockerZone self, Vector2Int a_position, PlacementZoneCell a_cell,
                GridManager.Grid a_activeGrid, Vector2Int a_gridPosition) {
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> zones)) {
                ZonedPropActorType.GetZonesAtPosition(a_gridPosition, Grid2D.__f_m_level(a_activeGrid), false, ref zones, false);
                SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData(out ZoneBlockerCache cache);
                foreach (int zone in zones) {
                    // inlined ZoneBlockerCache.AvailableBuildMenuBlockers
                    if (ZoneBlockerCache.__f_m_buildMenuBlockersDirty(cache)) cache.RebuildAvailableMenuBlockers();
                    List<int> available = ZoneBlockerCache.__f_m_availableBuildMenuBlockers(cache);
                    if (!available.Contains(zone)) continue;
                    a_cell.gameObject.SetActive(true);
                    Color colour = InventoryMode_Blockers.GetZoneColour(zone);
                    float alpha = self.Coordinates.ActorId == zone ? 0.8f : 0.4f;
                    Color tinted = new Color(colour.r, colour.g, colour.b, alpha);
                    a_cell.SetColour(tinted, tinted);
                    return;
                }
                a_cell.gameObject.SetActive(false);
            }
        }

        [Restores(BZ, ".ctor")]
        public static void BZ_Ctor(PlacementValidation_BlockerZone self) { }
    }
}
