using System;
using Core.Actors;
using Core.Events;
using Core.GameData;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.GameLogic.Variables.Types;
using Core.Managers;
using Core.Progression;
using Core.Story;
using Core.Story.Elements.Conditions;
using Core.Utils;

namespace GGT.Recovery.States
{
    // Native evidence: Recovery/isil-annotated/StoryElement_Condition_{WaitForStub,GameEvent,BuildProp,
    // LeaderboardBracketComplete,CaptureConstructedActor,CaptureCreatedActor}*.txt.
    // Story condition elements that listen for one event and complete their instance data through StoryManager.
    public static class RestoredStoryCondA
    {
        const string NS = "Core.Story.Elements.Conditions.";

        // ---- WaitForStub ----
        const string STUB = NS + "StoryElement_Condition_WaitForStub";

        [Restores(STUB, "IsComplete")]
        public static bool Stub_IsComplete(StoryElement_Condition_WaitForStub self, StoryExecutor a_executor, StoryElement_Condition_WaitForStub.ElementData a_data)
        {
            return false;
        }

        [Restores(STUB, ".ctor")]
        public static void Stub_Ctor(StoryElement_Condition_WaitForStub self) { }

        [Restores(STUB + "/ElementData", "StartListenInternal")]
        public static void StubData_StartListenInternal(StoryElement_Condition_WaitForStub.ElementData self) { }

        [Restores(STUB + "/ElementData", "StopListenInternal")]
        public static void StubData_StopListenInternal(StoryElement_Condition_WaitForStub.ElementData self) { }

        [Restores(STUB + "/ElementData", ".ctor")]
        public static void StubData_Ctor(StoryElement_Condition_WaitForStub.ElementData self) { }

        // ---- GameEvent ----
        const string GE = NS + "StoryElement_Condition_GameEvent";

        [Restores(GE, "ExecuteInternal")]
        public static void GameEvent_ExecuteInternal(StoryElement_Condition_GameEvent self, StoryExecutor a_executor, StoryElement_Condition_GameEvent.ElementData a_data)
        {
            // ElementData.Listen inlined natively
            a_data.Listen(a_executor, self);
        }

        [Restores(GE, "CleanInternal")]
        public static void GameEvent_CleanInternal(StoryElement_Condition_GameEvent self, StoryExecutor a_executor, StoryElement_Condition_GameEvent.ElementData a_data)
        {
            // ElementData.StopListen inlined natively
            a_data.StopListen();
        }

        [Restores(GE, ".ctor")]
        public static void GameEvent_Ctor(StoryElement_Condition_GameEvent self) { }

        [Restores(GE + "/ElementData", "Listen")]
        public static void GameEventData_Listen(StoryElement_Condition_GameEvent.ElementData self, StoryExecutor a_executor, StoryElement_Condition_GameEvent a_source)
        {
            StoryElement_Condition_GameEvent.ElementData.__f_m_isListening(self) = true;
            StoryElement_Condition_GameEvent.ElementData.__f_m_source(self) = a_source;
            StoryElement_Condition_GameEvent.ElementData.__f_m_executor(self) = a_executor;
            GameEventManager manager = SingletonManager<GameEventManager>.Instance;
            // GameEventRef.Event and GameEventManager.AddEventListener(Ref, CommonDelegate) inlined natively
            manager.AddEventListener(GameEventRef.__f_m_event(ref StoryElement_Condition_GameEvent.__f_m_gameEvent(a_source)), new GameEventManager.CommonDelegate(self.OnEvent));
        }

        [Restores(GE + "/ElementData", "OnEvent")]
        public static void GameEventData_OnEvent(StoryElement_Condition_GameEvent.ElementData self, UID a_eventId, IGameEvent a_data)
        {
            ILogicEvent logicEvent = GameEventRef.__f_m_gameEvent(ref StoryElement_Condition_GameEvent.__f_m_gameEvent(StoryElement_Condition_GameEvent.ElementData.__f_m_source(self)));
            if (logicEvent.IsValid(a_data, StoryElement_Condition_GameEvent.ElementData.__f_m_executor(self).Blackboard))
                SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(GE + "/ElementData", "StopListen")]
        public static void GameEventData_StopListen(StoryElement_Condition_GameEvent.ElementData self)
        {
            if (!StoryElement_Condition_GameEvent.ElementData.__f_m_isListening(self)) return;
            GameEventManager manager = SingletonManager<GameEventManager>.Instance;
            manager.RemoveEventListener(GameEventRef.__f_m_event(ref StoryElement_Condition_GameEvent.__f_m_gameEvent(StoryElement_Condition_GameEvent.ElementData.__f_m_source(self))), new GameEventManager.CommonDelegate(self.OnEvent));
        }

