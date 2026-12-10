using System;
using System.Collections.Generic;
using System.Text;
using Core.Common;
using Core.Debugging;
using Core.Options.OptionTypes;
using Core.Options.ParamTypes;
using Core.Utils;
using Cpp2ILInjected;

namespace Core.Options;

public static class GameOptions
{
	private static Dictionary<EOptionsKeys, List<Action<EOptionsKeys>>> s_callbacks;

	public static StateHandler<bool> Waiting;

	private static PlatformOptions s_options;

	private static bool <Initialised>k__BackingField;

	private static bool <Loaded>k__BackingField;

	public static Callback OnChanged;

	public static Callback<EOptionsKeys> OnAnyValueChanged;

	public static Callback OnInitialised;

	public static Callback OnSaveComplete;

	public static Callback RefreshAllOptions;

	public static PlatformOptions Options
	{
		get
		{
			//IL_0091: Expected I, but got Obj
			//IL_002d: Expected I, but got Obj
			bool flag = s_options != null;
			nint num = (nint)typeof(GameOptions);
			if (!flag)
			{
				Core.Debugging.Log.Error(LogFilters.Options, "Attempting to access options before they are loaded");
				num = (nint)typeof(GameOptions);
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v91 @ rcx_v4 (Il2CppClass<Core.Options.GameOptions>)+E4]");
			if ((nint)0 == 0)
			{
				return s_options;
			}
			return s_options;
		}
	}

	public static bool Initialised
	{
		get
		{
			return <Initialised>k__BackingField;
		}
		private set
		{
			<Initialised>k__BackingField = value;
		}
	}

	public static bool Loaded
	{
		get
		{
			return <Loaded>k__BackingField;
		}
		private set
		{
			<Loaded>k__BackingField = value;
		}
	}

	public static void Init(OptionsCollection a_optionsCollection)
	{
		if (!<Initialised>k__BackingField)
		{
			StateHandler<bool> waiting = new StateHandler<bool>(a_defaultValue: false);
			Waiting = waiting;
			PlatformOptions_PlainText platformOptions_PlainText = (PlatformOptions_PlainText)new PlatformOptions();
			Dictionary<EOptionsKeys, string> parsedData = new Dictionary<EOptionsKeys, string>();
			platformOptions_PlainText.m_parsedData = parsedData;
			StringBuilder builder = new StringBuilder();
			platformOptions_PlainText.m_builder = builder;
			s_options = platformOptions_PlainText;
			s_options.Init(a_optionsCollection);
			<Initialised>k__BackingField = true;
		}
	}

	public unsafe static void AddWait(ref StateHandler.HandleId a_handle)
	{
		//IL_0013: Invalid comparison between VT and I4
		//IL_0038: Expected Ref, but got VT
		if (a_handle <= (object)0)
		{
			StateHandler.HandleId handleId = StateHandler.HandleId.Create();
			ref StateHandler.HandleId reference = ref *(StateHandler.HandleId*)handleId;
		}
		Waiting.Set(a_handle, a_value: true);
	}

	public unsafe static void RemoveWait(ref StateHandler.HandleId a_handle)
	{
		//IL_0013: Invalid comparison between VT and I4
		//IL_0038: Expected Ref, but got VT
		if (a_handle <= (object)0)
		{
			StateHandler.HandleId handleId = StateHandler.HandleId.Create();
			ref StateHandler.HandleId reference = ref *(StateHandler.HandleId*)handleId;
		}
		Waiting.Set(a_handle, a_value: false);
	}

