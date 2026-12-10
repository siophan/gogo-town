using System.Collections.Generic;
using Core.Localization.Libraries;
using Core.UI;
using Core.UISelection;
using Core.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace GGT.Recovery.Menus {
    // Pass 10, area uibase: UINavigationHelper.BuildGridNavigation and Core.Localization.Libraries.JSONStringLibrary.
    public static class R10UIBaseNav {
        [Restores("Core.UI.UINavigationHelper", "BuildGridNavigation")]
        public static void BuildGridNavigation(Transform a_transform, bool a_findInactive) {
            int childCount = a_transform.childCount;
            List<Selectable> selectables = new List<Selectable>();
            for (int i = 0; i < childCount; i++) {
                Selectable selectable = a_transform.GetChild(i).GetComponent<Selectable>();
                if (!selectable) continue;
                Navigation navigation = selectable.navigation;
                navigation.mode = Navigation.Mode.Explicit;
                navigation.selectOnDown = null;
                navigation.selectOnUp = null;
                navigation.selectOnLeft = null;
                navigation.selectOnRight = null;
                selectable.navigation = navigation;
                selectables.Add(selectable);
            }
            foreach (Selectable selectable in selectables) {
                Navigation navigation = selectable.navigation;
                if (!navigation.selectOnDown)
                    navigation.selectOnDown = selectable.FindSelectable(new Vector3(0f, -1f, 0f), selectables);
                if (!navigation.selectOnUp)
                    navigation.selectOnUp = selectable.FindSelectable(new Vector3(0f, 1f, 0f), selectables);
                if (!navigation.selectOnLeft)
                    navigation.selectOnLeft = selectable.FindSelectable(new Vector3(-1f, 0f, 0f), selectables);
                if (!navigation.selectOnRight)
                    navigation.selectOnRight = selectable.FindSelectable(new Vector3(1f, 0f, 0f), selectables);
                selectable.navigation = navigation;
            }
        }

        [Restores("Core.Localization.Libraries.JSONStringLibrary", ".ctor")]
        public static void JSONStringLibrary_Ctor(JSONStringLibrary self, string a_json) {
            JSONStringLibrary.__f_m_sourceData(self) = JsonUtility.FromJson<Dictionary<string, object>>(a_json);
            JSONStringLibrary.__f_m_data(self) = new Dictionary<UID, string>();
            foreach (KeyValuePair<string, object> pair in JSONStringLibrary.__f_m_sourceData(self)) {
                string value = (string)pair.Value;
                JSONStringLibrary.__f_m_data(self).Add(UID.Create(pair.Key), value);
            }
        }

        [Restores("Core.Localization.Libraries.JSONStringLibrary", "AddToRuntimeLibrary")]
        public static void JSONStringLibrary_AddToRuntimeLibrary(JSONStringLibrary self, RuntimeLibrary a_runtimeLibrary) {
            foreach (KeyValuePair<UID, string> pair in JSONStringLibrary.__f_m_data(self))
                a_runtimeLibrary.AddEntry(pair.Key, pair.Value);
        }
    }
}
