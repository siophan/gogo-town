using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Types;
using Core.Audio;
using Core.Commands;
using Core.GameData;
using Core.GameData.Data;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.ImportExport;
using Core.ImportExport.UI;
using Core.Localization;
using Core.Networking;
using Core.UI.Visuals;
using Core.UISelection;
using Core.Utils;
using UnityEngine;
using ImportItem = Core.ImportExport.ImportCatalogueSO.ImportItem;
using IData = Core.ImportExport.UI.UIVisual_ImportCategoriesBase<Core.ImportExport.ImportCatalogueSO.ImportItem, Core.ImportExport.UI.UIVisual_ImportCategoryItem>.IData;

namespace GGT.Recovery.Menus
{
    // Native: UIMenu_PhoneApp_Import.txt. m_activeContainer +232, m_noBuildingContainer +240, m_importCategories +248,
    // m_itemInventory +256, m_ticketLabel +264, m_inspect +272, m_categorySelectableContainer +280,
    // m_itemSelectableContainer +288, m_onPurchaseSound +296, m_mascot +304, m_hasMadePurchase +312,
    // m_categorySelectableGroup +320, m_itemSelectableGroup +328.
    // UIV_Group: m_visuals +176, OnItemSubmitted +248, OnItemSelected +256, ActiveSource +264.
    public static class R10ImpExUIImportApp
    {
        const string App = "Core.ImportExport.UI.UIMenu_PhoneApp_Import";

        [Restores(App, "TryBack")]
        public static bool TryBack(UIMenu_PhoneApp_Import self)
        {
            if (self.m_inspect.IsActive())
                self.m_inspect.Deactivate(true);
            else if (!self.m_itemSelectableGroup.IsActive)
                return true;
            self.m_categorySelectableGroup.ResumeSelection();
            return false;
        }

        [Restores(App, "CreateInternal")]
        public static void CreateInternal(UIMenu_PhoneApp_Import self)
        {
            self.__base_CreateInternal();
            self.m_itemInventory.OnItemSubmitted.AddListener(self.INPUT_OnItemSubmitted);
            self.m_itemInventory.OnItemSelected.AddListener(self.INPUT_OnItemSelected);
            self.m_importCategories.OnItemSubmitted.AddListener(self.INPUT_OnCategorySubmitted);
            self.m_categorySelectableGroup = new UISelectionGroup<UIVisual_ImportCategoryItem>(
                self.OwnerPlayerId, self.m_categorySelectableContainer, false, null);
            self.m_itemSelectableGroup = new UISelectionGroup<UIVisual_ImportItem>(
                self.OwnerPlayerId, self.m_itemSelectableContainer, false, null);
        }

        [Restores(App, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIMenu_PhoneApp_Import self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.m_importCategories.Clear(true);
            self.m_categorySelectableGroup.PrevSelectedObject = null;
            self.m_itemInventory.Clear(true);
            self.m_itemSelectableGroup.PrevSelectedObject = null;
            if (self.m_hasMadePurchase)
            {
                CMD_Import_TrySpawnDrone.Run(self.OwnerActorId);
                self.m_hasMadePurchase = false;
            }
        }

        [Restores(App, "OnFocusSetInternal")]
        public static void OnFocusSetInternal(UIMenu_PhoneApp_Import self)
        {
            if (ImportExportSystem.HasBuilding(ImportExportModule.EImportExportType.Import))
                self.m_categorySelectableGroup.ResumeSelection();
        }

        [Restores(App, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_PhoneApp_Import self)
        {
            self.__base_RegisterEventsInternal();
            if (!ImportExportSystem.HasBuilding(ImportExportModule.EImportExportType.Import)) return;
            self.m_categorySelectableGroup.RegisterEvents(true);
            self.m_itemSelectableGroup.RegisterEvents(true);
            GameEventManager.Instance.AddEventListener<GameEventCollection_Trigger, GameEvent_Trigger>(
                "IMPORTEXPORTUPDATED", new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.EVENT_OnCatalogueUpdated));
            ActorManager.Instance.m_components.Events.AddEventListener<PlayerActorType.Component>(
                self.OwnerActorId, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPermissionsChanged));
            if (GameDataManager.Instance.TryGetData<GameData_Coins>(out GameData_Coins coins))
                coins.OnChanged.AddListener(self.EVENT_OnCoinsChanged);
        }

        [Restores(App, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_PhoneApp_Import self)
        {
            self.__base_DeregisterEventsInternal();
            if (!ImportExportSystem.HasBuilding(ImportExportModule.EImportExportType.Import)) return;
            self.m_categorySelectableGroup.DeregisterEvents();
            self.m_itemSelectableGroup.DeregisterEvents();
            GameEventManager.Instance.RemoveEventListener<GameEventCollection_Trigger, GameEvent_Trigger>(
                "IMPORTEXPORTUPDATED", new GameEventManager.EventGroup<GameEvent_Trigger>.Delegate(self.EVENT_OnCatalogueUpdated));
            ActorManager.Instance.m_components.Events.RemoveEventListener<PlayerActorType.Component>(
                self.OwnerActorId, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPermissionsChanged));
            if (GameDataManager.Instance.TryGetData<GameData_Coins>(out GameData_Coins coins))
                coins.OnChanged.RemoveListener(self.EVENT_OnCoinsChanged); // approx: inlined CallbackBase.RemoveListener
        }

