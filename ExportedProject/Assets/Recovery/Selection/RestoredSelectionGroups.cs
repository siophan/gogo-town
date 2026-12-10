using System.Collections.Generic;
using Core.Debugging;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using Core.UISelection;
using Core.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace GGT.Recovery.Selection {
    // Core.UISelection.UISelectionGroup* (a remembered selection inside one container or list) and
    // the UIC_SelectionGroup component, translated from native code
    // (Recovery/isil-annotated/UISelectionGroup*.txt, UIC_SelectionGroup.txt).
    //
    // Constructors: the placeholder constructors chain to their base with default arguments, so a
    // base-level helper never sees the real ones. Every level therefore redoes the base work with
    // the arguments it was given; the most derived helper runs last and wins.
    public static class RestoredSelectionGroups {
        static SelectionManager Manager => SingletonManager<SelectionManager>.Instance;

        static void CtorBase(UISelectionGroupBase self, ELocalPlayerId a_playerId, bool a_registerEvents) {
            if (self.OnSelectionChanged == null) self.OnSelectionChanged = new Callback<GameObject>();
            self.m_playerId = a_playerId;
            self.Refresh();
            if (a_registerEvents) self.RegisterEvents(true);
        }

        // ---------------------------------------------------------------- UISelectionGroupBase

        // Abstract type: only reached through a derived placeholder constructor, i.e. with default
        // arguments. Refresh()/RegisterEvents() are left to the derived helpers (see above).
        [Restores("Core.UISelection.UISelectionGroupBase", ".ctor")]
        public static void BaseCtor(UISelectionGroupBase self, ELocalPlayerId a_playerId, bool a_registerEvents) {
            self.OnSelectionChanged = new Callback<GameObject>();
            self.m_playerId = a_playerId;
        }

        // NOT RESTORED: Finalize() (native: DeregisterEvents()). It would touch SelectionManager
        // from the finalizer thread, which the Editor does not tolerate.

        [Restores("Core.UISelection.UISelectionGroupBase", "get_PrevSelectedObject")]
        public static GameObject get_PrevSelectedObject(UISelectionGroupBase self) => self.m_prevSelectedObject;

        [Restores("Core.UISelection.UISelectionGroupBase", "set_PrevSelectedObject")]
        public static void set_PrevSelectedObject(UISelectionGroupBase self, GameObject value) {
            if (self.m_prevSelectedObject == value) return;
            var old = self.m_prevSelectedObject;
            self.m_prevSelectedObject = value;
            self.OnSelectedObjectChanged(old, self.m_prevSelectedObject);
        }

        // True while the remembered object is what the player currently has selected.
        [Restores("Core.UISelection.UISelectionGroupBase", "get_IsActive")]
        public static bool get_IsActive(UISelectionGroupBase self) {
            if (self.m_prevSelectedObject == null) return false;
            return Manager.Get(self.m_playerId).CurrentSelectedObject == self.m_prevSelectedObject;
        }

        [Restores("Core.UISelection.UISelectionGroupBase", "OnSelectedObjectChanged")]
        public static void OnSelectedObjectChanged(UISelectionGroupBase self, GameObject a_old, GameObject a_new) { }

        [Restores("Core.UISelection.UISelectionGroupBase", "RegisterEvents")]
        public static void RegisterEvents(UISelectionGroupBase self, bool a_clearPrevSelected) {
            if (self.m_registered) return;
            if (a_clearPrevSelected) self.m_prevSelectedObject = null;
            self.m_registered = true;
            Manager.OnSelectionChanged.AddListener(self.EVENT_OnSelectionChanged);
        }

        [Restores("Core.UISelection.UISelectionGroupBase", "DeregisterEvents")]
        public static void DeregisterEvents(UISelectionGroupBase self) {
            if (!self.m_registered) return;
            self.m_registered = false;
            Manager.OnSelectionChanged.RemoveListener(self.EVENT_OnSelectionChanged);
        }

        // Adopt the player's current selection if it belongs to this group.
        [Restores("Core.UISelection.UISelectionGroupBase", "Refresh")]
        public static void Refresh(UISelectionGroupBase self) {
            if (Manager == null) return;
            var current = Manager.Get(self.m_playerId).CurrentSelectedObject;
            if (current != null && self.IsPartOfGroup(current)) self.PrevSelectedObject = current;
        }

        [Restores("Core.UISelection.UISelectionGroupBase", "EVENT_OnSelectionChanged")]
        public static void EVENT_OnSelectionChanged(UISelectionGroupBase self, ELocalPlayerId a_playerId, GameObject a_old, GameObject a_new) {
            if (a_playerId != self.m_playerId) return;
            if (a_new == null) return;
            if (!self.IsPartOfGroup(a_new)) return;
            self.PrevSelectedObject = a_new;
            self.OnSelectionChanged?.Invoke(self.m_prevSelectedObject);
        }

        [Restores("Core.UISelection.UISelectionGroupBase", "ResumeSelection")]
        public static void ResumeSelection(UISelectionGroupBase self, GameObject a_obj) {
            if (self.m_prevSelectedObject == a_obj) { self.ResumeSelection(); return; }
            if (!self.IsPartOfGroup(a_obj)) {
                Log.Error((object)string.Format("{0} is not a child of this container and cannot be selected here", a_obj), (Object)null);
                return;
            }
            Manager.Get(self.m_playerId).SetSelectedObject(a_obj, true);
        }

        [Restores("Core.UISelection.UISelectionGroupBase", "ClearPrevious")]
        public static void ClearPrevious(UISelectionGroupBase self) => self.PrevSelectedObject = null;

        [Restores("Core.UISelection.UISelectionGroupBase", "ClearPreviousKeepingData")]
        public static void ClearPreviousKeepingData(UISelectionGroupBase self) => self.m_prevSelectedObject = null;

        // Reselect the remembered object, or the first selectable of the group.
        [Restores("Core.UISelection.UISelectionGroupBase", "ResumeSelection")]
        public static void ResumeSelection(UISelectionGroupBase self) {
            if (GameManager.__bf_IsQuitting()) return;
            if (self.m_prevSelectedObject != null && !self.m_prevSelectedObject.activeSelf) self.ClearPreviousKeepingData();
            GameObject target;
            if (self.m_prevSelectedObject != null) target = self.m_prevSelectedObject;
            else {
                target = self.GetFirstSelectable();
                if (target == null) Log.Error((object)"Unable to find selectable in selection group", (Object)null);
            }
            Manager.Get(self.m_playerId).SetSelectedObject(target, true);
        }

        // ---------------------------------------------------------------- UISelectionGroup

        [Restores("Core.UISelection.UISelectionGroup", ".ctor")]
        public static void GroupCtor(UISelectionGroup self, ELocalPlayerId a_playerId, RectTransform a_container, bool a_registerEvents) {
            CtorBase(self, a_playerId, a_registerEvents);
            self.Container = a_container;
        }

        [Restores("Core.UISelection.UISelectionGroup", "IsPartOfGroup")]
        public static bool IsPartOfGroup(UISelectionGroup self, GameObject a_obj) {
            if (self.Container == null || a_obj == null) return false;
            return a_obj.transform.IsChildOf(self.Container);
        }

        [Restores("Core.UISelection.UISelectionGroup", "GetFirstSelectable")]
        public static GameObject GetFirstSelectable(UISelectionGroup self) {
            var selectable = self.Container.GetComponentInChildren<Selectable>();
            return selectable != null ? selectable.gameObject : null;
        }

        // ---------------------------------------------------------------- UISelectionGroup<T>

        [Restores("Core.UISelection.UISelectionGroup`1", ".ctor")]
        public static void Group1Ctor<T>(UISelectionGroup<T> self, ELocalPlayerId a_playerId, RectTransform a_container, bool a_registerEvents,
                UISelectionGroup<T>.ObjectToTDelegate a_delegate) where T : MonoBehaviour {
            CtorBase(self, a_playerId, a_registerEvents);
            self.Container = a_container;
            self.m_delegate = a_delegate;
        }

        [Restores("Core.UISelection.UISelectionGroup`1", "get_PrevSelectedT")]
        public static T get_PrevSelectedT<T>(UISelectionGroup<T> self) where T : MonoBehaviour {
            if (self.m_prevSelectedObject == null) return null;
            if (self.m_delegate != null) return self.m_delegate(self.m_prevSelectedObject);
            return self.m_prevSelectedObject.GetComponent<T>();
        }

        // ---------------------------------------------------------------- UISelectionGroup<TVisual, TData>

        [Restores("Core.UISelection.UISelectionGroup`2", ".ctor")]
        public static void Group2Ctor<TVisual, TData>(UISelectionGroup<TVisual, TData> self, ELocalPlayerId a_playerId, RectTransform a_container,
                UISelectionGroup<TVisual, TData>.GetDataDelegate a_getDataDelegate, bool a_registerEvents,
                UISelectionGroup<TVisual>.ObjectToTDelegate a_delegate) where TVisual : MonoBehaviour where TData : class {
            CtorBase(self, a_playerId, a_registerEvents);
            self.Container = a_container;
            self.m_delegate = a_delegate;
            self.m_getDataDelegate = a_getDataDelegate;
        }

        [Restores("Core.UISelection.UISelectionGroup`2", "get_SelectedData")]
        public static TData get_SelectedData<TVisual, TData>(UISelectionGroup<TVisual, TData> self) where TVisual : MonoBehaviour where TData : class =>
            self.m_selectedData;

        [Restores("Core.UISelection.UISelectionGroup`2", "SetSelectedData")]
        public static void SetSelectedData<TVisual, TData>(UISelectionGroup<TVisual, TData> self, TData a_data) where TVisual : MonoBehaviour where TData : class =>
            self.m_selectedData = a_data;

        [Restores("Core.UISelection.UISelectionGroup`2", "ClearAll")]
        public static void ClearAll<TVisual, TData>(UISelectionGroup<TVisual, TData> self) where TVisual : MonoBehaviour where TData : class {
            self.m_selectedData = null;
            self.PrevSelectedObject = null;
        }

        // Remember the data behind the selected visual so it can be found again after a rebuild.
        [Restores("Core.UISelection.UISelectionGroup`2", "OnSelectedObjectChanged")]
        public static void OnSelectedObjectChanged<TVisual, TData>(UISelectionGroup<TVisual, TData> self, GameObject a_old, GameObject a_new)
                where TVisual : MonoBehaviour where TData : class {
            if (a_new == null) { self.m_selectedData = null; return; }
            var getData = self.m_getDataDelegate;
            self.m_selectedData = getData != null ? getData(self.PrevSelectedT) : null;
        }

        [Restores("Core.UISelection.UISelectionGroup`2", "ResumeSelection")]
        public static void ResumeSelection<TVisual, TData>(UISelectionGroup<TVisual, TData> self) where TVisual : MonoBehaviour where TData : class {
            if (self.m_prevSelectedObject != null && !self.m_prevSelectedObject.activeSelf) self.ClearPreviousKeepingData();
            if (self.m_prevSelectedObject != null) {
                Manager.Get(self.m_playerId).SetSelectedObject(self.m_prevSelectedObject, true);
                return;
            }
            if (FindOldData(self)) return;
            var first = self.GetFirstSelectable();
            if (first == null) Log.Error((object)"Unable to find selectable in selection group", (Object)null);
            Manager.Get(self.m_playerId).SetSelectedObject(first, true);
        }

        [Restores("Core.UISelection.UISelectionGroup`2", "TryFindOldData")]
        public static bool TryFindOldData<TVisual, TData>(UISelectionGroup<TVisual, TData> self) where TVisual : MonoBehaviour where TData : class =>
            FindOldData(self);

        // Select the visual whose data equals the remembered data.
        static bool FindOldData<TVisual, TData>(UISelectionGroup<TVisual, TData> self) where TVisual : MonoBehaviour where TData : class {
            if (self.m_selectedData == null) return false;
            var visuals = self.Container.GetComponentsInChildren<TVisual>();
            for (int i = 0; i < visuals.Length; i++) {
                var visual = visuals[i];
                var data = self.m_getDataDelegate != null ? self.m_getDataDelegate(visual) : null;
                if (!self.m_selectedData.Equals(data)) continue;
                Manager.Get(self.m_playerId).SetSelectedObject(visual.gameObject, true);
                return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- UISelectionGroupList<T>

        [Restores("Core.UISelection.UISelectionGroupList`1", ".ctor")]
        public static void List1Ctor<T>(UISelectionGroupList<T> self, ELocalPlayerId a_playerId, bool a_useIndexToResume, bool a_registerEvents) where T : MonoBehaviour {
            if (self.m_group == null) self.m_group = new List<T>();
            CtorBase(self, a_playerId, a_registerEvents);
            self.m_useIndexToResume = a_useIndexToResume;
        }

        [Restores("Core.UISelection.UISelectionGroupList`1", "get_Group")]
        public static List<T> get_Group<T>(UISelectionGroupList<T> self) where T : MonoBehaviour => self.m_group;

        [Restores("Core.UISelection.UISelectionGroupList`1", "get_Selected")]
        public static T get_Selected<T>(UISelectionGroupList<T> self) where T : MonoBehaviour =>
            self.m_prevSelectedObject != null ? self.m_prevSelectedObject.GetComponent<T>() : null;

        [Restores("Core.UISelection.UISelectionGroupList`1", "Add")]
        public static void Add<T>(UISelectionGroupList<T> self, List<T> a_list) where T : MonoBehaviour {
            if (a_list == null) return;
            foreach (var value in a_list) self.Add(value);
        }

        [Restores("Core.UISelection.UISelectionGroupList`1", "Add")]
        public static void Add<T>(UISelectionGroupList<T> self, T a_value) where T : MonoBehaviour {
            if (self.m_group.Contains(a_value)) return;
            self.m_group.Add(a_value);
        }

        [Restores("Core.UISelection.UISelectionGroupList`1", "Remove")]
        public static void Remove<T>(UISelectionGroupList<T> self, T a_value) where T : MonoBehaviour => self.m_group.Remove(a_value);

        [Restores("Core.UISelection.UISelectionGroupList`1", "Clear")]
        public static void Clear<T>(UISelectionGroupList<T> self, bool a_clearIndex) where T : MonoBehaviour {
            self.m_group.Clear();
            if (a_clearIndex) self.m_prevSelectedIndex = 0;
            self.ClearInternal(a_clearIndex);
        }

        [Restores("Core.UISelection.UISelectionGroupList`1", "ClearInternal")]
        public static void ClearInternal<T>(UISelectionGroupList<T> self, bool a_clearIndex) where T : MonoBehaviour { }

        // Keep the index of the remembered object (0 when it is not in the list).
        [Restores("Core.UISelection.UISelectionGroupList`1", "OnSelectedObjectChanged")]
        public static void OnSelectedObjectChanged<T>(UISelectionGroupList<T> self, GameObject a_old, GameObject a_new) where T : MonoBehaviour {
            self.m_prevSelectedIndex = 0;
            for (int i = 0; i < self.m_group.Count; i++) {
                if (self.m_group[i].gameObject != self.m_prevSelectedObject) continue;
                self.m_prevSelectedIndex = i;
                return;
            }
        }

        [Restores("Core.UISelection.UISelectionGroupList`1", "Select")]
        public static void Select<T>(UISelectionGroupList<T> self, int a_index) where T : MonoBehaviour {
            if (a_index < 0 || a_index >= self.m_group.Count) return;
            self.m_prevSelectedIndex = a_index;
            var target = self.m_group[a_index].gameObject;
            Manager.Get(self.m_playerId).SetSelectedObject(target, true);
            self.PrevSelectedObject = target;
        }

        [Restores("Core.UISelection.UISelectionGroupList`1", "ResumeSelection")]
        public static void ResumeSelection<T>(UISelectionGroupList<T> self) where T : MonoBehaviour {
            if (!self.m_useIndexToResume) { self.__base_ResumeSelection(); return; }
            int index = self.m_prevSelectedIndex;
            if (index < 0 || index > self.m_group.Count - 1) index = 0;
            self.m_prevSelectedIndex = index;
            if (self.m_group.Count == 0) return;
            Manager.Get(self.m_playerId).SetSelectedObject(self.m_group[self.m_prevSelectedIndex].gameObject, true);
        }

        [Restores("Core.UISelection.UISelectionGroupList`1", "IsPartOfGroup")]
        public static bool IsPartOfGroup<T>(UISelectionGroupList<T> self, GameObject a_obj) where T : MonoBehaviour {
            foreach (var value in self.m_group) if (value.gameObject == a_obj) return true;
            return false;
        }

        [Restores("Core.UISelection.UISelectionGroupList`1", "GetFirstSelectable")]
        public static GameObject GetFirstSelectable<T>(UISelectionGroupList<T> self) where T : MonoBehaviour =>
            self.m_group.Count == 0 ? null : self.m_group[0].gameObject;

        [Restores("Core.UISelection.UISelectionGroupList`1", "Set")]
        public static void Set<T>(UISelectionGroupList<T> self, List<T> a_targets) where T : MonoBehaviour {
            self.m_group.Clear();
            self.m_group.AddRange(a_targets);
        }

        // Select the entry nearest (in x/y) to a world position.
        [Restores("Core.UISelection.UISelectionGroupList`1", "SelectClosest")]
        public static void SelectClosest<T>(UISelectionGroupList<T> self, Vector3 a_rectTransformPosition) where T : MonoBehaviour {
            T closest = null;
            float best = float.PositiveInfinity;
            foreach (var value in self.m_group) {
                float distance = Vector2.Distance(a_rectTransformPosition, value.transform.position);
                if (best <= distance) continue;
                closest = value;
                best = distance;
            }
            if (closest != null) self.ResumeSelection(closest.gameObject);
            else self.ResumeSelection();
        }

        // ---------------------------------------------------------------- UISelectionGroupList<TVisual, TData>

        [Restores("Core.UISelection.UISelectionGroupList`2", ".ctor")]
        public static void List2Ctor<TVisual, TData>(UISelectionGroupList<TVisual, TData> self, ELocalPlayerId a_playerId,
                UISelectionGroupList<TVisual, TData>.GetDataDelegate a_getDataDelegate, bool a_registerEvents) where TVisual : MonoBehaviour where TData : class {
            if (self.m_group == null) self.m_group = new List<TVisual>();
            CtorBase(self, a_playerId, a_registerEvents);
            self.m_useIndexToResume = false;
            self.m_getDataDelegate = a_getDataDelegate;
        }

        [Restores("Core.UISelection.UISelectionGroupList`2", "get_SelectedData")]
        public static TData get_SelectedData<TVisual, TData>(UISelectionGroupList<TVisual, TData> self) where TVisual : MonoBehaviour where TData : class =>
            self.m_selectedData;

        [Restores("Core.UISelection.UISelectionGroupList`2", "OnSelectedObjectChanged")]
        public static void OnSelectedObjectChanged<TVisual, TData>(UISelectionGroupList<TVisual, TData> self, GameObject a_old, GameObject a_new)
                where TVisual : MonoBehaviour where TData : class {
            self.__base_OnSelectedObjectChanged(a_old, a_new);
            if (a_new == null) { self.m_selectedData = null; return; }
            var getData = self.m_getDataDelegate;
            self.m_selectedData = getData != null ? getData(self.Selected) : null;
        }

        [Restores("Core.UISelection.UISelectionGroupList`2", "ResumeSelection")]
        public static void ResumeSelection<TVisual, TData>(UISelectionGroupList<TVisual, TData> self) where TVisual : MonoBehaviour where TData : class {
            if (self.m_prevSelectedObject != null && !self.m_prevSelectedObject.activeSelf) self.ClearPreviousKeepingData();
            var selected = self.Selected;
            if (selected != null && !self.m_group.Contains(selected)) self.ClearPreviousKeepingData();
            if (self.m_prevSelectedObject != null) {
                Manager.Get(self.m_playerId).SetSelectedObject(self.m_prevSelectedObject, true);
                return;
            }
            if (self.TryFindOldData()) return;
            Manager.Get(self.m_playerId).SetSelectedObject(self.GetFirstSelectable(), true);
        }

        [Restores("Core.UISelection.UISelectionGroupList`2", "TryFindOldData")]
        public static bool TryFindOldData<TVisual, TData>(UISelectionGroupList<TVisual, TData> self) where TVisual : MonoBehaviour where TData : class {
            if (self.m_selectedData == null) return false;
            foreach (var visual in self.m_group) {
                var data = self.m_getDataDelegate != null ? self.m_getDataDelegate(visual) : null;
                if (!self.m_selectedData.Equals(data)) continue;
                Manager.Get(self.m_playerId).SetSelectedObject(visual.gameObject, true);
                return true;
            }
            return false;
        }

        [Restores("Core.UISelection.UISelectionGroupList`2", "ClearInternal")]
        public static void ClearInternal<TVisual, TData>(UISelectionGroupList<TVisual, TData> self, bool a_clearIndex) where TVisual : MonoBehaviour where TData : class {
            if (a_clearIndex) self.m_selectedData = null;
        }

        // ---------------------------------------------------------------- SelectableExtensions

        // Same as Unity's private Selectable.GetPointOnRectEdge.
        [Restores("Core.UISelection.SelectableExtensions", "GetPointOnRectEdge")]
        public static Vector3 GetPointOnRectEdge(RectTransform rect, Vector2 dir) {
            if (rect == null) return Vector3.zero;
            if (dir != Vector2.zero) dir /= Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.y));
            dir = rect.rect.center + Vector2.Scale(rect.rect.size, dir * 0.5f);
            return dir;
        }

        // Unity's Selectable.FindSelectable, but searching a given list instead of every
        // selectable in the scene.
        [Restores("Core.UISelection.SelectableExtensions", "FindSelectable")]
        public static Selectable FindSelectable(Selectable a_value, Vector3 a_heading, IList<Selectable> a_selectables) {
            a_heading = a_heading.normalized;
            Vector3 localDir = Quaternion.Inverse(a_value.transform.rotation) * a_heading;
            Vector3 pos = a_value.transform.TransformPoint(GetPointOnRectEdge(a_value.transform as RectTransform, localDir));
            float maxScore = float.NegativeInfinity;
            float maxFurthestScore = float.NegativeInfinity;
            var navigation = a_value.navigation;
            bool wantsWrapAround = navigation.wrapAround && (navigation.mode == Navigation.Mode.Vertical || navigation.mode == Navigation.Mode.Horizontal);
            Selectable bestPick = null;
            Selectable bestFurthestPick = null;
            for (int i = 0; i < a_selectables.Count; i++) {
                Selectable sel = a_selectables[i];
                if (sel == a_value) continue;
                if (!sel.IsInteractable() || sel.navigation.mode == Navigation.Mode.None) continue;
                var selRect = sel.transform as RectTransform;
                Vector3 selCenter = selRect != null ? (Vector3)selRect.rect.center : Vector3.zero;
                Vector3 myVector = sel.transform.TransformPoint(selCenter) - pos;
                float dot = Vector3.Dot(a_heading, myVector);
                if (wantsWrapAround && dot < 0) {
                    float furthest = -dot * myVector.sqrMagnitude;
                    if (furthest > maxFurthestScore) { maxFurthestScore = furthest; bestFurthestPick = sel; }
                    continue;
                }
                if (dot <= 0) continue;
                float score = dot / myVector.sqrMagnitude;
                if (score > maxScore) { maxScore = score; bestPick = sel; }
            }
            if (wantsWrapAround && bestPick == null) return bestFurthestPick;
            return bestPick;
        }

        // ---------------------------------------------------------------- UIC_SelectionGroup

        [Restores("Core.UISelection.UIC_SelectionGroup", "get_PrevSelectedObject")]
        public static GameObject UIC_get_PrevSelectedObject(UIC_SelectionGroup self) => self.m_group.PrevSelectedObject;

        // As in the native code: the group is only (re)built when one already exists.
        [Restores("Core.UISelection.UIC_SelectionGroup", "CreateInternal")]
        public static void UIC_CreateInternal(UIC_SelectionGroup self) {
            if (self.m_group == null) return;
            self.m_group = new UISelectionGroup(self.OwnerPlayerId, self.RectTransform, false);
        }

        [Restores("Core.UISelection.UIC_SelectionGroup", "OnActivateInternal")]
        public static void UIC_OnActivateInternal(UIC_SelectionGroup self, bool a_saveDesiredState) => self.m_group.Refresh();

        [Restores("Core.UISelection.UIC_SelectionGroup", "Refresh")]
        public static void UIC_Refresh(UIC_SelectionGroup self) => self.m_group.Refresh();

        [Restores("Core.UISelection.UIC_SelectionGroup", "RegisterEventsInternal")]
        public static void UIC_RegisterEventsInternal(UIC_SelectionGroup self) => self.m_group.RegisterEvents(true);

        [Restores("Core.UISelection.UIC_SelectionGroup", "DeregisterEventsInternal")]
        public static void UIC_DeregisterEventsInternal(UIC_SelectionGroup self) => self.m_group.DeregisterEvents();
    }
}
