using Core.Grids.Pathing;
using Core.Grids.Roads;

namespace GGT.Recovery.States
{
    public static class RestoredRoadNetworkLoadingCodex
    {
        [Restores("Core.Grids.Roads.RoadNetwork", "BuildRoadNeighboursIllegalPaths")]
        public static void BuildRoadNeighboursIllegalPaths(PathNode node)
        {
            if (!RoadNetwork.IsRoad(node))
            {
                return;
            }
            var coordinate = node.GridCoord;
            var grid = node.Grid;
            var north = grid.GetNode(coordinate.x, coordinate.y - 1);
            var south = grid.GetNode(coordinate.x, coordinate.y + 1);
            var west = grid.GetNode(coordinate.x - 1, coordinate.y);
            var east = grid.GetNode(coordinate.x + 1, coordinate.y);
            RoadNetwork.AddIllegalRoad(node, west);
            RoadNetwork.AddIllegalRoad(node, east);
            RoadNetwork.AddIllegalRoad(node, north);
            RoadNetwork.AddIllegalRoad(node, south);
        }

        [Restores("Core.Grids.Roads.RoadNetwork", "BuildLoadingZone")]
        public static void BuildLoadingZone(PathNode node)
        {
            if (!RoadNetwork.IsLoadingZone(node))
            {
                return;
            }
            var coordinate = node.GridCoord;
            var grid = node.Grid;
            var south = grid.GetNode(coordinate.x, coordinate.y + 1);
            var north = grid.GetNode(coordinate.x, coordinate.y - 1);
            var west = grid.GetNode(coordinate.x - 1, coordinate.y);
            var east = grid.GetNode(coordinate.x + 1, coordinate.y);
            PathNode road;
            PathNode loading;
            if (RoadNetwork.IsRoad(east) && !RoadNetwork.IsRoad(west))
            {
                road = east;
                loading = RoadNetwork.IsLoadingZone(south) ? south : null;
            }
            else if (RoadNetwork.IsRoad(west) && !RoadNetwork.IsRoad(east))
            {
                road = west;
                loading = RoadNetwork.IsLoadingZone(north) ? north : null;
            }
            else if (RoadNetwork.IsRoad(south) && !RoadNetwork.IsRoad(north))
            {
                road = south;
                loading = RoadNetwork.IsLoadingZone(west) ? west : null;
            }
            else if (RoadNetwork.IsRoad(north) && !RoadNetwork.IsRoad(south))
            {
                road = north;
                loading = RoadNetwork.IsLoadingZone(east) ? east : null;
            }
            else
            {
                return;
            }
            if (loading != null)
            {
                node.AddRoadNeighbour(loading, -1);
            }
            node.AddRoadNeighbour(road, -1);
            road.AddRoadNeighbour(node, -1);
            node.RoadNetwork = road.RoadNetwork;
        }
    }
}
