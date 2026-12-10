using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Core.Commands;
using Core.Debugging;
using Core.Events;
using Core.Input;
using Core.Input.Wrapper;
using Core.Level;
using Core.Localization;
using Core.Localization.Components;
using Core.Managers.Common;
using Core.Networking;
using Core.Platform;
using Core.Pooling;
using Core.SKUData;
using Core.States;
using Core.UI.Help;
using Core.UI.Menus.Credits;
using Core.UI.Menus.ExitSplash;
using Core.UI.Menus.Feedback;
using Core.UI.Menus.LoadSave;
using Core.UI.Menus.Options;
using Core.UI.Menus.Pause;
using Core.UI.Menus.TownSelect;
using Core.UI.Multiplayer;
using Core.UI.PlayerModules;
using Core.UI.Roadmap;
using Core.UI.Selectables;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using Core.UISelection.Modules;
using Core.Utils;
using Cpp2ILInjected;
using Steamworks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Core.UI.GameMenu;

public class UIV_GameMenu : UIVisualBase
{
	public enum ELabelButtons
	{
		Continue,
		New,
		Load,
		Save,
		Help,
		Wishlist,
		Quit,
		Options,
		Unstuck,
		Online,
		Tutorial,
		Switch_Town
	}

	public enum ESmallButtons
	{
		Twitter,
		TikTok,
		Discord,
		Credits,
		Feedback
	}

	public enum EMode
	{
		Select,
		Toggle
	}

	[Serializable]
	private class LabelGroup
	{
		public ELabelButtons[] Buttons;
	}

	[Serializable]
	private abstract class Button
	{
		public bool Disabled;

		public UnityEvent DefaultEvent;
	}

	[Serializable]
	private class LabelButton : Button
	{
		public ELabelButtons Type;

		public LocalizedString Title;

		public UIV_LabelButton m_overridePrefab;
	}

	[Serializable]
	private class SmallButton : Button
	{
		public ESmallButtons Type;

		public Sprite Sprite;
	}

	[Serializable]
	public struct SubHeaderAppType
	{
		public AppTypeEnum m_appType;

		public LocalizedString m_subHeaderString;
	}

	[Serializable]
	public struct LogoAppType
	{
		public AppTypeEnum m_appType;

		public Texture2D m_logoType;
	}

	[Serializable]
	private sealed class <>c
	{
		public static readonly <>c <>9;

		public static Action<UIV_GameMenuPanel> <>9__86_0;

		public static Action<UIV_GameMenuPanel> <>9__87_0;

		static <>c()
		{
			<>c obj = new <>c();
			<>9 = obj;
		}

