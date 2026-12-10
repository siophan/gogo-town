using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Common.Data;
using Core.GameData;
using Core.ImportExport;
using Core.ImportExport.UI;
using Core.Input.Wrapper;
using Core.Localization;
using Core.UI;
using Core.UI.Selectables;
using Core.UI.Style;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using UnityEngine;
using UnityEngine.AddressableAssets;
using ExportItem = Core.ImportExport.ExportCatalogueSO.ExportItem;

namespace GGT.Recovery.Menus
{
    // Native: UIVisual_ExportInspect.txt. m_panelTransform +120, m_filledSlotContainer +128, m_titleLabel +136, m_timerLabel +144,
    // m_rewardContainer +152, m_rewardLabel +160, m_itemContainer +168, m_inspectItemPrefab +176, m_emptySlotContainer +184,
    // m_primaryButton +192, m_acceptString +200, m_cancelString +224, m_noRewards +248, m_expireTimer +272, m_currencyIcon +280,
    // m_currentTarget +288, m_inspectItems +296, m_timeToCompleteString +304, m_timeToChooseString +328.
    // UIVisual_ExportInspectItem.txt: m_image +120, m_title +128, m_quantityText +136, m_completeSprite +144,
    // m_positiveColour +152, m_negativeColour +160.
    public static class R10ImpExUIExportInspect
    {
        const string Inspect = "Core.ImportExport.UI.UIVisual_ExportInspect";
        const string InspectItem = "Core.ImportExport.UI.UIVisual_ExportInspectItem";

        [Restores(Inspect, ".ctor")]
        public static void Ctor(UIVisual_ExportInspect self)
        {
            self.m_inspectItems = new List<UIVisual_ExportInspectItem>();
        }

        [Restores(Inspect, "CreateInternal")]
        public static void CreateInternal(UIVisual_ExportInspect self)
        {
            self.__base_CreateInternal();
            self.m_primaryButton.OnSubmitted.AddListener(self.INPUT_OnSubmit);
        }

        [Restores(Inspect, "INPUT_OnSubmit")]
        public static void INPUT_OnSubmit(UIVisual_ExportInspect self, UIV_ButtonWrapper a_obj) { }

