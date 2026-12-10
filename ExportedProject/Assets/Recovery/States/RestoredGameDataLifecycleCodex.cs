using System;
using Core.Actors;
using Core.Calendar;
using Core.Common;
using Core.GameData;
using Core.Level;
using Core.Networking;
using Core.Player;
using Core.Progression;
using Core.Serialization;
using Core.Utils;
using GD = Core.GameData.GameData;
using GM = Core.GameData.GameDataManager;

namespace GGT.Recovery.States {
    // Native evidence: IsilDump/DWC.Core/Core/GameData/{GameData,GameDataManager}.txt.
    // OnWorldInitialised 0x180BA5F00: preserve UID registration, new/load ordering, migrations,
    // subsystem post-serialization, data PostInit, calendar subscription, then player initialization.
    // This restores orchestration, not the implementations of leaderboard/tech-tree/save migrations.
    // Existing SetWorldData and RestoredGameDataLookupCodex's four mappings are deliberately reused.
    public static class RestoredGameDataLifecycleCodex {
        const string D = "Core.GameData.GameData";
        const string M = "Core.GameData.GameDataManager";
        static WorldData World(GM self) => GameModeData.Instance.__f_m_activeWorldData(self.m_worldInstanceData);

        [Restores(M, "get_SerializationId")]
        public static UID SerializationId(GM self) => self.m_serializationGUID;
        [Restores(M, "get_Guide")]
        public static Core.Guide.GuideCollection.Instance Guide(GM self) => self.m_guideInstance;
        [Restores(M, "get_Leaderboard")]
        public static ILeaderboardInstance Leaderboard(GM self) => self.m_leaderboard;
        [Restores(M, "TryGetTechTree")]
        public static bool TryGetTechTree(GM self, out Core.TechTree.TechTreeSO.Instance a_instance) { a_instance=self.m_techTree; return a_instance != null; }
        [Restores(M, "get_TechTree")]
        public static Core.TechTree.TechTreeSO.Instance TechTree(GM self) => World(self).m_gameDataSetup.TechTree ? self.m_techTree : null;
        [Restores(M, "get_ResearchTree")]
        public static Core.ResearchTree.ResearchTreeSO.Instance ResearchTree(GM self) => World(self).m_gameDataSetup.ResearchTree ? self.m_researchTree : null;
        [Restores(M, "get_ImportExport")]
        public static Core.ImportExport.ImportExportSO.Instance ImportExport(GM self) => self.m_importExport;
        [Restores(M, "get_InputOutput")]
        public static Core.InputOutput.InputOutputSO.Instance InputOutput(GM self) => self.m_inputOutput;
        [Restores(M, "get_Jailbreak")]
        public static Jailbreak.JailbreakSO.Instance Jailbreak(GM self) => self.m_jailbreak;
        [Restores(M, "get_TownSettings")]
        public static Core.TownSettings.TownSettingsSO.Instance TownSettings(GM self) => self.m_townSettings;
        [Restores(M, "get_TreasureSpawning")]
        public static Core.Actors.Treasure.TreasureSpawnRulesSO.Instance TreasureSpawning(GM self) => self.m_treasureSpawning;
        [Restores(M, "get_Discoveries")]
        public static Core.UI.Menus.Phone.AppMenus.Collections.DiscoveryCacheSO.Instance Discoveries(GM self) => self.m_discoveries;
        [Restores(M, "get_ActiveWorldData")]
        public static WorldData ActiveWorld(GM self) => World(self);
        [Restores(M, "get_ActiveGameMode")]
        public static GameModeData.Instance ActiveMode(GM self) => self.m_worldInstanceData;

