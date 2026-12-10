using System;
using Core.Audio;
using Core.Events;
using Core.Input.Wrapper;
using Core.Level;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Platform;
using Core.Saving;
using Core.Serialization;
using Core.States;
using Core.UI;
using Core.UI.GameMenu;
using Core.UI.Menus.FrontEnd;
using Core.UI.Menus.ModeSelect;
using Core.UI.Menus.Prompt;
using Core.UI.Menus.TownCreate;
using Core.UI.PlayerModules;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using Core.Utils;
using UnityEngine;
using EState = Core.UI.UIBehaviour.EState;
using Label = Core.UI.GameMenu.UIV_GameMenu.ELabelButtons;

namespace GGT.Recovery.Menus {
    // The front end: GameState_FrontEnd, the two front-end menus, the town-name dialog, and the small
    // pieces of the state machine / game mode / save system they drive. Translated from native code
    // (Recovery/isil-annotated/GameState_FrontEnd.txt, UIMenu_FrontEnd*.txt, UIMenu_TownCreate.txt,
    // MonoStateMachine.txt, GameState_Run_In.txt, GameModeData*.txt, TownProfileInfo.txt,
    // LoadSaveManager.txt, Singleton`1.txt, UIMenu_ModeSelect.txt).
    public static class RestoredFrontEnd {
        static GameManager Game => SingletonManager<GameManager>.Instance;
        static SelectionManager Selection => SingletonManager<SelectionManager>.Instance;

        // ==== Core.Events.GlobalEvents =============================================================
        // The native static constructor creates every plain Callback field with "new" (restored by reflection
        // over the field list, which is the same as the native "new T()" for each) and the network callbacks
        // with their message type and serializers (ISIL GlobalEvents.txt, .cctor; listed in native field order).
        [Restores("Core.Events.GlobalEvents", ".cctor")]
        public static void GlobalEventsCctor() {
            foreach (var field in typeof(GlobalEvents).GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)) {
                var type = field.FieldType;
                bool plain = type == typeof(Callback) || (type.IsGenericType && type.Namespace == "Core.Utils" && type.Name.StartsWith("Callback`"));
                if (plain) field.SetValue(null, Activator.CreateInstance(type));
            }
            var intS = Core.Networking.NetworkSerializers.Int;
            // Message 101: Int + LevelPosition, broadcast=false.
            Set("OnPropMoved", new Core.Utils.NetworkCallback<int, Core.Actors.Modules.PositionModule.Component.LevelPosition>(
                (NetworkMessage.MessageType)101, intS, Core.Networking.NetworkSerializers.LevelPosition, false));
            // Message 103: Int + enum, broadcast=false.
            Set("OnFacialSoundEvent", new Core.Utils.NetworkCallback<int, Core.Audio.SoundData_NPCVoice.VoiceSound>(
                (NetworkMessage.MessageType)103, intS, new Core.Networking.NetworkValue_Enum<Core.Audio.SoundData_NPCVoice.VoiceSound>(), false));
            // Message 102: Int + asset + Float + Float.
            Set("OnFacialAnimationEvent", new Core.Utils.NetworkCallback<int, Core.NPC.NPCEmoteSO, float, float>(
                (NetworkMessage.MessageType)102, intS, new Core.Networking.NetworkValue_SO<Core.NPC.NPCEmoteSO>(),
                Core.Networking.NetworkSerializers.Float, Core.Networking.NetworkSerializers.Float));
            // Message 96: Int + Int + asset.
            Set("OnZoneCreated", new Core.Utils.NetworkCallback<int, int, Core.Actors.Types.ZonedPropActorType>(
                (NetworkMessage.MessageType)96, intS, intS, new Core.Networking.NetworkValue_SO<Core.Actors.Types.ZonedPropActorType>()));
            // Message 97: Int + Int + Bool.
            Set("OnZoneTransitionUpdated", new Core.Utils.NetworkCallback<int, int, bool>(
                (NetworkMessage.MessageType)97, intS, intS, Core.Networking.NetworkSerializers.Bool));
            // Message 98: Int + Grid + Int + Bool.
            Set("OnZoneCellModified", new Core.Utils.NetworkCallback<int, Core.Grids.GridManager.Grid, int, bool>(
                (NetworkMessage.MessageType)98, intS, Core.Networking.NetworkSerializers.Grid, intS, Core.Networking.NetworkSerializers.Bool));
            // Message 89: Int, broadcast=false.
            Set("OnChallengeTodoCompleted", new Core.Utils.NetworkCallback<int>((NetworkMessage.MessageType)89, intS, false));
            // Message 88: Int + asset, broadcast=false.
            Set("OnChallengeCompleted", new Core.Utils.NetworkCallback<int, Core.Calendar.Agenda.Events.LeaderboardChallenge>(
                (NetworkMessage.MessageType)88, intS, new Core.Networking.NetworkValue_SO<Core.Calendar.Agenda.Events.LeaderboardChallenge>(), false));
            // Message 100, no arguments (constructor inlined natively).
            Set("OnBlockerZoneDirty", new Core.Utils.NetworkCallback((NetworkMessage.MessageType)100));
            // Message 136: EncodedInt + Int, broadcast=false.
            Set("OnTreasureCollected", new Core.Utils.NetworkCallback<int, int>(
                (NetworkMessage.MessageType)136, Core.Networking.NetworkSerializers.EncodedInt, intS, false));
            GlobalEvents.__f_m_networkCallbacks() = new System.Collections.Generic.HashSet<Core.Utils.NetworkCallbackBase>();
        }

