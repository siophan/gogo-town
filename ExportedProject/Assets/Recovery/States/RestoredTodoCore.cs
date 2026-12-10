using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Debugging;
using Core.Localization;
using Core.Managers;
using Core.Nesting;
using Core.Networking;
using Core.Serialization;
using Core.Todo;
using Core.Todo.Groups;
using Core.Todo.Tasks;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using TodoInstance = Core.Todo.TodoList.Instance;
using TodoState = Core.Todo.TodoList.Instance.EState;
using TaskState = Core.Todo.Tasks.RuntimeTodoTask.EState;
using PinC = Core.Todo.TodoPinModule.Component;

namespace GGT.Recovery.States {
    // Todo core (ISIL TodoManager.txt, TodoList.txt, TodoList_NestedType_Instance.txt, TodoGroup.txt, TodoGroup_Default.txt,
    // TodoElementBase.txt, TodoPinModule_NestedType_Component.txt).
    // - TodoManager owns the active TodoList.Instance objects, completes / removes them and mirrors changes over the network.
    // - TodoList.Instance is one running copy of a TodoList asset: per-element state + the runtime task tree (m_rootGroup).
    // - TodoGroup / TodoGroup_Default / TodoElementBase are the authored element tree of the asset.
    // - TodoPinModule.Component keeps the lists a player has hidden from the HUD.
    // TodoManager .ctor and TryProcessCompletedLists live in RestoredRun.cs.
    public static class RestoredTodoCore {
        const string TM = "Core.Todo.TodoManager";
        const string TL = "Core.Todo.TodoList";
        const string TI = "Core.Todo.TodoList/Instance";
        const string TG = "Core.Todo.TodoGroup";
        const string TGD = "Core.Todo.Groups.TodoGroup_Default";
        const string TE = "Core.Todo.TodoElementBase";
        const string PC = "Core.Todo.TodoPinModule/Component";

        // Inlined RuntimeTodoTask.RefreshCompleteState (native inlines it at every call site of this area):
        // an in-progress task becomes Complete when its source element is ignored or IsComplete says so.
        // Returns true when the state changed.
        static bool RefreshCompleteState(RuntimeTodoTask a_task) {
            if (a_task.State != TaskState.InProgress) return false;
            TodoElementBase element = RuntimeTodoTask.__f_m_sourceElement(a_task);
            if ((element != null && element.Ignored) || a_task.IsComplete) {
                a_task.State = TaskState.Complete;
                return true;
            }
            return false;
        }

        // =====================================================================================
        // TodoManager
        // =====================================================================================

        [Restores(TM, "OnGameExitInternal")]
        public static void Manager_OnGameExitInternal(TodoManager self) {
            if (self.m_networkMessages != null) {
                self.m_networkMessages.Unsubscribe();
                self.m_networkMessages = null;
            }
            foreach (TodoInstance instance in self.m_activeTodoLists)
                TodoInstance.__f_m_rootGroup(instance).Dispose();
            self.m_activeTodoLists.Clear();
            self.OnListCreated.Clear();
            self.OnListComplete.Clear();
        }

        [Restores(TM, "OnGameStart")]
        public static void Manager_OnGameStart(TodoManager self, bool a_isNewGame) {
            self.__base_OnGameStart(a_isNewGame);
            if (!a_isNewGame) {
                foreach (TodoInstance instance in self.m_activeTodoLists) {
                    try {
                        instance.Resume();
                    } catch (Exception e) {
                        string name = instance.Source ? instance.Source.name : "Unknown List";
                        Log.Error(string.Format("#TodoList# Resume failed for {0} ({1})", name, instance.ID), null);
                        Debug.LogException(e);
                    }
                }
                self.CleanCompletedLists();
            }
            self.InitNetworking();
        }

        [Restores(TM, "DoUpdate")]
        public static void Manager_DoUpdate(TodoManager self, float a_deltaTime) {
            self.__base_DoUpdate(a_deltaTime);
            for (int i = self.m_tryCompleteNextFrame.Count - 1; i >= 0; i--) {
                TodoInstance instance = self.m_tryCompleteNextFrame[i];
                if (TodoInstance.__f_m_rootGroup(instance).State != TaskState.Complete) continue;
                self.m_tryCompleteNextFrame.RemoveAt(i);
                SingletonManager<TodoManager>.Instance.CompleteListInstance(instance);
            }
        }

        [Restores(TM, "HasActiveInstance")]
        public static bool Manager_HasActiveInstance(TodoManager self, TodoList a_list) {
            foreach (TodoInstance instance in self.m_activeTodoLists)
                if (instance.Source == a_list) return true;
            return false;
        }

