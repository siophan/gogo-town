using System;
using System.Collections.Generic;
using Core.Common;
using Core.Input.Wrapper;
using Core.States;
using Core.UI.Transitions;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.Bindings;
using UnityEngine.UI;

namespace Core.UI;

public class UIStack
{
	private bool m_hasDeferredCloses;

	private List<UIMenuController> m_deferredClose;

	private ELocalPlayerId m_ownerId;

	private StateHandler.HandleId m_timeHandle;

	private bool m_closedThisFrame;

	private UIMenuController m_focusMenu;

	private Canvas m_canvas;

	private List<UILayer> m_layers;

	private RectTransform m_container;

	private RectMask2D m_rectMask2D;

	private bool m_isShared;

	private readonly TransitionManager <Transitions>k__BackingField;

	private CanvasScaler m_scaler;

	private bool m_hiddenScreenshot;

	private bool m_hiddenDebug;

	private List<UIMenuController> m_activeViewCache;

	private List<UIMenuController> m_oldViewCache;

	private List<UIMenuController> m_newViewCache;

	public Canvas RootCanvas => m_canvas;

	public TransitionManager Transitions => <Transitions>k__BackingField;

	public List<UILayer> Layers => m_layers;

	public ELocalPlayerId OwnerId => m_ownerId;

	public RectTransform Container => m_container;

	public CanvasScaler Scaler
	{
		get
		{
			CanvasScaler scaler = m_scaler;
			if ((object)m_scaler == null || ((UnityEngine.Object)scaler).m_CachedPtr == (IntPtr)0)
			{
				if ((object)m_canvas == null)
				{
					return (CanvasScaler)(object)new NullReferenceException();
				}
				CanvasScaler component = m_canvas.GetComponent<CanvasScaler>();
				m_scaler = component;
			}
			return m_scaler;
		}
	}

	public unsafe bool CanPause
	{
		get
		{
			//IL_0343: Expected I4, but got Obj
			//IL_003c: Expected VT, but got I4
			//IL_0046: Expected VT, but got Obj
			//IL_0054: Expected VT, but got I4
			//IL_005c: Expected VT, but got Ref
			if (!m_closedThisFrame)
			{
				List<UILayer> layers = m_layers;
				if (m_layers != null)
				{
					List<UILayer>.Enumerator enumerator = (List<UILayer>.Enumerator)0;
					List<UILayer>.Enumerator enumerator2 = (List<UILayer>.Enumerator)m_layers;
					List<UILayer>.Enumerator enumerator3 = default;
					if (enumerator3.MoveNext())
					{
						List<UILayer>.Enumerator enumerator4 = (List<UILayer>.Enumerator)0;
						List<UILayer>.Enumerator enumerator5 = (List<UILayer>.Enumerator)(&enumerator3);
						throw new NullReferenceException();
					}
					return true;
				}
				NullReferenceException ex = new NullReferenceException();
				return (byte)(int)ex != 0;
			}
			return false;
		}
	}

	public bool HasMouseInteraction
	{
		get
		{
			//IL_007d: Expected I4, but got Obj
			UIMenuController focusMenu = m_focusMenu;
			if ((object)m_focusMenu != null && ((UnityEngine.Object)focusMenu).m_CachedPtr != (IntPtr)0)
			{
				UIMenuController focusMenu2 = m_focusMenu;
				if ((object)m_focusMenu != null)
				{
					return focusMenu2.m_hasMouseInteraction;
				}
				NullReferenceException ex = new NullReferenceException();
				return (byte)(int)ex != 0;
			}
			return false;
		}
	}

	public bool IsDebugUIHidden => m_hiddenDebug;

	public UIStack(ELocalPlayerId a_ownerId, Canvas a_canvas, bool a_isShared = false)
	{
		List<UIMenuController> deferredClose = new List<UIMenuController>();
		m_deferredClose = deferredClose;
		List<UILayer> layers = new List<UILayer>();
		m_layers = layers;
		TransitionManager transitionManager = new TransitionManager();
		HashSet<UITransition> newTransitions = (HashSet<UITransition>)(object)new HashSet<object>();
		transitionManager.m_newTransitions = newTransitions;
		HashSet<UITransition> completedTransitions = (HashSet<UITransition>)(object)new HashSet<object>();
		transitionManager.m_completedTransitions = completedTransitions;
		HashSet<UITransition> activeTransitions = (HashSet<UITransition>)(object)new HashSet<object>();
		transitionManager.m_activeTransitions = activeTransitions;
		<Transitions>k__BackingField = transitionManager;
		List<UIMenuController> activeViewCache = new List<UIMenuController>();
		m_activeViewCache = activeViewCache;
		List<UIMenuController> oldViewCache = new List<UIMenuController>();
		m_oldViewCache = oldViewCache;
		List<UIMenuController> newViewCache = new List<UIMenuController>();
		m_newViewCache = newViewCache;
		m_ownerId = a_ownerId;
		m_canvas = a_canvas;
		m_isShared = a_isShared;
		GameObject gameObject = a_canvas.gameObject;
		if (!gameObject.TryGetComponent<UICanvas>(out var component))
		{
			Transform transform = a_canvas.transform;
			bool flag = (object)transform == null;
			Transform container = null;
			if (!flag)
			{
				bool flag2 = (object)transform.GetType() != typeof(RectTransform);
				container = null;
				if (!flag2)
				{
					container = transform;
				}
			}
			m_container = (RectTransform)container;
			m_rectMask2D = null;
		}
		else
		{
			m_container = component.Container;
			m_rectMask2D = component.RectMask;
		}
		InitLayers();
	}

	public void SetRectMaskState(bool a_enabled)
	{
		RectMask2D rectMask2D = m_rectMask2D;
		if ((object)m_rectMask2D != null && ((UnityEngine.Object)rectMask2D).m_CachedPtr != (IntPtr)0)
		{
			m_rectMask2D.enabled = a_enabled;
		}
	}

	public void Dispose()
	{
		if (m_layers != null)
		{
			List<UILayer>.Enumerator enumerator = default;
			while (enumerator.MoveNext())
			{
				bool flag = CloseAll(null);
			}
			if (<Transitions>k__BackingField != null)
			{
				<Transitions>k__BackingField.Dispose();
				UIStack canvas = (UIStack)(object)m_canvas;
				if ((object)m_canvas != null)
				{
					bool flag2 = (byte)(~(canvas.m_hasDeferredCloses ? 1u : 0u)) != 0;
					IntPtr gcHandlePtr = Component.get_gameObject_Injected((IntPtr)(canvas.m_hasDeferredCloses ? 1 : 0));
					GameObject obj = UnityEngine.Bindings.Unmarshal.UnmarshalUnityObject<GameObject>(gcHandlePtr);
					UnityEngine.Object.Destroy(obj, 0f);
					return;
				}
			}
		}
		throw new NullReferenceException();
	}

