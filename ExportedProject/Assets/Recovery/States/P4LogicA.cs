using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Common.UIDValidation;
using Core.Data;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Logic.Elements.Groups;
using Core.Managers.Common;
using Core.Nesting;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Utils;
using UnityEngine;
using A_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using A_GarageC = Core.Actors.Modules.GarageModule.Component;
using A_VehicleC = Core.Actors.Modules.VehicleModule.Component;
using A_DriverC = Core.Actors.Modules.VehicleDriverModule.Component;
using A_NpcDefC = Core.Actors.Modules.NPCDefinitionModule.Component;
using A_ActionDef = Core.Actors.Modules.ActionsModule.ActionDefinition;

namespace GGT.Recovery.States {
    // Pass 4, area "logic": small bodies, GlobalVars_Logic UID sources, and the Garage_Open / DespawnActor /
    // DriverVisDefAttachDetach elements. Generic bodies were read from the LogicComponent / fully shared
    // instantiations; which ILogicOwner getter each constrained call uses comes from the methods' RGCTX tables.
    public static class P4LogicA {
        const string EL = "Core.GameLogic.Logic.Elements.";
        const string LEB = EL + "LogicElementBase";
        const string GV = "Core.GameLogic.GlobalVars_Logic";
        const string GAR = EL + "LogicElement_Garage_Open";
        const string DSP = EL + "LogicElement_DespawnActor";
        const string DVD = EL + "LogicElement_DriverVisDefAttachDetach";
        const string CC = EL + "LogicElement_Courier_Collect";
        const string CD = EL + "LogicElement_Courier_Deliver";
        const string FIND = EL + "LogicElement_FindIdleNearDesires";
        const string FRA = EL + "LogicElement_FindRandomActor";
        const string FTH = EL + "LogicElement_FindTouristIdleInHeading";
        const string JA = EL + "LogicElement_JumpAway";

        // ================================================================ LogicElementBase (empty editor hooks)

        [Restores(LEB, "GUI_DrawGUI")]
        public static void Base_GUI_DrawGUI(LogicElementBase self, INestedElementGroup a_root, Rect a_rect, ref bool a_isDirty, bool a_isExpanded) { }

        [Restores(LEB, "GUI_DrawOptions")]
        public static void Base_GUI_DrawOptions(LogicElementBase self, ref Rect a_rect, float a_buttonSize, INestedElementGroup a_parent, ref bool a_isDirty) { }

        [Restores(LEB, "GUI_DrawState")]
        public static void Base_GUI_DrawState(LogicElementBase self, Rect a_rect, UID a_runtimeSource) { }

        // ================================================================ GlobalVars_Logic UID sources

        // Index -> source. Odd neighbours of an action definition are that definition's VariableGroup.
        static bool UIDSource(GlobalVars_Logic self, int a_index, out IUIDSource a_source) {
            switch (a_index) {
                case 0: a_source = self.PickUpAction; return true;
                case 1: a_source = self.PickUpAction.VariableGroup; return true;
                case 2: a_source = self.Storage_Take; return true;
                case 3: a_source = self.Storage_Take.VariableGroup; return true;
                case 4: a_source = self.Storage_Place; return true;
                case 5: a_source = self.Storage_Place.VariableGroup; return true;
                case 6: a_source = self.Storage_Sort; return true;
                case 7: a_source = self.Storage_Sort.VariableGroup; return true;
                case 8: a_source = self.ForageAction; return true;
                case 9: a_source = self.ForageAction.VariableGroup; return true;
                case 10: a_source = self.Courier_Collect; return true;
                case 11: a_source = self.Courier_Deliver; return true;
                case 12: a_source = self.Teleport; return true;
                case 13: a_source = self.ProcessFeelings; return true;
                case 14: a_source = self.LeaveTown; return true;
                case 15: a_source = self.ManageAction; return true;
                case 16: a_source = self.ManageAction.VariableGroup; return true;
                case 17: a_source = self.Maker_Place; return true;
                case 18: a_source = self.Maker_Place.VariableGroup; return true;
                case 19: a_source = self.Maker_Take; return true;
                case 20: a_source = self.Maker_Take.VariableGroup; return true;
                case 21: a_source = self.ActionStage_Join; return true;
                case 22: a_source = self.ActionStage_Join.VariableGroup; return true;
                case 23: a_source = self.ActionStage_Cancel; return true;
                case 24: a_source = self.ActionStage_Cancel.VariableGroup; return true;
                case 25: a_source = self.ActionStage_Begin; return true;
                case 26: a_source = self.ActionStage_Begin.VariableGroup; return true;
                case 27: a_source = self.SpawnPlayer; return true;
                case 28: a_source = self.LootAction; return true;
                case 29: a_source = self.LootAction.VariableGroup; return true;
                case 30: a_source = self.SpawnIn; return true;
                case 31: a_source = self.SpawnOut; return true;
                case 32: a_source = self.ItemHit; return true;
                case 33: a_source = self.StinkGross; return true;
                case 34: a_source = self.StinkVomit; return true;
                case 35: a_source = self.CleanReaction; return true;
                case 36: a_source = self.CollectTreasureAction; return true;
                case 37: a_source = self.CollectTreasureAction.VariableGroup; return true;
                case 38: a_source = self.Garbird_Bins; return true;
                case 39: a_source = self.Garbird_Scare; return true;
                case 40: a_source = self.InitialTouristSpawn; return true;
                default: a_source = null; return false;
            }
        }

