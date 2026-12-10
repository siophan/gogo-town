using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Makers;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Permissions;
using Core.Actors.Types;
using Core.Calendar;
using Core.Common;
using Core.Data;
using Core.Events;
using Core.GameData;
using Core.Grids;
using Core.InputOutput;
using Core.Managers;
using Core.Managers.Common;
using Core.Produce;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Core.Transitions;
using Core.Utils;
using Core.Zones;
using Unity.Profiling;
using UnityEngine;
using IRD = Core.Actors.Actions.Scheduling.IndustryResourceData;
using D = Core.Actors.Actions.Scheduling.IndustryResourceData.Data;
using StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;
using PosC = Core.Actors.Modules.PositionModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using OwnerC = Core.Actors.Modules.OwnerModule.Component;
using AutoForagerC = Core.Actors.Modules.AutoForagerModule.Component;

namespace GGT.Recovery.States {
    // IndustryResourceData (ISIL IndustryResourceData.txt): runtime data that keeps one Data record per zone anchor and feeds
    // it the world events (actors created / destroyed / moved, zone footprint and transition changes, items dropped or stored).
    public static class RestoredIndustryRes {
        const string T = "Core.Actors.Actions.Scheduling.IndustryResourceData";

        static InputOutputData IOData =>
            InputOutputSO.Instance.__f_m_inputOutputData(SingletonManager<GameDataManager>.Instance.m_inputOutput);

        [Restores(T, ".cctor")]
        public static void Cctor() {
            IRD.__f_s_genericProfiler() = new ProfilerMarker("IndustryResourceData");
        }

        [Restores(T, ".ctor")]
        public static void Ctor(IRD self) {
            IRD.__f_m_industryData(self) = new Dictionary<int, D>();
            RegisterEventListeners(self);
            SingletonManager<CalendarManager>.Instance.OnNewMinute.AddListener(self.EVENT_OnNewMinute);
        }

        [Restores(T, "Dispose")]
        public static void Dispose(IRD self) {
            DeregisterEventListeners(self);
            SingletonManager<CalendarManager>.Instance.OnNewMinute.RemoveListener(self.EVENT_OnNewMinute);
        }

        [Restores(T, "EVENT_OnNewMinute")]
        public static void EVENT_OnNewMinute(IRD self) {
            foreach (D data in IRD.__f_m_industryData(self).Values)
                RestoredIndustryResData.RebuildIfDirty(data);
        }

        [Restores(T, "RegisterEventListeners")]
        public static void RegisterEventListeners(IRD self) {
            SingletonManager<ActorManager>.Instance.OnActorCreated.AddListener(self.EVENT_OnActorCreated);
            SingletonManager<ActorManager>.Instance.OnActorDestroying.AddListener(self.EVENT_OnActorDestroyed);
            GlobalEvents.OnPropZonesChanged.AddListener(self.EVENT_OnPropZonesChanged);
            GlobalEvents.OnPropMoved.AddListener(self.EVENT_OnPropMoved);
            GlobalEvents.OnZoneCellModified.AddListener(self.EVENT_OnZoneFootprintModified);
            GlobalEvents.OnZoneTransitionUpdated.AddListener(self.EVENT_OnZoneTransitionUpdated);
            GlobalEvents.OnItemEnterStorage.AddListener(self.EVENT_OnItemEnterStorage);
            GlobalEvents.OnItemDropped.AddListener(self.EVENT_OnItemDropped);
            InputOutputData.OnDesiresUpdated.AddListener(self.EVENT_OnDesiresUpdated);
        }

        [Restores(T, "DeregisterEventListeners")]
        public static void DeregisterEventListeners(IRD self) {
            SingletonManager<ActorManager>.Instance.OnActorCreated.RemoveListener(self.EVENT_OnActorCreated);
            SingletonManager<ActorManager>.Instance.OnActorDestroying.RemoveListener(self.EVENT_OnActorDestroyed);
            GlobalEvents.OnPropZonesChanged.RemoveListener(self.EVENT_OnPropZonesChanged);
            GlobalEvents.OnPropMoved.RemoveListener(self.EVENT_OnPropMoved);
            GlobalEvents.OnZoneCellModified.RemoveListener(self.EVENT_OnZoneFootprintModified);
            GlobalEvents.OnZoneTransitionUpdated.RemoveListener(self.EVENT_OnZoneTransitionUpdated);
            GlobalEvents.OnItemEnterStorage.RemoveListener(self.EVENT_OnItemEnterStorage);
            GlobalEvents.OnItemDropped.RemoveListener(self.EVENT_OnItemDropped);
            InputOutputData.OnDesiresUpdated.RemoveListener(self.EVENT_OnDesiresUpdated);
        }

        [Restores(T, "EVENT_OnActorCreated")]
        public static void EVENT_OnActorCreated(IRD self, Actor a_obj) {
            using (IRD.__f_s_genericProfiler().Auto()) {
                if (!ShouldTrackActor(self, a_obj)) return;
                foreach (D data in IRD.__f_m_industryData(self).Values)
                    RestoredIndustryResData.TryAddNewActor(data, a_obj);
            }
        }

