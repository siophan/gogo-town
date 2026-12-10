using Core.Actors.Treasure;
using Core.Data;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC;
using Core.Recipes;
using Core.RuntimeData;
using Core.UI.Hover;

namespace GGT.Recovery.States
{
    public static class RestoredPhoneCollectionHoverCodex
    {
        const string Owner = "Core.UI.Hover.UIV_HoverInfo_Collections";

        [Restores(Owner, "ClearVisual")]
        public static void Clear(UIV_HoverInfo_Collections self)
        {
            self.m_divider.SetActive(false);
            self.m_rarityContainer.SetActive(false);
            self.m_treasureBar.Deactivate(true);
            self.m_recipeFormula.Deactivate(true);
            self.m_subHeading1.gameObject.SetActive(false);
            self.m_subHeading2.gameObject.SetActive(false);
            self.m_subHeading3.gameObject.SetActive(false);
            foreach (var request in self.m_npcRequests) request.Deactivate(true);
        }

        [Restores(Owner, "SetTargetInternal")]
        public static void Display(UIV_HoverInfo_Collections self)
        {
            self.ClearVisual();
            var cell = self.m_targetVisual;
            if (!cell.IsDiscovered)
            {
                self.m_title.Set(self.m_unknownString);
                return;
            }

            var data = cell.m_discoverable;
            self.m_title.Set(data.GetDisplayName());
            if (data is Recipe recipe) self.DisplayRecipe(recipe);
            else if (data is TreasureActorType treasure) self.DisplayTreasure(treasure);
            else if (data is NPCDefSO npc) self.DisplayNPC(npc);
            else return;
            self.m_divider.SetActive(true);
        }

        [Restores(Owner, "DisplayRecipe")]
        public static void RecipeInfo(UIV_HoverInfo_Collections self, Recipe recipe)
        {
            self.m_recipeFormula.Bind(recipe);
            self.m_recipeFormula.Activate(false);
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetData<RecipeCacheRuntimeData>(out var cache)
                || !RecipeCacheRuntimeData.__f_m_recipeLocation(cache).TryGetValue(recipe, out var prop)) return;
            var usage = self.m_recipeUsageString;
            usage.SetParameter("PROP", prop.m_displayName);
            self.m_subHeading1.Set(usage);
            self.m_subHeading1.gameObject.SetActive(true);
        }

        [Restores(Owner, "DisplayNPC")]
        public static void NPCInfo(UIV_HoverInfo_Collections self, NPCDefSO npc)
        {
            if ((int)npc.m_npcType != 1) return;
            bool joined = NPCUtils.HasJoinedTown(npc, out _);
            self.m_subHeading1.Set(joined ? self.m_npcResidentString : self.m_npcPendingString);
            self.m_subHeading1.gameObject.SetActive(true);
            foreach (var visual in self.m_npcRequests) visual.Deactivate(true);
            if (joined) return;

            var request = npc.m_joinRequest;
            for (int i = 0; i < request.Requests.Length; i++)
            {
                if (i >= self.m_npcRequests.Count) continue;
                self.m_npcRequests[i].Set(-1, request, request.Requests[i]);
                self.m_npcRequests[i].Activate(true);
            }
        }

        [Restores(Owner, "DisplayTreasure")]
        public static void TreasureInfo(UIV_HoverInfo_Collections self, TreasureActorType treasure)
        {
            var (quantity, onDisplay, variableValue) = TreasureInventory.GetDisplayQuantities(treasure);
            self.m_treasureQuantityString.SetParameter("QUANTITY", LocalizationUtils.FormatNumber(quantity));
            self.m_subHeading1.Set(self.m_treasureQuantityString);
            self.m_subHeading1.gameObject.SetActive(true);
            self.m_treasureDisplayString.SetParameter("QUANTITY", LocalizationUtils.FormatNumber(onDisplay));
            self.m_subHeading2.Set(self.m_treasureDisplayString);
            self.m_subHeading2.gameObject.SetActive(true);
            if (treasure.HasModule<TreasureVariableRangeModule>(out var range))
            {
                var variable = range.GetVariableType();
                self.m_treasureBar.Activate(true);
                self.m_treasureBar.Set(range.Range, variableValue, range.CutoffForBestValue, variable.PresentationString);
            }

            var rarity = GlobalVariableManager.Get<GlobalVars_Treasures>().GetDef(treasure.Rarity);
            self.m_rarityLabel.Set(rarity.DisplayName);
            self.m_rarityTint.color = rarity.Colour;
            self.m_rarityContainer.SetActive(true);
        }
    }
}
