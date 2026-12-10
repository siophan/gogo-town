using System.Collections.Generic;
using Core.Actors.Actions.Positions;
using Core.Actors.Actions.Positions.Queue;
using Core.Actors.Modules;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredColdActionPositionsCodex
    {
        [Restores("Core.Actors.Modules.ActionsModule/Component", "SerializeChild")]
        public static void SerializeActions(ref ActionsModule.Component self, Serializer serializer)
        {
            serializer.AddHashSet(14, ref self.CurrentActiveActors, serializer.IsReading ? new HashSet<int>() : null);
            serializer.AddChildSerialize(14, ref self.Map);
            serializer.AddDictionary(14, ref self.ActiveQueues,
                serializer.IsReading ? new Dictionary<UID, ActiveQueue>() : null, SerializeQueueEntry);
            serializer.AddBool(14, ref self.Disabled, false);
            if (serializer.IsReading && self.ActiveQueues == null)
            {
                self.ActiveQueues = new Dictionary<UID, ActiveQueue>();
            }
        }

        private static void SerializeQueueEntry(ref UID key, ref ActiveQueue queue, Serializer serializer)
        {
            key.AddSerialize(serializer, 14);
            SerializationManager.AddChildSerialize(serializer, 14, ref queue);
        }

        [Restores("Core.Actors.Actions.Positions.ActionPositionMap", "Serialize")]
        public static void SerializeMap(ref ActionPositionMap self, Serializer serializer)
        {
            serializer.SerializeStruct(ref self);
        }

        [Restores("Core.Actors.Actions.Positions.ActionPositionMap", "SerializeChild")]
        public static void SerializeMapChild(ref ActionPositionMap self, Serializer serializer)
        {
            // Native specialized RemoveList<UID> helpers discard two retired lists only in versions 14..56.
            if (serializer.IsReading && serializer.Version >= 14 && serializer.Version < 57)
            {
                serializer.ReadList(() => UID.Read(serializer, 14));
                serializer.ReadList(() => UID.Read(serializer, 14));
            }
            serializer.AddDictionary(14, ref self.ActivePositions,
                serializer.IsReading ? new Dictionary<UID, ActivePosition>() : null, SerializePositionEntry);
        }

        private static void SerializePositionEntry(ref UID key, ref ActivePosition position, Serializer serializer)
        {
            key.AddSerialize(serializer, 14);
            SerializationManager.AddChildSerialize(serializer, 14, ref position);
        }

        [Restores("Core.Actors.Actions.Positions.ActivePosition", "Serialize")]
        public static void SerializePosition(ref ActivePosition self, Serializer serializer)
        {
            serializer.SerializeStruct(ref self);
        }

        [Restores("Core.Actors.Actions.Positions.ActivePosition", "SerializeChild")]
        public static void SerializePositionChild(ref ActivePosition self, Serializer serializer)
        {
            serializer.AddInt(14, ref ActivePosition.__f_m_activeActorId(ref self), 0);
            serializer.AddInt(14, ref ActivePosition.__f_m_activeSourceGUID(ref self), 0);
            self.ID.AddSerialize(serializer, 14);
            serializer.AddDictionary(14, ref ActivePosition.__f_m_potentialActorIds(ref self),
                serializer.IsReading ? new Dictionary<int, List<int>>() : null,
                (ref int key, ref List<int> actors, Serializer entrySerializer) =>
                {
                    serializer.AddInt(14, ref key, 0);
                    serializer.AddListInt(14, ref actors, serializer.IsReading ? new List<int>() : null);
                });
        }

        [Restores("Core.Actors.Actions.Positions.Queue.ActiveQueue", "Serialize")]
        public static void SerializeQueue(ref ActiveQueue self, Serializer serializer)
        {
            serializer.SerializeStruct(ref self);
        }

        [Restores("Core.Actors.Actions.Positions.Queue.ActiveQueue", "SerializeChild")]
        public static void SerializeQueueChild(ref ActiveQueue self, Serializer serializer)
        {
            self.UID.AddSerialize(serializer, 14);
            serializer.AddChildSerialize(14, ref self.Map);
        }
    }
}
