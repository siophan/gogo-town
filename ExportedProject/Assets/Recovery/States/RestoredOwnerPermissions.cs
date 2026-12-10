using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Permissions;
using Core.Actors.Schedules;
using Core.Data;
using Core.Debugging;
using Core.GameEvents.Collections;
using Core.GameLogic;
using Core.Managers.Common;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Core.Types;

namespace GGT.Recovery.States {
    // OwnerModule.Component: the assignment side of permissions. An owner (a home, a job site) has AssignableSlots
    // (OwnerModule.OwnerSlot: GUID + OwnerSlotDef, whose Value is the PermissionsDef the slot grants); m_managedSlots maps
    // slot GUID -> assigned actor. Assigning an actor writes the slot, records the owner in the actor's
    // PermissionsModule.Component.AssignedPermissions[def], injects the slot's schedule and adds the def's components.
    // PermissionsDef.AssignLevelPermissions (RestoredActionKnowledge.cs) ends here for every townie's home and work place.
    //
    // Not restored (called as they are): RemoveActorFromSlot (only reached when a slot already holds another actor),
    // OwnerScheduleModule.ProcessSchedulesFromChildren, GameEvent_ActorAction.Trigger, GlobalVars_Logic.TriggerTeleport.
    public static class RestoredOwnerPermissions {
        const string OWNER = "Core.Actors.Modules.OwnerModule";
        const string COMP = "Core.Actors.Modules.OwnerModule/Component";

        // ================================================================ OwnerModule

        [Restores(OWNER, "GetSlot")]
        public static OwnerModule.OwnerSlot OwnerModule_GetSlot(OwnerModule self, int a_guid) {
            OwnerModule.OwnerSlot[] slots = self.AssignableSlots;
            for (int i = 0; i < slots.Length; i++) {
                OwnerModule.OwnerSlot slot = slots[i];
                if (slot.GUID == a_guid) return slot;
            }
            throw new Exception(string.Format("Unable to find slot {0}", a_guid));
        }

        [Restores(OWNER, "GetInjectedSchedule")]
        public static ActorSchedule OwnerModule_GetInjectedSchedule(OwnerModule self, int a_guid) {
            OwnerModule.OwnerSlot[] slots = self.AssignableSlots;
            for (int i = 0; i < slots.Length; i++) {
                if (slots[i].GUID == a_guid) return slots[i].Definition.InjectedSchedule;
            }
            return null;
        }

        [Restores(OWNER, "GetPaidSchedule")]
        public static ActorSchedule OwnerModule_GetPaidSchedule(OwnerModule self, int a_guid) {
            OwnerModule.OwnerSlot[] slots = self.AssignableSlots;
            for (int i = 0; i < slots.Length; i++) {
                OwnerSlotDef definition = slots[i].Definition;
                if (definition.HasPaidSchedule && slots[i].GUID == a_guid) return definition.PaidInjectedSchedule;
            }
            return null;
        }

        // ================================================================ OwnerModule.Component: slot queries

        [Restores(COMP, "get_ManagedSlots")]
        public static Dictionary<int, int> Component_get_ManagedSlots(ref OwnerModule.Component self) => OwnerModule.Component.__f_m_managedSlots(ref self);

        [Restores(COMP, "set_ManagedSlots")]
        public static void Component_set_ManagedSlots(ref OwnerModule.Component self, Dictionary<int, int> value) => OwnerModule.Component.__f_m_managedSlots(ref self) = value;

        [Restores(COMP, "get_NumManagedSlots")]
        public static int Component_get_NumManagedSlots(ref OwnerModule.Component self) => 1;

        // First slot granting a_def that nobody is assigned to.
        [Restores(COMP, "TryGetFreeSlot")]
        public static bool Component_TryGetFreeSlot(ref OwnerModule.Component self, PermissionsDef a_def, out int a_guid) {
            OwnerModule.OwnerSlot[] slots = self.Source.AssignableSlots;
            for (int i = 0; i < slots.Length; i++) {
                int guid = slots[i].GUID;
                if (slots[i].Definition.Value != a_def) continue;
                Dictionary<int, int> managed = OwnerModule.Component.__f_m_managedSlots(ref self);
                if (managed == null || !managed.ContainsKey(guid)) {
                    a_guid = guid;
                    return true;
                }
            }
            a_guid = 0;
            return false;
        }

