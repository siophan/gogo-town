using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.InputActions;
using Core.Actors.Modules;
using Core.Audio;
using Core.Calendar;
using Core.Cameras;
using Core.Commands;
using Core.Common;
using Core.Debugging;
using Core.Input;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Player;
using Core.Sim.Systems;
using Core.States;
using Core.Types;
using UnityEngine;
using UnityEngine.InputSystem;
using AMComp = Core.Actors.Modules.ActionMapModule.Component;
using AMInfo = Core.Actors.Modules.ActionMapModule.Component.ActionMapInfo;
using InputData = Core.Player.PlayerInputSubManager.Data;
using IInstance = Core.Actors.InputActions.PlayerInputAction.IInstance;
using MoveInstance = Core.Player.PlayerInputAction_Move.PlayerInputAction_Move_Instance;
using DefaultInstance = Core.Player.PlayerInputAction_Default.PlayerInputAction_Default_Instance;
using FishingInstance = Core.Player.PlayerInputAction_Fishing.PlayerInputAction_Fishing_Instance;
using ToolsInstance = Core.Player.PlayerInputAction_Tools.PlayerInputAction_Tools_Instance;
using DrivingInstance = Core.Player.PlayerInputAction_Driving.PlayerInputAction_Driving_Instance;

namespace GGT.Recovery.States {
    // Local player input -> MoveableModule.Component, translated from native code
    // (Recovery/isil-annotated/PlayerInputSubManager*.txt, PlayerInputAction*.txt, ActionMapModule_NestedType_Component.txt,
    // PlayerWrapperInputModule.txt, RepeatingInput.txt).
    //
    // Chain: GameState_Run_In.BeginGame -> ActionMapModule.Component.ResumePendingAction -> PushMap -> ActivateTopMap ->
    // ActivateMap -> PlayerInputSubManager.StartInputAction -> Data.StartAction -> PlayerInputAction.GetInstance ->
    // Instance.OnBegin (EnableMaps / InitActions / RegisterEventsInternal). From then on:
    //   Unity Input System -> PlayerWrapper_Local.HandleOnActionTriggered -> PlayerInputActions.HandleOnActionTriggered ->
    //   PlayerInputAction_Move_Instance.INPUT_OnMove -> CameraManager.OrientInputToCameraDirection -> Data.SetMoveVal, and
    //   PlayerManager.DoUpdate -> PlayerInputSubManager.DoUpdate -> IMoveAction.UpdateMovement ->
    //   MoveableModule.Component.SetHeadingCollidable(new Vector3(x, 0, y)) + Commit.
    public static class RestoredPlayerMovement {
        const string AMC = "Core.Actors.Modules.ActionMapModule/Component";
        const string AMI = "Core.Actors.Modules.ActionMapModule/Component/ActionMapInfo";
        const string PISM = "Core.Player.PlayerInputSubManager";
        const string DATA = "Core.Player.PlayerInputSubManager/Data";
        const string PIA = "Core.Actors.InputActions.PlayerInputAction";
        const string INST = "Core.Actors.InputActions.PlayerInputAction/Instance`1";
        const string MOVE = "Core.Player.PlayerInputAction_Move";
        const string MOVEI = "Core.Player.PlayerInputAction_Move/PlayerInputAction_Move_Instance";
        const string DEF = "Core.Player.PlayerInputAction_Default";
        const string DEFI = "Core.Player.PlayerInputAction_Default/PlayerInputAction_Default_Instance";
        const string WIM = "Core.Input.Wrapper.PlayerWrapperInputModule";
        const string REP = "Core.Input.RepeatingInput";
        const string PM = "Core.Player.PlayerManager";

        // ======================= ActionMapModule.Component.ActionMapInfo =======================
        [Restores(AMI, ".ctor")]
        public static void ActionMapInfo_Ctor(ref AMInfo self, ActionMap a_map, int a_provider) {
            self.Map = a_map;
            self.Provider = a_provider;
        }

        [Restores(AMI, "EqualsInfo")]
        public static bool ActionMapInfo_EqualsInfo(ref AMInfo self, AMInfo a_info) =>
            self.Map == a_info.Map && self.Provider == a_info.Provider;

        [Restores(AMI, "ToString")]
        public static string ActionMapInfo_ToString(ref AMInfo self) => string.Format("Map:{0}, Provider:{1}", self.Map, self.Provider);

        static AMInfo Info(ActionMap a_map, int a_provider) {
            var info = default(AMInfo);
            info.Map = a_map;
            info.Provider = a_provider;
            return info;
        }

        // ======================= ActionMapModule.Component (map stack) =======================
        [Restores(AMC, "get_ActiveActionMapInfo")]
        public static AMInfo AMC_get_ActiveActionMapInfo(ref AMComp self) => AMComp.__f_m_activeActionMapInfo(ref self);

        [Restores(AMC, "get_ActiveActionMap")]
        public static ActionMap AMC_get_ActiveActionMap(ref AMComp self) => AMComp.__f_m_activeActionMapInfo(ref self).Map;

        [Restores(AMC, "get_ActionMaps")]
        public static List<AMInfo> AMC_get_ActionMaps(ref AMComp self) => AMComp.__f_m_actionMapInfo(ref self);

        [Restores(AMC, "SetActiveAsPending")]
        public static void AMC_SetActiveAsPending(ref AMComp self) {
            AMComp.__f_m_pendingActionMap(ref self) = AMComp.__f_m_activeActionMapInfo(ref self).Map;
            AMComp.__f_m_pendingActionMapId(ref self) = AMComp.__f_m_activeActionMapInfo(ref self).Provider;
        }

        [Restores(AMC, "SetPending")]
        public static void AMC_SetPending(ref AMComp self, ActionMap a_actionMap, int a_id) {
            AMComp.__f_m_pendingActionMap(ref self) = a_actionMap;
            AMComp.__f_m_pendingActionMapId(ref self) = a_id;
        }

        // Players get their module's map as "pending" in ActionMapModule.InitInternal; GameState_Run_In.BeginGame resumes it.
        [Restores(AMC, "ResumePendingAction")]
        public static void AMC_ResumePendingAction(ref AMComp self) {
            var pending = AMComp.__f_m_pendingActionMap(ref self);
            if (pending == null) return;
            if (AMComp.__f_m_activeActionMapInfo(ref self).Map == pending) self.ActivateTopMap(false);
            else self.PushMap(pending, AMComp.__f_m_pendingActionMapId(ref self), false);
            AMComp.__f_m_pendingActionMap(ref self) = null;
        }

        [Restores(AMC, "PushMap")]
        public static void AMC_PushMap(ref AMComp self, ActionMap a_map, int a_sourceId, bool a_clearActivatedState) {
            if (a_sourceId == -1) a_sourceId = self.ActorId;
            if (AMComp.__f_m_actionMapInfo(ref self) == null) AMComp.__f_m_actionMapInfo(ref self) = new List<AMInfo>();
            if (AMComp.__f_m_activeActionMapInfo(ref self).Map == a_map) return;
            var infos = AMComp.__f_m_actionMapInfo(ref self);
            if (infos.Count > 0) self.TryDeactivateMap(infos[infos.Count - 1]);
            AMComp.__f_m_actionMapInfo(ref self).Add(Info(a_map, a_sourceId));
            self.ActivateTopMap(a_clearActivatedState);
        }

        // Removes the topmost entry whose map equals a_map (the customisation menu pushes and pops a null map).
        [Restores(AMC, "PopMap")]
        public static void AMC_PopMap(ref AMComp self, ActionMap a_map) {
            if (AMComp.__f_m_actionMapInfo(ref self) == null) return;
            for (int i = AMComp.__f_m_actionMapInfo(ref self).Count - 1; i >= 0; i--) {
                if (!(AMComp.__f_m_actionMapInfo(ref self)[i].Map == a_map)) continue;
                var infos = AMComp.__f_m_actionMapInfo(ref self);
                var info = infos[i];
                int count = infos.Count;
                infos.RemoveAt(i);
                bool wasTop = i == count - 1;
                if (self.ActorId == 1 && AMComp.__f_m_actionMapInfo(ref self).Count == 0)
                    Debug.LogException(new Exception("Get Anthony Now! Last map popped off the stack"));
                if (wasTop) {
                    self.TryDeactivateMap(info);
                    self.ActivateTopMap(true);
                }
                return;
            }
        }

