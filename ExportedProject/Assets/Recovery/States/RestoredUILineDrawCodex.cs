using System;
using Core.UI.Visuals;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredUILineDrawCodex
    {
        private const string TargetType = "Core.UI.Visuals.UIV_LineDraw";

        [Restores(TargetType, ".ctor")]
        public static void Construct(UIV_LineDraw self)
        {
            self.m_lineWidth = 32f;
            self.m_lineOvershoot = 16f;
        }

        [Restores(TargetType, "CreateInternal")]
        public static void Create(UIV_LineDraw self)
        {
            GGT.Recovery.UI.RestoredUIVisualBase.CreateInternal(self);
        }

        [Restores(TargetType, "DisposeInternal")]
        public static void Dispose(UIV_LineDraw self)
        {
            self.DeregisterTransition();
        }

        [Restores(TargetType, "TestDraw")]
        public static void TestDraw(UIV_LineDraw self)
        {
            self.SetLineDraw(self.testA.anchoredPosition, self.testB.anchoredPosition);
        }

        [Restores(TargetType, "SetLineDraw")]
        public static void SetLineDraw(UIV_LineDraw self, Vector2 pointA, Vector2 pointB)
        {
            pointA += Vector2.zero;
            pointB += Vector2.zero;
            int textureHeight = self.m_lineImage.sprite.texture.height;
            int textureWidth = self.m_lineImage.sprite.texture.width;
            Vector2 difference = pointA - pointB;
            float distance = (float)Math.Sqrt(difference.x * difference.x + difference.y * difference.y);
            float scale = distance >= textureWidth ? 1f : distance / textureWidth;
            float scaledWidth = self.m_lineWidth * scale;
            float lengthWithOvershoot = distance + (self.m_lineOvershoot + self.m_lineOvershoot) * scale;

            self.m_lineRectTransform.anchoredPosition = (pointA + pointB) * 0.5f;
            self.m_lineRectTransform.sizeDelta = new Vector2(lengthWithOvershoot, scaledWidth);
            // Native uses atan(y/x), not atan2, and assigns world rotation.
            float angle = Mathf.Atan(difference.y / difference.x) * 180f / Mathf.PI;
            self.m_lineRectTransform.rotation = Quaternion.Euler(0f, 0f, angle);
            if (self.m_lineImage.sprite)
            {
                self.m_lineImage.pixelsPerUnitMultiplier = Mathf.Max(0.01f, textureHeight / (scale * self.m_lineWidth));
            }
            self.Activate(true);
        }
    }
}
