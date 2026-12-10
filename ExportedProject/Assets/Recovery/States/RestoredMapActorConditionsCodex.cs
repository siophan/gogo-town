using Core.Conditions;using UnityEngine.Pool;
namespace GGT.Recovery.States {public static class RestoredMapActorConditionsCodex {
 [Restores("Core.Conditions.ConditionElement/StateData","Set")]public static void Set(ConditionElement.StateData self,int a_agent,int a_owner){self.Data=null;self.Time=null;self.Agent=a_agent;self.Owner=a_owner;}
 [Restores("Core.Conditions.ConditionElement","Evaluate")]public static bool Evaluate(ConditionElement self,int a_agent,int a_owner){using(GenericPool<ConditionElement.StateData>.Get(out var state)){state.Set(a_agent,a_owner);var value=self.EvaluateInternal(state);return self.Invert?!value:value;}}
}}
