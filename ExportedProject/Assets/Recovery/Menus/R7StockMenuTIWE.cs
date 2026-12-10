using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Alerts.AlertTypes;
using Core.Calendar;
using Core.Localization;
using Core.Managers;
using Core.Recipes;
using Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.Elements;
using UnityEngine;

namespace GGT.Recovery.Menus
{
    // Native: TIWE_AlertHistory.txt (objdis 0x1806ec7a0..), TIWE_Owner.txt (0x1806ecb40..), TIWE_Recipe.txt (0x1806ed1c0..).
    // LocalizedTextComponent.Set(text, ELocalPlayerId.None) is inlined natively everywhere it is called here.
    public static class R7StockMenuTIWE
    {
        const string AH = "Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.Elements.TIWE_AlertHistory";
        const string OW = "Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.Elements.TIWE_Owner";
        const string RC = "Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.Elements.TIWE_Recipe";

        // ================================================================ TIWE_AlertHistory

        [Restores(AH, "Set")]
        public static void AH_Set(TIWE_AlertHistory self, AlertEvent a_event)
        {
            self.m_label.Set(a_event.AlertText);
            self.m_time = a_event.DisplayTime;
            self.RefreshTime();
        }

        [Restores(AH, "DoUpdateInternal")]
        public static void AH_DoUpdateInternal(TIWE_AlertHistory self, float a_deltaTime)
        {
            if (self.IsActive()) self.RefreshTime();
        }

        [Restores(AH, "RefreshTime")]
        public static void AH_RefreshTime(TIWE_AlertHistory self)
        {
            CalendarTime now = SingletonManager<CalendarManager>.Instance.m_time;
            string minutes = LocalizationUtils.FormatMinutes(now.DiffInMinutes(self.m_time));
            self.m_timeString.SetParameter("VALUE", minutes);
            self.m_timeLabel.Set(self.m_timeString);
        }

        [Restores(AH, ".ctor")]
        public static void AH_Ctor(TIWE_AlertHistory self) { }

        // ================================================================ TIWE_Owner

        [Restores(OW, "Set")]
        public static void OW_Set(TIWE_Owner self, int a_actorId, int a_slotGUID)
        {
            if (!OwnerModule.Component.Components.TryGet(a_actorId, out OwnerModule.Component owner))
            {
                self.m_title.Clear();
                self.SetActiveContainer(null);
                return;
            }
            OwnerModule.OwnerSlot slot = owner.Source.GetSlot(a_slotGUID);
            self.m_title.Set(slot.Definition.Value.Category.Title);
            if (owner.IsSlotLocked(a_slotGUID))
            {
                self.SetActiveContainer(self.m_lockedContainer);
                return;
            }
            Dictionary<int, int> managed = OwnerModule.Component.__f_m_managedSlots(ref owner);
            if (managed == null || !managed.TryGetValue(a_slotGUID, out int npc) || npc <= 0)
            {
                self.SetActiveContainer(self.m_freeContainer);
                return;
            }
            self.m_npcIcon.Load(IconModule.GetIconOrElse(npc, null));
            self.m_npcName.Set(ActorUtils.GetActorName(npc, false));
            self.SetActiveContainer(self.m_filledContainer);
        }

        [Restores(OW, "SetActiveContainer")]
        public static void OW_SetActiveContainer(TIWE_Owner self, GameObject a_gameObject)
        {
            self.m_lockedContainer.SetActive(self.m_lockedContainer == a_gameObject);
            self.m_freeContainer.SetActive(self.m_freeContainer == a_gameObject);
            self.m_filledContainer.SetActive(self.m_filledContainer == a_gameObject);
        }

        [Restores(OW, ".ctor")]
        public static void OW_Ctor(TIWE_Owner self) { }

        // ================================================================ TIWE_Recipe

        [Restores(RC, "SetEmpty")]
        public static void RC_SetEmpty(TIWE_Recipe self)
        {
            self.m_filledContainer.SetActive(false);
            self.m_emptyContainer.SetActive(true);
            self.m_recipeTitle.Set(self.m_recipeSlotTitle);
        }

        [Restores(RC, "Set")]
        public static void RC_Set(TIWE_Recipe self, Recipe a_recipe)
        {
            self.m_filledContainer.SetActive(true);
            self.m_emptyContainer.SetActive(false);
            self.m_recipeTitle.Set(a_recipe.m_displayName);
            self.m_formula.Bind(a_recipe);
        }

        // UIVisualBase.OnReturnToPoolInternal and UIV_AssetBind.Clear are inlined natively.
        [Restores(RC, "OnReturnToPoolInternal")]
        public static void RC_OnReturnToPoolInternal(TIWE_Recipe self)
        {
            self.__base_OnReturnToPoolInternal();
            self.m_formula.Clear();
        }

        [Restores(RC, ".ctor")]
        public static void RC_Ctor(TIWE_Recipe self) { }
    }
}
