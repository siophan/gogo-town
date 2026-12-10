using System;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Options;
using Core.Platform;
using Core.SKUData;
using Core.UI.Menus.FrontEnd;
using Core.UI.PlayerModules;
using Cpp2ILInjected;
using UnityEngine;

namespace Core.States;

public class GameState_FrontEnd : MonoState
{
	private bool ShouldDisplayDataCollection
	{
		get
		{
			//IL_00d4: Expected I4, but got Obj
			//IL_00a1: Expected Obj, but got I4
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			GameManager gameManager = default;
			if ((object)gameManager != null)
			{
				SKUDataSetup sKU = gameManager.SKU;
				if ((object)sKU != null)
				{
					if (!sKU.ShowDataCollection)
					{
						return false;
					}
					PlatformOptions options = GameOptions.Options;
					if (options != null)
					{
						int option = options.GetOption(EOptionsKeys.analytics_prompted, 0);
						object obj = option - 1;
						bool flag = obj == null;
						return !flag;
					}
				}
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}
	}

	protected override void OnEnterState(IState a_fromState)
	{
		//IL_00c2: Expected Obj, but got I
		NetworkState.ResetOnlineClientState();
		GameModeData.Instance activeGameMode = GameState_Run_In.GetActiveGameMode();
		if (activeGameMode != null)
		{
			WorldData activeWorldData = activeGameMode.m_activeWorldData;
			if ((object)activeGameMode.m_activeWorldData != null && ((UnityEngine.Object)activeWorldData).m_CachedPtr != (IntPtr)0)
			{
				WorldData activeWorldData2 = activeGameMode.m_activeWorldData;
				if (activeWorldData2.m_isTutorial)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v220 @ rax_v25+90]");
					GameState_Run_In state = ((MonoStateMachine)0).GetState<GameState_Run_In>();
					GameModeData.Instance instance = new GameModeData.Instance();
					state.<ActiveGameMode>k__BackingField = instance;
				}
			}
		}
		PlatformController instance2 = Singleton<PlatformController>.Instance;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			object obj2 = default;
			if (obj2 != null)
			{
				return;
			}
		}
		UIMenu_FrontEndBase uIMenu_FrontEndBase = IUIStack.OpenPrimary<UIMenu_FrontEndBase>();
		UIMenu_FrontEnd uIMenu_FrontEnd = IUIStack.OpenPrimary<UIMenu_FrontEnd>();
	}

	protected override void OnExitState(IState a_toState)
	{
		IUIStack.ClosePrimary<UIMenu_FrontEndBase>();
	}

	public static void ShowMenu()
	{
		UIMenu_FrontEndBase uIMenu_FrontEndBase = IUIStack.OpenPrimary<UIMenu_FrontEndBase>();
		UIMenu_FrontEnd uIMenu_FrontEnd = IUIStack.OpenPrimary<UIMenu_FrontEnd>();
	}

	public GameState_FrontEnd()
	{
		//IL_0015: Expected I, but got Obj
		nint num = (nint)typeof(UnityEngine.Object);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v27 @ rcx_v2 (Il2CppClass<UnityEngine.Object>)+E4]");
		if ((nint)0 != 0)
		{
		}
	}
}
