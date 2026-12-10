using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Bags;
using Core.Common.UIDValidation;
using Core.Conditions;
using Core.Data;
using Core.Tools.Extensions;
using Core.GameLogic;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC;
using Core.NPC.Traits;
using Core.Serialization;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;
using BagC = Core.Bags.BagModule.Component;
using BagSlot = Core.Bags.BagModule.BagSlot;
using EBagAttachPoint = Core.Bags.BagModule.BagSlot.EBagAttachPoint;
using NpcDefC = Core.Actors.Modules.NPCDefinitionModule.Component;

namespace GGT.Recovery.States {
    // Round 8, area modA (requested extra): Core.Bags (BagModule + BagSlot + Component, BaggedComponent, BagDefSO,
    // BagDefSO_LeftRight, Condition_HasFreeBagHand, LogicElement_GiveBag). Belongs to no area of this pass.
    // ISIL BagModule*.txt, BaggedComponent.txt, BagDefSO*.txt. get_ActorId / set_ActorId are auto-property accessors.
    public static class R8ModABags {
        const string BM = "Core.Bags.BagModule";
        const string SLOT = "Core.Bags.BagModule/BagSlot";
        const string BC = "Core.Bags.BagModule/Component";
        const string BAGGED = "Core.Bags.BaggedComponent";
        const string DEF = "Core.Bags.BagDefSO";
        const string DEFLR = "Core.Bags.BagDefSO_LeftRight";
        const string COND = "Core.Bags.Condition_HasFreeBagHand";
        const string GIVE = "Core.Bags.LogicElement_GiveBag";

        static ActorManager Actors => SingletonManager<ActorManager>.Instance;

        // ================================================================ BagModule

        [Restores(BM, ".ctor")]
        public static void BagModule_Ctor(BagModule self) { }

        [Restores(BM, "UIDSourceCount")]
        public static int BagModule_UIDSourceCount(BagModule self, int a_validatorIndex) => BagModule.__f_m_bags(self).Length;

        [Restores(BM, "GetUIDSourceAt")]
        public static IUIDSource BagModule_GetUIDSourceAt(BagModule self, int a_validatorIndex, int a_index) => BagModule.__f_m_bags(self)[a_index];

        [Restores(BM, "SetUIDSourceAt")]
        public static void BagModule_SetUIDSourceAt(BagModule self, int a_validatorIndex, int a_index, UID a_uid) {
            BagSlot slot = BagModule.__f_m_bags(self)[a_index];
            slot.ID = a_uid;
            BagModule.__f_m_bags(self)[a_index] = slot;
        }

        // ================================================================ BagSlot

        [Restores(SLOT, "Serialize")]
        public static void Slot_Serialize(ref BagSlot self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(SLOT, "SerializeChild")]
        public static void Slot_SerializeChild(ref BagSlot self, Serializer a_serializer) {
            BagSlot.__f_m_id(ref self).AddSerialize(a_serializer, 14);
            a_serializer.AddEnum<EBagAttachPoint>(14, ref self.AttachPoint, EBagAttachPoint.Left);
            a_serializer.AddSO<BagDefSO>(14, ref self.BagDef, null);
        }

        [Restores(SLOT, "SetDefaultValues")]
        public static void Slot_SetDefaultValues(ref BagSlot self) { }

        [Restores(SLOT, "set_ID")]
        public static void Slot_set_ID(ref BagSlot self, UID value) => BagSlot.__f_m_id(ref self) = value;

        // ================================================================ BagModule.Component

        [Restores(BC, "SerializeChild")]
        public static void BagC_SerializeChild(ref BagC self, Serializer a_serializer) {
            a_serializer.AddUIDIntListDictionary(14, ref self.BagContents, new Dictionary<UID, List<int>>());
            a_serializer.AddChildList<BagSlot>(14, ref BagC.__f_m_bagInstances(ref self), new List<BagSlot>());
        }

        [Restores(BC, "SetDefaultValues")]
        public static void BagC_SetDefaultValues(ref BagC self) { }

