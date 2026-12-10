using Core.States;

namespace GGT.Recovery.States
{
    public static class RestoredTownProfileEntryCodex
    {
        private const string State = "Core.States.GameState_TownProfileInit";

        [Restores(State, "EVENT_OnActiveProfileLoaded")]
        public static void ProfileLoaded(GameState_TownProfileInit self)
        {
            self.OnComplete();
        }

        [Restores(State, "OnComplete")]
        public static void Complete(GameState_TownProfileInit self)
        {
            self.Parent.SetState<GameState_FrontEnd>();
        }
    }
}
