using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Common;
using Core.Common.Data;
using Core.Couriers;
using Core.Data;
using Core.GameLogic;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Localization.Components;
using Core.Managers;
using Core.Recipes;
using Core.TownInfo;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Components;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Menus.Phone.AppMenus.TownInfo;
using Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets;
using Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.Elements;
using Core.UI.Visuals;
using Core.UserIcons;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;
using ItemComp = Core.Actors.Modules.InventoryModuleBase<Core.Actors.Types.ItemActorType>.Component;
using RecipeComp = Core.Actors.Modules.InventoryModuleBase<Core.Recipes.Recipe>.Component;

namespace GGT.Recovery.Menus
{
    // Native: UIV_TownInfoItem.txt, UIV_SlotStatusWidget.txt, UIV_SlotStatusElement.txt, UIV_WorkerInfoWidget.txt,
    // UIV_BuildingTitle.txt, UIV_ItemStatWidget.txt, UIV_LocationWidget.txt, TIWElement.txt, TownInfoWidgetBase.txt
    // (objdis 0x1806e25c0 .. 0x1806e7b45).
    public static class R9PhoneInfoTownInfo
    {
        const string NS = "Core.UI.Menus.Phone.AppMenus.TownInfo.";
        const string ITEM = NS + "UIV_TownInfoItem";
        const string SLOTW = NS + "UIV_SlotStatusWidget";
        const string SLOTE = NS + "UIV_SlotStatusElement";
        const string WORKER = NS + "UIV_WorkerInfoWidget";
        const string TITLE = NS + "UIV_BuildingTitle";

        static ComponentManagerEvents Events => SingletonManager<ActorManager>.Instance.m_components.Events;

        // Inlined LocalizedTextComponent.Set(LocalizedString, ELocalPlayerId.None).
        static void SetText(LocalizedTextComponent a_label, LocalizedString a_text)
        {
            a_label.m_ownerIdentifier = ELocalPlayerId.None;
            a_label.m_text.Set(a_text);
            a_label.RefreshText();
        }

        // Inlined UIV_ActorBind.Clear.
        static void ClearBind(UIV_ActorBind a_bind)
        {
            if (UIV_ActorBind.__bf_BindTarget(a_bind) == -1) return;
            a_bind.RemoveBinds();
            UIV_ActorBind.__bf_BindTarget(a_bind) = -1;
        }

        // ---------------------------------------------------------------- trivial members

        [Restores(NS + "UIV_ItemStatWidget", ".ctor")]
        public static void ItemStat_Ctor(UIV_ItemStatWidget self)
        {
        }

        [Restores(NS + "UIV_LocationWidget", "RemoveBinds")]
        public static void Location_RemoveBinds(UIV_LocationWidget self)
        {
        }

        [Restores(NS + "UIV_LocationWidget", ".ctor")]
        public static void Location_Ctor(UIV_LocationWidget self)
        {
        }

        [Restores(NS + "Widgets.Elements.TIWElement", ".ctor")]
        public static void TIWElement_Ctor(TIWElement self)
        {
        }

        [Restores(NS + "Widgets.TownInfoWidgetBase", "BeforeRefreshInternal")]
        public static void WidgetBase_BeforeRefreshInternal(TownInfoWidgetBase self)
        {
        }

        [Restores(NS + "Widgets.TownInfoWidgetBase", ".ctor")]
        public static void WidgetBase_Ctor(TownInfoWidgetBase self)
        {
        }

        // ---------------------------------------------------------------- UIV_TownInfoItem

        [Restores(ITEM, "get_Height")]
        public static float Item_get_Height(UIV_TownInfoItem self)
        {
            if (!self.m_isOpen) return self.RectTransform.rect.height;
            float height = self.RectTransform.rect.height;
            return self.m_contentsContainer.rect.height + height;
        }

        [Restores(ITEM, "Open")]
        public static void Item_Open(UIV_TownInfoItem self)
        {
            if (self.m_isOpen) return;
            if (!self.m_infoApp.Registry.BuildOrRefreshWidgets(self)) return;
            self.m_isOpen = true;
            self.m_contentsContainer.gameObject.SetActive(true);
            self.m_infoApp.RefreshLayout(true);
        }

        [Restores(ITEM, "Close")]
        public static void Item_Close(UIV_TownInfoItem self)
        {
            if (!self.m_isOpen) return;
            self.m_infoApp.Registry.DeactivateWidgets(self);
            self.m_isOpen = false;
            self.m_contentsContainer.gameObject.SetActive(false);
            self.m_infoApp.RefreshLayout(true);
        }

