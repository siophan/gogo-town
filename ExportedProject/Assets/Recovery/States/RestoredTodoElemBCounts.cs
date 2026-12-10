using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.GameData;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.Localization;
using Core.Managers;
using Core.NPC;
using Core.Progression;
using Core.Serialization;
using Core.TechTree;
using Core.Todo;
using Core.Todo.Elements;
using Core.Todo.Tasks;
using Core.Utils;
using TodoInstance = Core.Todo.TodoList.Instance;

namespace GGT.Recovery.States {
    // Goal elements of the to-do lists, part 2: elements that read their progress from town state
    // (InviteNPCToTown, ThumbsUp, TownieCount, UnlockPackage, WorkerCount, WorkerPermissions, LeaderboardRank).
    // ISIL TodoElement_<Name>.txt and TodoElement_<Name>_NestedType_Runtime.txt. See RestoredTodoElemB for the pattern.
    public static class RestoredTodoElemBCounts {
        const string E = "Core.Todo.Elements.TodoElement_";

        // Shared tail of CreateItems: Init, then the inlined TodoList.Instance.AddTaskToRoot.
        static bool Common_InitAndAddToRoot(RuntimeTodoTask a_task, TodoInstance a_parent, bool a_isLoad) {
            a_task.Init(a_isLoad);
            RuntimeTodoTask_Group.__f_m_tasks(TodoInstance.__f_m_rootGroup(a_parent)).Add(a_task);
            return true;
        }

        static GameEventManager Events => SingletonManager<GameEventManager>.Instance;

        // =====================================================================================
        // TodoElement_InviteNPCToTown: done once the list owner (the invited NPC) is no longer a spawned visitor.
        // =====================================================================================

        [Restores(E + "InviteNPCToTown", ".ctor")]
        public static void InviteNPC_Ctor(TodoElement_InviteNPCToTown self) { }

        [Restores(E + "InviteNPCToTown", "CreateItems")]
        public static bool InviteNPC_CreateItems(TodoElement_InviteNPCToTown self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            TodoElement_InviteNPCToTown.Runtime task = new TodoElement_InviteNPCToTown.Runtime(a_parentGroup, TodoElement_InviteNPCToTown.__f_m_text(self), a_parent, self);
            return Common_InitAndAddToRoot(task, a_parent, a_isLoad);
        }

        [Restores(E + "InviteNPCToTown/Runtime", "SerializeDynamicElements")]
        public static void InviteNPC_Runtime_SerializeDynamicElements(TodoElement_InviteNPCToTown.Runtime self, Serializer a_serializer) { }

        [Restores(E + "InviteNPCToTown/Runtime", "get_IsComplete")]
        public static bool InviteNPC_Runtime_get_IsComplete(TodoElement_InviteNPCToTown.Runtime self) =>
            !SpawnedActorComponent.Components.Has(self.Owner);

        [Restores(E + "InviteNPCToTown/Runtime", ".ctor")]
        public static void InviteNPC_Runtime_Ctor(TodoElement_InviteNPCToTown.Runtime self) { }

        [Restores(E + "InviteNPCToTown/Runtime", ".ctor")]
        public static void InviteNPC_Runtime_Ctor(TodoElement_InviteNPCToTown.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(E + "InviteNPCToTown/Runtime", "RegisterEventsInternal")]
        public static void InviteNPC_Runtime_RegisterEventsInternal(TodoElement_InviteNPCToTown.Runtime self) {
            Events.AddEventListener<GameEventCollection_Actor, GameEvent_Actor>(
                "NPC_JOINED_TOWN", new GameEventManager.EventGroup<GameEvent_Actor>.Delegate(self.OnEvent));
        }

        [Restores(E + "InviteNPCToTown/Runtime", "DeregisterEventsInternal")]
        public static void InviteNPC_Runtime_DeregisterEventsInternal(TodoElement_InviteNPCToTown.Runtime self) {
            Events.RemoveEventListener<GameEventCollection_Actor, GameEvent_Actor>(
                "NPC_JOINED_TOWN", new GameEventManager.EventGroup<GameEvent_Actor>.Delegate(self.OnEvent));
        }

