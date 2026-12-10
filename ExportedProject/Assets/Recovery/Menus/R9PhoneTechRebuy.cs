using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.PlayerModules;
using Core.Actors.Placement;
using Core.Actors.Types;
using Core.Audio;
using Core.Commands;
using Core.Common;
using Core.GameData;
using Core.GameData.Data;
using Core.ImportExport.UI;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Networking;
using Core.TechTree;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus.Tech;
using Core.UI.Menus.Phone.AppMenus.Tech.Rebuy;
using Core.UISelection;
using Core.Utils;
using DG.Tweening;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Entry = Core.TechTree.TechTreeRebuySO.Entry;
using IData = Core.ImportExport.UI.UIVisual_ImportCategoriesBase<Core.TechTree.TechTreeRebuySO.Entry, Core.UI.Menus.Phone.AppMenus.Tech.Rebuy.UIV_TechRebuyCategoryItem>.IData;

namespace GGT.Recovery.Menus
{
    // Native: UIV_TechMode_Rebuy.txt, UIV_TechRebuyCategories.txt, UIV_TechRebuyCategoryItem.txt, UIV_TechRebuyInventory.txt.
    // UIV_TechMode_Rebuy fields: m_categories +144, m_categorySelectableContainer +152, m_itemInventory +160,
    // m_itemSelectableContainer +168, m_onPurchaseSound +176, m_categorySelectableGroup +184, m_itemSelectableGroup +192,
    // m_prevCategory +200. UIV_Group: OnItemSubmitted +248, OnItemSelected +256, ActiveSource +264;
    // categories: m_importData +288; inventory: m_hoverInfo +272. The <>c lambdas are written inline.
    public static class R9PhoneTechRebuyMode
    {
        const string T = "Core.UI.Menus.Phone.AppMenus.Tech.Rebuy.UIV_TechMode_Rebuy";
        const string Cats = "Core.UI.Menus.Phone.AppMenus.Tech.Rebuy.UIV_TechRebuyCategories";
        const string CatItem = "Core.UI.Menus.Phone.AppMenus.Tech.Rebuy.UIV_TechRebuyCategoryItem";
        const string Inv = "Core.UI.Menus.Phone.AppMenus.Tech.Rebuy.UIV_TechRebuyInventory";

        // ================================================================ UIV_TechMode_Rebuy

        [Restores(T, ".ctor")]
        public static void Ctor(UIV_TechMode_Rebuy self) { }

        [Restores(T, "TryBack")]
        public static bool TryBack(UIV_TechMode_Rebuy self)
        {
            if (!self.m_itemSelectableGroup.IsActive) return true;
            self.m_categorySelectableGroup.ResumeSelection();
            UIV_TechRebuyCategoryItem visual = self.m_categories.GetVisual(self.m_itemInventory.ActiveSource);
            if (visual != null) visual.Toggle(false);
            self.m_itemInventory.m_hoverInfo.Deactivate(true); // ClearHover inlined natively
            self.m_itemInventory.Clear(true);
            return false;
        }

        [Restores(T, "CreateInternal")]
        public static void CreateInternal(UIV_TechMode_Rebuy self)
        {
            self.__base_CreateInternal();
            self.m_categorySelectableGroup = new UISelectionGroup<UIV_TechRebuyCategoryItem, IData>(
                self.OwnerPlayerId, self.m_categorySelectableContainer, v => v.Data, false, null);
            self.m_itemSelectableGroup = new UISelectionGroup<UIV_TechRebuyItem, Entry>(
                self.OwnerPlayerId, self.m_itemSelectableContainer, v => v.Data, false, null);
            self.m_prevCategory = null;
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIV_TechMode_Rebuy self, bool a_saveDesiredState)
        {
            if (a_saveDesiredState) self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            self.m_categories.BuildCategories();
        }

