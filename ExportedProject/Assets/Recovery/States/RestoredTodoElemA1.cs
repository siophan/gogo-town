using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Types;
using Core.Actors.Modules;
using Core.Events;
using Core.GameData;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.Localization;
using Core.Managers;
using Core.Progression;
using Core.Recipes;
using Core.Serialization;
using Core.Todo;
using Core.Todo.Elements;
using Core.Todo.Tasks;
using Core.Utils;
using UnityEngine;
using TodoInstance = Core.Todo.TodoList.Instance;

namespace GGT.Recovery.States {
    // Goal elements of the to-do lists, part 1: TodoElement_ArchetypeSpawned, _Build, _ChangeEquippedRecipe and
    // _ClaimLeaderboardRewards with their nested Runtime tasks (ISIL TodoElement_<Name>.txt and
    // TodoElement_<Name>_NestedType_Runtime.txt).
    // Every element has the same shape: CreateItems makes one Runtime task, Init()s it and adds it to the root group of
    // the list instance; the Runtime listens to a game event, counts towards the element's target and reports through
    // RuntimeTodoTask.TriggerTaskUpdate. Runtime constructors redo the RuntimeTodoTask constructor work
    // (RestoredTodoTasks.BaseCtor4) because placeholder constructors chain to the parameterless base constructor;
    // the element constructors only chain to TodoElementBase..ctor, which the placeholder already does.
    public static class RestoredTodoElemA1 {
        const string E = "Core.Todo.Elements.TodoElement_";

        // Shared tail of every CreateItems of this area: Init the new task and add it to the root group of the list
        // (native adds to a_parent.m_rootGroup.m_tasks, not to a_parentGroup).
        internal static bool AddToRoot(TodoInstance a_parent, RuntimeTodoTask a_task, bool a_isLoad) {
            a_task.Init(a_isLoad);
            RuntimeTodoTask_Group.__f_m_tasks(TodoInstance.__f_m_rootGroup(a_parent)).Add(a_task);
            return true;
        }

        // =====================================================================================
        // TodoElement_ArchetypeSpawned: "N NPCs of one of these archetypes have spawned"
        // =====================================================================================

        const string AS = E + "ArchetypeSpawned";
        const string ASR = E + "ArchetypeSpawned/Runtime";

        [Restores(AS, ".ctor")]
        public static void ArchetypeSpawned_Ctor(TodoElement_ArchetypeSpawned self) { }   // only chains to TodoElementBase..ctor

        [Restores(AS, "CreateItems")]
        public static bool ArchetypeSpawned_CreateItems(TodoElement_ArchetypeSpawned self, TodoInstance a_parent,
            RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            var task = new TodoElement_ArchetypeSpawned.Runtime(a_parentGroup, TodoElement_ArchetypeSpawned.__f_m_text(self), a_parent, self);
            return AddToRoot(a_parent, task, a_isLoad);
        }

        // No archetype list = any archetype counts.
        [Restores(AS, "MeetsRequirements")]
        public static bool ArchetypeSpawned_MeetsRequirements(TodoElement_ArchetypeSpawned self, NPCArchetypeSO a_archetype) {
            NPCArchetypeSO[] archetypes = TodoElement_ArchetypeSpawned.__f_m_archetypes(self);
            if (archetypes == null || archetypes.Length == 0) return true;
            for (int i = 0; i < archetypes.Length; i++)
                if (archetypes[i] == a_archetype) return true;
            return false;
        }

        [Restores(ASR, ".ctor")]
        public static void ArchetypeSpawned_Runtime_Ctor(TodoElement_ArchetypeSpawned.Runtime self) { }

        [Restores(ASR, ".ctor")]
        public static void ArchetypeSpawned_Runtime_Ctor4(TodoElement_ArchetypeSpawned.Runtime self, RuntimeTodoTask_Group a_group,
            LocalizedString a_title, TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(ASR, "SerializeDynamicElements")]
        public static void ArchetypeSpawned_Runtime_SerializeDynamicElements(TodoElement_ArchetypeSpawned.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(83, ref TodoElement_ArchetypeSpawned.Runtime.__f_m_value(self), 0);
        }

