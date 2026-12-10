using Core.Actors;
using Core.Actors.ActionStage;
using Core.Emotes;
using Core.Events;
using Core.Managers;

namespace GGT.Recovery.States
{
    public static class RestoredTownEmoteActionsCodex
    {
        [Restores("Core.Emotes.PlayerPingEmote", "Trigger")]
        public static void Ping(PlayerPingEmote self, int actorId)
        {
            GlobalEvents.OnPingLocation?.Invoke(actorId);
        }

        [Restores("Core.Emotes.LocateEmergencyEmote", "Trigger")]
        public static void Locate(LocateEmergencyEmote self, int actorId)
        {
            GlobalEvents.OnLocateEmergency?.Invoke();
        }

        [Restores("Core.Emotes.LocateEmergencyEmote", "CanPerform")]
        public static bool HasEmergency(LocateEmergencyEmote self, int actorId)
        {
            return SingletonManager<ActorManager>.Instance.m_emergencies.Count > 0;
        }

        [Restores("Core.Emotes.PlayerEmoteSO", "CanPerform")]
        public static bool CanPerform(PlayerEmoteSO self, int actorId)
        {
            return !EmoteProviderModule.Component.EmoteIsLocked(self);
        }
    }
}
