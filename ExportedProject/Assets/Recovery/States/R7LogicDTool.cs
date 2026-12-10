using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.GameEvents;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables.Types;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim.Systems;
using Core.ToolActions;
using Core.Utils;
using UnityEngine;
using D_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using D_ToolC = Core.Actors.Modules.ToolModule.Component;
using D_ToolIC = Core.Actors.Modules.ToolInteractorModule.Component;
using D_StationC = Core.Actors.Modules.ToolStationModule.Component;
using D_ForageC = Core.Actors.Modules.ForageModule.Component;

namespace GGT.Recovery.States {
    // Tool logic elements (ISIL LogicElement_Tool_*.txt, LogicElement_ToolForage.txt, LogicElement_ToolStation_*.txt):
    // the player / worker side of picking up, using, dropping and docking a tool.
    //
    // approx (whole file): where native reads a component collection through a module-level static getter
    // (ToolModule.Components, ToolInteractorModule.Components, ToolStationModule.Components, ForageModule.Components)
    // the component's own static `Components` field is used: the getters return that same object.
    // approx (whole file): the element methods are generic over the logic owner; the bodies read are the LogicComponent
    // instantiations (Owner +44, Agent +48). The bool(T) rgctx call at the start of Execute is this element's own
    // CanExecute<T> (same convention as RestoredHaulElements.cs).
    public static class R7LogicDTool {
        const string CE = "Core.GameLogic.Logic.Elements.LogicElement_Tool_Cleaner_End";
        const string CU = "Core.GameLogic.Logic.Elements.LogicElement_Tool_Cleaner_Use";
        const string DROP = "Core.GameLogic.Logic.Elements.LogicElement_Tool_Drop";
        const string TI = "Core.GameLogic.Logic.Elements.LogicElement_Tool_Interact";
        const string PU = "Core.GameLogic.Logic.Elements.LogicElement_Tool_PickUp";
        const string TF = "Core.GameLogic.Logic.Elements.LogicElement_ToolForage";
        const string TSD = "Core.GameLogic.Logic.Elements.LogicElement_ToolStation_Dock";
        const string TSR = "Core.GameLogic.Logic.Elements.LogicElement_ToolStation_Recall";

        static bool IsPlayer(int a_actorId) => a_actorId >= 1 && a_actorId <= 4;

        // ================================================================ LogicElement_Tool_Cleaner_End

        [Restores(CE, ".ctor")]
        public static void CleanerEnd_Ctor(LogicElement_Tool_Cleaner_End self) { }

        [Restores(CE, "TrySetup")]
        public static bool CleanerEnd_TrySetup<T>(LogicElement_Tool_Cleaner_End self, T a_owner) where T : ILogicOwner => true;

        [Restores(CE, "CanExecute")]
        public static bool CleanerEnd_CanExecute<T>(LogicElement_Tool_Cleaner_End self, T a_owner) where T : ILogicOwner => true;

        [Restores(CE, "CanTerminateInternal")]
        public static bool CleanerEnd_CanTerminateInternal<T>(LogicElement_Tool_Cleaner_End self, T a_owner, D_ExecState a_state)
            where T : ILogicOwner => true;

        [Restores(CE, "ExecuteOnTerminate")]
        public static void CleanerEnd_ExecuteOnTerminate<T>(LogicElement_Tool_Cleaner_End self, T a_owner, D_ExecState a_state)
            where T : ILogicOwner {
            if (MaintenanceSystem.Instance != null) MaintenanceSystem.Instance.RemoveCleanEmitter(a_owner.Agent);
        }

