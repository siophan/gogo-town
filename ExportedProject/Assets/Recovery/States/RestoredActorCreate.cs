using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Managers;
using Core.Networking;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Actor creation and the component store (ComponentCollection<T>), translated from native code.
    public static class RestoredActorCreate {
        // ---------------- static component collections ----------------
        // Every component struct's static .cctor (`Components = new ComponentCollection<T>()`) is missing from the
        // placeholder DLL, so create every null static ComponentCollection<> field once. The inlined collection ctor
        // sets SerializedComponentId = None (-1).
        static bool s_collectionsReady;

        public static void EnsureComponentCollections() {
            if (s_collectionsReady) return;
            s_collectionsReady = true;
            Type[] types;
            try { types = typeof(Actor).Assembly.GetTypes(); }
            catch (ReflectionTypeLoadException e) { types = e.Types; }
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (var type in types) {
                if (type == null || type.ContainsGenericParameters) continue;
                foreach (var field in type.GetFields(flags)) {
                    var ft = field.FieldType;
                    if (!ft.IsGenericType || ft.GetGenericTypeDefinition() != typeof(ComponentCollection<>)) continue;
                    if (field.IsLiteral || field.GetValue(null) != null) continue;
                    var collection = Activator.CreateInstance(ft);
                    ft.GetProperty("SerializedComponentId").SetValue(collection, SerializedComponentId.None);
                    field.SetValue(null, collection);
                }
            }
        }

        // ---------------- ComponentCollection<T> ----------------
        static Dictionary<int, T> Store<T>() where T : struct, IActorComponent {
            ref var store = ref ComponentCollection<T>.__f_s_actorIdToComponent();
            return store ??= new Dictionary<int, T>();
        }

        [Restores("Core.Actors.ComponentCollection`1", "get_Actors")]
        public static Dictionary<int, T> Collection_GetActors<T>(ComponentCollection<T> self) where T : struct, IActorComponent => Store<T>();

        [Restores("Core.Actors.ComponentCollection`1", "Has")]
        public static bool Collection_Has<T>(ComponentCollection<T> self, int a_actorId) where T : struct, IActorComponent =>
            Store<T>().ContainsKey(a_actorId);

        [Restores("Core.Actors.ComponentCollection`1", "TryGet")]
        public static bool Collection_TryGet<T>(ComponentCollection<T> self, int a_actorId, out T a_outComponent) where T : struct, IActorComponent =>
            Store<T>().TryGetValue(a_actorId, out a_outComponent);

        [Restores("Core.Actors.ComponentCollection`1", "Get")]
        public static T Collection_Get<T>(ComponentCollection<T> self, int a_actorId) where T : struct, IActorComponent {
            if (Store<T>().TryGetValue(a_actorId, out var component)) return component;
            var actors = SingletonManager<ActorManager>.Instance.m_actors;
            string format = actors.ContainsKey(a_actorId)
                ? "Error: get component {0} on actor {1}"
                : "Error: trying to get component {0} on actor {1} (Actor Doesn't Exist)";
            Debug.LogError(string.Format(format, typeof(T), a_actorId));
            return default;
        }

        [Restores("Core.Actors.ComponentCollection`1", "Add")]
        public static void Collection_Add<T>(ComponentCollection<T> self, int a_actorId, T a_comp, bool a_replaceIfExists, bool a_triggerCommitEvent) where T : struct, IActorComponent {
            var store = Store<T>();
            bool existed = store.ContainsKey(a_actorId);
            if (existed && !a_replaceIfExists) return;
            a_comp.ActorId = a_actorId;
            store[a_actorId] = a_comp;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out var actor)) {
                Debug.LogException(new Exception(string.Format("Unable to Add type {0} to Actor - invalid actor id:{1}", typeof(T), a_actorId)));
                return;
            }
            actor.ComponentTypes.Add(typeof(T));
            if (self.SerializedComponentId != SerializedComponentId.None && self.NetworkSendOnCommit && NetworkState.IsOnlineCoopHost) {
                var server = SingletonManager<ServerManager>.Instance;
                if (existed) server.ComponentCommit(a_actorId, self.SerializedComponentId);
                else server.ComponentAdd(a_actorId, self.SerializedComponentId);
            }
            if (a_triggerCommitEvent) ComponentManager.Instance.Events.OnChanged(a_actorId, typeof(T));
        }

        [Restores("Core.Actors.ComponentCollection`1", "Commit")]
        public static void Collection_Commit<T>(ComponentCollection<T> self, T a_comp, bool a_triggerChangeEvent) where T : struct, IActorComponent {
            var store = Store<T>();
            int id = a_comp.ActorId;
            if (!store.ContainsKey(id))
                throw new Exception(string.Format("Unable to Commit - there is not current Component for Actor:{0} of type {1}", id, typeof(T)));
            store[id] = a_comp;
            if (self.SerializedComponentId != SerializedComponentId.None && self.NetworkSendOnCommit && NetworkState.IsOnlineCoopHost)
                SingletonManager<ServerManager>.Instance.ComponentCommit(id, self.SerializedComponentId);
            if (a_triggerChangeEvent) ComponentManager.Instance.Events.OnChanged(id, typeof(T));
        }

        // ---------------- component structs ----------------
        [Restores("Core.Actors.Components.ActorComponent", ".ctor")]
        public static void ActorComponent_Ctor(ref ActorComponent self, ActorType a_type, int a_actorId) {
            self.Type = a_type;
            self.ActorId = a_actorId;
            self.IsActive = !a_type.StartDisabled;
            self.CustomName = Core.Localization.LocalizedString.Empty;
            self.CustomUserString = string.Empty;
            self.IsDestroyed = false;
            self.IsModified = false;
            self.HasActions = false;
            ActorComponent.__f_m_sanitiseUserString(ref self) = false;
            ActorComponent.__f_m_sanitisedUserString(ref self) = "";
        }

        [Restores("Core.Actors.Components.ActorComponent", "get_SystemType")]
        public static Type ActorComponent_SystemType(ref ActorComponent self) => typeof(ActorComponent);

        [Restores("Core.Actors.Modules.PositionModule/Component", "get_SystemType")]
        public static Type PositionComponent_SystemType(ref PositionModule.Component self) => typeof(PositionModule.Component);

        [Restores("Core.Actors.Modules.PositionModule/Component", "get_Position")]
        public static PositionModule.Component.LevelPosition PositionComponent_Position(ref PositionModule.Component self) =>
            PositionModule.Component.__f_m_levelPosition(ref self);

        [Restores("Core.Actors.Modules.PositionModule/Component", "get_Level")]
        public static Core.Level.LevelData.Level PositionComponent_Level(ref PositionModule.Component self) {
            var position = PositionModule.Component.__f_m_levelPosition(ref self);
            return PositionModule.Component.LevelPosition.__f_m_level(ref position);
        }

        [Restores("Core.Actors.Modules.PositionModule", "InitInternal")]
        public static void PositionModule_InitInternal(PositionModule self, Actor a_actor) =>
            PositionModule.Component.Components.Add(Actor.__f_m_id(a_actor), default, false, false);

        // ---------------- Actor ----------------
        static void InitActorFields(Actor self) {
            Actor.__f_m_staticUID(self) = UID.Invalid;
            Actor.__f_m_zonesDirty(self) = true;
            Actor.__f_m_zones(self) = new HashSet<int>();
            Actor.__f_m_prevZones(self) = new HashSet<int>();
            Actor.__f_m_boundsDirty(self) = true;
            Actor.__f_m_boundsEdges(self) = new HashSet<Vector3Int>();
            Actor.__f_m_children(self) = new List<int>();
            self.ComponentTypes = new HashSet<Type>();
            self.OnBoundsEdgeDirtied = new Callback<Actor>();
        }

        [Restores("Core.Actors.Actor", ".ctor")]
        public static void Actor_Ctor(Actor self) => InitActorFields(self);

        [Restores("Core.Actors.Actor", ".ctor")]
        public static void Actor_Ctor(Actor self, string a_name, int a_id) {
            InitActorFields(self);
            Actor.__f_m_id(self) = a_id;
            self.Name = a_name;
        }

        [Restores("Core.Actors.Actor", "get_Id")]
        public static int Actor_Id(Actor self) => Actor.__f_m_id(self);

        [Restores("Core.Actors.Actor", "get_ActorType")]
        public static ActorType Actor_ActorType(Actor self) => Actor.__f_m_actorType(self);

        [Restores("Core.Actors.Actor", "get_ActorTemplate")]
        public static Core.Actors.ActorTemplate Actor_ActorTemplate(Actor self) => Actor.__f_m_actorTemplate(self);

        [Restores("Core.Actors.Actor", "get_Children")]
        public static List<int> Actor_Children(Actor self) => Actor.__f_m_children(self);

        [Restores("Core.Actors.Actor", "get_ParentId")]
        public static int Actor_ParentId(Actor self) => Actor.__f_m_parentId(self);

        [Restores("Core.Actors.Actor", "get_StaticUID")]
        public static UID Actor_StaticUID(Actor self) => Actor.__f_m_staticUID(self);

        [Restores("Core.Actors.Actor", "Init")]
        public static void Actor_Init(Actor self, ActorType a_type, int a_parentId, Action<Actor> a_customInitFunction) {
            Actor.__f_m_actorType(self) = a_type;
            int id = Actor.__f_m_id(self);
            ActorComponent.Components.Add(id, new ActorComponent(a_type, id), false, false);
            a_type.Init(self);
            a_customInitFunction?.Invoke(self);
            if (a_parentId != -1) Actor.AddChild(a_parentId, id, false, false, false);
        }

        [Restores("Core.Actors.Actor", "OnCreated")]
        public static void Actor_OnCreated(Actor self, bool a_callOnCreated, bool a_addToGrid) {
            if (a_addToGrid) self.TryAddToGrid(self);
            if (a_callOnCreated) {
                var type = Actor.__f_m_actorType(self);
                type.OnCreatedInternal(self);
                foreach (var module in type.m_modules) module.OnCreatedInternal(self);
            }
            self.RegisterEventListeners();
        }

        [Restores("Core.Actors.Actor", "TryAddToGrid")]
        public static void Actor_TryAddToGrid(Actor self, Actor a_actor) {
            int id = Actor.__f_m_id(a_actor);
            PositionModule.Component position = default;
            try {
                if (!FootprintModule.Component.Components.TryGet(id, out var footprint)) return;
                if (!PositionModule.Component.Components.TryGet(id, out position)) return;
                var gridManager = SingletonManager<Core.Grids.GridManager>.Instance;
                var levelPosition = PositionModule.Component.__f_m_levelPosition(ref position);
                var grid = gridManager.m_indexToGrid[(int)PositionModule.Component.LevelPosition.__f_m_level(ref levelPosition)];
                gridManager.AddActor(grid, id, ref position, ref footprint, Actor.__f_m_actorType(a_actor) is PropActorType);
            } catch (Exception) {
                var levelPosition = PositionModule.Component.__f_m_levelPosition(ref position);
                Debug.LogException(new Exception(string.Format("TryAddToGrid exception level:{0} actorid:{1} parent:{2} pos:{3}",
                    (int)PositionModule.Component.LevelPosition.__f_m_level(ref levelPosition), id, Actor.GetParentActor(id), position.GridWorldPosition)));
            }
        }

        [Restores("Core.Actors.Actor", "ListenToBoundsChange")]
        public static bool Actor_ListenToBoundsChange(Actor self) =>
            Actor.__f_m_actorType(self) is ZonedPropActorType || Actor.__f_m_actorType(self) is ConstructionActorType;

        [Restores("Core.Actors.Actor", "ListenToZoneChange")]
        public static bool Actor_ListenToZoneChange(Actor self) =>
            Actor.__f_m_actorType(self) is PropActorType prop && !System.Linq.Enumerable.Contains(prop.m_tags, (EActorTag)7);

        [Restores("Core.Actors.Actor", "RegisterEventListeners")]
        public static void Actor_RegisterEventListeners(Actor self) {
            if (Actor.__f_m_isSubscribed(self)) return;
            Actor.__f_m_isSubscribed(self) = true;
            var events = SingletonManager<ActorManager>.Instance.m_components.Events;
            int id = Actor.__f_m_id(self);
            if (Actor_ListenToBoundsChange(self)) {
                Actor.__f_m_hasBoundsListener(self) = true;
                events.AddEventListener<FootprintModule.Component>(id, self.EVENT_OnBoundsChange);
                Actor.__f_m_boundsDirty(self) = true;
            }
            if (Actor_ListenToZoneChange(self)) {
                Actor.__f_m_hasZoneListener(self) = true;
                events.AddEventListener<PositionModule.Component>(id, self.EVENT_OnZonesChange);
                events.AddEventListener<RotationModule.Component>(id, self.EVENT_OnZonesChange);
                Actor.__f_m_zonesDirty(self) = true;
            }
        }

        // ---------------- ActorType / ActorModule ----------------
        [Restores("Core.Actors.ActorType", "Init")]
        public static void ActorType_Init(ActorType self, Actor a_actor) {
            foreach (var module in self.m_modules) {
                if (module == null) {
                    Core.Debugging.Log.Error(string.Format("Actor {0} has a null module", a_actor), null, null);
                    continue;
                }
                if (!module.CreateActor) module.Init(a_actor);
            }
            self.InitInternal(a_actor);
            if (self is IActionsModuleInjector injector) injector.TryAddActionsComponent(a_actor);
        }

        [Restores("Core.Actors.ActorModule", "Init")]
        public static void ActorModule_Init(ActorModule self, Actor a_actor) {
            self.InitInternal(a_actor);
            if (self is IActionsModuleInjector injector) injector.TryAddActionsComponent(a_actor);
        }

        [Restores("Core.Actors.ActorType", "InitChildren")]
        public static void ActorType_InitChildren(ActorType self, Actor a_actor, bool a_dontAddNonChildSubActors, bool a_newGhostObject, int a_rotation) {
            PositionModule.Component.LevelPosition position = default;
            if (PositionModule.Component.Components.TryGet(Actor.__f_m_id(a_actor), out var component)) {
                component.ResampleY(false);
                position = PositionModule.Component.__f_m_levelPosition(ref component);
            }
            self.InitModuleActors(a_actor, position, a_newGhostObject);
            self.InitSubActors(a_actor, position, a_dontAddNonChildSubActors, a_newGhostObject, a_rotation);
            foreach (var module in self.m_modules) module.PostInitChildrenInternal(a_actor);
        }

        // ---------------- ActorManager ----------------
        [Restores("Core.Actors.ActorManager", "AddActor")]
        public static void ActorManager_AddActor(ActorManager self, Actor a_actor) {
            self.m_actors.Add(Actor.__f_m_id(a_actor), a_actor);
            if (NetworkState.IsOnlineCoopHost)
                SingletonManager<ServerManager>.Instance.NewActors.Add(Actor.__f_m_id(a_actor));
            self.UpdateStaticActor(a_actor);
        }

        [Restores("Core.Actors.ActorManager", "UpdateStaticActor")]
        public static void ActorManager_UpdateStaticActor(ActorManager self, Actor a_actor) {
            var data = UID.__f_m_data(ref Actor.__f_m_staticUID(a_actor));
            if (data == null || data.Length != 2 || data[0] == 0 || data[1] == 0) return;
            self.m_uidToActors.TryAdd(Actor.__f_m_staticUID(a_actor), a_actor);
        }

        [Restores("Core.Actors.ActorManager", "RegisterActorType")]
        public static void ActorManager_RegisterActorType(ActorManager self, ActorType a_type, Actor a_actor) {
            var byType = self.m_actorsByType;
            byType.TryAdd(a_type, new HashSet<int>());
            int id = Actor.__f_m_id(a_actor);
            if (!byType[a_type].Add(id)) return;
            if (a_type is AgentActorType || a_type is PlayerActorType) {
                self.m_agents.Add(id);
                foreach (var tag in a_type.m_tags) {
                    if ((int)tag != 0x12) continue;
                    self.m_emergencies.Add(id);
                    break;
                }
            } else if (a_type is TreasureActorType) {
                self.m_treasures.Add(id);
            }
        }
    }
}