        [Restores(T, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIV_TechMode_Rebuy self, bool a_saveDesiredState)
        {
            if (a_saveDesiredState && self.m_desiredActiveState != Core.UI.UIBehaviour.EState.None)
                self.m_desiredActiveState = Core.UI.UIBehaviour.EState.False;
            self.m_categories.Clear(true);
            self.m_categorySelectableGroup.m_prevSelectedObject = null;
            self.m_itemInventory.Clear(true);
            self.m_itemSelectableGroup.m_prevSelectedObject = null;
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIV_TechMode_Rebuy self)
        {
            self.m_itemInventory.OnItemSubmitted.AddListener(self.INPUT_OnItemSubmitted);
            self.m_itemInventory.OnItemSelected.AddListener(self.INPUT_OnItemSelected);
            self.m_categories.OnItemSubmitted.AddListener(self.INPUT_OnCategorySubmitted);
            self.TechTree.TechTreeRebuy.OnEntryUnlocked.AddListener(self.EVENT_OnEntryUnlocked);
            self.m_categorySelectableGroup.RegisterEvents(true);
            self.m_itemSelectableGroup.RegisterEvents(true);
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIV_TechMode_Rebuy self)
        {
            self.m_itemInventory.OnItemSubmitted.RemoveListener(self.INPUT_OnItemSubmitted);
            self.m_itemInventory.OnItemSelected.RemoveListener(self.INPUT_OnItemSelected);
            self.m_categories.OnItemSubmitted.RemoveListener(self.INPUT_OnCategorySubmitted);
            self.TechTree.TechTreeRebuy.OnEntryUnlocked.RemoveListener(self.EVENT_OnEntryUnlocked);
            self.m_categorySelectableGroup.DeregisterEvents();
            self.m_itemSelectableGroup.DeregisterEvents();
        }

        [Restores(T, "OnModeFocused")]
        public static void OnModeFocused(UIV_TechMode_Rebuy self)
        {
            IData data = self.m_categorySelectableGroup.m_selectedData;
            if (data == null && self.m_prevCategory != null)
            {
                self.m_categorySelectableGroup.m_selectedData = self.m_prevCategory;
                data = self.m_prevCategory;
            }
            self.m_categorySelectableGroup.ResumeSelection();
            if (data != null && self.m_categories.TryGetVisualForData(data, out UIV_TechRebuyCategoryItem visual))
            {
                self.INPUT_OnCategorySubmitted(visual, data);
                return;
            }
            self.m_itemInventory.m_hoverInfo.Deactivate(true); // ClearHover inlined natively
        }

        [Restores(T, "EVENT_OnEntryUnlocked")]
        public static void EVENT_OnEntryUnlocked(UIV_TechMode_Rebuy self, Entry a_obj)
        {
            if (self.m_itemInventory.TryGetVisualForData(a_obj, out UIV_TechRebuyItem visual))
            {
                visual.Refresh();
                self.m_itemInventory.TryRefreshHover(visual); // inlined natively
            }
        }

        [Restores(T, "INPUT_OnItemSubmitted")]
        public static void INPUT_OnItemSubmitted(UIV_TechMode_Rebuy self, UIV_TechRebuyItem a_visual, Entry a_data)
        {
            TechTreeRebuySO.Instance rebuy = SingletonManager<GameDataManager>.Instance.TechTree.TechTreeRebuy;
            if (!rebuy.CanPurchase(a_data)) return;
            if (!PlayerPermissionSO.HasPermission(self.OwnerActorId, PlayerPermissionSO.EMPPermission.Purchase_EGO)) return;
            CMD_TechMode_Rebuy.Run(self.OwnerActorId, a_data);
            SingletonManager<AudioManager>.Instance.PlaySoundGlobal(self.m_onPurchaseSound, true, false);
            a_visual.OnSuccessfulPurchase();
        }

        [Restores(T, "INPUT_OnItemSelected")]
        public static void INPUT_OnItemSelected(UIV_TechMode_Rebuy self, UIV_TechRebuyItem a_visual, Entry a_data)
        {
            int playerId = self.OwnerActorId;
            UID sourceId = self.TechTree.TechTreeRebuy.Source.GUID;
            SeenDataModule.Component.MarkAsSeen<ActorType>(playerId, sourceId, a_data.Item);
            self.m_categories.Refresh(a_visual.m_source);
            a_visual.RefreshState(); // inlined natively
        }

        [Restores(T, "HasUnseenItems")]
        public static bool HasUnseenItems(UIV_TechMode_Rebuy self) => self.m_categories.HasUnseenItems();

        [Restores(T, "INPUT_OnCategorySubmitted")]
        public static void INPUT_OnCategorySubmitted(UIV_TechMode_Rebuy self, UIV_TechRebuyCategoryItem a_visual, IData a_data)
        {
            self.m_prevCategory = a_data;
            if (self.m_itemInventory.ActiveSource != null)
            {
                UIV_TechRebuyCategoryItem previous = self.m_categories.GetVisual(self.m_itemInventory.ActiveSource);
                if (previous == a_visual)
                {
                    self.m_itemSelectableGroup.ResumeSelection();
                    return;
                }
                if (previous != null) previous.Toggle(false);
            }
            if (!self.m_categories.m_importData.TryGetValue(a_data, out List<Entry> items))
            {
                self.m_itemInventory.Clear(true);
                return;
            }
            a_visual.Toggle(true);
            self.m_itemInventory.Set(a_data, items);
            self.m_itemSelectableGroup.PrevSelectedObject = null;
            self.m_itemSelectableGroup.ResumeSelection();
        }

        // ================================================================ UIV_TechRebuyCategories

        [Restores(Cats, ".ctor")]
        public static void Cats_Ctor(UIV_TechRebuyCategories self) { }

        // entries of the rebuy source that are unlocked (same loop in HasUnseenItemsInternal and AddData)
        static void CollectUnlocked(TechTreeRebuySO.Instance a_rebuy, List<Entry> a_list)
        {
            Entry[] entries = a_rebuy.Source.m_entries;
            for (int i = 0; i < entries.Length; i++)
            {
                Entry entry = entries[i];
                if (entry.IsUnlocked()) a_list.Add(entry);
            }
        }

        [Restores(Cats, "HasUnseenItemsInternal")]
        public static bool Cats_HasUnseenItemsInternal(UIV_TechRebuyCategories self)
        {
            TechTreeRebuySO.Instance rebuy = SingletonManager<GameDataManager>.Instance.TechTree.TechTreeRebuy;
            using (ThreadSafeListPool<Entry>.Get(out List<Entry> unlocked))
            {
                CollectUnlocked(rebuy, unlocked);
                TechTreeRebuySO source = SingletonManager<GameDataManager>.Instance.TechTree.TechTreeRebuy.Source;
                foreach (Entry entry in unlocked)
                {
                    if (!SeenDataModule.Component.IsSeen<ActorType>(self.OwnerActorId, source.GUID, entry.Item)) return true;
                }
                return false;
            }
        }

        [Restores(Cats, "RefreshItemState")]
        public static void Cats_RefreshItemState(UIV_TechRebuyCategories self, UIV_TechRebuyCategoryItem a_visual, List<Entry> a_importData)
        {
            TechTreeRebuySO.Instance rebuy = SingletonManager<GameDataManager>.Instance.TechTree.TechTreeRebuy;
            foreach (Entry entry in a_importData)
            {
                if (!SeenDataModule.Component.IsSeen<ActorType>(self.OwnerActorId, rebuy.Source.GUID, entry.Item))
                {
                    a_visual.m_unseenImage.enabled = true;
                    return;
                }
            }
            a_visual.m_unseenImage.enabled = false;
        }

        [Restores(Cats, "AddData")]
        public static void Cats_AddData(UIV_TechRebuyCategories self)
        {
            TechTreeRebuySO.Instance rebuy = SingletonManager<GameDataManager>.Instance.TechTree.TechTreeRebuy;
            using (ThreadSafeListPool<Entry>.Get(out List<Entry> unlocked))
            {
                CollectUnlocked(rebuy, unlocked);
                foreach (Entry entry in unlocked)
                {
                    ActorType item = entry.Item;
                    if (item is PropActorType prop)
                    {
                        IData data = self.GetOrCreateDataForProp(prop);
                        self.m_importData[data].Add(entry);
                    }
                    else
                    {
                        Debug.LogException(new Exception(string.Format("Unhandled contents type: {0}", item.GetType())));
                    }
                }
            }
        }

        [Restores(Cats, "SortItems")]
        public static int Cats_SortItems(UIV_TechRebuyCategories self, Entry a_itemA, Entry a_itemB)
        {
            string nameA = a_itemA.Item.m_displayName.GetTranslation(ELocalPlayerId.None);
            string nameB = a_itemB.Item.m_displayName.GetTranslation(ELocalPlayerId.None);
            // Native has String.Compare(nameA, nameB, StringComparison.CurrentCultureIgnoreCase) inlined; written out as read:
            // reference check, null checks, then CultureInfo.CurrentCulture.CompareInfo.Compare(nameA, nameB, IgnoreCase).
            // Verified: 0x1803E1A30 is a virtual-call helper (jmp [vtable + 0x138 + 16*cx]); cx = 7 = slot 7 (@424) of CompareInfo =
            // Compare(string, string, CompareOptions); it forwards r8 = nameA, r9 = nameB and the stack argument [rsp+0x20] = 1.
            if ((object)nameA == (object)nameB) return 0;
            if (nameA == null) return -1;
            if (nameB == null) return 1;
            return System.Globalization.CultureInfo.CurrentCulture.CompareInfo.Compare(nameA, nameB,
                System.Globalization.CompareOptions.IgnoreCase);
        }

        // ================================================================ UIV_TechRebuyCategoryItem

        [Restores(CatItem, ".ctor")]
        public static void CatItem_Ctor(UIV_TechRebuyCategoryItem self) { }

        [Restores(CatItem, "OnSetInternal")]
        public static void CatItem_OnSetInternal(UIV_TechRebuyCategoryItem self)
        {
            self.Data.Populate(self);
        }

        // ================================================================ UIV_TechRebuyInventory

        [Restores(Inv, ".ctor")]
        public static void Inv_Ctor(UIV_TechRebuyInventory self) { }

        [Restores(Inv, "ClearHover")]
        public static void Inv_ClearHover(UIV_TechRebuyInventory self)
        {
            self.m_hoverInfo.Deactivate(true);
        }

        [Restores(Inv, "TryRefreshHover")]
        public static void Inv_TryRefreshHover(UIV_TechRebuyInventory self, UIV_TechRebuyItem a_visual)
        {
            if (self.m_hoverInfo.IsTarget(a_visual)) self.m_hoverInfo.Refresh();
        }

        [Restores(Inv, "OnHoveredInternal")]
        public static void Inv_OnHoveredInternal(UIV_TechRebuyInventory self, UIV_TechRebuyItem a_visual, bool a_isHovered)
        {
            UIV_TechHoverInfo hoverInfo = self.m_hoverInfo;
            if (!a_isHovered)
            {
                if (hoverInfo.IsTarget(a_visual)) self.m_hoverInfo.Clear(); // inlined natively
                return;
            }
            hoverInfo.Set(a_visual); // inlined natively
            self.m_hoverInfo.Activate(true);
        }

        [Restores(Inv, "OnDeactivateInternal")]
        public static void Inv_OnDeactivateInternal(UIV_TechRebuyInventory self, bool a_saveDesiredState)
        {
            if (a_saveDesiredState && self.m_desiredActiveState != Core.UI.UIBehaviour.EState.None)
                self.m_desiredActiveState = Core.UI.UIBehaviour.EState.False;
            self.m_hoverInfo.Deactivate(true);
        }
    }

