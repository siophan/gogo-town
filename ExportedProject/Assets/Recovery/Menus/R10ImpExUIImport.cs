using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Types;
using Core.GameData;
using Core.ImportExport;
using Core.ImportExport.UI;
using Core.Input.Wrapper;
using Core.Pooling;
using Core.UI.Style;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;
using ImportItem = Core.ImportExport.ImportCatalogueSO.ImportItem;

namespace GGT.Recovery.Menus
{
    // Native: UIVisual_ImportCategories.txt (m_vehicleData +304, m_itemData +312), UIVisual_ItemTally.txt
    // (m_sprite +120, m_label +128, m_positiveColour +136, m_negativeColour +144, m_fillImage +152, m_total +160).
    public static class R10ImpExUIImport
    {
        const string Cats = "Core.ImportExport.UI.UIVisual_ImportCategories";
        const string Tally = "Core.ImportExport.UI.UIVisual_ItemTally";

        // ---------------------------------------------------------------- UIVisual_ImportCategories

        [Restores(Cats, "AddData")]
        public static void Cats_AddData(UIVisual_ImportCategories self)
        {
            self.m_importData.Add(self.m_vehicleData, new List<ImportItem>());
            self.m_importData.Add(self.m_itemData, new List<ImportItem>());
            ImportExportSO.Instance instance = GameDataManager.Instance.m_importExport;
            using (ThreadSafeListPool<ImportItem>.Get(out List<ImportItem> list))
            {
                instance.GetPotentialImports(ref list);
                foreach (ImportItem item in list)
                {
                    if (item.Contents is ImportExportItem_ActorType actorType)
                        self.Add(item, actorType);
                    else
                        Debug.LogException(new Exception(string.Format("Unhandled contents type: {0}", item.Contents.GetType())));
                }
            }
        }

        [Restores(Cats, "SortItems")]
        public static int Cats_SortItems(UIVisual_ImportCategories self, ImportItem a_itemA, ImportItem a_itemB)
        {
            string a = a_itemA.Contents.DisplayName.GetTranslation(ELocalPlayerId.None);
            string b = a_itemB.Contents.DisplayName.GetTranslation(ELocalPlayerId.None);
            // Evidence (objdis 0x180a327a9..): a==b -> 0, a==null -> -1, b==null -> 1, else CultureInfo.get_CurrentCulture()
            // -> vslot 12 (+0x1f8) get_CompareInfo -> vslot 7 CompareInfo.Compare(string, string, CompareOptions) with options = 1
            // (IgnoreCase). Compared value: Contents.DisplayName (ImportExportItem vslot 4) translated for player None; ascending.
            return string.Compare(a, b, StringComparison.CurrentCultureIgnoreCase); // approx: inlined String.Compare(string, string, StringComparison.CurrentCultureIgnoreCase)
        }

        [Restores(Cats, "HasUnseenItemsInternal")]
        public static bool Cats_HasUnseenItemsInternal(UIVisual_ImportCategories self) => false;

        [Restores(Cats, "RefreshItemState")]
        public static void Cats_RefreshItemState(UIVisual_ImportCategories self, UIVisual_ImportCategoryItem a_visual, List<ImportItem> a_importData)
        {
            bool onSale = false;
            bool unseen = false;
            UID saleItem = ImportExportSO.Instance.__f_m_currentImportSaleItem(GameDataManager.Instance.m_importExport);
            foreach (ImportItem item in a_importData)
            {
                if (!onSale && ImportItem.__f_m_id(item) == saleItem) onSale = true;
                if (!unseen
                    && !ImportExportSO.Instance.__f_m_seenImportItems(GameDataManager.Instance.m_importExport).Contains(ImportItem.__f_m_id(item)))
                    unseen = true;
                if (onSale && unseen) break;
            }
            a_visual.m_saleImage.enabled = onSale;
            a_visual.m_unseenImage.enabled = unseen;
        }

        [Restores(Cats, "Add")]
        public static void Cats_Add(UIVisual_ImportCategories self, ImportItem a_item, ImportExportItem_ActorType a_actorType)
        {
            ActorType actor = a_actorType.Actor;
            if (actor is PropActorType prop)
            {
                self.m_importData[self.GetOrCreateDataForProp(prop)].Add(a_item);
                return;
            }
            if (actor is VehicleActorType)
            {
                self.m_importData[self.m_vehicleData].Add(a_item);
                return;
            }
            if (actor is ItemActorType)
            {
                self.m_importData[self.m_itemData].Add(a_item);
                return;
            }
            Debug.LogException(new Exception(string.Format("Unknown actor type in import menu: {0}", a_actorType.Actor)));
        }