        [Restores(CE, "Execute")]
        public static bool CleanerEnd_Execute<T>(LogicElement_Tool_Cleaner_End self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (MaintenanceSystem.Instance != null) MaintenanceSystem.Instance.RemoveCleanEmitter(a_owner.Agent);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_Tool_Cleaner_Use

        [Restores(CU, ".ctor")]
        public static void CleanerUse_Ctor(LogicElement_Tool_Cleaner_Use self) { }

        [Restores(CU, "TrySetup")]
        public static bool CleanerUse_TrySetup<T>(LogicElement_Tool_Cleaner_Use self, T a_owner) where T : ILogicOwner => true;

        [Restores(CU, "CanExecute")]
        public static bool CleanerUse_CanExecute<T>(LogicElement_Tool_Cleaner_Use self, T a_owner) where T : ILogicOwner => true;

        [Restores(CU, "CanTerminateInternal")]
        public static bool CleanerUse_CanTerminateInternal<T>(LogicElement_Tool_Cleaner_Use self, T a_owner, D_ExecState a_state)
            where T : ILogicOwner => true;

        // The agent stops cleaning when the element is cut short.
        [Restores(CU, "ExecuteOnTerminate")]
        public static void CleanerUse_ExecuteOnTerminate<T>(LogicElement_Tool_Cleaner_Use self, T a_owner, D_ExecState a_state)
            where T : ILogicOwner {
            if (MaintenanceSystem.Instance != null) MaintenanceSystem.Instance.RemoveCleanEmitter(a_owner.Agent);
        }

        [Restores(CU, "Execute")]
        public static bool CleanerUse_Execute<T>(LogicElement_Tool_Cleaner_Use self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (MaintenanceSystem.Instance != null) MaintenanceSystem.Instance.AddCleanEmitter(a_owner.Agent);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_Tool_Drop

        [Restores(DROP, ".ctor")]
        public static void Drop_Ctor(LogicElement_Tool_Drop self) { }

        [Restores(DROP, "TrySetup")]
        public static bool Drop_TrySetup<T>(LogicElement_Tool_Drop self, T a_owner) where T : ILogicOwner => true;

        // The agent holds a tool that is not in use.
        [Restores(DROP, "CanExecute")]
        public static bool Drop_CanExecute<T>(LogicElement_Tool_Drop self, T a_owner) where T : ILogicOwner {
            if (!D_ToolIC.Components.TryGet(a_owner.Agent, out D_ToolIC interactor)) return false;
            if (interactor.ToolActorId <= 0) return false;
            if (!D_ToolC.Components.TryGet(interactor.ToolActorId, out D_ToolC tool)) return false;
            return tool.State != ToolModule.ToolState.INTERACTING;
        }

        [Restores(DROP, "CanTerminateInternal")]
        public static bool Drop_CanTerminateInternal<T>(LogicElement_Tool_Drop self, T a_owner, D_ExecState a_state) where T : ILogicOwner => true;

        [Restores(DROP, "Execute")]
        public static bool Drop_Execute<T>(LogicElement_Tool_Drop self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            D_ToolIC.DropTool(a_owner.Agent, true);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_Tool_Interact

        [Restores(TI, ".ctor")]
        public static void Interact_Ctor(LogicElement_Tool_Interact self) { }

        [Restores(TI, "TrySetup")]
        public static bool Interact_TrySetup<T>(LogicElement_Tool_Interact self, T a_owner) where T : ILogicOwner => true;

        [Restores(TI, "CanExecute")]
        public static bool Interact_CanExecute<T>(LogicElement_Tool_Interact self, T a_owner) where T : ILogicOwner {
            if (LogicElement_Tool_Interact.__f_m_ignoreIfPlayer(self) && IsPlayer(a_owner.Agent)) return true;
            return D_ToolIC.Components.TryGet(a_owner.Agent, out D_ToolIC _);
        }

        [Restores(TI, "CanTerminateInternal")]
        public static bool Interact_CanTerminateInternal<T>(LogicElement_Tool_Interact self, T a_owner, D_ExecState a_state) where T : ILogicOwner => true;

        // Cut short while the tool is in use: stop using it.
        [Restores(TI, "ExecuteOnTerminate")]
        public static void Interact_ExecuteOnTerminate<T>(LogicElement_Tool_Interact self, T a_owner, D_ExecState a_state) where T : ILogicOwner {
            if (a_state == D_ExecState.None) return;
            D_ToolIC interactor = D_ToolIC.Components.Get(a_owner.Agent);
            if (D_ToolC.Components.TryGet(interactor.ToolActorId, out D_ToolC tool) && tool.State == ToolModule.ToolState.INTERACTING) {
                interactor.EndInteract();
            }
        }

        // Begin: start using a held tool. End: stop using a tool in use. Without a tool component the use is ended.
        [Restores(TI, "Execute")]
        public static bool Interact_Execute<T>(LogicElement_Tool_Interact self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (LogicElement_Tool_Interact.__f_m_ignoreIfPlayer(self) && IsPlayer(a_owner.Agent)) {
                a_success = true;
                return true;
            }
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            D_ToolIC interactor = D_ToolIC.Components.Get(a_owner.Agent);
            if (!D_ToolC.Components.TryGet(interactor.ToolActorId, out D_ToolC tool)) {
                interactor.EndInteract();
                a_success = true;
                return true;
            }
            switch (LogicElement_Tool_Interact.__f_m_mode(self)) {
                case LogicElement_Tool_Interact.EMode.Begin:
                    if (tool.State == ToolModule.ToolState.HELD) interactor.BeginInteract();
                    break;
                case LogicElement_Tool_Interact.EMode.End:
                    if (tool.State == ToolModule.ToolState.INTERACTING) interactor.EndInteract();
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_Tool_PickUp

        [Restores(PU, ".ctor")]
        public static void PickUp_Ctor(LogicElement_Tool_PickUp self) { }

        // The owner is a tool that can be picked up and the agent can carry tools.
        [Restores(PU, "CanExecute")]
        public static bool PickUp_CanExecute<T>(LogicElement_Tool_PickUp self, T a_owner) where T : ILogicOwner {
            if (!D_ToolC.Components.TryGet(a_owner.Owner, out D_ToolC tool)) return false;
            if (!tool.CanPickUp) return false;
            return D_ToolIC.Components.Has(a_owner.Agent);
        }

        [Restores(PU, "CanTerminateInternal")]
        public static bool PickUp_CanTerminateInternal<T>(LogicElement_Tool_PickUp self, T a_owner, D_ExecState a_state) where T : ILogicOwner => true;

        [Restores(PU, "Execute")]
        public static bool PickUp_Execute<T>(LogicElement_Tool_PickUp self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            D_ToolIC interactor = D_ToolIC.Components.Get(a_owner.Agent);
            FluxOp_ItemLaunch.From(a_owner.Owner, false);
            interactor.PickUpTool(a_owner.Owner);
            D_ToolIC.Components.Commit(interactor, true);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_ToolForage

        [Restores(TF, ".ctor")]
        public static void Forage_Ctor(LogicElement_ToolForage self) {
            LogicElement_ToolForage.__f_m_actorFrom(self) = new VariableActor.Ref();
            LogicElement_ToolForage.__f_m_actorTo(self) = new VariableActor.Ref();
        }

        // m_actorTo still has something to forage (or forages without limit).
        [Restores(TF, "CanExecute")]
        public static bool Forage_CanExecute<T>(LogicElement_ToolForage self, T a_owner) where T : ILogicOwner {
            if (LogicElement_ToolForage.__f_m_actorFrom(self).GetValue(a_owner) <= 0) return false;
            int to = LogicElement_ToolForage.__f_m_actorTo(self).GetValue(a_owner);
            if (to <= 0) return false;
            if (!D_ForageC.Components.TryGet(to, out D_ForageC forage)) return false;
            return forage.Count < forage.Total || forage.Total == 0;
        }

        // One tick of tool foraging: the forage timer of m_actorTo advances by the game minutes of this tick (clamped
        // to its collect time) and, once full, m_actorFrom loots it.
        [Restores(TF, "Execute")]
        public static bool Forage_Execute<T>(LogicElement_ToolForage self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = false;
            int from = LogicElement_ToolForage.__f_m_actorFrom(self).GetValue(a_owner);
            if (from <= 0) return true;
            int to = LogicElement_ToolForage.__f_m_actorTo(self).GetValue(a_owner);
            if (to <= 0) return true;
            if (!D_ForageC.Components.TryGet(to, out D_ForageC forage)) return true;
            // inlined LocalTimeTicker.GameTimeDelta and ForageModule.Component.IncrementCurrentForageTime / SetCurrentForageTime
            float delta = Mathf.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).LastDeltaMinutes);
            float value = forage.CurrentForageTime + delta;
            float max = forage.CollectTime;
            if (0f > value) value = 0f;
            else if (value > max) value = max;
            forage.CurrentForageTime = value;
            forage.Commit(true);
            if (forage.CurrentForageTime >= (float)forage.CollectTime) D_ForageC.PerformLootAndForage(from, ref forage);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_ToolStation_Dock

        [Restores(TSD, ".ctor")]
        public static void Dock_Ctor(LogicElement_ToolStation_Dock self) { }

        // The owner station takes the agent's tool, which is not in use and not docked anywhere.
        [Restores(TSD, "CanExecute")]
        public static bool Dock_CanExecute<T>(LogicElement_ToolStation_Dock self, T a_owner) where T : ILogicOwner {
            if (!D_StationC.Components.TryGet(a_owner.Owner, out D_StationC station)) return false;
            if (!D_ToolIC.Components.TryGet(a_owner.Agent, out D_ToolIC interactor)) return false;
            int toolId = interactor.ToolActorId;
            if (!station.CanDock(toolId)) return false;
            if (!D_ToolC.Components.TryGet(toolId, out D_ToolC tool)) return false;
            if (tool.State == ToolModule.ToolState.INTERACTING) return false;
            return tool.ToolStationId == 0;
        }

        [Restores(TSD, "Execute")]
        public static bool Dock_Execute<T>(LogicElement_ToolStation_Dock self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            D_ToolIC interactor = D_ToolIC.Components.Get(a_owner.Agent);
            int toolId = interactor.ToolActorId;
            D_ToolC tool = D_ToolC.Components.Get(toolId);
            if (ToolModule.__f_m_UsesFluxOnDock(tool.Source)) FluxOp_ItemLaunch.From(toolId, true); // inlined get_UsesFluxOnDock
            interactor.DockTool(a_owner.Owner);
            D_ToolIC.Components.Commit(interactor, true);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_ToolStation_Recall

        [Restores(TSR, ".ctor")]
        public static void Recall_Ctor(LogicElement_ToolStation_Recall self) { }

        // An empty station whose last docked tool exists, is not in limbo and lies around (or is docked).
        [Restores(TSR, "CanExecute")]
        public static bool Recall_CanExecute<T>(LogicElement_ToolStation_Recall self, T a_owner) where T : ILogicOwner {
            if (!D_StationC.Components.TryGet(a_owner.Owner, out D_StationC station)) return false;
            if (station.ToolId > 0) return false;
            if (!ToolUtils.TryFindLastDockedTool(a_owner.Owner, out int toolId, false)) return false;
            if (!D_ToolC.Components.TryGet(toolId, out D_ToolC tool)) return false;
            if (LimboComponent.Components.Has(toolId)) return false;
            if (tool.State == ToolModule.ToolState.NONE) return true;
            return tool.State == ToolModule.ToolState.DOCKED;
        }

        // Docks the first of the station's last docked tools that can be picked up and is not in limbo; if none can be,
        // the IS_IN_USE event is raised for the agent and the element fails.
        [Restores(TSR, "Execute")]
        public static bool Recall_Execute<T>(LogicElement_ToolStation_Recall self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            using (ThreadSafeListPool<int>.Get(out List<int> tools)) {
                ToolUtils.GetLastDockedTools(a_owner.Owner, ref tools, false);
                if (tools.Count == 0) {
                    a_success = false;
                    return true;
                }
                foreach (int toolId in tools) {
                    if (!D_ToolC.Components.TryGet(toolId, out D_ToolC tool)) continue;
                    if (!tool.CanPickUp) continue;
                    if (!D_StationC.Components.TryGet(a_owner.Owner, out D_StationC station)) continue;
                    if (LimboComponent.Components.Has(tool.ActorId)) continue;
                    D_StationC.DockTool(station.ActorId, tool.ActorId);
                    a_success = true;
                    return true;
                }
                SingletonManager<GameEventManager>.Instance.Trigger(EGenericEventTypes.IS_IN_USE, a_owner.Agent, a_owner.Owner);
                a_success = false;
                return true;
            }
        }
    }
}
