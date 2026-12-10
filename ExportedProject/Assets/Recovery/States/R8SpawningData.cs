using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Actors.Wander;
using Core.Calendar;
using Core.Calendar.Agenda.Events;
using Core.Common;
using Core.Data;
using Core.GameData;
using Core.GameData.Data;
using Core.GameLogic;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using Core.Managers;
using Core.NPC;
using Core.Player;
using Core.Sim.Systems.Agenda;
using Core.Spawning;
using Core.Stats;
using Core.Story;
using Core.Tools.Extensions;
using Core.UI.Visuals.Notifications;
using Core.Utils;
using RNG;
using Unity.Profiling;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using PosC = Core.Actors.Modules.PositionModule.Component;
using StatC = Core.Actors.Modules.StatModule.Component;
using TextNotification = Core.UI.Visuals.Notifications.NotificationStyleSO.TextNotification;

namespace GGT.Recovery.States {
    // Core.Spawning.NPCSpawnData (+SpawnGroup types) and Core.Spawning.AgendaSpawnData: world spawn providers
    // (in-world NPC groups, agenda-event spawnables).
    public static class R8SpawningNPCData {
        const string T = "Core.Spawning.NPCSpawnData";

        [Restores(T, ".ctor")]
        public static void Ctor(NPCSpawnData self) {
            self.s_weightedNPCTable = new WeightedOptionTable<NPCDefSO>();
        }

        [Restores(T, "get_CanSpawn")]
        public static bool get_CanSpawn(NPCSpawnData self) => SingletonManager<StoryManager>.Instance.IsFlagActive(self.CanSpawnFlag);

        [Restores(T, "get_CanSpawnIn")]
        public static bool get_CanSpawnIn(NPCSpawnData self) => SingletonManager<StoryManager>.Instance.IsFlagActive(self.CanSpawnFlag);

        [Restores(T, "get_CanSpawnOut")]
        public static bool get_CanSpawnOut(NPCSpawnData self) => SingletonManager<StoryManager>.Instance.IsFlagActive(self.CanSpawnFlag);

        [Restores(T, "EDITOR_GetAllCandidates")]
        public static void EDITOR_GetAllCandidates(NPCSpawnData self, ref List<ISpawnable> a_candidates) {
            foreach (NPCSpawnData.SpawnGroup_InWorld group in self.InWorldSpawns)
                a_candidates.AddRange(group.NPCDefs);
        }

        [Restores(T, "CanSpawnGroup")]
        public static bool CanSpawnGroup(CalendarTime a_time, NPCSpawnData.SpawnGroup a_group, CalendarData a_data) {
            if (a_group.SpawnCondition != null && !a_group.SpawnCondition.Evaluate(a_time, a_data)) return false;
            if (a_group.SpawnTime == null) return true;
            return a_group.SpawnTime.IsInTimeWindow(a_data, a_time);
        }

        [Restores(T, "GetSpawnables")]
        public static void GetSpawnables(NPCSpawnData self, CalendarTime a_time, AgendaEvent_Spawn a_spawnEvent, ref List<ISpawnable> a_spawnables) {
        }

        [Restores(T, "TrySpawnIn", IsStatic = false)]
        public static void TrySpawnIn(NPCSpawnData self, CalendarTime a_time) {
            CalendarData data = SingletonManager<CalendarManager>.Instance.m_data;
            foreach (NPCSpawnData.SpawnGroup_InWorld group in self.InWorldSpawns) {
                if (group.AppearCondition != null && !group.AppearCondition.Evaluate(a_time, data)) continue;
                if (!NPCSpawnData.CanSpawnGroup(a_time, group, data)) continue;
                foreach (NPCDefSO npc in group.NPCDefs)
                    NPCSpawnData.TrySpawnIn(a_time, self, npc);
            }
        }

        [Restores(T, "TrySpawnOut", IsStatic = false)]
        public static void TrySpawnOut(NPCSpawnData self, CalendarTime a_time) {
            CalendarData data = SingletonManager<CalendarManager>.Instance.m_data;
            foreach (NPCSpawnData.SpawnGroup_InWorld group in self.InWorldSpawns) {
                if (group.SpawnTime.IsInTimeWindow(data, a_time)) continue;
                foreach (NPCDefSO npc in group.NPCDefs)
                    NPCSpawnData.TrySpawnOut(npc);
            }
        }

        [Restores(T, "TrySpawnIn", IsStatic = true)]
        public static void TrySpawnIn(CalendarTime a_time, NPCSpawnData a_data, NPCDefSO a_npc) {
            bool exists = NPCUtils.DoesUniqueNPCExist(a_npc, out int uniqueId);
            if (exists && !SpawnedActorComponent.Components.Has(uniqueId)) return;
            int actorId = -1;
            if (exists) {
                if (NPCSpawnData.IsHidden(uniqueId)) {
                    NPCSpawnData.ShowNPC(a_npc, uniqueId);
                    actorId = uniqueId;
                }
            } else {
                actorId = NPCSpawnData.CreateNPC(a_time, a_data, a_npc);
            }
            NPCSpawnData.InitStats(actorId);
        }

