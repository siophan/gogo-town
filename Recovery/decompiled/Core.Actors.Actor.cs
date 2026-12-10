using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Core.Actors.Components;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Common;
using Core.Data;
using Core.Debugging;
using Core.Events;
using Core.Grids;
using Core.Localization;
using Core.Managers;
using Core.Serialization;
using Core.Tools.Extensions;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;

namespace Core.Actors;

public class Actor : IChildSerializer
{
	private sealed class <GetChildren>d__97<T> : IEnumerable<Actor>, IEnumerable, IEnumerator<Actor>, IEnumerator, IDisposable where T : ActorType
	{
		private int <>1__state;

		private Actor <>2__current;

		private int <>l__initialThreadId;

		private int a_actorId;

		public int <>3__a_actorId;

		private List<int>.Enumerator <>7__wrap1;

		Actor IEnumerator<Actor>.Current => <>2__current;

		object IEnumerator.Current => <>2__current;

		public <GetChildren>d__97(int <>1__state)
		{
			this.<>1__state = <>1__state;
			int currentManagedThreadId = Environment.CurrentManagedThreadId;
			<>l__initialThreadId = currentManagedThreadId;
		}

		void IDisposable.Dispose()
		{
			if (<>1__state == -3 || <>1__state == 1)
			{
				_ = 4294967295L;
			}
		}

