using System;
using System.Collections.Generic;
using UnityEngine;
using Grid = Core.Actors.Dockable.DockGrid;

namespace GGT.Recovery.States
{
    public static class RestoredDockGridWorldPositionCodex
    {
        private const string Owner = "Core.Actors.Dockable.DockGrid";

        [Restores(Owner, "AddAtFirstAvailableIndex")]
        public static bool AddAtFirstAvailableIndex(Grid self, int actor)
        {
            using (ThreadSafeListPool<int>.Get(out List<int> candidates))
            {
                return RestoredDockGridPlacementCodex.CanAdd(self, actor, ref candidates)
                    && candidates.Count > 0 && RestoredDockGridPlacementCodex.Add(self, actor, candidates[0]);
            }
        }

        [Restores(Owner, "Get3DPosition")]
        public static Vector3 Get3DPosition(Vector2Int size, Grid.EDockType type, Vector2Int position, float unit)
        {
            float x = size.x * .5f * .5f + position.x * .5f;
            float y = size.y * .5f * .5f + position.y * .5f;
            switch ((int)type)
            {
                case 0: return new Vector3(x, 0f, y) * unit;
                case 1: return new Vector3(x, y, 0f) * unit;
                default: throw new ArgumentOutOfRangeException("a_dockType", type, null);
            }
        }

        [Restores(Owner, "TryGetActorLocalPosition")]
        public static bool TryGetActorLocalPosition(Grid self, int actor, float unit, out Vector3 position)
        {
            if (Grid.__f_m_storedActorPositions(self).TryGetValue(actor, out var coordinate))
            {
                var size = RestoredDockGridCacheCodex.GetSizeForActor(Grid.__f_m_dockType(self), actor);
                position = Get3DPosition(size, Grid.__f_m_dockType(self), coordinate, unit);
                return true;
            }
            position = Vector3.zero;
            return false;
        }

        [Restores(Owner, "UpgradeGridSize")]
        public static void UpgradeGridSize(Grid self) =>
            throw new Exception("Dock Grid Upgrade has not been implemented yet!");
    }
}
