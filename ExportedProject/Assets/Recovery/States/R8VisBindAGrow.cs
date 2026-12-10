using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Visuals.Types.Components;
using UnityEngine;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.States {
    // Pass 8 (visbindA): crop binds (dead / harvest visuals) driven by the GrowModule component of the parent plot.
    public static class R8VisBindAGrow {
        const string TD = "Core.Visuals.Types.Components.GrowDeadBind";
        const string TH = "Core.Visuals.Types.Components.GrowHarvestBind";

        // =====================================================================================
        // GrowDeadBind
        // =====================================================================================
        [Restores(TD, ".ctor")]
        public static void Dead_Ctor(GrowDeadBind self) => self.m_subscribedId = -1;

        [Restores(TD, "OnEnable")]
        public static void Dead_OnEnable(GrowDeadBind self) {
            if (self.m_subscribedId != -1) self.Refresh();
        }

        [Restores(TD, "OnSetBindsInternal")]
        public static void Dead_OnSetBindsInternal(GrowDeadBind self, bool a_isFreshlyCreated) {
            if (!GrowModule.Component.Components.TryGetInParents(self.m_actorId, out GrowModule.Component _, out int owner)) return;
            self.m_subscribedId = owner;
            ComponentManager.Instance.Events.AddEventListener<GrowModule.Component>(self.m_subscribedId, new EventDelegate(self.OnGrowthChanged));
            self.Refresh();
        }

        [Restores(TD, "OnClearBindsInternal")]
        public static void Dead_OnClearBindsInternal(GrowDeadBind self) {
            if (self.m_subscribedId == -1) return;
            ComponentManager.Instance.Events.RemoveEventListener<GrowModule.Component>(self.m_subscribedId, new EventDelegate(self.OnGrowthChanged));
            self.m_subscribedId = -1;
        }

        [Restores(TD, "OnGrowthChanged")]
        public static void Dead_OnGrowthChanged(GrowDeadBind self, int a_actorId) => self.Refresh();

        [Restores(TD, "Refresh")]
        public static void Dead_Refresh(GrowDeadBind self) {
            if (!self.isActiveAndEnabled) return;
            GrowModule.Component growC = GrowModule.Component.Components.Get(self.m_subscribedId);
            // Inlined SetVisibility(State != Dead).
            bool alive = growC.State != GrowModule.Component.EState.Dead;
            if (self.m_alive != null) self.m_alive.SetActive(alive);
            if (self.m_dead != null) self.m_dead.SetActive(!alive);
        }

        [Restores(TD, "SetVisibility")]
        public static void Dead_SetVisibility(GrowDeadBind self, bool a_visible) {
            if (self.m_alive != null) self.m_alive.SetActive(a_visible);
            if (self.m_dead != null) self.m_dead.SetActive(!a_visible);
        }

        // =====================================================================================
        // GrowHarvestBind
        // =====================================================================================
        [Restores(TH, ".ctor")]
        public static void Harvest_Ctor(GrowHarvestBind self) => self.m_subscribedId = -1;

        [Restores("Core.Visuals.Types.Components.GrowHarvestBind/HarvestIndexGroup", ".ctor")]
        public static void HarvestGroup_Ctor(GrowHarvestBind.HarvestIndexGroup self) { }

        [Restores("Core.Visuals.Types.Components.GrowPhaseBind", ".ctor")]
        public static void Phase_Ctor(GrowPhaseBind self) { }

        [Restores(TH, "OnEnable")]
        public static void Harvest_OnEnable(GrowHarvestBind self) {
            if (self.m_subscribedId != -1) self.Refresh();
        }

        [Restores(TH, "OnSetBindsInternal")]
        public static void Harvest_OnSetBindsInternal(GrowHarvestBind self, bool a_isFreshlyCreated) {
            if (!GrowModule.Component.Components.TryGetInParents(self.m_actorId, out GrowModule.Component _, out int owner)) return;
            self.m_subscribedId = owner;
            ComponentManager.Instance.Events.AddEventListener<GrowModule.Component>(self.m_subscribedId, new EventDelegate(self.OnGrowthChanged));
            self.Refresh();
        }

        [Restores(TH, "OnClearBindsInternal")]
        public static void Harvest_OnClearBindsInternal(GrowHarvestBind self) {
            if (self.m_subscribedId == -1) return;
            ComponentManager.Instance.Events.RemoveEventListener<GrowModule.Component>(self.m_subscribedId, new EventDelegate(self.OnGrowthChanged));
            self.m_subscribedId = -1;
        }

        [Restores(TH, "OnGrowthChanged")]
        public static void Harvest_OnGrowthChanged(GrowHarvestBind self, int a_actorId) => self.Refresh();

        // MapToSpawnIndex: group i shows ripe once i >= NumHarvested; HasHarvestable: every group shows ripe while
        // NumSpawned - NumHarvested > 0.
        [Restores(TH, "Refresh")]
        public static void Harvest_Refresh(GrowHarvestBind self) {
            if (!self.isActiveAndEnabled) return;
            GrowModule.Component growC = GrowModule.Component.Components.Get(self.m_subscribedId);
            if (self.m_visMode == GrowHarvestBind.HarvestVisMode.MapToSpawnIndex) {
                for (int i = 0; i < self.m_harvestGroups.Length; i++) {
                    bool ripe = i >= growC.NumHarvested;
                    if (self.m_harvestGroups[i].m_ripe != null) self.m_harvestGroups[i].m_ripe.SetActive(ripe);
                    if (self.m_harvestGroups[i].m_harvested != null) self.m_harvestGroups[i].m_harvested.SetActive(!ripe);
                }
            } else if (self.m_visMode == GrowHarvestBind.HarvestVisMode.HasHarvestable) {
                int remaining = growC.NumSpawned - growC.NumHarvested;
                foreach (GrowHarvestBind.HarvestIndexGroup group in self.m_harvestGroups) {
                    if (group.m_ripe != null) group.m_ripe.SetActive(remaining > 0);
                    if (group.m_harvested != null) group.m_harvested.SetActive(remaining <= 0);
                }
            }
        }
    }
}
