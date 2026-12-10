using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Cinematics;
using Core.Debugging;
using Core.Managers.Common;
using Core.Sim.Systems;

namespace GGT.Recovery.States
{
    public static class RestoredCinematicExecuteLogicCodex
    {
        private const string Target = "Core.Cinematics.CinematicEvent_ExecuteLogic";

        [Restores(Target, "InternalTriggerEvent")]
        public static bool Trigger(CinematicEvent_ExecuteLogic self)
        {
            self.m_logicId = 0;
            Actor owner = ActorManager.Instance.GetFirstActorOfType(self.OwnerActorType);
            Actor agent = ActorManager.Instance.GetFirstActorOfType(self.AgentActorType);
            if (owner == null || agent == null)
            {
                Log.Error(LogFilters.Cinematic, string.Format(
                    "CinematicEvent_ExecuteLogic: No actors found matching {0} and {1}",
                    self.OwnerActorType, self.AgentActorType), null);
                return true;
            }

            if (Actor.HasChild<LogicActorType>(owner.Id, out Actor runningLogic))
            {
                if (!LogicSystem.CanInterrupt(owner.Id))
                {
                    Log.Error(string.Format("{0} already has running logic!!!", owner), null);
                    return false;
                }
                LogicSystem.TerminateAll(owner.Id, true, true);
            }

            if (!LogicSystem.TryTerminateWithOwner(owner.Id, true))
            {
                Log.Error(string.Format(
                    "{0} unable to terminate actors interacting with {1}", owner, owner.Id), null);
                return false;
            }

            self.m_logicId = LogicSystem.Execute(0, owner.Id, agent.Id, self.Logic.VariableGroup);
            if (self.m_logicId <= 0)
            {
                Log.Error(string.Format("Error executing logic on {0}, (Agent: {1})",
                    owner.Id, agent.Id), null);
            }

            if (ScheduleModule.Component.Components.TryGet(owner.Id, out ScheduleModule.Component schedule))
            {
                schedule.ActiveLogicId = self.m_logicId;
                ScheduleModule.Component.Components.Commit(schedule, true);
            }
            return false;
        }

        [Restores(Target, "Tick")]
        public static bool Tick(CinematicEvent_ExecuteLogic self, float deltaTime)
        {
            if (self.m_logicId <= 0)
                return true;
            return !LogicComponent.Components.Has(self.m_logicId);
        }

        [Restores(Target, "OnEventComplete")]
        public static void Complete(CinematicEvent_ExecuteLogic self)
        {
            Actor owner = ActorManager.Instance.GetFirstActorOfType(self.OwnerActorType);
            if (ScheduleModule.Component.Components.TryGet(owner.Id, out ScheduleModule.Component schedule))
            {
                schedule.ActiveLogicId = -1;
                ScheduleModule.Component.Components.Commit(schedule, true);
            }
        }
    }
}
