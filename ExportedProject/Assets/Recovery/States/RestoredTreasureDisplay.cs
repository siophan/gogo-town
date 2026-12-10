using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Treasure;
using Core.Commands;
using Core.Common;
using Core.Data;
using Core.GameLogic;
using Core.Localization;
using Core.Managers;
using Core.Serialization;
using Core.UI.Menus.Manage;
using Core.Utils;
using UnityEngine.AddressableAssets;
using DisplayC = Core.Actors.Treasure.TreasureDisplayModule.Component;
using DisplayItem = Core.Actors.Treasure.TreasureDisplayModule.Component.DisplayItem;
using Slot = Core.Actors.Treasure.TreasureDisplayModule.Slot;
using TreasureRef = Core.Common.UIDCollectionBase<Core.Actors.Treasure.ActorCategoryCollection_Treasure.Data>.Ref;

namespace GGT.Recovery.States {
    // Core.Actors.Treasure.TreasureDisplayModule (+Component, +Component.DisplayItem): a display stand with several
    // treasure slots. Each slot (Slot.GUID) holds a collected treasure actor as a child, recorded in
    // m_managedSlots[guid] = actor id; unslotted collected treasure lives in limbo.
    // Translated from isil-annotated/TreasureDisplayModule*.txt.
    public static class RestoredTreasureDisplay {
        const string M = "Core.Actors.Treasure.TreasureDisplayModule";
        const string C = "Core.Actors.Treasure.TreasureDisplayModule/Component";
        const string DI = "Core.Actors.Treasure.TreasureDisplayModule/Component/DisplayItem";
        const string INJ = "Core.Actors.Modules.IActionsModuleInjector.";

        // ======================= module =======================
        [Restores(M, "GetSlot")]
        public static Slot GetSlot(TreasureDisplayModule self, int a_guid) {
            foreach (Slot slot in self.AssignableSlots) {
                if (slot.GUID == a_guid) return slot;
            }
            throw new Exception(string.Format("Unable to find slot {0}", a_guid));
        }

        [Restores(M, "GetSlotIndex")]
        public static int GetSlotIndex(TreasureDisplayModule self, int a_guid) {
            for (int i = 0; i < self.AssignableSlots.Length; i++) {
                if (self.AssignableSlots[i].GUID == a_guid) return i;
            }
            return -1;
        }

        [Restores(M, INJ + "ShouldInjectActions")]
        public static bool ShouldInjectActions(TreasureDisplayModule self, Actor a_actor) => TreasureDisplayModule.__f_m_addManageAction(self);

        // A fresh ActionsModule holding the global manage action.
        [Restores(M, INJ + "InitialiseActionsComponent")]
        public static ActionsModule.Component InitialiseActionsComponent(TreasureDisplayModule self) {
            if (!GlobalVariableManager.TryGet<GlobalVars_Logic>(out var logic))
                throw new Exception("Unable to find logic vars");
            var module = new ActionsModule();
            module.SetAction(logic.ManageAction);
            return new ActionsModule.Component { Source = module };
        }

        // The export gave the module an explicit (empty) copy of the interface default method; native has none, so the
        // default implementation applies (same forward as StorageModule in RestoredModulesCore).
        [Restores(M, INJ + "TryAddActionsComponent")]
        public static void TryAddActionsComponent(TreasureDisplayModule self, Actor a_actor) =>
            RestoredModulesCore.TryAddActionsComponentImpl(self, a_actor);

        // Native keeps the two delegates in <ValidateModule>b__11_0 / b__11_1.
        [Restores(M, "ValidateModule")]
        public static bool ValidateModule(TreasureDisplayModule self, out string a_reason) {
            if (self.AssignableSlots != null) {
                ValidationHelper.ValidateGUIDS(self.AssignableSlots.Length,
                    a_index => self.AssignableSlots[a_index].GUID,
                    (a_index, a_guid) => self.AssignableSlots[a_index].GUID = a_guid);
            }
            a_reason = null;
            return self.__base_ValidateModule(ref a_reason);
        }

        // ======================= component: plumbing =======================
        // Native caches this delegate in <>c.<>9__14_0 (<SerializeChild>b__14_0).
        static readonly Serializer.ActionRefT<int, int> s_serializeSlot = (ref int a_key, ref int a_value, Serializer a_serializer1) => {
            a_serializer1.AddInt(74, ref a_key, 0);
            a_serializer1.AddInt(74, ref a_value, 0);
        };

        [Restores(C, "SerializeChild")]
        public static void SerializeChild(ref DisplayC self, Serializer a_serializer) {
            var fallback = new Dictionary<int, int>();
            a_serializer.AddDictionary(74, ref DisplayC.__f_m_managedSlots(ref self), fallback, s_serializeSlot);
        }

        [Restores(C, "get_ManagedSlots")]
        public static Dictionary<int, int> get_ManagedSlots(ref DisplayC self) => DisplayC.__f_m_managedSlots(ref self);

