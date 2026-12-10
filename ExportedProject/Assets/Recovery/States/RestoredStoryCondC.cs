using System;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Calendar;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.KeyItems;
using Core.Managers;
using Core.Story;
using Core.Story.Elements.Conditions;
using Core.Utils;
using Spawn = Core.Story.Elements.Conditions.StoryElement_Condition_WaitForSpawnable;
using Wait = Core.Story.Elements.Conditions.StoryElement_Condition_Wait;
using KeyCond = Core.KeyItems.StoryElement_Condition_HasKeyItem;
using Ach = Core.Story.Elements.Conditions.StoryElement_Condition_WaitForAchivement;
using Joined = Core.Story.Elements.Conditions.StoryElement_Condition_NPCHasJoinedTown;
using WStory = Core.Story.Elements.Conditions.StoryElement_Condition_WaitForStory;
using Wallet = Core.Story.Elements.Conditions.StoryElement_Condition_Wallet;
using SpawnCD = Core.Story.Elements.Conditions.StoryElement_ConditionBase<Core.Story.Elements.Conditions.StoryElement_Condition_WaitForSpawnable, Core.Story.Elements.Conditions.StoryElement_Condition_WaitForSpawnable.ElementData>.ConditionData;
using WaitCD = Core.Story.Elements.Conditions.StoryElement_ConditionBase<Core.Story.Elements.Conditions.StoryElement_Condition_Wait, Core.Story.Elements.Conditions.StoryElement_Condition_Wait.ElementData>.ConditionData;
using KeyCD = Core.Story.Elements.Conditions.StoryElement_ConditionBase<Core.KeyItems.StoryElement_Condition_HasKeyItem, Core.KeyItems.StoryElement_Condition_HasKeyItem.ElementData>.ConditionData;
using AchCD = Core.Story.Elements.Conditions.StoryElement_ConditionBase<Core.Story.Elements.Conditions.StoryElement_Condition_WaitForAchivement, Core.Story.Elements.Conditions.StoryElement_Condition_WaitForAchivement.ElementData>.ConditionData;
using JoinedCD = Core.Story.Elements.Conditions.StoryElement_ConditionBase<Core.Story.Elements.Conditions.StoryElement_Condition_NPCHasJoinedTown, Core.Story.Elements.Conditions.StoryElement_Condition_NPCHasJoinedTown.ElementData>.ConditionData;
using WStoryCD = Core.Story.Elements.Conditions.StoryElement_ConditionBase<Core.Story.Elements.Conditions.StoryElement_Condition_WaitForStory, Core.Story.Elements.Conditions.StoryElement_Condition_WaitForStory.ElementData>.ConditionData;
using WalletCD = Core.Story.Elements.Conditions.StoryElement_ConditionBase<Core.Story.Elements.Conditions.StoryElement_Condition_Wallet, Core.Story.Elements.Conditions.StoryElement_Condition_Wallet.ElementData>.ConditionData;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/StoryElement_Condition_{WaitForSpawnable,Wait,HasKeyItem,WaitForAchivement,
    // NPCHasJoinedTown,WaitForStory,Wallet}*.txt.
    // Story conditions built on StoryElement_ConditionBase`2: the base ExecuteInternal checks IsComplete, else Listen()s,
    // which calls StartListenInternal; the event handlers re-check IsComplete and complete the instance data.
    // ConditionData.Complete() is inlined natively everywhere as StoryManager.Instance.CompleteElement(data).
    public static class RestoredStoryCondC
    {
        const string NS = "Core.Story.Elements.Conditions.";

        // ---- WaitForSpawnable ----
        const string SPAWN = NS + "StoryElement_Condition_WaitForSpawnable";

        [Restores(SPAWN, "IsComplete")]
        public static bool Spawn_IsComplete(Spawn self, StoryExecutor a_executor, Spawn.ElementData a_data)
        {
            return false;
        }

        [Restores(SPAWN, ".ctor")]
        public static void Spawn_Ctor(Spawn self)
        {
            Spawn.__f_m_captureSpawnedActor(self) = true;
            Spawn.__f_m_actorOut(self) = new VariableActor.Ref();
        }

        [Restores(SPAWN + "/ElementData", "StartListenInternal")]
        public static void SpawnData_StartListenInternal(Spawn.ElementData self)
        {
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_SOAction, GameEvent_SOAction>(
                "SPAWN", new GameEventManager.EventGroup<GameEvent_SOAction>.Delegate(self.HandleOnSpawn));
        }

        [Restores(SPAWN + "/ElementData", "StopListenInternal")]
        public static void SpawnData_StopListenInternal(Spawn.ElementData self)
        {
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_SOAction, GameEvent_SOAction>(
                "SPAWN", new GameEventManager.EventGroup<GameEvent_SOAction>.Delegate(self.HandleOnSpawn));
        }

        [Restores(SPAWN + "/ElementData", "HandleOnSpawn")]
        public static void SpawnData_HandleOnSpawn(Spawn.ElementData self, UID a_eventID, GameEvent_SOAction a_data)
        {
            Spawn source = SpawnCD.__f_m_source(self);
            if (!Spawn.__f_m_anySpawnable(source) && a_data.Target != Spawn.__f_m_spawnable(SpawnCD.__f_m_source(self)))
                return;
            source = SpawnCD.__f_m_source(self);
            // VariableActor.Ref.CanWrite inlined natively
            if (Spawn.__f_m_captureSpawnedActor(source) && Spawn.__f_m_actorOut(source).CanWrite())
            {
                var blackboard = SpawnCD.__f_m_executor(self).Blackboard;
                int guid = VariableRef.__f_m_guid(Spawn.__f_m_actorOut(SpawnCD.__f_m_source(self)));
                blackboard.SetValue<int>(guid, a_data.AgentActor.Id);
            }
            SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(SPAWN + "/ElementData", ".ctor")]
        public static void SpawnData_Ctor(Spawn.ElementData self) { }

        // ---- Wait ----
        const string WAIT = NS + "StoryElement_Condition_Wait";

        [Restores(WAIT, "get_ElementEditorDescription")]
        public static string Wait_get_ElementEditorDescription(Wait self)
        {
            return string.Format("Wait for {0} In-Game Minutes", self.WaitTimeInMinutes);
        }

        [Restores(WAIT, "IsComplete")]
        public static bool Wait_IsComplete(Wait self, StoryExecutor a_executor, Wait.ElementData a_data)
        {
            if (a_data.ExpectedEndTime <= 0) return false;
            return SingletonManager<CalendarManager>.Instance.m_time.MinuteCount > a_data.ExpectedEndTime;
        }

        [Restores(WAIT, ".ctor")]
        public static void Wait_Ctor(Wait self) { }

        [Restores(WAIT + "/ElementData", "StartListenInternal")]
        public static void WaitData_StartListenInternal(Wait.ElementData self)
        {
            CalendarManager calendar = SingletonManager<CalendarManager>.Instance;
            self.ExpectedEndTime = calendar.m_time.MinuteCount + WaitCD.__f_m_source(self).WaitTimeInMinutes;
            SingletonManager<CalendarManager>.Instance.OnNewMinute.AddListener(new Action(self.EVENT_OnNewMinute));
        }

        [Restores(WAIT + "/ElementData", "StopListenInternal")]
        public static void WaitData_StopListenInternal(Wait.ElementData self)
        {
            SingletonManager<CalendarManager>.Instance.OnNewMinute.RemoveListener(new Action(self.EVENT_OnNewMinute));
        }

        [Restores(WAIT + "/ElementData", "EVENT_OnNewMinute")]
        public static void WaitData_EVENT_OnNewMinute(Wait.ElementData self)
        {
            if (WaitCD.__f_m_source(self).IsComplete(WaitCD.__f_m_executor(self), self))
                SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(WAIT + "/ElementData", ".ctor")]
        public static void WaitData_Ctor(Wait.ElementData self) { }

        // ---- HasKeyItem ----
        const string KEY = "Core.KeyItems.StoryElement_Condition_HasKeyItem";

        [Restores(KEY, "IsComplete")]
        public static bool Key_IsComplete(KeyCond self, StoryExecutor a_executor, KeyCond.ElementData a_data)
        {
            GameData_Inventory_KeyItem inventory = GameData_Inventory_KeyItem.Instance;
            foreach (KeyItem keyItem in KeyCond.__f_m_keyItems(self))
            {
                // GameData_Inventory`1.IsDiscovered(T) inlined natively
                if (!inventory.IsDiscovered(keyItem))
                    return false;
            }
            return true;
        }

        // Leaf outside this pass's areas (rule 4): the static getter the key-item condition reads.
        [Restores("Core.KeyItems.GameData_Inventory_KeyItem", "get_Instance")]
        public static GameData_Inventory_KeyItem KeyItemInventory_get_Instance()
        {
            return SingletonManager<GameDataManager>.Instance.GetData<GameData_Inventory_KeyItem>();
        }

        [Restores(KEY, ".ctor")]
        public static void Key_Ctor(KeyCond self) { }

        [Restores(KEY + "/ElementData", "StartListenInternal")]
        public static void KeyData_StartListenInternal(KeyCond.ElementData self)
        {
            GameData_Inventory_KeyItem.Instance.OnDiscovered.AddListener(new Action<KeyItem>(self.EVENT_OnDiscovered));
        }

        [Restores(KEY + "/ElementData", "StopListenInternal")]
        public static void KeyData_StopListenInternal(KeyCond.ElementData self)
        {
            GameData_Inventory_KeyItem.Instance.OnDiscovered.RemoveListener(new Action<KeyItem>(self.EVENT_OnDiscovered));
        }

        [Restores(KEY + "/ElementData", "EVENT_OnDiscovered")]
        public static void KeyData_EVENT_OnDiscovered(KeyCond.ElementData self, KeyItem a_obj)
        {
            if (KeyCD.__f_m_source(self).IsComplete(KeyCD.__f_m_executor(self), self))
                SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(KEY + "/ElementData", ".ctor")]
        public static void KeyData_Ctor(KeyCond.ElementData self) { }

        // ---- WaitForAchivement ----
        const string ACH = NS + "StoryElement_Condition_WaitForAchivement";

        [Restores(ACH, "GetCode")]
        public static AchievementStatUnlock.ECode Ach_GetCode(Ach self)
        {
            if (Enum.TryParse(self.StatRef, false, out AchievementStatUnlock.ECode code))
                return code;
            return default;
        }

        [Restores(ACH, "IsComplete")]
        public static bool Ach_IsComplete(Ach self, StoryExecutor a_executor, Ach.ElementData a_data)
        {
            // AchievementStats.GetCount(string, ScriptableObjectWithGUID) inlined natively
            AchievementStats stats = Singleton<AchievementStats>.Instance;
            return stats.GetCount(self.StatRef, self.TargetActorType) >= self.Count;
        }

        [Restores(ACH, ".ctor")]
        public static void Ach_Ctor(Ach self) { }

        [Restores(ACH + "/ElementData", "StartListenInternal")]
        public static void AchData_StartListenInternal(Ach.ElementData self)
        {
            AchievementStats stats = Singleton<AchievementStats>.Instance;
            AchievementStatUnlock.ECode code = AchCD.__f_m_source(self).GetCode();
            // AchievementStats.AddListener inlined natively
            stats.AddListener(code, new Action<AchievementStatUnlock.ECode>(self.EVENT_OnStatChanged));
        }

        [Restores(ACH + "/ElementData", "StopListenInternal")]
        public static void AchData_StopListenInternal(Ach.ElementData self)
        {
            AchievementStats stats = Singleton<AchievementStats>.Instance;
            AchievementStatUnlock.ECode code = AchCD.__f_m_source(self).GetCode();
            // AchievementStats.RemoveListener inlined natively
            stats.RemoveListener(code, new Action<AchievementStatUnlock.ECode>(self.EVENT_OnStatChanged));
        }

        [Restores(ACH + "/ElementData", "EVENT_OnStatChanged")]
        public static void AchData_EVENT_OnStatChanged(Ach.ElementData self, AchievementStatUnlock.ECode a_obj)
        {
            if (AchCD.__f_m_source(self).IsComplete(AchCD.__f_m_executor(self), self))
                SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(ACH + "/ElementData", ".ctor")]
        public static void AchData_Ctor(Ach.ElementData self) { }

        // ---- NPCHasJoinedTown ----
        const string JOINED = NS + "StoryElement_Condition_NPCHasJoinedTown";

        [Restores(JOINED, "IsComplete")]
        public static bool Joined_IsComplete(Joined self, StoryExecutor a_executor, Joined.ElementData a_data)
        {
            return !SpawnedActorComponent.Components.Has(a_executor.TargetActor);
        }

        [Restores(JOINED, ".ctor")]
        public static void Joined_Ctor(Joined self) { }

        [Restores(JOINED + "/ElementData", "StartListenInternal")]
        public static void JoinedData_StartListenInternal(Joined.ElementData self)
        {
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_Actor, GameEvent_Actor>(
                "NPC_JOINED_TOWN", new GameEventManager.EventGroup<GameEvent_Actor>.Delegate(self.OnEvent));
        }

        [Restores(JOINED + "/ElementData", "StopListenInternal")]
        public static void JoinedData_StopListenInternal(Joined.ElementData self)
        {
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_Actor, GameEvent_Actor>(
                "NPC_JOINED_TOWN", new GameEventManager.EventGroup<GameEvent_Actor>.Delegate(self.OnEvent));
        }

        [Restores(JOINED + "/ElementData", "OnEvent")]
        public static void JoinedData_OnEvent(Joined.ElementData self, UID a_eventId, GameEvent_Actor a_data)
        {
            if (a_data.SourceActor.Id != JoinedCD.__f_m_executor(self).TargetActor) return;
            SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(JOINED + "/ElementData", ".ctor")]
        public static void JoinedData_Ctor(Joined.ElementData self) { }

        // ---- WaitForStory ----
        const string WSTORY = NS + "StoryElement_Condition_WaitForStory";

        [Restores(WSTORY, "IsComplete")]
        public static bool WStory_IsComplete(WStory self, StoryExecutor a_executor, WStory.ElementData a_data)
        {
            int actor = a_executor.Blackboard.GetOrDefault<int>(Variable.__f_m_guid(WStory.__f_m_targetActor(self)), -1);
            if (actor >= 2 && NPCDefinitionModule.Component.Components.TryGet(actor, out NPCDefinitionModule.Component npc))
                return SingletonManager<StoryManager>.Instance.IsComplete(WStory.__f_m_story(self), npc.m_npcDef, actor);
            return SingletonManager<StoryManager>.Instance.IsComplete(WStory.__f_m_story(self), null, -1);
        }

        [Restores(WSTORY, ".ctor")]
        public static void WStory_Ctor(WStory self)
        {
            WStory.__f_m_targetActor(self) = new VariableActor();
        }

        [Restores(WSTORY + "/ElementData", "StartListenInternal")]
        public static void WStoryData_StartListenInternal(WStory.ElementData self)
        {
            SingletonManager<StoryManager>.Instance.OnStoryComplete.AddListener(new Action<StoryExecutor>(self.EVENT_OnStoryComplete));
        }

        [Restores(WSTORY + "/ElementData", "StopListenInternal")]
        public static void WStoryData_StopListenInternal(WStory.ElementData self)
        {
            SingletonManager<StoryManager>.Instance.OnStoryComplete.RemoveListener(new Action<StoryExecutor>(self.EVENT_OnStoryComplete));
        }

        [Restores(WSTORY + "/ElementData", "EVENT_OnStoryComplete")]
        public static void WStoryData_EVENT_OnStoryComplete(WStory.ElementData self, StoryExecutor a_executor)
        {
            if (WStoryCD.__f_m_source(self).IsComplete(WStoryCD.__f_m_executor(self), self))
                SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(WSTORY + "/ElementData", ".ctor")]
        public static void WStoryData_Ctor(WStory.ElementData self) { }

        // ---- Wallet ----
        const string WALLET = NS + "StoryElement_Condition_Wallet";

        [Restores(WALLET, "GetTotal")]
        public static int Wallet_GetTotal(Wallet self)
        {
            switch (Wallet.__f_m_type(self))
            {
                case Wallet.EType.Money:
                    if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Coins coins)) return 0;
                    return GameData_Currency.__f_m_amount(coins);
                case Wallet.EType.EGO:
                    if (!SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_EGO ego)) return 0;
                    return GameData_Currency.__f_m_amount(ego);
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(WALLET, "InitVariables")]
        public static void Wallet_InitVariables(Wallet self, StoryExecutor a_executor, Wallet.ElementData a_data)
        {
            var blackboard = a_executor.Blackboard;
            VariableInt.Ref previous = Wallet.__f_m_previousAmount(self);
            blackboard.SetValue<int>(previous, self.GetTotal());
            a_executor.Blackboard.SetValue<int>(Wallet.__f_m_cumulativeCount(self), 0);
        }

        [Restores(WALLET, "IsComplete")]
        public static bool Wallet_IsComplete(Wallet self, StoryExecutor a_executor, Wallet.ElementData a_data)
        {
            int cumulative = Wallet.__f_m_cumulativeCount(self).GetValue(a_executor.Blackboard);
            int total = self.GetTotal();
            int quantity = Wallet.__f_m_quantity(self).GetValue(a_executor.Blackboard);
            switch (Wallet.__f_m_mode(self))
            {
                case Wallet.EMode.Earn:
                case Wallet.EMode.Spend:
                    return cumulative >= quantity;
                case Wallet.EMode.Total:
                    return total >= Wallet.__f_m_quantity(self).GetValue(a_executor.Blackboard);
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(WALLET, ".ctor")]
        public static void Wallet_Ctor(Wallet self)
        {
            Wallet.__f_m_quantity(self) = new VariableInt.Ref();
            Wallet.__f_m_cumulativeCount(self) = new VariableInt.Ref();
            Wallet.__f_m_previousAmount(self) = new VariableInt.Ref();
        }

        [Restores(WALLET + "/ElementData", "StartListenInternal")]
        public static void WalletData_StartListenInternal(Wallet.ElementData self)
        {
            switch (Wallet.__f_m_type(WalletCD.__f_m_source(self)))
            {
                case Wallet.EType.Money:
                    SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_Tally, GameEvent_Tally>(
                        "WALLET_CHANGE", new GameEventManager.EventGroup<GameEvent_Tally>.Delegate(self.HandleOnWalletChanged));
                    return;
                case Wallet.EType.EGO:
                    if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_EGO ego))
                        ego.OnChanged.AddListener(new Action<int, int>(self.HandleOnEGOChanged));
                    return;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(WALLET + "/ElementData", "StopListenInternal")]
        public static void WalletData_StopListenInternal(Wallet.ElementData self)
        {
            switch (Wallet.__f_m_type(WalletCD.__f_m_source(self)))
            {
                case Wallet.EType.Money:
                    SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_Tally, GameEvent_Tally>(
                        "WALLET_CHANGE", new GameEventManager.EventGroup<GameEvent_Tally>.Delegate(self.HandleOnWalletChanged));
                    return;
                case Wallet.EType.EGO:
                    if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_EGO ego))
                        ego.OnChanged.RemoveListener(new Action<int, int>(self.HandleOnEGOChanged));
                    return;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(WALLET + "/ElementData", "HandleOnEGOChanged")]
        public static void WalletData_HandleOnEGOChanged(Wallet.ElementData self, int a_value, int a_change)
        {
            self.TryComplete();
        }

        [Restores(WALLET + "/ElementData", "HandleOnWalletChanged")]
        public static void WalletData_HandleOnWalletChanged(Wallet.ElementData self, UID a_eventId, GameEvent_Tally a_data)
        {
            if (a_data.AgentActor.Id == 1)
                self.TryComplete();
        }

        [Restores(WALLET + "/ElementData", "TryComplete")]
        public static void WalletData_TryComplete(Wallet.ElementData self)
        {
            Wallet source = WalletCD.__f_m_source(self);
            int previous = Wallet.__f_m_previousAmount(source).GetValue(WalletCD.__f_m_executor(self).Blackboard);
            int cumulative = Wallet.__f_m_cumulativeCount(WalletCD.__f_m_source(self)).GetValue(WalletCD.__f_m_executor(self).Blackboard);
            int change = WalletCD.__f_m_source(self).GetTotal() - previous;
            bool add;
            switch (Wallet.__f_m_mode(WalletCD.__f_m_source(self)))
            {
                case Wallet.EMode.Earn:
                    add = change > 0;
                    break;
                case Wallet.EMode.Spend:
                    add = change < 0;
                    break;
                case Wallet.EMode.Total:
                    add = false;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            if (add)
            {
                int amount = Math.Abs(change);
                var blackboard = WalletCD.__f_m_executor(self).Blackboard;
                int guid = VariableRef.__f_m_guid(Wallet.__f_m_cumulativeCount(WalletCD.__f_m_source(self)));
                blackboard.SetValue<int>(guid, amount + cumulative);
            }
            if (WalletCD.__f_m_source(self).IsComplete(WalletCD.__f_m_executor(self), self))
                SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(WALLET + "/ElementData", ".ctor")]
        public static void WalletData_Ctor(Wallet.ElementData self) { }

        // ---- WaitForStub (GUI_DrawStateInternal is a debug "Complete" button: not restored) ----
    }
}
