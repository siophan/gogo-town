using System;
using System.Collections.Generic;
using UnityEngine;
using Grid = Core.Actors.Dockable.DockGrid;

namespace GGT.Recovery.States
{
    public static class RestoredDockGridStorageCodex
    {
        [Restores("Core.Actors.Dockable.DockGrid", "TryGetActorIndex")]
        public static bool TryGetActorIndex(Grid self, int actorId, out int index)
        {
            index = -1;
            if (!Grid.__f_m_storedActorPositions(self).TryGetValue(actorId, out var coordinate))
                return false;
            index = RestoredDockGridCoordinatesCodex.CoordToIndex(self, coordinate, true);
            return true;
        }

        [Restores("Core.Actors.Dockable.DockGrid", "AddActorToGrid")]
        public static bool AddActorToGrid(Grid self, int actorId, Vector2Int position)
        {
            ref var positions = ref Grid.__f_m_storedActorPositions(self);
            if (positions == null) positions = new Dictionary<int, Vector2Int>();
            if (!positions.TryAdd(actorId, position))
            {
                Debug.LogException(new Exception(string.Format("Actor {0} already exists", actorId)));
                return false;
            }
            Grid.__f_m_cellCacheDirty(self) = true;
            return true;
        }

        [Restores("Core.Actors.Dockable.DockGrid", "RemoveActorFromGrid")]
        public static bool RemoveActorFromGrid(Grid self, int actorId, out Vector2Int position)
        {
            position = Vector2Int.zero;
            var stored = Grid.__f_m_storedActorPositions(self);
            if (stored == null || !stored.TryGetValue(actorId, out position))
                return false;
            stored.Remove(actorId);
            Grid.__f_m_cellCacheDirty(self) = true;
            return true;
        }

        [Restores("Core.Actors.Dockable.DockGrid", "Remove")]
        public static bool Remove(Grid self, int actorId) => RemoveActorFromGrid(self, actorId, out _);
    }
}
