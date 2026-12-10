using Core.Calendar.Agenda;
using Core.Common;
using Core.Sim.Systems;
using Core.UI.Visuals.Notifications;

namespace GGT.Recovery.States {
    // Core.Calendar.Agenda.AgendaEventSO::OnBeginEvent(out int) (objdump 0x180ccd420).
    // Runs the event's BeginLogic, then OnBeginEventInternal; on success posts the optional trigger notification.
    public static class RestoredAgendaEventBegin {
        [Restores("Core.Calendar.Agenda.AgendaEventSO", "OnBeginEvent")]
        public static bool OnBeginEvent(AgendaEventSO self, out int a_logicId) {
            a_logicId = -1;
            if (self.BeginLogic != null)
                a_logicId = LogicSystem.Execute(-1, 5, 5, self.BeginLogic.VariableGroup);
            if (!self.OnBeginEventInternal(a_logicId)) return false;
            if (self.TriggerNotification.Override)
                NotificationData.Add(OverrideValue<NotificationStyleSO.TextNotification>.__f_m_value(ref self.TriggerNotification));
            return true;
        }
    }
}
