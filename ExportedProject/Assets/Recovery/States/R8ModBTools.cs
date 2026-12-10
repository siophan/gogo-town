using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.GameData;
using Core.GameData.Data;
using Core.Managers;
using Core.Serialization;
using Core.Sim.Systems;
using Core.ToolActions;

namespace GGT.Recovery.States
{
    // Native: ToolModule.txt, ToolModule_NestedType_Component.txt, ToolStationModule_NestedType_Component.txt,
    // ToolInteractionModule_NestedType_Component.txt.
    public static class R8ModBTools
    {
        const string TM = "Core.Actors.Modules.ToolModule";
        const string TC = "Core.Actors.Modules.ToolModule/Component";
        const string SC = "Core.Actors.Modules.ToolStationModule/Component";
        const string IC = "Core.Actors.Modules.ToolInteractionModule/Component";

        // ================================================================ ToolModule

        // A tool spawned as the child of a tool station docks itself there (station.Dock and tool.SetDockedState inlined).
        [Restores(TM, "PostInitChildrenInternal")]
        public static void PostInitChildrenInternal(ToolModule self, Actor a_actor)
        {
            int parentId = Actor.__f_m_parentId(a_actor);
            if (parentId <= 0) return;
            if (!ToolStationModule.Component.Components.TryGet(parentId, out ToolStationModule.Component station)) return;
            int toolId = Actor.__f_m_id(a_actor);
            if (toolId > 0)
            {
                station.ToolId = toolId;
                if (ToolStationModule.__f_m_lockTool(station.Source)) station.LockedToolId = toolId;
            }
            ToolStationModule.Component.Components.Commit(station, true);

            ToolModule.Component tool = ToolModule.Component.Components.Get(Actor.__f_m_id(a_actor));
            tool.State = ToolModule.ToolState.DOCKED;
            tool.ToolStationId = station.ActorId;
            tool.LastToolStationId = station.ActorId;
            tool.InteractorId = 0;
            tool.SetDockedVisual();
            ToolModule.Component.Components.Commit(tool, true);
        }

        // ================================================================ ToolModule.Component

        [Restores(TC, "SerializeChild")]
        public static void Tool_SerializeChild(ref ToolModule.Component self, Serializer a_serializer)
        {
            a_serializer.AddInt(14, ref self.ToolStationId, -1);
            a_serializer.AddInt(14, ref self.LastToolStationId, -1);
            a_serializer.AddInt(14, ref self.InteractorId, -1);
            a_serializer.AddFloat(14, ref self.BatteryProgress, 0f);
            a_serializer.AddEnum(14, ref self.State, ToolModule.ToolState.NONE);
            if (a_serializer.IsNetworking) a_serializer.AddInt(14, ref self.InteracteeId, 0);
        }

        // Drains the battery (UpdateBatteryState inlined). Infinite batteries (module or game var) always succeed.
        [Restores(TC, "UseBattery")]
        public static bool Tool_UseBattery(ref ToolModule.Component self, float a_dt)
        {
            if (self.Source.InfiniteBattery) return true;
            if (SingletonManager<GameDataManager>.Instance.TryGetData<GameData_GameVars>(out GameData_GameVars vars)
                && GameData_GameVars.__f_m_infiniteBattery(vars)) return true;
            if (!(self.BatteryProgress > 0f)) return false;
            if (self.Source.BatteryUseDuration > 0f) self.BatteryProgress -= a_dt / self.Source.BatteryUseDuration;
            if (!(self.BatteryProgress > 0f)) self.BatteryProgress = 0f;
            Tool_UpdateBatteryState(ref self);
            return true;
        }

        [Restores(TC, "UpdateBatteryState")]
        public static void Tool_UpdateBatteryState(ref ToolModule.Component self)
        {
            if (0f >= self.BatteryProgress) self.BatteryState = ToolModule.BatteryState.EMPTY;
            else if (0.4f > self.BatteryProgress) self.BatteryState = ToolModule.BatteryState.LOW;
            else self.BatteryState = 0.95f > self.BatteryProgress ? ToolModule.BatteryState.MID : ToolModule.BatteryState.FULL;
        }

