using System;
using Core.Tools.Extensions;

namespace GGT.Recovery.Common {
    // Core.Tools.Extensions.TypeExtensions, translated from native code (Recovery/isil-annotated/TypeExtensions.txt).
    public static class RestoredTypeExtensions {
        [Restores("Core.Tools.Extensions.TypeExtensions", "GetFriendlyName")]
        public static string GetFriendlyName(Type type) => type.FullName.Replace(type.Namespace + ".", "").Replace("+", ".");

        [Restores("Core.Tools.Extensions.TypeExtensions", "IsSameOrSubclass")]
        public static bool IsSameOrSubclass(Type baseType, Type subClass) => subClass == baseType || subClass.IsSubclassOf(baseType);

        [Restores("Core.Tools.Extensions.TypeExtensions", "InheritsFrom")]
        public static bool InheritsFrom(Type type, Type baseType) {
            if (type == null || baseType == null) return false;
            if (type == baseType) return true;
            if (baseType.IsAssignableFrom(type)) return true;
            if (type.IsInterface && !baseType.IsInterface) return false;
            if (baseType.IsInterface) {
                foreach (var contract in type.GetInterfaces()) if (contract == baseType) return true;
                return false;
            }
            for (var current = type; current != null; current = current.BaseType) {
                if (current == baseType) return true;
                if (baseType.IsGenericTypeDefinition && current.IsGenericType && current.GetGenericTypeDefinition() == baseType) return true;
            }
            return false;
        }
    }
}
