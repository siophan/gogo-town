using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Addressable;
using Core.Audio;
using Core.Debugging;
using Core.UI;
using Core.UI.Menus.Toasts;
using Core.UI.Visuals.Toasts;
using UnityEngine;
using TChallengeComplete = Core.UI.Menus.Toasts.UIV_ChallengeCompleteToast.ToastDisplayData;
using TChallengeRewards = Core.UI.Menus.Toasts.UIV_ChallengeRewardsToast.ToastDisplayData;

namespace GGT.Recovery.UI {
    // Toast menu (UIMenu_Toasts) and its display visuals, translated from native code
    // (Recovery/isil-annotated/UIMenu_Toasts.txt, UIV_ToastDisplayBase.txt, UIV_*Toast.txt).
    //
    // The menu owns three displays (discovery, challenge complete, challenge rewards) whose m_startingState is
    // False: UIMenuController.CreateInternal creates every child visual and UIVisualBase.CreateInternal hides
    // the ones that should start hidden. Toasts are queued and shown one at a time.
    //
    // The event registration, EVENT_* handlers, ShowPlayerJoinToast and the toast display OnToastSet methods are in
    // Menus/RestoredHudWidgetsToasts.cs.
    public static class RestoredToasts {
        // Unity "alive" test (native inlines Object.op_Implicit).
        static bool Alive(UnityEngine.Object a_object) => a_object != null;

