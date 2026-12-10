using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Calendar.Agenda.Events;
using Core.Cinematics;
using Core.Conditions;
using Core.Debugging;
using Core.Events;
using Core.GameData;
using Core.GameEvents;
using Core.GFX;
using Core.GameEvents.Collections;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking.Messages;
using Core.Progression;
using Core.Story;
using Core.Todo;
using Core.Utils;
using UnityEngine;
using LB = Core.Progression.LeaderboardSO;
using Inst = Core.Progression.LeaderboardSO.Instance;
using Host = Core.Progression.LeaderboardSO.HostInstance;
using Client = Core.Progression.LeaderboardSO.ClientInstance;
using LBR = GGT.Recovery.States.RestoredLeaderboard;

namespace GGT.Recovery.States {
    // Host side of the town leaderboard (ISIL LeaderboardSO_NestedType_HostInstance.txt): score gain, the bracket challenge
    // (todo list -> town hall comptroller -> rewards -> next bracket) and the end-game story.
    public static class RestoredLeaderboardHost {
        const string HI = "Core.Progression.LeaderboardSO/HostInstance";

        [Restores(HI, ".ctor")]
        public static void Ctor(Host self) { }

        [Restores(HI, "OnCreatedInternal")]
        public static void OnCreatedInternal(Host self) {
            self.__base_OnCreatedInternal();
            SingletonManager<TodoManager>.Instance.OnListComplete.AddListener(self.EVENT_OnTodoComplete);
            SingletonManager<CinematicManager>.Instance.OnCinematicComplete.AddListener(self.EVENT_OnCinematicComplete);
        }

        [Restores(HI, "OnDisposeInternal")]
        public static void OnDisposeInternal(Host self) {
            self.__base_OnDisposeInternal();
            SingletonManager<TodoManager>.Instance.OnListComplete.RemoveListener(self.EVENT_OnTodoComplete);
            SingletonManager<CinematicManager>.Instance.OnCinematicComplete.RemoveListener(self.EVENT_OnCinematicComplete);
        }

        [Restores(HI, "PostSerializeInternal")]
        public static void PostSerializeInternal(Host self) => ResolveChallengeState(self);

        // A fresh / pre-challenge save: PreChallenge while brackets remain, EndGame once all are done.
        [Restores(HI, "ResolveChallengeState")]
        public static void ResolveChallengeState(Host self) {
            if (LBR.State(self) != Inst.EChallengeState.None) return;
            if (!LBR.Instance_get_IsLeaderboardComplete(self)) LBR.Instance_SetChallengeState(self, Inst.EChallengeState.PreChallenge);
            else LBR.Instance_SetChallengeState(self, Inst.EChallengeState.EndGame);
        }

