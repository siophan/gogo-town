using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Types;
using Core.Audio;
using Core.Common;
using Core.GameData;
using Core.GameData.Data;
using Core.Localization;
using Core.Localization.Components;
using Core.Managers;
using Core.Networking;
using Core.TechTree;
using Core.TechTree.Package;
using Core.UI;
using Core.UI.Components;
using Core.UI.Menus.Phone.AppMenus.Tech;
using Core.UI.Menus.Phone.AppMenus.Tech.Explorer;
using Core.UI.Visuals.Buttons;
using Core.Utils;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.Menus
{
    // Native: UIV_PackageContents.txt, UIV_PackageDescription.txt, UIV_PackageExplorer.txt, UIV_PurchasePrompt.txt
    // (objdis checked for the float paths of SetIndex, SetChargeSound, EVENT_JiggleInteractHeld, DoUpdateInternal and
    // the rect read of UIV_PackageContents.SetPackage). The <>c sort lambdas are written inline.
    public static class R9PhoneTechExplorer
    {
        const string Contents = "Core.UI.Menus.Phone.AppMenus.Tech.Explorer.UIV_PackageContents";
        const string Description = "Core.UI.Menus.Phone.AppMenus.Tech.Explorer.UIV_PackageDescription";
        const string Explorer = "Core.UI.Menus.Phone.AppMenus.Tech.Explorer.UIV_PackageExplorer";
        const string Prompt = "Core.UI.Menus.Phone.AppMenus.Tech.Explorer.UIV_PurchasePrompt";

        // <>c.<SetPackage>b__4_0 / b__8_0: ascending PackageContents.SortOrder
        static int CompareSortOrder(PackageContents a, PackageContents b)
        {
            int orderA = a.SortOrder;
            int orderB = b.SortOrder;
            if (orderA < orderB) return -1;
            return orderA > orderB ? 1 : 0;
        }

        // ================================================================ UIV_PackageContents

        [Restores(Contents, "get_NumPages")]
        public static int Contents_get_NumPages(UIV_PackageContents self)
        {
            int count = self.m_items.Count;
            return Mathf.CeilToInt((float)count / (float)self.GetComponent<GridLayoutGroup>().constraintCount);
        }

        [Restores(Contents, "SetPackage")]
        public static void Contents_SetPackage(UIV_PackageContents self, TechTreeSO.Package a_package)
        {
            self.m_parent.ReturnAllChildren(self.m_contentsItemPrefab, ref self.m_items);
            using (ThreadSafeListPool<PackageContents>.Get(out List<PackageContents> sorted))
            {
                sorted.AddRange(a_package.Contents);
                sorted.Sort(CompareSortOrder);
                Vector2 zero = new Vector2(0f, 0f);
                // native iterates the sorted copy's count but reads a_package.Contents[i]
                for (int i = 0; i < sorted.Count; i++)
                {
                    PackageContents contents = a_package.Contents[i];
                    if (contents.IsHidden) continue;
                    UIV_PackageContentsItem item = self.m_parent.CreatePooledChild(self.m_contentsItemPrefab, self.RectTransform);
                    item.Set(contents, false);
                    self.m_items.Add(item);
                    item.RectTransform.anchoredPosition = zero;
                }
                RectTransform target = self.RectTransform;
                Rect rect = self.RectTransform.rect;
                target.anchoredPosition = new Vector2(rect.width, 0f);
            }
        }

        [Restores(Contents, "Clear")]
        public static void Contents_Clear(UIV_PackageContents self)
        {
            self.m_parent.ReturnAllChildren(self.m_contentsItemPrefab, ref self.m_items);
        }

        [Restores(Contents, ".ctor")]
        public static void Contents_Ctor(UIV_PackageContents self)
        {
            self.m_items = new List<UIV_PackageContentsItem>();
        }

        // ================================================================ UIV_PackageDescription

        [Restores(Description, "SetPackage")]
        public static void Description_SetPackage(UIV_PackageDescription self, TechTreeSO a_tree, TechTreeSO.Package a_package)
        {
            self.m_parent.ReturnAllChildren(self.m_packageDescriptionPrefab, ref self.m_items);
            self.m_parent.ReturnAllChildren(self.m_itemGridPrefab, ref self.m_gridItems);
            using (ThreadSafeDictionaryPool<PackageCategory, int>.Get(out Dictionary<PackageCategory, int> counts))
            using (ThreadSafeListPool<PackageContents>.Get(out List<PackageContents> sorted))
            {
                sorted.AddRange(a_package.Contents);
                sorted.Sort(CompareSortOrder);
                foreach (PackageContents contents in sorted)
                {
                    if (contents.IsHidden) continue;
                    PackageCategory category = a_tree.GetPackageCategory(contents);
                    counts.TryAdd(category, 0);
                    counts[category] = counts[category] + 1;
                    UIC_AddressableImage image = self.m_parent.CreatePooledChild(self.m_itemGridPrefab, self.m_pool, self.m_itemGrid);
                    image.Load(contents.Sprite);
                    self.m_gridItems.Add(image);
                }
                foreach (KeyValuePair<PackageCategory, int> pair in counts)
                {
                    UIV_PackageDescriptionItem item =
                        self.m_parent.CreatePooledChild(self.m_packageDescriptionPrefab, self.m_descriptionContainer);
                    PackageCategory category = pair.Key;
                    LocalizedString text = new LocalizedString(LocalizedString.__f_m_uid(ref category.Title));
                    text.AddParameter("VALUE", pair.Value.ToString());
                    item.Set(category.Icon, text); // inlined natively
                    self.m_items.Add(item);
                }
                self.m_textComponent.Set(a_package.Description);
            }
        }

        [Restores(Description, "Clear")]
        public static void Description_Clear(UIV_PackageDescription self)
        {
            self.m_parent.ReturnAllChildren(self.m_packageDescriptionPrefab, ref self.m_items);
            self.m_parent.ReturnAllChildren(self.m_itemGridPrefab, ref self.m_gridItems);
        }

        [Restores(Description, ".ctor")]
        public static void Description_Ctor(UIV_PackageDescription self)
        {
            self.m_items = new List<UIV_PackageDescriptionItem>();
            self.m_pool = new List<UIC_AddressableImage>();
            self.m_gridItems = new List<UIC_AddressableImage>();
        }

        // ================================================================ UIV_PackageExplorer

        [Restores(Explorer, "get_NumPages")]
        public static int Explorer_get_NumPages(UIV_PackageExplorer self) => self.m_contents.NumPages + 1;

        [Restores(Explorer, "RegisterEventsInternal")]
        public static void Explorer_RegisterEventsInternal(UIV_PackageExplorer self)
        {
            self.m_leftPrompt.OnSubmitted.AddListener(self.INPUT_OnLeft);
            self.m_rightPrompt.OnSubmitted.AddListener(self.INPUT_OnRight);
        }

        [Restores(Explorer, "DeregisterEventsInternal")]
        public static void Explorer_DeregisterEventsInternal(UIV_PackageExplorer self)
        {
            self.m_leftPrompt.OnSubmitted.RemoveListener(self.INPUT_OnLeft);
            self.m_rightPrompt.OnSubmitted.RemoveListener(self.INPUT_OnRight);
        }

        [Restores(Explorer, "INPUT_OnLeft")]
        public static void Explorer_INPUT_OnLeft(UIV_PackageExplorer self)
        {
            self.SetIndex(self.m_index - 1, false);
        }

        [Restores(Explorer, "INPUT_OnRight")]
        public static void Explorer_INPUT_OnRight(UIV_PackageExplorer self)
        {
            self.SetIndex(self.m_index + 1, false);
        }

        [Restores(Explorer, "SetPackage")]
        public static void Explorer_SetPackage(UIV_PackageExplorer self, TechTreeSO a_tree, TechTreeSO.Package a_package)
        {
            self.Package = a_package;
            self.m_description.SetPackage(a_tree, a_package);
            self.m_contents.SetPackage(a_package);
            self.m_pips.Set(self.m_contents.NumPages + 1, 0, null); // UIV_Pips.Set inlined natively
            self.SetIndex(0, true);
        }

        [Restores(Explorer, "SetIndex")]
        public static void Explorer_SetIndex(UIV_PackageExplorer self, int a_index, bool a_snap)
        {
            int pages = self.m_contents.NumPages;
            if (a_index < 0) a_index = 0;
            else if (a_index > pages) a_index = pages;
            self.m_index = a_index;
            self.m_pips.SetIndex(a_index);
            Rect rect = self.m_translationContainer.rect;
            float x = 0f - (float)self.m_index * rect.width;
            if (!a_snap)
            {
                self.m_translationContainer.DOAnchorPos(new Vector2(x, 0f), 0.3f, false);
            }
            else
            {
                self.m_translationContainer.anchoredPosition = new Vector2(x, 0f);
            }
            self.m_leftPrompt.Group.interactable = self.m_index > 0;
            CanvasGroup rightGroup = self.m_rightPrompt.Group;
            int index = self.m_index;
            rightGroup.interactable = index + 1 < self.m_contents.NumPages + 1;
        }

        [Restores(Explorer, ".ctor")]
        public static void Explorer_Ctor(UIV_PackageExplorer self) { }

        // ================================================================ UIV_PurchasePrompt

        [Restores(Prompt, ".ctor")]
        public static void Prompt_Ctor(UIV_PurchasePrompt self)
        {
            self.OnPurchaseComplete = new Callback();
        }

        [Restores(Prompt, "RegisterEventsInternal")]
        public static void Prompt_RegisterEventsInternal(UIV_PurchasePrompt self)
        {
            self.m_achieveTimer = 0f;
            self.m_onPurchaseFXImage.gameObject.SetActive(false);
            self.m_button.OnTargetReached.AddListener(self.EVENT_OnTargetReached);
            self.m_button.OnHeldActive.AddListener(self.EVENT_JiggleInteractHeld);
            self.m_button.OnHeldEnd.AddListener(self.EVENT_HeldEnd);
            ComponentManagerEvents events = SingletonManager<ActorManager>.Instance.m_components.Events;
            events.AddEventListener<PlayerActorType.Component>(self.OwnerActorId, new EventDelegate(self.EVENT_OnPermissionsChanged));
        }

        [Restores(Prompt, "DeregisterEventsInternal")]
        public static void Prompt_DeregisterEventsInternal(UIV_PurchasePrompt self)
        {
            self.m_button.OnTargetReached.RemoveListener(self.EVENT_OnTargetReached);
            self.m_button.OnHeldActive.RemoveListener(self.EVENT_JiggleInteractHeld);
            self.m_button.OnHeldEnd.RemoveListener(self.EVENT_HeldEnd);
            ComponentManagerEvents events = SingletonManager<ActorManager>.Instance.m_components.Events;
            events.RemoveEventListener<PlayerActorType.Component>(self.OwnerActorId, new EventDelegate(self.EVENT_OnPermissionsChanged));
            self.RemoveChargeSound();
        }

        [Restores(Prompt, "EVENT_OnPermissionsChanged")]
        public static void Prompt_EVENT_OnPermissionsChanged(UIV_PurchasePrompt self, int a_obj)
        {
            self.Refresh();
        }

        [Restores(Prompt, "EVENT_OnTargetReached")]
        public static void Prompt_EVENT_OnTargetReached(UIV_PurchasePrompt self)
        {
            self.RemoveChargeSound();
            if (self.OnPurchaseComplete != null) self.OnPurchaseComplete.Invoke();
            self.SetNoAction(self.m_alreadyPurchasedText);
            self.m_backgroundImage.color = self.m_hasPurchasedCol;
            SingletonManager<AudioManager>.Instance.PlaySoundGlobal(self.m_onPurchaseSound, true, false);
            self.m_button.m_eventDispatched = false;
            self.m_button.StopHold();
            self.m_achieveTimer = 1f;
        }

        [Restores(Prompt, "SetChargeSound")]
        public static void Prompt_SetChargeSound(UIV_PurchasePrompt self, float a_alpha)
        {
            if (self.m_onPurchaseChargeSound == null) return;
            if (self.m_opChargeSound == null)
            {
                self.m_opChargeSound = SingletonManager<AudioManager>.Instance.PlaySoundGlobal(self.m_onPurchaseChargeSound, false, true);
            }
            float volume = self.m_chargeCurveVolume.Evaluate(Mathf.Clamp01(a_alpha));
            float pitch = self.m_chargeCurvePitch.Evaluate(Mathf.Clamp01(a_alpha));
            self.m_opChargeSound.SetModVolumeImmediate(volume); // both inlined natively
            self.m_opChargeSound.SetPitchImmediate(pitch);
        }

        [Restores(Prompt, "RemoveChargeSound")]
        public static void Prompt_RemoveChargeSound(UIV_PurchasePrompt self)
        {
            if (self.m_opChargeSound != null)
            {
                SingletonManager<AudioManager>.Instance.TerminateEvent(self.m_opChargeSound);
                self.m_opChargeSound = null;
            }
        }

        [Restores(Prompt, "EVENT_JiggleInteractHeld")]
        public static void Prompt_EVENT_JiggleInteractHeld(UIV_PurchasePrompt self, float a_heldProgress)
        {
            self.SetChargeSound(a_heldProgress);
            if (self.m_interactJiggleRef != null)
            {
                // SetNoiseSpeed / SetTransitionSpeed inlined natively
                self.m_interactJiggleRef.m_noiseSpeed = Mathf.Clamp01(a_heldProgress * a_heldProgress) * 60f + 4f;
                self.m_interactJiggleRef.m_transSpeed = Mathf.Clamp01(a_heldProgress) * 1.7f + 0.3f;
                self.m_interactJiggleRef.TriggerPlay(false);
            }
        }

        [Restores(Prompt, "EVENT_HeldEnd")]
        public static void Prompt_EVENT_HeldEnd(UIV_PurchasePrompt self)
        {
            self.RemoveChargeSound();
        }

        [Restores(Prompt, "SetPackage")]
        public static void Prompt_SetPackage(UIV_PurchasePrompt self, TechTreeSO.Instance a_techTree, TechTreeSO.Tier a_tier, TechTreeSO.Package a_package)
        {
            self.m_techTree = a_techTree;
            self.m_tier = a_tier;
            self.m_package = a_package;
            self.m_promptState = UIV_PurchasePrompt.EPromptState.NONE;
            self.Refresh();
        }

        [Restores(Prompt, "Refresh")]
        public static void Prompt_Refresh(UIV_PurchasePrompt self)
        {
            UIV_PurchasePrompt.EPromptState previous = self.m_promptState;
            if (self.m_techTree.IsUnlocked(self.m_package.ID))
            {
                self.SetNoAction(self.m_alreadyPurchasedText);
                self.m_backgroundImage.color = self.m_hasPurchasedCol;
                self.m_promptState = UIV_PurchasePrompt.EPromptState.AlreadyPurchased;
            }
            else if (!self.m_techTree.IsUnlocked(self.m_tier))
            {
                self.m_requirementsNotMetText.ClearParameters();
                int tierIndex = self.m_techTree.Source.Tiers.IndexOf(self.m_tier);
                self.m_requirementsNotMetText.AddParameter("VALUE", tierIndex.ToString());
                self.m_backgroundImage.color = self.m_lockedCol;
                self.SetNoAction(self.m_requirementsNotMetText);
                self.m_promptState = UIV_PurchasePrompt.EPromptState.Locked;
            }
            else
            {
                TechTreeSO.Package package = self.m_package;
                if (SingletonManager<GameDataManager>.Instance.TryGetData(out GameData_EGO ego) &&
                    package.EGOCost <= GameData_Currency.__f_m_amount(ego))
                {
                    if (PlayerPermissionSO.HasPermission(self.OwnerActorId, PlayerPermissionSO.EMPPermission.Purchase_EGO))
                    {
                        self.m_noActionContainer.SetActive(false);
                        self.m_actionContainer.SetActive(true);
                        self.m_canPurchaseText.ClearParameters();
                        self.m_canPurchaseText.AddParameter("VALUE", self.m_package.EGOCost.ToString());
                        self.m_backgroundImage.color = self.m_canPurchaseCol;
                        self.m_button.SetText(self.m_canPurchaseText);
                        self.m_promptState = UIV_PurchasePrompt.EPromptState.ReadyToPurchase;
                    }
                    else
                    {
                        self.SetNoAction(self.m_noPermissionsText);
                        self.m_backgroundImage.color = self.m_cantAffordCol;
                        self.m_promptState = UIV_PurchasePrompt.EPromptState.NoPermissions;
                    }
                }
                else
                {
                    self.m_cantAffordText.ClearParameters();
                    self.m_cantAffordText.AddParameter("VALUE", self.m_package.EGOCost.ToString());
                    self.m_backgroundImage.color = self.m_cantAffordCol;
                    self.SetNoAction(self.m_cantAffordText);
                    self.m_promptState = UIV_PurchasePrompt.EPromptState.CantAfford;
                }
            }
            if (previous == UIV_PurchasePrompt.EPromptState.NONE || previous != self.m_promptState)
            {
                self.m_button.m_eventDispatched = false;
                self.m_button.StopHold();
            }
        }

        [Restores(Prompt, "SetNoAction")]
        public static void Prompt_SetNoAction(UIV_PurchasePrompt self, LocalizedString a_string)
        {
            self.m_noActionContainer.SetActive(true);
            self.m_actionContainer.SetActive(false);
            self.m_noActionLabel.Set(a_string);
        }

        [Restores(Prompt, "DoUpdateInternal")]
        public static void Prompt_DoUpdateInternal(UIV_PurchasePrompt self, float a_deltaTime)
        {
            if (!(self.m_achieveTimer > 0f)) return;
            self.m_achieveTimer -= a_deltaTime * 1.5f;
            float t = Mathf.Clamp01(self.m_achieveTimer);
            float alpha = self.m_purchaseFXAlphaCurve.Evaluate(1f - t);
            self.m_onPurchaseFXImage.color = new Color(1f, 1f, 1f, alpha);
            self.m_onPurchaseFXImage.gameObject.SetActive(self.m_achieveTimer > 0f);
            RectTransform fxRect = self.m_onPurchaseFXImage.rectTransform;
            float cubed = Mathf.Clamp01(self.m_achieveTimer * self.m_achieveTimer * self.m_achieveTimer);
            fxRect.localScale = Vector3.right * (1f - cubed) + Vector3.one;
        }
    }
}