        [Restores(C, "set_ManagedSlots")]
        public static void set_ManagedSlots(ref DisplayC self, Dictionary<int, int> value) => DisplayC.__f_m_managedSlots(ref self) = value;

        // Native keeps this in the compiler-generated iterator <get_AllSlotGuids>d__35 (it captures a copy of the component).
        [Restores(C, "get_AllSlotGuids")]
        public static IEnumerable<int> get_AllSlotGuids(ref DisplayC self) => AllSlotGuids(self); // approx: C# iterator instead of the native state machine type

        static IEnumerable<int> AllSlotGuids(DisplayC a_this) {
            foreach (Slot slot in a_this.Source.AssignableSlots) yield return slot.GUID;
        }

        // ======================= component: slot queries =======================
        // Every slot of the module holds an actor (id > 0).
        [Restores(C, "get_IsFull")]
        public static bool get_IsFull(ref DisplayC self) {
            Dictionary<int, int> slots = DisplayC.__f_m_managedSlots(ref self);
            if (slots == null) return false;
            foreach (Slot slot in self.Source.AssignableSlots) {
                if (!slots.TryGetValue(slot.GUID, out int actorId) || actorId <= 0) return false;
            }
            return true;
        }

        [Restores(C, "get_HasTreasure")]
        public static bool get_HasTreasure(ref DisplayC self) {
            foreach (KeyValuePair<int, int> slot in DisplayC.__f_m_managedSlots(ref self)) {
                if (slot.Value > 0) return true;
            }
            return false;
        }

        [Restores(C, "IsSlotManaged")]
        public static bool IsSlotManaged(ref DisplayC self, int a_guid) => IManaged<int>.TryGetManagedValue(self, a_guid, out int _);

        [Restores(C, "IsSlotLocked")]
        public static bool IsSlotLocked(ref DisplayC self, int a_guid) => false;

        // The slot's own description, else the display name of its single allowed category.
        [Restores(C, "GetSlotHeaderLabel")]
        public static LocalizedString GetSlotHeaderLabel(ref DisplayC self, int a_guid) {
            Slot slot = self.Source.GetSlot(a_guid);
            if (!slot.SlotDescription.IsEmpty) return slot.SlotDescription;
            if (slot.AllowedCategories.Length == 1 && slot.AllowedCategories[0].TryResolve(out ActorCategoryCollection_Treasure.Data category))
                return category.DisplayName;
            return LocalizedString.Empty;
        }

        [Restores(C, "GetEquippedLabel")]
        public static LocalizedString GetEquippedLabel(ref DisplayC self, int a_guid) {
            if (!IManaged<int>.TryGetManagedValue(self, a_guid, out int actorId)) return LocalizedString.Empty;
            return ActorComponent.Components.Get(actorId).DisplayName;
        }

        [Restores(C, "GetEquippedSubLabel")]
        public static LocalizedString GetEquippedSubLabel(ref DisplayC self, int a_guid) => LocalizedString.Empty;

        [Restores(C, "GetEquippedIcon")]
        public static AssetReferenceSprite GetEquippedIcon(ref DisplayC self, int a_guid) {
            if (!IManaged<int>.TryGetManagedValue(self, a_guid, out int actorId)) return null;
            return IconModule.GetIconOrElse(actorId, null);
        }

        [Restores(C, "TryGetEquippedItem")]
        public static bool TryGetEquippedItem(ref DisplayC self, int a_guid, out IManageItem a_item) {
            a_item = null;
            if (!IManaged<int>.TryGetManagedValue(self, a_guid, out int actorId)) return false;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) return false;
            a_item = new DisplayItem(actor);
            return true;
        }

