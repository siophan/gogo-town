using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Networking;
using Core.Serialization;
using Core.Utils;
using Core.Visuals.Types.Components;
using UnityEngine;
using CompEvents = Core.Actors.ComponentManagerEvents.ComponentEvents;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.States {
    // Actor plumbing the visual layer depends on: component change events, rotation / attach / footprint
    // component helpers, visual binds and a few small extensions, translated from native code.
    public static class RestoredActorPlumbing {
        // ================= component collection plumbing =================
        // ---- RotationModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.RotationModule/Component", ".cctor")]
        public static void RotationModule_Component_Cctor() {
            var collection = new ComponentCollection<RotationModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            RotationModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.RotationModule/Component", "get_SystemType")]
        public static Type RotationModule_Component_SystemType(ref RotationModule.Component self) => typeof(RotationModule.Component);

        [Restores("Core.Actors.Modules.RotationModule/Component", "TryGet")]
        public static bool RotationModule_Component_TryGet(ref RotationModule.Component self, int a_actorId) => RotationModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.RotationModule/Component", "Remove")]
        public static void RotationModule_Component_Remove(ref RotationModule.Component self, int a_actorId) => RotationModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.RotationModule/Component", "Add")]
        public static void RotationModule_Component_Add(ref RotationModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            RotationModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.RotationModule/Component", "Commit")]
        public static void RotationModule_Component_Commit(ref RotationModule.Component self, bool a_triggerChangeEvent) =>
            RotationModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.RotationModule/Component", "TryGetInChildren")]
        public static bool RotationModule_Component_TryGetInChildren(ref RotationModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = RotationModule.Component.Components.TryGetInChildren(a_parentId, out RotationModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.RotationModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> RotationModule_Component_GetComponentsCopy(ref RotationModule.Component self) =>
            ComponentCollection<RotationModule.Component>.GetComponentsCopy(RotationModule.Component.Components);

        [Restores("Core.Actors.Modules.RotationModule/Component", "WriteComponents")]
        public static void RotationModule_Component_WriteComponents(ref RotationModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<RotationModule.Component>.WriteComponents(RotationModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.RotationModule/Component", "SetComponents")]
        public static void RotationModule_Component_SetComponents(ref RotationModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<RotationModule.Component>.SetComponents(RotationModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.RotationModule/Component", "ClearComponents")]
        public static void RotationModule_Component_ClearComponents(ref RotationModule.Component self) => RotationModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.RotationModule/Component", "Dispose")]
        public static void RotationModule_Component_Dispose(ref RotationModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.RotationModule/Component", "Serialize")]
        public static void RotationModule_Component_Serialize(ref RotationModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.RotationModule/Component", "SetDefaultValues")]
        public static void RotationModule_Component_SetDefaultValues(ref RotationModule.Component self) { }

        [Restores("Core.Actors.Modules.RotationModule/Component", "GetValue")]
        public static TValue RotationModule_Component_GetValue<TValue>(ref RotationModule.Component self, string a_command, TValue a_default) => a_default; // approx: debug-console lookup

        // ---- VisualTransformAttachModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", ".cctor")]
        public static void VisualTransformAttachModule_Component_Cctor() {
            var collection = new ComponentCollection<VisualTransformAttachModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            VisualTransformAttachModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "get_SystemType")]
        public static Type VisualTransformAttachModule_Component_SystemType(ref VisualTransformAttachModule.Component self) => typeof(VisualTransformAttachModule.Component);

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "TryGet")]
        public static bool VisualTransformAttachModule_Component_TryGet(ref VisualTransformAttachModule.Component self, int a_actorId) => VisualTransformAttachModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "Remove")]
        public static void VisualTransformAttachModule_Component_Remove(ref VisualTransformAttachModule.Component self, int a_actorId) => VisualTransformAttachModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "Add")]
        public static void VisualTransformAttachModule_Component_Add(ref VisualTransformAttachModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            VisualTransformAttachModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "Commit")]
        public static void VisualTransformAttachModule_Component_Commit(ref VisualTransformAttachModule.Component self, bool a_triggerChangeEvent) =>
            VisualTransformAttachModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "TryGetInChildren")]
        public static bool VisualTransformAttachModule_Component_TryGetInChildren(ref VisualTransformAttachModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = VisualTransformAttachModule.Component.Components.TryGetInChildren(a_parentId, out VisualTransformAttachModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> VisualTransformAttachModule_Component_GetComponentsCopy(ref VisualTransformAttachModule.Component self) =>
            ComponentCollection<VisualTransformAttachModule.Component>.GetComponentsCopy(VisualTransformAttachModule.Component.Components);

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "WriteComponents")]
        public static void VisualTransformAttachModule_Component_WriteComponents(ref VisualTransformAttachModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<VisualTransformAttachModule.Component>.WriteComponents(VisualTransformAttachModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "SetComponents")]
        public static void VisualTransformAttachModule_Component_SetComponents(ref VisualTransformAttachModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<VisualTransformAttachModule.Component>.SetComponents(VisualTransformAttachModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "ClearComponents")]
        public static void VisualTransformAttachModule_Component_ClearComponents(ref VisualTransformAttachModule.Component self) => VisualTransformAttachModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "Dispose")]
        public static void VisualTransformAttachModule_Component_Dispose(ref VisualTransformAttachModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "Serialize")]
        public static void VisualTransformAttachModule_Component_Serialize(ref VisualTransformAttachModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "SetDefaultValues")]
        public static void VisualTransformAttachModule_Component_SetDefaultValues(ref VisualTransformAttachModule.Component self) { }

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "GetValue")]
        public static TValue VisualTransformAttachModule_Component_GetValue<TValue>(ref VisualTransformAttachModule.Component self, string a_command, TValue a_default) => a_default; // approx: debug-console lookup

        // ---- FootprintModule.Component collection plumbing (forwarded to its static ComponentCollection) ----
        [Restores("Core.Actors.Modules.FootprintModule/Component", ".cctor")]
        public static void FootprintModule_Component_Cctor() {
            var collection = new ComponentCollection<FootprintModule.Component>();
            collection.SerializedComponentId = (SerializedComponentId)(-1);
            FootprintModule.Component.Components = collection;
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "get_SystemType")]
        public static Type FootprintModule_Component_SystemType(ref FootprintModule.Component self) => typeof(FootprintModule.Component);

        [Restores("Core.Actors.Modules.FootprintModule/Component", "TryGet")]
        public static bool FootprintModule_Component_TryGet(ref FootprintModule.Component self, int a_actorId) => FootprintModule.Component.Components.TryGet(a_actorId, out self);

        [Restores("Core.Actors.Modules.FootprintModule/Component", "Remove")]
        public static void FootprintModule_Component_Remove(ref FootprintModule.Component self, int a_actorId) => FootprintModule.Component.Components.Remove(a_actorId);

        [Restores("Core.Actors.Modules.FootprintModule/Component", "Add")]
        public static void FootprintModule_Component_Add(ref FootprintModule.Component self, int a_actorId, bool a_replaceIfExists) =>
            FootprintModule.Component.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores("Core.Actors.Modules.FootprintModule/Component", "Commit")]
        public static void FootprintModule_Component_Commit(ref FootprintModule.Component self, bool a_triggerChangeEvent) =>
            FootprintModule.Component.Components.Commit(self, a_triggerChangeEvent);

        [Restores("Core.Actors.Modules.FootprintModule/Component", "TryGetInChildren")]
        public static bool FootprintModule_Component_TryGetInChildren(ref FootprintModule.Component self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = FootprintModule.Component.Components.TryGetInChildren(a_parentId, out FootprintModule.Component child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "GetComponentsCopy")]
        public static Dictionary<int, IActorComponent> FootprintModule_Component_GetComponentsCopy(ref FootprintModule.Component self) =>
            ComponentCollection<FootprintModule.Component>.GetComponentsCopy(FootprintModule.Component.Components);

        [Restores("Core.Actors.Modules.FootprintModule/Component", "WriteComponents")]
        public static void FootprintModule_Component_WriteComponents(ref FootprintModule.Component self, Serializer a_serializer, int a_version) =>
            ComponentCollection<FootprintModule.Component>.WriteComponents(FootprintModule.Component.Components, a_serializer, a_version);

        [Restores("Core.Actors.Modules.FootprintModule/Component", "SetComponents")]
        public static void FootprintModule_Component_SetComponents(ref FootprintModule.Component self, Dictionary<int, IActorComponent> a_components) =>
            ComponentCollection<FootprintModule.Component>.SetComponents(FootprintModule.Component.Components, a_components);

        [Restores("Core.Actors.Modules.FootprintModule/Component", "ClearComponents")]
        public static void FootprintModule_Component_ClearComponents(ref FootprintModule.Component self) => FootprintModule.Component.Components.ClearComponents();

        [Restores("Core.Actors.Modules.FootprintModule/Component", "Dispose")]
        public static void FootprintModule_Component_Dispose(ref FootprintModule.Component self) => self.Commit(true);

        [Restores("Core.Actors.Modules.FootprintModule/Component", "Serialize")]
        public static void FootprintModule_Component_Serialize(ref FootprintModule.Component self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores("Core.Actors.Modules.FootprintModule/Component", "SetDefaultValues")]
        public static void FootprintModule_Component_SetDefaultValues(ref FootprintModule.Component self) { }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "GetValue")]
        public static TValue FootprintModule_Component_GetValue<TValue>(ref FootprintModule.Component self, string a_command, TValue a_default) => a_default; // approx: debug-console lookup


        // ================= RotationModule =================
        [Restores("Core.Actors.Modules.RotationModule", ".ctor")]
        public static void RotationModule_Ctor(RotationModule self) => self.Name = "Rotation";

        [Restores("Core.Actors.Modules.RotationModule", "get_Components")]
        public static ComponentCollection<RotationModule.Component> RotationModule_Components() => RotationModule.Component.Components;

        [Restores("Core.Actors.Modules.RotationModule", "get_Id")]
        public static string RotationModule_Id(RotationModule self) => self.Name;

        [Restores("Core.Actors.Modules.RotationModule", "get_Rand")]
        public static Rando RotationModule_Rand() => RotationModule.__f_s_rando() ??= new Rando();

        // Starting yaw: random multiple of 1 degree, a fixed euler, or identity.
        [Restores("Core.Actors.Modules.RotationModule", "InitInternal")]
        public static void RotationModule_InitInternal(RotationModule self, Actor a_actor) {
            Quaternion rotation = Quaternion.identity;
            if (RotationModule.__f_m_randomStartingRotation(self))
                rotation = Quaternion.Euler(0f, RotationModule.Rand.Next() % 360, 0f);
            else if (RotationModule.__f_m_specificStartingRotation(self))
                rotation = Quaternion.Euler(RotationModule.__f_m_startingRotation(self));
            var component = new RotationModule.Component { LocalRotation = Quaternion.identity, Rotation = rotation };
            RotationModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ================= RotationModule.Component =================
        // Rotation is inherited from the parent, LocalRotation is this actor's own; world = inherited * local.
        [Restores("Core.Actors.Modules.RotationModule/Component", "get_WorldRotation")]
        public static Quaternion Rotation_WorldRotation(ref RotationModule.Component self) => self.Rotation * self.LocalRotation;

        [Restores("Core.Actors.Modules.RotationModule/Component", "get_Heading")]
        public static Vector3 Rotation_Heading(ref RotationModule.Component self) => self.WorldRotation * Vector3.forward;

        [Restores("Core.Actors.Modules.RotationModule/Component", "IsNearOne")]
        public static bool Rotation_IsNearOne(ref RotationModule.Component self, float value, float tolerance) =>
            tolerance > Mathf.Abs(value - 1f);

        [Restores("Core.Actors.Modules.RotationModule/Component", "ToString")]
        public static string Rotation_ToString(ref RotationModule.Component self) =>
            string.Format("Rotation: World:{0}, (Local:{1}, Inherited:{2})", self.WorldRotation, self.LocalRotation, self.Rotation);

        [Restores("Core.Actors.Modules.RotationModule/Component", "GetDebugInfo")]
        public static void Rotation_GetDebugInfo(ref RotationModule.Component self, ref StringBuilder a_builder) {
            a_builder.Append(self.WorldRotation.ToString());
            a_builder.Append(Environment.NewLine);
        }

        [Restores("Core.Actors.Modules.RotationModule/Component", "SetLocalRotation")]
        public static void Rotation_SetLocalRotation(int a_actorId, Quaternion a_rotation) {
            var components = RotationModule.Component.Components;
            if (!components.TryGet(a_actorId, out var component)) return;
            component.LocalRotation = a_rotation;
            components.Commit(component, true);
            component.UpdateChildren();
        }

        [Restores("Core.Actors.Modules.RotationModule/Component", "RandomiseRotation")]
        public static void Rotation_RandomiseRotation(int a_actorId) =>
            RotationModule.Component.SetRotation(a_actorId, Quaternion.Euler(0f, RotationModule.Rand.Next() % 360, 0f));

        [Restores("Core.Actors.Modules.RotationModule/Component", "SetRotation")]
        public static void Rotation_SetRotation(int a_actorId, Quaternion a_localRotation, Quaternion a_worldRotation) {
            var components = RotationModule.Component.Components;
            if (!components.TryGet(a_actorId, out var component)) return;
            component.LocalRotation = a_localRotation;
            component.Rotation = a_worldRotation;
            components.Commit(component, true);
            component.UpdateChildren();
        }

        [Restores("Core.Actors.Modules.RotationModule/Component", "SetRotation")]
        public static void Rotation_SetRotationInherited(int a_actorId, Quaternion a_rotation) {
            var components = RotationModule.Component.Components;
            if (!components.TryGet(a_actorId, out var component)) return;
            component.Rotation = a_rotation;
            components.Commit(component, true);
            component.UpdateChildren();
        }

        // Children inherit this actor's world rotation.
        [Restores("Core.Actors.Modules.RotationModule/Component", "UpdateChildren")]
        public static void Rotation_UpdateChildren(ref RotationModule.Component self) {
            var actor = ActorManager.Instance.m_actors[self.ActorId];
            var children = Actor.__f_m_children(actor);
            if (children == null) return;
            foreach (int child in children) RotationModule.Component.SetRotation(child, self.WorldRotation);
        }

        // Saves store both quaternions; network messages pack only the components that differ from identity
        // (flags 1/2/4/8 = local x/y/z/w, 16/32/64/128 = inherited x/y/z/w; w counts when |w-1| >= 0.01).
        [Restores("Core.Actors.Modules.RotationModule/Component", "SerializeChild")]
        public static void Rotation_SerializeChild(ref RotationModule.Component self, Serializer a_serializer) {
            if (!a_serializer.IsNetworking) {
                a_serializer.AddQuaternion(14, ref self.LocalRotation, Quaternion.identity);
                a_serializer.AddQuaternion(14, ref self.Rotation, Quaternion.identity);
                return;
            }
            const float eps = 0.01f;
            bool reading = Serializer.__f_m_isReading(a_serializer);
            byte flags = 0;
            Quaternion local = Quaternion.identity, inherited = Quaternion.identity;
            if (!reading) {
                inherited = self.Rotation;
                if (Mathf.Abs(inherited.x) >= eps) flags |= 16;
                if (Mathf.Abs(inherited.y) >= eps) flags |= 32;
                if (Mathf.Abs(inherited.z) >= eps) flags |= 64;
                if (!(eps > Mathf.Abs(inherited.w - 1f))) flags |= 128;
                local = self.LocalRotation;
                if (Mathf.Abs(local.x) >= eps) flags |= 1;
                if (Mathf.Abs(local.y) >= eps) flags |= 2;
                if (Mathf.Abs(local.z) >= eps) flags |= 4;
                if (!(eps > Mathf.Abs(local.w - 1f))) flags |= 8;
            }
            a_serializer.AddByte(14, ref flags, 0);
            if ((flags & 1) != 0) a_serializer.AddFloatQuantised(14, ref local.x, 0f);
            if ((flags & 2) != 0) a_serializer.AddFloatQuantised(14, ref local.y, 0f);
            if ((flags & 4) != 0) a_serializer.AddFloatQuantised(14, ref local.z, 0f);
            if ((flags & 8) != 0) a_serializer.AddFloatQuantised(14, ref local.w, 0f);
            if (reading) self.LocalRotation = local;
            if ((flags & 16) != 0) a_serializer.AddFloatQuantised(14, ref inherited.x, 0f);
            if ((flags & 32) != 0) a_serializer.AddFloatQuantised(14, ref inherited.y, 0f);
            if ((flags & 64) != 0) a_serializer.AddFloatQuantised(14, ref inherited.z, 0f);
            if ((flags & 128) != 0) a_serializer.AddFloatQuantised(14, ref inherited.w, 0f);
            if (reading) self.Rotation = inherited;
        }

        // ================= VisualTransformAttachModule =================
        [Restores("Core.Actors.Modules.VisualTransformAttachModule", ".ctor")]
        public static void AttachModule_Ctor(VisualTransformAttachModule self) => self.Name = "Visual Transform Attach";

        [Restores("Core.Actors.Modules.VisualTransformAttachModule", "get_Components")]
        public static ComponentCollection<VisualTransformAttachModule.Component> AttachModule_Components() =>
            VisualTransformAttachModule.Component.Components;

        [Restores("Core.Actors.Modules.VisualTransformAttachModule", "get_Id")]
        public static string AttachModule_Id(VisualTransformAttachModule self) => self.Name;

        [Restores("Core.Actors.Modules.VisualTransformAttachModule", "InitInternal")]
        public static void AttachModule_InitInternal(VisualTransformAttachModule self, Actor a_actor) {
            var component = new VisualTransformAttachModule.Component { Source = self };
            component.Init();
            VisualTransformAttachModule.Component.Components.Add(a_actor.Id, component, false, false);
        }

        // ================= VisualTransformAttachModule.Component =================
        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "IsValidComponent")]
        public static bool Attach_IsValidComponent(ref VisualTransformAttachModule.Component self) => self.Source != null;

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "Init")]
        public static void Attach_Init(ref VisualTransformAttachModule.Component self) => self.ClearAttach();

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "SetAttach")]
        public static void Attach_SetAttach(ref VisualTransformAttachModule.Component self, int a_targetActorID, Core.Common.Tag a_targetTag) {
            VisualTransformAttachModule.Component.__f_m_indirectAttachActorID(ref self) = a_targetActorID;
            VisualTransformAttachModule.Component.__f_m_indirectAttachTag(ref self) = a_targetTag;
        }

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "ClearAttach")]
        public static void Attach_ClearAttach(ref VisualTransformAttachModule.Component self) {
            VisualTransformAttachModule.Component.__f_m_indirectAttachActorID(ref self) = 0;
            VisualTransformAttachModule.Component.__f_m_indirectAttachTag(ref self) = null;
        }

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "HasAttach")]
        public static bool Attach_HasAttach(ref VisualTransformAttachModule.Component self) =>
            VisualTransformAttachModule.Component.__f_m_indirectAttachActorID(ref self) > 0;

        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "SerializeChild")]
        public static void Attach_SerializeChild(ref VisualTransformAttachModule.Component self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref VisualTransformAttachModule.Component.__f_m_indirectAttachActorID(ref self), 0);
            a_serializer.AddSO(14, ref VisualTransformAttachModule.Component.__f_m_indirectAttachTag(ref self), null);
        }

        // World pose of the tagged transform on the visual of the actor we are attached to.
        [Restores("Core.Actors.Modules.VisualTransformAttachModule/Component", "GetIndirectAttach")]
        public static bool Attach_GetIndirectAttach(ref VisualTransformAttachModule.Component self, Core.Visuals.Types.ActorVisual a_actorVisual,
                out Vector3 a_outWorldPos, out Quaternion a_outWorldRot) {
            int target = VisualTransformAttachModule.Component.__f_m_indirectAttachActorID(ref self);
            var tag = VisualTransformAttachModule.Component.__f_m_indirectAttachTag(ref self);
            if (target > 0
                && PositionModule.Components.TryGet(target, out _)
                && Core.Visuals.VisualManager.Instance.TryGetModule<Core.Visuals.ActorVisuals>(out var visuals)
                && visuals.TryGetVisualForActor(target, out Core.Visuals.Types.ActorVisual targetVisual)
                && tag != null
                && targetVisual.gameObject.TryGetComponent<VisTagTarget>(out var tagTarget)
                && tagTarget.GetTransformFromTag(tag, out var tagTransform)) {
                a_outWorldPos = tagTransform.m_targetTransform.position;
                a_outWorldRot = tagTransform.m_targetTransform.rotation;
                if (tagTransform.m_supportsIKRigBinding) a_actorVisual.ApplyTransformAttachIK(tagTransform);
                return true;
            }
            a_outWorldPos = Vector3.zero;
            a_outWorldRot = Quaternion.identity;
            a_actorVisual.RemoveTransformAttachIK();
            return false;
        }


        // ================= FootprintModule =================
        [Restores("Core.Actors.Modules.FootprintModule", ".ctor")]
        public static void FootprintModule_Ctor(FootprintModule self) {
            self.Name = "Footprint";
            self.GridFootprint = new List<Vector2Int> { Vector2Int.zero };
            self.SafeSpaces = new List<Vector2Int>();
        }

        [Restores("Core.Actors.Modules.FootprintModule", ".cctor")]
        public static void FootprintModule_Cctor() =>
            FootprintModule.__f_s_getFootprintBounds() = new Unity.Profiling.ProfilerMarker("FootprintModule.GetBounds");

        [Restores("Core.Actors.Modules.FootprintModule", "get_Components")]
        public static ComponentCollection<FootprintModule.Component> FootprintModule_Components() => FootprintModule.Component.Components;

        [Restores("Core.Actors.Modules.FootprintModule", "get_SourceColliders")]
        public static List<FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag>> FootprintModule_SourceColliders(FootprintModule self) =>
            FootprintModule.__f_Colliders(self);

        [Restores("Core.Actors.Modules.FootprintModule", "set_SourceColliders")]
        public static void FootprintModule_SetSourceColliders(FootprintModule self, List<FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag>> value) =>
            FootprintModule.__f_Colliders(self) = value;

        [Restores("Core.Actors.Modules.FootprintModule", "InitInternal")]
        public static void FootprintModule_InitInternal(FootprintModule self, Actor a_actor) =>
            FootprintModule.Component.Components.Add(a_actor.Id, FootprintModule.Component.FromSource(self), false, false);

        [Restores("Core.Actors.Modules.FootprintModule", "OnDestroyedInternal")]
        public static void FootprintModule_OnDestroyedInternal(FootprintModule self, Actor a_actor) {
            if (!self.ClearTerrainOnDestroy) return;
            if (a_actor.ActorType is PropActorType prop) prop.ClearTerrainPlacement(a_actor.Id, true);
        }

        // Static agents always rotate; otherwise the type decides, except docked module actors.
        [Restores("Core.Actors.Modules.FootprintModule", "IsActorFootprintRotatable")]
        public static bool FootprintModule_IsActorFootprintRotatable(int a_actorId, ActorType a_type) {
            if (a_type is AgentActorType agent && agent.StaticAgent) return true;
            if (!a_type.IsFootprintRotatable) return false;
            if (a_type is ModuleActorType && Core.Actors.Dockable.DockModule.Component.Components.Has(a_actorId)) return false;
            return true;
        }

        [Restores("Core.Actors.Modules.FootprintModule", "GetRotatedFootprint")]
        public static List<Vector2Int> FootprintModule_GetRotatedFootprint(FootprintModule self, int a_angle) {
            var result = new List<Vector2Int>();
            self.GetRotatedFootprint(a_angle, ref result);
            return result;
        }

        [Restores("Core.Actors.Modules.FootprintModule", "GetRotatedFootprint")]
        public static void FootprintModule_GetRotatedFootprintInto(FootprintModule self, int a_angle, ref List<Vector2Int> a_footprint) {
            foreach (var cell in self.GridFootprint)
                a_footprint.Add(FootprintModule.Component.RotateCoordAround(cell, a_angle, Vector2Int.zero));
        }

        [Restores("Core.Actors.Modules.FootprintModule", "GetBounds")]
        public static RectInt FootprintModule_GetBoundsType(ActorType a_type) {
            var module = a_type != null ? a_type.GetModule<FootprintModule>() : null;
            return module != null ? FootprintModule.GetBounds(module.GridFootprint, true) : default;
        }

        static RectInt Encapsulate(RectInt a_rect, Vector2Int a_point) {
            int xMin = Mathf.Min(a_rect.xMin, a_point.x), yMin = Mathf.Min(a_rect.yMin, a_point.y);
            int xMax = Mathf.Max(a_rect.xMax, a_point.x), yMax = Mathf.Max(a_rect.yMax, a_point.y);
            return new RectInt(xMin, yMin, xMax - xMin, yMax - yMin);
        }

        // Cell bounds in footprint space: each cell contributes [cell, cell + 1]; includeZero seeds the origin cell.
        [Restores("Core.Actors.Modules.FootprintModule", "GetBounds")]
        public static RectInt FootprintModule_GetBounds(List<Vector2Int> a_footprint, bool a_includeZero) {
            using (FootprintModule.__f_s_getFootprintBounds().Auto()) {
                RectInt rect = default;
                bool started = false;
                if (a_includeZero) { rect = new RectInt(Vector2Int.zero, Vector2Int.one); started = true; }
                foreach (var cell in a_footprint) {
                    if (started) rect = Encapsulate(rect, cell);
                    else { rect = new RectInt(cell, Vector2Int.zero); started = true; }
                    rect = Encapsulate(rect, cell + Vector2Int.one);
                }
                return rect;
            }
        }

        // ================= FootprintModule.Component =================
        [Restores("Core.Actors.Modules.FootprintModule/Component", "get_FlattensTerrain")]
        public static bool Footprint_FlattensTerrain(ref FootprintModule.Component self) => FootprintModule.Component.__f_m_flattenTerrain(ref self);

        [Restores("Core.Actors.Modules.FootprintModule/Component", "get_Rotation")]
        public static int Footprint_Rotation(ref FootprintModule.Component self) => self.LocalRotation;

        [Restores("Core.Actors.Modules.FootprintModule/Component", "get_TriggerPositionPivot")]
        public static Vector2 Footprint_TriggerPositionPivot(ref FootprintModule.Component self) =>
            self.Source != null ? self.Source.TriggerPositionPivot : new Vector2(0.5f, 0.5f);

        [Restores("Core.Actors.Modules.FootprintModule/Component", "FromSource")]
        public static FootprintModule.Component Footprint_FromSource(FootprintModule a_footprintModule) {
            var component = new FootprintModule.Component { Source = a_footprintModule };
            FootprintModule.Component.__f_m_flattenTerrain(ref component) = a_footprintModule.FlattensTerrain;
            return component;
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "FromFootprint")]
        public static FootprintModule.Component Footprint_FromFootprint(List<Vector2Int> a_footprint) {
            var component = new FootprintModule.Component();
            FootprintModule.Component.__f_m_hasCustomFootprint(ref component) = true;
            FootprintModule.Component.__f_m_customFootprint(ref component) = a_footprint;
            return component;
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "SetCustomColliders")]
        public static void Footprint_SetCustomColliders(ref FootprintModule.Component self, List<FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag>> a_colliders) =>
            FootprintModule.Component.__f_m_customColliders(ref self) = a_colliders;

        [Restores("Core.Actors.Modules.FootprintModule/Component", "GetCollidersInternal")]
        public static List<FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag>> Footprint_GetCollidersInternal(ref FootprintModule.Component self) =>
            FootprintModule.Component.__f_m_customColliders(ref self)
            ?? FootprintModule.Component.__f_m_rotatedColliders(ref self)
            ?? (self.Source != null ? FootprintModule.__f_Colliders(self.Source) : null);

        [Restores("Core.Actors.Modules.FootprintModule/Component", "get_Colliders")]
        public static List<FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag>> Footprint_Colliders(ref FootprintModule.Component self) {
            var colliders = Footprint_GetCollidersInternal(ref self);
            var modifiers = FootprintCollisionModifierModule.Component.Components;
            if (modifiers != null && modifiers.TryGet(self.ActorId, out var modifier) && modifier.Source != null)
                return modifier.TryModifyColliders(ref self, colliders);
            return colliders;
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "get_HasCustomColliders")]
        public static bool Footprint_HasCustomColliders(ref FootprintModule.Component self) =>
            FootprintModule.Component.__f_m_customColliders(ref self) != null;

        [Restores("Core.Actors.Modules.FootprintModule/Component", "get_Footprint")]
        public static List<Vector2Int> Footprint_Footprint(ref FootprintModule.Component self) {
            var rotated = FootprintModule.Component.__f_m_rotatedFootprint(ref self);
            if (rotated != null) return rotated;
            if (FootprintModule.Component.__f_m_hasCustomFootprint(ref self)) return FootprintModule.Component.__f_m_customFootprint(ref self);
            if (self.Source != null) return self.Source.GridFootprint;
            return new List<Vector2Int>();
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "get_CollisionShapes")]
        public static List<Core.Grids.GridColliderShape> Footprint_CollisionShapes(ref FootprintModule.Component self) =>
            FootprintModule.Component.__f_m_rotatedCollisionShapes(ref self) ?? self.Source?.CollisionShapes;

        [Restores("Core.Actors.Modules.FootprintModule/Component", "get_TerrainRules")]
        public static List<FootprintModule.FootprintData<PropActorType.CellTerrainRule>> Footprint_TerrainRules(ref FootprintModule.Component self) {
            if (self.m_rotatedTerrainRules != null) return self.m_rotatedTerrainRules;
            return ActorManager.Instance.GetActorType(self.ActorId) is PropActorType prop ? prop.TerrainRules : null;
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "ClampDegrees")]
        public static int Footprint_ClampDegrees(int a_angle) => ((1 - a_angle / 360) * 360 + a_angle) % 360;

        // Rotates a cell about the pivot cell's centre (clockwise for positive angles), result floored back to a cell.
        [Restores("Core.Actors.Modules.FootprintModule/Component", "RotateCoordAround")]
        public static Vector2Int Footprint_RotateCoordAround(Vector2Int a_coord, int a_angle, Vector2Int a_pivot) {
            float px = a_pivot.x + 0.5f, py = a_pivot.y + 0.5f;
            float rad = a_angle * Mathf.Deg2Rad;
            float sin = Mathf.Sin(rad), cos = Mathf.Cos(rad);
            float dx = a_coord.x + 0.5f - px, dy = a_coord.y + 0.5f - py;
            return new Vector2Int(Mathf.FloorToInt(dx * cos + dy * sin + px), Mathf.FloorToInt(-dx * sin + dy * cos + py));
        }

        static Vector3 BoundsCenter(RectInt a_bounds) =>
            new Vector3(a_bounds.width * 0.5f + a_bounds.x, 0f, a_bounds.height * 0.5f + a_bounds.y);

        [Restores("Core.Actors.Modules.FootprintModule/Component", "GetFootprintCenter")]
        public static Vector3 Footprint_GetFootprintCenterOf(List<Vector2Int> a_footprint) => BoundsCenter(FootprintModule.GetBounds(a_footprint, true));

        [Restores("Core.Actors.Modules.FootprintModule/Component", "GetFootprintCenter")]
        public static Vector3 Footprint_GetFootprintCenter(ref FootprintModule.Component self) => BoundsCenter(FootprintModule.GetBounds(self.Footprint, true));

        static readonly FootprintModule.FootprintColliderFlag[] s_cardinals = {
            FootprintModule.FootprintColliderFlag.N, FootprintModule.FootprintColliderFlag.E,
            FootprintModule.FootprintColliderFlag.S, FootprintModule.FootprintColliderFlag.W,
        };

        // approx: the 4-entry cardinal order comes from a static array initialiser; N,E,S,W (clockwise) is assumed.
        [Restores("Core.Actors.Modules.FootprintModule/Component", "GetRotatedCardinal")]
        public static FootprintModule.FootprintColliderFlag Footprint_GetRotatedCardinal(ref FootprintModule.Component self,
                FootprintModule.FootprintColliderFlag a_flags, int Rotation) {
            var order = s_cardinals;
            for (int i = 0; i < order.Length; i++) {
                if (order[i] != a_flags) continue;
                int index = i;
                if (Rotation == 90) index += 1;
                else if (Rotation == 180) index += 2;
                else if (Rotation == 270) index += 3;
                return order[index % order.Length];
            }
            return FootprintModule.FootprintColliderFlag.NONE;
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "RotateCardinals")]
        public static FootprintModule.FootprintColliderFlag Footprint_RotateCardinals(ref FootprintModule.Component self,
                FootprintModule.FootprintColliderFlag a_flags, int Rotation) {
            var n = self.GetRotatedCardinal(a_flags & FootprintModule.FootprintColliderFlag.N, Rotation);
            var e = self.GetRotatedCardinal(a_flags & FootprintModule.FootprintColliderFlag.E, Rotation);
            var s = self.GetRotatedCardinal(a_flags & FootprintModule.FootprintColliderFlag.S, Rotation);
            var w = self.GetRotatedCardinal(a_flags & FootprintModule.FootprintColliderFlag.W, Rotation);
            return (a_flags & ~FootprintModule.FootprintColliderFlag.ALL) | w | s | e | n;
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "GetFootprintWithRotation")]
        public static void Footprint_GetFootprintWithRotation(int a_actorId, int a_rotation, ref List<Vector2Int> a_list) {
            FootprintModule module = null;
            if (FootprintModule.Component.Components.TryGet(a_actorId, out var footprint)) {
                module = footprint.Source;
            } else if (ConstructionActorType.Component.Components.TryGet(a_actorId, out var construction)) {
                var target = construction.Target;
                if (target != null) target.HasModule<FootprintModule>(out module);
            }
            module?.GetRotatedFootprint(a_rotation, ref a_list);
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "IsValidRotatedList")]
        public static bool Footprint_IsValidRotatedList<T>(ref FootprintModule.Component self, List<T> a_rotatedList, List<T> a_sourceList,
                FootprintModule.Component.RotatedListType a_type) =>
            a_rotatedList != null && a_sourceList != null && a_rotatedList.Count == a_sourceList.Count;

        // Rebuilds the rotated footprint / terrain rules / colliders / collision shapes for LocalRotation, then
        // pushes the rotation to rotatable children. Rotation 0 drops every rotated list.
        [Restores("Core.Actors.Modules.FootprintModule/Component", "UpdateRotation")]
        public static void Footprint_UpdateRotation(ref FootprintModule.Component self) {
            int rotation = self.LocalRotation;
            if (rotation == 0) {
                FootprintModule.Component.__f_m_rotatedFootprint(ref self) = null;
                FootprintModule.Component.__f_m_rotatedColliders(ref self) = null;
                FootprintModule.Component.__f_m_rotatedCollisionShapes(ref self) = null;
                self.m_rotatedTerrainRules = null;
                self.UpdateChildrenRotation(rotation);
                return;
            }
            // Footprint cells.
            List<Vector2Int> source = FootprintModule.Component.__f_m_hasCustomFootprint(ref self)
                ? FootprintModule.Component.__f_m_customFootprint(ref self)
                : (self.Source.GridFootprint ?? new List<Vector2Int>());
            ref var rotated = ref FootprintModule.Component.__f_m_rotatedFootprint(ref self);
            if (!(rotated != null && rotated.Count == source.Count)) rotated = new List<Vector2Int>(source);
            for (int i = 0; i < rotated.Count; i++)
                rotated[i] = FootprintModule.Component.RotateCoordAround(source[i], rotation, Vector2Int.zero);

            // Terrain rules (props only).
            if (ActorManager.Instance.GetActorType(self.ActorId) is PropActorType prop && prop.TerrainRules != null) {
                var rules = new List<FootprintModule.FootprintData<PropActorType.CellTerrainRule>>(prop.TerrainRules.Count);
                foreach (var rule in prop.TerrainRules)
                    rules.Add(new FootprintModule.FootprintData<PropActorType.CellTerrainRule> {
                        Coordinate = FootprintModule.Component.RotateCoordAround(rule.Coordinate, rotation, Vector2Int.zero),
                        Data = rule.Data,
                    });
                self.m_rotatedTerrainRules = rules;
            }

            // Colliders: cell and cardinal flags.
            var colliderSource = FootprintModule.Component.__f_m_customColliders(ref self)
                ?? (self.Source != null ? FootprintModule.__f_Colliders(self.Source) : null);
            if (colliderSource != null) {
                ref var colliders = ref FootprintModule.Component.__f_m_rotatedColliders(ref self);
                if (!(colliders != null && colliders.Count == colliderSource.Count)) {
                    colliders = new List<FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag>>(colliderSource.Count);
                    for (int i = 0; i < colliderSource.Count; i++)
                        colliders.Add(new FootprintModule.FootprintData<FootprintModule.FootprintColliderFlag> { Data = colliderSource[i].Data });
                }
                for (int i = 0; i < colliders.Count; i++) {
                    colliders[i].Coordinate = FootprintModule.Component.RotateCoordAround(colliderSource[i].Coordinate, rotation, Vector2Int.zero);
                    colliders[i].Data = self.RotateCardinals(colliderSource[i].Data, rotation);
                }
            }

            // Collision shapes: cloned and rotated about the cell centre.
            var shapes = self.Source?.CollisionShapes;
            if (shapes != null) {
                ref var rotatedShapes = ref FootprintModule.Component.__f_m_rotatedCollisionShapes(ref self);
                if (!(rotatedShapes != null && rotatedShapes.Count == shapes.Count)) rotatedShapes = new List<Core.Grids.GridColliderShape>(shapes);
                for (int i = 0; i < rotatedShapes.Count; i++) {
                    rotatedShapes[i] = shapes[i].Clone();
                    rotatedShapes[i].SetRotation(new Vector3(0.5f, 0f, 0.5f), rotation);
                }
            }
            self.UpdateChildrenRotation(rotation);
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "UpdateChildrenRotation")]
        public static void Footprint_UpdateChildrenRotation(ref FootprintModule.Component self, int a_rotation) {
            var actors = ActorManager.Instance;
            if (actors == null) return;
            if (!actors.m_actors.TryGetValue(self.ActorId, out var actor)) return;
            var children = Actor.__f_m_children(actor);
            if (children == null) return;
            foreach (int child in children) {
                if (!ActorManager.Instance.m_actors.TryGetValue(child, out var childActor)) continue;
                if (FootprintModule.IsActorFootprintRotatable(childActor.Id, childActor.ActorType))
                    ActorUtils.SetRotationForChild(child, a_rotation);
            }
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "SetRotation")]
        public static void Footprint_SetRotation(ref FootprintModule.Component self, int a_rotation) {
            self.LocalRotation = a_rotation;
            self.UpdateRotation();
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "SetRotationNoUpdate")]
        public static void Footprint_SetRotationNoUpdate(ref FootprintModule.Component self, int a_rotation) => self.LocalRotation = a_rotation;

        [Restores("Core.Actors.Modules.FootprintModule/Component", "SetCustomFootprint")]
        public static void Footprint_SetCustomFootprint(ref FootprintModule.Component self, List<Vector2Int> a_footprint) {
            FootprintModule.Component.__f_m_customFootprint(ref self) = a_footprint;
            FootprintModule.Component.__f_m_hasCustomFootprint(ref self) = true;
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "SetCustomFootprint")]
        public static void Footprint_SetCustomFootprintFromType(ref FootprintModule.Component self, ActorType a_actorType) {
            FootprintModule.Component.CopyFootprint(Vector2Int.zero, a_actorType, ref self);
            FootprintModule.Component.__f_m_hasCustomFootprint(ref self) = true;
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "AddToCustomFootprint")]
        public static void Footprint_AddToCustomFootprint(ref FootprintModule.Component self, Vector2Int a_point) {
            if (!FootprintModule.Component.__f_m_hasCustomFootprint(ref self))
                throw new Exception(string.Format("Attempting to add to custom footprint when {0} does not have one", self.ActorId));
            FootprintModule.Component.__f_m_customFootprint(ref self).Add(a_point);
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "RemoveFromCustomFootprint")]
        public static void Footprint_RemoveFromCustomFootprint(ref FootprintModule.Component self, Vector2Int a_point) {
            if (!FootprintModule.Component.__f_m_hasCustomFootprint(ref self))
                throw new Exception(string.Format("Attempting to remove to custom footprint when {0} does not have one", self.ActorId));
            FootprintModule.Component.__f_m_customFootprint(ref self).Remove(a_point);
        }

        // Merges a type's footprint (and its sub-actors', offset) into the target's custom footprint.
        [Restores("Core.Actors.Modules.FootprintModule/Component", "CopyFootprint")]
        public static void Footprint_CopyFootprint(Vector2Int a_offset, ActorType a_from, ref FootprintModule.Component a_target) {
            var module = a_from.GetModule<FootprintModule>();
            if (module != null) {
                foreach (var cell in module.GridFootprint) {
                    ref var custom = ref FootprintModule.Component.__f_m_customFootprint(ref a_target);
                    custom ??= new List<Vector2Int>();
                    var shifted = cell + a_offset;
                    if (!custom.Contains(shifted)) custom.Add(shifted);
                }
            }
            var subActors = a_from.SubActors;
            if (subActors == null) return;
            for (int i = 0; i < subActors.Length; i++)
                FootprintModule.Component.CopyFootprint(subActors[i].GetPositionOffset(), subActors[i].Type, ref a_target);
        }

        [Restores("Core.Actors.Modules.FootprintModule/Component", "ToString")]
        public static string Footprint_ToString(ref FootprintModule.Component self) =>
            string.Format("Rotation: {0}, Footprint [{1}]", self.LocalRotation, string.Join(",", self.Footprint));

        [Restores("Core.Actors.Modules.FootprintModule/Component", "SerializeChild")]
        public static void Footprint_SerializeChild(ref FootprintModule.Component self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref FootprintModule.Component.__f_m_hasCustomFootprint(ref self), false);
            ref var custom = ref FootprintModule.Component.__f_m_customFootprint(ref self);
            a_serializer.AddList(14, ref custom, custom,
                read => { var v = Vector2Int.zero; read.AddVec2Int(14, ref v, Vector2Int.zero); return v; },
                (value, write) => write.AddVec2Int(14, ref value, Vector2Int.zero));
            a_serializer.AddInt(14, ref self.LocalRotation, 0);
            if (Serializer.__f_m_isReading(a_serializer)) self.UpdateRotation();
        }

        // ================= ActorType / ActorUtils =================
        // Module lookup: first module assignable to T (exact type compare for the Type overload).
        [Restores("Core.Actors.ActorType", "GetModule")]
        public static T ActorType_GetModule<T>(ActorType self) where T : ActorModule {
            var modules = self.m_modules;
            if (modules == null) return null;
            for (int i = 0; i < modules.Length; i++)
                if (modules[i] is T module) return module;
            return null;
        }

        [Restores("Core.Actors.ActorType", "TryGetModules")]
        public static bool ActorType_TryGetModules<T>(ActorType self, ref List<T> a_list) where T : ActorModule {
            var modules = self.m_modules;
            if (modules == null) return false;
            for (int i = 0; i < modules.Length; i++)
                if (modules[i] is T module) a_list.Add(module);
            return a_list.Count > 0;
        }

        [Restores("Core.Actors.ActorType", "HasModule")]
        public static bool ActorType_HasModuleType(ActorType self, Type a_type) {
            var modules = self.m_modules;
            if (modules == null) return false;
            for (int i = 0; i < modules.Length; i++)
                if (modules[i] != null && modules[i].GetType() == a_type) return true;
            return false;
        }

        [Restores("Core.Actors.ActorType", "HasModule")]
        public static bool ActorType_HasModule<T>(ActorType self, out T a_value) where T : ActorModule {
            a_value = self.GetModule<T>();
            return a_value != null;
        }

        [Restores("Core.Actors.ActorType", "get_SubActors")]
        public static ActorType.SubActor[] ActorType_SubActors(ActorType self) => self.m_subActors;

        [Restores("Core.Actors.Types.PropActorType", "get_IsFootprintRotatable")]
        public static bool PropActorType_IsFootprintRotatable(PropActorType self) => true;

        [Restores("Core.Actors.ActorType", "get_Pivot")]
        public static Vector2 ActorType_Pivot(ActorType self) => Vector2.one * 0.5f;

        [Restores("Core.Actors.ActorUtils", "SetRotationForChild")]
        public static void ActorUtils_SetRotationForChild(int a_actorId, int a_rotation) {
            if (!FootprintModule.Component.Components.TryGet(a_actorId, out var footprint)) return;
            footprint.SetRotation(a_rotation);
            FootprintModule.Component.Components.Commit(footprint, true);
            if (!PositionModule.Component.Components.TryGet(a_actorId, out var position)) return;
            PositionModule.Component.__f_m_levelPosition(ref position).Rotate(a_rotation);
            PositionModule.Component.Components.Commit(position, true);
        }


        // ================= ActorVisualBind (base of every visual bind) =================
        [Restores("Core.Visuals.Types.Components.ActorVisualBind", "get_ActorID")]
        public static int Bind_ActorID(ActorVisualBind self) => self.m_actorId;

        [Restores("Core.Visuals.Types.Components.ActorVisualBind", "get_SourceId")]
        public static int Bind_SourceId(ActorVisualBind self) => self.m_sourceId;

        [Restores("Core.Visuals.Types.Components.ActorVisualBind", "get_DoGhostSetup")]
        public static bool Bind_DoGhostSetup(ActorVisualBind self) => false;

        [Restores("Core.Visuals.Types.Components.ActorVisualBind", "GhostSetup")]
        public static void Bind_GhostSetup(ActorVisualBind self, int a_actorId) {
            if (!self.DoGhostSetup) return;
            self.SetBindActor(a_actorId);
            self.m_isGhostCreate = true;
            self.OnGhostSetupInternal();
        }

        [Restores("Core.Visuals.Types.Components.ActorVisualBind", "GhostSetupOff")]
        public static void Bind_GhostSetupOff(ActorVisualBind self) => self.GhostSetupOffInternal();

        [Restores("Core.Visuals.Types.Components.ActorVisualBind", "Bind")]
        public static void Bind_Bind(ActorVisualBind self, int a_actorId, bool a_isFreshlyCreated) {
            self.SetBindActor(a_actorId);
            self.m_isGhostCreate = false;
            self.OnSetBindsInternal(a_isFreshlyCreated);
        }

        // The bind listens to the visual's actor itself, its parent or its root, per m_target.
        [Restores("Core.Visuals.Types.Components.ActorVisualBind", "SetBindActor")]
        public static void Bind_SetBindActor(ActorVisualBind self, int a_actorId) {
            self.m_sourceId = a_actorId;
            if (a_actorId == -1) { self.m_actorId = a_actorId; return; }
            switch ((int)self.m_target) {
                case 0: self.m_actorId = a_actorId; break;
                case 1: self.m_actorId = Actor.GetParentActor(a_actorId); break;
                case 2: self.m_actorId = Actor.GetRootActor(a_actorId); break;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.Visuals.Types.Components.ActorVisualBind", "PostUpdateBind")]
        public static void Bind_PostUpdateBind(ActorVisualBind self) => self.OnBindSetPostUpdateInternal();

        [Restores("Core.Visuals.Types.Components.ActorVisualBind", "Clear")]
        public static void Bind_Clear(ActorVisualBind self) {
            if (self.m_sourceId > 0) self.OnClearBindsInternal();
            self.InformActions(false, true);
            var actions = self.m_actions;
            if (actions != null)
                foreach (var action in actions) action.OnClear();
            self.m_actorId = -1;
        }

        // Listens to component T on the bound actor or its first child that has it; returns that actor id or -1.
        [Restores("Core.Visuals.Types.Components.ActorVisualBind", "AddListener")]
        public static int Bind_AddListener<T>(ActorVisualBind self, EventDelegate a_callback) where T : IActorComponent, new() {
            // approx: native fetches the boxed prototype through ComponentCache.Get(typeof(T)); a default T is equivalent.
            var prototype = new T();
            if (!prototype.TryGetInChildren(self.m_actorId, out _, out int actorId)) return -1;
            ComponentManager.Instance.Events.AddEventListener<T>(actorId, a_callback);
            return actorId;
        }

        [Restores("Core.Visuals.Types.Components.ActorVisualBind", "RemoveListener")]
        public static void Bind_RemoveListener<T>(ActorVisualBind self, int a_actorId, EventDelegate a_callback) where T : IActorComponent {
            if (a_actorId <= 0) return;
            ComponentManager.Instance.Events.RemoveEventListener<T>(a_actorId, a_callback);
        }

        [Restores("Core.Visuals.Types.Components.ActorVisualBind", "InformActions")]
        public static void Bind_InformActions(ActorVisualBind self, bool a_active, bool a_force) {
            var actions = self.m_actions;
            if (actions == null) return;
            foreach (var action in actions) {
                if (action == null) continue;
                if (a_active) action.Activate(a_force);
                else action.Deactivate(a_force);
                self.InformActionInternal(action, a_active, a_force);
            }
        }

        [Restores("Core.Visuals.Types.Components.ActorVisualBind", "ClearActions")]
        public static void Bind_ClearActions(ActorVisualBind self) {
            var actions = self.m_actions;
            if (actions == null) return;
            foreach (var action in actions) action.OnClear();
        }

        [Restores("Core.Visuals.Types.Components.ActorVisualBind`2", "SetData")]
        public static void TypedBind_SetData<TType, TAction>(ActorVisualBind<TType, TAction> self, TType a_value)
                where TAction : Core.Visuals.Types.Components.Actions.VisualBindAction<TType> {
            var actions = self.TypedActions;
            if (actions == null) return;
            foreach (var action in actions) action.SetData(a_value);
        }

        [Restores("Core.Visuals.Types.Components.ActorVisualBind`2", "ClearData")]
        public static void TypedBind_ClearData<TType, TAction>(ActorVisualBind<TType, TAction> self)
                where TAction : Core.Visuals.Types.Components.Actions.VisualBindAction<TType> {
            var actions = self.TypedActions;
            if (actions == null) return;
            foreach (var action in actions) action.ClearData();
        }

        [Restores("Core.Visuals.Types.Components.ActorVisualBind`2", "OnClearBindsInternal")]
        public static void TypedBind_OnClearBindsInternal<TType, TAction>(ActorVisualBind<TType, TAction> self)
                where TAction : Core.Visuals.Types.Components.Actions.VisualBindAction<TType> => self.ClearData();

        // ================= visual bind actions =================
        [Restores("Core.Visuals.Types.Components.Actions.VisualBindAction", "Awake")]
        public static void BindAction_Awake(Core.Visuals.Types.Components.Actions.VisualBindAction self) => self.InitInternal();

        [Restores("Core.Visuals.Types.Components.Actions.VisualBindActionToggle", "get_IsActive")]
        public static bool Toggle_IsActive(Core.Visuals.Types.Components.Actions.VisualBindActionToggle self) =>
            Core.Visuals.Types.Components.Actions.VisualBindActionToggle.__bf_IsActive(self);

        [Restores("Core.Visuals.Types.Components.Actions.VisualBindActionToggle", "set_IsActive")]
        public static void Toggle_SetIsActive(Core.Visuals.Types.Components.Actions.VisualBindActionToggle self, bool value) =>
            Core.Visuals.Types.Components.Actions.VisualBindActionToggle.__bf_IsActive(self) = value;

        [Restores("Core.Visuals.Types.Components.Actions.VisualBindActionToggle", "Activate")]
        public static void Toggle_Activate(Core.Visuals.Types.Components.Actions.VisualBindActionToggle self, bool a_force) {
            if (!a_force && self.IsActive) return;
            self.IsActive = true;
            self.OnActivateInternal(false);
        }

        [Restores("Core.Visuals.Types.Components.Actions.VisualBindActionToggle", "Deactivate")]
        public static void Toggle_Deactivate(Core.Visuals.Types.Components.Actions.VisualBindActionToggle self, bool a_force) {
            if (!a_force && !self.IsActive) return;
            self.IsActive = false;
            self.OnDeactivateInternal(false);
        }

        static void ShowHide(Core.Visuals.Types.Components.Actions.VisualBindAction_ShowHide self, bool a_active) {
            if (self.m_activeContainer != null) self.m_activeContainer.SetActive(a_active);
            if (self.m_inactiveContainer != null) self.m_inactiveContainer.SetActive(!a_active);
            if (self.m_activeBehaviour != null) self.m_activeBehaviour.enabled = a_active;
            if (self.m_inactiveBehaviour != null) self.m_inactiveBehaviour.enabled = !a_active;
        }

        [Restores("Core.Visuals.Types.Components.Actions.VisualBindAction_ShowHide", "OnActivateInternal")]
        public static void ShowHide_OnActivateInternal(Core.Visuals.Types.Components.Actions.VisualBindAction_ShowHide self, bool a_force) => ShowHide(self, true);

        [Restores("Core.Visuals.Types.Components.Actions.VisualBindAction_ShowHide", "OnDeactivateInternal")]
        public static void ShowHide_OnDeactivateInternal(Core.Visuals.Types.Components.Actions.VisualBindAction_ShowHide self, bool a_force) => ShowHide(self, false);

        // ================= StateBind =================
        [Restores("Core.Visuals.Types.Components.StateBind", "OnSetBindsInternal")]
        public static void StateBind_OnSetBindsInternal(StateBind self, bool a_isFreshlyCreated) {
            self.m_eventId = self.AddListener<ActorStateModule.Component>(self.OnStateUpdated);
            if (self.m_eventId != -1) self.EvaluateStates(self.m_eventId, a_isFreshlyCreated);
        }

        [Restores("Core.Visuals.Types.Components.StateBind", "OnClearBindsInternal")]
        public static void StateBind_OnClearBindsInternal(StateBind self) {
            self.RemoveListener<ActorStateModule.Component>(self.m_eventId, self.OnStateUpdated);
            var states = self.m_states;
            if (states != null)
                for (int i = 0; i < states.Length; i++) states[i].DisableState();
            self.m_eventId = -1;
        }

        [Restores("Core.Visuals.Types.Components.StateBind", "OnStateUpdated")]
        public static void StateBind_OnStateUpdated(StateBind self, int a_actorid) => self.EvaluateStates(a_actorid, false);

        // Enables every state the actor is in, disables the rest; the default container shows when none matched.
        [Restores("Core.Visuals.Types.Components.StateBind", "EvaluateStates")]
        public static void StateBind_EvaluateStates(StateBind self, int a_actorid, bool a_isFreshlyCreated) {
            var component = ActorStateModule.Component.Components.Get(a_actorid);
            bool anyActive = false;
            var states = self.m_states;
            for (int i = 0; i < states.Length; i++) {
                if (component.States != null && component.States.Contains(states[i].State)) {
                    anyActive = true;
                    states[i].EnableState(a_isFreshlyCreated);
                } else {
                    states[i].DisableState();
                }
            }
            if (self.m_defaultContainer != null) self.m_defaultContainer.SetActive(!anyActive);
        }

        [Restores("Core.Visuals.Types.Components.StateBind/States", "EnableState")]
        public static void StateBindStates_EnableState(ref StateBind.States self, bool a_isFreshlyCreated) {
            if (self.Container != null) self.Container.SetActive(true);
            if (self.VisTriggers == null) return;
            foreach (var trigger in self.VisTriggers) trigger.TriggerPlay(a_isFreshlyCreated);
        }

        [Restores("Core.Visuals.Types.Components.StateBind/States", "DisableState")]
        public static void StateBindStates_DisableState(ref StateBind.States self) {
            if (self.Container != null) self.Container.SetActive(false);
            if (self.DisableTriggerStopOnStateEnd || self.VisTriggers == null) return;
            foreach (var trigger in self.VisTriggers) trigger.TriggerStop();
        }



        // ================= PositionUpdateBind =================
        [Restores("Core.Visuals.Types.Components.PositionUpdateBind", "OnSetBindsInternal")]
        public static void PositionBind_OnSetBindsInternal(PositionUpdateBind self, bool a_isFreshlyCreated) =>
            self.m_eventId = self.AddListener<PositionModule.Component>(self.OnPositionUpdate);

        [Restores("Core.Visuals.Types.Components.PositionUpdateBind", "OnBindSetPostUpdateInternal")]
        public static void PositionBind_OnBindSetPostUpdateInternal(PositionUpdateBind self) {
            if (self.m_eventId > 0) self.InformActions(true, false);
        }

        [Restores("Core.Visuals.Types.Components.PositionUpdateBind", "OnClearBindsInternal")]
        public static void PositionBind_OnClearBindsInternal(PositionUpdateBind self) {
            self.RemoveListener<PositionModule.Component>(self.m_eventId, self.OnPositionUpdate);
            self.m_eventId = -1;
        }

        [Restores("Core.Visuals.Types.Components.PositionUpdateBind", "OnPositionUpdate")]
        public static void PositionBind_OnPositionUpdate(PositionUpdateBind self, int a_actorid) => self.InformActions(true, false);

        // ================= ActorActiveBind =================
        [Restores("Core.Visuals.Types.Components.ActorActiveBind", "OnSetBindsInternal")]
        public static void ActiveBind_OnSetBindsInternal(ActorActiveBind self, bool a_isFreshlyCreated) {
            self.m_eventId = self.AddListener<Core.Actors.Components.ActorComponent>(self.EVENT_OnActorUpdated);
            self.Inform(true);
        }

        [Restores("Core.Visuals.Types.Components.ActorActiveBind", "OnClearBindsInternal")]
        public static void ActiveBind_OnClearBindsInternal(ActorActiveBind self) {
            self.RemoveListener<Core.Actors.Components.ActorComponent>(self.m_eventId, self.EVENT_OnActorUpdated);
            self.m_eventId = -1;
        }

        [Restores("Core.Visuals.Types.Components.ActorActiveBind", "EVENT_OnActorUpdated")]
        public static void ActiveBind_OnActorUpdated(ActorActiveBind self, int a_actorid) => self.Inform(false);

        // Active actors play the "on active" triggers and stop the "on inactive" ones, and vice versa.
        [Restores("Core.Visuals.Types.Components.ActorActiveBind", "Inform")]
        public static void ActiveBind_Inform(ActorActiveBind self, bool a_force) {
            bool active = Core.Actors.Components.ActorComponent.Components.Get(self.m_actorId).IsActive;
            self.InformActions(active, a_force);
            var onActive = self.onActiveTriggers;
            var onInactive = self.onInactiveTriggers;
            if (active) {
                if (onActive != null) foreach (var t in onActive) t.TriggerPlay(a_force);
                if (onInactive != null) foreach (var t in onInactive) t.TriggerStop();
            } else {
                if (onActive != null) foreach (var t in onActive) t.TriggerStop();
                if (onInactive != null) foreach (var t in onInactive) t.TriggerPlay(a_force);
            }
        }

        // ================= small helpers =================
        // Addressable instances go back to Addressables; anything else is destroyed (immediately outside Play mode).
        [Restores("Core.Tools.Extensions.GameObjectExtensions", "SafeDestroy")]
        public static void GameObject_SafeDestroy(GameObject go) {
            if (UnityEngine.AddressableAssets.Addressables.ReleaseInstance(go)) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(go);
            else UnityEngine.Object.DestroyImmediate(go);
        }

        [Restores("Core.Tools.Extensions.ArrayExtensions", "Random")]
        public static T Array_Random<T>(T[] list) {
            if (list == null || list.Length == 0) return default;
            return list[Rando.global.Next(list.Length)];
        }

        [Restores("Core.Actors.Actor", "GetParentActor")]
        public static int Actor_GetParentActor(int a_actorId) {
            if (ActorManager.Instance.m_actors.TryGetValue(a_actorId, out var actor) && Actor.__f_m_parentId(actor) > 0) return Actor.__f_m_parentId(actor);
            return a_actorId;
        }

        [Restores("Core.Actors.Actor", "GetRootActor")]
        public static int Actor_GetRootActorById(int a_actorId) {
            if (ActorManager.Instance.m_actors.TryGetValue(a_actorId, out var actor) && Actor.__f_m_parentId(actor) > 0)
                return Actor.GetRootActor(Actor.__f_m_parentId(actor));
            return a_actorId;
        }

        [Restores("Core.Actors.Actor", "GetRootActor")]
        public static int Actor_GetRootActor(Actor a_actor) {
            if (a_actor == null) return -1;
            if (Actor.__f_m_parentId(a_actor) > 0) return Actor.GetRootActor(Actor.__f_m_parentId(a_actor));
            return a_actor.Id;
        }

        // ================= ComponentManagerEvents.ComponentEvents =================
        [Restores("Core.Actors.ComponentManagerEvents/ComponentEvents", ".ctor")]
        public static void ComponentEvents_Ctor(CompEvents self) =>
            CompEvents.__f_m_events(self) = new List<EventDelegate>();

        [Restores("Core.Actors.ComponentManagerEvents/ComponentEvents", "get_Events")]
        public static List<EventDelegate> ComponentEvents_Events(CompEvents self) => CompEvents.__f_m_events(self);

        [Restores("Core.Actors.ComponentManagerEvents/ComponentEvents", "AddListener")]
        public static void ComponentEvents_AddListener(CompEvents self, EventDelegate a_delegate) =>
            CompEvents.__f_m_events(self).Add(a_delegate);

        [Restores("Core.Actors.ComponentManagerEvents/ComponentEvents", "RemoveListener")]
        public static void ComponentEvents_RemoveListener(CompEvents self, EventDelegate a_delegate) =>
            CompEvents.__f_m_events(self).Remove(a_delegate);

        // Snapshot the listeners, then call them last-to-first so listeners may unsubscribe while being called.
        [Restores("Core.Actors.ComponentManagerEvents/ComponentEvents", "OnChanged")]
        public static void ComponentEvents_OnChanged(CompEvents self, int a_id) {
            using (ThreadSafeListPool<EventDelegate>.Get(out var copy)) {
                copy.AddRange(CompEvents.__f_m_events(self));
                for (int i = copy.Count - 1; i >= 0; i--) copy[i]?.Invoke(a_id);
            }
        }

        // ================= ComponentManagerEvents =================
        [Restores("Core.Actors.ComponentManagerEvents", ".cctor")]
        public static void Events_Cctor() =>
            ComponentManagerEvents.__f_s_pendingChanges() = new ConcurrentQueue<ComponentManagerEvents.PendingChange>();

        static bool TryGetEvents(Dictionary<Type, CompEvents> a_events, Type a_type, out CompEvents a_result) {
            a_result = null;
            return a_events != null && a_events.TryGetValue(a_type, out a_result);
        }

        // Called from UnityMainThreadDispatcher.OnUpdate: replays changes raised off the main thread.
        [Restores("Core.Actors.ComponentManagerEvents", "ProcessPendingChanges")]
        public static void ProcessPendingChanges() {
            var actors = ActorManager.Instance;
            if (actors == null) return;
            var events = ComponentManager.Instance.Events;
            var queue = ComponentManagerEvents.__f_s_pendingChanges();
            while (queue.TryDequeue(out var change)) {
                try {
                    if (TryGetEvents(ComponentManagerEvents.__f_m_events(events), change.Type, out var global))
                        global.OnChanged(change.ActorId);
                    if (ComponentManagerEvents.__f_m_eventsByActor(events).TryGetValue(change.ActorId, out var byActor)
                        && TryGetEvents(byActor, change.Type, out var local))
                        local.OnChanged(change.ActorId);
                } catch (Exception e) {
                    Debug.LogException(e);
                }
            }
        }

        [Restores("Core.Actors.ComponentManagerEvents", "Clear")]
        public static void Events_Clear(ComponentManagerEvents self) {
            ComponentManagerEvents.__f_m_events(self).Clear();
            ComponentManagerEvents.__f_m_eventsByActor(self).Clear();
        }

        [Restores("Core.Actors.ComponentManagerEvents", "AddEventListener")]
        public static void Events_AddEventListener<T>(ComponentManagerEvents self, EventDelegate a_callback) where T : IActorComponent =>
            ComponentManagerEvents.AddEventListener<T>(a_callback, ref ComponentManagerEvents.__f_m_events(self));

        [Restores("Core.Actors.ComponentManagerEvents", "AddEventListener")]
        public static void Events_AddEventListenerStatic<T>(EventDelegate a_callback, ref Dictionary<Type, CompEvents> a_events) where T : IActorComponent =>
            ComponentManagerEvents.AddEventListenerForType(typeof(T), a_callback, ref a_events);

        [Restores("Core.Actors.ComponentManagerEvents", "AddEventListenerForType")]
        public static void Events_AddEventListenerForTypeStatic(Type a_type, EventDelegate a_callback, ref Dictionary<Type, CompEvents> a_events) {
            if (!a_events.TryGetValue(a_type, out var events)) {
                events = new CompEvents();
                a_events[a_type] = events;
            }
            events.AddListener(a_callback);
        }

        [Restores("Core.Actors.ComponentManagerEvents", "RemoveEventListenerForType")]
        public static void Events_RemoveEventListenerForTypeStatic(Type a_type, EventDelegate a_callback, ref Dictionary<Type, CompEvents> a_events) {
            if (!a_events.TryGetValue(a_type, out var events) || events == null) return;
            var list = CompEvents.__f_m_events(events);
            list.Remove(a_callback);
            if (list.Count == 0) a_events.Remove(a_type);
        }

        [Restores("Core.Actors.ComponentManagerEvents", "RemoveEventListener")]
        public static void Events_RemoveEventListener<T>(ComponentManagerEvents self, EventDelegate a_callback) where T : IActorComponent =>
            ComponentManagerEvents.RemoveEventListener<T>(a_callback, ref ComponentManagerEvents.__f_m_events(self));

        [Restores("Core.Actors.ComponentManagerEvents", "RemoveEventListener")]
        public static void Events_RemoveEventListenerStatic<T>(EventDelegate a_callback, ref Dictionary<Type, CompEvents> a_events) where T : IActorComponent =>
            ComponentManagerEvents.RemoveEventListenerForType(typeof(T), a_callback, ref a_events);

        // Off the main thread the change is queued and replayed by ProcessPendingChanges.
        [Restores("Core.Actors.ComponentManagerEvents", "OnChanged")]
        public static void Events_OnChanged(ComponentManagerEvents self, int a_actorId, Type a_type) {
            if (!UnityMainThreadDispatcher.IsMainThread()) {
                ComponentManagerEvents.__f_s_pendingChanges().Enqueue(new ComponentManagerEvents.PendingChange { ActorId = a_actorId, Type = a_type });
                return;
            }
            if (TryGetEvents(ComponentManagerEvents.__f_m_events(self), a_type, out var global)) global.OnChanged(a_actorId);
            if (ComponentManagerEvents.__f_m_eventsByActor(self).TryGetValue(a_actorId, out var byActor)
                && TryGetEvents(byActor, a_type, out var local))
                local.OnChanged(a_actorId);
        }

        [Restores("Core.Actors.ComponentManagerEvents", "OnChanged")]
        public static void Events_OnChangedStatic(int a_actorId, Type a_type, Dictionary<Type, CompEvents> a_events) {
            if (TryGetEvents(a_events, a_type, out var events)) events.OnChanged(a_actorId);
        }

        static Dictionary<Type, CompEvents> GetOrCreateActorEvents(ComponentManagerEvents self, int a_actorId) {
            var byActor = ComponentManagerEvents.__f_m_eventsByActor(self);
            if (!byActor.TryGetValue(a_actorId, out var events)) {
                events = new Dictionary<Type, CompEvents>();
                byActor[a_actorId] = events;
            }
            return events;
        }

        [Restores("Core.Actors.ComponentManagerEvents", "AddEventListenerForType")]
        public static void Events_AddEventListenerForType(ComponentManagerEvents self, int a_actorId, Type a_type, EventDelegate a_callback) {
            var events = GetOrCreateActorEvents(self, a_actorId);
            ComponentManagerEvents.AddEventListenerForType(a_type, a_callback, ref events);
        }

        [Restores("Core.Actors.ComponentManagerEvents", "RemoveEventListenerForType")]
        public static void Events_RemoveEventListenerForType(ComponentManagerEvents self, int a_actorId, Type a_type, EventDelegate a_callback) {
            if (!ComponentManagerEvents.__f_m_eventsByActor(self).TryGetValue(a_actorId, out var events)) return;
            ComponentManagerEvents.RemoveEventListenerForType(a_type, a_callback, ref events);
        }

        [Restores("Core.Actors.ComponentManagerEvents", "AddEventListener")]
        public static void Events_AddEventListenerForActor<T>(ComponentManagerEvents self, int a_actorId, EventDelegate a_callback) where T : IActorComponent {
            var events = GetOrCreateActorEvents(self, a_actorId);
            ComponentManagerEvents.AddEventListener<T>(a_callback, ref events);
        }

        [Restores("Core.Actors.ComponentManagerEvents", "RemoveEventListener")]
        public static void Events_RemoveEventListenerForActor<T>(ComponentManagerEvents self, int a_actorId, EventDelegate a_callback) where T : IActorComponent {
            if (!ComponentManagerEvents.__f_m_eventsByActor(self).TryGetValue(a_actorId, out var events)) return;
            ComponentManagerEvents.RemoveEventListener<T>(a_callback, ref events);
        }

        [Restores("Core.Actors.ComponentManagerEvents", "HasEvents")]
        public static bool Events_HasEvents(ComponentManagerEvents self, int a_actorId) {
            if (!ComponentManagerEvents.__f_m_eventsByActor(self).TryGetValue(a_actorId, out var events)) return false;
            if (events.Count == 0) return false;
            foreach (var kv in events)
                if (CompEvents.__f_m_events(kv.Value).Count > 0) return true;
            return false;
        }

        // Logs listeners that outlived their actor (bind leak), then drops the actor's event table.
        [Restores("Core.Actors.ComponentManagerEvents", "OnActorDestroyed")]
        public static void Events_OnActorDestroyed(ComponentManagerEvents self, int a_actorId) {
            var byActor = ComponentManagerEvents.__f_m_eventsByActor(self);
            if (!byActor.TryGetValue(a_actorId, out var events)) return;
            foreach (var kv in events) {
                var list = CompEvents.__f_m_events(kv.Value);
                if (list.Count <= 0) continue;
                var sb = new StringBuilder();   // approx: native rents from StringBuilderPool
                foreach (var listener in list) {
                    if (listener.Target != null) sb.Append(listener.Target.ToString());
                    sb.Append(":");
                    sb.Append(listener.Method?.ToString());
                    sb.Append(", ");
                }
                Debug.LogException(new Exception(string.Format("Actor {0} still had {1} binds active on destroy : ({2})",
                    a_actorId, kv.Key, sb.ToString())));
            }
            byActor.Remove(a_actorId);
        }
    }
}
