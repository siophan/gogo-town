// Round 10 (menusmisc): Core.UI.Menus.Treasure.UIMenu_Treasure and UIV_TreasureBar restored from native code.
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Treasure;
using Core.Audio;
using Core.Cameras;
using Core.Cameras.Solvers;
using Core.Data;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Types;
using Core.UI;
using Core.UI.Menus;
using Core.UI.Menus.Treasure;
using Core.Utils;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGT.Recovery.Menus
{
    public static class R10MenusMiscTreasure
    {
        const string T = "Core.UI.Menus.Treasure.UIMenu_Treasure";
        const string TBar = "Core.UI.Menus.Treasure.UIV_TreasureBar";

        // ------------------------------------------------------------------ UIMenu_Treasure

        [Restores(T, ".ctor")]
        public static void Ctor(UIMenu_Treasure self)
        {
            self.m_cameraDistance = 2f;
            self.m_cameraPositionHeight = 1f;
            self.m_cameraTargetHeight = 0.75f;
            self.m_recordWaitTime = 0.5f;
            UIMenu_ActorBind.__bf_BindTarget(self) = -1;
        }

        [Restores(T, "INPUT_OnCancel")]
        public static bool INPUT_OnCancel(UIMenu_Treasure self, InputAction.CallbackContext a_obj)
        {
            if (!self.m_treasureBar.IsAnimating)
                return self.TryClose();
            self.m_treasureBar.TargetReached(); // inlined JumpToEnd
            return true;
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_Treasure self)
        {
            self.__base_RegisterEventsInternal();
            DWC_Input input = PlayerInputActions.__bf_InputActions(self.OwnerPlayer.m_actions);
            self.OwnerPlayer.m_actions.AddEventListener(DWC_Input.__f_m_UI_Submit(input), self.INPUT_OnCancel, PlayerInputActions.EEventType.PERFORMED, false);
            input = PlayerInputActions.__bf_InputActions(self.OwnerPlayer.m_actions);
            self.OwnerPlayer.m_actions.AddEventListener(DWC_Input.__f_m_UI_AltSubmit(input), self.INPUT_OnCancel, PlayerInputActions.EEventType.PERFORMED, false);
            self.m_treasureBar.OnTargetReached.AddListener(self.EVENT_OnTreasureBarTarget);
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_Treasure self)
        {
            self.__base_DeregisterEventsInternal();
            DWC_Input input = PlayerInputActions.__bf_InputActions(self.OwnerPlayer.m_actions);
            self.OwnerPlayer.m_actions.RemoveEventListener(DWC_Input.__f_m_UI_Submit(input), self.INPUT_OnCancel, PlayerInputActions.EEventType.PERFORMED, false);
            input = PlayerInputActions.__bf_InputActions(self.OwnerPlayer.m_actions);
            self.OwnerPlayer.m_actions.RemoveEventListener(DWC_Input.__f_m_UI_AltSubmit(input), self.INPUT_OnCancel, PlayerInputActions.EEventType.PERFORMED, false);
            self.m_treasureBar.OnTargetReached.RemoveListener(self.EVENT_OnTreasureBarTarget); // native inlines RemoveListener
        }

        [Restores(T, "AddBinds")]
        public static void AddBinds(UIMenu_Treasure self)
        {
            TreasureProxyActorType.Component proxyC = TreasureProxyActorType.Component.Components.Get(self.BindTarget);
            if (proxyC.TreasureType != null)
                self.Populate(proxyC.TreasureType, proxyC.Seed);
        }

        [Restores(T, "Populate")]
        public static void Populate(UIMenu_Treasure self, TreasureActorType a_treasure, int a_treasureProxySeed)
        {
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> discovered))
            {
                TreasureInventory.GetDiscovered(a_treasure, ref discovered);
                // approx: inlined LocalizedTextComponent.Set (three times)
                if (!a_treasure.TreasureCategory.TryResolve(out ActorCategoryCollection_Treasure.Data category))
                    self.m_title.Set(LocalizedString.Empty, ELocalPlayerId.None);
                else
                    self.m_title.Set(category.CapturedTitle, ELocalPlayerId.None);
                self.m_name.Set(a_treasure.m_displayName, ELocalPlayerId.None);
                bool isNew = false;
                if (discovered.Count != 0)
                {
                    self.m_newLabel.Deactivate(true);
                }
                else
                {
                    self.m_newLabel.Activate(true);
                    isNew = true;
                }
                self.m_recordLabel.Deactivate(true);
                TreasureVariableRangeModule module = a_treasure.GetModule<TreasureVariableRangeModule>();
                if (module == null)
                {
                    self.m_variableContainer.SetActive(false);
                }
                else
                {
                    TreasureVariableSO variable = module.GetVariableType();
                    int size = TreasureVariableRangeModule.GetSize(a_treasureProxySeed, module.Range, module.RarityCurve);
                    self.m_variableContainer.SetActive(true);
                    int max = TreasureInventory.GetMaxVariable(discovered);
                    bool isRecord = isNew ? false : size > max;
                    int past = isNew ? -1 : max;
                    self.m_treasureBar.Set(module.Range, size, module.CutoffForBestValue, variable.PresentationString, isRecord, past);
                }
                if (isNew)
                    SingletonManager<AudioManager>.Instance.PlaySoundGlobal(self.m_newSound, true, false);
                GlobalVars_Treasures.Def def = GlobalVariableManager.Get<GlobalVars_Treasures>().GetDef(a_treasure.Rarity);
                self.m_rarityLabel.Set(def.DisplayName);
                self.m_rarityTint.color = def.Colour;
            }
        }

        [Restores(T, "EVENT_OnTreasureBarTarget")]
        public static void EVENT_OnTreasureBarTarget(UIMenu_Treasure self)
        {
            if (self.m_treasureBar.IsRecord)
                self.OnRecord();
        }

        [Restores(T, "OnRecord")]
        public static void OnRecord(UIMenu_Treasure self)
        {
            self.m_recordLabel.Activate(true);
            self.m_onPurchaseFXImage.gameObject.SetActive(true);
            self.m_onPurchaseFXImage.color = new Color(1f, 1f, 1f, 1f);
            self.m_onPurchaseFXImage.rectTransform.anchorMin = Vector2.zero;
            self.m_onPurchaseFXImage.rectTransform.anchorMax = Vector2.one;
            SingletonManager<AudioManager>.Instance.PlaySoundGlobal(self.m_bestSound, true, false);
            self.m_sequence = DOTween.Sequence();
            // approx: inlined Sequence.Insert / SetEase(Ease) / OnComplete
            self.m_sequence.Insert(0f, self.m_onPurchaseFXImage.DOFade(0f, 0.5f).SetEase(self.m_purchaseFXAlphaCurve));
            self.m_sequence.Insert(0f, self.m_onPurchaseFXImage.rectTransform.DOAnchorMin(new Vector2(-0.1f, 0f), 0.5f, false).SetEase(Ease.OutExpo));
            self.m_sequence.Insert(0f, self.m_onPurchaseFXImage.rectTransform.DOAnchorMax(new Vector2(1.1f, 1f), 0.5f, false).SetEase(Ease.OutExpo));
            self.m_sequence.OnComplete(self.OnRecordComplete);
        }

        [Restores(T, "OnRecordComplete")]
        public static void OnRecordComplete(UIMenu_Treasure self)
        {
            self.m_onPurchaseFXImage.gameObject.SetActive(false);
            self.m_onPurchaseFXImage.rectTransform.anchorMin = Vector2.zero;
            self.m_onPurchaseFXImage.rectTransform.anchorMax = Vector2.one;
            if (self.m_sequence != null)
            {
                self.m_sequence.Kill(false);
                self.m_sequence = null;
            }
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_Treasure self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            PlayerCamera camera = self.GetPlayerCamera();
            PositionModule.Component posC = PositionModule.Component.Components.Get(self.OwnerActorId);
            Vector3 playerPos = posC.UnityWorldPosition;
            Vector3 cameraPos = camera.Camera.transform.position;
            self.m_cameraHeading = playerPos - cameraPos;
            self.m_cameraHeading.y = 0f;
            self.m_cameraHeading.Normalize();
            int owner = self.OwnerActorId;
            Quaternion rotation = Quaternion.LookRotation(-self.m_cameraHeading, Vector3.up);
            RotationModule.Component.SetRotation(owner, rotation);
            camera.Solver.TryPushSolver_EaseOrCut("TREASURE", out CameraSolver solver);
            self.RefreshCameraPosition();
        }

        [Restores(T, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIMenu_Treasure self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.GetPlayerCamera().Solver.TryPopSolver_EaseOrCut("TREASURE");
            if (self.m_sequence != null)
                self.m_sequence.Kill(false);
        }

        [Restores(T, "DoUpdateInternal")]
        public static void DoUpdateInternal(UIMenu_Treasure self, float a_deltaTime)
        {
            self.__base_DoUpdateInternal(a_deltaTime);
            self.RefreshCameraPosition();
        }

        [Restores(T, "RefreshCameraPosition")]
        public static void RefreshCameraPosition(UIMenu_Treasure self)
        {
            PlayerCameraSolver cameraSolver = self.GetPlayerCamera().Solver;
            if (!(PlayerCameraSolver.__bf_ActiveSolver(cameraSolver) is FixedPositionCamera.Solver solver))
                return;
            PositionModule.Component posC = PositionModule.Component.Components.Get(self.OwnerActorId);
            Vector3 pos = posC.UnityWorldPosition;
            solver.CameraPosition = pos - self.m_cameraHeading * self.m_cameraDistance + new Vector3(0f, self.m_cameraPositionHeight, 0f);
            solver.LookAtPosition = pos + new Vector3(0f, self.m_cameraTargetHeight, 0f);
        }

        // ------------------------------------------------------------------ UIV_TreasureBar

        [Restores(TBar, ".ctor")]
        public static void Bar_Ctor(UIV_TreasureBar self)
        {
            self.m_duration = 2f;
            self.OnTargetReached = new Callback();
        }

        [Restores(TBar, "get_LabelTransform")]
        public static RectTransform Bar_get_LabelTransform(UIV_TreasureBar self)
        {
            if (self.m_labelTransform == null)
                self.m_labelTransform = self.m_label.transform as RectTransform;
            return self.m_labelTransform;
        }

        [Restores(TBar, "GetPercentForValue")]
        public static float Bar_GetPercentForValue(UIV_TreasureBar self, float a_value)
        {
            return (a_value - (float)self.m_range.Min) / (float)(self.m_range.Max - self.m_range.Min);
        }

        [Restores(TBar, "Set")]
        public static void Bar_Set(UIV_TreasureBar self, IntRange a_range, int a_value, int a_best, LocalizedString a_presentationString, bool a_isRecord, int a_pastValue)
        {
            self.m_range = a_range;
            self.m_targetValue = a_value;
            self.m_bestValue = a_best;
            self.m_presentationString = a_presentationString;
            self.IsRecord = a_isRecord;
            self.m_arrow.transform.localScale = Vector3.one;
            self.m_label.transform.localScale = Vector3.one;
            self.m_bestImageContainer.SetActive(false);
            int scope = a_range.Max - a_range.Min;
            float bestPercent = ((float)a_best - (float)self.m_range.Min) / (float)(self.m_range.Max - self.m_range.Min);
            float bestSize = (float)(a_range.Max - a_best) / (float)scope;
            float width = self.m_bg.rect.width;
            self.m_bestBar.anchoredPosition = new Vector2(width * bestPercent, 0f);
            self.m_bestBar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width * bestSize); // approx: inlined SetSizeWithCurrentAnchors (axis and size checked against the UnityEngine body)
            self.m_currentTime = 0f;
            self.m_lastValue = -1;
            self.m_currentInterpValue = (float)a_range.Min;
            self.m_currentDuration = (float)self.m_targetValue / (float)scope * self.m_duration;
            self.SetMarker((float)a_range.Min);
            GameObject past = self.m_pastRecordContainer.gameObject;
            if (a_pastValue > 0)
            {
                past.SetActive(true);
                RectTransform pastRect = self.m_pastRecordContainer;
                // inlined GetPercentForValue
                float pastPercent = ((float)a_pastValue - (float)self.m_range.Min) / (float)(self.m_range.Max - self.m_range.Min);
                pastRect.anchoredPosition = new Vector2(width * pastPercent, pastRect.anchoredPosition.y);
            }
            else
            {
                past.SetActive(false);
            }
            self.IsAnimating = true;
        }

        [Restores(TBar, "DoLateUpdateInternal")]
        public static void Bar_DoLateUpdateInternal(UIV_TreasureBar self, float a_deltaTime)
        {
            if (!self.IsAnimating)
                return;
            self.m_currentTime += a_deltaTime;
            float t = self.m_curve.Evaluate(self.m_currentTime / self.m_currentDuration);
            if (self.m_currentTime >= self.m_currentDuration)
            {
                self.TargetReached();
                return;
            }
            self.m_currentInterpValue = (float)(self.m_targetValue - self.m_range.Min) * t + (float)self.m_range.Min;
            self.SetMarker(self.m_currentInterpValue);
        }

        [Restores(TBar, "SetMarker")]
        public static void Bar_SetMarker(UIV_TreasureBar self, float a_currentInterpValue)
        {
            float width = self.m_bg.rect.width;
            // inlined GetPercentForValue
            float x = (a_currentInterpValue - (float)self.m_range.Min) / (float)(self.m_range.Max - self.m_range.Min) * width;
            RectTransform arrow = self.m_arrow;
            arrow.anchoredPosition = new Vector2(x, arrow.anchoredPosition.y);
            RectTransform label = self.LabelTransform;
            label.anchoredPosition = new Vector2(x, self.LabelTransform.anchoredPosition.y);
            int value = Mathf.FloorToInt(a_currentInterpValue);
            if (self.m_lastValue == value)
                return;
            self.m_presentationString.SetParameter("VALUE", LocalizationUtils.FormatNumber(value));
            self.m_label.Set(self.m_presentationString, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
        }

        [Restores(TBar, "JumpToEnd")]
        public static void Bar_JumpToEnd(UIV_TreasureBar self)
        {
            self.TargetReached();
        }

        [Restores(TBar, "TargetReached")]
        public static void Bar_TargetReached(UIV_TreasureBar self)
        {
            self.IsAnimating = false;
            self.SetMarker((float)self.m_targetValue);
            RectTransform record = self.m_recordContainer;
            float x = self.m_arrow.anchoredPosition.x;
            record.anchoredPosition = new Vector2(x, self.m_recordContainer.anchoredPosition.y);
            if (self.m_targetValue < self.m_bestValue)
            {
                self.m_bestImageContainer.SetActive(false);
            }
            else
            {
                self.m_bestImageContainer.transform.localScale = Vector3.one;
                self.m_bestImageContainer.SetActive(true);
                self.m_bestImageContainer.transform.DOPunchScale(Vector3.one * 0.3f, 0.3f, 10, 1f);
            }
            self.m_arrow.transform.DOPunchScale(Vector3.one * 0.3f, 0.3f, 10, 1f);
            self.m_label.transform.DOPunchScale(Vector3.one * 0.3f, 0.3f, 10, 1f);
            if (self.OnTargetReached != null)
                self.OnTargetReached.Invoke();
        }
    }
}
