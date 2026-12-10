// Round 10 (menusmisc): Core.UI.Menus.ActorDisposal.* restored from native code.
using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Treasure;
using Core.Commands;
using Core.Common;
using Core.Data;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.UI;
using Core.UI.Menus.ActorDisposal;
using Core.UI.Visuals;
using Core.UI.Visuals.Buttons;
using Core.Utils;
using Core.Sim.Systems;
using Core.UI.Menus.Dialogue;
using UnityEngine;
using UnityEngine.InputSystem;
using ActorData = Core.UI.Menus.ActorDisposal.UIMenu_ActorDisposal.ActorData;
using EMode = Core.UI.Menus.ActorDisposal.UIMenu_ActorDisposal.EMode;

namespace GGT.Recovery.Menus
{
    public static class R10MenusMiscActorDisposal
    {
        const string T = "Core.UI.Menus.ActorDisposal.UIMenu_ActorDisposal";
        const string TItem = "Core.UI.Menus.ActorDisposal.UIV_ActorDisposalItem";
        const string TTable = "Core.UI.Menus.ActorDisposal.UIV_ActorDisposalTable";
        const string THover = "Core.UI.Menus.ActorDisposal.UIV_HoverInfo_ActorDisposal";

        // ------------------------------------------------------------------ UIMenu_ActorDisposal

        [Restores(T, ".ctor")]
        public static void Ctor(UIMenu_ActorDisposal self)
        {
            self.m_actorCache = new List<ActorData>();
            Core.UI.Menus.UIMenu_ActorBind.__bf_BindTarget(self) = -1;
        }

        [Restores(T, ".cctor")]
        public static void Cctor()
        {
            UIMenu_ActorDisposal.s_actorDataPool = new UnityEngine.Rendering.ObjectPool<ActorData>(UIMenu_ActorDisposal.Pool_OnGet, UIMenu_ActorDisposal.Pool_OnRelease, true);
            // <>c.<.cctor>b__48_0
            UIMenu_ActorDisposal.CompareActorData = (ActorData a_x, ActorData a_y) => Sorting.Compare_ActorTypeName(a_x.Target, a_y.Target);
        }

        [Restores(T, "Pool_OnRelease")]
        public static void Pool_OnRelease(ActorData a_data)
        {
            a_data.Target = null;
            a_data.Toggled = false;
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_ActorDisposal self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.m_confirmPopup.SetActive(false);
            self.m_menuContainer.SetActive(false);
            self.m_mode = EMode.Intro;
            if (self.m_disposalSource == null)
                return;
            DialogueSystem.SetCameraTarget(self.OwnerActorId, self.BindTarget);
            self.m_dialogue.ShowDialogue(self.m_disposalSource.GreetingStrings, self.BindTarget);
        }

