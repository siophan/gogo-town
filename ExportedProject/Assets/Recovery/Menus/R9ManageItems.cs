using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Managed;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Commands;
using Core.Common;
using Core.Couriers;
using Core.GameData.Data;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Recipes;
using Core.UI;
using Core.UI.Menus.Manage;
using Core.UI.Selectables;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;
using TreasureRange = Core.Actors.Treasure.TreasureVariableRangeModule.Component;

namespace GGT.Recovery.Menus {
    // Item views of the (V1) Manage menu, ISIL Core/UI/Menus/Manage/*.txt:
    // - UIV_ManageItemCourierPriority (+Display): the courier priority button cycling Default > High > Low > Disabled.
    // - UIV_ManagedOutputSlider (+Marker): slider over OutputSO.OutputRange with one pooled marker per value.
    // - UIV_ManageInventoryItem: one selectable IManageItem of the slot inventory.
    public static class R9ManageItems {
        const string CP = "Core.UI.Menus.Manage.UIV_ManageItemCourierPriority";
        const string CD = "Core.UI.Menus.Manage.UIV_ManageItemCourierPriority/Display";
        const string SL = "Core.UI.Menus.Manage.UIV_ManagedOutputSlider";
        const string SM = "Core.UI.Menus.Manage.UIV_ManagedOutputSliderMarker";
        const string II = "Core.UI.Menus.Manage.UIV_ManageInventoryItem";

        // ================= UIV_ManageItemCourierPriority =================
        // Fields: 0x78 BindTarget, 0x80 m_selectedColour, 0x90 m_disabledColour, 0xA0 m_disabledAlpha, 0xA8 m_display,
        // 0xB0 m_indentTop, 0xB8 m_indentBottom, 0xF0 m_button, 0xF8 m_activeDisplay, 0x100 m_startingPriority,
        // 0x104 m_activePriority.

        [Restores(CP, "get_ManageParent")]
        public static UIMenu_Manage CP_get_ManageParent(UIV_ManageItemCourierPriority self) => (UIMenu_Manage)self.m_parent;

        [Restores(CP, "CreateInternal")]
        public static void CP_CreateInternal(UIV_ManageItemCourierPriority self) {
            self.__base_CreateInternal();
            self.m_button = self.GetComponent<UIS_Button>();
        }

        [Restores(CP, "RegisterEventsInternal")]
        public static void CP_RegisterEventsInternal(UIV_ManageItemCourierPriority self) {
            self.m_button.OnSubmitted.AddListener(new Action<UIS_Button>(self.OnSubmit));
            self.m_button.OnHoverIn.AddListener(new Action<UIS_Button>(self.INPUT_OnHoverIn));
        }

        [Restores(CP, "DeregisterEventsInternal")]
        public static void CP_DeregisterEventsInternal(UIV_ManageItemCourierPriority self) {
            self.m_button.OnSubmitted.RemoveListener(new Action<UIS_Button>(self.OnSubmit));
            self.m_button.OnHoverIn.RemoveListener(new Action<UIS_Button>(self.INPUT_OnHoverIn));
        }

        [Restores(CP, "OnDeactivateInternal")]
        public static void CP_OnDeactivateInternal(UIV_ManageItemCourierPriority self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.ResetDisplay();
        }

        [Restores(CP, "OnActivateInternal")]
        public static void CP_OnActivateInternal(UIV_ManageItemCourierPriority self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.ResetDisplay();
        }

        [Restores(CP, "TrySubmitChanges")]
        public static void CP_TrySubmitChanges(UIV_ManageItemCourierPriority self) {
            CourierClientModule.Component comp = CourierClientModule.Component.Components.Get(self.BindTarget);
            if (comp.ManagedPriority == self.m_activePriority) return;
            CMD_Manage_CourierPriority.Run(self.OwnerActorId, self.BindTarget, self.m_activePriority);
        }

