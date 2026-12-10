using System;
using System.Collections.Generic;
using Core.UI.Menus.Splash;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Core.States;

public class GameState_Splash : MonoState
{
	private InputAction m_skipInputReference;

	private AssetReferenceT<SplashScreenData> m_splashScreenData;

	private UISplashScreen m_splashScreen;

	private bool m_splashComplete;

	private bool m_preloadComplete;

	protected unsafe override void OnEnterState(IState a_fromState)
	{
		//IL_0030: Expected Obj, but got I
		//IL_0081: Expected Obj, but got Ref
		//IL_008d: Expected Obj, but got VT
		//IL_00b1: Invalid comparison between VT and I4
		//IL_006e: Expected VT, but got Obj
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Expected VT, but got Unknown
		//IL_0122: Expected Ref, but got VT
		//IL_0151: Invalid comparison between I4 and VT
		//IL_00dc: Expected Obj, but got VT
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		Action a_listener = OnPreloadComplete;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v36 @ rax_v2+A0]");
		((CallbackBase<Action>)0).AddListener(a_listener);
		if (m_skipInputReference != null)
		{
			m_skipInputReference.Enable();
			Action<InputAction.CallbackContext> action = null;
			((GameState_Splash)(object)action).INPUT_OnSkip((InputAction.CallbackContext)this);
			UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>> callbackArray = (UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>>)(m_skipInputReference + 368);
			((UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>>*)callbackArray)->AddCallback(action);
		}
		object obj = default;
		AsyncOperationHandle<!0> asyncOperationHandle = (AsyncOperationHandle<!0>)((AssetReferenceT<TObject>)(&obj)).LoadAssetAsync();
		AsyncOperationBase<SplashScreenData> asyncOperationBase = (AsyncOperationBase<SplashScreenData>)asyncOperationHandle;
		Action<AsyncOperationHandle<SplashScreenData>> value = (AsyncOperationHandle<SplashScreenData> asyncOperationHandle2) =>
		{
			//IL_0046: Expected Ref, but got VT
			SplashScreenData result = ((AsyncOperationHandle<SplashScreenData>*)asyncOperationHandle2)->Result;
			UISplashScreen splashScreen = UISplashScreen.Create(result);
			m_splashScreen = splashScreen;
			UISplashScreen splashScreen2 = m_splashScreen;
			Action a_listener2 = OnSplashComplete;
			splashScreen2.OnCompleteEvent.AddListener(a_listener2);
		};
		if (asyncOperationHandle != (AsyncOperationHandle<!0>)(object)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
			if ((object)asyncOperationBase.m_Version == (object)asyncOperationHandle)
			{
				((AsyncOperationBase<SplashScreenData>)asyncOperationHandle).Completed += value;
				return;
			}
		}
		Exception ex = new Exception("Attempting to use an invalid operation handle");
		ex..ctor("Attempting to use an invalid operation handle");
		throw ex;
	}

	private void OnPreloadComplete()
	{
		m_preloadComplete = true;
		TryContinue();
	}

	private void OnSplashComplete()
	{
		//IL_00c9: Expected Obj, but got I
		UISplashScreen splashScreen = m_splashScreen;
		if ((object)m_splashScreen != null && ((UnityEngine.Object)splashScreen).m_CachedPtr != (IntPtr)0)
		{
			GameObject obj = m_splashScreen.gameObject;
			UnityEngine.Object.Destroy(obj, 0f);
			UISplashScreen splashScreen2 = m_splashScreen;
			Callback onCompleteEvent = splashScreen2.OnCompleteEvent;
			Action item = OnSplashComplete;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v137 @ rdi_v7 (Core.Utils.Callback)+10]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v137 @ rdi_v7 (Core.Utils.Callback)+10]");
				bool flag = ((List<object>)0).Remove(item);
			}
			m_splashScreenData.ReleaseAsset();
		}
		m_splashComplete = true;
		Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 265 Invalid \"Jump target not found in method: 0x1808B1670\"");
		throw new NullReferenceException();
	}

	private unsafe void TryContinue()
	{
		//IL_0111: Expected Obj, but got I
		//IL_0116: Expected VT, but got Obj
		//IL_0079: Expected Ref, but got VT
		//IL_008e: Expected Obj, but got I
		//IL_0062: Expected VT, but got Obj
		//IL_00de: Expected Obj, but got I
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Expected VT, but got Unknown
		//IL_0141: Expected Ref, but got VT
		if (m_splashComplete && m_preloadComplete)
		{
			bool flag = m_skipInputReference == null;
			IntPtr intPtr = default;
			Action<InputAction.CallbackContext> dlg = (Action<InputAction.CallbackContext>)(nint)intPtr;
			UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>> callbackArray = (UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>>)this;
			if (!flag)
			{
				m_skipInputReference.Disable();
				Action<InputAction.CallbackContext> action = null;
				((GameState_Splash)(object)action).INPUT_OnSkip((InputAction.CallbackContext)this);
				callbackArray = (UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>>)(m_skipInputReference + 368);
				((UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>>*)callbackArray)->RemoveCallback(action);
				dlg = action;
			}
			((UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>>*)callbackArray)->RemoveCallback(dlg);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v190 @ rax_v6+A0]");
			object obj = 0;
			Action item = OnPreloadComplete;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v214 @ rdi_v4+10]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v214 @ rdi_v4+10]");
				bool flag2 = ((List<object>)0).Remove(item);
			}
			base.<Parent>k__BackingField.SetState<GameState_TownProfileInit>();
		}
	}

	private unsafe void TransitionToGame()
	{
		//IL_00ce: Expected Obj, but got I
		//IL_00d3: Expected VT, but got Obj
		//IL_003b: Expected Ref, but got VT
		//IL_0050: Expected Obj, but got I
		//IL_0024: Expected VT, but got Obj
		//IL_00a0: Expected Obj, but got I
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Expected VT, but got Unknown
		//IL_00fe: Expected Ref, but got VT
		bool flag = m_skipInputReference == null;
		IntPtr intPtr = default;
		Action<InputAction.CallbackContext> dlg = (Action<InputAction.CallbackContext>)(nint)intPtr;
		UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>> callbackArray = (UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>>)this;
		if (!flag)
		{
			m_skipInputReference.Disable();
			Action<InputAction.CallbackContext> action = null;
			((GameState_Splash)(object)action).INPUT_OnSkip((InputAction.CallbackContext)this);
			callbackArray = (UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>>)(m_skipInputReference + 368);
			((UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>>*)callbackArray)->RemoveCallback(action);
			dlg = action;
		}
		((UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>>*)callbackArray)->RemoveCallback(dlg);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rax_v5+A0]");
		object obj = 0;
		Action item = OnPreloadComplete;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v111 @ rdi_v3+10]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v111 @ rdi_v3+10]");
			bool flag2 = ((List<object>)0).Remove(item);
		}
		base.<Parent>k__BackingField.SetState<GameState_TownProfileInit>();
	}

	private void INPUT_OnSkip(InputAction.CallbackContext a_obj)
	{
		UISplashScreen splashScreen = m_splashScreen;
		if ((object)m_splashScreen == null || ((UnityEngine.Object)splashScreen).m_CachedPtr == (IntPtr)0 || m_splashComplete)
		{
			return;
		}
		UISplashScreen splashScreen2 = m_splashScreen;
		if ((object)m_splashScreen == null || ((UnityEngine.Object)splashScreen2).m_CachedPtr == (IntPtr)0)
		{
			return;
		}
		UISplashScreen splashScreen3 = m_splashScreen;
		if (splashScreen3.m_sequenceStep == UISplashScreen.ESequenceStep.Hold)
		{
			SplashScreenData.ISplashMember currentMember = splashScreen3.CurrentMember;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			object obj = default;
			if (obj != null)
			{
				float targetTime = splashScreen3.GetTargetTime();
				splashScreen3.m_sequenceTimer = targetTime;
			}
		}
	}

	public GameState_Splash()
	{
		//IL_0015: Expected I, but got Obj
		nint num = (nint)typeof(UnityEngine.Object);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v27 @ rcx_v2 (Il2CppClass<UnityEngine.Object>)+E4]");
		if ((nint)0 != 0)
		{
		}
	}

	private unsafe void <OnEnterState>b__5_0(AsyncOperationHandle<SplashScreenData> obj)
	{
		//IL_0046: Expected Ref, but got VT
		SplashScreenData result = ((AsyncOperationHandle<SplashScreenData>*)obj)->Result;
		UISplashScreen splashScreen = UISplashScreen.Create(result);
		m_splashScreen = splashScreen;
		UISplashScreen splashScreen2 = m_splashScreen;
		Action a_listener = OnSplashComplete;
		splashScreen2.OnCompleteEvent.AddListener(a_listener);
	}
}