        // Some of these static fields are readonly, so they are written by reflection.
        static void Set(string a_field, object a_value) =>
            typeof(GlobalEvents).GetField(a_field, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).SetValue(null, a_value);

        // ==== Core.Managers.Common.GameManager =====================================================

        [Restores("Core.Managers.Common.GameManager", "get_SKU")]
        public static Core.SKUData.SKUDataSetup get_SKU(GameManager self) {
            if (self.m_sku != null) return self.m_sku;
            throw new Exception("Attempting to get SKU Data too early, This must be called after OnPreload");
        }

        // ==== Core.Managers.Singleton<T> ==========================================================

        [Restores("Core.Managers.Singleton`1", "get_Instance")]
        public static T SingletonInstance<T>() where T : class, new() {
            ref var instance = ref Singleton<T>.__f_sInstance();
            if (instance == null) instance = (T)Activator.CreateInstance(typeof(T));
            return instance;
        }

        // ==== Core.States.MonoStateMachine =========================================================

        [Restores("Core.States.MonoStateMachine", "GetState")]
        public static T GetState<T>(MonoStateMachine self) where T : IState {
            if (self.m_states.TryGetValue(typeof(T), out var state)) return (T)state;
            Core.Debugging.Log.Error((object)("Unable to find state of type " + typeof(T)), (UnityEngine.Object)null);
            return default;
        }

        // The native body is SwitchState inlined.
        [Restores("Core.States.MonoStateMachine", "SetState")]
        public static void SetState<T>(MonoStateMachine self) where T : IState {
            if (!self.m_states.TryGetValue(typeof(T), out var next)) throw new Exception("Unable to find state of type " + typeof(T));
            self.SwitchState(self.CurrentState, next);
        }

        [Restores("Core.States.MonoStateMachine", "SetState")]
        public static void SetStateTo<T>(MonoStateMachine self, T a_state) where T : IState {
            if (self.m_states.ContainsValue(a_state)) { self.SwitchState(self.CurrentState, a_state); return; }
            Core.Debugging.Log.Error((object)string.Format("Attempting to switch to state {0}, but it is not registered on this state machine", a_state), (UnityEngine.Object)null);
        }

        // ==== Core.States.GameState_Run_In (active game mode) ======================================

        [Restores("Core.States.GameState_Run_In", "GetActiveGameMode")]
        public static GameModeData.Instance GetActiveGameMode() {
            var runIn = Game.StateMachine.GetState<GameState_Run_In>();
            ref var mode = ref GameState_Run_In.__bf_ActiveGameMode(runIn);
            if (mode == null) mode = new GameModeData.Instance();
            return mode;
        }

        [Restores("Core.States.GameState_Run_In", "ResetActiveGameMode")]
        public static void ResetActiveGameMode() =>
            GameState_Run_In.__bf_ActiveGameMode(Game.StateMachine.GetState<GameState_Run_In>()) = new GameModeData.Instance();

        // ==== Core.Level.GameModeData ==============================================================

