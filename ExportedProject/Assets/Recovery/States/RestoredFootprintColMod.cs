using System.Collections.Generic;
using Core.Actors.Modules;
using UnityEngine;

namespace GGT.Recovery.States {
    // FootprintCollisionModifierModule.Component (ISIL FootprintCollisionModifierModule_NestedType_Component.txt): the default
    // module of construction sites; FootprintModule.Component.get_Colliders asks it for the per-cell collider flags.
    public static class RestoredFootprintColMod {
        const string T = "Core.Actors.Modules.FootprintCollisionModifierModule/Component";

        // One entry per footprint cell: ALL when the cell is blocked (every cell when CellsToBlock is empty), otherwise the
        // flag the cell already had in a_currentColliders.
        [Restores(T, "TryModifyColliders")]
        public static List<FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag>> TryModifyColliders(
            ref FootprintCollisionModifierModule.Component self, ref FootprintModule.Component a_footprintC,
            List<FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag>> a_currentColliders) {
            List<Vector2Int> footprint = a_footprintC.Footprint;
            var result = new List<FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag>>();
            foreach (Vector2Int cell in footprint) {
                bool block = self.Source.CellsToBlock.Count == 0 || self.Source.CellsToBlock.Contains(cell);
                var data = new FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag>();
                data.Coordinate = cell;
                data.Data = block ? FootprintModule.FootprintColliderFlag.ALL : self.GetCurrent(cell, a_currentColliders);
                result.Add(data);
            }
            return result;
        }

        [Restores(T, "GetCurrent")]
        public static FootprintModule.FootprintColliderFlag GetCurrent(ref FootprintCollisionModifierModule.Component self,
            Vector2Int a_coord, List<FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag>> a_current) {
            if (a_current != null)
                foreach (FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag> entry in a_current)
                    if (entry.Coordinate == a_coord) return entry.Data;
            return FootprintModule.FootprintColliderFlag.NONE;
        }

        [Restores(T, "SetDefaultValues")]
        public static void SetDefaultValues(ref FootprintCollisionModifierModule.Component self) { }
    }
}
