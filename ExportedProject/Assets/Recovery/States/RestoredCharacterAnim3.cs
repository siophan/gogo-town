using Core.Actors;
using Core.Actors.Events;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Bags;
using Core.Common;
using Core.Input.Wrapper;
using Core.Items;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.Visuals;
using UnityEngine;

namespace GGT.Recovery.States {
    // Remaining ActorVisualHuman pieces translated from native code: IK target plumbing, backpack visibility and the
    // occlusion LOD properties, plus the small leaf queries they read (held actor, vehicle backpack rule, local
    // player test, bag occlusion flag).
    public static class RestoredCharacterAnim3 {
        // =====================================================================================
        // ActorVisualHuman: IK targets (the limb rigs themselves are JigRig components)
        // =====================================================================================
        [Restores("Core.Visuals.ActorVisualHuman", "ClearAllIKTargets")]
        public static void Human_ClearAllIKTargets(ActorVisualHuman self) {
            if (self.m_ikLimb_LeftArm != null) self.m_ikLimb_LeftArm.m_targetIKData = null;
            if (self.m_ikLimb_RightArm != null) self.m_ikLimb_RightArm.m_targetIKData = null;
            if (self.m_ikLimb_LeftLeg != null) self.m_ikLimb_LeftLeg.m_targetIKData = null;
            if (self.m_ikLimb_RightLeg != null) self.m_ikLimb_RightLeg.m_targetIKData = null;
        }

        [Restores("Core.Visuals.ActorVisualHuman", "SetIKTarget")]
        public static void Human_SetIKTarget(ActorVisualHuman self, HumanIK a_ikType, IKTarget a_ikTarget) {
            switch (a_ikType) {
                case HumanIK.LEFT_ARM: self.m_ikLimb_LeftArm.SetIKTarget(a_ikTarget); break;
                case HumanIK.RIGHT_ARM: self.m_ikLimb_RightArm.SetIKTarget(a_ikTarget); break;
                case HumanIK.LEFT_LEG: self.m_ikLimb_LeftLeg.SetIKTarget(a_ikTarget); break;
                case HumanIK.RIGHT_LEG: self.m_ikLimb_RightLeg.SetIKTarget(a_ikTarget); break;
            }
        }

        // Binds the hand / foot targets of the seat (or other attach point) the human was attached to.
        [Restores("Core.Visuals.ActorVisualHuman", "ApplyTransformAttachIK")]
        public static void Human_ApplyTransformAttachIK(ActorVisualHuman self, VisTagTarget.TagToTransform a_tagToTransform) {
            if (a_tagToTransform.m_ikTarget_LHand != null) self.m_ikLimb_LeftArm.SetIKTarget(a_tagToTransform.m_ikTarget_LHand.m_IKTarget);
            if (a_tagToTransform.m_ikTarget_RHand != null) self.m_ikLimb_RightArm.SetIKTarget(a_tagToTransform.m_ikTarget_RHand.m_IKTarget);
            if (a_tagToTransform.m_ikTarget_LFoot != null) self.m_ikLimb_LeftLeg.SetIKTarget(a_tagToTransform.m_ikTarget_LFoot.m_IKTarget);
            if (a_tagToTransform.m_ikTarget_RFoot != null) self.m_ikLimb_RightLeg.SetIKTarget(a_tagToTransform.m_ikTarget_RFoot.m_IKTarget);
        }

        [Restores("Core.Visuals.ActorVisualHuman", "RemoveTransformAttachIK")]
        public static void Human_RemoveTransformAttachIK(ActorVisualHuman self) => self.ClearAllIKTargets();

        [Restores("JigRig_InverseKinematicsLimb", "SetIKTarget")]
        public static void IKLimb_SetIKTarget(JigRig_InverseKinematicsLimb self, IKTarget a_targetIKData) => self.m_targetIKData = a_targetIKData;

