using System;
using System.Collections.Generic;
using Core.GameData;
using Core.Guide;
using Core.Managers;
using Core.UI;
using Core.UI.Menus.Phone;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Selectables;
using Core.UI.Style;
using Core.UI.Visuals;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using Core.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using GuideEntry = Core.Guide.GuideCollection.GuideEntry;

namespace GGT.Recovery.Menus
{
    // Native: UIMenu_PhoneApp_Guide.txt (objdis 0x1806bc950..0x1806c1400). The two <>c lambdas (e => e.Button) are written
    // inline; the closure type itself is not restored here.
    public static class R9PhoneRootAGuide
    {
        const string GU = "Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Guide";

        static UIStylePrefabManager Style(UIMenu_PhoneApp_Guide self) => ((UIMenu_Phone)self.m_parent).m_stylePrefabManager;

        static void Toggle(UIV_ButtonWrapper a_button, bool a_active)
        {
            // inlined UIV_ButtonWrapper.Toggle
            a_button.m_toggled = a_active;
            a_button.RefreshToggleState();
        }

        [Restores(GU, ".ctor")]
        public static void Ctor(UIMenu_PhoneApp_Guide self)
        {
            self.m_knownEntries = new Dictionary<GuideCategory, List<GuideEntry>>();
            self.m_categoryVisuals = new List<UIV_ImageButton>();
            self.m_categoryNotifVisuals = new List<UIV_NotifyCount>();
            self.m_entryVisuals = new List<UIV_LabelButton>();
            self.m_entries = new List<GuideEntry>();
            self.m_entryNotifVisuals = new List<UIV_NotifyCount>();
        }

        [Restores(GU, "CreateInternal")]
        public static void CreateInternal(UIMenu_PhoneApp_Guide self)
        {
            self.__base_CreateInternal();
            self.m_categorySelectionGroup = new UISelectionGroup<UIS_Button>(self.OwnerPlayerId, self.m_categoryContainer, false, null);
            self.m_entrySelectionGroup = new UISelectionGroup<UIS_Button>(self.OwnerPlayerId, self.m_listContainer, false, null);
        }

        [Restores(GU, "OnGameExitInternal")]
        public static void OnGameExitInternal(UIMenu_PhoneApp_Guide self)
        {
            self.__base_OnGameExitInternal();
            self.Clear();
            self.m_currentCategory = null;
            self.m_currentCategoryIndex = -1;
            self.m_currentEntryIndex = -1;
            self.m_entries.Clear();
            self.m_knownEntries.Clear();
            self.m_categories.Clear();
            self.Phone.m_hoverLabel.Deactivate(true);
            self.m_currentHoverTarget = null;
        }

