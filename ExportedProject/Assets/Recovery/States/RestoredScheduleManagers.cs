using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Actions.Scheduling.Modules;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Actors.Permissions;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Calendar;
using Core.Common;
using Core.Common.Data;
using Core.Conditions;
using Core.Data;
using Core.GameData.Data;
using Core.GameLogic;
using Core.Grids;
using Core.Managers.Common;
using Core.NPC;
using Core.NPC.Traits;
using Core.RuntimeData;
using Core.Sim.Systems;
using Core.Stats;
using Core.Story;
using Core.Utils;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Pool;
using SM_ActionDefinition = Core.Actors.Modules.ActionsModule.ActionDefinition;
using SM_ActionLogic = Core.Actors.Actions.ActionDef.ActionLogic;
using SM_ActionMapC = Core.Actors.Modules.ActionMapModule.Component;
using SM_ApplyValue = Core.Stats.StatValueCollection.ApplyValue;
using SM_Collection = Core.Actors.Actions.PotentialAction.Collection;
using SM_PermInstance = Core.Actors.Actions.Scheduling.SimplePermissionScheduleManager.Instance;
using SM_ScheduleC = Core.Actors.Modules.ScheduleModule.Component;
using SM_SimpleInstance = Core.Actors.Actions.Scheduling.SimpleScheduleManager.Instance;
using SM_VariableGroup = Core.GameLogic.LogicGroup.VariableGroup;

namespace GGT.Recovery.States {
    // Schedule managers and the action objects they hand to ScheduleSystem.
    //
    //   ScheduleSystem.TryUseScheduleManager -> IScheduleManagerInstance.TryGetAction (SimThread)
    //     SimplePermissionScheduleManager.Instance.TryGetAction (StoryNPC / IdleNPC / ShopWorker / ... managers):
    //       1. TryExitTown        only when Source.m_tryExitTown (IdleNPCScheduleManager)
    //       2. TrySelfActions     Source.m_preSelfArchetypes, target = the actor itself
    //       3. TryPermissions     every actor assigned to the actor through PermissionsModule.Component.AssignedPermissions
    //                             (filtered by Source.m_permissionsDef), plus all their children that have an
    //                             ActionsModule.Component; first archetype x target that executes wins
    //       4. TrySelfActions     Source.m_selfArchetypes
    //       5. nothing found      returns !Source.m_fallbackToDefaultIfFail ("handled, do not fall back")
    //     ActionArchetype.TryExecute(actor, target, ...) walks the TARGET's ActionsModule.m_actions: cooldown,
    //     self-permission and permission checks, then ActionDefinition.TryExecute (RestoredActionsRuntime.cs) which
    //     builds a PotentialAction (PotentialAction.Create, pooled) and gives it to ScheduleSystem.TryExecuteSchedule.
    //
    //   PotentialAction: pooled (UnityEngine.Pool.ObjectPool, max 20000), reference counted by the collections it is in
    //   (PotentialAction.Collection.Add / Remove -> AddToCollection / RemoveFromCollection; the count reaching 0 releases
    //   it to the pool). Init computes priority, distance falloff, position desire, on-complete stats and the weights.
    //
    // approx (whole file): component collections are read through the component's own static `Components` field where
    // native goes through the module-level getter (ActionsModule.Components, StatModule.Components): same object.
    // approx: the float -> int helper at 0x1805A68A0 (PotentialAction.CalculateDistance) is taken to be
    // Mathf.FloorToInt, the same identification RestoredGridQueries.cs uses for GridHelper.
    // approx: profiler markers are created with `new ProfilerMarker(name)` (native: ProfilerUnsafeUtility.CreateMarker
    // with category Scripts, no flags: what that constructor does).
    // Not restored (not reached by the story-NPC chain): SimpleScheduleManager.Instance.TryGetAction / CacheActions
    // (only AnimalScheduleManager uses that manager), ActionArchetype.Def, PotentialAction prompt / input / debug /
    // SetValidPositions, the UID validator and serialisation members.
    public static class RestoredScheduleManagers {
        const string ISM = "Core.Actors.Actions.Scheduling.IScheduleManager";
        const string ISMI = "Core.Actors.Actions.Scheduling.IScheduleManagerInstance";
        const string ISMI_SETOWNER = "Core.Actors.Actions.Scheduling.IScheduleManagerInstance.SetOwnerId";
        const string SPSM = "Core.Actors.Actions.Scheduling.SimplePermissionScheduleManager";
        const string SPSM_I = "Core.Actors.Actions.Scheduling.SimplePermissionScheduleManager/Instance";
        const string SSM = "Core.Actors.Actions.Scheduling.SimpleScheduleManager";
        const string SSM_I = "Core.Actors.Actions.Scheduling.SimpleScheduleManager/Instance";
        const string AA = "Core.Actors.Actions.ActionArchetype";
        const string AD = "Core.Actors.Actions.ActionDef";
        const string AL = "Core.Actors.Actions.ActionDef/ActionLogic";
        const string LINK = "Core.Actors.Actions.ActionLink";
        const string AP = "Core.Actors.Actions.ActionPriority";
        const string PA = "Core.Actors.Actions.PotentialAction";
        const string PAC = "Core.Actors.Actions.PotentialAction/Collection";
        const string SA = "Core.Actors.Actions.SerializedAction";

        // Player actors use the ids 1..4 (the native code inlines this range test wherever "is an NPC" matters).
        static bool IsPlayerId(int a_actorId) => a_actorId >= 1 && a_actorId <= 4;

        // ================================================================ IScheduleManager / IScheduleManagerInstance

        // Higher SortOrder first.
        [Restores(ISM, "Sort")]
        public static int IScheduleManager_Sort(IScheduleManager a_x, IScheduleManager a_y) {
            int y = a_y.SortOrder;
            int x = a_x.SortOrder;
            if (y < x) return -1;
            return y > x ? 1 : 0;
        }

        // Default interface method: Name, OwnerId, then InitInternal.
        [Restores(ISMI, "SetOwnerId")]
        public static void IScheduleManagerInstance_SetOwnerId(IScheduleManagerInstance self, string a_name, int a_ownerId) {
            self.Name = a_name;
            self.OwnerId = a_ownerId;
            self.InitInternal();
        }

        // The exported classes carry an empty explicit implementation that hides the default interface method
        // (native: the vtable slot points at IScheduleManagerInstance.SetOwnerId itself).
        [Restores(SPSM_I, ISMI_SETOWNER)]
        public static void PermInstance_SetOwnerId(SM_PermInstance self, string a_name, int a_ownerId) =>
            IScheduleManagerInstance_SetOwnerId(self, a_name, a_ownerId);

        [Restores(SSM_I, ISMI_SETOWNER)]
        public static void SimpleInstance_SetOwnerId(SM_SimpleInstance self, string a_name, int a_ownerId) =>
            IScheduleManagerInstance_SetOwnerId(self, a_name, a_ownerId);

        [Restores(ISMI, "CreateModules")]
        public static void IScheduleManagerInstance_CreateModules(TypeRef[] a_types, out List<ScheduleManagerModule> a_instances) {
            a_instances = new List<ScheduleManagerModule>();
            for (int i = 0; i < a_types.Length; i++) {
                // native: Activator.CreateInstance(type, nonPublic: false, wrapExceptions: true)
                a_instances.Add((ScheduleManagerModule)Activator.CreateInstance(TypeRef.__f_m_type(a_types[i]), false));
            }
        }

