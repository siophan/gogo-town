using System;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Treasure;
using Core.Calendar;
using Core.Common;
using Core.GameData.Data;
using Core.Localization;
using Core.Managers;
using Core.Input.Wrapper;
using Core.Spawning;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // NPC join request entries (Core.Spawning.Request_*): display text, completion checks, join fee payment.
    public static class R8SpawningRequests {
        // ---- Request_Build ----
        [Restores("Core.Spawning.Request_Build", "get_DisplayText")]
        public static LocalizedString Build_DisplayText(Request_Build self) {
            LocalizedString text = self.Text;
            if (self.Props.Length != 0 && self.Props[0] != null)
                text.SetParameter("First", self.Props[0].m_displayName);
            text.SetParameter("Count", ActorUtils.GetBuiltQuantity(self.Props, self.CountStaticActors));
            text.SetParameter("Required", self.RequiredQuantity);
            return text;
        }

        [Restores("Core.Spawning.Request_Build", "CanMeetRequest")]
        public static bool Build_CanMeetRequest(Request_Build self, int a_playerId, int a_ownerId, CalendarTime a_time)
            => ActorUtils.GetBuiltQuantity(self.Props, self.CountStaticActors) >= self.RequiredQuantity;

        [Restores("Core.Spawning.Request_Build", ".ctor")]
        public static void Build_Ctor(Request_Build self) { }

        // ---- Request_Condition ----
        [Restores("Core.Spawning.Request_Condition", "CanMeetRequest")]
        public static bool Condition_CanMeetRequest(Request_Condition self, int a_playerId, int a_ownerId, CalendarTime a_time) {
            var condition = self.Condition;
            CalendarData data = SingletonManager<CalendarManager>.Instance.m_data;
            return condition.Evaluate(a_playerId, a_ownerId, a_time, data);
        }

        [Restores("Core.Spawning.Request_Condition", ".ctor")]
        public static void Condition_Ctor(Request_Condition self) { }

        // ---- Request_Discovery ----
        [Restores("Core.Spawning.Request_Discovery", "get_DisplayText")]
        public static LocalizedString Discovery_DisplayText(Request_Discovery self) {
            if (self.CustomString.Override) return OverrideValue<LocalizedString>.__f_m_value(ref self.CustomString);
            IDiscoverable discoverable = self.Item as IDiscoverable;
            LocalizedString text;
            if (self.Quantity > 0 && discoverable != null) {
                LocalizedString tally = new LocalizedString("NPCRequests/Requests/StatTally");
                tally.SetParameter("Current", IDiscoverable.GetNumDiscovered(discoverable));
                tally.SetParameter("Count", self.Quantity);
                text = new LocalizedString("NPCRequests/Requests/Find");
                text.SetParameter("Quantity", tally);
            } else {
                text = new LocalizedString("NPCRequests/Requests/Discover");
            }
            text.SetParameter("Item", discoverable.GetDisplayName());
            return text;
        }

        [Restores("Core.Spawning.Request_Discovery", "CanMeetRequest")]
        public static bool Discovery_CanMeetRequest(Request_Discovery self, int a_playerId, int a_ownerId, CalendarTime a_time) {
            IDiscoverable discoverable = self.Item as IDiscoverable;
            if (discoverable == null || !IDiscoverable.IsDiscovered(discoverable)) return false;
            if (self.Quantity <= 0) return true;
            return IDiscoverable.GetNumDiscovered(discoverable) >= self.Quantity;
        }

        [Restores("Core.Spawning.Request_Discovery", ".ctor")]
        public static void Discovery_Ctor(Request_Discovery self) {
            self.Quantity = -1;
        }

        // ---- Request_JoinFee ----
        [Restores("Core.Spawning.Request_JoinFee", "get_DisplayText")]
        public static LocalizedString JoinFee_DisplayText(Request_JoinFee self) {
            LocalizedString text = new LocalizedString("NPCRequests/Requests/JoinFee");
            text.SetParameter("Currency", self.Currency.m_title.GetTranslation(ELocalPlayerId.None));
            text.SetParameter("Amount", self.Amount);
            return text;
        }

        [Restores("Core.Spawning.Request_JoinFee", "CanMeetRequest")]
        public static bool JoinFee_CanMeetRequest(Request_JoinFee self, int a_playerId, int a_ownerId, CalendarTime a_time) {
            if (!self.Currency) return false;
            return self.Currency.GetCurrentQuantity(1) >= self.Amount;
        }

        [Restores("Core.Spawning.Request_JoinFee", "OnCompleteRequest")]
        public static void JoinFee_OnCompleteRequest(Request_JoinFee self, int a_playerId, int a_ownerId) {
            if (!self.Currency) return;
            self.Currency.Collect(1, 1, -self.Amount, out int _, out UID _);
        }

        [Restores("Core.Spawning.Request_JoinFee", ".ctor")]
        public static void JoinFee_Ctor(Request_JoinFee self) { }

        // ---- Request_None ----
        [Restores("Core.Spawning.Request_None", "get_DisplayText")]
        public static LocalizedString None_DisplayText(Request_None self) => LocalizedString.Empty;

        [Restores("Core.Spawning.Request_None", ".ctor")]
        public static void None_Ctor(Request_None self) { }

        // ---- Request_StatTally ----
        [Restores("Core.Spawning.Request_StatTally", "GetCode")]
        public static AchievementStatUnlock.ECode StatTally_GetCode(Request_StatTally self) {
            if (!Enum.TryParse(self.StatRef, false, out AchievementStatUnlock.ECode code)) return (AchievementStatUnlock.ECode)0;
            return code;
        }

        [Restores("Core.Spawning.Request_StatTally", "get_StatUnlock")]
        public static AchievementStatUnlock StatTally_StatUnlock(Request_StatTally self)
            => AchievementStatUnlock.FromTarget(self.GetCode(), self.Count, self.TargetActorType);

        [Restores("Core.Spawning.Request_StatTally", "get_DisplayText")]
        public static LocalizedString StatTally_DisplayText(Request_StatTally self) {
            LocalizedString text = new LocalizedString(LocalizedString.__f_m_uid(ref self.Text));
            text.SetParameter("Current", self.Count);
            AchievementStats stats = Singleton<AchievementStats>.Instance;
            text.SetParameter("Count", stats.GetCount(self.GetCode(), self.TargetActorType));
            if (self.TargetActorType != null && self.TargetActorType is ActorType actorType)
                text.SetParameter("Item", actorType.DisplayNameWithIcon);
            return text;
        }

        [Restores("Core.Spawning.Request_StatTally", "CanMeetRequest")]
        public static bool StatTally_CanMeetRequest(Request_StatTally self, int a_playerId, int a_ownerId, CalendarTime a_time) {
            AchievementStatUnlock unlock = AchievementStatUnlock.FromTarget(self.GetCode(), self.Count, self.TargetActorType);
            return unlock.GetCount() >= unlock.Count;
        }

        [Restores("Core.Spawning.Request_StatTally", ".ctor")]
        public static void StatTally_Ctor(Request_StatTally self) { }

        // ---- Request_Treasure ----
        [Restores("Core.Spawning.Request_Treasure", "get_DisplayText")]
        public static LocalizedString Treasure_DisplayText(Request_Treasure self) {
            LocalizedString text = self.CustomString;
            int current = self.GetCurrent();
            switch (self.Type) {
                case Request_Treasure.EType.SpecificTreasure:
                    text.SetParameter("TREASURE", self.SpecificTreasure.m_displayName);
                    break;
                case Request_Treasure.EType.TreasureCategory:
                    if (self.TreasureCategory.TryResolve(out ActorCategoryCollection_Treasure.Data category))
                        text.SetParameter("CATEGORY", category.DisplayName);
                    break;
                case Request_Treasure.EType.TreasuresTotal:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            text.SetParameter("CURRENT", LocalizationUtils.FormatNumber(current));
            text.SetParameter("TARGET", LocalizationUtils.FormatNumber(self.Quantity));
            return text;
        }

        [Restores("Core.Spawning.Request_Treasure", "GetCurrent")]
        public static int Treasure_GetCurrent(Request_Treasure self) {
            switch (self.Type) {
                case Request_Treasure.EType.SpecificTreasure:
                    return TreasureInventory.GetNumDiscovered(self.SpecificTreasure);
                case Request_Treasure.EType.TreasureCategory:
                    return TreasureInventory.GetNumDiscovered(self.TreasureCategory);
                case Request_Treasure.EType.TreasuresTotal:
                    return SingletonManager<ActorManager>.Instance.m_treasures.Count;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.Spawning.Request_Treasure", "CanMeetRequest")]
        public static bool Treasure_CanMeetRequest(Request_Treasure self, int a_playerId, int a_ownerId, CalendarTime a_time)
            => self.GetCurrent() >= self.Quantity;

        [Restores("Core.Spawning.Request_Treasure", ".ctor")]
        public static void Treasure_Ctor(Request_Treasure self) {
            self.Quantity = 1;
        }
    }
}
