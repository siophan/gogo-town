using System;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Cinematics;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Serialization;
using UnityEngine;
using R_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using R_State = Core.GameLogic.Logic.Elements.LogicElement_Transition.StateData;
using R_TransC = Core.Actors.Modules.TransitionModule.Component;

namespace GGT.Recovery.States {
    // Core.GameLogic.Logic.Elements.LogicElement_Transition (ISIL LogicElement_Transition.txt): an NPC steps through a
    // linked transition (door / stairs) and is placed at the linked target. The bodies read are the LogicComponent
    // instantiations (Owner +44, Agent +48).
    //
    // approx (whole file): where native reads a component collection through a module-level static getter
    // (MoveableModule.Components) the component's own static `Components` field is used: the getter returns that same
    // object.
    public static class R7LogicDTransition {
        const string TR = "Core.GameLogic.Logic.Elements.LogicElement_Transition";
        const string TRSD = TR + "/StateData";

        [Restores(TR, ".ctor")]
        public static void Ctor(LogicElement_Transition self) { }

        // The owner is an active, linked transition whose target (static level target, or the linked actor) has its
        // actions enabled.
        [Restores(TR, "CanExecute")]
        public static bool CanExecute<T>(LogicElement_Transition self, T a_owner) where T : ILogicOwner {
            if (!R_TransC.Components.TryGet(a_owner.Owner, out R_TransC transition)) return false;
            if (!ActorComponent.Components.TryGet(a_owner.Owner, out ActorComponent actor)) return false;
            if (!actor.IsActive) return false;
            if (!transition.IsLinked) return false;
            ref LevelData.LevelRef levelRef = ref R_TransC.__f_m_levelRef(ref transition);
            int target;
            if (levelRef.HasTarget) target = SingletonManager<ActorManager>.Instance.GetActorWithStaticID(levelRef.StaticTarget);
            else target = R_TransC.__f_m_targetId(ref transition);
            return DisabledActors.IsActionsModuleActive(target, true);
        }

        [Restores(TR, "CanTerminateInternal")]
        public static bool CanTerminateInternal<T>(LogicElement_Transition self, T a_owner, R_ExecState a_state) where T : ILogicOwner =>
            a_state != R_ExecState.Executing;

        // Stops the agent's root actor and moves it to the transition's target position and heading (the host sends
        // the move at once).
        [Restores(TR, "Execute")]
        public static bool Execute<T>(LogicElement_Transition self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            R_TransC.Components.TryGet(a_owner.Owner, out R_TransC transition); // result not checked in native
            if (transition.TryGetTargetPositionAndHeading(out PositionModule.Component.LevelPosition position, out Quaternion heading)) {
                int root = Actor.GetRootActor(a_owner.Agent);
                MoveableModule.Component move = MoveableModule.Component.Components.Get(root);
                move.ClearMovement();
                move.Commit(true);
                if (NetworkState.IsOnlineCoopHost) ServerManager.__bf_SendNow(SingletonManager<ServerManager>.Instance) = true;
                RotationModule.Component.SetRotation(root, heading);
                PositionModule.Component.SetPosition(root, position, true, false, false);
            }
            a_success = true;
            return true;
        }

        [Restores(TRSD, "Serialize")]
        public static void State_Serialize(ref R_State self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // Only the phase is saved (inlined Serializer.AddEnum).
        [Restores(TRSD, "SerializeChild")]
        public static void State_SerializeChild(ref R_State self, Serializer a_serializer) =>
            a_serializer.AddEnum<LevelChangeSequence.EPhase>(14, ref self.Phase, default(LevelChangeSequence.EPhase));

        [Restores(TRSD, "SetDefaultValues")]
        public static void State_SetDefaultValues(ref R_State self) { }
    }
}