        [Restores(ASR, "get_BaseElement")]
        public static TodoElement_ArchetypeSpawned ArchetypeSpawned_Runtime_get_BaseElement(TodoElement_ArchetypeSpawned.Runtime self) =>
            (TodoElement_ArchetypeSpawned)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(ASR, "get_IsComplete")]
        public static bool ArchetypeSpawned_Runtime_get_IsComplete(TodoElement_ArchetypeSpawned.Runtime self) =>
            TodoElement_ArchetypeSpawned.Runtime.__f_m_value(self) >= TodoElement_ArchetypeSpawned.__f_m_target(self.BaseElement);

        [Restores(ASR, "InitInternal")]
        public static void ArchetypeSpawned_Runtime_InitInternal(TodoElement_ArchetypeSpawned.Runtime self) {
            TodoElement_ArchetypeSpawned.Runtime.__f_m_value(self) = 0;
        }

        [Restores(ASR, "GetText")]
        public static LocalizedString ArchetypeSpawned_Runtime_GetText(TodoElement_ArchetypeSpawned.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("VALUE", LocalizationUtils.FormatNumber(TodoElement_ArchetypeSpawned.Runtime.__f_m_value(self)));
            self.Title.AddParameter("TARGET", LocalizationUtils.FormatNumber(TodoElement_ArchetypeSpawned.__f_m_target(self.BaseElement)));
            return self.Title;
        }

        [Restores(ASR, "RegisterEventsInternal")]
        public static void ArchetypeSpawned_Runtime_RegisterEventsInternal(TodoElement_ArchetypeSpawned.Runtime self) {
            GlobalEvents.OnArchetypeSpawned.AddListener(new Action<NPCArchetypeSO, int>(self.EVENT_OnArchetypeSpawned));
        }

        [Restores(ASR, "DeregisterEventsInternal")]
        public static void ArchetypeSpawned_Runtime_DeregisterEventsInternal(TodoElement_ArchetypeSpawned.Runtime self) {
            GlobalEvents.OnArchetypeSpawned.RemoveListener(new Action<NPCArchetypeSO, int>(self.EVENT_OnArchetypeSpawned));
        }

        [Restores(ASR, "EVENT_OnArchetypeSpawned")]
        public static void ArchetypeSpawned_Runtime_EVENT_OnArchetypeSpawned(TodoElement_ArchetypeSpawned.Runtime self,
            NPCArchetypeSO a_archetype, int a_sourceId) {
            if (!self.BaseElement.MeetsRequirements(a_archetype)) return;   // inlined
            TodoElement_ArchetypeSpawned.Runtime.__f_m_value(self)++;
            self.TriggerTaskUpdate();
        }

        // =====================================================================================
        // TodoElement_Build: "N props of a category / of specific types exist (or were built since the task started)"
        // =====================================================================================

        const string BU = E + "Build";
        const string BUR = E + "Build/Runtime";

        [Restores(BU, ".ctor")]
        public static void Build_Ctor(TodoElement_Build self) { }   // only chains to TodoElementBase..ctor

        [Restores(BU, "CreateItems")]
        public static bool Build_CreateItems(TodoElement_Build self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            var task = new TodoElement_Build.Runtime(a_parentGroup, TodoElement_Build.__f_m_text(self), a_parent, self);
            return AddToRoot(a_parent, task, a_isLoad);
        }

        [Restores(BUR, ".ctor")]
        public static void Build_Runtime_Ctor(TodoElement_Build.Runtime self) {
            TodoElement_Build.Runtime.__f_m_scratchList(self) = new List<Actor>();
        }

