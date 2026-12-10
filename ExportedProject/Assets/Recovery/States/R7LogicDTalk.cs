using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Commands;
using Core.GameData.Data;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Trader;
using Core.UI.Menus.NPCRequests;
using Core.UI.Menus.SeedBank;
using Core.UI.PlayerModules;
using Core.Zones;
using UnityEngine;
using T_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using T_State = Core.GameLogic.Logic.Elements.LogicElement_Talk.StateData;
using T_EState = Core.GameLogic.Logic.Elements.LogicElement_Talk.StateData.EState;
using T_DialogueC = Core.Actors.Modules.DialogueModule.Component;

namespace GGT.Recovery.States {
    // Core.GameLogic.Logic.Elements.LogicElement_Talk (ISIL LogicElement_Talk.txt): a player talks to an NPC. The element
    // turns the NPC towards the player, plays its pending dialogue (UIMenu_Dialogue), then offers its requests
    // (UIMenu_NPCRequests: join request of a townie, zone unlock), waiting while either menu is open.
    //
    // approx (whole file): where native reads a component collection through a module-level static getter
    // (DialogueModule.Components, NPCDefinitionModule.Components, ...) the component's own static `Components` field
    // is used: the getters return that same object. The bodies read are the LogicComponent instantiations
    // (Owner +44, Agent +48).
    public static class R7LogicDTalk {
        const string TALK = "Core.GameLogic.Logic.Elements.LogicElement_Talk";
        const string TALKSD = TALK + "/StateData";

        [Restores(TALK, ".ctor")]
        public static void Ctor(LogicElement_Talk self) { }

        // Only an element that is executing waits for a running cinematic of the agent.
        [Restores(TALK, "CanTerminateInternal")]
        public static bool CanTerminateInternal<T>(LogicElement_Talk self, T a_owner, T_ExecState a_state) where T : ILogicOwner {
            if (a_state != T_ExecState.Executing) return true;
            return SingletonManager<CinematicManager>.Instance.CinematicState.IsInCinematic(a_owner.Agent);
        }

        // approx: the bool(T) call after the menu check goes through a nested method rgctx; read as base.TrySetup
        // (LogicElementBase.TrySetup = CanExecute).
        [Restores(TALK, "TrySetup")]
        public static bool TrySetup<T>(LogicElement_Talk self, T a_owner) where T : ILogicOwner {
            if (IUIStack.IsActive(typeof(UIMenu_Dialogue), a_owner.Agent, a_owner.Owner, false)) return false;
            return self.CanExecute(a_owner);
        }

        [Restores(TALK, "ExecuteOnTerminate")]
        public static void ExecuteOnTerminate<T>(LogicElement_Talk self, T a_owner, T_ExecState a_state) where T : ILogicOwner {
            if (a_state != T_ExecState.Executing) return;
            DialogueSystem.Instance.EndDialogue(a_owner.Agent, a_owner.Owner, false);
            IUIStack.Close(typeof(UIMenu_Dialogue), a_owner.Agent);
            IUIStack.Close(typeof(UIMenu_NPCRequests), a_owner.Agent);
        }

        [Restores(TALK, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_Talk self, T a_owner) where T : ILogicOwner {
            if (!DialogueSystem.Instance.IsOkToChat(a_owner.Agent)) return false;
            return self.CanExecuteDialogue(a_owner) || self.CanExecuteRequests(a_owner);
        }

        // Native order kept: menu already open, ready-and-available, then available.
        [Restores(TALK, "CanExecuteDialogue")]
        public static bool CanExecuteDialogue<T>(LogicElement_Talk self, T a_owner) where T : ILogicOwner {
            if (!T_DialogueC.Components.TryGet(a_owner.Owner, out T_DialogueC dialogue)) return false;
            if (IUIStack.IsActive(typeof(UIMenu_Dialogue), a_owner.Agent, true)) return true;
            if (dialogue.ReadyToTalk && dialogue.IsDialogueAvailable) return true;
            return dialogue.IsDialogueAvailable;
        }

        // Traders have no requests. A spawned NPC offers its join request (if it has one); any other owner offers
        // the zone it unlocks.
        [Restores(TALK, "CanExecuteRequests")]
        public static bool CanExecuteRequests<T>(LogicElement_Talk self, T a_owner) where T : ILogicOwner {
            if (TraderModule.Component.Components.Has(a_owner.Owner)) return false;
            if (!SpawnedActorComponent.Components.Has(a_owner.Owner)) {
                if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData<ZoneBlockerCache>(out ZoneBlockerCache cache)) return false;
                return cache.IsZoneUnlocker(a_owner.Owner, out int _);
            }
            if (!NPCDefinitionModule.Component.Components.TryGet(a_owner.Owner, out NPCDefinitionModule.Component definition)) return false;
            NPCDefSO npcDef = definition.m_npcDef;
            if (npcDef == null) return false;
            return npcDef.m_joinRequest != null;
        }

        // inlined in native as !IUIStack.IsPauseMenuOpen
        [Restores(TALK, "IsUIReady")]
        public static bool IsUIReady<T>(LogicElement_Talk self, T a_owner) where T : ILogicOwner => !IUIStack.IsPauseMenuOpen(a_owner.Agent);

