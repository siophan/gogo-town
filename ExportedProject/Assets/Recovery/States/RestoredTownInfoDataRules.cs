using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Permissions;
using Core.Data;
using Core.Localization;
using Core.Managers;
using Core.Recipes;
using Core.TownInfo;
using Core.UI.Menus.Phone.AppMenus.TownInfo;

namespace GGT.Recovery.States {
    // The static filter / sort rule tables the Town Info DataViewer reads (TownInfoFilters, TownInfoSorting) and the rules
    // themselves. Not part of the DataViewer type, but DataViewer.PopulateList dereferences both tables, so without them the
    // viewer throws before any section can be listed.
    // Translated from isil-annotated/{TownInfoFilters*,TownInfoSorting*}.txt.
    public static class RestoredTownInfoDataRules {
        const string TIF = "Core.TownInfo.TownInfoFilters";
        const string TIS = "Core.TownInfo.TownInfoSorting";

        // ================================================================ TownInfoSorting

        [Restores(TIS, ".cctor")]
        public static void TIS_Cctor() {
            TownInfoSorting.__f_s_rules() = new Dictionary<TownInfoRuntimeData.ESection, List<TownInfoSorting.ISectionSort>> {
                { TownInfoRuntimeData.ESection.Items, new List<TownInfoSorting.ISectionSort> { new TownInfoSorting.Alphabetic(), new TownInfoSorting.Item_Desire() } },
            };
            TownInfoSorting.__f_s_defaultRules() = new List<TownInfoSorting.ISectionSort> { new TownInfoSorting.Alphabetic() };
        }

        [Restores(TIS, "GetRules")]
        public static List<TownInfoSorting.ISectionSort> TIS_GetRules(TownInfoRuntimeData.ESection a_section) =>
            TownInfoSorting.__f_s_rules().GetValueOrDefault(a_section, TownInfoSorting.__f_s_defaultRules());

        [Restores(TIS + "/SectionSort`1", "Compare")]
        public static int SectionSort_Compare<T>(TownInfoSorting.SectionSort<T> self, TownInfoRuntimeData.SectionData a_left, TownInfoRuntimeData.SectionData a_right)
                where T : TownInfoRuntimeData.SectionData {
            if (a_left is T left && a_right is T right) return self.CompareInternal(left, right);
            return 0;
        }

        [Restores(TIS + "/Alphabetic", "get_Label")]
        public static LocalizedString Alphabetic_get_Label(TownInfoSorting.Alphabetic self) => new LocalizedString("TownInfo/Sorting/Alphabetic");

        [Restores(TIS + "/Alphabetic", "CompareInternal")]
        public static int Alphabetic_CompareInternal(TownInfoSorting.Alphabetic self, TownInfoRuntimeData.SectionData a_left, TownInfoRuntimeData.SectionData a_right) {
            string left = a_left.DisplayName.GetTranslation();
            string right = a_right.DisplayName.GetTranslation();
            return string.Compare(left, right);
        }

        [Restores(TIS + "/Item_Desire", "get_Label")]
        public static LocalizedString ItemDesire_get_Label(TownInfoSorting.Item_Desire self) => new LocalizedString("TownInfo/Sorting/Demand");

        [Restores(TIS + "/Item_Desire", "CompareInternal")]
        public static int ItemDesire_CompareInternal(TownInfoSorting.Item_Desire self, TownInfoRuntimeData.ItemData a_left, TownInfoRuntimeData.ItemData a_right) =>
            a_right.Demand.Value.CompareTo(a_left.Demand.Value);

        // ================================================================ TownInfoFilters

        [Restores(TIF, ".cctor")]
        public static void TIF_Cctor() {
            TownInfoFilters.__f_s_rules() = new Dictionary<TownInfoRuntimeData.ESection, List<TownInfoFilters.ISectionFilter>> {
                { TownInfoRuntimeData.ESection.Items, new List<TownInfoFilters.ISectionFilter> {
                    new TownInfoFilters.Common_Warning(), new TownInfoFilters.Items_NoDemand(), new TownInfoFilters.Items_DemandNotMet() } },
                { TownInfoRuntimeData.ESection.Fitouts, new List<TownInfoFilters.ISectionFilter> {
                    new TownInfoFilters.Common_Warning(), new TownInfoFilters.ISlotOwner_HasEmptySlots() } },
                { TownInfoRuntimeData.ESection.Houses, new List<TownInfoFilters.ISectionFilter> { new TownInfoFilters.ISlotOwner_HasEmptySlots() } },
                { TownInfoRuntimeData.ESection.Industry, new List<TownInfoFilters.ISectionFilter> {
                    new TownInfoFilters.Common_Warning(), new TownInfoFilters.ISlotOwner_HasEmptySlots() } },
                { TownInfoRuntimeData.ESection.Services, new List<TownInfoFilters.ISectionFilter> { new TownInfoFilters.ISlotOwner_HasEmptySlots() } },
                { TownInfoRuntimeData.ESection.Townies, new List<TownInfoFilters.ISectionFilter> {
                    new TownInfoFilters.Common_Warning(), new TownInfoFilters.Townies_NoHome(), new TownInfoFilters.Townies_NoJob() } },
            };
            TownInfoFilters.__f_s_defaultRules() = new List<TownInfoFilters.ISectionFilter>();
        }