        [Restores(T, "InitStats")]
        public static void InitStats(int a_actorId) {
            StatC statC = default;
            if (a_actorId <= 0) return;
            if (!StatC.Components.TryGet(a_actorId, out statC)) return;
            statC.AddNoTickStat(GlobalVars_Stats.Instance.LeaveStat);
            statC.Commit(true);
        }

        [Restores(T, "TrySpawnOut", IsStatic = true)]
        public static void TrySpawnOut(NPCDefSO a_npc) {
            if (!NPCUtils.DoesUniqueNPCExist(a_npc, out int uniqueId)) return;
            if (!SpawnedActorComponent.Components.Has(uniqueId)) return;
            if (IDiscoverable.IsDiscovered(a_npc)) return;
            NPCSpawnData.HideNPC(a_npc, uniqueId);
        }

        [Restores(T, "IsHidden")]
        public static bool IsHidden(int a_actorId) {
            if (!VisualModule.Component.Components.TryGet(a_actorId, out VisualModule.Component _)) return false;
            return !DisabledActors.CanProcessActions(a_actorId, false);
        }

        [Restores(T, "ShowNPC")]
        public static void ShowNPC(NPCDefSO a_npc, int a_actorId) {
            if (!NPCSpawnData.TryGetSpawnPosition(a_npc, out int _, out LevelPosition position)) return;
            DisabledActors.EnableActor(a_actorId, true);
            PosC.SetPosition(a_actorId, position, true, false, false);
            StatType leaveStat = GlobalVars_Stats.Instance.LeaveStat;
            StatC statC = StatC.Components.Get(a_actorId);
            statC.ClearStat(leaveStat);
            statC.Commit(true);
            GlobalVars.Get<GlobalVars_Logic>().TriggerSpawnIn(a_actorId);
        }

        [Restores(T, "HideNPC")]
        public static void HideNPC(NPCDefSO a_npc, int a_actorId) {
            StatType leaveStat = GlobalVars_Stats.Instance.LeaveStat;
            StatC statC = StatC.Components.Get(a_actorId);
            int cap = statC.GetCap(leaveStat, true);
            if (statC.GetRawStatValue(leaveStat, false) >= cap) return;
            statC.AddRawValue(leaveStat, cap, true);
            statC.Commit(true);
        }

        [Restores(T, "CreateNPC")]
        public static int CreateNPC(CalendarTime a_time, NPCSpawnData a_data, NPCDefSO a_npc) {
            if (!NPCSpawnData.TryGetSpawnPosition(a_npc, out int targetId, out LevelPosition position)) return -1;
            Actor actor = a_npc.CreateActor(position, false);
            SpawnedActorComponent spawned = SpawnedActorComponent.Create(a_time, a_data, a_npc);
            SpawnedActorComponent.Components.Add(Actor.__f_m_id(actor), spawned, false, false);
            WanderModule.Component.AddWanderTarget(Actor.__f_m_id(actor), targetId, 3);
            if (a_data.m_schedule != null)
                ActorSchedule.Component.InjectSchedule(Actor.__f_m_id(actor), a_data.m_schedule, true);
            GlobalVars.Get<GlobalVars_Logic>().TriggerSpawnIn(Actor.__f_m_id(actor));
            return Actor.__f_m_id(actor);
        }

        [Restores(T, "TryGetSpawnPosition")]
        public static bool TryGetSpawnPosition(NPCDefSO a_npc, out int a_targetId, out LevelPosition a_position) {
            a_position = default;
            if (!SpawnableTargetModule.TryGetSpawnableTarget(a_npc, out a_targetId)) return false;
            PosC targetPos = PosC.Components.Get(a_targetId);
            if (!GridHelper.GetSafePosition(PosC.__f_m_levelPosition(ref targetPos), out LevelPosition safe, PathFilter.WALKABLE)) return false;
            a_position = safe;
            return true;
        }

        [Restores("Core.Spawning.NPCSpawnData/SpawnGroup", "ContainsNPC")]
        public static bool SpawnGroup_ContainsNPC(NPCSpawnData.SpawnGroup self, NPCDefSO a_npcDef) => self.NPCDefs.Contains(a_npcDef);

        [Restores("Core.Spawning.NPCSpawnData/SpawnGroup", ".ctor")]
        public static void SpawnGroup_Ctor(NPCSpawnData.SpawnGroup self) { }

        [Restores("Core.Spawning.NPCSpawnData/SpawnGroup_InWorld", ".ctor")]
        public static void SpawnGroupInWorld_Ctor(NPCSpawnData.SpawnGroup_InWorld self) { }

