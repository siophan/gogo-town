using System.Collections.Generic;
using Core.Grids;
using Core.Serialization;
using Core.Sim.Systems;
using Level = Core.Level.LevelData.Level;
using Data = Core.Sim.Systems.MaintenanceSystem.InstData;
using MaintenanceGrid = Core.Sim.Systems.MaintenanceSystem.MaintenanceGrid;

namespace GGT.Recovery.States
{
    public static class RestoredMaintenanceInstanceSaveCodex
    {
        [Restores("Core.Sim.Systems.MaintenanceSystem/InstData", "SerializeChild")]
        public static void SerializeFields(Data self, Serializer serializer)
        {
            self.__base_SerializeChild(serializer);
            var grids = serializer.IsReading
                ? null
                : MaintenanceSystem.__f_m_grids(MaintenanceSystem.Instance);
            serializer.AddDictionary(14, ref grids,
                new Dictionary<Level, MaintenanceGrid>(), GridPair);

            if (serializer.IsReading)
            {
                foreach (var pair in grids)
                {
                    if (MaintenanceSystem.__f_m_grids(MaintenanceSystem.Instance)
                        .TryGetValue(pair.Key, out var live))
                    {
                        // Native singleton getter 0x18000BD40, field offset 136.
                        var grid = GridManager.Instance.m_indexToGrid[(int)pair.Key];
                        live.CopyModifiedCellsFrom(grid, pair.Value);
                    }
                }
            }

            serializer.AddListInt(14, ref Data.__f_m_mounds(self),
                serializer.IsReading ? new List<int>() : null);
            serializer.AddDictionary(14, ref Data.__f_m_actorToCells(self),
                serializer.IsReading ? new Dictionary<int, HashSet<int>>() : null, ActorPair);
            serializer.AddInt(14, ref self.m_currentTimeUpdateGridIndex, 0);
            serializer.AddInt(14, ref self.m_currentTimeUpdateCellIndex, 0);
            serializer.AddBool(14, ref self.SearchingForDistributionPatch, false);
            serializer.AddFloat(14, ref self.CurrentDistributionCountDown, 0f);
            serializer.AddInt(14, ref self.SearchingForDistributionGridIndex, 0);
            serializer.AddInt(14, ref self.SearchingForDistributionCellIndex, 0);
            serializer.AddFloat(14, ref self.BestPercentageDirtyOrDamaged, 0f);
            serializer.AddInt(14, ref self.BestDistributionCellIndex, 0);
            serializer.AddInt(14, ref self.BestDistributionGridIndex, 0);
            serializer.AddInt(14, ref self.StartingSearchingForDistributionGridIndex, 0);
            serializer.AddInt(14, ref self.StartingSearchingForDistributionCellIndex, 0);
            serializer.AddInt(14, ref self.DistributionSearchCount, 0);
            serializer.AddDictionary(14, ref Data.__f_m_dirtyCells(self),
                serializer.IsReading ? new Dictionary<Level, HashSet<int>>() : null, DirtyPair);
        }

        private static void GridPair(ref Level key, ref MaintenanceGrid value, Serializer serializer)
        {
            serializer.AddChildSerialize(14, ref key);
            serializer.AddChildSerialize(14, ref value);
        }

        private static void ActorPair(ref int key, ref HashSet<int> value, Serializer serializer)
        {
            serializer.AddInt(14, ref key, 0);
            serializer.AddHashSet(14, ref value, serializer.IsReading ? new HashSet<int>() : null);
        }

        private static void DirtyPair(ref Level key, ref HashSet<int> value, Serializer serializer)
        {
            serializer.AddChildSerialize(14, ref key);
            serializer.AddHashSet(14, ref value, serializer.IsReading ? new HashSet<int>() : null);
        }
    }
}
