// Round 10 (menusmisc): UIMenu_PauseMP (quit / unstuck) and UIV_StockItemDisplay.PopulateVisual restored from native code.
using Core.Actors.Types;
using Core.GameData.Data;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Player;
using Core.Recipes;
using Core.Sim.Systems.Emergency;
using Core.Stock;
using Core.UI;
using Core.UI.Menus.Pause;
using Core.UI.Menus.StockItems;
using Core.UI.Visuals.Buttons;
using Core.Utils;

namespace GGT.Recovery.Menus
{
    public static class R10MenusMiscPauseStock
    {
        const string TPause = "Core.UI.Menus.Pause.UIMenu_PauseMP";

        // Inlined UIStack.Close(menu).
        static void CloseSelf(UIMenu_PauseMP self)
        {
            UIStack stack = self.Stack;
            stack.CloseMenuInternal(stack.GetLayer(self.m_layer), self);
            stack.RecalculateVisibility();
            stack.m_closedThisFrame = true;
        }

        [Restores(TPause, "EVENT_OnQuit")]
        public static void EVENT_OnQuit(UIMenu_PauseMP self, UIV_ButtonWrapper a_uivButtonWrapper)
        {
            CloseSelf(self);
            SingletonManager<PlayerManager>.Instance.TryRemovePlayer(self.OwnerActorId, true);
        }

        [Restores(TPause, "EVENT_Unstuck")]
        public static void EVENT_Unstuck(UIMenu_PauseMP self, UIV_ButtonWrapper a_uivButtonWrapper)
        {
            EmergencyExitSystem.TryUnstuck(self.OwnerActorId);
            CloseSelf(self);
        }

        [Restores("Core.UI.Menus.StockItems.UIV_StockItemDisplay", "PopulateVisual")]
        public static void PopulateVisual(UIV_StockItemDisplay self)
        {
            LocalizedString text = default;
            self.m_label.Set(self.m_stockItem.Item.GetName(), ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
            self.m_spriteIcon.Load(self.m_stockItem.Item.GetIcon());
            if (self.m_stockItem.Item.Produce is Recipe recipe)
            {
                PropActorType prop = RecipeHelper.GetPropThatUses(recipe);
                self.m_recipeText.SetParameter("BUILDING", prop.m_displayName);
                text = self.m_recipeText;
                self.m_recipeFormulaContainer.SetActive(true);
                self.m_recipeFormula.Bind(recipe);
            }
            else
            {
                self.m_recipeFormulaContainer.SetActive(false);
                LocalizedString category = self.m_stockItem.Item.GetCategory();
                if (self.m_stockItem.Item.Quantity == -1)
                {
                    text = category;
                }
                else
                {
                    text = new LocalizedString("UI/ImportApp/ImportItemTitle");
                    if (category.GUID.IsValid()) // approx: inlined LocalizedString.GUID + UID.IsValid
                    {
                        text.SetParameter("QUANTITY", self.m_stockItem.Item.Quantity);
                        text.SetParameter("NAME", category);
                    }
                    else
                    {
                        text.SetParameter("NAME", self.m_stockItem.Item.Quantity);
                        text.SetParameter("QUANTITY", "");
                    }
                }
            }
            self.m_quantityLabel.Set(text, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
            IDiscoverable discoverable = self.m_stockItem.Item.Produce as IDiscoverable;
            int have = discoverable == null ? 0 : IDiscoverable.GetNumDiscovered(discoverable);
            self.m_haveLabel.text = LocalizationUtils.FormatNumber(have);
            self.m_haveContainer.SetActive(have >= 0);
        }
    }
}
