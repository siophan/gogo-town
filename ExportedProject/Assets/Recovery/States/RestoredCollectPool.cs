using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.FluxOperations;
using Core.Collectables;
using Core.GameEvents.Collections;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Player;
using Core.Sim;
using Core.Sim.Systems;
using Core.Utils;
using Core.Visuals.Types;
using Unity.Profiling;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.Sim.Systems.GenericPooling (+PoolObject_Particles, +PoolObject_TerrainTile, PoolObject soft attach), translated from
    // isil-annotated/GenericPooling*.txt and the objdis output (GameAssembly 0x180bf9..0x180bfb). Already restored elsewhere
    // (RestoredCharacterVisuals.cs): .cctor, ReturnToPool, IsInPool, Pop, AddGameObjectToPool, GetGameObjectFromPool,
    // PoolObject_GameObject..ctor, PoolObject.ActivatePoolObject / ReturnToPool.
    // PoolObject..ctor(prefab, a_setInactive) is NOT restored: PoolObject is abstract and every placeholder subclass ctor chains to
    // it with (null, false), so a restored base ctor would Instantiate(null). Each subclass ctor helper does the base work instead.
    public static class RestoredCollectPoolPooling {
        const string T = "Core.Sim.Systems.GenericPooling";
        const string TPO = "Core.Sim.Systems.GenericPooling/PoolObject";
        const string TPP = "Core.Sim.Systems.GenericPooling/PoolObject_Particles";
        const string TPT = "Core.Sim.Systems.GenericPooling/PoolObject_TerrainTile";

        static Dictionary<GameObject, HashSet<GenericPooling.PoolObject>> Pool => GenericPooling.__f_pool();
        static List<GenericPooling.PoolObject_Particles> BurnDown => GenericPooling.__f_particleBurnDownList();
        static List<GenericPooling.PoolObject> SoftAttach => GenericPooling.__f_softAttachTracking();

        // Inlined PoolObject..ctor(prefab, a_setInactive).
        static void PoolObjectBase(GenericPooling.PoolObject self, GameObject prefab, bool a_setInactive) {
            self.keyID = prefab;
            self.GO = UnityEngine.Object.Instantiate(prefab);
            if (a_setInactive) self.GO.SetActive(false);
        }

        // ---------------- GenericPooling ----------------

        // base("Visual"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
        [Restores(T, ".ctor")]
        public static void Ctor(GenericPooling self) {
            SimSystem.__bf_Id(self) = "Visual";
            self.ProfileMarker = new ProfilerMarker("Visual System");
        }

        // Native inlines PoolObject_TerrainTile..ctor's caller pattern of AddGameObjectToPool.
        [Restores(T, "AddTerrainTileToPool")]
        public static void AddTerrainTileToPool(GameObject prefab, int num) {
            if (!Pool.TryGetValue(prefab, out var set)) {
                set = new HashSet<GenericPooling.PoolObject>();
                Pool[prefab] = set;
            }
            for (int i = 0; i < num; i++) {
                var poolObject = new GenericPooling.PoolObject_TerrainTile(prefab);
                GenericPooling.__f_totalMemberCount()++;
                set.Add(poolObject);
            }
        }

        [Restores(T, "GetTerrainTileFromPool")]
        public static GenericPooling.PoolObject_TerrainTile GetTerrainTileFromPool(GameObject prefab, int a_expandPoolIfEmpty) {
            if (Pool.TryGetValue(prefab, out var set) && set.Count > 0) {
                var tile = GenericPooling.Pop(set) as GenericPooling.PoolObject_TerrainTile;
                if (tile != null && tile.GO != null) {
                    tile.ActivatePoolObject();
                    return tile;
                }
                return GenericPooling.GetTerrainTileFromPool(prefab, a_expandPoolIfEmpty);
            }
            GenericPooling.AddTerrainTileToPool(prefab, a_expandPoolIfEmpty);
            return GenericPooling.GetTerrainTileFromPool(prefab, 1);
        }

        // Same body as GetGameObjectFromPool (native recursion goes to GetGameObjectFromPool, not to itself).
        [Restores(T, "GetGameObjectFromPoolDEBUG")]
        public static GenericPooling.PoolObject GetGameObjectFromPoolDEBUG(GameObject prefab, int a_expandPoolIfEmpty) {
            if (Pool.TryGetValue(prefab, out var set) && set.Count > 0) {
                var poolObject = GenericPooling.Pop(set);
                if (poolObject.GO != null) {
                    poolObject.ActivatePoolObject();
                    return poolObject;
                }
                return GenericPooling.GetGameObjectFromPool(prefab, a_expandPoolIfEmpty);
            }
            GenericPooling.AddGameObjectToPool(prefab, a_expandPoolIfEmpty);
            return GenericPooling.GetGameObjectFromPool(prefab, 1);
        }

        // Native inlines PoolObject_Particles..ctor (written here as the constructor call).
        [Restores(T, "AddParticleObjectToPool")]
        public static void AddParticleObjectToPool(GameObject prefab, int num) {
            if (!Pool.ContainsKey(prefab))
                Pool.Add(prefab, new HashSet<GenericPooling.PoolObject>());
            int count = num > 0 ? num : 1;
            HashSet<GenericPooling.PoolObject> set = Pool[prefab];
            for (int i = 0; i < count; i++) {
                var poolObject = new GenericPooling.PoolObject_Particles(prefab);
                GenericPooling.__f_totalMemberCount()++;
                set.Add(poolObject);
            }
        }

        [Restores(T, "GetParticleObjectFromPool")]
        public static GenericPooling.PoolObject_Particles GetParticleObjectFromPool(GameObject prefab, Transform parent, bool bImmediatelyPutInBurnList) {
            GenericPooling.PoolObject_Particles poolObject =
                GenericPooling.GetParticleObjectFromPool(prefab, Vector3.zero, Quaternion.identity, bImmediatelyPutInBurnList, 1);
            poolObject.SetSoftAttach(parent);
            return poolObject;
        }

        [Restores(T, "GetParticleObjectFromPool")]
        public static GenericPooling.PoolObject_Particles GetParticleObjectFromPool(GameObject prefab, Vector3 position, Quaternion rotation, bool bImmediatelyPutInBurnList, int a_expandPoolIfEmpty) {
            if (Pool.TryGetValue(prefab, out var set) && set.Count > 0) {
                var poolObject = GenericPooling.Pop(set) as GenericPooling.PoolObject_Particles;
                if (poolObject.GO != null) {
                    poolObject.GO.transform.position = position;
                    poolObject.GO.transform.rotation = rotation;
                    poolObject.ActivatePoolObject();
                    if (bImmediatelyPutInBurnList) GenericPooling.AddToParticleBurnDown(poolObject);
                    return poolObject;
                }
                return GenericPooling.GetParticleObjectFromPool(prefab, position, rotation, bImmediatelyPutInBurnList, a_expandPoolIfEmpty);
            }
            GenericPooling.AddParticleObjectToPool(prefab, a_expandPoolIfEmpty);
            return GenericPooling.GetParticleObjectFromPool(prefab, position, rotation, bImmediatelyPutInBurnList, 1);
        }

        [Restores(T, "AddToParticleBurnDown")]
        public static void AddToParticleBurnDown(GenericPooling.PoolObject_Particles poolObject) => BurnDown.Add(poolObject);

        [Restores(T, "RemoveParticleBurnDown")]
        public static void RemoveParticleBurnDown(GenericPooling.PoolObject_Particles poolObject) => BurnDown.Remove(poolObject);

        [Restores(T, "TickParticleBurnDown")]
        public static void TickParticleBurnDown() {
            for (int i = BurnDown.Count - 1; i >= 0; i--) {
                GenericPooling.PoolObject_Particles poolObject = BurnDown[i];
                if (poolObject.GO != null) {
                    if (poolObject.rootPS.IsAlive(true)) continue;
                    poolObject.ReturnToPool(true);
                }
                BurnDown.RemoveAt(i);
            }
        }

        [Restores(T, "ParticleBurnt")]
        public static bool ParticleBurnt(GenericPooling.PoolObject_Particles poolObject) {
            if (poolObject.GO != null) {
                if (poolObject.rootPS.IsAlive(true)) return false;
                poolObject.ReturnToPool(true);
            }
            return true;
        }

        [Restores(T, "AddToSoftAttachTracking")]
        public static void AddToSoftAttachTracking(GenericPooling.PoolObject poolObject) => SoftAttach.Add(poolObject);

        [Restores(T, "RemoveSoftAttachTracking")]
        public static void RemoveSoftAttachTracking(GenericPooling.PoolObject poolObject) => SoftAttach.Remove(poolObject);

        [Restores(T, "UpdateSoftAttachments")]
        public static void UpdateSoftAttachments() {
            for (int i = SoftAttach.Count - 1; i >= 0; i--) {
                if (!SoftAttach[i].UpdateSoftAttach())
                    SoftAttach.RemoveAt(i);
            }
        }

        // Native: TickParticleBurnDown() then an inlined UpdateSoftAttachments(). No base call.
        [Restores(T, "TickInternal")]
        public static void TickInternal(GenericPooling self) {
            GenericPooling.TickParticleBurnDown();
            GenericPooling.UpdateSoftAttachments();
        }

        // ---------------- PoolObject ----------------

        // Native adds to softAttachTracking directly (inlined List.Add, no Contains check), then tail-calls UpdateSoftAttach.
        [Restores(TPO, "SetSoftAttach")]
        public static void PoolObject_SetSoftAttach(GenericPooling.PoolObject self, Transform T) {
            self.softAttachTarget = T;
            SoftAttach.Add(self);
            self.UpdateSoftAttach();
        }

        [Restores(TPO, "UpdateSoftAttach")]
        public static bool PoolObject_UpdateSoftAttach(GenericPooling.PoolObject self) {
            if (self.softAttachTarget && self.GO) {
                Transform transform = self.GO.transform;
                transform.SetPositionAndRotation(self.softAttachTarget.position, self.softAttachTarget.rotation);
                return true;
            }
            return false;
        }

        // ---------------- PoolObject_Particles ----------------

        // base(prefab, true) is redone here (see the class comment).
        [Restores(TPP, ".ctor")]
        public static void Particles_Ctor(GenericPooling.PoolObject_Particles self, GameObject prefab) {
            PoolObjectBase(self, prefab, true);
            self.rootPS = self.GO.GetComponentInChildren<ParticleSystem>(true);
            self.rootPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        // Native inlines base.ActivatePoolObject (GO.SetActive(true)).
        [Restores(TPP, "ActivatePoolObject")]
        public static void Particles_ActivatePoolObject(GenericPooling.PoolObject_Particles self) {
            self.GO.SetActive(true);
            self.rootPS.Play(true);
        }

        // bImmediate: stop + clear, then the inlined base.ReturnToPool; otherwise stop emitting and burn down.
        [Restores(TPP, "ReturnToPool")]
        public static void Particles_ReturnToPool(GenericPooling.PoolObject_Particles self, bool bImmediate) {
            if (!bImmediate) {
                self.rootPS.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                GenericPooling.AddToParticleBurnDown(self);
                return;
            }
            self.rootPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            self.GO.SetActive(false);
            self.softAttachTarget = null;
            SoftAttach.Remove(self);
            GenericPooling.ReturnToPool(self);
        }

        // ---------------- PoolObject_TerrainTile ----------------

        // Field initialiser m_renderers, then base(prefab, false) (redone here, see the class comment).
        [Restores(TPT, ".ctor")]
        public static void TerrainTile_Ctor(GenericPooling.PoolObject_TerrainTile self, GameObject prefab) {
            GenericPooling.PoolObject_TerrainTile.__f_m_renderers(self) = new List<Renderer>();
            PoolObjectBase(self, prefab, false);
            if (self.GO) {
                List<Renderer> renderers = GenericPooling.PoolObject_TerrainTile.__f_m_renderers(self);
                self.GO.GetComponentsInChildren(true, renderers);
                foreach (Renderer renderer in renderers) renderer.forceRenderingOff = true;
            }
        }

        // No base call natively (the GameObject stays active; only rendering is toggled).
        [Restores(TPT, "ActivatePoolObject")]
        public static void TerrainTile_ActivatePoolObject(GenericPooling.PoolObject_TerrainTile self) {
            foreach (Renderer renderer in GenericPooling.PoolObject_TerrainTile.__f_m_renderers(self))
                renderer.forceRenderingOff = false;
        }

        [Restores(TPT, "ReturnToPool")]
        public static void TerrainTile_ReturnToPool(GenericPooling.PoolObject_TerrainTile self, bool bImmediate) {
            foreach (Renderer renderer in GenericPooling.PoolObject_TerrainTile.__f_m_renderers(self))
                renderer.forceRenderingOff = true;
            GenericPooling.ReturnToPool(self);
        }
    }

    // Core.Collectables.CollectableSystem, translated from isil-annotated/CollectableSystem.txt and objdis
    // (GameAssembly 0x180caf0e0..0x180cb0a00). GetActorTypeForCollectable is restored in RestoredCollectableTypeQueryCodex.cs.
    public static class RestoredCollectPoolCollectables {
        const string T = "Core.Collectables.CollectableSystem";

        [Restores(T, ".ctor")]
        public static void Ctor(CollectableSystem self) {
            self.CollectDistance = 2f;
            // base("Collectable System"): the placeholder ctor chains with a null id.
            SimSystem.__bf_Id(self) = "Collectable System";
            self.ProfileMarker = new ProfilerMarker("Collectable System System");
        }

        [Restores(T, ".cctor")]
        public static void Cctor() {
            CollectableSystem.CollectableQueue = new ComponentActorQueue<CollectableModule.Component>();
        }

        // Native inlines ComponentActorQueue.Dispose; no base call.
        [Restores(T, "ResetSystemInternal")]
        public static void ResetSystemInternal(CollectableSystem self) => CollectableSystem.CollectableQueue.Dispose();

        // No base call natively.
        [Restores(T, "OnGameStartInternal")]
        public static void OnGameStartInternal(CollectableSystem self, bool a_isNewGame) =>
            CollectableSystem.CollectableQueue.Populate(CollectableModule.Component.Components);

        // Native inlines TriggerEvent (identical body, called here).
        [Restores(T, "Collect")]
        public static void Collect(int a_collectableId, int a_playerId) {
            if (NetworkState.IsOnlineCoopClient) return;
            if (!CollectableModule.Component.Components.TryGet(a_collectableId, out CollectableModule.Component collectableC)) return;
            int target = SingletonManager<ActorManager>.Instance.HasActor(a_playerId, true) ? a_playerId : 1;
            ActorVisual_Collectable.OnCollected.Invoke(collectableC.ActorId);
            collectableC.Item.Collect(collectableC.ActorId, target, collectableC.Quantity, out int actualQuantity, out UID uid);
            SingletonManager<ActorManager>.Instance.DestroyActor(collectableC.ActorId, false);
            CollectableSystem.TriggerEvent(uid, target, actualQuantity);
        }

        // Native inlines ComponentActorQueue.GetAmountToProcess(20) / TryGetNextId.
        [Restores(T, "TickInternal")]
        public static void TickInternal(CollectableSystem self) {
            ComponentActorQueue<CollectableModule.Component> queue = CollectableSystem.CollectableQueue;
            int amount = queue.GetAmountToProcess(20);
            for (int i = 0; i < amount; i++) {
                if (!CollectableSystem.CollectableQueue.TryGetNextId(out int actorId)) continue;
                if (SingletonManager<ActorManager>.Instance.m_actorsToDestroy.Contains(actorId)) continue;
                CollectableModule.Component collectableC = CollectableModule.Component.Components.Get(actorId);
                if (self.ProcessCollectable(ref collectableC))
                    collectableC.Commit(true);
            }
        }

        [Restores(T, "ProcessCollectable")]
        public static bool ProcessCollectable(CollectableSystem self, ref CollectableModule.Component a_component) {
            bool changed = false;
            if (a_component.SpawnTime == 0) {
                // Native: virtual get_Data().LocalTime, inlined LocalTimeTicker.CalendarTime copy, MinuteCount.
                a_component.SpawnTime = TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).MinuteCount;
                changed = true;
            }
            if (FluxModule.Component.Components.Has(a_component.ActorId)) return changed;
            if (self.GetClosestPlayer(a_component.ActorId, out int playerId, out float distance) && self.CollectDistance >= distance) {
                // Native fetches the position component here and never reads it.
                PositionModule.Component.Components.Get(a_component.ActorId);
                FluxOp_Collectable.From(a_component.ActorId, playerId);
                return changed;
            }
            if (a_component.Source != null && a_component.Source.ExpireTime > 0) {
                int now = TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).MinuteCount;
                if (a_component.Source.ExpireTime + a_component.SpawnTime < now) {
                    SingletonManager<ActorManager>.Instance.DestroyActor(a_component.ActorId, false);
                    return false;
                }
            }
            return changed;
        }

        [Restores(T, "TriggerEvent")]
        public static void TriggerEvent(UID a_guid, int a_targetActor, int a_quantity) {
            if (a_quantity == 0) return;
            bool isPlayer = a_targetActor >= 1 && a_targetActor <= 4;
            GameEvent_Tally.Trigger("COLLECT_ITEM", isPlayer ? a_targetActor : 1, a_quantity, a_guid);
        }

        [Restores(T, "GetClosestPlayer")]
        public static bool GetClosestPlayer(CollectableSystem self, int a_target, out int a_playerId, out float a_distance) {
            a_playerId = -1;
            a_distance = float.PositiveInfinity;
            foreach (int playerId in SingletonManager<PlayerManager>.Instance.ActiveActorIds) {
                if (!GridHelper.TryGetDistanceOnSameLevel(a_target, playerId, out float distance)) continue;
                if (a_distance > distance) {
                    a_distance = distance;
                    a_playerId = playerId;
                }
            }
            return a_playerId != -1;
        }

        // Launches from the source's footprint centre: start = UnityWorldPosition + offset, landing position built with the
        // inlined LevelPosition(WorldPosition + offset, level) constructor.
        [Restores(T, "CreateCollectableForType")]
        public static Actor CreateCollectableForType(int a_sourceActor, ICollectable a_collectable, int a_quantity) {
            ActorType type = CollectableSystem.GetActorTypeForCollectable(a_collectable);
            if (type == null) throw new Exception(string.Format("No type registered for {0}", a_collectable));
            Vector2 offset = FootprintModule.GetCentreOffset(a_sourceActor);
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_sourceActor);
            Vector3 offset3 = new Vector3(offset.x, 0f, offset.y);
            Vector3 startPosition = posC.UnityWorldPosition + offset3;
            ref LevelPosition sourcePos = ref PositionModule.Component.__f_m_levelPosition(ref posC);
            LevelPosition position = new LevelPosition(sourcePos.WorldPosition + offset3, LevelPosition.__f_m_level(ref sourcePos));
            Actor actor = SingletonManager<ActorManager>.Instance.CreateAndLaunchActor(a_sourceActor, type, position, 0.2f, 0.9f,
                startPosition, out FluxOp_ItemLaunch flux, true, -1f);
            flux.m_params.StartArcHeight = 4f;
            flux.m_params.MoveSpeed = 0.65f;
            CollectableModule.Component.SetContents(actor.Id, a_collectable, a_quantity);
            return actor;
        }

        [Restores(T, "CreateCollectableForType")]
        public static Actor CreateCollectableForType(int a_sourceActor, float a_minOffset, float a_maxOffset, ICollectable a_collectable, int a_quantity) {
            ActorType type = CollectableSystem.GetActorTypeForCollectable(a_collectable);
            if (type == null) throw new Exception(string.Format("No type registered for {0}", a_collectable));
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_sourceActor);
            Vector3 startPosition = posC.UnityWorldPosition;
            Actor actor = SingletonManager<ActorManager>.Instance.CreateAndLaunchActor(a_sourceActor, type,
                PositionModule.Component.__f_m_levelPosition(ref posC), a_minOffset, a_maxOffset, startPosition,
                out FluxOp_ItemLaunch flux, true, -1f);
            flux.m_params.StartArcHeight = 4f;
            flux.m_params.MoveSpeed = 0.65f;
            CollectableModule.Component.SetContents(actor.Id, a_collectable, a_quantity);
            return actor;
        }
    }
}
