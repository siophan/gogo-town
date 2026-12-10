using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.FluxOperations;
using Core.Actors.Types;
using Core.Audio;
using Core.Data;
using Core.Grids;
using Core.Managers;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types;
using UnityEngine;
using PosC = Core.Actors.Modules.PositionModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using FluxParams = Core.Actors.Modules.FluxOp_ItemLaunch.Params;

namespace GGT.Recovery.States {
    // FluxOp_ItemLaunch (the arc an item flies along when it is dropped, stored or thrown to a destination) and the
    // three small position modules, translated from the native code (FluxOp_ItemLaunch*.txt,
    // CustomFallbackPositionModule.txt, ExitPositionModule.txt, TaggedPositionModule.txt).
    public static class RestoredHoldPosFlux {
        const string FO = "Core.Actors.Modules.FluxOp_ItemLaunch";
        const string FP = "Core.Actors.Modules.FluxOp_ItemLaunch/Params";

        static ActorManager Actors => SingletonManager<ActorManager>.Instance;

        // ======================= FluxOp_ItemLaunch.Params =======================

        [Restores(FP, "Serialize")]
        public static void Params_Serialize(ref FluxParams self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(FP, "SerializeChild")]
        public static void Params_SerializeChild(ref FluxParams self, Serializer a_serializer) {
            a_serializer.AddFloat(14, ref self.MoveSpeed, 0f);
            a_serializer.AddFloat(14, ref self.ArcHeightByDist, 0f);
            a_serializer.AddFloat(14, ref self.StartArcHeight, 0f);
            a_serializer.AddFloat(14, ref self.NumberOfFlips, 0f);
        }

        // ======================= FluxOp_ItemLaunch =======================

        [Restores(FO, "SerializeChild")]
        public static void Flux_SerializeChild(FluxOp_ItemLaunch self, Serializer a_serializer) {
            a_serializer.AddFloat(14, ref self.m_lifeTime, 0f);
            a_serializer.AddChildSerialize(14, ref self.m_params);
            a_serializer.AddInt(14, ref self.TargetActor, 0);
            a_serializer.AddBool(14, ref FluxOp_ItemLaunch.__f_m_fromVisualSourceIfAvailable(self), false);
            a_serializer.AddVec3(14, ref FluxOp_ItemLaunch.__f_m_simStartPos(self), Vector3.zero);
            a_serializer.AddQuaternion(14, ref FluxOp_ItemLaunch.__f_m_simStartRot(self), Quaternion.identity);
            a_serializer.AddSO(14, ref FluxOp_ItemLaunch.__f_m_itemAudioBind(self), null);
            a_serializer.AddInt(101, ref FluxOp_ItemLaunch.__f_m_destActor(self), 0);
            a_serializer.AddVec3(101, ref FluxOp_ItemLaunch.__f_m_destLocalOffset(self), Vector3.zero);
        }

        [Restores(FO, ".ctor")]
        public static void Flux_Ctor(FluxOp_ItemLaunch self) => self.m_params = default;

        [Restores(FO, ".ctor")]
        public static void Flux_Ctor(FluxOp_ItemLaunch self, Vector3 a_startPosition, Quaternion a_startRotation, bool a_fromVisualSourceIfAvailable, float a_delay) {
            self.m_params = default;
            self.Init(a_delay);
            GlobalVariableManager.TryGet(out GlobalVars_Flux fluxVars);
            self.m_params = fluxVars.ItemLaunchParamDefaults;
            FluxOp_ItemLaunch.__f_m_fromVisualSourceIfAvailable(self) = a_fromVisualSourceIfAvailable;
            FluxOp_ItemLaunch.__f_m_simStartPos(self) = a_startPosition;
            FluxOp_ItemLaunch.__f_m_simStartRot(self) = a_startRotation;
        }

        [Restores(FO, "PrimeVisualData")]
        public static FluxVisuals.FluxVisData.VisSyncRequestType Flux_PrimeVisualData(FluxOp_ItemLaunch self, int a_actorId, ref FluxVisuals.FluxVisData a_fluxVisData) {
            if (FluxOp_ItemLaunch.__f_m_fromVisualSourceIfAvailable(self)) return FluxVisuals.FluxVisData.VisSyncRequestType.FLUX_PIVOT;
            a_fluxVisData.m_startScale = Vector3.one;
            a_fluxVisData.m_startPos = FluxOp_ItemLaunch.__f_m_simStartPos(self);
            a_fluxVisData.m_startRot = FluxOp_ItemLaunch.__f_m_simStartRot(self);
            return FluxVisuals.FluxVisData.VisSyncRequestType.NONE;
        }

