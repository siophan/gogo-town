using System;
using Core.Localization;
using Cpp2ILInjected;
using Steamworks;

namespace Core.Options.ParamTypes;

[Serializable]
public abstract class OptionParamBase
{
	[Serializable]
	public struct ParamCheck
	{
		public EOptionsKeys Key;

		public int Value;
	}

	public enum EControlType
	{
		Bool,
		Slider,
		Enum,
		Rebind,
		Button
	}

	public enum EPlatform
	{
		Playstation,
		Switch,
		Xbox,
		PC,
		AnyConsole,
		Switch2,
		SteamDeck
	}

	public delegate bool BoolDelegate();

	public string StringKey;

	public EOptionsKeys Key;

	public LocalizedString DisplayText;

	public abstract EControlType ControlType { get; }

	public static bool ContainsCurrentPlatform(EPlatform[] a_platformList)
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Expected Obj, but got Unknown
		//IL_0053: Expected Obj, but got I4
		//IL_0142: Expected I4, but got Obj
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Expected Obj, but got Unknown
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Expected Obj, but got Unknown
		if (a_platformList != null && a_platformList.Length != 0)
		{
			object obj = a_platformList + 32;
			object obj2 = 0;
			while (true)
			{
				if ((nint)obj2 < a_platformList.Length)
				{
					if ((nint)obj2 < a_platformList.Length)
					{
						if ((SteamManager.Initialized && SteamUtils.IsSteamRunningOnSteamDeck() && (nint)obj == 6) || (nint)obj == 3)
						{
							break;
						}
						obj2++;
						obj += 4;
						continue;
					}
					IndexOutOfRangeException ex = new IndexOutOfRangeException();
					return (byte)(int)ex != 0;
				}
				return false;
			}
		}
		return true;
	}

	public abstract void StoreDefaultValue(PlatformOptions a_options);

	public abstract void OnLoadComplete(PlatformOptions a_options);

	public abstract bool IsHiddenInternal();

	public bool IsHidden()
	{
		//IL_0005: Expected I, but got Obj
		//IL_0015: Expected Obj, but got I
		//IL_0025: Expected Obj, but got I
		nint num = (nint)this;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v0 @ rdx_v1 (Il2CppClass<Core.Options.ParamTypes.OptionParamBase>)+1A8]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v0 @ rdx_v1 (Il2CppClass<Core.Options.ParamTypes.OptionParamBase>)+1B0]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v2 @ rax_v1 (should have been resolved before IL gen)");
		/*Error: End of method reached without returning.*/;
	}

	public abstract void DrawGUI(BoolDelegate a_joystickTest);

	public abstract bool IsReadOnly();
}
