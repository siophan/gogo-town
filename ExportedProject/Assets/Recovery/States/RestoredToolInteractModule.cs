using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.GridEmit;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.GameLogic;
using Core.Managers;
using Core.Serialization;
using Core.Sim.Systems;
using Core.ToolActions;

namespace GGT.Recovery.States {
    // ToolInteractorModule + ToolInteractorModule.Component: the actor side of carrying / using / docking a tool.
    // Translated from objdump of GameAssembly.dll (0x180e1f260 .. 0x180e217b0).
    public static class RestoredToolInteractModule {
        const string M = "Core.Actors.Modules.ToolInteractorModule";
        const string C = "Core.Actors.Modules.ToolInteractorModule/Component";

        // ---------------- ToolInteractorModule ----------------

        [Restores(M, "HasToolPermission")]
        public static bool Module_HasToolPermission(ToolInteractorModule self, ToolActorType a_type) {
            if (self.ToolPermissions == null) return false;
            return self.ToolPermissions.Contains(a_type);
        }

        // ---------------- ToolInteractorModule.Component ----------------

        // 0x180e1f260.
        [Restores(C, "SerializeChild")]
        public static void SerializeChild(ref ToolInteractorModule.Component self, Serializer a_serializer) =>
            a_serializer.AddInt(14, ref self.ToolActorId, -1);

        // 0x180e1f2a0. Returns the tool id when the interaction starts, -1 when it ends, 0 otherwise.
        [Restores(C, "OnUseTool")]
        public static int OnUseTool(ref ToolInteractorModule.Component self, bool a_isHoldingInteract) {
            int result = 0;
            if (self.ToolActorId > 0) {
                ToolModule.Component tool = ToolModule.Components.Get(self.ToolActorId);
                bool hasBattery = tool.BatteryProgress > 0f;
                bool begin = false;
                if (tool.State == ToolModule.ToolState.HELD) begin = hasBattery & a_isHoldingInteract;
                if (begin) {
                    result = self.ToolActorId;
                    self.BeginInteract();
                    return result;
                }
                if (tool.State == ToolModule.ToolState.INTERACTING) {
                    if (!a_isHoldingInteract || !hasBattery) {
                        result = -1;
                        self.EndInteract();
                    }
                }
            }
            return result;
        }

        // 0x180e1f410.
        [Restores(C, "AddToolPermission")]
        public static void AddToolPermission(ref ToolInteractorModule.Component self, ToolActorType a_tool) {
            if (self.ToolPermissions == null) self.ToolPermissions = new List<ToolActorType>();
            self.ToolPermissions.Add(a_tool);
        }

        // 0x180e1f510.
        [Restores(C, "RemoveToolPermission")]
        public static void RemoveToolPermission(ref ToolInteractorModule.Component self, ToolActorType a_tool) {
            if (self.ToolPermissions != null) self.ToolPermissions.Remove(a_tool);
        }

        // 0x180e1f570. Source.HasToolPermission is inlined (a null Source NREs natively too).
        [Restores(C, "HasToolPermission")]
        public static bool HasToolPermission(ref ToolInteractorModule.Component self, ToolActorType a_tool) {
            ToolInteractorModule source = self.Source;
            if (source.ToolPermissions != null && source.ToolPermissions.Contains(a_tool)) return true;
            if (self.ToolPermissions == null) return false;
            return self.ToolPermissions.Contains(a_tool);
        }

        // 0x180e1f640. Parents the tool to the interactor, frees the station it was docked at, marks the tool
        // as held and runs the tool's OnHeldLogic. The caller commits the interactor component.
        [Restores(C, "PickUpTool")]
        public static void PickUpTool(ref ToolInteractorModule.Component self, int a_toolActorId) {
            self.ToolActorId = a_toolActorId;
            Actor.AddChild(self.ActorId, self.ToolActorId, true, false, false);
            ToolModule.Component tool = ToolModule.Component.Components.Get(a_toolActorId);
            int stationId = tool.ToolStationId;
            if (stationId > 0) {
                ToolStationModule.Component station = ToolStationModule.Components.Get(stationId);
                station.ToolId = 0; // ToolStationModule.Component.PickUp inlined
                ToolStationModule.Components.Commit(station, true);
            }
            tool.PickUp(self.ActorId);
            ToolModule.Component.Components.Commit(tool, true);
            self.ExecuteLogic(tool.Source.Tool.OnHeldLogic);
        }