        [Restores(AMC, "TryDeactivateMap")]
        public static void AMC_TryDeactivateMap(ref AMComp self, AMInfo a_map) {
            if (!a_map.EqualsInfo(AMComp.__f_m_activeActionMapInfo(ref self))) return;
            if (AMComp.__f_m_activeActionMapInfo(ref self).Map != null) {
                int id = self.ActorId;
                if (id >= 1 && id <= 4) {
                    if (SingletonManager<PlayerManager>.Instance.IsLocalPlayer(id)) {
                        PlayerInputSubManager.Instance.FinishInputAction(id, AMComp.__f_m_activeActionMapInfo(ref self).Map.InputMap);
                    } else if (NetworkState.IsOnlineCoopHost) {
                        SingletonManager<ServerManager>.Instance.m_playerInputActions[id] = null;
                        var input = AMComp.__f_m_activeActionMapInfo(ref self).Map.InputMap;
                        if (input != null) input.DoCancel(id);
                    }
                }
                // Inlined ActionMap.OnExit.
                var map = AMComp.__f_m_activeActionMapInfo(ref self).Map;
                id = self.ActorId;
                if (id > 0 && map.OnExitLogic != null) LogicSystem.Execute(0, id, id, map.OnExitLogic.VariableGroup);
            }
            self.Activated = false;
            AMComp.__f_m_activeActionMapInfo(ref self) = default;
        }

        [Restores(AMC, "ActivateTopMap")]
        public static void AMC_ActivateTopMap(ref AMComp self, bool a_clearActivatedState) {
            var infos = AMComp.__f_m_actionMapInfo(ref self);
            AMInfo top;
            if (infos.Count > 0) {
                top = infos[infos.Count - 1];
            } else {
                top = Info(self.Source.ActionMap, 0);
                infos.Add(top);
            }
            self.ActivateMap(top, a_clearActivatedState);
        }

        [Restores(AMC, "ActivateMap")]
        public static void AMC_ActivateMap(ref AMComp self, AMInfo a_map, bool a_clearActivatedState) {
            if (a_clearActivatedState && self.Activated) {
                self.Activated = false;
                Debug.LogException(new Exception("Activating a new map on while the current map is activated"));
            }
            AMComp.__f_m_activeActionMapInfo(ref self) = a_map;
            if (AMComp.__f_m_activeActionMapInfo(ref self).Map == null) return;
            int id = self.ActorId;
            if (id >= 1 && id <= 4) {
                if (SingletonManager<PlayerManager>.Instance.IsLocalPlayer(id))
                    PlayerInputSubManager.Instance.StartInputAction(id, AMComp.__f_m_activeActionMapInfo(ref self).Map.InputMap);
                else if (NetworkState.IsOnlineCoopHost)
                    SingletonManager<ServerManager>.Instance.m_playerInputActions[id] = AMComp.__f_m_activeActionMapInfo(ref self).Map.InputMap;
            }
            // Inlined ActionMap.OnEnter.
            var map = AMComp.__f_m_activeActionMapInfo(ref self).Map;
            id = self.ActorId;
            if (id <= 0) return;
            if (map.OnEnterLogic != null) LogicSystem.Execute(0, id, id, map.OnEnterLogic.VariableGroup);
            if (!map.CanPlayerHoldItems && id <= 4) HoldModule.Component.TerminateHold_Player(id);
        }

        [Restores(AMC, "HasMap")]
        public static bool AMC_HasMap(ref AMComp self, ActionMap a_map) {
            foreach (var info in AMComp.__f_m_actionMapInfo(ref self))
                if (info.Map == a_map) return true;
            return false;
        }

        [Restores(AMC, "HasMap")]
        public static bool AMC_HasMap(ref AMComp self, ActionMap a_map, int a_providerId) {
            foreach (var info in AMComp.__f_m_actionMapInfo(ref self))
                if (info.Map == a_map && info.Provider == a_providerId) return true;
            return false;
        }

        // ======================= PlayerManager (wrapper lookups used by the chain) =======================
        [Restores(PM, "TryGetActorIdToLocalWrapper")]
        public static bool PM_TryGetActorIdToLocalWrapper(PlayerManager self, int a_playerId, out PlayerWrapper_Local a_wrapper) {
            a_wrapper = null;
            if (!self.m_players.TryGetValue(a_playerId, out var wrapper)) return false;
            if (!(wrapper is PlayerWrapper_Local local)) return false;
            a_wrapper = local;
            return true;
        }

        [Restores(PM, "GetLocalWrapper")]
        public static PlayerWrapper_Local PM_GetLocalWrapper(PlayerManager self, ELocalPlayerId a_playerId) {
            if (self.m_localPlayers.TryGetValue(a_playerId, out var wrapper)) return wrapper;
            throw new Exception(string.Format("Unable to find local player with id {0}", a_playerId));
        }

        [Restores(PM, "IdToLocalId")]
        public static ELocalPlayerId PM_IdToLocalId(int a_actorId) {
            if (a_actorId != -1 && SingletonManager<PlayerManager>.Instance.TryGetActorIdToLocalWrapper(a_actorId, out var wrapper))
                return PlayerWrapper_Local.__bf_LocalId(wrapper);
            return (ELocalPlayerId)(-1);
        }

        [Restores(PM, "IsPlayer")]
        public static bool PM_IsPlayer(int a_agentId) => a_agentId >= 1 && a_agentId <= 4;

        // ======================= PlayerWrapperInputModule =======================
        [Restores(WIM, "get_InputPauseOverride")]
        public static StateHandler<bool> WIM_get_InputPauseOverride(PlayerWrapperInputModule self) => self.m_inputPauseOverrides;

        [Restores(WIM, "OnCreated")]
        public static void WIM_OnCreated(PlayerWrapperInputModule self) {
            self.m_inputPauseOverrides = new StateHandler<bool>(false, StateHandler<bool>.TrueIfAnyTrue);
            self.m_inputPauseOverrides.OnChanged.AddListener(self.OnInputPauseChanged);
            // Inlined Data constructor (ActionInstances) + object initialiser.
            var data = new InputData();
            data.ActionInstances = new Dictionary<PlayerInputAction, IInstance>();
            data.Wrapper = self.LocalSource;
            data.Action = null;
            self.Data = data;
            data.SetMoveVal(Vector2.zero);
        }

        [Restores(WIM, "OnDisposed")]
        public static void WIM_OnDisposed(PlayerWrapperInputModule self, bool a_isQuitting) {
            if (self.m_inputPauseOverrides != null) self.m_inputPauseOverrides.OnChanged.RemoveListener(self.OnInputPauseChanged);
            if (self.Data.Action != null) self.Data.Action.OnFinish(self.Data, true);
            self.Data.Action = null;
        }

        [Restores(WIM, "OnCleanInternal")]
        public static void WIM_OnCleanInternal(PlayerWrapperInputModule self) {
            if (self.Data.Action != null) self.Data.Action.OnFinish(self.Data, true);
            self.Data.Action = null;
        }

        [Restores(WIM, "OnInputPauseChanged")]
        public static void WIM_OnInputPauseChanged(PlayerWrapperInputModule self, bool a_obj) {
            if (!a_obj) {
                PlayerWrapperInputModule.__bf_IsBlocked(self) = false;
                PlayerWrapper_Local.__bf_PlayerInput(self.LocalSource).ActivateInput();
                return;
            }
            PlayerWrapperInputModule.__bf_IsBlocked(self) = true;
            PlayerWrapper_Local.__bf_PlayerInput(self.LocalSource).DeactivateInput();
            self.LocalSource.m_inputModule.Data.SetMoveVal(Vector2.zero);
            if (!NetworkState.IsOnlineCoopClient) return;
            int actorId = PlayerWrapperBase.__bf_ActorId(PlayerWrapperModule.__bf_Source(self.LocalSource.m_inputModule));
            if (MoveableModule.Component.Components.TryGet(actorId, out MoveableModule.Component moveable)) {
                moveable.ClearMovement();
                moveable.Commit(true);
            }
        }

        // ======================= PlayerInputSubManager.Data =======================
        [Restores(DATA, ".ctor")]
        public static void Data_Ctor(InputData self) => self.ActionInstances = new Dictionary<PlayerInputAction, IInstance>();

        [Restores(DATA, "get_MoveVal")]
        public static Vector2 Data_get_MoveVal(InputData self) => InputData.__f_m_moveVal(self);

