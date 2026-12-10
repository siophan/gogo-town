using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Events;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using Core.Visuals.Types.Components.Actions;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using PosC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States {
    // Core.Visuals.Types.Components.Actions.VisualBindAction_SimpleDoorProximity: a door that swings open (local Y rotation)
    // while an OpenDoorModule actor stands within m_searchProximity. The grid cells around the trigger point are sampled
    // a few per frame. Translated from isil-annotated/VisualBindAction_SimpleDoorProximity.txt and objdis of the type.
    public static class R8VisActDoor {
        const string SD = "Core.Visuals.Types.Components.Actions.VisualBindAction_SimpleDoorProximity";

        [Restores(SD, "InitInternal")]
        public static void SD_InitInternal(VisualBindAction_SimpleDoorProximity self) {
            self.m_celSearchRadius = Mathf.CeilToInt(self.m_searchProximity);
            self.m_searchProximitySq = self.m_searchProximity * self.m_searchProximity;
            Quaternion start = self.transform.localRotation;
            self.m_cachedStartRotation = start;
            self.m_cachedEndRotation = start * Quaternion.Euler(0f, self.m_rotateRange, 0f);
        }

        [Restores(SD, "OnSetBindsInternal")]
        public static void SD_OnSetBindsInternal(VisualBindAction_SimpleDoorProximity self, bool a_isFreshlyCreated) {
            GlobalEvents.OnPropMoved.AddListener(self.EVENT_OnPropMoved);
            self.m_needsCacheUpdate = true;
            // StartUpdating inlined
            if (!self.m_isUpdating) {
                R8VisActProx.AddLate(self);
                self.m_isUpdating = true;
            }
        }

        [Restores(SD, "OnClearBindsInternal")]
        public static void SD_OnClearBindsInternal(VisualBindAction_SimpleDoorProximity self) {
            // ResetDoor inlined
            self.m_sleep = false;
            self.m_currentCheckPhase = false;
            self.m_hasIntersectionTargetPrev = false;
            self.UpdateDoorPos(true);
            // StopUpdating inlined
            if (self.m_isUpdating) {
                R8VisActProx.RemoveLate(self);
                self.m_isUpdating = false;
            }
            GlobalEvents.OnPropMoved.RemoveListener(self.EVENT_OnPropMoved);
        }

        [Restores(SD, "EVENT_OnPropMoved")]
        public static void SD_EVENT_OnPropMoved(VisualBindAction_SimpleDoorProximity self, int a_actorId, LevelPosition a_newPos) {
            if (a_actorId == self.m_actorId) self.m_needsCacheUpdate = true;
        }

        [Restores(SD, "CacheDoorReq")]
        public static void SD_CacheDoorReq(VisualBindAction_SimpleDoorProximity self) {
            self.m_needsCacheUpdate = false;
            PosC posC = PosC.Components.Get(self.m_actorId);
            var level = LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref posC));
            self.m_cachedLevelGrid = GridManager.Instance.m_indexToGrid[level.LevelIndex];
            Vector3 testPos = self.m_overrideTriggerTransform != null ? self.m_overrideTriggerTransform.position : self.transform.position;
            self.m_cachedTestPos = testPos;
            self.m_cachedTestPos2D = new Vector2(self.m_cachedTestPos.x, testPos.z);
            self.m_gridCellIt = 0;
            self.m_gridCellCache.Clear();
            GridHelper.GetCellsInRadiusOverlap(self.m_cachedLevelGrid, self.m_cachedTestPos, self.m_searchProximity, ref self.m_gridCellCache);
        }

        [Restores(SD, "StartUpdating")]
        public static void SD_StartUpdating(VisualBindAction_SimpleDoorProximity self) {
            if (self.m_isUpdating) return;
            R8VisActProx.AddLate(self);
            self.m_isUpdating = true;
        }

        [Restores(SD, "StopUpdating")]
        public static void SD_StopUpdating(VisualBindAction_SimpleDoorProximity self) {
            if (!self.m_isUpdating) return;
            R8VisActProx.RemoveLate(self);
            self.m_isUpdating = false;
        }

        [Restores(SD, "ResetDoor")]
        public static void SD_ResetDoor(VisualBindAction_SimpleDoorProximity self) {
            self.m_sleep = false;
            self.m_currentCheckPhase = false;
            self.m_hasIntersectionTargetPrev = false;
            self.UpdateDoorPos(true);
        }

        [Restores(SD, "OnLateUpdate")]
        public static void SD_OnLateUpdate(VisualBindAction_SimpleDoorProximity self) {
            if (self.m_needsCacheUpdate) self.CacheDoorReq();
            SD_FindIntersections(self); // inlined natively
            if (!self.m_sleep) self.UpdateDoorPos(false);
        }

        // Samples up to 4 cached cells per call; after the last cell the phase result becomes m_hasIntersectionTargetPrev.
        [Restores(SD, "FindIntersections")]
        public static void SD_FindIntersections(VisualBindAction_SimpleDoorProximity self) {
            for (int i = 0; i < 4; i++) {
                if (!self.m_currentCheckPhase)
                    self.m_currentCheckPhase = self.SampleGridPos();
                self.m_gridCellIt++;
                if (self.m_gridCellIt >= self.m_gridCellCache.Count) {
                    self.m_hasIntersectionTargetPrev = self.m_currentCheckPhase;
                    self.m_currentCheckPhase = false;
                    self.m_gridCellIt = 0;
                    return;
                }
            }
        }

        [Restores(SD, "SampleGridPos")]
        public static bool SD_SampleGridPos(VisualBindAction_SimpleDoorProximity self) {
            if (!self.m_cachedLevelGrid.TryGetCellAtIndex(self.m_gridCellCache[self.m_gridCellIt], out GridCell cell)) return false;
            HashSet<int> actors = cell.Actors;
            if (actors.Count == 0) return false;
            foreach (int actorId in actors) {
                if (self.m_playerOnly && (actorId < 1 || actorId > 4)) continue;
                if (!DisabledActors.CanProcessActions(actorId, true)) continue;
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                if (!actor.HasComponent(VisualBindAction_SimpleDoorProximity.s_searchCompType)) continue;
                if (!PosC.Components.TryGet(actorId, out PosC posC)) continue;
                Vector3 world = posC.UnityWorldPosition;
                float dz = world.z - self.m_cachedTestPos2D.y;
                float dx = world.x - self.m_cachedTestPos2D.x;
                if (self.m_searchProximitySq > dx * dx + dz * dz) {
                    self.m_sleep = false;
                    return true;
                }
            }
            return false;
        }

        [Restores(SD, "UpdateDoorPos")]
        public static void SD_UpdateDoorPos(VisualBindAction_SimpleDoorProximity self, bool a_immediateUpdate) {
            Quaternion target = self.m_hasIntersectionTargetPrev ? self.m_cachedEndRotation : self.m_cachedStartRotation;
            if (a_immediateUpdate) {
                self.transform.localRotation = target;
                return;
            }
            Quaternion current = self.transform.localRotation;
            float speed = self.m_hasIntersectionTargetPrev ? self.m_openSpeed : self.m_closeSpeed;
            // 0x180571990 = expf (frame-rate independent damping)
            Quaternion rot = Quaternion.Slerp(current, target, 1f - Mathf.Exp(-TimeManager.Instance.AppTime_LastDelta * speed));
            self.transform.localRotation = rot;
            float closed = Quaternion.Dot(rot, self.m_cachedStartRotation);
            float prev = self.m_closedAmount;
            if (prev > 0.995f && closed <= 0.995f) {
                var triggers = self.m_visTriggersOnOpen;
                for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(false);
            } else if (prev <= 0.995f && closed > 0.995f) {
                var triggers = self.m_visTriggersOnClose;
                for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(false);
            }
            self.m_closedAmount = closed;
            if (closed >= 0.9999f) self.m_sleep = true;
        }

        [Restores(SD, "GetCurrentStartPos")]
        public static Vector3 SD_GetCurrentStartPos(VisualBindAction_SimpleDoorProximity self) => self.transform.position;

        [Restores(SD, "GetCurrentEndPos")]
        public static Vector3 SD_GetCurrentEndPos(VisualBindAction_SimpleDoorProximity self) => self.transform.TransformPoint(Vector3.right);

        [Restores(SD, ".ctor")]
        public static void SD_Ctor(VisualBindAction_SimpleDoorProximity self) {
            self.m_searchProximity = 1f;
            self.m_rotateRange = 85f;
            self.m_openSpeed = 4f;
            self.m_closeSpeed = 4f;
            self.m_gridCellCache = new List<int>();
        }

        [Restores(SD, ".cctor")]
        public static void SD_Cctor() => VisualBindAction_SimpleDoorProximity.s_searchCompType = typeof(OpenDoorModule.Component);
    }
}
