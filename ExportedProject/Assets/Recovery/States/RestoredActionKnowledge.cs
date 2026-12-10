using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Actors.Permissions;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Assets;
using Core.Data;
using Core.GameLogic;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim;
using Core.Sim.Systems;
using Core.Zones;
using Unity.Profiling;
using UnityEngine.Pool;
using ActionKnowledgeData = Core.Sim.Systems.ActionKnowledgeSystem.ActionKnowledgeData;
using ActorKnowledge = Core.Sim.Systems.ActionKnowledgeSystem.ActionKnowledgeData.ActorKnowledge;
using EActionPermissions = Core.Actors.Modules.ActionsModule.ActionDefinition.EActionPermissions;

namespace GGT.Recovery.States {
    // ActionKnowledgeSystem: the sim system that keeps, per actor that offers actions (ActionsModule or an activated
    // ActionMapProviderModule), an ActorKnowledge: every ActionLink the actor offers (AllActions) and index lists into it
    // by who may use them (Self / Parent / Child / Free / by PermissionsDef / by assigned PermissionsDef), plus who owns
    // the actor (Owners: through an OwnerModule in its parents, or through the zones it stands in). The schedule chain
    // asks it for the actions an agent may use (GetValidActionsForAgent / GetValidActions) and for an agent's dominant
    // owner (GetDominantOwner).
    //
    // The system is not threaded (SimSystem.CanRunOnThread, false): SimManager.DoUpdate ticks it on the main thread, while
    // ScheduleSystem reads it from the sim thread (the two never overlap: the main thread joins the sim thread first).
    // Its data only exists after OnGameStartInternal, which SimManager.OnGameStart calls (that method was a placeholder;
    // it is restored in RestoredScheduleSystem.cs).
    //
    // Also here: PermissionsDef / PermissionsGroupDef statics, the remaining PermissionsModule.Component queries,
    // PermissionsDataSource, and two leaves outside the area (ListExtensions.ContainsAny for two hash sets and
    // GlobalVars.Get<T>, which CacheLinks needs).
    // Actor.IsChildOf, which this file calls, is restored in RestoredActionsRuntime.cs.
    //
    // Profiler markers: the "using (marker.Auto())" scopes of UpdateAll, ActorKnowledge.Add and GetValidActionsForAgent
    // are kept; they have no effect on behaviour.
    //
    // Not restored (placeholders, out of scope): BuildReport, Log (a stripped debug log: the native body only reads
    // s_verboseLogging), ActorKnowledge.PrintIntList, PermissionsModule.Component SerializeChild / GetDebugInfo,
    // PermissionsGroupDef.GetPermissionSources (iterator), ActionKnowledgeData.Dispose (empty natively).
    public static class RestoredActionKnowledge {
        const string AKS = "Core.Sim.Systems.ActionKnowledgeSystem";
        const string AKD = AKS + "/ActionKnowledgeData";
        const string AK = AKD + "/ActorKnowledge";
        const string PDEF = "Core.Actors.Permissions.PermissionsDef";
        const string PGRP = "Core.Actors.Permissions.PermissionsGroupDef";
        const string PCOMP = "Core.Actors.Modules.PermissionsModule/Component";
        const string PSRC = "Core.Actors.Permissions.PermissionsDataSource";

        static ActionKnowledgeData Data(ActionKnowledgeSystem self) => ActionKnowledgeSystem.__f_m_data(self);

        // Actor.Zones, inlined natively at each use (the getter itself is still a placeholder that returns null).
        static HashSet<int> ZonesOf(Actor a_actor) {
            if (Actor.__f_m_zonesDirty(a_actor)) a_actor.RefreshZones(true);
            return Actor.__f_m_zones(a_actor);
        }

        // ================================================================ ActionKnowledgeSystem: construction / start

        [Restores(AKS, ".ctor")]
        public static void System_Ctor(ActionKnowledgeSystem self) {
            // base("Action Knowledge"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Action Knowledge";
            self.ProfileMarker = new ProfilerMarker("Action Knowledge System");
        }

        [Restores(AKS, ".cctor")]
        public static void System_Cctor() {
            ActionKnowledgeSystem.__f_s_getManagedZonesMarker() = new ProfilerMarker("GetManagedZones");
            ActionKnowledgeSystem.__f_s_actorCache() = new List<int>();
            ActionKnowledgeSystem.__f_s_getSelfActionsMarker() = new ProfilerMarker("GetSelf");
            ActionKnowledgeSystem.__f_s_getParentActionsMarker() = new ProfilerMarker("GetParent");
            ActionKnowledgeSystem.__f_s_getChildActionsMarker() = new ProfilerMarker("GetChild");
            ActionKnowledgeSystem.__f_s_getFreeActionsMarker() = new ProfilerMarker("GetFree");
            ActionKnowledgeSystem.__f_s_getPermissionsMarker() = new ProfilerMarker("GetPermissions");
            ActionKnowledgeSystem.__f_s_getAssignedPermissionsMarker() = new ProfilerMarker("GetAssignedPermissions");
        }

        [Restores(AKS, "get_SystemData")]
        public static ActionKnowledgeData System_get_SystemData(ActionKnowledgeSystem self) => Data(self);

        [Restores(AKS, "OnGameStartInternal")]
        public static void System_OnGameStartInternal(ActionKnowledgeSystem self, bool a_isNewGame) {
            ActionKnowledgeSystem.Instance = self;
            if (SingletonManager<RuntimeDataManager>.Instance) {
                ActionKnowledgeSystem.__f_m_data(self) = new ActionKnowledgeData();
                SingletonManager<RuntimeDataManager>.Instance.AddData(Data(self));
                self.CacheLinks();
            }
            SingletonManager<ActorManager>.Instance.OnActorCreated.AddListener(new Action<Actor>(self.EVENT_OnActorCreated));
            SingletonManager<ActorManager>.Instance.OnActorDestroying.AddListener(new Action<int>(self.EVENT_OnActorDestroyed));
            SingletonManager<ActorManager>.Instance.OnParentChanged.AddListener(new Action<Actor, int, int>(self.EVENT_OnParentChanged));
            self.UpdateAll();
        }

        [Restores(AKS, "ResetSystemInternal")]
        public static void System_ResetSystemInternal(ActionKnowledgeSystem self) {
            SingletonManager<ActorManager>.Instance.OnActorCreated.RemoveListener(new Action<Actor>(self.EVENT_OnActorCreated));
            SingletonManager<ActorManager>.Instance.OnActorDestroying.RemoveListener(new Action<int>(self.EVENT_OnActorDestroyed));
            SingletonManager<ActorManager>.Instance.OnParentChanged.RemoveListener(new Action<Actor, int, int>(self.EVENT_OnParentChanged));
        }

