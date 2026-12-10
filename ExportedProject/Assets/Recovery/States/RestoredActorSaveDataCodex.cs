using System.Collections.Generic;
using Core.Actors;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredActorSaveDataCodex
    {
        [Restores("Core.Actors.Actor","Serialize")]
        public static void Serialize(Actor actor,Serializer serializer) => serializer.SerializeClass(actor);

        [Restores("Core.Actors.Actor","SerializeChild")]
        public static void SerializeFields(Actor actor,Serializer serializer)
        {
            serializer.AddString(14,ref actor.Name,string.Empty);
            serializer.AddInt(14,ref Actor.__f_m_id(actor),0);
            Actor.__f_m_staticUID(actor).AddSerialize(serializer,14);
            serializer.AddSO(14,ref Actor.__f_m_actorType(actor),null);
            serializer.AddSO(14,ref Actor.__f_m_actorTemplate(actor),null);
            serializer.AddListInt(14,ref Actor.__f_m_children(actor),new List<int>());
            serializer.AddInt(14,ref Actor.__f_m_parentId(actor),0);
        }
    }
}
