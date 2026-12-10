using System;
using System.Collections.Generic;
using Core;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Cameras;
using Core.Managers;
using Core.Managers.Common;
using Core.Options;
using Core.Visuals.Types;
using Core.Visuals.Types.Components;
using UnityEngine;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;
using HubC = Core.Actors.Modules.Spawning.SpawnHubModule.Component;
using HubState = Core.Actors.Modules.Spawning.SpawnHubModule.Component.EState;

namespace GGT.Recovery.States {
    // Small global-namespace visual helpers: VisualiseBones / VisualizeBounds (field initialisers), VisualOption
    // (renderers toggled by an option value), VisualSpawnHubBind (spawn hub active / inactive triggers),
    // VisualPlayerLightBind (per-camera player light), ActorVisual_MaintenanceRepair.
    // Translated from the annotated ISIL dumps + objdis.
    public static class P4GVisA {
        // ---------------------------------------------------------------- VisualiseBones / VisualizeBounds
        [Restores("VisualiseBones", ".ctor")]
        public static void VisualiseBones_Ctor(VisualiseBones self) {
            self.m_showOnlyWhenSelected = true;
        }

        [Restores("VisualiseBones", ".cctor")]
        public static void VisualiseBones_Cctor() {
            VisualiseBones.rootBoneCol = new Color(0f, 1f, 0f, 0.5f);
            VisualiseBones.childBoneCol = new Color(0f, 0.5f, 1f, 0.5f);
        }

        [Restores("VisualizeBounds", ".ctor")]
        public static void VisualizeBounds_Ctor(VisualizeBounds self) {
            self.bShowOnlyWhenSelected = true;
            self.ShowCenter = true;
            self.color = new Color(1f, 1f, 1f, 1f);
            self.DrawCube = true;
        }

        // ---------------------------------------------------------------- VisualSpiceBind leftovers
        [Restores("VisualSpiceBind", "ExecuteIconStudioPostMod")]
        public static void VisualSpiceBind_ExecuteIconStudioPostMod(VisualSpiceBind self, IconStudio a_iconStudioRef, UnityEngine.Object a_source) {
        }

        // ---------------------------------------------------------------- VisualOption
        // Native OnEnable and EnableListener are the same code (OnOptionChanged(m_listenType) inlined).
        static void VisualOption_Enable(VisualOption self) {
            self.DisableListener();
            GameOptions.AddEventListener(self.m_listenType, new Action<EOptionsKeys>(self.OnOptionChanged));
            EOptionsKeys key = self.m_listenType;
            int value = GameOptions.Options.GetOption(key, 0);
            VisualOption.OptionActionRef[] actions = self.m_actions;
            for (int i = 0; i < actions.Length; i++) {
                VisualOption.OptionActionRef action = actions[i];
                self.EnableDisableRenderers(action, action.m_settingRef == value);
            }
        }

        [Restores("VisualOption", "OnEnable")]
        public static void VisualOption_OnEnable(VisualOption self) => VisualOption_Enable(self);

        [Restores("VisualOption", "EnableListener")]
        public static void VisualOption_EnableListener(VisualOption self) => VisualOption_Enable(self);

        [Restores("VisualOption", "OnDisable")]
        public static void VisualOption_OnDisable(VisualOption self) => self.DisableListener();

        [Restores("VisualOption", "OnDestroy")]
        public static void VisualOption_OnDestroy(VisualOption self) => self.DisableListener();

        [Restores("VisualOption", "DisableListener")]
        public static void VisualOption_DisableListener(VisualOption self) {
            GameOptions.RemoveEventListener(self.m_listenType, new Action<EOptionsKeys>(self.OnOptionChanged));
        }

        [Restores("VisualOption", "OnOptionChanged")]
        public static void VisualOption_OnOptionChanged(VisualOption self, EOptionsKeys obj) {
            int value = GameOptions.Options.GetOption(obj, 0);
            VisualOption.OptionActionRef[] actions = self.m_actions;
            for (int i = 0; i < actions.Length; i++) {
                VisualOption.OptionActionRef action = actions[i];
                self.EnableDisableRenderers(action, action.m_settingRef == value);
            }
        }

        [Restores("VisualOption", "EnableDisableRenderers")]
        public static void VisualOption_EnableDisableRenderers(VisualOption self, VisualOption.OptionActionRef a_optionAction, bool a_isTarget) {
            Renderer[] show = a_optionAction.m_showRenderer;
            for (int i = 0; i < show.Length; i++) {
                Renderer r = show[i];
                if (r != null) r.enabled = a_isTarget;
            }
            Renderer[] hide = a_optionAction.m_hideGameRenderer;
            for (int i = 0; i < hide.Length; i++) {
                Renderer r = hide[i];
                if (r != null) r.enabled = !a_isTarget;
            }
        }

