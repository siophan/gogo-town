using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.FluxOperations;
using Core.Actors.Types;
using Core.Audio;
using Core.ContentLibrary;
using Core.Debugging;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Networking.Messages;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types;
using Core.Visuals.Types.Components;
using Unity.Profiling;
using UnityEngine;
using FluxC = Core.Actors.Modules.FluxModule.Component;
using FluxVisData = Core.Visuals.FluxVisuals.FluxVisData;
using VisSync = Core.Visuals.FluxVisuals.FluxVisData.VisSyncRequestType;
using PosC = Core.Actors.Modules.PositionModule.Component;
using RotC = Core.Actors.Modules.RotationModule.Component;

namespace GGT.Recovery.States {
    // The flux core: the sim side (FluxSystem ticks every FluxModule.Component and removes it when its operator is
    // done), the operator base classes and two simple operators (item appear, touch squish), and the visual side
    // (FluxVisuals primes a start pose per flux id and lets the operator drive the visual's transform every frame).
    // Translated from FluxSystem.txt, FluxModule_NestedType_Component.txt, FluxOperator*.txt, FluxOp_ItemAppear.txt,
    // FluxOp_GenericTouchSquish.txt, FluxVisuals*.txt, GlobalVars_Flux.txt, LogicElement_Flux.txt.
    public static class RestoredFluxCore {
        const string FS = "Core.Sim.Systems.FluxSystem";
        const string FC = "Core.Actors.Modules.FluxModule/Component";
        const string FB = "Core.Actors.Modules.FluxOperator";
        const string FCU = "Core.Actors.Modules.FluxOperatorCurves";
        const string FIA = "Core.Actors.Modules.FluxOp_ItemAppear";
        const string FTS = "Core.Actors.Modules.FluxOp_GenericTouchSquish";
        const string GV = "Core.Actors.Modules.FluxOperations.GlobalVars_Flux";
        const string LEF = "Core.GameLogic.Logic.Elements.LogicElement_Flux";
        const string FBIND = "Core.Visuals.Types.Components.FluxBind";
        const string NMF = "Core.Networking.Messages.NetworkMessage_Flux";

        // ======================= FluxOperator (base) =======================

        [Restores(FB, ".ctor")]
        public static void Operator_Ctor(FluxOperator self) { }

        [Restores(FB, "get_IsRootTransformOperation")]
        public static bool Operator_IsRootTransformOperation(FluxOperator self) => false;

        [Restores(FB, "OnEnd")]
        public static void Operator_OnEnd(FluxOperator self, int a_actorId) { }

        [Restores(FB, "OnFluxRemove")]
        public static void Operator_OnFluxRemove(FluxOperator self, int a_actorId, bool a_isOnReplace) { }

        // ======================= FluxModule.Component =======================

        [Restores(FC, "SetDefaultValues")]
        public static void Component_SetDefaultValues(ref FluxC self) { }

        [Restores(FC, "GetValue")]
        public static T Component_GetValue<T>(ref FluxC self, string a_command, T a_default) => a_default;

        // The host also tells the clients (message 52 = FLUX).
        [Restores(FC, "ActivateFluxOperator")]
        public static void Component_ActivateFluxOperator(ref FluxC self, FluxOperator a_fluxOp, int a_actorId) {
            self.m_fluxOpRef = a_fluxOp;
            if (!NetworkState.IsOnlineCoopHost) return;
            var message = new NetworkMessage_Flux();
            message.FluxOperator = a_fluxOp;
            message.TargetId = a_actorId;
            NetworkMessage.SendMessage(NetworkMessage.MessageType.FLUX, ((INetworkMessage)message).Serialize(), false);
        }