        // Native tests BatteryUseDuration > 0 but divides by BatteryChargeDuration (kept as is).
        [Restores(TC, "ChargeBattery")]
        public static bool Tool_ChargeBattery(ref ToolModule.Component self, float a_dt)
        {
            if (!(1f > self.BatteryProgress)) return false;
            if (self.Source.BatteryUseDuration > 0f)
                self.BatteryProgress = a_dt / self.Source.BatteryChargeDuration + self.BatteryProgress;
            if (self.BatteryProgress > 1f) self.BatteryProgress = 1f;
            Tool_UpdateBatteryState(ref self);
            return true;
        }

        [Restores(TC, "GetValue")]
        public static T Tool_GetValue<T>(ref ToolModule.Component self, string a_command, T a_default) => a_default;

        // ================================================================ ToolStationModule.Component

        [Restores(SC, "SerializeChild")]
        public static void Station_SerializeChild(ref ToolStationModule.Component self, Serializer a_serializer)
        {
            a_serializer.AddInt(14, ref self.ToolId, -1);
            a_serializer.AddInt(14, ref self.LockedToolId, -1);
        }

        // Deleting a station deletes its docked tool, or else the last tool that docked here.
        [Restores(SC, "OnDeleted")]
        public static void Station_OnDeleted(ref ToolStationModule.Component self)
        {
            int toolId = 0;
            if (self.ToolId > 0)
            {
                self.DeleteTool(self.ToolId);
                return;
            }
            if (ToolUtils.TryFindLastDockedTool(self.ActorId, out toolId, false)) self.DeleteTool(toolId);
        }

        // The first interactor holding the tool stops what it does and drops it, then the tool is destroyed.
        [Restores(SC, "DeleteTool")]
        public static void Station_DeleteTool(ref ToolStationModule.Component self, int a_toolId)
        {
            foreach (int interactorId in ToolInteractorModule.Component.Components.Actors.Keys)
            {
                if (!ToolInteractorModule.Component.Components.TryGet(interactorId, out ToolInteractorModule.Component interactor)) continue;
                if (interactor.ToolActorId != a_toolId) continue;

                if (ScheduleModule.Component.Components.TryGet(interactorId, out ScheduleModule.Component schedule))
                {
                    schedule.Disabled = false;
                    if (schedule.ActiveLogicId > 0 && LogicSystem.CanCancelLogic(schedule.ActiveLogicId))
                    {
                        LogicSystem.Terminate(schedule.ActiveLogicId, true);
                        schedule.ActiveLogicId = -1;
                    }
                    MoveableModule.Component move = MoveableModule.Component.Components.Get(interactorId);
                    move.ClearMovement();
                    MoveableModule.Component.Components.Commit(move, true);
                    ScheduleModule.Component.Components.Commit(schedule, true);
                }
                ToolInteractorModule.Component.DropTool(interactorId, true);
                LogicSystem.TerminateAll(interactorId, true, true);
                LogicSystem.TerminateAll(a_toolId, true, true);
                if (ActorEventModule.Component.Components.TryGet(interactorId, out ActorEventModule.Component events))
                {
                    events.ClearAll(interactorId, false, false);
                    events.Commit(true);
                }
                break;
            }
            if (LimboComponent.Components.Has(a_toolId)) PersonalItemModule.OnDestroyTool(a_toolId);
            SingletonManager<ActorManager>.Instance.DestroyActorDeferred(a_toolId);
        }

        [Restores(SC, "GetValue")]
        public static T Station_GetValue<T>(ref ToolStationModule.Component self, string a_command, T a_default) => a_default;

        // ================================================================ ToolInteractionModule.Component

        [Restores(IC, "SerializeChild")]
        public static void Interaction_SerializeChild(ref ToolInteractionModule.Component self, Serializer a_serializer) =>
            a_serializer.AddFloat(14, ref self.Progress, 0f);

        [Restores(IC, "CanInteract")]
        public static bool Interaction_CanInteract(ref ToolInteractionModule.Component self, ToolAction tool,
            out ToolInteractionModule.InteractionInfo interactionOut)
        {
            if (1f > self.Progress)
            {
                foreach (ToolInteractionModule.InteractionInfo info in self.Source.Interactions)
                {
                    if (info.Tool == tool)
                    {
                        interactionOut = info;
                        return true;
                    }
                }
            }
            interactionOut = default;
            return false;
        }

        [Restores(IC, "GetValue")]
        public static T Interaction_GetValue<T>(ref ToolInteractionModule.Component self, string a_command, T a_default) => a_default;
    }
}
