using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Treasure;
using Core.Managers;
using Core.Visuals;
using Core.Visuals.Types;
using Core.Visuals.Types.Components;
using UnityEngine;
using UnityEngine.AddressableAssets;
using ProxyC = Core.Actors.Treasure.TreasureProxyActorType.Component;
using SlotBindDef = Core.Actors.Treasure.TreasureDisplayBind.SlotBindDef;
using SlotRef = Core.Actors.Treasure.TreasureDisplayBind.SlotRef;

namespace GGT.Recovery.States {
    // Treasure actor visuals: ActorVisual_TreasureProxy (the world proxy: loads the treasure's own visual as a child, scales it
    // by the variable range, lifts it while presented, forwards present begin/end to its TreasureProxyVisualModules),
    // ActorVisual_Treasure (a collected treasure: follows its display slot transform) and TreasureDisplayBind (slot -> transform
    // lookup on a display stand's visual). Translated from the isil-annotated dumps of those types.
    // ActorVisual virtual slots used: 8 set_TransformUpdateMode, 19 RectifyVisualInternal, 24 SyncTransformWithMode,
    // 25 PreUpdateInternal, 26 PostUpdateInternal, 30 SetSampledYPos.
    public static class R7TreasureSysActorVis {
        const string VP = "Core.Actors.Treasure.ActorVisual_TreasureProxy";
        const string VT = "Core.Actors.Treasure.ActorVisual_Treasure";
        const string DB = "Core.Actors.Treasure.TreasureDisplayBind";
        const string SR = "Core.Actors.Treasure.TreasureDisplayBind/SlotRef";

        static ComponentManagerEvents Events => SingletonManager<ActorManager>.Instance.m_components.Events;

        // ======================= ActorVisual_TreasureProxy =======================

        [Restores(VP, ".ctor")]
        public static void Proxy_Ctor(ActorVisual_TreasureProxy self) {
            self.m_applyTreasureSizeRangeModule = true;
            self.m_loadProxyImage = true;
            self.m_useSampledYPosition = true;
        }

        [Restores(VP, "get_UseSampledYPos")]
        public static bool Proxy_UseSampledYPos(ActorVisual_TreasureProxy self) => self.m_useSampledYPosition;

        // Native does not call base.OnActorBindInternal; it inlines InitModules (without its RefreshPosition tail).
        [Restores(VP, "OnActorBindInternal")]
        public static void Proxy_OnActorBindInternal(ActorVisual_TreasureProxy self) {
            if (!ProxyC.Components.TryGet(self.Id, out ProxyC proxyC)) return;
            if (proxyC.TreasureType == null) return;
            TreasureProxyData proxyData = null;
            if (self.m_loadProxyImage) self.LoadProxyImage(ref proxyC, out proxyData);
            Events.AddEventListener<ProxyC>(self.Id, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnProxyChanged));
            self.m_eventListener = true;
            foreach (TreasureProxyVisualModule module in self.m_proxyModules)
                module.OnInitialized(proxyData, proxyC.IsPresenting);
            self.RefreshPosition(proxyC.IsPresenting);
        }

        // Native inlines base.DoUpdate (PreUpdateInternal, SyncTransformWithMode, PostUpdateInternal).
        [Restores(VP, "DoUpdate")]
        public static void Proxy_DoUpdate(ActorVisual_TreasureProxy self) {
            self.__base_DoUpdate();
            if (!self.m_eventListener) return;
            foreach (TreasureProxyVisualModule module in self.m_proxyModules)
                module.DoUpdate(Time.deltaTime);
        }

        // Native inlines TreasureProxyVisualModule.OnPresentBegin(false) / OnPresentEnd.
        [Restores(VP, "EVENT_OnProxyChanged")]
        public static void Proxy_EVENT_OnProxyChanged(ActorVisual_TreasureProxy self, int a_actorId) {
            ProxyC proxyC = ProxyC.Components.Get(self.Id);
            self.RefreshPosition(proxyC.IsPresenting);
            if (proxyC.IsPresenting) {
                foreach (TreasureProxyVisualModule module in self.m_proxyModules) module.OnPresentBegin(false);
            } else {
                foreach (TreasureProxyVisualModule module in self.m_proxyModules) module.OnPresentEnd();
            }
        }