        // Queue<> members of DWC.Core do not compile from this assembly (same as Stack<>): go through FieldInfo.
        static readonly FieldInfo s_toastQueue =
            typeof(UIMenu_Toasts).GetField("m_toastQueue", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        static Queue<IToast> ToastQueue(UIMenu_Toasts self) => (Queue<IToast>)s_toastQueue.GetValue(self);

        // ================================================================ UIMenu_Toasts
        [Restores("Core.UI.Menus.Toasts.UIMenu_Toasts", ".ctor")]
        public static void Menu_Ctor(UIMenu_Toasts self) => s_toastQueue.SetValue(self, new Queue<IToast>());

        [Restores("Core.UI.Menus.Toasts.UIMenu_Toasts", "CreateInternal")]
        public static void Menu_CreateInternal(UIMenu_Toasts self) {
            self.__base_CreateInternal();
            var displays = self.m_toastDisplayTypes;
            for (int i = 0; i < displays.Length; i++) displays[i].m_toastParent = self;   // inlined Bind(this)
        }

        [Restores("Core.UI.Menus.Toasts.UIMenu_Toasts", "OnDeactivateInternal")]
        public static void Menu_OnDeactivateInternal(UIMenu_Toasts self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.m_activeToast = null;
            ToastQueue(self).Clear();
        }

        [Restores("Core.UI.Menus.Toasts.UIMenu_Toasts", "DoLateUpdateInternal")]
        public static void Menu_DoLateUpdateInternal(UIMenu_Toasts self, float a_deltaTime) {
            self.__base_DoLateUpdateInternal(a_deltaTime);
            if (Alive(self.m_activeToast)) self.m_activeToast.Tick(a_deltaTime);
        }

        [Restores("Core.UI.Menus.Toasts.UIMenu_Toasts", "EnqueueToast")]
        public static void Menu_EnqueueToast(UIMenu_Toasts self, IToast a_toast) {
            ToastQueue(self).Enqueue(a_toast);
            self.TryDisplayNextToast();
        }

        [Restores("Core.UI.Menus.Toasts.UIMenu_Toasts", "ToastDisplayComplete")]
        public static void Menu_ToastDisplayComplete(UIMenu_Toasts self, UIV_ToastDisplayBase a_display, IToast a_toast) {
            self.m_activeToast = null;
            self.TryDisplayNextToast();
        }

        [Restores("Core.UI.Menus.Toasts.UIMenu_Toasts", "TryDisplayNextToast")]
        public static void Menu_TryDisplayNextToast(UIMenu_Toasts self) {
            if (Alive(self.m_activeToast)) return;
            IToast toast;
            if (!ToastQueue(self).TryDequeue(out toast)) return;
            UIV_ToastDisplayBase display;
            if (self.TryFindDisplayForToast(toast, out display)) {   // native inlines the search loop
                self.m_activeToast = display;
                display.Display(toast);
                return;
            }
            Log.Error((object)string.Format("Unable to find ToastDisplay for {0}", toast.GetType()), null);
            self.TryDisplayNextToast();
        }

        [Restores("Core.UI.Menus.Toasts.UIMenu_Toasts", "TryFindDisplayForToast")]
        public static bool Menu_TryFindDisplayForToast(UIMenu_Toasts self, IToast a_toast, out UIV_ToastDisplayBase a_display) {
            a_display = null;
            var displays = self.m_toastDisplayTypes;
            if (displays == null || displays.Length == 0) return false;
            for (int i = 0; i < displays.Length; i++) {
                if (!displays[i].CanDisplay(a_toast)) continue;
                a_display = displays[i];
                return true;
            }
            return false;
        }

        // ================================================================ UIV_ToastDisplayBase
        [Restores("Core.UI.Menus.Toasts.UIV_ToastDisplayBase", "Bind")]
        public static void Display_Bind(UIV_ToastDisplayBase self, UIMenu_Toasts a_parent) => self.m_toastParent = a_parent;

        [Restores("Core.UI.Menus.Toasts.UIV_ToastDisplayBase", "Display")]
        public static void Display_Display(UIV_ToastDisplayBase self, IToast a_toast) {
            self.m_currentToast = a_toast;
            self.OnToastSet(a_toast);
            self.BeginToast();
            if (!Alive(self.m_soundData)) return;
            if (!self.m_autoDuckSound) UIManager.Instance.PlaySound(self.m_soundData);
            else UIManager.Instance.PlaySoundDucked(self.m_soundData);
        }

        [Restores("Core.UI.Menus.Toasts.UIV_ToastDisplayBase", "BeginToast")]
        public static void Display_BeginToast(UIV_ToastDisplayBase self) {
            self.m_currentTime = 0f;
            self.m_isComplete = false;
            self.Activate(false);
        }

        [Restores("Core.UI.Menus.Toasts.UIV_ToastDisplayBase", "Tick")]
        public static void Display_Tick(UIV_ToastDisplayBase self, float a_deltaTime) {
            self.m_currentTime += a_deltaTime;
            if (self.m_isComplete) return;
            if (self.m_currentTime < self.DisplayTime) return;
            self.m_isComplete = true;
            Display_OnToastComplete(self);   // inlined in native
        }

        [Restores("Core.UI.Menus.Toasts.UIV_ToastDisplayBase", "OnToastComplete")]
        public static void Display_OnToastComplete(UIV_ToastDisplayBase self) {
            self.Deactivate(false);
            if (Alive(self.m_toastParent)) self.m_toastParent.ToastDisplayComplete(self, self.m_currentToast);
        }

        // Leaf of Display(): same as PlaySound, but the event ducks the music while it plays.
        [Restores("Core.UI.UIManager", "PlaySoundDucked")]
        public static void UIManager_PlaySoundDucked(UIManager self, SoundData a_audio) {
            if (!Alive(a_audio)) return;
            var audioEvent = AudioManager.Instance.PlaySoundUI(a_audio, 0f);
            AudioManager.AudioEvent.__f_m_IsAutoDuckingMusic(audioEvent) = true;
        }

        // ================================================================ UIV_ChallengeCompleteToast
        [Restores("Core.UI.Menus.Toasts.UIV_ChallengeCompleteToast", "get_DisplayTime")]
        public static float ChallengeComplete_get_DisplayTime(UIV_ChallengeCompleteToast self) => 3f;

        [Restores("Core.UI.Menus.Toasts.UIV_ChallengeCompleteToast", "CanDisplay")]
        public static bool ChallengeComplete_CanDisplay(UIV_ChallengeCompleteToast self, IToast a_toast) => a_toast is TChallengeComplete;

        // OnToastSet is empty in native.

        // ================================================================ UIV_ChallengeRewardsToast
        [Restores("Core.UI.Menus.Toasts.UIV_ChallengeRewardsToast", ".ctor")]
        public static void ChallengeRewards_Ctor(UIV_ChallengeRewardsToast self) =>
            self.m_activeItems = new List<Core.UI.Menus.Phone.AppMenus.Tech.UIV_PackageContentsItem>();

        [Restores("Core.UI.Menus.Toasts.UIV_ChallengeRewardsToast", "get_DisplayTime")]
        public static float ChallengeRewards_get_DisplayTime(UIV_ChallengeRewardsToast self) => self.m_displayTime;

        [Restores("Core.UI.Menus.Toasts.UIV_ChallengeRewardsToast", "CanDisplay")]
        public static bool ChallengeRewards_CanDisplay(UIV_ChallengeRewardsToast self, IToast a_toast) => a_toast is TChallengeRewards;

        // ================================================================ UIV_DiscoveryToast
        [Restores("Core.UI.Visuals.Toasts.UIV_DiscoveryToast", "get_DisplayTime")]
        public static float Discovery_get_DisplayTime(UIV_DiscoveryToast self) => self.m_animation.clip.length;

        [Restores("Core.UI.Visuals.Toasts.UIV_DiscoveryToast", "CanDisplay")]
        public static bool Discovery_CanDisplay(UIV_DiscoveryToast self, IToast a_toast) =>
            a_toast is IDiscoveryToast.DiscoveryToast || a_toast is IDiscoveryToast.GenericToast || a_toast is IDiscoveryToast.NPCToast;

        [Restores("Core.UI.Visuals.Toasts.UIV_DiscoveryToast", "BeginToast")]
        public static void Discovery_BeginToast(UIV_DiscoveryToast self) {
            Display_BeginToast(self);   // base.BeginToast(), inlined in native
            self.m_animation.Play();
        }

        [Restores("Core.UI.Visuals.Toasts.UIV_DiscoveryToast", "CreateInternal")]
        public static void Discovery_CreateInternal(UIV_DiscoveryToast self) {
            self.__base_CreateInternal();
            if (self.m_spriteLoader != null) return;
            self.m_spriteLoader = new SpriteLoader();
            Action<Sprite> handler = self.HandleOnSpriteLoaded;
            self.m_spriteLoader.OnLoadComplete.AddListener(handler);
        }

        [Restores("Core.UI.Visuals.Toasts.UIV_DiscoveryToast", "DisposeInternal")]
        public static void Discovery_DisposeInternal(UIV_DiscoveryToast self) {
            self.DeregisterTransition();   // base.DisposeInternal(), inlined in native
            self.m_spriteLoader.ReleaseBound(true);
        }

        [Restores("Core.UI.Visuals.Toasts.UIV_DiscoveryToast", "HandleOnSpriteLoaded")]
        public static void Discovery_HandleOnSpriteLoaded(UIV_DiscoveryToast self, Sprite a_obj) => self.m_itemIcon.sprite = a_obj;
    }
}
