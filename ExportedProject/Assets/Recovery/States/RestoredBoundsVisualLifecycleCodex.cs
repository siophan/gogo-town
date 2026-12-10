using Core.Managers.Common;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Modules;
using UnityEngine;
using BoundsRef = Core.UI.WorldSpace.Modules.BoundsVisualisationModule.BoundsRef;
using TintMode = Core.UI.WorldSpace.Modules.BoundsVisualisationModule.EBoundsTintMode;

namespace GGT.Recovery.States
{
    public static class RestoredBoundsVisualLifecycleCodex
    {
        private const string TypeName = "Core.UI.WorldSpace.Modules.BoundsVisualisationModule";

        [Restores(TypeName, "GetBounds")]
        public static BoundsVisual GetBounds(BoundsVisualisationModule self)
        {
            return PoolManager.Instance.GetPoolForPrefab(self.m_boundsPrefab).Get(self.m_container);
        }

        [Restores(TypeName, "ReturnBounds")]
        public static void ReturnBounds(BoundsVisualisationModule self, BoundsVisual visual)
        {
            PoolManager.Instance.GetPoolForPrefab(self.m_boundsPrefab).Return(visual);
        }

        [Restores(TypeName, "ShowBounds")]
        public static void ShowBounds(BoundsVisualisationModule self, int actorId, string boundsId, Bounds bounds, TintMode mode)
        {
            if (mode == TintMode.SELECTED && self.m_activeItem != actorId)
            {
                self.HideBounds(self.m_activeItem);
            }
            var key = new BoundsRef(actorId, boundsId);
            if (self.m_activeBounds.ContainsKey(key))
            {
                return;
            }
            BoundsVisual visual = self.GetBounds();
            self.m_activeBounds.Add(key, visual);
            if (mode == TintMode.SELECTED)
            {
                self.m_activeItem = actorId;
            }
            visual.transform.position = bounds.center;
            visual.transform.localScale = bounds.size;
            self.SetMaterials(visual, mode);
        }

        [Restores(TypeName, "HideBounds")]
        public static void HideBounds(BoundsVisualisationModule self, int actorId)
        {
            var key = new BoundsRef(actorId, "");
            if (self.m_activeBounds.TryGetValue(key, out var visual))
            {
                if (self.m_activeItem == actorId)
                {
                    self.m_activeItem = -1;
                }
                self.ReturnBounds(visual);
                self.m_activeBounds.Remove(key);
            }
        }

        [Restores(TypeName, "ClearAllBounds")]
        public static void ClearAllBounds(BoundsVisualisationModule self)
        {
            self.m_activeItem = -1;
            foreach (var entry in self.m_activeBounds)
            {
                self.ReturnBounds(entry.Value);
            }
            self.m_activeBounds.Clear();
        }

        [Restores(TypeName, "DeactivateInternal")]
        public static void DeactivateInternal(BoundsVisualisationModule self)
        {
            self.ClearAllBounds();
        }

        [Restores(TypeName, "ClearValidationMode")]
        public static void ClearValidationMode(BoundsVisualisationModule self)
        {
            self.ClearAllBounds();
        }

        [Restores(TypeName, "SetVisible")]
        public static void SetVisible(BoundsVisualisationModule self, bool visible)
        {
            foreach (var visual in self.m_activeBounds.Values)
            {
                visual.SetVisible(visible);
            }
        }
    }
}