        [Restores(TALK, "IsWaitingForDialogue")]
        public static bool IsWaitingForDialogue<T>(LogicElement_Talk self, T a_owner) where T : ILogicOwner {
            if (!IUIStack.IsActive(typeof(UIMenu_Dialogue), a_owner.Agent, true)) return false;
            if (!T_DialogueC.Components.TryGet(a_owner.Owner, out T_DialogueC dialogue)) return false;
            return dialogue.OwnerId > 0;
        }

        [Restores(TALK, "IsWaitingForRequest")]
        public static bool IsWaitingForRequest<T>(LogicElement_Talk self, T a_owner) where T : ILogicOwner =>
            IUIStack.IsActive(typeof(UIMenu_NPCRequests), a_owner.Agent, true);

        // Init -> DialogueCheck -> (DialogueWait) -> RequestCheck -> (RequestWait) -> Complete. Opening the pause menu
        // ends a running dialogue and fails the element.
        // approx: the bool(T) call in the Init state is an rgctx-resolved virtual call; read as this element's
        // CanExecute<T> (same convention as RestoredHaulElements.cs).
        [Restores(TALK, "Execute")]
        public static bool Execute<T>(LogicElement_Talk self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = true;
            ref T_State state = ref self.GetStateDataRef(a_owner);
            if (!self.IsUIReady(a_owner)) {
                if (T_DialogueC.Components.TryGet(a_owner.Owner, out T_DialogueC dialogue) && dialogue.OwnerId > 0) {
                    DialogueSystem.Instance.EndDialogue(a_owner.Agent, a_owner.Owner, false);
                }
                a_success = false;
                return true;
            }
            switch (state.State) {
                case T_EState.Init:
                    if (!self.CanExecute(a_owner)) {
                        a_success = false;
                        return true;
                    }
                    self.TryLook(a_owner);
                    state.State = T_EState.DialogueCheck;
                    goto case T_EState.DialogueCheck;
                case T_EState.DialogueCheck:
                    if (self.TryDisplayDialogue(a_owner)) {
                        state.State = T_EState.DialogueWait;
                        return false;
                    }
                    state.State = T_EState.RequestCheck;
                    goto case T_EState.RequestCheck;
                case T_EState.DialogueWait:
                    if (self.IsWaitingForDialogue(a_owner)) return false;
                    state.State = T_EState.RequestCheck;
                    goto case T_EState.RequestCheck;
                case T_EState.RequestCheck:
                    if (self.CanExecuteRequests(a_owner) && self.TryDisplayRequests(a_owner)) {
                        state.State = T_EState.RequestWait;
                        return false;
                    }
                    state.State = T_EState.Complete;
                    return true;
                case T_EState.RequestWait:
                    if (self.IsWaitingForRequest(a_owner)) return false;
                    state.State = T_EState.Complete;
                    return true;
                default:
                    return state.State == T_EState.Complete;
            }
        }

        // The NPC (owner) turns to look at the agent's position (inlined Vector3 == and MoveableModule SetLookAt).
        [Restores(TALK, "TryLook")]
        public static void TryLook<T>(LogicElement_Talk self, T a_owner) where T : ILogicOwner {
            PositionModule.Component agentPos = PositionModule.Component.Components.Get(a_owner.Agent);
            if (!MoveableModule.Component.Components.TryGet(a_owner.Owner, out MoveableModule.Component move)) return;
            Vector3 target = agentPos.GridWorldPosition;
            if (MoveableModule.Component.__f_m_lookAtInput(ref move) == target) return;
            move.SetLookAt(target);
            MoveableModule.Component.Components.Commit(move, true);
        }

        // A townie's definition is discovered (silently) when its requests are shown.
        [Restores(TALK, "TryDisplayRequests")]
        public static bool TryDisplayRequests<T>(LogicElement_Talk self, T a_owner) where T : ILogicOwner {
            if (!self.CanExecuteRequests(a_owner)) return false;
            if (NPCDefinitionModule.Component.Components.TryGet(a_owner.Owner, out NPCDefinitionModule.Component definition)) {
                NPCDefSO npcDef = definition.m_npcDef;
                if (npcDef != null && npcDef.m_npcType == NPCDefSO.ENPCType.Townie) {
                    GameData_Inventory_GenericCollection.Instance.Discover(a_owner.Agent, npcDef, true);
                }
            }
            IUIStack.OpenAndBind(typeof(UIMenu_NPCRequests), a_owner.Agent, a_owner.Owner);
            return true;
        }

        [Restores(TALK, "TryDisplayDialogue")]
        public static bool TryDisplayDialogue<T>(LogicElement_Talk self, T a_owner) where T : ILogicOwner {
            if (!self.CanExecuteDialogue(a_owner)) return false;
            // inlined DialogueSystem.BeginDialogue (null check of the instance, then the command)
            if (DialogueSystem.Instance == null) throw new NullReferenceException();
            CMD_Dialogue_Begin.Run(a_owner.Agent, a_owner.Owner);
            IUIStack.OpenAndBind(typeof(UIMenu_Dialogue), a_owner.Agent, a_owner.Owner);
            return true;
        }

        // ---------------------------------------------------------------- StateData (State is not saved)

        [Restores(TALKSD, "Serialize")]
        public static void State_Serialize(ref T_State self, Serializer a_serializer) { }

        [Restores(TALKSD, "SerializeChild")]
        public static void State_SerializeChild(ref T_State self, Serializer a_serializer) { }
    }
}
