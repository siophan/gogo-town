using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Input.Modules;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Options;
using Core.Options.ParamTypes;
using Core.Player;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.Users;
using UnityEngine.InputSystem.Utilities;

namespace Core.Input;

public class InputManager : SingletonManager<InputManager>
{
	public enum EControlType
	{
		Unknown,
		MKB,
		Controller
	}

	public const string MKB_GROUP = "Keyboard&Mouse";

	public const string GAMEPAD_GROUP = "Gamepad";

	public InputActionReference CancelActionRef;

	private bool m_enableNavigation;

	private PlayerInputManager m_playerInputManager;

	private Dictionary<Guid, List<Guid>> m_compositeBindingLookup;

	private MouseModule <MouseModule>k__BackingField;

	public Callback<ELocalPlayerId, EControlType> OnControllerChange;

	public Callback<ELocalPlayerId> OnGlyphChange;

	private const string BUTTON_SOUTH = "<Gamepad>/buttonSouth";

	private const string BUTTON_EAST = "<Gamepad>/buttonEast";

	private const string SUBMIT = "*/{Submit}";

	private const string CANCEL = "*/{Cancel}";

	private static readonly List<InputBinding> s_invertedBindings;

	public PlayerInputManager PlayerInputManager => m_playerInputManager;

	public PlayerWrapper_Local PrimaryPlayer
	{
		get
		{
			//IL_0012: Expected Obj, but got I
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
			object obj = default;
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v27 @ rax_v2+88]");
				return (PlayerWrapper_Local)0;
			}
			return (PlayerWrapper_Local)(object)new NullReferenceException();
		}
	}

	public MouseModule MouseModule
	{
		get
		{
			return <MouseModule>k__BackingField;
		}
		private set
		{
			<MouseModule>k__BackingField = value;
		}
	}

	public override void OnGameExitInternal()
	{
	}

	protected unsafe override void OnDestroy()
	{
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Expected VT, but got Unknown
		//IL_006e: Expected Ref, but got VT
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Expected VT, but got Unknown
		//IL_00ab: Expected Ref, but got VT
		PlayerInputManager playerInputManager = m_playerInputManager;
		if ((object)m_playerInputManager != null && ((UnityEngine.Object)playerInputManager).m_CachedPtr != (IntPtr)0)
		{
			Action<PlayerInput> action = HandleOnPlayerJoined;
			if (action == null)
			{
				ArgumentNullException ex = new ArgumentNullException("value");
				ex..ctor("value");
				throw ex;
			}
			UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>> callbackArray = (UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>>)(m_playerInputManager + 144);
			((UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>>*)callbackArray)->RemoveCallback(action);
			Action<PlayerInput> action2 = HandleOnLocalPlayerLeft;
			if (action2 == null)
			{
				ArgumentNullException ex2 = new ArgumentNullException("value");
				ex2..ctor("value");
				throw ex2;
			}
			UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>> callbackArray2 = (UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>>)(m_playerInputManager + 224);
			((UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>>*)callbackArray2)->RemoveCallback(action2);
		}
	}

	protected override void AddModulesInternal()
	{
		MouseModule mouseModule = new MouseModule();
		<MouseModule>k__BackingField = mouseModule;
		AddModule(<MouseModule>k__BackingField);
		Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 78 Invalid \"Jump target not found in method: 0x180A068B0\"");
	}

	private unsafe void InitDefaultPlayer()
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Expected VT, but got Unknown
		//IL_003d: Expected Ref, but got VT
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Expected VT, but got Unknown
		//IL_007a: Expected Ref, but got VT
		//IL_009d: Expected I4, but got I8
		PlayerInputManager component = GetComponent<PlayerInputManager>();
		m_playerInputManager = component;
		Action<PlayerInput> action = HandleOnPlayerJoined;
		if (action != null)
		{
			UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>> callbackArray = (UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>>)(m_playerInputManager + 144);
			((UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>>*)callbackArray)->AddCallback(action);
			Action<PlayerInput> action2 = HandleOnLocalPlayerLeft;
			if (action2 != null)
			{
				UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>> callbackArray2 = (UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>>)(m_playerInputManager + 224);
				((UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>>*)callbackArray2)->AddCallback(action2);
				InputDevice pairWithDevice = default;
				PlayerInput playerInput = m_playerInputManager.JoinPlayer(0, -1, null, pairWithDevice);
				return;
			}
			ArgumentNullException ex = new ArgumentNullException("value");
			ex..ctor("value");
			throw ex;
		}
		ArgumentNullException ex2 = new ArgumentNullException("value");
		ex2..ctor("value");
		throw ex2;
	}

	public void TriggerControllerChange(ELocalPlayerId a_identifier, EControlType a_controlType)
	{
		if (OnControllerChange != null)
		{
			((Callback<System.Int32Enum, System.Int32Enum>)(object)OnControllerChange).Invoke((System.Int32Enum)a_identifier, (System.Int32Enum)a_controlType);
		}
	}

	public void TriggerGlyphChange(ELocalPlayerId a_identifier)
	{
		if (OnGlyphChange != null)
		{
			((Callback<System.Int32Enum>)(object)OnGlyphChange).Invoke((System.Int32Enum)a_identifier);
		}
	}

	public void OnPrimaryPlayerCreated()
	{
		//IL_001b: Expected Obj, but got I
		GenerateCompositeLookup();
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rax_v4+88]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rax_v4+88]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v64 @ rbx_v1+10]");
			if ((nint)0 != 0)
			{
				DoInvertAB();
				if (GameOptions.RefreshAllOptions != null)
				{
					GameOptions.RefreshAllOptions.Invoke();
				}
			}
		}
		ApplyBindings();
	}

	public unsafe bool IsMouseActiveController()
	{
		//IL_01c3: Expected Obj, but got I
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Expected Obj, but got Unknown
		//IL_00c2: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		object obj = default;
		object obj2 = default;
		Dictionary<ELocalPlayerId, PlayerWrapper_Local> dictionary2 = default;
		while (true)
		{
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v102 @ stack_-28_v10+1C]");
				if (obj2 != null)
				{
					break;
				}
				Dictionary<ELocalPlayerId, PlayerWrapper_Local> dictionary = dictionary2;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v102 @ stack_-28_v10+18]");
				if ((nint)dictionary >= 0)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v102 @ stack_-28_v10+10]");
				ELocalPlayerId eLocalPlayerId = ELocalPlayerId.Primary;
				Dictionary<ELocalPlayerId, PlayerWrapper_Local> dictionary3 = (Dictionary<ELocalPlayerId, PlayerWrapper_Local>)(dictionary2 + 1);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v102 @ stack_-28_v10+10]");
				bool flag = dictionary3.TryGetValue(ELocalPlayerId.Primary, out *(PlayerWrapper_Local*)null);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v328 @ rax_v34 (System.Boolean)+A8]");
				nint num = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v111 @ rdx_v14 (Core.Input.Wrapper.ELocalPlayerId)+20+v92 @ stack_-20_v9 (System.Collections.Generic.Dictionary`2<Core.Input.Wrapper.ELocalPlayerId, Core.Input.Wrapper.PlayerWrapper_Local>)*4]");
				bool flag2 = ((Dictionary<System.Int32Enum, object>)num).TryGetValue((System.Int32Enum)0, out var _);
				bool flag3 = !flag2;
				dictionary2 = dictionary3;
				if (!flag3)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v200 @ stack_18_v11 (System.Object)+E8]");
					bool flag4 = (nint)0 != 1;
					dictionary2 = dictionary3;
					if (!flag4)
					{
						return true;
					}
				}
				continue;
			}
			throw new NullReferenceException();
		}
		bool flag5 = obj == null;
		InputManager inputManager = (InputManager)0;
		if (!flag5)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v102 @ stack_-28_v10+1C]");
			if (obj2 == null)
			{
				return false;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			inputManager = null;
		}
		throw new NullReferenceException();
	}

	protected override void PostInitInternal()
	{
		Action<EOptionsKeys> a_callback = EVENT_OnInvertAB;
		GameOptions.AddEventListener(EOptionsKeys.invert_ab, a_callback);
		Action<EOptionsKeys> a_callback2 = EVENT_OnResetBinds;
		GameOptions.AddEventListener(EOptionsKeys.clear_binds, a_callback2);
	}

	public void ApplyBinding(string a_json, InputActionReference a_reference)
	{
		//IL_01b2: Expected Obj, but got I
		//IL_0068: Expected Obj, but got I
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		while (true)
		{
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v80 @ stack_-20_v3+1C]");
				if (obj2 == null)
				{
					object obj3 = obj4;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v80 @ stack_-20_v3+18]");
					if ((nint)obj3 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v80 @ stack_-20_v3+10]");
						object obj5 = 0;
						object obj6 = obj4 + 1;
						PlayerManager playerManager = SingletonManager<PlayerManager>.s_instance;
						Dictionary<ELocalPlayerId, PlayerWrapper_Local> localPlayers = playerManager.m_localPlayers;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v397 @ rdx_v10+20+v265 @ stack_-18_v2*4]");
						bool flag = ((Dictionary<System.Int32Enum, object>)(object)localPlayers).TryGetValue((System.Int32Enum)0, out object value);
						bool flag2 = !flag;
						obj4 = obj6;
						if (!flag2)
						{
							InputAction action = ((PlayerWrapper_Local)value).GetAction(a_reference);
							InputActionRebindingExtensions.LoadBindingOverridesFromJson(action, a_json);
							obj4 = obj6;
						}
						continue;
					}
					break;
				}
				break;
			}
			throw new NullReferenceException();
		}
		bool flag3 = obj == null;
		InputManager inputManager = (InputManager)0;
		if (!flag3)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v80 @ stack_-20_v3+1C]");
			if (obj2 == null)
			{
				return;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			inputManager = null;
		}
		throw new NullReferenceException();
	}

	public unsafe void ApplyBindingsForPlayer(PlayerWrapper_Local a_playerWrapperLocal)
	{
		//IL_003c: Expected Obj, but got Ref
		//IL_00c3: Expected I, but got Obj
		//IL_00d1: Expected I, but got Obj
		//IL_00e1: Expected Obj, but got I
		//IL_0122: Expected Obj, but got I
		//IL_01a6: Expected I, but got Obj
		//IL_01e6: Expected I, but got Obj
		PlatformOptions options = GameOptions.Options;
		IEnumerable<OptionParamBase> paramsOfType = options.GetParamsOfType(OptionParamBase.EControlType.Rebind);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
		object obj2 = default;
		object obj = (object)(&obj2);
		InputAction inputAction = null;
		object obj3 = default;
		InputAction inputAction2 = default;
		object obj5 = default;
		InputActionReference a_ref = default;
		string json = default;
		while (obj2 != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			if (obj3 != null)
			{
				bool flag = obj2 == null;
				inputAction = null;
				if (!flag)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D280");
					bool flag2 = inputAction2 == null;
					inputAction = null;
					if (flag2)
					{
						continue;
					}
					nint num = (nint)inputAction2;
					nint num2 = (nint)typeof(OptionParam_RebindBase);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v201 @ rdx_v10 (Il2CppClass<Core.Options.ParamTypes.OptionParam_RebindBase>)+130]");
					InputAction inputAction3 = (InputAction)0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v206 @ r8_v11 (Il2CppClass<UnityEngine.InputSystem.InputAction>)+130]");
					nint num3 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v201 @ rdx_v10 (Il2CppClass<Core.Options.ParamTypes.OptionParam_RebindBase>)+130]");
					bool flag3 = num3 < 0;
					inputAction = null;
					if (flag3)
					{
						continue;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v206 @ r8_v11 (Il2CppClass<UnityEngine.InputSystem.InputAction>)+C8]");
					object obj4 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v211 @ rax_v19+FFFFFFF8+v210 @ rax_v18 (UnityEngine.InputSystem.InputAction)*8]");
					if (0 != (nint)typeof(OptionParam_RebindBase))
					{
						continue;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v206 @ r8_v11 (Il2CppClass<UnityEngine.InputSystem.InputAction>)+1F8] (should have been resolved before IL gen)");
					if (obj5 == null)
					{
						continue;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v212 @ rax_v21+10]");
					if ((nint)0 > (nint)0)
					{
						nint num4 = (nint)inputAction2;
						Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v355 @ rdx_v12 (Il2CppClass<UnityEngine.InputSystem.InputAction>)+238] (should have been resolved before IL gen)");
						if ((object)a_playerWrapperLocal == null)
						{
							throw new NullReferenceException();
						}
						InputAction action = a_playerWrapperLocal.GetAction(a_ref);
						nint num5 = (nint)inputAction2;
						Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v363 @ rdx_v15 (Il2CppClass<UnityEngine.InputSystem.InputAction>)+1F8] (should have been resolved before IL gen)");
						InputActionRebindingExtensions.LoadBindingOverridesFromJson(action, json);
					}
					continue;
				}
				throw new NullReferenceException();
			}
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			}
			return;
		}
		throw new NullReferenceException();
	}

	private unsafe void ApplyBindings()
	{
		//IL_003d: Expected Obj, but got I4
		//IL_0046: Expected VT, but got I4
		//IL_0363: Expected Obj, but got Ref
		//IL_008a: Expected VT, but got I4
		//IL_00ab: Invalid comparison between VT and I4
		//IL_00ba: Expected VT, but got I4
		//IL_00d0: Expected Obj, but got VT
		//IL_00de: Expected I, but got Obj
		//IL_00ee: Expected Obj, but got I
		//IL_0166: Expected VT, but got I4
		//IL_041f: Invalid comparison between VT and I4
		//IL_042e: Expected VT, but got I4
		//IL_012a: Expected Obj, but got I
		//IL_014f: Expected VT, but got I4
		//IL_0481: Invalid comparison between VT and I4
		//IL_0180: Expected Obj, but got VT
		//IL_01e7: Expected Obj, but got VT
		//IL_022b: Expected Obj, but got VT
		//IL_026d: Expected VT, but got Obj
		//IL_028b: Expected Obj, but got I
		//IL_02aa: Expected VT, but got Obj
		//IL_02c8: Expected Obj, but got I
		//IL_046b: Expected Obj, but got I4
		//IL_0473: Expected VT, but got Ref
		//IL_02de: Expected Obj, but got VT
		//IL_031e: Expected Obj, but got VT
		//IL_0348: Expected Obj, but got I4
		PlatformOptions options = GameOptions.Options;
		IEnumerable<OptionParamBase> paramsOfType = options.GetParamsOfType(OptionParamBase.EControlType.Rebind);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
		object obj = 0;
		Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator enumerator = (Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator)0;
		object obj2 = default;
		object obj3 = default;
		Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator enumerator2 = default;
		object obj9 = default;
		InputActionReference inputActionReference = default;
		string json = default;
		object obj12 = default;
		Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator enumerator4 = default;
		PlayerWrapper_Local playerWrapper_Local = default;
		InputActionReference a_ref = default;
		string json2 = default;
		while (obj2 != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			if (obj3 != null)
			{
				bool flag = obj2 == null;
				enumerator = (Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator)0;
				if (!flag)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D280");
					bool flag2 = enumerator2 == (Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator)(object)0;
					enumerator = (Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator)0;
					if (flag2)
					{
						continue;
					}
					object obj4 = enumerator2;
					nint num = (nint)typeof(OptionParam_RebindBase);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v294 @ r8_v12 (Il2CppClass<Core.Options.ParamTypes.OptionParam_RebindBase>)+130]");
					object obj5 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v225 @ r9_v2+130]");
					nint num2 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v294 @ r8_v12 (Il2CppClass<Core.Options.ParamTypes.OptionParam_RebindBase>)+130]");
					if (num2 >= 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v225 @ r9_v2+C8]");
						object obj6 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v490 @ rcx_v32+FFFFFFF8+v477 @ rcx_v13*8]");
						bool flag3 = 0 == (nint)typeof(OptionParam_RebindBase);
						enumerator = (Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator)1;
						if (flag3)
						{
							goto IL_0416;
						}
					}
					enumerator = (Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator)0;
					goto IL_0416;
				}
				throw new NullReferenceException();
			}
			object obj7 = (object)(&obj2);
			if (obj7 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			}
			return;
			IL_0416:
			bool flag4 = enumerator == (Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator)(object)0;
			Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator enumerator3 = (Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator)0;
			if (!flag4)
			{
				enumerator3 = enumerator2;
			}
			if (enumerator3 == (Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator)(object)0)
			{
				continue;
			}
			object obj8 = enumerator3;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v537 @ rdx_v11+1F8] (should have been resolved before IL gen)");
			bool flag5 = obj9 == null;
			enumerator = enumerator3;
			if (flag5)
			{
				continue;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v298 @ rax_v21+10]");
			bool flag6 = (nint)0 <= (nint)0;
			enumerator = enumerator3;
			if (flag6)
			{
				continue;
			}
			object obj10 = enumerator3;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v541 @ rdx_v13+238] (should have been resolved before IL gen)");
			bool flag7 = (object)inputActionReference == null;
			enumerator = enumerator3;
			if (!flag7)
			{
				InputAction action = inputActionReference.action;
				object obj11 = enumerator3;
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v590 @ rdx_v17+1F8] (should have been resolved before IL gen)");
				InputActionRebindingExtensions.LoadBindingOverridesFromJson(action, json);
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
				bool flag8 = obj12 == null;
				enumerator = (Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator)action;
				if (!flag8)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v599 @ rax_v30+A8]");
					object obj13 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v599 @ rax_v30+A8]");
					bool flag9 = (nint)0 == 0;
					enumerator = (Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator)action;
					if (!flag9)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v610 @ r9_v9+2C]");
						object obj4 = 0;
						bool flag10 = true;
						while (enumerator4.MoveNext())
						{
							object obj14 = enumerator3;
							Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v693 @ rdx_v24+238] (should have been resolved before IL gen)");
							if ((object)playerWrapper_Local != null)
							{
								InputAction action2 = playerWrapper_Local.GetAction(a_ref);
								object obj15 = enumerator3;
								Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v701 @ rdx_v27+1F8] (should have been resolved before IL gen)");
								InputActionRebindingExtensions.LoadBindingOverridesFromJson(action2, json2);
								obj4 = 0;
								flag10 = true;
								continue;
							}
							throw new NullReferenceException();
						}
						obj = 2;
						enumerator = (Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator)(&enumerator4);
						continue;
					}
					throw new NullReferenceException();
				}
				throw new NullReferenceException();
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	private unsafe void EVENT_OnResetBinds(EOptionsKeys a_obj)
	{
		//IL_0079: Expected Obj, but got Ref
		//IL_0082: Expected VT, but got I4
		//IL_0109: Expected I, but got Obj
		//IL_0117: Expected I, but got Obj
		//IL_0127: Expected Obj, but got I
		//IL_0163: Expected Obj, but got I
		//IL_0188: Expected Obj, but got I4
		//IL_01b5: Expected I, but got Obj
		//IL_026a: Expected Obj, but got I
		//IL_0289: Expected Obj, but got I
		//IL_02ac: Expected Obj, but got I
		//IL_04ad: Expected I, but got Obj
		//IL_02d7: Expected I, but got Obj
		//IL_0357: Expected I, but got Obj
		//IL_0367: Expected Obj, but got I
		//IL_0377: Expected Obj, but got I
		//IL_032a: Expected I, but got Obj
		PlatformOptions options = GameOptions.Options;
		bool flag = options == null;
		PlatformOptions platformOptions = null;
		if (!flag)
		{
			IEnumerable<OptionParamBase> paramsOfType = options.GetParamsOfType(OptionParamBase.EControlType.Rebind);
			bool flag2 = paramsOfType == null;
			platformOptions = options;
			if (!flag2)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
				object obj2 = default;
				object obj = (object)(&obj2);
				Dictionary<ELocalPlayerId, PlayerWrapper_Local>.ValueCollection.Enumerator enumerator = (Dictionary<ELocalPlayerId, PlayerWrapper_Local>.ValueCollection.Enumerator)0;
				platformOptions = null;
				object obj3 = default;
				PlatformOptions platformOptions2 = default;
				object obj6 = default;
				object obj7 = default;
				Dictionary<ELocalPlayerId, PlayerWrapper_Local>.ValueCollection.Enumerator enumerator2 = default;
				PlayerWrapper_Local playerWrapper_Local = default;
				InputActionReference a_ref = default;
				InputActionReference inputActionReference = default;
				Dictionary<ELocalPlayerId, PlayerWrapper_Local>.ValueCollection.Enumerator enumerator3 = default;
				while (obj2 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
					if (obj3 != null)
					{
						bool flag3 = obj2 == null;
						platformOptions = null;
						if (!flag3)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D280");
							bool flag4 = platformOptions2 == null;
							platformOptions = null;
							if (flag4)
							{
								continue;
							}
							nint num = (nint)platformOptions2;
							nint num2 = (nint)typeof(OptionParam_RebindBase);
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v264 @ r8_v16 (Il2CppClass<Core.Options.ParamTypes.OptionParam_RebindBase>)+130]");
							object obj4 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v256 @ r9_v8 (Il2CppClass<Core.Options.PlatformOptions>)+130]");
							nint num3 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v264 @ r8_v16 (Il2CppClass<Core.Options.ParamTypes.OptionParam_RebindBase>)+130]");
							if (num3 >= 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v256 @ r9_v8 (Il2CppClass<Core.Options.PlatformOptions>)+C8]");
								object obj5 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v659 @ rcx_v37+FFFFFFF8+v645 @ rcx_v21*8]");
								bool flag5 = 0 == (nint)typeof(OptionParam_RebindBase);
								platformOptions = (PlatformOptions)1;
								if (flag5)
								{
									goto IL_044d;
								}
							}
							platformOptions = null;
							goto IL_044d;
						}
						throw new NullReferenceException();
					}
					if (obj != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
					}
					DoInvertAB();
					GameOptions.Save();
					return;
					IL_044d:
					bool flag6 = platformOptions == null;
					PlatformOptions platformOptions3 = null;
					if (!flag6)
					{
						platformOptions3 = platformOptions2;
					}
					if (platformOptions3 == null)
					{
						continue;
					}
					nint num4 = (nint)platformOptions3;
					Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v711 @ rdx_v17 (Il2CppClass<Core.Options.PlatformOptions>)+1F8] (should have been resolved before IL gen)");
					bool flag7 = obj6 == null;
					platformOptions = platformOptions3;
					if (flag7)
					{
						continue;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v268 @ rax_v35+10]");
					bool flag8 = (nint)0 <= (nint)0;
					platformOptions = platformOptions3;
					if (flag8)
					{
						continue;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
					bool flag9 = obj7 == null;
					platformOptions = platformOptions3;
					if (!flag9)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v473 @ rax_v36+A8]");
						bool flag10 = (nint)0 == 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v473 @ rax_v36+A8]");
						platformOptions = (PlatformOptions)0;
						if (!flag10)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v473 @ rax_v36+A8]");
							Dictionary<ELocalPlayerId, PlayerWrapper_Local>.ValueCollection values = ((Dictionary<ELocalPlayerId, PlayerWrapper_Local>)0).Values;
							bool flag11 = values == null;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v473 @ rax_v36+A8]");
							platformOptions = (PlatformOptions)0;
							if (!flag11)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1818719F0");
								nint num5 = 0;
								while (enumerator2.MoveNext())
								{
									nint num6 = (nint)platformOptions3;
									Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v751 @ rdx_v29 (Il2CppClass<Core.Options.PlatformOptions>)+238] (should have been resolved before IL gen)");
									bool flag12 = (object)playerWrapper_Local == null;
									platformOptions = platformOptions3;
									if (!flag12)
									{
										InputAction action = playerWrapper_Local.GetAction(a_ref);
										InputActionRebindingExtensions.RemoveAllBindingOverrides(action);
										num5 = unchecked((nint)null);
										continue;
									}
									throw new NullReferenceException();
								}
								nint num7 = (nint)platformOptions3;
								Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v756 @ rdx_v23 (Il2CppClass<Core.Options.PlatformOptions>)+238] (should have been resolved before IL gen)");
								bool flag13 = (object)inputActionReference == null;
								platformOptions = platformOptions3;
								if (!flag13)
								{
									InputAction action2 = inputActionReference.action;
									InputActionRebindingExtensions.RemoveAllBindingOverrides(action2);
									nint num8 = (nint)platformOptions3;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25100]");
									object obj8 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v764 @ rax_v46+B8]");
									object obj9 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v763 @ r8_v19 (Il2CppClass<Core.Options.PlatformOptions>)+208] (should have been resolved before IL gen)");
									enumerator = enumerator3;
									platformOptions = platformOptions3;
									continue;
								}
								throw new NullReferenceException();
							}
							throw new NullReferenceException();
						}
						throw new NullReferenceException();
					}
					throw new NullReferenceException();
				}
				throw new NullReferenceException();
			}
		}
		throw new NullReferenceException();
	}

	public unsafe static string Print(InputDevice a_device)
	{
		//IL_002a: Expected I, but got Obj
		//IL_00dc: Invalid comparison between VT and I4
		//IL_0148: Expected I, but got Obj
		//IL_0090: Expected I, but got Obj
		//IL_0103: Expected Obj, but got I
		//IL_0113: Expected Obj, but got I
		//IL_011b: Expected VT, but got Obj
		//IL_0132: Expected VT, but got Obj
		//IL_01b7: Expected I, but got Obj
		//IL_021f: Expected I, but got Obj
		//IL_02d0: Invalid comparison between VT and I4
		//IL_033c: Expected I, but got Obj
		//IL_0284: Expected I, but got Obj
		//IL_02f7: Expected Obj, but got I
		//IL_0307: Expected Obj, but got I
		//IL_030f: Expected VT, but got Obj
		//IL_0326: Expected VT, but got Obj
		//IL_03ff: Expected VT, but got Ref
		//IL_03ad: Expected I, but got Obj
		object[] array = new object[8];
		if (a_device != null)
		{
			nint num = (nint)array;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
			object obj = default;
			if (obj == null)
			{
				ArrayTypeMismatchException ex = new ArrayTypeMismatchException();
				throw ex;
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
		object obj2 = default;
		if (obj2 != null)
		{
			nint num2 = (nint)array;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
			object obj3 = default;
			if (obj3 == null)
			{
				ArrayTypeMismatchException ex2 = new ArrayTypeMismatchException();
				throw ex2;
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
		InternedString internedString = ((InputControl)a_device).m_Name;
		InternedString internedString2;
		if (((InputControl)a_device).m_Name == (InternedString)(object)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25100]");
			object obj4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v220 @ rax_v68+B8]");
			object obj5 = 0;
			internedString = (InternedString)obj5;
			bool flag = obj5 == null;
			internedString2 = (InternedString)obj5;
			if (flag)
			{
				goto IL_0177;
			}
		}
		nint num3 = (nint)array;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
		object obj6 = default;
		bool flag2 = obj6 == null;
		internedString2 = internedString;
		if (!flag2)
		{
			goto IL_0177;
		}
		ArrayTypeMismatchException ex3 = new ArrayTypeMismatchException();
		throw ex3;
		IL_0177:
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
		object obj7 = default;
		if (obj7 != null)
		{
			nint num4 = (nint)array;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
			object obj8 = default;
			if (obj8 == null)
			{
				ArrayTypeMismatchException ex4 = new ArrayTypeMismatchException();
				throw ex4;
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
		object obj9 = default;
		if (obj9 != null)
		{
			nint num5 = (nint)array;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
			object obj10 = default;
			if (obj10 == null)
			{
				ArrayTypeMismatchException ex5 = new ArrayTypeMismatchException();
				throw ex5;
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
		object obj11 = default;
		if (obj11 != null)
		{
			nint num6 = (nint)array;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
			object obj12 = default;
			if (obj12 == null)
			{
				ArrayTypeMismatchException ex6 = new ArrayTypeMismatchException();
				throw ex6;
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
		InternedString internedString3 = ((InputControl)a_device).m_Layout;
		InternedString internedString4;
		if (((InputControl)a_device).m_Layout == (InternedString)(object)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25100]");
			object obj13 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v532 @ rax_v62+B8]");
			object obj14 = 0;
			internedString3 = (InternedString)obj14;
			bool flag3 = obj14 == null;
			internedString4 = (InternedString)obj14;
			if (flag3)
			{
				goto IL_036b;
			}
		}
		nint num7 = (nint)array;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
		object obj15 = default;
		bool flag4 = obj15 == null;
		internedString4 = internedString3;
		if (!flag4)
		{
			goto IL_036b;
		}
		ArrayTypeMismatchException ex7 = new ArrayTypeMismatchException();
		throw ex7;
		IL_036b:
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
		InputDeviceDescription inputDeviceDescription = default;
		object obj16 = inputDeviceDescription;
		if (obj16 != null)
		{
			nint num8 = (nint)array;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
			object obj17 = default;
			if (obj17 == null)
			{
				ArrayTypeMismatchException ex8 = new ArrayTypeMismatchException();
				throw ex8;
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
		System.ParamsArray paramsArray = new System.ParamsArray(array);
		return string.FormatHelper((IFormatProvider)null, "[{0} : id:{1} name:{2}, native:{3}, Synthetic:{4}, Remote:{5}, Layout:{6}, description:{7}]", (System.ParamsArray)(&inputDeviceDescription));
	}

	private void EVENT_OnInvertAB(EOptionsKeys a_obj)
	{
		//IL_0015: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rax_v3+88]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rax_v3+88]");
		if ((nint)0 == 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v64 @ rbx_v1+10]");
		if ((nint)0 != 0)
		{
			DoInvertAB();
			if (GameOptions.RefreshAllOptions != null)
			{
				GameOptions.RefreshAllOptions.Invoke();
			}
		}
	}

	private unsafe void DoInvertAB()
	{
		//IL_0015: Expected Obj, but got I
		//IL_0086: Expected Obj, but got I4
		//IL_00aa: Expected Obj, but got I
		//IL_00bf: Expected Obj, but got I
		//IL_013b: Expected Obj, but got Ref
		//IL_015f: Expected Obj, but got I
		//IL_016e: Expected VT, but got I4
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Expected Obj, but got Unknown
		//IL_01bc: Invalid comparison between VT and I4
		//IL_0222: Expected Obj, but got Ref
		//IL_0247: Expected Obj, but got I
		//IL_025d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0262: Expected Obj, but got Unknown
		//IL_02a0: Expected VT, but got Ref
		//IL_02c9: Expected VT, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ rax_v4+88]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ rax_v4+88]");
		if ((nint)0 == 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v94 @ rbx_v2+10]");
		if ((nint)0 == 0)
		{
			return;
		}
		PlatformOptions options = GameOptions.Options;
		int option = options.GetOption(EOptionsKeys.invert_ab, 0);
		object obj2 = option - 1;
		bool a_invert = obj2 == null;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v220 @ rax_v17+88]");
		object obj3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v212 @ rbx_v5+E0]");
		Component component = (Component)0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v213 @ rbx_v6 (UnityEngine.Component)+9E]");
		if ((nint)0 == 0)
		{
			GameObject gameObject = component.gameObject;
			if (gameObject.activeInHierarchy)
			{
				((PlayerInput)component).InitializeActions();
			}
		}
		object obj4 = default;
		ReadOnlyArray<InputActionMap> actionMaps = ((InputActionAsset)(&obj4)).actionMaps;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v668 @ rax_v19 (UnityEngine.InputSystem.Utilities.ReadOnlyArray`1<UnityEngine.InputSystem.InputActionMap>)+8]");
		object obj5 = -1;
		List<InputBinding>.Enumerator enumerator = (List<InputBinding>.Enumerator)0;
		object obj6 = obj5;
		object obj8 = default;
		ReadOnlyArray<InputAction>.Enumerator enumerator2 = default;
		object obj11 = default;
		object obj15 = default;
		ReadOnlyArray<InputAction>.Enumerator enumerator3 = default;
		List<InputBinding>.Enumerator enumerator5 = default;
		while (true)
		{
			object obj7 = obj6 - obj8;
			bool flag = obj7 == null;
			bool flag2 = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj6) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj8);
			object obj9 = obj6;
			if (!flag2)
			{
				obj9 = obj6 + 1;
				object obj10 = obj9 - obj8;
				flag = obj10 == null;
				obj6 = obj9;
			}
			if (flag)
			{
				return;
			}
			if (enumerator2 == (ReadOnlyArray<InputAction>.Enumerator)(object)0)
			{
				break;
			}
			if ((nint)obj9 < enumerator2.m_IndexStart)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v172 @ stack_-188_v4 (UnityEngine.InputSystem.Utilities.ReadOnlyArray`1<UnityEngine.InputSystem.InputAction>+Enumerator<UnityEngine.InputSystem.InputAction>)+20+v550 @ rax_v27*8]");
				if ((nint)0 != 0)
				{
					ReadOnlyArray<InputAction> actions = ((InputActionMap)(&obj11)).actions;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v935 @ rax_v38 (UnityEngine.InputSystem.Utilities.ReadOnlyArray`1<UnityEngine.InputSystem.InputAction>)+8]");
					object obj12 = -1;
					object obj13 = obj12;
					while (true)
					{
						object obj14 = obj13 - obj15;
						bool flag3 = obj14 == null;
						if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj13) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj15))
						{
							object obj16 = obj13 + 1;
							object obj17 = obj16 - obj15;
							flag3 = obj17 == null;
							obj13 = obj16;
						}
						if (!flag3)
						{
							InputAction current = enumerator3.Current;
							ReadOnlyArray<InputAction>.Enumerator enumerator4 = (ReadOnlyArray<InputAction>.Enumerator)(&enumerator3);
							if (s_invertedBindings != null)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1819C13B0");
								while (enumerator.MoveNext())
								{
									Invert(current, (InputBinding)(&enumerator5), a_invert);
								}
								enumerator = enumerator5;
								continue;
							}
							throw new NullReferenceException();
						}
						break;
					}
					continue;
				}
				throw new NullReferenceException();
			}
			throw new IndexOutOfRangeException();
		}
		throw new NullReferenceException();
	}

	private unsafe void Invert(InputAction a_action, InputBinding a_binding, bool a_invert)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_015c: Expected VT, but got Ref
		//IL_00b1: Expected Obj, but got I
		//IL_00ce: Expected Obj, but got I
		object obj2 = default;
		object obj = (object)(&obj2);
		if (!a_invert)
		{
			_ = a_binding.m_Name;
			_ = a_binding.m_Path;
			_ = a_binding.m_Processors;
			_ = a_binding.m_Action;
			_ = a_binding.m_OverrideProcessors;
			_ = a_binding.m_OverridePath;
			if (a_action == null)
			{
				ArgumentNullException ex = new ArgumentNullException("action");
				throw ex;
			}
			_ = 0;
			_ = 0;
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2 @ rbp_v1-71]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2 @ rbp_v1-61]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2 @ rbp_v1-51]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2 @ rbp_v1-31]");
			string text = (string)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2 @ rbp_v1-41]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2 @ rbp_v1-21]");
			string text2 = (string)0;
		}
		else
		{
			_ = a_binding.m_Name;
			_ = a_binding.m_Path;
			_ = a_binding.m_Processors;
			string text = a_binding.m_OverridePath;
			_ = a_binding.m_Action;
			string text2 = a_binding.m_OverrideProcessors;
		}
		InputBinding bindingOverride = (InputBinding)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 17));
		InputActionRebindingExtensions.ApplyBindingOverride(a_action, bindingOverride);
	}

	private unsafe void GenerateCompositeLookup()
	{
		//IL_0026: Expected Obj, but got I
		//IL_003b: Expected Obj, but got I
		//IL_00b7: Expected Obj, but got Ref
		//IL_00db: Expected Obj, but got I
		//IL_00ed: Expected VT, but got I4
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Expected Obj, but got Unknown
		//IL_018c: Expected Obj, but got Ref
		//IL_01b8: Expected VT, but got I
		//IL_0856: Unknown result type (might be due to invalid IL or missing references)
		//IL_085b: Expected Obj, but got Unknown
		//IL_0872: Invalid comparison between VT and Obj
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Expected VT, but got Unknown
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Expected Obj, but got Unknown
		//IL_0246: Expected Obj, but got Ref
		//IL_0252: Expected Obj, but got VT
		//IL_07e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_07e9: Expected Obj, but got Unknown
		//IL_02aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02af: Expected Obj, but got Unknown
		//IL_02fc: Expected Obj, but got I4
		//IL_0316: Expected Obj, but got I4
		//IL_0636: Expected Obj, but got VT
		//IL_0645: Expected Obj, but got VT
		//IL_071c: Expected VT, but got Ref
		//IL_0337: Expected Obj, but got I4
		//IL_0353: Expected VT, but got Obj
		//IL_04fa: Expected Obj, but got VT
		//IL_0509: Expected Obj, but got VT
		//IL_05d6: Expected VT, but got Ref
		//IL_0385: Expected Obj, but got Ref
		//IL_06a6: Expected Obj, but got VT
		//IL_06b5: Expected Obj, but got VT
		//IL_083c: Expected VT, but got Obj
		//IL_0849: Expected VT, but got I4
		//IL_03b6: Expected Obj, but got I
		//IL_03c6: Expected Obj, but got I
		//IL_056a: Expected Obj, but got VT
		//IL_0579: Expected Obj, but got VT
		//IL_0459: Expected Obj, but got I
		//IL_0424: Expected VT, but got Ref
		//IL_0431: Expected VT, but got Obj
		//IL_043e: Expected VT, but got I4
		//IL_04a3: Expected Obj, but got I
		//IL_04c7: Expected VT, but got Obj
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v71 @ rax_v5+88]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v88 @ rbx_v2+E0]");
		Component component = (Component)0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v210 @ rbx_v3 (UnityEngine.Component)+9E]");
		if ((nint)0 == 0)
		{
			GameObject gameObject = component.gameObject;
			if (gameObject.activeInHierarchy)
			{
				((PlayerInput)component).InitializeActions();
			}
		}
		ReadOnlyArray<InputAction>.Enumerator enumerator = default;
		ReadOnlyArray<InputActionMap> actionMaps = ((InputActionAsset)(&enumerator)).actionMaps;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v433 @ rax_v9 (UnityEngine.InputSystem.Utilities.ReadOnlyArray`1<UnityEngine.InputSystem.InputActionMap>)+8]");
		object obj2 = -1;
		System.Collections.Generic.InsertionBehavior insertionBehavior = System.Collections.Generic.InsertionBehavior.None;
		ReadOnlyArray<InputBinding>.Enumerator enumerator2 = (ReadOnlyArray<InputBinding>.Enumerator)0;
		object obj3 = obj2;
		object obj5 = default;
		List<Guid> list = default;
		object obj8 = default;
		object obj10 = default;
		ReadOnlyArray<InputAction>.Enumerator enumerator3 = default;
		object obj12 = default;
		ReadOnlyArray<InputBinding>.Enumerator enumerator4 = default;
		object obj15 = default;
		InputBinding inputBinding = default;
		object obj20 = default;
		ReadOnlyArray<InputBinding>.Enumerator enumerator6 = default;
		while (true)
		{
			object obj4 = obj3 - obj5;
			bool flag = obj4 == null;
			bool flag2 = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj3) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj5);
			object obj6 = obj3;
			if (!flag2)
			{
				obj6 = obj3 + 1;
				object obj7 = obj6 - obj5;
				flag = obj7 == null;
				obj3 = obj6;
			}
			if (flag)
			{
				return;
			}
			bool flag3 = list == null;
			List<Guid> list2 = list;
			if (flag3)
			{
				break;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v180 @ stack_-1B0_v3 (System.Collections.Generic.List`1<System.Guid>)+20+v397 @ rax_v17*8]");
			bool flag4 = (nint)0 == 0;
			list2 = list;
			if (!flag4)
			{
				ReadOnlyArray<InputAction> actions = ((InputActionMap)(&obj8)).actions;
				enumerator = (ReadOnlyArray<InputAction>.Enumerator)actions;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v729 @ rax_v38 (UnityEngine.InputSystem.Utilities.ReadOnlyArray`1<UnityEngine.InputSystem.InputAction>)+8]");
				Guid guid = (Guid)(-1);
				Guid guid2 = guid;
				while (true)
				{
					object obj9 = guid2 - obj10;
					bool flag5 = obj9 == null;
					if (guid2 < obj10)
					{
						Guid guid3 = (Guid)(guid2 + 1);
						object obj11 = guid3 - obj10;
						flag5 = obj11 == null;
						guid2 = guid3;
					}
					if (flag5)
					{
						break;
					}
					InputAction current = enumerator3.Current;
					List<Guid> list3 = new List<Guid>();
					bool flag6 = current == null;
					list2 = list3;
					if (!flag6)
					{
						ReadOnlyArray<InputBinding> bindings = ((InputAction)(&obj12)).bindings;
						object obj13 = bindings;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1303 @ rax_v51 (UnityEngine.InputSystem.Utilities.ReadOnlyArray`1<UnityEngine.InputSystem.InputBinding>)+8]");
						System.Collections.Generic.InsertionBehavior insertionBehavior2 = (System.Collections.Generic.InsertionBehavior)(-1);
						insertionBehavior = insertionBehavior2;
						enumerator = (ReadOnlyArray<InputAction>.Enumerator)enumerator4;
						ReadOnlyArray<InputAction>.Enumerator enumerator5 = (ReadOnlyArray<InputAction>.Enumerator)Guid.Empty;
						List<Guid> list4 = list3;
						while (true)
						{
							object obj14 = insertionBehavior - obj15;
							bool flag7 = obj14 == null;
							if ((int)insertionBehavior < (nint)obj15)
							{
								System.Collections.Generic.InsertionBehavior insertionBehavior3 = insertionBehavior + 1;
								object obj16 = insertionBehavior3 - obj15;
								flag7 = obj16 == null;
								insertionBehavior = insertionBehavior3;
							}
							if (flag7)
							{
								break;
							}
							InputBinding current2 = enumerator2.Current;
							string action = current2.m_Action;
							object obj17 = current2.m_Flags & InputBinding.Flags.Composite;
							bool flag8 = obj17 == null;
							object obj18 = !flag8;
							if (obj18 == null)
							{
								object obj19 = current2.m_Flags & InputBinding.Flags.PartOfComposite;
								bool flag9 = obj19 == null;
								inputBinding = (InputBinding)current2.m_Name;
								if (flag9)
								{
									continue;
								}
								Guid id = inputBinding.id;
								bool flag10 = list4 == null;
								list2 = (List<Guid>)(&obj20);
								if (!flag10)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1347 @ rbx_v19 (System.Collections.Generic.List`1<System.Guid>)+1C]");
									_ = (nint)0 + (nint)1;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1347 @ rbx_v19 (System.Collections.Generic.List`1<System.Guid>)+10]");
									object obj21 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1347 @ rbx_v19 (System.Collections.Generic.List`1<System.Guid>)+18]");
									list2 = (List<Guid>)0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1347 @ rbx_v19 (System.Collections.Generic.List`1<System.Guid>)+10]");
									if ((nint)0 != 0)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1347 @ rbx_v19 (System.Collections.Generic.List`1<System.Guid>)+18]");
										nint num = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v833 @ rdx_v34+18]");
										if (num >= 0)
										{
											list4.AddWithResize((Guid)(&enumerator6));
											inputBinding = (InputBinding)current2.m_Name;
											enumerator = (ReadOnlyArray<InputAction>.Enumerator)id._a;
											continue;
										}
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1347 @ rbx_v19 (System.Collections.Generic.List`1<System.Guid>)+18]");
										object obj22 = (nint)0 + (nint)1;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1347 @ rbx_v19 (System.Collections.Generic.List`1<System.Guid>)+18]");
										nint num2 = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v833 @ rdx_v34+18]");
										if (num2 < 0)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1347 @ rbx_v19 (System.Collections.Generic.List`1<System.Guid>)+18]");
											object obj23 = (nint)0 + (nint)2;
											object obj24 = obj23 + obj23;
											_ = id._a;
											inputBinding = (InputBinding)current2.m_Name;
											continue;
										}
										throw new IndexOutOfRangeException();
									}
									throw new NullReferenceException();
								}
								throw new NullReferenceException();
							}
							if (enumerator5 == (ReadOnlyArray<InputAction>.Enumerator)Guid.Empty)
							{
								object obj25 = enumerator5 >> 32;
								object obj26 = Guid.Empty >> 32;
								if (obj25 == obj26)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
									Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm1,8\"");
									if (enumerator5 == (ReadOnlyArray<InputAction>.Enumerator)Guid.Empty)
									{
										object obj27 = enumerator5 >> 32;
										object obj28 = Guid.Empty >> 32;
										if (obj27 == obj28)
										{
											goto IL_0822;
										}
									}
								}
							}
							bool flag11 = m_compositeBindingLookup == null;
							list2 = (List<Guid>)(object)m_compositeBindingLookup;
							if (!flag11)
							{
								bool flag12 = ((Dictionary<Guid, object>)(object)m_compositeBindingLookup).TryInsert((Guid)(&enumerator), (object)list4, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
								List<Guid> list5 = new List<Guid>();
								insertionBehavior2 = System.Collections.Generic.InsertionBehavior.ThrowOnExisting;
								enumerator = enumerator5;
								list4 = list5;
								goto IL_0822;
							}
							throw new NullReferenceException();
							IL_0822:
							Guid id2 = inputBinding.id;
							inputBinding = (InputBinding)current2.m_Name;
							enumerator5 = (ReadOnlyArray<InputAction>.Enumerator)id2._a;
						}
						if (enumerator5 == (ReadOnlyArray<InputAction>.Enumerator)Guid.Empty)
						{
							object obj29 = enumerator5 >> 32;
							object obj30 = Guid.Empty >> 32;
							if (obj29 == obj30)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
								Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm1,8\"");
								if (enumerator5 == (ReadOnlyArray<InputAction>.Enumerator)Guid.Empty)
								{
									object obj31 = enumerator5 >> 32;
									object obj32 = Guid.Empty >> 32;
									bool flag13 = obj31 == obj32;
									enumerator2 = enumerator4;
									if (flag13)
									{
										continue;
									}
								}
							}
						}
						bool flag14 = m_compositeBindingLookup == null;
						list2 = (List<Guid>)(object)m_compositeBindingLookup;
						if (!flag14)
						{
							bool flag15 = ((Dictionary<Guid, object>)(object)m_compositeBindingLookup).TryInsert((Guid)(&enumerator), (object)list4, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
							enumerator2 = enumerator4;
							insertionBehavior2 = System.Collections.Generic.InsertionBehavior.ThrowOnExisting;
							continue;
						}
						throw new NullReferenceException();
					}
					throw new NullReferenceException();
				}
				continue;
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	public unsafe bool TryGetCompositeGuid(Guid a_bindingGUID, out Guid a_guid)
	{
		Dictionary<Guid, List<Guid>>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			InputManager inputManager = null;
			InputManager inputManager2 = null;
			throw new NullReferenceException();
		}
		ref Guid reference = ref *(Guid*)null;
		return false;
	}

	public unsafe string GetCompositeForBinding(Guid a_guid, out Guid a_compositeGUID)
	{
		//IL_0420: Expected VT, but got Ref
		//IL_03cf: Expected Obj, but got I
		//IL_03df: Expected Obj, but got I
		//IL_001a: Expected Obj, but got I
		//IL_004f: Expected Obj, but got I
		//IL_0141: Expected Obj, but got I
		//IL_00ad: Expected Obj, but got I
		//IL_00d0: Expected Obj, but got I
		//IL_0160: Expected Obj, but got I
		//IL_0183: Expected Obj, but got I
		//IL_01a3: Expected Obj, but got Ref
		//IL_01ac: Expected Obj, but got I4
		//IL_0115: Expected Obj, but got I
		//IL_0239: Expected Obj, but got I4
		//IL_024b: Invalid comparison between I4 and VT
		//IL_027d: Expected Obj, but got VT
		//IL_02da: Invalid comparison between I4 and VT
		//IL_02f8: Expected Obj, but got VT
		//IL_0319: Expected Obj, but got VT
		ref Guid reference = ref *(Guid*)null;
		int a = a_guid._a;
		int num = default;
		if (!TryGetCompositeGuid((Guid)(&num), out a_compositeGUID))
		{
			goto IL_03bf;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		object obj = default;
		object obj3;
		InputBinding inputBinding = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v152 @ rax_v9+88]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v152 @ rax_v9+88]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v294 @ rbx_v8+E0]");
				Component component = (Component)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v294 @ rbx_v8+E0]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v369 @ rbx_v9 (UnityEngine.Component)+9E]");
					InputManager inputManager;
					if ((nint)0 == 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v294 @ rbx_v8+E0]");
						GameObject gameObject = ((Component)0).gameObject;
						bool flag = (object)gameObject == null;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v294 @ rbx_v8+E0]");
						inputManager = (InputManager)0;
						if (flag)
						{
							goto IL_03ec;
						}
						if (gameObject.activeInHierarchy)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v294 @ rbx_v8+E0]");
							((PlayerInput)0).InitializeActions();
						}
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v369 @ rbx_v9 (UnityEngine.Component)+28]");
					bool flag2 = (nint)0 == 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v369 @ rbx_v9 (UnityEngine.Component)+28]");
					inputManager = (InputManager)0;
					if (!flag2)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v369 @ rbx_v9 (UnityEngine.Component)+28]");
						IEnumerable<InputBinding> bindings = ((InputActionAsset)0).bindings;
						bool flag3 = bindings == null;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v369 @ rbx_v9 (UnityEngine.Component)+28]");
						inputManager = (InputManager)0;
						if (!flag3)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
							object obj4 = default;
							obj3 = (object)(&obj4);
							object obj5 = 0;
							inputManager = null;
							object obj6 = default;
							while (true)
							{
								if (obj4 != null)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
									if (obj6 == null)
									{
										break;
									}
									bool flag4 = obj4 == null;
									inputManager = null;
									if (!flag4)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180037520");
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v550 @ rax_v24+40]");
										a = 0;
										Guid id = inputBinding.id;
										inputManager = (InputManager)id._a;
										bool flag5 = (object)id._a != (object)a_compositeGUID;
										obj5 = obj4;
										if (flag5)
										{
											continue;
										}
										inputManager = (InputManager)(a_compositeGUID >> 32);
										int num2 = id._a >> 32;
										bool flag6 = num2 != (nint)this;
										obj5 = obj4;
										if (flag6)
										{
											continue;
										}
										Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm3,8\"");
										Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm2,8\"");
										bool flag7 = (object)id._a != (object)a_compositeGUID;
										obj5 = obj4;
										inputManager = (InputManager)a_compositeGUID;
										if (flag7)
										{
											continue;
										}
										inputManager = (InputManager)(a_compositeGUID >> 32);
										int num3 = id._a >> 32;
										bool flag8 = num3 != (nint)this;
										obj5 = obj4;
										if (flag8)
										{
											continue;
										}
										goto IL_0350;
									}
									throw new NullReferenceException();
								}
								throw new NullReferenceException();
							}
							if (obj3 != null)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
							}
							goto IL_03bf;
						}
					}
				}
			}
		}
		goto IL_03ec;
		IL_03ec:
		throw new NullReferenceException();
		IL_0499:
		string result;
		return result;
		IL_03bf:
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25100]");
		object obj7 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v143 @ rax_v5+B8]");
		object obj8 = 0;
		result = (string)obj8;
		goto IL_0499;
		IL_0350:
		result = inputBinding.GetNameOfComposite();
		if (obj3 != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
		}
		goto IL_0499;
	}

	public unsafe Guid GetCompositeChildGuid(Guid a_guid, int a_index)
	{
		//IL_0014: Expected VT, but got Ref
		//IL_0048: Expected Obj, but got I
		//IL_016b: Expected VT, but got Obj
		//IL_01ae: Expected I4, but got VT
		//IL_01a9: Expected native int or pointer, but got VT
		//IL_0092: Expected Obj, but got I
		//IL_00f2: Expected Obj, but got I
		//IL_012c: Expected Obj, but got I4
		//IL_0149: Expected VT, but got I
		Dictionary<Guid, object> compositeBindingLookup = (Dictionary<Guid, object>)(object)m_compositeBindingLookup;
		object obj = default;
		int num = ((Dictionary<Guid, object>)(object)m_compositeBindingLookup).FindEntry((Guid)(&obj));
		Guid guid;
		if (num >= 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rsi_v2 (System.Collections.Generic.Dictionary`2<System.Guid, System.Object>)+18]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ rcx_v11+18]");
			if ((nint)num >= (nint)0)
			{
				goto IL_015d;
			}
			int num2 = num << 5;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v247 @ rax_v15 (System.Int32)+38+v78 @ rcx_v11]");
			object obj3 = 0;
			if (a_index >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ rcx_v13+18]");
				if ((nint)a_index <= (nint)0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ rcx_v13+18]");
					if ((nint)a_index < (nint)0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ rcx_v13+10]");
						object obj4 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ rdx_v8+18]");
						if ((nint)a_index < (nint)0)
						{
							object obj5 = a_index + 2;
							object obj6 = obj5 + obj5;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ rdx_v8+v217 @ rax_v18*8]");
							guid = (Guid)0;
							goto IL_01a1;
						}
					}
					else
					{
						System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
					}
					goto IL_015d;
				}
			}
		}
		guid = Guid.Empty;
		goto IL_01a1;
		IL_015d:
		IndexOutOfRangeException ex = new IndexOutOfRangeException();
		return (Guid)ex;
		IL_01a1:
		Guid guid2 = default;
		((Guid*)(nint)guid2)->_a = (int)guid;
		return guid2;
	}

	public unsafe static void Hold(InputAction.CallbackContext a_context, ref bool a_value)
	{
		//IL_0035: Expected Obj, but got I4
		//IL_0052: Expected Obj, but got I
		//IL_009b: Expected Obj, but got I4
		//IL_00b8: Expected Obj, but got I
		if (a_context.m_State == null)
		{
			return;
		}
		object obj = a_context.m_ActionIndex * 68;
		UnityEngine.InputSystem.InputActionState state = a_context.m_State;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v15 @ rax_v3 (UnityEngine.InputSystem.InputActionState)+60]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ r9_v2+v16 @ r8_v2]");
		if ((nint)0 == 2)
		{
			ref bool reference = ref *(bool*)1;
		}
		if (a_context.m_State != null)
		{
			object obj3 = a_context.m_ActionIndex * 68;
			UnityEngine.InputSystem.InputActionState state2 = a_context.m_State;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ rax_v5 (UnityEngine.InputSystem.InputActionState)+60]");
			object obj4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v31 @ rdx_v2+v29 @ rcx_v2]");
			if ((nint)0 == 4)
			{
				ref bool reference = ref *(bool*)null;
			}
		}
	}

	public unsafe static void ClearBindingOverrides(InputAction a_action, InputControlList<InputControl> a_controls)
	{
		//IL_0167: Expected Ref, but got VT
		//IL_0173: Expected Obj, but got Ref
		//IL_00bf: Expected Obj, but got I4
		//IL_0214: Expected I, but got Obj
		//IL_006c: Expected Obj, but got I
		//IL_0075: Expected Obj, but got I4
		//IL_00e3: Expected I, but got Obj
		//IL_010b: Expected Obj, but got I
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Expected Obj, but got Unknown
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Expected Obj, but got Unknown
		IEnumerator<InputControl> enumerator = ((InputControlList<InputControl>*)a_controls)->GetEnumerator();
		object obj2 = default;
		object obj = (object)(&obj2);
		object obj3 = default;
		object obj13 = default;
		InputControl control = default;
		while (obj2 != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			object obj5;
			object obj12;
			if (obj3 != null)
			{
				object obj4 = obj2;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v59 @ r10_v2+12E]");
				if ((nint)0 >= (nint)0)
				{
					goto IL_00ac;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v59 @ r10_v2+B0]");
				obj5 = 0;
				object obj6 = 0;
				while (true)
				{
					object obj7 = obj6 + obj6;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v268 @ r8_v5+v209 @ rcx_v16*8]");
					if (0 == (nint)typeof(IEnumerator<InputControl>))
					{
						break;
					}
					obj6++;
					object obj8 = obj6;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v59 @ r10_v2+12E]");
					if ((nint)obj8 < 0)
					{
						continue;
					}
					goto IL_00ac;
				}
				object obj9 = obj6 + obj6;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v268 @ r8_v5+8+v263 @ rcx_v18*8]");
				object obj10 = (nint)0 << 4;
				object obj11 = obj10 + 312;
				obj12 = obj11 + obj4;
				goto IL_01dc;
			}
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			}
			return;
			IL_00ac:
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B7C00");
			obj5 = 0;
			obj12 = obj13;
			goto IL_01dc;
			IL_01dc:
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v269 @ rdx_v8] (should have been resolved before IL gen)");
			int bindingIndexForControl = InputActionRebindingExtensions.GetBindingIndexForControl(a_action, control);
			bool flag = bindingIndexForControl == -1;
			nint num = (nint)typeof(IEnumerator<InputControl>);
			if (!flag)
			{
				InputActionRebindingExtensions.ApplyBindingOverride(a_action, bindingIndexForControl, "");
				num = unchecked((nint)null);
			}
		}
		throw new NullReferenceException();
	}

	public unsafe static void ClearBindingOverrides(InputAction a_action, InputControlList<InputControl> a_controls, ref Dictionary<string, int> a_clearedBinds)
	{
		//IL_0018: Expected Ref, but got VT
		//IL_0029: Expected Obj, but got Ref
		//IL_006d: Expected VT, but got I4
		//IL_010e: Expected Obj, but got I4
		//IL_02b3: Expected I, but got Obj
		//IL_00bb: Expected Obj, but got I
		//IL_00c4: Expected Obj, but got I4
		//IL_01a9: Expected Obj, but got I
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Expected Obj, but got Unknown
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Expected Obj, but got Unknown
		//IL_0181: Expected I, but got Obj
		a_clearedBinds.Clear();
		IEnumerator<InputControl> enumerator = ((InputControlList<InputControl>*)a_controls)->GetEnumerator();
		object obj2 = default;
		object obj = (object)(&obj2);
		object obj3 = default;
		object obj13 = default;
		InputControl inputControl = default;
		while (true)
		{
			object obj5;
			object obj12;
			if (obj2 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
				if (obj3 != null)
				{
					bool flag = obj2 == null;
					InputControlList<InputControl> inputControlList = (InputControlList<InputControl>)0;
					if (!flag)
					{
						object obj4 = obj2;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v198 @ r10_v5+12E]");
						if ((nint)0 >= (nint)0)
						{
							goto IL_00fb;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v198 @ r10_v5+B0]");
						obj5 = 0;
						object obj6 = 0;
						while (true)
						{
							object obj7 = obj6 + obj6;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v402 @ r8_v8+v340 @ rcx_v22*8]");
							if (0 == (nint)typeof(IEnumerator<InputControl>))
							{
								break;
							}
							obj6++;
							object obj8 = obj6;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v198 @ r10_v5+12E]");
							if ((nint)obj8 < 0)
							{
								continue;
							}
							goto IL_00fb;
						}
						object obj9 = obj6 + obj6;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v402 @ r8_v8+8+v397 @ rcx_v24*8]");
						object obj10 = (nint)0 << 4;
						object obj11 = obj10 + 312;
						obj12 = obj11 + obj4;
						goto IL_027b;
					}
					throw new NullReferenceException();
				}
				if (obj != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
				}
				return;
			}
			throw new NullReferenceException();
			IL_00fb:
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B7C00");
			obj5 = 0;
			obj12 = obj13;
			goto IL_027b;
			IL_027b:
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v403 @ rdx_v11] (should have been resolved before IL gen)");
			int bindingIndexForControl = InputActionRebindingExtensions.GetBindingIndexForControl(a_action, inputControl);
			bool flag2 = bindingIndexForControl == -1;
			nint num = (nint)typeof(IEnumerator<InputControl>);
			if (!flag2)
			{
				if (inputControl == null)
				{
					break;
				}
				string path = inputControl.path;
				bool flag3 = ((Dictionary<object, int>)(object)a_clearedBinds).TryInsert((object)path, bindingIndexForControl, System.Collections.Generic.InsertionBehavior.None);
				InputActionRebindingExtensions.ApplyBindingOverride(a_action, bindingIndexForControl, "");
				num = unchecked((nint)null);
			}
		}
		throw new NullReferenceException();
	}

	public unsafe static void RemoveBindingOverride(InputAction a_action, InputControlList<InputControl> a_controls, Dictionary<string, int> a_clearedBinds)
	{
		//IL_02e3: Expected Ref, but got VT
		//IL_02ef: Expected Obj, but got Ref
		//IL_033c: Invalid comparison between VT and I4
		//IL_0035: Invalid comparison between VT and I4
		//IL_0044: Expected VT, but got I4
		//IL_005a: Expected Obj, but got VT
		//IL_00e5: Expected Obj, but got I4
		//IL_0092: Expected Obj, but got I
		//IL_009b: Expected Obj, but got I4
		//IL_0116: Expected VT, but got Obj
		//IL_01c5: Expected Obj, but got I
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Expected Obj, but got Unknown
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Expected Obj, but got Unknown
		//IL_0152: Expected I, but got Obj
		//IL_015a: Expected VT, but got Obj
		//IL_0178: Expected VT, but got I
		//IL_01f3: Expected Obj, but got I4
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Expected Obj, but got Unknown
		//IL_0244: Expected VT, but got Ref
		//IL_0249: Expected I, but got Obj
		IEnumerator<InputControl> enumerator = ((InputControlList<InputControl>*)a_controls)->GetEnumerator();
		InputControlList<InputControl> inputControlList = default;
		object obj = (object)(&inputControlList);
		InputControlList<InputControl> inputControlList2 = a_controls;
		object obj2 = default;
		object obj12 = default;
		InputControl inputControl = default;
		object obj16 = default;
		while (true)
		{
			object obj4;
			object obj11;
			if (inputControlList != (InputControlList<InputControl>)(object)0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
				if (obj2 != null)
				{
					bool flag = inputControlList == (InputControlList<InputControl>)(object)0;
					inputControlList2 = (InputControlList<InputControl>)0;
					if (!flag)
					{
						object obj3 = inputControlList;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v85 @ r10_v4+12E]");
						if ((nint)0 >= (nint)0)
						{
							goto IL_00d2;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v85 @ r10_v4+B0]");
						obj4 = 0;
						object obj5 = 0;
						while (true)
						{
							object obj6 = obj5 + obj5;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v355 @ r8_v7+v296 @ rcx_v29*8]");
							if (0 == (nint)typeof(IEnumerator<InputControl>))
							{
								break;
							}
							obj5++;
							object obj7 = obj5;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v85 @ r10_v4+12E]");
							if ((nint)obj7 < 0)
							{
								continue;
							}
							goto IL_00d2;
						}
						object obj8 = obj5 + obj5;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v355 @ r8_v7+8+v350 @ rcx_v31*8]");
						object obj9 = (nint)0 << 4;
						object obj10 = obj9 + 312;
						obj11 = obj10 + obj3;
						goto IL_0350;
					}
					throw new NullReferenceException();
				}
				if (obj != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
				}
				return;
			}
			throw new NullReferenceException();
			IL_00d2:
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B7C00");
			obj4 = 0;
			obj11 = obj12;
			goto IL_0350;
			IL_0350:
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v356 @ rdx_v9] (should have been resolved before IL gen)");
			bool flag2 = inputControl == null;
			inputControlList2 = inputControlList;
			if (!flag2)
			{
				string path = inputControl.path;
				bool flag3 = a_clearedBinds == null;
				inputControlList2 = (InputControlList<InputControl>)inputControl;
				if (!flag3)
				{
					int num = a_clearedBinds.FindEntry(path);
					bool flag4 = num < 0;
					nint num2 = (nint)typeof(IEnumerator<InputControl>);
					inputControlList2 = (InputControlList<InputControl>)a_clearedBinds;
					if (!flag4)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_clearedBinds @ r8 (System.Collections.Generic.Dictionary`2<System.String, System.Int32>)+18]");
						inputControlList2 = (InputControlList<InputControl>)0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_clearedBinds @ r8 (System.Collections.Generic.Dictionary`2<System.String, System.Int32>)+18]");
						if ((nint)0 == 0)
						{
							throw new NullReferenceException();
						}
						object obj13 = num + 2;
						object obj14 = obj13 * 2;
						object obj15 = obj13 + obj14;
						if (a_action == null)
						{
							break;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v161 @ rcx_v4 (UnityEngine.InputSystem.InputControlList`1<UnityEngine.InputSystem.InputControl>)+v475 @ rax_v34*8]");
						InputActionRebindingExtensions.ApplyBindingOverride(a_action, 0, (InputBinding)(&obj16));
						num2 = unchecked((nint)null);
					}
					continue;
				}
				throw new NullReferenceException();
			}
			throw new NullReferenceException();
		}
		ArgumentNullException ex = new ArgumentNullException("action");
		ex..ctor("action");
		throw ex;
	}

	private void HandleOnLocalPlayerLeft(PlayerInput a_obj)
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		PlayerManager playerManager = default;
		if (playerManager.TryGetWrapper(a_obj, out PlayerWrapperBase a_wrapper))
		{
			playerManager.DoRemovePlayer(a_wrapper, false);
		}
	}

	private void HandleOnPlayerJoined(PlayerInput a_obj)
	{
		PlayerWrapper_Local component = a_obj.GetComponent<PlayerWrapper_Local>();
		component.<PlayerInput>k__BackingField = a_obj;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		PlayerManager playerManager = default;
		playerManager.LocalPlayerCreated(component);
	}

	public unsafe ReadOnlyArray<InputDevice> GetActiveDevices(ELocalPlayerId a_localId)
	{
		//IL_0023: Expected Obj, but got I
		//IL_00a6: Expected Obj, but got Ref
		//IL_00b2: Expected Obj, but got VT
		//IL_00b4: Expected VT, but got Obj
		nint num = default;
		if (((Dictionary<ELocalPlayerId, PlayerWrapper_Local>)(object)this).TryGetValue(a_localId, out *(PlayerWrapper_Local*)num))
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v36 @ rax_v2 (System.Boolean)+A8]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v36 @ rax_v2 (System.Boolean)+A8]");
				bool flag = ((Dictionary<System.Int32Enum, object>)0).TryGetValue((System.Int32Enum)num, out var value);
				bool flag2 = !flag;
				num = (nint)(&value);
				if (flag2)
				{
					IntPtr intPtr = default;
					object arg = (ELocalPlayerId)(nint)intPtr;
					string message = $"Don't call GetActiveDevices on a non-local player: {arg}";
					Exception ex = new Exception(message);
					throw ex;
				}
				bool flag3 = value == null;
				num = (nint)(&value);
				if (!flag3)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v63 @ stack_8_v4 (System.Object)+E0]");
					bool flag4 = (nint)0 == 0;
					num = (nint)(&value);
					if (!flag4)
					{
						object obj = default;
						ReadOnlyArray<InputDevice> devices = ((PlayerInput)(&obj)).devices;
						InputManager inputManager = (InputManager)devices;
						return (ReadOnlyArray<InputDevice>)this;
					}
				}
			}
		}
		throw new NullReferenceException();
	}

	public unsafe static bool IsDeviceUsableWithPlayerActions(InputDevice device)
	{
		//IL_0029: Expected Obj, but got I
		//IL_005e: Expected Obj, but got I
		//IL_00af: Expected Obj, but got I
		//IL_017f: Expected Obj, but got I
		//IL_01c1: Expected Obj, but got Ref
		//IL_01db: Expected Obj, but got I
		//IL_033e: Expected Obj, but got Ref
		//IL_0201: Expected Obj, but got Ref
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Expected Obj, but got Unknown
		//IL_023d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0242: Expected Obj, but got Unknown
		//IL_02e9: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011610");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ rax_v3+60]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ rax_v3+60]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ rdi_v5+58]");
				GameObject gameObject = (GameObject)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ rdi_v5+58]");
				if ((nint)0 != 0 && ((UnityEngine.Object)gameObject).m_CachedPtr != (IntPtr)0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ rdi_v5+58]");
					PlayerInput componentInChildren = ((GameObject)0).GetComponentInChildren<PlayerInput>(includeInactive: false);
					if ((object)componentInChildren != null && ((UnityEngine.Object)componentInChildren).m_CachedPtr != (IntPtr)0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v637 @ rax_v23 (UnityEngine.InputSystem.PlayerInput)+9E]");
						if ((nint)0 == 0)
						{
							GameObject gameObject2 = componentInChildren.gameObject;
							if ((object)gameObject2 == null)
							{
								goto IL_03b0;
							}
							if (gameObject2.activeInHierarchy)
							{
								componentInChildren.InitializeActions();
							}
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v637 @ rax_v23 (UnityEngine.InputSystem.PlayerInput)+28]");
						object obj3 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v637 @ rax_v23 (UnityEngine.InputSystem.PlayerInput)+28]");
						if ((nint)0 != 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v391 @ rbx_v10+10]");
							if ((nint)0 != 0)
							{
								object obj4 = default;
								ReadOnlyArray<InputControlScheme> controlSchemes = ((InputActionAsset)(&obj4)).controlSchemes;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v817 @ rax_v35 (UnityEngine.InputSystem.Utilities.ReadOnlyArray`1<UnityEngine.InputSystem.InputControlScheme>)+8]");
								object obj5 = (nint)0 >> 32;
								bool result;
								if ((nint)obj5 <= 0)
								{
									ReadOnlyArray<InputActionMap> actionMaps = ((InputActionAsset)(&obj4)).actionMaps;
									Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
									object obj6 = actionMaps - 1;
									object obj7 = obj6;
									object obj9 = default;
									InputDevice inputDevice = default;
									InputDevice device2 = default;
									do
									{
										object obj8 = obj7 - obj9;
										bool flag = obj8 == null;
										bool flag2 = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj7) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj9);
										object obj10 = obj7;
										if (!flag2)
										{
											obj10 = obj7 + 1;
											object obj11 = obj10 - obj9;
											flag = obj11 == null;
											obj7 = obj10;
										}
										if (!flag)
										{
											if (inputDevice != null)
											{
												object obj12 = obj10;
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v132 @ stack_-98_v7 (UnityEngine.InputSystem.InputDevice)+18]");
												if ((nint)obj12 < 0)
												{
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v132 @ stack_-98_v7 (UnityEngine.InputSystem.InputDevice)+20+v185 @ rax_v57*8]");
													if ((nint)0 != 0)
													{
														Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v132 @ stack_-98_v7 (UnityEngine.InputSystem.InputDevice)+20+v185 @ rax_v57*8]");
														continue;
													}
													throw new NullReferenceException();
												}
												throw new IndexOutOfRangeException();
											}
											throw new NullReferenceException();
										}
										return false;
									}
									while (!((InputActionMap)0).IsUsableWithDevice(device2));
									result = true;
								}
								else
								{
									InputControlList<InputDevice> unpairedInputDevices = InputUser.GetUnpairedInputDevices();
									ReadOnlyArray<InputControlScheme> controlSchemes2 = ((InputActionAsset)(&obj4)).controlSchemes;
									Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180036770");
									object obj13 = default;
									if (obj13 != null)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011E10");
										goto IL_03a2;
									}
									Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011E10");
									result = false;
								}
								return result;
							}
						}
					}
				}
				goto IL_03a2;
			}
		}
		goto IL_03b0;
		IL_03a2:
		return true;
		IL_03b0:
		throw new NullReferenceException();
	}

	public string GetGlyphForText(string a_key, ELocalPlayerId a_playerId)
	{
		//IL_0023: Expected Obj, but got I
		//IL_0097: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v36 @ rax_v2+A8]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v36 @ rax_v2+A8]");
				if (!((Dictionary<System.Int32Enum, object>)0).TryGetValue((System.Int32Enum)a_playerId, out var value))
				{
					return a_key;
				}
				if (value != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v62 @ stack_-18_v3 (System.Object)+60]");
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v62 @ stack_-18_v3 (System.Object)+60]");
						return ((PlayerWrapperGlyphModule)0).GetGlyphForText(a_key);
					}
				}
			}
		}
		return (string)(object)new NullReferenceException();
	}

	public InputManager()
	{
		Dictionary<Guid, List<Guid>> compositeBindingLookup = (Dictionary<Guid, List<Guid>>)(object)new Dictionary<Guid, object>();
		m_compositeBindingLookup = compositeBindingLookup;
		OnControllerChange = null;
		OnGlyphChange = null;
		base..ctor();
	}

	unsafe static InputManager()
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_001b: Expected VT, but got Ref
		//IL_00b3: Expected VT, but got Ref
		//IL_014b: Expected VT, but got Ref
		//IL_01e3: Expected VT, but got Ref
		object obj2 = default;
		object obj = (object)(&obj2);
		List<InputBinding> list = new List<InputBinding>();
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		InputBinding item = (InputBinding)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 9));
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-69]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-59]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-49]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-39]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-29]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-19]");
		_ = 0;
		list.Add(item);
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		InputBinding item2 = (InputBinding)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 9));
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-69]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-59]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-49]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-39]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-29]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-19]");
		_ = 0;
		list.Add(item2);
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		InputBinding item3 = (InputBinding)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 9));
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-69]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-59]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-49]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-39]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-29]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-19]");
		_ = 0;
		list.Add(item3);
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		InputBinding item4 = (InputBinding)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 9));
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-69]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-59]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-49]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-39]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-29]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-19]");
		_ = 0;
		list.Add(item4);
		s_invertedBindings = list;
	}
}
