// Round 9 (storage area): Core.UI.Menus.Storage.UIMenu_Storage (+ TabData), restored from native code.
using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Cameras;
using Core.Cameras.Solvers;
using Core.Commands;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Recipes;
using Core.UI;
using Core.UI.Menus.Cards;
using Core.UI.Menus.Storage;
using Core.UI.Visuals.TabGroup;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using LookAtSolver = Core.Cameras.Solvers.SmoothedLookAtCameraPreferences.Solver;

namespace GGT.Recovery.Menus
{
    public static class R9StorageMenu
    {
        const string T = "Core.UI.Menus.Storage.UIMenu_Storage";

        // Inlined LevelPosition.WorldPosition getter.
        static Vector3 WorldPosition(ref PositionModule.Component a_posC)
        {
            ref LevelPosition lp = ref PositionModule.Component.__f_m_levelPosition(ref a_posC);
            return LevelPosition.__f_m_localOffsetRotation(ref lp) == 0 ? lp.RawWorldPosition : lp.RotatedWorldPosition;
        }

        // Inlined UIV_TabGroup.ClearTabs(false).
        static void ClearTabs(UIV_TabGroup a_group)
        {
            a_group.m_parent.ReturnAllChildren(a_group.m_tabPrefab, ref a_group.m_tabs);
            a_group.RefreshPrompts();
        }

        static InputAction ToggleLockAction(PlayerInputActions a_actions)
        {
            // inlined InputActions.UI_Inventory.ToggleLock
            return DWC_Input.__f_m_UI_Inventory_ToggleLock(PlayerInputActions.__bf_InputActions(a_actions));
        }

        // ------------------------------------------------------------------ TabData

        [Restores("Core.UI.Menus.Storage.UIMenu_Storage/TabData", "get_Colour")]
        public static Color TabData_get_Colour(ref UIMenu_Storage.TabData self)
        {
            return new Color(1f, 1f, 1f, 1f);
        }

        [Restores("Core.UI.Menus.Storage.UIMenu_Storage/TabData", ".ctor")]
        public static void TabData_Ctor(ref UIMenu_Storage.TabData self, int a_actorId, float a_score, AssetReferenceSprite a_fallbackSprite)
        {
            self.ActorId = a_actorId;
            UIMenu_Storage.TabData.__bf_Sprite(ref self) = IconModule.GetIconOrElse(a_actorId, a_fallbackSprite);
            self.Score = a_score;
        }

        // ------------------------------------------------------------------ UIMenu_Storage

        [Restores(T, ".ctor")]
        public static void Ctor(UIMenu_Storage self)
        {
            self.m_actorCache = new List<Actor>();
            self.m_recipeCards = new List<UIV_RecipeCard>();
        }

        [Restores(T, ".cctor")]
        public static void Cctor()
        {
            UIMenu_Storage.s_processed = new HashSet<int>();
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_Storage self)
        {
            self.__base_RegisterEventsInternal();
            SingletonManager<ActorManager>.Instance.OnActorDestroying.AddListener(self.OnActorDestroyed);
            self.m_playerStorage.OnListUpdated.AddListener(self.OnListUpdated);
            self.m_rightStorage.OnListUpdated.AddListener(self.OnListUpdated);
            self.m_rightTabGroup.OnTabSelected.AddListener(self.INPUT_OnTabSelected);
            self.m_playerStorage.OnItemSelected.AddListener(self.INPUT_OnItemSelected);
            self.m_playerStorage.OnItemSubmitted.AddListener(self.INPUT_OnItemSubmitted);
            self.m_rightStorage.OnItemSelected.AddListener(self.INPUT_OnItemSelected);
            self.m_rightStorage.OnItemSubmitted.AddListener(self.INPUT_OnItemSubmitted);
            PlayerInputActions actions = self.OwnerPlayer.m_actions;
            actions.AddEventListener(ToggleLockAction(actions), self.INPUT_Lock, PlayerInputActions.EEventType.PERFORMED, false);
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_Storage self)
        {
            self.__base_DeregisterEventsInternal();
            SingletonManager<ActorManager>.Instance.OnActorDestroying.RemoveListener(self.OnActorDestroyed);
            self.m_playerStorage.OnListUpdated.RemoveListener(self.OnListUpdated);
            self.m_rightStorage.OnListUpdated.RemoveListener(self.OnListUpdated);
            self.m_rightTabGroup.OnTabSelected.RemoveListener(self.INPUT_OnTabSelected);
            self.m_playerStorage.OnItemSelected.RemoveListener(self.INPUT_OnItemSelected);
            self.m_playerStorage.OnItemSubmitted.RemoveListener(self.INPUT_OnItemSubmitted);
            self.m_rightStorage.OnItemSelected.RemoveListener(self.INPUT_OnItemSelected);
            self.m_rightStorage.OnItemSubmitted.RemoveListener(self.INPUT_OnItemSubmitted);
            PlayerInputActions actions = self.OwnerPlayer.m_actions;
            actions.RemoveEventListener(ToggleLockAction(actions), self.INPUT_Lock, PlayerInputActions.EEventType.PERFORMED, false);
        }

