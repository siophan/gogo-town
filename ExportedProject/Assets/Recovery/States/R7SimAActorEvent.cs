using System.Collections.Generic;
using Core.Actors.Modules;
using Core.Sim.Systems;
using Unity.Profiling;
using AE_C = Core.Actors.Modules.ActorEventModule.Component;

namespace GGT.Recovery.States {
    // Core.Sim.Systems.ActorEventSystem (ISIL ActorEventSystem.txt): ticks every ActorEventModule.Component on the sim
    // thread so playing actor events finish and queued ones start.
    public static class R7SimAActorEventSystem {
        const string T = "Core.Sim.Systems.ActorEventSystem";

        [Restores(T, ".ctor")]
        public static void Ctor(ActorEventSystem self) {
            // base("Actor Event System"): the placeholder ctor chains with a null id.
            self.m_enabled = true;
            self.m_tickRate = 1;
            self.m_tickRateGroupIndex = -1;
            SimSystem.__bf_Id(self) = "Actor Event System";
            self.ProfileMarker = new ProfilerMarker("Actor Event System System");
        }

        [Restores(T, "TickInternal")]
        public static void TickInternal(ActorEventSystem self) {
            self.Data.ActorCache.Clear();
            AE_C.Components.GetActors(self.Data.ActorCache);
            foreach (int actorId in self.Data.ActorCache) {
                AE_C comp = AE_C.Components.Get(actorId);
                comp.TickAction(actorId, self.Data.LocalTime);
                AE_C.Components.Commit(comp, true);
            }
        }

        [Restores(T, "TickActorEvent")]
        public static void TickActorEvent(ActorEventSystem self, int a_actorIdx) {
            AE_C comp = AE_C.Components.Get(a_actorIdx);
            comp.TickAction(a_actorIdx, self.Data.LocalTime);
            AE_C.Components.Commit(comp, true);
        }
    }
}

namespace GGT.Recovery.States {
    using System.Collections.Generic;
    using Core.Achievements;
    using Core.Common;
    using Core.Managers;
    using Core.Player;
    using Core.Serialization;
    using Core.Tools.Extensions;
    using Core.Utils;
    using ACH_C = Core.Achievements.AchievementModule.Component;

    // Core.Achievements.AchievementModule.Component (ISIL AchievementModule_NestedType_Component.txt): per-player
    // achievement progress (one int per AchievementStatUnlock of each achievement) and the set of completed ones.
    public static class R7SimAAchievementComponent {
        const string C = "Core.Achievements.AchievementModule/Component";

        [Restores(C, "SerializeChild")]
        public static void SerializeChild(ref ACH_C self, Serializer a_serializer) {
            a_serializer.AddSOIntListDictionary(100, ref ACH_C.__f_m_achievementProgress(ref self),
                a_serializer.IsReading ? new Dictionary<AchievementSO, List<int>>() : null);
            a_serializer.AddHashSetSO(100, ref ACH_C.__f_m_hasAchievement(ref self),
                a_serializer.IsReading ? new HashSet<AchievementSO>() : null);
        }

        [Restores(C, "SetDefaultValues")]
        public static void SetDefaultValues(ref ACH_C self) {
        }

        [Restores(C, "TryProcessAchievementStat")]
        public static void TryProcessAchievementStat(int a_playerId, AchievementStatUnlock.ECode a_key, ScriptableObjectWithGUID a_object, int a_value, bool a_isSet) {
            if (!AchievementManager.CurrentWorldSupportsAchievements())
                return;
            if (!ACH_C.Components.TryGet(a_playerId, out ACH_C comp))
                return;
            if (!SingletonManager<AchievementManager>.Instance.m_statUnlocks.TryGetValue(a_key, out List<AchievementSO> achievements))
                return;
            bool changed = false;
            using (ThreadSafeHashSetPool<AchievementSO>.Get(out HashSet<AchievementSO> completed)) {
                foreach (AchievementSO achievement in achievements) {
                    HashSet<AchievementSO> has = ACH_C.__f_m_hasAchievement(ref comp);
                    if (has != null && has.Contains(achievement))
                        continue;
                    AchievementStatUnlock[] unlocks = achievement.StatUnlocks;
                    if (ACH_C.__f_m_achievementProgress(ref comp) == null)
                        ACH_C.__f_m_achievementProgress(ref comp) = new Dictionary<AchievementSO, List<int>>();
                    Dictionary<AchievementSO, List<int>> progressMap = ACH_C.__f_m_achievementProgress(ref comp);
                    progressMap.TryAdd(achievement, new List<int>());
                    List<int> progress = progressMap[achievement];
                    while (progress.Count < unlocks.Length)
                        progress.Add(0);
                    while (progress.Count > unlocks.Length)
                        progress.RemoveAt(progress.Count - 1);
                    for (int i = 0; i < unlocks.Length; i++) {
                        AchievementStatUnlock unlock = unlocks[i];
                        if (!unlock.IsValidTarget(a_object))
                            continue;
                        if (a_isSet)
                            progress[i] = a_value;
                        else
                            progress[i] = progress[i] + a_value;
                        changed = true;
                    }
                    if (ACH_C.IsUnlockedLocally(achievement))
                        completed.Add(achievement);
                }
                if (changed)
                    comp.Commit(true);
                ACH_C.MarkAchievementsAsComplete(completed);
                if (SingletonManager<PlayerManager>.Instance.IsLocalPlayer(comp.ActorId)) {
                    foreach (AchievementSO achievement in completed)
                        SingletonManager<AchievementManager>.Instance.Unlock(achievement);
                }
            }
        }

