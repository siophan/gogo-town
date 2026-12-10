using Core.Commands;
using Core.Input.Wrapper;
using Core.UI.Inventory.Modes;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Modules;
using Core.UI.WorldSpace.Validation;
using Core.Visuals;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // InventoryMode_Generic_Dockables leftovers of pass 7 (ISIL InventoryMode_Generic_Dockables.txt + objdis).
    // DockableItem: +0xB0 Data. PlacementValidation_Dockable: +0x28 m_currentDock, +0x2C m_targetIndex, +0x50 m_rotation.
    public static class R8InvRestDockables {
        const string D = "Core.UI.Inventory.Modes.InventoryMode_Generic_Dockables";

        // RawGridPosition minus the floored placement offset, y = 0 (inlined in native).
        static Vector3 CellPosition(PlacementVisual a_visual) {
            int offsetX = Mathf.FloorToInt(a_visual.PosOffset.x);
            int offsetZ = Mathf.FloorToInt(a_visual.PosOffset.z);
            Vector3 raw = a_visual.RawGridPosition;
            return new Vector3(raw.x - offsetX, 0f, raw.z - offsetZ);
        }

        [Restores(D, "TryPlaceProp")]
        public static bool TryPlaceProp(InventoryMode_Generic_Dockables self, InventoryMode_Generic_Dockables.DockableItem a_item) {
            if (!self.Inventory.ValidVisual.TryGetValidationMode(out PlacementValidation_Dockable validation)) return false;
            if (!CMD_Build_PlaceDockable.CanPlace(self.Inventory.OwnerActorId, a_item.Data, validation.m_rotation, CellPosition(self.Inventory.ValidVisual),
                                                  0, validation.m_currentDock, validation.m_targetIndex)) return false;
            int owner = self.Inventory.OwnerActorId;
            Vector3 position = CellPosition(self.Inventory.ValidVisual);
            int rotation = validation.m_rotation;
            ActorVisualisationModule visualisation = validation.ActorVisualisationModule;
            int variation;
            if (visualisation != null && visualisation.m_fakeVisuals != null) variation = validation.ActorVisualisationModule.m_fakeVisuals.m_variationIndex;
            else variation = -1;
            ActorVisualisationModule module = validation.ActorVisualisationModule;
            var customisation = (object)module != null ? module.m_fakeVisuals.m_customisation : null;
            CMD_Build_PlaceDockable.Run(owner, 0, a_item.Data, 0, validation.m_currentDock, validation.m_targetIndex, position, rotation, variation, customisation);
            return true;
        }

        [Restores(D, "GetPerspectiveVector")]
        public static Vector3 GetPerspectiveVector(PlayerWrapper_Local a_wrapperLocal, Vector3 a_screenPos) {
            Camera camera = a_wrapperLocal.m_cameraModule.Camera;
            a_screenPos.z = 0f;
            Vector3 world = camera.ScreenToWorldPoint(a_screenPos);
            Vector3 cameraPosition = camera.transform.position;
            return (cameraPosition - world).normalized;
        }
    }
}
