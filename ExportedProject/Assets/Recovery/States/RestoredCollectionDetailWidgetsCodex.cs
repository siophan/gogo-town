using Core.Calendar;
using Core.Localization;
using Core.Managers;
using Core.Spawning;
using Core.Types;
using Core.UI.Menus.NPCRequests;
using Core.UI.Menus.Treasure;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredCollectionDetailWidgetsCodex
    {
        const string Bar = "Core.UI.Menus.Treasure.UIV_StaticTreasureBar";

        [Restores(Bar, ".ctor")]
        public static void Construct(UIV_StaticTreasureBar self) => self.m_fallbackWidth = 220f;

        [Restores(Bar, "get_LabelTransform")]
        public static RectTransform GetLabel(UIV_StaticTreasureBar self)
        {
            if (!self.m_labelTransform) self.m_labelTransform = self.m_label.transform as RectTransform;
            return self.m_labelTransform;
        }

        [Restores(Bar, "GetPercentForValue")]
        public static float Percent(UIV_StaticTreasureBar self, float value) => (value - self.m_range.Min) / (self.m_range.Max - self.m_range.Min);

        [Restores(Bar, "get_Width")]
        public static float Width(UIV_StaticTreasureBar self)
        {
            float width = self.m_bg.rect.width;
            return width == 0f ? self.m_fallbackWidth : width;
        }

        [Restores(Bar, "Set")]
        public static void Set(UIV_StaticTreasureBar self, IntRange range, int value, int best, LocalizedString presentation)
        {
            self.m_range = range;
            self.m_targetValue = value;
            self.m_presentationString = presentation;
            self.m_arrow.transform.localScale = Vector3.one;
            self.m_label.transform.localScale = Vector3.one;
            float width = self.Width;
            float percent = self.GetPercentForValue(best);
            self.m_bestBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                (float)(range.Max - best) / (range.Max - range.Min) * width);
            self.m_bestBar.anchoredPosition = new Vector2(width * percent, 0);
            self.SetMarker(value);
        }

        [Restores(Bar, "SetMarker")]
        public static void Marker(UIV_StaticTreasureBar self, float value)
        {
            float x = self.Width * self.GetPercentForValue(value);
            self.m_arrow.anchoredPosition = new Vector2(x, self.m_arrow.anchoredPosition.y);
            var label = self.LabelTransform;
            label.anchoredPosition = new Vector2(x, label.anchoredPosition.y);
            self.m_presentationString.SetParameter("VALUE", LocalizationUtils.FormatNumber(Mathf.FloorToInt(value)));
            self.m_label.Set(self.m_presentationString);
        }

        [Restores("Core.UI.Menus.NPCRequests.UIV_NPCRequestItem", "Set")]
        public static void SetRequest(UIV_NPCRequestItem self, int target, NPCJoinRequest parent, NPCJoinRequest.Request request)
        {
            self.m_requestParent = parent;
            self.m_request = request;
            self.m_label.Set(request.DisplayText);
            self.m_star.SetActive(request.CanMeetRequest(self.OwnerActorId, target, SingletonManager<CalendarManager>.Instance.m_time));
        }
    }
}