        [Restores("Core.Spawning.NPCSpawnData/SpawnGroup_Train", ".ctor")]
        public static void SpawnGroupTrain_Ctor(NPCSpawnData.SpawnGroup_Train self) { }
    }

    public static class R8SpawningAgendaData {
        const string T = "Core.Spawning.AgendaSpawnData";

        [Restores(T, ".cctor")]
        public static void Cctor() {
            AgendaSpawnData.s_getSpawnPosition = new ProfilerMarker("TrySpawnIn.GetSpawnPosition");
        }

        [Restores(T, ".ctor")]
        public static void Ctor(AgendaSpawnData self) { }

        [Restores(T, "get_CanSpawnIn")]
        public static bool get_CanSpawnIn(AgendaSpawnData self) => IAgendaSystem.Get.IsActive(self.m_requiredActiveEvent);

        [Restores(T, "get_CanSpawnOut")]
        public static bool get_CanSpawnOut(AgendaSpawnData self) => SpawnedActorComponent.GetSpawnedActorCount(null, self) > 0;

        [Restores(T, "get_HasActiveSpawnables")]
        public static bool get_HasActiveSpawnables(AgendaSpawnData self) => SpawnedActorComponent.GetSpawnedActorCount(null, self) > 0;

        [Restores(T, "EDITOR_GetAllCandidates")]
        public static void EDITOR_GetAllCandidates(AgendaSpawnData self, ref List<ISpawnable> a_candidates) {
            foreach (ScriptableObjectWithGUID spawnable in self.m_spawnables)
                a_candidates.Add((ISpawnable)spawnable);
        }

        [Restores(T, "TrySpawnIn")]
        public static void TrySpawnIn(AgendaSpawnData self, CalendarTime a_time) {
            if (!self.m_spawnChance.GetTransitoryChance()) return;
            if (SpawnedActorComponent.GetSpawnedActorCount(null, self) >= self.m_maxSpawns) return;
            if (!Rando.transitory.TryGetRandomElement(self.m_spawnables, out ScriptableObjectWithGUID picked)) return;
            ISpawnable spawnable = picked as ISpawnable;
            if (spawnable == null) return;
            LevelPosition position;
            using (AgendaSpawnData.s_getSpawnPosition.Auto()) {
                if (!self.GetSpawnPosition(out position)) return;
            }
            Actor actor = spawnable.Spawn(position);
            SpawnedActorComponent spawned = SpawnedActorComponent.Create(a_time, self, spawnable);
            SpawnedActorComponent.Components.Add(Actor.__f_m_id(actor), spawned, false, false);
            GlobalVars.Get<GlobalVars_Logic>().TriggerSpawnIn(Actor.__f_m_id(actor));
            if (!self.SpawnInNotification.Override) return;
            TextNotification notification = OverrideValue<TextNotification>.__f_m_value(ref self.SpawnInNotification);
            notification.TriggerTime = a_time.MinuteCount;
            NotificationData.Add(notification);
        }

        [Restores(T, "TrySpawnOut", IsStatic = false)]
        public static void TrySpawnOut(AgendaSpawnData self, CalendarTime a_time) {
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                List<int> actorList = actors;
                if (SpawnedActorComponent.GetSpawnedActors(null, self, ref actorList) == 0) return;
                CalendarData data = SingletonManager<CalendarManager>.Instance.m_data;
                bool spawnedOut = false;
                foreach (int actorId in actorList) {
                    SpawnedActorComponent spawned = SpawnedActorComponent.Components.Get(actorId);
                    int secondsPerMinute = data.SecondsPerMinute;
                    int arrivalMinute = (int)Math.Floor(spawned.ArrivalTime.TotalTimeInSeconds / secondsPerMinute);
                    CalendarTime leaveTime = default;
                    leaveTime.TotalTimeInSeconds = (arrivalMinute + self.m_durationPerSpawn) * data.SecondsPerMinute;
                    leaveTime.Refresh(data);
                    if (a_time.TotalTimeInSeconds > leaveTime.TotalTimeInSeconds) {
                        self.TrySpawnOut(actorId);
                        spawnedOut = true;
                    }
                }
                if (spawnedOut && self.SpawnOutNotification.Override)
                    NotificationData.Add(OverrideValue<TextNotification>.__f_m_value(ref self.SpawnOutNotification));
            }
        }

        [Restores(T, "TrySpawnOut", IsStatic = false)]
        public static void TrySpawnOutActor(AgendaSpawnData self, int a_actorId) {
            SingletonManager<ActorManager>.Instance.DestroyActor(a_actorId, false);
        }

