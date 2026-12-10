// Round 10 (menusmisc): Core.UI.Menus.NPCRequests.UIMenu_NPCRequests restored from native code.
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Commands;
using Core.Debugging;
using Core.GameData;
using Core.Input.Wrapper;
using Core.Level;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim.Systems;
using Core.Spawning;
using Core.UI;
using Core.UI.Menus;
using Core.UI.Menus.NPCRequests;
using Core.UI.Menus.SeedBank;
using Core.UI.Visuals.Buttons;
using Core.Zones;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GGT.Recovery.Menus
{
    public static class R10MenusMiscNPCRequests
    {
        const string T = "Core.UI.Menus.NPCRequests.UIMenu_NPCRequests";

        [Restores(T, ".ctor")]
        public static void Ctor(UIMenu_NPCRequests self)
        {
            self.m_requests = new List<UIV_NPCRequestItem>();
            UIMenu_ActorBind.__bf_BindTarget(self) = -1;
        }

        [Restores(T, "OnFocusSetInternal")]
        public static void OnFocusSetInternal(UIMenu_NPCRequests self)
        {
            if (!self.m_confirmButton.Button.interactable)
            {
                self.m_confirmButton.Button.navigation = default(Navigation);
                self.m_cancelButton.Button.navigation = default(Navigation);
            }
            else
            {
                UINavigationHelper.Connect(self.m_confirmButton.Button, self.m_cancelButton.Button, UINavigationHelper.EDirection.Down, false);
            }
            self.m_cancelButton.Select(true);
        }

        [Restores(T, "AddBinds")]
        public static void AddBinds(UIMenu_NPCRequests self)
        {
            if (NPCDefinitionModule.Component.Components.TryGet(self.BindTarget, out NPCDefinitionModule.Component npcC))
            {
                self.m_request = npcC.m_npcDef.m_joinRequest;
                self.m_confirmButton.SetLabel(self.m_defaultAcceptText);
                return;
            }
            if (SingletonManager<RuntimeDataManager>.Instance.TryGetData<ZoneBlockerCache>(out ZoneBlockerCache cache)
                && cache.IsZoneUnlocker(self.BindTarget, out int zoneId)
                && ZoneBlockerModule.Component.Components.TryGet(zoneId, out ZoneBlockerModule.Component blockerC))
            {
                self.m_request = blockerC.CostToRemove.Request;
                self.m_confirmButton.SetLabel(new LocalizedString("Context/Prompts/Purchase"));
                return;
            }
            Log.Error((object)string.Format("Error: No valid request for {0}", self.BindTarget), null);
            self.OwnerPlayer.m_uiStack.Close(self);
        }

        [Restores(T, "RemoveBinds")]
        public static void RemoveBinds(UIMenu_NPCRequests self)
        {
            self.m_request = null;
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_NPCRequests self)
        {
            self.__base_RegisterEventsInternal();
            self.m_confirmButton.OnSubmitted.AddListener(self.EVENT_OnConfirmSubmit);
            self.m_cancelButton.OnSubmitted.AddListener(self.EVENT_OnCancelSubmit);
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_NPCRequests self)
        {
            self.__base_DeregisterEventsInternal();
            // native inlines CallbackBase.RemoveListener
            self.m_confirmButton.OnSubmitted.RemoveListener(self.EVENT_OnConfirmSubmit);
            self.m_cancelButton.OnSubmitted.RemoveListener(self.EVENT_OnCancelSubmit);
            if (!self.m_dialogueMode)
                return;
            PlayerInputActions actions = self.OwnerPlayer.m_actions;
            actions.RemoveEventListener(UIMenu_Dialogue.GetDialogueAction(actions), self.INPUT_OnSubmit, PlayerInputActions.EEventType.PERFORMED, false);
            // inlined InputActions.UI_Dialogue map + InputActionMap.id
            actions.DisableMap(DWC_Input.__f_m_UI_Dialogue(PlayerInputActions.__bf_InputActions(actions)).id);
        }

        [Restores(T, "EVENT_OnCancelSubmit")]
        public static void EVENT_OnCancelSubmit(UIMenu_NPCRequests self, UIV_ButtonWrapper a_obj)
        {
            if (self.m_focus != UIBehaviour.EState.True)
                return;
            if (Time.frameCount < self.m_openFrame + 10)
                return;
            if (self.m_dialogueMode)
                return;
            self.m_success = false;
            self.SetDialogueMode(self.m_request.Negative);
        }

        [Restores(T, "EVENT_OnConfirmSubmit")]
        public static void EVENT_OnConfirmSubmit(UIMenu_NPCRequests self, UIV_ButtonWrapper a_obj)
        {
            if (self.m_focus != UIBehaviour.EState.True)
                return;
            if (Time.frameCount < self.m_openFrame + 10)
                return;
            if (self.m_dialogueMode)
                return;
            if (!self.m_canCompleteRequest)
                return;
            self.m_success = true;
            self.SetDialogueMode(self.m_request.Positive);
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_NPCRequests self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.m_dialogueTarget = self.BindTarget;
            DialogueSystem.Instance.BeginDialogue(self.OwnerActorId, self.BindTarget); // approx: inlined DialogueSystem.BeginDialogue
            self.m_currentDialoguePage = 0;
            self.m_dialogueMode = false;
            self.m_success = false;
            self.m_parentContainer.gameObject.SetActive(true);
            if (DialogueModule.Component.Components.TryGet(self.BindTarget, out DialogueModule.Component dialogueC) && dialogueC.Source != null)
                self.m_dialogue.SetStyle(dialogueC.Source.Style);
            else
                self.m_dialogue.SetStyle(null);
            self.ReturnAllChildren(self.m_itemPrefab, ref self.m_requests);
            self.Build();
            self.m_canCompleteRequest = self.m_request.CanComplete(self.OwnerActorId, self.BindTarget, SingletonManager<CalendarManager>.Instance.m_time);
            self.m_confirmButton.Button.interactable = self.m_canCompleteRequest;
        }

        [Restores(T, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIMenu_NPCRequests self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            if (!GameManager.IsQuitting)
                DialogueSystem.Instance.EndDialogue(self.OwnerActorId, self.m_dialogueTarget, true);
        }

        [Restores(T, "Build")]
        public static void Build(UIMenu_NPCRequests self)
        {
            DialogueModule.Component dialogueC = DialogueModule.Component.Components.Get(self.BindTarget);
            PositionModule.Component posC = PositionModule.Component.Components.Get(self.BindTarget);
            self.m_dialogue.SetWorldAttach(dialogueC.Source.UIOffset + posC.UnityWorldPosition + Vector3.up);
            self.m_dialogue.m_speakerName.Set(ActorUtils.GetActorName(self.BindTarget, false), ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
            self.m_dialogue.SetText(self.m_request.Hint.GetTranslation(ELocalPlayerId.None));
            WorldData world = GameModeData.Instance.__f_m_activeWorldData(SingletonManager<GameDataManager>.Instance.m_worldInstanceData);
            if (world.m_overrideJoinRequest == null)
            {
                NPCJoinRequest.Request[] requests = self.m_request.Requests;
                if (requests != null)
                {
                    for (int i = 0; i < requests.Length; i++)
                    {
                        NPCJoinRequest.Request request = requests[i];
                        if (request.IsHidden)
                            continue;
                        UIV_NPCRequestItem item = self.CreatePooledChild(self.m_itemPrefab, self.m_objectiveContainer);
                        item.Set(self.BindTarget, self.m_request, request);
                        self.m_requests.Add(item);
                    }
                }
            }
            else
            {
                UIV_NPCRequestItem item = self.CreatePooledChild(self.m_itemPrefab, self.m_objectiveContainer);
                WorldData world2 = GameModeData.Instance.__f_m_activeWorldData(SingletonManager<GameDataManager>.Instance.m_worldInstanceData);
                item.Set(self.BindTarget, self.m_request, world2.m_overrideJoinRequest);
                self.m_requests.Add(item);
            }
            AlignInternal(self);
        }

        // Shared tail of Build and Align (identical native statements).
        static void AlignInternal(UIMenu_NPCRequests self)
        {
            UILayoutHelper.AlignVertically(self.m_objectiveContainer, 0f, 0f, false, true);
            Vector2 size = UILayoutHelper.AlignVertically(self.m_contentContainer, 0f, 0f, false, true);
            self.m_parentContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y + 20f); // approx: inlined SetSizeWithCurrentAnchors (axis and size checked against the UnityEngine body)
        }

        [Restores(T, "SetDialogueMode")]
        public static void SetDialogueMode(UIMenu_NPCRequests self, DialogueSO a_dialogue)
        {
            if (a_dialogue == null)
            {
                self.OwnerPlayer.m_uiStack.Close(self);
                return;
            }
            self.m_parentContainer.gameObject.SetActive(false);
            self.m_dialogueMode = true;
            self.m_currentDialogue = a_dialogue;
            self.m_currentStrings = a_dialogue.GetStrings();
            self.m_dialogue.SetText(self.m_currentStrings[0].GetTranslation(ELocalPlayerId.None));
            PlayerInputActions actions = self.OwnerPlayer.m_actions;
            actions.AddEventListener(UIMenu_Dialogue.GetDialogueAction(actions), self.INPUT_OnSubmit, PlayerInputActions.EEventType.PERFORMED, false);
            // inlined InputActions.UI_Dialogue map + InputActionMap.id
            actions.EnableMap(DWC_Input.__f_m_UI_Dialogue(PlayerInputActions.__bf_InputActions(actions)).id);
        }

        [Restores(T, "INPUT_OnSubmit")]
        public static bool INPUT_OnSubmit(UIMenu_NPCRequests self, InputAction.CallbackContext a_context)
        {
            if (!self.m_dialogueMode)
                return false;
            if (self.m_dialogue.SkipTypeWriter())
                return true;
            self.m_currentDialoguePage++;
            if (self.m_currentDialoguePage < self.m_currentStrings.Length)
            {
                self.m_dialogue.SetText(self.m_currentStrings[self.m_currentDialoguePage].GetTranslation(ELocalPlayerId.None));
                return true;
            }
            self.CloseDialogue(); // approx: inlined CloseDialogue
            return true;
        }

        [Restores(T, "CloseDialogue")]
        public static void CloseDialogue(UIMenu_NPCRequests self)
        {
            if (self.m_success)
            {
                CMD_JoinRequest.Run(self.OwnerActorId, self.BindTarget);
                self.m_success = false;
            }
            self.m_dialogue.OnCloseDialogue();
            self.OwnerPlayer.m_uiStack.Close(self);
        }

        [Restores(T, "Align")]
        public static void Align(UIMenu_NPCRequests self)
        {
            AlignInternal(self);
        }
    }
}