        [Restores(ISMI, "TryExecuteModules")]
        public static bool IScheduleManagerInstance_TryExecuteModules(List<ScheduleManagerModule> a_modules, IScheduleManagerInstance a_instance, bool a_isRepeat, int a_actorId,
            CalendarTime a_time, ref SM_ScheduleC a_scheduleC, ref SM_ActionMapC a_actionMapC) {
            foreach (ScheduleManagerModule module in a_modules) {
                if (module.TryGetAction(a_instance, a_isRepeat, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            }
            return false;
        }

        [Restores(ISMI, "TryExecuteModules")]
        public static bool IScheduleManagerInstance_TryExecuteModulesForItem(List<ScheduleManagerModule> a_modules, ItemActorType a_item, IScheduleManagerInstance a_instance, int a_actorId,
            CalendarTime a_time, ref SM_ScheduleC a_scheduleC, ref SM_ActionMapC a_actionMapC) {
            foreach (ScheduleManagerModule module in a_modules) {
                if (module.TryGetActionForItem(a_instance, a_item, a_actorId, a_time, false, ref a_scheduleC, ref a_actionMapC)) return true;
            }
            return false;
        }

        // ================================================================ SimplePermissionScheduleManager (SO side)

        [Restores(SPSM, "get_SortOrder")]
        public static int Perm_get_SortOrder(SimplePermissionScheduleManager self) => self.m_sortOrder;

        [Restores(SPSM, "GetManagerInstance")]
        public static IScheduleManagerInstance Perm_GetManagerInstance(SimplePermissionScheduleManager self) => self.CreateInstance();

        // ================================================================ SimplePermissionScheduleManager.Instance

        [Restores(SPSM_I, ".ctor")]
        public static void PermInstance_Ctor(SM_PermInstance self) {
            SM_PermInstance.__f_m_validActions(self) = new List<ActionLink>();
        }

        [Restores(SPSM_I, "InitInternal")]
        public static void PermInstance_InitInternal(SM_PermInstance self) => SM_PermInstance.__f_m_validActions(self).Clear();

        [Restores(SPSM_I, "CacheActions")]
        public static void PermInstance_CacheActions(SM_PermInstance self) => SM_PermInstance.__f_m_validActions(self).Clear();

        [Restores(SPSM_I, "TryGetAction")]
        public static bool PermInstance_TryGetAction(SM_PermInstance self, int a_actorId, TimeManager.LocalTimeTicker a_time, ref SM_ScheduleC a_scheduleC, ref SM_ActionMapC a_actionMapC,
            out bool a_continueNextFrame) {
            a_continueNextFrame = false;
            if (self.TryExitTown(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC)) return true;
            if (self.TrySelfActions(a_actorId, self.Source.m_preSelfArchetypes, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC)) return true;
            if (self.TryPermissions(a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC)) return true;
            if (self.TrySelfActions(a_actorId, self.Source.m_selfArchetypes, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC)) return true;
            // Nothing to do: report "handled" unless the manager wants the default manager to have a go.
            return !self.Source.m_fallbackToDefaultIfFail;
        }

        // A spawned NPC whose "leave" stat reached its cap leaves the town: pooled NPCs (tourist pools) through
        // TouristScheduleManager.LeaveTown; a discovered townie just has the stat cleared; everyone else is disabled
        // and runs the global SpawnOut logic.
        [Restores(SPSM_I, "TryExitTown")]
        public static bool PermInstance_TryExitTown(SM_PermInstance self, int a_actorId, CalendarTime a_time, ref SM_ScheduleC a_scheduleC, ref SM_ActionMapC a_actionMapC) {
            SimplePermissionScheduleManager source = self.Source;
            if (!source.m_tryExitTown) return false;
            if (source.m_checkFlagToSeeIfCanExitTown && !StoryManager.Instance.IsFlagActive(source.m_tryExitTownFlag)) return false;
            if (!SpawnedActorComponent.Components.TryGet(a_actorId, out SpawnedActorComponent spawnedC)) return false;

            StatType leaveStat = GlobalVars_Stats.Instance.LeaveStat;
            StatModule.Component statC = StatModule.Component.Components.Get(a_actorId);
            if (statC.GetStatValue(leaveStat, false) < statC.GetCap(leaveStat, false)) return false;

            if (!(spawnedC.PoolId == UID.Invalid))
                return TouristScheduleManager.Instance.LeaveTown(a_actorId, ref a_scheduleC, ref a_actionMapC);

            if (NPCDefSO.TryGetTownie(a_actorId, out NPCDefSO townie) && IDiscoverable.IsDiscovered(townie)) {
                statC.ClearStat(leaveStat);
                statC.Commit(true);
                return true;
            }

            DisabledActors.DisableActor(a_actorId, true);
            SM_VariableGroup spawnOut = GlobalVars.Get<GlobalVars_Logic>().SpawnOut;
            var logicC = new LogicComponent(0, a_actorId, a_actorId, spawnOut);
            int logicId = LogicSystem.Execute(a_actorId, a_actorId, logicC);
            if (SM_ScheduleC.Components.TryGet(a_actorId, out SM_ScheduleC scheduleC)) {
                scheduleC.ActiveLogicId = logicId;
                SM_ScheduleC.Components.Commit(scheduleC, true);
            }
            return true;
        }

        [Restores(SPSM_I, "TryPermissions")]
        public static bool PermInstance_TryPermissions(SM_PermInstance self, int a_actorId, CalendarTime a_time, ref SM_ScheduleC a_scheduleC, ref SM_ActionMapC a_actionMapC) {
            if (!PermissionsModule.Component.Components.TryGet(a_actorId, out PermissionsModule.Component permissionsC)) return false;
            if (permissionsC.AssignedPermissions == null) return false;

            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                foreach (KeyValuePair<PermissionsDef, HashSet<int>> pair in permissionsC.AssignedPermissions) {
                    PermissionsDef filter = self.Source.m_permissionsDef;
                    if (filter != null && pair.Key != self.Source.m_permissionsDef) continue;
                    foreach (int assigned in pair.Value) ActorUtils.AddAllChildren(assigned, ref actors);
                }

                ActionArchetype[] archetypes = self.Source.m_archetypes;
                for (int i = 0; i < archetypes.Length; i++) {
                    ActionArchetype archetype = archetypes[i];
                    foreach (int targetId in actors) {
                        if (archetype.TryExecute(a_actorId, targetId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
                    }
                }
                return false;
            }
        }

        [Restores(SPSM_I, "TrySelfActions")]
        public static bool PermInstance_TrySelfActions(SM_PermInstance self, int a_actorId, ActionArchetype[] a_sourceSelfArchetypes, CalendarTime a_time, ref SM_ScheduleC a_scheduleC,
            ref SM_ActionMapC a_actionMapC) {
            if (a_sourceSelfArchetypes == null) return false;
            for (int i = 0; i < a_sourceSelfArchetypes.Length; i++) {
                if (a_sourceSelfArchetypes[i].TryExecute(a_actorId, a_actorId, a_time, ref a_scheduleC, ref a_actionMapC, false, true)) return true;
            }
            return false;
        }

        // Leaf outside the seven areas (TryPermissions needs it): the actor itself when it has an ActionsModule
        // component, then every descendant, depth first. An id already in the set stops the walk.
        [Restores("Core.Actors.ActorUtils", "AddAllChildren")]
        public static void ActorUtils_AddAllChildren(int a_actor, ref HashSet<int> a_actors) {
            if (!ActorManager.Instance.m_actors.TryGetValue(a_actor, out Actor actor)) return;
            if (a_actors.Contains(a_actor)) return;
            if (ActionsModule.Component.Components.Has(a_actor)) a_actors.Add(a_actor);
            foreach (int child in Actor.__f_m_children(actor)) ActorUtils.AddAllChildren(child, ref a_actors);
        }

        // ================================================================ SimpleScheduleManager (+ Instance)

        [Restores(SSM, "get_SortOrder")]
        public static int Simple_get_SortOrder(SimpleScheduleManager self) => self.m_sortOrder;

        [Restores(SSM, "GetManagerInstance")]
        public static IScheduleManagerInstance Simple_GetManagerInstance(SimpleScheduleManager self) => self.CreateInstance();

        [Restores(SSM_I, ".ctor")]
        public static void SimpleInstance_Ctor(SM_SimpleInstance self) {
            SM_SimpleInstance.__f_m_potentialActors(self) = new HashSet<int>();
            SM_SimpleInstance.__f_m_validActions(self) = new List<ActionLink>();
            SM_SimpleInstance.__f_m_actionCollection(self) = new SM_Collection();
        }

        [Restores(SSM_I, "OnDisposeInternal")]
        public static void SimpleInstance_OnDisposeInternal(SM_SimpleInstance self) => SM_SimpleInstance.__f_m_actionCollection(self).Clear();

        // ================================================================ ActionArchetype

        // Tries every action of a_ownerId's ActionsModule (the SOURCE asset's list, not a per-actor copy) for a_actorId.
        [Restores(AA, "TryExecute")]
        public static bool ActionArchetype_TryExecute(ActionArchetype self, int a_actorId, int a_ownerId, CalendarTime a_time, ref SM_ScheduleC a_scheduleC, ref SM_ActionMapC a_actionMapC,
            bool a_checkSuccessCooldown, bool a_checkFailureCooldown) {
            if (!ActionsModule.Component.Components.TryGet(a_ownerId, out ActionsModule.Component actionsC)) return false;
            SM_ActionDefinition[] actions = ActionsModule.__f_m_actions(actionsC.Source);
            for (int i = 0; i < actions.Length; i++) {
                SM_ActionDefinition action = actions[i];
                if (a_scheduleC.IsOnCooldown(a_ownerId, action, a_time, a_checkSuccessCooldown, a_checkFailureCooldown)) continue;
                if (!PermissionsDef.HasSelfPermissions(action, a_actorId, a_ownerId)) continue;
                if (!PermissionsDef.CheckPermission(a_actorId, action.Permissions)) continue;
                if (action.TryExecute(a_actorId, a_ownerId, self, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
            }
            return false;
        }

        // First action of a_ownerId that uses this archetype: sets up (does not start) its first logic entry.
        // a_map is not used by the native code.
        [Restores(AA, "TrySetup")]
        public static bool ActionArchetype_TrySetup(ActionArchetype self, int a_actorId, int a_ownerId, ActionMap a_map, out LogicComponent a_logic) {
            ActionsModule.Component actionsC = ActionsModule.Component.Components.Get(a_ownerId);
            SM_ActionDefinition[] actions = ActionsModule.__f_m_actions(actionsC.Source);
            for (int i = 0; i < actions.Length; i++) {
                SM_ActionDefinition action = actions[i];
                switch (action.Mode) {
                    case SM_ActionDefinition.EMode.Action:
                        if (action.Action.Archetype != self) break;
                        if (action.Action.Logic.Length <= 0) break;
                        return LogicSystem.TrySetupLogic(action.GUID, a_ownerId, a_actorId, SM_ActionLogic.__f_m_logic(action.Action.Logic[0]).VariableGroup, out a_logic);
                    case SM_ActionDefinition.EMode.VariableGroup:
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            a_logic = default;
            return false;
        }

        [Restores(AA, "CanPerformWithMap")]
        public static bool ActionArchetype_CanPerformWithMap(ActionArchetype self, int a_actorId, int a_ownerId, ActionMap a_map) {
            if (!ActionsModule.Component.Components.TryGet(a_ownerId, out ActionsModule.Component actionsC)) return false;
            SM_ActionDefinition[] actions = ActionsModule.__f_m_actions(actionsC.Source);
            for (int i = 0; i < actions.Length; i++) {
                SM_ActionDefinition action = actions[i];
                switch (action.Mode) {
                    case SM_ActionDefinition.EMode.Action: {
                        if (action.Action.Archetype != self) break;
                        SM_ActionLogic[] logics = action.Action.Logic;
                        for (int j = 0; j < logics.Length; j++) {
                            if (ActionsHelper.IsActionValid(action.GUID, a_actorId, a_ownerId, logics[j], a_map)) return true;
                        }
                        break;
                    }
                    case SM_ActionDefinition.EMode.VariableGroup:
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            return false;
        }

        // ================================================================ ActionDef / ActionDef.ActionLogic

        [Restores(AD, "GetVariableGroup")]
        public static SM_VariableGroup ActionDef_GetVariableGroup(ActionDef self, int a_agentId, UID a_guid) {
            SM_ActionLogic[] logics = self.Logic;
            for (int i = 0; i < logics.Length; i++) {
                VariableGroupSO logic = logics[i].GetLogic(a_agentId, true);
                if (logic.VariableGroup.GUID == a_guid) return logic.VariableGroup;
            }
            return null;
        }

        [Restores(AL, ".cctor")]
        public static void ActionLogic_Cctor() {
            SM_ActionLogic.__f_s_checkConditionsMarker() = new ProfilerMarker("Check Conditions");
            SM_ActionLogic.__f_s_checkScheduleConditionsMarker() = new ProfilerMarker("Check Schedule Conditions");
        }

        [Restores(AL, "get_ID")]
        public static UID ActionLogic_get_ID(SM_ActionLogic self) => SM_ActionLogic.__f_m_id(self);

        [Restores(AL, "set_ID")]
        public static void ActionLogic_set_ID(SM_ActionLogic self, UID value) => SM_ActionLogic.__f_m_id(self) = value;

        [Restores(AL, "get_Logic")]
        public static VariableGroupSO ActionLogic_get_Logic(SM_ActionLogic self) => SM_ActionLogic.__f_m_logic(self);

        [Restores(AL, "get_NPCLogic")]
        public static VariableGroupSO ActionLogic_get_NPCLogic(SM_ActionLogic self) => SM_ActionLogic.__f_m_npcLogic(self);

        [Restores(AL, "get_Name")]
        public static string ActionLogic_get_Name(SM_ActionLogic self) => SM_ActionLogic.__f_m_logic(self).name;

        // No maps listed: only valid without an active map.
        [Restores(AL, "ContainsMap")]
        public static bool ActionLogic_ContainsMap(SM_ActionLogic self, ActionMap map) {
            if (self.ActionMaps != null && self.ActionMaps.Length != 0) return Enumerable.Contains(self.ActionMaps, map);
            return map == null;
        }

        [Restores(AL, "CheckConditions")]
        public static bool ActionLogic_CheckConditions(SM_ActionLogic self, int a_agentId, int a_ownerId) {
            using (SM_ActionLogic.__f_s_checkConditionsMarker().Auto()) {
                if (self.Condition) return self.Condition.Condition.Group.Evaluate(a_agentId, a_ownerId);
                return true;
            }
        }

        [Restores(AL, "CheckScheduleConditions")]
        public static bool ActionLogic_CheckScheduleConditions(SM_ActionLogic self, int a_agentId, int a_ownerId) {
            using (SM_ActionLogic.__f_s_checkScheduleConditionsMarker().Auto()) {
                if (self.ScheduleCondition && !self.ScheduleCondition.Condition.Group.Evaluate(a_agentId, a_ownerId)) return false;
                return self.CheckConditions(a_agentId, a_ownerId);
            }
        }

        // NPC agents get the NPC variant of the logic when one is assigned.
        [Restores(AL, "GetLogic")]
        public static VariableGroupSO ActionLogic_GetLogic(SM_ActionLogic self, int a_agentId, bool a_useNPCCheck) {
            if (a_useNPCCheck && SM_ActionLogic.__f_m_npcLogic(self) && !IsPlayerId(a_agentId)) return SM_ActionLogic.__f_m_npcLogic(self);
            return SM_ActionLogic.__f_m_logic(self);
        }

        // ================================================================ ActionLink

        [Restores(LINK, ".ctor")]
        public static void ActionLink_Ctor(ref ActionLink self, ActionLink.ELinkType a_linkLinkType, int a_ownerId, int a_actionGuid, int a_index, int a_actionIndex, bool a_isMapActivation,
            ActionMap[] a_requiredActionMaps, ActionArchetype a_archetype) {
            self.Index = a_index;
            self.ActionIndex = a_actionIndex;
            self.IsMapActivation = a_isMapActivation;
            self.ActionGUID = a_actionGuid;
            self.RequiredActionMaps = a_requiredActionMaps;
            self.LinkType = a_linkLinkType;
            self.OwnerId = a_ownerId;
            self.Archetype = a_archetype;
        }

        [Restores(LINK, "GetAction")]
        public static bool ActionLink_GetAction(ref ActionLink self, out SM_ActionDefinition a_action) {
            if (!self.IsMapActivation) {
                ActionsModule.Component actionsC = ActionsModule.Component.Components.Get(self.OwnerId);
                if (actionsC.Source == null)
                    throw new Exception(string.Format("ActionsModule with null source on {0}:{1} - Index:{2}, LinkType:{3}, GUID:{4}", self.OwnerId,
                        ActorManager.Instance.GetActorType(self.OwnerId), self.Index, self.LinkType, self.ActionGUID));
                if (ActionsModule.__f_m_actions(actionsC.Source) == null)
                    throw new Exception(string.Format("ActionsModule with null source actions on {0}:{1} - Index:{2}, LinkType:{3}, GUID:{4}", self.OwnerId,
                        ActorManager.Instance.GetActorType(self.OwnerId), self.Index, self.LinkType, self.ActionGUID));
                a_action = ActionsModule.__f_m_actions(actionsC.Source)[self.Index];
                return true;
            }
            ActionMapProviderModule.Component providerC = ActionMapProviderModule.Component.Components.Get(self.OwnerId);
            var activated = providerC.Source.ActionMap as ActionMap_Activated;
            if (activated) {
                a_action = activated.m_activationLogic;
                return true;
            }
            a_action = null;
            return false;
        }

        [Restores(LINK, "CheckActorPermissions")]
        public static bool ActionLink_CheckActorPermissions(ref ActionLink self, int a_actorId, ref SM_ActionDefinition a_actionDefinition) {
            int ownerId = self.OwnerId;
            int flags = (int)a_actionDefinition.ActorPermissions;
            bool allowed = flags == 0
                || ((flags & (int)SM_ActionDefinition.EActionPermissions.Self) != 0 && a_actorId == ownerId)
                || ((flags & (int)SM_ActionDefinition.EActionPermissions.Parent) != 0 && Actor.IsChildOf(ownerId, a_actorId))
                || ((flags & (int)SM_ActionDefinition.EActionPermissions.Child) != 0 && Actor.IsChildOf(a_actorId, ownerId));
            if (!allowed) return false;
            if (!PermissionsDef.CheckPermission(a_actorId, self.OwnerId, a_actionDefinition.Permissions)) return false;
            if (self.LinkType == ActionLink.ELinkType.Action) {
                SM_ActionLogic logic = a_actionDefinition.Action.Logic[self.ActionIndex];
                if (!PermissionsDef.CheckPermission(a_actorId, self.OwnerId, logic.Permissions)) return false;
            }
            return true;
        }

        [Restores(LINK, "IsAuto")]
        public static bool ActionLink_IsAuto(ref ActionLink self, ActionMap_Activated a_map) {
            if (!Enumerable.Contains(self.RequiredActionMaps, a_map)) return false;
            ActionMap.Mapping[] mappings = a_map.m_activatedMappings;
            for (int i = 0; i < mappings.Length; i++) {
                if (mappings[i].Archetype == self.Archetype) return true;
            }
            return false;
        }

        // ================================================================ ActionPriority

        // Priority is the value cached in the asset (EPriority.NONE = -100000 means "never cached").
        [Restores(AP, "get_PriorityValue")]
        public static int ActionPriority_get_PriorityValue(ref ActionPriority self) {
            if (ActionPriority.__f_Priority(ref self) != ActionPriority.EPriority.NONE) return (int)ActionPriority.__f_Priority(ref self);
            Debug.LogException(new Exception("Anthony - Uncached priority value!"));
            return DataSourceValue<int>.GetOrElse(ActionPriority.__f_BasePriority(ref self), 0);
        }

        // ================================================================ PotentialAction: statics, pool

        [Restores(PA, ".cctor")]
        public static void PotentialAction_Cctor() {
            PotentialAction.__f_s_calculateDistanceMarker() = new ProfilerMarker("PotentialAction.CalculateDistance");
            PotentialAction.__f_s_calculateStatWeightMarker() = new ProfilerMarker("PotentialAction.CalculateStatWeight");
            PotentialAction.__f_s_customWeightMarker() = new ProfilerMarker("PotentialAction.CustomWeight");
            PotentialAction.__f_s_positionMarker() = new ProfilerMarker("PotentialAction.PositionSummary");
            PotentialAction.__f_s_completeStatMarker() = new ProfilerMarker("PotentialAction.OnCompleteStats");
            PotentialAction.__f_s_completeDesireMarker() = new ProfilerMarker("PotentialAction.OnCompleteDesireWeight");
            PotentialAction.__f_s_calculatePriorityMarker() = new ProfilerMarker("PotentialAction.CalculatePriority");
            PotentialAction.Pool = new ObjectPool<PotentialAction>(PotentialAction.Pool_OnCreate, PotentialAction.Pool_OnGet, PotentialAction.Pool_OnRelease, PotentialAction.Pool_OnDestroy,
                false, 10, 20000);
        }

        [Restores(PA, ".ctor")]
        public static void PotentialAction_Ctor(PotentialAction self) {
            PotentialAction.__f_m_validActionPositions(self) = new List<PotentialPosition>();
            PotentialAction.__f_m_matchedGoals(self) = new List<ScheduleGoal>();
            PotentialAction.__f_m_onCompleteStats(self) = new List<SM_ApplyValue>();
        }

        [Restores(PA, "Pool_OnCreate")]
        public static PotentialAction PotentialAction_Pool_OnCreate() => new PotentialAction();

        [Restores(PA, "Pool_OnRelease")]
        public static void PotentialAction_Pool_OnRelease(PotentialAction a_potentialAction) {
            if (a_potentialAction != null) a_potentialAction.OnRelease();
        }

        // m_matchedGoals, m_onCompleteStats, the weights and m_collectionCount are NOT reset here (Init redoes them).
        [Restores(PA, "OnRelease")]
        public static void PotentialAction_OnRelease(PotentialAction self) {
            self.SourceGUID = -1;
            self.AgentId = -1;
            self.OwnerId = -1;
            PotentialAction.__f_m_logic(self) = null;
            PotentialAction.__f_m_actionDefinition(self) = null;
            PotentialAction.__f_m_mapping(self) = null;
            PotentialAction.__f_m_validActionPositions(self).Clear();
            PotentialAction.__f_m_overridePriority(self) = default;
            PotentialAction.__f_m_statValues(self) = 0f;
            PotentialAction.__f_m_calculatedPriority(self) = 0;
            PotentialAction.__f_m_isValidDistance(self) = false;
            PotentialAction.__f_m_distance(self) = 0;
            self.ExecutionState = PotentialAction.EExecutionState.Invalid;
        }

        [Restores(PA, "CreateInline")]
        public static void PotentialAction_CreateInline(int a_sourceGUID, int a_agentId, int a_ownerId, SM_ActionDefinition a_definition, List<ScheduleGoal> a_matchedGoals, out PotentialAction a_result) {
            a_result = PotentialAction.Pool.Get();
            PotentialAction.__f_m_mode(a_result) = PotentialAction.EMode.Inline;
            a_result.SourceGUID = a_sourceGUID;
            a_result.AgentId = a_agentId;
            a_result.OwnerId = a_ownerId;
            PotentialAction.__f_m_actionDefinition(a_result) = a_definition;
            a_result.Init(a_matchedGoals);
        }

        [Restores(PA, "Create")]
        public static void PotentialAction_Create(int a_sourceGUID, int a_agentId, int a_ownerId, SM_ActionLogic a_logic, SM_ActionDefinition a_actionDefinition, List<ScheduleGoal> a_matchedGoals,
            ActionMap.Mapping a_mapping, out PotentialAction a_result) {
            a_result = PotentialAction.Pool.Get();
            PotentialAction.__f_m_mode(a_result) = PotentialAction.EMode.ActionDef;
            a_result.SourceGUID = a_sourceGUID;
            a_result.AgentId = a_agentId;
            a_result.OwnerId = a_ownerId;
            PotentialAction.__f_m_logic(a_result) = a_logic;
            PotentialAction.__f_m_mapping(a_result) = a_mapping;
            PotentialAction.__f_m_actionDefinition(a_result) = a_actionDefinition;
            a_result.Init(a_matchedGoals);
        }

        [Restores(PA, "AddToCollection")]
        public static void PotentialAction_AddToCollection(PotentialAction self) => PotentialAction.__f_m_collectionCount(self)++;

        [Restores(PA, "RemoveFromCollection")]
        public static void PotentialAction_RemoveFromCollection(PotentialAction self) {
            if (--PotentialAction.__f_m_collectionCount(self) == 0) PotentialAction.Pool.Release(self);
        }

        // ================================================================ PotentialAction: Init and weights

        [Restores(PA, "Init")]
        public static void PotentialAction_Init(PotentialAction self, List<ScheduleGoal> a_matchedGoals) {
            self.CalculatePriority();
            using (PotentialAction.__f_s_calculateDistanceMarker().Auto()) self.CalculateDistance();
            using (PotentialAction.__f_s_calculateStatWeightMarker().Auto()) {
                PotentialAction.__f_m_matchedGoals(self).Clear();
                if (a_matchedGoals != null) {
                    PotentialAction.__f_m_matchedGoals(self).AddRange(a_matchedGoals);
                    self.CalculateStatWeight();
                }
            }
            using (PotentialAction.__f_s_positionMarker().Auto())
                self.PositionDesire = Core.Actors.Actions.Positions.ActionPositionHelper.GetPositionDesire(self.SourceGUID, self.AgentId, self.OwnerId);
            using (PotentialAction.__f_s_completeStatMarker().Auto()) {
                PotentialAction.__f_m_onCompleteStats(self).Clear();
                self.GetOnCompleteStats(ref PotentialAction.__f_m_onCompleteStats(self));
            }
            using (PotentialAction.__f_s_completeDesireMarker().Auto()) self.CalculateDesireWeight();
            using (PotentialAction.__f_s_customWeightMarker().Auto()) {
                if (Trait_ModifyWeight.TryGetCustomWeight(self.AgentId, self.OwnerId, out float multiplier)) PotentialAction.__f_m_desireWeight(self) *= multiplier;
            }
            self.OnWeightSet();
        }

        // Priority of the owner's ActionDefinition, plus the ActionDef logic's own priority.
        [Restores(PA, "CalculatePriority")]
        public static void PotentialAction_CalculatePriority(PotentialAction self) {
            using (PotentialAction.__f_s_calculatePriorityMarker().Auto()) {
                int priority = PotentialAction.__f_m_actionDefinition(self).ActionPriority.PriorityValue;
                PotentialAction.__f_m_calculatedPriority(self) = priority;
                if (PotentialAction.__f_m_mode(self) == PotentialAction.EMode.ActionDef)
                    PotentialAction.__f_m_calculatedPriority(self) = PotentialAction.__f_m_logic(self).ActionPriority.PriorityValue + priority;
            }
        }

        // Falloff = 1 / (distance^0.8 + 1); 0 when agent and owner are not on the same level.
        [Restores(PA, "CalculateDistance")]
        public static void PotentialAction_CalculateDistance(PotentialAction self) {
            PotentialAction.__f_m_distance(self) = 0;
            bool valid = GridHelper.TryGetDistanceOnSameLevel(self.AgentId, self.OwnerId, out float distance);
            PotentialAction.__f_m_isValidDistance(self) = valid;
            if (!valid) {
                PotentialAction.__f_m_distanceFalloff(self) = 0f;
                return;
            }
            int cells = Mathf.FloorToInt(distance);
            PotentialAction.__f_m_distance(self) = cells;
            PotentialAction.__f_m_distanceFalloff(self) = 1f / (Mathf.Pow(cells, 0.8f) + 1f);
        }

        [Restores(PA, "CalculateStatWeight")]
        public static void PotentialAction_CalculateStatWeight(PotentialAction self) {
            List<ScheduleGoal> goals = PotentialAction.__f_m_matchedGoals(self);
            if (goals.Count == 0) return;
            if (!StatModule.Component.Components.TryGet(self.AgentId, out StatModule.Component statC)) return;
            foreach (ScheduleGoal goal in goals)
                PotentialAction.__f_m_statValues(self) = statC.GetStatValue(goal, false) * statC.GetStatWeight(goal) + PotentialAction.__f_m_statValues(self);
        }

        // Sum over the on-complete stats of smoothstep(normalised stat of the agent).
        [Restores(PA, "CalculateDesireWeight")]
        public static void PotentialAction_CalculateDesireWeight(PotentialAction self) {
            if (!StatModule.Component.Components.Has(self.AgentId)) return;
            float total = 0f;
            foreach (SM_ApplyValue value in PotentialAction.__f_m_onCompleteStats(self)) {
                StatModuleRuntimeData.Data data = StatModuleRuntimeData.Instance.GetOrCreate(self.AgentId, out bool _);
                float normalised = data.GetNormalizedStat(value.Stat);
                total += (3f - (normalised + normalised)) * (normalised * normalised);
            }
            PotentialAction.__f_m_desireWeight(self) = total;
        }

        [Restores(PA, "OnWeightSet")]
        public static void PotentialAction_OnWeightSet(PotentialAction self) {
            self.WeightNoDistance = PotentialAction.__f_m_desireWeight(self);
            self.Weight = PotentialAction.__f_m_desireWeight(self) * PotentialAction.__f_m_distanceFalloff(self);
            float desire = self.PositionDesire;
            if (desire > 1f) {
                self.Weight = 0f;
                self.WeightNoDistance = 0f;
            }
            float keep = 1f - Mathf.Clamp01(desire);
            self.Weight = keep * self.Weight;
            self.WeightNoDistance = keep * self.WeightNoDistance;
        }

        [Restores(PA, "GetOnCompleteStats")]
        public static void PotentialAction_GetOnCompleteStats(PotentialAction self, ref List<SM_ApplyValue> a_values) {
            if (a_values == null) a_values = new List<SM_ApplyValue>();
            PotentialAction.__f_m_actionDefinition(self).OnCompleteDesire.GetValues(self.OwnerId, ref a_values);
        }

        [Restores(PA, "GetNormalisedStat")]
        public static float PotentialAction_GetNormalisedStat(PotentialAction self, Dictionary<StatType, float> a_statValues) {
            foreach (SM_ApplyValue value in PotentialAction.__f_m_onCompleteStats(self)) {
                if (a_statValues.TryGetValue(value.Stat, out float stat)) return stat;
            }
            return 0f;
        }

        [Restores(PA, "GetWeight")]
        public static float PotentialAction_GetWeight(PotentialAction self, float a_distanceBlend) =>
            (self.Weight - self.WeightNoDistance) * Mathf.Clamp01(a_distanceBlend) + self.WeightNoDistance;

        // ================================================================ PotentialAction: getters

        [Restores(PA, "get_DesireWeight")]
        public static float PotentialAction_get_DesireWeight(PotentialAction self) => PotentialAction.__f_m_desireWeight(self);

        [Restores(PA, "get_OnCompleteStats")]
        public static List<SM_ApplyValue> PotentialAction_get_OnCompleteStats(PotentialAction self) => PotentialAction.__f_m_onCompleteStats(self);

        [Restores(PA, "get_IsExecutable")]
        public static bool PotentialAction_get_IsExecutable(PotentialAction self) => self.ExecutionState == PotentialAction.EExecutionState.Valid;

        [Restores(PA, "get_ValidActionPositions")]
        public static List<PotentialPosition> PotentialAction_get_ValidActionPositions(PotentialAction self) => PotentialAction.__f_m_validActionPositions(self);

        [Restores(PA, "get_Mode")]
        public static PotentialAction.EMode PotentialAction_get_Mode(PotentialAction self) => PotentialAction.__f_m_mode(self);

        [Restores(PA, "get_Mapping")]
        public static ActionMap.Mapping PotentialAction_get_Mapping(PotentialAction self) => PotentialAction.__f_m_mapping(self);

        [Restores(PA, "get_MatchedGoals")]
        public static List<ScheduleGoal> PotentialAction_get_MatchedGoals(PotentialAction self) => PotentialAction.__f_m_matchedGoals(self);

        [Restores(PA, "set_OverridePriority")]
        public static void PotentialAction_set_OverridePriority(PotentialAction self, int value) {
            ref OverrideValue<int> over = ref PotentialAction.__f_m_overridePriority(self);
            OverrideValue<int>.__f_m_value(ref over) = value;
            over.Override = true;
        }

        [Restores(PA, "get_CalculatedPriority")]
        public static int PotentialAction_get_CalculatedPriority(PotentialAction self) => PotentialAction.__f_m_calculatedPriority(self);

        [Restores(PA, "get_StatValues")]
        public static float PotentialAction_get_StatValues(PotentialAction self) => PotentialAction.__f_m_statValues(self);

        [Restores(PA, "get_Priority")]
        public static int PotentialAction_get_Priority(PotentialAction self) {
            ref OverrideValue<int> over = ref PotentialAction.__f_m_overridePriority(self);
            return over.Override ? OverrideValue<int>.__f_m_value(ref over) : PotentialAction.__f_m_calculatedPriority(self);
        }

        [Restores(PA, "get_IsValidDistance")]
        public static bool PotentialAction_get_IsValidDistance(PotentialAction self) => PotentialAction.__f_m_isValidDistance(self);

        [Restores(PA, "get_Distance")]
        public static int PotentialAction_get_Distance(PotentialAction self) => PotentialAction.__f_m_distance(self);

        [Restores(PA, "get_Logic")]
        public static SM_ActionLogic PotentialAction_get_Logic(PotentialAction self) => PotentialAction.__f_m_logic(self);

        [Restores(PA, "get_ActionDefinition")]
        public static SM_ActionDefinition PotentialAction_get_ActionDefinition(PotentialAction self) => PotentialAction.__f_m_actionDefinition(self);

        [Restores(PA, "get_ActionDef")]
        public static ActionDef PotentialAction_get_ActionDef(PotentialAction self) {
            SM_ActionDefinition definition = PotentialAction.__f_m_actionDefinition(self);
            return definition != null ? definition.Action : null;
        }

        [Restores(PA, "get_SortMode")]
        public static PotentialAction.PrioritySortMode PotentialAction_get_SortMode(PotentialAction self) {
            switch (PotentialAction.__f_m_mode(self)) {
                case PotentialAction.EMode.ActionDef: return PotentialAction.__f_m_logic(self).ActionPriority.SortMode;
                case PotentialAction.EMode.Inline: return PotentialAction.__f_m_actionDefinition(self).ActionPriority.SortMode;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(PA, "get_Archetype")]
        public static ActionArchetype PotentialAction_get_Archetype(PotentialAction self) {
            switch (PotentialAction.__f_m_mode(self)) {
                case PotentialAction.EMode.ActionDef: return PotentialAction.__f_m_actionDefinition(self).Action.Archetype;
                case PotentialAction.EMode.Inline: return null;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(PA, "get_NumActionPositions")]
        public static int PotentialAction_get_NumActionPositions(PotentialAction self) {
            List<PotentialPosition> positions = PotentialAction.__f_m_validActionPositions(self);
            return positions != null ? positions.Count : -1;
        }

        [Restores(PA, "Equals")]
        public static bool PotentialAction_Equals(PotentialAction self, PotentialAction other) =>
            other != null && self.SourceGUID == other.SourceGUID && self.AgentId == other.AgentId && self.OwnerId == other.OwnerId;

        [Restores(PA, "Equals")]
        public static bool PotentialAction_EqualsIds(PotentialAction self, int a_agentId, int a_ownerId, int a_sourceGUID) =>
            a_agentId == self.AgentId && a_ownerId == self.OwnerId && a_sourceGUID == self.SourceGUID;

        [Restores(PA, "GetHashCode")]
        public static int PotentialAction_GetHashCode(PotentialAction self) => HashCode.Combine(self.SourceGUID, self.AgentId, self.OwnerId);

        [Restores(PA, "GetDebugName")]
        public static string PotentialAction_GetDebugName(PotentialAction self, bool a_useNPCCheck) {
            switch (PotentialAction.__f_m_mode(self)) {
                case PotentialAction.EMode.ActionDef: return PotentialAction.__f_m_logic(self).GetLogic(self.AgentId, a_useNPCCheck).m_threadSafeName;
                case PotentialAction.EMode.Inline: return "Inline: " + PotentialAction.__f_m_actionDefinition(self).VariableGroup.Group.m_threadSafeName;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        // ================================================================ PotentialAction: checks

        [Restores(PA, "CanRepeat")]
        public static bool PotentialAction_CanRepeat(PotentialAction self) {
            switch (PotentialAction.__f_m_mode(self)) {
                case PotentialAction.EMode.ActionDef: {
                    SM_ActionDefinition definition = PotentialAction.__f_m_actionDefinition(self);
                    bool logicRepeat = PotentialAction.__f_m_logic(self).NPCRepeat;
                    return definition.NPCRepeat.Override ? OverrideValue<bool>.__f_m_value(ref definition.NPCRepeat) : logicRepeat;
                }
                case PotentialAction.EMode.Inline: {
                    SM_ActionDefinition definition = PotentialAction.__f_m_actionDefinition(self);
                    return definition.NPCRepeat.Override ? OverrideValue<bool>.__f_m_value(ref definition.NPCRepeat) : false;
                }
                default: throw new ArgumentOutOfRangeException();
            }
        }

        // ActionDefinition.ScheduleCondition, then the logic's conditions; NPC agents on a schedule also need the
        // logic's schedule conditions. Inline actions never pass.
        [Restores(PA, "CheckConditions")]
        public static bool PotentialAction_CheckConditions(PotentialAction self, int a_agentId, bool a_isSchedule) {
            bool ok = true;
            ConditionSO condition = PotentialAction.__f_m_actionDefinition(self).ScheduleCondition;
            if (condition) ok = condition.Condition.Group.Evaluate(a_agentId, self.OwnerId);
            switch (PotentialAction.__f_m_mode(self)) {
                case PotentialAction.EMode.ActionDef:
                    if (!ok) return false;
                    if (!a_isSchedule) return PotentialAction.__f_m_logic(self).CheckConditions(a_agentId, self.OwnerId);
                    if (!PotentialAction.__f_m_logic(self).CheckConditions(a_agentId, self.OwnerId)) return false;
                    if (IsPlayerId(a_agentId)) return true;
                    return PotentialAction.__f_m_logic(self).CheckScheduleConditions(a_agentId, self.OwnerId);
                case PotentialAction.EMode.Inline:
                    return false;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(PA, "IsArchetypeMatch")]
        public static bool PotentialAction_IsArchetypeMatch(PotentialAction self, ActionMap a_map, bool a_isActivated) {
            if (!self.TryGetMapping(out ActionMap.Mapping mapping)) return true;
            return a_map.HasMapping(mapping, a_isActivated);
        }

        [Restores(PA, "CanMapExecute")]
        public static bool PotentialAction_CanMapExecute(PotentialAction self, int a_agentId) =>
            LogicSystem.CanExecute(self.SourceGUID, self.OwnerId, a_agentId, self.GetVariableGroup(true));

        [Restores(PA, "CanExecute")]
        public static bool PotentialAction_CanExecuteOut(PotentialAction self, int a_agentId, out LogicComponent a_logic) =>
            LogicSystem.CanExecute(self.SourceGUID, self.OwnerId, a_agentId, self.GetVariableGroup(false), out a_logic);

        [Restores(PA, "CanExecute")]
        public static bool PotentialAction_CanExecute(PotentialAction self, int a_agentId) =>
            LogicSystem.CanExecute(self.SourceGUID, self.OwnerId, a_agentId, self.GetVariableGroup(false));

        [Restores(PA, "GetVariableGroup")]
        public static SM_VariableGroup PotentialAction_GetVariableGroup(PotentialAction self, bool a_useNPCCheck) {
            switch (PotentialAction.__f_m_mode(self)) {
                case PotentialAction.EMode.ActionDef: return PotentialAction.__f_m_logic(self).GetLogic(self.AgentId, a_useNPCCheck).VariableGroup;
                case PotentialAction.EMode.Inline: return PotentialAction.__f_m_actionDefinition(self).VariableGroup;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(PA, "TryGetMapping")]
        public static bool PotentialAction_TryGetMapping(PotentialAction self, out ActionMap.Mapping a_mapping) {
            a_mapping = null;
            if (PotentialAction.__f_m_mapping(self) == null) return false;
            a_mapping = PotentialAction.__f_m_mapping(self);
            return true;
        }

        [Restores(PA, "Is")]
        public static bool PotentialAction_Is(PotentialAction self, SM_ActionDefinition a_actionDef) {
            SM_ActionDefinition definition = PotentialAction.__f_m_actionDefinition(self);
            return definition != null && a_actionDef != null && definition.GUID == a_actionDef.GUID;
        }

        [Restores(PA, "IsAutoExecutable")]
        public static bool PotentialAction_IsAutoExecutable(PotentialAction self) {
            switch (PotentialAction.__f_m_mode(self)) {
                case PotentialAction.EMode.ActionDef:
                    return PotentialAction.__f_m_mapping(self) != null && PotentialAction.__f_m_mapping(self).Type == ActionArchetype.Def.EInputType.Auto;
                case PotentialAction.EMode.Inline:
                    return false;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(PA, "TryGetBestPosition")]
        public static bool PotentialAction_TryGetBestPositionStatic(List<PotentialPosition> a_positions, out PotentialPosition a_positionOut) {
            a_positionOut = default;
            if (a_positions.Count <= 0) return false;
            a_positionOut = a_positions[0];
            return true;
        }

        [Restores(PA, "TryGetBestPosition")]
        public static bool PotentialAction_TryGetBestPosition(PotentialAction self, out PotentialPosition a_positionOut) =>
            PotentialAction.TryGetBestPosition(PotentialAction.__f_m_validActionPositions(self), out a_positionOut);

        // ================================================================ PotentialAction.Collection

        [Restores(PAC, ".cctor")]
        public static void Collection_Cctor() {
            SM_Collection.CollectionPool = new ObjectPool<SM_Collection>(SM_Collection.Pool_OnCreateCollection, SM_Collection.Pool_OnGet, SM_Collection.Pool_OnRelease, SM_Collection.Pool_OnDestroy,
                true, 10, 10000);
            SM_Collection.__f_s_clearMarker() = new ProfilerMarker("PotentialAction.Clear");
        }

        [Restores(PAC, ".ctor")]
        public static void Collection_Ctor(SM_Collection self) => SM_Collection.__f_m_list(self) = new List<PotentialAction>();

        [Restores(PAC, "Pool_OnCreateCollection")]
        public static SM_Collection Collection_Pool_OnCreateCollection() => new SM_Collection();

        [Restores(PAC, "Pool_OnRelease")]
        public static void Collection_Pool_OnRelease(SM_Collection a_collection) {
            if (a_collection != null) a_collection.Clear();
        }

        [Restores(PAC, "Get")]
        public static PooledObject<SM_Collection> Collection_GetPooled(out SM_Collection a_collection) => SM_Collection.CollectionPool.Get(out a_collection);

        [Restores(PAC, "Get")]
        public static SM_Collection Collection_Get() => SM_Collection.CollectionPool.Get();

        [Restores(PAC, "Return")]
        public static void Collection_Return(SM_Collection self) => SM_Collection.CollectionPool.Release(self);

        [Restores(PAC, "get_Count")]
        public static int Collection_get_Count(SM_Collection self) => SM_Collection.__f_m_list(self).Count;

        [Restores(PAC, "get_Item")]
        public static PotentialAction Collection_get_Item(SM_Collection self, int a_index) => SM_Collection.__f_m_list(self)[a_index];

        [Restores(PAC, "set_Item")]
        public static void Collection_set_Item(SM_Collection self, int a_index, PotentialAction value) => SM_Collection.__f_m_list(self)[a_index] = value;

        [Restores(PAC, "Sort")]
        public static void Collection_Sort(SM_Collection self, Comparison<PotentialAction> a_comparison) => SM_Collection.__f_m_list(self).Sort(a_comparison);

        [Restores(PAC, "Clear")]
        public static void Collection_Clear(SM_Collection self) {
            using (SM_Collection.__f_s_clearMarker().Auto()) {
                List<PotentialAction> list = SM_Collection.__f_m_list(self);
                foreach (PotentialAction action in list) action.RemoveFromCollection();
                list.Clear();
            }
        }

        [Restores(PAC, "Contains")]
        public static bool Collection_Contains(SM_Collection self, PotentialAction a_item) {
            foreach (PotentialAction action in SM_Collection.__f_m_list(self)) {
                if (action.SourceGUID == a_item.SourceGUID && action.AgentId == a_item.AgentId && action.OwnerId == a_item.OwnerId) return true;
            }
            return false;
        }

        [Restores(PAC, "Contains")]
        public static bool Collection_ContainsIds(SM_Collection self, int a_agentId, int a_ownerId, int a_sourceGUID) {
            foreach (PotentialAction action in SM_Collection.__f_m_list(self)) {
                if (a_agentId == action.AgentId && a_ownerId == action.OwnerId && a_sourceGUID == action.SourceGUID) return true;
            }
            return false;
        }

        [Restores(PAC, "CopyTo")]
        public static void Collection_CopyTo(SM_Collection self, PotentialAction[] array, int arrayIndex) => throw new NotImplementedException();

        [Restores(PAC, "Add")]
        public static void Collection_Add(SM_Collection self, PotentialAction a_action) {
            if (a_action == null) return;
            SM_Collection.__f_m_list(self).Add(a_action);
            a_action.AddToCollection();
        }

        [Restores(PAC, "Remove")]
        public static bool Collection_Remove(SM_Collection self, PotentialAction a_action) {
            if (a_action == null) return false;
            if (!SM_Collection.__f_m_list(self).Remove(a_action)) return false;
            a_action.RemoveFromCollection();
            return true;
        }

        [Restores(PAC, "IndexOf")]
        public static int Collection_IndexOf(SM_Collection self, PotentialAction a_item) => SM_Collection.__f_m_list(self).IndexOf(a_item);

        [Restores(PAC, "Insert")]
        public static void Collection_Insert(SM_Collection self, int a_index, PotentialAction a_item) {
            if (a_item == null) return;
            SM_Collection.__f_m_list(self).Insert(a_index, a_item);
            a_item.AddToCollection();
        }

        [Restores(PAC, "RemoveAt")]
        public static void Collection_RemoveAt(SM_Collection self, int a_index) {
            List<PotentialAction> list = SM_Collection.__f_m_list(self);
            PotentialAction action = list[a_index];
            list.RemoveAt(a_index);
            action.RemoveFromCollection();
        }

        [Restores(PAC, "Shuffle")]
        public static void Collection_ShuffleFrom(SM_Collection self, int a_index) => BaseExtensions.Shuffle(SM_Collection.__f_m_list(self), a_index);

        [Restores(PAC, "Shuffle")]
        public static void Collection_Shuffle(SM_Collection self) => BaseExtensions.Shuffle(SM_Collection.__f_m_list(self), 0);

        // Copies the entries (shared, reference counted) into a_collection, which is cleared or taken from the pool.
        [Restores(PAC, "Clone")]
        public static void Collection_Clone(SM_Collection self, ref SM_Collection a_collection) {
            if (a_collection != null) a_collection.Clear();
            else a_collection = SM_Collection.Get();
            foreach (PotentialAction action in SM_Collection.__f_m_list(self)) a_collection.Add(action);
        }

        // ================================================================ SerializedAction

        [Restores(SA, "get_IsValid")]
        public static bool SerializedAction_get_IsValid(ref SerializedAction self) => self.OwnerId > 0 && self.AgentId > 0;

        // CanRepeat is not written here (stays false).
        [Restores(SA, "Create")]
        public static SerializedAction SerializedAction_Create(LogicComponent a_component, ActionArchetype a_archetype) {
            SerializedAction result = default;
            result.VariableGroupUID = a_component.VariableGroupGUID;
            result.OwnerId = a_component.OwnerId;
            result.AgentId = a_component.AgentActor;
            result.SourceGUID = a_component.SourceGUID;
            result.Archetype = a_archetype;
            return result;
        }

        [Restores(SA, "TryResolveVariableGroup")]
        public static bool SerializedAction_TryResolveVariableGroup(ref SerializedAction self, out SM_VariableGroup a_group) {
            a_group = null;
            if (self.OwnerId <= 0 || self.AgentId <= 0) return false;
            if (!self.VariableGroupUID.IsValid()) return false;
            a_group = LogicComponent.GetVariableGroup(self.SourceGUID, self.AgentId, self.OwnerId, self.VariableGroupUID);
            return true;
        }

        [Restores(SA, "IsMatch")]
        public static bool SerializedAction_IsMatch(ref SerializedAction self, int a_ownerId, int a_sourceGUID) => self.OwnerId == a_ownerId && self.SourceGUID == a_sourceGUID;
    }
}