        // Native does not call base.ReturnVisualInternal.
        [Restores(VP, "ReturnVisualInternal")]
        public static void Proxy_ReturnVisualInternal(ActorVisual_TreasureProxy self) {
            if (self.m_eventListener) {
                Events.RemoveEventListener<ProxyC>(self.Id, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnProxyChanged));
                self.m_eventListener = false;
            }
            foreach (TreasureProxyVisualModule module in self.m_proxyModules) module.OnReturnToPool();
            self.TryReturnProxy();
        }

        [Restores(VP, "InitModules")]
        public static void Proxy_InitModules(ActorVisual_TreasureProxy self, TreasureProxyData a_proxyData, ref ProxyC a_component) {
            foreach (TreasureProxyVisualModule module in self.m_proxyModules)
                module.OnInitialized(a_proxyData, a_component.IsPresenting);
            self.RefreshPosition(a_component.IsPresenting);
        }

        [Restores(VP, "RefreshPosition")]
        public static void Proxy_RefreshPosition(ActorVisual_TreasureProxy self, bool a_isPresenting) {
            self.m_useSampledYPosition = !a_isPresenting;
            if (self.m_presentPosOffsetContainer == null) return;
            self.m_presentPosOffsetContainer.localPosition = a_isPresenting ? self.m_presentPosOffset : Vector3.zero;
        }

        // Native inlines TreasureVariableRangeModule.Component.ToWorldSize(size, range).
        [Restores(VP, "LoadProxyImage")]
        public static void Proxy_LoadProxyImage(ActorVisual_TreasureProxy self, ref ProxyC a_component, out TreasureProxyData a_proxyData) {
            a_proxyData = null;
            if (!self.TryLoadProxy(a_component.TreasureType)) return;
            a_component.TreasureType.HasModule<TreasureProxyData>(out a_proxyData);
            if (self.m_applyTreasureSizeRangeModule
                && a_component.TreasureType.HasModule<TreasureVariableRangeModule>(out TreasureVariableRangeModule rangeModule)
                && ActorVisual_TreasureProxy.IsSize(rangeModule.VariableType)) {
                int size = TreasureVariableRangeModule.GetSize(a_component.Seed, rangeModule.Range, rangeModule.RarityCurve);
                self.m_proxyVisual.transform.localScale = TreasureVariableRangeModule.Component.ToWorldSize(size, rangeModule.Range);
                return;
            }
            self.m_proxyVisual.transform.localScale = Vector3.one;
        }

        [Restores(VP, "IsSize")]
        public static bool Proxy_IsSize(TreasureVariableSO a_valueVariableType) {
            if (a_valueVariableType == null) return true;
            return a_valueVariableType.ScaleAssetBasedOnValue;
        }

        [Restores(VP, "TryLoadProxy")]
        public static bool Proxy_TryLoadProxy(ActorVisual_TreasureProxy self, TreasureActorType a_type) {
            if (!a_type.HasModule<VisualModule>(out VisualModule visualModule)) return false;
            if (visualModule.VisualModeType == null) return false;
            AssetReference asset = visualModule.VisualModeType.GetFirstVisualAssetReference();
            if (asset == null) return false;
            if (self.m_childContainer == null) self.m_childContainer = self.transform;
            ActorVisual visual = self.Parent.GetActorVisual(a_type, asset);
            visual.transform.SetParent(self.m_childContainer, false);
            visual.transform.localPosition = Vector3.zero;
            visual.gameObject.SetActive(true);
            visual.RectifyVisualInternal();
            self.m_proxyVisual = visual;
            return true;
        }

        [Restores(VP, "TryReturnProxy")]
        public static void Proxy_TryReturnProxy(ActorVisual_TreasureProxy self) {
            if (self.m_proxyVisual == null) return;
            self.m_proxyVisual.transform.SetParent(null, false);
            self.Parent.Return(self.m_proxyVisual);
            self.m_proxyVisual.transform.localScale = Vector3.one;
            self.m_proxyVisual.transform.rotation = Quaternion.identity;
        }

        // Native inlines TreasureVariableRangeModule.Component.ToWorldSize(size, range).
        [Restores(VP, "SetSize")]
        public static void Proxy_SetSize(ActorVisual_TreasureProxy self, int a_seed, Core.Types.IntRange a_sizeRange, AnimationCurve a_curve) {
            int size = TreasureVariableRangeModule.GetSize(a_seed, a_sizeRange, a_curve);
            self.m_proxyVisual.transform.localScale = TreasureVariableRangeModule.Component.ToWorldSize(size, a_sizeRange);
        }

        // ======================= ActorVisual_Treasure =======================

        [Restores(VT, ".ctor")]
        public static void Treasure_Ctor(ActorVisual_Treasure self) => self.m_attachLSRot = Quaternion.identity;

        // Native does not call base.OnActorBindInternal.
        [Restores(VT, "OnActorBindInternal")]
        public static void Treasure_OnActorBindInternal(ActorVisual_Treasure self) {
            SingletonManager<ActorManager>.Instance.OnParentChanged.AddListener(new Action<Actor, int, int>(self.EVENT_OnParentChanged));
            self.RefreshParentState();
            if (TreasureVariableRangeModule.Component.Components.TryGet(self.Id, out TreasureVariableRangeModule.Component rangeC)
                && ActorVisual_TreasureProxy.IsSize(rangeC.Source.VariableType)) {
                self.transform.localScale = rangeC.ToWorldSize();
                return;
            }
            self.transform.localScale = Vector3.one;
        }

        [Restores(VT, "SetFloorHeight")]
        public static void Treasure_SetFloorHeight(ActorVisual_Treasure self, Actor a_actor) {
            if (Actor.__f_m_parentId(a_actor) > 0) return;
            if (self.m_attachedTransform != null) self.SetSampledYPos(true);
        }

        // Native does not call base.ReturnVisualInternal.
        [Restores(VT, "ReturnVisualInternal")]
        public static void Treasure_ReturnVisualInternal(ActorVisual_Treasure self) {
            self.TransformUpdateMode = (ActorVisual.ETransformUpdateMode)0;
            SingletonManager<ActorManager>.Instance.OnParentChanged.RemoveListener(new Action<Actor, int, int>(self.EVENT_OnParentChanged));
            self.m_parent = -1;
            self.m_isDisplayedTreasure = false;
            self.m_attachedTransform = null;
        }

        [Restores(VT, "EVENT_OnParentChanged")]
        public static void Treasure_EVENT_OnParentChanged(ActorVisual_Treasure self, Actor a_actor, int a_oldParent, int a_newParent) {
            if (a_actor.Id == self.Id) self.RefreshParentState();
        }

        // Follows the display slot transform (rotation = slot * local, position = slot.TransformPoint(local)).
        [Restores(VT, "PostUpdateInternal")]
        public static void Treasure_PostUpdateInternal(ActorVisual_Treasure self) {
            if (self.m_attachedTransform == null) {
                if (!self.m_isDisplayedTreasure) return;
                self.RefreshParentState();
                if (self.m_attachedTransform == null) return;
            }
            Transform transform = self.transform;
            transform.rotation = self.m_attachedTransform.rotation * self.m_attachLSRot;
            transform.position = self.m_attachedTransform.TransformPoint(self.m_attachLSPos);
        }

        // Native inlines ActorModule.Has<TreasureDisplayModule>(parent) (ActorManager.TryGetActor + ActorType.HasModule)
        // and TryResolveAttachedTransform.
        [Restores(VT, "RefreshParentState")]
        public static void Treasure_RefreshParentState(ActorVisual_Treasure self) {
            int parent = Actor.GetParentActor(self.Id);
            if (parent == self.Id) {
                self.m_parent = -1;
                self.m_attachedTransform = null;
                self.TransformUpdateMode = (ActorVisual.ETransformUpdateMode)0;
                return;
            }
            if (self.m_parent == parent && self.m_attachedTransform != null) return;
            bool hasDisplay = false;
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(parent, out Actor parentActor))
                hasDisplay = Actor.__f_m_actorType(parentActor).HasModule<TreasureDisplayModule>(out TreasureDisplayModule _);
            self.m_isDisplayedTreasure = hasDisplay;
            self.m_parent = parent;
            self.m_attachedTransform = null;
            self.TryResolveAttachedTransform();
        }

        [Restores(VT, "TryResolveAttachedTransform")]
        public static void Treasure_TryResolveAttachedTransform(ActorVisual_Treasure self) {
            if (!self.m_isDisplayedTreasure) return;
            if (!ActorVisuals.TryGetVisual(self.m_parent, out ActorVisual visual)) return;
            if (!visual.TryGetBindComponent<TreasureDisplayBind>(out TreasureDisplayBind bind)) return;
            if (!TreasureDisplayModule.Component.Components.TryGet(self.m_parent, out TreasureDisplayModule.Component _)) {
                self.m_isDisplayedTreasure = false;
                return;
            }
            if (bind.TryGetTransform(self.Id, out self.m_attachedTransform))
                self.TransformUpdateMode = (ActorVisual.ETransformUpdateMode)2;
        }

        // ======================= TreasureDisplayBind =======================

        [Restores(DB, ".ctor")]
        public static void Bind_Ctor(TreasureDisplayBind self) {
            self.m_drawDebugWireframe = true;
            self.m_debugMeshOverride = "Treasure_Bug_Grasshopper_Blue";
        }

        // Native inlines ActorManager.TryGetActor.
        [Restores(DB, "OnSetBindsInternal")]
        public static void Bind_OnSetBindsInternal(TreasureDisplayBind self, bool a_isFreshlyCreated) {
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.m_actorId, out Actor actor))
                self.m_activeSource = Actor.__f_m_actorType(actor);
        }

        [Restores(DB, "OnClearBindsInternal")]
        public static void Bind_OnClearBindsInternal(TreasureDisplayBind self) => self.m_activeSource = null;

        [Restores(DB, "TryGetSlotForActor")]
        public static bool Bind_TryGetSlotForActor(TreasureDisplayBind self, int a_actor, out int a_guid, out int a_index) {
            a_guid = -1;
            a_index = -1;
            if (!TreasureDisplayModule.Component.Components.TryGet(self.m_actorId, out TreasureDisplayModule.Component displayC)) return false;
            foreach (KeyValuePair<int, int> slot in TreasureDisplayModule.Component.__f_m_managedSlots(ref displayC)) {
                if (slot.Value != a_actor) continue;
                a_guid = slot.Key;
                a_index = displayC.Source.GetSlotIndex(slot.Key);
                return true;
            }
            a_guid = -1;
            a_index = -1;
            return false;
        }

        // The slot transform of the active display type, else a fallback slot by index (or the first fallback when the actor
        // is not in a slot).
        [Restores(DB, "TryGetTransform")]
        public static bool Bind_TryGetTransform(TreasureDisplayBind self, int a_actorId, out Transform a_transform) {
            a_transform = null;
            if (!self.TryGetSlotForActor(a_actorId, out int guid, out int index)) {
                if (self.m_fallbackSlots.Length != 0) a_transform = self.m_fallbackSlots[0];
                return a_transform != null;
            }
            SlotBindDef[] binds = self.m_slotBinds;
            for (int i = 0; i < binds.Length; i++) {
                SlotBindDef def = binds[i];
                if (def.Source != self.m_activeSource) continue;
                foreach (SlotRef slot in def.Slots) {
                    if (slot.GUID != guid) continue;
                    a_transform = slot.SlotTransform;
                    return true;
                }
            }
            Transform[] fallback = self.m_fallbackSlots;
            int fallbackIndex = index;
            if (fallback.Length != 0) {
                int last = fallback.Length - 1;
                fallbackIndex = index < 0 ? 0 : (index > last ? last : index);
            }
            a_transform = self.m_fallbackSlots[fallbackIndex];
            return a_transform != null;
        }

        [Restores(SR, ".ctor")]
        public static void SlotRef_Ctor(ref SlotRef self, TreasureDisplayModule.Slot a_slotRef) {
            self.GUID = a_slotRef.GUID;
            self.SlotTransform = null;
        }
    }
}