        [Restores("Core.Level.GameModeData/Instance", ".ctor")]
        public static void ModeCtor(GameModeData.Instance self, WorldData a_data) => ModeSet(self, a_data);

        [Restores("Core.Level.GameModeData/Instance", "SetMode")]
        public static void ModeSetMode(GameModeData.Instance self, WorldData a_worldData) => ModeSet(self, a_worldData);

        static void ModeSet(GameModeData.Instance self, WorldData data) {
            GameModeData.Instance.__f_m_activeWorldData(self) = data;
            if ((object)data != null) GameModeData.Instance.__f_m_primaryLevelData(self) = data.m_startingLevel;
        }

        [Restores("Core.Level.GameModeData", "get_ExpectedWorldData")]
        public static WorldData get_ExpectedWorldData() {
            var world = GameModeData.Instance.__f_m_activeWorldData(GameState_Run_In.GetActiveGameMode());
            if (world != null) return world;
            throw new Exception("Null World Data");
        }

        // ==== Core.Platform.TownProfileInfo / Core.Saving.LoadSaveManager ==========================

        [Restores("Core.Platform.TownProfileInfo", ".ctor")]
        public static void ProfileCtor(TownProfileInfo self, string a_displayName, WorldData a_data, bool a_isPending) {
            self.OnMetaDataLoaded = new Callback();
            self.DisplayName = a_displayName;
            TownProfileInfo.__f_m_data(self) = a_data;
            var data = self.Data;
            self.DataId = data != null ? data.GUID : UID.Invalid;
            TownProfileInfo.__f_m_isPendingProfile(self) = a_isPending;
        }

        // Saving is off for SKUs that disable it and for tutorial worlds.
        [Restores("Core.Saving.LoadSaveManager", "get_IsSaveEnabled")]
        public static bool get_IsSaveEnabled(LoadSaveManager self) {
            var sku = Game.SKU;
            if (sku != null && Game.SKU.DisableSaves) return false;
            var mode = GameState_Run_In.GetActiveGameMode();
            if (mode == null) return true;
            var world = GameModeData.Instance.__f_m_activeWorldData(mode);
            if (world == null) return true;
            return !world.m_isTutorial;
        }

        // ==== Core.UI.Menus.ModeSelect.UIMenu_ModeSelect ===========================================

        [Restores("Core.UI.Menus.ModeSelect.UIMenu_ModeSelect", "ShouldShowModeSelect")]
        public static bool ShouldShowModeSelect() => Game.SKU.AvailableGameModes.m_availableWorlds.Length > 1;

        // ==== Core.States.GameState_FrontEnd =======================================================

        // Leaving the tutorial resets the game mode; a pending invite skips the front end.
        [Restores("Core.States.GameState_FrontEnd", "OnEnterState")]
        public static void FrontEndEnter(GameState_FrontEnd self, IState a_fromState) {
            NetworkState.ResetOnlineClientState();
            var mode = GameState_Run_In.GetActiveGameMode();
            if (mode != null) {
                var world = GameModeData.Instance.__f_m_activeWorldData(mode);
                if (world != null && world.m_isTutorial) GameState_Run_In.ResetActiveGameMode();
            }
            if (PlatformController.__f_m_platform(Singleton<PlatformController>.Instance) is IInvitePlatform invite && invite.TryJoinPendingServer()) return;
            IUIStack.OpenPrimary<UIMenu_FrontEndBase>(null);
            IUIStack.OpenPrimary<UIMenu_FrontEnd>(null);
        }

        [Restores("Core.States.GameState_FrontEnd", "OnExitState")]
        public static void FrontEndExit(GameState_FrontEnd self, IState a_toState) => IUIStack.ClosePrimary<UIMenu_FrontEndBase>();

        [Restores("Core.States.GameState_FrontEnd", "ShowMenu")]
        public static void ShowMenu() {
            IUIStack.OpenPrimary<UIMenu_FrontEndBase>(null);
            IUIStack.OpenPrimary<UIMenu_FrontEnd>(null);
        }

        // ==== Core.UI.Menus.FrontEnd.UIMenu_FrontEndBase ===========================================

