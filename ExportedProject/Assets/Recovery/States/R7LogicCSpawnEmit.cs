using System;
using Core.Actors;
using Core.Actors.GridEmit;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Data;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables.Types;
using Core.Managers;
using Core.Managers.Common;
using Core.Serialization;
using UnityEngine;
using R7C_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using R7C_SEState = Core.GameLogic.Logic.Elements.LogicElement_SpawnEmit.StateData;

namespace GGT.Recovery.States {
    // Round 7, area logicC: LogicElement_SpawnEmit (+StateData) (ISIL LogicElement_SpawnEmit*.txt). Execute is the
    // LogicComponent instantiation; ExecutePop / ExecuteOnTerminatePop are fully shared (calls through the rgctx:
    // GetStateDataRef<T> and ExecutePop<T>).
    public static class R7LogicCSpawnEmit {
        const string SE = "Core.GameLogic.Logic.Elements.LogicElement_SpawnEmit";
        const string SESD = SE + "/StateData";

        [Restores(SE, ".ctor")]
        public static void Ctor(LogicElement_SpawnEmit self) {
            LogicElement_SpawnEmit.__f_m_sourceActor(self) = new VariableActor.Ref();
        }

        [Restores(SE, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_SpawnEmit self, T a_owner) where T : ILogicOwner => true;

        [Restores(SE, "CanTerminateInternal")]
        public static bool CanTerminateInternal<T>(LogicElement_SpawnEmit self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner => true;

        [Restores(SE, "get_PushPopElementDescription")]
        public static string get_PushPopElementDescription(LogicElement_SpawnEmit self) =>
            string.Format("{0} {1} ({2})", self.ElementEditorTitle, self.ElementEditorDescription, LogicElementBase.__f_m_id(self));

        [Restores(SE, "get_ElementEditorDescription")]
        public static string get_ElementEditorDescription(LogicElement_SpawnEmit self) {
            GridEmissionSO emission = LogicElement_SpawnEmit.__f_m_emission(self);
            string text = emission ? LogicElement_SpawnEmit.__f_m_emission(self).Description : "NULL";
            return text ?? "";
        }

        // Pushes an emit actor at the source actor's position and rotation and starts the element's emission on it.
        [Restores(SE, "Execute")]
        public static bool Execute<T>(LogicElement_SpawnEmit self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int source = LogicElement_SpawnEmit.__f_m_sourceActor(self).GetValue(a_owner);
            EmitActorType emitType = GlobalVariableManager.Get<GlobalVars_Actors>().EmitActorType;
            PositionModule.Component posC = PositionModule.Component.Components.Get(source);
            RotationModule.Component rotC = RotationModule.Component.Components.Get(source);
            // ActorManager.CreateActorWithPosition with its default arguments, inlined in native
            Actor actor = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(emitType, PositionModule.Component.__f_m_levelPosition(ref posC),
                -1, null, "", -1, false, false, false, 0);
            RotationModule.Component.SetRotation(Actor.__f_m_id(actor), rotC.Rotation);
            GridEmitModuleProvider.Component emitC = GridEmitModuleProvider.Component.Components.Get(Actor.__f_m_id(actor));
            emitC.AddEmission(LogicElement_SpawnEmit.__f_m_emission(self), false);
            GridEmitModuleProvider.Component.Components.Commit(emitC, true);
            ref R7C_SEState state = ref self.GetStateDataRef(a_owner);
            state.EmitActorId = Actor.__f_m_id(actor);
            a_success = true;
            return true;
        }

        // Pop: removes the emit actor again.
        [Restores(SE, "ExecutePop")]
        public static bool ExecutePop<T>(LogicElement_SpawnEmit self, T a_owner, out bool a_success) where T : ILogicOwner {
            ref R7C_SEState state = ref self.GetStateDataRef(a_owner);
            if (SingletonManager<ActorManager>.Instance.HasActor(state.EmitActorId, true)) {
                SingletonManager<ActorManager>.Instance.DestroyActor(state.EmitActorId, false);
            }
            a_success = true;
            return true;
        }

        [Restores(SE, "ExecuteOnTerminatePop")]
        public static void ExecuteOnTerminatePop<T>(LogicElement_SpawnEmit self, T a_owner, R7C_ExecState a_state) where T : ILogicOwner {
            if (a_state != R7C_ExecState.AlreadyExecuted) return;
            self.ExecutePop(a_owner, out bool _);
        }

        // ---------------------------------------------------------------- StateData

        [Restores(SESD, "Serialize")]
        public static void State_Serialize(ref R7C_SEState self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(SESD, "SerializeChild")]
        public static void State_SerializeChild(ref R7C_SEState self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.EmitActorId, 0);
        }

        [Restores(SESD, "SetDefaultValues")]
        public static void State_SetDefaultValues(ref R7C_SEState self) { }
    }
}
