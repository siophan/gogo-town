using System;
using System.Collections.Generic;
using Core.Input;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Options;
using Core.Player;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.Input {
    // Core.Player.PlayerManager: local player creation, translated from native code
    // (Recovery/isil-annotated/PlayerManager.txt). These replace the earlier reflection adapters,
    // which built the wrapper by hand and never called PlayerWrapperBase.Init / PostInitInternal.
    public static class RestoredPlayerManager {
        [Restores("Core.Player.PlayerManager", ".ctor")]
        public static void Ctor(PlayerManager self) {
            self.m_pingSelfMatInstPerPlayer = new Dictionary<int, Material[]>();
            self.m_pingDirectionMatInstPerPlayer = new Dictionary<int, Material[]>();
            self.m_allWrappers = new List<PlayerWrapperBase>();
            self.m_players = new Dictionary<int, PlayerWrapperBase>();
            self.m_localPlayers = new Dictionary<ELocalPlayerId, PlayerWrapper_Local>();
            self.LocalPlayerIds = new List<ELocalPlayerId>();
            self.ActiveActorIds = new List<int>();
            self.ActiveLocalActors = new List<PlayerWrapper_Local>();
            self.m_pendingPlayerRemoves = new HashSet<int>();
            self.OnLocalPlayerLeft = new Callback<ELocalPlayerId>();
            self.OnLocalPlayerJoined = new Callback<ELocalPlayerId>();
            self.OnPlayerLeft = new Callback<int>();
            self.OnPlayerLeaving = new Callback<PlayerWrapperBase>();
            self.OnPlayerJoined = new Callback<int>();
            self.OnPlayerRequestSent = new Callback();
            self.OnPlayerInfoUpdated = new Callback<int>();
        }

        [Restores("Core.Player.PlayerManager", "PostInitInternal")]
        public static void PostInitInternal(PlayerManager self) {
            if (PlayerManager.__bf_LocalPrimaryPlayerWrapper(self) == null) throw new Exception("Primary player wrapper should be ready!?");
            self.LocalPlayerCreated(PlayerManager.__bf_LocalPrimaryPlayerWrapper(self));
        }

        // Called twice for the primary player: first from InputManager when PlayerInput joins
        // (registers the wrapper), then from PostInitInternal (initialises it).
        [Restores("Core.Player.PlayerManager", "LocalPlayerCreated")]
        public static void LocalPlayerCreated(PlayerManager self, PlayerWrapper_Local a_wrapper) {
            if (PlayerManager.__bf_LocalPrimaryPlayerWrapper(self) == null) {
                PlayerManager.__bf_LocalPrimaryPlayerWrapper(self) = a_wrapper;
                self.m_hostPlayerWrapper = a_wrapper;
                self.RegisterLocalPlayer(a_wrapper, ELocalPlayerId.Primary);
                return;
            }
            self.m_allWrappers.Add(a_wrapper);
            bool isPrimary = PlayerManager.__bf_LocalPrimaryPlayerWrapper(self) == a_wrapper;
            if (!isPrimary) self.RegisterLocalPlayer(a_wrapper, self.GetNextLocalId());
            self.AnalyticsUpdateNumPlayers();
            a_wrapper.Init();
            a_wrapper.m_identity.TrySetFromLocalID(PlayerWrapper_Local.__bf_LocalId(a_wrapper));
            if (PlayerManager.__bf_LocalPrimaryPlayerWrapper(self) == a_wrapper) {
                var input = SingletonManager<InputManager>.Instance;
                input.GenerateCompositeLookup();
                if (PlayerManager.__bf_LocalPrimaryPlayerWrapper(SingletonManager<PlayerManager>.Instance) != null) {
                    input.DoInvertAB();
                    GameOptions.RefreshAllOptions?.Invoke();
                }
                input.ApplyBindings();
                a_wrapper.PostInitInternal();
                a_wrapper.OnPlayerResolved?.Invoke();
                return;
            }
            SingletonManager<InputManager>.Instance.ApplyBindingsForPlayer(a_wrapper);
            PlayerWrapper_Local.__bf_PlayerInput(a_wrapper).neverAutoSwitchControlSchemes = true;
            // NOT RESTORED: once the runtime is Ready and the player has no actor yet, the native
            // code either calls AddPlayerToGame(a_wrapper) or, as a network client, asks the host
            // through ClientNetworking.RequestCreatePlayer and raises OnPlayerRequestSent.
            Debug.LogWarning("[Recovery] PlayerManager.LocalPlayerCreated: secondary-player actor creation is not restored.");
        }

        [Restores("Core.Player.PlayerManager", "OnGameStart")]
        public static void OnGameStart(PlayerManager self, bool a_isNewGame) {
            self.__base_OnGameStart(a_isNewGame);
            foreach (var wrapper in self.m_players.Values) wrapper.OnGameReady();
            if (self.m_enableQuickCoopOnStart) self.EnableQuickCoop();
        }

        [Restores("Core.Player.PlayerManager", "RegisterLocalPlayer")]
        public static void RegisterLocalPlayer(PlayerManager self, PlayerWrapper_Local a_wrapper, ELocalPlayerId a_id) {
            if (self.m_localPlayers.ContainsKey(a_id)) throw new Exception(string.Format("Already have a local player registered with {0}", a_id));
            PlayerWrapper_Local.__bf_LocalId(a_wrapper) = a_id;
            self.m_localPlayers[a_id] = a_wrapper;
            self.LocalPlayerIds.Add(a_id);
        }
    }
}
