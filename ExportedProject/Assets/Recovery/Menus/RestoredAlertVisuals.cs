using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Alerts;
using Core.Alerts.Binds;
using Core.Cameras;
using Core.Conditions;
using Core.Data;
using Core.Debugging;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.Recipes;
using Core.Tools.Extensions;
using Core.Types;
using Core.UI.Alerts;
using Core.Visuals;
using AlertBind = Core.Alerts.Binds.AlertBind;
using ActorVisualUIAttachPosition = Core.Visuals.Types.Components.ActorVisualUIAttachPosition;
using DG.Tweening;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;
using AV_EAlertState = Core.Alerts.AlertManager.EAlertState;
using AV_Delegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;
using AV_UIB = Core.UI.UIBehaviour;

namespace GGT.Recovery.Menus {
    // Alert binds (ISIL AlertBind_NestedType_Instance.txt, ComponentAlertBind.txt, InventoryAlertBind.txt,
    // MaintenanceRepairAlertBind.txt): a bind hooks an alert instance to the component-changed events of the actors it
    // depends on. Instance = the up to three actor ids a bind listens to (primary + two alternates).
    public static class RestoredAlertVisualsBinds {
        const string INST = "Core.Alerts.Binds.AlertBind/Instance";
        const string CB = "Core.Alerts.Binds.ComponentAlertBind";
        const string IB = "Core.Alerts.Binds.InventoryAlertBind";
        const string MB = "Core.Alerts.Binds.MaintenanceRepairAlertBind";

        // ---------------- AlertBind.Instance: +0 PrimaryBindId (readonly), +4 AltBind1, +8 AltBind2 ----------------

        [Restores(INST, ".ctor")]
        public static void Instance_Ctor(ref AlertBind.Instance self, int a_primaryBindId) {
            // PrimaryBindId is a public readonly field at offset 0: written through a reinterpreted ref.
            UnsafeUtility.As<AlertBind.Instance, int>(ref self) = a_primaryBindId;
            self.AltBind1 = -1;
            self.AltBind2 = -1;
        }

        [Restores(INST, "HasBind")]
        public static bool Instance_HasBind(ref AlertBind.Instance self) =>
            self.PrimaryBindId > 0 || self.AltBind1 > 0 || self.AltBind2 > 0;

        [Restores(INST, "Involves")]
        public static bool Instance_Involves(ref AlertBind.Instance self, int a_actorId) {
            if (self.PrimaryBindId > 0 && self.PrimaryBindId == a_actorId) return true;
            if (self.AltBind1 > 0 && self.AltBind1 == a_actorId) return true;
            return self.AltBind2 > 0 && self.AltBind2 == a_actorId;
        }

        // ---------------- ComponentAlertBind: +0x10 ComponentType ----------------

        [Restores(CB, ".ctor")]
        public static void Component_Ctor(ComponentAlertBind self) { }

        // inlined AlertBind.Instance.Involves
        [Restores(CB, "Involves")]
        public static bool Component_Involves(ComponentAlertBind self, AlertBind.Instance a_instance, int a_actorId) {
            if (a_instance.PrimaryBindId > 0 && a_instance.PrimaryBindId == a_actorId) return true;
            if (a_instance.AltBind1 > 0 && a_instance.AltBind1 == a_actorId) return true;
            return a_instance.AltBind2 > 0 && a_instance.AltBind2 == a_actorId;
        }

        [Restores(CB, "Create")]
        public static ComponentAlertBind Create(Type a_type) {
            ComponentAlertBind bind = new ComponentAlertBind();
            bind.ComponentType = new TypeRef(a_type);
            return bind;
        }

        [Restores(CB, "GetTargetID")]
        public static int Component_GetTargetID(ComponentAlertBind self, int a_id) => a_id;