        // "None" + the current treasure first (when the slot holds one), then every collected treasure in limbo whose
        // category the slot allows, sorted by type name.
        [Restores(C, "PopulateDisplayItems")]
        public static void PopulateDisplayItems(ref DisplayC self, int a_guid, ref List<IManageItem> a_results) {
            Slot slot = self.Source.GetSlot(a_guid);
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> collected)) {
                TreasureInventory.GetCollectedTreasure(ref collected, true);
                if (DisplayC.__f_m_managedSlots(ref self).TryGetValue(a_guid, out int currentId) && currentId >= 0
                    && SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(currentId, out Actor current)) {
                    a_results.Add(new DisplayItem(null));
                    a_results.Add(new DisplayItem(current));
                }
                using (ThreadSafeListPool<Actor>.Get(out List<Actor> candidates)) {
                    foreach (int id in collected) {
                        if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                        if (!(Actor.__f_m_actorType(actor) is TreasureActorType treasure)) continue;
                        if (slot.AllowedCategories.Length != 0 && !slot.AllowedCategories.Contains(treasure.TreasureCategory)) continue;
                        candidates.Add(actor);
                    }
                    candidates.Sort(Sorting.Compare_ActorTypeName);
                    foreach (Actor actor in candidates) a_results.Add(new DisplayItem(actor));
                }
            }
        }

        [Restores(C, "IsEquipped")]
        public static bool IsEquipped(ref DisplayC self, int a_guid, IManageItem a_item) {
            if (!(a_item is DisplayItem))
                throw new Exception(string.Format("Expected {0}, got {1}", typeof(DisplayItem), a_item.GetType()));
            Actor target = ((DisplayItem)a_item).Target;
            if (target == null) return false;
            if (!IManaged<int>.TryGetManagedValue(self, a_guid, out int actorId)) return false;
            return Actor.__f_m_id(target) == actorId;
        }

        // ======================= component: equipping =======================
        [Restores(C, "EquipItem")]
        public static void EquipItem(ref DisplayC self, int a_guid, int a_agentId, int a_id) {
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_id, out Actor _)) self.AssignActorToSlot(a_id, a_guid);
            else self.ClearActorAtSlot(a_guid);
        }

        // Moves a treasure actor (allowed by the slot's categories) out of limbo into the slot as a child of the display.
        [Restores(C, "AssignActorToSlot")]
        public static void AssignActorToSlot(ref DisplayC self, int a_actorId, int a_guid) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return;
            if (!(Actor.__f_m_actorType(actor) is TreasureActorType treasure)) return;
            Slot slot = self.Source.GetSlot(a_guid);
            if (slot.AllowedCategories.Length != 0 && !slot.AllowedCategories.Contains(treasure.TreasureCategory)) return;
            Dictionary<int, int> slots = DisplayC.__f_m_managedSlots(ref self);
            int existing = slots.TryGetValue(a_guid, out int value) ? value : 0;
            if (a_actorId == existing) return;
            bool _ = self.IsFull; // native evaluates and discards it
            if (existing > 0) self.ClearActorAtSlot(a_guid);
            if (LimboComponent.Components.Has(a_actorId)) {
                if (LimboComponent.Components.TryGet(a_actorId, out LimboComponent _))
                    LimboComponent.Components.Remove(a_actorId, true);
            }
            Actor.AddChild(self.ActorId, a_actorId, true, false, false);
            DisplayC.__f_m_managedSlots(ref self)[a_guid] = a_actorId;
        }

        // Detaches the slotted actor and sends it back to limbo.
        [Restores(C, "ClearActorAtSlot")]
        public static void ClearActorAtSlot(ref DisplayC self, int a_guid) {
            if (!DisplayC.__f_m_managedSlots(ref self).TryGetValue(a_guid, out int actorId) || actorId <= 0) return;
            bool _ = self.IsFull; // native evaluates and discards it
            DisplayC.__f_m_managedSlots(ref self).Remove(a_guid);
            Actor.DetachChild(actorId, true, true);
            LimboComponent.SendToLimbo(actorId, false);
        }

        // Empties every slot of the display (treasure goes back to limbo) and commits the component.
        [Restores(C, "ReleaseAllTreasure")]
        public static void ReleaseAllTreasure(int a_actorId) {
            if (!DisplayC.Components.TryGet(a_actorId, out DisplayC component)) return;
            Dictionary<int, int> slots = DisplayC.__f_m_managedSlots(ref component);
            if (slots == null) return;
            using (ThreadSafeListPool<int>.Get(out List<int> guids)) {
                foreach (KeyValuePair<int, int> slot in slots) guids.Add(slot.Key);
                foreach (int guid in guids) component.ClearActorAtSlot(guid);
                DisplayC.Components.Commit(component, true);
            }
        }

        // ======================= DisplayItem =======================
        [Restores(DI, ".ctor")]
        public static void DisplayItem_Ctor(ref DisplayItem self, Actor a_actor) => self.Target = a_actor;

        [Restores(DI, "get_IsEmpty")]
        public static bool DisplayItem_IsEmpty(ref DisplayItem self) => self.Target == null;

        [Restores(DI, "get_DisplayName")]
        public static LocalizedString DisplayItem_DisplayName(ref DisplayItem self) {
            if (self.Target == null) return LocalizedString.Empty;
            return ActorUtils.GetActorName(Actor.__f_m_id(self.Target), false);
        }

        [Restores(DI, "get_Icon")]
        public static AssetReferenceSprite DisplayItem_Icon(ref DisplayItem self) {
            if (self.Target == null) return null;
            return IconModule.GetIcon(Actor.__f_m_actorType(self.Target));
        }

        [Restores(DI, "EquipItem")]
        public static void DisplayItem_EquipItem(ref DisplayItem self, int a_target, int a_slotId, int a_agentId) {
            int value = self.Target == null ? -1 : Actor.__f_m_id(self.Target);
            CMD_EquipManagedItem_Treasure.Run(a_target, a_slotId, a_agentId, value);
        }
    }
}