        // Network only. One byte says which operator class follows (FluxOpIndex; Invalid = none of the three that are
        // sent this way), then the operator serialises itself (FluxOperator.Serialize inlined natively).
        [Restores(FC, "SerializeChild")]
        public static void Component_SerializeChild(ref FluxC self, Serializer a_serializer) {
            if (!a_serializer.IsNetworking) return;
            byte opIndex = 0;
            if (!a_serializer.IsReading) {
                Type opType = self.m_fluxOpRef != null ? self.m_fluxOpRef.GetType() : null;
                if (opType == typeof(FluxOp_ItemLaunch)) opIndex = (byte)FluxC.FluxOpIndex.FluxOp_ItemLaunch;
                else if (opType == typeof(FluxOp_Jump)) opIndex = (byte)FluxC.FluxOpIndex.FluxOp_Jump;
                else if (opType == typeof(FluxOp_TreasureLaunch)) opIndex = (byte)FluxC.FluxOpIndex.FluxOp_TreasureLaunch;
                else opIndex = (byte)FluxC.FluxOpIndex.Invalid;
                a_serializer.AddByte(14, ref opIndex, 0);
            } else {
                a_serializer.AddByte(14, ref opIndex, 0);
                switch ((FluxC.FluxOpIndex)opIndex) {
                    case FluxC.FluxOpIndex.FluxOp_ItemLaunch:
                        self.m_fluxOpRef = self.m_fluxOpRef is FluxOp_ItemLaunch itemLaunch ? itemLaunch : new FluxOp_ItemLaunch();
                        break;
                    case FluxC.FluxOpIndex.FluxOp_Jump:
                        self.m_fluxOpRef = self.m_fluxOpRef is FluxOp_Jump jump ? jump : new FluxOp_Jump(0f);
                        break;
                    case FluxC.FluxOpIndex.FluxOp_TreasureLaunch:
                        self.m_fluxOpRef = self.m_fluxOpRef is FluxOp_TreasureLaunch treasureLaunch ? treasureLaunch : new FluxOp_TreasureLaunch();
                        break;
                }
            }
            if (a_serializer.IsReading && opIndex >= (byte)FluxC.FluxOpIndex.Invalid) self.m_fluxOpRef = null;
            if (opIndex == (byte)FluxC.FluxOpIndex.Invalid) return;
            if (self.m_fluxOpRef == null) return;
            self.m_fluxOpRef.Serialize(a_serializer);
        }

        [Restores(FC, "GetNew")]
        public static FluxC Component_GetNew(bool a_disableMovement) {
            FluxC component = default;
            component.DisableMovement = a_disableMovement;
            component.FluxId = FluxModule.NEXT_FLUX_ID++;
            return component;
        }

        // True when the operator has finished (or there is none). Native inlines FluxOperator.Tick.
        [Restores(FC, "Tick")]
        public static bool Component_Tick(ref FluxC self, float a_timeDelta) {
            FluxOperator op = self.m_fluxOpRef;
            if (op == null) return true;
            return op.Tick(a_timeDelta, self.ActorId);
        }

        [Restores(FC, "OnEnd")]
        public static void Component_OnEnd(ref FluxC self) {
            FluxOperator op = self.m_fluxOpRef;
            if (op == null) return;
            op.OnEnd(self.ActorId);
        }

        [Restores(FC, "OnFluxRemove")]
        public static void Component_OnFluxRemove(ref FluxC self, bool a_isOnReplace) {
            FluxOperator op = self.m_fluxOpRef;
            if (op == null) return;
            op.OnFluxRemove(self.ActorId, a_isOnReplace);
        }

        [Restores(FC, "Evaluate")]
        public static void Component_Evaluate(ref FluxC self, ref FluxVisData a_fluxVisData, Transform a_transform, ActorVisual a_actorVisual) {
            if (a_transform == null) return;
            self.m_fluxOpRef.Evaluate(self.ActorId, ref a_fluxVisData, a_transform, a_actorVisual);
        }

        // ======================= FluxSystem =======================

        [Restores(FS, ".ctor")]
        public static void System_Ctor(FluxSystem self) {
            // base("FLUX"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "FLUX";
            self.ProfileMarker = new ProfilerMarker("FLUX System");
        }

        [Restores(FS, "TickInternal")]
        public static void System_TickInternal(FluxSystem self) {
            self.Data.ActorCache.Clear();
            FluxC.Components.GetActors(self.Data.ActorCache);
            float deltaTime = SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
            foreach (int actorId in self.Data.ActorCache) {
                FluxC fluxC = FluxC.Components.Get(actorId);
                if (!fluxC.Tick(deltaTime)) {
                    FluxC.Components.Commit(fluxC, true);
                    continue;
                }
                fluxC.OnEnd();
                FluxSystem.RemoveFluxComponent(actorId, false);
            }
        }

