using System.Collections.Generic;
using Core.Grids.Pathing;

namespace GGT.Recovery.States
{
    public static class RestoredPathDistanceSlowCodex
    {
        [Restores("Core.Grids.Pathing.PathingUtils", "GetShortestDistanceSlow", IsStatic = true)]
        public static int GetShortestDistanceSlow(PathNode nodeA, PathNode nodeB, PathingUtils.PathData data)
        {
            using (PathingUtils.__f_s_profilerMarker_CalcShortestDistance().Auto())
            {
                data.Clear();
                data.Set(nodeA, nodeB);
                while (data.Queue.TryDequeue(out var current, out int distance))
                {
                    foreach (var link in PathGrid.__f_m_gridLinks(current.To.Grid))
                    {
                        int candidate = distance + PathFindingManager.NodeDistance(current.To.GridCoord, link.From.GridCoord);
                        if (candidate < data.Distances.GetValueOrDefault(link, int.MaxValue))
                        {
                            data.Distances[link] = candidate;
                            data.Queue.Enqueue(link, candidate);
                        }
                    }
                    if (current.To.Grid == nodeB.Grid)
                    {
                        int candidate = distance + PathFindingManager.NodeDistance(current.To.GridCoord, nodeB.GridCoord);
                        if (candidate < data.Distances.GetValueOrDefault(data.To, int.MaxValue))
                        {
                            data.Distances[data.To] = candidate;
                            data.Queue.Enqueue(data.To, candidate);
                        }
                    }
                }
                return data.Distances.GetValueOrDefault(data.To, -1);
            }
        }
    }
}
