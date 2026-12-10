using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Actors;
using Core.Actors.InputActions;
using Core.Actors.Modules;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Networking;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Core.Player;

public class PlayerInputSubManager : MonoManagerModule
{
	public class Data
	{
		public PlayerWrapper_Local Wrapper;

		public PlayerInputAction.IInstance PrevAction;

		public PlayerInputAction.IInstance Action;

		private double m_blockedTime;

		private InputControl m_blockedControl;

		public PlayerInputAction.IInstance LastInstanceWithInput;

		public Dictionary<PlayerInputAction, PlayerInputAction.IInstance> ActionInstances;

		private Vector2 m_moveVal;

		private Vector2 <LastMoveValue>k__BackingField;

		private float <MoveBlocked>k__BackingField;

		public Vector2 MoveVal
		{
			get
			{
				Vector2 result = default;
				return result;
			}
			private set
			{
				//IL_0040: Expected I, but got Obj
				//IL_005e: Expected Obj, but got VT
				//IL_006e: Unknown result type (might be due to invalid IL or missing references)
				//IL_0073: Expected Obj, but got Unknown
				//IL_00a3: Invalid comparison between F4 and Obj
				//IL_00c2: Invalid comparison between F4 and I4
				//IL_00eb: Expected Obj, but got I4
				m_moveVal = value;
				nint num = (nint)typeof(Vector2);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v38 @ rax_v2 (Il2CppClass<UnityEngine.Vector2>)+B8]");
				nint num2 = 0;
				object obj = value - Vector2.zeroVector;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v39 @ rcx_v2 (Il2CppStaticFields<UnityEngine.Vector2>)+4]");
				object obj3 = default;
				object obj2 = obj3 - 0;
				object obj4 = obj2 * obj2;
				object obj5 = obj * obj;
				object obj6 = obj4 + obj5;
				bool flag = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)9.9999994E-11f) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj6);
				float num3 = 9.9999994E-11f - (float)obj6;
				bool flag2 = num3 == 0f;
				bool flag3 = !flag;
				bool flag4 = !flag2;
				object obj7 = flag4 & flag3;
				if (obj7 == null)
				{
					<LastMoveValue>k__BackingField = m_moveVal;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Player.PlayerInputSubManager+Data)+4C]");
					_ = 0;
				}
			}
		}

		public Vector2 LastMoveValue
		{
			get
			{
				Vector2 result = default;
				return result;
			}
			private set
			{
				<LastMoveValue>k__BackingField = value;
			}
		}

		public float MoveBlocked
		{
			get
			{
				return <MoveBlocked>k__BackingField;
			}
			set
			{
				<MoveBlocked>k__BackingField = value;
			}
		}

		public void ClearMoveValue()
		{
			//IL_0013: Expected I, but got Obj
			//IL_004e: Expected I, but got Obj
			nint num = (nint)typeof(Vector2);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v32 @ rax_v2 (Il2CppClass<UnityEngine.Vector2>)+B8]");
			nint num2 = 0;
			m_moveVal = Vector2.zeroVector;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v33 @ rdx_v1 (Il2CppStaticFields<UnityEngine.Vector2>)+4]");
			_ = 0;
			nint num3 = (nint)typeof(Vector2);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ rax_v4 (Il2CppClass<UnityEngine.Vector2>)+B8]");
			nint num4 = 0;
			<LastMoveValue>k__BackingField = Vector2.zeroVector;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ rcx_v3 (Il2CppStaticFields<UnityEngine.Vector2>)+4]");
			_ = 0;
		}

		public void SetMoveVal(Vector2 a_moveVal)
		{
			//IL_000b: Invalid comparison between F4 and I4
			//IL_0063: Expected I, but got Obj
			//IL_0081: Expected Obj, but got VT
			//IL_0091: Unknown result type (might be due to invalid IL or missing references)
			//IL_0096: Expected Obj, but got Unknown
			//IL_00c6: Invalid comparison between F4 and Obj
			//IL_00e5: Invalid comparison between F4 and I4
			//IL_010e: Expected Obj, but got I4
			if (!(<MoveBlocked>k__BackingField > 0f))
			{
				m_moveVal = a_moveVal;
				nint num = (nint)typeof(Vector2);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ rax_v3 (Il2CppClass<UnityEngine.Vector2>)+B8]");
				nint num2 = 0;
				object obj = a_moveVal - Vector2.zeroVector;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ rcx_v2 (Il2CppStaticFields<UnityEngine.Vector2>)+4]");
				object obj3 = default;
				object obj2 = obj3 - 0;
				object obj4 = obj2 * obj2;
				object obj5 = obj * obj;
				object obj6 = obj4 + obj5;
				bool flag = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)9.9999994E-11f) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj6);
				float num3 = 9.9999994E-11f - (float)obj6;
				bool flag2 = num3 == 0f;
				bool flag3 = !flag;
				bool flag4 = !flag2;
				object obj7 = flag4 & flag3;
				if (obj7 == null)
				{
					<LastMoveValue>k__BackingField = m_moveVal;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Player.PlayerInputSubManager+Data)+4C]");
					_ = 0;
				}
			}
			else
			{
				ClearMoveValue();
			}
		}

		public void BlockMovement(float a_duration)
		{
			<MoveBlocked>k__BackingField = a_duration;
		}

		public void StartAction(PlayerInputAction a_action, PlayerInputAction.IInstance a_prevAction)
		{
			PlayerInputAction.IInstance instance = default;
			if (!ActionInstances.TryGetValue(a_action, out var _))
			{
				instance = a_action.GetInstance(Wrapper);
				bool flag = ((Dictionary<object, object>)(object)ActionInstances).TryInsert((object)a_action, (object)instance, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
			}
			Action = instance;
			Action.OnBegin(this, a_prevAction);
		}

		public void EndAction(PlayerInputAction.IInstance a_action)
		{
			if (a_action == Action)
			{
				PrevAction = Action;
				Action = null;
			}
		}

		public PlayerInputAction.IInstance GetInstance(PlayerInputAction a_action)
		{
			PlayerInputAction.IInstance instance = default;
			if (ActionInstances != null)
			{
				if (ActionInstances.TryGetValue(a_action, out var _))
				{
					goto IL_009a;
				}
				if ((object)a_action != null)
				{
					instance = a_action.GetInstance(Wrapper);
					if (ActionInstances != null)
					{
						bool flag = ((Dictionary<object, object>)(object)ActionInstances).TryInsert((object)a_action, (object)instance, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
						goto IL_009a;
					}
				}
			}
			return (PlayerInputAction.IInstance)new NullReferenceException();
			IL_009a:
			return instance;
		}

		public unsafe bool IsControlBlocked(InputAction.CallbackContext a_context)
		{
			//IL_0028: Expected Ref, but got VT
			//IL_0105: Expected Obj, but got I4
			//IL_010d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0112: Expected Obj, but got Unknown
			if (m_blockedControl != null)
			{
				InputControl control = ((InputAction.CallbackContext*)a_context)->control;
				if (control == m_blockedControl)
				{
					object obj = (object)a_context.m_State ^ (object)a_context.m_State;
					object obj2 = (object)a_context.m_State & obj;
					bool flag = (nint)obj2 < 0;
					bool flag2 = (nint)a_context.m_State < 0;
					bool flag3 = a_context.m_State == null;
					if (!flag3)
					{
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"subsd xmm1,qword ptr [rbx+28h]\"");
					Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"comisd xmm0,xmm1\"");
					bool flag4 = flag2 == flag;
					object obj3 = !flag3;
					object obj4 = flag4 & obj3;
					if (obj4 != null)
					{
						return true;
					}
					m_blockedControl = null;
				}
			}
			return false;
		}

		public void BlockControl(InputAction.CallbackContext a_context)
		{
			//IL_004f: Expected Obj, but got I4
			//IL_006c: Expected Obj, but got I
			//IL_0126: Expected F8, but got I4
			//IL_00b3: Expected Obj, but got I8
			//IL_00eb: Expected Obj, but got I4
			//IL_0108: Expected Obj, but got I
			//IL_0118: Expected F8, but got I
			//IL_00a1: Expected Obj, but got I
			UnityEngine.InputSystem.InputActionState state = a_context.m_State;
			InputControl blockedControl;
			if (a_context.m_State != null)
			{
				InputControl[] controls = state.controls;
				object obj = a_context.m_ActionIndex * 68;
				UnityEngine.InputSystem.InputActionState state2 = a_context.m_State;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v18 @ rax_v11 (UnityEngine.InputSystem.InputActionState)+60]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v17 @ rcx_v8+4+v19 @ r9_v5]");
				object obj3;
				if ((nint)0 != 65535)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v17 @ rcx_v8+4+v19 @ r9_v5]");
					obj3 = 0;
				}
				else
				{
					obj3 = 4294967295L;
				}
				blockedControl = controls[obj3];
			}
			else
			{
				blockedControl = null;
			}
			double blockedTime;
			if (a_context.m_State != null)
			{
				object obj4 = a_context.m_ActionIndex * 68;
				UnityEngine.InputSystem.InputActionState state3 = a_context.m_State;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rax_v9 (UnityEngine.InputSystem.InputActionState)+60]");
				object obj5 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v86 @ rdx_v7+10+v88 @ rcx_v7]");
				blockedTime = 0.0;
			}
			else
			{
				blockedTime = 0.0;
			}
			m_blockedControl = blockedControl;
			m_blockedTime = blockedTime;
		}

		public void BlockControl(InputControl a_control, double a_time)
		{
			m_blockedControl = a_control;
			m_blockedTime = a_time;
		}

		public void SuccessfulInput(PlayerInputAction.IInstance a_action)
		{
			LastInstanceWithInput = a_action;
		}

		public Data()
		{
			Dictionary<PlayerInputAction, PlayerInputAction.IInstance> actionInstances = new Dictionary<PlayerInputAction, PlayerInputAction.IInstance>();
			ActionInstances = actionInstances;
		}
	}

	public static PlayerInputSubManager Instance;

	protected override void OnGameExitInternal()
	{
	}

	public Data GetInputData(ELocalPlayerId a_playerId)
	{
		//IL_0023: Expected Obj, but got I
		//IL_0064: Expected Obj, but got I
		//IL_0096: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v33 @ rax_v2+A8]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v33 @ rax_v2+A8]");
				if (!((Dictionary<System.Int32Enum, object>)0).TryGetValue((System.Int32Enum)a_playerId, out var value))
				{
					return null;
				}
				if (value != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v59 @ stack_20_v3 (System.Object)+68]");
					object obj2 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v59 @ stack_20_v3 (System.Object)+68]");
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v68 @ rax_v8+20]");
						return (Data)0;
					}
				}
			}
		}
		return (Data)(object)new NullReferenceException();
	}

	public void StartInputAction(int a_playerId, PlayerInputAction a_action)
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		PlayerManager playerManager = default;
		if (playerManager.TryGetActorIdToLocalWrapper(a_playerId, out var a_wrapper))
		{
			StartInputAction(a_wrapper.<LocalId>k__BackingField, a_action);
		}
	}

	public void StartInputAction(ELocalPlayerId a_playerId, PlayerInputAction a_action)
	{
		//IL_0207: Expected Obj, but got I4
		//IL_0221: Expected Obj, but got I4
		//IL_00f9: Expected I, but got Obj
		//IL_00ca: Expected I, but got Obj
		Data inputData = GetInputData(a_playerId);
		if (inputData == null)
		{
			return;
		}
		if (inputData.Action != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D800");
			object obj = default;
			bool flag = obj == null;
			bool flag2 = (object)a_action == null;
			object obj2 = flag2 & flag;
			bool flag3 = obj2 == null;
			object obj3 = !flag3;
			if (obj3 != null)
			{
				return;
			}
			bool flag4;
			if ((object)a_action != null)
			{
				if (obj != null)
				{
					object obj4 = obj - (object)a_action;
					flag4 = obj4 == null;
					nint num = (flag ? 1 : 0);
				}
				else
				{
					flag4 = ((UnityEngine.Object)a_action).m_CachedPtr == (IntPtr)0;
					nint num = (nint)typeof(UnityEngine.Object);
				}
			}
			else
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v156 @ rax_v16+10]");
				flag4 = (nint)0 == 0;
				nint num = (nint)typeof(UnityEngine.Object);
			}
			if (flag4)
			{
				return;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D760");
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
			object obj5 = default;
			if (obj5 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D6D0");
			}
			inputData.EndAction(inputData.Action);
		}
		if ((object)a_action != null && ((UnityEngine.Object)a_action).m_CachedPtr != (IntPtr)0)
		{
			inputData.StartAction(a_action, inputData.PrevAction);
		}
	}

	public void FinishInputAction(int a_playerId, PlayerInputAction a_action)
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		PlayerManager playerManager = default;
		if (playerManager.TryGetActorIdToLocalWrapper(a_playerId, out var a_wrapper))
		{
			FinishInputAction(a_wrapper.<LocalId>k__BackingField, a_action);
		}
	}

	public void FinishInputAction(ELocalPlayerId a_playerId, PlayerInputAction a_action)
	{
		if ((object)a_action == null || ((UnityEngine.Object)a_action).m_CachedPtr == (IntPtr)0)
		{
			return;
		}
		Data inputData = GetInputData(a_playerId);
		if (inputData != null && inputData.Action != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D800");
			object obj = default;
			bool flag;
			if (obj != null)
			{
				object obj2 = obj - (object)a_action;
				flag = obj2 == null;
			}
			else
			{
				flag = ((UnityEngine.Object)a_action).m_CachedPtr == (IntPtr)0;
			}
			if (!flag)
			{
				throw new NullReferenceException();
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
			object obj3 = default;
			if (obj3 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D6D0");
			}
			UpdateCurrentAction(a_playerId);
			inputData.EndAction(inputData.Action);
		}
	}

	public override void Init()
	{
		Instance = this;
	}

	public override void PostInit()
	{
		UpdateCurrentAction();
	}

	public unsafe override void DoUpdate(float a_deltaTime)
	{
		//IL_0030: Expected Obj, but got I
		//IL_004a: Expected F4, but got I
		//IL_05a9: Expected Obj, but got I
		//IL_00b2: Expected Obj, but got I
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Expected Obj, but got Unknown
		//IL_012d: Invalid comparison between F4 and I4
		//IL_0271: Expected Obj, but got I
		//IL_02ea: Expected Obj, but got I
		//IL_02f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f8: Expected Obj, but got Unknown
		//IL_0306: Unknown result type (might be due to invalid IL or missing references)
		//IL_030b: Expected Obj, but got Unknown
		//IL_0364: Expected Obj, but got Ref
		//IL_0388: Expected I, but got Obj
		//IL_0398: Expected Obj, but got I
		//IL_03c6: Expected Obj, but got Ref
		//IL_03e4: Expected Obj, but got I
		//IL_0422: Expected Obj, but got I4
		//IL_0464: Expected Obj, but got I
		//IL_04af: Expected Obj, but got Ref
		UpdateCurrentAction();
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ rax_v5+B0]");
		Data data = (Data)0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ rax_v5+B0]");
		float num = 0f;
		PlayerInputSubManager playerInputSubManager = this;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		object obj7 = default;
		while (true)
		{
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v98 @ stack_-98_v19+1C]");
				if (obj2 != null)
				{
					break;
				}
				object obj3 = obj4;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v98 @ stack_-98_v19+18]");
				if ((nint)obj3 >= 0)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v98 @ stack_-98_v19+10]");
				object obj5 = 0;
				object obj6 = obj4 + 1;
				PlayerManager s_instance = SingletonManager<PlayerManager>.s_instance;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v202 @ rdx_v38+20+v191 @ stack_-90_v18*4]");
				PlayerWrapper_Local localWrapper = s_instance.GetLocalWrapper(ELocalPlayerId.Primary);
				PlayerWrapperInputModule inputModule = localWrapper.m_inputModule;
				Data data2 = inputModule.Data;
				num = data2.<MoveBlocked>k__BackingField;
				if (data2.<MoveBlocked>k__BackingField > 0f)
				{
					num -= a_deltaTime;
					data2.<MoveBlocked>k__BackingField = num;
				}
				bool flag = data2.Action == null;
				obj4 = obj6;
				playerInputSubManager = (PlayerInputSubManager)(object)SingletonManager<PlayerManager>.s_instance;
				if (!flag)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D620");
					playerInputSubManager = (PlayerInputSubManager)data2.Action;
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
					bool flag2 = obj7 == null;
					obj4 = obj6;
					data = data2;
					if (!flag2)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D6D0");
						obj4 = obj6;
						data = data2;
					}
				}
				continue;
			}
			throw new NullReferenceException();
		}
		bool flag3 = obj == null;
		playerInputSubManager = (PlayerInputSubManager)0;
		if (!flag3)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v98 @ stack_-98_v19+1C]");
			if (obj2 == null)
			{
				if (NetworkState.IsOnlineCoop && NetworkState.IsHostMachine)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v170 @ rax_v59+A0]");
					Dictionary<int, PlayerWrapperBase>.ValueCollection values = ((Dictionary<int, PlayerWrapperBase>)0).Values;
					object obj8 = default;
					object obj9 = default;
					object obj11 = default;
					object obj17 = default;
					while (true)
					{
						object obj14;
						Dictionary<int, PlayerWrapperBase> dictionary;
						if (obj8 != null)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v686 @ stack_-B0_v12+2C]");
							if (obj9 == null)
							{
								object obj10 = obj11;
								while (true)
								{
									object obj12 = obj10;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v686 @ stack_-B0_v12+20]");
									if ((nint)obj12 < 0)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v686 @ stack_-B0_v12+18]");
										object obj13 = 0;
										obj14 = obj10 + 1;
										object obj15 = obj10 * 2;
										object obj16 = obj10 + obj15;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v713 @ r9_v25+20+v1508 @ rcx_v37*8]");
										bool flag4 = (nint)0 < (nint)0;
										obj10 = obj14;
										if (flag4)
										{
											continue;
										}
										goto IL_0345;
									}
									break;
								}
								break;
							}
							System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
							dictionary = null;
						}
						throw new NullReferenceException();
						IL_0345:
						bool flag5 = obj17 == null;
						obj11 = obj14;
						dictionary = (Dictionary<int, PlayerWrapperBase>)(&obj17);
						if (flag5)
						{
							continue;
						}
						object obj18 = obj17;
						nint num2 = (nint)typeof(PlayerWrapper_Remote);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v836 @ r8_v26 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Remote>)+130]");
						ComponentCollection<ActionTargetModule.Component> componentCollection = (ComponentCollection<ActionTargetModule.Component>)0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v842 @ r9_v26+130]");
						nint num3 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v836 @ r8_v26 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Remote>)+130]");
						bool flag6 = num3 < 0;
						obj11 = obj14;
						dictionary = (Dictionary<int, PlayerWrapperBase>)(&obj17);
						if (flag6)
						{
							continue;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v842 @ r9_v26+C8]");
						object obj19 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1503 @ rax_v74+FFFFFFF8+v1502 @ rax_v73 (Core.Actors.ComponentCollection`1<Core.Actors.Modules.ActionTargetModule+Component>)*8]");
						bool flag7 = 0 != (nint)typeof(PlayerWrapper_Remote);
						obj11 = obj14;
						if (flag7)
						{
							continue;
						}
						object obj20 = 0;
						obj20 = obj17;
						bool flag8 = obj20 == null;
						obj11 = obj14;
						if (!flag8)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18074BB50");
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v836 @ r8_v26 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Remote>)+130]");
							nint num4 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v820 @ stack_-A0_v15+38]");
							if (!((ComponentCollection<ActionTargetModule.Component>)num4).TryGet(0, out var a_outComponent))
							{
								return;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v820 @ stack_-A0_v15+38]");
							bool flag9 = a_outComponent.TryProcessAutoInput(0);
							obj11 = obj14;
							dictionary = (Dictionary<int, PlayerWrapperBase>)(&a_outComponent);
						}
					}
				}
				UpdateCurrentAction();
				return;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			playerInputSubManager = null;
		}
		throw new NullReferenceException();
	}

	public override void DoLateUpdate(float a_deltaTime)
	{
		//IL_01bf: Expected Obj, but got I
		//IL_0072: Expected Obj, but got I
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Expected Obj, but got Unknown
		//IL_0117: Expected Obj, but got I4
		UpdateCurrentAction();
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		PlayerManager playerManager = null;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		while (true)
		{
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v113 @ stack_-38_v11+1C]");
				if (obj2 == null)
				{
					object obj3 = obj4;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v113 @ stack_-38_v11+18]");
					if ((nint)obj3 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v113 @ stack_-38_v11+10]");
						object obj5 = 0;
						object obj6 = obj4 + 1;
						PlayerManager s_instance = SingletonManager<PlayerManager>.s_instance;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v125 @ rdx_v17+20+v103 @ stack_-30_v10*4]");
						PlayerWrapper_Local localWrapper = s_instance.GetLocalWrapper(ELocalPlayerId.Primary);
						PlayerWrapperInputModule inputModule = localWrapper.m_inputModule;
						Data data = inputModule.Data;
						bool flag = data.Action == null;
						obj4 = obj6;
						if (!flag)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D620");
							obj4 = obj6;
							playerManager = (PlayerManager)6;
						}
						continue;
					}
					break;
				}
				break;
			}
			throw new NullReferenceException();
		}
		bool flag2 = obj == null;
		playerManager = (PlayerManager)0;
		if (!flag2)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v113 @ stack_-38_v11+1C]");
			if (obj2 == null)
			{
				UpdateCurrentAction();
				return;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			playerManager = null;
		}
		throw new NullReferenceException();
	}

	private void UpdateCurrentAction()
	{
		//IL_0146: Expected Obj, but got I
		//IL_0072: Expected Obj, but got I
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		PlayerInputSubManager playerInputSubManager = null;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		object obj6 = default;
		while (true)
		{
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v69 @ stack_-28_v3+1C]");
				if (obj2 == null)
				{
					object obj3 = obj4;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v69 @ stack_-28_v3+18]");
					if ((nint)obj3 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v69 @ stack_-28_v3+10]");
						object obj5 = 0;
						obj4 = obj6 + 1;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v348 @ rdx_v10+20+v61 @ stack_-20_v2*4]");
						UpdateCurrentAction(ELocalPlayerId.Primary);
						continue;
					}
					break;
				}
				break;
			}
			throw new NullReferenceException();
		}
		bool flag = obj == null;
		playerInputSubManager = (PlayerInputSubManager)0;
		if (!flag)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v69 @ stack_-28_v3+1C]");
			if (obj2 == null)
			{
				return;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			playerInputSubManager = null;
		}
		throw new NullReferenceException();
	}

	private void UpdateCurrentAction(ELocalPlayerId a_playerId)
	{
		Data inputData = GetInputData(a_playerId);
		if (inputData.Action == null)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D760");
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
			object obj2 = default;
			if (obj2 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D6D0");
			}
			inputData.EndAction(inputData.Action);
		}
	}

	public void SetMoveVal(PlayerWrapper_Local a_wrapper, Vector2 a_value)
	{
		PlayerWrapperInputModule inputModule = a_wrapper.m_inputModule;
		inputModule.Data.SetMoveVal(a_value);
	}

	public PlayerInputSubManager()
	{
		//IL_0015: Expected I, but got Obj
		nint num = (nint)typeof(UnityEngine.Object);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v27 @ rcx_v2 (Il2CppClass<UnityEngine.Object>)+E4]");
		if ((nint)0 != 0)
		{
		}
	}
}