        [Restores(DATA, "set_MoveVal")]
        public static void Data_set_MoveVal(InputData self, Vector2 value) {
            InputData.__f_m_moveVal(self) = value;
            if (value != Vector2.zero) InputData.__bf_LastMoveValue(self) = InputData.__f_m_moveVal(self);
        }

        [Restores(DATA, "ClearMoveValue")]
        public static void Data_ClearMoveValue(InputData self) {
            InputData.__f_m_moveVal(self) = Vector2.zero;
            InputData.__bf_LastMoveValue(self) = Vector2.zero;
        }

        [Restores(DATA, "SetMoveVal")]
        public static void Data_SetMoveVal(InputData self, Vector2 a_moveVal) {
            if (InputData.__bf_MoveBlocked(self) > 0f) {
                self.ClearMoveValue();
                return;
            }
            // Inlined MoveVal setter.
            InputData.__f_m_moveVal(self) = a_moveVal;
            if (a_moveVal != Vector2.zero) InputData.__bf_LastMoveValue(self) = InputData.__f_m_moveVal(self);
        }

        [Restores(DATA, "BlockMovement")]
        public static void Data_BlockMovement(InputData self, float a_duration) => InputData.__bf_MoveBlocked(self) = a_duration;

        static IInstance GetOrCreateInstance(InputData self, PlayerInputAction a_action) {
            if (!self.ActionInstances.TryGetValue(a_action, out var instance)) {
                instance = a_action.GetInstance(self.Wrapper);
                self.ActionInstances[a_action] = instance;
            }
            return instance;
        }

        [Restores(DATA, "StartAction")]
        public static void Data_StartAction(InputData self, PlayerInputAction a_action, IInstance a_prevAction) {
            self.Action = GetOrCreateInstance(self, a_action);
            // Recovery diagnostic (not in native): one line per action start, so the log shows the input chain coming up.
            Debug.Log("[Recovery] Input action started: " + a_action.name + " (" + self.Action.GetType().Name + ") for " + self.Wrapper);
            self.Action.OnBegin(self, a_prevAction);
        }

        [Restores(DATA, "EndAction")]
        public static void Data_EndAction(InputData self, IInstance a_action) {
            if (a_action != self.Action) return;
            self.PrevAction = self.Action;
            self.Action = null;
        }

        [Restores(DATA, "GetInstance")]
        public static IInstance Data_GetInstance(InputData self, PlayerInputAction a_action) => GetOrCreateInstance(self, a_action);

        [Restores(DATA, "IsControlBlocked")]
        public static bool Data_IsControlBlocked(InputData self, InputAction.CallbackContext a_context) {
            if (InputData.__f_m_blockedControl(self) == null) return false;
            if (a_context.control != InputData.__f_m_blockedControl(self)) return false;
            if (0.25 > a_context.time - InputData.__f_m_blockedTime(self)) return true;
            InputData.__f_m_blockedControl(self) = null;
            return false;
        }

        [Restores(DATA, "BlockControl")]
        public static void Data_BlockControl(InputData self, InputAction.CallbackContext a_context) {
            InputData.__f_m_blockedControl(self) = a_context.control;
            InputData.__f_m_blockedTime(self) = a_context.time;
        }

        [Restores(DATA, "BlockControl")]
        public static void Data_BlockControl(InputData self, InputControl a_control, double a_time) {
            InputData.__f_m_blockedControl(self) = a_control;
            InputData.__f_m_blockedTime(self) = a_time;
        }

        [Restores(DATA, "SuccessfulInput")]
        public static void Data_SuccessfulInput(InputData self, IInstance a_action) => self.LastInstanceWithInput = a_action;

        // ======================= PlayerInputSubManager =======================
        [Restores(PISM, "Init")]
        public static void PISM_Init(PlayerInputSubManager self) => PlayerInputSubManager.Instance = self;

        [Restores(PISM, "PostInit")]
        public static void PISM_PostInit(PlayerInputSubManager self) => self.UpdateCurrentAction();

        [Restores(PISM, "GetInputData")]
        public static InputData PISM_GetInputData(PlayerInputSubManager self, ELocalPlayerId a_playerId) {
            if (!SingletonManager<PlayerManager>.Instance.m_localPlayers.TryGetValue(a_playerId, out var wrapper)) return null;
            return wrapper.m_inputModule.Data;
        }

        [Restores(PISM, "StartInputAction")]
        public static void PISM_StartInputAction(PlayerInputSubManager self, int a_playerId, PlayerInputAction a_action) {
            if (SingletonManager<PlayerManager>.Instance.TryGetActorIdToLocalWrapper(a_playerId, out var wrapper))
                self.StartInputAction(PlayerWrapper_Local.__bf_LocalId(wrapper), a_action);
        }

        [Restores(PISM, "StartInputAction")]
        public static void PISM_StartInputAction(PlayerInputSubManager self, ELocalPlayerId a_playerId, PlayerInputAction a_action) {
            var data = self.GetInputData(a_playerId);
            if (data == null) return;
            if (data.Action != null) {
                if (data.Action.ActionSource == a_action) return;
                data.Action.OnFinish(data, false);
                if (data.Action is IMoveAction move) move.UpdateMovement(data);
                data.EndAction(data.Action);
            }
            if (a_action != null) data.StartAction(a_action, data.PrevAction);
        }

        [Restores(PISM, "FinishInputAction")]
        public static void PISM_FinishInputAction(PlayerInputSubManager self, int a_playerId, PlayerInputAction a_action) {
            if (SingletonManager<PlayerManager>.Instance.TryGetActorIdToLocalWrapper(a_playerId, out var wrapper))
                self.FinishInputAction(PlayerWrapper_Local.__bf_LocalId(wrapper), a_action);
        }

        [Restores(PISM, "FinishInputAction")]
        public static void PISM_FinishInputAction(PlayerInputSubManager self, ELocalPlayerId a_playerId, PlayerInputAction a_action) {
            if (a_action == null) return;
            var data = self.GetInputData(a_playerId);
            if (data == null || data.Action == null) return;
            if (!(data.Action.ActionSource == a_action))
                throw new Exception(string.Format("Attempting to exit action {0}, when active action is {1}", a_action, data.Action));
            data.Action.Finish();
            if (data.Action is IMoveAction move) move.UpdateMovement(data);
            self.UpdateCurrentAction(a_playerId);
            data.EndAction(data.Action);
        }

        [Restores(PISM, "DoUpdate")]
        public static void PISM_DoUpdate(PlayerInputSubManager self, float a_deltaTime) {
            self.UpdateCurrentAction();
            foreach (var id in SingletonManager<PlayerManager>.Instance.LocalPlayerIds) {
                var data = SingletonManager<PlayerManager>.Instance.GetLocalWrapper(id).m_inputModule.Data;
                if (InputData.__bf_MoveBlocked(data) > 0f) InputData.__bf_MoveBlocked(data) -= a_deltaTime;
                if (data.Action == null) continue;
                data.Action.OnUpdate(data, a_deltaTime);
                if (data.Action is IMoveAction move) move.UpdateMovement(data);
            }
            if (NetworkState.IsOnlineCoop && NetworkState.IsHostMachine) {
                foreach (var wrapper in SingletonManager<PlayerManager>.Instance.m_players.Values) {
                    if (!(wrapper is PlayerWrapper_Remote remote)) continue;
                    int actorId = PlayerWrapperBase.__bf_ActorId(remote);
                    if (!ActionTargetModule.Component.Components.TryGet(actorId, out ActionTargetModule.Component target)) return;
                    target.TryProcessAutoInput(actorId);
                }
            }
            self.UpdateCurrentAction();
        }

        [Restores(PISM, "DoLateUpdate")]
        public static void PISM_DoLateUpdate(PlayerInputSubManager self, float a_deltaTime) {
            self.UpdateCurrentAction();
            foreach (var id in SingletonManager<PlayerManager>.Instance.LocalPlayerIds) {
                var data = SingletonManager<PlayerManager>.Instance.GetLocalWrapper(id).m_inputModule.Data;
                if (data.Action != null) data.Action.OnLateUpdate(data, a_deltaTime);
            }
            self.UpdateCurrentAction();
        }

        [Restores(PISM, "UpdateCurrentAction")]
        public static void PISM_UpdateCurrentAction(PlayerInputSubManager self) {
            foreach (var id in SingletonManager<PlayerManager>.Instance.LocalPlayerIds) self.UpdateCurrentAction(id);
        }

