using System;
using Core.Data;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredTownInfoBindableValueCodex
    {
        private const string Type = "Core.Data.BindableValue`1";

        [Restores(Type, ".ctor")]
        public static void Construct<T>(BindableValue<T> self) where T : IComparable, IEquatable<T>
        {
            self.OnValueChanged = new Callback<T>();
        }

        [Restores(Type, "get_Value")]
        public static T Get<T>(BindableValue<T> self) where T : IComparable, IEquatable<T>
        {
            return BindableValue<T>.__f_m_value(self);
        }

        [Restores(Type, "IsEquals")]
        public static bool IsEquals<T>(BindableValue<T> self, T value) where T : IComparable, IEquatable<T>
        {
            return BindableValue<T>.__f_m_value(self).Equals(value);
        }

        [Restores(Type, "set_Value")]
        public static void Set<T>(BindableValue<T> self, T value) where T : IComparable, IEquatable<T>
        {
            if (self.IsEquals(value))
                return;
            BindableValue<T>.__f_m_value(self) = value;
            self.OnValueChanged?.Invoke(value);
        }
    }
}
