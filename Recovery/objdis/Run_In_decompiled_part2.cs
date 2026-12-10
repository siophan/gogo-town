// Decompiled drafts (part 2) of Core.States.GameState_Run_In native methods.
// Source: Recovery/objdis/Run_In_all.txt (GameAssembly.dll, x64 il2cpp).
// Written as if inside `class GameState_Run_In`. il2cpp boilerplate (metadata init,
// class-init checks, write barriers, null/bounds throws) omitted.

// ---------------------------------------------------------------------------
// BeginGame() @ 0x1808ae3e0
// External calls:
//   SingletonManager<RuntimeManager>.Instance (stub 0x18000c160), Core.Utils.Callback.Invoke()
//   Singleton<SerializationManager>.Instance, SerializationManager.SerializedReadVersion (inlined field read)
//   Core.Serialization.RepairOperations.TryRepairTutorial()
//   SingletonManager<ClientNetworking>.Instance, ClientNetworking.DeferredDisconnect, ClientNetworking.DoDisconnect(bool)
//   Core.Transitions.Subways.SubwayManager.InitSubways()
//   new List<int>(), ActionMapModule.Components (get, 0x1807bb880), ComponentCollection<ActionMapModule.Component>.GetActors(List<int>)
//   List<int>.GetEnumerator / Enumerator.MoveNext / Current / Dispose
//   ComponentCollection<ActionMapModule.Component>.Get(int), ActionMapModule.Component.ResumePendingAction(),
//   ComponentCollection<ActionMapModule.Component>.Commit(Component, bool)
//   SingletonManager<StoryManager>.Instance (stub 0x180011db0), StoryManager.ResumeRootStory(),
//   StoryManager.BeginRootStory(Story), StoryManager.Begin(Story, IStoryOwner, int)
//   SingletonManager<PlayerManager>.Instance, PlayerManager.LocalPrimaryPlayer (get), PlayerManager.LocalPrimaryPlayerWrapper (inlined)
//   CustomisationSequenceHelper.IsOnCustomisationLevel(int), CustomisationSequenceHelper.GetCustomisationRotation(),
//   CustomisationSequenceHelper.OpenMenu(int)
//   GameModeData.ExpectedWorldData (get), GameModeData.ExpectedPrimaryLevel (get)
//   RotationModule.Component.SetRotation(int, Quaternion)
//   SingletonManager<GameManager>.Instance, GameManager.StateMachine, MonoStateMachine.CurrentState,
//   MonoStateMachine.SetState<GameState_Run>(), MonoStateMachine.SetState<GameState_Run_Out>()
//   SingletonManager<LoadSaveManager>.Instance, LoadSaveManager.ClearCanDoOnExitAutoSave()
//   SingletonManager<UIManager>.Instance, UIManager.OpenForAll<UIMenu_ChatHUD>(bool)
//   new NetworkMessage_PlayerFullyLoaded(), INetworkMessage.Serialize() (interface slot 0),
//   NetworkMessage.SendMessage(int, MessageType, byte[], bool, bool, int)
//   SingletonManager<GridManager>.Instance, GridManager[ELocalPlayerId] (get_Item), Grid2D.Level, GridManager.Customisation
//   SingletonManager<AudioManager>.Instance, AudioManager.GetRadio()/m_radio, AudioManager.CustomisationStation,
//   AudioManager.MusicFadeInTime, Radio.FadeInCustomStation(RadioStationBase, float)
//   Core.Networking.NetworkState.IsOnlineCoopClient (get)
//   SingletonManager<AchievementManager>.Instance (stub 0x180025770), AchievementManager.TriggerUnlocks(int)
// ---------------------------------------------------------------------------
private void BeginGame()
{
    // 0x1808ae5f6..0x1808ae616: writes RuntimeState (+0x60) = 2 (Ready), then invokes OnRuntimeStateReady (+0x68) if non-null.
    // UNSURE: 0x1808ae604 - this is most likely the inlined body of RuntimeManager.SetRuntimeStateReady():
    //   RuntimeState = ERuntimeState.Ready; OnRuntimeStateReady?.Invoke();
    SingletonManager<RuntimeManager>.Instance.SetRuntimeStateReady();

    if (!m_isNewGame)
    {
        // 0x1808ae657: cmpl $0x67, 0x34(SerializationManager) -> m_serializerReadVersion < 103
        if (Singleton<SerializationManager>.Instance.SerializedReadVersion < 103)
        {
            RepairOperations.TryRepairTutorial();
        }
    }

    if (SingletonManager<ClientNetworking>.Instance.DeferredDisconnect)
    {
        SingletonManager<ClientNetworking>.Instance.DoDisconnect(false);
        SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_Run_Out>();
        return;
    }

    SubwayManager.InitSubways();

    List<int> actors = new List<int>();
    ActionMapModule.Components.GetActors(actors);
    foreach (int actorId in actors)
    {
        // UNSURE: 0x1808ae819 / 0x1808ae8f7 - inside the loop the collection is read directly from the static
        // field ActionMapModule.Component.Components (the ActionMapModule.Components getter got inlined);
        // source probably used ActionMapModule.Components here as well.
        ActionMapModule.Component component = ActionMapModule.Components.Get(actorId);
        component.ResumePendingAction();
        ActionMapModule.Components.Commit(component, true);
    }

    if (!m_isNewGame)
    {
        SingletonManager<StoryManager>.Instance.ResumeRootStory();
    }
    else if (!CustomisationSequenceHelper.IsOnCustomisationLevel(SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayer.Id))
    {
        // UNSURE: 0x1808aea40 - reads WorldData+0x90 (private m_startingLevelStory); public accessor is likely MainStory (inlined).
        SingletonManager<StoryManager>.Instance.BeginRootStory(GameModeData.ExpectedWorldData.MainStory);
        // LevelData+0xB8 = m_triggerStoryOnEnter (TriggerStoryOnEnter getter inlined)
        SingletonManager<StoryManager>.Instance.Begin(GameModeData.ExpectedPrimaryLevel.TriggerStoryOnEnter, null, -1);
    }
    else
    {
        int playerId = SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayer.Id;
        RotationModule.Component.SetRotation(playerId, CustomisationSequenceHelper.GetCustomisationRotation());
    }

    // 0x1808aeb2f..0x1808aeb61: isinst check of StateMachine.CurrentState against GameState_Cinematic (null -> not cinematic)
    if (!(SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Cinematic))
    {
        SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_Run>();
    }

    SingletonManager<LoadSaveManager>.Instance.ClearCanDoOnExitAutoSave();
    SingletonManager<UIManager>.Instance.OpenForAll<UIMenu_ChatHUD>(true);

    // 0x1808aebc4..0x1808aec54: allocate message (empty ctor inlined), call INetworkMessage slot 0 (Serialize) via
    // interface dispatch stub 0x180032af0, then NetworkMessage.SendMessage(1, 0x83, bytes, false, false, -1).
    // MessageType 0x83 = 131 = PLAYER_FULLY_LOADED.
    // UNSURE: 0x1808aec54 - this shape matches an inlined
    //   INetworkMessage.SendToServer(NetworkMessage.MessageType.PLAYER_FULLY_LOADED, new NetworkMessage_PlayerFullyLoaded())
    // (actorId 1 = server, preUpdate=false, replaceIfExist=false, playerId=-1). Kept as the literal call.
    INetworkMessage fullyLoadedMsg = new NetworkMessage_PlayerFullyLoaded();
    NetworkMessage.SendMessage(1, NetworkMessage.MessageType.PLAYER_FULLY_LOADED, fullyLoadedMsg.Serialize(), false, false, -1);

    ELocalPlayerId localId = SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayerWrapper.LocalId;
    // UNSURE: 0x1808aecd3 - compares Grid.Level (Grid2D+0x10) with GridManager.Customisation (+0xE0) as raw ints;
    // source may be `==` via Level's implicit int conversion or an inlined Level.Equals.
    if (SingletonManager<GridManager>.Instance[localId].Level == SingletonManager<GridManager>.Instance.Customisation)
    {
        CustomisationSequenceHelper.OpenMenu(SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayer.Id);
        // AudioManager+0xB0 = m_radio (GetRadio() inlined), +0x90 CustomisationStation, +0x98 m_musicFadeInTime (MusicFadeInTime inlined)
        SingletonManager<AudioManager>.Instance.GetRadio().FadeInCustomStation(
            SingletonManager<AudioManager>.Instance.CustomisationStation,
            SingletonManager<AudioManager>.Instance.MusicFadeInTime);
    }

    if (NetworkState.IsOnlineCoopClient)
    {
        SingletonManager<AchievementManager>.Instance.TriggerUnlocks(SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayer.Id);
    }
}