        [Restores(CP, "CyclePriority")]
        public static void CP_CyclePriority(ref CourierClientModule.EManagedPriority a_priority) {
            switch (a_priority) {
                case CourierClientModule.EManagedPriority.Default: a_priority = CourierClientModule.EManagedPriority.High; break;
                case CourierClientModule.EManagedPriority.Disabled: a_priority = CourierClientModule.EManagedPriority.Low; break;
                case CourierClientModule.EManagedPriority.Low: a_priority = CourierClientModule.EManagedPriority.Default; break;
                case CourierClientModule.EManagedPriority.High: a_priority = CourierClientModule.EManagedPriority.Disabled; break;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        // Native inlines CyclePriority on m_activePriority.
        [Restores(CP, "OnSubmit")]
        public static void CP_OnSubmit(UIV_ManageItemCourierPriority self, UIS_Button a_button) {
            CP_CyclePriority(ref self.m_activePriority);
            self.Refresh(true);
        }

        [Restores(CP, "INPUT_OnHoverIn")]
        public static void CP_INPUT_OnHoverIn(UIV_ManageItemCourierPriority self, UIS_Button a_button) {
            ((UIMenu_Manage)self.m_parent).SetTarget(self, self.RectTransform);
        }

        [Restores(CP, "AddBinds")]
        public static void CP_AddBinds(UIV_ManageItemCourierPriority self) {
            ComponentManager.Instance.Events.AddEventListener<CourierClientModule.Component>(self.BindTarget, new EventDelegate(self.EVENT_OnCourierModeChange));
            CourierClientModule.Component comp = CourierClientModule.Component.Components.Get(self.BindTarget);
            self.m_startingPriority = comp.ManagedPriority;
            self.m_activePriority = comp.ManagedPriority;
            self.Refresh(true);
        }

        [Restores(CP, "RemoveBinds")]
        public static void CP_RemoveBinds(UIV_ManageItemCourierPriority self) {
            ComponentManager.Instance.Events.RemoveEventListener<CourierClientModule.Component>(self.BindTarget, new EventDelegate(self.EVENT_OnCourierModeChange));
        }

        [Restores(CP, "EVENT_OnCourierModeChange")]
        public static void CP_EVENT_OnCourierModeChange(UIV_ManageItemCourierPriority self, int a_actorId) => self.Refresh(false);

        [Restores(CP, "ResetDisplay")]
        public static void CP_ResetDisplay(UIV_ManageItemCourierPriority self) {
            UIV_ManageItemCourierPriority.Display[] displays = self.m_display;
            for (int i = 0; i < displays.Length; i++) displays[i].Hide(self.m_disabledColour, self.m_disabledAlpha);
            self.m_activeDisplay = null;
        }

        // Unless forced, nothing happens while the component still holds the starting priority. Shows the display of
        // m_activePriority (inlined TryGetDisplay / Display.Hide / Display.Show / SetIndents).
        [Restores(CP, "Refresh")]
        public static void CP_Refresh(UIV_ManageItemCourierPriority self, bool a_force) {
            CourierClientModule.Component comp = CourierClientModule.Component.Components.Get(self.BindTarget);
            if (!a_force && comp.ManagedPriority == self.m_startingPriority) return;
            if (!self.TryGetDisplay(self.m_activePriority, out UIV_ManageItemCourierPriority.Display display)) return;
            if (display == self.m_activeDisplay) return;
            if (self.m_activeDisplay != null) self.m_activeDisplay.Hide(self.m_disabledColour, self.m_disabledAlpha);
            self.m_activeDisplay = display;
            if (self.m_activeDisplay != null) self.m_activeDisplay.Show(self.m_selectedColour);
            self.SetIndents();
        }

        [Restores(CP, "SetIndents")]
        public static void CP_SetIndents(UIV_ManageItemCourierPriority self) {
            RectTransform container = self.m_activeDisplay.Container;
            RectTransform top = self.m_indentTop;
            top.anchorMin = new Vector2(top.anchorMin.x, container.anchorMin.y);
            top = self.m_indentTop;
            top.anchorMax = new Vector2(top.anchorMax.x, container.anchorMin.y);
            RectTransform bottom = self.m_indentBottom;
            bottom.anchorMin = new Vector2(bottom.anchorMin.x, container.anchorMax.y);
            bottom = self.m_indentBottom;
            bottom.anchorMax = new Vector2(bottom.anchorMax.x, container.anchorMax.y);
            self.m_indentTop.gameObject.SetActive(self.m_activeDisplay.Priority != CourierClientModule.EManagedPriority.Disabled);
            self.m_indentBottom.gameObject.SetActive(self.m_activeDisplay.Priority != CourierClientModule.EManagedPriority.High);
        }

        [Restores(CP, "TryGetDisplay")]
        public static bool CP_TryGetDisplay(UIV_ManageItemCourierPriority self, CourierClientModule.EManagedPriority a_priority,
            out UIV_ManageItemCourierPriority.Display a_display) {
            UIV_ManageItemCourierPriority.Display[] displays = self.m_display;
            for (int i = 0; i < displays.Length; i++) {
                UIV_ManageItemCourierPriority.Display display = displays[i];
                if (display.Priority == a_priority) {
                    a_display = display;
                    return true;
                }
            }
            a_display = null;
            return false;
        }

        // ---- Display: Priority +0x10, Container +0x18, BackgroundImage +0x20, PipImage +0x28, FadeCanvas +0x30. 0.3 s tweens.

        [Restores(CD, "Show")]
        public static void CD_Show(UIV_ManageItemCourierPriority.Display self, Color a_selectedColour) {
            self.FadeCanvas.DOFade(1f, 0.3f);
            self.BackgroundImage.DOColor(a_selectedColour, 0.3f);
            self.PipImage.gameObject.SetActive(true);
        }

        [Restores(CD, "Hide")]
        public static void CD_Hide(UIV_ManageItemCourierPriority.Display self, Color a_defaultColour, float a_alphaValue) {
            self.FadeCanvas.DOFade(a_alphaValue, 0.3f);
            self.BackgroundImage.DOColor(a_defaultColour, 0.3f);
            self.PipImage.gameObject.SetActive(false);
        }

        // ================= UIV_ManagedOutputSliderMarker =================
        // Fields: 0x78 m_textContainer, 0x80 m_text, 0x88 m_imageContainer, 0x90 m_image.

        [Restores(SM, "Set")]
        public static void SM_Set(UIV_ManagedOutputSliderMarker self, string a_text) {
            self.m_text.text = a_text;
            self.m_textContainer.SetActive(true);
            self.m_imageContainer.SetActive(false);
        }

        [Restores(SM, "Set")]
        public static void SM_Set(UIV_ManagedOutputSliderMarker self, Sprite a_sprite) {
            self.m_image.sprite = a_sprite;
            self.m_textContainer.SetActive(false);
            self.m_imageContainer.SetActive(true);
        }

        // ================= UIV_ManagedOutputSlider =================
        // Fields: 0x78 m_slider, 0x80 m_markerPrefab, 0x88 m_leftPrompt, 0x90 m_rightPrompt, 0x98 m_enabledContainer,
        // 0xA0 m_disabledContainer, 0xA8 m_offString, 0xC0 m_data, 0xC8 m_target, 0xCC m_startValue,
        // 0xD0 m_poolInitialised, 0xD8 m_pool, 0xE0 m_activeMarkers.

        [Restores(SL, ".ctor")]
        public static void SL_Ctor(UIV_ManagedOutputSlider self) {
            self.m_pool = new Stack<UIV_ManagedOutputSliderMarker>();
            self.m_activeMarkers = new List<UIV_ManagedOutputSliderMarker>();
        }

        // The scene marker itself is the first pooled marker (native never sets m_poolInitialised).
        [Restores(SL, "CreateInternal")]
        public static void SL_CreateInternal(UIV_ManagedOutputSlider self) {
            self.__base_CreateInternal();
            if (self.m_poolInitialised) return;
            self.m_pool.Push(self.m_markerPrefab);
            self.m_markerPrefab.enabled = false;
        }

        [Restores(SL, "OnActivateInternal")]
        public static void SL_OnActivateInternal(UIV_ManagedOutputSlider self, bool a_saveDesiredState) =>
            self.__base_OnActivateInternal(a_saveDesiredState);

        // Saves on close when the value changed (inlined Save).
        [Restores(SL, "OnDeactivateInternal")]
        public static void SL_OnDeactivateInternal(UIV_ManagedOutputSlider self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            if (Mathf.Approximately(self.m_startValue, self.m_slider.value)) return;
            int owner = self.OwnerActorId;
            CMD_Manage_SetManagedOutput.Run(owner, self.m_target, self.m_slider.normalizedValue);
        }

        [Restores(SL, "RegisterEventsInternal")]
        public static void SL_RegisterEventsInternal(UIV_ManagedOutputSlider self) =>
            self.m_slider.onValueChanged.AddListener(new UnityAction<float>(self.EVENT_OnValueChanged));

        [Restores(SL, "DeregisterEventsInternal")]
        public static void SL_DeregisterEventsInternal(UIV_ManagedOutputSlider self) =>
            self.m_slider.onValueChanged.RemoveListener(new UnityAction<float>(self.EVENT_OnValueChanged));

        [Restores(SL, "ReturnAllMarkers")]
        public static void SL_ReturnAllMarkers(UIV_ManagedOutputSlider self) {
            foreach (UIV_ManagedOutputSliderMarker marker in self.m_activeMarkers) {
                self.m_pool.Push(marker);
                marker.enabled = false;
            }
            self.m_activeMarkers.Clear();
        }

        [Restores(SL, "GetMarker")]
        public static UIV_ManagedOutputSliderMarker SL_GetMarker(UIV_ManagedOutputSlider self) {
            UIV_ManagedOutputSliderMarker marker;
            if (self.m_pool.Count > 0) {
                marker = self.m_pool.Pop();
                marker.enabled = true;
            } else {
                UIV_ManagedOutputSliderMarker prefab = self.m_markerPrefab;
                marker = UnityEngine.Object.Instantiate(prefab, prefab.transform.parent);
            }
            self.m_activeMarkers.Add(marker);
            return marker;
        }

        // One marker per value of OutputRange, spread over the slider width: the entry icon when the data has one
        // (inlined OutputSO.TryGetSpriteForEntry), else m_offString for a disabling zero entry, else EntryString with VALUE.
        [Restores(SL, "BuildMarkers")]
        public static void SL_BuildMarkers(UIV_ManagedOutputSlider self) {
            self.ReturnAllMarkers();
            OutputSO range = self.m_data;
            int steps = range.OutputRange.Max - range.OutputRange.Min;
            RectTransform sliderRect = (RectTransform)self.m_slider.transform;
            float step = sliderRect.rect.width / steps;
            for (int i = 0; i < steps + 1; i++) {
                Vector2 position = new Vector2(i * step, 0f);
                UIV_ManagedOutputSliderMarker marker = SL_GetMarker(self); // inlined GetMarker
                marker.RectTransform.anchoredPosition = position;
                OutputSO data = self.m_data;
                if (data.EntryIcons != null && i < data.EntryIcons.Length) {
                    Sprite sprite = data.EntryIcons[i];
                    if (sprite != null) {
                        marker.Set(sprite);
                        continue;
                    }
                }
                string text;
                if (i == 0 && self.m_data.DisableAtZero) {
                    text = self.m_offString.GetTranslation(ELocalPlayerId.None);
                } else {
                    OutputSO so = self.m_data;
                    LocalizedString label = so.EntryString;
                    label.SetParameter("VALUE", so.OutputRange.Min + i);
                    text = label.GetTranslation(ELocalPlayerId.None);
                }
                marker.Set(text);
            }
        }

        [Restores(SL, "INPUT_OnLeft")]
        public static void SL_INPUT_OnLeft(UIV_ManagedOutputSlider self) {
            if (self.m_parent.m_focus != UIBehaviour.EState.True) return;
            Slider(self).value = Slider(self).value - 1f;
        }

        [Restores(SL, "INPUT_OnRight")]
        public static void SL_INPUT_OnRight(UIV_ManagedOutputSlider self) {
            if (self.m_parent.m_focus != UIBehaviour.EState.True) return;
            Slider(self).value = Slider(self).value + 1f;
        }

        static UnityEngine.UI.Slider Slider(UIV_ManagedOutputSlider self) => self.m_slider;

        [Restores(SL, "RefreshState")]
        public static void SL_RefreshState(UIV_ManagedOutputSlider self) {
            bool on = self.m_slider.normalizedValue > 0f;
            self.m_enabledContainer.SetActive(on);
            self.m_disabledContainer.SetActive(!on);
        }

        // Inlined ValidateValue, then RefreshState.
        [Restores(SL, "EVENT_OnValueChanged")]
        public static void SL_EVENT_OnValueChanged(UIV_ManagedOutputSlider self, float a_value) {
            SL_ValidateValue(self);
            self.RefreshState();
        }

        // The output cannot be switched off (value 0) while the target's spawn hub is busy: bumps it to Min + 1.
        [Restores(SL, "ValidateValue")]
        public static void SL_ValidateValue(UIV_ManagedOutputSlider self) {
            if (self.m_slider.normalizedValue > 0f) return;
            ActorComponent actor = ActorComponent.Components.Get(self.m_target);
            if (!actor.IsActive) return;
            if (!SpawnHubModule.Component.Components.TryGet(self.m_target, out SpawnHubModule.Component hub)) return;
            if (hub.State == SpawnHubModule.Component.EState.Idle) return;
            self.m_slider.value = self.m_data.OutputRange.Min + 1;
        }

        [Restores(SL, "Set")]
        public static void SL_Set(UIV_ManagedOutputSlider self, ManagedOutputModule.Component a_target) {
            self.m_data = a_target.Source.OutputData;
            self.m_target = a_target.ActorId;
            self.m_slider.wholeNumbers = true;
            self.m_slider.minValue = a_target.Source.OutputData.OutputRange.Min;
            self.m_slider.maxValue = a_target.Source.OutputData.OutputRange.Max;
            UnityEngine.UI.Slider slider = self.m_slider;
            int value = a_target.Source.OutputData.GetValue(a_target.ActorId, ref a_target.Data);
            slider.value = value;
            self.m_startValue = self.m_slider.value;
            self.BuildMarkers();
            self.Activate(false);
            self.RefreshState();
        }

        [Restores(SL, "Save")]
        public static void SL_Save(UIV_ManagedOutputSlider self) {
            int owner = self.OwnerActorId;
            CMD_Manage_SetManagedOutput.Run(owner, self.m_target, self.m_slider.normalizedValue);
        }

        // ================= UIV_ManageInventoryItem =================
        // Fields: 0xD8 m_source (ManageGroup), 0xE0 Data (IManageItem), 0xE8 m_count, 0xF0 m_addressableImage,
        // 0xF8 m_itemTagIcons, 0x100 m_tickImage, 0x108 m_bestTreasureImage.

        // Count + icon + tags + treasure badge, the equipped tick (inlined IsEquipped) and the discovery state
        // (inlined RefreshDiscoveryState).
        [Restores(II, "OnSetInternal")]
        public static void II_OnSetInternal(UIV_ManageInventoryItem self) {
            self.m_count.Set(self.Data.Quantity);
            self.m_addressableImage.Load(self.Data.Icon);
            self.EvaluateItemTags();
            self.EvaluateTreasure();
            GameObject tick = self.m_tickImage.gameObject;
            tick.SetActive(II_IsEquipped(self));
            II_RefreshDiscoveryState(self);
        }

        // Undiscovered recipes are shown greyed out.
        [Restores(II, "RefreshDiscoveryState")]
        public static void II_RefreshDiscoveryState(UIV_ManageInventoryItem self) {
            self.m_addressableImage.SetGrayscale(false);
            if (!(self.Data is InventoryModuleBase<Recipe>.DisplayItem recipeItem)) return;
            Recipe recipe = recipeItem.Value;
            if (recipe == null) return;
            if (IDiscoverable.IsDiscovered(recipe)) return;
            self.m_addressableImage.SetGrayscale(true);
        }

        [Restores(II, "IsEquipped")]
        public static bool II_IsEquipped(UIV_ManageInventoryItem self) {
            ManageGroup group = self.m_source;
            if (!group.IsManaged || !group.TryGetManaged(out IManaged managed)) return false;
            return managed.IsEquipped(self.m_source.SlotId, self.Data);
        }

        [Restores(II, "EvaluateItemTags")]
        public static void II_EvaluateItemTags(UIV_ManageInventoryItem self) {
            if (self.Data is InventoryModuleBase<Recipe>.DisplayItem recipeItem && !recipeItem.IsEmpty
                && recipeItem.Value.m_output is ItemActorType output) {
                self.m_itemTagIcons.EvaluateFromActorItemType(output);
                return;
            }
            if (self.Data is InventoryModuleBase<ItemActorType>.DisplayItem itemItem && !itemItem.IsEmpty) {
                self.m_itemTagIcons.EvaluateFromActorItemType(itemItem.Value);
                return;
            }
            self.m_itemTagIcons.EvaluateFromActorItemType(null);
        }

        // "Best" badge for a treasure whose variable range is at its maximum.
        [Restores(II, "EvaluateTreasure")]
        public static void II_EvaluateTreasure(UIV_ManageInventoryItem self) {
            if (self.Data is TreasureDisplayModule.Component.DisplayItem treasureItem) {
                Actor target = treasureItem.Target;
                if (target != null && TreasureRange.Components.TryGet(Actor.__f_m_id(target), out TreasureRange range)) {
                    GameObject best = self.m_bestTreasureImage;
                    // Native: castclass (InvalidCastException for a non-treasure actor type, null passes).
                    best.SetActive(TreasureInventory.HasMaxRange((TreasureActorType)Actor.__f_m_actorType(target), range.Source));
                    return;
                }
            }
            self.m_bestTreasureImage.SetActive(false);
        }
    }
}
