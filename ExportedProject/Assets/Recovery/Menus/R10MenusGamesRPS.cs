// Round 10 (menusgames area): Core.UI.Menus.RPS.* (rock / paper / scissors action stage), restored from native code
// (ISIL + objdump of GameAssembly.dll).
using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.ActionStage;
using Core.Actors.Modules;
using Core.Commands;
using Core.GameLogic;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking.Messages;
using Core.Player;
using Core.Serialization;
using Core.UI;
using Core.UI.Menus.RPS;
using Core.Utils;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using EState = Core.UI.UIBehaviour.EState;
using TState = Core.UI.UIBehaviour.ETransitioningState;
using StageC = Core.Actors.ActionStage.ActionStageActorType.Component;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;
using EMode = Core.UI.Menus.RPS.UIMenu_RPS.EMode;

namespace GGT.Recovery.Menus
{
    public static class R10MenusGamesRPS
    {
        const string HELPER = "Core.UI.Menus.RPS.RPSHelper";
        const string RESULT = "Core.UI.Menus.RPS.UIVisual_RPSResult";
        const string CHOICE = "Core.UI.Menus.RPS.UIVisual_RPSChoice";
        const string MENU = "Core.UI.Menus.RPS.UIMenu_RPS";
        const string LEUI = "Core.UI.Menus.RPS.LogicElement_RPSUI";
        const string LERES = "Core.UI.Menus.RPS.LogicElement_RPSResults";
        const string LERESSD = "Core.UI.Menus.RPS.LogicElement_RPSResults/LogicStateData";
        const string MSG = "Core.UI.Menus.RPS.NetworkMessage_RPSBegin";

        // Performer int-variable keys (RPSValues.CHOICE / RESULT).
        const int KEY_CHOICE = 0;
        const int KEY_RESULT = 1;

        // ------------------------------------------------------------------ RPSHelper

        // 1 = A beats B, -1 = B beats A, 0 = same.
        [Restores(HELPER, "Compare")]
        public static int Helper_Compare(ERPSChoice a_choiceA, ERPSChoice a_choiceB)
        {
            switch (a_choiceA)
            {
                case ERPSChoice.Rock:
                    switch (a_choiceB)
                    {
                        case ERPSChoice.Rock: return 0;
                        case ERPSChoice.Paper: return -1;
                        case ERPSChoice.Scissors: return 1;
                        default: throw new ArgumentOutOfRangeException("a_choiceB", a_choiceB, null);
                    }
                case ERPSChoice.Paper:
                    switch (a_choiceB)
                    {
                        case ERPSChoice.Rock: return 1;
                        case ERPSChoice.Paper: return 0;
                        case ERPSChoice.Scissors: return -1;
                        default: throw new ArgumentOutOfRangeException("a_choiceB", a_choiceB, null);
                    }
                case ERPSChoice.Scissors:
                    switch (a_choiceB)
                    {
                        case ERPSChoice.Rock: return -1;
                        case ERPSChoice.Paper: return 1;
                        case ERPSChoice.Scissors: return 0;
                        default: throw new ArgumentOutOfRangeException("a_choiceB", a_choiceB, null);
                    }
                default: throw new ArgumentOutOfRangeException("a_choiceA", a_choiceA, null);
            }
        }

        // Scores each of the three choices against the set of choices actually played; the indices (into a_choices) of
        // every entry whose choice did not score negative go to a_results.
        [Restores(HELPER, "Play")]
        public static void Helper_Play(List<ERPSChoice> a_choices, ref List<int> a_results)
        {
            a_results.Clear();
            using (ThreadSafeHashSetPool<ERPSChoice>.Get(out HashSet<ERPSChoice> played))
            {
                foreach (ERPSChoice choice in a_choices) played.Add(choice);
                List<int> scores = new List<int>();
                for (int i = 0; i < 3; i++)
                {
                    int score = 0;
                    foreach (ERPSChoice other in played) score += RPSHelper.Compare((ERPSChoice)i, other);
                    scores.Add(score);
                }
                for (int i = 0; i < a_choices.Count; i++)
                {
                    if (scores[(int)a_choices[i]] >= 0) a_results.Add(i);
                }
            }
        }

