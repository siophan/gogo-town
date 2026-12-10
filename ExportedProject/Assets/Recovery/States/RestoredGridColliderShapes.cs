using Core.Grids;
using UnityEngine;

namespace GGT.Recovery.States {
    // GridColliderShape Clone / SetRotation overrides (vtable slots 8 / 9; ISIL Core/Grids/GridColliderShape_*.txt), used by
    // FootprintModule.Component.UpdateRotation for every rotated prop. 0x1805749A0 = sin, 0x180570EA0 = cos,
    // 0x184807DA8 = Deg2Rad, 0x184809390 = abs mask.
    public static class RestoredGridColliderShapes {
        const string CIRCLE = "Core.Grids.GridColliderShape_2DCircle";
        const string AABB = "Core.Grids.GridColliderShape_AABB";
        const string CARDINAL = "Core.Grids.GridColliderShape_CardinalDirection";

        // Rotates a_pos about (a_pivot.x, a_pivot.z) by a_angle degrees (clockwise).
        static Vector2 Rotate(Vector2 a_pos, Vector3 a_pivot, int a_angle) {
            float sin = Mathf.Sin(a_angle * Mathf.Deg2Rad);
            float cos = Mathf.Cos(a_angle * Mathf.Deg2Rad);
            float dx = a_pos.x - a_pivot.x;
            float dy = a_pos.y - a_pivot.z;
            return new Vector2(dx * cos + dy * sin + a_pivot.x, -dx * sin + dy * cos + a_pivot.z);
        }

        [Restores(CIRCLE, "Clone")]
        public static GridColliderShape Circle_Clone(GridColliderShape_2DCircle self) =>
            new GridColliderShape_2DCircle { pos = self.pos, allowJump = self.allowJump, radius = self.radius };

        [Restores(CIRCLE, "SetRotation")]
        public static void Circle_SetRotation(GridColliderShape_2DCircle self, Vector3 a_pivot, int a_angle) =>
            self.pos = Rotate(self.pos, a_pivot, a_angle);

        // Native copies extents and pos only (allowJump is left at its default).
        [Restores(AABB, "Clone")]
        public static GridColliderShape AABB_Clone(GridColliderShape_AABB self) =>
            new GridColliderShape_AABB { extents = self.extents, pos = self.pos };

        [Restores(AABB, "SetRotation")]
        public static void AABB_SetRotation(GridColliderShape_AABB self, Vector3 a_pivot, int a_angle) {
            self.pos = Rotate(self.pos, a_pivot, a_angle);
            Vector2 extents = self.extents;
            if (a_angle == 90) self.extents = new Vector2(extents.y, Mathf.Abs(-extents.x));
            else if (a_angle == 180) self.extents = new Vector2(extents.x, Mathf.Abs(-extents.y));
            else if (a_angle == 270) self.extents = new Vector2(Mathf.Abs(-extents.y), extents.x);
        }

        // Cardinal shapes are shared templates: Clone returns the same instance and rotation is a no-op (the flags are
        // rotated by FootprintModule.Component.RotateCardinals instead).
        [Restores(CARDINAL, "Clone")]
        public static GridColliderShape Cardinal_Clone(GridColliderShape_CardinalDirection self) => self;

        [Restores(CARDINAL, "SetRotation")]
        public static void Cardinal_SetRotation(GridColliderShape_CardinalDirection self, Vector3 a_pivot, int a_angle) { }
    }
}
