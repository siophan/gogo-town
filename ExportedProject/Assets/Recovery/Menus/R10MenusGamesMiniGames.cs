// Round 10 (menusgames area): Core.UI.Menus.MiniGames.* (the radial crafting mini game, its targets and attempt items),
// restored from native code (ISIL + objdump of GameAssembly.dll; float constants read from the binary).
using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Audio;
using Core.Commands;
using Core.Debugging;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Recipes;
using Core.UI;
using Core.UI.Menus.MiniGames;
using Core.UI.Menus.MiniGames.Radial;
using Core.Utils;
using DG.Tweening;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using EState = Core.UI.UIBehaviour.EState;
using TState = Core.UI.UIBehaviour.ETransitioningState;
using EventDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;
using EGame = Core.UI.Menus.MiniGames.Radial.UIV_RadialMiniGame.EMiniGameState;
using EAttempt = Core.UI.Menus.MiniGames.Radial.UIV_RadialAttemptItem.EAttemptState;

namespace GGT.Recovery.Menus
{
    public static class R10MenusGamesMiniGames
    {
        const string MENU = "Core.UI.Menus.MiniGames.UIMenu_MiniGames";
        const string SO = "Core.UI.Menus.MiniGames.Radial.RadialMiniGameSO";
        const string GAME = "Core.UI.Menus.MiniGames.Radial.UIV_RadialMiniGame";
        const string TARGET = "Core.UI.Menus.MiniGames.Radial.UIV_RadialMiniGameTarget";
        const string ATTEMPT = "Core.UI.Menus.MiniGames.Radial.UIV_RadialAttemptItem";

        static ComponentManagerEvents Events => SingletonManager<ActorManager>.Instance.m_components.Events;

        // ------------------------------------------------------------------ UIMenu_MiniGames

        [Restores(MENU, ".ctor")]
        public static void Menu_Ctor(UIMenu_MiniGames self)
        {
            self.BindTarget = -1; // UIMenu_ActorBind field initialiser, inlined into this ctor natively
        }

        [Restores(MENU, "get_CanPause")]
        public static bool Menu_get_CanPause(UIMenu_MiniGames self) => false;

        [Restores(MENU, "AddBinds")]
        public static void Menu_AddBinds(UIMenu_MiniGames self) => self.m_radialMiniGame.AddBinds(self.BindTarget);

        [Restores(MENU, "RemoveBinds")]
        public static void Menu_RemoveBinds(UIMenu_MiniGames self) => self.m_radialMiniGame.RemoveBinds(self.BindTarget);

        // ------------------------------------------------------------------ RadialMiniGameSO

        [Restores(SO, ".ctor")]
        public static void SO_Ctor(RadialMiniGameSO self)
        {
            self.PreAngleBuffer = 10f;
            self.PostAngleBuffer = 5f;
        }

        // ------------------------------------------------------------------ UIV_RadialMiniGameTarget

        [Restores(TARGET, ".ctor")]
        public static void Target_Ctor(UIV_RadialMiniGameTarget self)
        {
            self.m_closeRadius = 10f;
            self.m_farRadius = 20f;
        }