        // Finds the component of ComponentType on the target actor or one of its children and listens to its changes.
        [Restores(CB, "TryBind")]
        public static bool Component_TryBind(ComponentAlertBind self, int a_id, AV_Delegate a_onBindTrigger, out AlertBind.Instance a_instance) {
            a_instance = default;
            int target = self.GetTargetID(a_id);
            if (target <= 0) return false;
            Type type = self.ComponentType.Type;
            IActorComponent cache = ComponentCache.Get(type);
            if (cache == null || !cache.TryGetInChildren(target, out IActorComponent _, out int actorId)) {
                Log.Error(string.Format("#Alerts# Unable to find {0} on {1}.", type.GetFriendlyName(), a_id));
                return false;
            }
            ComponentManager.Instance.Events.AddEventListenerForType(actorId, self.ComponentType.Type, a_onBindTrigger);
            a_instance = new AlertBind.Instance(actorId);
            return true;
        }

        [Restores(CB, "ClearBind")]
        public static void Component_ClearBind(ComponentAlertBind self, AlertBind.Instance a_instance, AV_Delegate a_onBindTrigger) {
            if (a_instance.PrimaryBindId <= 0) return;
            ComponentManager.Instance.Events.RemoveEventListenerForType(a_instance.PrimaryBindId, self.ComponentType.Type, a_onBindTrigger);
        }

        // ---------------- InventoryAlertBind: +0x18 StorageType ----------------

        [Restores(IB, ".ctor")]
        public static void Inventory_Ctor(InventoryAlertBind self) { }