        [Restores(ITEM, "ToggleOpen")]
        public static void Item_ToggleOpen(UIV_TownInfoItem self)
        {
            if (!self.m_isOpen) self.Open(); // both inlined natively
            else self.Close();
        }

        [Restores(ITEM, "INPUT_OnSubmitInternal")]
        public static void Item_INPUT_OnSubmitInternal(UIV_TownInfoItem self)
        {
            self.ToggleOpen(); // inlined natively
        }

        [Restores(ITEM, "OnTakenFromPoolInternal")]
        public static void Item_OnTakenFromPoolInternal(UIV_TownInfoItem self)
        {
            self.Group.alpha = 1f;
            self.Group.interactable = true;
            self.Group.blocksRaycasts = true;
        }

        [Restores(ITEM, "OnReturnToPoolInternal")]
        public static void Item_OnReturnToPoolInternal(UIV_TownInfoItem self)
        {
            self.__base_OnReturnToPoolInternal();
            if (self.m_data != null)
                self.m_data.OnDataUpdated.RemoveListener(new Action(self.EVENT_OnDataUpdated));
            self.m_data = null;
            self.m_infoApp.Registry.ClearWidgets(self);
            ClearBind(self.m_locationWidget);
            self.Group.alpha = 0f;
            self.Group.interactable = false;
            self.Group.blocksRaycasts = false;
        }

        [Restores(ITEM, "Bind")]
        public static void Item_Bind(UIV_TownInfoItem self, UIMenu_PhoneApp_TownInfo a_infoApp, TownInfoRuntimeData.ESection a_section,
            int a_index, TownInfoRuntimeData.SectionData a_data)
        {
            if (self.m_data != null)
            {
                self.m_data.OnDataUpdated.RemoveListener(new Action(self.EVENT_OnDataUpdated));
                self.m_infoApp.m_townInfoDataViewer.StopWatching(self.m_data); // inlined natively
            }
            self.m_isOpen = false;
            self.m_contentsContainer.gameObject.SetActive(false);
            self.m_infoApp = a_infoApp;
            self.m_section = a_section;
            self.m_index = a_index;
            self.m_data = a_data;

            if (a_data is TownInfoRuntimeData.ActorData actorData)
            {
                self.m_locationWidget.Bind(actorData.Id);
                self.m_locationWidget.Activate(true);
            }
            else
            {
                self.m_locationWidget.Deactivate(true);
            }

            self.m_slotStatusWidget.TryBind(self.m_data);
            self.m_workerWidget.TryBind(self.m_data);
            self.m_itemStatWidget.TryBind(self.m_data);

            if (a_data is TownInfoRuntimeData.ItemData itemData)
            {
                self.m_tagIcons.EvaluateFromActorItemType(itemData.Item);
                self.m_tagIcons.Activate(true);
            }
            else
            {
                self.m_tagIcons.Deactivate(true);
            }

            SetText(self.m_label, a_data.DisplayName);
            self.m_commonIcon.SetSprite(a_data.Icon);
            a_data.OnDataUpdated.AddListener(new Action(self.EVENT_OnDataUpdated));

            bool alert = self.m_data.HasActiveAlert; // inlined EVENT_OnDataUpdated
            self.m_alertContainerFG.SetActive(alert);
            self.m_alertContainerBG.SetActive(alert);
        }

        [Restores(ITEM, "EVENT_OnDataUpdated")]
        public static void Item_EVENT_OnDataUpdated(UIV_TownInfoItem self)
        {
            bool alert = self.m_data.HasActiveAlert;
            self.m_alertContainerFG.SetActive(alert);
            self.m_alertContainerBG.SetActive(alert);
        }

        [Restores(ITEM, "Refresh")]
        public static void Item_Refresh(UIV_TownInfoItem self)
        {
            if (self.m_itemStatWidget.IsActive() && self.m_itemStatWidget.BindTarget != null)
            {
                UIV_ItemStatWidget widget = self.m_itemStatWidget; // inlined UIV_ItemStatWidget.Refresh
                if (widget.BindTarget != null) widget.BindsChanged();
            }
            bool alert = self.m_data.HasActiveAlert; // inlined EVENT_OnDataUpdated
            self.m_alertContainerFG.SetActive(alert);
            self.m_alertContainerBG.SetActive(alert);
        }

        [Restores(ITEM, "RefreshVisibility")]
        public static void Item_RefreshVisibility(UIV_TownInfoItem self)
        {
            if (self.m_data == null) return;
            bool visible = UIHelper.IsVisible(self);
            if (self.m_wasVisible)
            {
                if (visible) return;
                self.m_infoApp.m_townInfoDataViewer.StopWatching(self.m_data);
                self.m_wasVisible = false;
                return;
            }
            if (!visible) return;
            self.m_infoApp.m_townInfoDataViewer.StartWatching(self.m_data); // inlined natively
            self.m_wasVisible = true;
            self.Refresh(); // inlined natively
        }

