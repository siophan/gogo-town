using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Actors;
using Core.Actors.Modules;
using Core.Assets;
using Core.Audio;
using Core.Cinematics;
using Core.Commands;
using Core.Common;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Player;
using Core.States;
using Core.Story;
using Core.UI.Customisation;
using Core.UI.Menus.OverlayFX;
using Core.Visuals;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Player level transitions: LevelChangeSequence (the radial-wipe state machine the follow camera runs when its
    // target is on another level) and the customisation -> town hand-over.
    public static class RestoredLevelChange {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly FieldInfo s_infoPlayerId = typeof(LevelChangeSequence.Info).GetField("PlayerId", Any);
        static readonly FieldInfo s_infoPosition = typeof(LevelChangeSequence.Info).GetField("Position", Any);
        static readonly FieldInfo s_infoTargetCell = typeof(LevelChangeSequence.Info).GetField("TargetGridCell", Any);

        static LevelData.Level LevelOf(ref LevelPosition a_pos) => LevelPosition.__f_m_level(ref a_pos);

        static Vector3 WorldPos(ref LevelPosition a_pos) =>
            LevelPosition.__f_m_localOffsetRotation(ref a_pos) == 0 ? LevelPosition.__bf_RawWorldPosition(ref a_pos) : LevelPosition.__bf_RotatedWorldPosition(ref a_pos);

        // Clamped cell index of a world position, as inlined in both Info constructors.
        static int ClampedCellIndex(Grid2D a_grid, Vector3 a_world) {
            int width = Grid2D.__bf_Width(a_grid), height = Grid2D.__bf_Height(a_grid);
            float x = a_world.x, z = a_world.z;
            if (0f > x) x = 0f; else if (x > width - 1) x = width - 1;
            if (0f > z) z = 0f; else if (z > height - 1) z = height - 1;
            return (int)z * width + (int)x;
        }

        // The struct's public fields are readonly, so they are written through a boxed copy.
        static void InitInfo(ref LevelChangeSequence.Info self, int a_target, ELocalPlayerId a_playerId, LevelPosition a_position, int a_cell) {
            object boxed = default(LevelChangeSequence.Info);
            s_infoPlayerId.SetValue(boxed, a_playerId);
            s_infoPosition.SetValue(boxed, a_position);
            s_infoTargetCell.SetValue(boxed, a_cell);
            self = (LevelChangeSequence.Info)boxed;
            LevelChangeSequence.Info.__f_m_target(ref self) = a_target;
            self.IsExecuting = false;
            self.Phase = LevelChangeSequence.EPhase.None;
        }

        // ---------------- LevelChangeSequence.Info ----------------
        [Restores("Core.Cinematics.LevelChangeSequence/Info", ".ctor")]
        public static void Info_Ctor(ref LevelChangeSequence.Info self, int a_target, ELocalPlayerId a_playerId) {
            int cell = -1;
            if (PositionModule.Component.Components.TryGet(a_target, out PositionModule.Component posC)) {
                ref var pos = ref PositionModule.Component.__f_m_levelPosition(ref posC);
                var grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelOf(ref pos).LevelIndex];
                cell = ClampedCellIndex(grid, WorldPos(ref pos));
            }
            InitInfo(ref self, a_target, a_playerId, default, cell);
        }

        [Restores("Core.Cinematics.LevelChangeSequence/Info", ".ctor")]
        public static void Info_Ctor(ref LevelChangeSequence.Info self, LevelPosition a_position, ELocalPlayerId a_playerId) {
            int cell = -1;
            var grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelOf(ref a_position).LevelIndex];
            if (grid != null) cell = ClampedCellIndex(grid, WorldPos(ref a_position));
            InitInfo(ref self, -1, a_playerId, a_position, cell);
        }

        [Restores("Core.Cinematics.LevelChangeSequence/Info", "get_TargetPosition")]
        public static LevelPosition Info_get_TargetPosition(ref LevelChangeSequence.Info self) {
            int target = LevelChangeSequence.Info.__f_m_target(ref self);
            if (target > 0 && PositionModule.Component.Components.TryGet(target, out PositionModule.Component posC))
                return PositionModule.Component.__f_m_levelPosition(ref posC);
            return self.Position;
        }

        // ---------------- LevelChangeSequence ----------------
        [Restores("Core.Cinematics.LevelChangeSequence", ".cctor")]
        public static void Cctor() =>
            LevelChangeSequence.__f_s_inputBlockerHandles() = new Dictionary<ELocalPlayerId, StateHandler.HandleId>();

        [Restores("Core.Cinematics.LevelChangeSequence", "NeedsLevelChange")]
        public static bool NeedsLevelChange(ref LevelChangeSequence.Info a_levelChangeInfo) {
            var target = a_levelChangeInfo.TargetPosition;
            if (!SingletonManager<GridManager>.Instance.m_activeGrids.TryGetValue(a_levelChangeInfo.PlayerId, out var grid)) return true;
            return Grid2D.__f_m_level(grid).LevelIndex != LevelOf(ref target).LevelIndex;
        }

        [Restores("Core.Cinematics.LevelChangeSequence", "IsDestinationVisible")]
        public static bool IsDestinationVisible(Core.Cameras.PlayerCamera a_cameraModule, int a_gridIndex) =>
            a_gridIndex == -1 || a_cameraModule.GridIndexVisible(a_gridIndex);

        [Restores("Core.Cinematics.LevelChangeSequence", "SetInputBlock")]
        public static void SetInputBlock(ELocalPlayerId a_playerId, bool a_block) {
            if (!SingletonManager<PlayerManager>.Instance.m_localPlayers.TryGetValue(a_playerId, out var wrapper)) return;
            var handles = LevelChangeSequence.__f_s_inputBlockerHandles();
            handles.TryGetValue(a_playerId, out var handle);
            var overrides = wrapper.m_inputModule.m_inputPauseOverrides;
            if (handle.Value == 0) handle = StateHandler.HandleId.Create();
            overrides.Set(handle, a_block);
            handles[a_playerId] = handle;
        }

        [Restores("Core.Cinematics.LevelChangeSequence", "PreTransition")]
        public static void PreTransition(ELocalPlayerId a_playerId) => SetInputBlock(a_playerId, true);

        [Restores("Core.Cinematics.LevelChangeSequence", "PostTransition")]
        public static void PostTransition(ELocalPlayerId a_playerId) {
            bool found = SingletonManager<PlayerManager>.Instance.m_localPlayers.TryGetValue(a_playerId, out var wrapper);
            if (found && MoveableModule.Component.Components.TryGet(wrapper.ActorId, out MoveableModule.Component moveable)) {
                moveable.ClearMovement();
                moveable.Commit(true);
            }
            SetInputBlock(a_playerId, false);
            if (wrapper.m_inputModule.m_inputPauseOverrides.GetValue()) return;
            if (wrapper.m_inputModule.Data.Action is PlayerInputAction_Move.PlayerInputAction_Move_Instance move) move.OnInputResumed();
            if (!(found && NetworkState.IsHostMachine)) return;
            if (!PositionModule.Component.Components.TryGet(wrapper.ActorId, out PositionModule.Component posC)) return;
            var levelData = SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(LevelOf(ref PositionModule.Component.__f_m_levelPosition(ref posC)).LevelIndex, null);
            if (levelData.m_triggerStoryOnEnter != null)
                SingletonManager<StoryManager>.Instance.Begin(levelData.m_triggerStoryOnEnter, null, -1);
        }

        [Restores("Core.Cinematics.LevelChangeSequence", "Process")]
        public static bool Process(float a_deltaTime, ref LevelChangeSequence.Info a_levelChangeInfo) {
            ref var info = ref a_levelChangeInfo;
            info.IsExecuting = true;
            SingletonManager<PlayerManager>.Instance.m_localPlayers.TryGetValue(info.PlayerId, out var wrapper);
            bool done = false;
            switch (info.Phase) {
                case LevelChangeSequence.EPhase.None:
                    SetInputBlock(info.PlayerId, true); // inlined PreTransition
                    UIMenu_OverlayFX.Instance.m_circleTransitions.TransitionIn(wrapper.LocalId);
                    info.Phase = LevelChangeSequence.EPhase.TransitionIn;
                    break;

                case LevelChangeSequence.EPhase.TransitionIn:
                    if (UIMenu_OverlayFX.Instance.m_circleTransitions.IsActivelyTransitioning(wrapper.LocalId, false)) break;
                    info.Phase = LevelChangeSequence.EPhase.Load;
                    var target = info.TargetPosition;
                    SingletonManager<GridManager>.Instance.SetActiveLevel(info.PlayerId, LevelOf(ref target));
                    ActorVisibility.SetVisibilityState(info.PlayerId, ActorVisibility.VisibleState.PRELOAD);
                    break;

                case LevelChangeSequence.EPhase.Load:
                    if (NeedsLevelChange(ref info)) { Restart(ref info, wrapper); break; }
                    if (info.TargetGridCell != -1 && !wrapper.m_cameraModule.GridIndexVisible(info.TargetGridCell)) break;
                    if (!SingletonManager<VisualManager>.Instance.TryGetModule<ActorVisuals>(out var visuals)) break;
                    if (visuals.m_numLoads > 0) break;
                    if (ActorVisibility.__f_s_playerPreload().TryGetValue(info.PlayerId, out var preload)
                        && (preload.LastLoadCount > 0 || preload.SwapTimer > 0)) break;
                    if (ActorVisibility.GetVisibilityState(info.PlayerId) == ActorVisibility.VisibleState.PRELOAD) {
                        ActorVisibility.SetVisibilityState(info.PlayerId, ActorVisibility.VisibleState.NORMAL);
                        break;
                    }
                    if (ActorVisibility.HasPendingUnloads()) break;
                    if (SingletonManager<PlayerManager>.Instance.ActiveLocalActors.Count == 1
                        && NetworkState.CurrentState != NetworkState.ENetworkState.Host)
                        GameManager.UnloadResources(true);
                    if (GameManager.IsUnloadingResources) { info.Phase = LevelChangeSequence.EPhase.Unload; break; }
                    UIMenu_OverlayFX.Instance.m_circleTransitions.TransitionOut(wrapper.LocalId);
                    info.Phase = LevelChangeSequence.EPhase.TransitionOut;
                    break;

                case LevelChangeSequence.EPhase.Unload:
                    if (GameManager.IsUnloadingResources) break;
                    UIMenu_OverlayFX.Instance.m_circleTransitions.TransitionOut(wrapper.LocalId);
                    info.Phase = LevelChangeSequence.EPhase.TransitionOut;
                    break;

                case LevelChangeSequence.EPhase.TransitionOut:
                    if (NeedsLevelChange(ref info)) { Restart(ref info, wrapper); break; }
                    if (UIMenu_OverlayFX.Instance.m_circleTransitions.IsActivelyTransitioning(wrapper.LocalId, false)) break;
                    PostTransition(info.PlayerId);
                    done = true;
                    break;

                default:
                    throw new ArgumentOutOfRangeException();
            }
            info.IsExecuting = false;
            return done;
        }

        // The target moved to yet another level mid-sequence: snap the wipe shut and start over.
        static void Restart(ref LevelChangeSequence.Info a_info, PlayerWrapper_Local a_wrapper) {
            UIMenu_OverlayFX.Instance.RadialTransitionSnap(a_wrapper.LocalId);
            a_info.Phase = LevelChangeSequence.EPhase.None;
        }

        // ---------------- GridManager ----------------
        [Restores("Core.Grids.GridManager", "TryGetFirstLevelGrid")]
        public static bool TryGetFirstLevelGrid(GridManager self, LevelData a_level, out GridManager.Grid a_grid) {
            if (a_level == null) {
                Core.Debugging.Log.Error("Don't pass null levels to TryGetFirstLevelGrid", null);
                a_grid = null;
                return false;
            }
            a_grid = self.m_indexToGrid[a_level.LevelIndex];
            return a_grid != null;
        }

        // ---------------- CustomisationSequenceHelper ----------------
        [Restores("Core.UI.Customisation.CustomisationSequenceHelper", "IsOnCustomisationLevel")]
        public static bool IsOnCustomisationLevel(ELocalPlayerId a_localId) {
            var grids = SingletonManager<GridManager>.Instance;
            return Grid2D.__f_m_level(grids[a_localId]) == grids.Customisation;
        }

        [Restores("Core.UI.Customisation.CustomisationSequenceHelper", "IsOnCustomisationLevel")]
        public static bool IsOnCustomisationLevel(int a_playerId) {
            if (!PositionModule.Component.Components.TryGet(a_playerId, out PositionModule.Component posC)) return false;
            return LevelOf(ref PositionModule.Component.__f_m_levelPosition(ref posC)) == SingletonManager<GridManager>.Instance.Customisation;
        }

        // Leaves the customisation stage: drops the customisation action map, moves the player to the town spawn,
        // starts the opening stories and music, then (primary player only) checks for a What's New screen.
        [Restores("Core.UI.Customisation.CustomisationSequenceHelper", "OnCustomisationComplete")]
        public static void OnCustomisationComplete(ELocalPlayerId a_localId, int a_actorId) {
            UIMenu_OverlayFX.Instance.RadialTransitionSnap(a_localId);
            var audio = SingletonManager<AudioManager>.Instance;
            if (!NetworkState.IsHostMachine) {
                audio.m_radio.CrossfadeToCustomStation(null, audio.m_musicCrossfadeOutTime, audio.m_musicCrossfadeInTime);
                CMD_OnCustomisationComplete.Run(a_actorId);
                return;
            }
            var actionMap = ActionMapModule.Component.Components.Get(a_actorId);
            actionMap.PopMap(null);
            actionMap.Commit(true);

            var primary = GameModeData.ExpectedPrimaryLevel;
            if (!SingletonManager<GridManager>.Instance.TryGetFirstLevelGrid(primary, out var grid))
                throw new Exception("Dear god cant find primary level..");
            var spawn = a_actorId == 1 ? GameState_Run_In.GetPlayerSpawn(Grid2D.__f_m_level(grid)) : PlayerManager.GetSafePlayerSpawnPosition();
            PositionModule.Component.SetPosition(a_actorId, spawn, true, true, true);
            if (a_actorId != 1) return;

            var stories = SingletonManager<StoryManager>.Instance;
            stories.BeginRootStory(GameModeData.ExpectedWorldData.m_startingLevelStory);
            stories.BeginRootStory(GameModeData.ExpectedPrimaryLevel.m_triggerStoryOnEnter);

            var radio = audio.m_radio;
            var world = GameModeData.ExpectedWorldData;
            int station = -1;
            if (world != null && world.StartingStation != null && world.StartingTrack != null) {
                var stations = Radio.__f_m_radioStationsData(radio);
                for (int i = 0; i < stations.Length; i++)
                    if (stations[i] == world.StartingStation) { station = i; break; }
            }
            if (station >= 0) radio.CrossfadeToStation(station, world.StartingTrack, audio.m_musicFadeInTime, audio.m_musicFadeInTime);
            else radio.CrossfadeToCustomStation(null, audio.m_musicCrossfadeOutTime, audio.m_musicCrossfadeInTime);

            if (SingletonManager<CinematicManager>.Instance.HasQueuedCinematic) {
                var overlay = UIMenu_OverlayFX.Instance;
                overlay.m_fadeImage.color = new Color(0f, 0f, 0f, 1f);
                overlay.m_fade.m_inOverride = 0f;
                overlay.m_fade.m_inDelayOverride = 0f;
                overlay.m_fade.Activate(true);
                return;
            }
            var instance = SingletonManager<Core.GameData.GameDataManager>.Instance.m_worldInstanceData;
            var activeWorld = GameModeData.Instance.__f_m_activeWorldData(instance);
            if (activeWorld != null && activeWorld.TryGetWhatsNew(out _, false))
                SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_WhatsNew>();
        }
    }
}
