using System.Collections.Generic;
using UnityEngine;
using Grid = Core.Actors.Dockable.DockGrid;

namespace GGT.Recovery.States
{
    public static class RestoredDockGridPlacementCodex
    {
        private const string Owner = "Core.Actors.Dockable.DockGrid";

        [Restores(Owner, "IndexToCoord")]
        public static Vector2Int IndexToCoord(Grid self, int index)
        {
            int width = self.GridWidth;
            // The original x86 conversion returns int.MinValue for NaN and infinities.
            int row = width == 0 ? int.MinValue : Mathf.FloorToInt((float)index / width);
            return new Vector2Int(unchecked(index - row * width), row);
        }

        [Restores(Owner, "IsCellValidForActor")]
        public static bool IsCellValidForActor(Grid self, int x, int y, int ignoredActor)
        {
            if (x >= self.GridWidth || y >= self.GridHeight) return false;
            int index = RestoredDockGridCoordinatesCodex.CoordToIndex(self, x, y, true);
            if (!RestoredDockGridCoordinatesCodex.IsCellValid(self, index)) return false;
            if (RestoredDockGridCacheCodex.GetCellCache(self) == null) return true;
            var cache = RestoredDockGridCacheCodex.GetCellCache(self);
            return !cache.TryGetValue(index, out var occupants)
                || occupants.Contains(ignoredActor) || occupants.Count == 0;
        }

        [Restores(Owner, "CanFitAtCoord")]
        public static bool CanFitAtCoord(Grid self, Vector2Int size, int x, int y, int ignoredActor)
        {
            if (Grid.__f_m_storedActorPositions(self) == null && !RestoredDockGridCoordinatesCodex.HasInvalidCells(self))
                return unchecked(x + size.x - 1) < self.GridWidth && unchecked(y + size.y - 1) < self.GridHeight;
            for (int dx = 0; dx < size.x; dx++)
                for (int dy = 0; dy < size.y; dy++)
                    if (!IsCellValidForActor(self, unchecked(x + dx), unchecked(y + dy), ignoredActor))
                        return false;
            return true;
        }

        [Restores(Owner, "CanFitAtIndex")]
        public static bool CanFitAtIndex(Grid self, Vector2Int size, int index, int ignoredActor)
        {
            var coord = IndexToCoord(self, index);
            return CanFitAtCoord(self, size, coord.x, coord.y, ignoredActor);
        }

        [Restores(Owner, "CanAdd")]
        public static bool CanAdd(Grid self, int actor, int index) =>
            CanFitAtIndex(self, RestoredDockGridCacheCodex.GetSizeForActor(Grid.__f_m_dockType(self), actor), index, actor);

        [Restores(Owner, "CanAdd")]
        public static bool CanAdd(Grid self, Vector3Int size, int index, int ignoredActor) =>
            CanFitAtIndex(self, RestoredDockGridCoordinatesCodex.Get2DSize(Grid.__f_m_dockType(self), size), index, ignoredActor);

        [Restores(Owner, "CanAdd")]
        public static bool CanAdd(Grid self, Vector2Int size)
        {
            if (Grid.__f_m_storedActorPositions(self) == null && size.x < self.GridWidth && size.y < self.GridHeight)
                return true;
            for (int y = 0; y < self.GridHeight; y++)
                for (int x = 0; x < self.GridWidth; x++)
                    if (CanFitAtCoord(self, size, x, y, -1)) return true;
            return false;
        }

        [Restores(Owner, "CanAdd")]
        public static bool CanAdd(Grid self, int actor) =>
            CanAdd(self, RestoredDockGridCacheCodex.GetSizeForActor(Grid.__f_m_dockType(self), actor));

        [Restores(Owner, "CanAdd")]
        public static bool CanAdd(Grid self, Vector3Int size) =>
            CanAdd(self, RestoredDockGridCoordinatesCodex.Get2DSize(Grid.__f_m_dockType(self), size));

        [Restores(Owner, "CanAdd")]
        public static bool CanAdd(Grid self, int actor, ref List<int> validIndices)
        {
            var size = RestoredDockGridCacheCodex.GetSizeForActor(Grid.__f_m_dockType(self), actor);
            bool found = false;
            for (int y = 0; y < self.GridHeight; y++)
                for (int x = 0; x < self.GridWidth; x++)
                    if (CanFitAtCoord(self, size, x, y, -1))
                    {
                        found = true;
                        validIndices.Add(RestoredDockGridCoordinatesCodex.CoordToIndex(self, x, y, true));
                    }
            return found;
        }

        [Restores(Owner, "Add")]
        public static bool Add(Grid self, int actor, int index)
        {
            var size = RestoredDockGridCacheCodex.GetSizeForActor(Grid.__f_m_dockType(self), actor);
            var coord = IndexToCoord(self, index);
            return CanFitAtCoord(self, size, coord.x, coord.y, -1)
                && RestoredDockGridStorageCodex.AddActorToGrid(self, actor, coord);
        }

        [Restores(Owner, "Move")]
        public static bool Move(Grid self, int actor, Vector2Int coordinate) =>
            Move(self, actor, RestoredDockGridCoordinatesCodex.CoordToIndex(self, coordinate, true));

        [Restores(Owner, "Move")]
        public static bool Move(Grid self, int actor, int index)
        {
            if (!RestoredDockGridStorageCodex.RemoveActorFromGrid(self, actor, out var previous)) return false;
            if (Add(self, actor, index)) return true;
            RestoredDockGridStorageCodex.AddActorToGrid(self, actor, previous);
            return false;
        }
    }
}
