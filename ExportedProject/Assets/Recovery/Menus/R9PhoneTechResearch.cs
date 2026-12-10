using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Common;
using Core.GameData.Data;
using Core.Localization;
using Core.Localization.Components;
using Core.ResearchTree;
using Core.TechTree.Package;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Menus.Phone.AppMenus.Research;
using Core.UI.Menus.Phone.AppMenus.ResearchTree;
using Core.UI.Visuals;
using Core.UI.Visuals.Buttons;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;

namespace GGT.Recovery.Menus
{
    // Native: UIV_ResearchStream.txt, UIV_ResearchStreamItem.txt, UIV_ResearchHoverInfo.txt, UIV_ResearchHoverItem.txt,
    // UIV_ResearchRequirementItem.txt (objdis checked for BuildTree). Auto-property accessors (Tree, Stream, Menu, Width)
    // already work in the baseline. The <>c lambda of BuildHorizontalNavigation is written inline.
    public static class R9PhoneTechResearchTree
    {
        const string Stream = "Core.UI.Menus.Phone.AppMenus.ResearchTree.UIV_ResearchStream";
        const string StreamItem = "Core.UI.Menus.Phone.AppMenus.ResearchTree.UIV_ResearchStreamItem";
        const string Hover = "Core.UI.Menus.Phone.AppMenus.ResearchTree.UIV_ResearchHoverInfo";
        const string HoverItem = "Core.UI.Menus.Phone.AppMenus.ResearchTree.UIV_ResearchHoverItem";
        const string ReqItem = "Core.UI.Menus.Phone.AppMenus.ResearchTree.UIV_ResearchRequirementItem";

        // approx: inlined ResearchTreeSO.Instance.GetCurrentCost (with TreeEntry.GetCost). Neither call site has a call
        // instruction: UIV_ResearchStreamItem.RefreshInternal (ISIL 058-070) and UIS_ResearchEntryItem.RefreshState (062-074)
        // both contain exactly these statements: GetValueOrDefault(m_purchasedEntries [tree+24], entry.ID [+48]), then
        // Cost [+56], IncreasedCostPerPurchase [+64], MaxCost [+68].
        internal static int CurrentCost(ResearchTreeSO.Instance a_tree, ResearchTreeSO.TreeEntry a_entry)
        {
            int purchased = ResearchTreeSO.Instance.__f_m_purchasedEntries(a_tree).GetValueOrDefault(a_entry.ID);
            int cost = ResearchTreeSO.TreeEntry.__f_Cost(a_entry);
            if (a_entry.IncreasedCostPerPurchase > 0)
            {
                cost += purchased * a_entry.IncreasedCostPerPurchase;
                if (a_entry.MaxCost > 0 && cost >= a_entry.MaxCost) cost = a_entry.MaxCost;
            }
            return cost;
        }

        // ================================================================ UIV_ResearchStream

        [Restores(Stream, ".ctor")]
        public static void Stream_Ctor(UIV_ResearchStream self)
        {
            self.m_distanceBetweenElements = 10f;
            self.m_entryVisuals = new List<UIV_ResearchStreamItem>();
        }

        [Restores(Stream, "Set")]
        public static void Stream_Set(UIV_ResearchStream self, UIMenu_PhoneApp_ResearchTree a_menu, ResearchTreeSO.Instance a_tree,
            ResearchTreeSO.ResearchStream a_stream)
        {
            self.Menu = a_menu;
            self.Stream = a_stream;
            self.Tree = a_tree;
            LocalizedString title = new LocalizedString("Common/Value");
            title.SetParameter("VALUE", a_stream.Name);
            self.m_label.Set(title);
            self.BuildTree();
        }

