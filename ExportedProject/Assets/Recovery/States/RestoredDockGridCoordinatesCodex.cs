using System;
using System.Collections.Generic;
using UnityEngine;
using Grid = Core.Actors.Dockable.DockGrid;

namespace GGT.Recovery.States
{
    public static class RestoredDockGridCoordinatesCodex
    {
        [Restores("Core.Actors.Dockable.DockGrid", ".ctor")]
        public static void Construct(Grid self, Grid.EDockType type, int width, int height)
        {
            Grid.__f_m_dockType(self) = type;
            Grid.__f_m_realWidth(self) = width;
            Grid.__f_m_realHeight(self) = height;
        }

        [Restores("Core.Actors.Dockable.DockGrid", ".ctor")]
        public static void Construct(Grid self, Grid.EDockType type, int width, int height, List<Vector2Int> invalid)
        {
            Construct(self, type, width, height);
            if (invalid != null && invalid.Count > 0)
                BuildInvalidCells(self, invalid);
        }

        [Restores("Core.Actors.Dockable.DockGrid", "BuildInvalidCells")]
        public static void BuildInvalidCells(Grid self, List<Vector2Int> invalid)
        {
            var indices = new HashSet<int>();
            Grid.__f_m_invalidCells(self) = indices;
            foreach (var cell in invalid)
            {
                for (int y = 0; y < 2; y++)
                    for (int x = 0; x < 2; x++)
                        indices.Add(CoordToIndex(self, unchecked(cell.x * 2 + x), unchecked(cell.y * 2 + y), true));
            }
        }

        [Restores("Core.Actors.Dockable.DockGrid", "get_HasInvalidCells")]
        public static bool HasInvalidCells(Grid self) => Grid.__f_m_invalidCells(self)?.Count > 0;

        [Restores("Core.Actors.Dockable.DockGrid", "IsCellValid")]
        public static bool IsCellValid(Grid self, int index) => !HasInvalidCells(self) || !Grid.__f_m_invalidCells(self).Contains(index);

        [Restores("Core.Actors.Dockable.DockGrid", "IsCellValid")]
        public static bool IsCellValid(Grid self, Vector2Int coordinate) =>
            !HasInvalidCells(self) || IsCellValid(self, CoordToIndex(self, coordinate.x, coordinate.y, true));

        [Restores("Core.Actors.Dockable.DockGrid", "CoordToIndex")]
        public static int CoordToIndex(Grid self, int x, int y, bool clamp)
        {
            // The original clamps both overloads even when the supplied flag is false.
            int width = self.GridWidth, height = self.GridHeight;
            x = x < 0 ? 0 : Math.Min(x, unchecked(width - 1));
            y = y < 0 ? 0 : Math.Min(y, unchecked(height - 1));
            return unchecked(x + y * width);
        }

        [Restores("Core.Actors.Dockable.DockGrid", "CoordToIndex")]
        public static int CoordToIndex(Grid self, Vector2Int position, bool clamp) =>
            CoordToIndex(self, position.x, position.y, clamp);

        [Restores("Core.Actors.Dockable.DockGrid", "ItemSizeCoordsToIndex")]
        public static int ItemCoordToIndex(Grid self, int x, int y, bool clamp) =>
            CoordToIndex(self, unchecked(x * 2), unchecked(y * 2), clamp);

        [Restores("Core.Actors.Dockable.DockGrid", "TryGetCoordsToIndex")]
        public static bool TryGetCoordsToIndex(Grid self, int x, int y, out int index)
        {
            index = -1;
            if (x < 0 || x > self.GridWidth || y < 0 || y > self.GridHeight)
                return false;
            index = CoordToIndex(self, x, y, true);
            return true;
        }

        [Restores("Core.Actors.Dockable.DockGrid", "To2DCoords")]
        public static Vector2Int To2DCoords(Grid.EDockType type, Vector3Int coordinates)
        {
            switch ((int)type)
            {
                case 0: return new Vector2Int(coordinates.x, coordinates.z);
                case 1: return new Vector2Int(coordinates.x, coordinates.y);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.Actors.Dockable.DockGrid", "Get2DSize")]
        public static Vector2Int Get2DSize(Grid.EDockType type, Vector3Int size) => To2DCoords(type, size) * 2;

        [Restores("Core.Actors.Dockable.DockGrid", "get_Size3D")]
        public static Vector3Int Size3D(Grid self)
        {
            switch ((int)Grid.__f_m_dockType(self))
            {
                case 0: return new Vector3Int(self.GridWidth, 0, self.GridHeight);
                case 1: return new Vector3Int(self.GridWidth, self.GridHeight, 0);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.Actors.Dockable.DockGrid", "GetTotalWorldSize")]
        public static Vector3 GetTotalWorldSize(Grid self, float unit)
        {
            switch ((int)Grid.__f_m_dockType(self))
            {
                case 0: return new Vector3(self.RealWidth * unit, 0f, self.RealHeight * unit);
                case 1: return new Vector3(self.RealWidth * unit, self.RealHeight * unit, 0f);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.Actors.Dockable.DockGrid", "get_IsEmpty")]
        public static bool IsEmpty(Grid self) => (Grid.__f_m_storedActorPositions(self)?.Count ?? 0) == 0;

        [Restores("Core.Actors.Dockable.DockGrid", "get_StoredActorPositions")]
        public static Dictionary<int, Vector2Int> GetStoredActorPositions(Grid self) => Grid.__f_m_storedActorPositions(self);

        [Restores("Core.Actors.Dockable.DockGrid", "TryGetActorPosition")]
        public static bool TryGetActorPosition(Grid self, int actor, out Vector2Int position) =>
            Grid.__f_m_storedActorPositions(self).TryGetValue(actor, out position);
    }
}