        // ------------------------------------------------------------------ UIVisual_RPSResult

        [Restores(RESULT, "OnTakenFromPoolInternal")]
        public static void Result_OnTakenFromPoolInternal(UIVisual_RPSResult self)
        {
            self.m_resultsContainer.SetActive(false);
        }

        [Restores(RESULT, "Play")]
        public static void Result_Play(UIVisual_RPSResult self, ERPSResult a_result)
        {
            if (a_result == ERPSResult.Eliminated) return;
            self.m_triggered = true;
            self.m_resultsContainer.SetActive(true);
            StageC stageC = StageC.Components.Get(self.StageId);
            ActionStageHelper.TryGetPerformer(ref stageC, self.PerformerId, out ActionStagePerformer performer);
            int choice = performer.Get(KEY_CHOICE, 0); // approx: inlined ActionStagePerformer.Get
            if (a_result == ERPSResult.Lose)
            {
                switch ((ERPSChoice)choice)
                {
                    case ERPSChoice.Rock: self.m_vsAnimator.clip = self.m_PvR; break;
                    case ERPSChoice.Paper: self.m_vsAnimator.clip = self.m_SvP; break;
                    case ERPSChoice.Scissors: self.m_vsAnimator.clip = self.m_RvS; break;
                    default: throw new ArgumentOutOfRangeException();
                }
                self.m_vsAnimator.Play();
                self.m_eliminatedIcon.SetActive(true);
                return;
            }
            if (a_result != ERPSResult.Win && a_result != ERPSResult.Draw) return;
            self.m_dynamicImage.sprite = self.GetSprite((ERPSChoice)choice); // approx: inlined GetSprite
            if (a_result == ERPSResult.Win) self.m_vsAnimator.clip = self.m_winClip;
            else if (a_result == ERPSResult.Draw) self.m_vsAnimator.clip = self.m_drawClip;
            self.m_vsAnimator.Play();
        }

        [Restores(RESULT, "GetSprite")]
        public static Sprite Result_GetSprite(UIVisual_RPSResult self, ERPSChoice a_choice)
        {
            switch (a_choice)
            {
                case ERPSChoice.Rock: return self.m_rockSprite;
                case ERPSChoice.Paper: return self.m_paperSprite;
                case ERPSChoice.Scissors: return self.m_scissorSprite;
                default: throw new ArgumentOutOfRangeException("a_choice", a_choice, null);
            }
        }

        [Restores(RESULT, "Set")]
        public static void Result_Set(UIVisual_RPSResult self, int a_stageId, int a_performerId)
        {
            self.StageId = a_stageId;
            self.PerformerId = a_performerId;
            self.m_eliminatedIcon.SetActive(false);
        }

        [Restores(RESULT, "BeginChoice")]
        public static void Result_BeginChoice(UIVisual_RPSResult self)
        {
            self.m_resultsContainer.SetActive(false);
            self.m_thinkContainer.Activate(true);
        }

        [Restores(RESULT, "EndChoice")]
        public static void Result_EndChoice(UIVisual_RPSResult self)
        {
            self.m_thinkContainer.Deactivate(true);
        }

        // Hides the result once its animation stopped; follows the performer one unit above its world position.
        [Restores(RESULT, "DoLateUpdateInternal")]
        public static void Result_DoLateUpdateInternal(UIVisual_RPSResult self, float a_deltaTime)
        {
            if (self.m_triggered && !self.m_vsAnimator.isPlaying) self.m_resultsContainer.SetActive(false);
            if (self.PerformerId <= 0) return;
            PositionModule.Component posC = PositionModule.Component.Components.Get(self.PerformerId);
            Vector3 world = posC.UnityWorldPosition + new Vector3(0f, 1f, 0f);
            self.TryGetVisualToScreenPoint(world, out Vector2 screen);
            self.RectTransform.position = new Vector3(screen.x, screen.y, 0f);
        }

        // ------------------------------------------------------------------ UIVisual_RPSChoice

