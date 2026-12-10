// Round 9 (storage area): Core.UI.Menus.Storage item widgets, restored from native code.
// UIV_ItemSizeTally, UIV_StorageListItem, UIV_StorageTransferItem, UIV_StorageTransferManager, UIV_StorageSize.
using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Assets;
using Core.Items;
using Core.Managers;
using Core.UI;
using Core.UI.Menus.Storage;
using Core.UI.Style;
using Core.Utils;
using DG.Tweening;
using UnityEngine;
using UnityEngine.AddressableAssets;
using IS = Core.Items.ItemStorage<Core.Actors.Types.ItemActorType>;

namespace GGT.Recovery.Menus
{
    public static class R9StorageItems
    {
        // ------------------------------------------------------------------ UIV_ItemSizeTally

        [Restores("Core.UI.Menus.Storage.UIV_ItemSizeTally", ".ctor")]
        public static void Tally_Ctor(UIV_ItemSizeTally self)
        {
        }

        [Restores("Core.UI.Menus.Storage.UIV_ItemSizeTally", "Set")]
        public static void Tally_Set(UIV_ItemSizeTally self, ItemSize a_size)
        {
            self.ItemSize = a_size;
            self.m_image.Load(self.ItemSize.m_uiSprite);
            self.m_label.text = 0.ToString();
            self.m_subCanvasGroup.alpha = 0.5f;
        }

        [Restores("Core.UI.Menus.Storage.UIV_ItemSizeTally", "SetTally")]
        public static void Tally_SetTally(UIV_ItemSizeTally self, int a_value)
        {
            self.m_label.text = a_value.ToString();
            self.m_subCanvasGroup.alpha = a_value == 0 ? 0.5f : 1f;
        }