        [Restores(COMP, "TryGetSlotForActor")]
        public static bool Component_TryGetSlotForActor(ref OwnerModule.Component self, int a_actorId, out int a_slotGUID) {
            Dictionary<int, int> managed = OwnerModule.Component.__f_m_managedSlots(ref self);
            if (managed != null) {
                foreach (KeyValuePair<int, int> pair in managed) {
                    if (pair.Value != a_actorId) continue;
                    a_slotGUID = pair.Key;
                    return true;
                }
            }
            a_slotGUID = 0;
            return false;
        }

        [Restores(COMP, "TryGetPermissionForGUID")]
        public static bool Component_TryGetPermissionForGUID(ref OwnerModule.Component self, int a_guid, out PermissionsDef a_permissionsDef) {
            OwnerModule.OwnerSlot[] slots = self.Source.AssignableSlots;
            for (int i = 0; i < slots.Length; i++) {
                if (slots[i].GUID != a_guid) continue;
                a_permissionsDef = slots[i].Definition.Value;
                return true;
            }
            a_permissionsDef = null;
            return false;
        }

        [Restores(COMP, "GetActorAtSlot")]
        public static bool Component_GetActorAtSlot(ref OwnerModule.Component self, int a_slotGUID, out int a_existingActorId) {
            a_existingActorId = 0;
            Dictionary<int, int> managed = OwnerModule.Component.__f_m_managedSlots(ref self);
            if (managed == null) return false;
            return managed.TryGetValue(a_slotGUID, out a_existingActorId);
        }

        [Restores(COMP, "ClearActorAtSlot")]
        public static void Component_ClearActorAtSlot(ref OwnerModule.Component self, int a_slotGUID) {
            if (OwnerModule.Component.__f_m_managedSlots(ref self).TryGetValue(a_slotGUID, out int actor) && actor > 0) {
                self.RemoveActorFromSlot(actor);
            }
        }

        // ================================================================ OwnerModule.Component: assignment

        [Restores(COMP, "CanAddPermission")]
        public static bool Component_CanAddPermission(int a_owner, int a_actor, PermissionsDef a_def, bool a_ignoreFreeSlotCheck, bool a_bypassAllowedCheck) {
            if (!OwnerModule.Component.Components.TryGet(a_owner, out OwnerModule.Component ownerC)) return false;
            if (!PermissionsModule.Component.Components.TryGet(a_actor, out PermissionsModule.Component permissionsC)) return false;
            if (!a_ignoreFreeSlotCheck && !ownerC.TryGetFreeSlot(a_def, out int _)) return false;
            if (!a_bypassAllowedCheck && !permissionsC.Source.AllowedPermissionCategories.Contains(a_def.Category)) return false;

            PermissionsCategory category = a_def.Category;
            if (category && a_def.Category.MaxAssignedPerActor > 0) {
                if (permissionsC.GetPermissionsWithCategory(category) >= a_def.Category.MaxAssignedPerActor) return false;
            }
            if (permissionsC.AssignedPermissions != null && permissionsC.AssignedPermissions.TryGetValue(a_def, out HashSet<int> owners)) {
                if (owners.Count >= a_def.MaxAssignedPerActor) return false;
            }
            // An actor holds at most one slot of an owner.
            Dictionary<int, int> managed = OwnerModule.Component.__f_m_managedSlots(ref ownerC);
            if (managed == null) return true;
            foreach (KeyValuePair<int, int> pair in managed) {
                if (pair.Value == a_actor) return false;
            }
            return true;
        }

        // Assign a_actor to the first free slot of a_owner whose permission is of a_category.
        [Restores(COMP, "AddPermission")]
        public static bool Component_AddPermission(int a_owner, int a_actor, PermissionsCategory a_category, out OwnerModule.OwnerSlot a_slot) {
            if (OwnerModule.Component.Components.TryGet(a_owner, out OwnerModule.Component ownerC)) {
                OwnerModule.OwnerSlot[] slots = ownerC.Source.AssignableSlots;
                for (int i = 0; i < slots.Length; i++) {
                    OwnerModule.OwnerSlot slot = slots[i];
                    if (slot.Definition.Value.Category != a_category) continue;
                    if (!ownerC.TryGetFreeSlot(slot.Definition.Value, out int _)) continue;
                    OwnerModule.Component.AddPermission(a_owner, a_actor, slot.Definition.Value);
                    a_slot = slot;
                    return true;
                }
            }
            a_slot = default(OwnerModule.OwnerSlot);
            return false;
        }

