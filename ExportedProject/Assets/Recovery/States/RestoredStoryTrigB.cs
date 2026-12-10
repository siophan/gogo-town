using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Spawning;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Actors.Wander;
using Core.Calendar;
using Core.Calendar.Agenda.Events;
using Core.Common;
using Core.Data;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.GameLogic.Variables;
using Core.GFX;
using Core.Grids;
using Core.UI.Prompts;
using UnityEngine;
using Core.GameLogic.Variables.Types;
using Core.Level;
using Core.Player;
using Core.Sim.Systems;
using Core.Sim.Systems.Agenda;
using Core.Spawning;
using Core.Story;
using Core.Story.Elements.Get;
using Core.Story.Elements.Triggers;
using Core.Todo;
using Core.Tools.Extensions;
using Core.Types;
using Core.Visuals;
using Core.Utils;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/StoryElement_Trigger_*.txt (+ _NestedType_ElementData).
    // VariableActor.Ref.GetValue(StoryExecutor) is inlined everywhere natively (Variable -> blackboard, Agent -> host player,
    // else executor.TargetActor); the helpers call it.
    public static class RestoredStoryTrigB
    {
        const string NS = "Core.Story.Elements.Triggers.";

        // ---- StoryElement_Trigger_Todo ----
        const string TODO = NS + "StoryElement_Trigger_Todo";

        [Restores(TODO, ".ctor")]
        public static void Todo_Ctor(StoryElement_Trigger_Todo self)
        {
            StoryElement_Trigger_Todo.__f_m_ownerActor(self) = new VariableActor.Ref();
        }

        [Restores(TODO, "ExecuteInternal")]
        public static void Todo_ExecuteInternal(StoryElement_Trigger_Todo self, StoryExecutor a_executor, StoryElement_Trigger_Todo.ElementData a_data)
        {
            TodoManager todo = TodoManager.Instance;
            TodoList list = StoryElement_Trigger_Todo.__f_m_todoList(self);
            int agent = Actor.__f_m_id(PlayerManager.Instance.LocalPrimaryPlayer);
            int owner = StoryElement_Trigger_Todo.__f_m_ownerActor(self).GetValue(a_executor);
            TodoList.Instance instance = todo.CreateListInstance(list, agent, owner);
            if (StoryElement_Trigger_Todo.__f_m_waitForComplete(self))
                a_data.Listen(instance);
            if (!StoryElement_Trigger_Todo.__f_m_waitForComplete(self))
                a_executor.CompleteElement(self, true);
        }

        [Restores(TODO, "CleanInternal")]
        public static void Todo_CleanInternal(StoryElement_Trigger_Todo self, StoryExecutor a_executor, StoryElement_Trigger_Todo.ElementData a_data)
        {
            if (StoryElement_Trigger_Todo.__f_m_waitForComplete(self))
                a_data.StopListen(); // inlined natively
        }

        [Restores(TODO, "ResumeInternal")]
        public static void Todo_ResumeInternal(StoryElement_Trigger_Todo self, StoryExecutor a_executor, StoryElement_Trigger_Todo.ElementData a_data)
        {
            TodoManager todo = TodoManager.Instance;
            TodoList list = StoryElement_Trigger_Todo.__f_m_todoList(self);
            int agent = Actor.__f_m_id(PlayerManager.Instance.LocalPrimaryPlayer);
            int owner = StoryElement_Trigger_Todo.__f_m_ownerActor(self).GetValue(a_executor);
            TodoList.Instance instance = todo.GetListInstance(list, agent, owner);
            if (instance == null)
                self.ExecuteInternal(a_executor, a_data);
            else
                a_data.Listen(instance);
        }

        // ---- StoryElement_Trigger_Todo.ElementData ----
        const string TODO_D = TODO + "/ElementData";

        [Restores(TODO_D, ".ctor")]
        public static void TodoData_Ctor(StoryElement_Trigger_Todo.ElementData self)
        {
        }

        [Restores(TODO_D, "Listen")]
        public static void TodoData_Listen(StoryElement_Trigger_Todo.ElementData self, TodoList.Instance a_instance)
        {
            StoryElement_Trigger_Todo.ElementData.__f_m_listInstance(self) = a_instance;
            StoryElement_Trigger_Todo.ElementData.__f_m_listening(self) = true;
            TodoManager.Instance.OnListComplete.AddListener(self.OnEvent);
        }

        [Restores(TODO_D, "StopListen")]
        public static void TodoData_StopListen(StoryElement_Trigger_Todo.ElementData self)
        {
            if (!StoryElement_Trigger_Todo.ElementData.__f_m_listening(self))
                return;
            TodoManager.Instance.RemoveListInstance(StoryElement_Trigger_Todo.ElementData.__f_m_listInstance(self)); // inlined natively
            TodoManager.Instance.OnListComplete.RemoveListener(self.OnEvent);
        }

        [Restores(TODO_D, "OnEvent")]
        public static void TodoData_OnEvent(StoryElement_Trigger_Todo.ElementData self, TodoList.Instance a_instance)
        {
            if (!object.Equals(StoryElement_Trigger_Todo.ElementData.__f_m_listInstance(self), a_instance))
                return;
            StoryManager.Instance.CompleteElement(self);
        }

        // ---- StoryElement_Trigger_InjectStoryDialogue ----
        const string ISD = NS + "StoryElement_Trigger_InjectStoryDialogue";

        [Restores(ISD, ".ctor")]
        public static void ISD_Ctor(StoryElement_Trigger_InjectStoryDialogue self)
        {
        }

        [Restores(ISD, "get_Colour")]
        public static Color ISD_get_Colour(StoryElement_Trigger_InjectStoryDialogue self)
        {
            if (StoryElement_Trigger_InjectStoryDialogue.__f_m_repeatDialogue(self))
                return new Color(0.77f, 0.49f, 0.42f, 1f);
            return new Color(0.77f, 0.62f, 0.4f, 1f);
        }

        [Restores(ISD, "ExecuteInternal")]
        public static void ISD_ExecuteInternal(StoryElement_Trigger_InjectStoryDialogue self, StoryExecutor a_executor, StoryElement_Trigger_InjectStoryDialogue.ElementData a_data)
        {
            if (StoryElement_Trigger_InjectStoryDialogue.__f_m_waitForComplete(self))
                a_data.Listen(self); // inlined natively
            StoryAgentActorType targetType = StoryElement_Trigger_InjectStoryDialogue.__f_m_targetActor(self);
            Actor actor = ActorManager.Instance.GetFirstActorOfType(targetType);
            if (actor == null)
            {
                Log.Error((object)string.Format("Unable to find {0}", targetType), null);
                a_executor.CompleteElement(self, true);
                return;
            }
            if (DialogueModule.Component.Components.TryGet(Actor.__f_m_id(actor), out DialogueModule.Component comp))
            {
                if (StoryElement_Trigger_InjectStoryDialogue.__f_m_replaceAllExistingDialogue(self))
                    comp.ClearAll(); // inlined natively
                comp.AddDialogue(StoryElement_Trigger_InjectStoryDialogue.__f_m_dialogue(self));
                if (StoryElement_Trigger_InjectStoryDialogue.__f_m_repeatDialogue(self))
                    comp.SetRepeatable(StoryElement_Trigger_InjectStoryDialogue.__f_m_repeatDialogue(self));
                DialogueModule.Component.Components.Commit(comp, true);
                UIPromptManager.Instance.OnPromptChange?.Invoke(Actor.__f_m_id(actor));
                if (StoryElement_Trigger_InjectStoryDialogue.__f_m_waitForComplete(self))
                    return;
            }
            else
            {
                Log.Error((object)string.Format("Unable to find Dialogue Module on {0}", actor), null);
            }
            a_executor.CompleteElement(self, true);
        }

        [Restores(ISD, "CleanInternal")]
        public static void ISD_CleanInternal(StoryElement_Trigger_InjectStoryDialogue self, StoryExecutor a_executor, StoryElement_Trigger_InjectStoryDialogue.ElementData a_data)
        {
            if (StoryElement_Trigger_InjectStoryDialogue.__f_m_waitForComplete(self))
                a_data.StopListen(); // inlined natively
        }

        // ---- StoryElement_Trigger_InjectStoryDialogue.ElementData ----
        const string ISD_D = ISD + "/ElementData";

        [Restores(ISD_D, "Listen")]
        public static void ISDData_Listen(StoryElement_Trigger_InjectStoryDialogue.ElementData self, StoryElement_Trigger_InjectStoryDialogue a_source)
        {
            self.Source = a_source;
            GameDataManager.Instance.TryGetData(out GameData_ConversationHistory history);
            history.OnConversationSeen.AddListener(self.HandleOnConversationSeen);
            self.IsListening = true;
        }

        [Restores(ISD_D, "StopListen")]
        public static void ISDData_StopListen(StoryElement_Trigger_InjectStoryDialogue.ElementData self)
        {
            if (!self.IsListening)
                return;
            GameDataManager.Instance.TryGetData(out GameData_ConversationHistory history);
            history.OnConversationSeen.RemoveListener(self.HandleOnConversationSeen);
            self.IsListening = false;
        }

        [Restores(ISD_D, "HandleOnConversationSeen")]
        public static void ISDData_HandleOnConversationSeen(StoryElement_Trigger_InjectStoryDialogue.ElementData self, GameData_ConversationHistory.Conversation a_conversation)
        {
            if (StoryElement_Trigger_InjectStoryDialogue.__f_m_dialogue(self.Source) == a_conversation.Dialog
                && StoryElement_Trigger_InjectStoryDialogue.__f_m_targetActor(self.Source) == a_conversation.Actor)
                StoryManager.Instance.CompleteElement(self);
        }

        [Restores(ISD_D, ".ctor")]
        public static void ISDData_Ctor(StoryElement_Trigger_InjectStoryDialogue.ElementData self)
        {
        }

        // ---- StoryBlackboardVariables ----

        [Restores(NS + "StoryBlackboardVariables", ".ctor")]
        public static void BlackboardVars_Ctor(StoryBlackboardVariables self)
        {
        }

        // ---- StoryElement_Trigger_Story ----
        const string STORY = NS + "StoryElement_Trigger_Story";

        [Restores(STORY, ".ctor")]
        public static void Story_Ctor(StoryElement_Trigger_Story self)
        {
            self.m_fromTriggeredStory = new StoryBlackboardVariables();
            self.m_actorOut = new VariableActor.Ref();
        }

        [Restores(STORY, "ExecuteInternal")]
        public static void Story_ExecuteInternal(StoryElement_Trigger_Story self, StoryExecutor a_executor, StoryElement_Trigger_Story.ElementData a_data)
        {
            if (StoryElement_Trigger_Story.__f_m_waitForComplete(self))
                a_data.Listen(StoryElement_Trigger_Story.__f_m_story(self), a_executor, self.m_fromTriggeredStory.guid, self.m_actorOut);
            StoryManager.Instance.Begin(StoryElement_Trigger_Story.__f_m_story(self), null, -1);
            if (!StoryElement_Trigger_Story.__f_m_waitForComplete(self))
                a_executor.CompleteElement(self, true);
        }

        [Restores(STORY, "CleanInternal")]
        public static void Story_CleanInternal(StoryElement_Trigger_Story self, StoryExecutor a_executor, StoryElement_Trigger_Story.ElementData a_data)
        {
            if (StoryElement_Trigger_Story.__f_m_waitForComplete(self))
                a_data.StopListen(); // inlined natively
        }

        // ---- StoryElement_Trigger_Story.ElementData ----
        const string STORY_D = STORY + "/ElementData";

        [Restores(STORY_D, "Listen")]
        public static void StoryData_Listen(StoryElement_Trigger_Story.ElementData self, Story a_story, StoryExecutor a_ownerExecutor, int a_actorInGuid, VariableActor.Ref a_actorOut)
        {
            StoryElement_Trigger_Story.ElementData.__f_m_story(self) = a_story;
            self.IsListening = true;
            StoryElement_Trigger_Story.ElementData.__f_m_ownerExecutor(self) = a_ownerExecutor;
            StoryElement_Trigger_Story.ElementData.__f_m_actorOut(self) = a_actorOut;
            StoryElement_Trigger_Story.ElementData.__f_m_actorInGuid(self) = a_actorInGuid;
            StoryManager.Instance.OnStoryComplete.AddListener(self.HandleOnComplete);
        }

        [Restores(STORY_D, "StopListen")]
        public static void StoryData_StopListen(StoryElement_Trigger_Story.ElementData self)
        {
            if (!self.IsListening)
                return;
            StoryManager.Instance.OnStoryComplete.RemoveListener(self.HandleOnComplete);
            self.IsListening = false;
            StoryElement_Trigger_Story.ElementData.__f_m_story(self) = null;
        }

        [Restores(STORY_D, "CaptureVariables")]
        public static void StoryData_CaptureVariables(StoryElement_Trigger_Story.ElementData self, StoryExecutor a_childStoryExecutor)
        {
            StoryExecutor owner = StoryElement_Trigger_Story.ElementData.__f_m_ownerExecutor(self);
            VariableActor.Ref actorOut = StoryElement_Trigger_Story.ElementData.__f_m_actorOut(self);
            int guid = StoryElement_Trigger_Story.ElementData.__f_m_actorInGuid(self);
            if (owner == null || actorOut == null || guid == 0)
                return;
            int value = a_childStoryExecutor.Blackboard.GetOrDefault<int>(guid, -1);
            owner.Blackboard.SetValue<int>(VariableRef.__f_m_guid(actorOut), value);
        }

        [Restores(STORY_D, "HandleOnComplete")]
        public static void StoryData_HandleOnComplete(StoryElement_Trigger_Story.ElementData self, StoryExecutor a_executor)
        {
            if (a_executor.Target != StoryElement_Trigger_Story.ElementData.__f_m_story(self))
                return;
            self.CaptureVariables(a_executor); // inlined natively
            StoryManager.Instance.CompleteElement(self);
        }

        [Restores(STORY_D, ".ctor")]
        public static void StoryData_Ctor(StoryElement_Trigger_Story.ElementData self)
        {
        }

        // ---- StoryElement_Trigger_SetTutorialStateModule ----
        const string STSM = NS + "StoryElement_Trigger_SetTutorialStateModule";

        [Restores(STSM, ".ctor")]
        public static void STSM_Ctor(StoryElement_Trigger_SetTutorialStateModule self)
        {
        }

        [Restores(STSM, "ExecuteInternal")]
        public static void STSM_ExecuteInternal(StoryElement_Trigger_SetTutorialStateModule self, StoryExecutor a_executor, StoryElementBase.CommonData a_data)
        {
            int actorId = ActorManager.Instance.GetActorWithStaticID(StoryElement_Trigger_SetTutorialStateModule.__f_m_targetStoryActor(self).StaticTarget);
            TutorialStateModule.EState state = StoryElement_Trigger_SetTutorialStateModule.__f_m_state(self);
            if (TutorialStateModule.Component.Components.TryGet(actorId, out TutorialStateModule.Component comp))
            {
                comp.State = state;
                TutorialStateModule.Component.Components.Commit(comp, true);
            }
            a_executor.CompleteElement(self, true);
        }

        // ---- StoryElement_Trigger_SetDialogueRepeatable ----
        const string SDR = NS + "StoryElement_Trigger_SetDialogueRepeatable";

        [Restores(SDR, ".ctor")]
        public static void SDR_Ctor(StoryElement_Trigger_SetDialogueRepeatable self)
        {
        }

        [Restores(SDR, "ExecuteInternal")]
        public static void SDR_ExecuteInternal(StoryElement_Trigger_SetDialogueRepeatable self, StoryExecutor a_executor, StoryElementBase.CommonData a_data)
        {
            StoryAgentActorType targetType = StoryElement_Trigger_SetDialogueRepeatable.__f_m_targetActor(self);
            Actor actor = ActorManager.Instance.GetFirstActorOfType(targetType);
            if (actor == null)
            {
                Log.Error((object)string.Format("Unable to find {0}", targetType), null);
            }
            else if (DialogueModule.Component.Components.TryGet(Actor.__f_m_id(actor), out DialogueModule.Component comp))
            {
                comp.SetRepeatable(StoryElement_Trigger_SetDialogueRepeatable.__f_m_repeatable(self));
                DialogueModule.Component.Components.Commit(comp, true);
            }
            else
            {
                Log.Error((object)string.Format("Unable to find Dialogue Module on {0}", actor), null);
            }
            a_executor.CompleteElement(self, true);
        }

        // ---- StoryElement_Get_GetStaticActor ----
        const string GSA = "Core.Story.Elements.Get.StoryElement_Get_GetStaticActor";

        [Restores(GSA, ".ctor")]
        public static void GSA_Ctor(StoryElement_Get_GetStaticActor self)
        {
            StoryElement_Get_GetStaticActor.__f_m_actorOut(self) = new VariableActor.Ref();
        }

        [Restores(GSA, "ExecuteInternal")]
        public static void GSA_ExecuteInternal(StoryElement_Get_GetStaticActor self, StoryExecutor a_executor, StoryElementBase.CommonData a_data)
        {
            int actorId = ActorManager.Instance.GetActorWithStaticID(StoryElement_Get_GetStaticActor.__f_m_targetStoryActor(self).StaticTarget);
            a_executor.Blackboard.SetValue<int>(VariableRef.__f_m_guid(StoryElement_Get_GetStaticActor.__f_m_actorOut(self)), actorId);
            a_executor.CompleteElement(self, true);
        }

        // ---- StoryElement_Get_GetActorWithTag ----
        const string GAWT = "Core.Story.Elements.Get.StoryElement_Get_GetActorWithTag";

        [Restores(GAWT, ".ctor")]
        public static void GAWT_Ctor(StoryElement_Get_GetActorWithTag self)
        {
            StoryElement_Get_GetActorWithTag.__f_m_actorOut(self) = new VariableActor.Ref();
        }

        [Restores(GAWT, "ExecuteInternal")]
        public static void GAWT_ExecuteInternal(StoryElement_Get_GetActorWithTag self, StoryExecutor a_executor, StoryElementBase.CommonData a_data)
        {
            bool found = false;
            foreach (KeyValuePair<int, TagsComponent> pair in TagsComponent.Components.Actors)
            {
                if (!TagsComponent.HasTag(pair.Key, StoryElement_Get_GetActorWithTag.__f_m_tag(self)))
                    continue;
                a_executor.Blackboard.SetValue<int>(VariableRef.__f_m_guid(StoryElement_Get_GetActorWithTag.__f_m_actorOut(self)), pair.Key);
                found = true;
                break;
            }
            if (!found)
                Log.Error((object)string.Format("Unable to find actor with {0}", StoryElement_Get_GetActorWithTag.__f_m_tag(self)), null);
            a_executor.CompleteElement(self, true);
        }

        // ---- StoryElement_Trigger_UnlockApp ----
        const string UAPP = NS + "StoryElement_Trigger_UnlockApp";

        [Restores(UAPP, ".ctor")]
        public static void UnlockApp_Ctor(StoryElement_Trigger_UnlockApp self)
        {
        }

        [Restores(UAPP, "Apply")]
        public static bool UnlockApp_Apply(StoryElement_Trigger_UnlockApp self, StoryExecutor a_executor)
        {
            if (GameDataManager.Instance.TryGetData(out GameData_Inventory_Apps apps))
                apps.AddEntry(-1, StoryElement_Trigger_UnlockApp.__f_m_phoneApp(self), false);
            return true;
        }

        // ---- StoryElement_Trigger_HideShowActor ----
        const string HSA = NS + "StoryElement_Trigger_HideShowActor";

        [Restores(HSA, ".ctor")]
        public static void HSA_Ctor(StoryElement_Trigger_HideShowActor self)
        {
        }

        [Restores(HSA, "ExecuteInternal")]
        public static void HSA_ExecuteInternal(StoryElement_Trigger_HideShowActor self, StoryExecutor a_executor, StoryElementBase.CommonData a_data)
        {
            LevelData.LevelRef[] targets = StoryElement_Trigger_HideShowActor.__f_m_targetStoryActor(self);
            for (int i = 0; i < targets.Length; i++)
            {
                int actorId = ActorManager.Instance.GetActorWithStaticID(targets[i].StaticTarget);
                if (StoryElement_Trigger_HideShowActor.__f_m_enable(self))
                    DisabledActors.EnableActor(actorId, true);
                else
                    DisabledActors.DisableActor(actorId, true);
            }
            a_executor.CompleteElement(self, true);
        }

        // ---- StoryElement_Trigger_UnlockGuideEntry ----
        const string UGE = NS + "StoryElement_Trigger_UnlockGuideEntry";

        [Restores(UGE, ".ctor")]
        public static void UGE_Ctor(StoryElement_Trigger_UnlockGuideEntry self)
        {
        }

        [Restores(UGE, "ExecuteInternal")]
        public static void UGE_ExecuteInternal(StoryElement_Trigger_UnlockGuideEntry self, StoryExecutor a_executor, StoryElementBase.CommonData a_data)
        {
            string[] entries = StoryElement_Trigger_UnlockGuideEntry.__f_m_guideEntries(self);
            for (int i = 0; i < entries.Length; i++)
                GameDataManager.Instance.UnlockGuideEntry(entries[i]); // inlined natively
            a_executor.CompleteElement(self, true);
        }

        // ---- StoryElement_Trigger_SetActorActivated ----
        const string SAA = NS + "StoryElement_Trigger_SetActorActivated";

        [Restores(SAA, ".ctor")]
        public static void SAA_Ctor(StoryElement_Trigger_SetActorActivated self)
        {
        }

        [Restores(SAA, "ExecuteInternal")]
        public static void SAA_ExecuteInternal(StoryElement_Trigger_SetActorActivated self, StoryExecutor a_executor, StoryElementBase.CommonData a_data)
        {
            int actorId = ActorManager.Instance.GetActorWithStaticID(StoryElement_Trigger_SetActorActivated.__f_m_targetStoryActor(self).StaticTarget);
            if (ActorComponent.Components.TryGet(actorId, out ActorComponent comp))
            {
                comp.IsActive = StoryElement_Trigger_SetActorActivated.__f_m_setActive(self);
                comp.Commit(true);
            }
            a_executor.CompleteElement(self, true);
        }

        // ---- StoryElement_Trigger_TownieRequest ----
        const string TREQ = NS + "StoryElement_Trigger_TownieRequest";

        [Restores(TREQ, ".ctor")]
        public static void TReq_Ctor(StoryElement_Trigger_TownieRequest self)
        {
        }

        [Restores(TREQ, "ExecuteInternal")]
        public static void TReq_ExecuteInternal(StoryElement_Trigger_TownieRequest self, StoryExecutor a_executor, StoryElement_Trigger_TownieRequest.ElementData a_data)
        {
            if (!NPCJoinRequestManager.Instance.TryBegin(a_executor.TargetActor))
            {
                a_executor.CompleteElement(self, true);
                return;
            }
            a_data.Listen(a_executor); // inlined natively
        }

        [Restores(TREQ, "CleanInternal")]
        public static void TReq_CleanInternal(StoryElement_Trigger_TownieRequest self, StoryExecutor a_executor, StoryElement_Trigger_TownieRequest.ElementData a_data)
        {
            a_data.StopListen(); // inlined natively
        }

        const string TREQ_D = TREQ + "/ElementData";

        [Restores(TREQ_D, ".ctor")]
        public static void TReqData_Ctor(StoryElement_Trigger_TownieRequest.ElementData self)
        {
        }

        [Restores(TREQ_D, "Listen")]
        public static void TReqData_Listen(StoryElement_Trigger_TownieRequest.ElementData self, StoryExecutor a_executor)
        {
            self.Executor = a_executor;
            self.IsListening = true;
            NPCJoinRequestManager.Instance.OnRequestComplete.AddListener(self.EVENT_OnRequestComplete);
        }

        [Restores(TREQ_D, "StopListen")]
        public static void TReqData_StopListen(StoryElement_Trigger_TownieRequest.ElementData self)
        {
            if (!self.IsListening)
                return;
            self.IsListening = false;
            NPCJoinRequestManager.Instance.OnRequestComplete.RemoveListener(self.EVENT_OnRequestComplete);
        }

        [Restores(TREQ_D, "EVENT_OnRequestComplete")]
        public static void TReqData_OnRequestComplete(StoryElement_Trigger_TownieRequest.ElementData self, int a_id)
        {
            if (self.Executor == null || a_id != self.Executor.TargetActor)
                return;
            StoryManager.Instance.CompleteElement(self);
        }

        // ---- StoryElement_Trigger_PauseTimeOfDay ----
        const string PTOD = NS + "StoryElement_Trigger_PauseTimeOfDay";

        [Restores(PTOD, ".ctor")]
        public static void PTOD_Ctor(StoryElement_Trigger_PauseTimeOfDay self)
        {
        }

        [Restores(PTOD, "ExecuteInternal")]
        public static void PTOD_ExecuteInternal(StoryElement_Trigger_PauseTimeOfDay self, StoryExecutor a_executor, StoryElementBase.CommonData a_data)
        {
            StoryManager story = StoryManager.Instance;
            CalendarManager calendar = CalendarManager.Instance;
            StateHandler<bool> pause = calendar.m_pauseTimeOfDay;
            pause.TryReserveHandle(ref story.CalendarManagerHandle); // inlined natively
            bool value = StoryElement_Trigger_PauseTimeOfDay.__f_m_pause(self);
            if (calendar.m_pauseTimeOfDay.Get(story.CalendarManagerHandle) == value) // Get inlined natively
                Log.Error((object)"StoryManager and Calendar Manager appear out of Sync, Get Anthony please.", null);
            calendar.m_pauseTimeOfDay.Set(story.CalendarManagerHandle, StoryElement_Trigger_PauseTimeOfDay.__f_m_pause(self));
            a_executor.CompleteElement(self, true);
        }

        // ---- StoryElement_Trigger_SpawnGarbageSplat ----
        const string SGS = NS + "StoryElement_Trigger_SpawnGarbageSplat";

        [Restores(SGS, ".ctor")]
        public static void SGS_Ctor(StoryElement_Trigger_SpawnGarbageSplat self)
        {
        }

        [Restores(SGS, "ExecuteInternal")]
        public static void SGS_ExecuteInternal(StoryElement_Trigger_SpawnGarbageSplat self, StoryExecutor a_executor, StoryElementBase.CommonData a_data)
        {
            int actorId = ActorManager.Instance.GetActorWithStaticID(StoryElement_Trigger_SpawnGarbageSplat.__f_m_targetPosition(self).StaticTarget);
            if (actorId != -1 && PositionModule.Component.Components.TryGet(actorId, out PositionModule.Component position))
            {
                PositionModule.Component.LevelPosition levelPosition = PositionModule.Component.__f_m_levelPosition(ref position);
                MaintenanceSystem.Instance.DirtyCell(levelPosition.Level, levelPosition.WorldPosition, 1f); // getters inlined natively
            }
            a_executor.CompleteElement(self, true);
        }

        // ---- StoryElement_Trigger_Spawn ----
        const string SPAWN = NS + "StoryElement_Trigger_Spawn";

        [Restores(SPAWN, ".ctor")]
        public static void Spawn_Ctor(StoryElement_Trigger_Spawn self)
        {
        }

        [Restores(SPAWN, "ExecuteInternal")]
        public static void Spawn_ExecuteInternal(StoryElement_Trigger_Spawn self, StoryExecutor a_executor, StoryElementBase.CommonData a_data)
        {
            if (!(IAgendaSystem.Get is AgendaSystem_Host host))
                throw new Exception("This should be called on clients!");
            AgendaEvent_Spawn spawnEvent = StoryElement_Trigger_Spawn.__f_m_spawnEvent(self);
            bool ok = StoryElement_Trigger_Spawn.__f_m_immediately(self)
                ? host.AddEventImmediately(spawnEvent)
                : host.AddEventToNextAvailableTime(spawnEvent, default(IntRange));
            if (!ok)
                throw new Exception(string.Format("Spawning {0} failed", StoryElement_Trigger_Spawn.__f_m_spawnEvent(self)));
            a_executor.CompleteElement(self, true);
        }

        [Restores(SPAWN, "DoRepairSpawn")]
        public static void Spawn_DoRepairSpawn(StoryElement_Trigger_Spawn self)
        {
            if (!(IAgendaSystem.Get is AgendaSystem_Host host))
                throw new Exception("This should be called on clients!");
            AgendaEvent_Spawn spawnEvent = StoryElement_Trigger_Spawn.__f_m_spawnEvent(self);
            if (StoryElement_Trigger_Spawn.__f_m_immediately(self))
                host.AddEventImmediately(spawnEvent);
            else
                host.AddEventToNextAvailableTime(spawnEvent, default(IntRange));
        }

        // ---- StoryElement_Trigger_SetWanderTarget ----
        const string SWT = NS + "StoryElement_Trigger_SetWanderTarget";

        [Restores(SWT, ".ctor")]
        public static void SWT_Ctor(StoryElement_Trigger_SetWanderTarget self)
        {
            StoryElement_Trigger_SetWanderTarget.__f_m_npcTarget(self) = new VariableActor.Ref();
            StoryElement_Trigger_SetWanderTarget.__f_m_wanderTarget(self) = new VariableActor.Ref();
            StoryElement_Trigger_SetWanderTarget.__f_m_range(self) = -1;
        }

        [Restores(SWT, "ExecuteInternal")]
        public static void SWT_ExecuteInternal(StoryElement_Trigger_SetWanderTarget self, StoryExecutor a_executor, StoryElementBase.CommonData a_data)
        {
            int npc = StoryElement_Trigger_SetWanderTarget.__f_m_npcTarget(self).GetValue(a_executor);
            int target = StoryElement_Trigger_SetWanderTarget.__f_m_wanderTarget(self).GetValue(a_executor);
            if (npc > 0 && target > 0)
                WanderModule.Component.AddWanderTarget(npc, target, StoryElement_Trigger_SetWanderTarget.__f_m_range(self));
            a_executor.CompleteElement(self, true);
        }

        // ---- StoryElement_Trigger_InjectSpawnable ----
        const string INJ = NS + "StoryElement_Trigger_InjectSpawnable";

        [Restores(INJ, ".ctor")]
        public static void Inj_Ctor(StoryElement_Trigger_InjectSpawnable self)
        {
            StoryElement_Trigger_InjectSpawnable.__f_m_spawnHubActorRef(self) = new VariableActor.Ref();
        }

        [Restores(INJ, "GetActor")]
        public static int Inj_GetActor(StoryElement_Trigger_InjectSpawnable self, StoryExecutor a_executor)
        {
            StoryElement_Trigger_InjectSpawnable.EType type = StoryElement_Trigger_InjectSpawnable.__f_m_type(self);
            if (type == StoryElement_Trigger_InjectSpawnable.EType.LevelRef)
                return ActorManager.Instance.GetActorWithStaticID(StoryElement_Trigger_InjectSpawnable.__f_m_spawnHubActor(self).StaticTarget);
            if (type == StoryElement_Trigger_InjectSpawnable.EType.Variable)
                return StoryElement_Trigger_InjectSpawnable.__f_m_spawnHubActorRef(self).GetValue(a_executor.Blackboard);
            throw new Exception(string.Format("Out of range {0}", type));
        }

        [Restores(INJ, "ExecuteInternal")]
        public static void Inj_ExecuteInternal(StoryElement_Trigger_InjectSpawnable self, StoryExecutor a_executor, StoryElementBase.CommonData a_data)
        {
            int hubId = self.GetActor(a_executor); // inlined natively
            ISpawnPool pool = StoryElement_Trigger_InjectSpawnable.__f_m_spawnPool(self) as ISpawnPool;
            if (pool != null && hubId != -1 && SpawnHubModule.Component.Components.TryGet(hubId, out SpawnHubModule.Component hub))
            {
                if (hub.ForcedSpawns == null)
                    hub.ForcedSpawns = new List<ChosenSpawnable>();
                pool.GetCandidates(ref hub.ForcedSpawns, 1f, null, default(CalendarTime));
                hub.Commit(true);
            }
            a_executor.CompleteElement(self, true);
        }

        // ---- StoryElement_Trigger_InjectSpawnable.SpawnParams ----
        const string INJ_P = INJ + "/SpawnParams";

        [Restores(INJ_P, ".ctor")]
        public static void InjParams_Ctor(StoryElement_Trigger_InjectSpawnable.SpawnParams self)
        {
        }

        [Restores(INJ_P, "get_ID")]
        public static UID InjParams_get_ID(StoryElement_Trigger_InjectSpawnable.SpawnParams self)
        {
            return UID.Invalid;
        }

        [Restores(INJ_P, "set_ID")]
        public static void InjParams_set_ID(StoryElement_Trigger_InjectSpawnable.SpawnParams self, UID value)
        {
        }

        [Restores(INJ_P, "get_Spawnable")]
        public static ISpawnable InjParams_get_Spawnable(StoryElement_Trigger_InjectSpawnable.SpawnParams self)
        {
            return StoryElement_Trigger_InjectSpawnable.SpawnParams.__f_m_spawnable(self) as ISpawnable;
        }

        [Restores(INJ_P, "InitSpawnedActor")]
        public static void InjParams_InitSpawnedActor(StoryElement_Trigger_InjectSpawnable.SpawnParams self, int a_spawnHubActorId, ChosenSpawnable a_spawnable, Actor a_actor)
        {
            if (!self.Schedule)
                return;
            if (!ActorSchedule.Component.Components.Has(Actor.__f_m_id(a_actor)))
                self.Schedule.AddScheduleComponent(a_actor);
            ActorSchedule.Component.InjectSchedule(Actor.__f_m_id(a_actor), self.Schedule, true);
        }

        [Restores(INJ_P, "GetCandidates")]
        public static void InjParams_GetCandidates(StoryElement_Trigger_InjectSpawnable.SpawnParams self, ref List<ChosenSpawnable> a_chosenListScratch, float a_spawnRateScale, AgendaEvent_Spawn a_event, CalendarTime a_time)
        {
        }

        [Restores(INJ_P, "EDITOR_GetAllCandidates")]
        public static void InjParams_EDITOR_GetAllCandidates(StoryElement_Trigger_InjectSpawnable.SpawnParams self, ref List<ISpawnable> a_spawnables)
        {
        }

        // ---- StoryElement_Get_ChildWithComponent ----
        const string CWC = "Core.Story.Elements.Get.StoryElement_Get_ChildWithComponent";

        [Restores(CWC, ".ctor")]
        public static void CWC_Ctor(StoryElement_Get_ChildWithComponent self)
        {
            StoryElement_Get_ChildWithComponent.__f_m_actor(self) = new VariableActor.Ref();
            StoryElement_Get_ChildWithComponent.__f_m_actorOut(self) = new VariableActor.Ref();
        }

        [Restores(CWC, "ExecuteInternal")]
        public static void CWC_ExecuteInternal(StoryElement_Get_ChildWithComponent self, StoryExecutor a_executor, StoryElementBase.CommonData a_data)
        {
            Type type = StoryElement_Get_ChildWithComponent.__f_m_type(self).Type; // get_Type inlined natively
            int actorId = StoryElement_Get_ChildWithComponent.__f_m_actor(self).GetValue(a_executor.Blackboard);
            IActorComponent component = ComponentCache.Get(type);
            if (ActorManager.Instance.TryGetActor(actorId, out Actor _) // inlined natively
                && component.TryGetInChildren(actorId, out IActorComponent _, out int childId))
            {
                a_executor.Blackboard.SetValue<int>(VariableRef.__f_m_guid(StoryElement_Get_ChildWithComponent.__f_m_actorOut(self)), childId);
            }
            else
            {
                Log.Error((object)string.Format("Unable to find child on {0} with {1}", actorId, type.GetFriendlyName()), null);
            }
            a_executor.CompleteElement(self, true);
        }

        // ---- StoryElement_Trigger_Stub ----

        [Restores(NS + "StoryElement_Trigger_Stub", ".ctor")]
        public static void Stub_Ctor(StoryElement_Trigger_Stub self)
        {
        }

        // ---- StoryElement_Trigger_SpawnItemsInStorage ----
        const string SIIS = NS + "StoryElement_Trigger_SpawnItemsInStorage";

        [Restores(SIIS, ".ctor")]
        public static void SIIS_Ctor(StoryElement_Trigger_SpawnItemsInStorage self)
        {
        }

        [Restores(SIIS, "ExecuteInternal")]
        public static void SIIS_ExecuteInternal(StoryElement_Trigger_SpawnItemsInStorage self, StoryExecutor a_executor, StoryElementBase.CommonData a_data)
        {
            int storageId = ActorManager.Instance.GetActorWithStaticID(StoryElement_Trigger_SpawnItemsInStorage.__f_m_targetStorage(self).StaticTarget);
            if (StorageModule.Component.Components.TryGet(storageId, out StorageModule.Component storage))
            {
                PositionModule.Component position = PositionModule.Component.Components.Get(storageId);
                PositionModule.Component.LevelPosition levelPosition = PositionModule.Component.__f_m_levelPosition(ref position);
                bool spawned = false;
                ItemActorType[] items = StoryElement_Trigger_SpawnItemsInStorage.__f_m_items(self);
                for (int i = 0; i < items.Length; i++)
                {
                    ItemActorType item = items[i];
                    if (!item || !storage.CanAdd(item, out StorageModule.Component.EAddStatus _, true))
                        continue;
                    Actor actor = ActorManager.Instance.CreateActorWithPosition(item, levelPosition, -1, null, "", -1, false, false, false, 0);
                    StorageModule.Component.Add(storageId, Actor.__f_m_id(actor));
                    spawned = true;
                }
                if (spawned && StoryElement_Trigger_SpawnItemsInStorage.__f_m_triggerFX(self)
                    && GlobalVariableManager.TryGet(out GlobalVars_FX fx))
                {
                    Vector3 fxPos = levelPosition.WorldPosition; // inlined natively
                    fxPos.x += 0.5f;
                    fxPos.z += 0.5f;
                    GridManager.Grid grid = GridManager.Instance.m_indexToGrid[levelPosition.Level.LevelIndex];
                    PFXHelper.TriggerAtGridPosition(fx.GenericAppearFX, grid, fxPos, true);
                }
            }
            a_executor.CompleteElement(self, true);
        }
    }
}