        // ---------------------------------------------------------------- UIVisual_ImportInspect
        // m_icon +120, m_contentContainer +128, m_sizeContainer +136, m_title +144, m_descriptionLabel +152, m_costLabel +160,
        // m_primaryButton +168, m_itemGroup +176, m_costGroup +184, m_notifyCount +192, m_originalPriceContainer +200,
        // m_originalPriceLabel +208, m_target +216.

        const string Inspect = "Core.ImportExport.UI.UIVisual_ImportInspect";
        const string CoinSprite = "<sprite name=\"UI_Icon_Coin\">";

        [Restores(Inspect, "CreateInternal")]
        public static void Inspect_CreateInternal(UIVisual_ImportInspect self)
        {
            self.__base_CreateInternal();
            self.m_primaryButton.OnSubmitted.AddListener(self.INPUT_OnSubmit);
        }

        [Restores(Inspect, "Inspect")]
        public static void Inspect_Inspect(UIVisual_ImportInspect self, ImportItem a_data)
        {
            self.m_target = a_data;
            self.Refresh();
            self.Activate(false);
        }

        [Restores(Inspect, "OnActivateInternal")]
        public static void Inspect_OnActivateInternal(UIVisual_ImportInspect self, bool a_saveDesiredState)
        {
            // inlined UIVisualBase.OnActivateInternal
            if (a_saveDesiredState) self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            Core.UISelection.SelectionManager manager = Core.UISelection.SelectionManager.Instance;
            ELocalPlayerId playerId = self.OwnerPlayerId;
            Core.UI.Selectables.UIS_Button button = self.m_primaryButton.Button;
            manager.Get(playerId).SetSelectedObject(button.gameObject, false);
        }

        [Restores(Inspect, "INPUT_OnSubmit")]
        public static void Inspect_INPUT_OnSubmit(UIVisual_ImportInspect self, Core.UI.Visuals.Buttons.UIV_ButtonWrapper a_obj)
        {
            Core.Commands.CMD_Import_Purchase.Run(self.OwnerActorId, self.m_target);
            self.Refresh();
        }