        [Restores(Stream, "BuildTree")]
        public static void Stream_BuildTree(UIV_ResearchStream self)
        {
            self.m_parent.ReturnAllChildren(self.m_itemPrefab, ref self.m_entryVisuals);
            Rect itemRect = self.m_itemPrefab.RectTransform.rect;
            float step = itemRect.width + self.m_distanceBetweenElements;
            for (int i = 0; i < self.Stream.Entries.Count; i++)
            {
                ResearchTreeSO.TreeEntry entry = self.Stream.Entries[i];
                UIV_ResearchStreamItem item = self.m_parent.CreatePooledChild(self.m_itemPrefab, self.m_itemContainer);
                item.Set(self.Menu, self.Tree, self.Stream, entry); // inlined natively
                self.m_entryVisuals.Add(item);
                item.RectTransform.anchoredPosition = new Vector2((float)i * step, 0f);
                item.OnSubmitted.AddListener(self.EVENT_OnEntrySubmitted);
            }

            float connectionWidth = (float)self.Stream.Entries.Count * step;
            RectTransform connection = self.m_connection.rectTransform;
            connectionWidth -= self.m_distanceBetweenElements;
            connectionWidth -= 5f;
            // native: sizeDelta = (width - (anchorMax.x - anchorMin.x) * GetParentSize().x, sizeDelta.y)
            connection.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, connectionWidth); // approx: inlined RectTransform.SetSizeWithCurrentAnchors

            RectTransform selfRect = self.RectTransform;
            Rect connectionRect = self.m_connection.rectTransform.rect;
            Rect labelRect = self.m_label.RectTransform.rect;
            float totalWidth = self.m_distanceBetweenElements * 0.5f + (labelRect.width + connectionRect.width);
            selfRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, totalWidth); // approx: inlined RectTransform.SetSizeWithCurrentAnchors

