using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Assets;
using Core.Audio;
using Core.Common;
using Core.Data;
using Core.GameData;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Networking.Messages;
using Core.Player;
using Core.SKUData;
using Core.Saving;
using Core.Serialization;
using Core.Sim;
using Core.Story;
using Core.Transitions.Subways;
using Core.UI;
using Core.UI.Customisation;
using Core.UI.Menus.ChatHUD;
using Core.UI.Menus.CoopDividers;
using Core.UI.Menus.Loading;
using Core.UI.Menus.Toasts;
using Core.UI.PlayerModules;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.CrashReportHandler;

namespace Core.States;

public class GameState_Run_In : MonoState
{
	private enum EPhase
	{
		Pre,
		In,
		Loading,
		VisualSystemLoad,
		Out_LoadVisualsInit,
		Out_LoadVisuals,
		GarbageCollectInitOut,
		GarbageCollectWaitOut,
		Out_Delay,
		Out
	}

	private GameModeData.Instance <ActiveGameMode>k__BackingField;

	private static bool <ContinueToGameAfterTutorial>k__BackingField;

	private UIMenu_Loading m_loadMenu;

	private IState m_fromState;

	private EPhase m_phase;

	private int m_loadDelay;

	private bool m_loadComplete;

	private bool m_isNewGame;

	private AsyncOperation m_unloadUnusedAssetsOp;

	private static int s_numLoads;

	public GameModeData.Instance ActiveGameMode
	{
		get
		{
			return <ActiveGameMode>k__BackingField;
		}
		private set
		{
			<ActiveGameMode>k__BackingField = value;
		}
	}

	public static bool ContinueToGameAfterTutorial
	{
		get
		{
			return <ContinueToGameAfterTutorial>k__BackingField;
		}
		private set
		{
			<ContinueToGameAfterTutorial>k__BackingField = value;
		}
	}

