using Core.Grids.Pathing;
using Core.Grids.Roads;

namespace GGT.Recovery.States
{
    public static class RestoredRoadNetworkFoundationCodex
    {
        private const string TypeName = "Core.Grids.Roads.RoadNetwork";

        [Restores(TypeName, ".cctor")]
        public static void Initialize()
        {
            RoadNetwork.__f_s_roadFlags() = 0x12u;
        }

        [Restores(TypeName, "IsRoad")]
        public static bool IsRoad(PathNode node)
        {
            return node != null && ((uint)node.AllowedPathingAgents & RoadNetwork.__f_s_roadFlags()) != 0;
        }

        [Restores(TypeName, "IsLoadingZone")]
        public static bool IsLoadingZone(PathNode node)
        {
            return node != null && ((uint)node.AllowedPathingAgents & 8u) != 0;
        }

        [Restores(TypeName, "GetRoadNode")]
        public static PathNode GetRoadNode(PathGrid grid, int x, int y)
        {
            var node = grid.GetNode(x, y);
            return RoadNetwork.IsRoad(node) ? node : null;
        }

        [Restores(TypeName, "GetRoadNodeRoadNeighbourCount")]
        public static int GetRoadNodeRoadNeighbourCount(PathNode node)
        {
            var neighbours = PathNode.__f_m_roadNeighbours(node);
            int count = 0;
            if (neighbours != null)
            {
                for (int i = 0; i < neighbours.Count; i++)
                {
                    if (((uint)neighbours[i].PathNode.AllowedPathingAgents & 0x12u) != 0)
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        [Restores(TypeName, "AddRoad")]
        public static bool AddRoad(PathNode node, PathNode previous)
        {
            if (previous != null)
            {
                if (previous.HasRoadNeighbour(node))
                {
                    return false;
                }
                previous.AddRoadNeighbour(node, -1);
            }
            return true;
        }

        [Restores(TypeName, "AddIllegalRoad")]
        public static bool AddIllegalRoad(PathNode node, PathNode otherNode)
        {
            if (node != null && otherNode != null && RoadNetwork.IsRoad(node) && RoadNetwork.IsRoad(otherNode)
                && !node.HasRoadNeighbour(otherNode))
            {
                node.AddRoadNeighbour(otherNode, PathFindingManager.COST_HEAVY);
            }
            return true;
        }

        [Restores(TypeName, "UpdateUTurnCost")]
        public static void UpdateUTurnCost(PathNode first, PathNode second)
        {
            var neighbours = PathNode.__f_m_roadNeighbours(first);
            for (int i = 0; i < neighbours.Count; i++)
            {
                var neighbour = neighbours[i];
                if (neighbour.PathNode == second)
                {
                    neighbour.CostToNeighbour += 3 * PathFindingManager.COST_STRAIGHT;
                    neighbours[i] = neighbour;
                    return;
                }
            }
        }
    }
}