        // The item's own sound set when its type overrides it, else the generic item sounds.
        static void BindItemAudio(FluxOp_ItemLaunch a_op, int a_actorId) {
            if (Actors.m_actors.TryGetValue(a_actorId, out Actor actor)
                && Actor.__f_m_actorType(actor) is ItemActorType itemType && itemType.OverrideItemSound != null)
                a_op.EnqueueAudio(itemType.OverrideItemSound);
            else
                FluxOp_ItemLaunch.__f_m_itemAudioBind(a_op) = SingletonManager<AudioManager>.Instance.m_genericItemAudio;
        }

        [Restores(FO, "From")]
        public static FluxOp_ItemLaunch Flux_From(int a_actorId, Vector3 a_startPosition, Quaternion a_startRotation, float a_numberOfFlips) {
            var op = new FluxOp_ItemLaunch(a_startPosition, a_startRotation, false, 0f);
            op.TargetActor = a_actorId;
            BindItemAudio(op, a_actorId);
            if (a_numberOfFlips >= 0f) op.m_params.NumberOfFlips = a_numberOfFlips;
            FluxSystem.DoFlux(op, a_actorId, true, false);
            return op;
        }

        // a_fromTarget / a_toTarget are not read by native.
        [Restores(FO, "From")]
        public static FluxOp_ItemLaunch Flux_From(int a_actorId, int a_fromTarget, int a_toTarget, bool a_fromVisualSourceIfAvailable) {
            FluxOp_ItemLaunch op = FluxOp_ItemLaunch.GetFluxOp(a_actorId, a_fromVisualSourceIfAvailable);
            if (op == null) return null;
            op.TargetActor = a_actorId;
            BindItemAudio(op, a_actorId);
            FluxSystem.DoFlux(op, a_actorId, true, false);
            return op;
        }

        [Restores(FO, "FromToDestination")]
        public static FluxOp_ItemLaunch Flux_FromToDestination(int a_actorId, int a_destActor, Vector3 a_destLocalOffset, bool a_fromVisualSourceIfAvailable) {
            FluxOp_ItemLaunch op = FluxOp_ItemLaunch.GetFluxOp(a_actorId, a_fromVisualSourceIfAvailable);
            if (op == null) return null;
            FluxOp_ItemLaunch.__f_m_destLocalOffset(op) = a_destLocalOffset;
            op.TargetActor = a_actorId;
            FluxOp_ItemLaunch.__f_m_destActor(op) = a_destActor;
            BindItemAudio(op, a_actorId);
            FluxSystem.DoFlux(op, a_actorId, true, false);
            return op;
        }

        // Unlike the other factories this one leaves TargetActor unset and is not blattable.
        [Restores(FO, "From")]
        public static FluxOp_ItemLaunch Flux_From(int a_actorId, bool a_fromVisualSourceIfAvailable) {
            FluxOp_ItemLaunch op = FluxOp_ItemLaunch.GetFluxOp(a_actorId, a_fromVisualSourceIfAvailable);
            if (op == null) return null;
            BindItemAudio(op, a_actorId);
            FluxSystem.DoFlux(op, a_actorId, false, false);
            return op;
        }

        [Restores(FO, "GetFluxOp")]
        public static FluxOp_ItemLaunch Flux_GetFluxOp(int a_actorId, bool a_fromVisualSourceIfAvailable) {
            if (!PosC.Components.TryGet(a_actorId, out PosC posC)) return null;
            if (!RotationModule.Components.TryGet(a_actorId, out RotationModule.Component rotationC)) return null;
            Vector3 position = posC.UnityWorldPosition;
            Quaternion rotation = rotationC.WorldRotation;
            return new FluxOp_ItemLaunch(position, rotation, a_fromVisualSourceIfAvailable, 0f);
        }

