using System;
using Core.Actors;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.Localization;
using Core.Managers;
using Core.Serialization;
using Core.Todo;
using Core.Todo.Elements;
using Core.Todo.Tasks;
using Core.Utils;
using UnityEngine;
using TodoInstance = Core.Todo.TodoList.Instance;
using WalletMode = Core.Todo.Elements.TodoElement_Wallet.EMode;
using WalletType = Core.Todo.Elements.TodoElement_Wallet.EType;
using EventTarget = Core.Todo.Elements.TodoElement_GameEvent.ETarget;

namespace GGT.Recovery.States {
    // Goal elements of the to-do lists, part 3: TodoElement_Wallet (earn / spend / own money or EGO) and
    // TodoElement_GameEvent (a named game event fired for the list owner).
    // ISIL TodoElement_Wallet*.txt, TodoElement_GameEvent*.txt. See RestoredTodoElemB for the pattern.
    public static class RestoredTodoElemBEvents {
        const string W = "Core.Todo.Elements.TodoElement_Wallet";
        const string WR = "Core.Todo.Elements.TodoElement_Wallet/Runtime";
        const string G = "Core.Todo.Elements.TodoElement_GameEvent";
        const string GR = "Core.Todo.Elements.TodoElement_GameEvent/Runtime";

        static GameEventManager Events => SingletonManager<GameEventManager>.Instance;

        // =====================================================================================
        // TodoElement_Wallet
        // =====================================================================================

        [Restores(W, ".ctor")]
        public static void Wallet_Ctor(TodoElement_Wallet self) { }

        [Restores(W, "CreateItems")]
        public static bool Wallet_CreateItems(TodoElement_Wallet self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            TodoElement_Wallet.Runtime task = new TodoElement_Wallet.Runtime(a_parentGroup, TodoElement_Wallet.__f_m_text(self), a_parent, self);
            task.Init(a_isLoad);
            RuntimeTodoTask_Group.__f_m_tasks(TodoInstance.__f_m_rootGroup(a_parent)).Add(task);   // inlined Instance.AddTaskToRoot
            return true;
        }

        [Restores(W, "get_ElementEditorDescription")]
        public static string Wallet_get_ElementEditorDescription(TodoElement_Wallet self) =>
            string.Format("{0} {1}", TodoElement_Wallet.__f_m_mode(self), TodoElement_Wallet.__f_m_target(self));

        [Restores(WR, "SerializeDynamicElements")]
        public static void Wallet_Runtime_SerializeDynamicElements(TodoElement_Wallet.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref TodoElement_Wallet.Runtime.__f_m_value(self), 0);
        }

