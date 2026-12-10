using Core.Grids.Pathing;
using Core.Grids.Roads;

namespace GGT.Recovery.States
{
    public static class RestoredRoadNetworkLanesCodex
    {
        [Restores("Core.Grids.Roads.RoadNetwork", "BuildRoadNeighbours")]
        public static RoadNetwork BuildRoadNeighbours(PathNode node)
        {
            if (node == null)
            {
                return null;
            }
            if (!RoadNetwork.IsRoad(node))
            {
                return node.RoadNetwork;
            }
            var coordinate = node.GridCoord;
            var grid = node.Grid;
            var north = grid.GetNode(coordinate.x, coordinate.y - 1);
            var south = grid.GetNode(coordinate.x, coordinate.y + 1);
            var west = grid.GetNode(coordinate.x - 1, coordinate.y);
            var southWest = grid.GetNode(coordinate.x - 1, coordinate.y + 1);
            var northWest = grid.GetNode(coordinate.x - 1, coordinate.y - 1);
            var east = grid.GetNode(coordinate.x + 1, coordinate.y);
            var southEast = grid.GetNode(coordinate.x + 1, coordinate.y + 1);
            var northEast = grid.GetNode(coordinate.x + 1, coordinate.y - 1);
            bool westRoad = RoadNetwork.IsRoad(west);
            bool eastRoad = RoadNetwork.IsRoad(east);
            bool southRoad = RoadNetwork.IsRoad(south);
            bool northRoad = RoadNetwork.IsRoad(north);
            bool noHorizontalRoads = !westRoad && !eastRoad;
            bool noSouthDiagonals = !RoadNetwork.IsRoad(southWest) && !RoadNetwork.IsRoad(southEast);
            bool linkWest = westRoad && RoadNetwork.IsRoad(southWest) && southRoad;
            bool linkEast = eastRoad && RoadNetwork.IsRoad(northEast) && northRoad;
            bool linkNorth = northRoad && ((RoadNetwork.IsRoad(northWest) && westRoad) || noHorizontalRoads);
            bool linkSouth = southRoad
                && ((RoadNetwork.IsRoad(southEast) && eastRoad) || noHorizontalRoads || noSouthDiagonals);

            if (linkWest)
            {
                RoadNetwork.AddRoad(west, node);
                var far = grid.GetNode(coordinate.x - 2, coordinate.y);
                var farSouth = grid.GetNode(coordinate.x - 2, coordinate.y + 1);
                if (linkNorth && (!RoadNetwork.IsRoad(far) || !RoadNetwork.IsRoad(farSouth)))
                {
                    RoadNetwork.UpdateUTurnCost(node, west);
                }
            }
            if (linkEast)
            {
                RoadNetwork.AddRoad(east, node);
                var far = grid.GetNode(coordinate.x + 2, coordinate.y);
                var farNorth = grid.GetNode(coordinate.x + 2, coordinate.y - 1);
                if (linkSouth && (!RoadNetwork.IsRoad(far) || !RoadNetwork.IsRoad(farNorth)))
                {
                    RoadNetwork.UpdateUTurnCost(node, east);
                }
            }
            if (linkSouth)
            {
                RoadNetwork.AddRoad(south, node);
                var far = grid.GetNode(coordinate.x, coordinate.y + 2);
                var farEast = grid.GetNode(coordinate.x + 1, coordinate.y + 2);
                if (linkWest && (!RoadNetwork.IsRoad(far) || !RoadNetwork.IsRoad(farEast)))
                {
                    RoadNetwork.UpdateUTurnCost(node, south);
                }
            }
            if (linkNorth)
            {
                RoadNetwork.AddRoad(north, node);
                var far = grid.GetNode(coordinate.x, coordinate.y - 2);
                var farWest = grid.GetNode(coordinate.x - 1, coordinate.y - 2);
                if (linkEast && (!RoadNetwork.IsRoad(far) || !RoadNetwork.IsRoad(farWest)))
                {
                    RoadNetwork.UpdateUTurnCost(node, north);
                }
            }
            return node.RoadNetwork;
        }
    }
}