	public static void LoadPreGameTutorial()
	{
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Expected Obj, but got Unknown
		//IL_0057: Expected Obj, but got I4
		//IL_0065: Expected Obj, but got I4
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Expected Obj, but got Unknown
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Expected Obj, but got Unknown
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		GameManager gameManager = default;
		SKUDataSetup sKU = gameManager.SKU;
		GameModeData availableGameModes = sKU.AvailableGameModes;
		WorldData[] availableWorlds = availableGameModes.m_availableWorlds;
		object obj = availableGameModes.m_availableWorlds + 32;
		object obj2 = 0;
		WorldData worldData = null;
		object obj3 = 0;
		while ((nint)obj3 < availableWorlds.Length)
		{
			WorldData worldData2 = (WorldData)obj;
			if (worldData2.m_isTutorial)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1808D6DC0");
				GameModeData.Instance activeGameMode = GetActiveGameMode();
				activeGameMode..ctor(worldData2);
				worldData = worldData2;
			}
			obj2++;
			obj += 8;
			obj3 = obj2;
		}
	}

	public static void ClearPendingPostTutorialTransition()
	{
		<ContinueToGameAfterTutorial>k__BackingField = false;
	}

	public static GameModeData.Instance GetActiveGameMode()
	{
		//IL_003b: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v31 @ rax_v2+90]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v31 @ rax_v2+90]");
				GameState_Run_In state = ((MonoStateMachine)0).GetState<GameState_Run_In>();
				if ((object)state != null)
				{
					if (state.<ActiveGameMode>k__BackingField == null)
					{
						GameModeData.Instance instance = new GameModeData.Instance();
						state.<ActiveGameMode>k__BackingField = instance;
					}
					return state.<ActiveGameMode>k__BackingField;
				}
			}
		}
		return (GameModeData.Instance)(object)new NullReferenceException();
	}

	public static void ResetActiveGameMode()
	{
		//IL_0016: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v31 @ rax_v2+90]");
		GameState_Run_In state = ((MonoStateMachine)0).GetState<GameState_Run_In>();
		GameModeData.Instance instance = new GameModeData.Instance();
		state.<ActiveGameMode>k__BackingField = instance;
	}

	protected override void OnEnterState(IState a_fromState)
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180013030");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800116D0");
		_ = 0;
		_ = 0;
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v60 @ rax_v6+130]");
		if ((nint)0 == 1)
		{
			_ = 0;
		}
		else
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v60 @ rax_v6+130]");
			if ((nint)0 == 3)
			{
				_ = 2;
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BCE0");
		UIManager uIManager = default;
		uIManager.ShowCurtain(-1f);
		m_phase = EPhase.Pre;
		m_fromState = a_fromState;
		m_loadDelay = 0;
	}

	protected override void OnExitState(IState a_toState)
	{
		//IL_0067: Expected F4, but got I
		//IL_0067: Expected Obj, but got I
		if (m_phase != EPhase.Out)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BCE0");
			UIManager uIManager = default;
			uIManager.HideCurtain();
			UIMenu_Loading.Close();
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000F880");
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000F880");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v109 @ rax_v7+B0]");
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v110 @ rax_v8+9C]");
			((Radio)num).FadeOutAndStop(0f);
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
			MonoManager monoManager = default;
			monoManager.OnGameExit();
		}
	}

	public override void DoUpdate(float a_deltaTime)
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 76 Invalid \"Jump target not found in method: 0x1808AC86E\"");
	}

	private void BeginLoad()
	{
		//IL_0184: Expected I, but got Obj
		//IL_019a: Expected Obj, but got I
		//IL_0013: Expected I, but got Obj
		//IL_001b: Expected I, but got Obj
		//IL_002b: Expected Obj, but got I
		//IL_00b3: Expected I, but got Obj
		//IL_00bb: Expected I, but got Obj
		//IL_00cb: Expected Obj, but got I
		//IL_0067: Expected Obj, but got I
		//IL_0107: Expected Obj, but got I
		//IL_0152: Expected Obj, but got I
		//IL_0152: Expected VT, but got I
		int num = s_numLoads + 1;
		s_numLoads = num;
		nint num2 = (nint)typeof(GameState_Run_In);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v37 @ rax_v3 (Il2CppClass<Core.States.GameState_Run_In>)+B8]");
		object obj = (nint)0 + (nint)4;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1829FA8C0");
		string value = default;
		CrashReportHandler.SetUserMetadata("num_run_ins", value);
		IState fromState = m_fromState;
		m_phase = EPhase.Loading;
		if (m_fromState != null)
		{
			nint num3 = (nint)typeof(GameState_Load_Multiplayer);
			nint num4 = (nint)fromState;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v62 @ rdx_v6 (Il2CppClass<Core.States.GameState_Load_Multiplayer>)+130]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v63 @ r8_v4 (Il2CppClass<Core.States.IState>)+130]");
			nint num5 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v62 @ rdx_v6 (Il2CppClass<Core.States.GameState_Load_Multiplayer>)+130]");
			if (num5 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v63 @ r8_v4 (Il2CppClass<Core.States.IState>)+C8]");
				object obj3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v128 @ rax_v12+FFFFFFF8+v64 @ rax_v7*8]");
				if (0 == (nint)typeof(GameState_Load_Multiplayer))
				{
					LoadMultiplayerGame();
					return;
				}
			}
			IState fromState2 = m_fromState;
			nint num6 = (nint)typeof(GameState_Load);
			nint num7 = (nint)fromState2;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v81 @ rdx_v7 (Il2CppClass<Core.States.GameState_Load>)+130]");
			object obj4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v83 @ r8_v5 (Il2CppClass<Core.States.IState>)+130]");
			nint num8 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v81 @ rdx_v7 (Il2CppClass<Core.States.GameState_Load>)+130]");
			if (num8 >= 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v83 @ r8_v5 (Il2CppClass<Core.States.IState>)+C8]");
				object obj5 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v87 @ rax_v10+FFFFFFF8+v86 @ rax_v9*8]");
				if (0 == (nint)typeof(GameState_Load))
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ r10_v2 (Core.States.IState)+38]");
					nint num9 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ r10_v2 (Core.States.IState)+30]");
					LoadGame((LoadSaveManager.SlotRef)num9, (byte[])0);
					return;
				}
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 138 Invalid \"Jump target not found in method: 0x1808ACA80\"");
	}

	public unsafe void NewGame()
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_058d: Expected Obj, but got I4
		//IL_004d: Expected Obj, but got I
		//IL_0187: Expected Obj, but got Ref
		//IL_01db: Expected Obj, but got I
		//IL_01f0: Expected Obj, but got VT
		//IL_0214: Expected Obj, but got Ref
		//IL_02b2: Expected Obj, but got I
		//IL_0269: Expected VT, but got I
		//IL_0279: Expected Obj, but got I
		//IL_02e1: Expected VT, but got Ref
		//IL_033d: Expected I4, but got I8
		//IL_033d: Expected Obj, but got I
		//IL_03c4: Expected VT, but got Ref
		//IL_045b: Expected I4, but got I8
		//IL_046e: Expected VT, but got Ref
		object obj2 = default;
		object obj = (object)(&obj2);
		_ = 0;
		obj = 0;
		_ = 0;
		m_isNewGame = true;
		_ = 0;
		GameModeData.Instance activeGameMode = GetActiveGameMode();
		WorldData activeWorldData = activeGameMode.m_activeWorldData;
		WorldData worldData;
		if ((object)activeGameMode.m_activeWorldData != null)
		{
			bool flag = ((UnityEngine.Object)activeWorldData).m_CachedPtr != (IntPtr)0;
			IntPtr intPtr = default;
			worldData = (WorldData)(nint)intPtr;
			if (flag)
			{
				goto IL_00df;
			}
		}
		Debug.Log("No world data is set, so we are defaulting to first");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		GameManager gameManager = default;
		SKUDataSetup sKU = gameManager.SKU;
		GameModeData availableGameModes = sKU.AvailableGameModes;
		WorldData[] availableWorlds = availableGameModes.m_availableWorlds;
		worldData = availableWorlds[0];
		<ActiveGameMode>k__BackingField..ctor(availableWorlds[0]);
		goto IL_00df;
		IL_03b6:
		PositionModule.Component.LevelPosition a_targetPosition = (PositionModule.Component.LevelPosition)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 112));
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4 @ rbp_v1-30]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4 @ rbp_v1-20]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4 @ rbp_v1-10]");
		_ = 0;
		PlayerActorType assetWithName;
		((ActorType)assetWithName).BeforeCreateInternal(a_targetPosition, false, 0);
		string a_name;
		Actor actor = new Actor(a_name, 1);
		SingletonManager<ActorManager>.s_instance.AddActor(actor);
		SingletonManager<ActorManager>.s_instance.RegisterActorType((ActorType)assetWithName, actor);
		actor.Init(assetWithName, -1);
		PositionModule.Component.LevelPosition a_position = (PositionModule.Component.LevelPosition)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 112));
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4 @ rbp_v1-80]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4 @ rbp_v1-20]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4 @ rbp_v1-10]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4 @ rbp_v1+70]");
		_ = 0;
		int num = default;
		PositionModule.Component.SetPosition(actor.m_id, a_position, a_updateGrid: false, a_sampleY: false, (byte)num != 0);
		actor.OnCreated(a_callOnCreated: true);
		actor.m_actorType.InitChildren(actor, a_dontAddNonChildSubActors: false, a_newGhostObject: false, num);
		ActorManager s_instance;
		bool flag2 = s_instance.OnActorCreated == null;
		object a_ = actor;
		if (!flag2)
		{
			((Callback<object>)(object)s_instance.OnActorCreated).Invoke((object)actor);
			a_ = actor;
		}
		s_instance.OnActorCreated.Invoke((Actor)a_);
		PlayerManager playerManager = default;
		playerManager.TryAssignPrimaryPlayer();
		LevelData.Level a_startingLevel;
		WorldData expectedWorldData;
		OnSetupComplete(a_startingLevel, expectedWorldData, a_isNew: true);
		return;
		IL_00df:
		expectedWorldData = GameModeData.ExpectedWorldData;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180025710");
		SimManager simManager = default;
		simManager.Init(expectedWorldData.m_simConfig);
		SingletonManager<GameDataManager>.s_instance.SetWorldData(expectedWorldData);
		LevelData expectedPrimaryLevel = GameModeData.ExpectedPrimaryLevel;
		LevelData.Level level = expectedWorldData.Init(a_isNew: true, expectedPrimaryLevel);
		LevelData expectedPrimaryLevel2 = GameModeData.ExpectedPrimaryLevel;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180014ED0");
		AssetManager assetManager = default;
		assetWithName = assetManager.GetAssetWithName<PlayerActorType>("ActorType_Player", false);
		AssetManager assetManager2 = (AssetManager)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 8));
		PositionModule.Component.LevelPosition playerSpawn = GetPlayerSpawn(level);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v752 @ rax_v28 (Core.Actors.Modules.PositionModule+Component+LevelPosition)+10]");
		_ = 0;
		_ = playerSpawn.<RawWorldPosition>k__BackingField;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v752 @ rax_v28 (Core.Actors.Modules.PositionModule+Component+LevelPosition)+30]");
		_ = 0;
		bool flag3 = (byte)(~(expectedPrimaryLevel2.m_hasCustomisation ? 1u : 0u)) != 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v752 @ rax_v28 (Core.Actors.Modules.PositionModule+Component+LevelPosition)+10]");
		object obj3 = 0;
		Vector3 position = playerSpawn.m_position;
		string a_name2 = (string)level;
		a_startingLevel = level;
		if (!flag3)
		{
			assetManager2 = (AssetManager)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 8));
			PositionModule.Component.LevelPosition customisationPosition = CustomisationSequenceHelper.GetCustomisationPosition();
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v769 @ rax_v71 (Core.Actors.Modules.PositionModule+Component+LevelPosition)+10]");
			_ = 0;
			_ = customisationPosition.<RawWorldPosition>k__BackingField;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v769 @ rax_v71 (Core.Actors.Modules.PositionModule+Component+LevelPosition)+30]");
			_ = 0;
			PlayerActorType assetWithName2 = assetManager2.GetAssetWithName<PlayerActorType>(null, false);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v195 @ rax_v72 (Core.Actors.Types.PlayerActorType)+E0]");
			a_startingLevel = (LevelData.Level)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v769 @ rax_v71 (Core.Actors.Modules.PositionModule+Component+LevelPosition)+10]");
			obj3 = 0;
			position = customisationPosition.m_position;
			a_name2 = null;
		}
		PlayerActorType assetWithName3 = assetManager2.GetAssetWithName<PlayerActorType>(a_name2, false);
		EActorTag[] tags = ((ActorType)assetWithName3).m_tags;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4 @ rbp_v1-54]");
		object obj4 = 0;
		Type[] array = Array.Empty<Type>();
		ref PositionModule.Component.LevelPosition posOut = ref System.Runtime.CompilerServices.Unsafe.As<object, PositionModule.Component.LevelPosition>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 48));
		PositionModule.Component.LevelPosition pos = (PositionModule.Component.LevelPosition)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 112));
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4 @ rbp_v1+70]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4 @ rbp_v1-80]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v175 @ rdx_v10 (Core.Actors.EActorTag[])+20+v500 @ rax_v31*8]");
		TerrainType[] a_ignoreTerrainTypes = default;
		bool a_noActorsInCell = default;
		int a_sourceActorId = default;
		bool flag4 = ((GridManager.Grid)0).TryGetNearestPathablePos(pos, out posOut, PathFilter.WALKABLE, num, a_ignoreTerrainTypes, a_noActorsInCell, a_sourceActorId, a_noProps: true, null);
		s_instance = SingletonManager<ActorManager>.s_instance;
		string text = "";
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v4 @ rbp_v1-30]");
		_ = 0;
		if ("" != null)
		{
			bool flag5 = text._stringLength > 0;
			a_name = "";
			if (flag5)
			{
				goto IL_03b6;
			}
		}
		a_name = ((ScriptableObjectWithGUID)assetWithName).m_threadSafeName;
		goto IL_03b6;
	}

	public unsafe void LoadMultiplayerGame()
	{
		//IL_008d: Expected Obj, but got I4
		//IL_050d: Expected Obj, but got Ref
		//IL_019e: Expected Obj, but got I
		//IL_04ac: Expected I, but got Obj
		//IL_01ab: Expected Obj, but got Ref
		//IL_00b4: Expected I, but got Obj
		//IL_0302: Expected Obj, but got I4
		//IL_0391: Expected Obj, but got I
		//IL_0391: Expected VT, but got I4
		//IL_03b4: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C160");
		object obj = default;
		bool flag = obj == null;
		GameState_Run_In gameState_Run_In = this;
		Actor value2;
		int key;
		ref Actor value3;
		if (!flag)
		{
			m_isNewGame = false;
			gameState_Run_In = (GameState_Run_In)(object)SingletonManager<ActorManager>.s_instance;
			if ((object)SingletonManager<ActorManager>.s_instance != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v181 @ rcx_v13 (Core.States.GameState_Run_In)+70]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v181 @ rcx_v13 (Core.States.GameState_Run_In)+70]");
					nint num = 0;
					int num2 = 0;
					object obj2 = 2;
					Dictionary<int, Actor>.Enumerator enumerator = default;
					while (enumerator.MoveNext())
					{
						nint num3 = (nint)typeof(PositionModule);
						if (PositionModule.Component.Components != null)
						{
							num3 = (nint)ComponentCollection<PositionModule.Component>.s_actorIdToComponent;
							if (ComponentCollection<PositionModule.Component>.s_actorIdToComponent != null)
							{
								if (ComponentCollection<PositionModule.Component>.s_actorIdToComponent.TryGetValue(0, out var _))
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm6,8\"");
									int num4 = 0;
									throw new NullReferenceException();
								}
								continue;
							}
							throw new NullReferenceException();
						}
						throw new NullReferenceException();
					}
					bool flag2 = enumerator.MoveNext();
					bool flag3 = !flag2;
					gameState_Run_In = (GameState_Run_In)(&enumerator);
					if (!flag3)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v171 @ rax_v34 (System.Boolean)+88]");
						object obj3 = 0;
						gameState_Run_In = (GameState_Run_In)(&enumerator);
						ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v171 @ rax_v34 (System.Boolean)+88]");
						if ((nint)0 != 0 && (object)SingletonManager<ActorManager>.s_instance != null)
						{
							bool flag4 = s_instance.m_actors == null;
							gameState_Run_In = (GameState_Run_In)(object)s_instance.m_actors;
							if (!flag4)
							{
								Dictionary<int, Actor> actors = s_instance.m_actors;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v95 @ rdi_v8+38]");
								bool flag5 = actors.TryGetValue(0, out value2);
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v95 @ rdi_v8+38]");
								key = 0;
								value3 = ref value2;
								gameState_Run_In = (GameState_Run_In)(object)s_instance.m_actors;
								if (flag5)
								{
									goto IL_02ed;
								}
								gameState_Run_In = (GameState_Run_In)(object)s_instance.m_actors;
								ActorManager s_instance2 = SingletonManager<ActorManager>.s_instance;
								if ((object)SingletonManager<ActorManager>.s_instance != null)
								{
									bool flag6 = s_instance2.m_actors == null;
									gameState_Run_In = (GameState_Run_In)(object)s_instance2.m_actors;
									if (!flag6)
									{
										bool flag7 = s_instance2.m_actors.TryGetValue(1, out value2);
										bool flag8 = !flag7;
										key = 1;
										value3 = ref value2;
										gameState_Run_In = (GameState_Run_In)(object)s_instance2.m_actors;
										if (!flag8)
										{
											goto IL_02ed;
										}
										Exception ex = new Exception("Unable to find player actor.  Oh dear");
										ex..ctor("Unable to find player actor.  Oh dear");
										throw ex;
									}
								}
							}
						}
					}
				}
			}
		}
		goto IL_042d;
		IL_042d:
		throw new NullReferenceException();
		IL_02ed:
		PlayerManager playerManager = (PlayerManager)((Dictionary<int, Actor>)(object)gameState_Run_In).TryGetValue(key, out value3);
		if ((object)playerManager != null)
		{
			playerManager.TryAssignPrimaryPlayer();
			bool flag9 = value2 == null;
			gameState_Run_In = (GameState_Run_In)(object)typeof(PositionModule);
			if (!flag9 && PositionModule.Component.Components != null)
			{
				bool flag10 = ((ComponentCollection<PositionModule.Component>)(object)typeof(PositionModule)).TryGet(value2.m_id, out PositionModule.Component _);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ rax_v3+58]");
				OnSetupComplete((LevelData.Level)0, (WorldData)0, a_isNew: false);
				SerializationManager instance = Singleton<SerializationManager>.Instance;
				bool flag11 = instance == null;
				gameState_Run_In = (GameState_Run_In)0;
				if (!flag11)
				{
					instance.Clear();
					if (!NetworkState.IsOnlineCoopClient)
					{
						return;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180013030");
					ClientNetworking clientNetworking = default;
					bool flag12 = (object)clientNetworking == null;
					gameState_Run_In = null;
					if (!flag12)
					{
						clientNetworking.UpdateInitAnimStates();
						return;
					}
				}
			}
		}
		goto IL_042d;
	}

	public void LoadGame(LoadSaveManager.SlotRef a_slotRef, byte[] a_bytes)
	{
		//IL_078f: Expected VT, but got I4
		//IL_0013: Expected Obj, but got VT
		//IL_002e: Expected Obj, but got I4
		//IL_07ad: Expected Obj, but got I
		//IL_07cd: Expected VT, but got I4
		//IL_0045: Expected Obj, but got I4
		//IL_005a: Invalid comparison between VT and I
		//IL_006c: Expected VT, but got I4
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Expected Obj, but got Unknown
		//IL_0098: Expected VT, but got I
		//IL_081c: Expected Obj, but got I4
		//IL_0836: Expected Obj, but got I4
		//IL_083f: Expected Obj, but got I4
		//IL_0845: Expected Obj, but got I
		//IL_084d: Expected Obj, but got I4
		//IL_015c: Expected Obj, but got I4
		//IL_0864: Expected Obj, but got I4
		//IL_086a: Expected Obj, but got I
		//IL_01f9: Expected Obj, but got I4
		//IL_0332: Expected I, but got Obj
		//IL_0895: Expected I, but got Obj
		//IL_0373: Expected I, but got Obj
		//IL_0444: Expected I, but got Obj
		//IL_0480: Expected I, but got Obj
		//IL_08fa: Expected I, but got Obj
		//IL_090b: Expected Obj, but got I4
		//IL_0506: Expected I, but got Obj
		//IL_093f: Expected I, but got Obj
		//IL_05b2: Expected Obj, but got I4
		//IL_065e: Expected VT, but got I4
		//IL_0680: Expected I, but got Obj
		m_isNewGame = false;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800116D0");
		object obj = default;
		bool flag = obj == null;
		PositionModule.Component component = (PositionModule.Component)0;
		if (!flag)
		{
			object obj2 = a_slotRef >> 32;
			bool flag2 = obj2 != null;
			object obj3 = 112;
			if (!flag2)
			{
				obj3 = 104;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v119 @ rdx_v16+v47 @ rax_v3]");
			object obj4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v119 @ rdx_v16+v47 @ rax_v3]");
			bool flag3 = (nint)0 == 0;
			component = (PositionModule.Component)0;
			if (!flag3)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v156 @ rcx_v36+18]");
				bool flag4 = a_slotRef >= (object)0;
				component = (PositionModule.Component)0;
				if (flag4)
				{
					throw new IndexOutOfRangeException();
				}
				object obj5 = a_slotRef * 56;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v410 @ rax_v39+20+v156 @ rcx_v36]");
				component = (PositionModule.Component)0;
				UID a_uid = default;
				WorldData assetWithUID = AssetManager.GetAssetWithUID<WorldData>(a_uid);
				GameModeData.Instance activeGameMode = GetActiveGameMode();
				bool flag5 = activeGameMode == null;
				WorldData worldData = assetWithUID;
				if (!flag5)
				{
					WorldData activeWorldData = activeGameMode.m_activeWorldData;
					bool flag6 = (object)activeGameMode.m_activeWorldData == null;
					bool flag7 = (object)assetWithUID == null;
					object obj6 = flag7 & flag6;
					bool flag8 = obj6 == null;
					object obj7 = !flag8;
					object obj8 = 104;
					WorldData worldData2 = (WorldData)0;
					GameModeData.Instance instance = (GameModeData.Instance)flag6;
					if (obj7 == null)
					{
						bool flag9;
						if ((object)assetWithUID != null)
						{
							if ((object)activeGameMode.m_activeWorldData != null)
							{
								object obj9 = (object)activeGameMode.m_activeWorldData - (object)assetWithUID;
								flag9 = obj9 == null;
								instance = (GameModeData.Instance)flag6;
							}
							else
							{
								flag9 = ((UnityEngine.Object)assetWithUID).m_CachedPtr == (IntPtr)0;
								instance = (GameModeData.Instance)(object)typeof(UnityEngine.Object);
							}
						}
						else
						{
							bool flag10 = (object)activeGameMode.m_activeWorldData == null;
							worldData = assetWithUID;
							if (flag10)
							{
								goto IL_06a0;
							}
							flag9 = ((UnityEngine.Object)activeWorldData).m_CachedPtr == (IntPtr)0;
							instance = (GameModeData.Instance)(object)typeof(UnityEngine.Object);
						}
						obj8 = 104;
						worldData2 = (WorldData)0;
						if (!flag9)
						{
							activeGameMode..ctor(assetWithUID);
							obj8 = 0;
							worldData2 = assetWithUID;
							instance = activeGameMode;
						}
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C160");
					object obj10 = default;
					bool flag11 = obj10 == null;
					worldData = assetWithUID;
					if (!flag11)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180025710");
						bool flag12 = (object)assetWithUID == null;
						worldData = assetWithUID;
						if (!flag12)
						{
							SimManager simManager = default;
							bool flag13 = (object)simManager == null;
							worldData = assetWithUID;
							if (!flag13)
							{
								simManager.Init(assetWithUID.m_simConfig);
								bool flag14 = (object)SingletonManager<GameDataManager>.s_instance == null;
								worldData = assetWithUID;
								if (!flag14)
								{
									SingletonManager<GameDataManager>.s_instance.SetWorldData(assetWithUID);
									LevelData expectedPrimaryLevel = GameModeData.ExpectedPrimaryLevel;
									LevelData.Level level = assetWithUID.Init(a_isNew: false, expectedPrimaryLevel);
									Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C160");
									RuntimeManager runtimeManager = default;
									bool flag15 = (object)runtimeManager == null;
									nint num = unchecked((nint)null);
									worldData = assetWithUID;
									if (!flag15)
									{
										SerializationManager instance2 = Singleton<SerializationManager>.Instance;
										bool flag16 = instance2 == null;
										num = unchecked((nint)null);
										worldData = assetWithUID;
										if (!flag16)
										{
											SerializerRead readSerializer = instance2.GetReadSerializer(0);
											bool flag17 = readSerializer == null;
											num = unchecked((nint)null);
											worldData = assetWithUID;
											if (!flag17)
											{
												runtimeManager.Serialize((Serializer)readSerializer, false);
												runtimeManager.RemoveInvalidComponents();
												if (!SerializationValidation.Validate_Actors())
												{
													Exception ex = new Exception("Deserialization Validation Failed");
													ex..ctor("Deserialization Validation Failed");
													throw ex;
												}
												if (runtimeManager.OnDeserializeComplete != null)
												{
													runtimeManager.OnDeserializeComplete.Invoke();
												}
												RepairOperations.TryRepairOperations(assetWithUID, (SerializationVersion.MasterVersion)((Serializer)readSerializer).<Version>k__BackingField);
												GameDataManager s_instance = SingletonManager<GameDataManager>.s_instance;
												bool flag18 = (object)SingletonManager<GameDataManager>.s_instance == null;
												num = unchecked((nint)null);
												worldData = assetWithUID;
												if (!flag18)
												{
													GameModeData.Instance worldInstanceData = s_instance.m_worldInstanceData;
													bool flag19 = s_instance.m_worldInstanceData == null;
													num = unchecked((nint)null);
													worldData = assetWithUID;
													if (!flag19)
													{
														bool flag20;
														if ((object)worldInstanceData.m_activeWorldData != null)
														{
															object obj11 = (object)assetWithUID - (object)worldInstanceData.m_activeWorldData;
															flag20 = obj11 == null;
														}
														else
														{
															flag20 = ((UnityEngine.Object)assetWithUID).m_CachedPtr == (IntPtr)0;
														}
														bool flag21 = !flag20;
														num = unchecked((nint)null);
														worldData = assetWithUID;
														object obj12 = 0;
														nint num2 = ((Serializer)readSerializer).<Version>k__BackingField;
														if (flag21)
														{
															Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000F990");
															throw new NullReferenceException();
														}
														ActorManager instance3 = SingletonManager<ActorManager>.Instance;
														bool flag22 = (object)instance3 == null;
														num = unchecked((nint)null);
														worldData = assetWithUID;
														if (!flag22)
														{
															bool flag23 = instance3.m_actors == null;
															num = unchecked((nint)null);
															worldData = assetWithUID;
															if (!flag23)
															{
																bool flag24 = instance3.m_actors.TryGetValue(1, out var value);
																bool flag25 = value == null;
																num = 0;
																worldData = assetWithUID;
																if (flag25)
																{
																	Exception ex2 = new Exception("Unable to find player actor.  Oh dear");
																	ex2..ctor("Unable to find player actor.  Oh dear");
																	throw ex2;
																}
																bool flag26 = instance3.m_actors.TryGetValue(1, out value);
																bool flag27 = !flag26;
																num = 0;
																worldData = assetWithUID;
																if (!flag27)
																{
																	((PlayerManager)flag26).TryAssignPrimaryPlayer();
																	bool flag28 = ((Dictionary<int, Actor>)(object)typeof(PositionModule)).TryGetValue(0, out value);
																	bool flag29 = value == null;
																	num = 0;
																	worldData = assetWithUID;
																	if (!flag29)
																	{
																		bool flag30 = !flag28;
																		num = 0;
																		worldData = assetWithUID;
																		if (!flag30)
																		{
																			bool flag31 = ((ComponentCollection<PositionModule.Component>)(object)typeof(PositionModule)).TryGet(value.m_id, out PositionModule.Component _);
																			OnSetupComplete((LevelData.Level)0, assetWithUID, a_isNew: false);
																			SerializationManager instance4 = Singleton<SerializationManager>.Instance;
																			bool flag32 = instance4 == null;
																			num = unchecked((nint)null);
																			worldData = assetWithUID;
																			if (!flag32)
																			{
																				instance4.Clear();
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
					}
				}
			}
		}
		goto IL_06a0;
		IL_06a0:
		throw new NullReferenceException();
	}

	private void OnSetupComplete(LevelData.Level a_startingLevel, WorldData a_worldData, bool a_isNew)
	{
		//IL_0015: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v40 @ rax_v2+88]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ rdi_v2+DC]");
		GridManager gridManager = default;
		bool flag = gridManager.HasActiveLevel(ELocalPlayerId.Primary);
		bool flag2 = a_isNew;
		if (!flag)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v57 @ rdi_v2+DC]");
			GridManager gridManager2 = default;
			gridManager2.SetActiveLevel(ELocalPlayerId.Primary, a_startingLevel);
			flag2 = false;
		}
		SingletonManager<GameDataManager>.s_instance.OnWorldInitialised(a_isNew);
		TreasureProxyActorType.FixRogueTreasureActors();
		RepairOperations.HookUpZoneActors();
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		object obj3 = default;
		object obj2 = obj3;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v251 @ r8_v5+2C8] (should have been resolved before IL gen)");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		object obj5 = default;
		object obj4 = obj5;
		Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v253 @ r8_v7+2B8] (should have been resolved before IL gen)");
		UIMenu_CoopDividers uIMenu_CoopDividers = IUIStack.OpenPrimary<UIMenu_CoopDividers>();
		UIMenu_Toasts uIMenu_Toasts = IUIStack.OpenPrimary<UIMenu_Toasts>();
		m_loadComplete = true;
	}

	private unsafe void BeginGame()
	{
		//IL_082a: Expected VT, but got I
		//IL_001b: Expected Obj, but got I
		//IL_00c9: Expected VT, but got I4
		//IL_0051: Expected Obj, but got I
		//IL_07b0: Expected VT, but got I4
		//IL_07d6: Expected VT, but got I4
		//IL_009a: Expected Obj, but got I
		//IL_07ec: Expected Obj, but got I
		//IL_0143: Expected Obj, but got I4
		//IL_0160: Invalid comparison between VT and I
		//IL_0879: Expected Obj, but got I
		//IL_0236: Invalid comparison between VT and I
		//IL_01ae: Expected Obj, but got I
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Expected Obj, but got Unknown
		//IL_0296: Expected Obj, but got I
		//IL_025f: Expected Obj, but got I
		//IL_027c: Expected VT, but got I4
		//IL_0284: Expected I4, but got Obj
		//IL_037d: Expected VT, but got I4
		//IL_037d: Expected Obj, but got I4
		//IL_03db: Expected Obj, but got I4
		//IL_020b: Expected VT, but got Ref
		//IL_02e2: Expected VT, but got I4
		//IL_02e2: Expected Obj, but got I4
		//IL_03f0: Expected Obj, but got I
		//IL_0319: Expected VT, but got Obj
		//IL_0405: Expected Obj, but got I
		//IL_0424: Expected I, but got VT
		//IL_0521: Expected VT, but got I
		//IL_03ab: Expected VT, but got Ref
		//IL_03b0: Expected I, but got Obj
		//IL_03b8: Expected VT, but got Ref
		//IL_0348: Expected I4, but got I8
		//IL_034e: Expected I, but got Obj
		//IL_035b: Expected VT, but got Obj
		//IL_0363: Expected I4, but got Obj
		//IL_0536: Expected Obj, but got I
		//IL_043a: Expected I, but got Obj
		//IL_0448: Expected I, but got Obj
		//IL_0458: Expected Obj, but got I
		//IL_0484: Expected I, but got Obj
		//IL_054c: Expected Obj, but got I
		//IL_0570: Expected VT, but got I
		//IL_04a2: Expected Obj, but got I
		//IL_04cc: Expected I, but got Obj
		//IL_04dc: Expected Obj, but got I
		//IL_04f2: Expected I, but got Obj
		//IL_0502: Expected Obj, but got I
		//IL_0590: Expected VT, but got I4
		//IL_05ce: Expected I4, but got Obj
		//IL_05ce: Expected VT, but got I4
		//IL_0612: Expected Obj, but got I
		//IL_0683: Expected Obj, but got I
		//IL_0716: Expected F4, but got I
		//IL_0716: Expected Obj, but got I
		//IL_0716: Expected Obj, but got I
		//IL_072f: Expected Obj, but got I
		IntPtr intPtr = default;
		bool a_triggerChangeEvent = default;
		((ComponentCollection<ActionMapModule.Component>)(object)this).Commit((ActionMapModule.Component)(nint)intPtr, a_triggerChangeEvent);
		_ = 2;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v43 @ rax_v2+68]");
		Callback callback = (Callback)0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v43 @ rax_v2+68]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v43 @ rax_v2+68]");
			((Callback)0).Invoke();
		}
		if (!m_isNewGame)
		{
			SerializationManager instance = Singleton<SerializationManager>.Instance;
			bool flag = instance.m_serializerReadVersion >= 103;
			callback = (Callback)0;
			if (!flag)
			{
				RepairOperations.TryRepairTutorial();
				callback = null;
			}
		}
		((ComponentCollection<ActionMapModule.Component>)(object)callback).Commit((ActionMapModule.Component)0, a_triggerChangeEvent);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v194 @ rax_v22+1A8]");
		IntPtr intPtr2;
		nint num7;
		MonoStateMachine monoStateMachine2;
		if ((nint)0 == 0)
		{
			SubwayManager.InitSubways();
			List<int> list = new List<int>();
			((List<int>)(object)typeof(ActionMapModule))..ctor();
			List<int> list2 = default;
			((ComponentCollection<ActionMapModule.Component>)(object)list2).GetActors(list);
			object obj = 0;
			List<int> list3 = list;
			object obj2 = default;
			ActionMapModule.Component component = default;
			object obj4 = default;
			ActionMapModule.Component component3 = default;
			object obj6 = default;
			object obj7 = default;
			List<int> list4 = default;
			while (true)
			{
				if (obj2 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v120 @ stack_-E8_v11+1C]");
					if (component == (ActionMapModule.Component)(object)0)
					{
						object obj3 = obj4;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v120 @ stack_-E8_v11+18]");
						if ((nint)obj3 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v120 @ stack_-E8_v11+10]");
							object obj5 = 0;
							obj4++;
							ComponentCollection<ActionMapModule.Component> components = ActionMapModule.Component.Components;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v696 @ rdx_v43+20+v1460 @ rcx_v64*4]");
							ActionMapModule.Component component2 = components.Get(0);
							component3.ResumePendingAction();
							ActionMapModule.Component.Components.Commit((ActionMapModule.Component)(&obj6));
							obj = obj7;
							list3 = list4;
							continue;
						}
						break;
					}
					break;
				}
				throw new NullReferenceException();
			}
			bool flag2 = obj2 == null;
			ComponentCollection<ActionMapModule.Component> componentCollection = (ComponentCollection<ActionMapModule.Component>)0;
			if (!flag2)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v120 @ stack_-E8_v11+1C]");
				if (component == (ActionMapModule.Component)(object)0)
				{
					nint num;
					Quaternion quaternion;
					int num2;
					if (!m_isNewGame)
					{
						((ComponentCollection<ActionMapModule.Component>)0).Commit(component, a_triggerChangeEvent: false);
						StoryManager storyManager = default;
						storyManager.ResumeRootStory();
						num = 0;
						quaternion = (Quaternion)0;
						num2 = (int)storyManager;
					}
					else
					{
						((ComponentCollection<ActionMapModule.Component>)0).Commit(component, a_triggerChangeEvent: false);
						PlayerManager playerManager = default;
						Actor localPrimaryPlayer = playerManager.LocalPrimaryPlayer;
						if (!CustomisationSequenceHelper.IsOnCustomisationLevel(localPrimaryPlayer.m_id))
						{
							((ComponentCollection<ActionMapModule.Component>)localPrimaryPlayer.m_id).Commit((ActionMapModule.Component)0, a_triggerChangeEvent: false);
							WorldData expectedWorldData = GameModeData.ExpectedWorldData;
							StoryManager storyManager2 = default;
							storyManager2.BeginRootStory(expectedWorldData.m_startingLevelStory);
							((ComponentCollection<ActionMapModule.Component>)(object)storyManager2).Commit((ActionMapModule.Component)expectedWorldData.m_startingLevelStory, false);
							LevelData expectedPrimaryLevel = GameModeData.ExpectedPrimaryLevel;
							StoryManager storyManager3 = default;
							storyManager3.Begin(expectedPrimaryLevel.m_triggerStoryOnEnter, null, -1);
							num = unchecked((nint)null);
							quaternion = (Quaternion)expectedPrimaryLevel.m_triggerStoryOnEnter;
							num2 = (int)storyManager3;
						}
						else
						{
							((ComponentCollection<ActionMapModule.Component>)localPrimaryPlayer.m_id).Commit((ActionMapModule.Component)0, a_triggerChangeEvent: false);
							PlayerManager playerManager2 = default;
							Actor localPrimaryPlayer2 = playerManager2.LocalPrimaryPlayer;
							Quaternion customisationRotation = CustomisationSequenceHelper.GetCustomisationRotation();
							float num3 = default;
							RotationModule.Component.SetRotation(localPrimaryPlayer2.m_id, (Quaternion)(&num3));
							num = unchecked((nint)null);
							quaternion = (Quaternion)(&num3);
							num2 = localPrimaryPlayer2.m_id;
						}
					}
					((ComponentCollection<ActionMapModule.Component>)num2).Commit((ActionMapModule.Component)quaternion, (byte)num != 0);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v204 @ rax_v45+90]");
					ComponentCollection<ActionMapModule.Component> componentCollection2 = (ComponentCollection<ActionMapModule.Component>)0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v236 @ rcx_v47 (Core.Actors.ComponentCollection`1<Core.Actors.Modules.ActionMapModule+Component>)+40]");
					object obj8 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v236 @ rcx_v47 (Core.Actors.ComponentCollection`1<Core.Actors.Modules.ActionMapModule+Component>)+40]");
					bool flag3 = (nint)0 == 0;
					nint num4 = (nint)quaternion;
					if (!flag3)
					{
						num = (nint)obj8;
						nint num5 = (nint)typeof(GameState_Cinematic);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1647 @ rdx_v33 (Il2CppClass<Core.States.GameState_Cinematic>)+130]");
						MonoStateMachine monoStateMachine = (MonoStateMachine)0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v146 @ r8_v22 (Il2CppMethodInfo)+130]");
						nint num6 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1647 @ rdx_v33 (Il2CppClass<Core.States.GameState_Cinematic>)+130]");
						bool flag4 = num6 < 0;
						num4 = (nint)typeof(GameState_Cinematic);
						if (!flag4)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v146 @ r8_v22 (Il2CppMethodInfo)+C8]");
							object obj9 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1662 @ rax_v86+FFFFFFF8+v1648 @ rax_v85 (Core.States.MonoStateMachine)*8]");
							bool flag5 = 0 == (nint)typeof(GameState_Cinematic);
							num4 = (nint)typeof(GameState_Cinematic);
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1647 @ rdx_v33 (Il2CppClass<Core.States.GameState_Cinematic>)+130]");
							componentCollection2 = (ComponentCollection<ActionMapModule.Component>)0;
							intPtr2 = num;
							num7 = (nint)typeof(GameState_Cinematic);
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1647 @ rdx_v33 (Il2CppClass<Core.States.GameState_Cinematic>)+130]");
							monoStateMachine2 = (MonoStateMachine)0;
							if (flag5)
							{
								goto IL_055f;
							}
						}
					}
					componentCollection2.Commit((ActionMapModule.Component)num4, (byte)num != 0);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v205 @ rax_v83+90]");
					monoStateMachine2 = (MonoStateMachine)0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v205 @ rax_v83+90]");
					((MonoStateMachine)0).SetState<GameState_Run>();
					intPtr2 = num;
					num7 = 0;
					goto IL_055f;
				}
				System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
				componentCollection = null;
			}
			throw new NullReferenceException();
		}
		((ComponentCollection<ActionMapModule.Component>)(object)callback).Commit((ActionMapModule.Component)0, a_triggerChangeEvent);
		ClientNetworking clientNetworking = default;
		clientNetworking.DoDisconnect(a_updateGameState: false);
		((ComponentCollection<ActionMapModule.Component>)(object)clientNetworking).Commit((ActionMapModule.Component)0, false);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v221 @ rax_v25+90]");
		((MonoStateMachine)0).SetState<GameState_Run_Out>();
		return;
		IL_055f:
		((ComponentCollection<ActionMapModule.Component>)(object)monoStateMachine2).Commit((ActionMapModule.Component)num7, (byte)(nint)intPtr2 != 0);
		LoadSaveManager loadSaveManager = default;
		loadSaveManager.ClearCanDoOnExitAutoSave();
		((ComponentCollection<ActionMapModule.Component>)(object)loadSaveManager).Commit((ActionMapModule.Component)0, (byte)(nint)intPtr2 != 0);
		UIManager uIManager = default;
		uIManager.OpenForAll<UIMenu_ChatHUD>();
		NetworkMessage_PlayerFullyLoaded networkMessage_PlayerFullyLoaded = new NetworkMessage_PlayerFullyLoaded();
		((ComponentCollection<ActionMapModule.Component>)(object)typeof(NetworkMessage_PlayerFullyLoaded)).Commit((ActionMapModule.Component)1, (byte)(int)networkMessage_PlayerFullyLoaded != 0);
		byte[] a_data = default;
		bool a_replaceIfExist = default;
		int a_playerId = default;
		NetworkMessage.SendMessage(1, NetworkMessage.MessageType.PLAYER_FULLY_LOADED, a_data, a_preUpdate: false, a_replaceIfExist, a_playerId);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v208 @ rax_v57+88]");
		object obj10 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v209 @ rax_v58+DC]");
		GridManager gridManager = default;
		GridManager.Grid grid = gridManager.get_Item(ELocalPlayerId.Primary);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v211 @ rax_v61 (Core.Grids.GridManager+Grid)+10]");
		nint num8 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v212 @ rax_v62+E0]");
		bool flag6 = num8 != 0;
		bool flag7 = false;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v209 @ rax_v58+DC]");
		RadioStationBase radioStationBase = (RadioStationBase)0;
		if (!flag6)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
			PlayerManager playerManager3 = default;
			Actor localPrimaryPlayer3 = playerManager3.LocalPrimaryPlayer;
			CustomisationSequenceHelper.OpenMenu(localPrimaryPlayer3.m_id);
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000F880");
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000F880");
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000F880");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v215 @ rax_v74+B0]");
			nint num9 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v216 @ rax_v75+90]");
			nint num10 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v217 @ rax_v76+98]");
			((Radio)num9).FadeInCustomStation((RadioStationBase)num10, 0f);
			flag7 = false;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v216 @ rax_v75+90]");
			radioStationBase = (RadioStationBase)0;
		}
		if (NetworkState.IsOnlineCoopClient)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180025770");
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
			PlayerManager playerManager4 = default;
			Actor localPrimaryPlayer4 = playerManager4.LocalPrimaryPlayer;
			AchievementManager achievementManager = default;
			achievementManager.TriggerUnlocks(localPrimaryPlayer4.m_id);
		}
	}

	public unsafe static PositionModule.Component.LevelPosition GetPlayerSpawn(LevelData.Level a_startingLevel)
	{
		//IL_004e: Expected I, but got Obj
		//IL_007e: Expected I, but got Obj
		//IL_00b0: Expected I, but got Obj
		//IL_00fb: Expected Obj, but got I4
		//IL_021d: Expected native int or pointer, but got VT
		//IL_022f: Expected native int or pointer, but got VT
		List<Actor> list = new List<Actor>();
		EActorTag[] array = new EActorTag[1];
		bool flag = array == null;
		nint num = (nint)typeof(EActorTag[]);
		if (!flag)
		{
			bool flag2 = array.Length <= 0;
			num = (nint)typeof(EActorTag[]);
			if (flag2)
			{
				throw new IndexOutOfRangeException();
			}
			_ = 3;
			bool flag3 = (object)SingletonManager<ActorManager>.s_instance == null;
			num = (nint)typeof(EActorTag[]);
			if (!flag3)
			{
				List<Actor> a_actorCache = default;
				SingletonManager<ActorManager>.s_instance.GetActorsWithTag(ref a_actorCache, array);
				if (a_actorCache != null)
				{
					List<Actor>.Enumerator enumerator = default;
					if (enumerator.MoveNext())
					{
						object obj = 0;
						throw new NullReferenceException();
					}
					PositionModule.Component.LevelPosition levelPosition = default;
					Vector3 vector = default;
					((PositionModule.Component.LevelPosition*)(nint)levelPosition)->m_position = vector;
					((PositionModule.Component.LevelPosition*)(nint)levelPosition)-><RawWorldPosition>k__BackingField = vector;
					return levelPosition;
				}
			}
		}
		throw new NullReferenceException();
	}

	private bool TryResolveMP()
	{
		//IL_01b7: Expected I4, but got Obj
		//IL_006b: Expected Obj, but got I
		//IL_00c9: Expected Obj, but got I4
		//IL_0113: Expected Obj, but got I
		//IL_0129: Expected Obj, but got I
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Expected Obj, but got Unknown
		if (!NetworkState.IsOnlineCoop)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180014ED0");
			AssetManager assetManager = default;
			if ((object)assetManager != null)
			{
				PlayerActorType assetWithName = assetManager.GetAssetWithName<PlayerActorType>("ActorType_Player", false);
				PlayerActorType assetWithName2 = ((AssetManager)0).GetAssetWithName<PlayerActorType>("ActorType_Player", false);
				if ((object)assetWithName2 != null && ((ActorType)assetWithName2).m_unlockGuideEntryOnDiscovery)
				{
					bool flag = ((Dictionary<ActorType, HashSet<int>>)((ActorType)assetWithName2).m_unlockGuideEntryOnDiscovery).TryGetValue(assetWithName, out var value);
					if (!flag)
					{
						return flag;
					}
					if (value != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v84 @ stack_18_v3 (System.Collections.Generic.HashSet`1<System.Int32>)+20]");
						object obj = -1;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v84 @ stack_18_v3 (System.Collections.Generic.HashSet`1<System.Int32>)+20]");
						object obj2 = (nint)0 ^ (nint)1;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v84 @ stack_18_v3 (System.Collections.Generic.HashSet`1<System.Int32>)+20]");
						object obj3 = 0 ^ obj;
						object obj4 = obj2 & obj3;
						bool flag2 = (nint)obj4 < 0;
						bool flag3 = (nint)obj < 0;
						bool flag4 = obj == null;
						bool flag5 = flag3 == flag2;
						bool flag6 = !flag4;
						return flag6 & flag5;
					}
				}
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}
		return false;
	}

	private unsafe void BeginResolvePlayers()
	{
		//IL_0044: Expected Obj, but got Ref
		//IL_00aa: Expected Obj, but got I
		//IL_00e4: Expected Obj, but got I
		//IL_0358: Expected Obj, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180014ED0");
		AssetManager assetManager = default;
		bool flag = (object)assetManager == null;
		object obj = default;
		Dictionary<object, object> dictionary = (Dictionary<object, object>)(&obj);
		if (!flag)
		{
			PlayerActorType assetWithName = assetManager.GetAssetWithName<PlayerActorType>("ActorType_Player", false);
			dictionary = (Dictionary<object, object>)(object)SingletonManager<ActorManager>.s_instance;
			if ((object)SingletonManager<ActorManager>.s_instance != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v408 @ rcx_v51 (System.Collections.Generic.Dictionary`2<System.Object, System.Object>)+68]");
				dictionary = (Dictionary<object, object>)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v408 @ rcx_v51 (System.Collections.Generic.Dictionary`2<System.Object, System.Object>)+68]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v408 @ rcx_v51 (System.Collections.Generic.Dictionary`2<System.Object, System.Object>)+68]");
					object collection = ((Dictionary<object, object>)0).get_Item((object)assetWithName);
					Dictionary<object, object> dictionary2 = default;
					if (dictionary2 != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v118 @ stack_20_v2 (System.Collections.Generic.Dictionary`2<System.Object, System.Object>)+18]");
						((List<int>)(object)dictionary2).InsertRange(0, (IEnumerable<int>)collection);
						int num = 0;
						dictionary = dictionary2;
						bool key;
						ref ActionMapModule.Component value2;
						while (true)
						{
							if (dictionary != null)
							{
								if (num < (nint)dictionary._entries)
								{
									if (num < (nint)dictionary._entries)
									{
										int[] buckets = dictionary._buckets;
										if (buckets[num] != 1)
										{
											bool flag2 = StoredPlayerActorType.TryStorePlayer(buckets[num], out var _, a_isLoad: true);
											PlayerManager.BootPlayer(buckets[num]);
											ActorManager instance = SingletonManager<ActorManager>.Instance;
											instance.DestroyActor(buckets[num], a_immediately: true);
											dictionary = dictionary2;
										}
										num++;
										continue;
									}
									System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
									dictionary = null;
								}
								else
								{
									if (ActionMapModule.Component.Components == null)
									{
										throw new NullReferenceException();
									}
									if (ComponentCollection<ActionMapModule.Component>.s_actorIdToComponent != null)
									{
										bool flag3 = ComponentCollection<ActionMapModule.Component>.s_actorIdToComponent.TryGetValue(1, out var value);
										bool flag4 = !flag3;
										key = true;
										value2 = ref value;
										if (!flag4)
										{
											value.Commit();
											key = true;
											value2 = ref *(ActionMapModule.Component*)null;
										}
										break;
									}
								}
								throw new NullReferenceException();
							}
							throw new NullReferenceException();
						}
						object obj2 = default;
						bool flag5 = ((Dictionary<int, ActionMapModule.Component>)(&obj2)).TryGetValue(key ? 1 : 0, out value2);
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

	private unsafe void InitPlayerGrids()
	{
		//IL_0015: Expected VT, but got I
		//IL_0022: Expected VT, but got Ref
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v37 @ rax_v2+A8]");
		Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator enumerator = (Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator)0;
		Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator enumerator2 = default;
		if (enumerator2.MoveNext())
		{
			Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator enumerator3 = (Dictionary<ELocalPlayerId, PlayerWrapper_Local>.Enumerator)(&enumerator2);
			GridManager s_instance = SingletonManager<GridManager>.s_instance;
			Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm6,8\"");
			PlayerWrapper_Local playerWrapper_Local = null;
			throw new NullReferenceException();
		}
	}

	private unsafe void DestroyUnusedActors()
	{
		//IL_0064: Expected VT, but got Ref
		GlobalVars_Actors globalVars_Actors = GlobalVariableManager.Get<GlobalVars_Actors>();
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
		HashSet<int> a_actors = default;
		SingletonManager<ActorManager>.s_instance.GetActorsOfType(globalVars_Actors.BuildDroneActor, ref a_actors);
		HashSet<int>.Enumerator enumerator = default;
		HashSet<int>.Enumerator enumerator3 = default;
		while (true)
		{
			if (enumerator.MoveNext())
			{
				HashSet<int>.Enumerator enumerator2 = (HashSet<int>.Enumerator)(&enumerator);
				ActorManager s_instance = SingletonManager<ActorManager>.s_instance;
				if ((object)SingletonManager<ActorManager>.s_instance == null)
				{
					break;
				}
				if (s_instance.m_actors.TryGetValue(0, out var _))
				{
					if (!SingletonManager<ActorManager>.s_instance.CanDestroy(0))
					{
						SingletonManager<ActorManager>.s_instance.DestroyActorDeferred(0);
					}
					else
					{
						SingletonManager<ActorManager>.s_instance.DestroyActorImmediate(0);
					}
				}
				continue;
			}
			bool flag = enumerator3.MoveNext();
			return;
		}
		throw new NullReferenceException();
	}

	public GameState_Run_In()
	{
		//IL_0015: Expected I, but got Obj
		nint num = (nint)typeof(UnityEngine.Object);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v27 @ rcx_v2 (Il2CppClass<UnityEngine.Object>)+E4]");
		if ((nint)0 != 0)
		{
		}
	}
}