    // Native: UIV_TechRebuyItem.txt, UIV_TechHoverInfo.txt (objdis checked for RefreshQuantity, OnSuccessfulPurchase,
    // Refresh and GetTargetPosition). UIV_GroupItem: m_source +216, Data +224.
    public static class R9PhoneTechRebuyItem
    {
        const string Item = "Core.UI.Menus.Phone.AppMenus.Tech.Rebuy.UIV_TechRebuyItem";
        const string Hover = "Core.UI.Menus.Phone.AppMenus.Tech.Rebuy.UIV_TechHoverInfo";

        // ================================================================ UIV_TechRebuyItem

        [Restores(Item, ".ctor")]
        public static void Item_Ctor(UIV_TechRebuyItem self) { }

        [Restores(Item, "OnSetInternal")]
        public static void Item_OnSetInternal(UIV_TechRebuyItem self)
        {
            IconModule iconModule = self.Data.Item.GetModule<IconModule>();
            AssetReferenceSprite sprite = iconModule != null ? iconModule.m_iconSprite : null;
            self.m_icon.Load(sprite);
            self.Refresh();
        }

        [Restores(Item, "Refresh")]
        public static void Item_Refresh(UIV_TechRebuyItem self)
        {
            // TechTreeRebuySO.GetPurchaseDetails inlined natively
            TechTreeRebuySO.GetPurchaseDetails(self.Data, out self.m_numPurchases, out self.m_hasReachedMax, out self.m_cost);
            self.RefreshCost(); // inlined natively
            self.RefreshQuantity();
            self.RefreshState(); // inlined natively
        }