        [Restores(FS, "RemoveFluxComponent")]
        public static void System_RemoveFluxComponent(int actorId, bool a_isOnReplace) {
            FluxC fluxC = FluxC.Components.Get(actorId);
            fluxC.OnFluxRemove(a_isOnReplace);
            FluxC.Components.Remove(actorId, false);
        }

        // a_isBlattable is not read by the native code. Native inlines Component.GetNew.
        [Restores(FS, "DoFlux")]
        public static void System_DoFlux(FluxOperator a_fluxOp, int a_actorID, bool a_isBlattable, bool a_disableMovement) {
            FluxC fluxC = FluxC.GetNew(a_disableMovement);
            fluxC.ActivateFluxOperator(a_fluxOp, a_actorID);
            if (FluxC.Components.Has(a_actorID)) FluxSystem.RemoveFluxComponent(a_actorID, true);
            FluxC.Components.Add(a_actorID, fluxC, false, false);
            _ = FluxC.Components.Actors.Count; // read and discarded natively
        }

        // ======================= FluxOperatorCurves =======================

        [Restores(FCU, ".ctor")]
        public static void Curves_Ctor(FluxOperatorCurves self) { }

        [Restores(FCU, "SerializeChild")]
        public static void Curves_SerializeChild(FluxOperatorCurves self, Serializer a_serializer) {
            a_serializer.AddFloat(14, ref self.m_lifeTime, 0f);
            a_serializer.AddFloat(14, ref FluxOperatorCurves.__f_m_lifeSpan(self), 0f);
        }

        [Restores(FCU, "TickInternal")]
        public static bool Curves_TickInternal(FluxOperatorCurves self, float a_timeDelta, int a_actorID) {
            self.m_lifeTime = a_timeDelta / FluxOperatorCurves.__f_m_lifeSpan(self) + self.m_lifeTime;
            return self.m_lifeTime >= 1f;
        }

        // Each curve that is set adds curve(alpha) * scaler to its axis.
        [Restores(FCU, "EvaluatePosCurves")]
        public static void Curves_EvaluatePosCurves(FluxOperatorCurves self, ref Vector3 a_pos, AnimationCurve a_curveX, AnimationCurve a_curveY,
            AnimationCurve a_curveZ, Vector3 a_scaler, float a_alpha) {
            if (a_curveX != null) a_pos.x = a_curveX.Evaluate(a_alpha) * a_scaler.x + a_pos.x;
            if (a_curveY != null) a_pos.y = a_curveY.Evaluate(a_alpha) * a_scaler.y + a_pos.y;
            if (a_curveZ != null) a_pos.z = a_curveZ.Evaluate(a_alpha) * a_scaler.z + a_pos.z;
        }

        // The curves give euler angles (degrees, zero where a curve is missing) applied on top of the rotation.
        [Restores(FCU, "EvaluateRotCurves")]
        public static void Curves_EvaluateRotCurves(FluxOperatorCurves self, ref Quaternion a_rot, AnimationCurve a_curveX, AnimationCurve a_curveY,
            AnimationCurve a_curveZ, Vector3 a_scaler, float a_alpha) {
            Vector3 euler = Vector3.zero;
            if (a_curveX != null) euler.x = a_curveX.Evaluate(a_alpha) * a_scaler.x;
            if (a_curveY != null) euler.y = a_curveY.Evaluate(a_alpha) * a_scaler.y;
            if (a_curveZ != null) euler.z = a_curveZ.Evaluate(a_alpha) * a_scaler.z;
            a_rot = a_rot * Quaternion.Euler(euler);
        }

        // Each curve that is set replaces its axis with curve(alpha) * scaler.
        [Restores(FCU, "EvaluateScaleCurves")]
        public static void Curves_EvaluateScaleCurves(FluxOperatorCurves self, ref Vector3 a_scale, AnimationCurve a_curveX, AnimationCurve a_curveY,
            AnimationCurve a_curveZ, Vector3 a_scaler, float a_alpha) {
            if (a_curveX != null) a_scale.x = a_curveX.Evaluate(a_alpha) * a_scaler.x;
            if (a_curveY != null) a_scale.y = a_curveY.Evaluate(a_alpha) * a_scaler.y;
            if (a_curveZ != null) a_scale.z = a_curveZ.Evaluate(a_alpha) * a_scaler.z;
        }