        [Restores(IB, "GetTargetID")]
        public static int Inventory_GetTargetID(InventoryAlertBind self, int a_id) {
            switch (self.StorageType) {
                case InventoryAlertBind.EStorageType.Input: return InventoryModuleHelper.GetInputStorage(a_id);
                case InventoryAlertBind.EStorageType.Output: return InventoryModuleHelper.GetOutputStorage(a_id);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        // Besides the storage component (base bind) the alert also follows the recipe / item inventory of the actor itself.
        [Restores(IB, "TryBind")]
        public static bool Inventory_TryBind(InventoryAlertBind self, int a_id, AV_Delegate a_onBindTrigger, out AlertBind.Instance a_instance) {
            a_instance = default;
            if (!self.__base_TryBind(a_id, a_onBindTrigger, ref a_instance)) a_instance = default;
            if (InventoryModuleBase<Recipe>.Components.TryGet(a_id, out InventoryModuleBase<Recipe>.Component _)) {
                a_instance.AltBind1 = a_id;
                ComponentManager.Instance.Events.AddEventListener<InventoryModuleBase<Recipe>.Component>(a_id, a_onBindTrigger);
            }
            if (InventoryModuleBase<ItemActorType>.Components.TryGet(a_id, out InventoryModuleBase<ItemActorType>.Component _)) {
                a_instance.AltBind2 = a_id;
                ComponentManager.Instance.Events.AddEventListener<InventoryModuleBase<ItemActorType>.Component>(a_id, a_onBindTrigger);
            }
            return a_instance.PrimaryBindId > 0 || a_instance.AltBind1 > 0 || a_instance.AltBind2 > 0;
        }

        [Restores(IB, "ClearBind")]
        public static void Inventory_ClearBind(InventoryAlertBind self, AlertBind.Instance a_id, AV_Delegate a_onBindTrigger) {
            // inlined ComponentAlertBind.ClearBind
            if (a_id.PrimaryBindId > 0)
                ComponentManager.Instance.Events.RemoveEventListenerForType(a_id.PrimaryBindId, self.ComponentType.Type, a_onBindTrigger);
            if (a_id.AltBind1 > 0)
                ComponentManager.Instance.Events.RemoveEventListener<InventoryModuleBase<Recipe>.Component>(a_id.AltBind1, a_onBindTrigger);
            if (a_id.AltBind2 > 0)
                ComponentManager.Instance.Events.RemoveEventListener<InventoryModuleBase<ItemActorType>.Component>(a_id.AltBind2, a_onBindTrigger);
        }

        // ---------------- MaintenanceRepairAlertBind ----------------

        [Restores(MB, ".ctor")]
        public static void Maintenance_Ctor(MaintenanceRepairAlertBind self) { }

        [Restores(MB, "TryBind")]
        public static bool Maintenance_TryBind(MaintenanceRepairAlertBind self, int a_id, AV_Delegate a_onBindTrigger, out AlertBind.Instance a_instance) {
            a_instance = default;
            if (!self.__base_TryBind(a_id, a_onBindTrigger, ref a_instance)) a_instance = default;
            if (MaintenanceRepairModule.Component.Components.TryGet(a_id, out MaintenanceRepairModule.Component _)) {
                a_instance.AltBind1 = a_id;
                ComponentManager.Instance.Events.AddEventListener<MaintenanceRepairModule.Component>(a_id, a_onBindTrigger);
            }
            if (StorageModule.Component.Components.Has(a_id)) {
                a_instance.AltBind2 = a_id;
                ComponentManager.Instance.Events.AddEventListener<StorageModule.Component>(a_id, a_onBindTrigger);
            }
            return a_instance.PrimaryBindId > 0 || a_instance.AltBind1 > 0 || a_instance.AltBind2 > 0;
        }

        [Restores(MB, "ClearBind")]
        public static void Maintenance_ClearBind(MaintenanceRepairAlertBind self, AlertBind.Instance a_id, AV_Delegate a_onBindTrigger) {
            // inlined ComponentAlertBind.ClearBind
            if (a_id.PrimaryBindId > 0)
                ComponentManager.Instance.Events.RemoveEventListenerForType(a_id.PrimaryBindId, self.ComponentType.Type, a_onBindTrigger);
            if (a_id.AltBind1 > 0)
                ComponentManager.Instance.Events.RemoveEventListener<MaintenanceRepairModule.Component>(a_id.AltBind1, a_onBindTrigger);
            if (a_id.AltBind2 > 0)
                ComponentManager.Instance.Events.RemoveEventListener<StorageModule.Component>(a_id.AltBind2, a_onBindTrigger);
        }
    }

    // Core.Alerts.AlertVisuals (ISIL AlertVisuals.txt): visual sub module that keeps the AlertManager subscribed (one
    // shared handle) to every actor that is currently visible to a local player.
    // Fields: 0x20 m_isInitialized, 0x21 m_wasPreloading, 0x24 m_handle, 0x28 m_subscribedAlerts.
    public static class RestoredAlertVisuals {
        const string AV = "Core.Alerts.AlertVisuals";

        [Restores(AV, ".ctor")]
        public static void Ctor(AlertVisuals self) {
            self.m_handle = -1;
            self.m_subscribedAlerts = new HashSet<int>();
        }

        [Restores(AV, "OnGameExitInternal")]
        public static void OnGameExitInternal(AlertVisuals self) {
            self.m_handle = -1;
            self.m_isInitialized = false;
            self.m_wasPreloading = false;
            self.m_subscribedAlerts.Clear();
        }

        [Restores(AV, "OnLevelChangedInternal")]
        public static void OnLevelChangedInternal(AlertVisuals self, ELocalPlayerId a_playerId) { }

        // While any player is preloading only the hidden actors are processed; once preloading ends (or on the first
        // ready tick) everything inside the visible camera cells is subscribed again.
        [Restores(AV, "OnVisualSystemTick")]
        public static void OnVisualSystemTick(AlertVisuals self, List<int> a_visibleActors, List<int> a_createdVisibleActors, List<int> a_hiddenActors) {
            if (RuntimeManager.__bf_RuntimeState(SingletonManager<RuntimeManager>.Instance) != RuntimeManager.ERuntimeState.Ready) return;
            if (ActorVisibility.IsAnyPreloading()) {
                self.m_wasPreloading = true;
            } else {
                if (!self.m_isInitialized) {
                    self.SubscribeToVisibleAlerts();
                    self.m_isInitialized = true;
                    return;
                }
                if (self.m_wasPreloading) {
                    self.m_wasPreloading = false;
                    self.SubscribeToVisibleAlerts();
                }
                foreach (int actorId in a_visibleActors) self.SubscribeToAlerts(actorId);
                foreach (int actorId in a_createdVisibleActors) self.SubscribeToAlerts(actorId);
            }
            foreach (int actorId in a_hiddenActors) self.UnsubscribeToAlerts(actorId);
        }

        [Restores(AV, "OnActorDestroyed")]
        public static void OnActorDestroyed(AlertVisuals self, int a_actorId) => self.UnsubscribeToAlerts(a_actorId);

        [Restores(AV, "SubscribeToAlerts")]
        public static void SubscribeToAlerts(AlertVisuals self, int a_actorId) {
            if (self.m_subscribedAlerts.Contains(a_actorId)) return;
            if (!SingletonManager<AlertManager>.Instance.Subscribe(a_actorId, ref self.m_handle)) return;
            self.m_subscribedAlerts.Add(a_actorId);
        }

        [Restores(AV, "UnsubscribeToAlerts")]
        public static void UnsubscribeToAlerts(AlertVisuals self, int a_actorId) {
            if (self.m_handle == -1) return;
            if (!self.m_subscribedAlerts.Remove(a_actorId)) return;
            SingletonManager<AlertManager>.Instance.Unsubscribe(a_actorId, self.m_handle);
        }

        // Every actor standing in a grid cell that a local player's camera currently sees.
        [Restores(AV, "SubscribeToVisibleAlerts")]
        public static void SubscribeToVisibleAlerts(AlertVisuals self) {
            foreach (PlayerWrapper_Local wrapper in SingletonManager<PlayerManager>.Instance.ActiveLocalActors) {
                NativeParallelHashMap<int, int> cells = CameraGridCull.__f_m_visibleCells(PlayerCamera.__f_m_cameraGridCull(wrapper.m_cameraModule));
                if (!cells.IsCreated) continue;
                if (cells.IsEmpty) continue;
                GridManager.Grid grid = SingletonManager<GridManager>.Instance[PlayerWrapper_Local.__bf_LocalId(wrapper)];
                foreach (KeyValue<int, int> cell in cells) {
                    foreach (int actorId in Grid2D<GridCell>.__f_m_cells(grid)[cell.Key].Actors) self.SubscribeToAlerts(actorId);
                }
            }
        }
    }

    // Core.UI.Alerts.UIV_AlertGroup (ISIL UIV_AlertGroup.txt): the stack of alert items shown above one actor. Owned and
    // positioned by UIV_AlertDisplay; items are recycled through the group's own m_alertItemPool list.
    // Fields: 0x78 m_container, 0x80 m_activeFrame, 0x84 m_isActive, 0x85 m_inRange, 0x88 m_lastRangeChange, 0x8C m_id,
    // 0x90 m_activeAlertItems, 0x98 m_alertItemPool, 0xA0 m_attachPosition, 0xA8 m_alertItemPrefabPool, 0xB0 Display.
    public static class RestoredAlertVisualsGroup {
        const string AG = "Core.UI.Alerts.UIV_AlertGroup";

        [Restores(AG, ".cctor")]
        public static void Cctor() {
            UIV_AlertGroup.s_marker = new ProfilerMarker("UIV_AlertGroup.OnAlertStateChange");
        }

        [Restores(AG, ".ctor")]
        public static void Ctor(UIV_AlertGroup self) {
            self.m_activeAlertItems = new List<UIV_AlertItem>();
            self.m_alertItemPool = new List<UIV_AlertItem>();
        }

        [Restores(AG, "SetActive")]
        public static void SetActive(UIV_AlertGroup self, bool a_resetActiveFrame) {
            if (!self.m_isActive && a_resetActiveFrame) self.m_activeFrame = Time.frameCount;
            self.m_isActive = true;
        }

        [Restores(AG, "get_WasJustSetActive")]
        public static bool get_WasJustSetActive(UIV_AlertGroup self) => self.m_activeFrame == Time.frameCount;

        [Restores(AG, "get_SnapTweens")]
        public static bool get_SnapTweens(UIV_AlertGroup self) {
            if (self.m_activeFrame == Time.frameCount) return true;
            if (!self.m_isActive) return true;
            return !self.IsActive();
        }

        // The actor visual's UI attach point when it has one, else the actor position raised to the top of its cell.
        [Restores(AG, "TryGetVisualPosition")]
        public static bool TryGetVisualPosition(UIV_AlertGroup self, out Vector3 a_position) {
            a_position = default;
            if (self.m_attachPosition != null) {
                a_position = self.m_attachPosition.transform.position;
                a_position.y += 0.5f;
                return true;
            }
            if (!PositionModule.Component.Components.TryGet(self.m_id, out PositionModule.Component positionC)) return false;
            a_position = positionC.UnityWorldPosition;
            a_position.x += 0.5f;
            a_position.y += 1f;
            a_position.z += 0.5f;
            return true;
        }

        [Restores(AG, "Setup")]
        public static void Setup(UIV_AlertGroup self, int a_id, UIV_AlertDisplay a_display) {
            self.Display = a_display;
            self.m_id = a_id;
            self.Clear();
            if (!SingletonManager<VisualManager>.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)) return;
            if (!visuals.TryGetVisualForActor(a_id, out var visual)) return;
            self.m_attachPosition = visual.GetComponentInChildren<ActorVisualUIAttachPosition>();
        }

        [Restores(AG, "Clear")]
        public static void Clear(UIV_AlertGroup self) {
            foreach (UIV_AlertItem item in self.m_activeAlertItems) {
                self.m_alertItemPool.Add(item);
                item.IsAlertVisible = false;
                item.m_count.Set(-1);
            }
            self.m_activeAlertItems.Clear();
        }

        // Smallest display distance of the active items; -1 when there are none (or the distance is not positive).
        [Restores(AG, "GetAlertDistance")]
        public static float GetAlertDistance(UIV_AlertGroup self) {
            if (self.m_activeAlertItems.Count == 0) return -1f;
            float min = float.MaxValue;
            foreach (UIV_AlertItem item in self.m_activeAlertItems) {
                float distance = SingletonManager<AlertManager>.Instance.Collection.m_distances.GetDistance(item.Def.DistanceToDisplay);
                if (!(distance > min)) min = distance;
            }
            return 0f >= min ? -1f : min;
        }

        [Restores(AG, "OnAlertRemoved")]
        public static void OnAlertRemoved(UIV_AlertGroup self, IAlertDef a_alertDef) {
            for (int i = self.m_activeAlertItems.Count - 1; i >= 0; i--) {
                UIV_AlertItem item = self.m_activeAlertItems[i];
                if (!item.Def.Equals(a_alertDef)) continue;
                self.m_alertItemPool.Add(item);
                item.IsAlertVisible = false;
                item.m_count.Set(-1);
                self.m_activeAlertItems.RemoveAt(i);
                self.RefreshState();
                return;
            }
        }

        [Restores(AG, "OnAlertStateChange")]
        public static void OnAlertStateChange(UIV_AlertGroup self, IAlertDef a_alertDef, AV_EAlertState a_prevState, AV_EAlertState a_currentState) {
            using (UIV_AlertGroup.s_marker.Auto()) {
                switch (a_currentState) {
                    case AV_EAlertState.None: break;
                    case AV_EAlertState.Hidden: self.TryHideAlert(a_alertDef); break;
                    case AV_EAlertState.Visible: self.TryShowAlert(a_alertDef); break;
                    default: throw new ArgumentOutOfRangeException("a_currentState", a_currentState, null);
                }
                self.RefreshState();
            }
        }

        // Re-indexes the visible items; the group counts as active while at least one item is visible.
        [Restores(AG, "RefreshState")]
        public static void RefreshState(UIV_AlertGroup self) {
            bool wasActive = self.m_isActive;
            self.m_isActive = false;
            int index = 0;
            for (int i = 0; i < self.m_activeAlertItems.Count; i++) {
                UIV_AlertItem item = self.m_activeAlertItems[i];
                if (!item.m_isAlertVisible) continue;
                // inlined SetActive(!wasActive)
                if (!wasActive && !self.m_isActive) self.m_activeFrame = Time.frameCount;
                self.m_isActive = true;
                item.SetIndex(index, self.SnapTweens);
                index++;
            }
            if (self.m_isActive && self.m_inRange) {
                LayoutRebuilder.MarkLayoutForRebuild(self.m_container);
                LayoutRebuilder.ForceRebuildLayoutImmediate(self.m_container);
            }
            // inlined TryDisplay
            if (self.m_isActive && self.m_inRange && self.m_activeAlertItems.Count > 0) self.Activate(true);
            else self.Deactivate(true);
        }

        [Restores(AG, "TryDisplay")]
        public static void TryDisplay(UIV_AlertGroup self) {
            if (self.m_isActive && self.m_inRange && self.m_activeAlertItems.Count > 0) self.Activate(true);
            else self.Deactivate(true);
        }

        [Restores(AG, "TryShowAlert")]
        public static void TryShowAlert(UIV_AlertGroup self, IAlertDef a_def) {
            foreach (UIV_AlertItem existing in self.m_activeAlertItems) {
                if (!existing.Def.Equals(a_def)) continue;
                existing.Refresh(self.m_id);
                existing.IsAlertVisible = true;
                return;
            }
            // inlined UIV_AlertDisplay.GetNewAlertItem(m_container, m_alertItemPool)
            UIV_AlertDisplay display = self.Display;
            RectTransform container = self.m_container;
            List<UIV_AlertItem> pool = self.m_alertItemPool;
            UIV_AlertItem item;
            if (pool.Count <= 0) {
                item = UnityEngine.Object.Instantiate(display.m_alertItemPrefab, container);
                item.OnTakenFromPool();
            } else {
                item = pool[0];
                item.OnTakenFromPool();
                pool.RemoveAt(0);
            }
            self.m_activeAlertItems.Add(item);
            item.SetIndex(self.m_activeAlertItems.Count - 1, self.SnapTweens);
            // inlined UIV_AlertItem.Set(m_id, a_def)
            int id = self.m_id;
            item.Def = a_def;
            item.m_targetId = id;
            item.Refresh(id);
            item.IsAlertVisible = true;
        }

        [Restores(AG, "TryHideAlert")]
        public static void TryHideAlert(UIV_AlertGroup self, IAlertDef a_def) {
            foreach (UIV_AlertItem item in self.m_activeAlertItems) {
                if (!item.Def.Equals(a_def)) continue;
                item.IsAlertVisible = false;
                return;
            }
        }

        [Restores(AG, "SetPosition")]
        public static void SetPosition(UIV_AlertGroup self, Vector3 a_vector3) => self.transform.position = a_vector3;

        [Restores(AG, "SetInRange")]
        public static void SetInRange(UIV_AlertGroup self) => self.m_inRange = true;

        // In range = within the target distance (no limit when it is not positive); a change is applied at most once a second.
        [Restores(AG, "SetCurrentDistance")]
        public static void SetCurrentDistance(UIV_AlertGroup self, float a_dist, float a_targetDistance) {
            bool inRange = !(0f < a_targetDistance) || a_targetDistance >= a_dist;
            if (inRange == self.m_inRange) return;
            float now = Time.realtimeSinceStartup;
            if (self.m_lastRangeChange + 1f > now) return;
            self.m_lastRangeChange = now;
            self.m_inRange = inRange;
            if (inRange) self.Activate(true);
            else self.Deactivate(true);
        }

        [Restores(AG, "SetIsTarget")]
        public static void SetIsTarget(UIV_AlertGroup self, bool a_isTarget) {
            foreach (UIV_AlertItem item in self.m_activeAlertItems) {
                if (a_isTarget) item.Expand();
                else item.Collapse();
            }
        }

        [Restores(AG, "OnActivateAction")]
        public static void OnActivateAction(UIV_AlertGroup self) {
            LayoutRebuilder.MarkLayoutForRebuild(self.m_container);
            LayoutRebuilder.ForceRebuildLayoutImmediate(self.m_container);
            self.RectTransform.DOKill();
            self.Group.DOKill();
            self.RectTransform.localScale = Vector3.one * 0.9f;
            self.RectTransform.DOScale(Vector3.one, 0.5f).SetEase(Ease.OutBack);
            self.Group.DOFade(1f, 0.3f);
            self.OnActivateComplete();
        }

        [Restores(AG, "OnDeactivateAction")]
        public static void OnDeactivateAction(UIV_AlertGroup self) {
            self.RectTransform.DOKill();
            self.Group.DOKill();
            self.RectTransform.DOScale(new Vector3(0.5f, 0.5f, 0.5f), 0.5f);
            self.Group.DOFade(0f, 0.3f);
            self.m_active = AV_UIB.ETransitioningState.False;
        }

        [Restores(AG, "OnReturnToPoolInternal")]
        public static void OnReturnToPoolInternal(UIV_AlertGroup self) {
            self.m_desiredActiveState = AV_UIB.EState.None; // inlined UIVisualBase.OnReturnToPoolInternal
            self.Clear();
            self.m_attachPosition = null;
            self.Group.alpha = 0f;
            self.gameObject.SetActive(false);
        }

        [Restores(AG, "OnTakenFromPoolInternal")]
        public static void OnTakenFromPoolInternal(UIV_AlertGroup self) {
            self.Group.alpha = 1f;
            self.gameObject.SetActive(true);
        }
    }