        // Collects an ActionRef for every action the game data can offer (actor types, action defs, global logic) and
        // groups them by permission. Nothing but the (stripped) log lines below reads these lists.
        [Restores(AKS, "CacheLinks")]
        public static void System_CacheLinks(ActionKnowledgeSystem self) {
            var data = Data(self);
            foreach (ActorType type in SingletonManager<AssetManager>.Instance.GetAssetsOfType<ActorType>()) {
                var actions = type.GetModule<ActionsModule>();
                var mapProvider = type.GetModule<ActionMapProviderModule>();
                if (actions != null) {
                    var definitions = ActionsModule.__f_m_actions(actions);
                    for (int i = 0; i < definitions.Length; i++) {
                        if (definitions[i].Mode != ActionsModule.ActionDefinition.EMode.VariableGroup) continue;
                        data.ActionRefs.Add(ActionRef.FromActionsModule(type, definitions[i]));
                    }
                }
                if (mapProvider != null && mapProvider.ActionMap is ActionMap_Activated activated
                    && activated.m_activationLogic.Mode == ActionsModule.ActionDefinition.EMode.VariableGroup) {
                    data.ActionRefs.Add(ActionRef.FromActivatedMap(type, activated));
                }
            }
            foreach (ActionDef def in SingletonManager<AssetManager>.Instance.GetAssetsOfType<ActionDef>()) {
                var logic = def.Logic;
                for (int i = 0; i < logic.Length; i++) data.ActionRefs.Add(ActionRef.FromActionDef(def, logic[i]));
            }
            GlobalVars.Get<GlobalVars_Logic>().CacheLinks(ref data.ActionRefs);
            self.Log(string.Format("Added a total of {0} action refs", data.ActionRefs.Count), false);

            data.RefsByPermission.Clear();
            foreach (ActionRef actionRef in data.ActionRefs) {
                var permissions = actionRef.Permissions;
                if (permissions != null && permissions.Length != 0) {
                    for (int i = 0; i < permissions.Length; i++) {
                        var permission = permissions[i];
                        if (!data.RefsByPermission.ContainsKey(permission)) data.RefsByPermission[permission] = new List<ActionRef>();
                        data.RefsByPermission[permission].Add(actionRef);
                    }
                } else {
                    data.RefsNoPermission.Add(actionRef);
                }
            }
            self.Log(string.Format("{0} No Permissions", data.RefsNoPermission.Count), false);
            foreach (var pair in data.RefsByPermission) {
                self.Log(string.Format("{0} refs with {1}", pair.Value.Count, pair.Key), false);
            }
        }

        // ================================================================ ActionKnowledgeSystem: events / tick

        [Restores(AKS, "EVENT_OnActorCreated")]
        public static void System_EVENT_OnActorCreated(ActionKnowledgeSystem self, Actor a_actor) {
            Data(self).ActorsAdded.Add(Actor.__f_m_id(a_actor));
        }

        [Restores(AKS, "EVENT_OnActorDestroyed")]
        public static void System_EVENT_OnActorDestroyed(ActionKnowledgeSystem self, int a_actorId) {
            Data(self).ActorsRemoved.Add(a_actorId);
        }

        [Restores(AKS, "EVENT_OnParentChanged")]
        public static void System_EVENT_OnParentChanged(ActionKnowledgeSystem self, Actor a_actor, int a_oldParent, int a_newParent) {
            Data(self).UpdateRequired.Add(Actor.__f_m_id(a_actor));
        }

        [Restores(AKS, "TickInternal")]
        public static void System_TickInternal(ActionKnowledgeSystem self) {
            foreach (int removed in Data(self).ActorsRemoved) Data(self).RemoveKnowledge(removed);
            Data(self).ActorsRemoved.Clear();
            foreach (int added in Data(self).ActorsAdded) self.AddActor(added);
            Data(self).ActorsAdded.Clear();
            self.UpdateChangedZones();
            foreach (int changed in Data(self).UpdateRequired) self.UpdateActor(changed);
            Data(self).UpdateRequired.Clear();
        }

        [Restores(AKS, "SetUpdateRequired")]
        public static void System_SetUpdateRequired(ActionKnowledgeSystem self, int a_actorId) {
            Data(self).UpdateRequired.Add(a_actorId);
        }

        [Restores(AKS, "OnZoneCellChanged")]
        public static void System_OnZoneCellChanged(ActionKnowledgeSystem self, int a_zoneId, ZoneCellChanges.EType a_changeType,
            GridManager.Grid a_grid, int a_cellIndex) {
            Data(self).ZoneChanges.AddChange(a_zoneId, a_changeType, a_grid, a_cellIndex);
        }

        // Every actor standing on a cell whose zone membership changed gets its owners rebuilt (or, when a cell was
        // added to a zone, its knowledge created).
        [Restores(AKS, "UpdateChangedZones")]
        public static void System_UpdateChangedZones(ActionKnowledgeSystem self) {
            foreach (var pair in Data(self).ZoneChanges.Changes) {
                var changes = pair.Value;
                if (changes.Count == 0) continue;
                foreach (ZoneCellChanges.Change change in changes) {
                    var actors = Grid2D<GridCell>.__f_m_cells(change.Grid)[change.CellIndex].Actors;
                    foreach (int actorId in actors) {
                        if (!Data(self).Knowledge.ContainsKey(actorId)) {
                            if (change.Type == ZoneCellChanges.EType.Added) self.AddActor(actorId);
                        } else {
                            self.UpdateActor(actorId);
                        }
                    }
                }
            }
            Data(self).ZoneChanges.Changes.Clear(); // ZoneCellChanges.Clear, inlined natively
        }

        [Restores(AKS, "UpdateAll")]
        public static void System_UpdateAll(ActionKnowledgeSystem self) {
            using (ActionKnowledgeSystem.__f_s_getManagedZonesMarker().Auto()) {
                self.GetManagedZones();
            }
            foreach (var pair in ActionsModule.Component.Components.Actors) {
                if (Data(self).Knowledge.ContainsKey(pair.Key)) continue;
                self.OnNewKnowledgeCreated(Data(self).GetOrCreateKnowledge(pair.Key));
            }
            foreach (var pair in ActionMapProviderModule.Component.Components.Actors) {
                if (Data(self).Knowledge.ContainsKey(pair.Key)) continue;
                self.OnNewKnowledgeCreated(Data(self).GetOrCreateKnowledge(pair.Key));
            }
        }