        [Restores("JigRig_InverseKinematicsLimb", "HasIKData")]
        public static bool IKLimb_HasIKData(JigRig_InverseKinematicsLimb self) => self.m_targetIKData != null;

        // =====================================================================================
        // ActorVisualHuman: backpack bone visibility and occlusion LOD
        // =====================================================================================
        [Restores("Core.Visuals.ActorVisualHuman", "UpdateBackpackVisibility")]
        public static void Human_UpdateBackpackVisibility(ActorVisualHuman self) {
            if (!StorageModule.Component.Components.TryGet(self.Id, out StorageModule.Component _)) return;
            if (!VehicleDriverModule.Component.Components.TryGet(self.Id, out VehicleDriverModule.Component driver)) return;
            if (self.backpackBoneT == null) return;
            bool visible = VehicleModule.ShouldBackpackBeVisible(driver.ReservedVehicleId, self.Id);
            if (self.backpackBoneT.gameObject.activeSelf != visible) self.backpackBoneT.gameObject.SetActive(visible);
        }

        // The local players and humans carrying a bag that disables occlusion are never occlusion-culled.
        [Restores("Core.Visuals.ActorVisualHuman", "get_UsesOcclusionLOD")]
        public static bool Human_UsesOcclusionLOD(ActorVisualHuman self) {
            if (SingletonManager<PlayerManager>.Instance != null && SingletonManager<PlayerManager>.Instance.IsLocalPlayer(self.Id)) return false;
            if (BagModule.Component.Components.TryGet(self.Id, out BagModule.Component bags) && bags.AnyBagDisablesOcclusion()) return false;
            return true;
        }

        [Restores("Core.Visuals.ActorVisualHuman", "get_OcclusionBoundsLocalCenter")]
        public static Vector3 Human_OcclusionBoundsLocalCenter(ActorVisualHuman self) => ActorVisualHuman.k_humanCenter;

        [Restores("Core.Visuals.ActorVisualHuman", "get_OcclusionBoundsLocalExtents")]
        public static Vector3 Human_OcclusionBoundsLocalExtents(ActorVisualHuman self) => ActorVisualHuman.k_humanExtents;

        // =====================================================================================
        // Leaf queries read by the methods above
        // =====================================================================================
        [Restores("Core.Player.PlayerManager", "IsLocalPlayer")]
        public static bool PlayerManager_IsLocalPlayer(PlayerManager self, int a_playerId) =>
            self.m_players.TryGetValue(a_playerId, out PlayerWrapperBase wrapper) && wrapper is PlayerWrapper_Local;

        [Restores("Core.Bags.BagModule/Component", "AnyBagDisablesOcclusion")]
        public static bool Bag_Component_AnyBagDisablesOcclusion(ref BagModule.Component self) {
            var bagInstances = BagModule.Component.__f_m_bagInstances(ref self);
            if (bagInstances == null) return false;
            foreach (BagModule.BagSlot slot in bagInstances)
                if (slot.BagDef != null && slot.BagDef.DisableOcclusion) return true;
            return false;
        }

        // True while the held actor exists and its type has a visual (anything but VisualModeNone).
        [Restores("Core.Actors.Modules.HoldModule/Component", "get_HasVisibleHeldActor")]
        public static bool Hold_Component_HasVisibleHeldActor(ref HoldModule.Component self) {
            if (self.HeldActorId <= 0) return false;
            if (!SingletonManager<ActorManager>.Instance.HasActor(self.HeldActorId, true)) return false;
            VisualModule visual = SingletonManager<ActorManager>.Instance.GetActorType(self.HeldActorId).GetModule<VisualModule>();
            return !(visual.VisualModeType is VisualModule.VisualModeNone);
        }

