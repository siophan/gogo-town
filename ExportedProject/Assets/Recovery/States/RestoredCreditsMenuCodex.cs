using System.Collections.Generic;
using Core.UI;
using Core.UI.Menus.Credits;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredCreditsMenuCodex
    {
        private const string Target = "Core.UI.Menus.Credits.UIMenu_Credits";

        [Restores(Target, ".ctor")]
        public static void Construct(UIMenu_Credits self)
        {
            self.m_spacing = 5f;
            self.m_scrollRate = .001f;
            self.m_headers = new List<UIV_Credits_Entry>();
            self.m_subHeaders = new List<UIV_Credits_Entry>();
            self.m_entries = new List<UIV_Credits_Entry>();
            self.m_splitEntries = new List<UIV_Credits_SplitEntry>();
            self.m_columnEntries = new List<UIV_Credits_ColumnEntry>();
            self.m_imageEntries = new List<UIV_Credits_ImageEntry>();
            self.m_textImageEntries = new List<UIV_Credits_TextImageEntry>();
        }

        [Restores(Target, "CreateInternal")]
        public static void Create(UIMenu_Credits self)
        {
            GGT.Recovery.UI.RestoredUIMenuController.CreateInternal(self);
        }

        [Restores(Target, "OnActivateInternal")]
        public static void Activate(UIMenu_Credits self, bool saveDesiredState)
        {
            GGT.Recovery.UI.RestoredUIMenuController.OnActivateInternal(self, saveDesiredState);
            self.Generate();
            self.m_autoScroll = true;
            self.m_scrollRect.verticalNormalizedPosition = 1f;
            self.m_prevValue = 1f;
        }

        [Restores(Target, "DoUpdateInternal")]
        public static void Update(UIMenu_Credits self, float deltaTime)
        {
            GGT.Recovery.UI.RestoredUIMenuController.DoUpdateInternal(self, deltaTime);
            if (self.m_scrollRect.verticalNormalizedPosition > self.m_prevValue)
            {
                self.m_autoScroll = false;
            }
            if (self.m_autoScroll)
            {
                self.m_scrollRect.verticalNormalizedPosition -= deltaTime * self.m_scrollRate;
                self.m_prevValue = self.m_scrollRect.verticalNormalizedPosition;
            }
        }

        [Restores(Target, "ReturnAll")]
        public static void ReturnAll(UIMenu_Credits self)
        {
            self.ReturnAllChildren(self.m_headerEntry, ref self.m_headers);
            self.ReturnAllChildren(self.m_subHeaderEntry, ref self.m_subHeaders);
            self.ReturnAllChildren(self.m_defaultEntry, ref self.m_entries);
            self.ReturnAllChildren(self.m_splitEntryPrefab, ref self.m_splitEntries);
            self.ReturnAllChildren(self.m_columnEntryPrefab, ref self.m_columnEntries);
            self.ReturnAllChildren(self.m_imageEntryPrefab, ref self.m_imageEntries);
            self.ReturnAllChildren(self.m_textImageEntryPrefab, ref self.m_textImageEntries);
        }

        [Restores(Target, "Generate")]
        public static void Generate(UIMenu_Credits self)
        {
            self.ReturnAll();
            float position = -Screen.height * .75f;
            foreach (var data in self.m_defaultCredits.Credits)
            {
                float spacingMultiplier = data.SpacingMultiplier;
                RectTransform rect = null;
                switch (data)
                {
                    case CreditsSO.Space space:
                        position -= self.m_spacing + self.m_spacing;
                        break;
                    case CreditsSO.Role role:
                    {
                        var entry = self.CreatePooledChild(self.m_defaultEntry, self.m_contentContainer);
                        entry.Set("<b>" + role.Title + "</b>");
                        self.m_entries.Add(entry);
                        rect = entry.RectTransform;
                        rect.anchoredPosition = new Vector2(0f, position);
                        foreach (string name in role.Entries)
                        {
                            position -= rect.rect.height;
                            entry = self.CreatePooledChild(self.m_defaultEntry, self.m_contentContainer);
                            entry.Set(name);
                            self.m_entries.Add(entry);
                            rect = entry.RectTransform;
                            rect.anchoredPosition = new Vector2(0f, position);
                        }
                        spacingMultiplier = 4f;
                        break;
                    }
                    case CreditsSO.LocalizedSubHeader localizedSubHeader:
                    {
                        var entry = self.CreatePooledChild(self.m_subHeaderEntry, self.m_contentContainer);
                        entry.Set(localizedSubHeader);
                        self.m_subHeaders.Add(entry);
                        rect = entry.RectTransform;
                        break;
                    }
                    case CreditsSO.LocalizedHeader localizedHeader:
                    {
                        var entry = self.CreatePooledChild(self.m_headerEntry, self.m_contentContainer);
                        entry.Set(localizedHeader);
                        self.m_headers.Add(entry);
                        rect = entry.RectTransform;
                        break;
                    }
                    case CreditsSO.SubHeader subHeader:
                    {
                        var entry = self.CreatePooledChild(self.m_subHeaderEntry, self.m_contentContainer);
                        entry.Set(subHeader);
                        self.m_subHeaders.Add(entry);
                        rect = entry.RectTransform;
                        break;
                    }
                    case CreditsSO.Header header:
                    {
                        var entry = self.CreatePooledChild(self.m_headerEntry, self.m_contentContainer);
                        entry.Set(header);
                        self.m_headers.Add(entry);
                        rect = entry.RectTransform;
                        break;
                    }
                    case CreditsSO.Entry text:
                    {
                        var entry = self.CreatePooledChild(self.m_defaultEntry, self.m_contentContainer);
                        entry.Set(text);
                        self.m_entries.Add(entry);
                        rect = entry.RectTransform;
                        break;
                    }
                    case CreditsSO.SplitEntry split:
                    {
                        var entry = self.CreatePooledChild(self.m_splitEntryPrefab, self.m_contentContainer);
                        entry.Set(split);
                        self.m_splitEntries.Add(entry);
                        rect = entry.RectTransform;
                        break;
                    }
                    case CreditsSO.ColumnEntry column:
                    {
                        var entry = self.CreatePooledChild(self.m_columnEntryPrefab, self.m_contentContainer);
                        entry.Set(column);
                        self.m_columnEntries.Add(entry);
                        rect = entry.RectTransform;
                        break;
                    }
                    case CreditsSO.ImageTextEntry imageText:
                    {
                        var entry = self.CreatePooledChild(self.m_textImageEntryPrefab, self.m_contentContainer);
                        entry.Set(imageText);
                        self.m_textImageEntries.Add(entry);
                        rect = entry.RectTransform;
                        break;
                    }
                    case CreditsSO.ImageEntry image:
                    {
                        var entry = self.CreatePooledChild(self.m_imageEntryPrefab, self.m_contentContainer);
                        entry.Set(image);
                        self.m_imageEntries.Add(entry);
                        rect = entry.RectTransform;
                        break;
                    }
                }
                if (rect)
                {
                    rect.anchoredPosition = new Vector2(0f, position);
                    position -= rect.rect.height + self.m_spacing * spacingMultiplier;
                }
            }
            float bottomPadding = Screen.height * .5f;
            var trailingEntry = self.CreatePooledChild(self.m_defaultEntry, self.m_contentContainer);
            trailingEntry.Set(string.Empty);
            trailingEntry.RectTransform.anchoredPosition = new Vector2(0f, position - bottomPadding);
            UILayoutHelper.FitContents(self.m_contentContainer, 0f, true, false);
        }

        [Restores("Core.UI.Menus.Credits.UIV_Credits_ImageEntry", "OnSetInternal")]
        public static void SetImage(UIV_Credits_ImageEntry self)
        {
            self.m_image.Load(self.Data.Image);
        }

        [Restores("Core.UI.Menus.Credits.UIV_Credits_TextImageEntry", "OnSetInternal")]
        public static void SetImageText(UIV_Credits_TextImageEntry self)
        {
            self.m_image.Load(self.Data.Image);
            self.m_text.text = self.Data.Label;
        }
    }
}
