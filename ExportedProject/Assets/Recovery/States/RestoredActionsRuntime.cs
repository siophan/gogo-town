using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Positions;
using Core.Actors.Actions.Positions.Queue;
using Core.Actors.ActionStage;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Permissions;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Alerts;
using Core.Calendar;
using Core.Common;
using Core.Debugging;
using Core.Feelings;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Logic.Elements.Groups;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim.Systems;
using Core.Stats;
using Core.Utils;
using UnityEngine;
using AR_ActionC = Core.Actors.Modules.ActionsModule.Component;
using AR_ActionDef = Core.Actors.Modules.ActionsModule.ActionDefinition;
using AR_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using AR_MapC = Core.Actors.Modules.ActionMapModule.Component;
using AR_MapInfo = Core.Actors.Modules.ActionMapModule.Component.ActionMapInfo;
using AR_PosC = Core.Actors.Modules.PositionModule.Component;
using AR_PosInfo = Core.Actors.Modules.ActionsModule.ActionPositionInfo;
using AR_RotC = Core.Actors.Modules.RotationModule.Component;

namespace GGT.Recovery.States {
    // Runtime side of actions: how an ActionsModule.ActionDefinition becomes a PotentialAction / running logic, and the
    // action position bookkeeping (ActionsModule.Component + ActionPositionMap / ActivePosition / ActiveQueue).
    //
    //   schedule manager -> ActionArchetype.TryExecute -> ActionDefinition.TryExecute (here)
    //     Mode == Action, Action.Archetype == a_archetype, then the FIRST ActionDef.ActionLogic that passes
    //     ActionsHelper.IsActionValid(GUID, actor, owner, logic, actor's ActiveActionMap) decides: a PotentialAction is
    //     created for it and handed to ScheduleSystem.TryExecuteSchedule; no later logic entry is tried.
    //   ActionsHelper.IsActionValid: owner exists, logic.ContainsMap(map), CheckConditions, CheckScheduleConditions,
    //     PermissionsDef.CheckPermission(actor, logic.Permissions), GlobalVars_Logic.CanPathTo.
    //   GlobalVars_Logic.CanPathTo: target = LogicElementGroup_Interact.CalculateTargetPosition (owner position + type
    //     pivot, moved to a reservable action position when the definition has positions), then
    //     GridManager.CanPathTo = "is a cell within [min,max] of the target on the agent's path island".
    //
    // approx (whole file): ProfilerMarker.Auto() scopes are dropped; where native reads a component collection through
    // the module-level static getter (ActionsModule.Components, PositionModule.Components) the component's own static
    // `Components` field is used (same object).
    public static class RestoredActionsRuntime {
        const string AM = "Core.Actors.Modules.ActionsModule";
        const string AD = "Core.Actors.Modules.ActionsModule/ActionDefinition";
        const string AC = "Core.Actors.Modules.ActionsModule/Component";
        const string AH = "Core.Actors.Actions.ActionsHelper";
        const string GVL = "Core.GameLogic.GlobalVars_Logic";
        const string LEGI = "Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Interact";
        const string APH = "Core.Actors.Actions.Positions.ActionPositionHelper";

        // ------------------------------------------------------------------------------------------------------------
        // ActionsModule.ActionDefinition
        // ------------------------------------------------------------------------------------------------------------

        [Restores(AD, "get_ID")]
        public static UID ActionDefinition_get_ID(AR_ActionDef self) => AR_ActionDef.__f_m_uid(self);

        [Restores(AD, "set_ID")]
        public static void ActionDefinition_set_ID(AR_ActionDef self, UID value) => AR_ActionDef.__f_m_uid(self) = value;

        [Restores(AD, "IgnoreAction")]
        public static bool ActionDefinition_IgnoreAction(AR_ActionDef self, int a_actorId) {
            if (self.Disabled) return true;
            if (!self.IgnoreIfHasParent) return false;
            return Actor.ActorHasParent(a_actorId);
        }

