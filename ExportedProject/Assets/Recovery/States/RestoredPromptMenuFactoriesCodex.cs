using System;
using Core.Input;
using Core.Input.Wrapper;
using Core.Localization;
using Core.UI;
using Core.UI.Menus.Prompt;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    public static class RestoredPromptMenuFactoriesCodex
    {
        private const string Target = "Core.UI.Menus.Prompt.UIMenu_Prompt";

        [Restores(Target, "get_DEFAULT_ALERT_PROMPT")]
        public static LocalizedString AlertLabel()
        {
            return new LocalizedString("Context/Prompts/OK");
        }

        [Restores(Target, "get_DEFAULT_OK_PROMPT")]
        public static LocalizedString OKLabel()
        {
            return new LocalizedString("Context/Prompts/OK");
        }

        [Restores(Target, "get_DEFAULT_CANCEL_PROMPT")]
        public static LocalizedString CancelLabel()
        {
            return new LocalizedString("Context/Prompts/Cancel");
        }

        [Restores(Target, "get_DEFAULT_YES_PROMPT")]
        public static LocalizedString YesLabel()
        {
            return new LocalizedString("Context/Prompts/Yes");
        }

        [Restores(Target, "get_DEFAULT_NO_PROMPT")]
        public static LocalizedString NoLabel()
        {
            return new LocalizedString("Context/Prompts/No");
        }

        [Restores(Target, "Create")]
        public static void CreateText(LocalizedString text)
        {
            UIMenu_Prompt.Create(text, null, null, null);
        }

        [Restores(Target, "Create")]
        public static void CreateButton(LocalizedString text, LocalizedString buttonText, Action<int> callback)
        {
            UIMenu_Prompt.Create(text, new[] { buttonText }, null, callback);
        }

        [Restores(Target, "CreateAlert")]
        public static void CreateAlert(LocalizedString text, Action<int> callback)
        {
            UIMenu_Prompt.Create(text, new[] { UIMenu_Prompt.DEFAULT_ALERT_PROMPT }, null, callback);
        }

        [Restores(Target, "CreateOkCancelPrompt")]
        public static void CreateOKCancel(LocalizedString text, Action<int> callback)
        {
            var labels = new[] { UIMenu_Prompt.DEFAULT_OK_PROMPT, UIMenu_Prompt.DEFAULT_CANCEL_PROMPT };
            var actions = new InputActionReference[2];
            actions[1] = InputManager.Instance.CancelActionRef;
            UIMenu_Prompt.Create(text, labels, actions, callback);
        }

        [Restores(Target, "CreateYesNoPrompt")]
        public static void CreateYesNo(LocalizedString text, Action<int> callback)
        {
            var labels = new[] { UIMenu_Prompt.DEFAULT_YES_PROMPT, UIMenu_Prompt.DEFAULT_NO_PROMPT };
            var actions = new InputActionReference[2];
            actions[1] = InputManager.Instance.CancelActionRef;
            UIMenu_Prompt.Create(text, labels, actions, callback);
        }

        [Restores(Target, "Create")]
        public static void Create(
            LocalizedString text,
            LocalizedString[] buttons,
            InputActionReference[] actions,
            Action<int> callback)
        {
            UIMenu_Prompt menu = UIManager.Instance.Open<UIMenu_Prompt>(null, ELocalPlayerId.None);
            menu.Init(text, buttons, actions, callback);
        }

        [Restores(Target, "Close")]
        public static void Close()
        {
            UIManager.Instance.CloseTopInstance<UIMenu_Prompt>(ELocalPlayerId.None);
        }
    }
}
