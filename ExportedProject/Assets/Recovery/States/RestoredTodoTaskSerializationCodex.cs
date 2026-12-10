using System;
using System.Collections.Generic;
using Core.Serialization;
using Core.Todo.Tasks;

namespace GGT.Recovery.States
{
    public static class RestoredTodoTaskSerializationCodex
    {
        // RuntimeTodoTask native 0x18085D710. The old-state field remains on the wire
        // at every version; the separate State field was introduced at version 82.
        [Restores("Core.Todo.Tasks.RuntimeTodoTask", "SerializeChild")]
        public static void SerializeTask(RuntimeTodoTask self, Serializer serializer)
        {
            self.ID.AddSerialize(serializer, 14);
            self.SourceListID.AddSerialize(serializer, 14);
            self.SourceElementID.AddSerialize(serializer, 14);
            self.GroupElementID.AddSerialize(serializer, 14);
            serializer.AddInt(14, ref self.Owner, 0);
            serializer.AddChildSerialize(14, ref self.Title);
            serializer.AddEnum(14, ref RuntimeTodoTask.__f_m_completeState_OLD(self), default);

            if (serializer.Version >= 82)
            {
                serializer.AddEnum(82, ref self.State, default);
            }
            else
            {
                RuntimeTodoTask.ECompleteState_OLD oldState = RuntimeTodoTask.__f_m_completeState_OLD(self);
                self.State = oldState == RuntimeTodoTask.ECompleteState_OLD.WaitingForCompleteSeen ||
                    oldState == RuntimeTodoTask.ECompleteState_OLD.Complete
                    ? RuntimeTodoTask.EState.Complete
                    : RuntimeTodoTask.EState.InProgress;
            }

            self.SerializeDynamicElements(serializer);
        }

        [Restores("Core.Todo.Tasks.RuntimeTodoTask_Group", "SerializeDynamicElements")]
        public static void SerializeGroup(RuntimeTodoTask_Group self, Serializer serializer)
        {
            var typeNames = new List<string>();
            if (!serializer.IsReading)
            {
                foreach (RuntimeTodoTask task in RuntimeTodoTask_Group.__f_m_tasks(self))
                {
                    typeNames.Add(task.GetType().AssemblyQualifiedName);
                }
            }

            serializer.AddListString(14, ref typeNames, new List<string>());
            serializer.AddChildIndexedList(14, ref RuntimeTodoTask_Group.__f_m_tasks(self),
                new List<RuntimeTodoTask>(), index => CreateTask(typeNames[index]), () => null);
        }

        // The native AddListString inlines the generic list wire format. Capture both
        // delegate properties before its read-version gate, just as the original does.
        [Restores("Core.Serialization.Serializer", "AddListString")]
        public static void SerializeStrings(Serializer serializer, int addedVersion,
            ref List<string> value, List<string> defaultValue)
        {
            if (!serializer.IsReading)
            {
                Action<string> write = serializer.WriteString;
                if (value == null)
                {
                    serializer.WriteEncodedInt(-1);
                    return;
                }

                int count = value.Count;
                serializer.WriteEncodedInt(count);
                for (int index = 0; index < count; index++)
                {
                    write(value[index]);
                }
                return;
            }

            Func<string> read = serializer.ReadString;
            Action<string> unusedWrite = serializer.WriteString;
            if (serializer.Version < addedVersion)
            {
                value = defaultValue;
                return;
            }

            int length = serializer.ReadEncodedInt();
            if (length == -1)
            {
                value = null;
                return;
            }

            var result = new List<string>(length);
            for (int index = 0; index < length; index++)
            {
                result.Add(read());
            }
            value = result;
        }

        private static RuntimeTodoTask CreateTask(string typeName)
        {
            Type type = Type.GetType(typeName);
            if (type != null)
            {
                // Native Activator.CreateInstance(type, nonPublic:false, wrapExceptions:true).
                return (RuntimeTodoTask)Activator.CreateInstance(type, false);
            }

            Core.Debugging.Log.Error("Error deserializing " + typeName + ", returning null", null);
            return null;
        }
    }
}