        [Restores(AD, "TryExecute")]
        public static bool ActionDefinition_TryExecute(AR_ActionDef self, int a_actorId, int a_ownerId, ActionArchetype a_archetype,
            CalendarTime a_time, ref ScheduleModule.Component a_scheduleC, ref AR_MapC a_actionMapC) {
            switch (self.Mode) {
                case AR_ActionDef.EMode.Action: {
                    if (self.Action.Archetype != a_archetype) return false;
                    ActionDef.ActionLogic[] logics = self.Action.Logic;
                    for (int i = 0; i < logics.Length; i++) {
                        ActionDef.ActionLogic logic = logics[i];
                        if (!ActionsHelper.IsActionValid(self.GUID, a_actorId, a_ownerId, logic, AR_MapC.__f_m_activeActionMapInfo(ref a_actionMapC).Map)) continue;
                        // PotentialAction.Create (inlined natively: Pool.Get, fields, Init(null)).
                        PotentialAction.Create(self.GUID, a_actorId, a_ownerId, logic, self, null, null, out PotentialAction action);
                        ActorSchedule.Component scheduleC = ActorSchedule.Component.Components.Get(a_actorId);
                        ActorSchedule.GoalMatch match = default;
                        scheduleC.GetValidGoals(a_time, ref match);
                        if (ScheduleSystem.TryExecuteSchedule(a_actorId, action, match, ref a_scheduleC, false, true)) return true;
                        PotentialAction.Pool.Release(action);
                        return false;
                    }
                    return false;
                }
                case AR_ActionDef.EMode.VariableGroup:
                    return false;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // ------------------------------------------------------------------------------------------------------------
        // ActionsHelper
        // ------------------------------------------------------------------------------------------------------------

        [Restores(AH, "IsActionValid")]
        public static bool ActionsHelper_IsActionValid(int a_guid, int a_actorId, int a_ownerId, ActionDef.ActionLogic a_logic, ActionMap a_actionMap) {
            if (!SingletonManager<ActorManager>.Instance.HasActor(a_ownerId, true)) return false;
            if (!a_logic.ContainsMap(a_actionMap)) return false;
            if (!a_logic.CheckConditions(a_actorId, a_ownerId)) return false;
            if (!a_logic.CheckScheduleConditions(a_actorId, a_ownerId)) return false;
            if (!PermissionsDef.CheckPermission(a_actorId, a_logic.Permissions)) return false;
            if (GlobalVars_Logic.CanPathTo(a_actorId, a_ownerId, a_guid, a_logic)) return true;
            // "AddAlerts" marker scope: townies report the unreachable target on both actors.
            ActorManager actorManager = SingletonManager<ActorManager>.Instance;
            if (actorManager.m_actors.TryGetValue(a_actorId, out Actor actor) && Actor.__f_m_actorType(actor).Tags.Contains(EActorTag.Townie)) {
                LocalizedString text = new LocalizedString("Alerts/Event/PathFail");
                text.SetParameter("TARGET", ActorUtils.GetActorName(a_ownerId, false));
                SingletonManager<AlertManager>.Instance.AddAlertEvent(a_actorId, text, (FeelingsDataSource.EFeeling)(-1));
                LocalizedString ownerText = new LocalizedString("Alerts/Event/PathFail_Owner");
                ownerText.SetParameter("TARGET", ActorUtils.GetActorName(a_actorId, false));
                SingletonManager<AlertManager>.Instance.AddAlertEvent(a_ownerId, ownerText, (FeelingsDataSource.EFeeling)(-1));
            }
            return false;
        }

        [Restores(AH, "IsActionValid")]
        public static bool ActionsHelper_IsActionValid(PotentialAction a_action) {
            if (!SingletonManager<ActorManager>.Instance.HasActor(a_action.OwnerId, true)) return false;
            if (PotentialAction.__f_m_mode(a_action) == PotentialAction.EMode.Inline) return true;
            AR_MapC mapC = AR_MapC.Components.Get(a_action.AgentId);
            return ActionsHelper.IsActionValid(a_action.SourceGUID, a_action.AgentId, a_action.OwnerId, PotentialAction.__f_m_logic(a_action), AR_MapC.__f_m_activeActionMapInfo(ref mapC).Map);
        }

        // ------------------------------------------------------------------------------------------------------------
        // Leaves outside the seven areas that gate ActionsHelper.IsActionValid
        // ------------------------------------------------------------------------------------------------------------

        [Restores("Core.Actors.Actor", "IsChildOf")]
        public static bool Actor_IsChildOf(int a_actorId, int a_parentActor) {
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) {
                int parent = Actor.__f_m_parentId(actor);
                if (parent == a_parentActor) return true;
                if (parent > 0) return Actor.IsChildOf(parent, a_parentActor);
            }
            return false;
        }

        [Restores(GVL, "TryGetInteractDistance")]
        public static void GlobalVars_Logic_TryGetInteractDistance(LogicGroup a_group, out float a_distance) {
            a_distance = 0f;
            if (a_group == null) return;
            LogicCollection collection = a_group.m_collection;
            if (collection.Group == null) return;
            List<LogicElementBase> elements = LogicElementGroup.__f_m_elements(collection.Group);
            if (elements == null) return;
            foreach (LogicElementBase element in elements) {
                if (element is LogicElementGroup_Interact interact) {
                    a_distance = LogicElementGroup_Interact.__f_m_fallbackInteractionDistance(interact);
                    return;
                }
            }
        }

        [Restores(GVL, "CanPathTo")]
        public static bool GlobalVars_Logic_CanPathTo(int a_agentId, int a_ownerId, int a_sourceGUID, ActionDef.ActionLogic a_logic) {
            VariableGroupSO logic = a_logic.GetLogic(a_agentId, true);
            if (logic == null) return false;
            if (logic.VariableGroup == null) return false;
            if (logic.VariableGroup.Group == null) return false;
            AR_PosC agentPos = AR_PosC.Components.Get(a_agentId);
            AR_LevelPosition from = AR_PosC.__f_m_levelPosition(ref agentPos);
            GlobalVars_Logic.TryGetInteractDistance(logic.VariableGroup.Group, out float distance);
            LogicElementGroup_Interact.CalculateTargetPosition(a_agentId, a_ownerId, a_sourceGUID, ref distance, out AR_LevelPosition target);
            int minDistance = Mathf.RoundToInt(distance);
            int partial = minDistance;
            if (ActorSchedule.Component.Components.TryGet(a_agentId, out ActorSchedule.Component scheduleC)) partial = scheduleC.PartialPathMaxDistance;
            return SingletonManager<GridManager>.Instance.CanPathTo(ref from, ref target, minDistance, partial + minDistance, out int _);
        }

        // True when a cell inside the square of half-size a_maxDistance around a_to (minus the open square of half-size
        // a_minDistance) is on the same path island as a_from, or on an island a neighbour of a_from's node belongs to
        // when that node sits inside a fully enclosing collider. a_cellIndex = that cell (in a_to's grid).
        [Restores("Core.Grids.GridManager", "CanPathTo")]
        public static bool GridManager_CanPathTo(GridManager self, ref AR_LevelPosition a_from, ref AR_LevelPosition a_to, int a_minDistance,
            int a_maxDistance, out int a_cellIndex) {
            a_cellIndex = -1;
            GridManager.Grid fromGrid = self.m_indexToGrid[a_from.Level.LevelIndex];
            if (fromGrid == null) return false;
            GridManager.Grid toGrid = self.m_indexToGrid[a_to.Level.LevelIndex];
            if (toGrid == null) return false;
            if (!CellIndexOf(fromGrid, a_from.WorldPosition, out int fromIndex)) return false;
            if (!CellIndexOf(toGrid, a_to.WorldPosition, out int toIndex)) return false;
            if (fromIndex == toIndex && fromGrid == toGrid && a_minDistance == 0) {
                a_cellIndex = toIndex;
                return true;
            }
            PathNode fromNode = PathGrid.__f_m_nodes(fromGrid.PathGrid)[fromIndex];
            int fromIsland = fromNode.PathIslandId;
            Vector3 toWorld = a_to.WorldPosition;
            int tx = Mathf.FloorToInt(toWorld.x);
            int tz = Mathf.FloorToInt(toWorld.z);
            int minX = Math.Max(0, tx - a_maxDistance);
            int maxX = Math.Min(toGrid.Width - 1, tx + a_maxDistance);
            int minZ = Math.Max(0, tz - a_maxDistance);
            int maxZ = Math.Min(toGrid.Height - 1, tz + a_maxDistance);
            int innerMinX = 0, innerMaxX = 0, innerMinZ = 0, innerMaxZ = 0;
            if (a_minDistance > 0) {
                innerMinX = Math.Max(0, tx - a_minDistance);
                innerMaxX = Math.Min(toGrid.Width - 1, tx + a_minDistance);
                innerMinZ = Math.Max(0, tz - a_minDistance);
                innerMaxZ = Math.Min(toGrid.Height - 1, tz + a_minDistance);
            }
            for (int z = minZ; z <= maxZ; z++) {
                for (int x = minX; x <= maxX; x++) {
                    if (a_minDistance > 0 && x > innerMinX && x < innerMaxX && z > innerMinZ && z < innerMaxZ) continue;
                    int index = z * toGrid.Width + x;
                    int island = PathGrid.__f_m_nodes(toGrid.PathGrid)[index].PathIslandId;
                    if (fromIsland == island) {
                        a_cellIndex = index;
                        return true;
                    }
                    if (!fromNode.HasFullyEnclosedCollider) continue;
                    foreach (PathNodeNeighbour neighbour in PathNode.__f_m_neighbours(fromNode)) {
                        if (neighbour.PathNode.PathIslandId == island) {
                            a_cellIndex = index;
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        [Restores("Core.Grids.GridManager", "CanPathTo")]
        public static bool GridManager_CanPathTo(GridManager self, int a_agentId, ref AR_LevelPosition a_from, ref AR_LevelPosition a_to) {
            int partial = RoutingSystem.GetPartialPathMaxDistance(a_agentId);
            return self.CanPathTo(ref a_from, ref a_to, 0, partial, out int _);
        }

        // GridHelper.GetIndex(grid, world) + bounds test, inlined natively in GridManager.CanPathTo.
        static bool CellIndexOf(GridManager.Grid a_grid, Vector3 a_world, out int a_index) {
            a_index = -1;
            if (a_world.x < 0f || a_world.x >= a_grid.Width || a_world.z < 0f || a_world.z >= a_grid.Height) return false;
            int index = a_grid.Width * (int)a_world.z + (int)a_world.x;
            if (index < 0 || index >= a_grid.TotalCells) return false;
            a_index = index;
            return true;
        }

        // ------------------------------------------------------------------------------------------------------------
        // LogicElementGroup_Interact statics used by GlobalVars_Logic.CanPathTo
        // ------------------------------------------------------------------------------------------------------------

        [Restores(LEGI, "CalculateTargetPosition")]
        public static bool Interact_CalculateTargetPosition(int a_agentId, int a_ownerId, int a_sourceGUID, ref float a_fallbackInteractionDistance,
            out AR_LevelPosition a_targetPosition) {
            a_targetPosition = default;
            if (!LogicElementGroup_Interact.CalculateTargetPosition_Init(a_agentId, a_ownerId, ref a_fallbackInteractionDistance, out Vector3 heading,
                    out Vector3 centre, out Vector3 lookAt)) return false;
            if (!LogicElementGroup_Interact.AdjustByReservablePosition(a_agentId, a_ownerId, a_sourceGUID, ref a_fallbackInteractionDistance,
                    ref heading, ref centre, ref lookAt)) return false;
            AR_PosC ownerPos = AR_PosC.Components.Get(a_ownerId);
            a_targetPosition = new AR_LevelPosition(centre, AR_PosC.__f_m_levelPosition(ref ownerPos).Level);
            return true;
        }

        [Restores(LEGI, "CalculateTargetPosition_Init")]
        public static bool Interact_CalculateTargetPosition_Init(int a_agentId, int a_ownerId, ref float a_fallbackInteractionDistance,
            out Vector3 a_heading, out Vector3 a_centrePosition, out Vector3 a_lookAt) {
            a_heading = Vector3.zero;
            a_centrePosition = Vector3.zero;
            a_lookAt = Vector3.zero;
            if (VehicleSystem.Instance.IsVehicleMovingInBuildMode(a_agentId)) return false;
            AR_PosC agentPos = AR_PosC.Components.Get(a_agentId);
            AR_PosC ownerPos = AR_PosC.Components.Get(a_ownerId);
            a_centrePosition = AR_PosC.__f_m_levelPosition(ref ownerPos).WorldPosition;
            ActorType ownerType = SingletonManager<ActorManager>.Instance.GetActorType(a_ownerId);
            ActorType agentType = SingletonManager<ActorManager>.Instance.GetActorType(a_agentId);
            if (!(ownerType is VehicleActorType)) {
                Vector2 pivot = ownerType.Pivot;
                a_centrePosition = new Vector3(a_centrePosition.x + pivot.x, a_centrePosition.y + 0f, a_centrePosition.z + pivot.y);
            }
            if ((ownerType is AgentActorType || ownerType is PlayerActorType) && (agentType is AgentActorType || agentType is PlayerActorType)) {
                AR_RotC ownerRot = AR_RotC.Components.Get(a_ownerId);
                a_heading = -ownerRot.Heading;
            } else {
                Vector3 delta = a_centrePosition - AR_PosC.__f_m_levelPosition(ref agentPos).WorldPosition;
                float magnitude = delta.magnitude;
                a_heading = magnitude > 1E-05f ? delta / magnitude : Vector3.zero;
            }
            if (AR_ActionC.Components.TryGet(a_ownerId, out AR_ActionC actionC))
                a_fallbackInteractionDistance = actionC.Source.FallbackMinInteractionDistanceOverride.GetOrElse(a_fallbackInteractionDistance);
            a_lookAt = a_centrePosition;
            return true;
        }

        [Restores(LEGI, "AdjustByReservablePosition")]
        public static bool Interact_AdjustByReservablePosition(int a_agentId, int a_ownerId, int a_sourceGUID, ref float a_fallbackMinInteractionDistance,
            ref Vector3 a_heading, ref Vector3 a_centrePosition, ref Vector3 a_lookAt) {
            ActorType ownerType = SingletonManager<ActorManager>.Instance.GetActorType(a_ownerId);
            AR_PosC ownerPos = AR_PosC.Components.Get(a_ownerId);
            if (LogicElementGroup_Interact.HasReservablePosition(a_ownerId, a_sourceGUID)) {
                Vector3 ownerWorld = AR_PosC.__f_m_levelPosition(ref ownerPos).WorldPosition;
                AR_ActionC actionC = AR_ActionC.Components.Get(a_ownerId);
                if (!actionC.GetProspectivePosition(a_sourceGUID, a_agentId, ownerWorld, out Vector3 centre, out Vector3 heading,
                        out a_fallbackMinInteractionDistance)) {
                    a_fallbackMinInteractionDistance = 0f;
                    return false;
                }
                a_centrePosition = centre;
                a_heading = heading;
                a_lookAt = a_centrePosition + a_heading;
                return true;
            }
            if (ownerType is ActionStageActorType && ActionStageActorType.Component.Components.TryGet(a_ownerId, out ActionStageActorType.Component stageC)) {
                AR_PosC stagePos = AR_PosC.Components.Get(stageC.Owner);
                AR_RotC stageRot = AR_RotC.Components.Get(stageC.Owner);
                ActionStagePosition positions = stageC.Source.StagePositions;
                int count = stageC.Performers.Count;
                Vector3 world = AR_PosC.__f_m_levelPosition(ref stagePos).WorldPosition;
                Vector3 stageHeading = stageRot.Heading;
                // ActionStagePosition.GetPosition3 (inlined natively): x/z in, x/z out, y = 0.
                positions.GetPosition(count, count, new Vector2(world.x, world.z), new Vector2(stageHeading.x, stageHeading.z),
                    out Vector2 position, out Vector2 heading);
                a_centrePosition = new Vector3(position.x, 0f, position.y);
                a_heading = new Vector3(heading.x, 0f, heading.y);
                a_lookAt = a_centrePosition + a_heading;
                a_fallbackMinInteractionDistance = 0f;
                return true;
            }
            CustomFallbackPositionModule fallback = ownerType.GetModule<CustomFallbackPositionModule>();
            if (fallback == null) return true;
            // CustomFallbackPositionModule.AdjustByReservablePosition (inlined natively).
            fallback.Position.GetBestInteractPosition(AR_PosC.__f_m_levelPosition(ref ownerPos).WorldPosition, a_agentId, a_ownerId, out a_centrePosition, out a_heading,
                out a_fallbackMinInteractionDistance);
            a_lookAt = a_centrePosition + a_heading;
            return true;
        }

        [Restores(LEGI, "HasReservablePosition")]
        public static bool Interact_HasReservablePosition(int a_ownerId, int a_soruceGUID) {
            if (!AR_ActionC.Components.TryGet(a_ownerId, out AR_ActionC actionC)) return false;
            return LogicElementGroup_Interact.HasReservablePosition(a_soruceGUID, ref actionC);
        }

        [Restores(LEGI, "HasReservablePosition")]
        public static bool Interact_HasReservablePosition(int a_sourceGUID, ref AR_ActionC a_actionC) =>
            HasReservablePositionCore(a_sourceGUID, ref a_actionC);

        [Restores(APH, "HasReservablePosition")]
        public static bool ActionPositionHelper_HasReservablePosition(int a_sourceGUID, ref AR_ActionC a_actionC) =>
            HasReservablePositionCore(a_sourceGUID, ref a_actionC);

        static bool HasReservablePositionCore(int a_sourceGUID, ref AR_ActionC a_actionC) {
            if (a_sourceGUID == 0 || a_sourceGUID == -1) return false;
            if (!a_actionC.Source.TryGetActionWithGUID(a_sourceGUID, out AR_ActionDef def)) return false;
            ActionPositionRef[] positions = def.PositionInfo.Positions;
            return positions != null && positions.Length > 0;
        }

        // ------------------------------------------------------------------------------------------------------------
        // ActionsModule
        // ------------------------------------------------------------------------------------------------------------

        [Restores(AM, "TryGetActionWithGUID")]
        public static bool ActionsModule_TryGetActionWithGUID(ActionsModule self, int a_guid, out AR_ActionDef a_def) {
            AR_ActionDef[] actions = ActionsModule.__f_m_actions(self);
            for (int i = 0; i < actions.Length; i++) {
                AR_ActionDef action = actions[i];
                if (action.GUID == a_guid) {
                    a_def = action;
                    return true;
                }
            }
            a_def = null;
            return false;
        }

        [Restores(AM, "TryGetQueueWithGUID")]
        public static bool ActionsModule_TryGetQueueWithGUID(ActionsModule self, UID a_guid, out ActionQueue a_queue) {
            ActionQueue[] queues = self.Queues;
            for (int i = 0; i < queues.Length; i++) {
                ActionQueue queue = queues[i];
                if (queue.UID == a_guid) {
                    a_queue = queue;
                    return true;
                }
            }
            throw new Exception(string.Format("No queue with guid {0} found on Actions Module", a_guid));
        }

        [Restores(AM, "TryGetPositionWithGUID")]
        public static bool ActionsModule_TryGetPositionWithGUID(ActionsModule self, UID a_guid, out IActionPosition a_position) {
            ActionPosition[] positions = self.Positions;
            for (int i = 0; i < positions.Length; i++) {
                ActionPosition position = positions[i];
                if (ActionPosition.__f_m_uid(position) == a_guid) {
                    a_position = position;
                    return true;
                }
            }
            ActionQueue[] queues = self.Queues;
            for (int i = 0; i < queues.Length; i++) {
                ActionQueue.QueuePosition[] queuePositions = queues[i].Positions;
                for (int j = 0; j < queuePositions.Length; j++) {
                    ActionQueue.QueuePosition position = queuePositions[j];
                    if (ActionQueue.QueuePosition.__f_m_uid(position) == a_guid) {
                        a_position = position;
                        return true;
                    }
                }
            }
            throw new Exception(string.Format("No position with guid {0} found on Actions Module", a_guid));
        }

        // ActionDefinition.ActorPermissions: 0 = anyone, otherwise one of the set relations must hold.
        static bool ActorPermissionsAllow(AR_ActionDef a_action, int a_ownerId, int a_agentId) {
            AR_ActionDef.EActionPermissions permissions = a_action.ActorPermissions;
            if (permissions == 0) return true;
            if ((permissions & AR_ActionDef.EActionPermissions.Self) != 0 && a_agentId == a_ownerId) return true;
            if ((permissions & AR_ActionDef.EActionPermissions.Parent) != 0 && Actor.IsChildOf(a_ownerId, a_agentId)) return true;
            if ((permissions & AR_ActionDef.EActionPermissions.Child) != 0 && Actor.IsChildOf(a_agentId, a_ownerId)) return true;
            return false;
        }

        [Restores(AM, "HasPermissionsForActionDefinition")]
        public static bool ActionsModule_HasPermissionsForActionDefinition(AR_ActionDef a_action, int a_ownerId, int a_agentId) {
            if (!ActorPermissionsAllow(a_action, a_ownerId, a_agentId)) return false;
            return PermissionsDef.CheckPermission(a_agentId, a_action.Permissions);
        }

        [Restores(AM, "TryGetMappingAction")]
        public static bool ActionsModule_TryGetMappingAction(AR_ActionDef a_action, int a_ownerId, int a_agentId, ActionMap a_map,
            ref PotentialAction.Collection a_logic) {
            if (!DisabledActors.CanProcessActions(a_ownerId, false)) return false;
            if (a_action.Disabled) return false;
            if (a_action.IgnoreIfHasParent && Actor.ActorHasParent(a_ownerId)) return false;
            if (!ActorPermissionsAllow(a_action, a_ownerId, a_agentId)) return false;
            if (!PermissionsDef.CheckPermission(a_agentId, a_action.Permissions)) return false;
            bool isNpc = a_agentId < 1 || a_agentId > 4; // not one of the four player actor ids
            if (isNpc && a_action.ScheduleCondition != null) {
                if (!a_action.ScheduleCondition.Condition.Group.Evaluate(a_agentId, a_ownerId)) return false;
            }
            bool result = false;
            switch (a_action.Mode) {
                case AR_ActionDef.EMode.Action: {
                    ActionDef.ActionLogic[] logics = a_action.Action.Logic;
                    for (int i = 0; i < logics.Length; i++) {
                        ActionDef.ActionLogic logic = logics[i];
                        if (!logic.ContainsMap(a_map)) continue;
                        if (!PermissionsDef.CheckPermission(a_agentId, logic.Permissions)) continue;
                        if (isNpc && !logic.CheckScheduleConditions(a_agentId, a_ownerId)) continue;
                        if (!logic.CheckConditions(a_agentId, a_ownerId)) continue;
                        LogicGroup.VariableGroup group = logic.GetLogic(a_agentId, true).VariableGroup;
                        if (LogicSystem.TrySetupLogic(a_action.GUID, a_ownerId, a_agentId, group, out LogicComponent logicC)) {
                            if (LogicSystem.CanExecute(logicC)) {
                                logicC.Blackboard?.ReturnToPool();
                                PotentialAction.Create(a_action.GUID, a_agentId, a_ownerId, logic, a_action, null, null, out PotentialAction action);
                                AddToCollection(a_logic, action);
                                result = true;
                                continue;
                            }
                        }
                        logicC.Blackboard?.ReturnToPool();
                    }
                    return result;
                }
                case AR_ActionDef.EMode.VariableGroup: {
                    if (isNpc) return result;
                    PotentialAction.CreateInline(a_action.GUID, a_agentId, a_ownerId, a_action, null, out PotentialAction action);
                    AddToCollection(a_logic, action);
                    return true;
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // PotentialAction.Collection.Add, inlined natively: null actions are skipped, the action counts its collections.
        static void AddToCollection(PotentialAction.Collection a_collection, PotentialAction a_action) {
            if (a_action == null) return;
            PotentialAction.Collection.__f_m_list(a_collection).Add(a_action);
            PotentialAction.__f_m_collectionCount(a_action)++;
        }

        // ------------------------------------------------------------------------------------------------------------
        // ActivePosition: one ActionPosition's reservations. m_potentialActorIds[actor] = source GUIDs the actor has
        // reserved it for ("Pending"); m_activeActorId / m_activeSourceGUID = the actor that actually stands on it.
        // ------------------------------------------------------------------------------------------------------------
        const string AP = "Core.Actors.Actions.Positions.ActivePosition";

        static ref int ApActor(ref ActivePosition a_p) => ref ActivePosition.__f_m_activeActorId(ref a_p);
        static ref int ApSource(ref ActivePosition a_p) => ref ActivePosition.__f_m_activeSourceGUID(ref a_p);
        static ref Dictionary<int, List<int>> ApPotential(ref ActivePosition a_p) => ref ActivePosition.__f_m_potentialActorIds(ref a_p);

        [Restores(AP, ".ctor")]
        public static void ActivePosition_Ctor(ref ActivePosition self, UID a_targetId) {
            self.ID = a_targetId;
            ApActor(ref self) = -1;
            ApSource(ref self) = 0;
            ApPotential(ref self) = new Dictionary<int, List<int>>();
        }

        [Restores(AP, "get_HasActiveActor")]
        public static bool ActivePosition_get_HasActiveActor(ref ActivePosition self) => ApActor(ref self) > 0;

        [Restores(AP, "get_NumPotentialActors")]
        public static int ActivePosition_get_NumPotentialActors(ref ActivePosition self) => ApPotential(ref self).Count;

        [Restores(AP, "get_State")]
        public static ActivePosition.EState ActivePosition_get_State(ref ActivePosition self) {
            if (ApActor(ref self) > 0) return ActivePosition.EState.Active;
            return ApPotential(ref self).Count > 0 ? ActivePosition.EState.Pending : ActivePosition.EState.Empty;
        }

        [Restores(AP, "get_PotentialActors")]
        public static IEnumerable<int> ActivePosition_get_PotentialActors(ref ActivePosition self) => ApPotential(ref self).Keys;

        [Restores(AP, "get_PotentialActorIds")]
        public static Dictionary<int, List<int>> ActivePosition_get_PotentialActorIds(ref ActivePosition self) => ApPotential(ref self);

        [Restores(AP, "CreatePotential")]
        public static ActivePosition ActivePosition_CreatePotential(UID a_uid, int a_actorId, int a_sourceGUID) {
            ActivePosition position = default;
            ActivePosition_Ctor(ref position, a_uid);
            ActivePosition_AddPotential(ref position, a_actorId, a_sourceGUID);
            return position;
        }

        [Restores(AP, "CreateActive")]
        public static ActivePosition ActivePosition_CreateActive(UID a_uid, int a_actorId, int a_sourceGUID) {
            ActivePosition position = default;
            ActivePosition_Ctor(ref position, a_uid);
            ApActor(ref position) = a_actorId;
            ApSource(ref position) = a_sourceGUID;
            return position;
        }

        [Restores(AP, "AddPotential")]
        public static void ActivePosition_AddPotential(ref ActivePosition self, int a_actorId, int a_sourceGUID) {
            Dictionary<int, List<int>> potential = ApPotential(ref self);
            if (!potential.TryGetValue(a_actorId, out List<int> sources)) {
                sources = new List<int>();
                sources.Add(a_sourceGUID);
                potential.Add(a_actorId, sources);
                return;
            }
            sources.Add(a_sourceGUID);
        }

        [Restores(AP, "SetActive")]
        public static void ActivePosition_SetActive(ref ActivePosition self, int a_actorId, int a_sourceGUID) {
            ApActor(ref self) = a_actorId;
            ApSource(ref self) = a_sourceGUID;
        }

        // Native indexes m_potentialActorIds[a_actorId] without a ContainsKey test (KeyNotFoundException if absent).
        [Restores(AP, "ClearPosition")]
        public static void ActivePosition_ClearPosition(ref ActivePosition self, int a_actorId, int a_sourceGUID) {
            if (ApActor(ref self) == a_actorId && ApSource(ref self) == a_sourceGUID) {
                ApActor(ref self) = -1;
                ApSource(ref self) = 0;
            }
            Dictionary<int, List<int>> potential = ApPotential(ref self);
            potential[a_actorId].Remove(a_sourceGUID);
            if (potential[a_actorId].Count == 0) potential.Remove(a_actorId);
        }

        [Restores(AP, "ClearAllPositions")]
        public static void ActivePosition_ClearAllPositions(ref ActivePosition self, int a_actorId) {
            if (ApActor(ref self) != a_actorId) {
                ApPotential(ref self).Remove(a_actorId);
                return;
            }
            ActivePosition_ClearPosition(ref self, a_actorId, ApSource(ref self));
        }

        [Restores(AP, "TryGetActiveAction")]
        public static bool ActivePosition_TryGetActiveAction(ref ActivePosition self, ActionsModule a_source, out AR_ActionDef a_action) =>
            a_source.TryGetActionWithGUID(ApSource(ref self), out a_action);

        [Restores(AP, "HasPotential")]
        public static bool ActivePosition_HasPotential(ref ActivePosition self, int a_sourceGUID, int a_actorId) {
            if (!ApPotential(ref self).TryGetValue(a_actorId, out List<int> sources)) return false;
            return sources.Contains(a_sourceGUID);
        }

        [Restores(AP, "IsActive")]
        public static bool ActivePosition_IsActive(ref ActivePosition self, int a_sourceGUID, int a_actorId) =>
            ApActor(ref self) == a_actorId && ApSource(ref self) == a_sourceGUID;

        [Restores(AP, "IsActiveActor")]
        public static bool ActivePosition_IsActiveActor(ref ActivePosition self, int a_actorId) => ApActor(ref self) == a_actorId;

        [Restores(AP, "IsActiveOrPotential")]
        public static bool ActivePosition_IsActiveOrPotential(ref ActivePosition self, int a_actor) {
            if (ApActor(ref self) == a_actor) return true;
            foreach (KeyValuePair<int, List<int>> pair in ApPotential(ref self)) {
                if (pair.Key == a_actor && pair.Value != null && pair.Value.Count > 0) return true;
            }
            return false;
        }

        // ActivePosition.State != Empty (inlined natively wherever a position is written back or dropped).
        static bool ApInUse(ref ActivePosition a_p) => ApActor(ref a_p) > 0 || ApPotential(ref a_p).Count > 0;

        // ------------------------------------------------------------------------------------------------------------
        // ActionPositionMap: UID of an ActionPosition / QueuePosition -> ActivePosition. A struct holding one
        // dictionary: copies share the dictionary, but a copy whose dictionary is still null gets its own on first use.
        // ------------------------------------------------------------------------------------------------------------
        const string APM = "Core.Actors.Actions.Positions.ActionPositionMap";

        [Restores(APM, "Create")]
        public static ActionPositionMap APM_Create() {
            ActionPositionMap map = default;
            map.ActivePositions = new Dictionary<UID, ActivePosition>();
            return map;
        }

        [Restores(APM, "GetOrCreatePosition")]
        public static bool APM_GetOrCreatePosition<T>(ref ActionPositionMap self, int a_ownerId, ActionsModule a_source, AR_ActionDef a_action,
            int a_actorId, T a_freePositionSource, out IActionPosition a_position) where T : ActionPositionMap.IFreePositionSource {
            if (APM_TryGetPosition(ref self, a_source, a_action.GUID, a_actorId, out a_position)) return true;
            if (!a_freePositionSource.GetFreePosition(a_ownerId, a_actorId, a_source, a_action, self, out UID id)) return false;
            APM_CreateActivePosition(ref self, a_source, id, a_actorId, a_action.GUID, out a_position);
            return true;
        }

        [Restores(APM, "CreateActivePosition")]
        public static void APM_CreateActivePosition(ref ActionPositionMap self, ActionsModule a_source, UID a_positionID, int a_actorId,
            int a_actionGUID, out IActionPosition a_position) {
            a_source.TryGetPositionWithGUID(a_positionID, out a_position);
            if (self.ActivePositions == null) self.ActivePositions = new Dictionary<UID, ActivePosition>();
            if (!self.ActivePositions.TryGetValue(a_positionID, out ActivePosition active)) {
                active = default;
                ActivePosition_Ctor(ref active, a_positionID);
                ActivePosition_AddPotential(ref active, a_actorId, a_actionGUID);
                self.ActivePositions[a_positionID] = active;
                return;
            }
            active = self.ActivePositions[a_positionID];
            ActivePosition_AddPotential(ref active, a_actorId, a_actionGUID);
            self.ActivePositions[a_positionID] = active;
        }

        [Restores(APM, "RefreshAvailablePositions")]
        public static void APM_RefreshAvailablePositions<T>(ref ActionPositionMap self, ActionsModule a_source, T[] a_positions,
            ref List<UID> a_availablePositions, ref List<UID> a_freePositions) where T : IActionPosition {
            a_availablePositions.Clear();
            a_freePositions.Clear();
            if (a_positions != null) {
                for (int i = 0; i < a_positions.Length; i++) {
                    if (!APM_CheckPositionAvailable(a_source, a_positions[i].UID, self.ActivePositions, ref a_availablePositions)) break;
                }
            }
            foreach (UID id in a_availablePositions) {
                if (self.ActivePositions != null && self.ActivePositions.TryGetValue(id, out ActivePosition active) && ApInUse(ref active)) continue;
                a_freePositions.Add(id);
            }
        }

        // false = an active actor's action consumes the whole module (ERule.ConsumeAll): nothing is available.
        [Restores(APM, "CheckPositionAvailable")]
        public static bool APM_CheckPositionAvailable(ActionsModule a_source, UID a_positionId, Dictionary<UID, ActivePosition> a_activePositions,
            ref List<UID> a_availablePositions) {
            if (!a_source.TryGetPositionWithGUID(a_positionId, out IActionPosition _)) return true;
            if (a_activePositions != null && a_activePositions.TryGetValue(a_positionId, out ActivePosition active) && ApActor(ref active) > 0
                && a_source.TryGetActionWithGUID(ApSource(ref active), out AR_ActionDef def)) {
                switch (def.PositionInfo.Rule) {
                    case AR_PosInfo.ERule.ConsumeSelf:
                        return true;
                    case AR_PosInfo.ERule.ConsumeAll:
                        a_availablePositions.Clear();
                        return false;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            a_availablePositions.Add(a_positionId);
            return true;
        }

        [Restores(APM, "TryGetPosition")]
        public static bool APM_TryGetPosition(ref ActionPositionMap self, ActionsModule a_source, int a_actionGUID, int a_actorID,
            out IActionPosition a_position) {
            if (!APM_TryGetActivePosition(ref self, a_actionGUID, a_actorID, out ActivePosition active)) {
                a_position = null;
                return false;
            }
            return a_source.TryGetPositionWithGUID(active.ID, out a_position);
        }

        [Restores(APM, "TryGetActivePosition")]
        public static bool APM_TryGetActivePosition(ref ActionPositionMap self, int a_actionGUID, int a_actorId, out ActivePosition a_position) {
            if (self.ActivePositions != null) {
                foreach (KeyValuePair<UID, ActivePosition> pair in self.ActivePositions) {
                    ActivePosition active = pair.Value;
                    if (!ActivePosition_HasPotential(ref active, a_actionGUID, a_actorId)) continue;
                    a_position = active;
                    return true;
                }
            }
            a_position = default;
            return false;
        }

        [Restores(APM, "TryGetActivePosition")]
        public static bool APM_TryGetActivePosition(ref ActionPositionMap self, int a_actorId, out ActivePosition a_position) {
            if (self.ActivePositions != null) {
                foreach (KeyValuePair<UID, ActivePosition> pair in self.ActivePositions) {
                    ActivePosition active = pair.Value;
                    if (ApActor(ref active) != a_actorId) continue;
                    a_position = active;
                    return true;
                }
            }
            a_position = default;
            return false;
        }

        [Restores(APM, "TryGetActivePosition")]
        public static bool APM_TryGetActivePosition(ref ActionPositionMap self, UID a_id, out ActivePosition a_position) {
            if (self.ActivePositions != null) return self.ActivePositions.TryGetValue(a_id, out a_position);
            a_position = default;
            return false;
        }

        [Restores(APM, "ClearPosition")]
        public static void APM_ClearPosition(ref ActionPositionMap self, int a_actionGUID, int a_actorId) {
            if (!APM_TryGetActivePosition(ref self, a_actionGUID, a_actorId, out ActivePosition active)) return;
            ActivePosition_ClearPosition(ref active, a_actorId, a_actionGUID);
            if (ApInUse(ref active)) self.ActivePositions[active.ID] = active;
            else self.ActivePositions.Remove(active.ID);
        }

        [Restores(APM, "ClearAllPositions")]
        public static void APM_ClearAllPositions<T>(ref ActionPositionMap self, T[] a_positions, int a_actorId) where T : IActionPosition {
            if (self.ActivePositions == null) return;
            for (int i = 0; i < a_positions.Length; i++) {
                T position = a_positions[i];
                if (!self.ActivePositions.TryGetValue(position.UID, out ActivePosition active)) continue;
                ActivePosition_ClearAllPositions(ref active, a_actorId);
                if (ApInUse(ref active)) self.ActivePositions[position.UID] = active;
                else self.ActivePositions.Remove(position.UID);
            }
        }

        [Restores(APM, "IsActivelyUsedBy")]
        public static bool APM_IsActivelyUsedBy(ref ActionPositionMap self, int a_actorId, UID a_position) {
            if (self.ActivePositions == null) return false;
            foreach (KeyValuePair<UID, ActivePosition> pair in self.ActivePositions) {
                ActivePosition active = pair.Value;
                if (active.ID == a_position && ApActor(ref active) == a_actorId) return true;
            }
            return false;
        }

        [Restores(APM, "IsActivelyUsedBy")]
        public static bool APM_IsActivelyUsedBy(ref ActionPositionMap self, int a_actorId) {
            if (self.ActivePositions == null) return false;
            foreach (KeyValuePair<UID, ActivePosition> pair in self.ActivePositions) {
                ActivePosition active = pair.Value;
                if (ApActor(ref active) == a_actorId) return true;
            }
            return false;
        }

        [Restores(APM, "IsPositionFree")]
        public static bool APM_IsPositionFree(ref ActionPositionMap self, UID a_position) =>
            APM_IsPositionNotState(ref self, a_position, ActivePosition.EState.Active);

        // Both state tests answer true for a position that has no ActivePosition entry (native behaviour).
        [Restores(APM, "IsPositionState")]
        public static bool APM_IsPositionState(ref ActionPositionMap self, UID a_position, ActivePosition.EState a_state) {
            if (self.ActivePositions == null || !self.ActivePositions.TryGetValue(a_position, out ActivePosition active)) return true;
            return ActivePosition_get_State(ref active) == a_state;
        }

        [Restores(APM, "IsPositionNotState")]
        public static bool APM_IsPositionNotState(ref ActionPositionMap self, UID a_position, ActivePosition.EState a_state) {
            if (self.ActivePositions == null || !self.ActivePositions.TryGetValue(a_position, out ActivePosition active)) return true;
            return ActivePosition_get_State(ref active) != a_state;
        }

        [Restores(APM, "MarkPositionActive")]
        public static bool APM_MarkPositionActive(ref ActionPositionMap self, int a_actionGUID, int a_actorId) {
            if (!APM_TryGetActivePosition(ref self, a_actionGUID, a_actorId, out ActivePosition active)) return false;
            ActivePosition_SetActive(ref active, a_actorId, a_actionGUID);
            self.ActivePositions[active.ID] = active;
            return true;
        }

        [Restores(APM, "TryResolveActivePosition")]
        public static bool APM_TryResolveActivePosition(ref ActionPositionMap self, ActionsModule a_source, int a_actionGUID, int a_actorId,
            out IActionPosition a_position) {
            if (APM_TryGetActivePosition(ref self, a_actionGUID, a_actorId, out ActivePosition active)
                && a_source.TryGetPositionWithGUID(active.ID, out a_position)) return true;
            a_position = null;
            return false;
        }

        [Restores(APM, "Contains")]
        public static bool APM_Contains(ref ActionPositionMap self, IActionPosition a_actionPosition) {
            if (self.ActivePositions == null) return false;
            return self.ActivePositions.TryGetValue(a_actionPosition.UID, out ActivePosition _);
        }

        [Restores(APM, "IsActorActiveOrPending")]
        public static bool APM_IsActorActiveOrPending(ref ActionPositionMap self, int a_actor) {
            if (self.ActivePositions == null) return false;
            foreach (ActivePosition value in self.ActivePositions.Values) {
                ActivePosition active = value;
                if (ActivePosition_IsActiveOrPotential(ref active, a_actor)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------------------------------------------------
        // ActionPositionRef / ActionQueueRef / ActionPositionInfo / position UIDs
        // ------------------------------------------------------------------------------------------------------------
        const string APR = "Core.Actors.Actions.Positions.ActionPositionRef";
        const string AQR = "Core.Actors.Actions.Positions.Queue.ActionQueueRef";
        const string APOS = "Core.Actors.Actions.Positions.ActionPosition";
        const string AQ = "Core.Actors.Actions.Positions.Queue.ActionQueue";
        const string AQP = "Core.Actors.Actions.Positions.Queue.ActionQueue/QueuePosition";

        [Restores(APOS, "get_UID")]
        public static UID ActionPosition_get_UID(ActionPosition self) => ActionPosition.__f_m_uid(self);

        [Restores(APOS, "SetUID")]
        public static void ActionPosition_SetUID(ActionPosition self, UID a_uid) => ActionPosition.__f_m_uid(self) = a_uid;

        [Restores(AQP, "get_UID")]
        public static UID QueuePosition_get_UID(ActionQueue.QueuePosition self) => ActionQueue.QueuePosition.__f_m_uid(self);

        [Restores(AQP, "SetUID")]
        public static void QueuePosition_SetUID(ActionQueue.QueuePosition self, UID a_value) => ActionQueue.QueuePosition.__f_m_uid(self) = a_value;

        [Restores(APR, ".ctor")]
        public static void ActionPositionRef_Ctor(ref ActionPositionRef self, UID a_uid) => ActionPositionRef.__f_m_uid(ref self) = a_uid;

        [Restores(APR, ".ctor")]
        public static void ActionPositionRef_Ctor(ref ActionPositionRef self, ActionPositionRef a_ref) =>
            ActionPositionRef.__f_m_uid(ref self) = ActionPositionRef.__f_m_uid(ref a_ref);

        [Restores(APR, "Is")]
        public static bool ActionPositionRef_Is(ref ActionPositionRef self, ActionPosition a_position) =>
            ActionPositionRef.__f_m_uid(ref self) == ActionPosition.__f_m_uid(a_position);

        [Restores(APR, "TryResolve")]
        public static bool ActionPositionRef_TryResolve(ref ActionPositionRef self, ActionsModule a_module, out ActionPosition a_position) {
            ActionPosition[] positions = a_module.Positions;
            for (int i = 0; i < positions.Length; i++) {
                ActionPosition position = positions[i];
                if (ActionPosition.__f_m_uid(position) == ActionPositionRef.__f_m_uid(ref self)) {
                    a_position = position;
                    return true;
                }
            }
            Log.Error(string.Format("Unable to resolve position {0} on {1}", ActionPositionRef.__f_m_uid(ref self), a_module), null, null);
            a_position = null;
            return false;
        }

        [Restores(AQR, ".ctor")]
        public static void ActionQueueRef_Ctor(ref ActionQueueRef self, UID a_uid) => ActionQueueRef.__f_m_uid(ref self) = a_uid;

        [Restores(AQR, "TryResolve")]
        public static bool ActionQueueRef_TryResolve(ref ActionQueueRef self, ActionsModule a_module, out ActionQueue a_queue) {
            ActionQueue[] queues = a_module.Queues;
            for (int i = 0; i < queues.Length; i++) {
                ActionQueue queue = queues[i];
                if (queue.UID == ActionQueueRef.__f_m_uid(ref self)) {
                    a_queue = queue;
                    return true;
                }
            }
            Log.Error(string.Format("Unable to resolve queue {0} on {1}", ActionQueueRef.__f_m_uid(ref self), a_module.ModuleActorType), null, null);
            a_queue = default;
            return false;
        }

        [Restores("Core.Actors.Modules.ActionsModule/ActionPositionInfo", "get_HasQueue")]
        public static bool ActionPositionInfo_get_HasQueue(ref AR_PosInfo self) {
            if (!ActionQueueRef.__f_m_uid(ref self.OptionalQueue).IsValid()) return false;
            return self.Positions != null && self.Positions.Length > 0;
        }

        // ------------------------------------------------------------------------------------------------------------
        // ActionQueue (the queue definition on the module) / ActiveQueue (its runtime reservations)
        // ------------------------------------------------------------------------------------------------------------
        [Restores(AQ, ".cctor")]
        public static void ActionQueue_Cctor() {
            ActionQueue.__f_s_availablePositions() = new List<UID>();
            ActionQueue.__f_s_freePositions() = new List<UID>();
            ActionQueue.__f_s_poolPositions() = new List<UID>();
        }

        [Restores(AQ, "GetFirstPosition")]
        public static UID ActionQueue_GetFirstPosition(ref ActionQueue self) => ActionQueue.QueuePosition.__f_m_uid(self.Positions[0]);

        // Index into a_positions of the first queue slot (in queue order) that a_positions contains, else -1.
        [Restores(AQ, "GetNext")]
        public static int ActionQueue_GetNext(ref ActionQueue self, List<UID> a_positions, int a_sourceGUID, int a_actorId) {
            for (int i = 0; i < self.Positions.Length; i++) {
                int index = a_positions.IndexOf(ActionQueue.QueuePosition.__f_m_uid(self.Positions[i]));
                if (index != -1) return index;
            }
            return -1;
        }

        [Restores(AQ, "GetOrderInQueue")]
        public static int ActionQueue_GetOrderInQueue(ref ActionQueue self, UID a_positionID) {
            for (int i = 0; i < self.Positions.Length; i++) {
                if (ActionQueue.QueuePosition.__f_m_uid(self.Positions[i]) == a_positionID) return i;
            }
            return -1;
        }

        [Restores(AQ, "GetPositionAtIndex")]
        public static UID ActionQueue_GetPositionAtIndex(ref ActionQueue self, int a_index) =>
            ActionQueue.QueuePosition.__f_m_uid(self.Positions[a_index]);

        [Restores(AQ, "GetFreePosition")]
        public static bool ActionQueue_GetFreePosition(ref ActionQueue self, int a_ownerId, int a_actorId, ActionsModule a_source, AR_ActionDef a_action,
            ActionPositionMap a_map, out UID a_position) {
            ActionQueue.__f_s_availablePositions().Clear();
            ActionQueue.__f_s_freePositions().Clear();
            // approx: native has no null test (ActionPositionRuntimeData.Instance is null in this export).
            if (ActionPositionRuntimeData.Instance == null) {
                a_position = default;
                return false;
            }
            ActionPositionRuntimeData.Instance.GetPositions(a_ownerId, self.UID, ref ActionQueue.__f_s_availablePositions(),
                ref ActionQueue.__f_s_freePositions());
            if (ActionQueue_GetFreePosition(ref self, a_action.GUID, a_actorId, self.Positions, ActionQueue.__f_s_availablePositions(), out a_position))
                return true;
            a_position = default;
            return false;
        }

        [Restores(AQ, "GetFreePosition")]
        public static bool ActionQueue_GetFreePosition(ref ActionQueue self, int a_sourceGUID, int a_actorId, ActionQueue.QueuePosition[] a_positionInfo,
            List<UID> a_potentialPoints, out UID a_position) {
            List<UID> pool = ActionQueue.__f_s_poolPositions();
            pool.Clear();
            for (int i = 0; i < a_positionInfo.Length; i++) {
                UID uid = ActionQueue.QueuePosition.__f_m_uid(a_positionInfo[i]);
                if (a_potentialPoints.Contains(uid)) pool.Add(uid);
            }
            if (pool.Count != 0) {
                int index = ActionQueue_GetNext(ref self, pool, a_sourceGUID, a_actorId); // inlined natively
                if (index != -1) {
                    a_position = pool[index];
                    return true;
                }
            }
            a_position = default;
            return false;
        }

        const string AQV = "Core.Actors.Actions.Positions.Queue.ActiveQueue";

        [Restores(AQV, ".ctor")]
        public static void ActiveQueue_Ctor(ref ActiveQueue self, UID a_uid) {
            self.UID = a_uid;
            self.Map = APM_Create();
        }

        [Restores(AQV, "HasFreePositions")]
        public static bool ActiveQueue_HasFreePositions(ref ActiveQueue self, int a_actorId) {
            // approx: native has no null test (ActionPositionRuntimeData.Instance is null in this export, see
            // SetPositionsDirty in the ActionsModule.Component section).
            ActionPositionRuntimeData runtime = ActionPositionRuntimeData.Instance;
            if (runtime == null) return false;
            return runtime.HasFreeQueuePosition(a_actorId, self.UID); // inlined natively
        }

        [Restores(AQV, "GetOrCreatePosition")]
        public static bool ActiveQueue_GetOrCreatePosition(ref ActiveQueue self, int a_ownerId, ActionsModule a_source, AR_ActionDef a_action,
            int a_actorId, out IActionPosition a_actionPosition) {
            a_source.TryGetQueueWithGUID(self.UID, out ActionQueue queue);
            return APM_GetOrCreatePosition(ref self.Map, a_ownerId, a_source, a_action, a_actorId, queue, out a_actionPosition);
        }

        [Restores(AQV, "GetPositionInQueue")]
        public static int ActiveQueue_GetPositionInQueue(ref ActiveQueue self, ActionsModule a_source, int a_actionGuid, int a_actorId) {
            a_source.TryGetQueueWithGUID(self.UID, out ActionQueue queue);
            APM_TryGetActivePosition(ref self.Map, a_actionGuid, a_actorId, out ActivePosition active);
            return ActionQueue_GetOrderInQueue(ref queue, active.ID);
        }

        [Restores(AQV, "IsPositionFree")]
        public static bool ActiveQueue_IsPositionFree(ref ActiveQueue self, ActionsModule a_source, int a_index, out UID a_targetPos) {
            a_source.TryGetQueueWithGUID(self.UID, out ActionQueue queue);
            a_targetPos = ActionQueue.QueuePosition.__f_m_uid(queue.Positions[a_index]);
            return APM_IsPositionNotState(ref self.Map, a_targetPos, ActivePosition.EState.Active);
        }

        // ------------------------------------------------------------------------------------------------------------
        // ActionPositionRuntimeData: per-owner cache of the available / free position lists (rebuilt when dirty)
        // ------------------------------------------------------------------------------------------------------------
        const string APRD = "Core.Actors.Actions.Positions.ActionPositionRuntimeData";

        [Restores(APRD, "EVENT_OnActionsModuleChanged")]
        public static void APRD_EVENT_OnActionsModuleChanged(ActionPositionRuntimeData self, int a_actorId) =>
            ActionPositionRuntimeData.__f_m_dirtyActors(self).Add(a_actorId);

        [Restores(APRD, "SetDirty")]
        public static void APRD_SetDirty(ActionPositionRuntimeData self, int a_actorId) =>
            ActionPositionRuntimeData.__f_m_dirtyActors(self).Add(a_actorId);

        [Restores(APRD, "GetAvailablePositions")]
        public static void APRD_GetAvailablePositions(ActionPositionRuntimeData self, ref AR_ActionC a_component, ref List<UID> a_availablePositions,
            ref List<UID> a_freePositions) {
            ActionPositionRuntimeData.Data data = self.TryRegenerate(ref a_component, false);
            a_availablePositions.AddRange(data.ActionMap.AvailablePositions);
            a_freePositions.AddRange(data.ActionMap.FreePositions);
        }

        [Restores(APRD, "GetPositions")]
        public static void APRD_GetPositions(ActionPositionRuntimeData self, int a_actorId, UID a_mapId, ref List<UID> a_availablePositions,
            ref List<UID> a_freePositions) {
            ActionPositionRuntimeData.Data data = self.TryRegenerate(a_actorId);
            ActionPositionRuntimeData.Map map;
            if (a_mapId.IsValid()) {
                if (!data.QueueMap.TryGetValue(a_mapId, out map)) return;
            } else {
                map = data.ActionMap;
            }
            a_availablePositions.AddRange(map.AvailablePositions);
            a_freePositions.AddRange(map.FreePositions);
        }

        [Restores(APRD, "TryRegenerate")]
        public static ActionPositionRuntimeData.Data APRD_TryRegenerate(ActionPositionRuntimeData self, ref AR_ActionC a_component, bool a_force) {
            ActionPositionRuntimeData.Data data = self.GetOrCreate(a_component.ActorId, out bool isNew);
            HashSet<int> dirty = ActionPositionRuntimeData.__f_m_dirtyActors(self);
            if (dirty.Contains(a_component.ActorId) | isNew | a_force) {
                dirty.Remove(a_component.ActorId);
                data.Regenerate(ref a_component, a_component.Source);
            }
            return data;
        }

        [Restores(APRD, "TryRegenerate")]
        public static ActionPositionRuntimeData.Data APRD_TryRegenerate(ActionPositionRuntimeData self, int a_actorId) {
            ActionPositionRuntimeData.Data data = self.GetOrCreate(a_actorId, out bool isNew);
            HashSet<int> dirty = ActionPositionRuntimeData.__f_m_dirtyActors(self);
            if (dirty.Contains(a_actorId) | isNew) {
                dirty.Remove(a_actorId);
                if (AR_ActionC.Components.TryGet(a_actorId, out AR_ActionC component)) data.Regenerate(ref component, component.Source);
            }
            return data;
        }

        [Restores(APRD, "HasFreeQueuePosition")]
        public static bool APRD_HasFreeQueuePosition(ActionPositionRuntimeData self, int a_actorId, UID a_mapId) {
            if (!AR_ActionC.Components.TryGet(a_actorId, out AR_ActionC component)) return false;
            ActionPositionRuntimeData.Data data = self.TryRegenerate(ref component, false);
            return data.QueueMap.TryGetValue(a_mapId, out ActionPositionRuntimeData.Map map) && map.FreePositions.Count > 0;
        }

        [Restores(APRD, "IsAvailablePosition")]
        public static bool APRD_IsAvailablePosition(ActionPositionRuntimeData self, int a_actorId, UID a_position) =>
            self.TryRegenerate(a_actorId).ActionMap.AvailablePositions.Contains(a_position);

        [Restores(APRD, "IsAvailablePosition")]
        public static bool APRD_IsAvailablePosition(ActionPositionRuntimeData self, int a_actorId, UID a_mapId, UID a_position) {
            ActionPositionRuntimeData.Data data = self.TryRegenerate(a_actorId);
            ActionPositionRuntimeData.Map map;
            if (a_mapId.IsValid()) {
                if (!data.QueueMap.TryGetValue(a_mapId, out map)) return false;
            } else {
                map = data.ActionMap;
            }
            return map.AvailablePositions.Contains(a_position);
        }

        [Restores(APRD + "/Data", ".ctor")]
        public static void APRD_Data_Ctor(ActionPositionRuntimeData.Data self) =>
            self.QueueMap = new Dictionary<UID, ActionPositionRuntimeData.Map>();

        [Restores(APRD + "/Data", "Regenerate")]
        public static void APRD_Data_Regenerate(ActionPositionRuntimeData.Data self, ref AR_ActionC a_component, ActionsModule a_source) {
            if (self.ActionMap == null) self.ActionMap = Core.Pooling.GenericObjectPool<ActionPositionRuntimeData.Map>.Get();
            APM_RefreshAvailablePositions(ref a_component.Map, a_source, a_source.Positions, ref self.ActionMap.AvailablePositions,
                ref self.ActionMap.FreePositions);
            if (a_source.Queues == null) return;
            for (int i = 0; i < a_source.Queues.Length; i++) {
                ActionQueue queue = a_source.Queues[i];
                if (!a_component.ActiveQueues.TryGetValue(queue.UID, out ActiveQueue activeQueue)) continue;
                if (!self.QueueMap.TryGetValue(queue.UID, out ActionPositionRuntimeData.Map map)) {
                    map = Core.Pooling.GenericObjectPool<ActionPositionRuntimeData.Map>.Get();
                    self.QueueMap[queue.UID] = map;
                }
                APM_RefreshAvailablePositions(ref activeQueue.Map, a_source, queue.Positions, ref map.AvailablePositions, ref map.FreePositions);
            }
        }

        [Restores(APRD + "/Data", "OnRelease")]
        public static void APRD_Data_OnRelease(ActionPositionRuntimeData.Data self) {
            if (self.ActionMap != null) {
                Core.Pooling.GenericObjectPool<ActionPositionRuntimeData.Map>.Return(self.ActionMap);
                self.ActionMap = null;
            }
            foreach (ActionPositionRuntimeData.Map map in self.QueueMap.Values) Core.Pooling.GenericObjectPool<ActionPositionRuntimeData.Map>.Return(map);
            self.QueueMap.Clear();
        }

        [Restores(APRD + "/Data", "HasFreeQueuePosition")]
        public static bool APRD_Data_HasFreeQueuePosition(ActionPositionRuntimeData.Data self, UID a_mapId) =>
            self.QueueMap.TryGetValue(a_mapId, out ActionPositionRuntimeData.Map map) && map.FreePositions.Count > 0;

        [Restores(APRD + "/Map", ".ctor")]
        public static void APRD_Map_Ctor(ActionPositionRuntimeData.Map self) {
            self.AvailablePositions = new List<UID>();
            self.FreePositions = new List<UID>();
        }

        [Restores(APRD + "/Map", "OnRelease")]
        public static void APRD_Map_OnRelease(ActionPositionRuntimeData.Map self) {
            self.AvailablePositions.Clear();
            self.FreePositions.Clear();
        }

        // ------------------------------------------------------------------------------------------------------------
        // ActionPositionHelper
        // ------------------------------------------------------------------------------------------------------------

        [Restores(APH, "GetRandomPosition")]
        public static int ActionPositionHelper_GetRandomPosition(List<UID> a_positions, int a_sourceGUID, int a_actorId) {
            if (a_positions == null || a_positions.Count == 0) return -1;
            return Rando.SeededNext(0, a_positions.Count, a_sourceGUID ^ a_actorId);
        }

        // How contested the positions of an owner's action are for an NPC that has not reserved one yet:
        // per position +1 when someone stands on it, +0.5 per actor that reserved it; averaged over the action's
        // positions (+1 for its queue). 0 for players, for actions without positions and once a position is held.
        [Restores(APH, "GetPositionDesire")]
        public static float ActionPositionHelper_GetPositionDesire(int a_sourceGUID, int a_agentId, int a_ownerId) {
            AR_ActionC actionC = AR_ActionC.Components.Get(a_ownerId);
            if (!HasReservablePositionCore(a_sourceGUID, ref actionC)) return 0f;
            if (a_agentId >= 1 && a_agentId <= 4) return 0f;
            if (APM_TryGetActivePosition(ref actionC.Map, a_sourceGUID, a_agentId, out ActivePosition held)) {
                if (actionC.Source.TryGetPositionWithGUID(held.ID, out IActionPosition _)) return 0f;
            }
            if (!actionC.Source.TryGetActionWithGUID(a_sourceGUID, out AR_ActionDef def)) return 0f;
            ActionPositionRef[] refs = def.PositionInfo.Positions;
            if (refs == null || refs.Length == 0) return 0f;
            float sum = 0f;
            int count = 0;
            for (int i = 0; i < refs.Length; i++) {
                count++;
                if (actionC.Map.ActivePositions == null) continue;
                if (!actionC.Map.ActivePositions.TryGetValue(ActionPositionRef.__f_m_uid(ref refs[i]), out ActivePosition active)) continue;
                if (ApActor(ref active) > 0) sum += 1f;
                sum += ApPotential(ref active).Count * 0.5f;
            }
            if (ActionPositionInfo_get_HasQueue(ref def.PositionInfo) && def.PositionInfo.OptionalQueue.TryResolve(actionC.Source, out ActionQueue queue)) {
                UID queueId = ActionQueueRef.__f_m_uid(ref def.PositionInfo.OptionalQueue);
                ActiveQueue activeQueue = default;
                bool hasActiveQueue = actionC.ActiveQueues != null && actionC.ActiveQueues.TryGetValue(queueId, out activeQueue);
                count++;
                for (int i = 0; i < queue.Positions.Length; i++) {
                    if (!hasActiveQueue) continue;
                    ActionQueue.QueuePosition queuePosition = queue.Positions[i];
                    if (activeQueue.Map.ActivePositions == null) continue;
                    if (!activeQueue.Map.ActivePositions.TryGetValue(ActionQueue.QueuePosition.__f_m_uid(queuePosition), out ActivePosition active)) continue;
                    if (ApActor(ref active) > 0) sum += 1f;
                    sum += ApPotential(ref active).Count * 0.5f;
                }
            }
            if (count > 1) sum /= count;
            return sum;
        }

        // ------------------------------------------------------------------------------------------------------------
        // ActionPosition / ActionQueue.QueuePosition geometry
        // ------------------------------------------------------------------------------------------------------------

        [Restores(APOS, "GetRootHeading")]
        public static Vector3 ActionPosition_GetRootHeading(ActionPosition self) => new Vector3(self.Heading.x, 0f, self.Heading.y);

        // Module-space offset of the position, turned with the owner's footprint rotation, added to a_origin.
        [Restores(APOS, "GetRootPosition")]
        public static Vector3 ActionPosition_GetRootPosition(ActionPosition self, int a_actorId, Vector3 a_origin) {
            if (FootprintModule.Component.Components.TryGet(a_actorId, out FootprintModule.Component footprint) && footprint.LocalRotation != 0) {
                Vector2Int cell = Core.Tools.Extensions.Vector2IntExtensions.Rotate(self.CellOffset, -footprint.LocalRotation);
                Vector2 local = Core.Tools.Extensions.Vector2Extensions.RotateAroundPoint(self.LocalOffset, new Vector2(0.5f, 0.5f), footprint.LocalRotation);
                return new Vector3(cell.x + a_origin.x + local.x, a_origin.y + 0f + 0f, cell.y + a_origin.z + local.y);
            }
            return new Vector3(self.CellOffset.x + a_origin.x + self.LocalOffset.x, a_origin.y + 0f + 0f, self.CellOffset.y + a_origin.z + self.LocalOffset.y);
        }

        [Restores(APOS, "GetBestInteractPosition")]
        public static void ActionPosition_GetBestInteractPosition(ActionPosition self, Vector3 a_origin, int a_agentId, int a_ownerId,
            out Vector3 a_position, out Vector3 a_heading, out float a_minDistance) {
            a_minDistance = 0f;
            if (!FootprintModule.Component.Components.TryGet(a_ownerId, out FootprintModule.Component footprint)
                || !AR_RotC.Components.TryGet(a_ownerId, out AR_RotC rotation)
                || !AR_PosC.Components.TryGet(a_ownerId, out AR_PosC _)) {
                a_position = default;
                a_heading = default;
                return;
            }
            a_minDistance = self.PathingMinDistance;
            Vector3 root = self.GetRootPosition(a_ownerId, a_origin);
            switch (self.PositionType) {
                case ActionPosition.EPositionType.Cell: {
                    float angle = -footprint.LocalRotation * Mathf.Deg2Rad;
                    float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                    a_heading = new Vector3(self.Heading.x * cos - self.Heading.y * sin, 0f, self.Heading.x * sin + self.Heading.y * cos);
                    a_position = root;
                    break;
                }
                case ActionPosition.EPositionType.Radius: {
                    AR_PosC agentPos = AR_PosC.Components.Get(a_agentId);
                    Vector3 delta = root - AR_PosC.__f_m_levelPosition(ref agentPos).WorldPosition;
                    float magnitude = delta.magnitude;
                    a_heading = magnitude > 1E-05f ? delta / magnitude : Vector3.zero;
                    a_heading.y = 0f;
                    float distance = (self.Range.y - self.Range.x) * 0.5f;
                    a_position = root - a_heading * distance;
                    break;
                }
                case ActionPosition.EPositionType.Forward:
                    a_heading = rotation.WorldRotation * Vector3.back;
                    a_position = a_origin + rotation.Heading * self.Distance;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            a_heading.y = 0f;
        }

        [Restores(AQP, "GetRootHeading")]
        public static Vector3 QueuePosition_GetRootHeading(ActionQueue.QueuePosition self) => self.Heading;

        [Restores(AQP, "GetRootPosition")]
        public static Vector3 QueuePosition_GetRootPosition(ActionQueue.QueuePosition self, int a_actorId, Vector3 a_origin) {
            if (FootprintModule.Component.Components.TryGet(a_actorId, out FootprintModule.Component footprint) && footprint.LocalRotation != 0) {
                Vector2 local = Core.Tools.Extensions.Vector2Extensions.RotateAroundPoint(self.Position, new Vector2(0.5f, 0.5f), footprint.LocalRotation);
                return new Vector3(a_origin.x + local.x, a_origin.y + 0f, a_origin.z + local.y);
            }
            return new Vector3(a_origin.x + self.Position.x, a_origin.y + 0f, a_origin.z + self.Position.y);
        }

        [Restores(AQP, "GetWorldPosition")]
        public static Vector3 QueuePosition_GetWorldPosition(ActionQueue.QueuePosition self, int a_actorId, Vector3 a_origin) =>
            self.GetRootPosition(a_actorId, a_origin);

        [Restores(AQP, "GetBestInteractPosition")]
        public static void QueuePosition_GetBestInteractPosition(ActionQueue.QueuePosition self, Vector3 a_origin, int a_agentId, int a_ownerId,
            out Vector3 a_position, out Vector3 a_heading, out float a_minDistance) {
            a_position = self.GetRootPosition(a_ownerId, a_origin);
            a_heading = self.Heading;
            if (FootprintModule.Component.Components.TryGet(a_ownerId, out FootprintModule.Component footprint))
                a_heading = RotateHeading(self.Heading, footprint.LocalRotation);
            a_minDistance = 0f;
        }

        // Heading turned about Y by -a_rotation degrees (x/z rotate, y kept).
        static Vector3 RotateHeading(Vector3 a_heading, int a_rotation) {
            float angle = -a_rotation * Mathf.Deg2Rad;
            float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
            return new Vector3(cos * a_heading.x - sin * a_heading.z, a_heading.y, sin * a_heading.x + cos * a_heading.z);
        }

        // ------------------------------------------------------------------------------------------------------------
        // ActionsModule.Component
        //   Map            reservations on the module's own Positions
        //   ActiveQueues   per ActionQueue: reservations on its QueuePositions
        //   CurrentActiveActors  actors currently performing an action on this owner ("multi action" bookkeeping)
        // ------------------------------------------------------------------------------------------------------------

        [Restores(AC, "SetDefaultValues")]
        public static void AC_SetDefaultValues(ref AR_ActionC self) { }

        [Restores(AC, "CheckMultiActions")]
        public static bool AC_CheckMultiActions(ref AR_ActionC self, int a_sourceGUID, int a_actorId) {
            if (!self.Source.TryGetActionWithGUID(a_sourceGUID, out AR_ActionDef def)) return true;
            return AC_CheckMultiActions(ref self, def, a_actorId);
        }

        [Restores(AC, "CheckMultiActions")]
        public static bool AC_CheckMultiActions(ref AR_ActionC self, AR_ActionDef a_def, int a_actorId) {
            if (a_def.AllowNoPositionMultiAction) return true;
            if (self.ActorId == a_actorId) return true;
            if (Actor.IsChildOf(a_actorId, self.ActorId)) return true;
            return AC_IsMultiActionFree(ref self, a_actorId);
        }

        [Restores(AC, "IsMultiActionFree")]
        public static bool AC_IsMultiActionFree(ref AR_ActionC self, int a_actorId) {
            if (self.CurrentActiveActors == null || self.CurrentActiveActors.Count == 0) return true;
            if (self.CurrentActiveActors.Contains(a_actorId)) return true;
            foreach (int active in self.CurrentActiveActors) {
                if (!APM_IsActorActiveOrPending(ref self.Map, active)) return false;
            }
            return true;
        }

        [Restores(AC, "HasPosition")]
        public static bool AC_HasPosition(ref AR_ActionC self, int a_sourceGUID, int a_actorId) {
            if (a_actorId == self.ActorId) return true;
            AR_ActionDef def;
            if (self.Source.Positions == null || self.Source.Positions.Length == 0) {
                if (!self.Source.TryGetActionWithGUID(a_sourceGUID, out def)) return true;
                return AC_CheckMultiActions(ref self, def, a_actorId);
            }
            if (APM_TryGetActivePosition(ref self.Map, a_sourceGUID, a_actorId, out ActivePosition _)) return true;
            if (self.CurrentActiveActors != null && self.CurrentActiveActors.Contains(a_actorId)) return true;
            if (!self.Source.TryGetActionWithGUID(a_sourceGUID, out def)) return false;
            ActionPositionRef[] refs = def.PositionInfo.Positions;
            if (refs == null || refs.Length == 0) return AC_CheckMultiActions(ref self, def, a_actorId);
            for (int i = 0; i < refs.Length; i++) {
                ActionPositionRef positionRef = refs[i];
                if (!ActionPositionRef.__f_m_uid(ref positionRef).IsValid())
                    throw new SystemException(string.Format("Invalid position on {0}:{1}", self.Source, self.ActorId));
                if (!positionRef.TryResolve(self.Source, out ActionPosition position)) continue;
                if (self.Map.ActivePositions == null) return true;
                if (!self.Map.ActivePositions.TryGetValue(ActionPosition.__f_m_uid(position), out ActivePosition active)) return true;
                if (ApPotential(ref active).Keys.Contains(a_actorId)) return true;
                if (ApActor(ref active) <= 0) return true;
            }
            if (!ActionPositionInfo_get_HasQueue(ref def.PositionInfo)) return false;
            def.PositionInfo.OptionalQueue.TryResolve(self.Source, out ActionQueue queue);
            if (self.ActiveQueues != null && self.ActiveQueues.TryGetValue(queue.UID, out ActiveQueue activeQueue))
                return ActiveQueue_HasFreePositions(ref activeQueue, self.ActorId);
            return queue.Positions.Length > 0;
        }

        [Restores(AC, "AddActiveActor")]
        public static void AC_AddActiveActor(ref AR_ActionC self, int a_actorId) {
            if (self.CurrentActiveActors == null) self.CurrentActiveActors = new HashSet<int>();
            self.CurrentActiveActors.Add(a_actorId);
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData<ActorInfoRuntimeData>(out ActorInfoRuntimeData info);
            // approx: native has no null test. RuntimeDataManager.GetOrCreateMPData is still a placeholder (returns null).
            if (info == null) return;
            info.AddActiveActor(self.ActorId, a_actorId);
        }

        [Restores(AC, "RemoveActiveActor")]
        public static void AC_RemoveActiveActor(ref AR_ActionC self, int a_actorId) {
            if (self.CurrentActiveActors != null) self.CurrentActiveActors.Remove(a_actorId);
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData<ActorInfoRuntimeData>(out ActorInfoRuntimeData info);
            // approx: as in AddActiveActor (RuntimeDataManager.GetOrCreateMPData placeholder).
            if (info == null) return;
            info.RemoveActiveActor(self.ActorId, a_actorId);
        }

        static Exception NoAction(int a_actionGUID, ref AR_ActionC self) =>
            new Exception(string.Format("Unable to find action with guid {0} on {1}", a_actionGUID, self.ActorId));

        // SetDirty(owner) at the end of the Clear* / queue methods (ActionPositionRuntimeData.SetDirty, inlined natively).
        static void SetPositionsDirty(int a_actorId) {
            // approx: native has no null test. ActionPositionRuntimeData.Instance is only set by its constructor, which
            // RuntimeDataManager (all placeholders, outside this pass) never runs in this export.
            ActionPositionRuntimeData data = ActionPositionRuntimeData.Instance;
            if (data == null) return;
            data.SetDirty(a_actorId);
        }

        [Restores(AC, "HasFreePosition")]
        public static bool AC_HasFreePosition(ref AR_ActionC self, int a_actionGUID) {
            if (!self.Source.TryGetActionWithGUID(a_actionGUID, out AR_ActionDef def)) throw NoAction(a_actionGUID, ref self);
            ActionPositionRef[] refs = def.PositionInfo.Positions;
            for (int i = 0; i < refs.Length; i++) {
                if (APM_IsPositionNotState(ref self.Map, ActionPositionRef.__f_m_uid(ref refs[i]), ActivePosition.EState.Active)) return true;
            }
            return false;
        }

        [Restores(AC, "IsPositionFree")]
        public static bool AC_IsPositionFree(ref AR_ActionC self, int a_actionGUID, int a_actorId) {
            if (APM_TryGetActivePosition(ref self.Map, a_actionGUID, a_actorId, out ActivePosition active)) {
                if (APM_IsPositionNotState(ref self.Map, active.ID, ActivePosition.EState.Active)) return true;
                return APM_IsActivelyUsedBy(ref self.Map, a_actorId);
            }
            if (self.ActiveQueues == null) return false;
            foreach (KeyValuePair<UID, ActiveQueue> pair in self.ActiveQueues) {
                ActionPositionMap queueMap = pair.Value.Map;
                if (!APM_TryGetActivePosition(ref queueMap, a_actionGUID, a_actorId, out ActivePosition queued)) continue;
                if (APM_IsPositionNotState(ref queueMap, queued.ID, ActivePosition.EState.Active)) return true;
                return APM_IsActivelyUsedBy(ref queueMap, a_actorId);
            }
            throw new Exception("Unable to find action position");
        }

        [Restores(AC, "HasValidPosition")]
        public static bool AC_HasValidPosition(ref AR_ActionC self, int a_actionGUID, int a_actorId) {
            ActionsModule source = self.Source;
            if (APM_TryGetActivePosition(ref self.Map, a_actionGUID, a_actorId, out ActivePosition active)
                && source.TryGetPositionWithGUID(active.ID, out IActionPosition _)) return true;
            if (!self.Source.TryGetActionWithGUID(a_actionGUID, out AR_ActionDef def)) throw NoAction(a_actionGUID, ref self);
            if (def.PositionInfo.Positions == null || def.PositionInfo.Positions.Length == 0) return true;
            if (AC_GetFreePosition(ref self, self.ActorId, a_actorId, self.Source, def, self.Map, out UID _)) return true;
            if (!ActionPositionInfo_get_HasQueue(ref def.PositionInfo)) return false;
            UID queueId = ActionQueueRef.__f_m_uid(ref def.PositionInfo.OptionalQueue);
            if (self.ActiveQueues == null) return true;
            if (!self.ActiveQueues.TryGetValue(queueId, out ActiveQueue activeQueue)) return true;
            return ActiveQueue_HasFreePositions(ref activeQueue, self.ActorId);
        }

        [Restores(AC, "IsInQueue")]
        public static bool AC_IsInQueue(ref AR_ActionC self, int a_actionGUID, int a_actorId) {
            if (!AC_TryResolveActivePosition(ref self, a_actionGUID, a_actorId, out IActionPosition position))
                throw new Exception(string.Format("Unable to find active position for {0} - on {1}", a_actorId, self.ActorId));
            return !APM_Contains(ref self.Map, position);
        }

        [Restores(AC, "HasSpecificPositions")]
        public static bool AC_HasSpecificPositions(ref AR_ActionC self, int a_actionGUID) {
            if (a_actionGUID == -1) return false;
            if (!self.Source.TryGetActionWithGUID(a_actionGUID, out AR_ActionDef def)) return false;
            return def.PositionInfo.Positions != null && def.PositionInfo.Positions.Length > 0;
        }

        [Restores(AC, "GetOrCreatePosition")]
        public static bool AC_GetOrCreatePosition(ref AR_ActionC self, int a_actionGUID, int a_actorId, out IActionPosition a_actionPosition) {
            if (AC_GetOrCreateMapPosition(ref self, a_actionGUID, a_actorId, out a_actionPosition)) return true;
            return AC_GetOrCreateQueuePosition(ref self, a_actionGUID, a_actorId, out a_actionPosition);
        }

        // ActionPositionMap.IFreePositionSource: a seeded-random free position of the action, else a seeded-random
        // available one (free = nobody reserved it, available = not blocked by a ConsumeAll action).
        [Restores(AC, "GetFreePosition")]
        public static bool AC_GetFreePosition(ref AR_ActionC self, int a_ownerId, int a_actorId, ActionsModule a_source, AR_ActionDef a_action,
            ActionPositionMap a_map, out UID a_position) {
            // approx: native has no null test. ActionPositionRuntimeData.Instance is null in this export (see
            // SetPositionsDirty): without the cache no position can be handed out, so the action counts as full
            // instead of throwing on every schedule / interaction tick.
            if (ActionPositionRuntimeData.Instance == null) {
                a_position = default;
                return false;
            }
            using (ThreadSafeListPool<UID>.Get(out List<UID> available))
            using (ThreadSafeListPool<UID>.Get(out List<UID> free)) {
                ActionPositionRuntimeData.Data data = ActionPositionRuntimeData.Instance.TryRegenerate(ref self, false);
                available.AddRange(data.ActionMap.AvailablePositions);
                free.AddRange(data.ActionMap.FreePositions);
                if (AC_GetFreePosition(ref self, a_action.GUID, a_actorId, ref a_action.PositionInfo, free, out a_position)) return true;
                if (AC_GetFreePosition(ref self, a_action.GUID, a_actorId, ref a_action.PositionInfo, available, out a_position)) return true;
                a_position = default;
                return false;
            }
        }

        [Restores(AC, "GetFreePosition")]
        public static bool AC_GetFreePosition(ref AR_ActionC self, int a_sourceGUID, int a_actorId, ref AR_PosInfo a_positionInfo,
            List<UID> a_potentialPoints, out UID a_position) {
            using (ThreadSafeListPool<UID>.Get(out List<UID> candidates)) {
                ActionPositionRef[] refs = a_positionInfo.Positions;
                for (int i = 0; i < refs.Length; i++) {
                    UID uid = ActionPositionRef.__f_m_uid(ref refs[i]);
                    if (a_potentialPoints.Contains(uid)) candidates.Add(uid);
                }
                if (candidates.Count != 0) {
                    int index = ActionPositionHelper_GetRandomPosition(candidates, a_sourceGUID, a_actorId); // inlined natively
                    if (index != -1) {
                        a_position = candidates[index];
                        return true;
                    }
                }
                a_position = default;
                return false;
            }
        }

        [Restores(AC, "GetMapPosition")]
        public static bool AC_GetMapPosition(ref AR_ActionC self, int a_actionGUID, int a_actorId, out IActionPosition a_actionPosition) =>
            AC_TryResolveActivePosition(ref self, a_actionGUID, a_actorId, out a_actionPosition);

        // Native regenerates the runtime data of a_actorId (the agent) here, not of this owner: kept as is.
        [Restores(AC, "GetPreferredPosition")]
        public static bool AC_GetPreferredPosition(ref AR_ActionC self, int a_actionGUID, int a_actorId, IActionPosition a_position,
            out IActionPosition a_actionPosition) {
            if (AC_TryResolveActivePosition(ref self, a_actionGUID, a_actorId, out a_actionPosition)) return true;
            ActionPositionRuntimeData runtime = ActionPositionRuntimeData.Instance;
            if (runtime == null) return false; // approx: as in GetFreePosition (Instance is null in this export)
            UID uid = a_position.UID;
            if (!runtime.TryRegenerate(a_actorId).ActionMap.AvailablePositions.Contains(uid)) return false;
            APM_CreateActivePosition(ref self.Map, self.Source, a_position.UID, a_actorId, a_actionGUID, out a_actionPosition);
            return true;
        }

        [Restores(AC, "GetProspectivePosition")]
        public static bool AC_GetProspectivePosition(ref AR_ActionC self, int a_actionGUID, int a_actorId, Vector3 a_origin,
            out Vector3 a_centrePosition, out Vector3 a_heading, out float a_minDistance) {
            a_centrePosition = default;
            a_heading = default;
            a_minDistance = 0f;
            if (!self.Source.TryGetActionWithGUID(a_actionGUID, out AR_ActionDef def)) return false;
            IActionPosition position;
            if (!AC_TryResolveActivePosition(ref self, a_actionGUID, a_actorId, out position)
                && !(AC_GetFreePosition(ref self, self.ActorId, a_actorId, self.Source, def, self.Map, out UID free)
                     && self.Source.TryGetPositionWithGUID(free, out position))) {
                if (!ActionPositionInfo_get_HasQueue(ref def.PositionInfo)) return false;
                if (!def.PositionInfo.OptionalQueue.TryResolve(self.Source, out ActionQueue queue)) return false;
                if (self.ActiveQueues == null || !self.ActiveQueues.TryGetValue(queue.UID, out ActiveQueue _)) {
                    ActiveQueue created = default;
                    ActiveQueue_Ctor(ref created, queue.UID);
                    self.ActiveQueues[queue.UID] = created;
                    SetPositionsDirty(self.ActorId);
                }
                ActiveQueue activeQueue = self.ActiveQueues[queue.UID];
                if (!AC_GetFreePosition(ref self, self.ActorId, a_actorId, self.Source, def, activeQueue.Map, out UID queued)) return false;
                if (!self.Source.TryGetPositionWithGUID(queued, out position)) return false;
            }
            position.GetBestInteractPosition(a_origin, a_actorId, self.ActorId, out a_centrePosition, out a_heading, out a_minDistance);
            return true;
        }

        [Restores(AC, "GetOrCreateMapPosition")]
        public static bool AC_GetOrCreateMapPosition(ref AR_ActionC self, int a_actionGUID, int a_actorId, out IActionPosition a_actionPosition) {
            if (AC_TryResolveActivePosition(ref self, a_actionGUID, a_actorId, out a_actionPosition)) return true;
            self.Source.TryGetActionWithGUID(a_actionGUID, out AR_ActionDef def);
            // ActionPositionMap.GetOrCreatePosition<Component> on this.Map with a copy of this as the free position source.
            return APM_GetOrCreatePosition(ref self.Map, self.ActorId, self.Source, def, a_actorId, self, out a_actionPosition);
        }

        [Restores(AC, "GetOrCreateQueuePosition")]
        public static bool AC_GetOrCreateQueuePosition(ref AR_ActionC self, int a_actionGUID, int a_actorId, out IActionPosition a_actionPosition) {
            a_actionPosition = null;
            self.Source.TryGetActionWithGUID(a_actionGUID, out AR_ActionDef def);
            if (!ActionPositionInfo_get_HasQueue(ref def.PositionInfo)) return false;
            def.PositionInfo.OptionalQueue.TryResolve(self.Source, out ActionQueue queue);
            if (self.ActiveQueues == null || !self.ActiveQueues.TryGetValue(queue.UID, out ActiveQueue _)) {
                ActiveQueue created = default;
                ActiveQueue_Ctor(ref created, queue.UID);
                self.ActiveQueues[queue.UID] = created; // NullReferenceException when ActiveQueues is null, as native
                SetPositionsDirty(self.ActorId);
            }
            ActiveQueue activeQueue = self.ActiveQueues[queue.UID];
            // ActiveQueue.GetOrCreatePosition on the local copy (inlined natively; the copy is not written back).
            return ActiveQueue_GetOrCreatePosition(ref activeQueue, self.ActorId, self.Source, def, a_actorId, out a_actionPosition);
        }

        [Restores(AC, "TryResolveActivePosition")]
        public static bool AC_TryResolveActivePosition(ref AR_ActionC self, int a_actionGUID, int a_actorId, out IActionPosition a_actionPosition) {
            if (APM_TryResolveActivePosition(ref self.Map, self.Source, a_actionGUID, a_actorId, out a_actionPosition)) return true;
            if (self.ActiveQueues != null) {
                foreach (KeyValuePair<UID, ActiveQueue> pair in self.ActiveQueues) {
                    ActionPositionMap queueMap = pair.Value.Map;
                    if (APM_TryResolveActivePosition(ref queueMap, self.Source, a_actionGUID, a_actorId, out a_actionPosition)) return true;
                }
            }
            a_actionPosition = null;
            return false;
        }

        // Native marks a_actorId (the agent) dirty here, not this owner: kept as is.
        [Restores(AC, "MarkPositionActive")]
        public static void AC_MarkPositionActive(ref AR_ActionC self, int a_actionGUID, int a_actorId) {
            if (APM_MarkPositionActive(ref self.Map, a_actionGUID, a_actorId)) SetPositionsDirty(a_actorId);
        }

        [Restores(AC, "ClearPosition")]
        public static void AC_ClearPosition(ref AR_ActionC self, int a_actionGUID, int a_actorId) {
            APM_ClearPosition(ref self.Map, a_actionGUID, a_actorId);
            if (self.ActiveQueues != null && self.Source.Queues != null) {
                ActionQueue[] queues = self.Source.Queues;
                for (int i = 0; i < queues.Length; i++) {
                    UID queueId = queues[i].UID;
                    if (!self.ActiveQueues.TryGetValue(queueId, out ActiveQueue activeQueue)) continue;
                    APM_ClearPosition(ref activeQueue.Map, a_actionGUID, a_actorId);
                    self.ActiveQueues[queueId] = activeQueue;
                }
            }
            SetPositionsDirty(self.ActorId);
        }

        [Restores(AC, "ClearAllPositions")]
        public static void AC_ClearAllPositions(ref AR_ActionC self, int a_actorId) {
            APM_ClearAllPositions(ref self.Map, self.Source.Positions, a_actorId);
            if (self.ActiveQueues != null && self.Source.Queues != null) {
                ActionQueue[] queues = self.Source.Queues;
                for (int i = 0; i < queues.Length; i++) {
                    ActionQueue queue = queues[i];
                    if (!self.ActiveQueues.TryGetValue(queue.UID, out ActiveQueue activeQueue)) continue;
                    APM_ClearAllPositions(ref activeQueue.Map, queue.Positions, a_actorId);
                    self.ActiveQueues[queue.UID] = activeQueue;
                }
            }
            SetPositionsDirty(self.ActorId);
        }

        [Restores(AC, "GetLevelPosition")]
        public static AR_LevelPosition AC_GetLevelPosition(ref AR_ActionC self, UID a_activePositionID) {
            self.Source.TryGetPositionWithGUID(a_activePositionID, out IActionPosition position);
            AR_PosC ownerPos = AR_PosC.Components.Get(self.ActorId);
            AR_LevelPosition level = AR_PosC.__f_m_levelPosition(ref ownerPos);
            Vector3 root = position.GetRootPosition(self.ActorId, level.WorldPosition);
            return new AR_LevelPosition(root, level.Level);
        }

        [Restores(AC, "GetRotation")]
        public static Quaternion AC_GetRotation(ref AR_ActionC self, UID a_activePositionID, out Vector3 a_heading) {
            self.Source.TryGetPositionWithGUID(a_activePositionID, out IActionPosition position);
            a_heading = position.GetRootHeading();
            if (FootprintModule.Component.Components.TryGet(self.ActorId, out FootprintModule.Component footprint))
                a_heading = RotateHeading(a_heading, footprint.LocalRotation);
            return Quaternion.LookRotation(a_heading, Vector3.up);
        }

        [Restores(AC, "TryGetActiveQueue")]
        public static bool AC_TryGetActiveQueue(ref AR_ActionC self, UID a_uid, out ActiveQueue a_queue) {
            if (self.ActiveQueues != null) return self.ActiveQueues.TryGetValue(a_uid, out a_queue);
            a_queue = default;
            return false;
        }

        [Restores(AC, "TryGetActiveQueue")]
        public static bool AC_TryGetActiveQueue(ref AR_ActionC self, int a_actionGUID, int a_actorId, out ActivePosition a_position, out ActiveQueue a_queue) {
            a_position = default;
            a_queue = default;
            if (self.ActiveQueues == null) return false;
            foreach (KeyValuePair<UID, ActiveQueue> pair in self.ActiveQueues) {
                ActionPositionMap queueMap = pair.Value.Map;
                if (!APM_TryGetActivePosition(ref queueMap, a_actionGUID, a_actorId, out ActivePosition active)) continue;
                a_queue = pair.Value;
                a_position = active;
                return true;
            }
            return false;
        }

        static Exception NoQueue(int a_actorId, ref AR_ActionC self) =>
            new Exception(string.Format("Unable to find active queue for {0} on {1}", a_actorId, self.ActorId));

        // false = the actor already stands on its queue slot.
        [Restores(AC, "OnQueueBegin")]
        public static bool AC_OnQueueBegin(ref AR_ActionC self, int a_actionGUID, int a_actorId) {
            if (!AC_TryGetActiveQueue(ref self, a_actionGUID, a_actorId, out ActivePosition active, out ActiveQueue activeQueue))
                throw NoQueue(a_actorId, ref self);
            if (ApActor(ref active) == a_actorId && ApSource(ref active) == a_actionGUID) return false;
            APM_MarkPositionActive(ref activeQueue.Map, a_actionGUID, a_actorId);
            self.ActiveQueues[activeQueue.UID] = activeQueue;
            return true;
        }

        [Restores(AC, "OnQueueEnd")]
        public static void AC_OnQueueEnd(ref AR_ActionC self, int a_actionGUID, int a_actorId) { }

        // Moves the actor one slot forward when that slot is free (a_stillInQueue = true), or from the front slot onto a
        // free position of the action itself (a_stillInQueue = false). false = nothing moved.
        [Restores(AC, "TryMoveUpQueue")]
        public static bool AC_TryMoveUpQueue(ref AR_ActionC self, int a_actionGUID, int a_actorId, out bool a_stillInQueue) {
            a_stillInQueue = false;
            if (!AC_TryGetActiveQueue(ref self, a_actionGUID, a_actorId, out ActivePosition _, out ActiveQueue activeQueue))
                throw NoQueue(a_actorId, ref self);
            int order = ActiveQueue_GetPositionInQueue(ref activeQueue, self.Source, a_actionGUID, a_actorId); // inlined natively
            if (order != 0) {
                if (!ActiveQueue_IsPositionFree(ref activeQueue, self.Source, order - 1, out UID target)) return false;
                APM_ClearPosition(ref activeQueue.Map, a_actionGUID, a_actorId);
                APM_CreateActivePosition(ref activeQueue.Map, self.Source, target, a_actorId, a_actionGUID, out IActionPosition _);
                self.ActiveQueues[activeQueue.UID] = activeQueue;
                a_stillInQueue = true;
                return true;
            }
            if (!AC_HasFreePosition(ref self, a_actionGUID)) return false;
            APM_ClearPosition(ref activeQueue.Map, a_actionGUID, a_actorId);
            AC_GetOrCreateMapPosition(ref self, a_actionGUID, a_actorId, out IActionPosition _);
            self.ActiveQueues[activeQueue.UID] = activeQueue;
            return true;
        }

        // ------------------------------------------------------------------------------------------------------------
        // ActionMap / ActionMap.Mapping / ActionMap_Activated
        //   An actor's active ActionMap (ActionMapModule.Component.ActiveActionMap) is matched against
        //   ActionDef.ActionLogic.ActionMaps (ActionLogic.ContainsMap) to pick the logic an actor may run.
        // ------------------------------------------------------------------------------------------------------------
        const string AMAP = "Core.Actors.Actions.ActionMap";
        const string AMAPM = "Core.Actors.Actions.ActionMap/Mapping";
        const string AMAPA = "Core.Actors.Actions.ActionMap_Activated";

        [Restores(AMAP, "HideMapping")]
        public static void ActionMap_HideMapping(ActionMap self, ActionArchetype a_archetype, bool a_hide) {
            ActionMap.Mapping[] mappings = self.m_mappings;
            if (mappings == null) return;
            for (int i = 0; i < mappings.Length; i++) {
                if (mappings[i].Archetype == a_archetype) mappings[i].Hide = a_hide;
            }
        }

        [Restores(AMAP, "GetMappings")]
        public static void ActionMap_GetMappings(ActionMap self, AR_MapC a_component, List<ActionMap.Mapping> a_mappings, bool a_allPotentialMappings) {
            ActionMap.Mapping[] mappings = self.m_mappings;
            if (mappings != null) a_mappings.AddRange(mappings);
        }

        [Restores(AMAP, "HasMapping")]
        public static bool ActionMap_HasMapping(ActionMap self, ActionMap.Mapping a_mapping, bool a_isActivated) =>
            self.m_mappings.Contains(a_mapping);

        [Restores(AMAP, "OnEnter")]
        public static void ActionMap_OnEnter(ActionMap self, int a_actorId, int a_sourceId) {
            if (a_actorId <= 0 || a_sourceId <= 0) return;
            if (self.OnEnterLogic != null) LogicSystem.Execute(0, a_sourceId, a_actorId, self.OnEnterLogic.VariableGroup);
            if (!self.CanPlayerHoldItems && a_actorId <= 4) HoldModule.Component.TerminateHold_Player(a_actorId);
        }

        [Restores(AMAP, "OnExit")]
        public static void ActionMap_OnExit(ActionMap self, int a_actorId, int a_sourceId) {
            if (a_actorId <= 0 || a_sourceId <= 0) return;
            if (self.OnExitLogic != null) LogicSystem.Execute(0, a_sourceId, a_actorId, self.OnExitLogic.VariableGroup);
        }

        // ActionArchetype.Def.GetValue<T> (inlined natively in the three Mapping getters): the mapping's own override
        // of the field when both the Def override and that field's override are set, else the archetype's value.
        [Restores(AMAPM, "get_Label")]
        public static LocalizedString Mapping_get_Label(ActionMap.Mapping self) {
            ref OverrideValue<ActionArchetype.Def> ovr = ref ActionMap.Mapping.__f_m_archetypeOverride(self);
            ActionArchetype archetype = self.Archetype;
            ref ActionArchetype.Def own = ref OverrideValue<ActionArchetype.Def>.__f_m_value(ref ovr);
            if (ovr.Override && own.Label.Override) return OverrideValue<LocalizedString>.__f_m_value(ref own.Label);
            return OverrideValue<LocalizedString>.__f_m_value(ref archetype.Definition.Label);
        }

        [Restores(AMAPM, "get_ActionReference")]
        public static UnityEngine.InputSystem.InputActionReference Mapping_get_ActionReference(ActionMap.Mapping self) {
            ref OverrideValue<ActionArchetype.Def> ovr = ref ActionMap.Mapping.__f_m_archetypeOverride(self);
            ActionArchetype archetype = self.Archetype;
            ref ActionArchetype.Def own = ref OverrideValue<ActionArchetype.Def>.__f_m_value(ref ovr);
            if (ovr.Override && own.Action.Override) return OverrideValue<UnityEngine.InputSystem.InputActionReference>.__f_m_value(ref own.Action);
            return OverrideValue<UnityEngine.InputSystem.InputActionReference>.__f_m_value(ref archetype.Definition.Action);
        }

        [Restores(AMAPM, "get_Type")]
        public static ActionArchetype.Def.EInputType Mapping_get_Type(ActionMap.Mapping self) {
            ref OverrideValue<ActionArchetype.Def> ovr = ref ActionMap.Mapping.__f_m_archetypeOverride(self);
            ActionArchetype archetype = self.Archetype;
            ref ActionArchetype.Def own = ref OverrideValue<ActionArchetype.Def>.__f_m_value(ref ovr);
            if (ovr.Override && own.InputType.Override) return OverrideValue<ActionArchetype.Def.EInputType>.__f_m_value(ref own.InputType);
            return OverrideValue<ActionArchetype.Def.EInputType>.__f_m_value(ref archetype.Definition.InputType);
        }

        [Restores(AMAPA, "get_ActivationLogic")]
        public static AR_ActionDef ActionMapActivated_get_ActivationLogic(ActionMap_Activated self) => self.m_activationLogic;

        [Restores(AMAPA, "get_AutoMappings")]
        public static ActionMap.Mapping[] ActionMapActivated_get_AutoMappings(ActionMap_Activated self) => self.m_activatedMappings;

        [Restores(AMAPA, "GetMappings")]
        public static void ActionMapActivated_GetMappings(ActionMap_Activated self, AR_MapC a_component, List<ActionMap.Mapping> a_mappings,
            bool a_allPotentialMappings) {
            ActionMap.Mapping[] activated = self.m_activatedMappings;
            ActionMap.Mapping[] inactive = self.m_inactiveMappings;
            ActionMap.Mapping[] mappings = self.m_mappings;
            if ((a_component.Activated || a_allPotentialMappings) && activated != null) a_mappings.AddRange(activated);
            if ((!a_component.Activated || a_allPotentialMappings) && inactive != null) a_mappings.AddRange(inactive);
            if (mappings != null) a_mappings.AddRange(mappings);
        }

        [Restores(AMAPA, "HasMapping")]
        public static bool ActionMapActivated_HasMapping(ActionMap_Activated self, ActionMap.Mapping a_mapping, bool a_isActivated) {
            if (self.m_mappings.Contains(a_mapping)) return true;
            return a_isActivated
                ? self.m_activatedMappings.Contains(a_mapping)
                : self.m_inactiveMappings.Contains(a_mapping);
        }

        [Restores(AMAPA, "GetAutoMappings")]
        public static IEnumerable<ActionMap.Mapping> ActionMapActivated_GetAutoMappings(ActionMap_Activated self) {
            ActionMap.Mapping[] activated = self.m_activatedMappings;
            for (int i = 0; i < activated.Length; i++) yield return activated[i];
        }

        [Restores(AMAPA, "GetActionDefinitions")]
        public static void ActionMapActivated_GetActionDefinitions(ActionMap_Activated self, ref List<AR_ActionDef> a_definitions) =>
            a_definitions.Add(self.m_activationLogic);

        [Restores(AMAPA, "TryGetActionDefinition")]
        public static bool ActionMapActivated_TryGetActionDefinition(ActionMap_Activated self, int a_id, out AR_ActionDef a_definition) {
            AR_ActionDef logic = self.m_activationLogic;
            if (logic.GUID == a_id) {
                a_definition = logic;
                return true;
            }
            a_definition = null;
            return false;
        }

        // ------------------------------------------------------------------------------------------------------------
        // ActionMapModule (statics) / ActionMapModule.Component leftovers
        // ------------------------------------------------------------------------------------------------------------
        const string AMM = "Core.Actors.Modules.ActionMapModule";
        const string AMMC = "Core.Actors.Modules.ActionMapModule/Component";

        // True while the actor's active map is the one its ActionMapModule was authored with.
        [Restores(AMM, "IsInRootMap")]
        public static bool ActionMapModule_IsInRootMap(int a_agent) {
            if (!AR_MapC.Components.TryGet(a_agent, out AR_MapC component)) return false;
            return AR_MapC.__f_m_activeActionMapInfo(ref component).Map == component.Source.ActionMap;
        }

        [Restores(AMM, "ClearTemp")]
        public static void ActionMapModule_ClearTemp(int a_actorId) { }

        [Restores(AMM, "CloneCollection")]
        public static void ActionMapModule_CloneCollection(int a_actorId, ref PotentialAction.Collection a_collectionToClone, int a_index) { }

        [Restores(AMM, "SetActiveIndex")]
        public static void ActionMapModule_SetActiveIndex(int a_actorId, int a_index) { }

        [Restores(AMM, "TryGetTemp")]
        public static bool ActionMapModule_TryGetTemp(int a_actorId, out PotentialAction.Collection a_collection) =>
            ActionMapModule.TEMP.TryGetValue(a_actorId, out a_collection);

        [Restores(AMM, "GetOrCreateTemp")]
        public static PotentialAction.Collection ActionMapModule_GetOrCreateTemp(int a_actorId) {
            if (ActionMapModule.TEMP.TryGetValue(a_actorId, out PotentialAction.Collection collection)) return collection;
            collection = PotentialAction.Collection.Get();
            ActionMapModule.TEMP[a_actorId] = collection;
            return collection;
        }

        [Restores(AMM, "TryGetIndex")]
        public static bool ActionMapModule_TryGetIndex(int a_actorId, out int a_index) {
            a_index = -1;
            return false;
        }

        [Restores(AMM, "TryGetTemp")]
        public static bool ActionMapModule_TryGetTemp(int a_actorId, out PotentialAction.Collection a_collection, bool a_createIfNotExist) {
            a_collection = null;
            return false;
        }

        [Restores(AMMC, "SetDefaultValues")]
        public static void AMC_SetDefaultValues(ref AR_MapC self) { }

        // Native only runs ActionMapModule.ClearTemp(ActorId), which is empty.
        [Restores(AMMC, "Release")]
        public static void AMC_Release(ref AR_MapC self) { }

        [Restores(AMMC, "TEST_SetActionMap")]
        public static void AMC_TEST_SetActionMap(ref AR_MapC self, ActionMap a_map, int a_id) {
            AR_MapInfo info = default;
            info.Map = a_map;
            info.Provider = a_id;
            AR_MapC.__f_m_activeActionMapInfo(ref self) = info;
        }

        [Restores(AMMC + "/ActionMapInfo", "CreateList")]
        public static List<AR_MapInfo> ActionMapInfo_CreateList(List<ActionMap> a_maps) {
            List<AR_MapInfo> list = new List<AR_MapInfo>();
            if (a_maps == null) return list;
            foreach (ActionMap map in a_maps) {
                AR_MapInfo info = default;
                info.Map = map;
                info.Provider = 0;
                list.Add(info);
            }
            return list;
        }

        // ------------------------------------------------------------------------------------------------------------
        // Constructors / small leftovers
        // ------------------------------------------------------------------------------------------------------------

        [Restores(AD, ".ctor")]
        public static void ActionDefinition_Ctor(AR_ActionDef self) {
            self.CooldownOnSuccess = Core.Common.Data.DataSource<Core.Common.Data.DataSourceValue<int>.Data>.Ref.FromUnityGUID(
                ActionsModule.COOLDOWN_DATASOURCE, ActionsModule.COOLDOWN_SUCCESS_DEFAULT);
            self.CooldownOnFailure = Core.Common.Data.DataSource<Core.Common.Data.DataSourceValue<int>.Data>.Ref.FromUnityGUID(
                ActionsModule.COOLDOWN_DATASOURCE, ActionsModule.COOLDOWN_FAILURE_DEFAULT);
        }

        [Restores(APRD, ".ctor")]
        public static void APRD_Ctor(ActionPositionRuntimeData self) {
            ActionPositionRuntimeData.__f_m_dirtyActors(self) = new HashSet<int>();
            ActionPositionRuntimeData.__bf_Instance() = self;
            SingletonManager<ActorManager>.Instance.m_components.Events.AddEventListener<AR_ActionC>(self.EVENT_OnActionsModuleChanged);
        }

        [Restores(APRD, "DisposeInternal")]
        public static void APRD_DisposeInternal(ActionPositionRuntimeData self) {
            ActionPositionRuntimeData.__bf_Instance() = null;
            SingletonManager<ActorManager>.Instance.m_components.Events.RemoveEventListener<AR_ActionC>(self.EVENT_OnActionsModuleChanged);
        }

        [Restores("Core.Actors.Modules.ActionPositionModule", ".ctor")]
        public static void ActionPositionModule_Ctor(ActionPositionModule self) => self.Name = "Action Position";

        [Restores("Core.Actors.Modules.ActionPositionModule", "TryGet")]
        public static bool ActionPositionModule_TryGet(int a_owner, out ActionPositionModule a_module) {
            a_module = SingletonManager<ActorManager>.Instance.GetActorType(a_owner).GetModule<ActionPositionModule>();
            return a_module != null;
        }
    }
}
