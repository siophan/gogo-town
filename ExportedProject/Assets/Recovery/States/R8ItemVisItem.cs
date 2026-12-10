using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Dockable;
using Core.Actors.Types;
using Core.Common;
using Core.Debugging;
using Core.Tools.Extensions;
using Core.Data;
using Core.Items;
using Core.Managers;
using Core.Visuals;
using Core.Visuals.Types;
using Core.Visuals.Types.Components;
using UnityEngine;
using UnityEngine.Rendering;

namespace GGT.Recovery.States {
    // Core.Visuals.Types.ActorVisual_Item (visual of every item actor: held items, items in storage), translated from native code.
    public static class R8ItemVisItem {
        const string T = "Core.Visuals.Types.ActorVisual_Item";

        static bool TryGetActor(int a_id, out Actor a_actor) =>
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_id, out a_actor);

        [Restores(T, ".cctor")]
        public static void Cctor() {
            ActorVisual_Item.s_itemDefaultOffsetPos = new Vector3(-0.0734873116016388f, 0.10777299851179123f, 0.016081679612398148f);
            // approx: native calls Quaternion.Internal_FromEulerRad with these radians directly; Euler(deg) re-multiplies by Deg2Rad
            ActorVisual_Item.s_itemDefaultOffsetRot =
                Quaternion.Euler(new Vector3(0.15647311508655548f, 4.644824028015137f, 4.706415176391602f) * Mathf.Rad2Deg);
        }

        [Restores(T, ".ctor")]
        public static void Ctor(ActorVisual_Item self) {
            self.m_overrideAttachLSPos = ActorVisual_Item.s_itemDefaultOffsetPos;
            self.m_overrideAttachLSRot = ActorVisual_Item.s_itemDefaultOffsetRot.eulerAngles;
            self.m_cachedParentId = -1;
            self.m_cachedRootId = -1;
            self.m_shadowDirty = true;
        }

        [Restores(T, "get_UseSampledYPos")]
        public static bool get_UseSampledYPos(ActorVisual_Item self) {
            if (self.Id <= 0) return false;
            Actor actor = SingletonManager<ActorManager>.Instance.m_actors[self.Id];
            return Actor.__f_m_parentId(actor) <= 0;
        }

        [Restores(T, "set_TransformUpdateMode")]
        public static void set_TransformUpdateMode(ActorVisual_Item self, ActorVisual.ETransformUpdateMode value) {
            if (self.m_transformUpdateMode == value) return;
            self.SetDirty(1);
            self.m_transformUpdateMode = value;
        }

        [Restores(T, "get_NeedsCacheRetry")]
        public static bool get_NeedsCacheRetry(ActorVisual_Item self) =>
            !self.m_hasCachedStorage_Self || !self.m_hasCachedStorage_Parent;

        [Restores(T, "InitInternal")]
        public static void InitInternal(ActorVisual_Item self) {
            self.m_transform = self.transform;
            if (self.m_rotationTransform == null)
                self.m_rotationTransform = self.m_transform.GetChild(0);
            self.m_renderers = self.gameObject.GetComponentsInChildren<Renderer>(true);
        }

        [Restores(T, "ReturnVisualInternal")]
        public static void ReturnVisualInternal(ActorVisual_Item self) {
            self.ClearVisualAttach();
            self.DetachHeldItem();
            ComponentManager.Instance.Events.RemoveEventListener<FluxModule.Component>(self.Id, self.EVENT_OnFluxChanged);
            if (self.m_storageTarget > 0)
                ComponentManager.Instance.Events.RemoveEventListener<PositionModule.Component>(self.m_storageTarget, self.EVENT_OnPosRotUpdated);
            self.m_storageTarget = 0;
            self.StorageIdCache = -1;
            self.m_cachedParentId = -1;
            self.m_cachedRootId = -1;
            self.m_hasCachedStorage_Parent = false;
            self.m_hasCachedStorage_Self = false;
        }

        [Restores(T, "OnActorBindInternal")]
        public static void OnActorBindInternal(ActorVisual_Item self) {
            ComponentManager.Instance.Events.AddEventListener<FluxModule.Component>(self.Id, self.EVENT_OnFluxChanged);
            self.SetDirty(1);
        }

        [Restores(T, "HasParentChanged")]
        public static bool HasParentChanged(ActorVisual_Item self) {
            if (!TryGetActor(self.Id, out Actor actor)) return true;
            int parent = Actor.__f_m_parentId(actor) > 0 ? Actor.__f_m_parentId(actor) : -1;
            return parent != self.m_cachedParentId;
        }