        // Backpack shows while the human stores anything (or the NPC definition forces it), unless the vehicle it is
        // in hides backpacks for its driver / passengers.
        [Restores("Core.Actors.Modules.VehicleModule", "ShouldBackpackBeVisible")]
        public static bool Vehicle_ShouldBackpackBeVisible(int a_vehicleId, int a_driverId) {
            if (!StorageModule.Component.Components.TryGet(a_driverId, out StorageModule.Component storage)) return false;
            if (NPCDefinitionModule.Component.Components.TryGet(a_driverId, out NPCDefinitionModule.Component npc) && NPCDefinitionModule.Component.__f_m_backpackForcedVisible(ref npc)) return true;

            var items = ItemStorage<ItemActorType>.__f_m_items(storage.StoredItems);
            bool visible = (items != null ? items.Count : 0) != 0;

            if (!VehicleDriverModule.Component.Components.TryGet(a_driverId, out VehicleDriverModule.Component driver)) return visible;
            bool isDriving = VehicleDriverModule.Component.__f_m_isDriving(ref driver);
            bool isPassenger = VehicleDriverModule.Component.__f_m_isPassenger(ref driver);
            if (FluxModule.Component.Components.Has(a_driverId) && (isDriving || isPassenger)) return visible;
            if (!VehicleModule.Component.Components.TryGet(a_vehicleId, out VehicleModule.Component vehicle)) return visible;

            VehicleModule.BackpackVisibility flags = vehicle.Source.BackpackVisiblityFlags;
            if (isDriving && (flags & VehicleModule.BackpackVisibility.HIDE_WHEN_DRIVING) != 0) return false;
            if (isDriving && (flags & VehicleModule.BackpackVisibility.HIDE_WHEN_DRIVING_WITH_PASSENGER) != 0)
                return vehicle.PassengersActorInfo.Count > 0 ? false : visible;
            if (isPassenger && (flags & VehicleModule.BackpackVisibility.HIDE_WHEN_PASSENGER) != 0) return false;
            return visible;
        }

        // =====================================================================================
        // Actor event assets (timed / looping animation events) and their instance data. BeginAction / FinishAction
        // put the event into, and take it out of, the actor's AnimationModule component, which is what
        // ActorVisualAnimated.UpdateAnimState plays; GetNormalizedTime is the clock PlayAnim reads every frame.
        // =====================================================================================
        [Restores("Core.Common.InstantiableScriptableObject`2", "CreateSOInstance")]
        public static TInstance SO_CreateSOInstance<TInstance, TData>(InstantiableScriptableObject<TInstance, TData> self) where TInstance : SOInstance, new() where TData : SOInstanceData {
            TInstance instance = System.Activator.CreateInstance<TInstance>();
            TData data = self.CreateInstanceData(instance);
            SOInstance.__f_m_source(instance) = self;
            SOInstance.__f_m_data(instance) = data;
            return instance;
        }

        [Restores("Core.Actors.Events.ActorEvent_BasicTimedSO", "get_IsHeld")]
        public static bool BasicTimed_IsHeld(ActorEvent_BasicTimedSO self) => !self.m_transitionOut;

        [Restores("Core.Actors.Events.ActorEvent_BasicTimedSO", "get_DefaultFadeValue")]
        public static bool BasicTimed_DefaultFadeValue(ActorEvent_BasicTimedSO self) => self.m_transitionOut;

        [Restores("Core.Actors.Events.ActorEvent_BasicTimedSO", "CreateInstanceData")]
        public static ActorEventSO.InstanceData BasicTimed_CreateInstanceData(ActorEvent_BasicTimedSO self, ActorEventSO.Instance a_instance) =>
            new ActorEvent_BasicTimedSO._InstanceData(a_instance);

        // Placeholder constructor chains to InstanceData(null): redo the base assignment with the real argument.
        [Restores("Core.Actors.Events.ActorEvent_BasicTimedSO/_InstanceData", ".ctor")]
        public static void BasicTimedData_Ctor(ActorEvent_BasicTimedSO._InstanceData self, SOInstance a_instance) =>
            SOInstanceData.__bf_Instance(self) = a_instance;

