using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Core.Actors;
using Core.Actors.ActionStage;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Assets;
using Core.Data;
using Core.Debugging;
using Core.GameData;
using Core.GameLogic;
using Core.Grids;
using Core.Input;
using Core.Input.Wrapper;
using Core.Level;
using Core.Localization;
using Core.Managers;
using Core.Networking;
using Core.Networking.Messages;
using Core.Options;
using Core.Options.ParamTypes;
using Core.Rumble;
using Core.Sim.Systems;
using Core.States;
using Core.UI;
using Core.UI.Customisation;
using Core.Utils;
using Cpp2ILInjected;
using UnityEngine;
using UnityEngine.Bindings;
using UnityEngine.CrashReportHandler;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Users;
using UnityEngine.InputSystem.Utilities;

namespace Core.Player;

public class PlayerManager : SingletonManager<PlayerManager>
{
	[Serializable]
	public struct PlayerColours
	{
		public Color BaseColour;

		public Color UIColour;

		public Color FontColour;

		public Color BGColour;
	}

	private PlayerColourSO m_playerColourData;

	private GameObject m_pingSelfPrefabFX;

	private GameObject m_pingDirectionPrefabFX;

	private Dictionary<int, Material[]> m_pingSelfMatInstPerPlayer;

	private Dictionary<int, Material[]> m_pingDirectionMatInstPerPlayer;

	private InputActionReference m_pauseGameRef;

	private List<PlayerWrapperBase> m_allWrappers;

	private PlayerWrapper_Local <LocalPrimaryPlayerWrapper>k__BackingField;

	private PlayerWrapperBase m_hostPlayerWrapper;

	private Actor m_localPrimaryPlayer;

	private Dictionary<int, PlayerWrapperBase> m_players;

	private Dictionary<ELocalPlayerId, PlayerWrapper_Local> m_localPlayers;

	public List<ELocalPlayerId> LocalPlayerIds;

	public List<int> ActiveActorIds;

	public List<PlayerWrapper_Local> ActiveLocalActors;

	private HashSet<int> m_pendingPlayerRemoves;

	public Callback<ELocalPlayerId> OnLocalPlayerLeft;

	public Callback<ELocalPlayerId> OnLocalPlayerJoined;

	public Callback<int> OnPlayerLeft;

	public Callback<PlayerWrapperBase> OnPlayerLeaving;

	public Callback<int> OnPlayerJoined;

	public Callback OnPlayerRequestSent;

	public Callback<int> OnPlayerInfoUpdated;

	private bool m_isQuitting;

	private bool m_enableQuickCoopOnStart;

	private bool m_quickCoopEnabled;

	public static int MaxPlayerCount => 4;

	public PlayerWrapper_Local LocalPrimaryPlayerWrapper
	{
		get
		{
			return <LocalPrimaryPlayerWrapper>k__BackingField;
		}
		private set
		{
			<LocalPrimaryPlayerWrapper>k__BackingField = value;
		}
	}

