using System.Collections.Generic;
using System.IO;
using System.Text;
using Core.Actors.Modules;
using Core.GameData;
using Core.GameData.Data;
using Core.Input;
using Core.Input.Modules;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers.Common;
using Core.Platform;
using Core.Platform.PC;
using Core.Serialization;
using Core.States;
using Core.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;

namespace GGT.Recovery.States {
    // Pass par6, area "glyph": Core.Input / Core.GameData / Core.Platform leftovers.
    // Translated from the native code (Ghidra pseudocode cross-checked with ISIL).
    public static class P6GlyphA {
        // ---------------- Core.Input.InputGlyphDef ----------------

        // Native: rebuilds m_list from the input layout named by Layout (virtual slot 17), keeping the sprites of entries
        // whose ControlPath already existed.
        [Restores("Core.Input.InputGlyphDef", "Regenerate")]
        public static void InputGlyphDef_Regenerate(InputGlyphDef self) {
            string layoutName = self.Layout;
            if (layoutName == null || layoutName.Length == 0) return;
            List<InputGlyphDef.GlyphDef> previous = new List<InputGlyphDef.GlyphDef>(self.m_list);
            self.m_list.Clear();
            InputControlLayout layout = InputSystem.LoadLayout(self.Layout);
            string path = string.Format("<{0}>", layout.name);
            self.AddLayout(path, self.Layout);
            foreach (InputGlyphDef.GlyphDef old in previous) {
                for (int i = 0; i < self.m_list.Count; i++) {
                    InputGlyphDef.GlyphDef entry = self.m_list[i];
                    if (entry.ControlPath == old.ControlPath) {
                        entry.Sprite = old.Sprite;
                        self.m_list[i] = entry;
                    }
                }
            }
        }

        // Native: one GlyphDef per control of the layout (path "{a_path}/{name}", no sprite), recursing into the control's
        // own layout when it has one.
        [Restores("Core.Input.InputGlyphDef", "AddLayout")]
        public static void InputGlyphDef_AddLayout(InputGlyphDef self, string a_path, string a_layout) {
            InputControlLayout layout = InputSystem.LoadLayout(a_layout);
            foreach (InputControlLayout.ControlItem control in layout.controls) {
                string controlPath = string.Format("{0}/{1}", a_path, control.name);
                self.m_list.Add(new InputGlyphDef.GlyphDef {
                    ControlPath = controlPath,
                    ControlName = control.name.ToString(),
                    Sprite = null
                });
                string childLayout = control.layout.ToString();
                if (childLayout != null && childLayout.Length != 0) {
                    self.AddLayout(controlPath, control.layout.ToString());
                }
            }
        }

        // ---------------- Core.Input.Wrapper.PlayerWrapperIdentityModule ----------------

        // Native: reads the saved NPC definition component of this player from the loaded bytes and commits it.
        [Restores("Core.Input.Wrapper.PlayerWrapperIdentityModule", "CALLBACK_OnLoadSuccess")]
        public static void PlayerWrapperIdentityModule_CALLBACK_OnLoadSuccess(PlayerWrapperIdentityModule self, byte[] a_obj) {
            MemoryStream stream = new MemoryStream(a_obj, true);
            SerializerRead serializer = new SerializerRead(stream);
            int version = serializer.ReadEncodedInt();
            serializer.Version = version;
            NPCDefinitionModule.Component component = NPCDefinitionModule.Component.Components.Get(self.Source.ActorId);
            serializer.AddChildSerialize(version, ref component); // approx: inlined SerializationExtensions.AddChildSerialize<T>
            component.Commit(true);
        }

        // ---------------- Core.Platform.IInvitePlatform ----------------

        // Native: while a game is running, leave it (GameState_Run_Out) when the game can be paused or is already paused.
        [Restores("Core.Platform.IInvitePlatform", "TryJoin")]
        public static void IInvitePlatform_TryJoin() {
            if (RuntimeManager.Instance.RuntimeState != RuntimeManager.ERuntimeState.Ready) return;
            if (!(GameManager.Instance.StateMachine.CurrentState is GameState_Run) || !UIManager.Instance.CanPause) {
                if (!(GameManager.Instance.StateMachine.CurrentState is GameState_Pause)) return;
            }
            GameManager.Instance.StateMachine.SetState<GameState_Run_Out>();
        }

        // ---------------- Core.GameData.GameData ----------------

        // Native: returns null.
        [Restores("Core.GameData.GameData", "GetStartingData")]
        public static GameData.IStartingData GameData_GetStartingData() { return null; }

        // Native: bare return.
        [Restores("Core.GameData.GameData", "SetDefaultValues")]
        public static void GameData_SetDefaultValues(GameData self) { }

        // Native: bare return.
        [Restores("Core.GameData.GameData", "PostInitInternal")]
        public static void GameData_PostInitInternal(GameData self) { }

        // Native: bare return.
        [Restores("Core.GameData.GameData", "OnNewGame")]
        public static void GameData_OnNewGame(GameData self, WorldData a_data) { }

        // Native: bare return.
        [Restores("Core.GameData.GameData", "OnNewDay")]
        public static void GameData_OnNewDay(GameData self) { }

        // Native: bare return.
        [Restores("Core.GameData.GameData", "InitStartingDataInternal")]
        public static void GameData_InitStartingDataInternal(GameData self, bool a_isNewGame, GameData.IStartingData a_data) { }

        // ---------------- natively empty methods (bare return) ----------------