// ---------------------------------------------------------------------------
// GetPlayerSpawn(LevelData.Level a_startingLevel) @ 0x1808aee40   (static; returns via hidden buffer)
// External calls:
//   new List<Actor>(), SingletonManager<ActorManager>.Instance (inlined),
//   ActorManager.GetActorsWithTag(ref List<Actor>, params EActorTag[])
//   List<Actor>.GetEnumerator / Enumerator.MoveNext / Current / Dispose
//   PositionModule.Components (inlined static read), ComponentCollection<PositionModule.Component>.Get(int)
//   Actor.Id, PositionModule.Component.Position / Level (inlined field reads)
//   UnityEngine.Vector3.zero, PositionModule.Component.LevelPosition(Vector3, LevelData.Level) ctor (inlined)
// ---------------------------------------------------------------------------
public static PositionModule.Component.LevelPosition GetPlayerSpawn(LevelData.Level a_startingLevel)
{
    List<Actor> spawns = new List<Actor>();
    // 0x1808aefc1: new EActorTag[1] { 3 } -> EActorTag.PlayerSpawn ; r9 = 0 (method info)
    SingletonManager<ActorManager>.Instance.GetActorsWithTag(ref spawns, EActorTag.PlayerSpawn);

    foreach (Actor actor in spawns)
    {
        // UNSURE: 0x1808af119 - collection read directly from static PositionModule.Component.Components after
        // PositionModule class-init, i.e. PositionModule.Components getter inlined.
        PositionModule.Component component = PositionModule.Components.Get(actor.Id);
        // 0x1808af15f: compares component+0x20 (m_levelPosition.m_level) with a_startingLevel (int compare)
        if (component.Level == a_startingLevel)
        {
            // 0x1808af17f: returns component bytes +0x4..+0x3C = m_levelPosition
            return component.Position;
        }
    }

    // 0x1808af1e7..0x1808af2b6: inlined struct construction:
    //   m_position = (2,0,2); m_localOffsets = Vector3.zero; m_localOffsetRotation = 0; m_level = a_startingLevel;
    //   RawWorldPosition = RotatedWorldPosition = m_position + m_localOffsets.
    // UNSURE: 0x1808af1e7 - presumed to be the inlined ctor LevelPosition(Vector3 a_position, LevelData.Level a_level)
    // (constant 2.0f read from 0x184808140).
    return new PositionModule.Component.LevelPosition(new Vector3(2f, 0f, 2f), a_startingLevel);
}