        // Ends the current action once it has flagged itself finished.
        [Restores(PISM, "UpdateCurrentAction")]
        public static void PISM_UpdateCurrentAction(PlayerInputSubManager self, ELocalPlayerId a_playerId) {
            var data = self.GetInputData(a_playerId);
            if (data.Action == null || !data.Action.IsFinished) return;
            data.Action.OnFinish(data, false);
            if (data.Action is IMoveAction move) move.UpdateMovement(data);
            data.EndAction(data.Action);
        }

        [Restores(PISM, "SetMoveVal")]
        public static void PISM_SetMoveVal(PlayerInputSubManager self, PlayerWrapper_Local a_wrapper, Vector2 a_value) =>
            a_wrapper.m_inputModule.Data.SetMoveVal(a_value);

        // ======================= PlayerInputAction (ScriptableObject) =======================
        [Restores(PIA, "GetInstance")]
        public static IInstance PIA_GetInstance(PlayerInputAction self, PlayerWrapper_Local a_wrapperLocal) =>
            new PlayerInputAction.Instance<PlayerInputAction>(a_wrapperLocal, self);

        [Restores(PIA, "HasAction")]
        public static bool PIA_HasAction(PlayerInputAction self, InputActionReference a_ref) {
            var actions = self.m_inputActions;
            for (int i = 0; i < actions.Length; i++)
                if (actions[i].Equals(a_ref)) return true;
            return false;
        }

        [Restores(PIA, "DoCancel")]
        public static void PIA_DoCancel(PlayerInputAction self, int a_playerId) {
            if (!NetworkState.IsHostMachine) return;
            if (self.OnCancelOnlyOnCinematic && !(SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Cinematic)) return;
            if (self.OnCancel != null) LogicSystem.Execute(0, a_playerId, a_playerId, self.OnCancel.VariableGroup);
        }

        [Restores(MOVE, "GetInstance")]
        public static IInstance Move_GetInstance(PlayerInputAction_Move self, PlayerWrapper_Local a_wrapperLocal) =>
            new MoveInstance(a_wrapperLocal, self);

        [Restores(DEF, "GetInstance")]
        public static IInstance Default_GetInstance(PlayerInputAction_Default self, PlayerWrapper_Local a_wrapperLocal) =>
            new DefaultInstance(a_wrapperLocal, self);

        [Restores("Core.Player.PlayerInputAction_Fishing", "GetInstance")]
        public static IInstance Fishing_GetInstance(PlayerInputAction_Fishing self, PlayerWrapper_Local a_wrapperLocal) =>
            new FishingInstance(a_wrapperLocal, self);

        [Restores("Core.Player.PlayerInputAction_Tools", "GetInstance")]
        public static IInstance Tools_GetInstance(PlayerInputAction_Tools self, PlayerWrapper_Local a_wrapperLocal) =>
            new ToolsInstance(a_wrapperLocal, self);

        [Restores("Core.Player.PlayerInputAction_Driving", "GetInstance")]
        public static IInstance Driving_GetInstance(PlayerInputAction_Driving self, PlayerWrapper_Local a_wrapperLocal) =>
            new DrivingInstance(a_wrapperLocal, self);

        // ======================= PlayerInputAction.Instance<T> =======================
        // The constructor body (native Instance`1::.ctor): repeating-input table, wrapper, source, one RepeatingInput per
        // repeating action reference.
        static void InitInstance<T>(PlayerInputAction.Instance<T> self, PlayerWrapper_Local a_wrapperLocal, T a_action) where T : PlayerInputAction {
            PlayerInputAction.Instance<T>.__f_m_repeatingInputs(self) = new Dictionary<InputActionReference, RepeatingInput>();
            PlayerInputAction.Instance<T>.__bf_WrapperLocal(self) = a_wrapperLocal;
            PlayerInputAction.Instance<T>.__bf_Source(self) = a_action;
            var repeating = a_action.m_repeatingActions;
            if (repeating == null) return;
            for (int i = 0; i < repeating.Length; i++)
                PlayerInputAction.Instance<T>.__f_m_repeatingInputs(self)[repeating[i]] = new RepeatingInput(self, PlayerInputAction.Instance<T>.__bf_WrapperLocal(self));
        }

        [Restores(INST, ".ctor")]
        public static void Instance_Ctor<T>(PlayerInputAction.Instance<T> self, PlayerWrapper_Local a_wrapperLocal, T a_action) where T : PlayerInputAction {
            // approx: the placeholder constructors of the derived instance types chain to this one with (null, null) and
            // their own .ctor helper (below) redoes the work with the real arguments, so the null call is skipped here.
            // Native dereferences a_action unconditionally.
            if ((object)a_action == null) return;
            InitInstance(self, a_wrapperLocal, a_action);
        }

        [Restores(MOVEI, ".ctor")]
        public static void MoveInstance_Ctor(MoveInstance self, PlayerWrapper_Local a_wrapperLocal, PlayerInputAction_Move a_action) {
            if ((object)a_action == null) return;   // approx: see Instance_Ctor (chained from a derived placeholder ctor)
            InitInstance(self, a_wrapperLocal, a_action);
        }

        [Restores(DEFI, ".ctor")]
        public static void DefaultInstance_Ctor(DefaultInstance self, PlayerWrapper_Local a_wrapperLocal, PlayerInputAction_Move a_action) =>
            InitInstance(self, a_wrapperLocal, a_action);

        [Restores("Core.Player.PlayerInputAction_Fishing/PlayerInputAction_Fishing_Instance", ".ctor")]
        public static void FishingInstance_Ctor(FishingInstance self, PlayerWrapper_Local a_wrapperLocal, PlayerInputAction_Move a_action) =>
            InitInstance(self, a_wrapperLocal, a_action);

        [Restores("Core.Player.PlayerInputAction_Tools/PlayerInputAction_Tools_Instance", ".ctor")]
        public static void ToolsInstance_Ctor(ToolsInstance self, PlayerWrapper_Local a_wrapperLocal, PlayerInputAction_Move a_action) =>
            InitInstance(self, a_wrapperLocal, a_action);

        [Restores("Core.Player.PlayerInputAction_Driving/PlayerInputAction_Driving_Instance", ".ctor")]
        public static void DrivingInstance_Ctor(DrivingInstance self, PlayerWrapper_Local a_wrapperLocal, PlayerInputAction_Driving a_action) =>
            InitInstance<PlayerInputAction_Move>(self, a_wrapperLocal, a_action);

        [Restores(INST, "get_ActionSource")]
        public static PlayerInputAction Instance_get_ActionSource<T>(PlayerInputAction.Instance<T> self) where T : PlayerInputAction =>
            PlayerInputAction.Instance<T>.__bf_Source(self);

        [Restores(INST, "get_Actions")]
        public static PlayerInputActions Instance_get_Actions<T>(PlayerInputAction.Instance<T> self) where T : PlayerInputAction =>
            self.WrapperLocal.m_actions;

        [Restores(INST, "get_PlayerActorId")]
        public static int Instance_get_PlayerActorId<T>(PlayerInputAction.Instance<T> self) where T : PlayerInputAction =>
            PlayerWrapperBase.__bf_ActorId(self.WrapperLocal);

        // Time is running, the game is in GameState_Run and this player's input is not paused.
        [Restores(INST, "get_CanAcceptInput")]
        public static bool Instance_get_CanAcceptInput<T>(PlayerInputAction.Instance<T> self) where T : PlayerInputAction {
            if (TimeManager.__bf_AppTime_CurrentScale(SingletonManager<TimeManager>.Instance) <= 0f) return false;
            if (!(SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Run)) return false;
            return !PlayerWrapperInputModule.__bf_IsBlocked(self.WrapperLocal.m_inputModule);
        }

        [Restores(INST, "Finish")]
        public static void Instance_Finish<T>(PlayerInputAction.Instance<T> self) where T : PlayerInputAction =>
            PlayerInputAction.Instance<T>.__bf_IsFinished(self) = true;

        [Restores(INST, "GetExtraActions")]
        public static IEnumerable<ActionArchetype.Def> Instance_GetExtraActions<T>(PlayerInputAction.Instance<T> self) where T : PlayerInputAction {
            // Native: compiler-generated iterator whose MoveNext yields nothing.
            yield break;
        }

