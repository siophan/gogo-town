using System.Runtime.CompilerServices;
using Core.Types;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredRangeRandomCodex
    {
        // Keep the x86 mulss rounding separate from addss on ARM64 Unity.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static float Scale(float sample, float width) => sample * width;

        static float Sample(Rando random, float min, float max)
        {
            return Scale(random.NextFloat(), max - min) + min;
        }

        [Restores("Core.Types.IntRange", "RandomInRange")]
        public static int RandomInteger(ref IntRange range, Rando random)
        {
            range.Validate();
            return random.Next(range.Min, unchecked(range.Max + 1));
        }

        [Restores("Core.Types.FloatRange", "RandomInRange_Exclude")]
        public static float RandomFloat(ref FloatRange range, Rando random)
        {
            range.Validate();
            return Sample(random, range.Min, range.Max);
        }

        [Restores("Core.Types.FloatRange", "RandomInRange_IncludeToNearestInt")]
        public static float RandomFloatIncludingNearestInt(ref FloatRange range, Rando random)
        {
            range.Validate();
            // The native method expands both endpoints by exactly 1.0 before drawing.
            return Sample(random, range.Min - 1f, range.Max + 1f);
        }
    }
}