        [Restores(Item, "RefreshCost")]
        public static void Item_RefreshCost(UIV_TechRebuyItem self)
        {
            if (!self.m_hasReachedMax)
            {
                self.m_costDisplay.Activate(false);
                self.m_purchaseLimitReached.Deactivate(false);
                self.m_costDisplay.SetCost(self.m_cost);
                self.m_costDisplayContainer.SetActive(true);
            }
            else
            {
                self.m_purchaseLimitReached.Activate(false);
                self.m_costDisplay.Deactivate(false);
                self.m_costDisplayContainer.SetActive(false);
            }
        }

        [Restores(Item, "RefreshQuantity")]
        public static void Item_RefreshQuantity(UIV_TechRebuyItem self)
        {
            if (self.m_labelString.IsEmpty)
            {
                self.m_labelString = new LocalizedString("UI/ImportApp/ImportItemTitle");
            }
            self.m_labelString.SetParameter("QUANTITY", self.Data.AmountToUnlock);
            self.m_labelString.SetParameter("NAME", self.Data.Item.m_displayName.GetTranslation(ELocalPlayerId.None));
            self.m_label.Set(self.m_labelString);

            (int, int) quantity = PropPlacementUtils.GetAvailableQuantity<PropActorType, GameData_Inventory_Props>(
                self.Data.Item as PropActorType, false);
            int first = Mathf.Clamp(quantity.Item1, 0, 99);
            int second = Mathf.Clamp(quantity.Item2, 0, 99);
            self.m_tally.text = string.Format("{0} / {1}", first, second);

            Core.UI.Style.UIStyleProperty<Color>.Ref colourRef =
                quantity.Item1 < quantity.Item2 ? self.m_defaultTallyColour : self.m_fullTallyColour;
            Color colour = Color.white; // Ref.GetOrElse(Color.white) inlined natively
            if (colourRef.TryGetValue(out Color styled)) colour = styled;
            self.m_tallyBG.color = colour;

            if (self.Data.MaxPurchaseCount <= 0)
            {
                self.m_rebuyCountContainer.SetActive(false);
                return;
            }
            self.m_rebuyCountContainer.SetActive(true);
            LocalizedString purchased = new LocalizedString("UI/TechRebuy/PurchasedXofY");
            purchased.SetParameter("NUM_PURCHASES", self.m_numPurchases);
            purchased.SetParameter("MAX", self.Data.MaxPurchaseCount);
            self.m_rebuyCount.Set(purchased);
        }

