using Core.Serialization;
using Core.Sim.Systems;

namespace GGT.Recovery.States
{
    public static class RestoredSimCalendarPestSaveCodex
    {
        [Restores("Core.Sim.Systems.CalendarTimeSystemData", "SerializeChild")]
        public static void SerializeCalendar(CalendarTimeSystemData self, Serializer serializer)
        {
            self.__base_SerializeChild(serializer);
            // Native 0x18003D8B0 is the CalendarTime child trampoline at version 14.
            serializer.AddChildSerialize(14, ref self.PrevTime);
            serializer.AddBool(14, ref self.FirstTickComplete, false);
        }

        [Restores("Core.Sim.Systems.PestSystem/PestSystemData", "SerializeChild")]
        public static void SerializePest(PestSystem.PestSystemData self, Serializer serializer)
        {
            self.__base_SerializeChild(serializer);
            serializer.AddInt(94, ref self.LastSpawnTimeInHours, 0);
            serializer.AddInt(97, ref self.FilthThresholdMetCount, 0);
        }
    }
}