        [Restores(TM, "CreateListInstance")]
        public static TodoInstance Manager_CreateListInstance(TodoManager self, TodoList a_todoList, int a_agent, int a_owner) {
            if ((object)a_todoList == null) throw new NullReferenceException();   // native null check ahead of the allocation
            TodoInstance instance = new TodoInstance(a_todoList, a_agent, a_owner);
            self.m_activeTodoLists.Add(instance);
            // inlined Instance.CreateItems(false)
            instance.Source.m_collection.Group.CreateItems(instance, TodoInstance.__f_m_rootGroup(instance), false);
            if (self.OnListCreated != null) self.OnListCreated.Invoke(instance);
            // inlined NetworkWrite_OnCreated
            if (self.m_networkMessages != null && self.m_networkMessages.CanSend) {
                SerializerNetworkWrite writer = self.m_networkMessages.PrepareSend((int)TodoManager.ENetworkEvent.OnCreated);
                instance.Serialize(writer);
                self.m_networkMessages.Send(writer);
            }
            instance.RefreshState();
            if (TodoInstance.__f_m_rootGroup(instance).State == TaskState.Complete)
                self.m_tryCompleteNextFrame.Add(instance);
            return instance;
        }

        [Restores(TM, "GetListInstance")]
        public static TodoInstance Manager_GetListInstance(TodoManager self, TodoList a_todoList, int a_agent, int a_owner) {
            foreach (TodoInstance instance in self.m_activeTodoLists)
                if (instance.Source == a_todoList && instance.Agent == a_agent && instance.Owner == a_owner) return instance;
            return null;
        }

        [Restores(TM, "TryCleanList")]
        public static bool Manager_TryCleanList(TodoManager self, TodoInstance a_instance) {
            if (!self.m_activeTodoLists.Contains(a_instance)) return false;
            TodoInstance.__f_m_rootGroup(a_instance).Dispose();
            self.m_activeTodoLists.Remove(a_instance);
            PinC.RemoveFromAllModules(a_instance);
            return true;
        }

        [Restores(TM, "CompleteListInstance")]
        public static void Manager_CompleteListInstance(TodoManager self, TodoInstance a_instance) {
            if (!self.TryCleanList(a_instance)) return;
            if (self.OnListComplete != null) self.OnListComplete.Invoke(a_instance);
            self.NetworkWrite_Common_UID(TodoManager.ENetworkEvent.OnCompleted, a_instance.ID);
        }

        [Restores(TM, "RemoveListInstance")]
        public static void Manager_RemoveListInstance(TodoManager self, TodoInstance a_instance) {
            if (!self.TryCleanList(a_instance)) return;
            if (self.OnListRemoved != null) self.OnListRemoved.Invoke(a_instance);
            self.NetworkWrite_Common_UID(TodoManager.ENetworkEvent.OnRemoved, a_instance.ID);
        }

        [Restores(TM, "TryFindElement")]
        public static bool Manager_TryFindElement(TodoManager self, UID a_id, out RuntimeTodoTask a_task) {
            a_task = null;
            foreach (TodoInstance instance in self.m_activeTodoLists)
                if (TodoManager.FindTaskInGroup(a_id, TodoInstance.__f_m_rootGroup(instance), out a_task) && a_task != null) return true;
            return false;
        }

        [Restores(TM, "TryGetTodoList")]
        public static bool Manager_TryGetTodoList(TodoManager self, UID a_id, out TodoInstance a_instance) {
            foreach (TodoInstance instance in self.m_activeTodoLists) {
                if (instance.ID == a_id) {
                    a_instance = instance;
                    return true;
                }
            }
            a_instance = null;
            return false;
        }

        [Restores(TM, "FindTaskInGroup")]
        public static bool Manager_FindTaskInGroup(UID a_id, RuntimeTodoTask_Group a_group, out RuntimeTodoTask a_task) {
            a_task = null;
            foreach (RuntimeTodoTask task in RuntimeTodoTask_Group.__f_m_tasks(a_group)) {
                if (task.ID == a_id) {
                    a_task = task;
                    return true;
                }
                if (task is RuntimeTodoTask_Group group && TodoManager.FindTaskInGroup(a_id, group, out a_task)) return true;
            }
            return false;
        }

