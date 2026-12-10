using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Debugging;
using Core.UI;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

namespace Core.States;

public class MonoStateMachine : MonoBehaviour
{
	private Transform m_stateContainer;

	private MonoState m_firstState;

	private double m_stateEnterTime;

	private Dictionary<Type, IState> m_states;

	private IState <CurrentState>k__BackingField;

	public Callback<IState> OnStateChanged;

	public IState CurrentState
	{
		get
		{
			return <CurrentState>k__BackingField;
		}
		private set
		{
			<CurrentState>k__BackingField = value;
		}
	}

	public bool ShouldRunUpdate
	{
		get
		{
			if (<CurrentState>k__BackingField == null)
			{
				return false;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			bool result = default;
			return result;
		}
	}

	public void Init()
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Expected Obj, but got Unknown
		//IL_0040: Expected Obj, but got I4
		//IL_004f: Expected Obj, but got I4
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Expected Obj, but got Unknown
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Expected Obj, but got Unknown
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Expected Obj, but got Unknown
		//IL_00be: Expected I, but got Obj
		//IL_014f: Expected Obj, but got I
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Expected Obj, but got Unknown
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Expected Obj, but got Unknown
		//IL_01b2: Expected I, but got Obj
		//IL_01ea: Expected Obj, but got I
		//IL_01f3: Expected Obj, but got I4
		//IL_0264: Expected Obj, but got I
		//IL_026d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0272: Expected Obj, but got Unknown
		//IL_027a: Unknown result type (might be due to invalid IL or missing references)
		//IL_027f: Expected Obj, but got Unknown
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		//IL_0206: Expected Obj, but got Unknown
		m_states.Clear();
		IState[] componentsInChildren = m_stateContainer.GetComponentsInChildren<IState>();
		object obj = componentsInChildren + 32;
		object obj2 = 0;
		nint num = 0;
		object obj3 = 0;
		object obj6 = default;
		while ((nint)obj3 < componentsInChildren.Length)
		{
			object obj4 = obj;
			object obj5 = obj4 + 32;
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
			bool flag = ((Dictionary<object, object>)(object)m_states).TryInsert(obj6, obj4, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
			obj2++;
			obj += 8;
			num = (nint)obj6;
			obj3 = obj2;
		}
		Dictionary<Type, IState>.ValueCollection values = m_states.Values;
		object obj7 = default;
		object obj8 = default;
		object obj10 = default;
		Dictionary<Type, IState> dictionary = default;
		object obj23 = default;
		for (; obj7 != null; Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v853 @ r8_v15] (should have been resolved before IL gen)"))
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v265 @ stack_-38_v11+2C]");
			object obj22;
			if (obj8 == null)
			{
				object obj9 = obj10;
				bool flag2;
				do
				{
					object obj11 = obj9;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v265 @ stack_-38_v11+20]");
					if ((nint)obj11 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v265 @ stack_-38_v11+18]");
						object obj12 = 0;
						obj10 = obj9 + 1;
						object obj13 = obj9 * 2;
						object obj14 = obj9 + obj13;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v386 @ rax_v36+20+v745 @ rdx_v16*8]");
						flag2 = (nint)0 < (nint)0;
						obj9 = obj10;
						continue;
					}
					return;
				}
				while (flag2);
				nint num2 = (nint)dictionary;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v700 @ r10_v12 (Il2CppClass<System.Collections.Generic.Dictionary`2<System.Type, Core.States.IState>>)+12E]");
				if ((nint)0 < (nint)0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v700 @ r10_v12 (Il2CppClass<System.Collections.Generic.Dictionary`2<System.Type, Core.States.IState>>)+B0]");
					object obj15 = 0;
					object obj16 = 0;
					while (true)
					{
						object obj17 = obj16 + obj16;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v789 @ r8_v20+v792 @ rax_v45*8]");
						if (0 == (nint)typeof(IState))
						{
							break;
						}
						obj16++;
						object obj18 = obj16;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v700 @ r10_v12 (Il2CppClass<System.Collections.Generic.Dictionary`2<System.Type, Core.States.IState>>)+12E]");
						if ((nint)obj18 < 0)
						{
							continue;
						}
						goto IL_022a;
					}
					object obj19 = obj16 + obj16;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v789 @ r8_v20+8+v848 @ rcx_v28*8]");
					object obj20 = (nint)0 << 4;
					object obj21 = obj20 + 312;
					obj22 = obj21 + num2;
					continue;
				}
				goto IL_022a;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			Dictionary<Type, IState> dictionary2 = null;
			break;
			IL_022a:
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B7C00");
			obj22 = obj23;
		}
		throw new NullReferenceException();
	}

	public void RunFirstState()
	{
		MonoState firstState = m_firstState;
		if ((object)m_firstState != null && ((UnityEngine.Object)firstState).m_CachedPtr != (IntPtr)0)
		{
			SwitchState(null, m_firstState);
		}
	}

	public bool StateHasBeenActiveSince(double a_contextStartTime)
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"comisd xmm1,qword ptr [rcx+30h]\"");
		object obj = default;
		return obj == null;
	}

	public T GetState<T>() where T : IState
	{
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Expected Obj, but got Unknown
		//IL_02a7: Expected VT, but got Obj
		//IL_00ab: Expected Obj, but got I
		//IL_026f: Expected VT, but got Obj
		//IL_00b8: Expected I, but got Obj
		//IL_00c3: Expected Obj, but got I
		//IL_0103: Expected Obj, but got I
		//IL_02e1: Expected VT, but got Obj
		//IL_0136: Expected Obj, but got I
		//IL_0150: Expected Obj, but got I4
		//IL_01e0: Expected Obj, but got I
		//IL_021e: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ rdx (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
		object obj2 = default;
		object obj = obj2 + 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
		Type type2 = default;
		Type type = type2;
		IState state;
		if (m_states.TryGetValue(type, out var value))
		{
			Type type3 = (Type)0;
			bool flag = value == null;
			state = null;
			if (flag)
			{
				goto IL_0267;
			}
			nint num = (nint)value;
			if (RuntimeTypeHandle.type_is_assignable_from((Type)0, (Type)value))
			{
				goto IL_00e0;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v217 @ rbp_v6 (Il2CppClass<Core.States.IState>)+136]");
			object obj3 = (nint)0 & (nint)0x10;
			if (obj3 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v203 @ rbx_v9 (System.Type)+118]");
				object obj4 = (nint)0 & (nint)0x20;
				bool flag2 = obj4 == null;
				object obj5 = !flag2;
				if (obj5 == null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v203 @ rbx_v9 (System.Type)+2A]");
					if ((nint)0 != 19)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v203 @ rbx_v9 (System.Type)+2A]");
						if ((nint)0 != 30)
						{
							goto IL_0230;
						}
					}
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v203 @ rbx_v9 (System.Type)+70]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v203 @ rbx_v9 (System.Type)+70]");
					object obj6 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v442 @ rax_v23+28]");
					if ((nint)0 != 0)
					{
						IState state2 = value;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v442 @ rax_v23+28]");
						if (((Dictionary<Type, IState>)state2).TryGetValue((Type)0, out value))
						{
							goto IL_00e0;
						}
					}
				}
				goto IL_0230;
			}
			goto IL_02d3;
		}
		string text = type.Name;
		string a_message = "Unable to find state of type " + text;
		Log.Error(a_message);
		return (T)null;
		IL_02d3:
		InvalidCastException ex = new InvalidCastException();
		return (T)ex;
		IL_0230:
		nint num2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25080]");
		bool flag3 = num2 != 0;
		state = null;
		if (!flag3)
		{
			state = value;
		}
		if (state != null)
		{
			goto IL_0267;
		}
		goto IL_02d3;
		IL_00e0:
		state = value;
		goto IL_0267;
		IL_0267:
		return (T)state;
	}

	public void SetState<T>() where T : IState
	{
		//IL_0047: Expected Obj, but got I4
		//IL_0047: Expected Obj, but got I
		//IL_0059: Expected Obj, but got I4
		//IL_0100: Expected I, but got Obj
		//IL_0138: Expected Obj, but got I
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ rdx (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		ref IState value = default;
		bool flag = ((Dictionary<Type, IState>)0).TryGetValue((Type)1, out value);
		object obj = (flag ? 1 : 0) + 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
		Type type = default;
		Type key = type;
		if (!m_states.TryGetValue(key, out var value2))
		{
			throw new NullReferenceException();
		}
		if (<CurrentState>k__BackingField != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180004FE0");
		}
		<CurrentState>k__BackingField = value2;
		if (value2 == null)
		{
			return;
		}
		nint num = (nint)value2;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v371 @ r9_v7 (Il2CppClass<Core.States.IState>)+12E]");
		if ((nint)0 >= (nint)0)
		{
			goto IL_0174;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v371 @ r9_v7 (Il2CppClass<Core.States.IState>)+B0]");
		object obj2 = 0;
		Type type2 = null;
		while (true)
		{
			object obj3 = (object)type2 + (object)type2;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v430 @ r8_v16+v435 @ rax_v33*8]");
			if (0 != (nint)typeof(IState))
			{
				type2 = (Type)(type2 + 1);
				Type type3 = type2;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v371 @ r9_v7 (Il2CppClass<Core.States.IState>)+12E]");
				if ((nint)type3 < 0)
				{
					continue;
				}
				goto IL_0174;
			}
			break;
		}
		goto IL_0183;
		IL_0183:
		if (value2.ShouldRedirectState(<CurrentState>k__BackingField, out var a_redirectedState))
		{
			CurrentState = a_redirectedState;
		}
		double currentTime = InputState.currentTime;
		m_stateEnterTime = currentTime;
		if (<CurrentState>k__BackingField != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180004FE0");
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BCE0");
			UIManager uIManager = default;
			bool flag2 = (object)uIManager == null;
			key = (Type)value2;
			if (!flag2)
			{
				uIManager.OnStateChange(value2);
				if (OnStateChanged != null)
				{
					((Callback<object>)(object)OnStateChanged).Invoke((object)value2);
				}
				return;
			}
		}
		throw new NullReferenceException();
		IL_0174:
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B7C00");
		goto IL_0183;
	}

	public unsafe void SetState<T>(T a_state) where T : IState
	{
		//IL_0008: Expected VT, but got Ref
		//IL_0060: Expected Obj, but got I
		//IL_0198: Expected VT, but got Ref
		//IL_01d9: Expected I, but got VT
		//IL_00b8: Expected VT, but got Ref
		//IL_0221: Expected I, but got VT
		//IL_022a: Expected native int or pointer, but got VT
		//IL_0234: Expected native int or pointer, but got VT
		//IL_0145: Expected VT, but got Ref
		//IL_01f5: Expected I, but got VT
		System.ParamsArray paramsArray2 = default;
		System.ParamsArray paramsArray = (System.ParamsArray)(&paramsArray2);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r8 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		nint num = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ rcx_v2 (Il2CppClass<T>)+FC]");
		object obj = (nint)0 + (nint)15;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ rcx_v2 (Il2CppClass<T>)+FC]");
		T val;
		if ((nint)obj > 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805465D0");
			val = (T)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref paramsArray2, 120));
			nint num2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v105 @ rcx_v3 (Il2CppClass<T>)+28]");
			if ((nint)0 >= (nint)0)
			{
				goto IL_01c6;
			}
		}
		val = a_state;
		goto IL_01c6;
		IL_01c6:
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180578B20");
		IState value = (IState)(object)(IntPtr)paramsArray2;
		bool flag = m_states.ContainsValue(value);
		bool flag2 = !flag;
		T val2 = (T)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref paramsArray2, 120));
		nint num3 = 0;
		if (!flag2)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v154 @ rcx_v8 (Il2CppClass<T>)+28]");
			if ((nint)0 < (nint)0)
			{
				val2 = a_state;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180578B20");
			IState a_new = (IState)(object)(IntPtr)paramsArray2;
			SwitchState(<CurrentState>k__BackingField, a_new);
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v154 @ rcx_v8 (Il2CppClass<T>)+28]");
		if ((nint)0 < (nint)0)
		{
			val2 = a_state;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180578B20");
		object arg = (IntPtr)paramsArray2;
		System.Runtime.CompilerServices.Unsafe.Write(&((System.ParamsArray*)(nint)paramsArray)->_arg0, null);
		System.Runtime.CompilerServices.Unsafe.Write(&((System.ParamsArray*)(nint)paramsArray)->_arg2, null);
		paramsArray2 = new System.ParamsArray(arg);
		System.ParamsArray args = (System.ParamsArray)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref paramsArray2, 32));
		_ = paramsArray._arg0;
		_ = paramsArray._arg2;
		string a_message = string.FormatHelper((IFormatProvider)null, "Attempting to switch to state {0}, but it is not registered on this state machine", args);
		Log.Error(a_message);
	}

	private void CollateStates()
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Expected Obj, but got Unknown
		//IL_0040: Expected Obj, but got I4
		//IL_004f: Expected Obj, but got I4
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Expected Obj, but got Unknown
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Expected Obj, but got Unknown
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Expected Obj, but got Unknown
		//IL_00be: Expected I, but got Obj
		m_states.Clear();
		IState[] componentsInChildren = m_stateContainer.GetComponentsInChildren<IState>();
		object obj = componentsInChildren + 32;
		object obj2 = 0;
		nint num = 0;
		object obj3 = 0;
		object obj6 = default;
		while ((nint)obj3 < componentsInChildren.Length)
		{
			object obj4 = obj;
			object obj5 = obj4 + 32;
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
			bool flag = ((Dictionary<object, object>)(object)m_states).TryInsert(obj6, obj4, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
			obj2++;
			obj += 8;
			num = (nint)obj6;
			obj3 = obj2;
		}
	}

	private void SwitchState(IState a_old, IState a_new)
	{
		//IL_0048: Expected I, but got Obj
		//IL_0080: Expected Obj, but got I
		//IL_0089: Expected Obj, but got I4
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Expected Obj, but got Unknown
		if (a_old != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180004FE0");
		}
		<CurrentState>k__BackingField = a_new;
		if (a_new == null)
		{
			return;
		}
		nint num = (nint)a_new;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v141 @ r9_v4 (Il2CppClass<Core.States.IState>)+12E]");
		if ((nint)0 >= (nint)0)
		{
			goto IL_00c0;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v141 @ r9_v4 (Il2CppClass<Core.States.IState>)+B0]");
		object obj = 0;
		object obj2 = 0;
		while (true)
		{
			object obj3 = obj2 + obj2;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v204 @ r8_v11+v209 @ rax_v19*8]");
			if (0 != (nint)typeof(IState))
			{
				obj2++;
				object obj4 = obj2;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v141 @ r9_v4 (Il2CppClass<Core.States.IState>)+12E]");
				if ((nint)obj4 < 0)
				{
					continue;
				}
				goto IL_00c0;
			}
			break;
		}
		goto IL_00cf;
		IL_00cf:
		if (a_new.ShouldRedirectState(a_old, out var a_redirectedState))
		{
			CurrentState = a_redirectedState;
		}
		double currentTime = InputState.currentTime;
		m_stateEnterTime = currentTime;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180004FE0");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BCE0");
		UIManager uIManager = default;
		uIManager.OnStateChange(a_new);
		if (OnStateChanged != null)
		{
			((Callback<object>)(object)OnStateChanged).Invoke((object)a_new);
		}
		return;
		IL_00c0:
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B7C00");
		goto IL_00cf;
	}

	public void DoUpdate(float a_deltaTime)
	{
		if (<CurrentState>k__BackingField != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180029BF0");
		}
	}

	public MonoStateMachine()
	{
		Dictionary<Type, IState> states = new Dictionary<Type, IState>();
		m_states = states;
		Callback<IState> onStateChanged = null;
		OnStateChanged = onStateChanged;
	}
}