        // A bag trait overrides everything; then the NPC definition's bags; then the module's own.
        [Restores(BC, "GetSourceBags")]
        public static BagSlot[] BagC_GetSourceBags(ref BagC self) {
            if (Trait_Bag.TryGetBagsFromTrait(self.ActorId, out BagSlot[] traitBags)) return traitBags;
            if (NpcDefC.Components.TryGet(self.ActorId, out NpcDefC npcDefC)) {
                BagSlot[] npcBags = npcDefC.m_npcDef.m_bags;
                if (npcBags != null && npcBags.Length > 0) return npcBags;
            }
            return BagModule.__f_m_bags(self.Source);
        }

        [Restores(BC, "get_BagFillPercent")]
        public static float BagC_get_BagFillPercent(ref BagC self) {
            float total = 0f;
            float filled = 0f;
            BagSlot[] bags = self.GetSourceBags();
            for (int i = 0; i < bags.Length; i++) {
                BagSlot slot = bags[i];
                total += slot.BagDef.Size;
                if (self.BagContents != null && self.BagContents.TryGetValue(slot.ID, out List<int> contents)
                    && contents != null && contents.Count > 0) {
                    filled += contents.Count;
                }
            }
            float percent = filled / total;
            if (0f > percent) return 0f;
            if (percent > 1f) return 1f;
            return percent;
        }

        // An existing bag with room (and the right type) or, while a hand is still free, a source bag not yet carried.
        [Restores(BC, "CanStore")]
        public static bool BagC_CanStore(int a_bagActor, int a_targetToStore) {
            if (!BagC.Components.TryGet(a_bagActor, out BagC bagC)) return false;
            bool leftUsed = false;
            bool rightUsed = false;
            List<BagSlot> instances = BagC.__f_m_bagInstances(ref bagC);
            if (instances != null && bagC.BagContents != null) {
                foreach (BagSlot slot in instances) {
                    if (slot.AttachPoint == EBagAttachPoint.Left) leftUsed = true;
                    if (slot.AttachPoint == EBagAttachPoint.Right) rightUsed = true;
                    if (!bagC.BagContents.TryGetValue(slot.ID, out List<int> contents)) continue;
                    BagDefSO def = slot.BagDef;
                    if (a_targetToStore != -1 && !def.CanStoreType(a_targetToStore)) continue;
                    if (contents.Count < def.Size) return true;
                }
            }
            if (leftUsed && rightUsed) return false;
            BagSlot[] source = bagC.GetSourceBags();
            for (int i = 0; i < source.Length; i++) {
                BagSlot slot = source[i];
                if (bagC.BagContents != null && bagC.BagContents.ContainsKey(slot.ID)) continue;
                if (slot.AttachPoint == EBagAttachPoint.Left && leftUsed) continue;
                if (slot.AttachPoint == EBagAttachPoint.Right && rightUsed) continue;
                BagDefSO def = slot.BagDef;
                if (a_targetToStore != -1 && !def.CanStoreType(a_targetToStore)) return false;
                return def.Size > 0;
            }
            return false;
        }

        [Restores(BC, "AddToBag")]
        public static bool BagC_AddToBag(int a_bagActor, int a_targetToStore) {
            if (!BagC.Components.TryGet(a_bagActor, out BagC bagC)) return false;
            if (!bagC.GetOrCreateContents(a_targetToStore, out UID instance)) return false;
            bagC.BagContents[instance].Add(a_targetToStore);
            BaggedComponent bagged = default;
            bagged.BagOwnerId = a_bagActor;
            BaggedComponent.Components.Add(a_targetToStore, bagged, false, false);
            ActorComponent actorC = ActorComponent.Components.Get(a_targetToStore);
            actorC.IsActive = false;
            ActorComponent.Components.Commit(actorC, true);
            HoldModule.Component.ClearHeldActor(a_bagActor, false, false);
            VisualModule.Component.ShowHide(a_targetToStore, false, true);
            Actor.AddChild(a_bagActor, a_targetToStore, true, false, false);
            BagC.Components.Commit(bagC, true);
            return true;
        }

