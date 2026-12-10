using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.InputActions;
using Core.Actors.Modules;
using Core.Common;
using Core.Networking;
using Core.Player;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Core.Input.Wrapper;

public class PlayerWrapperInputModule : PlayerWrapperModule_Local
{
	private StateHandler<bool> m_inputPauseOverrides;

	public PlayerInputSubManager.Data Data;

	private bool <IsBlocked>k__BackingField;

	public StateHandler<bool> InputPauseOverride => m_inputPauseOverrides;

	public bool IsBlocked
	{
		get
		{
			return <IsBlocked>k__BackingField;
		}
		private set
		{
			<IsBlocked>k__BackingField = value;
		}
	}

	protected override void OnCreated()
	{
		//IL_003d: Expected Obj, but got I
		//IL_003d: Expected I4, but got Obj
		//IL_005c: Expected Obj, but got I
		Func<List<bool>, bool> a_getValue = StateHandler<bool>.TrueIfAnyTrue;
		StateHandler<bool> stateHandler = new StateHandler<bool>(a_defaultValue: false, a_getValue);
		stateHandler..ctor(false, a_getValue);
		m_inputPauseOverrides = stateHandler;
		StateHandler<bool> inputPauseOverrides = m_inputPauseOverrides;
		Action<bool> a_listener = (Action<bool>)(object)new StateHandler<bool>((byte)(int)this != 0, (Func<List<bool>, bool>)0);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v115 @ rax_v7 (Core.Common.StateHandler`1<System.Boolean>)+28]");
		((CallbackBase<Action<bool>>)0).AddListener(a_listener);
		PlayerInputSubManager.Data data = new PlayerInputSubManager.Data();
		Dictionary<PlayerInputAction, PlayerInputAction.IInstance> actionInstances = new Dictionary<PlayerInputAction, PlayerInputAction.IInstance>();
		data.ActionInstances = actionInstances;
		PlayerWrapper_Local localSource = LocalSource;
		data.Wrapper = localSource;
		data.Action = null;
		Data = data;
		Vector2 moveVal = default;
		Data.SetMoveVal(moveVal);
	}

	protected override void OnDisposed(bool a_isQuitting)
	{
		//IL_0113: Expected Obj, but got I4
		//IL_001f: Expected Obj, but got I
		//IL_002e: Expected I4, but got Obj
		//IL_0075: Expected Obj, but got I
		//IL_008a: Expected Obj, but got I
		bool flag = m_inputPauseOverrides == null;
		object obj = a_isQuitting;
		List<object> list = (List<object>)(object)this;
		if (!flag)
		{
			StateHandler<bool> inputPauseOverrides = m_inputPauseOverrides;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ rax_v15 (Core.Common.StateHandler`1<System.Boolean>)+28]");
			object obj2 = 0;
			Action<bool> action = null;
			((PlayerWrapperInputModule)(object)action).OnInputPauseChanged((byte)(int)this != 0);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v51 @ rdi_v4+10]");
			bool flag2 = (nint)0 == 0;
			obj = this;
			list = (List<object>)(object)action;
			if (!flag2)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v51 @ rdi_v4+10]");
				list = (List<object>)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v51 @ rdi_v4+10]");
				bool flag3 = ((List<object>)0).Remove(action);
				obj = action;
			}
		}
		PlayerInputSubManager.Data data = Data;
		if (data.Action != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D760");
		}
		PlayerInputSubManager.Data data2 = Data;
		data2.Action = null;
	}

	protected override void OnCleanInternal()
	{
		PlayerInputSubManager.Data data = Data;
		if (data.Action != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D760");
		}
		PlayerInputSubManager.Data data2 = Data;
		data2.Action = null;
	}

	private void OnInputPauseChanged(bool a_obj)
	{
		//IL_01ef: Expected I, but got Obj
		//IL_0176: Expected Obj, but got I
		if (!a_obj)
		{
			<IsBlocked>k__BackingField = a_obj;
			PlayerWrapper_Local localSource = LocalSource;
			localSource.<PlayerInput>k__BackingField.ActivateInput();
			return;
		}
		<IsBlocked>k__BackingField = true;
		PlayerWrapper_Local localSource2 = LocalSource;
		PlayerInput playerInput = localSource2.<PlayerInput>k__BackingField;
		InputActionMap currentActionMap = playerInput.m_CurrentActionMap;
		if (playerInput.m_CurrentActionMap != null && currentActionMap.m_EnabledActionsCount > 0)
		{
			currentActionMap.m_State.DisableAllActions(playerInput.m_CurrentActionMap);
		}
		playerInput.m_InputActive = false;
		PlayerWrapper_Local localSource3 = LocalSource;
		PlayerWrapperInputModule inputModule = localSource3.m_inputModule;
		nint num = (nint)typeof(Vector2);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v123 @ rax_v9 (Il2CppClass<UnityEngine.Vector2>)+B8]");
		nint num2 = 0;
		Vector2 moveVal = default;
		inputModule.Data.SetMoveVal(moveVal);
		if (NetworkState.IsOnlineCoopClient)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1806980B0");
			PlayerWrapper_Local localSource4 = LocalSource;
			ComponentCollection<MoveableModule.Component> inputModule2 = (ComponentCollection<MoveableModule.Component>)(object)localSource4.m_inputModule;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v128 @ rcx_v11 (Core.Actors.ComponentCollection`1<Core.Actors.Modules.MoveableModule+Component>)+10]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v115 @ rdx_v8+38]");
			if (inputModule2.TryGet(0, out var a_outComponent))
			{
				a_outComponent.ClearMovement();
				a_outComponent.Commit();
			}
		}
	}
}