        [Restores(GU, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_PhoneApp_Guide self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.RefreshGuide();
        }

        [Restores(GU, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIMenu_PhoneApp_Guide self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.Clear();
        }

        [Restores(GU, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_PhoneApp_Guide self)
        {
            self.__base_RegisterEventsInternal();
            InputAction left = self.OwnerPlayer.GetAction(self.m_leftAction);
            left.Enable();
            left.performed += self.INPUT_OnLeft; // approx: inlined InputAction.add_performed (m_OnPerformed.AddCallback)
            InputAction right = self.OwnerPlayer.GetAction(self.m_rightAction);
            right.Enable();
            right.performed += self.INPUT_OnRight; // approx: inlined InputAction.add_performed (m_OnPerformed.AddCallback)
            self.m_categorySelectionGroup.RegisterEvents(true);
            self.m_entrySelectionGroup.RegisterEvents(true);
            self.m_leftPrompt.OnSubmitted.AddListener(self.HandleOnLeftPressed);
            self.m_rightPrompt.OnSubmitted.AddListener(self.HandleOnRightPressed);
        }

        [Restores(GU, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_PhoneApp_Guide self)
        {
            self.__base_DeregisterEventsInternal();
            InputAction left = self.OwnerPlayer.GetAction(self.m_leftAction);
            left.Disable();
            left.performed -= self.INPUT_OnLeft; // approx: inlined InputAction.remove_performed (m_OnPerformed.RemoveCallback)
            InputAction right = self.OwnerPlayer.GetAction(self.m_rightAction);
            right.Disable();
            right.performed -= self.INPUT_OnRight; // approx: inlined InputAction.remove_performed (m_OnPerformed.RemoveCallback)
            self.m_categorySelectionGroup.DeregisterEvents();
            self.m_entrySelectionGroup.DeregisterEvents();
            self.m_leftPrompt.OnSubmitted.RemoveListener(self.HandleOnLeftPressed);
            self.m_rightPrompt.OnSubmitted.RemoveListener(self.HandleOnRightPressed);
        }

        [Restores(GU, "OnFocusSetInternal")]
        public static void OnFocusSetInternal(UIMenu_PhoneApp_Guide self)
        {
            self.m_categorySelectionGroup.ResumeSelection();
        }

        [Restores(GU, "TryBack")]
        public static bool TryBack(UIMenu_PhoneApp_Guide self)
        {
            if (self.m_contentContainer.gameObject.activeInHierarchy)
            {
                self.ShowList();
                return false;
            }
            if ((int)self.OwnerPlayer.ActiveControllerType == 2 && self.m_entrySelectionGroup.IsActive)
            {
                // inlined ClearList
                self.m_listVisibleContainer.gameObject.SetActive(false);
                self.m_contentContainer.gameObject.SetActive(false);
                self.m_categorySelectionGroup.ResumeSelection(self.m_categoryVisuals[self.m_currentCategoryIndex].gameObject);
                return false;
            }
            return true;
        }

        [Restores(GU, "RefreshGuide")]
        public static void RefreshGuide(UIMenu_PhoneApp_Guide self)
        {
            self.Clear();
            self.m_knownEntries.Clear();
            GameDataManager gdm = SingletonManager<GameDataManager>.Instance;
            self.m_categories = gdm.m_guideInstance.Source.GetKnownCategories(ref gdm.m_guideInstance);
            for (int i = 0; i < self.m_categories.Count; i++)
            {
                GuideCategory category = self.m_categories[i];
                gdm = SingletonManager<GameDataManager>.Instance;
                self.m_knownEntries[category] = gdm.m_guideInstance.Source.GetKnownEntries(category.GUID, ref gdm.m_guideInstance);
                UIV_ImageButton button = Style(self).Get<UIV_ImageButton>(self.m_categoryContainer);
                button.m_image.sprite = category.CategoryImage;
                button.OnSubmitted.AddListener(self.INPUT_OnCategorySubmit);
                button.OnHover.AddListener(self.INPUT_OnCategoryHover);
                self.m_categoryVisuals.Add(button);
                gdm = SingletonManager<GameDataManager>.Instance;
                int unseen = gdm.m_guideInstance.Source.GetUnseenCount(ref gdm.m_guideInstance, category);
                UIV_NotifyCount notify = Style(self).Get<UIV_NotifyCount>(self.m_categoryContainer);
                RectTransform buttonRect = button.RectTransform;
                notify.RectTransform.SetParent(buttonRect, false);
                notify.RectTransform.anchorMax = new Vector2(1f, 0.5f);
                notify.RectTransform.anchorMin = new Vector2(1f, 0.5f);
                notify.Set(unseen);
                self.m_categoryNotifVisuals.Add(notify);
            }
            UINavigationHelper.VerticalNavigation(self.m_categoryVisuals, e => e.Button, 1, true);
            self.m_currentCategory = null;
        }

        [Restores(GU, "ClearList")]
        public static void ClearList(UIMenu_PhoneApp_Guide self)
        {
            self.m_listVisibleContainer.gameObject.SetActive(false);
            self.m_contentContainer.gameObject.SetActive(false);
        }

        [Restores(GU, "ShowList")]
        public static void ShowList(UIMenu_PhoneApp_Guide self)
        {
            self.m_listVisibleContainer.gameObject.SetActive(true);
            self.m_contentContainer.gameObject.SetActive(false);
            self.Phone.m_stylePrefabManager.Return(ref self.m_entryNotifVisuals);
            self.Phone.m_stylePrefabManager.Return(UIStylePrefabManager.EVariants.LabelButton_Left, ref self.m_entryVisuals);
            self.m_entries = self.m_knownEntries[self.m_currentCategory];
            List<int> unseenPips = new List<int>();
            for (int i = 0; i < self.m_entries.Count; i++)
            {
                GuideEntry entry = self.m_entries[i];
                UIV_LabelButton button = Style(self).Get<UIV_LabelButton>(UIStylePrefabManager.EVariants.LabelButton_Left, self.m_listContainer); // approx: inlined UIStylePrefabManager.Get<T>(EVariants, RectTransform)
                button.SetLabel(entry.Title);
                button.OnSubmitted.AddListener(self.INPUT_OnEntrySubmit);
                self.m_entryVisuals.Add(button);
                UIV_NotifyCount notify = Style(self).Get<UIV_NotifyCount>(self.m_listContainer);
                bool unseen = SingletonManager<GameDataManager>.Instance.m_guideInstance.IsUnseen(GuideEntry.__f_m_id(ref entry)); // approx: inlined GuideCollection.Instance.IsUnseen
                if (unseen) unseenPips.Add(i);
                notify.Attach(new Vector2(0.9f, 0.5f), button.RectTransform, unseen);
                self.m_entryNotifVisuals.Add(notify);
            }
            // inlined UIV_Pips.Set(count, 0, unseenPips)
            self.m_pips.m_numPips = self.m_entries.Count;
            self.m_pips.m_activePip = 0;
            self.m_pips.m_unseenPips = unseenPips;
            self.m_pips.Clear();
            self.m_pips.Build();
            self.m_currentEntry = default;
            self.m_currentEntryIndex = -1;
            UINavigationHelper.VerticalNavigation(self.m_entryVisuals, e => e.Button, 1, true);
            self.m_entrySelectionGroup.PrevSelectedObject = null;
            self.m_entrySelectionGroup.ResumeSelection();
        }

        [Restores(GU, "ShowContent")]
        public static void ShowContent(UIMenu_PhoneApp_Guide self)
        {
            self.m_listVisibleContainer.gameObject.SetActive(false);
            self.m_contentContainer.gameObject.SetActive(true);
            SingletonManager<GameDataManager>.Instance.m_guideInstance.MarkAsSeen(GuideEntry.__f_m_id(ref self.m_currentEntry)); // approx: inlined GuideCollection.Instance.MarkAsSeen
            self.m_entryNotifVisuals[self.m_currentEntryIndex].Set(false);
            UIV_NotifyCount categoryNotify = self.m_categoryNotifVisuals[self.m_currentCategoryIndex];
            GameDataManager gdm = SingletonManager<GameDataManager>.Instance;
            categoryNotify.Set(gdm.m_guideInstance.Source.GetUnseenCount(ref gdm.m_guideInstance, self.m_categories[self.m_currentCategoryIndex]));
            self.m_pips.SetIndex(self.m_currentEntryIndex);
            self.m_title.Set(self.m_currentEntry.Title, Core.Input.Wrapper.ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
            self.m_content.Set(self.m_currentEntry.Text, Core.Input.Wrapper.ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
            Vector2 position = self.m_content.Label.rectTransform.anchoredPosition;
            float y;
            if (self.m_currentEntry.Image.RuntimeKeyIsValid())
            {
                self.m_avContainer.gameObject.SetActive(true);
                self.m_contentImageContainer.SetActive(true);
                self.m_contentVideoContainer.SetActive(false);
                self.m_contentImage.Load(self.m_currentEntry.Image);
                y = self.m_avContainer.anchoredPosition.y - self.m_avContainer.rect.height - 5f;
            }
            else if (self.m_currentEntry.VideoClip.RuntimeKeyIsValid())
            {
                self.m_avContainer.gameObject.SetActive(true);
                self.m_contentImageContainer.SetActive(false);
                self.m_contentVideoContainer.SetActive(true);
                self.m_contentVideo.Load(self.m_currentEntry.VideoClip);
                y = self.m_avContainer.anchoredPosition.y - self.m_avContainer.rect.height - 5f;
            }
            else
            {
                self.m_avContainer.gameObject.SetActive(false);
                self.m_contentImageContainer.SetActive(false);
                self.m_contentVideoContainer.SetActive(false);
                y = self.m_avContainer.anchoredPosition.y;
            }
            self.m_content.Label.rectTransform.anchoredPosition = new Vector2(position.x, y);
            TextMeshProUGUI label = self.m_content.Label;
            float height = label.GetPreferredValues().y; // approx: inlined TMP_Text.GetPreferredValues
            (label.transform as RectTransform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height + 0f); // approx: inlined RectTransform.SetSizeWithCurrentAnchors
            UILayoutHelper.FitContents(self.m_scrollView.content, 5f, true, false);
            self.m_scrollView.content.anchoredPosition = Vector2.zero;
        }

        [Restores(GU, "INPUT_OnEntrySubmit")]
        public static void INPUT_OnEntrySubmit(UIMenu_PhoneApp_Guide self, UIV_ButtonWrapper a_obj)
        {
            if (!(a_obj is UIV_LabelButton button)) return;
            int index = self.m_entryVisuals.IndexOf(button);
            self.SelectEntry(self.m_entries[index]);
            self.Phone.m_hoverLabel.Deactivate(true);
        }

        [Restores(GU, "INPUT_OnCategorySubmit")]
        public static void INPUT_OnCategorySubmit(UIMenu_PhoneApp_Guide self, UIV_ButtonWrapper a_obj)
        {
            if (!(a_obj is UIV_ImageButton button)) return;
            int index = self.m_categoryVisuals.IndexOf(button);
            self.SelectCategory(self.m_categories[index]);
            self.Phone.m_hoverLabel.Deactivate(true);
        }

        [Restores(GU, "INPUT_OnCategoryHover")]
        public static void INPUT_OnCategoryHover(UIMenu_PhoneApp_Guide self, UIV_ButtonWrapper a_source, bool a_isHovered)
        {
            if (self.m_currentHoverTarget == a_source)
            {
                if (a_isHovered) return;
                self.m_currentHoverTarget = null;
                self.Phone.m_hoverLabel.Deactivate(true);
                return;
            }
            if (!a_isHovered) return;
            if (!(a_source is UIV_ImageButton button)) return;
            self.m_currentHoverTarget = a_source;
            int index = self.m_categoryVisuals.IndexOf(button);
            Vector3 local = self.m_currentHoverTarget.RectTransform.localPosition;
            Rect rect = self.m_currentHoverTarget.RectTransform.rect;
            Vector3 world = self.m_categoryContainer.TransformPoint(new Vector3(local.x + rect.width, local.y - rect.height * 0.5f, local.z));
            RectTransform labelRect = self.Phone.m_hoverLabel.RectTransform;
            labelRect.localPosition = self.Phone.m_hoverElementContainer.InverseTransformPoint(world);
            self.Phone.m_hoverLabel.Set(self.m_categories[index].CategoryName);
            Vector3 labelPos = self.Phone.m_hoverLabel.RectTransform.localPosition;
            labelPos.x = self.Phone.m_hoverLabel.RectTransform.rect.width * 0.5f + labelPos.x;
            self.Phone.m_hoverLabel.RectTransform.localPosition = labelPos;
            self.Phone.m_hoverLabel.Activate(true);
        }

        [Restores(GU, "SelectCategory")]
        public static void SelectCategory(UIMenu_PhoneApp_Guide self, GuideCategory a_category)
        {
            if (self.m_currentCategoryIndex > -1)
                Toggle(self.m_categoryVisuals[self.m_currentCategoryIndex], false);
            self.m_currentCategoryIndex = self.m_categories.IndexOf(a_category);
            Toggle(self.m_categoryVisuals[self.m_currentCategoryIndex], true);
            self.m_currentCategory = a_category;
            self.ShowList();
        }

        [Restores(GU, "SelectEntry")]
        public static void SelectEntry(UIMenu_PhoneApp_Guide self, GuideEntry a_entry)
        {
            self.m_currentEntryIndex = self.m_entries.IndexOf(a_entry);
            self.m_currentEntry = self.m_entries[self.m_currentEntryIndex];
            self.ShowContent();
        }

        [Restores(GU, "Clear")]
        public static void Clear(UIMenu_PhoneApp_Guide self)
        {
            self.Phone.m_stylePrefabManager.Return(ref self.m_categoryNotifVisuals);
            self.Phone.m_stylePrefabManager.Return(ref self.m_entryNotifVisuals);
            self.Phone.m_stylePrefabManager.Return(ref self.m_categoryVisuals);
            self.Phone.m_stylePrefabManager.Return(UIStylePrefabManager.EVariants.LabelButton_Left, ref self.m_entryVisuals);
            self.m_listVisibleContainer.gameObject.SetActive(false);
            self.m_contentContainer.gameObject.SetActive(false);
        }

        [Restores(GU, "INPUT_Prev")]
        public static void INPUT_Prev(UIMenu_PhoneApp_Guide self) => self.HandleOnLeftPressed(null);

        [Restores(GU, "INPUT_OnLeft")]
        public static void INPUT_OnLeft(UIMenu_PhoneApp_Guide self, InputAction.CallbackContext a_obj) => self.HandleOnLeftPressed(null);

        [Restores(GU, "INPUT_OnRight")]
        public static void INPUT_OnRight(UIMenu_PhoneApp_Guide self, InputAction.CallbackContext a_obj) => self.HandleOnRightPressed(null);

        [Restores(GU, "INPUT_Next")]
        public static void INPUT_Next(UIMenu_PhoneApp_Guide self) => self.HandleOnRightPressed(null);

        static void Go(UIMenu_PhoneApp_Guide self, ValueTuple<GuideCategory, GuideEntry> a_target)
        {
            if (self.m_currentCategory != a_target.Item1)
            {
                self.m_currentCategory = a_target.Item1;
                self.SelectCategory(a_target.Item1);
            }
            self.SelectEntry(a_target.Item2);
        }

        [Restores(GU, "HandleOnLeftPressed")]
        public static void HandleOnLeftPressed(UIMenu_PhoneApp_Guide self, UIS_Button a_obj) => Go(self, self.GetPrevious());

        [Restores(GU, "HandleOnRightPressed")]
        public static void HandleOnRightPressed(UIMenu_PhoneApp_Guide self, UIS_Button a_obj) => Go(self, self.GetNext());

        [Restores(GU, "GetNext")]
        public static ValueTuple<GuideCategory, GuideEntry> GetNext(UIMenu_PhoneApp_Guide self)
        {
            int categoryIndex = self.m_currentCategoryIndex;
            int entryIndex = self.m_currentEntryIndex + 1;
            if (entryIndex >= self.m_entries.Count)
            {
                categoryIndex++;
                entryIndex = 0;
                if (categoryIndex >= self.m_categories.Count)
                {
                    GuideCategory first = self.m_categories[0];
                    return new ValueTuple<GuideCategory, GuideEntry>(first, self.m_knownEntries[first][0]);
                }
            }
            GuideCategory category = self.m_categories[categoryIndex];
            return new ValueTuple<GuideCategory, GuideEntry>(category, self.m_knownEntries[self.m_categories[categoryIndex]][entryIndex]);
        }

        [Restores(GU, "GetPrevious")]
        public static ValueTuple<GuideCategory, GuideEntry> GetPrevious(UIMenu_PhoneApp_Guide self)
        {
            int entryIndex = self.m_currentEntryIndex - 1;
            int categoryIndex = self.m_currentCategoryIndex;
            if (entryIndex < 0)
            {
                categoryIndex--;
                if (categoryIndex < 0)
                {
                    GuideCategory last = self.m_categories[self.m_categories.Count - 1];
                    int count = self.m_knownEntries[last].Count;
                    return new ValueTuple<GuideCategory, GuideEntry>(last, self.m_knownEntries[last][count - 1]);
                }
                entryIndex = self.m_knownEntries[self.m_categories[categoryIndex]].Count - 1;
            }
            GuideCategory category = self.m_categories[categoryIndex];
            return new ValueTuple<GuideCategory, GuideEntry>(category, self.m_knownEntries[self.m_categories[categoryIndex]][entryIndex]);
        }
    }
}
