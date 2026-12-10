using Core.Cameras;
using Core.Cameras.Solvers;
using Core.Player;

namespace GGT.Recovery.States
{
    public static class RestoredDialogueCameraRuntimeCodex
    {
        private const string Type = "Core.Sim.Systems.DialogueSystem";
        private const string DialogueCamera = "DIALOGUE";

        [Restores(Type, "SetCameraTarget")]
        public static void SetTarget(int agentId, int ownerId)
        {
            if (!PlayerManager.Instance.TryGetActorIdToLocalWrapper(agentId, out var wrapper))
                return;
            if (!CameraManager.Instance.TryGetSolver(wrapper.LocalId, out var solver))
                return;
            if (solver.ActiveSolverIs<LookAtCameraSolver>(DialogueCamera, out var active) && active != null)
            {
                LookAtCameraSolver.__f_m_mode(active) = (LookAtCameraSolver.EMode)2;
                active.CameraTarget.SetEntityTarget(ownerId, false);
                return;
            }
            if (solver.TryPushSolver_EaseOrCut(DialogueCamera, out var next) && next is LookAtCameraSolver look)
                look.SetEntityTarget(ownerId, true);
        }

        [Restores(Type, "PopCamera")]
        public static void Pop(int agentId)
        {
            if (!PlayerManager.Instance.TryGetActorIdToLocalWrapper(agentId, out var wrapper))
                return;
            if (CameraManager.Instance.TryGetSolver(wrapper.LocalId, out var solver))
                solver.TryPopSolver_EaseOrCut(DialogueCamera);
        }
    }
}