        [Restores(C, "MarkAchievementsAsComplete")]
        public static void MarkAchievementsAsComplete(HashSet<AchievementSO> a_list) {
            if (a_list.Count == 0)
                return;
            foreach (Core.Input.Wrapper.PlayerWrapper_Local wrapper in SingletonManager<PlayerManager>.Instance.ActiveLocalActors) {
                if (!ACH_C.Components.TryGet(wrapper.ActorId, out ACH_C comp))
                    continue;
                if (ACH_C.__f_m_hasAchievement(ref comp) == null)
                    ACH_C.__f_m_hasAchievement(ref comp) = new HashSet<AchievementSO>();
                ACH_C.__f_m_hasAchievement(ref comp).AddAll(a_list);
                comp.Commit(true);
            }
        }
    }
}

namespace GGT.Recovery.States {
    using System.Collections.Generic;
    using Core.Achievements;
    using Core.Debugging;
    using Core.Managers;
    using Core.Managers.Common;
    using Core.Networking;
    using Core.Serialization;
    using ACH_C = Core.Achievements.AchievementModule.Component;

    // Core.Achievements.AchievementManager (ISIL AchievementManager.txt). IAchievementSystem slots: 0 Init, 1 Unlock(int),
    // 2 DoUpdate, 3 ResetAchievements.
    public static class R7SimAAchievementManager {
        const string T = "Core.Achievements.AchievementManager";

        [Restores(T, ".ctor")]
        public static void Ctor(AchievementManager self) {
            self.m_ids = new Dictionary<AchievementSO, int>();
            self.m_statUnlocks = new Dictionary<AchievementStatUnlock.ECode, List<AchievementSO>>();
        }

        [Restores(T, "OnGameStart")]
        public static void OnGameStart(AchievementManager self, bool a_isNewGame) {
            self.__base_OnGameStart(a_isNewGame);
            AchievementStats stats = Singleton<AchievementStats>.Instance;
            AchievementStats.__f_OnStatTypeAdd(stats).AddListener(stats.NETWORK_OnStatTypeAdd);
            AchievementStats.__f_OnStatTypeSet(stats).AddListener(stats.NETWORK_OnStatTypeSet);
            if (NetworkState.IsHostMachine)
                self.TriggerUnlocks(1);
        }

        [Restores(T, "OnGameExitInternal")]
        public static void OnGameExitInternal(AchievementManager self) {
            Singleton<AchievementStats>.Instance.OnGameEnd();
        }

        [Restores(T, "InitInternal")]
        public static void InitInternal(AchievementManager self) {
            self.__base_InitInternal();
            self.m_system = new SteamAchievements();
            if (self.m_system != null)
                self.m_system.Init();
        }

        // No base call natively. Ids are 1-based positions in AchievementsList; an achievement only gets an id (and an
        // m_statUnlocks entry per unlock) for unlocks whose Code is not NONE.
        [Restores(T, "PostInitInternal")]
        public static void PostInitInternal(AchievementManager self) {
            self.m_statUnlocks.Clear();
            self.m_ids.Clear();
            AchievementSO[] achievements = self.AchievementsList.Achievements;
            int id = 1;
            for (int i = 0; i < achievements.Length; i++) {
                AchievementSO achievement = achievements[i];
                int thisId = id++;
                AchievementStatUnlock[] unlocks = achievement.StatUnlocks;
                for (int j = 0; j < unlocks.Length; j++) {
                    AchievementStatUnlock.ECode code = unlocks[j].Code;
                    if (code == AchievementStatUnlock.ECode.NONE)
                        continue;
                    self.m_ids[achievement] = thisId;
                    if (!self.m_statUnlocks.TryGetValue(code, out List<AchievementSO> list)) {
                        list = new List<AchievementSO>();
                        self.m_statUnlocks[code] = list;
                    }
                    list.Add(achievement);
                }
            }
        }

