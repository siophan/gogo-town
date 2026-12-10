using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Actors.Types;
using Core.Calendar.Agenda.Events;
using Core.Common;
using Core.Common.UIDValidation;
using Core.Conditions;
using Core.Equations.Elements;
using Core.Equations.Elements.Groups;
using Core.Nesting;
using Core.Utils;
using Core.EvalActions;
using Core.EvalActions.Actions;
using Core.GameLogic;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Managers;
using Core.Sim.Systems;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using SchedC = Core.Actors.Modules.ScheduleModule.Component;

namespace GGT.Recovery.States
{
    // Native: Recovery/isil-annotated/GlobalVars_Logic.txt, EvaluatedAction*.txt, EvaluatedActionSO.txt.
    // GlobalVars_Logic: Teleport +0x98, ProcessFeelings +0xA0, SpawnPlayer +0xB8, SpawnIn +0xD8, SpawnOut +0xE0.
    public static class R7GameLogicA
    {
        const string GVL = "Core.GameLogic.GlobalVars_Logic";

        // Blackboard variable guid written by both TriggerTeleport overloads (0xFFF60C80).
        const int TELEPORT_POSITION_GUID = -652160;

        static void SetScheduleLogic(int a_actor, int a_logicId)
        {
            if (SchedC.Components.TryGet(a_actor, out SchedC scheduleC))
            {
                scheduleC.ActiveLogicId = a_logicId;
                SchedC.Components.Commit(scheduleC, true);
            }
        }

        [Restores(GVL, ".ctor")]
        public static void GVL_Ctor(GlobalVars_Logic self) { }

        [Restores(GVL, "TriggerSpawnPlayer")]
        public static void TriggerSpawnPlayer(GlobalVars_Logic self, int a_actor)
        {
            LogicComponent logicC = new LogicComponent(0, a_actor, a_actor, self.SpawnPlayer);
            LogicSystem.Execute(a_actor, a_actor, logicC);
        }

        // Spawned actors of an AgendaEvent_Spawn with a CustomEnterLogic run that instead of the global SpawnIn group.
        [Restores(GVL, "TriggerSpawnIn")]
        public static void TriggerSpawnIn(GlobalVars_Logic self, int a_actor)
        {
            LogicGroup.VariableGroup group = self.SpawnIn;
            if (SpawnedActorComponent.Components.TryGet(a_actor, out SpawnedActorComponent spawnedC))
            {
                VariableGroupSO custom = spawnedC.SpawnSource is AgendaEvent_Spawn spawnEvent ? spawnEvent.CustomEnterLogic : null;
                if (custom != null) group = custom.VariableGroup;
            }
            LogicComponent logicC = new LogicComponent(0, a_actor, a_actor, group);
            int logicId = LogicSystem.Execute(a_actor, a_actor, logicC);
            SetScheduleLogic(a_actor, logicId);
        }

        [Restores(GVL, "TriggerSpawnOut")]
        public static void TriggerSpawnOut(GlobalVars_Logic self, int a_actor)
        {
            LogicComponent logicC = new LogicComponent(0, a_actor, a_actor, self.SpawnOut);
            int logicId = LogicSystem.Execute(a_actor, a_actor, logicC);
            SetScheduleLogic(a_actor, logicId);
        }

        [Restores(GVL, "TriggerProcessFeelings")]
        public static int TriggerProcessFeelings(GlobalVars_Logic self, int a_actor)
        {
            LogicComponent logicC = new LogicComponent(0, a_actor, a_actor, self.ProcessFeelings);
            int logicId = LogicSystem.Execute(a_actor, a_actor, logicC);
            SetScheduleLogic(a_actor, logicId);
            return logicId;
        }

        // Teleport next to the destination actor (the destination owns the logic). The pathable search result is ignored.
        [Restores(GVL, "TriggerTeleport")]
        public static void TriggerTeleport(GlobalVars_Logic self, int a_actor, int a_destination)
        {
            if (!LogicSystem.CanInterrupt(a_actor)) return;
            PositionModule.Component destC = PositionModule.Component.Components.Get(a_destination);
            ref LevelPosition destPos = ref PositionModule.Component.__f_m_levelPosition(ref destC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref destPos).LevelIndex];
            Type[] types = new Type[] { typeof(PropActorType) };
            grid.TryGetNearestPathablePos(destPos, out LevelPosition position, PathFilter.WALKABLE, a_destination, null, false, -1, false, types);
            LogicComponent logicC = new LogicComponent(0, a_destination, a_actor, self.Teleport);
            logicC.Blackboard.SetValue<LevelPosition>(TELEPORT_POSITION_GUID, position);
            int logicId = LogicSystem.Execute(a_destination, a_actor, logicC);
            SetScheduleLogic(a_actor, logicId);
        }

