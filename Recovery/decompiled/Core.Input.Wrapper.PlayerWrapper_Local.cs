using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Cameras;
using Core.Input.Modules;
using Core.Managers;
using Core.Networking;
using Core.Platform;
using Core.Rumble;
using Core.States;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Menus.Pause;
using Core.UI.PlayerModules;
using Core.UISelection;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.Users;
using UnityEngine.InputSystem.Utilities;

namespace Core.Input.Wrapper;

public class PlayerWrapper_Local : PlayerWrapperBase
{
	private InputSystemUIInputModule m_UIInputModule;

	private MPEventSystem m_eventSystem;

	private PlayerInputActions m_actions;

	private PlayerWrapperGlyphModule m_glyphModule;

	private PlayerWrapperInputModule m_inputModule;

	private PlayerCamera m_cameraModule;

	private PlayerEnviro m_enviroModule;

	private UIStackPlayerModule_Local m_uiStack;

	private PlayerChatModule m_chatModule;

	private RumbleController m_rumble;

	private string m_currentControlScheme;

	public PositionModule.Component.LevelPosition ActorVisibilityCheckPosCache;

	public bool ActorVisibilityCheckNeedsImmediateLoad;

	private ELocalPlayerId <LocalId>k__BackingField;

	private PlayerInput <PlayerInput>k__BackingField;

	private InputManager.EControlType <ActiveControllerType>k__BackingField;

	private InputDevice <LastDevice>k__BackingField;

	public ELocalPlayerId LocalId
	{
		get
		{
			return <LocalId>k__BackingField;
		}
		private set
		{
			<LocalId>k__BackingField = value;
		}
	}

	public PlayerInput PlayerInput
	{
		get
		{
			return <PlayerInput>k__BackingField;
		}
		private set
		{
			<PlayerInput>k__BackingField = value;
		}
	}

	public InputManager.EControlType ActiveControllerType
	{
		get
		{
			return <ActiveControllerType>k__BackingField;
		}
		private set
		{
			<ActiveControllerType>k__BackingField = value;
		}
	}

	public InputDevice LastDevice
	{
		get
		{
			return <LastDevice>k__BackingField;
		}
		private set
		{
			<LastDevice>k__BackingField = value;
		}
	}

	public MultiplayerEventSystem EventSystem => m_eventSystem;

	public PlayerInputActions Actions => m_actions;

	public PlayerWrapperGlyphModule GlyphModule => m_glyphModule;

	public PlayerWrapperInputModule InputModule => m_inputModule;

	public PlayerCamera CameraModule => m_cameraModule;

	public PlayerEnviro EnviroModule => m_enviroModule;

	public RumbleController Rumble => m_rumble;

	public PlayerChatModule ChatModule => m_chatModule;

	public override IUIStack UIStack => m_uiStack;

	public UIStackPlayerModule_Local LocalStack => m_uiStack;

	public void SetLocalId(ELocalPlayerId a_identifier)
	{
		<LocalId>k__BackingField = a_identifier;
	}

	public void SetInput(PlayerInput a_playerInput)
	{
		<PlayerInput>k__BackingField = a_playerInput;
	}

	protected override void CheckInit()
	{
		PlayerInput playerInput = <PlayerInput>k__BackingField;
		if ((object)<PlayerInput>k__BackingField != null && ((UnityEngine.Object)playerInput).m_CachedPtr != (IntPtr)0)
		{
			return;
		}
		Exception ex = new Exception("PlayerInput must be set before calling Init");
		throw ex;
	}