    // Core.Alerts.DynamicDynamicAlert (ISIL DynamicDynamicAlert.txt): an alert definition made at runtime for one item type
    // ("needs N x item"), created by the dynamic groups for construction sites, recipe inventories and repairs.
    // Fields: 0x10 Source, 0x14 m_applyToRoot, 0x18 m_type, 0x20 m_stringKey, 0x28 m_text, 0x40 m_sprite, 0x48 m_binds.
    public static class RestoredAlertVisualsDynamic {
        const string DD = "Core.Alerts.DynamicDynamicAlert";

        [Restores(DD, ".ctor")]
        public static void Ctor(DynamicDynamicAlert self, DynamicDynamicAlert.ESource a_source, string a_stringKey, ItemActorType a_type,
            bool a_applyToRoot) {
            DynamicDynamicAlert.__f_m_applyToRoot(self) = a_applyToRoot;
            DynamicDynamicAlert.__bf_Source(self) = a_source;
            DynamicDynamicAlert.__f_m_stringKey(self) = a_stringKey;
            DynamicDynamicAlert.__f_m_text(self) = new LocalizedString(a_stringKey);
            DynamicDynamicAlert.__f_m_type(self) = a_type;
            DynamicDynamicAlert.__f_m_sprite(self) = IconModule.GetIcon(a_type);
            AlertBind[] binds = new AlertBind[1];
            DynamicDynamicAlert.__f_m_binds(self) = binds;
            binds[0] = ComponentAlertBind.Create(typeof(StorageModule.Component)); // inlined
        }