        [Restores(T, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIMenu_ActorDisposal self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            DialogueSystem.PopCamera(self.OwnerActorId);
            self.m_disposalSource = null;
            self.m_mode = EMode.Intro;
            self.m_hoverInfo.Clear();
        }

        [Restores(T, "INPUT_OnCancel")]
        public static bool INPUT_OnCancel(UIMenu_ActorDisposal self, InputAction.CallbackContext a_obj)
        {
            if (self.m_mode == EMode.Confirm)
            {
                self.OnConfirmPrompt(false); // approx: inlined OnConfirmPrompt(false)
                return false;
            }
            if (self.m_mode == EMode.Selection)
                return self.TryClose();
            return false;
        }

        // Inlined InputAction lookup: OwnerPlayer.PlayerInput.actions.FindAction(prompt action id).
        static InputAction CommitAction(UIMenu_ActorDisposal self)
        {
            InputActionAsset actions = self.OwnerPlayer.PlayerInput.actions;
            return actions.FindAction(self.m_commitPrompt.m_actionReference.action.id);
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_ActorDisposal self)
        {
            self.__base_RegisterEventsInternal();
            self.m_table.OnHover.AddListener(self.EVENT_OnTableHover);
            self.m_table.OnSubmit.AddListener(self.EVENT_OnTableSubmit);
            self.m_commitPrompt.OnTriggered.AddListener(self.EVENT_OnCommit);
            self.m_commitButton.OnSubmitted.AddListener(self.EVENT_OnCommit);
            self.m_dialogue.OnDialogueComplete.AddListener(self.EVENT_OnDialogueComplete);
            self.m_confirmPopup_Confirm.OnSubmitted.AddListener(self.EVENT_Confirm_OnConfirm);
            self.m_confirmPopup_Cancel.OnSubmitted.AddListener(self.EVENT_Confirm_OnCancel);
            CommitAction(self).Enable();
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_ActorDisposal self)
        {
            self.__base_DeregisterEventsInternal();
            // native inlines CallbackBase.RemoveListener (m_listeners?.Remove)
            self.m_table.OnHover.RemoveListener(self.EVENT_OnTableHover);
            self.m_table.OnSubmit.RemoveListener(self.EVENT_OnTableSubmit);
            self.m_commitPrompt.OnTriggered.RemoveListener(self.EVENT_OnCommit);
            self.m_commitButton.OnSubmitted.RemoveListener(self.EVENT_OnCommit);
            self.m_dialogue.OnDialogueComplete.RemoveListener(self.EVENT_OnDialogueComplete);
            self.m_confirmPopup_Confirm.OnSubmitted.RemoveListener(self.EVENT_Confirm_OnConfirm);
            self.m_confirmPopup_Cancel.OnSubmitted.RemoveListener(self.EVENT_Confirm_OnCancel);
            CommitAction(self).Disable();
        }

        [Restores(T, "AddBinds")]
        public static void AddBinds(UIMenu_ActorDisposal self)
        {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.BindTarget, out Actor actor))
                return;
            ActorDisposalModule module = actor.ActorType.GetModule<ActorDisposalModule>();
            if (module == null)
                return;
            self.m_disposalSource = module;
            self.PopulateTable();
        }

        [Restores(T, "RemoveBinds")]
        public static void RemoveBinds(UIMenu_ActorDisposal self)
        {
            self.m_actorCache.Clear();
        }

        [Restores(T, "EVENT_OnDialogueComplete")]
        public static void EVENT_OnDialogueComplete(UIMenu_ActorDisposal self)
        {
            if (self.m_mode == EMode.Intro)
            {
                self.m_menuContainer.SetActive(true);
                self.ResumeSelection();
            }
            else if (self.m_mode == EMode.Dispose)
            {
                self.DoDispose();
            }
        }

        [Restores(T, "EVENT_OnCommit")]
        public static void EVENT_OnCommit(UIMenu_ActorDisposal self, UIV_ContextPrompt a_obj)
        {
            self.TryDispose();
        }

        [Restores(T, "EVENT_OnCommit")]
        public static void EVENT_OnCommit(UIMenu_ActorDisposal self, UIV_ButtonWrapper a_obj)
        {
            self.TryDispose();
        }

        [Restores(T, "EVENT_OnTableSubmit")]
        public static void EVENT_OnTableSubmit(UIMenu_ActorDisposal self, UIV_ActorDisposalItem a_arg1, ActorData a_arg2)
        {
            self.RefreshTally();
        }

        [Restores(T, "EVENT_OnTableHover")]
        public static void EVENT_OnTableHover(UIMenu_ActorDisposal self, UIV_ActorDisposalItem a_arg1, ActorData a_arg2, bool a_isHover)
        {
            if (a_isHover)
                self.m_hoverInfo.SetTarget(a_arg1, false);
            else
                self.m_hoverInfo.TryClear(a_arg1);
        }

        [Restores(T, "TryDispose")]
        public static void TryDispose(UIMenu_ActorDisposal self)
        {
            if (self.m_mode != EMode.Selection)
                return;
            if (self.m_actorCache.Count == 0)
                return;
            self.m_mode = EMode.Confirm;
            self.m_table.EnableSelection(false); // approx: inlined EnableSelection
            // inlined DisplayConfirmPrompt
            self.m_confirmPopup.SetActive(true);
            self.m_confirmPopup_Cancel.Select(true);
        }