        [Restores(T, "GetSpawnPosition")]
        public static bool GetSpawnPosition(AgendaSpawnData self, out LevelPosition a_levelPosition) {
            a_levelPosition = default;
            LevelData levelData = GameModeData.Instance.__f_m_primaryLevelData(SingletonManager<GameDataManager>.Instance.m_worldInstanceData);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[levelData.LevelIndex];
            if (grid == null) return false;
            using (ThreadSafeListPool<int>.Get(out List<int> pooledCells)) {
                List<int> cells = pooledCells;
                if (self.m_spawnPlayerProximity.Override) {
                    foreach (int playerId in SingletonManager<PlayerManager>.Instance.ActiveActorIds) {
                        PosC playerPos = PosC.Components.Get(playerId);
                        if (PositionModule.Component.LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref playerPos)).LevelIndex != Grid2D.__f_m_level(grid).LevelIndex) continue;
                        GridHelper.GetCellsInRadius(grid, PosC.__f_m_levelPosition(ref playerPos).WorldPosition,
                            OverrideValue<int>.__f_m_value(ref self.m_spawnPlayerProximity), ref cells);
                    }
                    for (int i = cells.Count - 1; i >= 0; i--) {
                        grid.TryGetCellAtIndex(cells[i], out GridCell cell);
                        if (!cell.IsEmptyCell(true)) cells.RemoveAt(i);
                    }
                }
                cells.Shuffle();
                foreach (int cellIndex in cells) {
                    GridCell cell = Grid2D<GridCell>.__f_m_cells(grid)[cellIndex];
                    TerrainType terrain = cell.Terrain;
                    if (terrain.m_category != (TerrainType.ECategory)2 && terrain.m_category != (TerrainType.ECategory)4) continue;
                    if ((terrain.m_allowedPathingAgents & PathFilter.WALKABLE) == 0) continue;
                    a_levelPosition = new LevelPosition(cell.WorldPosition, Grid2D.__f_m_level(grid));
                    return true;
                }
                using (ThreadSafeListPool<int>.Get(out List<int> pooledProps)) {
                    List<int> props = pooledProps;
                    if (self.m_propProximity != null) {
                        for (int i = 0; i < self.m_propProximity.Length; i++)
                            self.GetPropsOnThisMap(self.m_propProximity[i], grid, ref props);
                    }
                    props.Shuffle();
                    using (ThreadSafeListPool<LevelPosition>.Get(out List<LevelPosition> positions)) {
                        foreach (int propId in props) {
                            positions.Clear();
                            PosC propPos = PosC.Components.Get(propId);
                            LevelPosition propLevelPos = PosC.__f_m_levelPosition(ref propPos);
                            Vector3 world = propLevelPos.WorldPosition;
                            Vector2Int origin = new Vector2Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.z));
                            if (origin.x < 0 || origin.x >= grid.Width || origin.y < 0 || origin.y >= grid.Height) continue;
                            // spiral search: right, up, left, down with a growing leg length, 49 steps
                            int dir = 0, dx = 0, dy = 0, leg = 1;
                            for (int step = 0; step < 49; step++) {
                                switch (dir) {
                                    case 0: dx++; if (dx == leg) dir = 1; break;
                                    case 1: dy++; if (dy == leg) dir = 2; break;
                                    case 2: dx--; if (-dx == leg) dir = 3; break;
                                    case 3: dy--; if (-dy == leg) { dir = 0; leg++; } break;
                                }
                                if (!grid.TryGetCellAtCoord(new Vector2Int(dx + origin.x, origin.y + dy), out GridCell cell)) continue;
                                if (!cell.IsEmptyCell(true)) continue;
                                if (!cell.Terrain.m_NPCCanIdle) continue;
                                positions.Add(new LevelPosition(cell.WorldPosition, Vector3.zero,
                                    PositionModule.Component.LevelPosition.__f_m_level(ref propLevelPos)));
                                if (Rando.transitory.TryGetRandomElement(positions, out LevelPosition chosen)) {
                                    a_levelPosition = chosen;
                                    return true;
                                }
                                break;
                            }
                        }
                        return false;
                    }
                }
            }
        }

        [Restores(T, "GetPropsOnThisMap")]
        public static void GetPropsOnThisMap(AgendaSpawnData self, PropActorType a_prop, GridManager.Grid a_grid, ref List<int> a_list) {
            if (!SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(a_prop, out HashSet<int> actors)) return;
            foreach (int actorId in actors) {
                if (a_grid.Actors.Contains(actorId)) a_list.Add(actorId);
            }
        }

        [Restores(T, "FindCellsWithProp")]
        public static void FindCellsWithProp(AgendaSpawnData self, PropActorType a_prop, GridManager.Grid a_grid, ref List<int> a_value) {
            if (!SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(a_prop, out HashSet<int> actors)) return;
            foreach (int actorId in actors) {
                a_grid.Actors.Contains(actorId);
            }
        }
    }
}
