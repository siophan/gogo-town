using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using Core.Actors;
using Core.Actors.Modules;
using Core.Common;
using Core.Debugging;
using Core.Level;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Platform;
using Core.Player;
using Core.SKUData;
using Core.Serialization;
using Core.States;
using Core.UI;
using Core.UI.Menus.Prompt;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Core.Saving;

public class LoadSaveManager : SingletonManager<LoadSaveManager>
{
	public struct SlotRef(int a_index, bool a_isAutoSave = false)
	{
		public int Index = a_index;

		public bool IsAutoSave = a_isAutoSave;

		public bool IsValid()
		{
			//IL_0010: Expected Obj, but got I4
			object obj = Index - -1;
			bool flag = obj == null;
			return !flag;
		}
	}

	private enum EPendingSave
	{
		None,
		Auto,
		Manual
	}

	private enum SaveCommitState
	{
		None,
		Queued,
		Writing,
		WritingQueued
	}

	private struct PendingSaveCommit
	{
		public string fileName;

		public byte[] meta;

		public Action<bool> onFailed;

		public Action onSuccess;

		public int thumbnailRequestId;

		public int queuedFrame;
	}

	[Serializable]
	private sealed class <>c
	{
		public static readonly <>c <>9;

		public static Action<SaveErrorCode, byte[]> <>9__129_0;

		static <>c()
		{
			<>c obj = new <>c();
			<>9 = obj;
		}

		internal void <RefreshActiveProfileMeta>b__129_0(SaveErrorCode _, byte[] _)
		{
		}
	}

	private sealed class <>c__DisplayClass114_0
	{
		public LoadSaveManager <>4__this;

		public PendingSaveCommit commit;