	public static void Load()
	{
		//IL_004e: Expected Obj, but got I4
		//IL_0061: Expected I, but got Obj
		//IL_0071: Expected Obj, but got I
		//IL_0081: Expected Obj, but got I
		while (true)
		{
			<Loaded>k__BackingField = false;
			PlatformOptions options = Options;
			Action onLoadComplete = LoadComplete;
			options.m_onLoadComplete = onLoadComplete;
			object obj = 0;
			nint num = 0;
			nint num2 = (nint)options;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v157 @ rdx_v3 (Il2CppClass<Core.Options.PlatformOptions>)+188]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v157 @ rdx_v3 (Il2CppClass<Core.Options.PlatformOptions>)+190]");
			object obj3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v159 @ rax_v11 (should have been resolved before IL gen)");
		}
	}

	private static void LoadComplete()
	{
		PlatformOptions options = Options;
		options.OnOptionChanged(triggerChangeEvent: true);
		<Loaded>k__BackingField = true;
		if (OnInitialised != null)
		{
			OnInitialised.Invoke();
		}
	}

	public static void Save()
	{
		PlatformOptions options = Options;
		Action onSaveComplete = SaveComplete;
		options.m_onSaveComplete = onSaveComplete;
		options.TriggerChangeEvent();
		options.WriteToDisk();
		Action onSaveComplete2 = options.m_onSaveComplete;
		if (options.m_onSaveComplete != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: v149.invoke_impl (System.IntPtr) (should have been resolved before IL gen)");
		}
		options.m_onSaveComplete = null;
	}

	private static void SaveComplete()
	{
		if (OnSaveComplete != null)
		{
			OnSaveComplete.Invoke();
		}
	}

	public static void RefreshBinds()
	{
		if (RefreshAllOptions != null)
		{
			RefreshAllOptions.Invoke();
		}
	}

	public static void OnValueChanged(OptionParamBase a_optionParam)
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 51 Invalid \"Jump target not found in method: 0x1809238A0\"");
		throw new NullReferenceException();
	}

	private static void TriggerOptionChanged(EOptionsKeys a_key)
	{
		//IL_0042: Expected Obj, but got I4
		if (((Dictionary<System.Int32Enum, object>)(object)s_callbacks).TryGetValue((System.Int32Enum)a_key, out object _))
		{
			List<Action<EOptionsKeys>>.Enumerator enumerator = default;
			while (enumerator.MoveNext())
			{
				object obj = 0;
			}
		}
		if (OnAnyValueChanged != null)
		{
			((Callback<System.Int32Enum>)(object)OnAnyValueChanged).Invoke((System.Int32Enum)a_key);
		}
	}

	public static void TriggerOptionsChanged(List<EOptionsKeys> a_keys)
	{
		//IL_0076: Expected Obj, but got I
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Expected Obj, but got Unknown
		EOptionsKeys eOptionsKeys = EOptionsKeys.NONE;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		while (true)
		{
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v67 @ stack_-28_v3+1C]");
				if (obj2 == null)
				{
					object obj3 = obj4;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v67 @ stack_-28_v3+18]");
					if ((nint)obj3 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v67 @ stack_-28_v3+10]");
						object obj5 = 0;
						obj4++;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v336 @ rdx_v10+20+v401 @ rcx_v13*4]");
						TriggerOptionChanged(EOptionsKeys.NONE);
						continue;
					}
					break;
				}
				break;
			}
			throw new NullReferenceException();
		}
		bool flag = obj == null;
		eOptionsKeys = EOptionsKeys.NONE;
		if (!flag)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v67 @ stack_-28_v3+1C]");
			if (obj2 == null)
			{
				return;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			eOptionsKeys = EOptionsKeys.NONE;
		}
		throw new NullReferenceException();
	}

	public static void TriggerGenericChange()
	{
		if (OnChanged != null)
		{
			OnChanged.Invoke();
		}
	}

	public static void AddEventListener(EOptionsKeys a_key, Action<EOptionsKeys> a_callback)
	{
		//IL_008d: Expected Obj, but got I
		//IL_00e7: Expected Obj, but got I
		if (!((Dictionary<System.Int32Enum, object>)(object)s_callbacks).TryGetValue((System.Int32Enum)a_key, out object _))
		{
			List<Action<EOptionsKeys>> value2 = new List<Action<EOptionsKeys>>();
			bool flag = ((Dictionary<System.Int32Enum, object>)(object)s_callbacks).TryInsert((System.Int32Enum)a_key, (object)value2, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
		}
		object obj = ((Dictionary<System.Int32Enum, object>)(object)s_callbacks).get_Item((System.Int32Enum)a_key);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v100 @ rax_v12 (System.Object)+1C]");
		_ = (nint)0 + (nint)1;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v100 @ rax_v12 (System.Object)+10]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v100 @ rax_v12 (System.Object)+18]");
		nint num = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v106 @ rcx_v8+18]");
		if (num >= 0)
		{
			((List<object>)obj).AddWithResize((object)a_callback);
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v100 @ rax_v12 (System.Object)+18]");
		object obj3 = (nint)0 + (nint)1;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
	}

	public static void RemoveEventListener(EOptionsKeys a_key, Action<EOptionsKeys> a_callback)
	{
		if (((Dictionary<System.Int32Enum, object>)(object)s_callbacks).TryGetValue((System.Int32Enum)a_key, out object _))
		{
			object obj = ((Dictionary<System.Int32Enum, object>)(object)s_callbacks).get_Item((System.Int32Enum)a_key);
			bool flag = ((List<object>)obj).Remove((object)a_callback);
		}
	}

	public static void Log(string a_log)
	{
	}

	public static void Error(string a_log)
	{
		Core.Debugging.Log.Error(LogFilters.Options, a_log);
	}

	static GameOptions()
	{
		Dictionary<EOptionsKeys, List<Action<EOptionsKeys>>> dictionary = new Dictionary<EOptionsKeys, List<Action<EOptionsKeys>>>();
		s_callbacks = dictionary;
		Callback onChanged = new Callback();
		OnChanged = onChanged;
		Callback<EOptionsKeys> onAnyValueChanged = null;
		OnAnyValueChanged = onAnyValueChanged;
		Callback onInitialised = new Callback();
		OnInitialised = onInitialised;
		Callback onSaveComplete = new Callback();
		OnSaveComplete = onSaveComplete;
		Callback refreshAllOptions = new Callback();
		RefreshAllOptions = refreshAllOptions;
	}
}