        [Restores(BC, "RemoveFromBag")]
        public static bool BagC_RemoveFromBag(int a_bagActor, int a_itemToRemove) {
            if (!BaggedComponent.Components.TryGet(a_itemToRemove, out BaggedComponent bagged))
                throw new Exception(string.Format("{0} is not stored in a bag", a_itemToRemove));
            if (bagged.BagOwnerId != a_bagActor)
                throw new Exception(string.Format("{0} is not stored in this bag. It is stored in {1}", a_itemToRemove, bagged.BagOwnerId));
            if (!BagC.Components.TryGet(a_bagActor, out BagC bagC))
                throw new Exception(string.Format("{0} does not have bags", a_bagActor));
            if (!bagC.BagContents.TryGetValue(bagged.BagId, out List<int> contents))
                throw new Exception(string.Format("{0} does not have a bag with id {1}", a_bagActor, bagged.BagId));
            if (!contents.Contains(a_itemToRemove))
                throw new Exception(string.Format("{0} does not contain {1} in it's bag list", a_bagActor, a_itemToRemove));
            contents.Remove(a_itemToRemove);
            bagC.BagContents[bagged.BagId] = contents;
            BaggedComponent.Components.Remove(a_itemToRemove, false);
            ActorComponent actorC = ActorComponent.Components.Get(a_itemToRemove);
            actorC.IsActive = true;
            ActorComponent.Components.Commit(actorC, true);
            VisualModule.Component.ShowHide(a_itemToRemove, true, true);
            Actor.DetachChild(a_itemToRemove, false, false);
            BagC.Components.Commit(bagC, true);
            return true;
        }

        // A carried bag with room first; otherwise instance a source bag on a free hand.
        [Restores(BC, "GetOrCreateContents")]
        public static bool BagC_GetOrCreateContents(ref BagC self, int a_targetToStore, out UID a_instance) {
            List<BagSlot> instances = BagC.__f_m_bagInstances(ref self);
            if (instances != null) {
                foreach (BagSlot slot in instances) {
                    if (!self.BagContents.TryGetValue(slot.ID, out List<int> contents)) continue;
                    BagDefSO def = slot.BagDef;
                    if (a_targetToStore != -1 && !def.CanStoreType(a_targetToStore)) continue;
                    if (contents.Count < def.Size) {
                        a_instance = slot.ID;
                        return true;
                    }
                }
            }

            bool leftFree;
            bool rightFree;
            instances = BagC.__f_m_bagInstances(ref self);
            if (instances != null && instances.Count != 0) {
                if (instances.Count >= 2) {
                    a_instance = default;
                    return false;
                }
                leftFree = instances[0].AttachPoint == EBagAttachPoint.Right;
                rightFree = instances[0].AttachPoint == EBagAttachPoint.Left;
            } else {
                leftFree = true;
                rightFree = true;
            }

            BagSlot[] source = self.GetSourceBags();
            for (int i = 0; i < source.Length; i++) {
                BagSlot slot = source[i];
                bool free = slot.AttachPoint == EBagAttachPoint.Left && leftFree;
                if (!free && !(slot.AttachPoint == EBagAttachPoint.Right && rightFree)) continue;
                BagDefSO def = slot.BagDef;
                if (a_targetToStore != -1 && !def.CanStoreType(a_targetToStore)) continue;
                if (def.Size <= 0) continue;
                self.CreateBagInstance(slot);
                if (self.BagContents == null) self.BagContents = new Dictionary<UID, List<int>>();
                self.BagContents[slot.ID] = new List<int>();
                a_instance = slot.ID;
                return true;
            }
            a_instance = default;
            return false;
        }

        [Restores(BC, "CreateBagInstance")]
        public static void BagC_CreateBagInstance(ref BagC self, BagSlot a_bag) {
            if (BagC.__f_m_bagInstances(ref self) == null) BagC.__f_m_bagInstances(ref self) = new List<BagSlot>();
            if (!self.HasBagInstance(a_bag)) BagC.__f_m_bagInstances(ref self).Add(a_bag);
        }

        [Restores(BC, "HasBag")]
        public static bool BagC_HasBag(ref BagC self, BagDefSO a_bag) {
            List<BagSlot> instances = BagC.__f_m_bagInstances(ref self);
            if (instances == null) return false;
            foreach (BagSlot slot in instances) {
                if (slot.BagDef == a_bag) return true;
            }
            return false;
        }

        [Restores(BC, "HasBagInstance")]
        public static bool BagC_HasBagInstance(ref BagC self, BagSlot a_bag) {
            List<BagSlot> instances = BagC.__f_m_bagInstances(ref self);
            if (instances == null) return false;
            foreach (BagSlot slot in instances) {
                if (slot.ID == a_bag.ID) return true;
            }
            return false;
        }