        // 0x180e1f960.
        [Restores(C, "DockTool", IsStatic = true)]
        public static void DockTool_Static(int a_interactorId, int a_toolStationId) {
            ToolInteractorModule.Component interactor = default;
            ToolModule.Component tool = default;
            if (!ToolInteractorModule.Component.Components.TryGet(a_interactorId, out interactor)) return;
            if (interactor.ToolActorId <= 0) return;
            if (!ToolModule.Components.TryGet(interactor.ToolActorId, out tool)) return;
            if (ToolModule.__f_m_UsesFluxOnDock(tool.Source)) FluxOp_ItemLaunch.From(interactor.ToolActorId, true);
            interactor.DockTool(a_toolStationId);
            interactor.Commit(true);
        }

        // 0x180e1fb30.
        [Restores(C, "DropTool", IsStatic = true)]
        public static void DropTool_Static(int a_interactorId, bool a_applyFlux) {
            ToolInteractorModule.Component interactor = default;
            ToolModule.Component tool = default;
            if (!ToolInteractorModule.Component.Components.TryGet(a_interactorId, out interactor)) return;
            if (interactor.ToolActorId <= 0) return;
            if (!ToolModule.Components.TryGet(interactor.ToolActorId, out tool)) return;
            if (a_applyFlux && ToolModule.__f_m_UsesFluxOnDrop(tool.Source)) FluxOp_ItemLaunch.From(interactor.ToolActorId, true);
            interactor.DropTool();
            interactor.Commit(true);
        }

        // 0x180e1fd00. Source guid 0, owner and agent are both this actor.
        [Restores(C, "ExecuteLogic")]
        public static void ExecuteLogic(ref ToolInteractorModule.Component self, VariableGroupSO logic) {
            if (!logic) return;
            int actorId = self.ActorId;
            LogicSystem.Execute(0, actorId, actorId, logic.VariableGroup);
        }

        // 0x180e1fe40.
        [Restores(C, "PopToolMap")]
        public static void PopToolMap(ref ToolInteractorModule.Component self, ActionMap a_map) {
            ActionMapModule.Component actionMap = default;
            if (!a_map) return;
            if (!ActionMapModule.Components.TryGet(self.ActorId, out actionMap)) return;
            actionMap.PopMap(a_map);
            actionMap.Commit(true);
        }

