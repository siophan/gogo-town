using System.Collections.Generic;
using System.Linq;
using Animancer;
using Core.Actors.Modules;
using Core.Debugging;
using Core.NPC;
using Core.Visuals;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Visuals pass 4, part E: MarketingDummy, a posed human visual placed by hand in a scene (screenshots,
    // menus). It is not driven by an actor: it builds its own visual from an NPC definition and freezes one frame
    // of an animation clip, or copies the pose of another skeleton.
    public static class P4VisAE {
        [Restores("Core.Visuals.MarketingDummy", ".ctor")]
        public static void Dummy_Ctor(MarketingDummy self) {
            self.m_visualSeed = -1;
            self.m_clipTimeNormalized = 0.5f;
            self.m_visualDefStack = new List<NPCVisualData>();
        }

        [Restores("Core.Visuals.MarketingDummy", "Start")]
        public static void Dummy_Start(MarketingDummy self) {
            self.InitAnims(true);
            self.SetDummyVisual();
        }

        [Restores("Core.Visuals.MarketingDummy", "SetDummyVisual")]
        public static void Dummy_SetDummyVisual(MarketingDummy self) {
            if (self.m_visDef == null) return;
            NPCVisualData customClothing = new NPCVisualData(true);
            self.m_visualDefStack.Clear();
            NPCDefinitionModule.RebuildOpStack(ref self.m_visualDefStack, self.m_visDef.m_visualDefinitionStack.ToList(), customClothing);
            self.RegenerateHumanVisual(self.m_visualSeed, self.m_visDef, null, self.m_visualDefStack.ToArray());
            self.m_isPending = true;
        }

        [Restores("Core.Visuals.MarketingDummy", "Update")]
        public static void Dummy_Update(MarketingDummy self) { }

        [Restores("Core.Visuals.MarketingDummy", "SetDummyPose")]
        public static void Dummy_SetDummyPose(MarketingDummy self) {
            if (self.m_dummyPoseType == MarketingDummy.DummyPoseType.ANIMATION_CLIP) {
                self.SetDummyPoseAnim();
                return;
            }
            if (self.m_dummyPoseType == MarketingDummy.DummyPoseType.POSED_BONE_MATCH) self.SetDummyPoseBoneMatch(); // inlined
        }

        [Restores("Core.Visuals.MarketingDummy", "SetDummyPoseBoneMatch")]
        public static void Dummy_SetDummyPoseBoneMatch(MarketingDummy self) {
            self.m_bodyAnimatorRef.enabled = false;
            self.m_animancer.enabled = false;
            if (self.skeletonRootT != null && self.m_boneMatchPoseRootT != null)
                MarketingDummy.MatchRecursive(self.skeletonRootT, self.m_boneMatchPoseRootT);
        }

        // Copies the local transform of the bone of the same name under rootB onto every bone under currentA.
        [Restores("Core.Visuals.MarketingDummy", "MatchRecursive")]
        public static void Dummy_MatchRecursive(Transform currentA, Transform rootB) {
            Transform match = MarketingDummy.FindChildByName(rootB, currentA.name);
            if (match != null) {
                currentA.localPosition = match.localPosition;
                currentA.localRotation = match.localRotation;
                currentA.localScale = match.localScale;
            }
            for (int i = 0; i < currentA.childCount; i++)
                MarketingDummy.MatchRecursive(currentA.GetChild(i), rootB);
        }

        [Restores("Core.Visuals.MarketingDummy", "FindChildByName")]
        public static Transform Dummy_FindChildByName(Transform root, string name) {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++) {
                Transform found = MarketingDummy.FindChildByName(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        // Freezes the body clip (and the first clip of the holding event on its own masked layer) at the chosen
        // normalised time.
        [Restores("Core.Visuals.MarketingDummy", "SetDummyPoseAnim")]
        public static void Dummy_SetDummyPoseAnim(MarketingDummy self) {
            if (self.m_dummyClip != null) {
                self.m_idleState = self.m_locoLayer.Play(self.m_dummyClip);
                self.m_idleState.Time = self.m_idleState.Length * self.m_clipTimeNormalized;
                self.m_idleState.Speed = 0f;
            }
            if (self.m_holdingEvent != null) {
                AnimancerLayer layer = self.GetLayer(self.m_holdingEvent.Layer, self.m_animancer);
                layer.SetMask(self.m_holdingEvent.Mask);
                self.m_holdState = layer.Play(self.m_holdingEvent.Clips[0]);
                self.m_holdState.Time = self.m_holdState.Length * self.m_clipTimeNormalized;
                self.m_holdState.Speed = 0f;
            }
        }

        // The emote override's clips when there is one, else the two loose clips, sampled at the set times.
        [Restores("Core.Visuals.MarketingDummy", "SetFacialFeatures")]
        public static void Dummy_SetFacialFeatures(MarketingDummy self) {
            if (self.m_facialFeatures == null) {
                Log.Error((object)"Error: no facial features found", (UnityEngine.Object)null);
                return;
            }
            self.m_facialFeatures.UpdateMaterialDependencies(self.m_headMaterialInstance);
            if (self.m_emoteOverride != null) {
                FacialFeatures facialFeatures = self.m_facialFeatures;
                AnimationClip mouthClip = self.m_emoteOverride.ClipFromTransition(self.m_emoteOverride.m_animClipMouth);
                float mouthTime = self.m_mouthTime;
                AnimationClip eyeClip = self.m_emoteOverride.ClipFromTransition(self.m_emoteOverride.m_animClipEye);
                facialFeatures.ManualSampleEmote(mouthClip, mouthTime, eyeClip, self.m_eyeTime, false);
                return;
            }
            if (self.m_mouthClip != null && self.m_eyeClip != null)
                self.m_facialFeatures.ManualSampleEmote(self.m_mouthClip, self.m_mouthTime, self.m_eyeClip, self.m_eyeTime, false);
        }

        [Restores("Core.Visuals.MarketingDummy", "OnActorBindInternal")]
        public static void Dummy_OnActorBindInternal(MarketingDummy self) {
            Log.Error((object)"ERROR: This isn't intended to be used inside an actor basis. Talk to Joel!", (UnityEngine.Object)null);
        }

        [Restores("Core.Visuals.MarketingDummy", "ReturnVisualInternal")]
        public static void Dummy_ReturnVisualInternal(MarketingDummy self) {
            self.__base_ReturnVisualInternal();
            Log.Error((object)"ERROR: This isn't intended to be used inside an actor basis. Talk to Joel!", (UnityEngine.Object)null);
        }

        [Restores("Core.Visuals.MarketingDummy", "ConsumeAnimationTick")]
        public static void Dummy_ConsumeAnimationTick(MarketingDummy self, ref AnimationModule.Component animationComponent, ref PositionModule.Component positionComponent, ref RotationModule.Component rotationComponent, ref MoveableModule.Component moveComponent) { }
    }
}
