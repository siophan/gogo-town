using System;
using System.Collections;
using System.Collections.Generic;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Core.UI;

public class UIRegistry
{
	[Serializable]
	private sealed class <>c
	{
		public static readonly <>c <>9;

		public static Comparison<Type> <>9__10_0;

		static <>c()
		{
			<>c obj = new <>c();
			<>9 = obj;
		}

		internal int <OnMenusLoaded>b__10_0(Type a, Type b)
		{
			//IL_0112: Expected I4, but got Obj
			//IL_00fe: Expected I4, but got I8
			if ((object)a != null)
			{
				string fullName = a.FullName;
				if ((object)b != null)
				{
					string fullName2 = b.FullName;
					if ((object)fullName != fullName2)
					{
						if (fullName != null)
						{
							if (fullName2 != null)
							{
								if (fullName._firstChar == fullName2._firstChar)
								{
									return string.CompareOrdinalHelper(fullName, fullName2);
								}
								return fullName._firstChar - fullName2._firstChar;
							}
							return 1;
						}
						return -1;
					}
					return 0;
				}
			}
			NullReferenceException ex = new NullReferenceException();
			return (int)ex;
		}
	}

	private Dictionary<Type, UIMenuController> m_menuCollection;

	private Dictionary<UILayerDef, UIMenuController> m_layerMenus;

	private List<Type> m_menus;

	private bool <Preloading>k__BackingField;

	public bool Preloading
	{
		get
		{
			return <Preloading>k__BackingField;
		}
		private set
		{
			<Preloading>k__BackingField = value;
		}
	}

	public List<Type> Menus => m_menus;

	public void Preload(string a_menuAddressableLabel = "UI_MENU")
	{
		<Preloading>k__BackingField = true;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180FFCB70");
		Action<AsyncOperationHandle<IList<GameObject>>> value = OnMenusLoaded;
		AsyncOperationBase<IList<GameObject>> asyncOperationBase = default;
		object obj = default;
		if (asyncOperationBase != null && asyncOperationBase.m_Version == (nint)obj)
		{
			asyncOperationBase.Completed += value;
			return;
		}
		Exception ex = new Exception("Attempting to use an invalid operation handle");
		throw ex;
	}

