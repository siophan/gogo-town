using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Modules;
using Core.Actors.Permissions;
using Core.Common;
using Core.Common.Data;
using Core.Actors.Schedules;
using Core.Calendar;
using Core.GameLogic;
using Core.Managers.Common;
using Core.Sim.Systems;
using Core.Utils;
using SMx_ActionDefinition = Core.Actors.Modules.ActionsModule.ActionDefinition;
using SMx_ActionMapC = Core.Actors.Modules.ActionMapModule.Component;
using SMx_MascotInstance = Core.Actors.Actions.Scheduling.MascotScheduleManager.Instance;
using SMx_ScheduleC = Core.Actors.Modules.ScheduleModule.Component;
using SMx_SimpleInstance = Core.Actors.Actions.Scheduling.SimpleScheduleManager.Instance;

namespace GGT.Recovery.States {
    // Schedule managers of the "sched2" area: MascotScheduleManager, SimpleScheduleManager (rest), GarbirdScheduleManager
    // (RestoredSchedMiscB.cs), TouristSorter / TouristTaskCache (RestoredSchedMiscC.cs).
    //
    //   MascotScheduleManager.Instance.TryGetAction:
    //     1. pending outfit changes (NPCDefinitionModule pending / pending-remove stacks) -> GlobalVars_Actions.Archetype_ChangeClothes
    //     2. when the last action was the mascot idle (Source.m_mascotIdle), try the cached mascot actions (every
    //        ActionDef logic of the actor's own ActionsModule actions whose archetype is Source.m_mascotActionArchetype),
    //        starting at a random index
    //     3. otherwise / nothing executed: Source.m_mascotIdle.TryExecuteFirst; always reports "handled".
    //
    // approx (whole file): component collections are read through the component's own static `Components` field where
    // native goes through the module-level getter (ActionsModule.Components): same object.
    public static class RestoredSchedMisc {
        const string MSM = "Core.Actors.Actions.Scheduling.MascotScheduleManager";
        const string MSM_I = "Core.Actors.Actions.Scheduling.MascotScheduleManager/Instance";
        const string SSM = "Core.Actors.Actions.Scheduling.SimpleScheduleManager";
        const string SSM_I = "Core.Actors.Actions.Scheduling.SimpleScheduleManager/Instance";
        const string ISMI_SETOWNER = "Core.Actors.Actions.Scheduling.IScheduleManagerInstance.SetOwnerId";

        // ================================================================ MascotScheduleManager (SO side)

        [Restores(MSM, ".ctor")]
        public static void Mascot_Ctor(MascotScheduleManager self) { }

        [Restores(MSM, "GetManagerInstance")]
        public static IScheduleManagerInstance Mascot_GetManagerInstance(MascotScheduleManager self) => self.CreateInstance();

        // ================================================================ MascotScheduleManager.Instance

        [Restores(MSM_I, ".ctor")]
        public static void MascotInstance_Ctor(SMx_MascotInstance self) { }

        // The exported class carries an empty explicit implementation that hides the default interface method
        // (native: the vtable slot points at IScheduleManagerInstance.SetOwnerId itself).
        [Restores(MSM_I, ISMI_SETOWNER)]
        public static void MascotInstance_SetOwnerId(SMx_MascotInstance self, string a_name, int a_ownerId) {
            self.Name = a_name;
            self.OwnerId = a_ownerId;
            self.InitInternal();
        }

        [Restores(MSM_I, "OnCreatedInternal")]
        public static void MascotInstance_OnCreatedInternal(SMx_MascotInstance self) { }

        [Restores(MSM_I, "OnDisposeInternal")]
        public static void MascotInstance_OnDisposeInternal(SMx_MascotInstance self) { }

        [Restores(MSM_I, "InitInternal")]
        public static void MascotInstance_InitInternal(SMx_MascotInstance self) { }

        [Restores(MSM_I, "Tick")]
        public static void MascotInstance_Tick(SMx_MascotInstance self, TimeManager.LocalTimeTicker a_time) { }

