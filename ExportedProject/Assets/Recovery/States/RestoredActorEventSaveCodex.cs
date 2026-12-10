using Core.Actors;
using Core.Common;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredActorEventSaveCodex
    {
        private const string Instance = "Core.Actors.ActorEventSO/Instance";
        private const string Data = "Core.Actors.ActorEventSO/InstanceData";

        [Restores(Instance, "Serialize")]
        public static void SerializeInstance(ActorEventSO.Instance self, Serializer serializer)
        {
            serializer.SerializeClass(self);
        }

        [Restores(Instance, "SerializeChild")]
        public static void SerializeInstanceFields(ActorEventSO.Instance self, Serializer serializer)
        {
            serializer.AddSO(14, ref SOInstance.__f_m_source(self), null);
            var data = self.Data;
            serializer.AddChildSerialize(14, ref data, () => CreateEventData(self));
            SOInstance.__f_m_data(self) = data;
        }

        [Restores(Instance, "<SerializeChild>b__5_0")]
        public static ActorEventSO.InstanceData CreateEventData(ActorEventSO.Instance self)
        {
            return self.eventRef.CreateInstanceData(self);
        }

        [Restores(Data, "Serialize")]
        public static void SerializeData(ActorEventSO.InstanceData self, Serializer serializer)
        {
            serializer.SerializeClass(self);
        }

        [Restores(Data, "SerializeChild")]
        public static void SerializeDataFields(ActorEventSO.InstanceData self, Serializer serializer)
        {
            serializer.AddFloat(14, ref self.Time, 0f);
            serializer.AddBool(14, ref self.IsComplete, false);
            serializer.AddBool(14, ref self.FadeOnComplete, false);
        }
    }
}