        // Lays the arc out on the dial: fill = arc size, rotated to its start angle, prompt and hit animation at the
        // middle of the arc just outside the dial.
        [Restores(TARGET, "SetAngle")]
        public static void Target_SetAngle(UIV_RadialMiniGameTarget self, UIV_RadialMiniGame a_miniGame, float a_from, float a_to,
            InputActionReference a_input)
        {
            self.m_miniGame = a_miniGame;
            self.Clear();
            self.m_input = a_input;
            self.m_from = a_from;
            self.m_to = a_to;
            self.m_image.fillAmount = (self.m_to - self.m_from) / 360f;
            self.m_image.rectTransform.rotation = Quaternion.Euler(0f, 0f, 0f - self.m_from);
            float half = (self.m_to - self.m_from) * 0.5f;
            float radius = a_miniGame.m_attachPivot.rect.width * 0.5f + self.m_farRadius; // UIV_RadialMiniGame.Width, inlined in native
            float angle = 90f - self.m_from - half;
            self.m_animationContainer.anchoredPosition = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad) * radius, Mathf.Sin(angle * Mathf.Deg2Rad) * radius);
            self.m_animationContainer.gameObject.SetActive(false);
            self.m_prompt.RectTransform.anchoredPosition = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad) * radius, Mathf.Sin(angle * Mathf.Deg2Rad) * radius);
            self.m_prompt.Set(a_input, LocalizedString.Empty, false);
            self.m_prompt.Activate(true);
            if (self.m_input) self.OwnerPlayer.GetAction(self.m_input).performed += self.INPUT_OnPerformed; // approx: inlined InputAction.add_performed (m_OnPerformed.AddCallback)
            self.m_isHovered = false;
            self.m_image.color = self.m_defaultColour;
        }

        [Restores(TARGET, "SetHover")]
        public static void Target_SetHover(UIV_RadialMiniGameTarget self, bool a_isHover)
        {
            if (self.m_isHovered == a_isHover) return;
            self.m_isHovered = a_isHover;
            self.m_image.DOKill(false); // approx: inlined ShortcutExtensions.DOKill / DOTween.Kill
            self.m_image.DOColor(a_isHover ? self.m_hoverColour : self.m_defaultColour, 0.05f);
        }

        // Whether the dial's needle is inside this arc (with the settings' lead-in / lead-out buffers). Not a native
        // method: the same two comparisons are inlined, identically, in TickTarget, in INPUT_OnPerformed and in the copy
        // of TickTarget inside UIV_RadialMiniGame.DoLateUpdateInternal; the type has no method of this purpose.
        static bool Target_InRange(UIV_RadialMiniGameTarget self)
        {
            UIV_RadialMiniGame game = self.m_miniGame;
            RadialMiniGameSO settings = game.m_defaultSettings;
            if (!(game.m_currentAngle >= self.m_from - settings.PreAngleBuffer)) return false;
            return settings.PostAngleBuffer + self.m_to >= game.m_currentAngle;
        }

        [Restores(TARGET, "TickTarget")]
        public static void Target_TickTarget(UIV_RadialMiniGameTarget self)
        {
            self.SetHover(Target_InRange(self)); // approx: inlined SetHover
        }

        [Restores(TARGET, "Clear")]
        public static void Target_Clear(UIV_RadialMiniGameTarget self)
        {
            self.m_hit = false;
            if (self.m_input) self.OwnerPlayer.GetAction(self.m_input).performed -= self.INPUT_OnPerformed; // approx: inlined InputAction.remove_performed (m_OnPerformed.RemoveCallback)
        }

        [Restores(TARGET, "OnReturnToPoolInternal")]
        public static void Target_OnReturnToPoolInternal(UIV_RadialMiniGameTarget self)
        {
            self.m_desiredActiveState = EState.None; // UIVisualBase.OnReturnToPoolInternal, inlined in native
            self.m_animationContainer.gameObject.SetActive(false);
            self.Clear();
        }

        // Pressed inside the arc = hit (once); anywhere else = a miss for this frame.
        [Restores(TARGET, "INPUT_OnPerformed")]
        public static void Target_INPUT_OnPerformed(UIV_RadialMiniGameTarget self, InputAction.CallbackContext a_obj)
        {
            if (!self.m_hit && Target_InRange(self))
            {
                self.m_hit = true;
                self.m_miniGame.OnHit(self);
                self.m_prompt.Deactivate(true);
                self.m_animationContainer.gameObject.SetActive(true);
                self.m_animation.Stop();
                self.m_animation.Rewind();
                self.m_animation.Sample();
                self.m_animation.Play();
                return;
            }
            if (self.m_hit) return;
            // UIV_RadialMiniGame.OnMiss, inlined in native.
            if (self.m_miniGame.m_state == EGame.Running) self.m_miniGame.m_missThisFrame = true;
        }

        // ------------------------------------------------------------------ UIV_RadialAttemptItem

        [Restores(ATTEMPT, ".ctor")]
        public static void Attempt_Ctor(UIV_RadialAttemptItem self)
        {
            self.m_tallies = new Dictionary<ItemActorType, int>();
        }

        [Restores(ATTEMPT, "OnReturnToPoolInternal")]
        public static void Attempt_OnReturnToPoolInternal(UIV_RadialAttemptItem self)
        {
            self.m_desiredActiveState = EState.None; // UIVisualBase.OnReturnToPoolInternal, inlined in native
            self.m_state = EAttempt.None;
            self.m_isCurrent = false;
            self.ClearBinds();
        }

        [Restores(ATTEMPT, "ClearBinds")]
        public static void Attempt_ClearBinds(UIV_RadialAttemptItem self)
        {
            if (self.m_storageId != -1)
                Events.RemoveEventListener<StorageModule.Component>(self.m_storageId, new EventDelegate(self.EVENT_OnStorageUpdated));
            if (self.m_ownerId != -1)
                Events.RemoveEventListener<RecipeProgressComponent>(self.m_ownerId, new EventDelegate(self.EVENT_OnProgressUpdated));
        }

        [Restores(ATTEMPT, "SetState")]
        public static void Attempt_SetState(UIV_RadialAttemptItem self, EAttempt a_state)
        {
            if (a_state == self.m_state) return;
            switch (a_state)
            {
                case EAttempt.Empty:
                    self.m_icon.Deactivate(true);
                    self.m_activeImage.gameObject.SetActive(false);
                    break;
                case EAttempt.Pending:
                {
                    self.m_icon.Activate(true);
                    self.m_activeImage.gameObject.SetActive(true);
                    Color colour = self.m_pendingColour.GetOrElse(Color.white); // approx: inlined UIStyleProperty<Color>.Ref.GetOrElse
                    self.m_activeImage.color = colour;
                    break;
                }
                case EAttempt.Active:
                {
                    self.m_icon.Activate(true);
                    self.m_activeImage.gameObject.SetActive(true);
                    Color colour = self.m_activeColour.GetOrElse(Color.white); // approx: inlined UIStyleProperty<Color>.Ref.GetOrElse
                    if (self.m_state == EAttempt.Pending)
                    {
                        self.m_icon.RectTransform.localScale = Vector3.one;
                        self.m_icon.RectTransform.DOKill(false);
                        self.m_icon.RectTransform.DOPunchScale(new Vector3(1.1f, 1.1f, 1.1f), 0.3f, 10, 1f);
                    }
                    self.m_activeImage.color = colour;
                    break;
                }
                default:
                    throw new ArgumentOutOfRangeException("a_state", a_state, null);
            }
            self.m_state = a_state;
        }

        [Restores(ATTEMPT, "Set")]
        public static void Attempt_Set(UIV_RadialAttemptItem self, int a_ownerId, Recipe a_recipe)
        {
            self.ClearBinds();
            self.m_recipe = a_recipe;
            IconModule iconModule = a_recipe.m_output.GetModule<IconModule>();
            self.m_icon.SetSprite(iconModule != null ? iconModule.m_iconSprite : null);
            self.m_quantityCount.text = "0";
            self.m_progressImage.fillAmount = 0f;
            if (!RecipeProgressComponent.Components.TryGet(a_ownerId, out RecipeProgressComponent _)) return;
            self.m_ownerId = a_ownerId;
            Events.AddEventListener<RecipeProgressComponent>(self.m_ownerId, new EventDelegate(self.EVENT_OnProgressUpdated));
            self.EVENT_OnProgressUpdated(self.m_ownerId);
            int storage = InventoryModuleHelper.GetInputStorage(a_ownerId);
            if (!StorageModule.Component.Components.TryGet(storage, out StorageModule.Component storageC))
            {
                self.m_quantityCount.text = "0";
                return;
            }
            self.m_storageId = storageC.ActorId;
            Events.AddEventListener<StorageModule.Component>(self.m_storageId, new EventDelegate(self.EVENT_OnStorageUpdated));
            self.EVENT_OnStorageUpdated(self.m_storageId);
        }

        [Restores(ATTEMPT, "SetAsCurrent")]
        public static void Attempt_SetAsCurrent(UIV_RadialAttemptItem self, bool a_set)
        {
            if (self.m_isCurrent == a_set) return;
            self.m_isCurrent = a_set;
            self.SetState(a_set ? EAttempt.Active : EAttempt.Pending);
        }

        [Restores(ATTEMPT, "EVENT_OnProgressUpdated")]
        public static void Attempt_EVENT_OnProgressUpdated(UIV_RadialAttemptItem self, int a_actorId)
        {
            if (!RecipeProgressComponent.Components.TryGet(self.m_ownerId, out RecipeProgressComponent progressC)) return;
            if (progressC.m_progress == null) return;
            foreach (RecipeProgressComponent.RecipeProgress progress in progressC.m_progress)
            {
                if (progress.Recipe != self.m_recipe) continue;
                self.m_progressImage.fillAmount = (float)progress.QuantityProduced / (float)progress.Recipe.m_quantity;
            }
        }

        [Restores(ATTEMPT, "EVENT_OnStorageUpdated")]
        public static void Attempt_EVENT_OnStorageUpdated(UIV_RadialAttemptItem self, int a_actorId)
        {
            if (!StorageModule.Component.Components.TryGet(self.m_storageId, out StorageModule.Component storageC)) return;
            self.m_tallies.Clear();
            storageC.GetAllStoredItems(ref self.m_tallies);
            self.m_quantityCount.text = self.m_recipe.MaxCraftable(self.m_tallies).ToString();
        }

        // ------------------------------------------------------------------ UIV_RadialMiniGame

        [Restores(GAME, ".ctor")]
        public static void Game_Ctor(UIV_RadialMiniGame self)
        {
            self.m_targets = new List<UIV_RadialMiniGameTarget>();
            self.m_attemptItems = new List<UIV_RadialAttemptItem>();
            self.m_arrowItems = new List<UIVisualBase>();
        }

        [Restores(GAME, "get_MiniGameMenu")]
        public static UIMenu_MiniGames Game_get_MiniGameMenu(UIV_RadialMiniGame self) => self.m_parent as UIMenu_MiniGames;

        [Restores(GAME, "get_Width")]
        public static float Game_get_Width(UIV_RadialMiniGame self) => self.m_attachPivot.rect.width;

        [Restores(GAME, "OnActivateInternal")]
        public static void Game_OnActivateInternal(UIV_RadialMiniGame self, bool a_saveDesiredState)
        {
            if (a_saveDesiredState) self.m_desiredActiveState = EState.True; // UIVisualBase.OnActivateInternal, inlined in native
            self.m_craftedGroup.alpha = 0f;
            self.m_currentAttempt = -1;
            self.m_currentRecipe = null;
            self.m_state = EGame.None;
            self.SetState(EGame.Init);
        }

        [Restores(GAME, "OnDeactivateInternal")]
        public static void Game_OnDeactivateInternal(UIV_RadialMiniGame self, bool a_saveDesiredState)
        {
            // UIVisualBase.OnDeactivateInternal, inlined in native.
            if (a_saveDesiredState && self.m_desiredActiveState != EState.None) self.m_desiredActiveState = EState.False;
            InputActionAsset asset = self.OwnerPlayer.PlayerInput.actions;
            asset.FindActionMap(self.m_map.Map.id).Disable(); // approx: inlined InputActionMap.id and InputActionMap.Disable
            self.ClearAttempts();
        }

        [Restores(GAME, "RegisterEventsInternal")]
        public static void Game_RegisterEventsInternal(UIV_RadialMiniGame self)
        {
            PlayerInputActions actions = self.OwnerPlayer.m_actions;
            actions.AddEventListener((InputAction)self.m_leftAttemptPrompt.m_actionReference, // approx: inlined InputActionReference implicit operator (reference?.action)
                new PlayerInputActions.InputDelegate(self.INPUT_OnLeftAttemptPrompt), PlayerInputActions.EEventType.PERFORMED, true);
            actions.AddEventListener((InputAction)self.m_rightAttemptPrompt.m_actionReference, // approx: inlined InputActionReference implicit operator (reference?.action)
                new PlayerInputActions.InputDelegate(self.INPUT_OnRightAttemptPrompt), PlayerInputActions.EEventType.PERFORMED, true);
        }

        [Restores(GAME, "DeregisterEventsInternal")]
        public static void Game_DeregisterEventsInternal(UIV_RadialMiniGame self)
        {
            PlayerInputActions actions = self.OwnerPlayer.m_actions;
            actions.RemoveEventListener((InputAction)self.m_leftAttemptPrompt.m_actionReference, // approx: inlined InputActionReference implicit operator (reference?.action)
                new PlayerInputActions.InputDelegate(self.INPUT_OnLeftAttemptPrompt), PlayerInputActions.EEventType.PERFORMED, true);
            actions.RemoveEventListener((InputAction)self.m_rightAttemptPrompt.m_actionReference, // approx: inlined InputActionReference implicit operator (reference?.action)
                new PlayerInputActions.InputDelegate(self.INPUT_OnRightAttemptPrompt), PlayerInputActions.EEventType.PERFORMED, true);
        }

        // A blocked game retries on any storage change; a running one blocks when its recipe lost space or ingredients.
        [Restores(GAME, "EVENT_OnStorageUpdated")]
        public static void Game_EVENT_OnStorageUpdated(UIV_RadialMiniGame self, int a_actorId)
        {
            if (self.m_state == EGame.Invalid_Blocked)
            {
                self.SetState(EGame.TryResumeBlocked);
                return;
            }
            if (!self.m_currentRecipe) return;
            if (!RecipeProgressComponent.HasOutputSpace(self.OwnerActorId, self.MiniGameMenu.BindTarget, self.m_currentRecipe)
                || !RecipeProgressComponent.HasIngredientsFor(self.OwnerActorId, self.MiniGameMenu.BindTarget, self.m_currentRecipe))
                self.SetState(EGame.Invalid_Blocked);
        }

        [Restores(GAME, "EVENT_OnProgressUpdated")]
        public static void Game_EVENT_OnProgressUpdated(UIV_RadialMiniGame self, int a_actorId)
        {
            RecipeProgressComponent progressC = RecipeProgressComponent.Components.Get(self.MiniGameMenu.BindTarget);
            if (self.m_state == EGame.Switching)
            {
                if (self.m_currentRecipe == progressC.CurrentRecipe) self.SetState(EGame.Running);
            }
            else if (self.m_state == EGame.Complete)
            {
                if (self.m_currentRecipe == progressC.CurrentRecipe) self.SetState(EGame.Running);
                else if (!progressC.CurrentRecipe) self.SetState(EGame.TryNext);
            }
        }

        [Restores(GAME, "SetState")]
        public static void Game_SetState(UIV_RadialMiniGame self, EGame a_state)
        {
            EGame previous = self.m_state;
            if (a_state == previous)
            {
                if (previous == EGame.Invalid_Blocked) self.DisplayErrorText();
                return;
            }
            self.m_state = a_state;
            switch (a_state)
            {
                case EGame.Init:
                    self.ResetGame(true);
                    self.PopulateAttempts();
                    self.TrySwitchTarget(self.FindBestIndex());
                    return;
                case EGame.Switching:
                    self.ResetGame(previous != EGame.TryNext);
                    self.EnableInput(false);
                    return;
                case EGame.Running:
                    self.EnableInput(true);
                    self.Begin();
                    return;
                case EGame.Complete:
                    self.EnableInput(false);
                    return;
                case EGame.TryNext:
                    self.ResetGame(false);
                    self.EnableInput(false);
                    if (!RecipeProgressComponent.CanProgress(self.OwnerActorId, self.MiniGameMenu.BindTarget, self.m_currentRecipe, true))
                        self.TrySwitchTarget(self.FindBestIndex());
                    else
                        self.ContinueCurrentRecipe();
                    return;
                case EGame.Invalid_Blocked:
                    self.ResetGame(true);
                    self.EnableInput(false);
                    self.DisplayErrorText();
                    return;
                case EGame.TryResumeBlocked:
                    if (self.m_currentRecipe) self.SetState(EGame.TryNext); // native loops back into the switch with TryNext
                    else self.TrySwitchTarget(self.FindBestIndex());
                    return;
            }
        }

        [Restores(GAME, "EnableInput")]
        public static void Game_EnableInput(UIV_RadialMiniGame self, bool a_isActive)
        {
            InputActionAsset asset = self.OwnerPlayer.PlayerInput.actions;
            InputActionMap map = asset.FindActionMap(self.m_map.Map.id); // approx: inlined InputActionMap.id
            if (a_isActive) map.Enable();
            else map.Disable(); // approx: inlined InputActionMap.Disable
        }

        [Restores(GAME, "ResetGame")]
        public static void Game_ResetGame(UIV_RadialMiniGame self, bool a_resetSpeed)
        {
            self.m_rotator.gameObject.SetActive(false);
            self.m_errorContainer.SetActive(false);
            if (a_resetSpeed)
            {
                float speed = (float)self.m_defaultSettings.SpeedRange.Min;
                self.m_speed = speed;
                self.m_speedTarget = speed;
            }
            self.m_hitContainer.localScale = Vector3.one;
            self.m_missImage.alpha = 0f;
            self.Clear();
        }

        // Native order: no current recipe -> NoRecipes; HasOutputSpace false -> NoStorage; HasIngredientsFor false ->
        // NoIngredients; otherwise (the fall-through else of the two tests) Log.Error("Unknown state in
        // UIV_RadialMiniGame") and the error container is hidden again.
        [Restores(GAME, "DisplayErrorText")]
        public static void Game_DisplayErrorText(UIV_RadialMiniGame self)
        {
            self.m_errorContainer.SetActive(true);
            self.m_missImage.alpha = 1f;
            LocalizedString text;
            if (self.m_currentRecipe)
            {
                if (!RecipeProgressComponent.HasOutputSpace(self.OwnerActorId, self.MiniGameMenu.BindTarget, self.m_currentRecipe))
                {
                    text = new LocalizedString("UI/MiniGame/NoStorage");
                    text.AddParameter("ITEM", self.m_currentRecipe.m_displayName);
                }
                else if (!RecipeProgressComponent.HasIngredientsFor(self.OwnerActorId, self.MiniGameMenu.BindTarget, self.m_currentRecipe))
                {
                    text = new LocalizedString("UI/MiniGame/NoIngredients");
                    text.AddParameter("ITEM", self.m_currentRecipe.m_displayName);
                }
                else
                {
                    Log.Error((object)"Unknown state in UIV_RadialMiniGame", null);
                    self.m_errorContainer.SetActive(false);
                    return;
                }
            }
            else
            {
                text = new LocalizedString("UI/MiniGame/NoRecipes");
            }
            self.m_errorText.Set(text, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
        }

        // Listens to the workstation's recipe progress and to the owner / input / output storages, then pins the dial
        // above the owner on screen.
        [Restores(GAME, "AddBinds")]
        public static void Game_AddBinds(UIV_RadialMiniGame self, int a_bindTarget)
        {
            Events.AddEventListener<RecipeProgressComponent>(self.MiniGameMenu.BindTarget, new EventDelegate(self.EVENT_OnProgressUpdated));
            self.m_inputStorageBind = InventoryModuleHelper.GetInputStorage(self.MiniGameMenu.BindTarget);
            self.m_outputStorageBind = InventoryModuleHelper.GetOutputStorage(self.MiniGameMenu.BindTarget);
            Events.AddEventListener<StorageModule.Component>(self.OwnerActorId, new EventDelegate(self.EVENT_OnStorageUpdated));
            Events.AddEventListener<StorageModule.Component>(self.m_inputStorageBind, new EventDelegate(self.EVENT_OnStorageUpdated));
            Events.AddEventListener<StorageModule.Component>(self.m_outputStorageBind, new EventDelegate(self.EVENT_OnStorageUpdated));
            self.m_hitContainer.localScale = Vector3.one;
            PositionModule.Component posC = PositionModule.Component.Components.Get(self.OwnerActorId);
            // approx: inlined position getter: RawWorldPosition, or RotatedWorldPosition when m_localOffsetRotation != 0.
            ref PositionModule.Component.LevelPosition levelPos = ref PositionModule.Component.__f_m_levelPosition(ref posC);
            Vector3 world = PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref levelPos) == 0
                ? levelPos.RawWorldPosition
                : levelPos.RotatedWorldPosition;
            self.TryGetWorldToScreenPoint(world, out Vector2 screen);
            Rect rect = self.m_attachPivot.rect;
            self.m_attachPivot.position = new Vector3(screen.x + 0f, rect.height + screen.y, 0f);
        }

        [Restores(GAME, "RemoveBinds")]
        public static void Game_RemoveBinds(UIV_RadialMiniGame self, int a_bindTarget)
        {
            if (self.m_currentRecipe)
                CMD_Recipe_Suspend.Run(self.OwnerActorId, self.MiniGameMenu.BindTarget, self.m_currentRecipe);
            Events.RemoveEventListener<RecipeProgressComponent>(self.MiniGameMenu.BindTarget, new EventDelegate(self.EVENT_OnProgressUpdated));
            Events.RemoveEventListener<StorageModule.Component>(self.OwnerActorId, new EventDelegate(self.EVENT_OnStorageUpdated));
            Events.RemoveEventListener<StorageModule.Component>(self.m_inputStorageBind, new EventDelegate(self.EVENT_OnStorageUpdated));
            Events.RemoveEventListener<StorageModule.Component>(self.m_outputStorageBind, new EventDelegate(self.EVENT_OnStorageUpdated));
        }

        [Restores(GAME, "FindBestIndex")]
        public static int Game_FindBestIndex(UIV_RadialMiniGame self)
        {
            Recipe recipe = RecipeInventoryModule.GetFirstValidRecipe(self.OwnerActorId, self.MiniGameMenu.BindTarget);
            return self.TryGetIndexForRecipe(recipe, out int index) ? index : 0;
        }

        [Restores(GAME, "TryGetIndexForRecipe")]
        public static bool Game_TryGetIndexForRecipe(UIV_RadialMiniGame self, Recipe a_recipe, out int a_index)
        {
            for (int i = 0; i < self.m_attemptItems.Count; i++)
            {
                if (self.m_attemptItems[i].m_recipe == a_recipe)
                {
                    a_index = i;
                    return true;
                }
            }
            a_index = -1;
            return false;
        }

        [Restores(GAME, "SetupRecipe")]
        public static void Game_SetupRecipe(UIV_RadialMiniGame self)
        {
            if (!self.m_currentRecipe) return;
            IconModule iconModule = self.m_currentRecipe.m_output.GetModule<IconModule>();
            self.m_centreImage.SetSprite(iconModule != null ? iconModule.m_iconSprite : null);
            InventoryModuleHelper.TryGetRecipeInventory(self.MiniGameMenu.BindTarget, out InventoryModuleBase<Recipe>.Component inventory);
            Actor storage = inventory.GetInputStorage();
            self.m_card.Set(self.m_currentRecipe, storage != null ? Actor.__f_m_id(storage) : self.MiniGameMenu.BindTarget);
        }

        // With no pending orders, one attempt per recipe slotted in the workstation's recipe inventory.
        [Restores(GAME, "PopulateAttempts")]
        public static void Game_PopulateAttempts(UIV_RadialMiniGame self)
        {
            self.ClearAttempts();
            using (ThreadSafeListPool<RecipeOrder>.Get(out List<RecipeOrder> orders))
            {
                InventoryModuleHelper.GetPendingOrders(self.MiniGameMenu.BindTarget, ref orders);
                if (orders.Count == 0)
                {
                    InventoryModuleHelper.TryGetRecipeInventory(self.MiniGameMenu.BindTarget, out InventoryModuleBase<Recipe>.Component inventory);
                    foreach (KeyValuePair<int, Recipe> slot in InventoryModuleBase<Recipe>.Component.__f_m_slots(ref inventory))
                    {
                        if (slot.Value) self.AddAttempt(slot.Value);
                    }
                }
                self.m_attemptContainer.gameObject.SetActive(self.m_attemptItems.Count > 0);
                if (self.m_attemptItems.Count > 1)
                {
                    self.m_leftAttemptPrompt.Activate(true);
                    self.m_rightAttemptPrompt.Activate(true);
                }
                else
                {
                    self.m_leftAttemptPrompt.Deactivate(true);
                    self.m_rightAttemptPrompt.Deactivate(true);
                }
            }
        }

        [Restores(GAME, "ClearAttempts")]
        public static void Game_ClearAttempts(UIV_RadialMiniGame self)
        {
            self.m_currentAttempt = -1;
            self.m_attemptContainer.gameObject.SetActive(false);
            self.m_parent.ReturnAllChildren(self.m_arrowPrefab, ref self.m_arrowItems);
            self.m_parent.ReturnAllChildren(self.m_attemptPrefab, ref self.m_attemptItems);
        }

        [Restores(GAME, "AddAttempt")]
        public static void Game_AddAttempt(UIV_RadialMiniGame self, Recipe a_recipe)
        {
            UIV_RadialAttemptItem item = self.m_parent.CreatePooledChild(self.m_attemptPrefab, (Transform)self.m_attemptContainer);
            item.Set(self.MiniGameMenu.BindTarget, a_recipe);
            item.transform.SetSiblingIndex(self.m_attemptItems.Count + 2);
            self.m_attemptItems.Add(item);
        }

        [Restores(GAME, "INPUT_OnLeftAttemptPrompt")]
        public static bool Game_INPUT_OnLeftAttemptPrompt(UIV_RadialMiniGame self, InputAction.CallbackContext a_context)
        {
            if (!self.m_attemptContainer.gameObject.activeSelf || self.m_leftAttemptPrompt.m_active != TState.True) return false;
            int index = self.m_currentAttempt - 1;
            if (index < 0) index = self.m_attemptItems.Count - 1;
            self.TrySwitchTarget(index);
            return true;
        }

        [Restores(GAME, "INPUT_OnRightAttemptPrompt")]
        public static bool Game_INPUT_OnRightAttemptPrompt(UIV_RadialMiniGame self, InputAction.CallbackContext a_context)
        {
            if (!self.m_attemptContainer.gameObject.activeSelf || self.m_rightAttemptPrompt.m_active != TState.True) return false;
            int index = self.m_currentAttempt + 1;
            if (index >= self.m_attemptItems.Count) index = 0;
            self.TrySwitchTarget(index);
            return true;
        }

        // Selects an attempt: resumes its recipe when the workstation is already on it with progress, else asks the
        // server to begin it. An invalid index or a recipe that cannot progress blocks the game.
        [Restores(GAME, "TrySwitchTarget")]
        public static void Game_TrySwitchTarget(UIV_RadialMiniGame self, int a_newIndex)
        {
            if (a_newIndex < 0 || a_newIndex >= self.m_attemptItems.Count)
            {
                self.SetState(EGame.Invalid_Blocked);
                return;
            }
            UIV_RadialAttemptItem item = self.m_attemptItems[a_newIndex];
            Recipe recipe = item.m_recipe;
            self.m_currentAttempt = a_newIndex;
            self.m_currentRecipe = recipe;
            item.SetAsCurrent(true); // approx: inlined SetAsCurrent
            foreach (UIV_RadialAttemptItem other in self.m_attemptItems)
            {
                if (other == item) continue;
                other.SetAsCurrent(false); // approx: inlined SetAsCurrent
            }
            self.SetupRecipe();
            if (!RecipeProgressComponent.CanProgress(self.OwnerActorId, self.MiniGameMenu.BindTarget, recipe, true))
            {
                self.SetState(EGame.Invalid_Blocked);
                return;
            }
            self.SetState(EGame.Switching);
            RecipeProgressComponent progressC = RecipeProgressComponent.Components.Get(self.MiniGameMenu.BindTarget);
            if (self.m_currentRecipe == progressC.CurrentRecipe && progressC.HasProgress(self.m_currentRecipe))
            {
                self.SetState(EGame.Running);
                return;
            }
            CMD_Recipe_Begin.Run(self.OwnerActorId, self.MiniGameMenu.BindTarget, self.m_currentRecipe);
        }

        [Restores(GAME, "CanProgressCurrentRecipe")]
        public static bool Game_CanProgressCurrentRecipe(UIV_RadialMiniGame self) =>
            RecipeProgressComponent.CanProgress(self.OwnerActorId, self.MiniGameMenu.BindTarget, self.m_currentRecipe, true);

        [Restores(GAME, "ContinueCurrentRecipe")]
        public static void Game_ContinueCurrentRecipe(UIV_RadialMiniGame self)
        {
            RecipeProgressComponent progressC = RecipeProgressComponent.Components.Get(self.MiniGameMenu.BindTarget);
            if (self.m_currentRecipe == progressC.CurrentRecipe && progressC.HasProgress(self.m_currentRecipe))
            {
                self.SetState(EGame.Running);
                return;
            }
            self.SetState(EGame.Switching);
            CMD_Recipe_Begin.Run(self.OwnerActorId, self.MiniGameMenu.BindTarget, self.m_currentRecipe);
        }

        [Restores(GAME, "Clear")]
        public static void Game_Clear(UIV_RadialMiniGame self)
        {
            self.m_hitThisFrame = false;
            self.m_missThisFrame = false;
            self.m_missImage.alpha = 0f;
            self.m_centreImage.RectTransform.DOKill(false); // approx: inlined ShortcutExtensions.DOKill / DOTween.Kill
            self.m_centreImage.RectTransform.localScale = Vector3.one;
            self.m_parent.ReturnAllChildren(self.m_targetPrefab, ref self.m_targets);
        }

        // Rolls the round: a random number of arcs, each a random size placed at a random start inside its slice of
        // the dial, each with a random prompt. Arcs that would run past 360 degrees are dropped.
        [Restores(GAME, "Begin")]
        public static void Game_Begin(UIV_RadialMiniGame self)
        {
            self.m_rotator.gameObject.SetActive(true);
            int count = self.m_defaultSettings.NumPoints.RandomInRange(Rando.transitory); // approx: inlined IntRange.RandomInRange
            int slice = Mathf.FloorToInt(360f / (float)count);
            float offset = 0f;
            for (int i = 0; i < count; i++)
            {
                int size = self.m_defaultSettings.AngleRange.RandomInRange(Rando.transitory); // approx: inlined IntRange.RandomInRange
                int start = Rando.transitory.Next(slice - size);
                float from = (float)start + offset;
                float to = (float)size + from;
                if (to > 360f) continue;
                UIV_RadialMiniGameTarget target = self.m_parent.CreatePooledChild(self.m_targetPrefab, (Transform)self.m_targetContainer);
                self.m_targets.Add(target);
                InputActionReference[] prompts = self.m_defaultSettings.PotentialPrompts;
                InputActionReference input = prompts != null ? prompts[Rando.transitory.Next(0, prompts.Length)] : null;
                target.Activate(true);
                target.SetAngle(self, from, to, input);
                offset += to;
            }
            self.m_targetCount = self.m_targets.Count;
            self.m_centreImage.RectTransform.DOPunchScale(Vector3.one * 1.1f, 0.3f, 10, 0.25f);
        }

        // Only while running: eases the speed towards its target, spins the needle, updates target hover, applies a
        // miss made this frame and removes finished targets. Native does not call the base method.
        [Restores(GAME, "DoLateUpdateInternal")]
        public static void Game_DoLateUpdateInternal(UIV_RadialMiniGame self, float a_deltaTime)
        {
            if (self.m_state != EGame.Running) return;
            self.m_speed = Mathf.MoveTowards(self.m_speed, self.m_speedTarget, a_deltaTime * 25f); // approx: inlined Mathf.MoveTowards
            self.m_currentAngle += self.m_speed * a_deltaTime;
            if (self.m_currentAngle >= 360f) self.m_currentAngle -= 360f;
            self.m_rotator.localRotation = Quaternion.Euler(0f, 0f, 0f - self.m_currentAngle);
            for (int i = self.m_targets.Count - 1; i >= 0; i--)
                self.m_targets[i].TickTarget(); // approx: inlined UIV_RadialMiniGameTarget.TickTarget
            self.ProcessMiss(); // approx: inlined ProcessMiss
            self.TryRemove();
        }

        // Returns targets that finished deactivating and reports the round's progress; the last one completes the craft.
        [Restores(GAME, "TryRemove")]
        public static void Game_TryRemove(UIV_RadialMiniGame self)
        {
            bool removed = false;
            for (int i = self.m_targets.Count - 1; i >= 0; i--)
            {
                UIV_RadialMiniGameTarget target = self.m_targets[i];
                if (target.m_active == TState.FalseToTrue || target.m_active == TState.TrueToFalse || target.m_active == TState.True) continue;
                self.m_parent.ReturnPooledChild(self.m_targetPrefab, target);
                self.m_targets.Remove(target);
                removed = true;
            }
            if (!removed) return;
            float percent = (float)(self.m_targetCount - self.m_targets.Count) / (float)self.m_targetCount;
            if (self.m_targets.Count == 0)
            {
                percent = 1f;
                if (self.m_soundItemMade)
                {
                    // AudioManager.PlaySoundGlobal(SoundData, true, false), inlined in native.
                    AudioManager audio = SingletonManager<AudioManager>.Instance;
                    SoundData sound = self.m_soundItemMade;
                    AudioClip clip = sound.GetClip();
                    float volume = sound.GetVolume();
                    float pitch = sound.GetPitch();
                    audio.PlaySoundGlobal(clip, volume, pitch + 0f, true, false);
                }
                self.SetState(EGame.Complete);
                self.ShowCraftedComplete();
            }
            else if (percent >= 1f)
            {
                self.SetState(EGame.Complete);
                self.ShowCraftedComplete();
            }
            CMD_Recipe_Progress.Run(self.OwnerActorId, self.MiniGameMenu.BindTarget, percent);
        }

        [Restores(GAME, "ShowCraftedComplete")]
        public static void Game_ShowCraftedComplete(UIV_RadialMiniGame self)
        {
            self.m_craftedGroup.alpha = 1f;
            self.m_craftedContainer.anchoredPosition = Vector2.zero;
            LocalizedString text = new LocalizedString("UI/MiniGame/Success");
            text.AddParameter("ITEM", self.m_currentRecipe.m_output.m_displayName);
            self.m_craftedText.Set(text, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
            self.m_craftedIcon.SetSprite(IconModule.GetIcon(self.m_currentRecipe.m_output));
            self.m_craftedGroup.DOKill(false); // approx: inlined ShortcutExtensions.DOKill / DOTween.Kill
            self.m_craftedContainer.DOKill(false); // approx: inlined ShortcutExtensions.DOKill / DOTween.Kill
            self.m_craftedGroup.DOFade(0f, 1f).SetDelay(1f); // approx: inlined TweenSettingsExtensions.SetDelay
            self.m_craftedContainer.DOAnchorPosY(-150f, 0.65f, false).SetEase(Ease.OutBack); // approx: inlined TweenSettingsExtensions.SetEase
        }

        [Restores(GAME, "OnHit")]
        public static void Game_OnHit(UIV_RadialMiniGame self, UIV_RadialMiniGameTarget a_target)
        {
            if (self.m_state != EGame.Running) return;
            self.m_hitThisFrame = true;
            RecipeProgressComponent.Components.Get(self.MiniGameMenu.BindTarget); // native fetches the component and does not use it
            if (self.m_soundOnChoice)
            {
                float percent = (float)(self.m_targetCount - self.m_targets.Count) / (float)self.m_targetCount;
                AudioManager audio = SingletonManager<AudioManager>.Instance;
                audio.PlaySoundUI(self.m_soundOnChoice, Mathf.Lerp(self.m_pitchMinMax.x, self.m_pitchMinMax.y, percent)); // approx: inlined Mathf.Lerp
            }
            self.m_hitContainer.DOPunchScale(new Vector3(0.1f, 0.1f, 0.1f), 0.25f, 10, 1f);
            a_target.Deactivate(true);
            self.m_speedTarget = Mathf.Clamp(self.m_speedTarget * 1.5f, (float)self.m_defaultSettings.SpeedRange.Min,
                (float)self.m_defaultSettings.SpeedRange.Max); // approx: inlined Mathf.Clamp
        }

        [Restores(GAME, "OnMiss")]
        public static void Game_OnMiss(UIV_RadialMiniGame self)
        {
            if (self.m_state == EGame.Running) self.m_missThisFrame = true;
        }

        // A miss without a hit in the same frame flashes the miss image and halves the target speed.
        [Restores(GAME, "ProcessMiss")]
        public static void Game_ProcessMiss(UIV_RadialMiniGame self)
        {
            bool miss = self.m_missThisFrame;
            bool hit = self.m_hitThisFrame;
            self.m_hitThisFrame = false;
            self.m_missThisFrame = false;
            if (!miss || hit) return;
            self.m_missImage.alpha = 1f;
            self.m_missImage.DOFade(0f, 0.3f);
            self.m_speedTarget = Mathf.Clamp(self.m_speedTarget * 0.5f, (float)self.m_defaultSettings.SpeedRange.Min,
                (float)self.m_defaultSettings.SpeedRange.Max); // approx: inlined Mathf.Clamp
        }
    }
}
