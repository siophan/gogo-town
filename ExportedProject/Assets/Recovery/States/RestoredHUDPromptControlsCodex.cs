using System;
using Core.GameLogic;
using Core.UI.Menus;
using Core.UI.Visuals;
using Core.UI.Visuals.Actions;
using UnityEngine.InputSystem;

namespace GGT.Recovery.States
{
    public static class RestoredHUDPromptControlsCodex
    {
        private const string TargetType = "Core.UI.Menus.UIMenu_HUD";

        [Restores(TargetType, "RegisterActionList")]
        public static void RegisterActionList(UIMenu_HUD self, UIV_Action_PromptGroup actionList)
        {
            self.m_dynamicActionLists.Add(actionList);
        }

        [Restores(TargetType, "DeregisterActionList")]
        public static void DeregisterActionList(UIMenu_HUD self, UIV_Action_PromptGroup actionList)
        {
            self.m_dynamicActionLists.Remove(actionList);
        }

        [Restores(TargetType, "OnDisableHudAction")]
        public static void DisableHudAction(UIMenu_HUD self, InputAction.CallbackContext context)
        {
            // The native callback toggles for every invocation; it does not inspect the phase.
            self.gameObject.SetActive(!self.gameObject.activeSelf);
        }

        [Restores(TargetType, "INPUT_ToggleHUD")]
        public static void ToggleHUD(UIMenu_HUD self)
        {
            self.gameObject.SetActive(!self.gameObject.activeSelf);
        }

        [Restores(TargetType, "GetDirection")]
        public static UIV_Actions.EDirection GetDirection(UIMenu_HUD self, LogicGroup.EInteractionType interactionType)
        {
            switch (interactionType)
            {
                case LogicGroup.EInteractionType.Primary_A:
                    return UIV_Actions.EDirection.Down;
                case LogicGroup.EInteractionType.Secondary_B:
                    return UIV_Actions.EDirection.Right;
                case LogicGroup.EInteractionType.Tertiary_Y:
                    return UIV_Actions.EDirection.Up;
                default:
                    throw new ArgumentOutOfRangeException("a_interactionType", interactionType, null);
            }
        }
    }
}
