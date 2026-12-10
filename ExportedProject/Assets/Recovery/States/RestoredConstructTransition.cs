using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Common;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Serialization;
using Core.Tools.Extensions;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using TransitionC = Core.Actors.Modules.TransitionModule.Component;

namespace GGT.Recovery.States {
    // Core.Actors.Modules.TransitionModule.Component: doors / entrances linking two actors (m_targetId, or a static
    // target through m_levelRef). Translated from isil-annotated/TransitionModule_NestedType_Component.txt; the
    // position maths was read from the disassembly (objdis 0x180e26080 / 0x180e264d0).
    public static class RestoredConstructTransition {
        const string C = "Core.Actors.Modules.TransitionModule/Component";

        [Restores(C, "SerializeChild")]
        public static void SerializeChild(ref TransitionC self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref TransitionC.__f_m_levelInstance(ref self), -1);
            a_serializer.AddChildSerialize(14, ref TransitionC.__f_m_levelRef(ref self)); // inlined in native
            a_serializer.AddInt(14, ref TransitionC.__f_m_targetId(ref self), -1);
        }

        [Restores(C, "SetDefaultValues")]
        public static void SetDefaultValues(ref TransitionC self) { }

        [Restores(C, "Set")]
        public static void Set(ref TransitionC self, LevelData.LevelRef a_levelRef) => TransitionC.__f_m_levelRef(ref self) = a_levelRef;

        [Restores(C, "get_CanTransition")]
        public static bool get_CanTransition(ref TransitionC self) =>
            ActorComponent.Components.TryGet(self.ActorId, out ActorComponent actorC) && actorC.IsActive;

        // The exit side of the linked transition.
        [Restores(C, "TryGetTargetPositionAndHeading")]
        public static bool TryGetTargetPositionAndHeading(ref TransitionC self, out LevelPosition a_levelPosition, out Quaternion a_heading) {
            a_levelPosition = default;
            a_heading = Quaternion.identity;
            if (TransitionC.Components.TryGet(self.TargetId, out TransitionC target))
                return target.TryGetExitPositionAndHeading(out a_levelPosition, out a_heading);
            return false;
        }

        // World position of the (rotated) enter cell: custom cell offset or the actor's own cell, about the cell centre.
        [Restores(C, "TryGetCustomEnterPosition")]
        public static bool TryGetCustomEnterPosition(ref TransitionC self, out LevelPosition a_levelPosition) {
            a_levelPosition = default;
            if (!PositionModule.Component.Components.TryGet(self.ActorId, out PositionModule.Component positionC)) return false;
            int rotation = 0;
            if (FootprintModule.Component.Components.TryGet(self.ActorId, out FootprintModule.Component footprintC))
                rotation = footprintC.LocalRotation;

            Vector2 half = GridCell.s_cellAABBHalfExtentV2;
            Vector2 offset = half;
            TransitionModule source = self.Source;
            if (source.CustomEnterPosition.Override) {
                Vector2Int custom = OverrideValue<Vector2Int>.__f_m_value(ref source.CustomEnterPosition);
                offset = new Vector2(custom.x + half.x, custom.y + half.y);
            }
            Vector2 rotated = offset.RotateAroundPoint(GridCell.s_cellAABBHalfExtentV2, rotation);
            Vector3 world = PositionModule.Component.__f_m_levelPosition(ref positionC).WorldPosition;
            a_levelPosition = new LevelPosition(new Vector3(world.x + rotated.x, world.y + 0f, world.z + rotated.y),
                LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref positionC)));
            return true;
        }

        // Same as the enter position with CustomExitPosition; heading = module ExitHeading turned by the footprint rotation.
        [Restores(C, "TryGetExitPositionAndHeading")]
        public static bool TryGetExitPositionAndHeading(ref TransitionC self, out LevelPosition a_levelPosition, out Quaternion a_heading) {
            a_levelPosition = default;
            a_heading = Quaternion.identity;
            if (!PositionModule.Component.Components.TryGet(self.ActorId, out PositionModule.Component positionC)) return false;
            int rotation = 0;
            if (FootprintModule.Component.Components.TryGet(self.ActorId, out FootprintModule.Component footprintC))
                rotation = footprintC.LocalRotation;

            Vector2 half = GridCell.s_cellAABBHalfExtentV2;
            Vector2 offset = half;
            TransitionModule source = self.Source;
            if (source.CustomExitPosition.Override) {
                Vector2Int custom = OverrideValue<Vector2Int>.__f_m_value(ref source.CustomExitPosition);
                offset = new Vector2(custom.x + half.x, custom.y + half.y);
            }
            Vector2 rotated = offset.RotateAroundPoint(GridCell.s_cellAABBHalfExtentV2, rotation);
            Vector3 world = PositionModule.Component.__f_m_levelPosition(ref positionC).WorldPosition;
            a_levelPosition = new LevelPosition(new Vector3(world.x + rotated.x, world.y + 0f, world.z + rotated.y),
                LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref positionC)));

            a_heading = Quaternion.LookRotation(self.Source.ExitHeading, Vector3.up) * Quaternion.Euler(0f, rotation, 0f);
            return true;
        }

        // Breaks a dynamic (non static-target) link when the partner still points back at this actor.
        [Restores(C, "TryDisconnect")]
        public static void TryDisconnect(int a_actorId, out int a_prevConnectionTarget) {
            a_prevConnectionTarget = -1;
            if (!TransitionC.Components.TryGet(a_actorId, out TransitionC comp)) return;
            if (!comp.IsLinked) return;
            if (TransitionC.__f_m_levelRef(ref comp).HasTarget) return;
            int target = comp.TargetId;
            if (!TransitionModule.Components.TryGet(target, out TransitionC partner)) return;
            if (partner.TargetId != a_actorId) return;

            partner.TryGetLevel(out LevelData.Level partnerLevel);
            SingletonManager<GridManager>.Instance.AddDeferredRebuildPathNetwork(partnerLevel);
            comp.TryGetLevel(out LevelData.Level level);
            SingletonManager<GridManager>.Instance.AddDeferredRebuildPathNetwork(level);

            a_prevConnectionTarget = comp.TargetId;
            TransitionC.__f_m_targetId(ref partner) = 0;
            TransitionC.__f_m_targetId(ref comp) = 0;
            partner.Commit(true);
            comp.Commit(true);
        }

        [Restores(C, "IsTransitionActive")]
        public static bool IsTransitionActive(int a_actorId, bool a_checkTarget) {
            if (!TransitionC.Components.TryGet(a_actorId, out TransitionC comp)) return false;
            bool active = comp.CanTransition;
            if (!a_checkTarget) return active;
            ComponentCollection<TransitionC> components = TransitionModule.Components;
            if (!components.TryGet(comp.TargetId, out TransitionC target)) return false;
            return active & target.CanTransition;
        }
    }
}