        [Restores(Item, "RefreshState")]
        public static void Item_RefreshState(UIV_TechRebuyItem self)
        {
            self.m_unseenImage.enabled = !self.IsSeen();
        }

        [Restores(Item, "IsSeen")]
        public static bool Item_IsSeen(UIV_TechRebuyItem self)
        {
            if (SingletonManager<GameDataManager>.Instance.TechTree == null) return false;
            if (SingletonManager<GameDataManager>.Instance.TechTree.TechTreeRebuy == null) return false;
            int playerId = self.OwnerActorId;
            UID sourceId = SingletonManager<GameDataManager>.Instance.TechTree.TechTreeRebuy.Source.GUID;
            return SeenDataModule.Component.IsSeen<ActorType>(playerId, sourceId, self.Data.Item);
        }

        [Restores(Item, "OnSuccessfulPurchase")]
        public static void Item_OnSuccessfulPurchase(UIV_TechRebuyItem self)
        {
            self.m_onPurchaseFXImage.gameObject.SetActive(true);
            self.m_onPurchaseFXImage.color = Color.white;
            self.m_onPurchaseFXImage.rectTransform.anchorMin = Vector2.zero;
            self.m_onPurchaseFXImage.rectTransform.anchorMax = Vector2.one;
            self.m_sequence = DOTween.Sequence();
            // Native inlines three DOTween extension bodies here; they equal the methods of this project's DOTween.dll:
            //   Insert(s, at, t)   = if (ValidateAddToSequence(s, t, false)) Sequence.DoInsert(s, t, at)   (at = 0f, three times)
            //   SetEase(t, Ease)   = if (t != null && t.active) { t.easeType = 18 (OutExpo, not a flash ease); t.customEase = null; }
            //   OnComplete(t, cb)  = if (t != null && t.active) t.onComplete = cb
            // SetEase(T, AnimationCurve) on the fade is a real call natively.
            Tween fade = self.m_onPurchaseFXImage.DOFade(0f, 0.5f).SetEase(self.m_purchaseFXAlphaCurve);
            self.m_sequence.Insert(0f, fade); // approx: inlined TweenSettingsExtensions.Insert
            Tween anchorMin = self.m_onPurchaseFXImage.rectTransform.DOAnchorMin(new Vector2(-0.1f, 0f), 0.5f, false)
                .SetEase(Ease.OutExpo); // approx: inlined TweenSettingsExtensions.SetEase(T, Ease)
            self.m_sequence.Insert(0f, anchorMin); // approx: inlined TweenSettingsExtensions.Insert
            Tween anchorMax = self.m_onPurchaseFXImage.rectTransform.DOAnchorMax(new Vector2(1.1f, 1f), 0.5f, false)
                .SetEase(Ease.OutExpo); // approx: inlined TweenSettingsExtensions.SetEase(T, Ease)
            self.m_sequence.Insert(0f, anchorMax); // approx: inlined TweenSettingsExtensions.Insert
            self.m_sequence.OnComplete(self.OnSuccessfulComplete); // approx: inlined TweenSettingsExtensions.OnComplete
        }

