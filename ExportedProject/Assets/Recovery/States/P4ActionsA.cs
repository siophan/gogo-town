using System;
using System.Reflection;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Positions;
using Core.Actors.Actions.Positions.Queue;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Actions.Scheduling.Modules;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Calendar;
using Core.Common;
using Core.Common.UIDValidation;
using Core.Managers.Common;
using Core.Serialization;
using Core.UI.Menus.Storage;
using Core.Utils;
using Unity.Profiling;

namespace GGT.Recovery.States {
    // Core.Actors.Actions.*: leftovers of the action / schedule area (small bodies, value-type equality, save code),
    // translated from native code (ISIL + objdump).
    public static class P4ActionsA {
        const string ARCH = "Core.Actors.Actions.ActionArchetype";
        const string ARCH_DEF = "Core.Actors.Actions.ActionArchetype/Def";
        const string ARCH_STORAGE = "Core.Actors.Actions.ActionArchetype_StorageMenu";
        const string ADEF = "Core.Actors.Actions.ActionDef";
        const string AREF = "Core.Actors.Actions.ActionRef";
        const string GV_ACTIONS = "Core.Actors.Actions.GlobalVars_Actions";
        const string APRD_DATA = "Core.Actors.Actions.Positions.ActionPositionRuntimeData/Data";
        const string APRD_MAP = "Core.Actors.Actions.Positions.ActionPositionRuntimeData/Map";
        const string AHELPER = "Core.Actors.Actions.ActionsHelper";
        const string APMAP = "Core.Actors.Actions.Positions.ActionPositionMap";
        const string APOS = "Core.Actors.Actions.Positions.ActivePosition";
        const string AQUEUE = "Core.Actors.Actions.Positions.Queue.ActiveQueue";
        const string PA = "Core.Actors.Actions.PotentialAction";
        const string PAC = "Core.Actors.Actions.PotentialAction/Collection";
        const string SMM = "Core.Actors.Actions.Scheduling.Modules.ScheduleManagerModule";
        const string SPSM_INST = "Core.Actors.Actions.Scheduling.SimplePermissionScheduleManager/Instance";
        const string SERACT = "Core.Actors.Actions.SerializedAction";
        const string TRIG = "Core.Actors.Actions.Positions.TriggerPosition";

        // native: the override boxes `this` and tail-calls the internal System.ValueType.DefaultEquals(object, object)
        static MethodInfo s_defaultEquals;
        static bool ValueTypeDefaultEquals(object a_boxedSelf, object a_obj) {
            if (s_defaultEquals == null)
                s_defaultEquals = typeof(ValueType).GetMethod("DefaultEquals", BindingFlags.NonPublic | BindingFlags.Static);
            return (bool)s_defaultEquals.Invoke(null, new object[] { a_boxedSelf, a_obj });
        }

        // ================================================================ ActionArchetype (+Def, _StorageMenu)

        [Restores(ARCH, "ShowSelfActionOnTarget")]
        public static bool ActionArchetype_ShowSelfActionOnTarget(ActionArchetype self, int a_target, int a_agent) => false;

        [Restores(ARCH_STORAGE, "ShowSelfActionOnTarget")]
        public static bool ActionArchetypeStorageMenu_ShowSelfActionOnTarget(ActionArchetype_StorageMenu self, int a_target, int a_agent) =>
            UIMenu_Storage.CanManage(a_target, a_agent, out _);

        // native (the instantiation in the type's dump, T = an int-sized value): the override value wins only when both
        // the Def override and the value override are switched on.
        [Restores(ARCH_DEF, "GetValue")]
        public static T ActionArchetypeDef_GetValue<T>(OverrideValue<ActionArchetype.Def> a_override, OverrideValue<T> a_overrideValue,
            OverrideValue<T> a_sourceValue) {
            if (a_override.Override && a_overrideValue.Override) return OverrideValue<T>.__f_m_value(ref a_overrideValue);
            return OverrideValue<T>.__f_m_value(ref a_sourceValue);
        }

