using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using Core.Managers;
using Core.Serialization;
using Core.Tools.Extensions;
using Core.Types;
using Cpp2ILInjected;

namespace Core.Actors;

public class ComponentManager : ManagerModule, IChildSerializer
{
	private sealed class <>c__DisplayClass4_0
	{
		public int typeId;

		public Dictionary<int, IActorComponent> clonedCollection;

		internal void <SerializeChild>b__0(ref int a_key, ref IActorComponent a_value, Serializer a_dictSerializer)
		{
			<>c__DisplayClass4_1 CS$<>8__locals7 = new <>c__DisplayClass4_1();
			CS$<>8__locals7.CS$<>8__locals1 = this;
			CS$<>8__locals7.creationId = typeId;
			a_dictSerializer.AddInt(14, ref a_key);
			CS$<>8__locals7.key = a_key;
			Func<IActorComponent> a_getNew = () =>
			{
				<>c__DisplayClass4_0 obj = CS$<>8__locals7.CS$<>8__locals1;
				if (CS$<>8__locals7.CS$<>8__locals1 != null && obj.clonedCollection != null)
				{
					if (!obj.clonedCollection.TryGetValue(CS$<>8__locals7.key, out var value))
					{
						IActorComponent typeInstance = TypeFactory.GetTypeInstance<IActorComponent>(CS$<>8__locals7.creationId);
						if (typeInstance != null)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180015AC0");
							return typeInstance;
						}
					}
					else if (value != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180015AC0");
						return value;
					}
				}
				return (IActorComponent)new NullReferenceException();
			};
			SerializationExtensions.AddChildSerialize<object>(a_dictSerializer, 14, ref System.Runtime.CompilerServices.Unsafe.As<IActorComponent, object>(ref a_value), (Func<object>)a_getNew);
		}
	}

	private sealed class <>c__DisplayClass4_1
	{
		public int key;

		public int creationId;

		public <>c__DisplayClass4_0 CS$<>8__locals1;

		internal IActorComponent <SerializeChild>b__1()
		{
			<>c__DisplayClass4_0 obj = CS$<>8__locals1;
			if (CS$<>8__locals1 != null && obj.clonedCollection != null)
			{
				if (!obj.clonedCollection.TryGetValue(key, out var value))
				{
					IActorComponent typeInstance = TypeFactory.GetTypeInstance<IActorComponent>(creationId);
					if (typeInstance != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180015AC0");
						return typeInstance;
					}
				}
				else if (value != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180015AC0");
					return value;
				}
			}
			return (IActorComponent)new NullReferenceException();
		}
	}

	private readonly ComponentManagerEvents <Events>k__BackingField;

	public static ComponentManager Instance
	{
		get
		{
			ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
			if ((object)SingletonManager<ActorManager>.s_instance != null)
			{
				return s_instance.m_components;
			}
			return (ComponentManager)(object)new NullReferenceException();
		}
	}

	public ComponentManagerEvents Events => <Events>k__BackingField;

	protected override void OnGameExitInternal()
	{
		//IL_0045: Expected I, but got Obj
		//IL_007d: Expected Obj, but got I
		//IL_019e: Expected Obj, but got I4
		//IL_00f1: Expected Obj, but got I4
		//IL_0107: Expected Obj, but got I
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Expected Obj, but got Unknown
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Expected Obj, but got Unknown
		int num = 0;
		while (true)
		{
			Type[] serializedTypes = TypeFactory.SerializedTypes;
			if (num >= serializedTypes.Length)
			{
				break;
			}
			IActorComponent typeInstance = TypeFactory.GetTypeInstance<IActorComponent>(num);
			nint num2 = (nint)typeInstance;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r10_v2 (Il2CppClass<Core.Actors.IActorComponent>)+12E]");
			if ((nint)0 < (nint)0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r10_v2 (Il2CppClass<Core.Actors.IActorComponent>)+B0]");
				object obj = 0;
				int num3 = 0;
				while (true)
				{
					object obj2 = num3 + num3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v274 @ r8_v5+v279 @ rcx_v17*8]");
					if (0 == (nint)typeof(IActorComponent))
					{
						break;
					}
					num3++;
					int num4 = num3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r10_v2 (Il2CppClass<Core.Actors.IActorComponent>)+12E]");
					if ((nint)num4 < (nint)0)
					{
						continue;
					}
					goto IL_00bd;
				}
				object obj3 = num3 + num3;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v274 @ r8_v5+8+v310 @ rcx_v19*8]");
				object obj4 = (nint)0 + (nint)9;
				object obj5 = obj4 << 4;
				object obj6 = obj5 + 312;
				object obj7 = obj6 + num2;
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v316 @ rax_v24] (should have been resolved before IL gen)");
				num++;
				continue;
			}
			goto IL_00bd;
			IL_00bd:
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B7C00");
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v294 @ rax_v16] (should have been resolved before IL gen)");
			num++;
		}
		ComponentManagerEvents componentManagerEvents = <Events>k__BackingField;
		componentManagerEvents.m_events.Clear();
		componentManagerEvents.m_eventsByActor.Clear();
	}

	public void Serialize(Serializer a_serializer)
	{
		SerializationExtensions.SerializeClass(a_serializer, this);
	}

	public void SerializeChild(Serializer a_serializer)
	{
		int value = default;
		a_serializer.AddInt(14, ref value);
		int num = 0;
		Dictionary<int, object> value2 = default;
		Serializer.ActionRefT<int, object> serializeT = default;
		Dictionary<int, IActorComponent>.Enumerator enumerator = default;
		while (num < value)
		{
			<>c__DisplayClass4_0 CS$<>8__locals7 = new <>c__DisplayClass4_0();
			CS$<>8__locals7.typeId = num;
			IActorComponent typeInstance = TypeFactory.GetTypeInstance<IActorComponent>(num);
			if (a_serializer.m_isReading)
			{
				IActorComponent typeInstance2 = TypeFactory.GetTypeInstance<IActorComponent>(num);
				Dictionary<int, object> clonedCollection = DictionaryExtensions.Clone((Dictionary<int, object>)typeInstance2);
				CS$<>8__locals7.clonedCollection = (Dictionary<int, IActorComponent>)(object)clonedCollection;
				Dictionary<int, IActorComponent> defaultValue = new Dictionary<int, IActorComponent>();
				Serializer.ActionRefT<int, IActorComponent> actionRefT = delegate(ref int a_key, ref IActorComponent a_value, Serializer a_dictSerializer)
				{
					<>c__DisplayClass4_1 CS$<>8__locals12 = new <>c__DisplayClass4_1();
					CS$<>8__locals12.CS$<>8__locals1 = CS$<>8__locals7;
					CS$<>8__locals12.creationId = CS$<>8__locals7.typeId;
					a_dictSerializer.AddInt(14, ref a_key);
					CS$<>8__locals12.key = a_key;
					Func<IActorComponent> a_getNew = () =>
					{
						<>c__DisplayClass4_0 obj = CS$<>8__locals12.CS$<>8__locals1;
						if (CS$<>8__locals12.CS$<>8__locals1 != null && obj.clonedCollection != null)
						{
							if (!obj.clonedCollection.TryGetValue(CS$<>8__locals12.key, out var value3))
							{
								IActorComponent typeInstance4 = TypeFactory.GetTypeInstance<IActorComponent>(CS$<>8__locals12.creationId);
								if (typeInstance4 != null)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180015AC0");
									return typeInstance4;
								}
							}
							else if (value3 != null)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180015AC0");
								return value3;
							}
						}
						return (IActorComponent)new NullReferenceException();
					};
					SerializationExtensions.AddChildSerialize<object>(a_dictSerializer, 14, ref System.Runtime.CompilerServices.Unsafe.As<IActorComponent, object>(ref a_value), (Func<object>)a_getNew);
				};
				a_serializer.AddDictionary(14, ref value2, (Dictionary<int, object>)(object)defaultValue, serializeT);
				while (enumerator.MoveNext())
				{
					if (value2 != null)
					{
						int num2 = ((Dictionary<int, IActorComponent>)(object)value2).FindEntry(0);
						int num3 = num2 >> 31;
						bool flag = num3 == 0;
						int num4 = 0;
						if (!flag)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
							bool flag2 = value2.TryInsert(0, (object)null, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
							num4 = 0;
						}
						continue;
					}
					throw new NullReferenceException();
				}
				bool flag3 = enumerator.MoveNext();
				num++;
			}
			else
			{
				IActorComponent typeInstance3 = TypeFactory.GetTypeInstance<IActorComponent>(num);
				num++;
			}
		}
	}

	public void SetDefaultValues()
	{
	}

	public void DestroyActor(Actor a_actor)
	{
		//IL_003e: Expected I, but got Obj
		//IL_0076: Expected Obj, but got I
		//IL_007f: Expected Obj, but got I4
		//IL_00f0: Expected Obj, but got I
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Expected Obj, but got Unknown
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Expected Obj, but got Unknown
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Expected Obj, but got Unknown
		HashSet<Type>.Enumerator enumerator = default;
		object obj10 = default;
		while (true)
		{
			if (!enumerator.MoveNext())
			{
				return;
			}
			IActorComponent actorComponent = ComponentCache.Get(null);
			if (actorComponent == null)
			{
				break;
			}
			nint num = (nint)actorComponent;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v257 @ r10_v3 (Il2CppClass<Core.Actors.IActorComponent>)+12E]");
			object obj9;
			if ((nint)0 < (nint)0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v257 @ r10_v3 (Il2CppClass<Core.Actors.IActorComponent>)+B0]");
				object obj = 0;
				object obj2 = 0;
				while (true)
				{
					object obj3 = obj2 + obj2;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v320 @ r8_v9+v323 @ rax_v21*8]");
					if (0 == (nint)typeof(IActorComponent))
					{
						break;
					}
					obj2++;
					object obj4 = obj2;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v257 @ r10_v3 (Il2CppClass<Core.Actors.IActorComponent>)+12E]");
					if ((nint)obj4 < 0)
					{
						continue;
					}
					goto IL_00b6;
				}
				object obj5 = obj2 + obj2;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v320 @ r8_v9+8+v379 @ rcx_v15*8]");
				object obj6 = (nint)0 + (nint)4;
				object obj7 = obj6 << 4;
				object obj8 = obj7 + 312;
				obj9 = obj8 + num;
				goto IL_019b;
			}
			goto IL_00b6;
			IL_019b:
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v387 @ r8_v4] (should have been resolved before IL gen)");
			continue;
			IL_00b6:
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B7C00");
			obj9 = obj10;
			goto IL_019b;
		}
		throw new NullReferenceException();
	}

	public string GetComponentDump()
	{
		//IL_000d: Expected I, but got Obj
		//IL_001d: Expected Obj, but got I
		//IL_002d: Expected Obj, but got I
		StringBuilder stringBuilder = new StringBuilder();
		if (stringBuilder != null)
		{
			nint num = (nint)stringBuilder;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v44 @ rdx_v2 (Il2CppClass<System.Text.StringBuilder>)+168]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v44 @ rdx_v2 (Il2CppClass<System.Text.StringBuilder>)+170]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v46 @ r8_v1 (should have been resolved before IL gen)");
		}
		return (string)(object)new NullReferenceException();
	}

	public void ClearComponentData()
	{
		//IL_0045: Expected I, but got Obj
		//IL_007d: Expected Obj, but got I
		//IL_0169: Expected Obj, but got I4
		//IL_00f1: Expected Obj, but got I4
		//IL_0107: Expected Obj, but got I
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Expected Obj, but got Unknown
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Expected Obj, but got Unknown
		int num = 0;
		while (true)
		{
			Type[] serializedTypes = TypeFactory.SerializedTypes;
			if (num >= serializedTypes.Length)
			{
				break;
			}
			IActorComponent typeInstance = TypeFactory.GetTypeInstance<IActorComponent>(num);
			nint num2 = (nint)typeInstance;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ r10_v2 (Il2CppClass<Core.Actors.IActorComponent>)+12E]");
			if ((nint)0 < (nint)0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ r10_v2 (Il2CppClass<Core.Actors.IActorComponent>)+B0]");
				object obj = 0;
				int num3 = 0;
				while (true)
				{
					object obj2 = num3 + num3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v210 @ r8_v5+v215 @ rcx_v12*8]");
					if (0 == (nint)typeof(IActorComponent))
					{
						break;
					}
					num3++;
					int num4 = num3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ r10_v2 (Il2CppClass<Core.Actors.IActorComponent>)+12E]");
					if ((nint)num4 < (nint)0)
					{
						continue;
					}
					goto IL_00bd;
				}
				object obj3 = num3 + num3;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v210 @ r8_v5+8+v246 @ rcx_v14*8]");
				object obj4 = (nint)0 + (nint)9;
				object obj5 = obj4 << 4;
				object obj6 = obj5 + 312;
				object obj7 = obj6 + num2;
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v252 @ rax_v19] (should have been resolved before IL gen)");
				num++;
				continue;
			}
			goto IL_00bd;
			IL_00bd:
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B7C00");
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v230 @ rax_v11] (should have been resolved before IL gen)");
			num++;
		}
	}

	public ComponentManager()
	{
		ComponentManagerEvents componentManagerEvents = new ComponentManagerEvents();
		Dictionary<Type, ComponentManagerEvents.ComponentEvents> events = new Dictionary<Type, ComponentManagerEvents.ComponentEvents>();
		componentManagerEvents.m_events = events;
		Dictionary<int, Dictionary<Type, ComponentManagerEvents.ComponentEvents>> eventsByActor = new Dictionary<int, Dictionary<Type, ComponentManagerEvents.ComponentEvents>>();
		componentManagerEvents.m_eventsByActor = eventsByActor;
		<Events>k__BackingField = componentManagerEvents;
	}
}