        [Restores(GVL, "TriggerTeleport")]
        public static bool TriggerTeleport(GlobalVars_Logic self, int a_actor, LevelPosition a_position)
        {
            if (!LogicSystem.CanInterrupt(a_actor)) return false;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref a_position).LevelIndex];
            if (!grid.TryGetNearestPathablePos(a_position, out LevelPosition position, PathFilter.WALKABLE, -1, null, false, -1, false, Array.Empty<Type>()))
                return false;
            LogicComponent logicC = new LogicComponent(0, a_actor, a_actor, self.Teleport);
            logicC.Blackboard.SetValue<LevelPosition>(TELEPORT_POSITION_GUID, position);
            int logicId = LogicSystem.Execute(a_actor, a_actor, logicC);
            SetScheduleLogic(a_actor, logicId);
            return true;
        }

        // Global actions and logic groups as ActionRefs (fields in native order). The VariableGroup overload of
        // ActionRef.FromGlobal is inlined natively.
        [Restores(GVL, "CacheLinks")]
        public static void CacheLinks(GlobalVars_Logic self, ref List<ActionRef> a_dataActionRefs)
        {
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.PickUpAction));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.Storage_Take));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.Storage_Place));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.Storage_Sort));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.ForageAction));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.LootAction));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.Courier_Collect));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.Courier_Deliver));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.Teleport));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.ProcessFeelings));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.LeaveTown));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.InitialTouristSpawn));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.SpawnPlayer));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.ManageAction));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.Maker_Place));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.Maker_Take));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.ActionStage_Join));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.ActionStage_Cancel));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.ActionStage_Begin));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.SpawnIn));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.SpawnOut));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.ItemHit));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.StinkGross));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.StinkVomit));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.CleanReaction));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.CollectTreasureAction));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.Garbird_Bins));
            a_dataActionRefs.Add(ActionRef.FromGlobal(self.Garbird_Scare));
        }

        // Leaf outside the pass areas (Core.Actors.Actions.ActionRef), restored for CacheLinks.
        [Restores("Core.Actors.Actions.ActionRef", "FromGlobal")]
        public static ActionRef ActionRef_FromGlobal(LogicGroup.VariableGroup a_variableGroup)
        {
            ActionRef actionRef = default;
            actionRef.Source = ActionRef.ESource.Global;
            ActionRef.__f_m_variableGroupId(ref actionRef) = a_variableGroup.GUID;
            return actionRef;
        }

        [Restores("Core.Actors.Actions.ActionRef", "FromGlobal")]
        public static ActionRef ActionRef_FromGlobal(ActionsModule.ActionDefinition a_def)
        {
            ActionRef actionRef = default;
            actionRef.Source = ActionRef.ESource.GlobalDef;
            ActionRef.__f_m_elementId(ref actionRef) = ActionsModule.ActionDefinition.__f_m_uid(a_def);
            actionRef.Permissions = a_def.Permissions;
            return actionRef;
        }

        // ================================================================ evaluated actions

        [Restores("Core.EvalActions.EvaluatedActionSO", ".ctor")]
        public static void EvaluatedActionSO_Ctor(EvaluatedActionSO self) { }

        [Restores("Core.EvalActions.EvaluatedActionSO", "Evaluate")]
        public static void EvaluatedActionSO_Evaluate(EvaluatedActionSO self, int a_target, float a_prevTime, float a_time)
        {
            EvaluatedAction[] actions = self.m_actions;
            foreach (EvaluatedAction action in actions) action.Evaluate(a_target, a_prevTime, a_time);
        }

        [Restores("Core.EvalActions.Actions.EvaluatedAction", ".ctor")]
        public static void EvaluatedAction_Ctor(EvaluatedAction self) { }

        [Restores("Core.EvalActions.Actions.EvaluatedAction_Curve", ".ctor")]
        public static void EvaluatedAction_Curve_Ctor(EvaluatedAction_Curve self) { }

        [Restores("Core.EvalActions.Actions.EvaluatedAction_Curve", "Evaluate")]
        public static void EvaluatedAction_Curve_Evaluate(EvaluatedAction_Curve self, int a_targetActor, float a_lastPercent, float a_currentPercent)
        {
            CurveSO curve = EvaluatedAction_Curve.__f_m_curve(self);
            float value = a_currentPercent;
            if (curve != null) value = curve.Evaluate(value);
            self.EvaluateInternal(a_targetActor, value);
        }

        [Restores("Core.EvalActions.Actions.EvaluatedAction_Trigger", ".ctor")]
        public static void EvaluatedAction_Trigger_Ctor(EvaluatedAction_Trigger self) { }

        // Fires once when the progress crosses the trigger time.
        [Restores("Core.EvalActions.Actions.EvaluatedAction_Trigger", "Evaluate")]
        public static void EvaluatedAction_Trigger_Evaluate(EvaluatedAction_Trigger self, int a_targetActor, float a_lastPercent, float a_currentPercent)
        {
            float trigger = EvaluatedAction_Trigger.__f_m_triggerTime(self);
            if (trigger > a_lastPercent && a_currentPercent >= trigger) self.EvaluateInternal(a_targetActor);
        }

        [Restores("Core.EvalActions.Actions.EvaluatedAction_SpawnerPosition", ".ctor")]
        public static void EvaluatedAction_SpawnerPosition_Ctor(EvaluatedAction_SpawnerPosition self) { }

        // Moves the spawner between the hub's in / dock / out points (each raised by its height) while it flies in or out.
        [Restores("Core.EvalActions.Actions.EvaluatedAction_SpawnerPosition", "EvaluateInternal")]
        public static void EvaluatedAction_SpawnerPosition_EvaluateInternal(EvaluatedAction_SpawnerPosition self, int a_targetActor, float a_result)
        {
            if (!SpawnerModule.Component.Components.TryGet(a_targetActor, out SpawnerModule.Component spawnerC)) return;
            if (!SpawnHubModule.Component.Components.TryGet(spawnerC.SpawnHubId, out SpawnHubModule.Component hubC)) return;
            PositionModule.Component posC = PositionModule.Component.Components.Get(spawnerC.SpawnHubId);
            ref LevelPosition lp = ref PositionModule.Component.__f_m_levelPosition(ref posC);
            // inlined LevelPosition.WorldPosition (read twice natively)
            Vector3 world = LevelPosition.__f_m_localOffsetRotation(ref lp) == 0
                ? LevelPosition.__bf_RawWorldPosition(ref lp)
                : LevelPosition.__bf_RotatedWorldPosition(ref lp);
            SpawnHubModule hub = hubC.Source;
            hub.SpawnInPosition.GetPositionAndHeading(spawnerC.SpawnHubId, out Vector3 inPos, out Quaternion heading);
            hub.LocalDockPosition.GetPositionAndHeading(spawnerC.SpawnHubId, out Vector3 dockPos, out heading);
            hub.SpawnOutPosition.GetPositionAndHeading(spawnerC.SpawnHubId, out Vector3 outPos, out heading);
            Vector3 from, to;
            if (spawnerC.State == SpawnerModule.Component.EState.In)
            {
                from = inPos + Vector3.up * hub.InHeight + world;
                to = dockPos + Vector3.up * hub.DockHeight + world;
            }
            else if (spawnerC.State == SpawnerModule.Component.EState.Out)
            {
                from = dockPos + Vector3.up * hub.DockHeight + world;
                to = outPos + Vector3.up * hub.OutHeight + world;
            }
            else return;
            Vector3 position = Vector3.Lerp(from, to, a_result);
            // inlined LevelPosition(Vector3, Level)
            LevelPosition target = new LevelPosition(position, LevelPosition.__f_m_level(ref lp));
            PositionModule.Component.SetPosition(a_targetActor, target, true, false, false);
        }

        // ================================================================ equation groups

        const string EQG = "Core.Equations.Elements.Groups.EquationGroup";

        [Restores(EQG, ".ctor")]
        public static void EquationGroup_Ctor(EquationGroup self)
        {
            EquationGroup.__f_m_elements(self) = new List<EquationElementBase>();
        }

        [Restores(EQG + "/WeightDef", ".ctor")]
        public static void WeightDef_Ctor(EquationGroup.WeightDef self) { }

        [Restores(EQG, "GetWeight")]
        public static float EquationGroup_GetWeight(EquationGroup self, UID a_uid)
        {
            foreach (EquationGroup.WeightDef weight in EquationGroup.__f_m_weights(self))
            {
                if (weight.Id == a_uid) return weight.Weight;
            }
            return 0f;
        }

        // Sets the element's weight and spreads the difference over the other weights.
        [Restores(EQG, "SetWeight")]
        public static bool EquationGroup_SetWeight(EquationGroup self, UID a_uid, float a_floatValue)
        {
            float delta = self.GetWeight(a_uid) - a_floatValue;
            if (delta == 0f) return false;
            List<EquationGroup.WeightDef> weights = EquationGroup.__f_m_weights(self);
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i].Id == a_uid) weights[i].Weight = a_floatValue;
            }
            self.SpreadWeight(delta, a_uid);
            return true;
        }

        [Restores(EQG, "SpreadWeight")]
        public static bool EquationGroup_SpreadWeight(EquationGroup self, float a_amount, UID a_ignore)
        {
            if (!EquationGroup.__f_m_autoProcess(self)) return false;
            List<int> indices = new List<int>();
            List<EquationGroup.WeightDef> weights = EquationGroup.__f_m_weights(self);
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i].Id == a_ignore) continue;
                if (weights[i].Weight == 0f) continue;
                indices.Add(i);
            }
            a_amount /= indices.Count;
            foreach (int index in indices) weights[index].Weight += a_amount;
            return indices.Count > 0;
        }

        [Restores(EQG, "GetOrCreateWeight")]
        public static EquationGroup.WeightDef EquationGroup_GetOrCreateWeight(EquationGroup self, UID a_uid, out bool a_isNew)
        {
            a_isNew = false;
            List<EquationGroup.WeightDef> weights = EquationGroup.__f_m_weights(self);
            foreach (EquationGroup.WeightDef weight in weights)
            {
                if (weight.Id == a_uid) return weight;
            }
            a_isNew = true;
            EquationGroup.WeightDef created = new EquationGroup.WeightDef();
            created.Id = a_uid;
            created.Weight = -1f;
            weights.Add(created);
            return created;
        }

        [Restores(EQG, "IndexOf")]
        public static int EquationGroup_IndexOf(EquationGroup self, INestedElement a_element)
        {
            List<EquationElementBase> elements = EquationGroup.__f_m_elements(self);
            for (int i = 0; i < elements.Count; i++)
            {
                if (EquationElementBase.__f_m_id(elements[i]) == ((IUIDSource)a_element).ID) return i;
            }
            return -1;
        }

        [Restores(EQG, "HasElement")]
        public static bool EquationGroup_HasElement(EquationGroup self, UID a_uid, out EquationElementBase a_element)
        {
            foreach (EquationElementBase element in EquationGroup.__f_m_elements(self))
            {
                if (EquationElementBase.__f_m_id(element) == a_uid)
                {
                    a_element = element;
                    return true;
                }
            }
            a_element = null;
            return false;
        }

        [Restores(EQG + "_Inline", ".ctor")]
        public static void EquationGroup_Inline_Ctor(EquationGroup_Inline self) { }

        // Weighted average of the non-ignored elements; the weight of ignored elements is shared out evenly.
        [Restores(EQG + "_Inline", "Evaluate")]
        public static float EquationGroup_Inline_Evaluate(EquationGroup_Inline self, ConditionElement.StateData a_stateData, bool a_debug)
        {
            List<EquationElementBase> elements = EquationGroup.__f_m_elements(self);
            float ignoredWeight = 0f;
            int ignored = 0;
            foreach (EquationElementBase element in elements)
            {
                if (!element.Ignored) continue;
                ignoredWeight += self.GetWeight(EquationElementBase.__f_m_id(element));
                ignored++;
            }
            if (elements.Count == ignored) return 0f;
            int active = elements.Count - ignored;
            ignoredWeight /= active;
            float result = 0f;
            foreach (EquationElementBase element in elements)
            {
                if (element.Ignored) continue;
                float weight = self.GetWeight(EquationElementBase.__f_m_id(element)) + ignoredWeight;
                result += element.Evaluate(a_stateData, a_debug) * weight;
            }
            return result / active;
        }

        [Restores(EQG + "_SO", ".ctor")]
        public static void EquationGroup_SO_Ctor(EquationGroup_SO self) { }

        [Restores(EQG + "_SO", "Evaluate")]
        public static float EquationGroup_SO_Evaluate(EquationGroup_SO self, ConditionElement.StateData a_stateData, bool a_debug)
        {
            return self.SO.Collection.Group.Evaluate(a_stateData, a_debug);
        }
    }
}
