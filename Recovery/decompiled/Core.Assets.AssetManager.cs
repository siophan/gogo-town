using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Core.Common;
using Core.Debugging;
using Core.Level;
using Core.Managers;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Core.Assets;

public class AssetManager : SingletonManager<AssetManager>
{
	[Serializable]
	public class AssetReferenceAnimationClip : AssetReferenceT<AnimationClip>
	{
		public AssetReferenceAnimationClip(string guid)
			: base(guid)
		{
		}
	}

	[Serializable]
	public class AssetReferenceMaterial : AssetReferenceT<Material>
	{
		public AssetReferenceMaterial(string guid)
			: base(guid)
		{
		}
	}

	private sealed class <DoPreloadInternal>d__6(int <>1__state) : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int <>1__state = <>1__state;

		private object <>2__current;

		public AssetManager <>4__this;

		private string[] <>7__wrap1;

		private int <>7__wrap2;

		private AsyncOperationHandle<IList<ScriptableObjectWithGUID>> <handle>5__4;

		object IEnumerator<object>.Current => <>2__current;

		object IEnumerator.Current => <>2__current;

		void IDisposable.Dispose()
		{
		}

		private unsafe bool MoveNext()
		{
			//IL_0014: Expected I4, but got I8
			//IL_00db: Expected I4, but got I8
			//IL_010e: Expected VT, but got Ref
			//IL_0139: Expected VT, but got I4
			//IL_0169: Expected Obj, but got I
			//IL_0416: Expected Obj, but got I4
			//IL_03f3: Expected Obj, but got Ref
			//IL_00a0: Expected Obj, but got I4
			//IL_021c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0221: Expected VT, but got Unknown
			//IL_022a: Expected Ref, but got VT
			//IL_02fd: Expected I, but got Obj
			//IL_0319: Unknown result type (might be due to invalid IL or missing references)
			//IL_031e: Expected Obj, but got Unknown
			//IL_032b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0330: Expected I8, but got Unknown
			//IL_0372: Expected I8, but got Obj
			AssetManager assetManager = <>4__this;
			Dictionary<object, object>.Enumerator enumerator = default;
			string[] array;
			<DoPreloadInternal>d__6 obj;
			if (<>1__state == 0)
			{
				<>1__state = -1;
				bool flag = (object)<>4__this == null;
				obj = this;
				if (!flag)
				{
					bool flag2 = assetManager.m_scriptableObjects == null;
					obj = this;
					if (!flag2)
					{
						while (enumerator.MoveNext())
						{
						}
						string[] addressableIdsToLoad = assetManager.m_addressableIdsToLoad;
						bool flag3 = assetManager.m_addressableIdsToLoad == null;
						obj = (<DoPreloadInternal>d__6)(&enumerator);
						if (!flag3)
						{
							assetManager.m_loadingCount = addressableIdsToLoad.Length;
							<>7__wrap1 = assetManager.m_addressableIdsToLoad;
							<>7__wrap2 = 0;
							object obj2 = 0;
							array = null;
							goto IL_040c;
						}
					}
				}
			}
			else
			{
				if (<>1__state != 1)
				{
					goto IL_043f;
				}
				<>1__state = -1;
				bool flag4 = (object)<>4__this == null;
				obj = this;
				if (!flag4)
				{
					Dictionary<Type, List<ScriptableObjectWithGUID>> dictionary = default;
					<>4__this.OnLoadComplete((AsyncOperationHandle<IList<ScriptableObjectWithGUID>>)(&dictionary));
					int loadingCount = assetManager.m_loadingCount - 1;
					assetManager.m_loadingCount = loadingCount;
					<handle>5__4 = (AsyncOperationHandle<IList<ScriptableObjectWithGUID>>)0;
					_ = 0;
					int num = <>7__wrap2 + 1;
					<>7__wrap2 = num;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rcx_v1 (Core.Assets.AssetManager+<DoPreloadInternal>d__6)+48]");
					object obj2 = 0;
					array = null;
					goto IL_040c;
				}
			}
			goto IL_0377;
			IL_040c:
			obj = (<DoPreloadInternal>d__6)<>7__wrap2;
			string[] array2 = <>7__wrap1;
			if (<>7__wrap1 != null)
			{
				if (<>7__wrap2 < array2.Length)
				{
					obj = (<DoPreloadInternal>d__6)(object)<>7__wrap1;
					int num2 = <>7__wrap2;
					if (<>7__wrap2 < (nint)obj.<>2__current)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180FFCB70");
						AsyncOperationHandle<IList<ScriptableObjectWithGUID>> asyncOperationHandle = default;
						<handle>5__4 = asyncOperationHandle;
						if (assetManager.SynchronousLoads)
						{
							AsyncOperationHandle<object> asyncOperationHandle2 = (AsyncOperationHandle<object>)(this + 56);
							object obj3 = ((AsyncOperationHandle<object>*)asyncOperationHandle2)->WaitForCompletion();
						}
						AsyncOperationHandle<IList<ScriptableObjectWithGUID>> asyncOperationHandle3 = default;
						object obj4 = asyncOperationHandle3;
						<>2__current = obj4;
						<>1__state = 1;
						return true;
					}
					throw new IndexOutOfRangeException();
				}
				<>7__wrap1 = array;
				if (assetManager.m_scriptableObjects != null)
				{
					while (enumerator.MoveNext())
					{
					}
					Stopwatch stopwatch = new Stopwatch();
					bool flag5 = stopwatch == null;
					obj = (<DoPreloadInternal>d__6)(object)typeof(Stopwatch);
					if (!flag5)
					{
						if (!stopwatch.is_running)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805245C0");
							long started = default;
							stopwatch.started = started;
							stopwatch.is_running = true;
							obj = (<DoPreloadInternal>d__6)(object)typeof(Stopwatch);
						}
						if ((object)<>4__this != null)
						{
							<>4__this.Sort();
							if (stopwatch.is_running)
							{
								nint num3 = (nint)typeof(Stopwatch);
								Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805245C0");
								object obj6 = default;
								object obj5 = obj6 - stopwatch.started;
								long elapsed = obj5 + stopwatch.elapsed;
								stopwatch.elapsed = elapsed;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v287 @ rcx_v15 (Il2CppClass<System.Diagnostics.Stopwatch>)+E4]");
								if ((nint)0 < (nint)0)
								{
									stopwatch.elapsed = (long)array;
								}
								stopwatch.is_running = false;
							}
							goto IL_043f;
						}
					}
				}
			}
			goto IL_0377;
			IL_0377:
			throw new NullReferenceException();
			IL_043f:
			return false;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		void IEnumerator.Reset()
		{
			NotSupportedException ex = new NotSupportedException();
			throw ex;
		}
	}

	public bool SynchronousLoads;

	private int m_loadingCount;

	private string[] m_addressableIdsToLoad;

	private readonly Dictionary<Type, List<ScriptableObjectWithGUID>> m_scriptableObjects;

	private readonly Dictionary<UID, ScriptableObjectWithGUID> m_uidToSO;

	private readonly Dictionary<int, ScriptableObjectWithGUID> m_indexToSO;

	private readonly Dictionary<ScriptableObjectWithGUID, int> m_soToIndex;

	private readonly Dictionary<int, LevelData> m_indexToLevelSO;

	private readonly Dictionary<LevelData, int> m_levelSoToIndex;

	public bool IsDone => m_loadingCount == 0;

	public override void OnGameExitInternal()
	{
	}

	public IEnumerator DoSynchronousPreload()
	{
		//IL_0039: Expected I, but got Obj
		//IL_0055: Expected Obj, but got I
		//IL_0065: Expected Obj, but got I
		string[] addressableIdsToLoad = m_addressableIdsToLoad;
		SynchronousLoads = true;
		if (m_addressableIdsToLoad != null)
		{
			nint num = (nint)this;
			m_loadingCount = addressableIdsToLoad.Length;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rdx_v1 (Il2CppClass<Core.Assets.AssetManager>)+288]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ rdx_v1 (Il2CppClass<Core.Assets.AssetManager>)+290]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v14 @ rax_v4 (should have been resolved before IL gen)");
		}
		return (IEnumerator)new NullReferenceException();
	}

	protected override IEnumerator DoPreloadInternal()
	{
		<DoPreloadInternal>d__6 obj = null;
		obj.<>1__state = 0;
		obj.<>4__this = this;
		return obj;
	}

	private unsafe void Sort()
	{
		//IL_0310: Expected Obj, but got Ref
		//IL_01d5: Expected I, but got Obj
		//IL_01e3: Expected I, but got Obj
		//IL_01f3: Expected Obj, but got I
		//IL_023e: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
		if (m_uidToSO != null)
		{
			Dictionary<UID, ScriptableObjectWithGUID>.ValueCollection values = m_uidToSO.Values;
			List<object> list = default;
			if (list != null)
			{
				list.InsertRange(list._size, values);
				Comparison<ScriptableObjectWithGUID> comparison = SortSOList;
				if (list != null)
				{
					list.Sort((Comparison<object>)comparison);
					int num = 0;
					Comparison<object> comparison2 = (Comparison<object>)comparison;
					object obj3 = default;
					while (list != null)
					{
						if (num < list._size)
						{
							if (num < list._size)
							{
								object[] items = list._items;
								object obj = items[num];
								bool flag = ((Dictionary<int, object>)(object)m_indexToSO).TryInsert(num, items[num], System.Collections.Generic.InsertionBehavior.OverwriteExisting);
								bool flag2 = ((Dictionary<object, int>)(object)m_soToIndex).TryInsert(items[num], num, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
								bool flag3 = items[num] == null;
								comparison2 = (Comparison<object>)items[num];
								if (!flag3)
								{
									nint num2 = (nint)obj;
									nint num3 = (nint)typeof(LevelData);
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v563 @ rdx_v25 (Il2CppClass<Core.Level.LevelData>)+130]");
									List<object> list2 = (List<object>)0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v565 @ r8_v21 (Il2CppClass<System.Object>)+130]");
									nint num4 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v563 @ rdx_v25 (Il2CppClass<Core.Level.LevelData>)+130]");
									bool flag4 = num4 < 0;
									comparison2 = (Comparison<object>)(object)typeof(LevelData);
									if (!flag4)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v565 @ r8_v21 (Il2CppClass<System.Object>)+C8]");
										object obj2 = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v567 @ rax_v51+FFFFFFF8+v610 @ rax_v50 (System.Collections.Generic.List`1<System.Object>)*8]");
										bool flag5 = 0 != (nint)typeof(LevelData);
										comparison2 = (Comparison<object>)(object)typeof(LevelData);
										if (!flag5)
										{
											Dictionary<int, LevelData> indexToLevelSO = m_indexToLevelSO;
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v340 @ rdi_v17 (System.Object)+30]");
											bool flag6 = ((Dictionary<int, object>)(object)indexToLevelSO).TryInsert(0, items[num], System.Collections.Generic.InsertionBehavior.OverwriteExisting);
											Dictionary<LevelData, int> levelSoToIndex = m_levelSoToIndex;
											object key = items[num];
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v340 @ rdi_v17 (System.Object)+30]");
											bool flag7 = ((Dictionary<object, int>)(object)levelSoToIndex).TryInsert(key, 0, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
											comparison2 = (Comparison<object>)items[num];
										}
									}
								}
								num++;
								continue;
							}
							System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
							Dictionary<UID, ScriptableObjectWithGUID> dictionary = null;
							break;
						}
						((List<ScriptableObjectWithGUID>)(&obj3)).Sort(comparison2);
						return;
					}
					throw new NullReferenceException();
				}
				throw new NullReferenceException();
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	public static int SortSOList(ScriptableObjectWithGUID a, ScriptableObjectWithGUID b)
	{
		//IL_0227: Expected I4, but got Obj
		//IL_0219: Expected I4, but got I8
		//IL_0178: Expected Obj, but got I
		//IL_0195: Expected Obj, but got I
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Expected Obj, but got Unknown
		UID gUID = a.GUID;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v60 @ rax_v7 (Core.Utils.UID)+18]");
		if ((nint)0 > (nint)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v60 @ rax_v7 (Core.Utils.UID)+18]");
			if ((nint)0 > (nint)1)
			{
				UID gUID2 = b.GUID;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rax_v8 (Core.Utils.UID)+18]");
				if ((nint)0 > (nint)0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rax_v8 (Core.Utils.UID)+18]");
					if ((nint)0 > (nint)1)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v60 @ rax_v7 (Core.Utils.UID)+20]");
						nint num = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rax_v8 (Core.Utils.UID)+20]");
						if (num >= 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v60 @ rax_v7 (Core.Utils.UID)+20]");
							nint num2 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rax_v8 (Core.Utils.UID)+20]");
							if (num2 > 0)
							{
								return 1;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v60 @ rax_v7 (Core.Utils.UID)+28]");
							nint num3 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rax_v8 (Core.Utils.UID)+28]");
							if (num3 >= 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v60 @ rax_v7 (Core.Utils.UID)+28]");
								nint num4 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rax_v8 (Core.Utils.UID)+28]");
								object obj = num4 - 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v60 @ rax_v7 (Core.Utils.UID)+28]");
								nint num5 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rax_v8 (Core.Utils.UID)+28]");
								object obj2 = num5 ^ 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v60 @ rax_v7 (Core.Utils.UID)+28]");
								object obj3 = 0 ^ obj;
								object obj4 = obj2 & obj3;
								bool flag = (nint)obj4 < 0;
								bool flag2 = (nint)obj < 0;
								bool flag3 = obj == null;
								bool flag4 = flag2 == flag;
								bool flag5 = !flag3;
								return (flag5 & flag4) ? 1 : 0;
							}
						}
						return -1;
					}
				}
			}
		}
		IndexOutOfRangeException ex = new IndexOutOfRangeException();
		return (int)ex;
	}

	public T GetSOByNetworkIndex<T>(int a_index, T a_defaultValue) where T : ScriptableObjectWithGUID
	{
		//IL_009f: Expected Obj, but got I
		//IL_027d: Expected Obj, but got I
		//IL_029b: Expected Obj, but got I
		//IL_02ad: Expected VT, but got I4
		//IL_00ac: Expected I, but got Obj
		//IL_00b7: Expected Obj, but got I
		//IL_00e7: Expected Obj, but got I
		//IL_011a: Expected Obj, but got I
		//IL_0134: Expected Obj, but got I4
		//IL_01c4: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r9 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		ScriptableObjectWithGUID value;
		ScriptableObjectWithGUID result;
		if (a_index != -1)
		{
			if (m_indexToSO == null)
			{
				return (T)(object)new NullReferenceException();
			}
			if (m_indexToSO.TryGetValue(a_index, out value))
			{
				Type type = (Type)0;
				if ((object)value != null)
				{
					nint num = (nint)value;
					bool flag = RuntimeTypeHandle.type_is_assignable_from((Type)0, (Type)(object)value);
					result = value;
					if (flag)
					{
						goto IL_0253;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v176 @ r14_v6 (Il2CppClass<Core.Common.ScriptableObjectWithGUID>)+136]");
					object obj = (nint)0 & (nint)0x10;
					if (obj != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v180 @ rbx_v6 (System.Type)+118]");
						object obj2 = (nint)0 & (nint)0x20;
						bool flag2 = obj2 == null;
						object obj3 = !flag2;
						if (obj3 == null)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v180 @ rbx_v6 (System.Type)+2A]");
							if ((nint)0 != 19)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v180 @ rbx_v6 (System.Type)+2A]");
								if ((nint)0 != 30)
								{
									goto IL_021c;
								}
							}
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v180 @ rbx_v6 (System.Type)+70]");
						if ((nint)0 != 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v180 @ rbx_v6 (System.Type)+70]");
							object obj4 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v380 @ rax_v24+28]");
							if ((nint)0 != 0)
							{
								ScriptableObjectWithGUID scriptableObjectWithGUID = value;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v380 @ rax_v24+28]");
								bool flag3 = ((Dictionary<int, ScriptableObjectWithGUID>)(object)scriptableObjectWithGUID).TryGetValue(0, out value);
								result = value;
								if (flag3)
								{
									goto IL_0253;
								}
							}
						}
						goto IL_021c;
					}
				}
				goto IL_026d;
			}
		}
		return a_defaultValue;
		IL_026d:
		bool flag4 = ((Dictionary<int, ScriptableObjectWithGUID>)0).TryGetValue(1, out value);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25150]");
		bool flag5 = ((Dictionary<int, ScriptableObjectWithGUID>)0).TryGetValue(1, out value);
		Type typeFromHandle = Type.GetTypeFromHandle((RuntimeTypeHandle)flag4);
		string message = $"Attemping to cast {value} as {typeFromHandle}";
		Exception ex = new Exception(message);
		throw ex;
		IL_0253:
		return (T)result;
		IL_021c:
		nint num2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25080]");
		bool flag6 = num2 != 0;
		ScriptableObjectWithGUID scriptableObjectWithGUID2 = null;
		if (!flag6)
		{
			scriptableObjectWithGUID2 = value;
		}
		bool flag7 = (object)scriptableObjectWithGUID2 == null;
		result = scriptableObjectWithGUID2;
		if (!flag7)
		{
			goto IL_0253;
		}
		goto IL_026d;
	}

	public LevelData GetLevelSOByLevelIndex(int a_index, LevelData a_defaultValue = null)
	{
		//IL_0174: Expected I, but got Obj
		//IL_0048: Expected Obj, but got I
		//IL_0051: Expected Obj, but got I4
		//IL_00f6: Expected Obj, but got I
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Expected Obj, but got Unknown
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Expected Obj, but got Unknown
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Expected Obj, but got Unknown
		if (a_index > 0)
		{
			Dictionary<int, LevelData> indexToLevelSO = m_indexToLevelSO;
			if (m_indexToLevelSO == null)
			{
				ArgumentNullException ex = new ArgumentNullException("dictionary");
				throw ex;
			}
			nint num = (nint)indexToLevelSO;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ r9_v1 (Il2CppClass<System.Collections.Generic.Dictionary`2<System.Int32, Core.Level.LevelData>>)+12E]");
			if ((nint)0 >= (nint)0)
			{
				goto IL_0088;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ r9_v1 (Il2CppClass<System.Collections.Generic.Dictionary`2<System.Int32, Core.Level.LevelData>>)+B0]");
			object obj = 0;
			object obj2 = 0;
			while (true)
			{
				object obj3 = obj2 + obj2;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v177 @ r8_v6+v182 @ rax_v18*8]");
				if ((nint)0 == 0)
				{
					break;
				}
				obj2++;
				object obj4 = obj2;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ r9_v1 (Il2CppClass<System.Collections.Generic.Dictionary`2<System.Int32, Core.Level.LevelData>>)+12E]");
				if ((nint)obj4 < 0)
				{
					continue;
				}
				goto IL_0088;
			}
			object obj5 = obj2 + obj2;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v177 @ r8_v6+8+v239 @ rcx_v14*8]");
			object obj6 = (nint)0 + (nint)1;
			object obj7 = obj6 << 4;
			object obj8 = obj7 + 312;
			object obj9 = obj8 + num;
			goto IL_0097;
		}
		return a_defaultValue;
		IL_0088:
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B7C00");
		goto IL_0097;
		IL_0097:
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v236 @ rax_v11] (should have been resolved before IL gen)");
		object obj10 = default;
		bool flag = obj10 == null;
		LevelData result = a_defaultValue;
		if (!flag)
		{
			LevelData levelData = default;
			result = levelData;
		}
		return result;
	}

	public int GetNetworkIndexForLevelSO<T>(T a_so) where T : LevelData
	{
		//IL_0107: Expected I4, but got I8
		//IL_015a: Expected I4, but got Obj
		//IL_00a2: Expected Obj, but got I
		//IL_00d5: Expected Obj, but got I4
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Expected Obj, but got Unknown
		if ((object)a_so != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_so @ rdx (T)+10]");
			if ((nint)0 != 0)
			{
				Dictionary<LevelData, int> levelSoToIndex = m_levelSoToIndex;
				if (m_levelSoToIndex != null)
				{
					int num = m_levelSoToIndex.FindEntry((LevelData)a_so);
					if (num < 0)
					{
						string message = $"Unable to find index for {a_so}";
						Exception ex = new Exception(message);
						throw ex;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v205 @ rbx_v3 (System.Collections.Generic.Dictionary`2<Core.Level.LevelData, System.Int32>)+18]");
					object obj = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v205 @ rbx_v3 (System.Collections.Generic.Dictionary`2<Core.Level.LevelData, System.Int32>)+18]");
					if ((nint)0 != 0)
					{
						object obj2 = num + 2;
						object obj3 = obj2 * 2;
						object obj4 = obj2 + obj3;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ rcx_v18+v271 @ rax_v23*8]");
						return 0;
					}
				}
				NullReferenceException ex2 = new NullReferenceException();
				return (int)ex2;
			}
		}
		return -1;
	}

	public int GetNetworkIndexForSO<T>(T a_so) where T : ScriptableObjectWithGUID
	{
		//IL_0107: Expected I4, but got I8
		//IL_015a: Expected I4, but got Obj
		//IL_00a2: Expected Obj, but got I
		//IL_00d5: Expected Obj, but got I4
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Expected Obj, but got Unknown
		if ((object)a_so != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_so @ rdx (T)+10]");
			if ((nint)0 != 0)
			{
				Dictionary<ScriptableObjectWithGUID, int> soToIndex = m_soToIndex;
				if (m_soToIndex != null)
				{
					int num = m_soToIndex.FindEntry((ScriptableObjectWithGUID)a_so);
					if (num < 0)
					{
						string message = $"Unable to find index for {a_so}";
						Exception ex = new Exception(message);
						throw ex;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v205 @ rbx_v3 (System.Collections.Generic.Dictionary`2<Core.Common.ScriptableObjectWithGUID, System.Int32>)+18]");
					object obj = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v205 @ rbx_v3 (System.Collections.Generic.Dictionary`2<Core.Common.ScriptableObjectWithGUID, System.Int32>)+18]");
					if ((nint)0 != 0)
					{
						object obj2 = num + 2;
						object obj3 = obj2 * 2;
						object obj4 = obj2 + obj3;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ rcx_v18+v271 @ rax_v23*8]");
						return 0;
					}
				}
				NullReferenceException ex2 = new NullReferenceException();
				return (int)ex2;
			}
		}
		return -1;
	}

	private unsafe void OnLoadComplete(AsyncOperationHandle<IList<ScriptableObjectWithGUID>> a_obj)
	{
		//IL_048d: Expected Ref, but got VT
		//IL_0019: Expected VT, but got Obj
		//IL_0025: Expected Obj, but got Ref
		//IL_0043: Expected VT, but got Obj
		//IL_041d: Expected VT, but got Obj
		//IL_011a: Expected Obj, but got I4
		//IL_0528: Expected Obj, but got I
		//IL_0549: Expected Obj, but got Ref
		//IL_00c3: Expected Obj, but got I
		//IL_03cc: Expected Obj, but got I
		//IL_03d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03da: Expected Obj, but got Unknown
		//IL_013f: Invalid comparison between VT and I4
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Expected Obj, but got Unknown
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Expected Obj, but got Unknown
		IList<ScriptableObjectWithGUID> result = ((AsyncOperationHandle<IList<ScriptableObjectWithGUID>>*)a_obj)->Result;
		bool flag = ((Dictionary<UID, ScriptableObjectWithGUID>)null).TryGetValue((UID)typeof(IEnumerable<ScriptableObjectWithGUID>), out *(ScriptableObjectWithGUID*)result);
		ref ScriptableObjectWithGUID reference = default;
		object obj = (object)(&(ref reference));
		Dictionary<UID, object> dictionary = null;
		object obj10 = default;
		ScriptableObjectWithGUID scriptableObjectWithGUID2 = default;
		Type key = default;
		while (true)
		{
			object obj9;
			object obj2;
			if (System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference) != null)
			{
				if (((Dictionary<UID, ScriptableObjectWithGUID>)null).TryGetValue((UID)typeof(IEnumerator), out reference))
				{
					bool flag2 = System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference) == null;
					dictionary = null;
					if (!flag2)
					{
						ScriptableObjectWithGUID scriptableObjectWithGUID = reference;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v146 @ r10_v5 (Core.Common.ScriptableObjectWithGUID)+12E]");
						if ((nint)0 >= (nint)0)
						{
							goto IL_00ff;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v146 @ r10_v5 (Core.Common.ScriptableObjectWithGUID)+B0]");
						obj2 = 0;
						object obj3 = null;
						while (true)
						{
							object obj4 = obj3 + obj3;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v438 @ r8_v9+v369 @ rcx_v42*8]");
							if (0 == (nint)typeof(IEnumerator<ScriptableObjectWithGUID>))
							{
								break;
							}
							obj3++;
							object obj5 = obj3;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v146 @ r10_v5 (Core.Common.ScriptableObjectWithGUID)+12E]");
							if ((nint)obj5 < 0)
							{
								continue;
							}
							goto IL_00ff;
						}
						object obj6 = obj3 + obj3;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v438 @ r8_v9+8+v432 @ rcx_v44*8]");
						object obj7 = (nint)0 << 4;
						object obj8 = obj7 + 312;
						obj9 = obj8 + (object)scriptableObjectWithGUID;
						goto IL_0518;
					}
					throw new NullReferenceException();
				}
				if (obj != null)
				{
					bool flag3 = ((Dictionary<UID, ScriptableObjectWithGUID>)null).TryGetValue((UID)typeof(IDisposable), out *(ScriptableObjectWithGUID*)obj);
				}
				return;
			}
			throw new NullReferenceException();
			IL_00ff:
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B7C00");
			obj9 = obj10;
			obj2 = 0;
			goto IL_0518;
			IL_01e6:
			object obj11 = scriptableObjectWithGUID2 + 32;
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
			bool flag4 = m_scriptableObjects == null;
			dictionary = (Dictionary<UID, object>)(object)m_scriptableObjects;
			if (!flag4)
			{
				if (!m_scriptableObjects.TryGetValue(key, out var _))
				{
					List<ScriptableObjectWithGUID> value2 = new List<ScriptableObjectWithGUID>();
					bool flag5 = ((Dictionary<object, object>)(object)m_scriptableObjects).TryInsert((object)key, (object)value2, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
				}
				scriptableObjectWithGUID2.UpdateName();
				bool flag6 = m_scriptableObjects == null;
				dictionary = (Dictionary<UID, object>)(object)m_scriptableObjects;
				if (!flag6)
				{
					object obj12 = ((Dictionary<object, object>)(object)m_scriptableObjects).get_Item((object)key);
					bool flag7 = obj12 == null;
					dictionary = (Dictionary<UID, object>)(object)m_scriptableObjects;
					if (!flag7)
					{
						List<ScriptableObjectWithGUID> list = ((Dictionary<Type, List<ScriptableObjectWithGUID>>)obj12).get_Item((Type)(object)scriptableObjectWithGUID2);
						dictionary = (Dictionary<UID, object>)(object)m_uidToSO;
						if (m_uidToSO != null)
						{
							if (!((Dictionary<UID, object>)(object)m_uidToSO).TryGetValue(scriptableObjectWithGUID2.GUID, out object _))
							{
								bool flag8 = m_uidToSO == null;
								dictionary = (Dictionary<UID, object>)(object)m_uidToSO;
								if (flag8)
								{
									break;
								}
								bool flag9 = ((Dictionary<UID, object>)(object)m_uidToSO).TryInsert(scriptableObjectWithGUID2.GUID, (object)scriptableObjectWithGUID2, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
								dictionary = (Dictionary<UID, object>)(object)m_uidToSO;
							}
							continue;
						}
						throw new NullReferenceException();
					}
					throw new NullReferenceException();
				}
				throw new NullReferenceException();
			}
			throw new NullReferenceException();
			IL_0518:
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v437 @ rdx_v11+8]");
			object obj13 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v437 @ rdx_v11] (should have been resolved before IL gen)");
			bool flag10 = (object)scriptableObjectWithGUID2 == null;
			dictionary = (Dictionary<UID, object>)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference);
			if (!flag10)
			{
				UID gUID = scriptableObjectWithGUID2.GUID;
				if (scriptableObjectWithGUID2.GUID != (UID)(object)0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v506 @ rax_v22 (Core.Utils.UID)+18]");
					if ((nint)0 == 2)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v506 @ rax_v22 (Core.Utils.UID)+20]");
						if ((nint)0 != 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v506 @ rax_v22 (Core.Utils.UID)+28]");
							if ((nint)0 > (nint)0)
							{
								goto IL_01e6;
							}
						}
					}
				}
				string text = scriptableObjectWithGUID2.m_threadSafeName + " has an invalid guid";
				Log.Error(LogFilters.Assets, text);
				obj13 = text;
				goto IL_01e6;
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	public T GetFirstAssetOfType<T>() where T : ScriptableObjectWithGUID
	{
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Expected Obj, but got Unknown
		//IL_011f: Expected Obj, but got I
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Expected Obj, but got Unknown
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ rdx (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
		object obj2 = default;
		object obj = obj2 + 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
		object obj4 = default;
		object obj3 = obj4;
		Dictionary<Type, List<ScriptableObjectWithGUID>>.KeyCollection keys = m_scriptableObjects.Keys;
		if (keys._dictionary != null)
		{
			object obj5 = default;
			object obj6 = default;
			object obj8 = default;
			Dictionary<Type, List<ScriptableObjectWithGUID>> dictionary = default;
			while (obj5 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v189 @ stack_-28_v11+2C]");
				if (obj6 == null)
				{
					object obj7 = obj8;
					bool flag;
					do
					{
						object obj9 = obj7;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v189 @ stack_-28_v11+20]");
						if ((nint)obj9 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v189 @ stack_-28_v11+18]");
							object obj10 = 0;
							obj8 = obj7 + 1;
							object obj11 = obj7 * 2;
							object obj12 = obj7 + obj11;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v208 @ r9_v14+20+v732 @ rcx_v20*8]");
							flag = (nint)0 < (nint)0;
							obj7 = obj8;
							continue;
						}
						return null;
					}
					while (flag);
					if (dictionary != obj3)
					{
						ICollection collection = ((Dictionary<TKey, TValue>)(object)dictionary).System.Collections.IDictionary.Keys;
						if (collection == null)
						{
							continue;
						}
					}
					object obj13 = ((Dictionary<object, object>)(object)m_scriptableObjects).get_Item((object)dictionary);
					ScriptableObjectWithGUID scriptableObjectWithGUID = ((List<ScriptableObjectWithGUID>)obj13).get_Item(0);
					return (T)((List<ScriptableObjectWithGUID>)(object)scriptableObjectWithGUID).get_Item(0);
				}
				System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
				Dictionary<Type, List<ScriptableObjectWithGUID>> dictionary2 = null;
				break;
			}
			throw new NullReferenceException();
		}
		return (T)(object)new NullReferenceException();
	}

	public unsafe List<T> GetAssetsOfType<T>() where T : ScriptableObjectWithGUID
	{
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Expected Obj, but got Unknown
		//IL_0145: Expected Obj, but got I
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Expected Obj, but got Unknown
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Expected Obj, but got Unknown
		//IL_01d7: Expected Obj, but got I
		//IL_0323: Expected Obj, but got Ref
		//IL_027a: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ rdx (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		List<T> list = new List<T>();
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
		object obj2 = default;
		object obj = obj2 + 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
		bool flag = false;
		bool flag3 = default;
		bool flag2 = flag3;
		Dictionary<Type, List<ScriptableObjectWithGUID>> scriptableObjects = m_scriptableObjects;
		Dictionary<Type, List<ScriptableObjectWithGUID>>.KeyCollection keys = m_scriptableObjects.Keys;
		if (keys._dictionary == null)
		{
			return (List<T>)(object)new NullReferenceException();
		}
		object obj3 = default;
		object obj4 = default;
		object obj6 = default;
		Dictionary<Type, List<ScriptableObjectWithGUID>> dictionary = default;
		List<ScriptableObjectWithGUID>.Enumerator enumerator = default;
		while (true)
		{
			if (obj3 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v255 @ stack_-B0_v12+2C]");
				if (obj4 == null)
				{
					object obj5 = obj6;
					object obj9;
					bool flag4;
					do
					{
						object obj7 = obj5;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v255 @ stack_-B0_v12+20]");
						if ((nint)obj7 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v255 @ stack_-B0_v12+18]");
							object obj8 = 0;
							obj9 = obj5 + 1;
							object obj10 = obj5;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v272 @ r9_v14+18]");
							if ((nint)obj10 < 0)
							{
								object obj11 = obj5 * 2;
								scriptableObjects = (Dictionary<Type, List<ScriptableObjectWithGUID>>)(object)(obj5 + obj11);
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v272 @ r9_v14+20+v471 @ rcx_v9 (System.Collections.Generic.Dictionary`2<System.Type, System.Collections.Generic.List`1<Core.Common.ScriptableObjectWithGUID>>)*8]");
								flag4 = (nint)0 < (nint)0;
								obj5 = obj9;
								continue;
							}
							throw new IndexOutOfRangeException();
						}
						return list;
					}
					while (flag4);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25150]");
					scriptableObjects = (Dictionary<Type, List<ScriptableObjectWithGUID>>)0;
					if ((nint)dictionary != (flag2 ? 1 : 0))
					{
						if (dictionary == null)
						{
							break;
						}
						ICollection collection = ((Dictionary<TKey, TValue>)(object)dictionary).System.Collections.IDictionary.Keys;
						bool flag5 = collection == null;
						obj6 = obj9;
						scriptableObjects = dictionary;
						if (flag5)
						{
							continue;
						}
					}
					object obj12 = ((Dictionary<object, object>)(object)m_scriptableObjects).get_Item((object)dictionary);
					while (enumerator.MoveNext())
					{
						List<ScriptableObjectWithGUID> list2 = ((Dictionary<Type, List<ScriptableObjectWithGUID>>)null).get_Item((Type)0);
						bool flag7;
						if (list2 != null)
						{
							bool flag6 = list2._items == null;
							flag7 = !flag6;
							scriptableObjects = (Dictionary<Type, List<ScriptableObjectWithGUID>>)(object)typeof(UnityEngine.Object);
						}
						else
						{
							flag7 = flag;
							scriptableObjects = (Dictionary<Type, List<ScriptableObjectWithGUID>>)(object)typeof(UnityEngine.Object);
						}
						if (flag7)
						{
							if (list == null)
							{
								throw new NullReferenceException();
							}
							List<ScriptableObjectWithGUID> list3 = ((Dictionary<Type, List<ScriptableObjectWithGUID>>)(object)list).get_Item((Type)(object)list2);
						}
					}
					obj6 = obj9;
					scriptableObjects = (Dictionary<Type, List<ScriptableObjectWithGUID>>)(&enumerator);
					continue;
				}
				System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
				scriptableObjects = null;
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	public unsafe HashSet<T> GetAssetsWithInterface<T>()
	{
		//IL_00f6: Expected Obj, but got I
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Expected Obj, but got Unknown
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Expected Obj, but got Unknown
		//IL_0218: Expected Obj, but got Ref
		//IL_01a3: Expected Obj, but got I
		//IL_01d2: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ rdx (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		HashSet<object> hashSet = new HashSet<object>();
		Dictionary<Type, List<ScriptableObjectWithGUID>> scriptableObjects = m_scriptableObjects;
		Dictionary<Type, List<ScriptableObjectWithGUID>>.KeyCollection keys = m_scriptableObjects.Keys;
		if (keys._dictionary != null)
		{
			object obj = default;
			object obj2 = default;
			object obj4 = default;
			object key = default;
			List<ScriptableObjectWithGUID>.Enumerator enumerator = default;
			while (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v179 @ stack_-90_v11+2C]");
				if (obj2 == null)
				{
					object obj3 = obj4;
					bool flag;
					do
					{
						object obj5 = obj3;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v179 @ stack_-90_v11+20]");
						if ((nint)obj5 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v179 @ stack_-90_v11+18]");
							object obj6 = 0;
							obj4 = obj3 + 1;
							object obj7 = obj3;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v200 @ r9_v13+18]");
							if ((nint)obj7 < 0)
							{
								object obj8 = obj3 * 2;
								scriptableObjects = (Dictionary<Type, List<ScriptableObjectWithGUID>>)(object)(obj3 + obj8);
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v200 @ r9_v13+20+v294 @ rcx_v6 (System.Collections.Generic.Dictionary`2<System.Type, System.Collections.Generic.List`1<Core.Common.ScriptableObjectWithGUID>>)*8]");
								flag = (nint)0 < (nint)0;
								obj3 = obj4;
								continue;
							}
							throw new IndexOutOfRangeException();
						}
						return (HashSet<T>)(object)hashSet;
					}
					while (flag);
					object obj9 = ((Dictionary<object, object>)(object)m_scriptableObjects).get_Item(key);
					while (enumerator.MoveNext())
					{
						List<ScriptableObjectWithGUID> list = ((Dictionary<Type, List<ScriptableObjectWithGUID>>)null).get_Item((Type)0);
						if (list != null)
						{
							object value = ((Dictionary<Type, List<ScriptableObjectWithGUID>>)null).get_Item((Type)0);
							bool flag2 = hashSet == null;
							scriptableObjects = null;
							if (flag2)
							{
								throw new NullReferenceException();
							}
							bool flag3 = hashSet.AddIfNotPresent(value);
						}
					}
					scriptableObjects = (Dictionary<Type, List<ScriptableObjectWithGUID>>)(&enumerator);
					continue;
				}
				System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
				scriptableObjects = null;
				break;
			}
			throw new NullReferenceException();
		}
		return (HashSet<T>)(object)new NullReferenceException();
	}

	public unsafe void GetAssetsOfType<T>(ref List<T> a_outList) where T : ScriptableObjectWithGUID
	{
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Expected Obj, but got Unknown
		//IL_010f: Expected Obj, but got I
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Expected Obj, but got Unknown
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Expected Obj, but got Unknown
		//IL_017a: Expected Obj, but got I
		//IL_02b5: Expected Obj, but got Ref
		//IL_021d: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r8 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
		object obj2 = default;
		object obj = obj2 + 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
		bool flag = false;
		bool flag3 = default;
		bool flag2 = flag3;
		Dictionary<Type, List<ScriptableObjectWithGUID>> scriptableObjects = m_scriptableObjects;
		Dictionary<Type, List<ScriptableObjectWithGUID>>.KeyCollection keys = m_scriptableObjects.Keys;
		object obj3 = default;
		object obj4 = default;
		object obj6 = default;
		Dictionary<Type, List<ScriptableObjectWithGUID>> dictionary2 = default;
		List<ScriptableObjectWithGUID>.Enumerator enumerator = default;
		while (true)
		{
			if (obj3 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v310 @ stack_-B0_v4+2C]");
				if (obj4 == null)
				{
					object obj5 = obj6;
					object obj9;
					bool flag4;
					do
					{
						object obj7 = obj5;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v310 @ stack_-B0_v4+20]");
						if ((nint)obj7 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v310 @ stack_-B0_v4+18]");
							object obj8 = 0;
							obj9 = obj5 + 1;
							object obj10 = obj5 * 2;
							scriptableObjects = (Dictionary<Type, List<ScriptableObjectWithGUID>>)(object)(obj5 + obj10);
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v506 @ r9_v9+20+v342 @ rcx_v13 (System.Collections.Generic.Dictionary`2<System.Type, System.Collections.Generic.List`1<Core.Common.ScriptableObjectWithGUID>>)*8]");
							flag4 = (nint)0 < (nint)0;
							obj5 = obj9;
							continue;
						}
						return;
					}
					while (flag4);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25150]");
					Dictionary<Type, List<ScriptableObjectWithGUID>> dictionary = (Dictionary<Type, List<ScriptableObjectWithGUID>>)0;
					if ((nint)dictionary2 != (flag2 ? 1 : 0))
					{
						if (dictionary2 == null)
						{
							break;
						}
						ICollection collection = ((Dictionary<TKey, TValue>)(object)dictionary2).System.Collections.IDictionary.Keys;
						bool flag5 = collection == null;
						obj6 = obj9;
						scriptableObjects = dictionary2;
						if (flag5)
						{
							continue;
						}
					}
					object obj11 = ((Dictionary<object, object>)(object)m_scriptableObjects).get_Item((object)dictionary2);
					while (enumerator.MoveNext())
					{
						List<ScriptableObjectWithGUID> list = ((Dictionary<Type, List<ScriptableObjectWithGUID>>)null).get_Item((Type)0);
						bool flag7;
						if (list != null)
						{
							bool flag6 = list._items == null;
							flag7 = !flag6;
						}
						else
						{
							flag7 = flag;
						}
						if (flag7)
						{
							dictionary = (Dictionary<Type, List<ScriptableObjectWithGUID>>)(object)a_outList;
							if (a_outList == null)
							{
								throw new NullReferenceException();
							}
							List<ScriptableObjectWithGUID> list2 = ((Dictionary<Type, List<ScriptableObjectWithGUID>>)(object)a_outList).get_Item((Type)(object)list);
						}
					}
					obj6 = obj9;
					scriptableObjects = (Dictionary<Type, List<ScriptableObjectWithGUID>>)(&enumerator);
					continue;
				}
				System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
				scriptableObjects = null;
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	public unsafe T GetAssetWithName<T>(string a_name, bool a_ignoreCase = false) where T : ScriptableObjectWithGUID
	{
		//IL_02fc: Expected Obj, but got I
		//IL_0178: Expected Obj, but got Ref
		bool flag = !a_ignoreCase;
		string text = a_name;
		if (!flag)
		{
			if (a_name == null)
			{
				goto IL_02a0;
			}
			string text2 = a_name.ToLower();
			text = text2;
		}
		List<T> assetsOfType = GetAssetsOfType<T>();
		if (assetsOfType != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v165 @ stack_20_v2+38]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18277B500");
			object obj2 = default;
			if (obj2 != null)
			{
				T val = null;
				if (a_ignoreCase)
				{
					List<T> list = default;
					string text3 = (string)(&list);
					throw new NullReferenceException();
				}
				throw new NullReferenceException();
			}
			return null;
		}
		goto IL_02a0;
		IL_02a0:
		throw new NullReferenceException();
	}

	public unsafe T GetAssetWithGuid<T>(UID a_guid) where T : ScriptableObjectWithGUID
	{
		//IL_003b: Invalid comparison between VT and I4
		//IL_0119: Expected Obj, but got I
		//IL_0126: Expected I, but got Obj
		//IL_0131: Expected Obj, but got I
		//IL_0161: Expected Obj, but got I
		//IL_0194: Expected Obj, but got I
		//IL_01ae: Expected Obj, but got I4
		//IL_023e: Expected Obj, but got I
		//IL_027c: Expected VT, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r8 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		object value;
		object result;
		if (a_guid != (UID)(object)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_guid @ rdx (Core.Utils.UID)+18]");
			if ((nint)0 == 2)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_guid @ rdx (Core.Utils.UID)+20]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_guid @ rdx (Core.Utils.UID)+28]");
					if ((nint)0 > (nint)0)
					{
						if (m_uidToSO == null)
						{
							return (T)(object)new NullReferenceException();
						}
						if (((Dictionary<UID, object>)(object)m_uidToSO).TryGetValue(a_guid, out value))
						{
							Type type = (Type)0;
							if (value != null)
							{
								nint num = (nint)value;
								bool flag = RuntimeTypeHandle.type_is_assignable_from((Type)0, (Type)value);
								result = value;
								if (flag)
								{
									goto IL_02cd;
								}
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v135 @ rsi_v5 (Il2CppClass<System.Object>)+136]");
								object obj = (nint)0 & (nint)0x10;
								if (obj != null)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v133 @ rbx_v6 (System.Type)+118]");
									object obj2 = (nint)0 & (nint)0x20;
									bool flag2 = obj2 == null;
									object obj3 = !flag2;
									if (obj3 == null)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v133 @ rbx_v6 (System.Type)+2A]");
										if ((nint)0 != 19)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v133 @ rbx_v6 (System.Type)+2A]");
											if ((nint)0 != 30)
											{
												goto IL_0296;
											}
										}
									}
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v133 @ rbx_v6 (System.Type)+70]");
									if ((nint)0 != 0)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v133 @ rbx_v6 (System.Type)+70]");
										object obj4 = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v369 @ rax_v14+28]");
										if ((nint)0 != 0)
										{
											object obj5 = value;
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v369 @ rax_v14+28]");
											bool flag3 = ((Dictionary<UID, ScriptableObjectWithGUID>)obj5).TryGetValue((UID)0, out *(ScriptableObjectWithGUID*)(&value));
											result = value;
											if (flag3)
											{
												goto IL_02cd;
											}
										}
									}
									goto IL_0296;
								}
							}
						}
					}
				}
			}
		}
		goto IL_02da;
		IL_02da:
		return null;
		IL_02cd:
		return (T)result;
		IL_0296:
		nint num2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25080]");
		bool flag4 = num2 != 0;
		object obj6 = null;
		if (!flag4)
		{
			obj6 = value;
		}
		bool flag5 = obj6 == null;
		result = obj6;
		if (!flag5)
		{
			goto IL_02cd;
		}
		goto IL_02da;
	}

	public static T GetAssetWithUID<T>(UID a_uid) where T : ScriptableObjectWithGUID
	{
		//IL_0036: Expected VT, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ rdx (Il2CppMethodInfo)+38]");
		bool flag = (nint)0 != 0;
		UID uID = a_uid;
		if (!flag)
		{
			uID = (UID)0;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180014ED0");
		AssetManager assetManager = default;
		if ((object)assetManager != null)
		{
			return assetManager.GetAssetWithGuid<T>(a_uid);
		}
		return (T)(object)new NullReferenceException();
	}

	public static T GetFirstAsset<T>() where T : ScriptableObjectWithGUID
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rcx_v1 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180014ED0");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 51 Invalid \"Jump target not found in method: 0x18108CC50\"");
		}
		return (T)(object)new NullReferenceException();
	}

	public static T GetAssetWithName<T>(string a_name) where T : ScriptableObjectWithGUID
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ rdx (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180014ED0");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 56 Invalid \"Jump target not found in method: 0x18108B480\"");
		}
		return (T)(object)new NullReferenceException();
	}

	public AssetManager()
	{
		Dictionary<Type, List<ScriptableObjectWithGUID>> scriptableObjects = new Dictionary<Type, List<ScriptableObjectWithGUID>>();
		m_scriptableObjects = scriptableObjects;
		m_uidToSO = new Dictionary<UID, ScriptableObjectWithGUID>();
		m_indexToSO = new Dictionary<int, ScriptableObjectWithGUID>();
		m_soToIndex = new Dictionary<ScriptableObjectWithGUID, int>();
		m_indexToLevelSO = new Dictionary<int, LevelData>();
		m_levelSoToIndex = new Dictionary<LevelData, int>();
		base..ctor();
	}
}
