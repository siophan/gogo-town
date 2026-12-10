using System;
using System.Collections.Generic;
using Core.Actors.Treasure;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.SKUData;
using Core.Story;
using Core.UI;
using Core.UI.Transitions;
using Core.UI.Visuals;
using Core.UI.Visuals.Buttons;
using Core.UI.Visuals.Demo;
using Core.UI.Visuals.Notifications;
using Core.UI.Visuals.TabGroup;
using Core.UI.Visuals.Tables;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // Pass 10, area uivis: UIC_ImportMascot, UIC_PlayerColour, UIV_Demo_StuffList and the small leftovers of
    // Core.UI.Visuals.* (buttons, notifications, tabs, tables).
    public static class R10UIVisMisc {
        const string MASCOT = "Core.UI.Visuals.UIC_ImportMascot";
        const string PC = "Core.UI.Visuals.UIC_PlayerColour";
        const string DEMO = "Core.UI.Visuals.Demo.UIV_Demo_StuffList";

        // ======================================= UIC_ImportMascot =======================================

        [Restores(MASCOT, ".ctor")]
        public static void Mascot_Ctor(UIC_ImportMascot self) {
            self.m_fanAnimSpeedFPS = 12f;
            self.m_speakInitialWait = 1.5f;
            self.m_speakWaitTime = 4f;
            self.m_speakHoldTime = 12f;
            // native also inlines the UIComponentBase ctor (m_activateOnEnable / m_deactivateOnDisable = true)
            self.m_activateOnEnable = true;
            self.m_deactivateOnDisable = true;
        }

        [Restores(MASCOT, "CreateInternal")]
        public static void Mascot_CreateInternal(UIC_ImportMascot self) => self.ResetDroneState();

        [Restores(MASCOT, "OnEnableInternal")]
        public static void Mascot_OnEnableInternal(UIC_ImportMascot self) {
            // native inlines UIComponentBase.OnEnableInternal
            if (self.m_activateOnEnable) self.Activate(true);
            self.ResetDroneState();
        }

        [Restores(MASCOT, "ResetDroneState")]
        public static void Mascot_ResetDroneState(UIC_ImportMascot self) {
            self.m_speechTransition.TransitionOut(0f, 0f);
            self.m_droneState = UIC_ImportMascot.FSM_DroneState.INIT;
            self.m_animationRef.Stop();
            self.m_fanTimer = 0f;
            self.m_stateTimer = 0f;
            self.m_speechIdx = 0;
            int count = self.m_randomSpeechStrings.Count;
            self.m_speechShuffles = Rando.global.RandomIndices(count, count);
            self.m_purchaseSpeechIdx = 0;
            count = self.m_purchaseSpeechStrings.Count;
            self.m_purchaseSpeechShuffles = Rando.global.RandomIndices(count, count);
        }

        [Restores(MASCOT, "OnSuccessfulPurchase")]
        public static void Mascot_OnSuccessfulPurchase(UIC_ImportMascot self) {
            if (self.m_purchaseSpeechStrings == null) return;
            if (self.m_purchaseSpeechStrings.Count == 0) return;
            if (self.m_droneState != UIC_ImportMascot.FSM_DroneState.IDLE) return;
            self.m_stateTimer = 0f;
            self.m_speechTransition.TransitionOut(0f, 0f);
            self.AddSpeech(self.m_purchaseSpeechStrings, self.m_purchaseSpeechShuffles, ref self.m_purchaseSpeechIdx);
        }

        [Restores(MASCOT, "DoLateUpdateInternal")]
        public static void Mascot_DoLateUpdateInternal(UIC_ImportMascot self, float a_deltaTime) {
            self.m_stateTimer += a_deltaTime;
            switch (self.m_droneState) {
                case UIC_ImportMascot.FSM_DroneState.INIT:
                    self.m_droneState = UIC_ImportMascot.FSM_DroneState.ENTRY;
                    self.m_animationRef.Play(self.m_entryClip.name, PlayMode.StopAll);
                    break;
                case UIC_ImportMascot.FSM_DroneState.ENTRY:
                    if (self.m_stateTimer >= self.m_entryClip.length - 0.2f) {
                        self.m_animationRef.CrossFadeQueued(self.m_idleClip.name, 0.2f, QueueMode.CompleteOthers, PlayMode.StopSameLayer)
                            .wrapMode = WrapMode.Loop;
                        self.m_stateTimer = -self.m_speakInitialWait;
                        self.m_droneState = UIC_ImportMascot.FSM_DroneState.IDLE;
                    }
                    break;
                case UIC_ImportMascot.FSM_DroneState.IDLE:
                    if (self.m_stateTimer >= 0f) {
                        if (self.m_stateTimer < self.m_speakHoldTime) {
                            self.AddSpeech(self.m_randomSpeechStrings, self.m_speechShuffles, ref self.m_speechIdx);
                        } else {
                            self.RemoveSpeech(); // approx: inlined RemoveSpeech
                            self.m_stateTimer = -self.m_speakWaitTime;
                        }
                    }
                    break;
            }
            int previousFrame = Mathf.FloorToInt(self.m_fanTimer);
            self.m_fanTimer += a_deltaTime * self.m_fanAnimSpeedFPS;
            while (self.m_fanTimer >= (float)self.m_fanSprites.Length)
                self.m_fanTimer -= (float)self.m_fanSprites.Length;
            int frame = Mathf.Clamp(Mathf.FloorToInt(self.m_fanTimer), 0, self.m_fanSprites.Length - 1);
            if (previousFrame != frame) {
                Sprite sprite = self.m_fanSprites[frame];
                self.m_fanL.sprite = sprite;
                self.m_fanR.sprite = sprite;
            }
        }

        static bool SpeechShown(UITransition a_transition) {
            UITransition.EState state = a_transition.State;
            return state == UITransition.EState.Transitioning_In
                || state == UITransition.EState.Delay_In
                || state == UITransition.EState.In_Complete;
        }

        [Restores(MASCOT, "AddSpeech")]
        public static void Mascot_AddSpeech(UIC_ImportMascot self, List<LocalizedString> a_strings, int[] a_shuffles, ref int a_speechIndex) {
            if (SpeechShown(self.m_speechTransition)) return;
            TMPro.TextMeshProUGUI label = self.m_speechTextField;
            LocalizedString text = a_strings[a_shuffles[a_speechIndex]];
            label.text = text.GetTranslation(ELocalPlayerId.None);
            a_speechIndex = (a_speechIndex + 1) % a_shuffles.Length;
            self.Stack.Transitions.Begin(self.m_speechTransition, true);
        }

        [Restores(MASCOT, "RemoveSpeech")]
        public static void Mascot_RemoveSpeech(UIC_ImportMascot self) {
            if (!SpeechShown(self.m_speechTransition)) return;
            self.Stack.Transitions.Begin(self.m_speechTransition, false);
        }

        // ======================================= UIC_PlayerColour =======================================

        // Native CreateInternal and SetColour are one folded body at the same address (0x180F2AF30): neither calls the other.
        static void ApplyPlayerColour(UIC_PlayerColour self) {
            PlayerManager manager = SingletonManager<PlayerManager>.Instance;
            int index = self.OwnerActorId - 1;
            PlayerColourSO.PlayerColours[] colours = manager.m_playerColourData.Colours;
            Color colour = index < colours.Length ? colours[index].BaseColour : ColourUtils.GetRandomColour(index, 0f, 1f);
            self.m_image.color = colour;
        }

        [Restores(PC, "CreateInternal")]
        public static void PC_CreateInternal(UIC_PlayerColour self) => ApplyPlayerColour(self);

        [Restores(PC, "SetColour")]
        public static void PC_SetColour(UIC_PlayerColour self) => ApplyPlayerColour(self);

        // ====================================== UIV_Demo_StuffList ======================================

        [Restores(DEMO, "get_DesiredActiveState")]
        public static bool Demo_get_DesiredActiveState(UIV_Demo_StuffList self) => self.ToDisplay;

        [Restores(DEMO, "get_ToDisplay")]
        public static bool Demo_get_ToDisplay(UIV_Demo_StuffList self) {
            SKUDataSetup sku = SingletonManager<GameManager>.Instance.SKU;
            if (sku && sku.DisableStuffToDoList) return false;
            if (!SingletonManager<StoryManager>.Instance) return false;
            if (self.OwnerPlayerId != ELocalPlayerId.Primary) return false;
            return SingletonManager<StoryManager>.Instance.IsFlagActive(self.m_activationFlag);
        }

        [Restores(DEMO, "CreateInternal")]
        public static void Demo_CreateInternal(UIV_Demo_StuffList self) {
            self.__base_CreateInternal();
            SingletonManager<StoryManager>.Instance.OnGameFlagStateChanged.AddListener(new Action<UID, bool>(self.OnFlagChanged));
        }

        [Restores(DEMO, "OnActivateInternal")]
        public static void Demo_OnActivateInternal(UIV_Demo_StuffList self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = UIBehaviour.EState.True;
        }

        [Restores(DEMO, "OnFlagChanged")]
        public static void Demo_OnFlagChanged(UIV_Demo_StuffList self, UID a_flag, bool a_value) {
            if (!(a_flag == self.m_activationFlag.ItemId)) return;
            if (a_value && self.ToDisplay) self.Activate(true);
            else self.Deactivate(true);
        }

        [Restores(DEMO, "OnDestroy")]
        public static void Demo_OnDestroy(UIV_Demo_StuffList self) {
            self.__base_OnDestroy();
            Callback<UID, bool> changed = SingletonManager<StoryManager>.Instance.OnGameFlagStateChanged;
            Action<UID, bool> listener = new Action<UID, bool>(self.OnFlagChanged);
            // inlined CallbackBase.RemoveListener
            List<Action<UID, bool>> listeners = CallbackBase<Action<UID, bool>>.__f_m_listeners(changed);
            if (listeners != null) listeners.Remove(listener);
        }

        // ========================================== leftovers ==========================================

        [Restores("Core.UI.Visuals.Buttons.UIV_ImageButton", "ShowImage")]
        public static void ImageButton_ShowImage(UIV_ImageButton self, bool a_set) {
            self.m_image.enabled = a_set;
        }

        [Restores("Core.UI.Visuals.Notifications.NotificationData", "EVENT_OnTreasureCollected")]
        public static void NotificationData_EVENT_OnTreasureCollected(NotificationData self, int a_arg1, int a_arg2) {
            TreasureInventory.DispatchTreasureNotification(a_arg1, a_arg2);
        }

        [Restores("Core.UI.Visuals.Notifications.NotificationStyleSO", ".ctor")]
        public static void NotificationStyleSO_Ctor(NotificationStyleSO self) {
            self.CustomDisplayTime = -1;
        }

        [Restores("Core.UI.Visuals.TabGroup.UIV_Tab/IBaseData", "get_Colour")]
        public static Color TabBaseData_get_Colour(UIV_Tab.IBaseData self) => Color.white;

        [Restores("Core.UI.Visuals.Tables.UIC_Table", "DEBUG_Reposition")]
        public static void Table_DEBUG_Reposition(UIC_Table self) => self.Reposition();
    }
}