        [Restores(T, "INPUT_OnTabSelected")]
        public static void INPUT_OnTabSelected(UIMenu_Storage self, int a_tabIndex, UIV_Tab.IBaseData a_tabData)
        {
            if (self.m_lastActiveList != null && self.m_lastActiveList == self.m_rightStorage)
                self.m_rightStorage.ClearSelection(); // inlined natively
            UIMenu_Storage.TabData tab = (UIMenu_Storage.TabData)a_tabData;
            self.m_rightStorage.SetStorage(self.OwnerActorId, tab.ActorId, "", true);
            self.TryFocusCamera(tab.ActorId);
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_Storage self, bool a_saveDesiredState)
        {
            // native inlines ActionMapMenu.OnActivateInternal (UIMenuController.OnActivateInternal + PushMap)
            self.__base_OnActivateInternal(a_saveDesiredState);
            PlayerCamera camera = self.GetPlayerCamera();
            float pan = 0f;
            PlayerCameraSolver solver = camera.Solver;
            if (PlayerCameraSolver.__bf_ActiveSolver(solver) is OrbitCameraPreferences.Solver orbit)
                pan = OrbitCameraPreferences.Solver.__f_m_pan(orbit);
            CameraTransition transition = default;
            transition.Transition = CameraTransition.E_CameraTransition.EaseIn;
            transition.TransitionTime = 0.3f;
            if (PlayerCameraSolver.__f_m_solvers(solver).TryGetValue("FOCUS", out CameraSolver focus))
            {
                solver.PushSolver(focus, transition);
                self.m_focusSolver = focus as LookAtSolver;
                LookAtSolver.__f_m_orbit(self.m_focusSolver) = pan * -1f;
            }
            else
            {
                self.m_focusSolver = null;
            }
            self.m_playerStorage.SetComparison(self.m_rightStorage); // inlined natively
            self.m_rightStorage.SetComparison(self.m_playerStorage); // inlined natively
            self.m_playerStorage.RefreshLayout(false);
            self.m_rightStorage.RefreshLayout(false);
            self.Build();
        }

        [Restores(T, "DoLateUpdateInternal")]
        public static void DoLateUpdateInternal(UIMenu_Storage self, float a_deltaTime)
        {
            self.__base_DoLateUpdateInternal(a_deltaTime);
            if (self.m_pendingResume) self.ResumeSelection();
        }

        [Restores(T, "OnDeactivateAction")]
        public static void OnDeactivateAction(UIMenu_Storage self)
        {
            self.__base_OnDeactivateAction();
            ClearTabs(self.m_rightTabGroup);
        }

        [Restores(T, "Build")]
        public static void Build(UIMenu_Storage self)
        {
            ClearTabs(self.m_rightTabGroup);
            self.InitWithPlayer(self.OwnerActorId);
            int focusId = self.m_rightTabGroup.m_tabs.Count > 0 ? self.m_rightStorage.m_storageId : self.OwnerActorId;
            self.TryFocusCamera(focusId);
            self.m_playerStorage.RefreshItems();
            self.m_rightStorage.RefreshItems();
            self.m_rightStorage.Connect(self.m_playerStorage, null);
            self.m_playerStorage.Connect(null, self.m_rightStorage);
            if (self.m_eventRegistration && self.m_focus == UIBehaviour.EState.True)
                self.ResumeSelection();
        }