        [Restores(WR, "get_BaseElement")]
        public static TodoElement_Wallet Wallet_Runtime_get_BaseElement(TodoElement_Wallet.Runtime self) =>
            (TodoElement_Wallet)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(WR, "get_IsComplete")]
        public static bool Wallet_Runtime_get_IsComplete(TodoElement_Wallet.Runtime self) {
            int value = TodoElement_Wallet.Runtime.__f_m_value(self);
            return value >= TodoElement_Wallet.__f_m_target(self.BaseElement);
        }

        [Restores(WR, ".ctor")]
        public static void Wallet_Runtime_Ctor(TodoElement_Wallet.Runtime self) { }

        [Restores(WR, ".ctor")]
        public static void Wallet_Runtime_Ctor(TodoElement_Wallet.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(WR, "InitInternal")]
        public static void Wallet_Runtime_InitInternal(TodoElement_Wallet.Runtime self) => self.SetDefaultValue();

        [Restores(WR, "ResumeInternal")]
        public static void Wallet_Runtime_ResumeInternal(TodoElement_Wallet.Runtime self, TodoInstance a_source) => self.SetDefaultValue();

        // Only the Total mode has a start value: the current amount of the currency.
        [Restores(WR, "SetDefaultValue")]
        public static void Wallet_Runtime_SetDefaultValue(TodoElement_Wallet.Runtime self) {
            if (TodoElement_Wallet.__f_m_mode(self.BaseElement) != WalletMode.Total) return;
            switch (TodoElement_Wallet.__f_m_type(self.BaseElement)) {
                case WalletType.Money:
                    if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Coins coins))
                        TodoElement_Wallet.Runtime.__f_m_value(self) = GameData_Currency.__f_m_amount(coins);
                    break;
                case WalletType.EGO:
                    if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_EGO ego))
                        TodoElement_Wallet.Runtime.__f_m_value(self) = GameData_Currency.__f_m_amount(ego);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(WR, "RegisterEventsInternal")]
        public static void Wallet_Runtime_RegisterEventsInternal(TodoElement_Wallet.Runtime self) {
            switch (TodoElement_Wallet.__f_m_type(self.BaseElement)) {
                case WalletType.Money: {
                    string name = TodoElement_Wallet.__f_m_mode(self.BaseElement) == WalletMode.Earn ? "WALLET_PURCHASE" : "WALLET_CHANGE";
                    Events.AddEventListener<GameEventCollection_Tally, GameEvent_Tally>(
                        name, new GameEventManager.EventGroup<GameEvent_Tally>.Delegate(self.OnEvent));
                    break;
                }
                case WalletType.EGO:
                    if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_EGO ego))
                        ego.OnChanged.AddListener(new Action<int, int>(self.HandleOnEGOChanged));
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(WR, "DeregisterEventsInternal")]
        public static void Wallet_Runtime_DeregisterEventsInternal(TodoElement_Wallet.Runtime self) {
            switch (TodoElement_Wallet.__f_m_type(self.BaseElement)) {
                case WalletType.Money: {
                    string name = TodoElement_Wallet.__f_m_mode(self.BaseElement) == WalletMode.Earn ? "WALLET_PURCHASE" : "WALLET_CHANGE";
                    Events.RemoveEventListener<GameEventCollection_Tally, GameEvent_Tally>(
                        name, new GameEventManager.EventGroup<GameEvent_Tally>.Delegate(self.OnEvent));
                    break;
                }
                case WalletType.EGO:
                    if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_EGO ego))
                        ego.OnChanged.RemoveListener(new Action<int, int>(self.HandleOnEGOChanged));   // inlined RemoveListener
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(WR, "GetText")]
        public static LocalizedString Wallet_Runtime_GetText(TodoElement_Wallet.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("0", LocalizationUtils.FormatNumber(TodoElement_Wallet.Runtime.__f_m_value(self)));
            self.Title.AddParameter("1", LocalizationUtils.FormatNumber(TodoElement_Wallet.__f_m_target(self.BaseElement)));
            return self.Title;
        }

        // Earn and Spend both add the size of a positive EGO change; Total mirrors the current amount.
        [Restores(WR, "HandleOnEGOChanged")]
        public static void Wallet_Runtime_HandleOnEGOChanged(TodoElement_Wallet.Runtime self, int a_value, int a_change) {
            switch (TodoElement_Wallet.__f_m_mode(self.BaseElement)) {
                case WalletMode.Earn:
                case WalletMode.Spend:
                    if (a_change <= 0) return;
                    TodoElement_Wallet.Runtime.__f_m_value(self) = TodoElement_Wallet.Runtime.__f_m_value(self) + Mathf.Abs(a_change);
                    break;
                case WalletMode.Total:
                    if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_EGO ego)) return;
                    TodoElement_Wallet.Runtime.__f_m_value(self) = GameData_Currency.__f_m_amount(ego);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            self.TriggerTaskUpdate();
        }

        // Money events of the list's agent. Earn adds positive tallies, Spend adds negative tallies as they are
        // (native adds the signed quantity), Total mirrors the current coin amount.
        [Restores(WR, "OnEvent")]
        public static void Wallet_Runtime_OnEvent(TodoElement_Wallet.Runtime self, UID a_eventId, GameEvent_Tally a_data) {
            if (a_data.AgentActor.Id != RuntimeTodoTask.__f_m_source(self).Agent) return;
            switch (TodoElement_Wallet.__f_m_mode(self.BaseElement)) {
                case WalletMode.Earn:
                    if (a_data.Quantity <= 0) return;
                    TodoElement_Wallet.Runtime.__f_m_value(self) += a_data.Quantity;
                    self.TriggerTaskUpdate();
                    break;
                case WalletMode.Spend:
                    if (a_data.Quantity >= 0) return;
                    TodoElement_Wallet.Runtime.__f_m_value(self) += a_data.Quantity;
                    self.TriggerTaskUpdate();
                    break;
                case WalletMode.Total:
                    if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Coins coins)) return;
                    TodoElement_Wallet.Runtime.__f_m_value(self) = GameData_Currency.__f_m_amount(coins);
                    self.TriggerTaskUpdate();
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // =====================================================================================
        // TodoElement_GameEvent
        // =====================================================================================

        [Restores(G, ".ctor")]
        public static void GameEvent_Ctor(TodoElement_GameEvent self) { }

        [Restores(G, "CreateItems")]
        public static bool GameEvent_CreateItems(TodoElement_GameEvent self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            TodoElement_GameEvent.Runtime task = new TodoElement_GameEvent.Runtime(a_parentGroup, TodoElement_GameEvent.__f_m_text(self), a_parent, self);
            task.Init(a_isLoad);
            RuntimeTodoTask_Group.__f_m_tasks(TodoInstance.__f_m_rootGroup(a_parent)).Add(task);   // inlined Instance.AddTaskToRoot
            return true;
        }

        [Restores(G, "get_ElementEditorDescription")]
        public static string GameEvent_get_ElementEditorDescription(TodoElement_GameEvent self) =>
            TodoElement_GameEvent.__f_m_event(self).DebugName;

        [Restores(GR, "SerializeDynamicElements")]
        public static void GameEvent_Runtime_SerializeDynamicElements(TodoElement_GameEvent.Runtime self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref TodoElement_GameEvent.Runtime.__f_m_isComplete(self), false);
        }

        [Restores(GR, "get_BaseElement")]
        public static TodoElement_GameEvent GameEvent_Runtime_get_BaseElement(TodoElement_GameEvent.Runtime self) =>
            (TodoElement_GameEvent)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(GR, ".ctor")]
        public static void GameEvent_Runtime_Ctor(TodoElement_GameEvent.Runtime self) { }

        [Restores(GR, ".ctor")]
        public static void GameEvent_Runtime_Ctor(TodoElement_GameEvent.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        // The event id is looked up in all four event collections; only the collection that owns it gets a listener.
        [Restores(GR, "RegisterEventsInternal")]
        public static void GameEvent_Runtime_RegisterEventsInternal(TodoElement_GameEvent.Runtime self) {
            TodoElement_GameEvent element = (TodoElement_GameEvent)RuntimeTodoTask.__f_m_sourceElement(self);   // inlined BaseElement
            Events.AddEventListener<GameEventCollection_Tally, GameEvent_Tally>(
                TodoElement_GameEvent.__f_m_event(element).ItemId, new GameEventManager.EventGroup<GameEvent_Tally>.Delegate(self.OnTallyEvent));
            Events.AddEventListener<GameEventCollection_Actor, GameEvent_Actor>(
                TodoElement_GameEvent.__f_m_event(element).ItemId, new GameEventManager.EventGroup<GameEvent_Actor>.Delegate(self.OnActorEvent));
            Events.AddEventListener<GameEventCollection_ActorAction, GameEvent_ActorAction>(
                TodoElement_GameEvent.__f_m_event(element).ItemId, new GameEventManager.EventGroup<GameEvent_ActorAction>.Delegate(self.OnActorActionEvent));
            Events.AddEventListener<GameEventCollection_SOAction, GameEvent_SOAction>(
                TodoElement_GameEvent.__f_m_event(element).ItemId, new GameEventManager.EventGroup<GameEvent_SOAction>.Delegate(self.OnSOActionEvent));
        }

        [Restores(GR, "DeregisterEventsInternal")]
        public static void GameEvent_Runtime_DeregisterEventsInternal(TodoElement_GameEvent.Runtime self) {
            TodoElement_GameEvent element = (TodoElement_GameEvent)RuntimeTodoTask.__f_m_sourceElement(self);   // inlined BaseElement
            Events.RemoveEventListener<GameEventCollection_Tally, GameEvent_Tally>(
                TodoElement_GameEvent.__f_m_event(element).ItemId, new GameEventManager.EventGroup<GameEvent_Tally>.Delegate(self.OnTallyEvent));
            Events.RemoveEventListener<GameEventCollection_Actor, GameEvent_Actor>(
                TodoElement_GameEvent.__f_m_event(element).ItemId, new GameEventManager.EventGroup<GameEvent_Actor>.Delegate(self.OnActorEvent));
            Events.RemoveEventListener<GameEventCollection_ActorAction, GameEvent_ActorAction>(
                TodoElement_GameEvent.__f_m_event(element).ItemId, new GameEventManager.EventGroup<GameEvent_ActorAction>.Delegate(self.OnActorActionEvent));
            Events.RemoveEventListener<GameEventCollection_SOAction, GameEvent_SOAction>(
                TodoElement_GameEvent.__f_m_event(element).ItemId, new GameEventManager.EventGroup<GameEvent_SOAction>.Delegate(self.OnSOActionEvent));
        }

        static void GameEvent_Complete(TodoElement_GameEvent.Runtime self) {
            TodoElement_GameEvent.Runtime.__f_m_isComplete(self) = true;
            self.TriggerTaskUpdate();
        }

        // Body of Runtime.IsValidId (native inlines it into the handlers).
        static bool GameEvent_IsValid(TodoElement_GameEvent.Runtime self, int a_eventTarget) {
            if (a_eventTarget == self.Owner) return true;
            return TodoElement_GameEvent.__f_m_checkIfChild(self.BaseElement) && Actor.IsChildOf(a_eventTarget, self.Owner);
        }

        [Restores(GR, "OnTallyEvent")]
        public static void GameEvent_Runtime_OnTallyEvent(TodoElement_GameEvent.Runtime self, UID a_event, GameEvent_Tally a_data) =>
            GameEvent_Complete(self);

        [Restores(GR, "OnSOActionEvent")]
        public static void GameEvent_Runtime_OnSOActionEvent(TodoElement_GameEvent.Runtime self, UID a_eventId, GameEvent_SOAction a_data) {
            switch (TodoElement_GameEvent.__f_m_actorEventTarget(self.BaseElement)) {
                case EventTarget.Default:
                case EventTarget.Target:
                    if (!GameEvent_IsValid(self, a_data.OwnerActor.Id)) return;
                    break;
                case EventTarget.Source:
                    if (!self.IsValidId(a_data.AgentActor.Id)) return;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            GameEvent_Complete(self);
        }

        [Restores(GR, "OnActorEvent")]
        public static void GameEvent_Runtime_OnActorEvent(TodoElement_GameEvent.Runtime self, UID a_event, GameEvent_Actor a_data) {
            if (a_data.SourceActor.Id == self.Owner) GameEvent_Complete(self);
        }

        // Default / Target look at the target actor first; the source actor is always the fallback.
        [Restores(GR, "OnActorActionEvent")]
        public static void GameEvent_Runtime_OnActorActionEvent(TodoElement_GameEvent.Runtime self, UID a_event, GameEvent_ActorAction a_data) {
            EventTarget target = TodoElement_GameEvent.__f_m_actorEventTarget(self.BaseElement);
            if ((target == EventTarget.Default || target == EventTarget.Target) && GameEvent_IsValid(self, a_data.TargetActor.Id)) {
                GameEvent_Complete(self);
                return;
            }
            if (GameEvent_IsValid(self, a_data.SourceActor.Id)) GameEvent_Complete(self);
        }

        [Restores(GR, "IsValidId")]
        public static bool GameEvent_Runtime_IsValidId(TodoElement_GameEvent.Runtime self, int a_eventTarget) =>
            GameEvent_IsValid(self, a_eventTarget);
    }
}