        [Restores(ITEM, ".ctor")]
        public static void Item_Ctor(UIV_TownInfoItem self)
        {
        }

        // ---------------------------------------------------------------- UIV_SlotStatusWidget

        [Restores(SLOTW, "CanBind")]
        public static bool SlotW_CanBind(UIV_SlotStatusWidget self, UIV_SlotStatusWidget.ISlotOwner a_value)
        {
            return a_value.OwnerRootId > 0;
        }

        [Restores(SLOTW, "OnDeactivateInternal")]
        public static void SlotW_OnDeactivateInternal(UIV_SlotStatusWidget self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.m_parent.ReturnAllChildren(self.m_elementPrefab, ref self.m_elements);
        }

        [Restores(SLOTW, "AddBinds")]
        public static void SlotW_AddBinds(UIV_SlotStatusWidget self)
        {
            self.CreateSlotItems(self.BindTarget.OwnerRootId);
        }

        [Restores(SLOTW, "RemoveBinds")]
        public static void SlotW_RemoveBinds(UIV_SlotStatusWidget self)
        {
        }

        [Restores(SLOTW, "CreateSlotItems")]
        public static void SlotW_CreateSlotItems(UIV_SlotStatusWidget self, int a_slotOwner)
        {
            self.m_parent.ReturnAllChildren(self.m_elementPrefab, ref self.m_elements);
            if (!Core.Actors.Modules.ManagerModule.CanManage(a_slotOwner)) return;

            using (ThreadSafeListPool<ManageGroup>.Get(out List<ManageGroup> groups))
            using (ThreadSafeDictionaryPool<Type, HashSet<int>>.Get(out Dictionary<Type, HashSet<int>> subscribeGroups))
            {
                Core.Actors.Modules.ManagerModule.GetManagement(a_slotOwner, ref groups, ref subscribeGroups, true);
                for (int i = 0; i < groups.Count; i++)
                {
                    ManageGroup group = groups[i];
                    if (!self.TryGetSprite(group, out Sprite sprite, out Color colour)) continue; // inlined natively
                    UIV_SlotStatusElement element = self.m_parent.CreatePooledChild(self.m_elementPrefab, self.m_itemContainer);
                    element.Set(group, sprite, colour);
                    self.m_elements.Add(element);
                }

                float x = 0f;
                for (int i = 0; i < self.m_elements.Count; i++)
                {
                    UIV_SlotStatusElement element = self.m_elements[i];
                    RectTransform rectTransform = element.RectTransform;
                    Rect rect = element.RectTransform.rect;
                    rectTransform.anchoredPosition = new Vector2(x - i * rect.width, x);
                }
            }
        }

        [Restores(SLOTW, "TryGetSprite")]
        public static bool SlotW_TryGetSprite(UIV_SlotStatusWidget self, ManageGroup a_group, out Sprite a_sprite, out Color a_colour)
        {
            Type managedType = a_group.ManagedType;
            UIV_SlotStatusWidget.SlotStyle[] styles = self.m_styles;
            for (int i = 0; i < styles.Length; i++)
            {
                UIV_SlotStatusWidget.SlotStyle style = styles[i];
                TypeRef[] types = style.Types;
                for (int j = 0; j < types.Length; j++)
                {
                    if (!managedType.InheritsFrom(types[j].Type)) continue; // inlined TypeRef.get_Type (reads m_type)
                    a_sprite = style.EmptySlotIcon;
                    a_colour = style.Colour;
                    return true;
                }
            }
            a_colour = new Color(1f, 1f, 1f, 1f);
            a_sprite = null;
            return false;
        }

        [Restores(SLOTW, ".ctor")]
        public static void SlotW_Ctor(UIV_SlotStatusWidget self)
        {
            self.m_elements = new List<UIV_SlotStatusElement>();
        }

        // ---------------------------------------------------------------- UIV_SlotStatusElement

        [Restores(SLOTE, "OnDeactivateInternal")]
        public static void SlotE_OnDeactivateInternal(UIV_SlotStatusElement self, bool a_saveDesiredState)
        {
            if (a_saveDesiredState && self.m_desiredActiveState != UIBehaviour.EState.None) // inlined base
                self.m_desiredActiveState = UIBehaviour.EState.False;
            self.m_addressableImage.StateHide();
        }

