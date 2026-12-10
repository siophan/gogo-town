using System;
using Core.Debugging;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Core.Level;

public class TileVisGroupSimpleSO : TileVisGroupSO
{
	private AssetReferenceGameObject[] m_tileFloorFlatPrefab;

	private int m_tileFloorRandBiasOffset;

	private AssetReferenceGameObject[] m_tileFloorPrefab;

	private AssetReferenceGameObject[] m_tileStraightPrefab;

	private AssetReferenceGameObject[] m_tileConvexPrefab;

	private AssetReferenceGameObject[] m_tileConcavePrefab;

	private AssetReferenceGameObject[] m_tileDualCornerPrefab;

	public unsafe override AssetReferenceGameObject GetPrefab(int a_hash, TileVisDef a_tileVisDef)
	{
		//IL_003f: Expected I4, but got Obj
		//IL_0064: Expected VT, but got Ref
		//IL_0012: Expected Obj, but got I8
		//IL_002c: Expected Obj, but got I8
		if (a_tileVisDef <= TileVisDef.FLOOR_RIM)
		{
			object obj = 6442450944L;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ rdx_v5+9BE964+a_tileVisDef @ r8 (Core.Level.TileVisGroupSO+TileVisDef)*4]");
			object obj2 = 0 + 6442450944L;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v79 @ rcx_v9 (should have been resolved before IL gen)");
		}
		object obj3 = default;
		object arg = (TileVisDef)obj3;
		System.ParamsArray paramsArray = new System.ParamsArray(arg);
		object obj4 = default;
		string a_message = string.FormatHelper((IFormatProvider)null, "ERROR: no group for TileVisDef :: {0} - THIS WILL CRASH IN BUILDS.", (System.ParamsArray)(&obj4));
		Log.Error(a_message);
		throw new NullReferenceException();
	}

	private unsafe AssetReferenceGameObject[] GetPrefabGroup(TileVisDef a_tileVisDef, out int a_randBias)
	{
		ref int reference = ref *(int*)null;
		Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 44 Invalid \"Jump target not found in method: 0x1809BEABC\"");
		AssetReferenceGameObject[] result = default;
		return result;
	}

	public unsafe override Quaternion GetTileRotation(int a_hash, TileVisDef a_tileVisDef)
	{
		//IL_0076: Expected F4, but got VT
		//IL_0071: Expected native int or pointer, but got VT
		//IL_0012: Expected Obj, but got I8
		//IL_0022: Expected Obj, but got I
		//IL_003c: Expected Obj, but got I8
		if (a_tileVisDef <= TileVisDef.FLOOR_RIM)
		{
			object obj = 6442450944L;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v52 @ rdx_v1+9BED20+a_tileVisDef @ r9 (Core.Level.TileVisGroupSO+TileVisDef)]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v52 @ rdx_v1+9BED14+v53 @ rax_v6*4]");
			object obj3 = 0 + 6442450944L;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v55 @ rcx_v6 (should have been resolved before IL gen)");
		}
		Quaternion quaternion = default;
		((Quaternion*)(nint)quaternion)->x = (float)Quaternion.identityQuaternion;
		return quaternion;
	}
}