        [Restores(T, "EVENT_OnActorDestroyed")]
        public static void EVENT_OnActorDestroyed(IRD self, int a_obj) {
            using (IRD.__f_s_genericProfiler().Auto()) {
                foreach (D data in IRD.__f_m_industryData(self).Values)
                    RestoredIndustryResData.TryRemoveActor(data, a_obj);
            }
        }

        [Restores(T, "EVENT_OnPropZonesChanged")]
        public static void EVENT_OnPropZonesChanged(IRD self, int a_id, HashSet<int> a_oldZones, HashSet<int> a_newZones) {
            using (IRD.__f_s_genericProfiler().Auto()) {
                foreach (D data in IRD.__f_m_industryData(self).Values)
                    RestoredIndustryResData.OnZoneChange(data, a_id, a_newZones);
            }
        }

        [Restores(T, "EVENT_OnPropMoved")]
        public static void EVENT_OnPropMoved(IRD self, int a_id, LevelPosition a_new) {
            using (IRD.__f_s_genericProfiler().Auto()) {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_id, out Actor actor)) return;
                // inlined Actor.GetZonesNoEvent
                if (Actor.__f_m_zonesDirty(actor)) actor.RefreshZones(false);
                HashSet<int> zones = Actor.__f_m_zones(actor);
                foreach (D data in IRD.__f_m_industryData(self).Values) {
                    if (data.ManagerId != a_id) {
                        RestoredIndustryResData.OnZoneChange(data, a_id, zones);
                    } else if (!ZonedPropActorType.IsInSameZone(data.AnchorId, data.ManagerId, true)) {
                        data.ManagerId = -1;
                        D.__f_m_possiblePendingUpdates(data) = true;
                    }
                }
            }
        }

        [Restores(T, "EVENT_OnZoneFootprintModified")]
        public static void EVENT_OnZoneFootprintModified(IRD self, int a_zoneId, GridManager.Grid a_grid, int a_cellIndex, bool a_isAdd) {
            using (IRD.__f_s_genericProfiler().Auto()) {
                foreach (D data in IRD.__f_m_industryData(self).Values) {
                    if (a_isAdd) RestoredIndustryResData.EVENT_OnZoneFootprintAdded(data, a_zoneId, a_grid, a_cellIndex);
                    else RestoredIndustryResData.EVENT_OnZoneFootprintRemoved(data, a_zoneId, a_grid, a_cellIndex);
                }
            }
        }

        [Restores(T, "EVENT_OnZoneTransitionUpdated")]
        public static void EVENT_OnZoneTransitionUpdated(IRD self, int a_transitionId, int a_zoneId, bool a_isAdd) {
            using (IRD.__f_s_genericProfiler().Auto()) {
                foreach (D data in IRD.__f_m_industryData(self).Values)
                    RestoredIndustryResData.EVENT_OnZoneTransitionUpdated(data, a_transitionId, a_zoneId, a_isAdd);
            }
        }

        [Restores(T, "EVENT_OnItemEnterStorage")]
        public static void EVENT_OnItemEnterStorage(IRD self, int a_id, int a_storageId) {
            using (IRD.__f_s_genericProfiler().Auto()) {
                foreach (D data in IRD.__f_m_industryData(self).Values)
                    RestoredIndustryResData.RemoveGroundItem(data, a_id);
            }
        }

        [Restores(T, "EVENT_OnItemDropped")]
        public static void EVENT_OnItemDropped(IRD self, int a_id, int a_storageId) {
            using (IRD.__f_s_genericProfiler().Auto()) {
                foreach (D data in IRD.__f_m_industryData(self).Values)
                    RestoredIndustryResData.OnItemDropped(data, a_id, a_storageId); // inlined natively
            }
        }

        [Restores(T, "EVENT_OnDesiresUpdated")]
        public static void EVENT_OnDesiresUpdated(IRD self, InputOutputData a_data) {
            using (IRD.__f_s_genericProfiler().Auto()) {
                foreach (D data in IRD.__f_m_industryData(self).Values)
                    D.__f_m_possiblePendingUpdates(data) = true;
            }
        }

        [Restores(T, "ShouldTrackActor")]
        public static bool ShouldTrackActor(IRD self, Actor a_actor) {
            ActorType type = a_actor.ActorType;
            if (!(type is PropActorType || type is ItemActorType || type is ModuleActorType || type is AgentActorType)) return false;
            return !GhostingModule.Component.Components.Has(a_actor.Id);
        }

        [Restores(T, "IsTrackedActorType")]
        public static bool IsTrackedActorType(IRD self, ActorType a_type) {
            return a_type is PropActorType || a_type is ItemActorType || a_type is ModuleActorType || a_type is AgentActorType;
        }

        [Restores(T, "GetOrCreateData")]
        public static D GetOrCreateData(IRD self, int a_anchorId) {
            if (!ZoneAnchorModule.Component.Components.TryGet(a_anchorId, out _))
                throw new Exception(string.Format("IndustryResourceData should be used on an Anchor -> {0}", a_anchorId));
            if (!IRD.__f_m_industryData(self).TryGetValue(a_anchorId, out D data)) {
                data = new D(a_anchorId);
                IRD.__f_m_industryData(self)[a_anchorId] = data;
                return data;
            }
            RestoredIndustryResData.RebuildIfDirty(data);
            return data;
        }

        [Restores(T, "TryGetDataForIndustry")]
        public static bool TryGetDataForIndustry(int a_owner, out D a_data) {
            a_data = null;
            if (SingletonManager<RuntimeDataManager>.Instance.TryGetData<IRD>(out IRD ird)
                && ZoneUtils.TryGetZoneAnchorForZoneManagement(a_owner, out int anchor)) {
                a_data = ird.GetOrCreateData(anchor);
                return true;
            }
            return false;
        }

        [Restores(T, "GetAnchorSources")]
        public static void GetAnchorSources(ItemActorType a_type, ref Dictionary<int, List<int>> a_sources) {
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData<IRD>(out IRD ird)) return;
            InputOutputData io = IOData;
            using (ThreadSafeListPool<int>.Get(out List<int> anchors)) {
                ZoneAnchorModule.Component.Components.GetActors(anchors);
                foreach (int anchor in anchors) {
                    D data = ird.GetOrCreateData(anchor);
                    if (!data.AllResources.Contains(a_type)) continue;
                    if (RestoredIndustryResData.IsExcludedResource(data, a_type)) continue;
                    foreach (int id in data.AllZoneActors) {
                        if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                        if (!io.DoesActorOutput(id, a_type)) continue;
                        a_sources.TryAdd(anchor, new List<int>());
                        a_sources[anchor].Add(actor.Id);
                    }
                }
            }
        }

        [Restores(T, "IsIndustryManagedActor")]
        public static bool IsIndustryManagedActor(int a_actorId, ItemActorType a_type) {
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData<IRD>(out IRD ird)) return false;
            using (ThreadSafeListPool<int>.Get(out List<int> anchors)) {
                ZoneAnchorModule.Component.Components.GetActors(anchors);
                foreach (int anchor in anchors) {
                    D data = ird.GetOrCreateData(anchor);
                    if (!data.AllResources.Contains(a_type)) continue;
                    if (RestoredIndustryResData.IsExcludedResource(data, a_type)) continue;
                    if (data.AllZoneActors.Contains(a_actorId)) return true;
                }
                return false;
            }
        }
    }

    // IndustryResourceData.Data (ISIL IndustryResourceData_NestedType_Data.txt): everything one zone anchor knows about its
    // industry: actors inside the linked zones sorted into makers / producers / foragers / storage / actions / ground items,
    // the item types they can supply, and the demand table the industry schedule manager reads.
    public static class RestoredIndustryResData {
        const string T = "Core.Actors.Actions.Scheduling.IndustryResourceData/Data";

        static InputOutputSO.Instance IO => SingletonManager<GameDataManager>.Instance.m_inputOutput;

        [Restores(T, ".cctor")]
        public static void Cctor() {
            D.__f_s_cacheIndustryResources() = new ProfilerMarker("IndustryResourceData.CacheIndustryResources");
            D.__f_s_getPriorityResources() = new ProfilerMarker("IndustryResourceData.GetPriorityResources");
            D.__f_s_getPriorityResources_Locked() = new ProfilerMarker("IndustryResourceData.s_getPriorityResources_Locked");
        }

        [Restores(T, ".ctor")]
        public static void Ctor(D self, int a_anchorId) {
            self.OnDataUpdated = new Callback();
            D.__f_m_ignoredActorTypes(self) = new HashSet<ItemActorType>();
            self.AllResources = new HashSet<ItemActorType>();
            self.HarvestableResources = new HashSet<ItemActorType>();
            self.GroundResources = new HashSet<ItemActorType>();
            self.MakerResources = new HashSet<ItemActorType>();
            self.ProducerOutputStorage = new HashSet<int>();
            self.CanDepositStorage = new HashSet<int>();
            self.CanWithdrawStorage = new HashSet<int>();
            self.ToolDocks = new HashSet<int>();
            self.Makers = new Dictionary<int, MakerModule.Ref>();
            self.AutoForagers = new List<int>();
            self.Producers = new List<int>();
            self.GroundItems = new HashSet<int>();
            self.GroundItemsByType = new Dictionary<ItemActorType, HashSet<int>>();
            self.AllZoneActors = new HashSet<int>();
            D.__f_m_actions(self) = new HashSet<int>();
            self.ActionsByMap = new Dictionary<ActionMap, HashSet<int>>();
            self.ActionsByArchetype = new Dictionary<ActionArchetype, HashSet<int>>();
            D.__f_m_resourceDemand(self) = new Dictionary<ItemActorType, int>();
            D.__f_m_resourceDemandMet(self) = new Dictionary<ItemActorType, float>();
            D.__f_m_sortedHighPriorityDemand(self) = new List<ItemActorType>();
            D.__f_m_excessItems(self) = new List<ItemActorType>();
            D.__f_m_linkedZones(self) = new HashSet<int>();
            D.__bf_AnchorId(self) = a_anchorId;
            // CacheAllZoneData() and the body of RebuildIfDirty(), both inlined (the rebuild is unconditional here)
            CacheAllZoneData(self);
            D.__f_m_possiblePendingUpdates(self) = false;
            CacheIndustryResources(self);
            GetPriorityResources(self, -1);
            if (self.OnDataUpdated != null) self.OnDataUpdated.Invoke();
        }

        [Restores(T, "SetManager")]
        public static void SetManager(D self, int a_managerId) {
            self.ManagerId = a_managerId;
            D.__f_m_possiblePendingUpdates(self) = true;
        }

        [Restores(T, "OnManagerChanged")]
        public static void OnManagerChanged(D self, int a_oldManager, int a_newManager) {
            D.__f_m_possiblePendingUpdates(self) = true;
        }

        [Restores(T, "ClearBaseData")]
        public static void ClearBaseData(D self) {
            self.AllResources.Clear();
            self.MakerResources.Clear();
            self.HarvestableResources.Clear();
            self.GroundResources.Clear();
            self.ProducerOutputStorage.Clear();
            self.CanDepositStorage.Clear();
            self.CanWithdrawStorage.Clear();
            self.ToolDocks.Clear();
            self.Makers.Clear();
            self.AutoForagers.Clear();
            self.Producers.Clear();
            self.GroundItems.Clear();
            self.GroundItemsByType.Clear();
            self.AllZoneActors.Clear();
            D.__f_m_actions(self).Clear();
            self.ActionsByMap.Clear();
            self.ActionsByArchetype.Clear();
            D.__f_m_resourceDemand(self).Clear();
            D.__f_m_resourceDemandMet(self).Clear();
            D.__f_m_sortedHighPriorityDemand(self).Clear();
            D.__f_m_excessItems(self).Clear();
        }

        [Restores(T, "IsMaker")]
        public static bool IsMaker(D self, int a_actorId) {
            foreach (KeyValuePair<int, MakerModule.Ref> kv in self.Makers) {
                MakerModule.Ref r = kv.Value;
                // inlined MakerModule.Ref.IsMakerId
                if (r.MakerId == a_actorId || r.InputId == a_actorId || r.OutputId == a_actorId) return true;
            }
            return false;
        }

        [Restores(T, "IsDesiredForMaker")]
        public static bool IsDesiredForMaker(D self, ItemActorType a_type) {
            using (ThreadSafeListPool<ItemActorType>.Get(out List<ItemActorType> list))
                return IsDesiredForMaker(self, a_type, ref list);
        }

        [Restores(T, "IsDesiredForMaker")]
        public static bool IsDesiredForMaker(D self, ItemActorType a_type, ref List<ItemActorType> a_recursiveChecked) {
            // native never adds to a_recursiveChecked
            if (a_recursiveChecked.Contains(a_type)) return false;
            if (!InputOutputSO.Instance.__f_m_inputOutputData(IO).Desires.TryGetValue(a_type, out Dictionary<ItemActorType, int> desires)) return false;
            foreach (KeyValuePair<ItemActorType, int> kv in desires) {
                if (kv.Value <= 0) continue;
                if (D.__f_m_resourceDemand(self).TryGetValue(kv.Key, out int demand) && demand > 0) return true;
                if (!desires.ContainsKey(kv.Key)) continue;
                if (IsDesiredForMaker(self, kv.Key, ref a_recursiveChecked)) return true;
            }
            return false;
        }

        [Restores(T, "RebuildIfDirty")]
        public static void RebuildIfDirty(D self) {
            if (!D.__f_m_possiblePendingUpdates(self)) return;
            D.__f_m_possiblePendingUpdates(self) = false;
            CacheIndustryResources(self);
            GetPriorityResources(self, -1);
            if (self.OnDataUpdated != null) self.OnDataUpdated.Invoke();
        }

        [Restores(T, "CacheAllZoneData")]
        public static void CacheAllZoneData(D self) {
            FindLinkedZones(self);
            GetAllActorsInZone(self);
        }

        [Restores(T, "FindLinkedZones")]
        public static void FindLinkedZones(D self) {
            D.__f_m_linkedZones(self).Clear();
            ZonedPropActorType.GetZones(self.AnchorId, true, ref D.__f_m_linkedZones(self));
        }

        [Restores(T, "GetAllActorsInZone")]
        public static void GetAllActorsInZone(D self) {
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                foreach (int zone in D.__f_m_linkedZones(self))
                    ZonedPropActorType.GetAllActorsInZone(zone, ref actors);
                ClearBaseData(self);
                foreach (int actor in actors)
                    TryAddNewActor(self, actor);
            }
        }

        [Restores(T, "FlagPotentialUpdate")]
        public static void FlagPotentialUpdate(D self) {
            D.__f_m_possiblePendingUpdates(self) = true;
        }

        [Restores(T, "ShouldTrackActor")]
        public static bool ShouldTrackActor(D self, ActorType a_type) {
            return a_type is PropActorType || a_type is ItemActorType || a_type is ModuleActorType || a_type is AgentActorType;
        }

        [Restores(T, "TryAddNewActor")]
        public static void TryAddNewActor(D self, int a_actorId) {
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor))
                TryAddNewActor(self, actor);
        }

        [Restores(T, "TryAddNewActor")]
        public static void TryAddNewActor(D self, Actor a_actor) {
            HashSet<int> linkedZones = D.__f_m_linkedZones(self);
            // inlined Actor.Zones
            if (Actor.__f_m_zonesDirty(a_actor)) a_actor.RefreshZones(true);
            if (!linkedZones.ContainsAny(Actor.__f_m_zones(a_actor))) return;
            int id = a_actor.Id;
            if (self.AllZoneActors.Contains(id)) return;
            ActorType type = a_actor.ActorType;
            if (GhostingModule.Component.Components.Has(a_actor.Id)) return;
            if (!(type is PropActorType || type is ItemActorType || type is ModuleActorType || type is AgentActorType)) return;

            bool added = false;
            if (type is AgentActorType) {
                if (a_actor.ActorType.HasModule<ProducerModule>(out _)) {
                    self.Producers.Add(a_actor.Id);
                    added = true;
                }
            }
            if (type is ItemActorType itemType && Actor.__f_m_parentId(a_actor) <= 0) {
                AddGroundItem(self, a_actor.Id, itemType);
                self.AllZoneActors.Add(id);
                D.__f_m_possiblePendingUpdates(self) = true;
                return;
            }
            if (type is PropActorType || type is ModuleActorType) {
                if (type.HasModule<OwnerModule>(out OwnerModule ownerModule) && ownerModule.OwnZoneTasks) {
                    self.ManagerId = a_actor.Id;
                    D.__f_m_possiblePendingUpdates(self) = true;
                    added = true;
                }
                if (type.HasModule(typeof(MakerModule))) {
                    Dictionary<int, MakerModule.Ref> makers = self.Makers;
                    int makerId = a_actor.Id;
                    // inlined MakerModule.Ref..ctor(int)
                    MakerModule.Ref makerRef = default;
                    makerRef.MakerId = makerId;
                    makerRef.InputId = InventoryModuleHelper.GetInputStorage(makerId);
                    makerRef.OutputId = InventoryModuleHelper.GetOutputStorage(a_actor.Id);
                    makers.Add(makerId, makerRef);
                    added = true;
                }
                if (type.HasModule(typeof(AutoForagerModule))) {
                    self.AutoForagers.Add(a_actor.Id);
                    added = true;
                }
                if (type.HasModule(typeof(ToolStationModule))) {
                    self.ToolDocks.Add(id);
                    added = true;
                }
                GlobalVariableManager.TryGet<GlobalVars_Permissions>(out GlobalVars_Permissions permissions);
                if (StorageC.Components.TryGet(id, out StorageC storage) && !ActorUtils.RootHasModule<MakerModule>(id)) {
                    PermissionsGroupDef deposit = StorageModule.__f_m_allowedToDeposit(storage.Source);
                    if (deposit != null && StorageModule.__f_m_allowedToDeposit(storage.Source).CheckPermissions(permissions.WorkPermission)) {
                        self.CanDepositStorage.Add(id);
                        added = true;
                    }
                    PermissionsGroupDef withdraw = StorageModule.__f_m_allowedToWithdraw(storage.Source);
                    if (withdraw != null && StorageModule.__f_m_allowedToWithdraw(storage.Source).CheckPermissions(permissions.WorkPermission)) {
                        self.CanWithdrawStorage.Add(id);
                        if (type.HasModule(typeof(ProducerOutputModule)))
                            self.ProducerOutputStorage.Add(id);
                        added = true;
                    }
                }
                if (ActionsModule.Component.Components.Has(id)) {
                    using (ThreadSafeHashSetPool<ActionMap>.Get(out HashSet<ActionMap> maps))
                    using (ThreadSafeHashSetPool<ActionArchetype>.Get(out HashSet<ActionArchetype> archetypes)) {
                        if (ActionKnowledgeSystem.Instance.HasPermission(id, permissions.WorkPermission, ref maps, ref archetypes)) {
                            foreach (ActionMap map in maps) {
                                self.ActionsByMap.TryAdd(map, new HashSet<int>());
                                self.ActionsByMap[map].Add(id);
                            }
                            foreach (ActionArchetype archetype in archetypes) {
                                self.ActionsByArchetype.TryAdd(archetype, new HashSet<int>());
                                self.ActionsByArchetype[archetype].Add(id);
                            }
                            D.__f_m_actions(self).Add(id);
                            added = true;
                        }
                    }
                }
            }
            if (!added) return;
            self.AllZoneActors.Add(id);
            D.__f_m_possiblePendingUpdates(self) = true;
        }

        [Restores(T, "AddGroundItem")]
        public static void AddGroundItem(D self, int a_actorId, ItemActorType a_type) {
            self.GroundItems.Add(a_actorId);
            self.GroundItemsByType.TryAdd(a_type, new HashSet<int>());
            self.GroundItemsByType[a_type].Add(a_actorId);
            D.__f_m_possiblePendingUpdates(self) = true;
        }

        [Restores(T, "RemoveGroundItem")]
        public static void RemoveGroundItem(D self, int a_actorId) {
            if (!self.GroundItems.Remove(a_actorId)) return;
            foreach (KeyValuePair<ItemActorType, HashSet<int>> kv in self.GroundItemsByType)
                kv.Value.Remove(a_actorId);
            D.__f_m_possiblePendingUpdates(self) = true;
        }

        [Restores(T, "TryRemoveActor")]
        public static void TryRemoveActor(D self, int a_actorId) {
            RemoveGroundItem(self, a_actorId);
            if (!self.AllZoneActors.Contains(a_actorId)) return;
            self.AllZoneActors.Remove(a_actorId);
            if (a_actorId == self.ManagerId) {
                self.ManagerId = -1;
                D.__f_m_possiblePendingUpdates(self) = true;
            }
            self.Producers.Remove(a_actorId);
            self.GroundItems.Remove(a_actorId);
            self.Makers.Remove(a_actorId);
            self.AutoForagers.Remove(a_actorId);
            self.ToolDocks.Remove(a_actorId);
            self.CanDepositStorage.Remove(a_actorId);
            self.CanWithdrawStorage.Remove(a_actorId);
            self.ProducerOutputStorage.Remove(a_actorId);
            D.__f_m_actions(self).Remove(a_actorId);
            foreach (KeyValuePair<ItemActorType, HashSet<int>> kv in self.GroundItemsByType)
                kv.Value.Remove(a_actorId);
            foreach (KeyValuePair<ActionMap, HashSet<int>> kv in self.ActionsByMap)
                kv.Value.Remove(a_actorId);
            foreach (KeyValuePair<ActionArchetype, HashSet<int>> kv in self.ActionsByArchetype)
                kv.Value.Remove(a_actorId);
            D.__f_m_possiblePendingUpdates(self) = true;
        }

        [Restores(T, "OnItemDropped")]
        public static void OnItemDropped(D self, int a_id, int a_storageId) {
            if (!ZonedPropActorType.IsInZone(a_id, D.__f_m_linkedZones(self))) return;
            if (SingletonManager<ActorManager>.Instance.GetActorType(a_id) is ItemActorType itemType)
                AddGroundItem(self, a_id, itemType);
        }

        [Restores(T, "OnZoneChange")]
        public static void OnZoneChange(D self, int a_id, HashSet<int> a_newZones) {
            bool inZone = a_newZones.ContainsAny(D.__f_m_linkedZones(self));
            bool tracked = self.AllZoneActors.Contains(a_id);
            if (inZone && tracked) return;
            if (tracked) {
                TryRemoveActor(self, a_id);
                return;
            }
            if (inZone) TryAddNewActor(self, a_id);
        }

        [Restores(T, "OnManagerMoved")]
        public static void OnManagerMoved(D self, LevelPosition a_new) {
            if (ZonedPropActorType.IsInSameZone(self.AnchorId, self.ManagerId, true)) return;
            self.ManagerId = -1;
            D.__f_m_possiblePendingUpdates(self) = true;
        }

        [Restores(T, "EVENT_OnZoneFootprintAdded")]
        public static void EVENT_OnZoneFootprintAdded(D self, int a_zoneId, GridManager.Grid a_grid, int a_cellIndex) {
            if (!D.__f_m_linkedZones(self).Contains(a_zoneId)) return;
            foreach (int actor in Grid2D<GridCell>.__f_m_cells(a_grid)[a_cellIndex].Actors) {
                if (self.AllZoneActors.Contains(actor)) continue;
                TryAddNewActor(self, actor);
            }
        }

        [Restores(T, "EVENT_OnZoneFootprintRemoved")]
        public static void EVENT_OnZoneFootprintRemoved(D self, int a_zoneId, GridManager.Grid a_grid, int a_cellIndex) {
            if (!D.__f_m_linkedZones(self).Contains(a_zoneId)) return;
            foreach (int actor in Grid2D<GridCell>.__f_m_cells(a_grid)[a_cellIndex].Actors) {
                if (!self.AllZoneActors.Contains(actor)) continue;
                TryRemoveActor(self, actor);
            }
        }

        [Restores(T, "EVENT_OnZoneTransitionUpdated")]
        public static void EVENT_OnZoneTransitionUpdated(D self, int a_transitionId, int a_zoneId, bool a_isAdd) {
            if (!D.__f_m_linkedZones(self).Contains(a_zoneId)) return;
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetModule<TransitionManager>(out TransitionManager _)) return;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> newZones)) {
                ZonedPropActorType.GetZones(self.AnchorId, true, ref newZones);
                using (ThreadSafeListPool<int>.Get(out List<int> added))
                using (ThreadSafeListPool<int>.Get(out List<int> removed)) {
                    D.__f_m_linkedZones(self).GetChanges(newZones, ref added, ref removed);
                    foreach (int zone in added) ConnectZone(self, zone);
                    foreach (int zone in removed) DisconnectZone(self, zone);
                }
            }
        }

        [Restores(T, "ConnectZone")]
        public static void ConnectZone(D self, int a_zoneId) {
            if (D.__f_m_linkedZones(self).Contains(a_zoneId)) return;
            if (!PosC.Components.TryGet(a_zoneId, out PosC position)) return;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[
                LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref position)).LevelIndex];
            if (grid == null) return;
            D.__f_m_linkedZones(self).Add(a_zoneId);
            foreach (int actor in grid.Actors)
                TryAddNewActor(self, actor);
        }

        [Restores(T, "DisconnectZone")]
        public static void DisconnectZone(D self, int a_zoneId) {
            if (!D.__f_m_linkedZones(self).Contains(a_zoneId)) return;
            D.__f_m_linkedZones(self).Remove(a_zoneId);
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> toRemove)) {
                foreach (int id in self.AllZoneActors) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                    // inlined Actor.GetZonesNoEvent
                    if (Actor.__f_m_zonesDirty(actor)) actor.RefreshZones(false);
                    if (!Actor.__f_m_zones(actor).Contains(a_zoneId)) continue;
                    toRemove.Add(actor.Id);
                }
                foreach (int id in toRemove)
                    TryRemoveActor(self, id);
            }
        }

        [Restores(T, "CacheIndustryResources")]
        public static void CacheIndustryResources(D self) {
            self.AllResources.Clear();
            self.MakerResources.Clear();
            self.HarvestableResources.Clear();
            self.GroundResources.Clear();
            using (D.__f_s_cacheIndustryResources().Auto()) {
                InputOutputData io = InputOutputSO.Instance.__f_m_inputOutputData(IO);

                foreach (MakerModule.Ref maker in self.Makers.Values) {
                    if (io.Summaries.TryGetValue(maker.MakerId, out IOSummary summary))
                        AddHarvestableItems(self, ref self.MakerResources, summary.OutputPotential);
                }

                foreach (int id in D.__f_m_actions(self)) {
                    if (self.Makers.ContainsKey(id)) continue;
                    if (io.Summaries.TryGetValue(id, out IOSummary summary))
                        AddHarvestableItems(self, ref self.HarvestableResources, summary.OutputPotential);
                }

                foreach (int id in self.AutoForagers) {
                    if (!SingletonManager<ActorManager>.Instance.HasActor(id, true)) continue;
                    if (ForageModule.Component.Components.Has(id)) continue;
                    if (AutoForagerC.Components.TryGet(id, out AutoForagerC forager)) {
                        if (forager.State == AutoForagerC.EState.NoForageTarget) continue;
                        if (forager.CurrentForageTarget > 0) {
                            if (io.Summaries.TryGetValue(forager.CurrentForageTarget, out IOSummary summary))
                                AddHarvestableItems(self, ref self.HarvestableResources, summary.OutputPotential);
                            continue;
                        }
                        Actor storageActor = forager.Source.StorageOut.GetActor(forager.ActorId);
                        if (storageActor == null) continue;
                        if (!StorageC.Components.TryGet(storageActor.Id, out StorageC storage)) continue;
                        if (storage.StoredItems == null) continue;
                        foreach (int itemId in storage.StoredItems.Values) {
                            ItemActorType itemType = SingletonManager<ActorManager>.Instance.GetActorType(itemId) as ItemActorType;
                            if (!CanHarvest(self, itemType)) continue;
                            self.HarvestableResources.Add(itemType);
                        }
                    } else {
                        Exception exception;
                        if (!SingletonManager<ActorManager>.Instance.TryGetActor(id, out Actor actor))
                            exception = new Exception(string.Format("AutoForager without a component -> {0}", id));
                        else
                            exception = new Exception(string.Format("AutoForager without a component -> {0}, {1}", actor.Id, actor.ActorType));
                        Debug.LogException(exception);
                    }
                }

                foreach (int id in self.Producers) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                    if (!actor.ActorType.HasModule<ProducerModule>(out ProducerModule producer)) continue;
                    using (ThreadSafeListPool<IProduce>.Get(out List<IProduce> outputs)) {
                        if (ProducerModule.__f_m_produce(producer) == null) {
                            Debug.LogException(new Exception(string.Format("no produce on {0}", actor.ActorType)));
                        } else {
                            ProducerModule.__f_m_produce(producer).GetAllPotentialOutputs(-1, ref outputs);
                            foreach (IProduce output in outputs) {
                                ItemActorType itemType = output as ItemActorType;
                                if (itemType == null) continue;
                                if (!CanHarvest(self, itemType)) continue;
                                self.HarvestableResources.Add(itemType);
                            }
                        }
                    }
                }

                foreach (int id in self.GroundItems) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                    ItemActorType itemType = actor.ActorType as ItemActorType;
                    if (itemType == null) continue;
                    if (!CanHarvest(self, itemType)) continue;
                    self.GroundResources.Add(itemType);
                }

                foreach (int id in self.ProducerOutputStorage) {
                    if (!StorageC.Components.TryGet(id, out StorageC storage)) continue;
                    using (ThreadSafeHashSetPool<ItemActorType>.Get(out HashSet<ItemActorType> types)) {
                        storage.StoredItems.GetStoredTypes(ref types);
                        self.AllResources.AddAll(types);
                    }
                }

                self.AllResources.AddAll(self.MakerResources);
                self.AllResources.AddAll(self.GroundResources);
                self.AllResources.AddAll(self.HarvestableResources);
            }
        }

        [Restores(T, "AddHarvestableItems")]
        public static void AddHarvestableItems(D self, ref HashSet<ItemActorType> a_collection, Dictionary<ItemActorType, int> a_itemList) {
            foreach (ItemActorType item in a_itemList.Keys) {
                if (D.__f_m_ignoredActorTypes(self).Contains(item)) continue;
                a_collection.Add(item);
            }
        }

        [Restores(T, "CanHarvest")]
        public static bool CanHarvest(D self, ItemActorType a_item) {
            return !D.__f_m_ignoredActorTypes(self).Contains(a_item);
        }

        [Restores(T, "BuildActiveStorageList")]
        public static void BuildActiveStorageList(D self, ref HashSet<int> a_storageList) {
            a_storageList.AddAll(self.CanDepositStorage);
            a_storageList.AddAll(self.CanWithdrawStorage);
            if (OwnerC.Components.TryGet(self.ManagerId, out OwnerC owner) && OwnerC.__f_m_managedSlots(ref owner) != null) {
                foreach (KeyValuePair<int, int> slot in OwnerC.__f_m_managedSlots(ref owner)) {
                    if (slot.Value <= 0) continue;
                    a_storageList.Add(slot.Value);
                }
            }
            a_storageList.RemoveAll(self.ProducerOutputStorage);
        }

        [Restores(T, "GetPriorityResources")]
        public static void GetPriorityResources(D self, int a_actorId) {
            using (D.__f_s_getPriorityResources().Auto()) {
                InputOutputData io = InputOutputSO.Instance.__f_m_inputOutputData(IO);
                using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> storages)) {
                    BuildActiveStorageList(self, ref storages);
                    D.__f_m_resourceDemandMet(self).Clear();
                    D.__f_m_resourceDemand(self).Clear();
                    D.__f_m_excessItems(self).Clear();
                    foreach (ItemActorType item in self.AllResources) {
                        int demand = InputOutputData.GetCurrentDemand(item, storages);
                        if (0f >= (float)demand) continue;
                        int stored = io.Stored.GetValueOrDefault(item, 0);
                        float met = 0f;
                        if (demand > 0) {
                            met = (float)stored / (float)demand;
                            if (io.ModifierTotals.TryGetValue(item, out float modifier)) met /= modifier;
                        }
                        D.__f_m_resourceDemand(self).Add(item, demand);
                        D.__f_m_resourceDemandMet(self).Add(item, met);
                    }
                    Sorting.BubbleSort(D.__f_m_resourceDemand(self), ref D.__f_m_sortedHighPriorityDemand(self), true);
                    if (a_actorId == -1) return;
                    using (D.__f_s_getPriorityResources_Locked().Auto()) {
                        foreach (ItemActorType item in self.AllResources) {
                            if (D.__f_m_sortedHighPriorityDemand(self).Contains(item)) continue;
                            if (!StorageUtils.HasLockedStorageForItem(item, a_actorId, self.CanDepositStorage)) continue;
                            D.__f_m_excessItems(self).Add(item);
                        }
                    }
                    D.__f_m_excessItems(self).Sort(new Comparison<ItemActorType>(self.SortExcess));
                }
            }
        }

        [Restores(T, "SortExcess")]
        public static int SortExcess(D self, ItemActorType a_x, ItemActorType a_y) {
            (int, int, bool) x = StorageUtils.GetTotalLockedCapacity(a_x, self.CanDepositStorage);
            (int, int, bool) y = StorageUtils.GetTotalLockedCapacity(a_y, self.CanDepositStorage);
            return ((float)x.Item1 / (float)x.Item2).CompareTo((float)y.Item1 / (float)y.Item2);
        }

        [Restores(T, "IsExcludedResource")]
        public static bool IsExcludedResource(D self, ItemActorType a_itemType) {
            if (self.ManagerId <= 0) return false;
            if (!OwnerC.Components.TryGet(self.ManagerId, out OwnerC owner)) return false;
            if (owner.Source.ScheduleManager is IndustryWorkScheduleManager manager)
                return manager.m_ignoredItems.Contains(a_itemType);
            return false;
        }

        [Restores(T, "GetAvailableQuantity")]
        public static int GetAvailableQuantity(D self, ItemActorType a_item) {
            int quantity = 0;
            if (self.GroundItemsByType.TryGetValue(a_item, out HashSet<int> ground)) quantity = ground.Count;
            StorageInfoData storageData = InputOutputSO.Instance.__f_m_storageData(IO);
            quantity += storageData.GetQuantities(a_item, self.CanDepositStorage, out int _);
            return storageData.GetQuantities(a_item, self.ProducerOutputStorage, out int _) + quantity;
        }
    }
}
