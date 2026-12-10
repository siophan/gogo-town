using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Audio;
using Core.Common.Data;
using Core.Managers;
using Core.Rumble;
using Core.Sim.Systems;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Visuals.Types.ActorVisual_Tool (held / docked tool visuals: attach, battery material, FX and audio), translated from
    // native code. Also the ToolInteractionBind leaves that native inlines into it (global namespace type, no area owns it).
    public static class R8ItemVisTool {
        const string T = "Core.Visuals.Types.ActorVisual_Tool";
        const string TIB = "ToolInteractionBind";

        [Restores(T, ".ctor")]
        public static void Ctor(ActorVisual_Tool self) => self.m_OnOverrideTransform = new Callback();

        [Restores(T, "SetActorBindInternal")]
        public static void SetActorBindInternal(ActorVisual_Tool self, bool a_isFreshlyCreated) {
            self.m_toolAttachCache = null;
            self.m_currentToolInteractionBind = null;
            SingletonManager<ActorManager>.Instance.m_components.Events.AddEventListener<ToolModule.Component>(self.Id, self.OnToolUpdated);
            self.RefreshVisuals();
        }

        [Restores(T, "ReturnVisualInternal")]
        public static void ReturnVisualInternal(ActorVisual_Tool self) {
            self.m_toolAttachCache = null;
            self.m_interactionId = 0;
            if (self.m_currentToolInteractionBind != null) {
                self.m_currentToolInteractionBind.Clear();
                self.m_currentToolInteractionBind = null;
            }
            self.m_batteryState = ToolModule.BatteryState.INIT;
            SingletonManager<ActorManager>.Instance.m_components.Events.RemoveEventListener<ToolModule.Component>(self.Id, self.OnToolUpdated);
            if (self.m_activeInteractFX != null) {
                self.m_activeInteractFX.ReturnToPool(true);
                self.m_activeInteractFX = null;
            }
            if (self.m_activeIdleFX != null) {
                self.m_activeIdleFX.ReturnToPool(true);
                self.m_activeIdleFX = null;
            }
            if (self.m_activeInteractSound != null) {
                SingletonManager<AudioManager>.Instance.TerminateEvent(self.m_activeInteractSound);
                self.m_activeInteractSound = null;
            }
            if (self.m_activeIdleSound != null) {
                SingletonManager<AudioManager>.Instance.TerminateEvent(self.m_activeIdleSound);
                self.m_activeIdleSound = null;
            }
        }

        [Restores(T, "OnToolUpdated")]
        public static void OnToolUpdated(ActorVisual_Tool self, int a_actorid) => self.RefreshVisuals();

        [Restores(T, "RefreshVisuals")]
        public static void RefreshVisuals(ActorVisual_Tool self) {
            if (!ToolModule.Component.Components.TryGet(self.Id, out ToolModule.Component tool)) return;
            Vector3 offset = Vector3.zero;
            Transform target;
            switch (tool.State) {
                case ToolModule.ToolState.HELD:
                    target = self.m_heldPos;
                    self.ToolFX_Interact(false);
                    self.ToolFX_Idle(true);
                    if (self.m_prevToolState == ToolModule.ToolState.DOCKED) self.PlayDockOutSound();
                    break;
                case ToolModule.ToolState.INTERACTING:
                    target = self.m_heldPos;
                    self.ToolFX_Interact(true);
                    self.ToolFX_Idle(false);
                    break;
                case ToolModule.ToolState.DOCKED:
                    target = self.m_dockPos;
                    offset = -ToolModule.DockCellOffset;
                    self.ToolFX_Interact(false);
                    self.ToolFX_Idle(false);
                    if (self.m_prevToolState == ToolModule.ToolState.HELD) self.PlayDockInSound();
                    break;
                default:
                    self.ToolFX_Interact(false);
                    self.ToolFX_Idle(false);
                    target = self.m_groundPos;
                    break;
            }
            if (target != null) {
                Transform root = self.m_attachRoot;
                root.localPosition = target.localPosition + offset;
                root.localRotation = target.localRotation;
            } else {
                self.m_attachRoot.localPosition = Vector3.zero;
                self.m_attachRoot.localRotation = Quaternion.identity;
            }
            self.SetBatteryMaterial(tool.BatteryState);
            self.m_prevToolState = tool.State;
        }

        [Restores(T, "GetFluxPivot")]
        public static Transform GetFluxPivot(ActorVisual_Tool self) =>
            self.m_attachRoot != null ? self.m_attachRoot : self.transform;

        [Restores(T, "SetBatteryMaterial")]
        public static void SetBatteryMaterial(ActorVisual_Tool self, ToolModule.BatteryState a_batteryState) {
            if (a_batteryState == self.m_batteryState) return;
            self.m_batteryState = a_batteryState;
            if (self.m_batteryRendererRef == null) return;
            Material[] mats = self.m_batteryRendererRef.sharedMaterials;
            switch (self.m_batteryState) {
                case ToolModule.BatteryState.FULL: mats[self.m_batteryMaterialIDX] = self.m_batteryMatFull; break;
                case ToolModule.BatteryState.MID: mats[self.m_batteryMaterialIDX] = self.m_batteryMatMid; break;
                case ToolModule.BatteryState.LOW: mats[self.m_batteryMaterialIDX] = self.m_batteryMatLow; break;
                case ToolModule.BatteryState.EMPTY: mats[self.m_batteryMaterialIDX] = self.m_batteryMatEmpty; break;
            }
            self.m_batteryRendererRef.sharedMaterials = mats;
        }

        [Restores(T, "BindToInteract")]
        public static void BindToInteract(ActorVisual_Tool self, ToolInteractionBind a_interactBind) {
            if (self.m_currentToolInteractionBind != a_interactBind && self.m_currentToolInteractionBind != null) {
                self.m_currentToolInteractionBind.Deactivate();
                self.m_currentToolInteractionBind = null;
            }
            if (self.m_currentToolInteractionBind == null && a_interactBind != null)
                a_interactBind.Activate(self.Id);
            self.m_currentToolInteractionBind = a_interactBind;
        }

        [Restores(T, "DoUpdate")]
        public static void DoUpdate(ActorVisual_Tool self) {
            self.PreUpdateInternal();
            self.SyncTransformWithMode(self.m_transformUpdateMode);
            self.PostUpdateInternal();
            if (!ToolModule.Component.Components.TryGet(self.Id, out ToolModule.Component tool)) return;
            if (tool.State == ToolModule.ToolState.INTERACTING) {
                int interactor = tool.InteractorId;
                if (interactor > 0) {
                    RumbleController controller = RumbleController.GetRumbleController(interactor);
                    if (controller == null || !controller.HasMotorSpeedOverride()) {
                        RumbleCollection.RumbleOpData op =
                            DataSourceValue<RumbleCollection.RumbleOpData>.GetOrElse(tool.Source.Tool.OnUseRumble, null);
                        if (op != null) RumbleController.SetMotorSpeedOverride(tool.InteractorId, ref op, 1);
                        self.m_interactionId = tool.InteractorId;
                    }
                }
                if (tool.State == ToolModule.ToolState.INTERACTING && tool.InteracteeId != 0) {
                    if (!VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)) return;
                    if (visuals.TryGetVisualForActor(tool.InteracteeId, out ActorVisual interactee)) {
                        ToolInteractionBind bind = interactee.GetComponentInChildren<ToolInteractionBind>();
                        if (self.m_currentToolInteractionBind != bind) self.BindToInteract(bind);
                        else if (self.m_currentToolInteractionBind != null) self.m_currentToolInteractionBind.Stay(self.Id);
                    }
                } else {
                    self.BindToInteract(null);
                }
            } else {
                self.BindToInteract(null);
            }
            if (tool.State == ToolModule.ToolState.NONE || tool.State == ToolModule.ToolState.DOCKED) {
                self.TransformUpdateMode = ActorVisual.ETransformUpdateMode.UPDATE_VISUAL_FROM_SIM_COMPONENT;
                self.m_toolAttachCache = null;
                return;
            }
            self.TransformUpdateMode = ActorVisual.ETransformUpdateMode.NO_UPDATE;
            if (self.m_toolAttachCache == null) {
                if (!VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)) return;
                if (visuals.TryGetVisualForActor(tool.InteractorId, out ActorVisual holder)) {
                    ActorVisualHuman human = holder as ActorVisualHuman;
                    self.m_toolAttachCache = human != null ? human.toolAttachT : holder.transform;
                }
            }
            if (self.m_toolAttachCache == null) return;
            Transform transform = self.transform;
            Vector3 position = self.m_toolAttachCache.position;
            Quaternion rotation = self.m_toolAttachCache.rotation;
            transform.SetPositionAndRotation(position, rotation);
        }

        [Restores(T, "DoLateUpdate")]
        public static void DoLateUpdate(ActorVisual_Tool self) {
            if (self.m_toolAttachCache == null) return;
            int parent = Actor.GetParentActor(self.Id);
            if (parent == self.Id) return;
            if (!FluxModule.Component.Components.Has(self.Id) && !FluxModule.Component.Components.Has(parent)) return;
            Transform transform = self.transform;
            Vector3 position = self.m_toolAttachCache.position;
            Quaternion rotation = self.m_toolAttachCache.rotation;
            transform.SetPositionAndRotation(position, rotation);
        }

        [Restores(T, "GetDockLocalPosition")]
        public static Vector3 GetDockLocalPosition(ActorVisual_Tool self) => self.m_dockPos.localPosition;

        [Restores(T, "ToolFX_Interact")]
        public static void ToolFX_Interact(ActorVisual_Tool self, bool bSet) {
            if (self.m_interactRotationComponent != null) self.m_interactRotationComponent.enabled = bSet;
            if (bSet == self.m_prevInteract) return;
            if (self.m_interactionId > 0 && !bSet) {
                RumbleController.ClearMotorSpeedOverride(self.m_interactionId);
                self.m_interactionId = 0;
            }
            if (self.m_interactTransformAnimComponent != null) {
                if (!bSet) self.m_interactTransformAnimComponent.TriggerStop();
                else self.m_interactTransformAnimComponent.TriggerPlay(false);
            }
            Transform fxTarget = self.m_interactFXTransformTarget != null ? self.m_interactFXTransformTarget : self.transform;
            if (!bSet) {
                if (self.m_activeInteractFX != null) {
                    self.m_activeInteractFX.ReturnToPool(false);
                    self.m_activeInteractFX = null;
                }
                if (self.m_activeInteractSound != null) {
                    self.m_activeInteractSound.FadeDownAndRemove(0.25f);
                    self.m_activeInteractSound = null;
                }
                if (self.m_toolEndInteractSound != null)
                    SingletonManager<AudioManager>.Instance.PlaySoundPositional(fxTarget, self.m_toolEndInteractSound, true, false);
            } else {
                if (self.m_activeInteractFX == null && self.m_interactFXPrefab != null)
                    self.m_activeInteractFX = GenericPooling.GetParticleObjectFromPool(self.m_interactFXPrefab, fxTarget, false);
                if (self.m_toolStartInteractSound != null)
                    SingletonManager<AudioManager>.Instance.PlaySoundPositional(fxTarget, self.m_toolStartInteractSound, true, false);
                if (self.m_activeInteractSound == null && self.m_toolInteractSound != null)
                    self.m_activeInteractSound =
                        SingletonManager<AudioManager>.Instance.PlaySoundPositional(fxTarget, self.m_toolInteractSound, false, true);
            }
            self.m_prevInteract = bSet;
        }

        [Restores(T, "ToolFX_Idle")]
        public static void ToolFX_Idle(ActorVisual_Tool self, bool bSet) {
            if (!bSet) {
                if (self.m_activeIdleFX != null) {
                    self.m_activeIdleFX.ReturnToPool(false);
                    self.m_activeIdleFX = null;
                }
                if (self.m_activeIdleSound != null) {
                    self.m_activeIdleSound.FadeDownAndRemove(0.25f);
                    self.m_activeIdleSound = null;
                }
                return;
            }
            Transform fxTarget = self.m_idleFXTransformTarget != null ? self.m_idleFXTransformTarget : self.transform;
            if (self.m_activeIdleFX == null && self.m_idleFXPrefab != null)
                self.m_activeIdleFX = GenericPooling.GetParticleObjectFromPool(self.m_idleFXPrefab, fxTarget, false);
            if (self.m_activeIdleSound == null && self.m_toolIdleSound != null)
                self.m_activeIdleSound = SingletonManager<AudioManager>.Instance.PlaySoundPositional(fxTarget, self.m_toolIdleSound, false, true);
        }

        [Restores(T, "PlayDockInSound")]
        public static void PlayDockInSound(ActorVisual_Tool self) {
            if (self.m_toolDockInSound == null) return;
            SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.transform.position, self.m_toolDockInSound, true, false);
        }

        [Restores(T, "PlayDockOutSound")]
        public static void PlayDockOutSound(ActorVisual_Tool self) {
            if (self.m_toolDockOutSound == null) return;
            SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.transform.position, self.m_toolDockOutSound, true, false);
        }

        [Restores(T, "PostTransformInternal")]
        public static void PostTransformInternal(ActorVisual_Tool self) => self.m_OnOverrideTransform?.Invoke();

        // ---------------- ToolInteractionBind leaves (inlined by native into BindToInteract / DoUpdate) ----------------
        [Restores(TIB, "Activate")]
        public static void TIB_Activate(ToolInteractionBind self, int a_toolActorID) {
            self.m_lastInteractorToolID = a_toolActorID;
            VisTrigger[] triggers = self.m_onActivateVisTriggers;
            for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(false);
            self.InformActions(true, false);
            if (a_toolActorID <= 0) return;
            if (!ToolModule.Component.Components.TryGet(a_toolActorID, out ToolModule.Component tool)) return;
            self.m_lastInteractorId = tool.InteractorId;
            self.InteractionRumble();
        }

        [Restores(TIB, "Stay")]
        public static void TIB_Stay(ToolInteractionBind self, int a_toolActorID) {
            self.m_lastInteractorToolID = a_toolActorID;
            VisTrigger[] triggers = self.m_onStayVisTriggers;
            for (int i = 0; i < triggers.Length; i++) triggers[i].TriggerPlay(false);
            self.InformActions(true, false);
            self.InteractionRumble();
        }

        [Restores(TIB, "Deactivate")]
        public static void TIB_Deactivate(ToolInteractionBind self) {
            if (self.m_lastInteractorId > 0 && self.m_rumble) {
                RumbleController.ClearMotorSpeedOverride(self.m_lastInteractorId);
                self.m_rumble = false;
            }
            VisTrigger[] activate = self.m_onActivateVisTriggers;
            for (int i = 0; i < activate.Length; i++) activate[i].TriggerStop();
            VisTrigger[] stay = self.m_onStayVisTriggers;
            for (int i = 0; i < stay.Length; i++) stay[i].TriggerStop();
            self.InformActions(false, false);
        }

        [Restores(TIB, "InteractionRumble")]
        public static void TIB_InteractionRumble(ToolInteractionBind self) {
            if (self.m_lastInteractorId <= 0) return;
            RumbleCollection.RumbleOpData op = DataSourceValue<RumbleCollection.RumbleOpData>.GetOrElse(self.Rumble, null);
            if (op == null) return;
            RumbleController.SetMotorSpeedOverride(self.m_lastInteractorId, ref op, 1);
            self.m_rumble = true;
        }
    }
}
