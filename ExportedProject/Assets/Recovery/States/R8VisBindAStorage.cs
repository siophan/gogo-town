using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Bags;
using Core.Common;
using Core.Tools.Extensions;
using Core.Utils;
using Core.Visuals.Components;
using Core.Managers;
using Core.Visuals.Types;
using Core.Visuals.Types.Components;
using UnityEngine;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.States {
    // Pass 8 (visbindA): where stored items / bags sit on an actor visual.
    public static class R8VisBindAStorage {
        const string TS = "Core.Visuals.Types.Components.ActorVisualStoragePosition";
        const string TP = "Core.Visuals.Types.Components.ActorVisualPlinthPosition";

        // =====================================================================================
        // ActorVisualStoragePosition / ActorVisualPlinthPosition
        // =====================================================================================
        [Restores(TS, ".ctor")]
        public static void Storage_Ctor(ActorVisualStoragePosition self) { }

        [Restores(TS, "OnSetBindsInternal")]
        public static void Storage_OnSetBindsInternal(ActorVisualStoragePosition self, bool a_isFreshlyCreated) { }

        [Restores(TS, "OnClearBindsInternal")]
        public static void Storage_OnClearBindsInternal(ActorVisualStoragePosition self) { }

        [Restores(TS, "MatchesTag")]
        public static bool Storage_MatchesTag(ActorVisualStoragePosition self, Tag a_compareTag) => self.m_optionalTagRef == a_compareTag;

        [Restores(TS, "PositionInStorage", IsStatic = false)]
        public static void Storage_PositionInStorage(ActorVisualStoragePosition self, ActorVisual_Item a_actorVisualItem, int a_itemId, int a_storageTarget, float a_itemUnitSize) {
            Vector3 offset = Singleton<VisualItemSorting>.Instance.GetStoredPositionOffset(a_itemId, a_storageTarget, a_itemUnitSize, false);
            self.PositionInStorage(a_actorVisualItem, offset);
        }

        // The item sits at the offset in the attach point's space (TRS with unit scale) and takes its rotation.
        [Restores(TS, "PositionInStorage", IsStatic = false)]
        public static void Storage_PositionInStorageOffset(ActorVisualStoragePosition self, ActorVisual_Item a_actorVisualItem, Vector3 a_positionOffset) {
            Matrix4x4 matrix = Matrix4x4.TRS(self.m_attachPoint.position, self.m_attachPoint.rotation, Vector3.one);
            a_actorVisualItem.transform.position = matrix.MultiplyPoint(a_positionOffset);
            a_actorVisualItem.RotationTransform.rotation = matrix.rotation;
        }

        [Restores(TP, ".ctor")]
        public static void Plinth_Ctor(ActorVisualPlinthPosition self) { }

        [Restores(TP, "PositionInStorage")]
        public static void Plinth_PositionInStorage(ActorVisualPlinthPosition self, ActorVisual_Item a_actorVisualItem, int a_itemId, int a_storageTarget, float a_itemUnitSize) {
            Vector3 offset = Singleton<VisualItemSorting>.Instance.GetStoredPositionOffset(a_itemId, a_storageTarget, a_itemUnitSize, true);
            offset.z = 0f;
            self.PositionInStorage(a_actorVisualItem, offset);
        }
    
        // =====================================================================================
        // ActorVisualBagPosition (0x180aef...): bag visuals attached to an actor, pooled per bag definition.
        // =====================================================================================
        const string TB = "Core.Visuals.Types.Components.ActorVisualBagPosition";

        [Restores(TB, ".ctor")]
        public static void Bag_Ctor(ActorVisualBagPosition self) {
            self.m_bagCache = new Dictionary<BagDefSO, List<GameObject>>();
            self.m_activeBags = new Dictionary<UID, GameObject>();
        }

        [Restores(TB, "OnSetBindsInternal")]
        public static void Bag_OnSetBindsInternal(ActorVisualBagPosition self, bool a_isFreshlyCreated) {
            if (!BagModule.Component.Components.TryGet(self.m_actorId, out BagModule.Component _)) return;
            ComponentManager.Instance.Events.AddEventListener<BagModule.Component>(self.m_actorId, new EventDelegate(self.OnBagChanged));
            self.OnBagChanged(self.m_actorId);
        }

        [Restores(TB, "OnClearBindsInternal")]
        public static void Bag_OnClearBindsInternal(ActorVisualBagPosition self) {
            if (BagModule.Component.Components.TryGet(self.m_actorId, out BagModule.Component _))
                ComponentManager.Instance.Events.RemoveEventListener<BagModule.Component>(self.m_actorId, new EventDelegate(self.OnBagChanged));
            foreach (KeyValuePair<UID, GameObject> active in self.m_activeBags) {
                active.Value.SetActive(false);
                self.ReturnBag(active.Key, active.Value);
            }
            self.m_activeBags.Clear();
            foreach (List<GameObject> cached in self.m_bagCache.Values) {
                foreach (GameObject go in cached) {
                    if (go != null) go.SafeDestroy();
                }
            }
            self.m_bagCache.Clear();
        }

        // A bag shows when its definition has no size or it holds something.
        [Restores(TB, "OnBagChanged")]
        public static void Bag_OnBagChanged(ActorVisualBagPosition self, int a_actorId) {
            BagModule.Component bagC = BagModule.Component.Components.Get(a_actorId);
            if (bagC.BagContents == null) return;
            foreach (KeyValuePair<UID, List<int>> contents in bagC.BagContents) {
                BagModule.BagSlot slot = bagC.GetBagInstanceSlot(contents.Key);
                bool visible = slot.BagDef.Size == 0 || contents.Value.Count > 0;
                self.ToggleBag(bagC, contents.Key, visible);
            }
        }

        [Restores(TB, "ToggleBag")]
        public static void Bag_ToggleBag(ActorVisualBagPosition self, BagModule.Component a_bagModuleC, UID a_bKey, bool a_isVisible) {
            if (!a_isVisible) {
                if (self.m_activeBags.TryGetValue(a_bKey, out GameObject shown)) self.ReturnBag(a_bKey, shown);
                return;
            }
            if (self.m_activeBags.TryGetValue(a_bKey, out GameObject _)) return;
            BagModule.BagSlot slot = a_bagModuleC.GetBagInstanceSlot(a_bKey);
            GameObject bag = self.GetBag(a_bagModuleC.GetBagType(a_bKey), slot.AttachPoint);
            if (bag.TryGetComponent(out VisualSpiceBind spice)) {
                // Inlined ActorVisualBind.Bind(m_actorId, false).
                spice.Bind(self.m_actorId, false);
            }
            self.m_activeBags[a_bKey] = bag;
            // Inlined GetAttachPoint(slot).
            Transform attach = self.GetAttachPoint(slot);
            bag.transform.SetParent(attach, false);
            bag.transform.localPosition = Vector3.zero;
            bag.transform.localRotation = Quaternion.identity;
        }

        // Natively the bag stays in m_activeBags; only the pool gets it back.
        [Restores(TB, "ReturnBag")]
        public static void Bag_ReturnBag(ActorVisualBagPosition self, UID a_bagId, GameObject a_bag) {
            if (a_bag.TryGetComponent(out VisualSpiceBind spice)) spice.Clear();
            BagComponent bagComponent = a_bag.GetComponent<BagComponent>();
            if (bagComponent == null) return;
            if (!self.m_bagCache.TryGetValue(bagComponent.BagType, out List<GameObject> _))
                self.m_bagCache[bagComponent.BagType] = new List<GameObject>();
            self.m_bagCache[bagComponent.BagType].Add(a_bag);
        }

        [Restores(TB, "GetBag")]
        public static GameObject Bag_GetBag(ActorVisualBagPosition self, BagDefSO a_bag, BagModule.BagSlot.EBagAttachPoint a_attachPoint) {
            if (self.m_bagCache.TryGetValue(a_bag, out List<GameObject> cached) && cached.Count > 0) {
                GameObject pooled = self.m_bagCache[a_bag][0];
                self.m_bagCache[a_bag].RemoveAt(0);
                pooled.SetActive(true);
                return pooled;
            }
            GameObject go = R8VisBindAConstruct.InstantiateNow(a_bag.Visual(a_attachPoint));
            if (go != null) {
                // Inlined GameObjectExtensions.GetOrAddComponent<BagComponent>().
                if (!go.TryGetComponent(out BagComponent bagComponent)) bagComponent = go.AddComponent<BagComponent>();
                if (bagComponent != null) bagComponent.BagType = a_bag;
            }
            return go;
        }

        [Restores(TB, "GetAttachPoint")]
        public static Transform Bag_GetAttachPoint(ActorVisualBagPosition self, BagModule.BagSlot a_slot) {
            foreach (ActorVisualBagPosition.BagAttach attach in self.m_attachPoint) {
                if (attach.Type == a_slot.AttachPoint) return attach.AttachPoint;
            }
            return null;
        }
}
}
