using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Audio;
using Core.Input.Wrapper;
using Core.Managers.Common;
using Core.Sim.Systems;
using Core.UI.Menus.Dialogue;
using Core.UI.Menus.SeedBank;
using GGT.Recovery.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    public static class RestoredActorDialogueMenuCodex
    {
        private const string Target = "Core.UI.Menus.SeedBank.UIMenu_Dialogue";

        [Restores(Target, "OnActivateInternal")]
        public static void Activate(UIMenu_Dialogue self, bool saveDesiredState)
        {
            RestoredUIMenuController.OnActivateInternal(self, saveDesiredState);
            if (!self.BeginDialogue())
                self.Deactivate(true);
        }

        [Restores(Target, "RegisterEventsInternal")]
        public static void Register(UIMenu_Dialogue self)
        {
            RestoredUIMenuController.RegisterEventsInternal(self);
            PlayerInputActions actions = self.OwnerPlayer.m_actions;
            actions.AddEventListener(UIMenu_Dialogue.GetDialogueAction(actions),
                self.INPUT_OnSubmit, PlayerInputActions.EEventType.PERFORMED, false);
            actions.EnableMap(DWC_Input.__f_m_UI_Dialogue(actions.InputActions).id);
        }

        [Restores(Target, "DeregisterEventsInternal")]
        public static void Deregister(UIMenu_Dialogue self)
        {
            RestoredUIMenuController.DeregisterEventsInternal(self);
            PlayerInputActions actions = self.OwnerPlayer.m_actions;
            actions.RemoveEventListener(UIMenu_Dialogue.GetDialogueAction(actions),
                self.INPUT_OnSubmit, PlayerInputActions.EEventType.PERFORMED, false);
            actions.DisableMap(DWC_Input.__f_m_UI_Dialogue(actions.InputActions).id);
        }

        [Restores(Target, "BeginDialogue")]
        public static bool Begin(UIMenu_Dialogue self)
        {
            if (!DialogueModule.Component.Components.TryGet(self.BindTarget, out DialogueModule.Component dialogue))
                return false;
            if (dialogue.OwnerId <= 0)
                DialogueSystem.Instance.BeginDialogue(self.OwnerActorId, self.BindTarget);
            DialogueSystem.SetCameraTarget(self.OwnerActorId, self.BindTarget);
            self.m_dialogue.SetStyle(dialogue.Source.Style);
            self.m_dialogue.SetSpeaker(ActorComponent.Components.Get(self.BindTarget).DisplayName);
            self.Attach();
            return self.m_dialogue.BeginDialogue(dialogue.CurrentDialogue.GetStrings());
        }

        [Restores(Target, "Attach")]
        public static void Attach(UIMenu_Dialogue self)
        {
            PositionModule.Component position = PositionModule.Components.Get(self.BindTarget);
            DialogueModule.Component dialogue = DialogueModule.Component.Components.Get(self.BindTarget);
            self.m_dialogue.SetWorldAttach(position.UnityWorldPosition + dialogue.Source.UIOffset + Vector3.up);
        }

        [Restores(Target, "INPUT_OnSubmit")]
        public static bool Submit(UIMenu_Dialogue self, InputAction.CallbackContext context)
        {
            if (DialogueModule.Component.Components.TryGet(self.BindTarget, out DialogueModule.Component dialogue))
            {
                if (self.m_dialogue.SkipTypeWriter())
                    return true;
                if (self.m_dialogue.NextLine())
                    return true;
            }
            self.CloseDialogue();
            return true;
        }

        [Restores(Target, "CloseDialogue")]
        public static void Close(UIMenu_Dialogue self)
        {
            self.m_dialogue.OnCloseDialogue();
            DialogueSystem.Instance.EndDialogue(self.OwnerActorId, self.BindTarget, true);
            DialogueSystem.PopCamera(self.OwnerActorId);
            self.OwnerPlayer.m_uiStack.Close(self);
        }

        [Restores("Core.UI.Menus.Dialogue.UIV_Dialogue", "OnCloseDialogue")]
        public static void CloseVisual(UIV_Dialogue self)
        {
            if (self.m_disappearSound)
                AudioManager.Instance.PlaySoundGlobal(self.m_disappearSound, false, false);
        }
    }
}