        [Restores(DD, "get_Disable")]
        public static bool get_Disable(DynamicDynamicAlert self) => false;

        [Restores(DD, "get_Conditions")]
        public static ConditionSO[] get_Conditions(DynamicDynamicAlert self) => null;

        [Restores(DD, "IsHighPriority")]
        public static bool IsHighPriority(DynamicDynamicAlert self, int a_target) => false;

        [Restores(DD, "Equals")]
        public static bool Equals(DynamicDynamicAlert self, DynamicDynamicAlert.ESource a_source, string a_textKey, bool a_applyToRoot) {
            if (DynamicDynamicAlert.__bf_Source(self) != a_source) return false;
            if (DynamicDynamicAlert.__f_m_stringKey(self) != a_textKey) return false;
            return DynamicDynamicAlert.__f_m_applyToRoot(self) == a_applyToRoot;
        }

        // Items still missing on a construction site; -1 for every other source (or when the site is gone).
        [Restores(DD, "GetQuantity")]
        public static int GetQuantity(DynamicDynamicAlert self, int a_targetId) {
            if (DynamicDynamicAlert.__bf_Source(self) == DynamicDynamicAlert.ESource.Construction
                && ConstructionActorType.Component.Components.TryGet(a_targetId, out ConstructionActorType.Component constructionC))
                return constructionC.GetQuantityRemaining(DynamicDynamicAlert.__f_m_type(self));
            return -1;
        }

