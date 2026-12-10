using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Networking;
using Core.Options;
using Core.SKUData;
using Core.Serialization;
using Core.Sim;
using Core.States;
using Core.UI.Menus.WhatsNew;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.Bindings;
using UnityEngine.CrashReportHandler;

namespace Core.Managers.Common;

public class GameManager : SingletonManager<GameManager>
{
	private enum EQuitPhase
	{
		None,
		QuitNextFrame,
		PerformedQuit
	}

	private sealed class <DoPreloadInternal>d__44(int <>1__state) : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int <>1__state = <>1__state;

		private object <>2__current;

		public GameManager <>4__this;

		private List<MonoManager>.Enumerator <>7__wrap1;

		object IEnumerator<object>.Current => <>2__current;

		object IEnumerator.Current => <>2__current;

		void IDisposable.Dispose()
		{
			if (<>1__state == -3 || <>1__state == 4)
			{
				_ = 4294967295L;
			}
		}

		private unsafe bool MoveNext()
		{
			//IL_039f: Expected Obj, but got I
			//IL_02f1: Expected I4, but got I8
			//IL_0018: Expected Obj, but got I4
			//IL_00e1: Expected I4, but got I8
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0034: Expected Obj, but got Unknown
			//IL_00ca: Expected I4, but got I8
			//IL_004b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0050: Expected Obj, but got Unknown
			//IL_00b2: Expected I4, but got I8
			//IL_009b: Expected I4, but got I8
			//IL_03cf: Unknown result type (might be due to invalid IL or missing references)
			//IL_03d4: Expected VT, but got Unknown
			//IL_03dd: Expected Ref, but got VT
			//IL_047a: Expected I4, but got I8
			//IL_0292: Expected Obj, but got I
			//IL_02b0: Expected Obj, but got I
			//IL_0458: Expected I4, but got I8
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v46 @ stack_8_v2 (System.String)+20]");
			MonoBehaviour monoBehaviour = (MonoBehaviour)0;
			string text = default;
			bool flag = text._stringLength == 0;
			if (!flag)
			{
				object obj = text._stringLength - 1;
				if (!flag)
				{
					object obj2 = obj - 1;
					if (!flag)
					{
						object obj3 = obj2 - 1;
						if (!flag)
						{
							if ((nint)obj3 != 1)
							{
								return false;
							}
							text._stringLength = -3;
							goto IL_03c6;
						}
						text._stringLength = -1;
						goto IL_01c6;
					}
					text._stringLength = -1;
				}
				else
				{
					text._stringLength = -1;
					GameOptions.Load();
				}
				if (!GameOptions.<Loaded>k__BackingField)
				{
					_ = 0;
					text._stringLength = 2;
					return true;
				}
				WhatsNewSO.<Loaded>k__BackingField = false;
				SerializationManager instance = Singleton<SerializationManager>.Instance;
				Action<bool> onFailed = null;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000F9A0");
				Action<string> onSuccess = WhatsNewSO.EVENT_OnSuccess;
				bool flag2 = instance == null;
				SerializationManager serializationManager = instance;
				if (!flag2)
				{
					instance.LoadOptionsAsync(WhatsNewSO.FileName, onFailed, onSuccess);
					serializationManager = instance;
					goto IL_01c6;
				}
				throw new NullReferenceException();
			}
			text._stringLength = -1;
			WaitForSecondsRealtime waitForSecondsRealtime = null;
			waitForSecondsRealtime.m_WaitUntilTime = -1f;
			waitForSecondsRealtime.<waitTime>k__BackingField = 3f;
			text._stringLength = 1;
			return true;
			IL_03c6:
			List<MonoManager>.Enumerator enumerator = (List<MonoManager>.Enumerator)(text + 40);
			if (((List<MonoManager>.Enumerator*)enumerator)->MoveNext())
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v46 @ stack_8_v2 (System.String)+38]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v46 @ stack_8_v2 (System.String)+38]");
					IEnumerator routine = ((MonoManager)0).DoPreload();
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v46 @ stack_8_v2 (System.String)+20]");
					Coroutine coroutine = ((MonoBehaviour)0).StartCoroutine(routine);
					text._stringLength = 4;
					return true;
				}
				throw new NullReferenceException();
			}
			text._stringLength = -1;
			_ = 0;
			_ = 0;
			return false;
			IL_01c6:
			if (!WhatsNewSO.<Loaded>k__BackingField)
			{
				_ = 0;
				text._stringLength = 3;
				return true;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v46 @ stack_8_v2 (System.String)+20]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ r15_v1 (UnityEngine.MonoBehaviour)+68]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ r15_v1 (UnityEngine.MonoBehaviour)+68]");
					_ = 0;
					_ = 0;
					text._stringLength = -3;
					goto IL_03c6;
				}
				throw new NullReferenceException();
			}
			throw new NullReferenceException();
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		private void <>m__Finally1()
		{
			//IL_004d: Expected I4, but got I8
			//IL_003d: Expected I4, but got I8
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F29423]");
			if ((nint)0 == 0)
			{
				_ = 1;
				<>1__state = -1;
			}
			else
			{
				<>1__state = -1;
			}
		}

		void IEnumerator.Reset()
		{
			NotSupportedException ex = new NotSupportedException();
			throw ex;
		}
	}

	private sealed class <PerformUnloadResources>d__66(int <>1__state) : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int <>1__state = <>1__state;

		private object <>2__current;

		public bool a_andCollect;

		object IEnumerator<object>.Current => <>2__current;

		object IEnumerator.Current => <>2__current;

		void IDisposable.Dispose()
		{
			if (<>1__state == -3 || <>1__state == 1)
			{
				_ = 4294967295L;
				<IsUnloadingResources>k__BackingField = false;
			}
		}

		private bool MoveNext()
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v31 @ stack_8_v2+10]");
			if ((nint)0 == 0)
			{
				_ = 4294967295L;
				<IsUnloadingResources>k__BackingField = true;
				_ = 4294967293L;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v31 @ stack_8_v2+20]");
				if ((nint)0 != 0)
				{
					GC.Collect();
					GC.WaitForPendingFinalizers();
					GC.Collect();
				}
				AsyncOperation asyncOperation = Resources.UnloadUnusedAssets();
				_ = 1;
				return true;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v31 @ stack_8_v2+10]");
			if ((nint)0 == 1)
			{
				_ = 4294967293L;
				_ = 4294967295L;
				<IsUnloadingResources>k__BackingField = false;
				return false;
			}
			return false;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		private void <>m__Finally1()
		{
			//IL_000f: Expected I4, but got I8
			<>1__state = -1;
			<IsUnloadingResources>k__BackingField = false;
		}

		void IEnumerator.Reset()
		{
			NotSupportedException ex = new NotSupportedException();
			throw ex;
		}
	}

	private Transform m_managerContainer;

	private MonoManager[] m_managerPrefabs;

	private TimeManager m_timeManager;

	private List<MonoManager> m_managers;

	private Guid m_sessionId;

	private EQuitPhase m_quitPhase;

	private int m_sessionInstanceID;

	private SKUDataSetup m_sku;

	private MonoStateMachine <StateMachine>k__BackingField;

	private bool <IsPreloadComplete>k__BackingField;

	public Callback PreloadComplete;

	private static bool <IsQuitting>k__BackingField;

	private static bool <IsUnloadingResources>k__BackingField;

	private static float s_lastUnloadTime;

	private const float CLEAN_INTERVAL = 3600f;

	public int SessionID => m_sessionInstanceID;

	public SKUDataSetup SKU
	{
		get
		{
			SKUDataSetup sku = m_sku;
			if ((object)m_sku != null && ((UnityEngine.Object)sku).m_CachedPtr != (IntPtr)0)
			{
				return m_sku;
			}
			Exception ex = new Exception("Attempting to get SKU Data too early, This must be called after OnPreload");
			throw ex;
		}
		set
		{
			m_sku = value;
		}
	}

	public MonoStateMachine StateMachine
	{
		get
		{
			return <StateMachine>k__BackingField;
		}
		private set
		{
			<StateMachine>k__BackingField = value;
		}
	}

	public bool IsPreloadComplete
	{
		get
		{
			return <IsPreloadComplete>k__BackingField;
		}
		private set
		{
			<IsPreloadComplete>k__BackingField = value;
		}
	}

	public bool CanPauseTime
	{
		get
		{
			//IL_0113: Expected I4, but got Obj
			//IL_00e0: Expected Obj, but got I
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
			object obj = default;
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v31 @ rax_v2+10]");
				if ((nint)0 != 0 && NetworkState.IsOnlineCoop)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C160");
					object obj2 = default;
					if (obj2 != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v245 @ rax_v12+10]");
						if ((nint)0 != 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C160");
							object obj3 = default;
							if (obj3 != null)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v315 @ rax_v18+60]");
								object obj4 = -2;
								bool flag = obj4 == null;
								return !flag;
							}
							NullReferenceException ex = new NullReferenceException();
							return (byte)(int)ex != 0;
						}
					}
				}
			}
			return true;
		}
	}

	public bool ShouldRunUpdate
	{
		get
		{
			//IL_0087: Expected I4, but got Obj
			MonoStateMachine monoStateMachine = <StateMachine>k__BackingField;
			if ((object)<StateMachine>k__BackingField != null && ((UnityEngine.Object)monoStateMachine).m_CachedPtr != (IntPtr)0)
			{
				MonoStateMachine monoStateMachine2 = <StateMachine>k__BackingField;
				if ((object)<StateMachine>k__BackingField == null)
				{
					NullReferenceException ex = new NullReferenceException();
					return (byte)(int)ex != 0;
				}
				if (monoStateMachine2.<CurrentState>k__BackingField != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
					bool result = default;
					return result;
				}
			}
			return false;
		}
	}

	public unsafe Guid SessionId
	{
		get
		{
			//IL_000f: Expected I4, but got VT
			//IL_000a: Expected native int or pointer, but got VT
			Guid guid = default;
			((Guid*)(nint)guid)->_a = (int)m_sessionId;
			return guid;
		}
	}

	public static bool IsQuitting
	{
		get
		{
			return <IsQuitting>k__BackingField;
		}
		private set
		{
			<IsQuitting>k__BackingField = value;
		}
	}

	protected override bool AutoDisposeOnQuit => true;

	public bool Exiting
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

	public static bool IsUnloadingResources
	{
		get
		{
			return <IsUnloadingResources>k__BackingField;
		}
		private set
		{
			<IsUnloadingResources>k__BackingField = value;
		}
	}

	public bool UserPerformedQuit()
	{
		return m_quitPhase == EQuitPhase.None;
	}

	public void ClearQuitPhase()
	{
		m_quitPhase = EQuitPhase.None;
	}

	public void TriggerQuitNextFrame()
	{
		m_quitPhase = EQuitPhase.QuitNextFrame;
	}

	protected unsafe override void InitInternal()
	{
		//IL_00f7: Expected I4, but got I8
		//IL_050f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0514: Expected VT, but got Unknown
		//IL_0523: Expected Ref, but got VT
		//IL_019a: Expected Obj, but got Ref
		//IL_057d: Expected Obj, but got I4
		//IL_02ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f4: Expected Obj, but got Unknown
		//IL_0302: Expected Obj, but got I4
		//IL_030b: Expected Obj, but got I4
		//IL_03ff: Expected Obj, but got I4
		//IL_0408: Unknown result type (might be due to invalid IL or missing references)
		//IL_040d: Expected Obj, but got Unknown
		//IL_0416: Unknown result type (might be due to invalid IL or missing references)
		//IL_041b: Expected Obj, but got Unknown
		//IL_03ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b0: Expected Obj, but got Unknown
		//IL_03b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03be: Expected Obj, but got Unknown
		Action value = EVENT_OnQuitting;
		Application.quitting += value;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
		GameManager instance = default;
		SingletonManager<GameManager>.Instance = instance;
		Rando global = Rando.global;
		int num = (int)(global._x << 11);
		int num2 = num ^ (int)global._x;
		global._x = global._y;
		global._y = global._z;
		global._z = global._w;
		int num3 = (int)global._w >> 11;
		int num4 = num3 ^ num2;
		int num5 = num4 >> 8;
		int num6 = num5 ^ (int)global._w;
		int num7 = (int)((int)(global._w = (uint)(num6 ^ num2)) & -2147483649L);
		if (num7 == 2147483647)
		{
			num7 = global.Next();
		}
		m_sessionInstanceID = num7;
		Guid sessionId = default;
		global::Interop.GetRandomBytes((byte*)(&sessionId), 16);
		m_sessionId = sessionId;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F30BC5]");
		if ((nint)0 == 0)
		{
			_ = 1;
		}
		Guid guid = (Guid)(this + 112);
		string value2 = ((Guid*)guid)->ToString("D", null);
		CrashReportHandler.SetUserMetadata("feedback_session_id", value2);
		string deviceUniqueIdentifier = SystemInfo.GetDeviceUniqueIdentifier();
		CrashReportHandler.SetUserMetadata("feedback_identifier", deviceUniqueIdentifier);
		IntPtr intPtr = default;
		string value3 = ((Enum)(&intPtr)).ToString();
		CrashReportHandler.SetUserMetadata("release_mode", value3);
		TimeManager component = GetComponent<TimeManager>();
		m_timeManager = component;
		MonoStateMachine component2 = GetComponent<MonoStateMachine>();
		<StateMachine>k__BackingField = component2;
		m_managers.AddWithResize((MonoManager)m_timeManager);
		int num8 = 0;
		int num9 = 0;
		object managerContainer = m_managerContainer;
		MonoManager[] managerPrefabs;
		object obj3;
		object obj4;
		object obj5;
		while (true)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v221 @ rdi_v9 (System.Object)+10]");
			if ((nint)0 == 0)
			{
				UnityEngine.Bindings.ThrowHelper.ThrowNullReferenceException(managerContainer);
				throw new NullReferenceException();
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v221 @ rdi_v9 (System.Object)+10]");
			object obj = Transform.get_childCount_Injected((IntPtr)0);
			if (num8 < (nint)obj)
			{
				Transform child = m_managerContainer.GetChild(num9);
				MonoManager component3 = child.GetComponent<MonoManager>();
				bool flag;
				if ((object)component3 != null)
				{
					object obj2 = (object)component3 - (object)this;
					flag = obj2 == null;
				}
				else
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Managers.Common.GameManager)+10]");
					flag = (nint)0 == 0;
				}
				if (!flag)
				{
					MonoManager component4 = ((Component)(object)m_managers).GetComponent<MonoManager>();
				}
				num9++;
				managerContainer = m_managerContainer;
				num8 = num9;
				continue;
			}
			managerPrefabs = m_managerPrefabs;
			obj3 = m_managerPrefabs + 32;
			List<object> list = null;
			obj4 = 0;
			obj5 = 0;
			break;
		}
		while ((nint)obj5 < managerPrefabs.Length)
		{
			MonoManager item = UnityEngine.Object.Instantiate((MonoManager)obj3, m_managerContainer, worldPositionStays: true);
			List<object> list = (List<object>)(object)m_managers;
			int version = list._version + 1;
			list._version = version;
			List<MonoManager> items = (List<MonoManager>)(object)list._items;
			if (list._size >= items._size)
			{
				list.AddWithResize((object)item);
				obj4++;
				obj3 += 8;
				obj5 = obj4;
			}
			else
			{
				int size = list._size + 1;
				list._size = size;
				items.AddWithResize((MonoManager)list._size);
				obj4++;
				obj3 += 8;
				obj5 = obj4;
			}
		}
		Physics.simulationMode = SimulationMode.Script;
		SimThreadSafeVars.SetVars();
		List<MonoManager>.Enumerator enumerator = default;
		while (enumerator.MoveNext())
		{
			((MonoManager)null).Init();
		}
		<StateMachine>k__BackingField.Init();
		MonoStateMachine monoStateMachine = <StateMachine>k__BackingField;
		MonoState firstState = monoStateMachine.m_firstState;
		if ((object)monoStateMachine.m_firstState != null && ((UnityEngine.Object)firstState).m_CachedPtr != (IntPtr)0)
		{
			monoStateMachine.SwitchState((IState)null, (IState)monoStateMachine.m_firstState);
		}
		IEnumerator routine = DoPreload();
		Coroutine coroutine = StartCoroutine(routine);
	}

	private void EVENT_OnQuitting()
	{
		//IL_0015: Expected Obj, but got I
		<IsQuitting>k__BackingField = true;
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v43 @ rax_v4 (should have been resolved before IL gen)");
		Cpp2ILHelpers.NoteDecompilerIssue("Warning: Method ends with non empty stack (-28), the output could be wrong!");
		/*Error: End of method reached without returning.*/;
	}

	public void TEST_OnQuit()
	{
		<IsQuitting>k__BackingField = true;
		DisposeOnQuit(a_force: true);
	}

	protected override void DisposeOnQuitInternal()
	{
		<IsQuitting>k__BackingField = true;
		List<MonoManager>.Enumerator enumerator = default;
		if (!enumerator.MoveNext())
		{
			return;
		}
		throw new NullReferenceException();
	}

	private void StartupInit()
	{
		Physics.simulationMode = SimulationMode.Script;
		SimThreadSafeVars.SetVars();
	}

	public void BeginPreload()
	{
		IEnumerator routine = DoPreload();
		Coroutine coroutine = StartCoroutine(routine);
	}

	protected override IEnumerator DoPreloadInternal()
	{
		<DoPreloadInternal>d__44 obj = null;
		obj.<>1__state = 0;
		obj.<>4__this = this;
		return obj;
	}

	protected override void OnPreloadComplete()
	{
		SKUDataSetup sKU = SKUDataSetup.GetSKU();
		m_sku = sKU;
		PostInit();
	}

	protected override void PostInitInternal()
	{
		List<MonoManager>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			MonoManager monoManager = null;
			throw new NullReferenceException();
		}
		<IsPreloadComplete>k__BackingField = true;
		if (PreloadComplete != null)
		{
			PreloadComplete.Invoke();
		}
	}

	protected override void DisposeInternal()
	{
		SingletonManager<GameManager>.Instance = null;
		Action value = EVENT_OnQuitting;
		Application.quitting -= value;
		List<MonoManager>.Enumerator enumerator = default;
		if (!enumerator.MoveNext())
		{
			return;
		}
		throw new NullReferenceException();
	}

	public override void OnGameStart(bool a_isNewGame)
	{
		//IL_0013: Expected Obj, but got I4
		base.OnGameStart(a_isNewGame);
		List<MonoManager>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			throw new NullReferenceException();
		}
	}

	public override void OnGamePreStart(bool a_isNewGame)
	{
		//IL_0013: Expected Obj, but got I4
		base.OnGamePreStart(a_isNewGame);
		List<MonoManager>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			throw new NullReferenceException();
		}
	}

	public unsafe override void OnGameExitInternal()
	{
		//IL_004b: Expected Obj, but got Ref
		MonoManager monoManager = default;
		object obj = (object)(&monoManager);
		_ = 1;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v39 @ stack_8_v2 (Core.Managers.MonoManager)+68]");
		if ((nint)0 != 0)
		{
			List<MonoManager>.Enumerator enumerator = default;
			if (enumerator.MoveNext())
			{
				throw new NullReferenceException();
			}
			monoManager.OnPostGameExit();
			object obj2 = obj;
			_ = 0;
			return;
		}
		throw new NullReferenceException();
	}

	protected override void OnPostGameExitInternal()
	{
		List<MonoManager>.Enumerator enumerator = default;
		if (!enumerator.MoveNext())
		{
			return;
		}
		throw new NullReferenceException();
	}

	private unsafe void Update()
	{
		//IL_0056: Expected I, but got Obj
		//IL_0066: Expected Obj, but got I
		//IL_0030: Expected Obj, but got I
		//IL_00d1: Expected I, but got Obj
		//IL_00e1: Expected Obj, but got I
		//IL_0103: Expected F4, but got I4
		//IL_0111: Expected VT, but got I4
		//IL_0127: Expected VT, but got Ref
		//IL_0296: Expected Obj, but got VT
		//IL_02a6: Expected Obj, but got I
		SimThreadSafeVars.SetVars();
		if (m_quitPhase == EQuitPhase.QuitNextFrame)
		{
			m_quitPhase = EQuitPhase.PerformedQuit;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v56 @ rax_v39+90]");
			((MonoStateMachine)0).SetState<GameState_Run_Out>();
		}
		bool shouldRunUpdate = ShouldRunUpdate;
		TimeManager timeManager = m_timeManager;
		nint num = (nint)timeManager;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v229 @ r8_v2 (Il2CppClass<Core.Managers.Common.TimeManager>)+310]");
		IState state = (IState)0;
		timeManager.DoUpdate(0f);
		TimeManager timeManager2 = m_timeManager;
		MonoStateMachine monoStateMachine = <StateMachine>k__BackingField;
		if (monoStateMachine.<CurrentState>k__BackingField != null)
		{
			state = monoStateMachine.<CurrentState>k__BackingField;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180029BF0");
		}
		if (shouldRunUpdate)
		{
			nint num2 = (nint)this;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v338 @ r8_v19 (Il2CppClass<Core.Managers.Common.GameManager>)+310]");
			state = (IState)0;
			base.DoUpdate(timeManager2.<AppTime_LastDelta>k__BackingField);
		}
		List<MonoManager> managers = m_managers;
		float num3 = 0f;
		List<MonoManager>.Enumerator enumerator = default;
		object obj = default;
		while (true)
		{
			if (!enumerator.MoveNext())
			{
				return;
			}
			List<MonoManager>.Enumerator enumerator2 = (List<MonoManager>.Enumerator)0;
			IState state2 = state;
			nint num4 = 0;
			List<MonoManager>.Enumerator enumerator3 = (List<MonoManager>.Enumerator)(&enumerator);
			if (!shouldRunUpdate)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v227 @ rbx_v5 (System.Collections.Generic.List`1<Core.Managers.MonoManager>+Enumerator<Core.Managers.MonoManager>)+21]");
				if ((nint)0 == (shouldRunUpdate ? 1 : 0))
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800103A0");
					if (obj == null)
					{
						break;
					}
					object obj2 = enumerator2;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v601 @ r9_v4+300]");
					managers = (List<MonoManager>)0;
					Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v601 @ r9_v4+2F8] (should have been resolved before IL gen)");
					num3 = timeManager2.<AppTime_LastDelta>k__BackingField;
					state = state2;
					continue;
				}
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	private unsafe void LateUpdate()
	{
		//IL_000d: Expected I, but got Obj
		//IL_0058: Expected I, but got Obj
		//IL_007a: Expected F4, but got I
		//IL_008d: Expected Obj, but got I4
		//IL_00a5: Expected VT, but got Ref
		bool shouldRunUpdate = ShouldRunUpdate;
		TimeManager timeManager = m_timeManager;
		nint num = (nint)timeManager;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ r8_v2 (Il2CppClass<Core.Managers.Common.TimeManager>)+320]");
		nint num2 = 0;
		timeManager.DoLateUpdate(0f);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800103A0");
		if (shouldRunUpdate)
		{
			nint num3 = (nint)this;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v214 @ r8_v15 (Il2CppClass<Core.Managers.Common.GameManager>)+320]");
			num2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v62 @ rax_v6+70]");
			base.DoLateUpdate(0f);
		}
		List<MonoManager> list = m_managers;
		List<MonoManager>.Enumerator enumerator = default;
		bool flag;
		do
		{
			if (enumerator.MoveNext())
			{
				object obj = 0;
				List<MonoManager> list2 = list;
				IntPtr intPtr = num2;
				List<MonoManager>.Enumerator enumerator2 = (List<MonoManager>.Enumerator)(&enumerator);
				if (!shouldRunUpdate)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v95 @ rdx_v7+21]");
					flag = (nint)0 == (shouldRunUpdate ? 1 : 0);
					list = list2;
					num2 = intPtr;
					continue;
				}
				break;
			}
			return;
		}
		while (flag);
		throw new NullReferenceException();
	}

	public static void ResetLastUnloadTime()
	{
		//IL_0016: Expected F4, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800103A0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v29 @ rax_v2+60]");
		s_lastUnloadTime = 0f;
	}

	public static void UnloadResources(bool a_andCollect = false)
	{
		//IL_01da: Expected I, but got Obj
		//IL_00a8: Expected I, but got Obj
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Expected Obj, but got Unknown
		//IL_00d7: Invalid comparison between F4 and Obj
		//IL_0108: Expected I, but got Obj
		//IL_0129: Expected F4, but got I
		nint num = (nint)typeof(GameManager);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v52 @ rax_v3 (Il2CppClass<Core.Managers.Common.GameManager>)+B8]");
		nint num2 = 0;
		if (<IsUnloadingResources>k__BackingField)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		object obj = default;
		if (obj == null)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v70 @ rax_v5+10]");
		if ((nint)0 == 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800103A0");
		object obj2 = default;
		if (obj2 == null)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v311 @ rax_v12+10]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800103A0");
			nint num3 = (nint)typeof(GameManager);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v254 @ rcx_v17 (Il2CppClass<Core.Managers.Common.GameManager>)+B8]");
			nint num4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v250 @ rax_v18+60]");
			object obj3 = 0 - s_lastUnloadTime;
			if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)3600f) <= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj3))
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800103A0");
				nint num5 = (nint)typeof(GameManager);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v399 @ rcx_v18 (Il2CppClass<Core.Managers.Common.GameManager>)+B8]");
				nint num6 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v396 @ rax_v21+60]");
				s_lastUnloadTime = 0f;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
				<PerformUnloadResources>d__66 obj4 = null;
				obj4.<>1__state = 0;
				obj4.a_andCollect = a_andCollect;
				MonoBehaviour monoBehaviour = default;
				Coroutine coroutine = monoBehaviour.StartCoroutine(obj4);
			}
		}
	}

	private IEnumerator PerformUnloadResources(bool a_andCollect)
	{
		<PerformUnloadResources>d__66 obj = null;
		obj.<>1__state = 0;
		obj.a_andCollect = a_andCollect;
		return obj;
	}

	public Coroutine StartChildCoroutine(IEnumerator coroutineMethod)
	{
		return StartCoroutine(coroutineMethod);
	}

	public void StopChildCoroutine(IEnumerator coroutineMethod)
	{
		StopCoroutine(coroutineMethod);
	}

	public void StopChildCoroutine(Coroutine coroutine)
	{
		StopCoroutine(coroutine);
	}

	public GameManager()
	{
		List<MonoManager> managers = new List<MonoManager>();
		m_managers = managers;
		PreloadComplete = new Callback();
		base..ctor();
	}
}
