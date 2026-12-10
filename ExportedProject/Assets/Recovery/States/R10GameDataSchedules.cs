using Core.Actors.Modules;
using Core.Actors.Permissions;
using Core.Actors.Schedules;
using Core.GameData.Data;
using Core.GameEvents.Collections;
using Core.Serialization;

namespace GGT.Recovery.States {
    // Actor schedules (ISIL ActorSchedule.txt, ActorSchedule_NestedType_{Component,GoalMatch,SlotRef}.txt).
    public static class R10GameDataSchedules {
        const string SCHED = "Core.Actors.Schedules.ActorSchedule";

        [Restores(SCHED, "OnValidateInternal")]
        public static void Schedule_OnValidateInternal(ActorSchedule self) { }

        [Restores(SCHED + "/Component", "SetDefaultValues")]
        public static void Component_SetDefaultValues(ref ActorSchedule.Component self) { }

        [Restores(SCHED + "/Component", "TryBuyTime")]
        public static bool Component_TryBuyTime(int a_actorId, OwnerModule.OwnerSlot a_slot) {
            OwnerSlotDef definition = a_slot.Definition;
            if (!GameData_Coins.CanAfford(definition.CostPerDay)) return false;
            GameData_Coins.AddCoins(-definition.CostPerDay);
            ActorSchedule.Component.AddTimedSchedule(a_actorId, definition.PaidInjectedSchedule, 1);
            GameEvent_Tally.Trigger("HIRE_WORKER", a_actorId, 1, definition.GUID);
            return true;
        }

        [Restores(SCHED + "/GoalMatch", "SetDefaultValues")]
        public static void GoalMatch_SetDefaultValues(ref ActorSchedule.GoalMatch self) { }

        [Restores(SCHED + "/SlotRef", "SerializeChild")]
        public static void SlotRef_SerializeChild(ref ActorSchedule.SlotRef self, Serializer a_serializer) {
            a_serializer.AddSO(14, ref self.Schedule, null);
            self.SlotId.AddSerialize(a_serializer, 14);
        }

        [Restores(SCHED + "/SlotRef", "SetDefaultValues")]
        public static void SlotRef_SetDefaultValues(ref ActorSchedule.SlotRef self) { }
    }
}
