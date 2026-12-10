using System;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.GameLogic;
using Core.GameLogic.Variables.Types;

namespace GGT.Recovery.States
{
    public static class RestoredConstructionActorEventCodex
    {
        [Restores("Core.GameEvents.Collections.GameEvent_ActorAction", "GetLogicEvent")]
        public static ILogicEvent GetLogicEvent(ref GameEvent_ActorAction self)
        {
            return new GameEvent_ActorAction.Logic
            {
                SourceActor = new VariableActor.Ref(),
                TargetActor = new VariableActor.Ref(),
                LocationActor = new VariableActor.Ref(),
                Quantity = new VariableInt.Ref()
            };
        }

        [Restores("Core.GameEvents.Collections.GameEvent_ActorAction/Logic", "Create")]
        public static IGameEvent Create<T>(GameEvent_ActorAction.Logic self, T owner)
            where T : ILogicOwner
        {
            var source = IGameEventActor.Resolve(self.SourceActor.GetValue(owner));
            var target = IGameEventActor.Resolve(self.TargetActor.GetValue(owner));
            var location = IGameEventActor.Resolve(self.LocationActor.GetValue(owner));
            int quantity = self.Quantity.GetValue(owner);
            return new GameEvent_ActorAction
            {
                SourceActor = source,
                TargetActor = target,
                LocationActor = location,
                Quantity = quantity
            };
        }

        [Restores("Core.GameEvents.Collections.GameEvent_ActorAction/Logic", "IsValid")]
        public static bool IsValid(GameEvent_ActorAction.Logic self, IGameEvent data,
            Blackboard.Instance blackboard)
        {
            if (data == null)
            {
                throw new NullReferenceException();
            }
            if (!(data is GameEvent_ActorAction actorAction))
            {
                Core.Debugging.Log.Error(string.Format(
                    "Invalid data format.  Got {0}, expected {1}",
                    data.GetType(), typeof(GameEvent_ActorAction)), null);
                return false;
            }
            // Native evaluates all three comparisons, even after a mismatch.
            return ILogicEvent.CheckValue(self.SourceActor, actorAction.SourceActor, blackboard)
                & ILogicEvent.CheckValue(self.TargetActor, actorAction.TargetActor, blackboard)
                & ILogicEvent.CheckValue(self.LocationActor, actorAction.LocationActor, blackboard);
        }

        [Restores("Core.GameEvents.ILogicEvent", "CheckValue")]
        public static bool CheckValue(VariableActor.Ref variable, IGameEventActor actor,
            Blackboard.Instance blackboard)
        {
            if (!variable.CanRead())
            {
                return true;
            }
            int value = variable.GetValue(blackboard);
            return value == actor.Id;
        }
    }
}
