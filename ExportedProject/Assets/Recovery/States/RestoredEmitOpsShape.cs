using System;
using Core.Actors.GridEmit;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Actors.GridEmit.GridEmitShapeSO sampling, translated from the objdis output (GameAssembly 0x180e6e4d0..0x180e6ea9f).
    public static class RestoredEmitOpsShape {
        const string T = "Core.Actors.GridEmit.GridEmitShapeSO";

        // 3D overload: drops y and samples on the xz plane.
        [Restores(T, "Sample")]
        public static bool Sample(GridEmitShapeSO self, Vector3 a_heading, Vector3 a_worldSource, Vector3 a_worldPosition, out float a_strength) =>
            self.Sample(a_heading, new Vector2(a_worldPosition.x, a_worldPosition.z), new Vector2(a_worldSource.x, a_worldSource.z), out a_strength);

        // Facing check: the angle between a_worldHeading and the direction to the source must not exceed m_facingAngle.
        [Restores(T, "Sample")]
        public static bool Sample(GridEmitShapeSO self, Vector3 a_heading, Vector3 a_worldSource, Vector3 a_worldPosition, Vector2 a_worldHeading, out float a_strength) {
            a_strength = 0f;
            if (self.m_mustBeFacingSource) {
                float angle = Vector2.Angle(a_worldHeading, new Vector2(a_worldSource.x - a_worldPosition.x, a_worldSource.z - a_worldPosition.z));
                if (angle > self.m_facingAngle) return false;
            }
            return self.Sample(a_heading, new Vector2(a_worldPosition.x, a_worldPosition.z), new Vector2(a_worldSource.x, a_worldSource.z), out a_strength);
        }

        // Outside Distance: false. Arc: the target must lie within ArcAngle/2 of the (flattened) heading; ArcFalloff scales by
        // angle/(ArcAngle/2). StrengthFalloff then scales by distance/Distance. Missing curves leave the factor at 1.
        // Native inlines Vector3.Normalize (magnitude > 1e-5 else zero).
        [Restores(T, "Sample")]
        public static bool Sample(GridEmitShapeSO self, Vector3 a_heading, Vector2 a_worldTargetPosition, Vector2 a_worldSourcePosition, out float a_strength) {
            float dx = a_worldTargetPosition.x - a_worldSourcePosition.x;
            float dy = a_worldTargetPosition.y - a_worldSourcePosition.y;
            a_strength = 0f;
            float strength = 1f;
            float sqrDistance = dx * dx + dy * dy;
            if (sqrDistance > self.Distance * self.Distance) return false;
            switch ((int)self.Shape) {
                case 0:
                    break;
                case 1: {
                    Vector3 toTarget = Vector3.Normalize(new Vector3(dx, 0f, dy));
                    Vector3 heading = Vector3.Normalize(new Vector3(a_heading.x, 0f, a_heading.z));
                    float angle = Vector3.Angle(heading, toTarget);
                    if (angle > self.ArcAngle * 0.5f) return false;
                    if (self.ArcFalloff != null)
                        strength = self.ArcFalloff.Evaluate(angle / (self.ArcAngle * 0.5f));
                    break;
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
            if (self.StrengthFalloff != null)
                strength *= self.StrengthFalloff.Evaluate(Mathf.Sqrt(sqrDistance) / self.Distance);
            a_strength = strength;
            return true;
        }

        // Leaf outside the area (rule 4): CurveSO wraps an AnimationCurve; Sample cannot work without it.
        [Restores("Core.Common.CurveSO", "Evaluate", IsStatic = false)]
        public static float CurveSO_Evaluate(Core.Common.CurveSO self, float a_value) => self.m_curve.Evaluate(a_value);

        [Restores("Core.Common.CurveSO", "Evaluate", IsStatic = true)]
        public static float CurveSO_EvaluateStatic(Core.Common.CurveSO a_curve, float a_value) =>
            a_curve != null ? a_curve.Evaluate(a_value) : a_value;
    }
}
