using Core.Actors.Modules;
using Core.Actors.Transitions;
using Core.Conditions;

namespace GGT.Recovery.States
{
    public static class RestoredTransitionEnabledConditionCodex
    {
        [Restores("Core.Actors.Transitions.ConditionElement_IsTransitionEnabled", "EvaluateInternal")]
        public static bool Evaluate(ConditionElement_IsTransitionEnabled self, ConditionElement.StateData state)
        {
            int owner = state.Owner;
            bool checkTargets = ConditionElement_IsTransitionEnabled.__f_m_checkTargets(self);
            return TransitionModule.Component.IsTransitionActive(owner, checkTargets);
        }
    }
}