        [Restores(CHOICE, ".ctor")]
        public static void Choice_Ctor(UIVisual_RPSChoice self)
        {
            self.OnChoiceMade = new Callback<UIVisual_RPSChoice>();
        }

        [Restores(CHOICE, "OnActivateAction")]
        public static void Choice_OnActivateAction(UIVisual_RPSChoice self)
        {
            self.gameObject.SetActive(true);
            self.Group.alpha = 0f;
            self.RectTransform.anchoredPosition = new Vector2(0f, self.m_startPosition);
            self.m_sequence = DOTween.Sequence(self);
            self.m_sequence.Insert(self.m_delay, self.Group.DOFade(1f, 0.3f)); // approx: inlined TweenSettingsExtensions.Insert
            self.m_sequence.Insert(self.m_delay, self.RectTransform.DOAnchorPosY(0f, 0.3f, false)); // approx: inlined TweenSettingsExtensions.Insert
            self.m_sequence.OnComplete(new TweenCallback(self.OnActivateComplete)); // approx: inlined TweenSettingsExtensions.OnComplete
        }

        [Restores(CHOICE, "OnDeactivateInternal")]
        public static void Choice_OnDeactivateInternal(UIVisual_RPSChoice self, bool a_saveDesiredState)
        {
            // UIVisualBase.OnDeactivateInternal, inlined in native.
            if (a_saveDesiredState && self.m_desiredActiveState != EState.None) self.m_desiredActiveState = EState.False;
            if (self.m_sequence != null)
            {
                self.m_sequence.Kill(false);
                self.m_sequence = null;
            }
        }

        [Restores(CHOICE, "OnDeactivateAction")]
        public static void Choice_OnDeactivateAction(UIVisual_RPSChoice self)
        {
            self.m_sequence = DOTween.Sequence(self);
            self.m_sequence.Insert(0f, self.Group.DOFade(0f, 0.3f)); // approx: inlined TweenSettingsExtensions.Insert
            self.m_sequence.Insert(0f, self.RectTransform.DOAnchorPosY(self.m_startPosition * -1f, 0.3f, false)); // approx: inlined TweenSettingsExtensions.Insert
            self.m_sequence.OnComplete(new TweenCallback(self.DeactivateComplete)); // approx: inlined TweenSettingsExtensions.OnComplete
        }

        [Restores(CHOICE, "DeactivateComplete")]
        public static void Choice_DeactivateComplete(UIVisual_RPSChoice self)
        {
            self.gameObject.SetActive(false);
            self.m_active = TState.False;
        }

        [Restores(CHOICE, "OnActivateInternal")]
        public static void Choice_OnActivateInternal(UIVisual_RPSChoice self, bool a_saveDesiredState)
        {
            // UIVisualBase.OnActivateInternal, inlined in native.
            if (a_saveDesiredState) self.m_desiredActiveState = EState.True;
            Sprite sprite;
            switch (self.Choice)
            {
                case ERPSChoice.Rock: sprite = self.m_rock; break;
                case ERPSChoice.Paper: sprite = self.m_paper; break;
                case ERPSChoice.Scissors: sprite = self.m_scissors; break;
                default: throw new ArgumentOutOfRangeException();
            }
            self.m_image.sprite = sprite;
        }

        [Restores(CHOICE, "EVENT_OnPrompt")]
        public static void Choice_EVENT_OnPrompt(UIVisual_RPSChoice self)
        {
            if (self.m_active != TState.True) return;
            self.OnChoiceMade.Invoke(self);
        }

        // ------------------------------------------------------------------ UIMenu_RPS

        [Restores(MENU, ".ctor")]
        public static void Menu_Ctor(UIMenu_RPS self)
        {
            self.m_rpsResults = new List<UIVisual_RPSResult>();
            self.BindTarget = -1; // UIMenu_ActorBind field initialiser, inlined into this ctor natively
        }

        [Restores(MENU, "get_CanPause")]
        public static bool Menu_get_CanPause(UIMenu_RPS self) => false;

