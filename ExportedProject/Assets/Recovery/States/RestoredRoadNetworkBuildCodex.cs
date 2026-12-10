using System.Collections.Generic;
using Core.Grids;
using Core.Grids.Roads;

namespace GGT.Recovery.States
{
    public static class RestoredRoadNetworkBuildCodex
    {
        [Restores("Core.Grids.Roads.RoadNetwork", "Build")]
        public static void Build(GridManager.Grid grid, List<RoadNetwork> networks)
        {
            var cells = Grid2D<GridCell>.__f_m_cells(grid);
            for (int i = 0; i < cells.Length; i++)
            {
                var node = grid.PathGrid.Nodes[i];
                if (node != null)
                {
                    node.ClearRoadNeighbours();
                    node.RoadNetwork = null;
                }
            }
            for (int i = 0; i < cells.Length; i++)
            {
                RoadNetwork.BuildRoadNeighbours(grid.PathGrid.Nodes[i]);
            }
            for (int i = 0; i < cells.Length; i++)
            {
                RoadNetwork.BuildRoadNeighboursIllegalPaths(grid.PathGrid.Nodes[i]);
            }
            RoadNetwork.BuildNetworks(grid, networks);
        }
    }
}