        [Restores(T, "Serialize")]
        public static void Serialize(AchievementManager self, Serializer a_serializer) {
            Singleton<AchievementStats>.Instance.Serialize(a_serializer, 14);
        }

        [Restores(T, "TriggerUnlocks")]
        public static void TriggerUnlocks(AchievementManager self, int a_actorId) {
            if (!ACH_C.Components.TryGet(a_actorId, out ACH_C comp))
                return;
            if (comp.CompletedAchievements == null)
                return;
            foreach (AchievementSO achievement in comp.CompletedAchievements)
                self.Unlock(achievement);
        }

        [Restores(T, "Unlock")]
        public static void Unlock(AchievementManager self, int a_id) {
            if (AchievementManager.CurrentWorldSupportsAchievements() && self.m_system != null)
                self.m_system.Unlock(a_id);
        }

        // Native inlines Unlock(int).
        [Restores(T, "Unlock")]
        public static void Unlock(AchievementManager self, AchievementSO a_achievement) {
            if (!a_achievement)
                return;
            if (self.m_ids.TryGetValue(a_achievement, out int id)) {
                if (AchievementManager.CurrentWorldSupportsAchievements() && self.m_system != null)
                    self.m_system.Unlock(id);
                return;
            }
            Log.Error((object)string.Format("Attempted to unlock unregistered achievement {0}", a_achievement), (UnityEngine.Object)null);
        }

        [Restores(T, "ResetAchievements")]
        public static void ResetAchievements(AchievementManager self) {
            if (AchievementManager.CurrentWorldSupportsAchievements() && self.m_system != null)
                self.m_system.ResetAchievements();
        }

        [Restores(T, "DoUpdate")]
        public static void DoUpdate(AchievementManager self, float a_deltaTime) {
            self.__base_DoUpdate(a_deltaTime);
            if (AchievementManager.CurrentWorldSupportsAchievements() && self.m_system != null)
                self.m_system.DoUpdate(a_deltaTime);
        }
    }
}

namespace GGT.Recovery.States {
    using System;
    using System.Collections.Generic;
    using Core.Actors;
    using Core.Actors.Actions;
    using Core.Actors.Components;
    using Core.Actors.Modules;
    using Core.GameLogic;
    using Core.Managers;
    using Core.Sim.Systems;
    using Core.Tools.Extensions;
    using Core.Utils;
    using Unity.Profiling;
    using UnityEngine;
    using UnityEngine.Pool;
    using MapData = Core.Sim.Systems.AutoActionSystem.IData.MapData;

    // Core.Sim.Systems.AutoActionSystem (ISIL AutoActionSystem*.txt): for every actor whose ActionMapModule has an activated
    // ActionMap_Activated, finds the actors with auto actions in range, starts their logic when they enter and terminates it
    // when they leave or when the map changes.
    public static class R7SimAAutoActionSystem {
        const string T = "Core.Sim.Systems.AutoActionSystem";
        const string TD = "Core.Sim.Systems.AutoActionSystem/IData";
        const string TM = "Core.Sim.Systems.AutoActionSystem/IData/MapData";

        static AutoActionSystem.IData Data(AutoActionSystem self) => SimSystem<AutoActionSystem.IData>.__f_m_instanceData(self);

        [Restores(T, ".ctor")]
        public static void Ctor(AutoActionSystem self) {
            // base("Auto Actions"): the placeholder ctor chains with a null id.
            self.m_enabled = true;
            self.m_tickRate = 1;
            self.m_tickRateGroupIndex = -1;
            SimSystem.__bf_Id(self) = "Auto Actions";
            self.ProfileMarker = new ProfilerMarker("Auto Actions System");
        }

        [Restores(T, "OnGameStartInternal")]
        public static void OnGameStartInternal(AutoActionSystem self, bool a_isNewGame) {
            AutoActionSystem.Instance = self;
        }

        [Restores(T, "ResetSystemInternal")]
        public static void ResetSystemInternal(AutoActionSystem self) {
            AutoActionSystem.Instance = null;
        }

