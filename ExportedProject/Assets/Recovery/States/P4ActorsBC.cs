using System;
using System.Collections.Generic;
using Core.Actors.Categories;
using Core.Actors.Treasure;
using Core.Audio;
using Core.Common;
using Core.Managers;
using Core.Pooling;
using Core.Sim.Systems;
using Core.Utils;
using System.Text;
using UnityEngine;

namespace GGT.Recovery.States {
    // par4 / actorsB: Core.Actors.Treasure.TreasureBugTest (the hopping treasure bug visual; objdump
    // 0x180d73f10 .. 0x180d75910, float constants read from .rdata), TreasureDisplayModule.Slot.ToString
    // (0x180d76b00) and ActorCategoryCollection<T>.BuildHierarchy (shared generic body 0x18229d220).
    public static class P4ActorsBC {
        const string T = "Core.Actors.Treasure.TreasureBugTest";

        [Restores(T, ".cctor")]
        public static void Cctor() {
            TreasureBugTest.s_localPosCenter = Vector3.zero;
            TreasureBugTest.s_gridDistMax = 0.5f;
            TreasureBugTest.s_defaultDelayBeforeFirstJump = 1.5f;
        }

        [Restores(T, ".ctor")]
        public static void Ctor(TreasureBugTest self) {
            self.m_jumpDuration = 0.25f;
            self.m_jumpPosCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f));
            self.m_jumpYScaleCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 1f));
        }

        [Restores(T, "OnInitializedInternal")]
        public static void OnInitializedInternal(TreasureBugTest self, TreasureProxyData a_proxyData) {
            self.SetLocalPos(Vector3.zero);
            self.SetLocalRot(Quaternion.identity);
            self.SetLocalSquish(1f);

            if (!(a_proxyData is null) && a_proxyData.BugAlertSound != null) self.m_attractSoundOp = a_proxyData.BugAlertSound;
            else self.m_attractSoundOp = self.m_attractSoundDefault;

            self.m_attractTimer = self.m_attractDelay.RandomInRange_IncludeToNearestFloat(Rando.global);
            if (!self.IsPresenting) {
                self.m_isJumping = false;
                self.m_nextJumpTime = Mathf.Max(TreasureBugTest.s_defaultDelayBeforeFirstJump,
                    self.m_delayBetweenJumps.RandomInRange_IncludeToNearestFloat(Rando.transitory));
            }
        }

        [Restores(T, "OnPresentBeginInternal")]
        public static void OnPresentBeginInternal(TreasureBugTest self, bool a_wasPresentingWhenShown) {
            self.SetLocalPos(Vector3.zero);
            self.SetLocalRot(Quaternion.identity);
            self.SetLocalSquish(1f);
        }

        [Restores(T, "OnPresentEndInternal")]
        public static void OnPresentEndInternal(TreasureBugTest self) { }

        [Restores(T, "DoUpdate")]
        public static void DoUpdate(TreasureBugTest self, float a_deltaTime) {
            if (self.IsPresenting) return;
            if (self.m_isJumping) self.UpdateJump(a_deltaTime);
            else if (self.m_nextJumpTime <= 0f) self.StartJump();
            else self.m_nextJumpTime -= a_deltaTime;
            self.UpdateAttract(a_deltaTime);
        }

        [Restores(T, "SetLocalPos")]
        public static void SetLocalPos(TreasureBugTest self, Vector3 a_lPos) {
            self.transform.localPosition = a_lPos;
        }

        // Squash and stretch: y takes the factor, x / z widen by what y lost.
        [Restores(T, "SetLocalSquish")]
        public static void SetLocalSquish(TreasureBugTest self, float a_squishFactor) {
            float xz = 1f - a_squishFactor + 1f;
            self.transform.localScale = new Vector3(xz, a_squishFactor, xz);
        }

        [Restores(T, "SetLocalRot")]
        public static void SetLocalRot(TreasureBugTest self, Quaternion a_lRot) {
            self.transform.localRotation = a_lRot;
        }

        // Picks a random height and a random point around s_localPosCenter, and the rotation that faces it.
        [Restores(T, "StartJump")]
        public static void StartJump(TreasureBugTest self) {
            self.m_startLocalDest = self.transform.localPosition;
            self.m_startRotation = self.transform.localRotation;
            self.m_isJumping = true;
            self.m_currentJumpHeight = self.m_jumpYRange.RandomInRange_IncludeToNearestFloat(Rando.global);

            float x = Rando.global.NextFloat() - 0.5f; // approx: inlined Rando.NextFloat (xorshift step * REAL_UNIT_INT)
            float z = Rando.global.NextFloat() - 0.5f; // approx: inlined Rando.NextFloat
            self.m_currentLocalDest = new Vector3(x, 0f, z).normalized;
            self.m_currentLocalDest *= self.m_jumpXZRange.RandomInRange_IncludeToNearestFloat(Rando.global) * TreasureBugTest.s_gridDistMax;
            self.m_currentLocalDest += TreasureBugTest.s_localPosCenter;

            self.m_destRotation = Quaternion.FromToRotation(Vector3.forward, self.m_currentLocalDest - self.transform.localPosition);
            self.m_jumpTime = 0f;
        }

        [Restores(T, "UpdateJump")]
        public static void UpdateJump(TreasureBugTest self, float a_deltaTime) {
            float t = Mathf.Clamp01(self.m_jumpTime / self.m_jumpDuration);

            Vector3 pos = Vector3.Lerp(self.m_startLocalDest, self.m_currentLocalDest, t);
            pos.y = Mathf.Clamp01(self.m_jumpPosCurve.Evaluate(t)) * self.m_currentJumpHeight;
            self.SetLocalPos(pos);

            self.SetLocalRot(self.m_autoRotation ? Quaternion.Lerp(self.m_startRotation, self.m_destRotation, t) : Quaternion.identity);
            self.SetLocalSquish(Mathf.Clamp01(self.m_jumpYScaleCurve.Evaluate(t)));

            if (t >= 1f) self.EndJump(); // approx: EndJump is inlined here in native
            else self.m_jumpTime += a_deltaTime;
        }

        [Restores(T, "EndJump")]
        public static void EndJump(TreasureBugTest self) {
            self.m_isJumping = false;
            self.SetLocalPos(self.m_currentLocalDest);
            self.SetLocalRot(self.m_destRotation);
            self.SetLocalSquish(1f);
            self.m_nextJumpTime = self.m_delayBetweenJumps.RandomInRange_IncludeToNearestFloat(Rando.global);
        }

        // Every m_attractDelay seconds: the alert sound and the attract particles at the bug's position.
        [Restores(T, "UpdateAttract")]
        public static void UpdateAttract(TreasureBugTest self, float a_deltaTime) {
            self.m_attractTimer -= a_deltaTime;
            if (!(self.m_attractTimer <= 0f)) return;
            self.m_attractTimer = self.m_attractDelay.RandomInRange_IncludeToNearestFloat(Rando.global);

            if (self.m_attractSoundOp != null)
                SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.transform.position, self.m_attractSoundOp, true, false);
            if (self.m_attractPFX != null)
                GenericPooling.GetParticleObjectFromPool(self.m_attractPFX, self.transform.position, Quaternion.identity, true, 1);
        }

        // "[guid] <b>Category</b>, <b>Category</b>" (debug names of the allowed categories), or the
        // "all allowed" text when the slot has no category filter.
        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Slot", "ToString")]
        public static string SlotToString(ref TreasureDisplayModule.Slot self) {
            if (self.AllowedCategories.Length == 0) return string.Format("[{0}] <b>All Treasures Allowed</b>", self.GUID);
            using (StringBuilderPool.Get(out StringBuilder builder)) {
                builder.Append(string.Format("[{0}] ", self.GUID));
                for (int i = 0; i < self.AllowedCategories.Length; i++) {
                    builder.Append("<b>" + self.AllowedCategories[i].DebugName + "</b>");
                    if (i < self.AllowedCategories.Length - 1) builder.Append(", ");
                }
                return builder.ToString();
            }
        }

        // Category tree: one node per value under a synthetic root; values with a parent are moved from the
        // root into their parent's children.
        [Restores("Core.Actors.Categories.ActorCategoryCollection`1", "BuildHierarchy")]
        public static ActorCategoryCollection<T>.Node BuildHierarchy<T>(ActorCategoryCollection<T> self) where T : ActorCategory {
            var lookup = new Dictionary<UID, ActorCategoryCollection<T>.Node>();
            var root = new ActorCategoryCollection<T>.Node();
            root.Children = new List<ActorCategoryCollection<T>.Node>();

            foreach (T value in self.m_values) {
                var node = new ActorCategoryCollection<T>.Node();
                // Inlined Ref(collection, item, debugName) constructor and ActorCategory.ID getter.
                UIDCollectionBase<T>.Ref element = default;
                element.CollectionId = self.GUID;
                element.ItemId = ActorCategory.__f_m_uid(value);
                element.DebugName = value.DebugName;
                node.Element = element;
                node.Children = new List<ActorCategoryCollection<T>.Node>();
                lookup[ActorCategory.__f_m_uid(value)] = node;
                root.Children.Add(node);
            }

            foreach (T value in self.m_values) {
                if (!value.TryGetParent(out UID collection, out UID parentId)) continue;
                if (collection != self.GUID || !lookup.TryGetValue(parentId, out ActorCategoryCollection<T>.Node parent))
                    throw new Exception(value.DebugName + " in " + self.name + " has invalid parent");
                if (parent.Children == null) parent.Children = new List<ActorCategoryCollection<T>.Node>();
                ActorCategoryCollection<T>.Node child = lookup[ActorCategory.__f_m_uid(value)];
                parent.Children.Add(child);
                root.Children.Remove(child);
            }
            return root;
        }
    }
}