        [Restores(SLOTE, "Set")]
        public static void SlotE_Set(UIV_SlotStatusElement self, ManageGroup a_details, Sprite a_sprite, Color a_colour)
        {
            if (self.m_defaultUnfilledSprite == null)
                self.m_defaultUnfilledSprite = self.m_imageUnfilled.sprite;

            self.m_lock.SetActive(a_details.IsBlocked || a_details.IsLocked);

            if (a_details.IsManaged && a_details.TryGetManaged(out IManaged managed))
            {
                self.m_imageFilled.gameObject.SetActive(true);
                self.m_imageUnfilled.gameObject.SetActive(false);

                // Interface thunk 0x180014D90: loads TypeInfo Core.Actors.IManaged (0x184D60200) and dispatches
                // interface slot 8 = GetEquippedIcon (IManaged method order in the native dump).
                AssetReferenceSprite icon = managed.GetEquippedIcon(a_details.SlotId);
                if (icon == null)
                {
                    self.m_addressableImage.StateHide();
                }
                else
                {
                    self.m_addressableImage.Load(icon);
                    self.m_addressableImage.StateShow();
                }

                if (managed is RecipeComp recipeC)
                {
                    if (RecipeComp.__f_m_slots(ref recipeC).TryGetValue(a_details.SlotId, out Recipe recipe))
                    {
                        self.m_iconTags.Activate(true);
                        self.m_iconTags.EvaluateFromActorItemType(recipe.m_output as ItemActorType);
                        return;
                    }
                }
                if (managed is ItemComp itemC && ItemComp.__f_m_slots(ref itemC).TryGetValue(a_details.SlotId, out ItemActorType item))
                {
                    self.m_iconTags.Activate(true);
                    self.m_iconTags.EvaluateFromActorItemType(item);
                    return;
                }
                self.m_iconTags.Deactivate(true);
                return;
            }

            self.m_imageFilled.gameObject.SetActive(false);
            self.m_imageUnfilled.sprite = a_sprite != null ? a_sprite : self.m_defaultUnfilledSprite;
            self.m_imageUnfilled.color = a_colour;
            self.m_imageUnfilled.gameObject.SetActive(true);
            self.m_iconTags.Deactivate(true);
            self.m_addressableImage.StateHide();
        }

        [Restores(SLOTE, ".ctor")]
        public static void SlotE_Ctor(UIV_SlotStatusElement self)
        {
        }

        // ---------------------------------------------------------------- UIV_WorkerInfoWidget

        [Restores(WORKER, "CanBind")]
        public static bool Worker_CanBind(UIV_WorkerInfoWidget self, TownInfoRuntimeData.ActorData a_value)
        {
            return ScheduleModule.Component.Components.Has(a_value.Id);
        }

