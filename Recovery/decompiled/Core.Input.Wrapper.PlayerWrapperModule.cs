using System;
using Cpp2ILInjected;

namespace Core.Input.Wrapper;

public abstract class PlayerWrapperModule
{
	private PlayerWrapperBase <Source>k__BackingField;

	public PlayerWrapperBase Source
	{
		get
		{
			return <Source>k__BackingField;
		}
		private set
		{
			<Source>k__BackingField = value;
		}
	}

	public int ActorId
	{
		get
		{
			//IL_0041: Expected I4, but got Obj
			PlayerWrapperBase playerWrapperBase = <Source>k__BackingField;
			if ((object)<Source>k__BackingField != null)
			{
				return playerWrapperBase.<ActorId>k__BackingField;
			}
			NullReferenceException ex = new NullReferenceException();
			return (int)ex;
		}
	}

	public void Create(PlayerWrapperBase a_source)
	{
		//IL_000a: Expected I, but got Obj
		<Source>k__BackingField = a_source;
		nint num = (nint)this;
		OnCreated();
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C160");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v85 @ rax_v5+60]");
		if ((nint)0 == 2)
		{
			OnGameReady();
		}
	}

	protected abstract void OnCreated();

	public virtual void OnPlayerIdSet()
	{
	}

	public virtual void OnGameReady()
	{
	}

	public void Dispose(bool a_isQuitting)
	{
		//IL_0005: Expected I, but got Obj
		//IL_0015: Expected Obj, but got I
		//IL_0025: Expected Obj, but got I
		nint num = (nint)this;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v0 @ r8_v1 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperModule>)+1A8]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v0 @ r8_v1 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperModule>)+1B0]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v2 @ rax_v1 (should have been resolved before IL gen)");
		/*Error: End of method reached without returning.*/;
	}

	protected abstract void OnDisposed(bool a_isQuitting);

	public void Clean()
	{
		//IL_0005: Expected I, but got Obj
		//IL_0015: Expected Obj, but got I
		//IL_0025: Expected Obj, but got I
		nint num = (nint)this;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v0 @ rdx_v1 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperModule>)+1B8]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v0 @ rdx_v1 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperModule>)+1C0]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v2 @ rax_v1 (should have been resolved before IL gen)");
		/*Error: End of method reached without returning.*/;
	}

	protected abstract void OnCleanInternal();

	public void LogMsg(string a_log)
	{
	}

	public virtual string GetDebugString()
	{
		//IL_0005: Expected I, but got Obj
		//IL_0015: Expected Obj, but got I
		//IL_0025: Expected Obj, but got I
		nint num = (nint)this;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v0 @ rdx_v1 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperModule>)+168]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v0 @ rdx_v1 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperModule>)+170]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v2 @ rax_v1 (should have been resolved before IL gen)");
		/*Error: End of method reached without returning.*/;
	}
}