        [Restores(MSM_I, "TryGetAction")]
        public static bool MascotInstance_TryGetAction(SMx_MascotInstance self, int a_actorId, TimeManager.LocalTimeTicker a_time, ref SMx_ScheduleC a_scheduleC,
            ref SMx_ActionMapC a_actionMapC, out bool a_continueNextFrame) {
            a_continueNextFrame = false;
            if (NPCDefinitionModule.Component.Components.TryGet(a_actorId, out NPCDefinitionModule.Component npcC)) {
                var pending = NPCDefinitionModule.Component.__f_m_visualDefinitionStackPending(ref npcC);
                var pendingRemove = NPCDefinitionModule.Component.__f_m_visualDefinitionStackPendingRemove(ref npcC);
                if ((pending != null && pending.Count > 0) || (pendingRemove != null && pendingRemove.Count > 0)) {
                    ActionArchetype changeClothes = GlobalVars_Actions.Instance.Archetype_ChangeClothes;
                    if (IndustryWorkExtensions.CanPerform(self, a_actorId, a_actorId, changeClothes)
                        && changeClothes.TryExecute(a_actorId, a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC, false, true))
                        return true;
                }
            }

            StandaloneActionSO idle = self.Source.m_mascotIdle;
            int lastSource = a_scheduleC.LastActiveAction.SourceGUID;
            if (idle.Logic.GUID == lastSource) {
                self.TryCacheMascotActions(a_actorId);
                List<SMx_MascotInstance.ActionRef> actions = SMx_MascotInstance.__f_m_actions(self);
                if (actions != null) {
                    int start = Rando.transitory.Next(actions.Count);
                    for (int i = 0; i < SMx_MascotInstance.__f_m_actions(self).Count; i++) {
                        List<SMx_MascotInstance.ActionRef> list = SMx_MascotInstance.__f_m_actions(self);
                        if (self.TryExecute(list[(i + start) % list.Count], a_actorId, a_time, ref a_scheduleC, ref a_actionMapC)) return true;
                    }
                }
            }

            self.Source.m_mascotIdle.TryExecuteFirst(a_actorId, a_actorId, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC, ref a_actionMapC, true, true);
            return true;
        }

        // Cooldown, validity, then an inline PotentialAction.Create (ActionDef mode, no mapping) handed to the schedule.
        [Restores(MSM_I, "TryExecute")]
        public static bool MascotInstance_TryExecute(SMx_MascotInstance self, SMx_MascotInstance.ActionRef a_action, int a_actorId, TimeManager.LocalTimeTicker a_time,
            ref SMx_ScheduleC a_scheduleC, ref SMx_ActionMapC a_actionMapC) {
            if (!ActionsModule.Component.Components.TryGet(a_actorId, out ActionsModule.Component actionsC)) return false;
            SMx_ActionDefinition definition = a_action.Definition;
            CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time);
            if (a_scheduleC.IsOnCooldown(a_actorId, definition, time, true, true)) return false;
            if (!ActionsHelper.IsActionValid(definition.GUID, a_actorId, a_actorId, a_action.Logic,
                    SMx_ActionMapC.__f_m_activeActionMapInfo(ref a_actionMapC).Map)) return false;

            PotentialAction action = PotentialAction.Pool.Get();
            PotentialAction.__f_m_mode(action) = PotentialAction.EMode.ActionDef;
            action.SourceGUID = definition.GUID;
            action.AgentId = a_actorId;
            action.OwnerId = a_actorId;
            PotentialAction.__f_m_logic(action) = a_action.Logic;
            PotentialAction.__f_m_mapping(action) = null;
            PotentialAction.__f_m_actionDefinition(action) = definition;
            action.Init(null);

            ActorSchedule.Component scheduleC = ActorSchedule.Component.Components.Get(a_actorId);
            ActorSchedule.GoalMatch match = default;
            scheduleC.GetValidGoals(TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref match);
            if (ScheduleSystem.TryExecuteSchedule(a_actorId, action, match, ref a_scheduleC, false, true)) return true;
            PotentialAction.Pool.Release(action);
            return false;
        }

        // Built once: every ActionDef logic of the actor's ActionsModule actions (Mode == Action) whose ActionDef
        // archetype is the manager's mascot archetype.
        [Restores(MSM_I, "TryCacheMascotActions")]
        public static void MascotInstance_TryCacheMascotActions(SMx_MascotInstance self, int a_actorId) {
            if (SMx_MascotInstance.__f_m_actions(self) != null) return;
            if (!ActionsModule.Component.Components.TryGet(a_actorId, out ActionsModule.Component actionsC)) return;
            SMx_MascotInstance.__f_m_actions(self) = new List<SMx_MascotInstance.ActionRef>();
            SMx_ActionDefinition[] definitions = ActionsModule.__f_m_actions(actionsC.Source);
            for (int i = 0; i < definitions.Length; i++) {
                SMx_ActionDefinition definition = definitions[i];
                if (definition.Mode != SMx_ActionDefinition.EMode.Action) continue;
                if (definition.Action == null) continue;
                if (definition.Action.Archetype != self.Source.m_mascotActionArchetype) continue;
                ActionDef.ActionLogic[] logics = definition.Action.Logic;
                for (int j = 0; j < logics.Length; j++) {
                    SMx_MascotInstance.ActionRef actionRef;
                    actionRef.Definition = definition;
                    actionRef.Def = definition.Action;
                    actionRef.Logic = logics[j];
                    SMx_MascotInstance.__f_m_actions(self).Add(actionRef);
                }
            }
        }

        // ================================================================ SimpleScheduleManager (rest)

        [Restores(SSM, ".ctor")]
        public static void Simple_Ctor(SimpleScheduleManager self) { }

        [Restores(SSM_I, "OnCreatedInternal")]
        public static void SimpleInstance_OnCreatedInternal(SMx_SimpleInstance self) { }

        [Restores(SSM_I, "InitInternal")]
        public static void SimpleInstance_InitInternal(SMx_SimpleInstance self) { }

        [Restores(SSM_I, "Tick")]
        public static void SimpleInstance_Tick(SMx_SimpleInstance self, TimeManager.LocalTimeTicker a_time) { }

