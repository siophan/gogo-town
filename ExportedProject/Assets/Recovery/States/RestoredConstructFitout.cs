using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Commands;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents.Collections;
using Core.Localization;
using Core.Managers;
using Core.Serialization;
using Core.Story;
using Core.UI.Menus.Manage;
using UnityEngine;
using UnityEngine.AddressableAssets;
using FitoutC = Core.Actors.Modules.FitoutModule.Component;
using FitoutItem = Core.Actors.Modules.FitoutModule.Component.DisplayItem;

namespace GGT.Recovery.States {
    // Core.Actors.Modules.FitoutModule.Component (+DisplayItem): the single fitout slot (guid 0) of a building shell.
    // The fitout is a child actor of type BuildingFitoutActorType recorded in m_managedSlots[guid] = actor id.
    // Translated from isil-annotated/FitoutModule_NestedType_Component*.txt.
    public static class RestoredConstructFitout {
        const string C = "Core.Actors.Modules.FitoutModule/Component";
        const string DI = "Core.Actors.Modules.FitoutModule/Component/DisplayItem";

        static IManageItem MakeItem(BuildingFitoutActorType a_item) {
            var item = default(FitoutItem);
            item.Item = a_item;
            return item;
        }

        // ======================= serialisation / plumbing =======================
        // Native caches this delegate in <>c.<>9__14_0 (<SerializeChild>b__14_0).
        static readonly Serializer.ActionRefT<int, int> s_serializeSlot = (ref int a_key, ref int a_value, Serializer a_dictSerializer) => {
            a_dictSerializer.AddInt(14, ref a_key, 0);
            a_dictSerializer.AddInt(14, ref a_value, 0);
        };

        [Restores(C, "SerializeChild")]
        public static void SerializeChild(ref FitoutC self, Serializer a_serializer) {
            var fallback = new Dictionary<int, int>();
            a_serializer.AddDictionary(14, ref FitoutC.__f_m_managedSlots(ref self), fallback, s_serializeSlot);
        }

        [Restores(C, "get_ManagedSlots")]
        public static Dictionary<int, int> get_ManagedSlots(ref FitoutC self) => FitoutC.__f_m_managedSlots(ref self);

        [Restores(C, "set_ManagedSlots")]
        public static void set_ManagedSlots(ref FitoutC self, Dictionary<int, int> value) => FitoutC.__f_m_managedSlots(ref self) = value;

        [Restores(C, "get_CanChangeAfterSet")]
        public static bool get_CanChangeAfterSet(ref FitoutC self) =>
            SingletonManager<StoryManager>.Instance.IsFlagActive(GlobalVars_Flags.Instance.CanEditFitout);

        // Native keeps this in the compiler-generated iterator <get_AllSlotGuids>d__33 (it captures a copy of the component).
        [Restores(C, "get_AllSlotGuids")]
        public static IEnumerable<int> get_AllSlotGuids(ref FitoutC self) => AllSlotGuids(self); // approx: C# iterator instead of the native state machine type

        static IEnumerable<int> AllSlotGuids(FitoutC a_this) {
            yield return 0;
        }

        [Restores(C, "IsSlotManaged")]
        public static bool IsSlotManaged(ref FitoutC self, int a_guid) => IManaged<int>.TryGetManagedValue(self, a_guid, out int _);

        [Restores(C, "IsSlotLocked")]
        public static bool IsSlotLocked(ref FitoutC self, int a_guid) => false;

        // ======================= slot queries =======================
        [Restores(C, "get_HasFitout")]
        public static bool get_HasFitout(ref FitoutC self) {
            Dictionary<int, int> slots = FitoutC.__f_m_managedSlots(ref self);
            if (slots == null) return false;
            foreach (KeyValuePair<int, int> slot in slots) {
                if (self.GetFitout(slot.Key) != null) return true;
            }
            return false;
        }

