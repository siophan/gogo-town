using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Managers;
using Core.Networking;
using Core.Serialization;

namespace GGT.Recovery.States {
    // The rest of ComponentCollection<T> (remove / clear / parent-child lookups / copy) and the
    // PositionModule.Component collection plumbing, translated from native code.
    public static class RestoredCollections {
        static Dictionary<int, T> Store<T>() where T : struct, IActorComponent {
            ref var store = ref ComponentCollection<T>.__f_s_actorIdToComponent();
            return store ??= new Dictionary<int, T>();
        }

        static bool TryGetActor(int a_actorId, out Actor a_actor) =>
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out a_actor);

        // ---------------- ComponentCollection<T> ----------------
        [Restores("Core.Actors.ComponentCollection`1", "Remove")]
        public static void Collection_Remove<T>(ComponentCollection<T> self, int a_actorId, bool a_notify) where T : struct, IActorComponent {
            var store = Store<T>();
            if (store.TryGetValue(a_actorId, out var component)) ((IActorComponent)component).Release();
            if (store.Remove(a_actorId) && TryGetActor(a_actorId, out var actor))
                actor.ComponentTypes?.Remove(typeof(T));
            if (a_notify && self.SerializedComponentId != SerializedComponentId.None && NetworkState.IsOnlineCoopHost)
                SingletonManager<ServerManager>.Instance.ComponentRemove(a_actorId, self.SerializedComponentId);
        }

        [Restores("Core.Actors.ComponentCollection`1", "ClearComponents")]
        public static void Collection_ClearComponents<T>(ComponentCollection<T> self) where T : struct, IActorComponent {
            var store = Store<T>();
            foreach (var pair in store) {
                ((IActorComponent)pair.Value).Release();
                if (TryGetActor(pair.Key, out var actor)) actor.ComponentTypes?.Remove(typeof(T));
            }
            store.Clear();
        }

        [Restores("Core.Actors.ComponentCollection`1", "TryGetInParents")]
        public static bool Collection_TryGetInParents<T>(ComponentCollection<T> self, int a_targetId, out T a_component, out int a_actorId) where T : struct, IActorComponent {
            a_actorId = a_targetId;
            if (self.TryGet(a_targetId, out a_component)) return true;
            if (!TryGetActor(a_targetId, out var actor) || actor == null) return false;
            int parent = Actor.__f_m_parentId(actor);
            return parent > 0 && self.TryGetInParents(parent, out a_component, out a_actorId);
        }

        [Restores("Core.Actors.ComponentCollection`1", "HasInParent")]
        public static bool Collection_HasInParent<T>(ComponentCollection<T> self, int a_actorId) where T : struct, IActorComponent {
            if (self.Has(a_actorId)) return true;
            if (!TryGetActor(a_actorId, out var actor) || actor == null) return false;
            int parent = Actor.__f_m_parentId(actor);
            return parent > 0 && self.HasInParent(parent);
        }

        // Native: direct children first, then recurse into each child.
        [Restores("Core.Actors.ComponentCollection`1", "TryGetInChildren")]
        public static bool Collection_TryGetInChildren<T>(ComponentCollection<T> self, int a_parentId, out T a_component, out int a_actorId) where T : struct, IActorComponent {
            a_actorId = a_parentId;
            if (self.TryGet(a_parentId, out a_component)) return true;
            if (!TryGetActor(a_parentId, out var actor) || actor == null) return false;
            var children = Actor.__f_m_children(actor);
            if (children == null) return false;
            foreach (int child in children) {
                if (self.TryGet(child, out a_component)) { a_actorId = child; return true; }
            }
            foreach (int child in children) {
                if (self.TryGetInChildren(child, out a_component, out a_actorId)) return true;
            }
            a_component = default;
            return false;
        }

        [Restores("Core.Actors.ComponentCollection`1", "HasInChildren")]
        public static bool Collection_HasInChildren<T>(ComponentCollection<T> self, int a_parentId) where T : struct, IActorComponent =>
            self.TryGetInChildren(a_parentId, out _, out _);

        [Restores("Core.Actors.ComponentCollection`1", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Collection_GetComponentsCopy<T>(ComponentCollection<T> a_components) where T : struct, IActorComponent {
            var store = Store<T>();
            var copy = new Dictionary<int, IActorComponent>(store.Count);
            foreach (var pair in store) copy[pair.Key] = pair.Value;
            return copy;
        }

        [Restores("Core.Actors.ComponentCollection`1", "SetComponents")]
        public static void Collection_SetComponents<T>(ComponentCollection<T> a_dstComps, Dictionary<int, IActorComponent> a_srcComps) where T : struct, IActorComponent {
            Store<T>().Clear();
            foreach (var pair in a_srcComps)
                if (pair.Value is T component) a_dstComps.Add(pair.Key, component, false, false);
        }

        // ---------------- PositionModule ----------------
        [Restores("Core.Actors.Modules.PositionModule", "get_Components")]
        public static ComponentCollection<PositionModule.Component> PositionModule_GetComponents() => PositionModule.Component.Components;

        [Restores("Core.Actors.Modules.PositionModule/Component", ".cctor")]
        public static void Position_Cctor() {
            var collection = new ComponentCollection<PositionModule.Component>();
            collection.SerializedComponentId = SerializedComponentId.None;
            PositionModule.Component.Components = collection;
            // approx: native also fills the debug-console GetValue_LevelPosition table (debug only, skipped)
        }

        [Restores("Core.Actors.Modules.PositionModule/Component", "TryGet")]
        public static bool Position_TryGet(ref PositionModule.Component self, int a_actorId) =>
            PositionModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.PositionModule/Component", "Remove")]
        public static void Position_Remove(ref PositionModule.Component self, int a_actorId) =>
            PositionModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.PositionModule/Component", "Add")]
        public static void Position_Add(ref PositionModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            PositionModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.PositionModule/Component", "Commit")]
        public static void Position_Commit(ref PositionModule.Component self, bool a_triggerChangeEvent) =>
            PositionModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.PositionModule/Component", "TryGetInChildren")]
        public static bool Position_TryGetInChildren(ref PositionModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = PositionModule.Component.Components.TryGetInChildren(a_parentId, out PositionModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.PositionModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> Position_GetComponentsCopy(ref PositionModule.Component self) =>
            ComponentCollection<PositionModule.Component>.GetComponentsCopy(PositionModule.Component.Components);

        [Restores("Core.Actors.Modules.PositionModule/Component", "WriteComponents")]
        public static void Position_WriteComponents(ref PositionModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<PositionModule.Component>.WriteComponents(PositionModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.PositionModule/Component", "SetComponents")]
        public static void Position_SetComponents(ref PositionModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<PositionModule.Component>.SetComponents(PositionModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.PositionModule/Component", "ClearComponents")]
        public static void Position_ClearComponents(ref PositionModule.Component self) =>
            PositionModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.PositionModule/Component", "Dispose")]
        public static void Position_Dispose(ref PositionModule.Component self) => self.Commit(true);
    }
}
