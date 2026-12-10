using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Actors.Types;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Serialization;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;

namespace Core.Actors.Modules;

[Serializable]
public class PositionModule : ActorModule
{
	[Serializable]
	public struct Component : IActorComponent, IChildSerializer, IDisposable
	{
		[Serializable]
		public struct LevelPosition : IChildSerializer, IEquatable<LevelPosition>
		{
			private enum PosSerializeFlags
			{
				NONE = 0,
				LOCAL_X = 2,
				LOCAL_Y = 4,
				LOCAL_Z = 8,
				POS_X = 0x10,
				POS_Y = 0x20,
				POS_Z = 0x40
			}

			private Vector3 m_position;

			private Vector3 m_localOffsets;

			private int m_localOffsetRotation;

			private LevelData.Level m_level;

			private Vector3 <RawWorldPosition>k__BackingField;

			private Vector3 <RotatedWorldPosition>k__BackingField;

			public unsafe Vector3 LocalOffsets
			{
				get
				{
					//IL_000f: Expected F4, but got VT
					//IL_000a: Expected native int or pointer, but got VT
					//IL_0024: Expected F4, but got I
					//IL_001f: Expected native int or pointer, but got VT
					Vector3 vector = default;
					((Vector3*)(nint)vector)->x = (float)m_localOffsets;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+14]");
					((Vector3*)(nint)vector)->z = 0f;
					return vector;
				}
			}

			public LevelData.Level Level => m_level;

			public unsafe Vector3 RawWorldPosition
			{
				get
				{
					//IL_000f: Expected F4, but got VT
					//IL_000a: Expected native int or pointer, but got VT
					//IL_0024: Expected F4, but got I
					//IL_001f: Expected native int or pointer, but got VT
					Vector3 vector = default;
					((Vector3*)(nint)vector)->x = (float)<RawWorldPosition>k__BackingField;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
					((Vector3*)(nint)vector)->z = 0f;
					return vector;
				}
				private set
				{
					//IL_000f: Expected VT, but got F4
					<RawWorldPosition>k__BackingField = (Vector3)value.x;
					_ = value.z;
				}
			}

			public unsafe Vector3 RotatedWorldPosition
			{
				get
				{
					//IL_000f: Expected F4, but got VT
					//IL_000a: Expected native int or pointer, but got VT
					//IL_0024: Expected F4, but got I
					//IL_001f: Expected native int or pointer, but got VT
					Vector3 vector = default;
					((Vector3*)(nint)vector)->x = (float)<RotatedWorldPosition>k__BackingField;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
					((Vector3*)(nint)vector)->z = 0f;
					return vector;
				}
				private set
				{
					//IL_000f: Expected VT, but got F4
					<RotatedWorldPosition>k__BackingField = (Vector3)value.x;
					_ = value.z;
				}
			}

			public unsafe Vector3 WorldPosition
			{
				get
				{
					//IL_005a: Expected F4, but got VT
					//IL_0055: Expected native int or pointer, but got VT
					//IL_006f: Expected F4, but got I
					//IL_006a: Expected native int or pointer, but got VT
					//IL_0031: Expected F4, but got VT
					//IL_002c: Expected native int or pointer, but got VT
					//IL_0046: Expected F4, but got I
					//IL_0041: Expected native int or pointer, but got VT
					Vector3 vector = default;
					if (m_localOffsetRotation == 0)
					{
						((Vector3*)(nint)vector)->x = (float)<RawWorldPosition>k__BackingField;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
						((Vector3*)(nint)vector)->z = 0f;
						return vector;
					}
					((Vector3*)(nint)vector)->x = (float)<RotatedWorldPosition>k__BackingField;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
					((Vector3*)(nint)vector)->z = 0f;
					return vector;
				}
			}

			public unsafe Vector3 Position
			{
				get
				{
					//IL_000f: Expected F4, but got VT
					//IL_000a: Expected native int or pointer, but got VT
					//IL_0024: Expected F4, but got I
					//IL_001f: Expected native int or pointer, but got VT
					Vector3 vector = default;
					((Vector3*)(nint)vector)->x = (float)m_position;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+8]");
					((Vector3*)(nint)vector)->z = 0f;
					return vector;
				}
			}