        [Restores(BC, "GetBagInstanceSlot")]
        public static BagSlot BagC_GetBagInstanceSlot(ref BagC self, UID a_bagKey) {
            List<BagSlot> instances = BagC.__f_m_bagInstances(ref self);
            if (instances != null) {
                foreach (BagSlot slot in instances) {
                    if (slot.ID == a_bagKey) return slot;
                }
            }
            throw new Exception(string.Format("Unable to find bag for slot {0}", a_bagKey));
        }

        [Restores(BC, "GetBagType")]
        public static BagDefSO BagC_GetBagType(ref BagC self, UID a_bagKey) {
            List<BagSlot> instances = BagC.__f_m_bagInstances(ref self);
            if (instances != null) {
                foreach (BagSlot slot in instances) {
                    if (slot.ID == a_bagKey) return slot.BagDef;
                }
            }
            throw new Exception(string.Format("Unable to find bag for slot {0}", a_bagKey));
        }

        // A hand is free unless a carried bag sits on it; two carried bags means no free hand at all.
        [Restores(BC, "HasFreeHand")]
        public static bool BagC_HasFreeHand(ref BagC self, out bool a_leftHandFree, out bool a_rightHandFree) {
            a_leftHandFree = true;
            a_rightHandFree = true;
            List<BagSlot> instances = BagC.__f_m_bagInstances(ref self);
            if (instances == null || instances.Count == 0) return true;
            if (instances.Count >= 2) {
                a_leftHandFree = false;
                a_rightHandFree = false;
                return false;
            }
            a_leftHandFree = instances[0].AttachPoint == EBagAttachPoint.Right;
            a_rightHandFree = instances[0].AttachPoint == EBagAttachPoint.Left;
            return true;
        }

        // ================================================================ BaggedComponent

        [Restores(BAGGED, "TryGet")]
        public static bool Bagged_TryGet(ref BaggedComponent self, int a_actorId) => BaggedComponent.Components.TryGet(a_actorId, out self);

        [Restores(BAGGED, "Add")]
        public static void Bagged_Add(ref BaggedComponent self, int a_actorId, bool a_replaceIfExists) =>
            BaggedComponent.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(BAGGED, "Commit")]
        public static void Bagged_Commit(ref BaggedComponent self, bool a_triggerChangeEvent) => BaggedComponent.Components.Commit(self, a_triggerChangeEvent);

        [Restores(BAGGED, "TryGetInChildren")]
        public static bool Bagged_TryGetInChildren(ref BaggedComponent self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = BaggedComponent.Components.TryGetInChildren(a_parentId, out BaggedComponent child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(BAGGED, "ClearComponents")]
        public static void Bagged_ClearComponents(ref BaggedComponent self) => BaggedComponent.Components.ClearComponents();

        [Restores(BAGGED, "Dispose")]
        public static void Bagged_Dispose(ref BaggedComponent self) => self.Commit(true);

        [Restores(BAGGED, "Serialize")]
        public static void Bagged_Serialize(ref BaggedComponent self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(BAGGED, "SerializeChild")]
        public static void Bagged_SerializeChild(ref BaggedComponent self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.BagOwnerId, 0);
            self.BagId.AddSerialize(a_serializer, 14);
        }

        [Restores(BAGGED, "SetDefaultValues")]
        public static void Bagged_SetDefaultValues(ref BaggedComponent self) { }

        // ================================================================ BagDefSO

        [Restores(DEF, ".ctor")]
        public static void Def_Ctor(BagDefSO self) { }

        [Restores(DEF, "Visual")]
        public static AssetReferenceGameObject Def_Visual(BagDefSO self, EBagAttachPoint a_attachPoint) => self.m_bagVisual;

        [Restores(DEF, "CanStoreType")]
        public static bool Def_CanStoreType(BagDefSO self, int a_targetToStore) {
            ActorType type = Actors.GetActorType(a_targetToStore);
            TypeRef[] allowed = self.AllowedTypes;
            for (int i = 0; i < allowed.Length; i++) {
                TypeRef typeRef = allowed[i];
                Type allowedType = typeRef.Type;
                if (allowedType == type.GetType() || type.GetType().InheritsFrom(typeRef.Type)) return true;
            }
            return false;
        }