            self.Width = self.RectTransform.rect.width;
        }

        [Restores(Stream, "EVENT_OnEntrySubmitted")]
        public static void Stream_EVENT_OnEntrySubmitted(UIV_ResearchStream self, UIV_ButtonWrapper a_obj)
        {
            if (a_obj is UIV_ResearchStreamItem item)
            {
                self.Tree.TryPurchaseEntry(item.m_entry.ID);
            }
        }

        [Restores(Stream, "Refresh")]
        public static void Stream_Refresh(UIV_ResearchStream self)
        {
            foreach (UIV_ResearchStreamItem item in self.m_entryVisuals)
            {
                item.RefreshInternal(); // UIV_ResearchStreamItem.Refresh inlined natively
            }
        }

        [Restores(Stream, "BuildHorizontalNavigation")]
        public static void Stream_BuildHorizontalNavigation(UIV_ResearchStream self)
        {
            UINavigationHelper.HorizontalNavigation(self.m_entryVisuals, a_input => (Selectable)a_input.Button);
        }

        [Restores(Stream, "TryGetVisualAtIndex")]
        public static bool Stream_TryGetVisualAtIndex(UIV_ResearchStream self, int a_index, out UIV_ResearchStreamItem a_item)
        {
            a_item = null;
            if (a_index < 0 || a_index >= self.m_entryVisuals.Count) return false;
            a_item = self.m_entryVisuals[a_index];
            return true;
        }

        // ================================================================ UIV_ResearchStreamItem

        [Restores(StreamItem, ".ctor")]
        public static void StreamItem_Ctor(UIV_ResearchStreamItem self) { }

        [Restores(StreamItem, "Set")]
        public static void StreamItem_Set(UIV_ResearchStreamItem self, UIMenu_PhoneApp_ResearchTree a_menu, ResearchTreeSO.Instance a_tree,
            ResearchTreeSO.ResearchStream a_stream, ResearchTreeSO.TreeEntry a_entry)
        {
            self.Menu = a_menu;
            self.m_tree = a_tree;
            self.m_stream = a_stream;
            self.m_entry = a_entry;
            self.SetIcon();
            self.RefreshInternal();
        }

        [Restores(StreamItem, "SetIcon")]
        public static void StreamItem_SetIcon(UIV_ResearchStreamItem self)
        {
            if (self.m_entry.UseCustomIcon)
            {
                self.m_primaryIcon.SetSprite(self.m_entry.CustomIcon);
                return;
            }
            foreach (PackageContents contents in self.m_entry.Contents)
            {
                if (contents == null) continue;
                AssetReferenceSprite sprite = contents.Sprite;
                if (sprite == null) continue;
                self.m_primaryIcon.SetSprite(sprite);
                break;
            }
        }

        [Restores(StreamItem, "Refresh")]
        public static void StreamItem_Refresh(UIV_ResearchStreamItem self)
        {
            self.RefreshInternal();
        }

        [Restores(StreamItem, "RefreshInternal")]
        public static void StreamItem_RefreshInternal(UIV_ResearchStreamItem self)
        {
            self.m_alertIndicator.gameObject.SetActive(self.m_entry.HasMissingRequirements());
            int cost = CurrentCost(self.m_tree, self.m_entry); // approx: inlined ResearchTreeSO.Instance.GetCurrentCost
            self.m_tree.GetEntryState(self.m_entry.ID, out ResearchTreeSO.TreeEntry _, out bool isUnlocked, out bool canPurchase,
                out int numPurchased, out int max);
            self.m_alphaCanvas.alpha = isUnlocked ? 1f : 0.5f;
            self.m_costContainer.SetActive(canPurchase);
            self.m_egoCostDisplay.SetCost(cost); // inlined natively
            self.m_purchasedLabel.text = max != -1
                ? string.Format("{0} / {1}", numPurchased, max)
                : string.Format("{0}", numPurchased);
        }

        [Restores(StreamItem, "INPUT_OnHoverInternal")]
        public static void StreamItem_INPUT_OnHoverInternal(UIV_ResearchStreamItem self, bool a_isHovered)
        {
            if (!a_isHovered)
            {
                self.Menu.m_hoverInfo.TryHide(self); // inlined natively
                return;
            }
            self.Menu.m_hoverInfo.Set(self, self.m_tree, self.m_stream, self.m_entry);
            self.Menu.m_hoverInfo.Activate(true);
        }

        // ================================================================ UIV_ResearchHoverInfo

        [Restores(Hover, ".ctor")]
        public static void Hover_Ctor(UIV_ResearchHoverInfo self)
        {
            self.m_bottomOffset = 32f;
            self.m_gridItems = new List<UIV_ResearchHoverItem>();
            self.m_requirementItems = new List<UIV_ResearchRequirementItem>();
        }

        [Restores(Hover, ".cctor")]
        public static void Hover_Cctor()
        {
            UIV_ResearchHoverInfo.s_myWorldCorners = new Vector3[4];
            UIV_ResearchHoverInfo.s_targetCorners = new Vector3[4];
            UIV_ResearchHoverInfo.s_boundsCorners = new Vector3[4];
        }

        [Restores(Hover, "Clear")]
        public static void Hover_Clear(UIV_ResearchHoverInfo self)
        {
            self.m_parent.ReturnAllChildren(self.m_gridItemPrefab, ref self.m_gridItems);
            self.m_parent.ReturnAllChildren(self.m_requirementPrefab, ref self.m_requirementItems);
        }

        [Restores(Hover, "TryHide")]
        public static void Hover_TryHide(UIV_ResearchHoverInfo self, UIV_ResearchStreamItem a_visual)
        {
            if (self.m_visual == a_visual) self.Deactivate(true);
        }

        [Restores(Hover, "Set")]
        public static void Hover_Set(UIV_ResearchHoverInfo self, UIV_ResearchStreamItem a_visual, ResearchTreeSO.Instance a_tree,
            ResearchTreeSO.ResearchStream a_stream, ResearchTreeSO.TreeEntry a_entry)
        {
            self.Clear(); // inlined natively
            LocalizedString title = new LocalizedString("Common/Value");
            title.SetParameter("VALUE", a_entry.Name);
            self.m_title.Set(title);

            foreach (PackageContents contents in a_entry.Contents)
            {
                AssetReferenceSprite sprite = contents.Sprite; // inlined natively
                if (sprite == null) continue;
                UIV_ResearchHoverItem item = self.m_parent.CreatePooledChild(self.m_gridItemPrefab, self.m_gridContainer);
                item.m_icon.SetSprite(sprite);
                item.m_count.Set(contents.GetQuantity);
                self.m_gridItems.Add(item);
            }

            using (ThreadSafeHashSetPool<ActorType>.Get(out HashSet<ActorType> construction))
            using (ThreadSafeHashSetPool<ActorType>.Get(out HashSet<ActorType> usage))
            {
                if (a_entry.TryGetMissingRequirements(ref construction, ref usage))
                {
                    GameObject[] requirementObjects = self.m_requirementObjects;
                    for (int i = 0; i < requirementObjects.Length; i++)
                    {
                        requirementObjects[i].SetActive(true);
                    }
                    self.m_constructionRequirementHeading.SetActive(construction.Count > 0);
                    foreach (ActorType actorType in construction)
                    {
                        self.AddRequirement(actorType, self.m_constructionRequirementHeading.transform);
                    }
                    self.m_usageRequirementHeading.SetActive(usage.Count > 0);
                    foreach (ActorType actorType in usage)
                    {
                        self.AddRequirement(actorType, self.m_usageRequirementHeading.transform);
                    }
                }
                else
                {
                    GameObject[] requirementObjects = self.m_requirementObjects;
                    for (int i = 0; i < requirementObjects.Length; i++)
                    {
                        requirementObjects[i].SetActive(false);
                    }
                }
                self.m_visual = a_visual;
                self.Attach();
            }
        }

        [Restores(Hover, "AddRequirement")]
        public static void Hover_AddRequirement(UIV_ResearchHoverInfo self, ActorType a_actorType, Transform a_addAfterTransform)
        {
            UIV_ResearchRequirementItem item = self.m_parent.CreatePooledChild(self.m_requirementPrefab, self.m_requirementContainer);
            UIV_CommonIcon icon = item.GetComponentInChildren<UIV_CommonIcon>();
            icon.SetSprite(IconModule.GetIcon(a_actorType));
            LocalizedTextComponent label = item.GetComponentInChildren<LocalizedTextComponent>();
            label.Set(a_actorType.m_displayName);
            self.m_requirementItems.Add(item);
            int siblingIndex = a_addAfterTransform.GetSiblingIndex();
            item.transform.SetSiblingIndex(siblingIndex + 1);
        }

        [Restores(Hover, "DoUpdateInternal")]
        public static void Hover_DoUpdateInternal(UIV_ResearchHoverInfo self, float a_deltaTime)
        {
            self.Attach();
        }

        [Restores(Hover, "Attach")]
        public static void Hover_Attach(UIV_ResearchHoverInfo self)
        {
            Transform transform = self.transform;
            transform.position = self.GetTargetPosition(self.m_visual.RectTransform);
        }

        [Restores(Hover, "GetTargetPosition")]
        public static Vector3 Hover_GetTargetPosition(UIV_ResearchHoverInfo self, RectTransform a_target)
        {
            Rect worldRect = self.m_requirementContainer.GetWorldRect();
            a_target.GetWorldCorners(UIV_ResearchHoverInfo.s_targetCorners);
            self.m_visibilityBounds.GetWorldCorners(UIV_ResearchHoverInfo.s_boundsCorners);
            Vector3 corner = UIV_ResearchHoverInfo.s_targetCorners[0];
            Vector3 result = new Vector3(corner.x, corner.y - self.m_bottomOffset, 0f);
            if (corner.x + worldRect.width > UIV_ResearchHoverInfo.s_boundsCorners[2].x)
            {
                result.x = UIV_ResearchHoverInfo.s_boundsCorners[2].x - worldRect.width;
            }
            if (UIV_ResearchHoverInfo.s_boundsCorners[0].y > result.y - worldRect.height)
            {
                result.y = worldRect.height + UIV_ResearchHoverInfo.s_targetCorners[1].y;
            }
            return result;
        }

        // ================================================================ UIV_ResearchHoverItem / UIV_ResearchRequirementItem

        [Restores(HoverItem, ".ctor")]
        public static void HoverItem_Ctor(UIV_ResearchHoverItem self) { }

        [Restores(ReqItem, ".ctor")]
        public static void ReqItem_Ctor(UIV_ResearchRequirementItem self) { }
    }

    // Native: UIS_ResearchEntryItem.txt, UIS_ResearchStreamItem.txt. UIS_ResearchEntryItem fields: m_iconPrefab +216,
    // m_iconContainer +224, m_title +232, m_purchasedLabel +240, m_alertIndicator +248, m_egoValue +256, m_egoImage +264,
    // m_canPurchaseColour +272, m_noEgoColour +280, m_tree +296, m_stream +304, m_entry +312, m_icons +320.
    public static class R9PhoneTechResearchList
    {
        const string EntryItem = "Core.UI.Menus.Phone.AppMenus.Research.UIS_ResearchEntryItem";
        const string StreamItem = "Core.UI.Menus.Phone.AppMenus.Research.UIS_ResearchStreamItem";

        // ================================================================ UIS_ResearchEntryItem

        [Restores(EntryItem, ".ctor")]
        public static void EntryItem_Ctor(UIS_ResearchEntryItem self)
        {
            self.m_icons = new List<UIV_CommonIcon>();
        }

        [Restores(EntryItem, "Set")]
        public static void EntryItem_Set(UIS_ResearchEntryItem self, ResearchTreeSO.Instance a_tree, ResearchTreeSO.ResearchStream a_stream,
            ResearchTreeSO.TreeEntry a_entry)
        {
            self.m_tree = a_tree;
            self.m_stream = a_stream;
            self.m_entry = a_entry;
            LocalizedString title = new LocalizedString("Common/Value");
            title.SetParameter("VALUE", a_entry.Name);
            self.m_title.Set(title);
            self.SetIcons();
            self.RefreshState();
        }

        [Restores(EntryItem, "OnDeactivateInternal")]
        public static void EntryItem_OnDeactivateInternal(UIS_ResearchEntryItem self, bool a_saveDesiredState)
        {
            if (a_saveDesiredState && self.m_desiredActiveState != Core.UI.UIBehaviour.EState.None)
                self.m_desiredActiveState = Core.UI.UIBehaviour.EState.False;
            self.m_parent.ReturnAllChildren(self.m_iconPrefab, ref self.m_icons);
        }

        [Restores(EntryItem, "SetIcons")]
        public static void EntryItem_SetIcons(UIS_ResearchEntryItem self)
        {
            foreach (PackageContents contents in self.m_entry.Contents)
            {
                UIV_CommonIcon icon = self.m_parent.CreatePooledChild(self.m_iconPrefab, self.m_iconContainer);
                icon.SetSprite(contents.GetSpriteInternal());
                self.m_icons.Add(icon);
            }
        }

        [Restores(EntryItem, "Refresh")]
        public static void EntryItem_Refresh(UIS_ResearchEntryItem self)
        {
            self.RefreshState();
        }

        [Restores(EntryItem, "RefreshState")]
        public static void EntryItem_RefreshState(UIS_ResearchEntryItem self)
        {
            self.m_alertIndicator.gameObject.SetActive(self.m_entry.HasMissingRequirements());
            int cost = R9PhoneTechResearchTree.CurrentCost(self.m_tree, self.m_entry); // approx: inlined ResearchTreeSO.Instance.GetCurrentCost
            self.m_egoValue.text = LocalizationUtils.FormatNumber(cost);
            self.m_tree.GetEntryState(self.m_entry.ID, out ResearchTreeSO.TreeEntry _, out bool isUnlocked, out bool canPurchase,
                out int numPurchased, out int max);
            self.Group.alpha = isUnlocked ? 1f : 0.5f;
            if (isUnlocked && canPurchase)
            {
                Core.UI.Style.UIStyleProperty<Color>.Ref colourRef =
                    GameData_EGO.CanAfford(cost) ? self.m_canPurchaseColour : self.m_noEgoColour;
                Color colour = Color.white; // Ref.GetOrElse(Color.white) inlined natively
                if (colourRef.TryGetValue(out Color styled)) colour = styled;
                self.m_egoImage.color = colour;
                self.m_egoImage.gameObject.SetActive(true);
            }
            else
            {
                self.m_egoImage.gameObject.SetActive(false);
            }
            self.m_purchasedLabel.text = max != -1
                ? string.Format("{0} of {1}", numPurchased, max)
                : string.Format("{0} Purchased", numPurchased);
        }

        // ================================================================ UIS_ResearchStreamItem

        [Restores(StreamItem, ".ctor")]
        public static void StreamItem_Ctor(UIS_ResearchStreamItem self) { }

        [Restores(StreamItem, "Set")]
        public static void StreamItem_Set(UIS_ResearchStreamItem self, ResearchTreeSO.ResearchStream a_stream)
        {
            self.Stream = a_stream;
            LocalizedString title = new LocalizedString("Common/Value");
            title.SetParameter("VALUE", a_stream.Name);
            self.m_label.Set(title);
        }
    }
}