			public void Serialize(Serializer a_serializer)
			{
				nint num = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v52 @ rbx_v1 (Il2CppMethodInfo)+38]");
				if ((nint)0 == 0)
				{
				}
				SerializationManager instance = Singleton<SerializationManager>.Instance;
				Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 108 Invalid \"Jump target not found in method: 0x180E07D40\"");
				throw new NullReferenceException();
			}

			public unsafe void SerializeChild(Serializer a_serializer)
			{
				//IL_0080: Expected F4, but got VT
				//IL_0090: Expected VT, but got I
				//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
				//IL_00a7: Expected Obj, but got Unknown
				//IL_00b0: Invalid comparison between Obj and F4
				//IL_00bf: Expected Obj, but got I4
				//IL_0618: Unknown result type (might be due to invalid IL or missing references)
				//IL_061d: Expected Obj, but got Unknown
				//IL_0626: Invalid comparison between Obj and F4
				//IL_04a3: Expected I, but got Obj
				//IL_04c7: Expected F4, but got VT
				//IL_0511: Expected F4, but got I
				//IL_07ca: Unknown result type (might be due to invalid IL or missing references)
				//IL_07cf: Expected Obj, but got Unknown
				//IL_07d8: Invalid comparison between Obj and F4
				//IL_00d6: Expected Obj, but got I4
				//IL_05b8: Expected I, but got Obj
				//IL_05f9: Expected Obj, but got I
				//IL_064a: Expected Obj, but got I
				//IL_0660: Expected Obj, but got VT
				//IL_0676: Invalid comparison between Obj and F4
				//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
				//IL_00e9: Expected Obj, but got Unknown
				//IL_076b: Unknown result type (might be due to invalid IL or missing references)
				//IL_0770: Expected Ref, but got Unknown
				//IL_079d: Expected Obj, but got I
				//IL_0524: Expected I, but got Obj
				//IL_0556: Expected F4, but got VT
				//IL_05a0: Expected F4, but got I
				//IL_07fc: Unknown result type (might be due to invalid IL or missing references)
				//IL_0801: Expected Obj, but got Unknown
				//IL_080a: Invalid comparison between Obj and F4
				//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
				//IL_0101: Expected Obj, but got Unknown
				//IL_06d3: Expected Obj, but got I
				//IL_0044: Expected F4, but got I
				//IL_0692: Unknown result type (might be due to invalid IL or missing references)
				//IL_0697: Expected Obj, but got Unknown
				//IL_06a0: Invalid comparison between Obj and F4
				//IL_0114: Unknown result type (might be due to invalid IL or missing references)
				//IL_0119: Expected Obj, but got Unknown
				//IL_0834: Expected Obj, but got I
				//IL_0165: Unknown result type (might be due to invalid IL or missing references)
				//IL_016a: Expected Ref, but got Unknown
				//IL_0191: Expected Obj, but got I
				//IL_019a: Expected F4, but got I4
				//IL_012c: Unknown result type (might be due to invalid IL or missing references)
				//IL_0131: Expected Obj, but got Unknown
				//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
				//IL_01ad: Expected Ref, but got Unknown
				//IL_01d4: Expected Obj, but got I
				//IL_01dd: Expected F4, but got I4
				//IL_03cf: Expected Obj, but got Ref
				//IL_0144: Unknown result type (might be due to invalid IL or missing references)
				//IL_0149: Expected Obj, but got Unknown
				//IL_024b: Expected F4, but got VT
				//IL_01eb: Unknown result type (might be due to invalid IL or missing references)
				//IL_01f0: Expected Ref, but got Unknown
				//IL_0217: Expected Obj, but got I
				//IL_0220: Expected F4, but got I4
				//IL_086c: Expected Obj, but got I
				//IL_0237: Expected VT, but got I
				//IL_02a6: Expected Obj, but got I
				//IL_0720: Expected I, but got Obj
				//IL_043f: Expected Obj, but got I
				//IL_0457: Expected VT, but got F4
				//IL_0475: Expected VT, but got F4
				//IL_030c: Expected Obj, but got I
				//IL_0266: Unknown result type (might be due to invalid IL or missing references)
				//IL_026b: Expected Ref, but got Unknown
				//IL_028b: Expected F4, but got I4
				//IL_02cc: Unknown result type (might be due to invalid IL or missing references)
				//IL_02d1: Expected Ref, but got Unknown
				//IL_02f1: Expected F4, but got I4
				//IL_0332: Unknown result type (might be due to invalid IL or missing references)
				//IL_0337: Expected Ref, but got Unknown
				//IL_0357: Expected F4, but got I4
				//IL_0397: Expected F4, but got I
				//IL_03a9: Expected VT, but got I
				_ = 0;
				_ = 0;
				float num3 = default;
				if (!a_serializer.<IsNetworking>k__BackingField)
				{
					nint num = (nint)typeof(Vector3);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v98 @ rax_v47 (Il2CppClass<UnityEngine.Vector3>)+B8]");
					nint num2 = 0;
					a_serializer.AddInternalFloat(14, ref System.Runtime.CompilerServices.Unsafe.As<LevelPosition, float>(ref this), (float)Vector3.zeroVector);
					a_serializer.AddInternalFloat(14, ref System.Runtime.CompilerServices.Unsafe.As<LevelPosition, float>(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref this, 4)), num3);
					ref LevelPosition value = ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref this, 8);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v103 @ rcx_v32 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
					a_serializer.AddInternalFloat(14, ref System.Runtime.CompilerServices.Unsafe.As<LevelPosition, float>(ref value), 0f);
					nint num4 = (nint)typeof(Vector3);
					ref float value2 = ref System.Runtime.CompilerServices.Unsafe.As<LevelPosition, float>(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref this, 12));
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v389 @ rax_v52 (Il2CppClass<UnityEngine.Vector3>)+B8]");
					nint num5 = 0;
					a_serializer.AddInternalFloat(14, ref value2, (float)Vector3.zeroVector);
					a_serializer.AddInternalFloat(14, ref System.Runtime.CompilerServices.Unsafe.As<LevelPosition, float>(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref this, 16)), num3);
					ref LevelPosition value3 = ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref this, 20);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v393 @ rcx_v37 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
					a_serializer.AddInternalFloat(14, ref System.Runtime.CompilerServices.Unsafe.As<LevelPosition, float>(ref value3), 0f);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v393 @ rcx_v37 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
					float num6 = 0f;
				}
				else
				{
					_ = 0;
					if (!a_serializer.m_isReading)
					{
						float num7 = (float)m_position;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
						Vector3 vector = (Vector3)0;
						Vector3 position = m_position;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
						object obj = position & 0;
						bool flag = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)0.01f);
						object obj2 = 0;
						if (!flag)
						{
							obj2 = 16;
						}
						object obj3 = num3 & vector;
						if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj3) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)0.01f))
						{
							obj2 |= 0x20;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+8]");
						object obj4 = 0 & vector;
						if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj4) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)0.01f))
						{
							obj2 |= 0x40;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+14]");
						object obj5 = 0;
						_ = m_localOffsets;
						object obj6 = m_localOffsets & vector;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+14]");
						_ = 0;
						if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj6) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)0.01f))
						{
							obj2 |= 2;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-2C]");
						object obj7 = 0 & vector;
						if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj7) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)0.01f))
						{
							obj2 |= 4;
						}
						object obj8 = obj5 & vector;
						bool flag2 = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj8) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)0.01f);
						float num6 = 0.01f;
						if (!flag2)
						{
							object obj9 = obj2 | 8;
							num6 = 0.01f;
						}
					}
					else
					{
						nint num8 = (nint)typeof(Vector3);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v239 @ rax_v44 (Il2CppClass<UnityEngine.Vector3>)+B8]");
						nint num9 = 0;
						Vector3 vector = Vector3.zeroVector;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v240 @ rcx_v29 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
						_ = 0;
						_ = Vector3.zeroVector;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v240 @ rcx_v29 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
						object obj5 = 0;
						float num7 = num3;
					}
					object obj10 = default;
					a_serializer.AddByte(14, ref *(byte*)(obj10 + 40), 0);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp+28]");
					object obj11 = (nint)0 & (nint)2;
					if (obj11 != null)
					{
						a_serializer.AddFloatQuantised(14, ref *(float*)(obj10 - 48), 0f);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-28]");
						object obj5 = 0;
						float num6 = 0f;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp+28]");
					object obj12 = (nint)0 & (nint)4;
					if (obj12 != null)
					{
						a_serializer.AddFloatQuantised(14, ref *(float*)(obj10 - 44), 0f);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-28]");
						object obj5 = 0;
						float num6 = 0f;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp+28]");
					object obj13 = (nint)0 & (nint)8;
					if (obj13 != null)
					{
						a_serializer.AddFloatQuantised(14, ref *(float*)(obj10 - 40), 0f);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-28]");
						object obj5 = 0;
						float num6 = 0f;
					}
					if (a_serializer.m_isReading)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-30]");
						m_localOffsets = (Vector3)0;
						nint num10 = (nint)typeof(Vector3);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v589 @ rax_v26 (Il2CppClass<UnityEngine.Vector3>)+B8]");
						nint num11 = 0;
						Vector3 vector = Vector3.zeroVector;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v590 @ rcx_v22 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
						_ = 0;
						_ = Vector3.zeroVector;
						float num12 = num3;
						float num7 = num3;
					}
					else
					{
						float num12 = (float)m_position;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+8]");
						_ = 0;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp+28]");
					object obj14 = (nint)0 & (nint)0x10;
					if (obj14 != null)
					{
						a_serializer.AddFloatQuantised(14, ref *(float*)(obj10 - 48), 0f);
						float num6 = 0f;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp+28]");
					object obj15 = (nint)0 & (nint)0x20;
					if (obj15 != null)
					{
						a_serializer.AddFloatQuantised(14, ref *(float*)(obj10 - 44), 0f);
						float num6 = 0f;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp+28]");
					object obj16 = (nint)0 & (nint)0x40;
					if (obj16 != null)
					{
						a_serializer.AddFloatQuantised(14, ref *(float*)(obj10 - 40), 0f);
						float num6 = 0f;
					}
					bool flag3 = !a_serializer.m_isReading;
					byte b = 0;
					if (!flag3)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-30]");
						float num12 = 0f;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-30]");
						m_position = (Vector3)0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-28]");
						_ = 0;
						b = 0;
					}
				}
				object obj17 = (object)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref this, 28));
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180032710");
				a_serializer.AddInt(73, ref System.Runtime.CompilerServices.Unsafe.As<LevelPosition, int>(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref this, 24)));
				if (a_serializer.m_isReading)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+14]");
					nint num13 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+8]");
					object obj18 = num13 + 0;
					_ = m_localOffsets;
					_ = m_position;
					<RawWorldPosition>k__BackingField = (Vector3)num3;
					Vector3 rotatedWorldPosition = GetRotatedWorldPosition();
					<RotatedWorldPosition>k__BackingField = (Vector3)rotatedWorldPosition.x;
					_ = rotatedWorldPosition.z;
				}
			}

			public void SetDefaultValues()
			{
			}

			public LevelPosition(LevelPosition a_position)
			{
				//IL_0057: Expected I, but got Obj
				//IL_0044: Expected Obj, but got I
				//IL_00be: Unknown result type (might be due to invalid IL or missing references)
				//IL_00c3: Expected Obj, but got Unknown
				//IL_0022: Expected Obj, but got I
				nint num = (nint)typeof(Vector3);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v43 @ rax_v2 (Il2CppClass<UnityEngine.Vector3>)+B8]");
				nint num2 = 0;
				m_localOffsets = Vector3.zeroVector;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v44 @ r8_v1 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
				_ = 0;
				Vector3 position;
				object obj;
				if (a_position.m_localOffsetRotation == 0)
				{
					position = a_position.<RawWorldPosition>k__BackingField;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
					obj = 0;
				}
				else
				{
					position = a_position.<RotatedWorldPosition>k__BackingField;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
					obj = 0;
				}
				m_position = position;
				object obj2 = obj;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v44 @ r8_v1 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
				object obj3 = obj2 + 0;
				m_level = a_position.m_level;
				m_localOffsetRotation = 0;
				Vector3 vector = default;
				<RawWorldPosition>k__BackingField = vector;
				<RotatedWorldPosition>k__BackingField = vector;
			}

			public LevelPosition(Vector3 a_position, LevelData.Level a_level)
			{
				//IL_000f: Expected VT, but got F4
				//IL_002c: Expected I, but got Obj
				//IL_0064: Expected Obj, but got I
				m_position = (Vector3)a_position.x;
				_ = a_position.z;
				nint num = (nint)typeof(Vector3);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v33 @ rax_v3 (Il2CppClass<UnityEngine.Vector3>)+B8]");
				nint num2 = 0;
				m_localOffsets = Vector3.zeroVector;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rcx_v2 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
				nint num3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+8]");
				object obj = num3 + 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rcx_v2 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
				_ = 0;
				m_level = a_level;
				m_localOffsetRotation = 0;
				Vector3 vector = default;
				<RawWorldPosition>k__BackingField = vector;
				<RotatedWorldPosition>k__BackingField = vector;
			}

			public LevelPosition(Vector3 a_position, Vector3 a_localOffsets, LevelData.Level a_level)
			{
				//IL_0028: Expected VT, but got F4
				//IL_0037: Expected VT, but got F4
				float num = a_localOffsets.z + a_position.z;
				m_position = (Vector3)a_position.x;
				m_localOffsets = (Vector3)a_localOffsets.x;
				_ = a_position.z;
				_ = a_localOffsets.z;
				m_level = a_level;
				m_localOffsetRotation = 0;
				Vector3 vector = default;
				<RawWorldPosition>k__BackingField = vector;
				<RotatedWorldPosition>k__BackingField = vector;
			}

			public void Rotate(int a_rotation)
			{
				//IL_0102: Expected VT, but got F4
				int localOffsetRotation;
				if (a_rotation > 90)
				{
					if (a_rotation == 180)
					{
						localOffsetRotation = 2;
					}
					else
					{
						if (a_rotation != 270)
						{
							goto IL_00d0;
						}
						localOffsetRotation = 3;
					}
				}
				else if (a_rotation == 0)
				{
					localOffsetRotation = 0;
				}
				else
				{
					bool flag = a_rotation == 90;
					localOffsetRotation = 1;
					if (!flag)
					{
						goto IL_00d0;
					}
				}
				goto IL_00df;
				IL_00d0:
				localOffsetRotation = m_localOffsetRotation;
				goto IL_00df;
				IL_00df:
				m_localOffsetRotation = localOffsetRotation;
				Vector3 rotatedWorldPosition = GetRotatedWorldPosition();
				<RotatedWorldPosition>k__BackingField = (Vector3)rotatedWorldPosition.x;
				_ = rotatedWorldPosition.z;
			}

			private unsafe Vector3 GetRotatedWorldPosition()
			{
				//IL_0033: Expected F4, but got VT
				//IL_002e: Expected native int or pointer, but got VT
				//IL_0048: Expected F4, but got I
				//IL_0043: Expected native int or pointer, but got VT
				//IL_005d: Expected Obj, but got I4
				//IL_0086: Expected native int or pointer, but got VT
				//IL_0093: Expected native int or pointer, but got VT
				Vector3 vector = default;
				if (m_localOffsetRotation == 0)
				{
					((Vector3*)(nint)vector)->x = (float)<RawWorldPosition>k__BackingField;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
					((Vector3*)(nint)vector)->z = 0f;
					return vector;
				}
				object obj = m_localOffsetRotation * 90;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180851FB0");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+8]");
				object obj2 = default;
				float z = 0f + (float)obj2;
				float x = default;
				((Vector3*)(nint)vector)->x = x;
				((Vector3*)(nint)vector)->z = z;
				return vector;
			}

			private void SetRawWorldPosition(Vector3 a_value)
			{
				//IL_000f: Expected VT, but got F4
				//IL_0032: Expected VT, but got F4
				<RawWorldPosition>k__BackingField = (Vector3)a_value.x;
				_ = a_value.z;
				Vector3 rotatedWorldPosition = GetRotatedWorldPosition();
				<RotatedWorldPosition>k__BackingField = (Vector3)rotatedWorldPosition.x;
				_ = rotatedWorldPosition.z;
			}

			public void Set(Vector3 a_position)
			{
				//IL_0015: Unknown result type (might be due to invalid IL or missing references)
				//IL_001a: Expected Obj, but got Unknown
				//IL_0029: Expected VT, but got F4
				//IL_005b: Expected VT, but got F4
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+14]");
				object obj = 0 + a_position.z;
				m_position = (Vector3)a_position.x;
				_ = a_position.z;
				Vector3 vector = default;
				<RawWorldPosition>k__BackingField = vector;
				Vector3 rotatedWorldPosition = GetRotatedWorldPosition();
				<RotatedWorldPosition>k__BackingField = (Vector3)rotatedWorldPosition.x;
				_ = rotatedWorldPosition.z;
			}

			public void Set(Vector3 a_position, Vector3 a_localOffsets)
			{
				//IL_0028: Expected VT, but got F4
				//IL_0037: Expected VT, but got F4
				//IL_0073: Expected VT, but got F4
				float num = a_localOffsets.z + a_position.z;
				m_position = (Vector3)a_position.x;
				m_localOffsets = (Vector3)a_localOffsets.x;
				_ = a_position.z;
				_ = a_localOffsets.z;
				Vector3 vector = default;
				<RawWorldPosition>k__BackingField = vector;
				Vector3 rotatedWorldPosition = GetRotatedWorldPosition();
				<RotatedWorldPosition>k__BackingField = (Vector3)rotatedWorldPosition.x;
				_ = rotatedWorldPosition.z;
			}

			public void SetLocalOffsets(Vector3 a_localPos)
			{
				//IL_002b: Expected VT, but got F4
				//IL_005d: Expected VT, but got F4
				float num = a_localPos.z;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+8]");
				float num2 = num + 0f;
				m_localOffsets = (Vector3)a_localPos.x;
				_ = a_localPos.z;
				Vector3 vector = default;
				<RawWorldPosition>k__BackingField = vector;
				Vector3 rotatedWorldPosition = GetRotatedWorldPosition();
				<RotatedWorldPosition>k__BackingField = (Vector3)rotatedWorldPosition.x;
				_ = rotatedWorldPosition.z;
			}

			public void Set(Vector3 a_position, Vector3 a_localOffsets, LevelData.Level a_level)
			{
				//IL_0028: Expected VT, but got F4
				//IL_0037: Expected VT, but got F4
				//IL_0073: Expected VT, but got F4
				float num = a_localOffsets.z + a_position.z;
				m_position = (Vector3)a_position.x;
				m_localOffsets = (Vector3)a_localOffsets.x;
				_ = a_position.z;
				_ = a_localOffsets.z;
				Vector3 vector = default;
				<RawWorldPosition>k__BackingField = vector;
				Vector3 rotatedWorldPosition = GetRotatedWorldPosition();
				<RotatedWorldPosition>k__BackingField = (Vector3)rotatedWorldPosition.x;
				m_level = a_level;
				_ = rotatedWorldPosition.z;
			}

			public void Set(LevelData.Level a_level)
			{
				m_level = a_level;
			}

			public void SetY(float a_floorHeight)
			{
				//IL_0022: Expected Obj, but got I
				//IL_004a: Expected VT, but got F4
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+14]");
				nint num = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+8]");
				object obj = num + 0;
				Vector3 vector = default;
				<RawWorldPosition>k__BackingField = vector;
				Vector3 rotatedWorldPosition = GetRotatedWorldPosition();
				<RotatedWorldPosition>k__BackingField = (Vector3)rotatedWorldPosition.x;
				_ = rotatedWorldPosition.z;
			}

			public unsafe override string ToString()
			{
				//IL_01e5: Expected VT, but got Obj
				//IL_002a: Expected I, but got Obj
				//IL_00a3: Expected I, but got Obj
				//IL_010b: Expected I, but got Obj
				//IL_01c5: Expected VT, but got Ref
				//IL_0173: Expected I, but got Obj
				object[] array = new object[4];
				object obj2 = default;
				object obj = (LevelData.Level)obj2;
				if (obj != null)
				{
					nint num = (nint)array;
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
					object obj3 = default;
					if (obj3 == null)
					{
						ArrayTypeMismatchException ex = new ArrayTypeMismatchException();
						throw ex;
					}
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
				if (m_localOffsetRotation == 0)
				{
					Vector3 vector = <RawWorldPosition>k__BackingField;
				}
				else
				{
					Vector3 vector = <RotatedWorldPosition>k__BackingField;
				}
				Vector3 vector2 = default;
				object obj4 = vector2;
				if (obj4 != null)
				{
					nint num2 = (nint)array;
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
					object obj5 = default;
					if (obj5 == null)
					{
						ArrayTypeMismatchException ex2 = new ArrayTypeMismatchException();
						throw ex2;
					}
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
				object obj6 = vector2;
				if (obj6 != null)
				{
					nint num3 = (nint)array;
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
					object obj7 = default;
					if (obj7 == null)
					{
						ArrayTypeMismatchException ex3 = new ArrayTypeMismatchException();
						throw ex3;
					}
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
				object obj8 = vector2;
				if (obj8 != null)
				{
					nint num4 = (nint)array;
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
					object obj9 = default;
					if (obj9 == null)
					{
						ArrayTypeMismatchException ex4 = new ArrayTypeMismatchException();
						throw ex4;
					}
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
				System.ParamsArray paramsArray = new System.ParamsArray(array);
				object obj10 = default;
				return string.FormatHelper((IFormatProvider)null, "[{0}] {1} (Pos:{2} Local:{3})", (System.ParamsArray)(&obj10));
			}

			public static int GetDistance(LevelPosition a_positionA, LevelPosition a_positionB)
			{
				//IL_0064: Expected Obj, but got I
				//IL_0042: Expected Obj, but got I
				//IL_00a8: Expected Obj, but got I
				//IL_00ec: Expected Obj, but got VT
				//IL_0086: Expected Obj, but got I
				Vector3 vector;
				object obj;
				if (a_positionA.m_localOffsetRotation == 0)
				{
					vector = a_positionA.<RawWorldPosition>k__BackingField;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_positionA @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
					obj = 0;
				}
				else
				{
					vector = a_positionA.<RotatedWorldPosition>k__BackingField;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_positionA @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
					obj = 0;
				}
				Vector3 vector2;
				object obj2;
				if (a_positionB.m_localOffsetRotation == 0)
				{
					vector2 = a_positionB.<RawWorldPosition>k__BackingField;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_positionB @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
					obj2 = 0;
				}
				else
				{
					vector2 = a_positionB.<RotatedWorldPosition>k__BackingField;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_positionB @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
					obj2 = 0;
				}
				object obj4 = default;
				object obj5 = default;
				object obj3 = obj4 - obj5;
				object obj6 = vector - vector2;
				object obj7 = obj - obj2;
				object obj8 = obj3 * obj3;
				object obj9 = obj6 * obj6;
				object obj10 = obj7 * obj7;
				object obj11 = obj8 + obj9;
				object obj12 = obj11 + obj10;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805A68A0");
				int result = default;
				return result;
			}

			public bool Equals(LevelPosition other)
			{
				//IL_001d: Invalid comparison between VT and I4
				//IL_008f: Expected Obj, but got I
				//IL_0070: Expected Obj, but got I
				//IL_00d3: Expected Obj, but got I
				//IL_00b1: Expected Obj, but got I
				int num = other.m_localOffsetRotation >> 32;
				if (m_level == (LevelData.Level)(object)num)
				{
					Vector3 vector;
					object obj;
					if (m_localOffsetRotation == 0)
					{
						vector = <RawWorldPosition>k__BackingField;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
						obj = 0;
					}
					else
					{
						vector = <RotatedWorldPosition>k__BackingField;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
						obj = 0;
					}
					Vector3 vector2;
					object obj2;
					if (other.m_localOffsetRotation == 0)
					{
						vector2 = other.<RawWorldPosition>k__BackingField;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [other @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
						obj2 = 0;
					}
					else
					{
						vector2 = other.<RotatedWorldPosition>k__BackingField;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [other @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
						obj2 = 0;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"jp short 0000000180E08C52h\"");
					if (vector == vector2)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"jp short 0000000180E08C52h\"");
						object obj3 = default;
						object obj4 = default;
						if (obj3 == obj4)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"jp short 0000000180E08C52h\"");
							if (obj == obj2)
							{
								return true;
							}
						}
					}
				}
				return false;
			}

			public override bool Equals(object obj)
			{
				//IL_0013: Expected I, but got Obj
				//IL_0057: Expected I, but got Obj
				//IL_01cd: Expected I4, but got Obj
				//IL_009c: Expected Obj, but got I
				//IL_00a6: Invalid comparison between VT and Obj
				//IL_0118: Expected Obj, but got I
				//IL_00f9: Expected Obj, but got I
				//IL_024b: Invalid comparison between VT and Obj
				//IL_0137: Expected Obj, but got I
				//IL_0147: Expected Obj, but got I
				if (obj != null)
				{
					nint num = (nint)typeof(LevelPosition);
					bool flag = (object)obj.GetType() != typeof(LevelPosition);
					object obj2 = null;
					if (!flag)
					{
						obj2 = obj;
					}
					if (obj2 != null)
					{
						nint num2 = (nint)obj;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v86 @ rcx_v3 (Il2CppClass<System.Object>)+40]");
						nint num3 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v43 @ rdx_v2 (Il2CppClass<Core.Actors.Modules.PositionModule+Component+LevelPosition>)+40]");
						if (num3 != 0)
						{
							InvalidCastException ex = new InvalidCastException();
							return (byte)(int)ex != 0;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [obj @ rdx (System.Object)+28]");
						object obj3 = (nint)0 >> 32;
						if (m_level == (LevelData.Level)obj3)
						{
							Vector3 vector;
							object obj4;
							if (m_localOffsetRotation == 0)
							{
								vector = <RawWorldPosition>k__BackingField;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
								obj4 = 0;
							}
							else
							{
								vector = <RotatedWorldPosition>k__BackingField;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
								obj4 = 0;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm4,8\"");
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [obj @ rdx (System.Object)+20]");
							object obj5;
							object obj6;
							if ((nint)0 == 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm3,8\"");
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [obj @ rdx (System.Object)+30]");
								obj5 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [obj @ rdx (System.Object)+30]");
								obj6 = 0;
							}
							else
							{
								object obj7 = default;
								obj5 = obj7;
								object obj8 = default;
								obj6 = obj8;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"jp short 0000000180E08D7Ch\"");
							if (vector == (Vector3)obj5)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"jp short 0000000180E08D7Ch\"");
								object obj9 = default;
								object obj10 = default;
								if (obj9 == obj10)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"jp short 0000000180E08D7Ch\"");
									if (obj4 == obj6)
									{
										return true;
									}
								}
							}
						}
					}
				}
				return false;
			}

			public unsafe override int GetHashCode()
			{
				//IL_0019: Expected VT, but got Ref
				if (m_localOffsetRotation == 0)
				{
				}
				object obj = default;
				return HashCode.Combine(m_level, (Vector3)(&obj));
			}
		}

		[Serializable]
		private sealed class <>c
		{
			public static readonly <>c <>9;

			static <>c()
			{
				<>c obj = new <>c();
				<>9 = obj;
			}

			internal unsafe LevelPosition <.cctor>b__59_0(Component a_component)
			{
				//IL_000d: Expected native int or pointer, but got VT
				//IL_0034: Expected VT, but got I
				//IL_002f: Expected native int or pointer, but got VT
				LevelPosition levelPosition = default;
				((LevelPosition*)(nint)levelPosition)->m_position = (Vector3)a_component.m_levelPosition;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_component @ r8 (Core.Actors.Modules.PositionModule+Component)+14]");
				_ = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_component @ r8 (Core.Actors.Modules.PositionModule+Component)+24]");
				((LevelPosition*)(nint)levelPosition)-><RawWorldPosition>k__BackingField = (Vector3)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_component @ r8 (Core.Actors.Modules.PositionModule+Component)+34]");
				_ = 0;
				return levelPosition;
			}
		}

		public static ComponentCollection<Component> Components;

		private int <ActorId>k__BackingField = 0;

		private LevelPosition m_levelPosition = (LevelPosition)a_position.m_position;

		private static Dictionary<string, IActorComponent.ComponentValueDelegate<LevelPosition, Component>> GetValue_LevelPosition;

		public Type SystemType
		{
			get
			{
				//IL_001d: Unknown result type (might be due to invalid IL or missing references)
				//IL_0022: Expected Obj, but got Unknown
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
				object obj2 = default;
				object obj = obj2 + 32;
				Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
				Type result = default;
				return result;
			}
		}

		public int ActorId
		{
			get
			{
				return <ActorId>k__BackingField;
			}
			set
			{
				<ActorId>k__BackingField = value;
			}
		}

		public Vector2Int CellOffset
		{
			get
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"cvttss2si eax,dword ptr [rsp]\"");
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"cvttss2si eax,dword ptr [rcx+18h]\"");
				Vector2Int result = default;
				return result;
			}
		}

		public unsafe LevelPosition Position
		{
			get
			{
				//IL_000a: Expected native int or pointer, but got VT
				//IL_0031: Expected VT, but got I
				//IL_002c: Expected native int or pointer, but got VT
				LevelPosition levelPosition = default;
				((LevelPosition*)(nint)levelPosition)->m_position = (Vector3)m_levelPosition;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component)+14]");
				_ = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component)+24]");
				((LevelPosition*)(nint)levelPosition)-><RawWorldPosition>k__BackingField = (Vector3)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component)+34]");
				_ = 0;
				return levelPosition;
			}
		}

		public LevelData.Level Level
		{
			get
			{
				//IL_000d: Expected VT, but got I
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component)+20]");
				return (LevelData.Level)0;
			}
		}

		public unsafe Vector3 GridWorldPosition
		{
			get
			{
				//IL_006c: Expected F4, but got I
				//IL_0067: Expected native int or pointer, but got VT
				//IL_0081: Expected F4, but got I
				//IL_007c: Expected native int or pointer, but got VT
				//IL_003d: Expected F4, but got I
				//IL_0038: Expected native int or pointer, but got VT
				//IL_0052: Expected F4, but got I
				//IL_004d: Expected native int or pointer, but got VT
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component)+1C]");
				Vector3 vector = default;
				if ((nint)0 == 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component)+24]");
					((Vector3*)(nint)vector)->x = 0f;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component)+2C]");
					((Vector3*)(nint)vector)->z = 0f;
					return vector;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component)+30]");
				((Vector3*)(nint)vector)->x = 0f;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component)+38]");
				((Vector3*)(nint)vector)->z = 0f;
				return vector;
			}
		}

		public unsafe Vector3 UnityWorldPosition
		{
			get
			{
				//IL_0052: Expected Obj, but got I
				//IL_003d: Expected Obj, but got I
				//IL_00c8: Expected VT, but got Obj
				//IL_008d: Expected VT, but got Ref
				//IL_008d: Expected VT, but got I
				//IL_009e: Expected native int or pointer, but got VT
				//IL_00b0: Expected native int or pointer, but got VT
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component)+1C]");
				if ((nint)0 == 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component)+24]");
					object obj = 0;
				}
				else
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component)+30]");
					object obj = 0;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
				GridManager gridManager = default;
				if ((object)gridManager != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component)+20]");
					object obj2 = default;
					Vector3 vector = gridManager.GridToUnityWorldSpace((LevelData.Level)0, (Vector3)(&obj2));
					Vector3 vector2 = default;
					((Vector3*)(nint)vector2)->x = vector.x;
					((Vector3*)(nint)vector2)->z = vector.z;
					return vector2;
				}
				NullReferenceException ex = new NullReferenceException();
				return (Vector3)ex;
			}
		}

		public unsafe bool TryGet(int a_actorId)
		{
			//IL_0027: Expected I4, but got Obj
			//IL_0010: Expected Obj, but got Ref
			if (Components != null)
			{
				return ((ComponentCollection<Component>)System.Runtime.CompilerServices.Unsafe.AsPointer(ref this)).TryGet(a_actorId, out this);
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}

		public void Remove(int a_actorId)
		{
			Components.Remove(a_actorId);
		}

		public unsafe void Add(int a_actorId, bool a_replaceIfExists = false)
		{
			//IL_001f: Expected VT, but got Ref
			object obj = default;
			bool a_triggerCommitEvent = default;
			Components.Add(a_actorId, (Component)(&obj), a_replaceIfExists, a_triggerCommitEvent);
		}

		public unsafe void Commit(bool a_triggerChangeEvent = true)
		{
			//IL_0017: Expected VT, but got Ref
			object obj = default;
			Components.Commit((Component)(&obj), a_triggerChangeEvent);
		}

		public unsafe bool TryGetInChildren(int a_parentId, out IActorComponent a_component, out int a_actorId)
		{
			//IL_0051: Expected I4, but got Obj
			//IL_0028: Expected VT, but got Obj
			if (Components != null)
			{
				bool result = Components.TryGetInChildren(a_parentId, out var _, out a_actorId);
				object obj2 = default;
				object obj = (Component)obj2;
				ref IActorComponent reference = ref *(IActorComponent*)obj;
				return result;
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}

		public Dictionary<int, IActorComponent> GetComponentsCopy()
		{
			return ComponentCollection<Component>.GetComponentsCopy(Components);
		}

		public void WriteComponents(Serializer a_serializer, int a_version)
		{
			ComponentCollection<Component>.WriteComponents(Components, a_serializer, a_version);
		}

		public void SetComponents(Dictionary<int, IActorComponent> a_components)
		{
			ComponentCollection<Component>.SetComponents(Components, a_components);
		}

		public void ClearComponents()
		{
			Components.ClearComponents();
		}

		public void Dispose()
		{
			Commit();
		}

		public void Serialize(Serializer a_serializer)
		{
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v52 @ rbx_v1 (Il2CppMethodInfo)+38]");
			if ((nint)0 == 0)
			{
			}
			SerializationManager instance = Singleton<SerializationManager>.Instance;
			nint num2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v107 @ rbx_v3 (Il2CppMethodInfo)+38]");
			if ((nint)0 == 0)
			{
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 137 Invalid \"Jump target not found in method: 0x180E03B10\"");
			throw new NullReferenceException();
		}

		public unsafe void SerializeChild(Serializer a_serializer)
		{
			//IL_0010: Expected Obj, but got Ref
			object obj = (object)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref this, 4));
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18003AB10");
		}

		public void SetDefaultValues()
		{
		}

		public unsafe Vector3 ToUnitySpace(Vector3 a_position)
		{
			//IL_0076: Expected VT, but got Obj
			//IL_003b: Expected VT, but got Ref
			//IL_003b: Expected VT, but got I
			//IL_004c: Expected native int or pointer, but got VT
			//IL_005e: Expected native int or pointer, but got VT
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
			GridManager gridManager = default;
			if ((object)gridManager != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component)+20]");
				object obj = default;
				Vector3 vector = gridManager.GridToUnityWorldSpace((LevelData.Level)0, (Vector3)(&obj));
				Vector3 vector2 = default;
				((Vector3*)(nint)vector2)->x = vector.x;
				((Vector3*)(nint)vector2)->z = vector.z;
				return vector2;
			}
			NullReferenceException ex = new NullReferenceException();
			return (Vector3)ex;
		}

		public unsafe Vector3 ToGridSpace(Vector3 a_position)
		{
			//IL_0015: Expected Obj, but got I
			//IL_002a: Expected Obj, but got I
			//IL_00bd: Expected VT, but got Obj
			//IL_0073: Expected VT, but got Ref
			//IL_0073: Expected Obj, but got I
			//IL_0084: Expected native int or pointer, but got VT
			//IL_0096: Expected native int or pointer, but got VT
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ rax_v2+88]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component)+20]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rdx (Core.Actors.Modules.PositionModule+Component)+20]");
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v70 @ rdx_v3+18]");
			if (num < 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v70 @ rdx_v3+20+v93 @ rax_v7*8]");
				object obj3 = default;
				Vector3 vector = GridHelper.UnityWorldToGridSpace((GridManager.Grid)0, (Vector3)(&obj3));
				Vector3 vector2 = default;
				((Vector3*)(nint)vector2)->x = vector.x;
				((Vector3*)(nint)vector2)->z = vector.z;
				return vector2;
			}
			IndexOutOfRangeException ex = new IndexOutOfRangeException();
			return (Vector3)ex;
		}

		public Component(LevelPosition a_position)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+10]");
			_ = 0;
			_ = a_position.<RawWorldPosition>k__BackingField;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+30]");
			_ = 0;
		}

		public unsafe override string ToString()
		{
			//IL_0040: Expected VT, but got Obj
			//IL_0052: Expected VT, but got Obj
			//IL_0076: Expected VT, but got Ref
			object obj = default;
			object arg = (LevelData.Level)obj;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component)+1C]");
			if ((nint)0 == 0)
			{
			}
			object obj2 = default;
			object arg2 = (Vector3)obj2;
			System.ParamsArray paramsArray = new System.ParamsArray(arg, arg2);
			object obj3 = default;
			return string.FormatHelper((IFormatProvider)null, "PositionComponent [Level: {0}, World:{1}]", (System.ParamsArray)(&obj3));
		}

		public unsafe static bool TryGetGridPosition(int a_actorId, out Vector2Int a_gridPosition, out LevelData.Level a_level)
		{
			//IL_0074: Expected I4, but got Obj
			//IL_0016: Expected Obj, but got I4
			//IL_0082: Expected Ref, but got VT
			//IL_00a3: Expected VT, but got I4
			//IL_00a3: Expected VT, but got Ref
			if (Components != null)
			{
				int num = default;
				ref LevelData.Level reference;
				if (((ComponentCollection<Component>)num).TryGet(num, out var _))
				{
					reference = ref *(LevelData.Level*)null;
					object obj = default;
					if (obj == null)
					{
					}
					object obj2 = default;
					return TryGetGridPosition((Vector3)(&obj2), (LevelData.Level)0, out a_gridPosition);
				}
				ref Vector2Int reference2 = ref *(Vector2Int*)Vector2Int.s_Zero;
				reference = ref *(LevelData.Level*)null;
				return false;
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}

		public unsafe static bool TryGetGridPosition(Vector3 a_worldPosition, LevelData.Level a_level, out Vector2Int a_gridPosition)
		{
			//IL_0015: Expected Obj, but got I
			//IL_002a: Invalid comparison between VT and I
			//IL_0127: Expected I4, but got Obj
			//IL_0051: Expected Obj, but got I
			//IL_00cb: Expected Obj, but got I4
			//IL_008e: Expected Obj, but got I
			//IL_00e6: Expected Obj, but got I
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ rax_v2+88]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v52 @ rcx_v4+18]");
			if (a_level < (object)0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v52 @ rcx_v4+20+a_level @ rdx (Core.Level.LevelData+Level)*8]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805A68A0");
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805A68A0");
				object obj3 = default;
				object obj5;
				if ((nint)obj3 >= 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ rdi_v3+14]");
					object obj4 = -1;
					bool flag = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj3) <= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj4);
					obj5 = obj3;
					if (!flag)
					{
						obj5 = obj4;
					}
				}
				else
				{
					obj5 = 0;
				}
				object obj6 = default;
				if ((nint)obj6 >= 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ rdi_v3+18]");
					object obj7 = -1;
					if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj6) <= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj7))
					{
					}
				}
				ref Vector2Int reference = ref *(Vector2Int*)obj5;
				return true;
			}
			IndexOutOfRangeException ex = new IndexOutOfRangeException();
			return (byte)(int)ex != 0;
		}

		public unsafe static void SetLocalPosition(int a_actorId, Vector3 a_localPosition, bool a_updateGrid = false)
		{
			//IL_00df: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e4: Expected Obj, but got Unknown
			//IL_016d: Expected VT, but got Ref
			//IL_01a3: Expected VT, but got Ref
			//IL_03a1: Expected Obj, but got I
			//IL_02a3: Expected Obj, but got I
			//IL_023b: Expected I4, but got Obj
			//IL_023b: Expected VT, but got I4
			//IL_023b: Expected VT, but got I4
			//IL_023b: Expected Obj, but got I4
			//IL_02b1: Unknown result type (might be due to invalid IL or missing references)
			//IL_02b6: Expected Obj, but got Unknown
			//IL_02de: Expected I4, but got Obj
			//IL_02de: Expected VT, but got Ref
			ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
			if (!s_instance.m_actors.TryGetValue(a_actorId, out var value))
			{
				return;
			}
			if (Components != null)
			{
				if (!((ComponentCollection<Component>)(object)s_instance.m_actors).TryGet(a_actorId, out Component _))
				{
					return;
				}
				float num = 0f - a_localPosition.x;
				object obj2 = default;
				object obj3 = default;
				object obj = obj2 - obj3;
				object obj5 = default;
				object obj4 = obj5 - a_localPosition.z;
				object obj6 = obj4 * obj4;
				object obj7 = obj * obj;
				float num2 = num * num;
				float num3 = num2 + (float)obj7;
				float num4 = (float)obj6 + num3;
				if (9.9999994E-11f > num4)
				{
					return;
				}
				LevelPosition levelPosition = default;
				Vector3 rotatedWorldPosition = levelPosition.GetRotatedWorldPosition();
				Component component = default;
				Components.Commit((Component)(&component));
				object obj8 = default;
				GridManager typeFromHandle;
				if (a_updateGrid)
				{
					((ComponentCollection<Component>)(object)typeof(FootprintModule)).Commit((Component)(&component), true);
					bool flag = ((ComponentCollection<FootprintModule.Component>)(object)typeof(FootprintModule)).TryGet(a_actorId, out FootprintModule.Component a_outComponent2);
					bool flag2 = !flag;
					typeFromHandle = (GridManager)(object)typeof(FootprintModule);
					if (!flag2)
					{
						bool flag3 = ((ComponentCollection<FootprintModule.Component>)(object)typeof(FootprintModule)).TryGet(a_actorId, out a_outComponent2);
						ref Component a_posC = default;
						ref FootprintModule.Component a_footprintC = default;
						bool a_force = default;
						((GridManager)flag3).MoveActor(value.m_actorType, (LevelData.Level)0, (LevelData.Level)0, (int)obj8, ref a_posC, ref a_footprintC, a_force);
					}
				}
				object obj9 = default;
				object obj10 = default;
				object obj12 = default;
				LevelPosition levelPosition2 = default;
				while (true)
				{
					if (obj9 != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v135 @ stack_-110_v4+1C]");
						if (obj10 == null)
						{
							object obj11 = obj12;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v135 @ stack_-110_v4+18]");
							if ((nint)obj11 < 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v135 @ stack_-110_v4+10]");
								object obj13 = 0;
								obj12++;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v936 @ rdx_v16+20+v1007 @ rcx_v22*4]");
								SetPosition(0, (LevelPosition)(&levelPosition2), a_updateGrid: true, a_sampleY: false, (byte)(int)obj8 != 0);
								continue;
							}
							break;
						}
						break;
					}
					throw new NullReferenceException();
				}
				bool flag4 = obj9 == null;
				typeFromHandle = (GridManager)0;
				if (!flag4)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v135 @ stack_-110_v4+1C]");
					if (obj10 == null)
					{
						return;
					}
					System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
					typeFromHandle = null;
				}
			}
			throw new NullReferenceException();
		}

		public unsafe static void ShufflePosition(int a_actorId, float a_minSize, float a_maxSize, bool a_ensureSafePosition = true)
		{
			//IL_0045: Expected VT, but got Ref
			//IL_0064: Expected VT, but got Ref
			Component component = Components.Get(a_actorId);
			object obj = default;
			bool flag = default;
			LevelPosition levelPosition = ShufflePosition((LevelPosition)(&obj), a_minSize, a_maxSize, flag);
			SetPosition(a_actorId, (LevelPosition)(&obj), a_updateGrid: true, a_sampleY: false, flag);
		}

		public unsafe static void ShufflePosition(int a_actorId, LevelPosition a_position, float a_minSize, float a_maxSize, bool a_ensureSafePosition = true)
		{
			//IL_002a: Expected VT, but got Ref
			//IL_0049: Expected VT, but got Ref
			Vector3 vector = default;
			bool flag = default;
			LevelPosition levelPosition = ShufflePosition((LevelPosition)(&vector), a_minSize, a_maxSize, flag);
			SetPosition(a_actorId, (LevelPosition)(&vector), a_updateGrid: true, a_sampleY: false, flag);
		}

		public unsafe static LevelPosition ShufflePosition(LevelPosition a_position, float a_minSize, float a_maxSize, bool a_ensureSafePosition = true)
		{
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_0018: Expected Obj, but got Unknown
			//IL_018f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0194: Expected Obj, but got Unknown
			//IL_0053: Expected Obj, but got I
			//IL_0288: Expected I4, but got I8
			//IL_006d: Invalid comparison between VT and I
			//IL_037f: Expected VT, but got Obj
			//IL_008d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0092: Expected VT, but got Unknown
			//IL_00e1: Expected Obj, but got I
			//IL_0335: Expected Obj, but got I
			//IL_0141: Expected native int or pointer, but got VT
			//IL_0163: Expected Obj, but got I
			//IL_0178: Expected VT, but got I
			//IL_0173: Expected native int or pointer, but got VT
			//IL_0320: Expected Obj, but got I
			//IL_0100: Expected native int or pointer, but got VT
			//IL_0122: Expected Obj, but got I
			//IL_012f: Expected native int or pointer, but got VT
			//IL_03fc: Expected I, but got Obj
			//IL_0458: Expected native int or pointer, but got VT
			//IL_0477: Expected native int or pointer, but got VT
			object obj2 = default;
			object obj = obj2 - 79;
			_ = 0;
			_ = 0;
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1+77]");
			LevelPosition levelPosition = default;
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
				LevelData.Level level = a_position.m_level;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v55 @ rax_v33+88]");
				object obj3 = 0;
				LevelData.Level level2 = a_position.m_level;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v71 @ rdx_v5+18]");
				if (level2 < (object)0)
				{
					LevelPosition a_pos = (LevelPosition)(obj - 41);
					_ = a_position.m_position;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+10]");
					_ = 0;
					_ = a_position.<RawWorldPosition>k__BackingField;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+30]");
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v71 @ rdx_v5+20+v58 @ rcx_v15 (Core.Level.LevelData+Level)*8]");
					ref LevelPosition a_posOut = default;
					if (!((GridManager.Grid)0).GetRandomPosWithSamePathingIslandInRadius(a_pos, a_minSize, a_maxSize, out a_posOut))
					{
						((LevelPosition*)(nint)levelPosition)->m_position = a_position.m_position;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+10]");
						_ = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+30]");
						object obj4 = 0;
						((LevelPosition*)(nint)levelPosition)-><RawWorldPosition>k__BackingField = a_position.<RawWorldPosition>k__BackingField;
					}
					else
					{
						Vector3 position = default;
						((LevelPosition*)(nint)levelPosition)->m_position = position;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-79]");
						_ = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-59]");
						object obj4 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-69]");
						((LevelPosition*)(nint)levelPosition)-><RawWorldPosition>k__BackingField = (Vector3)0;
					}
					return levelPosition;
				}
				IndexOutOfRangeException ex = new IndexOutOfRangeException();
				return (LevelPosition)ex;
			}
			Vector2 insideUnitCircle = UnityEngine.Random.insideUnitCircle;
			object obj5 = obj + 87;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1808558D0");
			Rando global = Rando.global;
			float num = a_maxSize - a_minSize;
			int num2 = (int)(global._x << 11);
			int num3 = num2 ^ (int)global._x;
			global._x = global._y;
			global._y = global._z;
			global._z = global._w;
			int num4 = (int)global._w >> 11;
			int num5 = num4 ^ num3;
			int num6 = num5 >> 8;
			int num7 = num6 ^ (int)global._w;
			int num8 = (int)((int)(global._w = (uint)(num7 ^ num3)) & -2147483649L);
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"mulsd xmm0,qword ptr [184807E40h]\"");
			float num9 = (float)num8 * num;
			float num10 = num9 + a_minSize;
			float num11 = num10;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1+5B]");
			float num12 = num11 * 0f;
			if (a_position.m_localOffsetRotation == 0)
			{
				Vector3 vector = a_position.<RawWorldPosition>k__BackingField;
			}
			else
			{
				Vector3 vector = a_position.<RotatedWorldPosition>k__BackingField;
			}
			object obj6;
			if (a_position.m_localOffsetRotation == 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
				obj6 = 0;
			}
			else
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
				obj6 = 0;
			}
			float num13 = (float)obj6 + num12;
			_ = 0;
			_ = 0;
			nint num14 = (nint)typeof(Vector3);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v373 @ rax_v25 (Il2CppClass<UnityEngine.Vector3>)+B8]");
			nint num15 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v363 @ rcx_v12 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
			float num16 = 0f + num13;
			_ = Vector3.zeroVector;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v363 @ rcx_v12 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
			_ = 0;
			_ = a_position.m_level;
			_ = 0;
			Vector3 vector2 = default;
			((LevelPosition*)(nint)levelPosition)->m_position = vector2;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-79]");
			_ = 0;
			((LevelPosition*)(nint)levelPosition)-><RawWorldPosition>k__BackingField = vector2;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-59]");
			_ = 0;
			return levelPosition;
		}

		public unsafe static LevelPosition ShufflePositionInArc(LevelPosition a_position, float a_minSize, float a_maxSize, Vector3 a_heading, float a_startAngle, float a_minAngle, float a_maxAngle, bool a_ensureSafePosition = true)
		{
			//IL_027f: Expected VT, but got Obj
			//IL_01b2: Expected I4, but got I8
			//IL_01de: Unknown result type (might be due to invalid IL or missing references)
			//IL_01e3: Expected Obj, but got Unknown
			//IL_0292: Expected VT, but got I4
			//IL_028d: Expected native int or pointer, but got VT
			//IL_02a6: Expected VT, but got I4
			//IL_02a1: Expected native int or pointer, but got VT
			//IL_02c2: Expected VT, but got Ref
			//IL_02bd: Expected native int or pointer, but got VT
			Rando global = Rando.global;
			if (Rando.global != null)
			{
				int num = (int)(global._x << 11);
				int num2 = num ^ (int)global._x;
				global._x = global._y;
				global._y = global._z;
				global._z = global._w;
				int num3 = (int)global._w >> 11;
				int num4 = num3 ^ num2;
				int num5 = num4 >> 8;
				int num6 = num5 ^ (int)global._w;
				int w = num6 ^ num2;
				global._w = (uint)w;
				Rando global2 = Rando.global;
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"mulsd xmm0,xmm1\"");
				if (Rando.global != null)
				{
					int num7 = (int)(global2._x << 11);
					int num8 = num7 ^ (int)global2._x;
					global2._x = global2._y;
					global2._y = global2._z;
					global2._z = global2._w;
					int num9 = (int)global2._w >> 11;
					int num10 = num9 ^ num8;
					int num11 = num10 >> 8;
					int num12 = num11 ^ (int)global2._w;
					int num13 = (int)((int)(global2._w = (uint)(num12 ^ num8)) & -2147483649L);
					Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"mulsd xmm0,xmm1\"");
					object obj2 = default;
					object obj3 = default;
					object obj = obj2 - obj3;
					object obj4 = obj2 - obj3;
					object obj5 = num13 * obj;
					float num14 = (float)obj4 * 0.5f;
					object obj6 = obj5 + obj3;
					object obj7 = default;
					float num15 = (float)obj7 - num14;
					float num16 = (float)obj6 + num15;
					float num17 = num16 * ((float)Math.PI / 180f);
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805749A0");
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180570EA0");
					if (a_position.m_localOffsetRotation == 0)
					{
					}
					LevelPosition levelPosition = default;
					((LevelPosition*)(nint)levelPosition)->m_position = (Vector3)0;
					_ = 0;
					((LevelPosition*)(nint)levelPosition)-><RawWorldPosition>k__BackingField = (Vector3)0;
					_ = 0;
					object obj8 = default;
					*(LevelPosition*)(nint)levelPosition = new LevelPosition((Vector3)(&obj8), a_position.m_level);
					return levelPosition;
				}
			}
			NullReferenceException ex = new NullReferenceException();
			return (LevelPosition)ex;
		}

		private unsafe void SetY(float a_y)
		{
			//IL_003c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0041: Expected VT, but got Unknown
			//IL_005e: Expected Obj, but got I
			//IL_008a: Unknown result type (might be due to invalid IL or missing references)
			//IL_008f: Expected Obj, but got Unknown
			//IL_00a2: Expected Ref, but got VT
			_ = m_levelPosition;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component)+24]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component)+14]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component)+34]");
			_ = 0;
			object obj = default;
			LevelPosition levelPosition = (LevelPosition)(obj - 72);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1 @ rsp-48]");
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1 @ rsp-3C]");
			object obj2 = num + 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component)+14]");
			float num2 = 0f + a_y;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1 @ rsp-40]");
			object obj4 = default;
			object obj3 = 0 + obj4;
			Vector3 rotatedWorldPosition = ((LevelPosition*)levelPosition)->GetRotatedWorldPosition();
			LevelPosition levelPosition2 = default;
			m_levelPosition = levelPosition2;
		}

		public unsafe void ResampleY(bool a_force = false)
		{
			//IL_0132: Expected VT, but got I
			//IL_0188: Expected I, but got Obj
			//IL_033c: Expected F4, but got I4
			//IL_04da: Expected Obj, but got Ref
			//IL_01dd: Expected I, but got Obj
			//IL_02e5: Expected I, but got Obj
			//IL_02f5: Expected VT, but got I
			//IL_04bc: Expected I4, but got VT
			//IL_04c0: Expected Obj, but got I4
			//IL_0534: Expected VT, but got I
			//IL_0321: Expected VT, but got Ref
			//IL_032d: Expected I4, but got VT
			//IL_0298: Expected VT, but got Ref
			//IL_02a6: Expected Obj, but got Ref
			//IL_03a4: Expected Obj, but got I
			//IL_0434: Expected VT, but got I4
			//IL_03b2: Unknown result type (might be due to invalid IL or missing references)
			//IL_03b7: Expected Obj, but got Unknown
			ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
			if (!s_instance.m_actors.TryGetValue(<ActorId>k__BackingField, out var value))
			{
				return;
			}
			bool flag = value.m_parentId > 0;
			nint num = (nint)(&value);
			Actor actor = value;
			ref Actor value2;
			bool flag3;
			if (!flag)
			{
				bool flag2 = s_instance.m_actors.TryGetValue(<ActorId>k__BackingField, out value);
				if (!((Dictionary<int, Actor>)(object)typeof(Component)).TryGetValue(<ActorId>k__BackingField, out *(Actor*)null))
				{
					bool sampleY = value.m_actorType.SampleY;
					value2 = ref *(Actor*)null;
					actor = value;
					flag3 = sampleY;
					goto IL_0479;
				}
				num = 0;
				actor = value;
			}
			value2 = ref *(Actor*)num;
			flag3 = false;
			goto IL_0479;
			IL_0333:
			float y = 0f;
			goto IL_04c5;
			IL_0479:
			bool flag4 = !flag3;
			bool flag5 = a_force;
			if (!flag4)
			{
				flag5 = true;
			}
			if (!flag5)
			{
				return;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v741 @ rcx_v29 (Core.Actors.Modules.PositionModule+Component)+1C]");
			LevelData.Level level = (LevelData.Level)((nint)0 >> 32);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v741 @ rcx_v29 (Core.Actors.Modules.PositionModule+Component)+1C]");
			if ((nint)0 == 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm3,8\"");
			}
			ActorType actorType = actor.m_actorType;
			nint num2 = (nint)actorType;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v803 @ rdx_v7 (Il2CppClass<Core.Actors.ActorType>)+330]");
			int key = 0;
			ActorType.SampleYPositionType sampleYPosition = actorType.SampleYPosition;
			if (sampleYPosition == ActorType.SampleYPositionType.NONE)
			{
				goto IL_0333;
			}
			ActorType actorType2 = actor.m_actorType;
			nint num3 = (nint)actorType2;
			ActorType.SampleYPositionType sampleYPosition2 = actorType2.SampleYPosition;
			FootprintModule.Component component;
			Dictionary<int, Actor> dictionary;
			if (sampleYPosition2 == ActorType.SampleYPositionType.FOOTPRINT_CENTER)
			{
				Type typeFromHandle = typeof(FootprintModule);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v847 @ rdx_v24 (Il2CppClass<Core.Actors.ActorType>)+330]");
				bool flag6 = ((Dictionary<int, Actor>)(object)typeFromHandle).TryGetValue(0, out value2);
				key = actor.m_id;
				if (!((ComponentCollection<FootprintModule.Component>)(object)typeof(FootprintModule)).TryGet(actor.m_id, out FootprintModule.Component a_outComponent))
				{
					goto IL_0333;
				}
				Vector3 footprintCenter = a_outComponent.GetFootprintCenter();
				component = (FootprintModule.Component)(&a_outComponent);
				value2 = ref *(Actor*)null;
				object obj = default;
				dictionary = (Dictionary<int, Actor>)(&obj);
			}
			else
			{
				if (sampleYPosition2 != ActorType.SampleYPositionType.PIVOT)
				{
					ArgumentOutOfRangeException ex = new ArgumentOutOfRangeException();
					throw ex;
				}
				ActorType actorType3 = actor.m_actorType;
				nint num4 = (nint)actorType3;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v921 @ rdx_v30 (Il2CppClass<Core.Actors.ActorType>)+380]");
				component = (FootprintModule.Component)0;
				Vector2 pivot = actorType3.Pivot;
				dictionary = (Dictionary<int, Actor>)(object)actorType3;
			}
			GridManager gridManager = (GridManager)dictionary.TryGetValue((int)component, out value2);
			float num5 = default;
			y = gridManager.SampleFloorHeight(level, (Vector3)(&num5));
			key = (int)level;
			goto IL_04c5;
			IL_04c5:
			SetY(y);
			if (((Dictionary<int, Actor>)System.Runtime.CompilerServices.Unsafe.AsPointer(ref this)).TryGetValue(key, out *(Actor*)null))
			{
				return;
			}
			object obj2 = default;
			object obj3 = default;
			object obj5 = default;
			float a_y = default;
			while (true)
			{
				if (obj2 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v472 @ stack_-D0_v7+1C]");
					if (obj3 == null)
					{
						object obj4 = obj5;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v472 @ stack_-D0_v7+18]");
						if ((nint)obj4 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v472 @ stack_-D0_v7+10]");
							object obj6 = 0;
							obj5++;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1069 @ rdx_v17+20+v1349 @ rcx_v23*4]");
							SetChildYFromResample(0, a_y);
							continue;
						}
						break;
					}
					break;
				}
				throw new NullReferenceException();
			}
			bool flag7 = obj2 == null;
			Component component2 = (Component)0;
			if (!flag7)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v472 @ stack_-D0_v7+1C]");
				if (obj3 == null)
				{
					return;
				}
				System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
				component2 = (Component)0;
			}
			throw new NullReferenceException();
		}

		private unsafe static void SetChildYFromResample(int a_actorId, float a_y)
		{
			//IL_005d: Expected I, but got Obj
			//IL_0087: Expected Obj, but got I
			//IL_0095: Expected I, but got Obj
			//IL_00a5: Expected Obj, but got I
			//IL_00d1: Expected I, but got Obj
			//IL_0209: Expected I, but got Obj
			//IL_0219: Expected Obj, but got I
			//IL_00ef: Expected Obj, but got I
			//IL_011c: Expected I, but got Obj
			//IL_0255: Expected Obj, but got I
			//IL_0282: Expected I, but got Obj
			//IL_029a: Expected Obj, but got I
			//IL_0138: Expected I, but got Obj
			//IL_0148: Expected Obj, but got I
			//IL_0174: Expected I, but got Obj
			//IL_0184: Expected Obj, but got I
			//IL_01a2: Expected Obj, but got I
			//IL_01cf: Expected I, but got Obj
			//IL_01dd: Expected I, but got Obj
			//IL_01ed: Expected Obj, but got I
			//IL_0358: Expected VT, but got Ref
			//IL_0491: Expected VT, but got I
			//IL_03bb: Expected Obj, but got I
			//IL_042d: Expected VT, but got I4
			//IL_03c9: Unknown result type (might be due to invalid IL or missing references)
			//IL_03ce: Expected Obj, but got Unknown
			ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
			if (!s_instance.m_actors.TryGetValue(a_actorId, out var value))
			{
				return;
			}
			nint num = (nint)value.m_actorType;
			if ((object)value.m_actorType == null)
			{
				return;
			}
			object obj = num;
			nint num2 = (nint)typeof(PropActorType);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v434 @ r8_v4 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
			ComponentCollection<MoveableModule.Component> componentCollection = (ComponentCollection<MoveableModule.Component>)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v153 @ r9_v4+130]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v434 @ r8_v4 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
			bool flag = num3 < 0;
			nint num4 = (nint)typeof(PropActorType);
			ComponentCollection<MoveableModule.Component> componentCollection3;
			if (!flag)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v153 @ r9_v4+C8]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v452 @ rax_v59+FFFFFFF8+v435 @ rax_v15 (Core.Actors.ComponentCollection`1<Core.Actors.Modules.MoveableModule+Component>)*8]");
				bool flag2 = 0 != (nint)typeof(PropActorType);
				num4 = (nint)typeof(PropActorType);
				if (!flag2)
				{
					nint num5 = (nint)typeof(ZonedPropActorType);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v464 @ r8_v19 (Il2CppClass<Core.Actors.Types.ZonedPropActorType>)+130]");
					ComponentCollection<MoveableModule.Component> componentCollection2 = (ComponentCollection<MoveableModule.Component>)0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v153 @ r9_v4+130]");
					nint num6 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v464 @ r8_v19 (Il2CppClass<Core.Actors.Types.ZonedPropActorType>)+130]");
					bool flag3 = num6 < 0;
					nint num7 = (nint)typeof(ZonedPropActorType);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v434 @ r8_v4 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
					componentCollection3 = (ComponentCollection<MoveableModule.Component>)0;
					if (!flag3)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v153 @ r9_v4+C8]");
						object obj3 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v466 @ rax_v61+FFFFFFF8+v492 @ rax_v60 (Core.Actors.ComponentCollection`1<Core.Actors.Modules.MoveableModule+Component>)*8]");
						bool flag4 = 0 != (nint)typeof(ZonedPropActorType);
						num4 = (nint)typeof(ZonedPropActorType);
						num7 = (nint)typeof(ZonedPropActorType);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v464 @ r8_v19 (Il2CppClass<Core.Actors.Types.ZonedPropActorType>)+130]");
						componentCollection3 = (ComponentCollection<MoveableModule.Component>)0;
						if (!flag4)
						{
							goto IL_01fb;
						}
					}
					goto IL_02a8;
				}
			}
			goto IL_01fb;
			IL_02a8:
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1806980B0");
			if (componentCollection3.Has(a_actorId))
			{
				return;
			}
			bool flag5 = ((ComponentCollection<MoveableModule.Component>)(object)typeof(PositionModule)).Has(a_actorId);
			if (!((ComponentCollection<Component>)(object)typeof(PositionModule)).TryGet(a_actorId, out Component a_outComponent))
			{
				return;
			}
			a_outComponent.SetY(a_y);
			a_outComponent.Commit();
			Component component = (Component)(&a_outComponent);
			object obj4 = default;
			object obj5 = default;
			object obj7 = default;
			while (true)
			{
				if (obj4 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v114 @ stack_-80_v4+1C]");
					if (obj5 == null)
					{
						object obj6 = obj7;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v114 @ stack_-80_v4+18]");
						if ((nint)obj6 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v114 @ stack_-80_v4+10]");
							object obj8 = 0;
							obj7++;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v623 @ rdx_v18+20+v791 @ rcx_v22*4]");
							SetChildYFromResample(0, a_y);
							continue;
						}
						break;
					}
					break;
				}
				throw new NullReferenceException();
			}
			bool flag6 = obj4 == null;
			component = (Component)0;
			if (!flag6)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v114 @ stack_-80_v4+1C]");
				if (obj5 == null)
				{
					return;
				}
				System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
				component = (Component)0;
			}
			throw new NullReferenceException();
			IL_01fb:
			nint num8 = (nint)typeof(ModuleActorType);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v349 @ rdx_v21 (Il2CppClass<Core.Actors.Types.ModuleActorType>)+130]");
			ComponentCollection<MoveableModule.Component> componentCollection4 = (ComponentCollection<MoveableModule.Component>)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v153 @ r9_v4+130]");
			nint num9 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v349 @ rdx_v21 (Il2CppClass<Core.Actors.Types.ModuleActorType>)+130]");
			if (num9 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v153 @ r9_v4+C8]");
				object obj9 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v357 @ rax_v58+FFFFFFF8+v356 @ rax_v57 (Core.Actors.ComponentCollection`1<Core.Actors.Modules.MoveableModule+Component>)*8]");
				bool flag7 = 0 != (nint)typeof(ModuleActorType);
				num = (nint)typeof(ModuleActorType);
				nint num7 = num4;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v349 @ rdx_v21 (Il2CppClass<Core.Actors.Types.ModuleActorType>)+130]");
				componentCollection3 = (ComponentCollection<MoveableModule.Component>)0;
				if (!flag7)
				{
					goto IL_02a8;
				}
			}
		}

		public unsafe void DetachChild()
		{
			//IL_0062: Expected VT, but got I
			//IL_0072: Expected Obj, but got I
			//IL_003d: Expected VT, but got I
			//IL_004d: Expected Obj, but got I
			//IL_008f: Expected I, but got Obj
			//IL_00d1: Expected Obj, but got I
			//IL_00e9: Expected VT, but got Ref
			//IL_00fc: Expected Ref, but got VT
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component)+1C]");
			LevelPosition levelPosition;
			if ((nint)0 == 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component)+24]");
				levelPosition = (LevelPosition)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component)+2C]");
				object obj = 0;
			}
			else
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component)+30]");
				levelPosition = (LevelPosition)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component)+38]");
				object obj = 0;
			}
			nint num = (nint)typeof(Vector3);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v84 @ rax_v4 (Il2CppClass<UnityEngine.Vector3>)+B8]");
			nint num2 = 0;
			m_levelPosition = levelPosition;
			_ = Vector3.zeroVector;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v85 @ rcx_v4 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component)+C]");
			object obj2 = num3 + 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v85 @ rcx_v4 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
			_ = 0;
			LevelPosition levelPosition2 = (LevelPosition)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref this, 4));
			Vector3 rotatedWorldPosition = ((LevelPosition*)levelPosition2)->GetRotatedWorldPosition();
			_ = rotatedWorldPosition.x;
			_ = rotatedWorldPosition.z;
		}

		public unsafe void SetWorldPosition(Vector3 a_worldPosition)
		{
			//IL_0013: Expected I, but got Obj
			//IL_0032: Expected VT, but got F4
			//IL_005f: Expected Obj, but got I
			//IL_0077: Expected VT, but got Ref
			//IL_008a: Expected Ref, but got VT
			nint num = (nint)typeof(Vector3);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rax_v2 (Il2CppClass<UnityEngine.Vector3>)+B8]");
			nint num2 = 0;
			m_levelPosition = (LevelPosition)a_worldPosition.x;
			_ = a_worldPosition.z;
			_ = Vector3.zeroVector;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v37 @ rcx_v2 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.PositionModule+Component)+C]");
			object obj = num3 + 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v37 @ rcx_v2 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
			_ = 0;
			LevelPosition levelPosition = (LevelPosition)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref this, 4));
			Vector3 rotatedWorldPosition = ((LevelPosition*)levelPosition)->GetRotatedWorldPosition();
			_ = rotatedWorldPosition.x;
			_ = rotatedWorldPosition.z;
		}

		public static void ForceResampleY(int a_actorId)
		{
			if (((ComponentCollection<Component>)(object)typeof(PositionModule)).TryGet(a_actorId, out Component a_outComponent))
			{
				a_outComponent.ResampleY(a_force: true);
				a_outComponent.Commit();
			}
		}

		private unsafe static float SampleY(int a_actorId, LevelData.Level a_level, Vector3 a_worldPosition)
		{
			//IL_029c: Expected F4, but got I4
			//IL_02d6: Expected F4, but got I4
			//IL_0077: Expected F4, but got I4
			//IL_00de: Expected F4, but got I4
			//IL_00f4: Expected I, but got Obj
			//IL_0221: Expected F4, but got I4
			//IL_0162: Expected F4, but got I4
			//IL_0237: Expected I, but got Obj
			//IL_0247: Expected VT, but got I
			//IL_0300: Expected I4, but got VT
			//IL_0304: Expected Obj, but got I4
			//IL_0285: Expected VT, but got Ref
			//IL_01c4: Expected VT, but got Ref
			//IL_01d2: Expected Obj, but got Ref
			ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
			if (!s_instance.m_actors.TryGetValue(a_actorId, out var value))
			{
				goto IL_0293;
			}
			bool flag = value == null;
			float num = 0f;
			if (!flag)
			{
				bool flag2 = (object)value.m_actorType == null;
				num = 0f;
				if (!flag2)
				{
					ActorType.SampleYPositionType sampleYPosition = value.m_actorType.SampleYPosition;
					if (sampleYPosition == ActorType.SampleYPositionType.NONE)
					{
						goto IL_0293;
					}
					ActorType actorType = value.m_actorType;
					bool flag3 = (object)value.m_actorType == null;
					num = 0f;
					if (!flag3)
					{
						nint num2 = (nint)actorType;
						ActorType.SampleYPositionType sampleYPosition2 = value.m_actorType.SampleYPosition;
						FootprintModule.Component component;
						ref Actor value2;
						Dictionary<int, Actor> dictionary;
						if (sampleYPosition2 == ActorType.SampleYPositionType.FOOTPRINT_CENTER)
						{
							Type typeFromHandle = typeof(FootprintModule);
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v520 @ rdx_v10 (Il2CppClass<Core.Actors.ActorType>)+330]");
							bool flag4 = ((Dictionary<int, Actor>)(object)typeFromHandle).TryGetValue(0, out value);
							bool flag5 = !flag4;
							num = 0f;
							if (flag5)
							{
								goto IL_02e4;
							}
							if (!((ComponentCollection<FootprintModule.Component>)(object)typeof(FootprintModule)).TryGet(value.m_id, out FootprintModule.Component a_outComponent))
							{
								goto IL_0293;
							}
							Vector3 footprintCenter = a_outComponent.GetFootprintCenter();
							component = (FootprintModule.Component)(&a_outComponent);
							value2 = ref *(Actor*)null;
							object obj = default;
							dictionary = (Dictionary<int, Actor>)(&obj);
						}
						else
						{
							if (sampleYPosition2 != ActorType.SampleYPositionType.PIVOT)
							{
								ArgumentOutOfRangeException ex = new ArgumentOutOfRangeException();
								throw ex;
							}
							ActorType actorType2 = value.m_actorType;
							bool flag6 = (object)value.m_actorType == null;
							num = 0f;
							if (flag6)
							{
								goto IL_02e4;
							}
							nint num3 = (nint)actorType2;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v545 @ rdx_v14 (Il2CppClass<Core.Actors.ActorType>)+380]");
							component = (FootprintModule.Component)0;
							Vector2 pivot = value.m_actorType.Pivot;
							value2 = ref value;
							dictionary = (Dictionary<int, Actor>)(object)value.m_actorType;
						}
						GridManager gridManager = (GridManager)dictionary.TryGetValue((int)component, out value2);
						bool flag7 = (object)gridManager == null;
						float num4 = default;
						num = num4;
						float num5 = default;
						if (!flag7)
						{
							return gridManager.SampleFloorHeight(a_level, (Vector3)(&num5));
						}
					}
				}
			}
			goto IL_02e4;
			IL_0293:
			return 0f;
			IL_02e4:
			throw new NullReferenceException();
		}

		private unsafe static float SampleY(Actor a_actor, LevelData.Level a_level, Vector3 a_worldPosition)
		{
			//IL_0273: Expected VT, but got I4
			//IL_0022: Expected VT, but got I4
			//IL_0233: Expected F4, but got I4
			//IL_0089: Expected VT, but got I4
			//IL_009f: Expected I, but got Obj
			//IL_018e: Expected F4, but got I4
			//IL_01c6: Expected VT, but got I4
			//IL_00f8: Expected VT, but got I4
			//IL_01dc: Expected I, but got Obj
			//IL_01ec: Expected VT, but got I
			//IL_021c: Expected VT, but got Ref
			//IL_015e: Expected VT, but got F4
			//IL_0166: Expected VT, but got Ref
			//IL_016e: Expected Obj, but got Ref
			bool flag = a_actor == null;
			FootprintModule.Component component = (FootprintModule.Component)0;
			if (!flag)
			{
				bool flag2 = (object)a_actor.m_actorType == null;
				component = (FootprintModule.Component)0;
				if (!flag2)
				{
					ActorType.SampleYPositionType sampleYPosition = a_actor.m_actorType.SampleYPosition;
					if (sampleYPosition == ActorType.SampleYPositionType.NONE)
					{
						goto IL_022a;
					}
					ActorType actorType = a_actor.m_actorType;
					bool flag3 = (object)a_actor.m_actorType == null;
					component = (FootprintModule.Component)0;
					if (!flag3)
					{
						nint num = (nint)actorType;
						ActorType.SampleYPositionType sampleYPosition2 = a_actor.m_actorType.SampleYPosition;
						FootprintModule.Component component4 = default;
						if (sampleYPosition2 == ActorType.SampleYPositionType.FOOTPRINT_CENTER)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180794F80");
							object obj = default;
							bool flag4 = obj == null;
							component = (FootprintModule.Component)0;
							if (flag4)
							{
								goto IL_0238;
							}
							if (!((ComponentCollection<FootprintModule.Component>)(object)typeof(FootprintModule)).TryGet(a_actor.m_id, out FootprintModule.Component a_outComponent))
							{
								goto IL_022a;
							}
							FootprintModule.Component component2 = (FootprintModule.Component)a_outComponent.GetFootprintCenter().x;
							FootprintModule.Component component3 = (FootprintModule.Component)(&a_outComponent);
							object obj2 = default;
							ActorType actorType2 = (ActorType)(&obj2);
						}
						else
						{
							bool flag5 = sampleYPosition2 != ActorType.SampleYPositionType.PIVOT;
							float num2 = 0f;
							if (flag5)
							{
								ArgumentOutOfRangeException ex = new ArgumentOutOfRangeException();
								throw ex;
							}
							ActorType actorType2 = a_actor.m_actorType;
							bool flag6 = (object)a_actor.m_actorType == null;
							component = (FootprintModule.Component)0;
							if (flag6)
							{
								goto IL_0238;
							}
							nint num3 = (nint)actorType2;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v371 @ rdx_v13 (Il2CppClass<Core.Actors.ActorType>)+380]");
							FootprintModule.Component component3 = (FootprintModule.Component)0;
							Vector2 pivot = a_actor.m_actorType.Pivot;
							FootprintModule.Component component2 = component4;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
						GridManager gridManager = default;
						bool flag7 = (object)gridManager == null;
						component = component4;
						FootprintModule.Component component5 = default;
						if (!flag7)
						{
							return gridManager.SampleFloorHeight(a_level, (Vector3)(&component5));
						}
					}
				}
			}
			goto IL_0238;
			IL_0238:
			throw new NullReferenceException();
			IL_022a:
			return 0f;
		}

		public unsafe static float SampleY(ActorType a_type, Vector3 a_footprintCenter, LevelData.Level a_level, Vector3 a_worldPosition)
		{
			//IL_0100: Expected F4, but got I4
			//IL_0037: Expected I, but got Obj
			//IL_0047: Expected Obj, but got I
			//IL_00ae: Expected I, but got Obj
			//IL_00be: Expected Obj, but got I
			//IL_00e9: Expected VT, but got Ref
			ActorType actorType = default;
			if ((object)actorType != null)
			{
				ActorType.SampleYPositionType sampleYPosition = actorType.SampleYPosition;
				if (sampleYPosition == ActorType.SampleYPositionType.NONE)
				{
					return 0f;
				}
				nint num = (nint)actorType;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v121 @ rdx_v8 (Il2CppClass<Core.Actors.ActorType>)+330]");
				object obj = 0;
				ActorType.SampleYPositionType sampleYPosition2 = actorType.SampleYPosition;
				if (sampleYPosition2 == ActorType.SampleYPositionType.FOOTPRINT_CENTER)
				{
					float x = a_footprintCenter.x;
				}
				else
				{
					if (sampleYPosition2 != ActorType.SampleYPositionType.PIVOT)
					{
						ArgumentOutOfRangeException ex = new ArgumentOutOfRangeException();
						throw ex;
					}
					nint num2 = (nint)actorType;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v252 @ rdx_v12 (Il2CppClass<Core.Actors.ActorType>)+380]");
					obj = 0;
					Vector2 pivot = actorType.Pivot;
					float num3 = default;
					float x = num3;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
				GridManager gridManager = default;
				float num4 = default;
				if ((object)gridManager != null)
				{
					return gridManager.SampleFloorHeight(a_level, (Vector3)(&num4));
				}
			}
			throw new NullReferenceException();
		}

		public unsafe static void SetInitialPosition(int a_actorId, LevelPosition a_position, bool a_updateGrid = true, bool a_sampleY = false, bool a_force = false)
		{
			//IL_0346: Invalid comparison between I4 and VT
			//IL_0127: Expected VT, but got Ref
			//IL_010b: Expected VT, but got Ref
			//IL_015d: Expected VT, but got Ref
			//IL_0391: Expected Obj, but got I
			//IL_01f8: Expected I4, but got Obj
			//IL_01f8: Expected Obj, but got I4
			//IL_0260: Expected Obj, but got I
			//IL_026e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0273: Expected Obj, but got Unknown
			//IL_029a: Expected I4, but got Obj
			//IL_029a: Expected VT, but got Ref
			ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
			if (!s_instance.m_actors.TryGetValue(a_actorId, out var value))
			{
				return;
			}
			if (Components != null)
			{
				if (!((ComponentCollection<Component>)(object)s_instance.m_actors).TryGet(a_actorId, out Component _))
				{
					return;
				}
				if (a_sampleY)
				{
					if (a_position.m_localOffsetRotation != 0)
					{
					}
					goto IL_00f5;
				}
				goto IL_032b;
			}
			throw new NullReferenceException();
			IL_00f5:
			Vector3 vector = default;
			float num = SampleY(a_actorId, a_position.m_level, (Vector3)(&vector));
			goto IL_032b;
			IL_032b:
			LevelPosition levelPosition = default;
			Vector3 rotatedWorldPosition = levelPosition.GetRotatedWorldPosition();
			if ((object)0 == (object)a_position.m_level)
			{
				Component component = default;
				Components.Commit((Component)(&component));
				object obj = default;
				ComponentCollection<Component> typeFromHandle;
				if (a_updateGrid)
				{
					((ComponentCollection<Component>)(object)typeof(FootprintModule)).Commit((Component)(&component), true);
					bool flag = ((ComponentCollection<FootprintModule.Component>)(object)typeof(FootprintModule)).TryGet(a_actorId, out FootprintModule.Component a_outComponent2);
					bool flag2 = !flag;
					typeFromHandle = (ComponentCollection<Component>)(object)typeof(FootprintModule);
					if (!flag2)
					{
						bool flag3 = ((ComponentCollection<FootprintModule.Component>)(object)typeof(FootprintModule)).TryGet(a_actorId, out a_outComponent2);
						ref Component a_posC = default;
						ref FootprintModule.Component a_footprintC = default;
						bool a_force2 = default;
						((GridManager)flag3).MoveActor(value.m_actorType, a_position.m_level, a_position.m_level, (int)obj, ref a_posC, ref a_footprintC, a_force2);
					}
				}
				object obj2 = default;
				object obj3 = default;
				object obj5 = default;
				LevelPosition levelPosition2 = default;
				while (true)
				{
					if (obj2 != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v156 @ stack_-170_v4+1C]");
						if (obj3 == null)
						{
							object obj4 = obj5;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v156 @ stack_-170_v4+18]");
							if ((nint)obj4 < 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v156 @ stack_-170_v4+10]");
								object obj6 = 0;
								obj5++;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1036 @ rdx_v19+20+v1101 @ rcx_v23*4]");
								SetInitialPosition(0, (LevelPosition)(&levelPosition2), a_updateGrid, a_sampleY: false, (byte)(int)obj != 0);
								continue;
							}
							break;
						}
						break;
					}
					throw new NullReferenceException();
				}
				bool flag4 = obj2 == null;
				typeFromHandle = (ComponentCollection<Component>)0;
				if (!flag4)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v156 @ stack_-170_v4+1C]");
					if (obj3 == null)
					{
						return;
					}
					System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
					typeFromHandle = null;
				}
				throw new NullReferenceException();
			}
			goto IL_00f5;
		}

		public static void RotateLocalOffset(int a_actorId, int a_rotation)
		{
			//IL_0016: Expected Obj, but got I4
			int num = default;
			if (((ComponentCollection<Component>)num).TryGet(num, out var a_outComponent))
			{
				LevelPosition levelPosition = default;
				levelPosition.Rotate(a_rotation);
				a_outComponent.Commit();
			}
		}

		public unsafe static void SetPosition(int a_actorId, LevelPosition a_position, bool a_updateGrid = true, bool a_sampleY = false, bool a_force = false)
		{
			//IL_00fc: Expected Obj, but got I
			//IL_00e6: Expected Obj, but got I
			//IL_0163: Expected Obj, but got I4
			//IL_016c: Expected Obj, but got I4
			//IL_011c: Expected VT, but got Ref
			//IL_04dd: Invalid comparison between F4 and I4
			//IL_04f0: Expected Obj, but got I4
			//IL_04fe: Invalid comparison between I4 and VT
			//IL_0578: Expected Obj, but got I4
			//IL_0581: Expected Obj, but got I4
			//IL_01e7: Expected VT, but got Ref
			//IL_021d: Expected VT, but got Ref
			//IL_055f: Expected Obj, but got I
			//IL_02b4: Expected I4, but got Obj
			//IL_02b4: Expected VT, but got I4
			//IL_02b4: Expected Obj, but got I4
			//IL_031c: Expected Obj, but got I
			//IL_032a: Unknown result type (might be due to invalid IL or missing references)
			//IL_032f: Expected Obj, but got Unknown
			//IL_0356: Expected I4, but got Obj
			//IL_0356: Expected VT, but got Ref
			ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
			if (!s_instance.m_actors.TryGetValue(a_actorId, out var value))
			{
				return;
			}
			if (Components != null)
			{
				if (!((ComponentCollection<Component>)(object)s_instance.m_actors).TryGet(a_actorId, out Component _))
				{
					return;
				}
				object obj;
				if (a_position.m_localOffsetRotation == 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
					obj = 0;
				}
				else
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
					obj = 0;
				}
				if (a_sampleY)
				{
					Vector3 vector = default;
					float num = SampleY(a_actorId, a_position.m_level, (Vector3)(&vector));
				}
				object obj2 = default;
				object obj3;
				object obj5;
				if (obj2 == null)
				{
					object obj4 = default;
					obj3 = obj4;
					object obj6 = default;
					obj5 = obj6;
				}
				else
				{
					obj3 = 0;
					obj5 = 0;
				}
				object obj7 = default;
				float num2 = (float)obj + (float)obj7;
				LevelPosition levelPosition = default;
				Vector3 rotatedWorldPosition = levelPosition.GetRotatedWorldPosition();
				float num3;
				float num5;
				if (obj2 == null)
				{
					float num4 = default;
					num3 = num4;
					num5 = num2;
				}
				else
				{
					num3 = rotatedWorldPosition.x;
					num5 = rotatedWorldPosition.z;
				}
				float num6 = (float)obj3 - num3;
				object obj9 = default;
				object obj10 = default;
				object obj8 = obj9 - obj10;
				float num7 = (float)obj5 - num5;
				float num8 = num7 * num7;
				object obj11 = obj8 * obj8;
				float num9 = num6 * num6;
				float num10 = num9 + (float)obj11;
				float num11 = num10 + num8;
				bool flag = 9.9999994E-11f < num11;
				float num12 = 9.9999994E-11f - num11;
				bool flag2 = num12 == 0f;
				object obj12 = flag | flag2;
				bool flag3 = (object)0 == (object)a_position.m_level;
				object obj14 = default;
				if (flag3)
				{
					object obj13 = !flag3;
					obj14 = 1;
					if (obj13 == null)
					{
						obj14 = obj12;
					}
				}
				object obj15 = default;
				if (obj14 == null && obj15 == null)
				{
					return;
				}
				Component component = default;
				Components.Commit((Component)(&component));
				object obj16 = default;
				GridManager typeFromHandle;
				if (a_updateGrid)
				{
					((ComponentCollection<Component>)(object)typeof(FootprintModule)).Commit((Component)(&component), true);
					bool flag4 = ((ComponentCollection<FootprintModule.Component>)(object)typeof(FootprintModule)).TryGet(a_actorId, out FootprintModule.Component a_outComponent2);
					bool flag5 = !flag4;
					typeFromHandle = (GridManager)(object)typeof(FootprintModule);
					if (!flag5)
					{
						bool flag6 = ((ComponentCollection<FootprintModule.Component>)(object)typeof(FootprintModule)).TryGet(a_actorId, out a_outComponent2);
						ref Component a_posC = default;
						ref FootprintModule.Component a_footprintC = default;
						bool a_force2 = default;
						((GridManager)flag6).MoveActor(value.m_actorType, (LevelData.Level)0, a_position.m_level, (int)obj16, ref a_posC, ref a_footprintC, a_force2);
					}
				}
				object obj17 = default;
				object obj18 = default;
				object obj20 = default;
				LevelPosition levelPosition2 = default;
				while (true)
				{
					if (obj17 != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v155 @ stack_-118_v4+1C]");
						if (obj18 == null)
						{
							object obj19 = obj20;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v155 @ stack_-118_v4+18]");
							if ((nint)obj19 < 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v155 @ stack_-118_v4+10]");
								object obj21 = 0;
								obj20++;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1129 @ rdx_v18+20+v1197 @ rcx_v26*4]");
								SetPosition(0, (LevelPosition)(&levelPosition2), a_updateGrid, a_sampleY: false, (byte)(int)obj16 != 0);
								continue;
							}
							break;
						}
						break;
					}
					throw new NullReferenceException();
				}
				bool flag7 = obj17 == null;
				typeFromHandle = (GridManager)0;
				if (!flag7)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v155 @ stack_-118_v4+1C]");
					if (obj18 == null)
					{
						return;
					}
					System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
					typeFromHandle = null;
				}
			}
			throw new NullReferenceException();
		}

		public unsafe T GetValue<T>(string a_command, T a_default)
		{
			//IL_0008: Expected Obj, but got Ref
			//IL_0018: Expected Obj, but got I
			//IL_008c: Expected Obj, but got I
			//IL_00aa: Expected Obj, but got I
			//IL_03cf: Expected Obj, but got I
			//IL_0419: Expected Obj, but got I
			//IL_04b4: Expected Obj, but got I
			//IL_045c: Expected Obj, but got I
			//IL_046a: Expected VT, but got Ref
			//IL_0356: Expected Obj, but got I
			//IL_0364: Expected VT, but got Ref
			//IL_054c: Expected Obj, but got Ref
			//IL_00f6: Expected Obj, but got I4
			//IL_03af: Expected VT, but got Obj
			//IL_0169: Expected Obj, but got I
			//IL_019e: Expected Obj, but got I
			//IL_01bc: Expected Obj, but got Ref
			//IL_0266: Expected VT, but got Obj
			//IL_027a: Expected Obj, but got I
			//IL_02b6: Expected Obj, but got I
			//IL_02e6: Expected VT, but got Obj
			//IL_02fa: Expected Obj, but got I
			//IL_0526: Expected Obj, but got I
			//IL_0341: Expected Obj, but got I
			object obj2 = default;
			object obj = (object)(&obj2);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v20 @ rbp_v1+120]");
			object obj3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v22 @ rdi_v1+38]");
			if ((nint)0 == 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v22 @ rdi_v1+38]");
				if ((nint)0 == 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B77D0");
				}
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v22 @ rdi_v1+38]");
			object obj4 = 0;
			object obj5 = obj4;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ rcx_v2+FC]");
			object obj6 = (nint)0 + (nint)15;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ rcx_v2+FC]");
			T val;
			if ((nint)obj6 > 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805465D0");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ rcx_v2+FC]");
				object obj7 = (nint)0 + (nint)15;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ rcx_v2+FC]");
				if ((nint)obj7 <= 0)
				{
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805465D0");
				_ = 0;
				_ = ref obj2;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ rcx_v2+FC]");
				object obj8 = (nint)0 + (nint)15;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ rcx_v2+FC]");
				if ((nint)obj8 <= 0)
				{
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805465D0");
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805791C0");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v22 @ rdi_v1+38]");
				object obj9 = 0;
				val = (T)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 272));
				object obj10 = obj9;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v155 @ rcx_v5+28]");
				if ((nint)0 >= (nint)0)
				{
					goto IL_049a;
				}
			}
			val = a_default;
			goto IL_049a;
			IL_03a1:
			NullReferenceException ex = new NullReferenceException();
			return (T)ex;
			IL_052b:
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180578B20");
			T result = default;
			return result;
			IL_049a:
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180578B20");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v22 @ rdi_v1+38]");
			object obj11 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
			object obj12 = default;
			object obj24;
			if (obj12 != null)
			{
				bool flag = obj12 != typeof(LevelPosition);
				object obj13 = 0;
				if (!flag)
				{
					obj13 = obj12;
				}
				if (obj13 != null)
				{
					if (GetValue_LevelPosition == null)
					{
						goto IL_03a1;
					}
					bool flag2 = GetValue_LevelPosition.TryGetValue(a_command, out System.Runtime.CompilerServices.Unsafe.As<object, IActorComponent.ComponentValueDelegate<LevelPosition, Component>>(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 288)));
					bool flag3 = !flag2;
					nint num = 0;
					if (!flag3)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v20 @ rbp_v1+120]");
						object obj14 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v20 @ rbp_v1+120]");
						if ((nint)0 == 0)
						{
							goto IL_03a1;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v20 @ rbp_v1+100]");
						object obj15 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v350 @ rdx_v13+28]");
						num = 0;
						object obj16 = (object)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 128));
						obj = obj15;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v415 @ rax_v31+10]");
						_ = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v415 @ rax_v31+38]");
						_ = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v415 @ rax_v31+20]");
						_ = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v415 @ rax_v31+30]");
						_ = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v350 @ rdx_v13+18] (should have been resolved before IL gen)");
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v424 @ rax_v34+10]");
						_ = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v424 @ rax_v34+10]");
						_ = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v424 @ rax_v34+30]");
						_ = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v424 @ rax_v34+20]");
						_ = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v424 @ rax_v34+30]");
						_ = 0;
						object obj17 = default;
						obj = obj17;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v424 @ rax_v34+20]");
						_ = 0;
						object obj18 = (LevelPosition)obj2;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v22 @ rdi_v1+38]");
						object obj19 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
						object obj20 = default;
						if (obj20 != null)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v20 @ rbp_v1+50]");
							obj = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v20 @ rbp_v1+60]");
							_ = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v20 @ rbp_v1+70]");
							_ = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v20 @ rbp_v1+40]");
							_ = 0;
							object obj21 = (LevelPosition)obj2;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v22 @ rdi_v1+38]");
							object obj22 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v22 @ rdi_v1+38]");
							object obj23 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804BA810");
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180578B20");
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180578B20");
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v20 @ rbp_v1+48]");
							obj24 = 0;
							goto IL_052b;
						}
					}
				}
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v22 @ rdi_v1+38]");
			object obj25 = 0;
			T val2 = (T)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 272));
			object obj26 = obj25;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v265 @ rcx_v12+28]");
			if ((nint)0 < (nint)0)
			{
				val2 = a_default;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180578B20");
			obj24 = (object)(&obj2);
			goto IL_052b;
		}

		public GridManager.Grid GetGridRef()
		{
			//IL_0015: Expected Obj, but got I
			//IL_002a: Expected Obj, but got I
			//IL_0066: Expected Obj, but got I
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v34 @ rax_v2+88]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v32 @ rcx_v1 (Core.Actors.Modules.PositionModule+Component)+20]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v32 @ rcx_v1 (Core.Actors.Modules.PositionModule+Component)+20]");
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rcx_v5+18]");
			if (num < 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rcx_v5+20+v84 @ rax_v7*8]");
				return (GridManager.Grid)0;
			}
			return (GridManager.Grid)(object)new IndexOutOfRangeException();
		}

		static Component()
		{
			//IL_0034: Expected Obj, but got I
			//IL_00c6: Expected Obj, but got I
			//IL_0086: Expected Obj, but got I8
			ComponentCollection<Component> components = null;
			_ = 4294967295L;
			Components = components;
			Dictionary<string, IActorComponent.ComponentValueDelegate<LevelPosition, Component>> dictionary = new Dictionary<string, IActorComponent.ComponentValueDelegate<LevelPosition, Component>>();
			IActorComponent.ComponentValueDelegate<LevelPosition, Component> value = null;
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ r10_v1 (Il2CppMethodInfo)+8]");
			_ = 0;
			_ = 0;
			_ = <>c.<>9;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ r10_v1 (Il2CppMethodInfo)+4C]");
			object obj = (nint)0 & (nint)0x10;
			object obj2;
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ r10_v1 (Il2CppMethodInfo)+52]");
				if ((nint)0 == 1)
				{
					obj2 = 6445205152L;
					goto IL_0138;
				}
			}
			else if (<>c.<>9 == null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804BA9E0");
				object obj3 = default;
				throw obj3;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v147 @ rax_v7 (Core.Actors.IActorComponent+ComponentValueDelegate`2<Core.Actors.Modules.PositionModule+Component+LevelPosition, Core.Actors.Modules.PositionModule+Component>)+20]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v147 @ rax_v7 (Core.Actors.IActorComponent+ComponentValueDelegate`2<Core.Actors.Modules.PositionModule+Component+LevelPosition, Core.Actors.Modules.PositionModule+Component>)+10]");
			obj2 = 0;
			goto IL_0138;
			IL_0138:
			_ = 6445204912L;
			bool flag = ((Dictionary<object, object>)(object)dictionary).TryInsert((object)"LevelPosition", (object)value, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
			GetValue_LevelPosition = dictionary;
		}
	}

	public string Name;

	public static ComponentCollection<Component> Components => Component.Components;

	public override string Id => Name;

	unsafe static PositionModule()
	{
		//IL_006a: Expected VT, but got Obj
		//IL_007c: Expected I, but got Obj
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Expected VT, but got Unknown
		//IL_005c: Expected VT, but got Ref
		//IL_005c: Expected Ref, but got VT
		object obj2 = default;
		object obj = (Component)obj2;
		nint num = (nint)typeof(Component);
		object obj3 = obj;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v82 @ rcx_v6+40]");
		nint num2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v68 @ rdx_v3 (Il2CppClass<Core.Actors.Modules.PositionModule+Component>)+40]");
		if (num2 == 0)
		{
			Component component = (Component)(obj + 16);
			object obj4 = default;
			Component.LevelPosition value = ((Component*)component)->GetValue("test", (Component.LevelPosition)(&obj4));
			return;
		}
		throw new InvalidCastException();
	}

	protected unsafe override void InitInternal(Actor a_actor)
	{
		//IL_002a: Expected VT, but got Ref
		object obj = default;
		bool a_triggerCommitEvent = default;
		Component.Components.Add(a_actor.m_id, (Component)(&obj), a_replaceIfExists: false, a_triggerCommitEvent);
	}

	public unsafe static Vector3 ClampInternalOffset(Vector3 a_offset)
	{
		//IL_0102: Expected native int or pointer, but got VT
		//IL_0114: Expected native int or pointer, but got VT
		//IL_0121: Expected native int or pointer, but got VT
		//IL_0093: Expected native int or pointer, but got VT
		//IL_00a5: Expected native int or pointer, but got VT
		//IL_00b3: Expected native int or pointer, but got VT
		float num = a_offset.x;
		if (!(-1f > a_offset.x))
		{
			if (num > 1f)
			{
				num = 1f;
			}
		}
		else
		{
			num = -1f;
		}
		float num2 = a_offset.z;
		Vector3 vector = default;
		if (!(-1f > a_offset.z))
		{
			if (num2 > 1f)
			{
				((Vector3*)(nint)vector)->x = num;
				((Vector3*)(nint)vector)->y = a_offset.y;
				((Vector3*)(nint)vector)->z = 1f;
				return vector;
			}
		}
		else
		{
			num2 = -1f;
		}
		((Vector3*)(nint)vector)->x = num;
		((Vector3*)(nint)vector)->y = a_offset.y;
		((Vector3*)(nint)vector)->z = num2;
		return vector;
	}

	public PositionModule()
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F2ABF6]");
		if ((nint)0 == 0)
		{
			_ = 1;
		}
		Name = "Position";
	}
}