	private unsafe void OnMenusLoaded(AsyncOperationHandle<IList<GameObject>> a_results)
	{
		//IL_002c: Expected Ref, but got VT
		//IL_006d: Expected Obj, but got Ref
		//IL_03b2: Expected I, but got Obj
		//IL_03d8: Expected I, but got Obj
		//IL_0456: Expected I, but got Obj
		//IL_06fe: Expected VT, but got Obj
		//IL_067b: Expected VT, but got Obj
		//IL_0119: Expected native int or pointer, but got Obj
		//IL_0508: Expected Obj, but got VT
		//IL_0753: Expected I, but got Obj
		//IL_075b: Expected VT, but got Obj
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Expected Obj, but got Unknown
		//IL_028f: Expected VT, but got Obj
		//IL_02f3: Expected Obj, but got I
		//IL_031c: Expected VT, but got Obj
		//IL_034d: Expected VT, but got Obj
		//IL_037b: Expected Obj, but got I
		//IL_0390: Expected VT, but got Obj
		Dictionary<Type, UIMenuController> menuCollection = new Dictionary<Type, UIMenuController>();
		m_menuCollection = menuCollection;
		Dictionary<UILayerDef, UIMenuController> layerMenus = new Dictionary<UILayerDef, UIMenuController>();
		m_layerMenus = layerMenus;
		IList<GameObject> result = ((AsyncOperationHandle<IList<GameObject>>*)a_results)->Result;
		bool flag = result == null;
		nint num = 0;
		AsyncOperationHandle<IList<GameObject>> asyncOperationHandle = a_results;
		if (!flag)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			object obj2 = default;
			object obj = (object)(&obj2);
			Dictionary<object, object> dictionary = null;
			asyncOperationHandle = a_results;
			object obj3 = default;
			GameObject gameObject = default;
			object obj5 = default;
			while (true)
			{
				if (obj2 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
					if (obj3 == null)
					{
						break;
					}
					bool flag2 = obj2 == null;
					dictionary = null;
					if (!flag2)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
						bool flag3 = (object)gameObject == null;
						dictionary = null;
						if (!flag3)
						{
							UIMenuController component = gameObject.GetComponent<UIMenuController>();
							bool flag5;
							if ((object)component != null)
							{
								bool flag4 = ((AsyncOperationHandle<IList<GameObject>>*)(nint)component)->m_InternalOp == null;
								flag5 = !flag4;
								dictionary = (Dictionary<object, object>)(object)typeof(UnityEngine.Object);
							}
							else
							{
								flag5 = false;
								dictionary = (Dictionary<object, object>)(object)typeof(UnityEngine.Object);
							}
							bool flag6 = !flag5;
							asyncOperationHandle = (AsyncOperationHandle<IList<GameObject>>)component;
							if (flag6)
							{
								continue;
							}
							if ((object)component != null)
							{
								object obj4 = component + 32;
								Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
								dictionary = (Dictionary<object, object>)(object)m_menuCollection;
								if (m_menuCollection != null)
								{
									int num2 = m_menuCollection.FindEntry((Type)obj5);
									int num3 = num2 >> 31;
									bool flag7 = num3 == 0;
									object arg = obj5;
									string arg2 = (string)(object)component;
									if (!flag7)
									{
										dictionary = (Dictionary<object, object>)(object)m_menuCollection;
										bool flag8 = m_menuCollection == null;
										arg = obj5;
										arg2 = (string)(object)component;
										if (!flag8)
										{
											bool flag9 = ((Dictionary<object, object>)(object)m_menuCollection).TryInsert(obj5, (object)component, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v681 @ rax_v79 (Core.UI.UIMenuController)+80]");
											bool flag10 = (nint)0 != 2;
											System.Collections.Generic.InsertionBehavior insertionBehavior = System.Collections.Generic.InsertionBehavior.ThrowOnExisting;
											asyncOperationHandle = (AsyncOperationHandle<IList<GameObject>>)component;
											if (!flag10)
											{
												bool flag11 = m_layerMenus == null;
												arg = obj5;
												arg2 = (string)(object)component;
												if (flag11)
												{
													throw new NullReferenceException();
												}
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v681 @ rax_v79 (Core.UI.UIMenuController)+78]");
												num = 0;
												Dictionary<UILayerDef, UIMenuController> layerMenus2 = m_layerMenus;
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v681 @ rax_v79 (Core.UI.UIMenuController)+78]");
												int num4 = layerMenus2.FindEntry((UILayerDef)0);
												int num5 = num4 >> 31;
												bool flag12 = num5 == 0;
												asyncOperationHandle = (AsyncOperationHandle<IList<GameObject>>)component;
												if (flag12)
												{
													throw new NullReferenceException();
												}
												dictionary = (Dictionary<object, object>)(object)m_layerMenus;
												bool flag13 = m_layerMenus == null;
												asyncOperationHandle = (AsyncOperationHandle<IList<GameObject>>)component;
												if (flag13)
												{
													throw new NullReferenceException();
												}
												Dictionary<UILayerDef, UIMenuController> layerMenus3 = m_layerMenus;
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v681 @ rax_v79 (Core.UI.UIMenuController)+78]");
												bool flag14 = ((Dictionary<object, object>)(object)layerMenus3).TryInsert((object)0, (object)component, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
												insertionBehavior = System.Collections.Generic.InsertionBehavior.OverwriteExisting;
												asyncOperationHandle = (AsyncOperationHandle<IList<GameObject>>)component;
											}
											continue;
										}
										throw new NullReferenceException();
									}
									string message = $"Menu already exists with type {arg} on {arg2}";
									Exception ex = new Exception(message);
									throw ex;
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
			bool flag15 = obj == null;
			num = (nint)typeof(IEnumerator);
			if (!flag15)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
				num = (nint)typeof(IDisposable);
			}
			List<Type> menus = m_menus;
			if (m_menus != null)
			{
				int version = menus._version + 1;
				menus._version = version;
				menus._size = 0;
				if (menus._size > 0)
				{
					Array.Clear(menus._items, 0, menus._size);
					num = unchecked((nint)null);
				}
				List<object> menus2 = (List<object>)(object)m_menus;
				if (m_menuCollection != null)
				{
					Dictionary<Type, UIMenuController>.KeyCollection keys = m_menuCollection.Keys;
					bool flag16 = m_menus == null;
					num = 0;
					if (!flag16)
					{
						((List<object>)(object)m_menus).InsertRange(menus2._size, (IEnumerable<object>)keys);
						asyncOperationHandle = (AsyncOperationHandle<IList<GameObject>>)<>c.<>9__10_0;
						bool flag17 = <>c.<>9__10_0 != null;
						num = menus2._size;
						if (!flag17)
						{
							Comparison<Type> comparison = (<>c.<>9__10_0 = (Type a, Type b) =>
							{
								//IL_0112: Expected I4, but got Obj
								//IL_00fe: Expected I4, but got I8
								if ((object)a != null)
								{
									string fullName = a.FullName;
									if ((object)b != null)
									{
										string fullName2 = b.FullName;
										if ((object)fullName != fullName2)
										{
											if (fullName == null)
											{
												return -1;
											}
											if (fullName2 != null)
											{
												if (fullName._firstChar == fullName2._firstChar)
												{
													return string.CompareOrdinalHelper(fullName, fullName2);
												}
												return fullName._firstChar - fullName2._firstChar;
											}
											return 1;
										}
										return 0;
									}
								}
								NullReferenceException ex2 = new NullReferenceException();
								return (int)ex2;
							});
							num = (nint)<>c.<>9;
							asyncOperationHandle = (AsyncOperationHandle<IList<GameObject>>)comparison;
						}
						if (m_menus != null)
						{
							((List<object>)(object)m_menus).Sort((Comparison<object>)asyncOperationHandle);
							<Preloading>k__BackingField = false;
							return;
						}
					}
				}
			}
		}
		throw new NullReferenceException();
	}

	public unsafe int GetMenuId(Type a_type, out UIMenuController a_prefab)
	{
		//IL_0017: Expected Obj, but got I4
		//IL_0113: Expected I4, but got I8
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Expected Obj, but got Unknown
		List<Type> menus = m_menus;
		int num = 0;
		object obj = 32;
		int num2 = 0;
		while (true)
		{
			ref UIMenuController reference;
			if (num2 < menus._size)
			{
				List<Type> menus2 = m_menus;
				if (num >= menus2._size)
				{
					break;
				}
				Type[] items = menus2._items;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v68 @ r14_v5+v76 @ rcx_v14 (System.Type[])]");
				if (0 != (nint)a_type)
				{
					menus = m_menus;
					num++;
					obj += 8;
					num2 = num;
					continue;
				}
				object obj2 = ((Dictionary<object, object>)(object)m_menuCollection).get_Item((object)a_type);
				reference = ref *(UIMenuController*)obj2;
				return num;
			}
			reference = ref *(UIMenuController*)null;
			return -1;
		}
		System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
		int result = default;
		return result;
	}