        [Restores(MENU, "AddBinds")]
        public static void Menu_AddBinds(UIMenu_RPS self)
        {
            PlayerInputActions actions = self.OwnerPlayer.m_actions;
            InputActionMap map = self.m_actionMap.Map;
            actions.EnableMap(map.id); // approx: inlined InputActionMap.id (GenerateId when empty, new Guid(m_Id))
            SingletonManager<ActorManager>.Instance.m_components.Events.AddEventListener<StageC>(self.BindTarget, new EventDelegate(self.EVENT_OnChange));
            self.InitPerformers();
        }

        [Restores(MENU, "RemoveBinds")]
        public static void Menu_RemoveBinds(UIMenu_RPS self)
        {
            PlayerInputActions actions = self.OwnerPlayer.m_actions;
            InputActionMap map = self.m_actionMap.Map;
            actions.DisableMap(map.id); // approx: inlined InputActionMap.id (GenerateId when empty, new Guid(m_Id))
            SingletonManager<ActorManager>.Instance.m_components.Events.RemoveEventListener<StageC>(self.BindTarget, new EventDelegate(self.EVENT_OnChange));
        }

        [Restores(MENU, "OnDeactivateInternal")]
        public static void Menu_OnDeactivateInternal(UIMenu_RPS self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.ReturnAllChildren(self.m_rpsResultPrefab, ref self.m_rpsResults);
            self.ExitMode();
        }

        // While choosing, the choice panel follows the owner one unit above its world position.
        [Restores(MENU, "DoLateUpdateInternal")]
        public static void Menu_DoLateUpdateInternal(UIMenu_RPS self, float a_deltaTime)
        {
            self.__base_DoLateUpdateInternal(a_deltaTime);
            if (self.m_mode != EMode.Choice && self.m_mode != EMode.Choice_Wait) return;
            PositionModule.Component posC = PositionModule.Component.Components.Get(self.OwnerActorId);
            Vector3 world = posC.UnityWorldPosition + new Vector3(0f, 1f, 0f);
            self.TryGetVisualToScreenPoint(world, out Vector2 screen);
            self.m_choiceVisual.RectTransform.position = new Vector3(screen.x, screen.y, 0f);
        }

        [Restores(MENU, "InitPerformers")]
        public static void Menu_InitPerformers(UIMenu_RPS self)
        {
            if (!StageC.Components.TryGet(self.BindTarget, out StageC stageC))
                throw new Exception("Oh dear, RPS menu triggered without a stage");
            foreach (ActionStagePerformer performer in stageC.Performers)
            {
                UIVisual_RPSResult result = self.CreatePooledChild(self.m_rpsResultPrefab, (Transform)self.m_resultVisual.RectTransform);
                result.Set(stageC.ActorId, performer.ActorId); // approx: inlined UIVisual_RPSResult.Set
                self.m_rpsResults.Add(result);
            }
        }