        [Restores("Core.Input.Wrapper.PlayerWrapperIdentityModule", "Save")]
        public static void PlayerWrapperIdentityModule_Save(PlayerWrapperIdentityModule self) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperIdentityModule", "Load")]
        public static void PlayerWrapperIdentityModule_Load(PlayerWrapperIdentityModule self) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperIdentityModule", "OnCreated")]
        public static void PlayerWrapperIdentityModule_OnCreated(PlayerWrapperIdentityModule self) { }

        [Restores("Core.Input.RebindOperation", "Log")]
        public static void RebindOperation_Log(string a_log) { }

        [Restores("Core.GameData.Data.GameData_MapFilters", "InitializeNewPlayer")]
        public static void GameData_MapFilters_InitializeNewPlayer(GameData_MapFilters self, int a_actorId) { }

        [Restores("Core.Input.Modules.InputGlyphModule", "OnGameExitInternal")]
        public static void InputGlyphModule_OnGameExitInternal(InputGlyphModule self) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperGlyphModule", "OnDisposed")]
        public static void PlayerWrapperGlyphModule_OnDisposed(PlayerWrapperGlyphModule self, bool a_isQuitting) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperGlyphModule", "OnCreated")]
        public static void PlayerWrapperGlyphModule_OnCreated(PlayerWrapperGlyphModule self) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperGlyphModule", "OnCleanInternal")]
        public static void PlayerWrapperGlyphModule_OnCleanInternal(PlayerWrapperGlyphModule self) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperModule", "OnPlayerIdSet")]
        public static void PlayerWrapperModule_OnPlayerIdSet(PlayerWrapperModule self) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperModule", "OnGameReady")]
        public static void PlayerWrapperModule_OnGameReady(PlayerWrapperModule self) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperModule", "LogMsg")]
        public static void PlayerWrapperModule_LogMsg(PlayerWrapperModule self, string a_log) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "PostInitInternal")]
        public static void PlayerWrapperBase_PostInitInternal(PlayerWrapperBase self) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "OnInitInternal")]
        public static void PlayerWrapperBase_OnInitInternal(PlayerWrapperBase self) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "OnDisable")]
        public static void PlayerWrapperBase_OnDisable(PlayerWrapperBase self) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "OnDestroy")]
        public static void PlayerWrapperBase_OnDestroy(PlayerWrapperBase self) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "LogMsg")]
        public static void PlayerWrapperBase_LogMsg(PlayerWrapperBase self, string a_log) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "GetDebugStringInternal")]
        public static void PlayerWrapperBase_GetDebugStringInternal(PlayerWrapperBase self, ref StringBuilder a_sb) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "DoUpdateInternal")]
        public static void PlayerWrapperBase_DoUpdateInternal(PlayerWrapperBase self) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "DisposeInternalBeforeModules")]
        public static void PlayerWrapperBase_DisposeInternalBeforeModules(PlayerWrapperBase self, bool a_isQuitting) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "DisposeInternalAfterModules")]
        public static void PlayerWrapperBase_DisposeInternalAfterModules(PlayerWrapperBase self, bool a_isQuitting) { }

        [Restores("Core.Input.Wrapper.PlayerWrapperBase", "CheckInit")]
        public static void PlayerWrapperBase_CheckInit(PlayerWrapperBase self) { }

        [Restores("Core.Input.Wrapper.PlayerChatModule", "OnDisposed")]
        public static void PlayerChatModule_OnDisposed(PlayerChatModule self, bool a_isQuitting) { }

        [Restores("Core.Input.Wrapper.PlayerChatModule", "OnCreated")]
        public static void PlayerChatModule_OnCreated(PlayerChatModule self) { }

        [Restores("Core.GameData.GameDataSetup", "OnBeforeSerializeInternal")]
        public static void GameDataSetup_OnBeforeSerializeInternal(GameDataSetup self, bool a_isNewOrDupe) { }

        [Restores("Core.GameData.Data.GameData_ConversationHistory", "OnNewGame")]
        public static void GameData_ConversationHistory_OnNewGame(GameData_ConversationHistory self, WorldData a_data) { }

        [Restores("Core.GameData.Data.GameData_ConversationHistory/Conversation", "SetDefaultValues")]
        public static void GameData_ConversationHistory_Conversation_SetDefaultValues(ref GameData_ConversationHistory.Conversation self) { }

        [Restores("Core.Platform.PC.GenericPCPlatform", "Init")]
        public static void GenericPCPlatform_Init(GenericPCPlatform self) { }

        [Restores("Core.Input.InvertableComposite", "Init")]
        public static void InvertableComposite_Init() { }

        [Restores("Core.Input.Wrapper.PlayerWrapperModule_Local", "HandleOnControlsChange")]
        public static void PlayerWrapperModule_Local_HandleOnControlsChange(PlayerWrapperModule_Local self, InputManager.EControlType a_type) { }

        [Restores("Core.Platform.SaveDataNoImp", "DeleteFile")]
        public static void SaveDataNoImp_DeleteFile(SaveDataNoImp self, string filename, TownProfileInfo a_townProfile) { }

        [Restores("Core.Platform.PC.SaveDataPC", "ArchiveFile")]
        public static void SaveDataPC_ArchiveFile(SaveDataPC self, string a_path) { }

        [Restores("Core.Platform.SaveGameInfo_Details", "BuildDetails")]
        public static void SaveGameInfo_Details_BuildDetails(SaveGameInfo_Details self) { }
    }
}