        [Restores(T, "EVENT_OnFluxChanged")]
        public static void EVENT_OnFluxChanged(ActorVisual_Item self, int a_actorId) {
            self.SetDirty(2);
            self.m_shadowDirty = true;
        }

        [Restores(T, "EVENT_OnPosRotUpdated")]
        public static void EVENT_OnPosRotUpdated(ActorVisual_Item self, int a_actorId) => self.SetDirty(1);

        [Restores(T, "DoUpdate")]
        public static void DoUpdate(ActorVisual_Item self) {
            if (self.m_attachPoint != null) {
                bool needsPre = true;
                if (TryGetActor(self.Id, out Actor actor)) {
                    int parent = Actor.__f_m_parentId(actor) > 0 ? Actor.__f_m_parentId(actor) : -1;
                    needsPre = parent != self.m_cachedParentId;
                }
                if (needsPre) {
                    self.PreUpdateInternal();
                    if (self.m_attachPoint == null) return;
                }
                self.RotationTransform.rotation = self.m_attachPoint.rotation * self.m_attachLSRot;
                self.m_transform.position = self.m_attachPoint.TransformPoint(self.m_attachLSPos);
                return;
            }
            self.m_wasDirtyThisFrame = false;
            if (self.m_transformDirtyFrames > 0 || !self.m_hasCachedStorage_Self || !self.m_hasCachedStorage_Parent) {
                self.m_wasDirtyThisFrame = true;
                self.PreUpdateInternal();
                self.SyncTransformWithMode(self.m_transformUpdateMode);
                self.PostUpdateInternal();
            }
        }

        [Restores(T, "DoLateUpdate")]
        public static void DoLateUpdate(ActorVisual_Item self) {
            var flux = FluxModule.Component.Components;
            if (self.m_attachPoint != null) {
                if (flux.Has(self.Id)) return;
                if (!FluxModule.Component.Components.Has(self.m_cachedRootId)) return;
                if (self.m_attachPoint == null) return;
                self.RotationTransform.rotation = self.m_attachPoint.rotation * self.m_attachLSRot;
                self.m_transform.position = self.m_attachPoint.TransformPoint(self.m_attachLSPos);
                return;
            }
            if (self.m_storagePosition != null && self.m_storagePosition.m_animatedAttachPoint) {
                if (FluxModule.Component.Components.Has(self.Id)) return;
                self.PostUpdateInternal();
                return;
            }
            if (!self.m_wasDirtyThisFrame) return;
            if (self.m_cachedParentId <= 0) return;
            if (FluxModule.Component.Components.Has(self.Id)) return;
            if (!FluxModule.Component.Components.Has(self.m_storageTarget)) return;
            if (self.m_storageTarget <= 0) return;
            if (!FluxModule.Component.Components.Has(self.m_storageTarget)) return;
            self.PostUpdateInternal();
        }

        [Restores(T, "PreUpdateInternal")]
        public static void PreUpdateInternal(ActorVisual_Item self) {
            if (self.m_transformDirtyFrames <= 0 && self.m_hasCachedStorage_Self && self.m_hasCachedStorage_Parent) return;
            if (!TryGetActor(self.Id, out Actor actor)) return;
            int actorParent = Actor.__f_m_parentId(actor);
            int parent = actorParent > 0 ? actorParent : -1;
            if (parent == self.m_cachedParentId) {
                if (self.m_hasCachedStorage_Self && self.m_hasCachedStorage_Parent) return;
                if (actorParent <= 0) return;
                if (!StorageModule.Component.Components.TryGet(actorParent, out StorageModule.Component storage)) return;
                self.TryCacheStoragePosition(Actor.__f_m_parentId(actor), StorageModule.__f_m_optionalVisualTagMatch(storage.Source));
                if (self.m_storagePosition != null) self.SetDirty(1);
                return;
            }
            self.m_cachedParentId = parent;
            self.m_cachedRootId = Actor.GetRootActor(parent);
            self.SetDirty(1);
            self.m_shadowDirty = true;
            if (Actor.__f_m_parentId(actor) <= 0) {
                self.ClearVisualAttach();
                self.DetachHeldItem();
                return;
            }
            if (!StorageModule.Component.Components.TryGet(Actor.__f_m_parentId(actor), out StorageModule.Component storage2))
                self.ClearVisualAttach();
            else
                self.TryCacheStoragePosition(Actor.__f_m_parentId(actor), StorageModule.__f_m_optionalVisualTagMatch(storage2.Source));
            if (HoldModule.Component.Components.TryGet(Actor.__f_m_parentId(actor), out HoldModule.Component _))
                self.TryCacheHeldItemPosition(Actor.__f_m_parentId(actor));
            else
                self.DetachHeldItem();
        }