		internal void <INPUT_Load>b__86_0(UIV_GameMenuPanel p)
		{
			//IL_00a4: Expected I, but got Obj
			//IL_000d: Expected I, but got Obj
			//IL_001d: Expected Obj, but got I
			//IL_0059: Expected Obj, but got I
			nint num = (nint)typeof(UIV_LoadSavePanel);
			nint num2 = (nint)p;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rdx_v1 (Il2CppClass<Core.UI.Menus.LoadSave.UIV_LoadSavePanel>)+130]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ r8_v2 (Il2CppClass<Core.UI.GameMenu.UIV_GameMenuPanel>)+130]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rdx_v1 (Il2CppClass<Core.UI.Menus.LoadSave.UIV_LoadSavePanel>)+130]");
			if (num3 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ r8_v2 (Il2CppClass<Core.UI.GameMenu.UIV_GameMenuPanel>)+C8]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ rax_v6+FFFFFFF8+v42 @ rax_v5*8]");
				if (0 == (nint)typeof(UIV_LoadSavePanel))
				{
					_ = 2;
					((UIV_LoadSavePanel)p).Refresh();
					return;
				}
			}
			throw new InvalidCastException();
		}

		internal void <INPUT_Save>b__87_0(UIV_GameMenuPanel p)
		{
			//IL_00a4: Expected I, but got Obj
			//IL_000d: Expected I, but got Obj
			//IL_001d: Expected Obj, but got I
			//IL_0059: Expected Obj, but got I
			nint num = (nint)typeof(UIV_LoadSavePanel);
			nint num2 = (nint)p;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rdx_v1 (Il2CppClass<Core.UI.Menus.LoadSave.UIV_LoadSavePanel>)+130]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ r8_v2 (Il2CppClass<Core.UI.GameMenu.UIV_GameMenuPanel>)+130]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rdx_v1 (Il2CppClass<Core.UI.Menus.LoadSave.UIV_LoadSavePanel>)+130]");
			if (num3 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ r8_v2 (Il2CppClass<Core.UI.GameMenu.UIV_GameMenuPanel>)+C8]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ rax_v6+FFFFFFF8+v42 @ rax_v5*8]");
				if (0 == (nint)typeof(UIV_LoadSavePanel))
				{
					_ = 1;
					((UIV_LoadSavePanel)p).Refresh();
					return;
				}
			}
			throw new InvalidCastException();
		}
	}

	private LabelGroup[] m_groups;

	private LabelButton[] m_largeButtonDefs;

	private SmallButton[] m_smallButtonDefs;

	private UIV_LabelButton m_labelPrefab;

	private UIV_ImageButton m_spritePrefab;

	private GameObject m_separatorPrefab;

	private RectTransform m_buttonContainer;

	private GameObject m_profileContainer;

	private TextMeshProUGUI m_profileLabel;

	private Image m_gameModeIcon;

	private UIVisualBase m_panel;

	private RectTransform m_panelContentsRect;

	private UIV_GameMenuPanel[] m_registeredPanels;

	private RectTransform m_socialsButtonContainer;

	private UIV_LabelButton m_roadmapButton;

	private GameObject m_logoSubheaderGO;

	private LocalizedTextComponent m_logoSubheaderText;

	private SubHeaderAppType[] subHeadersToAppType;

	private RawImage m_logoImage;

	private LogoAppType[] logoToAppType;

	private EMode m_mode;

	private UIV_GameMenuPanel m_activePanel;

	private UIV_ButtonWrapper m_activeSelection;

	private List<IGameMenuButtonProvider> m_providerStack;

	private List<UIV_LabelButton> m_buttonVisuals;

	private List<UIV_ImageButton> m_socialButtonVisuals;

	private List<int> m_buttonData;

	private List<int> m_smallButtonData;

	private UISelectionGroup<UIV_ButtonWrapper> m_menuSelectionGroup;

	private LocalGameObjectPool m_separatorPool;

	public Core.Utils.Callback OnCancel;

	public UIVisualBase Panel => m_panel;

	protected unsafe override void CreateInternal()
	{
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Expected Obj, but got Unknown
		//IL_00ad: Expected Obj, but got I4
		//IL_00b6: Expected Obj, but got I4
		//IL_00e5: Expected I, but got Obj
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Expected Obj, but got Unknown
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Expected Obj, but got Unknown
		//IL_018d: Expected Obj, but got I4
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Expected Obj, but got Unknown
		//IL_01a4: Expected Obj, but got I4
		//IL_01ad: Expected Obj, but got I4
		//IL_0236: Expected I4, but got I8
		//IL_0236: Expected VT, but got Ref
		//IL_024e: Expected Obj, but got I
		//IL_025b: Expected I4, but got I8
		//IL_0264: Expected Obj, but got I4
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e9: Expected Obj, but got Unknown
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f7: Expected Obj, but got Unknown
		//IL_0207: Expected Obj, but got I
		//IL_02e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e7: Expected Obj, but got Unknown
		//IL_02f0: Expected Obj, but got I4
		//IL_02f9: Expected Obj, but got I4
		//IL_0328: Unknown result type (might be due to invalid IL or missing references)
		//IL_032d: Expected Obj, but got Unknown
		//IL_0336: Unknown result type (might be due to invalid IL or missing references)
		//IL_033b: Expected Obj, but got Unknown
		base.CreateInternal();
		if (m_menuSelectionGroup == null)
		{
			ELocalPlayerId ownerPlayerId = base.OwnerPlayerId;
			UISelectionGroup<UIV_ButtonWrapper> menuSelectionGroup = (UISelectionGroup<UIV_ButtonWrapper>)new UISelectionGroup(ownerPlayerId, m_buttonContainer);
			_ = 0;
			m_menuSelectionGroup = menuSelectionGroup;
		}
		if (m_separatorPool == null)
		{
			LocalGameObjectPool localGameObjectPool = null;
			Stack<GameObject> pool = new Stack<GameObject>();
			localGameObjectPool.m_pool = pool;
			List<GameObject> activeItems = new List<GameObject>();
			localGameObjectPool.m_activeItems = activeItems;
			localGameObjectPool.m_prefab = m_separatorPrefab;
			m_separatorPool = localGameObjectPool;
		}
		UIV_GameMenuPanel[] registeredPanels = m_registeredPanels;
		object obj = m_registeredPanels + 32;
		object obj2 = 0;
		object obj3 = 0;
		while ((nint)obj3 < registeredPanels.Length)
		{
			UIBehaviour uIBehaviour = (UIBehaviour)obj;
			((UIBehaviour)obj).Deactivate(true);
			nint num = (nint)uIBehaviour;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v851 @ rdx_v22 (Il2CppClass<Core.UI.UIBehaviour>)+498] (should have been resolved before IL gen)");
			obj2++;
			obj += 8;
			obj3 = obj2;
		}
		List<UIV_ImageButton> socialButtonVisuals = m_socialButtonVisuals;
		GameObject gameObject = m_socialsButtonContainer.gameObject;
		bool flag = socialButtonVisuals._size == 0;
		bool active = !flag;
		gameObject.SetActive(active);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		GameManager gameManager = default;
		SKUDataSetup sKU = gameManager.SKU;
		SubHeaderAppType[] array = subHeadersToAppType;
		object obj4 = array.Length;
		object obj5 = array + 32;
		object obj6 = 0;
		object obj7 = 0;
		object obj10 = default;
		object obj11 = default;
		while (true)
		{
			GameObject logoSubheaderText;
			ELocalPlayerId eLocalPlayerId;
			bool flag2;
			if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj6) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj4))
			{
				object obj8 = obj5;
				object obj9;
				if ((nint)obj5 != (nint)sKU.AppType)
				{
					obj7++;
					obj5 += 32;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v277 @ rdx_v11+10]");
					obj9 = 0;
					obj6 = obj7;
					continue;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"unpckhpd xmm1,xmm1\"");
				m_logoSubheaderText.Set((LocalizedString)(&obj10), ELocalPlayerId.None);
				obj9 = obj11;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v277 @ rdx_v11+10]");
				obj8 = 0;
				eLocalPlayerId = ELocalPlayerId.None;
				obj4 = 0;
				flag2 = (byte)(&obj10) != 0;
				logoSubheaderText = (GameObject)(object)m_logoSubheaderText;
				break;
			}
			logoSubheaderText = m_logoSubheaderGO;
			m_logoSubheaderGO.SetActive(value: false);
			eLocalPlayerId = ELocalPlayerId.Primary;
			flag2 = false;
			break;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		GameManager gameManager2 = default;
		SKUDataSetup sKU2 = gameManager2.SKU;
		LogoAppType[] array2 = logoToAppType;
		object obj12 = logoToAppType + 32;
		object obj13 = 0;
		object obj14 = 0;
		while ((nint)obj14 < array2.Length)
		{
			if ((nint)obj12 != (nint)sKU2.AppType)
			{
				obj13++;
				obj12 += 16;
				obj14 = obj13;
				continue;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
			m_logoImage.texture = (Texture)obj12;
			break;
		}
	}

	private void LateUpdate()
	{
		TryFixSelection();
	}

	private void TryFixSelection()
	{
		//IL_00e1: Expected I, but got Obj
		if (!base.IsActive() || (((UIBehaviour)this).m_active != UIBehaviour.ETransitioningState.FalseToTrue && ((UIBehaviour)this).m_active != UIBehaviour.ETransitioningState.TrueToFalse))
		{
			return;
		}
		UIMenuController parent = m_parent;
		if (parent.m_focus != EState.True)
		{
			return;
		}
		UIV_GameMenuPanel activePanel = m_activePanel;
		if (((object)m_activePanel != null && ((UnityEngine.Object)activePanel).m_CachedPtr != (IntPtr)0) || m_menuSelectionGroup == null)
		{
			return;
		}
		nint num = (nint)this;
		PlayerWrapper_Local ownerPlayer = base.OwnerPlayer;
		if (ownerPlayer.<ActiveControllerType>k__BackingField == InputManager.EControlType.Controller)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011910");
			ELocalPlayerId ownerPlayerId = base.OwnerPlayerId;
			SelectionManager selectionManager = default;
			PlayerSelection playerSelection = selectionManager.Get(ownerPlayerId);
			SelectionManagerModule selectionManagerModule = playerSelection.<ActiveModule>k__BackingField;
			if (playerSelection.<ActiveModule>k__BackingField != null)
			{
				selectionManagerModule = (SelectionManagerModule)(object)selectionManagerModule.<CurrentSelectedObject>k__BackingField;
			}
			if (selectionManagerModule == null || !selectionManagerModule.firstSelectConsumed || !((GameObject)(object)selectionManagerModule).activeInHierarchy)
			{
				Debug.Log("#UIV_GameMenu# Force Reselect");
				m_menuSelectionGroup.ResumeSelection();
			}
		}
	}

	private void TrySetSocialState(bool a_show)
	{
		List<UIV_ImageButton> socialButtonVisuals = m_socialButtonVisuals;
		GameObject gameObject = m_socialsButtonContainer.gameObject;
		bool flag = socialButtonVisuals._size == 0;
		bool active = false;
		if (!flag)
		{
			active = a_show;
		}
		gameObject.SetActive(active);
	}

	protected override void OnActivateInternal(bool a_saveDesiredState)
	{
		if (a_saveDesiredState)
		{
			base.m_desiredActiveState = EState.True;
		}
		RefreshProfile();
	}

	protected override void OnDeactivateInternal(bool a_saveDesiredState)
	{
		if (a_saveDesiredState && base.m_desiredActiveState != EState.None)
		{
			base.m_desiredActiveState = EState.False;
		}
		ClearButtons();
		List<IGameMenuButtonProvider> providerStack = m_providerStack;
		int version = providerStack._version + 1;
		providerStack._version = version;
		providerStack._size = 0;
		if (providerStack._size > 0)
		{
			Array.Clear(providerStack._items, 0, providerStack._size);
		}
		UIV_GameMenuPanel activePanel = m_activePanel;
		if ((object)m_activePanel != null && ((UnityEngine.Object)activePanel).m_CachedPtr != (IntPtr)0 && m_activePanel.CloseOnGameMenuDeactivated)
		{
			ActivatePanel(null, a_andSelect: false);
		}
	}

	protected override void RegisterEventsInternal()
	{
		UIV_LabelButton roadmapButton = m_roadmapButton;
		if ((object)m_roadmapButton != null && ((UnityEngine.Object)roadmapButton).m_CachedPtr != (IntPtr)0)
		{
			UIV_LabelButton roadmapButton2 = m_roadmapButton;
			Action<UIV_ButtonWrapper> a_listener = INPUT_OnRoadmapPressed;
			roadmapButton2.OnSubmitted.AddListener(a_listener);
		}
		PlayerWrapper_Local ownerPlayer = base.OwnerPlayer;
		PlayerInputActions actions = ownerPlayer.m_actions;
		DWC_Input dWC_Input = actions.<InputActions>k__BackingField;
		PlayerInputActions.InputDelegate a_callback = INPUT_OnCancel;
		bool a_enableIfRequired = default;
		bool flag = actions.AddEventListener(dWC_Input.m_UI_Cancel, a_callback, PlayerInputActions.EEventType.ANY, a_enableIfRequired);
		Action a_listener2 = EVENT_OnProfileRenamed;
		GlobalEvents.OnTownProfileRenamed.AddListener(a_listener2);
		m_menuSelectionGroup.RegisterEvents();
	}

	protected override void DeregisterEventsInternal()
	{
		//IL_00a2: Expected Obj, but got I
		//IL_0157: Expected Obj, but got I
		UIV_LabelButton roadmapButton = m_roadmapButton;
		if ((object)m_roadmapButton != null && ((UnityEngine.Object)roadmapButton).m_CachedPtr != (IntPtr)0)
		{
			UIV_LabelButton roadmapButton2 = m_roadmapButton;
			Core.Utils.Callback<UIV_ButtonWrapper> onSubmitted = roadmapButton2.OnSubmitted;
			Action<UIV_ButtonWrapper> item = INPUT_OnRoadmapPressed;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v149 @ rbx_v8 (Core.Utils.Callback`1<Core.UI.Visuals.Buttons.UIV_ButtonWrapper>)+10]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v149 @ rbx_v8 (Core.Utils.Callback`1<Core.UI.Visuals.Buttons.UIV_ButtonWrapper>)+10]");
				bool flag = ((List<object>)0).Remove(item);
			}
		}
		PlayerWrapper_Local ownerPlayer = base.OwnerPlayer;
		PlayerInputActions actions = ownerPlayer.m_actions;
		DWC_Input dWC_Input = actions.<InputActions>k__BackingField;
		PlayerInputActions.InputDelegate a_callback = INPUT_OnCancel;
		bool a_disableIfEmpty = default;
		actions.RemoveEventListener(dWC_Input.m_UI_Cancel, a_callback, PlayerInputActions.EEventType.ANY, a_disableIfEmpty);
		Core.Utils.Callback onTownProfileRenamed = GlobalEvents.OnTownProfileRenamed;
		Action item2 = EVENT_OnProfileRenamed;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v242 @ rbx_v5 (Core.Utils.Callback)+10]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v242 @ rbx_v5 (Core.Utils.Callback)+10]");
			bool flag2 = ((List<object>)0).Remove(item2);
		}
		m_menuSelectionGroup.DeregisterEvents();
	}

	private unsafe void SetSubHeader()
	{
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Expected Obj, but got Unknown
		//IL_003f: Expected Obj, but got I4
		//IL_0048: Expected Obj, but got I4
		//IL_00b9: Expected I4, but got I8
		//IL_00b9: Expected VT, but got Ref
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Expected Obj, but got Unknown
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		GameManager gameManager = default;
		SKUDataSetup sKU = gameManager.SKU;
		SubHeaderAppType[] array = subHeadersToAppType;
		object obj = subHeadersToAppType + 32;
		object obj2 = 0;
		object obj3 = 0;
		object obj4 = default;
		while ((nint)obj2 < array.Length)
		{
			if ((nint)obj != (nint)sKU.AppType)
			{
				obj3++;
				obj += 32;
				obj2 = obj3;
				continue;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"unpckhpd xmm1,xmm1\"");
			m_logoSubheaderText.Set((LocalizedString)(&obj4), ELocalPlayerId.None);
			return;
		}
		m_logoSubheaderGO.SetActive(value: false);
	}

	private void SetLogo()
	{
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Expected Obj, but got Unknown
		//IL_003f: Expected Obj, but got I4
		//IL_0048: Expected Obj, but got I4
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Expected Obj, but got Unknown
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		GameManager gameManager = default;
		SKUDataSetup sKU = gameManager.SKU;
		LogoAppType[] array = logoToAppType;
		object obj = logoToAppType + 32;
		object obj2 = 0;
		object obj3 = 0;
		while ((nint)obj2 < array.Length)
		{
			if ((nint)obj != (nint)sKU.AppType)
			{
				obj3++;
				obj += 16;
				obj2 = obj3;
				continue;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
			m_logoImage.texture = (Texture)obj;
			break;
		}
	}

	private void EVENT_OnProfileRenamed()
	{
		RefreshProfile();
	}

	public void RefreshProfile()
	{
		//IL_0018: Expected I, but got Obj
		//IL_00ab: Expected Obj, but got I
		//IL_00d4: Expected Obj, but got I
		nint num = (nint)typeof(NetworkState);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ rax_v5 (Il2CppClass<Core.Networking.NetworkState>)+B8]");
		nint num2 = 0;
		GameObject profileContainer;
		if (NetworkState.<CurrentState>k__BackingField != NetworkState.ENetworkState.Client)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800116D0");
			profileContainer = m_profileContainer;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v94 @ rax_v10+E8]");
			if ((nint)0 != 0)
			{
				m_profileContainer.SetActive(value: true);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v94 @ rax_v10+E8]");
				string uIName = ((TownProfileInfo)0).UIName;
				m_profileLabel.text = uIName;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v94 @ rax_v10+E8]");
				WorldData data = ((TownProfileInfo)0).Data;
				m_gameModeIcon.sprite = data.WorldDataIcon;
				return;
			}
		}
		else
		{
			profileContainer = m_profileContainer;
		}
		profileContainer.SetActive(value: false);
	}

	public bool TryClose()
	{
		//IL_0129: Expected I4, but got Obj
		UIV_GameMenuPanel activePanel = m_activePanel;
		if ((object)m_activePanel != null && ((UnityEngine.Object)activePanel).m_CachedPtr != (IntPtr)0)
		{
			if ((object)m_activePanel == null)
			{
				NullReferenceException ex = new NullReferenceException();
				return (byte)(int)ex != 0;
			}
			if (m_activePanel.ConsumeCancel())
			{
				return false;
			}
		}
		UIV_GameMenuPanel activePanel2 = m_activePanel;
		if ((object)m_activePanel != null && ((UnityEngine.Object)activePanel2).m_CachedPtr != (IntPtr)0)
		{
			ActivatePanel(null, a_andSelect: false);
			Select(a_recalculateNavigation: false);
			return false;
		}
		if (OnCancel != null)
		{
			OnCancel.Invoke();
		}
		return true;
	}

	private bool INPUT_OnCancel(InputAction.CallbackContext a_context)
	{
		//IL_0035: Expected Obj, but got I4
		//IL_0052: Expected Obj, but got I
		//IL_00ec: Expected I4, but got Obj
		if (a_context.m_State != null)
		{
			object obj = a_context.m_ActionIndex * 68;
			UnityEngine.InputSystem.InputActionState state = a_context.m_State;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v13 @ rax_v4 (UnityEngine.InputSystem.InputActionState)+60]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v12 @ r8_v2+v14 @ rdx_v2]");
			if ((nint)0 == 3)
			{
				UIMenuController parent = m_parent;
				if ((object)m_parent == null)
				{
					NullReferenceException ex = new NullReferenceException();
					return (byte)(int)ex != 0;
				}
				if (parent.m_focus == EState.True)
				{
					bool flag = TryClose();
					return true;
				}
			}
		}
		return false;
	}

	public void SetMode(EMode a_mode)
	{
		m_mode = a_mode;
		if (a_mode == EMode.Select)
		{
			UIV_ButtonWrapper activeSelection = m_activeSelection;
			if ((object)m_activeSelection != null && ((UnityEngine.Object)activeSelection).m_CachedPtr != (IntPtr)0)
			{
				UIV_ButtonWrapper activeSelection2 = m_activeSelection;
				activeSelection2.m_toggled = false;
				activeSelection2.RefreshToggleState();
			}
			m_activeSelection = null;
		}
	}

	public void PushProvider(IGameMenuButtonProvider a_provider, bool a_andSelect)
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
		object obj = default;
		if (obj != null)
		{
			List<object> providerStack = (List<object>)(object)m_providerStack;
			int version = providerStack._version + 1;
			providerStack._version = version;
			object[] items = providerStack._items;
			if (providerStack._size >= items.Length)
			{
				providerStack.AddWithResize((object)a_provider);
			}
			else
			{
				int size = providerStack._size + 1;
				providerStack._size = size;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
			}
			RefreshProvider(a_andSelect);
		}
	}

	private void PopProvider(IGameMenuButtonProvider a_provider, bool a_refresh, bool a_andSelect)
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
		object obj = default;
		if (obj != null)
		{
			bool flag = ((List<object>)(object)m_providerStack).Remove((object)a_provider);
			if (a_refresh)
			{
				RefreshProvider(a_andSelect);
			}
		}
	}

	private void RefreshProvider(bool a_andSelect)
	{
		//IL_0086: Expected Obj, but got I4
		//IL_00cf: Expected Obj, but got I4
		//IL_00f2: Expected I, but got Obj
		//IL_012a: Expected Obj, but got I
		//IL_01a0: Expected Obj, but got I4
		//IL_02b0: Expected Obj, but got I
		//IL_02c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cc: Expected Obj, but got Unknown
		//IL_02d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d9: Expected Obj, but got Unknown
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Expected Obj, but got Unknown
		//IL_01d8: Expected Obj, but got I
		//IL_041e: Expected Obj, but got I4
		//IL_01ed: Expected Obj, but got I
		//IL_0203: Expected Obj, but got I
		//IL_020c: Expected Obj, but got I4
		//IL_0358: Unknown result type (might be due to invalid IL or missing references)
		//IL_035d: Expected Obj, but got Unknown
		//IL_0366: Unknown result type (might be due to invalid IL or missing references)
		//IL_036b: Expected Obj, but got Unknown
		//IL_0246: Expected I4, but got Obj
		//IL_04c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c6: Expected Obj, but got Unknown
		//IL_04cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_04d4: Expected Obj, but got Unknown
		//IL_04dd: Expected Obj, but got I4
		//IL_031a: Expected Obj, but got I4
		//IL_0287: Expected Obj, but got I4
		ClearButtons();
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		GameManager gameManager = default;
		SKUDataSetup sKU = gameManager.SKU;
		if (sKU.ShowSocials)
		{
			AddButton(ESmallButtons.Twitter);
			AddButton(ESmallButtons.TikTok);
			AddButton(ESmallButtons.Discord);
		}
		List<IGameMenuButtonProvider> providerStack = m_providerStack;
		object obj = providerStack._size - 1;
		IGameMenuButtonProvider gameMenuButtonProvider;
		object obj9 = default;
		if ((nint)obj < providerStack._size)
		{
			IGameMenuButtonProvider[] items = providerStack._items;
			object obj2 = providerStack._size - 1;
			gameMenuButtonProvider = items[obj2];
			nint num = (nint)gameMenuButtonProvider;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v105 @ r10_v6 (Il2CppClass<Core.UI.GameMenu.IGameMenuButtonProvider>)+12E]");
			if ((nint)0 >= (nint)0)
			{
				goto IL_0166;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v105 @ r10_v6 (Il2CppClass<Core.UI.GameMenu.IGameMenuButtonProvider>)+B0]");
			object obj3 = 0;
			UIV_LabelButton uIV_LabelButton = null;
			while (true)
			{
				object obj4 = (object)uIV_LabelButton + (object)uIV_LabelButton;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v566 @ r8_v24+v569 @ rax_v66*8]");
				if (0 == (nint)typeof(IGameMenuButtonProvider))
				{
					break;
				}
				uIV_LabelButton = (UIV_LabelButton)(uIV_LabelButton + 1);
				UIV_LabelButton uIV_LabelButton2 = uIV_LabelButton;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v105 @ r10_v6 (Il2CppClass<Core.UI.GameMenu.IGameMenuButtonProvider>)+12E]");
				if ((nint)uIV_LabelButton2 < 0)
				{
					continue;
				}
				goto IL_0166;
			}
			object obj5 = (object)uIV_LabelButton + (object)uIV_LabelButton;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v566 @ r8_v24+8+v627 @ rcx_v50*8]");
			object obj6 = (nint)0 + (nint)1;
			object obj7 = obj6 << 4;
			object obj8 = obj7 + 312;
			obj9 = obj8 + num;
			goto IL_0175;
		}
		System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
		return;
		IL_0166:
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B7C00");
		goto IL_0175;
		IL_0175:
		object obj10 = obj9;
		gameMenuButtonProvider.SetGameMenuButtons(this);
		LabelGroup[] groups = m_groups;
		object obj11 = 32;
		UIV_LabelButton a_label = null;
		UIV_LabelButton uIV_LabelButton3 = null;
		UIV_LabelButton uIV_LabelButton4 = null;
		UIV_LabelButton uIV_LabelButton5 = null;
		while ((nint)uIV_LabelButton5 < groups.Length)
		{
			LabelGroup[] groups2 = m_groups;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v92 @ r12_v7+v300 @ rax_v50 (LabelGroup[])]");
			object obj12 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v394 @ rsi_v8+10]");
			object obj13 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v394 @ rsi_v8+10]");
			object obj14 = (nint)0 + (nint)32;
			object obj15 = 0;
			while (true)
			{
				UIV_LabelButton uIV_LabelButton6 = uIV_LabelButton4;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v280 @ rsi_v9+18]");
				if ((nint)uIV_LabelButton6 >= 0)
				{
					break;
				}
				if (TryGetActiveButton((ELabelButtons)obj14, out a_label))
				{
					RectTransform rectTransform = a_label.RectTransform;
					rectTransform.SetAsLastSibling();
					obj15 = 1;
				}
				uIV_LabelButton4 = (UIV_LabelButton)(uIV_LabelButton4 + 1);
				obj14 += 4;
				obj10 = 0;
			}
			if (obj15 != null)
			{
				LabelGroup[] groups3 = m_groups;
				object obj16 = groups3.Length - 1;
				if (System.Runtime.CompilerServices.Unsafe.As<UIV_LabelButton, UIntPtr>(ref uIV_LabelButton3) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj16))
				{
					AddSeparator();
				}
			}
			groups = m_groups;
			uIV_LabelButton3 = (UIV_LabelButton)(uIV_LabelButton3 + 1);
			obj11 += 8;
			uIV_LabelButton4 = null;
			uIV_LabelButton5 = uIV_LabelButton3;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
		EMode eMode = default;
		m_mode = eMode;
		if (eMode == EMode.Select)
		{
			UIV_ButtonWrapper activeSelection = m_activeSelection;
			if ((object)m_activeSelection != null && ((UnityEngine.Object)activeSelection).m_CachedPtr != (IntPtr)0)
			{
				UIV_ButtonWrapper activeSelection2 = m_activeSelection;
				activeSelection2.m_toggled = false;
				activeSelection2.RefreshToggleState();
			}
			m_activeSelection = null;
		}
		List<IGameMenuButtonProvider> providerStack2 = m_providerStack;
		object obj17 = providerStack2._size - 1;
		bool a_show = obj17 == null;
		TrySetSocialState(a_show);
		if (a_andSelect)
		{
			Select(a_recalculateNavigation: true);
		}
	}

	private void AddSocials()
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		GameManager gameManager = default;
		SKUDataSetup sKU = gameManager.SKU;
		if (sKU.ShowSocials)
		{
			AddButton(ESmallButtons.Twitter);
			AddButton(ESmallButtons.TikTok);
			AddButton(ESmallButtons.Discord);
		}
	}

	public void Select(bool a_recalculateNavigation)
	{
		//IL_0067: Expected I, but got Obj
		//IL_0077: Expected Obj, but got I
		//IL_0087: Expected Obj, but got I
		//IL_00f9: Expected I, but got Obj
		//IL_0109: Expected Obj, but got I
		//IL_0119: Expected Obj, but got I
		while (true)
		{
			if (a_recalculateNavigation)
			{
				SetNavigation();
			}
			UIV_GameMenuPanel activePanel = m_activePanel;
			if ((object)m_activePanel != null && ((UnityEngine.Object)activePanel).m_CachedPtr != (IntPtr)0)
			{
				UIV_GameMenuPanel activePanel2 = m_activePanel;
				nint num = (nint)activePanel2;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v214 @ rdx_v5 (Il2CppClass<Core.UI.GameMenu.UIV_GameMenuPanel>)+4E8]");
				object obj = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v214 @ rdx_v5 (Il2CppClass<Core.UI.GameMenu.UIV_GameMenuPanel>)+4F0]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v215 @ rax_v24 (should have been resolved before IL gen)");
			}
			UIV_ButtonWrapper activeSelection = m_activeSelection;
			if ((object)m_activeSelection != null && ((UnityEngine.Object)activeSelection).m_CachedPtr != (IntPtr)0)
			{
				break;
			}
			UISelectionGroup<UIV_ButtonWrapper> menuSelectionGroup = m_menuSelectionGroup;
			nint num2 = (nint)menuSelectionGroup;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v350 @ rdx_v2 (Il2CppClass<Core.UISelection.UISelectionGroup`1<Core.UI.Visuals.Buttons.UIV_ButtonWrapper>>)+198]");
			object obj3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v350 @ rdx_v2 (Il2CppClass<Core.UISelection.UISelectionGroup`1<Core.UI.Visuals.Buttons.UIV_ButtonWrapper>>)+1A0]");
			object obj4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: v283 @ rax_v15 (should have been resolved before IL gen)");
		}
		m_activeSelection.Select(a_setDefault: true);
	}

	private void LayoutMenu()
	{
		//IL_0018: Expected Obj, but got I4
		//IL_0021: Expected Obj, but got I4
		//IL_002a: Expected Obj, but got I4
		//IL_0053: Expected Obj, but got I
		//IL_0068: Expected Obj, but got I
		//IL_007e: Expected Obj, but got I
		//IL_0087: Expected Obj, but got I4
		//IL_0090: Expected Obj, but got I4
		//IL_018b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0190: Expected Obj, but got Unknown
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Expected Obj, but got Unknown
		//IL_00ca: Expected I4, but got Obj
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Expected Obj, but got Unknown
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Expected Obj, but got Unknown
		//IL_014d: Expected Obj, but got I4
		//IL_010c: Expected Obj, but got I4
		LabelGroup[] groups = m_groups;
		object obj = 32;
		object obj2 = 0;
		object obj3 = 0;
		UIV_LabelButton a_label = null;
		while ((nint)obj2 < groups.Length)
		{
			LabelGroup[] groups2 = m_groups;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v72 @ r12_v4+v155 @ rax_v7 (LabelGroup[])]");
			object obj4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v62 @ rsi_v5+10]");
			object obj5 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v62 @ rsi_v5+10]");
			object obj6 = (nint)0 + (nint)32;
			object obj7 = 0;
			object obj8 = 0;
			while (true)
			{
				object obj9 = obj7;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v63 @ rsi_v6+18]");
				if ((nint)obj9 >= 0)
				{
					break;
				}
				if (TryGetActiveButton((ELabelButtons)obj6, out a_label))
				{
					RectTransform rectTransform = a_label.RectTransform;
					rectTransform.SetAsLastSibling();
					obj8 = 1;
				}
				obj7++;
				obj6 += 4;
			}
			if (obj8 != null)
			{
				LabelGroup[] groups3 = m_groups;
				object obj10 = groups3.Length - 1;
				if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj3) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj10))
				{
					AddSeparator();
				}
			}
			groups = m_groups;
			obj3++;
			obj += 8;
			obj2 = obj3;
		}
	}

	private void AddSeparator()
	{
		if (m_separatorPool != null)
		{
			GameObject gameObject = m_separatorPool.Get(m_buttonContainer);
			if ((object)gameObject != null)
			{
				Transform transform = gameObject.transform;
				if ((object)transform != null)
				{
					bool flag = ((UnityEngine.Object)transform).m_CachedPtr == (IntPtr)0;
					Cpp2ILHelpers.NoteDecompilerIssue("Indirect jump: Type: Il2CppMethodInfo (should have been resolved before IL gen)");
					Cpp2ILHelpers.NoteDecompilerIssue("Warning: Branch target not in ISIL to IL map: 73 ConditionalJump @-1, v132 @ ZF_v8 (System.Boolean) --- -1 Nop");
					/*Error: End of method reached without returning.*/;
				}
			}
		}
		throw new NullReferenceException();
	}

	private unsafe bool GetDef(ELabelButtons a_key, out int a_index)
	{
		//IL_0022: Expected Obj, but got I4
		//IL_002b: Expected Obj, but got I4
		//IL_0034: Expected Obj, but got I4
		//IL_010d: Expected I4, but got Obj
		//IL_006a: Expected Obj, but got I
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Expected Obj, but got Unknown
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Expected Obj, but got Unknown
		LabelButton[] largeButtonDefs = m_largeButtonDefs;
		LabelButton[] largeButtonDefs2 = m_largeButtonDefs;
		object obj = 32;
		object obj2 = 0;
		object obj3 = 0;
		while (true)
		{
			ref int reference;
			if ((nint)obj2 < largeButtonDefs.Length)
			{
				if ((nint)obj3 >= largeButtonDefs2.Length)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ r10_v3 (LabelButton[])+v21 @ rcx_v4]");
				LabelButton labelButton = (LabelButton)0;
				if (labelButton.Type != a_key || labelButton.Disabled)
				{
					obj3++;
					obj += 8;
					obj2 = obj3;
					continue;
				}
				reference = ref *(int*)obj3;
				return true;
			}
			reference = ref *(int*)4294967295L;
			return false;
		}
		IndexOutOfRangeException ex = new IndexOutOfRangeException();
		return (byte)(int)ex != 0;
	}

	private unsafe bool GetDef(ESmallButtons a_key, out int a_index)
	{
		//IL_0022: Expected Obj, but got I4
		//IL_002b: Expected Obj, but got I4
		//IL_0034: Expected Obj, but got I4
		//IL_010d: Expected I4, but got Obj
		//IL_006a: Expected Obj, but got I
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Expected Obj, but got Unknown
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Expected Obj, but got Unknown
		SmallButton[] smallButtonDefs = m_smallButtonDefs;
		SmallButton[] smallButtonDefs2 = m_smallButtonDefs;
		object obj = 32;
		object obj2 = 0;
		object obj3 = 0;
		while (true)
		{
			ref int reference;
			if ((nint)obj2 < smallButtonDefs.Length)
			{
				if ((nint)obj3 >= smallButtonDefs2.Length)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v14 @ r10_v3 (SmallButton[])+v21 @ rcx_v4]");
				SmallButton smallButton = (SmallButton)0;
				if (smallButton.Type != a_key || smallButton.Disabled)
				{
					obj3++;
					obj += 8;
					obj2 = obj3;
					continue;
				}
				reference = ref *(int*)obj3;
				return true;
			}
			reference = ref *(int*)4294967295L;
			return false;
		}
		IndexOutOfRangeException ex = new IndexOutOfRangeException();
		return (byte)(int)ex != 0;
	}

	private UIV_LabelButton GetButton(UIV_LabelButton a_buttonPrefabIn)
	{
		if ((object)m_parent != null)
		{
			UIV_LabelButton uIV_LabelButton = m_parent.CreatePooledChild(a_buttonPrefabIn, m_buttonContainer);
			if ((object)uIV_LabelButton != null)
			{
				uIV_LabelButton.a_prefabRef = a_buttonPrefabIn;
				Action<UIV_ButtonWrapper> a_listener = EVENT_OnButtonSubmitted;
				if (uIV_LabelButton.OnSubmitted != null)
				{
					uIV_LabelButton.OnSubmitted.AddListener(a_listener);
					return uIV_LabelButton;
				}
			}
		}
		return (UIV_LabelButton)(object)new NullReferenceException();
	}

	private void EVENT_OnButtonSubmitted(UIV_ButtonWrapper a_obj)
	{
		if (m_mode == EMode.Toggle)
		{
			UIV_ButtonWrapper activeSelection = m_activeSelection;
			if ((object)m_activeSelection != null && ((UnityEngine.Object)activeSelection).m_CachedPtr != (IntPtr)0)
			{
				UIV_ButtonWrapper activeSelection2 = m_activeSelection;
				activeSelection2.m_toggled = false;
				activeSelection2.RefreshToggleState();
			}
			m_activeSelection = a_obj;
			UIV_ButtonWrapper activeSelection3 = m_activeSelection;
			activeSelection3.m_toggled = true;
			activeSelection3.RefreshToggleState();
		}
	}

	public unsafe void AddButton(LocalizedString a_string, Action<UIV_ButtonWrapper> a_callback)
	{
		//IL_0012: Expected VT, but got Ref
		//IL_006a: Expected Obj, but got I
		//IL_00c9: Expected Obj, but got I
		//IL_00ad: Expected I4, but got I8
		UIV_LabelButton button = GetButton(m_labelPrefab);
		object obj = default;
		button.SetLabel((LocalizedString)(&obj));
		button.OnSubmitted.AddListener(a_callback);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180012980");
		List<int> buttonData = m_buttonData;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rcx_v8 (System.Collections.Generic.List`1<System.Int32>)+1C]");
		_ = (nint)0 + (nint)1;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rcx_v8 (System.Collections.Generic.List`1<System.Int32>)+10]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rcx_v8 (System.Collections.Generic.List`1<System.Int32>)+18]");
		nint num = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ r8_v6+18]");
		if (num >= 0)
		{
			buttonData.AddWithResize(-1);
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rcx_v8 (System.Collections.Generic.List`1<System.Int32>)+18]");
		object obj3 = (nint)0 + (nint)1;
		_ = 4294967295L;
	}

	public unsafe void AddButton(ELabelButtons a_id, Action<UIV_ButtonWrapper> a_callback)
	{
		//IL_0020: Expected Obj, but got I4
		//IL_0035: Expected Obj, but got I
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Expected Obj, but got Unknown
		//IL_0130: Expected VT, but got Ref
		//IL_0188: Expected Obj, but got I
		//IL_01e2: Expected Obj, but got I
		LabelButton[] largeButtonDefs = m_largeButtonDefs;
		int num = 0;
		int num2 = 0;
		object obj = 32;
		UIV_LabelButton a_buttonPrefabIn;
		while (true)
		{
			if (num2 < largeButtonDefs.Length)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ rcx_v2 (LabelButton[])+v97 @ rcx_v6]");
				LabelButton labelButton = (LabelButton)0;
				if (labelButton.Type != a_id || labelButton.Disabled)
				{
					num++;
					obj += 8;
					num2 = num;
					continue;
				}
				LabelButton labelButton2 = largeButtonDefs[num];
				UIV_LabelButton overridePrefab = labelButton2.m_overridePrefab;
				a_buttonPrefabIn = (((object)labelButton2.m_overridePrefab == null || ((UnityEngine.Object)overridePrefab).m_CachedPtr == (IntPtr)0) ? m_labelPrefab : labelButton2.m_overridePrefab);
				break;
			}
			return;
		}
		UIV_LabelButton button = GetButton(a_buttonPrefabIn);
		object obj2 = default;
		button.SetLabel((LocalizedString)(&obj2));
		button.OnSubmitted.AddListener(a_callback);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180012980");
		List<int> buttonData = m_buttonData;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v101 @ rcx_v18 (System.Collections.Generic.List`1<System.Int32>)+1C]");
		_ = (nint)0 + (nint)1;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v101 @ rcx_v18 (System.Collections.Generic.List`1<System.Int32>)+10]");
		object obj3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v101 @ rcx_v18 (System.Collections.Generic.List`1<System.Int32>)+18]");
		nint num3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v86 @ r8_v8+18]");
		if (num3 >= 0)
		{
			buttonData.AddWithResize(num);
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v101 @ rcx_v18 (System.Collections.Generic.List`1<System.Int32>)+18]");
		object obj4 = (nint)0 + (nint)1;
	}

	public void AddButton(ESmallButtons a_id)
	{
		//IL_002a: Expected Obj, but got I4
		//IL_003f: Expected Obj, but got I
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Expected Obj, but got Unknown
		//IL_0173: Expected Obj, but got I
		//IL_01cd: Expected Obj, but got I
		SmallButton[] smallButtonDefs = m_smallButtonDefs;
		SmallButton[] smallButtonDefs2 = m_smallButtonDefs;
		int num = 0;
		int num2 = 0;
		object obj = 32;
		while (true)
		{
			if (num2 >= smallButtonDefs.Length)
			{
				return;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v59 @ rdx_v3 (SmallButton[])+v89 @ rcx_v5]");
			SmallButton smallButton = (SmallButton)0;
			if (smallButton.Type != a_id || smallButton.Disabled)
			{
				num++;
				obj += 8;
				num2 = num;
				continue;
			}
			SmallButton smallButton2 = smallButtonDefs2[num];
			UIV_ImageButton uIV_ImageButton = m_parent.CreatePooledChild(m_spritePrefab, m_socialsButtonContainer);
			uIV_ImageButton.m_image.sprite = smallButton2.Sprite;
			Action<UIV_ButtonWrapper> a_listener = OnSocialButtonPressed;
			uIV_ImageButton.OnSubmitted.AddListener(a_listener);
			((CallbackBase<Action<UIV_ButtonWrapper>>)(object)m_socialButtonVisuals).AddListener((Action<UIV_ButtonWrapper>)(object)uIV_ImageButton);
			List<int> smallButtonData = m_smallButtonData;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v94 @ rcx_v14 (System.Collections.Generic.List`1<System.Int32>)+1C]");
			_ = (nint)0 + (nint)1;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v94 @ rcx_v14 (System.Collections.Generic.List`1<System.Int32>)+10]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v94 @ rcx_v14 (System.Collections.Generic.List`1<System.Int32>)+18]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v80 @ r8_v10+18]");
			if (num3 < 0)
			{
				break;
			}
			smallButtonData.AddWithResize(num);
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v94 @ rcx_v14 (System.Collections.Generic.List`1<System.Int32>)+18]");
		object obj3 = (nint)0 + (nint)1;
	}

	public unsafe void AddButton(ELabelButtons a_id)
	{
		//IL_002a: Expected Obj, but got I4
		//IL_003f: Expected Obj, but got I
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Expected Obj, but got Unknown
		//IL_013a: Expected VT, but got Ref
		//IL_01ad: Expected Obj, but got I
		//IL_0207: Expected Obj, but got I
		LabelButton[] largeButtonDefs = m_largeButtonDefs;
		LabelButton[] largeButtonDefs2 = m_largeButtonDefs;
		int num = 0;
		int num2 = 0;
		object obj = 32;
		UIV_LabelButton a_buttonPrefabIn;
		while (true)
		{
			if (num2 < largeButtonDefs.Length)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v59 @ rdx_v3 (LabelButton[])+v99 @ rcx_v5]");
				LabelButton labelButton = (LabelButton)0;
				if (labelButton.Type != a_id || labelButton.Disabled)
				{
					num++;
					obj += 8;
					num2 = num;
					continue;
				}
				LabelButton labelButton2 = largeButtonDefs2[num];
				UIV_LabelButton overridePrefab = labelButton2.m_overridePrefab;
				a_buttonPrefabIn = (((object)labelButton2.m_overridePrefab == null || ((UnityEngine.Object)overridePrefab).m_CachedPtr == (IntPtr)0) ? m_labelPrefab : labelButton2.m_overridePrefab);
				break;
			}
			return;
		}
		UIV_LabelButton button = GetButton(a_buttonPrefabIn);
		object obj2 = default;
		button.SetLabel((LocalizedString)(&obj2));
		Action<UIV_ButtonWrapper> a_listener = OnButtonPressed;
		button.OnSubmitted.AddListener(a_listener);
		((CallbackBase<Action<UIV_ButtonWrapper>>)(object)m_buttonVisuals).AddListener((Action<UIV_ButtonWrapper>)(object)button);
		List<int> buttonData = m_buttonData;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v103 @ rcx_v19 (System.Collections.Generic.List`1<System.Int32>)+1C]");
		_ = (nint)0 + (nint)1;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v103 @ rcx_v19 (System.Collections.Generic.List`1<System.Int32>)+10]");
		object obj3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v103 @ rcx_v19 (System.Collections.Generic.List`1<System.Int32>)+18]");
		nint num3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v88 @ r8_v10+18]");
		if (num3 >= 0)
		{
			buttonData.AddWithResize(num);
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v103 @ rcx_v19 (System.Collections.Generic.List`1<System.Int32>)+18]");
		object obj4 = (nint)0 + (nint)1;
	}

	public unsafe bool TryGetActiveButton(ELabelButtons a_id, out UIV_LabelButton a_label)
	{
		//IL_001d: Expected Obj, but got I4
		//IL_0026: Expected Obj, but got I4
		//IL_002f: Expected Obj, but got I4
		//IL_01c3: Expected I4, but got Obj
		//IL_0065: Expected Obj, but got I
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Expected Obj, but got Unknown
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Expected Obj, but got Unknown
		ref UIV_LabelButton reference = ref *(UIV_LabelButton*)null;
		LabelButton[] largeButtonDefs = m_largeButtonDefs;
		object obj = 0;
		object obj2 = 0;
		object obj3 = 32;
		object obj4 = default;
		while (true)
		{
			if ((nint)obj2 < largeButtonDefs.Length)
			{
				if ((nint)obj >= largeButtonDefs.Length)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v89 @ rcx_v3 (LabelButton[])+v136 @ rcx_v9]");
				LabelButton labelButton = (LabelButton)0;
				if (labelButton.Type != a_id || labelButton.Disabled)
				{
					obj++;
					obj3 += 8;
					obj2 = obj;
					continue;
				}
				List<int> buttonData = m_buttonData;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18017AEC0");
				if ((nint)obj4 != -1)
				{
					List<UIV_LabelButton> buttonVisuals = m_buttonVisuals;
					if ((nint)obj4 < buttonVisuals._size)
					{
						UIV_LabelButton[] items = buttonVisuals._items;
						if ((nint)obj4 >= items.Length)
						{
							break;
						}
						reference = ref *(UIV_LabelButton*)items[obj4];
						return true;
					}
					System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
					break;
				}
			}
			return false;
		}
		IndexOutOfRangeException ex = new IndexOutOfRangeException();
		return (byte)(int)ex != 0;
	}

	private void OnButtonPressed(UIV_ButtonWrapper a_obj)
	{
		//IL_0013: Expected I, but got Obj
		//IL_0038: Expected I, but got Obj
		//IL_0048: Expected Obj, but got I
		//IL_011b: Expected Obj, but got I
		//IL_0084: Expected Obj, but got I
		//IL_013f: Expected Obj, but got I
		List<UIV_LabelButton> buttonVisuals = m_buttonVisuals;
		nint num = (nint)typeof(UIV_LabelButton);
		if ((object)a_obj == null)
		{
			goto IL_00b1;
		}
		nint num2 = (nint)a_obj;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ rcx_v8 (Il2CppClass<Core.UI.Visuals.Buttons.UIV_LabelButton>)+130]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v135 @ r8_v8 (Il2CppClass<Core.UI.Visuals.Buttons.UIV_ButtonWrapper>)+130]");
		nint num3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ rcx_v8 (Il2CppClass<Core.UI.Visuals.Buttons.UIV_LabelButton>)+130]");
		if (num3 >= 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v135 @ r8_v8 (Il2CppClass<Core.UI.Visuals.Buttons.UIV_ButtonWrapper>)+C8]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v153 @ rax_v18+FFFFFFF8+v136 @ rax_v17*8]");
			if (0 == (nint)typeof(UIV_LabelButton))
			{
				goto IL_00b1;
			}
		}
		goto IL_019f;
		IL_00b1:
		int num4 = Array.IndexOf((object[])buttonVisuals._items, (object)a_obj, 0, buttonVisuals._size);
		List<int> buttonData = m_buttonData;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ rcx_v10 (System.Collections.Generic.List`1<System.Int32>)+18]");
		if ((nint)num4 < (nint)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ rcx_v10 (System.Collections.Generic.List`1<System.Int32>)+10]");
			object obj3 = 0;
			LabelButton[] largeButtonDefs = m_largeButtonDefs;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v76 @ rcx_v11+20+v72 @ rax_v13 (System.Int32)*4]");
			object obj4 = 0;
			LabelButton labelButton = largeButtonDefs[obj4];
			if (labelButton.DefaultEvent != null)
			{
				labelButton.DefaultEvent.Invoke();
			}
			return;
		}
		System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
		goto IL_019f;
		IL_019f:
		throw new InvalidCastException();
	}

	private void OnSocialButtonPressed(UIV_ButtonWrapper a_obj)
	{
		//IL_0013: Expected I, but got Obj
		//IL_0038: Expected I, but got Obj
		//IL_0048: Expected Obj, but got I
		//IL_011b: Expected Obj, but got I
		//IL_0084: Expected Obj, but got I
		//IL_013f: Expected Obj, but got I
		List<UIV_ImageButton> socialButtonVisuals = m_socialButtonVisuals;
		nint num = (nint)typeof(UIV_ImageButton);
		if ((object)a_obj == null)
		{
			goto IL_00b1;
		}
		nint num2 = (nint)a_obj;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ rcx_v8 (Il2CppClass<Core.UI.Visuals.Buttons.UIV_ImageButton>)+130]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v135 @ r8_v8 (Il2CppClass<Core.UI.Visuals.Buttons.UIV_ButtonWrapper>)+130]");
		nint num3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ rcx_v8 (Il2CppClass<Core.UI.Visuals.Buttons.UIV_ImageButton>)+130]");
		if (num3 >= 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v135 @ r8_v8 (Il2CppClass<Core.UI.Visuals.Buttons.UIV_ButtonWrapper>)+C8]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v153 @ rax_v18+FFFFFFF8+v136 @ rax_v17*8]");
			if (0 == (nint)typeof(UIV_ImageButton))
			{
				goto IL_00b1;
			}
		}
		goto IL_019f;
		IL_00b1:
		int num4 = Array.IndexOf((object[])socialButtonVisuals._items, (object)a_obj, 0, socialButtonVisuals._size);
		List<int> smallButtonData = m_smallButtonData;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ rcx_v10 (System.Collections.Generic.List`1<System.Int32>)+18]");
		if ((nint)num4 < (nint)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ rcx_v10 (System.Collections.Generic.List`1<System.Int32>)+10]");
			object obj3 = 0;
			SmallButton[] smallButtonDefs = m_smallButtonDefs;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v76 @ rcx_v11+20+v72 @ rax_v13 (System.Int32)*4]");
			object obj4 = 0;
			SmallButton smallButton = smallButtonDefs[obj4];
			if (smallButton.DefaultEvent != null)
			{
				smallButton.DefaultEvent.Invoke();
			}
			return;
		}
		System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
		goto IL_019f;
		IL_019f:
		throw new InvalidCastException();
	}

	public unsafe void ClearButtons()
	{
		//IL_004d: Expected I, but got Obj
		//IL_0060: Expected I, but got Obj
		//IL_01ce: Expected Obj, but got I
		//IL_00b5: Expected I, but got Obj
		//IL_0740: Expected Obj, but got Ref
		//IL_01e5: Expected Obj, but got Ref
		//IL_01b9: Expected Obj, but got I4
		//IL_031d: Expected Obj, but got Ref
		//IL_0510: Expected Obj, but got I4
		//IL_0559: Expected Obj, but got I4
		//IL_059a: Expected I4, but got Obj
		//IL_059a: Expected Obj, but got I
		//IL_05e8: Expected Obj, but got I4
		//IL_0629: Expected I4, but got Obj
		//IL_0629: Expected Obj, but got I
		bool flag = m_menuSelectionGroup == null;
		UIV_ButtonWrapper menuSelectionGroup = (UIV_ButtonWrapper)(object)m_menuSelectionGroup;
		bool flag5;
		if (!flag)
		{
			m_menuSelectionGroup.PrevSelectedObject = null;
			UIV_ButtonWrapper activeSelection = m_activeSelection;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F3A66A]");
			bool flag2 = (nint)0 != 0;
			nint num = (nint)typeof(UnityEngine.Object);
			bool flag4;
			if ((object)m_activeSelection != null)
			{
				nint num2 = (nint)typeof(UnityEngine.Object);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v582 @ rcx_v60 (Il2CppClass<UnityEngine.Object>)+E4]");
				flag2 = (nint)0 != 0;
				bool flag3 = ((UnityEngine.Object)activeSelection).m_CachedPtr == (IntPtr)0;
				flag4 = !flag3;
				flag5 = false;
				num = (nint)typeof(UnityEngine.Object);
			}
			else
			{
				flag5 = false;
				flag4 = false;
			}
			if (!flag4)
			{
				menuSelectionGroup = (UIV_ButtonWrapper)num;
				goto IL_06cc;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011910");
			ELocalPlayerId ownerPlayerId = base.OwnerPlayerId;
			menuSelectionGroup = m_activeSelection;
			if ((object)m_activeSelection != null)
			{
				UIS_Button button = m_activeSelection.Button;
				if ((object)button != null)
				{
					GameObject obj = button.gameObject;
					SelectionManager selectionManager = default;
					bool flag6 = (object)selectionManager == null;
					menuSelectionGroup = (UIV_ButtonWrapper)(object)button;
					if (!flag6)
					{
						PlayerSelection playerSelection = selectionManager.Get(ownerPlayerId);
						bool flag7 = playerSelection == null;
						menuSelectionGroup = (UIV_ButtonWrapper)(object)selectionManager;
						if (!flag7)
						{
							playerSelection.ClearSelectedObject(obj);
							m_activeSelection = (UIV_ButtonWrapper)flag5;
							menuSelectionGroup = (UIV_ButtonWrapper)(object)playerSelection;
							goto IL_06cc;
						}
					}
				}
			}
		}
		goto IL_062f;
		IL_062f:
		throw new NullReferenceException();
		IL_06cc:
		if (m_buttonVisuals != null)
		{
			List<UIV_LabelButton>.Enumerator enumerator = default;
			if (enumerator.MoveNext())
			{
				UIV_LabelButton uIV_LabelButton = null;
				UIMenuController uIMenuController = (UIMenuController)(&enumerator);
				throw new NullReferenceException();
			}
			bool flag8 = m_socialButtonVisuals == null;
			menuSelectionGroup = (UIV_ButtonWrapper)(&enumerator);
			if (!flag8)
			{
				List<UIV_ImageButton>.Enumerator enumerator2 = default;
				if (enumerator2.MoveNext())
				{
					UIV_ImageButton uIV_ImageButton = null;
					UIMenuController uIMenuController = (UIMenuController)(&enumerator2);
					throw new NullReferenceException();
				}
				bool flag9 = m_separatorPool == null;
				menuSelectionGroup = (UIV_ButtonWrapper)(object)m_separatorPool;
				if (!flag9)
				{
					m_separatorPool.ReturnAll();
					menuSelectionGroup = (UIV_ButtonWrapper)(object)m_separatorPool;
					if (m_socialButtonVisuals != null)
					{
						bool flag10 = (object)m_socialsButtonContainer == null;
						menuSelectionGroup = (UIV_ButtonWrapper)(object)m_socialsButtonContainer;
						if (!flag10)
						{
							GameObject gameObject = m_socialsButtonContainer.gameObject;
							bool flag11 = (object)gameObject == null;
							menuSelectionGroup = (UIV_ButtonWrapper)(object)m_socialsButtonContainer;
							if (!flag11)
							{
								gameObject.SetActive(value: false);
								menuSelectionGroup = (UIV_ButtonWrapper)(object)m_buttonData;
								if (m_buttonData != null)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v146 @ rcx_v9 (Core.UI.Visuals.Buttons.UIV_ButtonWrapper)+1C]");
									_ = (nint)0 + (nint)1;
									((MonoBehaviour)menuSelectionGroup).m_CancellationTokenSource = (CancellationTokenSource)flag5;
									menuSelectionGroup = (UIV_ButtonWrapper)(object)m_buttonVisuals;
									if (m_buttonVisuals != null)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v146 @ rcx_v9 (Core.UI.Visuals.Buttons.UIV_ButtonWrapper)+1C]");
										_ = (nint)0 + (nint)1;
										((MonoBehaviour)menuSelectionGroup).m_CancellationTokenSource = (CancellationTokenSource)flag5;
										if ((nint)((MonoBehaviour)menuSelectionGroup).m_CancellationTokenSource > 0)
										{
											Array.Clear((Array)(nint)((UnityEngine.Object)menuSelectionGroup).m_CachedPtr, 0, (int)((MonoBehaviour)menuSelectionGroup).m_CancellationTokenSource);
										}
										menuSelectionGroup = (UIV_ButtonWrapper)(object)m_socialButtonVisuals;
										if (m_socialButtonVisuals != null)
										{
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v146 @ rcx_v9 (Core.UI.Visuals.Buttons.UIV_ButtonWrapper)+1C]");
											_ = (nint)0 + (nint)1;
											((MonoBehaviour)menuSelectionGroup).m_CancellationTokenSource = (CancellationTokenSource)flag5;
											if ((nint)((MonoBehaviour)menuSelectionGroup).m_CancellationTokenSource > 0)
											{
												Array.Clear((Array)(nint)((UnityEngine.Object)menuSelectionGroup).m_CachedPtr, 0, (int)((MonoBehaviour)menuSelectionGroup).m_CancellationTokenSource);
											}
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
		goto IL_062f;
	}

	private Selectable GetLeftMostSelectable()
	{
		//IL_01a8: Expected Obj, but got I4
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Expected Obj, but got Unknown
		//IL_0081: Expected I4, but got Obj
		//IL_01f4: Expected Obj, but got I4
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Expected Obj, but got Unknown
		//IL_022e->IL0152: Incompatible stack heights: 1 vs 0
		//IL_006f->IL0152: Incompatible stack heights: 1 vs 0
		//IL_009d->IL0152: Incompatible stack heights: 1 vs 0
		//IL_00c7->IL0152: Incompatible stack heights: 1 vs 0
		//IL_0133->IL0152: Incompatible stack heights: 2 vs 0
		//IL_00ff->IL0214: Incompatible stack heights: 2 vs 1
		//IL_0152->IL0233: Incompatible stack heights: 2 vs 1
		//IL_0104->IL0104: Incompatible stack heights: 2 vs 1
		if ((object)m_socialsButtonContainer != null)
		{
			Transform transform = m_socialsButtonContainer.transform;
			if ((object)transform != null)
			{
				bool flag = ((UnityEngine.Object)transform).m_CachedPtr == (IntPtr)0;
				bool flag2 = (nint)0 < (nint)0;
				object obj = Transform.get_childCount_Injected(((UnityEngine.Object)transform).m_CachedPtr);
				Transform transform2 = (Transform)(obj - 1);
				if (flag2)
				{
					goto IL_0104;
				}
				while ((object)m_socialsButtonContainer != null)
				{
					Transform transform3 = m_socialsButtonContainer.transform;
					if ((object)transform3 == null)
					{
						break;
					}
					Transform child = transform3.GetChild((int)transform2);
					if ((object)child == null)
					{
						break;
					}
					GameObject gameObject = child.gameObject;
					if ((object)gameObject == null)
					{
						break;
					}
					bool flag3 = ((UnityEngine.Object)gameObject).m_CachedPtr == (IntPtr)0;
					object obj2 = GameObject.get_activeSelf_Injected(((UnityEngine.Object)gameObject).m_CachedPtr);
					if (obj2 == null)
					{
						transform2 = (Transform)(transform2 - 1);
						if ((nint)obj2 >= 0)
						{
							continue;
						}
						goto IL_0104;
					}
					UIV_ImageButton component = child.GetComponent<UIV_ImageButton>();
					if ((object)component == null)
					{
						break;
					}
					return component.Button;
				}
			}
		}
		throw new NullReferenceException();
		IL_0104:
		return null;
	}

	private Selectable GetTopMostSelectable()
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Expected Obj, but got Unknown
		//IL_002d: Expected Obj, but got I4
		//IL_0036: Expected Obj, but got I4
		//IL_0079: Expected Obj, but got I
		//IL_008f: Expected Obj, but got I
		//IL_0098: Expected Obj, but got I4
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Expected Obj, but got Unknown
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Expected Obj, but got Unknown
		//IL_00d2: Expected I4, but got Obj
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Expected Obj, but got Unknown
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Expected Obj, but got Unknown
		LabelGroup[] groups = m_groups;
		object obj = m_groups + 32;
		UIV_LabelButton a_label = null;
		object obj2 = 0;
		object obj3 = 0;
		while (true)
		{
			if ((nint)obj2 < groups.Length)
			{
				if ((nint)obj3 >= groups.Length)
				{
					break;
				}
				object obj4 = obj;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v55 @ rsi_v6+10]");
				object obj5 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v55 @ rsi_v6+10]");
				object obj6 = (nint)0 + (nint)32;
				object obj7 = 0;
				while (true)
				{
					object obj8 = obj7;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v56 @ rsi_v7+18]");
					if ((nint)obj8 >= 0)
					{
						break;
					}
					object obj9 = obj7;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v56 @ rsi_v7+18]");
					if ((nint)obj9 >= 0)
					{
						goto end_IL_018e;
					}
					if (!TryGetActiveButton((ELabelButtons)obj6, out a_label))
					{
						obj7++;
						obj6 += 4;
						continue;
					}
					return a_label.Button;
				}
				obj3++;
				obj += 8;
				obj2 = obj3;
				continue;
			}
			return null;
			continue;
			end_IL_018e:
			break;
		}
		return (Selectable)(object)new IndexOutOfRangeException();
	}

	private unsafe void SetNavigation()
	{
		//IL_01ad: Expected Obj, but got I
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Expected Obj, but got Unknown
		//IL_011b: Expected I, but got Obj
		//IL_02c9: Expected I, but got Obj
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Expected Obj, but got Unknown
		//IL_0204: Unknown result type (might be due to invalid IL or missing references)
		//IL_0209: Expected Obj, but got Unknown
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Expected Obj, but got Unknown
		//IL_0438: Expected I, but got Obj
		//IL_027b: Expected VT, but got Ref
		//IL_0284: Unknown result type (might be due to invalid IL or missing references)
		//IL_0289: Expected Obj, but got Unknown
		//IL_023e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Expected Obj, but got Unknown
		//IL_0471: Expected I4, but got Obj
		//IL_047a: Expected VT, but got I4
		//IL_0488: Expected I4, but got Obj
		//IL_048d: Expected I, but got Obj
		//IL_0678: Expected Obj, but got I
		//IL_04d9: Expected VT, but got Ref
		//IL_04e7: Expected Obj, but got I4
		//IL_0509: Expected VT, but got I4
		//IL_040f: Expected Obj, but got I4
		//IL_0adc: Expected I, but got Obj
		//IL_0a67: Expected I, but got Obj
		//IL_0641: Expected Obj, but got I
		//IL_064a: Unknown result type (might be due to invalid IL or missing references)
		//IL_064f: Expected Obj, but got Unknown
		//IL_0657: Unknown result type (might be due to invalid IL or missing references)
		//IL_065c: Expected Obj, but got Unknown
		//IL_0b86: Expected Obj, but got Ref
		//IL_054f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0554: Expected Obj, but got Unknown
		//IL_05a2: Expected VT, but got Ref
		//IL_05d4: Expected VT, but got Ref
		//IL_05dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e2: Expected Obj, but got Unknown
		//IL_0600: Expected VT, but got I4
		//IL_0c05: Expected VT, but got Obj
		//IL_0c0d: Expected I, but got Obj
		//IL_08d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_08d8: Expected Obj, but got Unknown
		//IL_087b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0880: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
		LabelGroup[] groups = m_groups;
		bool flag = m_groups == null;
		UIV_LabelButton a_label = null;
		UIV_LabelButton uIV_LabelButton = null;
		bool flag2 = default;
		nint num = (nint)(&flag2);
		nint num2 = (nint)(&flag2);
		if (!flag)
		{
			nint num3 = default;
			UIS_Button uIS_Button = default;
			while ((nint)uIV_LabelButton < groups.Length)
			{
				LabelGroup labelGroup = groups[(object)uIV_LabelButton];
				ELabelButtons[] buttons = labelGroup.Buttons;
				UIV_LabelButton uIV_LabelButton2 = null;
				while ((nint)uIV_LabelButton2 < buttons.Length)
				{
					bool flag3 = TryGetActiveButton((ELabelButtons)(int)System.Runtime.CompilerServices.Unsafe.AsPointer(ref buttons[(object)uIV_LabelButton2]), out a_label);
					bool flag4 = !flag3;
					num = (nint)this;
					if (!flag4)
					{
						UIS_Button button = a_label.Button;
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180012190");
						num = num3;
					}
					uIV_LabelButton2 = (UIV_LabelButton)(uIV_LabelButton2 + 1);
					uIS_Button = null;
				}
				uIV_LabelButton = (UIV_LabelButton)(uIV_LabelButton + 1);
			}
			if (num3 != 0)
			{
				((List<Selectable>)null).AddWithResize((Selectable)0);
				UIV_LabelButton uIV_LabelButton3 = null;
				Selectable selectable = null;
				object obj = default;
				object obj5 = default;
				object obj7 = default;
				Selectable selectable2 = default;
				object obj8 = default;
				while (System.Runtime.CompilerServices.Unsafe.As<UIV_LabelButton, UIntPtr>(ref uIV_LabelButton3) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj))
				{
					if ((nint)uIV_LabelButton3 >= 1)
					{
						object obj2 = uIV_LabelButton3 - 1;
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180015AC0");
					}
					object obj3 = uIV_LabelButton3 + 1;
					bool flag5 = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj3) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj);
					object obj4 = obj5;
					if (!flag5)
					{
						object obj6 = uIV_LabelButton3 + 1;
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180015AC0");
						obj4 = obj7;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180015AC0");
					selectable2.navigation = (Navigation)(&obj8);
					UIV_LabelButton uIV_LabelButton4 = (UIV_LabelButton)(uIV_LabelButton3 + 1);
					uIS_Button = (UIS_Button)(object)uIV_LabelButton3;
					uIV_LabelButton3 = uIV_LabelButton4;
					selectable = selectable2;
				}
				List<UIV_ImageButton> socialButtonVisuals = m_socialButtonVisuals;
				bool flag6 = m_socialButtonVisuals == null;
				num = (nint)selectable;
				if (!flag6)
				{
					int num4 = socialButtonVisuals._size;
					Selectable selectable3 = default;
					object obj9 = default;
					Selectable selectable5 = default;
					Navigation navigation = default;
					object obj17 = default;
					Selectable selectable8 = default;
					object obj18 = default;
					List<Selectable>.Enumerator enumerator2 = default;
					List<Selectable>.Enumerator enumerator3 = default;
					while (true)
					{
						num4--;
						if (num4 >= 0)
						{
							List<UIV_ImageButton> socialButtonVisuals2 = m_socialButtonVisuals;
							if (m_socialButtonVisuals == null)
							{
								break;
							}
							if (num4 < socialButtonVisuals2._size)
							{
								UIV_ImageButton[] items = socialButtonVisuals2._items;
								UIS_Button button2 = items[num4].Button;
								int version = ((List<object>)(object)selectable3)._version + 1;
								((List<object>)(object)selectable3)._version = version;
								selectable = (Selectable)(object)((List<object>)(object)selectable3)._items;
								if (((List<object>)(object)selectable3)._size >= (nint)((MonoBehaviour)selectable).m_CancellationTokenSource)
								{
									((List<object>)(object)selectable3).AddWithResize((object)button2);
									uIS_Button = button2;
									selectable = selectable3;
								}
								else
								{
									int size = ((List<object>)(object)selectable3)._size + 1;
									((List<object>)(object)selectable3)._size = size;
									((List<Selectable>)(object)selectable).AddWithResize((Selectable)((List<object>)(object)selectable3)._size);
									uIS_Button = button2;
								}
								continue;
							}
							System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
							selectable = null;
							break;
						}
						bool flag7 = (object)selectable3 == null;
						num = (nint)selectable;
						if (!flag7)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
							bool flag8 = obj9 == null;
							Selectable selectable4 = null;
							bool flag9 = (byte)(int)uIS_Button != 0;
							List<Selectable>.Enumerator enumerator = (List<Selectable>.Enumerator)0;
							nint num5 = 0;
							UINavigationHelper.EDirection eDirection = (UINavigationHelper.EDirection)selectable3;
							num = unchecked((nint)null);
							if (!flag8)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180015AC0");
								bool flag10 = (object)selectable5 == null;
								selectable = null;
								if (flag10)
								{
									throw new NullReferenceException();
								}
								selectable5.navigation = (Navigation)(&navigation);
								selectable4 = null;
								object obj10 = 1;
								flag9 = false;
								Selectable selectable6 = selectable5;
								object obj11 = obj9;
								enumerator = (List<Selectable>.Enumerator)0;
								num5 = (nint)(&navigation);
								eDirection = UINavigationHelper.EDirection.Left;
								Selectable selectable7 = selectable5;
								while (true)
								{
									bool flag11 = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj10) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj11);
									num = (nint)selectable7;
									if (flag11)
									{
										break;
									}
									nint num6 = (nint)selectable3;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1618 @ r10_v20 (Il2CppClass<UnityEngine.UI.Selectable>)+12E]");
									if ((nint)0 >= (nint)0)
									{
										goto IL_0578;
									}
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1618 @ r10_v20 (Il2CppClass<UnityEngine.UI.Selectable>)+B0]");
									flag9 = false;
									UIV_LabelButton uIV_LabelButton5 = null;
									while (true)
									{
										object obj12 = (object)uIV_LabelButton5 + (object)uIV_LabelButton5;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1464 @ r9_v46 (System.Boolean)+v2721 @ rax_v167*8]");
										if ((nint)0 == 0)
										{
											break;
										}
										uIV_LabelButton5 = (UIV_LabelButton)(uIV_LabelButton5 + 1);
										UIV_LabelButton uIV_LabelButton6 = uIV_LabelButton5;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1618 @ r10_v20 (Il2CppClass<UnityEngine.UI.Selectable>)+12E]");
										if ((nint)uIV_LabelButton6 < 0)
										{
											continue;
										}
										goto IL_0578;
									}
									object obj13 = (object)uIV_LabelButton5 + (object)uIV_LabelButton5;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1464 @ r9_v46 (System.Boolean)+8+v2825 @ rcx_v93*8]");
									object obj14 = (nint)0 << 4;
									object obj15 = obj14 + 312;
									object obj16 = obj15 + num6;
									goto IL_0aea;
									IL_0578:
									Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1804B7C00");
									obj16 = obj17;
									goto IL_0aea;
									IL_0aea:
									Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v2830 @ r8_v61] (should have been resolved before IL gen)");
									bool flag12 = (object)selectable6 == null;
									selectable = selectable3;
									if (!flag12)
									{
										selectable6.navigation = (Navigation)(&navigation);
										bool flag13 = (object)selectable8 == null;
										selectable = selectable6;
										if (!flag13)
										{
											selectable8.navigation = (Navigation)(&obj18);
											obj10++;
											selectable4 = null;
											selectable6 = selectable8;
											obj11 = obj9;
											enumerator = (List<Selectable>.Enumerator)0;
											num5 = (nint)(&obj18);
											eDirection = UINavigationHelper.EDirection.Left;
											selectable7 = selectable8;
											continue;
										}
										throw new NullReferenceException();
									}
									throw new NullReferenceException();
								}
							}
							bool flag14 = (object)selectable3 == null;
							selectable = (Selectable)num;
							if (!flag14)
							{
								if ((nint)((MonoBehaviour)selectable3).m_CancellationTokenSource > 0)
								{
									List<int> buttonData = m_buttonData;
									if (m_buttonData == null)
									{
										throw new NullReferenceException();
									}
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v2180 @ rax_v97 (System.Collections.Generic.List`1<System.Int32>)+18]");
									if ((nint)0 > (nint)0)
									{
										Selectable leftMostSelectable = GetLeftMostSelectable();
										if ((int)(~num3) != 0)
										{
											throw new NullReferenceException();
										}
										while (enumerator2.MoveNext())
										{
											UINavigationHelper.Connect(null, leftMostSelectable, UINavigationHelper.EDirection.Right, a_oneWay: true);
											eDirection = UINavigationHelper.EDirection.Right;
										}
										LabelGroup[] groups2 = m_groups;
										bool flag15 = m_groups == null;
										UIV_LabelButton a_label2 = null;
										UIV_LabelButton uIV_LabelButton7 = null;
										selectable = (Selectable)(&enumerator2);
										if (flag15)
										{
											throw new NullReferenceException();
										}
										Selectable selectable10;
										while (true)
										{
											if ((nint)uIV_LabelButton7 < groups2.Length)
											{
												if ((nint)uIV_LabelButton7 < groups2.Length)
												{
													LabelGroup labelGroup2 = groups2[(object)uIV_LabelButton7];
													if (groups2[(object)uIV_LabelButton7] != null)
													{
														ELabelButtons[] buttons2 = labelGroup2.Buttons;
														bool flag16 = labelGroup2.Buttons == null;
														UIV_LabelButton uIV_LabelButton8 = null;
														Selectable selectable9 = selectable;
														if (!flag16)
														{
															while ((nint)uIV_LabelButton8 < buttons2.Length)
															{
																bool flag17 = (nint)uIV_LabelButton8 >= buttons2.Length;
																selectable = selectable9;
																if (!flag17)
																{
																	if (!TryGetActiveButton((ELabelButtons)(int)System.Runtime.CompilerServices.Unsafe.AsPointer(ref buttons2[(object)uIV_LabelButton8]), out a_label2))
																	{
																		uIV_LabelButton8 = (UIV_LabelButton)(uIV_LabelButton8 + 1);
																		eDirection = (UINavigationHelper.EDirection)(int)(&a_label2);
																		selectable9 = (Selectable)(object)this;
																		continue;
																	}
																	goto IL_0893;
																}
																throw new IndexOutOfRangeException();
															}
															uIV_LabelButton7 = (UIV_LabelButton)(uIV_LabelButton7 + 1);
															selectable = selectable9;
															continue;
														}
														throw new NullReferenceException();
													}
													throw new NullReferenceException();
												}
												throw new IndexOutOfRangeException();
											}
											selectable10 = null;
											break;
											IL_0893:
											if ((object)a_label2 != null)
											{
												UIS_Button button3 = a_label2.Button;
												selectable10 = button3;
												break;
											}
											throw new NullReferenceException();
										}
										if ((object)selectable3 == null)
										{
											throw new NullReferenceException();
										}
										while (enumerator3.MoveNext())
										{
											UINavigationHelper.Connect(null, selectable10, UINavigationHelper.EDirection.Up, a_oneWay: true);
											UINavigationHelper.Connect(null, selectable10, UINavigationHelper.EDirection.Down, a_oneWay: true);
										}
										UINavigationHelper.Connect(selectable10, leftMostSelectable, UINavigationHelper.EDirection.Right);
										selectable4 = null;
										flag9 = false;
										enumerator = (List<Selectable>.Enumerator)selectable3;
										num5 = (nint)leftMostSelectable;
										eDirection = UINavigationHelper.EDirection.Right;
									}
								}
								Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1806BB620");
								Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1806BB620");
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
			throw new NullReferenceException();
		}
		throw new NullReferenceException();
	}

	public unsafe void ActivatePanel<T>(bool a_andSelect, Action<UIV_GameMenuPanel> a_customInit = null) where T : UIV_GameMenuPanel
	{
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Expected Obj, but got Unknown
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Expected Obj, but got Unknown
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Expected Obj, but got Unknown
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Expected Obj, but got Unknown
		//IL_015f: Expected VT, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [methodInfo @ r9 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		UIV_GameMenuPanel[] registeredPanels = m_registeredPanels;
		object obj = m_registeredPanels + 32;
		object obj2 = null;
		object obj3 = null;
		object obj4 = default;
		while ((nint)obj3 < registeredPanels.Length)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
			if (obj4 == null)
			{
				obj2++;
				obj += 8;
				obj3 = obj2;
				continue;
			}
			ActivatePanel((UIV_GameMenuPanel)obj, a_andSelect, a_customInit);
			return;
		}
		object obj5 = null;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
		object obj7 = default;
		object obj6 = obj7 + 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
		object obj8 = default;
		obj5 = obj8;
		System.ParamsArray paramsArray = new System.ParamsArray(obj5);
		object obj9 = default;
		string a_message = string.FormatHelper((IFormatProvider)null, "Unable to find panel {0}", (System.ParamsArray)(&obj9));
		Log.Error(a_message);
	}

	public void ActivatePanel(UIV_GameMenuPanel a_panel, bool a_andSelect, Action<UIV_GameMenuPanel> a_customInit = null)
	{
		//IL_032e: Expected Obj, but got I4
		//IL_0348: Expected Obj, but got I4
		UIV_GameMenuPanel activePanel = m_activePanel;
		bool flag = (object)m_activePanel == null;
		bool flag2 = (object)a_panel == null;
		object obj = flag2 & flag;
		bool flag3 = obj == null;
		object obj2 = !flag3;
		if (obj2 != null)
		{
			return;
		}
		bool flag4;
		if ((object)m_activePanel != null)
		{
			if ((object)a_panel != null)
			{
				object obj3 = (object)a_panel - (object)m_activePanel;
				flag4 = obj3 == null;
			}
			else
			{
				flag4 = ((UnityEngine.Object)activePanel).m_CachedPtr == (IntPtr)0;
			}
		}
		else
		{
			flag4 = ((UnityEngine.Object)a_panel).m_CachedPtr == (IntPtr)0;
		}
		if (flag4)
		{
			return;
		}
		UIV_GameMenuPanel activePanel2 = m_activePanel;
		if ((object)m_activePanel != null && ((UnityEngine.Object)activePanel2).m_CachedPtr != (IntPtr)0)
		{
			m_activePanel.Deactivate();
			bool flag6;
			if ((object)a_panel != null)
			{
				bool flag5 = ((UnityEngine.Object)a_panel).m_CachedPtr == (IntPtr)0;
				flag6 = flag5;
			}
			else
			{
				flag6 = true;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180002240");
			object obj4 = default;
			if (obj4 != null)
			{
				bool flag7 = ((List<object>)(object)m_providerStack).Remove((object)m_activePanel);
				if (flag6)
				{
					RefreshProvider(a_andSelect);
				}
			}
		}
		m_activePanel = a_panel;
		UIV_GameMenuPanel activePanel3 = m_activePanel;
		bool a_show;
		if ((object)m_activePanel != null && ((UnityEngine.Object)activePanel3).m_CachedPtr != (IntPtr)0)
		{
			Action<UIV_GameMenuPanel> action = default;
			if (action != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v387 @ r9_v3 (System.Action`1<Core.UI.GameMenu.UIV_GameMenuPanel>)+18] (should have been resolved before IL gen)");
			}
			m_activePanel.Activate();
			PushProvider(m_activePanel, a_andSelect);
			m_panel.Activate();
			float contentsHeight = m_activePanel.ContentsHeight;
			Vector2 sizeDelta = m_panelContentsRect.sizeDelta;
			Vector2 parentSize = m_panelContentsRect.GetParentSize();
			Vector2 anchorMax = m_panelContentsRect.anchorMax;
			Vector2 anchorMin = m_panelContentsRect.anchorMin;
			Vector2 sizeDelta2 = default;
			m_panelContentsRect.sizeDelta = sizeDelta2;
			a_show = false;
		}
		else
		{
			m_panel.Deactivate();
			a_show = true;
		}
		TrySetSocialState(a_show);
	}

	public void DeactivatePanel(UIV_GameMenuPanel a_panel)
	{
		ActivatePanel(null, a_andSelect: false);
	}

	public void INPUT_NewGame()
	{
	}

	public void INPUT_Continue()
	{
	}

	public void INPUT_Quit()
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		GameManager gameManager = default;
		SKUDataSetup sKU = gameManager.SKU;
		if (sKU.ShowExitSplash)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F28467]");
			if ((nint)0 == 0)
			{
				_ = 1;
			}
			int num = PlayerPrefs.GetInt("HasSubscribedToNewsletter", 0);
			if (num != 1)
			{
				UIMenu_ExitSplash uIMenu_ExitSplash = IUIStack.OpenPrimary<UIMenu_ExitSplash>();
				return;
			}
		}
		Application.Quit();
	}

	public void INPUT_Credits()
	{
		UIMenu_Credits uIMenu_Credits = IUIStack.OpenPrimary<UIMenu_Credits>();
	}

	public void INPUT_Load()
	{
		//IL_0013: Expected I, but got Obj
		//IL_001b: Expected I, but got Obj
		//IL_002b: Expected Obj, but got I
		//IL_0067: Expected Obj, but got I
		UIV_GameMenuPanel activePanel = m_activePanel;
		if ((object)m_activePanel != null)
		{
			nint num = (nint)typeof(UIV_LoadSavePanel);
			nint num2 = (nint)activePanel;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v48 @ r8_v5 (Il2CppClass<Core.UI.Menus.LoadSave.UIV_LoadSavePanel>)+130]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ r9_v10 (Il2CppClass<Core.UI.GameMenu.UIV_GameMenuPanel>)+130]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v48 @ r8_v5 (Il2CppClass<Core.UI.Menus.LoadSave.UIV_LoadSavePanel>)+130]");
			if (num3 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ r9_v10 (Il2CppClass<Core.UI.GameMenu.UIV_GameMenuPanel>)+C8]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ rax_v22+FFFFFFF8+v50 @ rax_v21*8]");
				if (0 == (nint)typeof(UIV_LoadSavePanel))
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v34 @ rdx_v1 (Core.UI.GameMenu.UIV_GameMenuPanel)+A8]");
					if ((nint)0 != 2)
					{
						ActivatePanel(null, a_andSelect: false);
					}
				}
			}
		}
		Action<UIV_GameMenuPanel> a_customInit = <>c.<>9__86_0;
		if (<>c.<>9__86_0 == null)
		{
			a_customInit = (<>c.<>9__86_0 = (UIV_GameMenuPanel p) =>
			{
				//IL_00a4: Expected I, but got Obj
				//IL_000d: Expected I, but got Obj
				//IL_001d: Expected Obj, but got I
				//IL_0059: Expected Obj, but got I
				nint num4 = (nint)typeof(UIV_LoadSavePanel);
				nint num5 = (nint)p;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rdx_v1 (Il2CppClass<Core.UI.Menus.LoadSave.UIV_LoadSavePanel>)+130]");
				object obj3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ r8_v2 (Il2CppClass<Core.UI.GameMenu.UIV_GameMenuPanel>)+130]");
				nint num6 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rdx_v1 (Il2CppClass<Core.UI.Menus.LoadSave.UIV_LoadSavePanel>)+130]");
				if (num6 >= 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ r8_v2 (Il2CppClass<Core.UI.GameMenu.UIV_GameMenuPanel>)+C8]");
					object obj4 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ rax_v6+FFFFFFF8+v42 @ rax_v5*8]");
					if (0 == (nint)typeof(UIV_LoadSavePanel))
					{
						_ = 2;
						((UIV_LoadSavePanel)p).Refresh();
						return;
					}
				}
				throw new InvalidCastException();
			});
		}
		ActivatePanel<UIV_LoadSavePanel>(a_andSelect: true, a_customInit);
	}

	public void INPUT_Save()
	{
		//IL_0013: Expected I, but got Obj
		//IL_001b: Expected I, but got Obj
		//IL_002b: Expected Obj, but got I
		//IL_0067: Expected Obj, but got I
		UIV_GameMenuPanel activePanel = m_activePanel;
		if ((object)m_activePanel != null)
		{
			nint num = (nint)typeof(UIV_LoadSavePanel);
			nint num2 = (nint)activePanel;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v48 @ r8_v5 (Il2CppClass<Core.UI.Menus.LoadSave.UIV_LoadSavePanel>)+130]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ r9_v10 (Il2CppClass<Core.UI.GameMenu.UIV_GameMenuPanel>)+130]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v48 @ r8_v5 (Il2CppClass<Core.UI.Menus.LoadSave.UIV_LoadSavePanel>)+130]");
			if (num3 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v49 @ r9_v10 (Il2CppClass<Core.UI.GameMenu.UIV_GameMenuPanel>)+C8]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ rax_v22+FFFFFFF8+v50 @ rax_v21*8]");
				if (0 == (nint)typeof(UIV_LoadSavePanel))
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v34 @ rdx_v1 (Core.UI.GameMenu.UIV_GameMenuPanel)+A8]");
					if ((nint)0 != 1)
					{
						ActivatePanel(null, a_andSelect: false);
					}
				}
			}
		}
		Action<UIV_GameMenuPanel> a_customInit = <>c.<>9__87_0;
		if (<>c.<>9__87_0 == null)
		{
			a_customInit = (<>c.<>9__87_0 = (UIV_GameMenuPanel p) =>
			{
				//IL_00a4: Expected I, but got Obj
				//IL_000d: Expected I, but got Obj
				//IL_001d: Expected Obj, but got I
				//IL_0059: Expected Obj, but got I
				nint num4 = (nint)typeof(UIV_LoadSavePanel);
				nint num5 = (nint)p;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rdx_v1 (Il2CppClass<Core.UI.Menus.LoadSave.UIV_LoadSavePanel>)+130]");
				object obj3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ r8_v2 (Il2CppClass<Core.UI.GameMenu.UIV_GameMenuPanel>)+130]");
				nint num6 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rdx_v1 (Il2CppClass<Core.UI.Menus.LoadSave.UIV_LoadSavePanel>)+130]");
				if (num6 >= 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ r8_v2 (Il2CppClass<Core.UI.GameMenu.UIV_GameMenuPanel>)+C8]");
					object obj4 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ rax_v6+FFFFFFF8+v42 @ rax_v5*8]");
					if (0 == (nint)typeof(UIV_LoadSavePanel))
					{
						_ = 1;
						((UIV_LoadSavePanel)p).Refresh();
						return;
					}
				}
				throw new InvalidCastException();
			});
		}
		ActivatePanel<UIV_LoadSavePanel>(a_andSelect: true, a_customInit);
	}

	public void INPUT_OnProfilePressed()
	{
		//IL_000d: Expected I, but got Obj
		//IL_001b: Expected I, but got Obj
		//IL_002b: Expected Obj, but got I
		//IL_0067: Expected Obj, but got I
		UIV_GameMenuPanel activePanel = m_activePanel;
		if ((object)m_activePanel != null)
		{
			nint num = (nint)activePanel;
			nint num2 = (nint)typeof(UIV_TownSelectPanel);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v45 @ rdx_v3 (Il2CppClass<Core.UI.Menus.TownSelect.UIV_TownSelectPanel>)+130]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v44 @ r8_v3 (Il2CppClass<Core.UI.GameMenu.UIV_GameMenuPanel>)+130]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v45 @ rdx_v3 (Il2CppClass<Core.UI.Menus.TownSelect.UIV_TownSelectPanel>)+130]");
			if (num3 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v44 @ r8_v3 (Il2CppClass<Core.UI.GameMenu.UIV_GameMenuPanel>)+C8]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v62 @ rax_v6+FFFFFFF8+v46 @ rax_v5*8]");
				if (0 == (nint)typeof(UIV_TownSelectPanel))
				{
					ActivatePanel(null, a_andSelect: false);
					return;
				}
			}
		}
		ActivatePanel<UIV_TownSelectPanel>(a_andSelect: true);
	}

	public void INPUT_Options()
	{
		UIMenu_Options uIMenu_Options = IUIStack.OpenPrimary<UIMenu_Options>();
	}

	public void INPUT_Feedback()
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		GameManager gameManager = default;
		SKUDataSetup sKU = gameManager.SKU;
		if (sKU.EnableFeedback)
		{
			UIMenu_Feedback uIMenu_Feedback = IUIStack.OpenPrimary<UIMenu_Feedback>();
		}
	}

	public void INPUT_Help()
	{
		UIMenu_Help uIMenu_Help = IUIStack.OpenPrimary<UIMenu_Help>();
	}

	public void INPUT_Unstuck()
	{
		//IL_000d: Expected I, but got Obj
		//IL_001b: Expected I, but got Obj
		//IL_002b: Expected Obj, but got I
		//IL_0067: Expected Obj, but got I
		//IL_0103: Expected Obj, but got I
		UIMenuController parent = m_parent;
		if ((object)m_parent == null)
		{
			return;
		}
		nint num = (nint)parent;
		nint num2 = (nint)typeof(UIMenu_Pause);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v47 @ rdx_v2 (Il2CppClass<Core.UI.Menus.Pause.UIMenu_Pause>)+130]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v46 @ r8_v2 (Il2CppClass<Core.UI.UIMenuController>)+130]");
		nint num3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v47 @ rdx_v2 (Il2CppClass<Core.UI.Menus.Pause.UIMenu_Pause>)+130]");
		if (num3 < 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v46 @ r8_v2 (Il2CppClass<Core.UI.UIMenuController>)+C8]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v64 @ rax_v5+FFFFFFF8+v48 @ rax_v4*8]");
		if (0 == (nint)typeof(UIMenu_Pause))
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C160");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v65 @ rax_v6+60]");
			if ((nint)0 == 2)
			{
				int ownerActorId = OwnerActorId;
				CMD_Unstuck.Run(ownerActorId);
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v162 @ rax_v11+90]");
				((MonoStateMachine)0).SetState<GameState_Run>();
			}
		}
	}

	public void INPUT_JoinMP()
	{
		UIMenu_JoinGame uIMenu_JoinGame = IUIStack.OpenPrimary<UIMenu_JoinGame>();
	}

	public void INPUT_Wishlist()
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F27B94]");
		if ((nint)0 == 0)
		{
			_ = 1;
		}
		SteamFriends.ActivateGameOverlayToWebPage("https://store.steampowered.com/app/2195120/GoGo_Town/");
	}

	private void INPUT_OnRoadmapPressed(UIV_ButtonWrapper a_obj)
	{
		UIMenu_Roadmap uIMenu_Roadmap = IUIStack.OpenPrimary<UIMenu_Roadmap>();
	}

	public void INPUT_OpenURL(string a_url)
	{
		SteamFriends.ActivateGameOverlayToWebPage(a_url);
	}

	public UIV_GameMenu()
	{
		List<IGameMenuButtonProvider> providerStack = new List<IGameMenuButtonProvider>();
		m_providerStack = providerStack;
		m_buttonVisuals = new List<UIV_LabelButton>();
		m_socialButtonVisuals = new List<UIV_ImageButton>();
		m_buttonData = new List<int>();
		m_smallButtonData = new List<int>();
		OnCancel = new Core.Utils.Callback();
		base..ctor();
	}
}
