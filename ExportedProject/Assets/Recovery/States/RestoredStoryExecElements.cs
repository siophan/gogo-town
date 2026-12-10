using System;
using System.Collections.Generic;
using Core.Nesting;
using Core.Story;
using Core.Story.Elements;
using Core.Story.Elements.Conditions;
using Core.Story.Elements.Groups;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using EState = Core.Story.StoryExecutor.EState;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/StoryElementBase*.txt, StoryElementBase`1.txt, StoryElement_Group`1*.txt,
    // StoryElement_Group_Linear*.txt, StoryElement_Trigger`1 / Get`1 / Condition`1.txt, StoryElement_ConditionBase`2*.txt.
    //
    // Virtual call chain (vslots of StoryElementBase / StoryElementBase<T>):
    //   StoryElementBase.Execute(ex)          -> ex.CompleteElement(this, true)
    //   StoryElementBase.Resume(ex)           -> this.Execute(ex)                       (slot 14)
    //   StoryElementBase<T>.Execute(ex)       -> ExecuteInternal(ex, ex.GetInstanceData(this))  (slot 22)
    //   StoryElementBase<T>.Resume(ex)        -> ResumeInternal(ex, ex.GetInstanceData(this))   (slot 23)
    //   StoryElementBase<T>.Clean(ex)         -> CleanInternal(ex, ex.GetInstanceData(this))    (slot 24)
    //   StoryElementBase<T>.ExecuteInternal   -> ex.CompleteElement(this, true)
    //   StoryElementBase<T>.ResumeInternal    -> ExecuteInternal(ex, data)              (slot 22)
    //   StoryElementBase<T>.CleanInternal / StoryElementBase.Clean / Revert -> nothing; StoryElementBase<T>.Apply -> true
    //   ConditionBase<S,D>.ExecuteInternal    -> InitVariables (slot 26); IsComplete (slot 25) ? ex.CompleteElement(this, true)
    //                                            : data.Listen(this, ex) -> StartListenInternal (ConditionData slot 4)
    //   ConditionBase<S,D>.CleanInternal      -> data.StopListen() -> StopListenInternal (ConditionData slot 5) if listening
    //   ConditionData.Complete()              -> StoryManager.CompleteElement(data) -> executor.CompleteElement(element, true)
    public static class RestoredStoryExecElements
    {
        const string SEB = "Core.Story.StoryElementBase";
        const string SEBT = "Core.Story.StoryElementBase`1";
        const string GRP = "Core.Story.Elements.StoryElement_Group`1";
        const string LIN = "Core.Story.Elements.Groups.StoryElement_Group_Linear";
        const string CB = "Core.Story.Elements.Conditions.StoryElement_ConditionBase`2";
        const string CD = "Core.Story.Elements.Conditions.StoryElement_ConditionBase`2/ConditionData";

        // ---------------------------------------------------------------- StoryElementBase

        [Restores(SEB, "get_COLOUR_GROUP")]
        public static Color get_COLOUR_GROUP() => new Color(0.47f, 0.33f, 1f, 1f);

        [Restores(SEB, "get_COLOUR_TRIGGER")]
        public static Color get_COLOUR_TRIGGER() => new Color(0.45f, 0.75f, 0.44f, 1f);

        [Restores(SEB, "get_COLOUR_GET")]
        public static Color get_COLOUR_GET() => new Color(0.43f, 0.68f, 0.75f, 1f);

        [Restores(SEB, "get_COLOUR_CONDITION")]
        public static Color get_COLOUR_CONDITION() => new Color(0.67f, 0.34f, 0.2f, 1f);

        [Restores(SEB, "get_COLOUR_TODO")]
        public static Color get_COLOUR_TODO() => new Color(0.47f, 0.29f, 0.67f, 1f);

        [Restores(SEB, "set_ID")]
        public static void set_ID(StoryElementBase self, UID value)
        {
            StoryElementBase.__f_m_id(self) = value;
        }

        [Restores(SEB, "get_AllElements")]
        public static IEnumerable<StoryElementBase> Base_get_AllElements(StoryElementBase self) => BaseAllElements(self); // approx: C# iterator instead of the native state machine type

        static IEnumerable<StoryElementBase> BaseAllElements(StoryElementBase self)
        {
            yield return self;
        }

        [Restores(SEB, "Resume")]
        public static void Base_Resume(StoryElementBase self, StoryExecutor a_executor)
        {
            self.Execute(a_executor);
        }

        [Restores(SEB, "Execute")]
        public static void Base_Execute(StoryElementBase self, StoryExecutor a_executor)
        {
            a_executor.CompleteElement(self, true);
        }

        [Restores(SEB, "Revert")]
        public static void Base_Revert(StoryElementBase self, StoryExecutor a_executor)
        {
            // native body is a bare ret
        }

        [Restores(SEB, "Clean")]
        public static void Base_Clean(StoryElementBase self, StoryExecutor a_executor)
        {
            // native body is a bare ret
        }

        [Restores(SEB, "get_ElementEditorTitle")]
        public static string Base_get_ElementEditorTitle(StoryElementBase self)
        {
            string description = self.ElementEditorDescription;
            return string.Concat(new string[]
            {
                self.Ignored ? "(Ignored) " : "",
                "[",
                self.GetType().GetFriendlyName(),
                "] ",
                description != null && description.Length > 0 ? self.ElementEditorDescription : "",
            });
        }

        [Restores(SEB, ".ctor")]
        public static void Base_Ctor(StoryElementBase self)
        {
            StoryElementBase.__bf_ElementEditorDescription(self) = "";
        }

        [Restores("Core.Story.StoryElementBase/InstanceData", ".ctor")]
        public static void InstanceData_Ctor(StoryElementBase.InstanceData self)
        {
            // native body is a bare ret
        }

        [Restores("Core.Story.StoryElementBase/CommonData", ".ctor")]
        public static void CommonData_Ctor(StoryElementBase.CommonData self)
        {
            // native body is a bare ret
        }

        // ---------------------------------------------------------------- StoryElementBase<T>

        [Restores(SEBT, "Apply")]
        public static bool T_Apply<T>(StoryElementBase<T> self, StoryExecutor a_executor) where T : StoryElementBase.InstanceData, new()
        {
            return true;
        }

        [Restores(SEBT, "Execute")]
        public static void T_Execute<T>(StoryElementBase<T> self, StoryExecutor a_executor) where T : StoryElementBase.InstanceData, new()
        {
            self.ExecuteInternal(a_executor, a_executor.GetInstanceData(self));
        }

        [Restores(SEBT, "ExecuteInternal")]
        public static void T_ExecuteInternal<T>(StoryElementBase<T> self, StoryExecutor a_executor, T a_data) where T : StoryElementBase.InstanceData, new()
        {
            a_executor.CompleteElement(self, true);
        }

        [Restores(SEBT, "Resume")]
        public static void T_Resume<T>(StoryElementBase<T> self, StoryExecutor a_executor) where T : StoryElementBase.InstanceData, new()
        {
            self.ResumeInternal(a_executor, a_executor.GetInstanceData(self));
        }

        [Restores(SEBT, "ResumeInternal")]
        public static void T_ResumeInternal<T>(StoryElementBase<T> self, StoryExecutor a_executor, T a_data) where T : StoryElementBase.InstanceData, new()
        {
            self.ExecuteInternal(a_executor, a_data);
        }

        [Restores(SEBT, "Clean")]
        public static void T_Clean<T>(StoryElementBase<T> self, StoryExecutor a_executor) where T : StoryElementBase.InstanceData, new()
        {
            self.CleanInternal(a_executor, a_executor.GetInstanceData(self));
        }

        [Restores(SEBT, "CleanInternal")]
        public static void T_CleanInternal<T>(StoryElementBase<T> self, StoryExecutor a_executor, T a_data) where T : StoryElementBase.InstanceData, new()
        {
            // native body is a bare ret
        }

        [Restores(SEBT, ".ctor")]
        public static void T_Ctor<T>(StoryElementBase<T> self) where T : StoryElementBase.InstanceData, new()
        {
            StoryElementBase.__bf_ElementEditorDescription(self) = ""; // StoryElementBase .ctor inlined natively
        }

        // ---------------------------------------------------------------- Trigger / Get / Condition <T>

        [Restores("Core.Story.Elements.StoryElement_Trigger`1", "get_Colour")]
        public static Color Trigger_get_Colour<T>(StoryElement_Trigger<T> self) where T : StoryElementBase.InstanceData, new()
            => new Color(0.45f, 0.75f, 0.44f, 1f);

        [Restores("Core.Story.Elements.StoryElement_Trigger`1", ".ctor")]
        public static void Trigger_Ctor<T>(StoryElement_Trigger<T> self) where T : StoryElementBase.InstanceData, new()
        {
            // native: only the StoryElementBase .ctor call
        }

        [Restores("Core.Story.Elements.StoryElement_Get`1", "get_Colour")]
        public static Color Get_get_Colour<T>(StoryElement_Get<T> self) where T : StoryElementBase.InstanceData, new()
            => new Color(0.43f, 0.68f, 0.75f, 1f);

        [Restores("Core.Story.Elements.StoryElement_Get`1", ".ctor")]
        public static void Get_Ctor<T>(StoryElement_Get<T> self) where T : StoryElementBase.InstanceData, new()
        {
            // native: only the StoryElementBase .ctor call
        }

        [Restores("Core.Story.Elements.StoryElement_Condition`1", "get_Colour")]
        public static Color Condition_get_Colour<T>(StoryElement_Condition<T> self) where T : StoryElementBase.InstanceData, new()
            => new Color(0.67f, 0.34f, 0.2f, 1f);

        [Restores("Core.Story.Elements.StoryElement_Condition`1", ".ctor")]
        public static void Condition_Ctor<T>(StoryElement_Condition<T> self) where T : StoryElementBase.InstanceData, new()
        {
            // native: only the StoryElementBase .ctor call
        }

        // ---------------------------------------------------------------- StoryElement_Group<T>

        [Restores(GRP, "get_Colour")]
        public static Color Group_get_Colour<T>(StoryElement_Group<T> self) where T : StoryElementBase.InstanceData, new()
            => new Color(0.47f, 0.33f, 1f, 1f);

        [Restores(GRP, "get_AllElements")]
        public static IEnumerable<StoryElementBase> Group_get_AllElements<T>(StoryElement_Group<T> self) where T : StoryElementBase.InstanceData, new()
            => GroupAllElements(self); // approx: C# iterator instead of the native state machine type

        static IEnumerable<StoryElementBase> GroupAllElements<T>(StoryElement_Group<T> self) where T : StoryElementBase.InstanceData, new()
        {
            yield return self;
            // native yields each child and then every element of child.AllElements (which starts with the child again)
            foreach (StoryElementBase e in StoryElement_Group<T>.__f_m_elements(self))
            {
                yield return e;
                foreach (StoryElementBase inner in e.AllElements)
                    yield return inner;
            }
        }

        [Restores(GRP, "get_ElementType")]
        public static Type Group_get_ElementType<T>(StoryElement_Group<T> self) where T : StoryElementBase.InstanceData, new()
            => typeof(StoryElementBase);

        [Restores(GRP, "IndexOf")]
        public static int Group_IndexOf<T>(StoryElement_Group<T> self, INestedElement a_element) where T : StoryElementBase.InstanceData, new()
        {
            if (a_element is StoryElementBase element)
                return StoryElement_Group<T>.__f_m_elements(self).IndexOf(element);
            throw new Exception(string.Format("Invalid Element Type. Got:{0}, expected {1}", a_element.GetType(), typeof(StoryElementBase)));
        }

        [Restores(GRP, "GetActiveInstanceIds")]
        public static void Group_GetActiveInstanceIds<T>(StoryElement_Group<T> self, ref List<UID> a_out) where T : StoryElementBase.InstanceData, new()
        {
            StoryManager.Instance.GetActiveInstances(self, ref a_out);
        }

        [Restores(GRP, "get_Elements")]
        public static List<StoryElementBase> Group_get_Elements<T>(StoryElement_Group<T> self) where T : StoryElementBase.InstanceData, new()
            => StoryElement_Group<T>.__f_m_elements(self);

        [Restores(GRP, ".ctor")]
        public static void Group_Ctor<T>(StoryElement_Group<T> self) where T : StoryElementBase.InstanceData, new()
        {
            StoryElement_Group<T>.__f_m_elements(self) = new List<StoryElementBase>();
        }

        // ---------------------------------------------------------------- StoryElement_Group_Linear

        [Restores(LIN, "ExecuteInternal")]
        public static void Linear_ExecuteInternal(StoryElement_Group_Linear self, StoryExecutor a_executor, StoryElement_Group_Linear.Data a_data)
        {
            a_executor.ExecuteElement(StoryElement_Group<StoryElement_Group_Linear.Data>.__f_m_elements(self)[0]);
        }

        [Restores(LIN, "TryGetNextElement")]
        public static bool Linear_TryGetNextElement(StoryElement_Group_Linear self, StoryExecutor a_executor, out StoryElementBase a_element)
        {
            List<StoryElementBase> elements = StoryElement_Group<StoryElement_Group_Linear.Data>.__f_m_elements(self);
            for (int i = 0; i < elements.Count; i++)
            {
                EState state = a_executor.GetState(elements[i]);
                if (state == EState.Active)
                {
                    if (elements[i] is IStoryGroup group)
                        return group.TryGetNextElement(a_executor, out a_element);
                    a_element = null;
                    return false;
                }
                if (state == EState.Pending)
                {
                    a_element = elements[i];
                    return true;
                }
            }
            // every child is ReadyToComplete / Complete: the group itself is next (it is then completed by the executor)
            a_element = self;
            return true;
        }

        [Restores(LIN, "TryGetActive")]
        public static bool Linear_TryGetActive(StoryElement_Group_Linear self, StoryExecutor a_executor, out StoryElementBase a_element)
        {
            if (a_executor.State == EState.Complete)
            {
                a_element = null;
                return false;
            }
            List<StoryElementBase> elements = StoryElement_Group<StoryElement_Group_Linear.Data>.__f_m_elements(self);
            for (int i = 0; i < elements.Count; i++)
            {
                StoryElementBase element = elements[i];
                if (a_executor.GetState(element) != EState.Active) continue;
                if (element is IStoryGroup group)
                    return group.TryGetActive(a_executor, out a_element);
                a_element = element;
                return true;
            }
            a_element = null;
            return false;
        }

        [Restores(LIN, "Apply")]
        public static bool Linear_Apply(StoryElement_Group_Linear self, StoryExecutor a_executor)
        {
            EState storyState = a_executor.State;
            List<StoryElementBase> elements = StoryElement_Group<StoryElement_Group_Linear.Data>.__f_m_elements(self);
            int lastComplete = 0;
            for (int i = 0; i < elements.Count; i++)
            {
                if (a_executor.GetState(elements[i]) == EState.Complete) // inlined natively
                    lastComplete = i;
            }
            for (int i = 0; i < elements.Count; i++)
            {
                StoryElementBase element = elements[i];
                if (element.Ignored) continue;
                EState state = a_executor.GetState(element);
                if (storyState != EState.Complete && state != EState.Complete && i >= lastComplete)
                {
                    StoryExecutor.LogMessage(a_executor, string.Format("Stopping at {0}.", i)); // log inlined (empty) natively
                    return false;
                }
                StoryExecutor.LogMessage(a_executor, string.Format("Applying ({0}/{1}) {2}", i, elements.Count - 1, element));
                if (!self.ApplyStoryElement(a_executor, element, state, i))
                    return false;
            }
            return true;
        }

        [Restores(LIN, "ApplyStoryElement")]
        public static bool Linear_ApplyStoryElement(StoryElement_Group_Linear self, StoryExecutor a_executor, StoryElementBase a_element, EState a_elementState, int a_elementIndex)
        {
            if (!a_element.Apply(a_executor))
            {
                StoryExecutor.LogMessage(a_executor, string.Format("Stopping at {0}.", a_elementIndex));
                return false;
            }
            if (a_elementState != EState.Complete)
            {
                StoryExecutor.LogMessage(a_executor, string.Format("New Element Detected in completed story, applying and marking as complete: {0}.", a_elementIndex));
                a_executor.SetState(a_element, EState.Complete, false);
            }
            return true;
        }

        [Restores(LIN, ".ctor")]
        public static void Linear_Ctor(StoryElement_Group_Linear self)
        {
            // native: StoryElement_Group .ctor inlined (m_elements = new List), then the StoryElementBase .ctor
            StoryElement_Group<StoryElement_Group_Linear.Data>.__f_m_elements(self) = new List<StoryElementBase>();
        }

        [Restores("Core.Story.Elements.Groups.StoryElement_Group_Linear/Data", ".ctor")]
        public static void LinearData_Ctor(StoryElement_Group_Linear.Data self)
        {
            // native body is a bare ret
        }

        // ---------------------------------------------------------------- StoryElement_ConditionBase<TSource, TData>

        [Restores(CB, "InitVariables")]
        public static void Cond_InitVariables<TSource, TData>(StoryElement_ConditionBase<TSource, TData> self, StoryExecutor a_executor, TData a_data)
            where TSource : StoryElement_ConditionBase<TSource, TData>
            where TData : StoryElement_ConditionBase<TSource, TData>.ConditionData, new()
        {
            // native body is a bare ret
        }

        [Restores(CB, "ExecuteInternal")]
        public static void Cond_ExecuteInternal<TSource, TData>(StoryElement_ConditionBase<TSource, TData> self, StoryExecutor a_executor, TData a_data)
            where TSource : StoryElement_ConditionBase<TSource, TData>
            where TData : StoryElement_ConditionBase<TSource, TData>.ConditionData, new()
        {
            self.InitVariables(a_executor, a_data);
            if (self.IsComplete(a_executor, a_data))
            {
                a_executor.CompleteElement(self, true);
                return;
            }
            a_data.Listen((TSource)(object)self, a_executor); // inlined natively
        }

        [Restores(CB, "CleanInternal")]
        public static void Cond_CleanInternal<TSource, TData>(StoryElement_ConditionBase<TSource, TData> self, StoryExecutor a_executor, TData a_data)
            where TSource : StoryElement_ConditionBase<TSource, TData>
            where TData : StoryElement_ConditionBase<TSource, TData>.ConditionData, new()
        {
            a_data.StopListen(); // inlined natively
        }

        [Restores(CB, ".ctor")]
        public static void Cond_Ctor<TSource, TData>(StoryElement_ConditionBase<TSource, TData> self)
            where TSource : StoryElement_ConditionBase<TSource, TData>
            where TData : StoryElement_ConditionBase<TSource, TData>.ConditionData, new()
        {
            // native: only the StoryElementBase .ctor call
        }

        [Restores(CD, "Listen")]
        public static void CondData_Listen<TSource, TData>(StoryElement_ConditionBase<TSource, TData>.ConditionData self, TSource a_source, StoryExecutor a_executor)
            where TSource : StoryElement_ConditionBase<TSource, TData>
            where TData : StoryElement_ConditionBase<TSource, TData>.ConditionData, new()
        {
            StoryElement_ConditionBase<TSource, TData>.ConditionData.__f_m_source(self) = a_source;
            StoryElement_ConditionBase<TSource, TData>.ConditionData.__f_m_executor(self) = a_executor;
            StoryElement_ConditionBase<TSource, TData>.ConditionData.__f_m_isListening(self) = true;
            self.StartListenInternal();
        }

        [Restores(CD, "StopListen")]
        public static void CondData_StopListen<TSource, TData>(StoryElement_ConditionBase<TSource, TData>.ConditionData self)
            where TSource : StoryElement_ConditionBase<TSource, TData>
            where TData : StoryElement_ConditionBase<TSource, TData>.ConditionData, new()
        {
            // native does not clear m_isListening here
            if (StoryElement_ConditionBase<TSource, TData>.ConditionData.__f_m_isListening(self))
                self.StopListenInternal();
        }

        [Restores(CD, "Complete")]
        public static void CondData_Complete<TSource, TData>(StoryElement_ConditionBase<TSource, TData>.ConditionData self)
            where TSource : StoryElement_ConditionBase<TSource, TData>
            where TData : StoryElement_ConditionBase<TSource, TData>.ConditionData, new()
        {
            StoryManager.Instance.CompleteElement(self);
        }

        [Restores(CD, ".ctor")]
        public static void CondData_Ctor<TSource, TData>(StoryElement_ConditionBase<TSource, TData>.ConditionData self)
            where TSource : StoryElement_ConditionBase<TSource, TData>
            where TData : StoryElement_ConditionBase<TSource, TData>.ConditionData, new()
        {
            // native body is a bare ret
        }
    }
}
