using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Core.Level;

public abstract class TileVisGroupSO : ScriptableObject
{
	public enum TileVisDef
	{
		NONE,
		CONVEX_LL,
		CONVEX_UL,
		STRAIGHT_L,
		CONVEX_UR,
		DUALCORNER_LL_UR,
		STRAIGHT_T,
		CONCAVE_UL,
		CONVEX_LR,
		STRAIGHT_B,
		DUALCORNER_UL_LR,
		CONCAVE_LL,
		STRAIGHT_R,
		CONCAVE_LR,
		CONCAVE_UR,
		FLOOR,
		FLOOR_FLAT,
		FLOOR_RIM
	}

	protected static readonly Quaternion[] s_cardinalRotations;

	protected static readonly Quaternion[] s_edgeMaskRotations;

	private static readonly Vector2 s_halfStepOffset;

	public unsafe void GetVis(int a_hash, TileVisDef a_tileVisDef, out AssetReferenceGameObject a_prefabOut, out Quaternion a_rotationOut, out Vector2 a_posOffsetOut)
	{
		//IL_0024: Expected Obj, but got F4
		//IL_0032: Expected I, but got Obj
		//IL_006f: Expected Obj, but got VT
		AssetReferenceGameObject prefab = GetPrefab(a_hash, a_tileVisDef);
		ref AssetReferenceGameObject reference = ref *(AssetReferenceGameObject*)prefab;
		object obj = GetTileRotation(a_hash, a_tileVisDef).x;
		nint num = (nint)typeof(TileVisGroupSO);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v138 @ rax_v10 (Il2CppClass<Core.Level.TileVisGroupSO>)+B8]");
		nint num2 = 0;
		object obj2 = s_halfStepOffset;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v141 @ rax_v11 (Il2CppStaticFields<Core.Level.TileVisGroupSO>)+14]");
		_ = 0;
	}

	public abstract Quaternion GetTileRotation(int a_hash, TileVisDef a_tileVisDef);

	public abstract AssetReferenceGameObject GetPrefab(int a_hash, TileVisDef a_tileVisDef);

	public virtual void DoPostPrefabOperation(GameObject a_tileVisualGO)
	{
	}

	unsafe static TileVisGroupSO()
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected Obj, but got Unknown
		//IL_02df: Expected I, but got Obj
		//IL_02fd: Expected I, but got Obj
		//IL_030b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0310: Expected Obj, but got Unknown
		//IL_0319: Unknown result type (might be due to invalid IL or missing references)
		//IL_031e: Expected Obj, but got Unknown
		//IL_0327: Unknown result type (might be due to invalid IL or missing references)
		//IL_032c: Expected Obj, but got Unknown
		//IL_0350: Expected I, but got Obj
		//IL_036e: Expected I, but got Obj
		//IL_037c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0381: Expected Obj, but got Unknown
		//IL_038a: Unknown result type (might be due to invalid IL or missing references)
		//IL_038f: Expected Obj, but got Unknown
		//IL_0398: Unknown result type (might be due to invalid IL or missing references)
		//IL_039d: Expected Obj, but got Unknown
		//IL_03c1: Expected I, but got Obj
		//IL_03df: Expected I, but got Obj
		//IL_03ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f2: Expected Obj, but got Unknown
		//IL_03fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0400: Expected Obj, but got Unknown
		//IL_0409: Unknown result type (might be due to invalid IL or missing references)
		//IL_040e: Expected Obj, but got Unknown
		//IL_0432: Expected I, but got Obj
		//IL_0450: Expected I, but got Obj
		//IL_045e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0463: Expected Obj, but got Unknown
		//IL_046c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0471: Expected Obj, but got Unknown
		//IL_047a: Unknown result type (might be due to invalid IL or missing references)
		//IL_047f: Expected Obj, but got Unknown
		//IL_049e: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a3: Expected Obj, but got Unknown
		//IL_04ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b1: Expected Obj, but got Unknown
		//IL_04cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d1: Expected Obj, but got Unknown
		//IL_04da: Unknown result type (might be due to invalid IL or missing references)
		//IL_04df: Expected Obj, but got Unknown
		//IL_04fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ff: Expected Obj, but got Unknown
		//IL_0508: Unknown result type (might be due to invalid IL or missing references)
		//IL_050d: Expected Obj, but got Unknown
		//IL_0528: Unknown result type (might be due to invalid IL or missing references)
		//IL_052d: Expected Obj, but got Unknown
		//IL_0536: Unknown result type (might be due to invalid IL or missing references)
		//IL_053b: Expected Obj, but got Unknown
		//IL_0556: Unknown result type (might be due to invalid IL or missing references)
		//IL_055b: Expected Obj, but got Unknown
		//IL_0564: Unknown result type (might be due to invalid IL or missing references)
		//IL_0569: Expected Obj, but got Unknown
		//IL_0584: Unknown result type (might be due to invalid IL or missing references)
		//IL_0589: Expected Obj, but got Unknown
		//IL_0592: Unknown result type (might be due to invalid IL or missing references)
		//IL_0597: Expected Obj, but got Unknown
		//IL_05b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b7: Expected Obj, but got Unknown
		//IL_05c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c5: Expected Obj, but got Unknown
		//IL_05e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e5: Expected Obj, but got Unknown
		//IL_05ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f3: Expected Obj, but got Unknown
		//IL_060e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0613: Expected Obj, but got Unknown
		//IL_061c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0621: Expected Obj, but got Unknown
		//IL_063c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0641: Expected Obj, but got Unknown
		//IL_064a: Unknown result type (might be due to invalid IL or missing references)
		//IL_064f: Expected Obj, but got Unknown
		//IL_066a: Unknown result type (might be due to invalid IL or missing references)
		//IL_066f: Expected Obj, but got Unknown
		//IL_0678: Unknown result type (might be due to invalid IL or missing references)
		//IL_067d: Expected Obj, but got Unknown
		//IL_0698: Unknown result type (might be due to invalid IL or missing references)
		//IL_069d: Expected Obj, but got Unknown
		//IL_06a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ab: Expected Obj, but got Unknown
		//IL_06c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_06cb: Expected Obj, but got Unknown
		//IL_06d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_06d9: Expected Obj, but got Unknown
		//IL_06f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_06f9: Expected Obj, but got Unknown
		//IL_0702: Unknown result type (might be due to invalid IL or missing references)
		//IL_0707: Expected Obj, but got Unknown
		//IL_029d: Expected I, but got Obj
		//IL_02b7: Expected VT, but got I4
		object obj2 = default;
		object obj = obj2 - 95;
		Quaternion[] array = new Quaternion[4];
		nint num = (nint)typeof(Vector3);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v68 @ rax_v5 (Il2CppClass<UnityEngine.Vector3>)+B8]");
		nint num2 = 0;
		nint num3 = (nint)typeof(Vector3);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ rax_v6 (Il2CppClass<UnityEngine.Vector3>)+B8]");
		nint num4 = 0;
		_ = Vector3.forwardVector;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v69 @ rcx_v4 (Il2CppStaticFields<UnityEngine.Vector3>)+50]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v80 @ rax_v7 (Il2CppStaticFields<UnityEngine.Vector3>)+20]");
		_ = 0;
		_ = Vector3.upVector;
		_ = 0;
		object obj3 = obj - 9;
		object obj4 = obj - 73;
		object obj5 = obj - 57;
		Quaternion.LookRotation_Injected(ref *(Vector3*)obj5, ref *(Vector3*)obj4, out *(Quaternion*)obj3);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-9]");
		_ = 0;
		nint num5 = (nint)typeof(Vector3);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v670 @ rcx_v65 (Il2CppClass<UnityEngine.Vector3>)+B8]");
		nint num6 = 0;
		nint num7 = (nint)typeof(Vector3);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v676 @ rcx_v66 (Il2CppClass<UnityEngine.Vector3>)+B8]");
		nint num8 = 0;
		_ = Vector3.rightVector;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v671 @ rax_v71 (Il2CppStaticFields<UnityEngine.Vector3>)+44]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v679 @ rax_v73 (Il2CppStaticFields<UnityEngine.Vector3>)+20]");
		_ = 0;
		_ = Vector3.upVector;
		_ = 0;
		object obj6 = obj + 7;
		object obj7 = obj - 41;
		object obj8 = obj - 25;
		Quaternion.LookRotation_Injected(ref *(Vector3*)obj8, ref *(Vector3*)obj7, out *(Quaternion*)obj6);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1+7]");
		_ = 0;
		nint num9 = (nint)typeof(Vector3);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v835 @ rcx_v70 (Il2CppClass<UnityEngine.Vector3>)+B8]");
		nint num10 = 0;
		nint num11 = (nint)typeof(Vector3);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v879 @ rcx_v71 (Il2CppClass<UnityEngine.Vector3>)+B8]");
		nint num12 = 0;
		_ = Vector3.backVector;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v836 @ rax_v79 (Il2CppStaticFields<UnityEngine.Vector3>)+5C]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v882 @ rax_v81 (Il2CppStaticFields<UnityEngine.Vector3>)+20]");
		_ = 0;
		_ = Vector3.upVector;
		_ = 0;
		object obj9 = obj - 9;
		object obj10 = obj - 57;
		object obj11 = obj - 73;
		Quaternion.LookRotation_Injected(ref *(Vector3*)obj11, ref *(Vector3*)obj10, out *(Quaternion*)obj9);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-9]");
		_ = 0;
		nint num13 = (nint)typeof(Vector3);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v980 @ rdx_v43 (Il2CppClass<UnityEngine.Vector3>)+B8]");
		nint num14 = 0;
		nint num15 = (nint)typeof(Vector3);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v932 @ rdx_v44 (Il2CppClass<UnityEngine.Vector3>)+B8]");
		nint num16 = 0;
		_ = Vector3.leftVector;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v981 @ rax_v87 (Il2CppStaticFields<UnityEngine.Vector3>)+38]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v992 @ rax_v89 (Il2CppStaticFields<UnityEngine.Vector3>)+20]");
		_ = 0;
		_ = Vector3.upVector;
		_ = 0;
		object obj12 = obj + 7;
		object obj13 = obj - 25;
		object obj14 = obj - 41;
		Quaternion.LookRotation_Injected(ref *(Vector3*)obj14, ref *(Vector3*)obj13, out *(Quaternion*)obj12);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1+7]");
		_ = 0;
		s_cardinalRotations = array;
		Quaternion[] array2 = new Quaternion[16];
		_ = Quaternion.identityQuaternion;
		_ = 0;
		_ = 0;
		object obj15 = obj + 7;
		object obj16 = obj - 25;
		Quaternion.Internal_FromEulerRad_Injected(ref *(Vector3*)obj16, out *(Quaternion*)obj15);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1+7]");
		_ = 0;
		_ = 0;
		_ = 0;
		object obj17 = obj - 9;
		object obj18 = obj - 41;
		Quaternion.Internal_FromEulerRad_Injected(ref *(Vector3*)obj18, out *(Quaternion*)obj17);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-9]");
		_ = 0;
		_ = 0;
		_ = 0;
		object obj19 = obj + 7;
		object obj20 = obj - 25;
		Quaternion.Internal_FromEulerRad_Injected(ref *(Vector3*)obj20, out *(Quaternion*)obj19);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1+7]");
		_ = 0;
		_ = 0;
		_ = 0;
		object obj21 = obj - 9;
		object obj22 = obj - 41;
		Quaternion.Internal_FromEulerRad_Injected(ref *(Vector3*)obj22, out *(Quaternion*)obj21);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-9]");
		_ = 0;
		_ = 0;
		_ = 0;
		object obj23 = obj + 7;
		object obj24 = obj - 25;
		Quaternion.Internal_FromEulerRad_Injected(ref *(Vector3*)obj24, out *(Quaternion*)obj23);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1+7]");
		_ = 0;
		_ = 0;
		_ = 0;
		object obj25 = obj - 9;
		object obj26 = obj - 41;
		Quaternion.Internal_FromEulerRad_Injected(ref *(Vector3*)obj26, out *(Quaternion*)obj25);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-9]");
		_ = 0;
		_ = 0;
		_ = 0;
		object obj27 = obj + 7;
		object obj28 = obj - 25;
		Quaternion.Internal_FromEulerRad_Injected(ref *(Vector3*)obj28, out *(Quaternion*)obj27);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1+7]");
		_ = 0;
		_ = 0;
		_ = 0;
		object obj29 = obj - 9;
		object obj30 = obj - 41;
		Quaternion.Internal_FromEulerRad_Injected(ref *(Vector3*)obj30, out *(Quaternion*)obj29);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-9]");
		_ = 0;
		_ = 0;
		_ = 0;
		object obj31 = obj + 7;
		object obj32 = obj - 25;
		Quaternion.Internal_FromEulerRad_Injected(ref *(Vector3*)obj32, out *(Quaternion*)obj31);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1+7]");
		_ = 0;
		_ = 0;
		_ = 0;
		object obj33 = obj - 9;
		object obj34 = obj - 41;
		Quaternion.Internal_FromEulerRad_Injected(ref *(Vector3*)obj34, out *(Quaternion*)obj33);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-9]");
		_ = 0;
		_ = 0;
		_ = 0;
		object obj35 = obj + 7;
		object obj36 = obj - 25;
		Quaternion.Internal_FromEulerRad_Injected(ref *(Vector3*)obj36, out *(Quaternion*)obj35);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1+7]");
		_ = 0;
		_ = 0;
		_ = 0;
		object obj37 = obj - 9;
		object obj38 = obj - 41;
		Quaternion.Internal_FromEulerRad_Injected(ref *(Vector3*)obj38, out *(Quaternion*)obj37);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-9]");
		_ = 0;
		_ = 0;
		_ = 0;
		object obj39 = obj + 7;
		object obj40 = obj - 25;
		Quaternion.Internal_FromEulerRad_Injected(ref *(Vector3*)obj40, out *(Quaternion*)obj39);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1+7]");
		_ = 0;
		_ = 0;
		_ = 0;
		object obj41 = obj - 9;
		object obj42 = obj - 41;
		Quaternion.Internal_FromEulerRad_Injected(ref *(Vector3*)obj42, out *(Quaternion*)obj41);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-9]");
		_ = 0;
		_ = Quaternion.identityQuaternion;
		s_edgeMaskRotations = array2;
		nint num17 = (nint)typeof(TileVisGroupSO);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v752 @ rax_v145 (Il2CppClass<Core.Level.TileVisGroupSO>)+B8]");
		nint num18 = 0;
		s_halfStepOffset = (Vector2)1065353216;
		_ = 1065353216;
	}
}
