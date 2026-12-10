using System;
using System.Collections.Generic;
using Core.Input;
using Core.Input.Wrapper;
using Core.Localization;
using Core.UI;
using Core.UI.Menus.Prompt;
using Core.UI.Visuals.Buttons;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GGT.Recovery.States
{
    public static class RestoredPromptMenuLifecycleCodex
    {
        private const string Target = "Core.UI.Menus.Prompt.UIMenu_Prompt";

        [Restores(Target, ".ctor")]
        public static void Construct(UIMenu_Prompt self)
        {
            self.m_buttonList = new List<UIV_LabelPromptButton>();
            self.m_result = -1;
        }

        [Restores(Target, "GetSelectable")]
        public static Selectable GetSelectable(UIMenu_Prompt self, UIV_LabelButton button)
        {
            return button.Button;
        }

        [Restores(Target, "Init")]
        public static void Initialize(
            UIMenu_Prompt self,
            LocalizedString text,
            LocalizedString[] buttons,
            InputActionReference[] prompts,
            Action<int> callback)
        {
            self.Clear();
            self.m_result = -1;
            self.m_prompts = prompts;
            self.m_callback = callback;
            self.m_text.Set(text, ELocalPlayerId.None);

            if (buttons != null)
            {
                if (prompts != null && prompts.Length != buttons.Length)
                {
                    throw new Exception("Prompts length must match buttons length");
                }

                foreach (LocalizedString label in buttons)
                {
                    UIV_LabelPromptButton button = self.CreatePooledChild(
                        self.m_buttonPrefab, self.m_buttonContainer);
                    button.SetLabel(label);
                    self.m_buttonList.Add(button);
                    button.OnSubmitted.AddListener(self.EVENT_OnSubmitted);
                }
            }

            self.TrySetPrompts();
            UINavigationHelper.HorizontalNavigation(
                self.m_buttonList, new Converter<UIV_LabelPromptButton, Selectable>(self.GetSelectable));
        }

        [Restores(Target, "OnFocusSetInternal")]
        public static void FocusSet(UIMenu_Prompt self)
        {
            if (self.m_buttonList.Count > 0)
            {
                self.m_buttonList[0].Select(true);
            }
        }

        [Restores(Target, "OnFocusClearedInternal")]
        public static void FocusCleared(UIMenu_Prompt self)
        {
            self.__base_OnFocusClearedInternal();
            self.TryClearPrompts();
        }

        [Restores(Target, "OnDeactivateInternal")]
        public static void Deactivate(UIMenu_Prompt self, bool saveDesiredState)
        {
            self.__base_OnDeactivateInternal(saveDesiredState);
            self.Clear();
            self.m_callback?.Invoke(self.m_result);
            self.m_callback = null;
        }

        [Restores(Target, "Clear")]
        public static void Clear(UIMenu_Prompt self)
        {
            foreach (UIV_LabelPromptButton button in self.m_buttonList)
            {
                button.OnSubmitted.RemoveListener(self.EVENT_OnSubmitted);
            }
            self.TryClearPrompts();
            self.ReturnAllChildren(self.m_buttonPrefab, ref self.m_buttonList);
        }

        [Restores(Target, "EVENT_OnSubmitted")]
        public static void Submitted(UIMenu_Prompt self, UIV_ButtonWrapper button)
        {
            self.m_result = self.m_buttonList.IndexOf((UIV_LabelPromptButton)button);
            UIManager.Instance.Close(self);
        }

        [Restores(Target, "TrySetPrompts")]
        public static void SetPrompts(UIMenu_Prompt self)
        {
            if (self.m_prompts == null)
            {
                return;
            }
            for (int index = 0; index < self.m_prompts.Length; index++)
            {
                self.m_buttonList[index].SetAction(self.m_prompts[index]);
            }
        }

        [Restores(Target, "TryClearPrompts")]
        public static void ClearPrompts(UIMenu_Prompt self)
        {
            if (self.m_prompts == null)
            {
                return;
            }
            for (int index = 0; index < self.m_prompts.Length; index++)
            {
                if (self.m_prompts[index])
                {
                    self.m_buttonList[index].SetAction(null);
                }
            }
            self.m_prompts = null;
        }
    }
}
