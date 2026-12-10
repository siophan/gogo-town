using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Common;
using Core.Data;
using Core.Debugging;
using Core.Localization;
using Core.Managers;
using Core.Serialization;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Remaining members of Core.Actors.Actor, translated from native code: zone / bounds caches, hierarchy
    // helpers, child queries and the dockable / visual attach helpers.
    public static class RestoredActorMembers {
        const string A = "Core.Actors.Actor";

        static Dictionary<int, Actor> Actors => ActorManager.Instance.m_actors;

        // ---------------- trivial virtuals / getters ----------------
        [Restores(A, "SetDefaultValues")]
        public static void SetDefaultValues(Actor self) { }

        [Restores(A, "OnDeletedInternal")]
        public static void OnDeletedInternal(Actor self) { }

        [Restores(A, "get_Zones")]
        public static HashSet<int> get_Zones(Actor self) {
            if (Actor.__f_m_zonesDirty(self)) self.RefreshZones(true);
            return Actor.__f_m_zones(self);
        }

        [Restores(A, "get_GetZonesNoEvent")]
        public static HashSet<int> get_GetZonesNoEvent(Actor self) {
            if (Actor.__f_m_zonesDirty(self)) self.RefreshZones(false);
            return Actor.__f_m_zones(self);
        }

        [Restores(A, "get_BoundsEdges")]
        public static HashSet<Vector3Int> get_BoundsEdges(Actor self) {
            if (Actor.__f_m_boundsDirty(self)) self.RefreshBounds();
            return Actor.__f_m_boundsEdges(self);
        }

        [Restores(A, "CanRotate")]
        public static bool CanRotate(Actor self) {
            ActorType type = Actor.__f_m_actorType(self);
            if (type is ConstructionActorType
                && ConstructionActorType.Component.Components.TryGet(Actor.__f_m_id(self), out ConstructionActorType.Component construction))
                return construction.Target.CanRotate;
            type = Actor.__f_m_actorType(self);
            if (type is ItemActorType || type is DockableActorType) return true;
            return Actor.__f_m_actorType(self).CanRotate;
        }

        [Restores(A, "CanMove")]
        public static bool CanMove(Actor self) {
            if (Actor.__f_m_actorType(self) is ConstructionActorType
                && ConstructionActorType.Component.Components.TryGet(Actor.__f_m_id(self), out ConstructionActorType.Component construction))
                return construction.Target.CanMove;
            return Actor.__f_m_actorType(self).CanMove;
        }

        [Restores(A, "ToString")]
        public static string ToString(Actor self) =>
            string.Format("[{0}] {1} ({2})", Actor.__f_m_id(self), ActorUtils.GetActorName(Actor.__f_m_id(self), false),
                Actor.__f_m_actorType(self).m_threadSafeName);

        // ---------------- lifecycle ----------------
        [Restores(A, "InitChildren")]
        public static void InitChildren(Actor self, bool a_dontAddNonChildSubActors, bool a_newGhostObject, int a_rotation) =>
            Actor.__f_m_actorType(self).InitChildren(self, a_dontAddNonChildSubActors, a_newGhostObject, a_rotation);

        [Restores(A, "OnLoaded")]
        public static void OnLoaded(Actor self) => self.RegisterEventListeners();

        [Restores(A, "OnDeleted")]
        public static void OnDeleted(Actor self) {
            Actor.__f_m_actorType(self).OnDeletedInternal(self);
            self.OnDeletedInternal();
        }

        [Restores(A, "OnDestroyed")]
        public static void OnDestroyed(Actor self) => self.DeregisterEventListeners();

        [Restores(A, "EVENT_OnBoundsChange")]
        public static void EVENT_OnBoundsChange(Actor self, int a_actorId) {
            Actor.__f_m_boundsDirty(self) = true;
            self.OnBoundsEdgeDirtied?.Invoke(self);
        }

        [Restores(A, "EVENT_OnZonesChange")]
        public static void EVENT_OnZonesChange(Actor self, int a_actorId) => Actor.__f_m_zonesDirty(self) = true;

        // ---------------- zones / bounds ----------------
        [Restores(A, "DirtyZones")]
        public static void DirtyZones(Actor self) {
            Actor.__f_m_zonesDirty(self) = true;
            foreach (int childId in Actor.__f_m_children(self)) {
                if (Actors.TryGetValue(childId, out Actor child)) child.DirtyZones();
            }
        }

        // Outline of the footprint: one entry per exposed cell side (up, right, down, left). z is the side index 0..3
        // when the cell before it along the outline is in the footprint and the diagonal one is not, else index + 4.
        [Restores(A, "RefreshBounds")]
        public static void RefreshBounds(Actor self) {
            Actor.__f_m_boundsEdges(self).Clear();
            FootprintModule.Component.Components.TryGet(Actor.__f_m_id(self), out FootprintModule.Component footprint);
            using (ThreadSafeHashSetPool<Vector2Int>.Get(out HashSet<Vector2Int> cells)) {
                ListExtensions.AddAll(cells, footprint.Footprint);
                foreach (Vector2Int cell in cells) {
                    int x = cell.x;
                    int y = cell.y;
                    if (!cells.Contains(new Vector2Int(x, y + 1))) {
                        if (cells.Contains(new Vector2Int(x - 1, y)) && !cells.Contains(new Vector2Int(x - 1, y + 1)))
                            Actor.__f_m_boundsEdges(self).Add(new Vector3Int(x, y + 1, 0));
                        else
                            Actor.__f_m_boundsEdges(self).Add(new Vector3Int(x, y + 1, 4));
                    }
                    if (!cells.Contains(new Vector2Int(x + 1, y))) {
                        if (cells.Contains(new Vector2Int(x, y + 1)) && !cells.Contains(new Vector2Int(x + 1, y + 1)))
                            Actor.__f_m_boundsEdges(self).Add(new Vector3Int(x + 1, y + 1, 1));
                        else
                            Actor.__f_m_boundsEdges(self).Add(new Vector3Int(x + 1, y + 1, 5));
                    }
                    if (!cells.Contains(new Vector2Int(x, y - 1))) {
                        if (cells.Contains(new Vector2Int(x + 1, y)) && !cells.Contains(new Vector2Int(x + 1, y - 1)))
                            Actor.__f_m_boundsEdges(self).Add(new Vector3Int(x + 1, y, 2));
                        else
                            Actor.__f_m_boundsEdges(self).Add(new Vector3Int(x + 1, y, 6));
                    }
                    if (!cells.Contains(new Vector2Int(x - 1, y))) {
                        if (cells.Contains(new Vector2Int(x, y - 1)) && !cells.Contains(new Vector2Int(x - 1, y - 1)))
                            Actor.__f_m_boundsEdges(self).Add(new Vector3Int(x, y, 3));
                        else
                            Actor.__f_m_boundsEdges(self).Add(new Vector3Int(x, y, 7));
                    }
                }
                Actor.__f_m_boundsDirty(self) = false;
            }
        }

        // ---------------- hierarchy ----------------
        [Restores(A, "ClearHierarchy")]
        public static void ClearHierarchy(Actor self) {
            Actor.__f_m_parentId(self) = 0;
            Actor.__f_m_children(self).Clear();
        }

        [Restores(A, "SetHierarchy")]
        public static void SetHierarchy(int a_parentId, int a_childId) {
            if (!Actors.TryGetValue(a_parentId, out Actor parent)) return;
            if (!Actors.TryGetValue(a_childId, out Actor child)) return;
            if (Actor.__f_m_children(parent).Contains(a_childId))
                Debug.LogException(new Exception(string.Format("Parent {0} already contains child {1}", a_parentId, a_childId)));
            Actor.__f_m_children(parent).Add(a_childId);
            Actor.__f_m_parentId(child) = a_parentId;
        }

        [Restores(A, "DetatchDockable")]
        public static void DetatchDockable(int a_childId) {
            if (!Actors.TryGetValue(a_childId, out Actor child))
                throw new Exception(string.Format("Unable to find actor with id {0}", a_childId));
            if (Actor.__f_m_parentId(child) <= 0) return;
            if (!Actors.TryGetValue(Actor.__f_m_parentId(child), out Actor parent))
                throw new Exception(string.Format("Unable to find actor with id {0}", child.ParentId));

            Vector3 position = PositionUtils.GetPosition(a_childId);
            int footprintRotation = PositionUtils.GetFootprintRotation(a_childId);
            Actor.__f_m_children(parent).Remove(a_childId);
            Actor.__f_m_parentId(child) = 0;

            if (PositionModule.Component.Components.TryGet(a_childId, out PositionModule.Component positionComponent)) {
                positionComponent.SetWorldPosition(position);
                positionComponent.Commit(true);
            }
            if (Actor.__f_m_actorType(child).HasModule(out DockableModule dockable) && (int)dockable.DockableType == 0) {
                if (FootprintModule.Component.Components.TryGet(a_childId, out FootprintModule.Component footprint)) {
                    footprint.LocalRotation = footprintRotation;
                    footprint.Commit(true);
                }
            }
            if (RotationModule.Component.Components.TryGet(a_childId, out RotationModule.Component rotation)) {
                rotation.LocalRotation = rotation.WorldRotation;
                rotation.Rotation = Quaternion.identity;
                RotationModule.Component.Components.Commit(rotation, true);
            }
            ActorManager.Instance.TriggerOnParentChanged(child, Actor.__f_m_id(parent), 0);
        }

        [Restores(A, "SetVisualTransformAttach")]
        public static void SetVisualTransformAttach(int a_childId, int a_parentId, Tag a_indirectAttachTag) {
            if (a_indirectAttachTag == null) return;
            if (!VisualTransformAttachModule.Component.Components.TryGet(a_childId, out VisualTransformAttachModule.Component attach)) return;
            attach.SetAttach(a_parentId, a_indirectAttachTag);
            attach.Commit(true);
        }

        [Restores(A, "ClearVisualTransformAttach")]
        public static void ClearVisualTransformAttach(int a_childId) {
            if (!VisualTransformAttachModule.Component.Components.TryGet(a_childId, out VisualTransformAttachModule.Component attach)) return;
            attach.ClearAttach();
            attach.Commit(true);
        }

        // ---------------- component / child queries ----------------
        [Restores(A, "HasComponents")]
        public static bool HasComponents(Actor self, TypeRef[] a_typeRefs) {
            for (int i = 0; i < a_typeRefs.Length; i++) {
                if (!self.ComponentTypes.Contains(a_typeRefs[i].Type)) return false;
            }
            return true;
        }

        [Restores(A, "HasAnyComponents")]
        public static bool HasAnyComponents(Actor self, TypeRef[] a_typeRefs) {
            if (a_typeRefs.Length == 0) return true;
            for (int i = 0; i < a_typeRefs.Length; i++) {
                if (self.ComponentTypes.Contains(a_typeRefs[i].Type)) return true;
            }
            return false;
        }

        [Restores(A, "GetChildIndex")]
        public static int GetChildIndex(int a_id) {
            int parentId = Actor.GetParentActor(a_id);
            Actors.TryGetValue(parentId, out Actor parent);
            List<int> children = Actor.__f_m_children(parent);
            for (int i = 0; i < children.Count; i++) {
                if (children[i] == a_id) return i;
            }
            return -1;
        }

        [Restores(A, "HasNoChildren")]
        public static bool HasNoChildren(int a_actorId) {
            if (!Actors.TryGetValue(a_actorId, out Actor actor)) return true;
            return Actor.__f_m_children(actor).Count == 0;
        }

        [Restores(A, "HasChildrenWithComponent")]
        public static bool HasChildrenWithComponent(Actor self, Type a_type) {
            foreach (int childId in Actor.__f_m_children(self)) {
                if (Actors.TryGetValue(childId, out Actor child) && child.ComponentTypes.Contains(a_type)) return true;
            }
            return false;
        }

        [Restores(A, "TallyChildren")]
        public static int TallyChildren(Actor self, ActorType a_type, bool a_checkChildren) {
            int count = 0;
            foreach (int childId in Actor.__f_m_children(self)) {
                if (!Actors.TryGetValue(childId, out Actor child)) continue;
                if (Actor.__f_m_actorType(child) == a_type) count++;
                if (a_checkChildren) count += child.TallyChildren(a_type, true);
            }
            return count;
        }

        [Restores(A, "IsRelatedTo")]
        public static bool IsRelatedTo(int a_actorA, int a_actorB) {
            if (a_actorA == a_actorB) return true;
            return Actor.GetRootActor(a_actorA) == Actor.GetRootActor(a_actorB);
        }

        [Restores(A, "IsRelatedTo")]
        public static bool IsRelatedTo(int a_actorA, Actor a_actorB) {
            if (a_actorA == Actor.__f_m_id(a_actorB)) return true;
            int rootA = Actor.GetRootActor(a_actorA);
            if (Actor.__f_m_parentId(a_actorB) > 0) return rootA == Actor.GetRootActor(Actor.__f_m_parentId(a_actorB));
            return rootA == Actor.__f_m_id(a_actorB);
        }

        [Restores(A, "FindActorFromModule")]
        public static int FindActorFromModule(int a_parent, ActorModule a_module) {
            Actors.TryGetValue(a_parent, out Actor parent);
            for (int i = 0; i < Actor.__f_m_children(parent).Count; i++) {
                Actors.TryGetValue(Actor.__f_m_children(parent)[i], out Actor child);
                if (child.Name == a_module.Id) return Actor.__f_m_id(child);
            }
            throw new Exception(string.Format("Unable to find child actor that matches {0} : {1}", a_module, a_module.Id));
        }

        [Restores(A, "TryGetChild", IsStatic = true)]
        public static bool TryGetChild<T>(int a_actorId, out Actor a_result) where T : ActorType {
            a_result = null;
            if (!Actors.TryGetValue(a_actorId, out Actor actor)) return false;
            return actor.TryGetChild<T>(out a_result);
        }

        [Restores(A, "TryGetChild", IsStatic = false)]
        public static bool TryGetChild<T>(Actor self, out Actor a_result) where T : ActorType {
            foreach (int childId in Actor.__f_m_children(self)) {
                if (!Actors.TryGetValue(childId, out Actor child)) continue;
                if (!(Actor.__f_m_actorType(child) is T)) continue;
                a_result = child;
                return true;
            }
            a_result = null;
            return false;
        }

        [Restores(A, "GetChildrenOfType")]
        public static void GetChildrenOfType(int a_actorId, ActorType a_type, ref List<int> a_children) {
            if (!Actors.TryGetValue(a_actorId, out Actor actor)) return;
            foreach (int childId in Actor.__f_m_children(actor)) {
                if (!Actors.TryGetValue(childId, out Actor child)) continue;
                if (Actor.__f_m_actorType(child) == a_type) a_children.Add(Actor.__f_m_id(child));
            }
        }

        // Native keeps this in the compiler-generated iterator <GetChildren>d__97<T>.
        [Restores(A, "GetChildren")]
        public static IEnumerable<Actor> GetChildren<T>(int a_actorId) where T : ActorType {
            Actors.TryGetValue(a_actorId, out Actor actor);
            foreach (int childId in Actor.__f_m_children(actor)) {
                Actors.TryGetValue(childId, out Actor child);
                if (Actor.__f_m_actorType(child) is T) yield return child;
            }
        }

        [Restores(A, "GetActorsWithModule")]
        public static void GetActorsWithModule<T>(int a_owner, bool a_checkChildren, ref HashSet<int> a_list) where T : ActorModule {
            Actors.TryGetValue(a_owner, out Actor actor);
            if (!DisabledActors.CanProcessActions(Actor.__f_m_id(actor), true)) return;
            if (Actor.__f_m_actorType(actor).GetModule<T>() != null) a_list.Add(a_owner);
            if (!a_checkChildren) return;
            foreach (int childId in Actor.__f_m_children(actor)) Actor.GetActorsWithModule<T>(childId, true, ref a_list);
        }

        [Restores(A, "RemoveActorsIdsFromListRecursive")]
        public static void RemoveActorsIdsFromListRecursive(int a_owner, ref List<int> a_list) {
            if (!Actors.TryGetValue(a_owner, out Actor actor)) return;
            foreach (int childId in Actor.__f_m_children(actor)) {
                a_list.Remove(childId);
                Actor.RemoveActorsIdsFromListRecursive(childId, ref a_list);
            }
        }

        [Restores(A, "Is")]
        public static bool Is<T>(int a_item, out T a_type) where T : ActorType {
            a_type = ActorManager.Instance.GetActorType(a_item) as T;
            return (UnityEngine.Object)a_type != null;
        }

        [Restores(A, "IsThisOrParent")]
        public static bool IsThisOrParent<T>(int a_actorId, out T a_type, out int a_id) where T : ActorType {
            a_id = a_actorId;
            if (Actor.Is<T>(a_actorId, out a_type)) return true;
            int parentId = Actor.GetParentActor(a_actorId);
            if (parentId == -1) return false;
            a_id = parentId;
            return Actor.Is<T>(parentId, out a_type);
        }

        [Restores(A, "TryGetModule")]
        public static bool TryGetModule<T>(int a_actorId, out T a_module) where T : ActorModule {
            a_module = null;
            if (!Actors.TryGetValue(a_actorId, out Actor actor)) return false;
            a_module = Actor.__f_m_actorType(actor).GetModule<T>();
            return a_module != null;
        }
    }

    // Core.Actors.Components.ActorComponent (the struct every actor owns) and its level init data.
    public static class RestoredActorMembersComponent {
        const string C = "Core.Actors.Components.ActorComponent";

        [Restores(C, "TryGet")]
        public static bool TryGet(ref ActorComponent self, int a_actorId) => ActorComponent.Components.TryGet(a_actorId, out self);

        [Restores(C, "Add")]
        public static void Add(ref ActorComponent self, int a_actorId, bool a_replaceIfExists) =>
            ActorComponent.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(C, "Commit")]
        public static void Commit(ref ActorComponent self, bool a_triggerChangeEvent) =>
            ActorComponent.Components.Commit(self, a_triggerChangeEvent);

        [Restores(C, "TryGetInChildren")]
        public static bool TryGetInChildren(ref ActorComponent self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = ActorComponent.Components.TryGetInChildren(a_parentId, out ActorComponent child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(C, "ClearComponents")]
        public static void ClearComponents(ref ActorComponent self) => ActorComponent.Components.ClearComponents();

        [Restores(C, "Dispose")]
        public static void Dispose(ref ActorComponent self) => self.Commit(true);

        [Restores(C, "Serialize")]
        public static void Serialize(ref ActorComponent self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(C, "SerializeChild")]
        public static void SerializeChild(ref ActorComponent self, Serializer a_serializer) {
            a_serializer.AddSO(14, ref self.Type, null);
            a_serializer.AddChildSerialize(14, ref self.CustomName);
            if (!a_serializer.IsNetworking) {
                a_serializer.AddBool(14, ref self.IsActive, true);
                a_serializer.AddBool(14, ref self.IsDestroyed, false);
                a_serializer.AddBool(36, ref self.IsModified, false);
            } else if (Serializer.__f_m_isReading(a_serializer)) {
                byte flags = Serializer.__f_m_br(a_serializer).ReadByte();
                self.IsActive = (flags & 1) != 0;
                self.IsDestroyed = (flags & 2) != 0;
                self.IsModified = (flags & 4) != 0;
                self.HasActions = (flags & 8) != 0;
            } else {
                byte flags = (byte)(self.IsActive ? 1 : 0);
                if (self.IsDestroyed) flags |= 2;
                if (self.IsModified) flags |= 4;
                if (self.HasActions) flags |= 8;
                Serializer.__f_m_bw(a_serializer).Write(flags);
            }
            string previous = self.CustomUserString;
            a_serializer.AddString(81, ref self.CustomUserString, "");
            if (a_serializer.IsNetworking && Serializer.__f_m_isReading(a_serializer) && previous != self.CustomUserString) {
                ActorComponent.__f_m_sanitiseUserString(ref self) = !string.IsNullOrEmpty(self.CustomUserString);
                ActorComponent.__f_m_sanitisedUserString(ref self) = string.Empty;
            }
        }

        [Restores(C, "SetDefaultValues")]
        public static void SetDefaultValues(ref ActorComponent self) { }

        [Restores(C, "get_DisplayName")]
        public static LocalizedString get_DisplayName(ref ActorComponent self) {
            if (!string.IsNullOrEmpty(self.CustomUserString)) {
                LocalizedString value = new LocalizedString("Common/Value");
                value.SetParameter("VALUE", SingletonManager<LocalizationManager>.Instance.TrySanitizeUserString(
                    self.CustomUserString, ref ActorComponent.__f_m_sanitiseUserString(ref self), ref ActorComponent.__f_m_sanitisedUserString(ref self)));
                return value;
            }
            if (!self.CustomName.Equals(LocalizedString.Empty)) return self.CustomName;
            if (self.Type == null) {
                Log.Error((object)string.Format("ActorComponent on {0} has a null type", self.ActorId), (UnityEngine.Object)null);
                Debug.LogException(new Exception("Log Exception: ActorComponent has Null Type"));
                return LocalizedString.Empty;
            }
            if (self.Type is BuildingShellActorType) {
                if (Actor.TryGetChild<BuildingFitoutActorType>(self.ActorId, out Actor fitout)
                    && ActorComponent.Components.TryGet(Actor.__f_m_id(fitout), out ActorComponent fitoutComponent))
                    return fitoutComponent.DisplayName;
            }
            if (self.Type is PropActorType) {
                if (ConstructionActorType.IsConstructionStorage(self.ActorId, out ActorType target)) return target.m_displayName;
                if (GrowModule.Component.Components.TryGet(self.ActorId, out GrowModule.Component grow) && grow.GrowDef != null)
                    return grow.GrowDef.m_displayName;
                if (ToolStationModule.Component.Components.TryGet(self.ActorId, out ToolStationModule.Component toolStation)
                    && !toolStation.Source.OverrideDisplayName.IsEmpty)
                    return toolStation.Source.OverrideDisplayName;
            }
            return self.Type.m_displayName;
        }

        [Restores(C, "ToString")]
        public static string ToString(ref ActorComponent self) => string.Format("ActorComponent [Id:{0}]", self.ActorId);

        [Restores(C, "MarkAsDestroyed")]
        public static void MarkAsDestroyed(ref ActorComponent self) => self.IsDestroyed = true;

        [Restores(C, "SetSanitisedState")]
        public static void SetSanitisedState(ref ActorComponent self, bool a_shouldSanitise) {
            ActorComponent.__f_m_sanitiseUserString(ref self) = a_shouldSanitise;
            ActorComponent.__f_m_sanitisedUserString(ref self) = string.Empty;
        }

        [Restores(C, "SetAsModified")]
        public static void SetAsModified(int a_actorId) {
            if (!ActorComponent.Components.TryGet(a_actorId, out ActorComponent component)) return;
            if (component.IsModified) return;
            component.IsModified = true;
            component.Commit(true);
        }

        [Restores(C, "GetValue")]
        public static T GetValue<T>(ref ActorComponent self, string a_command, T a_default) => a_default;

        // ---------------- ActorComponent.CustomName_InitData ----------------
        [Restores(C + "/CustomName_InitData", ".ctor")]
        public static void CustomName_InitData_Ctor(ActorComponent.CustomName_InitData self) { }

        [Restores(C + "/CustomName_InitData", "Apply")]
        public static void CustomName_InitData_Apply(ActorComponent.CustomName_InitData self, int a_targetId) {
            if (!ActorComponent.Components.TryGet(a_targetId, out ActorComponent component)) return;
            component.CustomName = ActorComponent.CustomName_InitData.__f_m_customName(self);
            component.Commit(true);
        }
    }
    // Tiny PropActorType leaves outside the Actor area that Actor.CanMove / CanRotate resolve to for every prop.
    public static class RestoredActorMembersLeaves {
        const string P = "Core.Actors.Types.PropActorType";

        [Restores(P, "get_CanModify")]
        public static bool PropActorType_CanModify(PropActorType self) {
            if (!Application.isPlaying || !self.m_useCanModifyFlag) return true;
            return SingletonManager<Core.Story.StoryManager>.Instance.IsFlag(self.m_canModifyFlag, true);
        }

        [Restores(P, "get_CanMove")]
        public static bool PropActorType_CanMove(PropActorType self) => self.m_canMove && self.CanModify;

        [Restores(P, "get_CanRotate")]
        public static bool PropActorType_CanRotate(PropActorType self) => self.m_canRotate && self.CanModify;
    }
}
