using System;
using Core.Actors.Modules;
using Core.Cinematics;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables.Types;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Serialization;
using Core.Sim.Systems;
using UnityEngine;
using R7C_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using R7C_SPState = Core.GameLogic.Logic.Elements.LogicElement_SetPosition.StateData;

namespace GGT.Recovery.States {
    // Round 7, area logicC: LogicElement_SetPosition (+StateData) (ISIL LogicElement_SetPosition*.txt). The generic
    // bodies read are the LogicComponent instantiations (Agent +48, Blackboard +32).
    // approx (whole file): module-level static `Components` getters are replaced by the component's own static field.
    public static class R7LogicCPosition {
        const string SP = "Core.GameLogic.Logic.Elements.LogicElement_SetPosition";

        [Restores(SP, ".ctor")]
        public static void Ctor(LogicElement_SetPosition self) {
            LogicElement_SetPosition.__f_m_targetPosition(self) = new VariableLevelPosition.Ref();
        }

        [Restores(SP, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_SetPosition self, T a_owner) where T : ILogicOwner =>
            PositionModule.Component.Components.TryGet(a_owner.Agent, out PositionModule.Component _);

        // Moves the agent (a driving player: its vehicle, after detaching a passenger) to the blackboard position;
        // a teleport is also sent to clients by an online co-op host.
        [Restores(SP, "Execute")]
        public static bool Execute<T>(LogicElement_SetPosition self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            R7C_LevelPosition position = LogicElement_SetPosition.__f_m_targetPosition(self).GetValue(a_owner.Blackboard);
            int target = a_owner.Agent;
            if (target >= 1 && target <= 4
                && VehicleDriverModule.Component.Components.TryGet(target, out VehicleDriverModule.Component driverC)) {
                if (VehicleDriverModule.Component.__f_m_isPassenger(ref driverC)) VehicleSystem.DetachDriver(target, false, false, true);
                if (VehicleDriverModule.Component.__f_m_isDriving(ref driverC)) {
                    PositionModule.Component.SetPosition(driverC.VehicleActorId, position, true, false, false);
                    target = driverC.VehicleActorId;
                }
            }
            PositionModule.Component.SetPosition(target, position, true, false, false);
            if (self.Teleport && NetworkState.IsOnlineCoopHost) {
                SingletonManager<ServerManager>.Instance.SendTeleportToInterpSnapshot(target, position);
            }
            a_success = true;
            return true;
        }

        // ---------------------------------------------------------------- StateData

        [Restores(SP + "/StateData", "Serialize")]
        public static void State_Serialize(ref R7C_SPState self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // Only the phase is saved (from serializer version 31).
        [Restores(SP + "/StateData", "SerializeChild")]
        public static void State_SerializeChild(ref R7C_SPState self, Serializer a_serializer) {
            a_serializer.AddEnum(31, ref self.Phase, default(LevelChangeSequence.EPhase));
        }

        [Restores(SP + "/StateData", "SetDefaultValues")]
        public static void State_SetDefaultValues(ref R7C_SPState self) { }
    }
}