        [Restores(TM, "TryCompleteTask")]
        public static void Manager_TryCompleteTask(TodoManager self, TodoInstance a_instance, RuntimeTodoTask a_task) {
            if (NetworkState.IsOnlineCoop && !NetworkState.IsHostMachine) return;
            if (a_task.State != TaskState.Complete) return;
            RuntimeTodoTask_Group group = RuntimeTodoTask.__f_m_group(a_task);
            if (group != null) {
                RefreshCompleteState(group);
                if (group.State == TaskState.Complete) {
                    RuntimeTodoTask_Group taskGroup = RuntimeTodoTask.__f_m_group(a_task);
                    RuntimeTodoTask.__f_m_source(taskGroup).TriggerTaskUpdate(taskGroup, true);
                    self.NetworkWrite_OnTaskUpdated(RuntimeTodoTask.__f_m_group(a_task));
                }
            }
            RefreshCompleteState(TodoInstance.__f_m_rootGroup(a_instance));
            if (TodoInstance.__f_m_rootGroup(a_instance).State == TaskState.Complete)
                SingletonManager<TodoManager>.Instance.CompleteListInstance(a_instance);
        }

        [Restores(TM, "CleanCompletedLists")]
        public static void Manager_CleanCompletedLists(TodoManager self) {
            if (!NetworkState.IsHostMachine) return;
            for (int i = self.m_activeTodoLists.Count - 1; i >= 0; i--) {
                TodoInstance instance = self.m_activeTodoLists[i];
                RefreshCompleteState(TodoInstance.__f_m_rootGroup(instance));
                if (TodoInstance.__f_m_rootGroup(instance).State == TaskState.Complete)
                    self.m_pendingTodoComplete.Add(instance);
            }
        }

        [Restores(TM, "Serialize")]
        public static void Manager_Serialize(TodoManager self, Serializer a_serializer) {
            a_serializer.AddChildList(14, ref self.m_activeTodoLists, new List<TodoInstance>());
            if (Serializer.__f_m_isReading(a_serializer)) self.ResolveSources();
        }

        [Restores(TM, "ResolveSources")]
        public static void Manager_ResolveSources(TodoManager self) {
            foreach (TodoInstance instance in self.m_activeTodoLists)
                self.ResolveGroup(TodoInstance.__f_m_rootGroup(instance), instance, null);
        }

        // Re-links a deserialised task tree to its list instance, parent group and authored element.
        // Leaf tasks whose element no longer exists in the asset are dropped from the group.
        [Restores(TM, "ResolveGroup")]
        public static void Manager_ResolveGroup(TodoManager self, RuntimeTodoTask_Group a_group, TodoInstance a_source, RuntimeTodoTask_Group a_parent) {
            a_group.SetSource(a_source);
            a_group.SetGroup(a_parent);
            TodoElementBase groupElement = a_group.SourceElementID == UID.Invalid ? null : a_source.Source.GetElement(a_group.SourceElementID);
            a_group.SetElement(groupElement);
            using (ThreadSafeListPool<RuntimeTodoTask>.Get(out List<RuntimeTodoTask> toRemove)) {
                foreach (RuntimeTodoTask task in RuntimeTodoTask_Group.__f_m_tasks(a_group)) {
                    if (task is RuntimeTodoTask_Group childGroup) {
                        self.ResolveGroup(childGroup, a_source, a_group);
                        continue;
                    }
                    TodoElementBase element = a_source.Source.GetElement(task.SourceElementID);
                    if (element != null) {
                        task.SetSource(a_source);
                        task.SetGroup(a_group);
                        task.SetElement(element);
                    } else {
                        toRemove.Add(task);
                    }
                }
                foreach (RuntimeTodoTask task in toRemove)
                    RuntimeTodoTask_Group.__f_m_tasks(a_group).Remove(task);
            }
        }

        [Restores(TM, "OnTaskUpdated")]
        public static void Manager_OnTaskUpdated(TodoManager self, TodoInstance a_list, RuntimeTodoTask a_runtimeTodoTask, bool a_tryCompleteTask) {
            self.NetworkWrite_OnTaskUpdated(a_runtimeTodoTask);
            if (a_tryCompleteTask) self.TryCompleteTask(a_list, a_runtimeTodoTask);
        }

        // ---- networking ----

        [Restores(TM, "InitNetworking")]
        public static void Manager_InitNetworking(TodoManager self) {
            self.m_networkMessages = new NetworkStatusMessage<TodoManager.ENetworkEvent>(NetworkMessage.MessageType.TO_DO, self.GetType());
            self.m_networkMessages.Register(TodoManager.ENetworkEvent.OnTaskUpdated, self.NetworkRead_OnTaskUpdated);
            self.m_networkMessages.Register(TodoManager.ENetworkEvent.OnCompleted, self.NetworkRead_OnCompleted);
            self.m_networkMessages.Register(TodoManager.ENetworkEvent.OnCreated, self.NetworkRead_OnCreated);
            self.m_networkMessages.Register(TodoManager.ENetworkEvent.OnRemoved, self.NetworkRead_OnRemoved);
            self.m_networkMessages.Subscribe();
        }