        [Restores(INST, "OnBegin")]
        public static void Instance_OnBegin<T>(PlayerInputAction.Instance<T> self, InputData a_data, IInstance a_prevAction) where T : PlayerInputAction {
            PlayerInputAction.Instance<T>.__bf_IsFinished(self) = false;
            PlayerInputAction.Instance<T>.__bf_ActivationTime(self) = UnityEngine.InputSystem.LowLevel.InputState.currentTime;
            PlayerInputAction.Instance<T>.__bf_PrevAction(self) = a_prevAction;
            self.EnableMaps(a_data);
            self.InitActions(a_data);
            self.RegisterEventsInternal();
        }

        [Restores(INST, "RegisterEventsInternal")]
        public static void Instance_RegisterEventsInternal<T>(PlayerInputAction.Instance<T> self) where T : PlayerInputAction => self.RegisterRepeating();

        [Restores(INST, "DeregisterEventsInternal")]
        public static void Instance_DeregisterEventsInternal<T>(PlayerInputAction.Instance<T> self) where T : PlayerInputAction => self.DeregisterRepeating();

        // Shared by OnUpdate / TryProcessAutoInput: at most one successful auto input per frame.
        static void ProcessAutoInput<T>(PlayerInputAction.Instance<T> self) where T : PlayerInputAction {
            if (!self.CanAcceptInput) return;
            int frame = Time.frameCount;
            if (PlayerInputAction.Instance<T>.__f_m_lastSuccessFrame(self) == frame) return;
            int actorId = PlayerWrapperBase.__bf_ActorId(self.WrapperLocal);
            if (!ActionTargetModule.Component.Components.TryGet(actorId, out ActionTargetModule.Component target)) return;
            if (target.TryProcessAutoInput(PlayerWrapperBase.__bf_ActorId(self.WrapperLocal)))
                PlayerInputAction.Instance<T>.__f_m_lastSuccessFrame(self) = frame;
        }

        [Restores(INST, "OnUpdate")]
        public static void Instance_OnUpdate<T>(PlayerInputAction.Instance<T> self, InputData a_data, float a_dt) where T : PlayerInputAction {
            if (!NetworkState.IsOnlineCoopClient) ProcessAutoInput(self);
            self.ProcessRepeating(a_dt);
        }

        [Restores(INST, "TryProcessAutoInput")]
        public static void Instance_TryProcessAutoInput<T>(PlayerInputAction.Instance<T> self, InputData a_data, float a_dt) where T : PlayerInputAction =>
            ProcessAutoInput(self);

        [Restores(INST, "EnableMaps")]
        public static void Instance_EnableMaps<T>(PlayerInputAction.Instance<T> self, InputData a_data) where T : PlayerInputAction {
            var maps = self.Source.m_activeInputMaps;
            for (int i = 0; i < maps.Length; i++) {
                var reference = maps[i];
                // The try/catch is native (the handler logs and carries on with the next map).
                try {
                    var actions = PlayerWrapper_Local.__bf_PlayerInput(self.WrapperLocal).actions;
                    actions.FindActionMap(reference.Map.id).Enable();
                } catch (Exception e) {
                    Log.Error(string.Format("er, exception when trying to enable '{0}'\n{1}", reference.Map, e), null);
                }
            }
        }

        [Restores(INST, "DisableMaps")]
        public static void Instance_DisableMaps<T>(PlayerInputAction.Instance<T> self, InputData a_data) where T : PlayerInputAction {
            var maps = self.Source.m_activeInputMaps;
            for (int i = 0; i < maps.Length; i++) {
                var reference = maps[i];
                var actions = PlayerWrapper_Local.__bf_PlayerInput(self.WrapperLocal).actions;
                actions.FindActionMap(reference.Map.id).Disable();
            }
        }

        [Restores(INST, "InitActions")]
        public static void Instance_InitActions<T>(PlayerInputAction.Instance<T> self, InputData a_data) where T : PlayerInputAction {
            var references = self.Source.m_inputActions;
            if (references == null) return;
            for (int i = 0; i < references.Length; i++) {
                var reference = references[i];
                // Inlined PlayerWrapper_Local.GetAction(InputActionReference): this player's copy of the action.
                var action = PlayerWrapper_Local.__bf_PlayerInput(self.WrapperLocal).actions.FindAction(reference.action.id);
                if (action.phase == InputActionPhase.Disabled)
                    Log.Error(string.Format("{0} attempting to add listener to action that is not enabled: {1} -- no events will be received",
                        self.Source.name, reference.action), null);
                self.WrapperLocal.m_actions.AddEventListener(action, new PlayerInputActions.InputDelegate(self.OnInput), PlayerInputActions.EEventType.ANY, false);
            }
        }

        [Restores(INST, "ClearActions")]
        public static void Instance_ClearActions<T>(PlayerInputAction.Instance<T> self, InputData a_data) where T : PlayerInputAction {
            var references = self.Source.m_inputActions;
            if (references == null) return;
            for (int i = 0; i < references.Length; i++)
                self.WrapperLocal.m_actions.RemoveEventListener(references[i].action, new PlayerInputActions.InputDelegate(self.OnInput), PlayerInputActions.EEventType.ANY, false);
        }

        [Restores(INST, "OnFinish")]
        public static void Instance_OnFinish<T>(PlayerInputAction.Instance<T> self, InputData a_data, bool a_isExitGame) where T : PlayerInputAction {
            self.FinishRepeating();
            self.ClearActions(a_data);
            self.DisableMaps(a_data);
            self.DeregisterEventsInternal();
            if (!a_isExitGame) self.Source.DoCancel(PlayerWrapperBase.__bf_ActorId(self.WrapperLocal));
        }

        // Listener for every action in Source.m_inputActions: hands the performed action to the actor's action target.
        [Restores(INST, "OnInput")]
        public static bool Instance_OnInput<T>(PlayerInputAction.Instance<T> self, InputAction.CallbackContext a_context) where T : PlayerInputAction {
            if (!self.CanAcceptInput) return false;
            int frame = Time.frameCount;
            if (PlayerInputAction.Instance<T>.__f_m_lastSuccessFrame(self) == frame) return false;
            if (!ActionTargetModule.Component.Components.TryGet(PlayerWrapperBase.__bf_ActorId(self.WrapperLocal), out ActionTargetModule.Component target)) return false;
            if (a_context.phase != InputActionPhase.Performed) return false;
            // Inlined MonoStateMachine.StateHasBeenActiveSince(a_context.time).
            if (a_context.time < SingletonManager<GameManager>.Instance.StateMachine.m_stateEnterTime) return false;
            // Inlined Data.IsControlBlocked.
            var data = self.WrapperLocal.m_inputModule.Data;
            if (InputData.__f_m_blockedControl(data) != null && a_context.control == InputData.__f_m_blockedControl(data)) {
                if (0.25 > a_context.time - InputData.__f_m_blockedTime(data)) return false;
                InputData.__f_m_blockedControl(data) = null;
            }
            Guid id = a_context.action.id;
            if (!target.OnInput(id, a_context.interaction, PlayerWrapperBase.__bf_ActorId(self.WrapperLocal))) return false;
            PlayerInputAction.Instance<T>.__f_m_lastSuccessFrame(self) = frame;
            return true;
        }

        [Restores(INST, "InitRepeating")]
        public static void Instance_InitRepeating<T>(PlayerInputAction.Instance<T> self) where T : PlayerInputAction {
            var repeating = self.Source.m_repeatingActions;
            if (repeating == null) return;
            for (int i = 0; i < repeating.Length; i++)
                PlayerInputAction.Instance<T>.__f_m_repeatingInputs(self)[repeating[i]] = new RepeatingInput(self, self.WrapperLocal);
        }

        [Restores(INST, "RegisterRepeating")]
        public static void Instance_RegisterRepeating<T>(PlayerInputAction.Instance<T> self) where T : PlayerInputAction {
            foreach (var pair in PlayerInputAction.Instance<T>.__f_m_repeatingInputs(self)) {
                pair.Value.m_heldTime = 0f;
                pair.Value.RegisterEventListener(pair.Key);
                pair.Value.OnInputEvent.AddListener(self.EVENT_OnRepeating);
            }
        }

        [Restores(INST, "DeregisterRepeating")]
        public static void Instance_DeregisterRepeating<T>(PlayerInputAction.Instance<T> self) where T : PlayerInputAction {
            foreach (var pair in PlayerInputAction.Instance<T>.__f_m_repeatingInputs(self)) {
                pair.Value.OnInputEvent.RemoveListener(self.EVENT_OnRepeating);
                pair.Value.DeregisterEventListener(false);
            }
        }

