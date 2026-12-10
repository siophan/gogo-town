using System;
using Core.Managers.Common;
using Core.SKUData;
using Core.Saving;
using Cpp2ILInjected;
using UnityEngine;

namespace Core.States;

public class GameState_TownProfileInit : MonoState
{
	protected override void OnEnterState(IState a_fromState)
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		GameManager gameManager = default;
		SKUDataSetup sKU = gameManager.SKU;
		if (!sKU.DisableSaves)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800116D0");
			Action a_callback = EVENT_OnActiveProfileLoaded;
			LoadSaveManager loadSaveManager = default;
			loadSaveManager.InitTownProfiles(a_callback);
		}
		else
		{
			base.<Parent>k__BackingField.SetState<GameState_FrontEnd>();
		}
	}

	private void EVENT_OnActiveProfileLoaded()
	{
		base.<Parent>k__BackingField.SetState<GameState_FrontEnd>();
	}

	private void OnComplete()
	{
		base.<Parent>k__BackingField.SetState<GameState_FrontEnd>();
	}

	public GameState_TownProfileInit()
	{
		//IL_0015: Expected I, but got Obj
		nint num = (nint)typeof(UnityEngine.Object);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v27 @ rcx_v2 (Il2CppClass<UnityEngine.Object>)+E4]");
		if ((nint)0 != 0)
		{
		}
	}
}