        [Restores(Item, "OnSuccessfulComplete")]
        public static void Item_OnSuccessfulComplete(UIV_TechRebuyItem self)
        {
            self.m_onPurchaseFXImage.gameObject.SetActive(false);
            self.m_onPurchaseFXImage.rectTransform.anchorMin = Vector2.zero;
            self.m_onPurchaseFXImage.rectTransform.anchorMax = Vector2.one;
            if (self.m_sequence != null)
            {
                self.m_sequence.Kill(false);
                self.m_sequence = null;
            }
        }

        // ================================================================ UIV_TechHoverInfo

        [Restores(Hover, ".ctor")]
        public static void Hover_Ctor(UIV_TechHoverInfo self)
        {
            self.m_bottomOffset = 32f;
        }

        [Restores(Hover, ".cctor")]
        public static void Hover_Cctor()
        {
            UIV_TechHoverInfo.s_myWorldCorners = new Vector3[4];
            UIV_TechHoverInfo.s_targetCorners = new Vector3[4];
            UIV_TechHoverInfo.s_boundsCorners = new Vector3[4];
        }

        [Restores(Hover, "Refresh")]
        public static void Hover_Refresh(UIV_TechHoverInfo self)
        {
            if (self.m_visual == null) return;
            TechTreeRebuySO.Entry entry = self.m_visual.Data;
            if (self.m_labelString.IsEmpty)
            {
                self.m_labelString = new LocalizedString("UI/ImportApp/ImportItemTitle");
            }
            self.m_labelString.SetParameter("QUANTITY", entry.AmountToUnlock);
            self.m_labelString.SetParameter("NAME", entry.Item.m_displayName.GetTranslation(ELocalPlayerId.None));
            self.m_title.Set(self.m_labelString);

            (int, int) quantity = PropPlacementUtils.GetAvailableQuantity<PropActorType, GameData_Inventory_Props>(
                entry.Item as PropActorType, false);
            if (self.m_ownedString.IsEmpty)
            {
                self.m_ownedString = new LocalizedString("UI/ImportApp/OwnedString");
            }
            if (self.m_placedInTownString.IsEmpty)
            {
                self.m_placedInTownString = new LocalizedString("UI/ImportApp/PlacedString");
            }
            self.m_placedInTownString.SetParameter("VALUE", LocalizationUtils.FormatNumber(quantity.Item1));
            self.m_ownedString.SetParameter("VALUE", LocalizationUtils.FormatNumber(quantity.Item2));
            self.m_ownedLabel.Set(self.m_ownedString);
            self.m_placedLabel.Set(self.m_placedInTownString);
        }

