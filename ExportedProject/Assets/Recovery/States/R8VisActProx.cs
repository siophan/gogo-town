using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Common;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using Core.Audio;
using Core.Player;
using Core.Types;
using Core.Visuals;
using Core.Visuals.Types;
using Core.Visuals.Types.Components.Actions;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using PosC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States {
    // Core.Visuals.Types.Components.Actions: proximity-driven binds VisualBindAction_OnProximityTrigger,
    // VisualBindAction_PhotoBoothFlash and VisualBindAction_LookAt. Translated from isil-annotated/VisualBindAction_*.txt
    // and objdis of FindIntersections / OnLateUpdate / UpdateTarget (float parts).
    public static class R8VisActProx {
        const string NS = "Core.Visuals.Types.Components.Actions.";
        const string PT = NS + "VisualBindAction_OnProximityTrigger";
        const string PB = NS + "VisualBindAction_PhotoBoothFlash";
        const string LA = NS + "VisualBindAction_LookAt";

        // Shared body of OnProximityTrigger / PhotoBoothFlash .FindIntersections (identical natively apart from the fields):
        // is any OpenDoorModule actor around this transform's grid cell within sqrt(a_proximitySq) on the XZ plane?
        internal static bool FindNearbyDoorUser(Component self, int a_actorId, int a_cellSearchRadius, float a_proximitySq, Actor[] a_found) {
            PosC posC = PosC.Components.Get(a_actorId);
            var level = LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref posC));
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[level.LevelIndex];
            Vector3 pos = self.transform.position;
            Vector3 gridPos = GridHelper.UnityWorldToGridSpace(grid, pos);
            var cell = new Vector2Int(Mathf.FloorToInt(gridPos.x), Mathf.FloorToInt(gridPos.z));
            if (cell.x < 0 || cell.x >= grid.Width || cell.y < 0 || cell.y >= grid.Height) return false;
            int count = SingletonManager<ActorManager>.Instance.GetActorsSpatial(grid, cell, a_cellSearchRadius, a_found,
                typeof(OpenDoorModule.Component), true);
            for (int i = 0; i < count; i++) {
                if (!PosC.Components.TryGet(a_found[i].Id, out PosC otherC)) continue;
                Vector3 other = otherC.UnityWorldPosition;
                float dx = other.x - pos.x;
                float dz = other.z - pos.z;
                if (a_proximitySq > dx * dx + dz * dz) return true;
            }
            return false;
        }

        // Inlined UpdateManager.Add / Remove(this, LATE_UPDATE).
        internal static void AddLate(UpdateMonoBehaviour self) {
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Add(ref self.HandleGroup.m_lateUpdateHandle, self, updates.m_lateUpdates);
        }

        internal static void RemoveLate(UpdateMonoBehaviour self) {
            UpdateManager updates = SingletonManager<UpdateManager>.Instance;
            updates.Remove(ref self.HandleGroup.m_lateUpdateHandle, updates.m_lateUpdates);
        }

        // ======================= VisualBindAction_OnProximityTrigger =======================

        [Restores(PT, "InitInternal")]
        public static void PT_InitInternal(VisualBindAction_OnProximityTrigger self) {
            self.m_celSearchRadius = Mathf.CeilToInt(self.m_searchProximity);
            self.m_searchProximitySq = self.m_searchProximity * self.m_searchProximity;
        }

        [Restores(PT, "OnSetBindsInternal")]
        public static void PT_OnSetBindsInternal(VisualBindAction_OnProximityTrigger self, bool a_isFreshlyCreated) {
            self.m_isPostInit = true;
            AddLate(self);
        }

        [Restores(PT, "OnClearBindsInternal")]
        public static void PT_OnClearBindsInternal(VisualBindAction_OnProximityTrigger self) {
            self.m_isPostInit = false;
            RemoveLate(self);
        }

        [Restores(PT, "ResetProx")]
        public static void PT_ResetProx(VisualBindAction_OnProximityTrigger self) => self.m_isPostInit = false;

        [Restores(PT, "OnLateUpdate")]
        public static void PT_OnLateUpdate(VisualBindAction_OnProximityTrigger self) {
            if (!self.m_isPostInit) return;
            bool prev = self.m_hasIntersectionTarget;
            bool hit = self.FindIntersections();
            self.m_hasIntersectionTarget = hit;
            if (prev == hit) return;
            var triggers = hit ? self.m_visTriggersOnEnter : self.m_visTriggersOnExit;
            for (int i = 0; i < triggers.Length; i++)
                triggers[i].TriggerPlay(false);
        }

        [Restores(PT, "FindIntersections")]
        public static bool PT_FindIntersections(VisualBindAction_OnProximityTrigger self) =>
            FindNearbyDoorUser(self, self.m_actorId, self.m_celSearchRadius, self.m_searchProximitySq,
                VisualBindAction_OnProximityTrigger.s_foundActors);

        [Restores(PT, ".ctor")]
        public static void PT_Ctor(VisualBindAction_OnProximityTrigger self) => self.m_searchProximity = 1f;

        [Restores(PT, ".cctor")]
        public static void PT_Cctor() => VisualBindAction_OnProximityTrigger.s_foundActors = new Actor[4];

        // ======================= VisualBindAction_PhotoBoothFlash =======================

        [Restores(PB, "InitInternal")]
        public static void PB_InitInternal(VisualBindAction_PhotoBoothFlash self) {
            self.m_celSearchRadius = Mathf.CeilToInt(self.m_searchProximity);
            // ResetMe inlined
            self.m_prevIntersection = false;
            self.m_timer = -1f;
            self.m_flashingTimer = 0f;
            self.m_lightFlash.enabled = false;
        }

        [Restores(PB, "OnSetBindsInternal")]
        public static void PB_OnSetBindsInternal(VisualBindAction_PhotoBoothFlash self, bool a_isFreshlyCreated) => AddLate(self);

        [Restores(PB, "OnClearBindsInternal")]
        public static void PB_OnClearBindsInternal(VisualBindAction_PhotoBoothFlash self) {
            // ResetMe inlined
            self.m_prevIntersection = false;
            self.m_timer = -1f;
            self.m_flashingTimer = 0f;
            self.m_lightFlash.enabled = false;
            RemoveLate(self);
        }

        [Restores(PB, "ResetMe")]
        public static void PB_ResetMe(VisualBindAction_PhotoBoothFlash self) {
            self.m_prevIntersection = false;
            self.m_timer = -1f;
            self.m_flashingTimer = 0f;
            self.m_lightFlash.enabled = false;
        }

        [Restores(PB, "BeginTimer")]
        public static void PB_BeginTimer(VisualBindAction_PhotoBoothFlash self) =>
            self.m_timer = UnityEngine.Random.Range(self.m_timeUntilActivatedMinMax.x, self.m_timeUntilActivatedMinMax.y);

        // While someone stands near the booth a random countdown runs; at zero the flash fires (and restarts if repeating).
        [Restores(PB, "OnLateUpdate")]
        public static void PB_OnLateUpdate(VisualBindAction_PhotoBoothFlash self) {
            bool hit = self.FindIntersections();
            bool countDown;
            if (hit != self.m_prevIntersection) {
                if (!hit) {
                    self.m_timer = -1f;
                    countDown = false;
                } else {
                    self.m_timer = UnityEngine.Random.Range(self.m_timeUntilActivatedMinMax.x, self.m_timeUntilActivatedMinMax.y);
                    countDown = true;
                }
            } else {
                countDown = hit;
            }
            if (countDown) {
                self.m_timer -= TimeManager.Instance.AppTime_LastDelta;
                if (self.m_timer <= 0f) {
                    self.ActivateTrigger();
                    if (self.m_repeating)
                        self.m_timer = UnityEngine.Random.Range(self.m_timeUntilActivatedMinMax.x, self.m_timeUntilActivatedMinMax.y);
                }
            }
            self.m_prevIntersection = hit;
            if (self.m_flashingTimer <= 0f) return;
            self.m_lightFlash.enabled = true;
            self.m_flashingTimer -= TimeManager.Instance.AppTime_LastDelta / self.m_flashTime;
            if (self.m_flashingTimer <= 0f) {
                self.m_lightFlash.enabled = false;
                return;
            }
            float t = Mathf.Clamp01(self.m_flashingTimer);
            float curve = self.m_flashCurve.Evaluate(1f - t);
            self.m_lightFlash.intensity = curve * self.m_lightIntensity;
            self.m_lightFlash.enabled = true;
        }

        [Restores(PB, "ActivateTrigger")]
        public static void PB_ActivateTrigger(VisualBindAction_PhotoBoothFlash self) {
            if (self.m_flashSound != null)
                AudioManager.Instance.PlaySoundPositional(self.transform.position, self.m_flashSound, true, false);
            self.m_flashingTimer = 1f;
        }

        [Restores(PB, "FindIntersections")]
        public static bool PB_FindIntersections(VisualBindAction_PhotoBoothFlash self) =>
            FindNearbyDoorUser(self, self.m_actorId, self.m_celSearchRadius, self.m_searchProximity * self.m_searchProximity,
                VisualBindAction_PhotoBoothFlash.s_foundActors);

        [Restores(PB, ".ctor")]
        public static void PB_Ctor(VisualBindAction_PhotoBoothFlash self) => self.m_searchProximity = 1f;

        [Restores(PB, ".cctor")]
        public static void PB_Cctor() => VisualBindAction_PhotoBoothFlash.s_foundActors = new Actor[4];

        // ======================= VisualBindAction_LookAt =======================

        [Restores(LA, "Awake")]
        public static void LA_Awake(VisualBindAction_LookAt self) => self.m_cachedRotation = self.m_moveTransform.localRotation;

        [Restores(LA, "OnSetBindsInternal")]
        public static void LA_OnSetBindsInternal(VisualBindAction_LookAt self, bool a_isFreshlyCreated) => AddLate(self);

        [Restores(LA, "OnClearBindsInternal")]
        public static void LA_OnClearBindsInternal(VisualBindAction_LookAt self) {
            self.m_currentTarget = null;
            RemoveLate(self);
        }

        [Restores(LA, "OnLateUpdate")]
        public static void LA_OnLateUpdate(VisualBindAction_LookAt self) {
            if (self.m_currentTarget == null) self.FindTarget();
            if (self.UpdateTarget()) {
                self.m_currentDelay = self.m_returnDelay;
                return;
            }
            if (self.m_moveTransform.localRotation == self.m_cachedRotation) return;
            if (self.m_currentDelay > 0f) {
                self.m_currentDelay -= Time.deltaTime;
                return;
            }
            Quaternion current = self.m_moveTransform.localRotation;
            self.m_moveTransform.localRotation = Quaternion.Slerp(current, self.m_cachedRotation, Time.deltaTime * self.m_returnSpeed);
        }

        // Turns m_moveTransform towards the current target (parent space), clamped per axis; false = no valid target.
        [Restores(LA, "UpdateTarget")]
        public static bool LA_UpdateTarget(VisualBindAction_LookAt self) {
            if (self.m_currentTarget == null) return false;
            if (self.m_currentTarget.IsPooled) {
                self.m_currentTarget = null;
                return false;
            }
            Vector3 dir = self.m_currentTarget.transform.position - self.m_lookTransform.position;
            if (self.m_sqrDistance.Override && dir.sqrMagnitude > OverrideValue<float>.__f_m_value(ref self.m_sqrDistance)) {
                self.m_currentTarget = null;
                return false;
            }
            Quaternion rot = Quaternion.LookRotation(dir);
            Transform parent = self.m_moveTransform.parent;
            if (parent != null)
                rot = Quaternion.Inverse(parent.rotation) * rot;
            float ex = rot.eulerAngles.x;
            float ey = rot.eulerAngles.y;
            float ez = rot.eulerAngles.z;
            bool xClamped = false, yClamped = false, zClamped = false;
            bool allClamped = true;
            if (self.m_xRange.Override) {
                FloatRange r = OverrideValue<FloatRange>.__f_m_value(ref self.m_xRange);
                float c = Math.Clamp(ex, r.Min, r.Max);
                xClamped = !Mathf.Approximately(c, ex);
                ex = c;
                allClamped = xClamped;
            }
            if (self.m_yRange.Override) {
                FloatRange r = OverrideValue<FloatRange>.__f_m_value(ref self.m_yRange);
                float c = Math.Clamp(ey, r.Min, r.Max);
                yClamped = !Mathf.Approximately(c, ey);
                ey = c;
                allClamped &= yClamped;
            }
            if (self.m_zRange.Override) {
                FloatRange r = OverrideValue<FloatRange>.__f_m_value(ref self.m_zRange);
                float c = Math.Clamp(ez, r.Min, r.Max);
                zClamped = !Mathf.Approximately(c, ez);
                ez = c;
                allClamped &= zClamped;
            }
            if (self.m_xRange.Override || self.m_yRange.Override || self.m_zRange.Override) {
                if (self.m_resetOnAllClamped && allClamped) return false;
                if (self.m_resetOnXClamped && xClamped) return false;
                if (self.m_resetOnYClamped && yClamped) return false;
                if (self.m_resetOnZClamped && zClamped) return false;
            }
            Transform move = self.m_moveTransform;
            Quaternion current = move.localRotation;
            Quaternion target = Quaternion.Euler(ex, ey, ez);
            move.localRotation = Quaternion.Slerp(current, target, Time.deltaTime * self.m_lookSpeed);
            return true;
        }

        // Picks the (last) local player actor visual within m_sqrDistance of m_lookTransform.
        [Restores(LA, "FindTarget")]
        public static void LA_FindTarget(VisualBindAction_LookAt self) {
            if (!VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)) return;
            foreach (int actorId in SingletonManager<PlayerManager>.Instance.ActiveActorIds) {
                if (!visuals.TryGetVisualForActor(actorId, out ActorVisual visual)) return;
                Vector3 diff = visual.transform.position - self.m_lookTransform.position;
                if (self.m_sqrDistance.Override && diff.sqrMagnitude > OverrideValue<float>.__f_m_value(ref self.m_sqrDistance))
                    continue;
                self.m_currentTarget = visual;
            }
        }

        [Restores(LA, ".ctor")]
        public static void LA_Ctor(VisualBindAction_LookAt self) { }
    }
}