        [Restores(MENU, "EVENT_OnChange")]
        public static void Menu_EVENT_OnChange(UIMenu_RPS self, int a_actorId)
        {
            switch (self.m_mode)
            {
                case EMode.NONE:
                case EMode.Result:
                case EMode.Exit:
                    return;
                case EMode.Choice:
                case EMode.Choice_Wait:
                    self.RefreshChoiceVisuals();
                    return;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(MENU, "EnterMode")]
        public static void Menu_EnterMode(UIMenu_RPS self, EMode a_mode)
        {
            if (!self.CanTransitionTo(a_mode)) return; // approx: inlined CanTransitionTo
            self.ExitMode();
            self.m_mode = a_mode;
            switch (a_mode)
            {
                case EMode.NONE: return;
                case EMode.Choice: self.Choices_Begin(); return;
                case EMode.Choice_Wait: return;
                case EMode.Result: self.Results_Begin(); return;
                case EMode.Exit: self.m_exitVisual.Activate(true); return; // Exit_Begin, inlined in native
                default: throw new ArgumentOutOfRangeException("a_mode", a_mode, null);
            }
        }

        [Restores(MENU, "ExitMode")]
        public static void Menu_ExitMode(UIMenu_RPS self)
        {
            switch (self.m_mode)
            {
                case EMode.NONE: return;
                case EMode.Choice:
                    self.Choices_End(); // approx: inlined Choices_End (same statements, same order)
                    return;
                case EMode.Choice_Wait:
                case EMode.Result:
                    return;
                case EMode.Exit: self.m_exitVisual.Deactivate(true); return; // Exit_End, inlined in native
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(MENU, "CanTransitionTo")]
        public static bool Menu_CanTransitionTo(UIMenu_RPS self, EMode a_toMode)
        {
            if (a_toMode == self.m_mode) return false;
            switch (a_toMode)
            {
                case EMode.NONE: return true;
                case EMode.Choice: return self.m_mode == EMode.NONE || self.m_mode == EMode.Result;
                case EMode.Choice_Wait: return self.m_mode == EMode.Choice;
                case EMode.Result: return self.m_mode == EMode.Choice_Wait;
                case EMode.Exit: return self.m_mode == EMode.Result;
                default: throw new ArgumentOutOfRangeException("a_toMode", a_toMode, null);
            }
        }

        [Restores(MENU, "Exit_Begin")]
        public static void Menu_Exit_Begin(UIMenu_RPS self) => self.m_exitVisual.Activate(true);

        [Restores(MENU, "Exit_End")]
        public static void Menu_Exit_End(UIMenu_RPS self) => self.m_exitVisual.Deactivate(true);

        [Restores(MENU, "Results_Begin")]
        public static void Menu_Results_Begin(UIMenu_RPS self)
        {
            if (!StageC.Components.TryGet(self.BindTarget, out StageC stageC))
                throw new Exception("Oh dear, RPS menu triggered without a stage");
            foreach (UIVisual_RPSResult result in self.m_rpsResults)
            {
                ActionStageHelper.TryGetPerformer(ref stageC, result.PerformerId, out ActionStagePerformer performer);
                result.Play((ERPSResult)performer.Get(KEY_RESULT, 0)); // approx: inlined ActionStagePerformer.Get
            }
        }

        [Restores(MENU, "Choices_Begin")]
        public static void Menu_Choices_Begin(UIMenu_RPS self)
        {
            if (!StageC.Components.TryGet(self.BindTarget, out StageC stageC))
                throw new Exception("Oh dear, RPS menu triggered without a stage");
            foreach (UIVisual_RPSResult result in self.m_rpsResults)
            {
                if (!ActionStageHelper.TryGetPerformer(ref stageC, result.PerformerId, out ActionStagePerformer performer)) continue;
                result.Activate(true);
                if (performer.Phase == ActionStagePerformer.EPerformerPhase.Running) result.BeginChoice();
            }
            UIVisual_RPSChoice[] choices = self.m_choices;
            for (int i = 0; i < choices.Length; i++)
                choices[i].OnChoiceMade.AddListener(new Action<UIVisual_RPSChoice>(self.EVENT_OnChoiceMade));
            self.m_choiceVisual.Activate(true);
        }

        [Restores(MENU, "Choices_End")]
        public static void Menu_Choices_End(UIMenu_RPS self)
        {
            UIVisual_RPSChoice[] choices = self.m_choices;
            for (int i = 0; i < choices.Length; i++)
                choices[i].OnChoiceMade.RemoveListener(new Action<UIVisual_RPSChoice>(self.EVENT_OnChoiceMade)); // approx: inlined CallbackBase.RemoveListener (m_listeners?.Remove)
            self.m_choiceVisual.Deactivate(true);
        }

        // Performers that already chose stop "thinking".
        [Restores(MENU, "RefreshChoiceVisuals")]
        public static void Menu_RefreshChoiceVisuals(UIMenu_RPS self)
        {
            if (!StageC.Components.TryGet(self.BindTarget, out StageC stageC))
                throw new Exception("Oh dear, RPS menu triggered without a stage");
            foreach (ActionStagePerformer p in stageC.Performers)
            {
                ActionStagePerformer performer = p;
                if (!performer.Has(KEY_CHOICE)) continue; // approx: inlined ActionStagePerformer.Has
                self.GetResult(performer.ActorId).m_thinkContainer.Deactivate(true);
            }
        }

        [Restores(MENU, "GetResult")]
        public static UIVisual_RPSResult Menu_GetResult(UIMenu_RPS self, int a_id)
        {
            foreach (UIVisual_RPSResult result in self.m_rpsResults)
            {
                if (result.PerformerId == a_id) return result;
            }
            throw new Exception(string.Format("Unknown perfomer id:{0}", a_id));
        }

        [Restores(MENU, "EVENT_OnChoiceMade")]
        public static void Menu_EVENT_OnChoiceMade(UIMenu_RPS self, UIVisual_RPSChoice a_obj)
        {
            CMD_SetStagePerformerData.Run(self.OwnerActorId, self.BindTarget, KEY_CHOICE, (int)a_obj.Choice);
            // EnterMode(Choice_Wait), inlined in native.
            if (self.m_mode == EMode.Choice_Wait || self.m_mode != EMode.Choice) return;
            self.ExitMode();
            self.m_mode = EMode.Choice_Wait;
        }

        // ------------------------------------------------------------------ LogicElement_RPSUI

        [Restores(LEUI, "get_ElementEditorDescription")]
        public static string RPSUI_get_ElementEditorDescription(LogicElement_RPSUI self) => self.m_phase.ToString();

        [Restores(LEUI, "CanExecute")]
        public static bool RPSUI_CanExecute<T>(LogicElement_RPSUI self, T a_owner) where T : ILogicOwner => true;

        // Players get the RPS menu (through the network message); an NPC just rolls its choice in the choice phase.
        [Restores(LEUI, "Execute")]
        public static bool RPSUI_Execute<T>(LogicElement_RPSUI self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner
        {
            a_success = true;
            int agent = a_owner.Agent;
            if (agent >= 1 && agent <= 4)
            {
                EMode mode = self.m_phase == LogicElement_RPSUI.EPhase.Results ? EMode.Result : EMode.Choice;
                NetworkMessage_RPSBegin message = new NetworkMessage_RPSBegin();
                message.AgentId = a_owner.Agent;
                message.OwnerId = a_owner.Owner;
                message.Phase = mode;
                message.Run();
            }
            else if (self.m_phase == LogicElement_RPSUI.EPhase.Choice)
            {
                LogicElement_RPSUI.TrySetNPCChoice(a_owner.Owner, a_owner.Agent);
            }
            return true;
        }

        [Restores(LEUI, "TrySetNPCChoice")]
        public static void RPSUI_TrySetNPCChoice(int a_stageId, int a_npcId)
        {
            if (!StageC.Components.TryGet(a_stageId, out StageC stageC)) return;
            if (!ActionStageHelper.TryGetPerformer(ref stageC, a_npcId, out ActionStagePerformer performer)) return;
            if (performer.Has(KEY_CHOICE)) return;
            // Native: Rando.transitory, one inlined generator step (falling back to a real Rando.Next() call when the
            // step yields 0x7FFFFFFF), then imul 0x55555556 / sub 3*q = a signed "% 3".
            int choice = Rando.transitory.Next() % 3; // approx: inlined Rando.Next
            stageC.SetPerformerData(a_npcId, KEY_CHOICE, choice);
            stageC.Commit(true);
        }

        // ------------------------------------------------------------------ LogicElement_RPSResults

        [Restores(LERES, ".cctor")]
        public static void RPSResults_Cctor()
        {
            LogicElement_RPSResults.s_results = new Dictionary<int, ERPSResult>();
        }

        [Restores(LERES, "CanExecute")]
        public static bool RPSResults_CanExecute<T>(LogicElement_RPSResults self, T a_owner) where T : ILogicOwner =>
            StageC.Components.Has(a_owner.Owner);

        // First tick: play the reveal animation of every performer still in. Later ticks: wait until no performer has a
        // queued actor event, loop the reveal, then decide winners.
        [Restores(LERES, "Execute")]
        public static bool RPSResults_Execute<T>(LogicElement_RPSResults self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner
        {
            StageC stageC = StageC.Components.Get(a_owner.Owner);
            ref LogicElement_RPSResults.LogicStateData state = ref self.GetStateDataRef(a_owner); // approx: inlined GetStateDataRef
            if (!state.Started)
            {
                if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.Owner, out Actor stageActor))
                {
                    RPSStageModule module = Actor.__f_m_actorType(stageActor).GetModule<RPSStageModule>();
                    if (module != null)
                    {
                        for (int i = 0; i < stageC.Performers.Count; i++)
                        {
                            ActionStagePerformer performer = stageC.Performers[i];
                            if (performer.Phase == ActionStagePerformer.EPerformerPhase.Exit
                                || performer.Phase == ActionStagePerformer.EPerformerPhase.Exiting) continue;
                            int choice = performer.Get(KEY_CHOICE, 0); // approx: inlined ActionStagePerformer.Get
                            module.PlayRevealAnim(performer.ActorId, choice);
                            module.SendRevealBeginToClients(performer.ActorId, choice);
                        }
                    }
                }
                state.Started = true;
                a_success = true;
                return false;
            }

            a_success = true;
            foreach (ActionStagePerformer performer in stageC.Performers)
            {
                ActorEventModule.Component eventC = ActorEventModule.Component.Components.Get(performer.ActorId);
                if (eventC.QueuedEvents.Count > 0) return false;
            }
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner.Owner, out Actor actor))
            {
                RPSStageModule module = Actor.__f_m_actorType(actor).GetModule<RPSStageModule>();
                if (module != null)
                {
                    for (int i = 0; i < stageC.Performers.Count; i++)
                    {
                        ActionStagePerformer performer = stageC.Performers[i];
                        if (performer.Phase == ActionStagePerformer.EPerformerPhase.Exit
                            || performer.Phase == ActionStagePerformer.EPerformerPhase.Exiting) continue;
                        module.SendRevealLoopToClients(performer.ActorId, performer.Get(KEY_CHOICE, 0)); // approx: inlined ActionStagePerformer.Get
                    }
                }
            }
            if (self.ProcessWinners(ref stageC)) stageC.Commit(true);
            a_success = true;
            return true;
        }

