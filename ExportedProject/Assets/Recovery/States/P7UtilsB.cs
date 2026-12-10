using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par7, area "utils" (part B): Core.Utils.AssemblyUtilities, Core.Utils.GizmoExtensions.
    // Translated from ISIL / objdis of the native code.
    public static class P7UtilsB {
        const string AU = "Core.Utils.AssemblyUtilities";
        const string GE = "Core.Utils.GizmoExtensions";

        // ---------------------------------------------------------------- AssemblyUtilities

        [Restores(AU, ".cctor")]
        public static void AssemblyUtilities_cctor() {
            HashSet<Assembly> set = new HashSet<Assembly>();
            set.Add(Assembly.GetAssembly(typeof(MonoBehaviour)));
            AssemblyUtilities.__f_s_unityAssemblies() = set;
        }

        [Restores(AU, "TryInit")]
        public static void AssemblyUtilities_TryInit() {
            if (AssemblyUtilities.__f_s_assemblies() != null) return;
            AssemblyUtilities.__f_s_assemblies() = new HashSet<Assembly>();
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++) {
                Assembly assembly = assemblies[i];
                if ((!AssemblyUtilities.__f_s_unityAssemblies().Contains(assembly) && assembly.FullName.StartsWith("Assembly-CSharp"))
                    || assembly.FullName.StartsWith("DWC")) {
                    AssemblyUtilities.__f_s_assemblies().Add(assembly);
                }
            }
            AssemblyUtilities.__f_m_types() = new List<Type>();
            foreach (Assembly assembly in AssemblyUtilities.__f_s_assemblies()) {
                AssemblyUtilities.__f_m_types().AddRange(assembly.GetTypes());
            }
        }

        [Restores(AU, "GetDerivedTypes")]
        public static IEnumerable<Type> AssemblyUtilities_GetDerivedTypes<T>() {
            return DerivedTypesIterator(typeof(T)); // approx: C# iterator (native <GetDerivedTypes>d__6)
        }

        [Restores(AU, "GetDerivedTypes")]
        public static IEnumerable<Type> AssemblyUtilities_GetDerivedTypes(Type a_type) {
            return DerivedTypesIterator(a_type); // approx: C# iterator (native <GetDerivedTypes>d__6)
        }

        static IEnumerable<Type> DerivedTypesIterator(Type a_type) {
            AssemblyUtilities.TryInit();
            foreach (Type type in AssemblyUtilities.__f_m_types()) {
                if (type.IsAbstract) continue;
                if (type.InheritsFrom(a_type)) yield return type;
            }
        }

        // ---------------------------------------------------------------- GizmoExtensions

        [Restores(GE, "DrawArc")]
        public static void GizmoExtensions_DrawArc(Vector3 center, Vector3 point, Vector3 axis, float degA, float degB, int segments, Color color, bool bDrawFan) {
            int count = segments >= 1 ? segments : 1;
            float radA = degA * 0.017453292f;
            float radB = degB * 0.017453292f;
            float sweep = radB - radA;
            float fCount = count;
            float step = 1f / fCount;
            Vector3 diff = point - center;
            float radius = diff.magnitude;
            Vector3 dir = diff.normalized;
            Vector3 prev = point;
            Vector3 cur = Vector3.zero;
            if (Mathf.Abs(radA) >= 1E-06f) {
                prev = GizmoExtensions.PivotAround(center, axis, dir, radius, radA);
            }
            Color saved = Gizmos.color;
            if (!(color == default(Color))) {
                Gizmos.color = color;
            }
            if (bDrawFan) {
                cur = GizmoExtensions.PivotAround(center, axis, dir, radius, step * sweep + radA);
                Gizmos.DrawLine(center, prev);
            }
            for (float i = 1f; fCount >= i; i += 1f) {
                cur = GizmoExtensions.PivotAround(center, axis, dir, radius, i * sweep * step + radA);
                Gizmos.DrawLine(prev, cur);
                prev = cur;
            }
            if (bDrawFan) {
                Gizmos.DrawLine(center, cur);
            }
            Gizmos.color = saved;
        }

        [Restores(GE, "PivotAround")]
        public static Vector3 GizmoExtensions_PivotAround(Vector3 center, Vector3 axis, Vector3 dir, float radius, float radians) {
            Quaternion q = Quaternion.AngleAxis(radians * 57.29578f, axis);
            return center + q * dir * radius;
        }
    }
}