        // ======================= FluxOp_ItemAppear =======================

        // The pop-in lasts a random 0.8 .. 1.2 seconds (Rando.global.NextFloat(0.8f, 1.2f) inlined natively).
        [Restores(FIA, ".ctor")]
        public static void ItemAppear_Ctor(FluxOp_ItemAppear self, float a_delay) {
            self.Init(a_delay);
            self.SetCurveParams(Rando.global.NextFloat(0.8f, 1.2f));
        }

        [Restores(FIA, "PrimeVisualData")]
        public static VisSync ItemAppear_PrimeVisualData(FluxOp_ItemAppear self, int a_actorId, ref FluxVisData a_fluxVisData)
            => VisSync.VISUAL_ACTOR_TRANSFORM;

        [Restores(FIA, "OnFluxRemove")]
        public static void ItemAppear_OnFluxRemove(FluxOp_ItemAppear self, int a_actorId, bool a_isOnReplace) {
            if (!FluxVisuals.GetFluxVisualTargetTransform(a_actorId, self.IsRootTransformOperation, out Transform transform, out ActorVisual actorVisual)) return;
            transform.localScale = Vector3.one;
            actorVisual.NeedsScaleReset = false;
        }

        // Native inlines EvaluatePosCurves (Y only) and EvaluateScaleCurves; EvaluateRotCurves is a real call.
        [Restores(FIA, "Evaluate")]
        public static void ItemAppear_Evaluate(FluxOp_ItemAppear self, int a_targetId, ref FluxVisData a_fluxVisData, Transform a_transform, ActorVisual a_actorVisual) {
            Vector3 position = a_transform.position;
            Quaternion rotation = a_transform.rotation;
            Vector3 scale = a_transform.localScale;
            float alpha = Mathf.Clamp01(self.m_lifeTime);
            self.EvaluatePosCurves(ref position, null, SingletonManager<ContentLibraries>.Instance.LibraryFluxResources.itemAppearPosY, null,
                Vector3.one * 0.3f, alpha);
            self.EvaluateRotCurves(ref rotation, SingletonManager<ContentLibraries>.Instance.LibraryFluxResources.itemAppearRotationWobble, null, null,
                Vector3.one * 8f, alpha);
            self.EvaluateScaleCurves(ref scale,
                SingletonManager<ContentLibraries>.Instance.LibraryFluxResources.itemAppearScaleXZ,
                SingletonManager<ContentLibraries>.Instance.LibraryFluxResources.itemAppearScaleY,
                SingletonManager<ContentLibraries>.Instance.LibraryFluxResources.itemAppearScaleXZ,
                Vector3.one, alpha);
            a_transform.position = position;
            a_transform.rotation = rotation;
            a_transform.localScale = scale;
            a_actorVisual.NeedsScaleReset = true;
        }

        [Restores(FIA, "Create")]
        public static void ItemAppear_Create(int a_actorId) {
            FluxSystem.DoFlux(new FluxOp_ItemAppear(0f), a_actorId, false, false);
        }

        // ======================= FluxOp_GenericTouchSquish =======================

        [Restores(FTS, ".cctor")]
        public static void TouchSquish_Cctor() {
            FluxOp_GenericTouchSquish.__f_s_duration() = 0.9f;
            FluxOp_GenericTouchSquish.__f_s_squishTimeIn() = 0.08f;
            FluxOp_GenericTouchSquish.__f_s_squishToScale() = 0.875f;
        }

        [Restores(FTS, ".ctor")]
        public static void TouchSquish_Ctor(FluxOp_GenericTouchSquish self, float a_delay) => self.Init(a_delay);

        [Restores(FTS, "TickInternal")]
        public static bool TouchSquish_TickInternal(FluxOp_GenericTouchSquish self, float a_timeDelta, int a_actorID) {
            self.m_lifeTime = a_timeDelta / FluxOp_GenericTouchSquish.__f_s_duration() + self.m_lifeTime;
            return self.m_lifeTime >= 1f;
        }

