using Core.Actors;
using Core.Cinematics;
using Core.Debugging;
using Core.Managers.Common;
using Core.Visuals;
using Core.Visuals.Types;

namespace GGT.Recovery.States
{
    public static class RestoredCinematicActorVisibilityCodex
    {
        private const string Target = "Core.Cinematics.CinematicEvent_EnableActor";

        [Restores(Target, "InternalTriggerEvent")]
        public static bool Trigger(CinematicEvent_EnableActor step) => step.UpdateEnabledState();

        [Restores(Target, "Tick")]
        public static bool Tick(CinematicEvent_EnableActor step, float deltaTime) => step.UpdateEnabledState();

        [Restores(Target, "UpdateEnabledState")]
        public static bool Update(CinematicEvent_EnableActor step)
        {
            var actor = ActorManager.Instance.GetFirstActorOfType(step.Actor);
            if (actor == null)
            {
                Log.Error(LogFilters.Cinematic,
                    string.Format("CinematicEvent_EnableActor: No actors found matching {0}", step.Actor), null);
                return true;
            }
            if (!VisualManager.Instance.TryGetModule<ActorVisuals>(out var visuals) ||
                !visuals.TryGetVisualForActor(actor.Id, out var visual)) return false;
            ActorVisual.__bf_OverrideLOD(visual) = !step.Enabled;
            visual.gameObject.SetActive(step.Enabled);
            if (step.Enabled) visual.SetActorBind(actor.Id, false);
            return true;
        }
    }
}
