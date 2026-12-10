using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Debugging;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using Core.Managers;
using UnityEngine;
using GCR_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using GCR_PosC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States {
    // Remaining GridCell members (zone / prop queries, per-cell raycast and shape collision), GridCell.CollisionDef,
    // the collider shapes' static constructors and collide entry points, and the small ray / hit-info structs they use.
    // ISIL: Core/Grids/GridCell*.txt, GridColliderShape*.txt, GridRay.txt, GridRayHitInfo.txt, GridShapeHitInfo.txt.
    // 0x1805DC490 = Vector2.zero, 0x1805BFC10 / 0x1805BFCB0 / 0x1805BFD00 / 0x1805BFC60 = Vector2.up / down / left / right.
    public static class RestoredGridCellRest {
        const string CELL = "Core.Grids.GridCell";
        const string DEF = "Core.Grids.GridCell/CollisionDef";
        const string SHAPE = "Core.Grids.GridColliderShape";
        const string CIRCLE = "Core.Grids.GridColliderShape_2DCircle";
        const string AABB = "Core.Grids.GridColliderShape_AABB";
        const string CARDINAL = "Core.Grids.GridColliderShape_CardinalDirection";

        // ================================================================ GridCell: terrain / occupancy queries

        // Inlined natively everywhere: ActorManager.m_actors lookup.
        static bool TryGetActor(int a_actorId, out Actor a_actor) =>
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out a_actor);

        // True when no filter is given or the cell's terrain is one of the given types.
        [Restores(CELL, "IsSpecificTerrainType")]
        public static bool IsSpecificTerrainType(ref GridCell self, TerrainType[] a_terrainType) {
            if (a_terrainType == null || a_terrainType.Length == 0) return true;
            for (int i = 0; i < a_terrainType.Length; i++) {
                if (a_terrainType[i] == GridCell.__bf_Terrain(ref self)) return true;
            }
            return false;
        }

        // No actors in the cell; with a_ignoreZones, zone actors do not count.
        [Restores(CELL, "IsEmptyCell")]
        public static bool IsEmptyCell(ref GridCell self, bool a_ignoreZones) {
            if (!a_ignoreZones) return GridCell.__bf_Actors(ref self).Count <= 0;
            if (GridCell.__bf_Actors(ref self).Count <= 0) return true;
            foreach (int actorId in GridCell.__bf_Actors(ref self)) {
                if (!TryGetActor(actorId, out Actor actor)) continue;
                if (Actor.__f_m_actorType(actor) is ZonedPropActorType) continue;
                return false;
            }
            return true;
        }

        // No prop in the cell other than zones and vegetation.
        [Restores(CELL, "IsFreeFromProps")]
        public static bool IsFreeFromProps(ref GridCell self) {
            if (GridCell.__bf_Actors(ref self).Count <= 0) return true;
            foreach (int actorId in GridCell.__bf_Actors(ref self)) {
                if (!TryGetActor(actorId, out Actor actor)) continue;
                ActorType type = Actor.__f_m_actorType(actor);
                if (type == null) continue;
                if (type is ZonedPropActorType) continue;
                if (!(type is PropActorType)) continue;
                if (type.Is(EActorTag.Vegetation)) continue;
                return false;
            }
            return true;
        }

        [Restores(CELL, "HasNoZones")]
        public static bool HasNoZones(ref GridCell self) {
            foreach (int actorId in GridCell.__bf_Actors(ref self)) {
                if (!TryGetActor(actorId, out Actor actor)) continue;
                if (Actor.__f_m_actorType(actor) is ZonedPropActorType) return false;
            }
            return true;
        }

        // True when the cell holds a zone of a_type and no zone actor follows it in the cell's actor set (zones of
        // other types that come before the match are not rejected natively).
        [Restores(CELL, "ContainsOnlyZone")]
        public static bool ContainsOnlyZone(ref GridCell self, ZonedPropActorType a_type) {
            bool found = false;
            foreach (int actorId in GridCell.__bf_Actors(ref self)) {
                if (!TryGetActor(actorId, out Actor actor)) continue;
                ZonedPropActorType zone = Actor.__f_m_actorType(actor) as ZonedPropActorType;
                if (zone == null) continue;
                if (found) return false;
                if (zone == a_type) found = true;
            }
            return found;
        }

        // The cell's world position on the level the given actor (player) is on.
        [Restores(CELL, "ToLevelPosition")]
        public static GCR_LevelPosition ToLevelPosition(ref GridCell self, int a_playerId) {
            GCR_PosC posC = GCR_PosC.Components.Get(a_playerId);
            return new GCR_LevelPosition(GridCell.__bf_WorldPosition(ref self),
                GCR_LevelPosition.__f_m_level(ref GCR_PosC.__f_m_levelPosition(ref posC)));
        }

        // ================================================================ GridCell: collision

        static bool CanCollideInline(int a_actorA, int a_actorB) {
            if (a_actorA <= 0 || a_actorB <= 0) return true;
            if (a_actorA == a_actorB) return false;
            if (Actor.IsChildOf(a_actorA, a_actorB)) return false;
            return !Actor.IsChildOf(a_actorB, a_actorA);
        }

        // An actor never collides with itself, its parents or its children.
        [Restores(CELL, "CanCollide")]
        public static bool CanCollide(ref GridCell self, int a_actorA, int a_actorB) => CanCollideInline(a_actorA, a_actorB);

        [Restores(CELL, "IsCollisionPairDisabled")]
        public static bool IsCollisionPairDisabled(ref GridCell self, int a_actorA, int a_actorB,
            HashSet<KeyValuePair<int, int>> a_ignoreCollisionPairs) {
            int min = a_actorA < a_actorB ? a_actorA : a_actorB;
            int max = a_actorA > a_actorB ? a_actorA : a_actorB;
            return a_ignoreCollisionPairs.Contains(new KeyValuePair<int, int>(min, max));
        }

        // Grid-space XZ of an actor's position (inlined LevelPosition.WorldPosition).
        static Vector2 ActorOffset(ref GCR_PosC a_posC) {
            Vector3 world = GCR_PosC.__f_m_levelPosition(ref a_posC).WorldPosition;
            return new Vector2(world.x, world.z);
        }

        // Casts the ray against every collider registered in this cell: the collision shapes of the actors in
        // m_collideActorIDs (placed at the actor's position) and the cardinal footprint colliders. Colliders that
        // allow jumping are skipped while the source actor jumps. A cell without colliders reports a hit.
        [Restores(CELL, "ResolveRaycast")]
        public static bool ResolveRaycast(ref GridCell self, int a_sourceActorId, GridRay a_ray, ref GridRayHitInfo a_collideOut) {
            GridCell.CollisionDef def = GridCell.__f_m_colliderDef(ref self);
            if (!def.HasColliders()) return true;
            bool hit = false;
            float closestDist = float.PositiveInfinity;
            bool jumping = false;
            if (MoveableModule.Component.Components.TryGet(a_sourceActorId, out MoveableModule.Component moveC)) jumping = moveC.Jumping;
            foreach (int actorId in GridCell.__f_m_colliderDef(ref self).m_collideActorIDs) {
                if (!CanCollideInline(actorId, a_sourceActorId)) continue;
                FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(actorId);
                GCR_PosC posC = GCR_PosC.Components.Get(actorId);
                foreach (GridColliderShape shape in footprintC.CollisionShapes) {
                    if (shape.AllowJump && jumping) continue;
                    hit |= shape.CollideRaycast(a_ray, self, ActorOffset(ref posC), ref closestDist, ref a_collideOut);
                }
            }
            foreach (KeyValuePair<int, List<GridColliderShape>> pair in GridCell.CollisionDef.__f_m_footprintColliders(GridCell.__f_m_colliderDef(ref self))) {
                if (!CanCollideInline(pair.Key, a_sourceActorId)) continue;
                foreach (GridColliderShape shape in pair.Value) {
                    if (shape.AllowJump && jumping) continue;
                    hit |= shape.CollideRaycast(a_ray, self, Vector2.zero, ref closestDist, ref a_collideOut);
                }
            }
            return hit;
        }

        // Whether a_circle touches a collider of this cell that belongs to actor a_colliderId.
        [Restores(CELL, "HasOverlappingCollider")]
        public static bool HasOverlappingCollider(ref GridCell self, int a_sourceActorId, int a_colliderId, GridColliderShape_2DCircle a_circle) {
            GridShapeHitInfo hitInfo = default;
            foreach (int actorId in GridCell.__f_m_colliderDef(ref self).m_collideActorIDs) {
                if (!CanCollideInline(actorId, a_sourceActorId)) continue;
                FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(actorId);
                GCR_PosC posC = GCR_PosC.Components.Get(actorId);
                foreach (GridColliderShape shape in footprintC.CollisionShapes) {
                    if (shape.CollideShape(a_circle, self, ActorOffset(ref posC), ref hitInfo) && actorId == a_colliderId) return true;
                }
            }
            foreach (KeyValuePair<int, List<GridColliderShape>> pair in GridCell.CollisionDef.__f_m_footprintColliders(GridCell.__f_m_colliderDef(ref self))) {
                int actorId = pair.Key;
                if (!CanCollideInline(actorId, a_sourceActorId)) continue;
                foreach (GridColliderShape shape in pair.Value) {
                    if (shape.CollideShape(a_circle, self, Vector2.zero, ref hitInfo) && actorId == a_colliderId) return true;
                }
            }
            return false;
        }

        // Collides the circle with every collider of this cell and accumulates the push-out in a_hitInfoOut. A cell
        // without colliders is treated as one solid cell-sized box.
        [Restores(CELL, "ResolveShapeCollision")]
        public static bool ResolveShapeCollision(ref GridCell self, int a_sourceActorId, GridColliderShape_2DCircle circle,
            HashSet<KeyValuePair<int, int>> a_ignoreCollisionPairs, ref GridShapeHitInfo a_hitInfoOut) {
            GridCell.CollisionDef def = GridCell.__f_m_colliderDef(ref self);
            if (!def.HasColliders()) {
                Vector2Int coords = GridCell.__bf_Coordinates(ref self);
                GridCell.s_commonCellAABB.pos = new Vector2(coords.x + GridCell.s_cellAABBHalfExtentV2.x, coords.y + GridCell.s_cellAABBHalfExtentV2.y);
                return CollideOperations.CollideOp_CircleToAABB(circle, GridCell.s_commonCellAABB, ref a_hitInfoOut);
            }
            bool hit = false;
            bool jumping = false;
            if (MoveableModule.Component.Components.TryGet(a_sourceActorId, out MoveableModule.Component moveC)) jumping = moveC.Jumping;
            foreach (int actorId in GridCell.__f_m_colliderDef(ref self).m_collideActorIDs) {
                if (!CanCollideInline(actorId, a_sourceActorId)) continue;
                if (self.IsCollisionPairDisabled(a_sourceActorId, actorId, a_ignoreCollisionPairs)) continue;
                FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(actorId);
                GCR_PosC posC = GCR_PosC.Components.Get(actorId);
                foreach (GridColliderShape shape in footprintC.CollisionShapes) {
                    if (shape.AllowJump && jumping) continue;
                    hit |= shape.CollideShape(circle, self, ActorOffset(ref posC), ref a_hitInfoOut);
                }
            }
            foreach (KeyValuePair<int, List<GridColliderShape>> pair in GridCell.CollisionDef.__f_m_footprintColliders(GridCell.__f_m_colliderDef(ref self))) {
                int actorId = pair.Key;
                if (!CanCollideInline(actorId, a_sourceActorId)) continue;
                if (self.IsCollisionPairDisabled(a_sourceActorId, actorId, a_ignoreCollisionPairs)) continue;
                foreach (GridColliderShape shape in pair.Value) {
                    if (shape.AllowJump && jumping) continue;
                    hit |= shape.CollideShape(circle, self, Vector2.zero, ref a_hitInfoOut);
                }
            }
            return hit;
        }

        // ================================================================ GridCell.CollisionDef / CollisionDefInfo

        [Restores(DEF, ".ctor")]
        public static void CollisionDef_Ctor(GridCell.CollisionDef self) {
            self.m_collideActorIDs = new List<int>();
            GridCell.CollisionDef.__f_m_footprintColliders(self) = new Dictionary<int, List<GridColliderShape>>();
        }

        [Restores(DEF, "RemoveActorColliders")]
        public static void CollisionDef_RemoveActorColliders(GridCell.CollisionDef self, int a_actorId) {
            self.m_collideActorIDs.Remove(a_actorId);
            GridCell.CollisionDef.__f_m_footprintColliders(self).Remove(a_actorId);
        }

        [Restores(DEF, "AddFootprintCollider")]
        public static void CollisionDef_AddFootprintCollider(GridCell.CollisionDef self, int a_actorId, GridColliderShape a_colliderShape) {
            if (!GridCell.CollisionDef.__f_m_footprintColliders(self).TryGetValue(a_actorId, out List<GridColliderShape> shapes)) {
                shapes = new List<GridColliderShape>();
                GridCell.CollisionDef.__f_m_footprintColliders(self)[a_actorId] = shapes;
            }
            shapes.Add(a_colliderShape);
        }

        [Restores(DEF, "HasColliders")]
        public static bool CollisionDef_HasColliders(GridCell.CollisionDef self) {
            if (self.m_collideActorIDs.Count > 0) return true;
            return GridCell.CollisionDef.__f_m_footprintColliders(self).Count > 0;
        }

        [Restores(DEF, "HasColliderForActor")]
        public static bool CollisionDef_HasColliderForActor(GridCell.CollisionDef self, int a_actorId) {
            if (self.m_collideActorIDs.Count == 0) return false;
            return self.m_collideActorIDs.Contains(a_actorId);
        }

        [Restores(DEF, "HasFootprintColliderForActor")]
        public static bool CollisionDef_HasFootprintColliderForActor(GridCell.CollisionDef self, int a_actorId) =>
            GridCell.CollisionDef.__f_m_footprintColliders(self).ContainsKey(a_actorId);

        [Restores("Core.Grids.GridCell/CollisionDefInfo", ".ctor")]
        public static void CollisionDefInfo_Ctor(GridCell.CollisionDefInfo self) { }

        // ================================================================ GridColliderShape (base)

        [Restores(SHAPE, "get_m_shapeType")]
        public static GridColliderShape.ColliderShapeType Shape_get_m_shapeType(GridColliderShape self) => GridColliderShape.ColliderShapeType.UNDEFINED;

        // Fallback for shape pairs without a collide operation.
        [Restores(SHAPE, "CollideShape")]
        public static bool Shape_CollideShape(GridColliderShape self, GridColliderShape a_shapeIn, GridCell a_cell, Vector2 a_localSpaceOffset,
            ref GridShapeHitInfo a_hitInfoOut) {
            Log.Error(string.Format("{0} -> {1} collide shape not yet integrated", a_shapeIn.m_shapeType, self.m_shapeType));
            return false;
        }

        [Restores(SHAPE, ".ctor")]
        public static void Shape_Ctor(GridColliderShape self) { }

        // GridShapeHitInfo.AddCompoundTouch, inlined natively in the shape-vs-shape code below.
        static void AddCompoundTouch(ref GridShapeHitInfo a_hitInfo, Vector2 a_normal, float a_penetration) {
            float x = a_normal.x * a_penetration;
            float y = a_normal.y * a_penetration;
            if (x * x > a_hitInfo.restitutionVec.x * a_hitInfo.restitutionVec.x) a_hitInfo.restitutionVec.x = x;
            if (y * y > a_hitInfo.restitutionVec.y * a_hitInfo.restitutionVec.y) a_hitInfo.restitutionVec.y = y;
        }

        // ================================================================ GridColliderShape_2DCircle

        [Restores(CIRCLE, ".cctor")]
        public static void Circle_Cctor() {
            GridColliderShape_2DCircle.__f_s_opShape() = new GridColliderShape_2DCircle();
        }

        [Restores(CIRCLE, ".ctor")]
        public static void Circle_Ctor(GridColliderShape_2DCircle self) { }

        [Restores(CIRCLE, "CollideRaycast")]
        public static bool Circle_CollideRaycast(GridColliderShape_2DCircle self, GridRay a_ray, GridCell a_cell, Vector2 a_localSpaceOffset,
            ref float a_closestDist, ref GridRayHitInfo a_hitInfoOut) {
            self.DebugDrawShape(a_localSpaceOffset);
            GridColliderShape_2DCircle op = GridColliderShape_2DCircle.__f_s_opShape();
            op.pos = new Vector2(a_localSpaceOffset.x + self.pos.x, a_localSpaceOffset.y + self.pos.y);
            GridColliderShape_2DCircle.__f_s_opShape().radius = self.radius;
            return CollideOperations.RaytraceOp_RayToCircle(a_ray, GridColliderShape_2DCircle.__f_s_opShape(), ref a_closestDist, ref a_hitInfoOut);
        }

        [Restores(CIRCLE, "CollideShape")]
        public static bool Circle_CollideShape(GridColliderShape_2DCircle self, GridColliderShape a_shapeIn, GridCell a_cell, Vector2 a_localSpaceOffset,
            ref GridShapeHitInfo a_hitInfoOut) {
            switch (a_shapeIn.m_shapeType) {
                case GridColliderShape.ColliderShapeType.AABB: {
                    GridColliderShape_2DCircle.__f_s_opShape().pos = new Vector2(a_localSpaceOffset.x + self.pos.x, a_localSpaceOffset.y + self.pos.y);
                    GridColliderShape_2DCircle.__f_s_opShape().radius = self.radius;
                    return CollideOperations.CollideOp_CircleToAABB(GridColliderShape_2DCircle.__f_s_opShape(), a_shapeIn as GridColliderShape_AABB,
                        ref a_hitInfoOut);
                }
                case GridColliderShape.ColliderShapeType.CIRCLE: {
                    GridColliderShape_2DCircle.__f_s_opShape().pos = new Vector2(a_localSpaceOffset.x + self.pos.x, a_localSpaceOffset.y + self.pos.y);
                    GridColliderShape_2DCircle.__f_s_opShape().radius = self.radius;
                    GridColliderShape_2DCircle op = GridColliderShape_2DCircle.__f_s_opShape();
                    GridColliderShape_2DCircle other = (GridColliderShape_2DCircle)a_shapeIn;
                    float dx = other.pos.x - op.pos.x;
                    float dy = other.pos.y - op.pos.y;
                    float reach = other.radius + op.radius;
                    float distSq = dy * dy + dx * dx;
                    if (distSq > reach * reach) return false;
                    float penetration = other.radius;
                    Vector2 normal;
                    if (distSq > 0f) {
                        float dist = Mathf.Sqrt(distSq);
                        penetration = penetration + op.radius - dist;
                        normal = new Vector2(dx / dist, dy / dist);
                    } else {
                        normal = Vector2.down;
                    }
                    AddCompoundTouch(ref a_hitInfoOut, normal, penetration);
                    return true;
                }
                default:
                    return self.__base_CollideShape(a_shapeIn, a_cell, a_localSpaceOffset, ref a_hitInfoOut);
            }
        }

        // ================================================================ GridColliderShape_AABB

        [Restores(AABB, ".cctor")]
        public static void AABB_Cctor() {
            GridColliderShape_AABB.__f_s_opShape() = new GridColliderShape_AABB();
            GridColliderShape_AABB.__f_debugDrawPointOffsets() = new[] {
                new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -1f),
            };
        }

        [Restores(AABB, ".ctor")]
        public static void AABB_Ctor(GridColliderShape_AABB self) { }

        static GridColliderShape_AABB AABB_Op(GridColliderShape_AABB self, Vector2 a_localSpaceOffset) {
            GridColliderShape_AABB.__f_s_opShape().pos = new Vector2(a_localSpaceOffset.x + self.pos.x, a_localSpaceOffset.y + self.pos.y);
            GridColliderShape_AABB.__f_s_opShape().extents = self.extents;
            return GridColliderShape_AABB.__f_s_opShape();
        }

        [Restores(AABB, "CollideRaycast")]
        public static bool AABB_CollideRaycast(GridColliderShape_AABB self, GridRay a_ray, GridCell a_cell, Vector2 a_localSpaceOffset,
            ref float a_closestDist, ref GridRayHitInfo a_hitInfoOut) {
            self.DebugDrawShape(a_localSpaceOffset);
            return CollideOperations.RaytraceOp_RayToAABB(a_ray, AABB_Op(self, a_localSpaceOffset), ref a_closestDist, ref a_hitInfoOut);
        }

        [Restores(AABB, "CollideShape")]
        public static bool AABB_CollideShape(GridColliderShape_AABB self, GridColliderShape a_shapeIn, GridCell a_cell, Vector2 a_localSpaceOffset,
            ref GridShapeHitInfo a_hitInfoOut) {
            switch (a_shapeIn.m_shapeType) {
                case GridColliderShape.ColliderShapeType.CIRCLE:
                    return CollideOperations.CollideOp_CircleToAABB(a_shapeIn as GridColliderShape_2DCircle, AABB_Op(self, a_localSpaceOffset),
                        ref a_hitInfoOut);
                case GridColliderShape.ColliderShapeType.AABB: {
                    GridColliderShape_AABB op = AABB_Op(self, a_localSpaceOffset);
                    GridColliderShape_AABB other = a_shapeIn as GridColliderShape_AABB;
                    float dx = op.pos.x - other.pos.x;
                    float dy = op.pos.y - other.pos.y;
                    float overlapX = other.extents.x + op.extents.x - Mathf.Abs(dx);
                    if (overlapX <= 0f) return false;
                    float overlapY = other.extents.y + op.extents.y - Mathf.Abs(dy);
                    if (overlapY <= 0f) return false;
                    Vector2 normal;
                    float penetration;
                    if (overlapY > overlapX) {
                        normal = 0f > dx ? Vector2.left : Vector2.right;
                        penetration = overlapX;
                    } else {
                        normal = 0f > dy ? Vector2.down : Vector2.up;
                        penetration = overlapY;
                    }
                    AddCompoundTouch(ref a_hitInfoOut, normal, penetration);
                    return true;
                }
                default:
                    return self.__base_CollideShape(a_shapeIn, a_cell, a_localSpaceOffset, ref a_hitInfoOut);
            }
        }

        // ================================================================ GridColliderShape_CardinalDirection

        // One thin box per cell edge, in the order N, E, S, W (index into s_cardinalAABBs / cardinalWSOffsets).
        [Restores(CARDINAL, ".cctor")]
        public static void Cardinal_Cctor() {
            GridColliderShape_CardinalDirection.__f_flagsToShapeTemplates() =
                new Dictionary<FootprintModule.FootprintColliderFlag, GridColliderShape_CardinalDirection>();
            GridColliderShape_CardinalDirection.__f_s_thicknessAABB() = 0.05f;
            Vector2 half = GridCell.s_cellAABBHalfExtentV2;
            float thickness = GridColliderShape_CardinalDirection.__f_s_thicknessAABB();
            GridColliderShape_CardinalDirection.__f_cardinalWSOffsets() = new[] {
                new Vector2(half.x, half.y + half.y - thickness),
                new Vector2(half.x + half.x - thickness, half.y),
                new Vector2(half.x, thickness),
                new Vector2(thickness, half.y),
            };
            GridColliderShape_CardinalDirection.__f_s_cardinalAABBs() = new[] {
                new GridColliderShape_AABB { pos = Vector2.zero, extents = new Vector2(half.x, thickness) },
                new GridColliderShape_AABB { pos = Vector2.zero, extents = new Vector2(thickness, half.y) },
                new GridColliderShape_AABB { pos = Vector2.zero, extents = new Vector2(half.x, thickness) },
                new GridColliderShape_AABB { pos = Vector2.zero, extents = new Vector2(thickness, half.y) },
            };
        }

        [Restores(CARDINAL, ".ctor")]
        public static void Cardinal_Ctor(GridColliderShape_CardinalDirection self, FootprintModule.FootprintColliderFlag flagsIn) {
            GridColliderShape_CardinalDirection.__f_flags(self) = flagsIn;
        }

        // Shapes are shared: one instance per flag combination.
        [Restores(CARDINAL, "GetCollisionShapeTemplate")]
        public static GridColliderShape_CardinalDirection Cardinal_GetCollisionShapeTemplate(FootprintModule.FootprintColliderFlag a_flags) {
            if (GridColliderShape_CardinalDirection.__f_flagsToShapeTemplates().TryGetValue(a_flags, out GridColliderShape_CardinalDirection shape))
                return shape;
            shape = new GridColliderShape_CardinalDirection(a_flags);
            GridColliderShape_CardinalDirection.__f_flagsToShapeTemplates().Add(a_flags, shape);
            return shape;
        }

        static GridColliderShape_AABB Cardinal_Edge(int a_index, Vector2 a_cellPos) {
            GridColliderShape_AABB aabb = GridColliderShape_CardinalDirection.__f_s_cardinalAABBs()[a_index];
            Vector2 offset = GridColliderShape_CardinalDirection.__f_cardinalWSOffsets()[a_index];
            aabb.pos = new Vector2(a_cellPos.x + offset.x, a_cellPos.y + offset.y);
            return aabb;
        }

        static GridColliderShape_AABB Cardinal_WholeCell(Vector2 a_cellPos) {
            GridCell.s_commonCellAABB.pos = new Vector2(a_cellPos.x + GridCell.s_cellAABBHalfExtentV2.x, a_cellPos.y + GridCell.s_cellAABBHalfExtentV2.y);
            return GridCell.s_commonCellAABB;
        }

        // The shape is positioned from the cell's coordinates (a_localSpaceOffset is not used). All four edges set =
        // the whole cell; shapes flagged IGNORE_PLAYER never collide.
        [Restores(CARDINAL, "CollideRaycast")]
        public static bool Cardinal_CollideRaycast(GridColliderShape_CardinalDirection self, GridRay a_ray, GridCell a_cell, Vector2 a_localSpaceOffset,
            ref float a_closestDist, ref GridRayHitInfo a_hitInfoOut) {
            Vector2Int coords = a_cell.Coordinates;
            Vector2 cellPos = new Vector2(coords.x, coords.y);
            self.DebugDrawShape(cellPos);
            FootprintModule.FootprintColliderFlag flags = GridColliderShape_CardinalDirection.__f_flags(self);
            if (flags == FootprintModule.FootprintColliderFlag.NONE) return false;
            if ((flags & FootprintModule.FootprintColliderFlag.IGNORE_PLAYER) != 0) return false;
            if ((flags & FootprintModule.FootprintColliderFlag.ALL) == FootprintModule.FootprintColliderFlag.ALL)
                return CollideOperations.RaytraceOp_RayToAABB(a_ray, Cardinal_WholeCell(cellPos), ref a_closestDist, ref a_hitInfoOut);
            bool hit = false;
            if ((GridColliderShape_CardinalDirection.__f_flags(self) & FootprintModule.FootprintColliderFlag.N) != 0)
                hit = CollideOperations.RaytraceOp_RayToAABB(a_ray, Cardinal_Edge(0, cellPos), ref a_closestDist, ref a_hitInfoOut);
            if ((GridColliderShape_CardinalDirection.__f_flags(self) & FootprintModule.FootprintColliderFlag.E) != 0)
                hit |= CollideOperations.RaytraceOp_RayToAABB(a_ray, Cardinal_Edge(1, cellPos), ref a_closestDist, ref a_hitInfoOut);
            if ((GridColliderShape_CardinalDirection.__f_flags(self) & FootprintModule.FootprintColliderFlag.S) != 0)
                hit |= CollideOperations.RaytraceOp_RayToAABB(a_ray, Cardinal_Edge(2, cellPos), ref a_closestDist, ref a_hitInfoOut);
            if ((GridColliderShape_CardinalDirection.__f_flags(self) & FootprintModule.FootprintColliderFlag.W) != 0)
                hit |= CollideOperations.RaytraceOp_RayToAABB(a_ray, Cardinal_Edge(3, cellPos), ref a_closestDist, ref a_hitInfoOut);
            return hit;
        }

        // Only circles collide with cardinal shapes.
        [Restores(CARDINAL, "CollideShape")]
        public static bool Cardinal_CollideShape(GridColliderShape_CardinalDirection self, GridColliderShape a_shapeIn, GridCell a_cell,
            Vector2 a_localSpaceOffset, ref GridShapeHitInfo a_hitInfoOut) {
            if (a_shapeIn.m_shapeType != GridColliderShape.ColliderShapeType.CIRCLE)
                return self.__base_CollideShape(a_shapeIn, a_cell, a_localSpaceOffset, ref a_hitInfoOut);
            GridColliderShape_2DCircle circle = a_shapeIn as GridColliderShape_2DCircle;
            FootprintModule.FootprintColliderFlag flags = GridColliderShape_CardinalDirection.__f_flags(self);
            if (flags == FootprintModule.FootprintColliderFlag.NONE) return false;
            if ((flags & FootprintModule.FootprintColliderFlag.IGNORE_PLAYER) != 0) return false;
            Vector2Int coords = a_cell.Coordinates;
            Vector2 cellPos = new Vector2(coords.x, coords.y);
            if ((flags & FootprintModule.FootprintColliderFlag.ALL) == FootprintModule.FootprintColliderFlag.ALL)
                return CollideOperations.CollideOp_CircleToAABB(circle, Cardinal_WholeCell(cellPos), ref a_hitInfoOut);
            bool hit = false;
            if ((GridColliderShape_CardinalDirection.__f_flags(self) & FootprintModule.FootprintColliderFlag.N) != 0)
                hit = CollideOperations.CollideOp_CircleToAABB(circle, Cardinal_Edge(0, cellPos), ref a_hitInfoOut);
            if ((GridColliderShape_CardinalDirection.__f_flags(self) & FootprintModule.FootprintColliderFlag.E) != 0)
                hit |= CollideOperations.CollideOp_CircleToAABB(circle, Cardinal_Edge(1, cellPos), ref a_hitInfoOut);
            if ((GridColliderShape_CardinalDirection.__f_flags(self) & FootprintModule.FootprintColliderFlag.S) != 0)
                hit |= CollideOperations.CollideOp_CircleToAABB(circle, Cardinal_Edge(2, cellPos), ref a_hitInfoOut);
            if ((GridColliderShape_CardinalDirection.__f_flags(self) & FootprintModule.FootprintColliderFlag.W) != 0)
                hit |= CollideOperations.CollideOp_CircleToAABB(circle, Cardinal_Edge(3, cellPos), ref a_hitInfoOut);
            return hit;
        }

        // ================================================================ GridRay / GridRayHitInfo / GridShapeHitInfo
        // (tiny structs outside every area of this pass; the collision code above cannot work without them)

        // 0x1808558D0 = Vector2.normalized.
        [Restores("Core.Grids.GridRay", ".ctor")]
        public static void GridRay_Ctor(ref GridRay self, Vector3 worldStartPos, Vector3 direction, float maxLength) {
            self.origin = new Vector2(worldStartPos.x, worldStartPos.z);
            Vector2 dir = new Vector2(direction.x, direction.z).normalized;
            self.length = maxLength;
            self.dir = dir;
        }

        [Restores("Core.Grids.GridRay", ".ctor")]
        public static void GridRay_Ctor(ref GridRay self, Vector3 worldStartPos, Vector3 worldEndPos) {
            float dx = worldEndPos.x - worldStartPos.x;
            float dy = worldEndPos.z - worldStartPos.z;
            self.origin = new Vector2(worldStartPos.x, worldStartPos.z);
            self.dir = new Vector2(dx, dy);
            float lengthSq = dx * dx + dy * dy;
            self.length = lengthSq;
            if (lengthSq > 0f) {
                float length = Mathf.Sqrt(lengthSq);
                self.length = length;
                self.dir = new Vector2(dx / length, dy / length);
            } else {
                self.dir = Vector2.zero;
            }
        }

        [Restores("Core.Grids.GridRay", "GetWorldSpaceDir")]
        public static Vector3 GridRay_GetWorldSpaceDir(ref GridRay self) => new Vector3(self.dir.x, 0f, self.dir.y);

        [Restores("Core.Grids.GridRayHitInfo", "GetWorldSpaceHitPos")]
        public static Vector3 GridRayHitInfo_GetWorldSpaceHitPos(ref GridRayHitInfo self) => new Vector3(self.gridHitPos.x, 0f, self.gridHitPos.y);

        [Restores("Core.Grids.GridRayHitInfo", "GetWorldSpaceNormal")]
        public static Vector3 GridRayHitInfo_GetWorldSpaceNormal(ref GridRayHitInfo self) => new Vector3(self.hitNormal.x, 0f, self.hitNormal.y);

        [Restores("Core.Grids.GridRayHitInfo", "GetCellWorldPos2D")]
        public static Vector2 GridRayHitInfo_GetCellWorldPos2D(ref GridRayHitInfo self) => new Vector2(self.cellCoord.x, self.cellCoord.y);

        [Restores("Core.Grids.GridShapeHitInfo", "ResetCompound")]
        public static void GridShapeHitInfo_ResetCompound(ref GridShapeHitInfo self) => self.restitutionVec = Vector2.zero;

        // Keeps, per axis, the largest push-out seen so far.
        [Restores("Core.Grids.GridShapeHitInfo", "AddCompoundTouch")]
        public static void GridShapeHitInfo_AddCompoundTouch(ref GridShapeHitInfo self, Vector2 n, float p) => AddCompoundTouch(ref self, n, p);
    }
}
