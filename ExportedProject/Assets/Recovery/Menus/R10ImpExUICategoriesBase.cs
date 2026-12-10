using System;
using System.Collections.Generic;
using Core.Actors.Categories;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Common;
using Core.ImportExport.UI;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Utils;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.Menus
{
    // Native: UIVisual_ImportCategoriesBase`2.txt, ..._NestedType_GenericData.txt, ..._NestedType_PropData.txt,
    // UIVisual_ImportCategoryItemBase`2.txt.
    // Base layout: m_visuals +176 (UIV_Group), m_categoryOrder +272, m_keys +280, m_importData +288, OnRefresh +296.
    // Virtual slots: 9 IsActive, 53 HasUnseenItemsInternal, 54 RefreshItemState, 55 AddData, 56 SortKeys, 57 SortItems.
    // PropData: Icon +16, Category +24, OptionalSubCategory.Override +32, value (CollectionId +40, ItemId +48, DebugName +56).
    // GenericData: Title +16, Icon +40. Item base: Icon +232, Label +240, SubLabel +248, m_unseenImage +256.
    public static class R10ImpExUICategoriesBase
    {
        const string Base = "Core.ImportExport.UI.UIVisual_ImportCategoriesBase`2";
        const string Generic = "Core.ImportExport.UI.UIVisual_ImportCategoriesBase`2/GenericData";
        const string Prop = "Core.ImportExport.UI.UIVisual_ImportCategoriesBase`2/PropData";
        const string ItemBase = "Core.ImportExport.UI.UIVisual_ImportCategoryItemBase`2";

        // ---------------------------------------------------------------- UIVisual_ImportCategoriesBase<TData, TVisual>

        [Restores(Base, ".ctor")]
        public static void Base_Ctor<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual> self)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual>
        {
            self.m_keys = new List<UIVisual_ImportCategoriesBase<TData, TVisual>.IData>();
            self.m_importData = new Dictionary<UIVisual_ImportCategoriesBase<TData, TVisual>.IData, List<TData>>();
            self.OnRefresh = new Callback();
        }

        [Restores(Base, "get_ImportData")]
        public static Dictionary<UIVisual_ImportCategoriesBase<TData, TVisual>.IData, List<TData>> Base_get_ImportData<TData, TVisual>(
            UIVisual_ImportCategoriesBase<TData, TVisual> self)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual> => self.m_importData;

        [Restores(Base, "GetVisual")]
        public static TVisual Base_GetVisual<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual> self,
            UIVisual_ImportCategoriesBase<TData, TVisual>.IData a_source)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual>
        {
            int index = self.m_keys.IndexOf(a_source);
            if (index < 0 || index >= self.m_keys.Count) return null;
            return self.m_visuals[index];
        }

        [Restores(Base, "HasUnseenItems")]
        public static bool Base_HasUnseenItems<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual> self)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual>
        {
            if (!self.IsActive()) return self.HasUnseenItemsInternal();
            foreach (TVisual visual in self.m_visuals)
            {
                // inlined UIVisual_ImportCategoryItemBase.get_IsUnseen
                if (visual.m_unseenImage.enabled) return true;
            }
            return false;
        }

        [Restores(Base, "BuildCategories")]
        public static void Base_BuildCategories<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual> self)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual>
        {
            self.m_keys.Clear();
            self.m_importData.Clear();
            self.AddData();
            self.m_keys.AddRange(self.m_importData.Keys);
            self.m_keys.Sort(self.SortKeys);
            foreach (UIVisual_ImportCategoriesBase<TData, TVisual>.IData key in self.m_keys)
            {
                if (self.m_importData.TryGetValue(key, out List<TData> items))
                    items.Sort(self.SortItems);
            }
            self.Set(0, self.m_keys);
            self.Refresh();
        }

        [Restores(Base, "Refresh")]
        public static void Base_Refresh<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual> self)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual>
        {
            for (int i = 0; i < self.m_keys.Count; i++)
            {
                List<TData> items = self.m_importData[self.m_keys[i]];
                self.RefreshItemState(self.m_visuals[i], items);
            }
            self.OnRefresh?.Invoke();
        }

        [Restores(Base, "GetOrCreateDataForProp")]
        public static UIVisual_ImportCategoriesBase<TData, TVisual>.PropData Base_GetOrCreateDataForProp<TData, TVisual>(
            UIVisual_ImportCategoriesBase<TData, TVisual> self, PropActorType a_prop)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual>
        {
            foreach (KeyValuePair<UIVisual_ImportCategoriesBase<TData, TVisual>.IData, List<TData>> pair in self.m_importData)
            {
                if (pair.Key is UIVisual_ImportCategoriesBase<TData, TVisual>.PropData existing && existing.Fits(a_prop))
                    return existing;
            }
            var data = new UIVisual_ImportCategoriesBase<TData, TVisual>.PropData();
            data.Create(a_prop);
            self.m_importData.Add(data, new List<TData>());
            return data;
        }

        [Restores(Base, "Refresh")]
        public static void Base_Refresh<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual> self,
            UIVisual_ImportCategoriesBase<TData, TVisual>.IData a_data)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual>
        {
            int index = self.m_keys.IndexOf(a_data);
            if (index == -1) return;
            List<TData> items = self.m_importData[self.m_keys[index]];
            self.RefreshItemState(self.m_visuals[index], items);
            self.OnRefresh?.Invoke();
        }

        [Restores(Base, "SortKeys")]
        public static int Base_SortKeys<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual> self,
            UIVisual_ImportCategoriesBase<TData, TVisual>.IData a_x, UIVisual_ImportCategoriesBase<TData, TVisual>.IData a_y)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual> => a_x.CompareTo(self, a_y);

        // ---------------------------------------------------------------- GenericData

        [Restores(Generic, "Equals")]
        public static bool Generic_Equals<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual>.GenericData self, object obj)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual>
        {
            if (!(obj is UIVisual_ImportCategoriesBase<TData, TVisual>.GenericData other)) return false;
            // inlined LocalizedString.get_GUID on both titles
            return LocalizedString.__f_m_uid(ref self.Title) == LocalizedString.__f_m_uid(ref other.Title);
        }

        [Restores(Generic, "GetHashCode")]
        public static int Generic_GetHashCode<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual>.GenericData self)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual>
        {
            // inlined Title.GUID.GetHashCode()
            long[] data = UID.__f_m_data(ref LocalizedString.__f_m_uid(ref self.Title));
            if (data == null || data.Length != 2) return 0;
            return (int)(data[0] >> 32) ^ (int)(data[1] >> 32) ^ (int)data[0] ^ (int)data[1];
        }

        [Restores(Generic, "Populate")]
        public static void Generic_Populate<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual>.GenericData self, TVisual a_item)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual>
        {
            a_item.Icon.Load(self.Icon);
            a_item.Label.Set(self.Title, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set (same statements)
            a_item.SubLabel.Clear();
        }

        [Restores(Generic, "CompareTo")]
        public static int Generic_CompareTo<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual>.GenericData self,
            UIVisual_ImportCategoriesBase<TData, TVisual> a_categories, UIVisual_ImportCategoriesBase<TData, TVisual>.IData a_data)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual>
        {
            if (ReferenceEquals(a_data, self)) return 0;
            if (!(a_data is UIVisual_ImportCategoriesBase<TData, TVisual>.GenericData other)) return -1;
            string mine = self.Title.GetTranslation(ELocalPlayerId.None);
            string theirs = other.Title.GetTranslation(ELocalPlayerId.None);
            return string.CompareOrdinal(mine, theirs); // native inlines String.CompareOrdinal(string, string)
        }

        // ---------------------------------------------------------------- PropData

        [Restores(Prop, "Equals")]
        public static bool Prop_Equals<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual>.PropData self, object obj)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual>
        {
            if (!(obj is UIVisual_ImportCategoriesBase<TData, TVisual>.PropData other)) return false;
            if (other.Category != self.Category) return false;
            // Evidence (objdis 0x181cb16dd..0x181cb172f): after the Category == check, `cmpb $0,0x20(self); je false`,
            // `cmpb $0,0x20(other); je false`, then UID.Equals(self.value.ItemId, other.value.ItemId). So a PropData without a
            // sub category (Override == false) equals nothing, not even itself. PropData is a class without IEquatable and the
            // dictionary is built with the parameterless ctor, so EqualityComparer.Default (ObjectEqualityComparer) calls this
            // Equals(object) with no reference shortcut: m_importData[key] on such a key throws KeyNotFound natively as well.
            if (!self.OptionalSubCategory.Override) return false;
            if (!other.OptionalSubCategory.Override) return false;
            return SubCategory(self).ItemId.Equals(SubCategory(other).ItemId);
        }

        [Restores(Prop, "GetHashCode")]
        public static int Prop_GetHashCode<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual>.PropData self)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual> =>
            HashCode.Combine(self.Category, SubCategory(self).ItemId);

        [Restores(Prop, "CompareTo")]
        public static int Prop_CompareTo<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual>.PropData self,
            UIVisual_ImportCategoriesBase<TData, TVisual> a_categories, UIVisual_ImportCategoriesBase<TData, TVisual>.IData a_data)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual>
        {
            if (ReferenceEquals(a_data, self)) return 0;
            if (!(a_data is UIVisual_ImportCategoriesBase<TData, TVisual>.PropData other)) return 1;
            if (self.Category != other.Category)
                return a_categories.m_categoryOrder.Compare(self.Category, other.Category);
            if (self.OptionalSubCategory.Override && other.OptionalSubCategory.Override)
                return SubCategory(self).CompareOrder(SubCategory(other));
            return self.OptionalSubCategory.Override.CompareTo(other.OptionalSubCategory.Override);
        }

        [Restores(Prop, "Create")]
        public static void Prop_Create<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual>.PropData self, PropActorType a_firstActor)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual>
        {
            self.Category = a_firstActor.m_inventoryCategory;
            self.Icon = a_firstActor.m_inventoryCategory.Icon;
            if (a_firstActor.PropCategory.TryResolve(out ActorCategoryCollection_Props.Data category) && category.DebugName != "NONE")
            {
                // inlined OverrideValue.set_Value
                OverrideValue<UIDCollectionBase<ActorCategoryCollection_Props.Data>.Ref>.__f_m_value(ref self.OptionalSubCategory) = a_firstActor.PropCategory;
                self.OptionalSubCategory.Override = true;
                self.Icon = category.CustomIcon;
            }
            if (self.Icon == null || !self.Icon.RuntimeKeyIsValid())
            {
                IconModule iconModule = a_firstActor.GetModule<IconModule>();
                self.Icon = iconModule != null ? iconModule.m_iconSprite : null;
            }
        }

        [Restores(Prop, "Populate")]
        public static void Prop_Populate<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual>.PropData self, TVisual a_item)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual>
        {
            a_item.Icon.Load(self.Icon);
            a_item.Label.Set(self.Category.Title, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set (same statements)
            if (self.OptionalSubCategory.Override
                && SubCategory(self).TryResolve(out ActorCategoryCollection_Props.Data category)
                && category.DebugName != "NONE")
            {
                a_item.Label.Set(category.DisplayName, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
                a_item.SubLabel.Set(self.Category.Title, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
                return;
            }
            a_item.SubLabel.Clear();
        }

        [Restores(Prop, "Fits")]
        public static bool Prop_Fits<TData, TVisual>(UIVisual_ImportCategoriesBase<TData, TVisual>.PropData self, PropActorType a_prop)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual>
        {
            if (self.Category != a_prop.m_inventoryCategory) return false;
            if (!self.OptionalSubCategory.Override)
            {
                if (a_prop.PropCategory.TryResolve(out ActorCategoryCollection_Props.Data propCategory))
                    return propCategory.DebugName == "NONE";
                return true;
            }
            if (!SubCategory(self).TryResolve(out ActorCategoryCollection_Props.Data mine)) return false;
            if (!a_prop.PropCategory.TryResolve(out ActorCategoryCollection_Props.Data theirs)) return false;
            if (theirs.DebugName == "NONE") return false;
            return ReferenceEquals(theirs, mine);
        }

        // OverrideValue.get_Value is still a placeholder: read m_value directly (a copy, as native does).
        static UIDCollectionBase<ActorCategoryCollection_Props.Data>.Ref SubCategory<TData, TVisual>(
            UIVisual_ImportCategoriesBase<TData, TVisual>.PropData self)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual> =>
            OverrideValue<UIDCollectionBase<ActorCategoryCollection_Props.Data>.Ref>.__f_m_value(ref self.OptionalSubCategory);

        // ---------------------------------------------------------------- UIVisual_ImportCategoryItemBase<TData, TVisual>

        [Restores(ItemBase, "get_IsUnseen")]
        public static bool ItemBase_get_IsUnseen<TData, TVisual>(UIVisual_ImportCategoryItemBase<TData, TVisual> self)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual> => self.m_unseenImage.enabled;

        [Restores(ItemBase, "SetUnseen")]
        public static void ItemBase_SetUnseen<TData, TVisual>(UIVisual_ImportCategoryItemBase<TData, TVisual> self, bool a_isUnseen)
            where TVisual : UIVisual_ImportCategoryItemBase<TData, TVisual> => self.m_unseenImage.enabled = a_isUnseen;
    }
}