        [Restores(GE + "/ElementData", ".ctor")]
        public static void GameEventData_Ctor(StoryElement_Condition_GameEvent.ElementData self) { }

        // ---- BuildProp ----
        const string BP = NS + "StoryElement_Condition_BuildProp";

        [Restores(BP, "ExecuteInternal")]
        public static void BuildProp_ExecuteInternal(StoryElement_Condition_BuildProp self, StoryExecutor a_executor, StoryElement_Condition_BuildProp.ElementData a_data)
        {
            if (StoryElement_Condition_BuildProp.__f_m_checkExistingActors(self) && SingletonManager<ActorManager>.Instance.HasActorOfType(StoryElement_Condition_BuildProp.__f_m_target(self)))
            {
                a_executor.CompleteElement(self, true);
                return;
            }
            a_data.Listen(self, a_executor);
        }

        [Restores(BP, "CleanInternal")]
        public static void BuildProp_CleanInternal(StoryElement_Condition_BuildProp self, StoryExecutor a_executor, StoryElement_Condition_BuildProp.ElementData a_data)
        {
            // ElementData.StopListen inlined natively
            a_data.StopListen();
        }

        [Restores(BP, ".ctor")]
        public static void BuildProp_Ctor(StoryElement_Condition_BuildProp self)
        {
            StoryElement_Condition_BuildProp.__f_m_actorOut(self) = new VariableActor.Ref();
        }

        [Restores(BP + "/ElementData", "Listen")]
        public static void BuildPropData_Listen(StoryElement_Condition_BuildProp.ElementData self, StoryElement_Condition_BuildProp a_source, StoryExecutor a_executor)
        {
            self.Source = a_source;
            StoryElement_Condition_BuildProp.ElementData.__f_m_executor(self) = a_executor;
            SingletonManager<ActorManager>.Instance.OnActorCreated.AddListener(new Action<Actor>(self.HandleOnActorCreated));
            self.IsListening = true;
        }

        [Restores(BP + "/ElementData", "StopListen")]
        public static void BuildPropData_StopListen(StoryElement_Condition_BuildProp.ElementData self)
        {
            if (!self.IsListening) return;
            SingletonManager<ActorManager>.Instance.OnActorCreated.RemoveListener(new Action<Actor>(self.HandleOnActorCreated));
            self.IsListening = false;
        }

        [Restores(BP + "/ElementData", "HandleOnActorCreated")]
        public static void BuildPropData_HandleOnActorCreated(StoryElement_Condition_BuildProp.ElementData self, Actor a_obj)
        {
            if (Actor.__f_m_actorType(a_obj) != StoryElement_Condition_BuildProp.__f_m_target(self.Source)) return;
            StoryElement_Condition_BuildProp.ElementData.__f_m_executor(self).Blackboard.SetValue<int>(StoryElement_Condition_BuildProp.__f_m_actorOut(self.Source), Actor.__f_m_id(a_obj));
            SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(BP + "/ElementData", ".ctor")]
        public static void BuildPropData_Ctor(StoryElement_Condition_BuildProp.ElementData self) { }

        // ---- LeaderboardBracketComplete ----
        const string LB = NS + "StoryElement_Condition_LeaderboardBracketComplete";

        [Restores(LB, "get_ElementEditorDescription")]
        public static string Leaderboard_get_ElementEditorDescription(StoryElement_Condition_LeaderboardBracketComplete self)
        {
            return string.Format("Leaderboard Bracket {0} Complete", StoryElement_Condition_LeaderboardBracketComplete.__f_m_leaderboardBracket(self));
        }

        [Restores(LB, "ExecuteInternal")]
        public static void Leaderboard_ExecuteInternal(StoryElement_Condition_LeaderboardBracketComplete self, StoryExecutor a_executor, StoryElement_Condition_LeaderboardBracketComplete.ElementData a_data)
        {
            if (self.Check(a_executor))
            {
                a_executor.CompleteElement(self, true);
                return;
            }
            // ElementData.Listen inlined natively
            a_data.Listen(a_executor, self);
        }

        [Restores(LB, "Check")]
        public static bool Leaderboard_Check(StoryElement_Condition_LeaderboardBracketComplete self, StoryExecutor a_executor)
        {
            if (!(SingletonManager<GameDataManager>.Instance.m_leaderboard is LeaderboardSO.Instance leaderboard))
                throw new Exception("StoryElement_Condition_LeaderboarBracketComplete requires LeaderboardSO.Instance");
            return LeaderboardSO.Instance.__f_m_currentBracket(leaderboard) > StoryElement_Condition_LeaderboardBracketComplete.__f_m_leaderboardBracket(self);
        }

