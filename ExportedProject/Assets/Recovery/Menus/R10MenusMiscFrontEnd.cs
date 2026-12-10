// Round 10 (menusmisc): UIMenu_WhatsNew, UIMenu_SignIn, PatchNotesSO, UIMenu_ExitSplash (+WindowVariation), SplashScreenData ctor.
using System.Text;
using Core.GameData;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.SKUData;
using Core.States;
using Core.UI;
using Core.UI.Menus.ExitSplash;
using Core.UI.Menus.SignIn;
using Core.UI.Menus.Splash;
using Core.UI.Menus.WhatsNew;
using Core.UI.Visuals.Buttons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using WindowVariation = Core.UI.Menus.ExitSplash.UIMenu_ExitSplash.WindowVariation;

namespace GGT.Recovery.Menus
{
    public static class R10MenusMiscFrontEnd
    {
        const string TNew = "Core.UI.Menus.WhatsNew.UIMenu_WhatsNew";
        const string TSign = "Core.UI.Menus.SignIn.UIMenu_SignIn";
        const string TExit = "Core.UI.Menus.ExitSplash.UIMenu_ExitSplash";
        const string TWin = "Core.UI.Menus.ExitSplash.UIMenu_ExitSplash/WindowVariation";

        // ------------------------------------------------------------------ UIMenu_WhatsNew

        // not bound (UI-check path, needs integration decision): Restores TNew "OnActivateInternal"
        public static void WhatsNew_OnActivateInternal(UIMenu_WhatsNew self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.m_target = self.m_default;
            WorldData world = GameModeData.Instance.__f_m_activeWorldData(SingletonManager<GameDataManager>.Instance.m_worldInstanceData);
            if (world.TryGetWhatsNew(out WhatsNewSO whatsNew, true))
                self.m_target = whatsNew;
            self.m_target.Load(self);
            self.m_target.IsSeen = true;
            self.m_openTime = self.m_inputDelayTime;
            self.m_exiting = false;
        }

        // not bound (UI-check path, needs integration decision): Restores TNew "RegisterEventsInternal"
        public static void WhatsNew_RegisterEventsInternal(UIMenu_WhatsNew self)
        {
            self.__base_RegisterEventsInternal();
            self.m_eventListener = InputSystem.onAnyButtonPress.Call(self.EVENT_OnInputEvent);
        }

        // not bound (UI-check path, needs integration decision): Restores TNew "DeregisterEventsInternal"
        public static void WhatsNew_DeregisterEventsInternal(UIMenu_WhatsNew self)
        {
            self.__base_DeregisterEventsInternal();
            self.m_eventListener.Dispose();
        }

        // not bound (UI-check path, needs integration decision): Restores TNew "EVENT_OnInputEvent"
        public static void WhatsNew_EVENT_OnInputEvent(UIMenu_WhatsNew self, InputControl a_control)
        {
            if (self.m_isDestroyed)
                return;
            if (!self.m_continuePrompt.IsActive())
                return;
            if (!self.m_exiting)
                self.m_exiting = true;
        }

        // not bound (UI-check path, needs integration decision): Restores TNew "DoUpdateInternal"
        public static void WhatsNew_DoUpdateInternal(UIMenu_WhatsNew self, float a_deltaTime)
        {
            self.__base_DoUpdateInternal(a_deltaTime);
            UIBehaviour.ETransitioningState state = self.m_continuePrompt.m_active;
            if (state != UIBehaviour.ETransitioningState.FalseToTrue && state != UIBehaviour.ETransitioningState.True)
            {
                if (self.m_openTime > 0f)
                    self.m_openTime = self.m_openTime - a_deltaTime;
                else
                    self.m_continuePrompt.Activate(true);
            }
            if (self.m_exiting)
            {
                self.m_exiting = false;
                GameManager.__bf_StateMachine(SingletonManager<GameManager>.Instance).SetState<GameState_Run>();
            }
        }

        // ------------------------------------------------------------------ UIMenu_SignIn / PatchNotesSO

        [Restores(TSign, ".ctor")]
        public static void SignIn_Ctor(UIMenu_SignIn self)
        {
            self.m_inputDelayTime = 3f;
        }

        [Restores(TSign, "OnActivateInternal")]
        public static void SignIn_OnActivateInternal(UIMenu_SignIn self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            string notes = self.m_patchNotes.GetNotes();
            if (!string.IsNullOrEmpty(notes))
                self.m_patchNotesText.text = string.Concat(SIGNIN_HEADER, notes);
            else
                self.m_patchNotesContainer.SetActive(false);
            self.m_openTime = self.m_inputDelayTime;
            self.m_exiting = false;
        }

