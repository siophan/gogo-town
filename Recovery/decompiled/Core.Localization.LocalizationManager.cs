using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using Core.Assets;
using Core.Common;
using Core.Debugging;
using Core.Input.Wrapper;
using Core.Localization.Data;
using Core.Localization.Libraries;
using Core.Managers;
using Core.Options;
using Core.Utils;
using Cpp2ILInjected;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Core.Localization;

public class LocalizationManager : SingletonManager<LocalizationManager>
{
	private sealed class <>c__DisplayClass42_0
	{
		public LocalizationManager <>4__this;

		public Action<LocalizedDataItem> a_onComplete;

		public AsyncOperationHandle<LocalizedDataItem> loadingHandle;

		internal unsafe void <LoadLanguage>b__0(AsyncOperationHandle<LocalizedDataItem> op)
		{
			//IL_00eb: Expected Ref, but got VT
			//IL_00a9: Invalid comparison between VT and I4
			LocalizedDataItem result = ((AsyncOperationHandle<LocalizedDataItem>*)op)->Result;
			<>4__this.InitialiseText(result);
			<>4__this.InitialiseFonts(result);
			LocalizationManager localizationManager = <>4__this;
			Action<LocalizedDataItem> action = a_onComplete;
			if (a_onComplete != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v194 @ rcx_v6 (System.Action`1<Core.Localization.Data.LocalizedDataItem>)+18] (should have been resolved before IL gen)");
			}
			if (localizationManager.OnLanguageChanged != null)
			{
				localizationManager.OnLanguageChanged.Invoke();
			}
			LocalizationManager localizationManager2 = <>4__this;
			if (localizationManager2.m_gameOptionWaitRef <= (object)0)
			{
				StateHandler.HandleId gameOptionWaitRef = StateHandler.HandleId.Create();
				localizationManager2.m_gameOptionWaitRef = gameOptionWaitRef;
			}
			GameOptions.Waiting.Set(localizationManager2.m_gameOptionWaitRef, a_value: false);
			AsyncOperationHandle<object> asyncOperationHandle = default;
			asyncOperationHandle.Release();
		}
	}

	private sealed class <DoPreloadInternal>d__26(int <>1__state) : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int <>1__state = <>1__state;

		private object <>2__current;

		public LocalizationManager <>4__this;

		object IEnumerator<object>.Current => <>2__current;

		object IEnumerator.Current => <>2__current;

		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			//IL_0014: Expected I4, but got I8
			//IL_0105: Expected I4, but got I8
			//IL_01d0: Expected I4, but got Obj
			LocalizationManager localizationManager = <>4__this;
			if (<>1__state == 0)
			{
				<>1__state = -1;
				if ((object)<>4__this != null)
				{
					<>4__this.PopulateActiveLanguages();
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180014ED0");
					AssetManager assetManager = default;
					if ((object)assetManager != null)
					{
						List<StringLibrarySource> assetsOfType = assetManager.GetAssetsOfType<StringLibrarySource>();
						if (assetsOfType != null)
						{
							List<StringLibrarySource>.Enumerator enumerator = default;
							while (enumerator.MoveNext())
							{
								if (localizationManager.m_library != null)
								{
									localizationManager.m_library.InitialiseKeys(null);
									continue;
								}
								throw new NullReferenceException();
							}
							<>4__this.LoadLanguage();
							goto IL_0206;
						}
					}
				}
			}
			else
			{
				if (<>1__state != 1)
				{
					goto IL_0175;
				}
				<>1__state = -1;
				if ((object)<>4__this != null)
				{
					goto IL_0206;
				}
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
			IL_0206:
			LocalizedDataItem currentLanguage = localizationManager.m_currentLanguage;
			if ((object)localizationManager.m_currentLanguage == null || ((UnityEngine.Object)currentLanguage).m_CachedPtr == (IntPtr)0)
			{
				<>2__current = null;
				<>1__state = 1;
				return true;
			}
			goto IL_0175;
			IL_0175:
			return false;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		void IEnumerator.Reset()
		{
			NotSupportedException ex = new NotSupportedException();
			throw ex;
		}
	}

	private LocalizedData m_locData;

	private TMP_FontAsset m_defaultFontAsset;

	private LocalizationVariables m_globalVariables;

	private string m_activeLanguageCode;

	private TMP_FontAsset m_activeFontAsset;

	private RuntimeLibrary m_library;

	private List<LocalizedData.LanguageDef> m_activeLanguages;

	private StateHandler.HandleId m_gameOptionWaitRef;

	private LocalizedDataItem m_currentLanguage;

	private static CultureInfo <CurrentCulture>k__BackingField;

	public Callback OnLanguageChanged;

	private int ActiveLanguageCount
	{
		get
		{
			//IL_0051: Expected I4, but got Obj
			if (m_activeLanguages == null)
			{
				PopulateActiveLanguages();
			}
			List<LocalizedData.LanguageDef> activeLanguages = m_activeLanguages;
			if (m_activeLanguages != null)
			{
				return activeLanguages._size;
			}
			NullReferenceException ex = new NullReferenceException();
			return (int)ex;
		}
	}

	private List<LocalizedData.LanguageDef> ActiveLanguages
	{
		get
		{
			if (m_activeLanguages == null)
			{
				PopulateActiveLanguages();
				return m_activeLanguages;
			}
			return m_activeLanguages;
		}
	}

	public static CultureInfo CurrentCulture
	{
		get
		{
			return <CurrentCulture>k__BackingField;
		}
		private set
		{
			<CurrentCulture>k__BackingField = value;
		}
	}

	public LocalizationVariables GlobalVariables => m_globalVariables;

	public LocalizedDataItem CurrentLanguage => m_currentLanguage;

	public string ActiveLanguageCode => m_activeLanguageCode;

	public override void OnGameExitInternal()
	{
		//IL_004c: Expected Obj, but got I
		//IL_0073: Expected Obj, but got I
		//IL_00ab: Expected Obj, but got I
		LocalizationVariables globalVariables = m_globalVariables;
		Dictionary<string, UID> uidVariables = globalVariables.m_uidVariables;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ rbx_v3 (System.Collections.Generic.Dictionary`2<System.String, Core.Utils.UID>)+20]");
		if ((nint)0 > (nint)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ rbx_v3 (System.Collections.Generic.Dictionary`2<System.String, Core.Utils.UID>)+10]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ rbx_v3 (System.Collections.Generic.Dictionary`2<System.String, Core.Utils.UID>)+10]");
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v29 @ r8_v3+18]");
			Array.Clear((Array)num, 0, 0);
			_ = 0;
			_ = 0;
			_ = 4294967295L;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ rbx_v3 (System.Collections.Generic.Dictionary`2<System.String, Core.Utils.UID>)+18]");
			nint num2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ rbx_v3 (System.Collections.Generic.Dictionary`2<System.String, Core.Utils.UID>)+20]");
			Array.Clear((Array)num2, 0, 0);
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ rbx_v3 (System.Collections.Generic.Dictionary`2<System.String, Core.Utils.UID>)+2C]");
		_ = (nint)0 + (nint)1;
	}

	protected override void InitInternal()
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
		LocalizationManager instance = default;
		SingletonManager<LocalizationManager>.Instance = instance;
		Action<EOptionsKeys> a_callback = HandleOnLanguageChanged;
		GameOptions.AddEventListener(EOptionsKeys.language, a_callback);
		Thread currentThread = Thread.CurrentThread;
		CultureInfo currentCultureNoAppX = currentThread.GetCurrentCultureNoAppX();
		<CurrentCulture>k__BackingField = currentCultureNoAppX;
		RuntimeLibrary library = new RuntimeLibrary();
		m_library = library;
	}

	protected override IEnumerator DoPreloadInternal()
	{
		<DoPreloadInternal>d__26 obj = null;
		obj.<>1__state = 0;
		obj.<>4__this = this;
		return obj;
	}

	private void HandleOnLanguageChanged(EOptionsKeys a_obj)
	{
		LoadLanguage();
	}

	public unsafe string GetParam_Common(string a_key, ELocalPlayerId a_playerId)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Expected Ref, but got Unknown
		//IL_0204: Expected Obj, but got I
		//IL_0214: Expected Obj, but got I
		//IL_0286: Expected Obj, but got I
		//IL_00cc: Expected Obj, but got I
		//IL_00de: Invalid comparison between VT and I4
		//IL_01e6: Expected Obj, but got I
		if (a_key != null)
		{
			if (!a_key.StartsWith("="))
			{
				int num = System.SpanHelpers.IndexOf(ref *(char*)(a_key + 20), '/', a_key._stringLength);
				if (num == -1)
				{
					goto IL_01f4;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011250");
				object obj = default;
				if (obj != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ rax_v13+78]");
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ rax_v13+78]");
						UID uIDForKey = ((RuntimeLibrary)0).GetUIDForKey(a_key);
						if (uIDForKey != (UID)(object)0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v308 @ rax_v14 (Core.Utils.UID)+18]");
							if ((nint)0 == 2)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v308 @ rax_v14 (Core.Utils.UID)+20]");
								if ((nint)0 != 0)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v308 @ rax_v14 (Core.Utils.UID)+28]");
									if ((nint)0 > (nint)0)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011250");
										Func<string, ELocalPlayerId, string> a_getParamFunc = GetParam_Common;
										object obj2 = default;
										if (obj2 != null)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v322 @ rax_v16+78]");
											if ((nint)0 != 0)
											{
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v322 @ rax_v16+78]");
												return ((RuntimeLibrary)0).Translate(uIDForKey, a_getParamFunc, a_playerId);
											}
										}
										goto IL_028f;
									}
								}
							}
						}
						goto IL_01f4;
					}
				}
			}
			else
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011250");
				object obj3 = default;
				if (obj3 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ rax_v5+60]");
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ rax_v5+60]");
						return ((LocalizationVariables)0).ProcessFormula(a_key, a_playerId);
					}
				}
			}
		}
		goto IL_028f;
		IL_028f:
		return (string)(object)new NullReferenceException();
		IL_01f4:
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25100]");
		object obj4 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v293 @ rax_v10+B8]");
		return (string)0;
	}

	public string TranslateKey(string a_key, ELocalPlayerId a_playerId)
	{
		if (m_library != null)
		{
			UID uIDForKey = m_library.GetUIDForKey(a_key);
			Func<string, ELocalPlayerId, string> a_getParamFunc = GetParam_Common;
			if (m_library != null)
			{
				return m_library.Translate(uIDForKey, a_getParamFunc, a_playerId);
			}
		}
		return (string)(object)new NullReferenceException();
	}

	public unsafe string Translate(LocalizedString a_string, ELocalPlayerId a_playerId)
	{
		if (m_library != null)
		{
			_ = a_string.m_uid;
			bool flag = a_playerId == ELocalPlayerId.None;
			ELocalPlayerId a_playerId2 = ELocalPlayerId.Primary;
			if (!flag)
			{
				a_playerId2 = a_playerId;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
			object obj = default;
			Func<string, ELocalPlayerId, string> a_getParamFunc = ((LocalizedString*)obj)->GetParam;
			UID a_key = default;
			return m_library.Translate(a_key, a_getParamFunc, a_playerId2);
		}
		return (string)(object)new NullReferenceException();
	}

	public string Translate(UID a_uid, Func<string, ELocalPlayerId, string> a_getParam, ELocalPlayerId a_playerId)
	{
		if (m_library != null)
		{
			return m_library.Translate(a_uid, a_getParam, a_playerId);
		}
		return (string)(object)new NullReferenceException();
	}

	public UID GetUIDForKey(string a_key)
	{
		//IL_0045: Expected VT, but got Obj
		if (m_library != null)
		{
			return m_library.GetUIDForKey(a_key);
		}
		NullReferenceException ex = new NullReferenceException();
		return (UID)ex;
	}

	public string GetKeyForUID(UID a_key)
	{
		//IL_001d: Invalid comparison between VT and I4
		//IL_0104: Expected Obj, but got I
		//IL_0114: Expected Obj, but got I
		RuntimeLibrary library = m_library;
		if (a_key != (UID)(object)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_key @ rdx (Core.Utils.UID)+18]");
			if ((nint)0 == 2)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_key @ rdx (Core.Utils.UID)+20]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_key @ rdx (Core.Utils.UID)+28]");
					if ((nint)0 > (nint)0)
					{
						if (library.m_text == null)
						{
							return (string)(object)new NullReferenceException();
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180032F40");
						object obj = default;
						string result = default;
						if (obj != null)
						{
							return result;
						}
					}
				}
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25100]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v165 @ rax_v7+B8]");
		return (string)0;
	}

	public void PopulateActiveLanguages()
	{
		LocalizedData locData = m_locData;
		List<LocalizedData.LanguageDef> activeLanguages = (List<LocalizedData.LanguageDef>)(object)new List<object>(locData.m_languageData);
		m_activeLanguages = activeLanguages;
	}

	public void GetActiveLanguageCodes(ref List<string> a_languageList)
	{
		//IL_00bd: Expected Obj, but got I4
		List<string> list = a_languageList;
		int version = list._version + 1;
		list._version = version;
		list._size = 0;
		if (list._size > 0)
		{
			Array.Clear(list._items, 0, list._size);
		}
		if (m_activeLanguages == null)
		{
			PopulateActiveLanguages();
		}
		List<LocalizedData.LanguageDef>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			List<object> list2 = (List<object>)(object)a_languageList;
			object obj = 0;
			throw new NullReferenceException();
		}
	}

	public void GetActiveLanguageNames(ref List<LocalizedString> a_languageList)
	{
		//IL_0068: Expected Obj, but got I
		//IL_00b7: Expected Obj, but got I4
		List<LocalizedString> list = a_languageList;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rcx_v2 (System.Collections.Generic.List`1<Core.Localization.LocalizedString>)+1C]");
		_ = (nint)0 + (nint)1;
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rcx_v2 (System.Collections.Generic.List`1<Core.Localization.LocalizedString>)+18]");
		if ((nint)0 > (nint)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rcx_v2 (System.Collections.Generic.List`1<Core.Localization.LocalizedString>)+10]");
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rcx_v2 (System.Collections.Generic.List`1<Core.Localization.LocalizedString>)+18]");
			Array.Clear((Array)num, 0, 0);
		}
		if (m_activeLanguages == null)
		{
			PopulateActiveLanguages();
		}
		List<LocalizedData.LanguageDef>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			List<LocalizedString> list2 = a_languageList;
			object obj = 0;
			throw new NullReferenceException();
		}
	}

	public void GetActiveSystemLanguages(ref List<SystemLanguage> a_languageList)
	{
		//IL_0068: Expected Obj, but got I4
		List<SystemLanguage> list = a_languageList;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rcx_v2 (System.Collections.Generic.List`1<UnityEngine.SystemLanguage>)+1C]");
		_ = (nint)0 + (nint)1;
		_ = 0;
		if (m_activeLanguages == null)
		{
			PopulateActiveLanguages();
		}
		List<LocalizedData.LanguageDef>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			List<System.Int32Enum> list2 = (List<System.Int32Enum>)(object)a_languageList;
			object obj = 0;
			throw new NullReferenceException();
		}
	}

	private void OnLanguageLoaded(LocalizedDataItem loadedLanguage)
	{
		m_currentLanguage = loadedLanguage;
	}

	public void LoadLanguage()
	{
		//IL_002a: Expected I4, but got I8
		//IL_0263: Expected Obj, but got I4
		//IL_00bf: Expected Obj, but got I4
		//IL_00f7: Expected Obj, but got I
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Expected Obj, but got Unknown
		//IL_011b->IL027c: Incompatible stack heights: 1 vs 0
		//IL_0149->IL0281: Incompatible stack heights: 1 vs 0
		//IL_022c->IL022c: Incompatible stack heights: 1 vs 0
		PlatformOptions options = GameOptions.Options;
		int option = options.GetOption(EOptionsKeys.language, -1);
		if (m_activeLanguages == null)
		{
			PopulateActiveLanguages();
		}
		List<LocalizedData.LanguageDef> activeLanguages = m_activeLanguages;
		int num;
		if (option < activeLanguages._size)
		{
			bool flag = option != -1;
			num = option;
			if (flag)
			{
				goto IL_0180;
			}
		}
		object obj = Application.systemLanguage;
		List<SystemLanguage> list = new List<SystemLanguage>();
		List<SystemLanguage> a_languageList = default;
		GetActiveSystemLanguages(ref a_languageList);
		num = 0;
		int num2 = 0;
		object obj2 = 32;
		while (true)
		{
			int num3 = num2;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v76 @ stack_18_v7 (System.Collections.Generic.List`1<UnityEngine.SystemLanguage>)+18]");
			if ((nint)num3 < (nint)0)
			{
				int num4 = num;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v76 @ stack_18_v7 (System.Collections.Generic.List`1<UnityEngine.SystemLanguage>)+18]");
				bool flag2 = (nint)num4 >= (nint)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v76 @ stack_18_v7 (System.Collections.Generic.List`1<UnityEngine.SystemLanguage>)+10]");
				object obj3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v108 @ rcx_v32+v101 @ rax_v45]");
				if (obj != null)
				{
					num++;
					obj2 += 4;
					num2 = num;
					continue;
				}
				break;
			}
			num = 0;
			break;
		}
		PlatformOptions options2 = GameOptions.Options;
		bool flag3 = options2.SetOption(EOptionsKeys.language, num);
		goto IL_0180;
		IL_0180:
		Action<LocalizedDataItem> a_onComplete = OnLanguageLoaded;
		if (num >= 0)
		{
			if (m_activeLanguages == null)
			{
				PopulateActiveLanguages();
			}
			List<LocalizedData.LanguageDef> activeLanguages2 = m_activeLanguages;
			if (num < activeLanguages2._size)
			{
				bool flag4 = num >= activeLanguages2._size;
				LocalizedData.LanguageDef[] items = activeLanguages2._items;
				LoadLanguage(items[num], a_onComplete);
			}
		}
	}

	public void LoadLanguage(int a_code, Action<LocalizedDataItem> a_onComplete)
	{
		if (a_code < 0)
		{
			return;
		}
		if (m_activeLanguages == null)
		{
			PopulateActiveLanguages();
		}
		List<LocalizedData.LanguageDef> activeLanguages = m_activeLanguages;
		if (a_code < activeLanguages._size)
		{
			if (a_code < activeLanguages._size)
			{
				LocalizedData.LanguageDef[] items = activeLanguages._items;
				LoadLanguage(items[a_code], a_onComplete);
			}
			else
			{
				System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
			}
		}
	}

	public void LoadLanguage(string a_code, Action<LocalizedDataItem> a_onComplete)
	{
		LocalizedData.LanguageDef language = m_locData.GetLanguage(a_code);
		bool flag = language == null;
		string text = a_code;
		if (!flag)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 62 Invalid \"Jump target not found in method: 0x1809AC660\"");
			string text2 = default;
			text = text2;
		}
		string a_message = "Unable to find language with code " + text;
		Log.Error(a_message);
	}

	private unsafe void LoadLanguage(LocalizedData.LanguageDef a_def, Action<LocalizedDataItem> a_onComplete)
	{
		//IL_0136: Invalid comparison between VT and I4
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Expected Ref, but got Unknown
		//IL_00df: Expected I8, but got I4
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Expected Ref, but got Unknown
		//IL_0170: Expected I, but got Obj
		//IL_0186: Expected Obj, but got I
		//IL_01a3: Expected Obj, but got I
		//IL_01b9: Expected Obj, but got I
		//IL_02f9: Expected Obj, but got Ref
		//IL_0314: Expected VT, but got Obj
		//IL_0201: Invalid comparison between VT and I4
		//IL_01e6: Expected Obj, but got I
		//IL_028c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0291: Expected VT, but got Unknown
		//IL_029e: Expected Ref, but got VT
		<>c__DisplayClass42_0 CS$<>8__locals12 = new <>c__DisplayClass42_0();
		CS$<>8__locals12.<>4__this = this;
		CS$<>8__locals12.a_onComplete = a_onComplete;
		string code = a_def.Code;
		string activeLanguageCode = m_activeLanguageCode;
		if ((object)a_def.Code == m_activeLanguageCode)
		{
			return;
		}
		if (a_def.Code != null && m_activeLanguageCode != null && code._stringLength == activeLanguageCode._stringLength)
		{
			ref byte second = ref *(byte*)(m_activeLanguageCode + 20);
			ulong length = (ulong)(code._stringLength + code._stringLength);
			if (System.SpanHelpers.SequenceEqual(ref *(byte*)(a_def.Code + 20), ref second, length))
			{
				return;
			}
		}
		m_currentLanguage = null;
		if (m_gameOptionWaitRef <= (object)0)
		{
			StateHandler.HandleId gameOptionWaitRef = StateHandler.HandleId.Create();
			m_gameOptionWaitRef = gameOptionWaitRef;
		}
		GameOptions.Waiting.Set(m_gameOptionWaitRef, a_value: true);
		AssetReference data = a_def.Data;
		nint num = 0;
		nint num2 = (nint)data;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v608 @ rdx_v9 (Il2CppMethodInfo)+50]");
		object obj = (nint)0 + (nint)20;
		object obj2 = obj + obj;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v609 @ rax_v17 (Il2CppClass<UnityEngine.AddressableAssets.AssetReference>)+v612 @ rcx_v18*8]");
		object obj3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v625 @ r8_v9+53]");
		object obj4 = (nint)0 & (nint)2;
		if (obj4 != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v625 @ r8_v9+40]");
			object obj5 = 0;
			obj3 = obj5;
		}
		object obj6 = default;
		AsyncOperationHandle<LocalizedDataItem> asyncOperationHandle = ((AssetReference)(&obj6)).LoadAssetAsync<LocalizedDataItem>();
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v630 @ rax_v20 (UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle`1<Core.Localization.Data.LocalizedDataItem>)+8] (should have been resolved before IL gen)");
		object obj7 = default;
		CS$<>8__locals12.loadingHandle = (AsyncOperationHandle<LocalizedDataItem>)obj7;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v635 @ rax_v21+10]");
		_ = 0;
		if (CS$<>8__locals12.loadingHandle == (AsyncOperationHandle<LocalizedDataItem>)(object)0)
		{
			return;
		}
		AsyncOperationHandle<LocalizedDataItem> loadingHandle = CS$<>8__locals12.loadingHandle;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v384 @ rsi_v9 (UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationHandle`1<Core.Localization.Data.LocalizedDataItem>)+30]");
		nint num3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v45 @ rax_v2 (Core.Localization.LocalizationManager+<>c__DisplayClass42_0)+28]");
		if (num3 != 0)
		{
			return;
		}
		m_activeLanguageCode = a_def.Code;
		Action<AsyncOperationHandle<LocalizedDataItem>> value = (AsyncOperationHandle<LocalizedDataItem> op) =>
		{
			//IL_00eb: Expected Ref, but got VT
			//IL_00a9: Invalid comparison between VT and I4
			LocalizedDataItem result = ((AsyncOperationHandle<LocalizedDataItem>*)op)->Result;
			CS$<>8__locals12.<>4__this.InitialiseText(result);
			CS$<>8__locals12.<>4__this.InitialiseFonts(result);
			LocalizationManager localizationManager = CS$<>8__locals12.<>4__this;
			Action<LocalizedDataItem> a_onComplete2 = CS$<>8__locals12.a_onComplete;
			if (CS$<>8__locals12.a_onComplete != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v194 @ rcx_v6 (System.Action`1<Core.Localization.Data.LocalizedDataItem>)+18] (should have been resolved before IL gen)");
			}
			if (localizationManager.OnLanguageChanged != null)
			{
				localizationManager.OnLanguageChanged.Invoke();
			}
			LocalizationManager localizationManager2 = CS$<>8__locals12.<>4__this;
			if (localizationManager2.m_gameOptionWaitRef <= (object)0)
			{
				StateHandler.HandleId gameOptionWaitRef2 = StateHandler.HandleId.Create();
				localizationManager2.m_gameOptionWaitRef = gameOptionWaitRef2;
			}
			GameOptions.Waiting.Set(localizationManager2.m_gameOptionWaitRef, a_value: false);
			AsyncOperationHandle<object> asyncOperationHandle3 = default;
			asyncOperationHandle3.Release();
		};
		AsyncOperationHandle<LocalizedDataItem> asyncOperationHandle2 = (AsyncOperationHandle<LocalizedDataItem>)(CS$<>8__locals12 + 32);
		((AsyncOperationHandle<LocalizedDataItem>*)asyncOperationHandle2)->Completed += value;
	}

	private void InitialiseText(LocalizedDataItem a_item)
	{
		//IL_005b: Expected Obj, but got I
		//IL_0082: Expected Obj, but got I
		//IL_00ba: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
		RuntimeLibrary library = m_library;
		Dictionary<UID, RuntimeLibrary.Entry> text = library.m_text;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v63 @ rdi_v3 (System.Collections.Generic.Dictionary`2<Core.Utils.UID, Core.Localization.Libraries.RuntimeLibrary+Entry>)+20]");
		if ((nint)0 > (nint)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v63 @ rdi_v3 (System.Collections.Generic.Dictionary`2<Core.Utils.UID, Core.Localization.Libraries.RuntimeLibrary+Entry>)+10]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v63 @ rdi_v3 (System.Collections.Generic.Dictionary`2<Core.Utils.UID, Core.Localization.Libraries.RuntimeLibrary+Entry>)+10]");
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v55 @ r8_v8+18]");
			Array.Clear((Array)num, 0, 0);
			_ = 0;
			_ = 4294967295L;
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v63 @ rdi_v3 (System.Collections.Generic.Dictionary`2<Core.Utils.UID, Core.Localization.Libraries.RuntimeLibrary+Entry>)+18]");
			nint num2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v63 @ rdi_v3 (System.Collections.Generic.Dictionary`2<Core.Utils.UID, Core.Localization.Libraries.RuntimeLibrary+Entry>)+20]");
			Array.Clear((Array)num2, 0, 0);
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v63 @ rdi_v3 (System.Collections.Generic.Dictionary`2<Core.Utils.UID, Core.Localization.Libraries.RuntimeLibrary+Entry>)+2C]");
		_ = (nint)0 + (nint)1;
		IStringLibrary stringLibrary = default;
		stringLibrary.AddToRuntimeLibrary(m_library);
	}

	public void LoadRuntimeLibrary(IStringLibrary a_library)
	{
		//IL_004c: Expected Obj, but got I
		//IL_0073: Expected Obj, but got I
		//IL_00ab: Expected Obj, but got I
		RuntimeLibrary library = m_library;
		Dictionary<UID, RuntimeLibrary.Entry> text = library.m_text;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ rdi_v3 (System.Collections.Generic.Dictionary`2<Core.Utils.UID, Core.Localization.Libraries.RuntimeLibrary+Entry>)+20]");
		if ((nint)0 > (nint)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ rdi_v3 (System.Collections.Generic.Dictionary`2<Core.Utils.UID, Core.Localization.Libraries.RuntimeLibrary+Entry>)+10]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ rdi_v3 (System.Collections.Generic.Dictionary`2<Core.Utils.UID, Core.Localization.Libraries.RuntimeLibrary+Entry>)+10]");
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v43 @ r8_v8+18]");
			Array.Clear((Array)num, 0, 0);
			_ = 0;
			_ = 4294967295L;
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ rdi_v3 (System.Collections.Generic.Dictionary`2<Core.Utils.UID, Core.Localization.Libraries.RuntimeLibrary+Entry>)+18]");
			nint num2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ rdi_v3 (System.Collections.Generic.Dictionary`2<Core.Utils.UID, Core.Localization.Libraries.RuntimeLibrary+Entry>)+20]");
			Array.Clear((Array)num2, 0, 0);
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ rdi_v3 (System.Collections.Generic.Dictionary`2<Core.Utils.UID, Core.Localization.Libraries.RuntimeLibrary+Entry>)+2C]");
		_ = (nint)0 + (nint)1;
		a_library.AddToRuntimeLibrary(m_library);
	}

	private void InitialiseFonts(LocalizedDataItem a_item)
	{
		//IL_029f: Expected Obj, but got I4
		//IL_02b9: Expected Obj, but got I4
		TMP_FontAsset activeFontAsset = m_activeFontAsset;
		TMP_FontAsset fontAsset = a_item.FontAsset;
		bool flag = (object)m_activeFontAsset == null;
		bool flag2 = (object)a_item.FontAsset == null;
		object obj = flag2 & flag;
		bool flag3 = obj == null;
		object obj2 = !flag3;
		if (obj2 != null)
		{
			return;
		}
		bool flag4;
		if ((object)a_item.FontAsset != null)
		{
			if ((object)m_activeFontAsset != null)
			{
				object obj3 = (object)m_activeFontAsset - (object)a_item.FontAsset;
				flag4 = obj3 == null;
			}
			else
			{
				flag4 = ((UnityEngine.Object)fontAsset).m_CachedPtr == (IntPtr)0;
			}
		}
		else
		{
			flag4 = ((UnityEngine.Object)activeFontAsset).m_CachedPtr == (IntPtr)0;
		}
		if (!flag4)
		{
			TMP_FontAsset activeFontAsset2 = m_activeFontAsset;
			if ((object)m_activeFontAsset != null && ((UnityEngine.Object)activeFontAsset2).m_CachedPtr != (IntPtr)0)
			{
				m_activeFontAsset.ClearFontAssetData(setAtlasSizeToZero: true);
			}
			m_activeFontAsset = null;
			TMP_Settings instance = TMP_Settings.instance;
			List<TMP_FontAsset> fallbackFontAssets = instance.m_fallbackFontAssets;
			int version = fallbackFontAssets._version + 1;
			fallbackFontAssets._version = version;
			fallbackFontAssets._size = 0;
			if (fallbackFontAssets._size > 0)
			{
				Array.Clear(fallbackFontAssets._items, 0, fallbackFontAssets._size);
			}
			m_defaultFontAsset.ClearFontAssetData(setAtlasSizeToZero: true);
			TMP_MaterialManager.ClearMaterials();
			TMP_FontAsset fontAsset2 = a_item.FontAsset;
			if ((object)a_item.FontAsset != null && ((UnityEngine.Object)fontAsset2).m_CachedPtr != (IntPtr)0)
			{
				m_activeFontAsset = a_item.FontAsset;
				List<TMP_FontAsset> fallbackFontAssets2 = TMP_Settings.fallbackFontAssets;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180032E20");
			}
		}
	}

	private void CompleteLanguageSwitch(LocalizedDataItem a_item, Action<LocalizedDataItem> a_onComplete)
	{
		if (a_onComplete != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [a_onComplete @ r8 (System.Action`1<Core.Localization.Data.LocalizedDataItem>)+18] (should have been resolved before IL gen)");
		}
		if (OnLanguageChanged != null)
		{
			OnLanguageChanged.Invoke();
		}
	}

	private int GetDefaultLanguage()
	{
		//IL_00cb: Expected Obj, but got I4
		//IL_0013: Expected Obj, but got I4
		//IL_005d: Expected Obj, but got I
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Expected Obj, but got Unknown
		//IL_0081->IL00e4: Incompatible stack heights: 1 vs 0
		//IL_00af->IL00e9: Incompatible stack heights: 1 vs 0
		object obj = Application.systemLanguage;
		List<SystemLanguage> list = new List<SystemLanguage>();
		List<SystemLanguage> a_languageList = default;
		GetActiveSystemLanguages(ref a_languageList);
		object obj2 = 32;
		int num = 0;
		int num2 = 0;
		while (true)
		{
			int num3 = num2;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v111 @ stack_18_v5 (System.Collections.Generic.List`1<UnityEngine.SystemLanguage>)+18]");
			if ((nint)num3 < (nint)0)
			{
				int num4 = num;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v111 @ stack_18_v5 (System.Collections.Generic.List`1<UnityEngine.SystemLanguage>)+18]");
				bool flag = (nint)num4 >= (nint)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v111 @ stack_18_v5 (System.Collections.Generic.List`1<UnityEngine.SystemLanguage>)+10]");
				object obj3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v168 @ rdx_v9+v171 @ rcx_v17]");
				if (obj == null)
				{
					break;
				}
				num++;
				obj2 += 4;
				num2 = num;
				continue;
			}
			num = 0;
			break;
		}
		return num;
	}

	public string SanitizeUserString(string a_string)
	{
		return a_string;
	}

	public string TrySanitizeUserString(string a_string, ref bool a_shouldSanitise, ref string a_sanitisedString)
	{
		if (a_shouldSanitise)
		{
			return a_sanitisedString;
		}
		return a_string;
	}

	public LocalizationManager()
	{
		LocalizationVariables localizationVariables = new LocalizationVariables();
		Dictionary<string, UID> uidVariables = new Dictionary<string, UID>();
		localizationVariables.m_uidVariables = uidVariables;
		m_globalVariables = localizationVariables;
		OnLanguageChanged = new Callback();
		base..ctor();
	}
}
