using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cpp2ILInjected;
using Unity.Profiling;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

namespace Core.Managers;

public abstract class MonoManager : MonoBehaviour, IManager
{
	private sealed class <DoPreload>d__21(int <>1__state) : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int <>1__state = <>1__state;

		private object <>2__current;

		public MonoManager <>4__this;

		private List<IManager>.Enumerator <>7__wrap1;

		object IEnumerator<object>.Current => <>2__current;

		object IEnumerator.Current => <>2__current;

		void IDisposable.Dispose()
		{
			if (<>1__state == -3 || <>1__state == 2)
			{
				_ = 4294967295L;
			}
		}

		private unsafe bool MoveNext()
		{
			//IL_0164: Expected Obj, but got I
			//IL_001b: Expected Obj, but got I
			//IL_0213: Expected VT, but got I
			//IL_021c: Expected Ref, but got VT
			//IL_00bf: Expected Obj, but got I
			//IL_0104: Expected Obj, but got I
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v38 @ stack_8_v2 (Il2CppMethodInfo)+10]");
			bool flag = (nint)0 == 0;
			if (!flag)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v38 @ stack_8_v2 (Il2CppMethodInfo)+10]");
				object obj = -1;
				nint num2 = default;
				if (!flag)
				{
					if ((nint)obj != 1)
					{
						return false;
					}
					_ = 4294967293L;
				}
				else
				{
					_ = 4294967295L;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rbx_v1 (Il2CppClass<System.Collections.Generic.List`1<Core.Managers.IManager>+Enumerator<Core.Managers.IManager>>)+30]");
					if ((nint)0 == 0)
					{
						throw new NullReferenceException();
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rbx_v1 (Il2CppClass<System.Collections.Generic.List`1<Core.Managers.IManager>+Enumerator<Core.Managers.IManager>>)+30]");
					_ = 0;
					_ = 0;
					object obj2 = num2 + 40;
					_ = 4294967293L;
				}
				List<IManager>.Enumerator enumerator = (List<IManager>.Enumerator)(num2 + 40);
				if (((List<IManager>.Enumerator*)enumerator)->MoveNext())
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v38 @ stack_8_v2 (Il2CppMethodInfo)+38]");
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
						IEnumerator routine = default;
						Coroutine coroutine = ((MonoBehaviour)0).StartCoroutine(routine);
						_ = 2;
						return true;
					}
					throw new NullReferenceException();
				}
				_ = 4294967295L;
				_ = 0;
				_ = 0;
				IntPtr intPtr = num;
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v622 @ rdx_v13 (Il2CppClass<UnityEngine.MonoBehaviour>)+298] (should have been resolved before IL gen)");
				return false;
			}
			_ = 4294967295L;
			IntPtr intPtr2 = num;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v90 @ rdx_v5 (Il2CppClass<UnityEngine.MonoBehaviour>)+288] (should have been resolved before IL gen)");
			IEnumerator routine2 = default;
			Coroutine coroutine2 = ((MonoBehaviour)0).StartCoroutine(routine2);
			_ = 1;
			return true;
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
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F293D0]");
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

	private sealed class <DoPreloadInternal>d__22(int <>1__state) : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int <>1__state = <>1__state;

		private object <>2__current;

		object IEnumerator<object>.Current => <>2__current;

		object IEnumerator.Current => <>2__current;

		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			//IL_0031: Expected I4, but got I8
			//IL_007f: Expected I4, but got I8
			if (<>1__state == 0)
			{
				<>1__state = -1;
				<>2__current = null;
				<>1__state = 1;
				return true;
			}
			if (<>1__state == 1)
			{
				<>1__state = -1;
			}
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

	private bool m_autoInit;

	public bool m_alwaysUpdate;

	private MonoManagerModule[] m_subManagers;

	protected List<IManager> m_modules;

	private readonly List<ProfilerMarker> m_profileMarkersDoUpdates;

	private readonly List<ProfilerMarker> m_profileMarkersDoLateUpdates;

	private readonly List<ProfilerMarker> m_profileMarkersDoUnscaledUpdates;

	protected virtual bool AutoDisposeOnQuit => false;

	public bool AlwaysUpdate => m_alwaysUpdate;

	private void Awake()
	{
		if (m_autoInit)
		{
			Init();
		}
	}

	protected void OnDisable()
	{
	}

	protected virtual void OnDestroy()
	{
	}

	private void OnApplicationQuit()
	{
		DisposeOnQuit(a_force: false);
	}

	public void Dispose()
	{
		//IL_0013: Expected Obj, but got I4
		DisposeInternal();
		List<IManager>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			throw new NullReferenceException();
		}
	}

	public void DisposeOnQuit(bool a_force)
	{
		//IL_0037: Expected Obj, but got I4
		if (AutoDisposeOnQuit || a_force)
		{
			DisposeOnQuitInternal();
			List<IManager>.Enumerator enumerator = default;
			if (enumerator.MoveNext())
			{
				object obj = 0;
				throw new NullReferenceException();
			}
		}
	}

	protected virtual void DisposeInternal()
	{
	}

	protected virtual void DisposeOnQuitInternal()
	{
	}

	public unsafe void Init()
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Expected Obj, but got Unknown
		//IL_0028: Expected Obj, but got I4
		//IL_0031: Expected Obj, but got I4
		//IL_0082: Expected Obj, but got I4
		//IL_008a: Expected VT, but got Ref
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Expected Obj, but got Unknown
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Expected Obj, but got Unknown
		InitInternal();
		if (m_subManagers != null)
		{
			MonoManagerModule[] subManagers = m_subManagers;
			object obj = m_subManagers + 32;
			object obj2 = 0;
			object obj3 = 0;
			while ((nint)obj3 < subManagers.Length)
			{
				AddModule((IManager)obj);
				obj2++;
				obj += 8;
				obj3 = obj2;
			}
		}
		AddModulesInternal();
		List<IManager>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj4 = 0;
			List<IManager>.Enumerator enumerator2 = (List<IManager>.Enumerator)(&enumerator);
			throw new NullReferenceException();
		}
	}

	protected virtual void InitInternal()
	{
	}

	public IEnumerator DoPreload()
	{
		<DoPreload>d__21 obj = null;
		obj.<>1__state = 0;
		obj.<>4__this = this;
		return obj;
	}

	protected virtual IEnumerator DoPreloadInternal()
	{
		<DoPreloadInternal>d__22 obj = null;
		obj.<>1__state = 0;
		return obj;
	}

	protected virtual void OnPreloadComplete()
	{
	}

	public void PostInit()
	{
		//IL_0013: Expected Obj, but got I4
		PostInitInternal();
		List<IManager>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			throw new NullReferenceException();
		}
	}

	protected virtual void PostInitInternal()
	{
	}

	public virtual void OnGameStart(bool a_isNewGame)
	{
		//IL_0013: Expected Obj, but got I4
		List<IManager>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			throw new NullReferenceException();
		}
	}

	public virtual void OnGamePreStart(bool a_isNewGame)
	{
		//IL_0013: Expected Obj, but got I4
		List<IManager>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			throw new NullReferenceException();
		}
	}

	public abstract void OnGameExitInternal();

	public unsafe void OnGameExit()
	{
		//IL_0013: Expected Obj, but got I4
		//IL_001b: Expected VT, but got Ref
		List<IManager>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			List<IManager>.Enumerator enumerator2 = (List<IManager>.Enumerator)(&enumerator);
			throw new NullReferenceException();
		}
		OnGameExitInternal();
	}

	public unsafe void OnPostGameExit()
	{
		//IL_0013: Expected Obj, but got I4
		//IL_001b: Expected VT, but got Ref
		List<IManager>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			List<IManager>.Enumerator enumerator2 = (List<IManager>.Enumerator)(&enumerator);
			throw new NullReferenceException();
		}
		OnPostGameExitInternal();
	}

	protected virtual void OnPostGameExitInternal()
	{
	}

	public virtual void DoUnscaledUpdate(float a_deltaTime, float a_unscaledDeltaTime)
	{
		//IL_00e4: Expected Obj, but got I4
		//IL_006b: Expected Obj, but got I
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Expected Obj, but got Unknown
		//IL_012d->IL012d: Incompatible stack heights: 3 vs 0
		object obj = 0;
		object obj4 = default;
		ProfilerMarker.AutoScope autoScope = default;
		while (true)
		{
			List<IManager> modules = m_modules;
			if ((nint)obj < modules._size)
			{
				List<ProfilerMarker> profileMarkersDoUnscaledUpdates = m_profileMarkersDoUnscaledUpdates;
				object obj2 = obj;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v140 @ rax_v6 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+18]");
				bool flag = (nint)obj2 >= 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v140 @ rax_v6 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+10]");
				object obj3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v143 @ rcx_v6+20+v64 @ rdi_v2*8]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v143 @ rcx_v6+20+v64 @ rdi_v2*8]");
					ProfilerUnsafeUtility.BeginSample((IntPtr)0);
				}
				bool flag2 = m_modules == null;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180005D50");
				bool flag3 = obj4 == null;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18003D720");
				autoScope.Dispose();
				obj++;
				continue;
			}
			break;
		}
	}

	public virtual void DoUpdate(float a_deltaTime)
	{
		//IL_00e4: Expected Obj, but got I4
		//IL_006b: Expected Obj, but got I
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Expected Obj, but got Unknown
		//IL_012d->IL012d: Incompatible stack heights: 3 vs 0
		object obj = 0;
		IntPtr intPtr = default;
		ProfilerMarker.AutoScope autoScope = default;
		while (true)
		{
			List<IManager> modules = m_modules;
			if ((nint)obj < modules._size)
			{
				List<ProfilerMarker> profileMarkersDoUpdates = m_profileMarkersDoUpdates;
				object obj2 = obj;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v133 @ rax_v6 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+18]");
				bool flag = (nint)obj2 >= 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v133 @ rax_v6 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+10]");
				object obj3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v136 @ rcx_v6+20+v60 @ rdi_v2*8]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v136 @ rcx_v6+20+v60 @ rdi_v2*8]");
					ProfilerUnsafeUtility.BeginSample((IntPtr)0);
				}
				bool flag2 = m_modules == null;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180005D50");
				bool flag3 = intPtr == (IntPtr)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180029BF0");
				autoScope.Dispose();
				obj++;
				continue;
			}
			break;
		}
	}

	public virtual void DoLateUpdate(float a_deltaTime)
	{
		//IL_00e4: Expected Obj, but got I4
		//IL_006b: Expected Obj, but got I
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Expected Obj, but got Unknown
		//IL_012d->IL012d: Incompatible stack heights: 3 vs 0
		object obj = 0;
		IntPtr intPtr = default;
		ProfilerMarker.AutoScope autoScope = default;
		while (true)
		{
			List<IManager> modules = m_modules;
			if ((nint)obj < modules._size)
			{
				List<ProfilerMarker> profileMarkersDoLateUpdates = m_profileMarkersDoLateUpdates;
				object obj2 = obj;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v133 @ rax_v6 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+18]");
				bool flag = (nint)obj2 >= 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v133 @ rax_v6 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+10]");
				object obj3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v136 @ rcx_v6+20+v60 @ rdi_v2*8]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v136 @ rcx_v6+20+v60 @ rdi_v2*8]");
					ProfilerUnsafeUtility.BeginSample((IntPtr)0);
				}
				bool flag2 = m_modules == null;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180005D50");
				bool flag3 = intPtr == (IntPtr)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180029BF0");
				autoScope.Dispose();
				obj++;
				continue;
			}
			break;
		}
	}

	private void AddModules()
	{
		//IL_0080: Expected I, but got Obj
		//IL_0090: Expected Obj, but got I
		//IL_00a0: Expected Obj, but got I
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Expected Obj, but got Unknown
		//IL_0042: Expected Obj, but got I4
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Expected Obj, but got Unknown
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Expected Obj, but got Unknown
		//IL_0076: Expected Obj, but got I4
		if (m_subManagers == null)
		{
			goto IL_007b;
		}
		MonoManagerModule[] subManagers = m_subManagers;
		object obj = m_subManagers + 32;
		object obj2 = 0;
		goto IL_00aa;
		IL_007b:
		nint num = (nint)this;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v62 @ rdx_v2 (Il2CppClass<Core.Managers.MonoManager>)+328]");
		object obj3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v62 @ rdx_v2 (Il2CppClass<Core.Managers.MonoManager>)+330]");
		object obj4 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v64 @ rax_v2 (should have been resolved before IL gen)");
		goto IL_00aa;
		IL_00aa:
		while ((nint)obj2 < subManagers.Length)
		{
			AddModule((IManager)obj);
			obj2++;
			obj += 8;
			object obj5 = 0;
		}
		goto IL_007b;
	}

	protected virtual void AddModulesInternal()
	{
	}

	protected unsafe void AddModule(IManager a_module)
	{
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Expected VT, but got Unknown
		//IL_00c7: Expected native int or pointer, but got VT
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Expected VT, but got Unknown
		//IL_0150: Expected Obj, but got I
		//IL_01a9: Expected Obj, but got I
		//IL_018e: Expected VT, but got I
		//IL_0300: Unknown result type (might be due to invalid IL or missing references)
		//IL_0305: Expected VT, but got Unknown
		//IL_0319: Expected native int or pointer, but got VT
		//IL_0327: Unknown result type (might be due to invalid IL or missing references)
		//IL_032c: Expected VT, but got Unknown
		//IL_01e0: Expected Obj, but got I
		//IL_0239: Expected Obj, but got I
		//IL_021e: Expected VT, but got I
		//IL_038d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0392: Expected VT, but got Unknown
		//IL_03a6: Expected native int or pointer, but got VT
		//IL_03b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b9: Expected VT, but got Unknown
		//IL_0270: Expected Obj, but got I
		//IL_02ca: Expected Obj, but got I
		//IL_02ae: Expected VT, but got I
		List<object> modules = (List<object>)(object)m_modules;
		int version = modules._version + 1;
		modules._version = version;
		object[] items = modules._items;
		if (modules._size >= items.Length)
		{
			modules.AddWithResize((object)a_module);
		}
		else
		{
			int size = modules._size + 1;
			modules._size = size;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
		}
		List<ProfilerMarker> profileMarkersDoUpdates = m_profileMarkersDoUpdates;
		object obj = default;
		System.ParamsArray paramsArray = (System.ParamsArray)(obj - 64);
		_ = 0;
		_ = 0;
		System.Runtime.CompilerServices.Unsafe.Write((void*)(nint)paramsArray, new System.ParamsArray(a_module));
		System.ParamsArray args = (System.ParamsArray)(obj - 32);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-40]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-30]");
		_ = 0;
		string text = string.FormatHelper((IFormatProvider)null, "DoUpdate MODULE {0}", args);
		IntPtr intPtr = ProfilerUnsafeUtility.CreateMarker(text, 1, MarkerFlags.Default, 0);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rdi_v3 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+1C]");
		_ = (nint)0 + (nint)1;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rdi_v3 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+10]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rdi_v3 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+18]");
		nint num = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v103 @ r8_v8+18]");
		if (num >= 0)
		{
			profileMarkersDoUpdates.AddWithResize((ProfilerMarker)(nint)intPtr);
		}
		else
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rdi_v3 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+18]");
			object obj3 = (nint)0 + (nint)1;
		}
		List<ProfilerMarker> profileMarkersDoLateUpdates = m_profileMarkersDoLateUpdates;
		System.ParamsArray paramsArray2 = (System.ParamsArray)(obj - 64);
		_ = 0;
		_ = 0;
		System.Runtime.CompilerServices.Unsafe.Write((void*)(nint)paramsArray2, new System.ParamsArray(a_module));
		System.ParamsArray args2 = (System.ParamsArray)(obj - 32);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-40]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-30]");
		_ = 0;
		string text2 = string.FormatHelper((IFormatProvider)null, "DoLateUpdate MODULE {0}", args2);
		IntPtr intPtr2 = ProfilerUnsafeUtility.CreateMarker(text2, 1, MarkerFlags.Default, 0);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v88 @ rdi_v4 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+1C]");
		_ = (nint)0 + (nint)1;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v88 @ rdi_v4 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+10]");
		object obj4 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v88 @ rdi_v4 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+18]");
		nint num2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v105 @ r8_v13+18]");
		if (num2 >= 0)
		{
			profileMarkersDoLateUpdates.AddWithResize((ProfilerMarker)(nint)intPtr2);
		}
		else
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v88 @ rdi_v4 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+18]");
			object obj5 = (nint)0 + (nint)1;
		}
		List<ProfilerMarker> profileMarkersDoUnscaledUpdates = m_profileMarkersDoUnscaledUpdates;
		System.ParamsArray paramsArray3 = (System.ParamsArray)(obj - 64);
		_ = 0;
		_ = 0;
		System.Runtime.CompilerServices.Unsafe.Write((void*)(nint)paramsArray3, new System.ParamsArray(a_module));
		System.ParamsArray args3 = (System.ParamsArray)(obj - 32);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-40]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-30]");
		_ = 0;
		string text3 = string.FormatHelper((IFormatProvider)null, "DoUnscaledUpdate MODULE {0}", args3);
		IntPtr intPtr3 = ProfilerUnsafeUtility.CreateMarker(text3, 1, MarkerFlags.Default, 0);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v89 @ rdi_v5 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+1C]");
		_ = (nint)0 + (nint)1;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v89 @ rdi_v5 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+10]");
		object obj6 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v89 @ rdi_v5 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+18]");
		nint num3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v107 @ r8_v18+18]");
		if (num3 >= 0)
		{
			profileMarkersDoUnscaledUpdates.AddWithResize((ProfilerMarker)(nint)intPtr3);
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v89 @ rdi_v5 (System.Collections.Generic.List`1<Unity.Profiling.ProfilerMarker>)+18]");
		object obj7 = (nint)0 + (nint)1;
	}

	public unsafe bool TryGetModule<T>(out T a_module) where T : IManager
	{
		//IL_00e6: Expected Obj, but got I4
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v107 @ r8_v2 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		List<IManager>.Enumerator enumerator = default;
		object obj = default;
		ref T reference;
		while (enumerator.MoveNext())
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
			if (obj != null)
			{
				object obj2 = 0;
				reference = ref *(T*)obj2;
				return true;
			}
		}
		reference = ref *(T*)null;
		return false;
	}

	protected MonoManager()
	{
		List<IManager> modules = new List<IManager>();
		m_modules = modules;
		List<ProfilerMarker> profileMarkersDoUpdates = new List<ProfilerMarker>();
		m_profileMarkersDoUpdates = profileMarkersDoUpdates;
		List<ProfilerMarker> profileMarkersDoLateUpdates = new List<ProfilerMarker>();
		m_profileMarkersDoLateUpdates = profileMarkersDoLateUpdates;
		List<ProfilerMarker> profileMarkersDoUnscaledUpdates = new List<ProfilerMarker>();
		m_profileMarkersDoUnscaledUpdates = profileMarkersDoUnscaledUpdates;
	}
}
