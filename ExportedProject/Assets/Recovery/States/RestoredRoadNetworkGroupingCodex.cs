using System.Collections.Generic;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Grids.Roads;
using Core.Pooling;

namespace GGT.Recovery.States
{
    public static class RestoredRoadNetworkGroupingCodex
    {
        [Restores("Core.Grids.Roads.RoadNetwork", "BuildNetwork")]
        public static void BuildNetwork(PathNode start)
        {
            if (!RoadNetwork.IsRoad(start) || start.RoadNetwork != null)
            {
                return;
            }
            using (ThreadSafeListPool<PathNode>.Get(out List<PathNode> pending))
            using (ThreadSafeHashSetPool<PathNode>.Get(out HashSet<PathNode> visited))
            {
                pending.Add(start);
                while (pending.Count > 0)
                {
                    int index = pending.Count - 1;
                    var current = pending[index];
                    pending.RemoveAt(index);
                    if (current.RoadNetwork == null)
                    {
                        start.RoadNetwork = new RoadNetwork { Node = start };
                    }
                    visited.Add(current);
                    var neighbours = PathNode.__f_m_roadNeighbours(current);
                    if (neighbours == null)
                    {
                        continue;
                    }
                    foreach (var neighbour in neighbours)
                    {
                        neighbour.PathNode.RoadNetwork = current.RoadNetwork;
                        if (!visited.Contains(neighbour.PathNode))
                        {
                            pending.Add(neighbour.PathNode);
                        }
                    }
                }
            }
        }

        [Restores("Core.Grids.Roads.RoadNetwork", "BuildNetworks")]
        public static void BuildNetworks(GridManager.Grid grid, List<RoadNetwork> networks)
        {
            foreach (var node in grid.PathGrid.Nodes)
            {
                RoadNetwork.BuildNetwork(node);
            }
            foreach (var node in grid.PathGrid.Nodes)
            {
                if (node.RoadNetwork != null && !networks.Contains(node.RoadNetwork))
                {
                    networks.Add(node.RoadNetwork);
                }
            }
        }
    }
}
