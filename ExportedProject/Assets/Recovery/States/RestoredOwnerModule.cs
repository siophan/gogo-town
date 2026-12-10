using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Actions.Scheduling.Components;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Spawning;
using Core.Actors.Permissions;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Commands;
using Core.Common;
using Core.Couriers;
using Core.Data;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents.Collections;
using Core.Localization;
using Core.Managers;
using Core.Serialization;
using Core.Sim.Systems;
using Core.ToolActions;
using Core.Tools.Extensions;
using Core.Types;
using Core.UI.Menus.Manage;
using Core.Utils;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.States {
    // The rest of OwnerModule / OwnerModule.Component (the assignment side lives in RestoredOwnerPermissions.cs): the IManaged
    // face shown by the manage menu (labels, icons, display items), slot queries by permission, and the removal path
    // (RemoveActorFromSlot -> ResetActorAtSlot -> ReturnTool, OnDeleted). Translated from OwnerModule.txt,
    // OwnerModule_NestedType_Component.txt and ..._NestedType_DisplayItem.txt.
    // Component layout: ActorId +0, Source +8, m_managedSlots +16 (slot GUID -> actor), m_unlockedSlots +24.
    // OwnerSlot (32 bytes): GUID +0, Definition +8, Locked +16, OptionalDefaultSpawn +24.
    public static class RestoredOwnerModule {
        const string OWNER = "Core.Actors.Modules.OwnerModule";
        const string COMP = "Core.Actors.Modules.OwnerModule/Component";
        const string ITEM = "Core.Actors.Modules.OwnerModule/Component/DisplayItem";

        // ================================================================ OwnerModule

        [Restores(OWNER, "IsSlotLocked")]
        public static bool OwnerModule_IsSlotLocked(OwnerModule self, int a_actorId, int a_guid) {
            if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_SlotUnlocks unlocks)) {
                return unlocks.IsSlotLocked(a_actorId, a_guid, self);
            }
            return false;
        }

        // Spawn the default occupant of every slot that names one and assign it to the owner.
        [Restores(OWNER, "InitChildrenInternal")]
        public static void OwnerModule_InitChildrenInternal(OwnerModule self, Actor a_actor) {
            OwnerModule.OwnerSlot[] slots = self.AssignableSlots;
            for (int i = 0; i < slots.Length; i++) {
                OwnerModule.OwnerSlot slot = slots[i];
                if (!slot.OptionalDefaultSpawn) continue;
                PositionModule.Component positionC = PositionModule.Component.Components.Get(Actor.__f_m_id(a_actor));
                Actor spawned = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(slot.OptionalDefaultSpawn,
                    PositionModule.Component.__f_m_levelPosition(ref positionC), -1, null, "", -1, false, false, false, 0);
                int ownerId = Actor.__f_m_id(a_actor);
                if (OwnerModule.Component.CanAddPermission(ownerId, Actor.__f_m_id(spawned), slot.Definition.Value, false, false)) {
                    OwnerModule.Component.AddPermission(Actor.__f_m_id(a_actor), Actor.__f_m_id(spawned), slot.Definition.Value);
                }
            }
        }

        // Native keeps the two delegates in <ValidateModule>b__14_0 / b__14_1.
        [Restores(OWNER, "ValidateModule")]
        public static bool OwnerModule_ValidateModule(OwnerModule self, out string a_reason) {
            ValidationHelper.ValidateGUIDS(self.AssignableSlots.Length,
                a_index => self.AssignableSlots[a_index].GUID,
                (a_index, a_guid) => self.AssignableSlots[a_index].GUID = a_guid);
            a_reason = null;
            return self.__base_ValidateModule(ref a_reason);
        }

        [Restores(OWNER, "HasPermission")]
        public static bool OwnerModule_HasPermission(OwnerModule self, PermissionsCategory a_category) {
            OwnerModule.OwnerSlot[] slots = self.AssignableSlots;
            for (int i = 0; i < slots.Length; i++) {
                if (slots[i].Definition.Value.Category == a_category) return true;
            }
            return false;
        }

        // ================================================================ Component: serialisation and small members

        [Restores(COMP, "SerializeChild")]
        public static void Component_SerializeChild(ref OwnerModule.Component self, Serializer a_serializer) {
            a_serializer.AddDictionary(14, ref OwnerModule.Component.__f_m_managedSlots(ref self),
                Serializer.__f_m_isReading(a_serializer) ? new Dictionary<int, int>() : null, SerializeManagedSlot);
            a_serializer.AddHashSet(77, ref OwnerModule.Component.__f_m_unlockedSlots(ref self),
                Serializer.__f_m_isReading(a_serializer) ? new HashSet<int>() : null);
        }

        // <>c.<SerializeChild>b__14_0 (native caches the delegate in <>c.<>9__14_0).
        static readonly Serializer.ActionRefT<int, int> SerializeManagedSlot =
            (ref int a_key, ref int a_value, Serializer a_serializer1) => {
                a_serializer1.AddInt(14, ref a_key, 0);
                a_serializer1.AddInt(14, ref a_value, 0);
            };

        // Empty natively (single ret).
        [Restores(COMP, "SetDefaultValues")]
        public static void Component_SetDefaultValues(ref OwnerModule.Component self) { }

        [Restores(COMP, "get_CanChangeAfterSet")]
        public static bool Component_get_CanChangeAfterSet(ref OwnerModule.Component self) {
            ref OverrideValue<bool> value = ref OwnerModule.__f_m_overrideCanChangeAfterSet(self.Source);
            if (!value.Override) return true;
            return OverrideValue<bool>.__f_m_value(ref value);
        }

        // ================================================================ Component: IManaged (manage menu)

        // An "empty" entry and the current occupant first (only when the slot holds a live actor), then every agent
        // that could take the slot. Work slots only offer agents that already have a home.
        [Restores(COMP, "PopulateDisplayItems")]
        public static void Component_PopulateDisplayItems(ref OwnerModule.Component self, int a_guid, ref List<IManageItem> a_results) {
            self.TryGetPermissionForGUID(a_guid, out PermissionsDef def);
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                PermissionsModule.Component.Components.GetActors(actors);
                GlobalVars_Permissions permissionVars = GlobalVars.Get<GlobalVars_Permissions>();

                int existing = 0;
                Dictionary<int, int> managed = OwnerModule.Component.__f_m_managedSlots(ref self);
                if (managed != null && managed.TryGetValue(a_guid, out existing)
                        && SingletonManager<ActorManager>.Instance.TryGetActor(existing, out Actor existingActor)) {
                    a_results.Add(new OwnerModule.Component.DisplayItem(null));
                    a_results.Add(new OwnerModule.Component.DisplayItem(existingActor));
                }

                // Inlined DebugOptions.IgnoreNPCHouse.
                bool ignoreHouse = PlayerPrefSerializedValue<bool, int>.__f_m_value(DebugOptions.__f_m_ignoreNPCHouse());
                foreach (int actorId in actors) {
                    if (!SingletonManager<ActorManager>.Instance.TryGetActor(actorId, out Actor actor)) continue;
                    AgentActorType agentType = Actor.__f_m_actorType(actor) as AgentActorType;
                    if ((object)agentType == null) continue;
                    if (SpawnedActorComponent.Components.TryGet(Actor.__f_m_id(actor), out SpawnedActorComponent _)) continue;
                    if (agentType.m_tags.Contains(EActorTag.Tourist)) continue;
                    if (!ignoreHouse && def.Category == permissionVars.WorkCategory) {
                        PermissionsModule.Component permissionsC = PermissionsModule.Component.Components.Get(actorId);
                        if (!permissionsC.HasPermission(permissionVars.HomeCategory)) continue;
                    }
                    if (!OwnerModule.Component.CanAddPermission(OwnerModule.Component.__bf_ActorId(ref self), Actor.__f_m_id(actor), def, true, false)) continue;
                    a_results.Add(new OwnerModule.Component.DisplayItem(actor));
                }
            }
        }

        [Restores(COMP, "TryGetEquippedItem")]
        public static bool Component_TryGetEquippedItem(ref OwnerModule.Component self, int a_guid, out IManageItem a_item) {
            a_item = null;
            if (!IManaged<int>.TryGetManagedValue(self, a_guid, out int actorId)) return false;
            if (!SingletonManager<ActorManager>.Instance.TryGetActor(actorId, out Actor actor)) return false;
            a_item = new OwnerModule.Component.DisplayItem(actor);
            return true;
        }

        // a_id that is no live actor (the "empty" entry passes -1) clears the slot.
        [Restores(COMP, "EquipItem")]
        public static void Component_EquipItem(ref OwnerModule.Component self, int a_guid, int a_agentId, int a_id) {
            if (!SingletonManager<ActorManager>.Instance.TryGetActor(a_id, out Actor actor)) {
                self.ClearActorAtSlot(a_guid);
                return;
            }
            GameEvent_SOAction.Trigger("EQUIP_WORKER", a_agentId, OwnerModule.Component.__bf_ActorId(ref self), Actor.__f_m_actorType(actor));
            self.AssignActorToSlot(a_id, a_guid, true, false, false);
        }

        [Restores(COMP, "IsEquipped")]
        public static bool Component_IsEquipped(ref OwnerModule.Component self, int a_guid, IManageItem a_item) {
            if (!(a_item is OwnerModule.Component.DisplayItem)) {
                throw new Exception(string.Format("Expected {0}, got {1}", typeof(OwnerModule.Component.DisplayItem), a_item.GetType()));
            }
            OwnerModule.Component.DisplayItem item = (OwnerModule.Component.DisplayItem)a_item;
            if (item.Target == null) return false;
            if (!IManaged<int>.TryGetManagedValue(self, a_guid, out int actorId)) return false;
            return Actor.__f_m_id(item.Target) == actorId;
        }

        // Native keeps this in the compiler-generated iterator <get_AllSlotGuids>d__31 (it captures a copy of the component).
        [Restores(COMP, "get_AllSlotGuids")]
        public static IEnumerable<int> Component_get_AllSlotGuids(ref OwnerModule.Component self) => AllSlotGuids(self); // approx: C# iterator instead of the native state machine type

        static IEnumerable<int> AllSlotGuids(OwnerModule.Component a_this) {
            OwnerModule.OwnerSlot[] slots = a_this.Source.AssignableSlots;
            for (int i = 0; i < slots.Length; i++) yield return slots[i].GUID;
        }

        [Restores(COMP, "IsSlotManaged")]
        public static bool Component_IsSlotManaged(ref OwnerModule.Component self, int a_guid) =>
            IManaged<int>.TryGetManagedValue(self, a_guid, out int _);

        // Inlined OwnerModule.IsSlotLocked(ActorId, a_guid).
        [Restores(COMP, "IsSlotLocked")]
        public static bool Component_IsSlotLocked(ref OwnerModule.Component self, int a_guid) {
            return self.Source.IsSlotLocked(OwnerModule.Component.__bf_ActorId(ref self), a_guid);
        }

        [Restores(COMP, "GetEquippedIcon")]
        public static AssetReferenceSprite Component_GetEquippedIcon(ref OwnerModule.Component self, int a_guid) {
            if (!IManaged<int>.TryGetManagedValue(self, a_guid, out int actorId)) return null;
            return IconModule.GetIconOrElse(actorId, null);
        }

        [Restores(COMP, "GetEquippedLabel")]
        public static LocalizedString Component_GetEquippedLabel(ref OwnerModule.Component self, int a_guid) {
            if (IManaged<int>.TryGetManagedValue(self, a_guid, out int actorId)
                    && ActorComponent.Components.TryGet(actorId, out ActorComponent actorC)) {
                return actorC.DisplayName;
            }
            return LocalizedString.Empty;
        }

        [Restores(COMP, "GetEquippedSubLabel")]
        public static LocalizedString Component_GetEquippedSubLabel(ref OwnerModule.Component self, int a_guid) {
            LocalizedString label = new LocalizedString("UI/Manage/WorkerWithCost");
            int hiredTime = self.GetHiredTime(a_guid, out int _);
            if (hiredTime < 0) return LocalizedString.Empty;
            label.AddParameter("0", hiredTime.ToString());
            return label;
        }

        // -1: empty slot or a slot without a paid schedule; otherwise the time left on the occupant's paid schedule.
        [Restores(COMP, "GetHiredTime")]
        public static int Component_GetHiredTime(ref OwnerModule.Component self, int a_guid, out int a_result) {
            if (!IManaged<int>.TryGetManagedValue(self, a_guid, out a_result)) return -1;
            OwnerModule.OwnerSlot slot = self.Source.GetSlot(a_guid);
            ActorSchedule.Component scheduleC = ActorSchedule.Component.Components.Get(a_result);
            OwnerSlotDef definition = slot.Definition;
            if (!definition.HasPaidSchedule) return -1;
            if (!definition.PaidInjectedSchedule) return 0;
            if (scheduleC.TimedSchedules == null) return 0;
            if (scheduleC.TimedSchedules.TryGetValue(definition.PaidInjectedSchedule, out int time)) return time;
            return 0;
        }

        [Restores(COMP, "GetCostPerDay")]
        public static int Component_GetCostPerDay(ref OwnerModule.Component self, int a_guid) {
            OwnerSlotDef definition = self.Source.GetSlot(a_guid).Definition;
            if (!definition.HasPaidSchedule) return -1;
            return definition.CostPerDay;
        }

        [Restores(COMP, "GetSlotHeaderLabel")]
        public static LocalizedString Component_GetSlotHeaderLabel(ref OwnerModule.Component self, int a_guid) {
            if (!self.TryGetPermissionForGUID(a_guid, out PermissionsDef def)) return LocalizedString.Empty;
            return def.DisplayTitle;
        }

        // ================================================================ Component: slot queries by permission

        [Restores(COMP, "HasFilledSlotWithPermission")]
        public static bool Component_HasFilledSlotWithPermission(ref OwnerModule.Component self, PermissionsDef a_permissionsDef) {
            OwnerModule.OwnerSlot[] slots = self.Source.AssignableSlots;
            for (int i = 0; i < slots.Length; i++) {
                OwnerModule.OwnerSlot slot = slots[i];
                if (slot.Definition.Value != a_permissionsDef) continue;
                if (!self.IsSlotManaged(slot.GUID)) continue;
                if (OwnerModule.Component.__f_m_managedSlots(ref self)[slot.GUID] > 0) return true;
            }
            return false;
        }

        [Restores(COMP, "HasEmptySlotWithPermission")]
        public static bool Component_HasEmptySlotWithPermission(ref OwnerModule.Component self, PermissionsDef a_permissionsDef) {
            if (!SingletonManager<ActorManager>.Instance.TryGetActor(OwnerModule.Component.__bf_ActorId(ref self), out Actor _)) return false;
            OwnerModule.OwnerSlot[] slots = self.Source.AssignableSlots;
            for (int i = 0; i < slots.Length; i++) {
                OwnerModule.OwnerSlot slot = slots[i];
                if (self.IsSlotLocked(slot.GUID)) continue;
                if (slot.Definition.Value != a_permissionsDef) continue;
                if (!self.IsSlotManaged(slot.GUID)) return true;
                if (OwnerModule.Component.__f_m_managedSlots(ref self)[slot.GUID] <= 0) return true;
            }
            return false;
        }

        [Restores(COMP, "HasSlotWithPermission")]
        public static bool Component_HasSlotWithPermission(ref OwnerModule.Component self, PermissionsDef a_permissionsDef) {
            OwnerModule.OwnerSlot[] slots = self.Source.AssignableSlots;
            for (int i = 0; i < slots.Length; i++) {
                if (slots[i].Definition.Value == a_permissionsDef) return true;
            }
            return false;
        }

        [Restores(COMP, "HasPermission")]
        public static bool Component_HasPermission(ref OwnerModule.Component self, PermissionsCategory a_workPermission) {
            OwnerModule.OwnerSlot[] slots = self.Source.AssignableSlots;
            for (int i = 0; i < slots.Length; i++) {
                OwnerModule.OwnerSlot slot = slots[i];
                if (!self.IsSlotManaged(slot.GUID)) continue;
                if (slot.Definition.Value.Category == a_workPermission) return true;
            }
            return false;
        }

        [Restores(COMP, "GetPermissionCount")]
        public static int Component_GetPermissionCount(ref OwnerModule.Component self, PermissionsCategory a_category) {
            int count = 0;
            OwnerModule.OwnerSlot[] slots = self.Source.AssignableSlots;
            for (int i = 0; i < slots.Length; i++) {
                OwnerModule.OwnerSlot slot = slots[i];
                if (!IManaged<int>.TryGetManagedValue(self, slot.GUID, out int _)) continue;
                if (slot.Definition.Value.Category == a_category) count++;
            }
            return count;
        }

        [Restores(COMP, "HasHiredTime")]
        public static bool Component_HasHiredTime(ref OwnerModule.Component self, PermissionsCategory a_workPermission) {
            OwnerModule.OwnerSlot[] slots = self.Source.AssignableSlots;
            for (int i = 0; i < slots.Length; i++) {
                OwnerModule.OwnerSlot slot = slots[i];
                if (!self.IsSlotManaged(slot.GUID)) continue;
                if (slot.Definition.Value.Category != a_workPermission) continue;
                return self.GetHiredTime(slot.GUID, out int _) > 0;
            }
            return false;
        }

        // ================================================================ Component: removal

        // The owner is going away: default spawns die with it (when the module says so), everyone else is unassigned
        // and drops what they carry.
        [Restores(COMP, "OnDeleted")]
        public static void Component_OnDeleted(ref OwnerModule.Component self) {
            using (ThreadSafeDictionaryPool<int, int>.Get(out Dictionary<int, int> slots)) {
                OwnerModule.Component.__f_m_managedSlots(ref self).Clone(slots);
                foreach (KeyValuePair<int, int> pair in slots) {
                    int guid = pair.Key;
                    int actorId = pair.Value;
                    OwnerModule.OwnerSlot slot = self.Source.GetSlot(guid);
                    if (self.Source.DestroyDefaultSpawnsOnDestroy && slot.OptionalDefaultSpawn && self.IsSlotManaged(guid)) {
                        SingletonManager<ActorManager>.Instance.DestroyActor(actorId, false);
                        continue;
                    }
                    self.RemoveActorFromSlot(actorId);
                    if (StorageModule.Component.Components.Has(actorId)) StorageModule.Component.DropAll(actorId, true);
                }
            }
        }

        // Put the held tool back on the nearest free dock, or drop it.
        [Restores(COMP, "ReturnTool")]
        public static void Component_ReturnTool(ref OwnerModule.Component self, int a_actorId) {
            if (!ToolInteractorModule.Component.Components.TryGet(a_actorId, out ToolInteractorModule.Component interactorC)) return;
            if (interactorC.ToolActorId <= 0) return;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> stations)) {
                foreach (int stationId in ToolStationModule.Component.Components.Actors.Keys) stations.Add(stationId);
                using (ThreadSafeListPool<int>.Get(out List<int> docks)) {
                    if (ToolUtils.TryFindDockForTool(a_actorId, interactorC.ToolActorId, stations, ref docks)) {
                        foreach (int dockId in docks) {
                            interactorC.DockTool(dockId);
                            return;
                        }
                    }
                    interactorC.DropTool();
                }
            }
        }

        // What an actor stops doing when it loses a slot of this definition.
        [Restores(COMP, "ResetActorAtSlot")]
        public static void Component_ResetActorAtSlot(ref OwnerModule.Component self, int a_actorId, OwnerSlotDef a_slotDef) {
            if (!a_slotDef) return;
            if (a_slotDef.OnClearSlotTerminateLogic) LogicSystem.TerminateAll(a_actorId, true, true);
            if (a_slotDef.OnClearSlotReturnTool) self.ReturnTool(a_actorId);
            if (a_slotDef.OnClearSlotTerminatePathing) {
                if (PathingComponent.Components.TryGet(a_actorId, out PathingComponent pathingC)) {
                    pathingC.PathFinding = true;
                    PathingComponent.Components.Commit(pathingC, true);
                }
                if (RoutingSystem.Component.Components.TryGet(a_actorId, out RoutingSystem.Component routeC)) {
                    RoutingSystem.Component.Terminate(ref routeC);
                    routeC.Commit(true);
                }
            }
            if (!a_slotDef.OnClearSlotTerminateCourier) return;
            if (!CourierComponent.Components.TryGet(a_actorId, out CourierComponent courierC)) return;
            int client = courierC.ActiveOrderClient;
            if (client > 0) CourierClientModule.Component.CloseOrder(client, a_actorId);
            if (VehicleDriverModule.Component.Components.TryGet(a_actorId, out VehicleDriverModule.Component driverC)
                    && driverC.ReservedVehicleId > 0) {
                if (PathingComponent.Components.TryGet(driverC.VehicleActorId, out PathingComponent vehiclePathingC)) {
                    vehiclePathingC.PathFinding = true;
                    PathingComponent.Components.Commit(vehiclePathingC, true);
                }
                if (RoutingSystem.Component.Components.TryGet(driverC.VehicleActorId, out RoutingSystem.Component vehicleRouteC)) {
                    RoutingSystem.Component.Terminate(ref vehicleRouteC);
                    vehicleRouteC.Commit(true);
                }
            }
            ScheduleModule.Component.Components.TryGet(a_actorId, out ScheduleModule.Component scheduleC);
            if (scheduleC.Disabled) {
                scheduleC.Disabled = false;
                scheduleC.Commit(true);
            }
            VehicleSystem.ReturnReservedVehicle(a_actorId);
        }

        // Undo AssignActorToSlot: free the slot, take the permission, the injected schedules and the applied components
        // away from the actor.
        [Restores(COMP, "RemoveActorFromSlot")]
        public static void Component_RemoveActorFromSlot(ref OwnerModule.Component self, int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.HasActor(a_actorId, true)) return;
            int guid = 0;
            bool found = false;
            foreach (KeyValuePair<int, int> pair in OwnerModule.Component.__f_m_managedSlots(ref self)) {
                if (pair.Value != a_actorId) continue;
                guid = pair.Key;
                found = true;
                break;
            }
            if (!found) return;
            if (guid == 0) return;
            if (!self.TryGetPermissionForGUID(guid, out PermissionsDef def)) return;
            if (!PermissionsModule.Component.Components.TryGet(a_actorId, out PermissionsModule.Component permissionsC)) return;
            int ownerId = OwnerModule.Component.__bf_ActorId(ref self);
            OwnerModule.OwnerSlot slot = self.Source.GetSlot(guid);
            OwnerScheduleModule.ProcessSchedulesFromChildren(false, ownerId, -1);
            Dictionary<int, int> managed = OwnerModule.Component.__f_m_managedSlots(ref self);
            if (managed != null) managed.Remove(guid);
            if (permissionsC.AssignedPermissions != null) {
                permissionsC.AssignedPermissions.TryRemove(def, ownerId);
                PermissionsModule.Component.Components.Commit(permissionsC, true);
            }

            ActorSchedule paid = self.Source.GetPaidSchedule(guid); // inlined natively
            if (paid) ActorSchedule.Component.RemoveSchedule(a_actorId, paid);
            ActorSchedule injected = self.Source.GetInjectedSchedule(guid);
            if (injected) ActorSchedule.Component.RemoveSchedule(a_actorId, injected);

            self.ResetActorAtSlot(a_actorId, slot.Definition);
            StorageModule.Component.DropAll(a_actorId, true);
            if (self.Source.ScheduleManager && self.Source.ScheduleManager is IScheduleManager) {
                IndustryWorkComponent.Components.Remove(a_actorId, false);
            }

            if (def.AppliedComponents == null || def.AppliedComponents.Length == 0) return;
            TypeRef[] applied = def.AppliedComponents;
            for (int i = 0; i < applied.Length; i++) {
                Type type = TypeRef.__f_m_type(applied[i]);
                try {
                    if (ComponentCache.TryGet(type, out IActorComponent component)) component.Remove(a_actorId);
                } catch (Exception exception) {
                    Log.Error(string.Format("Unable to remove component '{0}' to actor:\n{1}", type, exception), null);
                }
            }
        }

        // ================================================================ Component.DisplayItem

        [Restores(ITEM, ".ctor")]
        public static void DisplayItem_Ctor(ref OwnerModule.Component.DisplayItem self, Actor a_actor) => self.Target = a_actor;

        [Restores(ITEM, "get_DisplayName")]
        public static LocalizedString DisplayItem_get_DisplayName(ref OwnerModule.Component.DisplayItem self) {
            if (self.Target == null) return LocalizedString.Empty;
            return ActorUtils.GetActorName(Actor.__f_m_id(self.Target), false);
        }

        [Restores(ITEM, "get_IsEmpty")]
        public static bool DisplayItem_get_IsEmpty(ref OwnerModule.Component.DisplayItem self) => self.Target == null;

        // NPCs show their definition's portrait, anything else its icon module sprite.
        [Restores(ITEM, "get_Icon")]
        public static AssetReferenceSprite DisplayItem_get_Icon(ref OwnerModule.Component.DisplayItem self) {
            if (self.Target == null) return null;
            if (NPCDefinitionModule.Component.Components.TryGet(Actor.__f_m_id(self.Target), out NPCDefinitionModule.Component npcC)) {
                return npcC.m_npcDef.Icon;
            }
            IconModule iconModule = Actor.__f_m_actorType(self.Target).GetModule<IconModule>();
            if (iconModule == null) return null;
            return iconModule.m_iconSprite;
        }

        [Restores(ITEM, "EquipItem")]
        public static void DisplayItem_EquipItem(ref OwnerModule.Component.DisplayItem self, int a_target, int a_slotId, int a_agentId) {
            CMD_EquipManagedItem_Owner.Run(a_target, a_slotId, a_agentId, self.Target == null ? -1 : Actor.__f_m_id(self.Target));
        }
    }
}
