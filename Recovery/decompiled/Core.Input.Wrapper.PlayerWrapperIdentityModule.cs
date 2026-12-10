using System;
using System.IO;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Managers;
using Core.Networking;
using Core.Platform;
using Core.Serialization;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;

namespace Core.Input.Wrapper;

public class PlayerWrapperIdentityModule : PlayerWrapperModule
{
	private string m_serializationFilename;

	private Texture2D <Avatar>k__BackingField;

	public bool CanLocallySave => false;

	public Texture2D Avatar
	{
		get
		{
			return <Avatar>k__BackingField;
		}
		private set
		{
			<Avatar>k__BackingField = value;
		}
	}

	protected override void OnCreated()
	{
	}

	public override void OnGameReady()
	{
		//IL_0052: Expected I4, but got Obj
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		ComponentManager components = s_instance.m_components;
		ComponentManagerEvents.ComponentEvents.Delegate obj = EVENT_OnPlayerComponentChanged;
		((PlayerWrapperIdentityModule)(object)components.<Events>k__BackingField).EVENT_OnPlayerComponentChanged((int)obj);
	}

	protected override void OnCleanInternal()
	{
		//IL_0057: Expected I4, but got Obj
		<Avatar>k__BackingField = null;
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		ComponentManager components = s_instance.m_components;
		ComponentManagerEvents.ComponentEvents.Delegate obj = EVENT_OnPlayerComponentChanged;
		((PlayerWrapperIdentityModule)(object)components.<Events>k__BackingField).EVENT_OnPlayerComponentChanged((int)obj);
	}

