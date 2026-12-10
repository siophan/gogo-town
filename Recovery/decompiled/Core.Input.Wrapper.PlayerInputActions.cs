using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Core.Managers.Common;
using Core.Player;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace Core.Input.Wrapper;

public class PlayerInputActions : PlayerWrapperModule_Local
{
	public enum EEventType : uint
	{
		ANY = 0u,
		STARTED = 2u,
		PERFORMED = 4u,
		CANCELLED = 8u
	}

	private struct CallbackDetails(InputDelegate a_callback, EEventType a_typeFlagsFlags)
	{
		public readonly InputDelegate Callback = a_callback;

		public readonly EEventType TypeFlags = a_typeFlagsFlags;

		public bool IsEvent(InputAction.CallbackContext a_context)
		{
			//IL_0054: Expected Obj, but got I4
			//IL_0071: Expected Obj, but got I
			//IL_00ac: Expected Obj, but got I
			//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c8: Expected Obj, but got Unknown
			//IL_0180: Expected Obj, but got I4
			//IL_00df: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e4: Expected Obj, but got Unknown
			//IL_0151: Expected Obj, but got I4
			//IL_0122: Expected Obj, but got I4
			if (TypeFlags != EEventType.ANY)
			{
				if (a_context.m_State != null)
				{
					object obj = a_context.m_ActionIndex * 68;
					UnityEngine.InputSystem.InputActionState state = a_context.m_State;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v25 @ rax_v5 (UnityEngine.InputSystem.InputActionState)+60]");
					object obj2 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v24 @ r8_v2+v26 @ rdx_v2]");
					bool flag = (nint)0 == 0;
					if (!flag)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v24 @ r8_v2+v26 @ rdx_v2]");
						object obj3 = -1;
						if (!flag)
						{
							object obj4 = obj3 - 1;
							if (!flag)
							{
								object obj5 = obj4 - 1;
								if (!flag)
								{
									if ((nint)obj5 == 1)
									{
										object obj6 = TypeFlags & EEventType.CANCELLED;
										bool flag2 = obj6 == null;
										return !flag2;
									}
									ArgumentOutOfRangeException ex = new ArgumentOutOfRangeException();
									throw ex;
								}
								object obj7 = TypeFlags & EEventType.PERFORMED;
								bool flag3 = obj7 == null;
								return !flag3;
							}
							object obj8 = TypeFlags & EEventType.STARTED;
							bool flag4 = obj8 == null;
							return !flag4;
						}
					}
				}
				return false;
			}
			return true;
		}
	}

	public delegate bool InputDelegate(InputAction.CallbackContext a_context);

	private Dictionary<Guid, List<CallbackDetails>> m_callbacks;

	private DWC_Input <InputActions>k__BackingField;

	public DWC_Input InputActions
	{
		get
		{
			return <InputActions>k__BackingField;
		}
		private set
		{
			<InputActions>k__BackingField = value;
		}
	}

	protected override void OnCreated()
	{
		DWC_Input dWC_Input = new DWC_Input();
		<InputActions>k__BackingField = dWC_Input;
	}

	protected override void OnDisposed(bool a_isQuitting)
	{
		if (<InputActions>k__BackingField != null)
		{
			DWC_Input dWC_Input = <InputActions>k__BackingField;
			UnityEngine.Object.Destroy(dWC_Input.<asset>k__BackingField, 0f);
			<InputActions>k__BackingField = null;
		}
	}

	protected override void OnCleanInternal()
	{
	}

	public unsafe void HandleOnActionTriggered(InputAction.CallbackContext a_context)
	{
		//IL_00ad: Expected Obj, but got I4
		//IL_00bd: Expected Obj, but got I
		//IL_0551: Expected VT, but got Ref
		//IL_0170: Expected VT, but got Ref
		//IL_01a1: Expected Obj, but got I
		//IL_01e2: Expected Obj, but got I
		//IL_0260: Unknown result type (might be due to invalid IL or missing references)
		//IL_0265: Expected Obj, but got Unknown
		//IL_0275: Expected Obj, but got I
		//IL_02b0: Expected Obj, but got I
		//IL_02c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cc: Expected Obj, but got Unknown
		//IL_038b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0390: Expected Obj, but got Unknown
		//IL_02e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e8: Expected Obj, but got Unknown
		//IL_0355: Unknown result type (might be due to invalid IL or missing references)
		//IL_035a: Expected Obj, but got Unknown
		//IL_031f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0324: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180025620");
		PlayerWrapper_Local localSource = LocalSource;
		PlayerWrapperInputModule inputModule = localSource.m_inputModule;
		if (inputModule.<IsBlocked>k__BackingField)
		{
			return;
		}
		PlayerWrapper_Local localSource2 = LocalSource;
		PlayerWrapperInputModule inputModule2 = localSource2.m_inputModule;
		PlayerInputSubManager.Data data = inputModule2.Data;
		Dictionary<Guid, object> callbacks = (Dictionary<Guid, object>)(object)m_callbacks;
		UnityEngine.InputSystem.InputActionState state = a_context.m_State;
		object obj = a_context.m_ActionIndex * 68;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v166 @ rcx_v7 (UnityEngine.InputSystem.InputActionState)+60]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v458 @ r8_v3+18+v459 @ rdx_v5]");
		InputAction actionOrNull = state.GetActionOrNull(0);
		string id = actionOrNull.m_Id;
		if (actionOrNull.m_Id == null || id._stringLength <= 0)
		{
			actionOrNull.GenerateId();
		}
		if (actionOrNull.m_Id == null)
		{
			ArgumentNullException ex = new ArgumentNullException("g");
			ex..ctor("g");
			throw ex;
		}
		Guid.GuidResult guidResult = default;
		Guid.GuidResult result = default;
		if (Guid.TryParseGuid((ReadOnlySpan<char>)(&guidResult), Guid.GuidStyles.Any, ref result))
		{
			int num = ((Dictionary<Guid, object>)(object)m_callbacks).FindEntry((Guid)(&guidResult));
			if (num < 0)
			{
				return;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v140 @ rdi_v4 (System.Collections.Generic.Dictionary`2<System.Guid, System.Object>)+18]");
			object obj3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v102 @ r9_v11+18]");
			bool flag = (nint)num >= (nint)0;
			int num2 = num << 5;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v642 @ rax_v49 (System.Int32)+38+v102 @ r9_v11]");
			UnityEngine.InputSystem.InputActionState inputActionState = (UnityEngine.InputSystem.InputActionState)0;
			List<CallbackDetails>.Enumerator enumerator = default;
			object obj4 = default;
			while (true)
			{
				if (!enumerator.MoveNext())
				{
					return;
				}
				UnityEngine.InputSystem.InputActionState state2 = a_context.m_State;
				bool flag2 = obj4 == null;
				UnityEngine.InputSystem.InputActionState inputActionState2 = inputActionState;
				bool flag3 = flag;
				if (flag2)
				{
					goto IL_03c6;
				}
				bool flag6;
				if (a_context.m_State != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
					object obj5 = a_context.m_State * 68;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v670 @ xmm0_v16 (UnityEngine.InputSystem.InputActionState)+60]");
					object obj6 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v675 @ rdx_v33+v677 @ rax_v66]");
					bool flag4 = (nint)0 == 0;
					if (!flag4)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v675 @ rdx_v33+v677 @ rax_v66]");
						object obj7 = -1;
						if (!flag4)
						{
							object obj8 = obj7 - 1;
							if (!flag4)
							{
								object obj9 = obj8 - 1;
								if (!flag4)
								{
									if ((nint)obj9 != 1)
									{
										break;
									}
									object obj10 = obj4 & 8;
									bool flag5 = obj10 == null;
									flag6 = !flag5;
									flag = true;
								}
								else
								{
									object obj11 = obj4 & 4;
									bool flag7 = obj11 == null;
									flag6 = !flag7;
									flag = true;
								}
							}
							else
							{
								object obj12 = obj4 & 2;
								bool flag8 = obj12 == null;
								flag6 = !flag8;
								flag = true;
							}
							goto IL_0588;
						}
					}
				}
				flag6 = false;
				goto IL_0588;
				IL_0588:
				bool flag9 = !flag6;
				inputActionState2 = a_context.m_State;
				flag3 = flag;
				inputActionState = a_context.m_State;
				if (flag9)
				{
					continue;
				}
				goto IL_03c6;
				IL_03c6:
				PlayerWrapperModule_Local playerWrapperModule_Local = null;
				PlayerWrapperModule_Local playerWrapperModule_Local2 = null;
				throw new NullReferenceException();
			}
			ArgumentOutOfRangeException ex2 = new ArgumentOutOfRangeException();
			throw ex2;
		}
		Exception guidParseException = result.GetGuidParseException();
		throw guidParseException;
	}

	public unsafe int GetActiveBindCountForControl(InputControl a_contextControl)
	{
		//IL_000e: Expected Obj, but got Ref
		//IL_003b: Expected Obj, but got I
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Expected Obj, but got Unknown
		//IL_010e: Expected Obj, but got I
		//IL_011a: Expected Obj, but got Ref
		//IL_0133: Expected VT, but got Obj
		//IL_03cb: Expected VT, but got Obj
		//IL_0186: Expected VT, but got Obj
		//IL_01b4: Expected Obj, but got I
		//IL_020f: Expected Obj, but got I4
		//IL_0229: Expected Obj, but got I4
		//IL_0261: Expected VT, but got Ref
		//IL_02f0: Expected Obj, but got Ref
		Guid guid = default;
		ReadOnlyArray<InputActionMap> actionMaps = ((InputActionAsset)(&guid)).actionMaps;
		Guid guid2 = (Guid)actionMaps;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v97 @ rax_v24 (UnityEngine.InputSystem.Utilities.ReadOnlyArray`1<UnityEngine.InputSystem.InputActionMap>)+8]");
		object obj = -1;
		int num = 0;
		object value = null;
		object obj2 = obj;
		object obj4 = default;
		PlayerInputActions playerInputActions = default;
		ref List<CallbackDetails> reference = default;
		while (true)
		{
			object obj3 = obj2 - obj4;
			bool flag = obj3 == null;
			bool flag2 = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj2) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj4);
			object obj5 = obj2;
			if (!flag2)
			{
				obj5 = obj2 + 1;
				object obj6 = obj5 - obj4;
				flag = obj6 == null;
				obj2 = obj5;
			}
			if (flag)
			{
				break;
			}
			bool flag3 = playerInputActions == null;
			InputActionMap inputActionMap = (InputActionMap)(object)playerInputActions;
			if (!flag3)
			{
				object obj7 = obj5;
				Dictionary<Guid, List<CallbackDetails>> callbacks = playerInputActions.m_callbacks;
				bool flag4 = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj7) >= System.Runtime.CompilerServices.Unsafe.As<Dictionary<Guid, List<CallbackDetails>>, UIntPtr>(ref callbacks);
				if (!flag4)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v130 @ stack_-80_v11 (Core.Input.Wrapper.PlayerInputActions)+20+v157 @ rax_v32*8]");
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v130 @ stack_-80_v11 (Core.Input.Wrapper.PlayerInputActions)+20+v157 @ rax_v32*8]");
						IEnumerator<InputAction> enumerator = ((InputActionMap)0).GetEnumerator();
						object obj8 = (object)(&(ref reference));
						while (true)
						{
							bool flag6;
							bool flag7;
							if (System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference) != null)
							{
								if (!((Dictionary<Guid, List<CallbackDetails>>)null).TryGetValue((Guid)typeof(IEnumerator), out reference))
								{
									break;
								}
								bool flag5 = System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference) == null;
								inputActionMap = null;
								if (!flag5)
								{
									flag6 = ((Dictionary<Guid, List<CallbackDetails>>)null).TryGetValue((Guid)typeof(IEnumerator), out reference);
									if (flag6)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v537 @ rax_v39 (System.Boolean)+28]");
										object obj9 = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v537 @ rax_v39 (System.Boolean)+28]");
										if ((nint)0 != 0)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v906 @ rax_v40+10]");
											flag4 = (nint)0 > (nint)0;
											flag7 = flag4;
											if (flag4)
											{
												goto IL_021c;
											}
										}
										((InputAction)flag6).GenerateId();
										flag7 = flag4;
										goto IL_021c;
									}
									throw new NullReferenceException();
								}
								throw new NullReferenceException();
							}
							throw new NullReferenceException();
							IL_021c:
							guid = new Guid(((InputAction)flag6).m_Id);
							if (m_callbacks != null)
							{
								bool flag8 = ((Dictionary<Guid, object>)(object)m_callbacks).TryGetValue((Guid)(&guid), out value);
								bool flag9 = !flag8;
								inputActionMap = (InputActionMap)(object)m_callbacks;
								flag4 = flag7;
								if (flag9)
								{
									continue;
								}
								if (value != null)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v103 @ stack_-C0_v11 (System.Object)+18]");
									bool flag10 = (nint)0 == 0;
									inputActionMap = (InputActionMap)(object)m_callbacks;
									flag4 = flag7;
									if (flag10)
									{
										continue;
									}
									ReadOnlyArray<InputControl> controls = ((InputAction)(&guid2)).controls;
									IEnumerable<object> enumerable = (ReadOnlyArray<InputControl>)guid;
									bool flag11 = Enumerable.Contains(enumerable, a_contextControl);
									bool flag12 = !flag11;
									guid = (Guid)controls;
									inputActionMap = (InputActionMap)enumerable;
									flag4 = flag7;
									if (!flag12)
									{
										if (value == null)
										{
											throw new NullReferenceException();
										}
										int num2 = num;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v103 @ stack_-C0_v11 (System.Object)+18]");
										num = (int)((nint)num2 + (nint)0);
										guid = (Guid)controls;
										inputActionMap = (InputActionMap)enumerable;
										flag4 = flag7;
									}
									continue;
								}
								throw new NullReferenceException();
							}
							throw new NullReferenceException();
						}
						if (obj8 != null)
						{
							bool flag13 = ((Dictionary<Guid, List<CallbackDetails>>)null).TryGetValue((Guid)typeof(IDisposable), out *(List<CallbackDetails>*)obj8);
						}
						continue;
					}
					throw new NullReferenceException();
				}
				throw new IndexOutOfRangeException();
			}
			throw new NullReferenceException();
		}
		return num;
	}

	public unsafe InputAction GetAction(InputAction a_action)
	{
		//IL_0217: Expected VT, but got Ref
		//IL_01ba: Expected VT, but got Ref
		PlayerWrapper_Local localSource = LocalSource;
		if ((object)localSource != null)
		{
			PlayerInput playerInput = localSource.<PlayerInput>k__BackingField;
			if ((object)localSource.<PlayerInput>k__BackingField != null)
			{
				if (!playerInput.m_ActionsInitialized)
				{
					GameObject gameObject = localSource.<PlayerInput>k__BackingField.gameObject;
					if ((object)gameObject == null)
					{
						goto IL_01c3;
					}
					if (gameObject.activeInHierarchy)
					{
						localSource.<PlayerInput>k__BackingField.InitializeActions();
					}
				}
				if (a_action != null)
				{
					string id = a_action.m_Id;
					if (a_action.m_Id == null || id._stringLength <= 0)
					{
						a_action.GenerateId();
					}
					if (a_action.m_Id == null)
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
		goto IL_01c3;
		IL_01c3:
		throw new NullReferenceException();
	}

	public unsafe bool AddEventListener(InputAction a_action, InputDelegate a_callback, EEventType a_typeFlags = EEventType.ANY, bool a_enableIfRequired = false)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_0898: Expected I, but got Obj
		//IL_08de: Unknown result type (might be due to invalid IL or missing references)
		//IL_08e3: Expected Obj, but got Unknown
		//IL_0904: Expected VT, but got Ref
		//IL_0924: Expected Obj, but got I
		//IL_0977: Expected VT, but got Ref
		//IL_0980: Expected Ref, but got VT
		//IL_00f4: Expected VT, but got Ref
		//IL_0104: Expected Obj, but got I
		//IL_015f: Expected Obj, but got I
		//IL_09e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_09e8: Expected Obj, but got Unknown
		//IL_0a0f: Expected VT, but got Ref
		//IL_0a29: Expected Obj, but got I
		//IL_0380: Expected I, but got Obj
		//IL_0a7c: Expected VT, but got Ref
		//IL_0a85: Expected Ref, but got VT
		//IL_0ab4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ab9: Expected Obj, but got Unknown
		//IL_0ae0: Expected VT, but got Ref
		//IL_0afd: Expected Obj, but got I
		//IL_0b50: Expected VT, but got Ref
		//IL_0b59: Expected Ref, but got VT
		//IL_02e9: Expected VT, but got Ref
		//IL_03d3: Expected VT, but got Ref
		//IL_0b8c: Expected VT, but got I4
		//IL_0b8c: Expected Obj, but got I
		//IL_0b9e: Expected Obj, but got Ref
		//IL_042f: Expected Obj, but got I
		//IL_0470: Expected Obj, but got I
		//IL_047e: Expected VT, but got Ref
		//IL_04a0: Expected Obj, but got I
		//IL_0be3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0be8: Expected Obj, but got Unknown
		//IL_0c0f: Expected VT, but got Ref
		//IL_0c29: Expected Obj, but got I
		//IL_0c73: Expected VT, but got Ref
		//IL_0c7c: Expected Ref, but got VT
		//IL_0694: Expected Obj, but got I
		//IL_06a2: Expected VT, but got Ref
		//IL_07be: Expected Obj, but got I4
		//IL_0790: Expected Obj, but got I4
		//IL_07a0: Expected Obj, but got I
		//IL_07b0: Expected Obj, but got I
		object obj2 = default;
		object obj = (object)(&obj2);
		nint num = (nint)m_callbacks;
		bool flag = a_action == null;
		EEventType eEventType = a_typeFlags;
		if (!flag)
		{
			string id = a_action.m_Id;
			if (a_action.m_Id == null || id._stringLength <= 0)
			{
				a_action.GenerateId();
			}
			string id2 = a_action.m_Id;
			if (a_action.m_Id == null)
			{
				ArgumentNullException ex = new ArgumentNullException("g");
				ex..ctor("g");
				throw ex;
			}
			_ = 0;
			_ = 1;
			_ = 0;
			_ = 0;
			_ = 0;
			object obj3 = a_action.m_Id + 20;
			ref Guid.GuidResult result = ref System.Runtime.CompilerServices.Unsafe.As<object, Guid.GuidResult>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 57));
			ReadOnlySpan<char> guidString = (ReadOnlySpan<char>)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 73));
			_ = id2._stringLength;
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-59]");
			object obj4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-59]");
			_ = 0;
			bool flag2 = Guid.TryParseGuid(guidString, Guid.GuidStyles.Any, ref result);
			bool flag3 = !flag2;
			eEventType = EEventType.ANY;
			if (flag3)
			{
				Guid.GuidResult guidResult = (Guid.GuidResult)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 57));
				Exception guidParseException = ((Guid.GuidResult*)guidResult)->GetGuidParseException();
				throw guidParseException;
			}
			bool flag4 = m_callbacks == null;
			eEventType = EEventType.ANY;
			if (!flag4)
			{
				Guid key = (Guid)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 73));
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-39]");
				obj4 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-39]");
				_ = 0;
				int num2 = ((Dictionary<Guid, object>)(object)m_callbacks).FindEntry(key);
				if (num2 < 0)
				{
					_ = 0;
				}
				else
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v47 @ rsi_v1 (Il2CppMethodInfo)+18]");
					object obj5 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v47 @ rsi_v1 (Il2CppMethodInfo)+18]");
					bool flag5 = (nint)0 == 0;
					eEventType = EEventType.ANY;
					if (flag5)
					{
						goto IL_07e8;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v138 @ rcx_v94+18]");
					bool flag6 = (nint)num2 >= (nint)0;
					eEventType = EEventType.ANY;
					if (flag6)
					{
						throw new IndexOutOfRangeException();
					}
					int num3 = num2 << 5;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v674 @ rax_v128 (System.Int32)+38+v138 @ rcx_v94]");
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v674 @ rax_v128 (System.Int32)+38+v138 @ rcx_v94]");
					if ((nint)0 != 0)
					{
						goto IL_030a;
					}
				}
				string id3 = a_action.m_Id;
				if (a_action.m_Id == null || id3._stringLength <= 0)
				{
					a_action.GenerateId();
				}
				string id4 = a_action.m_Id;
				bool flag7 = a_action.m_Id == null;
				eEventType = EEventType.ANY;
				if (flag7)
				{
					ArgumentNullException ex2 = new ArgumentNullException("g");
					ex2..ctor("g");
					throw ex2;
				}
				_ = 0;
				_ = 1;
				_ = 0;
				_ = 0;
				_ = 0;
				object obj6 = a_action.m_Id + 20;
				_ = 0;
				ref Guid.GuidResult result2 = ref System.Runtime.CompilerServices.Unsafe.As<object, Guid.GuidResult>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 57));
				ReadOnlySpan<char> guidString2 = (ReadOnlySpan<char>)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 73));
				_ = id4._stringLength;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-59]");
				obj4 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-59]");
				_ = 0;
				bool flag8 = Guid.TryParseGuid(guidString2, Guid.GuidStyles.Any, ref result2);
				bool flag9 = !flag8;
				eEventType = EEventType.ANY;
				if (flag9)
				{
					Guid.GuidResult guidResult2 = (Guid.GuidResult)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 57));
					Exception guidParseException2 = ((Guid.GuidResult*)guidResult2)->GetGuidParseException();
					throw guidParseException2;
				}
				List<CallbackDetails> value = new List<CallbackDetails>();
				bool flag10 = m_callbacks == null;
				eEventType = EEventType.ANY;
				if (!flag10)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-39]");
					_ = 0;
					Guid key2 = (Guid)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 73));
					bool flag11 = ((Dictionary<Guid, object>)(object)m_callbacks).TryInsert(key2, (object)value, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
					goto IL_030a;
				}
			}
		}
		goto IL_07e8;
		IL_07da:
		return false;
		IL_0c8a:
		object obj7;
		InputAction inputAction;
		if (obj7 == null)
		{
			inputAction.Enable();
			return true;
		}
		goto IL_07da;
		IL_030a:
		string id5 = a_action.m_Id;
		Dictionary<Guid, object> callbacks = (Dictionary<Guid, object>)(object)m_callbacks;
		if (a_action.m_Id == null || id5._stringLength <= 0)
		{
			a_action.GenerateId();
		}
		nint num4 = (nint)a_action.m_Id;
		if (a_action.m_Id != null)
		{
			_ = 0;
			_ = 1;
			_ = 0;
			_ = 0;
			_ = 0;
			object obj8 = a_action.m_Id + 20;
			_ = 0;
			ref Guid.GuidResult result3 = ref System.Runtime.CompilerServices.Unsafe.As<object, Guid.GuidResult>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 57));
			ReadOnlySpan<char> guidString3 = (ReadOnlySpan<char>)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 73));
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v749 @ rsi_v16 (Il2CppMethodInfo)+10]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-49]");
			object obj4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-49]");
			_ = 0;
			bool flag12 = Guid.TryParseGuid(guidString3, Guid.GuidStyles.Any, ref result3);
			bool flag13 = !flag12;
			eEventType = EEventType.ANY;
			if (!flag13)
			{
				Guid key3 = (Guid)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 73));
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-39]");
				_ = 0;
				int num5 = ((Dictionary<Guid, object>)(object)m_callbacks).FindEntry(key3);
				bool flag14 = num5 < 0;
				eEventType = EEventType.ANY;
				nint num6 = 0;
				if (!flag14)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v110 @ rdi_v16 (System.Collections.Generic.Dictionary`2<System.Guid, System.Object>)+18]");
					object obj9 = 0;
					int num7 = num5 << 5;
					_ = 0;
					eEventType = EEventType.ANY;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-59]");
					obj4 = 0;
					CallbackDetails item = (CallbackDetails)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 73));
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-59]");
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1173 @ rax_v78 (System.Int32)+38+v1094 @ rcx_v65]");
					((List<CallbackDetails>)0).Add(item);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+77]");
					if ((nint)0 == 0)
					{
						goto IL_07da;
					}
					PlayerWrapper_Local localSource = LocalSource;
					if ((object)localSource != null)
					{
						PlayerInput playerInput = localSource.<PlayerInput>k__BackingField;
						if ((object)localSource.<PlayerInput>k__BackingField != null)
						{
							if (!playerInput.m_ActionsInitialized)
							{
								GameObject gameObject = localSource.<PlayerInput>k__BackingField.gameObject;
								if ((object)gameObject == null)
								{
									goto IL_07e8;
								}
								if (gameObject.activeInHierarchy)
								{
									localSource.<PlayerInput>k__BackingField.InitializeActions();
								}
							}
							string id6 = a_action.m_Id;
							if (a_action.m_Id == null || id6._stringLength <= 0)
							{
								a_action.GenerateId();
							}
							string id7 = a_action.m_Id;
							if (a_action.m_Id == null)
							{
								ArgumentNullException ex3 = new ArgumentNullException("g");
								ex3..ctor("g");
								throw ex3;
							}
							_ = 0;
							_ = 1;
							_ = 0;
							_ = 0;
							_ = 0;
							object obj10 = a_action.m_Id + 20;
							_ = 0;
							ref Guid.GuidResult result4 = ref System.Runtime.CompilerServices.Unsafe.As<object, Guid.GuidResult>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 57));
							ReadOnlySpan<char> guidString4 = (ReadOnlySpan<char>)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 73));
							_ = id7._stringLength;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-49]");
							obj4 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-49]");
							_ = 0;
							if (!Guid.TryParseGuid(guidString4, Guid.GuidStyles.Any, ref result4))
							{
								Guid.GuidResult guidResult3 = (Guid.GuidResult)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 57));
								Exception guidParseException3 = ((Guid.GuidResult*)guidResult3)->GetGuidParseException();
								throw guidParseException3;
							}
							bool flag15 = (object)playerInput.m_Actions == null;
							eEventType = EEventType.ANY;
							if (!flag15)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-39]");
								obj4 = 0;
								Guid guid = (Guid)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 73));
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-39]");
								_ = 0;
								inputAction = playerInput.m_Actions.FindAction(guid);
								bool flag16 = inputAction == null;
								eEventType = EEventType.ANY;
								if (!flag16)
								{
									if (inputAction.m_ActionIndexInState == -1)
									{
										obj7 = 0;
										goto IL_0c8a;
									}
									InputActionMap actionMap = inputAction.m_ActionMap;
									bool flag17 = inputAction.m_ActionMap == null;
									eEventType = EEventType.ANY;
									if (!flag17)
									{
										UnityEngine.InputSystem.InputActionState state = actionMap.m_State;
										bool flag18 = actionMap.m_State == null;
										eEventType = EEventType.ANY;
										if (!flag18)
										{
											object obj11 = inputAction.m_ActionIndexInState * 68;
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v121 @ rdx_v52 (UnityEngine.InputSystem.InputActionState)+60]");
											object obj12 = 0;
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1483 @ rcx_v77+v1482 @ rax_v100]");
											obj7 = 0;
											goto IL_0c8a;
										}
									}
								}
							}
						}
					}
					goto IL_07e8;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-39]");
				_ = 0;
				int num8 = ((Dictionary<Guid, List<CallbackDetails>>)0).FindEntry((Guid)14);
				object obj13 = (object)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 73));
				Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_value_box\"");
				object key4 = default;
				System.ThrowHelper.ThrowKeyNotFoundException(key4);
				throw new IndexOutOfRangeException();
			}
			Guid.GuidResult guidResult4 = (Guid.GuidResult)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 57));
			Exception guidParseException4 = ((Guid.GuidResult*)guidResult4)->GetGuidParseException();
			throw guidParseException4;
		}
		ArgumentNullException ex4 = new ArgumentNullException("g");
		ex4..ctor("g");
		throw ex4;
		IL_07e8:
		throw new NullReferenceException();
	}

	public unsafe void RemoveEventListener(InputAction a_action, InputDelegate a_callback, EEventType a_typeFlags = EEventType.ANY, bool a_disableIfEmpty = false)
	{
		//IL_07cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_07d1: Expected Obj, but got Unknown
		//IL_07e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_07ea: Expected Ref, but got Unknown
		//IL_07f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_07f8: Expected VT, but got Unknown
		//IL_0847: Unknown result type (might be due to invalid IL or missing references)
		//IL_084c: Expected VT, but got Unknown
		//IL_0855: Expected Ref, but got VT
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Expected VT, but got Unknown
		//IL_0120: Expected Obj, but got I
		//IL_0143: Expected Obj, but got I
		//IL_0171: Expected VT, but got I
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Expected Obj, but got Unknown
		//IL_01ab: Expected Obj, but got I
		//IL_01c0: Invalid comparison between VT and I
		//IL_0a36: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a3b: Expected VT, but got Unknown
		//IL_0a44: Expected Ref, but got VT
		//IL_01e7: Expected Obj, but got I
		//IL_01fc: Expected Obj, but got I
		//IL_08f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_08f9: Expected Obj, but got Unknown
		//IL_090d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0912: Expected Ref, but got Unknown
		//IL_091b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0920: Expected VT, but got Unknown
		//IL_089f: Unknown result type (might be due to invalid IL or missing references)
		//IL_08a4: Expected Obj, but got Unknown
		//IL_08ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_08b2: Expected VT, but got Unknown
		//IL_08bd: Expected Obj, but got I4
		//IL_096f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0974: Expected VT, but got Unknown
		//IL_097d: Expected Ref, but got VT
		//IL_0332: Invalid comparison between VT and I
		//IL_04d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04de: Expected VT, but got Unknown
		//IL_027f: Expected Obj, but got I
		//IL_02a8: Expected VT, but got Obj
		//IL_0359: Expected Obj, but got I
		//IL_0373: Expected Obj, but got I
		//IL_02ce: Expected VT, but got Obj
		//IL_0536: Expected I, but got Obj
		//IL_053e: Expected I, but got Obj
		//IL_054e: Expected Obj, but got I
		//IL_03e2: Expected Obj, but got I
		//IL_058a: Expected Obj, but got I
		//IL_05c7: Expected Obj, but got I
		//IL_09bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_09c0: Expected Obj, but got Unknown
		//IL_09d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_09d9: Expected Ref, but got Unknown
		//IL_09e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_09e7: Expected VT, but got Unknown
		//IL_06f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_06f9: Expected VT, but got Unknown
		//IL_071b: Expected Obj, but got I
		if (GameManager.<IsQuitting>k__BackingField)
		{
			return;
		}
		Dictionary<Guid, object> callbacks = (Dictionary<Guid, object>)(object)m_callbacks;
		string id = a_action.m_Id;
		if (a_action.m_Id == null || id._stringLength <= 0)
		{
			a_action.GenerateId();
		}
		string id2 = a_action.m_Id;
		object obj2 = default;
		if (a_action.m_Id != null)
		{
			_ = 0;
			_ = 1;
			_ = 0;
			_ = 0;
			_ = 0;
			object obj = a_action.m_Id + 20;
			_ = 0;
			ref Guid.GuidResult result = ref *(Guid.GuidResult*)(obj2 - 64);
			ReadOnlySpan<char> guidString = (ReadOnlySpan<char>)(obj2 - 80);
			_ = id2._stringLength;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v11 @ rsp-50]");
			_ = 0;
			if (Guid.TryParseGuid(guidString, Guid.GuidStyles.Any, ref result))
			{
				Guid guid = (Guid)(obj2 - 80);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v11 @ rsp-40]");
				_ = 0;
				int num = ((Dictionary<Guid, object>)(object)m_callbacks).FindEntry(guid);
				if (num < 0)
				{
					return;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v85 @ rbx_v2 (System.Collections.Generic.Dictionary`2<System.Guid, System.Object>)+18]");
				object obj3 = 0;
				int num2 = num << 5;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v763 @ rax_v55 (System.Int32)+38+v238 @ rcx_v48]");
				Dictionary<Guid, List<CallbackDetails>> dictionary = (Dictionary<Guid, List<CallbackDetails>>)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v763 @ rax_v55 (System.Int32)+38+v238 @ rcx_v48]");
				_ = 0;
				nint num3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v763 @ rax_v55 (System.Int32)+38+v238 @ rcx_v48]");
				bool flag = (nint)0 < (nint)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v241 @ rcx_v51 (System.Collections.Generic.Dictionary`2<System.Guid, System.Collections.Generic.List`1<Core.Input.Wrapper.PlayerInputActions+CallbackDetails>>)+18]");
				Guid guid2 = (Guid)(-1);
				if (flag)
				{
					goto IL_03f7;
				}
				object obj4 = guid2 + 2;
				object obj5 = obj4 << 4;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v763 @ rax_v55 (System.Int32)+38+v238 @ rcx_v48]");
				Dictionary<Guid, List<CallbackDetails>> dictionary2 = (Dictionary<Guid, List<CallbackDetails>>)0;
				object obj9 = default;
				while (true)
				{
					Guid guid3 = guid2;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v918 @ rcx_v73 (System.Collections.Generic.Dictionary`2<System.Guid, System.Collections.Generic.List`1<Core.Input.Wrapper.PlayerInputActions+CallbackDetails>>)+18]");
					if (guid3 >= (object)0)
					{
						break;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v918 @ rcx_v73 (System.Collections.Generic.Dictionary`2<System.Guid, System.Collections.Generic.List`1<Core.Input.Wrapper.PlayerInputActions+CallbackDetails>>)+10]");
					object obj6 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v191 @ rdi_v20+v224 @ rax_v88]");
					object obj7 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v191 @ rdi_v20+v224 @ rax_v88]");
					bool flag2;
					nint num4;
					Dictionary<Guid, List<CallbackDetails>> dictionary3;
					Guid guid4;
					if ((nint)0 != 0)
					{
						flag2 = (nint)a_callback < 0;
						if (a_callback != null)
						{
							object obj8 = obj7;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1123 @ r8_v28+140]");
							num4 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v1123 @ r8_v28+138] (should have been resolved before IL gen)");
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v11 @ rsp-60]");
							dictionary3 = (Dictionary<Guid, List<CallbackDetails>>)0;
							flag2 = (nint)obj9 < 0;
							bool flag3 = obj9 != null;
							guid4 = (Guid)a_callback;
							if (flag3)
							{
								goto IL_0322;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1123 @ r8_v28+140]");
							num3 = 0;
							guid = (Guid)a_callback;
							dictionary2 = dictionary3;
						}
					}
					else
					{
						flag2 = (nint)a_callback < 0;
						bool flag4 = a_callback != null;
						num4 = num3;
						guid4 = guid;
						dictionary3 = dictionary2;
						if (!flag4)
						{
							goto IL_0322;
						}
					}
					goto IL_0896;
					IL_0322:
					Guid guid5 = guid2;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v240 @ rcx_v74 (System.Collections.Generic.Dictionary`2<System.Guid, System.Collections.Generic.List`1<Core.Input.Wrapper.PlayerInputActions+CallbackDetails>>)+18]");
					if (guid5 >= (object)0)
					{
						break;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v240 @ rcx_v74 (System.Collections.Generic.Dictionary`2<System.Guid, System.Collections.Generic.List`1<Core.Input.Wrapper.PlayerInputActions+CallbackDetails>>)+10]");
					object obj10 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v191 @ rdi_v20+8+v226 @ rax_v91]");
					object obj11 = -(int)a_typeFlags;
					flag2 = (nint)obj11 < 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v191 @ rdi_v20+8+v226 @ rax_v91]");
					bool flag5 = (nint)0 != (int)a_typeFlags;
					num3 = num4;
					guid = guid4;
					dictionary2 = dictionary3;
					if (!flag5)
					{
						int num5 = dictionary3.FindEntry(guid2);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v11 @ rsp-60]");
						dictionary2 = (Dictionary<Guid, List<CallbackDetails>>)0;
						num3 = num4;
						guid = guid2;
					}
					goto IL_0896;
					IL_0896:
					obj5 -= 16;
					guid2 = (Guid)(guid2 - 1);
					object obj12 = !flag2;
					dictionary = dictionary2;
					if (obj12 != null)
					{
						continue;
					}
					goto IL_03f7;
				}
				System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
				goto IL_0a2d;
			}
			Guid.GuidResult guidResult = (Guid.GuidResult)(obj2 - 64);
			Exception guidParseException = ((Guid.GuidResult*)guidResult)->GetGuidParseException();
			throw guidParseException;
		}
		ArgumentNullException ex = new ArgumentNullException("g");
		ex..ctor("g");
		throw ex;
		IL_03f7:
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v241 @ rcx_v51 (System.Collections.Generic.Dictionary`2<System.Guid, System.Collections.Generic.List`1<Core.Input.Wrapper.PlayerInputActions+CallbackDetails>>)+18]");
		if ((nint)0 != 0)
		{
			return;
		}
		string id3 = a_action.m_Id;
		if (a_action.m_Id == null || id3._stringLength <= 0)
		{
			a_action.GenerateId();
		}
		string id4 = a_action.m_Id;
		if (a_action.m_Id != null)
		{
			_ = 0;
			_ = 1;
			_ = 0;
			_ = 0;
			_ = 0;
			object obj13 = a_action.m_Id + 20;
			_ = 0;
			ref Guid.GuidResult result2 = ref *(Guid.GuidResult*)(obj2 - 64);
			ReadOnlySpan<char> guidString2 = (ReadOnlySpan<char>)(obj2 - 80);
			_ = id4._stringLength;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v11 @ rsp-50]");
			_ = 0;
			if (Guid.TryParseGuid(guidString2, Guid.GuidStyles.Any, ref result2))
			{
				Guid key = (Guid)(obj2 - 80);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v11 @ rsp-40]");
				_ = 0;
				bool flag6 = ((Dictionary<Guid, object>)(object)m_callbacks).Remove(key);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v11 @ rsp+40]");
				if ((nint)0 == 0)
				{
					return;
				}
				PlayerWrapperBase playerWrapperBase = ((PlayerWrapperModule)this).<Source>k__BackingField;
				nint num6 = (nint)typeof(PlayerWrapper_Local);
				nint num7 = (nint)playerWrapperBase;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v202 @ rdx_v32 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
				object obj14 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v177 @ r8_v22 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+130]");
				nint num8 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v202 @ rdx_v32 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
				if (num8 >= 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v177 @ r8_v22 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+C8]");
					object obj15 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v230 @ rax_v68+FFFFFFF8+v229 @ rax_v67*8]");
					if (0 == (nint)typeof(PlayerWrapper_Local))
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v212 @ rbx_v24 (Core.Input.Wrapper.PlayerWrapperBase)+E0]");
						Component component = (Component)0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v213 @ rbx_v25 (UnityEngine.Component)+9E]");
						if ((nint)0 == 0)
						{
							GameObject gameObject = component.gameObject;
							if (gameObject.activeInHierarchy)
							{
								((PlayerInput)component).InitializeActions();
							}
						}
						string id5 = a_action.m_Id;
						if (a_action.m_Id == null || id5._stringLength <= 0)
						{
							a_action.GenerateId();
						}
						string id6 = a_action.m_Id;
						if (a_action.m_Id != null)
						{
							_ = 0;
							_ = 1;
							_ = 0;
							_ = 0;
							_ = 0;
							object obj16 = a_action.m_Id + 20;
							_ = 0;
							ref Guid.GuidResult result3 = ref *(Guid.GuidResult*)(obj2 - 64);
							ReadOnlySpan<char> guidString3 = (ReadOnlySpan<char>)(obj2 - 80);
							_ = id6._stringLength;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v11 @ rsp-50]");
							_ = 0;
							if (Guid.TryParseGuid(guidString3, Guid.GuidStyles.Any, ref result3))
							{
								Guid guid6 = (Guid)(obj2 - 80);
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v11 @ rsp-40]");
								_ = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v213 @ rbx_v25 (UnityEngine.Component)+28]");
								InputAction inputAction = ((InputActionAsset)0).FindAction(guid6);
								inputAction.Disable();
								return;
							}
							goto IL_0a2d;
						}
						ArgumentNullException ex2 = new ArgumentNullException("g");
						ex2..ctor("g");
						throw ex2;
					}
				}
				throw new NullReferenceException();
			}
			Guid.GuidResult guidResult2 = (Guid.GuidResult)(obj2 - 64);
			Exception guidParseException2 = ((Guid.GuidResult*)guidResult2)->GetGuidParseException();
			throw guidParseException2;
		}
		ArgumentNullException ex3 = new ArgumentNullException("g");
		ex3..ctor("g");
		throw ex3;
		IL_0a2d:
		Guid.GuidResult guidResult3 = (Guid.GuidResult)(obj2 - 64);
		Exception guidParseException3 = ((Guid.GuidResult*)guidResult3)->GetGuidParseException();
		throw guidParseException3;
	}

	public unsafe void EnableMap(Guid a_id)
	{
		//IL_009e: Expected VT, but got Ref
		//IL_0108: Expected VT, but got I4
		PlayerWrapper_Local localSource = LocalSource;
		PlayerInput playerInput = localSource.<PlayerInput>k__BackingField;
		if (!playerInput.m_ActionsInitialized)
		{
			GameObject gameObject = playerInput.gameObject;
			if (gameObject.activeInHierarchy)
			{
				playerInput.InitializeActions();
			}
		}
		int num = default;
		InputActionMap inputActionMap = playerInput.m_Actions.FindActionMap((Guid)(&num));
		if (inputActionMap != null)
		{
			inputActionMap.Enable();
			return;
		}
		object arg = (Guid)num;
		string message = $"Unable to find action map with id : {arg}";
		Exception ex = new Exception(message);
		throw ex;
	}

	public unsafe void DisableMap(Guid a_id)
	{
		//IL_0117: Expected VT, but got Ref
		//IL_01e4: Expected VT, but got I4
		PlayerWrapper_Local localSource = LocalSource;
		if ((object)localSource != null)
		{
			PlayerInput playerInput = localSource.<PlayerInput>k__BackingField;
			if ((object)localSource.<PlayerInput>k__BackingField != null)
			{
				if (!playerInput.m_ActionsInitialized)
				{
					GameObject gameObject = localSource.<PlayerInput>k__BackingField.gameObject;
					if ((object)gameObject == null)
					{
						goto IL_0199;
					}
					if (gameObject.activeInHierarchy)
					{
						localSource.<PlayerInput>k__BackingField.InitializeActions();
					}
				}
				if ((object)playerInput.m_Actions != null)
				{
					int num = default;
					InputActionMap inputActionMap = playerInput.m_Actions.FindActionMap((Guid)(&num));
					if (inputActionMap == null)
					{
						object arg = (Guid)num;
						string message = $"Unable to find action map with id : {arg}";
						Exception ex = new Exception(message);
						throw ex;
					}
					if (inputActionMap.m_EnabledActionsCount <= 0)
					{
						return;
					}
					if (inputActionMap.m_State != null)
					{
						inputActionMap.m_State.DisableAllActions(inputActionMap);
						return;
					}
				}
			}
		}
		goto IL_0199;
		IL_0199:
		throw new NullReferenceException();
	}

	public PlayerInputActions()
	{
		Dictionary<Guid, List<CallbackDetails>> callbacks = (Dictionary<Guid, List<CallbackDetails>>)(object)new Dictionary<Guid, object>();
		m_callbacks = callbacks;
	}
}
