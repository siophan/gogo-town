using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Options.ParamTypes;
using Cpp2ILInjected;
using UnityEngine;

namespace Core.Options;

public abstract class PlatformOptions
{
	private sealed class <GetParamsOfType>d__30 : IEnumerable<OptionParamBase>, IEnumerable, IEnumerator<OptionParamBase>, IEnumerator, IDisposable
	{
		private int <>1__state;

		private OptionParamBase <>2__current;

		private int <>l__initialThreadId;

		public PlatformOptions <>4__this;

		private OptionParamBase.EControlType type;

		public OptionParamBase.EControlType <>3__type;

		private OptionParamGroup[] <>7__wrap1;

		private int <>7__wrap2;

		private IEnumerator<OptionParamBase> <>7__wrap3;

		OptionParamBase IEnumerator<OptionParamBase>.Current => <>2__current;

		object IEnumerator.Current => <>2__current;

		public <GetParamsOfType>d__30(int <>1__state)
		{
			this.<>1__state = <>1__state;
			int currentManagedThreadId = Environment.CurrentManagedThreadId;
			<>l__initialThreadId = currentManagedThreadId;
		}

		void IDisposable.Dispose()
		{
			if (<>1__state == -3 || <>1__state == 1)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180929260");
			}
		}

		private bool MoveNext()
		{
			//IL_002a: Unknown result type (might be due to invalid IL or missing references)
			//IL_002f: Expected Obj, but got Unknown
			//IL_0397: Expected Obj, but got I
			//IL_0447: Expected Obj, but got I
			//IL_00a1: Expected Obj, but got I
			//IL_00c6: Expected I, but got Obj
			//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ab: Expected Obj, but got Unknown
			//IL_0103: Expected I, but got Obj
			//IL_0244: Expected Obj, but got I
			//IL_025c: Expected I, but got Obj
			//IL_028c: Expected I, but got Obj
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ stack_8_v2+28]");
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ stack_8_v2+10]");
			object obj2 = default;
			object obj;
			if ((nint)0 == 0)
			{
				_ = 4294967295L;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v523 @ rdx_v26 (Il2CppClass<System.Collections.IEnumerator>)+10]");
				_ = 0;
				obj = obj2 + 56;
				_ = 0;
				goto IL_0427;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ stack_8_v2+10]");
			if ((nint)0 == 1)
			{
				object obj3 = obj2;
				goto IL_0410;
			}
			return false;
			IL_0427:
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ stack_8_v2+40]");
			num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ stack_8_v2+38]");
			object obj4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ stack_8_v2+38]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ stack_8_v2+40]");
				nint num2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v317 @ rcx_v4+18]");
				if (num2 < 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ stack_8_v2+40]");
					nint num3 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v317 @ rcx_v4+18]");
					if (num3 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v317 @ rcx_v4+20+v523 @ rdx_v26 (Il2CppClass<System.Collections.IEnumerator>)*8]");
						if ((nint)0 != 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v317 @ rcx_v4+20+v523 @ rdx_v26 (Il2CppClass<System.Collections.IEnumerator>)*8]");
							IEnumerable<OptionParamBase> visibleOptions = ((OptionParamGroup)0).VisibleOptions;
							bool flag = visibleOptions == null;
							num = unchecked((nint)null);
							if (!flag)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
								num = (nint)typeof(IEnumerable<OptionParamBase>);
								object obj3 = obj2;
								goto IL_0410;
							}
							throw new NullReferenceException();
						}
						throw new NullReferenceException();
					}
					throw new IndexOutOfRangeException();
				}
				_ = 0;
				return false;
			}
			throw new NullReferenceException();
			IL_0410:
			_ = 4294967293L;
			object obj5 = obj2;
			object obj6 = default;
			object obj7 = default;
			object obj10 = default;
			object obj8;
			while (true)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v361 @ rax_v26+48]");
				obj = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v361 @ rax_v26+48]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
					if (obj6 != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ stack_8_v2+48]");
						obj = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ stack_8_v2+48]");
						bool flag2 = (nint)0 == 0;
						num = (nint)typeof(IEnumerator);
						if (!flag2)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D280");
							bool flag3 = obj7 == null;
							obj8 = obj7;
							num = (nint)typeof(IEnumerator);
							if (!flag3)
							{
								object obj9 = obj7;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v672 @ rdx_v18+180]");
								num = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v672 @ rdx_v18+178] (should have been resolved before IL gen)");
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ stack_8_v2+30]");
								bool flag4 = obj10 != null;
								obj8 = obj7;
								obj5 = obj2;
								if (!flag4)
								{
									_ = 1;
									return true;
								}
								continue;
							}
							throw new NullReferenceException();
						}
						throw new NullReferenceException();
					}
					break;
				}
				throw new NullReferenceException();
			}
			_ = 4294967295L;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ stack_8_v2+48]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			}
			_ = 0;
			obj = obj2 + 72;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ stack_8_v2+40]");
			_ = (nint)0 + (nint)1;
			obj8 = obj2;
			goto IL_0427;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		private void <>m__Finally1()
		{
			//IL_0031: Expected I4, but got I8
			bool flag = <>7__wrap3 == null;
			<>1__state = -1;
			if (!flag)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			}
		}

		void IEnumerator.Reset()
		{
			NotSupportedException ex = new NotSupportedException();
			throw ex;
		}

		IEnumerator<OptionParamBase> IEnumerable<OptionParamBase>.GetEnumerator()
		{
			<GetParamsOfType>d__30 obj;
			if (<>1__state == -2)
			{
				int currentManagedThreadId = Environment.CurrentManagedThreadId;
				if (<>l__initialThreadId == currentManagedThreadId)
				{
					<>1__state = 0;
					obj = this;
					goto IL_008e;
				}
			}
			<GetParamsOfType>d__30 obj2 = null;
			obj2.<>1__state = 0;
			int currentManagedThreadId2 = Environment.CurrentManagedThreadId;
			obj2.<>l__initialThreadId = currentManagedThreadId2;
			obj2.<>4__this = <>4__this;
			obj = obj2;
			goto IL_008e;
			IL_008e:
			if (obj != null)
			{
				obj.type = <>3__type;
				return obj;
			}
			return (IEnumerator<OptionParamBase>)new NullReferenceException();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			<GetParamsOfType>d__30 obj;
			if (<>1__state == -2)
			{
				int currentManagedThreadId = Environment.CurrentManagedThreadId;
				if (<>l__initialThreadId == currentManagedThreadId)
				{
					<>1__state = 0;
					obj = this;
					goto IL_008e;
				}
			}
			<GetParamsOfType>d__30 obj2 = null;
			obj2.<>1__state = 0;
			int currentManagedThreadId2 = Environment.CurrentManagedThreadId;
			obj2.<>l__initialThreadId = currentManagedThreadId2;
			obj2.<>4__this = <>4__this;
			obj = obj2;
			goto IL_008e;
			IL_008e:
			if (obj != null)
			{
				obj.type = <>3__type;
				return obj;
			}
			return (IEnumerator)new NullReferenceException();
		}
	}

	private static readonly string localeKey = "locale_v2";

	private static readonly string systemLocaleKey = "systemLocaleKey";

	private OptionParamGroup[] m_paramGroups;

	private Dictionary<EOptionsKeys, OptionParamBase> m_keyToParam;

	protected Dictionary<EOptionsKeys, string> m_stringValues;

	protected Dictionary<EOptionsKeys, float> m_floatValues;

	protected Dictionary<EOptionsKeys, int> m_intValues;

	protected Dictionary<EOptionsKeys, string> m_defaultStringValues;

	protected Dictionary<EOptionsKeys, float> m_defaultFloatValues;

	protected Dictionary<EOptionsKeys, int> m_defaultIntValues;

	protected List<EOptionsKeys> m_stringKeys;

	private List<EOptionsKeys> m_changedStringKeys;

	protected List<EOptionsKeys> m_floatKeys;

	private List<EOptionsKeys> m_changedFloatKeys;

	protected List<EOptionsKeys> m_intKeys;

	private List<EOptionsKeys> m_changedIntKeys;

	private Action m_onLoadComplete;

	private Action m_onSaveComplete;

	public OptionParamGroup[] Groups => m_paramGroups;

	public bool HasPendingChanges
	{
		get
		{
			//IL_014f: Expected I4, but got Obj
			//IL_00be: Expected Obj, but got I
			//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d3: Expected Obj, but got Unknown
			List<EOptionsKeys> changedStringKeys = m_changedStringKeys;
			if (m_changedStringKeys != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rax_v2 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+18]");
				if ((nint)0 > (nint)0)
				{
					goto IL_013b;
				}
				List<EOptionsKeys> changedFloatKeys = m_changedFloatKeys;
				if (m_changedFloatKeys != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v55 @ rax_v7 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+18]");
					if ((nint)0 > (nint)0)
					{
						goto IL_013b;
					}
					List<EOptionsKeys> changedIntKeys = m_changedIntKeys;
					if (m_changedIntKeys != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v56 @ rax_v8 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+18]");
						nint num = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v56 @ rax_v8 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+18]");
						object obj = num ^ 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v56 @ rax_v8 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+18]");
						object obj2 = 0 & obj;
						bool flag = (nint)obj2 < 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v56 @ rax_v8 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+18]");
						bool flag2 = (nint)0 < (nint)0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v56 @ rax_v8 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+18]");
						bool flag3 = (nint)0 == 0;
						bool flag4 = flag2 == flag;
						bool flag5 = !flag3;
						return flag5 & flag4;
					}
				}
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
			IL_013b:
			return true;
		}
	}

	private void MarkOptionAsChanged(EOptionsKeys option, string value, bool triggerChangeEvent = false)
	{
		List<System.Int32Enum> changedStringKeys = (List<System.Int32Enum>)(object)m_changedStringKeys;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v38 @ rcx_v2 (System.Collections.Generic.List`1<System.Int32Enum>)+18]");
		if ((nint)0 != 0)
		{
			int num = changedStringKeys.IndexOf((System.Int32Enum)option);
			if (num != -1)
			{
				return;
			}
		}
		int num2 = m_changedStringKeys.IndexOf(option);
		OnOptionChanged(triggerChangeEvent);
	}

	private void MarkOptionAsChanged(EOptionsKeys option, float value, bool triggerChangeEvent = false)
	{
		List<System.Int32Enum> changedFloatKeys = (List<System.Int32Enum>)(object)m_changedFloatKeys;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v38 @ rcx_v2 (System.Collections.Generic.List`1<System.Int32Enum>)+18]");
		if ((nint)0 != 0)
		{
			int num = changedFloatKeys.IndexOf((System.Int32Enum)option);
			if (num != -1)
			{
				return;
			}
		}
		int num2 = m_changedFloatKeys.IndexOf(option);
		OnOptionChanged(triggerChangeEvent);
	}

	private void MarkOptionAsChanged(EOptionsKeys option, int value, bool triggerChangeEvent = false)
	{
		List<System.Int32Enum> changedIntKeys = (List<System.Int32Enum>)(object)m_changedIntKeys;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v38 @ rcx_v2 (System.Collections.Generic.List`1<System.Int32Enum>)+18]");
		if ((nint)0 != 0)
		{
			int num = changedIntKeys.IndexOf((System.Int32Enum)option);
			if (num != -1)
			{
				return;
			}
		}
		int num2 = m_changedIntKeys.IndexOf(option);
		OnOptionChanged(triggerChangeEvent);
	}

	public void OnOptionChanged(bool triggerChangeEvent = false)
	{
		if (triggerChangeEvent)
		{
			TriggerChangeEvent();
		}
		if (GameOptions.OnChanged != null)
		{
			GameOptions.OnChanged.Invoke();
		}
	}

	private unsafe void TriggerChangeEvent()
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Expected Obj, but got Unknown
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Expected VT, but got Unknown
		//IL_004c: Expected native int or pointer, but got VT
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Expected VT, but got Unknown
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Expected Obj, but got Unknown
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Expected VT, but got Unknown
		//IL_0140: Expected native int or pointer, but got VT
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Expected VT, but got Unknown
		//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Expected Obj, but got Unknown
		//IL_021b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0220: Expected VT, but got Unknown
		//IL_0234: Expected native int or pointer, but got VT
		//IL_0247: Unknown result type (might be due to invalid IL or missing references)
		//IL_024c: Expected VT, but got Unknown
		List<EOptionsKeys> changedStringKeys = m_changedStringKeys;
		object obj2 = default;
		object obj = obj2 + 16;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v36 @ rax_v2 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+18]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
		System.ParamsArray paramsArray = (System.ParamsArray)(obj2 - 64);
		_ = 0;
		_ = 0;
		object arg = default;
		System.Runtime.CompilerServices.Unsafe.Write((void*)(nint)paramsArray, new System.ParamsArray(arg));
		System.ParamsArray args = (System.ParamsArray)(obj2 - 32);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v5 @ rsp-40]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v5 @ rsp-30]");
		_ = 0;
		string text = string.FormatHelper((IFormatProvider)null, "{0} changed string keys", args);
		List<EOptionsKeys> changedStringKeys2 = m_changedStringKeys;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v94 @ rax_v10 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+18]");
		if ((nint)0 > (nint)0)
		{
			GameOptions.TriggerOptionsChanged(changedStringKeys2);
			List<EOptionsKeys> changedStringKeys3 = m_changedStringKeys;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v100 @ rcx_v28 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+1C]");
			_ = (nint)0 + (nint)1;
			_ = 0;
		}
		List<EOptionsKeys> changedFloatKeys = m_changedFloatKeys;
		object obj3 = obj2 + 16;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v95 @ rax_v12 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+18]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
		System.ParamsArray paramsArray2 = (System.ParamsArray)(obj2 - 64);
		_ = 0;
		_ = 0;
		object arg2 = default;
		System.Runtime.CompilerServices.Unsafe.Write((void*)(nint)paramsArray2, new System.ParamsArray(arg2));
		System.ParamsArray args2 = (System.ParamsArray)(obj2 - 32);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v5 @ rsp-40]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v5 @ rsp-30]");
		_ = 0;
		string text2 = string.FormatHelper((IFormatProvider)null, "{0} changed float keys", args2);
		List<EOptionsKeys> changedFloatKeys2 = m_changedFloatKeys;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v96 @ rax_v18 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+18]");
		if ((nint)0 > (nint)0)
		{
			GameOptions.TriggerOptionsChanged(changedFloatKeys2);
			List<EOptionsKeys> changedFloatKeys3 = m_changedFloatKeys;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v101 @ rcx_v25 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+1C]");
			_ = (nint)0 + (nint)1;
			_ = 0;
		}
		List<EOptionsKeys> changedIntKeys = m_changedIntKeys;
		object obj4 = obj2 + 16;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v97 @ rax_v20 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+18]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
		System.ParamsArray paramsArray3 = (System.ParamsArray)(obj2 - 64);
		_ = 0;
		_ = 0;
		object arg3 = default;
		System.Runtime.CompilerServices.Unsafe.Write((void*)(nint)paramsArray3, new System.ParamsArray(arg3));
		System.ParamsArray args3 = (System.ParamsArray)(obj2 - 32);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v5 @ rsp-40]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v5 @ rsp-30]");
		_ = 0;
		string text3 = string.FormatHelper((IFormatProvider)null, "{0} changed int keys", args3);
		List<EOptionsKeys> changedIntKeys2 = m_changedIntKeys;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v98 @ rax_v26 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+18]");
		if ((nint)0 > (nint)0)
		{
			GameOptions.TriggerOptionsChanged(changedIntKeys2);
			List<EOptionsKeys> changedIntKeys3 = m_changedIntKeys;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v102 @ rcx_v22 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+1C]");
			_ = (nint)0 + (nint)1;
			_ = 0;
		}
	}

	public void Save(Action a_onSaveCompleteCallback)
	{
		m_onSaveComplete = a_onSaveCompleteCallback;
		TriggerChangeEvent();
		WriteToDisk();
		Action onSaveComplete = m_onSaveComplete;
		if (m_onSaveComplete != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: v88.invoke_impl (System.IntPtr) (should have been resolved before IL gen)");
		}
		m_onSaveComplete = null;
	}

	protected abstract void WriteToDisk();

	public unsafe void Init(OptionsCollection optionsCollection)
	{
		//IL_0065: Expected VT, but got Ref
		//IL_00f9: Expected Obj, but got I4
		//IL_0163: Expected I, but got Obj
		//IL_01a6: Expected Obj, but got Ref
		//IL_04eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f0: Expected Obj, but got Unknown
		//IL_0230: Expected VT, but got I
		//IL_023d: Invalid comparison between VT and I4
		//IL_025a: Unknown result type (might be due to invalid IL or missing references)
		//IL_025f: Expected Obj, but got Unknown
		//IL_03c1: Expected VT, but got I
		//IL_03c1: Expected VT, but got Obj
		//IL_0276: Unknown result type (might be due to invalid IL or missing references)
		//IL_027b: Expected Obj, but got Unknown
		//IL_0354: Expected VT, but got I
		//IL_0354: Expected VT, but got Obj
		//IL_02f0: Expected VT, but got I
		//IL_02f0: Expected VT, but got Obj
		m_paramGroups = optionsCollection.Options;
		if (m_paramGroups == null)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
		object arg = default;
		System.ParamsArray paramsArray = new System.ParamsArray(arg);
		System.ParamsArray paramsArray2 = default;
		string text = string.FormatHelper((IFormatProvider)null, "Found {0} param groups", (System.ParamsArray)(&paramsArray2));
		List<EOptionsKeys> intKeys = m_intKeys;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v136 @ rcx_v10 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+1C]");
		_ = (nint)0 + (nint)1;
		_ = 0;
		List<EOptionsKeys> floatKeys = m_floatKeys;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v137 @ rcx_v11 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+1C]");
		_ = (nint)0 + (nint)1;
		_ = 0;
		List<EOptionsKeys> stringKeys = m_stringKeys;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v138 @ rcx_v12 (System.Collections.Generic.List`1<Core.Options.EOptionsKeys>)+1C]");
		_ = (nint)0 + (nint)1;
		_ = 0;
		OptionParamGroup[] paramGroups = m_paramGroups;
		object obj = 0;
		System.Collections.Generic.InsertionBehavior insertionBehavior = System.Collections.Generic.InsertionBehavior.None;
		object obj3 = default;
		object obj4 = default;
		Dictionary<System.Int32Enum, object> dictionary2 = default;
		while ((nint)obj < paramGroups.Length)
		{
			OptionParamGroup optionParamGroup = paramGroups[obj];
			string text2 = "Loading " + optionParamGroup.Name;
			nint num = (nint)typeof(GameOptions);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v505 @ rcx_v24 (Il2CppClass<Core.Options.GameOptions>)+E4]");
			bool flag = (nint)0 != 0;
			IEnumerable<OptionParamBase> visibleOptions = optionParamGroup.VisibleOptions;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			object obj2 = (object)(&obj3);
			Dictionary<System.Int32Enum, object> dictionary = null;
			while (true)
			{
				if (obj3 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
					if (obj4 == null)
					{
						break;
					}
					bool flag2 = obj3 == null;
					dictionary = null;
					if (!flag2)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D280");
						bool flag3 = dictionary2 == null;
						dictionary = null;
						if (!flag3)
						{
							!1 val = (!1)((Dictionary<TKey, TValue>)(object)dictionary2).get_Item((TKey)0);
							bool flag4 = val == (!1)(object)0;
							if (flag4)
							{
								goto IL_0382;
							}
							object obj5 = val - 1;
							if (!flag4)
							{
								object obj6 = obj5 - 1;
								if (flag4)
								{
									goto IL_0382;
								}
								flag = (nint)obj6 != 1;
								dictionary = dictionary2;
								if (flag)
								{
									continue;
								}
								dictionary = (Dictionary<System.Int32Enum, object>)(object)m_stringKeys;
								if (m_stringKeys == null)
								{
									throw new NullReferenceException();
								}
								Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002C920");
								((Dictionary<TKey, TValue>)(object)dictionary2).set_Item((TKey)this, (TValue)0);
								dictionary = (Dictionary<System.Int32Enum, object>)(object)m_keyToParam;
								if (m_keyToParam == null)
								{
									throw new NullReferenceException();
								}
							}
							else
							{
								if (m_floatKeys == null)
								{
									throw new NullReferenceException();
								}
								Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002C920");
								((Dictionary<TKey, TValue>)(object)dictionary2).set_Item((TKey)this, (TValue)0);
								dictionary = (Dictionary<System.Int32Enum, object>)(object)m_keyToParam;
								if (m_keyToParam == null)
								{
									throw new NullReferenceException();
								}
							}
							goto IL_03eb;
						}
						throw new NullReferenceException();
					}
					throw new NullReferenceException();
				}
				throw new NullReferenceException();
				IL_0382:
				dictionary = (Dictionary<System.Int32Enum, object>)(object)m_intKeys;
				if (m_intKeys != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002C920");
					((Dictionary<TKey, TValue>)(object)dictionary2).set_Item((TKey)this, (TValue)0);
					dictionary = (Dictionary<System.Int32Enum, object>)(object)m_keyToParam;
					if (m_keyToParam != null)
					{
						goto IL_03eb;
					}
					throw new NullReferenceException();
				}
				throw new NullReferenceException();
				IL_03eb:
				Dictionary<System.Int32Enum, object> dictionary3 = dictionary;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v767 @ rax_v42 (System.Collections.Generic.Dictionary`2<System.Int32Enum, System.Object>)+18]");
				bool flag5 = dictionary3.TryInsert((System.Int32Enum)0, (object)dictionary2, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
				insertionBehavior = System.Collections.Generic.InsertionBehavior.OverwriteExisting;
			}
			if (obj2 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			}
			obj++;
		}
	}

	public IEnumerable<OptionParamBase> GetParamsOfType(OptionParamBase.EControlType type)
	{
		//IL_002e: Expected I4, but got I8
		<GetParamsOfType>d__30 obj = null;
		obj.<>1__state = -2;
		int currentManagedThreadId = Environment.CurrentManagedThreadId;
		obj.<>l__initialThreadId = currentManagedThreadId;
		obj.<>4__this = this;
		obj.<>3__type = type;
		return obj;
	}

	public void Load(Action a_loadCompleteCallback)
	{
		//IL_0014: Expected I, but got Obj
		//IL_0024: Expected Obj, but got I
		//IL_0034: Expected Obj, but got I
		m_onLoadComplete = a_loadCompleteCallback;
		nint num = (nint)this;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ rdx_v2 (Il2CppClass<Core.Options.PlatformOptions>)+188]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ rdx_v2 (Il2CppClass<Core.Options.PlatformOptions>)+190]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v55 @ rax_v2 (should have been resolved before IL gen)");
		/*Error: End of method reached without returning.*/;
	}

	protected void OnReadComplete()
	{
		InformParamsOfLoad();
		Action onLoadComplete = m_onLoadComplete;
		if (m_onLoadComplete != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: v5.invoke_impl (System.IntPtr) (should have been resolved before IL gen)");
		}
		m_onLoadComplete = null;
	}

	private unsafe void InformParamsOfLoad()
	{
		//IL_0146: Expected Obj, but got I4
		//IL_0053: Expected Obj, but got Ref
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Expected Obj, but got Unknown
		//IL_00da: Expected I, but got Obj
		OptionParamGroup[] paramGroups = m_paramGroups;
		object obj = 0;
		object obj3 = default;
		object obj4 = default;
		PlatformOptions platformOptions2 = default;
		while ((nint)obj < paramGroups.Length)
		{
			IEnumerable<OptionParamBase> allOptions = paramGroups[obj].AllOptions;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			object obj2 = (object)(&obj3);
			PlatformOptions platformOptions = null;
			while (true)
			{
				if (obj3 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
					if (obj4 == null)
					{
						break;
					}
					bool flag = obj3 == null;
					platformOptions = null;
					if (!flag)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D280");
						bool flag2 = platformOptions2 == null;
						platformOptions = null;
						if (!flag2)
						{
							nint num = (nint)platformOptions2;
							Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v334 @ r8_v12 (Il2CppClass<Core.Options.PlatformOptions>)+198] (should have been resolved before IL gen)");
							continue;
						}
						throw new NullReferenceException();
					}
					throw new NullReferenceException();
				}
				throw new NullReferenceException();
			}
			if (obj2 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			}
			obj++;
		}
	}

	protected abstract void ReadFromDisk();

	public unsafe bool IsReadOnly(EOptionsKeys a_key)
	{
		//IL_0226: Expected Obj, but got I4
		//IL_00b2: Expected Obj, but got Ref
		//IL_027b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0280: Expected Obj, but got Unknown
		OptionParamGroup[] paramGroups = m_paramGroups;
		bool flag = m_paramGroups == null;
		object obj = 0;
		if (!flag)
		{
			object obj3 = default;
			object obj4 = default;
			object obj5 = default;
			bool result = default;
			while (true)
			{
				if ((nint)obj < paramGroups.Length)
				{
					if ((nint)obj < paramGroups.Length)
					{
						if (paramGroups[obj] == null)
						{
							break;
						}
						IEnumerable<OptionParamBase> allOptions = paramGroups[obj].AllOptions;
						if (allOptions == null)
						{
							break;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
						object obj2 = (object)(&obj3);
						OptionParamGroup optionParamGroup = null;
						while (true)
						{
							if (obj3 != null)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
								if (obj4 == null)
								{
									break;
								}
								bool flag2 = obj3 == null;
								optionParamGroup = null;
								if (!flag2)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002D280");
									bool flag3 = obj5 == null;
									optionParamGroup = null;
									if (!flag3)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v273 @ rax_v22+18]");
										bool flag4 = (nint)0 != (nint)a_key;
										optionParamGroup = null;
										if (!flag4)
										{
											object obj6 = obj5;
											Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v387 @ rdx_v13+1C8] (should have been resolved before IL gen)");
											if (obj2 != null)
											{
												Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
											}
											return result;
										}
										continue;
									}
									throw new NullReferenceException();
								}
								throw new NullReferenceException();
							}
							throw new NullReferenceException();
						}
						bool flag5 = obj2 == null;
						PlatformOptions platformOptions = null;
						if (!flag5)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
							platformOptions = null;
						}
						obj++;
						continue;
					}
					throw new IndexOutOfRangeException();
				}
				return false;
			}
		}
		throw new NullReferenceException();
	}

	public bool HasStringOption(EOptionsKeys key)
	{
		//IL_0081: Expected I4, but got Obj
		//IL_0054: Expected Obj, but got I4
		List<System.Int32Enum> stringKeys = (List<System.Int32Enum>)(object)m_stringKeys;
		if (m_stringKeys != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v33 @ rcx_v2 (System.Collections.Generic.List`1<System.Int32Enum>)+18]");
			if ((nint)0 == 0)
			{
				return false;
			}
			int num = ((List<System.Int32Enum>)(object)m_stringKeys).IndexOf((System.Int32Enum)key);
			object obj = num - -1;
			bool flag = obj == null;
			return !flag;
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public unsafe void SetDefault(EOptionsKeys key, string value)
	{
		//IL_0030: Expected I4, but got Obj
		//IL_0054: Expected VT, but got Ref
		object obj = default;
		object arg = (EOptionsKeys)obj;
		System.ParamsArray paramsArray = new System.ParamsArray(arg, value);
		object obj2 = default;
		string text = string.FormatHelper((IFormatProvider)null, "{0} -> {1}", (System.ParamsArray)(&obj2));
		bool flag = ((Dictionary<System.Int32Enum, object>)(object)m_defaultStringValues).TryInsert((System.Int32Enum)key, (object)value, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
	}

	public bool SetInputOption(EOptionsKeys key, int value)
	{
		//IL_0085: Expected I4, but got I8
		//IL_0072: Expected I4, but got Obj
		int option = GetOption(key, -1);
		if (option != value)
		{
			if (m_intValues != null)
			{
				bool flag = ((Dictionary<System.Int32Enum, int>)(object)m_intValues).TryInsert((System.Int32Enum)key, value, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
				MarkOptionAsChanged(key, value);
				return true;
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}
		return false;
	}

	public unsafe bool SetOption(EOptionsKeys key, string value)
	{
		//IL_0244: Expected Obj, but got I
		//IL_0254: Expected Obj, but got I
		//IL_0234: Expected I4, but got Obj
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Expected Ref, but got Unknown
		//IL_008d: Expected I8, but got I4
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Expected Ref, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25100]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v38 @ rax_v2+B8]");
		object defaultValue = 0;
		string option = GetOption(key, (string)defaultValue);
		if ((object)option != value)
		{
			if (option != null)
			{
				if (value == null)
				{
					goto IL_0141;
				}
				if (option._stringLength != value._stringLength)
				{
					goto IL_00db;
				}
				ref byte second = ref *(byte*)(value + 20);
				ulong length = (ulong)(option._stringLength + option._stringLength);
				if (System.SpanHelpers.SequenceEqual(ref *(byte*)(option + 20), ref second, length))
				{
					goto IL_0220;
				}
			}
			if (value != null)
			{
				goto IL_00db;
			}
			goto IL_0141;
		}
		goto IL_0220;
		IL_00db:
		if (value._stringLength <= 0)
		{
			goto IL_0141;
		}
		if (m_stringValues == null)
		{
			goto IL_0226;
		}
		bool flag = ((Dictionary<System.Int32Enum, object>)(object)m_stringValues).TryInsert((System.Int32Enum)key, (object)value, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
		goto IL_0282;
		IL_021a:
		return true;
		IL_0282:
		List<System.Int32Enum> changedStringKeys = (List<System.Int32Enum>)(object)m_changedStringKeys;
		if (m_changedStringKeys != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v280 @ rcx_v7 (System.Collections.Generic.List`1<System.Int32Enum>)+18]");
			if ((nint)0 != 0)
			{
				int num = ((List<System.Int32Enum>)(object)m_changedStringKeys).IndexOf((System.Int32Enum)key);
				if (num != -1)
				{
					goto IL_021a;
				}
			}
			if (m_changedStringKeys != null)
			{
				int num2 = m_changedStringKeys.IndexOf(key);
				OnOptionChanged();
				goto IL_021a;
			}
		}
		goto IL_0226;
		IL_0226:
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
		IL_0220:
		return false;
		IL_0141:
		if (m_stringValues == null)
		{
			goto IL_0226;
		}
		bool flag2 = ((Dictionary<System.Int32Enum, object>)(object)m_stringValues).Remove((System.Int32Enum)key);
		goto IL_0282;
	}

	public void LoadOption(EOptionsKeys a_key, string a_value)
	{
		if (!IsReadOnly(a_key))
		{
			bool flag = ((Dictionary<System.Int32Enum, object>)(object)m_stringValues).TryInsert((System.Int32Enum)a_key, (object)a_value, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
		}
	}

	public unsafe bool TryGetParam<T>(EOptionsKeys key, out T value) where T : OptionParamBase
	{
		//IL_0276: Expected I4, but got Obj
		//IL_008b: Expected Obj, but got I
		//IL_0098: Expected I, but got Obj
		//IL_00a3: Expected Obj, but got I
		//IL_00d3: Expected Obj, but got I
		//IL_0106: Expected Obj, but got I
		//IL_0120: Expected Obj, but got I4
		//IL_01b0: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r9 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		ref T reference = ref *(T*)null;
		object value2;
		object obj;
		if (m_keyToParam != null)
		{
			if (((Dictionary<System.Int32Enum, object>)(object)m_keyToParam).TryGetValue((System.Int32Enum)key, out value2))
			{
				Type type = (Type)0;
				if (value2 != null)
				{
					nint num = (nint)value2;
					bool flag = RuntimeTypeHandle.type_is_assignable_from((Type)0, (Type)value2);
					obj = value2;
					if (flag)
					{
						goto IL_023f;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ r14_v5 (Il2CppClass<System.Object>)+136]");
					object obj2 = (nint)0 & (nint)0x10;
					if (obj2 != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v128 @ rbx_v6 (System.Type)+118]");
						object obj3 = (nint)0 & (nint)0x20;
						bool flag2 = obj3 == null;
						object obj4 = !flag2;
						if (obj4 == null)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v128 @ rbx_v6 (System.Type)+2A]");
							if ((nint)0 != 19)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v128 @ rbx_v6 (System.Type)+2A]");
								if ((nint)0 != 30)
								{
									goto IL_0208;
								}
							}
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v128 @ rbx_v6 (System.Type)+70]");
						if ((nint)0 != 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v128 @ rbx_v6 (System.Type)+70]");
							object obj5 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v374 @ rax_v21+28]");
							if ((nint)0 != 0)
							{
								object obj6 = value2;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v374 @ rax_v21+28]");
								bool flag3 = ((Dictionary<EOptionsKeys, OptionParamBase>)obj6).TryGetValue(EOptionsKeys.NONE, out *(OptionParamBase*)(&value2));
								obj = value2;
								if (flag3)
								{
									goto IL_023f;
								}
							}
						}
						goto IL_0208;
					}
				}
			}
			goto IL_025a;
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
		IL_023f:
		reference = ref *(T*)obj;
		return true;
		IL_0208:
		nint num2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25080]");
		bool flag4 = num2 != 0;
		object obj7 = null;
		if (!flag4)
		{
			obj7 = value2;
		}
		bool flag5 = obj7 == null;
		obj = obj7;
		if (!flag5)
		{
			goto IL_023f;
		}
		goto IL_025a;
		IL_025a:
		return false;
	}

	public unsafe string GetOption(EOptionsKeys key, string defaultValue)
	{
		//IL_0077: Expected I4, but got Obj
		//IL_00a0: Expected VT, but got Ref
		if (m_stringValues != null)
		{
			if (((Dictionary<System.Int32Enum, object>)(object)m_stringValues).TryGetValue((System.Int32Enum)key, out object value))
			{
				return (string)value;
			}
			if (m_defaultStringValues != null)
			{
				if (!((Dictionary<System.Int32Enum, object>)(object)m_defaultStringValues).TryGetValue((System.Int32Enum)key, out object value2))
				{
					object obj = default;
					object arg = (EOptionsKeys)obj;
					System.ParamsArray paramsArray = new System.ParamsArray(arg, defaultValue);
					object obj2 = default;
					string text = string.FormatHelper((IFormatProvider)null, "No String Option with Key {0}, returning {1}", (System.ParamsArray)(&obj2));
					return defaultValue;
				}
				return (string)value2;
			}
		}
		return (string)(object)new NullReferenceException();
	}

	public bool HasFloatOption(EOptionsKeys key)
	{
		//IL_0081: Expected I4, but got Obj
		//IL_0054: Expected Obj, but got I4
		List<System.Int32Enum> floatKeys = (List<System.Int32Enum>)(object)m_floatKeys;
		if (m_floatKeys != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v33 @ rcx_v2 (System.Collections.Generic.List`1<System.Int32Enum>)+18]");
			if ((nint)0 == 0)
			{
				return false;
			}
			int num = ((List<System.Int32Enum>)(object)m_floatKeys).IndexOf((System.Int32Enum)key);
			object obj = num - -1;
			bool flag = obj == null;
			return !flag;
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public unsafe void SetDefault(EOptionsKeys key, float value)
	{
		//IL_0014: Expected VT, but got Ref
		EOptionsKeys eOptionsKeys = default;
		object arg = eOptionsKeys;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
		object arg2 = default;
		System.ParamsArray paramsArray = new System.ParamsArray(arg, arg2);
		object obj = default;
		string text = string.FormatHelper((IFormatProvider)null, "{0} -> {1}", (System.ParamsArray)(&obj));
		bool flag = ((Dictionary<System.Int32Enum, float>)(object)m_defaultFloatValues).TryInsert((System.Int32Enum)key, value, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
	}

	public bool SetOption(EOptionsKeys key, float value)
	{
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Expected Obj, but got Unknown
		//IL_0138: Invalid comparison between F4 and Obj
		//IL_00f9: Expected I4, but got Obj
		float option = GetOption(key, value);
		float num = option - value;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
		object obj = num & 0;
		if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)Mathf.Epsilon) <= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj))
		{
			if (m_floatValues != null)
			{
				bool flag = ((Dictionary<System.Int32Enum, float>)(object)m_floatValues).TryInsert((System.Int32Enum)key, value, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
				List<System.Int32Enum> changedFloatKeys = (List<System.Int32Enum>)(object)m_changedFloatKeys;
				if (m_changedFloatKeys != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v101 @ rcx_v7 (System.Collections.Generic.List`1<System.Int32Enum>)+18]");
					if ((nint)0 != 0)
					{
						int num2 = ((List<System.Int32Enum>)(object)m_changedFloatKeys).IndexOf((System.Int32Enum)key);
						if (num2 != -1)
						{
							goto IL_00df;
						}
					}
					if (m_changedFloatKeys != null)
					{
						int num3 = m_changedFloatKeys.IndexOf(key);
						OnOptionChanged();
						goto IL_00df;
					}
				}
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}
		return false;
		IL_00df:
		return true;
	}

	public void LoadOption(EOptionsKeys a_key, float a_value)
	{
		if (!IsReadOnly(a_key))
		{
			bool flag = ((Dictionary<System.Int32Enum, float>)(object)m_floatValues).TryInsert((System.Int32Enum)a_key, a_value, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
		}
	}

	public float GetRangeOption(EOptionsKeys key, float minValue, float maxValue)
	{
		bool flag = !(minValue > maxValue);
		float num = maxValue;
		if (!flag)
		{
			num = minValue + 1f;
		}
		float option = GetOption(key, 0.5f);
		float num2 = num - minValue;
		float num3 = option * num2;
		return num3 + minValue;
	}

	public unsafe float GetOption(EOptionsKeys key, float defaultValue)
	{
		//IL_0045: Expected Obj, but got I
		//IL_0057: Expected Obj, but got I4
		//IL_0067: Expected F4, but got I
		//IL_0101: Expected VT, but got Ref
		//IL_00bb: Expected Obj, but got I
		Dictionary<EOptionsKeys, float> floatValues = m_floatValues;
		int num = m_floatValues.FindEntry(key);
		if (num >= 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ rbx_v1 (System.Collections.Generic.Dictionary`2<Core.Options.EOptionsKeys, System.Single>)+18]");
			object obj = 0;
		}
		else
		{
			Dictionary<EOptionsKeys, float> defaultFloatValues = m_defaultFloatValues;
			num = m_defaultFloatValues.FindEntry(key);
			if (num < 0)
			{
				EOptionsKeys eOptionsKeys = default;
				object arg = eOptionsKeys;
				Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
				object arg2 = default;
				System.ParamsArray paramsArray = new System.ParamsArray(arg, arg2);
				object obj2 = default;
				string text = string.FormatHelper((IFormatProvider)null, "[FLOAT] No Option with Key {0}, returning {1}", (System.ParamsArray)(&obj2));
				return defaultValue;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v62 @ rbx_v6 (System.Collections.Generic.Dictionary`2<Core.Options.EOptionsKeys, System.Single>)+18]");
			object obj = 0;
		}
		object obj3 = num + num;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v174 @ rcx_v15+2C+v187 @ rax_v19*8]");
		return 0f;
	}

	public bool HasIntOption(EOptionsKeys key)
	{
		//IL_0081: Expected I4, but got Obj
		//IL_0054: Expected Obj, but got I4
		List<System.Int32Enum> intKeys = (List<System.Int32Enum>)(object)m_intKeys;
		if (m_intKeys != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v33 @ rcx_v2 (System.Collections.Generic.List`1<System.Int32Enum>)+18]");
			if ((nint)0 == 0)
			{
				return false;
			}
			int num = ((List<System.Int32Enum>)(object)m_intKeys).IndexOf((System.Int32Enum)key);
			object obj = num - -1;
			bool flag = obj == null;
			return !flag;
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public unsafe void SetDefault(EOptionsKeys key, int value)
	{
		//IL_0014: Expected VT, but got Ref
		EOptionsKeys eOptionsKeys = default;
		object arg = eOptionsKeys;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
		object arg2 = default;
		System.ParamsArray paramsArray = new System.ParamsArray(arg, arg2);
		object obj = default;
		string text = string.FormatHelper((IFormatProvider)null, "{0} -> {1}", (System.ParamsArray)(&obj));
		bool flag = ((Dictionary<System.Int32Enum, int>)(object)m_defaultIntValues).TryInsert((System.Int32Enum)key, value, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
	}

	public void LoadOption(EOptionsKeys a_key, int a_value)
	{
		if (!IsReadOnly(a_key))
		{
			bool flag = ((Dictionary<System.Int32Enum, int>)(object)m_intValues).TryInsert((System.Int32Enum)a_key, a_value, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
		}
	}

	public bool SetOption(EOptionsKeys key, int value)
	{
		//IL_0072: Expected I4, but got Obj
		int option = GetOption(key, value);
		if (option != value)
		{
			if (m_intValues != null)
			{
				bool flag = ((Dictionary<System.Int32Enum, int>)(object)m_intValues).TryInsert((System.Int32Enum)key, value, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
				MarkOptionAsChanged(key, value);
				return true;
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}
		return false;
	}

	public unsafe int GetOption(EOptionsKeys key, int defaultValue)
	{
		//IL_0045: Expected Obj, but got I
		//IL_014f: Expected VT, but got Ref
		//IL_00e2: Expected Obj, but got I
		//IL_0187: Expected I4, but got Obj
		//IL_007e: Expected Obj, but got I4
		Dictionary<EOptionsKeys, int> intValues = m_intValues;
		int num = m_intValues.FindEntry(key);
		if (num >= 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ rbx_v1 (System.Collections.Generic.Dictionary`2<Core.Options.EOptionsKeys, System.Int32>)+18]");
			object obj = 0;
			int num2 = num;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v174 @ rcx_v15+18]");
			if ((nint)num2 < (nint)0)
			{
				goto IL_0071;
			}
		}
		else
		{
			Dictionary<EOptionsKeys, int> defaultIntValues = m_defaultIntValues;
			num = m_defaultIntValues.FindEntry(key);
			if (num < 0)
			{
				EOptionsKeys eOptionsKeys = default;
				object arg = eOptionsKeys;
				Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
				object arg2 = default;
				System.ParamsArray paramsArray = new System.ParamsArray(arg, arg2);
				object obj2 = default;
				string text = string.FormatHelper((IFormatProvider)null, "[INT] No Option with Key {0}, returning {1}", (System.ParamsArray)(&obj2));
				return defaultValue;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v62 @ rbx_v6 (System.Collections.Generic.Dictionary`2<Core.Options.EOptionsKeys, System.Int32>)+18]");
			object obj = 0;
			int num3 = num;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v174 @ rcx_v15+18]");
			if ((nint)num3 < (nint)0)
			{
				goto IL_0071;
			}
		}
		IndexOutOfRangeException ex = new IndexOutOfRangeException();
		return (int)ex;
		IL_0071:
		object obj3 = num + num;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v174 @ rcx_v15+2C+v187 @ rax_v20*8]");
		return 0;
	}

	public bool HasBoolOption(EOptionsKeys key)
	{
		//IL_0081: Expected I4, but got Obj
		//IL_0054: Expected Obj, but got I4
		List<System.Int32Enum> intKeys = (List<System.Int32Enum>)(object)m_intKeys;
		if (m_intKeys != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v33 @ rcx_v2 (System.Collections.Generic.List`1<System.Int32Enum>)+18]");
			if ((nint)0 == 0)
			{
				return false;
			}
			int num = ((List<System.Int32Enum>)(object)m_intKeys).IndexOf((System.Int32Enum)key);
			object obj = num - -1;
			bool flag = obj == null;
			return !flag;
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public bool SetOption(EOptionsKeys key, bool value)
	{
		//IL_003f: Expected I4, but got Obj
		if (this != null)
		{
			return SetOption(key, value ? 1 : 0);
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public bool GetOption(EOptionsKeys key, bool defaultValue)
	{
		//IL_005c: Expected I4, but got Obj
		//IL_003a: Expected Obj, but got I4
		if (this != null)
		{
			int option = GetOption(key, defaultValue ? 1 : 0);
			object obj = option - 1;
			return obj == null;
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public void SetDefault(EOptionsKeys key, bool value)
	{
		SetDefault(key, value ? 1 : 0);
	}

	protected PlatformOptions()
	{
		Dictionary<EOptionsKeys, OptionParamBase> keyToParam = new Dictionary<EOptionsKeys, OptionParamBase>();
		m_keyToParam = keyToParam;
		Dictionary<EOptionsKeys, string> stringValues = new Dictionary<EOptionsKeys, string>();
		m_stringValues = stringValues;
		Dictionary<EOptionsKeys, float> floatValues = new Dictionary<EOptionsKeys, float>();
		m_floatValues = floatValues;
		Dictionary<EOptionsKeys, int> intValues = new Dictionary<EOptionsKeys, int>();
		m_intValues = intValues;
		Dictionary<EOptionsKeys, string> defaultStringValues = new Dictionary<EOptionsKeys, string>();
		m_defaultStringValues = defaultStringValues;
		Dictionary<EOptionsKeys, float> defaultFloatValues = new Dictionary<EOptionsKeys, float>();
		m_defaultFloatValues = defaultFloatValues;
		Dictionary<EOptionsKeys, int> defaultIntValues = new Dictionary<EOptionsKeys, int>();
		m_defaultIntValues = defaultIntValues;
		List<EOptionsKeys> stringKeys = new List<EOptionsKeys>();
		m_stringKeys = stringKeys;
		List<EOptionsKeys> changedStringKeys = new List<EOptionsKeys>();
		m_changedStringKeys = changedStringKeys;
		List<EOptionsKeys> floatKeys = new List<EOptionsKeys>();
		m_floatKeys = floatKeys;
		List<EOptionsKeys> changedFloatKeys = new List<EOptionsKeys>();
		m_changedFloatKeys = changedFloatKeys;
		List<EOptionsKeys> intKeys = new List<EOptionsKeys>();
		m_intKeys = intKeys;
		List<EOptionsKeys> changedIntKeys = new List<EOptionsKeys>();
		m_changedIntKeys = changedIntKeys;
	}
}