        [Restores(E + "InviteNPCToTown/Runtime", "OnEvent")]
        public static void InviteNPC_Runtime_OnEvent(TodoElement_InviteNPCToTown.Runtime self, UID a_eventId, GameEvent_Actor a_data) {
            if (a_data.SourceActor.Id == self.Owner) self.TriggerTaskUpdate();
        }

        // =====================================================================================
        // TodoElement_ThumbsUp: leaderboard score gained since the task started.
        // =====================================================================================

        [Restores(E + "ThumbsUp", ".ctor")]
        public static void ThumbsUp_Ctor(TodoElement_ThumbsUp self) { }

        [Restores(E + "ThumbsUp", "CreateItems")]
        public static bool ThumbsUp_CreateItems(TodoElement_ThumbsUp self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            TodoElement_ThumbsUp.Runtime task = new TodoElement_ThumbsUp.Runtime(a_parentGroup, TodoElement_ThumbsUp.__f_m_text(self), a_parent, self);
            return Common_InitAndAddToRoot(task, a_parent, a_isLoad);
        }

        [Restores(E + "ThumbsUp/Runtime", "SerializeDynamicElements")]
        public static void ThumbsUp_Runtime_SerializeDynamicElements(TodoElement_ThumbsUp.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref TodoElement_ThumbsUp.Runtime.__f_m_value(self), 0);
        }

