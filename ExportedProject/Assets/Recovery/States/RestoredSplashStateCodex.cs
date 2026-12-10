using System;
using System.Collections.Generic;
using Core.Managers;
using Core.Managers.Common;
using Core.States;
using Core.UI.Menus.Splash;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace GGT.Recovery.States
{
    public static class RestoredSplashStateCodex
    {
        private const string State = "Core.States.GameState_Splash";

        [Restores("Core.Managers.Common.GameManager", ".ctor")]
        public static void Initialize(GameManager manager)
        {
            manager.m_managers = new List<MonoManager>();
            manager.PreloadComplete = new Callback();
        }

        public static void Enter(GameState_Splash state)
        {
            GameManager.Instance.PreloadComplete.AddListener(state.OnPreloadComplete);
            var skip = state.m_skipInputReference;
            if (skip != null)
            {
                skip.Enable();
                skip.performed += state.INPUT_OnSkip;
            }
            var reference = state.m_splashScreenData;
            AsyncOperationHandle<SplashScreenData> operation;
#if UNITY_EDITOR
            if (reference.IsValid()) throw new Exception("Attempting to use an invalid operation handle");
            try
            {
                var asset = ExportedAssets.Load<SplashScreenData>(reference);
                operation = Addressables.ResourceManager.CreateCompletedOperationWithException(asset, null);
            }
            catch (Exception error)
            {
                operation = Addressables.ResourceManager.CreateCompletedOperationWithException<SplashScreenData>(null, error);
            }
            // Retain the same operation on the reference so its ordinary ReleaseAsset releases it at splash completion.
            typeof(AssetReference).GetProperty(nameof(AssetReference.OperationHandle)).SetValue(reference, (AsyncOperationHandle)operation);
#else
            operation = reference.LoadAssetAsync();
#endif
            operation.Completed += result => Loaded(state, result);
        }

        [Restores(State, "<OnEnterState>b__5_0")]
        public static void Loaded(GameState_Splash state, AsyncOperationHandle<SplashScreenData> result)
        {
            state.m_splashScreen = UISplashScreen.Create(result.Result);
            state.m_splashScreen.OnCompleteEvent.AddListener(state.OnSplashComplete);
        }

        [Restores(State, "OnPreloadComplete")]
        public static void Preloaded(GameState_Splash state)
        {
            state.m_preloadComplete = true;
            state.TryContinue();
        }

        [Restores(State, "OnSplashComplete")]
        public static void Finished(GameState_Splash state)
        {
            if (state.m_splashScreen)
            {
                UnityEngine.Object.Destroy(state.m_splashScreen.gameObject);
                state.m_splashScreen.OnCompleteEvent.RemoveListener(state.OnSplashComplete);
                state.m_splashScreenData.ReleaseAsset();
            }
            state.m_splashComplete = true;
            state.TryContinue();
        }

        [Restores(State, "TryContinue")]
        public static void Continue(GameState_Splash state)
        {
            if (state.m_splashComplete && state.m_preloadComplete) state.TransitionToGame();
        }

        [Restores(State, "TransitionToGame")]
        public static void Transition(GameState_Splash state)
        {
            var skip = state.m_skipInputReference;
            if (skip != null)
            {
                skip.Disable();
                skip.performed -= state.INPUT_OnSkip;
            }
            GameManager.Instance.PreloadComplete.RemoveListener(state.OnPreloadComplete);
            state.Parent.SetState<GameState_TownProfileInit>();
        }

        [Restores(State, "INPUT_OnSkip")]
        public static void Skip(GameState_Splash state, InputAction.CallbackContext context)
        {
            if (state.m_splashScreen && !state.m_splashComplete) state.m_splashScreen.TrySkip();
        }
    }
}
