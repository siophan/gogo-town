using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Core.Audio;
using Core.Cameras;
using Core.Common;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Options;
using Core.Player;
using Core.States;
using Core.UI.Menus;
using Core.UI.Menus.ChatHUD;
using Core.UI.Prompts;
using Core.Utils;
using Cpp2ILInjected;
using DG.Tweening;
using DG.Tweening.Core;
using DG.Tweening.Core.Enums;
using DG.Tweening.Plugins.Options;
using UnityEngine;
using UnityEngine.Bindings;
using UnityEngine.UI;

namespace Core.UI;

public class UIManager : SingletonManager<UIManager>
{
	private sealed class <DoPreloadInternal>d__53(int <>1__state) : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int <>1__state = <>1__state;

		private object <>2__current;

		public UIManager <>4__this;

		object IEnumerator<object>.Current => <>2__current;

		object IEnumerator.Current => <>2__current;

		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			//IL_0014: Expected I4, but got I8
			//IL_0133: Expected I4, but got I8
			//IL_022d: Expected I4, but got Obj
			UIManager uIManager = <>4__this;
			if (<>1__state == 0)
			{
				<>1__state = -1;
				if ((object)<>4__this != null && (object)uIManager.m_rootCanvas != null)
				{
					CanvasScaler component = uIManager.m_rootCanvas.GetComponent<CanvasScaler>();
					if ((object)component != null)
					{
						uIManager.m_defaultUIResolution = component.m_ReferenceResolution;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v105 @ rax_v28 (UnityEngine.UI.CanvasScaler)+30]");
						_ = 0;
						UIRegistry registry = new UIRegistry();
						uIManager.m_registry = registry;
						if (uIManager.m_registry != null)
						{
							uIManager.m_registry.Preload(uIManager.m_addressableMenuLabel);
							goto IL_0152;
						}
					}
				}
			}
			else
			{
				if (<>1__state != 1)
				{
					goto IL_0211;
				}
				<>1__state = -1;
				if ((object)<>4__this != null)
				{
					goto IL_0152;
				}
			}
			goto IL_021f;
			IL_021f:
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
			IL_0211:
			return false;
			IL_0152:
			UIRegistry registry2 = uIManager.m_registry;
			if (uIManager.m_registry != null)
			{
				if (registry2.<Preloading>k__BackingField)
				{
					<>2__current = null;
					<>1__state = 1;
					return true;
				}
				UIStack primaryStack = new UIStack(ELocalPlayerId.Primary, uIManager.m_rootCanvas, a_isShared: true);
				uIManager.m_primaryStack = primaryStack;
				<>4__this.CreateStackForPlayer(ELocalPlayerId.Primary);
				goto IL_0211;
			}
			goto IL_021f;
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

	private Transform m_primaryContainer;

	private UILayerDef[] m_layerDefinitions;

	private Canvas m_rootCanvas;

	private Canvas m_playerUICanvasPrefab;

	private Transform m_playerCanvasContainer;

	private Transform[] m_testAreas;

	private CanvasGroup m_curtain;

	private string m_addressableMenuLabel;

	private SoundData m_hoverAudio;

	private SoundData m_submitAudio;

	private SoundData m_backAudio;

	private Material m_greyscaleMaterial;

	private UIStack m_primaryStack;

	private Dictionary<ELocalPlayerId, UIStack> m_playerStacks;

	private UIRegistry m_registry;

	private readonly UIPromptManager <PromptManager>k__BackingField;

	private Vector2 m_defaultUIResolution;

	private bool m_hideCoopIndicator;

	public UIRegistry Registry => m_registry;

	public UIPromptManager PromptManager => <PromptManager>k__BackingField;

	public UILayerDef[] LayerDefinitions => m_layerDefinitions;

	public Transform PrimaryContainer => m_primaryContainer;

	public Canvas PrimaryCanvas => m_rootCanvas;

	public UIStack PrimaryStack => m_primaryStack;

	public Dictionary<ELocalPlayerId, UIStack> PlayerStacks => m_playerStacks;

	public Material GreyscaleMaterial => m_greyscaleMaterial;

	public Vector2 DefaultUIResolution
	{
		get
		{
			Vector2 result = default;
			return result;
		}
	}

	public bool CanPause
	{
		get
		{
			//IL_01b3: Expected I4, but got Obj
			//IL_00e2: Expected Obj, but got I
			//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f0: Expected Obj, but got Unknown
			//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
			//IL_0103: Expected Obj, but got Unknown
			bool flag;
			if (m_primaryStack != null)
			{
				bool canPause = m_primaryStack.CanPause;
				flag = canPause;
			}
			else
			{
				flag = false;
			}
			Dictionary<ELocalPlayerId, UIStack>.ValueCollection values = m_playerStacks.Values;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ rax_v20 (System.Collections.Generic.Dictionary`2<Core.Input.Wrapper.ELocalPlayerId, Core.UI.UIStack>+ValueCollection<Core.Input.Wrapper.ELocalPlayerId, Core.UI.UIStack>)+10]");
			if ((nint)0 != 0)
			{
				UIStack uIStack = null;
				object obj = default;
				object obj2 = default;
				object obj4 = default;
				UIStack uIStack2 = default;
				while (obj != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v113 @ stack_-28_v9+2C]");
					if (obj2 == null)
					{
						object obj3 = obj4;
						bool flag2;
						do
						{
							object obj5 = obj3;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v113 @ stack_-28_v9+20]");
							if ((nint)obj5 < 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v113 @ stack_-28_v9+18]");
								object obj6 = 0;
								obj4 = obj3 + 1;
								object obj7 = obj3 * 2;
								object obj8 = obj3 + obj7;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v132 @ r9_v11+20+v559 @ rcx_v16*8]");
								flag2 = (nint)0 < (nint)0;
								obj3 = obj4;
								continue;
							}
							return flag;
						}
						while (flag2);
						bool canPause2 = uIStack2.CanPause;
						flag &= canPause2;
						continue;
					}
					System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
					uIStack = null;
					break;
				}
				throw new NullReferenceException();
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}
	}

	public bool HasMouseInteraction
	{
		get
		{
			//IL_01b3: Expected I4, but got Obj
			//IL_00e2: Expected Obj, but got I
			//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f0: Expected Obj, but got Unknown
			//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
			//IL_0103: Expected Obj, but got Unknown
			bool flag;
			if (m_primaryStack != null)
			{
				bool hasMouseInteraction = m_primaryStack.HasMouseInteraction;
				flag = hasMouseInteraction;
			}
			else
			{
				flag = false;
			}
			Dictionary<ELocalPlayerId, UIStack>.ValueCollection values = m_playerStacks.Values;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ rax_v20 (System.Collections.Generic.Dictionary`2<Core.Input.Wrapper.ELocalPlayerId, Core.UI.UIStack>+ValueCollection<Core.Input.Wrapper.ELocalPlayerId, Core.UI.UIStack>)+10]");
			if ((nint)0 != 0)
			{
				UIStack uIStack = null;
				object obj = default;
				object obj2 = default;
				object obj4 = default;
				UIStack uIStack2 = default;
				while (obj != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v113 @ stack_-28_v9+2C]");
					if (obj2 == null)
					{
						object obj3 = obj4;
						bool flag2;
						do
						{
							object obj5 = obj3;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v113 @ stack_-28_v9+20]");
							if ((nint)obj5 < 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v113 @ stack_-28_v9+18]");
								object obj6 = 0;
								obj4 = obj3 + 1;
								object obj7 = obj3 * 2;
								object obj8 = obj3 + obj7;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v132 @ r9_v11+20+v559 @ rcx_v16*8]");
								flag2 = (nint)0 < (nint)0;
								obj3 = obj4;
								continue;
							}
							return flag;
						}
						while (flag2);
						bool hasMouseInteraction2 = uIStack2.HasMouseInteraction;
						flag |= hasMouseInteraction2;
						continue;
					}
					System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
					uIStack = null;
					break;
				}
				throw new NullReferenceException();
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}
	}

	public bool IsCoopIndicatorAllowed => !m_hideCoopIndicator;

	public SoundData HoverAudio => m_hoverAudio;

	public SoundData SubmitAudio => m_submitAudio;

	public SoundData BackAudio => m_backAudio;

	public override void OnGameExitInternal()
	{
		//IL_00a8: Expected Obj, but got I
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Expected Obj, but got Unknown
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Expected Obj, but got Unknown
		m_primaryStack.OnGameExit();
		Dictionary<ELocalPlayerId, UIStack>.ValueCollection values = m_playerStacks.Values;
		UIStack uIStack = null;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		UIStack uIStack2 = default;
		while (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v148 @ stack_-28_v4+2C]");
			if (obj2 == null)
			{
				object obj3 = obj4;
				bool flag;
				do
				{
					object obj5 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v148 @ stack_-28_v4+20]");
					if ((nint)obj5 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v148 @ stack_-28_v4+18]");
						object obj6 = 0;
						obj4 = obj3 + 1;
						object obj7 = obj3 * 2;
						object obj8 = obj3 + obj7;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v407 @ rax_v25+20+v404 @ rdx_v13*8]");
						flag = (nint)0 < (nint)0;
						obj3 = obj4;
						continue;
					}
					return;
				}
				while (flag);
				uIStack2.OnGameExit(a_close: true);
				continue;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			uIStack = null;
			break;
		}
		throw new NullReferenceException();
	}

	public unsafe void SetGreyscale(Image a_image, ref Material a_originalMaterial, bool a_isGreyscale)
	{
		//IL_005d: Expected I, but got Obj
		//IL_006d: Expected Obj, but got I
		//IL_007d: Expected Obj, but got I
		Material material = a_originalMaterial;
		if ((object)a_originalMaterial == null || ((UnityEngine.Object)material).m_CachedPtr == (IntPtr)0)
		{
			Material material2 = a_image.material;
			ref Material reference = ref *(Material*)material2;
		}
		nint num = (nint)a_image;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v237 @ r8_v2 (Il2CppClass<UnityEngine.UI.Image>)+348]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v237 @ r8_v2 (Il2CppClass<UnityEngine.UI.Image>)+350]");
		object obj2 = 0;
		if (!a_isGreyscale)
		{
			Material material3 = a_originalMaterial;
		}
		else
		{
			Material material3 = m_greyscaleMaterial;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v239 @ rax_v9 (should have been resolved before IL gen)");
		/*Error: End of method reached without returning.*/;
	}

	public bool CanPlayerPause(ELocalPlayerId a_playerId)
	{
		//IL_0078: Expected I4, but got Obj
		if (m_playerStacks != null)
		{
			if (!((Dictionary<System.Int32Enum, object>)(object)m_playerStacks).TryGetValue((System.Int32Enum)a_playerId, out object value))
			{
				return false;
			}
			if (value != null)
			{
				return ((UIStack)value).CanPause;
			}
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public void HideScreenshotUI(bool a_isHidden)
	{
		//IL_00b3: Expected Obj, but got I
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Expected Obj, but got Unknown
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Expected Obj, but got Unknown
		UIStack primaryStack = m_primaryStack;
		primaryStack.m_hiddenScreenshot = a_isHidden;
		primaryStack.UpdateHideState(true);
		Dictionary<ELocalPlayerId, UIStack>.ValueCollection values = m_playerStacks.Values;
		UIStack uIStack = null;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		UIStack uIStack2 = default;
		while (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v151 @ stack_-28_v4+2C]");
			if (obj2 == null)
			{
				object obj3 = obj4;
				bool flag;
				do
				{
					object obj5 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v151 @ stack_-28_v4+20]");
					if ((nint)obj5 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v151 @ stack_-28_v4+18]");
						object obj6 = 0;
						obj4 = obj3 + 1;
						object obj7 = obj3 * 2;
						object obj8 = obj3 + obj7;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v412 @ rax_v25+20+v409 @ rdx_v13*8]");
						flag = (nint)0 < (nint)0;
						obj3 = obj4;
						continue;
					}
					return;
				}
				while (flag);
				uIStack2.m_hiddenScreenshot = a_isHidden;
				uIStack2.UpdateHideState(false);
				continue;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			uIStack = null;
			break;
		}
		throw new NullReferenceException();
	}

	public void HideDebugUI(bool a_isHidden)
	{
		//IL_00b3: Expected Obj, but got I
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Expected Obj, but got Unknown
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Expected Obj, but got Unknown
		UIStack primaryStack = m_primaryStack;
		primaryStack.m_hiddenDebug = a_isHidden;
		primaryStack.UpdateHideState(true);
		Dictionary<ELocalPlayerId, UIStack>.ValueCollection values = m_playerStacks.Values;
		UIStack uIStack = null;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		UIStack uIStack2 = default;
		while (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v151 @ stack_-28_v4+2C]");
			if (obj2 == null)
			{
				object obj3 = obj4;
				bool flag;
				do
				{
					object obj5 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v151 @ stack_-28_v4+20]");
					if ((nint)obj5 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v151 @ stack_-28_v4+18]");
						object obj6 = 0;
						obj4 = obj3 + 1;
						object obj7 = obj3 * 2;
						object obj8 = obj3 + obj7;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v412 @ rax_v25+20+v409 @ rdx_v13*8]");
						flag = (nint)0 < (nint)0;
						obj3 = obj4;
						continue;
					}
					return;
				}
				while (flag);
				uIStack2.m_hiddenDebug = a_isHidden;
				uIStack2.UpdateHideState(false);
				continue;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			uIStack = null;
			break;
		}
		throw new NullReferenceException();
	}

	public void HideDebugUIToggle()
	{
		//IL_00c7: Expected Obj, but got I
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Expected Obj, but got Unknown
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Expected Obj, but got Unknown
		UIStack primaryStack = m_primaryStack;
		bool hiddenDebug = !primaryStack.m_hiddenDebug;
		primaryStack.m_hiddenDebug = hiddenDebug;
		primaryStack.UpdateHideState(true);
		Dictionary<ELocalPlayerId, UIStack>.ValueCollection values = m_playerStacks.Values;
		UIStack uIStack = null;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		UIStack uIStack2 = default;
		while (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v164 @ stack_-28_v4+2C]");
			if (obj2 == null)
			{
				object obj3 = obj4;
				bool flag;
				do
				{
					object obj5 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v164 @ stack_-28_v4+20]");
					if ((nint)obj5 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v164 @ stack_-28_v4+18]");
						object obj6 = 0;
						obj4 = obj3 + 1;
						object obj7 = obj3 * 2;
						object obj8 = obj3 + obj7;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v425 @ rax_v27+20+v422 @ rdx_v13*8]");
						flag = (nint)0 < (nint)0;
						obj3 = obj4;
						continue;
					}
					return;
				}
				while (flag);
				bool hiddenDebug2 = !primaryStack.m_hiddenDebug;
				uIStack2.m_hiddenDebug = hiddenDebug2;
				uIStack2.UpdateHideState(false);
				continue;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			uIStack = null;
			break;
		}
		throw new NullReferenceException();
	}

	public void HideDebugToggleCoopIndicator()
	{
		bool hideCoopIndicator = !m_hideCoopIndicator;
		m_hideCoopIndicator = hideCoopIndicator;
	}

	private void Awake()
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Expected Obj, but got Unknown
		//IL_0042: Expected Obj, but got I4
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Expected Obj, but got Unknown
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Expected Obj, but got Unknown
		//IL_0103->IL0103: Incompatible stack heights: 2 vs 0
		if (m_testAreas != null)
		{
			Transform[] testAreas = m_testAreas;
			object obj = m_testAreas + 32;
			object obj2 = 0;
			while ((nint)obj2 < testAreas.Length)
			{
				object obj3 = obj;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v166 @ rbx_v5 (System.Object)+10]");
				bool flag = (nint)0 == 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v166 @ rbx_v5 (System.Object)+10]");
				IntPtr gcHandlePtr = Component.get_gameObject_Injected((IntPtr)0);
				GameObject gameObject = UnityEngine.Bindings.Unmarshal.UnmarshalUnityObject<GameObject>(gcHandlePtr);
				bool flag2 = ((UnityEngine.Object)gameObject).m_CachedPtr == (IntPtr)0;
				GameObject.SetActive_Injected(((UnityEngine.Object)gameObject).m_CachedPtr, false);
				obj2++;
				obj += 8;
			}
		}
	}

	protected override void AddModulesInternal()
	{
		AddModule(<PromptManager>k__BackingField);
	}

	protected override void PostInitInternal()
	{
		//IL_0030: Expected Obj, but got I
		//IL_0045: Expected Obj, but got I
		//IL_0075: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		Action<ELocalPlayerId> a_listener = EVENT_OnLocalPlayerJoined;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v36 @ rax_v2+D8]");
		((CallbackBase<Action<ELocalPlayerId>>)0).AddListener(a_listener);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v36 @ rax_v2+D8]");
		((CallbackBase<Action<ELocalPlayerId>>)0).AddListener(a_listener);
		Action<ELocalPlayerId> a_listener2 = EVENT_OnLocalPlayerLeft;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ rax_v8+D0]");
		((CallbackBase<Action<ELocalPlayerId>>)0).AddListener(a_listener2);
		Action<EOptionsKeys> a_callback = EVENT_OnUIScaleChange;
		GameOptions.AddEventListener(EOptionsKeys.ui_scaling, a_callback);
		SetCanvasScale();
	}

	protected override void DisposeOnQuitInternal()
	{
		if (m_primaryStack != null)
		{
			m_primaryStack.Dispose();
		}
		if (m_playerStacks != null)
		{
			Dictionary<ELocalPlayerId, UIStack>.Enumerator enumerator = default;
			UIStack uIStack = default;
			while (enumerator.MoveNext())
			{
				uIStack?.Dispose();
			}
		}
	}

	protected override IEnumerator DoPreloadInternal()
	{
		<DoPreloadInternal>d__53 obj = null;
		obj.<>1__state = 0;
		obj.<>4__this = this;
		return obj;
	}

	private void EVENT_OnLocalPlayerJoined(ELocalPlayerId a_playerId)
	{
		CreateStackForPlayer(a_playerId);
		LayoutPlayerStacks();
	}

	private void SetCanvasScale()
	{
		//IL_0351: Expected Obj, but got I
		//IL_013e: Expected Obj, but got I
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Expected Obj, but got Unknown
		PlatformOptions options = GameOptions.Options;
		float option = options.GetOption(EOptionsKeys.ui_scaling, 1f);
		if (!(0.5f > option))
		{
			if (option > 1f)
			{
				option = 1f;
			}
		}
		else
		{
			option = 0.5f;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1805D9940");
		object obj = default;
		if (obj != null)
		{
			goto IL_02e6;
		}
		CanvasScaler component = m_rootCanvas.GetComponent<CanvasScaler>();
		Vector2 referenceResolution = default;
		component.referenceResolution = referenceResolution;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		CanvasScaler canvasScaler = null;
		goto IL_031f;
		IL_031f:
		object obj2 = default;
		object obj5 = default;
		object obj7 = default;
		UIStack stackForPlayer = default;
		if (obj2 != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v91 @ stack_-58_v3+1C]");
			object obj3 = default;
			if (obj3 == null)
			{
				object obj4 = obj5;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v91 @ stack_-58_v3+18]");
				if ((nint)obj4 < 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v91 @ stack_-58_v3+10]");
					object obj6 = 0;
					obj7 = obj5 + 1;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v578 @ rdx_v13+20+v441 @ stack_-50_v2*4]");
					stackForPlayer = GetStackForPlayer(ELocalPlayerId.Primary);
					goto IL_02e6;
				}
			}
			bool flag = obj2 == null;
			canvasScaler = (CanvasScaler)0;
			if (!flag)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v91 @ stack_-58_v3+1C]");
				if (obj3 == null)
				{
					return;
				}
				System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
				canvasScaler = null;
			}
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
		IL_02e6:
		CanvasScaler scaler = stackForPlayer.m_scaler;
		if ((object)stackForPlayer.m_scaler == null || ((UnityEngine.Object)scaler).m_CachedPtr == (IntPtr)0)
		{
			CanvasScaler component2 = stackForPlayer.m_canvas.GetComponent<CanvasScaler>();
			stackForPlayer.m_scaler = component2;
		}
		PlayerManager playerManager = SingletonManager<PlayerManager>.s_instance;
		List<ELocalPlayerId> localPlayerIds = playerManager.LocalPlayerIds;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v726 @ rax_v60 (System.Collections.Generic.List`1<Core.Input.Wrapper.ELocalPlayerId>)+18]");
		if ((nint)0 <= (nint)2)
		{
			stackForPlayer.m_scaler.referenceResolution = referenceResolution;
			obj5 = obj7;
		}
		else
		{
			stackForPlayer.m_scaler.referenceResolution = referenceResolution;
			obj5 = obj7;
		}
		goto IL_031f;
	}

	private void EVENT_OnUIScaleChange(EOptionsKeys a_obj)
	{
		SetCanvasScale();
	}

	private void EVENT_OnLocalPlayerLeft(ELocalPlayerId a_playerId)
	{
		LayoutPlayerStacks();
	}

	public unsafe void CreateStackForPlayer(ELocalPlayerId a_localId)
	{
		//IL_061e: Expected Obj, but got I
		//IL_0024: Expected Obj, but got Ref
		//IL_01bd: Expected Obj, but got I
		//IL_0214: Expected Obj, but got I4
		//IL_0238: Expected I, but got Obj
		//IL_0248: Expected Obj, but got I
		//IL_036f: Expected Obj, but got I
		//IL_0292: Expected Obj, but got I
		//IL_02cf: Expected Obj, but got I
		//IL_03ad: Expected Obj, but got I
		//IL_03e0: Expected I, but got Obj
		//IL_03e8: Expected I4, but got Obj
		//IL_03f8: Expected Obj, but got I
		//IL_047a: Expected I, but got Obj
		//IL_048a: Expected Obj, but got I
		//IL_0322: Expected Obj, but got I
		//IL_050c: Expected I, but got Obj
		//IL_051c: Expected Obj, but got I
		//IL_0434: Expected Obj, but got I
		//IL_04c6: Expected Obj, but got I
		//IL_0558: Expected Obj, but got I
		bool flag = m_playerStacks == null;
		IntPtr intPtr = default;
		Canvas canvas = (Canvas)(nint)intPtr;
		UIStack uIStack;
		if (!flag)
		{
			bool flag2 = ((Dictionary<System.Int32Enum, object>)(object)m_playerStacks).TryGetValue((System.Int32Enum)a_localId, out object value);
			canvas = (Canvas)(&value);
			bool flag3 = false;
			if (flag2)
			{
				ELocalPlayerId eLocalPlayerId = default;
				object arg = eLocalPlayerId;
				string message = $"Already have a UIStack for {arg}";
				Exception ex = new Exception(message);
				throw ex;
			}
			Transform parent = m_playerCanvasContainer;
			if (a_localId == ELocalPlayerId.Primary)
			{
				parent = m_primaryContainer;
			}
			Canvas canvas2 = UnityEngine.Object.Instantiate(m_playerUICanvasPrefab, parent);
			uIStack = new UIStack(a_localId, canvas2);
			bool flag4 = m_playerStacks == null;
			canvas = canvas2;
			flag3 = false;
			if (!flag4)
			{
				bool flag5 = ((Dictionary<System.Int32Enum, object>)(object)m_playerStacks).TryInsert((System.Int32Enum)a_localId, (object)uIStack, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
				bool flag6 = a_localId != ELocalPlayerId.Primary;
				bool flag7 = (byte)a_localId != 0;
				canvas = (Canvas)(object)uIStack;
				UIStack playerStacks = (UIStack)(object)m_playerStacks;
				if (!flag6)
				{
					bool flag8 = uIStack == null;
					canvas = (Canvas)(object)uIStack;
					flag3 = true;
					if (flag8)
					{
						goto IL_05c4;
					}
					uIStack.SetRectMaskState(a_enabled: false);
					flag7 = false;
					canvas = null;
					playerStacks = uIStack;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
				object obj = default;
				bool flag9 = obj == null;
				flag3 = true;
				if (!flag9)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v88 @ rax_v22+90]");
					UIStack uIStack2 = (UIStack)0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v88 @ rax_v22+90]");
					bool flag10 = (nint)0 == 0;
					flag3 = true;
					if (!flag10)
					{
						List<UILayer> layers = uIStack2.m_layers;
						bool flag11 = uIStack2.m_layers == null;
						UIMenuController.Delegate obj2 = (UIMenuController.Delegate)flag7;
						if (!flag11)
						{
							canvas = (Canvas)(object)layers;
							nint num = (nint)typeof(GameState_Run);
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v396 @ rdx_v21 (Il2CppClass<Core.States.GameState_Run>)+130]");
							UIStack uIStack3 = (UIStack)0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ r8_v11 (UnityEngine.Canvas)+130]");
							nint num2 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v396 @ rdx_v21 (Il2CppClass<Core.States.GameState_Run>)+130]");
							bool flag12 = num2 < 0;
							obj2 = (UIMenuController.Delegate)(object)typeof(GameState_Run);
							if (!flag12)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ r8_v11 (UnityEngine.Canvas)+C8]");
								object obj3 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v414 @ rax_v38+FFFFFFF8+v397 @ rax_v37 (Core.UI.UIStack)*8]");
								bool flag13 = 0 != (nint)typeof(GameState_Run);
								obj2 = (UIMenuController.Delegate)(object)typeof(GameState_Run);
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v396 @ rdx_v21 (Il2CppClass<Core.States.GameState_Run>)+130]");
								uIStack2 = (UIStack)0;
								if (!flag13)
								{
									LayoutPlayerStacks();
									bool flag14 = uIStack == null;
									flag3 = true;
									if (flag14)
									{
										goto IL_05c4;
									}
									UIMenu_HUD uIMenu_HUD = uIStack.Open<UIMenu_HUD>(null);
									obj2 = null;
									canvas = (Canvas)0;
									uIStack2 = uIStack;
								}
							}
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
						object obj4 = default;
						bool flag15 = obj4 == null;
						flag3 = true;
						if (!flag15)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ rax_v25+90]");
							object obj5 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v90 @ rax_v25+90]");
							bool flag16 = (nint)0 == 0;
							flag3 = true;
							if (!flag16)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v72 @ rdx_v15+40]");
								object obj6 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v72 @ rdx_v15+40]");
								if ((nint)0 == 0)
								{
									return;
								}
								nint num3 = (nint)typeof(GameState_Run);
								flag3 = (byte)(int)obj6 != 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v448 @ r8_v13 (Il2CppClass<Core.States.GameState_Run>)+130]");
								object obj7 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v230 @ r9_v1 (System.Boolean)+130]");
								nint num4 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v448 @ r8_v13 (Il2CppClass<Core.States.GameState_Run>)+130]");
								if (num4 >= 0)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v230 @ r9_v1 (System.Boolean)+C8]");
									object obj8 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v495 @ rax_v36+FFFFFFF8+v449 @ rax_v27*8]");
									bool flag17 = 0 == (nint)typeof(GameState_Run);
									canvas = (Canvas)(object)typeof(GameState_Run);
									if (flag17)
									{
										goto IL_0593;
									}
								}
								nint num5 = (nint)typeof(GameState_Cinematic);
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v465 @ r8_v16 (Il2CppClass<Core.States.GameState_Cinematic>)+130]");
								object obj9 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v230 @ r9_v1 (System.Boolean)+130]");
								nint num6 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v465 @ r8_v16 (Il2CppClass<Core.States.GameState_Cinematic>)+130]");
								if (num6 >= 0)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v230 @ r9_v1 (System.Boolean)+C8]");
									object obj10 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v531 @ rax_v35+FFFFFFF8+v518 @ rax_v31*8]");
									bool flag18 = 0 == (nint)typeof(GameState_Cinematic);
									canvas = (Canvas)(object)typeof(GameState_Cinematic);
									if (flag18)
									{
										goto IL_0593;
									}
								}
								nint num7 = (nint)typeof(GameState_Pause);
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v463 @ rdx_v20 (Il2CppClass<Core.States.GameState_Pause>)+130]");
								object obj11 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v230 @ r9_v1 (System.Boolean)+130]");
								nint num8 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v463 @ rdx_v20 (Il2CppClass<Core.States.GameState_Pause>)+130]");
								if (num8 >= 0)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v230 @ r9_v1 (System.Boolean)+C8]");
									object obj12 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v468 @ rax_v34+FFFFFFF8+v467 @ rax_v33*8]");
									bool flag19 = 0 != (nint)typeof(GameState_Pause);
									canvas = (Canvas)(object)typeof(GameState_Cinematic);
									if (!flag19)
									{
										goto IL_0593;
									}
									return;
								}
								return;
							}
						}
					}
				}
			}
		}
		goto IL_05c4;
		IL_05c4:
		throw new NullReferenceException();
		IL_0593:
		if (uIStack != null)
		{
			UIMenu_ChatHUD uIMenu_ChatHUD = uIStack.Open<UIMenu_ChatHUD>(null);
			return;
		}
		goto IL_05c4;
	}

	public void RemoveStackForPlayer(ELocalPlayerId a_playerId)
	{
		if (((Dictionary<System.Int32Enum, object>)(object)m_playerStacks).TryGetValue((System.Int32Enum)a_playerId, out object value))
		{
			((UIStack)value).Dispose();
			bool flag = ((Dictionary<System.Int32Enum, object>)(object)m_playerStacks).Remove((System.Int32Enum)a_playerId);
		}
	}

	public unsafe void LayoutPlayerStacks()
	{
		//IL_0063: Expected Obj, but got I
		//IL_007e: Expected Obj, but got I
		//IL_0094: Expected Obj, but got I
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Expected Obj, but got Unknown
		//IL_016c: Expected VT, but got Ref
		//IL_0195: Expected Obj, but got I
		//IL_025c->IL025c: Incompatible stack heights: 5 vs 0
		if (((Dictionary<System.Int32Enum, object>)(object)m_playerStacks).TryGetValue((System.Int32Enum)0, out object value))
		{
			bool flag = m_playerStacks.TryGetValue(ELocalPlayerId.Primary, out *(UIStack*)(&value));
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v122 @ rax_v60 (System.Boolean)+C0]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v109 @ rdx_v23+18]");
			object obj2 = -1;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v109 @ rdx_v23+18]");
			object obj3 = (nint)0 ^ (nint)1;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v109 @ rdx_v23+18]");
			object obj4 = 0 ^ obj2;
			object obj5 = obj3 & obj4;
			bool flag2 = (nint)obj5 < 0;
			bool flag3 = (nint)obj2 < 0;
			bool flag4 = obj2 == null;
			bool flag5 = flag3 == flag2;
			bool flag6 = !flag4;
			bool rectMaskState = flag6 & flag5;
			((UIStack)value).SetRectMaskState(rectMaskState);
		}
		Dictionary<ELocalPlayerId, UIStack>.Enumerator enumerator = default;
		float num = default;
		while (enumerator.MoveNext())
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
			bool flag7 = (object)SingletonManager<CameraManager>.s_instance == null;
			Rect rectForPlayer = SingletonManager<CameraManager>.s_instance.GetRectForPlayer(ELocalPlayerId.Primary);
			SetRectForPlayer(null, (Rect)(&num));
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm6,8\"");
			ELocalPlayerId eLocalPlayerId = ELocalPlayerId.Primary;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v497 @ rbx_v7 (Core.Input.Wrapper.ELocalPlayerId)+38]");
			GameObject gameObject = (GameObject)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v497 @ rbx_v7 (Core.Input.Wrapper.ELocalPlayerId)+38]");
			bool flag8 = (nint)0 == 0;
			bool flag9 = ((UnityEngine.Object)gameObject).m_CachedPtr == (IntPtr)0;
			IntPtr gcHandlePtr = Component.get_gameObject_Injected(((UnityEngine.Object)gameObject).m_CachedPtr);
			GameObject gameObject2 = UnityEngine.Bindings.Unmarshal.UnmarshalUnityObject<GameObject>(gcHandlePtr);
			bool flag10 = (object)gameObject2 == null;
			bool flag11 = ((UnityEngine.Object)gameObject2).m_CachedPtr == (IntPtr)0;
			GameObject.SetActive_Injected(((UnityEngine.Object)gameObject2).m_CachedPtr, true);
		}
	}

	public void SetRectForPlayer(UIStack a_stack, Rect a_rect)
	{
		//IL_0091: Expected Obj, but got I
		Vector2 vector = default;
		a_stack.m_container.anchorMin = vector;
		float num = a_rect.m_Height + a_rect.m_YMin;
		a_stack.m_container.anchorMax = vector;
		CanvasScaler component = m_rootCanvas.GetComponent<CanvasScaler>();
		CanvasScaler component2 = a_stack.m_canvas.GetComponent<CanvasScaler>();
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v119 @ rax_v8+C0]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v120 @ rax_v9+18]");
		Vector2 referenceResolution = (((nint)0 > (nint)2) ? vector : vector);
		component2.referenceResolution = referenceResolution;
		GameObject gameObject = a_stack.m_canvas.gameObject;
		gameObject.SetActive(value: false);
		GameObject gameObject2 = a_stack.m_canvas.gameObject;
		gameObject2.SetActive(value: true);
	}

	public SoundData GetHoverAudio(OverrideValue<SoundData> a_override)
	{
		//IL_0027: Invalid comparison between VT and I4
		//IL_0017: Expected Obj, but got I
		if (a_override != (OverrideValue<SoundData>)(object)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_override @ rdx (Core.Common.OverrideValue`1<Core.Audio.SoundData>)+8]");
			return (SoundData)0;
		}
		return m_hoverAudio;
	}

	public SoundData GetSubmitAudio(OverrideValue<SoundData> a_override)
	{
		//IL_0027: Invalid comparison between VT and I4
		//IL_0017: Expected Obj, but got I
		if (a_override != (OverrideValue<SoundData>)(object)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_override @ rdx (Core.Common.OverrideValue`1<Core.Audio.SoundData>)+8]");
			return (SoundData)0;
		}
		return m_submitAudio;
	}

	public SoundData GetBackAudio(OverrideValue<SoundData> a_override)
	{
		//IL_0027: Invalid comparison between VT and I4
		//IL_0017: Expected Obj, but got I
		if (a_override != (OverrideValue<SoundData>)(object)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_override @ rdx (Core.Common.OverrideValue`1<Core.Audio.SoundData>)+8]");
			return (SoundData)0;
		}
		return m_backAudio;
	}

	private void Update()
	{
		//IL_0133: Expected Obj, but got F4
		//IL_0099: Expected Obj, but got I
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Expected Obj, but got Unknown
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Expected Obj, but got Unknown
		//IL_0106->IL0111: Incompatible stack heights: 2 vs 0
		object obj = Time.unscaledDeltaTime;
		float a_deltaTime = default;
		if (m_primaryStack != null)
		{
			m_primaryStack.DoUpdate(a_deltaTime);
		}
		Dictionary<ELocalPlayerId, UIStack>.ValueCollection values = m_playerStacks.Values;
		object obj2 = default;
		object obj3 = default;
		object obj5 = default;
		UIStack uIStack = default;
		while (true)
		{
			bool flag = obj2 == null;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v196 @ stack_-38_v2+2C]");
			bool flag2 = obj3 != null;
			object obj4 = obj5;
			bool flag3;
			do
			{
				object obj6 = obj4;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v196 @ stack_-38_v2+20]");
				if ((nint)obj6 < 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v196 @ stack_-38_v2+18]");
					object obj7 = 0;
					obj5 = obj4 + 1;
					object obj8 = obj4 * 2;
					object obj9 = obj4 + obj8;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v210 @ r9_v4+20+v604 @ rcx_v9*8]");
					flag3 = (nint)0 < (nint)0;
					obj4 = obj5;
					continue;
				}
				return;
			}
			while (flag3);
			uIStack.DoUpdate(a_deltaTime);
		}
	}

	private void LateUpdate()
	{
		//IL_0133: Expected Obj, but got F4
		//IL_0099: Expected Obj, but got I
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Expected Obj, but got Unknown
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Expected Obj, but got Unknown
		//IL_0106->IL0111: Incompatible stack heights: 2 vs 0
		object obj = Time.unscaledDeltaTime;
		float a_deltaTime = default;
		if (m_primaryStack != null)
		{
			m_primaryStack.DoLateUpdate(a_deltaTime);
		}
		Dictionary<ELocalPlayerId, UIStack>.ValueCollection values = m_playerStacks.Values;
		object obj2 = default;
		object obj3 = default;
		object obj5 = default;
		UIStack uIStack = default;
		while (true)
		{
			bool flag = obj2 == null;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v196 @ stack_-38_v2+2C]");
			bool flag2 = obj3 != null;
			object obj4 = obj5;
			bool flag3;
			do
			{
				object obj6 = obj4;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v196 @ stack_-38_v2+20]");
				if ((nint)obj6 < 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v196 @ stack_-38_v2+18]");
					object obj7 = 0;
					obj5 = obj4 + 1;
					object obj8 = obj4 * 2;
					object obj9 = obj4 + obj8;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v210 @ r9_v4+20+v604 @ rcx_v9*8]");
					flag3 = (nint)0 < (nint)0;
					obj4 = obj5;
					continue;
				}
				return;
			}
			while (flag3);
			uIStack.DoLateUpdate(a_deltaTime);
		}
	}

	public void CloseMenusForCinematic()
	{
		//IL_00a3: Expected Obj, but got I
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Expected Obj, but got Unknown
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Expected Obj, but got Unknown
		if (m_primaryStack != null)
		{
			m_primaryStack.CloseMenusForCinematic();
		}
		Dictionary<ELocalPlayerId, UIStack>.ValueCollection values = m_playerStacks.Values;
		UIStack uIStack = null;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		UIStack uIStack2 = default;
		while (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v164 @ stack_-28_v4+2C]");
			if (obj2 == null)
			{
				object obj3 = obj4;
				bool flag;
				do
				{
					object obj5 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v164 @ stack_-28_v4+20]");
					if ((nint)obj5 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v164 @ stack_-28_v4+18]");
						object obj6 = 0;
						obj4 = obj3 + 1;
						object obj7 = obj3 * 2;
						object obj8 = obj3 + obj7;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v407 @ rax_v25+20+v405 @ rdx_v13*8]");
						flag = (nint)0 < (nint)0;
						obj3 = obj4;
						continue;
					}
					return;
				}
				while (flag);
				uIStack2.CloseMenusForCinematic();
				continue;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			uIStack = null;
			break;
		}
		throw new NullReferenceException();
	}

	public void OnStateChange(IState a_new)
	{
		//IL_00a7: Expected Obj, but got I
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Expected Obj, but got Unknown
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Expected Obj, but got Unknown
		if (m_primaryStack != null)
		{
			m_primaryStack.OnStateChange(a_new);
		}
		Dictionary<ELocalPlayerId, UIStack>.ValueCollection values = m_playerStacks.Values;
		UIStack uIStack = null;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		UIStack uIStack2 = default;
		while (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v169 @ stack_-28_v4+2C]");
			if (obj2 == null)
			{
				object obj3 = obj4;
				bool flag;
				do
				{
					object obj5 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v169 @ stack_-28_v4+20]");
					if ((nint)obj5 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v169 @ stack_-28_v4+18]");
						object obj6 = 0;
						obj4 = obj3 + 1;
						object obj7 = obj3 * 2;
						object obj8 = obj3 + obj7;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v415 @ rax_v25+20+v412 @ rdx_v13*8]");
						flag = (nint)0 < (nint)0;
						obj3 = obj4;
						continue;
					}
					return;
				}
				while (flag);
				uIStack2.OnStateChange(a_new);
				continue;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			uIStack = null;
			break;
		}
		throw new NullReferenceException();
	}

	public bool IsPlayerOwnedMenu(Type a_type)
	{
		//IL_0091: Expected I4, but got Obj
		if (m_registry != null)
		{
			UIMenuController menu = m_registry.GetMenu(a_type);
			if ((object)menu != null)
			{
				UILayerDef layer = menu.m_layer;
				if ((object)menu.m_layer != null)
				{
					return Enumerable.Contains((IEnumerable<System.Int32Enum>)(object)layer.Targets, (System.Int32Enum)1);
				}
			}
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public bool IsGlobalMenu<T>(T a_menu, bool a_onlyGlobal = true) where T : UIMenuController
	{
		//IL_0098: Expected I4, but got Obj
		//IL_002d: Expected Obj, but got I
		//IL_007c: Expected Obj, but got I
		if ((object)a_menu != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_menu @ rdx (T)+78]");
			UILayerDef uILayerDef = (UILayerDef)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_menu @ rdx (T)+78]");
			if ((nint)0 != 0)
			{
				if (a_onlyGlobal)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_menu @ rdx (T)+78]");
					return ((UILayerDef)0).IsOnlyGlobal;
				}
				return Enumerable.Contains((IEnumerable<System.Int32Enum>)(object)uILayerDef.Targets, (System.Int32Enum)0);
			}
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public bool IsGlobalMenu(Type a_type, bool a_onlyGlobal = true)
	{
		//IL_00c1: Expected I4, but got Obj
		if (m_registry != null)
		{
			UIMenuController menu = m_registry.GetMenu(a_type);
			if ((object)menu != null)
			{
				UILayerDef layer = menu.m_layer;
				if ((object)menu.m_layer != null)
				{
					if (a_onlyGlobal)
					{
						return menu.m_layer.IsOnlyGlobal;
					}
					return Enumerable.Contains((IEnumerable<System.Int32Enum>)(object)layer.Targets, (System.Int32Enum)0);
				}
			}
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	private UIStack GetStackForPlayer(int a_playerId)
	{
		if (a_playerId != -1)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
			PlayerManager playerManager = default;
			if ((object)playerManager == null || (playerManager.TryGetActorIdToLocalWrapper(a_playerId, out var a_wrapper) && (object)a_wrapper == null))
			{
				goto IL_0099;
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 83 Invalid \"Jump target not found in method: 0x180D3FDB0\"");
		goto IL_0099;
		IL_0099:
		return (UIStack)(object)new NullReferenceException();
	}

	private UIStack GetStackForPlayer(ELocalPlayerId a_playerId)
	{
		if (a_playerId == ELocalPlayerId.None)
		{
			goto IL_00ce;
		}
		if (a_playerId == ELocalPlayerId.Primary)
		{
			Dictionary<ELocalPlayerId, UIStack> playerStacks = m_playerStacks;
			if (m_playerStacks == null)
			{
				goto IL_013e;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rcx_v15 (System.Collections.Generic.Dictionary`2<Core.Input.Wrapper.ELocalPlayerId, Core.UI.UIStack>)+20]");
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rcx_v15 (System.Collections.Generic.Dictionary`2<Core.Input.Wrapper.ELocalPlayerId, Core.UI.UIStack>)+28]");
			if (num == 0)
			{
				goto IL_00ce;
			}
		}
		if (m_playerStacks != null)
		{
			if (((Dictionary<System.Int32Enum, object>)(object)m_playerStacks).TryGetValue((System.Int32Enum)a_playerId, out object value))
			{
				return (UIStack)value;
			}
			ELocalPlayerId eLocalPlayerId = default;
			object arg = eLocalPlayerId;
			string message = $"No UIStack registered for player {arg}";
			Exception ex = new Exception(message);
			throw ex;
		}
		goto IL_013e;
		IL_013e:
		return (UIStack)(object)new NullReferenceException();
		IL_00ce:
		return m_primaryStack;
	}

	public void CloseTopInstance<T>(int a_playerId) where T : UIMenuController
	{
		UIStack stackForPlayer = GetStackForPlayer(a_playerId);
		stackForPlayer.CloseTopInstance<T>();
	}

	public void CloseTopInstance<T>(ELocalPlayerId a_playerId = ELocalPlayerId.None) where T : UIMenuController
	{
		UIStack stackForPlayer = GetStackForPlayer(a_playerId);
		stackForPlayer.CloseTopInstance<T>();
	}

	public T GetTopInstance<T>(int a_playerId) where T : UIMenuController
	{
		UIStack stackForPlayer = GetStackForPlayer(a_playerId);
		if (stackForPlayer != null)
		{
			return stackForPlayer.GetTopInstance<T>();
		}
		return (T)(object)new NullReferenceException();
	}

	public T GetTopInstance<T>(ELocalPlayerId a_playerId = ELocalPlayerId.None) where T : UIMenuController
	{
		UIStack stackForPlayer = GetStackForPlayer(a_playerId);
		if (stackForPlayer != null)
		{
			return stackForPlayer.GetTopInstance<T>();
		}
		return (T)(object)new NullReferenceException();
	}

	public void OpenForAll<T>(bool a_checkUnique = true) where T : UIMenuController
	{
		//IL_00bb: Expected Obj, but got I
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Expected Obj, but got Unknown
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Expected Obj, but got Unknown
		//IL_013b: Expected VT, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r8 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		Dictionary<ELocalPlayerId, UIStack>.ValueCollection values = m_playerStacks.Values;
		UIStack uIStack = null;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		UIStack uIStack2 = default;
		while (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v186 @ stack_-28_v4+2C]");
			if (obj2 == null)
			{
				object obj3 = obj4;
				object obj7;
				bool flag;
				do
				{
					object obj5 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v186 @ stack_-28_v4+20]");
					if ((nint)obj5 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v186 @ stack_-28_v4+18]");
						object obj6 = 0;
						obj7 = obj3 + 1;
						object obj8 = obj3 * 2;
						object obj9 = obj3 + obj8;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v461 @ r9_v9+20+v463 @ rcx_v16*8]");
						flag = (nint)0 < (nint)0;
						obj3 = obj7;
						continue;
					}
					return;
				}
				while (flag);
				if (a_checkUnique)
				{
					Type typeFromHandle = Type.GetTypeFromHandle((RuntimeTypeHandle)0);
					bool flag2 = uIStack2.IsMenuActive(typeFromHandle, a_checkTransitioning: true);
					obj4 = obj7;
					if (flag2)
					{
						continue;
					}
				}
				T val = uIStack2.Open<T>(null);
				obj4 = obj7;
				continue;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			uIStack = null;
			break;
		}
		throw new NullReferenceException();
	}

	public T Open<T>(UIMenuController.Delegate a_initDelegate, int a_playerId) where T : UIMenuController
	{
		//IL_00ea: Expected Obj, but got I
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Expected Obj, but got Unknown
		Type type = (Type)0;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
		object obj2 = default;
		object obj = obj2 + 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
		Type type2 = default;
		type = type2;
		UIStack stackForPlayer = GetStackForPlayer(a_playerId);
		if (stackForPlayer != null)
		{
			UIMenuController orCreateMenu = stackForPlayer.GetOrCreateMenu(type);
			if (a_initDelegate != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: a_initDelegate.invoke_impl (System.IntPtr) (should have been resolved before IL gen)");
			}
			if ((object)orCreateMenu != null)
			{
				UILayer layer = stackForPlayer.GetLayer(orCreateMenu.m_layer);
				if (layer != null)
				{
					layer.AddToLayer(orCreateMenu);
					stackForPlayer.RecalculateVisibility();
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
					T val = default;
					if ((object)val != null)
					{
						return val;
					}
					throw new InvalidCastException();
				}
			}
		}
		return (T)(object)new NullReferenceException();
	}

	public T Open<T>(UIMenuController.Delegate a_initDelegate, ELocalPlayerId a_playerId = ELocalPlayerId.None) where T : UIMenuController
	{
		//IL_00ea: Expected Obj, but got I
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Expected Obj, but got Unknown
		Type type = (Type)0;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
		object obj2 = default;
		object obj = obj2 + 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
		Type type2 = default;
		type = type2;
		UIStack stackForPlayer = GetStackForPlayer(a_playerId);
		if (stackForPlayer != null)
		{
			UIMenuController orCreateMenu = stackForPlayer.GetOrCreateMenu(type);
			if (a_initDelegate != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: a_initDelegate.invoke_impl (System.IntPtr) (should have been resolved before IL gen)");
			}
			if ((object)orCreateMenu != null)
			{
				UILayer layer = stackForPlayer.GetLayer(orCreateMenu.m_layer);
				if (layer != null)
				{
					layer.AddToLayer(orCreateMenu);
					stackForPlayer.RecalculateVisibility();
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
					T val = default;
					if ((object)val != null)
					{
						return val;
					}
					throw new InvalidCastException();
				}
			}
		}
		return (T)(object)new NullReferenceException();
	}

	public UIMenuController Open(Type a_menuType, UIMenuController.Delegate a_initDelegate, int a_playerId)
	{
		UIStack stackForPlayer = GetStackForPlayer(a_playerId);
		if (stackForPlayer != null)
		{
			UIMenuController orCreateMenu = stackForPlayer.GetOrCreateMenu(a_menuType);
			if (a_initDelegate != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: a_initDelegate.invoke_impl (System.IntPtr) (should have been resolved before IL gen)");
			}
			if ((object)orCreateMenu != null)
			{
				UILayer layer = stackForPlayer.GetLayer(orCreateMenu.m_layer);
				if (layer != null)
				{
					layer.AddToLayer(orCreateMenu);
					stackForPlayer.RecalculateVisibility();
					return orCreateMenu;
				}
			}
		}
		return (UIMenuController)(object)new NullReferenceException();
	}

	public UIMenuController Open(Type a_menuType, UIMenuController.Delegate a_initDelegate, ELocalPlayerId a_playerId = ELocalPlayerId.None)
	{
		UIStack stackForPlayer = GetStackForPlayer(a_playerId);
		if (stackForPlayer != null)
		{
			UIMenuController orCreateMenu = stackForPlayer.GetOrCreateMenu(a_menuType);
			if (a_initDelegate != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: a_initDelegate.invoke_impl (System.IntPtr) (should have been resolved before IL gen)");
			}
			if ((object)orCreateMenu != null)
			{
				UILayer layer = stackForPlayer.GetLayer(orCreateMenu.m_layer);
				if (layer != null)
				{
					layer.AddToLayer(orCreateMenu);
					stackForPlayer.RecalculateVisibility();
					return orCreateMenu;
				}
			}
		}
		return (UIMenuController)(object)new NullReferenceException();
	}

	public void Close(UIMenuController a_menu)
	{
		UIStack stack = a_menu.Stack;
		UILayer layer = stack.GetLayer(a_menu.m_layer);
		stack.CloseMenuInternal(layer, a_menu);
		stack.RecalculateVisibility();
		stack.m_closedThisFrame = true;
	}

	public void CloseForAll<T>() where T : UIMenuController
	{
		//IL_00b1: Expected Obj, but got I
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Expected Obj, but got Unknown
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Expected Obj, but got Unknown
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ rdx (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		Dictionary<ELocalPlayerId, UIStack>.ValueCollection values = m_playerStacks.Values;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		object obj10 = default;
		UIStack uIStack = default;
		Type a_menuType = default;
		while (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v183 @ stack_-28_v4+2C]");
			if (obj2 == null)
			{
				object obj3 = obj4;
				bool flag;
				do
				{
					object obj5 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v183 @ stack_-28_v4+20]");
					if ((nint)obj5 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v183 @ stack_-28_v4+18]");
						object obj6 = 0;
						obj4 = obj3 + 1;
						object obj7 = obj3 * 2;
						object obj8 = obj3 + obj7;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v338 @ r9_v9+20+v436 @ rcx_v14*8]");
						flag = (nint)0 < (nint)0;
						obj3 = obj4;
						continue;
					}
					return;
				}
				while (flag);
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
				object obj9 = obj10 + 32;
				Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
				uIStack.CloseTopInstance(a_menuType);
				continue;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			Dictionary<ELocalPlayerId, UIStack> dictionary = null;
			break;
		}
		throw new NullReferenceException();
	}

	public unsafe bool IsOpen(Type a_menu, int a_bindTarget)
	{
		//IL_0021: Expected VT, but got Ref
		//IL_005b: Expected VT, but got I
		//IL_007e: Expected Obj, but got I
		//IL_00a1: Expected VT, but got I
		//IL_00dc: Expected VT, but got Obj
		//IL_019e: Expected Obj, but got I4
		//IL_01e7: Expected I, but got Obj
		//IL_01f5: Expected I, but got Obj
		//IL_0205: Expected Obj, but got I
		//IL_0241: Expected Obj, but got I
		//IL_0283: Expected Obj, but got I
		Dictionary<ELocalPlayerId, UIStack>.Enumerator enumerator = default;
		UIStack uIStack = default;
		bool a_removeFromList = default;
		while (true)
		{
			if (enumerator.MoveNext())
			{
				bool flag = uIStack == null;
				Dictionary<ELocalPlayerId, UIStack>.Enumerator enumerator2 = (Dictionary<ELocalPlayerId, UIStack>.Enumerator)(&enumerator);
				if (flag)
				{
					throw new NullReferenceException();
				}
				if (enumerator.MoveNext())
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v381 @ rax_v22 (System.Boolean)+C0]");
					bool flag2 = (nint)0 == 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v381 @ rax_v22 (System.Boolean)+C0]");
					enumerator2 = (Dictionary<ELocalPlayerId, UIStack>.Enumerator)0;
					if (!flag2)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v381 @ rax_v22 (System.Boolean)+C0]");
						UIMenuController menu = ((UIRegistry)0).GetMenu(a_menu);
						bool flag3 = (object)menu == null;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v381 @ rax_v22 (System.Boolean)+C0]");
						enumerator2 = (Dictionary<ELocalPlayerId, UIStack>.Enumerator)0;
						if (!flag3)
						{
							UILayer layer = uIStack.GetLayer(menu.m_layer);
							bool flag4 = layer == null;
							enumerator2 = (Dictionary<ELocalPlayerId, UIStack>.Enumerator)uIStack;
							if (flag4)
							{
								break;
							}
							bool firstLoadedMenuOfType = layer.GetFirstLoadedMenuOfType(a_menu, menu, out var a_menuController, a_removeFromList);
							UIMenuController uIMenuController = a_menuController;
							if (!firstLoadedMenuOfType)
							{
								uIMenuController = null;
							}
							if ((object)uIMenuController == null || ((UnityEngine.Object)uIMenuController).m_CachedPtr == (IntPtr)0)
							{
								continue;
							}
							bool flag5;
							if (((UIBehaviour)uIMenuController).m_active == UIBehaviour.ETransitioningState.FalseToTrue)
							{
								flag5 = true;
							}
							else
							{
								object obj = ((UIBehaviour)uIMenuController).m_active - 3;
								bool flag6 = obj == null;
								flag5 = flag6;
							}
							if (!flag5 && ((UIBehaviour)uIMenuController).m_active != UIBehaviour.ETransitioningState.True)
							{
								continue;
							}
							nint num = (nint)uIMenuController;
							nint num2 = (nint)typeof(UIMenu_ActorBind);
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v528 @ rdx_v13 (Il2CppClass<Core.UI.Menus.UIMenu_ActorBind>)+130]");
							object obj2 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v530 @ r8_v12 (Il2CppClass<Core.UI.UIMenuController>)+130]");
							nint num3 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v528 @ rdx_v13 (Il2CppClass<Core.UI.Menus.UIMenu_ActorBind>)+130]");
							if (num3 >= 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v530 @ r8_v12 (Il2CppClass<Core.UI.UIMenuController>)+C8]");
								object obj3 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v775 @ rax_v35+FFFFFFF8+v762 @ rax_v32*8]");
								if (0 == (nint)typeof(UIMenu_ActorBind))
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v289 @ rbx_v12 (Core.UI.UIMenuController)+D0]");
									object obj4 = -a_bindTarget;
									return obj4 == null;
								}
							}
							return true;
						}
						throw new NullReferenceException();
					}
					throw new NullReferenceException();
				}
				throw new NullReferenceException();
			}
			return false;
		}
		throw new NullReferenceException();
	}

	public bool HasActiveBoundMenu<T>(ELocalPlayerId a_playerId, int a_actorId) where T : UIMenuController
	{
		//IL_01cc: Expected I4, but got Obj
		//IL_00b1: Expected I, but got Obj
		//IL_00b9: Expected I, but got Obj
		//IL_00c9: Expected Obj, but got I
		//IL_0105: Expected Obj, but got I
		//IL_0194: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r9 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		UIStack stackForPlayer = GetStackForPlayer(a_playerId);
		if (stackForPlayer != null)
		{
			T topInstance = stackForPlayer.GetTopInstance<T>();
			if ((object)topInstance != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v100 @ rax_v6 (T)+10]");
				if ((nint)0 != 0)
				{
					nint num = (nint)typeof(UIMenu_ActorBind);
					nint num2 = (nint)topInstance;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v227 @ rdx_v6 (Il2CppClass<Core.UI.Menus.UIMenu_ActorBind>)+130]");
					object obj = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v229 @ r8_v4 (Il2CppClass<T>)+130]");
					nint num3 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v227 @ rdx_v6 (Il2CppClass<Core.UI.Menus.UIMenu_ActorBind>)+130]");
					if (num3 >= 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v229 @ r8_v4 (Il2CppClass<T>)+C8]");
						object obj2 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v233 @ rax_v16+FFFFFFF8+v232 @ rax_v15*8]");
						if (0 == (nint)typeof(UIMenu_ActorBind))
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v100 @ rax_v6 (T)+20]");
							if ((nint)0 != 2)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v100 @ rax_v6 (T)+20]");
								if ((nint)0 != 4)
								{
									goto IL_01b0;
								}
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v100 @ rax_v6 (T)+D0]");
							object obj3 = -a_actorId;
							return obj3 == null;
						}
					}
				}
			}
			goto IL_01b0;
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
		IL_01b0:
		return false;
	}

	public bool IsCurtainAnimating()
	{
		return DOTween.IsTweening(m_curtain);
	}

	public void ShowCurtain(float a_duration = 1f)
	{
		//IL_0047: Invalid comparison between I4 and F4
		if ((object)m_curtain != null)
		{
			float optionalFloat = default;
			object optionalObj = default;
			object[] optionalArray = default;
			int num = DG.Tweening.Core.TweenManager.FilteredOperation(DG.Tweening.Core.Enums.OperationType.Despawn, DG.Tweening.Core.Enums.FilterType.TargetOrId, (object)m_curtain, false, optionalFloat, optionalObj, optionalArray);
		}
		if (0f < a_duration)
		{
			TweenerCore<float, float, FloatOptions> tweenerCore = DOTweenModuleUI.DOFade(m_curtain, 1f, a_duration);
			TweenCallback tweenCallback = () =>
			{
				m_curtain.interactable = true;
				m_curtain.blocksRaycasts = true;
			};
			if (tweenerCore != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v175 @ rax_v11 (DG.Tweening.Core.TweenerCore`3<System.Single, System.Single, DG.Tweening.Plugins.Options.FloatOptions>)+E8]");
				if ((nint)0 == 0)
				{
				}
			}
		}
		else
		{
			m_curtain.interactable = true;
			m_curtain.blocksRaycasts = true;
			m_curtain.alpha = 1f;
		}
	}

	public void HideCurtain(float a_duration = 1f)
	{
		//IL_0047: Invalid comparison between I4 and F4
		if ((object)m_curtain != null)
		{
			float optionalFloat = default;
			object optionalObj = default;
			object[] optionalArray = default;
			int num = DG.Tweening.Core.TweenManager.FilteredOperation(DG.Tweening.Core.Enums.OperationType.Despawn, DG.Tweening.Core.Enums.FilterType.TargetOrId, (object)m_curtain, false, optionalFloat, optionalObj, optionalArray);
		}
		if (0f < a_duration)
		{
			TweenerCore<float, float, FloatOptions> tweenerCore = DOTweenModuleUI.DOFade(m_curtain, 0f, a_duration);
			TweenCallback tweenCallback = () =>
			{
				m_curtain.interactable = false;
				m_curtain.blocksRaycasts = false;
			};
			if (tweenerCore != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v174 @ rax_v12 (DG.Tweening.Core.TweenerCore`3<System.Single, System.Single, DG.Tweening.Plugins.Options.FloatOptions>)+E8]");
				if ((nint)0 == 0)
				{
				}
			}
		}
		else
		{
			m_curtain.alpha = 0f;
			m_curtain.interactable = false;
			m_curtain.blocksRaycasts = false;
		}
	}

	public void PlaySound(SoundData a_audio)
	{
		if ((object)a_audio != null && ((UnityEngine.Object)a_audio).m_CachedPtr != (IntPtr)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000F880");
			AudioManager audioManager = default;
			AudioManager.AudioEvent_Global audioEvent_Global = audioManager.PlaySoundUI(a_audio, 0f);
		}
	}

	public void PlaySound(SoundData a_audio, float a_pitchMod)
	{
		if ((object)a_audio != null && ((UnityEngine.Object)a_audio).m_CachedPtr != (IntPtr)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000F880");
			AudioManager audioManager = default;
			AudioManager.AudioEvent_Global audioEvent_Global = audioManager.PlaySoundUI(a_audio, a_pitchMod);
		}
	}

	public void PlaySoundDucked(SoundData a_audio)
	{
		if ((object)a_audio != null && ((UnityEngine.Object)a_audio).m_CachedPtr != (IntPtr)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000F880");
			AudioManager audioManager = default;
			AudioManager.AudioEvent_Global audioEvent_Global = audioManager.PlaySoundUI(a_audio, 0f);
			((AudioManager.AudioEvent)audioEvent_Global).m_IsAutoDuckingMusic = true;
		}
	}

	public UIManager()
	{
		Dictionary<ELocalPlayerId, UIStack> playerStacks = new Dictionary<ELocalPlayerId, UIStack>();
		m_playerStacks = playerStacks;
		UIPromptManager uIPromptManager = new UIPromptManager();
		Callback<int> onPromptChange = null;
		uIPromptManager.OnPromptChange = onPromptChange;
		<PromptManager>k__BackingField = uIPromptManager;
		base..ctor();
	}

	private void <ShowCurtain>b__94_0()
	{
		m_curtain.interactable = true;
		m_curtain.blocksRaycasts = true;
	}

	private void <HideCurtain>b__95_0()
	{
		m_curtain.interactable = false;
		m_curtain.blocksRaycasts = false;
	}
}
