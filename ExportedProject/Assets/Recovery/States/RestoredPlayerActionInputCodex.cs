using System;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Data;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameEvents.Collections;
using Core.Networking;
using Core.Networking.Messages;
using Core.Sim.Systems;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Interactions;

namespace GGT.Recovery.States
{
    // Native evidence: ActionTarget.Component.OnInput 0x180DA70E0,
    // PotentialAction.MatchesInput 0x180EAA4D0 and TryTriggerFailEvent 0x180DA7F60.
    // The existing component collection and original logic/network entries remain authoritative.
    public static class RestoredPlayerActionInputCodex
    {
        [Restores("Core.Actors.Actions.PotentialAction", "MatchesInput")]
        public static bool Matches(PotentialAction self, Guid id, IInputInteraction interaction)
        {
            try
            {
                switch (PotentialAction.__f_m_mode(self))
                {
                    case PotentialAction.EMode.ActionDef:
                        var mapping = PotentialAction.__f_m_mapping(self);
                        if (mapping == null) return false;
                        if (mapping.ActionReference)
                        {
                            if (mapping.ActionReference.action.id != id) return false;
                            if (interaction is HoldInteraction) return (int)mapping.Type == 2;
                            if (interaction is PressInteraction) return (int)mapping.Type == 1 || (int)mapping.Type == 0;
                            return interaction == null && (int)mapping.Type == 0;
                        }
                        if ((int)mapping.Type != 3)
                            Debug.LogException(new Exception(string.Format("Action Reference was null on mapping with archetype : {0}", mapping.Archetype)));
                        return false;
                    case PotentialAction.EMode.Inline:
                        return false;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            catch (Exception exception)
            {
                // Native catch performs this lookup before logging, even though the actor is unused.
                ActorManager.Instance.m_actors.TryGetValue(self.OwnerId, out var actor);
                Debug.LogException(exception);
                return false;
            }
        }

        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "OnInput")]
        public static bool Input(ref ActionTargetModule.Component self, Guid id, IInputInteraction interaction, int agentId)
        {
            if (NetworkState.IsOnlineCoopClient)
            {
                var agent = ActionTargetModule.Component.Components.Get(agentId);
                if (self.PotentialActions == null) return false;
                // Native acknowledges this input when there is no vehicle-driver component.
                if (!VehicleDriverModule.Component.Components.TryGet(agentId, out var driver)) return true;
                int vehicleId = driver.VehicleActorId;
                if (agent.PotentialActions != null)
                {
                    foreach (var pair in agent.PotentialActions)
                    {
                        var actions = pair.Value;
                        for (int i = 0; i < actions.Count; i++)
                        {
                            var action = actions[i];
                            if (action.OwnerId != self.TargetActorId && action.OwnerId != vehicleId) continue;
                            if (!action.MatchesInput(id, interaction)) continue;
                            var definition = PotentialAction.__f_m_actionDefinition(action)?.Action;
                            if (!definition) continue;
                            var infos = self.Source.OnlineCoopRunOnClientDefInfos;
                            if (infos == null) continue;
                            for (int j = 0; j < infos.Length; j++)
                            {
                                var info = infos[j];
                                if (info.ActionDef != definition) continue;
                                if (info.Flag == ActionTargetModule.OnlineCoopRunOnClientFlags.VEHICLE_ATTACH)
                                {
                                    if (LogicElement_Vehicle_Attach.CanAttach(agentId, self.TargetActorId))
                                    {
                                        INetworkMessage.SendToServer((NetworkMessage.MessageType)78,
                                            new NetworkMessage_Vehicle_Attach { PlayerId = agentId, VehicleId = self.TargetActorId }, false, -1);
                                        if (MoveableModule.Component.Components.TryGet(self.TargetActorId, out var move))
                                        {
                                            MoveableModule.Component.__f_m_braking(ref move) = false;
                                            move.Commit(true);
                                        }
                                    }
                                    return true;
                                }
                                if (info.Flag == ActionTargetModule.OnlineCoopRunOnClientFlags.VEHICLE_DETACH)
                                {
                                    if (LogicElement_Vehicle_Detach.CanDetach(agentId, vehicleId))
                                    {
                                        var message = new NetworkMessage_Vehicle_DetachDriverRequest { PlayerId = agentId, VehicleId = vehicleId };
                                        var position = PositionModule.Components.Get(vehicleId);
                                        message.VehiclePos = PositionModule.Component.__f_m_levelPosition(ref position);
                                        message.VehicleRot = RotationModule.Component.Components.Get(vehicleId).WorldRotation;
                                        INetworkMessage.SendToServer((NetworkMessage.MessageType)77, message, false, -1);
                                        VehicleSystem.DetachClientDriver(agentId);
                                    }
                                    return true;
                                }
                            }
                        }
                    }
                }
            }

            var agentComponent = ActionTargetModule.Component.Components.Get(agentId);
            if (self.PotentialActions == null) return false;
            foreach (var pair in agentComponent.PotentialActions)
            {
                var actions = pair.Value;
                for (int i = 0; i < actions.Count; i++)
                {
                    var action = actions[i];
                    if (action.OwnerId != self.TargetActorId) continue;
                    if (action.ExecutionState == PotentialAction.EExecutionState.Valid)
                    {
                        if (action.IsAutoExecutable() || !action.MatchesInput(id, interaction)) continue;
                        Execute(action, agentId);
                        return true;
                    }
                    self.TryTriggerFailEvent(agentId, action, id, interaction);
                }
            }

            int parentId = Actor.GetParentActor(self.ActorId);
            foreach (var pair in agentComponent.PotentialActions)
            {
                var actions = pair.Value;
                for (int i = 0; i < actions.Count; i++)
                {
                    var action = actions[i];
                    if (action.OwnerId != self.ActorId && (parentId <= 0 || action.OwnerId != parentId)) continue;
                    if (action.ExecutionState != PotentialAction.EExecutionState.Valid || action.IsAutoExecutable() || !action.MatchesInput(id, interaction)) continue;
                    Execute(action, agentId);
                    return true;
                }
            }
            return false;
        }

        private static void Execute(PotentialAction action, int agentId)
        {
            var variables = action.GetVariableGroup(false);
            if (NetworkState.IsOnlineCoopClient) ClientNetworking.Instance.SetActionRequest(agentId, action);
            else LogicSystem.Execute(action.SourceGUID, action.OwnerId, agentId, variables);
        }

        [Restores("Core.Actors.Modules.ActionTargetModule/Component", "TryTriggerFailEvent")]
        public static void Fail(ref ActionTargetModule.Component self, int agentId, PotentialAction action, Guid id, IInputInteraction interaction)
        {
            string name = string.Empty;
            int failure = 0;
            if (GlobalVars_Logic.IsValidPickupAction(action, out int storageId) && GlobalVariableManager.Get<GlobalVars_Logic>().PickupArchetypes.Contains(action.Archetype))
                name = "PICKUP_FAILED";
            else if (GlobalVars_Logic.IsStoreAction(action, out storageId))
            {
                name = "STORE_FAILED";
                failure = 1;
            }
            if (!string.IsNullOrEmpty(name) && !action.IsAutoExecutable() && action.MatchesInput(id, interaction))
                GameEvent_ActorAction.Trigger(name, agentId, action.OwnerId, storageId, failure);
        }
    }
}