        [Restores(C, "TryGetFitout")]
        public static bool TryGetFitout(ref FitoutC self, out int a_fitoutId) {
            a_fitoutId = -1;
            Dictionary<int, int> slots = FitoutC.__f_m_managedSlots(ref self);
            if (slots == null) return false;
            foreach (KeyValuePair<int, int> slot in slots) {
                if (!IManaged<int>.TryGetManagedValue(self, slot.Key, out int actorId)) continue;
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor _)) continue;
                a_fitoutId = actorId;
                return true;
            }
            return false;
        }

        [Restores(C, "GetFitout")]
        public static BuildingFitoutActorType GetFitout(ref FitoutC self, int a_guid) {
            if (!IManaged<int>.TryGetManagedValue(self, a_guid, out int actorId)) return null;
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor);
            return actor.ActorType as BuildingFitoutActorType;
        }

        [Restores(C, "TryGetEquippedItem")]
        public static bool TryGetEquippedItem(ref FitoutC self, int a_guid, out IManageItem a_item) {
            a_item = null;
            if (!IManaged<int>.TryGetManagedValue(self, a_guid, out int actorId)) return false;
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor);
            a_item = MakeItem(actor.ActorType as BuildingFitoutActorType);
            return true;
        }

        [Restores(C, "GetEquippedLabel")]
        public static LocalizedString GetEquippedLabel(ref FitoutC self, int a_guid) {
            BuildingFitoutActorType fitout = self.GetFitout(a_guid);
            return fitout != null ? fitout.m_displayName : LocalizedString.Empty;
        }

        [Restores(C, "GetEquippedSubLabel")]
        public static LocalizedString GetEquippedSubLabel(ref FitoutC self, int a_guid) => LocalizedString.Empty;

        [Restores(C, "GetEquippedIcon")]
        public static AssetReferenceSprite GetEquippedIcon(ref FitoutC self, int a_guid) {
            BuildingFitoutActorType fitout = self.GetFitout(a_guid);
            return fitout != null ? IconModule.GetIcon((ActorType)fitout) : null;
        }

        [Restores(C, "IsEquipped")]
        public static bool IsEquipped(ref FitoutC self, int a_guid, IManageItem a_item) {
            if (!(a_item is FitoutItem)) return false;
            BuildingFitoutActorType item = ((FitoutItem)a_item).Item;
            BuildingFitoutActorType fitout = self.GetFitout(a_guid);
            return item == fitout;
        }

        [Restores(C, "GetSlotHeaderLabel")]
        public static LocalizedString GetSlotHeaderLabel(ref FitoutC self, int a_guid) => new LocalizedString("UI/Manage/Fitout");

        // "None" + the current fitout first, then every discovered fitout of the module except the current one.
        [Restores(C, "PopulateDisplayItems")]
        public static void PopulateDisplayItems(ref FitoutC self, int a_guid, ref List<IManageItem> a_results) {
            if (self.Source.Fitouts == null) return;
            SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_Inventory_Props inventory);
            bool hasCurrent = false;
            if (self.GetActorTypeAtSlot(a_guid, out BuildingFitoutActorType current, out int _)) {
                a_results.Add(MakeItem(null));
                a_results.Add(MakeItem(current));
                hasCurrent = true;
            }
            BuildingFitoutActorType[] fitouts = self.Source.Fitouts;
            for (int i = 0; i < fitouts.Length; i++) {
                BuildingFitoutActorType fitout = fitouts[i];
                if (!inventory.IsDiscovered(fitout.GUID)) continue;
                if (hasCurrent && fitout != null && fitout.GUID == current.GUID) continue;
                a_results.Add(MakeItem(fitout));
            }
        }

        // ======================= equipping =======================
        // IManaged<int>.EquipItem: not valid for fitouts (they are equipped by type).
        [Restores(C, "EquipItem")]
        public static void EquipItem(ref FitoutC self, int a_guid, int a_agentId, int a_id) {
            Debug.LogException(new Exception("This function should never be called on fitout module!"));
        }

        [Restores(C, "EquipItem")]
        public static void EquipItem(ref FitoutC self, int a_guid, int a_agentId, BuildingFitoutActorType a_fitoutType) {
            if (a_fitoutType != null) {
                GameEvent_SOAction.Trigger("EQUIP_FITOUT", a_agentId, self.ActorId, a_fitoutType);
                self.EquipItem(a_guid, a_fitoutType);
            } else {
                self.ClearFitout(a_guid);
            }
        }

        [Restores(C, "GetActorAtSlot")]
        public static bool GetActorAtSlot(ref FitoutC self, int a_slotGUID, out int a_existingActorId) {
            a_existingActorId = 0;
            Dictionary<int, int> slots = FitoutC.__f_m_managedSlots(ref self);
            if (slots != null && slots.TryGetValue(a_slotGUID, out a_existingActorId)) return a_existingActorId > 0;
            return false;
        }

        [Restores(C, "GetActorTypeAtSlot")]
        public static bool GetActorTypeAtSlot(ref FitoutC self, int a_slotGUID, out BuildingFitoutActorType a_actorType, out int a_actorId) {
            if (!self.GetActorAtSlot(a_slotGUID, out a_actorId)) a_actorType = null;
            else a_actorType = SingletonManager<ActorManager>.Instance.GetActorType(a_actorId) as BuildingFitoutActorType;
            return a_actorType != null;
        }

        // Unassigns every occupied owner slot of the parent building, deletes the fitout actor, refreshes the terrain
        // placement of the root prop and forgets the slot.
        [Restores(C, "ClearFitout")]
        public static void ClearFitout(ref FitoutC self, int a_guid) {
            Dictionary<int, int> slots = FitoutC.__f_m_managedSlots(ref self);
            if (slots == null || !slots.TryGetValue(a_guid, out int fitoutActor) || fitoutActor <= 0) return; // inlined GetActorAtSlot

            if (OwnerModule.Component.Components.TryGetInParents(self.ActorId, out OwnerModule.Component ownerC, out int _)) {
                Dictionary<int, int> ownerSlots = OwnerModule.Component.__f_m_managedSlots(ref ownerC);
                if (ownerSlots != null) {
                    foreach (KeyValuePair<int, int> ownerSlot in ownerSlots) {
                        OwnerModule.OwnerSlot slot = ownerC.Source.GetSlot(ownerSlot.Key);
                        if (ownerSlot.Value <= 0) continue;
                        ownerC.ResetActorAtSlot(ownerSlot.Value, slot.Definition);
                    }
                }
            }

            int root = Actor.GetRootActor(fitoutActor);
            SingletonManager<ActorManager>.Instance.DeleteActor(fitoutActor);
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(root, out Actor rootActor)) {
                if (rootActor.ActorType is PropActorType prop) prop.RefreshTerrainPlacement(rootActor.Id, true);
            }
            FitoutC.__f_m_managedSlots(ref self).Remove(a_guid);
        }

        // Returns the id of the fitout actor in the slot (the existing one when it already has this type).
        [Restores(C, "EquipItem")]
        public static int EquipItem(ref FitoutC self, int a_guid, BuildingFitoutActorType a_fitout) {
            if (FitoutC.__f_m_managedSlots(ref self) == null) FitoutC.__f_m_managedSlots(ref self) = new Dictionary<int, int>();
            if (self.GetActorTypeAtSlot(a_guid, out BuildingFitoutActorType existingType, out int existingActor) && existingType == a_fitout)
                return existingActor;
            self.ClearFitout(a_guid);
            PositionModule.Component positionC = PositionModule.Component.Components.Get(self.ActorId);
            Actor actor = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(
                a_fitout, PositionModule.Component.__f_m_levelPosition(ref positionC), self.ActorId, null, "", -1, false, false, false, 0);
            FitoutC.__f_m_managedSlots(ref self)[a_guid] = actor.Id;
            return actor.Id;
        }

        // ======================= DisplayItem =======================
        [Restores(DI, ".ctor")]
        public static void DI_Ctor(ref FitoutItem self, BuildingFitoutActorType a_item) => self.Item = a_item;

        [Restores(DI, "get_DisplayName")]
        public static LocalizedString DI_get_DisplayName(ref FitoutItem self) =>
            self.Item != null ? self.Item.m_displayName : LocalizedString.Empty;

        [Restores(DI, "get_Icon")]
        public static AssetReferenceSprite DI_get_Icon(ref FitoutItem self) {
            if (self.Item != null) {
                IconModule icon = self.Item.GetModule<IconModule>();
                if (icon != null) return icon.m_iconSprite;
            }
            return null;
        }

        [Restores(DI, "get_Quantity")]
        public static int DI_get_Quantity(ref FitoutItem self) => 0;

        [Restores(DI, "get_IsEmpty")]
        public static bool DI_get_IsEmpty(ref FitoutItem self) => self.Item == null;

        [Restores(DI, "EquipItem")]
        public static void DI_EquipItem(ref FitoutItem self, int a_target, int a_slotId, int a_agentId) =>
            CMD_EquipManagedItem_Fitout.Run(a_target, a_slotId, a_agentId, self.Item);
    }
}