        [Restores(Inspect, "Refresh")]
        public static void Inspect_Refresh(UIVisual_ImportInspect self)
        {
            self.m_title.Set(self.m_target.Contents.DisplayName, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set (same statements)
            self.m_icon.Load(self.m_target.Contents.Icon);
            self.m_descriptionLabel.gameObject.SetActive(false);
            self.m_notifyCount.Set(Core.Common.Data.DataSourceValue<int>.GetOrElse(self.m_target.Quantity, 0));
            int price = GameDataManager.Instance.m_importExport.GetPrice(self.m_target, out bool isOnSale, false);
            self.m_costLabel.text = CoinSprite + price.ToString();
            Core.UI.Selectables.UIS_Button button = self.m_primaryButton.Button;
            button.enabled = GameDataManager.Instance.m_importExport.CanPurchase(self.m_target);
            self.m_originalPriceContainer.SetActive(isOnSale);
            if (isOnSale)
            {
                int original = GameDataManager.Instance.m_importExport.GetPrice(self.m_target, out bool _, true);
                self.m_originalPriceLabel.text = CoinSprite + original.ToString();
            }
            Inspect_Layout(self);
        }

        [Restores(Inspect, "Align")]
        public static void Inspect_Align(UIVisual_ImportInspect self) => Inspect_Layout(self);

        // The same five layout calls end Refresh and form the whole of Align.
        static void Inspect_Layout(UIVisual_ImportInspect self)
        {
            Core.UI.UILayoutHelper.AlignVertically(self.m_costGroup.m_contentContainer, 5f, 0f, false, true);
            self.m_itemGroup.UpdateSize();
            self.m_costGroup.UpdateSize();
            Core.UI.UILayoutHelper.AlignVertically(self.m_contentContainer, 5f, 0f, false, true);
            Core.UI.UILayoutHelper.FitContents(self.m_sizeContainer, 5f, true, false);
        }

        // ---------------------------------------------------------------- UIVisual_ImportItem
        // m_purchaseFXAlphaCurve +392, m_onPurchaseFXImage +400, m_sequence +488.

        [Restores("Core.ImportExport.UI.UIVisual_ImportItem", "OnSuccessfulPurchase")]
        public static void Item_OnSuccessfulPurchase(UIVisual_ImportItem self)
        {
            self.m_onPurchaseFXImage.gameObject.SetActive(true);
            self.m_onPurchaseFXImage.color = new Color(1f, 1f, 1f, 1f);
            self.m_onPurchaseFXImage.rectTransform.anchorMin = Vector2.zero;
            self.m_onPurchaseFXImage.rectTransform.anchorMax = Vector2.one;
            self.m_sequence = DG.Tweening.DOTween.Sequence();
            DG.Tweening.TweenSettingsExtensions.Insert(self.m_sequence, 0f,
                DG.Tweening.TweenSettingsExtensions.SetEase(
                    DG.Tweening.DOTweenModuleUI.DOFade(self.m_onPurchaseFXImage, 0f, 0.5f), self.m_purchaseFXAlphaCurve)); // approx: inlined TweenSettingsExtensions.Insert
            DG.Tweening.TweenSettingsExtensions.Insert(self.m_sequence, 0f,
                DG.Tweening.TweenSettingsExtensions.SetEase(
                    DG.Tweening.DOTweenModuleUI.DOAnchorMin(self.m_onPurchaseFXImage.rectTransform, new Vector2(-0.1f, 0f), 0.5f, false),
                    DG.Tweening.Ease.OutExpo)); // approx: inlined TweenSettingsExtensions.SetEase / Insert
            DG.Tweening.TweenSettingsExtensions.Insert(self.m_sequence, 0f,
                DG.Tweening.TweenSettingsExtensions.SetEase(
                    DG.Tweening.DOTweenModuleUI.DOAnchorMax(self.m_onPurchaseFXImage.rectTransform, new Vector2(1.1f, 1f), 0.5f, false),
                    DG.Tweening.Ease.OutExpo)); // approx: inlined TweenSettingsExtensions.SetEase / Insert
            DG.Tweening.TweenSettingsExtensions.OnComplete(self.m_sequence, self.OnSuccessfulComplete); // approx: inlined TweenSettingsExtensions.OnComplete
        }

        // ---------------------------------------------------------------- UIVisual_ExportWidget (m_itemGroup +120, m_itemPrefab +128)

        const string Widget = "Core.ImportExport.UI.UIVisual_ExportWidget";

        [Restores(Widget, "CreateInternal")]
        public static void Widget_CreateInternal(UIVisual_ExportWidget self)
        {
            self.__base_CreateInternal();
            // inlined UIMenu_ExportItemGroup.Init(m_itemPrefab, true)
            self.m_itemGroup.m_itemPrefab = self.m_itemPrefab;
            self.m_itemGroup.m_isActive = true;
        }

        [Restores(Widget, "RegisterEventsInternal")]
        public static void Widget_RegisterEventsInternal(UIVisual_ExportWidget self) { }

        [Restores(Widget, "DeregisterEventsInternal")]
        public static void Widget_DeregisterEventsInternal(UIVisual_ExportWidget self) { }

        [Restores(Widget, "OnActivateInternal")]
        public static void Widget_OnActivateInternal(UIVisual_ExportWidget self, bool a_saveDesiredState)
        {
            // inlined UIVisualBase.OnActivateInternal
            if (a_saveDesiredState) self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            self.m_itemGroup.RefreshAll();
        }

        [Restores(Widget, "Refresh")]
        public static void Widget_Refresh(UIVisual_ExportWidget self) => self.m_itemGroup.RefreshAll();

        // ---------------------------------------------------------------- UIVisual_ItemTally

        [Restores(Tally, "Set")]
        public static void Tally_Set(UIVisual_ItemTally self, AssetReferenceSprite a_icon, int a_count, int a_total)
        {
            self.m_sprite.Load(a_icon);
            self.m_total = a_total;
            self.UpdateQuantity(a_count);
        }

        [Restores(Tally, "UpdateQuantity")]
        public static void Tally_UpdateQuantity(UIVisual_ItemTally self, int a_count)
        {
            if (self.m_fillImage != null)
            {
                self.m_fillImage.fillAmount = (float)a_count / (float)self.m_total;
                self.m_label.text = (self.m_total - a_count).ToString();
            }
            else
            {
                self.m_label.text = string.Format("{0}/{1}", a_count, self.m_total);
            }
            UIStyleProperty<Color>.Ref colourRef = a_count >= self.m_total ? self.m_positiveColour : self.m_negativeColour;
            // fallback constant 0x184808D10 = (0, 0, 0, 1)
            self.m_label.color = colourRef.GetOrElse(new Color(0f, 0f, 0f, 1f)); // approx: inlined UIStyleProperty<Color>.Ref.GetOrElse (TryGetValue, else the default: same body)
        }
    }
}