        [Restores(TM, "DisposeNetworking")]
        public static void Manager_DisposeNetworking(TodoManager self) {
            if (self.m_networkMessages == null) return;
            self.m_networkMessages.Unsubscribe();
            self.m_networkMessages = null;
        }

        [Restores(TM, "NetworkWrite_Common_UID")]
        public static void Manager_NetworkWrite_Common_UID(TodoManager self, TodoManager.ENetworkEvent a_event, UID a_id) {
            if (self.m_networkMessages == null || !self.m_networkMessages.CanSend) return;
            SerializerNetworkWrite writer = self.m_networkMessages.PrepareSend((int)a_event);
            Serializer.__f_m_bw(writer).WriteUID(a_id);
            self.m_networkMessages.Send(writer);
        }

        [Restores(TM, "NetworkWrite_OnTaskUpdated")]
        public static void Manager_NetworkWrite_OnTaskUpdated(TodoManager self, RuntimeTodoTask a_task) {
            if (self.m_networkMessages == null || !self.m_networkMessages.CanSend) return;
            SerializerNetworkWrite writer = self.m_networkMessages.PrepareSend((int)TodoManager.ENetworkEvent.OnTaskUpdated);
            Serializer.__f_m_bw(writer).WriteUID(a_task.ID);
            Serializer.__f_m_bw(writer).WriteEnum(a_task.State);
            a_task.SerializeDynamicElements(writer);
            self.m_networkMessages.Send(writer);
        }

        [Restores(TM, "NetworkRead_OnTaskUpdated")]
        public static void Manager_NetworkRead_OnTaskUpdated(TodoManager self, SerializerNetworkRead a_reader) {
            UID id = Serializer.__f_m_br(a_reader).ReadUID();
            if (!self.TryFindElement(id, out RuntimeTodoTask task)) return;
            if (RuntimeTodoTask.__f_m_source(task) == null) {
                Log.Error(string.Format("#TODO MSG# Null Source for Todo Element - {0} : {1} -> {2}",
                    task, RuntimeTodoTask.__f_m_source(task), task.State), null);
                Debug.LogException(new Exception("Null Source for Todo Element"));
                return;
            }
            task.State = Serializer.__f_m_br(a_reader).ReadEnum<TaskState>();
            task.SerializeDynamicElements(a_reader);
            TodoInstance source = RuntimeTodoTask.__f_m_source(task);
            if (source.OnTaskUpdated != null) source.OnTaskUpdated.Invoke(source, task);
        }

        [Restores(TM, "NetworkWrite_OnCompleted")]
        public static void Manager_NetworkWrite_OnCompleted(TodoManager self, TodoInstance a_instance) =>
            self.NetworkWrite_Common_UID(TodoManager.ENetworkEvent.OnCompleted, a_instance.ID);

        [Restores(TM, "NetworkRead_OnCompleted")]
        public static void Manager_NetworkRead_OnCompleted(TodoManager self, SerializerNetworkRead a_obj) {
            UID id = Serializer.__f_m_br(a_obj).ReadUID();
            if (!self.TryGetTodoList(id, out TodoInstance instance)) return;
            // inlined CompleteListInstance
            if (!self.TryCleanList(instance)) return;
            if (self.OnListComplete != null) self.OnListComplete.Invoke(instance);
            self.NetworkWrite_Common_UID(TodoManager.ENetworkEvent.OnCompleted, instance.ID);
        }

        [Restores(TM, "NetworkWrite_OnCreated")]
        public static void Manager_NetworkWrite_OnCreated(TodoManager self, TodoInstance a_instance) {
            if (self.m_networkMessages == null || !self.m_networkMessages.CanSend) return;
            SerializerNetworkWrite writer = self.m_networkMessages.PrepareSend((int)TodoManager.ENetworkEvent.OnCreated);
            a_instance.Serialize(writer);
            self.m_networkMessages.Send(writer);
        }

        [Restores(TM, "NetworkRead_OnCreated")]
        public static void Manager_NetworkRead_OnCreated(TodoManager self, SerializerNetworkRead a_obj) {
            TodoInstance instance = new TodoInstance();
            instance.Serialize(a_obj);
            self.m_activeTodoLists.Add(instance);
            self.ResolveGroup(TodoInstance.__f_m_rootGroup(instance), instance, null);
            if (self.OnListCreated != null) self.OnListCreated.Invoke(instance);
        }