	public unsafe void OnGameExit(bool a_close = false)
	{
		//IL_0013: Expected Obj, but got I4
		//IL_001b: Expected VT, but got Ref
		List<UILayer>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			List<UILayer>.Enumerator enumerator2 = (List<UILayer>.Enumerator)(&enumerator);
			throw new NullReferenceException();
		}
		if (a_close)
		{
			List<UILayer>.Enumerator enumerator3 = default;
			while (enumerator3.MoveNext())
			{
				bool flag = CloseAll(null);
			}
		}
	}

	public void HideScreenshotUI(bool a_isHidden, bool a_useLayerRules = false)
	{
		m_hiddenScreenshot = a_isHidden;
		UpdateHideState(a_useLayerRules);
	}

	public void HideDebugUI(bool a_isHidden, bool a_useLayerRules = false)
	{
		m_hiddenDebug = a_isHidden;
		UpdateHideState(a_useLayerRules);
	}

	private unsafe void UpdateHideState(bool a_useLayerRules = false)
	{
		//IL_0068: Expected VT, but got Ref
		bool hiddenScreenshot = m_hiddenScreenshot;
		bool flag = true;
		if (!hiddenScreenshot)
		{
			flag = m_hiddenDebug;
		}
		bool flag2 = !flag;
		bool flag3 = !flag2;
		List<UILayer>.Enumerator enumerator2 = default;
		if (!a_useLayerRules)
		{
			bool enabled = !flag;
			m_canvas.enabled = enabled;
			List<UILayer>.Enumerator enumerator = default;
			if (enumerator.MoveNext())
			{
				throw new NullReferenceException();
			}
		}
		else if (enumerator2.MoveNext())
		{
			UILayer uILayer = null;
			List<UILayer>.Enumerator enumerator3 = (List<UILayer>.Enumerator)(&enumerator2);
			throw new NullReferenceException();
		}
	}

	private void InitLayers()
	{
		//IL_03b5: Expected Obj, but got I
		//IL_0015: Expected Obj, but got I
		//IL_0030: Expected Obj, but got I
		//IL_00ba: Expected Obj, but got I
		//IL_038a: Unknown result type (might be due to invalid IL or missing references)
		//IL_038f: Expected Obj, but got Unknown
		//IL_0398: Unknown result type (might be due to invalid IL or missing references)
		//IL_039d: Expected Obj, but got Unknown
		//IL_0308: Expected Obj, but got I
		IntPtr intPtr = default;
		((List<UILayer>)this).Add((UILayer)(nint)intPtr);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v46 @ rax_v2+58]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v46 @ rax_v2+58]");
		object obj2 = (nint)0 + (nint)32;
		RectTransform rectTransform = null;
		RectTransform rectTransform2 = null;
		object arg = default;
		Vector2 anchorMin = default;
		Vector2 anchorMax = default;
		Vector2 offsetMin = default;
		Vector2 offsetMax = default;
		RectTransform a_layerGoTransform = default;
		while (true)
		{
			RectTransform rectTransform3 = rectTransform2;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v63 @ r13_v2+18]");
			if ((nint)rectTransform3 >= 0)
			{
				break;
			}
			if (!m_isShared || ((UILayerDef)obj2).IsGlobal)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
				object obj3 = obj2;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v99 @ r8_v4+30]");
				string name = $"LAYER_{arg}_{0}";
				GameObject gameObject = new GameObject(name);
				Transform transform = gameObject.transform;
				Transform transform2 = m_container.transform;
				transform.SetParent(transform2, worldPositionStays: false);
				GameObject gameObject2 = m_canvas.gameObject;
				int layer = gameObject2.layer;
				gameObject.layer = layer;
				Canvas canvas = gameObject.AddComponent<Canvas>();
				GraphicRaycaster graphicRaycaster = gameObject.AddComponent<GraphicRaycaster>();
				Transform transform3 = canvas.transform;
				bool flag = (object)transform3 == null;
				RectTransform rectTransform4 = null;
				if (!flag)
				{
					bool flag2 = (object)transform3.GetType() != typeof(RectTransform);
					rectTransform4 = null;
					if (!flag2)
					{
						rectTransform4 = (RectTransform)transform3;
					}
				}
				if ((object)rectTransform4 != null && ((UnityEngine.Object)rectTransform4).m_CachedPtr != (IntPtr)0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805DC490");
					rectTransform4.anchorMin = anchorMin;
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1806BC480");
					rectTransform4.anchorMax = anchorMax;
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805DC490");
					rectTransform4.offsetMin = offsetMin;
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805DC490");
					rectTransform4.offsetMax = offsetMax;
				}
				Transform transform4 = gameObject.transform;
				UILayer uILayer = new UILayer(this, (UILayerDef)obj2, a_layerGoTransform);
				bool flag3 = (object)transform4 == null;
				a_layerGoTransform = null;
				if (!flag3)
				{
					bool flag4 = (object)transform4.GetType() != typeof(RectTransform);
					a_layerGoTransform = null;
					if (!flag4)
					{
						a_layerGoTransform = (RectTransform)transform4;
					}
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BCE0");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v145 @ rax_v35+C0]");
				UIMenuController layerMenu = ((UIRegistry)0).GetLayerMenu((UILayerDef)obj2);
				bool hasLayerMenu;
				if ((object)layerMenu != null)
				{
					bool flag5 = ((UnityEngine.Object)layerMenu).m_CachedPtr == (IntPtr)0;
					hasLayerMenu = !flag5;
				}
				else
				{
					hasLayerMenu = false;
				}
				uILayer.HasLayerMenu = hasLayerMenu;
				((List<object>)(object)m_layers).Add((object)uILayer);
				RectTransform rectTransform5 = rectTransform;
			}
			rectTransform = (RectTransform)(rectTransform + 1);
			obj2 += 8;
			rectTransform2 = rectTransform;
		}
	}

	private UILayer GetLayer(UILayerDef a_def)
	{
		List<UILayer> layers = m_layers;
		List<UILayer>.Enumerator enumerator = default;
		bool flag = enumerator.MoveNext();
		bool flag2 = !flag;
		layers = null;
		if (!flag2)
		{
			UILayer uILayer = null;
			layers = null;
			throw new NullReferenceException();
		}
		throw null;
	}

	public void DoUpdate(float a_deltaTime)
	{
		//IL_0052: Expected Obj, but got I4
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Expected Obj, but got Unknown
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Expected Obj, but got Unknown
		//IL_008e: Expected Obj, but got I4
		//IL_00d9: Expected Obj, but got I
		//IL_00ee: Expected Obj, but got I
		//IL_02a4: Expected Obj, but got I
		//IL_0181: Expected Obj, but got I
		//IL_0236: Unknown result type (might be due to invalid IL or missing references)
		//IL_023b: Expected Obj, but got Unknown
		//IL_0244: Unknown result type (might be due to invalid IL or missing references)
		//IL_0249: Expected Obj, but got Unknown
		//IL_0255: Expected Obj, but got I4
		//IL_01d5: Expected Obj, but got I
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Expected Obj, but got Unknown
		//IL_021f: Expected Obj, but got I
		//IL_0137: Expected Obj, but got I
		//IL_0154: Expected Obj, but got I
		<Transitions>k__BackingField.TickTransitions(a_deltaTime);
		List<UILayer> layers = m_layers;
		m_closedThisFrame = false;
		bool flag = (nint)m_layers < 0;
		object obj = layers._size - 1;
		if (flag)
		{
			return;
		}
		object obj2 = obj * 8;
		object obj3 = obj2 + 32;
		float num = a_deltaTime;
		object obj4 = 0;
		object obj12 = default;
		while (true)
		{
			List<UILayer> layers2 = m_layers;
			if ((nint)obj >= layers2._size)
			{
				break;
			}
			UILayer[] items = layers2._items;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ r14_v8+v72 @ rdi_v7 (Core.UI.UILayer[])]");
			object obj5 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ rdi_v8+20]");
			object obj6 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ rdi_v8+20]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v67 @ rbx_v7+10]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ rdi_v8+20]");
					object obj7 = 0;
					object obj8 = obj7;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v492 @ r8_v12+410]");
					obj4 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v492 @ r8_v12+408] (should have been resolved before IL gen)");
					num = a_deltaTime;
				}
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ rdi_v8+38]");
			object obj9 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ rdi_v8+38]");
			bool flag2 = (nint)0 < (nint)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v69 @ rbx_v8+18]");
			object obj10 = -1;
			float num2 = num;
			object obj11 = obj4;
			if (!flag2)
			{
				bool flag3;
				do
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180005D50");
					flag2 = (nint)obj12 < 0;
					object obj13 = obj12;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v494 @ r8_v9+410]");
					obj4 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v494 @ r8_v9+408] (should have been resolved before IL gen)");
					obj10--;
					flag3 = (nint)obj12 >= 0;
					num = a_deltaTime;
					num2 = a_deltaTime;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v494 @ r8_v9+410]");
					obj11 = 0;
				}
				while (flag3);
			}
			obj--;
			obj3 -= 8;
			object obj14 = !flag2;
			if (obj14 == null)
			{
				return;
			}
		}
		System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
	}

	public unsafe void DoLateUpdate(float a_deltaTime)
	{
		//IL_0018: Expected Obj, but got I4
		//IL_0021: Expected VT, but got I4
		//IL_022b: Expected Obj, but got I4
		//IL_0242: Unknown result type (might be due to invalid IL or missing references)
		//IL_0247: Expected Obj, but got Unknown
		//IL_0250: Unknown result type (might be due to invalid IL or missing references)
		//IL_0255: Expected Obj, but got Unknown
		//IL_025f: Expected Obj, but got I4
		//IL_0524: Expected I4, but got Obj
		//IL_0524: Expected Obj, but got I4
		//IL_0103: Expected I, but got Obj
		//IL_02c7: Expected Obj, but got I
		//IL_02fe: Expected Obj, but got I
		//IL_05c4: Expected Obj, but got I
		//IL_06f7: Expected I4, but got Obj
		//IL_013a: Expected I, but got Obj
		//IL_0184: Expected I, but got Obj
		//IL_0611: Unknown result type (might be due to invalid IL or missing references)
		//IL_0616: Expected Obj, but got Unknown
		//IL_0626: Expected Obj, but got Ref
		//IL_039d: Expected I4, but got Obj
		//IL_039d: Expected Obj, but got I
		//IL_039d: Expected Obj, but got I4
		//IL_03af: Expected Obj, but got I4
		//IL_045e: Expected Obj, but got I
		//IL_0470: Expected Obj, but got I4
		//IL_0479: Expected Obj, but got I4
		//IL_06b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ba: Expected Obj, but got Unknown
		//IL_06c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_06c8: Expected Obj, but got Unknown
		//IL_06d4: Expected Obj, but got I4
		//IL_040e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0413: Expected Obj, but got Unknown
		List<UILayer> layers = m_layers;
		bool flag = m_layers == null;
		UIStack uIStack = this;
		if (!flag)
		{
			object obj = layers._size - 1;
			List<UIMenuController>.Enumerator enumerator = (List<UIMenuController>.Enumerator)0;
			uIStack = this;
			List<UIMenuController>.Enumerator enumerator2 = default;
			List<UIMenuController>.Enumerator enumerator3 = default;
			nint num5 = default;
			while (true)
			{
				if ((nint)obj >= 0)
				{
					List<UILayer> layers2 = m_layers;
					if (m_layers == null)
					{
						break;
					}
					if ((nint)obj < layers2._size)
					{
						UILayer[] items = layers2._items;
						if (layers2._items == null)
						{
							break;
						}
						UILayer uILayer = items[obj];
						if (items[obj] == null)
						{
							break;
						}
						UIMenuController layerMenuInstance = uILayer.LayerMenuInstance;
						nint num = (nint)typeof(UnityEngine.Object);
						bool flag3;
						if ((object)uILayer.LayerMenuInstance != null)
						{
							bool flag2 = ((UnityEngine.Object)layerMenuInstance).m_CachedPtr == (IntPtr)0;
							flag3 = !flag2;
							num = (nint)typeof(UnityEngine.Object);
						}
						else
						{
							flag3 = false;
						}
						bool flag4 = !flag3;
						uIStack = (UIStack)num;
						if (!flag4)
						{
							uIStack = (UIStack)(object)uILayer.LayerMenuInstance;
							if ((object)uILayer.LayerMenuInstance == null)
							{
								break;
							}
							nint num2 = (nint)uIStack;
							Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v857 @ r8_v21 (Il2CppClass<Core.UI.UIStack>)+418] (should have been resolved before IL gen)");
						}
						int num3 = (int)uILayer.Menus;
						if (uILayer.Menus == null)
						{
							break;
						}
						if (enumerator2.MoveNext())
						{
							UIStack uIStack2 = null;
							uIStack = null;
							throw new NullReferenceException();
						}
						obj--;
						enumerator = enumerator3;
						uIStack = (UIStack)(&enumerator2);
						continue;
					}
					goto IL_0578;
				}
				if (!m_hasDeferredCloses)
				{
					return;
				}
				List<UIMenuController> deferredClose = m_deferredClose;
				bool flag5 = (nint)m_deferredClose < 0;
				if (m_deferredClose == null)
				{
					break;
				}
				object obj2 = deferredClose._size - 1;
				object obj8;
				if (!flag5)
				{
					object obj3 = obj2 * 8;
					uIStack = (UIStack)(obj3 + 32);
					object obj4 = 0;
					while (true)
					{
						List<UIMenuController> deferredClose2 = m_deferredClose;
						if (m_deferredClose == null)
						{
							break;
						}
						if ((nint)obj2 >= deferredClose2._size)
						{
							goto IL_0578;
						}
						UIMenuController[] items2 = deferredClose2._items;
						if (deferredClose2._items == null)
						{
							break;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v386 @ rcx_v2 (Core.UI.UIStack)+v145 @ rbx_v13 (Core.UI.UIMenuController[])]");
						object obj5 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v386 @ rcx_v2 (Core.UI.UIStack)+v145 @ rbx_v13 (Core.UI.UIMenuController[])]");
						if ((nint)0 == 0)
						{
							break;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v146 @ rbx_v14 (System.Object)+78]");
						UILayer layer = GetLayer((UILayerDef)0);
						bool flag6 = layer == null;
						uIStack = this;
						if (flag6)
						{
							break;
						}
						uIStack = (UIStack)(object)layer.Menus;
						if (layer.Menus == null)
						{
							break;
						}
						bool flag7;
						nint num6;
						if (uIStack.m_deferredClose != null)
						{
							bool hasDeferredCloses = uIStack.m_hasDeferredCloses;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v386 @ rcx_v2 (Core.UI.UIStack)+v145 @ rbx_v13 (Core.UI.UIMenuController[])]");
							int num4 = Array.IndexOf((object[])hasDeferredCloses, 0, 0, (int)uIStack.m_deferredClose);
							object obj6 = num4 - -1;
							flag7 = (nint)obj6 < 0;
							bool flag8 = num4 != -1;
							num5 = 0;
							num6 = 0;
							if (flag8)
							{
								goto IL_0448;
							}
						}
						bool flag9;
						if ((object)layer.LayerMenuInstance != null)
						{
							UIMenuController layerMenuInstance2 = layer.LayerMenuInstance;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v386 @ rcx_v2 (Core.UI.UIStack)+v145 @ rbx_v13 (Core.UI.UIMenuController[])]");
							object obj7 = layerMenuInstance2 - 0;
							flag9 = obj7 == null;
						}
						else
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v146 @ rbx_v14 (System.Object)+10]");
							flag9 = (nint)0 == 0;
						}
						flag7 = (flag9 ? 1 : 0) < (false ? 1 : 0);
						bool flag10 = !flag9;
						num6 = num5;
						if (flag10)
						{
							num6 = num5;
							obj8 = obj4;
							goto IL_06ac;
						}
						goto IL_0448;
						IL_06ac:
						obj2--;
						uIStack = (UIStack)(uIStack - 8);
						object obj9 = !flag7;
						num5 = num6;
						if (obj9 != null)
						{
							continue;
						}
						goto IL_0493;
						IL_0448:
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v386 @ rcx_v2 (Core.UI.UIStack)+v145 @ rbx_v13 (Core.UI.UIMenuController[])]");
						CloseMenuInternal(layer, (UIMenuController)0);
						int num3 = 0;
						obj8 = 1;
						obj4 = 1;
						goto IL_06ac;
					}
					break;
				}
				goto IL_062c;
				IL_062c:
				uIStack = (UIStack)(object)m_deferredClose;
				if (m_deferredClose == null)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v386 @ rcx_v2 (Core.UI.UIStack)+1C]");
				_ = (nint)0 + (nint)1;
				uIStack.m_deferredClose = null;
				if ((nint)uIStack.m_deferredClose > 0)
				{
					Array.Clear((Array)uIStack.m_hasDeferredCloses, 0, (int)uIStack.m_deferredClose);
				}
				m_hasDeferredCloses = false;
				return;
				IL_0493:
				if (obj8 != null)
				{
					RecalculateVisibility();
					m_closedThisFrame = true;
				}
				goto IL_062c;
				IL_0578:
				System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
				return;
			}
		}
		throw new NullReferenceException();
	}

	public void TryOpenLayerMenu(UILayer a_layer)
	{
		//IL_001f: Expected Obj, but got I
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BCE0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rax_v2+C0]");
		UIMenuController layerMenu = ((UIRegistry)0).GetLayerMenu(a_layer.Def);
		if ((object)layerMenu != null && ((UnityEngine.Object)layerMenu).m_CachedPtr != (IntPtr)0)
		{
			object obj = layerMenu + 32;
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
			Type a_type = default;
			UIMenuController orCreateMenu = GetOrCreateMenu(a_type);
			a_layer.AddToLayer(orCreateMenu);
		}
	}

	public UIMenuController Open(Type a_menuType, UIMenuController.Delegate a_initDelegate)
	{
		UIMenuController orCreateMenu = GetOrCreateMenu(a_menuType);
		if (a_initDelegate != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: a_initDelegate.invoke_impl (System.IntPtr) (should have been resolved before IL gen)");
		}
		if ((object)orCreateMenu != null)
		{
			UILayer layer = GetLayer(orCreateMenu.m_layer);
			if (layer != null)
			{
				layer.AddToLayer(orCreateMenu);
				RecalculateVisibility();
				return orCreateMenu;
			}
		}
		return (UIMenuController)(object)new NullReferenceException();
	}

	public T Open<T>(UIMenuController.Delegate a_initDelegate) where T : UIMenuController
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
		object obj2 = default;
		object obj = obj2 + 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
		Type a_type = default;
		UIMenuController orCreateMenu = GetOrCreateMenu(a_type);
		if (a_initDelegate != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: a_initDelegate.invoke_impl (System.IntPtr) (should have been resolved before IL gen)");
		}
		if ((object)orCreateMenu != null)
		{
			UILayer layer = GetLayer(orCreateMenu.m_layer);
			if (layer != null)
			{
				layer.AddToLayer(orCreateMenu);
				RecalculateVisibility();
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
				T val = default;
				if ((object)val != null)
				{
					return val;
				}
				throw new InvalidCastException();
			}
		}
		return (T)(object)new NullReferenceException();
	}

	public unsafe bool IsMenuActive(Type a_menuTypeType, bool a_checkTransitioning = false)
	{
		//IL_0014: Expected Obj, but got I4
		//IL_001c: Expected VT, but got Ref
		List<UILayer>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			List<UILayer>.Enumerator enumerator2 = (List<UILayer>.Enumerator)(&enumerator);
			throw new NullReferenceException();
		}
		return false;
	}

	public unsafe bool IsMenuActive(Type a_menuTypeType, int a_bindId, bool a_checkTransitioning = false)
	{
		//IL_003a: Expected Obj, but got I4
		//IL_0042: Expected VT, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F2A437]");
		bool flag = (nint)0 != 0;
		int num2 = default;
		int num = num2;
		List<UILayer>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			List<UILayer>.Enumerator enumerator2 = (List<UILayer>.Enumerator)(&enumerator);
			throw new NullReferenceException();
		}
		return false;
	}

	public UIMenuController GetTopInstance(Type a_type)
	{
		//IL_003f: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BCE0");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v39 @ rax_v2+C0]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v39 @ rax_v2+C0]");
				UIMenuController menu = ((UIRegistry)0).GetMenu(a_type);
				if ((object)menu != null)
				{
					UILayer layer = GetLayer(menu.m_layer);
					if (layer != null)
					{
						bool a_removeFromList = default;
						bool firstLoadedMenuOfType = layer.GetFirstLoadedMenuOfType(a_type, menu, out var a_menuController, a_removeFromList);
						UIMenuController result = a_menuController;
						if (!firstLoadedMenuOfType)
						{
							result = null;
						}
						return result;
					}
				}
			}
		}
		return (UIMenuController)(object)new NullReferenceException();
	}

	public T GetTopInstance<T>() where T : UIMenuController
	{
		//IL_003d: Expected Obj, but got I
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Expected Obj, but got Unknown
		//IL_009a: Expected Obj, but got I
		//IL_00f6: Expected Obj, but got I
		//IL_0103: Expected I, but got Obj
		//IL_010e: Expected Obj, but got I
		//IL_014e: Expected Obj, but got I
		//IL_0181: Expected Obj, but got I
		//IL_019b: Expected Obj, but got I4
		//IL_022b: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v108 @ rdx_v1 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25150]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
		object obj2 = default;
		obj = obj2 + 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
		Type type = default;
		Type a_type = type;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BCE0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v128 @ rax_v4+C0]");
		UIMenuController menu = ((UIRegistry)0).GetMenu(a_type);
		UILayer layer = GetLayer(menu.m_layer);
		bool a_removeFromList = default;
		if (!layer.GetFirstLoadedMenuOfType(a_type, menu, out var a_menuController, a_removeFromList))
		{
			return null;
		}
		Type type2 = (Type)0;
		bool flag = (object)a_menuController == null;
		T result = null;
		if (flag)
		{
			goto IL_02b1;
		}
		nint num = (nint)a_menuController;
		if (RuntimeTypeHandle.type_is_assignable_from((Type)0, (Type)(object)a_menuController))
		{
			goto IL_012b;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v225 @ rbp_v6 (Il2CppClass<Core.UI.UIMenuController>)+136]");
		object obj3 = (nint)0 & (nint)0x10;
		if (obj3 != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v212 @ rbx_v8 (System.Type)+118]");
			object obj4 = (nint)0 & (nint)0x20;
			bool flag2 = obj4 == null;
			object obj5 = !flag2;
			if (obj5 == null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v212 @ rbx_v8 (System.Type)+2A]");
				if ((nint)0 != 19)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v212 @ rbx_v8 (System.Type)+2A]");
					if ((nint)0 != 30)
					{
						goto IL_027a;
					}
				}
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v212 @ rbx_v8 (System.Type)+70]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v212 @ rbx_v8 (System.Type)+70]");
				object obj6 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v453 @ rax_v19+28]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804BBF00");
					object obj7 = default;
					if (obj7 != null)
					{
						goto IL_012b;
					}
				}
			}
			goto IL_027a;
		}
		goto IL_02f9;
		IL_02b1:
		return result;
		IL_012b:
		return (T)a_menuController;
		IL_027a:
		nint num2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25080]");
		bool flag3 = num2 != 0;
		UIMenuController uIMenuController = null;
		if (!flag3)
		{
			uIMenuController = a_menuController;
		}
		bool flag4 = (object)uIMenuController == null;
		result = (T)uIMenuController;
		if (!flag4)
		{
			goto IL_02b1;
		}
		goto IL_02f9;
		IL_02f9:
		return (T)(object)new InvalidCastException();
	}

	public void CloseTopInstance<T>() where T : UIMenuController
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
		object obj2 = default;
		object obj = obj2 + 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
		Type a_menuType = default;
		CloseTopInstance(a_menuType);
	}

	public unsafe void CloseTopInstance(Type a_menuType)
	{
		//IL_0013: Expected Obj, but got I4
		//IL_001b: Expected VT, but got Ref
		List<UILayer>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			List<UILayer>.Enumerator enumerator2 = (List<UILayer>.Enumerator)(&enumerator);
			throw new NullReferenceException();
		}
	}

	public unsafe void CloseMenusForCinematic()
	{
		//IL_0013: Expected Obj, but got I4
		//IL_0025: Expected VT, but got Ref
		object obj = 0;
		List<UILayer>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			UILayer uILayer = null;
			List<UILayer>.Enumerator enumerator2 = (List<UILayer>.Enumerator)(&enumerator);
			throw new NullReferenceException();
		}
		if (obj != null)
		{
			RecalculateVisibility();
		}
	}

	public unsafe bool HasOpenCinematicLayers()
	{
		//IL_0013: Expected Obj, but got I4
		//IL_001b: Expected VT, but got Ref
		List<UILayer>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			List<UILayer>.Enumerator enumerator2 = (List<UILayer>.Enumerator)(&enumerator);
			throw new NullReferenceException();
		}
		return false;
	}

	private void CloseMenuInternal(UILayer a_layer, UIMenuController a_view)
	{
		//IL_00b8: Expected Obj, but got I4
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Expected Obj, but got Unknown
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Expected Obj, but got Unknown
		//IL_0134: Expected Obj, but got I
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Expected Obj, but got Unknown
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Expected Obj, but got Unknown
		a_layer.RemoveFromLayer(a_view, out var a_wasLayerMenu);
		a_view.OnCloseMenuInternal();
		a_view.Deactivate(a_saveDesiredState: false);
		if (!a_wasLayerMenu)
		{
			return;
		}
		UILayerDef def = a_layer.Def;
		if (!def.CloseAllOnLayerMenuClose)
		{
			return;
		}
		List<UIMenuController> menus = a_layer.Menus;
		bool flag = (nint)a_layer.Menus < 0;
		object obj = menus._size - 1;
		if (flag)
		{
			return;
		}
		object obj2 = obj * 8;
		object obj3 = obj2 + 32;
		while (true)
		{
			List<UIMenuController> menus2 = a_layer.Menus;
			if ((nint)obj >= menus2._size)
			{
				break;
			}
			UIMenuController[] items = menus2._items;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v60 @ r14_v8+v70 @ r8_v8 (Core.UI.UIMenuController[])]");
			CloseMenuInternal(a_layer, (UIMenuController)0);
			object obj4 = obj - 1;
			obj3 -= 8;
			bool flag2 = (nint)obj >= items.Length;
			obj = obj4;
			if (!flag2)
			{
				return;
			}
		}
		System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
	}

	public void DeferredClose(UIMenuController a_view)
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180052460");
		m_hasDeferredCloses = true;
	}

	public void Close(UIMenuController a_view)
	{
		UILayer layer = GetLayer(a_view.m_layer);
		CloseMenuInternal(layer, a_view);
		RecalculateVisibility();
		m_closedThisFrame = true;
	}

	private bool CloseAll(UILayer a_layer, bool a_onlyCloseParentLayer = false)
	{
		//IL_01ce: Expected Obj, but got I4
		//IL_01e8: Expected Obj, but got I4
		//IL_00ab: Expected Obj, but got I4
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Expected Obj, but got Unknown
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Expected Obj, but got Unknown
		//IL_0127: Expected Obj, but got I
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Expected Obj, but got Unknown
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Expected Obj, but got Unknown
		UIMenuController layerMenuInstance = a_layer.LayerMenuInstance;
		bool flag = (object)a_layer.LayerMenuInstance == null;
		bool flag2 = false;
		if (!flag)
		{
			bool flag3 = ((UnityEngine.Object)layerMenuInstance).m_CachedPtr == (IntPtr)0;
			flag2 = false;
			if (!flag3)
			{
				CloseMenuInternal(a_layer, a_layer.LayerMenuInstance);
				flag2 = true;
			}
		}
		object obj = a_onlyCloseParentLayer & flag2;
		bool flag4 = obj == null;
		object obj2 = !flag4;
		if (obj2 == null)
		{
			List<UIMenuController> menus = a_layer.Menus;
			bool flag5 = (nint)a_layer.Menus < 0;
			object obj3 = menus._size - 1;
			if (!flag5)
			{
				object obj4 = obj3 * 8;
				object obj5 = obj4 + 32;
				bool flag6;
				bool result = default;
				do
				{
					List<UIMenuController> menus2 = a_layer.Menus;
					if ((nint)obj3 < menus2._size)
					{
						UIMenuController[] items = menus2._items;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v72 @ r14_v9+v85 @ r8_v8 (Core.UI.UIMenuController[])]");
						CloseMenuInternal(a_layer, (UIMenuController)0);
						object obj6 = obj3 - 1;
						obj5 -= 8;
						flag6 = (nint)obj3 >= items.Length;
						flag2 = true;
						obj3 = obj6;
						continue;
					}
					System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
					return result;
				}
				while (flag6);
			}
			return flag2;
		}
		return true;
	}

	private unsafe void RecalculateVisibility()
	{
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Expected Ref, but got Unknown
		//IL_025b: Expected Obj, but got I4
		//IL_0264: Unknown result type (might be due to invalid IL or missing references)
		//IL_0269: Expected Obj, but got Unknown
		//IL_02cc: Expected Obj, but got I
		//IL_02de: Expected Obj, but got I4
		//IL_0357: Unknown result type (might be due to invalid IL or missing references)
		//IL_035c: Expected Obj, but got Unknown
		//IL_0375: Expected Obj, but got I4
		//IL_088e: Expected Obj, but got I4
		//IL_08a8: Expected Obj, but got I4
		//IL_0349: Expected Obj, but got I
		//IL_053e: Expected VT, but got Ref
		//IL_05b6: Expected Obj, but got I4
		//IL_05be: Expected VT, but got Ref
		//IL_09b6: Expected I, but got Obj
		//IL_078a: Invalid comparison between VT and I4
		//IL_09fb: Expected Obj, but got I
		//IL_066b: Expected I, but got Obj
		//IL_0683: Expected I, but got Obj
		//IL_06ae: Expected I, but got Obj
		//IL_06e5: Expected I, but got Obj
		//IL_0757: Expected Obj, but got I
		List<UIMenuController> oldViewCache = m_oldViewCache;
		int version = oldViewCache._version + 1;
		oldViewCache._version = version;
		oldViewCache._size = 0;
		if (oldViewCache._size > 0)
		{
			Array.Clear(oldViewCache._items, 0, oldViewCache._size);
		}
		List<object> oldViewCache2 = (List<object>)(object)m_oldViewCache;
		((List<object>)(object)m_oldViewCache).InsertRange(oldViewCache2._size, (IEnumerable<object>)m_activeViewCache);
		List<UIMenuController> activeViewCache = m_activeViewCache;
		int version2 = activeViewCache._version + 1;
		activeViewCache._version = version2;
		activeViewCache._size = 0;
		if (activeViewCache._size > 0)
		{
			Array.Clear(activeViewCache._items, 0, activeViewCache._size);
		}
		List<UILayer> layers = m_layers;
		ref List<UIMenuController> a_viewMenus = ref *(List<UIMenuController>*)(this + 120);
		int a_layerIndex = layers._size - 1;
		GetMenusForLayer(a_layerIndex, ref a_viewMenus);
		List<UIMenuController> newViewCache = m_newViewCache;
		int version3 = newViewCache._version + 1;
		newViewCache._version = version3;
		newViewCache._size = 0;
		if (newViewCache._size > 0)
		{
			Array.Clear(newViewCache._items, 0, newViewCache._size);
		}
		List<object> newViewCache2 = (List<object>)(object)m_newViewCache;
		IEnumerable<object> activeViewCache2 = m_activeViewCache;
		((List<object>)(object)m_newViewCache).InsertRange(newViewCache2._size, (IEnumerable<object>)m_activeViewCache);
		List<UIMenuController> newViewCache3 = m_newViewCache;
		bool flag = (nint)m_newViewCache < 0;
		int num = newViewCache3._size - 1;
		if (!flag)
		{
			object obj = num * 8;
			object obj2 = obj + 32;
			while (true)
			{
				List<UIMenuController> oldViewCache3 = m_oldViewCache;
				List<UIMenuController> newViewCache4 = m_newViewCache;
				if (num >= newViewCache4._size)
				{
					break;
				}
				UIMenuController[] items = newViewCache4._items;
				UIMenuController[] items2 = oldViewCache3._items;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v142 @ rdx_v49 (Core.UI.UIMenuController[])+v122 @ rsi_v15]");
				int num2 = Array.IndexOf((object[])items2, (object)0, 0, oldViewCache3._size);
				object obj3 = num2 - -1;
				bool flag2 = (nint)obj3 < 0;
				bool flag3 = num2 == -1;
				activeViewCache2 = null;
				if (!flag3)
				{
					m_oldViewCache.RemoveAt(num2);
					flag2 = (nint)m_newViewCache < 0;
					m_newViewCache.RemoveAt(num);
					activeViewCache2 = (IEnumerable<object>)0;
				}
				obj2 -= 8;
				num--;
				object obj4 = !flag2;
				if (obj4 != null)
				{
					continue;
				}
				goto IL_081d;
			}
			System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
			UIBehaviour uIBehaviour = null;
			goto IL_080d;
		}
		goto IL_081d;
		IL_09c4:
		nint num3;
		bool flag4 = ((List<UIMenuController>.Enumerator*)num3)->MoveNext();
		bool flag5;
		if (!flag5)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180016CB0");
			return;
		}
		if (m_timeHandle <= (object)0)
		{
			StateHandler.HandleId timeHandle = StateHandler.HandleId.Create();
			m_timeHandle = timeHandle;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v199 @ rax_v62 (System.Boolean)+50]");
		((StateHandler<bool>)0).Set(m_timeHandle, a_value: true);
		return;
		IL_081d:
		List<UIMenuController>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			UIBehaviour uIBehaviour = null;
			goto IL_080d;
		}
		UIMenuController currentFocus = GetCurrentFocus();
		UIMenuController focusMenu = m_focusMenu;
		bool flag6 = (object)m_focusMenu == null;
		bool flag7 = (object)currentFocus == null;
		object obj5 = flag7 & flag6;
		bool flag8 = obj5 == null;
		object obj6 = !flag8;
		bool flag10;
		if (obj6 == null)
		{
			if ((object)currentFocus != null)
			{
				if ((object)m_focusMenu != null)
				{
					object obj7 = (object)m_focusMenu - (object)currentFocus;
					bool flag9 = obj7 == null;
					flag10 = !flag9;
				}
				else
				{
					bool flag11 = ((UnityEngine.Object)currentFocus).m_CachedPtr == (IntPtr)0;
					flag10 = !flag11;
				}
			}
			else
			{
				bool flag12 = ((UnityEngine.Object)focusMenu).m_CachedPtr == (IntPtr)0;
				flag10 = !flag12;
			}
		}
		else
		{
			flag10 = false;
		}
		if (flag10)
		{
			UIMenuController focusMenu2 = m_focusMenu;
			bool flag14;
			if ((object)m_focusMenu != null)
			{
				bool flag13 = ((UnityEngine.Object)focusMenu2).m_CachedPtr == (IntPtr)0;
				flag14 = !flag13;
			}
			else
			{
				flag14 = false;
			}
			if (flag14)
			{
				UIMenuController focusMenu3 = m_focusMenu;
				if (focusMenu3.m_focus == UIBehaviour.EState.True)
				{
					focusMenu3.m_focus = UIBehaviour.EState.False;
					focusMenu3.OnFocusClearedInternal();
				}
			}
			m_focusMenu = currentFocus;
		}
		List<UIMenuController>.Enumerator enumerator2 = default;
		if (enumerator2.MoveNext())
		{
			UIBehaviour uIBehaviour2 = null;
			List<UIMenuController>.Enumerator enumerator3 = (List<UIMenuController>.Enumerator)(&enumerator2);
			throw new NullReferenceException();
		}
		List<UIMenuController>.Enumerator enumerator4 = default;
		if (enumerator4.MoveNext())
		{
			object obj8 = 0;
			List<UIMenuController>.Enumerator enumerator3 = (List<UIMenuController>.Enumerator)(&enumerator4);
			throw new NullReferenceException();
		}
		flag5 = false;
		UIMenuController focusMenu4 = m_focusMenu;
		bool flag15 = (object)m_focusMenu == null;
		num3 = (nint)typeof(UnityEngine.Object);
		if (!flag15)
		{
			bool flag16 = ((UnityEngine.Object)focusMenu4).m_CachedPtr == (IntPtr)0;
			num3 = (nint)typeof(UnityEngine.Object);
			if (!flag16)
			{
				nint num4 = (nint)m_focusMenu;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v198 @ rax_v70 (Il2CppClass<UnityEngine.Object>)+B8]");
				bool flag17 = (nint)0 == 2;
				num3 = (nint)typeof(UnityEngine.Object);
				if (!flag17)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v198 @ rax_v70 (Il2CppClass<UnityEngine.Object>)+20]");
					bool flag18 = (nint)0 != 4;
					num3 = (nint)typeof(UnityEngine.Object);
					if (!flag18)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v198 @ rax_v70 (Il2CppClass<UnityEngine.Object>)+B8]");
						if ((nint)0 != 1)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v198 @ rax_v70 (Il2CppClass<UnityEngine.Object>)+B8]");
							bool flag19 = (nint)0 != 0;
							num3 = num4;
							if (flag19)
							{
								goto IL_09c4;
							}
						}
						_ = 2;
						object obj9 = num4;
						Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v1884 @ rdx_v34+4A8] (should have been resolved before IL gen)");
						num3 = num4;
					}
				}
			}
		}
		goto IL_09c4;
		IL_080d:
		throw new NullReferenceException();
	}

	private UIMenuController GetCurrentFocus()
	{
		//IL_0022: Expected VT, but got I4
		//IL_002b: Expected VT, but got I4
		//IL_00e5: Expected Obj, but got I
		//IL_011a: Expected Obj, but got I
		//IL_033a: Expected Obj, but got I
		List<UILayer> layers = m_layers;
		bool flag = m_layers == null;
		UIStack uIStack = this;
		if (!flag)
		{
			nint num = layers._size - 1;
			List<UIMenuController>.Enumerator enumerator = (List<UIMenuController>.Enumerator)0;
			List<UIMenuController>.Enumerator enumerator2 = (List<UIMenuController>.Enumerator)0;
			uIStack = this;
			object obj3 = default;
			object obj4 = default;
			object obj5 = default;
			List<UIMenuController>.Enumerator enumerator3 = default;
			object obj6 = default;
			UIMenuController result2 = default;
			while (true)
			{
				UIMenuController result;
				if (num >= 0)
				{
					List<UILayer> layers2 = m_layers;
					if (m_layers == null)
					{
						break;
					}
					if (num < layers2._size)
					{
						uIStack = (UIStack)(object)layers2._items;
						if (layers2._items == null)
						{
							break;
						}
						if (num < (nint)uIStack.m_deferredClose)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v269 @ rcx_v9 (Core.UI.UIStack)+20+v113 @ rbx_v8 (Il2CppMethodInfo)*8]");
							object obj = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v269 @ rcx_v9 (Core.UI.UIStack)+20+v113 @ rbx_v8 (Il2CppMethodInfo)*8]");
							if ((nint)0 == 0)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v119 @ rax_v16+10]");
							object obj2 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v119 @ rax_v16+10]");
							if ((nint)0 == 0)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v120 @ rax_v17+44]");
							if ((nint)0 != 0)
							{
								goto IL_0367;
							}
							uIStack = (UIStack)(object)m_layers;
							if (m_layers == null)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180005D50");
							if (obj3 == null)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v121 @ rax_v19+38]");
							if ((nint)0 == 0)
							{
								break;
							}
							while (enumerator.MoveNext())
							{
								uIStack = (UIStack)(object)m_activeViewCache;
								if (m_activeViewCache != null)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800524D0");
									if (obj4 == null)
									{
										continue;
									}
									goto IL_0233;
								}
								throw new NullReferenceException();
							}
							uIStack = (UIStack)(object)m_layers;
							if (m_layers == null)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180005D50");
							if (obj5 == null)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v122 @ rax_v28+20]");
							nint num2 = 0;
							uIStack = (UIStack)(object)typeof(UnityEngine.Object);
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v122 @ rax_v28+20]");
							bool flag2 = (nint)0 == 0;
							UIMenuController uIMenuController = null;
							enumerator = enumerator3;
							enumerator2 = enumerator3;
							if (flag2)
							{
								goto IL_0367;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v252 @ rdi_v7 (Il2CppMethodInfo)+10]");
							bool flag3 = (nint)0 == 0;
							uIMenuController = null;
							enumerator = enumerator3;
							enumerator2 = enumerator3;
							uIStack = (UIStack)(object)typeof(UnityEngine.Object);
							if (flag3)
							{
								goto IL_0367;
							}
							uIStack = (UIStack)(object)m_activeViewCache;
							if (m_activeViewCache == null)
							{
								break;
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800524D0");
							bool flag4 = obj6 == null;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v122 @ rax_v28+20]");
							result = (UIMenuController)0;
							uIMenuController = null;
							enumerator = enumerator3;
							enumerator2 = enumerator3;
							if (flag4)
							{
								goto IL_0367;
							}
							goto IL_0362;
						}
						throw new IndexOutOfRangeException();
					}
					System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
					return result2;
				}
				return null;
				IL_0367:
				num--;
				continue;
				IL_0233:
				result = null;
				goto IL_0362;
				IL_0362:
				return result;
			}
		}
		throw new NullReferenceException();
	}

	private void GetMenus(ref List<UIMenuController> a_viewMenus)
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 43 Invalid \"Jump target not found in method: 0x180D4C080\"");
		throw new NullReferenceException();
	}

	private void GetMenusForLayer(int a_layerIndex, ref List<UIMenuController> a_viewMenus)
	{
		//IL_000e: Expected Obj, but got I4
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Expected Obj, but got Unknown
		//IL_0086: Expected Obj, but got I
		//IL_0192: Expected Obj, but got I4
		//IL_019b: Expected Obj, but got I4
		//IL_02c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c9: Expected Obj, but got Unknown
		//IL_02e3: Expected Obj, but got I4
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Expected Obj, but got Unknown
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Expected Obj, but got Unknown
		//IL_00db: Expected I4, but got Obj
		//IL_02fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ff: Expected Obj, but got Unknown
		//IL_0387: Expected Obj, but got I4
		//IL_014a: Expected Obj, but got I4
		//IL_029e: Expected Obj, but got I4
		//IL_0254: Unknown result type (might be due to invalid IL or missing references)
		//IL_0259: Expected Obj, but got Unknown
		//IL_0262: Unknown result type (might be due to invalid IL or missing references)
		//IL_0267: Expected Obj, but got Unknown
		int num = default;
		object obj = num * 8;
		object obj2 = obj + 32;
		UIStack uIStack = this;
		int num2 = num;
		while (true)
		{
			if (num2 < 0)
			{
				return;
			}
			List<UILayer> layers = uIStack.m_layers;
			if (num2 >= layers._size)
			{
				break;
			}
			UILayer[] items = layers._items;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v196 @ rsi_v7 (Core.UI.UILayer[])+v76 @ r13_v3]");
			UILayer uILayer = (UILayer)0;
			UIMenuController layerMenuInstance = uILayer.LayerMenuInstance;
			if ((object)uILayer.LayerMenuInstance != null && ((UnityEngine.Object)layerMenuInstance).m_CachedPtr != (IntPtr)0)
			{
				num = (int)uILayer.LayerMenuInstance;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180052460");
			}
			if (!uILayer.HasLayerMenu)
			{
				goto IL_0159;
			}
			UIMenuController layerMenuInstance2 = uILayer.LayerMenuInstance;
			bool flag = (object)uILayer.LayerMenuInstance == null;
			object obj3 = 0;
			if (!flag)
			{
				bool flag2 = ((UnityEngine.Object)layerMenuInstance2).m_CachedPtr == (IntPtr)0;
				obj3 = 0;
				if (!flag2)
				{
					goto IL_0159;
				}
			}
			goto IL_0396;
			IL_0159:
			List<UIMenuController> menus = uILayer.Menus;
			bool flag3 = (nint)uILayer.Menus < 0;
			object obj4 = menus._size - 1;
			obj3 = 0;
			if (!flag3)
			{
				object obj5 = obj4 * 8;
				object obj6 = obj5 + 32;
				while (true)
				{
					List<UIMenuController> menus2 = uILayer.Menus;
					if ((nint)obj4 >= menus2._size)
					{
						break;
					}
					UIMenuController[] items2 = menus2._items;
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180052460");
					UILayerDef def = uILayer.Def;
					bool onlyDisplayTop = def.OnlyDisplayTop;
					object obj7 = obj6;
					if (!onlyDisplayTop)
					{
						obj4--;
						obj7 = obj6 - 8;
						bool flag4 = (def.OnlyDisplayTop ? 1 : 0) >= (false ? 1 : 0);
						obj6 = obj7;
						if (flag4)
						{
							continue;
						}
					}
					goto IL_0295;
				}
				break;
			}
			goto IL_0396;
			IL_0295:
			obj3 = 1;
			uIStack = this;
			goto IL_0396;
			IL_0396:
			UILayerDef def2 = uILayer.Def;
			num2--;
			object obj8 = def2.HideOtherLayersWhenActive & obj3;
			bool flag5 = obj8 == null;
			object obj9 = !flag5;
			if (obj9 == null)
			{
				obj2 -= 8;
				continue;
			}
			uIStack.GetAlwaysActiveMenusForLayer(num2, ref a_viewMenus);
			return;
		}
		System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
	}

	private void GetAlwaysActiveMenusForLayer(int a_layerIndex, ref List<UIMenuController> a_viewMenus)
	{
		//IL_000e: Expected Obj, but got I4
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Expected Obj, but got Unknown
		//IL_008e: Expected Obj, but got I
		//IL_00a3: Expected Obj, but got I
		//IL_0381: Unknown result type (might be due to invalid IL or missing references)
		//IL_0386: Expected Obj, but got Unknown
		//IL_00dd: Expected Obj, but got I
		//IL_01ce: Expected Obj, but got I
		//IL_0200: Expected Obj, but got I
		//IL_017a: Expected Obj, but got I
		//IL_021f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0224: Expected Obj, but got Unknown
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0232: Expected Obj, but got Unknown
		//IL_0425: Expected Obj, but got I
		//IL_027e: Expected Obj, but got I
		//IL_029d: Expected Obj, but got I
		//IL_02f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f8: Expected Obj, but got Unknown
		//IL_0301: Unknown result type (might be due to invalid IL or missing references)
		//IL_0306: Expected Obj, but got Unknown
		//IL_030f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0314: Expected Obj, but got Unknown
		int num = default;
		object obj = num * 8;
		object obj2 = obj + 32;
		int num2 = num;
		UIStack uIStack = this;
		int num3 = num;
		object obj7 = default;
		while (true)
		{
			if (num2 < 0)
			{
				return;
			}
			List<UILayer> layers = uIStack.m_layers;
			if (num3 >= layers._size)
			{
				break;
			}
			UILayer[] items = layers._items;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ r13_v3+v171 @ rbp_v5 (Core.UI.UILayer[])]");
			object obj3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rbp_v7+10]");
			object obj4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v302 @ rax_v11+40]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rbp_v7+20]");
				object obj5 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rbp_v7+20]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v166 @ rbx_v7+10]");
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rbp_v7+20]");
						num = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180052460");
					}
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rbp_v7+28]");
				bool flag = (nint)0 == 0;
				object obj6 = obj7;
				object obj8;
				if (!flag)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rbp_v7+20]");
					obj8 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rbp_v7+20]");
					if ((nint)0 == 0)
					{
						goto IL_035c;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v33 @ rbx_v6+10]");
					bool flag2 = (nint)0 == 0;
					obj6 = obj7;
					if (flag2)
					{
						goto IL_035c;
					}
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rbp_v7+38]");
				object obj9 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rbp_v7+38]");
				bool flag3 = (nint)0 < (nint)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v167 @ rbx_v9+18]");
				obj8 = -1;
				obj7 = obj6;
				if (!flag3)
				{
					object obj10 = obj8 * 8;
					object obj11 = obj10 + 32;
					object obj12 = obj8;
					object obj13 = obj8;
					while (true)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rbp_v7+38]");
						object obj14 = 0;
						object obj15 = obj13;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v305 @ rax_v21+18]");
						if ((nint)obj15 >= 0)
						{
							break;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v305 @ rax_v21+10]");
						object obj16 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180052460");
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rbp_v7+10]");
						object obj17 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v306 @ rax_v23+41]");
						bool flag4 = (nint)0 != 0;
						object obj18 = obj11;
						object obj19 = obj12;
						obj8 = obj13;
						obj7 = obj6;
						if (!flag4)
						{
							obj8 = obj13 - 1;
							obj18 = obj11 - 8;
							obj19 = obj12 - 1;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v306 @ rax_v23+41]");
							bool flag5 = (nint)0 >= (nint)0;
							obj7 = obj6;
							obj11 = obj18;
							obj12 = obj19;
							obj13 = obj8;
							if (flag5)
							{
								continue;
							}
						}
						goto IL_035c;
					}
					break;
				}
			}
			goto IL_035c;
			IL_035c:
			num3--;
			num2--;
			obj2 -= 8;
			uIStack = this;
		}
		System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
		throw new NullReferenceException();
	}

	private UIMenuController GetOrCreateMenu(Type a_type)
	{
		//IL_003f: Expected Obj, but got I
		//IL_0242: Expected Obj, but got I4
		//IL_025c: Expected Obj, but got I4
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BCE0");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v43 @ rax_v2+C0]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v43 @ rax_v2+C0]");
				UIMenuController menu = ((UIRegistry)0).GetMenu(a_type);
				if ((object)menu != null)
				{
					UILayer layer = GetLayer(menu.m_layer);
					if (layer != null)
					{
						bool a_removeFromList = default;
						UIMenuController uIMenuController;
						if (!layer.GetFirstLoadedMenuOfType(a_type, menu, out var a_menuController, a_removeFromList))
						{
							uIMenuController = layer.Instantiate(menu);
							UIMenuController layerMenuInstance = layer.LayerMenuInstance;
							bool flag = (object)layer.LayerMenuInstance == null;
							bool flag2 = (object)uIMenuController == null;
							object obj2 = flag2 & flag;
							bool flag3 = obj2 == null;
							object obj3 = !flag3;
							UIMenuController a_parent = null;
							if (obj3 == null)
							{
								bool flag4;
								if ((object)layer.LayerMenuInstance != null)
								{
									if ((object)uIMenuController != null)
									{
										object obj4 = (object)uIMenuController - (object)layer.LayerMenuInstance;
										flag4 = obj4 == null;
									}
									else
									{
										flag4 = ((UnityEngine.Object)layerMenuInstance).m_CachedPtr == (IntPtr)0;
									}
								}
								else
								{
									if ((object)uIMenuController == null)
									{
										goto IL_01d8;
									}
									flag4 = ((UnityEngine.Object)uIMenuController).m_CachedPtr == (IntPtr)0;
								}
								a_parent = null;
								if (!flag4)
								{
									a_parent = layer.LayerMenuInstance;
								}
							}
							if ((object)uIMenuController == null)
							{
								goto IL_01d8;
							}
							uIMenuController.OnMenuCreated(this, a_parent);
						}
						else
						{
							uIMenuController = a_menuController;
						}
						return uIMenuController;
					}
				}
			}
		}
		goto IL_01d8;
		IL_01d8:
		return (UIMenuController)(object)new NullReferenceException();
	}

	public UIMenuController GetFirstChild(UILayerDef a_layer)
	{
		//IL_004c: Expected Obj, but got I4
		//IL_0095: Expected Obj, but got I4
		UILayer layer = GetLayer(a_layer);
		List<UIMenuController> menus = layer.Menus;
		if (menus._size != 0)
		{
			object obj = menus._size - 1;
			if ((nint)obj < menus._size)
			{
				UIMenuController[] items = menus._items;
				object obj2 = menus._size - 1;
				return items[obj2];
			}
			System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
			UIMenuController result = default;
			return result;
		}
		return null;
	}

	public bool HasFocus(UIMenuController a_menu)
	{
		//IL_011e: Expected Obj, but got I4
		//IL_0138: Expected Obj, but got I4
		//IL_00dd: Expected I4, but got Obj
		UIMenuController focusMenu = m_focusMenu;
		bool flag = (object)m_focusMenu == null;
		bool flag2 = (object)a_menu == null;
		object obj = flag2 & flag;
		bool flag3 = obj == null;
		object obj2 = !flag3;
		if (obj2 == null)
		{
			if ((object)a_menu != null)
			{
				if ((object)m_focusMenu != null)
				{
					object obj3 = (object)m_focusMenu - (object)a_menu;
					return obj3 == null;
				}
				return ((UnityEngine.Object)a_menu).m_CachedPtr == (IntPtr)0;
			}
			if ((object)m_focusMenu != null)
			{
				return ((UnityEngine.Object)focusMenu).m_CachedPtr == (IntPtr)0;
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}
		return true;
	}

	public unsafe void OnStateChange(IState a_new)
	{
		//IL_0013: Expected Obj, but got I4
		//IL_0025: Expected VT, but got Ref
		object obj = 0;
		List<UILayer>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			UILayer uILayer = null;
			List<UILayer>.Enumerator enumerator2 = (List<UILayer>.Enumerator)(&enumerator);
			throw new NullReferenceException();
		}
		if (obj != null)
		{
			RecalculateVisibility();
		}
	}
}
