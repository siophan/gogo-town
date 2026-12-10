using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Attributes;
using Core.Audio;
using Core.Common.Data;
using Core.GameData;
using Core.GameData.Data;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Produce;
using Core.Recipes;
using Core.Stats;
using Core.TechTree;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Components;
using Core.UI.Inventory;
using Core.UI.Menus.PlaceStructure;
using Core.UI.Visuals;
using DG.Tweening;
using Thunderlib.Pooling;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // Core.UI.Menus.PlaceStructure panels and spend alerts (ISIL + objdis of each type).
    // UI_SpendAlertItem: +0x20 m_group, +0x28 m_pivot, +0x30 m_positiveColour, +0x38 m_negativeColour, +0x40 m_positiveSound,
    //   +0x48 m_negativeSound, +0x50 m_label, +0x58 m_genericLabel, +0x60 m_bg, +0x68 m_floatDistance, +0x70 m_parent,
    //   +0x78 m_sequence, +0x80 WorldPosition, +0x90 Owner.
    // UIV_SpendAlerts: +0x78 m_alertPrefab, +0x80 m_genericAlertPrefab, +0x88 m_alerts, +0x90 m_genericAlerts.
    // TrackedPrefabPool<T>: +0x28 DisableOnReturn, +0x30 m_trackedItems (TrackedItems getter is inlined everywhere).
    public static class R9PlacePanels {
        const string NS = "Core.UI.Menus.PlaceStructure.";
        const string AI = NS + "UI_SpendAlertItem";
        const string SA = NS + "UIV_SpendAlerts";
        const string HI = NS + "UIV_PlaceStructureHoverInfo";
        const string RB = NS + "UIV_PlaceStructureRebuyPanel";
        const string RP = NS + "UIV_PlaceStructureResourcePanel";
        const string RI = NS + "UIV_PlaceStructureResourcePanelItem";
        const string DR = NS + "UIV_DesireItemRating";
        const string DP = NS + "UIV_PlaceStructureDesirePanel";
        const string IC = NS + "UIV_ItemContainer";

        static List<UI_SpendAlertItem> Tracked(TrackedPrefabPool<UI_SpendAlertItem> a_pool) {
            return TrackedPrefabPool<UI_SpendAlertItem>.__f_m_trackedItems(a_pool);
        }

        // ================================================================ UI_SpendAlertItem

        [Restores(AI, "Set")]
        public static void AlertItem_Set(UI_SpendAlertItem self, UIV_SpendAlerts a_parent, Vector3 a_unityWorldPosition, LocalizedString a_text, bool a_isPositive) {
            // inlined LocalizedTextComponent.Set(a_text, ELocalPlayerId.None)
            self.m_genericLabel.Set(a_text, ELocalPlayerId.None);
            self.BeginAlert(a_parent, a_unityWorldPosition, a_isPositive);
        }

        [Restores(AI, "Set")]
        public static void AlertItem_Set(UI_SpendAlertItem self, UIV_SpendAlerts a_parent, Vector3 a_unityWorldPosition, int a_value) {
            bool positive = a_value > 0;
            string text = LocalizationUtils.FormatNumber(a_value);
            if (a_value > 0)
                self.m_label.text = "+" + text;
            else
                self.m_label.text = text;
            self.BeginAlert(a_parent, a_unityWorldPosition, positive);
        }

        [Restores(AI, "BeginAlert")]
        public static void AlertItem_BeginAlert(UI_SpendAlertItem self, UIV_SpendAlerts a_parent, Vector3 a_unityWorldPosition, bool a_isPositive) {
            self.WorldPosition = a_unityWorldPosition;
            self.m_parent = a_parent;
            self.m_bg.color = (a_isPositive ? self.m_positiveColour : self.m_negativeColour).GetOrElse(Color.white);
            if (self.m_sequence != null && self.m_sequence.active) self.m_sequence.Kill(false);
            self.m_group.alpha = 0f;
            self.m_pivot.localPosition = Vector3.zero;
            self.m_sequence = DOTween.Sequence();
            self.m_sequence.Insert(0f, self.m_pivot.DOLocalMoveY(self.m_floatDistance, 0.3f, false));
            self.m_sequence.Insert(0f, self.m_group.DOFade(1f, 0.3f));
            self.m_sequence.Insert(1f, self.m_group.DOFade(0f, 1f));
            self.m_sequence.OnComplete(self.OnComplete);
            if (a_isPositive) {
                if (self.m_positiveSound != null) UIManager.Instance.PlaySound(self.m_positiveSound);
            } else {
                if (self.m_negativeSound != null) UIManager.Instance.PlaySound(self.m_negativeSound);
            }
        }

        [Restores(AI, "Terminate")]
        public static void AlertItem_Terminate(UI_SpendAlertItem self) {
            if (self.m_sequence != null && self.m_sequence.active) self.m_sequence.Kill(false);
            self.m_parent.OnAlertComplete(self); // inlined
        }

        [Restores(AI, "OnComplete")]
        public static void AlertItem_OnComplete(UI_SpendAlertItem self) {
            self.m_parent.OnAlertComplete(self); // inlined
        }

        [Restores(AI, "OnTakenFromPool")]
        public static void AlertItem_OnTakenFromPool(UI_SpendAlertItem self) {
        }

        [Restores(AI, "OnReturnToPool")]
        public static void AlertItem_OnReturnToPool(UI_SpendAlertItem self) {
            if (self.m_sequence != null && self.m_sequence.active) self.m_sequence.Kill(false);
            self.m_group.alpha = 0f;
            self.m_pivot.localPosition = Vector3.zero;
        }

        // ================================================================ UIV_SpendAlerts

        [Restores(SA, "CreateInternal")]
        public static void Alerts_CreateInternal(UIV_SpendAlerts self) {
            self.__base_CreateInternal();
            self.m_alerts = new TrackedPrefabPool<UI_SpendAlertItem>(self.m_alertPrefab, self.RectTransform);
            self.m_alerts.DisableOnReturn = false;
            self.m_genericAlerts = new TrackedPrefabPool<UI_SpendAlertItem>(self.m_genericAlertPrefab, self.RectTransform);
            self.m_genericAlerts.DisableOnReturn = false;
        }

        [Restores(SA, "OnDeactivateInternal")]
        public static void Alerts_OnDeactivateInternal(UIV_SpendAlerts self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState); // inlined
            self.m_genericAlerts.ReturnAll();
            self.m_alerts.ReturnAll();
        }

        [Restores(SA, "ShowCostAlert")]
        public static void Alerts_ShowCostAlert(UIV_SpendAlerts self, Vector3 a_unityWorldPosition, int a_amount) {
            if (a_amount == 0) return;
            UI_SpendAlertItem item = self.m_alerts.Get(self.RectTransform);
            item.Set(self, a_unityWorldPosition, a_amount); // inlined
        }

        [Restores(SA, "ShowGenericAlert")]
        public static void Alerts_ShowGenericAlert(UIV_SpendAlerts self, Vector3 a_unityWorldPosition, LocalizedString a_text, bool a_isPositive) {
            if (a_text.IsEmpty) return;
            List<UI_SpendAlertItem> tracked = Tracked(self.m_genericAlerts);
            if (tracked.Count >= UIV_SpendAlerts.MAX_GENERIC_ALERTS)
                tracked[0].Terminate(); // inlined
            UI_SpendAlertItem item = self.m_genericAlerts.Get(self.RectTransform);
            item.transform.SetAsLastSibling();
            item.Set(self, a_unityWorldPosition, a_text, a_isPositive); // inlined
        }

        [Restores(SA, "OnAlertComplete")]
        public static void Alerts_OnAlertComplete(UIV_SpendAlerts self, UI_SpendAlertItem a_alert) {
            if (Tracked(self.m_alerts).Contains(a_alert)) self.m_alerts.Return(a_alert);
            if (Tracked(self.m_genericAlerts).Contains(a_alert)) self.m_genericAlerts.Return(a_alert);
        }

        [Restores(SA, "DoLateUpdateInternal")]
        public static void Alerts_DoLateUpdateInternal(UIV_SpendAlerts self, float a_deltaTime) {
            self.UpdateAlerts(self.m_alerts);
            self.UpdateAlerts(self.m_genericAlerts);
        }

        [Restores(SA, "UpdateAlerts")]
        public static void Alerts_UpdateAlerts(UIV_SpendAlerts self, TrackedPrefabPool<UI_SpendAlertItem> a_alerts) {
            for (int i = Tracked(a_alerts).Count - 1; i >= 0; i--) {
                UI_SpendAlertItem item = Tracked(a_alerts)[i];
                Vector3 world = item.WorldPosition;
                Vector3 screen = self.GetPlayerCamera().Camera.WorldToScreenPoint(world);
                if (0f > screen.z) continue;
                item.transform.position = new Vector3(screen.x, screen.y, 0f);
            }
        }

        // ================================================================ UIV_PlaceStructureHoverInfo
        // +0x78 m_defaultCostColour, +0x80 m_invalidCostColour, +0x88 m_costContainer, +0x90 m_costLabel, +0x98 m_callToActionLabel,
        // +0xA0 m_defaultText, +0xB8 m_deleteText, +0xD0 m_pickUpText, +0xE8 m_movePlaceText, +0x100 m_freeText,
        // +0x118 m_spaceContainer, +0x120 m_currentCost.

        [Restores(HI, "RegisterEventsInternal")]
        public static void Hover_RegisterEventsInternal(UIV_PlaceStructureHoverInfo self) {
            if (GameDataManager.Instance.TryGetData<GameData_Coins>(out GameData_Coins coins))
                coins.OnChanged.AddListener(self.EVENT_OnWalletChanged);
        }

        [Restores(HI, "DeregisterEventsInternal")]
        public static void Hover_DeregisterEventsInternal(UIV_PlaceStructureHoverInfo self) {
            if (GameDataManager.Instance.TryGetData<GameData_Coins>(out GameData_Coins coins))
                coins.OnChanged.RemoveListener(self.EVENT_OnWalletChanged); // inlined
        }

        [Restores(HI, "SetDelete")]
        public static void Hover_SetDelete(UIV_PlaceStructureHoverInfo self) {
            self.m_costContainer.SetActive(false);
            self.m_spaceContainer.SetActive(false);
            self.SetCallToAction(self.m_deleteText);
        }

        [Restores(HI, "SetPickUp")]
        public static void Hover_SetPickUp(UIV_PlaceStructureHoverInfo self) {
            self.m_costContainer.SetActive(false);
            self.m_spaceContainer.SetActive(false);
            self.SetCallToAction(self.m_pickUpText);
        }

        [Restores(HI, "SetMovePlace")]
        public static void Hover_SetMovePlace(UIV_PlaceStructureHoverInfo self) {
            self.m_costContainer.SetActive(false);
            self.m_spaceContainer.SetActive(false);
            self.SetCallToAction(self.m_movePlaceText);
        }

        [Restores(HI, "EVENT_OnWalletChanged")]
        public static void Hover_EVENT_OnWalletChanged(UIV_PlaceStructureHoverInfo self, int a_value, int a_changed) {
            self.RefreshCostColour();
        }

        [Restores(HI, "SetCost")]
        public static void Hover_SetCost(UIV_PlaceStructureHoverInfo self, int a_cost) {
            self.m_currentCost = a_cost;
            bool hasCost = a_cost > 0;
            self.m_costContainer.SetActive(hasCost);
            self.m_spaceContainer.SetActive(hasCost);
            self.SetCallToAction(hasCost ? self.m_defaultText : self.m_freeText);
            self.m_costLabel.text = a_cost.ToString();
            self.RefreshCostColour();
        }

        [Restores(HI, "RefreshCostColour")]
        public static void Hover_RefreshCostColour(UIV_PlaceStructureHoverInfo self) {
            int cost = self.m_currentCost;
            TMPro.TextMeshProUGUI label = self.m_costLabel;
            // inlined CanAfford(cost)
            Core.UI.Style.UIStyleProperty<Color>.Ref colour =
                (cost > 0 && !GameData_Coins.CanAfford(cost)) ? self.m_invalidCostColour : self.m_defaultCostColour;
            Color current = self.m_costLabel.color;
            label.color = colour.GetOrElse(current);
        }

        [Restores(HI, "SetCallToAction")]
        public static void Hover_SetCallToAction(UIV_PlaceStructureHoverInfo self, LocalizedString a_string) {
            if (self.m_callToActionLabel != null) {
                self.m_callToActionLabel.m_customLabel = a_string;
                self.m_callToActionLabel.Refresh();
            }
        }

        [Restores(HI, "CanAfford")]
        public static bool Hover_CanAfford(UIV_PlaceStructureHoverInfo self, int a_cost) {
            if (a_cost > 0) return GameData_Coins.CanAfford(a_cost);
            return true;
        }

        // ================================================================ UIV_PlaceStructureRebuyPanel
        // +0x78 m_egoCost, +0x80 m_prompt, +0x88 m_localizedTextComponent, +0x90 m_onPurchaseSound, +0x98 m_purchaseFX,
        // +0xA0 m_activeTarget, +0xA8 m_inventory. UIV_ContextPromptHold: +0xC8 OnTargetReached, +0xE0 CanHold.

        [Restores(RB, "SetInventory")]
        public static void Rebuy_SetInventory(UIV_PlaceStructureRebuyPanel self, UIV_Inventory a_inventory) {
            self.m_inventory = a_inventory;
        }

        [Restores(RB, "RegisterEventsInternal")]
        public static void Rebuy_RegisterEventsInternal(UIV_PlaceStructureRebuyPanel self) {
            if (GameDataManager.Instance.TechTree != null && GameDataManager.Instance.TechTree.TechTreeRebuy != null)
                GameDataManager.Instance.TechTree.TechTreeRebuy.OnEntryUnlocked.AddListener(self.EVENT_OnEntryUnlocked);
            self.m_prompt.BeginInputListener(true);
            self.m_prompt.OnTargetReached.AddListener(self.EVENT_OnTriggered);
            self.m_prompt.CanHold = self.CanPurchase;
        }

        [Restores(RB, "CanPurchase")]
        public static bool Rebuy_CanPurchase(UIV_PlaceStructureRebuyPanel self) {
            if (self.m_activeTarget != null) return self.m_egoCost.CanAfford;
            return false;
        }

        [Restores(RB, "DeregisterEventsInternal")]
        public static void Rebuy_DeregisterEventsInternal(UIV_PlaceStructureRebuyPanel self) {
            if (GameDataManager.Instance.TechTree != null && GameDataManager.Instance.TechTree.TechTreeRebuy != null)
                GameDataManager.Instance.TechTree.TechTreeRebuy.OnEntryUnlocked.RemoveListener(self.EVENT_OnEntryUnlocked); // inlined
            self.m_prompt.EndInputListener();
            self.m_prompt.OnTargetReached.RemoveListener(self.EVENT_OnTriggered); // inlined
        }

        [Restores(RB, "EVENT_OnEntryUnlocked")]
        public static void Rebuy_EVENT_OnEntryUnlocked(UIV_PlaceStructureRebuyPanel self, TechTreeRebuySO.Entry a_obj) {
            if (!self.IsActive()) return; // vtable slot 9
            if (self.m_activeTarget != null) self.Set(self.m_activeTarget);
        }

        [Restores(RB, "EVENT_OnTriggered")]
        public static void Rebuy_EVENT_OnTriggered(UIV_PlaceStructureRebuyPanel self) {
            if (self.m_activeTarget == null) return;
            if (!self.m_inventory.OnRebuyAttempt(self.m_activeTarget)) return;
            AudioManager.Instance.PlaySoundGlobal(self.m_onPurchaseSound, true, false);
            self.m_purchaseFX.Trigger();
        }

        [Restores(RB, "Set")]
        public static void Rebuy_Set(UIV_PlaceStructureRebuyPanel self, PropActorType a_prop) {
            if (TechTreeRebuySO.IsPotentialRebuy(self.OwnerActorId, a_prop, out int cost, out int quantity)) {
                LocalizedString text = new LocalizedString("UI/PlaceStructure/RebuyQuantity");
                text.SetParameter("VALUE", quantity);
                self.m_localizedTextComponent.Set(text, ELocalPlayerId.None); // inlined
                self.m_activeTarget = a_prop;
                self.m_egoCost.m_value = cost;
                self.m_egoCost.Refresh();
                self.Activate(true);
            } else {
                self.m_activeTarget = null;
                self.Deactivate(true);
            }
        }

        // ================================================================ UIV_PlaceStructureResourcePanel(+Item)
        // +0x78 m_separator, +0x80 m_container, +0x88 m_prefab, +0x90 m_items, +0x98 m_separators, +0xA0 m_separatorPool.

        [Restores(RP, ".ctor")]
        public static void Resource_Ctor(UIV_PlaceStructureResourcePanel self) {
            self.m_items = new List<UIV_PlaceStructureResourcePanelItem>();
            self.m_separators = new List<GameObject>();
            self.m_separatorPool = new Stack<GameObject>();
        }

        [Restores(RP, "CreateInternal")]
        public static void Resource_CreateInternal(UIV_PlaceStructureResourcePanel self) {
            self.__base_CreateInternal();
            if (!self.m_separatorPool.Contains(self.m_separator))
                self.m_separatorPool.Push(self.m_separator);
        }

        [Restores(RP, "Clear")]
        public static void Resource_Clear(UIV_PlaceStructureResourcePanel self) {
            self.m_parent.ReturnAllChildren(self.m_prefab, ref self.m_items);
            foreach (GameObject separator in self.m_separators) {
                separator.SetActive(false);
                self.m_separatorPool.Push(separator);
            }
            self.m_separators.Clear();
        }

        [Restores(RP, "Set")]
        public static void Resource_Set(UIV_PlaceStructureResourcePanel self, PropActorType a_prop) {
            if (a_prop == null || a_prop.ConstructionCost == null || a_prop.ConstructionCost.Length == 0) {
                self.Deactivate(true);
                return;
            }
            self.Clear();
            for (int i = 0; i < a_prop.ConstructionCost.Length; i++) {
                UIV_PlaceStructureResourcePanelItem item = self.m_parent.CreatePooledChild(self.m_prefab, (Transform)self.m_container);
                item.Set(a_prop.ConstructionCost[i]); // inlined (with an inlined get_ConstructionCost)
                self.m_items.Add(item);
                if (i < a_prop.ConstructionCost.Length - 1) self.AddSeparator();
            }
            self.Activate(true);
        }

        [Restores(RP, "AddSeparator")]
        public static void Resource_AddSeparator(UIV_PlaceStructureResourcePanel self) {
            GameObject separator;
            if (self.m_separatorPool.Count > 0)
                separator = self.m_separatorPool.Pop();
            else
                separator = UnityEngine.Object.Instantiate(self.m_separator, self.m_container, true);
            separator.SetActive(true);
            separator.transform.SetAsLastSibling();
            self.m_separators.Add(separator);
        }

        [Restores(RI, "Set")]
        public static void ResourceItem_Set(UIV_PlaceStructureResourcePanelItem self, Recipe.Ingredient a_ingredient) {
            self.Image.Load(IconModule.GetIcon((ActorType)a_ingredient.Item));
            self.Text.text = a_ingredient.Quantity.ToString();
        }

        // ================================================================ UIV_DesireItemRating
        // +0x20 m_iconImage, +0x28 m_starRatings, +0x30 m_preceedingSeparator.

        [Restores(DR, "Set")]
        public static void Rating_Set(UIV_DesireItemRating self, StatType_Desire a_stat, int a_statVal, bool a_showSep) {
            self.gameObject.SetActive(true);
            self.m_iconImage.Load(a_stat.Icon);
            // inlined GlobalVars_Stats.GetStarRatingForStat
            GlobalVars_Stats.StatValueMappings[] mappings = GlobalVars_Stats.Instance.m_statValueMappings;
            int stars = -1;
            for (int i = 0; i < mappings.Length; i++) {
                GlobalVars_Stats.StatValueMappings mapping = mappings[i];
                if (mapping.IsMatch(a_statVal)) {
                    stars = mapping.m_starValue;
                    break;
                }
            }
            int index = Mathf.Clamp(stars - 1, 0, self.m_starRatings.Length - 1);
            for (int i = 0; i < self.m_starRatings.Length; i++)
                self.m_starRatings[i].SetActive(index == i);
            if (self.m_preceedingSeparator != null)
                self.m_preceedingSeparator.SetActive(a_showSep);
        }

        [Restores(DR, "Clear")]
        public static void Rating_Clear(UIV_DesireItemRating self) {
            self.gameObject.SetActive(false);
            if (self.m_preceedingSeparator != null)
                self.m_preceedingSeparator.SetActive(false);
        }

        // ================================================================ UIV_PlaceStructureDesirePanel
        // +0x78 m_itemArray, +0x80 m_statMap. ActionsModule +0xB0 m_actions; ActionDefinition +0x120 OnCompleteDesire.m_mode,
        // +0x128 OnCompleteDesire.ExplicitValues; ExposedDesireModule +0x20 Desire.Stat, +0x28 Desire.Amount.

        static readonly FieldInfo s_applyValueTableData =
            typeof(Table<StatValueCollection.ApplyValue>).GetField("m_data", BindingFlags.Instance | BindingFlags.NonPublic);

        [Restores(DP, ".ctor")]
        public static void Desire_Ctor(UIV_PlaceStructureDesirePanel self) {
            self.m_statMap = new Dictionary<StatType_Desire, int>();
        }

        static void AddDesire(UIV_PlaceStructureDesirePanel self, StatType_Desire a_stat, int a_value) {
            if (!self.m_statMap.ContainsKey(a_stat))
                self.m_statMap.Add(a_stat, a_value);
            else
                self.m_statMap[a_stat] = Mathf.Max(self.m_statMap[a_stat], a_value);
        }

        [Restores(DP, "Set")]
        public static void Desire_Set(UIV_PlaceStructureDesirePanel self, PropActorType a_prop) {
            if (a_prop == null) {
                self.Deactivate(true);
                return;
            }
            self.m_statMap.Clear();
            ActionsModule actions = a_prop.GetModule<ActionsModule>();
            if (actions != null) {
                ActionsModule.ActionDefinition[] defs = ActionsModule.__f_m_actions(actions);
                for (int i = 0; i < defs.Length; i++) {
                    ActionsModule.ActionDefinition def = defs[i];
                    if (StatType_Desire.Desire.__f_m_mode(ref def.OnCompleteDesire) != StatType_Desire.Desire.EMode.Explicit) continue;
                    for (int j = 0; ; j++) {
                        // approx: Table<T>.Data (return m_data) is a stub in DWC.Core.Attributes.dll; read the field
                        StatValueCollection.ApplyValue[] values =
                            (StatValueCollection.ApplyValue[])s_applyValueTableData.GetValue(def.OnCompleteDesire.ExplicitValues);
                        if (j >= values.Length) break;
                        StatValueCollection.ApplyValue value = values[j];
                        if (value.Stat is StatType_Desire desire) {
                            if (value.Amount.TryResolve(out DataSourceValue<int>.Data amount, true))
                                AddDesire(self, desire, amount.Value);
                        }
                    }
                }
            }
            ExposedDesireModule exposed = a_prop.GetModule<ExposedDesireModule>();
            if (exposed != null && exposed.Desire.Stat is StatType_Desire exposedDesire) {
                if (exposed.Desire.Amount.TryResolve(out DataSourceValue<int>.Data amount, true))
                    AddDesire(self, exposedDesire, amount.Value);
            }
            int index = 0;
            int count = Mathf.Min(self.m_statMap.Count, self.m_itemArray.Length);
            foreach (KeyValuePair<StatType_Desire, int> pair in self.m_statMap) {
                self.m_itemArray[index].Set(pair.Key, pair.Value, index > 0);
                index++;
                if (index >= count) break;
            }
            if (index <= 0) {
                self.Deactivate(true);
                return;
            }
            for (int i = index; i < self.m_itemArray.Length; i++)
                self.m_itemArray[i].Clear(); // inlined
            self.Activate(true);
        }

        // ================================================================ UIV_ItemContainer
        // +0x78 m_iconPrefab, +0x80 m_iconContainer, +0x88 m_activeItems.

        [Restores(IC, ".ctor")]
        public static void Items_Ctor(UIV_ItemContainer self) {
            self.m_activeItems = new List<UIC_AddressableImage>();
        }

        [Restores(IC, "TryShow")]
        public static bool Items_TryShow(UIV_ItemContainer self, ActorType a_actor) {
            if (a_actor == null) return false;
            RecipeInventoryModule recipes = a_actor.GetModule<RecipeInventoryModule>(); // inlined HasModule<T>(out)
            if (recipes != null) {
                using (ThreadSafeListPool<ItemActorType>.Get(out List<ItemActorType> items)) {
                    bool hasData = GameDataManager.Instance.TryGetData<GameData_Inventory_Recipes>(out GameData_Inventory_Recipes data);
                    Recipe[] valid = recipes.ValidRecipes.m_collection;
                    for (int i = 0; i < valid.Length; i++) {
                        Recipe recipe = valid[i];
                        if (hasData && !data.IsDiscovered(recipe.GUID)) continue;
                        if (recipe.m_output is ItemActorType item) items.Add(item);
                    }
                    return self.Show(items);
                }
            }
            ForageModule forage = a_actor.GetModule<ForageModule>();
            if (forage != null)
                return self.TryShow(ForageModule.__f_m_forageProduce(forage));
            GrowModule grow = a_actor.GetModule<GrowModule>();
            if (grow == null) return false;
            if (GrowModule.__f_m_defaultDef(grow) == null) return false;
            return self.TryShow(GrowModule.__f_m_defaultDef(grow).m_produce);
        }

        [Restores(IC, "TryShow")]
        public static bool Items_TryShow(UIV_ItemContainer self, ProduceBase a_produceBase) {
            if (a_produceBase == null) return false;
            using (ThreadSafeListPool<ItemActorType>.Get(out List<ItemActorType> items))
            using (ThreadSafeListPool<IProduce>.Get(out List<IProduce> outputs)) {
                a_produceBase.GetAllPotentialOutputs(0, ref outputs);
                foreach (IProduce output in outputs) {
                    if (output is ItemActorType item) items.AddUnique(item); // inlined
                }
                return self.Show(items);
            }
        }

        [Restores(IC, "Show")]
        public static bool Items_Show(UIV_ItemContainer self, List<ItemActorType> a_items) {
            if (a_items.Count == 0) return false;
            self.m_parent.ReturnAllChildren(self.m_iconPrefab, ref self.m_activeItems);
            foreach (ItemActorType item in a_items) {
                UIC_AddressableImage image = self.m_parent.CreatePooledChild(self.m_iconPrefab, (Transform)self.m_iconContainer);
                image.Load(IconModule.GetIcon((ActorType)item));
                self.m_activeItems.Add(image);
            }
            return true;
        }
    }
}
