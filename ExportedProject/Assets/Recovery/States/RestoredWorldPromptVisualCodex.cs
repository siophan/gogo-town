using Core.UI;
using Core.UI.Visuals.WorldPrompt;
using Core.Visuals.Types;
using Core.Visuals.Types.Components;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredWorldPromptVisualCodex
    {
        private const string TargetType = "Core.UI.Visuals.WorldPrompt.UIV_Prompt";

        [Restores(TargetType, "get_BindTarget")]
        public static ActorVisual BindTarget(UIV_Prompt self)
        {
            return UIV_Prompt.__bf_BindTarget(self);
        }

        [Restores(TargetType, "set_BindTarget")]
        public static void SetBindTarget(UIV_Prompt self, ActorVisual target)
        {
            UIV_Prompt.__bf_BindTarget(self) = target;
        }

        [Restores(TargetType, "OnReturnToPoolInternal")]
        public static void ReturnToPool(UIV_Prompt self)
        {
            self.BindTarget = null;
            self.m_cachedTransform = null;
            self.m_desiredActiveState = UIBehaviour.EState.None;
            self.Deactivate(true);
        }

        [Restores(TargetType, "OnTakenFromPoolInternal")]
        public static void TakenFromPool(UIV_Prompt self)
        {
            self.Activate(true);
        }

        [Restores(TargetType, "SetSprite")]
        public static void SetSprite(UIV_Prompt self, Sprite sprite, bool showBacking)
        {
            self.m_image.sprite = sprite;
            self.m_backing.enabled = showBacking;
        }

        [Restores(TargetType, "DoLateUpdateInternal")]
        public static void LateUpdate(UIV_Prompt self, float deltaTime)
        {
            if (!self.m_cachedTransform)
            {
                self.m_cachedTransform = ActorVisualUIAttachPosition.GetAttachPosition(self.BindTarget);
            }

            Vector3 position = self.m_cachedTransform.position + self.m_worldOffset;
            if (self.TryGetVisualToScreenPoint(position, out Vector2 screenPosition))
            {
                self.Group.alpha = 1f;
                self.transform.position = new Vector3(screenPosition.x, screenPosition.y, 0f) + self.m_screenOffset;
            }
            else
            {
                self.Group.alpha = 0f;
            }
        }
    }
}