        [Restores(Inspect, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIVisual_ExportInspect self, bool a_saveDesiredState)
        {
            self.ClearTarget();
            // inlined UIVisualBase.OnDeactivateInternal
            if (a_saveDesiredState && self.m_desiredActiveState != UIBehaviour.EState.None)
                self.m_desiredActiveState = UIBehaviour.EState.False;
        }

        [Restores(Inspect, "ClearTarget")]
        public static void ClearTarget(UIVisual_ExportInspect self)
        {
            if (self.m_currentTarget != null)
                self.m_currentTarget.OnTargetChanged.RemoveListener(self.EVENT_OnTargetChanged); // approx: inlined CallbackBase.RemoveListener
            self.m_currentTarget = null;
            self.m_parent.ReturnAllChildren(self.m_inspectItemPrefab, ref self.m_inspectItems);
        }

        [Restores(Inspect, "CanInspect")]
        public static bool CanInspect(UIVisual_ExportInspect self, UIVisual_ExportItem a_currentTarget) => a_currentTarget.IsValidTarget;

        [Restores(Inspect, "Inspect")]
        public static void InspectTarget(UIVisual_ExportInspect self, UIVisual_ExportItem a_currentTarget)
        {
            self.ClearTarget();
            self.m_emptySlotContainer.SetActive(false);
            self.m_filledSlotContainer.SetActive(true);
            self.m_currentTarget = a_currentTarget;
            self.m_currentTarget.OnTargetChanged.AddListener(self.EVENT_OnTargetChanged);
            self.Refresh();
            SelectionManager manager = SelectionManager.Instance;
            ELocalPlayerId playerId = self.OwnerPlayerId;
            UIS_Button button = self.m_primaryButton.Button;
            manager.Get(playerId).SetSelectedObject(button.gameObject, false);
            self.Activate(true);
        }

        [Restores(Inspect, "EVENT_OnTargetChanged")]
        public static void EVENT_OnTargetChanged(UIVisual_ExportInspect self)
        {
            self.ClearTarget();
            self.m_emptySlotContainer.SetActive(true);
            self.m_filledSlotContainer.SetActive(false);
        }

        [Restores(Inspect, "Refresh")]
        public static void Refresh(UIVisual_ExportInspect self)
        {
            ExportItem item = self.m_currentTarget.m_item;
            // inlined ExportItem.get_DisplayName
            LocalizedString title = ExportItem.__f_m_displayName(ref item);
            if (title.IsEmpty && item.Items.Length == 1)
                title = item.Items[0].Item.m_displayName;
            self.m_titleLabel.Set(title, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set (same statements)
            self.m_primaryButton.SetLabel(self.m_currentTarget.m_isActive ? self.m_cancelString : self.m_acceptString);

            if (!ExportSlot.__f_m_hasExpireTime(self.m_currentTarget.m_slot))
            {
                if (!self.m_currentTarget.m_isActive)
                {
                    self.m_expireTimer.gameObject.SetActive(false);
                }
                else
                {
                    self.m_expireTimer.Set(self.m_noRewards, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set (same statements)
                    self.m_expireTimer.gameObject.SetActive(true);
                }
            }
            else
            {
                self.UpdateEmptyTimer();
                self.m_expireTimer.gameObject.SetActive(true);
            }

            item = self.m_currentTarget.m_item;
            int minutes = 0;
            if (item.MinutesToComplete.TryResolve(out DataSourceValue<int>.Data data, true))
                minutes = data.Value;
            if (!self.m_currentTarget.m_isActive && minutes > 0)
            {
                if (self.m_timeToCompleteString.IsEmpty)
                    self.m_timeToCompleteString = new LocalizedString("UI/ExportApp/TimeToComplete");
                self.m_timeToCompleteString.SetParameter("TIME", LocalizationUtils.FormatMinutes(minutes));
                self.m_timerLabel.Set(self.m_timeToCompleteString, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set (same statements)
                self.m_timerLabel.gameObject.SetActive(true);
            }
            else
            {
                self.m_timerLabel.gameObject.SetActive(false);
            }

            for (int i = 0; i < self.m_currentTarget.m_item.Items.Length; i++)
            {
                ExportItem.ItemQuantity quantity = self.m_currentTarget.m_item.Items[i];
                UIVisual_ExportInspectItem child = self.m_parent.CreatePooledChild(
                    self.m_inspectItemPrefab, (Transform)self.m_itemContainer.m_contentContainer);
                child.SetItem(self.m_currentTarget.m_slot, quantity);
                self.m_inspectItems.Add(child);
            }

            self.m_rewardLabel.text = DataSourceValue<int>.GetOrElse(self.m_currentTarget.m_item.Reward, 0).ToString();
            AssetReferenceSprite icon = GameDataManager.Instance.m_importExport.Source.ExportCatalogue.ExportRewardCurrency.m_icon;
            self.m_currencyIcon.Load(icon); // approx: inlined UIC_AddressableImage.Load (with AddressableLoad.Load inlined inside it)

            UILayoutHelper.AlignVertically(self.m_itemContainer.m_contentContainer, 5f, 0f, false, true);
            self.m_itemContainer.UpdateSize();
            Layout(self); // inlined Align()
        }

        [Restores(Inspect, "Align")]
        public static void Align(UIVisual_ExportInspect self) => Layout(self);

        static void Layout(UIVisual_ExportInspect self)
        {
            self.m_itemContainer.UpdateSize();
            self.m_rewardContainer.UpdateSize();
            UILayoutHelper.AlignVertically(self.m_filledSlotContainer.transform as RectTransform, 10f, 0f, false, true);
            UILayoutHelper.FitContents(self.m_panelTransform, 0f, true, false);
        }

        [Restores(Inspect, "DoUpdateInternal")]
        public static void DoUpdateInternal(UIVisual_ExportInspect self, float a_deltaTime)
        {
            if (self.m_currentTarget != null) self.UpdateEmptyTimer();
        }

        [Restores(Inspect, "UpdateEmptyTimer")]
        public static void UpdateEmptyTimer(UIVisual_ExportInspect self)
        {
            ExportSlot slot = self.m_currentTarget.m_slot;
            if (!ExportSlot.__f_m_hasExpireTime(slot)) return;
            string time = LocalizationUtils.FormatMinutes(slot.ExpireTimeInMinutes);
            if (self.m_timeToChooseString.IsEmpty)
                self.m_timeToChooseString = new LocalizedString("UI/ExportApp/ExpiresInTimer");
            self.m_timeToChooseString.SetParameter("TIME", time);
            self.m_expireTimer.Set(self.m_timeToChooseString, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set (same statements)
        }

        // ---------------------------------------------------------------- UIVisual_ExportInspectItem

        [Restores(InspectItem, "SetItem")]
        public static void SetItem(UIVisual_ExportInspectItem self, ExportSlot a_slot, ExportItem.ItemQuantity a_item)
        {
            self.m_title.Set(a_item.Item.m_displayName, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set (same statements)
            if (!ExportSlot.__f_m_quantityExported(a_slot).TryGetValue(a_item.Item, out int exported))
                exported = 0;
            int required = DataSourceValue<int>.GetOrElse(a_item.Quantity, 0);
            self.m_quantityText.text = string.Format("{0} / {1}", exported, required);
            self.m_completeSprite.SetActive(exported >= required);
            UIStyleProperty<Color>.Ref colourRef = exported >= required ? self.m_positiveColour : self.m_negativeColour;
            // fallback constant 0x184808D10 = (0, 0, 0, 1)
            self.m_quantityText.color = colourRef.GetOrElse(new Color(0f, 0f, 0f, 1f)); // approx: inlined UIStyleProperty<Color>.Ref.GetOrElse (TryGetValue, else the default: same body)
            self.m_image.Load(IconModule.GetIcon(a_item.Item));
        }
    }
}
