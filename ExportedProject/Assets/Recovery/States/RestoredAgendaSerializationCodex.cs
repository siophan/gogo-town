using System.Collections.Generic;
using Core.Serialization;
using Core.Utils;
using QD = Core.Calendar.Agenda.AgendaQueueSO.AgendaQueueData;
using Active = Core.Calendar.Agenda.AgendaQueueSO.ActiveAgendaQueues;

namespace GGT.Recovery.States {
    // Native AgendaQueueSO_NestedType_{AgendaQueueData,ActiveAgendaQueues}.txt.
    // Version45 adds both queue lists and each persisted queue field. The active queue is resolved after read.
    public static class RestoredAgendaSerializationCodex {
        const string Queue = "Core.Calendar.Agenda.AgendaQueueSO";
        [Restores(Queue + "/AgendaQueueData", "Serialize")]
        public static void Queue_Serialize(QD self, Serializer serializer) => serializer.SerializeClass(self);
        [Restores(Queue + "/AgendaQueueData", "SerializeChild")]
        public static void Queue_SerializeChild(QD self, Serializer serializer) {
            serializer.AddSO(45, ref self.Source);
            QD.__f_m_agendaQueueId(self).AddSerialize(serializer, 45);
            serializer.AddInt(45, ref QD.__f_m_startingDay(self), 0);
            serializer.AddInt(45, ref QD.__f_m_previousScheduledDay(self), 0);
            if (serializer.IsReading) self.ResolveQueue();
        }
        [Restores(Queue + "/ActiveAgendaQueues", "Serialize")]
        public static void Active_Serialize(Active self, Serializer serializer) => serializer.SerializeClass(self);
        [Restores(Queue + "/ActiveAgendaQueues", "SerializeChild")]
        public static void Active_SerializeChild(Active self, Serializer serializer) {
            serializer.AddChildList(45, ref self.ActiveQueues, new List<QD>());
            serializer.AddList(45, ref self.History, new List<UID>());
        }
    }
}