        [Restores(T, "TickInternal")]
        public static void TickInternal(AutoActionSystem self) {
            for (int i = Data(self).ActiveActorIds.Count - 1; i >= 0; i--) {
                int actorId = Data(self).ActiveActorIds[i];
                MapData data = Data(self).ActiveActors[actorId];
                // Native inlines the ActorManager singleton and reads m_actors directly.
                bool exists = SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor _);
                if (exists) {
                    if (!data.WasActivated)
                        continue;
                    ActionMapModule.Component mapC = ActionMapModule.Component.Components.Get(actorId);
                    ActionMap map = ActionMapModule.Component.__f_m_activeActionMapInfo(ref mapC).Map;
                    if (mapC.Activated && map is ActionMap_Activated activated) {
                        self.ProcessAutoActions(data, activated);
                    } else {
                        self.StopAllActions(data);
                        data.SetMap(map);
                    }
                } else {
                    if (data.WasActivated)
                        self.StopAllActions(data);
                    self.ReturnMapData(data);
                    Data(self).ActiveActors.Remove(actorId);
                    Data(self).ActiveActorIds.RemoveAt(i);
                }
            }
            foreach (KeyValuePair<int, ActionMapModule.Component> pair in ActionMapModule.Component.Components.Actors) {
                ActionMapModule.Component mapC = pair.Value;
                int actorId = pair.Key;
                if (Data(self).ActiveActors.TryGetValue(actorId, out MapData data) && data.WasActivated)
                    continue;
                if (!mapC.Activated)
                    continue;
                if (ActionMapModule.Component.__f_m_activeActionMapInfo(ref mapC).Map is ActionMap_Activated activated)
                    self.BeginAutoActions(actorId, activated);
            }
        }

        [Restores(T, "ReturnMapData")]
        public static void ReturnMapData(AutoActionSystem self, MapData a_data) {
            a_data.CurrentTargets.Clear();
            a_data.CurrentLogic.Clear();
            a_data.ActorId = -1;
            a_data.WasActivated = false;
            GenericPool<MapData>.Release(a_data);
        }

        [Restores(T, "BeginAutoActions")]
        public static void BeginAutoActions(AutoActionSystem self, int a_id, ActionMap_Activated a_map) {
            if (!Data(self).ActiveActors.TryGetValue(a_id, out MapData data)) {
                data = GenericPool<MapData>.Get();
                data.ActorId = a_id;
                data.SetMap(a_map);
                Data(self).ActiveActors[a_id] = data;
                Data(self).ActiveActorIds.Add(a_id);
            }
            self.ProcessAutoActions(data, a_map);
        }

        [Restores(T, "ProcessAutoActions")]
        public static void ProcessAutoActions(AutoActionSystem self, MapData a_data, ActionMap_Activated a_map) {
            if (a_data.PrevMap != a_map) {
                if (a_data.WasActivated && a_data.PrevMap)
                    self.StopAllActions(a_data);
                a_data.SetMap(a_map);
            }
            using (ThreadSafeListPool<Vector2Int>.Get(out List<Vector2Int> cells))
            using (ThreadSafeListPool<Vector2>.Get(out List<Vector2> arcPoints)) {
                ActionUtils.CalculatePotentialCells(a_data.ActorId, a_map, ref cells, ref arcPoints);
                using (ThreadSafeListPool<int>.Get(out List<int> actors))
                using (ThreadSafeListPool<ActionLink>.Get(out List<ActionLink> links)) {
                    ActionUtils.GetActorsWithAutoActions(a_data.ActorId, a_map, cells, ref actors, ref links);
                    using (ThreadSafeListPool<int>.Get(out List<int> removed))
                    using (ThreadSafeListPool<int>.Get(out List<int> added))
                    using (ThreadSafeListPool<int>.Get(out List<int> unchanged)) {
                        ListExtensions.GetChanges(a_data.CurrentTargets, actors, ref added, ref removed, ref unchanged);
                        a_data.CurrentTargets.Clear();
                        a_data.CurrentTargets.AddRange(actors);
                        foreach (int target in added) {
                            foreach (ActionLink link in links) {
                                if (link.OwnerId == target)
                                    self.TryBeginAction(a_data, link);
                            }
                        }
                        foreach (int target in removed)
                            self.TryEndActions(a_data, target);
                        foreach (KeyValuePair<int, List<int>> pair in a_data.CurrentLogic) {
                            List<int> logic = pair.Value;
                            for (int i = logic.Count - 1; i >= 0; i--) {
                                if (!SingletonManager<ActorManager>.Instance.TryGetActor(logic[i], out Actor _))
                                    logic.RemoveAt(i);
                            }
                        }
                        a_data.WasActivated = true;
                    }
                }
            }
        }