        [Restores(ARCH_DEF, "Equals")]
        public static bool ActionArchetypeDef_Equals(ref ActionArchetype.Def self, object obj) =>
            ValueTypeDefaultEquals(self, obj); // approx: internal ValueType.DefaultEquals called by reflection

        [Restores(ARCH_DEF, "GetHashCode")]
        public static int ActionArchetypeDef_GetHashCode(ref ActionArchetype.Def self) =>
            HashCode.Combine(self.Action, self.InputType, self.Label);

        // ================================================================ ActionDef (IUIDValidator)

        [Restores(ADEF, "UIDSourceCount")]
        public static int ActionDef_UIDSourceCount(ActionDef self, int a_validatorIndex) => self.Logic.Length;

        [Restores(ADEF, "GetUIDSourceAt")]
        public static IUIDSource ActionDef_GetUIDSourceAt(ActionDef self, int a_validatorIndex, int a_index) => self.Logic[a_index];

        [Restores(ADEF, "SetUIDSourceAt")]
        public static void ActionDef_SetUIDSourceAt(ActionDef self, int a_validatorIndex, int a_index, UID a_uid) {
            ActionDef.ActionLogic.__f_m_id(self.Logic[a_index]) = a_uid;
        }

        // ================================================================ ActionRef

        [Restores(AREF, "Equals")]
        public static bool ActionRef_Equals(ref ActionRef self, object obj) {
            if (obj is ActionRef other) return self.Equals(other);
            return false;
        }

        [Restores(AREF, "GetHashCode")]
        public static int ActionRef_GetHashCode(ref ActionRef self) =>
            HashCode.Combine((int)self.Source, ActionRef.__f_m_sourceId(ref self), ActionRef.__f_m_elementId(ref self), ActionRef.__f_m_variableGroupId(ref self));