        [Restores("Core.Actors.Events.ActorEvent_BasicTimedSO/_InstanceData", "get_Source")]
        public static ActorEvent_BasicTimedSO BasicTimedData_Source(ActorEvent_BasicTimedSO._InstanceData self) =>
            (ActorEvent_BasicTimedSO)((ActorEventSO.Instance)self.Instance).eventRef;

        [Restores("Core.Actors.Events.ActorEvent_BasicTimedSO/_InstanceData", "GetNormalizedTime")]
        public static float BasicTimedData_GetNormalizedTime(ActorEvent_BasicTimedSO._InstanceData self, float a_animLength) {
            switch (self.Source.m_animSpeedModifier) {
                case ActorEvent_BasicTimedSO.AnimSpeedModifier.MatchLifespan: return self.Time / self.Source.m_lifeSpan;
                case ActorEvent_BasicTimedSO.AnimSpeedModifier.SpeedMod: return self.Time / a_animLength * self.Source.m_manualSpeedMod;
                default: return self.Time / a_animLength;
            }
        }

        [Restores("Core.Actors.Events.ActorEvent_BasicTimedSO/_InstanceData", "GetAdjustedAnimLength")]
        public static float BasicTimedData_GetAdjustedAnimLength(ActorEvent_BasicTimedSO._InstanceData self) {
            switch (self.Source.m_animSpeedModifier) {
                case ActorEvent_BasicTimedSO.AnimSpeedModifier.MatchLifespan: return self.Source.m_lifeSpan;
                case ActorEvent_BasicTimedSO.AnimSpeedModifier.SpeedMod:
                    if (Mathf.Approximately(self.Source.m_manualSpeedMod, 0f)) return 0f;
                    return self.AnimLength / self.Source.m_manualSpeedMod;
                default: return self.AnimLength;
            }
        }

        [Restores("Core.Actors.Events.ActorEvent_BasicTimedSO/_InstanceData", "BeginAction")]
        public static float BasicTimedData_BeginAction(ActorEvent_BasicTimedSO._InstanceData self, int a_actorIdx) {
            self.AnimLength = self.Source.m_animSpeedModifier == ActorEvent_BasicTimedSO.AnimSpeedModifier.MatchLifespan
                ? self.Source.m_lifeSpan
                : self.Source.m_animationLength;
            if (AnimationModule.Component.Components.TryGet(a_actorIdx, out AnimationModule.Component animation)) {
                animation.StartAnimation((ActorEventSO.Instance)self.Instance);
                animation.Commit(true);
            }
            return self.AnimLength;
        }

        [Restores("Core.Actors.Events.ActorEvent_BasicTimedSO/_InstanceData", "FinishAction")]
        public static void BasicTimedData_FinishAction(ActorEvent_BasicTimedSO._InstanceData self, int a_actorIdx) {
            if (!AnimationModule.Component.Components.TryGet(a_actorIdx, out AnimationModule.Component animation)) return;
            animation.EndAnimation((ActorEventSO.Instance)self.Instance);
            animation.Commit(true);
        }