        // Everyone starts Eliminated; running performers play. All or none surviving = draw for the players of this
        // round; otherwise losers leave with Complete_Fail and a single winner leaves with Complete_Success.
        [Restores(LERES, "ProcessWinners")]
        public static bool RPSResults_ProcessWinners(LogicElement_RPSResults self, ref StageC a_stageC)
        {
            using (ThreadSafeListPool<ERPSChoice>.Get(out List<ERPSChoice> choices))
            using (ThreadSafeListPool<int>.Get(out List<int> performerIds))
            using (ThreadSafeListPool<int>.Get(out List<int> winners))
            {
                LogicElement_RPSResults.s_results.Clear();
                for (int i = 0; i < a_stageC.Performers.Count; i++)
                {
                    ActionStagePerformer performer = a_stageC.Performers[i];
                    LogicElement_RPSResults.s_results.Add(performer.ActorId, ERPSResult.Eliminated);
                    if (performer.Phase != ActionStagePerformer.EPerformerPhase.Running) continue;
                    performerIds.Add(performer.ActorId);
                    choices.Add((ERPSChoice)performer.Get(KEY_CHOICE, 0)); // approx: inlined ActionStagePerformer.Get
                }
                RPSHelper.Play(choices, ref winners);
                if (winners.Count == choices.Count || winners.Count == 0)
                {
                    foreach (int id in performerIds) LogicElement_RPSResults.s_results[id] = ERPSResult.Draw;
                }
                else
                {
                    for (int i = 0; i < performerIds.Count; i++)
                    {
                        int id = performerIds[i];
                        if (winners.Contains(i))
                        {
                            if (winners.Count == 1)
                                ActionStageHelper.TryExitPerformer(ref a_stageC, id, ActionStagePerformer.EExitReason.Complete_Success);
                            LogicElement_RPSResults.s_results[id] = ERPSResult.Win;
                        }
                        else
                        {
                            ActionStageHelper.TryExitPerformer(ref a_stageC, id, ActionStagePerformer.EExitReason.Complete_Fail);
                            LogicElement_RPSResults.s_results[id] = ERPSResult.Lose;
                        }
                    }
                }
                foreach (KeyValuePair<int, ERPSResult> entry in LogicElement_RPSResults.s_results)
                    a_stageC.SetPerformerData(entry.Key, KEY_RESULT, (int)entry.Value);
                return true;
            }
        }