        // MoveSpeed is the flight duration in seconds.
        [Restores(FO, "TickInternal")]
        public static bool Flux_TickInternal(FluxOp_ItemLaunch self, float a_timeDelta, int a_actorID) {
            self.m_lifeTime += a_timeDelta / self.m_params.MoveSpeed;
            return self.m_lifeTime >= 1f;
        }

        [Restores(FO, "Evaluate")]
        public static void Flux_Evaluate(FluxOp_ItemLaunch self, int a_targetId, ref FluxVisuals.FluxVisData a_fluxVisData, Transform a_transform, ActorVisual a_actorVisual) {
            Quaternion currentRotation = a_transform.rotation;
            Vector3 destination;
            int destActor = FluxOp_ItemLaunch.__f_m_destActor(self);
            if (destActor > 0 && PositionModule.Components.TryGet(destActor, out PosC destPosC)) {
                Vector3 offset = FluxOp_ItemLaunch.__f_m_destLocalOffset(self);
                float offsetX = offset.x, offsetZ = offset.z;
                if (!(offset == Vector3.zero)
                    && FootprintModule.Components.TryGet(destActor, out FootprintModule.Component footprintC)
                    && footprintC.LocalRotation != 0) {
                    Vector2 rotated = new Vector2(offset.x, offset.z).RotateAroundPoint(new Vector2(0.5f, 0.5f), (float)footprintC.LocalRotation);
                    offsetX = rotated.x;
                    offsetZ = rotated.y;
                }
                ref LevelPosition destPosition = ref PosC.__f_m_levelPosition(ref destPosC);
                Vector3 world = destPosition.WorldPosition;
                destination = SingletonManager<GridManager>.Instance.GridToUnityWorldSpace(LevelPosition.__f_m_level(ref destPosition),
                    new Vector3(world.x + offsetX, world.y + offset.y, world.z + offsetZ));
            } else {
                destination = a_transform.position;
            }

            float distance = (a_fluxVisData.m_startPos - destination).magnitude;
            if (!FluxOp_ItemLaunch.__f_m_isPostFirstIteration(self)) {
                FluxOp_ItemLaunch.__f_m_isPostFirstIteration(self) = true;
                if (distance > float.Epsilon) {
                    FluxOp_ItemLaunch.__f_m_flipAxis(self) = (a_fluxVisData.m_startPos - destination).normalized;
                    FluxOp_ItemLaunch.__f_m_flipAxis(self) = Vector3.Cross(FluxOp_ItemLaunch.__f_m_flipAxis(self), Vector3.up);
                } else {
                    FluxOp_ItemLaunch.__f_m_flipAxis(self) = Vector3.forward;
                }
                self.PlayStartAudio(a_fluxVisData.m_startPos);
            }

            float t = Mathf.Clamp01(self.m_lifeTime);
            Vector3 start = a_fluxVisData.m_startPos;
            Vector3 middle = (destination + start) * 0.5f;
            float arcHeight = distance * self.m_params.ArcHeightByDist + self.m_params.StartArcHeight;
            Vector3 control = Vector3.up * arcHeight + middle;
            Vector3 position = BaseExtensions.QuadraticLerp(start, control, destination, t);
            Quaternion blended = Quaternion.Slerp(a_fluxVisData.m_startRot, currentRotation, t);
            Quaternion flip = Quaternion.AngleAxis(t * 360f * self.m_params.NumberOfFlips, FluxOp_ItemLaunch.__f_m_flipAxis(self));
            a_transform.position = position;
            a_transform.rotation = flip * blended;
        }

        [Restores(FO, "OnEnd")]
        public static void Flux_OnEnd(FluxOp_ItemLaunch self, int a_actorId) {
            if (!PosC.Components.TryGet(self.TargetActor, out PosC posC)) return;
            self.PlayEndAudio(posC.UnityWorldPosition);
        }

        [Restores(FO, "EnqueueAudio")]
        public static void Flux_EnqueueAudio(FluxOp_ItemLaunch self, SoundData_Item a_audio) => FluxOp_ItemLaunch.__f_m_itemAudioBind(self) = a_audio;

        [Restores(FO, "PlayStartAudio")]
        public static void Flux_PlayStartAudio(FluxOp_ItemLaunch self, Vector3 a_pos) {
            SoundData_Item audio = FluxOp_ItemLaunch.__f_m_itemAudioBind(self);
            if (audio != null)
                SingletonManager<AudioManager>.Instance.PlaySoundPositional(a_pos, FluxOp_ItemLaunch.__f_m_itemAudioBind(self).m_genericPickup, true, false);
        }