        [Restores(TM, "NetworkWrite_OnRemoved")]
        public static void Manager_NetworkWrite_OnRemoved(TodoManager self, TodoInstance a_instance) =>
            self.NetworkWrite_Common_UID(TodoManager.ENetworkEvent.OnRemoved, a_instance.ID);

        [Restores(TM, "NetworkRead_OnRemoved")]
        public static void Manager_NetworkRead_OnRemoved(TodoManager self, SerializerNetworkRead a_obj) {
            UID id = Serializer.__f_m_br(a_obj).ReadUID();
            if (!self.TryGetTodoList(id, out TodoInstance instance)) return;
            // inlined RemoveListInstance
            if (!self.TryCleanList(instance)) return;
            if (self.OnListRemoved != null) self.OnListRemoved.Invoke(instance);
            self.NetworkWrite_Common_UID(TodoManager.ENetworkEvent.OnRemoved, instance.ID);
        }

        // =====================================================================================
        // TodoList
        // =====================================================================================

        [Restores(TL, ".ctor")]
        public static void List_Ctor(TodoList self) {
            self.m_collection = new TodoList.TodoListCollection();
        }

        // Only chains to INestedCollection`2..ctor (below), which the placeholder constructor already does.
        [Restores(TL + "/TodoListCollection", ".ctor")]
        public static void ListCollection_Ctor(TodoList.TodoListCollection self) { }

        [Restores(TL, "get_RootElement")]
        public static TodoGroup_Default List_get_RootElement(TodoList self) => self.m_collection.Group;

        [Restores(TL, "CreateInstance")]
        public static TodoInstance List_CreateInstance(TodoList self, TodoList a_list, int a_agent, int a_owner) =>
            new TodoInstance(a_list, a_agent, a_owner);

        [Restores(TL, "GetAllElements")]
        public static void List_GetAllElements(TodoList self, ref List<TodoElementBase> a_elementCache) =>
            self.m_collection.Group.GetAllElements(ref a_elementCache);

        [Restores(TL, "GetElement")]
        public static TodoElementBase List_GetElement(TodoList self, UID a_itemSourceElementID) {
            using (ThreadSafeListPool<TodoElementBase>.Get(out List<TodoElementBase> elements)) {
                self.m_collection.Group.GetAllElements(ref elements);
                foreach (TodoElementBase element in elements)
                    if (TodoElementBase.__f_m_id(element) == a_itemSourceElementID) return element;
                Log.Error(string.Format("Unable to find element with id {0} on {1}", a_itemSourceElementID, self.name), null);
                return null;
            }
        }

        // Core.Nesting.INestedCollection`2..ctor (leaf outside every area of this pass; TodoListCollection..ctor only chains to it).
        [Restores("Core.Nesting.INestedCollection`2", ".ctor")]
        public static void NestedCollection_Ctor<TGroup, TElement>(INestedCollection<TGroup, TElement> self)
            where TGroup : INestedElementGroup<TElement>, TElement, new() where TElement : INestedElement {
            self.Group = Activator.CreateInstance<TGroup>();
        }

        // =====================================================================================
        // TodoList.Instance
        // =====================================================================================

        [Restores(TI, ".cctor")]
        public static void Instance_Cctor() {
            TodoInstance.__f_s_elementCache() = new List<TodoElementBase>();
        }

        [Restores(TI, ".ctor")]
        public static void Instance_Ctor(TodoInstance self) {
            TodoInstance.__f_m_stateData(self) = new Dictionary<UID, TodoState>();
            self.OnTaskUpdated = new Callback<TodoInstance, RuntimeTodoTask>();
        }

        [Restores(TI, ".ctor")]
        public static void Instance_Ctor(TodoInstance self, TodoList a_source, int a_agent, int a_owner) {
            TodoInstance.__f_m_stateData(self) = new Dictionary<UID, TodoState>();
            self.OnTaskUpdated = new Callback<TodoInstance, RuntimeTodoTask>();
            self.Source = a_source;
            self.Agent = a_agent;
            self.Owner = a_owner;
            self.ID = UID.Create();
            self.Init();
        }

        [Restores(TI, "Init")]
        public static void Instance_Init(TodoInstance self) {
            TodoInstance.__f_m_rootGroup(self) = new RuntimeTodoTask_RootGroup(null, LocalizedString.Empty, self);
            TodoInstance.__f_m_rootGroup(self).Init(false);
            self.BuildStates();
        }

        [Restores(TI, "Dispose")]
        public static void Instance_Dispose(TodoInstance self) => TodoInstance.__f_m_rootGroup(self).Dispose();

        [Restores(TI, "Serialize")]
        public static void Instance_Serialize(TodoInstance self, Serializer a_serializer) => a_serializer.SerializeClass(self);