	protected unsafe override void OnInitInternal()
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Expected VT, but got Unknown
		//IL_0027: Expected Ref, but got VT
		//IL_003b: Expected VT, but got Obj
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Expected VT, but got Unknown
		//IL_0062: Expected Ref, but got VT
		Action<PlayerInput> action = HandleOnControlsChange;
		if (action != null)
		{
			UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>> callbackArray = (UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>>)(<PlayerInput>k__BackingField + 344);
			((UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>>*)callbackArray)->AddCallback(action);
			Action<InputAction.CallbackContext> action2 = null;
			((PlayerWrapper_Local)(object)action2).HandleOnActionTriggered((InputAction.CallbackContext)this);
			if (action2 != null)
			{
				UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>> callbackArray2 = (UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>>)(<PlayerInput>k__BackingField + 424);
				((UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>>*)callbackArray2)->AddCallback(action2);
				HandleOnControlsChange(<PlayerInput>k__BackingField);
				RumbleController rumbleController = null;
				List<RumbleController.RumbleOperation> rumbleOps = new List<RumbleController.RumbleOperation>();
				rumbleController.m_rumbleOps = rumbleOps;
				Stopwatch stopwatch = new Stopwatch();
				rumbleController.m_stopwatch = stopwatch;
				rumbleController.m_playerId = <LocalId>k__BackingField;
				rumbleController.SwitchRumble_FreqMod = 10;
				rumbleController.SwitchRumble_AmpMod = 5;
				rumbleController.Switch_LowFreqMultiplier = 200;
				rumbleController.Switch_HighFreqMultiplier = 400;
				m_rumble = rumbleController;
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

	protected unsafe override void PostInitInternal()
	{
		//IL_008a: Expected Obj, but got I
		//IL_01a2: Expected I, but got Obj
		//IL_01cb: Expected Obj, but got I4
		//IL_01de: Expected Obj, but got I4
		//IL_01e6: Expected VT, but got I
		//IL_020e: Expected Obj, but got I4
		//IL_0221: Expected Obj, but got I4
		//IL_0229: Expected VT, but got I
		//IL_0301: Expected Obj, but got I
		//IL_02af: Expected Obj, but got I4
		//IL_02b7: Expected VT, but got Ref
		MPEventSystem component = GetComponent<MPEventSystem>();
		m_eventSystem = component;
		GameObject gameObject = base.gameObject;
		InputSystemUIInputModule inputSystemUIInputModule = gameObject.AddComponent<InputSystemUIInputModule>();
		MultiplayerEventSystem multiplayerEventSystem;
		if (<LocalId>k__BackingField != ELocalPlayerId.Primary)
		{
			InputSystemUIInputModule inputSystemUIInputModule2 = gameObject.AddComponent<InputSystemUIInputModule>();
			object obj = ((Dictionary<System.Int32Enum, object>)(object)inputSystemUIInputModule2.m_TrackedDevicePositionAction).get_Item((System.Int32Enum)<LocalId>k__BackingField);
			MPEventSystem eventSystem = m_eventSystem;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v210 @ rax_v59 (System.Object)+38]");
			GameObject playerRoot = ((Component)0).gameObject;
			((MultiplayerEventSystem)eventSystem).m_PlayerRoot = playerRoot;
			multiplayerEventSystem = eventSystem;
		}
		else
		{
			MPEventSystem eventSystem2 = m_eventSystem;
			InputSystemUIInputModule inputSystemUIInputModule3 = gameObject.AddComponent<InputSystemUIInputModule>();
			GameObject playerRoot2 = ((BaseInputModule)inputSystemUIInputModule3).m_DefaultInput.gameObject;
			((MultiplayerEventSystem)eventSystem2).m_PlayerRoot = playerRoot2;
			multiplayerEventSystem = eventSystem2;
		}
		multiplayerEventSystem.InitializePlayerRoot();
		InputSystemUIInputModule component2 = GetComponent<InputSystemUIInputModule>();
		m_UIInputModule = component2;
		PlayerInputActions actions = m_actions;
		DWC_Input dWC_Input = actions.<InputActions>k__BackingField;
		m_UIInputModule.actionsAsset = dWC_Input.<asset>k__BackingField;
		<PlayerInput>k__BackingField.uiInputModule = m_UIInputModule;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011910");
		SelectionManager selectionManager = default;
		selectionManager.AddPlayer(<LocalId>k__BackingField);
		nint num = (nint)typeof(NetworkState);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v736 @ rax_v21 (Il2CppClass<Core.Networking.NetworkState>)+B8]");
		nint num2 = 0;
		bool flag = NetworkState.<CurrentState>k__BackingField == NetworkState.ENetworkState.Client;
		object obj2 = 0;
		bool flag2 = (byte)<LocalId>k__BackingField != 0;
		object obj3 = 0;
		PlayerActorType.Component component3 = (PlayerActorType.Component)num2;
		if (!flag)
		{
			bool flag3 = <LocalId>k__BackingField == ELocalPlayerId.Primary;
			obj2 = 0;
			flag2 = (byte)<LocalId>k__BackingField != 0;
			obj3 = 0;
			component3 = (PlayerActorType.Component)num2;
			if (!flag3)
			{
				PlayerActorType.Component component4 = PlayerActorType.Component.Components.Get(base.<ActorId>k__BackingField);
				PlatformController instance = Singleton<PlatformController>.Instance;
				PlatformController instance2 = Singleton<PlatformController>.Instance;
				PlayerPermissionSO defaultPermissions = PlayerPermissionSO.GetDefaultPermissions(a_isLocalPlayer: true);
				PlayerActorType.Component a_playerComponent = default;
				PlayerPermissionSO.SetPermissions(ref a_playerComponent, defaultPermissions);
				a_playerComponent.Commit();
				object obj4 = default;
				obj2 = obj4;
				flag2 = true;
				obj3 = 0;
				component3 = (PlayerActorType.Component)(&a_playerComponent);
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v218 @ rax_v23+78]");
		InputAction a_action;
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v218 @ rax_v23+78]");
			InputAction action = ((InputActionReference)0).action;
			a_action = action;
		}
		else
		{
			a_action = null;
		}
		PlayerInputActions.InputDelegate a_callback = INPUT_TryPause;
		bool a_enableIfRequired = default;
		bool flag4 = m_actions.AddEventListener(a_action, a_callback, PlayerInputActions.EEventType.PERFORMED, a_enableIfRequired);
	}

	protected unsafe override void DisposeInternalBeforeModules(bool a_isQuitting)
	{
		//IL_0025: Expected Obj, but got I
		//IL_0056: Expected Obj, but got I
		//IL_00ec: Expected Obj, but got I
		//IL_0089: Expected Obj, but got I
		//IL_00ad: Expected Obj, but got I
		//IL_012e: Expected Obj, but got I
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Expected VT, but got Unknown
		//IL_016f: Expected Ref, but got VT
		//IL_0183: Expected VT, but got Obj
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Expected VT, but got Unknown
		//IL_01aa: Expected Ref, but got VT
		//IL_01d6: Expected Ref, but got VT
		//IL_0211: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BCE0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v38 @ rax_v2+B8]");
		bool flag = ((Dictionary<System.Int32Enum, object>)0).TryGetValue((System.Int32Enum)<LocalId>k__BackingField, out var value);
		bool flag2 = !flag;
		ELocalPlayerId key = <LocalId>k__BackingField;
		ref UIStack value2 = ref *(UIStack*)(&value);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v38 @ rax_v2+B8]");
		Dictionary<ELocalPlayerId, UIStack> dictionary = (Dictionary<ELocalPlayerId, UIStack>)0;
		if (!flag2)
		{
			((UIStack)value).Dispose();
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v38 @ rax_v2+B8]");
			bool flag3 = ((Dictionary<System.Int32Enum, object>)0).Remove((System.Int32Enum)<LocalId>k__BackingField);
			key = <LocalId>k__BackingField;
			value2 = ref *(UIStack*)null;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v38 @ rax_v2+B8]");
			dictionary = (Dictionary<ELocalPlayerId, UIStack>)0;
		}
		bool flag4 = dictionary.TryGetValue(key, out value2);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v101 @ rax_v26 (System.Boolean)+58]");
		if (((Dictionary<System.Int32Enum, object>)0).TryGetValue((System.Int32Enum)<LocalId>k__BackingField, out value))
		{
			((PlayerSelection)value).Dispose();
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v101 @ rax_v26 (System.Boolean)+58]");
			bool flag5 = ((Dictionary<System.Int32Enum, object>)0).Remove((System.Int32Enum)<LocalId>k__BackingField);
		}
		Action<PlayerInput> action = HandleOnControlsChange;
		if (action != null)
		{
			UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>> callbackArray = (UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>>)(<PlayerInput>k__BackingField + 344);
			((UnityEngine.InputSystem.Utilities.CallbackArray<Action<PlayerInput>>*)callbackArray)->RemoveCallback(action);
			Action<InputAction.CallbackContext> action2 = null;
			((PlayerWrapper_Local)(object)action2).HandleOnActionTriggered((InputAction.CallbackContext)this);
			if (action2 != null)
			{
				UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>> callbackArray2 = (UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>>)(<PlayerInput>k__BackingField + 424);
				((UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>>*)callbackArray2)->RemoveCallback(action2);
				if (m_actions != null)
				{
					((UnityEngine.InputSystem.Utilities.CallbackArray<Action<InputAction.CallbackContext>>*)callbackArray2)->RemoveCallback(action2);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v104 @ rax_v39+78]");
					InputAction a_action;
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v104 @ rax_v39+78]");
						InputAction action3 = ((InputActionReference)0).action;
						a_action = action3;
					}
					else
					{
						a_action = null;
					}
					PlayerInputActions.InputDelegate a_callback = INPUT_TryPause;
					bool a_disableIfEmpty = default;
					m_actions.RemoveEventListener(a_action, a_callback, PlayerInputActions.EEventType.PERFORMED, a_disableIfEmpty);
				}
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

	protected override void DisposeInternalAfterModules(bool a_isQuitting)
	{
		if (m_actions != null)
		{
			m_actions.OnDisposed(a_isQuitting);
		}
		if (a_isQuitting)
		{
			UnityEngine.Object.Destroy(m_UIInputModule, 0f);
		}
	}

	protected override void DoUpdateInternal()
	{
		//IL_002e: Expected Obj, but got F4
		if (m_rumble != null)
		{
			object obj = Time.deltaTime;
			float a_dt = default;
			m_rumble.Update(a_dt);
		}
	}

	protected override void AddModules()
	{
		//IL_0137: Expected I, but got Obj
		//IL_0175: Expected I, but got Obj
		PlayerInputActions playerInputActions = new PlayerInputActions();
		Dictionary<Guid, List<PlayerInputActions.CallbackDetails>> callbacks = (Dictionary<Guid, List<PlayerInputActions.CallbackDetails>>)(object)new Dictionary<Guid, object>();
		playerInputActions.m_callbacks = callbacks;
		m_actions = playerInputActions;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180036B30");
		PlayerWrapperGlyphModule glyphModule = new PlayerWrapperGlyphModule();
		m_glyphModule = glyphModule;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180036B30");
		PlayerWrapperInputModule inputModule = new PlayerWrapperInputModule();
		m_inputModule = inputModule;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180036B30");
		PlayerCamera playerCamera = new PlayerCamera();
		nint num = (nint)typeof(Vector3);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v533 @ rdx_v10 (Il2CppClass<UnityEngine.Vector3>)+B8]");
		nint num2 = 0;
		playerCamera.m_flatCameraForward = Vector3.forwardVector;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v240 @ r8_v10 (Il2CppStaticFields<UnityEngine.Vector3>)+50]");
		_ = 0;
		nint num3 = (nint)typeof(Vector3);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v553 @ rax_v22 (Il2CppClass<UnityEngine.Vector3>)+B8]");
		nint num4 = 0;
		playerCamera.m_flatCameraRight = Vector3.rightVector;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v554 @ rcx_v19 (Il2CppStaticFields<UnityEngine.Vector3>)+44]");
		_ = 0;
		m_cameraModule = playerCamera;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180036B30");
		PlayerEnviro enviroModule = new PlayerEnviro();
		m_enviroModule = enviroModule;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180036B30");
		UIStackPlayerModule_Local uiStack = new UIStackPlayerModule_Local();
		m_uiStack = uiStack;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180036B30");
		PlayerChatModule chatModule = new PlayerChatModule();
		m_chatModule = chatModule;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180036B30");
	}

	private unsafe void HandleOnActionTriggered(InputAction.CallbackContext a_obj)
	{
		//IL_0035: Expected Obj, but got I4
		//IL_0052: Expected Obj, but got I
		//IL_0068: Expected Obj, but got I
		//IL_00b2: Expected Obj, but got I4
		//IL_00cf: Expected Obj, but got I
		//IL_0116: Expected Obj, but got I8
		//IL_0104: Expected Obj, but got I
		//IL_0154: Expected VT, but got Ref
		if (a_obj.m_State == null)
		{
			return;
		}
		object obj = a_obj.m_ActionIndex * 68;
		UnityEngine.InputSystem.InputActionState state = a_obj.m_State;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v16 @ rax_v3 (UnityEngine.InputSystem.InputActionState)+60]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v15 @ r9_v2+v17 @ r8_v2]");
		object obj3 = -2;
		if ((nint)obj3 <= 2)
		{
			UnityEngine.InputSystem.InputActionState state2 = a_obj.m_State;
			InputControl[] controls = state2.controls;
			object obj4 = a_obj.m_ActionIndex * 68;
			UnityEngine.InputSystem.InputActionState state3 = a_obj.m_State;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ rax_v8 (UnityEngine.InputSystem.InputActionState)+60]");
			object obj5 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ rdx_v2+4+v79 @ rcx_v2]");
			object obj6;
			if ((nint)0 != 65535)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ rdx_v2+4+v79 @ rcx_v2]");
				obj6 = 0;
			}
			else
			{
				obj6 = 4294967295L;
			}
			InputControl inputControl = controls[obj6];
			<LastDevice>k__BackingField = inputControl.m_Device;
			object obj7 = default;
			m_actions.HandleOnActionTriggered((InputAction.CallbackContext)(&obj7));
		}
	}

	private unsafe bool PlayerOwnsMouse()
	{
		//IL_000e: Expected Obj, but got Ref
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Expected Obj, but got Unknown
		//IL_0042: Expected I, but got Obj
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Expected Obj, but got Unknown
		//IL_00d2: Expected Obj, but got I
		//IL_00ff: Expected I, but got Obj
		//IL_010f: Expected Obj, but got I
		//IL_014b: Expected Obj, but got I
		//IL_017a: Expected Obj, but got I
		object obj = default;
		ReadOnlyArray<InputDevice> devices = ((PlayerInput)(&obj)).devices;
		Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
		PlayerWrapper_Local playerWrapper_Local = (PlayerWrapper_Local)(devices - 1);
		nint num = (nint)typeof(Mouse);
		PlayerWrapper_Local playerWrapper_Local2 = playerWrapper_Local;
		object obj3 = default;
		object obj5 = default;
		while (true)
		{
			object obj2 = (object)playerWrapper_Local2 - obj3;
			bool flag = obj2 == null;
			if (System.Runtime.CompilerServices.Unsafe.As<PlayerWrapper_Local, UIntPtr>(ref playerWrapper_Local2) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj3))
			{
				playerWrapper_Local2 = (PlayerWrapper_Local)(playerWrapper_Local2 + 1);
				object obj4 = (object)playerWrapper_Local2 - obj3;
				flag = obj4 == null;
			}
			if (!flag)
			{
				if (obj5 != null)
				{
					PlayerWrapper_Local playerWrapper_Local3 = playerWrapper_Local2;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ stack_-38_v4+18]");
					if ((nint)playerWrapper_Local3 >= 0)
					{
						break;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ stack_-38_v4+20+v99 @ rdx_v7 (Core.Input.Wrapper.PlayerWrapper_Local)*8]");
					playerWrapper_Local = (PlayerWrapper_Local)0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ stack_-38_v4+20+v99 @ rdx_v7 (Core.Input.Wrapper.PlayerWrapper_Local)*8]");
					if ((nint)0 == 0)
					{
						continue;
					}
					nint num2 = (nint)playerWrapper_Local;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v80 @ r9_v3 (Il2CppClass<UnityEngine.InputSystem.Mouse>)+130]");
					PlayerWrapper_Local playerWrapper_Local4 = (PlayerWrapper_Local)0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v265 @ r10_v4 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
					nint num3 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v80 @ r9_v3 (Il2CppClass<UnityEngine.InputSystem.Mouse>)+130]");
					if (num3 >= 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v265 @ r10_v4 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+C8]");
						object obj6 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v269 @ rax_v18+FFFFFFF8+v268 @ rax_v17 (Core.Input.Wrapper.PlayerWrapper_Local)*8]");
						bool flag2 = 0 != (nint)typeof(Mouse);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v80 @ r9_v3 (Il2CppClass<UnityEngine.InputSystem.Mouse>)+130]");
						playerWrapper_Local = (PlayerWrapper_Local)0;
						if (!flag2)
						{
							return true;
						}
					}
					continue;
				}
				throw new NullReferenceException();
			}
			return false;
		}
		throw new IndexOutOfRangeException();
	}

	private unsafe void HandleOnControlsChange(PlayerInput a_input)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected VT, but got Unknown
		//IL_0021: Expected Ref, but got VT
		//IL_009c: Expected VT, but got I4
		//IL_0064: Invalid comparison between VT and I4
		//IL_0073: Expected VT, but got I4
		//IL_02e8: Expected Obj, but got VT
		//IL_02f1: Expected VT, but got I4
		//IL_0359: Expected VT, but got Ref
		//IL_019a: Expected VT, but got I4
		//IL_011d: Expected I8, but got I4
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Expected Ref, but got Unknown
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Expected Ref, but got Unknown
		//IL_02ac: Expected Obj, but got I
		if ((object)a_input != null)
		{
			InputUser inputUser = (InputUser)(a_input + 168);
			string text;
			if (((InputUser*)inputUser)->valid)
			{
				InputUser inputUser2 = default;
				InputControlScheme? controlScheme = inputUser2.controlScheme;
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
				bool flag = (InputControlScheme)controlScheme == (InputControlScheme)(object)0;
				InputUser inputUser3 = (InputUser)0;
				if (!flag)
				{
					inputUser3 = (InputUser)controlScheme;
				}
				text = (string)inputUser3;
				InputUser inputUser4 = (InputUser)0;
			}
			else
			{
				text = null;
				InputUser inputUser4 = (InputUser)0;
			}
			string currentControlScheme = m_currentControlScheme;
			if ((object)text != m_currentControlScheme)
			{
				if (text != null && m_currentControlScheme != null && text._stringLength == currentControlScheme._stringLength)
				{
					ulong length = (ulong)(text._stringLength + text._stringLength);
					if (System.SpanHelpers.SequenceEqual(ref *(byte*)(text + 20), ref *(byte*)(m_currentControlScheme + 20), length))
					{
						goto IL_016d;
					}
				}
				OnControlSchemeChange(text);
			}
			goto IL_016d;
		}
		goto IL_02b2;
		IL_016d:
		if (m_modules != null)
		{
			List<PlayerWrapperModule>.Enumerator enumerator = default;
			while (enumerator.MoveNext())
			{
				InputUser inputUser5 = (InputUser)0;
			}
			bool flag2 = enumerator.MoveNext();
			bool flag3 = !flag2;
			List<PlayerWrapperModule>.Enumerator enumerator2 = (List<PlayerWrapperModule>.Enumerator)(&enumerator);
			if (!flag3)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v103 @ rax_v16 (System.Boolean)+78]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v103 @ rax_v16 (System.Boolean)+78]");
					((Callback<System.Int32Enum, System.Int32Enum>)0).Invoke((System.Int32Enum)<LocalId>k__BackingField, (System.Int32Enum)<ActiveControllerType>k__BackingField);
				}
				return;
			}
		}
		goto IL_02b2;
		IL_02b2:
		throw new NullReferenceException();
	}

	private unsafe void OnControlSchemeChange(string a_controlScheme)
	{
		//IL_0059: Expected I8, but got I4
		//IL_0087: Expected I8, but got I4
		//IL_0363: Expected Obj, but got I
		//IL_00bf: Expected I8, but got I4
		//IL_0105: Expected I8, but got I4
		//IL_02f4: Expected Obj, but got I
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Expected Ref, but got Unknown
		//IL_0141: Expected I8, but got I4
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Expected Ref, but got Unknown
		//IL_016e: Expected Obj, but got I4
		//IL_0223: Unknown result type (might be due to invalid IL or missing references)
		//IL_0228: Expected Ref, but got Unknown
		//IL_023f: Expected I8, but got I4
		//IL_0249: Unknown result type (might be due to invalid IL or missing references)
		//IL_024e: Expected Ref, but got Unknown
		//IL_026c: Expected Obj, but got I4
		if (m_rumble != null)
		{
			m_rumble.Stop();
		}
		m_currentControlScheme = a_controlScheme;
		string text = "HandleOnControlsChange: " + m_currentControlScheme;
		object obj = "Keyboard&Mouse";
		bool flag = (object)a_controlScheme == "Keyboard&Mouse";
		ulong num = 0uL;
		if (!flag)
		{
			bool flag2 = a_controlScheme == null;
			object obj3 = default;
			object obj2 = obj3;
			ulong num2 = 0uL;
			ref byte reference = ref *(byte*)"HandleOnControlsChange: ";
			if (!flag2)
			{
				bool flag3 = "Keyboard&Mouse" == null;
				obj2 = obj3;
				num2 = 0uL;
				reference = ref *(byte*)"HandleOnControlsChange: ";
				if (!flag3)
				{
					int stringLength = a_controlScheme._stringLength;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v129 @ rdx_v4+10]");
					bool flag4 = (nint)stringLength != 0;
					obj2 = obj3;
					num2 = 0uL;
					reference = ref *(byte*)"HandleOnControlsChange: ";
					if (!flag4)
					{
						reference = ref *(byte*)(a_controlScheme + 20);
						num2 = (ulong)(a_controlScheme._stringLength + a_controlScheme._stringLength);
						bool flag5 = System.SpanHelpers.SequenceEqual(ref reference, ref *(byte*)("Keyboard&Mouse" + 20), num2);
						obj2 = 0;
						num = num2;
						if (flag5)
						{
							goto IL_0316;
						}
					}
				}
			}
			ref byte reference2 = ref *(byte*)"Gamepad";
			bool flag6 = (object)a_controlScheme == "Gamepad";
			ref byte reference3 = ref *(byte*)"Gamepad";
			if (!flag6)
			{
				if (a_controlScheme != null && "Gamepad" != null)
				{
					int stringLength2 = a_controlScheme._stringLength;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v225 @ rdx_v11 (System.Byte&)+10]");
					if ((nint)stringLength2 == 0)
					{
						ref byte reference4 = ref *(byte*)(a_controlScheme + 20);
						num2 = (ulong)(a_controlScheme._stringLength + a_controlScheme._stringLength);
						bool flag7 = System.SpanHelpers.SequenceEqual(ref reference4, ref *(byte*)("Gamepad" + 20), num2);
						obj2 = 0;
						reference = ref reference4;
						if (flag7)
						{
							goto IL_02a0;
						}
					}
				}
				string text2 = "Unknown Control Scheme: " + a_controlScheme;
				<ActiveControllerType>k__BackingField = InputManager.EControlType.Unknown;
				return;
			}
			goto IL_02a0;
		}
		goto IL_0316;
		IL_0316:
		<ActiveControllerType>k__BackingField = InputManager.EControlType.MKB;
		if (PlayerOwnsMouse())
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011610");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v289 @ rax_v9+70]");
			MouseModule mouseModule = (MouseModule)0;
			mouseModule.m_mouseIdleTime = 0f;
			mouseModule.m_enabled = true;
			mouseModule.RefreshCursor();
		}
		return;
		IL_02a0:
		<ActiveControllerType>k__BackingField = InputManager.EControlType.Controller;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011610");
		InputManager inputManager = default;
		if (!inputManager.IsMouseActiveController())
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011610");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v450 @ rax_v16+70]");
			MouseModule mouseModule2 = (MouseModule)0;
			mouseModule2.m_enabled = false;
			mouseModule2.RefreshCursor();
		}
	}

	public unsafe ReadOnlyArray<InputDevice> GetActiveDevices()
	{
		//IL_004a: Expected VT, but got Obj
		//IL_002e: Expected Obj, but got Ref
		//IL_003a: Expected Obj, but got VT
		//IL_003c: Expected VT, but got Obj
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ rdx (Il2CppMethodInfo)+E0]");
		if ((nint)0 != 0)
		{
			object obj = default;
			ReadOnlyArray<InputDevice> devices = ((PlayerInput)(&obj)).devices;
			PlayerWrapper_Local playerWrapper_Local = (PlayerWrapper_Local)devices;
			return (ReadOnlyArray<InputDevice>)this;
		}
		NullReferenceException ex = new NullReferenceException();
		return (ReadOnlyArray<InputDevice>)ex;
	}

	public unsafe InputAction GetAction(InputActionReference a_ref)
	{
		//IL_020e: Expected VT, but got Ref
		//IL_01b1: Expected VT, but got Ref
		PlayerInput playerInput = <PlayerInput>k__BackingField;
		if ((object)<PlayerInput>k__BackingField != null)
		{
			if (!playerInput.m_ActionsInitialized)
			{
				GameObject gameObject = <PlayerInput>k__BackingField.gameObject;
				if ((object)gameObject == null)
				{
					goto IL_01ba;
				}
				if (gameObject.activeInHierarchy)
				{
					<PlayerInput>k__BackingField.InitializeActions();
				}
			}
			if ((object)a_ref != null)
			{
				InputAction action = a_ref.action;
				if (action != null)
				{
					string id = action.m_Id;
					if (action.m_Id == null || id._stringLength <= 0)
					{
						action.GenerateId();
					}
					if (action.m_Id == null)
					{
						ArgumentNullException ex = new ArgumentNullException("g");
						ex..ctor("g");
						throw ex;
					}
					object obj = default;
					Guid.GuidResult result = default;
					if (!Guid.TryParseGuid((ReadOnlySpan<char>)(&obj), Guid.GuidStyles.Any, ref result))
					{
						Exception guidParseException = result.GetGuidParseException();
						throw guidParseException;
					}
					if ((object)playerInput.m_Actions != null)
					{
						return playerInput.m_Actions.FindAction((Guid)(&obj));
					}
				}
			}
		}
		goto IL_01ba;
		IL_01ba:
		throw new NullReferenceException();
	}

	public unsafe InputAction GetAction(Guid a_id)
	{
		//IL_00e4: Expected VT, but got Ref
		PlayerInput playerInput = <PlayerInput>k__BackingField;
		if ((object)<PlayerInput>k__BackingField != null)
		{
			if (!playerInput.m_ActionsInitialized)
			{
				GameObject gameObject = <PlayerInput>k__BackingField.gameObject;
				if ((object)gameObject == null)
				{
					goto IL_00ed;
				}
				if (gameObject.activeInHierarchy)
				{
					<PlayerInput>k__BackingField.InitializeActions();
				}
			}
			object obj = default;
			if ((object)playerInput.m_Actions != null)
			{
				return playerInput.m_Actions.FindAction((Guid)(&obj));
			}
		}
		goto IL_00ed;
		IL_00ed:
		return (InputAction)(object)new NullReferenceException();
	}

	public Gamepad GetGamePad()
	{
		//IL_0013: Expected I, but got Obj
		//IL_001b: Expected I, but got Obj
		//IL_002b: Expected Obj, but got I
		//IL_0067: Expected Obj, but got I
		Gamepad gamepad = (Gamepad)<LastDevice>k__BackingField;
		if (<LastDevice>k__BackingField != null)
		{
			nint num = (nint)typeof(Gamepad);
			nint num2 = (nint)gamepad;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ r8_v3 (Il2CppClass<UnityEngine.InputSystem.Gamepad>)+130]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v42 @ r9_v3 (Il2CppClass<UnityEngine.InputSystem.Gamepad>)+130]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ r8_v3 (Il2CppClass<UnityEngine.InputSystem.Gamepad>)+130]");
			if (num3 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v42 @ r9_v3 (Il2CppClass<UnityEngine.InputSystem.Gamepad>)+C8]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rcx_v5+FFFFFFF8+v43 @ rcx_v4*8]");
				if (0 == (nint)typeof(Gamepad))
				{
					goto IL_00c4;
				}
			}
		}
		gamepad = null;
		goto IL_00c4;
		IL_00c4:
		return gamepad;
	}

	public unsafe bool OwnsControl(InputControl a_control)
	{
		//IL_000e: Expected Obj, but got Ref
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Expected Obj, but got Unknown
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Expected Obj, but got Unknown
		object obj = default;
		ReadOnlyArray<InputDevice> devices = ((PlayerInput)(&obj)).devices;
		Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
		object obj2 = devices - 1;
		object obj3 = obj2;
		object obj5 = default;
		PlayerWrapper_Local playerWrapper_Local = default;
		while (true)
		{
			object obj4 = obj3 - obj5;
			bool flag = obj4 == null;
			if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj3) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj5))
			{
				obj3++;
				object obj6 = obj3 - obj5;
				flag = obj6 == null;
			}
			if (!flag)
			{
				if ((object)playerWrapper_Local != null)
				{
					object obj7 = obj3;
					CancellationTokenSource cancellationTokenSource = ((MonoBehaviour)playerWrapper_Local).m_CancellationTokenSource;
					if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj7) < System.Runtime.CompilerServices.Unsafe.As<CancellationTokenSource, UIntPtr>(ref cancellationTokenSource))
					{
						if (a_control == null)
						{
							break;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ stack_-38_v5 (Core.Input.Wrapper.PlayerWrapper_Local)+20+v109 @ rax_v18*8]");
						if (0 == (nint)a_control.m_Device)
						{
							return true;
						}
						continue;
					}
					throw new IndexOutOfRangeException();
				}
				throw new NullReferenceException();
			}
			return false;
		}
		throw new NullReferenceException();
	}

	private bool INPUT_TryPause(InputAction.CallbackContext a_context)
	{
		//IL_0018: Expected Obj, but got I4
		//IL_0035: Expected Obj, but got I
		//IL_02a2: Expected I4, but got Obj
		//IL_0094: Expected Obj, but got I
		//IL_00c9: Expected Obj, but got I
		//IL_0104: Expected I, but got Obj
		//IL_0114: Expected Obj, but got I
		//IL_0150: Expected Obj, but got I
		//IL_0288: Expected Obj, but got I
		if (a_context.m_State != null)
		{
			object obj = a_context.m_ActionIndex * 68;
			UnityEngine.InputSystem.InputActionState state = a_context.m_State;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v48 @ rax_v5 (UnityEngine.InputSystem.InputActionState)+60]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v47 @ rdx_v2+v49 @ rcx_v3]");
			if ((nint)0 == 3)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
				object obj3 = default;
				if (obj3 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v136 @ rax_v6+90]");
					object obj4 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v136 @ rax_v6+90]");
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v229 @ rcx_v6+40]");
						object obj5 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v229 @ rcx_v6+40]");
						if ((nint)0 != 0)
						{
							object obj6 = obj5;
							nint num = (nint)typeof(GameState_Run);
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v62 @ r8_v3 (Il2CppClass<Core.States.GameState_Run>)+130]");
							object obj7 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v65 @ r9_v3+130]");
							nint num2 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v62 @ r8_v3 (Il2CppClass<Core.States.GameState_Run>)+130]");
							if (num2 >= 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v65 @ r9_v3+C8]");
								object obj8 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ rax_v11+FFFFFFF8+v73 @ rax_v10*8]");
								if (0 == (nint)typeof(GameState_Run))
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BCE0");
									UIManager uIManager = default;
									if ((object)this != null && (object)uIManager != null)
									{
										if (!uIManager.CanPlayerPause(<LocalId>k__BackingField))
										{
											goto IL_028e;
										}
										if (<LocalId>k__BackingField != ELocalPlayerId.Primary)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BCE0");
											UIManager uIManager2 = default;
											if ((object)uIManager2 != null)
											{
												UIMenu_PauseMP uIMenu_PauseMP = uIManager2.Open<UIMenu_PauseMP>(null, <LocalId>k__BackingField);
												return true;
											}
										}
										else
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
											object obj9 = default;
											if (obj9 != null)
											{
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v228 @ rax_v15+90]");
												if ((nint)0 != 0)
												{
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v228 @ rax_v15+90]");
													((MonoStateMachine)0).SetState<GameState_Pause>();
													return true;
												}
											}
										}
									}
									goto IL_0294;
								}
							}
						}
						goto IL_028e;
					}
				}
				goto IL_0294;
			}
		}
		goto IL_028e;
		IL_0294:
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
		IL_028e:
		return false;
	}

	protected unsafe override void GetDebugStringInternal(ref StringBuilder a_sb)
	{
		//IL_005a: Expected Obj, but got Ref
		//IL_0076: Expected Obj, but got I4
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Expected Obj, but got Unknown
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Expected Obj, but got Unknown
		//IL_00fa: Expected Obj, but got I
		//IL_012f: Expected Obj, but got I
		//IL_0264: Unknown result type (might be due to invalid IL or missing references)
		//IL_0269: Expected Obj, but got Unknown
		//IL_01a8: Expected VT, but got Ref
		//IL_0167: Expected Obj, but got I
		//IL_0177: Expected Obj, but got I
		//IL_020f: Expected Obj, but got I4
		StringBuilder stringBuilder = a_sb.Append("- Devices:");
		string newLine = Environment.NewLine;
		StringBuilder stringBuilder2 = a_sb.Append(newLine);
		object obj = default;
		ReadOnlyArray<InputDevice> devices = ((PlayerInput)(&obj)).devices;
		Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
		object obj2 = 0;
		IFormatProvider formatProvider = (IFormatProvider)(devices - 1);
		IFormatProvider formatProvider2 = formatProvider;
		IFormatProvider formatProvider3 = default;
		object obj5 = default;
		Type a_type = default;
		object arg2 = default;
		System.ParamsArray paramsArray2 = default;
		while (true)
		{
			object obj3 = (object)formatProvider2 - (object)formatProvider3;
			bool flag = obj3 == null;
			bool flag2 = System.Runtime.CompilerServices.Unsafe.As<IFormatProvider, UIntPtr>(ref formatProvider2) >= System.Runtime.CompilerServices.Unsafe.As<IFormatProvider, UIntPtr>(ref formatProvider3);
			IFormatProvider formatProvider4 = formatProvider2;
			if (!flag2)
			{
				formatProvider4 = (IFormatProvider)(formatProvider2 + 1);
				object obj4 = (object)formatProvider4 - (object)formatProvider3;
				flag = obj4 == null;
				formatProvider2 = formatProvider4;
			}
			if (!flag)
			{
				if (obj5 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v92 @ stack_-90_v3+20+v240 @ rax_v16 (System.IFormatProvider)*8]");
					object obj6 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v92 @ stack_-90_v3+20+v240 @ rax_v16 (System.IFormatProvider)*8]");
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v470 @ rbx_v10+20]");
						object arg = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v470 @ rbx_v10+20]");
						if ((nint)0 == 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25100]");
							object obj7 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v527 @ rax_v35+B8]");
							object obj8 = 0;
							arg = obj8;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
						object obj9 = obj6 + 32;
						Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
						string friendlyName = TypeExtensions.GetFriendlyName(a_type);
						System.ParamsArray paramsArray = new System.ParamsArray(arg, arg2, friendlyName);
						string value = string.FormatHelper((IFormatProvider)null, "\n  - '{0}' (id:{1}, type:{2})", (System.ParamsArray)(&paramsArray2));
						bool flag3 = a_sb == null;
						IFormatProvider formatProvider5 = null;
						if (flag3)
						{
							break;
						}
						StringBuilder stringBuilder3 = a_sb.Append(value);
						string newLine2 = Environment.NewLine;
						StringBuilder stringBuilder4 = a_sb.Append(newLine2);
						obj2 = 0;
						continue;
					}
					throw new NullReferenceException();
				}
				throw new NullReferenceException();
			}
			return;
		}
		throw new NullReferenceException();
	}

	public unsafe override string ToString()
	{
		//IL_0013: Expected I4, but got Obj
		//IL_0033: Expected VT, but got Ref
		object obj = default;
		object arg = (ELocalPlayerId)obj;
		System.ParamsArray paramsArray = new System.ParamsArray(arg);
		object obj2 = default;
		return string.FormatHelper((IFormatProvider)null, "Local: {0}", (System.ParamsArray)(&obj2));
	}

	public PlayerWrapper_Local()
	{
		//IL_000f: Expected I4, but got I8
		//IL_0024: Expected I, but got Obj
		base.<ActorId>k__BackingField = -1;
		nint num = (nint)typeof(UnityEngine.Object);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v27 @ rcx_v2 (Il2CppClass<UnityEngine.Object>)+E4]");
		if ((nint)0 != 0)
		{
		}
	}
}
