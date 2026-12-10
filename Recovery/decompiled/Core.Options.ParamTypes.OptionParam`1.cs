using System;
using System.Collections.Generic;
using System.Linq;
using Cpp2ILInjected;
using Steamworks;

namespace Core.Options.ParamTypes;

public abstract class OptionParam<T> : OptionParamBase
{
	[Serializable]
	public class Setting
	{
		public bool HiddenSetting;

		public bool ReadonlySetting;

		public T defaultValue;

		public bool HiddenInUI
		{
			get
			{
				bool hiddenSetting = HiddenSetting;
				bool result = true;
				if (!hiddenSetting)
				{
					result = ReadonlySetting;
				}
				return result;
			}
		}
	}

	[Serializable]
	public abstract class PlatformSettings
	{
		public bool PlatformSpecific;

		public EPlatform[] Platforms;

		public abstract Setting ParamSetting { get; }

		public bool IsMatch()
		{
			if (PlatformSpecific && (!SteamManager.Initialized || !SteamUtils.IsSteamRunningOnSteamDeck() || !Enumerable.Contains((IEnumerable<System.Int32Enum>)(object)Platforms, (System.Int32Enum)6)))
			{
				bool flag = Enumerable.Contains((IEnumerable<System.Int32Enum>)(object)Platforms, (System.Int32Enum)4);
				bool flag2 = Enumerable.Contains((IEnumerable<System.Int32Enum>)(object)Platforms, (System.Int32Enum)3);
				if (!flag2)
				{
					return flag2;
				}
			}
			return true;
		}
	}

	public bool RequiresApply;

	protected abstract Setting DefaultSetting { get; }

	protected abstract PlatformSettings[] PlatformOverrides { get; }

	public abstract T Value { get; set; }

	public virtual void OnValueChanged(T a_newValue)
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Options.ParamTypes.OptionParam`1<T>)+18]");
		GameOptions.TriggerOptionChanged(EOptionsKeys.NONE);
	}

	protected virtual T GetDefault()
	{
		//IL_0005: Expected I, but got Obj
		//IL_01d1: Expected I, but got Obj
		//IL_01e1: Expected Obj, but got I
		//IL_01f1: Expected Obj, but got I
		//IL_0031: Expected I, but got Obj
		//IL_01a7: Expected VT, but got I
		//IL_006a: Expected I, but got Obj
		//IL_0082: Expected Obj, but got I4
		//IL_008b: Expected Obj, but got I4
		//IL_0209: Expected I, but got Obj
		//IL_01b7: Expected Obj, but got I
		//IL_01c7: Expected Obj, but got I
		//IL_0204: Expected VT, but got Obj
		//IL_00d5: Expected I, but got Obj
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Expected Obj, but got Unknown
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Expected Obj, but got Unknown
		//IL_016b: Expected Obj, but got I
		//IL_0175: Expected I, but got Obj
		//IL_0185: Expected Obj, but got I
		//IL_0195: Expected Obj, but got I
		nint num = (nint)this;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v6 @ rdx_v1 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
		object obj = default;
		object obj8;
		object obj9;
		if (obj != null)
		{
			nint num2 = (nint)this;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v28 @ rdx_v9 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v32 @ rax_v13+18]");
			if ((nint)0 != 0)
			{
				nint num3 = (nint)this;
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v214 @ rdx_v11 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
				object obj2 = 32;
				object obj3 = 0;
				object obj6 = default;
				while (true)
				{
					nint num4 = (nint)this;
					object obj4 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v289 @ rax_v16+18]");
					if ((nint)obj4 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v291 @ rdx_v14 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
						object obj5 = obj3;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v179 @ rax_v19+18]");
						if ((nint)obj5 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180226CB0");
							nint num5 = (nint)this;
							if (obj6 == null)
							{
								obj3++;
								obj2 += 8;
								Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v294 @ rcx_v11 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
								continue;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v294 @ rcx_v11 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
							object obj7 = obj3;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v181 @ rax_v21+18]");
							if ((nint)obj7 < 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v181 @ rax_v21+20+v87 @ rdi_v6*8]");
								OptionParam<T> optionParam = (OptionParam<T>)0;
								nint num6 = (nint)this;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v306 @ rdx_v18 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+178]");
								obj8 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v306 @ rdx_v18 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+180]");
								obj9 = 0;
								break;
							}
						}
						IndexOutOfRangeException ex = new IndexOutOfRangeException();
						return (T)ex;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v291 @ rdx_v14 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1D8]");
					obj8 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v291 @ rdx_v14 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E0]");
					obj9 = 0;
					break;
				}
				goto IL_0230;
			}
		}
		nint num7 = (nint)this;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v66 @ rdx_v7 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1D8]");
		obj8 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v66 @ rdx_v7 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E0]");
		obj9 = 0;
		goto IL_0230;
		IL_0230:
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: v209 @ rax_v3 (should have been resolved before IL gen)");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v182 @ rax_v4+12]");
		return (T)0;
	}

	public override bool IsHiddenInternal()
	{
		//IL_0005: Expected I, but got Obj
		//IL_01ef: Expected I, but got Obj
		//IL_01ff: Expected Obj, but got I
		//IL_020f: Expected Obj, but got I
		//IL_0031: Expected I, but got Obj
		//IL_006a: Expected I, but got Obj
		//IL_0082: Expected Obj, but got I4
		//IL_008b: Expected Obj, but got I4
		//IL_0234: Expected I, but got Obj
		//IL_01d5: Expected Obj, but got I
		//IL_01e5: Expected Obj, but got I
		//IL_022f: Expected I4, but got Obj
		//IL_00d5: Expected I, but got Obj
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Expected Obj, but got Unknown
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Expected Obj, but got Unknown
		//IL_016b: Expected Obj, but got I
		//IL_0175: Expected I, but got Obj
		//IL_0185: Expected Obj, but got I
		//IL_0195: Expected Obj, but got I
		nint num = (nint)this;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v6 @ rdx_v1 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
		object obj = default;
		object obj8;
		object obj9;
		if (obj != null)
		{
			nint num2 = (nint)this;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v28 @ rdx_v9 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v32 @ rax_v14+18]");
			if ((nint)0 != 0)
			{
				nint num3 = (nint)this;
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v214 @ rdx_v11 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
				object obj2 = 32;
				object obj3 = 0;
				object obj6 = default;
				while (true)
				{
					nint num4 = (nint)this;
					object obj4 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v285 @ rax_v17+18]");
					if ((nint)obj4 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v287 @ rdx_v14 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
						object obj5 = obj3;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v179 @ rax_v20+18]");
						if ((nint)obj5 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180226CB0");
							nint num5 = (nint)this;
							if (obj6 == null)
							{
								obj3++;
								obj2 += 8;
								Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v308 @ rcx_v11 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
								continue;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v308 @ rcx_v11 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
							object obj7 = obj3;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v181 @ rax_v22+18]");
							if ((nint)obj7 < 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v181 @ rax_v22+20+v87 @ rdi_v7*8]");
								OptionParam<T> optionParam = (OptionParam<T>)0;
								nint num6 = (nint)this;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v320 @ rdx_v18 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+178]");
								obj8 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v320 @ rdx_v18 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+180]");
								obj9 = 0;
								break;
							}
						}
						IndexOutOfRangeException ex = new IndexOutOfRangeException();
						return (byte)(int)ex != 0;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v287 @ rdx_v14 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1D8]");
					obj8 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v287 @ rdx_v14 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E0]");
					obj9 = 0;
					break;
				}
				goto IL_025b;
			}
		}
		nint num7 = (nint)this;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v66 @ rdx_v7 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1D8]");
		obj8 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v66 @ rdx_v7 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E0]");
		obj9 = 0;
		goto IL_025b;
		IL_025b:
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: v209 @ rax_v3 (should have been resolved before IL gen)");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v182 @ rax_v4+10]");
		if ((nint)0 != 0)
		{
			return true;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v182 @ rax_v4+11]");
		return false;
	}

	public override bool IsReadOnly()
	{
		//IL_0005: Expected I, but got Obj
		//IL_01d1: Expected I, but got Obj
		//IL_01e1: Expected Obj, but got I
		//IL_01f1: Expected Obj, but got I
		//IL_0031: Expected I, but got Obj
		//IL_006a: Expected I, but got Obj
		//IL_0082: Expected Obj, but got I4
		//IL_008b: Expected Obj, but got I4
		//IL_0209: Expected I, but got Obj
		//IL_01b7: Expected Obj, but got I
		//IL_01c7: Expected Obj, but got I
		//IL_0204: Expected I4, but got Obj
		//IL_00d5: Expected I, but got Obj
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Expected Obj, but got Unknown
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Expected Obj, but got Unknown
		//IL_016b: Expected Obj, but got I
		//IL_0175: Expected I, but got Obj
		//IL_0185: Expected Obj, but got I
		//IL_0195: Expected Obj, but got I
		nint num = (nint)this;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v6 @ rdx_v1 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
		object obj = default;
		object obj8;
		object obj9;
		if (obj != null)
		{
			nint num2 = (nint)this;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v28 @ rdx_v9 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v32 @ rax_v13+18]");
			if ((nint)0 != 0)
			{
				nint num3 = (nint)this;
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v214 @ rdx_v11 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
				object obj2 = 32;
				object obj3 = 0;
				object obj6 = default;
				while (true)
				{
					nint num4 = (nint)this;
					object obj4 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v289 @ rax_v16+18]");
					if ((nint)obj4 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v291 @ rdx_v14 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
						object obj5 = obj3;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v179 @ rax_v19+18]");
						if ((nint)obj5 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180226CB0");
							nint num5 = (nint)this;
							if (obj6 == null)
							{
								obj3++;
								obj2 += 8;
								Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v294 @ rcx_v11 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
								continue;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v294 @ rcx_v11 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E8] (should have been resolved before IL gen)");
							object obj7 = obj3;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v181 @ rax_v21+18]");
							if ((nint)obj7 < 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v181 @ rax_v21+20+v87 @ rdi_v6*8]");
								OptionParam<T> optionParam = (OptionParam<T>)0;
								nint num6 = (nint)this;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v306 @ rdx_v18 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+178]");
								obj8 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v306 @ rdx_v18 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+180]");
								obj9 = 0;
								break;
							}
						}
						IndexOutOfRangeException ex = new IndexOutOfRangeException();
						return (byte)(int)ex != 0;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v291 @ rdx_v14 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1D8]");
					obj8 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v291 @ rdx_v14 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E0]");
					obj9 = 0;
					break;
				}
				goto IL_0230;
			}
		}
		nint num7 = (nint)this;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v66 @ rdx_v7 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1D8]");
		obj8 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v66 @ rdx_v7 (Il2CppClass<Core.Options.ParamTypes.OptionParam`1<T>>)+1E0]");
		obj9 = 0;
		goto IL_0230;
		IL_0230:
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: v209 @ rax_v3 (should have been resolved before IL gen)");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v182 @ rax_v4+11]");
		return false;
	}
}
