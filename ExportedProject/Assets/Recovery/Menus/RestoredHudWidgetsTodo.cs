using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Audio;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Todo;
using Core.Todo.Tasks;
using Core.UI.Visuals.Todo;
using Core.Utils;
using DG.Tweening;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // HUD todo list (ISIL Core/UI/Visuals/Todo/UIV_Todo*.txt):
    // - UIV_Todo: one pooled UIV_TodoList per active TodoList.Instance of the owning (primary) player, stacked vertically.
    // - UIV_TodoList: a list (root group of an instance) or a nested group; holds ITodoTaskVisual children.
    // - UIV_TodoListItem: one task row with its tick sprite and completion animation.
    public static class RestoredHudWidgetsTodo {
        const string TD = "Core.UI.Visuals.Todo.UIV_Todo";
        const string TL = "Core.UI.Visuals.Todo.UIV_TodoList";
        const string TI = "Core.UI.Visuals.Todo.UIV_TodoListItem";

        // ---------------- UIV_Todo ----------------
        // Fields: 0x78 m_todoListPrefab, 0x80 m_todoGroupPrefab, 0x88 m_todoListItemPrefab, 0x90 m_listContainer,
        // 0x98 m_listOrder, 0xA0 m_activeLists.

        [Restores(TD, ".ctor")]
        public static void Todo_Ctor(UIV_Todo self) {
            self.m_listOrder = new List<TodoList.Instance>();
            self.m_activeLists = new Dictionary<TodoList.Instance, UIV_TodoList>();
        }

        [Restores(TD, "GetList")]
        public static UIV_TodoList Todo_GetList(UIV_Todo self, RectTransform a_container) =>
            self.m_parent.CreatePooledChild(self.m_todoListPrefab, (Transform)a_container);

        [Restores(TD, "ReturnList")]
        public static void Todo_ReturnList(UIV_Todo self, UIV_TodoList a_list) =>
            self.m_parent.ReturnPooledChild(self.m_todoListPrefab, a_list);

        [Restores(TD, "GetGroup")]
        public static UIV_TodoList Todo_GetGroup(UIV_Todo self, RectTransform a_container) =>
            self.m_parent.CreatePooledChild(self.m_todoGroupPrefab, (Transform)a_container);

        [Restores(TD, "ReturnGroup")]
        public static void Todo_ReturnGroup(UIV_Todo self, UIV_TodoList a_list) =>
            self.m_parent.ReturnPooledChild(self.m_todoGroupPrefab, a_list);

        [Restores(TD, "GetItem")]
        public static UIV_TodoListItem Todo_GetItem(UIV_Todo self, RectTransform a_container) =>
            self.m_parent.CreatePooledChild(self.m_todoListItemPrefab, (Transform)a_container);

        [Restores(TD, "ReturnItem")]
        public static void Todo_ReturnItem(UIV_Todo self, UIV_TodoListItem a_list) =>
            self.m_parent.ReturnPooledChild(self.m_todoListItemPrefab, a_list);

        // Native inlines UIVisualBase.OnActivateInternal, then subscribes to the three TodoManager callbacks here
        // (they are removed in DeregisterEventsInternal, not in OnDeactivateInternal).
        [Restores(TD, "OnActivateInternal")]
        public static void Todo_OnActivateInternal(UIV_Todo self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.AddAllLists();
            SingletonManager<TodoManager>.Instance.OnListCreated.AddListener(new Action<TodoList.Instance>(self.HandleOnListCreated));
            SingletonManager<TodoManager>.Instance.OnListComplete.AddListener(new Action<TodoList.Instance>(self.HandleOnListComplete));
            SingletonManager<TodoManager>.Instance.OnListRemoved.AddListener(new Action<TodoList.Instance>(self.HandleOnListComplete));
        }

        [Restores(TD, "OnDeactivateInternal")]
        public static void Todo_OnDeactivateInternal(UIV_Todo self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            for (int i = self.m_listOrder.Count - 1; i >= 0; i--) self.RemoveList(self.m_listOrder[i]);
        }

        [Restores(TD, "RegisterEventsInternal")]
        public static void Todo_RegisterEventsInternal(UIV_Todo self) {
            SingletonManager<ActorManager>.Instance.m_components.Events.AddEventListener<TodoPinModule.Component>(
                self.OwnerActorId, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPinStateChange));
        }

        [Restores(TD, "DeregisterEventsInternal")]
        public static void Todo_DeregisterEventsInternal(UIV_Todo self) {
            SingletonManager<TodoManager>.Instance.OnListCreated.RemoveListener(new Action<TodoList.Instance>(self.HandleOnListCreated));
            SingletonManager<TodoManager>.Instance.OnListComplete.RemoveListener(new Action<TodoList.Instance>(self.HandleOnListComplete));
            SingletonManager<TodoManager>.Instance.OnListRemoved.RemoveListener(new Action<TodoList.Instance>(self.HandleOnListComplete));
            SingletonManager<ActorManager>.Instance.m_components.Events.RemoveEventListener<TodoPinModule.Component>(
                self.OwnerActorId, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPinStateChange));
        }

        [Restores(TD, "HandleOnListCreated")]
        public static void Todo_HandleOnListCreated(UIV_Todo self, TodoList.Instance a_obj) => self.CreateNewList(a_obj, true);

        [Restores(TD, "HandleOnListComplete")]
        public static void Todo_HandleOnListComplete(UIV_Todo self, TodoList.Instance a_obj) => self.RemoveList(a_obj);

        [Restores(TD, "EVENT_OnPinStateChange")]
        public static void Todo_EVENT_OnPinStateChange(UIV_Todo self, int a_actorId) => self.RefreshListVisibility();

        [Restores(TD, "AddAllLists")]
        public static void Todo_AddAllLists(UIV_Todo self) {
            foreach (TodoList.Instance instance in SingletonManager<TodoManager>.Instance.m_activeTodoLists)
                self.CreateNewList(instance, false);
        }

        [Restores(TD, "SeenCompleteSequence")]
        public static void Todo_SeenCompleteSequence(UIV_Todo self, UIV_TodoList a_list) => self.RefreshPositions(true);

        [Restores(TD, "RemoveAllLists")]
        public static void Todo_RemoveAllLists(UIV_Todo self) {
            for (int i = self.m_listOrder.Count - 1; i >= 0; i--) self.RemoveList(self.m_listOrder[i]);
        }

        [Restores(TD, "EVENT_OnRepositionRequired")]
        public static void Todo_EVENT_OnRepositionRequired(UIV_Todo self) => self.RefreshPositions(true);

        // a_checkForComplete is not read by the native code. IsHidden is inlined.
        [Restores(TD, "CreateNewList")]
        public static void Todo_CreateNewList(UIV_Todo self, TodoList.Instance a_instance, bool a_checkForComplete) {
            if (self.m_activeLists.ContainsKey(a_instance)) return;
            if (self.OwnerPlayerId != ELocalPlayerId.Primary) return;
            if (TodoPinModule.Component.IsHidden(self.OwnerActorId, a_instance.Source)) return;
            UIV_TodoList list = self.m_parent.CreatePooledChild(self.m_todoListPrefab, (Transform)self.m_listContainer);
            self.m_activeLists[a_instance] = list;
            self.m_listOrder.Add(a_instance);
            list.RepositionRequired.AddListener(new Action(self.EVENT_OnRepositionRequired));
            list.Bind(self, a_instance);
            self.RefreshPositions(false);
        }

        [Restores(TD, "RemoveList")]
        public static void Todo_RemoveList(UIV_Todo self, TodoList.Instance a_instance) {
            if (!self.m_activeLists.TryGetValue(a_instance, out UIV_TodoList list)) return;
            self.m_parent.ReturnPooledChild(self.m_todoListPrefab, list);
            self.m_activeLists.Remove(a_instance);
            self.m_listOrder.Remove(a_instance);
            self.RefreshPositions(true);
        }

        // Only the primary local player's HUD shows todo lists.
        [Restores(TD, "IsHidden")]
        public static bool Todo_IsHidden(UIV_Todo self, TodoList.Instance a_list) {
            if (self.OwnerPlayerId != ELocalPlayerId.Primary) return true;
            return TodoPinModule.Component.IsHidden(self.OwnerActorId, a_list.Source);
        }

        // Re-adds every list that is not hidden, then drops the shown ones the pin component now hides.
        [Restores(TD, "RefreshListVisibility")]
        public static void Todo_RefreshListVisibility(UIV_Todo self) {
            TodoPinModule.Component pins = TodoPinModule.Component.Components.Get(self.OwnerActorId);
            using (ThreadSafeListPool<TodoList.Instance>.Get(out List<TodoList.Instance> toRemove)) {
                self.AddAllLists();
                HashSet<TodoList> hidden = TodoPinModule.Component.__f_m_hiddenTodoLists(ref pins);   // inlined Component.IsHidden
                foreach (TodoList.Instance instance in self.m_activeLists.Keys)
                    if (hidden != null && hidden.Contains(instance.Source)) toRemove.Add(instance);
                foreach (TodoList.Instance instance in toRemove) self.RemoveList(instance);
            }
        }

        [Restores(TD, "DoRefresh")]
        public static void Todo_DoRefresh(UIV_Todo self) => self.RefreshPositions(false);

        // Lists whose bound group is complete slide out to x = 1000 over 0.3 s; the others stack downwards, 60 units apart.
        [Restores(TD, "RefreshPositions")]
        public static void Todo_RefreshPositions(UIV_Todo self, bool a_lerp) {
            float position = 0f;
            for (int i = 0; i < self.m_listOrder.Count; i++) {
                UIV_TodoList list = self.m_activeLists[self.m_listOrder[i]];
                if (list.m_group != null && list.m_group.State == RuntimeTodoTask.EState.Complete) {
                    list.RectTransform.DOAnchorPosX(1000f, 0.3f, false);
                } else {
                    list.SetPosition(ref position, a_lerp);
                    position = 0f - (Mathf.Abs(position) + 60f);
                }
            }
        }

        // ---------------- UIV_TodoList ----------------
        // Fields: 0x78 m_title, 0x80 m_groupContainer, 0x88 m_hideItemsIfPossible, 0x90 m_items, 0x98 m_mode, 0xA0 m_todo,
        // 0xA8 m_instance, 0xB0 m_group, 0xB8 RepositionRequired.
        // ITodoTaskVisual slots: 0 get_Task, 1 Bind, 2 SetPosition, 3 Refresh, 4 MarkAsComplete.
        // ITodoUIVPrefabSource slots: 0 ReturnItem, 1 ReturnGroup, 2 GetItem, 3 GetGroup.

        [Restores(TL, ".ctor")]
        public static void List_Ctor(UIV_TodoList self) {
            self.m_items = new List<ITodoTaskVisual>();
            self.RepositionRequired = new Callback();
        }

        [Restores(TL, "get_Task")]
        public static RuntimeTodoTask List_get_Task(UIV_TodoList self) => self.m_group;

        [Restores(TL, "OnReturnToPoolInternal")]
        public static void List_OnReturnToPoolInternal(UIV_TodoList self) {
            self.__base_OnReturnToPoolInternal();
            self.RepositionRequired.Clear();
            self.Clear();
        }

        [Restores(TL, "Clear")]
        public static void List_Clear(UIV_TodoList self) {
            foreach (ITodoTaskVisual visual in self.m_items) {
                if (visual is UIV_TodoListItem item) self.m_todo.ReturnItem(item);
                else if (visual is UIV_TodoList group) self.m_todo.ReturnGroup(group);
            }
            if (self.m_instance != null)
                self.m_instance.OnTaskUpdated.RemoveListener(new Action<TodoList.Instance, RuntimeTodoTask>(self.HandleOnTaskUpdated));
            self.m_group = null;
            self.m_todo = null;
            self.m_instance = null;
            self.m_items.Clear();
        }

        [Restores(TL, "Refresh")]
        public static void List_Refresh(UIV_TodoList self) {
            switch (self.m_mode) {
                case UIV_TodoList.EMode.List:
                    self.m_title.Set(self.m_instance.Source.m_title);
                    break;
                case UIV_TodoList.EMode.Group:
                    self.m_title.Set(self.m_group.GetText());
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(TL, "MarkAsComplete")]
        public static void List_MarkAsComplete(UIV_TodoList self) { }

        [Restores(TL, "Bind")]
        public static void List_BindGroup(UIV_TodoList self, ITodoUIVPrefabSource a_todo, RuntimeTodoTask a_task, TodoList.Instance a_instance) {
            self.m_todo = a_todo;
            self.m_group = a_task as RuntimeTodoTask_Group;
            self.m_instance = a_instance;
            self.m_mode = UIV_TodoList.EMode.Group;
            self.Generate();
            self.Refresh();
        }

        [Restores(TL, "Bind")]
        public static void List_BindList(UIV_TodoList self, ITodoUIVPrefabSource a_todo, TodoList.Instance a_instance) {
            self.m_todo = a_todo;
            self.m_instance = a_instance;
            self.m_instance.OnTaskUpdated.AddListener(new Action<TodoList.Instance, RuntimeTodoTask>(self.HandleOnTaskUpdated));
            self.m_mode = UIV_TodoList.EMode.List;
            self.Generate();
            self.Refresh();
        }

        [Restores(TL, "HandleOnTaskUpdated")]
        public static void List_HandleOnTaskUpdated(UIV_TodoList self, TodoList.Instance a_todoList, RuntimeTodoTask a_task) {
            if (!self.IsActive()) return;
            if (!self.TryFindTask(a_task, out ITodoTaskVisual visual)) return;
            visual.Refresh();
            if (a_task.State == RuntimeTodoTask.EState.Complete) visual.MarkAsComplete();
        }

        // Depth-first search through nested groups.
        [Restores(TL, "TryFindTask")]
        public static bool List_TryFindTask(UIV_TodoList self, RuntimeTodoTask a_task, out ITodoTaskVisual a_visual) {
            foreach (ITodoTaskVisual visual in self.m_items) {
                if (visual.Task.Equals(a_task)) {
                    a_visual = visual;
                    return true;
                }
                if (visual is UIV_TodoList group && group.TryFindTask(a_task, out a_visual)) return true;
            }
            a_visual = null;
            return false;
        }

        [Restores(TL, "OnTakenFromPoolInternal")]
        public static void List_OnTakenFromPoolInternal(UIV_TodoList self) => self.RectTransform.anchoredPosition = Vector2.zero;

        // Places this list at y = a_position (tweened over 0.3 s when lerping), lays its children out below each other and
        // moves a_position down by this list's own height plus the height its children used. Completed nested groups slide
        // out to x = 1000 instead of taking part in the layout.
        [Restores(TL, "SetPosition")]
        public static void List_SetPosition(UIV_TodoList self, ref float a_position, bool a_lerp) {
            if (!a_lerp) self.RectTransform.anchoredPosition = new Vector2(0f, a_position);
            else self.RectTransform.DOAnchorPosY(a_position, 0.3f, false);
            float childPosition = 0f;
            foreach (ITodoTaskVisual visual in self.m_items) {
                if (visual is UIV_TodoList group && visual.Task.State == RuntimeTodoTask.EState.Complete) {
                    RectTransform rect = group.RectTransform;
                    if (!a_lerp) rect.anchoredPosition = new Vector2(1000f, self.RectTransform.anchoredPosition.y);
                    else rect.DOAnchorPosX(1000f, 0.3f, false);
                } else {
                    visual.SetPosition(ref childPosition, a_lerp);
                }
            }
            a_position -= self.RectTransform.rect.height + Mathf.Abs(childPosition);
        }

        // With m_hideItemsIfPossible, completed plain tasks of a list that hides items on completion get no row.
        [Restores(TL, "Generate")]
        public static void List_Generate(UIV_TodoList self) {
            RuntimeTodoTask_Group group;
            switch (self.m_mode) {
                case UIV_TodoList.EMode.List: group = TodoList.Instance.__f_m_rootGroup(self.m_instance); break;
                case UIV_TodoList.EMode.Group: group = self.m_group; break;
                default: throw new ArgumentOutOfRangeException();
            }
            foreach (RuntimeTodoTask task in RuntimeTodoTask_Group.__f_m_tasks(group)) {
                if (self.m_hideItemsIfPossible && !(task is RuntimeTodoTask_Group)
                    && RuntimeTodoTask.__f_m_source(group).Source.m_hideItemsOnComplete && task.State == RuntimeTodoTask.EState.Complete) continue;
                self.TryGenerate(task);
            }
        }

        [Restores(TL, "TryGetVisual")]
        public static bool List_TryGetVisual(UIV_TodoList self, RuntimeTodoTask a_task, out ITodoTaskVisual a_visual) {
            foreach (ITodoTaskVisual visual in self.m_items) {
                if (visual.Task.Equals(a_task)) {
                    a_visual = visual;
                    return true;
                }
            }
            a_visual = null;
            return false;
        }

        [Restores(TL, "TryGenerate")]
        public static void List_TryGenerate(UIV_TodoList self, RuntimeTodoTask a_task) {
            if (self.TryGetVisual(a_task, out ITodoTaskVisual _)) return;
            ITodoTaskVisual visual;
            if (a_task is RuntimeTodoTask_Group) visual = self.m_todo.GetGroup(self.m_groupContainer);
            else visual = self.m_todo.GetItem(self.m_groupContainer);
            if (visual is UIV_TodoListItem item)
                item.OnCompleteSequenceComplete.AddListener(new Action<UIV_TodoListItem>(self.EVENT_OnCompleteSequenceComplete));
            visual.Bind(self.m_todo, a_task, self.m_instance);
            self.m_items.Add(visual);
        }

        // After a row's tick animation: lists that hide completed items return the row to the pool and ask for a re-layout.
        [Restores(TL, "EVENT_OnCompleteSequenceComplete")]
        public static void List_EVENT_OnCompleteSequenceComplete(UIV_TodoList self, UIV_TodoListItem a_item) {
            if (!self.m_hideItemsIfPossible) return;
            if (!self.m_instance.Source.m_hideItemsOnComplete) return;
            bool removed = false;
            for (int i = self.m_items.Count - 1; i >= 0; i--) {
                if (self.m_items[i] is UIV_TodoListItem item && item == a_item) {
                    self.m_todo.ReturnItem(item);
                    self.m_items.RemoveAt(i);
                    removed = true;
                }
            }
            if (removed && self.RepositionRequired != null) self.RepositionRequired.Invoke();
        }

        // ---------------- UIV_TodoListItem ----------------
        // Fields: 0x78 m_text, 0x80 m_sprite, 0x88 m_animator, 0x90 m_onCompleteSound, 0x98 m_task, 0xA0 m_todo,
        // 0xA8 m_rootInstance, 0xB0 m_completeSequencePlaying, 0xB8 OnCompleteSequenceComplete.

        [Restores(TI, ".ctor")]
        public static void Item_Ctor(UIV_TodoListItem self) => self.OnCompleteSequenceComplete = new Callback<UIV_TodoListItem>();

        // Resets the tick animation to its first frame (Rewind / Play / Sample / Stop). m_todo is kept.
        [Restores(TI, "OnReturnToPoolInternal")]
        public static void Item_OnReturnToPoolInternal(UIV_TodoListItem self) {
            self.__base_OnReturnToPoolInternal();
            self.OnCompleteSequenceComplete.Clear();
            self.m_rootInstance = null;
            self.m_task = null;
            self.m_sprite.gameObject.SetActive(false);
            self.m_completeSequencePlaying = false;
            if (self.m_animator != null && self.m_animator.clip != null) {
                self.m_animator.Rewind();
                self.m_animator.Play();
                self.m_animator.Sample();
                self.m_animator.Stop();
            }
        }

        [Restores(TI, "Bind")]
        public static void Item_Bind(UIV_TodoListItem self, ITodoUIVPrefabSource a_todo, RuntimeTodoTask a_task, TodoList.Instance a_rootItem) {
            self.m_todo = a_todo;
            self.m_task = a_task;
            self.m_rootInstance = a_rootItem;
            self.Refresh();
        }

        // a_lerp is not used: rows always snap.
        [Restores(TI, "SetPosition")]
        public static void Item_SetPosition(UIV_TodoListItem self, ref float a_position, bool a_lerp) {
            self.RectTransform.anchoredPosition = new Vector2(0f, a_position);
            a_position -= self.RectTransform.rect.height;
        }

        // Both native branches activate the tick sprite (the second one only while no completion animation is running).
        [Restores(TI, "Refresh")]
        public static void Item_Refresh(UIV_TodoListItem self) {
            self.m_text.Set(self.m_task.GetText());
            if (self.m_task.State == RuntimeTodoTask.EState.Complete) self.m_sprite.gameObject.SetActive(true);
            if (!self.m_completeSequencePlaying && self.m_task.State == RuntimeTodoTask.EState.Complete)
                self.m_sprite.gameObject.SetActive(true);
        }

        [Restores(TI, "MarkAsComplete")]
        public static void Item_MarkAsComplete(UIV_TodoListItem self) {
            if (self.m_completeSequencePlaying) return;
            self.m_completeSequencePlaying = true;
            self.m_animator.Play();
            SingletonManager<AudioManager>.Instance.PlaySoundGlobal(self.m_onCompleteSound, true, false);
        }

        // Native does not call the base update.
        [Restores(TI, "DoUpdateInternal")]
        public static void Item_DoUpdateInternal(UIV_TodoListItem self, float a_deltaTime) {
            if (!self.m_completeSequencePlaying) return;
            if (self.m_animator.isPlaying) return;
            self.m_completeSequencePlaying = false;
            if (self.OnCompleteSequenceComplete != null) self.OnCompleteSequenceComplete.Invoke(self);
        }

        // ---------------- TodoPinModule.Component (leaf used by UIV_Todo) ----------------
        // Field: 0x8 m_hiddenTodoLists. An actor without the pin component hides every list.
        [Restores("Core.Todo.TodoPinModule/Component", "IsHidden", IsStatic = true)]
        public static bool Pin_IsHiddenStatic(int a_actorId, TodoList a_list) {
            if (!TodoPinModule.Component.Components.TryGet(a_actorId, out TodoPinModule.Component pins)) return true;
            HashSet<TodoList> hidden = TodoPinModule.Component.__f_m_hiddenTodoLists(ref pins);
            return hidden != null && hidden.Contains(a_list);
        }

        [Restores("Core.Todo.TodoPinModule/Component", "IsHidden", IsStatic = false)]
        public static bool Pin_IsHidden(ref TodoPinModule.Component self, TodoList a_todoList) {
            HashSet<TodoList> hidden = TodoPinModule.Component.__f_m_hiddenTodoLists(ref self);
            return hidden != null && hidden.Contains(a_todoList);
        }

        // ---------------- UIV_FakeTodoListItem ----------------
        [Restores("Core.UI.Visuals.Todo.UIV_FakeTodoListItem", ".ctor")]
        public static void FakeItem_Ctor(UIV_FakeTodoListItem self) { }
    }
}
