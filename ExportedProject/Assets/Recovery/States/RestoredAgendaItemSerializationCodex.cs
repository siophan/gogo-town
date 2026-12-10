using Core.Calendar.Agenda;
using Core.Serialization;

namespace GGT.Recovery.States {
    // Native AgendaItem.txt SerializeChild; 0x18003D8B0 is the AddChildSerialize<CalendarTime>
    // version14 specialized trampoline, with storage presence byte and network direct child payload.
    public static class RestoredAgendaItemSerializationCodex {
        [Restores("Core.Calendar.Agenda.AgendaItem", "Serialize")]
        public static void Serialize(ref AgendaItem self, Serializer serializer) => serializer.SerializeStruct(ref self);
        [Restores("Core.Calendar.Agenda.AgendaItem", "SerializeChild")]
        public static void SerializeChild(ref AgendaItem self, Serializer serializer) {
            self.EventRuleID.AddSerialize(serializer, 14);
            serializer.AddSO(14, ref AgendaItem.__f_m_event(ref self));
            serializer.AddChildSerialize(14, ref self.StartTime);
            serializer.AddInt(14, ref self.ActiveLogicID, 0);
        }
    }
}
