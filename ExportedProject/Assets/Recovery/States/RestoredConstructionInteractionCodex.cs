using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Conditions;
using Core.Rumble;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredConstructionInteractionCodex
    {
        [Restores("Core.Utils.InteractionUtils", "InteractionCanBeBlocked")]
        public static bool CanBeBlocked(int actorId)
        {
            ActorManager.Instance.m_actors.TryGetValue(actorId, out var actor);
            var type = actor.ActorType;
            return !ReferenceEquals(type, null) && !type.m_tags.Contains(EActorTag.Garbage);
        }

        [Restores("Core.Utils.InteractionUtils", "CellHasBlockers")]
        public static bool HasBlockers(HashSet<int> actors)
        {
            foreach (var id in actors)
            {
                ActorManager.Instance.m_actors.TryGetValue(id, out var actor);
                var type = actor.ActorType;
                if (!ReferenceEquals(type, null) && type.m_tags.Contains(EActorTag.Garbage))
                    return true;
            }
            return false;
        }

        [Restores("Condition_IsBeingMovedInBuildMode", "EvaluateInternal")]
        public static bool IsBeingMoved(Condition_IsBeingMovedInBuildMode self, ConditionElement.StateData state)
        {
            return GhostingModule.Component.Components.TryGet(self.GetTarget(state), out var ghost) && ghost.IsGhostingActive;
        }

        [Restores("ToolInteractionBind", "OnSetBindsInternal")]
        public static void SetToolBinds(ToolInteractionBind self, bool freshlyCreated)
        {
            self.m_lastInteractorToolID = -1;
            self.m_lastInteractorId = -1;
        }

        [Restores("ToolInteractionBind", "OnClearBindsInternal")]
        public static void ClearToolBinds(ToolInteractionBind self)
        {
            if (self.m_lastInteractorId > 0 && self.m_rumble)
            {
                RumbleController.ClearMotorSpeedOverride(self.m_lastInteractorId);
                self.m_rumble = false;
            }
            self.m_lastInteractorToolID = -1;
            self.m_lastInteractorId = -1;
            foreach (var trigger in self.m_onActivateVisTriggers)
                trigger.TriggerStop();
            foreach (var trigger in self.m_onStayVisTriggers)
                trigger.TriggerStop();
        }

        [Restores("Core.Actors.Components.InteractionComponent", "SerializeChild")]
        public static void SerializeInteractions(ref InteractionComponent component, Serializer serializer)
        {
            serializer.AddChildList(14, ref InteractionComponent.__f_m_infoList(ref component), new List<InteractionComponent.Info>());
        }
    }
}