        [Restores(FO, "PlayEndAudio")]
        public static void Flux_PlayEndAudio(FluxOp_ItemLaunch self, Vector3 a_pos) {
            SoundData_Item audio = FluxOp_ItemLaunch.__f_m_itemAudioBind(self);
            if (audio != null)
                SingletonManager<AudioManager>.Instance.PlaySoundPositional(a_pos, FluxOp_ItemLaunch.__f_m_itemAudioBind(self).m_genericHitSurface, true, false);
        }

        // ======================= FluxOperator (base class, tiny leaves outside the area) =======================

        const string FB = "Core.Actors.Modules.FluxOperator";

        [Restores(FB, "Init")]
        public static void FluxBase_Init(FluxOperator self, float a_delay) => self.m_lifeTime = -a_delay;

        [Restores(FB, "Tick")]
        public static bool FluxBase_Tick(FluxOperator self, float a_timeDelta, int a_actorID) => self.TickInternal(a_timeDelta, a_actorID);

        [Restores(FB, "Serialize")]
        public static void FluxBase_Serialize(FluxOperator self, Serializer a_serializer) {
            if (a_serializer.IsNetworking) a_serializer.SerializeClass(self);
        }

        [Restores(FB, "SerializeChild")]
        public static void FluxBase_SerializeChild(FluxOperator self, Serializer a_serializer) => a_serializer.AddFloat(14, ref self.m_lifeTime, 0f);

        // ======================= CustomFallbackPositionModule =======================

        [Restores("Core.Actors.Modules.CustomFallbackPositionModule", ".ctor")]
        public static void CustomFallback_Ctor(CustomFallbackPositionModule self) => self.Name = "CustomFallbackPositionModule";

        [Restores("Core.Actors.Modules.CustomFallbackPositionModule", "AdjustByReservablePosition")]
        public static void CustomFallback_AdjustByReservablePosition(CustomFallbackPositionModule self, int a_agentId, int a_ownerId, Vector3 a_origin,
            ref float a_minDistance, ref Vector3 a_heading, ref Vector3 a_centrePosition, ref Vector3 a_lookAt) {
            self.Position.GetBestInteractPosition(a_origin, a_agentId, a_ownerId, out a_centrePosition, out a_heading, out a_minDistance);
            a_lookAt = a_heading + a_centrePosition;
        }

        // ======================= ExitPositionModule =======================

        [Restores("Core.Actors.Modules.ExitPositionModule", ".ctor")]
        public static void ExitPosition_Ctor(ExitPositionModule self) => self.Name = "Exit Positions";

        [Restores("Core.Actors.Modules.ExitPositionModule", "TryGet")]
        public static bool ExitPosition_TryGet(int a_owner, out ExitPositionModule a_module) {
            a_module = Actors.GetActorType(a_owner).GetModule<ExitPositionModule>();
            return !ReferenceEquals(a_module, null);
        }

        // ======================= TaggedPositionModule =======================

        [Restores("Core.Actors.Modules.TaggedPositionModule", ".ctor")]
        public static void TaggedPosition_Ctor(TaggedPositionModule self) => self.Name = "Tagged Position Module";

        // The module's cell offset, turned with the actor's footprint rotation, as a position on the actor's level.
        [Restores("Core.Actors.Modules.TaggedPositionModule", "GetPosition")]
        public static LevelPosition TaggedPosition_GetPosition(TaggedPositionModule self, int a_actorId) {
            PosC posC = PositionModule.Components.Get(a_actorId);
            FootprintModule.Component footprintC = FootprintModule.Components.Get(a_actorId);
            Vector2 rotated = ((Vector2)self.Offset).RotateAroundPoint(Vector2.zero, (float)footprintC.LocalRotation);
            ref LevelPosition position = ref PosC.__f_m_levelPosition(ref posC);
            Vector3 world = position.WorldPosition;
            return new LevelPosition(new Vector3(rotated.x + world.x, world.y + 0f, rotated.y + world.z), LevelPosition.__f_m_level(ref position));
        }
    }
}