// ---------------------------------------------------------------------------
// InitPlayerGrids() @ 0x1808af960
// External calls:
//   SingletonManager<PlayerManager>.Instance, PlayerManager.LocalPlayers / m_localPlayers (+0xA8, inlined)
//   Dictionary<ELocalPlayerId, PlayerWrapper_Local>.GetEnumerator / Enumerator.MoveNext / Current / Dispose,
//   KeyValuePair<ELocalPlayerId, PlayerWrapper_Local>.Value
//   SingletonManager<GridManager>.Instance (inlined in loop head, stub later),
//   GridManager.HasActiveLevel(ELocalPlayerId) (inlined: m_activeLevels.ContainsKey)
//   PlayerWrapper_Local.LocalId, PlayerWrapperBase.ActorId
//   PositionModule.Components (get, 0x180698050), ComponentCollection<PositionModule.Component>.Get(int),
//   PositionModule.Component.Level (inlined)
//   PlayerManager.TriggerLocalPlayerJoined(PlayerWrapper_Local)
//   GridManager.SetActiveLevel(ELocalPlayerId, LevelData.Level)
// ---------------------------------------------------------------------------
private void InitPlayerGrids()
{
    // UNSURE: 0x1808afa46 - reads PlayerManager+0xA8 (private m_localPlayers); LocalPlayers getter presumably inlined.
    foreach (KeyValuePair<ELocalPlayerId, PlayerWrapper_Local> pair in SingletonManager<PlayerManager>.Instance.LocalPlayers)
    {
        PlayerWrapper_Local wrapper = pair.Value;
        GridManager gridManager = SingletonManager<GridManager>.Instance;
        // UNSURE: 0x1808afbce - inlined m_activeLevels(+0x58).ContainsKey(wrapper.LocalId); body runs only when NOT
        // contained (FindEntry < 0). Probably GridManager.HasActiveLevel(...) inlined.
        if (gridManager.HasActiveLevel(wrapper.LocalId))
        {
            continue;
        }

        PositionModule.Component component = PositionModule.Components.Get(wrapper.ActorId);
        SingletonManager<PlayerManager>.Instance.TriggerLocalPlayerJoined(wrapper);
        // 0x1808afc5c: level = component+0x20 (m_levelPosition.m_level); LocalId re-read after TriggerLocalPlayerJoined
        SingletonManager<GridManager>.Instance.SetActiveLevel(wrapper.LocalId, component.Level);
    }
}

