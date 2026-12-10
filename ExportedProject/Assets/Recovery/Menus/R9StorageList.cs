// Round 9 (storage area): Core.UI.Menus.Storage.UIV_StorageList, restored from native code.
using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Commands;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Localization.Components;
using Core.Managers;
using Core.Recipes;
using Core.UI;
using Core.UI.Alignment;
using Core.UI.Menus.Storage;
using Core.Utils;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using IS = Core.Items.ItemStorage<Core.Actors.Types.ItemActorType>;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.Menus
{
    public static class R9StorageList
    {
        const string T = "Core.UI.Menus.Storage.UIV_StorageList";

        // LocalizedTextComponent.Set(text, ELocalPlayerId.None) is inlined natively at every call site here.
        static void SetTitle(LocalizedTextComponent a_title, LocalizedString a_text)
        {
            a_title.m_ownerIdentifier = (ELocalPlayerId)(-1);
            a_title.m_text.Set(a_text);
            a_title.RefreshText();
        }

        // Inlined LevelPosition.WorldPosition getter.
        static Vector3 WorldPosition(ref PositionModule.Component a_posC)
        {
            ref LevelPosition lp = ref PositionModule.Component.__f_m_levelPosition(ref a_posC);
            return LevelPosition.__f_m_localOffsetRotation(ref lp) == 0 ? lp.RawWorldPosition : lp.RotatedWorldPosition;
        }

        [Restores(T, ".ctor")]
        public static void Ctor(UIV_StorageList self)
        {
            self.m_numPerColumn = 4;
            self.m_itemSpacing = 10;
            self.m_heightToWidthRatio = 0.7f;
            self.m_items = new List<UIV_StorageListItem>();
            self.m_groundItems = new List<Actor>();
            self.m_groundItemTally = new Dictionary<ItemActorType, List<Actor>>();
            self.m_referencedIds = new List<int>();
            self.OnItemSubmitted = new Callback<int, ItemActorType>();
            self.OnItemSelected = new Callback<int, bool, UIV_StorageList, UIV_StorageListItem>();
            self.OnListUpdated = new Callback();
        }

        [Restores(T, "get_HasItems")]
        public static bool get_HasItems(UIV_StorageList self)
        {
            return self.m_items.Count > 0;
        }

        [Restores(T, "get_ComparisonList")]
        public static UIV_StorageList get_ComparisonList(UIV_StorageList self)
        {
            UIV_StorageList other = self.m_comparisonList;
            if (other.m_type == UIV_StorageList.EType.Ground || other.m_storageId > 0) return other;
            return null;
        }

        [Restores(T, "get_TotalItemCount")]
        public static int get_TotalItemCount(UIV_StorageList self)
        {
            // native also evaluates (m_emptyItem != null) for the constant-false ALWAYS_DISPLAY_EMPTY term
            return self.m_items.Count;
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIV_StorageList self)
        {
            SingletonManager<ActorManager>.Instance.OnParentChanged.AddListener(self.HandleOnGroundRefresh);
            SingletonManager<ActorManager>.Instance.OnActorCreated.AddListener(self.HandleOnRefresh);
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIV_StorageList self)
        {
            SingletonManager<ActorManager>.Instance.OnParentChanged.RemoveListener(self.HandleOnGroundRefresh);
            SingletonManager<ActorManager>.Instance.OnActorCreated.RemoveListener(self.HandleOnRefresh);
        }

        [Restores(T, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIV_StorageList self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState); // inlined natively
            self.Clear();
        }

        [Restores(T, "ClearSelection")]
        public static void ClearSelection(UIV_StorageList self)
        {
            self.m_lastHoveredItem = null;
            self.m_lastHoveredIndex = -1;
        }

        [Restores(T, "GetItemAtIndex")]
        public static UIV_StorageListItem GetItemAtIndex(UIV_StorageList self, int a_index)
        {
            if (a_index == self.m_items.Count) return self.m_emptyItem;
            return self.m_items[a_index];
        }

        [Restores(T, "JumpSelection")]
        public static void JumpSelection(UIV_StorageList self)
        {
            if (!self.m_eventRegistration) return;
            if (self.m_lastHoveredItem != null)
            {
                self.m_lastHoveredItem.Select(true);
            }
            else
            {
                int index;
                if (self.m_items.Count <= 0)
                {
                    self.m_lastHoveredIndex = -1;
                    self.m_emptyItem.Select(true);
                    self.m_lastHoveredItem = self.m_emptyItem;
                    index = 0;
                }
                else
                {
                    index = 0;
                    if (self.m_lastHoveredIndex != -1)
                    {
                        int last = self.m_lastHoveredIndex;
                        int max = self.TotalItemCount - 1;
                        index = last < 0 ? 0 : (last <= max ? last : max);
                    }
                    self.m_lastHoveredItem = index == self.m_items.Count ? self.m_emptyItem : self.m_items[index];
                    self.m_lastHoveredItem.Select(true);
                }
                self.m_lastHoveredIndex = index;
            }
            Callback<int, bool, UIV_StorageList, UIV_StorageListItem> selected = self.OnItemSelected;
            if (selected != null) selected.Invoke(self.m_lastHoveredIndex, true, self, self.m_lastHoveredItem);
        }

        [Restores(T, "SetStorage")]
        public static void SetStorage(UIV_StorageList self, int a_playerId, int a_actorId, string a_storageName, bool a_sendEvent)
        {
            self.Clear();
            self.m_playerId = a_playerId;
            self.m_actorId = a_actorId;
            self.m_storageName = a_storageName;
            if (a_actorId > 0)
                self.SetActorStorage();
            else
                SetGroundStorage(self); // inlined natively
            self.Build(a_sendEvent);
        }

        [Restores(T, "Contains")]
        public static bool Contains(UIV_StorageList self, int a_id)
        {
            return self.m_referencedIds.Contains(a_id);
        }

        [Restores(T, "Align")]
        public static void Align(UIV_StorageList self)
        {
            self.RefreshLayout(false);
        }

        [Restores(T, "GetItemDimensions")]
        public static void GetItemDimensions(UIV_StorageList self, out float a_width, out float a_height)
        {
            Rect rect = self.m_itemContainer.rect;
            float size = (rect.height - (float)(self.m_itemSpacing * self.m_numPerColumn)) / (float)self.m_numPerColumn;
            a_height = size;
            a_width = size * self.m_heightToWidthRatio;
        }

        [Restores(T, "RefreshLayout")]
        public static void RefreshLayout(UIV_StorageList self, bool a_lerp)
        {
            // native: virtual slot 57 of UIC_Alignable with (m_orientation, NotSet)
            self.m_itemAlignable.OnAlignmentChangedInternal(self.m_orientation, IAlignable.EVertical.NotSet);
            int startX = self.m_orientation == IAlignable.EHorizontal.Right ? -self.m_itemSpacing : self.m_itemSpacing;
            self.GetItemDimensions(out float itemWidth, out float itemHeight);
            for (int i = 0; i < self.m_items.Count; i++)
                self.SetItemPosition(self.m_items[i], false, i, itemWidth, itemHeight, startX);
            if (self.m_emptyItem != null
                && (self.m_emptyItem.m_active == UIBehaviour.ETransitioningState.FalseToTrue
                    || self.m_emptyItem.m_active == UIBehaviour.ETransitioningState.True))
            {
                self.SetItemPosition(self.m_emptyItem, false, self.m_items.Count, itemWidth, itemHeight, startX);
            }

            int columns = Mathf.CeilToInt((float)self.TotalItemCount / (float)self.m_numPerColumn);
            if (columns <= 1) columns = 1;
            float contentWidth = (float)columns * itemWidth + (float)(self.m_itemSpacing + self.m_itemSpacing);
            if (columns > 1) contentWidth += (float)((columns - 1) * self.m_itemSpacing);

            RectTransform scroll = self.m_scrollViewContainer;
            Vector2 offsetMax = scroll.offsetMax;
            Vector2 anchored = scroll.anchoredPosition;
            Vector2 sizeDelta = scroll.sizeDelta;
            Vector2 pivot = scroll.pivot;
            // inlined offsetMin.x
            float listWidth = Mathf.Abs(anchored.x - pivot.x * sizeDelta.x) + Mathf.Abs(offsetMax.x);
            Rect ownRect = self.RectTransform.rect;
            listWidth += contentWidth;
            if (!(ownRect.width > listWidth)) listWidth = ownRect.width;

            // both are inlined SetSizeWithCurrentAnchors(Horizontal, ...)
            self.m_itemContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, contentWidth);
            self.m_contentContainer.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, listWidth);
        }

        [Restores(T, "SetItemPosition")]
        public static void SetItemPosition(UIV_StorageList self, UIV_StorageListItem a_item, bool a_lerp, int i, float a_itemWidth, float a_itemHeight, int startX)
        {
            int column = Mathf.FloorToInt((float)i / (float)self.m_numPerColumn);
            int row = i - column * self.m_numPerColumn;
            RectTransform rect = a_item.RectTransform;
            IAlignable.AlignHorizontal(rect, self.m_orientation);
            IAlignable.AlignVertical(rect, IAlignable.EVertical.Top);
            self.SetItemSize(a_item, a_itemWidth, a_itemHeight);
            float x = (float)column * a_itemWidth + (float)(column * self.m_itemSpacing);
            if (self.m_orientation == IAlignable.EHorizontal.Right) x = 0f - x;
            float y = (float)(-self.m_itemSpacing) - (float)row * a_itemHeight - (float)(row * self.m_itemSpacing);
            Vector2 position = new Vector2((float)startX + x, y);
            RectTransform target = a_item.RectTransform;
            if (!a_lerp)
                target.anchoredPosition = position;
            else
                target.DOAnchorPos(position, 0.3f, false);
        }

        [Restores(T, "SetItemSize")]
        public static void SetItemSize(UIV_StorageList self, UIV_StorageListItem a_item, float a_width, float a_height)
        {
            // both are inlined SetSizeWithCurrentAnchors
            a_item.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, a_width);
            a_item.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, a_height);
        }

        [Restores(T, "RebuildNavigation")]
        public static void RebuildNavigation(UIV_StorageList self)
        {
            if (self.m_emptyItem != null)
                self.m_emptyItem.Button.navigation = new Navigation { mode = Navigation.Mode.Explicit };
            for (int i = 0; i < self.m_items.Count; i++)
                self.m_items[i].Button.navigation = new Navigation { mode = Navigation.Mode.Explicit };

            IAlignable.EHorizontal orientation = self.m_orientation;
            for (int i = 0; i < self.TotalItemCount; i++)
            {
                int column = (int)Math.Floor((float)i / (float)self.m_numPerColumn);
                int row = i - column * self.m_numPerColumn;
                UIV_StorageListItem item = i == self.m_items.Count ? self.m_emptyItem : self.m_items[i];
                Navigation navigation = item.Button.navigation;
                if (orientation != IAlignable.EHorizontal.Right)
                {
                    navigation.selectOnLeft = self.GetSelectable(row, column - 1);
                    navigation.selectOnRight = self.GetSelectable(row, column + 1);
                }
                else
                {
                    navigation.selectOnLeft = self.GetSelectable(row, column + 1);
                    navigation.selectOnRight = self.GetSelectable(row, column - 1);
                }
                navigation.selectOnUp = self.GetSelectable(row - 1, column);
                navigation.selectOnDown = self.GetSelectable(row + 1, column);
                item.Button.navigation = navigation;
            }
        }

        [Restores(T, "GetSelectable")]
        public static Selectable GetSelectable(UIV_StorageList self, int a_row, int a_column)
        {
            if (self.m_items.Count == 0) return self.m_emptyItem.Button;
            if (a_row < 0 || a_row >= self.m_numPerColumn || a_column < 0) return null;
            int index = a_column * self.m_numPerColumn + a_row;
            if (index < 0) return null;
            if (index >= self.TotalItemCount) return null;
            if (index == self.m_items.Count) return self.m_emptyItem.Button;
            return self.m_items[index].Button;
        }

        [Restores(T, "SetStyle")]
        public static void SetStyle(UIV_StorageList self, UIV_StorageList.Style a_style)
        {
            Core.UI.Components.UIC_AddressableImage icon = self.m_actorIcon;
            UnityEngine.AddressableAssets.AssetReferenceSprite sprite = a_style.UseActorIconIfAvailable
                ? IconModule.GetIconOrElse(self.m_actorId, a_style.Sprite)
                : a_style.Sprite;
            icon.Load(sprite);
            self.m_backgroundImage.color = a_style.Colour;
        }

        [Restores(T, "SetGroundStorage")]
        public static void SetGroundStorage(UIV_StorageList self)
        {
            self.m_type = UIV_StorageList.EType.Ground;
            self.SetStyle(self.m_groundStyle);
            self.m_actorId = -1;
            self.m_storageId = -1;
            self.m_storageName = "";
            SetTitle(self.m_title, self.m_groundTitle);
        }

        [Restores(T, "GetStyle")]
        public static UIV_StorageList.Style GetStyle(UIV_StorageList self)
        {
            switch (self.m_type)
            {
                case UIV_StorageList.EType.Player: return self.m_playerStyle;
                case UIV_StorageList.EType.Storage: return self.m_storageStyle;
                case UIV_StorageList.EType.Construction: return self.m_constructionStyle;
                case UIV_StorageList.EType.Recipes: return self.m_recipeStyle;
                case UIV_StorageList.EType.Vehicles: return self.m_vehicleStyle;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(T, "SetActorStorage")]
        public static void SetActorStorage(UIV_StorageList self)
        {
            int actorId = self.m_actorId;
            int playerId = self.m_playerId;
            self.m_storageId = UIV_StorageList.GetStorageId(actorId, self.m_storageName);
            if (playerId == actorId)
            {
                self.m_type = UIV_StorageList.EType.Player;
                SetTitle(self.m_title, self.m_backpackTitle);
            }
            else
            {
                if (StorageModule.Component.Components.TryGet(self.m_storageId, out StorageModule.Component storageC))
                {
                    StorageModule.EStorageType storageType = StorageModule.__f_m_storageType(storageC.Source);
                    if (storageType == StorageModule.EStorageType.Inventory_Input)
                        self.m_type = UIV_StorageList.EType.Recipes;
                    else if (storageType == StorageModule.EStorageType.CalculatedFromConstruction)
                        self.m_type = UIV_StorageList.EType.Construction;
                    else
                        self.m_type = UIV_StorageList.EType.Storage;
                }
                ActorComponent actorC = ActorComponent.Components.Get(self.m_actorId);
                LocalizedTextComponent title = self.m_title;
                SetTitle(title, actorC.DisplayName);

                // inlined Actor.IsThisOrParent<VehicleActorType>
                int storageId = self.m_storageId;
                bool isVehicle = Actor.Is(storageId, out VehicleActorType vehicle);
                if (!isVehicle)
                {
                    int parent = Actor.GetParentActor(storageId);
                    if (parent != -1) isVehicle = Actor.Is(parent, out vehicle);
                }
                if (isVehicle)
                {
                    self.m_type = UIV_StorageList.EType.Vehicles;
                    SetTitle(self.m_title, vehicle.m_displayName);
                }
            }
            self.SetStyle(GetStyle(self)); // inlined GetStyle
            SingletonManager<ActorManager>.Instance.m_components.Events
                .AddEventListener<StorageModule.Component>(self.m_storageId, self.OnStorageUpdated);
        }

        [Restores(T, "GetStorageId")]
        public static int GetStorageId(int a_actorId, string a_storageName)
        {
            if (a_actorId >= 1 && a_actorId <= 4) return a_actorId;
            if (a_storageName == null || a_storageName.Length <= 0) return a_actorId;
            if (!SingletonManager<ActorManager>.Instance.FindChildWithName(a_actorId, a_storageName, true, out Actor actor))
                throw new Exception(string.Format("Unable to find storage on {0} with name {1}", a_actorId, a_storageName));
            return actor.Id;
        }

        [Restores(T, "GetItem")]
        public static Actor GetItem(UIV_StorageList self, ItemActorType a_type, bool a_remove)
        {
            if (!self.m_groundItemTally.ContainsKey(a_type)) return null;
            if (self.m_groundItemTally[a_type].Count == 0) return null;
            Actor actor = self.m_groundItemTally[a_type][0];
            if (a_remove) self.m_groundItemTally[a_type].RemoveAt(0);
            return actor;
        }

        [Restores(T, "OnStorageUpdated")]
        public static void OnStorageUpdated(UIV_StorageList self, int a_actorId)
        {
            self.Build(true);
        }

        [Restores(T, "Clear")]
        public static void Clear(UIV_StorageList self)
        {
            if (self.IsDirty)
            {
                CMD_Storage_DropInvalidStorage.Run(self.OwnerActorId, self.m_storageId);
                self.IsDirty = false;
            }
            self.m_lastHoveredItem = null;
            self.m_lastHoveredIndex = -1;
            self.ClearEvents();
            foreach (UIV_StorageListItem item in self.m_items)
                self.ReturnItem(item);
            self.m_parent.ReturnAllChildren(self.m_itemPrefab, ref self.m_items);
        }

        [Restores(T, "ClearEvents")]
        public static void ClearEvents(UIV_StorageList self)
        {
            if (self.m_storageId <= 0) return;
            SingletonManager<ActorManager>.Instance.m_components.Events
                .RemoveEventListener<StorageModule.Component>(self.m_storageId, self.OnStorageUpdated);
        }

        [Restores(T, "GetListItem")]
        public static UIV_StorageListItem GetListItem(UIV_StorageList self, ItemActorType a_type)
        {
            foreach (UIV_StorageListItem item in self.m_items)
            {
                if (item.m_itemActorType == a_type) return item;
            }
            return null;
        }

        [Restores(T, "GetOrCreateItem")]
        public static UIV_StorageListItem GetOrCreateItem(UIV_StorageList self, ItemActorType a_type)
        {
            foreach (UIV_StorageListItem existing in self.m_items)
            {
                if (existing.m_itemActorType == a_type) return existing;
            }
            UIV_StorageListItem item = self.m_parent.CreatePooledChild(self.m_itemPrefab, self.m_itemContainer);
            item.Set(self, a_type);
            self.GetItemDimensions(out float width, out float height);
            self.SetItemSize(item, width, height);
            if (a_type != null) self.m_items.Add(item);
            item.OnSubmitted.AddListener(self.INPUT_OnSubmitted);
            item.OnHovered.AddListener(self.INPUT_OnSelected);
            return item;
        }

        [Restores(T, "ReturnItem")]
        public static void ReturnItem(UIV_StorageList self, UIV_StorageListItem a_item)
        {
            a_item.OnSubmitted.RemoveListener(self.INPUT_OnSubmitted);
            a_item.OnHovered.RemoveListener(self.INPUT_OnSelected);
        }

        [Restores(T, "Build")]
        public static void Build(UIV_StorageList self, bool a_sendEvent)
        {
            HashSet<ItemActorType> types = new HashSet<ItemActorType>();
            self.m_referencedIds.Clear();
            if (self.m_type == UIV_StorageList.EType.Ground)
            {
                self.m_groundItems.Clear();
                self.m_groundItemTally.Clear();
                PositionModule.Component posC = PositionModule.Component.Components.Get(self.m_playerId);
                SingletonManager<ActorManager>.Instance.GetActorsOfTypeSpatial<ItemActorType>(
                    PositionModule.Component.__f_m_levelPosition(ref posC), 1, ref self.m_groundItems, true);
                foreach (Actor actor in self.m_groundItems)
                {
                    if (Actor.ActorHasParent(actor.Id)) continue;
                    self.m_referencedIds.Add(actor.Id);
                    ItemActorType type = (ItemActorType)actor.ActorType;
                    types.Add(type);
                    if (!self.m_groundItemTally.TryGetValue(type, out List<Actor> _))
                        self.m_groundItemTally[type] = new List<Actor>();
                    self.m_groundItemTally[type].Add(actor);
                }
            }
            else
            {
                if (self.m_type == UIV_StorageList.EType.Construction)
                {
                    int parent = Actor.GetParentActor(self.m_storageId);
                    if (ConstructionActorType.Component.Components.TryGet(parent, out ConstructionActorType.Component constructionC))
                    {
                        Recipe.Ingredient[] cost = constructionC.ConstructionCost;
                        for (int i = 0; i < cost.Length; i++)
                            types.Add(cost[i].Item);
                    }
                }
                self.GetStoredItems(ref types);
            }

            foreach (ItemActorType type in types)
                self.GetOrCreateItem(type);

            if (self.m_emptyItem == null)
            {
                self.m_emptyItem = self.GetOrCreateItem(null);
                self.m_emptyItem.SetQuantity(0);
            }
            self.Refresh();
            if (a_sendEvent)
            {
                Callback updated = self.OnListUpdated;
                if (updated != null) updated.Invoke();
            }
        }

        [Restores(T, "GetStoredItems")]
        public static void GetStoredItems(UIV_StorageList self, ref HashSet<ItemActorType> a_types)
        {
            if (!StorageModule.Component.Components.TryGet(self.m_storageId, out StorageModule.Component storageC)) return;
            StorageModule source = storageC.Source;
            if (StorageModule.__f_m_storageType(source) == StorageModule.EStorageType.Anything
                && StorageModule.__f_m_canLock(source)
                && storageC.LockedItems != null)
            {
                foreach (ItemActorType locked in storageC.LockedItems)
                    a_types.Add(locked);
            }
            // native: ItemStorage.get_Values, then StructEnumerator MoveNext (inlined) / get_Current
            foreach (int id in storageC.StoredItems.Values)
            {
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(id, out Actor actor)) continue;
                ItemActorType type = actor.ActorType as ItemActorType;
                if (type is null) continue;
                self.m_referencedIds.Add(actor.Id);
                a_types.Add(type);
            }
        }

        [Restores(T, "Refresh")]
        public static void Refresh(UIV_StorageList self)
        {
            self.RefreshQuantities();
            bool removed = false;
            for (int i = self.m_items.Count - 1; i >= 0; i--)
            {
                UIV_StorageListItem item = self.m_items[i];
                // inlined ReadyToRemove
                if (item.IsEmptySlot || item.IsLocked || item.m_quantity != 0) continue;
                self.ReturnItem(item);
                self.m_parent.ReturnPooledChild(self.m_itemPrefab, item);
                self.m_items.RemoveAt(i);
                if (self.m_lastHoveredItem == item) self.m_lastHoveredItem = null;
                removed = true;
            }

            bool lerp;
            UIBehaviour.ETransitioningState active = self.m_emptyItem.m_active;
            bool transitioning = active == UIBehaviour.ETransitioningState.FalseToTrue
                || active == UIBehaviour.ETransitioningState.TrueToFalse;
            if (self.m_items.Count != 0)
            {
                lerp = transitioning || active == UIBehaviour.ETransitioningState.True || removed;
                self.m_emptyItem.Deactivate(true);
            }
            else
            {
                lerp = removed || (!transitioning && active != UIBehaviour.ETransitioningState.True);
                self.m_emptyItem.Activate(true);
            }
            self.RefreshLayout(lerp);
            self.RebuildNavigation();
        }

        [Restores(T, "ShowEmptyItem")]
        public static bool ShowEmptyItem(UIV_StorageList self)
        {
            return self.m_items.Count == 0;
        }

        [Restores(T, "RefreshQuantities")]
        public static void RefreshQuantities(UIV_StorageList self)
        {
            foreach (UIV_StorageListItem item in self.m_items)
            {
                if (self.m_type == UIV_StorageList.EType.Ground)
                {
                    if (!self.m_groundItemTally.TryGetValue(item.m_itemActorType, out List<Actor> list))
                        item.SetQuantity(0);
                    else
                        item.SetQuantity(list.Count);
                }
                else if (self.m_type == UIV_StorageList.EType.Construction)
                {
                    int parent = Actor.GetParentActor(self.m_storageId);
                    if (!ConstructionActorType.Component.Components.TryGet(parent, out ConstructionActorType.Component constructionC))
                        continue;
                    int total = self.GetQuantity(item, constructionC.ConstructionCost);
                    if (!StorageModule.Component.Components.TryGet(self.m_storageId, out StorageModule.Component storageC))
                        item.SetCount(0, total);
                    else
                        item.SetCount(storageC.StoredItems.GetQuantity(item.m_itemActorType), total);
                }
                else
                {
                    if (!StorageModule.Component.Components.TryGet(self.m_storageId, out StorageModule.Component storageC))
                        item.SetQuantity(0);
                    else
                        item.SetQuantity(storageC.StoredItems.GetQuantity(item.m_itemActorType));
                }
            }
        }

        [Restores(T, "GetQuantity")]
        public static int GetQuantity(UIV_StorageList self, UIV_StorageListItem a_item, Recipe.Ingredient[] a_outComponentConstructionCost)
        {
            for (int i = 0; i < a_outComponentConstructionCost.Length; i++)
            {
                Recipe.Ingredient ingredient = a_outComponentConstructionCost[i];
                if (ingredient.Item == a_item.m_itemActorType) return ingredient.Quantity;
            }
            return -1;
        }

        [Restores(T, "HandleOnGroundRefresh")]
        public static void HandleOnGroundRefresh(UIV_StorageList self, Actor a_obj, int a_oldParent, int a_newParent)
        {
            if (a_obj.ActorType is ItemActorType && self.m_type == UIV_StorageList.EType.Ground)
                self.RefreshIfGround(a_obj);
        }

        [Restores(T, "HandleOnRefresh")]
        public static void HandleOnRefresh(UIV_StorageList self, Actor a_obj)
        {
            if (a_obj.ActorType is ItemActorType && self.m_type == UIV_StorageList.EType.Ground)
                self.RefreshIfGround(a_obj);
        }

        [Restores(T, "RefreshIfGround")]
        public static void RefreshIfGround(UIV_StorageList self, Actor a_obj)
        {
            PositionModule.Component playerPosC = PositionModule.Component.Components.Get(self.m_playerId);
            PositionModule.Component actorPosC = PositionModule.Component.Components.Get(a_obj.Id);
            if (!self.m_groundItems.Contains(a_obj))
            {
                Vector3 a = WorldPosition(ref playerPosC);
                Vector3 b = WorldPosition(ref actorPosC);
                float dx = a.x - b.x;
                float dy = a.y - b.y;
                float dz = a.z - b.z;
                if (Mathf.FloorToInt(dy * dy + dx * dx + dz * dz) > 1) return;
            }
            self.Build(true);
        }

        [Restores(T, "INPUT_OnSelected")]
        public static void INPUT_OnSelected(UIV_StorageList self, UIVisualButton a_obj, bool a_isSelected)
        {
            UIV_StorageListItem item = (UIV_StorageListItem)a_obj;
            if (a_isSelected)
            {
                self.m_lastHoveredItem = item;
                self.m_lastHoveredIndex = self.m_items.IndexOf(item);
                Callback<int, bool, UIV_StorageList, UIV_StorageListItem> selected = self.OnItemSelected;
                if (selected != null) selected.Invoke(self.m_storageId, true, self, self.m_lastHoveredItem);
            }
            else
            {
                Callback<int, bool, UIV_StorageList, UIV_StorageListItem> selected = self.OnItemSelected;
                if (selected != null) selected.Invoke(self.m_storageId, false, self, item);
            }
        }

        [Restores(T, "INPUT_OnSubmitted")]
        public static void INPUT_OnSubmitted(UIV_StorageList self, UIVisualButton a_obj)
        {
            UIV_StorageListItem item = (UIV_StorageListItem)a_obj;
            if (item.m_quantity == 0) return;
            Callback<int, ItemActorType> submitted = self.OnItemSubmitted;
            if (submitted != null) submitted.Invoke(self.m_storageId, item.m_itemActorType);
        }

        [Restores(T, "TransferTo")]
        public static void TransferTo(UIV_StorageList self, ItemActorType a_item, UIV_StorageList a_toStorage)
        {
            if (a_toStorage.m_type == UIV_StorageList.EType.Ground)
            {
                CMD_DropItem.Run(self.OwnerActorId, self.m_storageId, a_item);
            }
            else if (self.m_type == UIV_StorageList.EType.Ground)
            {
                Actor actor = self.GetItem(a_item, true);
                if (actor != null)
                    CMD_AddToStorage.Run(self.OwnerActorId, a_toStorage.m_storageId, actor.Id);
            }
            else
            {
                CMD_TransferStorage.Run(self.OwnerActorId, a_item, self.m_storageId, a_toStorage.m_storageId, 1);
            }
        }

        [Restores(T, "CanTransferTo")]
        public static bool CanTransferTo(UIV_StorageList self, int a_agentId, ItemActorType a_item, UIV_StorageList a_toStorage)
        {
            if (a_item == null) return false;
            if (a_toStorage.m_type == UIV_StorageList.EType.Ground) return true;
            if (!StorageModule.Component.Components.TryGet(a_toStorage.m_storageId, out StorageModule.Component toC)) return false;
            if (!toC.CanAgentDeposit(a_agentId)) return false;
            if (self.m_type != UIV_StorageList.EType.Ground)
            {
                if (!StorageModule.Component.Components.TryGet(self.m_storageId, out StorageModule.Component fromC)) return false;
                if (!fromC.CanAgentWithdraw(a_agentId)) return false;
            }
            else
            {
                if (self.GetItem(a_item, false) == null) return false;
            }
            return StorageModule.Component.CanAdd(a_toStorage.m_storageId, a_item, out StorageModule.Component.EAddStatus _);
        }

        [Restores(T, "Drop")]
        public static void Drop(UIV_StorageList self, UIV_StorageListItem a_item)
        {
            if (a_item.m_quantity == 0) return;
            if (self.m_type == UIV_StorageList.EType.Ground) return;
            StorageModule.Component.DropItem(self.m_storageId, a_item.m_itemActorType, true);
            Callback<int, ItemActorType> submitted = self.OnItemSubmitted;
            if (submitted != null) submitted.Invoke(self.m_storageId, a_item.m_itemActorType);
        }

        [Restores(T, "SetComparison")]
        public static void SetComparison(UIV_StorageList self, UIV_StorageList a_list)
        {
            self.m_comparisonList = a_list;
            self.RefreshItems();
        }

        [Restores(T, "RefreshItems")]
        public static void RefreshItems(UIV_StorageList self)
        {
            if (self.m_active != UIBehaviour.ETransitioningState.True) return;
            foreach (UIV_StorageListItem item in self.m_items)
                item.RefreshItem(); // inlined natively
        }

        [Restores(T, "Connect")]
        public static void Connect(UIV_StorageList self, UIV_StorageList a_leftStorage, UIV_StorageList a_rightStorage)
        {
            IAlignable.EHorizontal orientation = self.m_orientation;
            for (int i = 0; i < self.m_items.Count; i++)
            {
                int column = (int)Math.Floor((float)i / (float)self.m_numPerColumn);
                if (column != 0) continue;
                Navigation navigation = self.m_items[i].Button.navigation;
                if (orientation != IAlignable.EHorizontal.Right)
                    navigation.selectOnLeft = a_leftStorage != null ? a_leftStorage.GetSelectable(i, 0) : null;
                else
                    navigation.selectOnRight = a_rightStorage != null ? a_rightStorage.GetSelectable(i, 0) : null;
                self.m_items[i].Button.navigation = navigation;
            }
            if (self.m_items.Count != 0) return;

            Navigation emptyNavigation = self.m_emptyItem.Button.navigation;
            if (orientation != IAlignable.EHorizontal.Right)
                emptyNavigation.selectOnLeft = a_leftStorage != null ? a_leftStorage.GetSelectable(0, 0) : null; // inlined GetSelectable(0, 0)
            else
                emptyNavigation.selectOnRight = a_rightStorage != null ? a_rightStorage.GetSelectable(0, 0) : null; // inlined GetSelectable(0, 0)
            self.m_emptyItem.Button.navigation = emptyNavigation;
        }
    }
}
