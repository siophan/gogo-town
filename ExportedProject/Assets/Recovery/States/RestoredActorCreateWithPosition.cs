using System;
using Core.Actors;
using Core.Actors.Modules;

namespace GGT.Recovery.States {
    // Core.Actors.ActorManager placed-actor creation (objdump 0x180d0f4xx, isil-annotated/ActorManager.txt).
    // Used by GrowSystem (plant child + produce), level create and other runtime spawners.
    public static class RestoredActorCreateWithPosition {
        const string AM = "Core.Actors.ActorManager";

        [Restores(AM, "CreateActorWithPosition")]
        public static Actor CreateActorWithPosition(ActorManager self, ActorType a_type, PositionModule.Component.LevelPosition a_position,
            int a_parent, Action<Actor> a_customInitFunction, string a_id, int a_specificId, bool a_sampleY,
            bool a_deferCreationEvent, bool a_newGhostObject, int a_rotation) {
            string name = string.IsNullOrEmpty(a_id) ? a_type.m_threadSafeName : a_id;
            if (a_specificId == -1) a_specificId = self.GetNextFreeId();

            // Children of a rotatable parent inherit the parent's footprint rotation.
            int rotation = a_rotation;
            if (a_parent > 0 && FootprintModule.IsActorFootprintRotatable(-1, a_type))
                rotation = FootprintModule.Component.Components.Get(a_parent).LocalRotation;

            a_type.BeforeCreateInternal(a_position, a_newGhostObject, rotation);

            var actor = new Actor(name, a_specificId);
            self.AddActor(actor);
            self.RegisterActorType(a_type, actor);
            actor.Init(a_type, a_parent, a_customInitFunction);
            PositionModule.Component.SetPosition(actor.Id, a_position, false, a_sampleY, false);

            if (a_parent > 0) {
                var parentRot = RotationModule.Component.Components.Get(a_parent);
                RotationModule.Component.SetRotation(actor.Id, parentRot.WorldRotation);
                if (rotation != 0 && FootprintModule.IsActorFootprintRotatable(actor.Id, a_type))
                    ActorUtils.SetRotationForChild(actor.Id, rotation);
            }

            actor.OnCreated(!a_newGhostObject, true);
            actor.ActorType.InitChildren(actor, a_newGhostObject, a_newGhostObject, rotation);
            if (!a_newGhostObject && !a_deferCreationEvent && self.OnActorCreated != null)
                self.OnActorCreated.Invoke(actor);
            return actor;
        }

        [Restores(AM, "TriggerActorCreated")]
        public static void TriggerActorCreated(ActorManager self, Actor a_actor) {
            if (self.OnActorCreated != null) self.OnActorCreated.Invoke(a_actor);
        }
    }
}
