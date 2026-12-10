using System.Collections.Generic;
using Core.Achievements;
using Core.Actors;
using Core.Common;
using Core.Conditions;
using Core.Equations;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Player;
using UnityEngine;
using E = Core.Achievements.AchievementStatUnlock.ECode;
using S = Core.Common.ScriptableObjectWithGUID;

namespace GGT.Recovery.States {
    // AchievementStats (ISIL AchievementStats.txt): the per-target achievement counters.
    //
    //   AddValue(..., ECode, ScriptableObjectWithGUID, count)  host only: adds to m_actorTypeStats[code][target], fires
    //       the code's listeners and (host) OnStatTypeAdd, which reaches NETWORK_OnStatTypeAdd on every machine.
    //   NETWORK_OnStatTypeAdd / Set  clients mirror the total; then AchievementModule.Component.TryProcessAchievementStat
    //       runs for the player (or every player when a_playerId <= 0), which unlocks the achievements.
    // The other AddValue overloads resolve the stat codes and the target type and end in the one above.
    // Serialize (save data, 888 lines) and its <>c__DisplayClass lambdas are not restored.
    public static class RestoredActorEventStats {
        const string T = "AchievementStats";

        [Restores(T, "Clear")]
        public static void Clear(AchievementStats self) {
            AchievementStats.__f_m_lastPlayerStats(self).Clear();
            AchievementStats.__f_m_actorTypeStats(self).Clear();
            AchievementStats.__f_m_listeners(self).Clear();
        }

        [Restores(T, "OnGameStart")]
        public static void OnGameStart(AchievementStats self) {
            AchievementStats.__f_OnStatTypeAdd(self).AddListener(self.NETWORK_OnStatTypeAdd);
            AchievementStats.__f_OnStatTypeSet(self).AddListener(self.NETWORK_OnStatTypeSet);
        }

        [Restores(T, "OnGameEnd")]
        public static void OnGameEnd(AchievementStats self) {
            AchievementStats.__f_m_lastPlayerStats(self).Clear();
            AchievementStats.__f_m_actorTypeStats(self).Clear();
            AchievementStats.__f_m_listeners(self).Clear();
            AchievementStats.__f_OnStatTypeAdd(self).RemoveListener(self.NETWORK_OnStatTypeAdd);
            AchievementStats.__f_OnStatTypeSet(self).RemoveListener(self.NETWORK_OnStatTypeSet);
        }

        [Restores(T, "AddValue")]
        public static void AddValue(AchievementStats self, int a_playerId, AchievementStatSO a_stat, int a_targetId, int a_count) {
            if (SingletonManager<RuntimeManager>.Instance.RuntimeState != RuntimeManager.ERuntimeState.Ready)
                return;
            if (a_stat.StatUnlock.Code != E.NONE)
                self.AddValue(a_playerId, a_stat.StatUnlock.Code, a_targetId, a_count);
        }

        [Restores(T, "AddValue")]
        public static void AddValue(AchievementStats self, int a_playerId, AchievementSO a_stat, int a_targetId, int a_count) {
            if (SingletonManager<RuntimeManager>.Instance.RuntimeState != RuntimeManager.ERuntimeState.Ready)
                return;
            AchievementStatUnlock[] unlocks = a_stat.StatUnlocks;
            for (int i = 0; i < unlocks.Length; i++) {
                if (unlocks[i].Code != E.NONE)
                    self.AddValue(a_playerId, unlocks[i].Code, a_targetId, a_count);
            }
        }

        [Restores(T, "AddValue")]
        public static void AddValue(AchievementStats self, int a_playerId, AchievementSO a_stat, S a_actorType, int a_count) {
            if (SingletonManager<RuntimeManager>.Instance.RuntimeState != RuntimeManager.ERuntimeState.Ready)
                return;
            if (a_actorType == null)
                a_actorType = SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayer.ActorType;
            AchievementStatUnlock[] unlocks = a_stat.StatUnlocks;
            for (int i = 0; i < unlocks.Length; i++) {
                if (unlocks[i].Code != E.NONE)
                    self.AddValue(a_playerId, unlocks[i].Code, a_actorType, a_count);
            }
        }

        // The target actor's type, or the local primary player's type when there is no (valid) target.
        [Restores(T, "AddValue")]
        public static void AddValue(AchievementStats self, int a_playerId, E a_id, int a_targetId, int a_count) {
            if (SingletonManager<RuntimeManager>.Instance.RuntimeState != RuntimeManager.ERuntimeState.Ready)
                return;
            ActorType type = null;
            if (a_targetId > 0)
                type = SingletonManager<ActorManager>.Instance.GetActorType(a_targetId);
            if (type == null)
                type = SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayer.ActorType;
            self.AddValue(a_playerId, a_id, type, a_count);
        }

