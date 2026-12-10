using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Assets;
using Core.Common;
using Core.Data;
using Core.Debugging;
using Core.Grids;
using Core.Grids.Expandable;
using Core.Grids.Pathing;
using Core.Level;
using Core.Maintenance;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Player;
using Core.Serialization;
using Core.Sim;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Core.Types;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;

namespace Core.Actors;

public class ActorManager : SingletonManager<ActorManager>, ISerializableModule
{
	[Serializable]
	private sealed class <>c
	{
		public static readonly <>c <>9;

		public static Serializer.ActionRefT<int, Actor> <>9__2_0;

		static <>c()
		{
			<>c obj = new <>c();
			<>9 = obj;
		}

		internal void <Serialize>b__2_0(ref int a_key, ref Actor a_value, Serializer a_serializer)
		{
			a_serializer.AddInt(14, ref a_key);
			SerializationExtensions.AddChildSerialize<object>(a_serializer, 14, ref System.Runtime.CompilerServices.Unsafe.As<Actor, object>(ref a_value));
			if (a_serializer.m_isReading)
			{
				int s_actorId = ActorManager.s_actorId;
				if (ActorManager.s_actorId <= a_key)
				{
					s_actorId = a_key;
				}
				ActorManager.s_actorId = s_actorId;
			}
		}
	}

	public const int INVALID_ID = -1;

	private static int s_actorId = -1;

	private UID m_serializationGUID;

	private List<UID> m_touchedSourceActors;

	private List<UID> m_deletedSourceActors;

	private Dictionary<ActorType, HashSet<int>> m_actorsByType;

	private Dictionary<int, Actor> m_actors;

	private HashSet<int> m_agents;

	private HashSet<int> m_emergencies;

	private HashSet<int> m_treasures;

	private Dictionary<UID, Actor> m_uidToActors;

	private List<int> m_actorsToDestroy;

	private DestroyedActorPool m_delayDestroyEventCheck;

	private ComponentManager m_components;

	public Callback<int, ActorType> OnActorDestroyed;

	public Callback<int, ActorType> OnConstructionDestroyed;

	public Callback<int> OnActorDestroying;

	public Callback<Actor> OnActorCreated;

	public Callback<Actor, int, int> OnParentChanged;

	private Dictionary<UID, int> m_reservedIds;

	public UID SerializationId => m_serializationGUID;

	public List<UID> TouchedSourceActors => m_touchedSourceActors;

	public List<UID> DeletedSourceActors => m_deletedSourceActors;

	public Dictionary<int, Actor> Actors => m_actors;

	public HashSet<int> Agents => m_agents;

	public HashSet<int> Emergencies => m_emergencies;

	public HashSet<int> Treasures => m_treasures;

	public ComponentManager Components => m_components;

	private int m_startingActorId => 6;

	public List<int> ActorsToDestroy => m_actorsToDestroy;

	public Dictionary<ActorType, HashSet<int>> ActorsByType => m_actorsByType;

