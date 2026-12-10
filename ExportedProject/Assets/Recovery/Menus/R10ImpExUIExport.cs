using System;
using System.Collections.Generic;
using Core.GameData;
using Core.ImportExport;
using Core.ImportExport.UI;
using Core.Networking;
using Core.Pooling;
using Core.UI;
using Core.UI.Alignment;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using Core.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace GGT.Recovery.Menus
{
    // Native: UIMenu_ExportItemGroup.txt (m_alignment +120, m_bgContainer +128, m_container +136, m_canNavigate +144,
    // m_headerSize +148, m_padding +152, m_items +160, m_itemPrefab +168, m_isActive +176, OnItemSubmitted +184),
    // UIMenu_PhoneApp_Export.txt (m_activeContainer +232, m_noBuildingContainer +240, m_inspectPanel +248, m_itemPrefab +256,
    // m_selectionContainer +264, m_activeGroup +272, m_pendingGroup +280, m_itemPadding +288, m_selectableGroup +296).
    public static class R10ImpExUIExport
    {
        const string Group = "Core.ImportExport.UI.UIMenu_ExportItemGroup";
        const string App = "Core.ImportExport.UI.UIMenu_PhoneApp_Export";

        // ---------------------------------------------------------------- UIMenu_ExportItemGroup

        [Restores(Group, ".ctor")]
        public static void Group_Ctor(UIMenu_ExportItemGroup self)
        {
            self.m_canNavigate = true;
            self.m_headerSize = 25f;
            self.m_padding = 5f;
            self.m_items = new List<UIVisual_ExportItem>();
            self.OnItemSubmitted = new Callback<UIVisual_ExportItem>();
        }

        [Restores(Group, "Align")]
        public static void Group_Align(UIMenu_ExportItemGroup self)
        {
            switch (self.m_alignment)
            {
                case UIMenu_ExportItemGroup.EAlignment.Vertical: self.AlignVertically(); break;
                case UIMenu_ExportItemGroup.EAlignment.Horizontal: self.AlignHorizontally(); break;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(Group, "AlignVertically")]
        public static void Group_AlignVertically(UIMenu_ExportItemGroup self)
        {
            Vector2 size = UILayoutHelper.AlignVertically(self.m_container, self.m_padding, 0f, false, true);
            if (self.m_canNavigate)
            {
                // native body here = the body of that overload: 0x1800D3CB0(list, converter) then VerticalNavigation<Selectable>(IList, 1, false)
                UINavigationHelper.VerticalNavigation(self.m_items, s => s.Selectable, 1, false); // approx: inlined UINavigationHelper.VerticalNavigation<T>(List<T>, Converter<T, Selectable>, int, bool)
            }
            if (self.m_bgContainer != null)
                self.m_bgContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, self.m_padding + self.m_padding + size.y); // approx: inlined RectTransform.SetSizeWithCurrentAnchors
            self.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                size.y + self.m_headerSize + (self.m_padding + self.m_padding)); // approx: inlined RectTransform.SetSizeWithCurrentAnchors
        }

        [Restores(Group, "AlignHorizontally")]
        public static void Group_AlignHorizontally(UIMenu_ExportItemGroup self)
        {
            Vector2 size = UILayoutHelper.AlignHorizontally(self.m_container, self.m_padding, 0f, true, false);
            if (self.m_canNavigate)
            {
                // native body here = the body of that overload: 0x1800D3CB0(list, converter) then HorizontalNavigation<Selectable>(IList)
                UINavigationHelper.HorizontalNavigation(self.m_items, s => s.Selectable); // approx: inlined UINavigationHelper.HorizontalNavigation<T>(List<T>, Converter<T, Selectable>)
            }
            if (self.m_bgContainer != null)
                self.m_bgContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, self.m_padding + self.m_padding + size.x);
            self.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                size.x + self.m_headerSize + (self.m_padding + self.m_padding)); // approx: inlined RectTransform.SetSizeWithCurrentAnchors
        }

        [Restores(Group, "OnDeactivateInternal")]
        public static void Group_OnDeactivateInternal(UIMenu_ExportItemGroup self, bool a_saveDesiredState)
        {
            // inlined UIVisualBase.OnDeactivateInternal
            if (a_saveDesiredState && self.m_desiredActiveState != UIBehaviour.EState.None)
                self.m_desiredActiveState = UIBehaviour.EState.False;
            self.m_parent.ReturnAllChildren(self.m_itemPrefab, ref self.m_items);
        }

        [Restores(Group, "RefreshAll")]
        public static void Group_RefreshAll(UIMenu_ExportItemGroup self)
        {
            self.m_parent.ReturnAllChildren(self.m_itemPrefab, ref self.m_items);
            ImportExportSO source = GameDataManager.Instance.m_importExport.Source;
            int count = self.m_isActive ? source.NumActiveExportSlots : source.NumExportSlots;
            for (int i = 0; i < count; i++)
            {
                UIVisual_ExportItem item = self.m_parent.CreatePooledChild(self.m_itemPrefab, (Transform)self.m_container);
                self.m_items.Add(item);
                if (item.m_buttonWrapper != null)
                    item.m_buttonWrapper.OnSubmitted.AddListener(self.INPUT_OnSubmitted);
            }
            // inlined Align()
            switch (self.m_alignment)
            {
                case UIMenu_ExportItemGroup.EAlignment.Vertical: self.AlignVertically(); break;
                case UIMenu_ExportItemGroup.EAlignment.Horizontal: self.AlignHorizontally(); break;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(Group, "INPUT_OnSubmitted")]
        public static void Group_INPUT_OnSubmitted(UIMenu_ExportItemGroup self, UIV_ButtonWrapper a_obj)
        {
            UIVisual_ExportItem item = self.GetItem(a_obj);
            if (item != null) self.OnItemSubmitted?.Invoke(item);
        }

        [Restores(Group, "GetItem")]
        public static UIVisual_ExportItem Group_GetItem(UIMenu_ExportItemGroup self, UIV_ButtonWrapper a_wrapper)
        {
            foreach (UIVisual_ExportItem item in self.m_items)
            {
                if (item.m_buttonWrapper == a_wrapper) return item;
            }
            return null;
        }

        [Restores(Group, "Init")]
        public static void Group_Init(UIMenu_ExportItemGroup self, UIVisual_ExportItem a_itemPrefab, bool a_isActive)
        {
            self.m_itemPrefab = a_itemPrefab;
            self.m_isActive = a_isActive;
        }

        [Restores(Group, "GetSelectables")]
        public static void Group_GetSelectables(UIMenu_ExportItemGroup self, ref List<Selectable> a_value)
        {
            foreach (UIVisual_ExportItem item in self.m_items)
            {
                if (item.m_buttonWrapper != null) a_value.Add(item.m_buttonWrapper.Button);
            }
        }

        [Restores(Group, "GetFirstValidSelectable")]
        public static GameObject Group_GetFirstValidSelectable(UIMenu_ExportItemGroup self)
        {
            foreach (UIVisual_ExportItem item in self.m_items)
            {
                if (item.m_buttonWrapper != null && item.IsValidTarget)
                    return item.m_buttonWrapper.Button.gameObject;
            }
            return null;
        }

        [Restores(Group, "OnAlignmentChanged")]
        public static void Group_OnAlignmentChanged(UIMenu_ExportItemGroup self, IAlignable.EHorizontal a_horizontal, IAlignable.EVertical a_vertical)
        {
            self.Align();
            self.m_container.anchoredPosition = new Vector2(0f, 0f);
            foreach (UIVisual_ExportItem item in self.m_items)
            {
                // IAlignable interface slot 8 = Align(EHorizontal, EVertical)
                item.GetComponent<IAlignable>().Align(IAlignable.EHorizontal.NotSet, a_vertical);
            }
        }

        // ---------------------------------------------------------------- UIMenu_PhoneApp_Export

        [Restores(App, "TryBack")]
        public static bool App_TryBack(UIMenu_PhoneApp_Export self)
        {
            if (!self.m_inspectPanel.IsActive()) return true;
            self.m_inspectPanel.Deactivate(true);
            self.RefreshSelection();
            self.m_selectableGroup.ResumeSelection();
            return false;
        }

        [Restores(App, "CreateInternal")]
        public static void App_CreateInternal(UIMenu_PhoneApp_Export self)
        {
            self.__base_CreateInternal();
            // inlined UIMenu_ExportItemGroup.Init x2
            self.m_activeGroup.m_itemPrefab = self.m_itemPrefab;
            self.m_activeGroup.m_isActive = true;
            self.m_pendingGroup.m_itemPrefab = self.m_itemPrefab;
            self.m_pendingGroup.m_isActive = false;
            self.m_selectableGroup = new UISelectionGroup<UIVisual_ExportItem>(self.OwnerPlayerId, self.m_selectionContainer, false, null);
        }

        [Restores(App, "OnActivateInternal")]
        public static void App_OnActivateInternal(UIMenu_PhoneApp_Export self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            if (ImportExportSystem.HasBuilding(ImportExportModule.EImportExportType.Export))
            {
                self.m_activeContainer.SetActive(true);
                self.m_noBuildingContainer.SetActive(false);
                self.Refresh();
                return;
            }
            self.m_activeContainer.SetActive(false);
            self.m_noBuildingContainer.SetActive(true);
        }

        [Restores(App, "OnFocusSetInternal")]
        public static void App_OnFocusSetInternal(UIMenu_PhoneApp_Export self)
        {
            if (!ImportExportSystem.HasBuilding(ImportExportModule.EImportExportType.Export)) return;
            GameObject target = self.m_activeGroup.GetFirstValidSelectable();
            if (target == null) target = self.m_pendingGroup.GetFirstValidSelectable();
            self.m_selectableGroup.ResumeSelection(target);
        }

        [Restores(App, "Refresh")]
        public static void App_Refresh(UIMenu_PhoneApp_Export self)
        {
            self.m_activeGroup.RefreshAll();
            self.m_pendingGroup.RefreshAll();
            Vector2 pendingPos = self.m_pendingGroup.RectTransform.anchoredPosition;
            Vector2 activePos = self.m_activeGroup.RectTransform.anchoredPosition;
            Rect activeRect = self.m_activeGroup.RectTransform.rect;
            float y = activePos.y - (activeRect.height + self.m_itemPadding);
            self.m_pendingGroup.RectTransform.anchoredPosition = new Vector2(pendingPos.x, y);
            self.RefreshSelection();
        }

        [Restores(App, "RefreshSelection")]
        public static void App_RefreshSelection(UIMenu_PhoneApp_Export self)
        {
            using (ThreadSafeListPool<Selectable>.Get(out List<Selectable> list))
            {
                self.m_activeGroup.GetSelectables(ref list);
                self.m_pendingGroup.GetSelectables(ref list);
                // inlined UINavigationHelper.VerticalNavigation<Selectable>(list, 1, true)
                int count = list.Count;
                for (int i = 0; i < count; i++)
                {
                    Navigation nav = default;
                    nav.mode = Navigation.Mode.Explicit;
                    if (i >= 1) nav.selectOnUp = list[i - 1];
                    if (i + 1 < count) nav.selectOnDown = list[i + 1];
                    list[i].navigation = nav;
                }
            }
        }

        [Restores(App, "RegisterEventsInternal")]
        public static void App_RegisterEventsInternal(UIMenu_PhoneApp_Export self)
        {
            self.__base_RegisterEventsInternal();
            if (!ImportExportSystem.HasBuilding(ImportExportModule.EImportExportType.Export)) return;
            self.m_activeGroup.OnItemSubmitted.AddListener(self.EVENT_OnItemSubmitted);
            self.m_pendingGroup.OnItemSubmitted.AddListener(self.EVENT_OnItemSubmitted);
            self.m_selectableGroup.RegisterEvents(true);
        }

        [Restores(App, "DeregisterEventsInternal")]
        public static void App_DeregisterEventsInternal(UIMenu_PhoneApp_Export self)
        {
            self.__base_DeregisterEventsInternal();
            if (!ImportExportSystem.HasBuilding(ImportExportModule.EImportExportType.Export)) return;
            self.m_activeGroup.OnItemSubmitted.RemoveListener(self.EVENT_OnItemSubmitted); // approx: inlined CallbackBase.RemoveListener
            self.m_pendingGroup.OnItemSubmitted.RemoveListener(self.EVENT_OnItemSubmitted); // approx: inlined CallbackBase.RemoveListener
            self.m_selectableGroup.DeregisterEvents();
        }

        [Restores(App, "EVENT_OnItemSubmitted")]
        public static void App_EVENT_OnItemSubmitted(UIMenu_PhoneApp_Export self, UIVisual_ExportItem a_obj)
        {
            if (a_obj.IsValidTarget
                && PlayerPermissionSO.HasPermission(self.OwnerActorId, PlayerPermissionSO.EMPPermission.Export))
                self.m_inspectPanel.Inspect(a_obj);
        }

        [Restores(App, "CloseInspect")]
        public static void App_CloseInspect(UIMenu_PhoneApp_Export self)
        {
            self.m_inspectPanel.Deactivate(true);
            self.RefreshSelection();
            self.m_selectableGroup.ResumeSelection();
        }
    }
}
