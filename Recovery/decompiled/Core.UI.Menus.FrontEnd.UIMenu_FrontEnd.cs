using System;
using System.Runtime.CompilerServices;
using Core.Level;
using Core.Managers.Common;
using Core.Platform;
using Core.SKUData;
using Core.Saving;
using Core.States;
using Core.UI.GameMenu;
using Core.UI.Menus.ExitSplash;
using Core.UI.Menus.ModeSelect;
using Core.UI.Menus.TownCreate;
using Core.UI.PlayerModules;
using Core.UI.Visuals.Buttons;
using Cpp2ILInjected;
using UnityEngine;

namespace Core.UI.Menus.FrontEnd;

public class UIMenu_FrontEnd : UIMenuController, IGameMenuButtonProvider
{
	[Serializable]
	private sealed class <>c
	{
		public static readonly <>c <>9;

		public static Delegate <>9__7_0;

		static <>c()
		{
			<>c obj = new <>c();
			<>9 = obj;
		}

		internal void <INPUT_OnNewGame>b__7_0(UIMenuController m)
		{
			//IL_0013: Expected I, but got Obj
			//IL_001b: Expected I, but got Obj
			//IL_002b: Expected Obj, but got I
			//IL_0067: Expected Obj, but got I
			if ((object)m == null)
			{
				return;
			}
			nint num = (nint)typeof(UIMenu_TownCreate);
			nint num2 = (nint)m;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ rdx_v2 (Il2CppClass<Core.UI.Menus.TownCreate.UIMenu_TownCreate>)+130]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ r8_v2 (Il2CppClass<Core.UI.UIMenuController>)+130]");
			nint num3 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ rdx_v2 (Il2CppClass<Core.UI.Menus.TownCreate.UIMenu_TownCreate>)+130]");
			if (num3 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ r8_v2 (Il2CppClass<Core.UI.UIMenuController>)+C8]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v58 @ rax_v4+FFFFFFF8+v42 @ rax_v3*8]");
				if (0 == (nint)typeof(UIMenu_TownCreate))
				{
					_ = 0;
				}
			}
		}
	}

	private UIV_GameMenu m_gameMenu;

	public bool UseProvider => true;

	public UIV_GameMenu GameMenu => m_gameMenu;

	protected override void OnActivateInternal(bool a_saveDesiredState)
	{
		base.OnActivateInternal(a_saveDesiredState);
		m_gameMenu.PushProvider(this, a_andSelect: false);
	}

	public void INPUT_OnContinue(UIV_ButtonWrapper a_uivButtonWrapper)
	{
		//IL_002d: Invalid comparison between VT and I4
		//IL_0095: Expected Obj, but got I
		//IL_00f8: Expected Obj, but got I
		//IL_012e: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800116D0");
		LoadSaveManager loadSaveManager = default;
		if (!loadSaveManager.TryGetLatestSlotRef(out var a_ref) && a_ref != (LoadSaveManager.SlotRef)(object)(-1))
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800116D0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v69 @ rax_v7+E8]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800116D0");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v70 @ rax_v9+E8]");
				WorldData data = ((TownProfileInfo)0).Data;
				if ((object)data != null && ((UnityEngine.Object)data).m_CachedPtr != (IntPtr)0)
				{
					GameModeData.Instance activeGameMode = GameState_Run_In.GetActiveGameMode();
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800116D0");
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v71 @ rax_v17+E8]");
					WorldData data2 = ((TownProfileInfo)0).Data;
					activeGameMode..ctor(data2);
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ rax_v20+90]");
					((MonoStateMachine)0).SetState<GameState_Run_In>();
				}
			}
		}
		else
		{
			loadSaveManager.BeginLoad(a_ref);
		}
	}

	public void INPUT_OnNewGame(UIV_ButtonWrapper a_uivButtonWrapper)
	{
		//IL_0100: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		GameManager gameManager = default;
		SKUDataSetup sKU = gameManager.SKU;
		if (!sKU.DisableSaves)
		{
			if (!UIMenu_ModeSelect.ShouldShowModeSelect())
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
				GameManager gameManager2 = default;
				SKUDataSetup sKU2 = gameManager2.SKU;
				GameModeData availableGameModes = sKU2.AvailableGameModes;
				WorldData[] availableWorlds = availableGameModes.m_availableWorlds;
				GameModeData.Instance activeGameMode = GameState_Run_In.GetActiveGameMode();
				activeGameMode..ctor(availableWorlds[0]);
				Delegate a_initDelegate = <>c.<>9__7_0;
				if (<>c.<>9__7_0 == null)
				{
					a_initDelegate = (<>c.<>9__7_0 = (UIMenuController m) =>
					{
						//IL_0013: Expected I, but got Obj
						//IL_001b: Expected I, but got Obj
						//IL_002b: Expected Obj, but got I
						//IL_0067: Expected Obj, but got I
						if ((object)m != null)
						{
							nint num = (nint)typeof(UIMenu_TownCreate);
							nint num2 = (nint)m;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ rdx_v2 (Il2CppClass<Core.UI.Menus.TownCreate.UIMenu_TownCreate>)+130]");
							object obj = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ r8_v2 (Il2CppClass<Core.UI.UIMenuController>)+130]");
							nint num3 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ rdx_v2 (Il2CppClass<Core.UI.Menus.TownCreate.UIMenu_TownCreate>)+130]");
							if (num3 >= 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ r8_v2 (Il2CppClass<Core.UI.UIMenuController>)+C8]");
								object obj2 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v58 @ rax_v4+FFFFFFF8+v42 @ rax_v3*8]");
								if (0 == (nint)typeof(UIMenu_TownCreate))
								{
									_ = 0;
								}
							}
						}
					});
				}
				UIMenu_TownCreate uIMenu_TownCreate = IUIStack.OpenPrimary<UIMenu_TownCreate>(a_initDelegate);
			}
			else
			{
				UIMenu_ModeSelect uIMenu_ModeSelect = IUIStack.OpenPrimary<UIMenu_ModeSelect>();
			}
		}
		else
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ rax_v8+90]");
			((MonoStateMachine)0).SetState<GameState_Run_In>();
		}
	}

	public void INPUT_OnTutorial(UIV_ButtonWrapper a_tutorial)
	{
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Expected Obj, but got Unknown
		//IL_0057: Expected Obj, but got I4
		//IL_0061: Expected Obj, but got I4
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Expected Obj, but got Unknown
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Expected Obj, but got Unknown
		//IL_00d0: Expected Obj, but got I
		//IL_00d5: Expected I, but got Obj
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		GameManager gameManager = default;
		SKUDataSetup sKU = gameManager.SKU;
		GameModeData availableGameModes = sKU.AvailableGameModes;
		WorldData[] availableWorlds = availableGameModes.m_availableWorlds;
		object obj = availableGameModes.m_availableWorlds + 32;
		object obj2 = 0;
		object obj3 = 0;
		while ((nint)obj3 < availableWorlds.Length)
		{
			WorldData worldData = (WorldData)obj;
			if (worldData.m_isTutorial)
			{
				GameModeData.Instance activeGameMode = GameState_Run_In.GetActiveGameMode();
				activeGameMode..ctor(worldData);
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ rax_v13+90]");
				((MonoStateMachine)0).SetState<GameState_Run_In>();
				nint num = unchecked((nint)null);
			}
			obj2++;
			obj += 8;
			obj3 = obj2;
		}
	}

	private void INPUT_OnQuit(UIV_ButtonWrapper a_uivButtonWrapper)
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

	public unsafe void SetGameMenuButtons(UIV_GameMenu a_menu)
	{
		//IL_00cc: Expected Obj, but got I4
		//IL_037b: Expected Obj, but got I4
		//IL_01c1: Expected Obj, but got I
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cf: Expected I4, but got Unknown
		//IL_03c6: Expected Obj, but got I4
		//IL_040d: Expected Obj, but got I4
		//IL_0274: Expected Obj, but got I4
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Expected Obj, but got Unknown
		//IL_048d: Expected Obj, but got I4
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800116D0");
		LoadSaveManager loadSaveManager = default;
		bool isSaveEnabled = loadSaveManager.IsSaveEnabled;
		if (isSaveEnabled)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800116D0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v124 @ rax_v57+E8]");
			if ((nint)0 != 0)
			{
				Action<UIV_ButtonWrapper> a_callback = INPUT_OnContinue;
				m_gameMenu.AddButton(UIV_GameMenu.ELabelButtons.Continue, a_callback);
			}
		}
		Action<UIV_ButtonWrapper> action = INPUT_OnNewGame;
		m_gameMenu.AddButton(UIV_GameMenu.ELabelButtons.New, action);
		bool flag = !isSaveEnabled;
		object obj = 0;
		Action<UIV_ButtonWrapper> action2 = action;
		UIV_GameMenu.ELabelButtons eLabelButtons = UIV_GameMenu.ELabelButtons.New;
		UIV_GameMenu gameMenu = m_gameMenu;
		if (!flag)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800116D0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v127 @ rax_v41+E8]");
			bool flag2 = (nint)0 == 0;
			Action<UIV_ButtonWrapper> action3 = action;
			UIV_GameMenu.ELabelButtons eLabelButtons2 = UIV_GameMenu.ELabelButtons.New;
			UIV_GameMenu gameMenu2 = m_gameMenu;
			if (!flag2)
			{
				gameMenu2 = m_gameMenu;
				m_gameMenu.AddButton(UIV_GameMenu.ELabelButtons.Switch_Town);
				action3 = null;
				eLabelButtons2 = UIV_GameMenu.ELabelButtons.Switch_Town;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			GameManager gameManager = default;
			SKUDataSetup sKU = gameManager.SKU;
			GameModeData availableGameModes = sKU.AvailableGameModes;
			action2 = (Action<UIV_ButtonWrapper>)(object)availableGameModes.m_availableWorlds;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v82 @ r8_v6 (System.Action`1<Core.UI.Visuals.Buttons.UIV_ButtonWrapper>)+18]");
			obj = 0;
			eLabelButtons = (UIV_GameMenu.ELabelButtons)(action2 + 32);
			UIV_GameMenu uIV_GameMenu = null;
			gameMenu = null;
			while (System.Runtime.CompilerServices.Unsafe.As<UIV_GameMenu, UIntPtr>(ref gameMenu) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj))
			{
				int value__ = ((UIV_GameMenu.ELabelButtons*)(int)eLabelButtons)->value__;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v152 @ rcx_v41 (System.Int32)+80]");
				if ((nint)0 == 0)
				{
					uIV_GameMenu = (UIV_GameMenu)(uIV_GameMenu + 1);
					eLabelButtons += 8;
					gameMenu = uIV_GameMenu;
					continue;
				}
				Action<UIV_ButtonWrapper> action4 = INPUT_OnTutorial;
				m_gameMenu.AddButton(UIV_GameMenu.ELabelButtons.Tutorial, action4);
				obj = 0;
				action2 = action4;
				eLabelButtons = UIV_GameMenu.ELabelButtons.Tutorial;
				gameMenu = m_gameMenu;
				break;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800116D0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v133 @ rax_v49+E8]");
			if ((nint)0 != 0)
			{
				gameMenu = m_gameMenu;
				m_gameMenu.AddButton(UIV_GameMenu.ELabelButtons.Load);
				action2 = null;
				eLabelButtons = UIV_GameMenu.ELabelButtons.Load;
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		GameManager gameManager2 = default;
		SKUDataSetup sKU2 = gameManager2.SKU;
		if (sKU2.m_supportsMultiplayer)
		{
			m_gameMenu.AddButton(UIV_GameMenu.ELabelButtons.Online);
		}
		UIV_GameMenu gameMenu3 = m_gameMenu;
		m_gameMenu.AddButton(UIV_GameMenu.ELabelButtons.Options);
		bool flag3 = !isSaveEnabled;
		object obj2 = 0;
		UIV_GameMenu.ESmallButtons eSmallButtons = (UIV_GameMenu.ESmallButtons)7;
		if (!flag3)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			GameManager gameManager3 = default;
			SKUDataSetup sKU3 = gameManager3.SKU;
			bool flag4 = !sKU3.ShowWishlist;
			obj2 = 0;
			UIV_GameMenu.ELabelButtons eLabelButtons3 = UIV_GameMenu.ELabelButtons.Continue;
			UIV_GameMenu uIV_GameMenu2 = (UIV_GameMenu)(object)gameManager3;
			if (!flag4)
			{
				uIV_GameMenu2 = m_gameMenu;
				m_gameMenu.AddButton(UIV_GameMenu.ELabelButtons.Wishlist);
				obj2 = 0;
				eLabelButtons3 = UIV_GameMenu.ELabelButtons.Wishlist;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			GameManager gameManager4 = default;
			SKUDataSetup sKU4 = gameManager4.SKU;
			bool flag5 = !sKU4.EnableFeedback;
			eSmallButtons = UIV_GameMenu.ESmallButtons.Twitter;
			gameMenu3 = (UIV_GameMenu)(object)gameManager4;
			if (!flag5)
			{
				gameMenu3 = m_gameMenu;
				m_gameMenu.AddButton(UIV_GameMenu.ESmallButtons.Feedback);
				obj2 = 0;
				eSmallButtons = UIV_GameMenu.ESmallButtons.Feedback;
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		GameManager gameManager5 = default;
		SKUDataSetup sKU5 = gameManager5.SKU;
		if (sKU5.ShowCredits)
		{
			m_gameMenu.AddButton(UIV_GameMenu.ESmallButtons.Credits);
		}
		Action<UIV_ButtonWrapper> a_callback2 = INPUT_OnQuit;
		m_gameMenu.AddButton(UIV_GameMenu.ELabelButtons.Quit, a_callback2);
	}

	public UIV_GameMenu.EMode GetGameMenuSelectionMode()
	{
		return UIV_GameMenu.EMode.Select;
	}

	protected override void OnFocusSetInternal()
	{
		m_gameMenu.Select(a_recalculateNavigation: true);
	}
}
