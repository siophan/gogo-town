using Core.Actors.Components;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredConstructionInteractionArchiveCodex
    {
        [Restores("Core.Actors.Components.InteractionComponent/Info", "Serialize")]
        public static void Serialize(ref InteractionComponent.Info interaction, Serializer serializer) =>
            serializer.SerializeStruct(ref interaction);

        [Restores("Core.Actors.Components.InteractionComponent/Info", "SerializeChild")]
        public static void SerializeChild(ref InteractionComponent.Info interaction, Serializer serializer)
        {
            serializer.AddInt(14, ref interaction.LogicId);
            interaction.LogicElement.AddSerialize(serializer, 14);
            serializer.AddBool(14, ref interaction.HasPushedActionMap);
            serializer.AddBool(14, ref interaction.HasReservedLocation);
            serializer.AddBool(14, ref interaction.HasActivePosition);
        }
    }
}
