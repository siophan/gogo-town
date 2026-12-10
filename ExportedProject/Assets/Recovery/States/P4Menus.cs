using Core.Tools.Extensions;
using Core.UI.Menus;
using Core.UI.Menus.FrontEnd;
using Core.UI.Menus.Phone;
using Core.UI.Menus.PlaceStructure;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par4, area "menus": the remainder of Core.UI.Menus.Phone / Manage / ManageV2 / Storage / PlaceStructure /
    // FrontEnd and UIMenu_ActorBind after the earlier menu passes (R9Phone*, R9Manage*, R9Storage*, R9Place*, Codex).
    // Translated from the native disassembly (ISIL + Ghidra pseudocode of CursorTest.Awake).
    //
    // Deliberately NOT here (see the pass report):
    //  - auto-property accessors (every get_/set_ of the todo list is a compiler-generated accessor whose baseline
    //    body already reads / writes its backing field);
    //  - the `<>c` / `<>c__DisplayClass` lambdas: the weaver needs the closure type as the helper's first parameter,
    //    and every owning method is already restored with its own C# lambda, so the native closures are unreachable.
    public static class P4Menus {
        const string PS = "Core.UI.Menus.PlaceStructure.";

        // ---------------- Core.UI.Menus.Phone.CursorTest ----------------

        // Native: MonoBehaviour..ctor only (no field initialisers).
        [Restores("Core.UI.Menus.Phone.CursorTest", ".ctor")]
        public static void CursorTest_Ctor(CursorTest self) { }

        // Encapsulates every child of the pan container into one Rect (starting from a zero Rect), activates the
        // phone cursor and puts it in pan mode over that area. The child is cast with a plain castclass
        // (InvalidCastException for a non-RectTransform child, null passes through).
        [Restores("Core.UI.Menus.Phone.CursorTest", "Awake")]
        public static void CursorTest_Awake(CursorTest self) {
            Rect area = default;
            for (int i = 0; i < self.m_panContainer.childCount; i++)
                area = area.Encapsulate((RectTransform)self.m_panContainer.GetChild(i));
            self.m_phone.Activate(true);
            self.m_phone.SetPanMode(area, self.m_panContainer, self.m_panContainer, null);
        }

        // Virtual call, slot 45 (UIBehaviour.DoUpdateInternal; UIV_ScreenCursor overrides it).
        [Restores("Core.UI.Menus.Phone.CursorTest", "Update")]
        public static void CursorTest_Update(CursorTest self) {
            self.m_phone.DoUpdateInternal(Time.deltaTime);
        }

        // ---------------- Core.UI.Menus.UIMenu_ActorBind ----------------

        // Native body is a bare return (virtual hook for subclasses).
        [Restores("Core.UI.Menus.UIMenu_ActorBind", "BindsChanged")]
        public static void ActorBind_BindsChanged(UIMenu_ActorBind self) { }

        // ---------------- Core.UI.Menus.FrontEnd ----------------

        // Native: UIMenuController..ctor only.
        [Restores("Core.UI.Menus.FrontEnd.UIMenu_FrontEndBase", ".ctor")]
        public static void FrontEndBase_Ctor(UIMenu_FrontEndBase self) { }

        // Native: UIMenuController..ctor only (UIMenu_FrontEnd derives from UIMenuController directly).
        [Restores("Core.UI.Menus.FrontEnd.UIMenu_FrontEnd", ".ctor")]
        public static void FrontEnd_Ctor(UIMenu_FrontEnd self) { }

        // ---------------- Core.UI.Menus.PlaceStructure ----------------

        // Native: MonoBehaviour..ctor only.
        [Restores(PS + "UIV_DesireItemRating", ".ctor")]
        public static void DesireItemRating_Ctor(UIV_DesireItemRating self) { }

        // Native: UIVisualBase..ctor only.
        [Restores(PS + "UIV_PlaceStructureHoverInfo", ".ctor")]
        public static void HoverInfo_Ctor(UIV_PlaceStructureHoverInfo self) { }

        // Native: UIVisualBase..ctor only.
        [Restores(PS + "UIV_PlaceStructureRebuyPanel", ".ctor")]
        public static void RebuyPanel_Ctor(UIV_PlaceStructureRebuyPanel self) { }

        // Native: UIVisualBase..ctor only.
        [Restores(PS + "UIV_PlaceStructureResourcePanelItem", ".ctor")]
        public static void ResourcePanelItem_Ctor(UIV_PlaceStructureResourcePanelItem self) { }

        // Native: UIVisualBase..ctor only.
        [Restores(PS + "UIV_SpendAlerts", ".ctor")]
        public static void SpendAlerts_Ctor(UIV_SpendAlerts self) { }

        // Native: MonoBehaviour..ctor only.
        [Restores(PS + "UI_SpendAlertItem", ".ctor")]
        public static void SpendAlertItem_Ctor(UI_SpendAlertItem self) { }
    }
}
