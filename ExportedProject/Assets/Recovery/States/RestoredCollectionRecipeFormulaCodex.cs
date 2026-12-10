using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.UI.Menus.Cards;
using GGT.Recovery.UI;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredCollectionRecipeFormulaCodex
    {
        const string Formula = "Core.UI.Menus.Cards.UIV_RecipeFormula";

        [Restores(Formula, ".ctor")]
        public static void Construct(UIV_RecipeFormula self)
        {
            self.m_items = new List<UIV_RecipeFormulaItem>();
            self.m_plusPool = new List<GameObject>();
            self.m_plusList = new List<GameObject>();
        }

        [Restores(Formula, "CreateInternal")]
        public static void Create(UIV_RecipeFormula self)
        {
            RestoredUIVisualBase.CreateInternal(self);
            if (self.m_created) return;
            self.ReturnPlus(self.m_plus);
            self.m_created = true;
        }

        [Restores(Formula, "AddBinds")]
        public static void Add(UIV_RecipeFormula self) => self.BuildFormula();

        [Restores(Formula, "RemoveBinds")]
        public static void Remove(UIV_RecipeFormula self) => self.ReturnAll();

        [Restores(Formula, "ReturnAll")]
        public static void Return(UIV_RecipeFormula self)
        {
            self.m_parent.ReturnAllChildren(self.m_formulaItemPrefab, ref self.m_items);
            for (int i = self.m_plusList.Count - 1; i >= 0; i--) self.ReturnPlus(self.m_plusList[i]);
        }

        [Restores(Formula, "ReturnPlus")]
        public static void ReturnPlus(UIV_RecipeFormula self, GameObject plus)
        {
            self.m_plusPool.Add(plus);
            self.m_plusList.Remove(plus);
            plus.SetActive(false);
        }

        [Restores(Formula, "GetPlus")]
        public static GameObject GetPlus(UIV_RecipeFormula self)
        {
            GameObject plus;
            if (self.m_plusPool.Count == 0) plus = Object.Instantiate(self.m_plus, self.m_formulaContainer);
            else
            {
                plus = self.m_plusPool[0];
                self.m_plusPool.RemoveAt(0);
            }
            plus.SetActive(true);
            self.m_plusList.Add(plus);
            return plus;
        }

        [Restores(Formula, "BuildFormula")]
        public static void Build(UIV_RecipeFormula self)
        {
            self.ReturnAll();
            var recipe = self.BindTarget;
            for (int i = 0; i < recipe.m_inputs.Length; i++)
            {
                var input = recipe.m_inputs[i];
                var visual = self.m_parent.CreatePooledChild(self.m_formulaItemPrefab, self.m_formulaContainer);
                self.m_items.Add(visual);
                visual.Set(input.Item, input.Quantity);
                visual.transform.SetAsLastSibling();
                var separator = i < recipe.m_inputs.Length - 1 ? self.GetPlus() : self.m_equals;
                separator.transform.SetAsLastSibling();
            }

            var output = self.m_parent.CreatePooledChild(self.m_formulaItemPrefab, self.m_formulaContainer);
            output.Set(recipe.m_output, recipe.m_quantity);
            output.transform.SetAsLastSibling();
            self.m_items.Add(output);
        }

        [Restores("Core.UI.Menus.Cards.UIV_RecipeFormulaItem", "Set")]
        public static void SetItem(UIV_RecipeFormulaItem self, ActorType ingredient, int quantity)
        {
            self.m_image.Load(IconModule.GetIcon(ingredient));
            self.m_tallyContainer.SetActive(quantity > 1);
            if (quantity > 1) self.m_tally.text = quantity.ToString();
        }
    }
}
