using System;
using Core.Actors.Types;
using Core.Input.Wrapper;
using Core.Networking.Platforms;
using Cpp2ILInjected;
using UnityEngine;

namespace Core.Platform.PC;

public class GenericPCPlatform : IPlatform
{
	public class UserInfo : IUserInfo
	{
		public ELocalPlayerId LocalId;

		public unsafe string Name
		{
			get
			{
				//IL_000e: Expected Obj, but got Ref
				object obj = default;
				return ((Enum)(&obj)).ToString();
			}
		}

		public Texture2D Avatar => null;

		public UserInfo(ELocalPlayerId a_id)
		{
			LocalId = a_id;
		}
	}

	public void Init()
	{
	}

	public IUserInfo GetPrimaryPlayerInfo()
	{
		UserInfo userInfo = null;
		userInfo.LocalId = ELocalPlayerId.Primary;
		return userInfo;
	}

	public void SetPlayerComponent(ELocalPlayerId a_localId, ref PlayerActorType.Component a_component)
	{
		//IL_0042: Expected Obj, but got I
		//IL_0052: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25100]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v46 @ rax_v2+B8]");
		object obj2 = 0;
		string deviceUniqueIdentifier = SystemInfo.GetDeviceUniqueIdentifier();
		_ = 2;
		a_component.SetExtraInfo();
	}

	public unsafe bool TryGetUserFromString(string a_id, out IUserInfo a_info)
	{
		ref IUserInfo reference = ref *(IUserInfo*)null;
		return false;
	}
}