        [Restores(Hover, "Clear")]
        public static void Hover_Clear(UIV_TechHoverInfo self)
        {
            self.m_visual = null;
            self.Deactivate(true);
        }

        [Restores(Hover, "IsTarget")]
        public static bool Hover_IsTarget(UIV_TechHoverInfo self, UIV_TechRebuyItem a_visual) => self.m_visual == a_visual;

        [Restores(Hover, "Set")]
        public static void Hover_Set(UIV_TechHoverInfo self, UIV_TechRebuyItem a_visual)
        {
            self.m_visual = a_visual;
            self.Refresh();
            self.Attach(); // inlined natively
        }

        [Restores(Hover, "Attach")]
        public static void Hover_Attach(UIV_TechHoverInfo self)
        {
            Transform transform = self.transform;
            transform.position = self.GetTargetPosition(self.m_visual.RectTransform);
        }

        [Restores(Hover, "GetTargetPosition")]
        public static Vector3 Hover_GetTargetPosition(UIV_TechHoverInfo self, RectTransform a_target)
        {
            Rect worldRect = self.m_selfBoundsContainer.GetWorldRect();
            a_target.GetWorldCorners(UIV_TechHoverInfo.s_targetCorners);
            self.m_visibilityBounds.GetWorldCorners(UIV_TechHoverInfo.s_boundsCorners);
            Vector3 corner = UIV_TechHoverInfo.s_targetCorners[0];
            Vector3 result = new Vector3(corner.x, corner.y - self.m_bottomOffset, 0f);
            if (corner.x + worldRect.width > UIV_TechHoverInfo.s_boundsCorners[2].x)
            {
                result.x = UIV_TechHoverInfo.s_boundsCorners[2].x - worldRect.width;
            }
            if (UIV_TechHoverInfo.s_boundsCorners[0].y > result.y - worldRect.height)
            {
                result.y = worldRect.height + UIV_TechHoverInfo.s_targetCorners[1].y;
            }
            return result;
        }
    }
}