        // ------------------------------------------------------------------ UIV_StorageListItem

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", ".ctor")]
        public static void Item_Ctor(UIV_StorageListItem self)
        {
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "get_IsEmptySlot")]
        public static bool Item_get_IsEmptySlot(UIV_StorageListItem self)
        {
            return self.m_itemActorType == null;
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "get_ReadyToRemove")]
        public static bool Item_get_ReadyToRemove(UIV_StorageListItem self)
        {
            if (self.IsEmptySlot) return false;
            if (self.IsLocked) return false;
            return self.m_quantity == 0;
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "CreateInternal")]
        public static void Item_CreateInternal(UIV_StorageListItem self)
        {
            self.__base_CreateInternal();
            self.OnHoveredInternal(false);
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "OnReturnToPoolInternal")]
        public static void Item_OnReturnToPoolInternal(UIV_StorageListItem self)
        {
            self.__base_OnReturnToPoolInternal();
            DOTween.Kill(self.RectTransform, false);
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "OnHoveredInternal")]
        public static void Item_OnHoveredInternal(UIV_StorageListItem self, bool a_isHovered)
        {
            self.ShowHoverInformation(a_isHovered);
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "OnSelectedInternal")]
        public static void Item_OnSelectedInternal(UIV_StorageListItem self, bool a_isSelected)
        {
            self.ShowHoverInformation(a_isSelected);
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "ShowHoverInformation")]
        public static void Item_ShowHoverInformation(UIV_StorageListItem self, bool a_show)
        {
            if (self.m_itemActorType != null)
            {
                GameObject container = self.m_hoverInfoContainer;
                bool empty = self.IsEmptySlot;
                container.SetActive(!empty & a_show);
            }
            else
            {
                self.m_hoverInfoContainer.SetActive(false);
            }
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "Set")]
        public static void Item_Set(UIV_StorageListItem self, UIV_StorageList a_list, ItemActorType a_actorType)
        {
            self.m_list = a_list;
            self.m_itemActorType = a_actorType;
            if (self.m_itemActorType != null)
            {
                self.m_emptyContainer.SetActive(false);
                self.m_defaultContainer.SetActive(true);
                IconModule icon = self.m_itemActorType.GetModule<IconModule>();
                self.m_image.Load(icon != null ? icon.m_iconSprite : (AssetReferenceSprite)null);
                ItemSizeModule size = self.m_itemActorType.GetModule<ItemSizeModule>();
                self.m_itemSizeImage.Load(ItemSizeModule.__f_m_itemSize(size).m_uiSprite);
            }
            else
            {
                self.m_emptyContainer.SetActive(true);
                self.m_defaultContainer.SetActive(false);
            }
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "SetQuantity")]
        public static void Item_SetQuantity(UIV_StorageListItem self, int a_quantity)
        {
            self.m_quantity = a_quantity;
            self.m_count.Activate(true);
            self.m_tally.Deactivate(true);
            self.m_count.Set(self.m_quantity);
            // inlined RefreshItem
            self.RefreshState();
            self.RefreshVisual();
            self.RefreshLock();
            if (self.IsEmptySlot) self.ShowHoverInformation(false);
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "SetCount")]
        public static void Item_SetCount(UIV_StorageListItem self, int a_count, int a_total)
        {
            self.m_quantity = 1;
            self.m_count.Deactivate(true);
            self.m_tally.Activate(true);
            self.m_tally.Set(a_count, a_total);
            // inlined RefreshItem
            self.RefreshState();
            self.RefreshVisual();
            self.RefreshLock();
            if (self.IsEmptySlot) self.ShowHoverInformation(false);
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "RefreshItem")]
        public static void Item_RefreshItem(UIV_StorageListItem self)
        {
            self.RefreshState();
            self.RefreshVisual();
            self.RefreshLock();
            if (self.IsEmptySlot) self.ShowHoverInformation(false);
        }

        // Native inlines UIStyleDef.GetColour(string): first colour property with that name, else white.
        static Color StyleColour(string a_name)
        {
            UIStyleProperty_Colour[] colours = SingletonManager<UIStyleManager>.Instance.m_style.Colours;
            for (int i = 0; i < colours.Length; i++)
            {
                UIStyleProperty_Colour c = colours[i];
                if (c.Name == a_name) return c.Value;
            }
            return new Color(1f, 1f, 1f, 1f);
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "RefreshVisual")]
        public static void Item_RefreshVisual(UIV_StorageListItem self)
        {
            self.m_imageCanvas.alpha = 1f;
            self.m_statusBGIcon.gameObject.SetActive(false);
            if (self.m_isValidItem)
            {
                self.m_borderImage.enabled = false;
                if (self.m_defaultButtonStyle.TryGetValue(out UIStyleProperty_Button.Style def))
                    self.Button.colors = def.Colours;
                return;
            }
            if (self.m_invalidButtonStyle.TryGetValue(out UIStyleProperty_Button.Style invalid))
                self.Button.colors = invalid.Colours;
            if (!self.IsLocked && self.m_invalidReason != UIV_StorageListItem.EInvalidReason.CanAdd)
            {
                self.m_imageCanvas.alpha = 0f;
                self.m_borderImage.enabled = false;
                return;
            }
            self.m_borderImage.enabled = false;
            Color negative = StyleColour("Negative");
            switch (self.m_addStatus)
            {
                case StorageModule.Component.EAddStatus.Success:
                    self.m_borderImage.color = new Color(0.37f, 1f, 0.45f, 1f);
                    break;
                case StorageModule.Component.EAddStatus.NoItem:
                case StorageModule.Component.EAddStatus.NoStorageModule:
                case StorageModule.Component.EAddStatus.NoConstructionModule:
                    self.m_borderImage.color = new Color(0f, 0f, 0f, 1f);
                    break;
                case StorageModule.Component.EAddStatus.Full:
                case StorageModule.Component.EAddStatus.NoSpace:
                    self.SetStatus(self.m_fullIcon, negative);
                    break;
                case StorageModule.Component.EAddStatus.NoPermissions:
                    self.SetStatus(self.m_permissionsIcon, negative);
                    break;
                case StorageModule.Component.EAddStatus.RestrictedItems:
                    self.SetStatus(self.m_restrictedIcon, negative);
                    break;
                case StorageModule.Component.EAddStatus.ConstructionLimitReached:
                {
                    Sprite success = self.m_successIcon;
                    self.SetStatus(success, StyleColour("Positive"));
                    break;
                }
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "SetStatus")]
        public static void Item_SetStatus(UIV_StorageListItem self, Sprite a_sprite, Color a_color)
        {
            self.m_imageCanvas.alpha = 0.5f;
            self.m_borderImage.color = a_color;
            self.m_statusBGIcon.color = a_color;
            self.m_statusIcon.sprite = a_sprite;
            self.m_statusBGIcon.gameObject.SetActive(true);
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "RefreshLock")]
        public static void Item_RefreshLock(UIV_StorageListItem self)
        {
            int storageId = self.m_list.m_storageId;
            ItemActorType type = self.m_itemActorType;
            bool locked = false;
            if (type != null
                && StorageModule.Component.Components.TryGet(storageId, out StorageModule.Component storageC)
                && storageC.LockedItems != null)
            {
                locked = storageC.LockedItems.Contains(type);
            }
            self.IsLocked = locked;
            self.m_lockedImage.gameObject.SetActive(self.IsLocked);
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "RefreshState")]
        public static void Item_RefreshState(UIV_StorageListItem self)
        {
            if (self.m_itemActorType == null)
            {
                self.m_isValidItem = true;
                return;
            }
            // inlined UIV_StorageList.get_ComparisonList (throws when no comparison list is set)
            UIV_StorageList other = self.m_list.m_comparisonList;
            UIV_StorageList comparison =
                (other.m_type == UIV_StorageList.EType.Ground || other.m_storageId > 0) ? other : null;
            if (self.m_quantity == 0)
            {
                self.m_isValidItem = false;
                self.m_invalidReason = UIV_StorageListItem.EInvalidReason.QuantityZero;
                return;
            }
            if (comparison == null)
            {
                self.m_invalidReason = UIV_StorageListItem.EInvalidReason.NoComparison;
                self.m_isValidItem = true;
                return;
            }
            bool valid;
            if (comparison.m_type == UIV_StorageList.EType.Ground)
                valid = true;
            else
                valid = StorageModule.Component.CanAdd(comparison.m_storageId, self.m_itemActorType, out self.m_addStatus);
            self.m_isValidItem = valid;
            if (!valid) self.m_invalidReason = UIV_StorageListItem.EInvalidReason.CanAdd;
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "Drop")]
        public static void Item_Drop(UIV_StorageListItem self)
        {
            // inlined UIV_StorageList.Drop(this)
            UIV_StorageList list = self.m_list;
            if (list == null) throw new NullReferenceException();
            if (self.m_quantity == 0) return;
            if (list.m_type == UIV_StorageList.EType.Ground) return;
            StorageModule.Component.DropItem(list.m_storageId, self.m_itemActorType, true);
            Callback<int, ItemActorType> submitted = list.OnItemSubmitted;
            if (submitted != null) submitted.Invoke(list.m_storageId, self.m_itemActorType);
        }

        // ------------------------------------------------------------------ UIV_StorageTransferItem

        [Restores("Core.UI.Menus.Storage.UIV_StorageTransferItem", ".ctor")]
        public static void Transfer_Ctor(UIV_StorageTransferItem self)
        {
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageTransferItem", "OnDeactivateAction")]
        public static void Transfer_OnDeactivateAction(UIV_StorageTransferItem self)
        {
            self.Group.alpha = 0f;
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageTransferItem", "OnActivateAction")]
        public static void Transfer_OnActivateAction(UIV_StorageTransferItem self)
        {
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageTransferItem", "Set")]
        public static bool Transfer_Set(UIV_StorageTransferItem self, ItemActorType a_item, UIV_StorageList a_from, UIV_StorageList a_to)
        {
            self.Group.alpha = 0f;
            self.m_item = a_item;
            self.m_sourceList = a_from;
            self.m_destinationList = a_to;
            self.m_transferState = UIV_StorageTransferItem.ETransferState.None;
            self.m_image.Load(IconModule.GetIcon(a_item));
            self.m_source = a_from.GetListItem(a_item);
            if (self.m_source == null) return false;
            self.SetPosition(self.m_source, out self.m_sourcePosition);
            self.m_destination = a_to.GetListItem(a_item);
            if (self.m_destination != null)
            {
                self.SetPosition(self.m_destination, out self.m_destinationPosition);
                self.m_transferState = UIV_StorageTransferItem.ETransferState.Running;
                self.Begin();
            }
            else
            {
                self.m_waitTime = 1f;
                self.m_transferState = UIV_StorageTransferItem.ETransferState.Waiting;
            }
            return true;
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageTransferItem", "SetPosition")]
        public static void Transfer_SetPosition(UIV_StorageTransferItem self, UIV_StorageListItem a_item, out Vector3 a_position)
        {
            Rect rect = UIHelper.GetWorldRect(a_item.RectTransform);
            a_position = new Vector3(rect.width * 0.5f + rect.x, rect.height * 0.5f + rect.y, 0f);
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageTransferItem", "Begin")]
        public static void Transfer_Begin(UIV_StorageTransferItem self)
        {
            self.Group.alpha = 1f;
            Sequence sequence = DOTween.Sequence(self.RectTransform);
            self.RectTransform.position = self.m_sourcePosition;
            Sequence jump = self.RectTransform.DOJump(self.m_destinationPosition, 50f, 1, 0.3f, false);
            jump.SetEase(Ease.OutQuad);
            sequence.Append(jump);
            sequence.OnComplete(self.Complete);
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageTransferItem", "Complete")]
        public static void Transfer_Complete(UIV_StorageTransferItem self)
        {
            self.m_transferState = UIV_StorageTransferItem.ETransferState.Complete;
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageTransferItem", "ManagerUpdate")]
        public static bool Transfer_ManagerUpdate(UIV_StorageTransferItem self, float a_deltaTime)
        {
            switch (self.m_transferState)
            {
                case UIV_StorageTransferItem.ETransferState.None:
                case UIV_StorageTransferItem.ETransferState.Complete:
                    return true;
                case UIV_StorageTransferItem.ETransferState.Running:
                    return false;
                case UIV_StorageTransferItem.ETransferState.Waiting:
                    self.m_waitTime -= a_deltaTime;
                    self.m_destination = self.m_destinationList.GetListItem(self.m_item);
                    if (self.m_destination != null)
                    {
                        self.SetPosition(self.m_destination, out self.m_destinationPosition);
                        self.m_transferState = UIV_StorageTransferItem.ETransferState.Running;
                        self.Begin();
                        return false;
                    }
                    return self.m_waitTime <= 0f;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // ------------------------------------------------------------------ UIV_StorageTransferManager

        [Restores("Core.UI.Menus.Storage.UIV_StorageTransferManager", ".ctor")]
        public static void Manager_Ctor(UIV_StorageTransferManager self)
        {
            self.m_pool = new List<UIV_StorageTransferItem>();
            self.m_activeList = new List<UIV_StorageTransferItem>();
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageTransferManager", "Transfer")]
        public static void Manager_Transfer(UIV_StorageTransferManager self, ItemActorType a_type, UIV_StorageList a_from, UIV_StorageList a_to)
        {
            UIMenuController parent = self.m_parent;
            UIV_StorageTransferItem prefab = self.m_itemPrefab;
            List<UIV_StorageTransferItem> pool = self.m_pool;
            UIV_StorageTransferItem item = parent.CreatePooledChild(prefab, pool, self.RectTransform);
            if (!item.Set(a_type, a_from, a_to))
            {
                self.m_parent.ReturnPooledChild(item, self.m_pool);
                return;
            }
            self.m_activeList.Add(item);
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageTransferManager", "DoUpdateInternal")]
        public static void Manager_DoUpdateInternal(UIV_StorageTransferManager self, float a_deltaTime)
        {
            for (int i = self.m_activeList.Count - 1; i >= 0; i--)
            {
                UIV_StorageTransferItem item = self.m_activeList[i];
                if (item.ManagerUpdate(a_deltaTime))
                {
                    self.m_parent.ReturnPooledChild(item, self.m_pool);
                    self.m_activeList.RemoveAt(i);
                }
            }
        }

        // ------------------------------------------------------------------ UIV_StorageSize

        [Restores("Core.UI.Menus.Storage.UIV_StorageSize", ".ctor")]
        public static void Size_Ctor(UIV_StorageSize self)
        {
            self.m_tallyObjects = new Dictionary<ItemSize, UIV_ItemSizeTally>();
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageSize", "CreateInternal")]
        public static void Size_CreateInternal(UIV_StorageSize self)
        {
            self.__base_CreateInternal();
            foreach (ItemSize size in SingletonManager<AssetManager>.Instance.GetAssetsOfType<ItemSize>())
            {
                UIV_ItemSizeTally tally = self.m_parent.CreatePooledChild(self.m_tallyPrefab, self.m_tallyContainer);
                tally.Set(size); // inlined natively
                self.m_tallyObjects.Add(size, tally);
            }
        }

        [Restores("Core.UI.Menus.Storage.UIV_StorageSize", "Refresh")]
        public static void Size_Refresh(UIV_StorageSize self, int a_storageId)
        {
            if (StorageModule.Component.Components.TryGet(a_storageId, out StorageModule.Component storageC))
            {
                foreach (KeyValuePair<ItemSize, UIV_ItemSizeTally> pair in self.m_tallyObjects)
                {
                    ItemSize key = pair.Key;
                    ActorItemStorage stored = storageC.StoredItems;
                    int value;
                    if (stored.Area == 0)
                    {
                        value = -1;
                    }
                    else if (IS.__f_m_maxQuantity(stored) > 0 && IS.__f_m_items(stored).Count >= IS.__f_m_maxQuantity(stored))
                    {
                        value = 0;
                    }
                    else
                    {
                        Vector3Int itemSize = key.m_itemSize;
                        Vector3Int storageSize = IS.__f_m_size(stored);
                        int x = storageSize.x == 0 ? 1 : itemSize.x;
                        int y = storageSize.y == 0 ? 1 : itemSize.y;
                        int z = storageSize.z == 0 ? 1 : itemSize.z;
                        // (native re-tests the max-quantity condition here; it cannot hold again)
                        value = IS.__f_m_availableStorage(stored) / (z * y * x);
                    }
                    pair.Value.SetTally(value);
                }
            }
            else
            {
                foreach (KeyValuePair<ItemSize, UIV_ItemSizeTally> pair in self.m_tallyObjects)
                    pair.Value.SetTally(0); // inlined natively
            }
        }
    }
}