        [Restores(INST, "FinishRepeating")]
        public static void Instance_FinishRepeating<T>(PlayerInputAction.Instance<T> self) where T : PlayerInputAction {
            foreach (var pair in PlayerInputAction.Instance<T>.__f_m_repeatingInputs(self))
                pair.Value.m_wasHoldingAtFinish = pair.Value.m_isHeld;   // inlined RepeatingInput.Finish
        }

        [Restores(INST, "EVENT_OnRepeating")]
        public static void Instance_EVENT_OnRepeating<T>(PlayerInputAction.Instance<T> self, RepeatingInput a_input) where T : PlayerInputAction {
            if (!self.CanAcceptInput) return;
            int frame = Time.frameCount;
            if (PlayerInputAction.Instance<T>.__f_m_lastSuccessFrame(self) == frame) return;
            int actorId = PlayerWrapperBase.__bf_ActorId(self.WrapperLocal);
            if (!ActionTargetModule.Component.Components.TryGet(actorId, out ActionTargetModule.Component target)) return;
            Guid id = a_input.m_actions[0];   // inlined RepeatingInput.ActionId
            if (!target.OnInput(id, null, PlayerWrapperBase.__bf_ActorId(self.WrapperLocal))) {
                a_input.m_heldTime = 0f;
                return;
            }
            self.WrapperLocal.m_inputModule.Data.LastInstanceWithInput = self;   // inlined Data.SuccessfulInput
            PlayerInputAction.Instance<T>.__f_m_lastSuccessFrame(self) = frame;
        }

        [Restores(INST, "ProcessRepeating")]
        public static void Instance_ProcessRepeating<T>(PlayerInputAction.Instance<T> self, float a_delta) where T : PlayerInputAction {
            if (!self.CanAcceptInput) return;
            if (!ActionTargetModule.Component.Components.TryGet(PlayerWrapperBase.__bf_ActorId(self.WrapperLocal), out ActionTargetModule.Component _)) return;
            foreach (var input in PlayerInputAction.Instance<T>.__f_m_repeatingInputs(self).Values) {
                // Inlined RepeatingInput.DoUpdate.
                if (!input.m_isHeld) continue;
                if (input.m_heldTime < RepeatRate(input)) {
                    input.m_heldTime += a_delta;
                    continue;
                }
                input.OnInputEvent?.Invoke(input);
                input.m_heldTime = 0f;
                input.m_holdCount++;
            }
        }

        // ======================= PlayerInputAction_Move.PlayerInputAction_Move_Instance (IMoveAction) =======================
        [Restores(MOVEI, "OnFinish")]
        public static void MoveInstance_OnFinish(MoveInstance self, InputData a_data, bool a_isExitGame) {
            self.__base_OnFinish(a_data, a_isExitGame);
            a_data.ClearMoveValue();
        }

        // Re-reads the held move action after an input block ends (LevelChangeSequence.PostTransition).
        [Restores(MOVEI, "OnInputResumed")]
        public static void MoveInstance_OnInputResumed(MoveInstance self) {
            if (!self.CanAcceptInput) return;
            if (self.Source.m_moveAction == null) return;
            var action = self.WrapperLocal.m_actions.GetAction(self.Source.m_moveAction.action);
            if (action == null) return;
            Vector2 value = action.ReadValue<Vector2>();
            var localId = PlayerWrapper_Local.__bf_LocalId(self.WrapperLocal);
            var data = PlayerInputSubManager.Instance.GetInputData(localId);
            Vector2 oriented = SingletonManager<CameraManager>.Instance.OrientInputToCameraDirection(PlayerWrapper_Local.__bf_LocalId(self.WrapperLocal), value);
            data.SetMoveVal(oriented);
        }

        [Restores(MOVEI, "RegisterEventsInternal")]
        public static void MoveInstance_RegisterEventsInternal(MoveInstance self) {
            if (self.Source.m_moveAction != null)
                self.WrapperLocal.m_actions.AddEventListener(self.Source.m_moveAction.action,
                    new PlayerInputActions.InputDelegate(self.INPUT_OnMove), PlayerInputActions.EEventType.ANY, false);
            self.__base_RegisterEventsInternal();
        }

        [Restores(MOVEI, "DeregisterEventsInternal")]
        public static void MoveInstance_DeregisterEventsInternal(MoveInstance self) {
            if (self.Source.m_moveAction != null)
                self.WrapperLocal.m_actions.RemoveEventListener(self.Source.m_moveAction.action,
                    new PlayerInputActions.InputDelegate(self.INPUT_OnMove), PlayerInputActions.EEventType.ANY, false);
            self.__base_DeregisterEventsInternal();
        }

        // Move action listener (started / performed / canceled): stores the camera-relative stick value in the player's
        // input data. Never consumes the input.
        [Restores(MOVEI, "INPUT_OnMove")]
        public static bool MoveInstance_INPUT_OnMove(MoveInstance self, InputAction.CallbackContext a_context) {
            if (!self.CanAcceptInput) {
                self.WrapperLocal.m_inputModule.Data.ClearMoveValue();
                return false;
            }
            var data = PlayerInputSubManager.Instance.GetInputData(PlayerWrapper_Local.__bf_LocalId(self.WrapperLocal));
            Vector2 value;
            if (a_context.phase == InputActionPhase.Canceled) {
                value = Vector2.zero;
            } else {
                Vector2 raw = a_context.ReadValue<Vector2>();
                value = SingletonManager<CameraManager>.Instance.OrientInputToCameraDirection(PlayerWrapper_Local.__bf_LocalId(self.WrapperLocal), raw);
            }
            data.SetMoveVal(value);
            return false;
        }

        // IMoveAction: runs every frame from PlayerInputSubManager.DoUpdate and whenever the action ends. On foot the stored
        // move value becomes the actor's heading; while driving it goes to the vehicle.
        [Restores(MOVEI, "UpdateMovement")]
        public static void MoveInstance_UpdateMovement(MoveInstance self, InputData a_inputData) {
            VehicleDriverModule.Component.Components.TryGet(PlayerWrapperBase.__bf_ActorId(a_inputData.Wrapper), out VehicleDriverModule.Component driver);
            if (VehicleDriverModule.Component.__f_m_isPassenger(ref driver)) return;
            if (VehicleDriverModule.Component.__f_m_isDriving(ref driver)) {
                SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(driver.VehicleActorId, out var vehicleActor);
                VehicleModule.Component.Components.TryGet(Actor.__f_m_id(vehicleActor), out VehicleModule.Component vehicle);
                vehicle.Movement = InputData.__f_m_moveVal(a_inputData);
                VehicleModule.Component.Components.Commit(vehicle, true);
                return;
            }
            var moveable = MoveableModule.Component.Components.Get(PlayerWrapperBase.__bf_ActorId(a_inputData.Wrapper));
            Vector2 move = InputData.__f_m_moveVal(a_inputData);
            if (moveable.SetHeadingCollidable(new Vector3(move.x, 0f, move.y)))
                MoveableModule.Component.Components.Commit(moveable, true);
        }

        // ======================= PlayerInputAction_Default.PlayerInputAction_Default_Instance =======================
        [Restores(DEFI, "RegisterEventsInternal")]
        public static void DefaultInstance_RegisterEventsInternal(DefaultInstance self) {
            self.__base_RegisterEventsInternal();
            var actions = self.WrapperLocal.m_actions;
            actions.AddEventListener(DWC_Input.__f_m_Player_RadioSkip(PlayerInputActions.__bf_InputActions(actions)),
                new PlayerInputActions.InputDelegate(self.INPUT_OnRadioSkip), PlayerInputActions.EEventType.ANY, false);
        }

        [Restores(DEFI, "DeregisterEventsInternal")]
        public static void DefaultInstance_DeregisterEventsInternal(DefaultInstance self) {
            self.__base_DeregisterEventsInternal();
            var actions = self.WrapperLocal.m_actions;
            actions.RemoveEventListener(DWC_Input.__f_m_Player_RadioSkip(PlayerInputActions.__bf_InputActions(actions)),
                new PlayerInputActions.InputDelegate(self.INPUT_OnRadioSkip), PlayerInputActions.EEventType.ANY, false);
        }

        [Restores(DEFI, "INPUT_OnSleep")]
        public static bool DefaultInstance_INPUT_OnSleep(DefaultInstance self, InputAction.CallbackContext a_context) {
            if (!self.CanAcceptInput) return false;
            if (a_context.phase != InputActionPhase.Performed) return false;
            PlayerInputSubManager.Instance.SetMoveVal(self.WrapperLocal, Vector2.zero);
            SingletonManager<CalendarManager>.Instance.SleepTo(25200);
            return true;
        }