        // Rebuilds the candidate actions (CacheActions), collects every link that is not on cooldown and can be
        // performed, shuffles them, sorts them with ScheduleSorting.BasicSort and executes the first that succeeds.
        [Restores(SSM_I, "TryGetAction")]
        public static bool SimpleInstance_TryGetAction(SMx_SimpleInstance self, int a_actorId, TimeManager.LocalTimeTicker a_time, ref SMx_ScheduleC a_scheduleC,
            ref SMx_ActionMapC a_actionMapC, out bool a_continueNextFrame) {
            PotentialAction potential = null;
            a_continueNextFrame = false;
            self.CacheActions(a_actorId, SMx_ActionMapC.__f_m_activeActionMapInfo(ref a_actionMapC).Map);
            ActorSchedule.Component scheduleC = ActorSchedule.Component.Components.Get(a_actorId);
            ActorSchedule.GoalMatch match = default;
            scheduleC.GetValidGoals(TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref match);
            PotentialAction.Collection collection = SMx_SimpleInstance.__f_m_actionCollection(self);
            collection.Clear();
            foreach (ActionLink link in SMx_SimpleInstance.__f_m_validActions(self)) {
                if (!ActorManager.Instance.HasActor(link.OwnerId, true)) continue;
                if (ScheduleSystem.IsTaskOnCooldown(link, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), ref a_scheduleC)) continue;
                if (ScheduleSystem.CanPerformAction(a_actorId, link, match, out potential)) {
                    SMx_SimpleInstance.__f_m_actionCollection(self).Add(potential);
                } else if (potential != null) {
                    PotentialAction.Pool.Release(potential);
                }
            }
            SMx_SimpleInstance.__f_m_actionCollection(self).Shuffle();
            SMx_SimpleInstance.__f_m_actionCollection(self).Sort(new Comparison<PotentialAction>(Core.AI.ScheduleSorting.BasicSort));
            for (int i = 0; i < SMx_SimpleInstance.__f_m_actionCollection(self).Count; i++) {
                PotentialAction action = SMx_SimpleInstance.__f_m_actionCollection(self)[i];
                if (ScheduleSystem.TryExecuteSchedule(a_actorId, action, match, ref a_scheduleC, false, false)) return true;
            }
            return !self.Source.m_fallbackToDefaultIfFail;
        }

        // Potential actors = the actor, everything assigned to it through permissions (with all their children) and,
        // when m_addZonePermissionActions is set, every actor in the construction zones the assigned actors stand in
        // that has actions for a_actionMap; ActionKnowledgeSystem then fills m_validActions.
        [Restores(SSM_I, "CacheActions")]
        public static void SimpleInstance_CacheActions(SMx_SimpleInstance self, int a_actorId, ActionMap a_actionMap) {
            SMx_SimpleInstance.__f_m_potentialActors(self).Clear();
            SMx_SimpleInstance.__f_m_validActions(self).Clear();
            SMx_SimpleInstance.__f_m_potentialActors(self).Add(a_actorId);
            if (PermissionsModule.Component.Components.TryGet(a_actorId, out PermissionsModule.Component permissionsC) && permissionsC.AssignedPermissions != null) {
                foreach (KeyValuePair<PermissionsDef, HashSet<int>> pair in permissionsC.AssignedPermissions) {
                    foreach (int assigned in pair.Value) ActorUtils.AddAllChildren(assigned, ref SMx_SimpleInstance.__f_m_potentialActors(self));
                }
                if (self.Source.m_addZonePermissionActions) {
                    using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> zoneActors)) {
                        foreach (KeyValuePair<PermissionsDef, HashSet<int>> pair in permissionsC.AssignedPermissions) {
                            foreach (int assigned in pair.Value) {
                                if (!ActorManager.Instance.m_actors.TryGetValue(assigned, out Actor actor)) continue;
                                if (Actor.__f_m_zonesDirty(actor)) actor.RefreshZones(true);
                                foreach (int zoneId in Actor.__f_m_zones(actor)) {
                                    if (!ActorManager.Instance.m_actors.TryGetValue(zoneId, out Actor zoneActor)) continue;
                                    ZoneModule zone = Actor.__f_m_actorType(zoneActor).GetModule<ZoneModule>();
                                    if (zone == null || !ZoneModule.__f_m_isConstructionZone(zone)) continue;
                                    ActionKnowledgeSystem.Instance.GetActorsInZone(zoneId, ref zoneActors);
                                }
                            }
                        }
                        foreach (int zoneActorId in zoneActors) {
                            if (ActionKnowledgeSystem.Instance.HasMapActions(zoneActorId, a_actionMap))
                                SMx_SimpleInstance.__f_m_potentialActors(self).Add(zoneActorId);
                        }
                    }
                }
            }
            ActionKnowledgeSystem.Instance.GetValidActions(a_actorId, true, SMx_SimpleInstance.__f_m_potentialActors(self), ref SMx_SimpleInstance.__f_m_validActions(self));
        }
    }
}
