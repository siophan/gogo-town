using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using Core.Managers;
using Core.Serialization;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;

namespace Core.Actors.Modules;

[Serializable]
public class RotationModule : ActorModule
{
	public struct Component : IActorComponent, IChildSerializer, IDisposable
	{
		private enum RotSerializeFlags
		{
			NONE = 0,
			LOCAL_X = 1,
			LOCAL_Y = 2,
			LOCAL_Z = 4,
			LOCAL_W = 8,
			ROT_X = 0x10,
			ROT_Y = 0x20,
			ROT_Z = 0x40,
			ROT_W = 0x80
		}

		public static ComponentCollection<Component> Components;

		private int <ActorId>k__BackingField;

		public Quaternion LocalRotation;

		public Quaternion Rotation;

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

		public unsafe Quaternion WorldRotation
		{
			get
			{
				//IL_0008: Expected native int or pointer, but got VT
				Quaternion quaternion = default;
				float x = default;
				((Quaternion*)(nint)quaternion)->x = x;
				return quaternion;
			}
		}

		public unsafe Vector3 Heading
		{
			get
			{
				//IL_004f: Expected I, but got Obj
				//IL_0193: Expected native int or pointer, but got VT
				//IL_01a0: Expected native int or pointer, but got VT
				Quaternion worldRotation = WorldRotation;
				nint num = (nint)typeof(Vector3);
				float num2 = worldRotation.x + worldRotation.x;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v83 @ rax_v6 (Il2CppClass<UnityEngine.Vector3>)+B8]");
				nint num3 = 0;
				float num5 = default;
				float num4 = num5 + num5;
				float num6 = num5 + num5;
				float num7 = num2 * worldRotation.x;
				float num8 = num4 * num5;
				float num9 = num4 * worldRotation.x;
				float num10 = num6 * num5;
				float num11 = num2 * num5;
				float num12 = num10 + num7;
				float num13 = num6 * num5;
				float num14 = num9 - num13;
				float num15 = num14 * (float)Vector3.forwardVector;
				float num16 = num11 + num8;
				float num17 = 1f - num12;
				object obj = default;
				float num18 = num16 * (float)obj;
				float num19 = num15 + num18;
				float num20 = num17;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v104 @ rcx_v5 (Il2CppStaticFields<UnityEngine.Vector3>)+50]");
				float num21 = num20 * 0f;
				float z = num19 + num21;
				Vector3 vector = default;
				((Vector3*)(nint)vector)->x = num5;
				((Vector3*)(nint)vector)->z = z;
				return vector;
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
			Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 137 Invalid \"Jump target not found in method: 0x180E0B540\"");
			throw new NullReferenceException();
		}

		private bool IsNearOne(float value, float tolerance = 0.01f)
		{
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Expected Obj, but got Unknown
			//IL_002d: Invalid comparison between F4 and Obj
			//IL_004b: Invalid comparison between F4 and I4
			float num = value - 1f;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
			object obj = num & 0;
			bool flag = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)tolerance) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj);
			float num2 = tolerance - (float)obj;
			bool flag2 = num2 == 0f;
			bool flag3 = !flag;
			bool flag4 = !flag2;
			return flag4 & flag3;
		}

		public unsafe void SerializeChild(Serializer a_serializer)
		{
			//IL_006f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0074: Expected Obj, but got Unknown
			//IL_007d: Invalid comparison between Obj and F4
			//IL_008c: Expected Obj, but got I4
			//IL_04aa: Unknown result type (might be due to invalid IL or missing references)
			//IL_04af: Expected Obj, but got Unknown
			//IL_04b8: Invalid comparison between Obj and F4
			//IL_0423: Unknown result type (might be due to invalid IL or missing references)
			//IL_0428: Expected VT, but got Unknown
			//IL_0630: Unknown result type (might be due to invalid IL or missing references)
			//IL_0635: Expected Obj, but got Unknown
			//IL_063e: Invalid comparison between Obj and F4
			//IL_00a3: Expected Obj, but got I4
			//IL_045d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0462: Expected VT, but got Unknown
			//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b6: Expected Obj, but got Unknown
			//IL_0551: Unknown result type (might be due to invalid IL or missing references)
			//IL_0556: Expected Ref, but got Unknown
			//IL_0583: Expected Obj, but got I
			//IL_0672: Unknown result type (might be due to invalid IL or missing references)
			//IL_0677: Expected Obj, but got Unknown
			//IL_0680: Invalid comparison between F4 and Obj
			//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ce: Expected Obj, but got Unknown
			//IL_05b6: Expected Obj, but got I
			//IL_04ed: Unknown result type (might be due to invalid IL or missing references)
			//IL_04f2: Expected Obj, but got Unknown
			//IL_0502: Invalid comparison between Obj and F4
			//IL_06e1: Expected Obj, but got I
			//IL_019b: Unknown result type (might be due to invalid IL or missing references)
			//IL_01a0: Expected Ref, but got Unknown
			//IL_01c7: Expected VT, but got I
			//IL_06a4: Unknown result type (might be due to invalid IL or missing references)
			//IL_06a9: Expected Obj, but got Unknown
			//IL_06b2: Invalid comparison between Obj and F4
			//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e6: Expected Obj, but got Unknown
			//IL_05e9: Expected Obj, but got I
			//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
			//IL_01da: Expected Ref, but got Unknown
			//IL_0201: Expected VT, but got I
			//IL_0526: Unknown result type (might be due to invalid IL or missing references)
			//IL_052b: Expected Obj, but got Unknown
			//IL_0534: Invalid comparison between Obj and F4
			//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fe: Expected Obj, but got Unknown
			//IL_020f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0214: Expected Ref, but got Unknown
			//IL_023b: Expected VT, but got I
			//IL_0111: Unknown result type (might be due to invalid IL or missing references)
			//IL_0116: Expected Obj, but got Unknown
			//IL_0249: Unknown result type (might be due to invalid IL or missing references)
			//IL_024e: Expected Ref, but got Unknown
			//IL_0275: Expected VT, but got I
			//IL_0158: Unknown result type (might be due to invalid IL or missing references)
			//IL_015d: Expected Obj, but got Unknown
			//IL_0166: Invalid comparison between F4 and Obj
			//IL_0129: Unknown result type (might be due to invalid IL or missing references)
			//IL_012e: Expected Obj, but got Unknown
			//IL_0736: Expected Obj, but got I
			//IL_02d5: Expected Obj, but got I
			//IL_0183: Unknown result type (might be due to invalid IL or missing references)
			//IL_0188: Expected Obj, but got Unknown
			//IL_0332: Expected Obj, but got I
			//IL_029e: Unknown result type (might be due to invalid IL or missing references)
			//IL_02a3: Expected Ref, but got Unknown
			//IL_02fb: Unknown result type (might be due to invalid IL or missing references)
			//IL_0300: Expected Ref, but got Unknown
			//IL_0358: Unknown result type (might be due to invalid IL or missing references)
			//IL_035d: Expected Ref, but got Unknown
			//IL_03aa: Unknown result type (might be due to invalid IL or missing references)
			//IL_03af: Expected Ref, but got Unknown
			//IL_03ff: Expected VT, but got I
			_ = 0;
			object obj11 = default;
			if (a_serializer.<IsNetworking>k__BackingField)
			{
				_ = 0;
				Quaternion quaternion = default;
				Quaternion localRotation;
				if (!a_serializer.m_isReading)
				{
					Quaternion rotation = Rotation;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
					object obj = rotation & 0;
					bool flag = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)0.01f);
					object obj2 = 0;
					if (!flag)
					{
						obj2 = 16;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
					object obj3 = quaternion & 0;
					if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj3) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)0.01f))
					{
						obj2 |= 0x20;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
					object obj4 = quaternion & 0;
					if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj4) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)0.01f))
					{
						obj2 |= 0x40;
					}
					float num = (float)quaternion - 1f;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
					object obj5 = num & 0;
					if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)0.01f) <= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj5))
					{
						obj2 |= 0x80;
					}
					localRotation = LocalRotation;
					Quaternion localRotation2 = LocalRotation;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
					object obj6 = localRotation2 & 0;
					_ = LocalRotation;
					if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj6) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)0.01f))
					{
						obj2 |= 1;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
					object obj7 = quaternion & 0;
					if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj7) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)0.01f))
					{
						obj2 |= 2;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
					object obj8 = quaternion & 0;
					if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj8) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)0.01f))
					{
						obj2 |= 4;
					}
					float num2 = (float)quaternion - 1f;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184809390]");
					object obj9 = num2 & 0;
					if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref (object)0.01f) <= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj9))
					{
						object obj10 = obj2 | 8;
					}
				}
				else
				{
					localRotation = quaternion;
				}
				a_serializer.AddByte(14, ref *(byte*)(obj11 + 40), 0);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp+28]");
				object obj12 = (nint)0 & (nint)1;
				if (obj12 != null)
				{
					a_serializer.AddFloatQuantised(14, ref *(float*)(obj11 - 80), 0f);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-50]");
					localRotation = (Quaternion)0;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp+28]");
				object obj13 = (nint)0 & (nint)2;
				if (obj13 != null)
				{
					a_serializer.AddFloatQuantised(14, ref *(float*)(obj11 - 76), 0f);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-50]");
					localRotation = (Quaternion)0;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp+28]");
				object obj14 = (nint)0 & (nint)4;
				if (obj14 != null)
				{
					a_serializer.AddFloatQuantised(14, ref *(float*)(obj11 - 72), 0f);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-50]");
					localRotation = (Quaternion)0;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp+28]");
				object obj15 = (nint)0 & (nint)8;
				if (obj15 != null)
				{
					a_serializer.AddFloatQuantised(14, ref *(float*)(obj11 - 68), 1f);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-50]");
					localRotation = (Quaternion)0;
				}
				if (a_serializer.m_isReading)
				{
					LocalRotation = localRotation;
					_ = Quaternion.identityQuaternion;
				}
				else
				{
					_ = Rotation;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp+28]");
				object obj16 = (nint)0 & (nint)0x10;
				if (obj16 != null)
				{
					a_serializer.AddFloatQuantised(14, ref *(float*)(obj11 - 80), 0f);
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp+28]");
				object obj17 = (nint)0 & (nint)0x20;
				if (obj17 != null)
				{
					a_serializer.AddFloatQuantised(14, ref *(float*)(obj11 - 76), 0f);
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp+28]");
				object obj18 = (nint)0 & (nint)0x40;
				if (obj18 != null)
				{
					a_serializer.AddFloatQuantised(14, ref *(float*)(obj11 - 72), 0f);
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp+28]");
				if ((nint)0 < (nint)0)
				{
					a_serializer.AddFloatQuantised(14, ref *(float*)(obj11 - 68), 1f);
				}
				if (a_serializer.m_isReading)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v7 @ rsp-50]");
					Rotation = (Quaternion)0;
				}
			}
			else
			{
				ref Quaternion value = ref System.Runtime.CompilerServices.Unsafe.As<Component, Quaternion>(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref this, 4));
				Quaternion defaultValue = (Quaternion)(obj11 - 80);
				_ = Quaternion.identityQuaternion;
				a_serializer.AddQuaternion(14, ref value, defaultValue);
				ref Quaternion value2 = ref System.Runtime.CompilerServices.Unsafe.As<Component, Quaternion>(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref this, 20));
				Quaternion defaultValue2 = (Quaternion)(obj11 - 80);
				_ = Quaternion.identityQuaternion;
				a_serializer.AddQuaternion(14, ref value2, defaultValue2);
			}
		}

		public void SetDefaultValues()
		{
		}

		public unsafe T GetValue<T>(string a_command, T a_default)
		{
			//IL_0008: Expected Obj, but got Ref
			//IL_0027: Expected Obj, but got I
			//IL_006e: Expected Obj, but got I
			//IL_008c: Expected Obj, but got I
			//IL_00d0: Expected VT, but got Ref
			//IL_00e0: Expected Obj, but got I
			object obj2 = default;
			object obj = (object)(&obj2);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+40]");
			object obj3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v15 @ rdi_v1+38]");
			if ((nint)0 == 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B77D0");
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v15 @ rdi_v1+38]");
			object obj4 = 0;
			object obj5 = obj4;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v39 @ rcx_v2+FC]");
			object obj6 = (nint)0 + (nint)15;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v39 @ rcx_v2+FC]");
			T val;
			if ((nint)obj6 > 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805465D0");
				val = (T)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 48));
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v15 @ rdi_v1+38]");
				object obj7 = 0;
				object obj8 = obj7;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v65 @ rcx_v3+28]");
				if ((nint)0 >= (nint)0)
				{
					goto IL_0110;
				}
			}
			val = a_default;
			goto IL_0110;
			IL_0110:
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180578B20");
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180578B20");
			T result = default;
			return result;
		}

		public unsafe override string ToString()
		{
			//IL_0019: Expected VT, but got F4
			//IL_002c: Expected VT, but got F4
			//IL_0067: Expected VT, but got Ref
			Quaternion worldRotation = WorldRotation;
			float num = default;
			object arg = (Quaternion)num;
			object arg2 = (Quaternion)num;
			Quaternion quaternion = default;
			object arg3 = quaternion;
			System.ParamsArray paramsArray = new System.ParamsArray(arg, arg2, arg3);
			object obj = default;
			return string.FormatHelper((IFormatProvider)null, "Rotation: World:{0}, (Local:{1}, Inherited:{2})", (System.ParamsArray)(&obj));
		}

		public unsafe static void SetLocalRotation(int a_actorId, Quaternion a_rotation)
		{
			//IL_0016: Expected Obj, but got I4
			//IL_004b: Expected VT, but got Ref
			int num = default;
			if (((ComponentCollection<Component>)num).TryGet(num, out var a_outComponent))
			{
				object obj = default;
				Components.Commit((Component)(&obj));
				a_outComponent.UpdateChildren();
			}
		}

		public unsafe static void RandomiseRotation(int a_actorId)
		{
			//IL_00cc: Expected I4, but got I8
			//IL_011c: Expected VT, but got Ref
			Rando rand = Rand;
			int num = (int)(rand._x << 11);
			int num2 = num ^ (int)rand._x;
			rand._x = rand._y;
			rand._y = rand._z;
			int num3 = (int)rand._w >> 11;
			int num4 = num3 ^ num2;
			rand._z = rand._w;
			int num5 = num4 >> 8;
			int num6 = num5 ^ (int)rand._w;
			int num7 = (int)((int)(rand._w = (uint)(num6 ^ num2)) & -2147483649L);
			if (num7 == 2147483647)
			{
				int num8 = rand.Next();
				num7 = num8;
				num2 = 0;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"imul r8d\"");
			Vector3 euler = default;
			Quaternion.Internal_FromEulerRad_Injected(ref euler, out Quaternion ret);
			SetRotation(a_actorId, (Quaternion)(&ret));
		}

		public unsafe static void SetRotation(int a_actorId, Quaternion a_localRotation, Quaternion a_worldRotation)
		{
			//IL_0016: Expected Obj, but got I4
			//IL_0055: Expected VT, but got Ref
			int num = default;
			if (((ComponentCollection<Component>)num).TryGet(num, out var a_outComponent))
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm2,0Ch\"");
				object obj = default;
				Components.Commit((Component)(&obj));
				a_outComponent.UpdateChildren();
			}
		}

		public unsafe static void SetRotation(int a_actorId, Quaternion a_rotation)
		{
			//IL_0016: Expected Obj, but got I4
			//IL_0055: Expected VT, but got Ref
			int num = default;
			if (((ComponentCollection<Component>)num).TryGet(num, out var a_outComponent))
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm2,0Ch\"");
				object obj = default;
				Components.Commit((Component)(&obj));
				a_outComponent.UpdateChildren();
			}
		}

		public unsafe void UpdateChildren()
		{
			//IL_00ab: Expected Obj, but got I
			//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
			//IL_00be: Expected Obj, but got Unknown
			//IL_00e3: Expected VT, but got Ref
			ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
			Actor actor = s_instance.m_actors.get_Item(<ActorId>k__BackingField);
			int num = 0;
			object obj = default;
			object obj2 = default;
			object obj4 = default;
			float num2 = default;
			while (true)
			{
				if (obj != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ stack_-20_v3+1C]");
					if (obj2 == null)
					{
						object obj3 = obj4;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ stack_-20_v3+18]");
						if ((nint)obj3 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ stack_-20_v3+10]");
							object obj5 = 0;
							obj4++;
							Quaternion worldRotation = WorldRotation;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v447 @ rdx_v11+20+v512 @ rcx_v18*4]");
							SetRotation(0, (Quaternion)(&num2));
							continue;
						}
						break;
					}
					break;
				}
				throw new NullReferenceException();
			}
			bool flag = obj == null;
			num = 0;
			if (!flag)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ stack_-20_v3+1C]");
				if (obj2 == null)
				{
					return;
				}
				System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
				num = 0;
			}
			throw new NullReferenceException();
		}

		public void GetDebugInfo(ref StringBuilder a_builder)
		{
			Quaternion worldRotation = WorldRotation;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180E2FD90");
			string value = default;
			StringBuilder stringBuilder = a_builder.Append(value);
			string newLine = Environment.NewLine;
			StringBuilder stringBuilder2 = a_builder.Append(newLine);
		}

		static Component()
		{
			ComponentCollection<Component> components = null;
			_ = 4294967295L;
			Components = components;
		}
	}

	public string Name;

	private bool m_randomStartingRotation;

	private bool m_specificStartingRotation;

	private Vector3 m_startingRotation;

	private static Rando s_rando;

	public static ComponentCollection<Component> Components => Component.Components;

	public override string Id => Name;

	private static Rando Rand
	{
		get
		{
			//IL_00d4: Expected I, but got Obj
			//IL_00e4: Expected Obj, but got I
			//IL_00f4: Expected Obj, but got I
			//IL_010a: Expected Obj, but got I
			//IL_0169: Expected Obj, but got I
			//IL_0179: Expected Obj, but got I
			//IL_0057: Expected I, but got Obj
			//IL_0067: Expected Obj, but got I
			//IL_0077: Expected Obj, but got I
			//IL_008d: Expected Obj, but got I
			//IL_0144: Expected Obj, but got I
			//IL_0154: Expected Obj, but got I
			nint num = (nint)typeof(RotationModule);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rax_v2 (Il2CppClass<Core.Actors.Modules.RotationModule>)+114]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25598]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rax_v2 (Il2CppClass<Core.Actors.Modules.RotationModule>)+114]");
			object obj3 = (nint)0 >> 16;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [183CA7480] (should have been resolved before IL gen)");
			object obj4 = default;
			if (obj4 == null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [183CA7540] (should have been resolved before IL gen)");
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v42 @ rax_v3+v40 @ rbx_v2*8]");
			object obj5 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v58 @ rax_v5+v36 @ rcx_v2*8]");
			object obj6 = 0;
			if (obj6 == null)
			{
				Rando rando = new Rando();
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804BA570");
				object obj7 = rando;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804BA570");
			}
			nint num2 = (nint)typeof(RotationModule);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v119 @ rax_v7 (Il2CppClass<Core.Actors.Modules.RotationModule>)+114]");
			object obj8 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25598]");
			object obj9 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v119 @ rax_v7 (Il2CppClass<Core.Actors.Modules.RotationModule>)+114]");
			object obj10 = (nint)0 >> 16;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [183CA7480] (should have been resolved before IL gen)");
			object obj11 = default;
			if (obj11 == null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [183CA7540] (should have been resolved before IL gen)");
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ rax_v8+v124 @ rbx_v5*8]");
			object obj12 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v142 @ rax_v10+v120 @ rcx_v7*8]");
			return (Rando)0;
		}
	}

	protected override void InitInternal(Actor a_actor)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected Obj, but got Unknown
		//IL_0172: Expected I4, but got I8
		//IL_0292: Expected Obj, but got I4
		//IL_02c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c9: Expected Obj, but got Unknown
		//IL_02d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d6: Expected I, but got Unknown
		//IL_02ec: Expected Obj, but got I
		//IL_0316: Expected F4, but got I4
		//IL_031f: Expected Obj, but got I4
		//IL_0249: Unknown result type (might be due to invalid IL or missing references)
		//IL_024e: Expected Obj, but got Unknown
		//IL_0257: Unknown result type (might be due to invalid IL or missing references)
		//IL_025c: Expected Obj, but got Unknown
		//IL_0276: Expected VT, but got I
		//IL_0076: Expected Obj, but got I
		//IL_0098: Expected Obj, but got I4
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Expected VT, but got Unknown
		//IL_01c7->IL01c7: Incompatible stack heights: 1 vs 0
		object obj2 = default;
		object obj = obj2 - 95;
		Quaternion identityQuaternion = Quaternion.identityQuaternion;
		if (!m_randomStartingRotation)
		{
			if (!m_specificStartingRotation)
			{
				goto IL_01c7;
			}
			object obj3 = default;
			float num = (float)obj3 * ((float)Math.PI / 180f);
			_ = m_startingRotation;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [this @ rcx (Core.Actors.Modules.RotationModule)+2C]");
			float num2 = 0f * ((float)Math.PI / 180f);
			object obj4 = 0;
			_ = 0;
			float num3 = (float)Math.PI / 180f;
			object obj5 = 0;
		}
		else
		{
			Rando rand = Rand;
			int num4 = (int)(rand._x << 11);
			int num5 = num4 ^ (int)rand._x;
			rand._x = rand._y;
			rand._y = rand._z;
			int num6 = (int)rand._w >> 11;
			int num7 = num6 ^ num5;
			rand._z = rand._w;
			int num8 = num7 >> 8;
			int num9 = num8 ^ (int)rand._w;
			int num10 = (int)((int)(rand._w = (uint)(num9 ^ num5)) & -2147483649L);
			if (num10 == 2147483647)
			{
				int num11 = rand.Next();
				num10 = num11;
				num5 = 0;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"imul r8d\"");
			object obj6 = num5 + num10;
			object obj7 = obj6 >> 8;
			object obj8 = obj7 >> 31;
			object obj9 = obj7 + obj8;
			object obj10 = obj9 * 360;
			nint num12 = (nint)(num10 - obj10);
			float num2 = (float)num12 * ((float)Math.PI / 180f);
			object obj4 = 0;
			_ = 0;
			_ = 0;
			bool flag = (nint)0 != 0;
			float num3 = 0f;
			object obj5 = 0;
			if (!flag)
			{
				bool flag2 = (nint)0 == 0;
				goto IL_01c7;
			}
		}
		object obj11 = obj - 41;
		object obj12 = obj - 57;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: v247 @ rax_v11 (should have been resolved before IL gen)");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-29]");
		identityQuaternion = (Quaternion)0;
		goto IL_01c7;
		IL_01c7:
		_ = 0;
		_ = 0;
		_ = 0;
		_ = Quaternion.identityQuaternion;
		Component a_comp = (Component)(obj + 23);
		Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm6,0Ch\"");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-19]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v6 @ rbp_v1-9]");
		_ = 0;
		bool a_triggerCommitEvent = default;
		Component.Components.Add(a_actor.m_id, a_comp, a_replaceIfExists: false, a_triggerCommitEvent);
	}

	public RotationModule()
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F2AC49]");
		if ((nint)0 == 0)
		{
			_ = 1;
		}
		Name = "Rotation";
	}
}