        [Restores("Core.UI.Menus.FrontEnd.UIMenu_FrontEndBase", "OpenFrontEnd")]
        public static void OpenFrontEnd() {
            IUIStack.OpenPrimary<UIMenu_FrontEndBase>(null);
            IUIStack.OpenPrimary<UIMenu_FrontEnd>(null);
        }

        [Restores("Core.UI.Menus.FrontEnd.UIMenu_FrontEndBase", "OnActivateInternal")]
        public static void BaseOnActivateInternal(UIMenu_FrontEndBase self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.SetBackground();
            var audio = SingletonManager<AudioManager>.Instance;
            audio.m_radio.FadeInCustomStation(audio.FrontEndStation, audio.m_musicFadeInTime);
        }

        [Restores("Core.UI.Menus.FrontEnd.UIMenu_FrontEndBase", "OnDeactivateInternal")]
        public static void BaseOnDeactivateInternal(UIMenu_FrontEndBase self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            var audio = SingletonManager<AudioManager>.Instance;
            audio.m_radio.FadeOutAndStop(audio.m_musicFadeOutTime);
        }

        // Shows only the background objects listed for the SKU's app type.
        [Restores("Core.UI.Menus.FrontEnd.UIMenu_FrontEndBase", "SetBackground")]
        public static void SetBackground(UIMenu_FrontEndBase self) {
            var sku = Game.SKU;
            var appType = sku != null ? sku.AppType : default;
            foreach (var entry in self.backgroundToAppType)
                foreach (var go in entry.m_visible) go.SetActive(false);
            foreach (var entry in self.backgroundToAppType) {
                if (entry.m_appType != appType) continue;
                foreach (var go in entry.m_visible) go.SetActive(true);
            }
        }

        // ==== Core.UI.Menus.FrontEnd.UIMenu_FrontEnd ===============================================

        [Restores("Core.UI.Menus.FrontEnd.UIMenu_FrontEnd", "get_UseProvider")]
        public static bool get_UseProvider(UIMenu_FrontEnd self) => true;

        [Restores("Core.UI.Menus.FrontEnd.UIMenu_FrontEnd", "get_GameMenu")]
        public static UIV_GameMenu get_GameMenu(UIMenu_FrontEnd self) => self.m_gameMenu;