        [Restores(AREF, "Equals")]
        public static bool ActionRef_Equals(ref ActionRef self, ActionRef a_ref) {
            if (a_ref.Source != self.Source) return false;
            switch (self.Source) {
                case ActionRef.ESource.ActionsModule:
                case ActionRef.ESource.ActionDef:
                case ActionRef.ESource.ActivatedMap:
                    if (!(ActionRef.__f_m_sourceId(ref self) == ActionRef.__f_m_sourceId(ref a_ref))) return false;
                    return ActionRef.__f_m_elementId(ref self) == ActionRef.__f_m_elementId(ref a_ref);
                case ActionRef.ESource.GlobalDef:
                    return ActionRef.__f_m_elementId(ref self) == ActionRef.__f_m_elementId(ref a_ref);
                case ActionRef.ESource.Global:
                    return ActionRef.__f_m_variableGroupId(ref self) == ActionRef.__f_m_variableGroupId(ref a_ref);
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(AREF, "FromActionDef")]
        public static ActionRef ActionRef_FromActionDef(ActionDef a_def, ActionDef.ActionLogic a_logic) {
            ActionRef result = default;
            result.Source = ActionRef.ESource.ActionDef;
            ActionRef.__f_m_sourceId(ref result) = a_def.GUID;
            ActionRef.__f_m_elementId(ref result) = ActionDef.ActionLogic.__f_m_id(a_logic);
            result.Permissions = a_logic.Permissions;
            return result;
        }

        [Restores(AREF, "FromActionsModule")]
        public static ActionRef ActionRef_FromActionsModule(ActorType a_type, ActionsModule.ActionDefinition a_def) {
            ActionRef result = default; // Source stays ESource.ActionsModule (0)
            ActionRef.__f_m_sourceId(ref result) = a_type.GUID;
            ActionRef.__f_m_elementId(ref result) = ActionsModule.ActionDefinition.__f_m_uid(a_def);
            result.Permissions = a_def.Permissions;
            return result;
        }

        [Restores(AREF, "FromActivatedMap")]
        public static ActionRef ActionRef_FromActivatedMap(ActorType a_type, ActionMap_Activated a_activatedMap) {
            ActionRef result = default;
            result.Source = ActionRef.ESource.ActivatedMap;
            ActionRef.__f_m_sourceId(ref result) = a_type.GUID;
            ActionRef.__f_m_elementId(ref result) = ActionsModule.ActionDefinition.__f_m_uid(a_activatedMap.m_activationLogic);
            result.Permissions = a_activatedMap.m_activationLogic.Permissions;
            return result;
        }

        // ================================================================ GlobalVars_Actions

        [Restores(GV_ACTIONS, ".ctor")]
        public static void GlobalVarsActions_Ctor(GlobalVars_Actions self) {
            self.MaxDistance = 2f;
            self.DistanceMultiplier = 2f;
            self.DefaultMinDistance = 0.1f;
            self.DeleteBuildingCostReturnPercentage = 1f;
            self.DeleteTerrainCostReturnPercentage = 0.5f;
        }

        // ================================================================ profiler markers

        [Restores(APRD_DATA, ".cctor")]
        public static void ActionPositionRuntimeDataData_Cctor() {
            ActionPositionRuntimeData.Data.__f_s_profiler() = new ProfilerMarker("ActionPositionRuntimeData.Regenerate");
        }

        [Restores(AHELPER, ".cctor")]
        public static void ActionsHelper_Cctor() {
            ActionsHelper.__f_s_alertMarker() = new ProfilerMarker("AddAlerts");
        }

        // ================================================================ empty native bodies

        [Restores(APRD_MAP, "Refresh")]
        public static void ActionPositionRuntimeDataMap_Refresh(ActionPositionRuntimeData.Map self, ref ActionsModule.Component a_component,
            ActionsModule a_source) { }

        [Restores(APRD_MAP, "RefreshQueue")]
        public static void ActionPositionRuntimeDataMap_RefreshQueue(ActionPositionRuntimeData.Map self, ref ActionsModule.Component a_component,
            ActionsModule a_source, ref ActiveQueue a_activeQueue) { }

        [Restores(APMAP, "SetDefaultValues")]
        public static void ActionPositionMap_SetDefaultValues(ref ActionPositionMap self) { }

        [Restores(APOS, "SetDefaultValues")]
        public static void ActivePosition_SetDefaultValues(ref ActivePosition self) { }

        [Restores(AQUEUE, "SetDefaultValues")]
        public static void ActiveQueue_SetDefaultValues(ref ActiveQueue self) { }

        [Restores(SERACT, "SetDefaultValues")]
        public static void SerializedAction_SetDefaultValues(ref SerializedAction self) { }

        [Restores(PA, "Pool_OnGet")]
        public static void PotentialAction_Pool_OnGet(PotentialAction a_potentialAction) { }

        [Restores(PA, "Pool_OnDestroy")]
        public static void PotentialAction_Pool_OnDestroy(PotentialAction a_potentialAction) { }

        [Restores(PAC, "Pool_OnGet")]
        public static void PotentialActionCollection_Pool_OnGet(PotentialAction.Collection a_collection) { }

        [Restores(PAC, "Pool_OnDestroy")]
        public static void PotentialActionCollection_Pool_OnDestroy(PotentialAction.Collection a_collection) { }

        [Restores(PAC, "get_IsReadOnly")]
        public static bool PotentialActionCollection_get_IsReadOnly(PotentialAction.Collection self) => false;

        [Restores(SPSM_INST, "OnCreatedInternal")]
        public static void SimplePermissionInstance_OnCreatedInternal(SimplePermissionScheduleManager.Instance self) { }

        [Restores(SPSM_INST, "OnDisposeInternal")]
        public static void SimplePermissionInstance_OnDisposeInternal(SimplePermissionScheduleManager.Instance self) { }

        [Restores(SPSM_INST, "Tick")]
        public static void SimplePermissionInstance_Tick(SimplePermissionScheduleManager.Instance self, TimeManager.LocalTimeTicker a_time) { }

        // ================================================================ ScheduleManagerModule (virtual defaults)

        [Restores(SMM, "TryGetAction")]
        public static bool ScheduleManagerModule_TryGetAction(ScheduleManagerModule self, IScheduleManagerInstance a_instance, bool a_isRepeat,
            int a_actorId, CalendarTime a_time, ref ScheduleModule.Component a_scheduleC, ref ActionMapModule.Component a_actionMapC) => false;

        [Restores(SMM, "TryGetActionForItem")]
        public static bool ScheduleManagerModule_TryGetActionForItem(ScheduleManagerModule self, IScheduleManagerInstance a_instance,
            ItemActorType a_item, int a_actorId, CalendarTime a_time, bool a_isMakerIngredient, ref ScheduleModule.Component a_scheduleC,
            ref ActionMapModule.Component a_actionMapC) => false;

        // ================================================================ SerializedAction (save data)

        [Restores(SERACT, "Serialize")]
        public static void SerializedAction_Serialize(ref SerializedAction self, Serializer a_serializer) {
            a_serializer.SerializeStruct(ref self); // approx: inlined SerializationExtensions.SerializeStruct
        }

        // CanRepeat is not saved.
        [Restores(SERACT, "SerializeChild")]
        public static void SerializedAction_SerializeChild(ref SerializedAction self, Serializer a_serializer) {
            self.VariableGroupUID.AddSerialize(a_serializer, 14);
            a_serializer.AddInt(14, ref self.SourceGUID, 0);
            a_serializer.AddInt(14, ref self.OwnerId, 0);
            a_serializer.AddInt(14, ref self.AgentId, 0);
            a_serializer.AddSO(14, ref self.Archetype, null);
        }

        // ================================================================ TriggerPosition

        [Restores(TRIG, "Equals")]
        public static bool TriggerPosition_Equals(ref TriggerPosition self, object obj) =>
            ValueTypeDefaultEquals(self, obj); // approx: internal ValueType.DefaultEquals called by reflection

        // UI offsets, MinDistanceOverride and IgnorePlayerFacing take no part.
        [Restores(TRIG, "Equals")]
        public static bool TriggerPosition_Equals(ref TriggerPosition self, TriggerPosition other) {
            if (!self.TriggerAngle.Equals(other.TriggerAngle)) return false;
            if (!self.TriggerDistance.Equals(other.TriggerDistance)) return false;
            if (TriggerPosition.__f_m_positionType(ref self) != TriggerPosition.__f_m_positionType(ref other)) return false;
            // inlined Vector2.Equals(Vector2): exact component compares
            if (!(TriggerPosition.__f_LocalTriggerPosition(ref self).x == TriggerPosition.__f_LocalTriggerPosition(ref other).x)) return false;
            if (!(TriggerPosition.__f_LocalTriggerPosition(ref self).y == TriggerPosition.__f_LocalTriggerPosition(ref other).y)) return false;
            if (!(self.TriggerHeading.x == other.TriggerHeading.x)) return false;
            if (!(self.TriggerHeading.y == other.TriggerHeading.y)) return false;
            return true;
        }

        [Restores(TRIG, "GetHashCode")]
        public static int TriggerPosition_GetHashCode(ref TriggerPosition self) =>
            HashCode.Combine(self.TriggerAngle, self.TriggerDistance, TriggerPosition.__f_m_positionType(ref self), TriggerPosition.__f_LocalTriggerPosition(ref self), self.TriggerHeading);

        [Restores(TRIG, "ToString")]
        public static string TriggerPosition_ToString(ref TriggerPosition self) =>
            string.Format("{0}: {1} @ {2}", TriggerPosition.__f_m_positionType(ref self), self.TriggerAngle.Name, self.TriggerDistance.Name);
    }
}
