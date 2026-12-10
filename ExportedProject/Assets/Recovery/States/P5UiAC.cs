using Core.Colours;
using Core.Common;
using Core.UI;
using Core.UI.Alignment;
using Core.UI.Components;
using Core.UI.Customisation;
using Core.UI.Style;
using Core.UI.Visuals;
using Core.UI.Visuals.Buttons;
using Core.UI.Visuals.Demo;
using Core.UI.Visuals.ItemList;
using Core.UI.Visuals.Notifications;
using Core.UI.Visuals.TabGroup;
using Core.UI.Visuals.Tables;
using DSO = Core.UI.Customisation.CustomisationDataSO;

namespace GGT.Recovery.States {
    // Pass par5, area "uiA": virtual hooks and interface stubs of the reusable UI widgets whose native body is a
    // bare return (or a constant false). Each was checked in the ISIL dump (Recovery/isil-annotated).
    public static class P5UiAC {
        [Restores("Core.UI.Alignment.UIC_Alignable", "OnAlignmentChangedInternal")]
        public static void UIC_Alignable_OnAlignmentChangedInternal(UIC_Alignable self, IAlignable.EHorizontal a_horizontal, IAlignable.EVertical a_vertical) { }

        [Restores("Core.UI.Alignment.UIV_Alignable", "OnAlignmentChangedInternal")]
        public static void UIV_Alignable_OnAlignmentChangedInternal(UIV_Alignable self, IAlignable.EHorizontal a_horizontal, IAlignable.EVertical a_vertical) { }

        [Restores("Core.UI.Components.UIC_AnchorToTransform", "SetLayoutHorizontal")]
        public static void AnchorToTransform_SetLayoutHorizontal(UIC_AnchorToTransform self) { }

        [Restores("Core.UI.Components.UIC_AnchorToTransform", "SetLayoutVertical")]
        public static void AnchorToTransform_SetLayoutVertical(UIC_AnchorToTransform self) { }

        [Restores("Core.UI.Visuals.Notifications.UIC_NotificationStyle_FX", "BeginTriggerInternal")]
        public static void NotificationStyleFX_BeginTriggerInternal(UIC_NotificationStyle_FX self) { }

        [Restores("Core.UI.Style.UIStyleManager", "OnGameExitInternal")]
        public static void StyleManager_OnGameExitInternal(UIStyleManager self) { }

        [Restores("Core.UI.Visuals.UIV_ActorBind", "BindsChanged")]
        public static void ActorBind_BindsChanged(UIV_ActorBind self) { }

        [Restores("Core.UI.Visuals.UIV_AssetBind`1", "BindsChanged")]
        public static void AssetBind_BindsChanged<T>(UIV_AssetBind<T> self) where T : ScriptableObjectWithGUID { }

        [Restores("Core.UI.Visuals.UIV_GenericBind`1", "BindsChanged")]
        public static void GenericBind_BindsChanged<T>(UIV_GenericBind<T> self) where T : class { }

        [Restores("Core.UI.Visuals.ItemList.UIV_Item`1", "OnSelectInternal")]
        public static void Item_OnSelectInternal<T>(UIV_Item<T> self, bool a_isSelected) where T : class { }

        [Restores("Core.UI.Visuals.ItemList.UIV_Item`1", "BindsChanged")]
        public static void Item_BindsChanged<T>(UIV_Item<T> self) where T : class { }

        [Restores("Core.UI.Visuals.Tables.UIC_DynamicTable`2", "OnSelectionChangeInternal")]
        public static void DynamicTable_OnSelectionChangeInternal<TData, TVisual>(UIC_DynamicTable<TData, TVisual> self) where TData : class where TVisual : UIVisualBase { }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "INPUT_OnSelectedInternal")]
        public static void ButtonWrapper_INPUT_OnSelectedInternal(UIV_ButtonWrapper self, bool a_isSelected) { }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "INPUT_OnHoverInternal")]
        public static void ButtonWrapper_INPUT_OnHoverInternal(UIV_ButtonWrapper self, bool a_isHovered) { }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "INPUT_OnPreSubmitInternal")]
        public static void ButtonWrapper_INPUT_OnPreSubmitInternal(UIV_ButtonWrapper self) { }

        [Restores("Core.UI.Visuals.Buttons.UIV_ButtonWrapper", "INPUT_OnSubmitInternal")]
        public static void ButtonWrapper_INPUT_OnSubmitInternal(UIV_ButtonWrapper self) { }

        [Restores("Core.UI.Visuals.Demo.UIV_Demo_StuffList", "Populate")]
        public static void DemoStuffList_Populate(UIV_Demo_StuffList self) { }

        [Restores("Core.UI.Visuals.Notifications.UIV_NotificationsBase", "OnAddInternal")]
        public static void NotificationsBase_OnAddInternal(UIV_NotificationsBase self, UIV_NotificationItemBase a_item) { }

        [Restores("Core.UI.Components.UIV_ScreenCursor", "TapInternal")]
        public static void ScreenCursor_TapInternal(UIV_ScreenCursor self, bool a_down) { }

        [Restores("Core.UI.Visuals.TabGroup.UIV_Tab", "RefreshInternal")]
        public static void Tab_RefreshInternal(UIV_Tab self) { }

        [Restores("Core.Colours.ColourPalette", "SetDefaultValues")]
        public static void ColourPalette_SetDefaultValues(ref ColourPalette self) { }

        // Colour and material options are never flagged as new in the customisation menu.
        [Restores("Core.UI.Customisation.CustomisationDataSO/ColourSection/_Contents", "IsUnseen")]
        public static bool ColourContents_IsUnseen(DSO.ColourSection._Contents self, int a_playerId, int a_index) => false;

        [Restores("Core.UI.Customisation.CustomisationDataSO/ColourSection/_Contents", "MarkAsSeen")]
        public static void ColourContents_MarkAsSeen(DSO.ColourSection._Contents self, int a_playerId, int a_index) { }

        [Restores("Core.UI.Customisation.CustomisationDataSO/MaterialSection/_Contents", "IsUnseen")]
        public static bool MaterialContents_IsUnseen(DSO.MaterialSection._Contents self, int a_playerId, int a_index) => false;

        [Restores("Core.UI.Customisation.CustomisationDataSO/MaterialSection/_Contents", "MarkAsSeen")]
        public static void MaterialContents_MarkAsSeen(DSO.MaterialSection._Contents self, int a_playerId, int a_index) { }
    }
}