        // Advances the event clock by the ticker's game-time delta, fires the emotes whose trigger time was crossed
        // and reports completion once the (speed adjusted) clip length minus the fade-out time has passed.
        [Restores("Core.Actors.Events.ActorEvent_BasicTimedSO/_InstanceData", "Tick")]
        public static bool BasicTimedData_Tick(ActorEvent_BasicTimedSO._InstanceData self, int a_actorIdx, TimeManager.LocalTimeTicker a_LocalTime) {
            float newTime = Mathf.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_LocalTime).LastDeltaMinutes) + self.Time;
            float end = self.GetAdjustedAnimLength() - self.Source.TransitionTime;
            if (self.Source.m_emoteTriggers != null && self.Source.m_emoteTriggers.Length != 0) {
                var triggers = self.Source.m_emoteTriggers;
                for (int i = 0; i < triggers.Length; i++) {
                    ActorEvent_BasicTimedSO.EmoteTrigger trigger = triggers[i];
                    if (end * trigger.m_normalizedTriggerTime >= self.Time && newTime > end * trigger.m_normalizedTriggerTime)
                        trigger.m_emoteRef.TriggerEmoteLocal(a_actorIdx, trigger.m_holdTime, trigger.m_audioChance);
                }
            }
            self.Time = newTime;
            return newTime >= self.GetAdjustedAnimLength() - self.Source.TransitionTime;
        }

        [Restores("Core.Actors.Events.ActorEvent_LoopingSO", "get_DefaultFadeValue")]
        public static bool Looping_DefaultFadeValue(ActorEvent_LoopingSO self) => true;

        [Restores("Core.Actors.Events.ActorEvent_LoopingSO", "CreateInstanceData")]
        public static ActorEventSO.InstanceData Looping_CreateInstanceData(ActorEvent_LoopingSO self, ActorEventSO.Instance a_instance) =>
            new ActorEvent_LoopingSO._InstanceData(a_instance);

        [Restores("Core.Actors.Events.ActorEvent_LoopingSO/_InstanceData", ".ctor")]
        public static void LoopingData_Ctor(ActorEvent_LoopingSO._InstanceData self, SOInstance a_instance) =>
            SOInstanceData.__bf_Instance(self) = a_instance;

        [Restores("Core.Actors.Events.ActorEvent_LoopingSO/_InstanceData", "get_Source")]
        public static ActorEvent_LoopingSO LoopingData_Source(ActorEvent_LoopingSO._InstanceData self) =>
            (ActorEvent_LoopingSO)((ActorEventSO.Instance)self.Instance).eventRef;

        [Restores("Core.Actors.Events.ActorEvent_LoopingSO/_InstanceData", "BeginAction")]
        public static float LoopingData_BeginAction(ActorEvent_LoopingSO._InstanceData self, int a_actorIdx) {
            self.Time = 0f;
            self.IsComplete = false;
            if (AnimationModule.Component.Components.TryGet(a_actorIdx, out AnimationModule.Component animation)) {
                animation.StartAnimation((ActorEventSO.Instance)self.Instance);
                animation.Commit(true);
            }
            return 0f;
        }

        [Restores("Core.Actors.Events.ActorEvent_LoopingSO/_InstanceData", "FinishAction")]
        public static void LoopingData_FinishAction(ActorEvent_LoopingSO._InstanceData self, int a_actorIdx) {
            if (AnimationModule.Component.Components.TryGet(a_actorIdx, out AnimationModule.Component animation)) {
                animation.EndAnimation((ActorEventSO.Instance)self.Instance);
                animation.Commit(true);
            }
            self.IsComplete = true;
        }

        [Restores("Core.Actors.Events.ActorEvent_LoopingSO/_InstanceData", "EndAction")]
        public static void LoopingData_EndAction(ActorEvent_LoopingSO._InstanceData self, bool a_isSuccessful, int a_actorIdx) {
            if (AnimationModule.Component.Components.TryGet(a_actorIdx, out AnimationModule.Component animation)) {
                animation.EndAnimation((ActorEventSO.Instance)self.Instance);
                animation.Commit(true);
            }
            self.IsComplete = true;
        }

        [Restores("Core.Actors.Events.ActorEvent_LoopingSO/_InstanceData", "Tick")]
        public static bool LoopingData_Tick(ActorEvent_LoopingSO._InstanceData self, int a_actorIdx, TimeManager.LocalTimeTicker a_LocalTime) {
            self.Time += Mathf.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_LocalTime).LastDeltaMinutes);
            return self.IsComplete;
        }

        [Restores("Core.Actors.Events.ActorEvent_LoopingSO/_InstanceData", "GetNormalizedTime")]
        public static float LoopingData_GetNormalizedTime(ActorEvent_LoopingSO._InstanceData self, float a_animLength) =>
            self.Time / a_animLength * ((ActorEvent_LoopingSO)((ActorEventSO.Instance)self.Instance).eventRef).m_speed;
    }
}
