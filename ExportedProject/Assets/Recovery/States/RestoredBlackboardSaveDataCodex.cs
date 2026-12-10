using System.Collections.Generic;
using Core.Common.UIDValidation;
using Core.GameLogic;
using Core.GameLogic.Variables;
using Core.Serialization;
using Core.Utils;
using State = Core.GameLogic.Blackboard.Instance;

namespace GGT.Recovery.States
{
    public static class RestoredBlackboardSaveDataCodex
    {
        const string Owner = "Core.GameLogic.Blackboard/Instance";

        [Restores(Owner,"Serialize")]
        public static void Serialize(State self, Serializer serializer) => serializer.SerializeClass(self);

        [Restores(Owner,"SerializeChild")]
        public static void SerializeChild(State self, Serializer serializer)
        {
            serializer.AddSO(14, ref State.__f_m_group(self), null);
            serializer.AddList(14, ref State.__f_m_variables(self), new List<IVariableInstance>(),
                read => ReadVariable(self,read), (variable,write) => WriteVariable(self,variable,write));
            serializer.AddDictionary(14, ref State.__f_m_logicStateData(self), new Dictionary<UID,ILogicStateData>(),
                (ref UID key,ref ILogicStateData item, Serializer child) => LogicState(self,ref key,ref item,child));
            State.__f_m_groupElementId(self).AddSerialize(serializer,14);
            if(serializer.IsReading) self.PostDeserialize();
        }

        [Restores(Owner,"<SerializeChild>b__1_0")]
        public static IVariableInstance ReadVariable(State self, Serializer reader)
        {
            int id=0;
            reader.AddInt(14,ref id,0);
            self.Source.TryGetVariable(id,out var definition);
            var instance=definition.GetInstance();
            reader.AddChildSerialize(14,ref instance,definition.GetInstance);
            return instance;
        }

        [Restores(Owner,"<SerializeChild>b__1_1")]
        public static void WriteVariable(State self, IVariableInstance instance, Serializer writer)
        {
            int id=instance.GUID;
            writer.AddInt(14,ref id,0);
            self.Source.TryGetVariable(id,out var definition);
            writer.AddChildSerialize(14,ref instance,definition.GetInstance);
        }

        [Restores(Owner,"<SerializeChild>b__1_2")]
        public static void LogicState(State self, ref UID key, ref ILogicStateData item, Serializer child)
        {
            key.AddSerialize(child,14);
            var captured=key;
            child.AddChildSerialize(14,ref item,()=>self.CreateLogicData(captured));
        }

        [Restores(Owner,"PostDeserialize")]
        public static void PostDeserialize(State self)
        {
            if (!State.__f_m_group(self)) return;
            using (ThreadSafeListPool<ILogicElement>.Get(out List<ILogicElement> elements))
            {
                State.__f_m_group(self).GetAllElements(elements);
                foreach(var element in elements)
                {
                    if (!State.__f_m_logicStateData(self).ContainsKey(((IUIDSource)element).ID))
                        State.__f_m_logicStateData(self)[((IUIDSource)element).ID]=element.GetLogicData();
                }
            }
        }
    }
}