        [Restores(DEFI, "INPUT_OnRadioSkip")]
        public static bool DefaultInstance_INPUT_OnRadioSkip(DefaultInstance self, InputAction.CallbackContext a_context) {
            if (!self.CanAcceptInput) return false;
            if (a_context.phase != InputActionPhase.Performed) return false;
            SingletonManager<AudioManager>.Instance.m_radio.SkipToNext(true);
            return true;
        }

        // ======================= PlayerInputAction_Fishing.PlayerInputAction_Fishing_Instance =======================
        [Restores("Core.Player.PlayerInputAction_Fishing/PlayerInputAction_Fishing_Instance", "OnFinish")]
        public static void FishingInstance_OnFinish(FishingInstance self, InputData a_data, bool a_isExitGame) {
            self.__base_OnFinish(a_data, a_isExitGame);
            if (a_isExitGame) return;
            if (SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Cinematic)
                CMD_DropOrDockTool.Run(PlayerWrapperBase.__bf_ActorId(self.WrapperLocal));
        }

        // ======================= PlayerInputAction_Tools.PlayerInputAction_Tools_Instance =======================
        const string TOOLI = "Core.Player.PlayerInputAction_Tools/PlayerInputAction_Tools_Instance";

        [Restores(TOOLI, "get_ToolsSource")]
        public static PlayerInputAction_Tools ToolsInstance_get_ToolsSource(ToolsInstance self) => self.Source as PlayerInputAction_Tools;

        [Restores(TOOLI, "GetExtraActions")]
        public static IEnumerable<ActionArchetype.Def> ToolsInstance_GetExtraActions(ToolsInstance self) {
            yield return self.ToolsSource.m_activateAction;
        }

        [Restores(TOOLI, "OnBegin")]
        public static void ToolsInstance_OnBegin(ToolsInstance self, InputData a_data, IInstance a_prevAction) {
            self.__base_OnBegin(a_data, a_prevAction);
            ToolsInstance.__f_m_isHoldingInteract(self) = false;
        }

        // Shared by OnFinish (inlined there) and StopIfHeld: ends a held "use" on the tool this instance started.
        static void ToolsStopIfHeld(ToolsInstance self) {
            ToolsInstance.__f_m_isHoldingInteract(self) = false;
            if (ToolsInstance.__f_m_activeTool(self) <= 0) return;
            var interactor = ToolInteractorModule.Component.Components.Get(PlayerWrapperBase.__bf_ActorId(self.WrapperLocal));
            int tool = interactor.ToolActorId;
            if (tool > 0 && tool == ToolsInstance.__f_m_activeTool(self)) {
                var toolC = ToolModule.Component.Components.Get(tool);
                if ((int)toolC.State == 2) interactor.EndInteract();
            }
            ToolsInstance.__f_m_activeTool(self) = -1;
        }

        [Restores(TOOLI, "OnFinish")]
        public static void ToolsInstance_OnFinish(ToolsInstance self, InputData a_data, bool a_isExitGame) {
            self.__base_OnFinish(a_data, a_isExitGame);
            if (a_isExitGame) return;
            var state = SingletonManager<GameManager>.Instance.StateMachine.CurrentState;
            ToolsStopIfHeld(self);
            if (state is GameState_Cinematic) CMD_DropOrDockTool.Run(PlayerWrapperBase.__bf_ActorId(self.WrapperLocal));
        }

        [Restores(TOOLI, "StopIfHeld")]
        public static void ToolsInstance_StopIfHeld(ToolsInstance self) => ToolsStopIfHeld(self);

        static InputAction ToolsActivateAction(ToolsInstance self) {
            var def = self.ToolsSource.m_activateAction;
            var reference = OverrideValue<InputActionReference>.__f_m_value(ref def.Action);
            return reference != null ? reference.action : null;
        }

        [Restores(TOOLI, "RegisterEventsInternal")]
        public static void ToolsInstance_RegisterEventsInternal(ToolsInstance self) {
            self.__base_RegisterEventsInternal();
            self.WrapperLocal.m_actions.AddEventListener(ToolsActivateAction(self),
                new PlayerInputActions.InputDelegate(self.INPUT_OnUseTool), PlayerInputActions.EEventType.ANY, false);
        }

        [Restores(TOOLI, "DeregisterEventsInternal")]
        public static void ToolsInstance_DeregisterEventsInternal(ToolsInstance self) {
            self.__base_DeregisterEventsInternal();
            self.WrapperLocal.m_actions.RemoveEventListener(ToolsActivateAction(self),
                new PlayerInputActions.InputDelegate(self.INPUT_OnUseTool), PlayerInputActions.EEventType.ANY, false);
        }

        [Restores(TOOLI, "INPUT_OnUseTool")]
        public static bool ToolsInstance_INPUT_OnUseTool(ToolsInstance self, InputAction.CallbackContext a_context) {
            if (!self.CanAcceptInput) return false;
            if (a_context.phase == InputActionPhase.Started) ToolsInstance.__f_m_isHoldingInteract(self) = true;
            if (a_context.phase == InputActionPhase.Canceled) ToolsInstance.__f_m_isHoldingInteract(self) = false;
            if (!NetworkState.IsOnlineCoopClient) {
                var interactor = ToolInteractorModule.Component.Components.Get(PlayerWrapperBase.__bf_ActorId(self.WrapperLocal));
                int tool = interactor.OnUseTool(ToolsInstance.__f_m_isHoldingInteract(self));
                if (tool != 0) ToolsInstance.__f_m_activeTool(self) = tool;
                return true;
            }
            // Online client: queue the input for the host.
            var client = SingletonManager<ClientNetworking>.Instance;
            int actorId = PlayerWrapperBase.__bf_ActorId(self.WrapperLocal);
            bool holding = ToolsInstance.__f_m_isHoldingInteract(self);
            if (!client.m_toolInputs.TryGetValue(actorId, out var inputs)) {
                inputs = new List<ClientNetworking.ToolInputInfo>();
                client.m_toolInputs.Add(actorId, inputs);
            }
            inputs.Add(new ClientNetworking.ToolInputInfo { HoldingInteract = holding });
            return true;
        }

        // ======================= PlayerInputAction_Driving.PlayerInputAction_Driving_Instance =======================
        // Not restored: GetExtraActions (iterator with the brake / drift prompts).
        const string DRVI = "Core.Player.PlayerInputAction_Driving/PlayerInputAction_Driving_Instance";

        [Restores(DRVI, "get_VehicleSource")]
        public static PlayerInputAction_Driving DrivingInstance_get_VehicleSource(DrivingInstance self) => self.Source as PlayerInputAction_Driving;

        [Restores(DRVI, "OnFinish")]
        public static void DrivingInstance_OnFinish(DrivingInstance self, InputData a_data, bool a_isExitGame) {
            self.__base_OnFinish(a_data, a_isExitGame);
            if (a_isExitGame) return;
            DrivingInstance.__f_IsBraking(self) = false;
            if (SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Cinematic)
                CMD_DetachDriver.Run(PlayerWrapperBase.__bf_ActorId(self.WrapperLocal));
        }

        [Restores(DRVI, "UpdateMovement")]
        public static void DrivingInstance_UpdateMovement(DrivingInstance self, InputData a_inputData) {
            VehicleDriverModule.Component.Components.TryGet(PlayerWrapperBase.__bf_ActorId(self.WrapperLocal), out VehicleDriverModule.Component driver);
            if (!VehicleDriverModule.Component.__f_m_isDriving(ref driver)) return;
            VehicleModule.Component.Components.TryGet(driver.VehicleActorId, out VehicleModule.Component vehicle);
            vehicle.Movement = InputData.__f_m_moveVal(a_inputData);
            VehicleModule.Component.Components.Commit(vehicle, true);
        }

        [Restores(DRVI, "INPUT_Brake")]
        public static bool DrivingInstance_INPUT_Brake(DrivingInstance self, InputAction.CallbackContext a_context) {
            if (!self.CanAcceptInput) return false;
            if (a_context.phase == InputActionPhase.Started) DrivingInstance.__f_IsBraking(self) = true;
            if (a_context.phase == InputActionPhase.Canceled) DrivingInstance.__f_IsBraking(self) = false;
            VehicleSystem.Brake(PlayerWrapperBase.__bf_ActorId(self.WrapperLocal), DrivingInstance.__f_IsBraking(self));
            return true;
        }

