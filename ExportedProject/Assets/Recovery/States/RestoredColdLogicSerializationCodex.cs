using System.Collections.Generic;
using Core.Actors.Components;
using Core.Common.UIDValidation;
using Core.GameLogic;
using Core.GameLogic.Variables;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredColdLogicSerializationCodex
    {
        [Restores("Core.Actors.Components.LogicComponent", "SerializeChild")]
        public static void SerializeLogic(ref LogicComponent self, Serializer serializer)
        {
            self.VariableGroupGUID.AddSerialize(serializer, 14);
            serializer.AddInt(14, ref self.SourceGUID, 0);
            serializer.AddInt(14, ref self.OwnerId, 0);
            serializer.AddInt(14, ref self.SourceActor, 0);
            serializer.AddInt(14, ref self.AgentActor, 0);
            serializer.AddInt(14, ref self.ParentActor, 0);
            if (serializer.IsReading)
            {
                self.VariableGroup = LogicComponent.GetVariableGroup(self.SourceGUID, self.AgentActor, self.SourceActor, self.VariableGroupGUID);
            }
            var source = self.VariableGroup.Group.m_blackboard;
            serializer.AddChildSerialize(14, ref self.Blackboard, () => Blackboard.Instance.Create(source));
        }

    }
}
