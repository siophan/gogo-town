using System;
using Core.Cinematics;
using Core.Localization;
using Core.Managers.Common;
using Core.UI.Menus.OverlayFX;

namespace GGT.Recovery.States
{
    public static class RestoredCinematicDialogueEventsCodex
    {
        private const string Dialogue = "Core.Cinematics.CinematicEvent_Dialogue";
        private const string Injected = "Core.Cinematics.CinematicEvent_InjectedDialogue";

        [Restores(Dialogue + "/DialogueBlock", "get_Strings")]
        public static LocalizedString[] Strings(ref CinematicEvent_Dialogue.DialogueBlock block)
        {
            switch (block.Type)
            {
                case CinematicEvent_Dialogue.EType.Block: return block.Dialogue;
                case CinematicEvent_Dialogue.EType.SO: return block.DialogueSO.GetStrings();
                case CinematicEvent_Dialogue.EType.Dynamic: return CinematicManager.Instance.GetNextStrings();
                default: throw new ArgumentOutOfRangeException();
            }
        }

        private static void Show(CinematicEvent_Dialogue.DialogueBlock block)
        {
            UIMenu_OverlayFX.Instance.ShowDialogue(block.Strings, block.DialogueSpeaker,
                block.OptionalWorldAttach, block.DialogueStyle);
        }

        [Restores(Dialogue, "InternalTriggerEvent")]
        public static bool Trigger(CinematicEvent_Dialogue step)
        {
            step.m_currentBlock = 0;
            Show(step.m_dialogue[0]);
            return false;
        }

        [Restores(Dialogue, "Tick")]
        public static bool Tick(CinematicEvent_Dialogue step, float deltaTime)
        {
            if (step.m_isDelayWaiting || UIMenu_OverlayFX.Instance.HasActiveDialogue) return false;
            if (step.m_currentBlock >= step.m_dialogue.Length - 1) return true;
            Show(step.m_dialogue[++step.m_currentBlock]);
            return false;
        }

        [Restores(Injected, "InternalTriggerEvent")]
        public static bool TriggerInjected(CinematicEvent_InjectedDialogue step)
        {
            var data = step.m_controller.Data as CinematicSequence.Data;
            if (data == null || !data.InjectedDialogue) return true;
            UIMenu_OverlayFX.Instance.ShowDialogue(data.InjectedDialogue.GetStrings(), data.Speaker,
                data.SourceActor, default);
            return false;
        }

        [Restores(Injected, "Tick")]
        public static bool TickInjected(CinematicEvent_InjectedDialogue step, float deltaTime)
        {
            return !step.m_isDelayWaiting && !UIMenu_OverlayFX.Instance.HasActiveDialogue;
        }
    }
}