        [Restores(HI, "TryGetTownHall")]
        public static bool TryGetTownHall(Host self, out Actor a_actor) {
            a_actor = null;
            if (self.Source.TownHallActorType == null) return false;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                SingletonManager<ActorManager>.Instance.GetActorsOfType(self.Source.TownHallActorType, ref actors, false);
                if (actors.Count == 0) return false;
                if (actors.Count > 1) Log.Error((object)"Found more than one Town Hall, that's a bit weird...", (Object)null);
                foreach (int actorId in actors) {
                    if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) {
                        a_actor = actor;
                        return true;
                    }
                }
                a_actor = null;
                return false;
            }
        }

        // The comptroller NPC appears at the town hall's tagged position, carrying the success dialogue.
        [Restores(HI, "SpawnComptroller")]
        public static void SpawnComptroller(Host self, Actor a_location) {
            TaggedPositionModule tagged = a_location.ActorType.GetModule<TaggedPositionModule>();
            PositionModule.Component positionC = PositionModule.Component.Components.Get(a_location.Id);
            PositionModule.Component.LevelPosition levelPosition = PositionModule.Component.__f_m_levelPosition(ref positionC);
            Actor comptroller = SingletonManager<ActorManager>.Instance.CreateChildActorWithPosition(
                self.Source.ComptrollerActorType, levelPosition.WorldPosition, new Vector3(tagged.Offset.x, 0f, tagged.Offset.y),
                levelPosition.Level, a_location.Id, null, "", -1, false, false, false);
            GlobalVars_FX.TriggerAppearFX(comptroller.Id, true);
            DialogueSO dialogue = LBR.Instance_get_CurrentBracketChallenge(self).SuccessDialogue != null
                ? LBR.Instance_get_CurrentBracketChallenge(self).SuccessDialogue
                : self.Source.SuccessDialogue;
            DialogueModule.Component dialogueC = DialogueModule.Component.Components.Get(comptroller.Id);
            dialogueC.AddDialogue(dialogue);
            dialogueC.Commit(true);
            if (self.Source.ClaimRewardsTodo != null)
                SingletonManager<TodoManager>.Instance.CreateListInstance(self.Source.ClaimRewardsTodo, 1, 1);
        }

        // Talking to the comptroller after the challenge list is complete hands out the rewards and removes him.
        [Restores(HI, "ClaimLeaderboardRewards")]
        public static void ClaimLeaderboardRewards(Host self, int a_agent, int a_owner) {
            if (LBR.State(self) != Inst.EChallengeState.ChallengeListComplete) return;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner, out Actor actor)) return;
            if (actor.ActorType != self.Source.ComptrollerActorType) return;
            FinalizeChallenge(self);
            GlobalVars_FX.TriggerAppearFX(a_owner, true);
            SingletonManager<ActorManager>.Instance.DestroyActorDeferred(a_owner);
        }

        [Restores(HI, "EVENT_OnTodoComplete")]
        public static void EVENT_OnTodoComplete(Host self, TodoList.Instance a_obj) {
            if (LBR.Instance_get_CurrentBracketChallenge(self) == null) return;
            if (a_obj.Source != LBR.Instance_get_CurrentBracketChallenge(self).ChallengeTodoList) return;
            BeginChallengeRewardSequence(self);
        }

        [Restores(HI, "BeginChallengeRewardSequence")]
        public static void BeginChallengeRewardSequence(Host self) {
            LBR.Instance_SetChallengeState(self, Inst.EChallengeState.ChallengeListComplete);
            if (!TryGetTownHall(self, out Actor townHall)) {
                FinalizeChallenge(self);
                return;
            }
            GlobalEvents.OnChallengeTodoCompleted?.Invoke(LBR.Bracket(self));
            SpawnComptroller(self, townHall);
        }

        [Restores(HI, "FinalizeChallenge")]
        public static void FinalizeChallenge(Host self) {
            GlobalEvents.OnChallengeCompleted?.Invoke(LBR.Bracket(self), LBR.Instance_get_CurrentBracketChallenge(self));
            MoveToNextBracket(self);
        }

        [Restores(HI, "BeginChallengeTodo")]
        public static void BeginChallengeTodo(Host self) {
            LeaderboardChallenge challenge = LBR.Instance_get_CurrentBracketChallenge(self);
            DialogueSO dialogue = challenge.IntroDialogue != null ? challenge.IntroDialogue : self.Source.IntroDialogue;
            TryTriggerCinematic(self, dialogue);
            TryBeginTodo(self);
        }

        [Restores(HI, "TryTriggerCinematic")]
        public static void TryTriggerCinematic(Host self, DialogueSO a_so) {
            if (a_so != null) SingletonManager<CinematicManager>.Instance.QueuePlayCinematic(a_so, null);
        }

        // The challenge's begin rewards are handed out when its intro dialogue has played to the end.
        [Restores(HI, "EVENT_OnCinematicComplete")]
        public static void EVENT_OnCinematicComplete(Host self, ICinematicSource a_cinematicSource, bool a_completed) {
            if (!a_completed) return;
            if (LBR.Instance_get_CurrentBracketChallenge(self) == null) return;
            if (!(a_cinematicSource is DialogueSO dialogue)) return;
            if (dialogue != LBR.Instance_get_CurrentBracketChallenge(self).IntroDialogue) return;
            LBR.Instance_ApplyChallengeBeginRewards(self, LBR.Instance_get_CurrentBracketChallenge(self), false);
        }

        [Restores(HI, "AddRank")]
        public static void AddRank(Host self, int a_value) {
            if (!SingletonManager<StoryManager>.Instance.IsFlagActive(self.Source.FeatureFlag)) return;
            if (LBR.Instance_get_IsLeaderboardComplete(self)) return;
            if (LBR.Instance_get_IsAtMaxScoreForBracket(self)) return;
            IncreaseRank(self, a_value, out int oldPosition, out int newPosition);
            GameEvent_Trigger.Trigger(GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_RANK_CHANGED);
            if (oldPosition == newPosition) return;
            GameEvent_Trigger.Trigger(GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_POSITION_CHANGED);
            if (LBR.State(self) != Inst.EChallengeState.PreChallenge) return;
            if (newPosition < self.Source.RanksBeforeChallengeStart) return;
            LBR.Instance_SetChallengeState(self, Inst.EChallengeState.ChallengeListActive);
            BeginChallengeTodo(self);
        }

        [Restores(HI, "IncreaseRank")]
        public static void IncreaseRank(Host self, int a_value, out int a_oldPosition, out int a_newPosition) {
            int oldScore = LBR.Score(self);
            LBR.Instance_SetBracketValues(self, a_value + oldScore, LBR.Bracket(self));
            int start = self.Source.TownsPerBracket * LBR.Bracket(self);
            int end = self.Source.TownsPerBracket - 1 + start;
            a_oldPosition = LBR.Instance_GetPositionInBracket(self, oldScore, LBR.Bracket(self), start, end);
            a_newPosition = LBR.Instance_GetPositionInBracket(self, LBR.Score(self), LBR.Bracket(self), start, end);
        }

        [Restores(HI, "MoveToNextBracket")]
        public static void MoveToNextBracket(Host self) {
            if (LBR.Instance_get_IsLeaderboardComplete(self)) return;
            LBR.Instance_SetBracketValues(self, 0, LBR.Bracket(self) + 1);
            if (!LBR.Instance_get_IsLeaderboardComplete(self)) {
                LBR.Instance_SetChallengeState(self, Inst.EChallengeState.PreChallenge);
            } else {
                LBR.Instance_SetChallengeState(self, Inst.EChallengeState.EndGame);
                TriggerEndgameStory(self);
            }
            GameEvent_Trigger.Trigger(GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_BRACKET_CHANGED);
        }

        [Restores(HI, "TriggerEndgameStory")]
        public static void TriggerEndgameStory(Host self) {
            if (self.Source.EndgameStory == null) return;
            if (SingletonManager<StoryManager>.Instance.IsComplete(self.Source.EndgameStory, null, -1)) return;
            SingletonManager<StoryManager>.Instance.Begin(self.Source.EndgameStory, null, -1);
        }

        [Restores(HI, "TryBeginTodo")]
        public static void TryBeginTodo(Host self) {
            if (LBR.Instance_get_IsLeaderboardComplete(self)) return;
            LeaderboardChallenge challenge = LBR.Brackets(self.Source)[LBR.Bracket(self)].Challenge;
            if (challenge == null) return;
            if (challenge.ChallengeTodoList == null) return;
            if (SingletonManager<TodoManager>.Instance.HasActiveInstance(challenge.ChallengeTodoList)) return;
            SingletonManager<TodoManager>.Instance.CreateListInstance(challenge.ChallengeTodoList, 1, 1);
        }

        [Restores(HI, "TryEndTodo")]
        public static void TryEndTodo(Host self) {
            LeaderboardChallenge challenge = LBR.Brackets(self.Source)[LBR.Bracket(self)].Challenge;
            if (challenge == null) return;
            if (challenge.ChallengeTodoList == null) return;
            TodoList.Instance instance = SingletonManager<TodoManager>.Instance.GetListInstance(challenge.ChallengeTodoList, 1, 1);
            if (instance != null) SingletonManager<TodoManager>.Instance.RemoveListInstance(instance);
        }

        [Restores(HI, "DEBUG_JumpPosition")]
        public static void DEBUG_JumpPosition(Host self) {
            LBR.Instance_GetPlayerPosition(self, out int bracket, out int position);
            if (position >= self.Source.TownsPerBracket) {
                MoveToNextBracket(self);
                return;
            }
            int index = bracket * self.Source.TownsPerBracket + position;
            AddRank(self, LBR.Instance_get_CumulativeData(self)[index].ThumbsUpRequired - LBR.Score(self));
        }

        [Restores(HI, "DEBUG_Reset")]
        public static void DEBUG_Reset(Host self) {
            LBR.Instance_SetBracketValues(self, 0, 0);
            GameEvent_Trigger.Trigger(GameEventTypes.GGT_GameEvents_Trigger.LEADERBOARD_RANK_CHANGED);
        }

        [Restores(HI, "DEBUG_CompleteLeaderboard")]
        public static void DEBUG_CompleteLeaderboard(Host self) {
            while (LBR.Bracket(self) < LBR.Brackets(self.Source).Length) MoveToNextBracket(self);
        }
    }

    // Online client: mirrors the host's score through LEADERBOARD_UPDATE (ISIL LeaderboardSO_NestedType_ClientInstance.txt).
    public static class RestoredLeaderboardClient {
        const string CI = "Core.Progression.LeaderboardSO/ClientInstance";

        [Restores(CI, ".ctor")]
        public static void Ctor(Client self) { }

        [Restores(CI, "OnCreatedInternal")]
        public static void OnCreatedInternal(Client self) {
            self.__base_OnCreatedInternal();
            NetworkMessage.ListenOnClient<NetworkMessage_LeaderboardUpdate>(NetworkMessage.MessageType.LEADERBOARD_UPDATE, self.EVENT_OnLeaderboardUpdate);
        }

        [Restores(CI, "OnDisposeInternal")]
        public static void OnDisposeInternal(Client self) {
            self.__base_OnDisposeInternal();
            NetworkMessage.StopListeningOnClient<NetworkMessage_LeaderboardUpdate>(NetworkMessage.MessageType.LEADERBOARD_UPDATE, self.EVENT_OnLeaderboardUpdate);
        }

        [Restores(CI, "EVENT_OnLeaderboardUpdate")]
        public static void EVENT_OnLeaderboardUpdate(Client self, NetworkMessage_LeaderboardUpdate a_data) =>
            LBR.Instance_SetBracketValues(self, a_data.ScoreInBracket, a_data.CurrentBracket);
    }

    // Sandbox mode: no ranks, fixed tourist numbers (ISIL SandboxLeaderboardSO*.txt).
    public static class RestoredLeaderboardSandbox {
        const string SS = "Core.Progression.SandboxLeaderboardSO";
        const string SI = SS + "/Instance";

        [Restores(SS, ".ctor")]
        public static void SO_Ctor(SandboxLeaderboardSO self) { }

        [Restores(SS, "CreateLeaderboardInstance")]
        public static ILeaderboardInstance SO_CreateLeaderboardInstance(SandboxLeaderboardSO self) => self.CreateInstance();

        [Restores(SI, ".ctor")]
        public static void Instance_Ctor(SandboxLeaderboardSO.Instance self) { }

        [Restores(SI, "OnCreatedInternal")]
        public static void Instance_OnCreatedInternal(SandboxLeaderboardSO.Instance self) { }

        [Restores(SI, "OnDisposeInternal")]
        public static void Instance_OnDisposeInternal(SandboxLeaderboardSO.Instance self) { }

        [Restores(SI, "get_ChallengeIsAvailableButNotScheduled")]
        public static bool Instance_get_ChallengeIsAvailableButNotScheduled(SandboxLeaderboardSO.Instance self) => false;

        [Restores(SI, "get_GlobalScore")]
        public static int Instance_get_GlobalScore(SandboxLeaderboardSO.Instance self) => 0;

        [Restores(SI, "get_Rank")]
        public static int Instance_get_Rank(SandboxLeaderboardSO.Instance self) => 0;

        [Restores(SI, "GetTouristsPerSpawn")]
        public static int Instance_GetTouristsPerSpawn(SandboxLeaderboardSO.Instance self) => self.Source.TouristsPerSpawn;

        [Restores(SI, "GetEGO")]
        public static int Instance_GetEGO(SandboxLeaderboardSO.Instance self, float a_range) =>
            Mathf.CeilToInt(Mathf.Lerp(0f, self.Source.MaxEgoPerTourist, a_range));
    }

    // Story condition "leaderboard finished" (ISIL Condition_IsLeaderboardComplete.txt).
    public static class RestoredLeaderboardCondition {
        const string CO = "Core.Progression.Condition_IsLeaderboardComplete";

        [Restores(CO, ".ctor")]
        public static void Ctor(Condition_IsLeaderboardComplete self) { }

        // True without a town leaderboard (sandbox); optionally also requires the end-game story to be complete.
        [Restores(CO, "EvaluateInternal")]
        public static bool EvaluateInternal(Condition_IsLeaderboardComplete self, ConditionElement.StateData a_stateData) {
            if (!(SingletonManager<GameDataManager>.Instance.Leaderboard is Inst leaderboard)) return true;
            if (Condition_IsLeaderboardComplete.__f_m_checkLeaderboardStory(self)
                && !SingletonManager<StoryManager>.Instance.IsComplete(leaderboard.Source.EndgameStory, null, -1))
                return false;
            return LBR.Instance_get_IsLeaderboardComplete(leaderboard);
        }
    }
}
