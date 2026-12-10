using System;
using System.Collections.Generic;
using System.Text;
using Core.Actors.Categories;
using Core.Actors.Modules;
using Core.Common;
using Core.Debugging;
using Core.Interfaces;
using Core.Localization;
using Core.Pooling;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.Utils;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.Menus {
    // InventoryMode_Grouped`3 (category / visual-variation groups of the build inventory) and its GroupedInventoryItem.
    // Translated from isil-annotated/InventoryMode_Grouped`3*.txt (shared generic code; rgctx callees identified from the
    // annotated call names and the shared-body entry points).
    public static class R7InvBGrouped {
        const string G = "Core.UI.Inventory.Modes.InventoryMode_Grouped`3";
        const string GI = "Core.UI.Inventory.Modes.InventoryMode_Grouped`3/GroupedInventoryItem";

        // ================================================================ InventoryMode_Grouped`3

        [Restores(G, "get_ActiveList")]
        public static List<TItem> get_ActiveList<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory =>
            self.m_currentGroup != null ? self.m_currentGroup.Group : self.m_list;

        [Restores(G, "get_HasSubGroup")]
        public static bool get_HasSubGroup<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory => self.m_currentGroup != null;

        [Restores(G, "CanSubmit")]
        public static bool CanSubmit<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self, int a_index)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory =>
            self.ActiveList[a_index].GroupType == InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem.EGroupType.None;

        [Restores(G, "ShowMore")]
        public static bool ShowMore<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self, int a_index)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory =>
            self.ActiveList[a_index].GroupType != InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem.EGroupType.None;

        [Restores(G, "TryCancel")]
        public static bool TryCancel<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            if (self.m_currentGroup == null) return true;
            self.TryExitGroup();
            return false;
        }

        [Restores(G, "TryGetSubtitle")]
        public static bool TryGetSubtitle<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self, out string a_string)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            a_string = null;
            if (self.m_currentGroup == null) return false;
            if ((int)self.m_currentGroup.GroupType > 0) a_string = self.m_currentGroup.BuildGroupPath();
            else a_string = self.m_currentGroup.DisplayName.GetTranslation(Core.Input.Wrapper.ELocalPlayerId.None);
            return true;
        }

        [Restores(G, "OnSubmit")]
        public static void OnSubmit<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self, int a_index)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            TItem item = self.ActiveList[a_index];
            if ((int)item.GroupType > 0) self.OnGroupSelect(item);
        }

        [Restores(G, "NonSubmitSelect")]
        public static void NonSubmitSelect<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self, int a_index)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory => self.OnGroupSelect(self.CurrentItem);

        [Restores(G, "OnGroupSelect")]
        public static void OnGroupSelect<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self, TItem a_item)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            self.m_currentGroup = a_item;
            self.CurrentIndex = 0;
            self.SetCurrentIndexInternal(0, false);
            self.OnEnterGroupInternal_BeforeRefresh();
            self.Inventory.RefreshCarousel();
            self.Inventory.ShowInfo(0);
            self.OnEnterGroupInternal();
        }

        [Restores(G, "OnEnterGroupInternal_BeforeRefresh")]
        public static void OnEnterGroupInternal_BeforeRefresh<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory { }

        [Restores(G, "OnEnterGroupInternal")]
        public static void OnEnterGroupInternal<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory { }

        [Restores(G, "DisposeInternal")]
        public static void DisposeInternal<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory =>
            InventoryMode_Grouped<TItem, TData, TCategory>.ReturnGrouped(self.m_allItems, self.m_list, self.Cache);

        [Restores(G, "TryEnterGroup")]
        public static bool TryEnterGroup<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            TItem item = self.CurrentItem;
            if ((int)item.GroupType <= 0) return false;
            self.OnGroupSelect(item);
            return true;
        }

        [Restores(G, "CanExitGroup")]
        public static bool CanExitGroup<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory => true;

        [Restores(G, "TryExitGroup")]
        public static bool TryExitGroup<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            if (self.m_currentGroup == null) return false;
            if (!self.CanExitGroup()) return true;
            int index;
            if (self.m_currentGroup.ItemParent == null) {
                index = self.m_list.IndexOf(self.m_currentGroup);
                self.m_currentGroup = null;
            } else {
                index = self.m_currentGroup.ItemParent.Group.IndexOf(self.m_currentGroup);
                self.m_currentGroup = (TItem)self.m_currentGroup.ItemParent;
            }
            self.CurrentIndex = index;
            self.SetCurrentIndexInternal(index, true);
            self.Inventory.RefreshCarousel();
            self.OnExitGroupInternal();
            return true;
        }

        [Restores(G, "OnExitGroupInternal")]
        public static void OnExitGroupInternal<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory { }

        [Restores(G, "GetData")]
        public static TData GetData<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self, int a_index)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            if (a_index < 0 || a_index >= self.NumItems) return null;
            return self.ActiveList[a_index].Data;
        }

        [Restores(G, "Contains")]
        public static bool Contains<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self, TData a_data)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            foreach (TItem item in self.m_list) {
                if (item.Contains(a_data)) return true;
            }
            return false;
        }

        [Restores(G, "TryAdd")]
        public static bool TryAdd<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self, TData a_data,
                                                           UIDCollectionBase<TCategory>.Ref a_category)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            if (!self.CanAdd(a_data)) return false;
            if (self.Contains(a_data)) return true;
            if (a_category.IsValid() && a_category.TryResolve(out TCategory category) && category.DebugName != "NONE") {
                TItem group = self.GetOrCreateGroup(null, a_category);
                TItem item = InventoryMode_Generic<TItem>.GetOrCreateItem(self.Cache);
                group.AddChild(item);
                self.m_allItems.Add(item);
                item.SetData(self, a_data, 0);
                self.TryAddChildItems(item);
                return true;
            }
            TItem single = InventoryMode_Generic<TItem>.GetOrCreateItem(self.Cache);
            self.m_list.Add(single);
            self.m_allItems.Add(single);
            single.SetData(self, a_data, 0);
            return true;
        }

        [Restores(G, "TryAddChildItems")]
        public static void TryAddChildItems<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self, TItem a_item)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory { }

        [Restores(G, "GetOrCreateGroup")]
        public static TItem GetOrCreateGroup<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self, TItem a_rootItem,
                                                                      UIDCollectionBase<TCategory>.Ref a_category)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            foreach (TItem existing in self.m_allItems) {
                if ((int)existing.GroupType > 0 && existing.CategoryGroupRef.Equals(a_category)) return existing;
            }
            if (!a_category.TryResolve(out TCategory category))
                throw new Exception(string.Format("Unable to resolve category {0}", a_category));
            if (category.TryGetParent(out UID parentCollection, out UID parentItem) && a_category.CollectionId == parentCollection) {
                if (parentItem != a_category.ItemId) {
                    a_rootItem = self.GetOrCreateGroup(a_rootItem, new UIDCollectionBase<TCategory>.Ref(parentCollection, parentItem, ""));
                } else {
                    Log.Error((object)string.Format("Recursive loop detected in Inventory: {0} - {1}", self.m_category, category), null);
                }
            }
            TItem group = InventoryMode_Generic<TItem>.GetOrCreateItem(self.Cache);
            if (a_rootItem == null) self.m_list.Add(group);
            else a_rootItem.AddChild(group);
            self.m_allItems.Add(group);
            group.SetGroup(self, a_category);
            return group;
        }

        [Restores(G, "HasData")]
        public static bool HasData<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self, TData a_item, TItem a_group)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            if (a_item == null) return false;
            List<TItem> list = a_group != null ? a_group.Group : self.m_list;
            for (int i = 0; i < list.Count; i++) {
                TItem item = list[i];
                if ((int)item.GroupType > 0) {
                    if (self.HasData(a_item, item)) return true;
                } else if (item.Data == a_item) return true;
            }
            return false;
        }

        [Restores(G, "TrySelect")]
        public static bool TrySelect<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self, TData a_item, TItem a_group)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            if (a_item == null) return false;
            List<TItem> list = a_group != null ? a_group.Group : self.m_list;
            for (int i = 0; i < list.Count; i++) {
                TItem item = list[i];
                if ((int)item.GroupType > 0) {
                    if (self.TrySelect(a_item, item)) return true;
                    continue;
                }
                if (item.Data != a_item) continue;
                self.m_currentGroup = a_group;
                self.CurrentIndex = i;
                self.SetCurrentIndexInternal(i, true);
                if (self.Inventory.m_activeMode == self) self.Inventory.RefreshCarousel();
                else self.Inventory.SetMode(self);
                self.Inventory.ShowInfo(i);
                return true;
            }
            return false;
        }

        [Restores(G, "ReturnAllItems")]
        public static void ReturnAllItems<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory =>
            InventoryMode_Grouped<TItem, TData, TCategory>.ReturnGrouped(self.m_allItems, self.m_list, self.Cache);

        [Restores(G, "ReturnGrouped")]
        public static void ReturnGrouped<TItem, TData, TCategory>(List<TItem> a_allItems, List<TItem> a_item, List<TItem> a_cache)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            InventoryMode_Generic<TItem>.ReturnAll(a_allItems, a_cache);
            a_item.Clear();
        }

        [Restores(G, ".ctor")]
        public static void Ctor<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory> self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            self.m_allItems = new List<TItem>();
        }

        // ================================================================ GroupedInventoryItem

        [Restores(GI, "get_IsGroup")]
        public static bool GI_get_IsGroup<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory => (int)self.GroupType > 0;

        [Restores(GI, "get_GroupId")]
        public static UID GI_get_GroupId<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory => self.GroupItem;

        [Restores(GI, "get_GUID")]
        public static UID GI_get_GUID<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            if ((int)self.GroupType > 0) return self.GroupItem;
            if ((object)self.Data == null) throw new NullReferenceException();
            return self.Data.GUID;
        }

        [Restores(GI, "get_DisplayedItem")]
        public static TData GI_get_DisplayedItem<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            if ((int)self.GroupType <= 0) return self.Data;
            if (self.Group == null || self.Group.Count <= 0) throw new Exception("Empty groups are not allowed");
            return self.Group[0].DisplayedItem;
        }

        [Restores(GI, "AddChild")]
        public static void GI_AddChild<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem self, TItem a_item)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            self.Group.Add(a_item);
            a_item.ItemParent = self;
            if (self.GroupType == InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem.EGroupType.None)
                self.GroupType = InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem.EGroupType.VisualVariation;
        }

        [Restores(GI, "BuildGroupPath")]
        public static string GI_BuildGroupPath<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            using (StringBuilderPool.Get(out StringBuilder builder)) {
                builder.Append(self.GroupDisplayName.GetTranslation(Core.Input.Wrapper.ELocalPlayerId.None));
                for (var parent = self.ItemParent; parent != null; parent = parent.ItemParent) {
                    builder.Insert(0, " > ");
                    builder.Insert(0, parent.GroupDisplayName.ToString(), 1);
                }
                return builder.ToString();
            }
        }

        [Restores(GI, "Return")]
        public static void GI_Return<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            self.m_parent = null;
            self.GroupType = InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem.EGroupType.None;
            self.CategoryGroupRef = default;
            self.GroupCollection = default;
            self.GroupItem = default;
            self.m_categoryGroupData = null;
            self.VariationIndex = 0;
            self.ItemParent = null;
            self.Group.Clear();
            self.Data = null;
        }

        [Restores(GI, "SetData")]
        public static void GI_SetData<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem self,
                                                               InventoryMode_Grouped<TItem, TData, TCategory> a_parent, TData a_data, int a_index)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            self.m_parent = a_parent;
            self.GroupType = InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem.EGroupType.None;
            self.Data = a_data;
            self.VariationIndex = a_index;
            self.SetInternal();
        }

        [Restores(GI, "SetGroup")]
        public static void GI_SetGroup<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem self,
                                                                InventoryMode_Grouped<TItem, TData, TCategory> a_parent,
                                                                UIDCollectionBase<TCategory>.Ref a_group)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            self.m_parent = a_parent;
            self.GroupType = InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem.EGroupType.Category;
            self.CategoryGroupRef = a_group;
            self.GroupCollection = a_group.CollectionId;
            self.GroupItem = a_group.ItemId;
            self.VariationIndex = -1;
            a_group.TryResolve(out self.m_categoryGroupData);
            self.Data = null;
            self.SetInternal();
        }

        [Restores(GI, "SetInternal")]
        public static void GI_SetInternal<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory { }

        [Restores(GI, "CompareGroup")]
        public static int GI_CompareGroup<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem self, TItem a_item)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            var category = InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem.EGroupType.Category;
            if (self.GroupType == category && a_item.GroupType == category)
                return self.CategoryGroupRef.CompareOrder(a_item.CategoryGroupRef);
            return self.GroupType.CompareTo(a_item.GroupType);
        }

        [Restores(GI, "Sort")]
        public static void GI_Sort<TItem, TData, TCategory>(List<TItem> a_list, TData[] a_sortOrders)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            // <>c__DisplayClass26_0.<Sort>b__0 written as a lambda (CompareGroup and Sort(TData[],..) inlined natively).
            a_list.Sort((TItem a, TItem b) => {
                if ((int)a.GroupType > 0) {
                    if ((int)b.GroupType > 0) return a.CompareGroup(b);
                    return -1;
                }
                if ((int)b.GroupType > 0) return 1;
                return InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem.Sort(a_sortOrders, a.DisplayedItem, b.DisplayedItem);
            });
            foreach (TItem item in a_list) {
                if ((int)item.GroupType > 0)
                    InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem.Sort(item.Group, a_sortOrders);
            }
        }

        [Restores(GI, "Sort")]
        public static int GI_SortOrder<TItem, TData, TCategory>(TData[] a_sortOrders, TData a_A, TData a_B)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            if (a_sortOrders == null) return 0;
            int indexA = -1;
            for (int i = 0; i < a_sortOrders.Length; i++) {
                if ((object)a_sortOrders[i] != null && a_sortOrders[i].Equals(a_A)) { indexA = i; break; }
            }
            int indexB = -1;
            for (int i = 0; i < a_sortOrders.Length; i++) {
                if ((object)a_sortOrders[i] != null && a_sortOrders[i].Equals(a_B)) { indexB = i; break; }
            }
            if (indexA == -1) indexA = a_sortOrders.Length;
            if (indexB == -1) indexB = a_sortOrders.Length;
            if (indexA < indexB) return -1;
            return indexA > indexB ? 1 : 0;
        }

        [Restores(GI, "Contains")]
        public static bool GI_Contains<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem self, TData a_data)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            if ((int)self.GroupType > 0) {
                foreach (TItem child in self.Group) {
                    if (child.Contains(a_data)) return true;
                }
                return false;
            }
            return self.Data == a_data;
        }

        [Restores(GI, "get_GroupDisplayName")]
        public static LocalizedString GI_get_GroupDisplayName<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            switch ((int)self.GroupType) {
                case 1:
                    if (self.m_categoryGroupData != null) return self.m_categoryGroupData.DisplayName;
                    break;
                case 2:
                    if (self.Data is IDisplayItem displayItem) return displayItem.DisplayName;
                    break;
            }
            return LocalizedString.Empty;
        }

        [Restores(GI, "get_GroupIcon")]
        public static AssetReferenceSprite GI_get_GroupIcon<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            switch ((int)self.GroupType) {
                case 1: {
                    TCategory category = self.m_categoryGroupData;
                    if (category != null && category.CustomIcon != null && category.CustomIcon.RuntimeKeyIsValid())
                        return self.m_categoryGroupData.CustomIcon;
                    TData displayed = self.DisplayedItem;
                    if ((object)displayed == null) throw new NullReferenceException();
                    return ((IconModule.IIconProvider)displayed).GetSpriteRef();
                }
                case 2:
                    if ((object)self.Data == null) throw new NullReferenceException();
                    return ((IconModule.IIconProvider)self.Data).GetSpriteRef();
                default:
                    return null;
            }
        }

        [Restores(GI, ".ctor")]
        public static void GI_Ctor<TItem, TData, TCategory>(InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem self)
            where TItem : InventoryMode_Grouped<TItem, TData, TCategory>.GroupedInventoryItem, new()
            where TData : ScriptableObjectWithGUID, IconModule.IIconProvider
            where TCategory : ActorCategory {
            self.Group = new List<TItem>();
        }
    }
}