        const string SIGNIN_HEADER = "<align=center><style=Header><size=150%>Build Updates</size></style></align></b>\n\n";

        [Restores(TSign, "RegisterEventsInternal")]
        public static void SignIn_RegisterEventsInternal(UIMenu_SignIn self)
        {
            self.__base_RegisterEventsInternal();
            self.m_eventListener = InputSystem.onAnyButtonPress.Call(self.EVENT_OnInputEvent);
        }

        [Restores(TSign, "DeregisterEventsInternal")]
        public static void SignIn_DeregisterEventsInternal(UIMenu_SignIn self)
        {
            self.__base_DeregisterEventsInternal();
            self.m_eventListener.Dispose();
        }

        [Restores(TSign, "EVENT_OnInputEvent")]
        public static void SignIn_EVENT_OnInputEvent(UIMenu_SignIn self, InputControl a_control)
        {
            if (self.m_isDestroyed)
                return;
            if (!self.m_continuePrompt.IsActive())
                return;
            if (!self.m_exiting)
                self.m_exiting = true;
        }

        [Restores(TSign, "DoUpdateInternal")]
        public static void SignIn_DoUpdateInternal(UIMenu_SignIn self, float a_deltaTime)
        {
            self.__base_DoUpdateInternal(a_deltaTime);
            UIBehaviour.ETransitioningState state = self.m_continuePrompt.m_active;
            if (state != UIBehaviour.ETransitioningState.FalseToTrue && state != UIBehaviour.ETransitioningState.True)
            {
                if (self.m_openTime > 0f)
                    self.m_openTime = self.m_openTime - a_deltaTime;
                else
                    self.m_continuePrompt.Activate(true);
            }
            if (self.m_exiting)
            {
                self.m_exiting = false;
                GameManager.__bf_StateMachine(SingletonManager<GameManager>.Instance).SetState<GameState_FrontEnd>();
            }
        }

        [Restores("Core.UI.Menus.SignIn.PatchNotesSO", "GetNotes")]
        public static string PatchNotes_GetNotes(PatchNotesSO self)
        {
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < self.m_notes.Length; i++)
            {
                PatchNotesSO.Notes notes = self.m_notes[i];
                builder.Append("<style=Header>");
                builder.Append(i != 0 ? notes.BuildNumber : Application.version);
                builder.Append("</style>");
                builder.Append(System.Environment.NewLine);
                builder.Append(notes.Text);
                builder.Append(System.Environment.NewLine).Append(System.Environment.NewLine);
            }
            return builder.ToString();
        }

        // ------------------------------------------------------------------ SplashScreenData

        [Restores("Core.UI.Menus.Splash.SplashScreenData", ".ctor")]
        public static void SplashScreenData_Ctor(SplashScreenData self)
        {
            self.PauseBetweenScreens = 0.5f;
        }

        // ------------------------------------------------------------------ UIMenu_ExitSplash

        [Restores(TExit, "RegisterEventsInternal")]
        public static void Exit_RegisterEventsInternal(UIMenu_ExitSplash self)
        {
            self.__base_RegisterEventsInternal();
            WindowVariation window = SingletonManager<GameManager>.Instance.SKU.AppType == AppTypeEnum.DIGITAL_DEMO ? self.m_demoWindow : self.m_eaWindow;
            window.RegisterEvents();
            self.m_quitButton.OnSubmitted.AddListener(self.EVENT_OnQuit);
            self.m_dontAskAgainButton.OnSubmitted.AddListener(self.EVENT_OnQuitAndDontAsk);
        }

        [Restores(TExit, "DeregisterEventsInternal")]
        public static void Exit_DeregisterEventsInternal(UIMenu_ExitSplash self)
        {
            self.__base_DeregisterEventsInternal();
            self.m_demoWindow.DeregisterEvents();
            self.m_eaWindow.DeregisterEvents();
            // native inlines CallbackBase.RemoveListener
            self.m_quitButton.OnSubmitted.RemoveListener(self.EVENT_OnQuit);
            self.m_dontAskAgainButton.OnSubmitted.RemoveListener(self.EVENT_OnQuitAndDontAsk);
        }