        // Inlined in DockTool / DropTool: ActorManager.m_actors.TryGetValue + ActorType.HasModule<ActionMapProviderModule>.
        static ActionMap GetToolActionMap(int a_toolActorId) {
            ActionMap map = null;
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_toolActorId, out Actor actor)) {
                ActionMapProviderModule provider = Actor.__f_m_actorType(actor).GetModule<ActionMapProviderModule>();
                if (provider != null) map = provider.ActionMap;
            }
            return map;
        }

        // 0x180e20010. Commits itself (the static wrapper commits once more).
        [Restores(C, "DockTool", IsStatic = false)]
        public static void DockTool(ref ToolInteractorModule.Component self, int stationId) {
            if (self.ToolActorId <= 0) return;
            ToolModule toolModule = ToolStationModule.Component.DockTool(stationId, self.ToolActorId);
            ActionMap map = GetToolActionMap(self.ToolActorId);
            self.ToolActorId = 0;
            self.ExecuteLogic(toolModule.Tool.OnDockLogic);
            self.Commit(true);
            self.PopToolMap(map);
        }

        // 0x180e20250. A tool whose last station still has it locked goes back to that station; otherwise it
        // is detached and left on the ground at the interactor's feet.
        [Restores(C, "DropTool", IsStatic = false)]
        public static bool DropTool(ref ToolInteractorModule.Component self) {
            ToolModule.Component tool = default;
            ToolStationModule.Component station = default;
            if (self.ToolActorId <= 0) return false;
            ActionMap map = GetToolActionMap(self.ToolActorId);
            if (ToolModule.Components.TryGet(self.ToolActorId, out tool)) {
                if (tool.LastToolStationId > 0
                    && ToolStationModule.Components.TryGet(tool.LastToolStationId, out station)
                    && station.LockedToolId == self.ToolActorId) {
                    self.DockTool(tool.LastToolStationId); // inlined natively
                    return true;
                }
                Actor.DetachChild(self.ToolActorId, false, false);
                PositionModule.Component position = PositionModule.Components.Get(self.ToolActorId);
                position.ResampleY(false);
                PositionModule.Components.Commit(position, true);
                tool.InteractorId = 0;
                tool.State = ToolModule.ToolState.NONE;
                ToolModule.Components.Commit(tool, true);
                self.ToolActorId = 0;
                self.ExecuteLogic(tool.Source.Tool.OnDropLogic);
            }
            self.ToolActorId = 0;
            self.Commit(true);
            self.PopToolMap(map);
            return true;
        }

        // 0x180e20950. ToolModule.Component.BeginInteract is inlined (State = INTERACTING while the battery lasts).
        [Restores(C, "BeginInteract")]
        public static void BeginInteract(ref ToolInteractorModule.Component self) {
            ToolModule.Component tool = ToolModule.Component.Components.Get(self.ToolActorId);
            if (tool.BatteryProgress > 0f) tool.State = ToolModule.ToolState.INTERACTING;
            ToolModule.Component.Components.Commit(tool, true);
            ActionMapModule.Component actionMap = ActionMapModule.Component.Components.Get(self.ActorId);
            actionMap.Activated = true;
            ActionMapModule.Component.Components.Commit(actionMap, true);
            self.ExecuteLogic(tool.Source.Tool.OnUseLogic);
            self.BeginEmit(tool);
        }

        // 0x180e20db0.
        [Restores(C, "BeginEmit")]
        public static void BeginEmit(ref ToolInteractorModule.Component self, ToolModule.Component a_toolComp) {
            GridEmitModuleProvider.Component emit = default;
            if (a_toolComp.Source.Tool.EmitOnActive == null) return;
            if (!GridEmitModuleProvider.Components.TryGet(self.ToolActorId, out emit)) return;
            GridEmissionSO[] emissions = a_toolComp.Source.Tool.EmitOnActive;
            for (int i = 0; i < emissions.Length; i++) {
                GridEmissionSO emission = emissions[i];
                if (emission) emit.AddEmission(emission, false);
            }
            GridEmitModuleProvider.Component.Components.Commit(emit, true);
        }

        // 0x180e21070. ToolModule.Component.EndInteract is inlined (State = HELD).
        [Restores(C, "EndInteract")]
        public static void EndInteract(ref ToolInteractorModule.Component self) {
            ActionMapModule.Component actionMap = default;
            ToolModule.Component tool = default;
            if (ActionMapModule.Component.Components.TryGet(self.ActorId, out actionMap)) {
                actionMap.Activated = false;
                ActionMapModule.Components.Commit(actionMap, true);
            }
            if (!ToolModule.Component.Components.TryGet(self.ToolActorId, out tool)) return;
            tool.State = ToolModule.ToolState.HELD;
            ToolModule.Components.Commit(tool, true);
            ToolAction action = tool.Source.Tool;
            VariableGroupSO logic = action.OnEndUseLogic ? action.OnEndUseLogic : action.OnHeldLogic;
            self.ExecuteLogic(logic);
            self.EndEmit(tool);
        }

        // 0x180e214f0.
        [Restores(C, "EndEmit")]
        public static void EndEmit(ref ToolInteractorModule.Component self, ToolModule.Component a_toolComp) {
            GridEmitModuleProvider.Component emit = default;
            if (a_toolComp.Source.Tool.EmitOnActive == null) return;
            if (!GridEmitModuleProvider.Components.TryGet(self.ToolActorId, out emit)) return;
            GridEmissionSO[] emissions = a_toolComp.Source.Tool.EmitOnActive;
            for (int i = 0; i < emissions.Length; i++) {
                GridEmissionSO emission = emissions[i];
                if (emission) emit.CompleteEmission(emission);
            }
            GridEmitModuleProvider.Component.Components.Commit(emit, true);
        }

        // Shared generic body: copies a_default to the result.
        [Restores(C, "GetValue")]
        public static T GetValue<T>(ref ToolInteractorModule.Component self, string a_command, T a_default) => a_default;
    }
}