	public unsafe void Serialize(Serializer a_serializer)
	{
		//IL_00a3: Expected I, but got Obj
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Expected Ref, but got Unknown
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Expected Ref, but got Unknown
		//IL_0078: Expected Obj, but got I
		//IL_05ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_05bf: Expected Ref, but got Unknown
		//IL_05f6: Expected Obj, but got I4
		//IL_054a: Expected I, but got Obj
		//IL_0560: Expected Obj, but got I
		//IL_03d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03da: Expected Ref, but got Unknown
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Expected Obj, but got Unknown
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Expected Obj, but got Unknown
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Expected Obj, but got Unknown
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Expected Obj, but got Unknown
		//IL_06ea: Expected Obj, but got I4
		//IL_06fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ff: Expected Obj, but got Unknown
		//IL_0734: Unknown result type (might be due to invalid IL or missing references)
		//IL_0739: Expected Ref, but got Unknown
		//IL_0670: Unknown result type (might be due to invalid IL or missing references)
		//IL_0675: Expected Ref, but got Unknown
		//IL_03ba: Expected Obj, but got I
		//IL_0217: Expected Obj, but got I
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_0225: Expected Obj, but got Unknown
		//IL_0233: Unknown result type (might be due to invalid IL or missing references)
		//IL_0238: Expected Obj, but got Unknown
		//IL_043b: Expected Obj, but got I
		//IL_0282: Expected Obj, but got I
		//IL_0399: Expected VT, but got I
		if (a_serializer.m_isReading && !a_serializer.<IsNetworking>k__BackingField)
		{
			Dictionary<int, Actor> actors = m_actors;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v143 @ rcx_v94 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Actor>)+20]");
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v143 @ rcx_v94 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Actor>)+28]");
			object obj = num - 0;
			if ((nint)obj > 0)
			{
				Exception ex = new Exception("ActorManager has actors already! Something was added too soon");
				ex..ctor("ActorManager has actors already! Something was added too soon");
				throw ex;
			}
		}
		nint num2 = (nint)typeof(ActorManager);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v289 @ r8_v13 (Il2CppClass<Core.Actors.ActorManager>)+B8]");
		a_serializer.AddInt(27, ref *(int*)null, 6);
		List<int> defaultValue = new List<int>();
		a_serializer.AddListInt(14, ref *(List<int>*)(this + 152), defaultValue);
		List<UID> a_defaultValue = new List<UID>();
		SerializationExtensions.AddList(a_serializer, 14, ref *(List<UID>*)(this + 96), a_defaultValue);
		Dictionary<int, Actor> defaultValue2 = new Dictionary<int, Actor>();
		if (<>c.<>9__2_0 == null)
		{
			Serializer.ActionRefT<int, Actor> actionRefT = delegate(ref int a_key, ref Actor a_value, Serializer serializer)
			{
				serializer.AddInt(14, ref a_key);
				SerializationExtensions.AddChildSerialize<object>(serializer, 14, ref System.Runtime.CompilerServices.Unsafe.As<Actor, object>(ref a_value));
				if (serializer.m_isReading)
				{
					int num7 = s_actorId;
					if (s_actorId <= a_key)
					{
						num7 = a_key;
					}
					s_actorId = num7;
				}
			};
			<>c.<>9__2_0 = actionRefT;
			nint num3 = (nint)typeof(<>c);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v794 @ rcx_v87 (Il2CppClass<Core.Actors.ActorManager+<>c>)+B8]");
			object obj2 = (nint)0 + (nint)8;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F26B80]");
			if ((nint)0 != 0)
			{
				object obj3 = obj2 >> 12;
				object obj4 = obj3 & 0x1FFFFF;
				object obj5 = obj4 >> 6;
				object obj6 = obj5 * 8;
				object obj7 = 6525548896L + obj6;
				object obj8 = obj4 & 0x3F;
				nint num5;
				do
				{
					object obj9 = 1 << (int)obj8;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v878 @ rdx_v50+462E0]");
					object obj10 = 0 | obj9;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v878 @ rdx_v50+462E0]");
					nint num4 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v878 @ rdx_v50+462E0]");
					if (num4 == 0)
					{
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v878 @ rdx_v50+462E0]");
					num5 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v878 @ rdx_v50+462E0]");
				}
				while (num5 != 0);
			}
		}
		Serializer.ActionRefT<int, object> actionRefT2 = default;
		a_serializer.AddDictionary(14, ref *(Dictionary<int, object>*)(this + 112), (Dictionary<int, object>)(object)defaultValue2, actionRefT2);
		bool flag = !a_serializer.m_isReading;
		object obj11 = 0;
		if (!flag)
		{
			m_uidToActors.Clear();
			Dictionary<int, Actor>.ValueCollection values = m_actors.Values;
			object obj12 = default;
			object obj13 = default;
			object obj15 = default;
			object value = default;
			while (true)
			{
				object obj18;
				Dictionary<int, Actor> dictionary;
				if (obj12 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v409 @ stack_-48_v14+2C]");
					if (obj13 == null)
					{
						object obj14 = obj15;
						while (true)
						{
							object obj16 = obj14;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v409 @ stack_-48_v14+20]");
							if ((nint)obj16 >= 0)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v409 @ stack_-48_v14+18]");
							object obj17 = 0;
							obj18 = obj14 + 1;
							object obj19 = obj14 * 2;
							object obj20 = obj14 + obj19;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v436 @ rax_v98+20+v1354 @ rdx_v41*8]");
							bool flag2 = (nint)0 < (nint)0;
							obj14 = obj18;
							if (flag2)
							{
								continue;
							}
							goto IL_0272;
						}
						break;
					}
					System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
					dictionary = null;
				}
				throw new NullReferenceException();
				IL_0272:
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v478 @ stack_-38_v17 (System.Object)+10]");
				object obj21 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v478 @ stack_-38_v17 (System.Object)+10]");
				bool flag3 = (nint)0 == 0;
				obj15 = obj18;
				dictionary = (Dictionary<int, Actor>)(object)typeof(UID);
				if (flag3)
				{
					continue;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v494 @ rbx_v20+18]");
				bool flag4 = (nint)0 != 2;
				obj15 = obj18;
				dictionary = (Dictionary<int, Actor>)(object)typeof(UID);
				if (flag4)
				{
					continue;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v494 @ rbx_v20+20]");
				bool flag5 = (nint)0 == 0;
				obj15 = obj18;
				dictionary = (Dictionary<int, Actor>)(object)typeof(UID);
				if (!flag5)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v494 @ rbx_v20+28]");
					bool flag6 = (nint)0 <= (nint)0;
					obj15 = obj18;
					dictionary = (Dictionary<int, Actor>)(object)typeof(UID);
					if (!flag6)
					{
						Dictionary<UID, Actor> uidToActors = m_uidToActors;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v478 @ stack_-38_v17 (System.Object)+10]");
						bool flag7 = ((Dictionary<UID, object>)(object)uidToActors).TryInsert((UID)0, value, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
						obj15 = obj18;
					}
				}
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v139 @ rax_v87 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Actor>+ValueCollection<System.Int32, Core.Actors.Actor>)+10]");
			obj11 = 0;
		}
		if (a_serializer.m_isReading)
		{
			InitLoadedActors();
		}
		SerializationExtensions.AddChildSerialize<object>(a_serializer, 14, ref *(object*)(this + 168), (Func<object>)null);
		Dictionary<UID, int> defaultValue3 = null;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180022CA0");
		a_serializer.AddDictionary(14, ref *(Dictionary<UID, int>*)(this + 216), defaultValue3, (Serializer.ActionRefT_AddedVersion<UID, int>)(object)actionRefT2);
		if (!a_serializer.m_isReading)
		{
			CalculateTouchedActors();
		}
		List<UID> defaultValue4 = new List<UID>();
		Action<UID, int, Serializer> writeValueT = default;
		a_serializer.AddList(14, ref *(List<UID>*)(this + 88), defaultValue4, (Func<Serializer, int, UID>)(object)actionRefT2, writeValueT);
		if (a_serializer.m_isReading)
		{
			int num6 = s_actorId + 1;
			s_actorId = num6;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C160");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v140 @ rax_v71+58]");
			((WorldData)0).LoadLevels_Post();
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C160");
			RuntimeManager runtimeManager = default;
			runtimeManager.FinaliseActorModules();
		}
	}

	public override void OnGameExitInternal()
	{
		//IL_041d: Expected Obj, but got I
		//IL_0178: Expected Obj, but got I
		//IL_0059: Expected Obj, but got I
		//IL_0069: Expected Obj, but got I
		//IL_0090: Expected Obj, but got I
		//IL_01ef: Expected Obj, but got I
		//IL_0258: Expected Obj, but got I
		//IL_0268: Expected Obj, but got I
		//IL_028f: Expected Obj, but got I
		//IL_02ee: Expected Obj, but got I
		//IL_02fe: Expected Obj, but got I
		//IL_0325: Expected Obj, but got I
		//IL_0384: Expected Obj, but got I
		//IL_0394: Expected Obj, but got I
		//IL_03bb: Expected Obj, but got I
		DestroyedActorPool delayDestroyEventCheck = m_delayDestroyEventCheck;
		Queue<object> queue = (Queue<object>)(object)delayDestroyEventCheck.m_queue;
		object result;
		while (queue.TryDequeue(out result))
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v64 @ stack_8_v5 (System.Object)+18]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v322 @ rbx_v9+24]");
			if ((nint)0 > (nint)0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v322 @ rbx_v9+18]");
				nint num = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v322 @ rbx_v9+24]");
				Array.Clear((Array)num, 0, 0);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v322 @ rbx_v9+10]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v322 @ rbx_v9+10]");
				nint num2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v317 @ r8_v22+18]");
				Array.Clear((Array)num2, 0, 0);
				_ = 0;
				_ = 4294967295L;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v322 @ rbx_v9+38]");
			_ = (nint)0 + (nint)1;
			((Stack<object>)(object)delayDestroyEventCheck.m_pool).Push(result);
			queue = (Queue<object>)(object)delayDestroyEventCheck.m_queue;
		}
		delayDestroyEventCheck.m_lastEntry = null;
		List<int> actorsToDestroy = m_actorsToDestroy;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v128 @ rcx_v8 (System.Collections.Generic.List`1<System.Int32>)+1C]");
		_ = (nint)0 + (nint)1;
		_ = 0;
		List<UID> deletedSourceActors = m_deletedSourceActors;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v129 @ rcx_v9 (System.Collections.Generic.List`1<Core.Utils.UID>)+1C]");
		_ = (nint)0 + (nint)1;
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v129 @ rcx_v9 (System.Collections.Generic.List`1<Core.Utils.UID>)+18]");
		if ((nint)0 > (nint)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v129 @ rcx_v9 (System.Collections.Generic.List`1<Core.Utils.UID>)+10]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v129 @ rcx_v9 (System.Collections.Generic.List`1<Core.Utils.UID>)+18]");
			Array.Clear((Array)num3, 0, 0);
		}
		List<UID> touchedSourceActors = m_touchedSourceActors;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v130 @ rcx_v11 (System.Collections.Generic.List`1<Core.Utils.UID>)+1C]");
		_ = (nint)0 + (nint)1;
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v130 @ rcx_v11 (System.Collections.Generic.List`1<Core.Utils.UID>)+18]");
		if ((nint)0 > (nint)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v130 @ rcx_v11 (System.Collections.Generic.List`1<Core.Utils.UID>)+10]");
			nint num4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v130 @ rcx_v11 (System.Collections.Generic.List`1<Core.Utils.UID>)+18]");
			Array.Clear((Array)num4, 0, 0);
		}
		m_actorsByType.Clear();
		HashSet<int> agents = m_agents;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v104 @ rbx_v4 (System.Collections.Generic.HashSet`1<System.Int32>)+24]");
		if ((nint)0 > (nint)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v104 @ rbx_v4 (System.Collections.Generic.HashSet`1<System.Int32>)+18]");
			nint num5 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v104 @ rbx_v4 (System.Collections.Generic.HashSet`1<System.Int32>)+24]");
			Array.Clear((Array)num5, 0, 0);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v104 @ rbx_v4 (System.Collections.Generic.HashSet`1<System.Int32>)+10]");
			object obj3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v104 @ rbx_v4 (System.Collections.Generic.HashSet`1<System.Int32>)+10]");
			nint num6 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v96 @ r8_v17+18]");
			Array.Clear((Array)num6, 0, 0);
			_ = 0;
			_ = 4294967295L;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v104 @ rbx_v4 (System.Collections.Generic.HashSet`1<System.Int32>)+38]");
		_ = (nint)0 + (nint)1;
		HashSet<int> emergencies = m_emergencies;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v105 @ rbx_v5 (System.Collections.Generic.HashSet`1<System.Int32>)+24]");
		if ((nint)0 > (nint)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v105 @ rbx_v5 (System.Collections.Generic.HashSet`1<System.Int32>)+18]");
			nint num7 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v105 @ rbx_v5 (System.Collections.Generic.HashSet`1<System.Int32>)+24]");
			Array.Clear((Array)num7, 0, 0);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v105 @ rbx_v5 (System.Collections.Generic.HashSet`1<System.Int32>)+10]");
			object obj4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v105 @ rbx_v5 (System.Collections.Generic.HashSet`1<System.Int32>)+10]");
			nint num8 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v97 @ r8_v14+18]");
			Array.Clear((Array)num8, 0, 0);
			_ = 0;
			_ = 4294967295L;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v105 @ rbx_v5 (System.Collections.Generic.HashSet`1<System.Int32>)+38]");
		_ = (nint)0 + (nint)1;
		HashSet<int> treasures = m_treasures;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v106 @ rbx_v6 (System.Collections.Generic.HashSet`1<System.Int32>)+24]");
		if ((nint)0 > (nint)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v106 @ rbx_v6 (System.Collections.Generic.HashSet`1<System.Int32>)+18]");
			nint num9 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v106 @ rbx_v6 (System.Collections.Generic.HashSet`1<System.Int32>)+24]");
			Array.Clear((Array)num9, 0, 0);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v106 @ rbx_v6 (System.Collections.Generic.HashSet`1<System.Int32>)+10]");
			object obj5 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v106 @ rbx_v6 (System.Collections.Generic.HashSet`1<System.Int32>)+10]");
			nint num10 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v98 @ r8_v11+18]");
			Array.Clear((Array)num10, 0, 0);
			_ = 0;
			_ = 4294967295L;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v106 @ rbx_v6 (System.Collections.Generic.HashSet`1<System.Int32>)+38]");
		_ = (nint)0 + (nint)1;
		s_actorId = 6;
		m_actors.Clear();
		m_uidToActors.Clear();
	}

	protected override void AddModulesInternal()
	{
		ComponentManager components = new ComponentManager();
		m_components = components;
		AddModule(m_components);
	}

	private int GetNextFreeId()
	{
		if (s_actorId == -1)
		{
			s_actorId = 6;
		}
		int num = s_actorId + 1;
		s_actorId = num;
		return s_actorId;
	}

	public int GetReservedId(ScriptableObjectWithGUID a_object)
	{
		//IL_0059: Expected Obj, but got I
		//IL_00d8: Expected I4, but got Obj
		//IL_0093: Expected Obj, but got I4
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Expected Obj, but got Unknown
		Dictionary<UID, int> reservedIds = m_reservedIds;
		int num = m_reservedIds.FindEntry(a_object.GUID);
		if (num >= 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v45 @ rbx_v3 (System.Collections.Generic.Dictionary`2<Core.Utils.UID, System.Int32>)+18]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v64 @ rcx_v7+18]");
			if ((nint)num < (nint)0)
			{
				object obj2 = num + 2;
				object obj3 = obj2 * 2;
				object obj4 = obj2 + obj3;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v64 @ rcx_v7+v159 @ rax_v11*8]");
				return 0;
			}
			IndexOutOfRangeException ex = new IndexOutOfRangeException();
			return (int)ex;
		}
		return GetNextFreeId();
	}

	public void ReserveId(ScriptableObjectWithGUID a_object, int a_actorId)
	{
		bool flag = m_reservedIds.TryInsert(a_object.GUID, a_actorId, System.Collections.Generic.InsertionBehavior.None);
	}

	public void TriggerOnParentChanged(Actor a_actor, int a_oldParent, int a_newParent)
	{
		if (OnParentChanged != null)
		{
			((Callback<object, int, int>)(object)OnParentChanged).Invoke((object)a_actor, a_oldParent, a_newParent);
		}
	}

	public unsafe void LoadLevel_Pre(LevelData a_data, LevelData.Level a_level, GridManager.Grid a_grid)
	{
		//IL_004f: Expected I4, but got Obj
		//IL_0067: Expected VT, but got I4
		//IL_0070: Expected VT, but got I4
		//IL_007d: Expected VT, but got Obj
		//IL_008b: Expected VT, but got I4
		//IL_009d: Expected VT, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F2A299]");
		bool flag = (nint)0 != 0;
		bool flag2 = (byte)(int)a_data.m_actorData != 0;
		FootprintModule.Component component = (FootprintModule.Component)0;
		List<LevelData.ActorData>.Enumerator enumerator = (List<LevelData.ActorData>.Enumerator)0;
		List<LevelData.ActorData>.Enumerator enumerator2 = (List<LevelData.ActorData>.Enumerator)a_data.m_actorData;
		List<LevelData.ActorData>.Enumerator enumerator3 = default;
		if (enumerator3.MoveNext())
		{
			List<LevelData.ActorData>.Enumerator enumerator4 = (List<LevelData.ActorData>.Enumerator)0;
			List<UID> deletedSourceActors = m_deletedSourceActors;
			List<LevelData.ActorData>.Enumerator enumerator5 = (List<LevelData.ActorData>.Enumerator)(&enumerator3);
			throw new NullReferenceException();
		}
	}

	public unsafe void LoadLevel_Post(LevelData a_data, LevelData.Level a_level, GridManager.Grid a_grid)
	{
		//IL_004c: Expected VT, but got I4
		//IL_005e: Expected VT, but got Ref
		//IL_02f8: Expected VT, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F2A29A]");
		bool flag = (nint)0 != 0;
		List<LevelData.ActorData> actorData = a_data.m_actorData;
		LevelData.Level level2 = default;
		LevelData.Level level = level2;
		List<LevelData.ActorData>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			List<LevelData.ActorData>.Enumerator enumerator2 = (List<LevelData.ActorData>.Enumerator)0;
			List<UID> deletedSourceActors = m_deletedSourceActors;
			List<LevelData.ActorData>.Enumerator enumerator3 = (List<LevelData.ActorData>.Enumerator)(&enumerator);
			throw new NullReferenceException();
		}
		List<LevelData.ZoneData>.Enumerator enumerator4 = default;
		if (enumerator4.MoveNext())
		{
			LevelData.ZoneData zoneData = null;
			List<UID> deletedSourceActors2 = m_deletedSourceActors;
			List<LevelData.ZoneData>.Enumerator enumerator5 = (List<LevelData.ZoneData>.Enumerator)(&enumerator4);
			throw new NullReferenceException();
		}
	}

	public unsafe void ClearDeletedStaticActors()
	{
		//IL_0044: Expected Obj, but got Ref
		//IL_0062: Expected Obj, but got I
		//IL_0098: Expected Obj, but got I
		//IL_00c9: Expected VT, but got I
		//IL_0108: Expected VT, but got I
		//IL_0178: Expected Obj, but got I
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Expected Obj, but got Unknown
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_0199: Expected Obj, but got Unknown
		//IL_036e: Expected Obj, but got I
		//IL_0430: Expected Obj, but got I4
		//IL_0438: Expected Obj, but got Ref
		//IL_0328: Expected Obj, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
		object obj = default;
		bool flag = obj == null;
		List<LevelData.ZoneData>.Enumerator enumerator = default;
		Dictionary<LevelData.Level, GridManager.Grid> dictionary = (Dictionary<LevelData.Level, GridManager.Grid>)(&enumerator);
		if (!flag)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v139 @ rax_v13+78]");
			dictionary = (Dictionary<LevelData.Level, GridManager.Grid>)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v139 @ rax_v13+78]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v139 @ rax_v13+78]");
				Dictionary<LevelData.Level, GridManager.Grid>.ValueCollection values = ((Dictionary<LevelData.Level, GridManager.Grid>)0).Values;
				if (values != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v283 @ rax_v25 (System.Collections.Generic.Dictionary`2<Core.Level.LevelData+Level, Core.Grids.GridManager+Grid>+ValueCollection<Core.Level.LevelData+Level, Core.Grids.GridManager+Grid>)+10]");
					enumerator = (List<LevelData.ZoneData>.Enumerator)0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v283 @ rax_v25 (System.Collections.Generic.Dictionary`2<Core.Level.LevelData+Level, Core.Grids.GridManager+Grid>+ValueCollection<Core.Level.LevelData+Level, Core.Grids.GridManager+Grid>)+10]");
					if ((nint)0 != 0)
					{
						Dictionary<LevelData.Level, GridManager.Grid> dictionary2 = null;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v283 @ rax_v25 (System.Collections.Generic.Dictionary`2<Core.Level.LevelData+Level, Core.Grids.GridManager+Grid>+ValueCollection<Core.Level.LevelData+Level, Core.Grids.GridManager+Grid>)+10]");
						List<LevelData.ZoneData>.Enumerator enumerator2 = (List<LevelData.ZoneData>.Enumerator)0;
						object obj2 = default;
						object obj3 = default;
						object obj5 = default;
						List<object> list = default;
						List<Actor>.Enumerator enumerator3 = default;
						List<Actor>.Enumerator enumerator4 = default;
						List<Actor>.Enumerator enumerator5 = default;
						AssetManager assetManager = default;
						List<LevelData.ActorData>.Enumerator enumerator6 = default;
						List<LevelData.ZoneData>.Enumerator enumerator7 = default;
						List<LevelData.ZoneData>.Enumerator enumerator8 = default;
						while (obj2 != null)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v518 @ stack_-108_v7+2C]");
							if (obj3 == null)
							{
								object obj4 = obj5;
								object obj8;
								bool flag2;
								do
								{
									object obj6 = obj4;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v518 @ stack_-108_v7+20]");
									if ((nint)obj6 < 0)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v518 @ stack_-108_v7+18]");
										object obj7 = 0;
										obj8 = obj4 + 1;
										object obj9 = obj4 * 2;
										dictionary = (Dictionary<LevelData.Level, GridManager.Grid>)(object)(obj4 + obj9);
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v945 @ r8_v34+20+v946 @ rcx_v27 (System.Collections.Generic.Dictionary`2<Core.Level.LevelData+Level, Core.Grids.GridManager+Grid>)*8]");
										flag2 = (nint)0 < (nint)0;
										obj4 = obj8;
										continue;
									}
									Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
									ActorManager instance = SingletonManager<ActorManager>.Instance;
									bool flag3 = (object)instance == null;
									dictionary = (Dictionary<LevelData.Level, GridManager.Grid>)0;
									if (!flag3)
									{
										bool flag4 = instance.m_actors == null;
										List<object> actors = (List<object>)(object)instance.m_actors;
										if (!flag4)
										{
											Dictionary<int, Actor>.ValueCollection values2 = instance.m_actors.Values;
											bool flag5 = list == null;
											actors = (List<object>)(object)instance.m_actors;
											if (!flag5)
											{
												list.InsertRange(list._size, values2);
												bool flag6 = list == null;
												actors = list;
												if (!flag6)
												{
													if (enumerator3.MoveNext())
													{
														object obj10 = 0;
														HashSet<UID> hashSet = (HashSet<UID>)(&enumerator3);
														throw new NullReferenceException();
													}
													bool flag7 = enumerator4.MoveNext();
													bool flag8 = enumerator5.MoveNext();
													return;
												}
												throw new NullReferenceException();
											}
											throw new NullReferenceException();
										}
										dictionary = (Dictionary<LevelData.Level, GridManager.Grid>)(object)actors;
										throw new NullReferenceException();
									}
									throw new NullReferenceException();
								}
								while (flag2);
								Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180014ED0");
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v725 @ stack_-F8_v28+10]");
								LevelData levelSOByLevelIndex = assetManager.GetLevelSOByLevelIndex(0);
								dictionary = (Dictionary<LevelData.Level, GridManager.Grid>)(object)typeof(UnityEngine.Object);
								bool flag9 = (object)levelSOByLevelIndex == null;
								obj5 = obj8;
								if (flag9)
								{
									continue;
								}
								bool flag10 = ((UnityEngine.Object)levelSOByLevelIndex).m_CachedPtr == (IntPtr)0;
								obj5 = obj8;
								dictionary = (Dictionary<LevelData.Level, GridManager.Grid>)(object)typeof(UnityEngine.Object);
								if (!flag10)
								{
									LevelData levelData = null;
									if (enumerator6.MoveNext())
									{
										Dictionary<LevelData.Level, GridManager.Grid> dictionary3 = null;
										throw new NullReferenceException();
									}
									if (enumerator7.MoveNext())
									{
										Dictionary<LevelData.Level, GridManager.Grid> dictionary3 = null;
										throw new NullReferenceException();
									}
									obj5 = obj8;
									dictionary2 = null;
									enumerator2 = enumerator8;
									dictionary = (Dictionary<LevelData.Level, GridManager.Grid>)(&enumerator7);
								}
								continue;
							}
							System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
							dictionary = null;
							break;
						}
						throw new NullReferenceException();
					}
					throw new NullReferenceException();
				}
				throw new NullReferenceException();
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	private unsafe int CreateNewActor(LevelData.ActorData a_actorData, LevelData.Level a_level)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_0523: Expected Obj, but got I4
		//IL_0542: Expected I, but got Obj
		//IL_056f: Expected Obj, but got I
		//IL_0582: Expected Obj, but got VT
		//IL_0598: Expected Obj, but got I
		//IL_0075: Expected VT, but got Ref
		//IL_00c0: Expected I4, but got I8
		//IL_00f4: Expected VT, but got Ref
		//IL_01cc: Expected I, but got Obj
		//IL_04fe: Expected VT, but got Ref
		//IL_029d: Expected I, but got Obj
		//IL_02a5: Expected I, but got Obj
		//IL_02b5: Expected Obj, but got I
		//IL_02f1: Expected Obj, but got I
		//IL_0316: Expected Obj, but got I4
		//IL_03aa: Expected VT, but got Ref
		//IL_03b3: Expected Ref, but got VT
		//IL_03c1: Expected VT, but got Ref
		//IL_03cf: Expected Ref, but got VT
		//IL_038d: Expected I, but got Obj
		//IL_061b: Expected Obj, but got Ref
		//IL_0629: Expected Obj, but got Ref
		//IL_03f9: Expected VT, but got Ref
		//IL_044c: Expected VT, but got Ref
		object obj2 = default;
		object obj = (object)(&obj2);
		_ = 0;
		_ = 0;
		_ = 0;
		obj = 0;
		_ = 0;
		_ = 0;
		nint num = (nint)typeof(Vector3);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v355 @ rax_v8 (Il2CppClass<UnityEngine.Vector3>)+B8]");
		nint num2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v356 @ rcx_v7 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
		nint num3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_actorData @ rdx (Core.Level.LevelData+ActorData)+3C]");
		object obj3 = num3 + 0;
		object obj4 = Vector3.zeroVector + a_actorData.Position;
		_ = Vector3.zeroVector;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_actorData @ rdx (Core.Level.LevelData+ActorData)+10]");
		ActorType actorType = (ActorType)0;
		string text = "";
		string a_name;
		if ("" != null)
		{
			bool flag = text._stringLength > 0;
			a_name = "";
			if (flag)
			{
				goto IL_05a6;
			}
		}
		a_name = ((ScriptableObjectWithGUID)actorType).m_threadSafeName;
		goto IL_05a6;
		IL_04a8:
		Actor actor;
		PositionModule.Component component = PositionModule.Component.Components.Get(actor.m_id);
		PositionModule.Component component2 = default;
		component2.ResampleY();
		object obj5 = default;
		PositionModule.Component.Components.Commit((PositionModule.Component)(&obj5));
		return actor.m_id;
		IL_05e1:
		PropActorType propActorType;
		if ((object)propActorType != null && ((UnityEngine.Object)propActorType).m_CachedPtr != (IntPtr)0)
		{
			propActorType.ClearTerrainPlacement(actor.m_id);
			nint num4 = unchecked((nint)null);
		}
		_ = a_actorData.Heading;
		FootprintModule.Component component3 = (FootprintModule.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 48));
		((FootprintModule.Component*)component3)->UpdateRotation();
		FootprintModule.Component component4 = (FootprintModule.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 48));
		((FootprintModule.Component*)component4)->Commit();
		_ = 0;
		_ = 0;
		object obj6 = (object)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 64));
		object obj7 = (object)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 80));
		Quaternion.Internal_FromEulerRad_Injected(ref *(Vector3*)obj7, out *(Quaternion*)obj6);
		Quaternion a_rotation = (Quaternion)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 64));
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-40]");
		_ = 0;
		RotationModule.Component.SetRotation(actor.m_id, a_rotation);
		bool flag2 = default;
		PositionModule.Component.SetPosition(actor.m_id, (PositionModule.Component.LevelPosition)(&component2), a_updateGrid: true, a_sampleY: false, flag2);
		if ((object)propActorType != null && ((UnityEngine.Object)propActorType).m_CachedPtr != (IntPtr)0)
		{
			propActorType.RefreshTerrainPlacement(actor.m_id);
		}
		goto IL_04a8;
		IL_05a6:
		int nextFreeId = GetNextFreeId();
		actorType.BeforeCreateInternal((PositionModule.Component.LevelPosition)(&component2), false, 0);
		actor = new Actor(a_name, nextFreeId);
		AddActor(actor);
		RegisterActorType(actorType, actor);
		actor.Init(actorType, -1);
		PositionModule.Component.SetPosition(actor.m_id, (PositionModule.Component.LevelPosition)(&component2), a_updateGrid: false, a_sampleY: false, flag2);
		actor.OnCreated(a_callOnCreated: true);
		actor.m_actorType.InitChildren(actor, a_dontAddNonChildSubActors: false, a_newGhostObject: false, flag2 ? 1 : 0);
		if (OnActorCreated != null)
		{
			((Callback<object>)(object)OnActorCreated).Invoke((object)actor);
		}
		UID instanceUID = a_actorData.InstanceUID;
		actor.StaticUID = instanceUID;
		ActorUtils.ApplyComponentOverrides(actor, a_actorData.InitialComponentData);
		PropActorType propActorType2;
		if (a_actorData.Heading != LevelData.EHeading.Heading_0)
		{
			ActorType actorType2 = actor.m_actorType;
			nint num5 = (nint)actorType2;
			if (actorType2.CanRotate)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180794F80");
				if (((ComponentCollection<FootprintModule.Component>)(object)typeof(FootprintModule)).TryGet(actor.m_id, out System.Runtime.CompilerServices.Unsafe.As<object, FootprintModule.Component>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 48))))
				{
					ActorType actorType3 = actor.m_actorType;
					nint num4;
					if ((object)actor.m_actorType == null)
					{
						propActorType = null;
						num4 = 0;
						goto IL_05e1;
					}
					nint num6 = (nint)typeof(PropActorType);
					num4 = (nint)actorType3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v918 @ r8_v26 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
					object obj8 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v422 @ r9_v15 (Il2CppMethodInfo)+130]");
					nint num7 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v918 @ r8_v26 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
					if (num7 >= 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v422 @ r9_v15 (Il2CppMethodInfo)+C8]");
						object obj9 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v992 @ rax_v106+FFFFFFF8+v920 @ rax_v102*8]");
						bool flag3 = 0 == (nint)typeof(PropActorType);
						propActorType2 = (PropActorType)1;
						if (flag3)
						{
							goto IL_05ba;
						}
					}
					propActorType2 = null;
					goto IL_05ba;
				}
			}
		}
		goto IL_04a8;
		IL_05ba:
		bool flag4 = (object)propActorType2 == null;
		propActorType = null;
		if (!flag4)
		{
			propActorType = (PropActorType)actor.m_actorType;
		}
		goto IL_05e1;
	}

	private unsafe static void ApplyActorData(Actor a_actor, LevelData.ActorData a_data, LevelData.Level a_level)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_040e: Expected Obj, but got I4
		//IL_0057: Expected I, but got Obj
		//IL_005f: Expected I, but got Obj
		//IL_006f: Expected Obj, but got I
		//IL_0483: Expected VT, but got Obj
		//IL_00ab: Expected Obj, but got I
		//IL_00d0: Expected Obj, but got I4
		//IL_00f6: Expected VT, but got Obj
		//IL_04b2: Expected I4, but got VT
		//IL_04ef: Expected I, but got Obj
		//IL_051c: Expected Obj, but got I
		//IL_0133: Expected I4, but got VT
		//IL_029a: Expected VT, but got Ref
		//IL_01a7: Expected I, but got Obj
		//IL_015d: Expected I, but got Obj
		//IL_0240: Expected VT, but got Ref
		//IL_0249: Expected Ref, but got VT
		//IL_0257: Expected VT, but got Ref
		//IL_0265: Expected Ref, but got VT
		//IL_0282: Expected VT, but got Ref
		//IL_03ea: Expected VT, but got Ref
		//IL_03f8: Expected Ref, but got VT
		object obj2 = default;
		object obj = (object)(&obj2);
		obj = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		ActorType actorType = a_actor.m_actorType;
		PropActorType propActorType;
		if ((object)a_actor.m_actorType == null)
		{
			propActorType = null;
			goto IL_049b;
		}
		nint num = (nint)typeof(PropActorType);
		nint num2 = (nint)actorType;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v247 @ r8_v16 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
		object obj3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v163 @ r9_v4 (Il2CppMethodInfo)+130]");
		nint num3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v247 @ r8_v16 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
		PropActorType propActorType2;
		if (num3 >= 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v163 @ r9_v4 (Il2CppMethodInfo)+C8]");
			object obj4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v307 @ rax_v78+FFFFFFF8+v249 @ rax_v74*8]");
			bool flag = 0 == (nint)typeof(PropActorType);
			propActorType2 = (PropActorType)1;
			if (flag)
			{
				goto IL_0466;
			}
		}
		propActorType2 = null;
		goto IL_0466;
		IL_0466:
		bool flag2 = (object)propActorType2 == null;
		LevelData.Level level = (LevelData.Level)typeof(PropActorType);
		propActorType = null;
		if (!flag2)
		{
			level = (LevelData.Level)typeof(PropActorType);
			propActorType = (PropActorType)a_actor.m_actorType;
		}
		goto IL_049b;
		IL_049b:
		bool flag3 = (object)propActorType == null;
		bool flag4 = (byte)(int)level != 0;
		if (!flag3)
		{
			bool flag5 = ((UnityEngine.Object)propActorType).m_CachedPtr == (IntPtr)0;
			flag4 = (byte)(int)level != 0;
			if (!flag5)
			{
				propActorType.ClearTerrainPlacement(a_actor.m_id);
				num2 = unchecked((nint)null);
				flag4 = true;
			}
		}
		if (a_data.Heading != LevelData.EHeading.Heading_0)
		{
			ActorType actorType2 = a_actor.m_actorType;
			nint num4 = (nint)actorType2;
			if (actorType2.CanRotate)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180794F80");
				if (((ComponentCollection<FootprintModule.Component>)(object)typeof(FootprintModule)).TryGet(a_actor.m_id, out System.Runtime.CompilerServices.Unsafe.As<object, FootprintModule.Component>(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 16))))
				{
					_ = a_data.Heading;
					FootprintModule.Component component = (FootprintModule.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 16));
					((FootprintModule.Component*)component)->UpdateRotation();
					FootprintModule.Component component2 = (FootprintModule.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 16));
					((FootprintModule.Component*)component2)->Commit();
					Vector3 euler = default;
					Quaternion.Internal_FromEulerRad_Injected(ref euler, out Quaternion ret);
					RotationModule.Component.SetRotation(a_actor.m_id, (Quaternion)(&ret));
				}
			}
		}
		nint num5 = (nint)typeof(Vector3);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v722 @ rax_v16 (Il2CppClass<UnityEngine.Vector3>)+B8]");
		nint num6 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v723 @ rcx_v14 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
		nint num7 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_data @ rdx (Core.Level.LevelData+ActorData)+3C]");
		object obj5 = num7 + 0;
		PositionModule.Component.LevelPosition a_position = (PositionModule.Component.LevelPosition)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 112));
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-80]");
		_ = 0;
		bool a_force = default;
		PositionModule.Component.SetPosition(a_actor.m_id, a_position, a_updateGrid: false, a_sampleY: true, a_force);
		bool flag6 = (object)propActorType == null;
		PropActorType propActorType3 = (PropActorType)(object)typeof(UnityEngine.Object);
		if (!flag6)
		{
			bool flag7 = ((UnityEngine.Object)propActorType).m_CachedPtr == (IntPtr)0;
			propActorType3 = (PropActorType)(object)typeof(UnityEngine.Object);
			if (!flag7)
			{
				propActorType.RefreshTerrainPlacement(a_actor.m_id);
				propActorType3 = propActorType;
			}
		}
		if (VehicleModule.Component.Components != null)
		{
			if (!((ComponentCollection<VehicleModule.Component>)(object)propActorType3).TryGet(a_actor.m_id, out System.Runtime.CompilerServices.Unsafe.As<object, VehicleModule.Component>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 112))))
			{
				return;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-4C]");
			if ((nint)0 == 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-4B]");
				if ((nint)0 == 0)
				{
					return;
				}
			}
			_ = 0;
			VehicleModule.Component component3 = (VehicleModule.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 112));
			((VehicleModule.Component*)component3)->Commit();
			return;
		}
		throw new NullReferenceException();
	}

	private unsafe void CreateNewZoneActor(LevelData.ZoneData a_zoneData, LevelData.Level a_level)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_0345: Expected Obj, but got I4
		//IL_0027: Expected Obj, but got I
		//IL_003b: Expected Obj, but got I
		//IL_0397: Expected I, but got Obj
		//IL_008b: Expected VT, but got Ref
		//IL_0111: Expected I4, but got I8
		//IL_0124: Expected VT, but got Ref
		//IL_0235: Expected Obj, but got I4
		//IL_0248: Expected VT, but got Ref
		//IL_0328: Expected Obj, but got I4
		object obj2 = default;
		object obj = (object)(&obj2);
		_ = 0;
		_ = 0;
		obj = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		List<Vector2Int> a_list = null;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180005E60");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_zoneData @ rdx (Core.Level.LevelData+ZoneData)+30]");
		int filledPoints = ((ExpandableGrid<bool>)0).GetFilledPoints(a_list);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_zoneData @ rdx (Core.Level.LevelData+ZoneData)+10]");
		ActorType actorType = (ActorType)0;
		nint num = (nint)typeof(Vector3);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v439 @ rax_v9 (Il2CppClass<UnityEngine.Vector3>)+B8]");
		nint num2 = 0;
		string text = "";
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v440 @ rcx_v7 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
		_ = 0;
		string text2;
		if ("" != null)
		{
			bool flag = text._stringLength > 0;
			text2 = "";
			if (flag)
			{
				goto IL_03c2;
			}
		}
		text2 = ((ScriptableObjectWithGUID)actorType).m_threadSafeName;
		goto IL_03c2;
		IL_03c2:
		int nextFreeId = GetNextFreeId();
		PositionModule.Component.LevelPosition a_targetPosition = (PositionModule.Component.LevelPosition)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 112));
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-80]");
		_ = 0;
		actorType.BeforeCreateInternal(a_targetPosition, false, 0);
		string a_name = text2;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+118]");
		Actor actor = new Actor(a_name, 0);
		AddActor(actor);
		RegisterActorType(actorType, actor);
		actor.Init(actorType, -1);
		PositionModule.Component.LevelPosition a_position = (PositionModule.Component.LevelPosition)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 112));
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-80]");
		_ = 0;
		bool flag2 = default;
		PositionModule.Component.SetPosition(actor.m_id, a_position, a_updateGrid: false, a_sampleY: false, flag2);
		actor.OnCreated(a_callOnCreated: true);
		actor.m_actorType.InitChildren(actor, a_dontAddNonChildSubActors: false, a_newGhostObject: false, flag2 ? 1 : 0);
		if (OnActorCreated != null)
		{
			((Callback<object>)(object)OnActorCreated).Invoke((object)actor);
		}
		UID instanceUID = a_zoneData.InstanceUID;
		actor.StaticUID = instanceUID;
		if (FootprintModule.Component.Components != null)
		{
			bool flag3 = ((ComponentCollection<FootprintModule.Component>)(object)typeof(FootprintModule)).TryGet(actor.m_id, out System.Runtime.CompilerServices.Unsafe.As<object, FootprintModule.Component>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 16)));
			obj = 1;
			FootprintModule.Component a_comp = (FootprintModule.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 112));
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-10]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+10]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+20]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+30]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+40]");
			_ = 0;
			FootprintModule.Component.Components.Commit(a_comp);
			if (PositionModule.Component.Components != null)
			{
				ref PositionModule.Component a_outComponent = ref System.Runtime.CompilerServices.Unsafe.As<object, PositionModule.Component>(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 80));
				bool flag4 = ((ComponentCollection<PositionModule.Component>)(object)typeof(PositionModule)).TryGet(actor.m_id, out a_outComponent);
				bool flag5 = ((ComponentCollection<PositionModule.Component>)(object)typeof(PositionModule)).TryGet(actor.m_id, out a_outComponent);
				ref PositionModule.Component a_posC = default;
				ref FootprintModule.Component a_footprintC = default;
				bool a_force = default;
				((GridManager)flag5).MoveActor(actor.m_actorType, a_level, a_level, flag2 ? 1 : 0, ref a_posC, ref a_footprintC, a_force);
				return;
			}
		}
		throw new NullReferenceException();
	}

	private unsafe bool GetActorWithStaticUID(UID a_uid, out Actor a_actor)
	{
		//IL_000e: Invalid comparison between VT and I4
		//IL_0233: Expected I4, but got Obj
		//IL_0140: Expected Obj, but got I
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Expected Obj, but got Unknown
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Expected Obj, but got Unknown
		//IL_01b5: Expected VT, but got I
		ref Actor reference;
		if (a_uid != (UID)(object)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_uid @ rdx (Core.Utils.UID)+18]");
			if ((nint)0 == 2)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_uid @ rdx (Core.Utils.UID)+20]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_uid @ rdx (Core.Utils.UID)+28]");
					if ((nint)0 > (nint)0)
					{
						Dictionary<int, Actor>.ValueCollection values = m_actors.Values;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v334 @ rax_v31 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Actor>+ValueCollection<System.Int32, Core.Actors.Actor>)+10]");
						if ((nint)0 == 0)
						{
							NullReferenceException ex = new NullReferenceException();
							return (byte)(int)ex != 0;
						}
						object obj = default;
						object obj2 = default;
						object obj4 = default;
						object obj9 = default;
						while (true)
						{
							if (obj != null)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v137 @ stack_-38_v12+2C]");
								if (obj2 == null)
								{
									object obj3 = obj4;
									while (true)
									{
										object obj5 = obj3;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v137 @ stack_-38_v12+20]");
										if ((nint)obj5 < 0)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v137 @ stack_-38_v12+18]");
											object obj6 = 0;
											obj4 = obj3 + 1;
											object obj7 = obj3 * 2;
											object obj8 = obj3 + obj7;
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v291 @ r9_v13+20+v787 @ rcx_v21*8]");
											bool flag = (nint)0 < (nint)0;
											obj3 = obj4;
											if (flag)
											{
												continue;
											}
											goto IL_01a0;
										}
										break;
									}
									break;
								}
								System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
								Dictionary<int, Actor> dictionary = null;
							}
							throw new NullReferenceException();
							IL_01a0:
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v279 @ stack_-28_v15+10]");
							if ((UID)0 == a_uid)
							{
								reference = ref *(Actor*)obj9;
								return true;
							}
						}
					}
				}
			}
		}
		reference = ref *(Actor*)null;
		return false;
	}

	public unsafe void CreateLevel(LevelData.Level a_level, LevelData a_data)
	{
		//IL_005e: Expected VT, but got Obj
		//IL_006c: Expected VT, but got I4
		//IL_0075: Expected VT, but got I4
		//IL_007e: Expected VT, but got I4
		//IL_0090: Expected VT, but got Obj
		//IL_00b8: Expected VT, but got Ref
		//IL_02e6: Expected VT, but got I4
		//IL_02f9: Expected VT, but got Obj
		//IL_030b: Expected VT, but got Ref
		//IL_0864: Expected Obj, but got I4
		//IL_086c: Expected VT, but got Ref
		//IL_092f: Expected Obj, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F2A2A0]");
		bool flag = (nint)0 != 0;
		LevelData levelData = default;
		List<LevelData.ActorData> actorData = levelData.m_actorData;
		List<LevelData.ActorData>.Enumerator enumerator = (List<LevelData.ActorData>.Enumerator)levelData.m_actorData;
		List<LevelData.ActorData>.Enumerator enumerator2 = (List<LevelData.ActorData>.Enumerator)0;
		List<LevelData.ActorData>.Enumerator enumerator3 = (List<LevelData.ActorData>.Enumerator)0;
		List<Core.Level.InitData.LevelInitData>.Enumerator enumerator4 = (List<Core.Level.InitData.LevelInitData>.Enumerator)0;
		LevelData.ActorData actorData2 = null;
		List<LevelData.ActorData>.Enumerator enumerator5 = (List<LevelData.ActorData>.Enumerator)levelData.m_actorData;
		LevelData.ActorData actorData3 = null;
		int version = actorData._version;
		int num = 0;
		List<LevelData.ActorData>.Enumerator enumerator6 = default;
		if (enumerator6.MoveNext())
		{
			List<LevelData.ActorData>.Enumerator enumerator7 = (List<LevelData.ActorData>.Enumerator)(&enumerator6);
			throw new NullReferenceException();
		}
		List<LevelData.ZoneData>.Enumerator enumerator8 = default;
		LevelData.Level a_level2 = default;
		while (enumerator8.MoveNext())
		{
			CreateNewZoneActor(null, a_level2);
		}
		List<LevelData.StorageData> storage = levelData.m_storage;
		List<LevelData.ActorData>.Enumerator enumerator9 = (List<LevelData.ActorData>.Enumerator)0;
		ItemActorType itemActorType = null;
		List<LevelData.StorageData>.Enumerator enumerator10 = (List<LevelData.StorageData>.Enumerator)levelData.m_storage;
		List<LevelData.StorageData>.Enumerator enumerator11 = default;
		if (enumerator11.MoveNext())
		{
			ItemActorType itemActorType2 = null;
			List<LevelData.StorageData>.Enumerator enumerator12 = (List<LevelData.StorageData>.Enumerator)(&enumerator11);
			throw new NullReferenceException();
		}
		List<Core.Level.InitData.LevelInitData.Group>.Enumerator enumerator13 = default;
		if (enumerator13.MoveNext())
		{
			object obj = 0;
			List<LevelData.StorageData>.Enumerator enumerator12 = (List<LevelData.StorageData>.Enumerator)(&enumerator13);
			throw new NullReferenceException();
		}
		GlobalVars_Actors globalVars_Actors = GlobalVariableManager.Get<GlobalVars_Actors>();
		List<LevelData.TownieData>.Enumerator enumerator14 = default;
		if (enumerator14.MoveNext())
		{
			LevelData.TownieData townieData = null;
			ArrayTypeMismatchException ex = (ArrayTypeMismatchException)(&enumerator14);
			throw new NullReferenceException();
		}
	}

	public unsafe void CreateLevel_OnLoad(LevelData.Level a_level, LevelData a_data)
	{
		//IL_0019: Expected Obj, but got I4
		//IL_0021: Expected VT, but got Ref
		List<Core.Level.InitData.LevelInitData.Group>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			List<Core.Level.InitData.LevelInitData.Group>.Enumerator enumerator2 = (List<Core.Level.InitData.LevelInitData.Group>.Enumerator)(&enumerator);
			throw new NullReferenceException();
		}
	}

	private void AddActor(Actor a_actor)
	{
		//IL_007b: Expected Obj, but got I
		bool flag = ((Dictionary<int, object>)(object)m_actors).TryInsert(a_actor.m_id, (object)a_actor, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
		if (NetworkState.IsOnlineCoopHost)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180012130");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v86 @ rax_v10+D0]");
			bool flag2 = ((HashSet<int>)0).AddIfNotPresent(a_actor.m_id);
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 147 Invalid \"Jump target not found in method: 0x180D0DF70\"");
		throw new NullReferenceException();
	}

	public void UpdateStaticActor(Actor a_actor)
	{
		//IL_0025: Invalid comparison between VT and I4
		UID staticUID = a_actor.m_staticUID;
		if (a_actor.m_staticUID == (UID)(object)0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ rbx_v2 (Core.Utils.UID)+18]");
		if ((nint)0 != 2)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ rbx_v2 (Core.Utils.UID)+20]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ rbx_v2 (Core.Utils.UID)+28]");
			if ((nint)0 > (nint)0)
			{
				bool flag = ((Dictionary<UID, object>)(object)m_uidToActors).TryInsert(a_actor.m_staticUID, (object)a_actor, System.Collections.Generic.InsertionBehavior.None);
			}
		}
	}

	private void RemoveActor(Actor a_actor)
	{
		//IL_003d: Invalid comparison between VT and I4
		bool flag = m_actors.Remove(a_actor.m_id);
		UID staticUID = a_actor.m_staticUID;
		if (a_actor.m_staticUID == (UID)(object)0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v68 @ rbx_v2 (Core.Utils.UID)+18]");
		if ((nint)0 != 2)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v68 @ rbx_v2 (Core.Utils.UID)+20]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v68 @ rbx_v2 (Core.Utils.UID)+28]");
			if ((nint)0 > (nint)0 && ((Dictionary<UID, object>)(object)m_uidToActors).TryGetValue(a_actor.m_staticUID, out object value) && value == a_actor)
			{
				bool flag2 = ((Dictionary<UID, object>)(object)m_uidToActors).Remove(a_actor.m_staticUID);
			}
		}
	}

	private void RegisterActorType(ActorType a_type, Actor a_actor)
	{
		//IL_007f: Expected I, but got Obj
		//IL_0087: Expected I, but got Obj
		//IL_0097: Expected Obj, but got I
		//IL_010b: Expected I, but got Obj
		//IL_011b: Expected Obj, but got I
		//IL_023b: Expected I, but got Obj
		//IL_024b: Expected Obj, but got I
		//IL_00d3: Expected Obj, but got I
		//IL_0157: Expected Obj, but got I
		//IL_0287: Expected Obj, but got I
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Expected Obj, but got Unknown
		//IL_01ca: Expected Obj, but got I4
		//IL_01d3: Expected Obj, but got I4
		//IL_01fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Expected Obj, but got Unknown
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Expected Obj, but got Unknown
		HashSet<int> value = null;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180006AD0");
		bool flag = ((Dictionary<object, object>)(object)m_actorsByType).TryInsert((object)a_type, (object)value, System.Collections.Generic.InsertionBehavior.None);
		object obj = ((Dictionary<object, object>)(object)m_actorsByType).get_Item((object)a_type);
		bool flag2 = ((HashSet<int>)obj).AddIfNotPresent(a_actor.m_id);
		if ((object)a_type == null)
		{
			return;
		}
		nint num = (nint)typeof(AgentActorType);
		nint num2 = (nint)a_type;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v286 @ rdx_v11 (Il2CppClass<Core.Actors.Types.AgentActorType>)+130]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v83 @ r8_v10 (Il2CppClass<Core.Actors.ActorType>)+130]");
		nint num3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v286 @ rdx_v11 (Il2CppClass<Core.Actors.Types.AgentActorType>)+130]");
		if (num3 >= 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v83 @ r8_v10 (Il2CppClass<Core.Actors.ActorType>)+C8]");
			object obj3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v342 @ rax_v28+FFFFFFF8+v287 @ rax_v12*8]");
			if (0 == (nint)typeof(AgentActorType))
			{
				goto IL_0184;
			}
		}
		nint num4 = (nint)typeof(PlayerActorType);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v365 @ rdx_v21 (Il2CppClass<Core.Actors.Types.PlayerActorType>)+130]");
		object obj4 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v83 @ r8_v10 (Il2CppClass<Core.Actors.ActorType>)+130]");
		nint num5 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v365 @ rdx_v21 (Il2CppClass<Core.Actors.Types.PlayerActorType>)+130]");
		if (num5 >= 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v83 @ r8_v10 (Il2CppClass<Core.Actors.ActorType>)+C8]");
			object obj5 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v379 @ rax_v27+FFFFFFF8+v366 @ rax_v23*8]");
			if (0 == (nint)typeof(PlayerActorType))
			{
				goto IL_0184;
			}
		}
		nint num6 = (nint)typeof(TreasureActorType);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v302 @ rdx_v22 (Il2CppClass<Core.Actors.Treasure.TreasureActorType>)+130]");
		object obj6 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v83 @ r8_v10 (Il2CppClass<Core.Actors.ActorType>)+130]");
		nint num7 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v302 @ rdx_v22 (Il2CppClass<Core.Actors.Treasure.TreasureActorType>)+130]");
		HashSet<int> hashSet;
		if (num7 >= 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v83 @ r8_v10 (Il2CppClass<Core.Actors.ActorType>)+C8]");
			object obj7 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v305 @ rax_v26+FFFFFFF8+v304 @ rax_v25*8]");
			if (0 == (nint)typeof(TreasureActorType))
			{
				hashSet = m_treasures;
				goto IL_02c3;
			}
			return;
		}
		return;
		IL_02c3:
		bool flag3 = hashSet.AddIfNotPresent(a_actor.m_id);
		return;
		IL_0184:
		bool flag4 = m_agents.AddIfNotPresent(a_actor.m_id);
		EActorTag[] tags = a_type.m_tags;
		object obj8 = a_type.m_tags + 32;
		object obj9 = 0;
		object obj10 = 0;
		while (true)
		{
			if ((nint)obj9 < tags.Length)
			{
				if ((nint)obj8 == 18)
				{
					break;
				}
				obj10++;
				obj8 += 4;
				obj9 = obj10;
				continue;
			}
			return;
		}
		hashSet = m_emergencies;
		goto IL_02c3;
	}

	public Actor CreateActor(ActorType a_type, int a_parent = -1, bool bAutoAddToGrid = true, int a_specificId = -1)
	{
		int num = default;
		bool flag = num != -1;
		int a_id = num;
		if (!flag)
		{
			int nextFreeId = GetNextFreeId();
			a_id = nextFreeId;
		}
		if ((object)a_type != null)
		{
			Actor actor = new Actor(((ScriptableObjectWithGUID)a_type).m_threadSafeName, a_id);
			AddActor(actor);
			RegisterActorType(a_type, actor);
			if (actor != null)
			{
				actor.Init(a_type, a_parent);
				actor.OnCreated(a_callOnCreated: true, bAutoAddToGrid);
				if ((object)actor.m_actorType != null)
				{
					int a_rotation = default;
					actor.m_actorType.InitChildren(actor, a_dontAddNonChildSubActors: false, a_newGhostObject: false, a_rotation);
					if (OnActorCreated != null)
					{
						((Callback<object>)(object)OnActorCreated).Invoke((object)actor);
					}
					return actor;
				}
			}
		}
		return (Actor)(object)new NullReferenceException();
	}

	public unsafe void CreateAndLaunchActors(int a_sourceActor, ActorType a_type, PositionModule.Component.LevelPosition a_position, int a_quantity, float a_minRange, float a_maxRange, bool a_mustBeWalkable = true, float a_numFlips = -1f)
	{
		//IL_0027: Expected VT, but got Ref
		//IL_00ae: Expected VT, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
		if (a_position.m_localOffsetRotation == 0)
		{
		}
		GridManager gridManager = default;
		Vector3 vector2 = default;
		Vector3 vector = gridManager.GridToUnityWorldSpace(a_position.m_level, (Vector3)(&vector2));
		IntPtr intPtr = default;
		if ((nint)intPtr > 0)
		{
			Vector3 vector3 = default;
			float a_minRange2 = default;
			float a_maxRange2 = default;
			Vector3 a_startPosition = default;
			ref FluxOp_ItemLaunch a_outFlux = default;
			bool a_mustBeWalkable2 = default;
			float a_numFlips2 = default;
			do
			{
				Actor actor = CreateAndLaunchActor(a_sourceActor, a_type, (PositionModule.Component.LevelPosition)(&vector3), a_minRange2, a_maxRange2, a_startPosition, out a_outFlux, a_mustBeWalkable2, a_numFlips2);
			}
			while (intPtr != (IntPtr)0);
		}
	}

	public unsafe Actor CreateAndLaunchActor(int a_sourceActor, ActorType a_type, PositionModule.Component.LevelPosition a_position, float a_minRange, float a_maxRange, Vector3 a_startPosition, out FluxOp_ItemLaunch a_outFlux, bool a_mustBeWalkable = true, float a_numFlips = -1f)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_002a: Expected Obj, but got I
		//IL_00f1: Expected I4, but got I8
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Expected Obj, but got Unknown
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Expected Obj, but got Unknown
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Expected Obj, but got Unknown
		//IL_01bf: Expected Obj, but got I
		//IL_0574: Unknown result type (might be due to invalid IL or missing references)
		//IL_0579: Expected Obj, but got Unknown
		//IL_019d: Expected Obj, but got I
		//IL_05f3: Expected I, but got Obj
		//IL_0613: Unknown result type (might be due to invalid IL or missing references)
		//IL_0618: Expected Obj, but got Unknown
		//IL_062e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0633: Expected Obj, but got Unknown
		//IL_065e: Expected Obj, but got I
		//IL_0694: Expected Obj, but got I
		//IL_01f0: Expected Obj, but got I
		//IL_030c: Expected VT, but got Ref
		//IL_0268: Expected I4, but got I8
		//IL_0268: Expected VT, but got Ref
		//IL_0268: Expected Obj, but got I
		//IL_027c: Expected Obj, but got I
		//IL_028c: Expected Obj, but got I
		//IL_029c: Expected Obj, but got I
		//IL_0357: Expected I4, but got I8
		//IL_038b: Expected VT, but got Ref
		//IL_04d5: Expected I4, but got I8
		//IL_06de: Expected Obj, but got Ref
		//IL_06f9: Expected VT, but got Ref
		//IL_0728: Expected F4, but got I
		//IL_0728: Expected VT, but got Ref
		//IL_073c: Expected Obj, but got I
		object obj2 = default;
		object obj = (object)(&obj2);
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		UnityEngine.Random.GetRandomUnitCircle(out Vector2 output);
		Rando transitory = Rando.transitory;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+A8]");
		nint num = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+A0]");
		object obj3 = num - 0;
		int num2 = (int)(transitory._x << 11);
		int num3 = num2 ^ (int)transitory._x;
		transitory._x = transitory._y;
		transitory._y = transitory._z;
		transitory._z = transitory._w;
		int num4 = (int)transitory._w >> 11;
		int num5 = num4 ^ num3;
		int num6 = num5 >> 8;
		int num7 = num6 ^ (int)transitory._w;
		int num8 = (int)((int)(transitory._w = (uint)(num7 ^ num3)) & -2147483649L);
		Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"mulsd xmm0,qword ptr [184807E40h]\"");
		object obj4 = num8 * obj3;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+A0]");
		object obj5 = obj4 + 0;
		object obj6 = output * obj5;
		object obj8 = default;
		object obj7 = obj8 * obj5;
		Vector3 vector = ((a_position.m_localOffsetRotation != 0) ? a_position.<RotatedWorldPosition>k__BackingField : a_position.<RawWorldPosition>k__BackingField);
		object obj9;
		if (a_position.m_localOffsetRotation == 0)
		{
			Vector3 vector2 = a_position.<RawWorldPosition>k__BackingField;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ r9 (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
			obj9 = 0;
		}
		else
		{
			Vector3 vector2 = a_position.<RotatedWorldPosition>k__BackingField;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ r9 (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
			obj9 = 0;
		}
		object obj10 = obj6 + vector;
		object obj11 = obj9 + obj7;
		nint num9 = (nint)typeof(Vector3);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v664 @ rax_v23 (Il2CppClass<UnityEngine.Vector3>)+B8]");
		nint num10 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v665 @ rcx_v10 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
		object obj12 = 0 + obj11;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v665 @ rcx_v10 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
		_ = 0;
		object obj13 = Vector3.zeroVector + obj10;
		_ = a_position.m_level;
		_ = 0;
		_ = Vector3.zeroVector;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-80]");
		object obj14 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+C0]");
		bool flag = (nint)0 == 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-60]");
		object obj15 = 0;
		object obj17 = default;
		object obj16 = obj17;
		object obj18 = obj17;
		int num11 = default;
		if (!flag)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
			LevelData.Level level = a_position.m_level;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v368 @ rax_v80+88]");
			object obj19 = 0;
			Type[] array = Array.Empty<Type>();
			ref PositionModule.Component.LevelPosition posOut = ref System.Runtime.CompilerServices.Unsafe.As<object, PositionModule.Component.LevelPosition>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 64));
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-80]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-60]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v354 @ rdx_v26+20+v375 @ rcx_v53 (Core.Level.LevelData+Level)*8]");
			TerrainType[] a_ignoreTerrainTypes = default;
			bool a_noActorsInCell = default;
			int a_sourceActorId = default;
			bool flag2 = ((GridManager.Grid)0).TryGetNearestPathablePos((PositionModule.Component.LevelPosition)(&obj16), out posOut, PathFilter.WALKABLE, num11, a_ignoreTerrainTypes, a_noActorsInCell, a_sourceActorId, a_noProps: true, null);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-30]");
			obj14 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-20]");
			obj18 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-10]");
			obj15 = 0;
			obj16 = obj17;
		}
		string text = "";
		string a_name;
		if ("" != null)
		{
			bool flag3 = text._stringLength > 0;
			a_name = "";
			if (flag3)
			{
				goto IL_059e;
			}
		}
		a_name = ((ScriptableObjectWithGUID)a_type).m_threadSafeName;
		goto IL_059e;
		IL_059e:
		int nextFreeId = GetNextFreeId();
		a_type.BeforeCreateInternal((PositionModule.Component.LevelPosition)(&obj16), false, 0);
		Actor actor = new Actor(a_name, nextFreeId);
		AddActor(actor);
		RegisterActorType(a_type, actor);
		actor.Init(a_type, -1);
		PositionModule.Component.SetPosition(actor.m_id, (PositionModule.Component.LevelPosition)(&obj16), a_updateGrid: false, a_sampleY: true, (byte)num11 != 0);
		actor.OnCreated(a_callOnCreated: true);
		actor.m_actorType.InitChildren(actor, a_dontAddNonChildSubActors: false, a_newGhostObject: false, num11);
		if (OnActorCreated != null)
		{
			((Callback<object>)(object)OnActorCreated).Invoke((object)actor);
		}
		RotationModule.Component.RandomiseRotation(actor.m_id);
		Rando transitory2 = Rando.transitory;
		int num12 = (int)(transitory2._x << 11);
		int num13 = num12 ^ (int)transitory2._x;
		transitory2._x = transitory2._y;
		transitory2._y = transitory2._z;
		int num14 = (int)transitory2._w >> 11;
		int num15 = num14 ^ num13;
		transitory2._z = transitory2._w;
		int num16 = num15 >> 8;
		int num17 = num16 ^ (int)transitory2._w;
		int num18 = (int)((int)(transitory2._w = (uint)(num17 ^ num13)) & -2147483649L);
		if (num18 == 2147483647)
		{
			int num19 = transitory2.Next();
			num18 = num19;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"imul r8d\"");
		_ = 0;
		object obj20 = (object)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 80));
		Quaternion.Internal_FromEulerRad_Injected(ref *(Vector3*)(&output), out *(Quaternion*)obj20);
		Quaternion a_startRotation = (Quaternion)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 80));
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-50]");
		_ = 0;
		int id = actor.m_id;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+C8]");
		FluxOp_ItemLaunch fluxOp_ItemLaunch = FluxOp_ItemLaunch.From(id, (Vector3)(&output), a_startRotation, 0f);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+B8]");
		object obj21 = 0;
		obj21 = fluxOp_ItemLaunch;
		return actor;
	}

	public unsafe Actor CreateChildActorWithPosition(ActorType a_type, Vector3 a_worldPosition, Vector3 a_localOffsets, LevelData.Level a_level, int a_parent, Action<Actor> a_customInitFunction = null, string a_id = "", int a_specificId = -1, bool a_sampleY = false, bool a_deferCreationEvent = false, bool a_newGhostObject = false)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_03fa: Expected Obj, but got I
		//IL_0087: Expected I4, but got I8
		//IL_011a: Expected VT, but got Ref
		//IL_01bf: Expected Obj, but got I
		//IL_01eb: Expected VT, but got Ref
		//IL_0278: Expected VT, but got Ref
		object obj2 = default;
		object obj = (object)(&obj2);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+88]");
		string text = (string)0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+88]");
		if ((nint)0 == 0 || text._stringLength <= 0)
		{
			if ((object)a_type == null)
			{
				goto IL_03dc;
			}
			text = ((ScriptableObjectWithGUID)a_type).m_threadSafeName;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+90]");
		int a_id2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+90]");
		if ((nint)0 == -1)
		{
			int nextFreeId = GetNextFreeId();
			a_id2 = nextFreeId;
		}
		float num = a_localOffsets.z + a_worldPosition.z;
		object obj4 = default;
		object obj3 = obj4 + obj4;
		bool flag = FootprintModule.IsActorFootprintRotatable(-1, a_type);
		bool flag2 = !flag;
		int num2 = 0;
		if (!flag2)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180794F80");
			ComponentCollection<FootprintModule.Component> componentCollection = default;
			if (componentCollection == null)
			{
				goto IL_03dc;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+78]");
			FootprintModule.Component component = componentCollection.Get(0);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-60]");
			num2 = 0;
		}
		if ((object)a_type != null)
		{
			PositionModule.Component.LevelPosition a_targetPosition = (PositionModule.Component.LevelPosition)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 128));
			_ = a_worldPosition.x;
			a_type.BeforeCreateInternal(a_targetPosition, false, num2);
			Actor actor = new Actor(text, a_id2);
			AddActor(actor);
			RegisterActorType(a_type, actor);
			if (actor != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+78]");
				nint num3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+80]");
				actor.Init(a_type, (int)num3, (Action<Actor>)0);
				int id = actor.m_id;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+98]");
				float num4 = default;
				bool flag3 = default;
				PositionModule.Component.SetInitialPosition(id, (PositionModule.Component.LevelPosition)(&num4), a_updateGrid: false, a_sampleY: false, flag3);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+78]");
				if ((nint)0 > (nint)0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18074BAF0");
					ComponentCollection<RotationModule.Component> componentCollection2 = default;
					if (componentCollection2 == null)
					{
						goto IL_03dc;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+78]");
					RotationModule.Component component2 = componentCollection2.Get(0);
					RotationModule.Component component3 = default;
					Quaternion worldRotation = component3.WorldRotation;
					float num5 = default;
					RotationModule.Component.SetRotation(actor.m_id, (Quaternion)(&num5));
				}
				if (num2 != 0 && FootprintModule.IsActorFootprintRotatable(actor.m_id, a_type))
				{
					ActorUtils.SetRotationForChild(actor.m_id, num2);
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+A8]");
				bool a_callOnCreated = (byte)((nuint)0u ^ (nuint)1u) != 0;
				actor.OnCreated(a_callOnCreated);
				if ((object)actor.m_actorType != null)
				{
					actor.m_actorType.InitChildren(actor, a_dontAddNonChildSubActors: false, a_newGhostObject: false, flag3 ? 1 : 0);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+A8]");
					if ((nint)0 == 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+A0]");
						if ((nint)0 == 0 && OnActorCreated != null)
						{
							((Callback<object>)(object)OnActorCreated).Invoke((object)actor);
						}
					}
					return actor;
				}
			}
		}
		goto IL_03dc;
		IL_03dc:
		return (Actor)(object)new NullReferenceException();
	}

	public unsafe Actor CreateActorWithPosition(ActorType a_type, PositionModule.Component.LevelPosition a_position, int a_parent = -1, Action<Actor> a_customInitFunction = null, string a_id = "", int a_specificId = -1, bool a_sampleY = false, bool a_deferCreationEvent = false, bool a_newGhostObject = false, int a_rotation = 0)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_03fa: Expected Obj, but got I
		//IL_0089: Expected I4, but got I8
		//IL_0154: Expected VT, but got Ref
		//IL_0183: Expected Obj, but got I
		//IL_0198: Expected Obj, but got I
		//IL_01b1: Expected Obj, but got I
		//IL_01f0: Expected Obj, but got I
		//IL_04af: Expected VT, but got Ref
		//IL_0276: Expected VT, but got Ref
		object obj2 = default;
		object obj = (object)(&obj2);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+5F]");
		string text = (string)0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+5F]");
		if ((nint)0 == 0 || text._stringLength <= 0)
		{
			if ((object)a_type == null)
			{
				goto IL_03dc;
			}
			text = ((ScriptableObjectWithGUID)a_type).m_threadSafeName;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+67]");
		if ((nint)0 == -1)
		{
			int nextFreeId = GetNextFreeId();
		}
		int num;
		if (a_parent > 0 && FootprintModule.IsActorFootprintRotatable(-1, a_type))
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180794F80");
			ComponentCollection<FootprintModule.Component> componentCollection = default;
			if (componentCollection == null)
			{
				goto IL_03dc;
			}
			FootprintModule.Component component = componentCollection.Get(a_parent);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-69]");
			num = 0;
		}
		else
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+87]");
			num = 0;
		}
		if ((object)a_type != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ r8 (Core.Actors.Modules.PositionModule+Component+LevelPosition)+10]");
			_ = 0;
			_ = a_position.<RawWorldPosition>k__BackingField;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ r8 (Core.Actors.Modules.PositionModule+Component+LevelPosition)+30]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+7F]");
			Vector3 vector = default;
			a_type.BeforeCreateInternal((PositionModule.Component.LevelPosition)(&vector), false, num);
			string a_name = text;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+67]");
			Actor actor = new Actor(a_name, 0);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+37]");
			ActorManager actorManager = (ActorManager)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+37]");
			((ActorManager)0).AddActor(actor);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+37]");
			((ActorManager)0).RegisterActorType(a_type, actor);
			if (actor != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+57]");
				actor.Init(a_type, a_parent, (Action<Actor>)0);
				_ = actor.m_id;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ r8 (Core.Actors.Modules.PositionModule+Component+LevelPosition)+10]");
				_ = 0;
				_ = a_position.<RawWorldPosition>k__BackingField;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ r8 (Core.Actors.Modules.PositionModule+Component+LevelPosition)+30]");
				_ = 0;
				int id = actor.m_id;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+6F]");
				bool flag = default;
				PositionModule.Component.SetPosition(id, (PositionModule.Component.LevelPosition)(&vector), a_updateGrid: false, a_sampleY: false, flag);
				if (a_parent > 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18074BAF0");
					ComponentCollection<RotationModule.Component> componentCollection2 = default;
					if (componentCollection2 == null)
					{
						goto IL_03dc;
					}
					RotationModule.Component component2 = componentCollection2.Get(a_parent);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-9]");
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-19]");
					_ = 0;
					RotationModule.Component component3 = default;
					Quaternion worldRotation = component3.WorldRotation;
					object obj3 = default;
					RotationModule.Component.SetRotation(actor.m_id, (Quaternion)(&obj3));
					if (num != 0 && FootprintModule.IsActorFootprintRotatable(actor.m_id, a_type))
					{
						ActorUtils.SetRotationForChild(actor.m_id, num);
					}
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+7F]");
				bool a_callOnCreated = (byte)((nuint)0u ^ (nuint)1u) != 0;
				actor.OnCreated(a_callOnCreated);
				if ((object)actor.m_actorType != null)
				{
					ActorType actorType = actor.m_actorType;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+7F]");
					nint num2 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+7F]");
					actorType.InitChildren(actor, (byte)num2 != 0, a_newGhostObject: false, flag ? 1 : 0);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+7F]");
					if ((nint)0 == 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+77]");
						if ((nint)0 == 0 && actorManager.OnActorCreated != null)
						{
							((Callback<object>)(object)actorManager.OnActorCreated).Invoke((object)actor);
						}
					}
					return actor;
				}
			}
		}
		goto IL_03dc;
		IL_03dc:
		return (Actor)(object)new NullReferenceException();
	}

	public void TriggerActorCreated(Actor a_actor)
	{
		if (OnActorCreated != null)
		{
			((Callback<object>)(object)OnActorCreated).Invoke((object)a_actor);
		}
	}

	public bool IsAwaitingDestruction(int a_actorId)
	{
		//IL_0078: Expected I4, but got Obj
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Expected Obj, but got Unknown
		List<int> actorsToDestroy = m_actorsToDestroy;
		if (m_actorsToDestroy != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v33 @ rcx_v2 (System.Collections.Generic.List`1<System.Int32>)+18]");
			if ((nint)0 == 0)
			{
				return false;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18017AEC0");
			object obj2 = default;
			object obj = obj2 - -1;
			bool flag = obj == null;
			return !flag;
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public unsafe void DeleteActor(int a_actorId)
	{
		//IL_0054: Expected Obj, but got I
		//IL_00cd: Expected Obj, but got I
		//IL_0178: Expected Obj, but got I
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Expected Obj, but got Unknown
		//IL_02cf: Expected Obj, but got I4
		if (!HasActor(a_actorId))
		{
			return;
		}
		List<int> list = new List<int>();
		if (list != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v72 @ rax_v5 (System.Collections.Generic.List`1<System.Int32>)+1C]");
			_ = (nint)0 + (nint)1;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v72 @ rax_v5 (System.Collections.Generic.List`1<System.Int32>)+10]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v72 @ rax_v5 (System.Collections.Generic.List`1<System.Int32>)+10]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v72 @ rax_v5 (System.Collections.Generic.List`1<System.Int32>)+18]");
				nint num = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v280 @ rdx_v20+18]");
				if (num >= 0)
				{
					list.AddWithResize(a_actorId);
				}
				else
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v72 @ rax_v5 (System.Collections.Generic.List`1<System.Int32>)+18]");
					object obj2 = (nint)0 + (nint)1;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v72 @ rax_v5 (System.Collections.Generic.List`1<System.Int32>)+18]");
					nint num2 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v280 @ rdx_v20+18]");
					if (num2 >= 0)
					{
						throw new IndexOutOfRangeException();
					}
				}
				List<int> a_list = default;
				Actor.GetChildrenNested(a_actorId, ref a_list);
				if (a_list != null)
				{
					IActorComponent a_component = null;
					object obj3 = default;
					object obj4 = default;
					List<int> list3 = default;
					HashSet<Type>.Enumerator enumerator = default;
					object obj6 = default;
					int num3;
					while (true)
					{
						if (obj3 != null)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v110 @ stack_-98_v17+1C]");
							if (obj4 != null)
							{
								break;
							}
							List<int> list2 = list3;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v110 @ stack_-98_v17+18]");
							if ((nint)list2 >= 0)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v110 @ stack_-98_v17+10]");
							object obj5 = 0;
							List<int> list4 = list3;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v411 @ rdx_v30+18]");
							if ((nint)list4 < 0)
							{
								List<int> list5 = (List<int>)(list3 + 1);
								ActorManager actorManager = SingletonManager<ActorManager>.s_instance;
								Dictionary<int, Actor> actors = actorManager.m_actors;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v411 @ rdx_v30+20+v394 @ stack_-90_v16 (System.Collections.Generic.List`1<System.Int32>)*4]");
								bool flag = actors.TryGetValue(0, out var value);
								bool flag2 = !flag;
								list3 = list5;
								if (flag2)
								{
									continue;
								}
								value.OnDeleted();
								while (enumerator.MoveNext())
								{
									if (!ComponentCache.TryGet(null, out a_component))
									{
										continue;
									}
									bool flag3 = value == null;
									List<int> list6 = null;
									if (!flag3)
									{
										bool flag4 = a_component == null;
										list6 = null;
										if (!flag4)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180015AC0");
											if (obj6 != null)
											{
												bool flag5 = a_component == null;
												list6 = (List<int>)3;
												if (flag5)
												{
													throw new NullReferenceException();
												}
												Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
											}
											continue;
										}
										throw new NullReferenceException();
									}
									throw new NullReferenceException();
								}
								list3 = list5;
								num3 = (int)(&enumerator);
								continue;
							}
							throw new IndexOutOfRangeException();
						}
						throw new NullReferenceException();
					}
					bool flag6 = obj3 == null;
					num3 = 0;
					if (!flag6)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v110 @ stack_-98_v17+1C]");
						if (obj4 == null)
						{
							if (m_actors.TryGetValue(a_actorId, out var _))
							{
								DestroyActorImmediate(a_actorId);
							}
							return;
						}
						System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
						num3 = 0;
					}
					throw new NullReferenceException();
				}
			}
		}
		throw new NullReferenceException();
	}

	public void DestroyActor(int a_actorId, bool a_immediately = false)
	{
		if (m_actors.TryGetValue(a_actorId, out var _))
		{
			if (!a_immediately && !CanDestroy(a_actorId))
			{
				DestroyActorDeferred(a_actorId);
			}
			else
			{
				DestroyActorImmediate(a_actorId);
			}
		}
	}

	public unsafe void DestroyActorDeferred(int a_actorId)
	{
		//IL_0083: Expected VT, but got Ref
		//IL_00b5: Expected Obj, but got I
		//IL_010f: Expected Obj, but got I
		List<int> actorsToDestroy = m_actorsToDestroy;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rcx_v2 (System.Collections.Generic.List`1<System.Int32>)+18]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18017AEC0");
			object obj = default;
			if ((nint)obj != -1)
			{
				return;
			}
		}
		ActorComponent actorComponent = ActorComponent.Components.Get(a_actorId);
		object obj2 = default;
		ActorComponent.Components.Commit((ActorComponent)(&obj2));
		List<int> actorsToDestroy2 = m_actorsToDestroy;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v115 @ rcx_v11 (System.Collections.Generic.List`1<System.Int32>)+1C]");
		_ = (nint)0 + (nint)1;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v115 @ rcx_v11 (System.Collections.Generic.List`1<System.Int32>)+10]");
		object obj3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v115 @ rcx_v11 (System.Collections.Generic.List`1<System.Int32>)+18]");
		nint num = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v107 @ r8_v7+18]");
		if (num >= 0)
		{
			actorsToDestroy2.AddWithResize(a_actorId);
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v115 @ rcx_v11 (System.Collections.Generic.List`1<System.Int32>)+18]");
		object obj4 = (nint)0 + (nint)1;
	}

	public unsafe bool CanDestroy(int a_actorId)
	{
		//IL_0045: Expected Obj, but got I
		//IL_034b: Expected I, but got Obj
		//IL_0079: Expected Obj, but got I4
		//IL_00ac: Expected Obj, but got I
		//IL_00f6: Expected I, but got Obj
		//IL_0104: Expected I, but got Obj
		//IL_0114: Expected Obj, but got I
		//IL_0158: Expected Obj, but got I
		//IL_01fa: Expected Obj, but got I4
		//IL_0233: Expected VT, but got Ref
		//IL_0270: Expected Obj, but got Ref
		//IL_02d8: Expected I4, but got Obj
		Dictionary<int, Actor> actors = m_actors;
		if (m_actors != null)
		{
			if (!m_actors.TryGetValue(a_actorId, out var value))
			{
				goto IL_031a;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25150]");
			actors = (Dictionary<int, Actor>)0;
			nint num = (nint)typeof(FluxModule.Component);
			bool flag = ((Dictionary<int, Actor>)(object)typeof(FluxModule.Component)).TryGetValue(1, out value);
			actors = (Dictionary<int, Actor>)((flag ? 1 : 0) + 32);
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
			IntPtr intPtr = default;
			num = intPtr;
			if (value != null)
			{
				bool flag2 = value.ComponentTypes == null;
				actors = (Dictionary<int, Actor>)(object)value.ComponentTypes;
				if (!flag2)
				{
					if (((HashSet<object>)(object)value.ComponentTypes).Contains((object)num))
					{
						goto IL_031a;
					}
					ActorType actorType = GetActorType(a_actorId);
					bool flag3 = (object)actorType == null;
					ref Actor value2 = ref *(Actor*)null;
					if (!flag3)
					{
						nint num2 = (nint)actorType;
						nint num3 = (nint)typeof(LogicActorType);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v684 @ rdx_v24 (Il2CppClass<Core.Actors.Types.LogicActorType>)+130]");
						object obj = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v683 @ r8_v22 (Il2CppClass<Core.Actors.ActorType>)+130]");
						nint num4 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v684 @ rdx_v24 (Il2CppClass<Core.Actors.Types.LogicActorType>)+130]");
						bool flag4 = num4 < 0;
						value2 = ref *(Actor*)num2;
						if (!flag4)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v683 @ r8_v22 (Il2CppClass<Core.Actors.ActorType>)+C8]");
							object obj2 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v700 @ rax_v51+FFFFFFF8+v685 @ rax_v50*8]");
							bool flag5 = 0 == (nint)typeof(LogicActorType);
							value2 = ref *(Actor*)num2;
							if (flag5)
							{
								goto IL_030c;
							}
						}
					}
					List<int> list = null;
					bool flag6 = ((Dictionary<int, Actor>)(object)list).TryGetValue(0, out value2);
					if (list != null)
					{
						bool flag7 = ((Dictionary<int, Actor>)(object)list).TryGetValue(a_actorId, out *(Actor*)null);
						List<int> a_list = default;
						Actor.GetChildrenNested(a_actorId, ref a_list);
						if (LogicComponent.Components != null && ((Dictionary<int, Actor>)a_actorId).TryGetValue(0, out *(Actor*)null))
						{
							Dictionary<int, LogicComponent>.Enumerator enumerator = default;
							object obj4 = default;
							object obj5 = default;
							while (enumerator.MoveNext())
							{
								bool flag8 = a_list == null;
								Dictionary<int, LogicComponent>.Enumerator enumerator2 = (Dictionary<int, LogicComponent>.Enumerator)(&enumerator);
								if (!flag8)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v83 @ stack_8_v8 (System.Collections.Generic.List`1<System.Int32>)+18]");
									bool flag9 = (nint)0 == 0;
									List<int> list2 = a_list;
									object obj3 = obj4;
									actors = (Dictionary<int, Actor>)(&enumerator);
									if (!flag9)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18017AEC0");
										if ((nint)obj5 != -1)
										{
											goto IL_031a;
										}
										list2 = a_list;
										obj3 = obj4;
									}
									if (list2 != null)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm2,8\"");
										int item = obj3 >> 32;
										if (!list2.Contains(item))
										{
											continue;
										}
										goto IL_031a;
									}
									throw new NullReferenceException();
								}
								throw new NullReferenceException();
							}
							goto IL_030c;
						}
					}
				}
			}
		}
		throw new NullReferenceException();
		IL_030c:
		return true;
		IL_031a:
		return false;
	}

	public unsafe void DestroyActorImmediate(int a_actorId)
	{
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Expected Obj, but got Unknown
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Expected Obj, but got Unknown
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Expected Obj, but got Unknown
		//IL_0d7c: Expected Obj, but got I
		//IL_0182: Expected Obj, but got I
		//IL_0190: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Expected Obj, but got Unknown
		//IL_0ef1: Invalid comparison between VT and I4
		//IL_032e: Expected Obj, but got I
		//IL_033c: Expected VT, but got I4
		//IL_08d7: Expected I, but got Obj
		//IL_08e5: Expected I, but got Obj
		//IL_08f5: Expected Obj, but got I
		//IL_04fc: Expected I, but got Obj
		//IL_0a0e: Invalid comparison between VT and I4
		//IL_0936: Expected Obj, but got I
		//IL_0e1b: Expected I, but got Obj
		//IL_0378: Expected I, but got Obj
		//IL_0386: Expected I, but got Obj
		//IL_0396: Expected Obj, but got I
		//IL_0453: Expected I, but got Obj
		//IL_0463: Expected Obj, but got I
		//IL_050e: Expected I, but got Obj
		//IL_051e: Expected Obj, but got I
		//IL_03d2: Expected Obj, but got I
		//IL_0e8e: Expected Obj, but got I
		//IL_049f: Expected Obj, but got I
		//IL_04c4: Expected Obj, but got I4
		//IL_0986: Expected Obj, but got I
		//IL_081c: Expected Obj, but got I
		//IL_057a: Expected Obj, but got I
		//IL_05bb: Expected Obj, but got I
		//IL_0f6d: Expected I, but got Obj
		//IL_0423: Expected I, but got Obj
		//IL_0440: Expected Obj, but got I
		//IL_087a: Expected Obj, but got I
		//IL_05eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f0: Expected Obj, but got Unknown
		//IL_070a: Expected Obj, but got I
		//IL_0610: Expected I, but got Obj
		//IL_061d: Expected I, but got Obj
		//IL_062b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0630: Expected Obj, but got Unknown
		//IL_0724: Expected Obj, but got I
		//IL_0738: Expected Obj, but got I
		//IL_0752: Expected Obj, but got I
		//IL_06a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ac: Expected Obj, but got Unknown
		//IL_06b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ba: Expected Obj, but got Unknown
		//IL_0686: Unknown result type (might be due to invalid IL or missing references)
		//IL_068b: Expected Obj, but got Unknown
		//IL_0694: Unknown result type (might be due to invalid IL or missing references)
		//IL_0699: Expected Obj, but got Unknown
		LogicSystem.TerminateAbsolutelyEverything(a_actorId);
		bool flag = m_actorsToDestroy.Remove(a_actorId);
		if (!m_actors.TryGetValue(a_actorId, out var value))
		{
			return;
		}
		value.DeregisterEventListeners();
		ActorType actorType = value.m_actorType;
		ActorModule[] modules = actorType.m_modules;
		object obj = actorType.m_modules + 32;
		Actor actor = null;
		Actor actor2 = value;
		Actor actor3 = null;
		while ((nint)actor3 < modules.Length)
		{
			object obj2 = obj;
			object obj3 = obj2;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v1546 @ r8_v68+208] (should have been resolved before IL gen)");
			actor = (Actor)(actor + 1);
			obj += 8;
			actor2 = value;
			actor3 = actor;
		}
		List<int> list = new List<int>(actor2.m_children);
		object obj4 = default;
		object obj5 = default;
		object obj7 = default;
		object obj9 = default;
		while (true)
		{
			if (obj4 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v134 @ stack_-138_v12+1C]");
				if (obj5 == null)
				{
					object obj6 = obj7;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v134 @ stack_-138_v12+18]");
					if ((nint)obj6 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v134 @ stack_-138_v12+10]");
						object obj8 = 0;
						obj7 = obj9 + 1;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v919 @ rdx_v79+20+v902 @ stack_-130_v10*4]");
						DestroyActor(0, a_immediately: true);
						continue;
					}
					break;
				}
				break;
			}
			throw new NullReferenceException();
		}
		bool flag2 = obj4 == null;
		List<int> list2 = (List<int>)0;
		Actor actor6;
		ActorType actorType3;
		bool flag6;
		nint num4;
		ActorType actorType4;
		Actor actor8;
		if (!flag2)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v134 @ stack_-138_v12+1C]");
			if (obj5 == null)
			{
				if (value.m_parentId > 0)
				{
					ActorManager actorManager = SingletonManager<ActorManager>.s_instance;
					bool flag3 = actorManager.m_actors.TryGetValue(value.m_parentId, out var value2);
					Actor actor4 = value;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v182 @ stack_20_v10 (Core.Actors.Actor)+68]");
					if (((ComponentCollection<StorageModule.Component>)(object)actor4).TryGet(0, out StorageModule.Component a_outComponent))
					{
						Actor actor5 = a_outComponent.Take(a_actorId);
					}
					bool flag4 = ((ComponentCollection<StorageModule.Component>)(object)value2.m_children).TryGet(a_actorId, out *(StorageModule.Component*)null);
				}
				if (!((ComponentCollection<PositionModule.Component>)(object)typeof(PositionModule.Component)).TryGet(value.m_id, out PositionModule.Component a_outComponent2))
				{
					goto IL_075b;
				}
				bool flag5 = ((ComponentCollection<PositionModule.Component>)(object)typeof(PositionModule.Component)).TryGet(value.m_id, out a_outComponent2);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1865 @ rax_v108 (System.Boolean)+88]");
				actor6 = (Actor)0;
				PositionModule.Component component = (PositionModule.Component)0;
				ActorType actorType2 = value.m_actorType;
				if ((object)value.m_actorType != null)
				{
					nint num = (nint)actorType2;
					nint num2 = (nint)typeof(ConstructionActorType);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2154 @ rdx_v70 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
					Actor actor7 = (Actor)0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2153 @ r10_v17 (Il2CppClass<Core.Actors.ActorType>)+130]");
					nint num3 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2154 @ rdx_v70 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
					if (num3 >= 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2153 @ r10_v17 (Il2CppClass<Core.Actors.ActorType>)+C8]");
						object obj10 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2192 @ rax_v148+FFFFFFF8+v2155 @ rax_v139 (Core.Actors.Actor)*8]");
						if (0 == (nint)typeof(ConstructionActorType))
						{
							actorType3 = value.m_actorType;
							flag6 = true;
							num4 = (nint)typeof(PropActorType);
							actorType4 = value.m_actorType;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2154 @ rdx_v70 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
							actor6 = (Actor)0;
							goto IL_0506;
						}
					}
					nint num5 = (nint)typeof(PropActorType);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2217 @ rdx_v71 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
					object obj11 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2153 @ r10_v17 (Il2CppClass<Core.Actors.ActorType>)+130]");
					nint num6 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2217 @ rdx_v71 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
					if (num6 >= 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2153 @ r10_v17 (Il2CppClass<Core.Actors.ActorType>)+C8]");
						object obj12 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2309 @ rax_v147+FFFFFFF8+v2218 @ rax_v141*8]");
						bool flag7 = 0 == (nint)typeof(PropActorType);
						actor6 = (Actor)1;
						if (flag7)
						{
							goto IL_0d94;
						}
					}
					actor6 = null;
					goto IL_0d94;
				}
				num4 = (nint)typeof(PropActorType);
				actor8 = null;
				goto IL_0db6;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			list2 = null;
		}
		throw new NullReferenceException();
		IL_075b:
		UID staticUID = value.m_staticUID;
		Actor actor9 = value;
		if (value.m_staticUID != (UID)(object)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v167 @ rbx_v16 (Core.Utils.UID)+18]");
			if ((nint)0 == 2)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v167 @ rbx_v16 (Core.Utils.UID)+20]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v167 @ rbx_v16 (Core.Utils.UID)+28]");
					if ((nint)0 > (nint)0)
					{
						List<UID> deletedSourceActors = m_deletedSourceActors;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v195 @ r9_v26 (System.Collections.Generic.List`1<Core.Utils.UID>)+1C]");
						_ = (nint)0 + (nint)1;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v195 @ r9_v26 (System.Collections.Generic.List`1<Core.Utils.UID>)+10]");
						object obj13 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v195 @ r9_v26 (System.Collections.Generic.List`1<Core.Utils.UID>)+18]");
						nint num7 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v331 @ rcx_v71+18]");
						if (num7 >= 0)
						{
							deletedSourceActors.AddWithResize(value.m_staticUID);
						}
						else
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v195 @ r9_v26 (System.Collections.Generic.List`1<Core.Utils.UID>)+18]");
							object obj14 = (nint)0 + (nint)1;
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
						}
						actor9 = value;
					}
				}
			}
		}
		ActorType actorType5 = actor9.m_actorType;
		bool flag8 = (object)actor9.m_actorType == null;
		object obj15 = null;
		if (!flag8)
		{
			nint num8 = (nint)actorType5;
			nint num9 = (nint)typeof(ConstructionActorType);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v246 @ rdx_v51 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
			ComponentCollection<ConstructionActorType.Component> componentCollection = (ComponentCollection<ConstructionActorType.Component>)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v217 @ r8_v42 (Il2CppClass<Core.Actors.ActorType>)+130]");
			nint num10 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v246 @ rdx_v51 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
			bool flag9 = num10 < 0;
			obj15 = null;
			if (!flag9)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v217 @ r8_v42 (Il2CppClass<Core.Actors.ActorType>)+C8]");
				object obj16 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2065 @ rax_v94+FFFFFFF8+v2042 @ rax_v93 (Core.Actors.ComponentCollection`1<Core.Actors.Types.ConstructionActorType+Component>)*8]");
				bool flag10 = 0 != (nint)typeof(ConstructionActorType);
				obj15 = null;
				if (!flag10)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v246 @ rdx_v51 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
					bool flag11 = ((ComponentCollection<ConstructionActorType.Component>)0).TryGet(a_actorId, out var _);
					bool flag12 = !flag11;
					obj15 = null;
					if (!flag12)
					{
						object obj17 = default;
						obj15 = obj17;
					}
					actor9 = value;
				}
			}
		}
		if (OnActorDestroying != null)
		{
			OnActorDestroying.Invoke(a_actorId);
			actor9 = value;
		}
		bool flag13 = m_actors.Remove(actor9.m_id);
		UID staticUID2 = actor9.m_staticUID;
		if (actor9.m_staticUID != (UID)(object)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v168 @ rbx_v17 (Core.Utils.UID)+18]");
			if ((nint)0 == 2)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v168 @ rbx_v17 (Core.Utils.UID)+20]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v168 @ rbx_v17 (Core.Utils.UID)+28]");
					if ((nint)0 > (nint)0 && ((Dictionary<UID, object>)(object)m_uidToActors).TryGetValue(actor9.m_staticUID, out object value3) && value3 == actor9)
					{
						bool flag14 = ((Dictionary<UID, object>)(object)m_uidToActors).Remove(actor9.m_staticUID);
					}
				}
			}
		}
		if (m_actorsByType.TryGetValue(actor9.m_actorType, out var value4))
		{
			bool flag15 = value4.Remove(value.m_id);
		}
		bool flag16 = m_agents.Remove(value.m_id);
		bool flag17 = m_emergencies.Remove(value.m_id);
		bool flag18 = m_treasures.Remove(value.m_id);
		m_components.DestroyActor(value);
		ComponentManager components = m_components;
		if (components.<Events>k__BackingField.HasEvents(a_actorId))
		{
			m_delayDestroyEventCheck.Add(SimThreadSafeVars.FrameCount, a_actorId);
		}
		else
		{
			ComponentManager components2 = m_components;
			components2.<Events>k__BackingField.OnActorDestroyed(a_actorId);
		}
		if (OnActorDestroyed != null)
		{
			((Callback<int, object>)(object)OnActorDestroyed).Invoke(a_actorId, (object)actor9.m_actorType);
		}
		if (obj15 != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v155 @ r14_v15 (System.Object)+10]");
			if ((nint)0 != 0 && OnConstructionDestroyed != null)
			{
				((Callback<int, object>)(object)OnConstructionDestroyed).Invoke(a_actorId, obj15);
			}
		}
		return;
		IL_0506:
		nint num11 = (nint)actorType4;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2334 @ rdx_v65 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
		Actor actor10 = (Actor)0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1364 @ r8_v56 (Il2CppClass<Core.Actors.ActorType>)+130]");
		nint num12 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2334 @ rdx_v65 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
		bool flag19 = num12 < 0;
		bool a_dirtyCell = flag6;
		Actor actor11 = value;
		nint num13 = num4;
		Actor actor12 = actor6;
		if (!flag19)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1364 @ r8_v56 (Il2CppClass<Core.Actors.ActorType>)+C8]");
			object obj18 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2364 @ rax_v132+FFFFFFF8+v2348 @ rax_v131 (Core.Actors.Actor)*8]");
			bool flag20 = 0 != num4;
			a_dirtyCell = flag6;
			actor11 = value;
			num13 = num4;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2334 @ rdx_v65 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
			actor12 = (Actor)0;
			if (!flag20)
			{
				EActorTag[] array = new EActorTag[1];
				_ = 7;
				object obj19 = array + 32;
				actor11 = null;
				num13 = 1;
				actor12 = null;
				while (true)
				{
					bool flag21 = (nint)actor12 >= array.Length;
					a_dirtyCell = flag6;
					if (flag21)
					{
						break;
					}
					num11 = (nint)obj19;
					num13 = (nint)actorType3.m_tags;
					actor12 = (Actor)(actorType3.m_tags + 32);
					Actor actor13 = null;
					while (true)
					{
						Actor actor14 = actor13;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v240 @ rdx_v59 (Il2CppClass<Core.Actors.Types.PropActorType>)+18]");
						if ((nint)actor14 >= 0)
						{
							break;
						}
						if ((nint)actor12 != num11)
						{
							actor13 = (Actor)(actor13 + 1);
							actor12 = (Actor)(actor12 + 4);
							continue;
						}
						goto IL_06c7;
					}
					actor11 = (Actor)(actor11 + 1);
					obj19 += 4;
					actor12 = actor11;
					continue;
					IL_06c7:
					a_dirtyCell = false;
					break;
				}
			}
		}
		goto IL_0e39;
		IL_0db6:
		bool flag22 = actor8 == null;
		flag6 = !flag22;
		bool flag23 = (object)value.m_actorType == null;
		actorType3 = value.m_actorType;
		actorType4 = value.m_actorType;
		a_dirtyCell = flag6;
		actor11 = value;
		num11 = (nint)value.m_actorType;
		num13 = num4;
		actor12 = actor6;
		if (!flag23)
		{
			goto IL_0506;
		}
		goto IL_0e39;
		IL_0d94:
		bool flag24 = actor6 == null;
		ActorType actorType6 = null;
		if (!flag24)
		{
			actorType6 = value.m_actorType;
		}
		num4 = (nint)typeof(PropActorType);
		actor8 = (Actor)(object)actorType6;
		goto IL_0db6;
		IL_0e39:
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2336 @ rcx_v90 (Core.Actors.Actor)+20+v285 @ rax_v110 (Core.Actors.Modules.PositionModule+Component)*8]");
		GridManager gridManager = default;
		bool flag25 = gridManager.RemoveActor((GridManager.Grid)0, a_actorId, a_dirtyCell);
		bool flag26 = gridManager.m_actorCells.Remove(a_actorId);
		MaintenanceSystem instance = MaintenanceSystem.Instance;
		if (MaintenanceSystem.Instance != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v165 @ rbx_v21 (Core.Sim.Systems.MaintenanceSystem)+40]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v165 @ rbx_v21 (Core.Sim.Systems.MaintenanceSystem)+40]");
				object obj20 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v290 @ rax_v120+38]");
				bool flag27 = ((Dictionary<int, HashSet<int>>)0).Remove(a_actorId);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v165 @ rbx_v21 (Core.Sim.Systems.MaintenanceSystem)+40]");
				object obj21 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v327 @ rcx_v83+90]");
				bool flag28 = ((Dictionary<int, MaintenanceState>)0).Remove(a_actorId);
			}
		}
		goto IL_075b;
	}

	public override void DoLateUpdate(float a_deltaTime)
	{
		base.DoLateUpdate(a_deltaTime);
		int frameCount = Time.frameCount;
		m_delayDestroyEventCheck.TryProcess(frameCount);
	}

	public string GetActorName(int a_id)
	{
		if (m_actors != null)
		{
			if (!m_actors.TryGetValue(a_id, out var value))
			{
				return "[ACTOR NOT FOUND]";
			}
			if (value != null)
			{
				return value.ToString();
			}
		}
		return (string)(object)new NullReferenceException();
	}

	public bool TryGetActor(int a_id, out Actor a_actor)
	{
		//IL_002f: Expected I4, but got Obj
		if (m_actors != null)
		{
			return m_actors.TryGetValue(a_id, out a_actor);
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public unsafe bool TryGetNonDestroyedActor(int a_id, out Actor a_actor)
	{
		//IL_0167: Expected I4, but got Obj
		ref Actor reference = ref *(Actor*)null;
		if (a_id > 0)
		{
			if (m_actors == null)
			{
				goto IL_0159;
			}
			if (m_actors.TryGetValue(a_id, out a_actor))
			{
				if (m_actorsToDestroy == null)
				{
					goto IL_0159;
				}
				if (!((Dictionary<int, Actor>)(object)m_actorsToDestroy).TryGetValue(a_id, out *(Actor*)null))
				{
					if (ActorComponent.Components == null)
					{
						goto IL_0159;
					}
					object obj = default;
					if (((ComponentCollection<ActorComponent>)(object)m_actorsToDestroy).TryGet(a_id, out ActorComponent _) && obj == null)
					{
						bool flag = (nint)a_actor < 0;
						bool flag2 = a_actor == null;
						bool flag3 = !flag;
						bool flag4 = !flag2;
						return flag4 & flag3;
					}
				}
			}
		}
		return false;
		IL_0159:
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public bool HasNonDestroyedActor(int a_id)
	{
		//IL_0103: Expected I4, but got Obj
		if (a_id > 0)
		{
			if (m_actors == null)
			{
				goto IL_00f5;
			}
			int num = m_actors.FindEntry(a_id);
			if (num >= 0)
			{
				if (m_actorsToDestroy == null)
				{
					goto IL_00f5;
				}
				if (!m_actorsToDestroy.Contains(a_id))
				{
					if (ActorComponent.Components == null)
					{
						goto IL_00f5;
					}
					object obj = default;
					if (((ComponentCollection<ActorComponent>)(object)m_actorsToDestroy).TryGet(a_id, out ActorComponent _) && obj == null)
					{
						return true;
					}
				}
			}
		}
		return false;
		IL_00f5:
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public bool HasActor(int a_id, bool a_checkDestroyed = true)
	{
		//IL_0071: Expected I4, but got Obj
		if (a_id > 0)
		{
			if (ActorComponent.Components == null)
			{
				NullReferenceException ex = new NullReferenceException();
				return (byte)(int)ex != 0;
			}
			if (((ComponentCollection<ActorComponent>)(object)this).TryGet(a_id, out ActorComponent _))
			{
				if (!a_checkDestroyed)
				{
					return true;
				}
				object obj = default;
				return obj == null;
			}
		}
		return false;
	}

	public unsafe void GetActorsWithTag(ref List<Actor> a_actorCache, EActorTag[] a_tags)
	{
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Expected Obj, but got Unknown
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Expected Obj, but got Unknown
		//IL_00f4: Expected Obj, but got I
		//IL_0106: Expected Obj, but got Ref
		//IL_014c: Expected Obj, but got I
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Expected Obj, but got Unknown
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Expected Obj, but got Unknown
		Dictionary<int, Actor> actors = m_actors;
		Dictionary<int, Actor>.ValueCollection values = m_actors.Values;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		object obj10 = default;
		while (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ stack_-28_v4+2C]");
			if (obj2 == null)
			{
				object obj3 = obj4;
				object obj6;
				bool flag;
				do
				{
					object obj5 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ stack_-28_v4+20]");
					if ((nint)obj5 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ stack_-28_v4+18]");
						EActorTag eActorTag = (EActorTag)0;
						obj6 = obj3 + 1;
						object obj7 = obj3 * 2;
						object obj8 = obj3 + obj7;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v323 @ r9_v18 (Core.Actors.EActorTag)+20+v438 @ rcx_v20*8]");
						flag = (nint)0 < (nint)0;
						obj3 = obj6;
						continue;
					}
					return;
				}
				while (flag);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v318 @ stack_-18_v18+30]");
				object obj9 = 0;
				Dictionary<int, Actor> dictionary = null;
				actors = (Dictionary<int, Actor>)(&obj10);
				while (true)
				{
					if ((nint)dictionary < a_tags.Length)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_tags @ r8 (Core.Actors.EActorTag[])+20+v320 @ r8_v18 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Actor>)*4]");
						EActorTag eActorTag = (EActorTag)0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v316 @ r10_v17+88]");
						object obj11 = 0;
						Dictionary<int, Actor> dictionary2 = null;
						while (true)
						{
							Dictionary<int, Actor> dictionary3 = dictionary2;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v325 @ rdx_v22+18]");
							bool flag2 = (nint)dictionary3 >= 0;
							obj4 = obj6;
							if (flag2)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v325 @ rdx_v22+20+v328 @ rax_v47 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Actor>)*4]");
							if ((nint)0 != (nint)eActorTag)
							{
								dictionary2 = (Dictionary<int, Actor>)(dictionary2 + 1);
								continue;
							}
							goto IL_01bc;
						}
					}
					else
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180016970");
						obj4 = obj6;
					}
					break;
					IL_01bc:
					dictionary = (Dictionary<int, Actor>)(dictionary + 1);
				}
				continue;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			actors = null;
			break;
		}
		throw new NullReferenceException();
	}

	private unsafe bool IsValidTallyActor(Actor a_actor, bool a_ignoreSubActors, bool a_includeStaticActors, bool a_ignoreGhosts, bool a_primaryLevelOnly = false)
	{
		//IL_016f: Expected I4, but got Obj
		//IL_03bf: Expected I4, but got Obj
		//IL_0042: Invalid comparison between VT and I4
		//IL_02f4: Expected Obj, but got I
		//IL_0326: Expected Obj, but got I
		//IL_035b: Expected Obj, but got I
		ComponentCollection<GhostingModule.Component> componentCollection = (ComponentCollection<GhostingModule.Component>)(object)this;
		if (!a_includeStaticActors)
		{
			if (a_actor == null)
			{
				goto IL_03b1;
			}
			UID staticUID = a_actor.m_staticUID;
			bool flag = a_actor.m_staticUID == (UID)(object)0;
			componentCollection = (ComponentCollection<GhostingModule.Component>)(object)typeof(UID);
			if (!flag)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ rbx_v9 (Core.Utils.UID)+18]");
				bool flag2 = (nint)0 != 2;
				componentCollection = (ComponentCollection<GhostingModule.Component>)(object)typeof(UID);
				if (!flag2)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ rbx_v9 (Core.Utils.UID)+20]");
					bool flag3 = (nint)0 == 0;
					componentCollection = (ComponentCollection<GhostingModule.Component>)(object)typeof(UID);
					if (!flag3)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ rbx_v9 (Core.Utils.UID)+28]");
						bool flag4 = (nint)0 > (nint)0;
						componentCollection = (ComponentCollection<GhostingModule.Component>)(object)typeof(UID);
						if (flag4)
						{
							goto IL_03a5;
						}
					}
				}
			}
		}
		bool flag5 = default;
		if (flag5)
		{
			if (a_actor == null)
			{
				goto IL_03b1;
			}
			if (a_actor.m_parentId > 0)
			{
				goto IL_03a5;
			}
		}
		object obj = default;
		bool flag6 = obj == null;
		int a_actorId = (int)a_actor;
		if (!flag6)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180698160");
			object obj2 = default;
			if (a_actor == null || obj2 == null)
			{
				goto IL_03b1;
			}
			a_actorId = a_actor.m_id;
			bool flag7 = componentCollection.TryGet(a_actor.m_id, out var a_outComponent);
			bool flag8 = !flag7;
			flag5 = (byte)(&a_outComponent) != 0;
			if (!flag8)
			{
				object obj3 = default;
				bool flag9 = obj3 != null;
				flag5 = (byte)(&a_outComponent) != 0;
				if (flag9)
				{
					goto IL_03a5;
				}
			}
		}
		object obj4 = default;
		if (obj4 == null)
		{
			goto IL_03ab;
		}
		bool flag10 = ((ComponentCollection<GhostingModule.Component>)(object)typeof(PositionModule)).TryGet(a_actorId, out *(flag5 ? ((GhostingModule.Component*)1) : ((GhostingModule.Component*)null)));
		if (a_actor != null && flag10)
		{
			if (!((ComponentCollection<PositionModule.Component>)(object)typeof(PositionModule)).TryGet(a_actor.m_id, out PositionModule.Component a_outComponent2))
			{
				goto IL_03ab;
			}
			if (((ComponentCollection<PositionModule.Component>)0).TryGet(a_actor.m_id, out a_outComponent2))
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v465 @ rax_v14 (System.Boolean)+60]");
				object obj5 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v465 @ rax_v14 (System.Boolean)+60]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v169 @ rcx_v9+18]");
					object obj6 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v169 @ rcx_v9+18]");
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v170 @ rcx_v10+30]");
						if ((nint)0 != 0)
						{
							goto IL_03a5;
						}
						goto IL_03ab;
					}
				}
			}
		}
		goto IL_03b1;
		IL_03ab:
		return true;
		IL_03a5:
		return false;
		IL_03b1:
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public unsafe int TallyActorsOfType(ActorType a_type, bool a_ignoreSubActors, bool a_includeStaticActors = false, bool a_ignoreGhosts = true, bool a_primaryLevelOnly = false)
	{
		//IL_0219: Expected Obj, but got Ref
		//IL_0937: Expected I4, but got Obj
		//IL_08bd: Expected Obj, but got I4
		//IL_08d7: Expected Obj, but got I4
		//IL_030f: Expected Obj, but got I
		//IL_0318: Unknown result type (might be due to invalid IL or missing references)
		//IL_031d: Expected Obj, but got Unknown
		//IL_032b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0330: Expected Obj, but got Unknown
		//IL_0366: Unknown result type (might be due to invalid IL or missing references)
		//IL_036b: Expected Obj, but got Unknown
		//IL_0994: Expected Obj, but got I4
		//IL_09ae: Expected Obj, but got I4
		//IL_04cd: Expected Obj, but got I4
		//IL_051f: Expected I, but got Obj
		//IL_052f: Expected Obj, but got I
		//IL_0449: Expected Obj, but got I4
		//IL_0573: Expected Obj, but got I
		//IL_05aa: Expected Obj, but got I
		//IL_05d7: Expected I4, but got Obj
		//IL_05d7: Expected Obj, but got I
		//IL_0a0d: Expected Obj, but got I4
		//IL_0a27: Expected Obj, but got I4
		//IL_0693: Expected Obj, but got I4
		Dictionary<ActorType, HashSet<int>> dictionary = m_actorsByType;
		if (m_actorsByType != null)
		{
			int num;
			bool a_ignoreGhosts2 = default;
			bool a_primaryLevelOnly2 = default;
			if (m_actorsByType.TryGetValue(a_type, out var value))
			{
				if (value == null)
				{
					goto IL_075c;
				}
				num = 0;
				HashSet<int>.Enumerator enumerator = default;
				while (enumerator.MoveNext())
				{
					if (m_actors != null)
					{
						if (!m_actors.TryGetValue(0, out var value2))
						{
							continue;
						}
						if (value2 != null)
						{
							ActorType actorType = value2.m_actorType;
							bool flag = (object)value2.m_actorType == null;
							bool flag2 = (object)a_type == null;
							object obj = flag2 & flag;
							bool flag3 = obj == null;
							object obj2 = !flag3;
							bool flag5;
							if (obj2 == null)
							{
								if ((object)a_type != null)
								{
									if ((object)value2.m_actorType != null)
									{
										object obj3 = (object)value2.m_actorType - (object)a_type;
										bool flag4 = obj3 == null;
										flag5 = !flag4;
									}
									else
									{
										bool flag6 = ((UnityEngine.Object)a_type).m_CachedPtr == (IntPtr)0;
										flag5 = !flag6;
									}
								}
								else
								{
									if ((object)value2.m_actorType == null)
									{
										throw new NullReferenceException();
									}
									bool flag7 = ((UnityEngine.Object)actorType).m_CachedPtr == (IntPtr)0;
									flag5 = !flag7;
								}
							}
							else
							{
								flag5 = false;
							}
							if (!flag5 && IsValidTallyActor(value2, a_ignoreSubActors, a_includeStaticActors, a_ignoreGhosts2, a_primaryLevelOnly2))
							{
								num++;
							}
							continue;
						}
						throw new NullReferenceException();
					}
					throw new NullReferenceException();
				}
				dictionary = (Dictionary<ActorType, HashSet<int>>)(&enumerator);
			}
			else
			{
				num = 0;
			}
			bool flag8 = ConstructionActorType.Component.Components == null;
			dictionary = dictionary;
			if (!flag8)
			{
				Dictionary<int, ConstructionActorType.Component> actors = ((ComponentCollection<ConstructionActorType.Component>)(object)dictionary).Actors;
				if (actors != null)
				{
					Dictionary<int, ConstructionActorType.Component>.KeyCollection keys = actors.Keys;
					if (keys != null)
					{
						Dictionary<int, ConstructionActorType.Component> dictionary2 = actors;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v141 @ rax_v46 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Types.ConstructionActorType+Component>+KeyCollection<System.Int32, Core.Actors.Types.ConstructionActorType+Component>)+10]");
						if ((nint)0 != 0)
						{
							object obj4 = default;
							object obj5 = default;
							object obj7 = default;
							object obj17 = default;
							while (obj4 != null)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v596 @ stack_-D8_v16+2C]");
								if (obj5 == null)
								{
									object obj6 = obj7;
									object obj10;
									bool flag9;
									do
									{
										object obj8 = obj6;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v596 @ stack_-D8_v16+20]");
										if ((nint)obj8 < 0)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v596 @ stack_-D8_v16+18]");
											object obj9 = 0;
											obj10 = obj6 + 1;
											object obj11 = obj6 * 88;
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1692 @ rcx_v28+20+v631 @ r9_v23]");
											flag9 = (nint)0 < (nint)0;
											obj6 = obj10;
											continue;
										}
										return num;
									}
									while (flag9);
									object obj12 = obj10 * 88;
									Dictionary<int, Actor> actors2 = m_actors;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1814 @ rcx_v29+28+v631 @ r9_v23]");
									bool flag10 = actors2.TryGetValue(0, out var value3);
									bool flag11 = !flag10;
									obj7 = obj10;
									dictionary2 = (Dictionary<int, ConstructionActorType.Component>)(object)m_actors;
									if (flag11)
									{
										continue;
									}
									ActorType actorType2 = value3.m_actorType;
									bool flag12 = (object)value3.m_actorType == null;
									bool flag13 = (object)a_type == null;
									object obj13 = flag13 & flag12;
									bool flag14 = obj13 == null;
									object obj14 = !flag14;
									bool flag16;
									if (obj14 == null)
									{
										if ((object)a_type != null)
										{
											if ((object)value3.m_actorType != null)
											{
												object obj15 = (object)value3.m_actorType - (object)a_type;
												bool flag15 = obj15 == null;
												flag16 = !flag15;
												dictionary2 = (Dictionary<int, ConstructionActorType.Component>)flag12;
											}
											else
											{
												bool flag17 = ((UnityEngine.Object)a_type).m_CachedPtr == (IntPtr)0;
												flag16 = !flag17;
												dictionary2 = (Dictionary<int, ConstructionActorType.Component>)(object)typeof(UnityEngine.Object);
											}
										}
										else
										{
											bool flag18 = ((UnityEngine.Object)actorType2).m_CachedPtr == (IntPtr)0;
											flag16 = !flag18;
											dictionary2 = (Dictionary<int, ConstructionActorType.Component>)(object)typeof(UnityEngine.Object);
										}
									}
									else
									{
										flag16 = false;
										dictionary2 = (Dictionary<int, ConstructionActorType.Component>)flag12;
									}
									bool flag19 = !flag16;
									obj7 = obj10;
									if (flag19)
									{
										continue;
									}
									dictionary2 = (Dictionary<int, ConstructionActorType.Component>)(object)value3.m_actorType;
									bool flag20 = (object)value3.m_actorType == null;
									obj7 = obj10;
									if (flag20)
									{
										continue;
									}
									ref Actor value4 = ref *(Actor*)dictionary2;
									nint num2 = (nint)typeof(ConstructionActorType);
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v826 @ rdx_v28 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
									Dictionary<int, Actor> dictionary3 = (Dictionary<int, Actor>)0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v829 @ r8_v24 (Core.Actors.Actor&)+130]");
									nint num3 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v826 @ rdx_v28 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
									bool flag21 = num3 < 0;
									obj7 = obj10;
									if (flag21)
									{
										continue;
									}
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v829 @ r8_v24 (Core.Actors.Actor&)+C8]");
									object obj16 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1286 @ rax_v68+FFFFFFF8+v1285 @ rax_v67 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Actor>)*8]");
									bool flag22 = 0 != (nint)typeof(ConstructionActorType);
									obj7 = obj10;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v826 @ rdx_v28 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
									dictionary2 = (Dictionary<int, ConstructionActorType.Component>)0;
									if (flag22)
									{
										continue;
									}
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v826 @ rdx_v28 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
									bool flag23 = ((Dictionary<int, Actor>)0).TryGetValue((int)typeof(ConstructionActorType), out value4);
									Actor actor = value3;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v666 @ stack_-E8_v16 (Core.Actors.Actor)+20]");
									bool flag24 = ((ComponentCollection<ConstructionActorType.Component>)(object)actor).TryGet(0, out ConstructionActorType.Component _);
									bool flag25 = !flag24;
									obj7 = obj10;
									dictionary2 = (Dictionary<int, ConstructionActorType.Component>)(object)value3;
									if (flag25)
									{
										continue;
									}
									bool flag26 = obj17 == null;
									bool flag27 = (object)a_type == null;
									object obj18 = flag27 & flag26;
									bool flag28 = obj18 == null;
									object obj19 = !flag28;
									if (obj19 == null)
									{
										bool flag29;
										if ((object)a_type != null)
										{
											if (obj17 != null)
											{
												object obj20 = obj17 - (object)a_type;
												flag29 = obj20 == null;
												dictionary2 = (Dictionary<int, ConstructionActorType.Component>)flag26;
											}
											else
											{
												flag29 = ((UnityEngine.Object)a_type).m_CachedPtr == (IntPtr)0;
												dictionary2 = (Dictionary<int, ConstructionActorType.Component>)(object)typeof(UnityEngine.Object);
											}
										}
										else
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2012 @ stack_-80+10]");
											flag29 = (nint)0 == 0;
											dictionary2 = (Dictionary<int, ConstructionActorType.Component>)(object)typeof(UnityEngine.Object);
										}
										bool flag30 = !flag29;
										obj7 = obj10;
										if (flag30)
										{
											continue;
										}
									}
									bool flag31 = IsValidTallyActor(value3, a_ignoreSubActors, a_includeStaticActors, a_ignoreGhosts2, a_primaryLevelOnly2);
									bool flag32 = !flag31;
									obj7 = obj10;
									dictionary2 = (Dictionary<int, ConstructionActorType.Component>)(object)this;
									if (!flag32)
									{
										num++;
										obj7 = obj10;
										dictionary2 = (Dictionary<int, ConstructionActorType.Component>)(object)this;
									}
									continue;
								}
								System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
								dictionary2 = null;
								break;
							}
							throw new NullReferenceException();
						}
						NullReferenceException ex = new NullReferenceException();
						return (int)ex;
					}
				}
			}
		}
		goto IL_075c;
		IL_075c:
		throw new NullReferenceException();
	}

	public bool HasActorOfType(ActorType a_type)
	{
		//IL_023c: Expected I4, but got Obj
		//IL_0048: Expected I, but got Obj
		//IL_0213: Expected I, but got Obj
		//IL_00b8: Expected Obj, but got I
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Expected Obj, but got Unknown
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Expected Obj, but got Unknown
		//IL_0123: Expected Obj, but got I
		//IL_0274: Expected Obj, but got I4
		//IL_028e: Expected Obj, but got I4
		//IL_01f3: Expected I, but got Obj
		//IL_01c4: Expected I, but got Obj
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Expected Obj, but got Unknown
		Dictionary<int, Actor>.ValueCollection values = m_actors.Values;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v51 @ rax_v21 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Actor>+ValueCollection<System.Int32, Core.Actors.Actor>)+10]");
		if ((nint)0 != 0)
		{
			nint num = unchecked((nint)null);
			object obj = default;
			object obj2 = default;
			object obj4 = default;
			while (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ stack_-28_v10+2C]");
				if (obj2 == null)
				{
					object obj3 = obj4;
					bool flag;
					do
					{
						object obj5 = obj3;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ stack_-28_v10+20]");
						if ((nint)obj5 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ stack_-28_v10+18]");
							object obj6 = 0;
							obj4 = obj3 + 1;
							object obj7 = obj3 * 2;
							object obj8 = obj3 + obj7;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v109 @ r9_v12+20+v614 @ rcx_v16*8]");
							flag = (nint)0 < (nint)0;
							obj3 = obj4;
							continue;
						}
						return false;
					}
					while (flag);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v163 @ stack_-18_v13+30]");
					object obj9 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v163 @ stack_-18_v13+30]");
					bool flag2 = (nint)0 == 0;
					bool flag3 = (object)a_type == null;
					object obj10 = flag3 & flag2;
					bool flag4 = obj10 == null;
					object obj11 = !flag4;
					if (obj11 == null)
					{
						bool flag5;
						if ((object)a_type != null)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v163 @ stack_-18_v13+30]");
							if ((nint)0 != 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v163 @ stack_-18_v13+30]");
								object obj12 = 0 - a_type;
								flag5 = obj12 == null;
							}
							else
							{
								flag5 = ((UnityEngine.Object)a_type).m_CachedPtr == (IntPtr)0;
								num = (nint)typeof(UnityEngine.Object);
							}
						}
						else
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v203 @ rbx_v13+10]");
							flag5 = (nint)0 == 0;
							num = (nint)typeof(UnityEngine.Object);
						}
						if (!flag5)
						{
							continue;
						}
					}
					return true;
				}
				System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
				num = unchecked((nint)null);
				break;
			}
			throw new NullReferenceException();
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public Actor GetFirstActorOfType(ActorType a_type)
	{
		//IL_000d: Expected I, but got Obj
		//IL_001b: Expected I, but got Obj
		//IL_002b: Expected Obj, but got I
		//IL_0067: Expected Obj, but got I
		//IL_00f8: Expected I, but got Obj
		//IL_02b2: Expected I, but got Obj
		//IL_0168: Expected Obj, but got I
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Expected Obj, but got Unknown
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Expected Obj, but got Unknown
		//IL_032d: Expected Obj, but got I4
		//IL_0347: Expected Obj, but got I4
		//IL_0297: Expected I, but got Obj
		//IL_026b: Expected I, but got Obj
		if ((object)a_type != null)
		{
			nint num = (nint)a_type;
			nint num2 = (nint)typeof(PlayerActorType);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v51 @ rdx_v18 (Il2CppClass<Core.Actors.Types.PlayerActorType>)+130]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ r8_v18 (Il2CppClass<Core.Actors.ActorType>)+130]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v51 @ rdx_v18 (Il2CppClass<Core.Actors.Types.PlayerActorType>)+130]");
			if (num3 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ r8_v18 (Il2CppClass<Core.Actors.ActorType>)+C8]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v68 @ rax_v60+FFFFFFF8+v52 @ rax_v59*8]");
				if (0 == (nint)typeof(PlayerActorType))
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
					PlayerManager playerManager = default;
					return playerManager.LocalPrimaryPlayer;
				}
			}
		}
		Dictionary<int, Actor>.ValueCollection values = m_actors.Values;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v109 @ rax_v22 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Actor>+ValueCollection<System.Int32, Core.Actors.Actor>)+10]");
		if ((nint)0 != 0)
		{
			nint num4 = unchecked((nint)null);
			object obj3 = default;
			object obj4 = default;
			object obj6 = default;
			Actor actor = default;
			while (obj3 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v163 @ stack_-28_v10+2C]");
				if (obj4 == null)
				{
					object obj5 = obj6;
					bool flag;
					do
					{
						object obj7 = obj5;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v163 @ stack_-28_v10+20]");
						if ((nint)obj7 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v163 @ stack_-28_v10+18]");
							object obj8 = 0;
							obj6 = obj5 + 1;
							object obj9 = obj5 * 2;
							object obj10 = obj5 + obj9;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v180 @ r9_v12+20+v708 @ rcx_v18*8]");
							flag = (nint)0 < (nint)0;
							obj5 = obj6;
							continue;
						}
						return null;
					}
					while (flag);
					ActorType actorType = actor.m_actorType;
					bool flag2 = (object)actor.m_actorType == null;
					bool flag3 = (object)a_type == null;
					object obj11 = flag3 & flag2;
					bool flag4 = obj11 == null;
					object obj12 = !flag4;
					if (obj12 == null)
					{
						bool flag5;
						if ((object)a_type != null)
						{
							if ((object)actor.m_actorType != null)
							{
								object obj13 = (object)actor.m_actorType - (object)a_type;
								flag5 = obj13 == null;
							}
							else
							{
								flag5 = ((UnityEngine.Object)a_type).m_CachedPtr == (IntPtr)0;
								num4 = (nint)typeof(UnityEngine.Object);
							}
						}
						else
						{
							flag5 = ((UnityEngine.Object)actorType).m_CachedPtr == (IntPtr)0;
							num4 = (nint)typeof(UnityEngine.Object);
						}
						if (!flag5)
						{
							continue;
						}
					}
					return actor;
				}
				System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
				num4 = unchecked((nint)null);
				break;
			}
			throw new NullReferenceException();
		}
		return (Actor)(object)new NullReferenceException();
	}

	public void GetActorsOfType(ActorType a_type, ref List<Actor> a_actorCache, bool a_ignoreDestroyed = false)
	{
		//IL_0093: Expected Obj, but got I
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Expected Obj, but got Unknown
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Expected Obj, but got Unknown
		//IL_0159: Expected Obj, but got I
		//IL_0316: Expected Obj, but got I4
		//IL_0330: Expected Obj, but got I4
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Expected Obj, but got Unknown
		Dictionary<int, Actor>.ValueCollection values = m_actors.Values;
		List<int> list = null;
		IntPtr intPtr = default;
		object obj = default;
		object obj3 = default;
		int item = default;
		while (intPtr != (IntPtr)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v178 @ stack_-38_v4 (Il2CppMethodInfo)+2C]");
			if (obj == null)
			{
				object obj2 = obj3;
				object obj6;
				bool flag;
				do
				{
					object obj4 = obj2;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v178 @ stack_-38_v4 (Il2CppMethodInfo)+20]");
					if ((nint)obj4 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v178 @ stack_-38_v4 (Il2CppMethodInfo)+18]");
						object obj5 = 0;
						obj6 = obj2 + 1;
						object obj7 = obj2 * 2;
						object obj8 = obj2 + obj7;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v353 @ r9_v9+20+v502 @ rcx_v20*8]");
						flag = (nint)0 < (nint)0;
						obj2 = obj6;
						continue;
					}
					return;
				}
				while (flag);
				if (a_ignoreDestroyed)
				{
					list = m_actorsToDestroy;
					List<int> actorsToDestroy = m_actorsToDestroy;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v348 @ stack_-28_v17 (System.Int32)+20]");
					bool flag2 = actorsToDestroy.Contains(0);
					obj3 = obj6;
					if (flag2)
					{
						continue;
					}
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v348 @ stack_-28_v17 (System.Int32)+30]");
				object obj9 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v348 @ stack_-28_v17 (System.Int32)+30]");
				bool flag3 = (nint)0 == 0;
				bool flag4 = (object)a_type == null;
				object obj10 = flag4 & flag3;
				bool flag5 = obj10 == null;
				object obj11 = !flag5;
				if (obj11 == null)
				{
					bool flag6;
					if ((object)a_type != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v348 @ stack_-28_v17 (System.Int32)+30]");
						if ((nint)0 != 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v348 @ stack_-28_v17 (System.Int32)+30]");
							object obj12 = 0 - a_type;
							flag6 = obj12 == null;
						}
						else
						{
							flag6 = ((UnityEngine.Object)a_type).m_CachedPtr == (IntPtr)0;
							list = (List<int>)(object)typeof(UnityEngine.Object);
						}
					}
					else
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v340 @ rbx_v13+10]");
						flag6 = (nint)0 == 0;
						list = (List<int>)(object)typeof(UnityEngine.Object);
					}
					bool flag7 = !flag6;
					obj3 = obj6;
					if (flag7)
					{
						continue;
					}
				}
				list = (List<int>)(object)a_actorCache;
				bool flag8 = ((List<int>)(object)a_actorCache).Contains(item);
				obj3 = obj6;
				if (!flag8)
				{
					bool flag9 = ((List<int>)(object)a_actorCache).Contains(item);
					obj3 = obj6;
				}
				continue;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			list = null;
			break;
		}
		throw new NullReferenceException();
	}

	public void GetActorsOfType(ActorType a_type, ref HashSet<int> a_actors, bool a_ignoreDestroyed = false)
	{
		//IL_00f0: Expected Obj, but got I
		//IL_0128: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F2A2BC]");
		bool flag = (nint)0 != 0;
		if (!m_actorsByType.TryGetValue(a_type, out var value))
		{
			return;
		}
		if (a_ignoreDestroyed)
		{
			HashSet<int> hashSet = value;
			HashSet<int>.Enumerator enumerator = default;
			nint num2 = default;
			object obj = default;
			while (true)
			{
				if (!enumerator.MoveNext())
				{
					return;
				}
				List<int> actorsToDestroy = m_actorsToDestroy;
				if (m_actorsToDestroy != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v244 @ rcx_v4 (System.Collections.Generic.List`1<System.Int32>)+18]");
					bool flag2 = (nint)0 == 0;
					nint num = num2;
					HashSet<int> hashSet2 = hashSet;
					bool flag3 = flag;
					if (!flag2)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v244 @ rcx_v4 (System.Collections.Generic.List`1<System.Int32>)+18]");
						hashSet2 = (HashSet<int>)0;
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18017AEC0");
						flag3 = (nint)obj != -1;
						num = 0;
						num2 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v244 @ rcx_v4 (System.Collections.Generic.List`1<System.Int32>)+18]");
						hashSet = (HashSet<int>)0;
						flag = flag3;
						if (flag3)
						{
							continue;
						}
					}
					if (a_actors == null)
					{
						break;
					}
					bool flag4 = a_actors.AddIfNotPresent(0);
					num2 = num;
					hashSet = hashSet2;
					flag = flag3;
					continue;
				}
				throw new NullReferenceException();
			}
			throw new NullReferenceException();
		}
		ListExtensions.AddAll(a_actors, value);
	}

	public void GetActorsOfType(Type a_type, ref List<Actor> a_actorCache)
	{
		//IL_0093: Expected Obj, but got I
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Expected Obj, but got Unknown
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Expected Obj, but got Unknown
		//IL_00fe: Expected Obj, but got I
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Expected Obj, but got Unknown
		Dictionary<int, Actor>.ValueCollection values = m_actors.Values;
		Type type = null;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		Type a_type2 = default;
		while (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v157 @ stack_-28_v4+2C]");
			if (obj2 == null)
			{
				object obj3 = obj4;
				object obj7;
				bool flag;
				do
				{
					object obj5 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v157 @ stack_-28_v4+20]");
					if ((nint)obj5 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v157 @ stack_-28_v4+18]");
						object obj6 = 0;
						obj7 = obj3 + 1;
						object obj8 = obj3 * 2;
						object obj9 = obj3 + obj8;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v316 @ r9_v9+20+v430 @ rcx_v17*8]");
						flag = (nint)0 < (nint)0;
						obj3 = obj7;
						continue;
					}
					return;
				}
				while (flag);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v312 @ stack_-18_v14+30]");
				object obj10 = 0;
				object obj11 = obj10 + 32;
				Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
				bool flag2 = TypeExtensions.InheritsFrom(a_type2, a_type);
				bool flag3 = !flag2;
				obj4 = obj7;
				if (!flag3)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180016970");
					obj4 = obj7;
				}
				continue;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			type = null;
			break;
		}
		throw new NullReferenceException();
	}

	public void GetActorsOfType<T>(ref List<Actor> a_actorCache)
	{
		//IL_00c0: Expected Obj, but got I
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Expected Obj, but got Unknown
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Expected Obj, but got Unknown
		//IL_012b: Expected Obj, but got I
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Expected Obj, but got Unknown
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r8 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		Dictionary<int, Actor> actors = m_actors;
		Dictionary<int, Actor>.ValueCollection values = m_actors.Values;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		object obj13 = default;
		Type a_type = default;
		Type a_baseType = default;
		while (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v199 @ stack_-28_v4+2C]");
			if (obj2 == null)
			{
				object obj3 = obj4;
				object obj7;
				bool flag;
				do
				{
					object obj5 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v199 @ stack_-28_v4+20]");
					if ((nint)obj5 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v199 @ stack_-28_v4+18]");
						object obj6 = 0;
						obj7 = obj3 + 1;
						object obj8 = obj3 * 2;
						object obj9 = obj3 + obj8;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v363 @ r9_v9+20+v481 @ rcx_v16*8]");
						flag = (nint)0 < (nint)0;
						obj3 = obj7;
						continue;
					}
					return;
				}
				while (flag);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v359 @ stack_-18_v14+30]");
				object obj10 = 0;
				object obj11 = obj10 + 32;
				Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
				object obj12 = obj13 + 32;
				Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
				bool flag2 = TypeExtensions.InheritsFrom(a_type, a_baseType);
				bool flag3 = !flag2;
				obj4 = obj7;
				if (!flag3)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180016970");
					obj4 = obj7;
				}
				continue;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			actors = null;
			break;
		}
		throw new NullReferenceException();
	}

	public int GetNumberOfActors(ActorType a_type)
	{
		//IL_0068: Expected I4, but got Obj
		if (m_actorsByType != null)
		{
			if (!m_actorsByType.TryGetValue(a_type, out var value))
			{
				return 0;
			}
			if (value != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v51 @ stack_8_v3 (System.Collections.Generic.HashSet`1<System.Int32>)+20]");
				return 0;
			}
		}
		NullReferenceException ex = new NullReferenceException();
		return (int)ex;
	}

	private unsafe void GetActorsOfTypeInCell<T>(GridCell a_cell, ref List<Actor> a_actorCache, bool a_trueIfNoActions = true) where T : ActorType
	{
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Expected Obj, but got Unknown
		//IL_0149: Expected Obj, but got I
		//IL_0157: Expected VT, but got Obj
		//IL_0199: Expected I4, but got Obj
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v260 @ stack_28_v5 (Core.Actors.Actor)+38]");
		if ((nint)0 == 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v260 @ stack_28_v5 (Core.Actors.Actor)+38]");
			if ((nint)0 == 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B77D0");
			}
		}
		HashSet<int>.Enumerator enumerator = default;
		Type a_type = default;
		while (true)
		{
			if (!enumerator.MoveNext())
			{
				return;
			}
			if (!DisabledActors.CanProcessActions(0, a_trueIfNoActions))
			{
				continue;
			}
			Dictionary<int, Actor> actors = m_actors;
			if (m_actors != null)
			{
				if (m_actors.TryGetValue(0, out var value))
				{
					if (value == null)
					{
						throw new NullReferenceException();
					}
					actors = (Dictionary<int, Actor>)(object)value.m_actorType;
					if ((object)value.m_actorType == null)
					{
						break;
					}
					object obj = actors + 32;
					Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v260 @ stack_28_v5 (Core.Actors.Actor)+38]");
					object obj2 = 0;
					Type typeFromHandle = Type.GetTypeFromHandle((RuntimeTypeHandle)obj2);
					if (TypeExtensions.InheritsFrom(a_type, typeFromHandle))
					{
						bool flag = ((Dictionary<int, Actor>)(object)a_actorCache).TryGetValue((int)value, out *(Actor*)null);
					}
				}
				continue;
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	public unsafe void GetAgentsSpatial(PositionModule.Component.LevelPosition a_position, int a_cellSearchRadius, ref List<int> a_actorCache, bool a_trueIfNoActions = true)
	{
		//IL_0015: Expected Obj, but got I
		//IL_002a: Expected Obj, but got I
		//IL_008e: Expected Obj, but got I
		//IL_006c: Expected Obj, but got I
		//IL_0246: Unknown result type (might be due to invalid IL or missing references)
		//IL_024b: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
		LevelData.Level level = a_position.m_level;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v56 @ rax_v3+88]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ rdx_v2+20+v60 @ rcx_v2 (Core.Level.LevelData+Level)*8]");
		object obj2 = 0;
		if (a_position.m_localOffsetRotation == 0)
		{
			Vector3 vector = a_position.<RawWorldPosition>k__BackingField;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
			object obj3 = 0;
		}
		else
		{
			Vector3 vector = a_position.<RotatedWorldPosition>k__BackingField;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
			object obj3 = 0;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805A68A0");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805A68A0");
		object obj4 = default;
		if ((nint)obj4 < 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v113 @ r15_v2+14]");
		if ((nint)obj4 >= 0)
		{
			return;
		}
		object obj5 = obj4 >> 32;
		if ((nint)obj5 < 0)
		{
			return;
		}
		object obj6 = obj4 >> 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v113 @ r15_v2+18]");
		if ((nint)obj6 >= 0)
		{
			return;
		}
		int num = -a_cellSearchRadius;
		if (num > a_cellSearchRadius)
		{
			return;
		}
		int num2 = -a_cellSearchRadius;
		ref List<int> reference = ref a_actorCache;
		object obj8 = default;
		do
		{
			int num3 = num2;
			do
			{
				object obj7 = obj4 + num;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180018A00");
				if (obj8 != null)
				{
					List<int> list = a_actorCache;
					List<int> obj9 = a_actorCache;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v310 @ rsi_v6 (System.Collections.Generic.List`1<System.Int32>)+18]");
					obj9.InsertRange(0, null);
					reference = ref *(List<int>*)null;
				}
				num3++;
			}
			while (num3 <= a_cellSearchRadius);
			num++;
		}
		while (num <= a_cellSearchRadius);
	}

	public unsafe void GetActorsOfTypeSpatial<T>(PositionModule.Component.LevelPosition a_position, int a_cellSearchRadius, ref List<Actor> a_actorCache, bool a_trueIfNoActions = true) where T : ActorType
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_0018: Expected Obj, but got I
		//IL_00bd: Expected Obj, but got I
		//IL_0060: Expected Obj, but got I
		//IL_00d2: Expected Obj, but got I
		//IL_0136: Expected Obj, but got I
		//IL_0114: Expected Obj, but got I
		//IL_017d: Expected Obj, but got I
		//IL_01b0: Expected Obj, but got I
		//IL_033a: Unknown result type (might be due to invalid IL or missing references)
		//IL_033f: Expected Obj, but got Unknown
		//IL_034c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0351: Expected Obj, but got Unknown
		//IL_0282: Expected Obj, but got I
		//IL_0220: Expected Obj, but got Ref
		//IL_0243: Expected Obj, but got I
		object obj2 = default;
		object obj = (object)(&obj2);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+68]");
		ActorManager actorManager = (ActorManager)0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ r13_v1 (Core.Actors.ActorManager)+38]");
		if ((nint)0 == 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ r13_v1 (Core.Actors.ActorManager)+38]");
			bool flag = (nint)0 != 0;
			ActorManager actorManager2 = (ActorManager)0;
			if (!flag)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B77D0");
				actorManager2 = actorManager;
			}
		}
		_ = 0;
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
		LevelData.Level level = a_position.m_level;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ rax_v3+88]");
		object obj3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v94 @ rdx_v2+20+v82 @ rcx_v2 (Core.Level.LevelData+Level)*8]");
		object obj4 = 0;
		object obj5;
		if (a_position.m_localOffsetRotation == 0)
		{
			Vector3 vector = a_position.<RawWorldPosition>k__BackingField;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
			obj5 = 0;
		}
		else
		{
			Vector3 vector = a_position.<RotatedWorldPosition>k__BackingField;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
			obj5 = 0;
		}
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805A68A0");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805A68A0");
		object obj7 = default;
		object obj6 = obj7;
		object obj8 = default;
		if ((nint)obj8 < 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v111 @ r15_v2+14]");
		if ((nint)obj8 >= 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+68]");
		object obj9 = (nint)0 >> 32;
		if ((nint)obj9 < 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+68]");
		object obj10 = (nint)0 >> 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v111 @ r15_v2+18]");
		if ((nint)obj10 >= 0)
		{
			return;
		}
		int num = -a_cellSearchRadius;
		if (num > a_cellSearchRadius)
		{
			return;
		}
		int num2 = -a_cellSearchRadius;
		object obj11 = obj5;
		object obj14 = default;
		do
		{
			int num3 = num2;
			do
			{
				object obj12 = obj8 + num;
				object obj13 = obj6 + num3;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180018A00");
				if (obj14 != null)
				{
					object obj15 = (object)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 96));
					_ = 0;
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-80]");
					obj11 = 0;
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-80]");
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-70]");
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180FEFE10");
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1+6C]");
				obj6 = 0;
				num3++;
			}
			while (num3 <= a_cellSearchRadius);
			num++;
		}
		while (num <= a_cellSearchRadius);
	}

	public unsafe void GetActorsSpatial(PositionModule.Component.LevelPosition a_position, ActorTypeSelector a_selector, int a_cellSearchRadius, ref List<int> a_actorCache, bool a_trueIfNoActions = true)
	{
		//IL_02cf: Expected Obj, but got VT
		//IL_0117: Expected VT, but got I4
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
		List<int> list = (List<int>)a_position.m_level;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ rax_v3+88]");
		nint num = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v644 @ rdx_v8 (Il2CppMethodInfo)+20+v61 @ rcx_v2 (System.Collections.Generic.List`1<System.Int32>)*8]");
		nint num2 = 0;
		if (a_position.m_localOffsetRotation == 0)
		{
		}
		bool flag = ((HashSet<int>.Enumerator*)typeof(GridHelper))->MoveNext();
		bool flag2 = ((HashSet<int>.Enumerator*)typeof(GridHelper))->MoveNext();
		if ((flag ? 1 : 0) < (false ? 1 : 0))
		{
			return;
		}
		bool flag3 = flag;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v254 @ rcx_v7 (Il2CppClass<Core.Grids.GridHelper>)+14]");
		if ((nint)(flag3 ? 1 : 0) >= (nint)0)
		{
			return;
		}
		int num3 = (flag ? 1 : 0) >> 32;
		if (num3 < 0)
		{
			return;
		}
		int num4 = (flag ? 1 : 0) >> 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v254 @ rcx_v7 (Il2CppClass<Core.Grids.GridHelper>)+18]");
		if ((nint)num4 >= (nint)0)
		{
			return;
		}
		int i = -a_cellSearchRadius;
		HashSet<int>.Enumerator enumerator = (HashSet<int>.Enumerator)0;
		IntPtr intPtr = num2;
		bool a_trueIfNoActions2 = default;
		object obj = default;
		HashSet<int>.Enumerator enumerator2 = default;
		for (int num5 = a_cellSearchRadius; i <= num5; i++)
		{
			int num6 = -num5;
			while (num6 <= num5)
			{
				IntPtr intPtr2;
				if (((HashSet<int>.Enumerator*)intPtr)->MoveNext())
				{
					while (enumerator.MoveNext())
					{
						if (!DisabledActors.CanProcessActions(0, a_trueIfNoActions2))
						{
							continue;
						}
						if (obj != null)
						{
							if (((List<int>)obj).Contains(0))
							{
								continue;
							}
							if (a_selector != null)
							{
								if (a_selector.IsValid(0))
								{
									bool flag4 = obj == null;
									List<int> list2 = (List<int>)obj;
									if (flag4)
									{
										throw new NullReferenceException();
									}
									((List<int>)obj).Add(0);
								}
								continue;
							}
							throw new NullReferenceException();
						}
						throw new NullReferenceException();
					}
					int num7 = 0;
					enumerator = enumerator2;
					intPtr2 = num2;
					num = 0;
				}
				else
				{
					intPtr2 = num2;
				}
				num6++;
				intPtr = intPtr2;
				num5 = a_cellSearchRadius;
			}
		}
	}

	public unsafe void GetActorsSpatial(PositionModule.Component.LevelPosition a_position, int a_cellSearchRadius, ref HashSet<int> a_actorCache)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_001d: Expected Obj, but got I
		//IL_0032: Expected Obj, but got I
		//IL_0096: Expected Obj, but got I
		//IL_0074: Expected Obj, but got I
		//IL_00fa: Expected Obj, but got I
		//IL_012d: Expected Obj, but got I
		//IL_02a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ae: Expected Obj, but got Unknown
		//IL_02bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c0: Expected Obj, but got Unknown
		//IL_019d: Expected VT, but got Ref
		//IL_01e8: Expected Obj, but got I
		//IL_01f1: Expected Obj, but got I4
		object obj2 = default;
		object obj = (object)(&obj2);
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
		LevelData.Level level = a_position.m_level;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ rax_v3+88]");
		object obj3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v70 @ rdx_v3+20+v58 @ rcx_v2 (Core.Level.LevelData+Level)*8]");
		object obj4 = 0;
		object obj5;
		if (a_position.m_localOffsetRotation == 0)
		{
			Vector3 vector = a_position.<RawWorldPosition>k__BackingField;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
			obj5 = 0;
		}
		else
		{
			Vector3 vector = a_position.<RotatedWorldPosition>k__BackingField;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
			obj5 = 0;
		}
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805A68A0");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805A68A0");
		object obj6 = default;
		if ((nint)obj6 < 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v91 @ r15_v3+14]");
		if ((nint)obj6 >= 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+38]");
		object obj7 = (nint)0 >> 32;
		if ((nint)obj7 < 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+38]");
		object obj8 = (nint)0 >> 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v91 @ r15_v3+18]");
		if ((nint)obj8 >= 0)
		{
			return;
		}
		int num = -a_cellSearchRadius;
		if (num > a_cellSearchRadius)
		{
			return;
		}
		int num2 = -a_cellSearchRadius;
		object obj9 = obj5;
		object obj12 = default;
		object obj13 = default;
		do
		{
			int num3 = num2;
			do
			{
				object obj10 = obj6 + num;
				object obj11 = num3 + obj12;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180018A00");
				if (obj13 != null)
				{
					GridCell a_cell = (GridCell)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 112));
					_ = 0;
					_ = 0;
					_ = 0;
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-80]");
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+30]");
					nint num4 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+48]");
					((ActorManager)num4).GetActorsInCell(a_cell, ref *(HashSet<int>*)null);
					obj9 = 0;
				}
				num3++;
			}
			while (num3 <= a_cellSearchRadius);
			num++;
		}
		while (num <= a_cellSearchRadius);
	}

	public unsafe void GetActorsSpatial(PositionModule.Component.LevelPosition a_position, int a_cellSearchRadius, ref List<Actor> a_actorCache, Type a_component)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_001d: Expected Obj, but got I
		//IL_0032: Expected Obj, but got I
		//IL_0096: Expected Obj, but got I
		//IL_0074: Expected Obj, but got I
		//IL_00fa: Expected Obj, but got I
		//IL_012d: Expected Obj, but got I
		//IL_02ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cf: Expected Obj, but got Unknown
		//IL_02dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e1: Expected Obj, but got Unknown
		//IL_019d: Expected VT, but got Ref
		//IL_01be: Expected Obj, but got I
		//IL_020b: Expected Obj, but got I
		//IL_020b: Expected Obj, but got I
		object obj2 = default;
		object obj = (object)(&obj2);
		_ = 0;
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
		LevelData.Level level = a_position.m_level;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ rax_v3+88]");
		object obj3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v69 @ rdx_v3+20+v57 @ rcx_v2 (Core.Level.LevelData+Level)*8]");
		object obj4 = 0;
		object obj5;
		if (a_position.m_localOffsetRotation == 0)
		{
			Vector3 vector = a_position.<RawWorldPosition>k__BackingField;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
			obj5 = 0;
		}
		else
		{
			Vector3 vector = a_position.<RotatedWorldPosition>k__BackingField;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
			obj5 = 0;
		}
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805A68A0");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805A68A0");
		object obj6 = default;
		if ((nint)obj6 < 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ r15_v3+14]");
		if ((nint)obj6 >= 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+48]");
		object obj7 = (nint)0 >> 32;
		if ((nint)obj7 < 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+48]");
		object obj8 = (nint)0 >> 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ r15_v3+18]");
		if ((nint)obj8 >= 0)
		{
			return;
		}
		int num = -a_cellSearchRadius;
		if (num > a_cellSearchRadius)
		{
			return;
		}
		int num2 = -a_cellSearchRadius;
		object obj9 = obj5;
		object obj12 = default;
		object obj13 = default;
		do
		{
			int num3 = num2;
			do
			{
				object obj10 = obj6 + num;
				object obj11 = num3 + obj12;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180018A00");
				if (obj13 != null)
				{
					GridCell a_cell = (GridCell)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 96));
					_ = 0;
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-80]");
					obj9 = 0;
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-80]");
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-70]");
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+40]");
					nint num4 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+58]");
					nint num5 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+60]");
					((ActorManager)num4).GetActorsInCell(a_cell, ref *(List<Actor>*)num5, (Type)0);
				}
				num3++;
			}
			while (num3 <= a_cellSearchRadius);
			num++;
		}
		while (num <= a_cellSearchRadius);
	}

	public int GetActorsSpatial(PositionModule.Component.LevelPosition a_position, int a_cellSearchRadius, Actor[] a_actorCache, Type a_components, bool a_agentsOnly = true)
	{
		//IL_0015: Expected Obj, but got I
		//IL_002f: Invalid comparison between VT and I
		//IL_0226: Expected I4, but got Obj
		//IL_0056: Expected Obj, but got I
		//IL_00ba: Expected Obj, but got I
		//IL_0098: Expected Obj, but got I
		//IL_00cd: Invalid comparison between VT and I4
		//IL_00f1: Invalid comparison between VT and I
		//IL_0116: Expected Obj, but got VT
		//IL_0141: Expected Obj, but got VT
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Expected Obj, but got Unknown
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
		LevelData.Level level = a_position.m_level;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v43 @ rax_v2+88]");
		object obj = 0;
		LevelData.Level level2 = a_position.m_level;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v56 @ rdx_v3+18]");
		GridManager.Grid a_levelGrid;
		Vector2Int vector2Int = default;
		bool flag3;
		if (level2 < (object)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v56 @ rdx_v3+20+v45 @ rcx_v2 (Core.Level.LevelData+Level)*8]");
			a_levelGrid = (GridManager.Grid)0;
			if (a_position.m_localOffsetRotation == 0)
			{
				Vector3 vector = a_position.<RawWorldPosition>k__BackingField;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
				object obj2 = 0;
			}
			else
			{
				Vector3 vector = a_position.<RotatedWorldPosition>k__BackingField;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
				object obj2 = 0;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805A68A0");
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805A68A0");
			if (vector2Int >= (object)0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rdi_v3 (Core.Grids.GridManager+Grid)+14]");
				if (vector2Int < (object)0)
				{
					object obj3 = vector2Int >> 32;
					if ((nint)obj3 >= 0)
					{
						object obj4 = vector2Int >> 32;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rdi_v3 (Core.Grids.GridManager+Grid)+18]");
						object obj5 = obj4 - 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rdi_v3 (Core.Grids.GridManager+Grid)+18]");
						object obj6 = obj4 ^ 0;
						object obj7 = obj4 ^ obj5;
						object obj8 = obj6 & obj7;
						bool flag = (nint)obj8 < 0;
						bool flag2 = (nint)obj5 < 0;
						flag3 = flag2 != flag;
						goto IL_0244;
					}
				}
			}
			flag3 = false;
			goto IL_0244;
		}
		IndexOutOfRangeException ex = new IndexOutOfRangeException();
		return (int)ex;
		IL_0244:
		if (!flag3)
		{
			return 0;
		}
		Actor[] a_actorCache2 = default;
		Type a_components2 = default;
		bool a_agentsOnly2 = default;
		return GetActorsSpatial(a_levelGrid, vector2Int, a_cellSearchRadius, a_actorCache2, a_components2, a_agentsOnly2);
	}

	public unsafe int GetActorsSpatial(GridManager.Grid a_levelGrid, Vector2Int a_gridPos, int a_cellSearchRadius, Actor[] a_actorCache, Type a_components, bool a_agentsOnly = true)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Expected Obj, but got Unknown
		//IL_003f: Expected VT, but got I4
		//IL_0048: Expected VT, but got I4
		//IL_0585: Unknown result type (might be due to invalid IL or missing references)
		//IL_058a: Expected Obj, but got Unknown
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Expected Obj, but got Unknown
		//IL_006f: Expected I4, but got Obj
		//IL_05ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b3: Expected Obj, but got Unknown
		//IL_0463: Unknown result type (might be due to invalid IL or missing references)
		//IL_0468: Expected Obj, but got Unknown
		//IL_0470: Expected Obj, but got I4
		//IL_055b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0560: Expected Obj, but got Unknown
		//IL_00c6: Expected VT, but got I4
		//IL_0209: Expected Obj, but got I
		//IL_0211: Expected I, but got Obj
		//IL_0226: Expected Obj, but got I
		//IL_0267: Expected Obj, but got I
		//IL_029a: Expected Obj, but got I
		//IL_02b4: Expected Obj, but got I4
		//IL_0346: Expected Obj, but got I
		GridManager.Grid grid = a_levelGrid;
		int num = a_cellSearchRadius;
		object obj = a_gridPos - a_cellSearchRadius;
		int num2 = 0;
		Actor value = null;
		Actor actor = null;
		HashSet<int>.Enumerator enumerator = (HashSet<int>.Enumerator)0;
		HashSet<int>.Enumerator enumerator2 = (HashSet<int>.Enumerator)0;
		object obj3 = default;
		object obj2 = obj3;
		ActorManager actorManager = this;
		object obj7 = default;
		object obj8 = default;
		HashSet<int>.Enumerator enumerator4 = default;
		Type a_component = default;
		object obj10 = default;
		HashSet<int>.Enumerator enumerator5 = default;
		while (true)
		{
			object obj4 = a_gridPos + num;
			if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj) > System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj4))
			{
				break;
			}
			object obj5 = obj2 - num;
			int num3 = (int)actor;
			int num4;
			while (true)
			{
				object obj6 = obj2 + num;
				if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj5) > System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj6))
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180018A00");
				if (obj7 != null)
				{
					if (obj8 != null)
					{
						HashSet<int>.Enumerator enumerator3 = (HashSet<int>.Enumerator)0;
					}
					else
					{
						HashSet<int>.Enumerator enumerator3 = enumerator4;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v202 @ r9_v14 (System.Collections.Generic.HashSet`1<System.Int32>+Enumerator<System.Int32>)+20]");
					if ((nint)0 != 0)
					{
						while (enumerator.MoveNext())
						{
							if (!DisabledActors.CanProcessActions(0, a_trueIfNoActions: true))
							{
								continue;
							}
							Type type;
							Actor actor2;
							if (actorManager.m_actors != null)
							{
								if (!actorManager.m_actors.TryGetValue(0, out value))
								{
									continue;
								}
								if (value != null)
								{
									if (!value.HasComponent(a_component))
									{
										continue;
									}
									num4 = num2 + 1;
									bool flag = value == null;
									type = null;
									if (flag)
									{
										goto IL_04fb;
									}
									object obj9 = obj10;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v938 @ rdi_v14+40]");
									type = (Type)0;
									nint num5 = (nint)value;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v938 @ rdi_v14+40]");
									if (RuntimeTypeHandle.type_is_assignable_from((Type)0, (Type)(object)value))
									{
										actor2 = value;
										goto IL_0522;
									}
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v365 @ r15_v14 (Il2CppClass<Core.Actors.Actor>)+136]");
									object obj11 = (nint)0 & (nint)0x10;
									if (obj11 != null)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v383 @ rdi_v13 (System.Type)+118]");
										object obj12 = (nint)0 & (nint)0x20;
										bool flag2 = obj12 == null;
										object obj13 = !flag2;
										if (obj13 == null)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v383 @ rdi_v13 (System.Type)+2A]");
											if ((nint)0 != 19)
											{
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v383 @ rdi_v13 (System.Type)+2A]");
												if ((nint)0 != 30)
												{
													goto IL_03ae;
												}
											}
										}
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v383 @ rdi_v13 (System.Type)+70]");
										if ((nint)0 != 0)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v383 @ rdi_v13 (System.Type)+70]");
											object obj14 = 0;
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1052 @ rax_v44+28]");
											if ((nint)0 != 0)
											{
												Actor actor3 = value;
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1052 @ rax_v44+28]");
												if (((Dictionary<int, Actor>)(object)actor3).TryGetValue(0, out *(Actor*)null))
												{
													actor2 = value;
													goto IL_0522;
												}
											}
										}
										goto IL_03ae;
									}
									goto IL_053f;
								}
								throw new NullReferenceException();
							}
							throw new NullReferenceException();
							IL_04fb:
							int num6 = num2;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v69 @ stack_28+18]");
							if ((nint)num6 < (nint)0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v69 @ stack_28+18]");
								bool flag3 = (nint)num4 < (nint)0;
								num2 = num4;
								if (flag3)
								{
									continue;
								}
								goto IL_0423;
							}
							throw new IndexOutOfRangeException();
							IL_0522:
							if (actor2 != null)
							{
								actorManager = this;
								goto IL_04fb;
							}
							goto IL_053f;
							IL_03ae:
							Type type2 = type;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25080]");
							bool flag4 = (object)type2 != null;
							actor2 = null;
							if (!flag4)
							{
								actor2 = value;
							}
							goto IL_0522;
							IL_053f:
							ArrayTypeMismatchException ex = new ArrayTypeMismatchException();
							throw ex;
						}
						num3 = 0;
						enumerator = enumerator5;
						enumerator2 = enumerator5;
						obj2 = obj3;
						goto IL_0552;
					}
				}
				obj2 = obj3;
				goto IL_0552;
				IL_0552:
				object obj15 = obj5 + 1;
				obj5 = obj15;
				grid = a_levelGrid;
				num = a_cellSearchRadius;
			}
			obj++;
			actor = (Actor)num3;
			continue;
			IL_0423:
			num2 = num4;
			break;
		}
		return num2;
	}

	public unsafe bool GetFirstActorSpatial(PositionModule.Component.LevelPosition a_position, int a_cellSearchRadius, out Actor a_actorReturn, Type a_component)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_001d: Expected Obj, but got I
		//IL_0037: Invalid comparison between VT and I
		//IL_04c4: Expected I4, but got Obj
		//IL_005e: Expected Obj, but got I
		//IL_00c2: Expected Obj, but got I
		//IL_00a0: Expected Obj, but got I
		//IL_0502: Expected Obj, but got I
		//IL_0111: Expected Obj, but got I
		//IL_0144: Expected Obj, but got I
		//IL_0179: Expected Obj, but got I4
		//IL_0182: Unknown result type (might be due to invalid IL or missing references)
		//IL_0187: Expected Obj, but got Unknown
		//IL_01af: Expected Obj, but got I4
		//IL_01b8: Expected Obj, but got I4
		//IL_01c1: Expected Obj, but got I4
		//IL_01ca: Expected Obj, but got I4
		//IL_01e3: Expected Obj, but got I4
		//IL_01ec: Expected Obj, but got I4
		//IL_0349: Unknown result type (might be due to invalid IL or missing references)
		//IL_034e: Expected Obj, but got Unknown
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_0225: Expected Obj, but got Unknown
		//IL_0414: Unknown result type (might be due to invalid IL or missing references)
		//IL_0419: Expected Obj, but got Unknown
		//IL_030e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0313: Expected Obj, but got Unknown
		//IL_0388: Expected VT, but got Ref
		//IL_03a9: Expected Obj, but got I
		//IL_03d3: Expected Obj, but got I
		//IL_03f8: Expected Obj, but got I
		//IL_03f8: Expected Obj, but got I
		//IL_023c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0241: Expected Obj, but got Unknown
		//IL_0448: Expected Obj, but got I
		//IL_0451: Expected Obj, but got I4
		//IL_033b: Expected Obj, but got I4
		//IL_02ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cf: Expected Obj, but got Unknown
		//IL_02d3: Unsupported input type for neg.
		//IL_02d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d8: Expected Obj, but got Unknown
		//IL_0300: Expected Obj, but got I4
		//IL_0278: Unknown result type (might be due to invalid IL or missing references)
		//IL_027d: Expected Obj, but got Unknown
		//IL_0281: Unsupported input type for neg.
		//IL_0281: Unknown result type (might be due to invalid IL or missing references)
		//IL_0286: Expected Obj, but got Unknown
		//IL_02ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b3: Expected Obj, but got Unknown
		//IL_02bc: Expected Obj, but got I4
		object obj2 = default;
		object obj = (object)(&obj2);
		_ = 0;
		_ = 0;
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
		LevelData.Level level = a_position.m_level;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v56 @ rax_v3+88]");
		object obj3 = 0;
		LevelData.Level level2 = a_position.m_level;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v72 @ rdx_v3+18]");
		if (level2 < (object)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v72 @ rdx_v3+20+v60 @ rcx_v2 (Core.Level.LevelData+Level)*8]");
			object obj4 = 0;
			object obj5;
			if (a_position.m_localOffsetRotation == 0)
			{
				Vector3 vector = a_position.<RawWorldPosition>k__BackingField;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+28]");
				obj5 = 0;
			}
			else
			{
				Vector3 vector = a_position.<RotatedWorldPosition>k__BackingField;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_position @ rdx (Core.Actors.Modules.PositionModule+Component+LevelPosition)+34]");
				obj5 = 0;
			}
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805A68A0");
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805A68A0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+58]");
			object obj6 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+58]");
			if ((nint)0 >= (nint)0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+58]");
				nint num = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v149 @ rcx_v5+14]");
				if (num < 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+58]");
					object obj7 = (nint)0 >> 32;
					if ((nint)obj7 >= 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+58]");
						object obj8 = (nint)0 >> 32;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v149 @ rcx_v5+18]");
						if ((nint)obj8 < 0)
						{
							object obj9 = a_cellSearchRadius * 2;
							object obj10 = obj9 + 1;
							object obj11 = obj10 * obj10;
							bool flag = (nint)obj11 <= 0;
							object obj12 = 1;
							object obj13 = 1;
							object obj14 = 0;
							object obj15 = 0;
							object obj16 = obj4;
							object obj17 = obj5;
							object obj18 = 0;
							object obj19 = 0;
							if (!flag)
							{
								object obj25 = default;
								while (true)
								{
									bool flag2 = obj18 == null;
									if (!flag2)
									{
										object obj20 = obj18 - 1;
										if (!flag2)
										{
											object obj21 = obj20 - 1;
											if (!flag2)
											{
												if ((nint)obj21 == 1)
												{
													obj19--;
													object obj22 = 0 - obj19;
													if (obj22 == obj12)
													{
														obj12++;
														obj18 = 0;
													}
												}
											}
											else
											{
												obj15--;
												object obj23 = 0 - obj15;
												if (obj23 == obj12)
												{
													obj18 = 3;
												}
											}
										}
										else
										{
											obj19++;
											if (obj19 == obj12)
											{
												obj18 = 2;
											}
										}
									}
									else
									{
										obj15++;
										if (obj15 == obj12)
										{
											obj18 = obj13;
										}
									}
									object obj24 = obj6 + obj15;
									Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180018A00");
									if (obj25 != null)
									{
										GridCell a_cell = (GridCell)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 80));
										_ = 0;
										_ = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-70]");
										obj17 = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-80]");
										_ = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-70]");
										_ = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1-60]");
										obj = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+50]");
										nint num2 = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+70]");
										if (((ActorManager)num2).GetFirstActorInCell(a_cell, out a_actorReturn, (Type)0))
										{
											return true;
										}
									}
									obj14++;
									if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj14) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj11))
									{
										break;
									}
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v10 @ rbp_v1+58]");
									obj6 = 0;
									obj13 = 1;
									obj16 = obj4;
								}
							}
						}
					}
				}
			}
			ref Actor reference = ref *(Actor*)null;
			return false;
		}
		IndexOutOfRangeException ex = new IndexOutOfRangeException();
		return (byte)(int)ex != 0;
	}

	public unsafe bool GetFirstActorInCell(GridCell a_cell, out Actor a_actorReturn, Type a_component)
	{
		HashSet<int>.Enumerator enumerator = default;
		while (true)
		{
			ref Actor reference;
			if (enumerator.MoveNext())
			{
				if (!DisabledActors.CanProcessActions(0, a_trueIfNoActions: true))
				{
					continue;
				}
				if (m_actors == null)
				{
					break;
				}
				if (m_actors.TryGetValue(0, out var value))
				{
					if (value == null)
					{
						throw new NullReferenceException();
					}
					if (value.HasComponent(a_component))
					{
						reference = ref *(Actor*)value;
						return true;
					}
				}
				continue;
			}
			reference = ref *(Actor*)null;
			return false;
		}
		throw new NullReferenceException();
	}

	private unsafe void GetActorsInCell(GridCell a_cell, ref List<Actor> a_actorCache, Type a_component)
	{
		//IL_00cd: Expected I4, but got Obj
		HashSet<int>.Enumerator enumerator = default;
		while (true)
		{
			if (!enumerator.MoveNext())
			{
				return;
			}
			if (!DisabledActors.CanProcessActions(0, a_trueIfNoActions: true))
			{
				continue;
			}
			if (m_actors != null)
			{
				if (m_actors.TryGetValue(0, out var value))
				{
					if (value == null)
					{
						break;
					}
					if (value.HasComponent(a_component))
					{
						bool flag = ((Dictionary<int, Actor>)(object)a_actorCache).TryGetValue((int)value, out *(Actor*)null);
					}
				}
				continue;
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	private void GetActorsInCell(GridCell a_cell, ref HashSet<int> a_actorCache)
	{
		HashSet<int>.Enumerator enumerator = default;
		while (true)
		{
			if (!enumerator.MoveNext())
			{
				return;
			}
			if (DisabledActors.CanProcessActions(0, a_trueIfNoActions: true))
			{
				if (a_actorCache == null)
				{
					break;
				}
				bool flag = a_actorCache.AddIfNotPresent(0);
			}
		}
		throw new NullReferenceException();
	}

	public unsafe bool FindChildWithName(int a_actorId, string a_pathActorName, bool a_checkSelf, out Actor a_actor)
	{
		//IL_0768: Expected Obj, but got I4
		//IL_0798: Expected I, but got Obj
		//IL_009b: Expected I4, but got Obj
		//IL_00a3: Expected I4, but got Obj
		//IL_0840: Expected Obj, but got I4
		//IL_088f: Expected Obj, but got I4
		//IL_03eb: Expected Obj, but got I4
		//IL_0163: Expected Obj, but got I
		//IL_0183: Expected Obj, but got I4
		//IL_070f: Expected I, but got Obj
		//IL_01d1: Expected Obj, but got I4
		//IL_06cc: Expected Obj, but got I4
		//IL_01fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Expected Obj, but got Unknown
		//IL_0434: Expected Obj, but got I4
		//IL_07fc: Expected Obj, but got I4
		//IL_0482: Expected Obj, but got I4
		//IL_04d0: Expected Obj, but got I4
		//IL_0270: Expected Obj, but got I4
		//IL_0502: Unknown result type (might be due to invalid IL or missing references)
		//IL_0507: Expected I4, but got Unknown
		//IL_0510: Expected Obj, but got I4
		//IL_051f: Expected Obj, but got I4
		//IL_0540: Expected Obj, but got I4
		//IL_0588: Expected Obj, but got I4
		//IL_034f: Expected I8, but got I
		//IL_0358: Unknown result type (might be due to invalid IL or missing references)
		//IL_035d: Expected Ref, but got Unknown
		//IL_036b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0370: Expected Ref, but got Unknown
		//IL_03a9: Expected Obj, but got Ref
		//IL_0690: Unknown result type (might be due to invalid IL or missing references)
		//IL_0695: Expected Obj, but got Unknown
		//IL_0637: Expected I8, but got I
		//IL_0640: Unknown result type (might be due to invalid IL or missing references)
		//IL_0645: Expected Ref, but got Unknown
		//IL_064e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0653: Expected Ref, but got Unknown
		//IL_0679: Expected I, but got I8
		object obj = 0;
		Dictionary<int, Actor> actors = m_actors;
		bool flag = m_actors == null;
		bool flag2 = a_checkSelf;
		string text = default;
		nint num = (nint)text;
		int num2 = a_actorId;
		Actor value;
		Actor value2;
		if (!flag)
		{
			bool flag3 = m_actors.TryGetValue(a_actorId, out value);
			bool flag4 = !flag3;
			nint num3 = 0;
			num = (nint)(&value);
			num2 = a_actorId;
			if (flag4)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_value_box\"");
				object arg = default;
				string message = $"Unable to find actor with id {arg}";
				Exception ex = new Exception(message);
				throw ex;
			}
			if (text == null || text._stringLength <= 0)
			{
				obj = value;
				goto IL_06bd;
			}
			bool flag5 = (byte)(int)(~value) != 0;
			flag2 = (byte)(int)value != 0;
			num = (nint)(&value);
			num2 = a_actorId;
			if (!flag5)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v159 @ stack_8_v12 (Core.Actors.Actor)+60]");
				flag2 = false;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v159 @ stack_8_v12 (Core.Actors.Actor)+60]");
				bool flag6 = (byte)(~(nuint)0u) != 0;
				num = (nint)(&value);
				num2 = a_actorId;
				if (!flag6)
				{
					object obj2 = default;
					object obj4 = default;
					object obj6 = default;
					nint num4;
					object obj3;
					bool flag8;
					while (true)
					{
						bool flag7 = obj2 == null;
						obj3 = 0;
						flag8 = flag2;
						num4 = (flag2 ? 1 : 0);
						num = 0;
						num2 = a_actorId;
						if (!flag7)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v178 @ stack_-50_v14+1C]");
							if (obj4 != null)
							{
								break;
							}
							object obj5 = obj6;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v178 @ stack_-50_v14+18]");
							if ((nint)obj5 >= 0)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v178 @ stack_-50_v14+10]");
							object obj7 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v178 @ stack_-50_v14+10]");
							bool flag9 = (nint)0 == 0;
							obj3 = 0;
							flag8 = flag2;
							num4 = (flag2 ? 1 : 0);
							num = 0;
							num2 = a_actorId;
							if (!flag9)
							{
								object obj8 = obj6;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v320 @ rdx_v32+18]");
								bool flag10 = (nint)obj8 >= 0;
								obj3 = 0;
								flag8 = flag2;
								num = 0;
								num2 = a_actorId;
								if (!flag10)
								{
									object obj9 = obj6 + 1;
									bool flag11 = m_actors == null;
									obj3 = 0;
									flag8 = flag2;
									num4 = (flag2 ? 1 : 0);
									num = 0;
									num2 = a_actorId;
									if (!flag11)
									{
										Dictionary<int, Actor> actors2 = m_actors;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v320 @ rdx_v32+20+v306 @ stack_-48_v13*4]");
										bool flag12 = actors2.TryGetValue(0, out value2);
										bool flag13 = !flag12;
										obj6 = obj9;
										flag2 = false;
										actors = m_actors;
										if (flag13)
										{
											continue;
										}
										bool flag14 = value2 == null;
										obj3 = 0;
										flag8 = false;
										num4 = 0;
										num = (nint)(&value2);
										num2 = a_actorId;
										if (!flag14)
										{
											actors = (Dictionary<int, Actor>)(object)value2.Name;
											if ((object)value2.Name != text)
											{
												bool flag15 = value2.Name == null;
												obj6 = obj9;
												flag2 = false;
												if (flag15)
												{
													continue;
												}
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v984 @ rcx_v30 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Actor>)+10]");
												bool flag16 = (nint)0 != text._stringLength;
												obj6 = obj9;
												flag2 = false;
												if (flag16)
												{
													continue;
												}
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v984 @ rcx_v30 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Actor>)+10]");
												nint num5 = 0;
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v984 @ rcx_v30 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Actors.Actor>)+10]");
												ulong length = (ulong)(num5 + 0);
												ref byte second = ref *(byte*)(text + 20);
												ref byte reference = ref *(byte*)(value2.Name + 20);
												bool flag17 = System.SpanHelpers.SequenceEqual(ref reference, ref second, length);
												bool flag18 = !flag17;
												obj6 = obj9;
												flag2 = false;
												actors = (Dictionary<int, Actor>)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference);
												if (flag18)
												{
													continue;
												}
											}
											goto IL_03b7;
										}
										throw new NullReferenceException();
									}
									throw new NullReferenceException();
								}
								num4 = (flag2 ? 1 : 0);
								throw new IndexOutOfRangeException();
							}
							throw new NullReferenceException();
						}
						throw new NullReferenceException();
					}
					bool flag19 = obj2 == null;
					obj3 = 0;
					flag8 = flag2;
					num4 = (flag2 ? 1 : 0);
					num = 0;
					nint num6 = 0;
					num2 = a_actorId;
					if (!flag19)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v178 @ stack_-50_v14+1C]");
						bool flag20 = obj4 != null;
						obj3 = 0;
						flag8 = flag2;
						num4 = (flag2 ? 1 : 0);
						num = 0;
						num2 = a_actorId;
						if (!flag20)
						{
							if (!a_checkSelf)
							{
								goto IL_06c3;
							}
							bool flag21 = value == null;
							obj3 = 0;
							flag8 = flag2;
							num = 0;
							num2 = a_actorId;
							if (!flag21)
							{
								ActorType actorType = value.m_actorType;
								bool flag22 = (object)value.m_actorType == null;
								obj3 = 0;
								flag8 = flag2;
								num = 0;
								num2 = a_actorId;
								if (!flag22)
								{
									ActorModule[] modules = actorType.m_modules;
									bool flag23 = actorType.m_modules == null;
									obj3 = 0;
									flag8 = flag2;
									num = 0;
									num2 = a_actorId;
									if (!flag23)
									{
										num2 = actorType.m_modules + 32;
										object obj10 = 0;
										num = 0;
										object obj12 = default;
										for (object obj11 = 0; (nint)obj11 < modules.Length; obj10++, num2 += 8, obj11 = obj10)
										{
											bool flag24 = (nint)obj10 >= modules.Length;
											obj3 = 0;
											flag8 = flag2;
											num3 = (flag2 ? 1 : 0);
											if (!flag24)
											{
												int value3 = ((int*)num2)->m_value;
												bool flag25 = ((int*)num2)->m_value == 0;
												obj3 = 0;
												flag8 = flag2;
												if (!flag25)
												{
													int value4 = ((int*)value3)->m_value;
													Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v1240 @ rdx_v26 (System.Int32)+178] (should have been resolved before IL gen)");
													if (obj12 != text)
													{
														if (obj12 == null)
														{
															continue;
														}
														Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1243 @ rax_v60+10]");
														if ((nint)0 != text._stringLength)
														{
															continue;
														}
														Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1243 @ rax_v60+10]");
														nint num7 = 0;
														Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1243 @ rax_v60+10]");
														ulong num8 = (ulong)(num7 + 0);
														bool flag26 = System.SpanHelpers.SequenceEqual(ref *(byte*)(obj12 + 20), ref *(byte*)(text + 20), num8);
														flag2 = false;
														num = (nint)num8;
														if (!flag26)
														{
															continue;
														}
													}
													goto IL_06b0;
												}
												goto IL_06e4;
											}
											throw new IndexOutOfRangeException();
										}
										goto IL_06c3;
									}
								}
							}
							goto IL_06e4;
						}
						System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
						num6 = unchecked((nint)null);
					}
					throw new NullReferenceException();
				}
			}
		}
		goto IL_06e4;
		IL_06b0:
		obj = value;
		goto IL_06bd;
		IL_06bd:
		return true;
		IL_06c3:
		obj = 0;
		return false;
		IL_03b7:
		obj = value2;
		goto IL_06bd;
		IL_06e4:
		throw new NullReferenceException();
	}

	public ActorType GetActorType(int a_actorId)
	{
		ActorManager actorManager = SingletonManager<ActorManager>.s_instance;
		if ((object)SingletonManager<ActorManager>.s_instance != null && actorManager.m_actors != null)
		{
			if (!actorManager.m_actors.TryGetValue(a_actorId, out var value))
			{
				return null;
			}
			if (value != null)
			{
				return value.m_actorType;
			}
		}
		return (ActorType)(object)new NullReferenceException();
	}

	public int GetActorWithStaticID(UID a_sourceDestinationActor)
	{
		//IL_000e: Invalid comparison between VT and I4
		//IL_0124: Expected I4, but got Obj
		if (a_sourceDestinationActor != (UID)(object)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_sourceDestinationActor @ rdx (Core.Utils.UID)+18]");
			if ((nint)0 == 2)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_sourceDestinationActor @ rdx (Core.Utils.UID)+20]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_sourceDestinationActor @ rdx (Core.Utils.UID)+28]");
					if ((nint)0 > (nint)0)
					{
						if (m_uidToActors != null)
						{
							if (!((Dictionary<UID, object>)(object)m_uidToActors).TryGetValue(a_sourceDestinationActor, out object value))
							{
								goto IL_0110;
							}
							if (value != null)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ stack_10_v4 (System.Object)+20]");
								return 0;
							}
						}
						NullReferenceException ex = new NullReferenceException();
						return (int)ex;
					}
				}
			}
		}
		goto IL_0110;
		IL_0110:
		return 0;
	}

	private unsafe void CalculateTouchedActors()
	{
		//IL_03d6: Expected VT, but got I
		//IL_004a: Expected VT, but got I4
		//IL_0052: Expected VT, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F2A2CC]");
		bool flag = (nint)0 != 0;
		IntPtr intPtr = default;
		bool flag2 = ((List<UID>)(object)this).Contains((UID)(nint)intPtr);
		Dictionary<LevelData.Level, GridManager.Grid>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			bool flag3 = enumerator.MoveNext();
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm6,8\"");
			Dictionary<LevelData.Level, GridManager.Grid>.Enumerator enumerator2 = (Dictionary<LevelData.Level, GridManager.Grid>.Enumerator)0;
			Dictionary<LevelData.Level, GridManager.Grid>.Enumerator enumerator3 = (Dictionary<LevelData.Level, GridManager.Grid>.Enumerator)(&enumerator);
			throw new NullReferenceException();
		}
	}

	public void InitLoadedActors()
	{
		//IL_0093: Expected Obj, but got I
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Expected Obj, but got Unknown
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Expected Obj, but got Unknown
		Dictionary<int, Actor>.ValueCollection values = m_actors.Values;
		ActorManager actorManager = null;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		Actor a_actor = default;
		while (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v149 @ stack_-28_v4+2C]");
			if (obj2 == null)
			{
				object obj3 = obj4;
				bool flag;
				do
				{
					object obj5 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v149 @ stack_-28_v4+20]");
					if ((nint)obj5 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v149 @ stack_-28_v4+18]");
						object obj6 = 0;
						obj4 = obj3 + 1;
						object obj7 = obj3 * 2;
						object obj8 = obj3 + obj7;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v388 @ rax_v24+20+v386 @ rdx_v9*8]");
						flag = (nint)0 < (nint)0;
						obj3 = obj4;
						continue;
					}
					return;
				}
				while (flag);
				InitLoadedActor(a_actor);
				continue;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			actorManager = null;
			break;
		}
		throw new NullReferenceException();
	}

	public void NetworkAddActor(Actor a_actor)
	{
		AddActor(a_actor);
		Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 27 Invalid \"Jump target not found in method: 0x180D168C0\"");
		throw new NullReferenceException();
	}

	private unsafe void AddActorComponent(ActorType a_actorType, int a_actorId)
	{
		//IL_004f: Expected VT, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180030660");
		object obj = default;
		if (obj == null)
		{
			ActorComponent actorComponent = new ActorComponent(a_actorType, a_actorId);
			object obj2 = default;
			bool a_triggerCommitEvent = default;
			ActorComponent.Components.Add(a_actorId, (ActorComponent)(&obj2), a_replaceIfExists: false, a_triggerCommitEvent);
		}
	}

	public void InitNetworkLoadedActor(Actor a_actor)
	{
		InitLoadedActor(a_actor);
	}

	private unsafe void InitLoadedActor(Actor a_actor)
	{
		//IL_0093: Expected Obj, but got Ref
		//IL_00d2: Expected Obj, but got I
		//IL_00e4: Expected Obj, but got Ref
		//IL_02e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ea: Expected Obj, but got Unknown
		ActorType actorType = a_actor.m_actorType;
		AddActorComponent(a_actor.m_actorType, a_actor.m_id);
		a_actor.m_actorType.Init(a_actor);
		RegisterActorType(a_actor.m_actorType, a_actor);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
		bool flag = (object)a_actor.m_actorType == null;
		object obj2 = default;
		object obj = (object)(&obj2);
		if (!flag)
		{
			ActorModule[] modules = actorType.m_modules;
			bool flag2 = actorType.m_modules == null;
			Actor actor = null;
			Actor actor2 = null;
			string text = (string)0;
			bool flag3 = false;
			obj = (object)(&obj2);
			if (!flag2)
			{
				ref Actor a_actor2 = default;
				ActorManager actorManager = default;
				object obj3 = default;
				while (true)
				{
					if ((nint)actor2 < modules.Length)
					{
						if (modules[(object)actor2] != null)
						{
							if (modules[(object)actor2].CreateActor)
							{
								string id = modules[(object)actor2].Id;
								bool flag4 = FindChildWithName(a_actor.m_id, id, a_checkSelf: false, out a_actor2);
								bool flag5 = !flag4;
								text = id;
								flag3 = false;
								if (!flag5)
								{
									if ((object)actorManager == null)
									{
										throw new NullReferenceException();
									}
									Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180016B30");
									if (obj3 != null)
									{
										object id2 = modules[(object)actor2].Id;
										string a_message = $"Error, FindChildWithName has returned an actor that we have already processed: {a_actor}, {id2}";
										Log.Error(a_message);
									}
									if (actor == null)
									{
										throw new NullReferenceException();
									}
									AddActorComponent(actor.m_actorType, actor.m_id);
									modules[(object)actor2].Init(actor);
									if ((object)actorManager == null)
									{
										break;
									}
									Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180016970");
									text = null;
									flag3 = false;
								}
							}
							actor2 = (Actor)(actor2 + 1);
							continue;
						}
						throw new NullReferenceException();
					}
					a_actor.RegisterEventListeners();
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18076E570");
					return;
				}
				throw new NullReferenceException();
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	public ActorManager()
	{
		List<UID> touchedSourceActors = new List<UID>();
		m_touchedSourceActors = touchedSourceActors;
		m_deletedSourceActors = new List<UID>();
		m_actorsByType = new Dictionary<ActorType, HashSet<int>>();
		m_actors = new Dictionary<int, Actor>();
		m_agents = new HashSet<int>();
		m_emergencies = new HashSet<int>();
		m_treasures = new HashSet<int>();
		m_uidToActors = new Dictionary<UID, Actor>();
		m_actorsToDestroy = new List<int>();
		DestroyedActorPool destroyedActorPool = new DestroyedActorPool();
		Stack<DestroyedActorPool.Entry> pool = new Stack<DestroyedActorPool.Entry>();
		destroyedActorPool.m_pool = pool;
		destroyedActorPool.m_queue = new Queue<DestroyedActorPool.Entry>();
		m_delayDestroyEventCheck = destroyedActorPool;
		OnActorDestroyed = null;
		OnConstructionDestroyed = null;
		OnActorDestroying = null;
		OnActorCreated = null;
		OnParentChanged = null;
		m_reservedIds = (Dictionary<UID, int>)(object)new Queue<DestroyedActorPool.Entry>();
		base..ctor();
	}

	static ActorManager()
	{
		//IL_0013: Expected I4, but got I8
	}
}