        [Restores(TExit, "OnActivateInternal")]
        public static void Exit_OnActivateInternal(UIMenu_ExitSplash self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            WindowVariation other;
            if (SingletonManager<GameManager>.Instance.SKU.AppType != AppTypeEnum.DIGITAL_DEMO)
            {
                self.m_eaWindow.Connect(self);
                self.m_eaWindow.m_container.SetActive(true); // inlined Show
                other = self.m_demoWindow;
            }
            else
            {
                self.m_demoWindow.Connect(self);
                self.m_demoWindow.m_container.SetActive(true); // inlined Show
                other = self.m_eaWindow;
            }
            other.m_container.SetActive(false); // inlined Hide
            UINavigationHelper.Connect(self.m_quitButton.Button, self.m_dontAskAgainButton.Button, UINavigationHelper.EDirection.Down, false);
        }

        [Restores(TExit, "EVENT_OnQuitAndDontAsk")]
        public static void Exit_EVENT_OnQuitAndDontAsk(UIMenu_ExitSplash self, UIV_ButtonWrapper a_obj)
        {
            SKUDataSetup.MarkAsSubscribed();
            Application.Quit();
        }

        [Restores(TExit, "EVENT_OnQuit")]
        public static void Exit_EVENT_OnQuit(UIMenu_ExitSplash self, UIV_ButtonWrapper a_obj)
        {
            Application.Quit();
        }

        // not bound (Steamworks assemblies are disabled for the Editor, needs integration decision): Restores TExit "EVENT_OnWishlist"
        public static void Exit_EVENT_OnWishlist(UIMenu_ExitSplash self, UIV_ButtonWrapper a_obj)
        {
            Steamworks.SteamFriends.ActivateGameOverlayToWebPage("https://store.steampowered.com/app/2195120/GoGo_Town/", Steamworks.EActivateGameOverlayToWebPageMode.k_EActivateGameOverlayToWebPageMode_Default);
        }

        // not bound (Steamworks assemblies are disabled for the Editor, needs integration decision): Restores TExit "INPUT_OpenURL"
        public static void Exit_INPUT_OpenURL(UIMenu_ExitSplash self, string a_url)
        {
            Steamworks.SteamFriends.ActivateGameOverlayToWebPage(a_url, Steamworks.EActivateGameOverlayToWebPageMode.k_EActivateGameOverlayToWebPageMode_Default);
        }

        [Restores(TExit, "OnFocusSetInternal")]
        public static void Exit_OnFocusSetInternal(UIMenu_ExitSplash self)
        {
            self.m_quitButton.Select(true);
        }

        // ------------------------------------------------------------------ UIMenu_ExitSplash.WindowVariation

        [Restores(TWin, "RegisterEvents")]
        public static void Win_RegisterEvents(WindowVariation self)
        {
            if (self.WishlistButton != null)
                self.WishlistButton.OnSubmitted.AddListener(self.m_parent.EVENT_OnWishlist);
        }

        [Restores(TWin, "Show")]
        public static void Win_Show(WindowVariation self)
        {
            self.m_container.SetActive(true);
        }

        [Restores(TWin, "Hide")]
        public static void Win_Hide(WindowVariation self)
        {
            self.m_container.SetActive(false);
        }

        [Restores(TWin, "DeregisterEvents")]
        public static void Win_DeregisterEvents(WindowVariation self)
        {
            if (self.m_parent == null)
                return;
            if (self.WishlistButton != null)
                self.WishlistButton.OnSubmitted.RemoveListener(self.m_parent.EVENT_OnWishlist); // native inlines RemoveListener
            self.m_parent = null;
        }

        [Restores(TWin, "Connect")]
        public static void Win_Connect(WindowVariation self, UIMenu_ExitSplash a_parent)
        {
            self.m_parent = a_parent;
            if (self.WishlistButton != null && self.Newsletter != null)
            {
                UINavigationHelper.Connect(self.WishlistButton.Button, self.Newsletter.m_submitButton.Button, UINavigationHelper.EDirection.Down, false);
                UINavigationHelper.Connect(self.Newsletter.m_submitButton.Button, self.Newsletter.m_inputField, UINavigationHelper.EDirection.Left, false);
                UINavigationHelper.Connect(self.Newsletter.m_submitButton.Button, self.m_parent.m_quitButton.Button, UINavigationHelper.EDirection.Down, false);
            }
            else if (self.Newsletter != null)
            {
                UINavigationHelper.Connect(self.Newsletter.m_submitButton.Button, self.Newsletter.m_inputField, UINavigationHelper.EDirection.Left, false);
                UINavigationHelper.Connect(self.Newsletter.m_submitButton.Button, self.m_parent.m_quitButton.Button, UINavigationHelper.EDirection.Down, false);
            }
            else if (self.WishlistButton != null)
            {
                UINavigationHelper.Connect(self.WishlistButton.Button, self.m_parent.m_quitButton.Button, UINavigationHelper.EDirection.Down, false);
            }
        }
    }
}
