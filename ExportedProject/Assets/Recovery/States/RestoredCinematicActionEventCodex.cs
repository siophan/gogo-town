using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Cinematics;
using Core.Debugging;
using Core.Player;
using Core.Sim.Systems;

namespace GGT.Recovery.States
{
    public static class RestoredCinematicActionEventCodex
    {
        private const string Target = "Core.Cinematics.CinematicEvent_ExecuteAction";

        [Restores(Target, "InternalTriggerEvent")]
        public static bool Trigger(CinematicEvent_ExecuteAction step)
        {
            step.m_logicId = 0;
            var owners = new List<Actor>();
            ActorManager.Instance.GetActorsOfType(step.ActorType, ref owners, false);
            if (owners.Count == 0)
            {
                Log.Error(LogFilters.Cinematic, string.Format(
                    "CinematicEvent_ExecuteAction: No actors found matching {0}", step.ActorType), null);
                return true;
            }
            var owner = owners[0];
            var player = PlayerManager.Instance.LocalPrimaryPlayer;
            using (PotentialAction.Collection.Get(out var actions))
            {
                if (!ActionsModule.TryGetMappingAction(step.Action, owner.Id,
                    PlayerManager.Instance.LocalPrimaryPlayer.Id, step.ActionMap, ref actions))
                {
                    Log.Error(LogFilters.Cinematic, string.Format(
                        "CinematicEvent_ExecuteAction: No action found for owner:{0}", owner.Id), null);
                    return true;
                }
                for (int i = 0; i < actions.Count; i++)
                {
                    var action = actions[i];
                    var variables = action.GetVariableGroup(false);
                    if (LogicSystem.CanExecute(action.SourceGUID, action.OwnerId, player.Id, variables, out var logic))
                    {
                        step.m_logicId = LogicSystem.Execute(owner.Id, player.Id, logic);
                        return false;
                    }
                    logic.Blackboard?.ReturnToPool();
                }
            }
            return true;
        }

        [Restores(Target, "Tick")]
        public static bool Tick(CinematicEvent_ExecuteAction step, float deltaTime)
        {
            return step.m_logicId <= 0 || !LogicComponent.Components.Has(step.m_logicId);
        }
    }
}