        [Restores(DEF, "CanStore")]
        public static bool Def_CanStore(BagDefSO self, int a_targetToStore, List<int> a_bagContents) {
            if (a_targetToStore != -1 && !self.CanStoreType(a_targetToStore)) return false;
            return a_bagContents.Count < self.Size;
        }

        [Restores(DEF, "CanStore")]
        public static bool Def_CanStore(BagDefSO self, int a_targetToStore) {
            if (a_targetToStore != -1 && !self.CanStoreType(a_targetToStore)) return false;
            return self.Size > 0;
        }

        // Takes the only free hand, or a seeded coin flip when both are free.
        [Restores(DEF, "AddBag")]
        public static bool Def_AddBag(BagDefSO self, int a_agent) {
            BagC bagC = BagC.Components.Get(a_agent);
            if (!bagC.HasFreeHand(out bool leftFree, out bool rightFree)) return false;
            EBagAttachPoint attachPoint;
            if (leftFree && !rightFree) attachPoint = EBagAttachPoint.Left;
            else if (!leftFree && rightFree) attachPoint = EBagAttachPoint.Right;
            else attachPoint = Rando.SeededGetChance(a_agent, new Vector2Int(1, 2)) ? EBagAttachPoint.Left : EBagAttachPoint.Right;
            BagSlot slot = default;
            BagSlot.__f_m_id(ref slot) = UID.Create();
            slot.AttachPoint = attachPoint;
            slot.BagDef = self;
            bagC.CreateBagInstance(slot);
            if (bagC.BagContents == null) bagC.BagContents = new Dictionary<UID, List<int>>();
            bagC.BagContents[BagSlot.__f_m_id(ref slot)] = new List<int>();
            bagC.Commit(true);
            return true;
        }

        [Restores(DEF, "GiveSouvenir")]
        public static void Def_GiveSouvenir(BagDefSO self, int a_actor) => self.AddBag(a_actor);

        [Restores(DEF, "CanGive")]
        public static bool Def_CanGive(BagDefSO self, int a_actor) {
            if (!BagC.Components.TryGet(a_actor, out BagC bagC)) return false;
            return bagC.HasFreeHand(out bool _, out bool _);
        }

        [Restores(DEFLR, ".ctor")]
        public static void DefLR_Ctor(BagDefSO_LeftRight self) { }

        [Restores(DEFLR, "Visual")]
        public static AssetReferenceGameObject DefLR_Visual(BagDefSO_LeftRight self, EBagAttachPoint a_attachPoint) {
            if (a_attachPoint == EBagAttachPoint.Right) return self.m_bagRightVisual;
            return self.m_bagVisual;
        }

        // ================================================================ Condition / logic element

        [Restores(COND, ".ctor")]
        public static void Cond_Ctor(Condition_HasFreeBagHand self) { }

        [Restores(COND, "EvaluateInternal")]
        public static bool Cond_EvaluateInternal(Condition_HasFreeBagHand self, ConditionElement.StateData a_stateData) {
            if (!BagC.Components.TryGet(a_stateData.Owner, out BagC bagC)) return false;
            return bagC.HasFreeHand(out bool _, out bool _);
        }

        [Restores(GIVE, ".ctor")]
        public static void Give_Ctor(LogicElement_GiveBag self) { }

        [Restores(GIVE, "CanExecute")]
        public static bool Give_CanExecute<T>(LogicElement_GiveBag self, T a_owner) where T : ILogicOwner {
            BagDefSO[] bags = LogicElement_GiveBag.__f_m_bags(self);
            if (bags == null || bags.Length == 0) return false;
            if (!BagC.Components.TryGet(a_owner.Agent, out BagC bagC)) return false;
            return bagC.HasFreeHand(out bool _, out bool _);
        }

        [Restores(GIVE, "Execute")]
        public static bool Give_Execute<T>(LogicElement_GiveBag self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success) where T : ILogicOwner {
            BagC bagC = BagC.Components.Get(a_owner.Agent);
            if (!bagC.HasFreeHand(out bool _, out bool _)) {
                a_success = false;
                return true;
            }
            Rando rando = Rando.transitory;
            BagDefSO[] bags = LogicElement_GiveBag.__f_m_bags(self);
            if (bags == null) {
                a_success = false;
                return true;
            }
            BagDefSO bag = bags[rando.Next(0, bags.Length)];
            a_success = bag.AddBag(a_owner.Agent);
            return true;
        }
    }
}
