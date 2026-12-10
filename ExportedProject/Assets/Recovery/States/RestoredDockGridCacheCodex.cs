using System;
using System.Collections.Generic;
using UnityEngine;
using Grid = Core.Actors.Dockable.DockGrid;

namespace GGT.Recovery.States
{
    public static class RestoredDockGridCacheCodex
    {
        [Restores("Core.Actors.Dockable.DockGrid", "SetSizeDelegate")]
        public static void SetSizeDelegate(Grid.GetSizeDelegate size) => Grid.__f_s_customSizeDelegate() = size;

        [Restores("Core.Actors.Dockable.DockGrid", "GetSizeForActor")]
        public static Vector2Int GetSizeForActor(Grid.EDockType type, int actorId)
        {
            var size = Grid.__f_s_customSizeDelegate();
            if (size == null) throw new Exception("No size delegate defined for DockGrid");
            return RestoredDockGridCoordinatesCodex.Get2DSize(type, size(actorId));
        }

        [Restores("Core.Actors.Dockable.DockGrid", "get_CellCache")]
        public static Dictionary<int, List<int>> GetCellCache(Grid self)
        {
            RefreshCellCache(self);
            return Grid.__f_m_cellCache(self);
        }

        [Restores("Core.Actors.Dockable.DockGrid", "RefreshCellCache")]
        public static void RefreshCellCache(Grid self)
        {
            ref var cache = ref Grid.__f_m_cellCache(self);
            if (!Grid.__f_m_cellCacheDirty(self) && cache != null) return;
            Grid.__f_m_cellCacheDirty(self) = false;
            var positions = Grid.__f_m_storedActorPositions(self);
            if (positions == null || positions.Count == 0)
            {
                cache?.Clear();
                return;
            }
            if (cache == null) cache = new Dictionary<int, List<int>>();
            else cache.Clear();
            foreach (var actor in positions)
            {
                Vector2Int size = GetSizeForActor(Grid.__f_m_dockType(self), actor.Key);
                for (int y = 0; y < size.y; y++)
                {
                    for (int x = 0; x < size.x; x++)
                    {
                        int index = RestoredDockGridCoordinatesCodex.CoordToIndex(self, unchecked(actor.Value.x+x), unchecked(actor.Value.y+y), true);
                        if (!cache.TryGetValue(index, out var actors))
                        {
                            actors = new List<int>();
                            cache.Add(index, actors);
                        }
                        actors.Add(actor.Key);
                    }
                }
            }
        }

        [Restores("Core.Actors.Dockable.DockGrid", "IsCellEmpty")]
        public static bool IsCellEmpty(Grid self, int index, int ignoreActor)
        {
            if (index < 0 || index > unchecked(self.RealWidth * self.RealHeight * 4)) return false;
            var cache = GetCellCache(self);
            return cache == null || !cache.TryGetValue(index, out var occupants) || occupants.Contains(ignoreActor) || occupants.Count == 0;
        }
    }
}
