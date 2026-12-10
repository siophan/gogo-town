using Core.Grids;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Grids.CollideOperations (native 0x180A43800..0x180A44090): 2D shape-vs-shape and ray-vs-shape primitives used by the
    // GridColliderShape_* CollideShape / CollideRaycast overrides. OverlapOp_CircleToCell lives in RestoredGridManagerRest.
    public static class RestoredCollideOps {
        const string T = "Core.Grids.CollideOperations";

        // GridShapeHitInfo.AddCompoundTouch, inlined natively at the end of every CollideOp.
        static void Touch(ref GridShapeHitInfo a_hitInfo, Vector2 a_normal, float a_penetration) {
            float x = a_normal.x * a_penetration;
            float y = a_normal.y * a_penetration;
            if (x * x > a_hitInfo.restitutionVec.x * a_hitInfo.restitutionVec.x) a_hitInfo.restitutionVec.x = x;
            if (y * y > a_hitInfo.restitutionVec.y * a_hitInfo.restitutionVec.y) a_hitInfo.restitutionVec.y = y;
        }

        [Restores(T, "RaytraceOp_RayToAABB")]
        public static bool RaytraceOp_RayToAABB(GridRay a_ray, GridColliderShape_AABB a_AABB, ref float a_closestDist, ref GridRayHitInfo a_hitInfo) {
            float t1 = (a_AABB.pos.x - a_AABB.extents.x - a_ray.origin.x) / a_ray.dir.x;
            float t2 = (a_AABB.extents.x + a_AABB.pos.x - a_ray.origin.x) / a_ray.dir.x;
            float t3 = (a_AABB.extents.y + a_AABB.pos.y - a_ray.origin.y) / a_ray.dir.y;
            float t4 = (a_AABB.pos.y - a_AABB.extents.y - a_ray.origin.y) / a_ray.dir.y;
            float tMin = Mathf.Max(Mathf.Min(t1, t2), Mathf.Min(t4, t3));
            float tMax = Mathf.Min(Mathf.Max(t1, t2), Mathf.Max(t4, t3));
            if (0f > tMax || tMin > tMax) return false;
            float t = 0f > tMin ? tMax : tMin;
            if (a_ray.length < t) return false;
            if (!(a_closestDist > t)) return false;
            a_closestDist = t;
            a_hitInfo.gridHitPos = new Vector2(a_ray.dir.x * t + a_ray.origin.x, a_ray.dir.y * t + a_ray.origin.y);
            float localX = a_hitInfo.gridHitPos.x - a_AABB.pos.x;
            float localY = a_hitInfo.gridHitPos.y - a_AABB.pos.y;
            float sqX = localX * localX;
            float sqY = localY * localY;
            // Native picks the axis by the larger local offset (extents are not taken into account).
            float normalX = sqX > sqY ? (localX > 0f ? 1f : -1f) : 0f;
            float normalY = sqY > sqX ? (localY > 0f ? 1f : -1f) : 0f;
            a_hitInfo.hitNormal = new Vector2(normalX, normalY);
            return true;
        }

        [Restores(T, "RaytraceOp_RayToCircle")]
        public static bool RaytraceOp_RayToCircle(GridRay a_ray, GridColliderShape_2DCircle a_circle, ref float a_closestDist, ref GridRayHitInfo a_hitInfo) {
            float dX = a_ray.dir.x * a_ray.length;
            float dY = a_ray.dir.y * a_ray.length;
            float fX = a_ray.origin.x - a_circle.pos.x;
            float fY = a_ray.origin.y - a_circle.pos.y;
            float a = a_ray.length * a_ray.length;
            float b = (dY * fY + dX * fX) * 2f;
            float c = fY * fY + fX * fX - a_circle.radius * a_circle.radius;
            float discriminant = b * b - a * 4f * c;
            if (float.Epsilon > Mathf.Abs(a)) return false;
            if (0f > discriminant) return false;
            float t;
            if (discriminant == 0f) {
                t = -b / (a + a);
                Core.Debugging.Log.Error("RaytraceOp_RayToCircle determinant == 0.0f. This is likely valid, just checking to see when/how it occurs.", null);
            } else {
                float root = Mathf.Sqrt(discriminant);
                t = (-b - root) / (a + a);
                if (!(t > 0f)) t = (-b + root) / (a + a);
            }
            if (!(1f > t) || !(t > 0f)) return false;
            t *= a_ray.length;
            if (!(a_closestDist > t)) return false;
            a_hitInfo.gridHitPos = new Vector2(a_ray.dir.x * t + a_ray.origin.x, a_ray.dir.y * t + a_ray.origin.y);
            a_closestDist = t;
            a_hitInfo.hitNormal = new Vector2(a_hitInfo.gridHitPos.x - a_circle.pos.x, a_hitInfo.gridHitPos.y - a_circle.pos.y).normalized;
            return true;
        }

        [Restores(T, "CollideOp_CircleToAABB")]
        public static bool CollideOp_CircleToAABB(GridColliderShape_2DCircle a_circle, GridColliderShape_AABB a_AABB, ref GridShapeHitInfo a_hitInfo) {
            float dX = a_circle.pos.x - a_AABB.pos.x;
            float dY = a_circle.pos.y - a_AABB.pos.y;
            float closestX = -a_AABB.extents.x > dX ? -a_AABB.extents.x : (dX > a_AABB.extents.x ? a_AABB.extents.x : dX);
            float closestY = -a_AABB.extents.y > dY ? -a_AABB.extents.y : (dY > a_AABB.extents.y ? a_AABB.extents.y : dY);
            bool inside = false;
            if (1E-10f > (dX - closestX) * (dX - closestX) + (dY - closestY) * (dY - closestY)) {
                // Circle centre inside the box: push out through the nearer pair of faces.
                inside = true;
                if (Mathf.Abs(dX) > Mathf.Abs(dY)) closestX = closestX > 0f ? a_AABB.extents.x : -a_AABB.extents.x;
                else closestY = closestY > 0f ? a_AABB.extents.y : -a_AABB.extents.y;
            }
            dX -= closestX;
            dY -= closestY;
            float sqDist = dY * dY + dX * dX;
            if (sqDist > a_circle.radius * a_circle.radius && !inside) return false;
            float dist = Mathf.Sqrt(sqDist);
            if (inside) {
                dX = -dX;
                dY = -dY;
            }
            Vector2 normal = new Vector2(dX, dY).normalized;
            Touch(ref a_hitInfo, normal, a_circle.radius - dist);
            return true;
        }

        [Restores(T, "CollideOp_CircleToCircle")]
        public static bool CollideOp_CircleToCircle(GridColliderShape_2DCircle a_circleA, GridColliderShape_2DCircle a_circleB, ref GridShapeHitInfo a_hitInfo) {
            float dX = a_circleA.pos.x - a_circleB.pos.x;
            float dY = a_circleA.pos.y - a_circleB.pos.y;
            float radii = a_circleA.radius + a_circleB.radius;
            float sqDist = dY * dY + dX * dX;
            if (sqDist > radii * radii) return false;
            Vector2 normal;
            float penetration = a_circleA.radius;
            if (0f >= sqDist) {
                // Coincident centres: native pushes down by circle A's radius only.
                normal = Vector2.down;
            } else {
                float dist = Mathf.Sqrt(sqDist);
                penetration = penetration + a_circleB.radius - dist;
                normal = new Vector2(dX / dist, dY / dist);
            }
            Touch(ref a_hitInfo, normal, penetration);
            return true;
        }

        [Restores(T, "CollideOp_AABBToAABB")]
        public static bool CollideOp_AABBToAABB(GridColliderShape_AABB a_AABB1, GridColliderShape_AABB a_AABB2, ref GridShapeHitInfo a_hitInfo) {
            float dX = a_AABB2.pos.x - a_AABB1.pos.x;
            float dY = a_AABB2.pos.y - a_AABB1.pos.y;
            float overlapX = a_AABB1.extents.x + a_AABB2.extents.x - Mathf.Abs(dX);
            if (!(overlapX > 0f)) return false;
            float overlapY = a_AABB1.extents.y + a_AABB2.extents.y - Mathf.Abs(dY);
            if (!(overlapY > 0f)) return false;
            Vector2 normal;
            float penetration;
            if (overlapY > overlapX) {
                normal = 0f > dX ? Vector2.left : Vector2.right;
                penetration = overlapX;
            } else {
                normal = 0f > dY ? Vector2.down : Vector2.up;
                penetration = overlapY;
            }
            Touch(ref a_hitInfo, normal, penetration);
            return true;
        }
    }
}