        [Restores(T, "OnConfirmPrompt")]
        public static void OnConfirmPrompt(UIMenu_ActorDisposal self, bool a_confirm)
        {
            if (self.m_mode != EMode.Confirm)
                return;
            self.m_confirmPopup.SetActive(false);
            if (!a_confirm)
            {
                self.ResumeSelection();
                return;
            }
            self.m_mode = EMode.Dispose;
            self.m_menuContainer.SetActive(false);
            UIV_StandaloneDialogue dialogue = self.m_dialogue;
            LocalizedString[] lines = new LocalizedString[1];
            lines[0] = self.m_disposalSource.SuccessString;
            dialogue.ShowDialogue(lines, self.BindTarget);
        }

        [Restores(T, "DoDispose")]
        public static void DoDispose(UIMenu_ActorDisposal self)
        {
            self.m_mode = EMode.Complete;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors))
            {
                foreach (ActorData data in self.m_actorCache)
                {
                    if (data.Toggled)
                        actors.Add(data.Target.Id);
                }
                CMD_DisposeActors.Run(self.OwnerActorId, self.BindTarget, actors);
                self.OwnerPlayer.m_uiStack.Close(self);
            }
        }

        [Restores(T, "DisplayConfirmPrompt")]
        public static void DisplayConfirmPrompt(UIMenu_ActorDisposal self)
        {
            self.m_confirmPopup.SetActive(true);
            self.m_confirmPopup_Cancel.Select(true);
        }

        [Restores(T, "EVENT_Confirm_OnConfirm")]
        public static void EVENT_Confirm_OnConfirm(UIMenu_ActorDisposal self, UIV_ButtonWrapper a_obj)
        {
            if (self.m_mode == EMode.Confirm && self.m_confirmPopup.activeSelf)
                self.OnConfirmPrompt(true);
        }

        [Restores(T, "EVENT_Confirm_OnCancel")]
        public static void EVENT_Confirm_OnCancel(UIMenu_ActorDisposal self, UIV_ButtonWrapper a_obj)
        {
            if (self.m_mode == EMode.Confirm && self.m_confirmPopup.activeSelf)
                self.OnConfirmPrompt(false); // approx: inlined OnConfirmPrompt(false)
        }

        [Restores(T, "ResumeSelection")]
        public static void ResumeSelection(UIMenu_ActorDisposal self)
        {
            self.m_table.EnableSelection(true); // approx: inlined EnableSelection
            if (self.m_table.Data.Count > 0)
                self.m_table.SelectItemAtIndex(0, true);
            self.m_mode = EMode.Selection;
        }

        [Restores(T, "ClearCache")]
        public static void ClearCache(UIMenu_ActorDisposal self)
        {
            foreach (ActorData data in self.m_actorCache)
                UIMenu_ActorDisposal.s_actorDataPool.Release(data);
            self.m_actorCache.Clear();
        }

        [Restores(T, "PopulateTable")]
        public static void PopulateTable(UIMenu_ActorDisposal self)
        {
            self.ClearCache();
            self.m_table.Clear(false);
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.BindTarget, out Actor actor))
                return;
            ActorDisposalModule module = actor.ActorType.GetModule<ActorDisposalModule>();
            if (module == null)
                return;
            using (ThreadSafeListPool<Actor>.Get(out List<Actor> actors))
            {
                module.GetItems(self.BindTarget, ref actors);
                foreach (Actor item in actors)
                {
                    ActorData data = UIMenu_ActorDisposal.s_actorDataPool.Get();
                    data.Target = item;
                    self.m_actorCache.Add(data);
                }
                self.m_actorCache.Sort(UIMenu_ActorDisposal.CompareActorData);
                self.m_table.SetData(self.m_actorCache);
                self.RefreshTally();
            }
        }

        [Restores(T, "RefreshTally")]
        public static void RefreshTally(UIMenu_ActorDisposal self)
        {
            int count = 0;
            foreach (ActorData data in self.m_actorCache)
            {
                if (data.Toggled)
                    count++;
            }
            if (count == 0)
            {
                self.m_noItemsContainer.SetActive(true);
                self.m_validItemsContainer.SetActive(false);
                return;
            }
            self.m_noItemsContainer.SetActive(false);
            self.m_validItemsContainer.SetActive(true);
            self.m_countString.SetParameter("VALUE", LocalizationUtils.FormatNumber(count));
            self.m_countLabel.Set(self.m_countString, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
        }

        // ------------------------------------------------------------------ UIV_ActorDisposalItem

        [Restores(TItem, "Set")]
        public static void Item_Set(UIV_ActorDisposalItem self, ActorData a_data)
        {
            self.m_target = a_data;
            self.Refresh();
            self.m_toggled = self.m_target.Toggled;
            self.RefreshToggleState();
        }

        [Restores(TItem, "INPUT_OnPreSubmitInternal")]
        public static void Item_INPUT_OnPreSubmitInternal(UIV_ActorDisposalItem self)
        {
            self.m_toggled = !self.m_toggled;
            self.RefreshToggleState();
            self.m_target.Toggled = self.m_toggled;
        }

        [Restores(TItem, "Refresh")]
        public static void Item_Refresh(UIV_ActorDisposalItem self)
        {
            Actor target = self.m_target.Target;
            self.m_image.Load(target != null ? IconModule.GetIcon(target.ActorType) : null);
            self.m_bestTreasureIcon.SetActive(false);
            Actor actor = self.m_target.Target;
            if (actor == null)
                return;
            if (!(actor.ActorType is TreasureActorType treasure))
                return;
            if (!TreasureVariableRangeModule.Component.Components.TryGet(self.m_target.Target.Id, out TreasureVariableRangeModule.Component rangeC))
                return;
            self.m_bestTreasureIcon.SetActive(TreasureInventory.HasMaxRange(treasure, rangeC.Source));
        }

        // ------------------------------------------------------------------ UIV_ActorDisposalTable

        [Restores(TTable, "PopulateItem")]
        public static void Table_PopulateItem(UIV_ActorDisposalTable self, UIV_ActorDisposalItem a_visual, ActorData a_data)
        {
            // native inlines UIV_ActorDisposalItem.Set
            a_visual.m_target = a_data;
            a_visual.Refresh();
            a_visual.m_toggled = a_visual.m_target.Toggled;
            a_visual.RefreshToggleState();
        }

        [Restores(TTable, "RefreshVisual")]
        public static void Table_RefreshVisual(UIV_ActorDisposalTable self, UIV_ActorDisposalItem a_visual)
        {
            a_visual.Refresh();
        }

        // ------------------------------------------------------------------ UIV_HoverInfo_ActorDisposal

        [Restores(THover, "ClearVisual")]
        public static void Hover_ClearVisual(UIV_HoverInfo_ActorDisposal self)
        {
            self.m_subTitle.gameObject.SetActive(false);
        }

        [Restores(THover, "SetTargetInternal")]
        public static void Hover_SetTargetInternal(UIV_HoverInfo_ActorDisposal self)
        {
            self.m_subTitle.gameObject.SetActive(false);
            Actor actor = self.m_targetVisual.m_target.Target;
            if (actor == null)
                return;
            LocalizedString name = ActorUtils.GetActorName(actor.Id, false);
            self.m_title.Set(name, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
            if (actor.ActorType is TreasureActorType treasure)
            {
                self.DisplayTreasure(treasure, actor.Id);
                return;
            }
            self.m_subTitle.gameObject.SetActive(false);
            self.m_rarityContainer.SetActive(false);
        }

        [Restores(THover, "DisplayTreasure")]
        public static void Hover_DisplayTreasure(UIV_HoverInfo_ActorDisposal self, TreasureActorType a_treasure, int a_id)
        {
            if (!TreasureVariableRangeModule.Component.Components.TryGet(a_id, out TreasureVariableRangeModule.Component rangeC))
            {
                self.m_subTitle.gameObject.SetActive(false);
            }
            else
            {
                LocalizedString text = rangeC.Source.GetVariableType().PresentationString;
                text.SetParameter("VALUE", LocalizationUtils.FormatNumber(rangeC.Size));
                self.m_subTitle.Set(text, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
                self.m_subTitle.gameObject.SetActive(true);
            }
            GlobalVars_Treasures.Def def = GlobalVariableManager.Get<GlobalVars_Treasures>().GetDef(a_treasure.Rarity);
            self.m_rarityLabel.Set(def.DisplayName);
            self.m_rarityTint.color = def.Colour;
            self.m_rarityContainer.SetActive(true);
        }
    }
}
