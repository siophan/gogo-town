using System;
using System.Collections.Generic;
using Core.Common;
using Core.Data;
using Core.Input;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Player;
using Core.UI.Selectables;
using Core.UISelection;
using Core.UISelection.Modules;
using Core.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace GGT.Recovery.Selection {
    // Core.UISelection.SelectionManager / PlayerSelection and the per-control-scheme selection
    // modules, translated from native code (Recovery/isil-annotated/SelectionManager.txt,
    // PlayerSelection.txt, SelectionManagerModule.txt, MKBModule.txt, ControllerModule.txt).
    public static class RestoredSelectionManager {
        // ---------------------------------------------------------------- SelectionManager

        [Restores("Core.UISelection.SelectionManager", ".ctor")]
        public static void Ctor(SelectionManager self) {
            self.m_playerSelection = new Dictionary<ELocalPlayerId, PlayerSelection>();
            self.OnSelectionChanged = new Callback<ELocalPlayerId, GameObject, GameObject>();
        }

        [Restores("Core.UISelection.SelectionManager", "OnGameExitInternal")]
        public static void OnGameExitInternal(SelectionManager self) { }

        [Restores("Core.UISelection.SelectionManager", "PostInitInternal")]
        public static void PostInitInternal(SelectionManager self) { }

        [Restores("Core.UISelection.SelectionManager", "get_GlobalPauseState")]
        public static StateHandler<bool> get_GlobalPauseState(SelectionManager self) => self.m_globalPauseState;

        [Restores("Core.UISelection.SelectionManager", "AddPlayer")]
        public static void AddPlayer(SelectionManager self, ELocalPlayerId a_identifier) =>
            self.m_playerSelection[a_identifier] = new PlayerSelection(a_identifier, self, self.m_moduleTypes);

        [Restores("Core.UISelection.SelectionManager", "RemovePlayer")]
        public static void RemovePlayer(SelectionManager self, ELocalPlayerId a_playerId) {
            if (!self.m_playerSelection.TryGetValue(a_playerId, out var selection)) return;
            selection.Dispose();
            self.m_playerSelection.Remove(a_playerId);
        }

        [Restores("Core.UISelection.SelectionManager", "DoUnscaledUpdate")]
        public static void DoUnscaledUpdate(SelectionManager self, float a_deltaTime, float a_unscaledDeltaTime) {
            self.__base_DoUnscaledUpdate(a_deltaTime, a_unscaledDeltaTime);
            foreach (var pair in self.m_playerSelection) pair.Value.DoUnscaledUpdate(a_deltaTime, a_unscaledDeltaTime);
        }

        [Restores("Core.UISelection.SelectionManager", "TriggerSelectionChanged")]
        public static void TriggerSelectionChanged(SelectionManager self, ELocalPlayerId a_playerId, GameObject a_prev, GameObject a_new) =>
            self.OnSelectionChanged?.Invoke(a_playerId, a_prev, a_new);

        // ELocalPlayerId.None falls back to the primary player.
        [Restores("Core.UISelection.SelectionManager", "Get")]
        public static PlayerSelection Get(SelectionManager self, ELocalPlayerId a_playerId) {
            var id = a_playerId == ELocalPlayerId.None ? ELocalPlayerId.Primary : a_playerId;
            if (self.m_playerSelection.TryGetValue(id, out var selection)) return selection;
            throw new IndexOutOfRangeException(string.Format("No PlayerSelection for {0}", id));
        }

        [Restores("Core.UISelection.SelectionManager", "get_Item")]
        public static GameObject get_Item(SelectionManager self, ELocalPlayerId a_playerId) =>
            PlayerSelection.__bf_ActiveModule(self.Get(a_playerId))?.CurrentSelectedObject;

        [Restores("Core.UISelection.SelectionManager", "set_Item")]
        public static void set_Item(SelectionManager self, ELocalPlayerId a_playerId, GameObject value) =>
            self.Get(a_playerId).SetSelectedObject(value, true);

        [Restores("Core.UISelection.SelectionManager", "SetSelectedObject")]
        public static void SetSelectedObject(SelectionManager self, ELocalPlayerId a_playerId, GameObject a_gameObject, bool a_setDefault) =>
            self.Get(a_playerId).SetSelectedObject(a_gameObject, a_setDefault);

        [Restores("Core.UISelection.SelectionManager", "SetSelectedObject")]
        public static void SetSelectedObject(SelectionManager self, ELocalPlayerId a_playerId, UIS_Button a_primaryButtonButton, bool a_setDefault) {
            var selection = self.Get(a_playerId);
            selection.SetSelectedObject(a_primaryButtonButton.gameObject, a_setDefault);
        }

        [Restores("Core.UISelection.SelectionManager", "IsSelected")]
        public static bool IsSelected(SelectionManager self, ELocalPlayerId a_playerId, GameObject a_object) =>
            PlayerSelection.__bf_ActiveModule(self.Get(a_playerId))?.CurrentSelectedObject == a_object;

        [Restores("Core.UISelection.SelectionManager", "ClearSelection")]
        public static void ClearSelection(SelectionManager self, ELocalPlayerId a_playerId) {
            if (self.m_playerSelection.TryGetValue(a_playerId, out var selection)) selection.ClearSelection();
        }

        [Restores("Core.UISelection.SelectionManager", "ClearSelectedObject")]
        public static void ClearSelectedObject(SelectionManager self, ELocalPlayerId a_playerId, GameObject a_buttonGameObject) =>
            self.Get(a_playerId).ClearSelectedObject(a_buttonGameObject);

        [Restores("Core.UISelection.SelectionManager", "WasMouseBlockedLastFrame")]
        public static bool WasMouseBlockedLastFrame(SelectionManager self, ELocalPlayerId a_playerId) =>
            PlayerSelection.__bf_WasMouseBlockedLastFrame(self.Get(a_playerId));

        // ---------------------------------------------------------------- PlayerSelection

        [Restores("Core.UISelection.PlayerSelection", ".ctor")]
        public static void SelectionCtor(PlayerSelection self, ELocalPlayerId a_localWrapperId, SelectionManager a_manager, TypeRef[] a_modules) {
            self.m_manager = a_manager;
            self.m_localWrapperId = a_localWrapperId;
            var players = SingletonManager<PlayerManager>.Instance;
            self.m_wrapperLocal = a_localWrapperId == ELocalPlayerId.Primary
                ? PlayerManager.__bf_LocalPrimaryPlayerWrapper(players)
                : players.GetLocalWrapperFromLocalId(self.m_localWrapperId);
            self.Init(a_modules);
        }

        [Restores("Core.UISelection.PlayerSelection", "get_EventSystem")]
        public static UnityEngine.EventSystems.EventSystem get_EventSystem(PlayerSelection self) => self.m_wrapperLocal.m_eventSystem;

        [Restores("Core.UISelection.PlayerSelection", "get_PauseState")]
        public static StateHandler<bool> get_PauseState(PlayerSelection self) => self.m_pauseState;

        [Restores("Core.UISelection.PlayerSelection", "get_IsPaused")]
        public static bool get_IsPaused(PlayerSelection self) => self.m_pauseState.GetValue();

        [Restores("Core.UISelection.PlayerSelection", "get_CurrentSelectedObject")]
        public static GameObject get_CurrentSelectedObject(PlayerSelection self) =>
            PlayerSelection.__bf_ActiveModule(self)?.CurrentSelectedObject;

        [Restores("Core.UISelection.PlayerSelection", "get_SelectionModules")]
        public static List<SelectionManagerModule> get_SelectionModules(PlayerSelection self) => self.m_selectionModules;

        [Restores("Core.UISelection.PlayerSelection", "get_IsMouseBlocked")]
        public static bool get_IsMouseBlocked(PlayerSelection self) => self.m_wrapperLocal.m_eventSystem.IsPointerOverGameObject();

        [Restores("Core.UISelection.PlayerSelection", "SelectionLog")]
        public static void SelectionLog(PlayerSelection a_selection, string a_log) { }

        [Restores("Core.UISelection.PlayerSelection", "Init")]
        public static void Init(PlayerSelection self, TypeRef[] a_modules) {
            self.m_pauseState = new StateHandler<bool>(false, self.FUNC_CalculateIsPaused);
            self.m_pauseState.OnChanged.AddListener(self.EVENT_HandleOnPauseStateChanged);
            self.m_selectionModules = new List<SelectionManagerModule>();
            for (int i = 0; i < a_modules.Length; i++) {
                var module = (SelectionManagerModule)Activator.CreateInstance(a_modules[i].Type);
                module.Init(self);
                self.m_selectionModules.Add(module);
            }
            SingletonManager<InputManager>.Instance.OnControllerChange.AddListener(self.EVENT_HandleOnControllerChanged);
            self.SetActiveModule();
        }

        [Restores("Core.UISelection.PlayerSelection", "Dispose")]
        public static void Dispose(PlayerSelection self) {
            SingletonManager<InputManager>.Instance.OnControllerChange.RemoveListener(self.EVENT_HandleOnControllerChanged);
            if (self.m_pauseState != null) self.m_pauseState.OnChanged.RemoveListener(self.EVENT_HandleOnPauseStateChanged);
            foreach (var module in self.m_selectionModules) module.Dispose();
        }

        // The active module follows the EventSystem; the others only get a passive tick.
        [Restores("Core.UISelection.PlayerSelection", "DoUnscaledUpdate")]
        public static void DoUnscaledUpdate(PlayerSelection self, float a_deltaTime, float a_unscaledDeltaTime) {
            PlayerSelection.__bf_WasMouseBlockedLastFrame(self) = self.m_wrapperLocal.m_eventSystem.IsPointerOverGameObject();
            if (self.m_selectionModules == null) return;
            foreach (var module in self.m_selectionModules) {
                if (module.Active) module.ActiveTick();
                else module.PassiveTick();
            }
        }

        [Restores("Core.UISelection.PlayerSelection", "SetActiveModule")]
        public static void SetActiveModule(PlayerSelection self) {
            foreach (var module in self.m_selectionModules) {
                if (!module.MatchesInput(self.m_wrapperLocal.ActiveControllerType)) continue;
                self.ActivateModule(module);
                return;
            }
        }

        [Restores("Core.UISelection.PlayerSelection", "ActivateModule")]
        public static void ActivateModule(PlayerSelection self, SelectionManagerModule module) {
            if (module == PlayerSelection.__bf_ActiveModule(self)) return;
            PlayerSelection.__bf_ActiveModule(self)?.Deactivate();
            PlayerSelection.__bf_ActiveModule(self) = module;
            PlayerSelection.__bf_ActiveModule(self)?.Activate();
        }

        [Restores("Core.UISelection.PlayerSelection", "FUNC_CalculateIsPaused")]
        public static bool FUNC_CalculateIsPaused(PlayerSelection self, IEnumerable<bool> a_arg) {
            foreach (var value in a_arg) if (value) return true;
            return false;
        }

        [Restores("Core.UISelection.PlayerSelection", "EVENT_HandleOnControllerChanged")]
        public static void EVENT_HandleOnControllerChanged(PlayerSelection self, ELocalPlayerId a_playerId, InputManager.EControlType a_controlType) {
            if (a_playerId == self.m_localWrapperId) self.SetActiveModule();
        }

        [Restores("Core.UISelection.PlayerSelection", "EVENT_HandleOnPauseStateChanged")]
        public static void EVENT_HandleOnPauseStateChanged(PlayerSelection self, bool a_value) =>
            self.m_wrapperLocal.m_eventSystem.sendNavigationEvents = !a_value;

        // PrevSelectedObject is cleared while listeners run and put back afterwards.
        [Restores("Core.UISelection.PlayerSelection", "TriggerSelectionChange")]
        public static void TriggerSelectionChange(PlayerSelection self) {
            if (self.m_pauseState.GetValue()) return;
            var active = PlayerSelection.__bf_ActiveModule(self);
            if (active == null) return;
            var prev = active.PrevSelectedObject;
            SelectionManagerModule.__bf_PrevSelectedObject(active) = null;
            self.m_manager.TriggerSelectionChanged(self.m_localWrapperId, prev, PlayerSelection.__bf_ActiveModule(self).CurrentSelectedObject);
            SelectionManagerModule.__bf_PrevSelectedObject(PlayerSelection.__bf_ActiveModule(self)) = prev;
        }

        [Restores("Core.UISelection.PlayerSelection", "ClearSelection")]
        public static void ClearSelection(PlayerSelection self) {
            if (self.m_pauseState.GetValue()) return;
            var events = self.m_wrapperLocal.m_eventSystem;
            events.firstSelectedGameObject = null;
            if (!events.alreadySelecting) events.SetSelectedGameObject(null);
            PlayerSelection.__bf_ActiveModule(self)?.ClearSelection();
        }

        [Restores("Core.UISelection.PlayerSelection", "HoverObject")]
        public static void HoverObject(PlayerSelection self, GameObject obj) {
            if (self.m_pauseState.GetValue()) return;
            foreach (var module in self.m_selectionModules) module.HoverObject(obj);
        }

        [Restores("Core.UISelection.PlayerSelection", "ClearHoverObject")]
        public static void ClearHoverObject(PlayerSelection self, GameObject obj) {
            if (self.m_pauseState.GetValue()) return;
            foreach (var module in self.m_selectionModules) module.ClearHoverObject(obj);
        }

        // Mouse-driven selection always counts as a "first" selection.
        [Restores("Core.UISelection.PlayerSelection", "IsFirstSelection")]
        public static bool IsFirstSelection(PlayerSelection self, GameObject a_gameObject) {
            if (self.m_pauseState.GetValue()) return false;
            foreach (var module in self.m_selectionModules) {
                if (!module.Active) continue;
                if (module is MKBModule) return true;
                if (module.IsFirstSelection(a_gameObject)) return true;
            }
            return false;
        }

        // While paused only a "default" selection goes through: straight to the EventSystem, and
        // the modules forget what they had.
        [Restores("Core.UISelection.PlayerSelection", "SetSelectedObject")]
        public static void SetSelectedObject(PlayerSelection self, GameObject obj, bool setAsDefault) {
            if (!self.m_pauseState.GetValue()) {
                foreach (var module in self.m_selectionModules) module.SetSelectedObject(obj, setAsDefault);
                return;
            }
            if (!setAsDefault) return;
            self.m_wrapperLocal.m_eventSystem.SetSelectedGameObject(obj);
            foreach (var module in self.m_selectionModules) module.ClearSelection();
        }

        [Restores("Core.UISelection.PlayerSelection", "SetSelectedObjectImmediate")]
        public static void SetSelectedObjectImmediate(PlayerSelection self, Selectable selectable, bool setAsDefault) {
            if (self.m_pauseState.GetValue()) return;
            foreach (var module in self.m_selectionModules) module.SetSelectedObjectImmediate(selectable, setAsDefault);
        }

        [Restores("Core.UISelection.PlayerSelection", "ClearSelectedObject")]
        public static void ClearSelectedObject(PlayerSelection self, GameObject obj) {
            if (self.m_pauseState.GetValue()) return;
            foreach (var module in self.m_selectionModules) module.ClearSelectedObject(obj);
        }

        // ---------------------------------------------------------------- SelectionManagerModule

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "Init")]
        public static void ModuleInit(SelectionManagerModule self, PlayerSelection a_owner) {
            SelectionManagerModule.__bf_Active(self) = false;
            self.m_owner = a_owner;
        }

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "IsFirstSelection")]
        public static bool ModuleIsFirstSelection(SelectionManagerModule self, GameObject a_obj) =>
            SelectionManagerModule.__bf_DefaultSelectedObject(self) == a_obj && SelectionManagerModule.__bf_PrevSelectedObject(self) == null;

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "ResetModule")]
        public static void ResetModule(SelectionManagerModule self) => self.OnDispose();

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "OnDispose")]
        public static void OnDispose(SelectionManagerModule self) { }

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "Activate")]
        public static void Activate(SelectionManagerModule self) {
            SelectionManagerModule.__bf_Active(self) = true;
            self.OnActivate();
        }

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "OnActivate")]
        public static void OnActivate(SelectionManagerModule self) => self.ResumeSelection();

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "Deactivate")]
        public static void Deactivate(SelectionManagerModule self) {
            SelectionManagerModule.__bf_Active(self) = false;
            self.OnDeactivate();
        }

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "OnDeactivate")]
        public static void OnDeactivate(SelectionManagerModule self) { }

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "Dispose")]
        public static void ModuleDispose(SelectionManagerModule self) { }

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "ActiveTick")]
        public static void ActiveTick(SelectionManagerModule self) => self.TryAutoSelect();

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "PassiveTick")]
        public static void PassiveTick(SelectionManagerModule self) { }

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "HoverObject")]
        public static void ModuleHoverObject(SelectionManagerModule self, GameObject a_obj) { }

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "ClearHoverObject")]
        public static void ModuleClearHoverObject(SelectionManagerModule self, GameObject a_obj) { }

        // Reselect what this module had, or its default when that object is gone.
        [Restores("Core.UISelection.Modules.SelectionManagerModule", "ResumeSelection")]
        public static void ResumeSelection(SelectionManagerModule self) {
            var current = SelectionManagerModule.__bf_CurrentSelectedObject(self);
            self.SetSelectedObject(current == null ? SelectionManagerModule.__bf_DefaultSelectedObject(self) : current, false);
        }

        // Adopt whatever the EventSystem selected on its own (navigation, clicks).
        [Restores("Core.UISelection.Modules.SelectionManagerModule", "TryAutoSelect")]
        public static void TryAutoSelect(SelectionManagerModule self) {
            var events = self.m_owner.m_wrapperLocal.m_eventSystem;
            if (events.currentSelectedGameObject == SelectionManagerModule.__bf_CurrentSelectedObject(self)) return;
            self.SetSelectedObject(self.m_owner.m_wrapperLocal.m_eventSystem.currentSelectedGameObject, false);
        }

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "ClearSelection")]
        public static void ModuleClearSelection(SelectionManagerModule self) {
            SelectionManagerModule.__bf_CurrentSelectedObject(self) = null;
            SelectionManagerModule.__bf_PrevSelectedObject(self) = null;
            SelectionManagerModule.__bf_DefaultSelectedObject(self) = null;
        }

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "ClearDefaultSelectedObject")]
        public static void ClearDefaultSelectedObject(SelectionManagerModule self) => SelectionManagerModule.__bf_DefaultSelectedObject(self) = null;

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "SetDefaultSelectedObject")]
        public static void SetDefaultSelectedObject(SelectionManagerModule self, GameObject a_obj) {
            if (SelectionManagerModule.__bf_Active(self)) self.m_owner.m_wrapperLocal.m_eventSystem.firstSelectedGameObject = a_obj;
            SelectionManagerModule.__bf_DefaultSelectedObject(self) = a_obj;
        }

        // Returns false when nothing changed (module and EventSystem both already on a_obj).
        [Restores("Core.UISelection.Modules.SelectionManagerModule", "SetSelectedObject")]
        public static bool ModuleSetSelectedObject(SelectionManagerModule self, GameObject a_obj, bool setAsDefault) {
            if (setAsDefault) self.ClearSelection();
            var events = self.m_owner.m_wrapperLocal.m_eventSystem;
            if (SelectionManagerModule.__bf_CurrentSelectedObject(self) == a_obj && events.currentSelectedGameObject == a_obj) return false;
            SelectionManagerModule.__bf_PrevSelectedObject(self) = SelectionManagerModule.__bf_CurrentSelectedObject(self);
            SelectionManagerModule.__bf_CurrentSelectedObject(self) = a_obj;
            if (setAsDefault) self.SetDefaultSelectedObject(a_obj);
            if (SelectionManagerModule.__bf_Active(self) && !events.alreadySelecting) {
                events.SetSelectedGameObject(a_obj);
                self.m_owner.TriggerSelectionChange();
            }
            return true;
        }

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "SetSelectedObjectImmediate")]
        public static bool ModuleSetSelectedObjectImmediate(SelectionManagerModule self, Selectable a_selectable, bool a_setAsDefault) {
            if (!self.SetSelectedObject(a_selectable.gameObject, a_setAsDefault)) return false;
            a_selectable.Select();
            return true;
        }

        [Restores("Core.UISelection.Modules.SelectionManagerModule", "ClearSelectedObject")]
        public static void ModuleClearSelectedObject(SelectionManagerModule self, GameObject a_obj) { }

        // ---------------------------------------------------------------- MKBModule

        [Restores("Core.UISelection.Modules.MKBModule", "get_Name")]
        public static string MKB_get_Name(MKBModule self) => "MKB";

        [Restores("Core.UISelection.Modules.MKBModule", "MatchesInput")]
        public static bool MKB_MatchesInput(MKBModule self, InputManager.EControlType a_type) => a_type == InputManager.EControlType.MKB;

        [Restores("Core.UISelection.Modules.MKBModule", "ActiveTick")]
        public static void MKB_ActiveTick(MKBModule self) { }

        [Restores("Core.UISelection.Modules.MKBModule", "ClearSelectedObject")]
        public static void MKB_ClearSelectedObject(MKBModule self, GameObject a_obj) {
            if (SelectionManagerModule.__bf_CurrentSelectedObject(self) == a_obj) self.SetSelectedObject(null, false);
        }

        // With a mouse, hovering is selecting.
        [Restores("Core.UISelection.Modules.MKBModule", "HoverObject")]
        public static void MKB_HoverObject(MKBModule self, GameObject a_obj) => self.SetSelectedObject(a_obj, false);

        [Restores("Core.UISelection.Modules.MKBModule", "ClearHoverObject")]
        public static void MKB_ClearHoverObject(MKBModule self, GameObject a_obj) { }

        [Restores("Core.UISelection.Modules.MKBModule", "SetDefaultSelectedObject")]
        public static void MKB_SetDefaultSelectedObject(MKBModule self, GameObject a_obj) { }

        [Restores("Core.UISelection.Modules.MKBModule", "SetSelectedObject")]
        public static bool MKB_SetSelectedObject(MKBModule self, GameObject a_obj, bool setAsDefault) {
            if (setAsDefault) return false;
            return self.__base_SetSelectedObject(a_obj, false);
        }

        [Restores("Core.UISelection.Modules.MKBModule", "ResumeSelection")]
        public static void MKB_ResumeSelection(MKBModule self) => self.SetSelectedObject(null, false);

        // ---------------------------------------------------------------- ControllerModule

        [Restores("Core.UISelection.Modules.ControllerModule", "get_Name")]
        public static string Controller_get_Name(ControllerModule self) => "Controller";

        [Restores("Core.UISelection.Modules.ControllerModule", "MatchesInput")]
        public static bool Controller_MatchesInput(ControllerModule self, InputManager.EControlType a_type) => a_type == InputManager.EControlType.Controller;

        // ---------------------------------------------------------------- PlayerManager lookups used above

        [Restores("Core.Player.PlayerManager", "GetLocalWrapperFromLocalId")]
        public static PlayerWrapper_Local GetLocalWrapperFromLocalId(PlayerManager self, ELocalPlayerId a_localId) {
            foreach (var wrapper in self.m_allWrappers)
                if (wrapper is PlayerWrapper_Local local && PlayerWrapper_Local.__bf_LocalId(local) == a_localId) return local;
            return null;
        }

        [Restores("Core.Player.PlayerManager", "TryGetLocalWrapper")]
        public static bool TryGetLocalWrapper(PlayerManager self, ELocalPlayerId a_playerId, out PlayerWrapper_Local a_wrapper) =>
            self.m_localPlayers.TryGetValue(a_playerId, out a_wrapper);
    }

    // Core.Data.TypeRef: a serializable System.Type reference (Recovery/isil-annotated/TypeRef.txt).
    // SelectionManager.m_moduleTypes depends on OnAfterDeserialize resolving the type.
    public static class RestoredTypeRef {
        // approx: native just returns m_type. In the Editor a domain reload can run OnAfterDeserialize before
        // the type resolves (see below), so a missing type is resolved again from the kept name on first use.
        [Restores("Core.Data.TypeRef", "get_Type")]
        public static Type get_Type(TypeRef self) {
            if (TypeRef.__f_m_type(self) == null && !string.IsNullOrEmpty(TypeRef.__f_m_typeRef(self)))
                TypeRef.__f_m_type(self) = Resolve(TypeRef.__f_m_typeRef(self));
            return TypeRef.__f_m_type(self);
        }

        [Restores("Core.Data.TypeRef", "set_Type")]
        public static void set_Type(TypeRef self, Type value) {
            TypeRef.__f_m_type(self) = value;
            TypeRef.__f_m_typeRef(self) = TypeRef.__f_m_type(self) != null ? TypeRef.__f_m_type(self).AssemblyQualifiedName : string.Empty;
        }

        [Restores("Core.Data.TypeRef", ".ctor")]
        public static void Ctor(TypeRef self, Type a_type) {
            TypeRef.__f_m_type(self) = a_type;
            TypeRef.__f_m_typeRef(self) = a_type.AssemblyQualifiedName;
        }

        [Restores("Core.Data.TypeRef", "ToString")]
        public static string ToString(TypeRef self) =>
            TypeRef.__f_m_type(self) != null ? Core.Tools.Extensions.TypeExtensions.GetFriendlyName(TypeRef.__f_m_type(self)) : "null";

        [Restores("Core.Data.TypeRef", "Set")]
        public static void Set(TypeRef self, string a_assemblyName) {
            TypeRef.__f_m_typeRef(self) = a_assemblyName;
            self.Type = Resolve(TypeRef.__f_m_typeRef(self));
        }

        [Restores("Core.Data.TypeRef", "GetTypeRef")]
        public static string GetTypeRef(Type a_type) => a_type != null ? a_type.AssemblyQualifiedName : string.Empty;

        [Restores("Core.Data.TypeRef", "OnBeforeSerialize")]
        public static void OnBeforeSerialize(TypeRef self) { }

        [Restores("Core.Data.TypeRef", "OnAfterDeserialize")]
        public static void OnAfterDeserialize(TypeRef self) {
            var name = TypeRef.__f_m_typeRef(self);
            var type = !string.IsNullOrEmpty(name) ? Resolve(name) : null;
            // approx: native is set_Type(Type.GetType(m_typeRef)), which also rewrites m_typeRef and so blanks it
            // when the lookup fails. That never happens in the shipped game, but in the Editor a domain reload can
            // deserialize loaded assets before the lookup works; blanking the name then wiped every
            // GameDataSetup entry in memory and New Town failed in GameDataManager.OnWorldInitialised. Keep the
            // name so get_Type can resolve it later.
            if (type == null && !string.IsNullOrEmpty(name)) { TypeRef.__f_m_type(self) = null; return; }
            self.Type = type;
        }

        [Restores("Core.Data.TypeRef", "Contains")]
        public static bool Contains(Type a_type, TypeRef[] a_list, bool a_checkDerives) {
            for (int i = 0; i < a_list.Length; i++) {
                var type = a_list[i].Type;
                if (type == a_type) return true;
                if (a_checkDerives && Core.Tools.Extensions.TypeExtensions.InheritsFrom(a_type, a_list[i].Type)) return true;
            }
            return false;
        }

        // The native code calls Type.GetType from inside DWC.Core, so names without an assembly
        // part resolve against DWC.Core; this helper lives in another assembly and has to say so.
        // The DWC.Core part of a name is bound to the DWC.Core that is running instead of being looked up by
        // name. While a domain reload deserializes the assets already in memory, Type.GetType("X, DWC.Core, ...")
        // throws TypeLoadException for every type, which left m_type null in all those assets; most native
        // code reads m_type directly (inlined getter), so a Play that starts with a domain reload after an
        // earlier Play failed in IScheduleManagerInstance.CreateModules and the other direct readers.
        static Type Resolve(string name) {
            var core = typeof(TypeRef).Assembly;
            if (name.IndexOf(',') < 0) return Type.GetType(name) ?? core.GetType(name);
            string coreName = core.GetName().Name;
            return Type.GetType(name, an => {
                if (an.Name == coreName) return core;
                try { return System.Reflection.Assembly.Load(an); } catch (Exception) { return null; }
            }, null, false);
        }
    }
}
