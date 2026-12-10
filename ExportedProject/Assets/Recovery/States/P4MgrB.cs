using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Assets;
using Core.Cameras;
using Core.Debugging;
using Core.GameData;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Options;
using Core.Platform;
using Core.Serialization;
using Core.Player;
using Core.States;
using Core.UI;
using Core.UI.Menus.Loading;
using Core.UI.Menus.OverlayFX;
using Core.UI.Menus.SignIn;
using Core.UI.Menus.WhatsNew;
using Core.UI.PlayerModules;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States {
    // Pass par4, area "mgr": the remaining members of the game states (Core.States.GameState_*).
    // Translated from native code (Recovery/isil-annotated/GameState_*.txt, disassembly sections included).
    public static class P4MgrB {
        // ==== GameState_FrontEnd ===================================================================
        // SKU.ShowDataCollection && Options.GetOption(analytics_prompted, 0) != 1
        [Restores("Core.States.GameState_FrontEnd", "get_ShouldDisplayDataCollection")]
        public static bool FrontEnd_get_ShouldDisplayDataCollection(GameState_FrontEnd self) {
            if (!SingletonManager<GameManager>.Instance.SKU.ShowDataCollection) return false;
            return GameOptions.Options.GetOption(EOptionsKeys.analytics_prompted, 0) != 1;
        }

        // ==== GameState_Load_Multiplayer ===========================================================
        [Restores("Core.States.GameState_Load_Multiplayer", "OnEnterState")]
        public static void LoadMP_OnEnterState(GameState_Load_Multiplayer self, IState a_fromState) {
            SingletonManager<UIManager>.Instance.Open<UIMenu_Loading_Network>(null, ELocalPlayerId.None);
            self.CheckLoadState();
        }

        // Inlined UIManager.CloseTopInstance<T>(None): the primary stack closes its top UIMenu_Loading_Network.
        [Restores("Core.States.GameState_Load_Multiplayer", "OnExitState")]
        public static void LoadMP_OnExitState(GameState_Load_Multiplayer self, IState a_toState) {
            SingletonManager<UIManager>.Instance.m_primaryStack.CloseTopInstance<UIMenu_Loading_Network>();
        }

        [Restores("Core.States.GameState_Load_Multiplayer", "DoUpdate")]
        public static void LoadMP_DoUpdate(GameState_Load_Multiplayer self, float a_deltaTime) {
            self.CheckLoadState();
        }

        // Once the local primary player has an actor id and that actor exists, continue into Run_In.
        [Restores("Core.States.GameState_Load_Multiplayer", "CheckLoadState")]
        public static void LoadMP_CheckLoadState(GameState_Load_Multiplayer self) {
            if (SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayerWrapper.ActorId <= 0) return;
            ActorManager actors = SingletonManager<ActorManager>.Instance;
            if (!actors.HasActor(SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayerWrapper.ActorId, true)) return;
            SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_Run_In>();
        }

        // ==== GameState_Load_Multiplayer_Disconnecting =============================================
        [Restores("Core.States.GameState_Load_Multiplayer_Disconnecting", "OnEnterState")]
        public static void Disconnecting_OnEnterState(GameState_Load_Multiplayer_Disconnecting self, IState a_fromState) {
            if (NetworkState.IsOnlineCoopClient
                && SingletonManager<ClientNetworking>.Instance.m_connectionState != ConnectionState.CONNECTED
                && SingletonManager<ClientNetworking>.Instance.m_connectionState != ConnectionState.NONE) return;
            self.FrontEnd();
        }

        [Restores("Core.States.GameState_Load_Multiplayer_Disconnecting", "FrontEnd")]
        public static void Disconnecting_FrontEnd(GameState_Load_Multiplayer_Disconnecting self) {
            SingletonManager<GameManager>.Instance.OnGameExit();
            SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_FrontEnd>();
        }

        [Restores("Core.States.GameState_Load_Multiplayer_Disconnecting", "DoUpdate")]
        public static void Disconnecting_DoUpdate(GameState_Load_Multiplayer_Disconnecting self, float a_deltaTime) {
            if (NetworkState.IsOnlineCoopClient
                && SingletonManager<ClientNetworking>.Instance.m_connectionState != ConnectionState.DISCONNECTED) return;
            self.FrontEnd();
        }

        // ==== GameState_SignIn =====================================================================
        [Restores("Core.States.GameState_SignIn", "OnEnterState")]
        public static void SignIn_OnEnterState(GameState_SignIn self, IState a_fromState) {
            self.m_signInMenu = IUIStack.OpenPrimary<UIMenu_SignIn>(null);
        }

        [Restores("Core.States.GameState_SignIn", "OnExitState")]
        public static void SignIn_OnExitState(GameState_SignIn self, IState a_toState) {
            // approx: inlined UIManager.Close (stack.CloseMenuInternal(GetLayer(menu.m_layer), menu); RecalculateVisibility(); m_closedThisFrame = true)
            SingletonManager<UIManager>.Instance.Close(self.m_signInMenu);
        }

        // ==== GameState_WhatsNew ===================================================================
        [Restores("Core.States.GameState_WhatsNew", "OnEnterState")]
        public static void WhatsNew_OnEnterState(GameState_WhatsNew self, IState a_fromState) {
            self.m_state = GameState_WhatsNew.EState.Requested;
        }

        [Restores("Core.States.GameState_WhatsNew", "OnExitState")]
        public static void WhatsNew_OnExitState(GameState_WhatsNew self, IState a_toState) {
            if (WhatsNewSO.s_isDirty) {
                WhatsNewSO.SaveWhatsNewSeenState();
                WhatsNewSO.s_isDirty = false;
            }
            self.m_state = GameState_WhatsNew.EState.NONE;
            // inlined UIManager.CloseTopInstance<T>(None)
            SingletonManager<UIManager>.Instance.m_primaryStack.CloseTopInstance<UIMenu_WhatsNew>();
        }

        // Waits for the primary camera blend to end, then drops the fade overlay and opens the what's-new menu.
        [Restores("Core.States.GameState_WhatsNew", "DoUpdate")]
        public static void WhatsNew_DoUpdate(GameState_WhatsNew self, float a_deltaTime) {
            if (self.m_state != GameState_WhatsNew.EState.Requested) return;
            PlayerCameraSolver solver = SingletonManager<CameraManager>.Instance.PrimaryCamera.Solver;
            if (PlayerCameraSolver.__f_m_blend(solver).IsBlending) return;
            UIVisualBase fade = UIMenu_OverlayFX.Instance.m_fade;
            fade.m_outOverride = 1f;
            fade.Deactivate(true);
            IUIStack.OpenPrimary<UIMenu_WhatsNew>(null);
            self.m_state = GameState_WhatsNew.EState.Active;
        }

        // ==== GameState_Run ========================================================================
        // Entering Run is redirected to: Cinematic while a cinematic is queued, WhatsNew when the active world has an
        // unseen what's-new entry, Run_Out when the platform holds a pending join request.
        [Restores("Core.States.GameState_Run", "ShouldRedirectState")]
        public static bool Run_ShouldRedirectState(GameState_Run self, IState a_fromState, out IState a_redirectedState) {
            WhatsNewSO whatsNew = null;
            CinematicManager cinematics = SingletonManager<CinematicManager>.Instance;
            if (cinematics.m_queuedCinematics.Count > 0) {
                a_redirectedState = SingletonManager<GameManager>.Instance.StateMachine.GetState<GameState_Cinematic>();
                return true;
            }
            WorldData world = GameModeData.Instance.__f_m_activeWorldData(SingletonManager<GameDataManager>.Instance.m_worldInstanceData);
            if (world
                && GameModeData.Instance.__f_m_activeWorldData(SingletonManager<GameDataManager>.Instance.m_worldInstanceData).TryGetWhatsNew(out whatsNew, false)) {
                a_redirectedState = SingletonManager<GameManager>.Instance.StateMachine.GetState<GameState_WhatsNew>();
                return true;
            }
            IInvitePlatform invite = PlatformController.__f_m_platform(Singleton<PlatformController>.Instance) as IInvitePlatform;
            if (invite != null && invite.HasPendingJoinRequest) {
                a_redirectedState = SingletonManager<GameManager>.Instance.StateMachine.GetState<GameState_Run_Out>();
                return true;
            }
            a_redirectedState = null;
            return false;
        }

        [Restores("Core.States.GameState_Run", "INPUT_TakeScreenshot")]
        public static bool Run_INPUT_TakeScreenshot(GameState_Run self, InputAction.CallbackContext a_context) {
            if (!a_context.performed) return false;
            SingletonManager<DebugManager>.Instance.TakeScreenshot(1, true);
            return true;
        }

        // ==== GameState_Run_In =====================================================================
        // Every tutorial world of the SKU's game modes becomes the active mode (the last one wins) and the
        // "continue to the game afterwards" flag is raised.
        [Restores("Core.States.GameState_Run_In", "LoadPreGameTutorial")]
        public static void RunIn_LoadPreGameTutorial() {
            WorldData[] worlds = SingletonManager<GameManager>.Instance.SKU.AvailableGameModes.m_availableWorlds;
            for (int i = 0; i < worlds.Length; i++) {
                WorldData world = worlds[i];
                if (!world.m_isTutorial) continue;
                GameState_Run_In.__bf_ContinueToGameAfterTutorial() = true;
                GameState_Run_In.GetActiveGameMode().SetMode(world);
            }
        }

        [Restores("Core.States.GameState_Run_In", "ClearPendingPostTutorialTransition")]
        public static void RunIn_ClearPendingPostTutorialTransition() {
            GameState_Run_In.__bf_ContinueToGameAfterTutorial() = false;
        }

        // Client side of a multiplayer load: every replicated actor is told it has loaded at its position, the local
        // player actor is located (wrapper id, else id 1) and the run-in setup continues on that actor's level.
        [Restores("Core.States.GameState_Run_In", "LoadMultiplayerGame")]
        public static void RunIn_LoadMultiplayerGame(GameState_Run_In self) {
            Actor playerActor = null;
            WorldData world = SingletonManager<RuntimeManager>.Instance.LoadingWorld;
            self.m_isNewGame = false;
            foreach (KeyValuePair<int, Actor> entry in SingletonManager<ActorManager>.Instance.m_actors) {
                if (PositionModule.Component.Components.TryGet(entry.Key, out PositionModule.Component position))
                    Actor.__f_m_actorType(entry.Value).OnLoadedInternal(entry.Key, PositionModule.Component.__f_m_levelPosition(ref position));
            }
            int localId = SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayerWrapper.ActorId;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(localId, out playerActor)
                && !SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(1, out playerActor))
                throw new Exception("Unable to find player actor.  Oh dear");
            SingletonManager<PlayerManager>.Instance.TryAssignPrimaryPlayer();
            PositionModule.Component.Components.TryGet(Actor.__f_m_id(playerActor), out PositionModule.Component playerPosition);
            self.OnSetupComplete(
                PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref playerPosition)),
                world, false);
            Singleton<SerializationManager>.Instance.Clear();
            if (NetworkState.IsOnlineCoopClient) SingletonManager<ClientNetworking>.Instance.UpdateInitAnimStates();
        }

        // Offline only: more than one player actor in the loaded town means the extra players must be resolved.
        [Restores("Core.States.GameState_Run_In", "TryResolveMP")]
        public static bool RunIn_TryResolveMP(GameState_Run_In self) {
            HashSet<int> players = null;
            if (NetworkState.IsOnlineCoop) return false;
            PlayerActorType playerType = SingletonManager<AssetManager>.Instance.GetAssetWithName<PlayerActorType>("ActorType_Player", false);
            if (!SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(playerType, out players)) return false;
            return players.Count > 1;
        }

        // Stores and removes every player actor except the primary one (id 1), then re-arms player 1's action map.
        [Restores("Core.States.GameState_Run_In", "BeginResolvePlayers")]
        public static void RunIn_BeginResolvePlayers(GameState_Run_In self) {
            using (ThreadSafeListPool<int>.Get(out List<int> ids)) {
                PlayerActorType playerType = SingletonManager<AssetManager>.Instance.GetAssetWithName<PlayerActorType>("ActorType_Player", false);
                ids.AddRange(SingletonManager<ActorManager>.Instance.m_actorsByType[playerType]);
                for (int i = 0; i < ids.Count; i++) {
                    int id = ids[i];
                    if (id == 1) continue;
                    StoredPlayerActorType.TryStorePlayer(id, out int bagActor, true);
                    PlayerManager.BootPlayer(id);
                    SingletonManager<ActorManager>.Instance.DestroyActor(id, true);
                }
                if (ActionMapModule.Component.Components.TryGet(1, out ActionMapModule.Component actionMap)) {
                    // approx: inlined ActionMapModule.Component.SetActiveAsPending (pending map/id = active map info)
                    actionMap.SetActiveAsPending();
                    actionMap.Commit(true);
                }
            }
        }
    }
}
