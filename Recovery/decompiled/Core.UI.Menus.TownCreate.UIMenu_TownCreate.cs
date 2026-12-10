using System;
using System.Collections.Generic;
using Core.Events;
using Core.Input.Wrapper;
using Core.Level;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Platform;
using Core.SKUData;
using Core.Saving;
using Core.Serialization;
using Core.States;
using Core.UI.Menus.Prompt;
using Core.UI.PlayerModules;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using Core.Utils;
using Cpp2ILInjected;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Core.UI.Menus.TownCreate;

public class UIMenu_TownCreate : UIMenuController
{
	public enum EMode
	{
		Create,
		Edit
	}

	private UIS_TextInput m_textInput;

	private UIV_ButtonWrapper m_submitButton;

	private bool m_pending;

	private EMode m_mode;

	private TownProfileInfo m_editInfo;

	public override bool AddCancelAction => true;

	public void SetCreate()
	{
		m_mode = EMode.Create;
	}

	public void SetEdit(TownProfileInfo a_info)
	{
		m_mode = EMode.Edit;
		m_editInfo = a_info;
		UIS_TextInput textInput = m_textInput;
		string uIName = m_editInfo.UIName;
		textInput.m_inputField.SetText(uIName, true);
	}

	protected override void RegisterEventsInternal()
	{
		base.RegisterEventsInternal();
		UIV_ButtonWrapper submitButton = m_submitButton;
		Action<UIV_ButtonWrapper> a_listener = EVENT_OnSubmit;
		submitButton.OnSubmitted.AddListener(a_listener);
	}