        [Restores(LERESSD, "Serialize")]
        public static void RPSResultsState_Serialize(ref LogicElement_RPSResults.LogicStateData self, Serializer a_serializer) =>
            a_serializer.SerializeStruct(ref self);

        [Restores(LERESSD, "SerializeChild")]
        public static void RPSResultsState_SerializeChild(ref LogicElement_RPSResults.LogicStateData self, Serializer a_serializer)
        {
            a_serializer.AddBool(14, ref self.Started, false);
        }

        // ------------------------------------------------------------------ NetworkMessage_RPSBegin

        [Restores(MSG, "Serialize")]
        public static byte[] Msg_Serialize(NetworkMessage_RPSBegin self)
        {
            SerializerNetworkWrite writer = new SerializerNetworkWrite();
            Serializer.__f_m_bw(writer).Write(self.AgentId);
            Serializer.__f_m_bw(writer).Write(self.OwnerId);
            Serializer.__f_m_bw(writer).WriteEnum(self.Phase);
            Serializer.__f_m_bw(writer).Flush();
            return Serializer.__f_m_ms(writer).ToArray();
        }

        [Restores(MSG, "DeserializeMessage")]
        public static void Msg_DeserializeMessage(NetworkMessage_RPSBegin self, byte[] a_bytes)
        {
            SerializerNetworkRead reader = new SerializerNetworkRead(a_bytes);
            self.AgentId = Serializer.__f_m_br(reader).ReadInt32();
            self.OwnerId = Serializer.__f_m_br(reader).ReadInt32();
            self.Phase = Serializer.__f_m_br(reader).ReadEnum<EMode>();
        }

