using System;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Managers.Common;
using Core.Sim.Systems;
using UnityEngine;
using Unity.Profiling;

namespace GGT.Recovery.States
{
    public static class RestoredToolSimulationCodex
    {
        private const string Type = "Core.Sim.Systems.ToolSystem";

        [Restores(Type, ".ctor")]
        public static void Create(ToolSystem self)
        {
            SimSystem.__bf_Id(self) = "Tool System";
            self.ProfileMarker = new ProfilerMarker("Tool System System");
        }

        [Restores(Type, "TickInternal")]
        public static void TickInternal(ToolSystem self)
        {
            ToolModule.Components.GetActors(self.Data.ActorCache);
            foreach (int id in self.Data.ActorCache) self.TickActor(id);
            self.Data.ActorCache.Clear();
        }

        [Restores(Type, "TickActor")]
        public static void TickActor(ToolSystem self, int actorId)
        {
            ToolModule.Components.TryGet(actorId, out var tool);
            if (tool.Source == null) throw new NullReferenceException();
            if (tool.State == ToolModule.ToolState.INTERACTING)
            {
                float dt = Mathf.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).LastDeltaMinutes);
                if (tool.UseBattery(dt)) ToolModule.Components.Commit(tool, true);
                int interactee = 0;
                if (tool.State == ToolModule.ToolState.INTERACTING &&
                    LogicComponent.Components.TryGetInChildren(tool.InteractorId, out var logic, out _))
                    interactee = logic.OwnerId;
                if (tool.InteracteeId != interactee)
                {
                    tool.InteracteeId = interactee;
                    tool.Commit(true);
                }
                if (!(tool.BatteryProgress > 0f) && tool.InteractorId > 0)
                    ToolInteractorModule.Components.Get(tool.InteractorId).EndInteract();
            }
            else if (tool.State == ToolModule.ToolState.DOCKED)
            {
                float dt = Mathf.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).LastDeltaMinutes);
                if (tool.ChargeBattery(dt)) ToolModule.Components.Commit(tool, true);
            }
        }
    }
}
