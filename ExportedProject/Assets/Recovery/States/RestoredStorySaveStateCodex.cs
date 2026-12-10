using System;
using System.Collections.Generic;
using Core.Assets;
using Core.Common;
using Core.GameLogic;
using Core.Serialization;
using Core.Story;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredStorySaveStateCodex
    {
        [Restores("Core.Story.StoryManager", "Serialize")]
        public static void SerializeStories(StoryManager self, Serializer serializer)
        {
            serializer.AddChildList(14, ref self.m_storyExecutors, new List<StoryExecutor>());
        }

        [Restores("Core.Story.StoryManager", "NetworkSerialize")]
        public static void SerializeFlags(StoryManager self, Serializer serializer)
        {
            serializer.AddDictionary(0, ref self.m_flags, new Dictionary<UID,bool>(), Flag);
        }

        static void Flag(ref UID key, ref bool flag, Serializer serializer)
        {
            key.AddSerialize(serializer,0);
            serializer.AddBool(0, ref flag, false);
        }

        [Restores("Core.Story.StoryExecutor", ".ctor")]
        public static void Construct(StoryExecutor self)
        {
            StoryExecutor.__f_m_stateData(self) = new Dictionary<UID,StoryExecutor.EState>();
            StoryExecutor.__f_m_runtimeData(self) = new Dictionary<UID,StoryElementBase.InstanceData>();
        }

        [Restores("Core.Story.StoryExecutor", "Serialize")]
        public static void SerializeExecutor(StoryExecutor self, Serializer serializer) => serializer.SerializeClass(self);

        [Restores("Core.Story.StoryExecutor", "SerializeChild")]
        public static void SerializeChild(StoryExecutor self, Serializer serializer)
        {
            serializer.AddSO(14, ref self.Target, null);
            self.RuntimeId.AddSerialize(serializer,14);
            serializer.AddInt(14, ref self.TargetActor, 0);
            serializer.AddEnum(14, ref self.State, StoryExecutor.EState.Pending);
            UID owner = serializer.IsReading ? UID.Invalid : self.TargetOwner.SOSourceId;
            owner.AddSerialize(serializer,14);
            if (serializer.IsReading)
            {
                var resolved=AssetManager.GetAssetWithUID<ScriptableObjectWithGUID>(owner) as IStoryOwner;
                if (resolved==null)
                    throw new Exception(string.Format("Error deserializing story, {0} is not an IStoryOwner",owner));
                self.TargetOwner=resolved;
            }

            serializer.AddDictionary(14, ref StoryExecutor.__f_m_stateData(self), new Dictionary<UID,StoryExecutor.EState>(), State);
            var board = self.Target.m_blackboard;
            serializer.AddChildSerialize(14, ref self.Blackboard, () => Blackboard.Instance.Create(board));
        }

        static void State(ref UID key, ref StoryExecutor.EState state, Serializer serializer)
        {
            key.AddSerialize(serializer,14);
            serializer.AddEnum(14, ref state, StoryExecutor.EState.Pending);
        }
    }
}