		internal void <TryDispatchPendingSaveCommit>b__0(bool a_displayMessage)
		{
			//IL_0022: Expected Obj, but got I4
			//IL_004e: Expected Obj, but got I
			//IL_0083: Expected Obj, but got I
			//IL_0093: Expected Obj, but got I
			//IL_00a3: Expected Obj, but got I
			LoadSaveManager loadSaveManager = <>4__this;
			object obj = loadSaveManager.m_saveCommitState - 3;
			bool saveCommitState = obj == null;
			loadSaveManager.m_saveCommitState = (saveCommitState ? SaveCommitState.Queued : SaveCommitState.None);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Saving.LoadSaveManager+<>c__DisplayClass114_0)+28]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Saving.LoadSaveManager+<>c__DisplayClass114_0)+28]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v24 @ rcx_v1+18]");
				object obj3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v24 @ rcx_v1+28]");
				object obj4 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v24 @ rcx_v1+40]");
				object obj5 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v42 @ rax_v4 (should have been resolved before IL gen)");
			}
		}

		internal void <TryDispatchPendingSaveCommit>b__1()
		{
			//IL_0022: Expected Obj, but got I4
			//IL_004e: Expected Obj, but got I
			//IL_0083: Expected Obj, but got I
			//IL_0093: Expected Obj, but got I
			//IL_00a3: Expected Obj, but got I
			LoadSaveManager loadSaveManager = <>4__this;
			object obj = loadSaveManager.m_saveCommitState - 3;
			bool saveCommitState = obj == null;
			loadSaveManager.m_saveCommitState = (saveCommitState ? SaveCommitState.Queued : SaveCommitState.None);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Saving.LoadSaveManager+<>c__DisplayClass114_0)+30]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Saving.LoadSaveManager+<>c__DisplayClass114_0)+30]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v24 @ rcx_v1+18]");
				object obj3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v24 @ rcx_v1+28]");
				object obj4 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v24 @ rcx_v1+40]");
				object obj5 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v42 @ rax_v4 (should have been resolved before IL gen)");
			}
		}
	}

	private sealed class <>c__DisplayClass130_0
	{
		public int index;

		public LoadSaveManager <>4__this;

		internal void <LoadSaveMetaData>b__0(SaveErrorCode errorCode, byte[] meta)
		{
			Texture2D a_icon = default;
			bool a_autosave = default;
			<>4__this.OnMetaResult(index, errorCode, meta, a_icon, a_autosave);
		}

		internal void <LoadSaveMetaData>b__1(byte[] meta, Texture2D icon)
		{
			Texture2D a_icon = default;
			bool a_autosave = default;
			<>4__this.OnMetaResult(index, SaveErrorCode.Success, meta, a_icon, a_autosave);
		}
	}

	private sealed class <>c__DisplayClass130_1
	{
		public int index;

		public LoadSaveManager <>4__this;

		internal void <LoadSaveMetaData>b__2(SaveErrorCode errorCode, byte[] meta)
		{
			Texture2D a_icon = default;
			bool a_autosave = default;
			<>4__this.OnMetaResult(index, errorCode, meta, a_icon, a_autosave);
		}

		internal void <LoadSaveMetaData>b__3(byte[] meta, Texture2D icon)
		{
			Texture2D a_icon = default;
			bool a_autosave = default;
			<>4__this.OnMetaResult(index, SaveErrorCode.Success, meta, a_icon, a_autosave);
		}
	}

	public static int MaxAutoSaveSlots = 12;

	public static int MaxSaveSlots = 64;

	public static int MaxProfileCount = -1;

	public static SlotRef EmptySlotRef = (SlotRef)4294967295L;

	public const string FILE_NAME = "DWC_Save_{0}{1}";

	public const string AUTOSAVE_FILE_NAME = "DWC_Autosave_{0}{1}";

	private bool m_saveDumps;

	private Texture2D m_screenshotFailedImage;

	private Material m_screenshotBlitMaterial;

	private SaveMetaData[] m_saveSlots;

	private SaveMetaData[] m_autoSaveSlots;

	private int m_metaLoadTally;

	private readonly List<Texture2D> m_pendingIconDestroy;

	private bool m_saving;

	private bool m_loading;

	public const int SCREENSHOT_SIZE = 256;

	private SlotRef m_pendingLoad;

	private bool m_startAutosave;

	private float m_lastAutosaveTime;

	private const float AutoSaveTime = 300f;

	private static readonly float s_autoSaveMinPlayerMoveDistanceSq = 16f;

	private bool m_saveOnExit;

	private Dictionary<int, PositionModule.Component.LevelPosition> m_cachedStartPlayerPositions;

	private bool m_pendingAutosaveIsForced;

	private SlotRef m_pendingSaveRef;

	private EPendingSave m_pendingSaveType;

	public Callback OnAutoSaveStart;

	public Callback OnAutoSaveEnd;

	public Callback<bool> SaveComplete;

	public Callback OnMetaComplete;

	public Callback<bool> LoadComplete;

	private TownProfileInfo <ActiveTownProfile>k__BackingField;

	private List<TownProfileInfo> m_townProfiles;

	private const string PROFILE_INFO_FILENAME = "active.txt";

	private Action m_activeTownProfileCallback;

	private static Material s_blitMaterialInst;

	private static Texture2D s_screenshotIconResource;

	private string m_lastSaveFileName;

	private PendingSaveCommit m_pendingSaveCommit;

	private SaveCommitState m_saveCommitState;

	private const int k_ThumbnailCaptureWaitFrames = 8;

	public bool IsBusy
	{
		get
		{
			bool saving = m_saving;
			bool result = true;
			if (!saving)
			{
				result = m_loading;
			}
			return result;
		}
	}

	public bool HasPendingLoad
	{
		get
		{
			//IL_0033: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Expected Obj, but got Unknown
			if (!m_loading)
			{
				return false;
			}
			object obj = m_pendingLoad - -1;
			bool flag = obj == null;
			return !flag;
		}
	}

	public SaveMetaData[] SaveSlots => m_saveSlots;

	public SaveMetaData[] AutosaveSlots => m_autoSaveSlots;

	public WorldData ActiveWorldData
	{
		get
		{
			return field;
		}
		private set
		{
			field = value;
		}
	}

	public TownProfileInfo ActiveTownProfile
	{
		get
		{
			return <ActiveTownProfile>k__BackingField;
		}
		private set
		{
			<ActiveTownProfile>k__BackingField = value;
		}
	}

	public int NumTownProfiles
	{
		get
		{
			//IL_001d: Expected I4, but got Obj
			List<TownProfileInfo> townProfiles = m_townProfiles;
			if (m_townProfiles != null)
			{
				return townProfiles._size;
			}
			NullReferenceException ex = new NullReferenceException();
			return (int)ex;
		}
	}

	public List<TownProfileInfo> TownProfiles => m_townProfiles;

	public bool IsSaveEnabled
	{
		get
		{
			//IL_0192: Expected I4, but got Obj
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			GameManager gameManager = default;
			if ((object)gameManager != null)
			{
				SKUDataSetup sKU = gameManager.SKU;
				if ((object)sKU == null || ((UnityEngine.Object)sKU).m_CachedPtr == (IntPtr)0)
				{
					goto IL_00be;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
				GameManager gameManager2 = default;
				if ((object)gameManager2 != null)
				{
					SKUDataSetup sKU2 = gameManager2.SKU;
					if ((object)sKU2 != null)
					{
						if (!sKU2.DisableSaves)
						{
							goto IL_00be;
						}
						goto IL_0178;
					}
				}
			}
			goto IL_0184;
			IL_0184:
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
			IL_0178:
			return false;
			IL_00be:
			GameModeData.Instance activeGameMode = GameState_Run_In.GetActiveGameMode();
			if (activeGameMode != null)
			{
				WorldData activeWorldData = activeGameMode.m_activeWorldData;
				if ((object)activeGameMode.m_activeWorldData != null && ((UnityEngine.Object)activeWorldData).m_CachedPtr != (IntPtr)0)
				{
					WorldData activeWorldData2 = activeGameMode.m_activeWorldData;
					if ((object)activeGameMode.m_activeWorldData == null)
					{
						goto IL_0184;
					}
					if (activeWorldData2.m_isTutorial)
					{
						goto IL_0178;
					}
				}
			}
			return true;
		}
	}

	public string Extension
	{
		get
		{
			//IL_0064: Invalid comparison between VT and I4
			//IL_0096: Expected Obj, but got I
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			GameManager gameManager = default;
			if ((object)gameManager != null)
			{
				SKUDataSetup sKU = gameManager.SKU;
				if ((object)sKU != null)
				{
					bool flag = sKU.SaveExtension == (OverrideValue<string>)(object)0;
					string text = ".sav";
					if (!flag)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v70 @ rax_v6 (Core.SKUData.SKUDataSetup)+50]");
						text = (string)0;
					}
					if (text != null)
					{
						if (text._stringLength != 0 && text._firstChar == '.')
						{
							return text;
						}
						return "." + text;
					}
				}
			}
			return (string)(object)new NullReferenceException();
		}
	}

	public bool HasPendingSaveCommit
	{
		get
		{
			bool flag = m_saveCommitState < SaveCommitState.None;
			bool flag2 = m_saveCommitState == SaveCommitState.None;
			bool flag3 = !flag;
			bool flag4 = !flag2;
			return flag4 & flag3;
		}
	}

	protected override void InitInternal()
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
		LoadSaveManager instance = default;
		SingletonManager<LoadSaveManager>.Instance = instance;
		SaveMetaData[] saveSlots = new SaveMetaData[MaxSaveSlots];
		m_saveSlots = saveSlots;
		SaveMetaData[] autoSaveSlots = new SaveMetaData[MaxAutoSaveSlots];
		m_autoSaveSlots = autoSaveSlots;
	}

	public override void OnGamePreStart(bool a_isNewGame)
	{
		//IL_0017: Expected F4, but got I
		base.OnGamePreStart(a_isNewGame);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800103A0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v36 @ rax_v3+64]");
		m_lastAutosaveTime = 0f;
	}

	public override void OnGameExitInternal()
	{
	}

	public void RemoveActiveProfileIfPending()
	{
		if (<ActiveTownProfile>k__BackingField == null)
		{
			return;
		}
		object item = <ActiveTownProfile>k__BackingField;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v45 @ rax_v3 (System.Object)+68]");
		if ((nint)0 == 0)
		{
			return;
		}
		bool flag = ((List<object>)(object)m_townProfiles).Remove(item);
		ActiveTownProfile = null;
		List<TownProfileInfo> townProfiles = m_townProfiles;
		if (townProfiles._size > 0)
		{
			if (townProfiles._size > 0)
			{
				TownProfileInfo[] items = townProfiles._items;
				SetActiveTownProfile(items[0], null, null);
			}
			else
			{
				System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
			}
		}
	}

	public void SetActiveTownProfile(TownProfileInfo a_townProfile, Action<bool> a_onFail, Action a_onSuccess)
	{
		//IL_0021: Expected I4, but got Obj
		//IL_0029: Expected I4, but got Obj
		List<TownProfileInfo> townProfiles = m_townProfiles;
		bool flag = townProfiles._size == 0;
		int num = (int)a_onSuccess;
		int num2 = (int)a_onFail;
		if (!flag)
		{
			num = townProfiles._size;
			int num3 = Array.IndexOf((object[])townProfiles._items, (object)a_townProfile, 0, townProfiles._size);
			bool flag2 = num3 != -1;
			num2 = 0;
			if (flag2)
			{
				goto IL_00a0;
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180029D50");
		goto IL_00a0;
		IL_00a0:
		<ActiveTownProfile>k__BackingField = a_townProfile;
		LoadSaveMetaData();
		SerializationManager instance = Singleton<SerializationManager>.Instance;
		Action onSuccess = default;
		instance.SaveOptionsAsync("active.txt", a_townProfile.DirName, a_onFail, onSuccess);
	}

	public void SetPendingProfile(TownProfileInfo a_townProfile)
	{
		//IL_0027: Expected Obj, but got I4
		//IL_0030: Expected Obj, but got I4
		//IL_0039: Expected Obj, but got I4
		//IL_00ba: Expected Obj, but got I4
		//IL_00c3: Expected Obj, but got I4
		//IL_00cc: Expected Obj, but got I4
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Expected Obj, but got Unknown
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Expected Obj, but got Unknown
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Expected Obj, but got Unknown
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Expected Obj, but got Unknown
		<ActiveTownProfile>k__BackingField = a_townProfile;
		SaveMetaData[] autoSaveSlots = m_autoSaveSlots;
		object obj = 0;
		object obj2 = 0;
		object obj3 = 0;
		while ((nint)obj2 < autoSaveSlots.Length)
		{
			SaveMetaData[] autoSaveSlots2 = m_autoSaveSlots;
			_ = 0;
			_ = 0;
			_ = 0;
			_ = 0;
			autoSaveSlots = m_autoSaveSlots;
			obj3++;
			obj += 56;
			obj2 = obj3;
		}
		SaveMetaData[] saveSlots = m_saveSlots;
		object obj4 = 0;
		object obj5 = 0;
		object obj6 = 0;
		bool flag;
		do
		{
			if ((nint)obj5 < saveSlots.Length)
			{
				SaveMetaData[] saveSlots2 = m_saveSlots;
				_ = 0;
				_ = 0;
				_ = 0;
				_ = 0;
				saveSlots = m_saveSlots;
				obj6++;
				obj4 += 56;
				flag = m_saveSlots != null;
				obj5 = obj6;
				continue;
			}
			m_metaLoadTally = 0;
			return;
		}
		while (flag);
		throw new NullReferenceException();
	}

	public unsafe void DeleteTownProfile(TownProfileInfo a_townProfileInfo, Action a_onFail, Action a_onSuccess)
	{
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Expected Ref, but got Unknown
		//IL_0123: Expected I8, but got I4
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Expected Ref, but got Unknown
		if (a_townProfileInfo == null)
		{
			return;
		}
		TownProfileInfo townProfileInfo = <ActiveTownProfile>k__BackingField;
		if (<ActiveTownProfile>k__BackingField != null)
		{
			if (a_townProfileInfo == <ActiveTownProfile>k__BackingField)
			{
				return;
			}
			string dirName = a_townProfileInfo.DirName;
			string dirName2 = townProfileInfo.DirName;
			bool flag;
			if ((object)a_townProfileInfo.DirName != townProfileInfo.DirName)
			{
				if (a_townProfileInfo.DirName != null && townProfileInfo.DirName != null && dirName._stringLength == dirName2._stringLength)
				{
					ref byte second = ref *(byte*)(townProfileInfo.DirName + 20);
					ulong length = (ulong)(dirName._stringLength + dirName._stringLength);
					flag = System.SpanHelpers.SequenceEqual(ref *(byte*)(a_townProfileInfo.DirName + 20), ref second, length);
				}
				else
				{
					flag = false;
				}
			}
			else
			{
				flag = true;
			}
			if (flag)
			{
				return;
			}
		}
		bool flag2 = ((List<object>)(object)m_townProfiles).Remove((object)a_townProfileInfo);
		SerializationManager instance = Singleton<SerializationManager>.Instance;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002BEC0");
	}

	public void InitTownProfiles(Action a_callback)
	{
		m_activeTownProfileCallback = a_callback;
		SerializationManager instance = Singleton<SerializationManager>.Instance;
		Action a_onFailed = EVENT_OnTownProfileListFail;
		Action<List<TownProfileInfo>> a_onSuccess = EVENT_OnTownProfileListSuccess;
		instance.m_saveLoad.GetTownProfileList(a_onFailed, a_onSuccess);
	}

	private void EVENT_OnTownProfileListSuccess(List<TownProfileInfo> a_obj)
	{
		List<object> townProfiles = (List<object>)(object)m_townProfiles;
		((List<object>)(object)m_townProfiles).InsertRange(townProfiles._size, (IEnumerable<object>)a_obj);
		Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 47 Invalid \"Jump target not found in method: 0x1808E5AF0\"");
		throw new NullReferenceException();
	}

	private void EVENT_OnTownProfileListFail()
	{
		LoadActiveTownProfile();
	}

	private void LoadActiveTownProfile()
	{
		//IL_004a: Expected I4, but got Obj
		SerializationManager instance = Singleton<SerializationManager>.Instance;
		Action<bool> action = null;
		((LoadSaveManager)(object)action).EVENT_OnActiveTownProfileFailed((byte)(int)this != 0);
		Action<string> onSuccess = EVENT_OnActiveTownProfileSucceed;
		instance.LoadOptionsAsync("active.txt", action, onSuccess);
	}

	private void EVENT_OnActiveTownProfileSucceed(string a_name)
	{
		SerializationManager instance = Singleton<SerializationManager>.Instance;
		Action action = EVENT_OnTownProfileFailed;
		Action<TownProfileInfo> action2 = EVENT_OnTownProfileLoaded;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002BE20");
	}

	private void EVENT_OnActiveTownProfileFailed(bool a_value)
	{
		SerializationManager instance = Singleton<SerializationManager>.Instance;
		Action action = EVENT_OnTownProfileFailed;
		Action<TownProfileInfo> action2 = EVENT_OnTownProfileLoaded;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002BE20");
	}

	private void EVENT_OnTownProfileLoaded(TownProfileInfo a_info)
	{
		<ActiveTownProfile>k__BackingField = a_info;
		LoadSaveMetaData();
		Action activeTownProfileCallback = m_activeTownProfileCallback;
		if (m_activeTownProfileCallback != null)
		{
			IntPtr invoke_impl = ((Delegate)activeTownProfileCallback).invoke_impl;
			IntPtr method = ((Delegate)activeTownProfileCallback).method;
			IntPtr method_code = ((Delegate)activeTownProfileCallback).method_code;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v88 @ rax_v3 (System.IntPtr) (should have been resolved before IL gen)");
		}
	}

	private void EVENT_OnTownProfileFailed()
	{
		List<TownProfileInfo> townProfiles = m_townProfiles;
		if (townProfiles._size > 0)
		{
			if (townProfiles._size <= 0)
			{
				System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
				return;
			}
			TownProfileInfo[] items = townProfiles._items;
			<ActiveTownProfile>k__BackingField = items[0];
		}
		LoadSaveMetaData();
		Action activeTownProfileCallback = m_activeTownProfileCallback;
		if (m_activeTownProfileCallback != null)
		{
			IntPtr invoke_impl = ((Delegate)activeTownProfileCallback).invoke_impl;
			IntPtr method = ((Delegate)activeTownProfileCallback).method;
			IntPtr method_code = ((Delegate)activeTownProfileCallback).method_code;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v191 @ rax_v12 (System.IntPtr) (should have been resolved before IL gen)");
		}
	}

	private void OnTownProfileLoadComplete()
	{
		LoadSaveMetaData();
		Action activeTownProfileCallback = m_activeTownProfileCallback;
		if (m_activeTownProfileCallback != null)
		{
			IntPtr invoke_impl = ((Delegate)activeTownProfileCallback).invoke_impl;
			IntPtr method = ((Delegate)activeTownProfileCallback).method;
			IntPtr method_code = ((Delegate)activeTownProfileCallback).method_code;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v16 @ rax_v2 (System.IntPtr) (should have been resolved before IL gen)");
		}
	}

	public unsafe string GetFileName(int a_slotIndex, bool a_autoSave = false)
	{
		//IL_004f: Expected VT, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F28525]");
		if ((nint)0 == 0)
		{
			_ = 1;
		}
		bool flag = !a_autoSave;
		string format = "DWC_Save_{0}{1}";
		if (!flag)
		{
			format = "DWC_Autosave_{0}{1}";
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1829FA8C0");
		string extension = Extension;
		object arg = default;
		System.ParamsArray paramsArray = new System.ParamsArray(arg, extension);
		object obj = default;
		return string.FormatHelper((IFormatProvider)null, format, (System.ParamsArray)(&obj));
	}

	public string GetFileName(SlotRef a_ref)
	{
		//IL_000e: Expected I4, but got VT
		//IL_001c: Expected I4, but got VT
		bool a_autoSave = (byte)(a_ref >> 32) != 0;
		return GetFileName((int)a_ref, a_autoSave);
	}

	public int GetNextValidSaveSlot()
	{
		//IL_00da: Expected I4, but got I8
		//IL_00ed: Expected I4, but got Obj
		SaveMetaData[] saveSlots = m_saveSlots;
		SaveMetaData[] saveSlots2 = m_saveSlots;
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		while (true)
		{
			if (num2 < saveSlots.Length)
			{
				if (num3 < saveSlots2.Length)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v26 @ rcx_v3 (System.Int32)+48+v14 @ r8_v2 (Core.Saving.SaveMetaData[])]");
					if ((nint)0 == 1)
					{
						break;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v26 @ rcx_v3 (System.Int32)+44+v14 @ r8_v2 (Core.Saving.SaveMetaData[])]");
					if ((nint)0 == 3)
					{
						break;
					}
					num3++;
					num += 56;
					num2 = num3;
					continue;
				}
				IndexOutOfRangeException ex = new IndexOutOfRangeException();
				return (int)ex;
			}
			num3 = -1;
			break;
		}
		return num3;
	}

	private void OnSaveBegin()
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F28526]");
		if ((nint)0 == 0)
		{
			_ = 1;
			m_saving = true;
		}
		else
		{
			m_saving = true;
		}
	}

	private void DumpOutput()
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F28527]");
		if ((nint)0 == 0)
		{
			_ = 1;
		}
	}

	public void DumpOutput(string a_fileName)
	{
	}

	private void OnSaveEnd()
	{
		m_saving = false;
	}

	private unsafe Texture2D GetScreenshotIcon()
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_03cd: Expected VT, but got Ref
		//IL_00fc: Expected F4, but got I4
		//IL_0432: Expected Obj, but got I
		//IL_00b6: Expected F4, but got I4
		//IL_0130: Expected VT, but got Ref
		//IL_047a: Expected Obj, but got I
		//IL_07cc: Expected I, but got Obj
		//IL_07cc: Expected I, but got Obj
		//IL_07dd: Expected Obj, but got I4
		//IL_07f3: Expected Obj, but got I4
		//IL_017b: Expected Obj, but got I
		//IL_08d5: Expected I, but got Obj
		//IL_0537: Expected I, but got Obj
		//IL_025b: Expected VT, but got Ref
		//IL_0873: Expected Obj, but got Ref
		//IL_0896: Expected I4, but got Obj
		//IL_05a1: Expected I, but got Obj
		//IL_033e: Expected Obj, but got I
		//IL_071c: Expected I, but got Obj
		//IL_072d: Expected Obj, but got I4
		//IL_0744: Expected Obj, but got I4
		//IL_08af->IL05c1: Incompatible stack heights: 2 vs 0
		//IL_0759->IL08da: Incompatible stack heights: 2 vs 0
		object obj2 = default;
		object obj = (object)(&obj2);
		RenderTexture renderTexture = GameState_Pause.<LastScreenshotRT>k__BackingField;
		GraphicsFormat graphicsFormat = default;
		RenderTexture renderTexture2;
		GraphicsFormat graphicsFormat2;
		object obj6;
		object obj7;
		int num3;
		if ((object)GameState_Pause.<LastScreenshotRT>k__BackingField == null || ((UnityEngine.Object)renderTexture).m_CachedPtr == (IntPtr)0)
		{
			Texture2D screenshotFailedImage = m_screenshotFailedImage;
			GraphicsFormat compatibleFormat = RenderTexture.GetCompatibleFormat(RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
			GraphicsFormat depthStencilFormatLegacy = RenderTexture.GetDepthStencilFormatLegacy(0, false);
			RenderTextureDescriptor renderTextureDescriptor = new RenderTextureDescriptor(256, 256, compatibleFormat, graphicsFormat);
			_ = 0;
			_ = 0;
			_ = 0;
			_ = 0;
			RenderTextureDescriptor desc = (RenderTextureDescriptor)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 112));
			RenderTexture temporary = RenderTexture.GetTemporary(desc);
			RenderTexture.SetActive(temporary);
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v659 @ rcx_v78 (Il2CppMethodInfo)+38]");
			if ((nint)0 == 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B77D0");
			}
			object obj3 = (((object)m_screenshotFailedImage == null) ? null : ((object)(nint)((UnityEngine.Object)screenshotFailedImage).m_CachedPtr));
			nint num2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v787 @ rcx_v79 (Il2CppMethodInfo)+38]");
			if ((nint)0 == 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B77D0");
			}
			object obj4 = (((object)temporary == null) ? null : ((object)(nint)((UnityEngine.Object)temporary).m_CachedPtr));
			Graphics.Blit2_Injected((IntPtr)obj3, (IntPtr)obj4);
			renderTexture2 = temporary;
			object obj5 = 0;
			graphicsFormat2 = compatibleFormat;
			obj6 = null;
			obj7 = 0;
			num3 = 256;
			goto IL_048e;
		}
		if ((object)GameState_Pause.<LastScreenshotRT>k__BackingField != null)
		{
			int width = ((Texture)GameState_Pause.<LastScreenshotRT>k__BackingField).width;
			int height = ((Texture)GameState_Pause.<LastScreenshotRT>k__BackingField).height;
			if (width < height)
			{
				float num4 = (float)width / (float)height;
				float num5 = 1f - num4;
				float num6 = num5 * 0.5f;
				float num7 = 0f;
				float num8 = 1f;
			}
			else
			{
				float num8 = (float)height / (float)width;
				float num9 = 1f - num8;
				float num7 = num9 * 0.5f;
				float num6 = 0f;
				float num4 = 1f;
			}
			GraphicsFormat compatibleFormat2 = RenderTexture.GetCompatibleFormat(RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
			GraphicsFormat depthStencilFormatLegacy2 = RenderTexture.GetDepthStencilFormatLegacy(0, false);
			RenderTextureDescriptor renderTextureDescriptor = new RenderTextureDescriptor(256, 256, compatibleFormat2, graphicsFormat);
			_ = 0;
			_ = 0;
			_ = 0;
			_ = 0;
			RenderTextureDescriptor desc2 = (RenderTextureDescriptor)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 112));
			RenderTexture temporary2 = RenderTexture.GetTemporary(desc2);
			nint num10 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v705 @ rcx_v99 (Il2CppMethodInfo)+38]");
			if ((nint)0 == 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B77D0");
			}
			Material material = (((object)temporary2 == null) ? null : ((Material)(nint)((UnityEngine.Object)temporary2).m_CachedPtr));
			RenderTexture.SetActive_Injected((IntPtr)material);
			Material material2 = s_blitMaterialInst;
			if ((object)s_blitMaterialInst == null || ((UnityEngine.Object)material2).m_CachedPtr == (IntPtr)0)
			{
				Material material3 = new Material(m_screenshotBlitMaterial);
				s_blitMaterialInst = material3;
			}
			if ((object)s_blitMaterialInst != null)
			{
				int num11 = Shader.PropertyToID("_CustomBlitTex");
				s_blitMaterialInst.SetTextureImpl(num11, (Texture)GameState_Pause.<LastScreenshotRT>k__BackingField);
				if ((object)s_blitMaterialInst != null)
				{
					Vector4 value = (Vector4)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 128));
					s_blitMaterialInst.SetVector("_CustomBlitOffsetScale", value);
					object obj8 = s_blitMaterialInst;
					bool flag = (object)s_blitMaterialInst == null;
					nint num12 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1800 @ rcx_v120 (Il2CppMethodInfo)+38]");
					if ((nint)0 == 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B77D0");
					}
					nint num13 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v759 @ rcx_v121 (Il2CppMethodInfo)+38]");
					if ((nint)0 == 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B77D0");
					}
					object obj9 = (((object)temporary2 == null) ? null : ((object)(nint)((UnityEngine.Object)temporary2).m_CachedPtr));
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v612 @ rbx_v28 (System.Object)+10]");
					bool flag2 = (nint)0 == 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v612 @ rbx_v28 (System.Object)+10]");
					Graphics.Internal_BlitMaterial5_Injected((IntPtr)0, (IntPtr)obj9, (IntPtr)0, 0, false);
					renderTexture2 = temporary2;
					object obj5 = 0;
					graphicsFormat2 = GraphicsFormat.None;
					obj6 = null;
					obj7 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v612 @ rbx_v28 (System.Object)+10]");
					num3 = 0;
					goto IL_048e;
				}
			}
		}
		goto IL_05c1;
		IL_0508:
		object obj10 = s_screenshotIconResource;
		if ((object)s_screenshotIconResource != null)
		{
			nint num14 = (nint)obj10;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v1630 @ rdx_v5 (Il2CppClass<System.Object>)+1E8] (should have been resolved before IL gen)");
			object obj11 = default;
			bool flag3 = obj11 == null;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809310]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v352 @ rbx_v6 (System.Object)+10]");
			bool flag4 = (nint)0 == 0;
			object obj12 = (object)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 128));
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v352 @ rbx_v6 (System.Object)+10]");
			Texture2D.ReadPixelsImpl_Injected((IntPtr)0, ref *(Rect*)obj12, 0, 0, (byte)(int)obj7 != 0);
			if ((object)s_screenshotIconResource != null)
			{
				s_screenshotIconResource.Apply(updateMipmaps: true, makeNoLongerReadable: false);
				bool flag5 = (object)renderTexture2 == null;
				nint temp = (nint)obj6;
				if (!flag5)
				{
					temp = ((UnityEngine.Object)renderTexture2).m_CachedPtr;
				}
				RenderTexture.ReleaseTemporary_Injected((IntPtr)temp);
				return s_screenshotIconResource;
			}
		}
		goto IL_05c1;
		IL_048e:
		Texture2D texture2D = s_screenshotIconResource;
		TextureFormat textureFormat;
		if ((object)s_screenshotIconResource != null)
		{
			bool flag6 = ((UnityEngine.Object)texture2D).m_CachedPtr != (IntPtr)0;
			textureFormat = (TextureFormat)graphicsFormat2;
			if (flag6)
			{
				goto IL_0508;
			}
		}
		bool linear = default;
		Texture2D texture2D2 = new Texture2D(256, 256, TextureFormat.RGB24, (byte)graphicsFormat != 0, linear);
		s_screenshotIconResource = texture2D2;
		textureFormat = TextureFormat.RGB24;
		num3 = 256;
		goto IL_0508;
		IL_05c1:
		throw new NullReferenceException();
	}

	public override void DoUpdate(float a_deltaTime)
	{
		//IL_00b5: Expected Obj, but got I4
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Expected Obj, but got Unknown
		base.DoUpdate(a_deltaTime);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C160");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v36 @ rax_v3+60]");
		if ((nint)0 != 2)
		{
			return;
		}
		TryDispatchPendingSaveCommit();
		if (!IsSaveEnabled)
		{
			return;
		}
		UpdateCanDoOnExitAutoSave();
		if (!m_startAutosave)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800103A0");
			object obj2 = default;
			object obj = obj2 ^ obj2;
			object obj3 = obj2 & obj;
			bool flag = (nint)obj3 < 0;
			bool flag2 = (nint)obj2 < 0;
			bool flag3 = obj2 == null;
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"subsd xmm1,xmm0\"");
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"comisd xmm1,qword ptr [184808240h]\"");
			bool flag4 = flag2 == flag;
			object obj4 = !flag4;
			object obj5 = obj4 | flag3;
			if (obj5 == null)
			{
				m_startAutosave = true;
			}
		}
		else if (CanAutoSave())
		{
			int num = AutosaveInternal();
		}
	}

	private bool AutoSavePassesTimerMetric()
	{
		//IL_004f: Expected I4, but got Obj
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800103A0");
		object obj = default;
		bool flag = (nint)obj < 0;
		bool flag2 = obj == null;
		if (!flag2)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"subsd xmm1,xmm0\"");
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"comisd xmm1,qword ptr [184808240h]\"");
			bool flag3 = !flag;
			bool flag4 = !flag2;
			return flag4 & flag3;
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public void FlagAutoSave()
	{
		m_startAutosave = true;
	}

	public int OnExitAutoSave(bool a_forceSave = false)
	{
		//IL_0088: Expected I4, but got I8
		if (IsSaveEnabled && CanAutoSave())
		{
			UpdateCanDoOnExitAutoSave();
			if (m_saveOnExit)
			{
				return AutosaveInternal(a_forceSave);
			}
		}
		return -1;
	}

	public void ClearCanDoOnExitAutoSave()
	{
		//IL_003d: Expected Obj, but got I
		//IL_0064: Expected Obj, but got I
		//IL_009c: Expected Obj, but got I
		Dictionary<int, PositionModule.Component.LevelPosition> cachedStartPlayerPositions = m_cachedStartPlayerPositions;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v32 @ rbx_v1 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Modules.PositionModule+Component+LevelPosition>)+20]");
		if ((nint)0 > (nint)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v32 @ rbx_v1 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Modules.PositionModule+Component+LevelPosition>)+10]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v32 @ rbx_v1 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Modules.PositionModule+Component+LevelPosition>)+10]");
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v60 @ r8_v3+18]");
			Array.Clear((Array)num, 0, 0);
			_ = 0;
			_ = 0;
			_ = 4294967295L;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v32 @ rbx_v1 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Modules.PositionModule+Component+LevelPosition>)+18]");
			nint num2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v32 @ rbx_v1 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Modules.PositionModule+Component+LevelPosition>)+20]");
			Array.Clear((Array)num2, 0, 0);
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v32 @ rbx_v1 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Modules.PositionModule+Component+LevelPosition>)+2C]");
		_ = (nint)0 + (nint)1;
		m_saveOnExit = false;
	}

	public void ClearAllAutosaveFlags()
	{
		m_startAutosave = false;
		ClearCanDoOnExitAutoSave();
	}

	public void SetSaveOnExit()
	{
		m_saveOnExit = true;
	}

	private unsafe void UpdateCanDoOnExitAutoSave()
	{
		//IL_0024: Expected Obj, but got I
		//IL_0039: Expected Obj, but got I
		//IL_0074: Expected I, but got Obj
		//IL_0084: Expected Obj, but got I
		//IL_00c0: Expected Obj, but got I
		//IL_0106: Expected I, but got Obj
		//IL_0169: Expected Obj, but got I
		//IL_036f: Expected I, but got Obj
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Expected Obj, but got Unknown
		//IL_0194: Expected I, but got Obj
		//IL_01ba: Expected Obj, but got I
		//IL_0231: Expected VT, but got Ref
		//IL_0247: Expected I, but got Obj
		//IL_02a4: Expected VT, but got I4
		//IL_02ad: Expected VT, but got I4
		//IL_0305: Expected Obj, but got I4
		//IL_030e: Expected Obj, but got I4
		//IL_03ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f2: Expected Obj, but got Unknown
		//IL_0407: Unknown result type (might be due to invalid IL or missing references)
		//IL_040c: Expected Obj, but got Unknown
		//IL_0434: Expected I, but got Obj
		//IL_0465: Invalid comparison between Obj and F4
		if (m_saveOnExit)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v63 @ rax_v4+90]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v150 @ rcx_v4+40]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v150 @ rcx_v4+40]");
		if ((nint)0 == 0)
		{
			return;
		}
		object obj3 = obj2;
		nint num = (nint)typeof(GameState_Run);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v132 @ rdx_v3 (Il2CppClass<Core.States.GameState_Run>)+130]");
		object obj4 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v136 @ r8_v3+130]");
		nint num2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v132 @ rdx_v3 (Il2CppClass<Core.States.GameState_Run>)+130]");
		if (num2 < 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v136 @ r8_v3+C8]");
		object obj5 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v145 @ rax_v9+FFFFFFF8+v144 @ rax_v8*8]");
		if (0 != (nint)typeof(GameState_Run))
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		nint num3 = unchecked((nint)null);
		object obj6 = default;
		object obj7 = default;
		object obj9 = default;
		object obj12 = default;
		object obj13 = default;
		object obj14 = default;
		PositionModule.Component component3 = default;
		PositionModule.Component component4 = default;
		object obj15 = default;
		object obj17 = default;
		object obj19 = default;
		while (true)
		{
			if (obj6 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v109 @ stack_-110_v4+1C]");
				if (obj7 != null)
				{
					break;
				}
				object obj8 = obj9;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v109 @ stack_-110_v4+18]");
				if ((nint)obj8 >= 0)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v109 @ stack_-110_v4+10]");
				object obj10 = 0;
				object obj11 = obj9 + 1;
				nint num4 = (nint)typeof(PositionModule.Component);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v834 @ rax_v42 (Il2CppClass<Core.Actors.Modules.PositionModule+Component>)+B8]");
				nint num5 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v628 @ rdx_v12+20+v496 @ stack_-108_v3*4]");
				bool flag = ((ComponentCollection<PositionModule.Component>)num5).TryGet(0, out var _);
				bool flag2 = !flag;
				obj9 = obj11;
				if (flag2)
				{
					continue;
				}
				Dictionary<int, PositionModule.Component.LevelPosition> cachedStartPlayerPositions = m_cachedStartPlayerPositions;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v628 @ rdx_v12+20+v729 @ rcx_v20*4]");
				if (!cachedStartPlayerPositions.TryGetValue(0, out var _))
				{
					Dictionary<int, PositionModule.Component.LevelPosition> cachedStartPlayerPositions2 = m_cachedStartPlayerPositions;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v628 @ rdx_v12+20+v729 @ rcx_v20*4]");
					bool flag3 = cachedStartPlayerPositions2.TryInsert(0, (PositionModule.Component.LevelPosition)(&obj12), System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
					obj9 = obj11;
					num3 = (nint)m_cachedStartPlayerPositions;
					continue;
				}
				if (obj13 == null)
				{
					PositionModule.Component component;
					PositionModule.Component component2;
					if (obj14 == null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
						component = (PositionModule.Component)0;
						component2 = (PositionModule.Component)0;
					}
					else
					{
						component = component3;
						component2 = component4;
					}
					object obj16;
					object obj18;
					if (obj15 == null)
					{
						obj16 = obj17;
						obj18 = obj19;
					}
					else
					{
						obj16 = 0;
						obj18 = 0;
					}
					object obj20 = component2 - obj18;
					object obj21 = obj20 * obj20;
					object obj22 = component - obj16;
					object obj23 = obj22 * obj22;
					object obj24 = obj23 + obj21;
					num3 = (nint)typeof(PositionModule.Component);
					bool flag4 = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj24) <= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)s_autoSaveMinPlayerMoveDistanceSq);
					obj9 = obj11;
					if (flag4)
					{
						continue;
					}
					m_saveOnExit = true;
					return;
				}
				m_saveOnExit = true;
				return;
			}
			throw new NullReferenceException();
		}
		bool flag5 = obj6 == null;
		num3 = 0;
		if (!flag5)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v109 @ stack_-110_v4+1C]");
			if (obj7 == null)
			{
				return;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			num3 = unchecked((nint)null);
		}
		throw new NullReferenceException();
	}

	private bool CanDoOnExitAutoSave()
	{
		UpdateCanDoOnExitAutoSave();
		return m_saveOnExit;
	}

	public bool CanAutoSave()
	{
		//IL_0422: Expected I4, but got Obj
		//IL_00b5: Expected Obj, but got I
		//IL_00ea: Expected Obj, but got I
		//IL_0217: Expected I, but got Obj
		//IL_023b: Expected I, but got Obj
		//IL_0253: Expected Obj, but got I
		//IL_027f: Expected I, but got Obj
		//IL_015f: Expected I, but got Obj
		//IL_0177: Expected Obj, but got I
		//IL_02a5: Expected Obj, but got I
		//IL_02cf: Expected I, but got Obj
		//IL_02df: Expected Obj, but got I
		//IL_01b3: Expected Obj, but got I
		//IL_01df: Expected Obj, but got I
		object obj4;
		UIManager uIManager3;
		nint num3;
		UIManager uIManager4;
		if (IsSaveEnabled)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180728AC0");
			object obj = default;
			if ((nint)obj != 2)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
				PlayerManager playerManager = default;
				if ((object)playerManager != null)
				{
					if (!playerManager.IsPlayer1Local())
					{
						goto IL_01ed;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
					object obj2 = default;
					if (obj2 != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v273 @ rax_v11+90]");
						object obj3 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v273 @ rax_v11+90]");
						if ((nint)0 != 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v279 @ rbx_v5+40]");
							obj4 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BCE0");
							UIManager uIManager = default;
							if ((object)uIManager != null)
							{
								if (!uIManager.CanPause)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v279 @ rbx_v5+40]");
									if ((nint)0 != 0)
									{
										nint num = (nint)typeof(GameState_Run_Out);
										object obj5 = obj4;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ rdx_v11 (Il2CppClass<Core.States.GameState_Run_Out>)+130]");
										UIManager uIManager2 = (UIManager)0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v70 @ r8_v7+130]");
										nint num2 = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ rdx_v11 (Il2CppClass<Core.States.GameState_Run_Out>)+130]");
										if (num2 >= 0)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v70 @ r8_v7+C8]");
											object obj6 = 0;
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v82 @ rax_v28+FFFFFFF8+v86 @ rax_v27 (Core.UI.UIManager)*8]");
											bool flag = 0 == (nint)typeof(GameState_Run_Out);
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ rdx_v11 (Il2CppClass<Core.States.GameState_Run_Out>)+130]");
											uIManager3 = (UIManager)0;
											if (flag)
											{
												goto IL_022d;
											}
										}
									}
									goto IL_01ed;
								}
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v279 @ rbx_v5+40]");
								bool flag2 = (nint)0 == 0;
								uIManager3 = uIManager;
								num3 = unchecked((nint)null);
								uIManager4 = uIManager;
								if (!flag2)
								{
									goto IL_022d;
								}
								goto IL_02ed;
							}
						}
					}
				}
				goto IL_0414;
			}
		}
		goto IL_01ed;
		IL_022d:
		nint num4 = (nint)typeof(GameState_Cinematic);
		object obj7 = obj4;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ rdx_v10 (Il2CppClass<Core.States.GameState_Cinematic>)+130]");
		UIManager uIManager5 = (UIManager)0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v72 @ r8_v3+130]");
		nint num5 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ rdx_v10 (Il2CppClass<Core.States.GameState_Cinematic>)+130]");
		bool flag3 = num5 < 0;
		num3 = (nint)typeof(GameState_Cinematic);
		uIManager4 = uIManager3;
		if (!flag3)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v72 @ r8_v3+C8]");
			object obj8 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rax_v26+FFFFFFF8+v386 @ rax_v25 (Core.UI.UIManager)*8]");
			bool flag4 = 0 == (nint)typeof(GameState_Cinematic);
			num3 = (nint)typeof(GameState_Cinematic);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ rdx_v10 (Il2CppClass<Core.States.GameState_Cinematic>)+130]");
			uIManager4 = (UIManager)0;
			if (flag4)
			{
				goto IL_01ed;
			}
		}
		goto IL_02ed;
		IL_02ed:
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		object obj9 = default;
		if (obj9 != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v88 @ rax_v15+98]");
			if ((nint)0 <= (nint)0)
			{
				goto IL_01ed;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180728B20");
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
			PlayerManager playerManager2 = default;
			if ((object)playerManager2 != null)
			{
				Actor localPrimaryPlayer = playerManager2.LocalPrimaryPlayer;
				object obj10 = default;
				if (localPrimaryPlayer != null && obj10 != null)
				{
					object obj11 = default;
					if (!((ComponentCollection<DialogueModule.Component>)(object)playerManager2).TryGet(localPrimaryPlayer.m_id, out DialogueModule.Component _) || (nint)obj11 <= 0)
					{
						return true;
					}
					goto IL_01ed;
				}
			}
		}
		goto IL_0414;
		IL_0414:
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
		IL_01ed:
		return false;
	}

	private void OnAutosaveSuccess()
	{
		m_saving = false;
		LoadSaveMetaData();
		RefreshActiveProfileMeta();
		if (SaveComplete != null)
		{
			SaveComplete.Invoke(a_1: true);
		}
		if (OnAutoSaveEnd != null)
		{
			OnAutoSaveEnd.Invoke();
		}
	}

	private void OnAutosaveFail(bool a_displayMessage)
	{
		m_saving = false;
		if (SaveComplete != null)
		{
			SaveComplete.Invoke(a_1: false);
		}
		if (OnAutoSaveEnd != null)
		{
			OnAutoSaveEnd.Invoke();
		}
	}

	private unsafe int AutosaveInternal(bool a_forceSave = false)
	{
		//IL_030b: Expected I4, but got Obj
		//IL_0017: Expected F4, but got I
		//IL_011b: Expected Obj, but got I4
		//IL_0128: Expected I4, but got I8
		//IL_013a: Expected Obj, but got I4
		//IL_0291: Expected I4, but got Obj
		//IL_01a7: Expected Obj, but got I4
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Expected Obj, but got Unknown
		//IL_01c4: Expected VT, but got Obj
		//IL_01cd: Expected Ref, but got VT
		//IL_0233: Expected Obj, but got I4
		//IL_0397: Unknown result type (might be due to invalid IL or missing references)
		//IL_039c: Expected Obj, but got Unknown
		//IL_0217: Expected I, but got Obj
		//IL_021c: Expected I, but got Obj
		m_startAutosave = false;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800103A0");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v45 @ rax_v2+64]");
			m_lastAutosaveTime = 0f;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F28526]");
			if ((nint)0 == 0)
			{
				_ = 1;
			}
			TownProfileInfo townProfileInfo = <ActiveTownProfile>k__BackingField;
			m_saving = true;
			if (<ActiveTownProfile>k__BackingField != null && townProfileInfo.m_isPendingProfile)
			{
				m_pendingSaveType = EPendingSave.Auto;
				m_pendingAutosaveIsForced = a_forceSave;
				SerializationManager instance = Singleton<SerializationManager>.Instance;
				if (instance != null)
				{
					Action action = OnTownProfileCreate_Failed;
					Action<TownProfileInfo> action2 = OnTownProfileCreate_Success;
					if (instance.m_saveLoad != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002BD80");
						return 0;
					}
				}
			}
			else
			{
				SaveMetaData[] autoSaveSlots = m_autoSaveSlots;
				DateTime dateTime = DateTime.UnixEpoch;
				if (m_autoSaveSlots != null)
				{
					object obj2 = 1;
					int num = -1;
					int num2 = 0;
					object obj3 = 0;
					int num3 = 0;
					nint num4 = default;
					while (true)
					{
						nint num5;
						if (num3 < autoSaveSlots.Length)
						{
							SaveMetaData[] autoSaveSlots2 = m_autoSaveSlots;
							if (m_autoSaveSlots == null)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v103 @ r14_v5+44+v114 @ rax_v23 (Core.Saving.SaveMetaData[])]");
							if ((nint)0 == 0)
							{
								object obj4 = num2 * 56;
								object obj5 = m_autoSaveSlots + 32;
								SaveMetaData saveMetaData = (SaveMetaData)(obj4 + obj5);
								DateTime dateTime2 = ((SaveMetaData*)saveMetaData)->DateTime;
								if (obj2 == null)
								{
									bool flag = dateTime2 < dateTime;
									bool flag2 = !flag;
									num4 = unchecked((nint)null);
									num5 = unchecked((nint)null);
									if (flag2)
									{
										goto IL_0376;
									}
								}
								obj2 = 0;
								num = num2;
								dateTime = dateTime2;
								num5 = num4;
								goto IL_0376;
							}
							num = num2;
						}
						string fileName = GetFileName(num, a_autoSave: true);
						if (OnAutoSaveStart != null)
						{
							OnAutoSaveStart.Invoke();
						}
						Action<bool> action3 = null;
						((LoadSaveManager)(object)action3).OnAutosaveFail((byte)(int)this != 0);
						Action a_onSuccess = OnAutosaveSuccess;
						SaveInternal(fileName, action3, a_onSuccess);
						return num;
						IL_0376:
						autoSaveSlots = m_autoSaveSlots;
						num2++;
						obj3 += 56;
						if (m_autoSaveSlots == null)
						{
							break;
						}
						num4 = num5;
						num3 = num2;
					}
				}
			}
		}
		NullReferenceException ex = new NullReferenceException();
		return (int)ex;
	}

	public void Save(SlotRef a_ref)
	{
		//IL_00b9: Invalid comparison between VT and I4
		//IL_00ca: Expected I4, but got VT
		//IL_0211: Expected I4, but got Obj
		object obj = default;
		if (obj == null)
		{
			TownProfileInfo townProfileInfo = <ActiveTownProfile>k__BackingField;
			if (<ActiveTownProfile>k__BackingField != null && townProfileInfo.m_isPendingProfile)
			{
				OnSaveBegin();
				m_pendingSaveType = EPendingSave.Manual;
				m_pendingSaveRef = a_ref;
				SerializationManager instance = Singleton<SerializationManager>.Instance;
				Action action = OnTownProfileCreate_Failed;
				Action<TownProfileInfo> action2 = OnTownProfileCreate_Success;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002BD80");
				return;
			}
			bool flag = a_ref != (SlotRef)(object)(-1);
			int a_slotIndex = (int)a_ref;
			if (!flag)
			{
				int nextValidSaveSlot = GetNextValidSaveSlot();
				bool flag2 = nextValidSaveSlot == -1;
				a_slotIndex = nextValidSaveSlot;
				if (flag2)
				{
					Exception ex = new Exception("No empty save slots");
					ex..ctor("No empty save slots");
					throw ex;
				}
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F28526]");
			if ((nint)0 == 0)
			{
				_ = 1;
			}
			m_saving = true;
			string fileName = GetFileName(a_slotIndex);
			Action<bool> action3 = null;
			((LoadSaveManager)(object)action3).OnSaveFail((byte)(int)this != 0);
			Action a_onSuccess = OnSaveSuccess;
			SaveInternal(fileName, action3, a_onSuccess);
			return;
		}
		Exception ex2 = new Exception("Can not save over autosave slots");
		throw ex2;
	}

	private void OnTownProfileCreate_Success(TownProfileInfo a_info)
	{
		//IL_0031: Expected I4, but got Obj
		a_info.m_isPendingProfile = false;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800116D0");
		Action<bool> action = null;
		((LoadSaveManager)(object)action).OnSetActiveTownProfile_Failed((byte)(int)this != 0);
		Action a_onSuccess = OnSetActiveTownProfile_Success;
		LoadSaveManager loadSaveManager = default;
		loadSaveManager.SetActiveTownProfile(a_info, action, a_onSuccess);
	}

	private void OnTownProfileCreate_Failed()
	{
		if (m_pendingSaveType == EPendingSave.Auto)
		{
			OnAutosaveFail(a_displayMessage: false);
		}
		else if (m_pendingSaveType == EPendingSave.Manual)
		{
			m_saving = false;
			if (SaveComplete != null)
			{
				SaveComplete.Invoke(a_1: false);
			}
		}
	}

	private void OnSetActiveTownProfile_Success()
	{
		if (m_pendingSaveType == EPendingSave.Auto)
		{
			int num = AutosaveInternal(m_pendingAutosaveIsForced);
		}
		else if (m_pendingSaveType == EPendingSave.Manual)
		{
			Save(m_pendingSaveRef);
		}
	}

	private void OnSetActiveTownProfile_Failed(bool a_msg)
	{
		if (m_pendingSaveType == EPendingSave.Auto)
		{
			OnAutosaveFail(a_displayMessage: false);
		}
		else if (m_pendingSaveType == EPendingSave.Manual)
		{
			m_saving = false;
			if (SaveComplete != null)
			{
				SaveComplete.Invoke(a_1: false);
			}
		}
	}

	public void ClearPendingSaves()
	{
		//IL_000b: Expected VT, but got I4
		m_pendingSaveCommit = (PendingSaveCommit)0;
		_ = 0;
		_ = 0;
		if (m_saveCommitState == SaveCommitState.Queued)
		{
			m_saveCommitState = SaveCommitState.None;
		}
		else if (m_saveCommitState == SaveCommitState.WritingQueued)
		{
			m_saveCommitState = SaveCommitState.Writing;
		}
	}

	private unsafe void SaveInternal(string fileName, Action<bool> a_onFailed, Action a_onSuccess)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_01dc: Expected VT, but got Ref
		//IL_020a: Expected Ref, but got VT
		//IL_0218: Expected Obj, but got Ref
		//IL_0255: Expected VT, but got Obj
		//IL_0047: Expected I, but got Obj
		//IL_011b: Expected VT, but got I
		//IL_02b5: Expected Obj, but got I4
		//IL_02c4: Expected VT, but got Obj
		object obj2 = default;
		object obj = (object)(&obj2);
		if (m_saveCommitState != SaveCommitState.Queued && m_saveCommitState != SaveCommitState.WritingQueued)
		{
			SaveMetaData saveMetaData = (SaveMetaData)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 121));
			_ = 0;
			_ = 0;
			_ = 0;
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+27]");
			_ = 0;
			((SaveMetaData*)saveMetaData)->Generate();
			object obj3 = (object)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 9));
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-79]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-69]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-59]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-49]");
			_ = 0;
			object obj4 = (SaveMetaData)obj3;
			string s = JsonUtility.ToJson(obj4, prettyPrint: false);
			Encoding uTF = Encoding.UTF8;
			nint num = (nint)uTF;
			byte[] bytes = uTF.GetBytes(s);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-79]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-69]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-59]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-49]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C160");
			SerializationManager instance = Singleton<SerializationManager>.Instance;
			SerializerWrite writeSerializer = instance.GetWriteSerializer(0);
			RuntimeManager runtimeManager = default;
			runtimeManager.Serialize((Serializer)writeSerializer, true);
			m_lastSaveFileName = fileName;
			if (<ActiveTownProfile>k__BackingField != null)
			{
				TownProfileInfo townProfileInfo = <ActiveTownProfile>k__BackingField;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-41]");
				townProfileInfo.LastSaveMeta = (SaveMetaData)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-31]");
				_ = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-21]");
				_ = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-11]");
				_ = 0;
			}
			int s_captureRequestId = FinalCustomPostProcessFeature.s_captureRequestId + 1;
			FinalCustomPostProcessFeature.s_captureRequestId = s_captureRequestId;
			FinalCustomPostProcessFeature.s_captureThumbnailRequested = true;
			object obj5 = Time.frameCount;
			m_pendingSaveCommit = (PendingSaveCommit)fileName;
			_ = FinalCustomPostProcessFeature.s_captureRequestId;
			bool flag = m_saveCommitState == SaveCommitState.Writing;
			SaveCommitState saveCommitState = SaveCommitState.WritingQueued;
			if (!flag)
			{
				saveCommitState = SaveCommitState.Queued;
			}
			m_saveCommitState = saveCommitState;
		}
		else if (a_onFailed != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [a_onFailed @ r8 (System.Action`1<System.Boolean>)+18] (should have been resolved before IL gen)");
		}
	}

	private unsafe void TryDispatchPendingSaveCommit()
	{
		//IL_029d: Expected VT, but got I4
		//IL_02de: Expected I4, but got Obj
		//IL_0373: Expected Obj, but got I4
		//IL_0383: Unknown result type (might be due to invalid IL or missing references)
		//IL_0388: Expected Obj, but got Unknown
		//IL_032c: Expected Obj, but got I
		//IL_032c: Expected Obj, but got VT
		//IL_0050: Invalid comparison between VT and I4
		//IL_006c: Expected I, but got Obj
		//IL_00cd: Expected I, but got Obj
		//IL_012e: Expected I, but got Obj
		//IL_018f: Expected I, but got Obj
		//IL_0247: Expected VT, but got Ref
		//IL_01f9: Expected I, but got Obj
		//IL_008f->IL008f: Incompatible stack heights: 1 vs 0
		//IL_00f0->IL00f0: Incompatible stack heights: 1 vs 0
		//IL_0151->IL0151: Incompatible stack heights: 1 vs 0
		//IL_01b2->IL01b2: Incompatible stack heights: 1 vs 0
		//IL_021c->IL021c: Incompatible stack heights: 1 vs 0
		<>c__DisplayClass114_0 CS$<>8__locals5 = new <>c__DisplayClass114_0();
		CS$<>8__locals5.<>4__this = this;
		if (m_saveCommitState != SaveCommitState.Queued)
		{
			return;
		}
		int s_lastCompletedCaptureId = FinalCustomPostProcessFeature.s_lastCompletedCaptureId;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Saving.LoadSaveManager)+128]");
		if ((nint)s_lastCompletedCaptureId < (nint)0)
		{
			object obj = Time.frameCount;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Saving.LoadSaveManager)+12C]");
			object obj2 = obj - 0;
			if ((nint)obj2 < 8)
			{
				return;
			}
			object[] array = new object[5];
			if (m_pendingSaveCommit != (PendingSaveCommit)(object)0)
			{
				nint num = (nint)array;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
				object obj3 = default;
				bool flag = obj3 == null;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
			object obj4 = default;
			if (obj4 != null)
			{
				nint num2 = (nint)array;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
				object obj5 = default;
				bool flag2 = obj5 == null;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
			object obj6 = default;
			if (obj6 != null)
			{
				nint num3 = (nint)array;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
				object obj7 = default;
				bool flag3 = obj7 == null;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
			object obj8 = default;
			if (obj8 != null)
			{
				nint num4 = (nint)array;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
				object obj9 = default;
				bool flag4 = obj9 == null;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
			int frameCount = Time.frameCount;
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
			object obj10 = default;
			if (obj10 != null)
			{
				nint num5 = (nint)array;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
				object obj11 = default;
				bool flag5 = obj11 == null;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
			System.ParamsArray paramsArray = new System.ParamsArray(array);
			object obj12 = default;
			string a_message = string.FormatHelper((IFormatProvider)null, "ERROR: Thumbnail capture for save '{0}' did not run within {1} frames (requested id={2}, last completed={3}, dispatch frame={4}). Committing save with stale or fallback thumbnail.", (System.ParamsArray)(&obj12));
			Log.Error(LogFilters.Save, a_message);
		}
		CS$<>8__locals5.commit = m_pendingSaveCommit;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Saving.LoadSaveManager)+118]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Saving.LoadSaveManager)+128]");
		_ = 0;
		m_pendingSaveCommit = (PendingSaveCommit)0;
		_ = 0;
		_ = 0;
		Texture2D screenshotIcon = GetScreenshotIcon();
		m_saveCommitState = SaveCommitState.Writing;
		SerializationManager instance = Singleton<SerializationManager>.Instance;
		Action<bool> action = null;
		((<>c__DisplayClass114_0)(object)action).<TryDispatchPendingSaveCommit>b__0((byte)(int)CS$<>8__locals5 != 0);
		Action action2 = () =>
		{
			//IL_0022: Expected Obj, but got I4
			//IL_004e: Expected Obj, but got I
			//IL_0083: Expected Obj, but got I
			//IL_0093: Expected Obj, but got I
			//IL_00a3: Expected Obj, but got I
			LoadSaveManager loadSaveManager = CS$<>8__locals5.<>4__this;
			object obj13 = loadSaveManager.m_saveCommitState - 3;
			bool saveCommitState = obj13 == null;
			loadSaveManager.m_saveCommitState = (saveCommitState ? SaveCommitState.Queued : SaveCommitState.None);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Saving.LoadSaveManager+<>c__DisplayClass114_0)+30]");
			object obj14 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Saving.LoadSaveManager+<>c__DisplayClass114_0)+30]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v24 @ rcx_v1+18]");
				object obj15 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v24 @ rcx_v1+28]");
				object obj16 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v24 @ rcx_v1+40]");
				object obj17 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v42 @ rax_v4 (should have been resolved before IL gen)");
			}
		};
		PendingSaveCommit commit = CS$<>8__locals5.commit;
		TownProfileInfo a_townProfile = <ActiveTownProfile>k__BackingField;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v47 @ rax_v2 (Core.Saving.LoadSaveManager+<>c__DisplayClass114_0)+20]");
		Texture2D a_icon = default;
		Action<bool> a_onFailed = default;
		Action a_onSuccess = default;
		instance.SaveAsync((string)commit, a_townProfile, (byte[])0, a_icon, a_onFailed, a_onSuccess);
	}

	private void OnSaveCommitWriteEnd()
	{
		//IL_0010: Expected Obj, but got I4
		object obj = m_saveCommitState - 3;
		bool saveCommitState = obj == null;
		m_saveCommitState = (saveCommitState ? SaveCommitState.Queued : SaveCommitState.None);
	}

	private void OnSaveSuccess()
	{
		m_saving = false;
		LoadSaveMetaData();
		RefreshActiveProfileMeta();
		if (SaveComplete != null)
		{
			SaveComplete.Invoke(a_1: true);
		}
	}

	private void OnSaveFail(bool a_displayMessage)
	{
		m_saving = false;
		if (SaveComplete != null)
		{
			SaveComplete.Invoke(a_1: false);
		}
	}

	private void OnLoadBegin()
	{
		m_loading = true;
	}

	private void OnLoadEnd()
	{
		m_loading = false;
	}

	public bool BeginLoadLatest()
	{
		//IL_0025: Invalid comparison between VT and I4
		bool flag = TryGetLatestSlotRef(out var a_ref);
		if (!flag && a_ref != (SlotRef)(object)(-1))
		{
			return flag;
		}
		BeginLoad(a_ref);
		return true;
	}

	public void BeginLoad(SlotRef a_ref)
	{
		//IL_006b: Expected Obj, but got I
		//IL_004a: Expected Obj, but got I
		m_pendingLoad = a_ref;
		m_loading = true;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C160");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rax_v2+60]");
		if ((nint)0 != 2)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v63 @ rax_v7+90]");
			((MonoStateMachine)0).SetState<GameState_Load>();
		}
		else
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v64 @ rax_v5+90]");
			((MonoStateMachine)0).SetState<GameState_Run_Out>();
		}
	}

	public unsafe bool TryGetLatestSlotRef(out SlotRef a_ref)
	{
		//IL_002a: Expected Obj, but got I8
		//IL_0033: Expected Obj, but got I4
		//IL_003c: Expected Obj, but got I4
		//IL_0045: Expected Obj, but got I4
		//IL_014d: Expected Obj, but got I4
		//IL_0156: Expected Obj, but got I4
		//IL_015f: Expected Obj, but got I4
		//IL_02b3: Expected I4, but got Obj
		//IL_02c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cb: Expected Obj, but got Unknown
		//IL_02d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d9: Expected Obj, but got Unknown
		//IL_031c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0321: Expected Obj, but got Unknown
		//IL_032a: Unknown result type (might be due to invalid IL or missing references)
		//IL_032f: Expected Obj, but got Unknown
		//IL_00c2: Expected I8, but got I
		//IL_01dc: Expected I8, but got I
		//IL_010c: Expected I8, but got I
		//IL_0226: Expected I8, but got I
		SaveMetaData[] saveSlots = m_saveSlots;
		DateTime dateTime = DateTime.UnixEpoch;
		object obj = 4294967295L;
		object obj2 = 0;
		object obj3 = 0;
		object obj4 = 0;
		while (true)
		{
			if ((nint)obj4 < saveSlots.Length)
			{
				SaveMetaData[] saveSlots2 = m_saveSlots;
				if ((nint)obj3 >= saveSlots2.Length)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm1,4\"");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v123 @ r14_v4+40+v144 @ rax_v33 (Core.Saving.SaveMetaData[])]");
				if ((nint)0 == 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v123 @ r14_v4+20+v144 @ rax_v33 (Core.Saving.SaveMetaData[])]");
					DateTime dateTime2 = DateTime.FromFileTime(0L);
					if (dateTime2 > dateTime)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v123 @ r14_v4+20+v144 @ rax_v33 (Core.Saving.SaveMetaData[])]");
						DateTime dateTime3 = DateTime.FromFileTime(0L);
						obj = obj3;
						dateTime = dateTime3;
					}
				}
				saveSlots = m_saveSlots;
				obj3++;
				obj2 += 56;
				obj4 = obj3;
				continue;
			}
			SaveMetaData[] autoSaveSlots = m_autoSaveSlots;
			object obj5 = 0;
			object obj6 = 0;
			object obj7 = 0;
			while (true)
			{
				if ((nint)obj7 < autoSaveSlots.Length)
				{
					SaveMetaData[] autoSaveSlots2 = m_autoSaveSlots;
					if ((nint)obj6 >= autoSaveSlots2.Length)
					{
						break;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm1,4\"");
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v124 @ r14_v6+40+v146 @ rax_v16 (Core.Saving.SaveMetaData[])]");
					if ((nint)0 == 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v124 @ r14_v6+20+v146 @ rax_v16 (Core.Saving.SaveMetaData[])]");
						DateTime dateTime4 = DateTime.FromFileTime(0L);
						if (dateTime4 > dateTime)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v124 @ r14_v6+20+v146 @ rax_v16 (Core.Saving.SaveMetaData[])]");
							DateTime dateTime5 = DateTime.FromFileTime(0L);
							obj = obj6;
							dateTime = dateTime5;
						}
					}
					autoSaveSlots = m_autoSaveSlots;
					obj6++;
					obj5 += 56;
					bool flag = m_autoSaveSlots != null;
					obj7 = obj6;
					if (!flag)
					{
						throw new NullReferenceException();
					}
					continue;
				}
				ref SlotRef reference;
				if ((nint)obj < 0)
				{
					reference = ref *(SlotRef*)null;
					return false;
				}
				reference = ref *(SlotRef*)obj;
				return true;
			}
			break;
		}
		IndexOutOfRangeException ex = new IndexOutOfRangeException();
		return (byte)(int)ex != 0;
	}

	public unsafe void ExecutePendingLoad()
	{
		//IL_0065: Expected I4, but got VT
		//IL_0075: Expected I4, but got VT
		SerializationManager instance = Singleton<SerializationManager>.Instance;
		bool a_autoSave = (byte)(m_pendingLoad >> 32) != 0;
		string fileName = GetFileName((int)m_pendingLoad, a_autoSave);
		Action<SaveErrorCode> action = OnLoadFailed;
		action..ctor((object)this, (IntPtr)(nint)__ldftn(LoadSaveManager.OnLoadFailed));
		Action<byte[], Texture2D> action2 = OnLoadSuccess;
		Action<byte[], Texture2D> onSuccess = default;
		instance.LoadAsync(fileName, <ActiveTownProfile>k__BackingField, action, onSuccess);
	}

	private unsafe void OnLoadSuccess(byte[] a_bytes, Texture2D a_icon)
	{
		//IL_0015: Expected Obj, but got I
		//IL_0060: Expected I, but got Obj
		//IL_007d: Expected Obj, but got I
		//IL_00b9: Expected Obj, but got I
		//IL_0162: Expected I, but got Obj
		//IL_01c2: Expected Obj, but got I
		//IL_01f8: Expected Obj, but got I
		m_loading = false;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v39 @ rax_v2+90]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v56 @ rdx_v5+40]");
		bool flag = false;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v56 @ rdx_v5+40]");
		bool flag2 = (byte)(~(nuint)0u) != 0;
		bool flag3 = false;
		bool flag5;
		if (!flag2)
		{
			nint num = (nint)typeof(GameState_Load);
			nint num2 = (((bool*)(flag ? 1 : 0))->m_value ? 1 : 0);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v170 @ r8_v8 (Il2CppClass<Core.States.GameState_Load>)+130]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v70 @ r9_v3 (Il2CppMethodInfo)+130]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v170 @ r8_v8 (Il2CppClass<Core.States.GameState_Load>)+130]");
			if (num3 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v70 @ r9_v3 (Il2CppMethodInfo)+C8]");
				object obj3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v274 @ rax_v51+FFFFFFF8+v172 @ rax_v47*8]");
				bool flag4 = 0 == (nint)typeof(GameState_Load);
				flag5 = true;
				if (flag4)
				{
					goto IL_0235;
				}
			}
			flag5 = false;
			goto IL_0235;
		}
		goto IL_026a;
		IL_0235:
		bool flag6 = !flag5;
		Texture2D typeFromHandle = (Texture2D)(object)typeof(GameState_Load);
		flag3 = false;
		if (!flag6)
		{
			typeFromHandle = (Texture2D)(object)typeof(GameState_Load);
			flag3 = flag;
		}
		goto IL_026a;
		IL_026a:
		if (flag3)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v186 @ rdi_v4 (System.Boolean)+10]");
			if ((nint)0 != 0)
			{
				bool flag7 = LoadComplete == null;
				nint num4 = (nint)typeFromHandle;
				if (!flag7)
				{
					LoadComplete.Invoke(a_1: true);
					num4 = 0;
					flag = true;
				}
				_ = m_pendingLoad;
				GameModeData.Instance activeGameMode = GameState_Run_In.GetActiveGameMode();
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800116D0");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v83 @ rax_v22+E8]");
				WorldData data = ((TownProfileInfo)0).Data;
				activeGameMode..ctor(data);
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v85 @ rax_v25+90]");
				((MonoStateMachine)0).SetState<GameState_Run_In>();
				m_pendingLoad = EmptySlotRef;
				return;
			}
		}
		Exception ex = new Exception("Error, attempting to load game, but not in load state");
		ex..ctor("Error, attempting to load game, but not in load state");
		throw ex;
	}

	private unsafe void OnLoadFailed(SaveErrorCode a_errorCode)
	{
		//IL_0106: Expected Obj, but got I4
		//IL_00f3: Expected VT, but got Ref
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Expected Obj, but got Unknown
		//IL_00d1: Expected native int or pointer, but got VT
		//IL_00e5: Expected I4, but got Obj
		//IL_00a0: Expected VT, but got Ref
		//IL_0072: Expected VT, but got Ref
		//IL_005b: Expected VT, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F2853C]");
		if ((nint)0 == 0)
		{
			_ = 1;
		}
		object obj = a_errorCode - 1;
		bool flag = a_errorCode == SaveErrorCode.Error_Corrupted;
		string a_key;
		LocalizedString localizedString;
		object obj3 = default;
		if (!flag)
		{
			object obj2 = obj - 1;
			if (!flag)
			{
				if ((nint)obj2 != 1)
				{
					a_key = "LoadSave/ErrorCodes/Default";
					localizedString = (LocalizedString)(&obj3);
				}
				else
				{
					a_key = "LoadSave/ErrorCodes/Error_File_Not_Found";
					localizedString = (LocalizedString)(&obj3);
				}
				goto IL_00c9;
			}
			a_key = "LoadSave/ErrorCodes/Error_Invalid_Version";
		}
		else
		{
			a_key = "LoadSave/ErrorCodes/Error_Corrupted";
		}
		localizedString = (LocalizedString)(&obj3);
		goto IL_00c9;
		IL_00c9:
		System.Runtime.CompilerServices.Unsafe.Write((void*)(nint)localizedString, new LocalizedString(a_key));
		Action<int> action = null;
		((LoadSaveManager)(object)action).EVENT_OnDismissFailedPrompt((int)this);
		UIMenu_Prompt.CreateAlert((LocalizedString)(&obj3), action);
	}

	private unsafe LocalizedString GetStringForErrorCode(SaveErrorCode a_code)
	{
		//IL_00c4: Expected Obj, but got I4
		//IL_00d2: Expected VT, but got I4
		//IL_00cd: Expected native int or pointer, but got VT
		//IL_00d7: Expected native int or pointer, but got VT
		//IL_012b: Expected VT, but got Ref
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Expected Obj, but got Unknown
		//IL_0101: Expected native int or pointer, but got VT
		//IL_010e: Expected native int or pointer, but got VT
		//IL_0118: Expected native int or pointer, but got VT
		//IL_0095: Expected VT, but got Ref
		//IL_007e: Expected VT, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F2853C]");
		if ((nint)0 == 0)
		{
			_ = 1;
		}
		object obj = a_code - 1;
		LocalizedString localizedString = default;
		System.Runtime.CompilerServices.Unsafe.Write(&((LocalizedString*)(nint)localizedString)->m_uid, (UID)0);
		System.Runtime.CompilerServices.Unsafe.Write(&((LocalizedString*)(nint)localizedString)->m_localizedParameters, null);
		bool flag = a_code == SaveErrorCode.Error_Corrupted;
		string a_key;
		LocalizedString localizedString2;
		UID uid = default;
		if (!flag)
		{
			object obj2 = obj - 1;
			if (!flag)
			{
				if ((nint)obj2 != 1)
				{
					a_key = "LoadSave/ErrorCodes/Default";
					localizedString2 = (LocalizedString)(&uid);
				}
				else
				{
					a_key = "LoadSave/ErrorCodes/Error_File_Not_Found";
					localizedString2 = (LocalizedString)(&uid);
				}
				goto IL_00f9;
			}
			a_key = "LoadSave/ErrorCodes/Error_Invalid_Version";
		}
		else
		{
			a_key = "LoadSave/ErrorCodes/Error_Corrupted";
		}
		localizedString2 = (LocalizedString)(&uid);
		goto IL_00f9;
		IL_00f9:
		System.Runtime.CompilerServices.Unsafe.Write((void*)(nint)localizedString2, new LocalizedString(a_key));
		System.Runtime.CompilerServices.Unsafe.Write(&((LocalizedString*)(nint)localizedString)->m_uid, uid);
		System.Runtime.CompilerServices.Unsafe.Write(&((LocalizedString*)(nint)localizedString)->m_localizedParameters, null);
		return localizedString;
	}

	private void EVENT_OnDismissFailedPrompt(int a_result)
	{
		//IL_0015: Expected Obj, but got I
		//IL_002a: Expected Obj, but got I
		//IL_004a: Expected Obj, but got I4
		//IL_0066: Expected I, but got Obj
		//IL_007e: Expected Obj, but got I
		//IL_00f6: Expected Obj, but got I4
		//IL_01d3: Expected Obj, but got I4
		//IL_00ba: Expected Obj, but got I
		//IL_00df: Expected Obj, but got I4
		//IL_010b: Expected Obj, but got I
		m_loading = false;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v32 @ rax_v2+90]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ rdx_v5+40]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ rdx_v5+40]");
		bool flag = (nint)0 == 0;
		object obj3 = 0;
		object obj7;
		if (!flag)
		{
			nint num = (nint)typeof(GameState_Load);
			object obj4 = obj2;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ r8_v6 (Il2CppClass<Core.States.GameState_Load>)+130]");
			object obj5 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v91 @ r9_v3+130]");
			nint num2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ r8_v6 (Il2CppClass<Core.States.GameState_Load>)+130]");
			if (num2 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v91 @ r9_v3+C8]");
				object obj6 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v196 @ rax_v33+FFFFFFF8+v92 @ rax_v29*8]");
				bool flag2 = 0 == (nint)typeof(GameState_Load);
				obj7 = 1;
				if (flag2)
				{
					goto IL_01bb;
				}
			}
			obj7 = 0;
			goto IL_01bb;
		}
		goto IL_01e6;
		IL_01bb:
		bool flag3 = obj7 == null;
		obj3 = 0;
		if (!flag3)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ rdx_v5+40]");
			obj3 = 0;
		}
		goto IL_01e6;
		IL_01e6:
		if (obj3 != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v107 @ rbx_v4+10]");
			if ((nint)0 != 0)
			{
				if (LoadComplete != null)
				{
					LoadComplete.Invoke(a_1: false);
				}
				_ = 1;
				m_pendingLoad = EmptySlotRef;
				return;
			}
		}
		Exception ex = new Exception("Error, attempting to load game, but not in load state");
		ex..ctor("Error, attempting to load game, but not in load state");
		throw ex;
	}

	public void Delete(SlotRef a_slotRef)
	{
		//IL_00ab: Invalid comparison between VT and I4
		//IL_001c: Expected I4, but got VT
		//IL_002a: Expected I4, but got VT
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Expected Obj, but got Unknown
		if (a_slotRef != (SlotRef)(object)(-1))
		{
			SerializationManager instance = Singleton<SerializationManager>.Instance;
			bool a_autoSave = (byte)(a_slotRef >> 32) != 0;
			string fileName = GetFileName((int)a_slotRef, a_autoSave);
			if (instance.m_saveLoad != null)
			{
				instance.m_saveLoad.DeleteFile(fileName, <ActiveTownProfile>k__BackingField);
			}
			object obj = default;
			SlotRef slotRef;
			if (obj == null)
			{
				SaveMetaData[] saveSlots = m_saveSlots;
				slotRef = a_slotRef;
			}
			else
			{
				slotRef = a_slotRef;
			}
			object obj2 = slotRef * 56;
			_ = 3;
		}
	}

	private void RefreshActiveProfileMeta()
	{
		if (<ActiveTownProfile>k__BackingField == null)
		{
			return;
		}
		string lastSaveFileName = m_lastSaveFileName;
		if (m_lastSaveFileName != null && lastSaveFileName._stringLength > 0)
		{
			SerializationManager instance = Singleton<SerializationManager>.Instance;
			if (<>c.<>9__129_0 == null)
			{
				Action<SaveErrorCode, byte[]> action = (SaveErrorCode _, byte[] _) =>
				{
				};
				<>c.<>9__129_0 = action;
			}
			Action<byte[], Texture2D> action2 = (byte[] data, Texture2D icon) =>
			{
				<ActiveTownProfile>k__BackingField.OnMetaLoadSuccess(data, icon);
			};
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002BFB0");
		}
	}

	public unsafe void LoadSaveMetaData()
	{
		//IL_000e: Expected Obj, but got I4
		//IL_0017: Expected Obj, but got I4
		//IL_0020: Expected Obj, but got I4
		//IL_012e: Expected Obj, but got I4
		//IL_0137: Expected Obj, but got I4
		//IL_0140: Expected Obj, but got I4
		//IL_0044: Expected Obj, but got I
		//IL_0164: Expected Obj, but got I
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Expected Obj, but got Unknown
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Expected Obj, but got Unknown
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Expected Obj, but got Unknown
		//IL_02e1: Expected VT, but got Ref
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Expected Obj, but got Unknown
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Expected Obj, but got Unknown
		//IL_01fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0202: Expected Obj, but got Unknown
		//IL_00a3: Expected Obj, but got I
		//IL_03ee: Expected VT, but got Ref
		//IL_035e: Expected VT, but got I4
		//IL_0367: Expected VT, but got I4
		//IL_01c3: Expected Obj, but got I
		//IL_046b: Expected VT, but got I4
		//IL_0474: Expected VT, but got I4
		SaveMetaData[] autoSaveSlots = m_autoSaveSlots;
		object obj = 0;
		object obj2 = 0;
		object obj3 = 0;
		while ((nint)obj3 < autoSaveSlots.Length)
		{
			SaveMetaData[] autoSaveSlots2 = m_autoSaveSlots;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v190 @ rdi_v4+50+v210 @ rax_v99 (Core.Saving.SaveMetaData[])]");
			object obj4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v190 @ rdi_v4+50+v210 @ rax_v99 (Core.Saving.SaveMetaData[])]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v183 @ rbp_v15+10]");
				if ((nint)0 != 0)
				{
					SaveMetaData[] autoSaveSlots3 = m_autoSaveSlots;
					List<Texture2D> pendingIconDestroy = m_pendingIconDestroy;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v190 @ rdi_v4+50+v170 @ rdx_v37 (Core.Saving.SaveMetaData[])]");
					pendingIconDestroy.Add((Texture2D)0);
				}
			}
			SaveMetaData[] autoSaveSlots4 = m_autoSaveSlots;
			object obj5 = obj * 56;
			obj++;
			obj2 += 56;
			_ = 0;
			_ = 0;
			_ = 0;
			_ = 0;
			autoSaveSlots = m_autoSaveSlots;
			obj3 = obj;
		}
		SaveMetaData[] saveSlots = m_saveSlots;
		object obj6 = 0;
		object obj7 = 0;
		object obj8 = 0;
		bool flag;
		object arg = default;
		System.ParamsArray paramsArray2 = default;
		object arg2 = default;
		do
		{
			if ((nint)obj8 < saveSlots.Length)
			{
				SaveMetaData[] saveSlots2 = m_saveSlots;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v192 @ rdi_v6+50+v215 @ rax_v83 (Core.Saving.SaveMetaData[])]");
				object obj9 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v192 @ rdi_v6+50+v215 @ rax_v83 (Core.Saving.SaveMetaData[])]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v186 @ rbp_v14+10]");
					if ((nint)0 != 0)
					{
						SaveMetaData[] saveSlots3 = m_saveSlots;
						List<Texture2D> pendingIconDestroy2 = m_pendingIconDestroy;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v192 @ rdi_v6+50+v173 @ rdx_v33 (Core.Saving.SaveMetaData[])]");
						pendingIconDestroy2.Add((Texture2D)0);
					}
				}
				SaveMetaData[] saveSlots4 = m_saveSlots;
				object obj10 = obj6 * 56;
				obj6++;
				obj7 += 56;
				_ = 0;
				_ = 0;
				_ = 0;
				_ = 0;
				saveSlots = m_saveSlots;
				flag = m_saveSlots != null;
				obj8 = obj6;
				continue;
			}
			m_metaLoadTally = 0;
			int num = 0;
			int num2 = 0;
			while (num < MaxAutoSaveSlots)
			{
				<>c__DisplayClass130_0 CS$<>8__locals9 = new <>c__DisplayClass130_0();
				CS$<>8__locals9.<>4__this = this;
				CS$<>8__locals9.index = num;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F28525]");
				if ((nint)0 == 0)
				{
					_ = 1;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1829FA8C0");
				string extension = Extension;
				System.ParamsArray paramsArray = new System.ParamsArray(arg, extension);
				string filename = string.FormatHelper((IFormatProvider)null, "DWC_Autosave_{0}{1}", (System.ParamsArray)(&paramsArray2));
				SerializationManager instance = Singleton<SerializationManager>.Instance;
				Action<SaveErrorCode, byte[]> onFailed = (SaveErrorCode errorCode, byte[] meta) =>
				{
					Texture2D a_icon = default;
					bool a_autosave = default;
					CS$<>8__locals9.<>4__this.OnMetaResult(CS$<>8__locals9.index, errorCode, meta, a_icon, a_autosave);
				};
				Action<byte[], Texture2D> action = (byte[] meta, Texture2D icon) =>
				{
					Texture2D a_icon = default;
					bool a_autosave = default;
					CS$<>8__locals9.<>4__this.OnMetaResult(CS$<>8__locals9.index, SaveErrorCode.Success, meta, a_icon, a_autosave);
				};
				instance.m_saveLoad.LoadMetaDataAsync(filename, <ActiveTownProfile>k__BackingField, onFailed, null);
				num++;
				paramsArray2 = (System.ParamsArray)0;
				paramsArray = (System.ParamsArray)0;
				num2 = 0;
			}
			int num3 = num2;
			while (num3 < MaxSaveSlots)
			{
				<>c__DisplayClass130_1 CS$<>8__locals13 = new <>c__DisplayClass130_1();
				CS$<>8__locals13.<>4__this = this;
				CS$<>8__locals13.index = num3;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F28525]");
				if ((nint)0 == 0)
				{
					_ = 1;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1829FA8C0");
				string extension2 = Extension;
				System.ParamsArray paramsArray = new System.ParamsArray(arg2, extension2);
				string filename2 = string.FormatHelper((IFormatProvider)null, "DWC_Save_{0}{1}", (System.ParamsArray)(&paramsArray2));
				SerializationManager instance2 = Singleton<SerializationManager>.Instance;
				Action<SaveErrorCode, byte[]> onFailed2 = (SaveErrorCode errorCode, byte[] meta) =>
				{
					Texture2D a_icon = default;
					bool a_autosave = default;
					CS$<>8__locals13.<>4__this.OnMetaResult(CS$<>8__locals13.index, errorCode, meta, a_icon, a_autosave);
				};
				Action<byte[], Texture2D> action2 = (byte[] meta, Texture2D icon) =>
				{
					Texture2D a_icon = default;
					bool a_autosave = default;
					CS$<>8__locals13.<>4__this.OnMetaResult(CS$<>8__locals13.index, SaveErrorCode.Success, meta, a_icon, a_autosave);
				};
				instance2.m_saveLoad.LoadMetaDataAsync(filename2, <ActiveTownProfile>k__BackingField, onFailed2, null);
				num3++;
				paramsArray2 = (System.ParamsArray)0;
				paramsArray = (System.ParamsArray)0;
			}
			return;
		}
		while (flag);
		throw new NullReferenceException();
	}

	private void OnMetaResult(int a_index, SaveErrorCode a_errorCode, byte[] a_meta, Texture2D a_icon, bool a_autosave)
	{
		//IL_009c: Expected Obj, but got I4
		//IL_0052: Expected Obj, but got I4
		//IL_0112: Expected Obj, but got I4
		Texture2D a_icon2 = default;
		SaveMetaData saveMetaData = SaveMetaData.Deserialize(a_meta, a_icon2, a_errorCode);
		object obj = default;
		if (obj == null)
		{
			SaveMetaData[] saveSlots = m_saveSlots;
			object obj2 = a_index * 56;
			_ = saveMetaData.Date;
			_ = saveMetaData.Day;
			_ = saveMetaData.LeaderboardPosition;
			_ = saveMetaData.Icon;
		}
		else
		{
			SaveMetaData[] autoSaveSlots = m_autoSaveSlots;
			object obj3 = a_index * 56;
			_ = saveMetaData.Date;
			_ = saveMetaData.Day;
			_ = saveMetaData.LeaderboardPosition;
			_ = saveMetaData.Icon;
		}
		SaveMetaData[] saveSlots2 = m_saveSlots;
		int num = ++m_metaLoadTally;
		SaveMetaData[] autoSaveSlots2 = m_autoSaveSlots;
		object obj4 = autoSaveSlots2.Length + saveSlots2.Length;
		if (num == (nint)obj4)
		{
			OnAllMetaLoaded();
		}
	}

	private void OnMetaFileProcessed()
	{
		//IL_0049: Expected Obj, but got I4
		SaveMetaData[] saveSlots = m_saveSlots;
		int num = ++m_metaLoadTally;
		SaveMetaData[] autoSaveSlots = m_autoSaveSlots;
		object obj = autoSaveSlots.Length + saveSlots.Length;
		if (num == (nint)obj)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 44 Invalid \"Jump target not found in method: 0x1808EAB30\"");
		}
	}

	private void OnAllMetaLoaded()
	{
		//IL_002d: Expected Obj, but got I4
		//IL_0036: Expected Obj, but got I4
		//IL_003f: Expected Obj, but got I4
		//IL_008a: Expected Obj, but got I
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Expected Obj, but got Unknown
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Expected Obj, but got Unknown
		if (OnMetaComplete != null)
		{
			OnMetaComplete.Invoke();
		}
		List<Texture2D> pendingIconDestroy = m_pendingIconDestroy;
		object obj = 32;
		object obj2 = 0;
		object obj3 = 0;
		UnityEngine.Object obj5 = default;
		while (true)
		{
			List<Texture2D> pendingIconDestroy2 = m_pendingIconDestroy;
			if ((nint)obj3 < pendingIconDestroy._size)
			{
				if ((nint)obj2 >= pendingIconDestroy2._size)
				{
					break;
				}
				Texture2D[] items = pendingIconDestroy2._items;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ r14_v5+v91 @ rax_v13 (UnityEngine.Texture2D[])]");
				object obj4 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ r14_v5+v91 @ rax_v13 (UnityEngine.Texture2D[])]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ rdi_v6+10]");
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180005D50");
						UnityEngine.Object.Destroy(obj5);
					}
				}
				pendingIconDestroy = m_pendingIconDestroy;
				obj2++;
				obj += 8;
				obj3 = obj2;
				continue;
			}
			int version = pendingIconDestroy2._version + 1;
			pendingIconDestroy2._version = version;
			pendingIconDestroy2._size = 0;
			if (pendingIconDestroy2._size > 0)
			{
				Array.Clear(pendingIconDestroy2._items, 0, pendingIconDestroy2._size);
			}
			return;
		}
		System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
	}

	public bool HasValidSave()
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Expected Obj, but got Unknown
		//IL_0028: Expected Obj, but got I4
		//IL_0031: Expected Obj, but got I4
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Expected Obj, but got Unknown
		//IL_00d7: Expected Obj, but got I4
		//IL_00e0: Expected Obj, but got I4
		//IL_0178: Expected I4, but got Obj
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Expected Obj, but got Unknown
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Expected Obj, but got Unknown
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Expected Obj, but got Unknown
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Expected Obj, but got Unknown
		SaveMetaData[] autoSaveSlots = m_autoSaveSlots;
		object obj = m_autoSaveSlots + 32;
		object obj2 = 0;
		object obj3 = 0;
		while (true)
		{
			if ((nint)obj2 < autoSaveSlots.Length)
			{
				if ((nint)obj3 >= autoSaveSlots.Length)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm2,4\"");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v25 @ r9_v4+20]");
				if ((nint)0 != 0)
				{
					obj3++;
					obj += 56;
					obj2 = obj3;
					continue;
				}
				goto IL_015e;
			}
			SaveMetaData[] saveSlots = m_saveSlots;
			object obj4 = m_saveSlots + 32;
			object obj5 = 0;
			object obj6 = 0;
			while (true)
			{
				if ((nint)obj5 < saveSlots.Length)
				{
					if ((nint)obj6 >= saveSlots.Length)
					{
						break;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm2,4\"");
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v105 @ rcx_v4+20]");
					if ((nint)0 != 0)
					{
						obj6++;
						obj4 += 56;
						obj5 = obj6;
						continue;
					}
					goto IL_015e;
				}
				return false;
			}
			break;
			IL_015e:
			return true;
		}
		IndexOutOfRangeException ex = new IndexOutOfRangeException();
		return (byte)(int)ex != 0;
	}

	public unsafe SaveMetaData GetSaveMeta(SlotRef a_ref)
	{
		//IL_000e: Expected Obj, but got VT
		//IL_0029: Expected Obj, but got I4
		//IL_00e3: Expected Obj, but got I
		//IL_0055: Invalid comparison between VT and I
		//IL_0040: Expected Obj, but got I4
		//IL_00f6: Expected VT, but got Obj
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Expected Obj, but got Unknown
		//IL_008f: Expected I8, but got I
		//IL_008a: Expected native int or pointer, but got VT
		//IL_009f: Expected native int or pointer, but got VT
		//IL_00b4: Expected native int or pointer, but got VT
		//IL_00ce: Expected Obj, but got I
		//IL_00c9: Expected native int or pointer, but got VT
		object obj = a_ref >> 32;
		bool flag = obj != null;
		object obj2 = 112;
		if (!flag)
		{
			obj2 = 104;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v17 @ r9_v2+this @ rdx (Core.Saving.LoadSaveManager)]");
		object obj3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v18 @ r10_v2+18]");
		if (a_ref < (object)0)
		{
			object obj4 = a_ref * 56;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v48 @ rax_v7+20+v18 @ r10_v2]");
			SaveMetaData saveMetaData = default;
			((SaveMetaData*)(nint)saveMetaData)->Date = 0L;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v48 @ rax_v7+30+v18 @ r10_v2]");
			((SaveMetaData*)(nint)saveMetaData)->Day = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v48 @ rax_v7+40+v18 @ r10_v2]");
			((SaveMetaData*)(nint)saveMetaData)->LeaderboardPosition = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v48 @ rax_v7+50+v18 @ r10_v2]");
			System.Runtime.CompilerServices.Unsafe.Write(&((SaveMetaData*)(nint)saveMetaData)->Icon, (Texture2D)0);
			return saveMetaData;
		}
		IndexOutOfRangeException ex = new IndexOutOfRangeException();
		return (SaveMetaData)ex;
	}

	private unsafe int GetNextAutosaveSlot()
	{
		//IL_0180: Expected I4, but got Obj
		//IL_0017: Expected Obj, but got I4
		//IL_0024: Expected I4, but got I8
		//IL_009a: Expected Obj, but got I4
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Expected Obj, but got Unknown
		//IL_00b7: Expected VT, but got Obj
		//IL_00c0: Expected Ref, but got VT
		//IL_012e: Expected Obj, but got I4
		//IL_010e: Expected Obj, but got I4
		//IL_0117: Expected Obj, but got I4
		SaveMetaData[] autoSaveSlots = m_autoSaveSlots;
		DateTime dateTime = DateTime.UnixEpoch;
		if (m_autoSaveSlots != null)
		{
			int num = 0;
			object obj = 1;
			int result = -1;
			int num2 = 0;
			int num3 = 0;
			object obj4 = default;
			while (true)
			{
				object obj5;
				if (num3 < autoSaveSlots.Length)
				{
					SaveMetaData[] autoSaveSlots2 = m_autoSaveSlots;
					if (m_autoSaveSlots == null)
					{
						break;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v104 @ rax_v9 (Core.Saving.SaveMetaData[])+44+v97 @ rbp_v3 (System.Int32)]");
					if ((nint)0 == 0)
					{
						object obj2 = num * 56;
						object obj3 = m_autoSaveSlots + 32;
						SaveMetaData saveMetaData = (SaveMetaData)(obj2 + obj3);
						DateTime dateTime2 = ((SaveMetaData*)saveMetaData)->DateTime;
						if (obj == null)
						{
							bool flag = dateTime2 < dateTime;
							bool flag2 = !flag;
							obj4 = 0;
							obj5 = 0;
							if (flag2)
							{
								goto IL_0185;
							}
						}
						obj = 0;
						result = num;
						obj5 = obj4;
						dateTime = dateTime2;
						goto IL_0185;
					}
					result = num;
				}
				return result;
				IL_0185:
				autoSaveSlots = m_autoSaveSlots;
				num++;
				num2 += 56;
				if (m_autoSaveSlots == null)
				{
					break;
				}
				obj4 = obj5;
				num3 = num;
			}
		}
		NullReferenceException ex = new NullReferenceException();
		return (int)ex;
	}

	public LoadSaveManager()
	{
		List<Texture2D> pendingIconDestroy = new List<Texture2D>();
		m_pendingIconDestroy = pendingIconDestroy;
		m_pendingLoad = EmptySlotRef;
		Dictionary<int, PositionModule.Component.LevelPosition> cachedStartPlayerPositions = null;
		EqualityComparer<int> equalityComparer = EqualityComparer<int>.Default;
		if (equalityComparer != null)
		{
			_ = 0;
		}
		m_cachedStartPlayerPositions = cachedStartPlayerPositions;
		OnAutoSaveStart = new Callback();
		OnAutoSaveEnd = new Callback();
		SaveComplete = null;
		OnMetaComplete = new Callback();
		LoadComplete = null;
		m_townProfiles = new List<TownProfileInfo>();
		base..ctor();
	}

	static LoadSaveManager()
	{
		//IL_0027: Expected I4, but got I8
		//IL_0035: Expected VT, but got I8
	}

	private void <RefreshActiveProfileMeta>b__129_1(byte[] data, Texture2D icon)
	{
		<ActiveTownProfile>k__BackingField.OnMetaLoadSuccess(data, icon);
	}
}
