using System;
using System.Collections.Generic;
using Core.Grids;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredCellKernelBuilderCodex
    {
        [Restores("Core.Grids.CellKernelBuilder", ".cctor", IsStatic = true)]
        public static void InitializeCache()
        {
            CellKernelBuilder.__f_s_shuffledCircles() = new Dictionary<int, CellKernel>();
        }

        [Restores("Core.Grids.CellKernelBuilder", "GetShuffledCircle", IsStatic = true)]
        public static CellKernel GetShuffledCircle(int radius)
        {
            radius = Math.Max(0, radius);
            if (CellKernelBuilder.__f_s_shuffledCircles().TryGetValue(radius, out var cached))
            {
                return cached;
            }
            int diameter = radius * 2 + 1;
            var offsets = new Vector2Int[diameter * diameter];
            int count = 0;
            int radiusSquared = radius * radius;
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    if (x * x + y * y <= radiusSquared)
                    {
                        offsets[count++] = new Vector2Int(x, y);
                    }
                }
            }
            if (count < offsets.Length)
            {
                Array.Resize(ref offsets, count);
            }
            var random = new Rando(radius ^ 0x0CAFEC1E);
            for (int i = 0; i < offsets.Length - 1; i++)
            {
                int other = random.Next(i, offsets.Length);
                var value = offsets[i];
                offsets[i] = offsets[other];
                offsets[other] = value;
            }
            var result = new CellKernel { Offsets = offsets, Count = count };
            CellKernelBuilder.__f_s_shuffledCircles()[radius] = result;
            return result;
        }

        [Restores("Core.Grids.CellKernel", "get_IsValid")]
        public static bool IsValid(ref CellKernel self)
        {
            return self.Offsets != null && self.Count > 0;
        }
    }
}
