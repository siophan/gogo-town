using Core.Actors.Types;
using Core.UI.WorldSpace;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // Build-mode placement visuals: the pooled cell / zone cell / sub grid cell views, the placement grid quad and BoundsVisual.
    // Translated from isil-annotated/PlacementCell.txt, PlacementCellVisual.txt, PlacementZoneCell.txt, PlacementSubGridCell.txt,
    // PlacementGrid.txt, BoundsVisual.txt (Grid.SetPosition / ZoneCell.SetPosition / Cell.SetIcon checked against objdis).
    // Renderer.SetMaterial is the native body of Renderer.sharedMaterial's setter.
    public static class R8PlaceVisCells {
        const string CELL = "Core.UI.WorldSpace.PlacementCell";
        const string CELLVIS = "Core.UI.WorldSpace.PlacementCellVisual";
        const string ZONE = "Core.UI.WorldSpace.PlacementZoneCell";
        const string SUB = "Core.UI.WorldSpace.PlacementSubGridCell";
        const string GRID = "Core.UI.WorldSpace.PlacementGrid";
        const string BOUNDS = "Core.UI.WorldSpace.BoundsVisual";

        // ---------------- PlacementCell ----------------

        [Restores(CELL, ".ctor")]
        public static void Cell_Ctor(PlacementCell self) { }

        [Restores(CELLVIS, ".ctor")]
        public static void CellVisual_Ctor(PlacementCellVisual self) { }

        [Restores(CELL, "get_ActiveVisual")]
        public static PlacementCellVisual Cell_get_ActiveVisual(PlacementCell self) {
            return self.m_isHorizontal ? self.m_horizontalVisual : self.m_verticalVisual;
        }

        [Restores(CELL, "OnTakenFromPool")]
        public static void Cell_OnTakenFromPool(PlacementCell self) {
            self.transform.localScale = Vector3.one;
            self.transform.rotation = Quaternion.identity;
            self.m_horizontalVisual.gameObject.SetActive(false);
            self.m_verticalVisual.gameObject.SetActive(false);
            // Inlined SetOrientation(true).
            self.m_isHorizontal = true;
            self.m_horizontalVisual.gameObject.SetActive(self.m_isHorizontal);
            self.m_verticalVisual.gameObject.SetActive(!self.m_isHorizontal);
        }

        [Restores(CELL, "OnReturnToPool")]
        public static void Cell_OnReturnToPool(PlacementCell self) {
            self.m_coordinates = Vector2Int.zero;
            self.transform.localScale = Vector3.one;
            self.transform.rotation = Quaternion.identity;
            self.m_horizontalVisual.gameObject.SetActive(false);
            self.m_verticalVisual.gameObject.SetActive(false);
            // Inlined SetOrientation(true).
            self.m_isHorizontal = true;
            self.m_horizontalVisual.gameObject.SetActive(self.m_isHorizontal);
            self.m_verticalVisual.gameObject.SetActive(!self.m_isHorizontal);
        }

        [Restores(CELL, "SetOrientation")]
        public static void Cell_SetOrientation(PlacementCell self, bool a_isHorizontal) {
            self.m_isHorizontal = a_isHorizontal;
            self.m_horizontalVisual.gameObject.SetActive(self.m_isHorizontal);
            self.m_verticalVisual.gameObject.SetActive(!self.m_isHorizontal);
        }

        [Restores(CELL, "SetValid")]
        public static void Cell_SetValid(PlacementCell self, bool a_isValid, bool a_isOpen) {
            PlacementCellVisual visual = self.m_isHorizontal ? self.m_horizontalVisual : self.m_verticalVisual;
            if (!a_isOpen)
                visual.BaseCell.sharedMaterial = a_isValid ? self.m_matFootprintValidCel : self.m_matFootprintInvalidCel;
            else
                visual.BaseCell.sharedMaterial = a_isValid ? self.m_matOpenValid : self.m_matOpenInvalid;
        }

        [Restores(CELL, "SetIcon")]
        public static void Cell_SetIcon(PlacementCell self, PlacementCell.PlacementCellIcon a_placementIconType, PropActorType.CellTerrainRule a_rule) {
            PlacementCellVisual visual = self.m_isHorizontal ? self.m_horizontalVisual : self.m_verticalVisual;
            visual.Icon.enabled = a_placementIconType != PlacementCell.PlacementCellIcon.NONE;
            switch (a_placementIconType) {
                case PlacementCell.PlacementCellIcon.WATER:
                    (self.m_isHorizontal ? self.m_horizontalVisual : self.m_verticalVisual).Icon.sharedMaterial = self.m_materialWaterIcon;
                    break;
                case PlacementCell.PlacementCellIcon.ROAD:
                    (self.m_isHorizontal ? self.m_horizontalVisual : self.m_verticalVisual).Icon.sharedMaterial = self.m_materialRoadIcon;
                    break;
                case PlacementCell.PlacementCellIcon.OPEN_WALKABLE:
                    (self.m_isHorizontal ? self.m_horizontalVisual : self.m_verticalVisual).Icon.sharedMaterial = self.m_materialWalkableIcon;
                    break;
                case PlacementCell.PlacementCellIcon.WALL:
                    (self.m_isHorizontal ? self.m_horizontalVisual : self.m_verticalVisual).Icon.sharedMaterial = self.m_materialWallIcon;
                    break;
                case PlacementCell.PlacementCellIcon.FROM_RULE:
                    (self.m_isHorizontal ? self.m_horizontalVisual : self.m_verticalVisual).Icon.sharedMaterial = a_rule.CustomMaterial;
                    break;
                case PlacementCell.PlacementCellIcon.SPRINKLER:
                    (self.m_isHorizontal ? self.m_horizontalVisual : self.m_verticalVisual).Icon.sharedMaterial = self.m_sprinklerIcon;
                    break;
            }
        }

        [Restores(CELL, "ClearIcon")]
        public static void Cell_ClearIcon(PlacementCell self) {
            (self.m_isHorizontal ? self.m_horizontalVisual : self.m_verticalVisual).Icon.enabled = false;
        }

        [Restores(CELL, "SetVisible")]
        public static void Cell_SetVisible(PlacementCell self, bool a_isVisible) {
            (self.m_isHorizontal ? self.m_horizontalVisual : self.m_verticalVisual).BaseCell.forceRenderingOff = !a_isVisible;
            (self.m_isHorizontal ? self.m_horizontalVisual : self.m_verticalVisual).Icon.forceRenderingOff = !a_isVisible;
        }

        // ---------------- PlacementZoneCell ----------------

        [Restores(ZONE, ".ctor")]
        public static void Zone_Ctor(PlacementZoneCell self) { }

        [Restores(ZONE, ".cctor")]
        public static void Zone_Cctor() {
            PlacementZoneCell.s_baseColorSV = Shader.PropertyToID("_TintColor");
            PlacementZoneCell.s_symbolColorSV = Shader.PropertyToID("_SymbolColor");
        }

        // Native ignores a_position (only (re)applies the property block; objdis confirms no transform call).
        [Restores(ZONE, "SetPosition")]
        public static void Zone_SetPosition(PlacementZoneCell self, Vector3 a_position) {
            if (self.m_mpb == null) self.m_mpb = new MaterialPropertyBlock();
            self.m_zoneCellMR.SetPropertyBlock(self.m_mpb);
        }

        [Restores(ZONE, "SetColour")]
        public static void Zone_SetColour(PlacementZoneCell self, Color a_baseColour, Color a_symbolColour) {
            if (self.m_mpb == null) self.m_mpb = new MaterialPropertyBlock();
            self.m_mpb.SetColor(PlacementZoneCell.s_baseColorSV, a_baseColour.gamma);
            self.m_mpb.SetColor(PlacementZoneCell.s_symbolColorSV, a_symbolColour.gamma);
            self.m_zoneCellMR.SetPropertyBlock(self.m_mpb);
        }

        [Restores(ZONE, "ResetColour")]
        public static void Zone_ResetColour(PlacementZoneCell self) {
            if (self.m_mpb != null) self.SetColour(self.DefaultBaseColour, self.DefaultSymbolColour);
        }

        [Restores(ZONE, "OnTakenFromPool")]
        public static void Zone_OnTakenFromPool(PlacementZoneCell self) { }

        [Restores(ZONE, "OnReturnToPool")]
        public static void Zone_OnReturnToPool(PlacementZoneCell self) {
            if (self.m_mpb != null) self.SetColour(self.DefaultBaseColour, self.DefaultSymbolColour);
        }

        [Restores(ZONE, "SetVisible")]
        public static void Zone_SetVisible(PlacementZoneCell self, bool a_isVisible) {
            self.m_zoneCellMR.forceRenderingOff = !a_isVisible;
        }

        // ---------------- PlacementSubGridCell ----------------

        [Restores(SUB, ".ctor")]
        public static void Sub_Ctor(PlacementSubGridCell self) { }

        [Restores(SUB, "OnTakenFromPool")]
        public static void Sub_OnTakenFromPool(PlacementSubGridCell self) {
            self.m_meshRenderer.sharedMaterial = self.m_freeCellMaterial;
        }

        [Restores(SUB, "OnReturnToPool")]
        public static void Sub_OnReturnToPool(PlacementSubGridCell self) { }

        [Restores(SUB, "SetOccupied")]
        public static void Sub_SetOccupied(PlacementSubGridCell self, bool a_isOccupied) {
            self.m_meshRenderer.sharedMaterial = a_isOccupied ? self.m_occupiedCellMaterial : self.m_freeCellMaterial;
        }

        [Restores(SUB, "SetVisible")]
        public static void Sub_SetVisible(PlacementSubGridCell self, bool a_bIsVisible) {
            self.m_meshRenderer.forceRenderingOff = !a_bIsVisible;
        }

        // ---------------- PlacementGrid ----------------

        [Restores(GRID, ".ctor")]
        public static void Grid_Ctor(PlacementGrid self) { }

        [Restores(GRID, ".cctor")]
        public static void Grid_Cctor() {
            PlacementGrid.s_positionSV = Shader.PropertyToID("_FadePosition");
        }

        [Restores(GRID, "EnsureMaterial")]
        public static void Grid_EnsureMaterial(PlacementGrid self) {
            if (self.m_matInst == null) {
                self.m_matInst = new Material(self.m_gridMR.sharedMaterial);
                self.m_gridMR.sharedMaterial = self.m_matInst;
            }
        }

        // a_playerID is unused natively.
        [Restores(GRID, "SetPosition")]
        public static void Grid_SetPosition(PlacementGrid self, Vector3 a_position, int a_playerID) {
            // Inlined EnsureMaterial.
            if (self.m_matInst == null) {
                self.m_matInst = new Material(self.m_gridMR.sharedMaterial);
                self.m_gridMR.sharedMaterial = self.m_matInst;
            }
            self.m_matInst.SetVector(PlacementGrid.s_positionSV, new Vector4(a_position.x, a_position.y, a_position.z, 0f));
            a_position.x = Mathf.Floor(a_position.x);
            a_position.y = 0f;
            a_position.z = Mathf.Floor(a_position.z);
            self.transform.position = a_position;
        }

        [Restores(GRID, "SetVisible")]
        public static void Grid_SetVisible(PlacementGrid self, bool a_isVisible) {
            self.m_gridMR.forceRenderingOff = !a_isVisible;
        }

        // ---------------- BoundsVisual (rest is in RestoredBoundsVisualFoundationCodex) ----------------

        [Restores(BOUNDS, ".ctor")]
        public static void Bounds_Ctor(BoundsVisual self) { }

        [Restores(BOUNDS, "OnTakenFromPool")]
        public static void Bounds_OnTakenFromPool(BoundsVisual self) { }

        [Restores(BOUNDS, "OnReturnToPool")]
        public static void Bounds_OnReturnToPool(BoundsVisual self) { }
    }
}
