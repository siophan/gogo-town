using System;
using Core.Debugging;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Core.Level;

public class TileVisGroupCardinalSO : TileVisGroupSO
{
	private AssetReferenceGameObject[] m_tileFloorFlatPrefab;

	private AssetReferenceGameObject[] m_tileFloorPrefab;

	private AssetReferenceGameObject[] m_tileStraightLPrefab;

	private AssetReferenceGameObject[] m_tileStraightTPrefab;

	private AssetReferenceGameObject[] m_tileStraightRPrefab;

	private AssetReferenceGameObject[] m_tileStraightBPrefab;

	private AssetReferenceGameObject[] m_tileConvexLLPrefab;

	private AssetReferenceGameObject[] m_tileConvexULPrefab;

	private AssetReferenceGameObject[] m_tileConvexURPrefab;

	private AssetReferenceGameObject[] m_tileConvexLRPrefab;

	private AssetReferenceGameObject[] m_tileConcaveLLPrefab;

	private AssetReferenceGameObject[] m_tileConcaveULPrefab;

	private AssetReferenceGameObject[] m_tileConcaveURPrefab;

	private AssetReferenceGameObject[] m_tileConcaveLRPrefab;

	private AssetReferenceGameObject[] m_tileDualCornerLLURPrefab;

	private AssetReferenceGameObject[] m_tileDualCornerULLRPrefab;

	private bool m_allowFloorRandomRotation;

	public unsafe override AssetReferenceGameObject GetPrefab(int a_hash, TileVisDef a_tileVisDef)
	{
		//IL_003f: Expected I4, but got Obj
		//IL_0064: Expected VT, but got Ref
		//IL_0012: Expected Obj, but got I8
		//IL_002c: Expected Obj, but got I8
		if (a_tileVisDef <= TileVisDef.FLOOR_RIM)
		{
			object obj = 6442450944L;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v71 @ rdx_v5+9BD634+a_tileVisDef @ r8 (Core.Level.TileVisGroupSO+TileVisDef)*4]");
			object obj2 = 0 + 6442450944L;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v73 @ rcx_v9 (should have been resolved before IL gen)");
		}
		object obj3 = default;
		object arg = (TileVisDef)obj3;
		System.ParamsArray paramsArray = new System.ParamsArray(arg);
		object obj4 = default;
		string a_message = string.FormatHelper((IFormatProvider)null, "ERROR: no group for TileVisDef :: {0} - THIS WILL CRASH IN BUILDS.", (System.ParamsArray)(&obj4));
		Log.Error(a_message);
		throw new NullReferenceException();
	}

	private unsafe AssetReferenceGameObject[] GetPrefabGroup(TileVisDef a_tileVisDef)
	{
		//IL_003f: Expected I4, but got Obj
		//IL_0064: Expected VT, but got Ref
		//IL_0012: Expected Obj, but got I8
		//IL_002c: Expected Obj, but got I8
		if (a_tileVisDef <= TileVisDef.FLOOR_RIM)
		{
			object obj = 6442450944L;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v51 @ rdx_v5+9BD87C+a_tileVisDef @ rdx (Core.Level.TileVisGroupSO+TileVisDef)*4]");
			object obj2 = 0 + 6442450944L;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v53 @ rcx_v8 (should have been resolved before IL gen)");
		}
		object obj3 = default;
		object arg = (TileVisDef)obj3;
		System.ParamsArray paramsArray = new System.ParamsArray(arg);
		object obj4 = default;
		string a_message = string.FormatHelper((IFormatProvider)null, "ERROR: no group for TileVisDef :: {0} - THIS WILL CRASH IN BUILDS.", (System.ParamsArray)(&obj4));
		Log.Error(a_message);
		return null;
	}

	public unsafe override Quaternion GetTileRotation(int a_hash, TileVisDef a_tileVisDef)
	{
		//IL_0013: Expected Obj, but got I4
		//IL_0102: Expected F4, but got VT
		//IL_00fd: Expected native int or pointer, but got VT
		//IL_00f5: Expected VT, but got Obj
		//IL_0092: Expected Obj, but got I4
		//IL_00af: Expected VT, but got I
		Quaternion quaternion;
		if (a_tileVisDef > TileVisDef.CONCAVE_UR)
		{
			object obj = a_tileVisDef - 15;
			if ((nint)obj <= 2 && m_allowFloorRandomRotation)
			{
				Quaternion[] array = TileVisGroupSO.s_cardinalRotations;
				int num = Rando.SeededNext(4, a_hash);
				if (TileVisGroupSO.s_cardinalRotations != null)
				{
					object obj2 = num + 2;
					object obj3 = obj2 + obj2;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v137 @ rdi_v4 (UnityEngine.Quaternion[])+v131 @ rax_v19*8]");
					quaternion = (Quaternion)0;
					goto IL_00f5;
				}
				NullReferenceException ex = new NullReferenceException();
				return (Quaternion)ex;
			}
		}
		quaternion = Quaternion.identityQuaternion;
		goto IL_00f5;
		IL_00f5:
		Quaternion quaternion2 = default;
		((Quaternion*)(nint)quaternion2)->x = (float)quaternion;
		return quaternion2;
	}
}
