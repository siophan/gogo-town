using System;
using Core.Localization;
using Core.Managers.Common;
using Core.UI.Menus.Splash;
using Core.Utils;
using UnityEngine;
using Phase = Core.UI.Menus.Splash.UISplashScreen.EPhase;
using Step = Core.UI.Menus.Splash.UISplashScreen.ESequenceStep;

namespace GGT.Recovery.States
{
    public static class RestoredSplashSequenceCodex
    {
        private const string Target = "Core.UI.Menus.Splash.UISplashScreen";

        [Restores(Target, ".ctor")]
        public static void Initialize(UISplashScreen screen) => screen.OnCompleteEvent = new Callback();

        [Restores(Target, "get_CurrentMemberLength")]
        public static int Length(UISplashScreen screen)
        {
            switch (screen.m_phase)
            {
                case Phase.Image: return screen.m_data.SplashMembers.Length;
                case Phase.Text: return screen.m_data.TextMembers.Length;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(Target, "get_CurrentMember")]
        public static SplashScreenData.ISplashMember Member(UISplashScreen screen)
        {
            switch (screen.m_phase)
            {
                case Phase.Image: return screen.m_data.SplashMembers[screen.m_screenIndex];
                case Phase.Text: return screen.m_data.TextMembers[screen.m_screenIndex];
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(Target, "GetTargetTime")]
        public static float Duration(UISplashScreen screen)
        {
            switch (screen.m_sequenceStep)
            {
                case Step.ScreenTransIn:
                case Step.ScreenTransOut: return .5f;
                case Step.FadeIn: return screen.CurrentMember.FadeInTime;
                case Step.Hold: return screen.CurrentMember.HoldTime;
                case Step.FadeOut: return screen.CurrentMember.FadeOutTime;
                case Step.Pause: return screen.m_data.PauseBetweenScreens;
                default: throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(Target, "TrySkip")]
        public static void Skip(UISplashScreen screen)
        {
            if (screen.m_sequenceStep == Step.Hold && screen.CurrentMember.CanSkip)
                screen.m_sequenceTimer = screen.GetTargetTime();
        }

        [Restores(Target, "OnComplete")]
        public static void Complete(UISplashScreen screen)
        {
            if (GameManager.Instance.IsPreloadComplete)
            {
                screen.m_sequenceStep = Step.Complete;
                screen.OnCompleteEvent?.Invoke();
            }
            else
            {
                screen.m_sequenceStep = Step.SplashEnded_WaitForComplete;
                screen.m_loadSpinner.gameObject.SetActive(true);
            }
        }

        [Restores(Target, "NextSequenceStep")]
        public static void Advance(UISplashScreen screen)
        {
            screen.m_sequenceTimer = 0f;
            switch (screen.m_sequenceStep)
            {
                case Step.Init: screen.m_sequenceStep = Step.ScreenTransIn; break;
                case Step.ScreenTransOut: screen.OnComplete(); break;
                case Step.FadeIn: screen.m_sequenceStep = Step.Hold; break;
                case Step.Hold: screen.m_sequenceStep = Step.FadeOut; break;
                case Step.ScreenTransIn:
                case Step.FadeOut: screen.m_sequenceStep = Step.Pause; break;
                case Step.Pause:
                    screen.m_screenIndex++;
                    screen.m_sequenceStep = Step.FadeIn;
                    break;
                case Step.Complete:
                case Step.SplashEnded_WaitForComplete:
                case Step.WaitForLocalization: break;
                default: throw new ArgumentOutOfRangeException();
            }
            if (screen.m_sequenceStep != Step.FadeIn) return;
            if (screen.m_screenIndex < screen.CurrentMemberLength)
            {
                screen.Set(screen.CurrentMember);
                return;
            }
            if (screen.m_phase != Phase.Image)
            {
                screen.m_sequenceStep = Step.ScreenTransOut;
                return;
            }
            screen.m_phase = Phase.Text;
            screen.m_screenIndex = 0;
            if (!GameManager.Instance.IsPreloadComplete) screen.m_loadSpinner.gameObject.SetActive(true);
            screen.m_sequenceStep = Step.WaitForLocalization;
        }

        [Restores(Target, "UpdateAlpha")]
        public static void Alpha(UISplashScreen screen, float progress)
        {
            float t = Mathf.Clamp01(progress);
            if (screen.m_sequenceStep == Step.FadeIn) screen.m_canvasGroup.alpha = t;
            else if (screen.m_sequenceStep == Step.FadeOut) screen.m_canvasGroup.alpha = 1f - t;
            if (screen.m_sequenceStep == Step.ScreenTransIn) screen.m_transCol.a = 1f - t;
            else if (screen.m_sequenceStep == Step.ScreenTransOut) screen.m_transCol.a = t;
            screen.m_transitionImage.color = screen.m_transCol;
        }

        [Restores(Target, "Update")]
        public static void Update(UISplashScreen screen)
        {
            float delta = Time.unscaledDeltaTime;
            if (screen.m_sequenceStep == Step.WaitForLocalization)
            {
                if (!LocalizationManager.Instance.m_currentLanguage) return;
                screen.m_sequenceStep = Step.FadeIn;
                screen.m_sequenceTimer = 0f;
                screen.Set(screen.CurrentMember);
            }
            if (screen.m_sequenceStep == Step.SplashEnded_WaitForComplete)
            {
                if (GameManager.Instance.IsPreloadComplete)
                {
                    screen.m_sequenceStep = Step.Complete;
                    screen.OnCompleteEvent?.Invoke();
                }
                return;
            }
            if (screen.m_sequenceStep == Step.Complete) return;
            screen.m_sequenceTimer += delta;
            float target = screen.GetTargetTime();
            screen.UpdateAlpha(Mathf.Clamp01(screen.m_sequenceTimer / target));
            if (!(screen.m_sequenceTimer >= target)) return;
            if (screen.m_screenIndex >= 0 && screen.m_screenIndex < screen.CurrentMemberLength &&
                screen.CurrentMember.WaitForLoad && !GameManager.Instance.IsPreloadComplete) return;
            screen.NextSequenceStep();
        }
    }
}
