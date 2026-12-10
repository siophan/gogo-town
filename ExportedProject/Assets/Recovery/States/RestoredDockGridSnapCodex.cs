using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using Grid = Core.Actors.Dockable.DockGrid;

namespace GGT.Recovery.States
{
    public static class RestoredDockGridSnapCodex
    {
        // Match the SSE scalar store precision across Mono backends.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static float Single(float value) => BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(value));

        // The original does the half-step adjustment in single precision and handles exact ties separately.
        private static float RoundCell(float value)
        {
            double integral = Math.Truncate(value);
            double fraction = value - integral;
            if (fraction == .5 || fraction == -.5)
            {
                if (((long)integral & 1) == 0) return (float)integral;
                return (float)integral + (fraction > 0 ? 1f : -1f);
            }
            return value >= 0 ? (float)Math.Floor(value + .5f) : (float)Math.Ceiling(value - .5f);
        }

        private static float ClampAxis(float coordinate, float extent, float worldSize, float step)
        {
            float half = Single(extent * .5f);
            float cell = Single(Single(coordinate - half) / step);
            float snapped = Single(RoundCell(cell) * step);
            if (Single(extent + snapped) >= worldSize) snapped = worldSize - extent;
            else if (snapped < 0f) snapped = 0f;
            return snapped + half;
        }

        private static float SnapBound(float delta, float step, int size)
        {
            float rounded = Single(RoundCell(Single(delta / step)) * step);
            float halfLimit = Single(size * step);
            float limit = Single(halfLimit + halfLimit);
            return rounded < 0 ? 0 : rounded > limit ? limit : rounded;
        }

        [Restores("Core.Actors.Dockable.DockModule/Component", "Snap")]
        public static Vector3 Snap(ref Core.Actors.Dockable.DockModule.Component self, Vector3 origin, Vector3 target)
        {
            float step = Single(Core.Items.GlobalVars_Items.GetDockableUnitSize() * .5f);
            var delta = new Vector3(Single(target.x - origin.x), Single(target.y - origin.y), Single(target.z - origin.z));
            var source = self.Source;
            var size = Core.Actors.Dockable.DockModule.__f_m_storageSize(source);
            float x = SnapBound(delta.x, step, size.x);
            switch ((int)source.DockType)
            {
                case 0: return new Vector3(origin.x + x, origin.y + delta.y, origin.z + SnapBound(delta.z, step, size.y));
                case 1: return new Vector3(origin.x + x, origin.y + SnapBound(delta.y, step, size.y), origin.z + delta.z);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        private static int ToCell(float value, float step, bool round)
        {
            float divided = Single(value / step);
            double cell = round ? Math.Round(divided, MidpointRounding.ToEven) : Math.Floor(divided);
            return cell >= int.MinValue && cell <= int.MaxValue ? (int)cell : int.MinValue;
        }

        private static bool ToIndex(ref Core.Actors.Dockable.DockModule.Component self, Vector3 local, bool round, out int index)
        {
            float step = Single(Core.Items.GlobalVars_Items.GetDockableUnitSize() * .5f);
            int x = ToCell(local.x, step, round);
            int y = ToCell(local.y, step, round);
            int z = ToCell(local.z, step, round);
            int row = (int)self.Source.DockType == 0 ? z : y;
            return self.Grid.TryGetCoordsToIndex(x, row, out index);
        }

        [Restores("Core.Actors.Dockable.DockModule/Component", "RoundToIndex")]
        public static bool RoundToIndex(ref Core.Actors.Dockable.DockModule.Component self, Vector3 local, out int index) =>
            ToIndex(ref self, local, true, out index);

        [Restores("Core.Actors.Dockable.DockModule/Component", "FloorToIndex")]
        public static bool FloorToIndex(ref Core.Actors.Dockable.DockModule.Component self, Vector3 local, out int index) =>
            ToIndex(ref self, local, false, out index);

        [Restores("Core.Actors.Dockable.DockGrid", "ClampLocalPositionToGrid")]
        public static Vector3 ClampLocalPositionToGrid(Grid self, Vector3 local, Vector3Int size, float unit)
        {
            float step = unit * .5f;
            float x = ClampAxis(local.x, size.x * unit, self.RealWidth * unit, step);
            switch ((int)Grid.__f_m_dockType(self))
            {
                case 0: return new Vector3(x, 0f, ClampAxis(local.z, size.z * unit, self.RealHeight * unit, step));
                case 1: return new Vector3(x, ClampAxis(local.y, size.y * unit, self.RealHeight * unit, step), 0f);
                default: throw new ArgumentOutOfRangeException();
            }
        }
    }
}
