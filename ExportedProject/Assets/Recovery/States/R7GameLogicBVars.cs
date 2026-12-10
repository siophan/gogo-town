using Core.Achievements;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Events;
using Core.Actors.Modules;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Calendar.Agenda;
using Core.Common;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Serialization;
using Core.Stats;
using UnityEngine;
using R7_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.GameLogic.Variables.Types.* (round 7, gamelogicB): GetExposed / GetInstance, the Instance / Ref / Exposed nested
    // types. GetExposed natively copies the guid (8 bytes: guid + zero padding into guid + m_type) and the value into a new
    // Exposed. The placeholder Instance / Ref constructors chain to their base constructor with default arguments, so the
    // helpers below redo the base-class field writes with the real arguments.
    public static class R7GameLogicBVars {
        const string NS = "Core.GameLogic.Variables.Types.";

        static void InitExposed<T>(ExposedVariable<T> a_exposed, Variable<T> a_variable) {
            ExposedVariable.__f_m_guid(a_exposed) = Variable.__f_m_guid(a_variable);
            ExposedVariable<T>.__f_m_value(a_exposed) = Variable<T>.__f_m_value(a_variable);
        }

        static void InitRef<T>(VariableRef<T> a_ref, int a_guid, T a_value) {
            VariableRef.__f_m_guid(a_ref) = a_guid;
            VariableRef<T>.__f_m_value(a_ref) = a_value;
        }

        static void InitInstance<T>(VariableInstance<T> a_instance, Variable<T> a_variable, T a_value) {
            VariableInstance<T>.__f_m_variable(a_instance) = a_variable;
            VariableInstance<T>.__f_m_value(a_instance) = a_value;
        }

        // ================= VariableSO<TSO> / VariableActorComponent<TComponent, TData> (generic bases) =================

        [Restores(NS + "VariableSO`1", "GetInstance")]
        public static IVariableInstance VariableSO_GetInstance<TSO>(VariableSO<TSO> self) where TSO : ScriptableObjectWithGUID =>
            new VariableSO<TSO>.Instance(self, Variable<TSO>.__f_m_value(self));

        [Restores(NS + "VariableSO`1/Instance", ".ctor")]
        public static void VariableSOInstance_Ctor<TSO>(VariableSO<TSO>.Instance self, Variable<TSO> a_variable, TSO a_value)
            where TSO : ScriptableObjectWithGUID => InitInstance(self, a_variable, a_value);

        [Restores(NS + "VariableSO`1/Instance", "Serialize")]
        public static void VariableSOInstance_Serialize<TSO>(VariableSO<TSO>.Instance self, Serializer a_serializer)
            where TSO : ScriptableObjectWithGUID => a_serializer.SerializeClass(self);

        [Restores(NS + "VariableSO`1/Instance", "SerializeChild")]
        public static void VariableSOInstance_SerializeChild<TSO>(VariableSO<TSO>.Instance self, Serializer a_serializer)
            where TSO : ScriptableObjectWithGUID => a_serializer.AddSO(14, ref VariableInstance<TSO>.__f_m_value(self), null);

        [Restores(NS + "VariableActorComponent`2/Instance", "Serialize")]
        public static void VariableActorComponentInstance_Serialize<TComponent, TData>(VariableActorComponent<TComponent, TData>.Instance self,
            Serializer a_serializer) where TComponent : IActorComponent, new() where TData : ActorComponentGroup<TComponent> =>
            a_serializer.SerializeClass(self);

        // Saves the actor id; on read the component copy is refreshed from that actor.
        [Restores(NS + "VariableActorComponent`2/Instance", "SerializeChild")]
        public static void VariableActorComponentInstance_SerializeChild<TComponent, TData>(VariableActorComponent<TComponent, TData>.Instance self,
            Serializer a_serializer) where TComponent : IActorComponent, new() where TData : ActorComponentGroup<TComponent> {
            TData group = VariableInstance<TData>.__f_m_value(self);
            a_serializer.AddInt(14, ref group.Actor, 0);
            if (Serializer.__f_m_isReading(a_serializer)) group.Refresh(); // ActorComponentGroup<T>.Refresh, inlined in native
        }

        // ================= VariableBool =================

        [Restores(NS + "VariableBool", "GetExposed")]
        public static ExposedVariable VariableBool_GetExposed(VariableBool self) {
            var exposed = new VariableBool.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(NS + "VariableBool", "GetInstance")]
        public static IVariableInstance VariableBool_GetInstance(VariableBool self) => new VariableBool.Instance(self, Variable<bool>.__f_m_value(self));

        [Restores(NS + "VariableBool", ".ctor")]
        public static void VariableBool_Ctor(VariableBool self) { }

        [Restores(NS + "VariableBool/Exposed", ".ctor")]
        public static void VariableBoolExposed_Ctor(VariableBool.Exposed self) { }

        [Restores(NS + "VariableBool/Instance", ".ctor")]
        public static void VariableBoolInstance_Ctor(VariableBool.Instance self, Variable<bool> a_variable, bool a_value) =>
            InitInstance(self, a_variable, a_value);

        [Restores(NS + "VariableBool/Instance", "Serialize")]
        public static void VariableBoolInstance_Serialize(VariableBool.Instance self, Serializer a_serializer) => a_serializer.SerializeClass(self);

        [Restores(NS + "VariableBool/Instance", "SerializeChild")]
        public static void VariableBoolInstance_SerializeChild(VariableBool.Instance self, Serializer a_serializer) =>
            a_serializer.AddBool(14, ref VariableInstance<bool>.__f_m_value(self), false);

        [Restores(NS + "VariableBool/Ref", ".ctor")]
        public static void VariableBoolRef_Ctor(VariableBool.Ref self) { }

        [Restores(NS + "VariableBool/Ref", ".ctor")]
        public static void VariableBoolRef_Ctor(VariableBool.Ref self, int a_guid, bool a_value) => InitRef(self, a_guid, a_value);

        // ================= VariableFloat =================

        [Restores(NS + "VariableFloat", "GetExposed")]
        public static ExposedVariable VariableFloat_GetExposed(VariableFloat self) {
            var exposed = new VariableFloat.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(NS + "VariableFloat", "GetInstance")]
        public static IVariableInstance VariableFloat_GetInstance(VariableFloat self) =>
            new VariableFloat.Instance(self, Variable<float>.__f_m_value(self));

        [Restores(NS + "VariableFloat", ".ctor")]
        public static void VariableFloat_Ctor(VariableFloat self) { }

        [Restores(NS + "VariableFloat/Exposed", ".ctor")]
        public static void VariableFloatExposed_Ctor(VariableFloat.Exposed self) { }

        [Restores(NS + "VariableFloat/Instance", ".ctor")]
        public static void VariableFloatInstance_Ctor(VariableFloat.Instance self, Variable<float> a_variable, float a_value) =>
            InitInstance(self, a_variable, a_value);

        [Restores(NS + "VariableFloat/Instance", "Serialize")]
        public static void VariableFloatInstance_Serialize(VariableFloat.Instance self, Serializer a_serializer) => a_serializer.SerializeClass(self);

        [Restores(NS + "VariableFloat/Instance", "SerializeChild")]
        public static void VariableFloatInstance_SerializeChild(VariableFloat.Instance self, Serializer a_serializer) =>
            a_serializer.AddFloat(14, ref VariableInstance<float>.__f_m_value(self), 0f);

        [Restores(NS + "VariableFloat/Ref", ".ctor")]
        public static void VariableFloatRef_Ctor(VariableFloat.Ref self) { }

        [Restores(NS + "VariableFloat/Ref", ".ctor")]
        public static void VariableFloatRef_Ctor(VariableFloat.Ref self, int a_guid, float a_value) => InitRef(self, a_guid, a_value);

        // ================= VariableVector3 =================

        [Restores(NS + "VariableVector3", "GetExposed")]
        public static ExposedVariable VariableVector3_GetExposed(VariableVector3 self) {
            var exposed = new VariableVector3.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(NS + "VariableVector3", "GetInstance")]
        public static IVariableInstance VariableVector3_GetInstance(VariableVector3 self) =>
            new VariableVector3.Instance(self, Variable<Vector3>.__f_m_value(self));

        [Restores(NS + "VariableVector3", ".ctor")]
        public static void VariableVector3_Ctor(VariableVector3 self) { }

        [Restores(NS + "VariableVector3/Exposed", ".ctor")]
        public static void VariableVector3Exposed_Ctor(VariableVector3.Exposed self) { }

        [Restores(NS + "VariableVector3/Instance", ".ctor")]
        public static void VariableVector3Instance_Ctor(VariableVector3.Instance self, Variable<Vector3> a_variable, Vector3 a_value) =>
            InitInstance(self, a_variable, a_value);

        [Restores(NS + "VariableVector3/Instance", "Serialize")]
        public static void VariableVector3Instance_Serialize(VariableVector3.Instance self, Serializer a_serializer) =>
            a_serializer.SerializeClass(self);

        // Serializer.AddVec3 (x, y, z as internal floats, default Vector3.zero), inlined in native.
        [Restores(NS + "VariableVector3/Instance", "SerializeChild")]
        public static void VariableVector3Instance_SerializeChild(VariableVector3.Instance self, Serializer a_serializer) =>
            a_serializer.AddVec3(14, ref VariableInstance<Vector3>.__f_m_value(self), Vector3.zero);

        [Restores(NS + "VariableVector3/Ref", ".ctor")]
        public static void VariableVector3Ref_Ctor(VariableVector3.Ref self) { }

        [Restores(NS + "VariableVector3/Ref", ".ctor")]
        public static void VariableVector3Ref_Ctor(VariableVector3.Ref self, int a_guid, Vector3 a_value) => InitRef(self, a_guid, a_value);

        // ================= VariableAgendaEvent =================

        [Restores(NS + "VariableAgendaEvent", "GetExposed")]
        public static ExposedVariable VariableAgendaEvent_GetExposed(VariableAgendaEvent self) {
            var exposed = new VariableAgendaEvent.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(NS + "VariableAgendaEvent", "GetInstance")]
        public static IVariableInstance VariableAgendaEvent_GetInstance(VariableAgendaEvent self) =>
            new VariableAgendaEvent.Instance(self, Variable<AgendaSO.EventRuleRef>.__f_m_value(self));

        [Restores(NS + "VariableAgendaEvent", ".ctor")]
        public static void VariableAgendaEvent_Ctor(VariableAgendaEvent self) { }

        [Restores(NS + "VariableAgendaEvent/Exposed", ".ctor")]
        public static void VariableAgendaEventExposed_Ctor(VariableAgendaEvent.Exposed self) { }

        [Restores(NS + "VariableAgendaEvent/Instance", ".ctor")]
        public static void VariableAgendaEventInstance_Ctor(VariableAgendaEvent.Instance self, Variable<AgendaSO.EventRuleRef> a_variable,
            AgendaSO.EventRuleRef a_value) => InitInstance(self, a_variable, a_value);

        [Restores(NS + "VariableAgendaEvent/Instance", "Serialize")]
        public static void VariableAgendaEventInstance_Serialize(VariableAgendaEvent.Instance self, Serializer a_serializer) =>
            a_serializer.SerializeClass(self);

        [Restores(NS + "VariableAgendaEvent/Instance", "SerializeChild")]
        public static void VariableAgendaEventInstance_SerializeChild(VariableAgendaEvent.Instance self, Serializer a_serializer) =>
            VariableInstance<AgendaSO.EventRuleRef>.__f_m_value(self).Id.AddSerialize(a_serializer, 14);

        [Restores(NS + "VariableAgendaEvent/Ref", ".ctor")]
        public static void VariableAgendaEventRef_Ctor(VariableAgendaEvent.Ref self) { }

        [Restores(NS + "VariableAgendaEvent/Ref", ".ctor")]
        public static void VariableAgendaEventRef_Ctor(VariableAgendaEvent.Ref self, int a_guid, AgendaSO.EventRuleRef a_value) =>
            InitRef(self, a_guid, a_value);

        // ================= SO valued variables =================

        // ---- VariableAchievementStatType (AchievementSO) ----
        [Restores(NS + "VariableAchievementStatType", "GetExposed")]
        public static ExposedVariable VariableAchievementStatType_GetExposed(VariableAchievementStatType self) {
            var exposed = new VariableAchievementStatType.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(NS + "VariableAchievementStatType", ".ctor")]
        public static void VariableAchievementStatType_Ctor(VariableAchievementStatType self) { }

        [Restores(NS + "VariableAchievementStatType/Exposed", ".ctor")]
        public static void VariableAchievementStatTypeExposed_Ctor(VariableAchievementStatType.Exposed self) { }

        [Restores(NS + "VariableAchievementStatType/Ref", ".ctor")]
        public static void VariableAchievementStatTypeRef_Ctor(VariableAchievementStatType.Ref self) { }

        [Restores(NS + "VariableAchievementStatType/Ref", ".ctor")]
        public static void VariableAchievementStatTypeRef_Ctor(VariableAchievementStatType.Ref self, int a_guid, AchievementSO a_value) =>
            InitRef(self, a_guid, a_value);

        // ---- VariableAchievementStatUnlockType (AchievementStatSO) ----
        [Restores(NS + "VariableAchievementStatUnlockType", "GetExposed")]
        public static ExposedVariable VariableAchievementStatUnlockType_GetExposed(VariableAchievementStatUnlockType self) {
            var exposed = new VariableAchievementStatUnlockType.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(NS + "VariableAchievementStatUnlockType", ".ctor")]
        public static void VariableAchievementStatUnlockType_Ctor(VariableAchievementStatUnlockType self) { }

        [Restores(NS + "VariableAchievementStatUnlockType/Exposed", ".ctor")]
        public static void VariableAchievementStatUnlockTypeExposed_Ctor(VariableAchievementStatUnlockType.Exposed self) { }

        [Restores(NS + "VariableAchievementStatUnlockType/Ref", ".ctor")]
        public static void VariableAchievementStatUnlockTypeRef_Ctor(VariableAchievementStatUnlockType.Ref self) { }

        [Restores(NS + "VariableAchievementStatUnlockType/Ref", ".ctor")]
        public static void VariableAchievementStatUnlockTypeRef_Ctor(VariableAchievementStatUnlockType.Ref self, int a_guid,
            AchievementStatSO a_value) => InitRef(self, a_guid, a_value);

        // ---- VariableActorEventProxy ----
        [Restores(NS + "VariableActorEventProxy", "GetExposed")]
        public static ExposedVariable VariableActorEventProxy_GetExposed(VariableActorEventProxy self) {
            var exposed = new VariableActorEventProxy.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(NS + "VariableActorEventProxy", ".ctor")]
        public static void VariableActorEventProxy_Ctor(VariableActorEventProxy self) { }

        [Restores(NS + "VariableActorEventProxy/Exposed", ".ctor")]
        public static void VariableActorEventProxyExposed_Ctor(VariableActorEventProxy.Exposed self) { }

        [Restores(NS + "VariableActorEventProxy/Ref", ".ctor")]
        public static void VariableActorEventProxyRef_Ctor(VariableActorEventProxy.Ref self) { }

        [Restores(NS + "VariableActorEventProxy/Ref", ".ctor")]
        public static void VariableActorEventProxyRef_Ctor(VariableActorEventProxy.Ref self, int a_guid, ActorEventProxy a_value) =>
            InitRef(self, a_guid, a_value);

        // ---- VariableActorEventSO ----
        [Restores(NS + "VariableActorEventSO", "GetExposed")]
        public static ExposedVariable VariableActorEventSO_GetExposed(VariableActorEventSO self) {
            var exposed = new VariableActorEventSO.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(NS + "VariableActorEventSO", ".ctor")]
        public static void VariableActorEventSO_Ctor(VariableActorEventSO self) { }

        [Restores(NS + "VariableActorEventSO/Exposed", ".ctor")]
        public static void VariableActorEventSOExposed_Ctor(VariableActorEventSO.Exposed self) { }

        [Restores(NS + "VariableActorEventSO/Ref", ".ctor")]
        public static void VariableActorEventSORef_Ctor(VariableActorEventSO.Ref self) { }

        [Restores(NS + "VariableActorEventSO/Ref", ".ctor")]
        public static void VariableActorEventSORef_Ctor(VariableActorEventSO.Ref self, int a_guid, ActorEventSO a_value) =>
            InitRef(self, a_guid, a_value);

        // ---- VariableActorType ----
        [Restores(NS + "VariableActorType", "GetExposed")]
        public static ExposedVariable VariableActorType_GetExposed(VariableActorType self) {
            var exposed = new VariableActorType.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(NS + "VariableActorType", ".ctor")]
        public static void VariableActorType_Ctor(VariableActorType self) { }

        [Restores(NS + "VariableActorType/Exposed", ".ctor")]
        public static void VariableActorTypeExposed_Ctor(VariableActorType.Exposed self) { }

        [Restores(NS + "VariableActorType/Ref", ".ctor")]
        public static void VariableActorTypeRef_Ctor(VariableActorType.Ref self) { }

        [Restores(NS + "VariableActorType/Ref", ".ctor")]
        public static void VariableActorTypeRef_Ctor(VariableActorType.Ref self, int a_guid, ActorType a_value) => InitRef(self, a_guid, a_value);

        // ---- VariableItemActorType (GetExposed / .ctor restored earlier) ----
        [Restores(NS + "VariableItemActorType/Exposed", ".ctor")]
        public static void VariableItemActorTypeExposed_Ctor(VariableItemActorType.Exposed self) { }

        [Restores(NS + "VariableItemActorType/Ref", ".ctor")]
        public static void VariableItemActorTypeRef_Ctor(VariableItemActorType.Ref self) { }

        [Restores(NS + "VariableItemActorType/Ref", ".ctor")]
        public static void VariableItemActorTypeRef_Ctor(VariableItemActorType.Ref self, int a_guid, ItemActorType a_value) =>
            InitRef(self, a_guid, a_value);

        // ---- VariableScheduleGoal ----
        [Restores(NS + "VariableScheduleGoal", "GetExposed")]
        public static ExposedVariable VariableScheduleGoal_GetExposed(VariableScheduleGoal self) {
            var exposed = new VariableScheduleGoal.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(NS + "VariableScheduleGoal", ".ctor")]
        public static void VariableScheduleGoal_Ctor(VariableScheduleGoal self) { }

        [Restores(NS + "VariableScheduleGoal/Exposed", ".ctor")]
        public static void VariableScheduleGoalExposed_Ctor(VariableScheduleGoal.Exposed self) { }

        [Restores(NS + "VariableScheduleGoal/Ref", ".ctor")]
        public static void VariableScheduleGoalRef_Ctor(VariableScheduleGoal.Ref self) { }

        [Restores(NS + "VariableScheduleGoal/Ref", ".ctor")]
        public static void VariableScheduleGoalRef_Ctor(VariableScheduleGoal.Ref self, int a_guid, ScheduleGoal a_value) =>
            InitRef(self, a_guid, a_value);

        // ---- VariableStatType ----
        [Restores(NS + "VariableStatType", "GetExposed")]
        public static ExposedVariable VariableStatType_GetExposed(VariableStatType self) {
            var exposed = new VariableStatType.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(NS + "VariableStatType", ".ctor")]
        public static void VariableStatType_Ctor(VariableStatType self) { }

        [Restores(NS + "VariableStatType/Exposed", ".ctor")]
        public static void VariableStatTypeExposed_Ctor(VariableStatType.Exposed self) { }

        [Restores(NS + "VariableStatType/Ref", ".ctor")]
        public static void VariableStatTypeRef_Ctor(VariableStatType.Ref self) { }

        [Restores(NS + "VariableStatType/Ref", ".ctor")]
        public static void VariableStatTypeRef_Ctor(VariableStatType.Ref self, int a_guid, StatType a_value) => InitRef(self, a_guid, a_value);

        // ================= component valued variables =================

        // ---- VariableActorComponent (ActorComponent) ----
        [Restores(NS + "VariableActorComponent", "GetExposed")]
        public static ExposedVariable VariableActorComponent_GetExposed(VariableActorComponent self) {
            var exposed = new VariableActorComponent.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(NS + "VariableActorComponent", ".ctor")]
        public static void VariableActorComponent_Ctor(VariableActorComponent self) { }

        [Restores(NS + "VariableActorComponent/Exposed", ".ctor")]
        public static void VariableActorComponentExposed_Ctor(VariableActorComponent.Exposed self) { }

        [Restores(NS + "VariableActorComponent/Ref", ".ctor")]
        public static void VariableActorComponentRef_Ctor(VariableActorComponent.Ref self) { }

        [Restores(NS + "VariableActorComponent/Ref", ".ctor")]
        public static void VariableActorComponentRef_Ctor(VariableActorComponent.Ref self, int a_guid, ActorComponentGroup<ActorComponent> a_value) =>
            InitRef(self, a_guid, a_value);

        // ---- VariableGrowComponent (GrowModule.Component) ----
        [Restores(NS + "VariableGrowComponent", "GetExposed")]
        public static ExposedVariable VariableGrowComponent_GetExposed(VariableGrowComponent self) {
            var exposed = new VariableGrowComponent.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(NS + "VariableGrowComponent", ".ctor")]
        public static void VariableGrowComponent_Ctor(VariableGrowComponent self) { }

        [Restores(NS + "VariableGrowComponent/Exposed", ".ctor")]
        public static void VariableGrowComponentExposed_Ctor(VariableGrowComponent.Exposed self) { }

        [Restores(NS + "VariableGrowComponent/Ref", ".ctor")]
        public static void VariableGrowComponentRef_Ctor(VariableGrowComponent.Ref self) { }

        [Restores(NS + "VariableGrowComponent/Ref", ".ctor")]
        public static void VariableGrowComponentRef_Ctor(VariableGrowComponent.Ref self, int a_guid, ActorComponentGroup<GrowModule.Component> a_value) =>
            InitRef(self, a_guid, a_value);

        // ---- VariableStatComponent (StatModule.Component) ----
        [Restores(NS + "VariableStatComponent", "GetExposed")]
        public static ExposedVariable VariableStatComponent_GetExposed(VariableStatComponent self) {
            var exposed = new VariableStatComponent.Exposed();
            InitExposed(exposed, self);
            return exposed;
        }

        [Restores(NS + "VariableStatComponent", ".ctor")]
        public static void VariableStatComponent_Ctor(VariableStatComponent self) { }

        [Restores(NS + "VariableStatComponent/Exposed", ".ctor")]
        public static void VariableStatComponentExposed_Ctor(VariableStatComponent.Exposed self) { }

        [Restores(NS + "VariableStatComponent/Ref", ".ctor")]
        public static void VariableStatComponentRef_Ctor(VariableStatComponent.Ref self) { }

        [Restores(NS + "VariableStatComponent/Ref", ".ctor")]
        public static void VariableStatComponentRef_Ctor(VariableStatComponent.Ref self, int a_guid, ActorComponentGroup<StatModule.Component> a_value) =>
            InitRef(self, a_guid, a_value);

        // ---- VariableStorageComponent (GetExposed / Ref(int, value) restored earlier) ----
        [Restores(NS + "VariableStorageComponent", ".ctor")]
        public static void VariableStorageComponent_Ctor(VariableStorageComponent self) { }

        [Restores(NS + "VariableStorageComponent/Exposed", ".ctor")]
        public static void VariableStorageComponentExposed_Ctor(VariableStorageComponent.Exposed self) { }

        // ================= remaining parameterless constructors of partly restored variable types =================

        [Restores(NS + "VariableActor", ".ctor")]
        public static void VariableActor_Ctor(VariableActor self) { }

        [Restores(NS + "VariableActor/Exposed", ".ctor")]
        public static void VariableActorExposed_Ctor(VariableActor.Exposed self) { }

        [Restores(NS + "VariableFloatRange", ".ctor")]
        public static void VariableFloatRange_Ctor(VariableFloatRange self) { }

        [Restores(NS + "VariableFloatRange/Exposed", ".ctor")]
        public static void VariableFloatRangeExposed_Ctor(VariableFloatRange.Exposed self) { }

        [Restores(NS + "VariableInt", ".ctor")]
        public static void VariableInt_Ctor(VariableInt self) { }

        [Restores(NS + "VariableInt/Exposed", ".ctor")]
        public static void VariableIntExposed_Ctor(VariableInt.Exposed self) { }

        [Restores(NS + "VariableLevelPosition", ".ctor")]
        public static void VariableLevelPosition_Ctor(VariableLevelPosition self) { }

        [Restores(NS + "VariableLevelPosition/Exposed", ".ctor")]
        public static void VariableLevelPositionExposed_Ctor(VariableLevelPosition.Exposed self) { }

        [Restores(NS + "VariableLevelPosition/Instance", "SerializeChild")]
        public static void VariableLevelPositionInstance_SerializeChild(VariableLevelPosition.Instance self, Serializer a_serializer) =>
            a_serializer.AddChildSerialize(14, ref VariableInstance<R7_LevelPosition>.__f_m_value(self));

        [Restores(NS + "VariableLocateFlags", ".ctor")]
        public static void VariableLocateFlags_Ctor(VariableLocateFlags self) { }

        [Restores(NS + "VariableLocateFlags/Exposed", ".ctor")]
        public static void VariableLocateFlagsExposed_Ctor(VariableLocateFlags.Exposed self) { }
    }
}
