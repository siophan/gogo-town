using System.Collections.Generic;
using Core.UI;
using UnityEngine;
using UnityEngine.UI;

namespace GGT.Recovery.States
{
    public static class RestoredTownInfoTransformNavigationCodex
    {
        [Restores("Core.UI.UINavigationHelper", "VerticalNavigation")]
        public static GameObject Vertical(Transform container, bool clearExisting)
        {
            using (ThreadSafeListPool<Selectable>.Get(out List<Selectable> selectables))
            {
                for (int index = 0; index < container.childCount; index++)
                {
                    if (container.GetChild(index).gameObject.TryGetComponent<Selectable>(out var selectable))
                        selectables.Add(selectable);
                }
                UINavigationHelper.VerticalNavigation<Selectable>(selectables, 1, clearExisting);
                return selectables.Count > 0 ? selectables[0].gameObject : null;
            }
        }
    }
}
