using Core.Actors.Modules;
using Core.Managers.Common;
using Core.Networking;
using Core.Player;
using Core.Saving;
using Core.States;
using Core.UI;
using Position = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States
{
    public static class RestoredTownExitAutosaveCodex
    {
        private const string Target = "Core.Saving.LoadSaveManager";

        [Restores(Target, "CanAutoSave")]
        public static bool CanAutoSave(LoadSaveManager self)
        {
            if (!self.IsSaveEnabled || NetworkState.IsOnlineCoopClient || !PlayerManager.Instance.IsPlayer1Local())
                return false;
            var state = GameManager.Instance.StateMachine.CurrentState;
            if ((!UIManager.Instance.CanPause && !(state is GameState_Run_Out)) || state is GameState_Cinematic)
                return false;
            var players = PlayerManager.Instance;
            if (ReferenceEquals(players.m_localPrimaryPlayer, null)) return false;
            return !DialogueModule.Component.Components.TryGet(players.LocalPrimaryPlayer.Id, out var dialogue) || dialogue.OwnerId <= 0;
        }

        [Restores(Target, "UpdateCanDoOnExitAutoSave")]
        public static void UpdateExitFlag(LoadSaveManager self)
        {
            if (self.m_saveOnExit || !(GameManager.Instance.StateMachine.CurrentState is GameState_Run)) return;
            foreach (var actorId in PlayerManager.Instance.ActiveActorIds)
            {
                if (!Position.Components.TryGet(actorId, out var position)) continue;
                var current = Position.__f_m_levelPosition(ref position);
                if (!self.m_cachedStartPlayerPositions.TryGetValue(actorId, out var start))
                {
                    self.m_cachedStartPlayerPositions.Add(actorId, current);
                    continue;
                }
                if (start.Level != current.Level)
                {
                    self.m_saveOnExit = true;
                    return;
                }
                var origin = start.WorldPosition;
                var destination = current.WorldPosition;
                float dx = origin.x - destination.x;
                float dz = origin.z - destination.z;
                if (dx * dx + dz * dz > LoadSaveManager.s_autoSaveMinPlayerMoveDistanceSq)
                {
                    self.m_saveOnExit = true;
                    return;
                }
            }
        }

        [Restores(Target, "CanDoOnExitAutoSave")]
        public static bool CanSaveOnExit(LoadSaveManager self)
        {
            self.UpdateCanDoOnExitAutoSave();
            return self.m_saveOnExit;
        }

        [Restores(Target, "OnExitAutoSave")]
        public static int SaveOnExit(LoadSaveManager self, bool force)
        {
            if (self.IsSaveEnabled && self.CanAutoSave() && self.CanDoOnExitAutoSave())
                return self.AutosaveInternal(force);
            return -1;
        }
    }
}