        [Restores(GV, "GetUIDSourceAt")]
        public static IUIDSource GV_GetUIDSourceAt(GlobalVars_Logic self, int a_validatorIndex, int a_index) {
            if (!UIDSource(self, a_index, out IUIDSource source)) throw new IndexOutOfRangeException();
            return source;
        }

        // Native calls ActionDefinition.set_ID / VariableGroup.set_ID on the same 41 slots; unknown indices do nothing.
        [Restores(GV, "SetUIDSourceAt")]
        public static void GV_SetUIDSourceAt(GlobalVars_Logic self, int a_validatorIndex, int a_index, UID a_uid) {
            if (!UIDSource(self, a_index, out IUIDSource source)) return;
            if (source is A_ActionDef) ((A_ActionDef)source).ID = a_uid;
            else ((LogicGroup.VariableGroup)source).ID = a_uid;
        }

        // ================================================================ one-line element bodies

        [Restores(CC, ".ctor")]
        public static void CourierCollect_Ctor(LogicElement_Courier_Collect self) { }

        [Restores(CC, "CanExecute")]
        public static bool CourierCollect_CanExecute<T>(LogicElement_Courier_Collect self, T a_owner) where T : ILogicOwner => true;

        [Restores(CD, ".ctor")]
        public static void CourierDeliver_Ctor(LogicElement_Courier_Deliver self) { }

        [Restores(CD, "CanExecute")]
        public static bool CourierDeliver_CanExecute<T>(LogicElement_Courier_Deliver self, T a_owner) where T : ILogicOwner => true;

        [Restores(FIND, "CanExecute")]
        public static bool FindDesires_CanExecute<T>(LogicElement_FindIdleNearDesires self, T a_owner) where T : ILogicOwner => true;

        [Restores(FIND, "CanTerminateInternal")]
        public static bool FindDesires_CanTerminateInternal<T>(LogicElement_FindIdleNearDesires self, T a_owner, A_ExecState a_state) where T : ILogicOwner => true;

        [Restores(FRA, "CanExecute")]
        public static bool FindRandom_CanExecute<T>(LogicElement_FindRandomActor self, T a_owner) where T : ILogicOwner => true;

        [Restores(FRA, "CanTerminateInternal")]
        public static bool FindRandom_CanTerminateInternal<T>(LogicElement_FindRandomActor self, T a_owner, A_ExecState a_state) where T : ILogicOwner => true;

        [Restores(FTH, "CanExecute")]
        public static bool FindHeading_CanExecute<T>(LogicElement_FindTouristIdleInHeading self, T a_owner) where T : ILogicOwner => true;

        [Restores(FTH, "CanTerminateInternal")]
        public static bool FindHeading_CanTerminateInternal<T>(LogicElement_FindTouristIdleInHeading self, T a_owner, A_ExecState a_state) where T : ILogicOwner => true;

        [Restores(JA, "CanTerminateInternal")]
        public static bool JumpAway_CanTerminateInternal<T>(LogicElement_JumpAway self, T a_owner, A_ExecState a_state) where T : ILogicOwner =>
            a_state != A_ExecState.Executing;

        // ================================================================ LogicElement_Garage_Open

        [Restores(GAR, ".ctor")]
        public static void Garage_Ctor(LogicElement_Garage_Open self) { }

        [Restores(GAR, "CanTerminateInternal")]
        public static bool Garage_CanTerminateInternal<T>(LogicElement_Garage_Open self, T a_owner, A_ExecState a_state) where T : ILogicOwner => false;

