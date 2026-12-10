using System;
using System.Collections.Generic;
using System.IO;
using Core;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Debugging;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Networking.Messages;
using Core.Networking.Platforms;
using Core.Platform;
using Core.Serialization;
using Core.States;
using Core.Pooling;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Core.Networking.ClientNetworking, first half (pass par7, area netclientA): lifecycle, connection / network
    // registration, receive path. Translated from Recovery/isil-annotated/ClientNetworking.txt + Ghidra pseudocode.
    // Interface slots: INetwork 0 Listen, 1 Send, 2 Connect, 3 CloseConnection, 4 Close, 5 Update, 6/7 OnConnected,
    // 8/9 OnDisconnected, 10/11 OnDataReceived, 12/13 OnListenFailed, 14/15 OnSessionLost, 17 IsConnected;
    // IConnection 10 Dispose, 11 Send, 12 Receive, 13 Update; IPlatform 2 SetPlayerComponent.
    public static class P7NetClientA
    {
        const string T = "Core.Networking.ClientNetworking";

        // ================================================================ small getters / lifecycle

        [Restores(T, "ClientWarning")]
        public static void ClientWarning(string a_warning) { }

        [Restores(T, "get_IsGameInJoinableState")]
        public static bool get_IsGameInJoinableState()
        {
            return SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_FrontEnd;
        }

        // Native inlines SingletonManager<ClientNetworking>.DisposeInternal (set_Instance(null)).
        [Restores(T, "DisposeInternal")]
        public static void DisposeInternal(ClientNetworking self)
        {
            SingletonManager<ClientNetworking>.Instance = null;
            self.OnDisconnected(self.m_connection);
            SteamLobbyInfo.SteamLobbyLoader.Dispose();
        }

        [Restores(T, "DisposeOnQuitInternal")]
        public static void DisposeOnQuitInternal(ClientNetworking self)
        {
            self.OnDisconnected(self.m_connection);
        }

        [Restores(T, "OnGameExitInternal")]
        public static void OnGameExitInternal(ClientNetworking self)
        {
            self.OnDisconnected(self.m_connection);
            NetworkState.ResetOnlineClientState();
        }

        [Restores(T, "HasFailedVersion")]
        public static bool HasFailedVersion(ClientNetworking self)
        {
            return self.m_initStatus == GameInitStatus.VERSION_RESPONSE_FAIL
                || self.m_initStatus == GameInitStatus.VERSION_RESPONSE_FAIL_ACK;
        }

        [Restores(T, "InformPlayerOfDisconnect")]
        public static void InformPlayerOfDisconnect(ClientNetworking self)
        {
            if (SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Run_In)
            {
                self.DeferredDisconnect = true;
                return;
            }
            self.DoDisconnect(true);
        }

        [Restores(T, "CancelConnect")]
        public static void CancelConnect(ClientNetworking self)
        {
            if (self.m_network != null)
                self.OnDisconnected(self.m_connection);
        }

        // ================================================================ network registration

        [Restores(T, "RegisterNetwork")]
        public static void RegisterNetwork(ClientNetworking self, INetwork a_network)
        {
            a_network.OnConnected += self.OnConnected;
            a_network.OnDisconnected += self.OnDisconnected;
            a_network.OnDataReceived += self.OnReceivedData;
            a_network.OnSessionLost += self.EVENT_OnSessionLost;
        }

        [Restores(T, "DeregisterNetwork")]
        public static void DeregisterNetwork(ClientNetworking self, INetwork a_network)
        {
            a_network.OnConnected -= self.OnConnected;
            a_network.OnDisconnected -= self.OnDisconnected;
            a_network.OnDataReceived -= self.OnReceivedData;
            a_network.OnSessionLost -= self.EVENT_OnSessionLost;
            NetworkMessage.OnEndMP();
        }

        [Restores(T, "EVENT_OnSessionLost")]
        public static void EVENT_OnSessionLost(ClientNetworking self)
        {
            Log.Error(LogFilters.Network, (object)"Session lost on client - disconnecting", (UnityEngine.Object)null);
            self.OnDisconnected(self.m_connection);
        }

        [Restores(T, "OnConnected")]
        public static bool OnConnected(ClientNetworking self, IConnection a_connection)
        {
            self.m_connectionState = ConnectionState.CONNECTED;
            self.m_connection = a_connection;
            self.m_messages.Init(false);
            self.m_preUpdateMessages.Init(false);
            if (self.OnNetworkConnected != null)
                self.OnNetworkConnected.Invoke(self.m_network, self.m_connection);
            self.StartLoad();
            self.RequestCreatePlayer(ELocalPlayerId.Primary);
            return true;
        }

        [Restores(T, "RequestCreatePlayer")]
        public static void RequestCreatePlayer(ClientNetworking self, ELocalPlayerId a_id)
        {
            PlayerActorType.Component identity = default;
            PlatformController.__f_m_platform(Singleton<PlatformController>.Instance).SetPlayerComponent(a_id, ref identity);
            NetworkMessage_CreatePlayer msg = new NetworkMessage_CreatePlayer();
            msg.Identity = identity;
            NetworkMessage.SendMessage(1, NetworkMessage.MessageType.CREATE_PLAYER, msg.Serialize(), false, false, -1);
        }

        [Restores(T, "RequestDestroyPlayer")]
        public static void RequestDestroyPlayer(ClientNetworking self, int a_playerId)
        {
            NetworkMessage_DestroyPlayer msg = new NetworkMessage_DestroyPlayer();
            msg.Value = a_playerId;
            NetworkMessage.SendMessage(1, NetworkMessage.MessageType.DESTROY_PLAYER, msg.Serialize(), false, false, -1);
        }

        [Restores(T, "OnReceivedData")]
        public static void OnReceivedData(ClientNetworking self, IConnection a_connection, byte[] a_dataPacket, int a_packetLength)
        {
            if (a_connection == null || a_dataPacket == null) return;
            self.m_noDataElapsed = 0f;
            if (!a_connection.Receive(a_dataPacket, a_packetLength, out byte[] dataOut, out int lengthOut)) return;
            // approx: inlined ScopedBufferPoolRelease..ctor (stores the buffer)
            ScopedBufferPoolRelease release = default;
            ScopedBufferPoolRelease.__f_m_buffer(ref release) = dataOut;
            try
            {
                self.UpdateGameState(dataOut, lengthOut);
                self.ClearTempActorCreateData();
            }
            finally
            {
                release.Dispose();
            }
        }

        [Restores(T, "CreatePotentialNetworks")]
        public static void CreatePotentialNetworks(ClientNetworking self, ref List<INetwork> a_potentialNetworks)
        {
            a_potentialNetworks.Add(new UDPUnityNetwork());
            a_potentialNetworks.Add(new SteamRelayNetwork());
        }

        // The non-replace path passes -1, not a_playerId (native).
        [Restores(T, "AddMessage")]
        public static void AddMessage(ClientNetworking self, NetworkMessage.MessageType a_type, byte[] a_data, bool a_replaceIfExist, int a_playerId)
        {
            if (!a_replaceIfExist)
            {
                self.m_messages.AddMessage(a_type, a_data, -1);
                return;
            }
            self.m_messages.AddOrReplaceMessage(a_playerId, a_type, a_data);
        }

        [Restores(T, "ReceiveInterpTime")]
        public static void ReceiveInterpTime(ClientNetworking self, SerializerRead a_reader)
        {
            Interpolator interp = ClientNetworking.m_interpolator;
            float remote = Serializer.__f_m_br(a_reader).ReadSingle();
            interp.RemoteTime = remote;
            if (!self.m_startingRemoteTimeSet)
            {
                ClientNetworking.m_interpolator.StartingRemoteTime = ClientNetworking.m_interpolator.RemoteTime;
                ClientNetworking.m_interpolator.StartingLocalTime = Time.unscaledTime;
                self.m_startingRemoteTimeSet = true;
                return;
            }
            Interpolator ip = ClientNetworking.m_interpolator;
            float elapsedRemote = ip.RemoteTime - ip.StartingRemoteTime;
            float target = Time.unscaledTime - elapsedRemote;
            float diff = target - ClientNetworking.m_interpolator.StartingLocalTime;
            if (Mathf.Abs(diff) > 0.5f)
                target = (diff < 0f ? -1f : 1f) * 0.5f + ClientNetworking.m_interpolator.StartingLocalTime;
            ip = ClientNetworking.m_interpolator;
            ip.StartingLocalTime = (target - ip.StartingLocalTime) * 0.1f + ip.StartingLocalTime;
        }

        [Restores(T, "OnNewComp")]
        public static void OnNewComp(ClientNetworking self, int a_actorId, SerializedComponentId a_compId, IActorComponent a_prevComp, IActorComponent a_comp)
        {
            self.DecodeComponent(a_prevComp, a_comp, a_compId, a_actorId, false, false, true);
        }

        [Restores(T, "OnUpdateComp")]
        public static void OnUpdateComp(ClientNetworking self, int a_actorId, int a_parentId, SerializedComponentId a_compId, IActorComponent a_prevComp, IActorComponent a_comp)
        {
            ClientNetworking.UpdateActorHierarchy(a_actorId, a_parentId);
            self.DecodeComponent(a_prevComp, a_comp, a_compId, a_actorId, true, true, false);
        }

        [Restores(T, "ClearTempActorCreateData")]
        public static void ClearTempActorCreateData(ClientNetworking self)
        {
            self.m_localPlayersToProcess.Clear();
            self.m_remotePlayersToProcess.Clear();
            self.m_createdActors.Clear();
            self.m_pendingActorCreationHierarchy.Clear();
        }

        [Restores(T, "ReadManagerData")]
        public static void ReadManagerData(SerializerNetworkRead a_reader)
        {
            SingletonManager<Core.Calendar.CalendarManager>.Instance.Serialize(a_reader);
        }

        [Restores(T, "IsLocalPlayerOrLocalPlayerVehicle")]
        public static bool IsLocalPlayerOrLocalPlayerVehicle(ClientNetworking self, int a_actorId)
        {
            if (SingletonManager<Core.Player.PlayerManager>.Instance.IsLocalPlayer(a_actorId)) return true;
            if (!VehicleModule.Component.Components.TryGet(a_actorId, out VehicleModule.Component vehicle)) return false;
            if (vehicle.DriverActorId <= 0) return false;
            return SingletonManager<Core.Player.PlayerManager>.Instance.IsLocalPlayer(vehicle.DriverActorId);
        }

        [Restores(T, "ReadTerrainInit")]
        public static void ReadTerrainInit(ClientNetworking self, SerializerNetworkRead a_reader)
        {
            int count = 0;
            a_reader.AddInt(a_reader.Version, ref count, 0);
            Core.Level.LevelData.Level level = default;
            Core.Grids.GridManager.Grid grid = new Core.Grids.GridManager.Grid();
            for (int i = 0; i < count; i++)
            {
                level.Serialize(a_reader);
                a_reader.SerializeClass(grid);
                self.m_levelTerrainInitUpdates[level] = Core.Tools.Extensions.DictionaryExtensions.Clone(Core.Grids.GridManager.Grid.__f_m_terrainOverrides(grid), null);
            }
        }

        [Restores(T, "ReceivePreUpdateMessages")]
        public static void ReceivePreUpdateMessages(ClientNetworking self, SerializerNetworkRead a_reader)
        {
            using (ThreadSafeListPool<NetworkMessage.MessageInfo>.Get(out List<NetworkMessage.MessageInfo> messages))
            {
                if (!self.m_preUpdateMessages.Deserialize(a_reader, ref messages)) return;
                foreach (NetworkMessage.MessageInfo message in messages)
                {
                    if (self.OnMessageReceived != null) self.OnMessageReceived.Invoke(self.m_connection, message);
                }
            }
        }

        [Restores(T, "ReceiveMessages")]
        public static void ReceiveMessages(ClientNetworking self, SerializerNetworkRead a_reader)
        {
            using (ThreadSafeListPool<NetworkMessage.MessageInfo>.Get(out List<NetworkMessage.MessageInfo> messages))
            {
                if (!self.m_messages.Deserialize(a_reader, ref messages)) return;
                foreach (NetworkMessage.MessageInfo message in messages)
                {
                    if (self.OnMessageReceived != null) self.OnMessageReceived.Invoke(self.m_connection, message);
                }
            }
        }

        [Restores(T, "OnComponentRemoved")]
        public static void OnComponentRemoved(ClientNetworking self, int a_actorId, SerializedComponentId a_compId)
        {
            IActorComponent comp = NetworkingCore.SerializedComponentsScratch[(int)a_compId];
            if (comp.TryGet(a_actorId))
                comp.Remove(a_actorId);
        }

        [Restores(T, "OnDestroyActor")]
        public static void OnDestroyActor(ClientNetworking self, int a_actorId)
        {
            ClientNetworking.m_interpolator.Clear(a_actorId);
            if (!SingletonManager<ActorManager>.Instance.HasActor(a_actorId, true)) return;
            if (a_actorId >= 1 && a_actorId <= 4)
            {
                SingletonManager<Core.Player.PlayerManager>.Instance.RemovePlayer(a_actorId);
                return;
            }
            SingletonManager<ActorManager>.Instance.DestroyActor(a_actorId, false);
        }

        [Restores(T, "GetNumPendingSyncUpdates")]
        public static int GetNumPendingSyncUpdates(ClientNetworking self, int a_actorId)
        {
            int count = 0;
            if (self.m_pendingSyncActorUpdate.TryGetValue(a_actorId, out List<ClientNetworking.PendingSerializeComponent> updates))
                count = updates.Count;
            if (self.m_pendingSyncActorFlux.TryGetValue(a_actorId, out List<ClientNetworking.PendingFluxUpdate> flux))
                count += flux.Count;
            if (self.m_pendingSyncActorAnim.TryGetValue(a_actorId, out List<ClientNetworking.PendingAnimUpdate> anims))
                count += anims.Count;
            if (self.m_pendingSyncPlayerInputActions.TryGetValue(a_actorId, out List<ClientNetworking.PendingInputAction> inputs))
                count += inputs.Count;
            return count;
        }

        [Restores(T, "DecodeComponent")]
        public static void DecodeComponent(ClientNetworking self, IActorComponent a_prevComp, IActorComponent a_comp, SerializedComponentId a_compId, int a_actorId, bool a_triggerNotify, bool a_allowPending, bool a_isNew)
        {
            self.SerializeComponent(a_actorId, a_compId, a_prevComp, a_comp, a_allowPending, a_triggerNotify, a_isNew);
            if (a_compId == SerializedComponentId.NpcDef)
            {
                if (NPCDefinitionModule.Component.Components.TryGet(a_actorId, out NPCDefinitionModule.Component npcC))
                {
                    npcC.ProcessPendingDefinitions();
                    npcC.Commit(a_triggerNotify);
                }
            }
            else if (a_compId == SerializedComponentId.RPSStageModule)
            {
                if (!RPSStageModule.Component.Components.TryGet(a_actorId, out RPSStageModule.Component rpsC)) return;
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return;
                RPSStageModule module = Actor.__f_m_actorType(actor).GetModule<RPSStageModule>();
                if ((object)module == null) return;
                if (!rpsC.m_beatLoopActive)
                    module.DisableBeatLoop(a_actorId);
                else
                    module.EnableBeatLoop(a_actorId);
            }
        }

        // ================================================================ receive path

        [Restores(T, "UpdateGameState")]
        public static void UpdateGameState(ClientNetworking self, byte[] a_data, int a_length)
        {
            if (self.m_sharedReaderMainBuffer != null && self.m_sharedReaderMainBuffer.Length >= a_length)
            {
                Serializer.__f_m_ms(self.m_sharedReaderMain).Position = 0L;
            }
            else
            {
                self.m_sharedReaderMainBuffer = new byte[a_length];
                byte[] buffer = self.m_sharedReaderMainBuffer;
                self.m_sharedReaderMain = new SerializerNetworkRead(buffer, buffer.Length);
            }
            Buffer.BlockCopy(a_data, 0, self.m_sharedReaderMainBuffer, 0, a_length);
            SerializerNetworkRead reader = self.m_sharedReaderMain;
            BinaryReader br = Serializer.__f_m_br(reader);
            int packetId = br.ReadInt32();
            if (packetId == NetworkingCore.GameProtocolInitId)
            {
                byte status = br.ReadByte();
                if (status == (byte)GameInitStatus.VERSION_RESPONSE_FAIL)
                {
                    self.m_serverRequestedVersion = br.ReadString();
                    self.m_initStatus = GameInitStatus.VERSION_RESPONSE_FAIL_ACK;
                }
                else if (status == (byte)GameInitStatus.READY)
                {
                    self.m_initStatus = GameInitStatus.READY;
                }
                return;
            }
            self.m_initStatus = GameInitStatus.READY;
            if (packetId <= self.m_serverPacketId) return;
            self.m_connection.HasReceivedFirstPacket = true;
            uint bitmap;
            int diff;
            if (self.m_serverPacketId >= 0 && (diff = packetId - self.m_serverPacketId) < 32)
                bitmap = (self.m_serverPacketRecvBitmap << diff) | (1u << ((diff - 1) & 31));
            else
                bitmap = 0u;
            self.m_serverPacketRecvBitmap = bitmap;
            self.m_serverPacketId = packetId;
            int prevServerPacketId = br.ReadInt32();
            if (prevServerPacketId > self.m_prevServerPacketId)
            {
                self.m_prevServerPacketId = prevServerPacketId;
            }
            else if (prevServerPacketId < self.m_prevServerPacketId)
            {
                Log.Error(LogFilters.Network, (object)string.Format("Error - previous server packet id, is less than a previous packet? {0} less than {1}",
                    prevServerPacketId, self.m_prevServerPacketId), (UnityEngine.Object)null);
                return;
            }
            int acked = br.ReadInt32();
            uint ackBitmap = br.ReadUInt32();
            if (acked > self.m_ackedClientPacketId)
            {
                self.m_ackedClientPacketId = acked;
                self.m_latency.OnPacketAcked(acked);
            }
            self.m_messages.OnPacketAcked(acked, ackBitmap);
            self.ReceiveInterpTime(reader);
            self.ReceiveInitData(reader);
            // native inlines ReadManagerData here
            SingletonManager<Core.Calendar.CalendarManager>.Instance.Serialize(reader);
            self.ReceivePreUpdateMessages(reader);
            self.DeserializePlayerInputAction(reader);
            self.NetworkComps.DeserializeUpdates(reader);
            self.ReceiveMessages(reader);
            NetworkComponents comps = self.NetworkComps;
            BinaryReader br2 = Serializer.__f_m_br(reader);
            int destroyed = br2.ReadInt32();
            for (int i = 0; i < destroyed; i++)
            {
                int actorId = br2.ReadInt32();
                if (SingletonManager<ActorManager>.Instance.HasActor(actorId, true))
                    comps.OnActorDestroyed.Invoke(actorId);
            }
        }

        // Only the first server packet (id 0) carries init data.
        [Restores(T, "ReceiveInitData")]
        public static void ReceiveInitData(ClientNetworking self, SerializerNetworkRead a_reader)
        {
            if (self.m_serverPacketId != 0) return;
            Core.Level.WorldData world = null;
            Core.Level.LevelData level = null;
            a_reader.AddSO(a_reader.Version, ref world, null);
            a_reader.AddSO(a_reader.Version, ref level, null);
            string townName = Serializer.__f_m_br(a_reader).ReadString();
            Core.Managers.Common.RuntimeManager runtime = SingletonManager<Core.Managers.Common.RuntimeManager>.Instance;
            // approx: native evaluates SingletonManager<LocalizationManager>.Instance here and only null-checks it (NRE when null)
            if ((object)SingletonManager<Core.Localization.LocalizationManager>.Instance == null) throw new NullReferenceException();
            runtime.m_townName = townName; // native inlines set_TownName
            // native inlines ReadTerrainInit here
            int count = 0;
            a_reader.AddInt(a_reader.Version, ref count, 0);
            Core.Grids.GridManager.Grid grid = new Core.Grids.GridManager.Grid();
            Core.Level.LevelData.Level terrainLevel = default;
            for (int i = 0; i < count; i++)
            {
                terrainLevel.Serialize(a_reader);
                a_reader.SerializeClass(grid);
                self.m_levelTerrainInitUpdates[terrainLevel] = Core.Tools.Extensions.DictionaryExtensions.Clone(Core.Grids.GridManager.Grid.__f_m_terrainOverrides(grid), null);
            }
            int length = Serializer.__f_m_br(a_reader).ReadInt32();
            byte[] runtimeBytes = Serializer.__f_m_br(a_reader).ReadBytes(length);
            SingletonManager<Core.Sim.SimManager>.Instance.Init(world.m_simConfigClientNetwork);
            Core.Level.GameModeData.Instance mode = GameState_Run_In.GetActiveGameMode();
            Core.Level.GameModeData.Instance.__f_m_activeWorldData(mode) = world;
            Core.Level.GameModeData.Instance.__f_m_primaryLevelData(mode) = world.m_startingLevel;
            SingletonManager<Core.GameData.GameDataManager>.Instance.SetWorldData(world);
            SingletonManager<Core.Managers.Common.RuntimeManager>.Instance.LoadingWorld = world;
            world.Init(false, level);
            Core.Sim.Systems.Agenda.IAgendaSystem.Get.ReadHostData(a_reader);
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData(out ActorInfoRuntimeData actorInfo);
            actorInfo.ReadHostData(a_reader);
            SingletonManager<Core.Managers.Common.RuntimeManager>.Instance.ReadNetworkSerialize(runtimeBytes);
        }

        [Restores(T, "DeserializePlayerInputAction")]
        public static void DeserializePlayerInputAction(ClientNetworking self, SerializerNetworkRead a_reader)
        {
            while (true)
            {
                int actorId = Serializer.__f_m_br(a_reader).ReadInt32();
                if (actorId == 0) return;
                // native inlines BinaryExtensions.ReadSO<PlayerInputAction>
                BinaryReader br = Serializer.__f_m_br(a_reader);
                int index = br.ReadInt32();
                Core.Actors.InputActions.PlayerInputAction action =
                    SingletonManager<Core.Assets.AssetManager>.Instance.GetSOByNetworkIndex<Core.Actors.InputActions.PlayerInputAction>(index, null);
                if (!self.m_syncActorUpdates.Contains(actorId))
                {
                    Core.Player.PlayerInputSubManager.Instance.StartInputAction(actorId, action);
                    continue;
                }
                Interpolator interp = ClientNetworking.m_interpolator;
                float serverTime = interp.RemoteTime - interp.StartingRemoteTime;
                if (self.m_pendingEndSyncUpdate.Contains(actorId)) serverTime = 0f;
                ClientNetworking.PendingInputAction pending = new ClientNetworking.PendingInputAction
                {
                    PlayerInputAction = action,
                    ServerTime = serverTime
                };
                // native inlines DictionaryExtensions.CreateAndAdd
                Dictionary<int, List<ClientNetworking.PendingInputAction>> dict = self.m_pendingSyncPlayerInputActions;
                if (dict.TryGetValue(actorId, out List<ClientNetworking.PendingInputAction> list))
                {
                    list.Add(pending);
                }
                else
                {
                    list = new List<ClientNetworking.PendingInputAction>();
                    list.Add(pending);
                    dict[actorId] = list;
                }
            }
        }

        // ================================================================ disconnect

        [Restores(T, "DoDisconnect")]
        public static void DoDisconnect(ClientNetworking self, bool a_updateGameState)
        {
            self.DeferredDisconnect = false;
            if (GameManager.IsQuitting) return;
            Core.Localization.LocalizedString text;
            if (self.m_initStatus == GameInitStatus.VERSION_RESPONSE_FAIL || self.m_initStatus == GameInitStatus.VERSION_RESPONSE_FAIL_ACK)
            {
                Log.Error(LogFilters.Network, (object)("Disconnected - server expected game version " + self.m_serverRequestedVersion + ", not " + Application.version), (UnityEngine.Object)null);
                text = new Core.Localization.LocalizedString("UI/MP/Prompts/Disconnected_VersionMismatch");
                text.SetParameter("clientversion", Application.version ?? "");
                text.SetParameter("hostversion", self.m_serverRequestedVersion ?? "");
            }
            else if (self.m_disconnectReason == NetworkMessage_Disconnect.DisconnectReason.FULL)
            {
                text = new Core.Localization.LocalizedString("UI/MP/Prompts/Disconnected_Full");
            }
            else
            {
                text = new Core.Localization.LocalizedString("UI/MP/Prompts/Disconnected");
            }
            if (SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_FrontEnd) return;
            IState state = SingletonManager<GameManager>.Instance.StateMachine.CurrentState;
            if (state is GameState_Run || state is GameState_Cinematic || state is GameState_Pause || state is GameState_WhatsNew)
            {
                Core.UI.Menus.Prompt.UIMenu_Prompt.CreateAlert(text, null);
                if (a_updateGameState)
                    SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_Run_Out>();
                return;
            }
            if (SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Load_Multiplayer)
            {
                Core.UI.Menus.Prompt.UIMenu_Prompt.CreateAlert(text, null);
                if (a_updateGameState)
                    SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_Load_Multiplayer_Disconnecting>();
                return;
            }
            if (SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Run_In)
            {
                Core.UI.Menus.Prompt.UIMenu_Prompt.CreateAlert(text, null);
                if (a_updateGameState)
                    SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_FrontEnd>();
            }
        }

        // 0x180951390 (read from the disassembly; the ISIL dump is truncated).
        [Restores(T, "OnDisconnected")]
        public static void OnDisconnected(ClientNetworking self, IConnection a_connection)
        {
            self.m_connectionState = ConnectionState.DISCONNECTED;
            UnityEngine.CrashReportHandler.CrashReportHandler.SetUserMetadata("network_lobby_id", "");
            if (self.m_network != null)
            {
                if (self.OnNetworkDisconnecting != null)
                    self.OnNetworkDisconnecting.Invoke(self.m_network, a_connection);
                // approx: native inlines CallbackBase<T>.RemoveListener (m_listeners?.Remove)
                self.NetworkComps.OnUpdateComponent.RemoveListener(self.OnUpdateComp);
                self.NetworkComps.OnActorDestroyed.RemoveListener(self.OnDestroyActor);
                self.NetworkComps.OnComponentRemoved.RemoveListener(self.OnComponentRemoved);
                self.NetworkComps.OnNewActor.RemoveListener(self.OnNewActor);
                self.NetworkComps.OnNewComponent.RemoveListener(self.OnNewComp);
                self.NetworkComps.OnPreInitNewActors.RemoveListener(self.OnPreInitNewActors);
                self.NetworkComps.OnPostInitNewActors.RemoveListener(self.OnPostInitNewActors);
                NetworkMessage.StopListeningOnClient<NetworkMessage_Disconnect>(NetworkMessage.MessageType.DISCONNECT, self.EVENT_OnDisconnect);
                NetworkMessage.StopListeningOnClient<NetworkMessage_Disconnect>(NetworkMessage.MessageType.DISCONNECT_ACK, self.EVENT_OnDisconnectAck);
                NetworkMessage.StopListeningOnClient<NetworkMessage_Disconnect>(NetworkMessage.MessageType.DISCONNECT_CONFIRM, self.EVENT_OnDisconnectConfirm);
                NetworkMessage.StopListeningOnClient<NetworkMessage_Disconnect>(NetworkMessage.MessageType.DISCONNECT_CONFIRM_ACK, self.EVENT_OnDisconnectConfirmAck);
                NetworkMessage.StopListeningOnClient<NetworkMessage_AnimEvent_Bind>(NetworkMessage.MessageType.ANIM_EVENT_BIND, self.EVENT_OnAnimEventBind);
                NetworkMessage.StopListeningOnClient<NetworkMessage_AnimEvent_BindAtTime>(NetworkMessage.MessageType.ANIM_EVENT_BIND_AT_TIME, self.EVENT_OnAnimEventBindAtTime);
                NetworkMessage.StopListeningOnClient<NetworkMessage_AnimEvent_EndAction>(NetworkMessage.MessageType.ANIM_EVENT_END, self.EVENT_OnAnimEventEnd);
                NetworkMessage.StopListeningOnClient<NetworkMessage_AnimEvent_ClearAll>(NetworkMessage.MessageType.ANIM_EVENT_CLEAR_ALL, self.EVENT_OnAnimEventClear);
                NetworkMessage.StopListeningOnClient<NetworkMessage_Flux>(NetworkMessage.MessageType.FLUX, self.EVENT_OnFlux);
                NetworkMessage.StopListeningOnClient<NetworkMessage_Terrain>(NetworkMessage.MessageType.CELL_TERRAIN_UPDATED, self.EVENT_OnTerrain);
                NetworkMessage.StopListeningOnClient<Core.Cinematics.NetworkMessage_Cinematic>(NetworkMessage.MessageType.CINEMATIC,
                    SingletonManager<Core.Managers.Common.CinematicManager>.Instance.Network_OnCinematic);
                NetworkMessage.StopListeningOnClient<NetworkMessage_CreatePlayer>(NetworkMessage.MessageType.CREATE_PLAYER_FAILED, self.EVENT_OnCreatePlayerFailed);
                NetworkMessage.StopListeningOnClient<NetworkMessage_SpawnPFX>(NetworkMessage.MessageType.SPAWN_PFX, Core.Visuals.PFXHelper.Network_OnTrigger);
                NetworkMessage.StopListeningOnClient<Core.UI.Menus.RPS.NetworkMessage_RPSBegin>(NetworkMessage.MessageType.RPS_BEGIN, Core.UI.Menus.RPS.NetworkMessage_RPSBegin.Network_OnTrigger);
                NetworkMessage.StopListeningOnClient<NetworkMessage_BeginSyncActorUpdate>(NetworkMessage.MessageType.BEGIN_SYNC_ACTOR_UPDATE, self.EVENT_OnBeginSyncActorUpdate);
                NetworkMessage.StopListeningOnClient<NetworkMessage_EndSyncActorUpdate>(NetworkMessage.MessageType.END_SYNC_ACTOR_UPDATE, self.EVENT_OnEndSyncActorUpdate);
                NetworkMessage.StopListeningOnClient<NetworkMessage_VehicleHit>(NetworkMessage.MessageType.VEHICLE_HIT_BEGIN, self.EVENT_OnVehicleHit);
                NetworkMessage.StopListeningOnClient<NetworkMessage_VehicleHitComplete_ServerAck>(NetworkMessage.MessageType.VEHICLE_HIT_COMPLETE_SERVER_ACK, self.EVENT_OnVehicleHitComplete);
                NetworkMessage.StopListeningOnClient<NetworkMessage_MaintenanceState>(NetworkMessage.MessageType.MAINTENANCE_STATE, self.EVENT_OnMaintenanceState);
                NetworkMessage.StopListeningOnClient<NetworkMessage_TeleportToInterpSnapshot>(NetworkMessage.MessageType.TELEPORT_TO_INTERP_SNAPSHOT, self.EVENT_OnTeleportToInterpSnapshot);
                Core.Events.GlobalEvents.OnZoneCellModified.RemoveListener(Core.Zones.ZoneUtils.OnZoneCellModified_CLIENT);
                self.DeregisterNetwork(self.m_network);
                self.m_network.Close();
                self.m_network = null;
                if (self.OnNetworkDisconnected != null)
                    self.OnNetworkDisconnected.Invoke();
                Core.Saving.LoadSaveManager loadSave = SingletonManager<Core.Saving.LoadSaveManager>.Instance;
                loadSave.m_startAutosave = false;
                loadSave.ClearCanDoOnExitAutoSave();
                // native inlines InformPlayerOfDisconnect here
                if (SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Run_In)
                    self.DeferredDisconnect = true;
                else
                    self.DoDisconnect(true);
            }
            self.m_pendingSyncActorUpdate.Clear();
            self.m_pendingSyncActorFlux.Clear();
            self.m_pendingSyncActorAnim.Clear();
            self.m_pendingEndSyncUpdate.Clear();
            self.m_syncActorUpdates.Clear();
            self.m_pendingSyncPlayerInputActions.Clear();
            self.m_sendEverything = null;
            self.m_connection = null;
            self.m_sharedReaderMainBuffer = null;
            self.m_sharedReaderMain = null;
            Singleton<BufferPool>.Instance.FreeMemory();
            NetworkState.EndOnlineCoop();
        }

        // ================================================================ actor creation / hierarchy

        [Restores(T, "UpdateActorHierarchy")]
        public static void UpdateActorHierarchy(int actorId, int parentId)
        {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) return;
            int currentParent = Actor.__f_m_parentId(actor);
            if (currentParent == parentId) return;
            if (currentParent != 0)
            {
                Actor.DetachChild(actorId, false, false);
                ClientNetworking.m_interpolator.Clear(actorId);
            }
            if (parentId == 0) return;
            if (!SingletonManager<ActorManager>.Instance.HasActor(parentId, true)) return;
            bool isStage = Core.Actors.ActionStage.ActionStageActorType.Component.Components.Has(parentId);
            bool isVehicle = actorId >= 1 && actorId <= 4 && VehicleModule.Component.Components.Has(parentId);
            Actor.AddChild(parentId, actorId, true, isStage, isVehicle || isStage);
            ClientNetworking.m_interpolator.Clear(actorId);
            if (!VehicleModule.Component.Components.Has(parentId)) return;
            if (MoveableModule.Component.Components.TryGet(parentId, out MoveableModule.Component moveC))
            {
                moveC.ClearMovement();
                moveC.Commit(true);
            }
            if (!isVehicle) return;
            if (!PositionModule.Component.Components.TryGet(parentId, out PositionModule.Component parentPos)) return;
            // native inlines LevelData.Level == (LevelIndex compare)
            ref PositionModule.Component.LevelPosition parentLevelPos = ref PositionModule.Component.__f_m_levelPosition(ref parentPos);
            if (PositionModule.Component.LevelPosition.__f_m_level(ref parentLevelPos).LevelIndex != SingletonManager<Core.Grids.GridManager>.Instance.Limbo.LevelIndex) return;
            if (!PositionModule.Component.Components.TryGet(actorId, out PositionModule.Component childPos)) return;
            PositionModule.Component.SetPosition(parentId, PositionModule.Component.__f_m_levelPosition(ref childPos), true, false, false);
        }

        [Restores(T, "OnPreInitNewActors")]
        public static void OnPreInitNewActors(ClientNetworking self)
        {
            foreach (KeyValuePair<int, HashSet<int>> pair in self.m_pendingActorCreationHierarchy)
            {
                int parentId = pair.Key;
                foreach (int childId in pair.Value)
                {
                    if (SingletonManager<ActorManager>.Instance.HasActor(childId, true))
                        Actor.DetachChild(childId, false, false);
                    Actor.SetHierarchy(parentId, childId);
                }
            }
            foreach (Actor actor in self.m_createdActors)
                SingletonManager<ActorManager>.Instance.InitLoadedActor(actor);
        }

        [Restores(T, "OnNewActor")]
        public static void OnNewActor(ClientNetworking self, Actor a_actor, bool a_isLocalPlayer, bool a_isInterp)
        {
            if (SingletonManager<ActorManager>.Instance.HasActor(Actor.__f_m_id(a_actor), true)) return;
            if (Actor.__f_m_children(a_actor) != null)
            {
                foreach (int childId in Actor.__f_m_children(a_actor))
                {
                    // native inlines DictionaryExtensions.CreateAndAdd<int, int> (HashSet overload)
                    Dictionary<int, HashSet<int>> pending = self.m_pendingActorCreationHierarchy;
                    int parentId = Actor.__f_m_id(a_actor);
                    if (pending.TryGetValue(parentId, out HashSet<int> set))
                    {
                        set.Add(childId);
                    }
                    else
                    {
                        set = new HashSet<int>();
                        set.Add(childId);
                        pending[parentId] = set;
                    }
                }
            }
            if (Actor.__f_m_parentId(a_actor) > 0)
                Core.Tools.Extensions.DictionaryExtensions.CreateAndAdd(self.m_pendingActorCreationHierarchy, Actor.__f_m_parentId(a_actor), Actor.__f_m_id(a_actor));
            Actor.__f_m_parentId(a_actor) = 0;
            if (Actor.__f_m_children(a_actor) != null)
                Actor.__f_m_children(a_actor).Clear();
            a_actor.IsInterpActor = a_isInterp;
            ActorManager actorManager = SingletonManager<ActorManager>.Instance;
            actorManager.AddActor(a_actor);
            actorManager.AddActorComponent(Actor.__f_m_actorType(a_actor), Actor.__f_m_id(a_actor));
            if (a_isLocalPlayer)
                self.m_localPlayersToProcess.Add(Actor.__f_m_id(a_actor));
            else if (Actor.__f_m_id(a_actor) >= 1 && Actor.__f_m_id(a_actor) <= 4)
                self.m_remotePlayersToProcess.Add(Actor.__f_m_id(a_actor));
            self.m_createdActors.Add(a_actor);
        }

        [Restores(T, "OnPostInitNewActors")]
        public static void OnPostInitNewActors(ClientNetworking self)
        {
            foreach (Actor actor in self.m_createdActors)
            {
                actor.TryAddToGrid(actor);
                actor.RegisterEventListeners();
            }
            foreach (int actorId in self.m_localPlayersToProcess)
                SingletonManager<Core.Player.PlayerManager>.Instance.RegisterClientPlayer(actorId);
            foreach (int actorId in self.m_remotePlayersToProcess)
            {
                Core.Player.PlayerManager playerManager = SingletonManager<Core.Player.PlayerManager>.Instance;
                PlayerActorType.Component playerC = PlayerActorType.Component.Components.Get(actorId);
                playerManager.GetOrCreateRemoteWrapper(actorId, ref playerC);
            }
            if (self.m_serverPacketId > 0)
            {
                foreach (Actor actor in self.m_createdActors)
                {
                    ActorManager actorManager = SingletonManager<ActorManager>.Instance;
                    if (actorManager.OnActorCreated != null)
                        actorManager.OnActorCreated.Invoke(actor);
                }
            }
            self.ClearTempActorCreateData();
        }

        [Restores(T, "ProcessTerrainOverrides")]
        public static void ProcessTerrainOverrides(ClientNetworking self)
        {
            if (self.m_levelTerrainInitUpdates.Count <= 0) return;
            using (ThreadSafeListPool<Core.Level.LevelData.Level>.Get(out List<Core.Level.LevelData.Level> processed))
            {
                foreach (KeyValuePair<Core.Level.LevelData.Level, Dictionary<int, Core.Level.TerrainType>> pair in self.m_levelTerrainInitUpdates)
                {
                    Core.Level.LevelData.Level level = pair.Key;
                    Core.Grids.GridManager.Grid grid = SingletonManager<Core.Grids.GridManager>.Instance.m_indexToGrid[level];
                    if (grid == null) continue;
                    foreach (KeyValuePair<int, Core.Level.TerrainType> cell in pair.Value)
                        grid.SetCellTerrainType(cell.Value, cell.Key, true, true);
                    processed.Add(level);
                }
                foreach (Core.Level.LevelData.Level level in processed)
                    self.m_levelTerrainInitUpdates.Remove(level);
            }
        }

        // Called every frame from DoLateUpdate (netclientB).
        [Restores(T, "UpdatePendingSyncActorUpdates")]
        public static void UpdatePendingSyncActorUpdates(ClientNetworking self)
        {
            foreach (KeyValuePair<int, List<ClientNetworking.PendingInputAction>> pair in self.m_pendingSyncPlayerInputActions)
            {
                int actorId = pair.Key;
                List<ClientNetworking.PendingInputAction> list = pair.Value;
                if (!SingletonManager<ActorManager>.Instance.HasActor(actorId, true)) { list.Clear(); continue; }
                for (int i = 0; i < list.Count; i++)
                {
                    ClientNetworking.PendingInputAction pending = list[i];
                    if (ClientNetworking.m_interpolator.GetRenderTime() < pending.ServerTime) continue;
                    Core.Player.PlayerInputSubManager.Instance.StartInputAction(actorId, pending.PlayerInputAction);
                    list.RemoveAt(i--);
                }
            }
            foreach (KeyValuePair<int, List<ClientNetworking.PendingSerializeComponent>> pair in self.m_pendingSyncActorUpdate)
            {
                int actorId = pair.Key;
                List<ClientNetworking.PendingSerializeComponent> list = pair.Value;
                if (!SingletonManager<ActorManager>.Instance.HasActor(actorId, true)) { list.Clear(); continue; }
                for (int i = 0; i < list.Count; i++)
                {
                    ClientNetworking.PendingSerializeComponent pending = list[i];
                    if (ClientNetworking.m_interpolator.GetRenderTime() < pending.ServerTime) continue;
                    SerializerNetworkRead reader = new SerializerNetworkRead(pending.Bytes);
                    Type compType = NetworkingCore.SerializedComponentsScratch[(int)pending.CompId].GetType();
                    IActorComponent prevComp = Core.Types.ComponentCache.Get(compType);
                    prevComp.TryGet(actorId);
                    IActorComponent comp = Core.Types.ComponentCache.Get(compType);
                    comp.TryGet(actorId);
                    ((IChildSerializer)comp).Serialize(reader);
                    self.SerializeComponent(actorId, pending.CompId, prevComp, comp, false, true, false);
                    list.RemoveAt(i--);
                }
            }
            foreach (KeyValuePair<int, List<ClientNetworking.PendingFluxUpdate>> pair in self.m_pendingSyncActorFlux)
            {
                int actorId = pair.Key;
                List<ClientNetworking.PendingFluxUpdate> list = pair.Value;
                if (!SingletonManager<ActorManager>.Instance.HasActor(actorId, true)) { list.Clear(); continue; }
                for (int i = 0; i < list.Count; i++)
                {
                    ClientNetworking.PendingFluxUpdate pending = list[i];
                    if (ClientNetworking.m_interpolator.GetRenderTime() < pending.ServerTime) continue;
                    Core.Sim.Systems.FluxSystem.DoFlux(pending.FluxOperator, actorId, false, false);
                    list.RemoveAt(i--);
                }
            }
            foreach (KeyValuePair<int, List<ClientNetworking.PendingAnimUpdate>> pair in self.m_pendingSyncActorAnim)
            {
                int actorId = pair.Key;
                List<ClientNetworking.PendingAnimUpdate> list = pair.Value;
                if (!SingletonManager<ActorManager>.Instance.HasActor(actorId, true)) { list.Clear(); continue; }
                for (int i = 0; i < list.Count; i++)
                {
                    ClientNetworking.PendingAnimUpdate pending = list[i];
                    if (ClientNetworking.m_interpolator.GetRenderTime() < pending.ServerTime) continue;
                    if (ActorEventModule.Component.Components.TryGet(actorId, out ActorEventModule.Component eventC))
                    {
                        eventC.BindNewAction(pending.Event, pending.CustomFadeValue, pending.PushState);
                        eventC.Commit(true);
                    }
                    list.RemoveAt(i--);
                }
            }
            for (int i = 0; i < self.m_pendingEndSyncUpdate.Count; i++)
            {
                int actorId = self.m_pendingEndSyncUpdate[i];
                if (self.GetNumPendingSyncUpdates(actorId) != 0) continue;
                NetworkMessage_EndSyncActorUpdate msg = new NetworkMessage_EndSyncActorUpdate();
                msg.Value = actorId;
                INetworkMessage.SendToServer(NetworkMessage.MessageType.END_SYNC_ACTOR_UPDATE, msg, false, -1);
                self.m_pendingEndSyncUpdate.RemoveAt(i--);
                self.m_syncActorUpdates.Remove(actorId);
            }
        }
    }
}
