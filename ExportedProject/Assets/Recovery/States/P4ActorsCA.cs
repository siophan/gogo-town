using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Events;
using Core.Actors.InputActions;
using Core.Actors.Makers;
using Core.Actors.Modules;
using Core.Actors.Schedules;
using Core.Actors.Vehicles;
using Core.Actors.Wander;
using Core.Actors.Components;
using Core.GameEvents;
using Core.GameLogic;
using Core.Managers;
using Core.Managers.Common;
using Core.Serialization;
using Core.Visuals.Types.Components;
using UnityEngine;
using UnityEngine.AddressableAssets;
using InputData = Core.Player.PlayerInputSubManager.Data;
using DockC = Core.Actors.Modules.VehicleDockModule.Component;
using DriverC = Core.Actors.Modules.VehicleDriverModule.Component;

namespace GGT.Recovery.States {
    // Pass par4, area actorsC: constructors / small leaves of the Core.Actors.<Sub> namespaces, the three vehicle dock
    // logic elements and VisualActorBind_VehicleDock. Translated from native code (ISIL).
    public static class P4ActorsCA {
        const string INST = "Core.Actors.InputActions.PlayerInputAction/Instance`1";
        const string VDB = "Core.Actors.Vehicles.VisualActorBind_VehicleDock";

        // =====================================================================================
        // Constructors (field initialisers)
        // =====================================================================================

        // Native inlines StatType..ctor: Cap = 100, Tick = 1, MaxApplyPercent = 1, DefaultWeight = 1.
        [Restores("Core.Actors.Schedules.ScheduleGoal", ".ctor")]
        public static void ScheduleGoal_Ctor(ScheduleGoal self) {
            self.Cap = 100;
            self.Tick = 1;
            self.MaxApplyPercent = 1f;
            self.DefaultWeight = 1f;
        }

        [Restores("Core.Actors.Schedules.ScheduleGoalGroup", ".ctor")]
        public static void ScheduleGoalGroup_Ctor(ScheduleGoalGroup self) {
            self.Cap = 100;
            self.Tick = 1;
            self.MaxApplyPercent = 1f;
            self.DefaultWeight = 1f;
        }

        [Restores("Core.Actors.Events.ActorEvent_BasicTimedSO", ".ctor")]
        public static void ActorEvent_BasicTimedSO_Ctor(ActorEvent_BasicTimedSO self) {
            self.m_lifeSpan = 1f;
            self.m_manualSpeedMod = 1f;
            self.m_transitionOut = true;
        }

        [Restores("Core.Actors.Events.ActorEvent_LoopingSO", ".ctor")]
        public static void ActorEvent_LoopingSO_Ctor(ActorEvent_LoopingSO self) {
            self.m_speed = 1f;
        }

        [Restores("Core.Actors.Dockable.DockGizmos", ".ctor")]
        public static void DockGizmos_Ctor(DockGizmos self) {
            self.m_actors = new List<int>();
        }

        [Restores(VDB, ".ctor")]
        public static void VehicleDockBind_Ctor(VisualActorBind_VehicleDock self) {
            self.m_eventId = -1;
        }

        // =====================================================================================
        // Small leaves
        // =====================================================================================

        [Restores("Core.Actors.Dockable.DockableStorage", "Sort")]
        public static void DockableStorage_Sort(DockableStorage self, int a_storageId) { }

        [Restores("Core.Actors.Dockable.DockableActorType", "get_CanBoot")]
        public static bool DockableActorType_get_CanBoot(DockableActorType self) => false;

        [Restores("Core.Actors.Dockable.DockableActorType", "get_Pivot")]
        public static Vector2 DockableActorType_get_Pivot(DockableActorType self) => Vector2.zero;

        [Restores("Core.Actors.Makers.MakerModule/Component", "SerializeChild")]
        public static void MakerComponent_SerializeChild(ref MakerModule.Component self, Serializer a_serializer) { }

        [Restores("Core.Actors.Wander.WanderModule/Component", "SetDefaultValues")]
        public static void WanderComponent_SetDefaultValues(ref WanderModule.Component self) { }

        [Restores("Core.Actors.Wander.WanderModule/Component/WanderTarget", "SetDefaultValues")]
        public static void WanderTarget_SetDefaultValues(ref WanderModule.Component.WanderTarget self) { }

        [Restores(INST, "Init")]
        public static void Instance_Init<T>(PlayerInputAction.Instance<T> self, InputData a_data) where T : PlayerInputAction { }

        [Restores(INST, "OnLateUpdate")]
        public static void Instance_OnLateUpdate<T>(PlayerInputAction.Instance<T> self, InputData a_data, float a_dt) where T : PlayerInputAction { }

        // =====================================================================================
        // Vehicle dock logic elements
        // =====================================================================================

        // The owner is a dock that currently holds a vehicle.
        [Restores("Core.Actors.Vehicles.LogicElement_SummonVehicle", "CanExecute")]
        public static bool SummonVehicle_CanExecute<T>(LogicElement_SummonVehicle self, T a_owner) where T : ILogicOwner {
            if (DockC.Components.TryGet(a_owner.Owner, out DockC dock)) return dock.DockedActorId > 0;
            return false;
        }

