using System;
using Core.Actors.Categories;
using Core.Common;
using Core.Utils;
using Items = Core.Actors.Categories.ActorCategoryCollection_Items;
using ItemRef = Core.Common.UIDCollectionBase<Core.Actors.Categories.ActorCategoryCollection_Items.Data>.Ref;
namespace GGT.Recovery.States {
    public static class RestoredActorCategoryDataCodex {
        [Restores("Core.Actors.Categories.ActorCategory","get_DebugName")]
        public static string DebugName(ActorCategory self) => ActorCategory.__f_m_debugName(self);
        [Restores("Core.Actors.Categories.ActorCategory","set_DebugName")]
        public static void SetDebugName(ActorCategory self, string value) => ActorCategory.__f_m_debugName(self) = value;
        [Restores("Core.Actors.Categories.ActorCategoryCollection_Props/Data","TryGetParent")]
        public static bool PropsParent(ActorCategoryCollection_Props.Data self, out UID a_collection, out UID a_element) {
            a_collection=self.Parent.CollectionId;
            a_element=self.Parent.ItemId;
            return self.Parent.IsValid();
        }
        [Restores("Core.Actors.Categories.ActorCategoryCollection_Dockables/Data","TryGetParent")]
        public static bool DockableParent(ActorCategoryCollection_Dockables.Data self, out UID a_collection, out UID a_element) {
            a_collection=self.Parent.CollectionId;
            a_element=self.Parent.ItemId;
            return self.Parent.IsValid();
        }
        [Restores("Core.Actors.Categories.ActorCategoryCollection_Items","MatchesCategory")]
        public static bool MatchesCategory(ItemRef[] a_itemCategories, ItemRef a_itemCategory) {
            foreach(var item in a_itemCategories) if(item.Equals(a_itemCategory))return true;
            return false;
        }
        [Restores("Core.Actors.Categories.ActorCategoryCollection_Items","get_NumItems")]
        public static int ItemCount(Items self) => self.m_values?.Count ?? 0;
        [Restores("Core.Actors.Categories.ActorCategoryCollection_Items","GetItemAt")]
        public static IUIDCollectionData ItemAt(Items self, int a_index) => self.m_values[a_index];
        [Restores("Core.Actors.Categories.ActorCategoryCollection_Items","SetItemAt")]
        public static void SetItemAt(Items self, int a_index, IUIDCollectionData a_collectionData) {
            var values=self.m_values;
            if(values==null)throw new NullReferenceException();
            values[a_index]=(Items.Data)a_collectionData;
        }
    }
}