// ---------------------------------------------------------------------------
// DestroyUnusedActors() @ 0x1808afcd0
// External calls:
//   GlobalVariableManager.Get<GlobalVars_Actors>(), GlobalVars_Actors.BuildDroneActor
//   ThreadSafeHashSetPool<int>.Get(out HashSet<int>) (-> ThreadSafeCollectionPool<HashSet<int>,int>.Get(out)),
//   LockedObjectPool<HashSet<int>>.PooledObject.Dispose() (finally helper 0x18076daf0)
//   SingletonManager<ActorManager>.Instance (inlined), ActorManager.GetActorsOfType(ActorType, ref HashSet<int>, bool)
//   HashSet<int>.GetEnumerator / Enumerator.MoveNext / Current / Dispose
//   ActorManager.TryGetActor(int, out Actor) (inlined: m_actors.TryGetValue)
//   ActorManager.CanDestroy(int), ActorManager.DestroyActorImmediate(int), ActorManager.DestroyActorDeferred(int)
// ---------------------------------------------------------------------------
private void DestroyUnusedActors()
{
    // Note: GlobalVariableManager.Get is evaluated before the pool Get (0x1808afdc9 precedes 0x1808afe46).
    GlobalVars_Actors actorVars = GlobalVariableManager.Get<GlobalVars_Actors>();
    using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actorIds))
    {
        SingletonManager<ActorManager>.Instance.GetActorsOfType(actorVars.BuildDroneActor, ref actorIds, false);
        foreach (int actorId in actorIds)
        {
            ActorManager actorManager = SingletonManager<ActorManager>.Instance;
            // UNSURE: 0x1808b003b - direct m_actors(+0x70).TryGetValue(id, out actor); TryGetActor presumably inlined.
            if (!actorManager.TryGetActor(actorId, out Actor _))
            {
                continue;
            }

            if (actorManager.CanDestroy(actorId))
            {
                actorManager.DestroyActorImmediate(actorId);
            }
            else
            {
                actorManager.DestroyActorDeferred(actorId);
            }
        }
    }
}
