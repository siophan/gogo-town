using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Types;
using Core.Common.Data;
using Core.Nesting;
using Core.Networking;
using Core.Player;
using Core.Saving;
using Core.Serialization;
using Core.Story;
using Core.Story.Elements.Groups;
using Core.Utils;
using FlagData = Core.Common.Data.DataSourceValue<Core.Story.GameFlagCollection.GameFlag>.Data;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/StoryManager.txt, StoryExecutor.txt,
    // ProcessedEditorSaveData_NestedType_Data_StoryManager.txt.
    // .ctor, TryResolveFlag, GetFlagValue, IsFlagActive x3, Serialize, NetworkSerialize and get_SerializationId are
    // bound elsewhere (RestoredStoryFlagQueryCodex / RestoredStorySaveStateCodex / RestoredGameplayValueQueriesCodex).
    public static class RestoredStoryMgr
    {
        const string SM = "Core.Story.StoryManager";
        const string SD = "Core.Saving.ProcessedEditorSaveData/Data_StoryManager";

        // ---- game flags ----

        [Restores(SM, "SetFlag")]
        public static void SetFlag_Ref(StoryManager self, DataSource<FlagData>.Ref a_ref, bool a_value)
        {
            if (a_ref.TryResolve(self.Collection.m_gameFlagCollection, out FlagData data))
                self.SetFlag(data.ID, a_value);
        }

        [Restores(SM, "SetFlag")]
        public static void SetFlag_Uid(StoryManager self, UID a_uid, bool a_value)
        {
            self.m_flags[a_uid] = a_value;
            self.TriggerFlagChanged(a_uid);
        }

        [Restores(SM, "ApplyFlag")]
        public static void ApplyFlag_Ref(StoryManager self, DataSource<FlagData>.Ref a_ref)
        {
            if (a_ref.TryResolve(self.Collection.m_gameFlagCollection, out FlagData data))
                self.SetFlag(data.ID, true);
        }

        [Restores(SM, "ApplyFlag")]
        public static void ApplyFlag_Uid(StoryManager self, UID a_uid)
        {
            self.SetFlag(a_uid, true);
        }

        [Restores(SM, "RevertFlag")]
        public static void RevertFlag_Ref(StoryManager self, DataSource<FlagData>.Ref a_ref)
        {
            if (a_ref.TryResolve(self.Collection.m_gameFlagCollection, out FlagData data))
                self.SetFlag(data.ID, false);
        }

        [Restores(SM, "RevertFlag")]
        public static void RevertFlag_Uid(StoryManager self, UID a_uid)
        {
            self.SetFlag(a_uid, false);
        }

        [Restores(SM, "TriggerFlagChanged")]
        public static void TriggerFlagChanged(StoryManager self, UID a_uid)
        {
            bool value = self.GetFlagValue(a_uid);
            self.OnGameFlagStateChanged?.Invoke(a_uid, value);
            self.NetworkWrite_OnFlagChanged(a_uid, value); // inlined natively
        }

        [Restores(SM, "IsFlag")]
        public static bool IsFlag(StoryManager self, DataSource<FlagData>.Ref a_ref, bool a_value)
        {
            if (!a_ref.TryResolve(self.Collection.m_gameFlagCollection, out FlagData data))
                return !a_value;
            return self.GetFlagValue(data.ID) == a_value;
        }

        [Restores(SM, "GetDefaultFlagValue")]
        public static bool GetDefaultFlagValue(StoryManager self, UID a_uid)
        {
            // native: StoryCollection.GetDefaultValue inlined (instance override, then collection value, else false)
            return self.Collection.GetDefaultValue(a_uid);
        }

        // ---- collection / defaults ----

        [Restores(SM, "InitCollection")]
        public static void InitCollection(StoryManager self, StoryCollection a_storyCollection)
        {
            self.Collection = a_storyCollection;
        }

        [Restores(SM, "get_PlayerType")]
        public static PlayerActorType get_PlayerType(StoryManager self)
        {
            return Actor.__f_m_actorType(PlayerManager.Instance.LocalPrimaryPlayer) as PlayerActorType;
        }

        [Restores(SM, "TryGetDefaults")]
        public static void TryGetDefaults(StoryManager self, ref IStoryOwner a_targetOwner, ref int a_targetActor)
        {
            if (a_targetOwner != null || a_targetActor != -1) return;
            a_targetOwner = self.PlayerType;
            a_targetActor = 1;
        }

        // ---- executor queries ----

        [Restores(SM, "TryGetStoryExecutor")]
        public static bool TryGetStoryExecutor_Story(StoryManager self, Story a_joinTownStory, out StoryExecutor a_executor)
        {
            return self.TryGetStoryExecutor(a_joinTownStory, self.PlayerType, 1, out a_executor);
        }

        [Restores(SM, "TryGetStoryExecutor")]
        public static bool TryGetStoryExecutor_Runtime(StoryManager self, UID a_runtimeSource, out StoryExecutor a_executor)
        {
            foreach (StoryExecutor executor in self.m_storyExecutors)
            {
                if (executor.RuntimeId == a_runtimeSource)
                {
                    a_executor = executor;
                    return true;
                }
            }
            a_executor = null;
            return false;
        }

        [Restores(SM, "TryGetStoryExecutor")]
        public static bool TryGetStoryExecutor_OwnerActor(StoryManager self, Story a_target, IStoryOwner a_targetOwner, int a_targetActor, out StoryExecutor a_executor)
        {
            self.TryGetDefaults(ref a_targetOwner, ref a_targetActor);
            foreach (StoryExecutor executor in self.m_storyExecutors)
            {
                if (executor.Target == a_target && executor.TargetActor == a_targetActor && executor.TargetOwner == a_targetOwner)
                {
                    a_executor = executor;
                    return true;
                }
            }
            a_executor = null;
            return false;
        }

        [Restores(SM, "TryGetStoryExecutor")]
        public static bool TryGetStoryExecutor_Owner(StoryManager self, Story a_target, IStoryOwner a_targetOwner, out StoryExecutor a_executor)
        {
            foreach (StoryExecutor executor in self.m_storyExecutors)
            {
                if (executor.Target == a_target && executor.TargetOwner == a_targetOwner)
                {
                    a_executor = executor;
                    return true;
                }
            }
            a_executor = null;
            return false;
        }

        [Restores(SM, "GetExecutors")]
        public static void GetExecutors(StoryManager self, Story a_story, ref List<StoryExecutor> a_executors)
        {
            foreach (StoryExecutor executor in self.m_storyExecutors)
            {
                if (executor.Target == a_story)
                    a_executors.Add(executor);
            }
        }

        [Restores(SM, "GetStoryState")]
        public static StoryExecutor.EState GetStoryState(StoryManager self, Story a_target, IStoryOwner a_targetOwner, int a_targetActor)
        {
            self.TryGetDefaults(ref a_targetOwner, ref a_targetActor);
            if (self.TryGetStoryExecutor(a_target, a_targetOwner, a_targetActor, out StoryExecutor executor))
                return executor.State;
            return StoryExecutor.EState.Pending;
        }

        [Restores(SM, "IsComplete")]
        public static bool IsComplete(StoryManager self, Story a_joinTownStory, IStoryOwner a_targetOwner, int a_targetActor)
        {
            self.TryGetDefaults(ref a_targetOwner, ref a_targetActor);
            if (!self.TryGetStoryExecutor(a_joinTownStory, a_targetOwner, a_targetActor, out StoryExecutor executor))
                return false;
            return executor.State == StoryExecutor.EState.Complete;
        }

        [Restores(SM, "GetActiveInstances")]
        public static void GetActiveInstances(StoryManager self, INestedElementGroup a_storyElementGroup, ref List<UID> a_out)
        {
            foreach (StoryExecutor executor in self.m_storyExecutors)
            {
                // native: Story.RootElement inlined, plain reference compare
                if ((object)executor.Target.m_collection.Group == (object)a_storyElementGroup)
                    a_out.Add(executor.RuntimeId);
            }
        }

        // ---- story flow ----

        [Restores(SM, "Begin")]
        public static void Begin(StoryManager self, Story a_target, IStoryOwner a_targetOwner, int a_targetActor)
        {
            if (!a_target) return;
            self.TryGetDefaults(ref a_targetOwner, ref a_targetActor);
            if (self.TryGetStoryExecutor(a_target, a_targetOwner, a_targetActor, out StoryExecutor _)) return;
            StoryExecutor executor = new StoryExecutor(a_target, a_targetOwner, a_targetActor);
            self.m_storyExecutors.Add(executor);
            executor.Begin(); // inlined natively
            self.OnStoryBegin?.Invoke(executor);
        }

        [Restores(SM, "BeginRootStory")]
        public static void BeginRootStory(StoryManager self, Story a_story)
        {
            if (a_story)
                self.Begin(a_story, null, -1);
        }

        [Restores(SM, "ResumeRootStory")]
        public static void ResumeRootStory(StoryManager self)
        {
            foreach (StoryExecutor executor in self.m_storyExecutors)
                executor.OnStoryLoad(); // inlined natively: BuildStates, ClearInvalidStates, RootElement.Apply

            foreach (StoryExecutor executor in self.m_storyExecutors)
            {
                if (executor.State == StoryExecutor.EState.Complete) continue;
                StoryElementBase element;
                if (!executor.Target.m_collection.Group.TryGetActive(executor, out element)
                    && !executor.Target.m_collection.Group.TryGetNextElement(executor, out element))
                    continue;
                executor.ResumeElement(element); // inlined natively (with GetState / ExecuteElement)
            }
        }

        [Restores(SM, "StoryProgressed")]
        public static void StoryProgressed(StoryManager self, StoryExecutor a_executor)
        {
            if (a_executor.State == StoryExecutor.EState.Complete)
                self.OnStoryComplete?.Invoke(a_executor);
            if (a_executor.State == StoryExecutor.EState.Active)
                a_executor.ExecuteNextElement();
            else
                self.ContinueNextStory();
        }

        [Restores(SM, "ContinueNextStory")]
        public static void ContinueNextStory(StoryManager self)
        {
            foreach (StoryExecutor executor in self.m_storyExecutors)
            {
                if (executor.State == StoryExecutor.EState.Complete) continue;
                executor.ExecuteNextElement();
                break;
            }
        }

        [Restores(SM, "CompleteElement")]
        public static void CompleteElement(StoryManager self, StoryElementBase.InstanceData a_instanceData)
        {
            foreach (StoryExecutor executor in self.m_storyExecutors)
            {
                if (executor.RuntimeId == a_instanceData.StoryId)
                {
                    executor.CompleteElement(executor.GetElement(a_instanceData.ElementId), true);
                    return;
                }
            }
            throw new Exception(string.Format("Unable to find story element for {0} , {1}", a_instanceData.StoryId, a_instanceData.ElementId));
        }

        [Restores(SM, "TerminateStory")]
        public static void TerminateStory(StoryManager self, StoryExecutor a_executor)
        {
            a_executor.Dispose();
            self.m_storyExecutors.Remove(a_executor);
        }

        [Restores(SM, "DEBUG_ForceComplete")]
        public static void DEBUG_ForceComplete(StoryManager self, Story a_target)
        {
            // native body is empty (ret)
        }

        [Restores(SM, "DEBUG_ForceUndo")]
        public static void DEBUG_ForceUndo(StoryManager self, Story a_target)
        {
            // native body is empty (ret)
        }

        // ---- lifecycle ----

        [Restores(SM, "OnGameStart")]
        public static void OnGameStart(StoryManager self, bool a_isNewGame)
        {
            self.__base_OnGameStart(a_isNewGame);
            self.InitNetworking(); // inlined natively
        }

        [Restores(SM, "OnGameExitInternal")]
        public static void OnGameExitInternal(StoryManager self)
        {
            self.DisposeNetworking(); // inlined natively
            self.Collection = null;
            self.m_flags.Clear();
            foreach (StoryExecutor executor in self.m_storyExecutors)
                executor.Dispose();
            self.m_storyExecutors.Clear();
        }

        // ---- networking ----

        [Restores(SM, "InitNetworking")]
        public static void InitNetworking(StoryManager self)
        {
            self.m_networkMessages = new NetworkStatusMessage<StoryManager.ENetworkEvent>(NetworkMessage.MessageType.DATA_STORY, self.GetType());
            self.m_networkMessages.Register(StoryManager.ENetworkEvent.OnFlagChanged, self.NetworkRead_OnFlagChanged);
            self.m_networkMessages.Subscribe();
        }

        [Restores(SM, "DisposeNetworking")]
        public static void DisposeNetworking(StoryManager self)
        {
            if (self.m_networkMessages == null) return;
            self.m_networkMessages.Unsubscribe();
            self.m_networkMessages = null;
        }

        [Restores(SM, "NetworkWrite_OnFlagChanged")]
        public static void NetworkWrite_OnFlagChanged(StoryManager self, UID a_flag, bool a_value)
        {
            if (self.m_networkMessages == null || !self.m_networkMessages.CanSend) return;
            SerializerNetworkWrite writer = self.m_networkMessages.PrepareSend((int)StoryManager.ENetworkEvent.OnFlagChanged);
            Serializer.__f_m_bw(writer).WriteUID(a_flag);
            Serializer.__f_m_bw(writer).Write(a_value);
            self.m_networkMessages.Send(writer);
        }

        [Restores(SM, "NetworkRead_OnFlagChanged")]
        public static void NetworkRead_OnFlagChanged(StoryManager self, SerializerNetworkRead a_obj)
        {
            UID flag = Serializer.__f_m_br(a_obj).ReadUID(); // inlined natively: UID.Create(ReadInt64(), ReadInt64())
            bool value = Serializer.__f_m_br(a_obj).ReadBoolean();
            self.SetFlag(flag, value);
        }

        // ---- ProcessedEditorSaveData.Data_StoryManager (all three bodies are a bare ret natively) ----

        [Restores(SD, ".ctor")]
        public static void Data_Ctor(ProcessedEditorSaveData.Data_StoryManager self)
        {
        }

        [Restores(SD, "LoadInternal")]
        public static void Data_LoadInternal(ProcessedEditorSaveData.Data_StoryManager self, Serializer a_serializer)
        {
        }

        [Restores(SD, "DisplayInternal")]
        public static void Data_DisplayInternal(ProcessedEditorSaveData.Data_StoryManager self)
        {
        }

        // ---- leaf outside the area (rule 4): without it Begin creates an executor with no target ----

        [Restores("Core.Story.StoryExecutor", ".ctor")]
        public static void StoryExecutor_Ctor(StoryExecutor self, Story a_story, IStoryOwner a_owner, int a_targetActor)
        {
            StoryExecutor.__f_m_stateData(self) = new Dictionary<UID, StoryExecutor.EState>();
            StoryExecutor.__f_m_runtimeData(self) = new Dictionary<UID, StoryElementBase.InstanceData>();
            self.RuntimeId = UID.Create();
            self.Target = a_story;
            self.TargetOwner = a_owner;
            self.TargetActor = a_targetActor;
            self.BuildStates();
            self.Blackboard = Core.GameLogic.Blackboard.Instance.Create(self.Target.m_blackboard); // BuildBlackboard inlined
        }
    }
}