        // Native inlines ActorManager.HasActor-style m_actors lookups and LogicSystem.TrySetupLogic(PotentialAction, false, out).
        [Restores(T, "TryBeginAction")]
        public static bool TryBeginAction(AutoActionSystem self, MapData a_data, ActionLink a_task) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_task.OwnerId, out Actor _))
                return false;
            if (!a_task.GetAction(out ActionsModule.ActionDefinition action))
                return false;
            if (action.Mode != ActionsModule.ActionDefinition.EMode.Action)
                throw new Exception("Auto actions must be EMode.Action!");
            ActionDef.ActionLogic logic = action.Action.Logic[a_task.ActionIndex];
            PotentialAction potential = PotentialAction.Pool.Get();
            PotentialAction.__f_m_mode(potential) = PotentialAction.EMode.ActionDef;
            potential.SourceGUID = action.GUID;
            potential.AgentId = a_data.ActorId;
            potential.OwnerId = a_task.OwnerId;
            PotentialAction.__f_m_logic(potential) = logic;
            PotentialAction.__f_m_mapping(potential) = null;
            PotentialAction.__f_m_actionDefinition(potential) = action;
            potential.Init(null);
            if (potential.CheckConditions(a_data.ActorId, false)) {
                int sourceGUID = potential.SourceGUID;
                int ownerId = potential.OwnerId;
                int agentId = potential.AgentId;
                if (LogicSystem.TrySetupLogic(sourceGUID, ownerId, agentId, potential.GetVariableGroup(false), out LogicComponent logicC)) {
                    int logicId = LogicSystem.Execute(potential.OwnerId, potential.AgentId, logicC);
                    a_data.CurrentLogic.TryAdd(a_task.OwnerId, new List<int>());
                    a_data.CurrentLogic[a_task.OwnerId].Add(logicId);
                    PotentialAction.Pool.Release(potential);
                    return true;
                }
            }
            PotentialAction.Pool.Release(potential);
            return false;
        }

        [Restores(T, "TryEndActions")]
        public static void TryEndActions(AutoActionSystem self, MapData a_data, int a_ownerId) {
            if (a_data.CurrentLogic.TryGetValue(a_ownerId, out List<int> logic)) {
                foreach (int logicId in logic) {
                    if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(logicId, out Actor _))
                        LogicSystem.Terminate(logicId, true);
                }
                a_data.CurrentLogic.Remove(a_ownerId);
            }
            a_data.CurrentTargets.Remove(a_ownerId);
        }

        [Restores(T, "StopAllActions")]
        public static void StopAllActions(AutoActionSystem self, MapData a_data) {
            a_data.WasActivated = false;
            foreach (KeyValuePair<int, List<int>> pair in a_data.CurrentLogic) {
                foreach (int logicId in pair.Value) {
                    if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(logicId, out Actor _))
                        LogicSystem.Terminate(logicId, true);
                }
            }
            a_data.CurrentLogic.Clear();
            a_data.CurrentTargets.Clear();
        }

        // An actor without MapData counts as having auto actions.
        [Restores(T, "HasAutoActions")]
        public static bool HasAutoActions(AutoActionSystem self, int a_target, int a_owner) {
            if (!Data(self).ActiveActors.TryGetValue(a_target, out MapData data))
                return true;
            if (data.CurrentTargets.Contains(a_owner) && data.CurrentLogic.TryGetValue(a_owner, out List<int> logic) && logic.Count > 0)
                return true;
            return false;
        }

        [Restores(TD, ".ctor")]
        public static void IData_Ctor(AutoActionSystem.IData self) {
            self.ActiveActors = new Dictionary<int, MapData>();
            self.ActiveActorIds = new List<int>();
        }

        // No base call natively.
        [Restores(TD, "ResetInternal")]
        public static void IData_ResetInternal(AutoActionSystem.IData self) {
            foreach (MapData data in self.ActiveActors.Values)
                AutoActionSystem.Instance.ReturnMapData(data);
            self.ActiveActors.Clear();
            self.ActiveActorIds.Clear();
        }

        [Restores(TM, ".ctor")]
        public static void MapData_Ctor(MapData self) {
            self.CurrentTargets = new List<int>();
            self.CurrentLogic = new Dictionary<int, List<int>>();
        }

        [Restores(TM, "Init")]
        public static void MapData_Init(MapData self, int a_id, ActionMap_Activated a_map) {
            self.ActorId = a_id;
            self.SetMap(a_map);
        }

        [Restores(TM, "Clear")]
        public static void MapData_Clear(MapData self) {
            self.CurrentTargets.Clear();
            self.CurrentLogic.Clear();
            self.ActorId = -1;
            self.WasActivated = false;
        }

        [Restores(TM, "SetMap")]
        public static void MapData_SetMap(MapData self, ActionMap a_map) {
            self.PrevMap = a_map as ActionMap_Activated;
            self.CurrentTargets.Clear();
            self.CurrentLogic.Clear();
            self.WasActivated = false;
        }
    }
}

