using System.Text;
using Core.UI;
using Core.UI.Components;
using Core.UI.Visuals.Tables;

namespace GGT.Recovery.States
{
    public static class RestoredDynamicTableVisibleCodex
    {
        private const string Owner = "Core.UI.Visuals.Tables.UIC_DynamicTable`2";

        [Restores(Owner, "IsFullyVisible")]
        public static bool IsFullyVisible<TData,TVisual>(UIC_DynamicTable<TData,TVisual> self, int index)
            where TData : class where TVisual : UIVisualBase =>
            self.TryGetActiveItem(index, out var item) &&
            UIC_ScrollToSelection.IsFullyVisible(UIC_ScrollToSelection.EDirection.Vertical, item.Visual.gameObject, self.m_scrollRect);

        [Restores(Owner, "PrintVisibleIndexes")]
        public static string PrintVisibleIndexes<TData,TVisual>(UIC_DynamicTable<TData,TVisual> self)
            where TData : class where TVisual : UIVisualBase
        {
            var result = new StringBuilder();
            foreach (var item in self.m_activeItems)
            {
                result.Append(item.DataIndex);
                result.Append(", ");
            }
            if (result.Length != 0) result.Length -= 2;
            return result.ToString();
        }
    }
}