        [Restores(T, "AddValue")]
        public static void AddValue(AchievementStats self, int a_playerId, E a_id, S a_actorType, int a_count) {
            if (SingletonManager<RuntimeManager>.Instance.RuntimeState != RuntimeManager.ERuntimeState.Ready)
                return;
            if (!NetworkState.IsHostMachine) {
                Debug.Log(string.Format("#Achievements# Attemping to add achievement value on client: {0}", a_id));
                return;
            }
            Dictionary<E, Dictionary<S, int>> stats = AchievementStats.__f_m_actorTypeStats(self);
            if (!stats.TryGetValue(a_id, out Dictionary<S, int> values)) {
                values = new Dictionary<S, int>();
                stats[a_id] = values;
            }
            int total = (values.TryGetValue(a_actorType, out int current) ? current : 0) + a_count;
            values[a_actorType] = total;
            if (AchievementStats.__f_m_listeners(self).TryGetValue(a_id, out var callback))
                callback.Invoke(a_id);
            if (NetworkState.IsHostMachine)
                AchievementStats.__f_OnStatTypeAdd(self)?.Invoke(a_playerId, a_id, a_actorType, a_count, total);
        }

        [Restores(T, "NETWORK_OnStatTypeAdd")]
        public static void NETWORK_OnStatTypeAdd(AchievementStats self, int a_playerId, E a_key, S a_type, int a_change, int a_total) =>
            OnStatType(self, a_playerId, a_key, a_type, a_change, a_total, false);

        [Restores(T, "NETWORK_OnStatTypeSet")]
        public static void NETWORK_OnStatTypeSet(AchievementStats self, int a_playerId, E a_key, S a_type, int a_playerValue, int a_total) =>
            OnStatType(self, a_playerId, a_key, a_type, a_playerValue, a_total, true);

        // Shared body of the two NETWORK_ handlers (native has two identical copies that differ only in a_isSet).
        static void OnStatType(AchievementStats self, int a_playerId, E a_key, S a_type, int a_value, int a_total, bool a_isSet) {
            if (a_key == E.NONE)
                return;
            if (!NetworkState.IsHostMachine) {
                AchievementStats.__f_m_actorTypeStats(self).TryAdd(a_key, new Dictionary<S, int>());
                AchievementStats.__f_m_actorTypeStats(self)[a_key][a_type] = a_total;
            }
            if (a_playerId > 0) {
                if (NetworkState.IsOnlineCoopHost || SingletonManager<PlayerManager>.Instance.IsLocalPlayer(a_playerId))
                    AchievementModule.Component.TryProcessAchievementStat(a_playerId, a_key, a_type, a_value, a_isSet);
                return;
            }
            if (NetworkState.IsHostMachine) {
                foreach (int actorId in SingletonManager<PlayerManager>.Instance.ActiveActorIds)
                    AchievementModule.Component.TryProcessAchievementStat(actorId, a_key, a_type, a_value, a_isSet);
            } else {
                foreach (PlayerWrapper_Local wrapper in SingletonManager<PlayerManager>.Instance.m_localPlayers.Values)
                    AchievementModule.Component.TryProcessAchievementStat(wrapper.ActorId, a_key, a_type, a_value, a_isSet);
            }
        }

        [Restores("AchievementStats/AchievementTypeSerializer", ".ctor")]
        public static void TypeSerializer_Ctor(AchievementStats.AchievementTypeSerializer self) {
        }
    }

    // Core.Equations.EquationSO (ISIL EquationSO.txt).
    public static class RestoredActorEventEquation {
        const string T = "Core.Equations.EquationSO";

        [Restores(T, ".ctor")]
        public static void Ctor(EquationSO self) {
            self.Collection = new EquationCollection();
        }

        // Evaluated for agent 1 / owner 1 with a pooled state.
        [Restores(T, "Evaluate")]
        public static float Evaluate(EquationSO self) {
            using (UnityEngine.Pool.GenericPool<ConditionElement.StateData>.Get(out ConditionElement.StateData state)) {
                state.Set(1, 1);
                return self.Collection.Group.Evaluate(state, false);
            }
        }

        [Restores(T, "Evaluate")]
        public static float Evaluate(EquationSO self, ConditionElement.StateData a_stateData, bool a_debug) =>
            self.Collection.Group.Evaluate(a_stateData, a_debug);
    }
}
