using Core.Actors;
using Core.Actors.Modules;
using Core.Debugging;
using Core.Events;
using Core.Grids;
using Core.Managers;
using Core.Visuals.Types.Components.Actions;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using PosC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States {
    // Core.Visuals.Types.Components.Actions.VisualBindAction_DoorProximity: a door (swing or curtain scale) pushed by nearby
    // OpenDoorModule actors. Everything except the two motion methods UpdateDoorPos_Swing / UpdateDoorPos_Scale (left as
    // placeholders, see report). Translated from isil-annotated/VisualBindAction_DoorProximity.txt and objdis of the type.
    public static class R8VisActDoorProx {
        const string DP = "Core.Visuals.Types.Components.Actions.VisualBindAction_DoorProximity";

        [Restores(DP, "InitInternal")]
        public static void DP_InitInternal(VisualBindAction_DoorProximity self) {
            self.m_celSearchRadius = Mathf.CeilToInt(Mathf.Max(self.m_doorLength * 0.5f, self.m_doorWidth));
            self.m_parentRef = self.transform.parent;
            if (self.m_parentRef == null) {
                Log.Error((object)"ERROR: VisualBindAction_DoorProximity cannot operate without a parent anchor transform", null);
                return;
            }
            Vector3 endLocal = self.m_parentRef.InverseTransformPoint(self.GetCurrentEndPos());
            Vector3 startLocal = self.m_parentRef.InverseTransformPoint(self.GetCurrentStartPos());
            self.m_cachedEndPosParentSpace = endLocal - startLocal;
            self.m_cachedStartRotation = self.transform.localRotation;
            self.m_cachedStartScale = self.transform.localScale;
        }

        [Restores(DP, "OnSetBindsInternal")]
        public static void DP_OnSetBindsInternal(VisualBindAction_DoorProximity self, bool a_isFreshlyCreated) {
            self.m_isPostInit = true;
            GlobalEvents.OnPropMoved.AddListener(self.EVENT_OnPropMoved);
            self.m_needsCacheUpdate = true;
            DP_StartUpdating(self); // inlined natively
        }

        // ResetDoor inlined natively (the door snaps closed), then StopUpdating inlined.
        [Restores(DP, "OnClearBindsInternal")]
        public static void DP_OnClearBindsInternal(VisualBindAction_DoorProximity self) {
            self.m_isPostInit = false;
            self.m_sleep = false;
            self.m_closedAmount = 1f;
            Vector3 start = self.GetCurrentStartPos();
            self.m_lookatTarget = start + self.m_parentRef.TransformVector(self.m_cachedEndPosParentSpace);
            DP_UpdateDoorPos(self, true);
            DP_StopUpdating(self);
            GlobalEvents.OnPropMoved.RemoveListener(self.EVENT_OnPropMoved);
        }

        [Restores(DP, "EVENT_OnPropMoved")]
        public static void DP_EVENT_OnPropMoved(VisualBindAction_DoorProximity self, int a_actorId, LevelPosition a_newPos) {
            if (a_actorId == self.m_actorId) self.m_needsCacheUpdate = true;
        }

        [Restores(DP, "StartUpdating")]
        public static void DP_StartUpdating(VisualBindAction_DoorProximity self) {
            if (self.m_isUpdating) return;
            R8VisActProx.AddLate(self);
            self.m_isUpdating = true;
        }

        [Restores(DP, "StopUpdating")]
        public static void DP_StopUpdating(VisualBindAction_DoorProximity self) {
            if (!self.m_isUpdating) return;
            R8VisActProx.RemoveLate(self);
            self.m_isUpdating = false;
        }

        [Restores(DP, "CacheDoorReq")]
        public static void DP_CacheDoorReq(VisualBindAction_DoorProximity self) {
            self.m_needsCacheUpdate = false;
            PosC posC = PosC.Components.Get(self.m_actorId);
            var level = LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref posC));
            self.m_cachedLevelGrid = GridManager.Instance.m_indexToGrid[level.LevelIndex];
            Vector3 start = self.GetCurrentStartPos();
            self.m_cachedTestPos = start;
            self.m_cachedTestPos2D = new Vector2(start.x, start.z);
        }

        [Restores(DP, "ResetDoor")]
        public static void DP_ResetDoor(VisualBindAction_DoorProximity self) {
            self.m_isPostInit = false;
            self.m_sleep = false;
            self.m_closedAmount = 1f;
            Vector3 start = self.GetCurrentStartPos();
            self.m_lookatTarget = start + self.m_parentRef.TransformVector(self.m_cachedEndPosParentSpace);
            DP_UpdateDoorPos(self, true);
        }

        [Restores(DP, "OnLateUpdate")]
        public static void DP_OnLateUpdate(VisualBindAction_DoorProximity self) {
            if (self.m_needsCacheUpdate) self.CacheDoorReq();
            self.m_hasIntersectionTarget = self.FindIntersections();
            if (self.m_sleep) return;
            DP_UpdateDoorPos(self, false);
        }

        // Averages, over every OpenDoorModule actor touching the door segment, the point the door must be pushed to
        // (m_lookatTarget); without one the target is the closed end position.
        [Restores(DP, "FindIntersections")]
        public static bool DP_FindIntersections(VisualBindAction_DoorProximity self) {
            GridManager.Grid grid = self.m_cachedLevelGrid;
            Vector3 mid = self.transform.TransformPoint(Vector3.right * self.m_doorLength * 0.5f); // GetCurrentMidPos inlined
            Vector3 gridPos = GridHelper.UnityWorldToGridSpace(grid, mid);
            var cell = new Vector2Int(Mathf.FloorToInt(gridPos.x), Mathf.FloorToInt(gridPos.z));
            if (cell.x >= 0 && cell.x < grid.Width && cell.y >= 0 && cell.y < grid.Height) {
                int count = SingletonManager<ActorManager>.Instance.GetActorsSpatial(grid, cell, self.m_celSearchRadius,
                    VisualBindAction_DoorProximity.s_foundActors, VisualBindAction_DoorProximity.s_searchCompType, true);
                if (count > 0) {
                    Vector2 sum = Vector2.zero;
                    Vector3 end = self.GetCurrentEndPos();
                    var end2D = new Vector2(end.x, end.z);
                    int hits = 0;
                    for (int i = 0; i < count; i++) {
                        int actorId = VisualBindAction_DoorProximity.s_foundActors[i].Id;
                        if (!PosC.Components.TryGet(actorId, out PosC posC)) continue;
                        Vector3 world = posC.UnityWorldPosition;
                        var actor2D = new Vector2(world.x, world.z);
                        if (!self.GetClosestPointToDoor(actor2D, self.m_actorRadiusTest, self.m_cachedTestPos2D, end2D, out Vector2 closest))
                            continue;
                        Vector2 dir = (closest - actor2D).normalized;
                        float push = (closest - actor2D).magnitude - self.m_actorRadiusTest - self.m_doorWidth;
                        hits++;
                        sum += closest - dir * push;
                    }
                    if (hits > 0) {
                        sum /= hits;
                        self.m_sleep = false;
                        self.m_lookatTarget = new Vector3(sum.x, self.m_cachedTestPos.y, sum.y);
                        return true;
                    }
                }
            }
            self.m_lookatTarget = self.m_cachedTestPos + self.m_parentRef.TransformVector(self.m_cachedEndPosParentSpace);
            return false;
        }

        [Restores(DP, "GetClosestPointToDoor")]
        public static bool DP_GetClosestPointToDoor(VisualBindAction_DoorProximity self, Vector2 a_testPoint2D, float a_testRadius,
            Vector2 a_lineStart, Vector2 a_lineEnd, out Vector2 a_intersectPoint) {
            Vector2 line = a_lineEnd - a_lineStart;
            float length = line.magnitude;
            float mag = line.magnitude;
            Vector2 dir = mag > 1E-05f ? line / mag : Vector2.zero; // Vector2.normalized inlined
            float t = Mathf.Clamp(Vector2.Dot(a_testPoint2D - a_lineStart, dir), 0f, length);
            Vector2 closest = a_lineStart + dir * t;
            a_intersectPoint = closest;
            float reach = self.m_doorWidth + a_testRadius;
            return reach * reach > (a_testPoint2D - closest).sqrMagnitude;
        }

        [Restores(DP, "UpdateDoorPos")]
        public static void DP_UpdateDoorPos(VisualBindAction_DoorProximity self, bool a_immediateUpdate) {
            switch (self.m_doorType) {
                case VisualBindAction_DoorProximity.DoorType.SWING: self.UpdateDoorPos_Swing(a_immediateUpdate); break;
                case VisualBindAction_DoorProximity.DoorType.CURTAIN_SCALE: self.UpdateDoorPos_Scale(a_immediateUpdate); break;
            }
        }

        [Restores(DP, "GetScaleRange")]
        public static float DP_GetScaleRange(VisualBindAction_DoorProximity self) => self.m_moveRange * 0.01f;

        [Restores(DP, "GetCurrentStartPos")]
        public static Vector3 DP_GetCurrentStartPos(VisualBindAction_DoorProximity self) => self.transform.position;

        [Restores(DP, "GetCurrentEndPos")]
        public static Vector3 DP_GetCurrentEndPos(VisualBindAction_DoorProximity self) =>
            self.transform.TransformPoint(Vector3.right * self.m_doorLength);

        [Restores(DP, "GetCurrentMidPos")]
        public static Vector3 DP_GetCurrentMidPos(VisualBindAction_DoorProximity self) =>
            self.transform.TransformPoint(Vector3.right * self.m_doorLength * 0.5f);

        [Restores(DP, ".ctor")]
        public static void DP_Ctor(VisualBindAction_DoorProximity self) {
            self.m_moveRange = 85f;
            self.m_doorLength = 0.6f;
            self.m_doorWidth = 0.2f;
            self.m_pushSpeed = 4f;
            self.m_closeSpeed = 4f;
            self.m_actorRadiusTest = 0.333f;
        }

        [Restores(DP, ".cctor")]
        public static void DP_Cctor() {
            VisualBindAction_DoorProximity.s_searchCompType = typeof(OpenDoorModule.Component);
            VisualBindAction_DoorProximity.s_foundActors = new Actor[4];
            // approx: native builds it with Quaternion.Internal_FromEulerRad((0, pi/2, 0)); Euler(0, 90, 0) is the same rotation
            VisualBindAction_DoorProximity.s_orientToXForward = Quaternion.Euler(0f, 90f, 0f);
        }
    }
}