        [Restores(DRVI, "INPUT_Drift")]
        public static bool DrivingInstance_INPUT_Drift(DrivingInstance self, InputAction.CallbackContext a_context) {
            if (!self.CanAcceptInput) return false;
            if (a_context.phase == InputActionPhase.Started) DrivingInstance.__f_IsDrifting(self) = true;
            if (a_context.phase == InputActionPhase.Canceled) DrivingInstance.__f_IsDrifting(self) = false;
            // Inlined VehicleSystem.Drift(driver actor, drift).
            int actorId = PlayerWrapperBase.__bf_ActorId(self.WrapperLocal);
            bool drift = DrivingInstance.__f_IsDrifting(self);
            if (VehicleDriverModule.Component.Components.TryGet(actorId, out VehicleDriverModule.Component driver)
                && VehicleDriverModule.Component.__f_m_isDriving(ref driver)
                && MoveableModule.Component.Components.TryGet(driver.VehicleActorId, out MoveableModule.Component moveable)) {
                MoveableModule.Component.__f_m_drift(ref moveable) = drift;
                MoveableModule.Component.Components.Commit(moveable, true);
            }
            return true;
        }

        [Restores(DRVI, "RegisterEventsInternal")]
        public static void DrivingInstance_RegisterEventsInternal(DrivingInstance self) {
            self.__base_RegisterEventsInternal();
            var actions = self.WrapperLocal.m_actions;
            actions.AddEventListener(DWC_Input.__f_m_PlayerVehicle_Brake(PlayerInputActions.__bf_InputActions(actions)),
                new PlayerInputActions.InputDelegate(self.INPUT_Brake), PlayerInputActions.EEventType.ANY, false);
            actions = self.WrapperLocal.m_actions;
            actions.AddEventListener(DWC_Input.__f_m_PlayerVehicle_Drift(PlayerInputActions.__bf_InputActions(actions)),
                new PlayerInputActions.InputDelegate(self.INPUT_Drift), PlayerInputActions.EEventType.ANY, false);
        }

        [Restores(DRVI, "DeregisterEventsInternal")]
        public static void DrivingInstance_DeregisterEventsInternal(DrivingInstance self) {
            self.__base_DeregisterEventsInternal();
            var actions = self.WrapperLocal.m_actions;
            actions.RemoveEventListener(DWC_Input.__f_m_PlayerVehicle_Brake(PlayerInputActions.__bf_InputActions(actions)),
                new PlayerInputActions.InputDelegate(self.INPUT_Brake), PlayerInputActions.EEventType.ANY, false);
            actions = self.WrapperLocal.m_actions;
            actions.RemoveEventListener(DWC_Input.__f_m_PlayerVehicle_Drift(PlayerInputActions.__bf_InputActions(actions)),
                new PlayerInputActions.InputDelegate(self.INPUT_Drift), PlayerInputActions.EEventType.ANY, false);
        }

        // ======================= RepeatingInput (hold-to-repeat helper owned by an action instance) =======================
        [Restores(REP, ".cctor")]
        public static void Repeating_Cctor() => RepeatingInput.RepeatRate = new FloatRange { Min = 0.025f, Max = 0.25f };

        [Restores(REP, ".ctor")]
        public static void Repeating_Ctor(RepeatingInput self, IInstance a_instance, PlayerWrapper_Local a_player) {
            self.m_actions = new List<Guid>();
            self.OnInputEvent = new Core.Utils.Callback<RepeatingInput>();
            self.m_instance = a_instance;
            self.m_owner = a_player;
        }

        [Restores(REP, "get_RepeatCount")]
        public static int Repeating_get_RepeatCount() => 5;

        [Restores(REP, "get_IsHeld")]
        public static bool Repeating_get_IsHeld(RepeatingInput self) => self.m_isHeld;

        [Restores(REP, "get_ActionId")]
        public static Guid Repeating_get_ActionId(RepeatingInput self) => self.m_actions[0];

        [Restores(REP, "Activate")]
        public static void Repeating_Activate(RepeatingInput self) {
            self.m_isHeld = false;
            self.m_heldTime = 0f;
            self.m_holdCount = 0;
        }

        [Restores(REP, "Reset")]
        public static void Repeating_Reset(RepeatingInput self) {
            self.m_isHeld = false;
            self.m_heldTime = 0f;
            self.m_holdCount = 0;
        }

        [Restores(REP, "Finish")]
        public static void Repeating_Finish(RepeatingInput self) => self.m_wasHoldingAtFinish = self.m_isHeld;

        [Restores(REP, "ClearHoldTime")]
        public static void Repeating_ClearHoldTime(RepeatingInput self) => self.m_heldTime = 0f;

        [Restores(REP, "ClearHold")]
        public static void Repeating_ClearHold(RepeatingInput self) {
            self.m_heldTime = 0f;
            self.m_holdCount = 0;
        }

        [Restores(REP, "RegisterEventListener")]
        public static void Repeating_RegisterEventListener(RepeatingInput self, InputActionReference a_action) {
            if (a_action == null) return;
            self.RegisterEventListener(a_action.action.id, false);
        }

        [Restores(REP, "RegisterEventListener")]
        public static void Repeating_RegisterEventListener(RepeatingInput self, InputAction a_action) {
            if (a_action == null) return;
            self.RegisterEventListener(a_action.id, false);
        }

        [Restores(REP, "RegisterEventListener")]
        public static void Repeating_RegisterEventListener(RepeatingInput self, Guid a_guid, bool a_enable) {
            self.m_actions.Add(a_guid);
            var action = PlayerWrapper_Local.__bf_PlayerInput(self.m_owner).actions.FindAction(a_guid);
            if (a_enable) action.Enable();
            action.started += self.OnInput;
            action.canceled += self.OnInput;
        }

        [Restores(REP, "DeregisterEventListener")]
        public static void Repeating_DeregisterEventListener(RepeatingInput self, bool a_disable) {
            foreach (var guid in self.m_actions) {
                var action = PlayerWrapper_Local.__bf_PlayerInput(self.m_owner).actions.FindAction(guid);
                if (a_disable) action.Disable();
                action.started -= self.OnInput;
                action.canceled -= self.OnInput;
            }
            self.m_actions.Clear();
        }

        // started: begins a hold (and fires once); canceled: ends it. A press that arrives within 0.5 s of the owning
        // instance's activation is ignored unless that instance was the last one to accept input.
        [Restores(REP, "OnInput")]
        public static void Repeating_OnInput(RepeatingInput self, InputAction.CallbackContext a_context) {
            if (self.m_isHeld) {
                if (a_context.phase == InputActionPhase.Canceled) self.m_isHeld = false;
                return;
            }
            if (a_context.phase != InputActionPhase.Started) return;
            if (!self.m_wasHoldingAtFinish && self.m_owner.m_inputModule.Data.LastInstanceWithInput != self.m_instance) {
                if (0.5 >= a_context.time - self.m_instance.ActivationTime) return;
            }
            double previousStart = self.m_holdStartTime;
            self.m_holdStartTime = a_context.time;
            if (!self.m_wasHoldingAtFinish) self.m_holdCount = 0;
            else self.m_wasHoldingAtFinish = false;
            self.m_isHeld = true;
            self.m_heldTime = 0f;
            if (Mathf.Epsilon > Math.Abs(previousStart - a_context.time)) return;
            // Inlined MonoStateMachine.StateHasBeenActiveSince(a_context.time).
            if (a_context.time < SingletonManager<GameManager>.Instance.StateMachine.m_stateEnterTime) return;
            self.OnInputEvent?.Invoke(self);
        }

        static float RepeatRate(RepeatingInput self) {
            int count = self.m_holdCount;
            if (count < 0) count = 0;
            else if (count > 5) count = 5;
            return RepeatingInput.RepeatRate.Evaluate(1f - count / 5f);
        }

        [Restores(REP, "GetRepeatRate")]
        public static float Repeating_GetRepeatRate(RepeatingInput self) => RepeatRate(self);

        [Restores(REP, "DoUpdate")]
        public static void Repeating_DoUpdate(RepeatingInput self, float a_deltaTime) {
            if (!self.m_isHeld) return;
            if (self.m_heldTime < RepeatRate(self)) {
                self.m_heldTime += a_deltaTime;
                return;
            }
            self.OnInputEvent?.Invoke(self);
            self.m_holdCount++;
            self.m_heldTime = 0f;
        }
    }
}
