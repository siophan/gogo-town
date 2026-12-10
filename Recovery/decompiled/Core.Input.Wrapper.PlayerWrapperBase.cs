using System;
using System.Collections.Generic;
using System.Text;
using Core.UI.PlayerModules;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;

namespace Core.Input.Wrapper;

public abstract class PlayerWrapperBase : MonoBehaviour
{
	private bool m_disposed;

	private PlayerWrapperIdentityModule m_identity;

	protected List<PlayerWrapperModule> m_modules;

	private int <ActorId>k__BackingField = -1;

	public Callback OnPlayerResolved;

	public int ActorId
	{
		get
		{
			return <ActorId>k__BackingField;
		}
		private set
		{
			<ActorId>k__BackingField = value;
		}
	}

	public List<PlayerWrapperModule> Modules => m_modules;

	public abstract IUIStack UIStack { get; }

	public PlayerWrapperIdentityModule Identity => m_identity;

	public bool IsDisposed => m_disposed;

	public void OnDisable()
	{
	}

	public void OnDestroy()
	{
	}

	public void Init()
	{
		//IL_0016: Expected I, but got Obj
		//IL_0026: Expected Obj, but got I
		//IL_0036: Expected Obj, but got I
		while (true)
		{
			Callback onPlayerResolved = new Callback();
			OnPlayerResolved = onPlayerResolved;
			CheckInit();
			InitModules();
			nint num = (nint)this;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v125 @ rdx_v5 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+188]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v125 @ rdx_v5 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+190]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v127 @ rax_v8 (should have been resolved before IL gen)");
		}
	}

	protected virtual void OnInitInternal()
	{
	}

	protected virtual void CheckInit()
	{
	}

	public void PostInit()
	{
		PostInitInternal();
		if (OnPlayerResolved != null)
		{
			OnPlayerResolved.Invoke();
		}
	}

	protected virtual void PostInitInternal()
	{
	}

	public void Dispose(bool a_isQuitting)
	{
		if (!m_disposed)
		{
			m_disposed = true;
			DisposeInternalBeforeModules(a_isQuitting);
			List<PlayerWrapperModule>.Enumerator enumerator = default;
			if (m_modules != null && enumerator.MoveNext())
			{
				List<PlayerWrapperModule> list = null;
				throw new NullReferenceException();
			}
			DisposeInternalAfterModules(a_isQuitting);
		}
	}

	protected virtual void DisposeInternalBeforeModules(bool a_isQuitting)
	{
	}

	protected virtual void DisposeInternalAfterModules(bool a_isQuitting)
	{
	}

	public void Clean()
	{
		//IL_0013: Expected Obj, but got I4
		List<PlayerWrapperModule>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			throw new NullReferenceException();
		}
	}

	public void OnGameReady()
	{
		//IL_0013: Expected Obj, but got I4
		List<PlayerWrapperModule>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			throw new NullReferenceException();
		}
	}

	public void SetPlayerId(int a_playerId)
	{
		//IL_0013: Expected Obj, but got I4
		<ActorId>k__BackingField = a_playerId;
		List<PlayerWrapperModule>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			throw new NullReferenceException();
		}
	}

	private unsafe void InitModules()
	{
		//IL_002d: Expected VT, but got I4
		//IL_0035: Expected VT, but got Ref
		List<PlayerWrapperModule> modules = new List<PlayerWrapperModule>();
		m_modules = modules;
		PlayerWrapperIdentityModule identity = new PlayerWrapperIdentityModule();
		m_identity = identity;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180036B30");
		AddModules();
		List<PlayerWrapperModule>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			List<PlayerWrapperModule>.Enumerator enumerator2 = (List<PlayerWrapperModule>.Enumerator)0;
			List<PlayerWrapperModule>.Enumerator enumerator3 = (List<PlayerWrapperModule>.Enumerator)(&enumerator);
			throw new NullReferenceException();
		}
	}

	private void AddCommonModules()
	{
		PlayerWrapperIdentityModule identity = new PlayerWrapperIdentityModule();
		m_identity = identity;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180036B30");
	}

	protected abstract void AddModules();

	public T GetModule<T>() where T : PlayerWrapperModule
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ rdx (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		List<PlayerWrapperModule> modules = m_modules;
		List<PlayerWrapperModule>.Enumerator enumerator = default;
		T val = default;
		while (enumerator.MoveNext())
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
			if (val != null)
			{
				return val;
			}
		}
		throw null;
	}

	public void Update()
	{
		//IL_0005: Expected I, but got Obj
		//IL_0015: Expected Obj, but got I
		//IL_0025: Expected Obj, but got I
		nint num = (nint)this;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v0 @ rdx_v1 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+1E8]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v0 @ rdx_v1 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+1F0]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v2 @ rax_v1 (should have been resolved before IL gen)");
		/*Error: End of method reached without returning.*/;
	}

	protected virtual void DoUpdateInternal()
	{
	}

	public unsafe string GetDebugString()
	{
		//IL_0021: Expected VT, but got Ref
		StringBuilder stringBuilder = new StringBuilder();
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
		object arg = default;
		System.ParamsArray paramsArray = new System.ParamsArray(arg);
		object obj = default;
		string value = string.FormatHelper((IFormatProvider)null, "Player {0}", (System.ParamsArray)(&obj));
		if (stringBuilder != null)
		{
			StringBuilder stringBuilder2 = stringBuilder.Append(value);
			string newLine = Environment.NewLine;
			StringBuilder stringBuilder3 = stringBuilder.Append(newLine);
			StringBuilder a_sb = default;
			GetDebugStringInternal(ref a_sb);
			if (a_sb != null)
			{
				return a_sb.ToString();
			}
		}
		return (string)(object)new NullReferenceException();
	}

	protected virtual void GetDebugStringInternal(ref StringBuilder a_sb)
	{
	}

	public void LogMsg(string a_log)
	{
	}

	protected PlayerWrapperBase()
	{
		//IL_000f: Expected I4, but got I8
		//IL_0024: Expected I, but got Obj
		nint num = (nint)typeof(UnityEngine.Object);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v27 @ rcx_v2 (Il2CppClass<UnityEngine.Object>)+E4]");
		if ((nint)0 != 0)
		{
		}
	}
}
