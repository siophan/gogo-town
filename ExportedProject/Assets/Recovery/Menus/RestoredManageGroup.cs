using System;
using Core.Actors;
using Core.Managers;
using Core.Managers.Common;
using System.Reflection;
using Core.RuntimeData;
using Core.Types;
using UnityEngine;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.Menus {
    // Core.Actors.ManageGroup (ISIL dump Core/Actors/ManageGroup.txt). Field layout: 0x10 ActorId, 0x14 SlotId,
    // 0x18 ManagedType, 0x20 OnChanged, 0x28 IsLocked, 0x29 NoModify, 0x2a IsManaged.
    // IManaged interface slots: 1 CanChangeAfterSet, 3 IsSlotManaged, 4 IsSlotLocked.
    public static class RestoredManageGroup {
        const string MG = "Core.Actors.ManageGroup";
        const BindingFlags BF = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly FieldInfo F_ActorId = typeof(ManageGroup).GetField("ActorId", BF);
        static readonly FieldInfo F_SlotId = typeof(ManageGroup).GetField("SlotId", BF);
        static readonly FieldInfo F_ManagedType = typeof(ManageGroup).GetField("ManagedType", BF);

        [Restores(MG, ".ctor")]
        public static void Ctor(ManageGroup self, int a_actorId, int a_slotId, IManaged a_source) {
            self.OnChanged = new Core.Utils.Callback();
            // ActorId/SlotId/ManagedType are readonly, so set them through reflection.
            F_ActorId.SetValue(self, a_actorId);
            F_SlotId.SetValue(self, a_slotId);
            F_ManagedType.SetValue(self, a_source.GetType());
            if (!self.TryGetManaged(out IManaged managed)) return;
            RefreshFlags(self, managed);
            self.OnChanged?.Invoke();
        }

        static void RefreshFlags(ManageGroup self, IManaged managed) {
            self.IsLocked = managed.IsSlotLocked(self.SlotId);
            self.NoModify = managed.CanChangeAfterSet ? false : managed.IsSlotManaged(self.SlotId);
            self.IsManaged = managed.IsSlotManaged(self.SlotId);
        }

        [Restores(MG, "EVENT_OnChanged")]
        public static void EVENT_OnChanged(ManageGroup self, int a_actorId) {
            if (!self.TryGetManaged(out IManaged managed)) return;
            RefreshFlags(self, managed);
            self.OnChanged?.Invoke();
        }

        // Native: ComponentCache.Get(ManagedType) then the shared cached component's TryGet(ActorId) loads it in place.
        [Restores(MG, "TryGetManaged")]
        public static bool TryGetManaged(ManageGroup self, out IManaged a_managed) {
            a_managed = null;
            IActorComponent comp = ComponentCache.Get(self.ManagedType);
            Exception ex;
            if (comp.TryGet(self.ActorId)) {
                if (comp is IManaged m) { a_managed = m; return true; }
                ex = new Exception(string.Format("{0} is not IManaged", self.ManagedType));
            } else {
                ex = new Exception(string.Format("Unable to find {0} on {1}", self.ManagedType, self.ActorId));
            }
            Debug.LogException(ex);
            return false;
        }

        [Restores(MG, "Subscribe")]
        public static void Subscribe(ManageGroup self) =>
            SingletonManager<ActorManager>.Instance.m_components.Events.AddEventListenerForType(self.ActorId, self.ManagedType, new EventDelegate(self.EVENT_OnChanged));

        [Restores(MG, "Unsubscribe")]
        public static void Unsubscribe(ManageGroup self) =>
            SingletonManager<ActorManager>.Instance.m_components.Events.RemoveEventListenerForType(self.ActorId, self.ManagedType, new EventDelegate(self.EVENT_OnChanged));

        [Restores(MG, "get_IsBlocked")]
        public static bool get_IsBlocked(ManageGroup self) {
            if (self.NoModify) return true;
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData(out BlockedManageRuntimeData data)) return false;
            if (!BlockedManageRuntimeData.__f_m_blockedManage(data).TryGetValue(Actor.GetRootActor(self.ActorId), out var types)) return false;
            return data.ContainsCheck(types, self.ManagedType);
        }

        static bool Same(ManageGroup self, ManageGroup a_group) =>
            a_group != null && self.ActorId == a_group.ActorId && self.SlotId == a_group.SlotId && self.ManagedType == a_group.ManagedType;

        [Restores(MG, "IsSameGroup")]
        public static bool IsSameGroup(ManageGroup self, ManageGroup a_group) => Same(self, a_group);

        [Restores(MG, "Equals")]
        public static bool Equals(ManageGroup self, ManageGroup a_group) => Same(self, a_group);

        [Restores(MG, "Equals")]
        public static bool EqualsObj(ManageGroup self, object a_obj) => Same(self, a_obj as ManageGroup);

        [Restores(MG, "GetHashCode")]
        public static int GetHashCode(ManageGroup self) => HashCode.Combine(self.ActorId, self.SlotId, self.ManagedType);
    }
}
