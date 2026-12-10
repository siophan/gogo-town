using System;
using System.Collections.Generic;
using Core.Managers;
using Core.Story;
using Core.Story.Elements;
using Core.Story.Elements.Groups;
using Core.Utils;
using EState = Core.Story.StoryExecutor.EState;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/StoryExecutor.txt, Story.txt, Story_NestedType__get_AllElements_d__7.txt,
    // StoryCollection.txt. StoryExecutor layout: Target +0x10, RuntimeId +0x18, TargetActor +0x20, State +0x24,
    // TargetOwner +0x28, m_stateData +0x30, Blackboard +0x38, m_runtimeData +0x40.
    // StoryElementBase vtable: 12 get_AllElements, 13 Resume, 14 Execute, 15 Apply, 16 Revert, 17 Clean.
    // The LogMessage bodies are empty natively; callers still build the message (and the element lookups that
    // LogMessage(StoryExecutor, UID, string) does), so those side effects are kept.
    // Both .ctors, Serialize and SerializeChild are bound elsewhere (RestoredStoryMgr / RestoredStorySaveStateCodex).
    public static class RestoredStoryExec
    {
        const string SE = "Core.Story.StoryExecutor";
        const string ST = "Core.Story.Story";

        // ---------------------------------------------------------------- lifecycle

        [Restores(SE, "Begin")]
        public static void Begin(StoryExecutor self)
        {
            self.ExecuteElement(self.Target.RootElement); // RootElement inlined natively
        }

        [Restores(SE, "OnStoryLoad")]
        public static void OnStoryLoad(StoryExecutor self)
        {
            self.BuildStates();
            self.ClearInvalidStates();
            self.Target.RootElement.Apply(self); // RootElement inlined natively, vslot 15
        }

        [Restores(SE, "BuildStates")]
        public static void BuildStates(StoryExecutor self)
        {
            Dictionary<UID, EState> states = StoryExecutor.__f_m_stateData(self);
            foreach (StoryElementBase element in self.Target.AllElements)
            {
                if (!states.ContainsKey(element.ID))
                    states[element.ID] = EState.Pending;
            }
        }

        [Restores(SE, "ClearInvalidStates")]
        public static void ClearInvalidStates(StoryExecutor self)
        {
            using (ThreadSafeListPool<UID>.Get(out List<UID> keys))
            {
                keys.AddRange(StoryExecutor.__f_m_stateData(self).Keys);
                foreach (UID key in keys)
                {
                    if (!self.Target.HasElementWithID(key))
                        StoryExecutor.__f_m_stateData(self).Remove(key);
                }
            }
        }

        [Restores(SE, "BuildBlackboard")]
        public static void BuildBlackboard(StoryExecutor self)
        {
            self.Blackboard = Core.GameLogic.Blackboard.Instance.Create(self.Target.m_blackboard);
        }

        [Restores(SE, "Dispose")]
        public static void Dispose(StoryExecutor self)
        {
            foreach (KeyValuePair<UID, EState> pair in StoryExecutor.__f_m_stateData(self))
            {
                if (pair.Value == EState.Active)
                    self.Target.GetElement(pair.Key).Clean(self);
            }
            if (self.Blackboard != null)
            {
                self.Blackboard.ReturnToPool();
                self.Blackboard = null;
            }
        }

        [Restores(SE, "SetDefaultValues")]
        public static void SetDefaultValues(StoryExecutor self)
        {
            // native body is a bare ret
        }

        // ---------------------------------------------------------------- logging (all bodies empty natively)

        [Restores(SE, "LogMessage")]
        public static void LogMessage_Data(StoryElementBase.InstanceData a_data, string a_log)
        {
            if (StoryManager.Instance.TryGetStoryExecutor(a_data.StoryId, out StoryExecutor executor))
                executor.GetElement(a_data.ElementId);
        }

        [Restores(SE, "LogMessage")]
        public static void LogMessage_Uid(StoryExecutor a_executor, UID a_element, string a_log)
        {
            a_executor.GetElement(a_element);
        }

        [Restores(SE, "LogMessage")]
        public static void LogMessage_Element(StoryExecutor a_executor, StoryElementBase a_element, string a_log)
        {
        }

        [Restores(SE, "LogMessage", IsStatic = false)]
        public static void LogMessage_Instance(StoryExecutor self, string a_log)
        {
        }

        [Restores(SE, "LogMessage", IsStatic = true)]
        public static void LogMessage_Static(StoryExecutor a_executor, string a_log)
        {
        }

        // ---------------------------------------------------------------- instance data / state

        [Restores(SE, "GetInstanceData")]
        public static T GetInstanceData<T>(StoryExecutor self, StoryElementBase<T> a_data) where T : StoryElementBase.InstanceData, new()
        {
            Dictionary<UID, StoryElementBase.InstanceData> runtime = StoryExecutor.__f_m_runtimeData(self);
            if (runtime.TryGetValue(a_data.ID, out StoryElementBase.InstanceData existing))
            {
                if (existing is T typed)
                    return typed;
                throw new Exception(string.Format("Data {0} is not of expected type {1}", existing.GetType(), typeof(T)));
            }
            T data = new T();
            data.ElementId = a_data.ID;
            data.StoryId = self.RuntimeId;
            runtime[a_data.ID] = data;
            return data;
        }

        [Restores(SE, "SetState")]
        public static void SetState_Element(StoryExecutor self, StoryElementBase a_element, EState a_state, bool a_refreshStoryState)
        {
            UID id = a_element.ID;
            StoryExecutor.LogMessage(self, id, string.Format("Set State: {0}", a_state)); // inlined natively
            StoryExecutor.__f_m_stateData(self)[id] = a_state;
            if (a_refreshStoryState)
                self.RefreshStoryState();
        }

        [Restores(SE, "SetState")]
        public static void SetState_Uid(StoryExecutor self, UID a_uid, EState a_state, bool a_refreshStoryState)
        {
            StoryExecutor.LogMessage(self, a_uid, string.Format("Set State: {0}", a_state)); // inlined natively
            StoryExecutor.__f_m_stateData(self)[a_uid] = a_state;
            if (a_refreshStoryState)
                self.RefreshStoryState();
        }

        [Restores(SE, "RefreshStoryState")]
        public static void RefreshStoryState(StoryExecutor self)
        {
            bool allComplete = true;
            foreach (EState state in StoryExecutor.__f_m_stateData(self).Values)
            {
                if (state != EState.Complete)
                    allComplete = false;
                if (state == EState.Active || state == EState.ReadyToComplete)
                {
                    self.State = EState.Active;
                    self.LogMessage(string.Format("Story State: {0}", EState.Active));
                    return;
                }
            }
            self.State = allComplete ? EState.Complete : EState.Pending;
            self.LogMessage(string.Format("Story State: {0}", self.State));
        }

        [Restores(SE, "GetState")]
        public static EState GetState(StoryExecutor self, StoryElementBase a_element)
        {
            if (StoryExecutor.__f_m_stateData(self).TryGetValue(a_element.ID, out EState state))
                return state;
            return EState.Pending;
        }

        [Restores(SE, "GetElement")]
        public static StoryElementBase GetElement(StoryExecutor self, UID a_elementID)
        {
            foreach (StoryElementBase element in self.Target.AllElements)
            {
                if (element.ID == a_elementID)
                    return element;
            }
            throw new Exception(string.Format("Unable to find story element for {0} , {1}", self.Target.name, a_elementID));
        }

        // ---------------------------------------------------------------- flow

        [Restores(SE, "Complete")]
        public static void Complete(StoryExecutor self)
        {
            foreach (StoryElementBase element in self.Target.RootElement.AllElements)
            {
                if (self.GetState(element) == EState.Complete) continue; // inlined natively
                self.SetState(element, EState.Complete, false);
                self.CompleteElement(element, false);
            }
            self.State = EState.Complete;
            StoryManager.Instance.StoryProgressed(self); // inlined natively
        }

        [Restores(SE, "ExecuteElement")]
        public static void ExecuteElement(StoryExecutor self, StoryElementBase a_element)
        {
            if (!a_element.Ignored)
            {
                self.SetState(a_element, EState.Active, true);
                a_element.Execute(self);
                return;
            }
            self.SetState(a_element, EState.Complete, true);
            StoryManager.Instance.StoryProgressed(self);
        }

        [Restores(SE, "ExecuteNextElement")]
        public static void ExecuteNextElement(StoryExecutor self)
        {
            // native: interface IStoryGroup.TryGetNextElement on RootElement (inlined getter)
            if (!((IStoryGroup)self.Target.RootElement).TryGetNextElement(self, out StoryElementBase next))
                return;
            self.LogMessage(string.Format("Found next element: {0}", next));
            switch (self.GetState(next)) // inlined natively
            {
                case EState.Pending:
                    self.ExecuteElement(next); // inlined natively
                    break;
                case EState.Active:
                    self.CompleteElement(next, true);
                    break;
            }
        }

        [Restores(SE, "ResumeElement")]
        public static void ResumeElement(StoryExecutor self, StoryElementBase a_element)
        {
            if (a_element.Ignored)
            {
                self.SetState(a_element, EState.Complete, true);
                return;
            }
            if (self.GetState(a_element) == EState.Pending)
            {
                self.ExecuteElement(a_element);
                return;
            }
            self.SetState(a_element, EState.Active, true);
            a_element.Resume(self);
        }

        [Restores(SE, "ApplyElement")]
        public static void ApplyElement(StoryExecutor self, StoryElementBase a_element)
        {
            if (!a_element.Ignored)
            {
                if (self.GetState(a_element) == EState.Active)
                    a_element.Clean(self);
                if (!(a_element is IStoryGroup))
                    a_element.Apply(self);
            }
            self.SetState(a_element, EState.Complete, true);
        }

        [Restores(SE, "OnApplyElement")]
        public static void OnApplyElement(StoryExecutor self, StoryElementBase a_element)
        {
            // native body is a bare ret
        }

        [Restores(SE, "RevertElement")]
        public static void RevertElement(StoryExecutor self, StoryElementBase a_element)
        {
            if (!a_element.Ignored)
            {
                if (self.GetState(a_element) == EState.Active)
                    a_element.Clean(self);
                a_element.Apply(self); // native calls vslot 15 (Apply), not Revert
            }
            self.SetState(a_element, EState.Complete, true);
        }

        [Restores(SE, "OnRevertElement")]
        public static void OnRevertElement(StoryExecutor self, StoryElementBase a_element)
        {
            // native body is a bare ret
        }

        [Restores(SE, "CompleteElement")]
        public static void CompleteElement_Data(StoryExecutor self, StoryElementBase.InstanceData a_instanceData)
        {
            self.CompleteElement(self.GetElement(a_instanceData.ElementId), true);
        }

        [Restores(SE, "CompleteElement")]
        public static void CompleteElement_Element(StoryExecutor self, StoryElementBase a_element, bool a_autoProgress)
        {
            // native never reads a_autoProgress
            if (!a_element.Ignored)
            {
                if (self.GetState(a_element) == EState.Active)
                    a_element.Clean(self);
                if (!(a_element is IStoryGroup))
                    a_element.Apply(self);
            }
            self.SetState(a_element, EState.Complete, true);
            StoryManager.Instance.StoryProgressed(self); // inlined natively
        }

        // ---------------------------------------------------------------- Story

        [Restores(ST, "get_RootElement")]
        public static StoryElement_Group_Linear Story_get_RootElement(Story self)
        {
            return self.m_collection.Group;
        }

        [Restores(ST, "get_AllElements")]
        public static IEnumerable<StoryElementBase> Story_get_AllElements(Story self) => StoryAllElements(self); // approx: C# iterator instead of the native state machine type

        static IEnumerable<StoryElementBase> StoryAllElements(Story self)
        {
            yield return self.m_collection.Group;
            if (self.m_collection.Group == null)
                yield break;
            foreach (StoryElementBase element in self.m_collection.Group.AllElements)
                yield return element;
        }

        [Restores(ST, "HasElementWithID")]
        public static bool Story_HasElementWithID(Story self, UID a_key)
        {
            foreach (StoryElementBase element in self.AllElements)
            {
                if (element.ID == a_key)
                    return true;
            }
            return false;
        }

        [Restores(ST, "GetElement")]
        public static StoryElementBase Story_GetElement(Story self, UID a_stateKey)
        {
            foreach (StoryElementBase element in self.AllElements)
            {
                if (element.ID == a_stateKey)
                    return element;
            }
            throw new Exception(string.Format("Unable to find element with id {0} in {1}", a_stateKey, self));
        }

        [Restores(ST, ".ctor")]
        public static void Story_Ctor(Story self)
        {
            self.m_collection = new StoryElementCollection();
        }

        // ---------------------------------------------------------------- StoryCollection

        [Restores("Core.Story.StoryCollection", ".ctor")]
        public static void StoryCollection_Ctor(StoryCollection self)
        {
            // native: only the ScriptableObject base .ctor call
        }
    }
}
