using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Assets;
using Core.Audio;
using Core.Calendar;
using Core.GameData;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Player;
using Core.Saving;
using Core.Sim;
using Core.States;
using Core.UI;
using Core.UI.Customisation;
using Core.UI.Menus.CoopDividers;
using Core.UI.Menus.FrontEnd;
using Core.UI.Menus.Loading;
using Core.UI.Menus.OverlayFX;
using Core.UI.Menus.Toasts;
using Core.UI.PlayerModules;
using Core.Visuals;
using UnityEngine;
using EPhase = Core.States.GameState_Run_In.EPhase;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.States.GameState_Run_In: the load phases between the front end and the running game.
    // Translated from native code (Recovery/objdis/Run_In_all.txt, llvm-objdump of GameAssembly.dll;
    // DoUpdate's switch jump table is at 0x1808ac8fc). Restoring OnEnterState replaces the Codex
    // visual-only stand-in RecoveryTown.RunIn.
    // NOT RESTORED YET: LoadGame, LoadMultiplayerGame, TryResolveMP (only the new-game path is done).
    public static class RestoredRunIn {
        [Restores("Core.States.GameState_Run_In", "OnEnterState")]
        public static void OnEnterState(GameState_Run_In self, IState a_fromState) {
            SingletonManager<ClientNetworking>.Instance.DeferredDisconnect = false;
            SingletonManager<GameManager>.Instance.m_quitPhase = 0;
            var save = SingletonManager<LoadSaveManager>.Instance;
            save.m_pendingSaveCommit = default;
            if (save.m_saveCommitState == (LoadSaveManager.SaveCommitState)1) save.m_saveCommitState = 0;
            else if (save.m_saveCommitState == (LoadSaveManager.SaveCommitState)3) save.m_saveCommitState = (LoadSaveManager.SaveCommitState)2;
            SingletonManager<UIManager>.Instance.ShowCurtain(-1f);
            self.m_phase = EPhase.Pre;
            self.m_fromState = a_fromState;
            self.m_loadDelay = 0;
        }

        [Restores("Core.States.GameState_Run_In", "OnExitState")]
        public static void OnExitState(GameState_Run_In self, IState a_toState) {
            if (self.m_phase == EPhase.Out) return;
            SingletonManager<UIManager>.Instance.HideCurtain(1f);
            UIMenu_Loading.Close();
            var radio = SingletonManager<AudioManager>.Instance.m_radio;
            radio.FadeOutAndStop(SingletonManager<AudioManager>.Instance.m_musicFadeOutTime);
            SingletonManager<GameManager>.Instance.OnGameExit();
        }

        static int s_lastLoggedPhase = -1;

        [Restores("Core.States.GameState_Run_In", "DoUpdate")]
        public static void DoUpdate(GameState_Run_In self, float a_deltaTime) {
            // Recovery diagnostic: log each phase change so batch-play.log shows where Run_In stalls.
            if ((int)self.m_phase != s_lastLoggedPhase) {
                s_lastLoggedPhase = (int)self.m_phase;
                UnityEngine.Debug.Log("[Recovery] Run_In phase " + self.m_phase);
            }
            switch (self.m_phase) {
                case EPhase.Pre:
                    if (IUIStack.IsPrimaryActive<UIMenu_FrontEndBase>(false)) return;
                    self.m_phase = EPhase.In;
                    self.m_loadMenu = UIMenu_Loading.Open();
                    return;
                case EPhase.In: {
                    var active = self.m_loadMenu.m_active;
                    if (active == UIBehaviour.ETransitioningState.FalseToTrue || active == UIBehaviour.ETransitioningState.TrueToFalse) return;
                    self.BeginLoad();
                    return;
                }
                case EPhase.Loading:
                    if (!self.m_loadComplete) return;
                    if (++self.m_loadDelay > 5) { self.m_phase = EPhase.VisualSystemLoad; self.m_loadDelay = 0; }
                    return;
                case EPhase.VisualSystemLoad: {
                    if (!SingletonManager<VisualManager>.Instance.TryGetModule<ActorVisuals>(out var visuals)) return;
                    if (visuals.m_numLoads > 0) return;
                    if (self.m_loadDelay == 0) {
                        if (!SingletonManager<GridManager>.Instance.m_activeGrids.TryGetValue((ELocalPlayerId)0, out var grid))
                            throw new Exception("No local grid for me");
                        SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayerWrapper.m_cameraModule.OnLevelChanged(Grid2D.__f_m_level(grid));
                        SingletonManager<VisualManager>.Instance.m_playerLevelChanges.Add((ELocalPlayerId)0);
                    }
                    if (++self.m_loadDelay > 5) self.m_phase = EPhase.Out_LoadVisualsInit;
                    return;
                }
                case EPhase.Out_LoadVisualsInit: {
                    if (!NetworkState.IsOnlineCoop) {
                        var playerType = SingletonManager<AssetManager>.Instance.GetAssetWithName<PlayerActorType>("ActorType_Player", false);
                        if (SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(playerType, out var players) && players.Count > 1)
                            self.BeginResolvePlayers();
                    }
                    self.DestroyUnusedActors();
                    self.InitPlayerGrids();
                    ActorVisibility.SetVisibilityStateAllPlayers((ActorVisibility.VisibleState)1);
                    self.m_phase = EPhase.Out_LoadVisuals;
                    self.m_loadDelay = 0;
                    return;
                }
                case EPhase.Out_LoadVisuals: {
                    self.m_loadDelay++;
                    bool loading = !SingletonManager<VisualManager>.Instance.TryGetModule<ActorVisuals>(out var visuals) || visuals.m_numLoads > 0;
                    if (self.m_loadDelay > 5 && !loading && !ActorVisibility.HasAnyDeferredLoads()) {
                        ActorVisibility.SetVisibilityStateAllPlayers(0);
                        ActorVisibility.RecalculateActiveActors(false);
                        self.m_phase = EPhase.GarbageCollectInitOut;
                        return;
                    }
                    ActorVisibility.RecalculateActiveActors(false);
                    return;
                }
                case EPhase.GarbageCollectInitOut: {
                    if (ActorVisibility.HasPendingUnloads()) { ActorVisibility.RecalculateActiveActors(true); return; }
                    // Native code builds and fills this dictionary and then drops it.
                    var unused = new Dictionary<int, ValueTuple<Vector4, Vector2Int>>();
                    unused.Add(0, default);
                    self.m_unloadUnusedAssetsOp = Resources.UnloadUnusedAssets();
                    self.m_phase = EPhase.GarbageCollectWaitOut;
                    return;
                }
                case EPhase.GarbageCollectWaitOut:
                    if (!self.m_unloadUnusedAssetsOp.isDone) return;
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    self.m_phase = EPhase.Out_Delay;
                    self.m_loadDelay = 0;
                    return;
                case EPhase.Out_Delay:
                    if (++self.m_loadDelay > 5) self.m_phase = EPhase.Out;
                    return;
                case EPhase.Out: {
                    GameManager.s_lastUnloadTime = SingletonManager<TimeManager>.Instance.AppTime_UnscaledSinceStart;
                    SingletonManager<CalendarManager>.Instance.PushTimeOfDay();
                    SingletonManager<UIManager>.Instance.HideCurtain(1f);
                    UIMenu_Loading.Close();
                    var fx = UIMenu_OverlayFX.Instance;
                    fx.m_fadeImage.color = new Color(0f, 0f, 0f, 1f);
                    fx.m_fade.m_inOverride = 0f;
                    fx.m_fade.m_inDelayOverride = 0f;
                    fx.m_fade.Activate(true);
                    self.BeginGame();
                    return;
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.States.GameState_Run_In", "BeginLoad")]
        public static void BeginLoad(GameState_Run_In self) {
            GameState_Run_In.s_numLoads++;
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("num_run_ins", GameState_Run_In.s_numLoads.ToString());
            self.m_phase = EPhase.Loading;
            if (self.m_fromState is GameState_Load_Multiplayer) { self.LoadMultiplayerGame(); return; }
            if (self.m_fromState is GameState_Load load) { self.LoadGame(load.SlotRef, load.LoadData); return; }
            self.NewGame();
        }

        [Restores("Core.States.GameState_Run_In", "NewGame")]
        public static void NewGame(GameState_Run_In self) {
            self.m_isNewGame = true;
            var world = GameModeData.Instance.__f_m_activeWorldData(GameState_Run_In.GetActiveGameMode());
            if (world == null) {
                Debug.Log("No world data is set, so we are defaulting to first");
                self.ActiveGameMode.SetMode(SingletonManager<GameManager>.Instance.SKU.AvailableGameModes.m_availableWorlds[0]);
            }
            var worldData = GameModeData.ExpectedWorldData;
            SingletonManager<SimManager>.Instance.Init(worldData.m_simConfig);
            SingletonManager<GameDataManager>.Instance.SetWorldData(worldData);
            var level = worldData.Init(true, GameModeData.ExpectedPrimaryLevel);
            bool customisation = GameModeData.ExpectedPrimaryLevel.m_hasCustomisation;
            var playerType = SingletonManager<AssetManager>.Instance.GetAssetWithName<PlayerActorType>("ActorType_Player", false);
            var spawn = GameState_Run_In.GetPlayerSpawn(level);
            if (customisation) {
                spawn = CustomisationSequenceHelper.GetCustomisationPosition();
                level = SingletonManager<GridManager>.Instance.Customisation;
            }
            var spawnGrid = SingletonManager<GridManager>.Instance.m_indexToGrid[(int)LevelPosition.__f_m_level(ref spawn)];
            // Path nodes are not restored yet (GeneratePathNodes is a stub), so keep the spawn when no pathable cell is found.
            if (!spawnGrid.TryGetNearestPathablePos(spawn, out var position, (Core.Grids.Pathing.PathFilter)1, -1, null, false, -1, false, Array.Empty<Type>()))
                position = spawn;

            // Inlined actor creation (ActorManager static instance, "" name falls back to the type name).
            var actors = SingletonManager<ActorManager>.Instance;
            string name = "";
            if (string.IsNullOrEmpty(name)) name = playerType.m_threadSafeName;
            playerType.BeforeCreateInternal(position, false, 0);
            var actor = new Actor(name, 1);
            actors.AddActor(actor);
            actors.RegisterActorType(playerType, actor);
            actor.Init(playerType, -1, null);
            PositionModule.Component.SetPosition(Actor.__f_m_id(actor), position, false, false, false);
            actor.OnCreated(true, true);
            Actor.__f_m_actorType(actor).InitChildren(actor, false, false, 0);
            actors.OnActorCreated?.Invoke(actor);

            SingletonManager<PlayerManager>.Instance.TryAssignPrimaryPlayer();
            self.OnSetupComplete(level, worldData, true);
        }

        [Restores("Core.States.GameState_Run_In", "OnSetupComplete")]
        public static void OnSetupComplete(GameState_Run_In self, LevelData.Level a_startingLevel, WorldData a_worldData, bool a_isNew) {
            var wrapper = SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayerWrapper;
            if (!SingletonManager<GridManager>.Instance.HasActiveLevel(wrapper.LocalId))
                SingletonManager<GridManager>.Instance.SetActiveLevel(wrapper.LocalId, a_startingLevel);
            SingletonManager<GameDataManager>.Instance.OnWorldInitialised(a_isNew);
            Core.Actors.Treasure.TreasureProxyActorType.FixRogueTreasureActors();
            Core.Serialization.RepairOperations.HookUpZoneActors();
            SingletonManager<GameManager>.Instance.OnGamePreStart(a_isNew);
            SingletonManager<GameManager>.Instance.OnGameStart(a_isNew);
            IUIStack.OpenPrimary<UIMenu_CoopDividers>(null);
            IUIStack.OpenPrimary<UIMenu_Toasts>(null);
            self.m_loadComplete = true;
        }

        [Restores("Core.States.GameState_Run_In", "BeginGame")]
        public static void BeginGame(GameState_Run_In self) {
            // Inlined RuntimeManager.SetRuntimeStateReady.
            var runtime = SingletonManager<RuntimeManager>.Instance;
            runtime.RuntimeState = (RuntimeManager.ERuntimeState)2;
            runtime.OnRuntimeStateReady?.Invoke();
            if (!self.m_isNewGame && Core.Serialization.SerializationManager.__f_m_serializerReadVersion(Singleton<Core.Serialization.SerializationManager>.Instance) < 103)
                Core.Serialization.RepairOperations.TryRepairTutorial();
            var net = SingletonManager<ClientNetworking>.Instance;
            if (net.DeferredDisconnect) {
                net.DoDisconnect(false);
                SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_Run_Out>();
                return;
            }
            Core.Transitions.Subways.SubwayManager.InitSubways();
            var actionActors = new List<int>();
            ActionMapModule.Component.Components.GetActors(actionActors);
            foreach (int id in actionActors) {
                var component = ActionMapModule.Component.Components.Get(id);
                component.ResumePendingAction();
                ActionMapModule.Component.Components.Commit(component, true);
            }
            var players = SingletonManager<PlayerManager>.Instance;
            if (!self.m_isNewGame) {
                SingletonManager<Core.Story.StoryManager>.Instance.ResumeRootStory();
            } else if (!CustomisationSequenceHelper.IsOnCustomisationLevel(Actor.__f_m_id(players.LocalPrimaryPlayer))) {
                SingletonManager<Core.Story.StoryManager>.Instance.BeginRootStory(GameModeData.ExpectedWorldData.m_startingLevelStory);
                SingletonManager<Core.Story.StoryManager>.Instance.Begin(GameModeData.ExpectedPrimaryLevel.m_triggerStoryOnEnter, null, -1);
            } else {
                RotationModule.Component.SetRotation(Actor.__f_m_id(players.LocalPrimaryPlayer), CustomisationSequenceHelper.GetCustomisationRotation());
            }
            var machine = SingletonManager<GameManager>.Instance.StateMachine;
            if (!(machine.CurrentState is GameState_Cinematic)) machine.SetState<GameState_Run>();
            SingletonManager<LoadSaveManager>.Instance.ClearCanDoOnExitAutoSave();
            SingletonManager<UIManager>.Instance.OpenForAll<Core.UI.Menus.ChatHUD.UIMenu_ChatHUD>(true);
            // Inlined INetworkMessage send to the server (actor 1).
            var loaded = new Core.Networking.Messages.NetworkMessage_PlayerFullyLoaded();
            NetworkMessage.SendMessage(1, NetworkMessage.MessageType.PLAYER_FULLY_LOADED, loaded.Serialize(), false, false, -1);
            var grids = SingletonManager<GridManager>.Instance;
            if (Grid2D.__f_m_level(grids[players.LocalPrimaryPlayerWrapper.LocalId]) == grids.Customisation) {
                CustomisationSequenceHelper.OpenMenu(Actor.__f_m_id(players.LocalPrimaryPlayer));
                var audio = SingletonManager<AudioManager>.Instance;
                audio.m_radio.FadeInCustomStation(audio.CustomisationStation, audio.m_musicFadeInTime);
            }
            if (NetworkState.IsOnlineCoopClient)
                SingletonManager<Core.Achievements.AchievementManager>.Instance.TriggerUnlocks(Actor.__f_m_id(players.LocalPrimaryPlayer));
        }

        [Restores("Core.States.GameState_Run_In", "GetPlayerSpawn")]
        public static LevelPosition GetPlayerSpawn(LevelData.Level a_startingLevel) {
            var spawns = new List<Actor>();
            SingletonManager<ActorManager>.Instance.GetActorsWithTag(ref spawns, EActorTag.PlayerSpawn);
            foreach (var actor in spawns) {
                var component = PositionModule.Component.Components.Get(Actor.__f_m_id(actor));
                ref var position = ref PositionModule.Component.__f_m_levelPosition(ref component);
                if (LevelPosition.__f_m_level(ref position) == a_startingLevel) return position;
            }
            // Inlined LevelPosition(new Vector3(2, 0, 2), a_startingLevel).
            var fallback = default(LevelPosition);
            LevelPosition.__f_m_position(ref fallback) = new Vector3(2f, 0f, 2f);
            LevelPosition.__f_m_localOffsets(ref fallback) = Vector3.zero;
            LevelPosition.__f_m_localOffsetRotation(ref fallback) = 0;
            LevelPosition.__f_m_level(ref fallback) = a_startingLevel;
            LevelPosition.__bf_RawWorldPosition(ref fallback) = new Vector3(2f, 0f, 2f);
            LevelPosition.__bf_RotatedWorldPosition(ref fallback) = new Vector3(2f, 0f, 2f);
            return fallback;
        }

        [Restores("Core.States.GameState_Run_In", "InitPlayerGrids")]
        public static void InitPlayerGrids(GameState_Run_In self) {
            foreach (var pair in SingletonManager<PlayerManager>.Instance.m_localPlayers) {
                var wrapper = pair.Value;
                if (SingletonManager<GridManager>.Instance.HasActiveLevel(wrapper.LocalId)) continue;
                var component = PositionModule.Component.Components.Get(wrapper.ActorId);
                SingletonManager<PlayerManager>.Instance.TriggerLocalPlayerJoined(wrapper);
                var level = LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref component));
                SingletonManager<GridManager>.Instance.SetActiveLevel(wrapper.LocalId, level);
            }
        }

        [Restores("Core.States.GameState_Run_In", "DestroyUnusedActors")]
        public static void DestroyUnusedActors(GameState_Run_In self) {
            var vars = Core.Data.GlobalVariableManager.Get<GlobalVars_Actors>();
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> ids)) {
                SingletonManager<ActorManager>.Instance.GetActorsOfType(vars.BuildDroneActor, ref ids, false);
                foreach (int id in ids) {
                    var actors = SingletonManager<ActorManager>.Instance;
                    if (!actors.m_actors.TryGetValue(id, out _)) continue;
                    if (actors.CanDestroy(id)) actors.DestroyActorImmediate(id);
                    else actors.DestroyActorDeferred(id);
                }
            }
        }

        // ---- Small getters the load path calls --------------------------------------------------

        [Restores("Core.Player.PlayerManager", "get_LocalPrimaryPlayer")]
        public static Actor get_LocalPrimaryPlayer(PlayerManager self) {
            if (self.m_localPrimaryPlayer == null) {
                if (SingletonManager<RuntimeManager>.Instance.RuntimeState != (RuntimeManager.ERuntimeState)2)
                    throw new Exception("Trying to access primary player before we are ready");
                var wrapper = self.LocalPrimaryPlayerWrapper;
                if (wrapper.ActorId <= 0) throw new Exception("Trying to access primary player before wrapper is ready");
                self.m_localPrimaryPlayer = SingletonManager<ActorManager>.Instance.m_actors[wrapper.ActorId];
            }
            return self.m_localPrimaryPlayer;
        }

        // a_id is the player's actor id; id 1 is the host.
        [Restores("Core.Player.PlayerManager", "AssignIdToWrapper")]
        public static void AssignIdToWrapper(PlayerManager self, Core.Input.Wrapper.PlayerWrapperBase a_wrapper, int a_id) {
            a_wrapper.SetPlayerId(a_id);
            if (self.m_players.ContainsKey(a_id))
                throw new Exception(string.Format("Already a wrapper assigned with id {0}", a_id));
            self.m_players[a_id] = a_wrapper;
            self.ActiveActorIds.Add(a_id);
            if (a_wrapper is Core.Input.Wrapper.PlayerWrapper_Local local) self.ActiveLocalActors.Add(local);
            if (a_id == 1) self.m_hostPlayerWrapper = a_wrapper;
        }

        [Restores("Core.Player.PlayerManager", "TryAssignPrimaryPlayer")]
        public static void TryAssignPrimaryPlayer(PlayerManager self) {
            if (self.m_players.TryGetValue(1, out var host)) { self.m_hostPlayerWrapper = host; return; }
            self.AssignIdToWrapper(self.LocalPrimaryPlayerWrapper, 1);
            self.m_hostPlayerWrapper = self.LocalPrimaryPlayerWrapper;
        }

        [Restores("Core.Grids.GridManager", "get_Item")]
        public static GridManager.Grid get_Item(GridManager self, ELocalPlayerId a_player) {
            if (self.m_activeGrids.TryGetValue(a_player, out var grid)) return grid;
            throw new IndexOutOfRangeException(string.Format("No grid for {0}", a_player));
        }

        [Restores("Core.UI.Menus.Loading.UIMenu_Loading", "Open")]
        public static UIMenu_Loading Open() {
            var ui = SingletonManager<UIManager>.Instance;
            var top = ui.m_primaryStack.GetTopInstance<UIMenu_Loading>();
            if (top != null) {
                var a = (int)top.m_active;
                if (a == 2 || a == 3 || a == 4) return top;
            }
            return ui.Open<UIMenu_Loading>(null, (ELocalPlayerId)(-1));
        }

        [Restores("Core.UI.Menus.Loading.UIMenu_Loading", "Close")]
        public static void Close() => SingletonManager<UIManager>.Instance.m_primaryStack.CloseTopInstance<UIMenu_Loading>();
    }
}