        [Restores(AKS, "AddActor")]
        public static ActorKnowledge System_AddActor(ActionKnowledgeSystem self, int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor _)) return null;
            if (!ActionsModule.Components.Has(a_actorId) && !ActionMapProviderModule.Components.Has(a_actorId)) return null;
            if (Data(self).Knowledge.TryGetValue(a_actorId, out ActorKnowledge knowledge)) return knowledge;
            knowledge = Data(self).GetOrCreateKnowledge(a_actorId);
            self.OnNewKnowledgeCreated(knowledge);
            self.UpdateOwners(a_actorId, knowledge);
            return knowledge;
        }

        [Restores(AKS, "RemoveActor")]
        public static void System_RemoveActor(ActionKnowledgeSystem self, int a_actorId) {
            Data(self).RemoveKnowledge(a_actorId);
        }

        [Restores(AKS, "UpdateActor")]
        public static void System_UpdateActor(ActionKnowledgeSystem self, int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor _)) return;
            if (!Data(self).Knowledge.TryGetValue(a_actorId, out ActorKnowledge knowledge)) return;
            UpdateOwnersBody(self, a_actorId, knowledge); // UpdateOwners, inlined natively
        }

        [Restores(AKS, "UpdateOwners")]
        public static void System_UpdateOwners(ActionKnowledgeSystem self, int a_actorId, ActorKnowledge a_data) {
            UpdateOwnersBody(self, a_actorId, a_data);
        }

        static void UpdateOwnersBody(ActionKnowledgeSystem self, int a_actorId, ActorKnowledge a_data) {
            Data(self).RemoveFromOwners(a_actorId, a_data.Owners);
            a_data.Owners.Clear();
            Data(self).RemoveFromZones(a_actorId);
            a_data.GetOwners();
            if (OwnerModule.Component.Components.TryGet(a_actorId, out OwnerModule.Component owner) && owner.Source.OwnZoneTasks) {
                self.RemoveFromManagedZones(a_actorId);
                self.ProcessManagedZones(a_actorId);
            }
        }

        // Registers a new knowledge in the lookup sets the schedule managers read (who has free actions, who has actions
        // for which permission).
        [Restores(AKS, "OnNewKnowledgeCreated")]
        public static void System_OnNewKnowledgeCreated(ActionKnowledgeSystem self, ActorKnowledge a_knowledge) {
            if (a_knowledge.FreeActions.Count > 0) Data(self).ActorsWithFreeActions.Add(a_knowledge.ActorId);
            foreach (var pair in a_knowledge.PermissionActions) {
                Data(self).ActorsWithPermissions.TryAdd(pair.Key, new HashSet<int>());
                Data(self).ActorsWithPermissions[pair.Key].Add(a_knowledge.ActorId);
            }
            foreach (var pair in a_knowledge.AssignedActions) {
                Data(self).ActorsWithPermissions.TryAdd(pair.Key, new HashSet<int>());
                Data(self).ActorsWithPermissions[pair.Key].Add(a_knowledge.ActorId);
            }
        }

        // ================================================================ ActionKnowledgeSystem: managed zones

        [Restores(AKS, "GetManagedZones")]
        public static void System_GetManagedZones(ActionKnowledgeSystem self) {
            Data(self).ZoneToOwner.Clear();
            foreach (var pair in OwnerModule.Component.Components.Actors) self.ProcessManagedZones(pair.Key);
        }

        // An owner with OwnZoneTasks owns, per unlocked slot permission, everything in the zones it stands in.
        [Restores(AKS, "ProcessManagedZones")]
        public static void System_ProcessManagedZones(ActionKnowledgeSystem self, int a_actorId) {
            if (!OwnerModule.Component.Components.TryGet(a_actorId, out OwnerModule.Component owner)) return;
            if (!owner.Source.OwnZoneTasks) return;
            Data(self).OwnerList.TryAdd(a_actorId, new HashSet<int>());
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor);
            foreach (int zone in ZonesOf(actor)) {
                Data(self).ZoneToOwner.TryAdd(zone, new Dictionary<PermissionsDef, HashSet<int>>());
                var slots = owner.Source.AssignableSlots;
                for (int i = 0; i < slots.Length; i++) {
                    var slot = slots[i];
                    if (owner.IsSlotLocked(slot.GUID)) continue;
                    Data(self).ZoneToOwner[zone].TryAdd(slot.Definition.Value, new HashSet<int>());
                    Data(self).ZoneToOwner[zone][slot.Definition.Value].Add(a_actorId);
                    if (!Data(self).ZoneList.TryGetValue(zone, out HashSet<int> inZone)) continue;
                    foreach (int other in inZone) {
                        Data(self).GetOrCreateKnowledge(other).AddZoneOwner(zone, a_actorId, slot.Definition.Value);
                    }
                }
            }
        }

        [Restores(AKS, "RemoveFromManagedZones")]
        public static void System_RemoveFromManagedZones(ActionKnowledgeSystem self, int a_actorId) {
            foreach (int zone in Data(self).ZoneToOwner.Keys) {
                foreach (PermissionsDef permission in Data(self).ZoneToOwner[zone].Keys) {
                    Data(self).ZoneToOwner[zone][permission].Remove(a_actorId);
                }
            }
        }

        [Restores(AKS, "GetActorsInZone")]
        public static void System_GetActorsInZone(ActionKnowledgeSystem self, int a_zoneId, ref HashSet<int> a_actorCache) {
            if (!Data(self).ZoneList.TryGetValue(a_zoneId, out HashSet<int> actors)) return;
            foreach (int actorId in actors) a_actorCache.Add(actorId);
        }

        // ================================================================ ActionKnowledgeSystem: queries

        // The owner the agent works for: the first owner of an assigned job permission, else of any assigned permission.
        [Restores(AKS, "GetDominantOwner")]
        public static int System_GetDominantOwner(ActionKnowledgeSystem self, int a_actorId) {
            if (SingletonManager<ActorManager>.Instance.m_actorsToDestroy.Contains(a_actorId)) return -1;
            int result = -1;
            PermissionsDef best = null;
            if (!PermissionsModule.Components.TryGet(a_actorId, out PermissionsModule.Component permissions)) return result;
            if (permissions.AssignedPermissions == null) return result;
            foreach (var pair in permissions.AssignedPermissions) {
                if (pair.Value.Count == 0) continue;
                if (best == null) {
                    if (pair.Value.Count > 0) {
                        best = pair.Key;
                        result = pair.Value.First();
                        continue;
                    }
                }
                if (!pair.Key.IsJob) continue;
                if (best == null || !best.IsJob) {
                    best = pair.Key;
                    result = pair.Value.First();
                }
            }
            return result;
        }

        // Actions a_actorId may use on the given actors (SimpleScheduleManager path).
        [Restores(AKS, "GetValidActions")]
        public static void System_GetValidActions(ActionKnowledgeSystem self, int a_actorId, bool a_addSelfActions,
            HashSet<int> a_potentialActors, ref List<ActionLink> a_list) {
            if (SingletonManager<ActorManager>.Instance.m_actorsToDestroy.Contains(a_actorId)) return;
            ActionMap activeMap = ActionMapModule.Components.Get(a_actorId).ActiveActionMap;
            if (!Data(self).Knowledge.TryGetValue(a_actorId, out ActorKnowledge knowledge)) knowledge = self.AddActor(a_actorId);
            if (knowledge != null && a_addSelfActions) knowledge.Add(ref knowledge.SelfActions, ref a_list, activeMap);
            bool hasPermissions = PermissionsModule.Components.TryGet(a_actorId, out PermissionsModule.Component permissions);
            foreach (int other in a_potentialActors) {
                if (!Data(self).Knowledge.TryGetValue(other, out ActorKnowledge otherKnowledge)) continue;
                if (Actor.IsChildOf(a_actorId, other)) otherKnowledge.Add(ref otherKnowledge.ChildActions, ref a_list, activeMap);
                if (Actor.IsChildOf(other, a_actorId)) otherKnowledge.Add(ref otherKnowledge.ParentActions, ref a_list, activeMap);
                otherKnowledge.Add(ref otherKnowledge.FreeActions, ref a_list, activeMap);
                if (!hasPermissions) continue;
                var defs = permissions.Source.Permissions;
                for (int i = 0; i < defs.Length; i++) {
                    // Native really tests the lookup this way round (the Add runs when the permission has NO action list,
                    // with the null list, and throws): GetValidActionsForAgent has the test the expected way. Kept as is.
                    if (otherKnowledge.PermissionActions.TryGetValue(defs[i], out List<int> permissionActions)) continue;
                    otherKnowledge.Add(ref permissionActions, ref a_list, activeMap);
                }
                if (permissions.AssignedPermissions == null) continue;
                foreach (var pair in permissions.AssignedPermissions) {
                    if (!otherKnowledge.AssignedActions.TryGetValue(pair.Key, out List<int> assignedActions)) continue;
                    if (!self.IsGlobalOwn(pair.Value)) {
                        if (!otherKnowledge.Owners.TryGetValue(pair.Key, out HashSet<int> owners)) continue;
                        if (!Core.Tools.Extensions.ListExtensions.ContainsAny(owners, pair.Value)) continue;
                    }
                    otherKnowledge.Add(ref assignedActions, ref a_list, activeMap);
                }
            }
        }

        // Every action a_actorId may use right now: its own, its children's parent actions, its parent's child actions,
        // every free action, and the actions behind its (assigned) permissions. a_map defaults to its active action map.
        [Restores(AKS, "GetValidActionsForAgent")]
        public static void System_GetValidActionsForAgent(ActionKnowledgeSystem self, int a_actorId, ref List<ActionLink> a_list, ActionMap a_map) {
            if (SingletonManager<ActorManager>.Instance.m_actorsToDestroy.Contains(a_actorId)) return;
            bool logOverride = self.ExtraLogging.Contains(a_actorId);
            if (a_map == null) {
                ActionMapModule.Components.TryGet(a_actorId, out ActionMapModule.Component mapComponent);
                a_map = mapComponent.ActiveActionMap;
            }
            if (!Data(self).Knowledge.TryGetValue(a_actorId, out ActorKnowledge knowledge)) knowledge = self.AddActor(a_actorId);
            using (ActionKnowledgeSystem.__f_s_getSelfActionsMarker().Auto()) {
                if (knowledge != null) knowledge.Add(ref knowledge.SelfActions, ref a_list, a_map);
            }
            using (ActionKnowledgeSystem.__f_s_getParentActionsMarker().Auto()) {
                ActionKnowledgeSystem.__f_s_actorCache().Clear();
                Actor.GetChildrenNested(a_actorId, ref ActionKnowledgeSystem.__f_s_actorCache());
                foreach (int child in ActionKnowledgeSystem.__f_s_actorCache()) {
                    if (!Data(self).Knowledge.TryGetValue(child, out ActorKnowledge childKnowledge)) continue;
                    childKnowledge.Add(ref childKnowledge.ParentActions, ref a_list, a_map);
                }
            }
            using (ActionKnowledgeSystem.__f_s_getChildActionsMarker().Auto()) {
                int parent = Actor.GetParentActor(a_actorId);
                if (parent > 0 && parent != a_actorId && Data(self).Knowledge.TryGetValue(parent, out ActorKnowledge parentKnowledge)) {
                    parentKnowledge.Add(ref parentKnowledge.ChildActions, ref a_list, a_map);
                }
            }
            using (ActionKnowledgeSystem.__f_s_getFreeActionsMarker().Auto()) {
                foreach (int free in Data(self).ActorsWithFreeActions) {
                    var freeKnowledge = Data(self).Knowledge[free];
                    freeKnowledge.Add(ref freeKnowledge.FreeActions, ref a_list, a_map);
                }
            }
            if (PermissionsModule.Component.Components.TryGet(a_actorId, out PermissionsModule.Component permissions)) {
                using (ActionKnowledgeSystem.__f_s_getPermissionsMarker().Auto()) {
                    var defs = permissions.Source.Permissions;
                    for (int i = 0; i < defs.Length; i++) {
                        var def = defs[i];
                        if (!Data(self).ActorsWithPermissions.TryGetValue(def, out HashSet<int> actors)) continue;
                        foreach (int other in actors) {
                            var otherKnowledge = Data(self).Knowledge[other];
                            if (!otherKnowledge.PermissionActions.TryGetValue(def, out List<int> permissionActions)) continue;
                            otherKnowledge.Add(ref permissionActions, ref a_list, a_map);
                        }
                    }
                }
                using (ActionKnowledgeSystem.__f_s_getAssignedPermissionsMarker().Auto()) {
                    if (permissions.AssignedPermissions != null) {
                        foreach (var pair in permissions.AssignedPermissions) {
                            if (!Data(self).ActorsWithPermissions.TryGetValue(pair.Key, out HashSet<int> actors)) continue;
                            bool global = self.IsGlobalOwn(pair.Value);
                            foreach (int other in actors) {
                                var otherKnowledge = Data(self).Knowledge[other];
                                if (!global) {
                                    if (!otherKnowledge.Owners.TryGetValue(pair.Key, out HashSet<int> owners)) continue;
                                    if (!Core.Tools.Extensions.ListExtensions.ContainsAny(owners, pair.Value)) continue;
                                }
                                if (!otherKnowledge.AssignedActions.TryGetValue(pair.Key, out List<int> assignedActions)) continue;
                                otherKnowledge.Add(ref assignedActions, ref a_list, a_map);
                            }
                        }
                    }
                }
            }
            if (logOverride || ActionKnowledgeSystem.__f_s_verboseLogging()) self.BuildReport(a_actorId, a_list);
        }

        // Auto actions a_actorId may trigger on a_targetId: the target's free actions plus the ones behind the actor's
        // permissions (assigned ones only when one of the assigning owners also owns the target).
        [Restores(AKS, "HasAutoActions")]
        public static bool System_HasAutoActions(ActionKnowledgeSystem self, int a_actorId, int a_targetId, ActionMap_Activated a_map,
            ref List<ActionLink> a_actionList) {
            if (!Data(self).Knowledge.TryGetValue(a_targetId, out ActorKnowledge knowledge)) return false;
            bool result = false;
            foreach (int index in knowledge.FreeActions) {
                ActionLink link = knowledge.AllActions[index];
                if (!link.IsAuto(a_map)) continue;
                a_actionList.Add(link);
                result = true;
            }
            if (!PermissionsModule.Component.Components.TryGet(a_actorId, out PermissionsModule.Component permissions)) return result;
            var defs = permissions.Source.Permissions;
            for (int i = 0; i < defs.Length; i++) {
                if (!knowledge.PermissionActions.TryGetValue(defs[i], out List<int> permissionActions)) continue;
                foreach (int index in permissionActions) {
                    ActionLink link = knowledge.AllActions[index];
                    if (!link.IsAuto(a_map)) continue;
                    a_actionList.Add(link);
                    result = true;
                }
            }
            if (permissions.AssignedPermissions == null) return result;
            foreach (var pair in permissions.AssignedPermissions) {
                if (!knowledge.Owners.TryGetValue(pair.Key, out HashSet<int> owners)) continue;
                if (!Core.Tools.Extensions.ListExtensions.ContainsAny(owners, pair.Value)) continue;
                if (!knowledge.AssignedActions.TryGetValue(pair.Key, out List<int> assignedActions)) continue;
                foreach (int index in assignedActions) {
                    ActionLink link = knowledge.AllActions[index];
                    if (!link.IsAuto(a_map)) continue;
                    a_actionList.Add(link);
                    result = true;
                }
            }
            return result;
        }

        // Does a_actorId offer anything a holder of a_permissionsDef could do (free actions count)? Also collects the
        // action maps and archetypes of those actions.
        [Restores(AKS, "HasPermission")]
        public static bool System_HasPermission(ActionKnowledgeSystem self, int a_actorId, PermissionsDef a_permissionsDef,
            ref HashSet<ActionMap> a_maps, ref HashSet<ActionArchetype> a_archetypes) {
            if (SingletonManager<ActorManager>.Instance.m_actorsToDestroy.Contains(a_actorId)) return false;
            if (!Data(self).Knowledge.ContainsKey(a_actorId)) self.AddActor(a_actorId);
            if (!Data(self).Knowledge.TryGetValue(a_actorId, out ActorKnowledge knowledge)) return false;
            bool result = false;
            foreach (int index in knowledge.FreeActions) {
                result = true;
                CollectLink(knowledge.AllActions[index], ref a_maps, ref a_archetypes);
            }
            if (knowledge.PermissionActions != null && knowledge.PermissionActions.TryGetValue(a_permissionsDef, out List<int> permissionActions)) {
                foreach (int index in permissionActions) {
                    result = true;
                    CollectLink(knowledge.AllActions[index], ref a_maps, ref a_archetypes);
                }
            }
            if (knowledge.AssignedActions != null && knowledge.AssignedActions.TryGetValue(a_permissionsDef, out List<int> assignedActions)) {
                foreach (int index in assignedActions) {
                    result = true;
                    CollectLink(knowledge.AllActions[index], ref a_maps, ref a_archetypes);
                }
            }
            return result;
        }

        // The loop body of HasPermission (repeated three times natively; a_maps.AddAll(link.RequiredActionMaps) is inlined there).
        static void CollectLink(ActionLink a_link, ref HashSet<ActionMap> a_maps, ref HashSet<ActionArchetype> a_archetypes) {
            if (a_link.RequiredActionMaps != null) {
                var maps = a_link.RequiredActionMaps;
                for (int i = 0; i < maps.Length; i++) a_maps.Add(maps[i]);
            }
            a_archetypes.Add(a_link.Archetype);
        }

        [Restores(AKS, "IsGlobalOwn")]
        public static bool System_IsGlobalOwn(ActionKnowledgeSystem self, HashSet<int> a_actors) {
            foreach (int actorId in a_actors) {
                if (OwnerModule.Component.Components.Get(actorId).Source.GlobalZoneTasks) return true;
            }
            return false;
        }

        [Restores(AKS, "HasMapActions")]
        public static bool System_HasMapActions(ActionKnowledgeSystem self, int a_actor, ActionMap a_actionMap) {
            if (!Data(self).Knowledge.TryGetValue(a_actor, out ActorKnowledge knowledge)) return false;
            foreach (ActionLink link in knowledge.AllActions) {
                if (link.RequiredActionMaps.Contains(a_actionMap)) return true;
            }
            return false;
        }

        [Restores(AKS, "AddRange")]
        public static void System_AddRange(ActionKnowledgeSystem self, ref List<ActionLink> a_target, List<ActionLink> a_from,
            ActionMap a_activeActionMap, bool a_logOverride) {
            foreach (ActionLink link in a_from) {
                if (link.RequiredActionMaps != null && !link.RequiredActionMaps.Contains(a_activeActionMap)) continue;
                a_target.Add(link);
            }
        }

        // ================================================================ ActionKnowledgeData

        [Restores(AKD, ".ctor")]
        public static void Data_Ctor(ActionKnowledgeData self) {
            self.Knowledge = new Dictionary<int, ActorKnowledge>();
            self.UpdateRequired = new HashSet<int>();
            self.ActorsAdded = new HashSet<int>();
            self.ActorsRemoved = new HashSet<int>();
            // new ZoneCellChanges(): its ctor (inlined natively) only creates the Changes dictionary; assigned here as
            // well because ZoneCellChanges..ctor is still a placeholder.
            self.ZoneChanges = new ZoneCellChanges();
            self.ZoneChanges.Changes = new Dictionary<int, List<ZoneCellChanges.Change>>();
            self.ZoneToOwner = new Dictionary<int, Dictionary<PermissionsDef, HashSet<int>>>();
            self.OwnerList = new Dictionary<int, HashSet<int>>();
            self.ZoneList = new Dictionary<int, HashSet<int>>();
            self.ActorsWithFreeActions = new HashSet<int>();
            self.ActorsWithPermissions = new Dictionary<PermissionsDef, HashSet<int>>();
            self.ActionRefs = new List<ActionRef>();
            self.RefsNoPermission = new List<ActionRef>();
            self.RefsByPermission = new Dictionary<PermissionsDef, List<ActionRef>>();
        }

        [Restores(AKD, "GetOrCreateKnowledge")]
        public static ActorKnowledge Data_GetOrCreateKnowledge(ActionKnowledgeData self, int a_actorId) {
            if (self.Knowledge.TryGetValue(a_actorId, out ActorKnowledge knowledge)) return knowledge;
            knowledge = GenericPool<ActorKnowledge>.Get();
            knowledge.Init(a_actorId);
            self.Knowledge[a_actorId] = knowledge;
            return knowledge;
        }

        [Restores(AKD, "RemoveKnowledge")]
        public static void Data_RemoveKnowledge(ActionKnowledgeData self, int a_actor) {
            if (!self.Knowledge.TryGetValue(a_actor, out ActorKnowledge knowledge)) return;
            self.ActorsWithFreeActions.Remove(a_actor);
            foreach (var pair in knowledge.PermissionActions) {
                if (self.ActorsWithPermissions.TryGetValue(pair.Key, out HashSet<int> actors)) actors.Remove(a_actor);
            }
            foreach (var pair in knowledge.AssignedActions) {
                if (self.ActorsWithPermissions.TryGetValue(pair.Key, out HashSet<int> actors)) actors.Remove(a_actor);
            }
            self.RemoveOwnerFromKnowledge(a_actor);
            self.RemoveFromOwners(a_actor, knowledge.Owners);
            self.RemoveFromZones(a_actor);
            self.ZoneList.Remove(a_actor);
            GenericPool<ActorKnowledge>.Release(knowledge);
            self.Knowledge.Remove(a_actor);
        }

        [Restores(AKD, "RemoveOwnerFromKnowledge")]
        public static void Data_RemoveOwnerFromKnowledge(ActionKnowledgeData self, int a_actorId) {
            if (!self.OwnerList.TryGetValue(a_actorId, out HashSet<int> owned)) return;
            foreach (int actorId in owned) {
                // Native passes the owned actor's own id here (not a_actorId).
                if (self.Knowledge.TryGetValue(actorId, out ActorKnowledge knowledge)) knowledge.RemoveOwner(actorId);
            }
            self.OwnerList.Remove(a_actorId);
        }

        [Restores(AKD, "RemoveFromOwners")]
        public static void Data_RemoveFromOwners(ActionKnowledgeData self, int a_actorId, Dictionary<PermissionsDef, HashSet<int>> a_owners) {
            foreach (HashSet<int> owners in a_owners.Values) {
                foreach (int owner in owners) {
                    if (self.OwnerList.TryGetValue(owner, out HashSet<int> owned)) owned.Remove(a_actorId);
                }
            }
        }

        [Restores(AKD, "RemoveFromZones")]
        public static void Data_RemoveFromZones(ActionKnowledgeData self, int a_actorId) {
            foreach (var pair in self.ZoneList) pair.Value.Remove(a_actorId);
        }

        // ================================================================ ActorKnowledge

        [Restores(AK, ".ctor")]
        public static void Knowledge_Ctor(ActorKnowledge self) {
            self.AllActions = new List<ActionLink>();
            self.ParentActions = new List<int>();
            self.ChildActions = new List<int>();
            self.SelfActions = new List<int>();
            self.FreeActions = new List<int>();
            // The three dictionaries are public readonly fields (no accessor, not assignable from a helper).
            s_permissionActionsField.SetValue(self, new Dictionary<PermissionsDef, List<int>>());
            s_assignedActionsField.SetValue(self, new Dictionary<PermissionsDef, List<int>>());
            s_ownersField.SetValue(self, new Dictionary<PermissionsDef, HashSet<int>>());
        }

        static readonly System.Reflection.FieldInfo s_permissionActionsField = typeof(ActorKnowledge).GetField("PermissionActions");
        static readonly System.Reflection.FieldInfo s_assignedActionsField = typeof(ActorKnowledge).GetField("AssignedActions");
        static readonly System.Reflection.FieldInfo s_ownersField = typeof(ActorKnowledge).GetField("Owners");

        [Restores(AK, ".cctor")]
        public static void Knowledge_Cctor() {
            ActorKnowledge.__f_s_getLinkMarker() = new ProfilerMarker("Knowledge.GetLink");
            ActorKnowledge.__f_s_mapCheckMarker() = new ProfilerMarker("Knowledge.MapCheck");
            ActorKnowledge.__f_s_listAddMarker() = new ProfilerMarker("Knowledge.ListAdd");
        }

        [Restores(AK, "Init")]
        public static void Knowledge_Init(ActorKnowledge self, int a_actorId) {
            self.ActorId = a_actorId;
            self.AllActions.Clear();
            self.ParentActions.Clear();
            self.ChildActions.Clear();
            self.SelfActions.Clear();
            self.FreeActions.Clear();
            self.PermissionActions.Clear();
            self.AssignedActions.Clear();
            self.Owners.Clear();
            self.Build();
        }

        // Copies the links a_from points at into a_to, skipping links that need an action map other than a_activeMap.
        [Restores(AK, "Add")]
        public static void Knowledge_Add(ActorKnowledge self, ref List<int> a_from, ref List<ActionLink> a_to, ActionMap a_activeMap) {
            foreach (int index in a_from) {
                ActionLink link;
                using (ActorKnowledge.__f_s_getLinkMarker().Auto()) {
                    link = self.AllActions[index];
                }
                using (ActorKnowledge.__f_s_mapCheckMarker().Auto()) {
                    if (link.RequiredActionMaps != null && link.RequiredActionMaps.Length > 0
                        && !link.RequiredActionMaps.Contains(a_activeMap)) continue;
                }
                using (ActorKnowledge.__f_s_listAddMarker().Auto()) {
                    a_to.Add(link);
                }
            }
        }

        [Restores(AK, "Build")]
        public static void Knowledge_Build(ActorKnowledge self) {
            if (ActionsModule.Component.Components.TryGet(self.ActorId, out ActionsModule.Component actions)) {
                for (int i = 0; i < ActionsModule.__f_m_actions(actions.Source).Length; i++) {
                    self.ProcessAction(ActionsModule.__f_m_actions(actions.Source)[i], i);
                }
            }
            if (ActionMapProviderModule.Component.Components.TryGet(self.ActorId, out ActionMapProviderModule.Component mapProvider)) {
                if (mapProvider.Source.ActionMap is ActionMap_Activated activated) self.ProcessAction(activated.m_activationLogic, -1);
            }
            self.GetOwners();
        }

        // Owners come from the OwnerModule found in the actor's parents (one entry per assignable slot permission) and
        // from the owners of every zone the actor stands in.
        [Restores(AK, "GetOwners")]
        public static void Knowledge_GetOwners(ActorKnowledge self) {
            var data = Data(ActionKnowledgeSystem.Instance);
            // ownerId keeps whatever TryGetInParents left in it when the zone loop below uses it (as native does).
            if (OwnerModule.Component.Components.TryGetInParents(self.ActorId, out OwnerModule.Component owner, out int ownerId)) {
                var slots = owner.Source.AssignableSlots;
                for (int i = 0; i < slots.Length; i++) {
                    var slot = slots[i];
                    self.Owners.TryAdd(slot.Definition.Value, new HashSet<int>());
                    self.Owners[slot.Definition.Value].Add(ownerId);
                    data.OwnerList.TryAdd(ownerId, new HashSet<int>());
                    data.OwnerList[ownerId].Add(self.ActorId);
                }
            }
            var zoneToOwner = data.ZoneToOwner;
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.ActorId, out Actor actor);
            foreach (int zone in ZonesOf(actor)) {
                if (!data.ZoneList.TryGetValue(zone, out HashSet<int> _)) data.ZoneList[zone] = new HashSet<int>();
                data.ZoneList[zone].Add(self.ActorId);
                if (!zoneToOwner.TryGetValue(zone, out Dictionary<PermissionsDef, HashSet<int>> zoneOwners)) continue;
                foreach (var pair in zoneOwners) {
                    self.Owners.TryAdd(pair.Key, new HashSet<int>());
                    data.OwnerList.TryAdd(ownerId, new HashSet<int>());
                    data.OwnerList[ownerId].Add(self.ActorId);
                    foreach (int zoneOwner in pair.Value) self.Owners[pair.Key].Add(zoneOwner);
                }
            }
        }

        [Restores(AK, "AddZoneOwner")]
        public static void Knowledge_AddZoneOwner(ActorKnowledge self, int a_zoneId, int a_ownerId, PermissionsDef a_permission) {
            self.Owners.TryAdd(a_permission, new HashSet<int>());
            var data = Data(ActionKnowledgeSystem.Instance);
            data.OwnerList.TryAdd(a_ownerId, new HashSet<int>());
            data.OwnerList[a_ownerId].Add(self.ActorId);
            self.Owners[a_permission].Add(a_ownerId);
        }

        [Restores(AK, "ProcessActions")]
        public static void Knowledge_ProcessActions(ActorKnowledge self, ref ActionsModule.Component a_component) {
            for (int i = 0; i < ActionsModule.__f_m_actions(a_component.Source).Length; i++) {
                self.ProcessAction(ActionsModule.__f_m_actions(a_component.Source)[i], i);
            }
        }

        // One link per ActionDef logic entry (Mode Action) or one inline link (Mode VariableGroup); a_index -1 marks
        // the activation logic of an activated action map.
        [Restores(AK, "ProcessAction")]
        public static void Knowledge_ProcessAction(ActorKnowledge self, ActionsModule.ActionDefinition a_definition, int a_index) {
            if (a_definition.Mode == ActionsModule.ActionDefinition.EMode.Action) {
                if (!a_definition.Action) return;
                for (int i = 0; i < a_definition.Action.Logic.Length; i++) {
                    var logic = a_definition.Action.Logic[i];
                    ActionLink link = default;
                    link.OwnerId = self.ActorId;
                    link.ActionGUID = a_definition.GUID;
                    link.RequiredActionMaps = logic.ActionMaps;
                    link.Archetype = a_definition.Action.Archetype;
                    link.Index = a_index;
                    link.ActionIndex = i;
                    link.LinkType = ActionLink.ELinkType.Action;
                    link.IsMapActivation = a_index == -1;
                    self.AllActions.Add(link);
                    self.ProcessPermissions(a_definition, a_index, logic, i);
                }
            } else if (a_definition.Mode == ActionsModule.ActionDefinition.EMode.VariableGroup) {
                self.AllActions.Add(new ActionLink(ActionLink.ELinkType.Inline, self.ActorId, a_definition.GUID, a_index, -1,
                    a_index == -1, a_definition.ValidVariableGroupMaps, null));
                int linkIndex = self.AllActions.Count - 1;
                if (self.ProcessSelfPermissions(linkIndex, a_definition.ActorPermissions)) return;
                if (a_definition.Permissions != null && a_definition.Permissions.Length != 0) {
                    for (int i = 0; i < a_definition.Permissions.Length; i++) self.TryProcessDef(linkIndex, a_definition.Permissions[i]);
                } else {
                    self.FreeActions.Add(linkIndex);
                }
            } else {
                throw new ArgumentOutOfRangeException();
            }
        }

        // Files the newest link (inline definition): actor permissions win, then the definition's permissions, else free.
        [Restores(AK, "ProcessPermissions")]
        public static void Knowledge_ProcessPermissions(ActorKnowledge self, ActionsModule.ActionDefinition a_definition, int a_index) {
            int linkIndex = self.AllActions.Count - 1;
            if (self.ProcessSelfPermissions(linkIndex, a_definition.ActorPermissions)) return;
            if (a_definition.Permissions != null && a_definition.Permissions.Length != 0) {
                for (int i = 0; i < a_definition.Permissions.Length; i++) self.TryProcessDef(linkIndex, a_definition.Permissions[i]);
            } else {
                self.FreeActions.Add(linkIndex);
            }
        }

        // Files the newest link (ActionDef logic): actor permissions win; otherwise the permissions of the definition
        // and of the logic entry (both given: only the common ones), else free.
        [Restores(AK, "ProcessPermissions")]
        public static void Knowledge_ProcessPermissions(ActorKnowledge self, ActionsModule.ActionDefinition a_definition, int a_index,
            ActionDef.ActionLogic a_logic, int a_logicIndex) {
            int linkIndex = self.AllActions.Count - 1;
            if (self.ProcessSelfPermissions(linkIndex, a_definition.ActorPermissions)) return;
            if ((a_definition.Permissions == null || a_definition.Permissions.Length == 0)
                && (a_logic.Permissions == null || a_logic.Permissions.Length == 0)) {
                self.FreeActions.Add(linkIndex);
                return;
            }
            using (ThreadSafeHashSetPool<PermissionsDef>.Get(out HashSet<PermissionsDef> permissions)) {
                bool fromDefinition = a_definition.Permissions != null && a_definition.Permissions.Length > 0;
                bool fromLogic = a_logic.Permissions != null && a_logic.Permissions.Length > 0;
                if (fromDefinition && fromLogic) {
                    // ListExtensions.AddCommon, inlined natively
                    var logicPermissions = a_logic.Permissions;
                    foreach (PermissionsDef permission in a_definition.Permissions) {
                        if (logicPermissions.Contains(permission)) permissions.Add(permission);
                    }
                } else if (fromDefinition) {
                    foreach (PermissionsDef permission in a_definition.Permissions) permissions.Add(permission); // AddAll, inlined
                } else if (fromLogic) {
                    foreach (PermissionsDef permission in a_logic.Permissions) permissions.Add(permission); // AddAll, inlined
                }
                foreach (PermissionsDef permission in permissions) self.TryProcessDef(linkIndex, permission);
            }
        }

        [Restores(AK, "TryProcessDef")]
        public static void Knowledge_TryProcessDef(ActorKnowledge self, int a_linkIndex, PermissionsDef a_def) {
            if (!a_def.IsAssigned) {
                self.PermissionActions.TryAdd(a_def, new List<int>());
                self.PermissionActions[a_def].Add(a_linkIndex);
            } else {
                self.AssignedActions.TryAdd(a_def, new List<int>());
                self.AssignedActions[a_def].Add(a_linkIndex);
            }
        }

        [Restores(AK, "ProcessActionMaps")]
        public static void Knowledge_ProcessActionMaps(ActorKnowledge self, ref ActionMapProviderModule.Component a_component) {
            if (a_component.Source.ActionMap is ActionMap_Activated activated) self.ProcessAction(activated.m_activationLogic, -1);
        }

        [Restores(AK, "ProcessSelfPermissions")]
        public static bool Knowledge_ProcessSelfPermissions(ActorKnowledge self, int a_linkIndex, EActionPermissions a_actorPermissions) {
            if (a_actorPermissions == 0) return false;
            if ((a_actorPermissions & EActionPermissions.Self) != 0) self.SelfActions.Add(a_linkIndex);
            if ((a_actorPermissions & EActionPermissions.Parent) != 0) self.ParentActions.Add(a_linkIndex);
            if ((a_actorPermissions & EActionPermissions.Child) != 0) self.ChildActions.Add(a_linkIndex);
            return true;
        }

        [Restores(AK, "RemoveOwner")]
        public static void Knowledge_RemoveOwner(ActorKnowledge self, int a_actor) {
            foreach (var pair in self.Owners) pair.Value.Remove(a_actor);
        }

        // ================================================================ PermissionsDef

        [Restores(PDEF, "HasPermission")]
        public static bool PermissionsDef_HasPermission(PermissionsDef[] a_checkA, HashSet<PermissionsDef> a_checkB) {
            for (int i = 0; i < a_checkA.Length; i++) {
                if (a_checkB.Contains(a_checkA[i])) return true;
            }
            return false;
        }

        // True when nothing is required, or the agent holds one of the permissions (built in or assigned by any owner).
        [Restores(PDEF, "CheckPermission")]
        public static bool PermissionsDef_CheckPermission(int a_agentId, PermissionsDef[] a_availablePermissions) {
            if (a_availablePermissions == null || a_availablePermissions.Length == 0) return true;
            if (!PermissionsModule.Components.TryGet(a_agentId, out PermissionsModule.Component permissions)) return false;
            var builtIn = permissions.PermissionsHashSet;
            for (int i = 0; i < a_availablePermissions.Length; i++) {
                if (builtIn.Contains(a_availablePermissions[i])) return true;
            }
            if (permissions.AssignedPermissions == null) return false;
            foreach (PermissionsDef assigned in permissions.AssignedPermissions.Keys) {
                if (a_availablePermissions.Contains(assigned)) return true;
            }
            return false;
        }

        // As above, but an assigned permission only counts when it was assigned by a_ownerId, by one of its parents, by
        // an owner with global zone tasks, or by an owner with zone tasks that shares a zone with a_ownerId.
        [Restores(PDEF, "CheckPermission")]
        public static bool PermissionsDef_CheckPermission(int a_agentId, int a_ownerId, PermissionsDef[] a_availablePermissions) {
            if (a_availablePermissions == null || a_availablePermissions.Length == 0) return true;
            if (!PermissionsModule.Components.TryGet(a_agentId, out PermissionsModule.Component permissions)) return false;
            var builtIn = permissions.PermissionsHashSet;
            for (int i = 0; i < a_availablePermissions.Length; i++) {
                if (builtIn.Contains(a_availablePermissions[i])) return true;
            }
            if (permissions.AssignedPermissions == null) return false;
            for (int i = 0; i < a_availablePermissions.Length; i++) {
                if (!permissions.AssignedPermissions.TryGetValue(a_availablePermissions[i], out HashSet<int> owners)) continue;
                if (owners.Contains(a_ownerId)) return true;
                foreach (int owner in owners) {
                    if (Actor.IsChildOf(a_ownerId, owner)) return true;
                    var ownerSource = OwnerModule.Components.Get(owner).Source;
                    if (ownerSource.GlobalZoneTasks) return true;
                    if (ownerSource.OwnZoneTasks && ZonedPropActorType.IsInSameZone(a_ownerId, owner, true)) return true;
                }
            }
            return false;
        }

        [Restores(PDEF, "HasSelfPermissions")]
        public static bool PermissionsDef_HasSelfPermissions(ActionsModule.ActionDefinition a_action, int a_agentId, int a_ownerId) {
            var permissions = a_action.ActorPermissions;
            if (permissions == 0) return true; // no flag set: anyone may use the action
            if ((permissions & EActionPermissions.Self) != 0 && a_agentId == a_ownerId) return true;
            if ((permissions & EActionPermissions.Parent) != 0 && Actor.IsChildOf(a_ownerId, a_agentId)) return true;
            if ((permissions & EActionPermissions.Child) != 0 && Actor.IsChildOf(a_agentId, a_ownerId)) return true;
            return false;
        }

        // Level data "permissions" entries: give the instance actor the slot permission on the target owner.
        [Restores(PDEF, "AssignLevelPermissions")]
        public static void PermissionsDef_AssignLevelPermissions(LevelData.Level a_levelInstance, LevelData a_level) {
            foreach (LevelData.PermissionsData entry in a_level.m_permissionsData) {
                if (!entry.Definition) continue;
                if (entry.Target.LevelData != a_level) continue;
                if (entry.InstanceType.LevelData != a_level) continue;
                int target = SingletonManager<ActorManager>.Instance.GetActorWithStaticID(entry.Target.StaticTarget);
                int instance = SingletonManager<ActorManager>.Instance.GetActorWithStaticID(entry.InstanceType.StaticTarget);
                if (target == -1 || instance == -1) continue;
                OwnerModule.Component.AddPermission(target, instance, entry.Definition.Value);
            }
        }

        // A townie gets the home permission on its home and the work permission on its work place.
        [Restores(PDEF, "AssignLevelPermissions")]
        public static void PermissionsDef_AssignLevelPermissions(Actor a_townieActor, LevelData.TownieData a_data) {
            int home = SingletonManager<ActorManager>.Instance.GetActorWithStaticID(a_data.Home.StaticTarget);
            int work = SingletonManager<ActorManager>.Instance.GetActorWithStaticID(a_data.Work.StaticTarget);
            var actorVars = GlobalVariableManager.Get<GlobalVars_Actors>();
            var homePermission = actorVars.HomePermission;
            if (home > 0 && a_townieActor != null) {
                OwnerModule.Component.AddPermission(home, Actor.__f_m_id(a_townieActor), homePermission, out OwnerModule.OwnerSlot _);
            }
            PermissionsDef.AssignPermission(a_townieActor, work, actorVars.WorkPermission, true);
        }

        [Restores(PDEF, "AssignPermission")]
        public static void PermissionsDef_AssignPermission(Actor a_actor, int a_target, PermissionsCategory a_category, bool a_startWithTime) {
            if (a_target <= 0 || a_actor == null) return;
            if (!OwnerModule.Component.AddPermission(a_target, Actor.__f_m_id(a_actor), a_category, out OwnerModule.OwnerSlot slot)) return;
            if (!a_startWithTime) return;
            if (!slot.Definition.HasPaidSchedule) return;
            ActorSchedule.Component.AddTimedSchedule(Actor.__f_m_id(a_actor), slot.Definition.PaidInjectedSchedule, 99);
        }

        // ================================================================ PermissionsGroupDef

        [Restores(PGRP, "CheckPermissions")]
        public static bool PermissionsGroupDef_CheckPermissions(PermissionsGroupDef self, int a_agentId) {
            switch (self.m_permissionType) {
                case PermissionsGroupDef.EPermissionType.Everyone: return true;
                case PermissionsGroupDef.EPermissionType.NoOne: return false;
                case PermissionsGroupDef.EPermissionType.EveryoneInList: return PermissionsDef.CheckPermission(a_agentId, self.m_permissions);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(PGRP, "CheckPermissions")]
        public static bool PermissionsGroupDef_CheckPermissions(PermissionsGroupDef self, PermissionsDef a_def) {
            switch (self.m_permissionType) {
                case PermissionsGroupDef.EPermissionType.Everyone: return true;
                case PermissionsGroupDef.EPermissionType.NoOne: return false;
                case PermissionsGroupDef.EPermissionType.EveryoneInList: return self.m_permissions.Contains(a_def);
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(PGRP, "HasPermission")]
        public static bool PermissionsGroupDef_HasPermission(PermissionsGroupDef self, int a_agentId, int a_targetId) {
            var permissions = PermissionsModule.Component.Components.Get(a_agentId);
            foreach (var pair in permissions.AssignedPermissions) {
                if (!self.m_permissions.Contains(pair.Key)) continue;
                if (pair.Value.Contains(a_targetId)) return true;
            }
            return false;
        }

        // ================================================================ PermissionsModule.Component

        [Restores(PCOMP, "SetDefaultValues")]
        public static void PermissionsComponent_SetDefaultValues(ref PermissionsModule.Component self) { }

        [Restores(PCOMP, "get_PermissionsHashSet")]
        public static HashSet<PermissionsDef> PermissionsComponent_get_PermissionsHashSet(ref PermissionsModule.Component self) =>
            PermissionsModule.Component.__f_m_permissions(ref self);

        [Restores(PCOMP, "set_PermissionsHashSet")]
        public static void PermissionsComponent_set_PermissionsHashSet(ref PermissionsModule.Component self, HashSet<PermissionsDef> value) {
            PermissionsModule.Component.__f_m_permissions(ref self) = value;
        }

        [Restores(PCOMP, "GetFirstPermissionSource")]
        public static int PermissionsComponent_GetFirstPermissionSource(ref PermissionsModule.Component self, PermissionsCategory a_category) {
            if (self.AssignedPermissions == null) return -1;
            foreach (var pair in self.AssignedPermissions) {
                if (pair.Key.Category == a_category && pair.Value.Count > 0) return pair.Value.First();
            }
            return -1;
        }

        [Restores(PCOMP, "GetPermissionsWithCategory")]
        public static int PermissionsComponent_GetPermissionsWithCategory(ref PermissionsModule.Component self, PermissionsCategory a_category) {
            if (self.AssignedPermissions == null) return 0;
            int count = 0;
            foreach (var pair in self.AssignedPermissions) {
                if (pair.Key.Category == a_category) count += pair.Value.Count;
            }
            return count;
        }

        [Restores(PCOMP, "HasPermission")]
        public static bool PermissionsComponent_HasPermission(ref PermissionsModule.Component self, int a_ownerId) {
            if (self.AssignedPermissions == null) return false;
            foreach (var pair in self.AssignedPermissions) {
                if (pair.Value.Contains(a_ownerId)) return true;
            }
            return false;
        }

        [Restores(PCOMP, "HasPermission")]
        public static bool PermissionsComponent_HasPermission(ref PermissionsModule.Component self, PermissionsCategory a_category) {
            if (self.AssignedPermissions == null) return false;
            foreach (var pair in self.AssignedPermissions) {
                if (pair.Key.Category == a_category) return true;
            }
            return false;
        }

        [Restores(PCOMP, "HasPermission")]
        public static bool PermissionsComponent_HasPermission(ref PermissionsModule.Component self, PermissionsDef a_def) {
            if (self.AssignedPermissions == null) return false;
            foreach (var pair in self.AssignedPermissions) {
                if (pair.Key == a_def) return true;
            }
            return false;
        }

        // ================================================================ PermissionsDataSource

        [Restores(PSRC, "get_IsUnique")]
        public static bool PermissionsDataSource_get_IsUnique(PermissionsDataSource self) => true;

        [Restores(PSRC, "GetInstanceType")]
        public static Type PermissionsDataSource_GetInstanceType(PermissionsDataSource self) => typeof(PermissionsDataSource.PermissionData);

        // ================================================================ leaves outside the area

        // A tail call to GlobalVariableManager.Get<T>() natively (it was a placeholder that returned null).
        [Restores("Core.Data.GlobalVars", "Get")]
        public static T GlobalVars_Get<T>() where T : GlobalVars => GlobalVariableManager.Get<T>();

        [Restores("Core.Tools.Extensions.ListExtensions", "ContainsAny")]
        public static bool ListExtensions_ContainsAny<T>(HashSet<T> a_hashSetA, HashSet<T> a_hashSetB) {
            foreach (T item in a_hashSetB) {
                if (a_hashSetA.Contains(item)) return true;
            }
            return false;
        }
    }
}
