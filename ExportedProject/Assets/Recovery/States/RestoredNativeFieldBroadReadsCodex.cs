// Generated only from exact two-instruction native field getters plus metadata offsets.
// Manifest: Recovery/codex-validation/native-field-broad-audit/verified-fields.json
// Existing original IL bodies, already-bound methods, active agent domains and NPC work are excluded.
namespace GGT.Recovery.States {
    public static class RestoredNativeFieldBroadReadsCodex {
        // Native movzx eax,byte ptr [rcx+20h]; ret; Core.Cinematics.CinematicEvent.m_waitUntilEnded
        [Restores("Core.Cinematics.CinematicEvent","get_WaitUntilEventEnded")]
        public static bool Read000(global::Core.Cinematics.CinematicEvent self)=>self.@m_waitUntilEnded;
        // Native mov eax,[rcx+34h]; ret; Core.Serialization.SerializationManager.m_serializerReadVersion
        [Restores("Core.Serialization.SerializationManager","get_SerializedReadVersion")]
        public static int Read001(global::Core.Serialization.SerializationManager self)=>global::Core.Serialization.SerializationManager.__f_m_serializerReadVersion(self);
        // Native movzx eax,byte ptr [rcx+21h]; ret; Core.Managers.MonoManager.m_alwaysUpdate
        [Restores("Core.Managers.MonoManager","get_AlwaysUpdate")]
        public static bool Read002(global::Core.Managers.MonoManager self)=>self.@m_alwaysUpdate;
        // Native mov eax,[rcx+84h]; ret; Core.Managers.Common.GameManager.m_sessionInstanceID
        [Restores("Core.Managers.Common.GameManager","get_SessionID")]
        public static int Read003(global::Core.Managers.Common.GameManager self)=>self.@m_sessionInstanceID;
        // Native mov rax,[rcx+20h]; ret; Core.Debugging.UI.Window.DebugWindow_Generated.Category
        [Restores("Core.Debugging.UI.Window.DebugWindow_Generated","get_Name")]
        public static string Read004(global::Core.Debugging.UI.Window.DebugWindow_Generated self)=>global::Core.Debugging.UI.Window.DebugWindow_Generated.__f_Category(self);
        // Native mov rax,[rcx+10h]; ret; Core.SpawnZoning.SpawnZoneData.Name
        [Restores("Core.SpawnZoning.SpawnZoneData","get_DebugName")]
        public static string Read005(global::Core.SpawnZoning.SpawnZoneData self)=>self.@Name;
        // Native mov eax,[rcx+10h]; ret; Core.SpawnZoning.SpawnZoneTimingRule.m_spawnTick
        [Restores("Core.SpawnZoning.SpawnZoneTimingRule","get_SpawnTick")]
        public static int Read006(global::Core.SpawnZoning.SpawnZoneTimingRule self)=>global::Core.SpawnZoning.SpawnZoneTimingRule.__f_m_spawnTick(self);
        // Native movzx eax,byte ptr [rcx+10h]; ret; Core.Grids.GridColliderShape_2DCircle.allowJump
        [Restores("Core.Grids.GridColliderShape_2DCircle","get_AllowJump")]
        public static bool Read007(global::Core.Grids.GridColliderShape_2DCircle self)=>self.@allowJump;
        // Native movzx eax,byte ptr [rcx+10h]; ret; Core.Grids.GridColliderShape_AABB.allowJump
        [Restores("Core.Grids.GridColliderShape_AABB","get_AllowJump")]
        public static bool Read008(global::Core.Grids.GridColliderShape_AABB self)=>self.@allowJump;
        // Native movzx eax,byte ptr [rcx+0A8h]; ret; Core.Mascot.MascotElementSO.m_allowInCustomisableList
        [Restores("Core.Mascot.MascotElementSO","get_AllowInCustomisableList")]
        public static bool Read009(global::Core.Mascot.MascotElementSO self)=>self.@m_allowInCustomisableList;
        // Native mov rax,[rcx+18h]; ret; Core.Loot.LootableModule.Name
        [Restores("Core.Loot.LootableModule","get_Id")]
        public static string Read010(global::Core.Loot.LootableModule self)=>self.@Name;
        // Native movzx eax,byte ptr [rcx+14h]; ret; Core.Alerts.DynamicDynamicAlert.m_applyToRoot
        [Restores("Core.Alerts.DynamicDynamicAlert","get_ApplyToRoot")]
        public static bool Read011(global::Core.Alerts.DynamicDynamicAlert self)=>global::Core.Alerts.DynamicDynamicAlert.__f_m_applyToRoot(self);
        // Native movzx eax,byte ptr [rcx+4Ah]; ret; Core.Audio.AudioManager/AudioEvent.m_isVolumeAudible
        [Restores("Core.Audio.AudioManager/AudioEvent","get_IsVolumeAudible")]
        public static bool Read012(global::Core.Audio.AudioManager.AudioEvent self)=>global::Core.Audio.AudioManager.AudioEvent.__f_m_isVolumeAudible(self);
        // Native movss xmm0,dword ptr [rcx+98h]; ret; Core.Audio.AudioManager.m_musicFadeInTime
        [Restores("Core.Audio.AudioManager","get_MusicFadeInTime")]
        public static float Read013(global::Core.Audio.AudioManager self)=>self.@m_musicFadeInTime;
        // Native movss xmm0,dword ptr [rcx+9Ch]; ret; Core.Audio.AudioManager.m_musicFadeOutTime
        [Restores("Core.Audio.AudioManager","get_MusicFadeOutTime")]
        public static float Read014(global::Core.Audio.AudioManager self)=>self.@m_musicFadeOutTime;
        // Native movss xmm0,dword ptr [rcx+0A0h]; ret; Core.Audio.AudioManager.m_musicCrossfadeOutTime
        [Restores("Core.Audio.AudioManager","get_MusicCrossfadeOutTime")]
        public static float Read015(global::Core.Audio.AudioManager self)=>self.@m_musicCrossfadeOutTime;
        // Native movss xmm0,dword ptr [rcx+0A4h]; ret; Core.Audio.AudioManager.m_musicCrossfadeInTime
        [Restores("Core.Audio.AudioManager","get_MusicCrossfadeInTime")]
        public static float Read016(global::Core.Audio.AudioManager self)=>self.@m_musicCrossfadeInTime;
        // Native mov eax,[rcx+68h]; ret; Core.TechTree.TechTreeRebuySO/Entry.m_amountToUnlock
        [Restores("Core.TechTree.TechTreeRebuySO/Entry","get_AmountToUnlock")]
        public static int Read017(global::Core.TechTree.TechTreeRebuySO.Entry self)=>global::Core.TechTree.TechTreeRebuySO.Entry.__f_m_amountToUnlock(self);
        // Native mov eax,[rcx+6Ch]; ret; Core.TechTree.TechTreeRebuySO/Entry.m_maxPurchaseCount
        [Restores("Core.TechTree.TechTreeRebuySO/Entry","get_MaxPurchaseCount")]
        public static int Read018(global::Core.TechTree.TechTreeRebuySO.Entry self)=>global::Core.TechTree.TechTreeRebuySO.Entry.__f_m_maxPurchaseCount(self);
        // Native mov eax,[rcx+20h]; ret; Core.TechTree.TechTreeSO/Instance.m_currentTier
        [Restores("Core.TechTree.TechTreeSO/Instance","get_CurrentTier")]
        public static int Read019(global::Core.TechTree.TechTreeSO.Instance self)=>global::Core.TechTree.TechTreeSO.Instance.__f_m_currentTier(self);
        // Native movss xmm0,dword ptr [rcx+1Ch]; ret; Core.Rumble.RumbleController.m_summedFrequency
        [Restores("Core.Rumble.RumbleController","get_SummedFrequency")]
        public static float Read020(global::Core.Rumble.RumbleController self)=>global::Core.Rumble.RumbleController.__f_m_summedFrequency(self);
        // Native movss xmm0,dword ptr [rcx+20h]; ret; Core.Rumble.RumbleController.m_summedAmplitude
        [Restores("Core.Rumble.RumbleController","get_SummedAmplitude")]
        public static float Read021(global::Core.Rumble.RumbleController self)=>global::Core.Rumble.RumbleController.__f_m_summedAmplitude(self);
        // Native mov eax,[rcx+38h]; ret; Core.Unlockables.Unlockable.m_cost
        [Restores("Core.Unlockables.Unlockable","get_Cost")]
        public static int Read022(global::Core.Unlockables.Unlockable self)=>self.@m_cost;
        // Native mov eax,[rcx+58h]; ret; Core.Visuals.Types.Components.GrowPhaseBind.m_growOwner
        [Restores("Core.Visuals.Types.Components.GrowPhaseBind","get_GrowModuleActorId")]
        public static int Read023(global::Core.Visuals.Types.Components.GrowPhaseBind self)=>self.@m_growOwner;
        // Native mov eax,[rcx+18h]; ret; Core.Progression.LeaderboardSO/Instance.m_scoreInBracket
        [Restores("Core.Progression.LeaderboardSO/Instance","get_ScoreInBracket")]
        public static int Read024(global::Core.Progression.LeaderboardSO.Instance self)=>global::Core.Progression.LeaderboardSO.Instance.__f_m_scoreInBracket(self);
        // Native mov eax,[rcx+1Ch]; ret; Core.Progression.LeaderboardSO/Instance.m_currentBracket
        [Restores("Core.Progression.LeaderboardSO/Instance","get_CurrentBracket")]
        public static int Read025(global::Core.Progression.LeaderboardSO.Instance self)=>global::Core.Progression.LeaderboardSO.Instance.__f_m_currentBracket(self);
        // Native movzx eax,byte ptr [rcx+80h]; ret; Core.Level.WorldData.m_isTutorial
        [Restores("Core.Level.WorldData","get_IsTutorial")]
        public static bool Read026(global::Core.Level.WorldData self)=>self.@m_isTutorial;
        // Native movzx eax,byte ptr [rcx+81h]; ret; Core.Level.WorldData.m_promptForTutorial
        [Restores("Core.Level.WorldData","get_PromptForTutorial")]
        public static bool Read027(global::Core.Level.WorldData self)=>self.@m_promptForTutorial;
        // Native movzx eax,byte ptr [rcx+30h]; ret; Core.Level.TerrainType.m_appearsInInventory
        [Restores("Core.Level.TerrainType","get_AppearsInInventory")]
        public static bool Read028(global::Core.Level.TerrainType self)=>self.@m_appearsInInventory;
        // Native movzx eax,byte ptr [rcx+84h]; ret; Core.Level.TerrainType.m_isSolidCollision
        [Restores("Core.Level.TerrainType","get_IsSolidCollision")]
        public static bool Read029(global::Core.Level.TerrainType self)=>self.@m_isSolidCollision;
        // Native movzx eax,byte ptr [rcx+78h]; ret; Core.Level.TerrainType.m_NPCCanIdle
        [Restores("Core.Level.TerrainType","get_CanNPCIdle")]
        public static bool Read030(global::Core.Level.TerrainType self)=>self.@m_NPCCanIdle;
        // Native mov eax,[rcx+7Ch]; ret; Core.Level.TerrainType.m_walkCost
        [Restores("Core.Level.TerrainType","get_WalkCost")]
        public static int Read031(global::Core.Level.TerrainType self)=>self.@m_walkCost;
        // Native mov eax,[rcx+80h]; ret; Core.Level.TerrainType.m_walkCostRandomRange
        [Restores("Core.Level.TerrainType","get_WalkCostRandomRange")]
        public static int Read032(global::Core.Level.TerrainType self)=>self.@m_walkCostRandomRange;
        // Native movzx eax,byte ptr [rcx+70h]; ret; Core.Level.TerrainType.m_canPlaceProps
        [Restores("Core.Level.TerrainType","get_CanPlaceProps")]
        public static bool Read033(global::Core.Level.TerrainType self)=>self.@m_canPlaceProps;
        // Native movzx eax,byte ptr [rcx+4Dh]; ret; Core.Level.LevelData.m_hasMaintenance
        [Restores("Core.Level.LevelData","get_HasMaintenance")]
        public static bool Read034(global::Core.Level.LevelData self)=>self.@m_hasMaintenance;
        // Native movzx eax,byte ptr [rcx+4Eh]; ret; Core.Level.LevelData.m_hasTourists
        [Restores("Core.Level.LevelData","get_HasTourists")]
        public static bool Read035(global::Core.Level.LevelData self)=>self.@m_hasTourists;
        // Native movzx eax,byte ptr [rcx+4Ch]; ret; Core.Level.LevelData.m_canEdit
        [Restores("Core.Level.LevelData","get_CanEdit")]
        public static bool Read036(global::Core.Level.LevelData self)=>self.@m_canEdit;
        // Native movzx eax,byte ptr [rcx+61h]; ret; Core.Level.LevelData.m_hasMap
        [Restores("Core.Level.LevelData","get_HasMap")]
        public static bool Read037(global::Core.Level.LevelData self)=>self.@m_hasMap;
        // Native movzx eax,byte ptr [rcx+62h]; ret; Core.Level.LevelData.m_canHaveWeather
        [Restores("Core.Level.LevelData","get_CanHaveWeather")]
        public static bool Read038(global::Core.Level.LevelData self)=>self.@m_canHaveWeather;
        // Native movzx eax,byte ptr [rcx+64h]; ret; Core.Level.LevelData.m_canModifyZones
        [Restores("Core.Level.LevelData","get_CanModifyZones")]
        public static bool Read039(global::Core.Level.LevelData self)=>self.@m_canModifyZones;
        // Native movzx eax,byte ptr [rcx+65h]; ret; Core.Level.LevelData.m_softMapEdge
        [Restores("Core.Level.LevelData","get_SoftMapEdge")]
        public static bool Read040(global::Core.Level.LevelData self)=>self.@m_softMapEdge;
        // Native movzx eax,byte ptr [rcx+60h]; ret; Core.Level.LevelData.m_hasCustomisation
        [Restores("Core.Level.LevelData","get_HasCustomisation")]
        public static bool Read041(global::Core.Level.LevelData self)=>self.@m_hasCustomisation;
        // Native movzx eax,byte ptr [rcx+63h]; ret; Core.Level.LevelData.m_checkForPests
        [Restores("Core.Level.LevelData","get_CheckForPests")]
        public static bool Read042(global::Core.Level.LevelData self)=>self.@m_checkForPests;
        // Native mov rax,[rcx+10h]; ret; Core.TownSettings.TownSettingElementCollection/TownSettingElement.m_name
        [Restores("Core.TownSettings.TownSettingElementCollection/TownSettingElement","get_DebugName")]
        public static string Read043(global::Core.TownSettings.TownSettingElementCollection.TownSettingElement self)=>global::Core.TownSettings.TownSettingElementCollection.TownSettingElement.__f_m_name(self);
        // Native movzx eax,byte ptr [rcx+20h]; ret; Core.TownSettings.TownSettingElementCollection/TownSettingElement.m_defaultState
        [Restores("Core.TownSettings.TownSettingElementCollection/TownSettingElement","get_DefaultState")]
        public static bool Read044(global::Core.TownSettings.TownSettingElementCollection.TownSettingElement self)=>global::Core.TownSettings.TownSettingElementCollection.TownSettingElement.__f_m_defaultState(self);
        // Native movzx eax,byte ptr [rcx+44h]; ret; Core.Twitch.EventSubClient.m_connectionUp
        [Restores("Core.Twitch.EventSubClient","get_IsConnected")]
        public static bool Read045(global::Core.Twitch.EventSubClient self)=>global::Core.Twitch.EventSubClient.__f_m_connectionUp(self);
        // Native mov rax,[rcx+38h]; ret; Core.TownInfo.DataViewer.m_searchValue
        [Restores("Core.TownInfo.DataViewer","get_SearchValue")]
        public static string Read046(global::Core.TownInfo.DataViewer self)=>global::Core.TownInfo.DataViewer.__f_m_searchValue(self);
        // Native mov rax,[rcx+40h]; ret; Core.Emotes.PlayerEmoteSO.m_chatMessage
        [Restores("Core.Emotes.PlayerEmoteSO","get_ChatMessage")]
        public static string Read047(global::Core.Emotes.PlayerEmoteSO self)=>self.@m_chatMessage;
        // Native mov rax,[rcx+58h]; ret; Core.Emotes.LocateEmergencyEmote.m_chatMessage
        [Restores("Core.Emotes.LocateEmergencyEmote","get_ChatMessage")]
        public static string Read048(global::Core.Emotes.LocateEmergencyEmote self)=>self.@m_chatMessage;
        // Native mov rax,[rcx+58h]; ret; Core.Emotes.PlayerPingEmote.m_chatMessage
        [Restores("Core.Emotes.PlayerPingEmote","get_ChatMessage")]
        public static string Read049(global::Core.Emotes.PlayerPingEmote self)=>self.@m_chatMessage;
        // Native mov eax,[rcx+10h]; ret; Core.RNG.RandoGameData/History.m_numRolls
        [Restores("Core.RNG.RandoGameData/History","get_NumRolls")]
        public static int Read050(global::Core.RNG.RandoGameData.History self)=>global::Core.RNG.RandoGameData.History.__f_m_numRolls(self);
    }
}