        [Restores(MSG, "CanExecute")]
        public static bool Msg_CanExecute(NetworkMessage_RPSBegin self)
        {
            if (!SingletonManager<ActorManager>.Instance.HasActor(self.AgentId, true)) return false;
            if (!SingletonManager<ActorManager>.Instance.HasActor(self.OwnerId, true)) return false;
            return self.Phase == EMode.Choice || self.Phase == EMode.Result;
        }

        // Opens (or reuses) the player's RPS menu, binds it to the stage and enters the requested mode.
        [Restores(MSG, "Network_OnTrigger")]
        public static void Msg_Network_OnTrigger(NetworkMessage_RPSBegin a_obj)
        {
            if (!a_obj.CanExecute()) return;
            if (a_obj.AgentId < 1 || a_obj.AgentId > 4) return;
            // approx: inlined UIManager.GetTopInstance<T>(int) (GetStackForPlayer + UIStack.GetTopInstance<T>)
            UIMenu_RPS menu = SingletonManager<UIManager>.Instance.GetTopInstance<UIMenu_RPS>(a_obj.AgentId);
            if (!menu || (menu.m_active != TState.FalseToTrue && menu.m_active != TState.True))
                menu = SingletonManager<UIManager>.Instance.Open<UIMenu_RPS>(null, a_obj.AgentId);
            menu.Bind(a_obj.OwnerId);
            menu.EnterMode(a_obj.Phase);
        }

        [Restores(MSG, "Run")]
        public static void Msg_Run(NetworkMessage_RPSBegin self)
        {
            if (!self.CanExecute()) return;
            if (!SingletonManager<PlayerManager>.Instance.IsRemotePlayer(self.AgentId))
            {
                NetworkMessage_RPSBegin.Network_OnTrigger(self);
                return;
            }
            INetworkMessage.Send(self.AgentId, NetworkMessage.MessageType.RPS_BEGIN, self, false); // native: message type 82
        }
    }
}