	protected override void DeregisterEventsInternal()
	{
		//IL_0062: Expected Obj, but got I
		base.DeregisterEventsInternal();
		UIV_ButtonWrapper submitButton = m_submitButton;
		Callback<UIV_ButtonWrapper> onSubmitted = submitButton.OnSubmitted;
		Action<UIV_ButtonWrapper> item = EVENT_OnSubmit;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ rdi_v3 (Core.Utils.Callback`1<Core.UI.Visuals.Buttons.UIV_ButtonWrapper>)+10]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ rdi_v3 (Core.Utils.Callback`1<Core.UI.Visuals.Buttons.UIV_ButtonWrapper>)+10]");
			bool flag = ((List<object>)0).Remove(item);
		}
	}

	protected override bool INPUT_OnCancel(InputAction.CallbackContext a_obj)
	{
		//IL_01a3: Expected I4, but got Obj
		if (base.m_focus == EState.True)
		{
			UIS_TextInput textInput = m_textInput;
			if ((object)m_textInput != null)
			{
				TMP_InputField inputField = textInput.m_inputField;
				if ((object)textInput.m_inputField != null)
				{
					if (!inputField.m_AllowInput && !textInput.m_activated)
					{
						return TryClose();
					}
					if ((object)m_textInput != null)
					{
						m_textInput.OnEndEdit(false);
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011910");
						ELocalPlayerId ownerPlayerId = base.OwnerPlayerId;
						if ((object)m_textInput != null)
						{
							GameObject obj = m_textInput.gameObject;
							SelectionManager selectionManager = default;
							if ((object)selectionManager != null)
							{
								PlayerSelection playerSelection = selectionManager.Get(ownerPlayerId);
								if (playerSelection != null)
								{
									playerSelection.SetSelectedObject(obj, setAsDefault: true);
									return true;
								}
							}
						}
					}
				}
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}
		return false;
	}

	protected override void OnFocusSetInternal()
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011910");
		ELocalPlayerId ownerPlayerId = base.OwnerPlayerId;
		GameObject obj = m_textInput.gameObject;
		SelectionManager selectionManager = default;
		PlayerSelection playerSelection = selectionManager.Get(ownerPlayerId);
		playerSelection.SetSelectedObject(obj, setAsDefault: true);
	}

	private unsafe void EVENT_OnSubmit(UIV_ButtonWrapper a_obj)
	{
		//IL_016e: Expected I4, but got Obj
		//IL_017b: Expected VT, but got Ref
		//IL_0147: Expected Obj, but got I
		UIS_TextInput textInput = m_textInput;
		m_pending = true;
		if (m_mode != EMode.Create)
		{
			TMP_InputField inputField = textInput.m_inputField;
			TownProfileInfo editInfo = m_editInfo;
			editInfo.DisplayName = inputField.m_Text;
			SerializationManager instance = Singleton<SerializationManager>.Instance;
			Action action = OnRenameFailed;
			Action action2 = OnRenameSuccess;
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002BEC0");
			return;
		}
		TMP_InputField inputField2 = textInput.m_inputField;
		WorldData expectedWorldData = GameModeData.ExpectedWorldData;
		TownProfileInfo pendingProfile = new TownProfileInfo(inputField2.m_Text, expectedWorldData, a_isPending: true);
		m_pending = false;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800116D0");
		LoadSaveManager loadSaveManager = default;
		loadSaveManager.SetPendingProfile(pendingProfile);
		WorldData expectedWorldData2 = GameModeData.ExpectedWorldData;
		if (!expectedWorldData2.m_promptForTutorial)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v101 @ rax_v17+90]");
			((MonoStateMachine)0).SetState<GameState_Run_In>();
		}
		else
		{
			LocalizedString localizedString = new LocalizedString("UI/TownCreate/TutorialPrompt");
			Action<int> action3 = null;
			((UIMenu_TownCreate)(object)action3).EVENT_OnTutorialPrompt((int)this);
			object obj = default;
			UIMenu_Prompt.CreateYesNoPrompt((LocalizedString)(&obj), action3);
		}
	}

	private void OnRenameSuccess()
	{
		m_pending = false;
		IUIStack.ClosePrimary<UIMenu_TownCreate>();
		if (GlobalEvents.OnTownProfileRenamed != null)
		{
			GlobalEvents.OnTownProfileRenamed.Invoke();
		}
	}

	private void OnRenameFailed()
	{
		m_pending = false;
	}

	private unsafe void OnSuccess(TownProfileInfo a_obj)
	{
		//IL_0088: Expected I4, but got Obj
		//IL_0095: Expected VT, but got Ref
		//IL_0065: Expected Obj, but got I
		m_pending = false;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800116D0");
		LoadSaveManager loadSaveManager = default;
		loadSaveManager.SetPendingProfile(a_obj);
		WorldData expectedWorldData = GameModeData.ExpectedWorldData;
		if (!expectedWorldData.m_promptForTutorial)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v59 @ rax_v12+90]");
			((MonoStateMachine)0).SetState<GameState_Run_In>();
		}
		else
		{
			LocalizedString localizedString = new LocalizedString("UI/TownCreate/TutorialPrompt");
			Action<int> action = null;
			((UIMenu_TownCreate)(object)action).EVENT_OnTutorialPrompt((int)this);
			object obj = default;
			UIMenu_Prompt.CreateYesNoPrompt((LocalizedString)(&obj), action);
		}
	}

	private void OnFail()
	{
		m_pending = false;
	}

	private void EVENT_OnTutorialPrompt(int a_obj)
	{
		//IL_012d: Expected Obj, but got I
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Expected Obj, but got Unknown
		//IL_0065: Expected Obj, but got I4
		//IL_0076: Expected Obj, but got I4
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Expected Obj, but got Unknown
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Expected Obj, but got Unknown
		//IL_00d7: Expected I4, but got Obj
		int num = default;
		if (num == 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			GameManager gameManager = default;
			SKUDataSetup sKU = gameManager.SKU;
			GameModeData availableGameModes = sKU.AvailableGameModes;
			WorldData[] availableWorlds = availableGameModes.m_availableWorlds;
			object obj = availableGameModes.m_availableWorlds + 32;
			num = 0;
			object obj2 = 0;
			UIMenu_TownCreate uIMenu_TownCreate = (UIMenu_TownCreate)(object)gameManager;
			object obj3 = 0;
			while ((nint)obj2 < availableWorlds.Length)
			{
				WorldData worldData = (WorldData)obj;
				if (worldData.m_isTutorial)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1808D6DC0");
					GameModeData.Instance activeGameMode = GameState_Run_In.GetActiveGameMode();
					activeGameMode..ctor(worldData);
					num = (int)worldData;
					uIMenu_TownCreate = (UIMenu_TownCreate)(object)activeGameMode;
				}
				obj3++;
				obj += 8;
				obj2 = obj3;
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v101 @ rax_v7+90]");
		((MonoStateMachine)0).SetState<GameState_Run_In>();
	}
}