        [Restores(TI, "SerializeChild")]
        public static void Instance_SerializeChild(TodoInstance self, Serializer a_serializer) {
            a_serializer.AddSO(14, ref self.Source, null);
            self.ID.AddSerialize(a_serializer, 14);
            a_serializer.AddInt(14, ref self.Agent, 0);
            a_serializer.AddInt(14, ref self.Owner, 0);
            a_serializer.AddDictionary(14, ref TodoInstance.__f_m_stateData(self), new Dictionary<UID, TodoState>(), s_serializeState);
            a_serializer.AddChildSerialize(14, ref TodoInstance.__f_m_rootGroup(self), RuntimeTodoTask_RootGroup.CreateEmpty);
        }

        // Instance.<>c.<SerializeChild>b__1_0 (cached static lambda; the enum part is an inlined Serializer.AddEnum(14, ...)).
        static readonly Serializer.ActionRefT<UID, TodoState> s_serializeState =
            (ref UID a_key, ref TodoState a_value, Serializer a_dictSerializer) => {
                a_key.AddSerialize(a_dictSerializer, 14);
                if (!Serializer.__f_m_isReading(a_dictSerializer)) a_dictSerializer.WriteEncodedIntInternal((int)a_value);
                else if (a_dictSerializer.Version < 14) a_value = TodoState.Pending;
                else a_value = (TodoState)a_dictSerializer.ReadEncodedIntInternal();
            };

        [Restores(TI, "SetDefaultValues")]
        public static void Instance_SetDefaultValues(TodoInstance self) { }

        [Restores(TI, "get_IsRootComplete")]
        public static bool Instance_get_IsRootComplete(TodoInstance self) =>
            TodoInstance.__f_m_rootGroup(self).State == TaskState.Complete;

        [Restores(TI, "GetText")]
        public static LocalizedString Instance_GetText(TodoInstance self) => self.Source.m_title;

        [Restores(TI, "Equals")]
        public static bool Instance_Equals(TodoInstance self, TodoInstance other) => self.ID == other.ID;

        [Restores(TI, "GetHashCode")]
        public static int Instance_GetHashCode(TodoInstance self) => self.ID.GetHashCode();

        // Every element of the asset that has no state yet starts Pending.
        [Restores(TI, "BuildStates")]
        public static void Instance_BuildStates(TodoInstance self) {
            TodoInstance.__f_s_elementCache().Clear();
            self.Source.m_collection.Group.GetAllElements(ref TodoInstance.__f_s_elementCache());
            foreach (TodoElementBase element in TodoInstance.__f_s_elementCache()) {
                if (TodoInstance.__f_m_stateData(self).ContainsKey(TodoElementBase.__f_m_id(element))) continue;
                TodoInstance.__f_m_stateData(self)[TodoElementBase.__f_m_id(element)] = TodoState.Pending;
            }
        }

        [Restores(TI, "RefreshState")]
        public static void Instance_RefreshState(TodoInstance self) {
            foreach (RuntimeTodoTask task in RuntimeTodoTask_Group.__f_m_tasks(TodoInstance.__f_m_rootGroup(self))) {
                if (task is RuntimeTodoTask_Group) continue;
                if (task.State != TaskState.Complete) continue;
                RuntimeTodoTask_Group group = RuntimeTodoTask.__f_m_group(task);
                if (group.State == TaskState.Complete) continue;
                RefreshCompleteState(group);
            }
            RefreshCompleteState(TodoInstance.__f_m_rootGroup(self));
        }

        [Restores(TI, "Resume")]
        public static void Instance_Resume(TodoInstance self) {
            self.Source.m_collection.Group.CreateItems(self, TodoInstance.__f_m_rootGroup(self), true);
            self.BuildStates();
            TodoInstance.__f_m_rootGroup(self).Resume(self);
        }

        [Restores(TI, "AddTaskToRoot")]
        public static void Instance_AddTaskToRoot(TodoInstance self, TodoElementBase a_element, RuntimeTodoTask a_task) =>
            RuntimeTodoTask_Group.__f_m_tasks(TodoInstance.__f_m_rootGroup(self)).Add(a_task);   // inlined RuntimeTodoTask_Group.AddTask

        [Restores(TI, "CreateItems")]
        public static void Instance_CreateItems(TodoInstance self, bool a_isLoad) =>
            self.Source.m_collection.Group.CreateItems(self, TodoInstance.__f_m_rootGroup(self), a_isLoad);

        [Restores(TI, "GetState")]
        public static TodoState Instance_GetState(TodoInstance self, TodoElementBase a_element) =>
            TodoInstance.__f_m_stateData(self).TryGetValue(TodoElementBase.__f_m_id(a_element), out TodoState state) ? state : TodoState.Pending;

