using System;
using System.Collections.Generic;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Modules;
using UnityEngine;
using BoundsRef = Core.UI.WorldSpace.Modules.BoundsVisualisationModule.BoundsRef;
using BoundsColors = Core.UI.WorldSpace.Modules.BoundsVisualisationModule.BoundsColors;
using BoundsMaterials = Core.UI.WorldSpace.Modules.BoundsVisualisationModule.BoundsMaterials;
using TintMode = Core.UI.WorldSpace.Modules.BoundsVisualisationModule.EBoundsTintMode;

namespace GGT.Recovery.States
{
    public static class RestoredBoundsVisualFoundationCodex
    {
        private const string Visual = "Core.UI.WorldSpace.BoundsVisual";
        private const string Module = "Core.UI.WorldSpace.Modules.BoundsVisualisationModule";
        private const string Reference = Module + "/BoundsRef";
        private const string Materials = Module + "/BoundsMaterials";

        [Restores(Visual, "get_CubeMaterial")]
        public static Material GetCubeMaterial(BoundsVisual self)
        {
            return self.m_boundsCubeRenderer.sharedMaterial;
        }

        [Restores(Visual, "get_LineMaterial")]
        public static Material GetLineMaterial(BoundsVisual self)
        {
            return self.m_boundsCubeLines[0].sharedMaterial;
        }

        [Restores(Visual, "Set")]
        public static void Set(BoundsVisual self, BoundsMaterials materials)
        {
            self.m_boundsCubeRenderer.sharedMaterial = materials.CubeMatInst;
            foreach (var line in self.m_boundsCubeLines)
            {
                line.sharedMaterial = materials.LineMatInst;
            }
        }

        [Restores(Visual, "SetVisible")]
        public static void SetVisible(BoundsVisual self, bool visible)
        {
            self.m_boundsCubeRenderer.forceRenderingOff = !visible;
            foreach (var line in self.m_boundsCubeLines)
            {
                line.forceRenderingOff = !visible;
            }
        }

        [Restores(Reference, ".ctor")]
        public static void ConstructReference(ref BoundsRef self, int actorId, string boundsId)
        {
            self.ActorId = actorId;
            self.BoundsId = boundsId;
        }

        [Restores(Reference, "Equals")]
        public static bool EqualsReference(ref BoundsRef self, BoundsRef other)
        {
            return self.ActorId == other.ActorId && self.BoundsId == other.BoundsId;
        }

        [Restores(Reference, "Equals")]
        public static bool EqualsObject(ref BoundsRef self, object other)
        {
            return other is BoundsRef value && self.ActorId == value.ActorId && self.BoundsId == value.BoundsId;
        }

        [Restores(Reference, "GetHashCode")]
        public static int GetHashCode(ref BoundsRef self)
        {
            return HashCode.Combine(self.ActorId, self.BoundsId);
        }

        [Restores(Materials, ".ctor")]
        public static void ConstructMaterials(BoundsMaterials self, BoundsColors colors, Material cube, Material line)
        {
            self.CubeMatInst = new Material(cube);
            self.LineMatInst = new Material(line);
            self.UpdateBoundsTint(colors);
        }

        [Restores(Materials, "UpdateBoundsTint")]
        public static void UpdateBoundsTint(BoundsMaterials self, BoundsColors colors)
        {
            self.CubeMatInst.SetColor("_TintColor", colors.m_fillCol);
            self.CubeMatInst.SetColor("_SubColor", colors.m_edgeFadeCol);
            self.LineMatInst.SetColor("_TintColor", colors.m_lineCol);
        }

        [Restores(Module, ".ctor")]
        public static void ConstructModule(BoundsVisualisationModule self)
        {
            self.m_tintMaterials = new Dictionary<TintMode, BoundsMaterials>();
            self.m_activeBounds = new Dictionary<BoundsRef, BoundsVisual>();
        }

        [Restores(Module, "GetColours")]
        public static BoundsColors GetColours(BoundsVisualisationModule self, TintMode mode)
        {
            foreach (var colors in self.m_boundsColours)
            {
                if (colors.Mode == mode)
                {
                    return colors;
                }
            }
            return new BoundsColors();
        }

        [Restores(Module, "SetMaterials")]
        public static void SetMaterials(BoundsVisualisationModule self, BoundsVisual visual, TintMode mode)
        {
            if (!self.m_tintMaterials.TryGetValue(mode, out var materials))
            {
                BoundsColors colors = self.GetColours(mode);
                materials = new BoundsMaterials(colors, visual.CubeMaterial, visual.LineMaterial);
                self.m_tintMaterials.Add(mode, materials);
            }
            visual.Set(materials);
        }
    }
}