	public unsafe bool TryGetMenuFromId(int a_index, out Type a_type)
	{
		//IL_00e3: Expected I4, but got Obj
		ref Type reference = ref *(Type*)null;
		if (a_index >= 0)
		{
			List<Type> menus = m_menus;
			if (m_menus != null)
			{
				if (a_index >= menus._size)
				{
					goto IL_00c1;
				}
				if (a_index < menus._size)
				{
					Type[] items = menus._items;
					if (menus._items != null)
					{
						reference = ref *(Type*)items[a_index];
						return true;
					}
				}
				else
				{
					System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
				}
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}
		goto IL_00c1;
		IL_00c1:
		return false;
	}

	public T GetMenu<T>() where T : UIMenuController
	{
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ rdx (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		Dictionary<object, object>.Enumerator enumerator = default;
		object obj2 = default;
		object obj3 = default;
		T result = default;
		while (enumerator.MoveNext())
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
			object obj = obj2 + 32;
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
			if (0 == (nint)obj3)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm6,8\"");
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
				return result;
			}
		}
		throw null;
	}

	public UIMenuController GetMenu(Type a_type)
	{
		Dictionary<object, object>.Enumerator enumerator = default;
		while (enumerator.MoveNext())
		{
			if (0 == (nint)a_type)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm6,8\"");
				return null;
			}
		}
		throw null;
	}

	public UIMenuController GetLayerMenu(UILayerDef a_layerDef)
	{
		//IL_00b9: Expected Obj, but got I
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Expected Obj, but got Unknown
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Expected Obj, but got Unknown
		//IL_0278: Expected Obj, but got I4
		//IL_0292: Expected Obj, but got I4
		Dictionary<Type, UIMenuController>.ValueCollection values = m_menuCollection.Values;
		if (values._dictionary != null)
		{
			bool flag = false;
			object obj = default;
			object obj2 = default;
			object obj4 = default;
			UIMenuController uIMenuController = default;
			while (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v93 @ stack_-28_v10+2C]");
				if (obj2 == null)
				{
					object obj3 = obj4;
					object obj7;
					bool flag2;
					do
					{
						object obj5 = obj3;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v93 @ stack_-28_v10+20]");
						if ((nint)obj5 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v93 @ stack_-28_v10+18]");
							object obj6 = 0;
							obj7 = obj3 + 1;
							object obj8 = obj3 * 2;
							object obj9 = obj3 + obj8;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v112 @ r9_v12+20+v628 @ rcx_v16*8]");
							flag2 = (nint)0 < (nint)0;
							obj3 = obj7;
							continue;
						}
						return null;
					}
					while (flag2);
					UILayerDef layer = uIMenuController.m_layer;
					bool flag3 = (object)uIMenuController.m_layer == null;
					bool flag4 = (object)a_layerDef == null;
					object obj10 = flag4 & flag3;
					bool flag5 = obj10 == null;
					object obj11 = !flag5;
					if (obj11 == null)
					{
						bool flag6;
						if ((object)a_layerDef != null)
						{
							if ((object)uIMenuController.m_layer != null)
							{
								object obj12 = (object)uIMenuController.m_layer - (object)a_layerDef;
								flag6 = obj12 == null;
							}
							else
							{
								flag6 = ((UnityEngine.Object)a_layerDef).m_CachedPtr == (IntPtr)0;
							}
						}
						else
						{
							flag6 = ((UnityEngine.Object)layer).m_CachedPtr == (IntPtr)0;
						}
						bool flag7 = !flag6;
						obj4 = obj7;
						if (flag7)
						{
							continue;
						}
					}
					bool flag8 = uIMenuController.m_type != UIMenuController.EType.Layer;
					obj4 = obj7;
					if (!flag8)
					{
						return uIMenuController;
					}
					continue;
				}
				System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
				flag = false;
				break;
			}
			throw new NullReferenceException();
		}
		return (UIMenuController)(object)new NullReferenceException();
	}

	public UILayerDef GetLayerForMenuType(Type a_type)
	{
		UIMenuController menu = GetMenu(a_type);
		if ((object)menu != null)
		{
			return menu.m_layer;
		}
		return (UILayerDef)(object)new NullReferenceException();
	}

	public UIRegistry()
	{
		Dictionary<Type, UIMenuController> menuCollection = new Dictionary<Type, UIMenuController>();
		m_menuCollection = menuCollection;
		Dictionary<UILayerDef, UIMenuController> layerMenus = new Dictionary<UILayerDef, UIMenuController>();
		m_layerMenus = layerMenus;
		List<Type> menus = new List<Type>();
		m_menus = menus;
	}
}
