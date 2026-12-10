using System;
using System.Collections.Generic;
using Core.Actors.ActionStage;
using Core.Actors.ActionStage.Conditions;
using Core.Actors.ActionStage.Positions;
using Core.Conditions;
using UnityEngine;
using StageC = Core.Actors.ActionStage.ActionStageActorType.Component;

namespace GGT.Recovery.States {
    // Core.Actors.ActionStage: automatic stage positions and the stage conditions, translated from native code.
    public static class RestoredActionStageB {
        const string AUTO = "Core.Actors.ActionStage.Positions.ActionStagePosition_Automatic";

        // ================================================================ ActionStagePosition_Automatic

        // Facing: index 0 stands on the source, 1 two spacings ahead along the heading, 2 / 3 one spacing ahead and one
        // to the left / right; all but index 0 face the point one spacing ahead. Arc: participants spread over a half
        // circle of radius spacing, facing its centre, shifted back by half a spacing. Positions are relative to the
        // source (added at the end).
        [Restores(AUTO, "GetPosition")]
        public static void Auto_GetPosition(ActionStagePosition_Automatic self, int a_index, int a_totalParticipants, Vector2 a_sourcePosition,
            Vector2 a_sourceHeading, out Vector2 a_position, out Vector2 a_heading) {
            a_position = a_sourcePosition;
            a_heading = a_sourceHeading;
            switch (self.m_mode) {
                case ActionStagePosition_Automatic.EMode.Facing: {
                    if (a_index == 0) return;
                    float s = self.m_spacing;
                    switch (a_index - 1) {
                        case 0:
                            a_position = new Vector2(a_sourceHeading.x * (s + s), a_sourceHeading.y * (s + s));
                            break;
                        case 1:
                            a_position = new Vector2(s * a_sourceHeading.x + s * -a_sourceHeading.y, s * a_sourceHeading.y + s * a_sourceHeading.x);
                            break;
                        case 2:
                            a_position = new Vector2(s * a_sourceHeading.x - s * -a_sourceHeading.y, s * a_sourceHeading.y - s * a_sourceHeading.x);
                            break;
                    }
                    Vector2 toCentre = new Vector2(self.m_spacing * a_heading.x - a_position.x, self.m_spacing * a_heading.y - a_position.y);
                    a_heading = toCentre.normalized;
                    break;
                }
                case ActionStagePosition_Automatic.EMode.Arc: {
                    float angle = 180f / (a_totalParticipants + 1) * Mathf.Deg2Rad * (a_index + 1) + 0f;
                    a_position = new Vector2(Mathf.Cos(angle) * self.m_spacing, Mathf.Sin(angle) * self.m_spacing);
                    a_heading = (Vector2.zero - a_position).normalized;
                    a_position.y -= self.m_spacing * 0.5f;
                    break;
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
            a_position = new Vector2(a_position.x + a_sourcePosition.x, a_position.y + a_sourcePosition.y);
        }

        [Restores(AUTO, ".ctor")]
        public static void Auto_Ctor(ActionStagePosition_Automatic self) { }

        // ================================================================ Conditions

        [Restores("Core.Actors.ActionStage.Conditions.Condition_CanPerformStageAction", "EvaluateInternal")]
        public static bool CanPerform_EvaluateInternal(Condition_CanPerformStageAction self, ConditionElement.StateData a_stateData) {
            if (!StageC.Components.TryGet(a_stateData.Owner, out StageC stageC)) return false;
            switch (Condition_CanPerformStageAction.__f_m_action(self)) {
                case Condition_CanPerformStageAction.EAction.Begin:
                    return ActionStageHelper.CanBeginStage(ref stageC, a_stateData.Agent);
                case Condition_CanPerformStageAction.EAction.End:
                    if (stageC.StagePhase != StageC.EStagePhase.WaitingForPerformers) return false;
                    return ActionStageHelper.TryGetPerformer(ref stageC, a_stateData.Agent, out ActionStagePerformer performer)
                        && performer.Phase == ActionStagePerformer.EPerformerPhase.Ready;
                case Condition_CanPerformStageAction.EAction.Join:
                    return ActionStageHelper.CanJoinStage(ref stageC, a_stateData.Agent);
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.Actors.ActionStage.Conditions.Condition_CanPerformStageAction", ".ctor")]
        public static void CanPerform_Ctor(Condition_CanPerformStageAction self) { }

        [Restores("Core.Actors.ActionStage.Conditions.Condition_IsStageOwner", "EvaluateInternal")]
        public static bool IsOwner_EvaluateInternal(Condition_IsStageOwner self, ConditionElement.StateData a_stateData) {
            int agent = a_stateData.Agent;
            return StageC.Components.TryGet(a_stateData.Owner, out StageC stageC) && stageC.Owner == agent;
        }

        [Restores("Core.Actors.ActionStage.Conditions.Condition_IsStageOwner", ".ctor")]
        public static void IsOwner_Ctor(Condition_IsStageOwner self) { }

        [Restores("Core.Actors.ActionStage.Conditions.Condition_StageExitState", "EvaluateInternal")]
        public static bool ExitState_EvaluateInternal(Condition_StageExitState self, ConditionElement.StateData a_stateData) {
            if (!StageC.Components.TryGet(a_stateData.Owner, out StageC stageC)) return false;
            if (!ActionStageHelper.TryGetPerformer(ref stageC, a_stateData.Agent, out ActionStagePerformer performer)) return false;
            return performer.ExitReason == Condition_StageExitState.__f_m_exitReason(self);
        }

        [Restores("Core.Actors.ActionStage.Conditions.Condition_StageExitState", ".ctor")]
        public static void ExitState_Ctor(Condition_StageExitState self) { }

        [Restores("Core.Actors.ActionStage.Conditions.Condition_StageHasRunningPerformers", "EvaluateInternal")]
        public static bool HasRunning_EvaluateInternal(Condition_StageHasRunningPerformers self, ConditionElement.StateData a_stateData) {
            if (!StageC.Components.TryGet(a_stateData.Owner, out StageC stageC)) return false;
            foreach (ActionStagePerformer performer in stageC.Performers) {
                if (performer.Phase == ActionStagePerformer.EPerformerPhase.Running) return true;
            }
            return false;
        }

        [Restores("Core.Actors.ActionStage.Conditions.Condition_StageHasRunningPerformers", ".ctor")]
        public static void HasRunning_Ctor(Condition_StageHasRunningPerformers self) { }
    }
}
