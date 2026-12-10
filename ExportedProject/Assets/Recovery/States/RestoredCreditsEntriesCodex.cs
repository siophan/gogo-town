using System;
using Core.Localization;
using Core.UI.Menus.Credits;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredCreditsEntriesCodex
    {
        [Restores("Core.UI.Menus.Credits.UIV_Credits_Base`1", "Set")]
        public static void Set<T>(UIV_Credits_Base<T> self, T data) where T : CreditsSO.CreditsElement
        {
            self.Data = data;
            self.OnSetInternal();
        }

        [Restores("Core.UI.Menus.Credits.UIV_Credits_Entry", "OnSetInternal")]
        public static void SetEntry(UIV_Credits_Entry self)
        {
            self.m_label.text = self.Data.GetText();
        }

        [Restores("Core.UI.Menus.Credits.UIV_Credits_Entry", "Set")]
        public static void SetText(UIV_Credits_Entry self, string text)
        {
            self.m_label.text = text;
        }

        [Restores("Core.UI.Menus.Credits.CreditsSO/LocalizedHeader", "GetText")]
        public static string LocalizedHeader(CreditsSO.LocalizedHeader self)
        {
            return new LocalizedString(self.Text).GetTranslation();
        }

        [Restores("Core.UI.Menus.Credits.CreditsSO/ColumnEntry", "GetColumns")]
        public static string[][] GetColumns(CreditsSO.ColumnEntry self)
        {
            var columns = new string[3][];
            int rowsPerColumn = Mathf.CeilToInt(self.Entries.Length / 3f);
            for (int column = 0; column < 3; column++)
            {
                int start = column * rowsPerColumn;
                int count = Mathf.Clamp(self.Entries.Length - start, 0, rowsPerColumn);
                columns[column] = new string[count];
                if (count > 0)
                {
                    Array.Copy(self.Entries, start, columns[column], 0, count);
                }
            }
            return columns;
        }

        [Restores("Core.UI.Menus.Credits.UIV_Credits_SplitEntry", "OnSetInternal")]
        public static void SetSplit(UIV_Credits_SplitEntry self)
        {
            self.m_leftText.text = string.Join("\n", self.Data.Left);
            self.m_rightText.text = string.Join("\n", self.Data.Right);
            float leftHeight = self.m_leftText.GetPreferredValues().y;
            float rightHeight = self.m_rightText.GetPreferredValues().y;
            float height = leftHeight >= rightHeight ? leftHeight : rightHeight;
            self.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }

        [Restores("Core.UI.Menus.Credits.UIV_Credits_ColumnEntry", "OnSetInternal")]
        public static void SetColumns(UIV_Credits_ColumnEntry self)
        {
            string[][] columns = self.Data.GetColumns();
            self.m_column0.text = string.Join("\n", columns[0]);
            self.m_column1.text = string.Join("\n", columns[1]);
            self.m_column2.text = string.Join("\n", columns[2]);
            float firstHeight = self.m_column0.GetPreferredValues().y;
            float secondHeight = self.m_column1.GetPreferredValues().y;
            float thirdHeight = self.m_column2.GetPreferredValues().y;
            float otherHeight = secondHeight > thirdHeight ? secondHeight : thirdHeight;
            float height = firstHeight > otherHeight ? firstHeight : otherHeight;
            self.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }
    }
}