        [Restores(COMP, "AddPermission")]
        public static void Component_AddPermission(int a_owner, int a_actor, PermissionsDef a_def) {
            if (!OwnerModule.Component.Components.TryGet(a_owner, out OwnerModule.Component ownerC)) return;
            // Native also creates AssignedPermissions on a local copy of the actor's permissions component here and never
            // commits it; AssignActorToSlot creates and commits it again, so only the Get (which throws for an actor
            // without the component) is kept.
            PermissionsModule.Component.Components.Get(a_actor);
            if (OwnerModule.Component.__f_m_managedSlots(ref ownerC) == null) {
                OwnerModule.Component.__f_m_managedSlots(ref ownerC) = new Dictionary<int, int>();
            }
            if (!ownerC.TryGetFreeSlot(a_def, out int guid)) return;
            ownerC.AssignActorToSlot(a_actor, guid, true, false, false);
            OwnerModule.Component.Components.Commit(ownerC, true);
        }

        [Restores(COMP, "AssignActorToSlot")]
        public static void Component_AssignActorToSlot(ref OwnerModule.Component self, int a_actorId, int a_slotGUID, bool a_removeExisting, bool a_bypassAllowedCheck, bool a_bypassTeleport) {
            int ownerId = OwnerModule.Component.__bf_ActorId(ref self);
            self.TryGetPermissionForGUID(a_slotGUID, out PermissionsDef def);
            OwnerModule.Component.__f_m_managedSlots(ref self).TryGetValue(a_slotGUID, out int existing);
            if (a_actorId == existing) return;
            bool replace = a_removeExisting && existing > 0;
            if (!OwnerModule.Component.CanAddPermission(ownerId, a_actorId, def, replace, a_bypassAllowedCheck)) return;
            if (replace) self.RemoveActorFromSlot(existing);

            PermissionsModule.Component permissionsC = PermissionsModule.Component.Components.Get(a_actorId);
            if (OwnerModule.Component.__f_m_managedSlots(ref self) == null) {
                OwnerModule.Component.__f_m_managedSlots(ref self) = new Dictionary<int, int>();
            }
            if (permissionsC.AssignedPermissions == null) {
                permissionsC.AssignedPermissions = new Dictionary<PermissionsDef, HashSet<int>>();
            }
            OwnerModule.Component.__f_m_managedSlots(ref self)[a_slotGUID] = a_actorId;
            permissionsC.AssignedPermissions.CreateAndAdd(def, ownerId);
            PermissionsModule.Component.Components.Commit(permissionsC, true);

            ActorSchedule injected = self.Source.GetInjectedSchedule(a_slotGUID);
            if (injected) ActorSchedule.Component.InjectSchedule(a_actorId, injected, false);
            OwnerScheduleModule.ProcessSchedulesFromChildren(true, ownerId, -1);

            if (def.AppliedComponents != null && def.AppliedComponents.Length != 0) {
                TypeRef[] applied = def.AppliedComponents;
                for (int i = 0; i < applied.Length; i++) {
                    Type type = TypeRef.__f_m_type(applied[i]);
                    try {
                        if (ComponentCache.TryGet(type, out IActorComponent component)) component.Add(a_actorId, false);
                    } catch (Exception exception) {
                        Log.Error(string.Format("Unable to add component '{0}' to actor:\n{1}", type, exception), null);
                    }
                }
            }

            GameEvent_ActorAction.Trigger("ACTOR_ASSIGNED", 1, a_actorId, ownerId, 0);

            if (a_bypassTeleport) return;
            if ((int)RuntimeManager.__bf_RuntimeState(RuntimeManager.Instance) != 2) return;
            if (!def.TeleportOnAssign) return;
            if (!ActorStateModule.Component.Is(a_actorId, ActorStateModule.EState.Idle, true)) return;
            LogicSystem.TerminateAll(a_actorId, true, true);
            GlobalVars.Get<GlobalVars_Logic>().TriggerTeleport(a_actorId, ownerId);
        }

        // ================================================================ leaf outside the type

        [Restores("Core.Tools.Extensions.DictionaryExtensions", "CreateAndAdd")]
        public static void Dictionary_CreateAndAdd<TKey, TValue>(Dictionary<TKey, HashSet<TValue>> a_dictionary, TKey a_key, TValue a_value) {
            if (a_dictionary.TryGetValue(a_key, out HashSet<TValue> set)) {
                set.Add(a_value);
                return;
            }
            set = new HashSet<TValue>();
            set.Add(a_value);
            a_dictionary[a_key] = set;
        }
    }
}