        [Restores(FTS, "PrimeVisualData")]
        public static VisSync TouchSquish_PrimeVisualData(FluxOp_GenericTouchSquish self, int a_actorId, ref FluxVisData a_fluxVisData)
            => VisSync.VISUAL_ACTOR_TRANSFORM;

        [Restores(FTS, "OnFluxRemove")]
        public static void TouchSquish_OnFluxRemove(FluxOp_GenericTouchSquish self, int a_actorId, bool a_isOnReplace) {
            if (!FluxVisuals.GetFluxVisualTargetTransform(a_actorId, self.IsRootTransformOperation, out Transform transform, out ActorVisual actorVisual)) return;
            transform.localScale = Vector3.one;
            actorVisual.NeedsScaleReset = false;
        }

        // Squash down to s_squishToScale during the first s_squishTimeIn of the life time, then spring back with an
        // elastic ease-out (2^(-10u) * sin((u - 0.075) * 2pi / 0.3) + 1). X/Z bulge by the amount Y loses.
        [Restores(FTS, "Evaluate")]
        public static void TouchSquish_Evaluate(FluxOp_GenericTouchSquish self, int a_targetId, ref FluxVisData a_fluxVisData, Transform a_transform, ActorVisual a_actorVisual) {
            float alpha = Mathf.Clamp01(self.m_lifeTime);
            float timeIn = FluxOp_GenericTouchSquish.__f_s_squishTimeIn();
            float outAlpha = Mathf.Clamp01((timeIn + 1f) * alpha - timeIn);
            float sine = MathF.Sin((outAlpha - 0.075f) * 6.2831855f / 0.3f);
            float ease = sine * MathF.Pow(2f, outAlpha * -10f) + 1f;
            if (FluxOp_GenericTouchSquish.__f_s_squishTimeIn() > alpha)
                ease = Mathf.Clamp01(self.m_lifeTime / FluxOp_GenericTouchSquish.__f_s_squishTimeIn()) * -1f + 1f;
            float squishTo = FluxOp_GenericTouchSquish.__f_s_squishToScale();
            float bulge = 1f - squishTo;
            float xz = (0f - bulge) * ease + bulge + 1f;
            float y = ease * ease * (1f - squishTo) + squishTo;
            a_transform.localScale = new Vector3(xz, y, xz);
            a_actorVisual.NeedsScaleReset = true;
        }

        // ======================= GlobalVars_Flux =======================

        [Restores(GV, ".ctor")]
        public static void GlobalVars_Ctor(GlobalVars_Flux self) {
            self.Throw_MaxThrowDistance = 4;
            self.Throw_CloseDistance = 0.75f;
            self.Throw_FarDistance = 0.23f;
            self.Throw_Curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        }