        [Restores(WORKER, "AddBinds")]
        public static void Worker_AddBinds(UIV_WorkerInfoWidget self)
        {
            self.m_topLabel.text = "";
            self.m_bottomLabel.text = "";
            if (!CourierComponent.Components.Has(self.BindTarget.Id))
            {
                self.m_isCourier = false;
            }
            else
            {
                self.m_isCourier = true;
                Events.AddEventListener<CourierComponent>(self.BindTarget.Id,
                    new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_ComponentUpdated));
            }
            Events.AddEventListener<ScheduleModule.Component>(self.BindTarget.Id,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_ComponentUpdated));
        }

        [Restores(WORKER, "RemoveBinds")]
        public static void Worker_RemoveBinds(UIV_WorkerInfoWidget self)
        {
            if (self.m_isCourier)
            {
                Events.RemoveEventListener<CourierComponent>(self.BindTarget.Id,
                    new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_ComponentUpdated));
            }
            Events.RemoveEventListener<ScheduleModule.Component>(self.BindTarget.Id,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_ComponentUpdated));
        }

        [Restores(WORKER, "EVENT_ComponentUpdated")]
        public static void Worker_EVENT_ComponentUpdated(UIV_WorkerInfoWidget self, int a_actorId)
        {
            self.BindsChanged();
        }

        [Restores(WORKER, "BindsChanged")]
        public static void Worker_BindsChanged(UIV_WorkerInfoWidget self)
        {
            if (!ScheduleModule.Component.Components.TryGet(self.BindTarget.Id, out ScheduleModule.Component scheduleC)) return;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.BindTarget.Id, out Actor _)) return;

            if (self.TryGetDescriptionFromLogic(out LocalizedString description, out int descriptionOwner))
            {
                self.m_topLabel.text = description.GetTranslation(ELocalPlayerId.None);
                self.m_bottomLabel.text = ActorUtils.GetActorName(descriptionOwner, false).GetTranslation(ELocalPlayerId.None);
                return;
            }

            if (scheduleC.ActiveLogicId <= 0) return;
            if (!LogicComponent.Components.TryGet(scheduleC.ActiveLogicId, out LogicComponent logicC)) return;

            ActionArchetype archetype = scheduleC.LastActiveAction.Archetype;
            if (archetype != null)
                self.m_topLabel.text = scheduleC.LastActiveAction.Archetype.ActionDescription.GetTranslation(ELocalPlayerId.None);
            else
                self.m_topLabel.text = "";

            if (logicC.OwnerId == self.BindTarget.Id
                || !SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(logicC.OwnerId, out Actor _))
            {
                self.m_bottomLabel.text = "";
                return;
            }
            self.m_bottomLabel.text = ActorUtils.GetActorName(logicC.OwnerId, false).GetTranslation(ELocalPlayerId.None);
        }

        [Restores(WORKER, "TryGetDescriptionFromLogic")]
        public static bool Worker_TryGetDescriptionFromLogic(UIV_WorkerInfoWidget self, out LocalizedString a_string, out int a_ownerId)
        {
            a_string = default;
            a_ownerId = -1;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.BindTarget.Id, out Actor actor)) return false;
            if (!actor.TryGetChild<LogicActorType>(out Actor child)) return false;
            if (!LogicComponent.Components.TryGet(child.Id, out LogicComponent logicC)) return false;
            if (logicC.VariableGroup == null) return false;
            LogicGroup group = logicC.VariableGroup.Group;
            if (group == null) return false;
            if (!logicC.VariableGroup.Group.OverrideActionDescription.Override) return false;
            a_string = OverrideValue<LocalizedString>.__f_m_value(ref logicC.VariableGroup.Group.OverrideActionDescription);
            a_ownerId = logicC.OwnerId;
            return true;
        }

        [Restores(WORKER, ".ctor")]
        public static void Worker_Ctor(UIV_WorkerInfoWidget self)
        {
        }

        // ---------------------------------------------------------------- UIV_BuildingTitle

        [Restores(TITLE, "AddBinds")]
        public static void Title_AddBinds(UIV_BuildingTitle self)
        {
            self.m_location.Bind(self.BindTarget);
            self.CalculateBindTarget(); // inlined natively
            self.Refresh();
        }

        [Restores(TITLE, "RemoveBinds")]
        public static void Title_RemoveBinds(UIV_BuildingTitle self)
        {
            ClearBind(self.m_location);
        }

        [Restores(TITLE, "CalculateBindTarget")]
        public static void Title_CalculateBindTarget(UIV_BuildingTitle self)
        {
            self.m_displayTarget = self.BindTarget;
            if (!OwnerModule.Component.Components.TryGet(self.BindTarget, out OwnerModule.Component ownerC)) return;
            if (!ownerC.Source.OwnZoneTasks) return;
            if (!UserIconModule.TryGetIconOwner(self.BindTarget, out int iconOwner)) return;
            self.m_displayTarget = iconOwner;
        }

        [Restores(TITLE, "Refresh")]
        public static void Title_Refresh(UIV_BuildingTitle self)
        {
            if (self.m_titleTransform == null)
                self.m_titleTransform = self.m_title.transform as RectTransform;

            SetText(self.m_title, ActorUtils.GetActorName(self.m_displayTarget, true));

            // Inlined user icon lookup: the actor's own icon ref, else the module's default icon ref.
            AssetReferenceSprite icon = null;
            int target = self.m_displayTarget;
            if (target > 0 && UserIconModule.Component.Components.TryGet(target, out UserIconModule.Component iconC))
            {
                UserIconCollection.Data data;
                if (iconC.IconRef.TryResolve(out data, false)
                    || (iconC.Source != null && iconC.Source.DefaultIconRef.TryResolve(out data, false)))
                {
                    icon = data.Value;
                }
            }

            if (icon == null)
            {
                self.m_icon.StateHide();
                self.m_titleTransform.offsetMin = new Vector2(0f, 0f);
                return;
            }

            self.m_icon.Load(icon); // approx: inlined UIC_AddressableImage.Load(AssetReferenceSprite) (restored; same statements incl. the inlined AddressableLoad.Load)
            self.m_icon.StateShow();
            RectTransform titleTransform = self.m_titleTransform;
            Rect rect = self.m_icon.RectTransform.rect;
            titleTransform.offsetMin = new Vector2(rect.width + self.m_labelOffset, 0f);
        }

        [Restores(TITLE, ".ctor")]
        public static void Title_Ctor(UIV_BuildingTitle self)
        {
        }
    }
}
