using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Permissions;
using Core.Actors.Types;
using Core.Data;
using Core.Debugging;
using Core.Grids;
using Core.Level;
using Core.Level.InitData;
using Core.Managers;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // New-game town content: ActorManager.CreateLevel and the actor-from-level-data path it drives.
    public static class RestoredLevelCreate {
        // ---------------- ActorManager.CreateLevel ----------------
        [Restores("Core.Actors.ActorManager", "CreateLevel")]
        public static void CreateLevel(ActorManager self, LevelData.Level a_level, LevelData a_data) {
            // Static props / buildings placed in the level asset (an init-data PreApply may take over creation).
            foreach (var actorData in a_data.m_actorData) {
                bool ignoreDefaultCreate = false;
                if (a_data.TryGetInitData(actorData.InstanceUID, out var group)) {
                    foreach (var init in group.Data) {
                        init.PreApply(actorData, a_level, out bool ignore);
                        ignoreDefaultCreate |= ignore;
                    }
                }
                if (!ignoreDefaultCreate) self.CreateNewActor(actorData, a_level);
            }

            foreach (var zone in a_data.m_zoneData) self.CreateNewZoneActor(zone, a_level);

            // Pre-filled storage (one of each recipe ingredient, then plain items) created as child actors of the storage.
            foreach (var storage in a_data.m_storage) {
                int storageActor = self.GetActorWithStaticID(storage.Target.StaticTarget);
                if (storageActor <= 0) continue;
                if (!StorageModule.Component.Components.TryGetInChildren(storageActor, out var storageComp, out int storageId)) continue;
                var storagePos = PositionModule.Component.Components.Get(storageActor);
                var position = PositionModule.Component.__f_m_levelPosition(ref storagePos);
                foreach (var recipe in storage.Recipes) {
                    foreach (var ingredient in recipe.m_inputs) {
                        var item = ingredient.Item;
                        if (!storageComp.CanAdd(item, out _, true)) continue;
                        var created = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(item, position);
                        StorageModule.Component.Add(storageId, created.Id);
                        storageComp = StorageModule.Component.Components.Get(storageId);
                    }
                }
                foreach (var item in storage.Items) {
                    if (!storageComp.CanAdd(item, out _, true)) continue;
                    var created = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(item, position);
                    StorageModule.Component.Add(storageId, created.Id);
                    storageComp = StorageModule.Component.Components.Get(storageId);
                }
            }

            // Level init data targeted at specific static actors.
            foreach (var group in a_data.m_levelInitData) {
                int target = self.GetActorWithStaticID(group.Target.StaticTarget);
                if (target <= 0) continue;
                foreach (var init in group.Data) init.Apply(target);
            }

            // Townies: spawn each NPC at the nearest walkable cell to its home (else work) actor.
            GlobalVariableManager.Get<GlobalVars_Actors>();
            foreach (var townie in a_data.m_townies) {
                var def = townie.Townie;
                if (def == null) continue;
                int home = self.GetActorWithStaticID(townie.Home.StaticTarget);
                int work = self.GetActorWithStaticID(townie.Work.StaticTarget);
                var spawn = new PositionModule.Component.LevelPosition(Vector3.zero, a_level);
                int anchor = home > 0 ? home : work;
                if (anchor > 0 && PositionModule.Component.Components.TryGet(anchor, out var anchorPos))
                    spawn = PositionModule.Component.__f_m_levelPosition(ref anchorPos);
                var grid = SingletonManager<GridManager>.Instance.m_indexToGrid[a_level.LevelIndex];
                grid.TryGetNearestPathablePos(spawn, out var nearest, Core.Grids.Pathing.PathFilter.WALKABLE, -1, null, false, -1, false, typeof(PropActorType));
                var actor = def.CreateActor(nearest, true);
                PermissionsDef.AssignLevelPermissions(actor, townie);
            }
            Debug.Log("[Recovery] CreateLevel " + a_data.name + " level=" + a_level.LevelIndex + " actors=" + self.m_actors.Count);
        }

        // ---------------- ActorManager.CreateNewActor ----------------
        [Restores("Core.Actors.ActorManager", "CreateNewActor")]
        public static int CreateNewActor(ActorManager self, LevelData.ActorData a_actorData, LevelData.Level a_level) {
            var grid = a_actorData.Position;
            var position = new PositionModule.Component.LevelPosition(Vector3.zero + new Vector3(grid.x, 0f, grid.y), a_level);
            var type = a_actorData.Data;
            string name = type.m_threadSafeName;

            int id = self.GetNextFreeId();
            type.BeforeCreateInternal(position, false, 0);
            var actor = new Actor(name, id);
            self.AddActor(actor);
            self.RegisterActorType(type, actor);
            actor.Init(type, -1, null);
            PositionModule.Component.SetPosition(actor.Id, position, false, false, false);
            actor.OnCreated(true, true);
            actor.ActorType.InitChildren(actor, false, false, 0);
            self.OnActorCreated?.Invoke(actor);
            actor.StaticUID = a_actorData.InstanceUID;
            ActorUtils.ApplyComponentOverrides(actor, a_actorData.InitialComponentData);

            int heading = (int)a_actorData.Heading;
            if (heading != 0 && actor.ActorType.CanRotate && FootprintModule.Component.Components.TryGet(actor.Id, out var footprint)) {
                var prop = actor.ActorType as PropActorType;
                if (prop != null) prop.ClearTerrainPlacement(actor.Id, true);
                footprint.LocalRotation = heading;
                footprint.UpdateRotation();
                FootprintModule.Component.Components.Commit(footprint, true);
                RotationModule.Component.SetRotation(actor.Id, Quaternion.Euler(0f, heading, 0f));
                PositionModule.Component.SetPosition(actor.Id, position, true, false, true);
                if (prop != null) prop.RefreshTerrainPlacement(actor.Id, true);
            }

            var posComp = PositionModule.Component.Components.Get(actor.Id);
            posComp.ResampleY(false);
            PositionModule.Component.Components.Commit(posComp, true);
            return actor.Id;
        }

        // ---------------- ActorManager.CreateNewZoneActor ----------------
        // A zone is an actor at the origin whose custom footprint is the zone's filled cells.
        [Restores("Core.Actors.ActorManager", "CreateNewZoneActor")]
        public static void CreateNewZoneActor(ActorManager self, LevelData.ZoneData a_zoneData, LevelData.Level a_level) {
            var cells = new List<Vector2Int>();
            a_zoneData.Coordinates.GetFilledPoints(cells, true);
            var type = a_zoneData.Data;
            var position = new PositionModule.Component.LevelPosition(Vector3.zero + Vector3.zero, a_level);
            string name = type.m_threadSafeName;

            int id = self.GetNextFreeId();
            type.BeforeCreateInternal(position, false, 0);
            var actor = new Actor(name, id);
            self.AddActor(actor);
            self.RegisterActorType(type, actor);
            actor.Init(type, -1, null);
            PositionModule.Component.SetPosition(actor.Id, position, false, false, false);
            actor.OnCreated(true, true);
            actor.ActorType.InitChildren(actor, false, false, 0);
            self.OnActorCreated?.Invoke(actor);
            actor.StaticUID = a_zoneData.InstanceUID;

            if (!FootprintModule.Component.Components.TryGet(actor.Id, out var footprint)) return;
            FootprintModule.Component.__f_m_customFootprint(ref footprint) = cells;
            FootprintModule.Component.__f_m_hasCustomFootprint(ref footprint) = true;
            FootprintModule.Component.Components.Commit(footprint, true);
            PositionModule.Component.Components.TryGet(actor.Id, out var posComp);
            SingletonManager<GridManager>.Instance.MoveActor(actor.ActorType, a_level, a_level, actor.Id, ref posComp, ref footprint, true);
        }

        // Without this the id counter starts at 0 and level actors steal the reserved player ids (1-5).
        [Restores("Core.Actors.ActorManager", ".cctor")]
        public static void ActorManager_Cctor() => ActorManager.s_actorId = -1;

        [Restores("Core.Actors.ActorManager", "GetNextFreeId")]
        public static int GetNextFreeId(ActorManager self) {
            if (ActorManager.s_actorId == -1) ActorManager.s_actorId = 6;
            return ActorManager.s_actorId++;
        }

        // Native compares the second half unsigned (jbe), i.e. != 0: a negative second half is a valid UID.
        static bool IsValidUid(UID a_uid) {
            var data = UID.__f_m_data(ref a_uid);
            return data != null && data.Length == 2 && data[0] != 0 && data[1] != 0;
        }

        // LevelData.DataElement<T> is generic: its shared native body is not in the ISIL dump. The getter reads the only
        // UID field of the type (m_instanceUID); as a placeholder it returned an empty UID, so no level actor ever got
        // its static UID and every GetActorWithStaticID lookup (townie home / work, level init data) failed.
        [Restores("Core.Level.LevelData/DataElement`1", "get_InstanceUID")]
        public static UID DataElement_get_InstanceUID<T>(LevelData.DataElement<T> self) where T : ActorType =>
            LevelData.DataElement<T>.__f_m_instanceUID(self);

        // ---------------- actor tags ----------------
        [Restores("Core.Actors.ActorType", "get_Tags")]
        public static EActorTag[] ActorType_get_Tags(ActorType self) => self.m_tags;

        [Restores("Core.Actors.ActorType", "Is")]
        public static bool ActorType_Is(ActorType self, EActorTag a_tag) {
            var tags = self.m_tags;
            for (int i = 0; i < tags.Length; i++)
                if (tags[i] == a_tag) return true;
            return false;
        }

        [Restores("Core.Actors.ActorType", "IsAll")]
        public static bool ActorType_IsAll(ActorType self, EActorTag[] a_tag) {
            for (int i = 0; i < a_tag.Length; i++)
                if (!ActorType_Is(self, a_tag[i])) return false;
            return true;
        }

        [Restores("Core.Actors.ActorType", "IsAny")]
        public static bool ActorType_IsAny(ActorType self, EActorTag[] a_tag) {
            for (int i = 0; i < a_tag.Length; i++)
                if (ActorType_Is(self, a_tag[i])) return true;
            return false;
        }

        // Every actor whose type carries all of the given tags.
        [Restores("Core.Actors.ActorManager", "GetActorsWithTag")]
        public static void GetActorsWithTag(ActorManager self, ref List<Actor> a_actorCache, EActorTag[] a_tags) {
            foreach (var actor in self.m_actors.Values) {
                if (ActorType_IsAll(Actor.__f_m_actorType(actor), a_tags)) a_actorCache.Add(actor);
            }
        }

        [Restores("Core.Actors.ActorManager", "GetActorWithStaticID")]
        public static int GetActorWithStaticID(ActorManager self, UID a_sourceDestinationActor) {
            if (!IsValidUid(a_sourceDestinationActor)) return 0;
            return self.m_uidToActors.TryGetValue(a_sourceDestinationActor, out var actor) ? actor.Id : 0;
        }

        [Restores("Core.Actors.Actor", "set_StaticUID")]
        public static void Actor_SetStaticUID(Actor self, UID value) {
            Actor.__f_m_staticUID(self) = value;
            if (IsValidUid(value)) SingletonManager<ActorManager>.Instance.UpdateStaticActor(self);
        }

        [Restores("Core.Level.LevelData", "TryGetInitData")]
        public static bool TryGetInitData(LevelData self, UID a_id, out LevelInitData.Group a_group) {
            foreach (var group in self.m_levelInitData) {
                if (group.Target.LevelData == self && !(group.Target.StaticTarget != a_id)) {
                    a_group = group;
                    return true;
                }
            }
            a_group = null;
            return false;
        }

        // ---------------- ActorUtils.ApplyComponentOverrides ----------------
        static readonly Dictionary<Type, MethodInfo> s_commitByType = new Dictionary<Type, MethodInfo>();

        // Boxed IActorComponent.Commit(true): the per-struct Commit bodies are placeholders, so go straight to
        // the matching static ComponentCollection<T>.Commit.
        static void CommitBoxed(IActorComponent a_component) {
            var type = a_component.GetType();
            if (!s_commitByType.TryGetValue(type, out var commit)) {
                var collection = type.GetField("Components", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                var method = collection?.FieldType.GetMethod("Commit", new[] { type, typeof(bool) });
                commit = method;
                s_commitByType[type] = commit;
                if (commit != null) s_collectionField[type] = collection;
            }
            if (commit == null) { a_component.Commit(true); return; }
            commit.Invoke(s_collectionField[type].GetValue(null), new object[] { a_component, true });
        }
        static readonly Dictionary<Type, FieldInfo> s_collectionField = new Dictionary<Type, FieldInfo>();

        [Restores("Core.Actors.ActorUtils", "ApplyComponentOverrides")]
        public static void ApplyComponentOverrides(Actor a_actor, IActorComponent[] a_componentData) {
            if (a_componentData == null) return;
            foreach (var data in a_componentData) {
                var type = data.GetType();
                if (!a_actor.ComponentTypes.Contains(type))
                    Log.Error(LogFilters.Actors, string.Format("Level data has {0} component data for actor {1} which does not have that component type", type, a_actor));
                if (data is PositionModule.Component && a_actor.ParentId != -1)
                    throw new Exception(string.Format("{0} has a sub actor has a position component override - not allowed", a_actor));
                data.ActorId = a_actor.Id;
                CommitBoxed(data);
            }
        }

        // ---------------- PositionModule.Component.SetPosition ----------------
        static Vector3 WorldOf(ref PositionModule.Component.LevelPosition a_pos) =>
            PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref a_pos) == 0
                ? PositionModule.Component.LevelPosition.__bf_RawWorldPosition(ref a_pos)
                : PositionModule.Component.LevelPosition.__bf_RotatedWorldPosition(ref a_pos);

        [Restores("Core.Actors.Modules.PositionModule/Component", "SetPosition")]
        public static void SetPosition(int a_actorId, PositionModule.Component.LevelPosition a_position, bool a_updateGrid, bool a_sampleY, bool a_force) {
            var manager = SingletonManager<ActorManager>.Instance;
            if (!manager.m_actors.TryGetValue(a_actorId, out var actor)) return;
            if (!PositionModule.Component.Components.TryGet(a_actorId, out var current)) return;

            var newLevel = PositionModule.Component.LevelPosition.__f_m_level(ref a_position);
            if (a_sampleY) {
                float y = PositionModule.Component.SampleY(actor, newLevel, WorldOf(ref a_position));
                PositionModule.Component.LevelPosition.__f_m_position(ref a_position).y = y;
                PositionModule.Component.LevelPosition.__bf_RawWorldPosition(ref a_position).y = y;
                PositionModule.Component.LevelPosition.__bf_RotatedWorldPosition(ref a_position).y = y;
            }

            ref var oldPos = ref PositionModule.Component.__f_m_levelPosition(ref current);
            var oldLevel = PositionModule.Component.LevelPosition.__f_m_level(ref oldPos);
            // Native is the inlined Vector3 != operator (squared distance against 9.99999944E-11f, constant at 0x184807d38).
            bool moved = WorldOf(ref a_position) != WorldOf(ref oldPos) || !oldLevel.Equals(newLevel);
            if (!moved && !a_force) return;

            var updated = current;
            PositionModule.Component.__f_m_levelPosition(ref updated) = a_position;
            PositionModule.Component.Components.Commit(updated, true);

            if (a_updateGrid && FootprintModule.Component.Components.TryGet(a_actorId, out var footprint))
                SingletonManager<GridManager>.Instance.MoveActor(actor.ActorType, oldLevel, newLevel, a_actorId, ref updated, ref footprint, a_force);   // native passes the updated component

            // Children keep their local offsets and follow the parent's position and level.
            foreach (int child in actor.Children) {
                if (!PositionModule.Component.Components.TryGet(child, out var childComp)) continue;
                var childPos = PositionModule.Component.__f_m_levelPosition(ref childComp);
                var offsets = PositionModule.Component.LevelPosition.__f_m_localOffsets(ref childPos);
                var basePos = PositionModule.Component.LevelPosition.__f_m_position(ref a_position);
                PositionModule.Component.LevelPosition.__f_m_position(ref childPos) = basePos;
                PositionModule.Component.LevelPosition.__f_m_level(ref childPos) = newLevel;
                PositionModule.Component.LevelPosition.__bf_RawWorldPosition(ref childPos) = basePos + offsets;
                PositionModule.Component.LevelPosition.__bf_RotatedWorldPosition(ref childPos) = basePos + offsets;
                SetPosition(child, childPos, a_updateGrid, false, a_force);
            }
        }
    }
}