namespace GGT.Recovery.States {
    // Constructors whose native body is only the base ctor call (ScriptableObject / PropertyAttribute, which the
    // placeholder already chains to).
    public static class R7SimAAchievementCtors {
        [Restores("Core.Achievements.AchievementSO", ".ctor")]
        public static void AchievementSO_Ctor(Core.Achievements.AchievementSO self) {
        }

        [Restores("Core.Achievements.AchievementStatSO", ".ctor")]
        public static void AchievementStatSO_Ctor(Core.Achievements.AchievementStatSO self) {
        }

        [Restores("Core.Achievements.AchievementsList", ".ctor")]
        public static void AchievementsList_Ctor(Core.Achievements.AchievementsList self) {
        }

        [Restores("Core.Actors.GlobalVars_Achievements", ".ctor")]
        public static void GlobalVarsAchievements_Ctor(Core.Actors.GlobalVars_Achievements self) {
        }

        // Native stores applyToCollection = false, which PropertyAttribute() already does.
        [Restores("Core.Achievements.AchievementStatRefAttribute", ".ctor")]
        public static void AchievementStatRefAttribute_Ctor(Core.Achievements.AchievementStatRefAttribute self) {
        }
    }
}

namespace GGT.Recovery.States {
    using System.Collections.Generic;
    using Core.Actors.Actions;
    using Core.Actors.Modules;
    using Core.Grids;
    using Core.Managers;
    using Core.Sim.Systems;
    using UnityEngine;
    using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

    // Core.Actors.Actions.ActionUtils.GetActorsWithAutoActions (ISIL ActionUtils.txt): outside this pass's areas, restored
    // here because AutoActionSystem.ProcessAutoActions finds no targets without it.
    public static class R7SimAActionUtils {
        const string T = "Core.Actors.Actions.ActionUtils";

        // Native inlines LevelPosition.WorldPosition, the m_indexToGrid lookup, GridHelper's floor-to-cell and the grid
        // bounds check. The agent's own cell is checked first unless a_cells already holds it.
        [Restores(T, "GetActorsWithAutoActions")]
        public static void GetActorsWithAutoActions(int a_agent, ActionMap_Activated a_map, List<Vector2Int> a_cells, ref List<int> a_actorList, ref List<ActionLink> a_actionList) {
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_agent);
            LevelPosition levelPos = PositionModule.Component.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref levelPos).LevelIndex];
            Vector3 world = levelPos.WorldPosition;
            Vector2Int cell = new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.z));
            if (cell.x >= 0 && cell.x < grid.Width && cell.y >= 0 && cell.y < grid.Height) {
                if (a_cells.Count == 0 || !a_cells.Contains(cell))
                    GetActorsWithAutoActions(a_agent, grid, cell, a_map, ref a_actorList, ref a_actionList);
            }
            foreach (Vector2Int other in a_cells)
                GetActorsWithAutoActions(a_agent, grid, other, a_map, ref a_actorList, ref a_actionList);
        }

        [Restores(T, "GetActorsWithAutoActions")]
        public static void GetActorsWithAutoActions(int a_agent, GridManager.Grid a_grid, Vector2Int a_position, ActionMap_Activated a_map, ref List<int> a_actorList, ref List<ActionLink> a_actionList) {
            if (!a_grid.TryGetCellAtCoord(a_position, out GridCell cell))
                return;
            foreach (int actorId in cell.Actors) {
                if (a_actorList.Count != 0 && a_actorList.Contains(actorId))
                    continue;
                if (ActionKnowledgeSystem.Instance.HasAutoActions(a_agent, actorId, a_map, ref a_actionList))
                    a_actorList.Add(actorId);
            }
        }
    }
}