        [Restores(DD, "CheckConditions")]
        public static bool CheckConditions(DynamicDynamicAlert self, int a_target) {
            DynamicDynamicAlert.ESource source = DynamicDynamicAlert.__bf_Source(self);
            if (source == DynamicDynamicAlert.ESource.Construction
                && ConstructionActorType.Component.Components.TryGet(a_target, out ConstructionActorType.Component constructionC)) {
                if ((int)constructionC.State > 2) return false;
            } else if (source == DynamicDynamicAlert.ESource.Inventory
                       && InventoryModuleHelper.TryGetRecipeInventoryFromInputStorage(a_target, out InventoryModuleBase<Recipe>.Component inventoryC)) {
                return inventoryC.IsValidInput(DynamicDynamicAlert.__f_m_type(self));
            }
            return self.GetQuantity(a_target) != 0;
        }

        [Restores(DD, "RefreshAlertState")]
        public static AV_EAlertState RefreshAlertState(DynamicDynamicAlert self, int a_target) {
            DynamicDynamicAlert.ESource source = DynamicDynamicAlert.__bf_Source(self);
            if (source == DynamicDynamicAlert.ESource.Construction
                && ConstructionActorType.Component.Components.TryGet(a_target, out ConstructionActorType.Component constructionC)) {
                if ((int)constructionC.State > 2) return AV_EAlertState.Hidden;
            } else if (source == DynamicDynamicAlert.ESource.Inventory
                       && InventoryModuleHelper.TryGetRecipeInventoryFromInputStorage(a_target, out InventoryModuleBase<Recipe>.Component inventoryC)) {
                return inventoryC.IsValidInput(DynamicDynamicAlert.__f_m_type(self)) ? AV_EAlertState.Visible : AV_EAlertState.Hidden;
            }
            return self.GetQuantity(a_target) != 0 ? AV_EAlertState.Visible : AV_EAlertState.Hidden;
        }

        // Icon of the item type; text {0} = item name, or {0} = missing quantity and {1} = item name when a quantity is known.
        [Restores(DD, "SetAlertItem")]
        public static void SetAlertItem(DynamicDynamicAlert self, UIV_AlertItem a_item, int a_targetId) {
            a_item.m_image.SetSprite(DynamicDynamicAlert.__f_m_sprite(self));
            LocalizedString text = new LocalizedString(LocalizedString.__f_m_uid(ref DynamicDynamicAlert.__f_m_text(self)));
            if (self.GetQuantity(a_targetId) <= 0) {
                text.AddParameter("0", DynamicDynamicAlert.__f_m_type(self).m_displayName);
            } else {
                text.AddParameter("0", self.GetQuantity(a_targetId).ToString());
                text.AddParameter("1", DynamicDynamicAlert.__f_m_type(self).m_displayName);
            }
            // inlined LocalizedTextComponent.Set(text, ELocalPlayerId.None)
            a_item.m_text.Set(text, ELocalPlayerId.None);
        }
    }
}