        [Restores(T, "PostUpdateInternal")]
        public static void PostUpdateInternal(ActorVisual_Item self) {
            if (self.m_storagePosition == null) return;
            GlobalVariableManager.TryGet(out GlobalVars_Items items);
            self.m_storagePosition.PositionInStorage(self, self.Id, self.m_storageTarget, items.ItemUnitSize);
        }

        [Restores(T, "GetFluxPivot")]
        public static Transform GetFluxPivot(ActorVisual_Item self) =>
            self.m_attachPoint != null ? self.m_attachPoint : self.transform;

        [Restores(T, "TryCacheHeldItemPosition")]
        public static void TryCacheHeldItemPosition(ActorVisual_Item self, int a_parentId) {
            if (self.m_attachPoint != null) return;
            int holder = Actor.GetParentActor(a_parentId);
            VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals);
            if (!visuals.TryGetVisualForActor(holder, out ActorVisual visual)) return;
            if (!(visual is ActorVisualHuman human)) return;
            self.AttachHeldItem(human.itemAttachT, self.GetAttachOffsetPos(), self.GetAttachOffsetRot());
        }

        [Restores(T, "AttachHeldItem")]
        public static void AttachHeldItem(ActorVisual_Item self, Transform a_transform, Vector3 a_localSpacePositionOffset,
                                          Quaternion a_localSpaceRotationOffset) {
            self.TransformUpdateMode = ActorVisual.ETransformUpdateMode.NO_UPDATE;
            if (self.m_attachPoint != a_transform) self.SetDirty(1);
            self.m_attachPoint = a_transform;
            self.transform.localPosition = Vector3.zero;
            self.RotationTransform.rotation = Quaternion.identity;
            self.m_attachLSPos = a_localSpacePositionOffset;
            self.m_attachLSRot = a_localSpaceRotationOffset;
        }

        [Restores(T, "DetachHeldItem")]
        public static void DetachHeldItem(ActorVisual_Item self) {
            if (self.m_attachPoint == null) return;
            self.SetDirty(1);
            self.m_attachPoint = null;
            self.TransformUpdateMode = ActorVisual.ETransformUpdateMode.UPDATE_VISUAL_FROM_SIM_COMPONENT;
        }

        [Restores(T, "UpdateItemShadows")]
        public static void UpdateItemShadows(ActorVisual_Item self) {
            if (!self.m_shadowDirty) return;
            bool hasFlux = FluxModule.Component.Components.Has(self.Id);
            self.m_shadowDirty = hasFlux;
            if (self.m_renderers == null) return;
            bool noShadow = StorageModule.Component.Components.HasInParent(self.Id) & !hasFlux;
            if (noShadow == self.m_cachedNoShadow) return;
            self.m_cachedNoShadow = noShadow;
            Renderer[] renderers = self.m_renderers;
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].shadowCastingMode = noShadow ? ShadowCastingMode.Off : ShadowCastingMode.On;
        }

        [Restores(T, "GetAttachOffsetPos")]
        public static Vector3 GetAttachOffsetPos(ActorVisual_Item self) =>
            self.m_overrideAttachOffset ? self.m_overrideAttachLSPos : ActorVisual_Item.s_itemDefaultOffsetPos;

        [Restores(T, "GetAttachOffsetRot")]
        public static Quaternion GetAttachOffsetRot(ActorVisual_Item self) =>
            self.m_overrideAttachOffset ? Quaternion.Euler(self.m_overrideAttachLSRot) : ActorVisual_Item.s_itemDefaultOffsetRot;

        [Restores(T, "ClearVisualAttach")]
        public static void ClearVisualAttach(ActorVisual_Item self) {
            if (self.m_storageTarget > 0) {
                Singleton<VisualItemSorting>.Instance.StartSortingStorage(self.m_storageTarget);
                ComponentManager.Instance.Events.RemoveEventListener<PositionModule.Component>(self.m_storageTarget, self.EVENT_OnPosRotUpdated);
                self.SetDirty(1);
            }
            self.m_storagePosition = null;
            self.m_attachedVisual = null;
            self.m_storageTarget = -1;
        }

        [Restores(T, "MatchStorage")]
        public static bool MatchStorage(ActorVisual_Item self, ActorVisualStoragePosition a_storage, Tag a_optionalMatchTag) =>
            a_storage.m_optionalTagRef == a_optionalMatchTag;

        [Restores(T, "TryCacheStoragePosition")]
        public static void TryCacheStoragePosition(ActorVisual_Item self, int a_storageId, Tag a_optionalMatchTag) {
            if (self.m_storageTarget != a_storageId) {
                if (self.m_storageTarget > 0)
                    ComponentManager.Instance.Events.RemoveEventListener<PositionModule.Component>(self.m_storageTarget, self.EVENT_OnPosRotUpdated);
                self.m_hasCachedStorage_Parent = false;
                self.m_hasCachedStorage_Self = false;
                self.m_attachedVisual = null;
                self.m_storagePosition = null;
                self.m_storageTarget = a_storageId;
                if (a_storageId > 0)
                    ComponentManager.Instance.Events.AddEventListener<PositionModule.Component>(self.m_storageTarget, self.EVENT_OnPosRotUpdated);
            }
            if (self.m_hasCachedStorage_Parent && self.m_hasCachedStorage_Self) return;
            if (!VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals)) return;
            if (!self.m_hasCachedStorage_Self) {
                if (!VisualModule.Component.Components.Has(a_storageId)) {
                    self.m_hasCachedStorage_Self = true;
                    self.SetDirty(1);
                } else if (visuals.TryGetVisualForActor(a_storageId, out ActorVisual visual)) {
                    self.m_hasCachedStorage_Self = true;
                    self.SetDirty(1);
                    self.m_attachedVisual = visual;
                    if (self.m_attachedVisual.TryGetBindComponent(out ActorVisualStoragePosition storagePos)
                        && storagePos.m_optionalTagRef == a_optionalMatchTag)
                        self.m_storagePosition = storagePos;
                }
            }
            if (self.m_hasCachedStorage_Parent) return;
            int parent = Actor.GetParentActor(a_storageId);
            if (parent == a_storageId) {
                self.m_hasCachedStorage_Parent = true;
                return;
            }
            if (self.m_storagePosition != null) return;
            if (!VisualModule.Component.Components.Has(parent)) {
                self.m_hasCachedStorage_Parent = true;
                self.SetDirty(1);
                return;
            }
            if (!visuals.TryGetVisualForActor(parent, out ActorVisual parentVisual)) return;
            self.m_hasCachedStorage_Parent = true;
            self.m_attachedVisual = parentVisual;
            self.SetDirty(1);
            if (self.m_attachedVisual.TryGetBindComponent(out ActorVisualStoragePosition parentStoragePos)
                && parentStoragePos.m_optionalTagRef == a_optionalMatchTag)
                self.m_storagePosition = parentStoragePos;
        }

        static Vector3 WorldPos(ref PositionModule.Component a_pos) {
            ref var level = ref PositionModule.Component.__f_m_levelPosition(ref a_pos);
            return PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref level) == 0
                ? PositionModule.Component.LevelPosition.__bf_RawWorldPosition(ref level)
                : PositionModule.Component.LevelPosition.__bf_RotatedWorldPosition(ref level);
        }

        [Restores(T, "UpdatePositionInternal")]
        public static void UpdatePositionInternal(ActorVisual_Item self) {
            if (self.Id <= 0) return;
            if (!TryGetActor(self.Id, out Actor actor)) return;
            self.UpdateItemShadows();
            GlobalVariableManager.TryGet(out GlobalVars_Items items);
            ItemSizeModule.Component sizeC = ItemSizeModule.Component.Components.Get(self.Id);
            Vector3Int size = ItemSizeModule.__f_m_itemSize(sizeC.Source).m_itemSize;
            Vector3 offset = new Vector3(0f, size.y * 0.5f, 0f) * items.ItemUnitSize;
            self.m_transform.localPosition = self.m_transform.localPosition + offset;
            int parentId = Actor.__f_m_parentId(actor);
            if (parentId <= 0) return;
            int rootId = Actor.GetRootActor(parentId);
            if (!TryGetActor(rootId, out Actor rootActor)) {
                Log.Error((object)string.Format("Error, Unable to resolve root actor from {0}, Parent:{1}, RootId:{2}",
                    Actor.__f_m_id(actor), Actor.__f_m_parentId(actor), rootId), null);
                return;
            }
            if (!TryGetActor(Actor.__f_m_parentId(actor), out Actor parentActor)) {
                Log.Error((object)string.Format("Error, Unable to resolve parent actor from {0}, Parent:{1}",
                    Actor.__f_m_id(actor), Actor.__f_m_parentId(actor)), null);
                return;
            }
            if (Actor.__f_m_actorType(rootActor) is ConstructionActorType) {
                VisualManager.Instance.TryGetModule<ActorVisuals>(out ActorVisuals visuals);
                if (!visuals.TryGetVisualForActor(rootId, out ActorVisual rootVisual)) return;
                if (!(rootVisual is ActorVisual_Construction construction)) return;
                Vector3 local = self.m_transform.localPosition;
                Vector3 itemLocal = construction.GetItemLocalPosition(self.Id);
                self.m_transform.localPosition = local - offset + itemLocal;
                return;
            }
            parentId = Actor.__f_m_parentId(actor);
            if (GrowModule.Component.Components.TryGet(parentId, out GrowModule.Component grow)) {
                if (!grow.TryGetChildPositionAndRotation(self.Id, out Vector3 childPos, out Quaternion childRot)) return;
                self.m_transform.localPosition = childPos;
                self.m_rotationTransform.rotation = childRot;
                return;
            }
            if (DockModule.Component.Components.Has(Actor.__f_m_parentId(actor))) {
                float halfX = size.x * 0.5f * items.ItemUnitSize;
                float halfZ = size.z * 0.5f * items.ItemUnitSize;
                DockModule.Component dock = DockModule.Component.Components.Get(Actor.__f_m_parentId(actor));
                if (dock.Source.DockType == (DockGrid.EDockType)1) halfZ *= -1f;
                PositionModule.Component parentPos = PositionModule.Component.Components.Get(Actor.__f_m_parentId(actor));
                FootprintModule.Component footprint = FootprintModule.Component.Components.Get(Actor.__f_m_parentId(actor));
                PositionModule.Component myPos = PositionModule.Component.Components.Get(self.Id);
                ref var myLevel = ref PositionModule.Component.__f_m_levelPosition(ref myPos);
                Vector3 localOffsets = PositionModule.Component.LevelPosition.__f_m_localOffsets(ref myLevel);
                int rotation = footprint.LocalRotation;
                float x, z;
                if (rotation == 0) {
                    x = localOffsets.x + halfX;
                    z = localOffsets.z + halfZ;
                } else {
                    Vector2 rotated = Vector2Extensions.RotateAroundPoint(new Vector2(localOffsets.x + halfX, localOffsets.z + halfZ),
                        new Vector2(0.5f, 0.5f), rotation);
                    x = rotated.x;
                    z = rotated.y;
                }
                Vector3 world = parentPos.UnityWorldPosition;
                self.m_transform.position = new Vector3(world.x + x, localOffsets.y + world.y, world.z + z) + offset;
                return;
            }
            if (StorageModule.Component.Components.Has(Actor.__f_m_parentId(actor))) {
                Singleton<VisualItemSorting>.Instance.StartSortingStorage(Actor.__f_m_parentId(actor));
                if (self.m_storagePosition != null) return;
                if (PositionModule.Component.Components.TryGet(Actor.__f_m_parentId(actor), out PositionModule.Component storagePos))
                    self.m_transform.localPosition = WorldPos(ref storagePos) + offset;
                Vector3 local = self.m_transform.localPosition;
                Vector3 stored = Singleton<VisualItemSorting>.Instance.GetStoredPositionOffset(self.Id, Actor.__f_m_parentId(actor), items.ItemUnitSize, true);
                self.m_transform.localPosition = local - offset + stored;
                return;
            }
            if (HoldModule.Component.Components.Has(Actor.__f_m_parentId(actor))) return;
            int index = Actor.__f_m_children(parentActor).IndexOf(self.Id);
            Vector3 lp = self.m_transform.localPosition;
            self.m_transform.localPosition = lp + (Vector3.up * 1.5f + new Vector3(0f, 0.25f, 0f) * index);
        }

        [Restores(T, "SetMaterialOverrideInternal")]
        public static void SetMaterialOverrideInternal(ActorVisual_Item self, Material[] a_material) {
            Dictionary<Renderer, Material[]> old = self.m_oldMaterialMappings;
            bool clear = a_material == null || a_material.Length == 0 || a_material[0] == null;
            if (old == null && clear) return;
            if (old == null) self.m_oldMaterialMappings = new Dictionary<Renderer, Material[]>();
            Renderer[] renderers = self.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++) {
                Renderer renderer = renderers[i];
                if (clear) {
                    if (old == null) continue;
                    if (self.m_oldMaterialMappings.TryGetValue(renderer, out Material[] mats))
                        renderer.sharedMaterials = mats;
                    continue;
                }
                if (old == null)
                    self.m_oldMaterialMappings.Add(renderer, (Material[])renderer.sharedMaterials.Clone());
                Material[] shared = renderer.sharedMaterials;
                for (int m = 0; m < shared.Length; m++)
                    shared[m] = a_material[m < a_material.Length - 1 ? m : a_material.Length - 1];
                renderer.sharedMaterials = shared;
            }
        }
    }
}
