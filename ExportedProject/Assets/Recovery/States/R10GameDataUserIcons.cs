using System.Collections.Generic;
using Core.Actors;
using Core.Commands;
using Core.Common.Data;
using Core.Localization;
using Core.Managers;
using Core.Serialization;
using Core.UI.Menus.Manage;
using Core.UserIcons;
using Core.Zones;
using UnityEngine.AddressableAssets;
using IconRef = Core.Common.Data.DataSource<Core.UserIcons.UserIconCollection.Data>.Ref;

namespace GGT.Recovery.States {
    // User icons (ISIL UserIconCollection*.txt, UserIconModule.txt, UserIconModule_NestedType_Component*.txt).
    public static class R10GameDataUserIcons {
        const string COLL = "Core.UserIcons.UserIconCollection";
        const string MOD = "Core.UserIcons.UserIconModule";
        const string COMP = MOD + "/Component";
        const string ITEM = COMP + "/DisplayItem";

        // ---- UserIconCollection ----

        [Restores(COLL, "get_IsUnique")]
        public static bool Collection_get_IsUnique(UserIconCollection self) => false;

        [Restores(COLL + "/Data", "OnBeforeSerialize")]
        public static void Data_OnBeforeSerialize(UserIconCollection.Data self) { }

        [Restores(COLL + "/Data", "OnAfterDeserialize")]
        public static void Data_OnAfterDeserialize(UserIconCollection.Data self) { }

        // ---- UserIconModule ----

        [Restores(MOD, "SetIcon")]
        public static void Module_SetIcon(int a_actorId, IconRef a_spriteRef) {
            if (!UserIconModule.Component.Components.TryGet(a_actorId, out UserIconModule.Component component)) return;
            component.IconRef = a_spriteRef;
            component.Commit(true);
        }

        // The actor lookup and the zone set read are the inlined bodies of ActorManager.TryGetActor / Actor.get_Zones.
        [Restores(MOD, "TryGetIconOwner")]
        public static bool Module_TryGetIconOwner(int a_actorId, out int a_ownerId) {
            a_ownerId = -1;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            if (Actor.__f_m_zonesDirty(actor)) actor.RefreshZones(true);
            foreach (int zone in Actor.__f_m_zones(actor)) {
                if (!ZoneUtils.TryGetZoneAnchor(zone, out int anchor)) continue;
                if (!UserIconModule.Component.Components.Has(anchor)) continue;
                a_ownerId = anchor;
                return true;
            }
            return false;
        }

        // ---- UserIconModule.Component ----

        [Restores(COMP, "SerializeChild")]
        public static void Component_SerializeChild(ref UserIconModule.Component self, Serializer a_serializer) {
            a_serializer.AddChildSerialize(29, ref self.IconRef);
        }

        [Restores(COMP, "SetDefaultValues")]
        public static void Component_SetDefaultValues(ref UserIconModule.Component self) { }

        [Restores(COMP, "get_CanManage")]
        public static bool Component_get_CanManage(ref UserIconModule.Component self) {
            return GlobalDataCollection.Get().GetFirstSource<UserIconCollection>() != null;
        }

        // approx: C# iterator (native <get_AllSlotGuids>d__27 yields a single value and never writes <>2__current, i.e. 0)
        [Restores(COMP, "get_AllSlotGuids")]
        public static IEnumerable<int> Component_get_AllSlotGuids(ref UserIconModule.Component self) {
            return AllSlotGuids();
        }

        static IEnumerable<int> AllSlotGuids() {
            yield return 0;
        }

        [Restores(COMP, "IsSlotLocked")]
        public static bool Component_IsSlotLocked(ref UserIconModule.Component self, int a_guid) => false;

        [Restores(COMP, "GetSlotHeaderLabel")]
        public static LocalizedString Component_GetSlotHeaderLabel(ref UserIconModule.Component self, int a_guid) {
            return new LocalizedString("UI/Manage/Icons/Title");
        }

        [Restores(COMP, "GetEquippedLabel")]
        public static LocalizedString Component_GetEquippedLabel(ref UserIconModule.Component self, int a_guid) {
            return new LocalizedString("UI/Manage/Icons/EquippedLabel");
        }

        [Restores(COMP, "GetEquippedSubLabel")]
        public static LocalizedString Component_GetEquippedSubLabel(ref UserIconModule.Component self, int a_guid) {
            return new LocalizedString("UI/Manage/Icons/SubLabel");
        }

        [Restores(COMP, "GetEquippedIcon")]
        public static AssetReferenceSprite Component_GetEquippedIcon(ref UserIconModule.Component self, int a_guid) {
            return UserIconModule.GetIcon(self.ActorId);
        }

        [Restores(COMP, "TryGetEquippedItem")]
        public static bool Component_TryGetEquippedItem(ref UserIconModule.Component self, int a_guid, out IManageItem a_item) {
            a_item = default(UserIconModule.Component.DisplayItem);
            return true;
        }

        [Restores(COMP, "PopulateDisplayItems")]
        public static void Component_PopulateDisplayItems(ref UserIconModule.Component self, int a_guid, ref List<IManageItem> a_results) {
            UserIconCollection collection = GlobalDataCollection.Get().GetFirstSource<UserIconCollection>();
            IconRef empty = collection.Empty;
            foreach (UserIconCollection.Data data in collection.m_values) {
                bool isEmpty = UserIconCollection.Data.__f_m_id(data) == empty.ItemId;
                UserIconModule.Component.DisplayItem item = new UserIconModule.Component.DisplayItem(
                    new IconRef(collection.GUID, UserIconCollection.Data.__f_m_id(data)), isEmpty);
                a_results.Add(item);
            }
        }

        [Restores(COMP, "EquipItem")]
        public static void Component_EquipItem(ref UserIconModule.Component self, int a_guid, int a_agentId, IconRef a_ref) {
            self.IconRef = a_ref;
        }

        [Restores(COMP, "IsEquipped")]
        public static bool Component_IsEquipped(ref UserIconModule.Component self, int a_guid, IManageItem a_item) {
            if (!(a_item is UserIconModule.Component.DisplayItem item)) return false;
            return item.Value.Equals(self.IconRef);
        }

        // ---- UserIconModule.Component.DisplayItem ----

        [Restores(ITEM, ".ctor")]
        public static void DisplayItem_Ctor(ref UserIconModule.Component.DisplayItem self, IconRef a_ref, bool a_isEmpty) {
            self.Value = a_ref;
            UserIconModule.Component.DisplayItem.__bf_Quantity(ref self) = 1;
            UserIconModule.Component.DisplayItem.__bf_IsEmpty(ref self) = a_isEmpty;
            UserIconModule.Component.DisplayItem.__bf_Icon(ref self) = UserIconCollection.GetOrElse(a_ref, null);
            UserIconModule.Component.DisplayItem.__bf_DisplayName(ref self) =
                a_isEmpty ? LocalizedString.Empty : new LocalizedString("UI/Manage/Icons/Title");
        }

        [Restores(ITEM, "EquipItem")]
        public static void DisplayItem_EquipItem(ref UserIconModule.Component.DisplayItem self, int a_target, int a_slotId, int a_agentId) {
            CMD_EquipManagedItem_UserIcon.Run(a_target, a_slotId, a_agentId, self.Value);
        }
    }
}
