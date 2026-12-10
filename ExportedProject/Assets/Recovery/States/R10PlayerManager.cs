using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.ActionStage;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Assets;
using Core.Data;
using Core.Debugging;
using Core.GameData;
using Core.GameLogic;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Input;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Networking.Messages;
using Core.Options;
using Core.Options.ParamTypes;
using Core.Player;
using Core.Rumble;
using Core.Sim.Systems;
using Core.States;
using Core.UI;
using Core.UI.Customisation;
using Core.Utils;
using UnityEngine;
using UnityEngine.CrashReportHandler;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Users;
using PosC = Core.Actors.Modules.PositionModule.Component;
using LP = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.Player.PlayerManager, pass 10: everything that was still a placeholder
    // (Recovery/isil-annotated/PlayerManager.txt + objdis for the float-heavy parts).
    public static class R10PlayerManager {
        const string PM = "Core.Player.PlayerManager";

        static PlayerManager Mgr => SingletonManager<PlayerManager>.Instance;

        // ---- manager lifecycle ------------------------------------------------------------------

        [Restores(PM, "DisposeInternal")]
        public static void DisposeInternal(PlayerManager self) {
            SingletonManager<PlayerManager>.Instance = null;   // base.DisposeInternal()
            var callback = GameOptions.OnAnyValueChanged;
            var listener = new Action<EOptionsKeys>(self.EVENT_OnOptionsChanged);
            // CallbackBase<T>.RemoveListener, written out as native inlines it.
            var listeners = CallbackBase<Action<EOptionsKeys>>.__f_m_listeners(callback);
            if (listeners != null) listeners.Remove(listener);
        }

        [Restores(PM, "DisposeOnQuitInternal")]
        public static void DisposeOnQuitInternal(PlayerManager self) {
            RumbleController.StopAll();
            self.m_isQuitting = true;
            foreach (var wrapper in self.m_localPlayers.Values) {
                if (wrapper != null) wrapper.Dispose(true);
            }
            self.m_players.Clear();
            self.ActiveActorIds.Clear();
            self.ActiveLocalActors.Clear();
            self.m_localPlayers.Clear();
            self.LocalPlayerIds.Clear();
            self.m_allWrappers.Clear();
        }

        [Restores(PM, "OnGameExitInternal")]
        public static void OnGameExitInternal(PlayerManager self) {
            self.TryDisableQuickCoop(false);
            self.m_pendingPlayerRemoves.Clear();
            for (int i = self.ActiveActorIds.Count - 1; i >= 0; i--) {
                var wrapper = self.m_players[self.ActiveActorIds[i]];
                if (wrapper == self.LocalPrimaryPlayerWrapper) wrapper.Clean();
                else self.DoRemovePlayer(wrapper, true);
            }
            self.m_players.Clear();
            self.ActiveActorIds.Clear();
            self.ActiveLocalActors.Clear();
            self.m_localPrimaryPlayer = null;
            self.m_hostPlayerWrapper = self.LocalPrimaryPlayerWrapper;
            self.LocalPrimaryPlayerWrapper.SetPlayerId(-1);
            if (SingletonManager<InputManager>.Instance.m_playerInputManager.joiningEnabled)
                SingletonManager<InputManager>.Instance.m_playerInputManager.DisableJoining();
        }

        // ---- ping visuals -----------------------------------------------------------------------

        [Restores(PM, "GetPingSelfPFX")]
        public static GenericPooling.PoolObject_Particles GetPingSelfPFX(PlayerManager self, int a_playerId, Transform a_transform) {
            var poolObject = GenericPooling.GetParticleObjectFromPool(self.m_pingSelfPrefabFX, a_transform, true);
            var mapper = poolObject.GO.GetComponent<PingVisualMapper>();
            var renderers = mapper.m_rendererRefs;
            if (!self.m_pingSelfMatInstPerPlayer.TryGetValue(a_playerId, out var materials)) {
                materials = self.CachePingMaterialArray(renderers, self.GetColour(a_playerId));
                self.m_pingSelfMatInstPerPlayer.Add(a_playerId, materials);
            }
            for (int i = 0; i < mapper.m_rendererRefs.Length; i++) mapper.m_rendererRefs[i].material = materials[i];   // approx: native calls the private Renderer.SetMaterial(Material) directly; set_material is exactly that call
            return poolObject;
        }

        [Restores(PM, "GetPingDirectionPFX")]
        public static GenericPooling.PoolObject_Particles GetPingDirectionPFX(PlayerManager self, int a_playerId, Transform a_transform) {
            var poolObject = GenericPooling.GetParticleObjectFromPool(self.m_pingDirectionPrefabFX, a_transform, false);
            var mapper = poolObject.GO.GetComponent<PingVisualMapper>();
            var renderers = mapper.m_rendererRefs;
            if (!self.m_pingDirectionMatInstPerPlayer.TryGetValue(a_playerId, out var materials)) {
                materials = self.CachePingMaterialArray(renderers, self.GetColour(a_playerId));
                self.m_pingDirectionMatInstPerPlayer.Add(a_playerId, materials);
            }
            for (int i = 0; i < mapper.m_rendererRefs.Length; i++) mapper.m_rendererRefs[i].material = materials[i];   // approx: native calls the private Renderer.SetMaterial(Material) directly; set_material is exactly that call
            return poolObject;
        }

        [Restores(PM, "GetColour")]
        public static Color GetColour(PlayerManager self, int a_actorId) {
            if (a_actorId < 1 || a_actorId > 4) return new Color(2f, 0.66f, 0.48f, 2f);
            int index = a_actorId - 1;
            Color colour;
            if (index < self.m_playerColourData.Colours.Length) colour = self.m_playerColourData.Colours[index].BaseColour;
            else colour = ColourUtils.GetRandomColour(index, 0f, 1f);
            return new Color(colour.r * 5f, colour.g * 5f, colour.b * 5f, colour.a * 5f);
        }

        [Restores(PM, "GetPlayerPingSelfMaterials")]
        public static Material[] GetPlayerPingSelfMaterials(PlayerManager self, int a_playerId, Renderer[] a_renderers) {
            if (!self.m_pingSelfMatInstPerPlayer.TryGetValue(a_playerId, out var materials)) {
                materials = self.CachePingMaterialArray(a_renderers, self.GetColour(a_playerId));
                self.m_pingSelfMatInstPerPlayer.Add(a_playerId, materials);
            }
            return materials;
        }

        [Restores(PM, "GetPlayerPingDirectionMaterials")]
        public static Material[] GetPlayerPingDirectionMaterials(PlayerManager self, int a_playerId, Renderer[] a_renderers) {
            if (!self.m_pingDirectionMatInstPerPlayer.TryGetValue(a_playerId, out var materials)) {
                materials = self.CachePingMaterialArray(a_renderers, self.GetColour(a_playerId));
                self.m_pingDirectionMatInstPerPlayer.Add(a_playerId, materials);
            }
            return materials;
        }

        [Restores(PM, "CachePingMaterialArray")]
        public static Material[] CachePingMaterialArray(PlayerManager self, Renderer[] a_renderers, Color a_col) {
            var materials = new Material[a_renderers.Length];
            for (int i = 0; i < a_renderers.Length; i++) {
                var material = new Material(a_renderers[i].sharedMaterial);   // approx: inlined Renderer.get_sharedMaterial (GetSharedMaterial_Injected, no instancing)
                material.SetColor("_TintColor", a_col);   // approx: inlined Material.SetColor(string, Color) = SetColorImpl(Shader.PropertyToID("_TintColor"), value)
                materials[i] = material;
            }
            return materials;
        }

        // ---- small properties -------------------------------------------------------------------

        [Restores(PM, "set_HostPlayerWrapper")]
        public static void set_HostPlayerWrapper(PlayerManager self, PlayerWrapperBase value) => self.m_hostPlayerWrapper = value;

        [Restores(PM, "get_LocalPrimaryId")]
        public static int get_LocalPrimaryId() {
            if (Mgr.LocalPrimaryPlayerWrapper.ActorId <= 0)
                throw new Exception("Trying to access primary wrapper before id has been assigned");
            return Mgr.LocalPrimaryPlayerWrapper.ActorId;
        }

        [Restores(PM, "get_IsLocalCoop")]
        public static bool get_IsLocalCoop(PlayerManager self) => self.m_localPlayers.Count > 1;

        [Restores(PM, "get_IsCoop")]
        public static bool get_IsCoop(PlayerManager self) {
            if (self.m_localPlayers.Count > 1) return true;
            if (NetworkState.IsOnlineCoop) return true;
            return SingletonManager<ServerManager>.Instance.IsListening;
        }

        [Restores(PM, "get_HasMultiplePlayers")]
        public static bool get_HasMultiplePlayers(PlayerManager self) => self.m_players.Count > 1;

        // ---- removing players -------------------------------------------------------------------

        [Restores(PM, "LocalPlayerLeft")]
        public static void LocalPlayerLeft(PlayerManager self, PlayerInput a_playerInput) {
            if (self.TryGetWrapper(a_playerInput, out PlayerWrapperBase wrapper)) self.DoRemovePlayer(wrapper, false);
        }

        [Restores(PM, "TryRemovePlayer")]
        public static void TryRemovePlayer(PlayerManager self, int a_playerId, bool a_ignoreUICheck) {
            if (a_playerId == 1) return;
            if (!LogicSystem.CanInterrupt(a_playerId)) return;
            if (!Mgr.IsLocalPlayer(a_playerId)) {
                SingletonManager<ServerManager>.Instance.KickPlayer(a_playerId);
                return;
            }
            if (!a_ignoreUICheck) {
                if (Mgr.TryGetActorIdToLocalWrapper(a_playerId, out PlayerWrapper_Local localWrapper)) {
                    if (!SingletonManager<UIManager>.Instance.CanPlayerPause(localWrapper.LocalId)) return;
                }
            }
            if (NetworkState.CurrentState != NetworkState.ENetworkState.Client) {
                Mgr.RemovePlayer(a_playerId);
                return;
            }
            // ClientNetworking.RequestDestroyPlayer, written out as native inlines it.
            var client = SingletonManager<ClientNetworking>.Instance;
            if (client == null) throw new NullReferenceException();
            var message = new NetworkMessage_DestroyPlayer();
            message.Value = a_playerId;
            byte[] data = ((INetworkMessage)message).Serialize();
            NetworkMessage.SendMessage(1, NetworkMessage.MessageType.DESTROY_PLAYER, data, false, false, -1);
        }

        [Restores(PM, "RemovePlayer")]
        public static void RemovePlayer(PlayerManager self, int a_playerId) {
            if (!self.m_players.ContainsKey(a_playerId)) return;
            if (self.m_players.TryGetValue(a_playerId, out var wrapper)) self.DoRemovePlayer(wrapper, false);
        }

        [Restores(PM, "DoRemovePlayer")]
        public static void DoRemovePlayer(PlayerManager self, PlayerWrapperBase a_wrapper, bool a_isQuitting) {
            if (a_wrapper == self.LocalPrimaryPlayerWrapper) {
                Log.Error((object)"Stop trying to remove Local Primary Player");
                return;
            }
            if (!a_isQuitting) self.OnPlayerLeaving?.Invoke(a_wrapper);
            int actorId = a_wrapper.ActorId;
            bool hadActor = actorId > 0;
            if (actorId > 0) {
                if (!a_isQuitting && NetworkState.IsHostMachine) {
                    StoredPlayerActorType.TryStorePlayer(actorId, out _, false);
                    PlayerManager.BootPlayer(actorId);
                }
                if (a_wrapper is PlayerWrapper_Local local) {
                    var gridManager = SingletonManager<GridManager>.Instance;
                    var localId = local.LocalId;
                    gridManager.m_activeLevels.Remove(localId);
                    gridManager.m_activeGrids.Remove(localId);
                    gridManager.m_canEditLevel.Remove(localId);
                }
            }
            self.RemoveWrapper(a_wrapper, a_wrapper.ActorId, a_isQuitting, out bool isLocal, out ELocalPlayerId removedLocalId);
            bool notifyLeft = false;
            if (hadActor) {
                SingletonManager<ActorManager>.Instance.DestroyActor(actorId, false);
                notifyLeft = hadActor;
            }
            UnityEngine.Object.Destroy(a_wrapper.gameObject);
            if (!isLocal) self.AnalyticsUpdateNumPlayers();
            else self.LocalPlayerLeft(removedLocalId);
            if (notifyLeft) self.OnPlayerLeft?.Invoke(actorId);
        }

        [Restores(PM, "LocalPlayerLeft")]
        public static void LocalPlayerLeft(PlayerManager self, ELocalPlayerId a_id) {
            self.OnLocalPlayerLeft?.Invoke(a_id);
            self.AnalyticsUpdateNumPlayers();
            if (self.ActiveLocalActors.Count == 1) self.DisableLocalCoop();
        }

        [Restores(PM, "RemoveWrapper")]
        public static void RemoveWrapper(PlayerManager self, PlayerWrapperBase a_wrapper, int a_playerId, bool a_isQuitting, out bool a_isLocal, out ELocalPlayerId a_localId) {
            a_isLocal = false;
            a_localId = ELocalPlayerId.Primary;
            if (a_wrapper is PlayerWrapper_Local local) {
                a_isLocal = true;
                a_localId = local.LocalId;
                self.m_localPlayers.Remove(a_localId);
                self.LocalPlayerIds.Remove(a_localId);
                self.ActiveLocalActors.Remove(local);
            }
            a_wrapper.Dispose(a_isQuitting);
            self.m_players.Remove(a_playerId);
            self.ActiveActorIds.Remove(a_playerId);
            self.m_allWrappers.Remove(a_wrapper);
        }

        [Restores(PM, "CanRemovePlayer")]
        public static bool CanRemovePlayer(ELocalPlayerId a_localId, int a_targetId) {
            if (a_localId != ELocalPlayerId.Primary) return false;
            if (!Mgr.m_localPlayers.TryGetValue(ELocalPlayerId.Primary, out PlayerWrapper_Local primary)) return false;
            if (!Mgr.m_players.TryGetValue(a_targetId, out PlayerWrapperBase target)) return false;
            if (primary == target) return false;
            if (Mgr.IsLocalPlayer(a_targetId)) return true;
            return primary == Mgr.HostPlayerWrapper;
        }

        [Restores(PM, "BootPlayer")]
        public static void BootPlayer(int a_playerId) {
            LogicSystem.TerminateAll(a_playerId, true, true);
            LogicSystem.TerminateAbsolutelyEverything(a_playerId);
            ActionMapModule.Component.OnBootPlayer(a_playerId);
            VehicleSystem.DetachDriver(a_playerId, false, true, true);
            ToolInteractorModule.Component.DropTool(a_playerId, true);
            int parent = Actor.GetParentActor(a_playerId);
            if (parent == a_playerId) return;
            if (!ActionStageActorType.Component.Components.TryGet(parent, out var stageC)) return;
            if (!ActionStageHelper.TryExitPerformer(ref stageC, a_playerId, ActionStagePerformer.EExitReason.TERMINATE)) return;
            ActionStageHelper.DetachPerformer(ref stageC, a_playerId);
            stageC.Commit(true);
        }

        // ---- adding players ---------------------------------------------------------------------

        [Restores(PM, "AddPlayerToGame")]
        public static void AddPlayerToGame(PlayerManager self, PlayerWrapperBase a_wrapper) {
            if (!NetworkState.IsHostMachine) return;
            if (a_wrapper == self.HostPlayerWrapper)
                throw new Exception("Host player should never be added to game, they should already exist");
            if (a_wrapper.ActorId == -1) self.AssignIdToWrapper(a_wrapper, self.GetNextPlayerId());
            bool hasStored = StoredPlayerActorType.TryGetStoredTarget(a_wrapper, out int storedId);
            Quaternion rotation = Quaternion.identity;
            LP position = default;
            bool customise;
            if (hasStored && !LimboComponent.Components.Has(storedId)) {
                var storedPosC = PosC.Components.Get(storedId);
                var storedRotC = RotationModule.Component.Components.Get(storedId);
                ref LP storedPos = ref PosC.__f_m_levelPosition(ref storedPosC);
                Vector3 world = storedPos.WorldPosition;   // approx: inlined LevelPosition.get_WorldPosition
                // approx: inlined LevelPosition..ctor(Vector3, Level)
                position = new LP(new Vector3(world.x + 0.5f, world.y + 0f, world.z + 0.5f), LP.__f_m_level(ref storedPos));
                rotation = storedRotC.Rotation;
                customise = false;
            } else {
                var hostPosC = PosC.Components.Get(1);
                LP hostPos = PosC.__f_m_levelPosition(ref hostPosC);
                var hostGrid = SingletonManager<GridManager>.Instance.m_indexToGrid[LP.__f_m_level(ref hostPos).LevelIndex];
                if (!hostGrid.GetRandomPosWithSamePathingIslandInRadius(hostPos, 0.75f, 2.5f, out position)) position = hostPos;
                customise = false;
                if (!hasStored) {
                    if (GameModeData.ExpectedPrimaryLevel.m_hasCustomisation) {
                        customise = true;
                        position = CustomisationSequenceHelper.GetCustomisationPosition();
                        rotation = CustomisationSequenceHelper.GetCustomisationRotation();
                    }
                }
            }
            var grids = SingletonManager<GridManager>.Instance.m_indexToGrid;
            int levelIndex = LP.__f_m_level(ref position).LevelIndex;
            if ((uint)levelIndex >= (uint)grids.Length) throw new IndexOutOfRangeException();
            if (!customise) {
                var grid = grids[levelIndex];
                Vector3 p = LP.__f_m_position(ref position);
                var coordinates = new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z));
                if (grid.TryGetCellAtCoord(coordinates, out GridCell cell)) {
                    var terrain = cell.Terrain;
                    var category = terrain.m_category;
                    bool walkable = (category == TerrainType.ECategory.Land || category == TerrainType.ECategory.Road)
                        && (terrain.m_allowedPathingAgents & PathFilter.WALKABLE) != 0;
                    if (!walkable) {
                        var hostPosC = PosC.Components.Get(1);
                        LP hostPos = PosC.__f_m_levelPosition(ref hostPosC);
                        if (!grid.GetRandomPosWithSamePathingIslandInRadius(hostPos, 0.75f, 2.5f, out position)) position = hostPos;
                    }
                }
            }
            var playerType = SingletonManager<AssetManager>.Instance.GetFirstAssetOfType<PlayerActorType>();
            Actor actor = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(playerType, position, -1, null, "", a_wrapper.ActorId, false, false, false, 0);
            var local = a_wrapper as PlayerWrapper_Local;
            bool isLocal = local != null;
            if (isLocal) SingletonManager<GridManager>.Instance.SetActiveLevel(local.LocalId, LP.__f_m_level(ref position));
            RotationModule.Component.SetRotation(Actor.__f_m_id(actor), rotation);
            var actionMapC = ActionMapModule.Component.Components.Get(a_wrapper.ActorId);
            actionMapC.ResumePendingAction();
            ActionMapModule.Component.Components.Commit(actionMapC, true);
            if (hasStored) StoredPlayerActorType.TryLoadPlayer(storedId, Actor.__f_m_id(actor));
            SingletonManager<GameDataManager>.Instance.InitPlayerGameData(Actor.__f_m_id(actor), !hasStored);
            if (!isLocal) {
                a_wrapper.PostInitInternal();
                a_wrapper.OnPlayerResolved?.Invoke();
            } else {
                self.TriggerLocalPlayerJoined(local);
            }
            self.OnPlayerJoined?.Invoke(a_wrapper.ActorId);
            self.OnPlayerInfoUpdated?.Invoke(a_wrapper.ActorId);
            if (customise) {
                CustomisationSequenceHelper.OpenMenu(Actor.__f_m_id(actor));
                return;
            }
            // GlobalVars_Logic.TriggerSpawnPlayer, written out as native inlines it.
            var logicVars = GlobalVars.Get<GlobalVars_Logic>();
            int actorId = Actor.__f_m_id(actor);
            var logicC = new LogicComponent(0, actorId, actorId, logicVars.SpawnPlayer);
            LogicSystem.Execute(actorId, actorId, logicC);
        }

        [Restores(PM, "GetSafePlayerSpawnPosition")]
        public static LP GetSafePlayerSpawnPosition() {
            var hostPosC = PosC.Components.Get(1);
            LP hostPos = PosC.__f_m_levelPosition(ref hostPosC);
            var grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LP.__f_m_level(ref hostPos).LevelIndex];
            if (!grid.GetRandomPosWithSamePathingIslandInRadius(hostPos, 0.75f, 2.5f, out LP result)) result = hostPos;
            return result;
        }

        // ---- quick coop / local coop device handling ---------------------------------------------

        [Restores(PM, "ToggleQuickCoop")]
        public static void ToggleQuickCoop(PlayerManager self) {
            if (!self.m_quickCoopEnabled) {
                self.m_enableQuickCoopOnStart = true;
                self.EnableQuickCoop();
            } else {
                self.m_enableQuickCoopOnStart = false;
                self.TryDisableQuickCoop(true);
            }
        }

        [Restores(PM, "EnableQuickCoop")]
        public static void EnableQuickCoop(PlayerManager self) {
            if (self.m_quickCoopEnabled) return;
            var primary = self.LocalPrimaryPlayerWrapper;
            self.m_quickCoopEnabled = true;
            if (primary == null) throw new Exception("Unable to find primary player");
            primary.PlayerInput.neverAutoSwitchControlSchemes = true;   // approx: inlined PlayerInput.set_neverAutoSwitchControlSchemes
            if (self.ActiveLocalActors.Count == 1) self.UnbindAllDevices();
            InputUser.listenForUnpairedDeviceActivity = InputUser.listenForUnpairedDeviceActivity + 1;
            InputUser.onUnpairedDeviceUsed += new Action<InputControl, InputEventPtr>(self.EVENT_OnUnpairedDeviceUsed);
        }

        [Restores(PM, "TryDisableQuickCoop")]
        public static void TryDisableQuickCoop(PlayerManager self, bool a_resetBindings) {
            if (!self.m_quickCoopEnabled) return;
            self.m_quickCoopEnabled = false;
            InputUser.listenForUnpairedDeviceActivity = InputUser.listenForUnpairedDeviceActivity - 1;   // approx: inlined get_listenForUnpairedDeviceActivity (InputUser static fields +0x174, the same read as the getter body at 0x18325CE00)
            InputUser.onUnpairedDeviceUsed -= new Action<InputControl, InputEventPtr>(self.EVENT_OnUnpairedDeviceUsed);
            if (!a_resetBindings) return;
            if (self.ActiveLocalActors.Count == 1) self.DisableLocalCoop();
        }

        [Restores(PM, "EVENT_OnUnpairedDeviceUsed")]
        public static void EVENT_OnUnpairedDeviceUsed(PlayerManager self, InputControl a_control, InputEventPtr a_arg2) {
            if (self.ActiveLocalActors.Count >= 4) return;
            if (!(SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Run)) return;
            if (SingletonManager<RuntimeManager>.Instance.RuntimeState != RuntimeManager.ERuntimeState.Ready) return;
            if (!(a_control is ButtonControl)) return;
            if (!(a_control.device is Gamepad gamepad)) return;
            if (PlayerInput.FindFirstPairedToDevice(gamepad) != null) return;
            if (!ActionMapModule.Component.Components.TryGet(1, out var actionMapC)) return;
            // ActionMapModule.Component.get_ActiveActionMap, read directly as native inlines it.
            var activeMap = ActionMapModule.Component.__f_m_activeActionMapInfo(ref actionMapC).Map;
            if (activeMap == null) return;
            if (!activeMap.IsIdleMap) return;
            SingletonManager<InputManager>.Instance.m_playerInputManager.JoinPlayer(-1, -1, null, (InputDevice)gamepad);
        }

        [Restores(PM, "EnableLocalCoop")]
        public static void EnableLocalCoop(PlayerManager self) {
            var primary = self.LocalPrimaryPlayerWrapper;
            if (primary == null) throw new Exception("Unable to find primary player");
            primary.PlayerInput.neverAutoSwitchControlSchemes = true;   // approx: inlined PlayerInput.set_neverAutoSwitchControlSchemes
            self.UnbindAllDevices();
        }

        [Restores(PM, "DisableLocalCoop")]
        public static void DisableLocalCoop(PlayerManager self) {
            if (self.ActiveLocalActors.Count != 1)
                throw new Exception("Can't disable coop while there is more than one player");
            if (self.m_quickCoopEnabled) return;
            self.LocalPrimaryPlayerWrapper.PlayerInput.neverAutoSwitchControlSchemes = false;   // approx: inlined PlayerInput.set_neverAutoSwitchControlSchemes
            self.UnbindAllDevices();
        }

        // Native folds this method with EnableLocalCoop (same code address).
        [Restores(PM, "BeginWaitForInput")]
        public static void BeginWaitForInput(PlayerManager self) {
            var primary = self.LocalPrimaryPlayerWrapper;
            if (primary == null) throw new Exception("Unable to find primary player");
            primary.PlayerInput.neverAutoSwitchControlSchemes = true;   // approx: inlined PlayerInput.set_neverAutoSwitchControlSchemes
            self.UnbindAllDevices();
        }

        [Restores(PM, "EndWaitForInput")]
        public static void EndWaitForInput(PlayerManager self) {
            if (self.ActiveLocalActors.Count == 1) self.DisableLocalCoop();
        }

        [Restores(PM, "UnbindAllDevices")]
        public static void UnbindAllDevices(PlayerManager self) {
            foreach (InputDevice device in InputSystem.devices) {
                InputUser? user = InputUser.FindUserPairedToDevice(device);
                if (!user.HasValue) continue;
                if (user.GetValueOrDefault().id != self.LocalPrimaryPlayerWrapper.PlayerInput.user.id) continue;
                if (self.LocalPrimaryPlayerWrapper.ActiveControllerType == InputManager.EControlType.MKB && device != null) {
                    if (device is Mouse) continue;
                    if (device is Keyboard) continue;
                }
                if (device == self.LocalPrimaryPlayerWrapper.LastDevice) continue;
                self.LocalPrimaryPlayerWrapper.PlayerInput.user.UnpairDevice(device);
            }
        }

        // ---- ids and counts ---------------------------------------------------------------------

        [Restores(PM, "GetNextPlayerId")]
        public static int GetNextPlayerId(PlayerManager self) {
            var free = new List<int>();
            for (int id = 2; id - 2 < 3; id++) free.Add(id);
            foreach (int used in self.m_players.Keys) free.Remove(used);
            if (free.Count <= 0) throw new Exception("No more player ids available");
            return free[0];
        }

        [Restores(PM, "HasPlayerWithIndex")]
        public static bool HasPlayerWithIndex(PlayerManager self, int a_index) => self.m_players.ContainsKey(a_index);

        [Restores(PM, "GetPlayerCounts")]
        public static (int, int) GetPlayerCounts() {
            if (Mgr == null) return default;
            int local = 0;
            int total = 0;
            foreach (var wrapper in Mgr.m_allWrappers) {
                total++;
                if (wrapper is PlayerWrapper_Local) local++;
            }
            return (local, total);
        }

        [Restores(PM, "IsLocalPrimaryPlayer")]
        public static bool IsLocalPrimaryPlayer(int a_agentId) => Mgr.LocalPrimaryPlayerWrapper.ActorId == a_agentId;

        // ---- network players --------------------------------------------------------------------

        [Restores(PM, "RegisterClientPlayer")]
        public static void RegisterClientPlayer(PlayerManager self, int a_actorId) {
            var primary = self.LocalPrimaryPlayerWrapper;
            if (primary.ActorId == -1) {
                self.AssignIdToWrapper(primary, a_actorId);
                return;
            }
            if (!self.HasPendingWrapper(a_actorId, out PlayerWrapper_Local pending)) return;
            self.AssignIdToWrapper(pending, a_actorId);   // approx: inlined AssignIdToWrapper
            var posC = PosC.Components.Get(a_actorId);
            ref LP levelPos = ref PosC.__f_m_levelPosition(ref posC);
            SingletonManager<GridManager>.Instance.SetActiveLevel(pending.LocalId, LP.__f_m_level(ref levelPos));
            SingletonManager<GameDataManager>.Instance.InitPlayerGameData(a_actorId, true);
            // TriggerLocalPlayerJoined, written out as native inlines it.
            if (pending.LocalId != ELocalPlayerId.Primary) {
                self.OnLocalPlayerJoined?.Invoke(pending.LocalId);
                pending.PostInitInternal();
                pending.OnPlayerResolved?.Invoke();
            }
            self.OnPlayerJoined?.Invoke(pending.ActorId);
        }

        [Restores(PM, "RegisterRemotePlayer")]
        public static void RegisterRemotePlayer(PlayerManager self, int a_actorId) {
            var component = PlayerActorType.Component.Components.Get(a_actorId);
            self.GetOrCreateRemoteWrapper(a_actorId, ref component);
        }

        [Restores(PM, "HostCreateRemotePlayer")]
        public static void HostCreateRemotePlayer(PlayerManager self, int a_actor, ref PlayerActorType.Component a_component) {
            var wrapper = self.GetOrCreateRemoteWrapper(a_actor, ref a_component);
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actor, out _)) self.AddPlayerToGame(wrapper);
        }

        [Restores(PM, "GetOrCreateRemoteWrapper")]
        public static PlayerWrapper_Remote GetOrCreateRemoteWrapper(PlayerManager self, int a_actorId, ref PlayerActorType.Component a_component) {
            if (self.m_players.TryGetValue(a_actorId, out var existing)) {
                if (existing is PlayerWrapper_Remote remote) return remote;
                throw new Exception(string.Format("Already have a wrapper for {0} and it is not remote??!", a_actorId));
            }
            var gameObject = new GameObject(string.Format("RemotePlayer_{0}", a_actorId));
            gameObject.transform.SetParent(self.transform, true);
            var wrapper = gameObject.AddComponent<PlayerWrapper_Remote>();
            self.m_allWrappers.Add(wrapper);
            self.AnalyticsUpdateNumPlayers();
            wrapper.Init();
            self.AssignIdToWrapper(wrapper, a_actorId);
            // PlayerWrapperIdentityModule.TrySetFromComponent, written out as native inlines it.
            var identity = wrapper.m_identity;
            if (identity == null) throw new NullReferenceException();
            string filename = a_component.SerializationFilename;
            if (filename != null && filename.Length > 0) identity.m_serializationFilename = a_component.SerializationFilename;
            if (SingletonManager<ActorManager>.Instance.HasActor(a_actorId, true)) {
                wrapper.PostInitInternal();
                wrapper.OnPlayerResolved?.Invoke();
            }
            return wrapper;
        }

        [Restores(PM, "OnCreatePlayerFailed")]
        public static void OnCreatePlayerFailed(PlayerManager self, NetworkMessage_CreatePlayer a_msg) {
            foreach (var wrapper in self.m_allWrappers) {
                if (!(wrapper is PlayerWrapper_Local local)) continue;
                if (!local.m_identity.Matches(a_msg.Identity)) continue;
                ELocalPlayerId localId = local.LocalId;
                self.RemoveWrapper(local, -1, false, out _, out _);
                UnityEngine.Object.Destroy(local.gameObject);
                self.LocalPlayerLeft(localId);
                break;
            }
        }

        [Restores(PM, "TriggerLocalPlayerJoined")]
        public static void TriggerLocalPlayerJoined(PlayerManager self, PlayerWrapper_Local a_wrapper) {
            if (a_wrapper.LocalId == ELocalPlayerId.Primary) return;
            self.OnLocalPlayerJoined?.Invoke(a_wrapper.LocalId);
            a_wrapper.PostInitInternal();
            a_wrapper.OnPlayerResolved?.Invoke();
        }

        [Restores(PM, "AnalyticsUpdateNumPlayers")]
        public static void AnalyticsUpdateNumPlayers(PlayerManager self) {
            CrashReportHandler.SetUserMetadata("num_all_players", self.m_allWrappers.Count.ToString());   // approx: inlined Int32.ToString() = Number.FormatInt32(value, null, null)
            CrashReportHandler.SetUserMetadata("num_local_players", self.m_localPlayers.Count.ToString());   // approx: inlined Int32.ToString() = Number.FormatInt32(value, null, null)
        }

        [Restores(PM, "HasPendingWrapper")]
        public static bool HasPendingWrapper(PlayerManager self, int a_actorId, out PlayerWrapper_Local a_localWrapper) {
            if (!PlayerActorType.Component.Components.TryGet(a_actorId, out _))
                Log.Error((object)string.Format("No player actor type component for {0}", a_actorId));
            foreach (var wrapper in self.m_localPlayers.Values) {
                if (wrapper.ActorId != -1) continue;
                if (!wrapper.m_identity.Matches(a_actorId)) continue;
                a_localWrapper = wrapper;
                return true;
            }
            a_localWrapper = null;
            return false;
        }

        [Restores(PM, "EVENT_OnOptionsChanged")]
        public static void EVENT_OnOptionsChanged(PlayerManager self, EOptionsKeys a_optionsKey) {
            if (!GameOptions.Options.TryGetParam<OptionParam_Permission>(a_optionsKey, out var param)) return;
            var options = GameOptions.Options;
            bool defaultValue = (param.Permission & param.Source.DefaultPermissions) == param.Permission;
            // PlatformOptions.GetOption(EOptionsKeys, bool), written out as native inlines it.
            bool value = options.GetOption(a_optionsKey, defaultValue ? 1 : 0) == 1;
            PlayerPermissionSO.OnPermissionChanged(param.Source, param.Permission, value);
        }
    }

    public static class R10PlayerInputSub {
        // Native body is a bare return.
        [Restores("Core.Player.PlayerInputSubManager", "OnGameExitInternal")]
        public static void OnGameExitInternal(PlayerInputSubManager self) { }
    }
}
