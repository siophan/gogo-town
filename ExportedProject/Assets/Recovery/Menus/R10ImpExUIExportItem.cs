using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Common.Data;
using Core.GameData;
using Core.ImportExport;
using Core.ImportExport.UI;
using Core.Input.Wrapper;
using Core.Localization;
using Core.UI;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;
using ExportItem = Core.ImportExport.ExportCatalogueSO.ExportItem;

namespace GGT.Recovery.Menus
{
    // Native: UIVisual_ExportItem.txt. m_activeSlotContainer +120, m_emptySlotContainer +128, m_progressContainer +136,
    // m_buttonWrapper +144, m_activeTitle +152, m_progress +160, m_itemTallyPrefab +168, m_itemTallyContainer +176,
    // m_ticketIcon +184, m_ticketLabel +192, m_timeLabel +200, m_freeTimeLabel +208, m_emptySlotLabel +232, m_sizeParams +240,
    // m_itemTallyElements +248, m_index +256, m_isActive +260, m_slot +264, m_prevTarget +272, m_item +280 (Reward +328,
    // MinutesToComplete +376, Items +400), m_refreshString +408, OnTargetChanged +432.
    // ExportSlot: m_activeExport +16, m_quantityExported +24, m_hasExpireTime +40.
    public static class R10ImpExUIExportItem
    {
        const string Item = "Core.ImportExport.UI.UIVisual_ExportItem";

        // UID.IsValid() as native inlines it everywhere in this type.
        static bool UidValid(UID a_uid)
        {
            long[] data = UID.__f_m_data(ref a_uid);
            return data != null && data.Length == 2 && data[0] != 0 && data[1] != 0;
        }

        [Restores(Item, ".ctor")]
        public static void Ctor(UIVisual_ExportItem self)
        {
            self.m_itemTallyElements = new List<UIVisual_ItemTally>();
            self.OnTargetChanged = new Callback();
        }

        [Restores(Item, "get_Selectable")]
        public static Selectable get_Selectable(UIVisual_ExportItem self) =>
            self.m_buttonWrapper != null ? self.m_buttonWrapper.Button : null;

        [Restores(Item, "get_IsValidTarget")]
        public static bool get_IsValidTarget(UIVisual_ExportItem self) =>
            self.m_slot != null && UidValid(ExportSlot.__f_m_activeExport(self.m_slot));

        [Restores(Item, "get_Item")]
        public static ExportItem get_Item(UIVisual_ExportItem self) => self.m_item;

        [Restores(Item, "SetIndex")]
        public static void SetIndex(UIVisual_ExportItem self, int a_index, bool a_isActive) { }

        [Restores(Item, "OnReturnToPoolInternal")]
        public static void OnReturnToPoolInternal(UIVisual_ExportItem self)
        {
            // inlined UIVisualBase.OnReturnToPoolInternal
            self.m_desiredActiveState = UIBehaviour.EState.None;
            if (self.m_buttonWrapper != null)
                self.m_buttonWrapper.OnSubmitted.Clear(); // approx: inlined CallbackBase.Clear (m_listeners?.Clear())
        }

        [Restores(Item, "OnCreate")]
        public static void OnCreate(UIVisual_ExportItem self)
        {
            if (!(self.m_prevTarget == ExportSlot.__f_m_activeExport(self.m_slot)))
                self.OnTargetChanged?.Invoke();
            self.m_prevTarget = ExportSlot.__f_m_activeExport(self.m_slot);
            self.m_parent.ReturnAllChildren(self.m_itemTallyPrefab, ref self.m_itemTallyElements);
            if (!UidValid(ExportSlot.__f_m_activeExport(self.m_slot)))
            {
                self.Refresh();
                return;
            }
            GameDataManager.Instance.m_importExport.TryGetExportItem(ExportSlot.__f_m_activeExport(self.m_slot), out self.m_item);
            for (int i = 0; i < self.m_item.Items.Length; i++)
            {
                ExportItem.ItemQuantity quantity = self.m_item.Items[i];
                UIVisual_ItemTally tally = self.m_parent.CreatePooledChild(self.m_itemTallyPrefab, (Transform)self.m_itemTallyContainer);
                self.m_itemTallyElements.Add(tally);
                if (quantity.Quantity.TryResolve(out DataSourceValue<int>.Data data, true))
                    tally.Set(IconModule.GetIcon(quantity.Item), 0, data.Value);
            }
            if (self.m_ticketLabel != null)
            {
                // native tests the resolved data, not the return value
                self.m_item.Reward.TryResolve(out DataSourceValue<int>.Data reward, true);
                int value = reward != null ? reward.Value : 0;
                self.m_ticketLabel.text = LocalizationUtils.FormatNumber(value);
            }
            if (self.m_ticketIcon != null)
            {
                AssetReferenceSprite icon = GameDataManager.Instance.m_importExport.Source.ExportCatalogue.ExportRewardCurrency.m_icon;
                self.m_ticketIcon.Load(icon); // approx: inlined UIC_AddressableImage.Load (with AddressableLoad.Load inlined inside it)
            }
            self.UpdateTimeText();
            self.Refresh();
        }