        [Restores(E + "ThumbsUp/Runtime", "get_BaseElement")]
        public static TodoElement_ThumbsUp ThumbsUp_Runtime_get_BaseElement(TodoElement_ThumbsUp.Runtime self) =>
            (TodoElement_ThumbsUp)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(E + "ThumbsUp/Runtime", "get_IsComplete")]
        public static bool ThumbsUp_Runtime_get_IsComplete(TodoElement_ThumbsUp.Runtime self) {
            int score = SingletonManager<GameDataManager>.Instance.m_leaderboard.GlobalScore;
            int start = TodoElement_ThumbsUp.Runtime.__f_m_value(self);
            return score - start >= TodoElement_ThumbsUp.__f_m_target(self.BaseElement);
        }

        [Restores(E + "ThumbsUp/Runtime", ".ctor")]
        public static void ThumbsUp_Runtime_Ctor(TodoElement_ThumbsUp.Runtime self) { }

        [Restores(E + "ThumbsUp/Runtime", ".ctor")]
        public static void ThumbsUp_Runtime_Ctor(TodoElement_ThumbsUp.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(E + "ThumbsUp/Runtime", "InitInternal")]
        public static void ThumbsUp_Runtime_InitInternal(TodoElement_ThumbsUp.Runtime self) {
            TodoElement_ThumbsUp.Runtime.__f_m_value(self) = SingletonManager<GameDataManager>.Instance.m_leaderboard.GlobalScore;
        }

        [Restores(E + "ThumbsUp/Runtime", "GetText")]
        public static LocalizedString ThumbsUp_Runtime_GetText(TodoElement_ThumbsUp.Runtime self) {
            self.Title.ClearParameters();
            int score = SingletonManager<GameDataManager>.Instance.m_leaderboard.GlobalScore;
            self.Title.AddParameter("0", LocalizationUtils.FormatNumber(score - TodoElement_ThumbsUp.Runtime.__f_m_value(self)));
            self.Title.AddParameter("1", LocalizationUtils.FormatNumber(TodoElement_ThumbsUp.__f_m_target(self.BaseElement)));
            return self.Title;
        }

        [Restores(E + "ThumbsUp/Runtime", "RegisterEventsInternal")]
        public static void ThumbsUp_Runtime_RegisterEventsInternal(TodoElement_ThumbsUp.Runtime self) {
            GameEventManager events = Events;
            string name = GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_RANK_CHANGED.ToString();
            events.AddEventListener<GameEventCollection_Trigger, GameEvent_Trigger>(
                name, new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.EVENT_OnRankChanged));
        }

        [Restores(E + "ThumbsUp/Runtime", "DeregisterEventsInternal")]
        public static void ThumbsUp_Runtime_DeregisterEventsInternal(TodoElement_ThumbsUp.Runtime self) {
            GameEventManager events = Events;
            string name = GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_RANK_CHANGED.ToString();
            events.RemoveEventListener<GameEventCollection_Trigger, GameEvent_Trigger>(
                name, new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.EVENT_OnRankChanged));
        }

        [Restores(E + "ThumbsUp/Runtime", "EVENT_OnRankChanged")]
        public static void ThumbsUp_Runtime_EVENT_OnRankChanged(TodoElement_ThumbsUp.Runtime self, UID a_eventid, GameEvent_Trigger a_data) =>
            self.TriggerTaskUpdate();

        // =====================================================================================
        // TodoElement_TownieCount: number of townies (optionally only housed / employed ones).
        // =====================================================================================

        [Restores(E + "TownieCount", ".ctor")]
        public static void TownieCount_Ctor(TodoElement_TownieCount self) { }

        [Restores(E + "TownieCount", "CreateItems")]
        public static bool TownieCount_CreateItems(TodoElement_TownieCount self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            TodoElement_TownieCount.Runtime task = new TodoElement_TownieCount.Runtime(a_parentGroup, TodoElement_TownieCount.__f_m_text(self), a_parent, self);
            return Common_InitAndAddToRoot(task, a_parent, a_isLoad);
        }

        // Re-reads the townie count into m_value; returns the previous value.
        static int TownieCount_Recount(TodoElement_TownieCount.Runtime self) {
            int previous = TodoElement_TownieCount.Runtime.__f_m_value(self);
            bool requireHouse = TodoElement_TownieCount.__f_m_requireHouse(self.BaseElement);
            bool requireJob = TodoElement_TownieCount.__f_m_requireJob(self.BaseElement);
            TodoElement_TownieCount.Runtime.__f_m_value(self) = NPCUtils.GetCurrentTownieCount(requireHouse, requireJob);
            return previous;
        }

        [Restores(E + "TownieCount/Runtime", "SerializeDynamicElements")]
        public static void TownieCount_Runtime_SerializeDynamicElements(TodoElement_TownieCount.Runtime self, Serializer a_serializer) {
            a_serializer.AddInt(83, ref TodoElement_TownieCount.Runtime.__f_m_value(self), 0);
        }

        [Restores(E + "TownieCount/Runtime", "get_IsComplete")]
        public static bool TownieCount_Runtime_get_IsComplete(TodoElement_TownieCount.Runtime self) {
            int value = TodoElement_TownieCount.Runtime.__f_m_value(self);
            return value >= TodoElement_TownieCount.__f_m_target(self.BaseElement);
        }

        [Restores(E + "TownieCount/Runtime", "get_BaseElement")]
        public static TodoElement_TownieCount TownieCount_Runtime_get_BaseElement(TodoElement_TownieCount.Runtime self) =>
            (TodoElement_TownieCount)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(E + "TownieCount/Runtime", ".ctor")]
        public static void TownieCount_Runtime_Ctor(TodoElement_TownieCount.Runtime self) { }

        [Restores(E + "TownieCount/Runtime", ".ctor")]
        public static void TownieCount_Runtime_Ctor(TodoElement_TownieCount.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(E + "TownieCount/Runtime", "InitInternal")]
        public static void TownieCount_Runtime_InitInternal(TodoElement_TownieCount.Runtime self) => TownieCount_Recount(self);

        [Restores(E + "TownieCount/Runtime", "ResumeInternal")]
        public static void TownieCount_Runtime_ResumeInternal(TodoElement_TownieCount.Runtime self, TodoInstance a_source) => TownieCount_Recount(self);

        [Restores(E + "TownieCount/Runtime", "GetText")]
        public static LocalizedString TownieCount_Runtime_GetText(TodoElement_TownieCount.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("VALUE", LocalizationUtils.FormatNumber(TodoElement_TownieCount.Runtime.__f_m_value(self)));
            self.Title.AddParameter("TARGET", LocalizationUtils.FormatNumber(TodoElement_TownieCount.__f_m_target(self.BaseElement)));
            return self.Title;
        }

        [Restores(E + "TownieCount/Runtime", "RegisterEventsInternal")]
        public static void TownieCount_Runtime_RegisterEventsInternal(TodoElement_TownieCount.Runtime self) {
            Events.AddEventListener<GameEventCollection_Actor, GameEvent_Actor>(
                "NPC_JOINED_TOWN", new GameEventManager.EventGroup<GameEvent_Actor>.Delegate(self.EVENT_OnTownieJoined));
            if (!TodoElement_TownieCount.__f_m_requireHouse(self.BaseElement) && !TodoElement_TownieCount.__f_m_requireJob(self.BaseElement)) return;
            ComponentManagerEvents componentEvents = SingletonManager<ActorManager>.Instance.m_components.Events;
            componentEvents.AddEventListener<PermissionsModule.Component>(
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPermissionsChanged));
        }

        [Restores(E + "TownieCount/Runtime", "DeregisterEventsInternal")]
        public static void TownieCount_Runtime_DeregisterEventsInternal(TodoElement_TownieCount.Runtime self) {
            Events.RemoveEventListener<GameEventCollection_Actor, GameEvent_Actor>(
                "NPC_JOINED_TOWN", new GameEventManager.EventGroup<GameEvent_Actor>.Delegate(self.EVENT_OnTownieJoined));
            if (!TodoElement_TownieCount.__f_m_requireHouse(self.BaseElement) && !TodoElement_TownieCount.__f_m_requireJob(self.BaseElement)) return;
            ComponentManagerEvents componentEvents = SingletonManager<ActorManager>.Instance.m_components.Events;
            componentEvents.RemoveEventListener<PermissionsModule.Component>(
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPermissionsChanged));
        }

        [Restores(E + "TownieCount/Runtime", "EVENT_OnTownieJoined")]
        public static void TownieCount_Runtime_EVENT_OnTownieJoined(TodoElement_TownieCount.Runtime self, UID a_eventId, GameEvent_Actor a_data) {
            // inlined RefreshTally(true)
            int previous = TownieCount_Recount(self);
            if (previous != TodoElement_TownieCount.Runtime.__f_m_value(self)) self.TriggerTaskUpdate();
        }

        [Restores(E + "TownieCount/Runtime", "EVENT_OnPermissionsChanged")]
        public static void TownieCount_Runtime_EVENT_OnPermissionsChanged(TodoElement_TownieCount.Runtime self, int a_actorId) {
            // inlined RefreshTally(true)
            int previous = TownieCount_Recount(self);
            if (previous != TodoElement_TownieCount.Runtime.__f_m_value(self)) self.TriggerTaskUpdate();
        }

        [Restores(E + "TownieCount/Runtime", "RefreshTally")]
        public static void TownieCount_Runtime_RefreshTally(TodoElement_TownieCount.Runtime self, bool a_triggerEvent) {
            int previous = TownieCount_Recount(self);
            if (a_triggerEvent && previous != TodoElement_TownieCount.Runtime.__f_m_value(self)) self.TriggerTaskUpdate();
        }

        // =====================================================================================
        // TodoElement_UnlockPackage: a tech-tree package is unlocked.
        // =====================================================================================

        [Restores(E + "UnlockPackage", ".ctor")]
        public static void UnlockPackage_Ctor(TodoElement_UnlockPackage self) { }

        [Restores(E + "UnlockPackage", "CreateItems")]
        public static bool UnlockPackage_CreateItems(TodoElement_UnlockPackage self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            TodoElement_UnlockPackage.Runtime task = new TodoElement_UnlockPackage.Runtime(a_parentGroup, TodoElement_UnlockPackage.__f_m_text(self), a_parent, self);
            return Common_InitAndAddToRoot(task, a_parent, a_isLoad);
        }

        [Restores(E + "UnlockPackage/Runtime", "SerializeDynamicElements")]
        public static void UnlockPackage_Runtime_SerializeDynamicElements(TodoElement_UnlockPackage.Runtime self, Serializer a_serializer) { }

        [Restores(E + "UnlockPackage/Runtime", "get_IsComplete")]
        public static bool UnlockPackage_Runtime_get_IsComplete(TodoElement_UnlockPackage.Runtime self) {
            TechTreeSO.Instance techTree = SingletonManager<GameDataManager>.Instance.m_techTree;
            if (techTree == null) return false;
            return techTree.IsUnlocked(TodoElement_UnlockPackage.__f_m_packageRef(self.BaseElement).PackageSO);
        }

        [Restores(E + "UnlockPackage/Runtime", "get_BaseElement")]
        public static TodoElement_UnlockPackage UnlockPackage_Runtime_get_BaseElement(TodoElement_UnlockPackage.Runtime self) =>
            (TodoElement_UnlockPackage)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(E + "UnlockPackage/Runtime", ".ctor")]
        public static void UnlockPackage_Runtime_Ctor(TodoElement_UnlockPackage.Runtime self) { }

        [Restores(E + "UnlockPackage/Runtime", ".ctor")]
        public static void UnlockPackage_Runtime_Ctor(TodoElement_UnlockPackage.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(E + "UnlockPackage/Runtime", "RegisterEventsInternal")]
        public static void UnlockPackage_Runtime_RegisterEventsInternal(TodoElement_UnlockPackage.Runtime self) {
            TechTreeSO.Instance techTree = SingletonManager<GameDataManager>.Instance.m_techTree;
            if (techTree == null) return;
            techTree.OnPackageUnlocked.AddListener(new Action<UID>(self.EVENT_OnPackageUnlocked));
        }

        [Restores(E + "UnlockPackage/Runtime", "DeregisterEventsInternal")]
        public static void UnlockPackage_Runtime_DeregisterEventsInternal(TodoElement_UnlockPackage.Runtime self) {
            TechTreeSO.Instance techTree = SingletonManager<GameDataManager>.Instance.m_techTree;
            if (techTree == null) return;
            techTree.OnPackageUnlocked.RemoveListener(new Action<UID>(self.EVENT_OnPackageUnlocked));   // inlined RemoveListener
        }

        [Restores(E + "UnlockPackage/Runtime", "EVENT_OnPackageUnlocked")]
        public static void UnlockPackage_Runtime_EVENT_OnPackageUnlocked(TodoElement_UnlockPackage.Runtime self, UID a_obj) {
            if (TodoElement_UnlockPackage.__f_m_packageRef(self.BaseElement).PackageSO == a_obj) self.TriggerTaskUpdate();
        }

        // =====================================================================================
        // TodoElement_WorkerCount: actors holding a permission at some prop types.
        // =====================================================================================

        [Restores(E + "WorkerCount", ".ctor")]
        public static void WorkerCount_Ctor(TodoElement_WorkerCount self) { }

        [Restores(E + "WorkerCount", "CreateItems")]
        public static bool WorkerCount_CreateItems(TodoElement_WorkerCount self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            TodoElement_WorkerCount.Runtime task = new TodoElement_WorkerCount.Runtime(a_parentGroup, TodoElement_WorkerCount.__f_m_text(self), a_parent, self);
            return Common_InitAndAddToRoot(task, a_parent, a_isLoad);
        }

        // Body of Runtime.Value (inlined into IsComplete and GetText).
        static int WorkerCount_Value(TodoElement_WorkerCount.Runtime self) {
            var permission = TodoElement_WorkerCount.__f_m_permission(self.BaseElement);
            return NPCUtils.GetCurrentTownieCount(permission, TodoElement_WorkerCount.__f_m_sources(self.BaseElement));
        }

        [Restores(E + "WorkerCount/Runtime", "SerializeDynamicElements")]
        public static void WorkerCount_Runtime_SerializeDynamicElements(TodoElement_WorkerCount.Runtime self, Serializer a_serializer) { }

        [Restores(E + "WorkerCount/Runtime", "get_IsComplete")]
        public static bool WorkerCount_Runtime_get_IsComplete(TodoElement_WorkerCount.Runtime self) {
            int value = WorkerCount_Value(self);
            return value >= TodoElement_WorkerCount.__f_m_target(self.BaseElement);
        }

        [Restores(E + "WorkerCount/Runtime", "get_BaseElement")]
        public static TodoElement_WorkerCount WorkerCount_Runtime_get_BaseElement(TodoElement_WorkerCount.Runtime self) =>
            (TodoElement_WorkerCount)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(E + "WorkerCount/Runtime", "get_Value")]
        public static int WorkerCount_Runtime_get_Value(TodoElement_WorkerCount.Runtime self) => WorkerCount_Value(self);

        [Restores(E + "WorkerCount/Runtime", ".ctor")]
        public static void WorkerCount_Runtime_Ctor(TodoElement_WorkerCount.Runtime self) { }

        [Restores(E + "WorkerCount/Runtime", ".ctor")]
        public static void WorkerCount_Runtime_Ctor(TodoElement_WorkerCount.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(E + "WorkerCount/Runtime", "InitInternal")]
        public static void WorkerCount_Runtime_InitInternal(TodoElement_WorkerCount.Runtime self) { }

        [Restores(E + "WorkerCount/Runtime", "GetText")]
        public static LocalizedString WorkerCount_Runtime_GetText(TodoElement_WorkerCount.Runtime self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("VALUE", LocalizationUtils.FormatNumber(WorkerCount_Value(self)));
            self.Title.AddParameter("TARGET", LocalizationUtils.FormatNumber(TodoElement_WorkerCount.__f_m_target(self.BaseElement)));
            return self.Title;
        }

        [Restores(E + "WorkerCount/Runtime", "RegisterEventsInternal")]
        public static void WorkerCount_Runtime_RegisterEventsInternal(TodoElement_WorkerCount.Runtime self) {
            ComponentManagerEvents componentEvents = SingletonManager<ActorManager>.Instance.m_components.Events;
            componentEvents.AddEventListener<PermissionsModule.Component>(
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPermissionsChanged));
        }

        [Restores(E + "WorkerCount/Runtime", "DeregisterEventsInternal")]
        public static void WorkerCount_Runtime_DeregisterEventsInternal(TodoElement_WorkerCount.Runtime self) {
            ComponentManagerEvents componentEvents = SingletonManager<ActorManager>.Instance.m_components.Events;
            componentEvents.RemoveEventListener<PermissionsModule.Component>(
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPermissionsChanged));
        }

        [Restores(E + "WorkerCount/Runtime", "EVENT_OnPermissionsChanged")]
        public static void WorkerCount_Runtime_EVENT_OnPermissionsChanged(TodoElement_WorkerCount.Runtime self, int a_actorId) =>
            self.TriggerTaskUpdate();

        // =====================================================================================
        // TodoElement_WorkerPermissions: any owner has a filled slot with the permission.
        // Unlike the other elements its task is added to a_parentGroup (inlined RuntimeTodoTask_Group.AddTask).
        // =====================================================================================

        [Restores(E + "WorkerPermissions", ".ctor")]
        public static void WorkerPermissions_Ctor(TodoElement_WorkerPermissions self) { }

        [Restores(E + "WorkerPermissions", "CreateItems")]
        public static bool WorkerPermissions_CreateItems(TodoElement_WorkerPermissions self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            TodoElement_WorkerPermissions.Runtime task = new TodoElement_WorkerPermissions.Runtime(a_parentGroup, self.Text, a_parent, self);
            task.Init(a_isLoad);
            RuntimeTodoTask_Group.__f_m_tasks(a_parentGroup).Add(task);
            return true;
        }

        [Restores(E + "WorkerPermissions", "get_ElementEditorDescription")]
        public static string WorkerPermissions_get_ElementEditorDescription(TodoElement_WorkerPermissions self) =>
            self.Permissions != null ? self.Permissions.name : null;

        [Restores(E + "WorkerPermissions/Runtime", "SerializeDynamicElements")]
        public static void WorkerPermissions_Runtime_SerializeDynamicElements(TodoElement_WorkerPermissions.Runtime self, Serializer a_serializer) { }

        [Restores(E + "WorkerPermissions/Runtime", "get_IsComplete")]
        public static bool WorkerPermissions_Runtime_get_IsComplete(TodoElement_WorkerPermissions.Runtime self) {
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> owners)) {
                OwnerModule.Component.Components.GetActors(owners);
                foreach (int ownerId in owners) {
                    if (!OwnerModule.Component.Components.TryGet(ownerId, out OwnerModule.Component ownerC)) continue;
                    if (ownerC.HasFilledSlotWithPermission(self.Element.Permissions)) return true;
                }
                return false;
            }
        }

        [Restores(E + "WorkerPermissions/Runtime", ".ctor")]
        public static void WorkerPermissions_Runtime_Ctor(TodoElement_WorkerPermissions.Runtime self) { }

        [Restores(E + "WorkerPermissions/Runtime", ".ctor")]
        public static void WorkerPermissions_Runtime_Ctor(TodoElement_WorkerPermissions.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(E + "WorkerPermissions/Runtime", "get_Element")]
        public static TodoElement_WorkerPermissions WorkerPermissions_Runtime_get_Element(TodoElement_WorkerPermissions.Runtime self) =>
            (TodoElement_WorkerPermissions)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(E + "WorkerPermissions/Runtime", "RegisterEventsInternal")]
        public static void WorkerPermissions_Runtime_RegisterEventsInternal(TodoElement_WorkerPermissions.Runtime self) {
            ComponentManagerEvents componentEvents = ComponentManager.Instance.Events;
            componentEvents.AddEventListener<OwnerModule.Component>(new ComponentManagerEvents.ComponentEvents.Delegate(self.OnComponentEvent));
        }

        [Restores(E + "WorkerPermissions/Runtime", "DeregisterEventsInternal")]
        public static void WorkerPermissions_Runtime_DeregisterEventsInternal(TodoElement_WorkerPermissions.Runtime self) {
            ComponentManagerEvents componentEvents = ComponentManager.Instance.Events;
            componentEvents.RemoveEventListener<OwnerModule.Component>(new ComponentManagerEvents.ComponentEvents.Delegate(self.OnComponentEvent));
        }

        [Restores(E + "WorkerPermissions/Runtime", "OnComponentEvent")]
        public static void WorkerPermissions_Runtime_OnComponentEvent(TodoElement_WorkerPermissions.Runtime self, int a_actorid) =>
            self.TriggerTaskUpdate();

        // =====================================================================================
        // TodoElement_LeaderboardRank: reach the top of the current leaderboard bracket.
        // =====================================================================================

        [Restores(E + "LeaderboardRank", ".ctor")]
        public static void LeaderboardRank_Ctor(TodoElement_LeaderboardRank self) { }

        [Restores(E + "LeaderboardRank", "CreateItems")]
        public static bool LeaderboardRank_CreateItems(TodoElement_LeaderboardRank self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            LocalizedString title = new LocalizedString("Data/TodoLists/TodoList_LeaderboardRank/Text");
            TodoElement_LeaderboardRank.Runtime task = new TodoElement_LeaderboardRank.Runtime(a_parentGroup, title, a_parent, self);
            return Common_InitAndAddToRoot(task, a_parent, a_isLoad);
        }

        [Restores(E + "LeaderboardRank/Runtime", "SerializeDynamicElements")]
        public static void LeaderboardRank_Runtime_SerializeDynamicElements(TodoElement_LeaderboardRank.Runtime self, Serializer a_serializer) { }

        [Restores(E + "LeaderboardRank/Runtime", "get_BaseElement")]
        public static TodoElement_LeaderboardRank LeaderboardRank_Runtime_get_BaseElement(TodoElement_LeaderboardRank.Runtime self) =>
            (TodoElement_LeaderboardRank)RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores(E + "LeaderboardRank/Runtime", "get_IsComplete")]
        public static bool LeaderboardRank_Runtime_get_IsComplete(TodoElement_LeaderboardRank.Runtime self) {
            if (!(SingletonManager<GameDataManager>.Instance.m_leaderboard is LeaderboardSO.Instance)) return false;
            return self.LeaderboardProgress.rank == 0;
        }

        [Restores(E + "LeaderboardRank/Runtime", "get_LeaderboardProgress")]
        public static (int rank, int progress) LeaderboardRank_Runtime_get_LeaderboardProgress(TodoElement_LeaderboardRank.Runtime self) {
            if (SingletonManager<GameDataManager>.Instance.m_leaderboard is LeaderboardSO.Instance leaderboard)
                return leaderboard.GetBracketProgress();
            return default;
        }

        [Restores(E + "LeaderboardRank/Runtime", ".ctor")]
        public static void LeaderboardRank_Runtime_Ctor(TodoElement_LeaderboardRank.Runtime self) { }

        [Restores(E + "LeaderboardRank/Runtime", ".ctor")]
        public static void LeaderboardRank_Runtime_Ctor(TodoElement_LeaderboardRank.Runtime self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoInstance a_sourceList, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(E + "LeaderboardRank/Runtime", "GetText")]
        public static LocalizedString LeaderboardRank_Runtime_GetText(TodoElement_LeaderboardRank.Runtime self) {
            self.Title.ClearParameters();
            if (SingletonManager<GameDataManager>.Instance.m_leaderboard is LeaderboardSO.Instance leaderboard) {
                (int rank, int progress) progress = self.LeaderboardProgress;
                LeaderboardSO.Bracket bracket = leaderboard.Source.Brackets.Data[LeaderboardSO.Instance.__f_m_currentBracket(leaderboard)];
                self.Title.AddParameter("PROGRESS", LocalizationUtils.FormatNumber(progress.progress));
                self.Title.AddParameter("BRACKET", bracket.Challenge.DisplayName);
            }
            return self.Title;
        }

        [Restores(E + "LeaderboardRank/Runtime", "RegisterEventsInternal")]
        public static void LeaderboardRank_Runtime_RegisterEventsInternal(TodoElement_LeaderboardRank.Runtime self) {
            GameEventManager events = Events;
            string name = GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_RANK_CHANGED.ToString();
            events.AddEventListener<GameEventCollection_Trigger, GameEvent_Trigger>(
                name, new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.OnRankChanged));
        }

        [Restores(E + "LeaderboardRank/Runtime", "DeregisterEventsInternal")]
        public static void LeaderboardRank_Runtime_DeregisterEventsInternal(TodoElement_LeaderboardRank.Runtime self) {
            GameEventManager events = Events;
            string name = GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_RANK_CHANGED.ToString();
            events.RemoveEventListener<GameEventCollection_Trigger, GameEvent_Trigger>(
                name, new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.OnRankChanged));
        }

        [Restores(E + "LeaderboardRank/Runtime", "OnRankChanged")]
        public static void LeaderboardRank_Runtime_OnRankChanged(TodoElement_LeaderboardRank.Runtime self, UID a_eventId, GameEvent_Trigger a_data) =>
            self.TriggerTaskUpdate();
    }
}