        [Restores(LB, "CleanInternal")]
        public static void Leaderboard_CleanInternal(StoryElement_Condition_LeaderboardBracketComplete self, StoryExecutor a_executor, StoryElement_Condition_LeaderboardBracketComplete.ElementData a_data)
        {
            // ElementData.StopListen inlined natively
            a_data.StopListen();
        }

        [Restores(LB, ".ctor")]
        public static void Leaderboard_Ctor(StoryElement_Condition_LeaderboardBracketComplete self) { }

        [Restores(LB + "/ElementData", "Listen")]
        public static void LeaderboardData_Listen(StoryElement_Condition_LeaderboardBracketComplete.ElementData self, StoryExecutor a_executor, StoryElement_Condition_LeaderboardBracketComplete a_source)
        {
            self.Source = a_source;
            self.Executor = a_executor;
            self.IsListening = true;
            // AddEventListener<TCollection, TEvent, TEnum> inlined natively (enum name, then the string overload)
            string id = GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_BRACKET_CHANGED.ToString();
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_Trigger, GameEvent_Trigger>(
                id, new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.EVENT_OnTrigger));
        }

        [Restores(LB + "/ElementData", "StopListen")]
        public static void LeaderboardData_StopListen(StoryElement_Condition_LeaderboardBracketComplete.ElementData self)
        {
            if (!self.IsListening) return;
            string id = GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_BRACKET_CHANGED.ToString();
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_Trigger, GameEvent_Trigger>(
                id, new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.EVENT_OnTrigger));
            self.IsListening = false;
        }

        [Restores(LB + "/ElementData", "EVENT_OnTrigger")]
        public static void LeaderboardData_EVENT_OnTrigger(StoryElement_Condition_LeaderboardBracketComplete.ElementData self, UID a_eventid, GameEvent_Trigger a_data)
        {
            if (self.Source.Check(self.Executor))
                SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(LB + "/ElementData", ".ctor")]
        public static void LeaderboardData_Ctor(StoryElement_Condition_LeaderboardBracketComplete.ElementData self) { }

        // ---- CaptureConstructedActor ----
        const string CCA = NS + "StoryElement_Condition_CaptureConstructedActor";

        [Restores(CCA, "ExecuteInternal")]
        public static void CaptureConstructed_ExecuteInternal(StoryElement_Condition_CaptureConstructedActor self, StoryExecutor a_executor, StoryElement_Condition_CaptureConstructedActor.ElementData a_data)
        {
            // ElementData.Listen inlined natively
            a_data.Listen(self, a_executor);
        }

        [Restores(CCA, "CleanInternal")]
        public static void CaptureConstructed_CleanInternal(StoryElement_Condition_CaptureConstructedActor self, StoryExecutor a_executor, StoryElement_Condition_CaptureConstructedActor.ElementData a_data)
        {
            // ElementData.StopListen inlined natively
            a_data.StopListen();
        }

        [Restores(CCA, ".ctor")]
        public static void CaptureConstructed_Ctor(StoryElement_Condition_CaptureConstructedActor self)
        {
            StoryElement_Condition_CaptureConstructedActor.__f_m_constructionActor(self) = new VariableActor.Ref();
            StoryElement_Condition_CaptureConstructedActor.__f_m_actorOut(self) = new VariableActor.Ref();
        }

        [Restores(CCA + "/ElementData", "Listen")]
        public static void CaptureConstructedData_Listen(StoryElement_Condition_CaptureConstructedActor.ElementData self, StoryElement_Condition_CaptureConstructedActor a_source, StoryExecutor a_executor)
        {
            StoryElement_Condition_CaptureConstructedActor.ElementData.__f_m_isListening(self) = true;
            StoryElement_Condition_CaptureConstructedActor.ElementData.__f_m_source(self) = a_source;
            StoryElement_Condition_CaptureConstructedActor.ElementData.__f_m_executor(self) = a_executor;
            GlobalEvents.OnConstructionComplete.AddListener(new Action<int, int>(self.OnEvent));
        }

        [Restores(CCA + "/ElementData", "OnEvent")]
        public static void CaptureConstructedData_OnEvent(StoryElement_Condition_CaptureConstructedActor.ElementData self, int a_constructionActorId, int a_constructedActorId)
        {
            if (a_constructionActorId != StoryElement_Condition_CaptureConstructedActor.__f_m_constructionActor(StoryElement_Condition_CaptureConstructedActor.ElementData.__f_m_source(self)).GetValue(StoryElement_Condition_CaptureConstructedActor.ElementData.__f_m_executor(self).Blackboard)) return;
            StoryElement_Condition_CaptureConstructedActor.ElementData.__f_m_executor(self).Blackboard.SetValue<int>(StoryElement_Condition_CaptureConstructedActor.__f_m_actorOut(StoryElement_Condition_CaptureConstructedActor.ElementData.__f_m_source(self)), a_constructedActorId);
            SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(CCA + "/ElementData", "StopListen")]
        public static void CaptureConstructedData_StopListen(StoryElement_Condition_CaptureConstructedActor.ElementData self)
        {
            if (!StoryElement_Condition_CaptureConstructedActor.ElementData.__f_m_isListening(self)) return;
            GlobalEvents.OnConstructionComplete.RemoveListener(new Action<int, int>(self.OnEvent));
        }

        [Restores(CCA + "/ElementData", ".ctor")]
        public static void CaptureConstructedData_Ctor(StoryElement_Condition_CaptureConstructedActor.ElementData self) { }

        // ---- CaptureCreatedActor ----
        const string CRA = NS + "StoryElement_Condition_CaptureCreatedActor";

        [Restores(CRA, "ExecuteInternal")]
        public static void CaptureCreated_ExecuteInternal(StoryElement_Condition_CaptureCreatedActor self, StoryExecutor a_executor, StoryElement_Condition_CaptureCreatedActor.ElementData a_data)
        {
            a_data.Listen(self, a_executor);
        }

        [Restores(CRA, "CleanInternal")]
        public static void CaptureCreated_CleanInternal(StoryElement_Condition_CaptureCreatedActor self, StoryExecutor a_executor, StoryElement_Condition_CaptureCreatedActor.ElementData a_data)
        {
            // ElementData.StopListen inlined natively
            a_data.StopListen();
        }

        [Restores(CRA, ".ctor")]
        public static void CaptureCreated_Ctor(StoryElement_Condition_CaptureCreatedActor self)
        {
            StoryElement_Condition_CaptureCreatedActor.__f_m_actorOut(self) = new VariableActor.Ref();
        }

        [Restores(CRA + "/ElementData", "Listen")]
        public static void CaptureCreatedData_Listen(StoryElement_Condition_CaptureCreatedActor.ElementData self, StoryElement_Condition_CaptureCreatedActor a_source, StoryExecutor a_executor)
        {
            StoryElement_Condition_CaptureCreatedActor.ElementData.__f_m_isListening(self) = true;
            StoryElement_Condition_CaptureCreatedActor.ElementData.__f_m_source(self) = a_source;
            StoryElement_Condition_CaptureCreatedActor.ElementData.__f_m_executor(self) = a_executor;
            SingletonManager<ActorManager>.Instance.OnActorCreated.AddListener(new Action<Actor>(self.OnEvent));
        }

        [Restores(CRA + "/ElementData", "OnEvent")]
        public static void CaptureCreatedData_OnEvent(StoryElement_Condition_CaptureCreatedActor.ElementData self, Actor a_actor)
        {
            if (Actor.__f_m_actorType(a_actor) != StoryElement_Condition_CaptureCreatedActor.__f_m_actorType(StoryElement_Condition_CaptureCreatedActor.ElementData.__f_m_source(self))) return;
            StoryElement_Condition_CaptureCreatedActor.ElementData.__f_m_executor(self).Blackboard.SetValue<int>(StoryElement_Condition_CaptureCreatedActor.__f_m_actorOut(StoryElement_Condition_CaptureCreatedActor.ElementData.__f_m_source(self)), Actor.__f_m_id(a_actor));
            SingletonManager<StoryManager>.Instance.CompleteElement(self);
        }

        [Restores(CRA + "/ElementData", "StopListen")]
        public static void CaptureCreatedData_StopListen(StoryElement_Condition_CaptureCreatedActor.ElementData self)
        {
            if (!StoryElement_Condition_CaptureCreatedActor.ElementData.__f_m_isListening(self)) return;
            SingletonManager<ActorManager>.Instance.OnActorCreated.RemoveListener(new Action<Actor>(self.OnEvent));
        }

        [Restores(CRA + "/ElementData", ".ctor")]
        public static void CaptureCreatedData_Ctor(StoryElement_Condition_CaptureCreatedActor.ElementData self) { }
    }
}