		private unsafe bool MoveNext()
		{
			//IL_001e: Expected Obj, but got I
			//IL_0370: Unknown result type (might be due to invalid IL or missing references)
			//IL_0375: Expected VT, but got Unknown
			//IL_037e: Expected Ref, but got VT
			//IL_0061: Expected Obj, but got I
			//IL_00fd: Expected I4, but got Obj
			//IL_0107: Expected I4, but got Obj
			//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a5: Expected Ref, but got Unknown
			//IL_0141: Expected Obj, but got I
			//IL_018b: Expected Obj, but got I
			//IL_019b: Expected Obj, but got I
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v43 @ stack_8_v2+10]");
			object obj = default;
			ref Actor reference = default;
			if ((nint)0 == 0)
			{
				_ = 4294967295L;
				nint num = default;
				bool flag = ((Dictionary<int, Actor>)0).TryGetValue((int)num, out reference);
				if (!flag)
				{
					bool flag2 = flag;
					throw new NullReferenceException();
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v65 @ rax_v48 (System.Boolean)+70]");
				if ((nint)0 == 0)
				{
					throw new NullReferenceException();
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v65 @ rax_v48 (System.Boolean)+70]");
				nint num2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v43 @ stack_8_v2+24]");
				bool flag3 = ((Dictionary<int, Actor>)num2).TryGetValue(0, out var value);
				if (value == null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v43 @ stack_8_v2+24]");
					num = 0;
					reference = ref value;
					throw new NullReferenceException();
				}
				_ = value.m_children;
				_ = 0;
				reference = ref *(Actor*)(obj + 48);
			}
			else
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v43 @ stack_8_v2+10]");
				if ((nint)0 != 1)
				{
					return false;
				}
			}
			_ = 4294967293L;
			ref Actor reference2 = ref reference;
			while (true)
			{
				List<int>.Enumerator enumerator = (List<int>.Enumerator)(obj + 48);
				if (((List<int>.Enumerator*)enumerator)->MoveNext())
				{
					bool flag2 = (byte)(int)SingletonManager<ActorManager>.s_instance != 0;
					bool flag4 = (byte)(int)(~SingletonManager<ActorManager>.s_instance) != 0;
					nint num = 0;
					if (flag4)
					{
						throw new NullReferenceException();
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v410 @ rbx_v3 (System.Boolean)+70]");
					bool flag5 = (nint)0 == 0;
					num = 0;
					if (!flag5)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v410 @ rbx_v3 (System.Boolean)+70]");
						nint num3 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v43 @ stack_8_v2+40]");
						bool flag6 = ((Dictionary<int, Actor>)num3).TryGetValue(0, out var value2);
						bool flag7 = value2 == null;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v43 @ stack_8_v2+40]");
						num = 0;
						reference = ref value2;
						if (!flag7)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v46 @ stack_10_v2+20]");
							object obj2 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v693 @ rcx_v22+C0]");
							object obj3 = 0;
							ActorType actorType = value2.m_actorType;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v694 @ rax_v36+10]");
							bool flag8 = ((Dictionary<int, Actor>)(object)actorType).TryGetValue(0, out value2);
							bool flag9 = !flag8;
							reference2 = ref value2;
							if (!flag9)
							{
								_ = 1;
								return true;
							}
							continue;
						}
						reference2 = ref reference;
						throw new NullReferenceException();
					}
					throw new NullReferenceException();
				}
				break;
			}
			_ = 4294967295L;
			_ = 0;
			_ = 0;
			return false;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		private void <>m__Finally1()
		{
			//IL_004d: Expected I4, but got I8
			//IL_003d: Expected I4, but got I8
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F2B9DF]");
			if ((nint)0 == 0)
			{
				_ = 1;
				<>1__state = -1;
			}
			else
			{
				<>1__state = -1;
			}
		}

		void IEnumerator.Reset()
		{
			NotSupportedException ex = new NotSupportedException();
			throw ex;
		}

		IEnumerator<Actor> IEnumerable<Actor>.GetEnumerator()
		{
			<GetChildren>d__97<T> obj;
			if (<>1__state == -2)
			{
				int currentManagedThreadId = Environment.CurrentManagedThreadId;
				if (<>l__initialThreadId == currentManagedThreadId)
				{
					<>1__state = 0;
					obj = this;
					goto IL_00c9;
				}
			}
			nint num = 0;
			<GetChildren>d__97<T> obj2 = null;
			obj2.<>1__state = 0;
			int currentManagedThreadId2 = Environment.CurrentManagedThreadId;
			obj2.<>l__initialThreadId = currentManagedThreadId2;
			obj = obj2;
			goto IL_00c9;
			IL_00c9:
			if (obj != null)
			{
				obj.a_actorId = <>3__a_actorId;
				return obj;
			}
			return (IEnumerator<Actor>)new NullReferenceException();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			//IL_0016: Expected Obj, but got I
			//IL_0087: Expected Obj, but got I
			//IL_0097: Expected Obj, but got I
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v20 @ rdx_v1 (Il2CppRgctx<Core.Actors.Actor+<GetChildren>d__97`1>)+28]");
			object obj = 0;
			<GetChildren>d__97<T> obj2;
			if (<>1__state == -2)
			{
				int currentManagedThreadId = Environment.CurrentManagedThreadId;
				if (<>l__initialThreadId == currentManagedThreadId)
				{
					<>1__state = 0;
					obj2 = this;
					goto IL_00f9;
				}
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v21 @ rsi_v1+20]");
			object obj3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v51 @ rax_v7+C0]");
			object obj4 = 0;
			<GetChildren>d__97<T> obj5 = null;
			obj5.<>1__state = 0;
			int currentManagedThreadId2 = Environment.CurrentManagedThreadId;
			obj5.<>l__initialThreadId = currentManagedThreadId2;
			obj2 = obj5;
			goto IL_00f9;
			IL_00f9:
			if (obj2 != null)
			{
				obj2.a_actorId = <>3__a_actorId;
				return obj2;
			}
			return (IEnumerator)new NullReferenceException();
		}
	}

	private UID m_staticUID = UID.Invalid;

	public string Name;

	private int m_id;

	private ActorTemplate m_actorTemplate;

	private ActorType m_actorType;

	private bool m_zonesDirty = true;

	private HashSet<int> m_zones;

	private HashSet<int> m_prevZones;

	private bool m_boundsDirty;

	private HashSet<Vector3Int> m_boundsEdges;

	private List<int> m_children;

	private int m_parentId;

	public HashSet<Type> ComponentTypes;

	public Callback<Actor> OnBoundsEdgeDirtied;

	private bool m_isSubscribed;

	private bool m_hasBoundsListener;

	private bool m_hasZoneListener;

	public UID StaticUID
	{
		get
		{
			return m_staticUID;
		}
		set
		{
			//IL_001f: Invalid comparison between VT and I4
			m_staticUID = value;
			UID staticUID = m_staticUID;
			if (m_staticUID == (UID)(object)0)
			{
				return;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v116 @ rax_v4 (Core.Utils.UID)+18]");
			if ((nint)0 != 2)
			{
				return;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v116 @ rax_v4 (Core.Utils.UID)+20]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v116 @ rax_v4 (Core.Utils.UID)+28]");
				if ((nint)0 > (nint)0)
				{
					ActorManager instance = SingletonManager<ActorManager>.Instance;
					instance.UpdateStaticActor(this);
				}
			}
		}
	}

	public int Id => m_id;

	public ActorTemplate ActorTemplate => m_actorTemplate;

	public ActorType ActorType => m_actorType;

	public bool ScheduleSystemQueued
	{
		get
		{
			return field;
		}
		set
		{
			field = value;
		}
	}

	public bool IsInterpActor
	{
		get
		{
			return field;
		}
		set
		{
			field = value;
		}
	}

	public HashSet<int> Zones
	{
		get
		{
			if (m_zonesDirty)
			{
				RefreshZones();
				return m_zones;
			}
			return m_zones;
		}
	}

	public HashSet<int> GetZonesNoEvent
	{
		get
		{
			if (m_zonesDirty)
			{
				RefreshZones(a_triggerEvent: false);
				return m_zones;
			}
			return m_zones;
		}
	}

	public HashSet<Vector3Int> BoundsEdges
	{
		get
		{
			if (m_boundsDirty)
			{
				RefreshBounds();
				return m_boundsEdges;
			}
			return m_boundsEdges;
		}
	}

	public List<int> Children => m_children;

	public int ParentId => m_parentId;

	public bool HasParent
	{
		get
		{
			int num = m_parentId ^ m_parentId;
			int num2 = m_parentId & num;
			bool flag = num2 < 0;
			bool flag2 = m_parentId < 0;
			bool flag3 = m_parentId == 0;
			bool flag4 = flag2 == flag;
			bool flag5 = !flag3;
			return flag5 & flag4;
		}
	}

	public void Serialize(Serializer a_serializer)
	{
		SerializationExtensions.SerializeClass(a_serializer, this);
	}

	public unsafe void SerializeChild(Serializer a_serializer)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Expected Ref, but got Unknown
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Expected Ref, but got Unknown
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Expected VT, but got Unknown
		//IL_0075: Expected Ref, but got VT
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Expected Obj, but got Unknown
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Expected Obj, but got Unknown
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Expected Ref, but got Unknown
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Expected Ref, but got Unknown
		a_serializer.AddString(14, ref *(string*)(this + 24));
		a_serializer.AddInt(14, ref *(int*)(this + 32));
		UID uID = (UID)(this + 16);
		((UID*)uID)->AddSerialize(a_serializer, 14);
		object obj = this + 48;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18133F150");
		object obj2 = this + 40;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18133F150");
		List<int> defaultValue = new List<int>();
		a_serializer.AddListInt(14, ref *(List<int>*)(this + 96), defaultValue);
		a_serializer.AddInt(14, ref *(int*)(this + 104));
	}

	public void SetDefaultValues()
	{
	}

	public virtual bool CanRotate()
	{
		//IL_0289: Expected I4, but got Obj
		//IL_000d: Expected I, but got Obj
		//IL_001b: Expected I, but got Obj
		//IL_002b: Expected Obj, but got I
		//IL_0161: Expected I, but got Obj
		//IL_0169: Expected I, but got Obj
		//IL_0179: Expected Obj, but got I
		//IL_01ed: Expected I, but got Obj
		//IL_01fd: Expected Obj, but got I
		//IL_0067: Expected Obj, but got I
		//IL_01b5: Expected Obj, but got I
		//IL_0239: Expected Obj, but got I
		//IL_00d6: Expected Obj, but got I
		ActorType actorType = m_actorType;
		ActorType actorType3;
		if ((object)m_actorType != null)
		{
			nint num = (nint)actorType;
			nint num2 = (nint)typeof(ConstructionActorType);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ rdx_v9 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
			ComponentCollection<ConstructionActorType.Component> componentCollection = (ComponentCollection<ConstructionActorType.Component>)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r8_v5 (Il2CppClass<Core.Actors.ActorType>)+130]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ rdx_v9 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
			if (num3 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ r8_v5 (Il2CppClass<Core.Actors.ActorType>)+C8]");
				object obj = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ rax_v19+FFFFFFF8+v55 @ rax_v18 (Core.Actors.ComponentCollection`1<Core.Actors.Types.ConstructionActorType+Component>)*8]");
				if (0 == (nint)typeof(ConstructionActorType))
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18076EE40");
					object obj2 = default;
					if (obj2 != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ rdx_v9 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
						if (!((ComponentCollection<ConstructionActorType.Component>)0).TryGet(m_id, out var _))
						{
							goto IL_012a;
						}
						ActorType actorType2 = default;
						bool flag = (object)actorType2 == null;
						actorType3 = actorType2;
						if (!flag)
						{
							goto IL_0118;
						}
					}
					goto IL_027b;
				}
			}
		}
		goto IL_012a;
		IL_012a:
		ActorType actorType4 = m_actorType;
		if ((object)m_actorType != null)
		{
			nint num4 = (nint)typeof(ItemActorType);
			nint num5 = (nint)actorType4;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v125 @ r8_v3 (Il2CppClass<Core.Actors.Types.ItemActorType>)+130]");
			object obj3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ r9_v3 (Il2CppMethodInfo)+130]");
			nint num6 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v125 @ r8_v3 (Il2CppClass<Core.Actors.Types.ItemActorType>)+130]");
			if (num6 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ r9_v3 (Il2CppMethodInfo)+C8]");
				object obj4 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v181 @ rax_v14+FFFFFFF8+v127 @ rax_v7*8]");
				if (0 == (nint)typeof(ItemActorType))
				{
					goto IL_0266;
				}
			}
			nint num7 = (nint)typeof(DockableActorType);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v204 @ rdx_v5 (Il2CppClass<Core.Actors.Dockable.DockableActorType>)+130]");
			object obj5 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ r9_v3 (Il2CppMethodInfo)+130]");
			nint num8 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v204 @ rdx_v5 (Il2CppClass<Core.Actors.Dockable.DockableActorType>)+130]");
			if (num8 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ r9_v3 (Il2CppMethodInfo)+C8]");
				object obj6 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v220 @ rax_v13+FFFFFFF8+v205 @ rax_v11*8]");
				if (0 == (nint)typeof(DockableActorType))
				{
					goto IL_0266;
				}
			}
			actorType3 = m_actorType;
			goto IL_0118;
		}
		goto IL_027b;
		IL_027b:
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
		IL_0118:
		return actorType3.CanRotate;
		IL_0266:
		return true;
	}

	public unsafe virtual bool CanMove()
	{
		//IL_001b: Expected I, but got Obj
		//IL_002b: Expected Obj, but got I
		//IL_0144: Expected I4, but got Obj
		//IL_0067: Expected Obj, but got I
		//IL_00b3: Expected I4, but got Obj
		//IL_00b3: Expected Obj, but got I
		//IL_00eb: Expected Obj, but got I
		ActorType actorType = m_actorType;
		ActorType actorType2;
		if ((object)m_actorType != null)
		{
			ref ConstructionActorType.Component a_outComponent = ref *(ConstructionActorType.Component*)actorType;
			nint num = (nint)typeof(ConstructionActorType);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v52 @ rdx_v6 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
			ComponentCollection<ConstructionActorType.Component> componentCollection = (ComponentCollection<ConstructionActorType.Component>)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v51 @ r8_v4 (Component&)+130]");
			nint num2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v52 @ rdx_v6 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
			if (num2 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v51 @ r8_v4 (Component&)+C8]");
				object obj = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ rax_v11+FFFFFFF8+v53 @ rax_v10 (Core.Actors.ComponentCollection`1<Core.Actors.Types.ConstructionActorType+Component>)*8]");
				if (0 == (nint)typeof(ConstructionActorType))
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v52 @ rdx_v6 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
					if (!((ComponentCollection<ConstructionActorType.Component>)0).TryGet((int)typeof(ConstructionActorType), out a_outComponent))
					{
						goto IL_0136;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v52 @ rdx_v6 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
					if (((ComponentCollection<ConstructionActorType.Component>)0).TryGet(m_id, out var _))
					{
						ActorType actorType3 = default;
						actorType2 = actorType3;
						goto IL_016d;
					}
				}
			}
		}
		actorType2 = m_actorType;
		goto IL_016d;
		IL_016d:
		if ((object)actorType2 != null)
		{
			return actorType2.CanMove;
		}
		goto IL_0136;
		IL_0136:
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public void DirtyZones()
	{
		//IL_0192: Expected Obj, but got I
		//IL_0068: Expected Obj, but got I
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Expected Obj, but got Unknown
		m_zonesDirty = true;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		while (true)
		{
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ stack_-28_v3+1C]");
				if (obj2 == null)
				{
					object obj3 = obj4;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ stack_-28_v3+18]");
					if ((nint)obj3 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ stack_-28_v3+10]");
						object obj5 = 0;
						object obj6 = obj4 + 1;
						ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
						Dictionary<int, Actor> actors = s_instance.m_actors;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v387 @ rdx_v10+20+v203 @ stack_-20_v2*4]");
						bool flag = actors.TryGetValue(0, out var value);
						bool flag2 = !flag;
						obj4 = obj6;
						if (!flag2)
						{
							value.DirtyZones();
							obj4 = obj6;
						}
						continue;
					}
					break;
				}
				break;
			}
			throw new NullReferenceException();
		}
		bool flag3 = obj == null;
		Actor actor = (Actor)0;
		if (!flag3)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ stack_-28_v3+1C]");
			if (obj2 == null)
			{
				return;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			actor = null;
		}
		throw new NullReferenceException();
	}

	public void ClearHierarchy()
	{
		m_parentId = 0;
		if (m_children != null)
		{
			List<int> children = m_children;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rcx_v3 (System.Collections.Generic.List`1<System.Int32>)+1C]");
			_ = (nint)0 + (nint)1;
			_ = 0;
		}
	}

	public unsafe static void SetHierarchy(int a_parentId, int a_childId)
	{
		//IL_005f: Expected Obj, but got I
		//IL_0086: Expected Obj, but got I
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		if (!s_instance.m_actors.TryGetValue(a_parentId, out var value))
		{
			return;
		}
		bool flag = ((Dictionary<int, Actor>)0).TryGetValue(a_parentId, out value);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v136 @ rax_v15 (System.Boolean)+70]");
		if (((Dictionary<int, Actor>)0).TryGetValue(a_childId, out var value2))
		{
			if (((Dictionary<int, Actor>)(object)value.m_children).TryGetValue(a_childId, out *(Actor*)null))
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
				Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
				object arg = default;
				object arg2 = default;
				string message = $"Parent {arg} already contains child {arg2}";
				Exception exception = new Exception(message);
				Debug.LogException(exception);
			}
			value.m_children.Add(a_childId);
			value2.m_parentId = a_parentId;
		}
	}

	public unsafe override string ToString()
	{
		//IL_007e: Expected VT, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
		LocalizedString actorName = ActorUtils.GetActorName(m_id);
		UID uID = default;
		object arg = (LocalizedString)uID;
		ActorType actorType = m_actorType;
		if ((object)m_actorType != null)
		{
			object arg2 = default;
			System.ParamsArray paramsArray = new System.ParamsArray(arg2, arg, ((ScriptableObjectWithGUID)actorType).m_threadSafeName);
			return string.FormatHelper((IFormatProvider)null, "[{0}] {1} ({2})", (System.ParamsArray)(&uID));
		}
		return (string)(object)new NullReferenceException();
	}

	public Actor()
	{
		HashSet<int> zones = new HashSet<int>();
		m_zones = zones;
		HashSet<int> prevZones = new HashSet<int>();
		m_prevZones = prevZones;
		m_boundsDirty = true;
		HashSet<Vector3Int> boundsEdges = (HashSet<Vector3Int>)(object)new HashSet<int>();
		m_boundsEdges = boundsEdges;
		List<int> children = new List<int>();
		m_children = children;
		HashSet<Type> componentTypes = (HashSet<Type>)(object)new HashSet<object>();
		ComponentTypes = componentTypes;
		Callback<Actor> onBoundsEdgeDirtied = null;
		OnBoundsEdgeDirtied = onBoundsEdgeDirtied;
	}

	public Actor(string a_name, int a_id)
	{
		HashSet<int> zones = null;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180006AD0");
		m_zones = zones;
		HashSet<int> prevZones = null;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180006AD0");
		m_prevZones = prevZones;
		m_boundsDirty = true;
		HashSet<Vector3Int> boundsEdges = null;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180050D20");
		m_boundsEdges = boundsEdges;
		List<int> children = null;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180005E60");
		m_children = children;
		HashSet<Type> componentTypes = (HashSet<Type>)(object)new HashSet<object>();
		ComponentTypes = componentTypes;
		Callback<Actor> onBoundsEdgeDirtied = null;
		OnBoundsEdgeDirtied = onBoundsEdgeDirtied;
		int id = default;
		m_id = id;
		Name = a_name;
	}

	public unsafe void Init(ActorType a_type, int a_parentId = -1, Action<Actor> a_customInitFunction = null)
	{
		//IL_0027: Expected VT, but got Ref
		m_actorType = a_type;
		ActorComponent actorComponent = new ActorComponent(a_type, m_id);
		object obj = default;
		bool flag = default;
		ActorComponent.Components.Add(m_id, (ActorComponent)(&obj), a_replaceIfExists: false, flag);
		m_actorType.Init(this);
		if (a_customInitFunction != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [a_customInitFunction @ r9 (System.Action`1<Core.Actors.Actor>)+18] (should have been resolved before IL gen)");
		}
		if (a_parentId != -1)
		{
			AddChild(a_parentId, m_id, a_updateGrid: false, a_maintainRotation: false, flag);
		}
	}

	public void InitChildren(bool a_dontAddNonChildSubActors = false, bool a_newGhostObject = false, int a_rotation = 0)
	{
		int a_rotation2 = default;
		m_actorType.InitChildren(this, a_dontAddNonChildSubActors, a_newGhostObject, a_rotation2);
	}

	public void OnCreated(bool a_callOnCreated, bool a_addToGrid = true)
	{
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Expected Obj, but got Unknown
		//IL_0087: Expected Obj, but got I4
		//IL_0090: Expected Obj, but got I4
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Expected Obj, but got Unknown
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Expected Obj, but got Unknown
		if (a_addToGrid)
		{
			TryAddToGrid(this);
		}
		if (a_callOnCreated)
		{
			ActorType actorType = m_actorType;
			m_actorType.OnCreatedInternal(this);
			ActorModule[] modules = actorType.m_modules;
			object obj = actorType.m_modules + 32;
			object obj2 = 0;
			object obj3 = 0;
			while ((nint)obj3 < modules.Length)
			{
				object obj4 = obj;
				object obj5 = obj4;
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v196 @ r8_v8+1F8] (should have been resolved before IL gen)");
				obj2++;
				obj += 8;
				obj3 = obj2;
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 119 Invalid \"Jump target not found in method: 0x180CFD520\"");
		throw new IndexOutOfRangeException();
	}

	public void OnLoaded()
	{
		RegisterEventListeners();
	}

	public void OnDeleted()
	{
		//IL_0017: Expected I, but got Obj
		//IL_0027: Expected Obj, but got I
		//IL_0036: Expected I, but got Obj
		//IL_0046: Expected Obj, but got I
		//IL_0056: Expected Obj, but got I
		ActorType actorType = m_actorType;
		nint num = (nint)actorType;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v15 @ r8_v1 (Il2CppClass<Core.Actors.ActorType>)+420]");
		object obj = 0;
		actorType.OnDeletedInternal(this);
		nint num2 = (nint)this;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v25 @ rdx_v2 (Il2CppClass<Core.Actors.Actor>)+1C8]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v25 @ rdx_v2 (Il2CppClass<Core.Actors.Actor>)+1D0]");
		object obj3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v27 @ rax_v4 (should have been resolved before IL gen)");
		/*Error: End of method reached without returning.*/;
	}

	protected virtual void OnDeletedInternal()
	{
	}

	public void OnDestroyed()
	{
		DeregisterEventListeners();
	}

	private void RegisterEventListeners()
	{
		//IL_002f: Expected Obj, but got I
		//IL_0047: Expected I, but got Obj
		//IL_004f: Expected I, but got Obj
		//IL_005f: Expected Obj, but got I
		//IL_00d3: Expected I, but got Obj
		//IL_00e3: Expected Obj, but got I
		//IL_01ae: Expected I, but got Obj
		//IL_01bc: Expected I, but got Obj
		//IL_01cc: Expected Obj, but got I
		//IL_009b: Expected Obj, but got I
		//IL_011f: Expected Obj, but got I
		//IL_0144: Expected Obj, but got I4
		//IL_0208: Expected Obj, but got I
		//IL_02a0: Expected Obj, but got I
		//IL_02d1: Expected Obj, but got I
		if (m_isSubscribed)
		{
			return;
		}
		m_isSubscribed = true;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C1C0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v53 @ rax_v3+A8]");
		object obj = 0;
		ActorType actorType = m_actorType;
		ActorType actorType2;
		if ((object)m_actorType != null)
		{
			nint num = (nint)typeof(ZonedPropActorType);
			nint num2 = (nint)actorType;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v254 @ r8_v11 (Il2CppClass<Core.Actors.Types.ZonedPropActorType>)+130]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v255 @ r9_v9 (Il2CppClass<Core.Actors.ActorType>)+130]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v254 @ r8_v11 (Il2CppClass<Core.Actors.Types.ZonedPropActorType>)+130]");
			if (num3 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v255 @ r9_v9 (Il2CppClass<Core.Actors.ActorType>)+C8]");
				object obj3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v319 @ rax_v35+FFFFFFF8+v256 @ rax_v23*8]");
				if (0 == (nint)typeof(ZonedPropActorType))
				{
					goto IL_016b;
				}
			}
			nint num4 = (nint)typeof(ConstructionActorType);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v275 @ r9_v12 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
			object obj4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v255 @ r9_v9 (Il2CppClass<Core.Actors.ActorType>)+130]");
			nint num5 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v275 @ r9_v12 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
			if (num5 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v255 @ r9_v9 (Il2CppClass<Core.Actors.ActorType>)+C8]");
				object obj5 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v390 @ rax_v33+FFFFFFF8+v343 @ rax_v29*8]");
				bool flag = 0 == (nint)typeof(ConstructionActorType);
				actorType2 = (ActorType)1;
				if (flag)
				{
					goto IL_0331;
				}
			}
			actorType2 = null;
			goto IL_0331;
		}
		goto IL_0376;
		IL_0376:
		ActorType actorType3 = m_actorType;
		if ((object)m_actorType == null)
		{
			return;
		}
		nint num6 = (nint)actorType3;
		nint num7 = (nint)typeof(PropActorType);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v417 @ rdx_v6 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
		object obj6 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v416 @ r8_v5 (Il2CppClass<Core.Actors.ActorType>)+130]");
		nint num8 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v417 @ rdx_v6 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
		if (num8 < 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v416 @ r8_v5 (Il2CppClass<Core.Actors.ActorType>)+C8]");
		object obj7 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v441 @ rax_v13+FFFFFFF8+v418 @ rax_v12*8]");
		if (0 == (nint)typeof(PropActorType))
		{
			ActorType actorType4 = m_actorType;
			if (!Enumerable.Contains((IEnumerable<System.Int32Enum>)(object)actorType4.m_tags, (System.Int32Enum)7))
			{
				m_hasZoneListener = true;
				ComponentManagerEvents.ComponentEvents.Delegate a_callback = EVENT_OnZonesChange;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v166 @ rax_v6+10]");
				((ComponentManagerEvents)0).AddEventListener<PositionModule.Component>(m_id, a_callback);
				ComponentManagerEvents.ComponentEvents.Delegate a_callback2 = EVENT_OnZonesChange;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v166 @ rax_v6+10]");
				((ComponentManagerEvents)0).AddEventListener<RotationModule.Component>(m_id, a_callback2);
				m_zonesDirty = true;
			}
		}
		return;
		IL_016b:
		m_hasBoundsListener = true;
		ComponentManagerEvents.ComponentEvents.Delegate obj8 = EVENT_OnBoundsChange;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18003C700");
		m_boundsDirty = true;
		goto IL_0376;
		IL_0331:
		bool flag2 = (object)actorType2 == null;
		ActorType actorType5 = null;
		if (!flag2)
		{
			actorType5 = m_actorType;
		}
		if ((object)actorType5 == null)
		{
			goto IL_0376;
		}
		goto IL_016b;
	}

	private void DeregisterEventListeners()
	{
		//IL_002f: Expected Obj, but got I
		//IL_008f: Expected Obj, but got I
		//IL_00ef: Expected Obj, but got I
		//IL_0120: Expected Obj, but got I
		if (m_isSubscribed)
		{
			m_isSubscribed = false;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C1C0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v52 @ rax_v3+A8]");
			object obj = 0;
			if (m_hasBoundsListener)
			{
				m_hasBoundsListener = false;
				ComponentManagerEvents.ComponentEvents.Delegate a_callback = EVENT_OnBoundsChange;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v152 @ rbp_v3+10]");
				((ComponentManagerEvents)0).RemoveEventListener<FootprintModule.Component>(m_id, a_callback);
			}
			if (m_hasZoneListener)
			{
				m_hasZoneListener = false;
				ComponentManagerEvents.ComponentEvents.Delegate a_callback2 = EVENT_OnZonesChange;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v152 @ rbp_v3+10]");
				((ComponentManagerEvents)0).RemoveEventListener<PositionModule.Component>(m_id, a_callback2);
				ComponentManagerEvents.ComponentEvents.Delegate a_callback3 = EVENT_OnZonesChange;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v152 @ rbp_v3+10]");
				((ComponentManagerEvents)0).RemoveEventListener<RotationModule.Component>(m_id, a_callback3);
			}
		}
	}

	private bool ListenToBoundsChange()
	{
		//IL_0013: Expected I, but got Obj
		//IL_001b: Expected I, but got Obj
		//IL_002b: Expected Obj, but got I
		//IL_00a8: Expected I, but got Obj
		//IL_00b8: Expected Obj, but got I
		//IL_0067: Expected Obj, but got I
		//IL_00f4: Expected Obj, but got I
		//IL_0119: Expected Obj, but got I4
		ActorType actorType = m_actorType;
		ActorType actorType2;
		if ((object)m_actorType != null)
		{
			nint num = (nint)typeof(ZonedPropActorType);
			nint num2 = (nint)actorType;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v44 @ rdx_v2 (Il2CppClass<Core.Actors.Types.ZonedPropActorType>)+130]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v45 @ r9_v1 (Il2CppClass<Core.Actors.ActorType>)+130]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v44 @ rdx_v2 (Il2CppClass<Core.Actors.Types.ZonedPropActorType>)+130]");
			if (num3 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v45 @ r9_v1 (Il2CppClass<Core.Actors.ActorType>)+C8]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ rax_v12+FFFFFFF8+v46 @ rax_v3*8]");
				if (0 == (nint)typeof(ZonedPropActorType))
				{
					return true;
				}
			}
			nint num4 = (nint)typeof(ConstructionActorType);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v100 @ r9_v2 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
			object obj3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v45 @ r9_v1 (Il2CppClass<Core.Actors.ActorType>)+130]");
			nint num5 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v100 @ r9_v2 (Il2CppClass<Core.Actors.Types.ConstructionActorType>)+130]");
			if (num5 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v45 @ r9_v1 (Il2CppClass<Core.Actors.ActorType>)+C8]");
				object obj4 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v148 @ rax_v10+FFFFFFF8+v101 @ rax_v5*8]");
				bool flag = 0 == (nint)typeof(ConstructionActorType);
				actorType2 = (ActorType)1;
				if (flag)
				{
					goto IL_016f;
				}
			}
			actorType2 = null;
			goto IL_016f;
		}
		return true;
		IL_016f:
		bool flag2 = (object)actorType2 == null;
		ActorType actorType3 = null;
		if (!flag2)
		{
			actorType3 = m_actorType;
		}
		bool flag3 = (object)actorType3 == null;
		return !flag3;
	}

	private bool ListenToZoneChange()
	{
		//IL_000d: Expected I, but got Obj
		//IL_001b: Expected I, but got Obj
		//IL_002b: Expected Obj, but got I
		//IL_0067: Expected Obj, but got I
		ActorType actorType = m_actorType;
		if ((object)m_actorType != null)
		{
			nint num = (nint)actorType;
			nint num2 = (nint)typeof(PropActorType);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v45 @ rdx_v2 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v44 @ r8_v2 (Il2CppClass<Core.Actors.ActorType>)+130]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v45 @ rdx_v2 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
			if (num3 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v44 @ r8_v2 (Il2CppClass<Core.Actors.ActorType>)+C8]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v62 @ rax_v6+FFFFFFF8+v46 @ rax_v5*8]");
				if (0 == (nint)typeof(PropActorType))
				{
					ActorType actorType2 = m_actorType;
					bool flag = Enumerable.Contains((IEnumerable<System.Int32Enum>)(object)actorType2.m_tags, (System.Int32Enum)7);
					return (byte)((flag ? 1u : 0u) ^ 1u) != 0;
				}
			}
		}
		return false;
	}

	private void EVENT_OnBoundsChange(int a_actorId)
	{
		m_boundsDirty = true;
		if (OnBoundsEdgeDirtied != null)
		{
			((Callback<object>)(object)OnBoundsEdgeDirtied).Invoke((object)this);
		}
	}

	private void EVENT_OnZonesChange(int a_actorId)
	{
		m_zonesDirty = true;
	}

	private unsafe void RefreshZones(bool a_triggerEvent = true)
	{
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Expected Ref, but got Unknown
		//IL_00e6: Expected I, but got Obj
		//IL_00f4: Expected I, but got Obj
		//IL_0104: Expected Obj, but got I
		//IL_0140: Expected Obj, but got I
		m_zonesDirty = false;
		if (!((ComponentCollection<FootprintModule.Component>)(object)typeof(FootprintModule)).Has(m_id))
		{
			return;
		}
		bool flag = ((ComponentCollection<FootprintModule.Component>)(object)m_prevZones).Has(m_id);
		ListExtensions.AddAll(m_prevZones, m_zones);
		ListExtensions.AddAll(m_zones, m_zones);
		ZonedPropActorType.GetZones(m_id, a_includeLinkedZones: true, ref *(HashSet<int>*)(this + 64));
		if (!a_triggerEvent)
		{
			return;
		}
		ActorType actorType = m_actorType;
		if ((object)m_actorType == null)
		{
			return;
		}
		nint num = (nint)actorType;
		nint num2 = (nint)typeof(PropActorType);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v172 @ rdx_v6 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v176 @ r8_v6 (Il2CppClass<Core.Actors.ActorType>)+130]");
		nint num3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v172 @ rdx_v6 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
		if (num3 >= 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v176 @ r8_v6 (Il2CppClass<Core.Actors.ActorType>)+C8]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v182 @ rax_v17+FFFFFFF8+v181 @ rax_v16*8]");
			if (0 == (nint)typeof(PropActorType) && GlobalEvents.OnPropZonesChanged != null)
			{
				((Callback<int, object, object>)(object)GlobalEvents.OnPropZonesChanged).Invoke(m_id, (object)m_prevZones, (object)m_zones);
			}
		}
	}

	public unsafe void TryAddToGrid(Actor a_actor)
	{
		//IL_014f: Expected I, but got Obj
		//IL_015d: Expected I, but got Obj
		//IL_016d: Expected Obj, but got I
		//IL_01ed: Expected Obj, but got I4
		//IL_0472: Expected I, but got Obj
		//IL_01a9: Expected Obj, but got I
		//IL_0450: Expected Obj, but got I
		//IL_020e: Expected VT, but got I4
		//IL_0200: Expected I, but got Obj
		//IL_01df: Expected Obj, but got I4
		//IL_023d: Expected Obj, but got I
		//IL_023d: Expected Obj, but got I4
		PositionModule.Component a_outComponent2;
		bool flag2;
		object obj3;
		nint num;
		if (FootprintModule.Component.Components != null)
		{
			if (!((ComponentCollection<FootprintModule.Component>)(object)typeof(FootprintModule)).TryGet(a_actor.m_id, out FootprintModule.Component a_outComponent))
			{
				return;
			}
			bool flag = ((ComponentCollection<FootprintModule.Component>)(object)typeof(PositionModule)).TryGet(a_actor.m_id, out a_outComponent);
			if (!((ComponentCollection<PositionModule.Component>)(object)typeof(PositionModule)).TryGet(a_actor.m_id, out a_outComponent2))
			{
				return;
			}
			flag2 = ((ComponentCollection<PositionModule.Component>)(object)typeof(PositionModule)).TryGet(a_actor.m_id, out a_outComponent2);
			ActorType actorType = a_actor.m_actorType;
			if (flag2)
			{
				nint num2;
				if ((object)a_actor.m_actorType == null)
				{
					num = (nint)(&a_outComponent2);
					num2 = 0;
					goto IL_0440;
				}
				num2 = (nint)actorType;
				nint num3 = (nint)typeof(PropActorType);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v381 @ r8_v15 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
				object obj = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v155 @ r9_v5 (Il2CppMethodInfo)+130]");
				nint num4 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v381 @ r8_v15 (Il2CppClass<Core.Actors.Types.PropActorType>)+130]");
				if (num4 >= 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v155 @ r9_v5 (Il2CppMethodInfo)+C8]");
					object obj2 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v435 @ rax_v71+FFFFFFF8+v382 @ rax_v66*8]");
					if (0 == (nint)typeof(PropActorType))
					{
						obj3 = 1;
						goto IL_0455;
					}
				}
				obj3 = 0;
				goto IL_0455;
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
		IL_0455:
		bool flag3 = obj3 == null;
		num = (nint)typeof(PropActorType);
		if (!flag3)
		{
			num = (nint)typeof(PropActorType);
		}
		goto IL_0440;
		IL_0440:
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v321 @ rax_v15 (System.Boolean)+88]");
		object obj4 = 0;
		FootprintModule.Component component = (FootprintModule.Component)0;
		bool flag4 = flag2;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v366 @ rcx_v50+20+v464 @ rdx_v27 (Core.Actors.Modules.FootprintModule+Component)*8]");
		ref FootprintModule.Component a_footprintC = default;
		bool a_dirtyCell = default;
		((GridManager)flag4).AddActor((GridManager.Grid)0, a_actor.m_id, ref a_outComponent2, ref a_footprintC, a_dirtyCell);
	}

	private unsafe void RefreshBounds()
	{
		//IL_004f: Expected Obj, but got I
		//IL_005f: Expected Obj, but got I
		//IL_0086: Expected Obj, but got I
		//IL_0aaf: Expected VT, but got I4
		//IL_0142: Expected VT, but got I
		//IL_0ac1: Expected Obj, but got VT
		//IL_012d: Expected VT, but got Obj
		//IL_0162: Expected Obj, but got I4
		//IL_016a: Expected VT, but got Obj
		//IL_0aed: Expected VT, but got I4
		//IL_03ff: Expected VT, but got I4
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Expected Obj, but got Unknown
		//IL_0218: Expected Obj, but got I
		//IL_0228: Expected Obj, but got I
		//IL_04c7: Expected VT, but got Ref
		//IL_04d6: Expected VT, but got I4
		//IL_04e1: Expected VT, but got I4
		//IL_025e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0263: Expected I, but got Unknown
		//IL_027e: Expected Obj, but got I
		//IL_0511: Expected VT, but got I4
		//IL_03b3: Expected Obj, but got I4
		//IL_0473: Expected VT, but got Ref
		//IL_0481: Expected VT, but got I4
		//IL_048d: Expected VT, but got I4
		//IL_062d: Expected VT, but got I4
		//IL_072b: Expected VT, but got I4
		//IL_0550: Expected VT, but got I4
		//IL_02cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d0: Expected Obj, but got Unknown
		//IL_093d: Expected I, but got Obj
		//IL_066b: Expected VT, but got I4
		//IL_0872: Expected VT, but got I4
		//IL_087c: Expected VT, but got I4
		//IL_0884: Expected VT, but got Ref
		//IL_037e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0383: Expected Obj, but got Unknown
		//IL_0599: Expected VT, but got I4
		//IL_03a5: Expected Obj, but got I
		//IL_0792: Expected VT, but got I4
		//IL_08c3: Expected VT, but got I4
		//IL_08cd: Expected VT, but got I4
		//IL_08d5: Expected VT, but got Ref
		//IL_034e: Expected Obj, but got I4
		//IL_06b4: Expected VT, but got I4
		//IL_07be: Expected VT, but got I4
		//IL_05db: Expected VT, but got I4
		//IL_05e7: Expected VT, but got I4
		//IL_05ef: Expected VT, but got Ref
		//IL_091c: Expected VT, but got Ref
		//IL_0929: Expected VT, but got I4
		//IL_06f5: Expected VT, but got I4
		//IL_0701: Expected VT, but got I4
		//IL_0709: Expected VT, but got Ref
		//IL_0831: Expected VT, but got Ref
		//IL_083f: Expected VT, but got I4
		HashSet<Vector3Int> boundsEdges = m_boundsEdges;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ rbx_v1 (System.Collections.Generic.HashSet`1<UnityEngine.Vector3Int>)+24]");
		if ((nint)0 > (nint)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ rbx_v1 (System.Collections.Generic.HashSet`1<UnityEngine.Vector3Int>)+18]");
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ rbx_v1 (System.Collections.Generic.HashSet`1<UnityEngine.Vector3Int>)+24]");
			Array.Clear((Array)num, 0, 0);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ rbx_v1 (System.Collections.Generic.HashSet`1<UnityEngine.Vector3Int>)+10]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ rbx_v1 (System.Collections.Generic.HashSet`1<UnityEngine.Vector3Int>)+10]");
			nint num2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v328 @ r8_v88+18]");
			Array.Clear((Array)num2, 0, 0);
			_ = 0;
			_ = 4294967295L;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ rbx_v1 (System.Collections.Generic.HashSet`1<UnityEngine.Vector3Int>)+38]");
		_ = (nint)0 + (nint)1;
		if (FootprintModule.Component.Components != null)
		{
			bool flag = ((ComponentCollection<FootprintModule.Component>)(object)typeof(FootprintModule)).TryGet(m_id, out FootprintModule.Component _);
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
			FootprintModule.Component component = (FootprintModule.Component)0;
			object obj2 = default;
			if (obj2 == null)
			{
				List<Vector2Int> list = null;
				bool flag2 = ((ComponentCollection<FootprintModule.Component>)(object)list).TryGet(0, out *(FootprintModule.Component*)null);
				component = (FootprintModule.Component)list;
			}
			else
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v846 @ stack_-90+20]");
				component = (FootprintModule.Component)0;
			}
			HashSet<Vector2Int> hashSet = default;
			ListExtensions.AddAll(hashSet, (List<Vector2Int>)component);
			if (hashSet != null)
			{
				object obj3 = 0;
				HashSet<Vector2Int>.Enumerator enumerator = (HashSet<Vector2Int>.Enumerator)hashSet;
				Actor actor = this;
				HashSet<Vector2Int>.Enumerator enumerator2 = default;
				object obj5 = default;
				object obj14 = default;
				HashSet<Vector2Int>.Enumerator enumerator3 = default;
				HashSet<Vector2Int>.Enumerator enumerator4 = default;
				HashSet<Vector2Int>.Enumerator enumerator9 = default;
				HashSet<Vector2Int>.Enumerator enumerator10 = default;
				while (enumerator2.MoveNext())
				{
					if (hashSet != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v319 @ stack_20_v3 (System.Collections.Generic.HashSet`1<UnityEngine.Vector2Int>)+10]");
						bool flag3 = (nint)0 == 0;
						HashSet<Vector2Int> hashSet2 = hashSet;
						if (!flag3)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v319 @ stack_20_v3 (System.Collections.Generic.HashSet`1<UnityEngine.Vector2Int>)+30]");
							if ((nint)0 == 0)
							{
								throw new NullReferenceException();
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800969E0");
							object obj4 = obj5 & -2147483649L;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v319 @ stack_20_v3 (System.Collections.Generic.HashSet`1<UnityEngine.Vector2Int>)+18]");
							object obj6 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v319 @ stack_20_v3 (System.Collections.Generic.HashSet`1<UnityEngine.Vector2Int>)+10]");
							object obj7 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v319 @ stack_20_v3 (System.Collections.Generic.HashSet`1<UnityEngine.Vector2Int>)+10]");
							if ((nint)0 == 0)
							{
								throw new NullReferenceException();
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1605 @ r15_v28+18]");
							nint num3 = (nint)(obj4 % 0);
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1605 @ r15_v28+20+v2053 @ rdx_v116 (Il2CppClass<System.Collections.Generic.IEqualityComparer`1<UnityEngine.Vector2Int>>)*4]");
							object obj8 = -1;
							object obj9 = obj3;
							HashSet<Vector2Int> hashSet3 = hashSet;
							object obj10 = obj4;
							while ((nint)obj8 >= 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v319 @ stack_20_v3 (System.Collections.Generic.HashSet`1<UnityEngine.Vector2Int>)+18]");
								if ((nint)0 != 0)
								{
									object obj11 = obj8 + 2;
									object obj12 = obj11 + obj11;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1394 @ r14_v29+v2288 @ rax_v187*8]");
									if (0 == (nint)obj10)
									{
										object obj13 = obj8 + obj8;
										Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800BA410");
										if (obj14 != null)
										{
											goto IL_0344;
										}
										hashSet3 = hashSet;
										num3 = 0;
										obj10 = obj4;
									}
									object obj15 = obj9;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1394 @ r14_v29+18]");
									if ((nint)obj15 < 0)
									{
										obj9++;
										object obj16 = obj8 + obj8;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1394 @ r14_v29+24+v2056 @ rax_v190*8]");
										obj8 = 0;
										continue;
									}
									nint num4 = (nint)new InvalidOperationException();
									Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1829FCAD0");
									throw num4;
								}
								throw new NullReferenceException();
							}
							obj3 = 0;
							hashSet2 = hashSet;
							actor = this;
						}
						Vector2Int item = (Vector2Int)(-1);
						if (hashSet2 != null)
						{
							if (hashSet2.Contains(item))
							{
								Vector2Int item2 = (Vector2Int)(-1);
								if (hashSet == null)
								{
									throw new NullReferenceException();
								}
								if (!hashSet.Contains(item2))
								{
									if (actor.m_boundsEdges != null)
									{
										bool flag4 = actor.m_boundsEdges.AddIfNotPresent((Vector3Int)(&enumerator3));
										enumerator3 = (HashSet<Vector2Int>.Enumerator)0;
										enumerator = (HashSet<Vector2Int>.Enumerator)0;
										goto IL_04e6;
									}
									throw new NullReferenceException();
								}
							}
							if (actor.m_boundsEdges != null)
							{
								bool flag5 = actor.m_boundsEdges.AddIfNotPresent((Vector3Int)(&enumerator4));
								enumerator4 = (HashSet<Vector2Int>.Enumerator)0;
								enumerator = (HashSet<Vector2Int>.Enumerator)0;
								goto IL_04e6;
							}
							throw new NullReferenceException();
						}
						throw new NullReferenceException();
					}
					throw new NullReferenceException();
					IL_0344:
					obj3 = 0;
					actor = this;
					goto IL_04e6;
					IL_0602:
					Vector3Int value;
					HashSet<Vector3Int> boundsEdges2;
					if (hashSet != null)
					{
						if (hashSet.Contains((Vector2Int)0))
						{
							goto IL_071c;
						}
						if (hashSet != null)
						{
							if (hashSet.Contains((Vector2Int)1))
							{
								if (hashSet == null)
								{
									throw new NullReferenceException();
								}
								if (!hashSet.Contains((Vector2Int)1))
								{
									if (actor.m_boundsEdges != null)
									{
										HashSet<Vector2Int>.Enumerator enumerator5 = (HashSet<Vector2Int>.Enumerator)1;
										enumerator = (HashSet<Vector2Int>.Enumerator)1;
										value = (Vector3Int)(&enumerator5);
										boundsEdges2 = actor.m_boundsEdges;
										goto IL_0b8b;
									}
									throw new NullReferenceException();
								}
							}
							if (actor.m_boundsEdges != null)
							{
								HashSet<Vector2Int>.Enumerator enumerator6 = (HashSet<Vector2Int>.Enumerator)1;
								enumerator = (HashSet<Vector2Int>.Enumerator)1;
								value = (Vector3Int)(&enumerator6);
								boundsEdges2 = actor.m_boundsEdges;
								goto IL_0b8b;
							}
							throw new NullReferenceException();
						}
						throw new NullReferenceException();
					}
					throw new NullReferenceException();
					IL_04e6:
					Vector3Int value2;
					HashSet<Vector3Int> boundsEdges3;
					if (hashSet != null)
					{
						if (hashSet.Contains((Vector2Int)1))
						{
							goto IL_0602;
						}
						if (hashSet != null)
						{
							if (hashSet.Contains((Vector2Int)0))
							{
								if (hashSet == null)
								{
									throw new NullReferenceException();
								}
								if (!hashSet.Contains((Vector2Int)1))
								{
									if (actor.m_boundsEdges != null)
									{
										HashSet<Vector2Int>.Enumerator enumerator7 = (HashSet<Vector2Int>.Enumerator)1;
										enumerator = (HashSet<Vector2Int>.Enumerator)1;
										value2 = (Vector3Int)(&enumerator7);
										boundsEdges3 = actor.m_boundsEdges;
										goto IL_0b74;
									}
									throw new NullReferenceException();
								}
							}
							if (actor.m_boundsEdges != null)
							{
								HashSet<Vector2Int>.Enumerator enumerator8 = (HashSet<Vector2Int>.Enumerator)1;
								enumerator = (HashSet<Vector2Int>.Enumerator)1;
								value2 = (Vector3Int)(&enumerator8);
								boundsEdges3 = actor.m_boundsEdges;
								goto IL_0b74;
							}
							throw new NullReferenceException();
						}
						throw new NullReferenceException();
					}
					throw new NullReferenceException();
					IL_0b8b:
					bool flag6 = boundsEdges2.AddIfNotPresent(value);
					goto IL_071c;
					IL_071c:
					Vector2Int item3 = (Vector2Int)(-1);
					if (hashSet != null)
					{
						if (hashSet.Contains(item3))
						{
							continue;
						}
						if (hashSet != null)
						{
							if (hashSet.Contains((Vector2Int)0))
							{
								Vector2Int item4 = (Vector2Int)(-1);
								if (hashSet == null)
								{
									throw new NullReferenceException();
								}
								if (!hashSet.Contains(item4))
								{
									if (actor.m_boundsEdges != null)
									{
										bool flag7 = actor.m_boundsEdges.AddIfNotPresent((Vector3Int)(&enumerator9));
										enumerator = (HashSet<Vector2Int>.Enumerator)0;
										continue;
									}
									throw new NullReferenceException();
								}
							}
							if (actor.m_boundsEdges != null)
							{
								bool flag8 = actor.m_boundsEdges.AddIfNotPresent((Vector3Int)(&enumerator10));
								enumerator = (HashSet<Vector2Int>.Enumerator)0;
								continue;
							}
							throw new NullReferenceException();
						}
						throw new NullReferenceException();
					}
					throw new NullReferenceException();
					IL_0b74:
					bool flag9 = boundsEdges3.AddIfNotPresent(value2);
					goto IL_0602;
				}
				actor.m_boundsDirty = false;
				HashSet<Vector2Int>.Enumerator enumerator11 = default;
				bool flag10 = enumerator11.MoveNext();
				return;
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	public unsafe static void AddChild(int a_parentId, int a_childId, bool a_updateGrid = true, bool a_maintainRotation = false, bool a_maintainPosition = false)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_0669: Expected Obj, but got Ref
		//IL_00a4: Expected Obj, but got I
		//IL_00fb: Expected Obj, but got I
		//IL_06d0: Expected Obj, but got Ref
		//IL_0136: Expected Obj, but got I
		//IL_0146: Expected Obj, but got I
		//IL_0217: Expected Obj, but got I
		//IL_0268: Expected Obj, but got I
		//IL_0301: Expected Obj, but got I
		//IL_0299: Expected Obj, but got Ref
		//IL_02c2: Expected Obj, but got I
		//IL_0360: Expected Obj, but got I
		//IL_03b2: Expected VT, but got I4
		//IL_05c0: Expected Obj, but got I
		//IL_04f0: Expected Obj, but got I
		//IL_052a: Expected VT, but got Ref
		//IL_0533: Expected Ref, but got VT
		//IL_0545: Expected VT, but got Ref
		//IL_0485: Expected Obj, but got I
		//IL_0495: Expected Obj, but got I
		//IL_0460: Expected Obj, but got I
		//IL_0470: Expected Obj, but got I
		//IL_0742: Expected I, but got Obj
		//IL_0775: Unknown result type (might be due to invalid IL or missing references)
		//IL_077a: Expected Obj, but got Unknown
		//IL_07a3: Expected Obj, but got I
		//IL_07b1: Expected VT, but got Ref
		//IL_07f4: Expected F4, but got I
		object obj2 = default;
		object obj = (object)(&obj2);
		_ = 0;
		_ = 0;
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		bool flag = (object)SingletonManager<ActorManager>.s_instance == null;
		bool flag2 = a_updateGrid;
		bool flag3 = a_maintainRotation;
		if (!flag)
		{
			bool flag4 = s_instance.m_actors == null;
			flag2 = a_updateGrid;
			flag3 = a_maintainRotation;
			if (!flag4)
			{
				ref Actor reference = ref System.Runtime.CompilerServices.Unsafe.As<object, Actor>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 121));
				bool flag5 = s_instance.m_actors.TryGetValue(a_parentId, out reference);
				bool flag6 = !flag5;
				flag3 = false;
				if (flag6)
				{
					object obj3 = (object)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 87));
					Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_value_box\"");
					object arg = default;
					string message = $"Unable to find actor with id {arg}";
					Exception ex = new Exception(message);
					throw ex;
				}
				bool flag7 = ((Dictionary<int, Actor>)0).TryGetValue(a_parentId, out reference);
				bool flag8 = !flag7;
				flag2 = (byte)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference) != 0;
				flag3 = false;
				if (!flag8)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v180 @ rax_v31 (System.Boolean)+70]");
					bool flag9 = (nint)0 == 0;
					flag2 = (byte)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference) != 0;
					flag3 = false;
					if (!flag9)
					{
						ref Actor reference2 = ref System.Runtime.CompilerServices.Unsafe.As<object, Actor>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 113));
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v180 @ rax_v31 (System.Boolean)+70]");
						bool flag10 = ((Dictionary<int, Actor>)0).TryGetValue(a_childId, out reference2);
						bool flag11 = !flag10;
						flag2 = (byte)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference2) != 0;
						flag3 = false;
						if (flag11)
						{
							object obj4 = (object)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 87));
							Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_value_box\"");
							object arg2 = default;
							string message2 = $"Unable to find actor with id {arg2}";
							Exception ex2 = new Exception(message2);
							throw ex2;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-71]");
						object obj5 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-79]");
						object obj6 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-71]");
						nint num = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-79]");
						if (num == 0)
						{
							return;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-71]");
						bool flag12 = (nint)0 == 0;
						flag2 = (byte)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference2) != 0;
						flag3 = false;
						if (!flag12)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v181 @ rax_v34+68]");
							bool flag13 = (nint)0 <= (nint)0;
							int a_oldParent = 0;
							flag2 = (byte)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference2) != 0;
							flag3 = false;
							if (!flag13)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v181 @ rax_v34+68]");
								a_oldParent = 0;
								DetachChild(a_childId);
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-79]");
								obj6 = 0;
								flag2 = false;
								flag3 = false;
							}
							if (obj6 != null)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v201 @ rcx_v30+60]");
								if ((nint)0 != 0)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v201 @ rcx_v30+60]");
									bool flag14 = ((List<int>)0).Contains(a_childId);
									bool flag15 = !flag14;
									flag2 = false;
									if (!flag15)
									{
										object obj7 = (object)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 87));
										Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-79]");
										object arg3 = default;
										string a_message = $"{0} already has {arg3}";
										Log.Error(a_message);
										flag2 = false;
										flag3 = false;
									}
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-79]");
									object obj8 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-79]");
									if ((nint)0 != 0)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v183 @ rax_v39+60]");
										if ((nint)0 != 0)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v183 @ rax_v39+60]");
											((List<int>)0).Add(a_childId);
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-71]");
											bool flag16 = (nint)0 == 0;
											flag2 = false;
											if (!flag16)
											{
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+77]");
												bool flag17 = (nint)0 != 0;
												PositionModule.Component.LevelPosition levelPosition = (PositionModule.Component.LevelPosition)a_childId;
												flag2 = false;
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v183 @ rax_v39+60]");
												int num2 = 0;
												if (!flag17)
												{
													((List<int>)(object)typeof(PositionModule)).Add(a_childId);
													ComponentCollection<PositionModule.Component> componentCollection = default;
													bool flag18 = componentCollection == null;
													flag2 = false;
													if (flag18)
													{
														goto IL_05c6;
													}
													PositionModule.Component component = componentCollection.Get(a_parentId);
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+3]");
													object obj10;
													if ((nint)0 == 0)
													{
														Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+B]");
														object obj9 = 0;
														Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+13]");
														obj10 = 0;
													}
													else
													{
														Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+17]");
														object obj9 = 0;
														Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+1F]");
														obj10 = 0;
													}
													_ = 0;
													_ = 0;
													nint num3 = (nint)typeof(Vector3);
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v835 @ rax_v58 (Il2CppClass<UnityEngine.Vector3>)+B8]");
													nint num4 = 0;
													_ = Vector3.zeroVector;
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v836 @ rcx_v46 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
													_ = 0;
													object obj11 = obj10;
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v836 @ rcx_v46 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
													object obj12 = obj11 + 0;
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+7]");
													_ = 0;
													_ = 0;
													_ = Vector3.zeroVector;
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-49]");
													object obj13 = 0;
													levelPosition = (PositionModule.Component.LevelPosition)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 25));
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-59]");
													_ = 0;
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-49]");
													_ = 0;
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-29]");
													float num5 = 0f;
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-29]");
													_ = 0;
													int a_force = default;
													PositionModule.Component.SetPosition(a_childId, levelPosition, a_updateGrid, a_sampleY: false, (byte)a_force != 0);
													flag2 = a_updateGrid;
													flag3 = false;
													num2 = a_childId;
												}
												if (!a_maintainRotation)
												{
													Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18074BAF0");
													ComponentCollection<RotationModule.Component> componentCollection2 = default;
													if (componentCollection2 == null)
													{
														goto IL_05c6;
													}
													RotationModule.Component component2 = componentCollection2.Get(a_parentId);
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-9]");
													object obj13 = 0;
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1+7]");
													_ = 0;
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-19]");
													_ = 0;
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-9]");
													_ = 0;
													RotationModule.Component component3 = (RotationModule.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 89));
													Quaternion worldRotation = ((RotationModule.Component*)component3)->WorldRotation;
													Quaternion a_rotation = (Quaternion)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 105));
													float num5 = worldRotation.x;
													_ = worldRotation.x;
													RotationModule.Component.SetRotation(a_childId, a_rotation);
													flag2 = false;
													flag3 = false;
												}
												ActorManager instance = SingletonManager<ActorManager>.Instance;
												if ((object)instance != null)
												{
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ rbp_v1-71]");
													instance.TriggerOnParentChanged((Actor)0, a_oldParent, a_parentId);
													return;
												}
											}
										}
									}
								}
							}
						}
					}
				}
			}
		}
		goto IL_05c6;
		IL_05c6:
		throw new NullReferenceException();
	}

	public unsafe static void DetatchDockable(int a_childId)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_08f0: Expected Obj, but got I4
		//IL_0034: Expected F4, but got I4
		//IL_003d: Expected F4, but got I4
		//IL_092a: Expected F4, but got I4
		//IL_0933: Expected F4, but got I4
		//IL_008c: Expected F4, but got I4
		//IL_0095: Expected F4, but got I4
		//IL_094f: Expected Obj, but got Ref
		//IL_00c1: Expected Obj, but got I
		//IL_00e1: Expected F4, but got I4
		//IL_00ea: Expected F4, but got I4
		//IL_013d: Expected Obj, but got I
		//IL_0171: Expected F4, but got I4
		//IL_017a: Expected F4, but got I4
		//IL_01a2: Expected F4, but got I4
		//IL_01ab: Expected F4, but got I4
		//IL_0995: Expected F4, but got I4
		//IL_099e: Expected F4, but got I4
		//IL_01f3: Expected Obj, but got I
		//IL_020b: Expected F4, but got I4
		//IL_0214: Expected F4, but got I4
		//IL_027c: Expected Obj, but got I
		//IL_029c: Expected F4, but got I4
		//IL_02a1: Expected I, but got Obj
		//IL_02da: Expected F4, but got I4
		//IL_02df: Expected I, but got Obj
		//IL_030f: Expected Obj, but got I
		//IL_0323: Expected Obj, but got I
		//IL_0343: Expected F4, but got I4
		//IL_039d: Expected F4, but got I4
		//IL_0468: Expected Obj, but got I
		//IL_0488: Expected F4, but got I4
		//IL_04cc: Expected F4, but got I4
		//IL_041c: Expected VT, but got Ref
		//IL_0429: Expected VT, but got Ref
		//IL_0429: Expected Ref, but got VT
		//IL_0437: Expected VT, but got Ref
		//IL_0445: Expected Ref, but got VT
		//IL_0547: Expected Obj, but got I
		//IL_055b: Expected Obj, but got I
		//IL_052d: Expected Obj, but got I
		//IL_06c3: Expected F4, but got I4
		//IL_06fa: Expected F4, but got I4
		//IL_05cb: Expected F4, but got I4
		//IL_0a23: Expected I, but got Obj
		//IL_0a3c: Expected F4, but got VT
		//IL_0840: Expected Obj, but got I
		//IL_0746: Expected F4, but got I4
		//IL_066b: Expected VT, but got Ref
		//IL_0679: Expected Ref, but got VT
		//IL_0695: Expected Obj, but got VT
		//IL_0775: Expected VT, but got Ref
		//IL_07ac: Expected F4, but got I4
		//IL_07b4: Expected I, but got VT
		object obj2 = default;
		object obj = (object)(&obj2);
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		obj = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		bool flag = (object)SingletonManager<ActorManager>.s_instance == null;
		float num = 0f;
		float num2 = 0f;
		if (!flag)
		{
			bool flag2 = s_instance.m_actors == null;
			num = 0f;
			num2 = 0f;
			if (!flag2)
			{
				ref Actor value = ref System.Runtime.CompilerServices.Unsafe.As<object, Actor>(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 96));
				bool flag3 = s_instance.m_actors.TryGetValue(a_childId, out value);
				bool flag4 = !flag3;
				num = 0f;
				num2 = 0f;
				nint num3 = 0;
				if (flag4)
				{
					object obj3 = (object)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 80));
					Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_value_box\"");
					object arg = default;
					string message = $"Unable to find actor with id {arg}";
					Exception ex = new Exception(message);
					throw ex;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+60]");
				object obj4 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+60]");
				bool flag5 = (nint)0 == 0;
				num = 0f;
				num2 = 0f;
				nint num4 = a_childId;
				num3 = 0;
				if (!flag5)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v186 @ rax_v34+68]");
					if ((nint)0 <= (nint)0)
					{
						return;
					}
					bool flag6 = ((Dictionary<int, Actor>)0).TryGetValue(a_childId, out value);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+60]");
					num4 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+60]");
					bool flag7 = (nint)0 == 0;
					num = 0f;
					num2 = 0f;
					num3 = 0;
					if (!flag7)
					{
						bool flag8 = !flag6;
						num = 0f;
						num2 = 0f;
						num3 = 0;
						if (!flag8)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v187 @ rax_v36 (System.Boolean)+70]");
							bool flag9 = (nint)0 == 0;
							num = 0f;
							num2 = 0f;
							num3 = 0;
							if (!flag9)
							{
								ref Actor reference = ref System.Runtime.CompilerServices.Unsafe.As<object, Actor>(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 104));
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v187 @ rax_v36 (System.Boolean)+70]");
								nint num5 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v414 @ rdx_v1 (Il2CppMethodInfo)+68]");
								bool flag10 = ((Dictionary<int, Actor>)num5).TryGetValue(0, out reference);
								bool flag11 = !flag10;
								num = 0f;
								num2 = 0f;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v414 @ rdx_v1 (Il2CppMethodInfo)+68]");
								num4 = 0;
								value = ref reference;
								num3 = 0;
								if (flag11)
								{
									throw new NullReferenceException();
								}
								num2 = PositionUtils.GetPosition(a_childId).x;
								int footprintRotation = PositionUtils.GetFootprintRotation(a_childId);
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+68]");
								object obj5 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+68]");
								bool flag12 = (nint)0 == 0;
								num = 0f;
								num4 = unchecked((nint)null);
								value = ref *(Actor*)null;
								num3 = 0;
								if (!flag12)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v201 @ rcx_v33+60]");
									bool flag13 = (nint)0 == 0;
									num = 0f;
									num4 = unchecked((nint)null);
									value = ref *(Actor*)null;
									num3 = 0;
									if (!flag13)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v201 @ rcx_v33+60]");
										bool flag14 = ((Dictionary<int, Actor>)0).TryGetValue(a_childId, out *(Actor*)null);
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+60]");
										object obj6 = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+60]");
										bool flag15 = (nint)0 == 0;
										num = 0f;
										num4 = a_childId;
										value = ref *(Actor*)null;
										num3 = 0;
										if (!flag15)
										{
											_ = 0;
											bool flag16 = ((Dictionary<int, Actor>)(object)typeof(PositionModule)).TryGetValue(a_childId, out *(Actor*)null);
											bool flag17 = !flag16;
											num = 0f;
											num4 = a_childId;
											value = ref *(Actor*)null;
											num3 = 0;
											if (!flag17)
											{
												ref PositionModule.Component reference2 = ref System.Runtime.CompilerServices.Unsafe.As<object, PositionModule.Component>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 128));
												bool flag18 = ((ComponentCollection<PositionModule.Component>)(object)typeof(PositionModule)).TryGet(a_childId, out reference2);
												bool flag19 = !flag18;
												int num6 = a_childId;
												if (!flag19)
												{
													PositionModule.Component component = (PositionModule.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 128));
													float num7 = default;
													((PositionModule.Component*)component)->SetWorldPosition((Vector3)(&num7));
													PositionModule.Component component2 = (PositionModule.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 128));
													((PositionModule.Component*)component2)->Commit();
													num6 = 1;
													reference2 = ref *(PositionModule.Component*)null;
												}
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+60]");
												object obj7 = 0;
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+60]");
												bool flag20 = (nint)0 == 0;
												num = 0f;
												num4 = num6;
												value = ref System.Runtime.CompilerServices.Unsafe.As<PositionModule.Component, Actor>(ref reference2);
												num3 = 0;
												if (!flag20)
												{
													Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v191 @ rax_v46+30]");
													bool flag21 = (nint)0 == 0;
													num = 0f;
													num4 = num6;
													value = ref System.Runtime.CompilerServices.Unsafe.As<PositionModule.Component, Actor>(ref reference2);
													num3 = 0;
													if (!flag21)
													{
														nint num8 = 0;
														Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v179 @ rdi_v11 (Il2CppMethodInfo)+38]");
														if ((nint)0 == 0)
														{
															bool flag22 = ((ComponentCollection<PositionModule.Component>)0).TryGet(num6, out reference2);
														}
														Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v191 @ rax_v46+30]");
														DockableModule module = ((ActorType)0).GetModule<DockableModule>();
														Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v191 @ rax_v46+30]");
														ComponentCollection<RotationModule.Component> componentCollection = (ComponentCollection<RotationModule.Component>)0;
														bool flag23 = module == null;
														num4 = 0;
														value = ref System.Runtime.CompilerServices.Unsafe.As<PositionModule.Component, Actor>(ref reference2);
														num3 = 0;
														if (!flag23)
														{
															bool flag24 = module.DockableType != DockGrid.EDockType.Floor;
															num4 = 0;
															value = ref System.Runtime.CompilerServices.Unsafe.As<PositionModule.Component, Actor>(ref reference2);
															num3 = 0;
															if (!flag24)
															{
																bool flag25 = ((ComponentCollection<PositionModule.Component>)(object)typeof(FootprintModule)).TryGet(0, out reference2);
																bool flag26 = !flag25;
																num = 0f;
																num4 = 0;
																value = ref System.Runtime.CompilerServices.Unsafe.As<PositionModule.Component, Actor>(ref reference2);
																num3 = 0;
																if (flag26)
																{
																	goto IL_0846;
																}
																ref FootprintModule.Component reference3 = ref System.Runtime.CompilerServices.Unsafe.As<object, FootprintModule.Component>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 64));
																bool flag27 = ((ComponentCollection<FootprintModule.Component>)(object)typeof(FootprintModule)).TryGet(a_childId, out reference3);
																bool flag28 = !flag27;
																num4 = a_childId;
																value = ref System.Runtime.CompilerServices.Unsafe.As<FootprintModule.Component, Actor>(ref reference3);
																num3 = 0;
																componentCollection = (ComponentCollection<RotationModule.Component>)(object)typeof(FootprintModule);
																if (!flag28)
																{
																	FootprintModule.Component component3 = (FootprintModule.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 64));
																	((FootprintModule.Component*)component3)->Commit();
																	num4 = 1;
																	value = ref *(Actor*)null;
																	num3 = 0;
																	componentCollection = (ComponentCollection<RotationModule.Component>)component3;
																}
															}
														}
														bool flag29 = ((Dictionary<int, Actor>)(object)componentCollection).TryGetValue((int)num4, out value);
														bool flag30 = !flag29;
														num = 0f;
														if (!flag30)
														{
															bool flag31 = componentCollection.TryGet(a_childId, out var a_outComponent);
															bool flag32 = !flag31;
															num = 0f;
															num4 = a_childId;
															num3 = 0;
															if (!flag32)
															{
																Quaternion worldRotation = a_outComponent.WorldRotation;
																nint num9 = (nint)typeof(Quaternion);
																Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v959 @ rax_v59 (Il2CppClass<UnityEngine.Quaternion>)+B8]");
																nint num10 = 0;
																num2 = (float)Quaternion.identityQuaternion;
																bool flag33 = RotationModule.Component.Components == null;
																num = 0f;
																num4 = num10;
																value = ref *(Actor*)null;
																num3 = 0;
																if (flag33)
																{
																	goto IL_0846;
																}
																RotationModule.Component component4 = (RotationModule.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 128));
																_ = 0;
																Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,0Ch\"");
																_ = Quaternion.identityQuaternion;
																RotationModule.Component.Components.Commit(component4);
																num = 0f;
																num4 = (nint)component4;
																num3 = 0;
															}
															ActorManager instance = SingletonManager<ActorManager>.Instance;
															Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+68]");
															value = ref *(Actor*)null;
															Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+68]");
															if ((nint)0 != 0 && (object)instance != null)
															{
																Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+60]");
																nint num11 = 0;
																Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v416 @ r8_v1 (Core.Actors.Actor&)+20]");
																instance.TriggerOnParentChanged((Actor)num11, 0, 0);
																return;
															}
														}
													}
												}
											}
										}
									}
								}
							}
						}
					}
				}
			}
		}
		goto IL_0846;
		IL_0846:
		throw new NullReferenceException();
	}

	public unsafe static void DetachChild(int a_childId, bool a_maintainRotation = false, bool a_maintainLocalRotation = false)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_0034: Expected Obj, but got I4
		//IL_0699: Expected Obj, but got I4
		//IL_0093: Expected Obj, but got I4
		//IL_06c5: Expected Obj, but got Ref
		//IL_00bf: Expected Obj, but got I
		//IL_00df: Expected Obj, but got I4
		//IL_013a: Expected Obj, but got I
		//IL_0168: Expected Obj, but got I4
		//IL_0198: Expected Obj, but got I4
		//IL_070b: Expected Obj, but got I4
		//IL_01e8: Expected Obj, but got I
		//IL_0200: Expected Obj, but got I4
		//IL_023c: Expected Obj, but got I
		//IL_025c: Expected Obj, but got I4
		//IL_02a8: Expected Obj, but got I4
		//IL_02eb: Expected Obj, but got I
		//IL_02ff: Expected Obj, but got I
		//IL_031f: Expected Obj, but got I4
		//IL_0401: Expected Obj, but got I4
		//IL_076c: Expected VT, but got Ref
		//IL_07ae: Expected Obj, but got I4
		//IL_0414: Expected I4, but got VT
		//IL_038c: Expected Obj, but got I
		//IL_03a4: Expected Obj, but got I4
		//IL_03ac: Expected VT, but got I4
		//IL_0443: Expected VT, but got Ref
		//IL_0458: Expected I4, but got VT
		//IL_03d5: Expected Obj, but got I
		//IL_0536: Expected Obj, but got I
		//IL_04ef: Expected VT, but got Ref
		//IL_04f8: Expected Ref, but got VT
		//IL_0506: Expected VT, but got Ref
		//IL_0514: Expected Ref, but got VT
		//IL_05c4: Expected Obj, but got I
		//IL_05c4: Expected Obj, but got I4
		object obj2 = default;
		object obj = (object)(&obj2);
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
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		bool flag = (object)SingletonManager<ActorManager>.s_instance == null;
		object obj3 = 0;
		bool flag2 = a_maintainRotation;
		bool flag3 = a_maintainLocalRotation;
		ref RotationModule.Component reference3;
		Quaternion quaternion;
		if (!flag)
		{
			bool flag4 = s_instance.m_actors == null;
			obj3 = 0;
			flag2 = a_maintainRotation;
			flag3 = a_maintainLocalRotation;
			if (!flag4)
			{
				ref Actor reference = ref System.Runtime.CompilerServices.Unsafe.As<object, Actor>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 105));
				bool flag5 = s_instance.m_actors.TryGetValue(a_childId, out reference);
				bool flag6 = !flag5;
				obj3 = 0;
				nint num = 0;
				if (flag6)
				{
					object obj4 = (object)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 103));
					Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_value_box\"");
					object arg = default;
					string message = $"Unable to find actor with id {arg}";
					Exception ex = new Exception(message);
					throw ex;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-69]");
				object obj5 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-69]");
				bool flag7 = (nint)0 == 0;
				obj3 = 0;
				flag2 = (byte)a_childId != 0;
				flag3 = (byte)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference) != 0;
				num = 0;
				if (!flag7)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v147 @ rax_v34+68]");
					if ((nint)0 <= (nint)0)
					{
						return;
					}
					bool flag8 = ((Dictionary<int, Actor>)0).TryGetValue(a_childId, out reference);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-69]");
					flag2 = false;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-69]");
					bool flag9 = (byte)(~(nuint)0u) != 0;
					obj3 = 0;
					flag3 = (byte)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference) != 0;
					num = 0;
					if (!flag9)
					{
						bool flag10 = !flag8;
						obj3 = 0;
						flag3 = (byte)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference) != 0;
						num = 0;
						if (!flag10)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v148 @ rax_v36 (System.Boolean)+70]");
							bool flag11 = (nint)0 == 0;
							obj3 = 0;
							flag3 = (byte)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference) != 0;
							num = 0;
							if (!flag11)
							{
								ref Actor reference2 = ref System.Runtime.CompilerServices.Unsafe.As<object, Actor>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 97));
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v148 @ rax_v36 (System.Boolean)+70]");
								nint num2 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v316 @ rdx_v1 (System.Boolean)+68]");
								bool flag12 = ((Dictionary<int, Actor>)num2).TryGetValue(0, out reference2);
								bool flag13 = !flag12;
								obj3 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v316 @ rdx_v1 (System.Boolean)+68]");
								flag2 = false;
								flag3 = (byte)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference2) != 0;
								num = 0;
								if (flag13)
								{
									throw new NullReferenceException();
								}
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-61]");
								object obj6 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-61]");
								bool flag14 = (nint)0 == 0;
								obj3 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v316 @ rdx_v1 (System.Boolean)+68]");
								flag2 = false;
								flag3 = (byte)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference2) != 0;
								num = 0;
								if (!flag14)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v149 @ rax_v39+60]");
									bool flag15 = (nint)0 == 0;
									obj3 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v316 @ rdx_v1 (System.Boolean)+68]");
									flag2 = false;
									flag3 = (byte)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference2) != 0;
									num = 0;
									if (!flag15)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v149 @ rax_v39+60]");
										bool flag16 = ((Dictionary<int, Actor>)0).TryGetValue(a_childId, out *(Actor*)null);
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-69]");
										object obj7 = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-69]");
										bool flag17 = (nint)0 == 0;
										obj3 = 0;
										flag2 = (byte)a_childId != 0;
										flag3 = false;
										num = 0;
										if (!flag17)
										{
											_ = 0;
											nint num3;
											if (a_maintainRotation)
											{
												bool flag18 = RotationModule.Component.Components == null;
												obj3 = 0;
												flag2 = (byte)a_childId != 0;
												flag3 = false;
												num = 0;
												if (flag18)
												{
													goto IL_05ca;
												}
												reference3 = ref System.Runtime.CompilerServices.Unsafe.As<object, RotationModule.Component>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 73));
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v149 @ rax_v39+60]");
												bool flag19 = ((ComponentCollection<RotationModule.Component>)0).TryGet(a_childId, out reference3);
												bool flag20 = !flag19;
												obj3 = 0;
												quaternion = (Quaternion)a_childId;
												num = 0;
												if (flag20)
												{
													goto IL_040c;
												}
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-35]");
												obj3 = 0;
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-35]");
												_ = 0;
												num3 = 0;
											}
											else
											{
												_ = Quaternion.identityQuaternion;
												obj3 = 0;
												num3 = 0;
											}
											quaternion = (Quaternion)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 89));
											RotationModule.Component.SetRotation(a_childId, quaternion);
											reference3 = ref *(RotationModule.Component*)null;
											num = num3;
											goto IL_040c;
										}
									}
								}
							}
						}
					}
				}
			}
		}
		goto IL_05ca;
		IL_040c:
		flag2 = (byte)(int)quaternion != 0;
		flag3 = (byte)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference3) != 0;
		if (!a_maintainLocalRotation)
		{
			_ = Quaternion.identityQuaternion;
			Quaternion quaternion2 = (Quaternion)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 89));
			RotationModule.Component.SetLocalRotation(a_childId, quaternion2);
			flag2 = (byte)(int)quaternion2 != 0;
			flag3 = false;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180698050");
		object obj8 = default;
		if (obj8 != null)
		{
			ref PositionModule.Component a_outComponent = ref System.Runtime.CompilerServices.Unsafe.As<object, PositionModule.Component>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 33));
			bool flag21 = ((ComponentCollection<PositionModule.Component>)(object)typeof(PositionModule)).TryGet(a_childId, out a_outComponent);
			bool flag22 = !flag21;
			int num4 = a_childId;
			if (!flag22)
			{
				PositionModule.Component component = (PositionModule.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 33));
				((PositionModule.Component*)component)->DetachChild();
				PositionModule.Component component2 = (PositionModule.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 33));
				((PositionModule.Component*)component2)->Commit();
				num4 = 1;
				a_outComponent = ref *(PositionModule.Component*)null;
			}
			bool flag23 = ((ComponentCollection<PositionModule.Component>)0).TryGet(num4, out a_outComponent);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-61]");
			flag3 = false;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-61]");
			bool flag24 = (byte)(~(nuint)0u) != 0;
			flag2 = (byte)num4 != 0;
			nint num = 0;
			if (!flag24)
			{
				bool flag25 = !flag23;
				flag2 = (byte)num4 != 0;
				num = 0;
				if (!flag25)
				{
					bool flag26 = flag23;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rbp_v1-69]");
					nint num5 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v317 @ r8_v1 (System.Boolean)+20]");
					((ActorManager)flag26).TriggerOnParentChanged((Actor)num5, 0, 0);
					return;
				}
			}
		}
		goto IL_05ca;
		IL_05ca:
		throw new NullReferenceException();
	}

	public static void SetVisualTransformAttach(int a_childId, int a_parentId, Tag a_indirectAttachTag)
	{
		if ((object)a_indirectAttachTag != null && ((UnityEngine.Object)a_indirectAttachTag).m_CachedPtr != (IntPtr)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180975BC0");
			if (((ComponentCollection<VisualTransformAttachModule.Component>)(object)typeof(UnityEngine.Object)).TryGet(a_childId, out VisualTransformAttachModule.Component a_outComponent))
			{
				a_outComponent.Commit();
			}
		}
	}

	public static void ClearVisualTransformAttach(int a_childId)
	{
		//IL_0016: Expected Obj, but got I4
		int num = default;
		if (((ComponentCollection<VisualTransformAttachModule.Component>)num).TryGet(num, out var a_outComponent))
		{
			a_outComponent.Commit();
		}
	}

	public bool HasComponent(Type a_component)
	{
		//IL_002b: Expected I4, but got Obj
		if (ComponentTypes != null)
		{
			return ((HashSet<object>)(object)ComponentTypes).Contains((object)a_component);
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public bool HasComponents(TypeRef[] a_typeRefs)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Expected Obj, but got Unknown
		//IL_003b: Expected Obj, but got I4
		//IL_00ed: Expected I4, but got Obj
		//IL_0085: Expected Obj, but got I
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Expected Obj, but got Unknown
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Expected Obj, but got Unknown
		if (a_typeRefs.Length != 0)
		{
			object obj = a_typeRefs + 32;
			object obj2 = 0;
			while ((nint)obj2 < a_typeRefs.Length)
			{
				if ((nint)obj2 < a_typeRefs.Length)
				{
					object obj3 = obj;
					HashSet<Type> componentTypes = ComponentTypes;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v60 @ rdx_v6+18]");
					if (((HashSet<object>)(object)componentTypes).Contains((object)0))
					{
						obj2++;
						obj += 8;
						continue;
					}
					return false;
				}
				IndexOutOfRangeException ex = new IndexOutOfRangeException();
				return (byte)(int)ex != 0;
			}
		}
		return true;
	}

	public bool HasAnyComponents(TypeRef[] a_typeRefs)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Expected Obj, but got Unknown
		//IL_003b: Expected Obj, but got I4
		//IL_00e2: Expected I4, but got Obj
		//IL_0085: Expected Obj, but got I
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Expected Obj, but got Unknown
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Expected Obj, but got Unknown
		if (a_typeRefs.Length != 0)
		{
			object obj = a_typeRefs + 32;
			object obj2 = 0;
			while (true)
			{
				if ((nint)obj2 < a_typeRefs.Length)
				{
					if ((nint)obj2 < a_typeRefs.Length)
					{
						object obj3 = obj;
						HashSet<Type> componentTypes = ComponentTypes;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v60 @ rdx_v6+18]");
						if (((HashSet<object>)(object)componentTypes).Contains((object)0))
						{
							break;
						}
						obj2++;
						obj += 8;
						continue;
					}
					IndexOutOfRangeException ex = new IndexOutOfRangeException();
					return (byte)(int)ex != 0;
				}
				return false;
			}
		}
		return true;
	}

	public static int GetRootActor(int a_actorId)
	{
		//IL_00d5: Expected I4, but got Obj
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		if ((object)SingletonManager<ActorManager>.s_instance != null && s_instance.m_actors != null)
		{
			if (s_instance.m_actors.TryGetValue(a_actorId, out var value))
			{
				if (value == null)
				{
					goto IL_00c7;
				}
				if (value.m_parentId > 0)
				{
					return GetRootActor(value.m_parentId);
				}
			}
			return a_actorId;
		}
		goto IL_00c7;
		IL_00c7:
		NullReferenceException ex = new NullReferenceException();
		return (int)ex;
	}

	public static int GetRootActor(Actor a_actor)
	{
		//IL_006a: Expected I4, but got I8
		if (a_actor != null)
		{
			if (a_actor.m_parentId <= 0)
			{
				return a_actor.m_id;
			}
			return GetRootActor(a_actor.m_parentId);
		}
		return -1;
	}

	public static int GetParentActor(int a_actorId)
	{
		//IL_00c8: Expected I4, but got Obj
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		if ((object)SingletonManager<ActorManager>.s_instance != null && s_instance.m_actors != null)
		{
			if (s_instance.m_actors.TryGetValue(a_actorId, out var value))
			{
				if (value == null)
				{
					goto IL_00ba;
				}
				if (value.m_parentId > 0)
				{
					return value.m_parentId;
				}
			}
			return a_actorId;
		}
		goto IL_00ba;
		IL_00ba:
		NullReferenceException ex = new NullReferenceException();
		return (int)ex;
	}

	public static int GetChildIndex(int a_id)
	{
		//IL_005b: Expected Obj, but got I4
		//IL_010c: Expected I4, but got I8
		//IL_00a0: Expected Obj, but got I
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Expected Obj, but got Unknown
		int parentActor = GetParentActor(a_id);
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		bool flag = s_instance.m_actors.TryGetValue(parentActor, out var value);
		List<int> children = value.m_children;
		int num = 0;
		object obj = 32;
		int num2 = 0;
		while (true)
		{
			int num3 = num2;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ rax_v19 (System.Collections.Generic.List`1<System.Int32>)+18]");
			if ((nint)num3 < (nint)0)
			{
				int num4 = num;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ rax_v19 (System.Collections.Generic.List`1<System.Int32>)+18]");
				if ((nint)num4 >= (nint)0)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ rax_v19 (System.Collections.Generic.List`1<System.Int32>)+10]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v106 @ rdx_v7+v123 @ rcx_v14]");
				if ((nint)0 != a_id)
				{
					num++;
					obj += 4;
					num2 = num;
					continue;
				}
				return num;
			}
			return -1;
		}
		System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
		int result = default;
		return result;
	}

	public static bool HasNoChildren(int a_actorId)
	{
		//IL_00da: Expected I4, but got Obj
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		if ((object)SingletonManager<ActorManager>.s_instance != null && s_instance.m_actors != null)
		{
			if (!s_instance.m_actors.TryGetValue(a_actorId, out var value))
			{
				return true;
			}
			if (value != null)
			{
				List<int> children = value.m_children;
				if (value.m_children != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v104 @ rcx_v7 (System.Collections.Generic.List`1<System.Int32>)+18]");
					return (nint)0 == 0;
				}
			}
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public bool HasChildrenWithComponent(Type a_type)
	{
		//IL_01ad: Expected Obj, but got I
		//IL_0068: Expected Obj, but got I
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Expected Obj, but got Unknown
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		while (true)
		{
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v120 @ stack_-28_v11+1C]");
				if (obj2 != null)
				{
					break;
				}
				object obj3 = obj4;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v120 @ stack_-28_v11+18]");
				if ((nint)obj3 >= 0)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v120 @ stack_-28_v11+10]");
				object obj5 = 0;
				object obj6 = obj4 + 1;
				ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
				Dictionary<int, Actor> actors = s_instance.m_actors;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v142 @ rdx_v15+20+v127 @ stack_-20_v10*4]");
				bool flag = actors.TryGetValue(0, out var value);
				bool flag2 = !flag;
				obj4 = obj6;
				if (!flag2)
				{
					bool flag3 = ((HashSet<object>)(object)value.ComponentTypes).Contains((object)a_type);
					bool flag4 = !flag3;
					obj4 = obj6;
					if (!flag4)
					{
						return true;
					}
				}
				continue;
			}
			throw new NullReferenceException();
		}
		bool flag5 = obj == null;
		Actor actor = (Actor)0;
		if (!flag5)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v120 @ stack_-28_v11+1C]");
			if (obj2 == null)
			{
				return false;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			actor = null;
		}
		throw new NullReferenceException();
	}

	public unsafe static bool HasChild<T>(int a_actorId, out Actor a_actor) where T : ActorType
	{
		//IL_023f: Expected VT, but got Ref
		//IL_027a: Expected Obj, but got I
		//IL_00e0: Expected Obj, but got I
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r8 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		if (!s_instance.m_actors.TryGetValue(a_actorId, out var _))
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
			object arg = default;
			System.ParamsArray paramsArray = new System.ParamsArray(arg);
			System.ParamsArray paramsArray2 = default;
			string a_message = string.FormatHelper((IFormatProvider)null, "Unable to find actor with id {0}", (System.ParamsArray)(&paramsArray2));
			Log.Error(a_message);
			goto IL_0288;
		}
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		ref Actor reference;
		while (true)
		{
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v237 @ stack_-70_v12+1C]");
				if (obj2 != null)
				{
					break;
				}
				object obj3 = obj4;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v237 @ stack_-70_v12+18]");
				if ((nint)obj3 >= 0)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v237 @ stack_-70_v12+10]");
				object obj5 = 0;
				object obj6 = obj4 + 1;
				ActorManager s_instance2 = SingletonManager<ActorManager>.s_instance;
				Dictionary<int, Actor> actors = s_instance2.m_actors;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v225 @ rdx_v23+20+v206 @ stack_-68_v10*4]");
				bool flag = actors.TryGetValue(0, out var value2);
				bool flag2 = !flag;
				obj4 = obj6;
				if (!flag2)
				{
					bool flag3 = ((Dictionary<int, Actor>)(object)value2.m_actorType).TryGetValue(0, out value2);
					bool flag4 = !flag3;
					obj4 = obj6;
					if (!flag4)
					{
						reference = ref *(Actor*)value2;
						return true;
					}
				}
				continue;
			}
			throw new NullReferenceException();
		}
		bool flag5 = obj == null;
		Dictionary<int, Actor> dictionary = (Dictionary<int, Actor>)0;
		if (!flag5)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v237 @ stack_-70_v12+1C]");
			if (obj2 == null)
			{
				goto IL_0288;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			dictionary = null;
		}
		throw new NullReferenceException();
		IL_0288:
		reference = ref *(Actor*)null;
		return false;
	}

	public int TallyChildren(ActorType a_type, bool a_checkChildren)
	{
		//IL_02f1: Expected Obj, but got I
		//IL_0077: Expected Obj, but got I
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Expected Obj, but got Unknown
		//IL_029b: Expected Obj, but got I4
		//IL_02b5: Expected Obj, but got I4
		int num = 0;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		while (true)
		{
			object obj6;
			Actor value;
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ stack_-30_v12+1C]");
				if (obj2 != null)
				{
					break;
				}
				object obj3 = obj4;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ stack_-30_v12+18]");
				if ((nint)obj3 >= 0)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ stack_-30_v12+10]");
				object obj5 = 0;
				obj6 = obj4 + 1;
				ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
				Dictionary<int, Actor> actors = s_instance.m_actors;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v152 @ rdx_v16+20+v137 @ stack_-28_v11*4]");
				bool flag = actors.TryGetValue(0, out value);
				bool flag2 = !flag;
				obj4 = obj6;
				if (flag2)
				{
					continue;
				}
				ActorType actorType = value.m_actorType;
				bool flag3 = (object)value.m_actorType == null;
				bool flag4 = (object)a_type == null;
				object obj7 = flag4 & flag3;
				bool flag5 = obj7 == null;
				object obj8 = !flag5;
				if (obj8 == null)
				{
					bool flag6;
					if ((object)a_type != null)
					{
						if ((object)value.m_actorType != null)
						{
							object obj9 = (object)value.m_actorType - (object)a_type;
							flag6 = obj9 == null;
						}
						else
						{
							flag6 = ((UnityEngine.Object)a_type).m_CachedPtr == (IntPtr)0;
						}
					}
					else
					{
						flag6 = ((UnityEngine.Object)actorType).m_CachedPtr == (IntPtr)0;
					}
					if (!flag6)
					{
						goto IL_0304;
					}
				}
				num++;
				goto IL_0304;
			}
			throw new NullReferenceException();
			IL_0304:
			bool flag7 = !a_checkChildren;
			obj4 = obj6;
			if (!flag7)
			{
				int num2 = value.TallyChildren(a_type, a_checkChildren: true);
				num += num2;
				obj4 = obj6;
			}
		}
		bool flag8 = obj == null;
		Actor actor = (Actor)0;
		if (!flag8)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ stack_-30_v12+1C]");
			if (obj2 == null)
			{
				return num;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			actor = null;
		}
		throw new NullReferenceException();
	}

	public static bool ActorHasParent(int a_actorId)
	{
		//IL_011f: Expected I4, but got Obj
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		if ((object)SingletonManager<ActorManager>.s_instance != null && s_instance.m_actors != null)
		{
			Actor actor = s_instance.m_actors.get_Item(a_actorId);
			if (actor != null)
			{
				int num = actor.m_parentId ^ actor.m_parentId;
				int num2 = actor.m_parentId & num;
				bool flag = num2 < 0;
				bool flag2 = actor.m_parentId < 0;
				bool flag3 = actor.m_parentId == 0;
				bool flag4 = flag2 == flag;
				bool flag5 = !flag3;
				return flag5 & flag4;
			}
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public static bool IsRelatedTo(int a_actorA, int a_actorB)
	{
		//IL_0048: Expected Obj, but got I4
		if (a_actorA != a_actorB)
		{
			int rootActor = GetRootActor(a_actorA);
			int rootActor2 = GetRootActor(a_actorB);
			object obj = rootActor - rootActor2;
			return obj == null;
		}
		return true;
	}

	public static bool IsRelatedTo(int a_actorA, Actor a_actorB)
	{
		//IL_00da: Expected I4, but got Obj
		//IL_00b2: Expected Obj, but got I4
		//IL_007f: Expected Obj, but got I4
		if (a_actorB != null)
		{
			if (a_actorA != a_actorB.m_id)
			{
				int rootActor = GetRootActor(a_actorA);
				if (a_actorB.m_parentId <= 0)
				{
					object obj = rootActor - a_actorB.m_id;
					return obj == null;
				}
				int rootActor2 = GetRootActor(a_actorB.m_parentId);
				object obj2 = rootActor - rootActor2;
				return obj2 == null;
			}
			return true;
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public static bool IsChildOf(int a_actorId, int a_parentActor)
	{
		//IL_0101: Expected I4, but got Obj
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		if ((object)SingletonManager<ActorManager>.s_instance != null && s_instance.m_actors != null)
		{
			if (s_instance.m_actors.TryGetValue(a_actorId, out var value))
			{
				if (value == null)
				{
					goto IL_00f3;
				}
				if (value.m_parentId == a_parentActor)
				{
					return true;
				}
				if (value.m_parentId > 0)
				{
					return IsChildOf(value.m_parentId, a_parentActor);
				}
			}
			return false;
		}
		goto IL_00f3;
		IL_00f3:
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public unsafe static int FindActorFromModule(int a_parent, ActorModule a_module)
	{
		//IL_0045: Expected Obj, but got I4
		//IL_004e: Expected Obj, but got I4
		//IL_0068: Expected Obj, but got I4
		//IL_00e2: Expected Obj, but got I
		//IL_0244: Unknown result type (might be due to invalid IL or missing references)
		//IL_0249: Expected Obj, but got Unknown
		//IL_0252: Unknown result type (might be due to invalid IL or missing references)
		//IL_0257: Expected Obj, but got Unknown
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Expected Ref, but got Unknown
		//IL_0204: Expected I8, but got I4
		//IL_0212: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Expected Ref, but got Unknown
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		bool flag = s_instance.m_actors.TryGetValue(a_parent, out var value);
		object obj = 0;
		object obj2 = 0;
		ref Actor reference = ref value;
		Actor actor = value;
		object obj3 = 32;
		while (true)
		{
			List<int> children = actor.m_children;
			object obj4 = obj2;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v148 @ rax_v18 (System.Collections.Generic.List`1<System.Int32>)+18]");
			ulong num;
			if ((nint)obj4 < 0)
			{
				List<int> children2 = actor.m_children;
				object obj5 = obj;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v115 @ rdx_v11 (System.Collections.Generic.List`1<System.Int32>)+18]");
				if ((nint)obj5 >= 0)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v115 @ rdx_v11 (System.Collections.Generic.List`1<System.Int32>)+10]");
				object obj6 = 0;
				ActorManager s_instance2 = SingletonManager<ActorManager>.s_instance;
				Dictionary<int, Actor> actors = s_instance2.m_actors;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v176 @ rsi_v6+v161 @ rcx_v23]");
				bool flag2 = actors.TryGetValue(0, out var value2);
				string name = value2.Name;
				string id = a_module.Id;
				if ((object)value2.Name != id)
				{
					bool flag3 = value2.Name == null;
					num = (ulong)(nint)(&value2);
					if (flag3)
					{
						goto IL_023b;
					}
					bool flag4 = id == null;
					num = (ulong)(nint)(&value2);
					if (flag4)
					{
						goto IL_023b;
					}
					bool flag5 = name._stringLength != id._stringLength;
					num = (ulong)(nint)(&value2);
					if (flag5)
					{
						goto IL_023b;
					}
					ref byte second = ref *(byte*)(id + 20);
					num = (ulong)(name._stringLength + name._stringLength);
					if (!System.SpanHelpers.SequenceEqual(ref *(byte*)(value2.Name + 20), ref second, num))
					{
						goto IL_023b;
					}
				}
				return value2.m_id;
			}
			throw new NullReferenceException();
			IL_023b:
			obj++;
			obj3 += 4;
			obj2 = obj;
			reference = ref *(Actor*)num;
			actor = value;
		}
		System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
		int result = default;
		return result;
	}

	public unsafe static bool TryGetChild<T>(int a_actorId, out Actor a_result) where T : ActorType
	{
		//IL_00f8: Expected I4, but got Obj
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r8 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		ref Actor reference = ref *(Actor*)null;
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		if ((object)SingletonManager<ActorManager>.s_instance != null && s_instance.m_actors != null)
		{
			if (!s_instance.m_actors.TryGetValue(a_actorId, out var value))
			{
				return false;
			}
			if (value != null)
			{
				return value.TryGetChild<T>(out a_result);
			}
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public unsafe bool TryGetChild<T>(out Actor a_result) where T : ActorType
	{
		//IL_002e: Expected Obj, but got I
		//IL_01fa: Expected Obj, but got I
		//IL_0096: Expected Obj, but got I
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r8 (Il2CppMethodInfo)+38]");
		Actor actor;
		if ((nint)0 == 0)
		{
			actor = (Actor)0;
		}
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		while (true)
		{
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v149 @ stack_-38_v10+1C]");
				if (obj2 != null)
				{
					break;
				}
				object obj3 = obj4;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v149 @ stack_-38_v10+18]");
				if ((nint)obj3 >= 0)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v149 @ stack_-38_v10+10]");
				object obj5 = 0;
				object obj6 = obj4 + 1;
				ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
				Dictionary<int, Actor> actors = s_instance.m_actors;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v167 @ rdx_v17+20+v152 @ stack_-30_v9*4]");
				bool flag = actors.TryGetValue(0, out var value);
				bool flag2 = !flag;
				obj4 = obj6;
				if (!flag2)
				{
					bool flag3 = ((Dictionary<int, Actor>)(object)value.m_actorType).TryGetValue(0, out value);
					bool flag4 = !flag3;
					obj4 = obj6;
					if (!flag4)
					{
						ref Actor reference = ref *(Actor*)value;
						return true;
					}
				}
				continue;
			}
			throw new NullReferenceException();
		}
		bool flag5 = obj == null;
		actor = (Actor)0;
		if (!flag5)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v149 @ stack_-38_v10+1C]");
			if (obj2 == null)
			{
				ref Actor reference = ref *(Actor*)null;
				return false;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			actor = null;
		}
		throw new NullReferenceException();
	}

	public unsafe static void GetChildrenOfType(int a_actorId, ActorType a_type, ref List<int> a_children)
	{
		//IL_0343: Expected Obj, but got I
		//IL_00b3: Expected Obj, but got I
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Expected Obj, but got Unknown
		//IL_02e5: Expected Obj, but got I4
		//IL_02ff: Expected Obj, but got I4
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		if (!s_instance.m_actors.TryGetValue(a_actorId, out var _))
		{
			return;
		}
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		Dictionary<int, Actor> typeFromHandle;
		while (true)
		{
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v118 @ stack_-28_v4+1C]");
				if (obj2 != null)
				{
					break;
				}
				object obj3 = obj4;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v118 @ stack_-28_v4+18]");
				if ((nint)obj3 >= 0)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v118 @ stack_-28_v4+10]");
				object obj5 = 0;
				object obj6 = obj4 + 1;
				ActorManager s_instance2 = SingletonManager<ActorManager>.s_instance;
				Dictionary<int, Actor> actors = s_instance2.m_actors;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v559 @ rdx_v12+20+v409 @ stack_-20_v3*4]");
				bool flag = actors.TryGetValue(0, out var value2);
				bool flag2 = !flag;
				obj4 = obj6;
				if (flag2)
				{
					continue;
				}
				ActorType actorType = value2.m_actorType;
				bool flag3 = (object)value2.m_actorType == null;
				bool flag4 = (object)a_type == null;
				object obj7 = flag4 & flag3;
				bool flag5 = obj7 == null;
				object obj8 = !flag5;
				if (obj8 == null)
				{
					bool flag6;
					if ((object)a_type != null)
					{
						if ((object)value2.m_actorType != null)
						{
							object obj9 = (object)value2.m_actorType - (object)a_type;
							flag6 = obj9 == null;
						}
						else
						{
							flag6 = ((UnityEngine.Object)a_type).m_CachedPtr == (IntPtr)0;
							typeFromHandle = (Dictionary<int, Actor>)(object)typeof(UnityEngine.Object);
						}
					}
					else
					{
						flag6 = ((UnityEngine.Object)actorType).m_CachedPtr == (IntPtr)0;
						typeFromHandle = (Dictionary<int, Actor>)(object)typeof(UnityEngine.Object);
					}
					bool flag7 = !flag6;
					obj4 = obj6;
					if (flag7)
					{
						continue;
					}
				}
				bool flag8 = ((Dictionary<int, Actor>)(object)a_children).TryGetValue(value2.m_id, out *(Actor*)null);
				obj4 = obj6;
				continue;
			}
			throw new NullReferenceException();
		}
		bool flag9 = obj == null;
		typeFromHandle = (Dictionary<int, Actor>)0;
		if (!flag9)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v118 @ stack_-28_v4+1C]");
			if (obj2 == null)
			{
				return;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			typeFromHandle = null;
		}
		throw new NullReferenceException();
	}

	public static IEnumerable<Actor> GetChildren<T>(int a_actorId) where T : ActorType
	{
		IEnumerable<Actor> result = null;
		_ = 4294967294L;
		int currentManagedThreadId = Environment.CurrentManagedThreadId;
		return result;
	}

	public static void GetChildrenNested(int a_owner, ref List<int> a_list)
	{
		//IL_023e: Expected Obj, but got I
		//IL_00b3: Expected Obj, but got I
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Expected Obj, but got Unknown
		//IL_00f7: Expected Obj, but got I
		//IL_0107: Expected Obj, but got I
		//IL_0168: Expected Obj, but got I
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		if (!s_instance.m_actors.TryGetValue(a_owner, out var _))
		{
			return;
		}
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		while (true)
		{
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v109 @ stack_-28_v4+1C]");
				if (obj2 == null)
				{
					object obj3 = obj4;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v109 @ stack_-28_v4+18]");
					if ((nint)obj3 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v109 @ stack_-28_v4+10]");
						object obj5 = 0;
						obj4++;
						List<int> list = a_list;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v587 @ rcx_v22 (System.Collections.Generic.List`1<System.Int32>)+1C]");
						_ = (nint)0 + (nint)1;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v587 @ rcx_v22 (System.Collections.Generic.List`1<System.Int32>)+10]");
						object obj6 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v587 @ rcx_v22 (System.Collections.Generic.List`1<System.Int32>)+18]");
						object obj7 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v587 @ rcx_v22 (System.Collections.Generic.List`1<System.Int32>)+18]");
						nint num = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v603 @ r8_v14+18]");
						if (num >= 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v491 @ rdx_v12+20+v586 @ rcx_v21*4]");
							list.AddWithResize(0);
						}
						else
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v587 @ rcx_v22 (System.Collections.Generic.List`1<System.Int32>)+18]");
							object obj8 = (nint)0 + (nint)1;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v491 @ rdx_v12+20+v586 @ rcx_v21*4]");
							_ = 0;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v491 @ rdx_v12+20+v586 @ rcx_v21*4]");
						GetChildrenNested(0, ref a_list);
						continue;
					}
					break;
				}
				break;
			}
			throw new NullReferenceException();
		}
		bool flag = obj == null;
		Dictionary<int, Actor> dictionary = (Dictionary<int, Actor>)0;
		if (!flag)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v109 @ stack_-28_v4+1C]");
			if (obj2 == null)
			{
				return;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			dictionary = null;
		}
		throw new NullReferenceException();
	}

	public static void GetActorsWithModule<T>(int a_owner, bool a_checkChildren, ref HashSet<int> a_list) where T : ActorModule
	{
		//IL_0168: Expected Obj, but got I
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r9 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		bool flag = s_instance.m_actors.TryGetValue(a_owner, out var value);
		if (!DisabledActors.CanProcessActions(value.m_id, a_trueIfNoActions: true))
		{
			return;
		}
		T module = value.m_actorType.GetModule<T>();
		HashSet<int> actorType = (HashSet<int>)(object)value.m_actorType;
		if (module != null)
		{
			actorType = a_list;
			bool flag2 = a_list.AddIfNotPresent(a_owner);
		}
		if (!a_checkChildren)
		{
			return;
		}
		object obj = default;
		HashSet<int> hashSet = default;
		object obj3 = default;
		object obj5 = default;
		while (true)
		{
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v141 @ stack_-30_v4+1C]");
				if (hashSet == null)
				{
					object obj2 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v141 @ stack_-30_v4+18]");
					if ((nint)obj2 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v141 @ stack_-30_v4+10]");
						object obj4 = 0;
						obj3 = obj5 + 1;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v728 @ rcx_v24+20+v133 @ stack_-28_v3*4]");
						GetActorsWithModule<T>(0, a_checkChildren: true, ref a_list);
						continue;
					}
					break;
				}
				break;
			}
			throw new NullReferenceException();
		}
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v141 @ stack_-30_v4+1C]");
			if (hashSet == null)
			{
				return;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			actorType = null;
		}
		throw new NullReferenceException();
	}

	public static void RemoveActorsIdsFromListRecursive(int a_owner, ref List<int> a_list)
	{
		//IL_028b: Expected Obj, but got I
		//IL_00b3: Expected Obj, but got I
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Expected Obj, but got Unknown
		//IL_0138: Expected Obj, but got I
		//IL_0193: Expected I4, but got Obj
		//IL_0193: Expected Obj, but got I
		//IL_0193: Expected Obj, but got I
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		if (!s_instance.m_actors.TryGetValue(a_owner, out var _))
		{
			return;
		}
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		int num = default;
		object obj7 = default;
		while (true)
		{
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v118 @ stack_-28_v4+1C]");
				if (obj2 != null)
				{
					break;
				}
				object obj3 = obj4;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v118 @ stack_-28_v4+18]");
				if ((nint)obj3 >= 0)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v118 @ stack_-28_v4+10]");
				object obj5 = 0;
				obj4++;
				List<int> list = a_list;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18017AEC0");
				if (num >= 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v413 @ rbx_v12 (System.Collections.Generic.List`1<System.Int32>)+18]");
					if ((nint)num >= (nint)0)
					{
						System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
						throw new NullReferenceException();
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v413 @ rbx_v12 (System.Collections.Generic.List`1<System.Int32>)+18]");
					object obj6 = -1;
					if (num < (nint)obj6)
					{
						int sourceIndex = num + 1;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v413 @ rbx_v12 (System.Collections.Generic.List`1<System.Int32>)+10]");
						nint num2 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v413 @ rbx_v12 (System.Collections.Generic.List`1<System.Int32>)+10]");
						Array.Copy((Array)num2, sourceIndex, (Array)0, num, (int)obj7);
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v413 @ rbx_v12 (System.Collections.Generic.List`1<System.Int32>)+1C]");
					_ = (nint)0 + (nint)1;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v522 @ rdx_v12+20+v623 @ rcx_v21*4]");
				RemoveActorsIdsFromListRecursive(0, ref a_list);
				continue;
			}
			throw new NullReferenceException();
		}
		bool flag = obj == null;
		Dictionary<int, Actor> dictionary = (Dictionary<int, Actor>)0;
		if (!flag)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v118 @ stack_-28_v4+1C]");
			if (obj2 == null)
			{
				return;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			dictionary = null;
		}
		throw new NullReferenceException();
	}

	public unsafe static bool Is<T>(int a_item, out T a_type) where T : ActorType
	{
		//IL_00ea: Expected I4, but got Obj
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r8 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		if ((object)SingletonManager<ActorManager>.s_instance != null)
		{
			ActorType actorType = SingletonManager<ActorManager>.s_instance.GetActorType(a_item);
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
			object obj = default;
			ref T reference = ref *(T*)obj;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
			T val = a_type;
			if ((object)a_type != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v246 @ rbx_v2 (T)+10]");
				bool flag = (nint)0 == 0;
				return !flag;
			}
			return false;
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public unsafe static bool IsThisOrParent<T>(int a_actorId, out T a_type, out int a_id) where T : ActorType
	{
		ref int reference = ref *(int*)a_actorId;
		if (!Is<T>(a_actorId, out a_type))
		{
			int parentActor = GetParentActor(a_actorId);
			if (parentActor != -1)
			{
				reference = ref *(int*)parentActor;
				return Is<T>(parentActor, out a_type);
			}
			return false;
		}
		return true;
	}

	public unsafe static bool TryGetModule<T>(int a_actorId, out T a_module) where T : ActorModule
	{
		//IL_0161: Expected I4, but got Obj
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r8 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		ref T reference = ref *(T*)null;
		ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
		if ((object)SingletonManager<ActorManager>.s_instance != null && s_instance.m_actors != null)
		{
			if (!s_instance.m_actors.TryGetValue(a_actorId, out var value))
			{
				return false;
			}
			if (value != null && (object)value.m_actorType != null)
			{
				T module = value.m_actorType.GetModule<T>();
				reference = ref *(T*)module;
				bool flag = (nint)a_module < 0;
				bool flag2 = a_module == null;
				bool flag3 = !flag;
				bool flag4 = !flag2;
				return flag4 & flag3;
			}
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}
}