        [Restores("Core.UI.Menus.FrontEnd.UIMenu_FrontEnd", "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_FrontEnd self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            if ((object)self.m_gameMenu != null) self.m_gameMenu.PushProvider(self, false);
        }

        // NOT RESTORED: INPUT_OnContinue (loads the latest save slot). The "Continue" button is only
        // added when a town profile is active, which never happens with the fresh Editor profile.

        // A single-world SKU goes straight to the town-name dialog.
        [Restores("Core.UI.Menus.FrontEnd.UIMenu_FrontEnd", "INPUT_OnNewGame")]
        public static void INPUT_OnNewGame(UIMenu_FrontEnd self, UIV_ButtonWrapper a_uivButtonWrapper) {
            if (Game.SKU.DisableSaves) { Game.StateMachine.SetState<GameState_Run_In>(); return; }
            if (UIMenu_ModeSelect.ShouldShowModeSelect()) { IUIStack.OpenPrimary<UIMenu_ModeSelect>(null); return; }
            var world = Game.SKU.AvailableGameModes.m_availableWorlds[0];
            GameState_Run_In.GetActiveGameMode().SetMode(world);
            IUIStack.OpenPrimary<UIMenu_TownCreate>(m => { if (m is UIMenu_TownCreate create) create.m_mode = UIMenu_TownCreate.EMode.Create; });
        }

        [Restores("Core.UI.Menus.FrontEnd.UIMenu_FrontEnd", "INPUT_OnTutorial")]
        public static void INPUT_OnTutorial(UIMenu_FrontEnd self, UIV_ButtonWrapper a_tutorial) {
            foreach (var world in Game.SKU.AvailableGameModes.m_availableWorlds) {
                if (!world.m_isTutorial) continue;
                GameState_Run_In.GetActiveGameMode().SetMode(world);
                Game.StateMachine.SetState<GameState_Run_In>();
            }
        }

        [Restores("Core.UI.Menus.FrontEnd.UIMenu_FrontEnd", "INPUT_OnQuit")]
        public static void INPUT_OnQuit(UIMenu_FrontEnd self, UIV_ButtonWrapper a_uivButtonWrapper) => self.m_gameMenu.INPUT_Quit();

        // The button ids below are what the native code passes; the definitions on the prefab decide
        // each button's title and action.
        [Restores("Core.UI.Menus.FrontEnd.UIMenu_FrontEnd", "SetGameMenuButtons")]
        public static void SetGameMenuButtons(UIMenu_FrontEnd self, UIV_GameMenu a_menu) {
            var saves = SingletonManager<LoadSaveManager>.Instance;
            bool saveEnabled = saves.IsSaveEnabled;
            var menu = self.m_gameMenu;
            if (saveEnabled && saves.ActiveTownProfile != null) menu.AddButton(Label.Continue, self.INPUT_OnContinue);
            menu.AddButton(Label.New, self.INPUT_OnNewGame);
            if (saveEnabled) {
                if (saves.ActiveTownProfile != null) menu.AddButton(Label.Switch_Town);
                foreach (var world in Game.SKU.AvailableGameModes.m_availableWorlds) {
                    if (!world.m_isTutorial) continue;
                    menu.AddButton(Label.Tutorial, self.INPUT_OnTutorial);
                    break;
                }
                if (saves.ActiveTownProfile != null) menu.AddButton(Label.Load);
            }
            if (Game.SKU.m_supportsMultiplayer) menu.AddButton(Label.Online);
            menu.AddButton(Label.Options);
            if (saveEnabled) {
                if (Game.SKU.ShowWishlist) menu.AddButton(Label.Wishlist);
                if (Game.SKU.EnableFeedback) menu.AddButton(Label.Help);
            }
            if (Game.SKU.ShowCredits) menu.AddButton(Label.Save);
            menu.AddButton(Label.Quit, self.INPUT_OnQuit);
        }

        [Restores("Core.UI.Menus.FrontEnd.UIMenu_FrontEnd", "GetGameMenuSelectionMode")]
        public static UIV_GameMenu.EMode GetGameMenuSelectionMode(UIMenu_FrontEnd self) => UIV_GameMenu.EMode.Select;

        [Restores("Core.UI.Menus.FrontEnd.UIMenu_FrontEnd", "OnFocusSetInternal")]
        public static void OnFocusSetInternal(UIMenu_FrontEnd self) {
            if ((object)self.m_gameMenu != null) self.m_gameMenu.Select(true);
        }

        // ==== Core.UI.Menus.TownCreate.UIMenu_TownCreate ===========================================

        [Restores("Core.UI.Menus.TownCreate.UIMenu_TownCreate", "get_AddCancelAction")]
        public static bool get_AddCancelAction(UIMenu_TownCreate self) => true;

        [Restores("Core.UI.Menus.TownCreate.UIMenu_TownCreate", "SetCreate")]
        public static void SetCreate(UIMenu_TownCreate self) => self.m_mode = UIMenu_TownCreate.EMode.Create;

        [Restores("Core.UI.Menus.TownCreate.UIMenu_TownCreate", "SetEdit")]
        public static void SetEdit(UIMenu_TownCreate self, TownProfileInfo a_info) {
            self.m_mode = UIMenu_TownCreate.EMode.Edit;
            self.m_editInfo = a_info;
            self.m_textInput.m_inputField.text = self.m_editInfo.UIName;
        }

        [Restores("Core.UI.Menus.TownCreate.UIMenu_TownCreate", "RegisterEventsInternal")]
        public static void CreateRegisterEventsInternal(UIMenu_TownCreate self) {
            self.__base_RegisterEventsInternal();
            if ((object)self.m_submitButton != null) self.m_submitButton.OnSubmitted.AddListener(self.EVENT_OnSubmit);
        }

        [Restores("Core.UI.Menus.TownCreate.UIMenu_TownCreate", "DeregisterEventsInternal")]
        public static void CreateDeregisterEventsInternal(UIMenu_TownCreate self) {
            self.__base_DeregisterEventsInternal();
            if ((object)self.m_submitButton != null) self.m_submitButton.OnSubmitted.RemoveListener(self.EVENT_OnSubmit);
        }

        // While typing, cancel ends the edit and reselects the field instead of closing the dialog.
        [Restores("Core.UI.Menus.TownCreate.UIMenu_TownCreate", "INPUT_OnCancel")]
        public static bool CreateOnCancel(UIMenu_TownCreate self, UnityEngine.InputSystem.InputAction.CallbackContext a_obj) {
            if (self.m_focus != EState.True) return false;
            if (!self.m_textInput.m_inputField.isFocused && !self.m_textInput.m_activated) return self.TryClose();
            self.m_textInput.OnEndEdit(false);
            var manager = Selection;
            var playerId = self.OwnerPlayerId;
            manager.Get(playerId).SetSelectedObject(self.m_textInput.gameObject, true);
            return true;
        }

        [Restores("Core.UI.Menus.TownCreate.UIMenu_TownCreate", "OnFocusSetInternal")]
        public static void CreateOnFocusSetInternal(UIMenu_TownCreate self) {
            var manager = Selection;
            var playerId = self.OwnerPlayerId;
            manager.Get(playerId).SetSelectedObject(self.m_textInput.gameObject, true);
        }

        // Create: a pending profile for the selected world, then into the town (or the tutorial prompt).
        // Edit: rename the profile through the platform save layer.
        [Restores("Core.UI.Menus.TownCreate.UIMenu_TownCreate", "EVENT_OnSubmit")]
        public static void EVENT_OnSubmit(UIMenu_TownCreate self, UIV_ButtonWrapper a_obj) {
            self.m_pending = true;
            if (self.m_mode != UIMenu_TownCreate.EMode.Create) {
                self.m_editInfo.DisplayName = self.m_textInput.m_inputField.text;
                SerializationManager.__f_m_saveLoad(Singleton<SerializationManager>.Instance).SaveTownProfile(self.m_editInfo, self.OnRenameFailed, self.OnRenameSuccess);
                return;
            }
            string name = self.m_textInput.m_inputField.text;
            var profile = new TownProfileInfo(name, GameModeData.ExpectedWorldData, true);
            self.m_pending = false;
            SingletonManager<LoadSaveManager>.Instance.SetPendingProfile(profile);
            ContinueAfterProfile(self);
        }

        static void ContinueAfterProfile(UIMenu_TownCreate self) {
            if (!GameModeData.ExpectedWorldData.m_promptForTutorial) {
                Game.StateMachine.SetState<GameState_Run_In>();
                return;
            }
            UIMenu_Prompt.CreateYesNoPrompt(new LocalizedString("UI/TownCreate/TutorialPrompt"), self.EVENT_OnTutorialPrompt);
        }

        [Restores("Core.UI.Menus.TownCreate.UIMenu_TownCreate", "OnRenameSuccess")]
        public static void OnRenameSuccess(UIMenu_TownCreate self) {
            self.m_pending = false;
            IUIStack.ClosePrimary<UIMenu_TownCreate>();
            GlobalEvents.OnTownProfileRenamed?.Invoke();
        }

        [Restores("Core.UI.Menus.TownCreate.UIMenu_TownCreate", "OnRenameFailed")]
        public static void OnRenameFailed(UIMenu_TownCreate self) => self.m_pending = false;

        [Restores("Core.UI.Menus.TownCreate.UIMenu_TownCreate", "OnSuccess")]
        public static void OnSuccess(UIMenu_TownCreate self, TownProfileInfo a_obj) {
            self.m_pending = false;
            SingletonManager<LoadSaveManager>.Instance.SetPendingProfile(a_obj);
            ContinueAfterProfile(self);
        }

        [Restores("Core.UI.Menus.TownCreate.UIMenu_TownCreate", "OnFail")]
        public static void OnFail(UIMenu_TownCreate self) => self.m_pending = false;

        // "Yes" (0) plays the tutorial first and continues into the town afterwards.
        [Restores("Core.UI.Menus.TownCreate.UIMenu_TownCreate", "EVENT_OnTutorialPrompt")]
        public static void EVENT_OnTutorialPrompt(UIMenu_TownCreate self, int a_obj) {
            if (a_obj == 0) {
                foreach (var world in Game.SKU.AvailableGameModes.m_availableWorlds) {
                    if (!world.m_isTutorial) continue;
                    GameState_Run_In.ContinueToGameAfterTutorial = true;
                    GameState_Run_In.GetActiveGameMode().SetMode(world);
                }
            }
            Game.StateMachine.SetState<GameState_Run_In>();
        }
    }
}