	private void EVENT_OnPlayerComponentChanged(int a_actorId)
	{
		//IL_0078: Expected Obj, but got I
		PlayerWrapperBase playerWrapperBase = base.<Source>k__BackingField;
		if (a_actorId == playerWrapperBase.<ActorId>k__BackingField)
		{
			TryBuildUser();
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rax_v7+100]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rax_v7+100]");
				((Callback<int>)0).Invoke(a_actorId);
			}
		}
	}

	public override void OnPlayerIdSet()
	{
		TryBuildUser();
	}

	public void TrySetFromLocalID(ELocalPlayerId a_localId)
	{
		PlatformController instance = Singleton<PlatformController>.Instance;
		PlayerActorType.Component a_component = default;
		instance.m_platform.SetPlayerComponent(a_localId, ref a_component);
		string serializationFilename = a_component.SerializationFilename;
		m_serializationFilename = serializationFilename;
	}

	public void TrySetFromComponent(ref PlayerActorType.Component a_component)
	{
		string serializationFilename = a_component.SerializationFilename;
		if (serializationFilename != null && serializationFilename._stringLength > 0)
		{
			string serializationFilename2 = a_component.SerializationFilename;
			m_serializationFilename = serializationFilename2;
		}
	}

	private void TryBuildUser()
	{
		//IL_0099: Expected I, but got Obj
		//IL_00d1: Expected Obj, but got I
		//IL_00da: Expected Obj, but got I4
		//IL_0187: Expected Obj, but got I
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Expected Obj, but got Unknown
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Expected Obj, but got Unknown
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Expected Obj, but got Unknown
		PlayerWrapperBase playerWrapperBase = base.<Source>k__BackingField;
		IPlatform platform;
		Texture2D avatar;
		if (PlayerActorType.Component.Components != null)
		{
			if (!((ComponentCollection<PlayerActorType.Component>)(object)this).TryGet(playerWrapperBase.<ActorId>k__BackingField, out PlayerActorType.Component _))
			{
				return;
			}
			if (0 <= 0)
			{
				PlatformController instance = Singleton<PlatformController>.Instance;
				platform = instance.m_platform;
				nint num = (nint)platform;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v273 @ r9_v5 (Il2CppClass<Core.Platform.IPlatform>)+12E]");
				if ((nint)0 >= (nint)0)
				{
					goto IL_0111;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v273 @ r9_v5 (Il2CppClass<Core.Platform.IPlatform>)+B0]");
				object obj = 0;
				object obj2 = 0;
				while (true)
				{
					object obj3 = obj2 + obj2;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v287 @ r8_v10+v292 @ rax_v20*8]");
					if (0 == (nint)typeof(IPlatform))
					{
						break;
					}
					obj2++;
					object obj4 = obj2;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v273 @ r9_v5 (Il2CppClass<Core.Platform.IPlatform>)+12E]");
					if ((nint)obj4 < 0)
					{
						continue;
					}
					goto IL_0111;
				}
				object obj5 = obj2 + obj2;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v287 @ r8_v10+8+v346 @ rcx_v13*8]");
				object obj6 = (nint)0 + (nint)3;
				object obj7 = obj6 << 4;
				object obj8 = obj7 + 312;
				object obj9 = obj8 + num;
				goto IL_0120;
			}
			avatar = null;
			goto IL_0203;
		}
		throw new NullReferenceException();
		IL_0111:
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B7C00");
		goto IL_0120;
		IL_0120:
		if (platform.TryGetUserFromString(null, out var _))
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800373C0");
			Texture2D texture2D = default;
			avatar = texture2D;
			goto IL_0203;
		}
		return;
		IL_0203:
		Avatar = avatar;
	}

	public unsafe bool Matches(int a_incomingId)
	{
		//IL_0057: Expected I4, but got Obj
		//IL_003a: Expected VT, but got Ref
		if (PlayerActorType.Component.Components != null)
		{
			object obj = default;
			if (((ComponentCollection<PlayerActorType.Component>)(object)this).TryGet(a_incomingId, out PlayerActorType.Component _))
			{
				return Matches((PlayerActorType.Component)(&obj));
			}
			return false;
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public unsafe bool Matches(PlayerActorType.Component a_component)
	{
		//IL_000e: Expected Ref, but got VT
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Expected Ref, but got Unknown
		//IL_00c4: Expected I8, but got I4
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Expected Ref, but got Unknown
		string serializationFilename = ((PlayerActorType.Component*)a_component)->SerializationFilename;
		string serializationFilename2 = m_serializationFilename;
		if ((object)serializationFilename != m_serializationFilename)
		{
			if (serializationFilename != null && m_serializationFilename != null && serializationFilename._stringLength == serializationFilename2._stringLength)
			{
				ref byte first = ref *(byte*)(serializationFilename + 20);
				ulong length = (ulong)(serializationFilename._stringLength + serializationFilename._stringLength);
				return System.SpanHelpers.SequenceEqual(ref first, ref *(byte*)(m_serializationFilename + 20), length);
			}
			return false;
		}
		return true;
	}

	protected override void OnDisposed(bool a_isQuitting)
	{
		if (!a_isQuitting)
		{
			PlayerWrapperBase playerWrapperBase = base.<Source>k__BackingField;
			if (playerWrapperBase.<ActorId>k__BackingField != 1)
			{
				bool isOnlineCoop = NetworkState.IsOnlineCoop;
			}
		}
	}

	protected void OnIdentityResolved()
	{
		PlayerWrapperBase playerWrapperBase = base.<Source>k__BackingField;
		if (playerWrapperBase.<ActorId>k__BackingField != 1)
		{
			bool isOnlineCoop = NetworkState.IsOnlineCoop;
		}
	}

	private unsafe bool TryGetFilename(out string a_fileName)
	{
		//IL_00c8: Expected Obj, but got I
		//IL_00d8: Expected Obj, but got I
		//IL_0083: Expected VT, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25100]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v48 @ rax_v2+B8]");
		object obj2 = 0;
		ref string reference = ref *(string*)obj2;
		string serializationFilename = m_serializationFilename;
		if (m_serializationFilename != null && serializationFilename._stringLength > 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
			object arg = default;
			System.ParamsArray paramsArray = new System.ParamsArray(arg);
			object obj3 = default;
			string text = string.FormatHelper((IFormatProvider)null, ".player{0}", (System.ParamsArray)(&obj3));
			string text2 = m_serializationFilename + text;
			reference = ref *(string*)text2;
			return true;
		}
		return false;
	}

	public void Save()
	{
	}

	public void Load()
	{
	}

	private void CALLBACK_OnLoadSuccess(byte[] a_obj)
	{
		//IL_01ae: Expected VT, but got I
		//IL_016f: Expected VT, but got I
		MemoryStream ms = new MemoryStream(a_obj, writable: true);
		SerializerRead serializerRead = new SerializerRead(ms);
		serializerRead..ctor(ms);
		NPCDefinitionModule.Component childSerializer = default;
		if (serializerRead != null)
		{
			Func<int> readEncodedInt = ((Serializer)serializerRead).ReadEncodedInt;
			if (readEncodedInt != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v77 @ rax_v16 (System.Func`1<System.Int32>)+18] (should have been resolved before IL gen)");
				int num = default;
				((Serializer)serializerRead).<Version>k__BackingField = num;
				PlayerWrapperBase playerWrapperBase = base.<Source>k__BackingField;
				if ((object)base.<Source>k__BackingField != null && NPCDefinitionModule.Component.Components != null)
				{
					NPCDefinitionModule.Component component = NPCDefinitionModule.Component.Components.Get(playerWrapperBase.<ActorId>k__BackingField);
					nint num2 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v132 @ rdi_v3 (Il2CppMethodInfo)+38]");
					if ((nint)0 == 0)
					{
					}
					if (!((Serializer)serializerRead).<IsNetworking>k__BackingField)
					{
						SerializationManager.AddChildSerialize(serializerRead, num, ref childSerializer);
						goto IL_01f9;
					}
					if (!((Serializer)serializerRead).m_isReading)
					{
						goto IL_01e1;
					}
					if (((Serializer)serializerRead).<Version>k__BackingField < num)
					{
						Type typeFromHandle = Type.GetTypeFromHandle((RuntimeTypeHandle)0);
						if ((object)typeFromHandle != null)
						{
							bool flag = typeFromHandle.IsValueTypeImpl();
							goto IL_01f9;
						}
					}
					else
					{
						Type typeFromHandle2 = Type.GetTypeFromHandle((RuntimeTypeHandle)0);
						if ((object)typeFromHandle2 != null)
						{
							bool flag2 = typeFromHandle2.IsValueTypeImpl();
							goto IL_01e1;
						}
					}
				}
			}
		}
		throw new NullReferenceException();
		IL_01e1:
		childSerializer.Serialize(serializerRead);
		goto IL_01f9;
		IL_01f9:
		childSerializer.Commit();
	}
}