        // A docked vehicle that is still in limbo raises IS_IN_USE and fails; otherwise the vehicle is summoned.
        [Restores("Core.Actors.Vehicles.LogicElement_SummonVehicle", "Execute")]
        public static bool SummonVehicle_Execute<T>(LogicElement_SummonVehicle self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (DockC.Components.TryGet(a_owner.Owner, out DockC dock) && LimboComponent.Components.Has(dock.DockedActorId)) {
                SingletonManager<GameEventManager>.Instance.Trigger(EGenericEventTypes.IS_IN_USE, a_owner.Agent, a_owner.Owner);
                a_success = false;
                return true;
            }
            VehicleDockUtils.SummonDockedVehicle(a_owner.Owner, a_owner.Agent);
            a_success = true;
            return true;
        }

        // The agent is driving a vehicle that may be docked at the owner.
        [Restores("Core.Actors.Vehicles.LogicElement_SetVehicleDock", "CanExecute")]
        public static bool SetVehicleDock_CanExecute<T>(LogicElement_SetVehicleDock self, T a_owner) where T : ILogicOwner {
            if (DriverC.Components.TryGet(a_owner.Agent, out DriverC driver) && DriverC.__f_m_isDriving(ref driver)
                && VehicleDockUtils.CanDockVehicle(driver.ActorId, a_owner.Owner, driver.VehicleActorId)) return true;
            return false;
        }

        [Restores("Core.Actors.Vehicles.LogicElement_SetVehicleDock", "Execute")]
        public static bool SetVehicleDock_Execute<T>(LogicElement_SetVehicleDock self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (DriverC.Components.TryGet(a_owner.Agent, out DriverC driver))
                VehicleDockUtils.DockVehicle(a_owner.Agent, a_owner.Owner, driver.VehicleActorId);
            a_success = true;
            return true;
        }

        [Restores("Core.Actors.Vehicles.LogicElement_ClearVehicleDock", "CanExecute")]
        public static bool ClearVehicleDock_CanExecute<T>(LogicElement_ClearVehicleDock self, T a_owner) where T : ILogicOwner {
            if (DockC.Components.TryGet(a_owner.Owner, out DockC dock)) return dock.DockedActorId > 0;
            return false;
        }

        [Restores("Core.Actors.Vehicles.LogicElement_ClearVehicleDock", "Execute")]
        public static bool ClearVehicleDock_Execute<T>(LogicElement_ClearVehicleDock self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            VehicleDockUtils.ClearDockedVehicle(a_owner.Owner);
            a_success = true;
            return true;
        }

        // =====================================================================================
        // VisualActorBind_VehicleDock: shows the icon of the vehicle docked at the bound actor
        // =====================================================================================

        // m_eventId holds the id of the actor that carries the VehicleDockModule component (AddListener returns it).
        [Restores(VDB, "OnSetBindsInternal")]
        public static void VehicleDockBind_OnSetBindsInternal(VisualActorBind_VehicleDock self, bool a_isFreshlyCreated) {
            self.m_eventId = self.AddListener<DockC>(new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnDockUpdated));
            self.Refresh();
        }

        [Restores(VDB, "EVENT_OnDockUpdated")]
        public static void VehicleDockBind_EVENT_OnDockUpdated(VisualActorBind_VehicleDock self, int a_actorid) => self.Refresh();

        // Native inlines ActorVisualBind.RemoveListener<VehicleDockModule.Component> (written out here).
        [Restores(VDB, "OnClearBindsInternal")]
        public static void VehicleDockBind_OnClearBindsInternal(VisualActorBind_VehicleDock self) {
            if (self.m_eventId <= 0) return;
            int actorId = self.m_eventId;
            var callback = new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnDockUpdated);
            ComponentManager.Instance.Events.RemoveEventListener<DockC>(actorId, callback);
            self.m_eventId = -1;
        }

        [Restores(VDB, "Refresh")]
        public static void VehicleDockBind_Refresh(VisualActorBind_VehicleDock self) {
            if (DockC.Components.TryGet(self.m_eventId, out DockC dock) && dock.DockedActorId > 0
                && SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(dock.DockedActorId, out Actor actor)) {
                AssetReferenceSprite icon = IconModule.GetIcon(Actor.__f_m_actorType(actor));
                // Native inlines Load(icon).
                IconDisplay[] displays = self.m_iconDisplays;
                for (int i = 0; i < displays.Length; i++) {
                    IconDisplay display = displays[i];
                    display.SetToEmpty();
                    display.CachedSprite.Load(icon);
                }
                return;
            }
            self.SetToEmpty();
        }

        [Restores(VDB, "Load")]
        public static void VehicleDockBind_Load(VisualActorBind_VehicleDock self, AssetReferenceSprite a_icon) {
            IconDisplay[] displays = self.m_iconDisplays;
            for (int i = 0; i < displays.Length; i++) {
                IconDisplay display = displays[i];
                display.SetToEmpty();
                display.CachedSprite.Load(a_icon);
            }
        }

        // Native inlines IconDisplay.SetToEmpty for every display (written out here).
        [Restores(VDB, "SetToEmpty")]
        public static void VehicleDockBind_SetToEmpty(VisualActorBind_VehicleDock self) {
            IconDisplay[] displays = self.m_iconDisplays;
            for (int i = 0; i < displays.Length; i++) {
                IconDisplay display = displays[i];
                display.CachedSprite.ReleaseBound(false);
                display.IconMatInstance.SetTexture(IconDisplay.s_svIconTexture, display.m_emptyTexture);
            }
        }
    }
}