        [Restores(T, "OnFocusSetInternal")]
        public static void OnFocusSetInternal(UIMenu_Storage self)
        {
            self.ResumeSelection();
        }

        [Restores(T, "TryFocusCamera")]
        public static void TryFocusCamera(UIMenu_Storage self, int a_actorId)
        {
            if (self.m_focusSolver == null) return;
            if (a_actorId <= 0) a_actorId = self.OwnerActorId;
            // inlined solver target change: remember the current pose, look at the actor, restart the blend
            LookAtSolver solver = self.m_focusSolver;
            LookAtSolver.__f_m_previousPosition(solver) = CameraSolver.__bf_Position(solver);
            LookAtSolver.__f_m_previousRotation(solver) = CameraSolver.__bf_Rotation(solver);
            LookAtSolver.Target target = default;
            target.ActorTarget = a_actorId;
            target.UseCentreBounds = true;
            target.WorldTarget = Vector3.zero;
            LookAtSolver.Target.__f_m_mode(ref target) = LookAtSolver.Target.EMode.Actor;
            LookAtSolver.__f_m_currentTarget(solver) = target;
            LookAtSolver.__f_m_blendTime(solver) = 0f;
            LookAtSolver.__f_m_isBlending(solver) = true;
        }

        [Restores(T, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIMenu_Storage self, bool a_saveDesiredState)
        {
            // native inlines ActionMapMenu.OnDeactivateInternal (UIMenuController.OnDeactivateInternal + PopMap)
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.m_pendingResume = false;
            self.ReturnAllChildren(self.m_recipeCardPrefab, ref self.m_recipeCards);
            if (self.m_focusSolver == null) return;
            PlayerCameraSolver solver = self.GetPlayerCamera().Solver;
            CameraTransition transition = default;
            transition.Transition = CameraTransition.E_CameraTransition.EaseOut;
            transition.TransitionTime = 0.3f;
            solver.PopSolver(self.m_focusSolver, transition);
        }

        [Restores(T, "CanManage")]
        public static bool CanManage(int a_target, int a_agent, out StorageModule.Component a_storageC)
        {
            a_storageC = default;
            if (a_target == a_agent) return false;
            if (StorageModule.Component.Components.TryGet(a_target, out a_storageC))
                return UIMenu_Storage.HasPermissions(a_agent, a_storageC);

            ActorType type = SingletonManager<ActorManager>.Instance.GetActorType(a_target);
            if (!(type is BuildingFitoutActorType) && !(type is BuildingShellActorType)
                && InventoryModuleHelper.TryGetRecipeInventory(a_target, out InventoryModuleBase<Recipe>.Component inventoryC))
            {
                StorageModule.Component.Components.TryGet(inventoryC.GetInputStorage().Id, out a_storageC);
                if (UIMenu_Storage.HasPermissions(a_agent, a_storageC)) return true;
                StorageModule.Component.Components.TryGet(inventoryC.GetOutputStorage().Id, out a_storageC);
                if (UIMenu_Storage.HasPermissions(a_agent, a_storageC)) return true;
                return false;
            }

            if (SingletonManager<ActorManager>.Instance.GetActorType(a_target) is VehicleActorType
                && StorageModule.Component.Components.TryGetInChildren(a_target, out a_storageC, out int _))
            {
                return UIMenu_Storage.HasPermissions(a_agent, a_storageC);
            }
            return false;
        }

        [Restores(T, "HasPermissions")]
        public static bool HasPermissions(int a_agent, StorageModule.Component a_storageC)
        {
            StorageModule source = a_storageC.Source;
            if (StorageModule.__f_m_addDefaultActions(source) || StorageModule.__f_m_canInspect(source))
            {
                if (a_storageC.CanAgentDeposit(a_agent)) return true;
                if (a_storageC.CanAgentWithdraw(a_agent)) return true;
            }
            return false;
        }

        [Restores(T, "InitWithPlayer")]
        public static void InitWithPlayer(UIMenu_Storage self, int a_playerId)
        {
            self.m_playerStorage.SetStorage(self.OwnerActorId, a_playerId, "", false);
            PositionModule.Component playerPosC = PositionModule.Component.Components.Get(a_playerId);
            RotationModule.Component playerRotC = RotationModule.Component.Components.Get(a_playerId);
            Vector3 playerPosition = WorldPosition(ref playerPosC);

            self.m_actorCache.Clear();
            SingletonManager<ActorManager>.Instance.GetActorsSpatial(
                PositionModule.Component.__f_m_levelPosition(ref playerPosC), 1, ref self.m_actorCache, typeof(StorageModule.Component));

            List<UIMenu_Storage.TabData> tabs = new List<UIMenu_Storage.TabData>();
            UIMenu_Storage.s_processed.Clear();
            foreach (Actor actor in self.m_actorCache)
            {
                if (!UIMenu_Storage.s_processed.Add(actor.Id)) continue;
                if (!UIMenu_Storage.CanManage(actor.Id, a_playerId, out StorageModule.Component storageC)) continue;
                PositionModule.Component storagePosC = PositionModule.Component.Components.Get(storageC.ActorId);
                Vector3 storagePosition = WorldPosition(ref storagePosC);
                float score = PotentialPosition.CalculateScore(storagePosition, playerPosition, playerRotC.Heading, -1f, false);
                // inlined TabData constructor
                tabs.Add(new UIMenu_Storage.TabData(actor.Id, score, self.m_rightStorage.m_storageStyle.Sprite));
            }

            self.m_actorCache.Clear();
            SingletonManager<ActorManager>.Instance.GetActorsOfTypeSpatial<ItemActorType>(
                PositionModule.Component.__f_m_levelPosition(ref playerPosC), 1, ref self.m_actorCache, true);
            for (int i = self.m_actorCache.Count - 1; i >= 0; i--)
            {
                if (Actor.ActorHasParent(self.m_actorCache[i].Id))
                    self.m_actorCache.RemoveAt(i);
            }

            if (self.m_showGround || tabs.Count == 0)
            {
                // inlined TabData constructor
                tabs.Add(new UIMenu_Storage.TabData(0, 0f, self.m_rightStorage.m_groundStyle.Sprite));
            }

            self.m_rightTabGroup.gameObject.SetActive(tabs.Count > 1);
            if (tabs.Count == 0)
            {
                self.m_rightStorage.Deactivate(true);
                return;
            }

            self.SortTabs(ref tabs);
            foreach (UIMenu_Storage.TabData tabData in tabs)
            {
                UIV_Tab tab = self.m_rightTabGroup.AddTab(tabData);
                bool alert = false;
                if (StorageModule.Component.Components.TryGet(tabData.ActorId, out StorageModule.Component tabStorageC))
                    alert = StorageModule.__f_m_storageType(tabStorageC.Source) == StorageModule.EStorageType.Inventory_Input;
                tab.SetAlert(alert);
            }
            self.m_rightStorage.Activate(true);
            self.m_rightTabGroup.SetTab(0);
            self.INPUT_OnTabSelected(0, self.m_rightTabGroup.m_tabs[0].Data);
        }

        [Restores(T, "SortTabs")]
        public static void SortTabs(UIMenu_Storage self, ref List<UIMenu_Storage.TabData> a_data)
        {
            // native closure <>c__DisplayClass36_0 captures the owner's ActionTargetModule.Component
            ActionTargetModule.Component actionTargetC = ActionTargetModule.Component.Components.Get(self.OwnerActorId);
            a_data.Sort((a, b) =>
            {
                if (a.ActorId == actionTargetC.LastValidTarget) return -1;
                if (b.ActorId == actionTargetC.LastValidTarget) return 1;
                if (Mathf.Abs(a.Score - b.Score) < Mathf.Epsilon)
                {
                    StorageModule.Component storageA = StorageModule.Component.Components.Get(a.ActorId);
                    StorageModule.Component storageB = StorageModule.Component.Components.Get(b.ActorId);
                    StorageModule.EStorageType typeA = StorageModule.__f_m_storageType(storageA.Source);
                    StorageModule.EStorageType typeB = StorageModule.__f_m_storageType(storageB.Source);
                    return typeA.CompareTo(typeB);
                }
                return b.Score.CompareTo(a.Score);
            });
        }

        [Restores(T, "OnListUpdated")]
        public static void OnListUpdated(UIMenu_Storage self)
        {
            self.m_playerStorage.RefreshItems();
            self.m_rightStorage.RefreshItems();
            self.m_rightStorage.Connect(self.m_playerStorage, null);
            self.m_playerStorage.Connect(null, self.m_rightStorage);
            if (self.m_eventRegistration && self.m_focus == UIBehaviour.EState.True)
                self.ResumeSelection();
        }

        [Restores(T, "ContainsStorage")]
        public static bool ContainsStorage(UIMenu_Storage self, int a_actorId)
        {
            foreach (UIV_Tab tab in self.m_rightTabGroup.m_tabs)
            {
                UIMenu_Storage.TabData data = (UIMenu_Storage.TabData)tab.Data;
                int actorId = data.ActorId;
                int storageId = UIV_StorageList.GetStorageId(actorId, "");
                if (actorId == a_actorId || storageId == a_actorId) return true;
            }
            return false;
        }

        [Restores(T, "OnActorDestroyed")]
        public static void OnActorDestroyed(UIMenu_Storage self, int a_actorId)
        {
            if (!self.ContainsStorage(a_actorId)) return;
            if (self.m_rightTabGroup.m_tabs.Count > 1)
            {
                self.Build();
                return;
            }
            self.m_rightStorage.ClearEvents();
            self.OwnerPlayer.m_uiStack.Close(self);
        }

        [Restores(T, "ResumeSelection")]
        public static void ResumeSelection(UIMenu_Storage self)
        {
            if (Time.frameCount < self.m_openFrame + 10)
            {
                self.m_pendingResume = true;
                return;
            }
            self.m_pendingResume = false;
            UIV_StorageList list;
            if (self.m_lastActiveList != null)
            {
                list = self.m_lastActiveList;
            }
            else if (self.m_playerStorage.m_items.Count > 0 && self.m_rightStorage.IsActive() && self.m_rightStorage.HasItems)
            {
                list = self.m_playerStorage;
            }
            else if (self.m_playerStorage.m_items.Count <= 0 && self.m_rightStorage.IsActive() && self.m_rightStorage.HasItems)
            {
                list = self.m_rightStorage;
            }
            else
            {
                list = self.m_playerStorage;
            }
            list.JumpSelection();
        }

        [Restores(T, "INPUT_OnItemSelected")]
        public static void INPUT_OnItemSelected(UIMenu_Storage self, int a_storageId, bool a_isSelected, UIV_StorageList a_source, UIV_StorageListItem a_item)
        {
            if (!a_isSelected)
            {
                if (self.m_lastActiveItem == a_item)
                {
                    self.m_lastActiveItem = null;
                    self.m_labelText.Deactivate(true);
                }
                return;
            }

            if (a_item.m_itemActorType != null)
            {
                self.m_labelText.Set(a_item.m_itemActorType.m_displayName);
                RectTransform labelRect = self.m_labelText.RectTransform;
                labelRect.position = a_item.RectTransform.position;
                float offset = a_item.RectTransform.rect.width * 0.5f;
                if (a_item.RectTransform.pivot.x != 0f)
                    offset = 0f - a_item.RectTransform.rect.width * 0.5f;
                RectTransform label = self.m_labelText.RectTransform;
                Vector2 anchored = label.anchoredPosition;
                label.anchoredPosition = new Vector2(anchored.x + offset, anchored.y + 2f);
                self.m_labelText.Activate(true);
            }
            else
            {
                self.m_labelText.Deactivate(true);
            }
            self.m_lastActiveList = a_source;
            self.m_lastActiveItem = a_item;
            self.RefreshLockPrompt(); // inlined natively
        }

        [Restores(T, "INPUT_OnItemSubmitted")]
        public static void INPUT_OnItemSubmitted(UIMenu_Storage self, int a_storageId, ItemActorType a_item)
        {
            self.GetStorage(a_storageId, out UIV_StorageList from, out UIV_StorageList to);
            if (self.m_playerStorage == from && to.m_type == UIV_StorageList.EType.Ground)
                self.DropItem(a_item, from); // inlined natively
            else
                self.Transfer(a_item, from, to); // inlined natively
        }

        [Restores(T, "DropItem")]
        public static void DropItem(UIMenu_Storage self, ItemActorType a_item, UIV_StorageList a_fromStorage)
        {
            if (a_fromStorage != null && a_item != null)
                CMD_DropItem.Run(self.OwnerActorId, a_fromStorage.m_storageId, a_item);
        }

        [Restores(T, "Transfer")]
        public static void Transfer(UIMenu_Storage self, ItemActorType a_item, UIV_StorageList a_fromStorage, UIV_StorageList a_toStorage)
        {
            if (a_fromStorage == null || a_toStorage == null) return;
            if (!a_fromStorage.CanTransferTo(self.OwnerActorId, a_item, a_toStorage)) return;
            self.m_transferFX.Transfer(a_item, a_fromStorage, a_toStorage); // inlined natively
            a_fromStorage.TransferTo(a_item, a_toStorage); // inlined natively
        }

        [Restores(T, "GetStorage")]
        public static void GetStorage(UIMenu_Storage self, int a_storageId, out UIV_StorageList a_fromStorage, out UIV_StorageList a_toStorage)
        {
            int owner = self.OwnerActorId;
            UIV_StorageList right = self.m_rightStorage;
            if (a_storageId != owner)
            {
                a_fromStorage = right.m_active == UIBehaviour.ETransitioningState.True ? right : null;
                a_toStorage = self.m_playerStorage;
            }
            else
            {
                a_toStorage = right.m_active == UIBehaviour.ETransitioningState.True ? right : null;
                a_fromStorage = self.m_playerStorage;
            }
        }

        [Restores(T, "SpawnRecipeCards")]
        public static void SpawnRecipeCards(UIMenu_Storage self)
        {
        }

        [Restores(T, "IsLockableItem")]
        public static bool IsLockableItem(UIMenu_Storage self)
        {
            if (self.m_lastActiveList == null) return false;
            if (self.m_lastActiveItem == null) return false;
            if (self.m_lastActiveList == self.m_playerStorage) return false;
            if (self.m_lastActiveItem.IsEmptySlot) return false;
            return true;
        }

        [Restores(T, "INPUT_Lock")]
        public static bool INPUT_Lock(UIMenu_Storage self, InputAction.CallbackContext a_context)
        {
            if (!a_context.performed) return false;
            if (!self.IsLockableItem()) return false;
            UIV_StorageList list = self.m_lastActiveList;
            if (list.m_type == UIV_StorageList.EType.Ground) return false;
            if (list.m_storageId <= 0) return false;
            if (list.m_type != UIV_StorageList.EType.Storage) return false;
            if (!StorageModule.Component.Components.TryGet(self.m_lastActiveList.m_storageId, out StorageModule.Component _))
                return false;
            if (!self.m_lastActiveItem.IsLocked)
                SingletonManager<UIManager>.Instance.PlaySound(self.m_lockSfx);
            else
                SingletonManager<UIManager>.Instance.PlaySound(self.m_unlockSfx);
            CMD_Storage_ToggleLock.Run(self.OwnerActorId, self.m_lastActiveList.m_storageId, self.m_lastActiveItem.m_itemActorType);
            self.m_lastActiveList.IsDirty = true;
            return true;
        }

        [Restores(T, "RefreshLockPrompt")]
        public static void RefreshLockPrompt(UIMenu_Storage self)
        {
            if (self.IsLockableItem())
            {
                if (self.m_lastActiveItem.IsLocked)
                {
                    self.m_lockPrompt.SetText(self.m_unlockString, false);
                    self.m_lockPrompt.Activate(true);
                    return;
                }
                if (StorageModule.Component.Components.TryGet(self.m_lastActiveList.m_storageId, out StorageModule.Component storageC))
                {
                    StorageModule source = storageC.Source;
                    if (StorageModule.__f_m_storageType(source) == StorageModule.EStorageType.Anything
                        && StorageModule.__f_m_canLock(source))
                    {
                        List<ItemActorType> locked = storageC.LockedItems;
                        int slots = StorageModule.__f_m_numLockSlots(source);
                        if (locked == null || slots <= 0 || locked.Count < slots)
                        {
                            self.m_lockPrompt.SetText(self.m_lockString, false);
                            self.m_lockPrompt.Activate(true);
                            return;
                        }
                    }
                }
            }
            self.m_lockPrompt.Deactivate(true);
        }
    }
}
