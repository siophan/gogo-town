using System;
using Core.Data;

namespace GGT.Recovery.States
{
    public static class RestoredTownInfoBindableTrySetCodex
    {
        [Restores("Core.Data.BindableValue`1", "TrySet")]
        public static bool TrySet<T>(BindableValue<T> self, T value) where T : IComparable, IEquatable<T>
        {
            if (self.IsEquals(value))
                return false;
            self.Value = value;
            return true;
        }
    }
}
