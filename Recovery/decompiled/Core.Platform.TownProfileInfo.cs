using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Assets;
using Core.Input.Wrapper;
using Core.Level;
using Core.Localization;
using Core.Saving;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;

namespace Core.Platform;

[Serializable]
public class TownProfileInfo : IEquatable<TownProfileInfo>, ISerializationCallbackReceiver
{
	public const int TOWN_NAME_LENGTH = 32;

	[NonSerialized]
	public string DirName;

	[NonSerialized]
	private WorldData m_data;

	[NonSerialized]
	public SaveMetaData LastSaveMeta;

	public string DisplayName;

	public UID DataId;

	private bool m_isPendingProfile;

	public Callback OnMetaDataLoaded;

	public WorldData Data
	{
		get
		{
			//IL_0289: Expected Obj, but got I4
			//IL_0067: Invalid comparison between VT and I4
			//IL_0166: Expected VT, but got I
			//IL_0211: Expected VT, but got I
			object obj = Application.isPlaying;
			if (obj != null)
			{
				WorldData data = m_data;
				if ((object)m_data == null || ((UnityEngine.Object)data).m_CachedPtr == (IntPtr)0)
				{
					UID dataId = DataId;
					if (DataId != (UID)(object)0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v285 @ rax_v44 (Core.Utils.UID)+18]");
						if ((nint)0 == 2)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v285 @ rax_v44 (Core.Utils.UID)+20]");
							if ((nint)0 != 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v285 @ rax_v44 (Core.Utils.UID)+28]");
								if ((nint)0 > (nint)0)
								{
									WorldData assetWithUID = AssetManager.GetAssetWithUID<WorldData>(DataId);
									m_data = assetWithUID;
								}
							}
						}
					}
				}
				WorldData data2 = m_data;
				if ((object)m_data == null || ((UnityEngine.Object)data2).m_CachedPtr == (IntPtr)0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Platform.TownProfileInfo)+28]");
					UID uID = (UID)0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Platform.TownProfileInfo)+28]");
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v474 @ rax_v32 (Core.Utils.UID)+18]");
						if ((nint)0 == 2)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v474 @ rax_v32 (Core.Utils.UID)+20]");
							if ((nint)0 != 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v474 @ rax_v32 (Core.Utils.UID)+28]");
								if ((nint)0 > (nint)0)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Platform.TownProfileInfo)+28]");
									WorldData assetWithUID2 = AssetManager.GetAssetWithUID<WorldData>((UID)0);
									m_data = assetWithUID2;
								}
							}
						}
					}
				}
				WorldData data3 = m_data;
				if ((object)m_data != null && ((UnityEngine.Object)data3).m_CachedPtr != (IntPtr)0)
				{
					return m_data;
				}
				return GameModeData.DefaultWorldData;
			}
			return null;
		}
	}

	public string UIName
	{
		get
		{
			//IL_004c: Expected I4, but got I8
			string text = DisplayName;
			if (DisplayName == null || text._stringLength <= 0)
			{
				LocalizedString localizedString = new LocalizedString("UI/DefaultTownName");
				LocalizedString localizedString2 = default;
				text = localizedString2.GetTranslation(ELocalPlayerId.None);
			}
			return text;
		}
	}

	public unsafe LocalizedString UIWorldDataName
	{
		get
		{
			//IL_0061: Expected VT, but got Obj
			//IL_0034: Expected native int or pointer, but got VT
			//IL_004e: Expected Obj, but got I
			//IL_0049: Expected native int or pointer, but got VT
			WorldData data = Data;
			if ((object)data != null)
			{
				LocalizedString localizedString = default;
				System.Runtime.CompilerServices.Unsafe.Write(&((LocalizedString*)(nint)localizedString)->m_uid, (UID)data.WorldDataName);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rax_v2 (Core.Level.WorldData)+40]");
				System.Runtime.CompilerServices.Unsafe.Write(&((LocalizedString*)(nint)localizedString)->m_localizedParameters, (Dictionary<string, LocalizedString>)0);
				return localizedString;
			}
			NullReferenceException ex = new NullReferenceException();
			return (LocalizedString)ex;
		}
	}

	public bool IsValid
	{
		get
		{
			string displayName = DisplayName;
			if (DisplayName != null && displayName._stringLength > 0)
			{
				return true;
			}
			return false;
		}
	}

	public bool IsPendingProfile => m_isPendingProfile;

	public void OnBeforeSerialize()
	{
		SanitiseData();
		WorldData data = Data;
		if ((object)data != null && ((UnityEngine.Object)data).m_CachedPtr != (IntPtr)0)
		{
			WorldData data2 = Data;
		}
		DataId = UID.Invalid;
	}

	public void OnAfterDeserialize()
	{
		//IL_001a: Invalid comparison between VT and I4
		SanitiseData();
		UID dataId = DataId;
		if (DataId == (UID)(object)0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rax_v4 (Core.Utils.UID)+18]");
		if ((nint)0 != 2)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rax_v4 (Core.Utils.UID)+20]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rax_v4 (Core.Utils.UID)+28]");
			if ((nint)0 > (nint)0)
			{
				WorldData assetWithUID = AssetManager.GetAssetWithUID<WorldData>(DataId);
				m_data = assetWithUID;
			}
		}
	}

	public void SanitiseData()
	{
		string displayName = DisplayName;
		if (DisplayName == null || displayName._stringLength <= 0)
		{
			return;
		}
		bool flag = displayName._stringLength < 32;
		if (displayName._stringLength > 32)
		{
			if (flag)
			{
				ArgumentOutOfRangeException ex = new ArgumentOutOfRangeException("length", "Index and length must refer to a location within the string.");
				throw ex;
			}
			string displayName2 = DisplayName.InternalSubString(0, 32);
			DisplayName = displayName2;
		}
	}

	public override string ToString()
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F28725]");
		if ((nint)0 == 0)
		{
			_ = 1;
		}
		return "ProfileInfo: " + DirName + " - " + DisplayName;
	}

	public TownProfileInfo()
	{
		Callback onMetaDataLoaded = new Callback();
		OnMetaDataLoaded = onMetaDataLoaded;
	}

	public TownProfileInfo(string a_displayName, WorldData a_data, bool a_isPending = false)
	{
		Callback onMetaDataLoaded = new Callback();
		OnMetaDataLoaded = onMetaDataLoaded;
		DisplayName = a_displayName;
		m_data = a_data;
		WorldData data = Data;
		if ((object)data != null && ((UnityEngine.Object)data).m_CachedPtr != (IntPtr)0)
		{
			WorldData data2 = Data;
		}
		DataId = UID.Invalid;
		m_isPendingProfile = a_isPending;
	}

	public unsafe bool Equals(TownProfileInfo other)
	{
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Expected Ref, but got Unknown
		//IL_0104: Expected I8, but got I4
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Expected Ref, but got Unknown
		if (other != null)
		{
			if (this != other)
			{
				string dirName = DirName;
				string dirName2 = other.DirName;
				if ((object)DirName != other.DirName)
				{
					if (DirName != null && other.DirName != null && dirName._stringLength == dirName2._stringLength)
					{
						ref byte second = ref *(byte*)(other.DirName + 20);
						ulong length = (ulong)(dirName._stringLength + dirName._stringLength);
						return System.SpanHelpers.SequenceEqual(ref *(byte*)(DirName + 20), ref second, length);
					}
					goto IL_0134;
				}
			}
			return true;
		}
		goto IL_0134;
		IL_0134:
		return false;
	}

	public unsafe override bool Equals(object obj)
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Expected Obj, but got Unknown
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Expected Obj, but got Unknown
		//IL_0082: Expected I, but got Obj
		//IL_008a: Expected I, but got Obj
		//IL_009a: Expected Obj, but got I
		//IL_0224: Expected I4, but got Obj
		//IL_00d6: Expected Obj, but got I
		//IL_011d: Expected Obj, but got I
		//IL_01e0: Expected I8, but got I4
		//IL_01eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f0: Expected Ref, but got Unknown
		if (obj != null)
		{
			if (this == obj)
			{
				goto IL_020a;
			}
			object obj2 = obj + 32;
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
			object obj3 = this + 32;
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
			object obj4 = default;
			object obj5 = default;
			if (obj4 == obj5)
			{
				nint num = (nint)typeof(TownProfileInfo);
				nint num2 = (nint)obj;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v174 @ rdx_v3 (Il2CppClass<Core.Platform.TownProfileInfo>)+130]");
				object obj6 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ r8_v3 (Il2CppClass<System.Object>)+130]");
				nint num3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v174 @ rdx_v3 (Il2CppClass<Core.Platform.TownProfileInfo>)+130]");
				if (num3 >= 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ r8_v3 (Il2CppClass<System.Object>)+C8]");
					object obj7 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v71 @ rax_v12+FFFFFFF8+v228 @ rax_v9*8]");
					if (0 == (nint)typeof(TownProfileInfo))
					{
						string dirName = DirName;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [obj @ rdx (System.Object)+10]");
						object obj8 = 0;
						string dirName2 = DirName;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [obj @ rdx (System.Object)+10]");
						if (dirName2 == null)
						{
							goto IL_020a;
						}
						if (DirName != null)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [obj @ rdx (System.Object)+10]");
							if ((nint)0 != 0)
							{
								int stringLength = dirName._stringLength;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v56 @ rdx_v4+10]");
								if ((nint)stringLength == 0)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [obj @ rdx (System.Object)+10]");
									ref byte second = ref *(byte*)((nint)0 + (nint)20);
									ulong length = (ulong)(dirName._stringLength + dirName._stringLength);
									return System.SpanHelpers.SequenceEqual(ref *(byte*)(DirName + 20), ref second, length);
								}
							}
						}
						goto IL_0210;
					}
				}
				InvalidCastException ex = new InvalidCastException();
				return (byte)(int)ex != 0;
			}
		}
		goto IL_0210;
		IL_0210:
		return false;
		IL_020a:
		return true;
	}

	public override int GetHashCode()
	{
		//IL_0031: Expected I, but got Obj
		//IL_0041: Expected Obj, but got I
		//IL_0051: Expected Obj, but got I
		if (DirName != null)
		{
			string dirName = DirName;
			nint num = (nint)dirName;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rdx_v1 (Il2CppClass<System.String>)+158]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rdx_v1 (Il2CppClass<System.String>)+160]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v13 @ rax_v2 (should have been resolved before IL gen)");
		}
		return 0;
	}

	public void OnMetaLoadSuccess(byte[] a_arg1, Texture2D a_arg2)
	{
		//IL_00f6: Expected Obj, but got I
		//IL_011b: Expected VT, but got I8
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Expected Obj, but got Unknown
		//IL_00e0: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Platform.TownProfileInfo)+50]");
		UnityEngine.Object obj = (UnityEngine.Object)0;
		SaveMetaData saveMetaData = SaveMetaData.Deserialize(a_arg1, a_arg2, SaveErrorCode.Success);
		LastSaveMeta = (SaveMetaData)saveMetaData.Date;
		_ = saveMetaData.Day;
		_ = saveMetaData.LeaderboardPosition;
		_ = saveMetaData.Icon;
		if (OnMetaDataLoaded != null)
		{
			OnMetaDataLoaded.Invoke();
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Platform.TownProfileInfo)+50]");
		if ((nint)0 != 0 && obj.m_CachedPtr != (IntPtr)0)
		{
			bool flag;
			if ((object)a_arg2 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Platform.TownProfileInfo)+50]");
				object obj2 = 0 - a_arg2;
				flag = obj2 == null;
			}
			else
			{
				flag = obj.m_CachedPtr == (IntPtr)0;
			}
			if (!flag)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Platform.TownProfileInfo)+50]");
				UnityEngine.Object.Destroy((UnityEngine.Object)0, 0f);
			}
		}
	}

	public void OnLoadMetaData(byte[] a_arg1, Texture2D a_arg2)
	{
		//IL_00c7: Expected Obj, but got I
		//IL_00ec: Expected VT, but got I8
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Expected Obj, but got Unknown
		//IL_00b1: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Platform.TownProfileInfo)+50]");
		UnityEngine.Object obj = (UnityEngine.Object)0;
		SaveMetaData saveMetaData = SaveMetaData.Deserialize(a_arg1, a_arg2, SaveErrorCode.Success);
		LastSaveMeta = (SaveMetaData)saveMetaData.Date;
		_ = saveMetaData.Day;
		_ = saveMetaData.LeaderboardPosition;
		_ = saveMetaData.Icon;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Platform.TownProfileInfo)+50]");
		if ((nint)0 != 0 && obj.m_CachedPtr != (IntPtr)0)
		{
			bool flag;
			if ((object)a_arg2 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Platform.TownProfileInfo)+50]");
				object obj2 = 0 - a_arg2;
				flag = obj2 == null;
			}
			else
			{
				flag = obj.m_CachedPtr == (IntPtr)0;
			}
			if (!flag)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Platform.TownProfileInfo)+50]");
				UnityEngine.Object.Destroy((UnityEngine.Object)0, 0f);
			}
		}
	}

	public void ClearPendingState()
	{
		m_isPendingProfile = false;
	}
}