        [Restores(TIF, "GetRules")]
        public static List<TownInfoFilters.ISectionFilter> TIF_GetRules(TownInfoRuntimeData.ESection a_section) =>
            TownInfoFilters.__f_s_rules().GetValueOrDefault(a_section, TownInfoFilters.__f_s_defaultRules());

        [Restores(TIF + "/SectionFilter`1", "ShouldShow")]
        public static bool SectionFilter_ShouldShow<T>(TownInfoFilters.SectionFilter<T> self, TownInfoRuntimeData.SectionData a_data)
                where T : TownInfoRuntimeData.SectionData => a_data is T data && self.ShouldShowInternal(data);

        [Restores(TIF + "/Common_Warning", "get_Label")]
        public static LocalizedString Warning_get_Label(TownInfoFilters.Common_Warning self) => new LocalizedString("TownInfo/Filters/ActiveAlert");

        [Restores(TIF + "/Common_Warning", "ShouldShowInternal")]
        public static bool Warning_ShouldShowInternal(TownInfoFilters.Common_Warning self, TownInfoRuntimeData.SectionData a_data) =>
            a_data.ForceCheckAlerts();   // inlined natively

        [Restores(TIF + "/Items_NoDemand", "get_Label")]
        public static LocalizedString NoDemand_get_Label(TownInfoFilters.Items_NoDemand self) => new LocalizedString("TownInfo/Filters/NoDemand");

        [Restores(TIF + "/Items_NoDemand", "ShouldShowInternal")]
        public static bool NoDemand_ShouldShowInternal(TownInfoFilters.Items_NoDemand self, TownInfoRuntimeData.ItemData a_data) => a_data.Demand.Value == 0;

        [Restores(TIF + "/Items_DemandNotMet", "get_Label")]
        public static LocalizedString DemandNotMet_get_Label(TownInfoFilters.Items_DemandNotMet self) => new LocalizedString("TownInfo/Filters/DemandNotMet");

        [Restores(TIF + "/Items_DemandNotMet", "ShouldShowInternal")]
        public static bool DemandNotMet_ShouldShowInternal(TownInfoFilters.Items_DemandNotMet self, TownInfoRuntimeData.ItemData a_data) =>
            a_data.Demand.Value > a_data.Stock.Value;

        [Restores(TIF + "/Townies_NoPermission", "ShouldShowInternal")]
        public static bool NoPermission_ShouldShowInternal(TownInfoFilters.Townies_NoPermission self, TownInfoRuntimeData.TownieData a_data) {
            if (!PermissionsModule.Component.Components.TryGet(a_data.Id, out PermissionsModule.Component component)) return false;
            self.CacheCategory(ref TownInfoFilters.Townies_NoPermission.__f_Category(self));
            return !component.HasPermission(TownInfoFilters.Townies_NoPermission.__f_Category(self));
        }

        [Restores(TIF + "/Townies_NoHome", "get_Label")]
        public static LocalizedString NoHome_get_Label(TownInfoFilters.Townies_NoHome self) => new LocalizedString("TownInfo/Filters/NoHome");

        [Restores(TIF + "/Townies_NoHome", "CacheCategory")]
        public static void NoHome_CacheCategory(TownInfoFilters.Townies_NoHome self, ref PermissionsCategory a_category) {
            if (a_category == null) a_category = GlobalVariableManager.Get<GlobalVars_Permissions>().HomeCategory;
        }

        [Restores(TIF + "/Townies_NoJob", "get_Label")]
        public static LocalizedString NoJob_get_Label(TownInfoFilters.Townies_NoJob self) => new LocalizedString("TownInfo/Filters/NoJob");

        [Restores(TIF + "/Townies_NoJob", "CacheCategory")]
        public static void NoJob_CacheCategory(TownInfoFilters.Townies_NoJob self, ref PermissionsCategory a_category) {
            if (a_category == null) a_category = GlobalVariableManager.Get<GlobalVars_Permissions>().WorkCategory;
        }

        [Restores(TIF + "/ISlotOwner_HasEmptySlots", "ShouldShowInternal")]
        public static bool EmptySlots_ShouldShowInternal(TownInfoFilters.ISlotOwner_HasEmptySlots self, TownInfoRuntimeData.ActorData a_data) {
            if (a_data is UIV_SlotStatusWidget.ISlotOwner slotOwner) {
                if (!OwnerModule.Component.Components.TryGet(slotOwner.OwnerRootId, out OwnerModule.Component owner)) return false;
                if (self.HasEmptySlot(owner.ActorId, ref owner)) return true;
            }
            if (a_data is TownInfoRuntimeData.FitoutData fitout
                && InventoryModuleBase<Recipe>.Components.TryGet(fitout.RecipeId, out InventoryModuleBase<Recipe>.Component inventory)
                && self.HasEmptySlot(fitout.RecipeId, ref inventory)) return true;
            return false;
        }

        [Restores(TIF + "/ISlotOwner_HasEmptySlots", "HasEmptySlot")]
        public static bool EmptySlots_HasEmptySlot<T>(TownInfoFilters.ISlotOwner_HasEmptySlots self, int a_sourceActor, ref T a_managed) where T : IManaged {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_sourceActor, out Actor _)) return false;
            if (!a_managed.CanManage) return false;
            foreach (int guid in a_managed.AllSlotGuids) {
                if (a_managed.IsSlotLocked(guid)) continue;
                if (a_managed.IsSlotManaged(guid)) continue;
                return true;
            }
            return false;
        }
    }
}