        [Restores(BUR, ".ctor")]
        public static void Build_Runtime_Ctor4(TodoElement_Build.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            TodoElement_Build.Runtime.__f_m_scratchList(self) = new List<Actor>();
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(BUR, "SerializeDynamicElements")]
        public static void Build_Runtime_SerializeDynamicElements(TodoElement_Build.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref TodoElement_Build.Runtime.__f_m_startingTally(self), 0);
            a_serializer.AddInt(14, ref TodoElement_Build.Runtime.__f_m_currentTally(self), 0);
        }

        [Restores(BUR, "get_BaseElement")]
        public static TodoElement_Build Build_Runtime_get_BaseElement(TodoElement_Build.Runtime self) =>
            (TodoElement_Build)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(BUR, "get_IsComplete")]
        public static bool Build_Runtime_get_IsComplete(TodoElement_Build.Runtime self) =>
            TodoElement_Build.Runtime.__f_m_currentTally(self) >= TodoElement_Build.__f_m_quantity(self.BaseElement);

        // "New constructions only" starts counting at 0; otherwise everything already built counts.
        [Restores(BUR, "InitInternal")]
        public static void Build_Runtime_InitInternal(TodoElement_Build.Runtime self) {
            TodoElement_Build.Runtime.__f_m_startingTally(self) = self.GetCount();
            if (TodoElement_Build.__f_m_newConstructionsOnly(self.BaseElement))
                TodoElement_Build.Runtime.__f_m_currentTally(self) = 0;
            else
                TodoElement_Build.Runtime.__f_m_currentTally(self) = TodoElement_Build.Runtime.__f_m_startingTally(self);
        }

        [Restores(BUR, "GetText")]
        public static LocalizedString Build_Runtime_GetText(TodoElement_Build.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("0", LocalizationUtils.FormatNumber(TodoElement_Build.Runtime.__f_m_currentTally(self)));
            self.Title.AddParameter("1", LocalizationUtils.FormatNumber(TodoElement_Build.__f_m_quantity(self.BaseElement)));
            if (TodoElement_Build.__f_m_type(self.BaseElement) == TodoElement_Build.EType.Specific
                && TodoElement_Build.__f_m_specificList(self.BaseElement).Length != 0) {
                self.Title.AddParameter("SPECIFIC", TodoElement_Build.__f_m_specificList(self.BaseElement)[0].m_displayName);
            }
            return self.Title;
        }

        [Restores(BUR, "RegisterEventsInternal")]
        public static void Build_Runtime_RegisterEventsInternal(TodoElement_Build.Runtime self) {
            SingletonManager<ActorManager>.Instance.OnActorCreated.AddListener(new Action<Actor>(self.OnActorCreated));
        }

        [Restores(BUR, "DeregisterEventsInternal")]
        public static void Build_Runtime_DeregisterEventsInternal(TodoElement_Build.Runtime self) {
            SingletonManager<ActorManager>.Instance.OnActorCreated.RemoveListener(new Action<Actor>(self.OnActorCreated));
        }

        [Restores(BUR, "OnActorCreated")]
        public static void Build_Runtime_OnActorCreated(TodoElement_Build.Runtime self, Actor a_obj) {
            if (!self.IsValid(a_obj)) return;
            TodoElement_Build.Runtime.__f_m_currentTally(self)++;
            self.TriggerTaskUpdate();
        }

        [Restores(BUR, "GetCount")]
        public static int Build_Runtime_GetCount(TodoElement_Build.Runtime self) {
            int count = 0;
            TodoElement_Build.Runtime.__f_m_scratchList(self).Clear();
            SingletonManager<ActorManager>.Instance.GetActorsOfType<PropActorType>(ref TodoElement_Build.Runtime.__f_m_scratchList(self));
            foreach (Actor actor in TodoElement_Build.Runtime.__f_m_scratchList(self))
                if (self.IsValid(actor)) count++;
            TodoElement_Build.Runtime.__f_m_scratchList(self).Clear();
            return count;
        }

        // Level-placed actors (valid static UID) can be left out; a construction site can count as the prop it will become.
        [Restores(BUR, "IsValid")]
        public static bool Build_Runtime_IsValid(TodoElement_Build.Runtime self, Actor a_actor) {
            if (TodoElement_Build.__f_m_ignoreStaticActors(self.BaseElement) && Actor.__f_m_staticUID(a_actor).IsValid()) return false;
            if (TodoElement_Build.__f_m_checkConstructionActors(self.BaseElement)
                && Actor.__f_m_actorType(a_actor) is ConstructionActorType
                && ConstructionActorType.Component.Components.TryGet(Actor.__f_m_id(a_actor), out ConstructionActorType.Component constructionC)) {
                return self.IsValid(constructionC.Target);
            }
            if (Actor.__f_m_actorType(a_actor) is PropActorType prop) return self.IsValid(prop);
            return false;
        }

        [Restores(BUR, "IsValid")]
        public static bool Build_Runtime_IsValidType(TodoElement_Build.Runtime self, PropActorType a_actorType) {
            switch (TodoElement_Build.__f_m_type(self.BaseElement)) {
                case TodoElement_Build.EType.Category:
                    return System.Linq.Enumerable.Contains(TodoElement_Build.__f_m_categoryList(self.BaseElement), a_actorType.m_inventoryCategory);
                case TodoElement_Build.EType.Specific:
                    return System.Linq.Enumerable.Contains(TodoElement_Build.__f_m_specificList(self.BaseElement), a_actorType);
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // =====================================================================================
        // TodoElement_ChangeEquippedRecipe: "the list owner has this recipe in one of its recipe slots"
        // =====================================================================================

        const string CR = E + "ChangeEquippedRecipe";
        const string CRR = E + "ChangeEquippedRecipe/Runtime";

        [Restores(CR, ".ctor")]
        public static void ChangeEquippedRecipe_Ctor(TodoElement_ChangeEquippedRecipe self) { }   // only chains to TodoElementBase..ctor

        [Restores(CR, "CreateItems")]
        public static bool ChangeEquippedRecipe_CreateItems(TodoElement_ChangeEquippedRecipe self, TodoInstance a_parent,
            RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            var task = new TodoElement_ChangeEquippedRecipe.Runtime(a_parentGroup, TodoElement_ChangeEquippedRecipe.__f_m_text(self), a_parent, self);
            return AddToRoot(a_parent, task, a_isLoad);
        }

        [Restores(CRR, ".ctor")]
        public static void ChangeEquippedRecipe_Runtime_Ctor(TodoElement_ChangeEquippedRecipe.Runtime self) { }

        [Restores(CRR, ".ctor")]
        public static void ChangeEquippedRecipe_Runtime_Ctor4(TodoElement_ChangeEquippedRecipe.Runtime self, RuntimeTodoTask_Group a_group,
            LocalizedString a_title, TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(CRR, "SerializeDynamicElements")]
        public static void ChangeEquippedRecipe_Runtime_SerializeDynamicElements(TodoElement_ChangeEquippedRecipe.Runtime self, Serializer a_serializer) { }

        [Restores(CRR, "get_BaseElement")]
        public static TodoElement_ChangeEquippedRecipe ChangeEquippedRecipe_Runtime_get_BaseElement(TodoElement_ChangeEquippedRecipe.Runtime self) =>
            (TodoElement_ChangeEquippedRecipe)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(CRR, "get_IsComplete")]
        public static bool ChangeEquippedRecipe_Runtime_get_IsComplete(TodoElement_ChangeEquippedRecipe.Runtime self) {
            if (!InventoryModuleBase<Recipe>.Components.TryGet(self.Owner, out InventoryModuleBase<Recipe>.Component inventoryC)) return false;
            Dictionary<int, Recipe> slots = inventoryC.ManagedSlots;
            if (slots == null) return false;
            foreach (Recipe recipe in slots.Values)
                if (recipe == TodoElement_ChangeEquippedRecipe.__f_m_recipe(self.BaseElement)) return true;
            return false;
        }

        [Restores(CRR, "GetText")]
        public static LocalizedString ChangeEquippedRecipe_Runtime_GetText(TodoElement_ChangeEquippedRecipe.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("SPECIFIC", TodoElement_ChangeEquippedRecipe.__f_m_recipe(self.BaseElement).m_displayName);
            return self.Title;
        }

        [Restores(CRR, "RegisterEventsInternal")]
        public static void ChangeEquippedRecipe_Runtime_RegisterEventsInternal(TodoElement_ChangeEquippedRecipe.Runtime self) {
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_SOAction, GameEvent_SOAction>(
                "EQUIP_RECIPE", new GameEventManager.EventGroup<GameEvent_SOAction>.Delegate(self.OnEquipRecipeEvent));
        }

        [Restores(CRR, "DeregisterEventsInternal")]
        public static void ChangeEquippedRecipe_Runtime_DeregisterEventsInternal(TodoElement_ChangeEquippedRecipe.Runtime self) {
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_SOAction, GameEvent_SOAction>(
                "EQUIP_RECIPE", new GameEventManager.EventGroup<GameEvent_SOAction>.Delegate(self.OnEquipRecipeEvent));
        }

        [Restores(CRR, "OnEquipRecipeEvent")]
        public static void ChangeEquippedRecipe_Runtime_OnEquipRecipeEvent(TodoElement_ChangeEquippedRecipe.Runtime self, UID a_eventId,
            GameEvent_SOAction a_data) {
            if (a_data.OwnerActor.Id == self.Owner) self.TriggerTaskUpdate();
        }

        // =====================================================================================
        // TodoElement_ClaimLeaderboardRewards (Runtime.GetText was restored in an earlier pass)
        // =====================================================================================

        const string CL = E + "ClaimLeaderboardRewards";
        const string CLR = E + "ClaimLeaderboardRewards/Runtime";

        [Restores(CL, ".ctor")]
        public static void ClaimLeaderboardRewards_Ctor(TodoElement_ClaimLeaderboardRewards self) { }   // only chains to TodoElementBase..ctor

        [Restores(CL, "CreateItems")]
        public static bool ClaimLeaderboardRewards_CreateItems(TodoElement_ClaimLeaderboardRewards self, TodoInstance a_parent,
            RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            var task = new TodoElement_ClaimLeaderboardRewards.Runtime(a_parentGroup,
                new LocalizedString("Data/TodoLists/TodoList_ClaimLeaderboardRewards/Text"), a_parent, self);
            return AddToRoot(a_parent, task, a_isLoad);
        }

        [Restores(CLR, ".ctor")]
        public static void ClaimLeaderboardRewards_Runtime_Ctor(TodoElement_ClaimLeaderboardRewards.Runtime self) { }

        [Restores(CLR, ".ctor")]
        public static void ClaimLeaderboardRewards_Runtime_Ctor4(TodoElement_ClaimLeaderboardRewards.Runtime self, RuntimeTodoTask_Group a_group,
            LocalizedString a_title, TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(CLR, "SerializeDynamicElements")]
        public static void ClaimLeaderboardRewards_Runtime_SerializeDynamicElements(TodoElement_ClaimLeaderboardRewards.Runtime self, Serializer a_serializer) { }

        [Restores(CLR, "get_BaseElement")]
        public static TodoElement_ClaimLeaderboardRewards ClaimLeaderboardRewards_Runtime_get_BaseElement(TodoElement_ClaimLeaderboardRewards.Runtime self) =>
            (TodoElement_ClaimLeaderboardRewards)RuntimeTodoTask.__f_m_sourceElement(self);

        // Done as soon as the leaderboard has left the "challenge list complete" (rewards waiting) state.
        [Restores(CLR, "get_IsComplete")]
        public static bool ClaimLeaderboardRewards_Runtime_get_IsComplete(TodoElement_ClaimLeaderboardRewards.Runtime self) {
            if (SingletonManager<GameDataManager>.Instance.m_leaderboard is LeaderboardSO.Instance leaderboard)
                return LeaderboardSO.Instance.__f_m_currentChallengeState(leaderboard) != LeaderboardSO.Instance.EChallengeState.ChallengeListComplete;
            return false;
        }

        [Restores(CLR, "RegisterEventsInternal")]
        public static void ClaimLeaderboardRewards_Runtime_RegisterEventsInternal(TodoElement_ClaimLeaderboardRewards.Runtime self) {
            if (SingletonManager<GameDataManager>.Instance.m_leaderboard is LeaderboardSO.Instance leaderboard)
                leaderboard.OnChallengeStateChanged.AddListener(
                    new Action<LeaderboardSO.Instance.EChallengeState>(self.EVENT_OnChallengeStateChange));
        }

        [Restores(CLR, "DeregisterEventsInternal")]
        public static void ClaimLeaderboardRewards_Runtime_DeregisterEventsInternal(TodoElement_ClaimLeaderboardRewards.Runtime self) {
            if (SingletonManager<GameDataManager>.Instance.m_leaderboard is LeaderboardSO.Instance leaderboard)
                leaderboard.OnChallengeStateChanged.RemoveListener(
                    new Action<LeaderboardSO.Instance.EChallengeState>(self.EVENT_OnChallengeStateChange));
        }

        [Restores(CLR, "EVENT_OnChallengeStateChange")]
        public static void ClaimLeaderboardRewards_Runtime_EVENT_OnChallengeStateChange(TodoElement_ClaimLeaderboardRewards.Runtime self,
            LeaderboardSO.Instance.EChallengeState a_obj) {
            self.TriggerTaskUpdate();
        }
    }
}