        // The owner is a garage holding a parked vehicle that the caller may drive, and the door is closed or closing.
        [Restores(GAR, "CanExecute")]
        public static bool Garage_CanExecute<T>(LogicElement_Garage_Open self, T a_owner) where T : ILogicOwner {
            int owner = a_owner.Owner;
            if (!A_GarageC.Components.TryGet(owner, out A_GarageC garage)) return false;
            if (garage.VehicleActorId <= 0) return false;
            A_VehicleC vehicle = A_VehicleC.Components.Get(garage.VehicleActorId);
            if (vehicle.IsDriving) return false;
            if (!vehicle.CanAttachDriver(owner)) return false;
            GarageModule.GarageState state = garage.GarageState;
            return state == GarageModule.GarageState.NONE || (uint)(state - 4) <= 2u;
        }

        // Starts opening the door and seats the agent in the parked vehicle.
        [Restores(GAR, "Execute")]
        public static bool Garage_Execute<T>(LogicElement_Garage_Open self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            A_GarageC garage = A_GarageC.Components.Get(a_owner.Owner);
            if (garage.GarageState == GarageModule.GarageState.NONE || (uint)(garage.GarageState - 4) <= 2u)
                garage.GarageState = GarageModule.GarageState.OPENING_START;
            int vehicleId = garage.VehicleActorId;
            if (vehicleId > 0) VehicleSystem.AttachDriver(vehicleId, a_owner.Agent);
            A_GarageC.Components.Commit(garage, true);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_DespawnActor

        [Restores(DSP, "GetOwner")]
        public static int Despawn_GetOwner<T>(LogicElement_DespawnActor self, T a_owner) where T : ILogicOwner => a_owner.Owner;

        [Restores(DSP, "GetAgent")]
        public static int Despawn_GetAgent<T>(LogicElement_DespawnActor self, T a_owner) where T : ILogicOwner => a_owner.Agent;

        // The exit logic of whatever spawned the agent, else the global SpawnOut group.
        [Restores(DSP, "GetVariableGroup")]
        public static LogicGroup.VariableGroup Despawn_GetVariableGroup<T>(LogicElement_DespawnActor self, T a_owner) where T : ILogicOwner {
            int agent = a_owner.Agent;
            if (SpawnedActorComponent.Components.TryGet(agent, out SpawnedActorComponent spawned) && spawned.SpawnSource != null) {
                VariableGroupSO exit = spawned.GetExitLogic(spawned);
                if (exit != null) return exit.VariableGroup;
            }
            return GlobalVariableManager.Get<GlobalVars_Logic>().SpawnOut;
        }

        // ================================================================ LogicElement_DriverVisDefAttachDetach

        [Restores(DVD, ".ctor")]
        public static void DriverVis_Ctor(LogicElement_DriverVisDefAttachDetach self) {
            LogicElement_DriverVisDefAttachDetach.__f_m_actorRef(self) = new Core.GameLogic.Variables.Types.VariableActor.Ref();
        }

        [Restores(DVD, "CanExecute")]
        public static bool DriverVis_CanExecute<T>(LogicElement_DriverVisDefAttachDetach self, T a_owner) where T : ILogicOwner =>
            A_DriverC.Components.Has(a_owner.Agent);

        [Restores(DVD, "GetTargetActor")]
        public static int DriverVis_GetTargetActor<T>(LogicElement_DriverVisDefAttachDetach self, T a_owner) where T : ILogicOwner {
            int target = LogicElement_DriverVisDefAttachDetach.__f_m_actorRef(self).GetValue(a_owner);
            if (target > 0) return target;
            return a_owner.Agent;
        }

        [Restores(DVD, "CanTerminateInternal")]
        public static bool DriverVis_CanTerminateInternal<T>(LogicElement_DriverVisDefAttachDetach self, T a_owner, A_ExecState a_state) where T : ILogicOwner => true;

        // Pushes (or, for detach, pops) the vehicle's driver outfit on the agent's visual definition stack.
        [Restores(DVD, "Execute")]
        public static bool DriverVis_Execute<T>(LogicElement_DriverVisDefAttachDetach self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            A_DriverC driver = A_DriverC.Components.Get(a_owner.Agent);
            bool isDetach = LogicElement_DriverVisDefAttachDetach.__f_m_isDetach(self);
            if (isDetach || A_DriverC.__f_m_isDriving(ref driver)) {
                if (A_VehicleC.Components.TryGet(a_owner.Owner, out A_VehicleC vehicle)
                    && vehicle.Source.DriverVisualDefinitionInject != null
                    && A_NpcDefC.Components.TryGet(a_owner.Agent, out A_NpcDefC npc)) {
                    if (!LogicElement_DriverVisDefAttachDetach.__f_m_isDetach(self))
                        npc.AddVisualDefinitionToStack(vehicle.Source.DriverVisualDefinitionInject);
                    else
                        npc.RemoveVisualDefinitionFromStack(vehicle.Source.DriverVisualDefinitionInject);
                    npc.Commit(true);
                }
            }
            a_success = true;
            return true;
        }
    }
}
