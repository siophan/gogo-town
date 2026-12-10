using Core.Actors;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredComponentCollectionWriterCodex
    {
        [Restores("Core.Actors.ComponentCollection`1", "WriteComponents", IsStatic = true)]
        public static void Write<T>(ComponentCollection<T> collection, Serializer serializer, int version) where T : struct, IActorComponent
        {
            var actors = collection.Actors;
            int count = actors.Count;
            serializer.AddInt(version, ref count, 0);
            foreach (var pair in actors)
            {
                int key = pair.Key;
                serializer.AddInt(version, ref key, 0);
                if (!serializer.IsNetworking)
                    serializer.BinaryWriter.Write(true);
                T component = pair.Value;
                component.Serialize(serializer);
            }
        }
    }
}
