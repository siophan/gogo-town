using Core.Actors;
using Core.Actors.Modules;
using Core.Grids;
using Core.Managers;
using Core.Visuals.Types;
using UnityEngine;

namespace GGT.Recovery.States {
    // Small Core.Visuals.Types leftovers: constructors (field initialisers / base-only chains), ActorVisual_CustomLookAt
    // camera target, ActorVisual_Dockable transform sync. Translated from the matching isil-annotated dumps.
    public static class R8VisMiscSmall {
        const string AA = "Core.Visuals.Types.ActorVisualAnimated";

        // ---- constructors whose native body only chains to the base constructor (or is empty) ----
        [Restores(AA + "/AnimEventState", ".ctor")] public static void AnimEventState_Ctor(ActorVisualAnimated.AnimEventState self) { }
        [Restores(AA + "/AnimStateInfo", ".ctor")] public static void AnimStateInfo_Ctor(ActorVisualAnimated.AnimStateInfo self) { }
        [Restores(AA + "/PropInfo", ".ctor")] public static void PropInfo_Ctor(ActorVisualAnimated.PropInfo self) { }
        [Restores("Core.Visuals.Types.ActorVisualAnimated_Prop", ".ctor")] public static void AnimatedProp_Ctor(ActorVisualAnimated_Prop self) { }
        [Restores("Core.Visuals.Types.TerrainTileVisual", ".ctor")] public static void TerrainTile_Ctor(TerrainTileVisual self) { }
        [Restores("Core.Visuals.Types.ActorVisual_CustomLookAt", ".ctor")] public static void CustomLookAt_Ctor(ActorVisual_CustomLookAt self) { }
        [Restores("Core.Visuals.Types.ActorVisual_Dockable", ".ctor")] public static void Dockable_Ctor(ActorVisual_Dockable self) { }
        [Restores("Core.Visuals.Types.ActorVisual_VehicleBike", ".ctor")] public static void VehicleBike_Ctor(ActorVisual_VehicleBike self) { }

        // Native override has an empty body.
        [Restores("Core.Visuals.Types.ActorVisualAnimated_Prop", "ConsumeAnimationTick")]
        public static void AnimatedProp_ConsumeAnimationTick(ActorVisualAnimated_Prop self, ref AnimationModule.Component animationComponent,
            ref PositionModule.Component positionComponent, ref RotationModule.Component rotationComponent, ref MoveableModule.Component moveComponent) { }

        // Native inlines the ActorVisual_Item field initialisers, then chains to ActorVisual..ctor.
        [Restores("Core.Visuals.Types.ActorVisual_Item_Clothing", ".ctor")]
        public static void ItemClothing_Ctor(ActorVisual_Item_Clothing self) {
            self.m_overrideAttachLSPos = ActorVisual_Item.s_itemDefaultOffsetPos;
            self.m_overrideAttachLSRot = ActorVisual_Item.s_itemDefaultOffsetRot.eulerAngles;
            self.m_cachedParentId = -1;
            self.m_cachedRootId = -1;
            self.m_shadowDirty = true;
        }

        [Restores("Core.Visuals.Types.ActorVisual_CustomLookAt", "get_CameraTargetPosition")]
        public static Vector3 CustomLookAt_CameraTargetPosition(ActorVisual_CustomLookAt self) => self.m_cameraLookAt.position;

        // Native does not call base.UpdatePositionInternal; the actor lookup only throws for a missing actor.
        [Restores("Core.Visuals.Types.ActorVisual_Dockable", "UpdatePositionInternal")]
        public static void Dockable_UpdatePositionInternal(ActorVisual_Dockable self) {
            if (self.m_transform == null) self.m_transform = self.transform;
            _ = SingletonManager<ActorManager>.Instance.m_actors[self.Id];
            PositionModule.Component positionC = PositionModule.Component.Components.Get(self.Id);
            Vector3 position = PositionUtils.GetPosition(self.Id);
            Core.Level.LevelData.Level level = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref positionC));
            self.m_transform.position = SingletonManager<GridManager>.Instance.GridToUnityWorldSpace(level, position);
        }
        // Pedals spin about their local right axis by the move distance (skipped when m_pedalSpeed is below Mathf.Epsilon).
        [Restores("Core.Visuals.Types.ActorVisual_VehicleBike", "UpdatePositionVehicle")]
        public static void VehicleBike_UpdatePositionVehicle(ActorVisual_VehicleBike self, float a_moveDiff) {
            self.__base_UpdatePositionVehicle(a_moveDiff);
            if (Mathf.Epsilon > self.m_pedalSpeed) return;
            if (self.m_pedalsTransform != null)
                self.m_pedalsTransform.Rotate(Vector3.right, a_moveDiff * self.m_pedalSpeed, Space.Self);
            ActorVisual_VehicleBike.PassengerPedalInfo[] pedals = self.PassengerPedals;
            for (int i = 0; i < pedals.Length; i++) {
                Transform pedal = pedals[i].PedalsTransform;
                if (pedal != null) pedal.Rotate(Vector3.right, a_moveDiff * self.m_pedalSpeed, Space.Self);
            }
        }
    }
}