        [Restores(M, "HasDataWithUID")]
        public static bool HasDataWithUID(GM self, UID a_uid, out GD a_data) {
            foreach (var data in self.m_gameData) {
                if (data.UID == a_uid) { a_data=data; return true; }
            }
            a_data=null;
            return false;
        }
        [Restores(M, "GetData")]
        public static T GetData<T>(GM self) where T : GD {
            if (self.TryGetData<T>(out var data)) return data;
            // String literal verified against objdump at 0x181148EDC.
            throw new Exception(string.Format("Unable to find GameData of type {0}", typeof(T)));
        }
        [Restores(M, "CreateDataWithUID")]
        public static GD CreateDataWithUID(GM self, UID a_key) {
            foreach (var entry in World(self).m_gameDataSetup.GameDataRefs) {
                if (entry.UID == a_key) return Activator.CreateInstance(entry.GameDataType.Type) as GD;
            }
            return null; // Native factory does not register or initialize the new object.
        }
        [Restores(M, "OnWorldInitialised")]
        public static void OnWorldInitialised(GM self, bool a_isNew) {
            var world = World(self);
            GM.__bf_WasNewGame(self) = a_isNew;
            if (!world || !world.m_gameDataSetup || world.m_gameDataSetup.GameDataRefs == null) return;
            foreach (var entry in world.m_gameDataSetup.GameDataRefs) {
                if (!self.HasDataWithUID(entry.UID, out var data)) {
                    data=Activator.CreateInstance(entry.GameDataType.Type) as GD;
                    self.m_gameData.Add(data);
                }
                data.InitStartingData(a_isNew, entry);
            }
            if (a_isNew) {
                foreach (var data in self.m_gameData) data.OnNewGame(world);
            } else if (NetworkState.IsHostMachine && SerializationManager.__f_m_serializerReadVersion(SerializationManager.Instance) < 69) {
                RepairOperations.EA_Networking_RemoveCoinWallet();
            }
            if (self.m_leaderboard is LeaderboardSO.Instance leaderboard) {
                leaderboard.SetCaps();
                leaderboard.PostSerializeInternal();
                leaderboard.ApplyAllChallengeRewards();
            }
            if (self.m_techTree != null) {
                Core.TechTree.TechTreeSO.Instance.__f_m_currentTier(self.m_techTree) = -1;
                self.m_techTree.CalculateCurrentTier(true);
                Core.TechTree.TechTreeSO.Instance.__f_m_techTreeRebuy(self.m_techTree)?.PostSerialize();
            }
            self.m_townSettings?.PostSerialize();
            foreach (var data in self.m_gameData) data.PostInit();
            CalendarManager.Instance.OnNewDay.AddListener(self.EVENT_OnNewDay);
            self.m_hasInitialized = true;
            self.InitPlayerGameData(a_isNew);
        }
        [Restores(M, "EVENT_OnNewDay")]
        public static void OnNewDay(GM self) {
            foreach (var data in self.m_gameData) data.OnNewDay();
        }
        [Restores(M, "InitPlayerGameData")]
        public static void InitPlayers(GM self, bool a_isNewGame) {
            foreach (int actorId in PlayerManager.Instance.ActiveActorIds) self.InitPlayerGameData(actorId,a_isNewGame);
        }
        [Restores(M, "InitPlayerGameData")]
        public static void InitPlayer(GM self, int a_playerActorId, bool a_isNewPlayer) {
            if (!self.m_hasInitialized || !NetworkState.IsHostMachine) return;
            if (!ActorManager.Instance.m_actors.TryGetValue(a_playerActorId,out var actor))
                throw new Exception(string.Format("Unable to initialize player data for {0} as actor does not exist.",a_playerActorId));
            foreach (var data in self.m_gameData) {
                if (!(data is IPlayerInstanceData player)) continue;
                if (a_isNewPlayer) player.InitializeNewPlayer(a_playerActorId);
                else player.InitializeLoadedPlayer(a_playerActorId);
            }
        }
        [Restores(M, "OnGameStart")]
        public static void OnGameStart(GM self, bool a_isNewGame) {
            self.__base_OnGameStart(a_isNewGame);
            self.m_inputOutput?.BuildAll(true);
        }
        [Restores(M, "OnGameExitInternal")]
        public static void OnGameExit(GM self) {
            CalendarManager.Instance.OnNewDay.RemoveListener(self.EVENT_OnNewDay);
            GM.__bf_WasNewGame(self)=false;
            self.m_leaderboard?.Dispose();
            // Native explicitly invokes the instances' OnDisposeInternal virtual slot, not Dispose.
            self.m_techTree?.OnDisposeInternal();
            self.m_researchTree?.OnDisposeInternal();
            self.m_importExport?.OnDisposeInternal();
            self.m_inputOutput?.OnDisposeInternal();
            self.m_jailbreak?.OnDisposeInternal();
            self.m_treasureSpawning?.OnDisposeInternal();
            self.m_discoveries?.OnDisposeInternal();
            GM.__bf_GlobalData(self)?.OnDisposeInternal();
            self.m_leaderboard=null;
            self.m_techTree=null;
            self.m_researchTree=null;
            self.m_importExport=null;
            self.m_inputOutput=null;
            self.m_jailbreak=null;
            self.m_treasureSpawning=null;
            self.m_discoveries=null;
            // Native retains GlobalData, guide and town-settings references at this phase.
        }
        [Restores(M, "OnPostGameExitInternal")]
        public static void OnPostGameExit(GM self) {
            self.m_hasInitialized=false;
            foreach (var data in self.m_gameData) data.OnGameExit();
            self.m_gameData.Clear();
            self.m_worldInstanceData=null;
        }
    }
}