        [Restores(App, "EVENT_OnPermissionsChanged")]
        public static void EVENT_OnPermissionsChanged(UIMenu_PhoneApp_Import self, int a_actorId)
        {
            self.m_importCategories.Refresh();
            foreach (UIVisual_ImportItem visual in self.m_itemInventory.m_visuals)
                visual.Refresh();
        }

        [Restores(App, "EVENT_OnCatalogueUpdated")]
        public static void EVENT_OnCatalogueUpdated(UIMenu_PhoneApp_Import self, UID a_eventid, GameEvent_Trigger a_a_data)
        {
            // native reads GameDataManager.Instance.m_importExport into an unused local (null check on the instance only)
            ImportExportSO.Instance unused = GameDataManager.Instance.m_importExport;
            self.m_importCategories.Refresh();
            foreach (UIVisual_ImportItem visual in self.m_itemInventory.m_visuals)
                visual.Refresh();
        }

        [Restores(App, "EVENT_OnCoinsChanged")]
        public static void EVENT_OnCoinsChanged(UIMenu_PhoneApp_Import self, int a_arg1, int a_arg2)
        {
            self.UpdateTicketLabel();
            foreach (UIVisual_ImportItem visual in self.m_itemInventory.m_visuals)
                visual.Refresh();
            if (self.m_inspect.IsActive())
                self.m_inspect.Refresh();
        }

        [Restores(App, "INPUT_OnItemSelected")]
        public static void INPUT_OnItemSelected(UIMenu_PhoneApp_Import self, UIVisual_ImportItem a_visual, ImportItem a_data)
        {
            self.m_importCategories.Refresh(a_visual.m_source);
        }

        [Restores(App, "INPUT_OnCategorySubmitted")]
        public static void INPUT_OnCategorySubmitted(UIMenu_PhoneApp_Import self, UIVisual_ImportCategoryItem a_visual, IData a_categoryData)
        {
            if (self.m_itemInventory.ActiveSource != null)
            {
                UIVisual_ImportCategoryItem previous = self.m_importCategories.GetVisual(self.m_itemInventory.ActiveSource);
                if (previous == a_visual)
                {
                    self.m_itemSelectableGroup.ResumeSelection();
                    return;
                }
                if (previous != null)
                {
                    // inlined UIV_ButtonWrapper.Toggle(false)
                    previous.m_toggled = false;
                    previous.RefreshToggleState();
                }
            }
            if (!self.m_importCategories.m_importData.TryGetValue(a_categoryData, out List<ImportItem> items))
            {
                self.m_itemInventory.Clear(true);
                return;
            }
            // inlined UIV_ButtonWrapper.Toggle(true)
            a_visual.m_toggled = true;
            a_visual.RefreshToggleState();
            self.m_itemInventory.Set(a_categoryData, items);
            self.m_itemSelectableGroup.PrevSelectedObject = null;
            self.m_itemSelectableGroup.ResumeSelection();
        }

        [Restores(App, "INPUT_OnItemSubmitted")]
        public static void INPUT_OnItemSubmitted(UIMenu_PhoneApp_Import self, UIVisual_ImportItem a_visual, ImportItem a_data)
        {
            if (!GameDataManager.Instance.m_importExport.CanPurchase(a_data)) return;
            if (!PlayerPermissionSO.HasPermission(self.OwnerActorId, PlayerPermissionSO.EMPPermission.Purchase_Import)) return;
            CMD_Import_Purchase.Run(self.OwnerActorId, a_data);
            AudioManager.Instance.PlaySoundGlobal(self.m_onPurchaseSound, true, false);
            a_visual.OnSuccessfulPurchase();
            // inlined UIC_ImportMascot.OnSuccessfulPurchase
            UIC_ImportMascot mascot = self.m_mascot;
            if (mascot.m_purchaseSpeechStrings != null && mascot.m_purchaseSpeechStrings.Count != 0
                && mascot.m_droneState == UIC_ImportMascot.FSM_DroneState.IDLE)
            {
                mascot.m_stateTimer = 0f;
                mascot.m_speechTransition.TransitionOut(0f, 0f);
                mascot.AddSpeech(mascot.m_purchaseSpeechStrings, mascot.m_purchaseSpeechShuffles, ref mascot.m_purchaseSpeechIdx);
            }
            self.m_hasMadePurchase = true;
        }

        [Restores(App, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_PhoneApp_Import self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            if (ImportExportSystem.HasBuilding(ImportExportModule.EImportExportType.Import))
            {
                self.m_activeContainer.SetActive(true);
                self.m_noBuildingContainer.SetActive(false);
                self.m_importCategories.BuildCategories();
                self.UpdateTicketLabel();
                return;
            }
            self.m_activeContainer.SetActive(false);
            self.m_noBuildingContainer.SetActive(true);
        }

        [Restores(App, "UpdateTicketLabel")]
        public static void UpdateTicketLabel(UIMenu_PhoneApp_Import self)
        {
            int amount = 0;
            if (GameDataManager.Instance.TryGetData<GameData_Coins>(out GameData_Coins coins))
                amount = GameData_Currency.__f_m_amount(coins);
            self.m_ticketLabel.text = LocalizationUtils.FormatNumber(amount);
        }

        [Restores(App, "CloseInspect")]
        public static void CloseInspect(UIMenu_PhoneApp_Import self)
        {
            self.m_inspect.Deactivate(true);
            self.m_categorySelectableGroup.ResumeSelection();
        }
    }
}