        // Native looks up the item's ItemActorType.OverrideItemSound and then ignores it: every path returns HitAudio
        // (a_hitId is not read).
        [Restores(GV, "GetHitAudio")]
        public static SoundData GlobalVars_GetHitAudio(GlobalVars_Flux self, int a_itemId, int a_hitId) {
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_itemId, out Actor actor)
                && Actor.__f_m_actorType(actor) is ItemActorType itemType
                && itemType.OverrideItemSound != null) {
            }
            return self.HitAudio;
        }

        // The item type's own sound set first (SoundData_Item.GetSFXByType inlined natively), else the global default.
        [Restores(GV, "GetThrowAudio")]
        public static SoundData GlobalVars_GetThrowAudio(GlobalVars_Flux self, int a_itemId, SoundData_Item.ItemSoundType a_type) {
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_itemId, out Actor actor)
                && Actor.__f_m_actorType(actor) is ItemActorType itemType
                && itemType.OverrideItemSound != null) {
                SoundData sound = itemType.OverrideItemSound.GetSFXByType(a_type);
                if (sound != null) return sound;
            }
            switch (a_type) {
                case SoundData_Item.ItemSoundType.HIT_SURFACE: return self.LandOnGroundAudio;
                case SoundData_Item.ItemSoundType.THROW: return self.ThrowAudio;
                case SoundData_Item.ItemSoundType.THROW_HIT: return self.HitAudio;
                default: throw new ArgumentOutOfRangeException("a_type", a_type, null);
            }
        }

        // ======================= LogicElement_Flux =======================

        [Restores(LEF, ".ctor")]
        public static void LogicFlux_Ctor(LogicElement_Flux self) { }

        [Restores(LEF, "CanExecute")]
        public static bool LogicFlux_CanExecute<T>(LogicElement_Flux self, T a_owner) where T : ILogicOwner => true;

        // Starts the configured flux on the agent; an unknown type starts nothing. Always done and successful.
        [Restores(LEF, "Execute")]
        public static bool LogicFlux_Execute<T>(LogicElement_Flux self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            FluxOperator op;
            switch (LogicElement_Flux.__f_m_fluxType(self)) {
                case LogicElement_Flux.FluxType.TouchSquish: op = new FluxOp_GenericTouchSquish(0f); break;
                case LogicElement_Flux.FluxType.JumpAppear: op = new FluxOp_Jump(0f); break;
                case LogicElement_Flux.FluxType.ItemAppear: op = new FluxOp_ItemAppear(0f); break;
                default:
                    a_success = true;
                    return true;
            }
            FluxSystem.DoFlux(op, a_owner.Agent, false, false);
            a_success = true;
            return true;
        }

        // ======================= NetworkMessage_Flux =======================

        [Restores(NMF, ".ctor")]
        public static void Message_Ctor(NetworkMessage_Flux self) { }

        // Target id, one FluxType byte, then the operator's own data (FluxOperator.Serialize inlined natively).
        [Restores(NMF, "Serialize")]
        public static byte[] Message_Serialize(NetworkMessage_Flux self) {
            SerializerNetworkWrite writer = new SerializerNetworkWrite();
            writer.BinaryWriter.Write(self.TargetId);
            FluxOperator op = self.FluxOperator;
            NetworkMessage_Flux.FluxType type;
            if (op is FluxOp_Jump) type = NetworkMessage_Flux.FluxType.JUMP;
            else if (op is FluxOp_ItemLaunch) type = NetworkMessage_Flux.FluxType.ITEM_LAUNCH;
            else if (op is FluxOp_GenericTouchSquish) type = NetworkMessage_Flux.FluxType.SQUISH;
            else if (op is FluxOp_MultiPointJump) type = NetworkMessage_Flux.FluxType.MULTI_JUMP;
            else if (op is FluxOp_ItemAppear) type = NetworkMessage_Flux.FluxType.ITEM_APPEAR;
            else if (op is FluxOp_Throw) type = NetworkMessage_Flux.FluxType.THROW;
            else if (op is FluxOp_Collectable) type = NetworkMessage_Flux.FluxType.COLLECTABLE;
            else if (op is FluxOp_TreasureLaunch) type = NetworkMessage_Flux.FluxType.TREASURE_LAUNCH;
            else type = NetworkMessage_Flux.FluxType.NONE;
            writer.BinaryWriter.Write((byte)type);
            if (type != NetworkMessage_Flux.FluxType.NONE) self.FluxOperator.Serialize(writer);
            writer.BinaryWriter.Flush();
            return writer.MemoryStream.ToArray();
        }

        [Restores(NMF, "DeserializeMessage")]
        public static void Message_DeserializeMessage(NetworkMessage_Flux self, byte[] a_bytes) {
            SerializerNetworkRead reader = new SerializerNetworkRead(a_bytes);
            self.TargetId = reader.BinaryReader.ReadInt32();
            switch ((NetworkMessage_Flux.FluxType)reader.BinaryReader.ReadByte()) {
                case NetworkMessage_Flux.FluxType.JUMP: self.FluxOperator = new FluxOp_Jump(0f); break;
                case NetworkMessage_Flux.FluxType.MULTI_JUMP: self.FluxOperator = new FluxOp_MultiPointJump(); break;
                case NetworkMessage_Flux.FluxType.ITEM_LAUNCH: self.FluxOperator = new FluxOp_ItemLaunch(); break;
                case NetworkMessage_Flux.FluxType.SQUISH: self.FluxOperator = new FluxOp_GenericTouchSquish(0f); break;
                case NetworkMessage_Flux.FluxType.ITEM_APPEAR: self.FluxOperator = new FluxOp_ItemAppear(0f); break;
                case NetworkMessage_Flux.FluxType.THROW: self.FluxOperator = new FluxOp_Throw(); break;
                case NetworkMessage_Flux.FluxType.COLLECTABLE: self.FluxOperator = new FluxOp_Collectable(); break;
                case NetworkMessage_Flux.FluxType.TREASURE_LAUNCH: self.FluxOperator = new FluxOp_TreasureLaunch(); break;
                default: self.FluxOperator = null; break;
            }
            if (self.FluxOperator != null) self.FluxOperator.Serialize(reader);
        }

        // ======================= FluxBind =======================

        [Restores(FBIND, ".ctor")]
        public static void FluxBind_Ctor(FluxBind self) { }
    }

    // FluxVisuals: the visual sub module that plays the flux operators on the actor visuals.
    public static class RestoredFluxCoreVisuals {
        const string FV = "Core.Visuals.FluxVisuals";
        const string FVD = "Core.Visuals.FluxVisuals/FluxVisData";

        [Restores(FVD, ".ctor")]
        public static void VisData_Ctor(FluxVisData self) {
            self.m_startPos = Vector3.zero;
            self.m_startRot = Quaternion.identity;
            self.m_startScale = Vector3.one;
        }

        [Restores(FV, ".cctor")]
        public static void Cctor() {
            FluxVisuals.m_actorCache = new List<int>();
            FluxVisuals.m_actorToFluxVisData = new Dictionary<int, FluxVisData>();
            FluxVisuals.m_toRemove = new List<int>();
        }

        [Restores(FV, ".ctor")]
        public static void Ctor(FluxVisuals self) { }

        [Restores(FV, "OnGameExitInternal")]
        public static void OnGameExitInternal(FluxVisuals self) { }

        [Restores(FV, "OnLevelChangedInternal")]
        public static void OnLevelChangedInternal(FluxVisuals self, ELocalPlayerId a_playerId) { }

        // Drops the vis data of actors that no longer have a flux component, then primes (start pose) every flux
        // whose id is new: an actor keeps its FluxVisData object when one flux replaces another.
        [Restores(FV, "FluxPreUpdate")]
        public static void FluxPreUpdate() {
            FluxVisData fd = null;
            FluxVisuals.m_actorCache.Clear();
            FluxC.Components.GetActors(FluxVisuals.m_actorCache);
            FluxVisuals.m_toRemove.Clear();
            foreach (KeyValuePair<int, FluxVisData> entry in FluxVisuals.m_actorToFluxVisData) {
                if (FluxVisuals.m_actorCache.Contains(entry.Key)) continue;
                FluxVisuals.m_toRemove.Add(entry.Key);
            }
            foreach (int actorId in FluxVisuals.m_toRemove) FluxVisuals.m_actorToFluxVisData.Remove(actorId);

            foreach (int actorId in FluxVisuals.m_actorCache) {
                FluxC fluxC = FluxC.Components.Get(actorId);
                if (FluxVisuals.m_actorToFluxVisData.TryGetValue(actorId, out fd) && fd.m_fluxId == fluxC.FluxId) continue;
                if (fd == null) fd = new FluxVisData();
                fd.m_fluxId = fluxC.FluxId;
                switch (fluxC.m_fluxOpRef.PrimeVisualData(actorId, ref fd)) {
                    case VisSync.SIM:
                        FluxVisuals.PrimeFromSim(actorId, ref fd);
                        break;
                    case VisSync.VISUAL_ACTOR_TRANSFORM:
                        if (!FluxVisuals.PrimeFromVisualActorTransform(actorId, fluxC, ref fd)) FluxVisuals.PrimeFromSim(actorId, ref fd);
                        break;
                    case VisSync.FLUX_PIVOT:
                        if (!FluxVisuals.PrimeFromVisualFluxPivot(actorId, ref fd)) FluxVisuals.PrimeFromSim(actorId, ref fd);
                        break;
                }
                FluxVisuals.m_actorToFluxVisData[actorId] = fd;
            }
        }

        [Restores(FV, "PrimeFromSim")]
        public static bool PrimeFromSim(int actorId, ref FluxVisData fd) {
            fd.m_startScale = Vector3.one;
            if (PosC.Components.TryGet(actorId, out PosC posC) && RotC.Components.TryGet(actorId, out RotC rotC)) {
                fd.m_startPos = posC.UnityWorldPosition;
                fd.m_startRot = rotC.Rotation;
                return true;
            }
            fd.m_startPos = Vector3.zero;
            fd.m_startRot = Quaternion.identity;
            Log.Error("ERROR: couldn't get sim pos/rot", null);
            return false;
        }

        [Restores(FV, "PrimeFromVisualActorTransform")]
        public static bool PrimeFromVisualActorTransform(int actorId, FluxC a_fluxComponent, ref FluxVisData fd) {
            if (!FluxVisuals.GetFluxVisualTargetTransform(actorId, a_fluxComponent.m_fluxOpRef.IsRootTransformOperation, out Transform transform,
                    out ActorVisual actorVisual)) return false;
            fd.m_startPos = transform.position;
            fd.m_startRot = transform.rotation;
            fd.m_startScale = transform.localScale;
            return true;
        }

        [Restores(FV, "PrimeFromVisualFluxPivot")]
        public static bool PrimeFromVisualFluxPivot(int actorId, ref FluxVisData fd) {
            if (!SingletonManager<VisualManager>.Instance.TryGetModule(out ActorVisuals actorVisuals)) return false;
            if (!actorVisuals.TryGetVisualForActor(actorId, out ActorVisual actorVisual)) return false;
            if (actorVisual == null) return false;
            Transform pivot = actorVisual.GetFluxPivot();
            fd.m_startPos = pivot.position;
            fd.m_startRot = pivot.rotation;
            fd.m_startScale = pivot.localScale;
            return true;
        }

        // Native inlines Component.Evaluate (skips a destroyed transform).
        [Restores(FV, "DoUpdate")]
        public static void DoUpdate(FluxVisuals self, float a_deltaTime) {
            FluxVisData fd = null;
            foreach (int actorId in FluxVisuals.m_actorCache) {
                if (!FluxVisuals.m_actorToFluxVisData.TryGetValue(actorId, out fd)) continue;
                if (!FluxC.Components.TryGet(actorId, out FluxC fluxC)) {
                    FluxVisuals.RemoveFluxVisData(actorId);
                    continue;
                }
                if (!FluxVisuals.GetFluxVisualTargetTransform(actorId, fluxC.m_fluxOpRef.IsRootTransformOperation, out Transform transform,
                        out ActorVisual actorVisual)) continue;
                fluxC.Evaluate(ref fd, transform, actorVisual);
            }
        }

        [Restores(FV, "RemoveFluxVisData")]
        public static void RemoveFluxVisData(int actorId) => FluxVisuals.m_actorToFluxVisData.Remove(actorId);

        // The transform a flux drives: the visual's FluxBind target unless the operator works on the root transform
        // (or the visual has no FluxBind). False when the actor has no visual.
        [Restores(FV, "GetFluxVisualTargetTransform")]
        public static bool GetFluxVisualTargetTransform(int a_actorId, bool a_forceRootTransform, out Transform a_outTransform, out ActorVisual a_actorVisual) {
            if (!SingletonManager<VisualManager>.Instance.TryGetModule(out ActorVisuals actorVisuals)
                || !actorVisuals.TryGetVisualForActor(a_actorId, out ActorVisual actorVisual)) {
                a_outTransform = null;
                a_actorVisual = null;
                return false;
            }
            a_actorVisual = actorVisual;
            if (!a_forceRootTransform && actorVisual.TryGetBindComponent(out FluxBind fluxBindComp)) {
                if (fluxBindComp.TargetTransform != null) {
                    a_outTransform = fluxBindComp.TargetTransform;
                    return true;
                }
                Log.Error("fluxBindComp.TargetTransform == null on " + fluxBindComp.gameObject.name, fluxBindComp.transform);
                a_outTransform = actorVisual.transform;
                return true;
            }
            a_outTransform = actorVisual.transform;
            return true;
        }
    }
}