        [Restores(TI, "GetState")]
        public static TodoState Instance_GetState(TodoInstance self, UID a_element) =>
            TodoInstance.__f_m_stateData(self).TryGetValue(a_element, out TodoState state) ? state : TodoState.Pending;

        [Restores(TI, "SetState")]
        public static void Instance_SetState(TodoInstance self, TodoElementBase a_element, TodoState a_state) =>
            TodoInstance.__f_m_stateData(self)[TodoElementBase.__f_m_id(a_element)] = a_state;

        [Restores(TI, "SetState")]
        public static void Instance_SetState(TodoInstance self, UID a_elementId, TodoState a_state) =>
            TodoInstance.__f_m_stateData(self)[a_elementId] = a_state;

        [Restores(TI, "TriggerTaskUpdate")]
        public static void Instance_TriggerTaskUpdate(TodoInstance self, RuntimeTodoTask a_runtimeTodoTask, bool a_eventOnly) {
            if (a_eventOnly) {
                if (self.OnTaskUpdated != null) self.OnTaskUpdated.Invoke(self, a_runtimeTodoTask);
                return;
            }
            bool changed = RefreshCompleteState(a_runtimeTodoTask);
            if (self.OnTaskUpdated != null) self.OnTaskUpdated.Invoke(self, a_runtimeTodoTask);
            // inlined TodoManager.OnTaskUpdated(this, task, changed)
            TodoManager manager = SingletonManager<TodoManager>.Instance;
            manager.NetworkWrite_OnTaskUpdated(a_runtimeTodoTask);
            if (changed) manager.TryCompleteTask(self, a_runtimeTodoTask);
        }

        // =====================================================================================
        // TodoElementBase / TodoGroup / TodoGroup_Default
        // =====================================================================================

        [Restores(TE, ".ctor")]
        public static void Element_Ctor(TodoElementBase self) {
            TodoElementBase.__bf_ElementEditorDescription(self) = "";
        }

        [Restores(TE + "/InstanceData", ".ctor")]
        public static void Element_InstanceData_Ctor(TodoElementBase.InstanceData self) { }

        [Restores(TE + "/CommonData", ".ctor")]
        public static void Element_CommonData_Ctor(TodoElementBase.CommonData self) { }

        [Restores(TE, "set_ID")]
        public static void Element_set_ID(TodoElementBase self, UID value) => TodoElementBase.__f_m_id(self) = value;

        [Restores(TE, "GetAllElements")]
        public static void Element_GetAllElements(TodoElementBase self, ref List<TodoElementBase> a_elementCache) =>
            a_elementCache.Add(self);

        [Restores(TE, "get_ElementEditorTitle")]
        public static string Element_get_ElementEditorTitle(TodoElementBase self) {
            string typeName = self.GetType().GetFriendlyName();
            string description = string.IsNullOrEmpty(self.ElementEditorDescription) ? "" : " " + self.ElementEditorDescription;
            return "[" + typeName + "]" + description;
        }

        [Restores(TE, "GUI_DrawGUI")]
        public static void Element_GUI_DrawGUI(TodoElementBase self, INestedElementGroup a_root, Rect a_rect, ref bool a_isDirty, bool a_isExpanded) =>
            self.GUI_DrawGUIInternal(a_root, a_rect, ref a_isDirty);

        [Restores(TE, "GUI_DrawGUIInternal")]
        public static void Element_GUI_DrawGUIInternal(TodoElementBase self, INestedElementGroup a_root, Rect a_rect, ref bool a_isDirty) =>
            GUIHelper.Label(a_rect, self.ElementEditorTitle);

        [Restores(TE, "GUI_DrawOptions")]
        public static void Element_GUI_DrawOptions(TodoElementBase self, ref Rect a_rect, float a_buttonSize, INestedElementGroup a_parent, ref bool a_isDirty) =>
            self.GUI_DrawOptionsInternal(ref a_rect, a_buttonSize, a_parent, ref a_isDirty);

        [Restores(TE, "GUI_DrawOptionsInternal")]
        public static void Element_GUI_DrawOptionsInternal(TodoElementBase self, ref Rect a_rect, float a_buttonSize, INestedElementGroup a_parent, ref bool a_isDirty) { }

        [Restores(TE, "GUI_DrawState")]
        public static void Element_GUI_DrawState(TodoElementBase self, Rect a_rect, UID a_runtimeSource) { }

        [Restores(TG, ".ctor")]
        public static void Group_Ctor(TodoGroup self) {
            TodoGroup.__f_m_elements(self) = new List<TodoElementBase>();
        }