        [Restores(Item, "UpdateTimeText")]
        public static void UpdateTimeText(UIVisual_ExportItem self)
        {
            if (self.m_timeLabel == null) return;
            if (!self.m_item.MinutesToComplete.TryResolve(out DataSourceValue<int>.Data data, true) || data.Value <= 0)
            {
                self.m_timeLabel.text = self.m_freeTimeLabel.GetTranslation(ELocalPlayerId.None);
                return;
            }
            int minutes = data.Value;
            if (self.m_isActive) minutes = self.m_slot.ExpireTimeInMinutes;
            self.m_timeLabel.text = LocalizationUtils.FormatMinutes(minutes);
        }

        [Restores(Item, "Refresh")]
        public static void Refresh(UIVisual_ExportItem self)
        {
            bool valid = UidValid(ExportSlot.__f_m_activeExport(self.m_slot));
            self.SetState(valid);
            if (!valid)
            {
                UILayoutHelper.FitContents(self.m_sizeParams);
                return;
            }
            GameDataManager.Instance.m_importExport.TryGetExportItem(ExportSlot.__f_m_activeExport(self.m_slot), out self.m_item);
            if (self.m_activeTitle != null)
                self.m_activeTitle.Set(self.m_item.DisplayName, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set (same statements)
            for (int i = 0; i < self.m_item.Items.Length; i++)
            {
                ExportItem.ItemQuantity quantity = self.m_item.Items[i];
                if (!ExportSlot.__f_m_quantityExported(self.m_slot).TryGetValue(quantity.Item, out int exported))
                    exported = 0;
                self.m_itemTallyElements[i].UpdateQuantity(exported);
            }
            if (self.m_progress != null)
                self.m_progress.gameObject.SetActive(ExportSlot.__f_m_hasExpireTime(self.m_slot));
            self.UpdateProgress();
            UILayoutHelper.FitContents(self.m_sizeParams);
        }

        [Restores(Item, "ForceSizeRefresh")]
        public static void ForceSizeRefresh(UIVisual_ExportItem self) => UILayoutHelper.FitContents(self.m_sizeParams);

        [Restores(Item, "SetState")]
        public static void SetState(UIVisual_ExportItem self, bool a_isValid)
        {
            if (self.m_activeSlotContainer != null) self.m_activeSlotContainer.SetActive(a_isValid);
            if (self.m_emptySlotContainer != null) self.m_emptySlotContainer.SetActive(!a_isValid);
            if (self.m_progressContainer == null) return;
            if (!a_isValid)
            {
                self.m_progressContainer.SetActive(false);
                return;
            }
            int minutes = 0;
            if (self.m_item.MinutesToComplete.TryResolve(out DataSourceValue<int>.Data data, true))
                minutes = data.Value;
            self.m_progressContainer.SetActive(minutes > 0);
        }

        [Restores(Item, "DoUpdateInternal")]
        public static void DoUpdateInternal(UIVisual_ExportItem self, float a_deltaTime)
        {
            if (self.m_slot == null) return;
            self.UpdateProgress();
            if (!self.m_isActive)
            {
                if (!UidValid(ExportSlot.__f_m_activeExport(self.m_slot)))
                    self.UpdateEmptyTimer();
                if (!self.m_isActive) return;
            }
            if (self.IsValidTarget) self.UpdateTimeText();
        }

        [Restores(Item, "UpdateEmptyTimer")]
        public static void UpdateEmptyTimer(UIVisual_ExportItem self)
        {
            double totalSeconds = CalendarManager.Instance.m_time.TotalTimeInSeconds;
            CalendarData calendar = CalendarManager.Instance.m_data;
            ImportExportSO.Instance instance = GameDataManager.Instance.m_importExport;
            int minutesPerHour = calendar.MinutesPerHour;
            int nextRefreshHour = ImportExportSO.Instance.__f_m_nextRefreshHour(instance);
            int minutes = nextRefreshHour * minutesPerHour - (int)Math.Floor(totalSeconds / (double)calendar.SecondsPerMinute);
            string time = LocalizationUtils.FormatMinutes(minutes);
            if (self.m_refreshString.IsEmpty)
                self.m_refreshString = new LocalizedString("UI/ExportApp/SlotRefreshTimer");
            self.m_refreshString.SetParameter("TIME", time);
            self.m_emptySlotLabel.Set(self.m_refreshString, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set (same statements)
        }

        [Restores(Item, "UpdateProgress")]
        public static void UpdateProgress(UIVisual_ExportItem self)
        {
            if (self.m_progress == null) return;
            if (!ExportSlot.__f_m_hasExpireTime(self.m_slot)) return;
            int total = self.m_item.GetTime(self.m_isActive);
            int expire = self.m_slot.ExpireTimeInMinutes;
            float fraction = (float)(total - expire) / (float)total;
            RectTransform parent = (RectTransform)self.m_progress.parent;
            Rect rect = parent.rect;
            self.m_progress.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, rect.width * fraction); // approx: inlined RectTransform.SetSizeWithCurrentAnchors
        }
    }
}
