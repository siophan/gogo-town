using System.Collections.Generic;
using Core.Common;
using Core.UI;
using Core.UI.Menus;
using Core.UI.Visuals.Actions;

namespace GGT.Recovery.States
{
    public static class RestoredActionPromptStateCodex
    {
        private const string TargetType = "Core.UI.Visuals.Actions.UIV_Action_PromptGroup";

        [Restores(TargetType, "CreateInternal")]
        public static void Create(UIV_Action_PromptGroup self)
        {
            self.__base_CreateInternal();
            self.m_visibility = new StateHandler<bool>(false, self.GetVisibilityState);
            self.m_visibility.OnChanged.AddListener(self.EVENT_HandleOnVisibilityChanged);
        }

        [Restores(TargetType, "OnDestroy")]
        public static void Destroy(UIV_Action_PromptGroup self)
        {
            self.__base_OnDestroy();
            if (self.m_visibility != null)
            {
                self.m_visibility.OnChanged.RemoveListener(self.EVENT_HandleOnVisibilityChanged);
            }
        }

        [Restores(TargetType, "EVENT_HandleOnVisibilityChanged")]
        public static void VisibilityChanged(UIV_Action_PromptGroup self, bool state)
        {
            self.Group.alpha = state ? 1f : 0f;
        }

        [Restores(TargetType, "GetVisibilityState")]
        public static bool Visibility(UIV_Action_PromptGroup self, List<bool> values)
        {
            bool visible = true;
            foreach (bool value in values)
            {
                // Native code enumerates every value even after the result becomes false.
                visible &= value;
            }
            return visible;
        }

        [Restores(TargetType, "OnActivateInternal")]
        public static void Activate(UIV_Action_PromptGroup self, bool saveDesiredState)
        {
            if (saveDesiredState)
            {
                self.m_desiredActiveState = (UIBehaviour.EState)2;
            }
            if (self.m_registerWithHUD && self.m_parent is UIMenu_HUD hud)
            {
                hud.m_dynamicActionLists.Add(self);
            }
        }

        [Restores(TargetType, "OnDeactivateInternal")]
        public static void Deactivate(UIV_Action_PromptGroup self, bool saveDesiredState)
        {
            if (saveDesiredState && self.m_desiredActiveState != 0)
            {
                self.m_desiredActiveState = (UIBehaviour.EState)1;
            }
            self.Clear();
            if (self.m_registerWithHUD && self.m_parent is UIMenu_HUD hud)
            {
                hud.m_dynamicActionLists.Remove(self);
            }
        }

        [Restores(TargetType, "Show")]
        public static void Show(UIV_Action_PromptGroup self, ref StateHandler.HandleId handle)
        {
            self.m_visibility.Set(ref handle, true);
        }

        [Restores(TargetType, "Hide")]
        public static void Hide(UIV_Action_PromptGroup self, ref StateHandler.HandleId handle)
        {
            self.m_visibility.Set(ref handle, false);
        }

        [Restores(TargetType, "OnTargetSet")]
        public static bool Target(UIV_Action_PromptGroup self, int target)
        {
            if (self.m_target == target)
            {
                return false;
            }
            self.m_target = target;
            self.OnTargetSetInternal(target);
            return true;
        }
    }
}