        [Restores(TG, "IndexOf")]
        public static int Group_IndexOf(TodoGroup self, INestedElement a_element) {
            if (a_element is TodoElementBase element) return TodoGroup.__f_m_elements(self).IndexOf(element);
            throw new Exception(string.Format("Invalid Element Type. Got:{0}, expected {1}", a_element.GetType(), typeof(TodoElementBase)));
        }

        [Restores(TG, "GetAllElements")]
        public static void Group_GetAllElements(TodoGroup self, ref List<TodoElementBase> a_elementCache) {
            a_elementCache.Add(self);
            foreach (TodoElementBase element in TodoGroup.__f_m_elements(self))
                element.GetAllElements(ref a_elementCache);
        }

        // Native inlines the TodoGroup constructor here (same body).
        [Restores(TGD, ".ctor")]
        public static void GroupDefault_Ctor(TodoGroup_Default self) {
            TodoGroup.__f_m_elements(self) = new List<TodoElementBase>();
        }

        // Activates this group and every still-Pending child, letting each child create its runtime tasks.
        // A Complete group creates nothing; children that are already Active or Complete are left alone.
        [Restores(TGD, "CreateItems")]
        public static bool GroupDefault_CreateItems(TodoGroup_Default self, TodoInstance a_parent, RuntimeTodoTask_Group a_parentGroup, bool a_isLoad) {
            if (a_parent.GetState(self) > TodoState.Active) return false;
            TodoInstance.__f_m_stateData(a_parent)[TodoElementBase.__f_m_id(self)] = TodoState.Active;   // inlined SetState
            bool created = false;
            foreach (TodoElementBase element in TodoGroup.__f_m_elements(self)) {
                // inlined Instance.GetState(element)
                if (TodoInstance.__f_m_stateData(a_parent).TryGetValue(TodoElementBase.__f_m_id(element), out TodoState state)
                    && state != TodoState.Pending) continue;
                a_parent.SetState(element, TodoState.Active);
                created |= element.CreateItems(a_parent, a_parentGroup, a_isLoad);
            }
            return created;
        }

        // =====================================================================================
        // TodoPinModule.Component
        // =====================================================================================

        [Restores(PC, "SetDefaultValues")]
        public static void Pin_SetDefaultValues(ref PinC self) { }

        [Restores(PC, "ToggleVisibleState")]
        public static void Pin_ToggleVisibleState(int a_actorId, TodoList a_list) {
            if (!SingletonManager<TodoManager>.Instance.HasActiveInstance(a_list)) return;
            if (!PinC.Components.TryGet(a_actorId, out PinC pins)) return;
            HashSet<TodoList> hidden = PinC.__f_m_hiddenTodoLists(ref pins);   // inlined Component.IsHidden
            bool isHidden = hidden != null && hidden.Contains(a_list);
            if (pins.SetHiddenState(a_list, !isHidden)) pins.Commit(true);
        }

        [Restores(PC, "SetHiddenState")]
        public static bool Pin_SetHiddenState(ref PinC self, TodoList a_list, bool a_isHidden) {
            ref HashSet<TodoList> hidden = ref PinC.__f_m_hiddenTodoLists(ref self);
            if (hidden == null) {
                if (!a_isHidden) return false;
                hidden = new HashSet<TodoList>();
            }
            if (a_isHidden) hidden.Add(a_list);
            else hidden.Remove(a_list);
            return true;
        }

        [Restores(PC, "RemoveFromAllModules")]
        public static void Pin_RemoveFromAllModules(List<TodoInstance> a_instances) {
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                PinC.Components.GetActors(actors);
                foreach (int actorId in actors) {
                    PinC pins = PinC.Components.Get(actorId);
                    HashSet<TodoList> hidden = PinC.__f_m_hiddenTodoLists(ref pins);
                    if (hidden == null) continue;
                    bool changed = false;
                    foreach (TodoInstance instance in a_instances)
                        changed |= hidden.Remove(instance.Source);
                    if (changed) pins.Commit(true);
                }
            }
        }

        [Restores(PC, "RemoveFromAllModules")]
        public static void Pin_RemoveFromAllModules(TodoInstance a_instance) {
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                PinC.Components.GetActors(actors);
                foreach (int actorId in actors) {
                    PinC pins = PinC.Components.Get(actorId);
                    HashSet<TodoList> hidden = PinC.__f_m_hiddenTodoLists(ref pins);
                    if (hidden == null) continue;
                    if (hidden.Remove(a_instance.Source)) pins.Commit(true);
                }
            }
        }
    }
}