	public PlayerWrapperBase HostPlayerWrapper
	{
		get
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C160");
			object obj = default;
			if (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v32 @ rax_v2+60]");
				if ((nint)0 != 2)
				{
					Log.Error("Do not use this value unless RuntimeManager is ready");
				}
				return m_hostPlayerWrapper;
			}
			return (PlayerWrapperBase)(object)new NullReferenceException();
		}
		set
		{
			m_hostPlayerWrapper = value;
		}
	}

	public Actor LocalPrimaryPlayer
	{
		get
		{
			//IL_00a8: Expected Obj, but got I
			if (m_localPrimaryPlayer == null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C160");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v46 @ rax_v4+60]");
				if ((nint)0 != 2)
				{
					Exception ex = new Exception("Trying to access primary player before we are ready");
					ex..ctor("Trying to access primary player before we are ready");
					throw ex;
				}
				PlayerWrapper_Local playerWrapper_Local = <LocalPrimaryPlayerWrapper>k__BackingField;
				if (((PlayerWrapperBase)playerWrapper_Local).<ActorId>k__BackingField <= 0)
				{
					Exception ex2 = new Exception("Trying to access primary player before wrapper is ready");
					ex2..ctor("Trying to access primary player before wrapper is ready");
					throw ex2;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C1C0");
				PlayerWrapper_Local playerWrapper_Local2 = <LocalPrimaryPlayerWrapper>k__BackingField;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v140 @ rax_v22+70]");
				Actor localPrimaryPlayer = ((Dictionary<int, Actor>)0).get_Item(((PlayerWrapperBase)playerWrapper_Local2).<ActorId>k__BackingField);
				m_localPrimaryPlayer = localPrimaryPlayer;
			}
			return m_localPrimaryPlayer;
		}
	}

	public static int LocalPrimaryId
	{
		get
		{
			//IL_0015: Expected Obj, but got I
			//IL_0061: Expected Obj, but got I
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v27 @ rax_v2+88]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v38 @ rcx_v10+38]");
			if ((nint)0 > (nint)0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rax_v12+88]");
				object obj2 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v51 @ rax_v13+38]");
				return 0;
			}
			Exception ex = new Exception("Trying to access primary wrapper before id has been assigned");
			ex..ctor("Trying to access primary wrapper before id has been assigned");
			throw ex;
		}
	}

	public bool HasLocalPrimaryPlayer
	{
		get
		{
			bool flag = (nint)m_localPrimaryPlayer < 0;
			bool flag2 = m_localPrimaryPlayer == null;
			bool flag3 = !flag;
			bool flag4 = !flag2;
			return flag4 & flag3;
		}
	}

	public InputActionReference PauseGameRef => m_pauseGameRef;

	public Dictionary<int, PlayerWrapperBase> Players => m_players;

	public Dictionary<ELocalPlayerId, PlayerWrapper_Local> LocalPlayers => m_localPlayers;

	public bool IsLocalCoop
	{
		get
		{
			//IL_00be: Expected I4, but got Obj
			//IL_0022: Expected Obj, but got I
			//IL_002b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0030: Expected Obj, but got Unknown
			//IL_0039: Unknown result type (might be due to invalid IL or missing references)
			//IL_003e: Expected Obj, but got Unknown
			Dictionary<ELocalPlayerId, PlayerWrapper_Local> localPlayers = m_localPlayers;
			if (m_localPlayers != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rcx_v2 (System.Collections.Generic.Dictionary`2<Core.Input.Wrapper.ELocalPlayerId, Core.Input.Wrapper.PlayerWrapper_Local>)+20]");
				nint num = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rcx_v2 (System.Collections.Generic.Dictionary`2<Core.Input.Wrapper.ELocalPlayerId, Core.Input.Wrapper.PlayerWrapper_Local>)+28]");
				object obj = num - 0;
				object obj2 = obj - 1;
				object obj3 = obj ^ 1;
				object obj4 = obj ^ obj2;
				object obj5 = obj3 & obj4;
				bool flag = (nint)obj5 < 0;
				bool flag2 = (nint)obj2 < 0;
				bool flag3 = obj2 == null;
				bool flag4 = flag2 == flag;
				bool flag5 = !flag3;
				return flag5 & flag4;
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}
	}

	public bool IsCoop
	{
		get
		{
			//IL_00a3: Expected I4, but got Obj
			//IL_0022: Expected Obj, but got I
			Dictionary<ELocalPlayerId, PlayerWrapper_Local> localPlayers = m_localPlayers;
			if (m_localPlayers != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rcx_v3 (System.Collections.Generic.Dictionary`2<Core.Input.Wrapper.ELocalPlayerId, Core.Input.Wrapper.PlayerWrapper_Local>)+20]");
				nint num = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rcx_v3 (System.Collections.Generic.Dictionary`2<Core.Input.Wrapper.ELocalPlayerId, Core.Input.Wrapper.PlayerWrapper_Local>)+28]");
				object obj = num - 0;
				if ((nint)obj > 1 || NetworkState.IsOnlineCoop)
				{
					return true;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180012130");
				object obj2 = default;
				if (obj2 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v77 @ rax_v11+90]");
					return false;
				}
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}
	}

	public bool HasMultiplePlayers
	{
		get
		{
			//IL_00be: Expected I4, but got Obj
			//IL_0022: Expected Obj, but got I
			//IL_002b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0030: Expected Obj, but got Unknown
			//IL_0039: Unknown result type (might be due to invalid IL or missing references)
			//IL_003e: Expected Obj, but got Unknown
			Dictionary<int, PlayerWrapperBase> players = m_players;
			if (m_players != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rcx_v2 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Input.Wrapper.PlayerWrapperBase>)+20]");
				nint num = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rcx_v2 (System.Collections.Generic.Dictionary`2<System.Int32, Core.Input.Wrapper.PlayerWrapperBase>)+28]");
				object obj = num - 0;
				object obj2 = obj - 1;
				object obj3 = obj ^ 1;
				object obj4 = obj ^ obj2;
				object obj5 = obj3 & obj4;
				bool flag = (nint)obj5 < 0;
				bool flag2 = (nint)obj2 < 0;
				bool flag3 = obj2 == null;
				bool flag4 = flag2 == flag;
				bool flag5 = !flag3;
				return flag5 & flag4;
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}
	}

	public static bool HasQuickCoop => true;

	protected override void InitInternal()
	{
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
		PlayerManager instance = default;
		SingletonManager<PlayerManager>.Instance = instance;
		Action<EOptionsKeys> a_listener = EVENT_OnOptionsChanged;
		GameOptions.OnAnyValueChanged.AddListener(a_listener);
	}

	protected override void DisposeInternal()
	{
		//IL_0044: Expected Obj, but got I
		SingletonManager<PlayerManager>.Instance = null;
		Callback<EOptionsKeys> onAnyValueChanged = GameOptions.OnAnyValueChanged;
		Action<EOptionsKeys> item = EVENT_OnOptionsChanged;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v70 @ rbx_v2 (Core.Utils.Callback`1<Core.Options.EOptionsKeys>)+10]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v70 @ rbx_v2 (Core.Utils.Callback`1<Core.Options.EOptionsKeys>)+10]");
			bool flag = ((List<object>)0).Remove(item);
		}
	}

	protected override void DisposeOnQuitInternal()
	{
		//IL_009e: Expected Obj, but got I
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Expected Obj, but got Unknown
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Expected Obj, but got Unknown
		RumbleController.StopAll();
		m_isQuitting = true;
		Dictionary<ELocalPlayerId, PlayerWrapper_Local>.ValueCollection values = m_localPlayers.Values;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		PlayerWrapperBase playerWrapperBase = default;
		while (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v89 @ stack_-28_v9+2C]");
			Dictionary<ELocalPlayerId, PlayerWrapper_Local> typeFromHandle;
			if (obj2 == null)
			{
				object obj3 = obj4;
				object obj7;
				bool flag;
				do
				{
					object obj5 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v89 @ stack_-28_v9+20]");
					if ((nint)obj5 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v89 @ stack_-28_v9+18]");
						object obj6 = 0;
						obj7 = obj3 + 1;
						object obj8 = obj3 * 2;
						object obj9 = obj3 + obj8;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v236 @ r9_v15+20+v674 @ rcx_v26*8]");
						flag = (nint)0 < (nint)0;
						obj3 = obj7;
						continue;
					}
					m_players.Clear();
					List<int> activeActorIds = ActiveActorIds;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ rcx_v17 (System.Collections.Generic.List`1<System.Int32>)+1C]");
					_ = (nint)0 + (nint)1;
					_ = 0;
					List<PlayerWrapper_Local> activeLocalActors = ActiveLocalActors;
					int version = activeLocalActors._version + 1;
					activeLocalActors._version = version;
					activeLocalActors._size = 0;
					if (activeLocalActors._size > 0)
					{
						Array.Clear(activeLocalActors._items, 0, activeLocalActors._size);
					}
					m_localPlayers.Clear();
					List<ELocalPlayerId> localPlayerIds = LocalPlayerIds;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v129 @ rcx_v21 (System.Collections.Generic.List`1<Core.Input.Wrapper.ELocalPlayerId>)+1C]");
					_ = (nint)0 + (nint)1;
					_ = 0;
					List<PlayerWrapperBase> allWrappers = m_allWrappers;
					int version2 = allWrappers._version + 1;
					allWrappers._version = version2;
					allWrappers._size = 0;
					if (allWrappers._size > 0)
					{
						Array.Clear(allWrappers._items, 0, allWrappers._size);
					}
					return;
				}
				while (flag);
				typeFromHandle = (Dictionary<ELocalPlayerId, PlayerWrapper_Local>)(object)typeof(UnityEngine.Object);
				bool flag2 = (object)playerWrapperBase == null;
				obj4 = obj7;
				if (!flag2)
				{
					bool flag3 = ((UnityEngine.Object)playerWrapperBase).m_CachedPtr == (IntPtr)0;
					obj4 = obj7;
					typeFromHandle = (Dictionary<ELocalPlayerId, PlayerWrapper_Local>)(object)typeof(UnityEngine.Object);
					if (!flag3)
					{
						playerWrapperBase.Dispose(a_isQuitting: true);
						obj4 = obj7;
					}
				}
				continue;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			typeFromHandle = null;
			break;
		}
		throw new NullReferenceException();
	}

	protected override void PostInitInternal()
	{
		PlayerWrapper_Local playerWrapper_Local = <LocalPrimaryPlayerWrapper>k__BackingField;
		if ((object)<LocalPrimaryPlayerWrapper>k__BackingField != null && ((UnityEngine.Object)playerWrapper_Local).m_CachedPtr != (IntPtr)0)
		{
			LocalPlayerCreated(<LocalPrimaryPlayerWrapper>k__BackingField);
			return;
		}
		Exception ex = new Exception("Primary player wrapper should be ready!?");
		throw ex;
	}

	public override void OnGameExitInternal()
	{
		//IL_00ba: Expected Obj, but got I
		//IL_004f: Expected Obj, but got I
		//IL_005f: Expected Obj, but got I
		//IL_0086: Expected Obj, but got I
		//IL_009f: Expected Obj, but got I4
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Expected Obj, but got Unknown
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Expected Obj, but got Unknown
		//IL_0334: Expected Obj, but got I4
		//IL_0359: Expected I4, but got I8
		//IL_0129: Expected Obj, but got I
		//IL_0378: Expected Obj, but got I
		//IL_03c2: Expected Obj, but got I
		//IL_044d: Expected Obj, but got I4
		//IL_0467: Expected Obj, but got I4
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_024a: Expected Obj, but got Unknown
		//IL_0253: Unknown result type (might be due to invalid IL or missing references)
		//IL_0258: Expected Obj, but got Unknown
		//IL_0264: Expected Obj, but got I4
		//IL_0215: Expected Obj, but got I4
		TryDisableQuickCoop();
		HashSet<int> pendingPlayerRemoves = m_pendingPlayerRemoves;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rbx_v1 (System.Collections.Generic.HashSet`1<System.Int32>)+24]");
		object obj2 = default;
		if ((nint)0 > (nint)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rbx_v1 (System.Collections.Generic.HashSet`1<System.Int32>)+18]");
			nint num = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rbx_v1 (System.Collections.Generic.HashSet`1<System.Int32>)+24]");
			Array.Clear((Array)num, 0, 0);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rbx_v1 (System.Collections.Generic.HashSet`1<System.Int32>)+10]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rbx_v1 (System.Collections.Generic.HashSet`1<System.Int32>)+10]");
			nint num2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v112 @ r8_v21+18]");
			Array.Clear((Array)num2, 0, 0);
			_ = 0;
			_ = 4294967295L;
			obj2 = 0;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v50 @ rbx_v1 (System.Collections.Generic.HashSet`1<System.Int32>)+38]");
		_ = (nint)0 + (nint)1;
		List<int> activeActorIds = ActiveActorIds;
		bool flag = (nint)ActiveActorIds < 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v94 @ rbp_v4 (System.Collections.Generic.List`1<System.Int32>)+18]");
		object obj3 = -1;
		if (!flag)
		{
			object obj4 = obj3 * 4;
			object obj5 = obj4 + 32;
			object obj6 = obj2;
			object obj12;
			do
			{
				List<int> activeActorIds2 = ActiveActorIds;
				object obj7 = obj3;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v131 @ rax_v36 (System.Collections.Generic.List`1<System.Int32>)+18]");
				bool flag6;
				if ((nint)obj7 < 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v131 @ rax_v36 (System.Collections.Generic.List`1<System.Int32>)+10]");
					object obj8 = 0;
					Dictionary<int, PlayerWrapperBase> players = m_players;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v86 @ r15_v8+v98 @ rdx_v16]");
					PlayerWrapperBase playerWrapperBase = players.get_Item(0);
					PlayerWrapper_Local playerWrapper_Local = <LocalPrimaryPlayerWrapper>k__BackingField;
					bool flag2 = (object)<LocalPrimaryPlayerWrapper>k__BackingField == null;
					bool flag3 = (object)playerWrapperBase == null;
					object obj9 = flag3 & flag2;
					bool flag4 = obj9 == null;
					object obj10 = !flag4;
					if (obj10 == null)
					{
						bool flag5;
						if ((object)<LocalPrimaryPlayerWrapper>k__BackingField != null)
						{
							if ((object)playerWrapperBase != null)
							{
								object obj11 = (object)playerWrapperBase - (object)<LocalPrimaryPlayerWrapper>k__BackingField;
								flag5 = obj11 == null;
							}
							else
							{
								flag5 = ((UnityEngine.Object)playerWrapper_Local).m_CachedPtr == (IntPtr)0;
							}
						}
						else
						{
							flag5 = ((UnityEngine.Object)playerWrapperBase).m_CachedPtr == (IntPtr)0;
						}
						flag6 = (flag5 ? 1 : 0) < (false ? 1 : 0);
						if (!flag5)
						{
							DoRemovePlayer(playerWrapperBase, a_isQuitting: true);
							obj6 = 0;
							goto IL_023c;
						}
					}
					flag6 = (nint)playerWrapperBase < 0;
					playerWrapperBase.Clean();
					goto IL_023c;
				}
				System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
				return;
				IL_023c:
				obj3--;
				obj5 -= 4;
				obj12 = !flag6;
				obj2 = obj6;
			}
			while (obj12 != null);
		}
		m_players.Clear();
		List<int> activeActorIds3 = ActiveActorIds;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v148 @ rcx_v10 (System.Collections.Generic.List`1<System.Int32>)+1C]");
		_ = (nint)0 + (nint)1;
		_ = 0;
		List<PlayerWrapper_Local> activeLocalActors = ActiveLocalActors;
		int version = activeLocalActors._version + 1;
		activeLocalActors._version = version;
		activeLocalActors._size = 0;
		if (activeLocalActors._size > 0)
		{
			Array.Clear(activeLocalActors._items, 0, activeLocalActors._size);
			obj2 = 0;
		}
		m_localPrimaryPlayer = null;
		m_hostPlayerWrapper = <LocalPrimaryPlayerWrapper>k__BackingField;
		<LocalPrimaryPlayerWrapper>k__BackingField.SetPlayerId(-1);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011610");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v137 @ rax_v17+60]");
		object obj13 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v138 @ rax_v18+28]");
		if ((nint)0 != 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011610");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v139 @ rax_v20+60]");
			((PlayerInputManager)0).DisableJoining();
		}
	}

	public override void OnGameStart(bool a_isNewGame)
	{
		//IL_0093: Expected Obj, but got I
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Expected Obj, but got Unknown
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Expected Obj, but got Unknown
		base.OnGameStart(a_isNewGame);
		Dictionary<int, PlayerWrapperBase>.ValueCollection values = m_players.Values;
		PlayerWrapperBase playerWrapperBase = null;
		object obj = default;
		object obj2 = default;
		object obj4 = default;
		PlayerWrapperBase playerWrapperBase2 = default;
		while (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v97 @ stack_-28_v9+2C]");
			if (obj2 == null)
			{
				object obj3 = obj4;
				bool flag;
				do
				{
					object obj5 = obj3;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v97 @ stack_-28_v9+20]");
					if ((nint)obj5 < 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v97 @ stack_-28_v9+18]");
						object obj6 = 0;
						obj4 = obj3 + 1;
						object obj7 = obj3 * 2;
						object obj8 = obj3 + obj7;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v120 @ rax_v33+20+v530 @ rdx_v16*8]");
						flag = (nint)0 < (nint)0;
						obj3 = obj4;
						continue;
					}
					if (m_enableQuickCoopOnStart)
					{
						EnableQuickCoop();
					}
					return;
				}
				while (flag);
				playerWrapperBase2.OnGameReady();
				continue;
			}
			System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
			playerWrapperBase = null;
			break;
		}
		throw new NullReferenceException();
	}

	public unsafe GenericPooling.PoolObject_Particles GetPingSelfPFX(int a_playerId, Transform a_transform)
	{
		//IL_00c9: Expected Obj, but got I4
		//IL_00d2: Expected Obj, but got I4
		//IL_00e8: Expected Obj, but got I4
		//IL_0084: Expected VT, but got Ref
		//IL_014c: Expected Obj, but got I
		//IL_014c: Expected Obj, but got I
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Expected Obj, but got Unknown
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Expected Obj, but got Unknown
		GenericPooling.PoolObject_Particles particleObjectFromPool = GenericPooling.GetParticleObjectFromPool(m_pingSelfPrefabFX, a_transform, bImmediatelyPutInBurnList: true);
		PingVisualMapper component = particleObjectFromPool.GO.GetComponent<PingVisualMapper>();
		Material[] array = default;
		if (!m_pingSelfMatInstPerPlayer.TryGetValue(a_playerId, out var _))
		{
			Color colour = GetColour(a_playerId);
			object obj = default;
			array = CachePingMaterialArray(component.m_rendererRefs, (Color)(&obj));
			bool flag = ((Dictionary<int, object>)(object)m_pingSelfMatInstPerPlayer).TryInsert(a_playerId, (object)array, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
		}
		Renderer[] rendererRefs = component.m_rendererRefs;
		object obj2 = 0;
		object obj3 = 0;
		Renderer[] rendererRefs2 = component.m_rendererRefs;
		object obj4 = 32;
		while (true)
		{
			if ((nint)obj3 < rendererRefs.Length)
			{
				if ((nint)obj2 >= rendererRefs2.Length || (nint)obj2 >= array.Length)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v142 @ rdi_v5+v127 @ rax_v15 (UnityEngine.Renderer[])]");
				nint num = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v142 @ rdi_v5+v363 @ rax_v20 (UnityEngine.Material[])]");
				((Renderer)num).SetMaterial((Material)0);
				rendererRefs2 = component.m_rendererRefs;
				obj2++;
				obj4 += 8;
				obj3 = obj2;
				rendererRefs = component.m_rendererRefs;
				continue;
			}
			return particleObjectFromPool;
		}
		return (GenericPooling.PoolObject_Particles)(object)new IndexOutOfRangeException();
	}

	public unsafe GenericPooling.PoolObject_Particles GetPingDirectionPFX(int a_playerId, Transform a_transform)
	{
		//IL_00c9: Expected Obj, but got I4
		//IL_00d2: Expected Obj, but got I4
		//IL_00e8: Expected Obj, but got I4
		//IL_0084: Expected VT, but got Ref
		//IL_014c: Expected Obj, but got I
		//IL_014c: Expected Obj, but got I
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Expected Obj, but got Unknown
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Expected Obj, but got Unknown
		GenericPooling.PoolObject_Particles particleObjectFromPool = GenericPooling.GetParticleObjectFromPool(m_pingDirectionPrefabFX, a_transform, bImmediatelyPutInBurnList: false);
		PingVisualMapper component = particleObjectFromPool.GO.GetComponent<PingVisualMapper>();
		Material[] array = default;
		if (!m_pingDirectionMatInstPerPlayer.TryGetValue(a_playerId, out var _))
		{
			Color colour = GetColour(a_playerId);
			object obj = default;
			array = CachePingMaterialArray(component.m_rendererRefs, (Color)(&obj));
			bool flag = ((Dictionary<int, object>)(object)m_pingDirectionMatInstPerPlayer).TryInsert(a_playerId, (object)array, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
		}
		Renderer[] rendererRefs = component.m_rendererRefs;
		object obj2 = 0;
		object obj3 = 0;
		Renderer[] rendererRefs2 = component.m_rendererRefs;
		object obj4 = 32;
		while (true)
		{
			if ((nint)obj3 < rendererRefs.Length)
			{
				if ((nint)obj2 >= rendererRefs2.Length || (nint)obj2 >= array.Length)
				{
					break;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v142 @ rdi_v5+v127 @ rax_v15 (UnityEngine.Renderer[])]");
				nint num = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v142 @ rdi_v5+v363 @ rax_v20 (UnityEngine.Material[])]");
				((Renderer)num).SetMaterial((Material)0);
				rendererRefs2 = component.m_rendererRefs;
				obj2++;
				obj4 += 8;
				obj3 = obj2;
				rendererRefs = component.m_rendererRefs;
				continue;
			}
			return particleObjectFromPool;
		}
		return (GenericPooling.PoolObject_Particles)(object)new IndexOutOfRangeException();
	}

	private unsafe Color GetColour(int a_actorId)
	{
		//IL_00f5: Expected F4, but got Obj
		//IL_00f0: Expected native int or pointer, but got VT
		//IL_0108: Expected VT, but got Obj
		//IL_0110: Expected native int or pointer, but got VT
		Color color = default;
		if (a_actorId >= 1 && a_actorId <= 4)
		{
			PlayerColourSO playerColourData = m_playerColourData;
			int num = a_actorId - 1;
			if ((object)m_playerColourData != null)
			{
				PlayerColourSO.PlayerColours[] colours = playerColourData.Colours;
				if (playerColourData.Colours != null)
				{
					if (num >= colours.Length)
					{
						Color randomColour = ColourUtils.GetRandomColour(num);
					}
					float r = default;
					((Color*)(nint)color)->r = r;
					return color;
				}
			}
			NullReferenceException ex = new NullReferenceException();
			return (Color)ex;
		}
		((Color*)(nint)color)->r = (float)typeof(!!0);
		return color;
	}

	private unsafe Material[] GetPlayerPingSelfMaterials(int a_playerId, Renderer[] a_renderers)
	{
		//IL_0046: Expected VT, but got Ref
		if (m_pingSelfMatInstPerPlayer != null)
		{
			Material[] array = default;
			if (!m_pingSelfMatInstPerPlayer.TryGetValue(a_playerId, out var _))
			{
				Color colour = GetColour(a_playerId);
				object obj = default;
				array = CachePingMaterialArray(a_renderers, (Color)(&obj));
				if (m_pingSelfMatInstPerPlayer == null)
				{
					goto IL_0094;
				}
				bool flag = ((Dictionary<int, object>)(object)m_pingSelfMatInstPerPlayer).TryInsert(a_playerId, (object)array, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
			}
			return array;
		}
		goto IL_0094;
		IL_0094:
		return (Material[])(object)new NullReferenceException();
	}

	private unsafe Material[] GetPlayerPingDirectionMaterials(int a_playerId, Renderer[] a_renderers)
	{
		//IL_0046: Expected VT, but got Ref
		if (m_pingDirectionMatInstPerPlayer != null)
		{
			Material[] array = default;
			if (!m_pingDirectionMatInstPerPlayer.TryGetValue(a_playerId, out var _))
			{
				Color colour = GetColour(a_playerId);
				object obj = default;
				array = CachePingMaterialArray(a_renderers, (Color)(&obj));
				if (m_pingDirectionMatInstPerPlayer == null)
				{
					goto IL_0094;
				}
				bool flag = ((Dictionary<int, object>)(object)m_pingDirectionMatInstPerPlayer).TryInsert(a_playerId, (object)array, System.Collections.Generic.InsertionBehavior.ThrowOnExisting);
			}
			return array;
		}
		goto IL_0094;
		IL_0094:
		return (Material[])(object)new NullReferenceException();
	}

	private unsafe Material[] CachePingMaterialArray(Renderer[] a_renderers, Color a_col)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected Obj, but got Unknown
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Expected Obj, but got Unknown
		//IL_0048: Expected Obj, but got I4
		//IL_0078: Expected Obj, but got I
		//IL_00e9: Expected I, but got Obj
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Expected Obj, but got Unknown
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Expected Obj, but got Unknown
		//IL_0098->IL015e: Incompatible stack heights: 1 vs 0
		//IL_00bf->IL015e: Incompatible stack heights: 2 vs 0
		//IL_021e->IL015e: Incompatible stack heights: 3 vs 0
		//IL_0159->IL0223: Incompatible stack heights: 5 vs 0
		if (a_renderers != null)
		{
			Material[] array = new Material[a_renderers.Length];
			object obj = a_renderers + 24;
			object obj2 = (object)a_renderers - (object)array;
			object obj3 = array + 32;
			object obj4 = 0;
			float value = default;
			object obj5 = default;
			while (true)
			{
				if (System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj4) < System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj))
				{
					bool flag = System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj4) >= System.Runtime.CompilerServices.Unsafe.As<object, UIntPtr>(ref obj);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v115 @ r12_v9+v87 @ r15_v9]");
					Material material = (Material)0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v115 @ r12_v9+v87 @ r15_v9]");
					if ((nint)0 == 0)
					{
						break;
					}
					bool flag2 = ((UnityEngine.Object)material).m_CachedPtr == (IntPtr)0;
					IntPtr sharedMaterial_Injected = Renderer.GetSharedMaterial_Injected(((UnityEngine.Object)material).m_CachedPtr);
					Material source = UnityEngine.Bindings.Unmarshal.UnmarshalUnityObject<Material>(sharedMaterial_Injected);
					Material material2 = new Material(source);
					if ((object)material2 == null)
					{
						break;
					}
					int num = Shader.PropertyToID("_TintColor");
					bool flag3 = ((UnityEngine.Object)material2).m_CachedPtr == (IntPtr)0;
					Material.SetColorImpl_Injected(((UnityEngine.Object)material2).m_CachedPtr, num, ref *(Color*)(&value));
					if (array == null)
					{
						break;
					}
					nint num2 = (nint)array;
					Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18050C160");
					bool flag4 = obj5 == null;
					bool flag5 = (nint)obj4 >= array.Length;
					obj3 = material2;
					obj4++;
					obj3 += 8;
					continue;
				}
				return array;
			}
		}
		throw new NullReferenceException();
	}

	public unsafe Color GetCoopColor(int a_playerId)
	{
		//IL_00ef: Expected native int or pointer, but got VT
		//IL_0075: Expected Obj, but got I4
		//IL_0107: Expected VT, but got Obj
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Expected Obj, but got Unknown
		//IL_00c6: Expected F4, but got I
		//IL_00c1: Expected native int or pointer, but got VT
		int num = a_playerId - 1;
		PlayerColourSO playerColourData = m_playerColourData;
		PlayerColourSO.PlayerColours[] colours = playerColourData.Colours;
		Color color = default;
		if (num < colours.Length)
		{
			PlayerColourSO playerColourData2 = m_playerColourData;
			PlayerColourSO.PlayerColours[] colours2 = playerColourData2.Colours;
			object obj = a_playerId - 1;
			if ((nint)obj < colours2.Length)
			{
				object obj2 = obj * 8;
				object obj3 = obj + obj2;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v58 @ rcx_v3 (PlayerColours[])+28+v95 @ rax_v12*8]");
				((Color*)(nint)color)->r = 0f;
				return color;
			}
			IndexOutOfRangeException ex = new IndexOutOfRangeException();
			return (Color)ex;
		}
		((Color*)(nint)color)->r = ColourUtils.GetRandomColour(num).r;
		return color;
	}

	public unsafe PlayerColourSO.PlayerColours GetCoopColours(int a_playerId)
	{
		//IL_002f: Expected Obj, but got I4
		//IL_0104: Expected native int or pointer, but got VT
		//IL_0075: Expected Obj, but got I4
		//IL_0134: Expected VT, but got Obj
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Expected Obj, but got Unknown
		//IL_00c6: Expected Obj, but got I
		//IL_00c1: Expected native int or pointer, but got VT
		PlayerColourSO playerColourData = m_playerColourData;
		PlayerColourSO.PlayerColours[] colours = playerColourData.Colours;
		object obj = a_playerId - 1;
		PlayerColourSO.PlayerColours playerColours = default;
		if ((nint)obj < colours.Length)
		{
			PlayerColourSO playerColourData2 = m_playerColourData;
			PlayerColourSO.PlayerColours[] colours2 = playerColourData2.Colours;
			object obj2 = a_playerId - 1;
			if ((nint)obj2 < colours2.Length)
			{
				object obj3 = obj2 * 8;
				object obj4 = obj2 + obj3;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ rdx_v2 (PlayerColours[])+20+v90 @ rax_v10*8]");
				System.Runtime.CompilerServices.Unsafe.Write(&((PlayerColourSO.PlayerColours*)(nint)playerColours)->FallbackImage, (Texture2D)0);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ rdx_v2 (PlayerColours[])+30+v90 @ rax_v10*8]");
				_ = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ rdx_v2 (PlayerColours[])+40+v90 @ rax_v10*8]");
				_ = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ rdx_v2 (PlayerColours[])+50+v90 @ rax_v10*8]");
				_ = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v54 @ rdx_v2 (PlayerColours[])+60+v90 @ rax_v10*8]");
				_ = 0;
				return playerColours;
			}
			IndexOutOfRangeException ex = new IndexOutOfRangeException();
			return (PlayerColourSO.PlayerColours)ex;
		}
		System.Runtime.CompilerServices.Unsafe.Write(&((PlayerColourSO.PlayerColours*)(nint)playerColours)->FallbackImage, null);
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		return playerColours;
	}

	public Texture2D GetAvatar(int a_playerId)
	{
		if (a_playerId < 1 || a_playerId > 4)
		{
			return null;
		}
		if (m_players != null)
		{
			if (!m_players.TryGetValue(a_playerId, out var value))
			{
				return GetCoopColours(a_playerId).FallbackImage;
			}
			return GetAvatar(value);
		}
		return (Texture2D)(object)new NullReferenceException();
	}

	public Texture2D GetAvatar(PlayerWrapperBase a_wrapper)
	{
		if ((object)a_wrapper != null && ((UnityEngine.Object)a_wrapper).m_CachedPtr != (IntPtr)0)
		{
			PlayerWrapperIdentityModule identity = a_wrapper.m_identity;
			if (a_wrapper.m_identity != null)
			{
				Texture2D texture2D = identity.<Avatar>k__BackingField;
				if ((object)identity.<Avatar>k__BackingField == null || ((UnityEngine.Object)texture2D).m_CachedPtr == (IntPtr)0)
				{
					return GetCoopColours(a_wrapper.<ActorId>k__BackingField).FallbackImage;
				}
				PlayerWrapperIdentityModule identity2 = a_wrapper.m_identity;
				if (a_wrapper.m_identity != null)
				{
					return identity2.<Avatar>k__BackingField;
				}
			}
			return (Texture2D)(object)new NullReferenceException();
		}
		return null;
	}

	public unsafe LocalizedString GetPlayerName(int a_playerId)
	{
		//IL_0099: Expected VT, but got I4
		//IL_0094: Expected native int or pointer, but got VT
		//IL_009e: Expected native int or pointer, but got VT
		//IL_000e: Expected native int or pointer, but got VT
		//IL_008b: Expected VT, but got Obj
		//IL_0029: Expected Obj, but got VT
		//IL_0078: Expected Ref, but got VT
		LocalizedString localizedString = default;
		System.Runtime.CompilerServices.Unsafe.Write(&((LocalizedString*)(nint)localizedString)->m_uid, (UID)0);
		System.Runtime.CompilerServices.Unsafe.Write(&((LocalizedString*)(nint)localizedString)->m_localizedParameters, null);
		System.Runtime.CompilerServices.Unsafe.Write((void*)(nint)localizedString, new LocalizedString("Common/Value"));
		if (PlayerActorType.Component.Components != null)
		{
			string displayedName = default;
			if (!((ComponentCollection<PlayerActorType.Component>)localizedString).TryGet(a_playerId, out var a_outComponent))
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1829FA8C0");
			}
			else
			{
				displayedName = a_outComponent.DisplayedName;
			}
			((LocalizedString*)localizedString)->SetParameter("VALUE", displayedName);
			return localizedString;
		}
		NullReferenceException ex = new NullReferenceException();
		return (LocalizedString)ex;
	}

	public unsafe string GetPlayerName(int a_playerId, int a_viewingPlayer)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_01e1: Expected Obj, but got I4
		//IL_018a: Expected VT, but got Ref
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Expected Obj, but got Unknown
		//IL_01c5: Expected I4, but got I8
		//IL_013b: Expected VT, but got Ref
		//IL_0144: Expected Ref, but got VT
		//IL_00ef: Expected Obj, but got Ref
		object obj2 = default;
		object obj = (object)(&obj2);
		ComponentCollection<PlayerActorType.Component> componentCollection = (ComponentCollection<PlayerActorType.Component>)(a_playerId - 1);
		_ = 0;
		PlayerColourSO playerColourData = m_playerColourData;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		PlayerColourSO.PlayerColours[] colours = playerColourData.Colours;
		if ((nint)componentCollection < colours.Length)
		{
			PlayerColourSO playerColourData2 = m_playerColourData;
			PlayerColourSO.PlayerColours[] colours2 = playerColourData2.Colours;
			if ((nint)componentCollection >= colours2.Length)
			{
				return (string)(object)new IndexOutOfRangeException();
			}
			object obj3 = componentCollection * 8;
			componentCollection = (ComponentCollection<PlayerActorType.Component>)(object)((object)componentCollection + obj3);
		}
		LocalizedString localizedString;
		if (a_viewingPlayer != a_playerId)
		{
			if (!componentCollection.TryGet(a_playerId, out System.Runtime.CompilerServices.Unsafe.As<object, PlayerActorType.Component>(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 112))))
			{
				localizedString = new LocalizedString("UI/MP/PlayerStrings/PlayerID");
				object obj4 = (object)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 72));
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1829FA8C0");
				string a_value = default;
				localizedString.SetParameter("ID", a_value);
			}
			else
			{
				localizedString = new LocalizedString("UI/MP/PlayerStrings/PlayerName");
				PlayerActorType.Component component = (PlayerActorType.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 112));
				string displayedName = ((PlayerActorType.Component*)component)->DisplayedName;
				localizedString.SetParameter("NAME", displayedName);
			}
		}
		else
		{
			localizedString = new LocalizedString("UI/MP/PlayerStrings/You");
		}
		Color color = (Color)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 128));
		string a_value2 = ColorUtility.ToHtmlStringRGB(color);
		localizedString.SetParameter("COLOUR", a_value2);
		return localizedString.GetTranslation(ELocalPlayerId.None);
	}

	public void LocalPlayerLeft(PlayerInput a_playerInput)
	{
		if (TryGetWrapper(a_playerInput, out var a_wrapper))
		{
			DoRemovePlayer(a_wrapper, a_isQuitting: false);
		}
	}

	public unsafe void TryRemovePlayer(int a_playerId, bool a_ignoreUICheck = false)
	{
		//IL_0089: Expected Obj, but got I4
		//IL_00d3: Expected I, but got Obj
		//IL_00db: Expected Obj, but got Ref
		//IL_0133: Expected I, but got Obj
		//IL_013c: Expected Obj, but got I4
		if (a_playerId == 1 || !LogicSystem.CanInterrupt(a_playerId))
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		PlayerManager playerManager = default;
		if (!playerManager.IsLocalPlayer(a_playerId))
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180012130");
			ServerManager serverManager = default;
			serverManager.KickPlayer(a_playerId);
			return;
		}
		object obj = 0;
		ELocalPlayerId eLocalPlayerId = (ELocalPlayerId)a_playerId;
		if (!a_ignoreUICheck)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
			PlayerManager playerManager2 = default;
			bool flag = playerManager2.TryGetActorIdToLocalWrapper(a_playerId, out var a_wrapper);
			bool flag2 = !flag;
			nint num = unchecked((nint)null);
			obj = (object)(&a_wrapper);
			eLocalPlayerId = (ELocalPlayerId)a_playerId;
			if (!flag2)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BCE0");
				eLocalPlayerId = a_wrapper.<LocalId>k__BackingField;
				UIManager uIManager = default;
				bool flag3 = uIManager.CanPlayerPause(a_wrapper.<LocalId>k__BackingField);
				bool flag4 = !flag3;
				num = unchecked((nint)null);
				obj = 0;
				if (flag4)
				{
					return;
				}
			}
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180728AC0");
		object obj2 = default;
		if ((nint)obj2 != 2)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
			PlayerManager playerManager3 = default;
			playerManager3.RemovePlayer(a_playerId);
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180013030");
		NetworkMessage_DestroyPlayer networkMessage_DestroyPlayer = new NetworkMessage_DestroyPlayer();
		networkMessage_DestroyPlayer.Value = a_playerId;
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180032AF0");
		byte[] a_data = default;
		bool a_replaceIfExist = default;
		int a_playerId2 = default;
		NetworkMessage.SendMessage(1, NetworkMessage.MessageType.DESTROY_PLAYER, a_data, a_preUpdate: false, a_replaceIfExist, a_playerId2);
	}

	public void RemovePlayer(int a_playerId)
	{
		int num = m_players.FindEntry(a_playerId);
		if (num >= 0 && m_players.TryGetValue(a_playerId, out var value))
		{
			DoRemovePlayer(value, a_isQuitting: false);
		}
	}

	private void DoRemovePlayer(PlayerWrapperBase a_wrapper, bool a_isQuitting)
	{
		//IL_047e: Expected Obj, but got I4
		//IL_0498: Expected Obj, but got I4
		//IL_0207: Expected I, but got Obj
		//IL_020f: Expected I, but got Obj
		//IL_021f: Expected Obj, but got I
		//IL_025b: Expected Obj, but got I
		//IL_02b9: Expected Obj, but got I
		//IL_02df: Expected Obj, but got I
		//IL_0305: Expected Obj, but got I
		PlayerWrapper_Local playerWrapper_Local = <LocalPrimaryPlayerWrapper>k__BackingField;
		bool flag = (object)<LocalPrimaryPlayerWrapper>k__BackingField == null;
		bool flag2 = (object)a_wrapper == null;
		object obj = flag2 & flag;
		bool flag3 = obj == null;
		object obj2 = !flag3;
		if (obj2 == null)
		{
			bool flag4;
			if ((object)<LocalPrimaryPlayerWrapper>k__BackingField != null)
			{
				if ((object)a_wrapper != null)
				{
					object obj3 = (object)a_wrapper - (object)<LocalPrimaryPlayerWrapper>k__BackingField;
					flag4 = obj3 == null;
				}
				else
				{
					flag4 = ((UnityEngine.Object)playerWrapper_Local).m_CachedPtr == (IntPtr)0;
				}
			}
			else
			{
				flag4 = ((UnityEngine.Object)a_wrapper).m_CachedPtr == (IntPtr)0;
			}
			if (!flag4)
			{
				if (!a_isQuitting && OnPlayerLeaving != null)
				{
					((Callback<object>)(object)OnPlayerLeaving).Invoke((object)a_wrapper);
				}
				int num = a_wrapper.<ActorId>k__BackingField ^ a_wrapper.<ActorId>k__BackingField;
				int num2 = a_wrapper.<ActorId>k__BackingField & num;
				bool flag5 = num2 < 0;
				bool flag6 = a_wrapper.<ActorId>k__BackingField < 0;
				bool flag7 = a_wrapper.<ActorId>k__BackingField == 0;
				bool flag8 = flag6 == flag5;
				bool flag9 = !flag7;
				int num3 = ((flag9 & flag8) ? 1 : 0);
				if (a_wrapper.<ActorId>k__BackingField > 0)
				{
					if (!a_isQuitting && NetworkState.IsHostMachine)
					{
						bool flag10 = StoredPlayerActorType.TryStorePlayer(a_wrapper.<ActorId>k__BackingField, out var _);
						BootPlayer(a_wrapper.<ActorId>k__BackingField);
					}
					nint num4 = (nint)typeof(PlayerWrapper_Local);
					nint num5 = (nint)a_wrapper;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v411 @ rdx_v14 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
					object obj4 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v417 @ r8_v13 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+130]");
					nint num6 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v411 @ rdx_v14 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
					if (num6 >= 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v417 @ r8_v13 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+C8]");
						object obj5 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v624 @ rax_v36+FFFFFFF8+v623 @ rax_v35*8]");
						if (0 == (nint)typeof(PlayerWrapper_Local))
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v426 @ rax_v37+58]");
							nint num7 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_wrapper @ rdx (Core.Input.Wrapper.PlayerWrapperBase)+DC]");
							bool flag11 = ((Dictionary<ELocalPlayerId, LevelData.Level>)num7).Remove(ELocalPlayerId.Primary);
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v426 @ rax_v37+60]");
							nint num8 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_wrapper @ rdx (Core.Input.Wrapper.PlayerWrapperBase)+DC]");
							bool flag12 = ((Dictionary<System.Int32Enum, object>)num8).Remove((System.Int32Enum)0);
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v426 @ rax_v37+68]");
							nint num9 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_wrapper @ rdx (Core.Input.Wrapper.PlayerWrapperBase)+DC]");
							bool flag13 = ((Dictionary<ELocalPlayerId, bool>)num9).Remove(ELocalPlayerId.Primary);
						}
					}
				}
				ref bool a_isLocal = default;
				ref ELocalPlayerId a_localId = default;
				RemoveWrapper(a_wrapper, a_wrapper.<ActorId>k__BackingField, a_isQuitting, out a_isLocal, out a_localId);
				bool flag14 = num3 == 0;
				int num10 = 0;
				if (!flag14)
				{
					ActorManager instance = SingletonManager<ActorManager>.Instance;
					instance.DestroyActor(a_wrapper.<ActorId>k__BackingField);
					num10 = num3;
				}
				GameObject obj6 = a_wrapper.gameObject;
				UnityEngine.Object.Destroy(obj6, 0f);
				object obj7 = default;
				if (obj7 == null)
				{
					AnalyticsUpdateNumPlayers();
				}
				else
				{
					ELocalPlayerId a_id = default;
					LocalPlayerLeft(a_id);
				}
				if (num10 != 0 && OnPlayerLeft != null)
				{
					OnPlayerLeft.Invoke(a_wrapper.<ActorId>k__BackingField);
				}
				return;
			}
		}
		Log.Error("Stop trying to remove Local Primary Player");
	}

	private void LocalPlayerLeft(ELocalPlayerId a_id)
	{
		if (OnLocalPlayerLeft != null)
		{
			((Callback<System.Int32Enum>)(object)OnLocalPlayerLeft).Invoke((System.Int32Enum)a_id);
		}
		AnalyticsUpdateNumPlayers();
		List<PlayerWrapper_Local> activeLocalActors = ActiveLocalActors;
		if (activeLocalActors._size == 1)
		{
			DisableLocalCoop();
		}
	}

	private void RemoveWrapper(PlayerWrapperBase a_wrapper, int a_playerId, bool a_isQuitting, out bool a_isLocal, out ELocalPlayerId a_localId)
	{
		//IL_0161: Expected Obj, but got I4
		//IL_016a: Expected Obj, but got I4
		//IL_0013: Expected I, but got Obj
		//IL_001b: Expected I, but got Obj
		//IL_002b: Expected Obj, but got I
		//IL_0067: Expected Obj, but got I
		//IL_009d: Expected Obj, but got I4
		//IL_00ad: Expected Obj, but got I
		//IL_00e1: Expected I4, but got Obj
		object obj = 0;
		object obj2 = 0;
		nint num = (nint)typeof(PlayerWrapper_Local);
		nint num2 = (nint)a_wrapper;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v60 @ rdx_v2 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
		object obj3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ r9_v2 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+130]");
		nint num3 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v60 @ rdx_v2 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
		if (num3 >= 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ r9_v2 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+C8]");
			object obj4 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v89 @ rax_v10+FFFFFFF8+v62 @ rax_v4*8]");
			if (0 == (nint)typeof(PlayerWrapper_Local))
			{
				obj = 1;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_wrapper @ rdx (Core.Input.Wrapper.PlayerWrapperBase)+DC]");
				obj2 = 0;
				Dictionary<ELocalPlayerId, PlayerWrapper_Local> localPlayers = m_localPlayers;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [a_wrapper @ rdx (Core.Input.Wrapper.PlayerWrapperBase)+DC]");
				bool flag = ((Dictionary<System.Int32Enum, object>)(object)localPlayers).Remove((System.Int32Enum)0);
				bool flag2 = ((List<System.Int32Enum>)(object)LocalPlayerIds).Remove((System.Int32Enum)obj2);
				bool flag3 = ((List<object>)(object)ActiveLocalActors).Remove((object)a_wrapper);
			}
		}
		a_wrapper.Dispose(a_isQuitting);
		bool flag4 = m_players.Remove(a_playerId);
		bool flag5 = ActiveActorIds.Remove(a_playerId);
		bool flag6 = ((List<object>)(object)m_allWrappers).Remove((object)a_wrapper);
	}

	public unsafe static bool CanRemovePlayer(ELocalPlayerId a_localId, int a_targetId)
	{
		//IL_0329: Expected I4, but got Obj
		//IL_004b: Expected Obj, but got I
		//IL_0082: Expected Obj, but got I
		//IL_00bd: Expected Obj, but got I
		//IL_03c3: Expected Obj, but got I4
		//IL_03dd: Expected Obj, but got I4
		//IL_0147: Expected Obj, but got I4
		//IL_01ff: Expected Obj, but got I4
		//IL_021f: Expected Obj, but got I4
		//IL_0245: Expected Obj, but got I4
		//IL_0429: Expected Obj, but got I4
		//IL_0443: Expected Obj, but got I4
		ELocalPlayerId eLocalPlayerId = default;
		if (eLocalPlayerId != ELocalPlayerId.Primary)
		{
			goto IL_0315;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v52 @ rax_v5+A8]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v52 @ rax_v5+A8]");
				if (!((Dictionary<System.Int32Enum, object>)0).TryGetValue((System.Int32Enum)0, out var value))
				{
					goto IL_0315;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v52 @ rax_v5+A8]");
				if (((Dictionary<ELocalPlayerId, PlayerWrapper_Local>)0).TryGetValue(ELocalPlayerId.Primary, out *(PlayerWrapper_Local*)(&value)))
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v280 @ rax_v10 (System.Boolean)+A0]");
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v280 @ rax_v10 (System.Boolean)+A0]");
						if (((Dictionary<int, PlayerWrapperBase>)0).TryGetValue(a_targetId, out var value2))
						{
							bool flag = (object)value2 == null;
							bool flag2 = value == null;
							object obj2 = flag2 & flag;
							bool flag3 = obj2 == null;
							object obj3 = !flag3;
							if (obj3 == null)
							{
								bool flag4;
								Dictionary<int, PlayerWrapperBase> dictionary;
								if ((object)value2 != null)
								{
									if (value != null)
									{
										object obj4 = value - (object)value2;
										flag4 = obj4 == null;
										dictionary = (Dictionary<int, PlayerWrapperBase>)flag;
									}
									else
									{
										flag4 = ((UnityEngine.Object)value2).m_CachedPtr == (IntPtr)0;
										dictionary = (Dictionary<int, PlayerWrapperBase>)(object)typeof(UnityEngine.Object);
									}
								}
								else
								{
									if (value == null)
									{
										goto IL_031b;
									}
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ stack_20_v4 (System.Object)+10]");
									flag4 = (nint)0 == 0;
									dictionary = (Dictionary<int, PlayerWrapperBase>)(object)typeof(UnityEngine.Object);
								}
								if (!flag4)
								{
									bool flag5 = dictionary.TryGetValue(a_targetId, out value2);
									if (flag5)
									{
										if (((PlayerManager)flag5).IsLocalPlayer(a_targetId))
										{
											goto IL_030f;
										}
										bool flag6 = ((Dictionary<int, PlayerWrapperBase>)flag5).TryGetValue(a_targetId, out *(PlayerWrapperBase*)null);
										if (flag6)
										{
											PlayerWrapperBase hostPlayerWrapper = ((PlayerManager)flag6).HostPlayerWrapper;
											bool flag7 = (object)hostPlayerWrapper == null;
											bool flag8 = value == null;
											object obj5 = flag8 & flag7;
											bool flag9 = obj5 == null;
											object obj6 = !flag9;
											if (obj6 != null)
											{
												goto IL_030f;
											}
											if ((object)hostPlayerWrapper != null)
											{
												if (value != null)
												{
													object obj7 = value - (object)hostPlayerWrapper;
													return obj7 == null;
												}
												return ((UnityEngine.Object)hostPlayerWrapper).m_CachedPtr == (IntPtr)0;
											}
											if (value != null)
											{
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v61 @ stack_20_v4 (System.Object)+10]");
												return (nint)0 == 0;
											}
										}
									}
									goto IL_031b;
								}
							}
						}
						goto IL_0315;
					}
				}
			}
		}
		goto IL_031b;
		IL_031b:
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
		IL_0315:
		return false;
		IL_030f:
		return true;
	}

	public static void BootPlayer(int a_playerId)
	{
		//IL_0089: Expected Obj, but got I4
		LogicSystem.TerminateAll(a_playerId);
		LogicSystem.TerminateAbsolutelyEverything(a_playerId);
		ActionMapModule.Component.OnBootPlayer(a_playerId);
		VehicleSystem.DetachDriver(a_playerId, a_ignorePassengerEjection: false, a_removeVisDefInjection: true);
		ToolInteractorModule.Component.DropTool(a_playerId);
		int parentActor = Actor.GetParentActor(a_playerId);
		if (parentActor != a_playerId)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1806BC4D0");
			if (((ComponentCollection<ActionStageActorType.Component>)a_playerId).TryGet(parentActor, out var a_outComponent) && ActionStageHelper.TryExitPerformer(ref a_outComponent, a_playerId, ActionStagePerformer.EExitReason.TERMINATE))
			{
				bool flag = ActionStageHelper.DetachPerformer(ref a_outComponent, a_playerId);
				a_outComponent.Commit();
			}
		}
	}

	private unsafe void AddPlayerToGame(PlayerWrapperBase a_wrapper)
	{
		//IL_0008: Expected Obj, but got Ref
		//IL_0d3c: Expected Obj, but got I4
		//IL_0d56: Expected Obj, but got I4
		//IL_0d87: Expected I, but got Obj
		//IL_0250: Expected Obj, but got I4
		//IL_0293: Expected Obj, but got I
		//IL_0149: Expected Obj, but got I
		//IL_02a8: Expected Obj, but got I
		//IL_02bd: Expected VT, but got I
		//IL_02cb: Expected VT, but got Ref
		//IL_0322: Expected Obj, but got I
		//IL_0371: Expected VT, but got I4
		//IL_0e46: Expected F4, but got VT
		//IL_0e73: Expected Obj, but got VT
		//IL_0e7b: Expected Obj, but got Ref
		//IL_0192: Expected Obj, but got I4
		//IL_01a3: Expected Obj, but got I4
		//IL_0363: Expected VT, but got I
		//IL_01b9: Expected Obj, but got VT
		//IL_0491: Expected VT, but got I
		//IL_04a6: Expected Obj, but got I
		//IL_03a9: Expected F4, but got VT
		//IL_03d6: Expected Obj, but got VT
		//IL_03de: Expected Obj, but got Ref
		//IL_021f: Expected Obj, but got I
		//IL_022f: Expected Obj, but got I
		//IL_01fa: Expected Obj, but got I
		//IL_020a: Expected Obj, but got I
		//IL_0e96: Expected Obj, but got VT
		//IL_0e9a: Expected Obj, but got VT
		//IL_0f24: Expected I, but got Obj
		//IL_0f84: Expected F4, but got I
		//IL_0fa7: Expected VT, but got I4
		//IL_0fc9: Expected Obj, but got VT
		//IL_0fd1: Expected Obj, but got Ref
		//IL_0779: Expected Obj, but got I
		//IL_04e1: Expected Obj, but got I
		//IL_04ff: Expected Obj, but got I
		//IL_044a: Expected VT, but got I
		//IL_047c: Expected Obj, but got Ref
		//IL_0790: Expected VT, but got Ref
		//IL_07f1: Expected I4, but got Obj
		//IL_07f1: Expected I4, but got I8
		//IL_07fd: Expected I, but got Obj
		//IL_080b: Expected I, but got Obj
		//IL_081b: Expected Obj, but got I
		//IL_052b: Expected VT, but got I
		//IL_0540: Expected Obj, but got I
		//IL_054d: Invalid comparison between VT and I4
		//IL_085f: Expected Obj, but got I
		//IL_088b: Expected Obj, but got I
		//IL_08a4: Expected Obj, but got I
		//IL_0577: Expected Obj, but got I
		//IL_0617: Expected Obj, but got I4
		//IL_061f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0624: Expected Obj, but got Unknown
		//IL_08e8: Expected I, but got Obj
		//IL_0645: Expected Obj, but got VT
		//IL_0649: Expected Obj, but got VT
		//IL_0ef7: Expected I4, but got I8
		//IL_091f: Expected I, but got Obj
		//IL_0675: Expected VT, but got I
		//IL_0683: Expected VT, but got Ref
		//IL_06da: Expected Obj, but got I
		//IL_0988: Expected VT, but got Ref
		//IL_0962: Expected VT, but got I
		//IL_071b: Expected VT, but got I
		//IL_0a10: Expected VT, but got Ref
		//IL_0a19: Expected Ref, but got VT
		//IL_0a3f: Expected VT, but got Ref
		//IL_0a69: Expected Obj, but got I
		//IL_0a95: Expected Obj, but got VT
		//IL_0af7: Expected Obj, but got I
		//IL_0ae3: Expected VT, but got I4
		//IL_0c62: Expected VT, but got Ref
		object obj2 = default;
		object obj = (object)(&obj2);
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		_ = 0;
		if (!NetworkState.IsHostMachine)
		{
			return;
		}
		PlayerWrapperBase hostPlayerWrapper = HostPlayerWrapper;
		bool flag = (object)hostPlayerWrapper == null;
		bool flag2 = (object)a_wrapper == null;
		object obj3 = flag2 & flag;
		bool flag3 = obj3 == null;
		object obj4 = !flag3;
		bool flag5;
		int a_storedId;
		int a_actorId2;
		int num11;
		ComponentCollection<RotationModule.Component> componentCollection;
		Action<Actor> action;
		Vector3 vector4 = default;
		Vector3 vector2;
		if (obj4 == null)
		{
			bool flag4;
			if ((object)hostPlayerWrapper != null)
			{
				if ((object)a_wrapper != null)
				{
					object obj5 = (object)a_wrapper - (object)hostPlayerWrapper;
					flag4 = obj5 == null;
				}
				else
				{
					flag4 = ((UnityEngine.Object)hostPlayerWrapper).m_CachedPtr == (IntPtr)0;
				}
			}
			else
			{
				flag4 = ((UnityEngine.Object)a_wrapper).m_CachedPtr == (IntPtr)0;
			}
			if (!flag4)
			{
				if (a_wrapper.<ActorId>k__BackingField == -1)
				{
					int nextPlayerId = GetNextPlayerId();
					AssignIdToWrapper(a_wrapper, nextPlayerId);
				}
				flag5 = StoredPlayerActorType.TryGetStoredTarget(a_wrapper, out a_storedId);
				nint num = (nint)typeof(Quaternion);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1128 @ rax_v28 (Il2CppClass<UnityEngine.Quaternion>)+B8]");
				nint num2 = 0;
				_ = 0;
				_ = 0;
				bool flag6 = !flag5;
				int a_actorId = (int)(&a_storedId);
				ref PositionModule.Component.LevelPosition reference = default;
				float num10;
				float num9;
				if (!flag6)
				{
					if (LimboComponent.Components == null)
					{
						throw new NullReferenceException();
					}
					bool flag7 = ((ComponentCollection<LimboComponent>)num2).Has(a_storedId);
					a_actorId = a_storedId;
					if (!flag7)
					{
						bool flag8 = ((ComponentCollection<LimboComponent>)(object)typeof(PositionModule)).Has(a_storedId);
						PositionModule.Component component = ((ComponentCollection<PositionModule.Component>)flag8).Get(a_storedId);
						PositionModule.Component component2 = ((ComponentCollection<PositionModule.Component>)flag8).Get(a_storedId);
						RotationModule.Component component3 = ((ComponentCollection<RotationModule.Component>)component2).Get(a_storedId);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+C]");
						object obj7;
						if ((nint)0 == 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+14]");
							object obj6 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+1C]");
							obj7 = 0;
						}
						else
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+20]");
							object obj6 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+28]");
							obj7 = 0;
						}
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1-60]");
						float num3 = 0f + 0.5f;
						float num4 = (float)obj7 + 0.5f;
						nint num5 = (nint)typeof(Vector3);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1410 @ rax_v138 (Il2CppClass<UnityEngine.Vector3>)+B8]");
						nint num6 = 0;
						float num7 = num4;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1384 @ rcx_v96 (Il2CppStaticFields<UnityEngine.Vector3>)+8]");
						float num8 = num7 + 0f;
						num9 = (float)Vector3.zeroVector + num3;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+10]");
						_ = 0;
						_ = 0;
						_ = Vector3.zeroVector;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1-3C]");
						num10 = 0f;
						_ = 0;
						Vector3 vector = (Vector3)0;
						Vector3 vector3 = default;
						vector2 = vector3;
						a_actorId2 = a_storedId;
						num11 = 0;
						componentCollection = (ComponentCollection<RotationModule.Component>)component2;
						action = (Action<Actor>)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference);
						goto IL_0e15;
					}
				}
				ComponentCollection<PositionModule.Component> componentCollection2 = (ComponentCollection<PositionModule.Component>)((ComponentCollection<LimboComponent>)(object)typeof(PositionModule)).Has(a_actorId);
				PositionModule.Component component4 = componentCollection2.Get(1);
				PositionModule.Component component5 = componentCollection2.Get(1);
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1220 @ rax_v113 (Core.Actors.Modules.PositionModule+Component)+88]");
				object obj8 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+10]");
				object obj9 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1-C]");
				vector2 = (Vector3)0;
				PositionModule.Component.LevelPosition levelPosition = (PositionModule.Component.LevelPosition)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 80));
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1-C]");
				_ = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+4]");
				_ = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+14]");
				_ = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+24]");
				_ = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v769 @ rcx_v83+20+v749 @ rax_v115*8]");
				if (!((GridManager.Grid)0).GetRandomPosWithSamePathingIslandInRadius(levelPosition, 0.75f, 2.5f, out reference))
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+14]");
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+24]");
					_ = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+4]");
					Vector3 vector = (Vector3)0;
				}
				else
				{
					Vector3 vector = (Vector3)0;
					vector2 = vector4;
				}
				_ = 0;
				num10 = (float)Quaternion.identityQuaternion;
				num9 = 0.75f;
				float num12 = 2.5f;
				a_actorId2 = 1;
				num11 = 0;
				componentCollection = (ComponentCollection<RotationModule.Component>)levelPosition;
				action = (Action<Actor>)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference);
				if (!flag5)
				{
					LevelData expectedPrimaryLevel = GameModeData.ExpectedPrimaryLevel;
					bool flag9 = !expectedPrimaryLevel.m_hasCustomisation;
					num10 = (float)Quaternion.identityQuaternion;
					num9 = 0.75f;
					num12 = 2.5f;
					a_actorId2 = 1;
					num11 = 0;
					componentCollection = (ComponentCollection<RotationModule.Component>)levelPosition;
					action = (Action<Actor>)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference);
					if (!flag9)
					{
						_ = 1;
						PositionModule.Component.LevelPosition customisationPosition = CustomisationSequenceHelper.GetCustomisationPosition();
						vector2 = customisationPosition.m_position;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1426 @ rax_v120 (Core.Actors.Modules.PositionModule+Component+LevelPosition)+30]");
						_ = 0;
						_ = customisationPosition.<RawWorldPosition>k__BackingField;
						num10 = CustomisationSequenceHelper.GetCustomisationRotation().x;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1426 @ rax_v120 (Core.Actors.Modules.PositionModule+Component+LevelPosition)+10]");
						Vector3 vector = (Vector3)0;
						num9 = 0.75f;
						num12 = 2.5f;
						a_actorId2 = 1;
						num11 = 1;
						componentCollection = null;
						action = (Action<Actor>)System.Runtime.CompilerServices.Unsafe.AsPointer(ref reference);
					}
				}
				goto IL_0e15;
			}
		}
		Exception ex = new Exception("Host player should never be added to game, they should already exist");
		throw ex;
		IL_0e15:
		PositionModule.Component component6 = ((ComponentCollection<PositionModule.Component>)(object)componentCollection).Get(a_actorId2);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v751 @ rax_v31 (Core.Actors.Modules.PositionModule+Component)+88]");
		PositionModule.Component.LevelPosition levelPosition2 = (PositionModule.Component.LevelPosition)0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1-7C]");
		object obj10 = 0;
		if (num11 == 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v751 @ rax_v31 (Core.Actors.Modules.PositionModule+Component)+88]");
			PositionModule.Component component7 = ((ComponentCollection<PositionModule.Component>)0).Get(a_actorId2);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v751 @ rax_v31 (Core.Actors.Modules.PositionModule+Component)+88]");
			PositionModule.Component component8 = ((ComponentCollection<PositionModule.Component>)0).Get(a_actorId2);
			a_actorId2 = (int)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 144));
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1-60]");
			levelPosition2 = (PositionModule.Component.LevelPosition)0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1-60]");
			PositionModule.Component component9 = ((ComponentCollection<PositionModule.Component>)0).Get(a_actorId2);
			if (component9 != (PositionModule.Component)(object)0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+B8]");
				object obj11 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v753 @ rax_v97+6C]");
				if ((nint)0 != 2)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v753 @ rax_v97+6C]");
					if ((nint)0 != 4)
					{
						goto IL_0638;
					}
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v753 @ rax_v97+74]");
				int num13 = (int)((nint)0 & (nint)1);
				bool flag10 = num13 == 0;
				bool flag11 = num13 < 0;
				bool flag12 = !flag11;
				object obj12 = !flag10;
				object obj13 = flag12 & obj12;
				if (obj13 == null)
				{
					goto IL_0638;
				}
			}
		}
		goto IL_0e89;
		IL_0e89:
		AssetManager assetManager = (AssetManager)((ComponentCollection<PositionModule.Component>)levelPosition2).Get(a_actorId2);
		PlayerActorType firstAssetOfType = assetManager.GetFirstAssetOfType<PlayerActorType>();
		PlayerActorType firstAssetOfType2 = ((AssetManager)0).GetFirstAssetOfType<PlayerActorType>();
		PositionModule.Component.LevelPosition a_position = (PositionModule.Component.LevelPosition)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 80));
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1-78]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1-68]");
		_ = 0;
		string a_id = default;
		int a_specificId = default;
		bool a_sampleY = default;
		Actor actor = ((ActorManager)(object)firstAssetOfType2).CreateActorWithPosition((ActorType)firstAssetOfType, a_position, -1, action, a_id, a_specificId, a_sampleY, false, (byte)(int)"" != 0, a_wrapper.<ActorId>k__BackingField);
		nint num14 = (nint)a_wrapper;
		nint num15 = (nint)typeof(PlayerWrapper_Local);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1542 @ rax_v40 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
		ActorType actorType = (ActorType)0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v693 @ r8_v10 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+130]");
		nint num16 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1542 @ rax_v40 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
		bool flag13 = num16 < 0;
		ActorType actorType2 = firstAssetOfType;
		bool flag15;
		ActorType actorType3;
		if (!flag13)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v693 @ r8_v10 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+C8]");
			object obj14 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1567 @ rcx_v70+FFFFFFF8+v1543 @ rcx_v30 (Core.Actors.ActorType)*8]");
			bool flag14 = 0 == (nint)typeof(PlayerWrapper_Local);
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1542 @ rax_v40 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
			actorType2 = (ActorType)0;
			flag15 = true;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1542 @ rax_v40 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
			actorType3 = (ActorType)0;
			if (flag14)
			{
				goto IL_0e9f;
			}
		}
		flag15 = false;
		actorType3 = actorType2;
		goto IL_0e9f;
		IL_0e9f:
		bool flag16 = !flag15;
		PlayerWrapperBase playerWrapperBase = null;
		if (!flag16)
		{
			playerWrapperBase = a_wrapper;
		}
		nint num17 = (nint)typeof(UnityEngine.Object);
		bool flag18;
		if ((object)playerWrapperBase != null)
		{
			bool flag17 = ((UnityEngine.Object)playerWrapperBase).m_CachedPtr == (IntPtr)0;
			flag18 = !flag17;
			num17 = (nint)typeof(UnityEngine.Object);
		}
		else
		{
			flag18 = false;
		}
		bool flag19 = !flag18;
		int num18 = -1;
		if (!flag19)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BD40");
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v719 @ rdi_v10 (Core.Input.Wrapper.PlayerWrapperBase)+DC]");
			nint num19 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1-7C]");
			GridManager gridManager = default;
			gridManager.SetActiveLevel((ELocalPlayerId)num19, (LevelData.Level)0);
			num18 = 0;
		}
		Quaternion a_rotation = (Quaternion)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 96));
		RotationModule.Component.SetRotation(actor.m_id, a_rotation);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1807BB880");
		ComponentCollection<ActionMapModule.Component> componentCollection3 = default;
		ActionMapModule.Component component10 = componentCollection3.Get(a_wrapper.<ActorId>k__BackingField);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1-10]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+10]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+20]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+30]");
		_ = 0;
		ActionMapModule.Component component11 = (ActionMapModule.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.AddByteOffset(ref obj2, 64));
		((ActionMapModule.Component*)component11)->ResumePendingAction();
		ActionMapModule.Component component12 = ((ComponentCollection<ActionMapModule.Component>)null).Get(a_wrapper.<ActorId>k__BackingField);
		ActionMapModule.Component a_comp = (ActionMapModule.Component)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 16));
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+40]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+60]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+50]");
		obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+80]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+70]");
		_ = 0;
		((ComponentCollection<ActionMapModule.Component>)component12).Commit(a_comp);
		bool flag20 = !flag5;
		bool a_triggerChangeEvent = true;
		if (!flag20)
		{
			bool flag21 = StoredPlayerActorType.TryLoadPlayer(a_storedId, actor.m_id);
			a_triggerChangeEvent = false;
			a_comp = (ActionMapModule.Component)actor.m_id;
		}
		((ComponentCollection<ActionMapModule.Component>)0).Commit(a_comp, a_triggerChangeEvent);
		bool a_isNewPlayer = (byte)((flag5 ? 1u : 0u) ^ 1u) != 0;
		GameDataManager gameDataManager = default;
		gameDataManager.InitPlayerGameData(actor.m_id, a_isNewPlayer);
		if (!flag18)
		{
			a_wrapper.PostInitInternal();
			if (a_wrapper.OnPlayerResolved != null)
			{
				a_wrapper.OnPlayerResolved.Invoke();
			}
		}
		else
		{
			TriggerLocalPlayerJoined((PlayerWrapper_Local)playerWrapperBase);
		}
		if (OnPlayerJoined != null)
		{
			OnPlayerJoined.Invoke(a_wrapper.<ActorId>k__BackingField);
		}
		if (OnPlayerInfoUpdated != null)
		{
			OnPlayerInfoUpdated.Invoke(a_wrapper.<ActorId>k__BackingField);
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+188]");
		if ((nint)0 == 0)
		{
			GlobalVars_Logic globalVars_Logic = GlobalVars.Get<GlobalVars_Logic>();
			_ = 0;
			_ = 0;
			LogicComponent logicComponent = new LogicComponent(0, actor.m_id, actor.m_id, (LogicGroup.VariableGroup)(object)action);
			LogicComponent a_logicComponent = (LogicComponent)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 80));
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1-78]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1-68]");
			_ = 0;
			int num20 = LogicSystem.Execute(actor.m_id, actor.m_id, a_logicComponent);
		}
		else
		{
			CustomisationSequenceHelper.OpenMenu(actor.m_id);
		}
		return;
		IL_0638:
		ComponentCollection<PositionModule.Component> componentCollection4 = (ComponentCollection<PositionModule.Component>)((ComponentCollection<PositionModule.Component>)levelPosition2).Get(a_actorId2);
		PositionModule.Component component13 = componentCollection4.Get(1);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1-C]");
		vector2 = (Vector3)0;
		levelPosition2 = (PositionModule.Component.LevelPosition)System.Runtime.CompilerServices.Unsafe.AsPointer(ref System.Runtime.CompilerServices.Unsafe.SubtractByteOffset(ref obj2, 80));
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1-C]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+4]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+14]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+24]");
		_ = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v730 @ rdx_v11 (Core.Actors.Modules.PositionModule+Component+LevelPosition)+20+v752 @ rax_v32*8]");
		if (!((GridManager.Grid)0).GetRandomPosWithSamePathingIslandInRadius(levelPosition2, 0.75f, 2.5f, out *(PositionModule.Component.LevelPosition*)action))
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+14]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+24]");
			_ = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v8 @ rbp_v1+4]");
			Vector3 vector = (Vector3)0;
			float num9 = 0.75f;
			float num12 = 2.5f;
			a_actorId2 = 1;
		}
		else
		{
			float num9 = 0.75f;
			float num12 = 2.5f;
			vector2 = vector4;
			a_actorId2 = 1;
		}
		goto IL_0e89;
	}

	public unsafe static PositionModule.Component.LevelPosition GetSafePlayerSpawnPosition()
	{
		//IL_00e7: Expected VT, but got I4
		//IL_00e2: Expected native int or pointer, but got VT
		//IL_00fb: Expected VT, but got I4
		//IL_00f6: Expected native int or pointer, but got VT
		//IL_004a: Expected Obj, but got I
		//IL_0119: Expected VT, but got Obj
		//IL_0099: Expected VT, but got Ref
		//IL_0099: Expected Obj, but got I
		//IL_00b8: Expected native int or pointer, but got VT
		//IL_00ca: Expected native int or pointer, but got VT
		PositionModule.Component.LevelPosition levelPosition = default;
		((PositionModule.Component.LevelPosition*)(nint)levelPosition)->m_position = (Vector3)0;
		_ = 0;
		((PositionModule.Component.LevelPosition*)(nint)levelPosition)-><RawWorldPosition>k__BackingField = (Vector3)0;
		_ = 0;
		PositionModule.Component component = PositionModule.Component.Components.Get(1);
		PositionModule.Component component2 = PositionModule.Component.Components.Get(1);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v163 @ rax_v13 (Core.Actors.Modules.PositionModule+Component)+88]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ rcx_v9+18]");
		object obj2 = default;
		if ((nint)obj2 < 0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v117 @ rcx_v9+20+v282 @ stack_-68*8]");
			object obj3 = default;
			ref PositionModule.Component.LevelPosition a_posOut = default;
			if (!((GridManager.Grid)0).GetRandomPosWithSamePathingIslandInRadius((PositionModule.Component.LevelPosition)(&obj3), 0.75f, 2.5f, out a_posOut))
			{
				Vector3 position = default;
				((PositionModule.Component.LevelPosition*)(nint)levelPosition)->m_position = position;
				Vector3 vector = default;
				((PositionModule.Component.LevelPosition*)(nint)levelPosition)-><RawWorldPosition>k__BackingField = vector;
			}
			return levelPosition;
		}
		IndexOutOfRangeException ex = new IndexOutOfRangeException();
		return (PositionModule.Component.LevelPosition)ex;
	}

	public void ToggleQuickCoop()
	{
		if (!m_quickCoopEnabled)
		{
			m_enableQuickCoopOnStart = true;
			Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 14 Invalid \"Jump target not found in method: 0x180916750\"");
		}
		m_enableQuickCoopOnStart = false;
		TryDisableQuickCoop(a_resetBindings: true);
	}

	private void EnableQuickCoop()
	{
		if (m_quickCoopEnabled)
		{
			return;
		}
		PlayerWrapper_Local playerWrapper_Local = <LocalPrimaryPlayerWrapper>k__BackingField;
		m_quickCoopEnabled = true;
		if ((object)<LocalPrimaryPlayerWrapper>k__BackingField != null && ((UnityEngine.Object)playerWrapper_Local).m_CachedPtr != (IntPtr)0)
		{
			PlayerInput playerInput = playerWrapper_Local.<PlayerInput>k__BackingField;
			if (!playerInput.m_NeverAutoSwitchControlSchemes)
			{
				bool flag = !playerInput.m_Enabled;
				playerInput.m_NeverAutoSwitchControlSchemes = true;
				if (!flag && playerInput.m_OnUnpairedDeviceUsedHooked)
				{
					playerInput.StopListeningForUnpairedDeviceActivity();
				}
			}
			List<PlayerWrapper_Local> activeLocalActors = ActiveLocalActors;
			if (activeLocalActors._size == 1)
			{
				UnbindAllDevices();
			}
			int listenForUnpairedDeviceActivity = InputUser.listenForUnpairedDeviceActivity;
			int listenForUnpairedDeviceActivity2 = listenForUnpairedDeviceActivity + 1;
			InputUser.listenForUnpairedDeviceActivity = listenForUnpairedDeviceActivity2;
			Action<InputControl, InputEventPtr> value = new Action<object, InputEventPtr>(EVENT_OnUnpairedDeviceUsed);
			InputUser.onUnpairedDeviceUsed += value;
			return;
		}
		Exception ex = new Exception("Unable to find primary player");
		throw ex;
	}

	private void TryDisableQuickCoop(bool a_resetBindings = false)
	{
		//IL_0028: Expected I, but got Obj
		if (!m_quickCoopEnabled)
		{
			return;
		}
		m_quickCoopEnabled = false;
		nint num = (nint)typeof(InputUser);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v184 @ rax_v6 (Il2CppClass<UnityEngine.InputSystem.Users.InputUser>)+B8]");
		nint num2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v186 @ rcx_v6 (Il2CppStaticFields<UnityEngine.InputSystem.Users.InputUser>)+174]");
		int listenForUnpairedDeviceActivity = (int)(-1);
		InputUser.listenForUnpairedDeviceActivity = listenForUnpairedDeviceActivity;
		Action<InputControl, InputEventPtr> value = new Action<object, InputEventPtr>(EVENT_OnUnpairedDeviceUsed);
		InputUser.onUnpairedDeviceUsed -= value;
		if (a_resetBindings)
		{
			List<PlayerWrapper_Local> activeLocalActors = ActiveLocalActors;
			if (activeLocalActors._size == 1)
			{
				DisableLocalCoop();
			}
		}
	}

	private void EVENT_OnUnpairedDeviceUsed(InputControl a_control, InputEventPtr a_arg2)
	{
		//IL_0049: Expected Obj, but got I
		//IL_005e: Expected Obj, but got I
		//IL_0099: Expected I, but got Obj
		//IL_00a9: Expected Obj, but got I
		//IL_00e5: Expected Obj, but got I
		//IL_0174: Expected I, but got Obj
		//IL_017c: Expected I, but got Obj
		//IL_018c: Expected Obj, but got I
		//IL_01c8: Expected Obj, but got I
		//IL_0232: Expected I, but got Obj
		//IL_023a: Expected I, but got Obj
		//IL_024a: Expected Obj, but got I
		//IL_0286: Expected Obj, but got I
		//IL_035a: Expected VT, but got I4
		List<PlayerWrapper_Local> activeLocalActors = ActiveLocalActors;
		if (activeLocalActors._size >= 4)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BAD0");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v80 @ rax_v6+90]");
		object obj = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v86 @ rcx_v4+40]");
		object obj2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v86 @ rcx_v4+40]");
		if ((nint)0 == 0)
		{
			return;
		}
		object obj3 = obj2;
		nint num = (nint)typeof(GameState_Run);
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v69 @ rdx_v3 (Il2CppClass<Core.States.GameState_Run>)+130]");
		object obj4 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ r8_v3+130]");
		nint num2 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v69 @ rdx_v3 (Il2CppClass<Core.States.GameState_Run>)+130]");
		if (num2 < 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v73 @ r8_v3+C8]");
		object obj5 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v204 @ rax_v9+FFFFFFF8+v203 @ rax_v8*8]");
		if (0 != (nint)typeof(GameState_Run))
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C160");
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v81 @ rax_v10+60]");
		if ((nint)0 != 2 || a_control == null)
		{
			return;
		}
		nint num3 = (nint)typeof(ButtonControl);
		nint num4 = (nint)a_control;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v194 @ rdx_v4 (Il2CppClass<UnityEngine.InputSystem.Controls.ButtonControl>)+130]");
		object obj6 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v198 @ r8_v4 (Il2CppClass<UnityEngine.InputSystem.InputControl>)+130]");
		nint num5 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v194 @ rdx_v4 (Il2CppClass<UnityEngine.InputSystem.Controls.ButtonControl>)+130]");
		if (num5 < 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v198 @ r8_v4 (Il2CppClass<UnityEngine.InputSystem.InputControl>)+C8]");
		object obj7 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v206 @ rax_v12+FFFFFFF8+v205 @ rax_v11*8]");
		if (0 != (nint)typeof(ButtonControl))
		{
			return;
		}
		InputDevice device = a_control.m_Device;
		if (a_control.m_Device == null)
		{
			return;
		}
		nint num6 = (nint)typeof(Gamepad);
		nint num7 = (nint)device;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v195 @ rdx_v5 (Il2CppClass<UnityEngine.InputSystem.Gamepad>)+130]");
		object obj8 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ r8_v5 (Il2CppClass<UnityEngine.InputSystem.InputDevice>)+130]");
		nint num8 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v195 @ rdx_v5 (Il2CppClass<UnityEngine.InputSystem.Gamepad>)+130]");
		if (num8 < 0)
		{
			return;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v74 @ r8_v5 (Il2CppClass<UnityEngine.InputSystem.InputDevice>)+C8]");
		object obj9 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v208 @ rax_v14+FFFFFFF8+v207 @ rax_v13*8]");
		if (0 != (nint)typeof(Gamepad))
		{
			return;
		}
		PlayerInput playerInput = PlayerInput.FindFirstPairedToDevice(a_control.m_Device);
		if ((object)playerInput == null || ((UnityEngine.Object)playerInput).m_CachedPtr == (IntPtr)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1807BB880");
			if (((ComponentCollection<ActionMapModule.Component>)(object)typeof(ActionMapModule)).TryGet(1, out ActionMapModule.Component _))
			{
				ActionMapModule.Component component = (ActionMapModule.Component)0;
			}
		}
	}

	private void EnableLocalCoop()
	{
		PlayerWrapper_Local playerWrapper_Local = <LocalPrimaryPlayerWrapper>k__BackingField;
		if ((object)<LocalPrimaryPlayerWrapper>k__BackingField != null && ((UnityEngine.Object)playerWrapper_Local).m_CachedPtr != (IntPtr)0)
		{
			PlayerInput playerInput = playerWrapper_Local.<PlayerInput>k__BackingField;
			if (!playerInput.m_NeverAutoSwitchControlSchemes)
			{
				bool flag = !playerInput.m_Enabled;
				playerInput.m_NeverAutoSwitchControlSchemes = true;
				if (!flag && playerInput.m_OnUnpairedDeviceUsedHooked)
				{
					playerInput.StopListeningForUnpairedDeviceActivity();
				}
			}
			UnbindAllDevices();
			return;
		}
		Exception ex = new Exception("Unable to find primary player");
		throw ex;
	}

	private void DisableLocalCoop()
	{
		List<PlayerWrapper_Local> activeLocalActors = ActiveLocalActors;
		if (activeLocalActors._size == 1)
		{
			if (m_quickCoopEnabled)
			{
				return;
			}
			PlayerWrapper_Local playerWrapper_Local = <LocalPrimaryPlayerWrapper>k__BackingField;
			PlayerInput playerInput = playerWrapper_Local.<PlayerInput>k__BackingField;
			if (playerInput.m_NeverAutoSwitchControlSchemes)
			{
				bool flag = !playerInput.m_Enabled;
				playerInput.m_NeverAutoSwitchControlSchemes = false;
				if (!flag && !playerInput.m_OnUnpairedDeviceUsedHooked)
				{
					playerInput.StartListeningForUnpairedDeviceActivity();
				}
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Invalid instruction: 122 Invalid \"Jump target not found in method: 0x1809171B0\"");
			return;
		}
		Exception ex = new Exception("Can't disable coop while there is more than one player");
		ex..ctor("Can't disable coop while there is more than one player");
		throw ex;
	}

	public void BeginWaitForInput()
	{
		PlayerWrapper_Local playerWrapper_Local = <LocalPrimaryPlayerWrapper>k__BackingField;
		if ((object)<LocalPrimaryPlayerWrapper>k__BackingField != null && ((UnityEngine.Object)playerWrapper_Local).m_CachedPtr != (IntPtr)0)
		{
			PlayerInput playerInput = playerWrapper_Local.<PlayerInput>k__BackingField;
			if (!playerInput.m_NeverAutoSwitchControlSchemes)
			{
				bool flag = !playerInput.m_Enabled;
				playerInput.m_NeverAutoSwitchControlSchemes = true;
				if (!flag && playerInput.m_OnUnpairedDeviceUsedHooked)
				{
					playerInput.StopListeningForUnpairedDeviceActivity();
				}
			}
			UnbindAllDevices();
			return;
		}
		Exception ex = new Exception("Unable to find primary player");
		throw ex;
	}

	public void EndWaitForInput()
	{
		List<PlayerWrapper_Local> activeLocalActors = ActiveLocalActors;
		if (activeLocalActors._size == 1)
		{
			DisableLocalCoop();
		}
	}

	private unsafe void UnbindAllDevices()
	{
		//IL_0013: Expected Obj, but got Ref
		//IL_002b: Expected I, but got Obj
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Expected Obj, but got Unknown
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Expected Obj, but got Unknown
		//IL_00af: Expected Obj, but got I
		//IL_00c5: Expected Obj, but got I
		//IL_00d2: Invalid comparison between VT and I4
		//IL_014c: Expected Obj, but got VT
		//IL_015e: Invalid comparison between Obj and VT
		//IL_0200: Expected I, but got Obj
		//IL_020e: Expected I, but got Obj
		//IL_0293: Expected I, but got Obj
		//IL_0360: Expected Obj, but got I
		//IL_0365: Expected I, but got Obj
		//IL_025b: Expected Obj, but got I
		//IL_02df: Expected Obj, but got I
		object obj = default;
		ReadOnlyArray<InputDevice> devices = ((UnityEngine.InputSystem.InputManager)(&obj)).devices;
		Cpp2ILHelpers.NoteDecompilerIssue("Not implemented instruction: \"psrldq xmm0,8\"");
		nint num = unchecked((nint)null);
		InputDevice inputDevice = (InputDevice)(devices - 1);
		InputDevice inputDevice2 = inputDevice;
		InputDevice inputDevice3 = default;
		object obj4 = default;
		InputUser inputUser2 = default;
		while (true)
		{
			object obj2 = (object)inputDevice2 - (object)inputDevice3;
			bool flag = obj2 == null;
			bool flag2 = System.Runtime.CompilerServices.Unsafe.As<InputDevice, UIntPtr>(ref inputDevice2) >= System.Runtime.CompilerServices.Unsafe.As<InputDevice, UIntPtr>(ref inputDevice3);
			InputDevice inputDevice4 = inputDevice2;
			if (!flag2)
			{
				inputDevice4 = (InputDevice)(inputDevice2 + 1);
				object obj3 = (object)inputDevice4 - (object)inputDevice3;
				flag = obj3 == null;
				inputDevice2 = inputDevice4;
			}
			if (flag)
			{
				return;
			}
			if (obj4 != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v125 @ stack_-38_v3+20+v241 @ rax_v16 (UnityEngine.InputSystem.InputDevice)*8]");
				InputDevice inputDevice5 = (InputDevice)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v125 @ stack_-38_v3+20+v241 @ rax_v16 (UnityEngine.InputSystem.InputDevice)*8]");
				InputUser? inputUser = InputUser.FindUserPairedToDevice((InputDevice)0);
				if ((InputUser)inputUser == (InputUser)(object)0)
				{
					continue;
				}
				PlayerWrapper_Local playerWrapper_Local = <LocalPrimaryPlayerWrapper>k__BackingField;
				if ((object)<LocalPrimaryPlayerWrapper>k__BackingField != null)
				{
					PlayerInput playerInput = playerWrapper_Local.<PlayerInput>k__BackingField;
					if ((object)playerWrapper_Local.<PlayerInput>k__BackingField != null)
					{
						object obj5 = (Nullable)inputUser >> 32;
						if (obj5 != (object)playerInput.m_InputUser)
						{
							continue;
						}
						PlayerWrapper_Local playerWrapper_Local2 = <LocalPrimaryPlayerWrapper>k__BackingField;
						bool flag3 = (object)<LocalPrimaryPlayerWrapper>k__BackingField == null;
						InputDevice typeFromHandle = (InputDevice)(object)typeof(InputUser);
						if (!flag3)
						{
							if (playerWrapper_Local2.<ActiveControllerType>k__BackingField == InputManager.EControlType.MKB)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v125 @ stack_-38_v3+20+v241 @ rax_v16 (UnityEngine.InputSystem.InputDevice)*8]");
								if ((nint)0 != 0)
								{
									num = (nint)inputDevice5;
									nint num2 = (nint)typeof(Mouse);
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v351 @ rdx_v13 (Il2CppClass<UnityEngine.InputSystem.Mouse>)+130]");
									nint num3 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v349 @ r8_v10 (Il2CppClass<UnityEngine.InputSystem.InputDevice>)+130]");
									nint num4 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v351 @ rdx_v13 (Il2CppClass<UnityEngine.InputSystem.Mouse>)+130]");
									if (num4 >= 0)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v349 @ r8_v10 (Il2CppClass<UnityEngine.InputSystem.InputDevice>)+C8]");
										object obj6 = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v358 @ rax_v47+FFFFFFF8+v686 @ rax_v41 (Il2CppClass<UnityEngine.InputSystem.Users.InputUser>)*8]");
										if (0 == (nint)typeof(Mouse))
										{
											continue;
										}
									}
									nint num5 = (nint)typeof(Keyboard);
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v352 @ rdx_v14 (Il2CppClass<UnityEngine.InputSystem.Keyboard>)+130]");
									nint num6 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v349 @ r8_v10 (Il2CppClass<UnityEngine.InputSystem.InputDevice>)+130]");
									nint num7 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v352 @ rdx_v14 (Il2CppClass<UnityEngine.InputSystem.Keyboard>)+130]");
									if (num7 >= 0)
									{
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v349 @ r8_v10 (Il2CppClass<UnityEngine.InputSystem.InputDevice>)+C8]");
										object obj7 = 0;
										Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v359 @ rax_v46+FFFFFFF8+v711 @ rax_v43 (Il2CppClass<UnityEngine.InputSystem.Users.InputUser>)*8]");
										if (0 == (nint)typeof(Keyboard))
										{
											continue;
										}
									}
									playerWrapper_Local2 = <LocalPrimaryPlayerWrapper>k__BackingField;
								}
							}
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v125 @ stack_-38_v3+20+v241 @ rax_v16 (UnityEngine.InputSystem.InputDevice)*8]");
							if (0 != (nint)playerWrapper_Local2.<LastDevice>k__BackingField)
							{
								PlayerWrapper_Local playerWrapper_Local3 = <LocalPrimaryPlayerWrapper>k__BackingField;
								if ((object)playerWrapper_Local3.<PlayerInput>k__BackingField == null)
								{
									break;
								}
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v125 @ stack_-38_v3+20+v241 @ rax_v16 (UnityEngine.InputSystem.InputDevice)*8]");
								inputUser2.UnpairDevice((InputDevice)0);
								num = unchecked((nint)null);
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
		}
		throw new NullReferenceException();
	}

	private void AssignIdToWrapper(PlayerWrapperBase a_wrapper, int a_id)
	{
		//IL_0028: Expected I, but got Obj
		//IL_00dc: Expected I, but got Obj
		//IL_018e: Expected Obj, but got I
		//IL_03bb: Expected I, but got Obj
		//IL_03c3: Expected I, but got Obj
		//IL_03d3: Expected Obj, but got I
		//IL_01e2: Expected Obj, but got I
		//IL_026b: Expected I, but got Obj
		//IL_0308: Expected I, but got Obj
		bool flag = (object)a_wrapper == null;
		nint num = a_id;
		if (!flag)
		{
			a_wrapper.SetPlayerId(a_id);
			bool flag2 = m_players == null;
			num = unchecked((nint)null);
			if (!flag2)
			{
				int num2 = m_players.FindEntry(a_id);
				bool flag3 = num2 >= 0;
				num = 0;
				if (flag3)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_value_box\"");
					object arg = default;
					string message = $"Already a wrapper assigned with id {arg}";
					Exception ex = new Exception(message);
					throw ex;
				}
				bool flag4 = m_players == null;
				num = 0;
				if (!flag4)
				{
					bool flag5 = ((Dictionary<int, object>)(object)m_players).TryInsert(a_id, (object)a_wrapper, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
					List<int> activeActorIds = ActiveActorIds;
					bool flag6 = ActiveActorIds == null;
					nint num3 = 1;
					num = (nint)a_wrapper;
					if (!flag6)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ rcx_v16 (System.Collections.Generic.List`1<System.Int32>)+1C]");
						_ = (nint)0 + (nint)1;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ rcx_v16 (System.Collections.Generic.List`1<System.Int32>)+10]");
						num = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ rcx_v16 (System.Collections.Generic.List`1<System.Int32>)+10]");
						bool flag7 = (nint)0 == 0;
						num3 = 0;
						if (!flag7)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ rcx_v16 (System.Collections.Generic.List`1<System.Int32>)+18]");
							nint num4 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v209 @ r8_v2 (Il2CppMethodInfo)+18]");
							if (num4 >= 0)
							{
								ActiveActorIds.AddWithResize(a_id);
							}
							else
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ rcx_v16 (System.Collections.Generic.List`1<System.Int32>)+18]");
								object obj = (nint)0 + (nint)1;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v79 @ rcx_v16 (System.Collections.Generic.List`1<System.Int32>)+18]");
								nint num5 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v209 @ r8_v2 (Il2CppMethodInfo)+18]");
								bool flag8 = num5 >= 0;
								num3 = 0;
								if (flag8)
								{
									throw new IndexOutOfRangeException();
								}
							}
							nint num6 = (nint)typeof(PlayerWrapper_Local);
							num = (nint)a_wrapper;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v64 @ rdx_v16 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
							object obj2 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v209 @ r8_v2 (Il2CppMethodInfo)+130]");
							nint num7 = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v64 @ rdx_v16 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
							if (num7 >= 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v209 @ r8_v2 (Il2CppMethodInfo)+C8]");
								object obj3 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v75 @ rax_v26+FFFFFFF8+v281 @ rax_v22*8]");
								if (0 == (nint)typeof(PlayerWrapper_Local))
								{
									List<object> activeLocalActors = (List<object>)(object)ActiveLocalActors;
									bool flag9 = ActiveLocalActors == null;
									num3 = 0;
									if (!flag9)
									{
										int version = activeLocalActors._version + 1;
										activeLocalActors._version = version;
										num3 = (nint)activeLocalActors._items;
										bool flag10 = activeLocalActors._items == null;
										num = 0;
										if (!flag10)
										{
											int size = activeLocalActors._size;
											Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v207 @ r9_v2 (Il2CppMethodInfo)+18]");
											if ((nint)size >= (nint)0)
											{
												((List<object>)(object)ActiveLocalActors).AddWithResize((object)a_wrapper);
												num = 0;
											}
											else
											{
												int size2 = activeLocalActors._size + 1;
												activeLocalActors._size = size2;
												Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1800022F0");
												num = (nint)a_wrapper;
											}
											goto IL_030d;
										}
									}
									goto IL_033d;
								}
							}
							goto IL_030d;
						}
					}
				}
			}
		}
		goto IL_033d;
		IL_030d:
		if (a_id == 1)
		{
			HostPlayerWrapper = a_wrapper;
		}
		return;
		IL_033d:
		throw new NullReferenceException();
	}

	private unsafe ELocalPlayerId GetNextLocalId()
	{
		//IL_0013: Expected I, but got Obj
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Expected Obj, but got Unknown
		//IL_007b: Expected Obj, but got I
		//IL_00c4: Expected Obj, but got Ref
		//IL_01e3: Expected Obj, but got I
		//IL_01f6: Expected Obj, but got Ref
		nint num = (nint)typeof(ELocalPlayerId);
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180513790");
		object obj2 = default;
		object obj = obj2 + 32;
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_reflection_get_type_object\"");
		IntPtr intPtr = default;
		num = intPtr;
		if (num != 0)
		{
			object obj3 = num;
			Cpp2ILHelpers.NoteDecompilerIssue("Indirect call: [v151 @ rdx_v14+8D8] (should have been resolved before IL gen)");
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @181F73780");
			Array array = default;
			bool flag = array == null;
			System.Int32Enum int32Enum = (System.Int32Enum)1;
			object obj4 = default;
			Array array2 = (Array)(&obj4);
			if (!flag)
			{
				Dictionary<ELocalPlayerId, PlayerWrapper_Local> dictionary = default;
				while (true)
				{
					int length = array.Length;
					if ((int)int32Enum >= length)
					{
						break;
					}
					int num2 = ((Dictionary<System.Int32Enum, object>)(object)m_localPlayers).FindEntry(int32Enum);
					if (num2 >> 31 != 0)
					{
						int num3 = dictionary.FindEntry((ELocalPlayerId)int32Enum);
					}
					int32Enum++;
				}
				if (dictionary != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v230 @ stack_20_v10 (System.Collections.Generic.Dictionary`2<Core.Input.Wrapper.ELocalPlayerId, Core.Input.Wrapper.PlayerWrapper_Local>)+18]");
					if ((nint)0 <= (nint)0)
					{
						Exception ex = new Exception("No more player ids available");
						throw ex;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v230 @ stack_20_v10 (System.Collections.Generic.Dictionary`2<Core.Input.Wrapper.ELocalPlayerId, Core.Input.Wrapper.PlayerWrapper_Local>)+18]");
					if ((nint)0 > (nint)0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v230 @ stack_20_v10 (System.Collections.Generic.Dictionary`2<Core.Input.Wrapper.ELocalPlayerId, Core.Input.Wrapper.PlayerWrapper_Local>)+10]");
						object obj5 = 0;
						object obj6 = default;
						int num4 = ((Dictionary<ELocalPlayerId, PlayerWrapper_Local>)(&obj6)).FindEntry(ELocalPlayerId.Primary);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v555 @ rbx_v16+20]");
						return ELocalPlayerId.Primary;
					}
					System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
					array2 = null;
				}
				throw new NullReferenceException();
			}
			throw new NullReferenceException();
		}
		ArgumentNullException ex2 = new ArgumentNullException("enumType");
		throw ex2;
	}

	public int GetNextPlayerId()
	{
		//IL_0028: Expected Obj, but got I
		//IL_0081: Expected Obj, but got I
		//IL_0404: Expected I4, but got Obj
		//IL_03d9: Expected Obj, but got I4
		//IL_0152: Expected Obj, but got I
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Expected Obj, but got Unknown
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Expected Obj, but got Unknown
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Expected Obj, but got Unknown
		//IL_01d8: Expected Obj, but got I
		//IL_0312: Expected Obj, but got I
		//IL_0244: Expected Obj, but got I
		//IL_029f: Expected Obj, but got I
		//IL_029f: Expected Obj, but got I
		//IL_02b0: Expected Obj, but got I
		List<int> list = new List<int>();
		int num = 2;
		object obj4 = default;
		object obj5 = default;
		object obj7 = default;
		int num4 = default;
		int length = default;
		while (true)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v3 (System.Collections.Generic.List`1<System.Int32>)+1C]");
			_ = (nint)0 + (nint)1;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v3 (System.Collections.Generic.List`1<System.Int32>)+10]");
			object obj = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v3 (System.Collections.Generic.List`1<System.Int32>)+18]");
			nint num2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v100 @ rdx_v16+18]");
			if (num2 >= 0)
			{
				list.AddWithResize(num);
			}
			else
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v3 (System.Collections.Generic.List`1<System.Int32>)+18]");
				object obj2 = (nint)0 + (nint)1;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v3 (System.Collections.Generic.List`1<System.Int32>)+18]");
				nint num3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v100 @ rdx_v16+18]");
				if (num3 >= 0)
				{
					goto IL_03f6;
				}
			}
			num++;
			object obj3 = num - 2;
			if ((nint)obj3 < 3)
			{
				continue;
			}
			Dictionary<int, PlayerWrapperBase> players = m_players;
			Dictionary<int, PlayerWrapperBase>.KeyCollection keys = m_players.Keys;
			while (true)
			{
				object obj10;
				if (obj4 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v129 @ stack_-28_v14+2C]");
					if (obj5 == null)
					{
						object obj6 = obj7;
						while (true)
						{
							object obj8 = obj6;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v129 @ stack_-28_v14+20]");
							if ((nint)obj8 < 0)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v129 @ stack_-28_v14+18]");
								object obj9 = 0;
								obj10 = obj6 + 1;
								object obj11 = obj6 * 2;
								object obj12 = obj6 + obj11;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v238 @ rax_v49+20+v861 @ rdx_v22*8]");
								bool flag = (nint)0 < (nint)0;
								obj6 = obj10;
								if (flag)
								{
									continue;
								}
								goto IL_01ad;
							}
							break;
						}
						break;
					}
					System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
					players = null;
				}
				throw new NullReferenceException();
				IL_01ad:
				object obj13 = obj10 * 2;
				object obj14 = obj10 + obj13;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v3 (System.Collections.Generic.List`1<System.Int32>)+10]");
				players = (Dictionary<int, PlayerWrapperBase>)0;
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18017AEC0");
				bool flag2 = num4 < 0;
				obj7 = obj10;
				if (!flag2)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v3 (System.Collections.Generic.List`1<System.Int32>)+18]");
					if ((nint)num4 >= (nint)0)
					{
						System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
						throw new NullReferenceException();
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v3 (System.Collections.Generic.List`1<System.Int32>)+18]");
					players = (Dictionary<int, PlayerWrapperBase>)(-1);
					if (num4 < (nint)players)
					{
						int sourceIndex = num4 + 1;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v3 (System.Collections.Generic.List`1<System.Int32>)+10]");
						nint num5 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v3 (System.Collections.Generic.List`1<System.Int32>)+10]");
						Array.Copy((Array)num5, sourceIndex, (Array)0, num4, length);
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v3 (System.Collections.Generic.List`1<System.Int32>)+10]");
						players = (Dictionary<int, PlayerWrapperBase>)0;
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v3 (System.Collections.Generic.List`1<System.Int32>)+1C]");
					_ = (nint)0 + (nint)1;
					obj7 = obj10;
				}
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v3 (System.Collections.Generic.List`1<System.Int32>)+18]");
			if ((nint)0 <= (nint)0)
			{
				break;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v3 (System.Collections.Generic.List`1<System.Int32>)+18]");
			if ((nint)0 > (nint)0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rax_v3 (System.Collections.Generic.List`1<System.Int32>)+10]");
				object obj15 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v155 @ rax_v47+18]");
				if ((nint)0 > (nint)0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v155 @ rax_v47+20]");
					return 0;
				}
				goto IL_03f6;
			}
			System.ThrowHelper.ThrowArgumentOutOfRange_IndexException();
			throw new NullReferenceException();
			IL_03f6:
			IndexOutOfRangeException ex = new IndexOutOfRangeException();
			return (int)ex;
		}
		Exception ex2 = new Exception("No more player ids available");
		ex2..ctor("No more player ids available");
		throw ex2;
	}

	public bool HasPlayerWithIndex(int a_index)
	{
		//IL_0047: Expected I4, but got Obj
		if (m_players != null)
		{
			int num = m_players.FindEntry(a_index);
			int num2 = num >> 31;
			return (byte)(num2 ^ 1) != 0;
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public static (int, int) GetPlayerCounts()
	{
		//IL_019f: Expected VT, but got I4
		//IL_01e3: Expected VT, but got Obj
		//IL_0070: Expected VT, but got I
		//IL_00a4: Expected VT, but got I4
		//IL_00b2: Expected VT, but got I4
		//IL_00c0: Expected VT, but got I4
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Expected VT, but got Unknown
		//IL_01fb: Invalid comparison between VT and I4
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v35 @ rax_v2+10]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
				object obj2 = default;
				if (obj2 != null)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v243 @ rax_v11+80]");
					List<PlayerWrapperBase>.Enumerator enumerator = (List<PlayerWrapperBase>.Enumerator)0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v243 @ rax_v11+80]");
					if ((nint)0 != 0)
					{
						(int, int) tuple = ((int, int))0;
						List<PlayerWrapperBase>.Enumerator enumerator2 = default;
						while (enumerator2.MoveNext())
						{
							(int, int) tuple2 = ((int, int))0;
							(int, int) tuple3 = ((int, int))0;
							(int, int) tuple4 = ((int, int))(tuple + 1);
							if (tuple3 == ((int, int))(object)0)
							{
								tuple4 = tuple;
							}
							tuple = tuple4;
						}
						return tuple;
					}
				}
				NullReferenceException ex = new NullReferenceException();
				return ((int, int))ex;
			}
		}
		return ((int, int))0;
	}

	public unsafe bool IsPlayer1Local()
	{
		//IL_0013: Expected Obj, but got I4
		//IL_001b: Expected VT, but got Ref
		List<PlayerWrapper_Local>.Enumerator enumerator = default;
		if (enumerator.MoveNext())
		{
			object obj = 0;
			List<PlayerWrapper_Local>.Enumerator enumerator2 = (List<PlayerWrapper_Local>.Enumerator)(&enumerator);
			throw new NullReferenceException();
		}
		return false;
	}

	public static bool IsLocalPrimaryPlayer(int a_agentId)
	{
		//IL_0071: Expected I4, but got Obj
		//IL_0015: Expected Obj, but got I
		//IL_004f: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
		object obj = default;
		if (obj != null)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rax_v2+88]");
			object obj2 = 0;
			Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v30 @ rax_v2+88]");
			if ((nint)0 != 0)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v41 @ rcx_v3+38]");
				int num = default;
				object obj3 = -num;
				return obj3 == null;
			}
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public static ELocalPlayerId IdToLocalId(int a_actorId)
	{
		//IL_008b: Expected I4, but got I8
		//IL_0099: Expected I4, but got Obj
		int num = default;
		if (num != -1)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
			PlayerManager playerManager = default;
			if ((object)playerManager != null)
			{
				if (!playerManager.TryGetActorIdToLocalWrapper(num, out var a_wrapper))
				{
					goto IL_0081;
				}
				if ((object)a_wrapper != null)
				{
					return a_wrapper.<LocalId>k__BackingField;
				}
			}
			NullReferenceException ex = new NullReferenceException();
			return (ELocalPlayerId)ex;
		}
		goto IL_0081;
		IL_0081:
		return ELocalPlayerId.None;
	}

	public static bool IsPlayer(int a_agentId)
	{
		//IL_0034: Expected Obj, but got I4
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Expected I4, but got Unknown
		if (a_agentId < 1)
		{
			return false;
		}
		object obj = a_agentId - 4;
		int num = a_agentId ^ 4;
		int num2 = a_agentId ^ obj;
		int num3 = num & num2;
		bool flag = num3 < 0;
		bool flag2 = (nint)obj < 0;
		bool flag3 = obj == null;
		bool flag4 = flag2 != flag;
		return flag4 | flag3;
	}

	public static bool IsPlayerOrUsedByPlayer(int a_agentId)
	{
		//IL_015b: Expected I4, but got Obj
		//IL_005d: Expected Obj, but got I4
		//IL_0089: Expected Obj, but got I4
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Expected Obj, but got Unknown
		if (a_agentId < 1 || a_agentId > 4)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @1806983F0");
			object obj = default;
			if (obj != null)
			{
				if (((ComponentCollection<VehicleModule.Component>)a_agentId).TryGet(a_agentId, out var a_outComponent))
				{
					object obj2 = -1;
					if ((nint)obj2 <= 3)
					{
						goto IL_0141;
					}
				}
				if (((ComponentCollection<VehicleModule.Component>)(object)typeof(ToolModule)).TryGet(a_agentId, out a_outComponent))
				{
					if (((ComponentCollection<ToolModule.Component>)(object)typeof(ToolModule)).TryGet(a_agentId, out ToolModule.Component _))
					{
						object obj4 = default;
						object obj3 = obj4 - 1;
						if ((nint)obj3 <= 3)
						{
							goto IL_0141;
						}
					}
					return false;
				}
			}
			NullReferenceException ex = new NullReferenceException();
			return (byte)(int)ex != 0;
		}
		goto IL_0141;
		IL_0141:
		return true;
	}

	public void TryAssignPrimaryPlayer()
	{
		if (!m_players.TryGetValue(1, out var value))
		{
			AssignIdToWrapper(<LocalPrimaryPlayerWrapper>k__BackingField, 1);
			m_hostPlayerWrapper = <LocalPrimaryPlayerWrapper>k__BackingField;
		}
		else
		{
			m_hostPlayerWrapper = value;
		}
	}

	public unsafe void RegisterClientPlayer(int a_actorId)
	{
		//IL_007a: Expected I, but got Obj
		//IL_0140: Expected I, but got Obj
		//IL_01fb: Expected Obj, but got I
		//IL_06f3: Expected I, but got Obj
		//IL_06fb: Expected I, but got Obj
		//IL_070b: Expected Obj, but got I
		//IL_0737: Expected I, but got Obj
		//IL_03ce: Expected Obj, but got I
		//IL_024f: Expected Obj, but got I
		//IL_027c: Expected I, but got Obj
		//IL_040b: Expected I4, but got Obj
		//IL_040f: Expected Obj, but got I4
		//IL_02ec: Expected I4, but got Obj
		//IL_048c: Invalid comparison between VT and I4
		//IL_03af: Expected I, but got Obj
		//IL_0361: Expected I, but got Obj
		//IL_04c4: Expected Obj, but got VT
		//IL_04e9: Expected I, but got VT
		PlayerWrapperBase playerWrapperBase = <LocalPrimaryPlayerWrapper>k__BackingField;
		bool flag = (object)<LocalPrimaryPlayerWrapper>k__BackingField == null;
		IntPtr intPtr = default;
		nint num = intPtr;
		PlayerWrapper_Local a_localWrapper;
		nint num7;
		if (!flag)
		{
			if (playerWrapperBase.<ActorId>k__BackingField == -1)
			{
				AssignIdToWrapper(<LocalPrimaryPlayerWrapper>k__BackingField, a_actorId);
				return;
			}
			if (!HasPendingWrapper(a_actorId, out a_localWrapper))
			{
				return;
			}
			bool flag2 = (object)a_localWrapper == null;
			num = (nint)(&a_localWrapper);
			System.Collections.Generic.InsertionBehavior insertionBehavior = System.Collections.Generic.InsertionBehavior.None;
			if (!flag2)
			{
				a_localWrapper.SetPlayerId(a_actorId);
				bool flag3 = m_players == null;
				num = unchecked((nint)null);
				insertionBehavior = System.Collections.Generic.InsertionBehavior.None;
				if (!flag3)
				{
					int num2 = m_players.FindEntry(a_actorId);
					bool flag4 = num2 >= 0;
					num = 0;
					insertionBehavior = System.Collections.Generic.InsertionBehavior.None;
					if (flag4)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_value_box\"");
						object arg = default;
						string message = $"Already a wrapper assigned with id {arg}";
						Exception ex = new Exception(message);
						throw ex;
					}
					bool flag5 = m_players == null;
					num = 0;
					insertionBehavior = System.Collections.Generic.InsertionBehavior.None;
					if (!flag5)
					{
						bool flag6 = ((Dictionary<int, object>)(object)m_players).TryInsert(a_actorId, (object)a_localWrapper, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
						List<int> activeActorIds = ActiveActorIds;
						bool flag7 = ActiveActorIds == null;
						num = (nint)a_localWrapper;
						insertionBehavior = System.Collections.Generic.InsertionBehavior.OverwriteExisting;
						if (!flag7)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ rcx_v19 (System.Collections.Generic.List`1<System.Int32>)+1C]");
							_ = (nint)0 + (nint)1;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ rcx_v19 (System.Collections.Generic.List`1<System.Int32>)+10]");
							num = 0;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ rcx_v19 (System.Collections.Generic.List`1<System.Int32>)+10]");
							bool flag8 = (nint)0 == 0;
							insertionBehavior = System.Collections.Generic.InsertionBehavior.None;
							if (!flag8)
							{
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ rcx_v19 (System.Collections.Generic.List`1<System.Int32>)+18]");
								nint num3 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v450 @ r8_v2 (Il2CppMethodInfo)+18]");
								if (num3 >= 0)
								{
									ActiveActorIds.AddWithResize(a_actorId);
								}
								else
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ rcx_v19 (System.Collections.Generic.List`1<System.Int32>)+18]");
									object obj = (nint)0 + (nint)1;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v126 @ rcx_v19 (System.Collections.Generic.List`1<System.Int32>)+18]");
									nint num4 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v450 @ r8_v2 (Il2CppMethodInfo)+18]");
									bool flag9 = num4 >= 0;
									insertionBehavior = System.Collections.Generic.InsertionBehavior.None;
									if (flag9)
									{
										throw new IndexOutOfRangeException();
									}
								}
								nint num5 = (nint)typeof(PlayerWrapper_Local);
								num = (nint)a_localWrapper;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ rdx_v19 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
								object obj2 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v450 @ r8_v2 (Il2CppMethodInfo)+130]");
								nint num6 = 0;
								Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v78 @ rdx_v19 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
								bool flag10 = num6 < 0;
								num7 = (nint)typeof(PlayerWrapper_Local);
								insertionBehavior = System.Collections.Generic.InsertionBehavior.None;
								if (!flag10)
								{
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v450 @ r8_v2 (Il2CppMethodInfo)+C8]");
									object obj3 = 0;
									Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v115 @ rax_v50+FFFFFFF8+v531 @ rax_v27*8]");
									bool flag11 = 0 != (nint)typeof(PlayerWrapper_Local);
									num7 = (nint)typeof(PlayerWrapper_Local);
									insertionBehavior = System.Collections.Generic.InsertionBehavior.None;
									if (!flag11)
									{
										List<object> activeLocalActors = (List<object>)(object)ActiveLocalActors;
										bool flag12 = ActiveLocalActors == null;
										insertionBehavior = System.Collections.Generic.InsertionBehavior.None;
										if (!flag12)
										{
											int version = activeLocalActors._version + 1;
											activeLocalActors._version = version;
											insertionBehavior = (System.Collections.Generic.InsertionBehavior)(int)activeLocalActors._items;
											bool flag13 = activeLocalActors._items == null;
											num = 0;
											if (!flag13)
											{
												num7 = activeLocalActors._size;
												int size = activeLocalActors._size;
												Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v416 @ r9_v2 (System.Collections.Generic.InsertionBehavior)+18]");
												if ((nint)size >= (nint)0)
												{
													((List<object>)(object)ActiveLocalActors).AddWithResize((object)a_localWrapper);
													num7 = (nint)a_localWrapper;
													num = 0;
												}
												else
												{
													int size2 = activeLocalActors._size + 1;
													activeLocalActors._size = size2;
													int num8 = ((Dictionary<int, PlayerWrapperBase>)(object)activeLocalActors._items).FindEntry(activeLocalActors._size);
													num = (nint)a_localWrapper;
												}
												goto IL_03b4;
											}
										}
										goto IL_063b;
									}
								}
								goto IL_03b4;
							}
						}
					}
				}
			}
		}
		goto IL_063b;
		IL_03b4:
		bool flag14 = a_actorId != 1;
		PlayerWrapper_Local playerWrapper_Local = (PlayerWrapper_Local)num7;
		if (!flag14)
		{
			HostPlayerWrapper = a_localWrapper;
			playerWrapper_Local = a_localWrapper;
		}
		ComponentCollection<PositionModule.Component> componentCollection = (ComponentCollection<PositionModule.Component>)((Dictionary<int, PlayerWrapperBase>)(object)typeof(PositionModule)).FindEntry((int)playerWrapper_Local);
		if (componentCollection != null)
		{
			PositionModule.Component component = componentCollection.Get(a_actorId);
			PositionModule.Component component2 = componentCollection.Get(a_actorId);
			bool flag15 = (object)a_localWrapper == null;
			num = a_actorId;
			System.Collections.Generic.InsertionBehavior insertionBehavior = System.Collections.Generic.InsertionBehavior.None;
			if (!flag15)
			{
				bool flag16 = component2 == (PositionModule.Component)(object)0;
				num = a_actorId;
				insertionBehavior = System.Collections.Generic.InsertionBehavior.None;
				if (!flag16)
				{
					LevelData.Level level = default;
					((GridManager)component2).SetActiveLevel(a_localWrapper.<LocalId>k__BackingField, level);
					GameDataManager instance = SingletonManager<GameDataManager>.Instance;
					bool flag17 = (object)instance == null;
					num = (nint)level;
					insertionBehavior = System.Collections.Generic.InsertionBehavior.None;
					if (!flag17)
					{
						instance.InitPlayerGameData(a_actorId, a_isNewPlayer: true);
						bool flag18 = (object)a_localWrapper == null;
						num = 1;
						insertionBehavior = System.Collections.Generic.InsertionBehavior.None;
						if (!flag18)
						{
							bool flag19 = a_localWrapper.<LocalId>k__BackingField == ELocalPlayerId.Primary;
							num = 1;
							if (!flag19)
							{
								bool flag20 = OnLocalPlayerJoined == null;
								num = 1;
								if (!flag20)
								{
									((Callback<System.Int32Enum>)(object)OnLocalPlayerJoined).Invoke((System.Int32Enum)a_localWrapper.<LocalId>k__BackingField);
									num = 0;
								}
								a_localWrapper.PostInitInternal();
								if (a_localWrapper.OnPlayerResolved != null)
								{
									a_localWrapper.OnPlayerResolved.Invoke();
								}
							}
							if (OnPlayerJoined == null)
							{
								return;
							}
							bool flag21 = (object)a_localWrapper == null;
							insertionBehavior = System.Collections.Generic.InsertionBehavior.None;
							if (!flag21)
							{
								OnPlayerJoined.Invoke(((PlayerWrapperBase)a_localWrapper).<ActorId>k__BackingField);
								return;
							}
						}
					}
				}
			}
		}
		goto IL_063b;
		IL_063b:
		throw new NullReferenceException();
	}

	public void RegisterRemotePlayer(int a_actorId)
	{
		PlayerActorType.Component component = PlayerActorType.Component.Components.Get(a_actorId);
		PlayerActorType.Component a_component = default;
		PlayerWrapper_Remote orCreateRemoteWrapper = GetOrCreateRemoteWrapper(a_actorId, ref a_component);
	}

	public void HostCreateRemotePlayer(int a_actor, ref PlayerActorType.Component a_component)
	{
		PlayerWrapper_Remote orCreateRemoteWrapper = GetOrCreateRemoteWrapper(a_actor, ref a_component);
		ActorManager actorManager = SingletonManager<ActorManager>.s_instance;
		if (!actorManager.m_actors.TryGetValue(a_actor, out var _))
		{
			AddPlayerToGame(orCreateRemoteWrapper);
		}
	}

	private unsafe PlayerWrapper_Remote GetOrCreateRemoteWrapper(int a_actorId, ref PlayerActorType.Component a_component)
	{
		//IL_03af: Expected I4, but got Obj
		//IL_03d1: Expected I, but got Obj
		//IL_03d9: Expected I, but got Obj
		//IL_03e9: Expected Obj, but got I
		//IL_040f: Expected I4, but got Obj
		//IL_041d: Expected I, but got Obj
		//IL_0055: Expected VT, but got Ref
		//IL_043b: Expected Obj, but got I
		//IL_0462: Expected I4, but got Obj
		//IL_0470: Expected I, but got Obj
		//IL_0091: Expected Obj, but got I4
		//IL_009a: Expected Obj, but got I4
		//IL_00b0: Expected I, but got Obj
		//IL_0495: Expected I4, but got Obj
		//IL_04a3: Expected I, but got Obj
		//IL_00f2: Expected Obj, but got I4
		//IL_00fb: Expected Obj, but got I4
		//IL_0111: Expected I, but got Obj
		//IL_015d: Expected Obj, but got I4
		//IL_0166: Expected Obj, but got I4
		//IL_017c: Expected I, but got Obj
		//IL_01b7: Expected Obj, but got I4
		//IL_01c0: Expected Obj, but got I4
		//IL_01d6: Expected I, but got Obj
		//IL_022a: Expected Obj, but got I4
		//IL_0233: Expected Obj, but got I4
		//IL_0248: Expected I, but got Obj
		//IL_0307: Expected Obj, but got I4
		//IL_0310: Expected Obj, but got I4
		//IL_031d: Expected I, but got Obj
		bool flag = m_players == null;
		bool flag2 = (byte)System.Runtime.CompilerServices.Unsafe.AsPointer(ref a_component) != 0;
		PlayerWrapper_Remote playerWrapper_Remote;
		if (!flag)
		{
			nint num;
			if (m_players.TryGetValue(a_actorId, out var value))
			{
				bool flag3 = (object)value == null;
				flag2 = (byte)(int)value != 0;
				num = 0;
				if (!flag3)
				{
					nint num2 = (nint)typeof(PlayerWrapper_Remote);
					nint num3 = (nint)value;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v243 @ r9_v5 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Remote>)+130]");
					object obj = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v248 @ rcx_v14 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+130]");
					nint num4 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v243 @ r9_v5 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Remote>)+130]");
					bool flag4 = num4 < 0;
					flag2 = (byte)(int)value != 0;
					num = (nint)typeof(PlayerWrapper_Remote);
					if (!flag4)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v248 @ rcx_v14 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+C8]");
						object obj2 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v249 @ rcx_v15+FFFFFFF8+v246 @ rax_v15*8]");
						bool flag5 = 0 != (nint)typeof(PlayerWrapper_Remote);
						flag2 = (byte)(int)value != 0;
						num = (nint)typeof(PlayerWrapper_Remote);
						if (!flag5)
						{
							bool flag6 = (object)value == null;
							flag2 = (byte)(int)value != 0;
							num = (nint)typeof(PlayerWrapper_Remote);
							if (!flag6)
							{
								playerWrapper_Remote = (PlayerWrapper_Remote)value;
								goto IL_053e;
							}
						}
					}
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_value_box\"");
				object arg = default;
				string message = $"Already have a wrapper for {arg} and it is not remote??!";
				Exception ex = new Exception(message);
				throw ex;
			}
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
			object arg2 = default;
			System.ParamsArray paramsArray = new System.ParamsArray(arg2);
			object obj3 = default;
			string text = string.FormatHelper((IFormatProvider)null, "RemotePlayer_{0}", (System.ParamsArray)(&obj3));
			GameObject gameObject = new GameObject();
			GameObject.Internal_CreateGameObject(gameObject, text);
			bool flag7 = (object)gameObject == null;
			object obj4 = 0;
			object obj5 = 0;
			int num5 = a_actorId;
			flag2 = false;
			num = unchecked((nint)null);
			if (!flag7)
			{
				Transform transform = gameObject.transform;
				Transform parent = base.transform;
				bool flag8 = (object)transform == null;
				obj4 = 0;
				obj5 = 0;
				num5 = a_actorId;
				flag2 = false;
				num = unchecked((nint)null);
				if (!flag8)
				{
					transform.SetParent(parent, worldPositionStays: true);
					playerWrapper_Remote = gameObject.AddComponent<PlayerWrapper_Remote>();
					bool flag9 = m_allWrappers == null;
					obj4 = 0;
					obj5 = 0;
					num5 = a_actorId;
					flag2 = true;
					num = unchecked((nint)null);
					if (!flag9)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002C790");
						AnalyticsUpdateNumPlayers();
						bool flag10 = (object)playerWrapper_Remote == null;
						obj4 = 0;
						obj5 = 0;
						num5 = a_actorId;
						flag2 = true;
						num = unchecked((nint)null);
						if (!flag10)
						{
							playerWrapper_Remote.Init();
							AssignIdToWrapper(playerWrapper_Remote, a_actorId);
							PlayerWrapperIdentityModule identity = ((PlayerWrapperBase)playerWrapper_Remote).m_identity;
							bool flag11 = ((PlayerWrapperBase)playerWrapper_Remote).m_identity == null;
							obj4 = 0;
							obj5 = 0;
							num5 = a_actorId;
							flag2 = (byte)a_actorId != 0;
							num = unchecked((nint)null);
							if (!flag11)
							{
								string serializationFilename = a_component.SerializationFilename;
								bool flag12 = serializationFilename == null;
								flag2 = (byte)a_actorId != 0;
								if (!flag12)
								{
									bool flag13 = serializationFilename._stringLength <= 0;
									flag2 = (byte)a_actorId != 0;
									if (!flag13)
									{
										string serializationFilename2 = a_component.SerializationFilename;
										identity.m_serializationFilename = serializationFilename2;
										flag2 = (byte)a_actorId != 0;
									}
								}
								ActorManager instance = SingletonManager<ActorManager>.Instance;
								bool flag14 = (object)instance == null;
								obj4 = 0;
								obj5 = 0;
								num5 = a_actorId;
								num = unchecked((nint)null);
								if (!flag14)
								{
									if (instance.HasActor(a_actorId))
									{
										((PlayerWrapperBase)playerWrapper_Remote).PostInitInternal();
										if (playerWrapper_Remote.OnPlayerResolved != null)
										{
											playerWrapper_Remote.OnPlayerResolved.Invoke();
										}
									}
									goto IL_053e;
								}
							}
						}
					}
				}
			}
		}
		throw new NullReferenceException();
		IL_053e:
		return playerWrapper_Remote;
	}

	public void OnCreatePlayerFailed(NetworkMessage_CreatePlayer a_msg)
	{
		List<PlayerWrapperBase>.Enumerator enumerator = default;
		while (enumerator.MoveNext())
		{
			PlayerWrapperBase playerWrapperBase = null;
		}
	}

	public void LocalPlayerCreated(PlayerWrapper_Local a_wrapper)
	{
		//IL_04e9: Expected Obj, but got I4
		//IL_0503: Expected Obj, but got I4
		//IL_01a8: Expected I, but got Obj
		//IL_017c: Expected I, but got Obj
		//IL_03b5: Expected Obj, but got I
		//IL_0379: Expected Obj, but got I4
		PlayerWrapper_Local playerWrapper_Local = <LocalPrimaryPlayerWrapper>k__BackingField;
		if ((object)<LocalPrimaryPlayerWrapper>k__BackingField != null && ((UnityEngine.Object)playerWrapper_Local).m_CachedPtr != (IntPtr)0)
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18002C790");
			PlayerWrapper_Local playerWrapper_Local2 = <LocalPrimaryPlayerWrapper>k__BackingField;
			bool flag = (object)<LocalPrimaryPlayerWrapper>k__BackingField == null;
			bool flag2 = (object)a_wrapper == null;
			object obj = flag2 & flag;
			bool flag3 = obj == null;
			object obj2 = !flag3;
			if (obj2 == null)
			{
				bool flag4;
				if ((object)<LocalPrimaryPlayerWrapper>k__BackingField != null)
				{
					if ((object)a_wrapper != null)
					{
						object obj3 = (object)a_wrapper - (object)<LocalPrimaryPlayerWrapper>k__BackingField;
						flag4 = obj3 == null;
					}
					else
					{
						flag4 = ((UnityEngine.Object)playerWrapper_Local2).m_CachedPtr == (IntPtr)0;
					}
				}
				else
				{
					flag4 = ((UnityEngine.Object)a_wrapper).m_CachedPtr == (IntPtr)0;
				}
				if (!flag4)
				{
					ELocalPlayerId nextLocalId = GetNextLocalId();
					RegisterLocalPlayer(a_wrapper, nextLocalId);
				}
			}
			AnalyticsUpdateNumPlayers();
			a_wrapper.Init();
			((PlayerWrapperBase)a_wrapper).m_identity.TrySetFromLocalID(a_wrapper.<LocalId>k__BackingField);
			bool flag5;
			if ((object)<LocalPrimaryPlayerWrapper>k__BackingField != null)
			{
				object obj4 = (object)a_wrapper - (object)<LocalPrimaryPlayerWrapper>k__BackingField;
				flag5 = obj4 == null;
				nint num = (nint)typeof(UnityEngine.Object);
			}
			else
			{
				flag5 = ((UnityEngine.Object)a_wrapper).m_CachedPtr == (IntPtr)0;
				nint num = (nint)typeof(UnityEngine.Object);
			}
			Callback callback;
			if (!flag5)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011610");
				InputManager inputManager = default;
				inputManager.ApplyBindingsForPlayer(a_wrapper);
				PlayerInput playerInput = a_wrapper.<PlayerInput>k__BackingField;
				bool flag6 = playerInput.m_NeverAutoSwitchControlSchemes;
				PlayerWrapper_Local playerWrapper_Local3 = a_wrapper;
				if (!flag6)
				{
					bool flag7 = !playerInput.m_Enabled;
					playerInput.m_NeverAutoSwitchControlSchemes = true;
					playerWrapper_Local3 = a_wrapper;
					if (!flag7)
					{
						bool flag8 = !playerInput.m_OnUnpairedDeviceUsedHooked;
						playerWrapper_Local3 = a_wrapper;
						if (!flag8)
						{
							playerInput.StopListeningForUnpairedDeviceActivity();
							playerWrapper_Local3 = null;
						}
					}
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000C160");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v333 @ rax_v80+60]");
				if ((nint)0 != 2)
				{
					return;
				}
				ActorManager instance = SingletonManager<ActorManager>.Instance;
				if (instance.m_actors.TryGetValue(((PlayerWrapperBase)a_wrapper).<ActorId>k__BackingField, out var value))
				{
					return;
				}
				bool flag9 = ((Dictionary<int, Actor>)(object)typeof(NetworkState)).TryGetValue(((PlayerWrapperBase)a_wrapper).<ActorId>k__BackingField, out value);
				if ((flag9 ? 1 : 0) != 2)
				{
					AddPlayerToGame(a_wrapper);
					return;
				}
				bool flag10 = ((Dictionary<int, Actor>)(object)typeof(NetworkState)).TryGetValue(((PlayerWrapperBase)a_wrapper).<ActorId>k__BackingField, out value);
				((ClientNetworking)flag10).RequestCreatePlayer(a_wrapper.<LocalId>k__BackingField);
				callback = OnPlayerRequestSent;
			}
			else
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180011610");
				InputManager inputManager2 = default;
				inputManager2.GenerateCompositeLookup();
				Cpp2ILHelpers.NoteDecompilerIssue("Method not found @18000BEB0");
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v337 @ rax_v50+88]");
				object obj5 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v337 @ rax_v50+88]");
				if ((nint)0 != 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v1027 @ rsi_v5+10]");
					if ((nint)0 != 0)
					{
						inputManager2.DoInvertAB();
						if (GameOptions.RefreshAllOptions != null)
						{
							GameOptions.RefreshAllOptions.Invoke();
						}
					}
				}
				inputManager2.ApplyBindings();
				a_wrapper.PostInitInternal();
				callback = a_wrapper.OnPlayerResolved;
			}
			callback?.Invoke();
		}
		else
		{
			<LocalPrimaryPlayerWrapper>k__BackingField = a_wrapper;
			m_hostPlayerWrapper = a_wrapper;
			RegisterLocalPlayer(a_wrapper, ELocalPlayerId.Primary);
		}
	}

	private void RegisterLocalPlayer(PlayerWrapper_Local a_wrapper, ELocalPlayerId a_id)
	{
		if (m_localPlayers != null)
		{
			int num = ((Dictionary<System.Int32Enum, object>)(object)m_localPlayers).FindEntry((System.Int32Enum)a_id);
			if (num >= 0)
			{
				ELocalPlayerId eLocalPlayerId = default;
				object arg = eLocalPlayerId;
				string message = $"Already have a local player registered with {arg}";
				Exception ex = new Exception(message);
				throw ex;
			}
			if ((object)a_wrapper != null)
			{
				a_wrapper.<LocalId>k__BackingField = a_id;
				if (m_localPlayers != null)
				{
					bool flag = ((Dictionary<System.Int32Enum, object>)(object)m_localPlayers).TryInsert((System.Int32Enum)a_id, (object)a_wrapper, System.Collections.Generic.InsertionBehavior.OverwriteExisting);
					if (LocalPlayerIds != null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Method not found @180014FE0");
						return;
					}
				}
			}
		}
		throw new NullReferenceException();
	}

	public void TriggerLocalPlayerJoined(PlayerWrapper_Local a_wrapper)
	{
		if (a_wrapper.<LocalId>k__BackingField != ELocalPlayerId.Primary)
		{
			if (OnLocalPlayerJoined != null)
			{
				((Callback<System.Int32Enum>)(object)OnLocalPlayerJoined).Invoke((System.Int32Enum)a_wrapper.<LocalId>k__BackingField);
			}
			a_wrapper.PostInitInternal();
			if (a_wrapper.OnPlayerResolved != null)
			{
				a_wrapper.OnPlayerResolved.Invoke();
			}
		}
	}

	private unsafe void AnalyticsUpdateNumPlayers()
	{
		//IL_0022: Expected VT, but got Ref
		//IL_007d: Expected VT, but got Ref
		List<PlayerWrapperBase> allWrappers = m_allWrappers;
		object obj = default;
		string value = System.Number.FormatInt32(allWrappers._size, (ReadOnlySpan<char>)(&obj), null);
		CrashReportHandler.SetUserMetadata("num_all_players", value);
		Dictionary<ELocalPlayerId, PlayerWrapper_Local> localPlayers = m_localPlayers;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v80 @ rax_v11 (System.Collections.Generic.Dictionary`2<Core.Input.Wrapper.ELocalPlayerId, Core.Input.Wrapper.PlayerWrapper_Local>)+20]");
		nint num = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v80 @ rax_v11 (System.Collections.Generic.Dictionary`2<Core.Input.Wrapper.ELocalPlayerId, Core.Input.Wrapper.PlayerWrapper_Local>)+28]");
		int value2 = (int)(num - 0);
		string value3 = System.Number.FormatInt32(value2, (ReadOnlySpan<char>)(&obj), null);
		CrashReportHandler.SetUserMetadata("num_local_players", value3);
	}

	private unsafe bool HasPendingWrapper(int a_actorId, out PlayerWrapper_Local a_localWrapper)
	{
		//IL_0050: Expected VT, but got Ref
		//IL_023f: Expected I4, but got Obj
		//IL_0111: Expected Obj, but got I
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Expected Obj, but got Unknown
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Expected Obj, but got Unknown
		//IL_0196: Expected Obj, but got Ref
		//IL_01b9: Expected Obj, but got I
		if (!((ComponentCollection<PlayerActorType.Component>)(object)this).TryGet(a_actorId, out PlayerActorType.Component _))
		{
			Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_vm_object_box\"");
			object arg = default;
			System.ParamsArray paramsArray = new System.ParamsArray(arg);
			System.ParamsArray paramsArray2 = default;
			string a_message = string.FormatHelper((IFormatProvider)null, "No player actor type component for {0}", (System.ParamsArray)(&paramsArray2));
			Log.Error(a_message);
		}
		Dictionary<ELocalPlayerId, PlayerWrapper_Local>.ValueCollection values = m_localPlayers.Values;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v118 @ rax_v27 (System.Collections.Generic.Dictionary`2<Core.Input.Wrapper.ELocalPlayerId, Core.Input.Wrapper.PlayerWrapper_Local>+ValueCollection<Core.Input.Wrapper.ELocalPlayerId, Core.Input.Wrapper.PlayerWrapper_Local>)+10]");
		if ((nint)0 != 0)
		{
			object obj = default;
			object obj2 = default;
			object obj4 = default;
			object obj10 = default;
			while (obj != null)
			{
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v178 @ stack_-A8_v10+2C]");
				Dictionary<ELocalPlayerId, PlayerWrapper_Local> dictionary;
				if (obj2 == null)
				{
					object obj3 = obj4;
					object obj7;
					bool flag;
					do
					{
						object obj5 = obj3;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v178 @ stack_-A8_v10+20]");
						if ((nint)obj5 < 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v178 @ stack_-A8_v10+18]");
							object obj6 = 0;
							obj7 = obj3 + 1;
							object obj8 = obj3 * 2;
							object obj9 = obj3 + obj8;
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v208 @ rax_v47+20+v802 @ rdx_v19*8]");
							flag = (nint)0 < (nint)0;
							obj3 = obj7;
							continue;
						}
						ref PlayerWrapper_Local reference = ref *(PlayerWrapper_Local*)null;
						return false;
					}
					while (flag);
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v280 @ stack_-98_v14+38]");
					bool flag2 = (nint)0 != -1;
					obj4 = obj7;
					dictionary = (Dictionary<ELocalPlayerId, PlayerWrapper_Local>)(&obj10);
					if (!flag2)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v280 @ stack_-98_v14+28]");
						bool flag3 = ((PlayerWrapperIdentityModule)0).Matches(a_actorId);
						bool flag4 = !flag3;
						obj4 = obj7;
						if (!flag4)
						{
							ref PlayerWrapper_Local reference = ref *(PlayerWrapper_Local*)obj10;
							return true;
						}
					}
					continue;
				}
				System.ThrowHelper.ThrowInvalidOperationException_InvalidOperation_EnumFailedVersion();
				dictionary = null;
				break;
			}
			throw new NullReferenceException();
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	private unsafe bool TryGetWrapper(PlayerInput a_playerInput, out PlayerWrapperBase a_wrapper)
	{
		//IL_0104: Expected I4, but got Obj
		if ((object)a_playerInput != null)
		{
			PlayerWrapperBase component = a_playerInput.GetComponent<PlayerWrapperBase>();
			ref PlayerWrapperBase reference = ref *(PlayerWrapperBase*)component;
			PlayerWrapperBase playerWrapperBase = a_wrapper;
			if ((object)a_wrapper != null && ((UnityEngine.Object)playerWrapperBase).m_CachedPtr != (IntPtr)0)
			{
				PlayerWrapperBase playerWrapperBase2 = a_wrapper;
				if ((object)a_wrapper == null)
				{
					goto IL_00f6;
				}
				if (playerWrapperBase2.m_disposed)
				{
					reference = ref *(PlayerWrapperBase*)null;
				}
			}
			PlayerWrapperBase playerWrapperBase3 = a_wrapper;
			bool flag = (object)a_wrapper == null;
			bool result = false;
			if (!flag)
			{
				bool flag2 = ((UnityEngine.Object)playerWrapperBase3).m_CachedPtr == (IntPtr)0;
				result = !flag2;
			}
			return result;
		}
		goto IL_00f6;
		IL_00f6:
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public PlayerWrapperBase GetWrapper(int a_playerId)
	{
		if (m_players.TryGetValue(a_playerId, out var value))
		{
			return value;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_value_box\"");
		object arg = default;
		string message = $"Unable to find player with id {arg}";
		Exception ex = new Exception(message);
		throw ex;
	}

	public PlayerWrapper_Local GetLocalWrapper(ELocalPlayerId a_playerId)
	{
		if (((Dictionary<System.Int32Enum, object>)(object)m_localPlayers).TryGetValue((System.Int32Enum)a_playerId, out object value))
		{
			return (PlayerWrapper_Local)value;
		}
		ELocalPlayerId eLocalPlayerId = default;
		object arg = eLocalPlayerId;
		string message = $"Unable to find local player with id {arg}";
		Exception ex = new Exception(message);
		throw ex;
	}

	public unsafe T GetWrapperOfType<T>(int a_playerId) where T : PlayerWrapperBase
	{
		//IL_0068: Expected Obj, but got I
		//IL_0075: Expected I, but got Obj
		//IL_0080: Expected Obj, but got I
		//IL_00ad: Expected Obj, but got I
		//IL_00ee: Expected Obj, but got I
		//IL_0108: Expected Obj, but got I4
		//IL_0198: Expected Obj, but got I
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v105 @ r8_v4 (Il2CppMethodInfo)+38]");
		if ((nint)0 == 0)
		{
		}
		bool flag = m_players.TryGetValue(a_playerId, out var value);
		bool flag2 = !flag;
		value = null;
		PlayerWrapperBase result;
		nint num;
		nint num2;
		if (!flag2)
		{
			Type type = (Type)0;
			bool flag3 = 0 == 0;
			num = (nint)(&value);
			num2 = 0;
			if (!flag3)
			{
				nint num3 = (nint)value;
				bool flag4 = RuntimeTypeHandle.type_is_assignable_from((Type)0, (Type)(object)value);
				result = null;
				if (flag4)
				{
					goto IL_021e;
				}
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v145 @ rsi_v3 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+136]");
				object obj = (nint)0 & (nint)0x10;
				bool flag5 = obj == null;
				num = (nint)(&value);
				num2 = 0;
				if (!flag5)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v128 @ rbx_v12 (System.Type)+118]");
					object obj2 = (nint)0 & (nint)0x20;
					bool flag6 = obj2 == null;
					object obj3 = !flag6;
					if (obj3 == null)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v128 @ rbx_v12 (System.Type)+2A]");
						if ((nint)0 != 19)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v128 @ rbx_v12 (System.Type)+2A]");
							if ((nint)0 != 30)
							{
								goto IL_01ea;
							}
						}
					}
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v128 @ rbx_v12 (System.Type)+70]");
					if ((nint)0 != 0)
					{
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v128 @ rbx_v12 (System.Type)+70]");
						object obj4 = 0;
						Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v361 @ rax_v35+28]");
						if ((nint)0 != 0)
						{
							Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v361 @ rax_v35+28]");
							bool flag7 = ((Dictionary<int, PlayerWrapperBase>)null).TryGetValue(0, out value);
							result = null;
							if (flag7)
							{
								goto IL_021e;
							}
						}
					}
					goto IL_01ea;
				}
			}
			goto IL_0367;
		}
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_value_box\"");
		object arg = default;
		string message = $"Unable to find player with id {arg}";
		Exception ex = new Exception(message);
		throw ex;
		IL_0367:
		Cpp2ILHelpers.NoteDecompilerIssue("Unknown call target operand: \"il2cpp_value_box\"");
		throw new NullReferenceException();
		IL_021e:
		return (T)result;
		IL_01ea:
		nint num4 = 0;
		Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [184F25080]");
		bool flag8 = num4 != 0;
		PlayerWrapperBase playerWrapperBase = null;
		if (!flag8)
		{
			playerWrapperBase = null;
		}
		bool flag9 = (object)playerWrapperBase == null;
		result = playerWrapperBase;
		num = (nint)(&value);
		num2 = 0;
		if (!flag9)
		{
			goto IL_021e;
		}
		goto IL_0367;
	}

	public bool TryGetWrapper(int a_playerId, out PlayerWrapperBase a_wrapper)
	{
		//IL_002f: Expected I4, but got Obj
		if (m_players != null)
		{
			return m_players.TryGetValue(a_playerId, out a_wrapper);
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public bool TryGetLocalWrapper(ELocalPlayerId a_playerId, out PlayerWrapper_Local a_wrapper)
	{
		//IL_002f: Expected I4, but got Obj
		if (m_localPlayers != null)
		{
			return ((Dictionary<System.Int32Enum, object>)(object)m_localPlayers).TryGetValue((System.Int32Enum)a_playerId, out System.Runtime.CompilerServices.Unsafe.As<PlayerWrapper_Local, object>(ref a_wrapper));
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public bool IsRemotePlayer(int a_playerId)
	{
		//IL_0117: Expected I4, but got Obj
		//IL_0065: Expected I, but got Obj
		//IL_006d: Expected I, but got Obj
		//IL_007d: Expected Obj, but got I
		//IL_00b9: Expected Obj, but got I
		//IL_00de: Expected Obj, but got I4
		PlayerWrapperBase value;
		PlayerWrapperBase playerWrapperBase;
		PlayerWrapperBase playerWrapperBase2;
		if (m_players != null)
		{
			if (m_players.TryGetValue(a_playerId, out value))
			{
				bool flag = (object)value == null;
				playerWrapperBase = null;
				if (flag)
				{
					goto IL_0136;
				}
				nint num = (nint)typeof(PlayerWrapper_Remote);
				nint num2 = (nint)value;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v120 @ r8_v3 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Remote>)+130]");
				object obj = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v121 @ r9_v3 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+130]");
				nint num3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v120 @ r8_v3 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Remote>)+130]");
				if (num3 >= 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v121 @ r9_v3 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+C8]");
					object obj2 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v161 @ rax_v11+FFFFFFF8+v122 @ rax_v7*8]");
					bool flag2 = 0 == (nint)typeof(PlayerWrapper_Remote);
					playerWrapperBase2 = (PlayerWrapperBase)1;
					if (flag2)
					{
						goto IL_0155;
					}
				}
				playerWrapperBase2 = null;
				goto IL_0155;
			}
			return false;
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
		IL_0155:
		bool flag3 = (object)playerWrapperBase2 == null;
		playerWrapperBase = null;
		if (!flag3)
		{
			playerWrapperBase = value;
		}
		goto IL_0136;
		IL_0136:
		bool flag4 = (object)playerWrapperBase == null;
		return !flag4;
	}

	public bool IsLocalPlayer(int a_playerId)
	{
		//IL_0117: Expected I4, but got Obj
		//IL_0065: Expected I, but got Obj
		//IL_006d: Expected I, but got Obj
		//IL_007d: Expected Obj, but got I
		//IL_00b9: Expected Obj, but got I
		//IL_00de: Expected Obj, but got I4
		PlayerWrapperBase value;
		PlayerWrapperBase playerWrapperBase;
		PlayerWrapperBase playerWrapperBase2;
		if (m_players != null)
		{
			if (m_players.TryGetValue(a_playerId, out value))
			{
				bool flag = (object)value == null;
				playerWrapperBase = null;
				if (flag)
				{
					goto IL_0136;
				}
				nint num = (nint)typeof(PlayerWrapper_Local);
				nint num2 = (nint)value;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v120 @ r8_v3 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
				object obj = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v121 @ r9_v3 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+130]");
				nint num3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v120 @ r8_v3 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
				if (num3 >= 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v121 @ r9_v3 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+C8]");
					object obj2 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v161 @ rax_v11+FFFFFFF8+v122 @ rax_v7*8]");
					bool flag2 = 0 == (nint)typeof(PlayerWrapper_Local);
					playerWrapperBase2 = (PlayerWrapperBase)1;
					if (flag2)
					{
						goto IL_0155;
					}
				}
				playerWrapperBase2 = null;
				goto IL_0155;
			}
			return false;
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
		IL_0155:
		bool flag3 = (object)playerWrapperBase2 == null;
		playerWrapperBase = null;
		if (!flag3)
		{
			playerWrapperBase = value;
		}
		goto IL_0136;
		IL_0136:
		bool flag4 = (object)playerWrapperBase == null;
		return !flag4;
	}

	public unsafe bool TryGetActorIdToLocalWrapper(int a_playerId, out PlayerWrapper_Local a_wrapper)
	{
		//IL_0154: Expected I4, but got Obj
		//IL_007f: Expected I, but got Obj
		//IL_0087: Expected I, but got Obj
		//IL_0097: Expected Obj, but got I
		//IL_00d3: Expected Obj, but got I
		ref PlayerWrapper_Local reference = ref *(PlayerWrapper_Local*)null;
		if (m_players != null)
		{
			if (m_players.TryGetValue(a_playerId, out var value) && (object)value != null)
			{
				nint num = (nint)typeof(PlayerWrapper_Local);
				nint num2 = (nint)value;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v154 @ r8_v5 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
				object obj = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v151 @ r9_v4 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+130]");
				nint num3 = 0;
				Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v154 @ r8_v5 (Il2CppClass<Core.Input.Wrapper.PlayerWrapper_Local>)+130]");
				if (num3 >= 0)
				{
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v151 @ r9_v4 (Il2CppClass<Core.Input.Wrapper.PlayerWrapperBase>)+C8]");
					object obj2 = 0;
					Cpp2ILHelpers.NoteDecompilerIssue("Unmanaged memory load: [v157 @ rax_v9+FFFFFFF8+v156 @ rax_v8*8]");
					if (0 == (nint)typeof(PlayerWrapper_Local) && (object)value != null)
					{
						reference = ref *(PlayerWrapper_Local*)value;
						return true;
					}
				}
			}
			return false;
		}
		NullReferenceException ex = new NullReferenceException();
		return (byte)(int)ex != 0;
	}

	public PlayerWrapper_Local GetLocalWrapperFromLocalId(ELocalPlayerId a_localId)
	{
		List<PlayerWrapperBase> allWrappers = m_allWrappers;
		List<PlayerWrapperBase> allWrappers2 = m_allWrappers;
		List<PlayerWrapperBase>.Enumerator enumerator = default;
		while (enumerator.MoveNext())
		{
			PlayerWrapper_Local playerWrapper_Local = null;
		}
		throw null;
	}

	private void EVENT_OnOptionsChanged(EOptionsKeys a_optionsKey)
	{
		//IL_007d: Expected Obj, but got I4
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Expected Obj, but got Unknown
		//IL_00c6: Expected Obj, but got I4
		PlatformOptions options = GameOptions.Options;
		if (options.TryGetParam<OptionParam_Permission>(a_optionsKey, out var value))
		{
			PlatformOptions options2 = GameOptions.Options;
			PlayerPermissionSO source = value.Source;
			object obj = value.Permission & source.DefaultPermissions;
			object obj2 = obj - value.Permission;
			bool defaultValue = obj2 == null;
			int option = options2.GetOption(a_optionsKey, defaultValue ? 1 : 0);
			object obj3 = option - 1;
			bool a_value = obj3 == null;
			PlayerPermissionSO.OnPermissionChanged(value.Source, value.Permission, a_value);
		}
	}

	public PlayerManager()
	{
		Dictionary<int, Material[]> pingSelfMatInstPerPlayer = new Dictionary<int, Material[]>();
		m_pingSelfMatInstPerPlayer = pingSelfMatInstPerPlayer;
		m_pingDirectionMatInstPerPlayer = new Dictionary<int, Material[]>();
		m_allWrappers = new List<PlayerWrapperBase>();
		m_players = new Dictionary<int, PlayerWrapperBase>();
		m_localPlayers = new Dictionary<ELocalPlayerId, PlayerWrapper_Local>();
		LocalPlayerIds = new List<ELocalPlayerId>();
		ActiveActorIds = new List<int>();
		ActiveLocalActors = new List<PlayerWrapper_Local>();
		m_pendingPlayerRemoves = new HashSet<int>();
		OnLocalPlayerLeft = null;
		OnLocalPlayerJoined = null;
		OnPlayerLeft = null;
		OnPlayerLeaving = null;
		OnPlayerJoined = null;
		OnPlayerRequestSent = new Callback();
		OnPlayerInfoUpdated = null;
		base..ctor();
	}
}
