using System.Collections.Generic;
using Core.Grids;
using Core.Serialization;
using Core.Sim.Systems;
using Grid = Core.Sim.Systems.MaintenanceSystem.MaintenanceGrid;
using Cell = Core.Sim.Systems.MaintenanceSystem.MaintenanceCell;

namespace GGT.Recovery.States
{
    public static class RestoredMaintenanceGridSaveCodex
    {
        [Restores("Core.Sim.Systems.MaintenanceSystem/MaintenanceGrid", "Serialize")]
        public static void Serialize(Grid self, Serializer serializer)
        {
            serializer.SerializeClass(self);
        }

        [Restores("Core.Sim.Systems.MaintenanceSystem/MaintenanceGrid", "SerializeChild")]
        public static void SerializeFields(Grid self, Serializer serializer)
        {
            if (!serializer.IsReading)
            {
                // Native 0x181F73780 obtains the original pooled integer list lease.
                using (ThreadSafeCollectionPool<List<int>, int>.Get(out var indices))
                {
                    for (int i = 0; i < self.Cells.Length; i++)
                    {
                        if (self.Cells[i].IsModified())
                            indices.Add(i);
                    }
                    int cellCount = self.Cells.Length;
                    serializer.AddInt(14, ref cellCount, 0);
                    int modifiedCount = indices.Count;
                    serializer.AddInt(14, ref modifiedCount, 0);
                    for (int i = 0; i < modifiedCount; i++)
                    {
                        int index = indices[i];
                        serializer.AddInt(14, ref index, 0);
                        serializer.AddChildSerialize(14, ref self.Cells[index]);
                    }
                }
                return;
            }

            int capacity = 0;
            serializer.AddInt(14, ref capacity, 0);
            Grid.__f_m_tempModifiedCells(self) = new Dictionary<int, Cell>(capacity);
            int count = 0;
            serializer.AddInt(14, ref count, 0);
            for (int i = 0; i < count; i++)
            {
                int index = 0;
                serializer.AddInt(14, ref index, 0);
                var cell = new Cell();
                serializer.AddChildSerialize(14, ref cell);
                // Native TryInsert behavior 2 rejects duplicate keys.
                Grid.__f_m_tempModifiedCells(self).Add(index, cell);
            }
        }

        [Restores("Core.Sim.Systems.MaintenanceSystem/MaintenanceGrid", "CopyModifiedCellsFrom")]
        public static void CopyModifiedCells(Grid self, GridManager.Grid grid, Grid incoming)
        {
            var modified = Grid.__f_m_tempModifiedCells(incoming);
            if (modified == null)
                return;
            int cellCount = Grid2D<GridCell>.__f_m_cells(grid).Length;
            foreach (var pair in modified)
            {
                if (pair.Key >= cellCount)
                    continue;
                self.Cells[pair.Key] = pair.Value;
            }
            Grid.__f_m_tempModifiedCells(incoming) = null;
        }
    }
}
