using System.Collections.Generic;
using Core.Actors;
using Core.Calendar.Agenda.Events;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredAgendaComponentRegistryIOCodex
    {
        const string Owner = "Core.Calendar.Agenda.Events.AgendaEventActorComponent";

        [Restores(Owner, "WriteComponents")]
        public static void Write(ref AgendaEventActorComponent self, Serializer serializer, int version) =>
            ComponentCollection<AgendaEventActorComponent>.WriteComponents(AgendaEventActorComponent.Components, serializer, version);

        [Restores(Owner, "SetComponents")]
        public static void Set(ref AgendaEventActorComponent self, Dictionary<int, IActorComponent> components) =>
            ComponentCollection<AgendaEventActorComponent>.SetComponents(AgendaEventActorComponent.Components, components);
    }
}
