using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Types;
using Core.Localization;
using Core.Networking;
using Core.Serialization;
using Core.Todo;
using Core.Todo.Elements;
using Core.Todo.Tasks;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Todo.Tasks.RuntimeTodoTask (base of every runtime todo entry), RuntimeTodoTask_Group and
    // RuntimeTodoTask_RootGroup, translated from native code (Recovery/isil-annotated/RuntimeTodoTask*.txt).
    //
    // Constructors: every placeholder constructor of the hierarchy chains to the parameterless base
    // constructor, so each derived helper redoes the base work with the arguments it was given
    // (BaseCtor3 / BaseCtor4 below are the bodies of the two RuntimeTodoTask constructors).
    public static class RestoredTodoTasks {
        const string T = "Core.Todo.Tasks.RuntimeTodoTask";
        const string G = "Core.Todo.Tasks.RuntimeTodoTask_Group";
        const string R = "Core.Todo.Tasks.RuntimeTodoTask_RootGroup";

        // ---------------------------------------------------------------- RuntimeTodoTask

        // RuntimeTodoTask(a_group, a_title, a_sourceList)
        public static void BaseCtor3(RuntimeTodoTask self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoList.Instance a_sourceList) {
            RuntimeTodoTask.__f_m_group(self) = a_group;
            self.GroupElementID = a_group != null ? a_group.ID : UID.Invalid;
            self.ID = UID.Create();
            self.Title = a_title;
            RuntimeTodoTask.__f_m_source(self) = a_sourceList;
            self.SourceListID = a_sourceList != null ? a_sourceList.ID : UID.Invalid;
            self.Owner = a_sourceList != null ? a_sourceList.Owner : -1;
        }

        // RuntimeTodoTask(a_group, a_title, a_sourceList, a_sourceElement): the list and the element
        // are dereferenced without a null check.
        public static void BaseCtor4(RuntimeTodoTask self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoList.Instance a_sourceList, TodoElementBase a_sourceElement) {
            RuntimeTodoTask.__f_m_group(self) = a_group;
            self.GroupElementID = a_group != null ? a_group.ID : UID.Invalid;
            self.ID = UID.Create();
            self.Title = a_title;
            RuntimeTodoTask.__f_m_source(self) = a_sourceList;
            self.SourceListID = a_sourceList.ID;
            RuntimeTodoTask.__f_m_sourceElement(self) = a_sourceElement;
            self.SourceElementID = TodoElementBase.__f_m_id(a_sourceElement);
            self.Owner = a_sourceList.Owner;
        }

        [Restores(T, ".ctor")]
        public static void Task_ctor(RuntimeTodoTask self) { }

        [Restores(T, ".ctor")]
        public static void Task_ctor3(RuntimeTodoTask self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoList.Instance a_sourceList) {
            BaseCtor3(self, a_group, a_title, a_sourceList);
        }

        [Restores(T, ".ctor")]
        public static void Task_ctor4(RuntimeTodoTask self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoList.Instance a_sourceList, TodoElementBase a_sourceElement) {
            BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(T, "Serialize")]
        public static void Task_Serialize(RuntimeTodoTask self, Serializer a_serializer) {
            a_serializer.SerializeClass<RuntimeTodoTask>(self);
        }

        [Restores(T, "SetDefaultValues")]
        public static void Task_SetDefaultValues(RuntimeTodoTask self) { }

        [Restores(T, "get_IsIgnored")]
        public static bool Task_get_IsIgnored(RuntimeTodoTask self) {
            TodoElementBase element = RuntimeTodoTask.__f_m_sourceElement(self);
            return element != null && element.Ignored;
        }

        // Groups are never ignored through their element.
        [Restores(T, "get_IgnoreElement")]
        public static bool Task_get_IgnoreElement(RuntimeTodoTask self) {
            if (self is RuntimeTodoTask_Group) return false;
            TodoElementBase element = RuntimeTodoTask.__f_m_sourceElement(self);
            return element != null && element.Ignored;
        }

        [Restores(T, "SetSource")]
        public static void Task_SetSource(RuntimeTodoTask self, TodoList.Instance a_instance) {
            if (a_instance.ID == self.SourceListID) {
                RuntimeTodoTask.__f_m_source(self) = a_instance;
                return;
            }
            throw new Exception(string.Format("Invalid Source for Task.  Got {0} expected {1}", a_instance.ID, self.SourceListID));
        }

        // The messages print the fields the native code prints (GroupElementID / SourceListID).
        [Restores(T, "SetElement")]
        public static void Task_SetElement(RuntimeTodoTask self, TodoElementBase a_element) {
            if (a_element != null) {
                if (TodoElementBase.__f_m_id(a_element) != self.SourceElementID)
                    throw new Exception(string.Format("Invalid Source for Task.  Got {0} expected {1}", TodoElementBase.__f_m_id(a_element), self.SourceListID));
                RuntimeTodoTask.__f_m_sourceElement(self) = a_element;
                return;
            }
            if (self.SourceElementID != UID.Invalid)
                throw new Exception(string.Format("Sending Null element when UID was {0}", self.GroupElementID));
        }

        [Restores(T, "SetGroup")]
        public static void Task_SetGroup(RuntimeTodoTask self, RuntimeTodoTask_Group a_group) {
            if (a_group != null) {
                if (a_group.ID != self.GroupElementID)
                    throw new Exception(string.Format("Invalid Source for Task.  Got {0} expected {1}", a_group.ID, self.SourceListID));
                RuntimeTodoTask.__f_m_group(self) = a_group;
                return;
            }
            if (self.GroupElementID != UID.Invalid)
                throw new Exception(string.Format("Sending Null group when UID was {0}", self.GroupElementID));
        }

        [Restores(T, "RefreshCompleteState")]
        public static void Task_RefreshCompleteState(RuntimeTodoTask self, out RuntimeTodoTask.EState a_state, out bool a_changed) {
            RuntimeTodoTask.EState previous = self.State;
            a_changed = false;
            a_state = self.State;
            if (self.State != RuntimeTodoTask.EState.InProgress) return;
            TodoElementBase element = RuntimeTodoTask.__f_m_sourceElement(self);
            if ((element != null && element.Ignored) || self.IsComplete) {
                self.State = RuntimeTodoTask.EState.Complete;
                a_state = RuntimeTodoTask.EState.Complete;
                a_changed = previous != self.State;
            }
        }

        [Restores(T, "Equals")]
        public static bool Task_Equals(RuntimeTodoTask self, RuntimeTodoTask other) {
            return self.ID == other.ID;
        }

        [Restores(T, "ContainsTask")]
        public static bool Task_ContainsTask(RuntimeTodoTask self, RuntimeTodoTask a_task) {
            return a_task.Equals(self);
        }

        [Restores(T, "Init")]
        public static void Task_Init(RuntimeTodoTask self, bool a_isLoad) {
            if (!NetworkState.IsHostMachine) return;
            self.InitInternal();
            if (!(self is RuntimeTodoTask_Group)) {
                TodoElementBase element = RuntimeTodoTask.__f_m_sourceElement(self);
                if (element != null && element.Ignored) {
                    self.State = RuntimeTodoTask.EState.Complete;
                    return;
                }
            }
            if (a_isLoad) return;
            if (self.State != RuntimeTodoTask.EState.InProgress) return;
            if (self.IsComplete) self.State = RuntimeTodoTask.EState.Complete;
            if (self.State != RuntimeTodoTask.EState.InProgress) return;
            if (RuntimeTodoTask.__f_m_isRegistered(self)) return;
            RuntimeTodoTask.__f_m_isRegistered(self) = true;
            self.RegisterEventsInternal();
        }

        [Restores(T, "Resume")]
        public static void Task_Resume(RuntimeTodoTask self, TodoList.Instance a_source) {
            if (!NetworkState.IsHostMachine) return;
            if (self.State == RuntimeTodoTask.EState.InProgress) {
                if (self.IsComplete) {
                    TodoElementBase element = RuntimeTodoTask.__f_m_sourceElement(self);
                    self.State = RuntimeTodoTask.EState.Complete;
                    if (element != null) {
                        a_source.SetState(element, TodoList.Instance.EState.Complete);
                    } else if (self.SourceElementID.IsValid()) {
                        string listName = a_source.Source != null ? a_source.Source.name : "Unknown List";
                        Debug.LogException(new Exception(string.Format(
                            "Source Element is Null for {0} ({1}) on {2}, expected element {3}",
                            new object[] { self.ID, self.GetType().Name, listName, self.SourceElementID })));
                    }
                }
                if (self.State == RuntimeTodoTask.EState.InProgress) {
                    self.LoadInternal();
                    TodoElementBase element = RuntimeTodoTask.__f_m_sourceElement(self);
                    if (element != null && a_source.GetState(element) == TodoList.Instance.EState.Active
                        && !RuntimeTodoTask.__f_m_isRegistered(self)) {
                        RuntimeTodoTask.__f_m_isRegistered(self) = true;
                        self.RegisterEventsInternal();
                    }
                }
            }
            self.ResumeInternal(a_source);
        }

        [Restores(T, "ResumeInternal")]
        public static void Task_ResumeInternal(RuntimeTodoTask self, TodoList.Instance a_source) { }

        [Restores(T, "InitInternal")]
        public static void Task_InitInternal(RuntimeTodoTask self) { }

        [Restores(T, "LoadInternal")]
        public static void Task_LoadInternal(RuntimeTodoTask self) { }

        [Restores(T, "RegisterEvents")]
        public static void Task_RegisterEvents(RuntimeTodoTask self) {
            if (RuntimeTodoTask.__f_m_isRegistered(self)) return;
            RuntimeTodoTask.__f_m_isRegistered(self) = true;
            self.RegisterEventsInternal();
        }

        [Restores(T, "DeregisterEvents")]
        public static void Task_DeregisterEvents(RuntimeTodoTask self) {
            if (!RuntimeTodoTask.__f_m_isRegistered(self)) return;
            RuntimeTodoTask.__f_m_isRegistered(self) = false;
            self.DeregisterEventsInternal();
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void Task_RegisterEventsInternal(RuntimeTodoTask self) { }

        [Restores(T, "DeregisterEventsInternal")]
        public static void Task_DeregisterEventsInternal(RuntimeTodoTask self) { }

        [Restores(T, "Dispose")]
        public static void Task_Dispose(RuntimeTodoTask self) {
            if (!NetworkState.IsHostMachine) return;
            if (RuntimeTodoTask.__f_m_isRegistered(self)) {
                RuntimeTodoTask.__f_m_isRegistered(self) = false;
                self.DeregisterEventsInternal();
            }
            self.DisposeInternal();
        }

        [Restores(T, "DisposeInternal")]
        public static void Task_DisposeInternal(RuntimeTodoTask self) { }

        // Stops listening once the task is complete (or its element ignored), then tells the list.
        [Restores(T, "TriggerTaskUpdate")]
        public static void Task_TriggerTaskUpdate(RuntimeTodoTask self) {
            if (!NetworkState.IsHostMachine) return;
            bool done = self.IsComplete;
            if (!done) {
                TodoElementBase element = RuntimeTodoTask.__f_m_sourceElement(self);
                done = element != null && element.Ignored;
            }
            if (done && RuntimeTodoTask.__f_m_isRegistered(self)) {
                RuntimeTodoTask.__f_m_isRegistered(self) = false;
                self.DeregisterEventsInternal();
            }
            RuntimeTodoTask.__f_m_source(self).TriggerTaskUpdate(self, false);
        }

        // ---------------------------------------------------------------- RuntimeTodoTask_Group

        [Restores(G, ".ctor")]
        public static void Group_ctor(RuntimeTodoTask_Group self) {
            RuntimeTodoTask_Group.__f_m_tasks(self) = new List<RuntimeTodoTask>();
        }

        [Restores(G, ".ctor")]
        public static void Group_ctor3(RuntimeTodoTask_Group self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoList.Instance a_sourceList) {
            RuntimeTodoTask_Group.__f_m_tasks(self) = new List<RuntimeTodoTask>();
            BaseCtor3(self, a_group, a_title, a_sourceList);
        }

        [Restores(G, ".ctor")]
        public static void Group_ctor4(RuntimeTodoTask_Group self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoList.Instance a_sourceList, TodoElementBase a_sourceElement) {
            RuntimeTodoTask_Group.__f_m_tasks(self) = new List<RuntimeTodoTask>();
            BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
        }

        [Restores(G, "AddTask")]
        public static void Group_AddTask(RuntimeTodoTask_Group self, RuntimeTodoTask a_task) {
            RuntimeTodoTask_Group.__f_m_tasks(self).Add(a_task);
        }

        [Restores(G, "ContainsTask")]
        public static bool Group_ContainsTask(RuntimeTodoTask_Group self, RuntimeTodoTask a_task) {
            if (self.__base_ContainsTask(a_task)) return true;
            foreach (RuntimeTodoTask task in RuntimeTodoTask_Group.__f_m_tasks(self)) {
                if (task.ContainsTask(a_task)) return true;
            }
            return false;
        }

        // An empty group is not complete; otherwise every child must be in the Complete state.
        [Restores(G, "get_IsComplete")]
        public static bool Group_get_IsComplete(RuntimeTodoTask_Group self) {
            List<RuntimeTodoTask> tasks = RuntimeTodoTask_Group.__f_m_tasks(self);
            if (tasks.Count == 0) return false;
            foreach (RuntimeTodoTask task in tasks) {
                if (task.State != RuntimeTodoTask.EState.Complete) return false;
            }
            return true;
        }

        [Restores(G, "DisposeInternal")]
        public static void Group_DisposeInternal(RuntimeTodoTask_Group self) {
            foreach (RuntimeTodoTask task in RuntimeTodoTask_Group.__f_m_tasks(self)) task.Dispose();
        }

        [Restores(G, "ResumeInternal")]
        public static void Group_ResumeInternal(RuntimeTodoTask_Group self, TodoList.Instance a_source) {
            foreach (RuntimeTodoTask task in RuntimeTodoTask_Group.__f_m_tasks(self)) task.Resume(a_source);
        }

        // ---------------------------------------------------------------- RuntimeTodoTask_RootGroup

        // The placeholder chains to RuntimeTodoTask_Group(), which creates the task list.
        [Restores(R, ".ctor")]
        public static void Root_ctor(RuntimeTodoTask_RootGroup self) { }

        [Restores(R, ".ctor")]
        public static void Root_ctor3(RuntimeTodoTask_RootGroup self, RuntimeTodoTask_Group a_group, LocalizedString a_title,
            TodoList.Instance a_sourceList) {
            RuntimeTodoTask_Group.__f_m_tasks(self) = new List<RuntimeTodoTask>();
            BaseCtor3(self, a_group, a_title, a_sourceList);
        }

        [Restores(R, "CreateEmpty")]
        public static RuntimeTodoTask_RootGroup Root_CreateEmpty() {
            return new RuntimeTodoTask_RootGroup(null, LocalizedString.Empty, null);
        }

        // ---------------------------------------------------------------- leaf outside the area

        // TodoElement_Generated_ConstructBuilding.IsConstruction: every item task asks it whether its
        // list belongs to a construction site (the list owner then has a construction component).
        [Restores("Core.Todo.Elements.TodoElement_Generated_ConstructBuilding", "IsConstruction")]
        public static bool ConstructBuilding_IsConstruction(RuntimeTodoTask a_task, out ConstructionActorType.Component a_component) {
            if (RuntimeTodoTask.__f_m_sourceElement(a_task) is TodoElement_Generated_ConstructBuilding
                && ConstructionActorType.Component.Components.TryGet(RuntimeTodoTask.__f_m_source(a_task).Owner, out a_component)) {
                return true;
            }
            a_component = default;
            return false;
        }

        // ActorType.DisplayNameWithIcon: "Common/NameWithIcon" with {0} = icon name, {1} = display name.
        // The item tasks put it into their text.
        [Restores("Core.Actors.ActorType", "get_DisplayNameWithIcon")]
        public static LocalizedString ActorType_get_DisplayNameWithIcon(ActorType self) {
            LocalizedString text = new LocalizedString("Common/NameWithIcon");
            text.AddParameter("0", self.IconName);
            text.AddParameter("1", self.m_displayName);
            return text;
        }
    }
}
