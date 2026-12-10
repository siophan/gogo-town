using System.Collections.Generic;
using Core.Commands;
using Core.Managers.Common;
using Core.Sim;
using Core.Sim.Systems;
using Core.States;
using Unity.Profiling;

namespace GGT.Recovery.States
{
    public static class RestoredDialogueSystemLifecycleCodex
    {
        private const string Target = "Core.Sim.Systems.DialogueSystem";

        [Restores(Target, ".ctor")]
        public static void Construct(DialogueSystem self)
        {
            DialogueSystem.__f_m_lastDialogueEnded(self) = new Dictionary<int, float>();
            // The exported constructor already invokes SimSystem(null); restore the
            // two fields that its native SimSystem("Dialogue") argument determines.
            SimSystem.__bf_Id(self) = "Dialogue";
            self.ProfileMarker = new ProfilerMarker("Dialogue System");
            DialogueSystem.Instance = self;
        }

        [Restores(Target, "ResetSystemInternal")]
        public static void Reset(DialogueSystem self)
        {
            DialogueSystem.__f_m_lastDialogueEnded(self).Clear();
        }

        [Restores(Target, "IsOkToChat")]
        public static bool IsOkToChat(DialogueSystem self, int agentId)
        {
            if (GameManager.Instance.StateMachine.CurrentState is GameState_Cinematic)
                return true;
            DialogueSystem.__f_m_lastDialogueEnded(self).TryGetValue(agentId, out float lastEnd);
            return TimeManager.Instance.AppTime_UnscaledSinceStart - lastEnd > 0.2f;
        }

        [Restores(Target, "EndDialogue")]
        public static void End(DialogueSystem self, int agentId, int ownerId, bool markAsSeen)
        {
            if (!(GameManager.Instance.StateMachine.CurrentState is GameState_Cinematic))
                DialogueSystem.__f_m_lastDialogueEnded(self)[agentId] = TimeManager.Instance.AppTime_UnscaledSinceStart;
            CMD_Dialogue_End.Run(agentId, ownerId, markAsSeen);
        }

        [Restores(Target, "BeginDialogue")]
        public static void Begin(DialogueSystem self, int agentId, int ownerId)
        {
            CMD_Dialogue_Begin.Run(agentId, ownerId);
        }
    }
}