        // ---------------------------------------------------------------- VisualSpawnHubBind
        [Restores("VisualSpawnHubBind", "OnSetBindsInternal")]
        public static void SpawnHub_OnSetBindsInternal(VisualSpawnHubBind self, bool a_isFreshlyCreated) {
            ComponentManager.Instance.Events.AddEventListener<HubC>(self.m_actorId, new EventDelegate(self.EventUpdateSpawnerVis));
            self.Inform(true);
        }

        [Restores("VisualSpawnHubBind", "OnClearBindsInternal")]
        public static void SpawnHub_OnClearBindsInternal(VisualSpawnHubBind self) {
            ComponentManager.Instance.Events.RemoveEventListener<HubC>(self.m_actorId, new EventDelegate(self.EventUpdateSpawnerVis));
        }

        // Native inlines UpdateSpawnerVis(a_actorId, false) and SetState.
        [Restores("VisualSpawnHubBind", "EventUpdateSpawnerVis")]
        public static void SpawnHub_EventUpdateSpawnerVis(VisualSpawnHubBind self, int a_actorId) {
            if (!HubC.Components.TryGet(a_actorId, out HubC hubC)) return;
            bool state = hubC.State == HubState.Idle ? false : hubC.State != HubState.Finishing;
            if (state == self.m_isActiveState) return;
            self.m_isActiveState = state;
            self.Inform(false);
        }

        // Native inlines SetState.
        [Restores("VisualSpawnHubBind", "UpdateSpawnerVis")]
        public static void SpawnHub_UpdateSpawnerVis(VisualSpawnHubBind self, int a_actorId, bool a_force) {
            if (!HubC.Components.TryGet(a_actorId, out HubC hubC)) return;
            bool state = hubC.State == HubState.Idle ? false : hubC.State != HubState.Finishing;
            if (!a_force && state == self.m_isActiveState) return;
            self.m_isActiveState = state;
            self.Inform(a_force);
        }

        [Restores("VisualSpawnHubBind", "SetState")]
        public static void SpawnHub_SetState(VisualSpawnHubBind self, bool a_state, bool a_force) {
            if (!a_force && a_state == self.m_isActiveState) return;
            self.m_isActiveState = a_state;
            self.Inform(a_force);
        }

        [Restores("VisualSpawnHubBind", "Inform")]
        public static void SpawnHub_Inform(VisualSpawnHubBind self, bool a_force) {
            self.InformActions(self.m_isActiveState, a_force);
            VisTrigger[] active = self.onActiveTriggers;
            if (!self.m_isActiveState) {
                if (active != null) {
                    for (int i = 0; i < active.Length; i++) active[i].TriggerStop();
                }
                if (self.onInactiveTriggers != null) {
                    VisTrigger[] inactive = self.onInactiveTriggers;
                    for (int i = 0; i < inactive.Length; i++) inactive[i].TriggerPlay(a_force);
                }
            }
            else {
                if (active != null) {
                    for (int i = 0; i < active.Length; i++) active[i].TriggerPlay(a_force);
                }
                if (self.onInactiveTriggers != null) {
                    VisTrigger[] inactive = self.onInactiveTriggers;
                    for (int i = 0; i < inactive.Length; i++) inactive[i].TriggerStop();
                }
            }
        }

        // ---------------------------------------------------------------- VisualPlayerLightBind (small methods)
        [Restores("VisualPlayerLightBind", "OnSetBindsInternal")]
        public static void PlayerLight_OnSetBindsInternal(VisualPlayerLightBind self, bool a_isFreshlyCreated) {
            UpdateManager updates = UpdateManager.Instance;
            updates.Add(ref ((UpdatableBase)self).HandleGroup.m_perCameraBeginsHandle, self, updates.m_perCameraBegins);
            self.m_lightRef.enabled = false;
        }

        [Restores("VisualPlayerLightBind", "OnClearBindsInternal")]
        public static void PlayerLight_OnClearBindsInternal(VisualPlayerLightBind self) {
            UpdateManager updates = UpdateManager.Instance;
            updates.Remove(ref ((UpdatableBase)self).HandleGroup.m_perCameraBeginsHandle, updates.m_perCameraBegins);
        }

        [Restores("VisualPlayerLightBind", "SetVisible")]
        public static void PlayerLight_SetVisible(VisualPlayerLightBind self, bool a_isVisible) {
            self.m_lightRef.enabled = a_isVisible;
        }

        // ---------------------------------------------------------------- ActorVisual_MaintenanceRepair
        // Native does not call base.SetActorBindInternal.
        [Restores("ActorVisual_MaintenanceRepair", "SetActorBindInternal")]
        public static void MaintenanceRepair_SetActorBindInternal(ActorVisual_MaintenanceRepair self, bool aIsFreshlyCreated) {
            if (self.TerrainDamageVisual != null
                && MaintenanceRepairModule.Component.Components.TryGet(self.Id, out MaintenanceRepairModule.Component repairC)) {
                self.TerrainDamageVisual.SetActive(!(repairC.ActorToRepairId > 0));
            }
        }
    }
}
