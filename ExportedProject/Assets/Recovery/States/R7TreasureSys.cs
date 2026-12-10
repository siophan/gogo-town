using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Assets;
using Core.Calendar;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Story;
using Core.Utils;
using RNG;
using Unity.Profiling;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using PosC = Core.Actors.Modules.PositionModule.Component;
using IData = Core.Actors.Treasure.TreasureSystem.IData;
using SpawnGroup = Core.Actors.Treasure.TreasureSystem.IData.SpawnGroup;
using SpawnData = Core.Actors.Treasure.TreasureSystem.IData.SpawnData;
using TreasureBucket = Core.Actors.Treasure.TreasureSpawnRulesSO.LogicSpawnTrigger.TreasureBucket;

namespace GGT.Recovery.States {
    // Core.Actors.Treasure.TreasureSystem (+IData, SpawnGroup, SpawnData), TreasureSystemData and AmbientTreasureComponent:
    // the ambient treasure spawner. Every m_spawnTickRate minutes one player is ticked: an ambient treasure proxy (ProxyGroup)
    // and an ambient foragable source prop (SourceGroup) may spawn near them; each tick one spawn per group is checked for
    // removal (far from every player, not presented, not interacted with). Translated from isil-annotated/TreasureSystem*.txt,
    // TreasureSystemData.txt, AmbientTreasureComponent.txt and objdis of DoSpawn / DoSpawnSource / TryGetValidPosition /
    // IsWithinRangeOfPlayer (float parts).
    public static class R7TreasureSys {
        const string T = "Core.Actors.Treasure.TreasureSystem";
        const string TI = "Core.Actors.Treasure.TreasureSystem/IData";
        const string TG = "Core.Actors.Treasure.TreasureSystem/IData/SpawnGroup";
        const string TS = "Core.Actors.Treasure.TreasureSystem/IData/SpawnData";
        const string TD = "Core.Actors.Treasure.TreasureSystemData";
        const string AC = "Core.Actors.Treasure.AmbientTreasureComponent";

        static IData Data(TreasureSystem self) => SimSystem<IData>.__f_m_instanceData(self);
        static TreasureSystemData SysData(TreasureSystem self) => TreasureSystem.__f_m_data(self);

        // Native: virtual get_Data().LocalTime.m_calendarTime (copied / MinuteCount read).
        static CalendarTime Now(TreasureSystem self) => TimeManager.LocalTimeTicker.__f_m_calendarTime(Data(self).LocalTime);

        static ref LevelPosition LP(ref PosC a_posC) => ref PosC.__f_m_levelPosition(ref a_posC);
        static int LevelOf(ref LevelPosition a_pos) => LevelPosition.__f_m_level(ref a_pos).LevelIndex;

        // ======================= TreasureSystem =======================

        // base("Treasure System"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
        [Restores(T, ".ctor")]
        public static void Ctor(TreasureSystem self) {
            SimSystem.__bf_Id(self) = "Treasure System";
            self.ProfileMarker = new ProfilerMarker("Treasure System System");
        }

        [Restores(T, ".cctor")]
        public static void Cctor() => TreasureSystem.__f_s_table() = new WeightedOptionTable<TreasureActorType>();

        [Restores(T, "TickInternal")]
        public static void TickInternal(TreasureSystem self) {
            Data(self).ClearPlayerPositionCache();
            if (!Data(self).HasInitialized) {
                self.CollateExistingActors();
                Data(self).HasInitialized = true;
            }
            bool active = StoryManager.Instance.GetFlagValue(GlobalVars_Flags.Instance.TreasureSystem.ItemId);
            self.DoRemoveCheck(ref Data(self).ProxyGroup, !active);
            self.DoRemoveCheck(ref Data(self).SourceGroup, !active);
            if (!active) return;
            if (Data(self).LastSpawnTick + TreasureSystem.__f_m_spawnTickRate(self) > Now(self).MinuteCount) return;
            Data(self).LastSpawnTick = Now(self).MinuteCount;
            if (Data(self).LastTickedPlayerId >= SingletonManager<PlayerManager>.Instance.m_players.Count)
                Data(self).LastTickedPlayerId = 0;
            Data(self).LastTickedPlayerId++;
            self.TickPlayer(Data(self).LastTickedPlayerId);
            self.CleanRemainingSpawns();
        }

        [Restores(T, "TickPlayer")]
        public static void TickPlayer(TreasureSystem self, int a_playerId) {
            int index = a_playerId - 1;
            if (index < 0 || index >= Data(self).ProxyGroup.LastSpawnTime.Length || index >= Data(self).SourceGroup.LastSpawnTime.Length) {
                Debug.LogError(string.Format("Error, Treasure System Spawn Time Array is hard coded to 4 players, unable to support actor with id {0}", a_playerId));
                return;
            }
            // Native inlines CanSpawnOnLevel.
            if (!self.CanSpawnOnLevel(a_playerId, out PosC posC, out ETreasureBiomeTag tags)) return;
            LevelData.Level level = LevelPosition.__f_m_level(ref LP(ref posC));
            TreasureSystemData data = SysData(self);

            // Ambient treasure proxies.
            int lastProxy = Data(self).ProxyGroup.LastSpawnTime[index];
            int proxyCount = IData.GetCount(a_playerId, ref Data(self).ProxyGroup.ActiveQueue);
            if ((data.AmbientVariables.MaxPerPlayer > 0 && proxyCount >= data.AmbientVariables.MaxPerPlayer)
                || IData.IsAtMaxCapForLevel(level, data.AmbientVariables.MaxPerLevel, ref Data(self).ProxyGroup)) {
                Data(self).ProxyGroup.SetSpawn(index, Now(self).MinuteCount);
            } else if (lastProxy + data.AmbientVariables.TimeBetweenSpawns <= Now(self).MinuteCount
                && Data(self).HasMovedMinDistance(a_playerId, Data(self).ProxyGroup, data.AmbientVariables.PlayerMoveDistanceBetweenSpawns, out LevelPosition proxyPos)
                && self.DoSpawn(a_playerId, ref posC, tags)) {
                Data(self).ProxyGroup.SetSpawn(index, Now(self).MinuteCount, proxyPos);
            }

            // Ambient foragable sources.
            int lastSource = Data(self).SourceGroup.LastSpawnTime[index];
            int sourceCount = IData.GetCount(a_playerId, ref Data(self).SourceGroup.ActiveQueue);
            if ((data.ForagableVariables.MaxPerPlayer > 0 && sourceCount >= data.ForagableVariables.MaxPerPlayer)
                || IData.IsAtMaxCapForLevel(level, data.ForagableVariables.MaxPerLevel, ref Data(self).SourceGroup)) {
                Data(self).SourceGroup.SetSpawn(index, Now(self).MinuteCount);
            } else if (lastSource + data.ForagableVariables.TimeBetweenSpawns <= Now(self).MinuteCount
                && Data(self).HasMovedMinDistance(a_playerId, Data(self).SourceGroup, data.ForagableVariables.PlayerMoveDistanceBetweenSpawns, out LevelPosition sourcePos)
                && self.DoSpawnSource(a_playerId, ref posC, tags)) {
                Data(self).SourceGroup.SetSpawn(index, Now(self).MinuteCount, sourcePos);
            }
        }

        [Restores(T, "CanSpawnOnLevel")]
        public static bool CanSpawnOnLevel(TreasureSystem self, int a_playerId, out PosC a_positionC, out ETreasureBiomeTag a_biomeTags) {
            a_positionC = default;
            a_biomeTags = default;
            if (!PosC.Components.TryGet(a_playerId, out a_positionC)) return false;
            LevelData levelData = SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(LevelOf(ref LP(ref a_positionC)), null);
            if (!levelData.EnableTreasureSpawning || levelData.BiomeTags == 0) return false;
            a_biomeTags = levelData.BiomeTags;
            return true;
        }

        // Non-ambient (logic spawned) treasure proxies vanish NonAmbientDespawnTime minutes after creation.
        [Restores(T, "CleanRemainingSpawns")]
        public static void CleanRemainingSpawns(TreasureSystem self) {
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                TreasureProxyActorType.Component.Components.GetActors(actors);
                int now = Now(self).MinuteCount;
                foreach (int id in actors) {
                    if (AmbientTreasureComponent.Components.Has(id)) continue;
                    if (LimboComponent.Components.Has(id)) continue;
                    if (!TreasureProxyActorType.Component.Components.TryGet(id, out TreasureProxyActorType.Component proxyC)) continue;
                    if (proxyC.CreationTimeInMinutes <= 0) continue;
                    if (proxyC.IsPresenting) continue;
                    if (now - proxyC.CreationTimeInMinutes < SysData(self).NonAmbientDespawnTime) continue;
                    TreasureProxyActorType.ReturnTreasureProxy(id, true);
                }
            }
        }

        // Native inlines TryGetNext, IsOkToCheckRemove, TryRemove and ActorManager.TryGetActor.
        [Restores(T, "DoRemoveCheck")]
        public static void DoRemoveCheck(TreasureSystem self, ref SpawnGroup a_spawnGroup, bool a_ignoreDistanceCheck) {
            if (!TreasureSystem.TryGetNext(ref a_spawnGroup, out SpawnData spawn)) return;
            bool remove = self.IsOkToCheckRemove(spawn) && (a_ignoreDistanceCheck || self.TryRemove(spawn));
            if (!remove) {
                spawn.RemoveCheckCount++;
                a_spawnGroup.ActiveQueue.Enqueue(spawn);
                return;
            }
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(spawn.Id, out Actor actor)
                && Actor.__f_m_actorType(actor) is TreasureProxyActorType)
                TreasureProxyActorType.ReturnTreasureProxy(spawn.Id, true);
            else
                SingletonManager<ActorManager>.Instance.DestroyActor(spawn.Id, false);
            Data(self).SpawnDataPool.Push(spawn);
        }

        [Restores(T, "TryGetNext")]
        public static bool TryGetNext(ref SpawnGroup a_spawnGroup, out SpawnData a_spawnData) {
            while (a_spawnGroup.ActiveQueue.Count > 0) {
                if (!a_spawnGroup.ActiveQueue.TryDequeue(out a_spawnData)) continue;
                if (TreasureSystem.IsValidActor(a_spawnData.Id)) return true;
                break;
            }
            a_spawnData = null;
            return false;
        }

        [Restores(T, "IsValidActor")]
        public static bool IsValidActor(int a_id) =>
            SingletonManager<ActorManager>.Instance.HasActor(a_id, true) && AmbientTreasureComponent.Components.Has(a_id);

        [Restores(T, "IsOkToCheckRemove")]
        public static bool IsOkToCheckRemove(TreasureSystem self, SpawnData a_spawnData) {
            if (Data(self).PlayerOnLevel(a_spawnData) && a_spawnData.RemoveCheckCount < SysData(self).MinRemoveCheckCount) return false;
            if (LogicSystem.IsAnythingInteractingWith(a_spawnData.Id)) return false;
            if (TreasureProxyActorType.Component.Components.TryGet(a_spawnData.Id, out TreasureProxyActorType.Component proxyC)
                && proxyC.IsPresenting) return false;
            return true;
        }

        [Restores(T, "TryRemove")]
        public static bool TryRemove(TreasureSystem self, SpawnData a_spawnData) {
            PosC posC = PosC.Components.Get(a_spawnData.Id);
            return !Data(self).IsWithinRangeOfPlayer(ref posC, SysData(self).DespawnDistance, -1);
        }

        // Rebuilds both queues from the saved AmbientTreasureComponents (first tick after load).
        [Restores(T, "CollateExistingActors")]
        public static void CollateExistingActors(TreasureSystem self) {
            foreach (KeyValuePair<int, AmbientTreasureComponent> entry in AmbientTreasureComponent.Components.Actors) {
                int id = entry.Key;
                ActorType type = SingletonManager<ActorManager>.Instance.GetActorType(id);
                PosC posC = PosC.Components.Get(id);
                SpawnGroup group = type is TreasureProxyActorType ? Data(self).ProxyGroup : Data(self).SourceGroup;
                group.ActiveQueue.Enqueue(Data(self).Get(id, entry.Value.AssociatedPlayerId, LP(ref posC)));
            }
        }

        [Restores(T, "DoSpawn")]
        public static bool DoSpawn(TreasureSystem self, int a_playerId, ref PosC a_posC, ETreasureBiomeTag a_biomeTags) {
            TreasureSystemData data = SysData(self);
            if (IData.IsAtMaxCapForLevel(LevelPosition.__f_m_level(ref LP(ref a_posC)), data.AmbientVariables.MaxPerLevel, ref Data(self).ProxyGroup)) return false;
            if (IData.GetCount(a_playerId, ref Data(self).ProxyGroup.ActiveQueue) >= data.AmbientVariables.MaxPerPlayer) return false;
            TreasureSystem.__f_s_table().Clear();
            CalendarTime time = Now(self);
            // Native inlines TreasureBucket.BuildSpawnTable.
            TreasureBucket.BuildSpawnTable(data.PotentialAmbientSpawns, time, a_biomeTags, ref TreasureSystem.__f_s_table());
            if (TreasureSystem.__f_s_table().Options.Count == 0) return false;
            if (!GlobalVars_Treasures.Instance.TryRoll(GlobalVars_Treasures.ESpawnType.Ambient, TreasureSystem.__f_s_table(), out TreasureActorType type, true, false))
                return false;
            if (type == null) {
                GlobalVars_Treasures.Instance.ReportResult(GlobalVars_Treasures.ESpawnType.Ambient, null);
                return false;
            }
            if (!self.TryGetValidPosition(LP(ref a_posC), type.RequiredTerrainType, out LevelPosition pos)) return false;
            if (Data(self).IsNearby(pos, Data(self).ProxyGroup.ActiveQueue, data.AmbientVariables.MinDistanceBetweenSpawns)) return false;
            GlobalVars_Treasures.Instance.ReportResult(GlobalVars_Treasures.ESpawnType.Ambient, type);
            TreasureProxyActorType proxy = type.GetProxy();
            int id = TreasureProxyActorType.GetOrCreateTreasureProxy(type, proxy, pos, Now(self), -1);
            AmbientTreasureComponent.Components.Add(id, new AmbientTreasureComponent { AssociatedPlayerId = a_playerId }, false, false);
            Data(self).ProxyGroup.ActiveQueue.Enqueue(Data(self).Get(id, a_playerId, pos));
            pos.Set(pos.WorldPosition + new Vector3(0.5f, 0f, 0.5f));
            PosC.ShufflePosition(id, pos, 0f, 0.25f, true);
            RotationModule.Component.RandomiseRotation(id);
            return true;
        }

        [Restores(T, "DoSpawnSource")]
        public static bool DoSpawnSource(TreasureSystem self, int a_playerId, ref PosC a_posC, ETreasureBiomeTag a_biomeTags) {
            TreasureSystemData data = SysData(self);
            if (IData.IsAtMaxCapForLevel(LevelPosition.__f_m_level(ref LP(ref a_posC)), data.ForagableVariables.MaxPerLevel, ref Data(self).SourceGroup)) return false;
            if (IData.GetCount(a_playerId, ref Data(self).SourceGroup.ActiveQueue) >= data.ForagableVariables.MaxPerPlayer) return false;
            using (ThreadSafeListPool<PropActorType>.Get(out List<PropActorType> props)) {
                CalendarTime time = Now(self);
                // Native inlines TreasureSystemData.GetValidAmbientForagables.
                PropActorType[] foragables = data.PotentialAmbientForagables;
                for (int i = 0; i < foragables.Length; i++) {
                    PropActorType candidate = foragables[i];
                    if (candidate.HasModule<TreasureSpawnSourceModule>(out TreasureSpawnSourceModule candidateModule)
                        && candidateModule.HasValidSpawns(a_biomeTags, time))
                        props.Add(candidate);
                }
                if (props.Count == 0) return false;
                Rando.transitory.Reinitialise();
                if (!Rando.transitory.TryGetRandomElement(props, out PropActorType prop)) return false;
                if (prop == null) return false;
                if (!prop.HasModule<TreasureSpawnSourceModule>(out TreasureSpawnSourceModule module)) return false;
                if (!self.TryGetValidPosition(LP(ref a_posC), module.RequiredTerrainType, out LevelPosition pos)) return false;
                if (Data(self).IsNearby(pos, Data(self).SourceGroup.ActiveQueue, data.ForagableVariables.MinDistanceBetweenSpawns)) return false;
                // Native inlines ActorManager.CreateActorWithPosition(prop, pos) with its default arguments.
                Actor actor = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(prop, pos, -1, null, "", -1, false, false, false, 0);
                AmbientTreasureComponent.Components.Add(actor.Id, new AmbientTreasureComponent { AssociatedPlayerId = a_playerId }, false, false);
                Data(self).SourceGroup.ActiveQueue.Enqueue(Data(self).Get(actor.Id, a_playerId, pos));
                return true;
            }
        }

        // Picks a random point MinSpawnDistance..MaxSpawnDistance away from the root, then a random cell among the 49 spiral
        // neighbours of that point that is empty and of a required terrain (any walkable land/road when none is required).
        [Restores(T, "TryGetValidPosition")]
        public static bool TryGetValidPosition(TreasureSystem self, LevelPosition a_rootPosition, TerrainType[] a_requiredTerrainTypes, out LevelPosition a_posOut) {
            a_posOut = default;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelOf(ref a_rootPosition)];
            if (grid == null) return false;
            float angle = UnityEngine.Random.Range(0f, 6.2831855f);
            int minDistance = SysData(self).MinSpawnDistance;
            int maxDistance = SysData(self).MaxSpawnDistance;
            float distance = Mathf.Sqrt(UnityEngine.Random.Range(minDistance * minDistance, maxDistance * maxDistance));
            float dz = Mathf.Sin(angle) * distance;
            float dx = Mathf.Cos(angle) * distance;
            Vector3 world = a_rootPosition.WorldPosition + new Vector3(dx, 0f, dz);
            int level = LevelOf(ref a_rootPosition);
            using (ThreadSafeListPool<int>.Get(out List<int> cells)) {
                // Native inlines GridHelper.WorldToGridCoordinates(grid, world + Vector3.zero, false, out coords).
                Vector3 gridPos = world + Vector3.zero;
                Vector2Int coords = new Vector2Int(Mathf.FloorToInt(gridPos.x), Mathf.FloorToInt(gridPos.z));
                if (coords.x >= 0 && coords.x < grid.Width && coords.y >= 0 && coords.y < grid.Height) {
                    int dir = 0, ox = 0, oy = 0, leg = 1;
                    for (int i = 0; i < 49; i++) {
                        switch (dir) {
                            case 0: ox++; if (ox == leg) dir = 1; break;
                            case 1: oy++; if (oy == leg) dir = 2; break;
                            case 2: ox--; if (-ox == leg) dir = 3; break;
                            case 3: oy--; if (-oy == leg) { dir = 0; leg++; } break;
                        }
                        if (!grid.TryGetCellAtCoord(new Vector2Int(coords.x + ox, coords.y + oy), out GridCell cell)) continue;
                        if (a_requiredTerrainTypes == null) continue;
                        if (a_requiredTerrainTypes.Length == 0) {
                            TerrainType terrain = cell.Terrain;
                            if (terrain.m_category != TerrainType.ECategory.Land && terrain.m_category != TerrainType.ECategory.Road) continue;
                            if ((terrain.m_allowedPathingAgents & Core.Grids.Pathing.PathFilter.WALKABLE) == 0) continue;
                        }
                        if (!cell.IsSpecificTerrainType(a_requiredTerrainTypes)) continue;
                        if (!cell.IsEmptyCell(true)) continue;
                        if (cell.Terrain.m_category == TerrainType.ECategory.Water && !grid.CellHasWalkableNeighbour(ref cell)) continue;
                        cells.Add(cell.Index);
                    }
                }
                if (!Rando.transitory.TryGetRandomElement(cells, out int cellIndex)) return false;
                GridCell chosen = Grid2D<GridCell>.__f_m_cells(grid)[cellIndex];
                LevelPosition.__f_m_level(ref a_posOut) = new LevelData.Level(level);
                a_posOut.Set(chosen.WorldPosition);
                return true;
            }
        }

        // ======================= IData =======================

        [Restores(TI, ".ctor")]
        public static void IData_Ctor(IData self) {
            self.ProxyGroup = new SpawnGroup();
            self.SourceGroup = new SpawnGroup();
            self.SpawnDataPool = new Stack<SpawnData>();
            IData.__f_m_playerPositionCache(self) = new List<PosC>();
        }

        [Restores(TI, "Get")]
        public static SpawnData IData_Get(IData self, int a_id, int a_associatedPlayerId, LevelPosition a_position) {
            if (!self.SpawnDataPool.TryPop(out SpawnData data)) return new SpawnData(a_id, a_associatedPlayerId, a_position);
            data.Id = a_id;
            data.AssociatedPlayerId = a_associatedPlayerId;
            data.Position = a_position;
            data.RemoveCheckCount = 0;
            return data;
        }

        [Restores(TI, "Return")]
        public static void IData_Return(IData self, SpawnData a_data) => self.SpawnDataPool.Push(a_data);

        [Restores(TI, "GetCount")]
        public static int IData_GetCount(int a_playerId, ref Queue<SpawnData> a_data) {
            int count = 0;
            foreach (SpawnData data in a_data) {
                if (data.AssociatedPlayerId == a_playerId) count++;
            }
            return count;
        }

        [Restores(TI, "IsAtMaxCapForLevel")]
        public static bool IData_IsAtMaxCapForLevel(LevelData.Level a_level, int a_cap, ref SpawnGroup a_group) {
            if (a_cap <= 0) return false;
            if (a_group.ActiveQueue.Count < a_cap) return false;
            int count = 0;
            foreach (SpawnData data in a_group.ActiveQueue) {
                if (LevelOf(ref data.Position) != a_level.LevelIndex) continue;
                count++;
                if (count >= a_cap) return true;
            }
            return count >= a_cap;
        }

        [Restores(TI, "HasMovedMinDistance")]
        public static bool IData_HasMovedMinDistance(IData self, int a_playerId, SpawnGroup a_group, int a_distance, out LevelPosition a_currentPosition) {
            PosC posC = PosC.Components.Get(a_playerId);
            a_currentPosition = LP(ref posC);
            LevelPosition last = a_group.LastPlayerPosition[a_playerId - 1];
            if (LevelOf(ref last) <= 0 || LevelOf(ref a_currentPosition) != LevelOf(ref last)) return true;
            Vector3 lastPos = LevelPosition.__f_m_position(ref last);
            Vector3 curPos = LevelPosition.__f_m_position(ref a_currentPosition);
            return Vector2.Distance(new Vector2(lastPos.x, lastPos.z), new Vector2(curPos.x, curPos.z)) >= a_distance;
        }

        [Restores(TI, "ClearPlayerPositionCache")]
        public static void IData_ClearPlayerPositionCache(IData self) => IData.__f_m_playerPositionCache(self).Clear();

        [Restores(TI, "CachePlayerPositions")]
        public static void IData_CachePlayerPositions(IData self) {
            List<PosC> cache = IData.__f_m_playerPositionCache(self);
            cache.Clear();
            foreach (int id in SingletonManager<PlayerManager>.Instance.ActiveActorIds)
                IData.__f_m_playerPositionCache(self).Add(PosC.Components.Get(id));
        }

        [Restores(TI, "IsWithinRangeOfPlayer")]
        public static bool IData_IsWithinRangeOfPlayer(IData self, ref PosC a_posC, int a_range, int a_actorToIgnore) {
            if (IData.__f_m_playerPositionCache(self).Count == 0) self.CachePlayerPositions();
            foreach (PosC player in IData.__f_m_playerPositionCache(self)) {
                PosC p = player;
                if (a_actorToIgnore != -1 && p.ActorId == a_actorToIgnore) continue;
                if (LevelOf(ref LP(ref p)) != LevelOf(ref LP(ref a_posC))) continue;
                Vector3 pw = LP(ref p).WorldPosition;
                Vector3 aw = LP(ref a_posC).WorldPosition;
                if (Vector2.Distance(new Vector2(pw.x, pw.z), new Vector2(aw.x, aw.z)) <= a_range) return true;
            }
            return false;
        }

        [Restores(TI, "PlayerOnLevel")]
        public static bool IData_PlayerOnLevel(IData self, SpawnData a_spawnData) {
            if (IData.__f_m_playerPositionCache(self).Count == 0) self.CachePlayerPositions();
            PosC posC = PosC.Components.Get(a_spawnData.Id);
            int level = LevelOf(ref LP(ref posC));
            foreach (PosC player in IData.__f_m_playerPositionCache(self)) {
                PosC p = player;
                if (LevelOf(ref LP(ref p)) == level) return true;
            }
            return false;
        }

        [Restores(TI, "IsNearby")]
        public static bool IData_IsNearby(IData self, LevelPosition a_posOut, Queue<SpawnData> a_sources, int a_minDistance) {
            int minSq = a_minDistance * a_minDistance;
            Vector3 w = a_posOut.WorldPosition;
            foreach (SpawnData source in a_sources) {
                if (LevelOf(ref source.Position) != LevelOf(ref a_posOut)) continue;
                Vector3 s = source.Position.WorldPosition;
                float dz = w.z - s.z;
                float dx = w.x - s.x;
                if ((float)minSq > dx * dx + dz * dz) return true;
            }
            return false;
        }

        // ======================= SpawnGroup / SpawnData =======================

        [Restores(TG, ".ctor")]
        public static void SpawnGroup_Ctor(SpawnGroup self) {
            self.LastSpawnTime = new int[4];
            self.LastPlayerPosition = new LevelPosition[4];
            self.ActiveQueue = new Queue<SpawnData>();
        }

        [Restores(TG, "SetSpawn")]
        public static void SpawnGroup_SetSpawn(SpawnGroup self, int a_index, int a_minuteCount, LevelPosition a_currentPosition) {
            self.LastSpawnTime[a_index] = a_minuteCount;
            self.LastPlayerPosition[a_index] = a_currentPosition;
        }

        [Restores(TG, "SetSpawn")]
        public static void SpawnGroup_SetSpawn(SpawnGroup self, int a_index, int a_minuteCount) => self.LastSpawnTime[a_index] = a_minuteCount;

        [Restores(TS, ".ctor")]
        public static void SpawnData_Ctor(SpawnData self, int a_id, int a_associatedPlayerId, LevelPosition a_position) {
            self.Id = a_id;
            self.AssociatedPlayerId = a_associatedPlayerId;
            self.Position = a_position;
            self.RemoveCheckCount = 0;
        }

        // ======================= TreasureSystemData =======================

        // Native body is only the base ScriptableObject ctor call.
        [Restores(TD, ".ctor")]
        public static void Data_Ctor(TreasureSystemData self) { }

        [Restores(TD, "get_IsTreasureSystemActive")]
        public static bool Data_IsTreasureSystemActive() =>
            StoryManager.Instance.GetFlagValue(GlobalVars_Flags.Instance.TreasureSystem.ItemId);

        // Every ambient treasure not hidden content (the tags are not checked natively).
        [Restores(TD, "GetAllPotentialSpawns")]
        public static void Data_GetAllPotentialSpawns(TreasureSystemData self, ETreasureBiomeTag a_tags, ref HashSet<TreasureActorType> a_actors) {
            foreach (TreasureBucket bucket in self.PotentialAmbientSpawns) {
                foreach (TreasureActorType treasure in bucket.Treasure) {
                    if (!treasure.m_isHiddenContent) a_actors.Add(treasure);
                }
            }
        }

        // Same body as TreasureBucket.BuildSpawnTable over PotentialAmbientSpawns (native inlines it).
        [Restores(TD, "GetPotentialSpawns")]
        public static void Data_GetPotentialSpawns(TreasureSystemData self, ETreasureBiomeTag a_tags, CalendarTime a_time, ref WeightedOptionTable<TreasureActorType> a_table) =>
            TreasureBucket.BuildSpawnTable(self.PotentialAmbientSpawns, a_time, a_tags, ref a_table);

        [Restores(TD, "GetAllPotentialAmbientForagables")]
        public static void Data_GetAllPotentialAmbientForagables(TreasureSystemData self, ETreasureBiomeTag a_tags, ref HashSet<PropActorType> a_out) {
            PropActorType[] foragables = self.PotentialAmbientForagables;
            for (int i = 0; i < foragables.Length; i++) {
                PropActorType prop = foragables[i];
                if (prop.HasModule<TreasureSpawnSourceModule>(out TreasureSpawnSourceModule module) && module.HasValidSpawns(a_tags))
                    a_out.Add(prop);
            }
        }

        [Restores(TD, "GetValidAmbientForagables")]
        public static void Data_GetValidAmbientForagables(TreasureSystemData self, ETreasureBiomeTag a_tags, CalendarTime a_time, ref List<PropActorType> a_out) {
            PropActorType[] foragables = self.PotentialAmbientForagables;
            for (int i = 0; i < foragables.Length; i++) {
                PropActorType prop = foragables[i];
                if (prop.HasModule<TreasureSpawnSourceModule>(out TreasureSpawnSourceModule module) && module.HasValidSpawns(a_tags, a_time))
                    a_out.Add(prop);
            }
        }

        [Restores(TD, "Contains")]
        public static bool Data_Contains(TreasureSystemData self, TreasureActorType a_treasureActorType) {
            TreasureBucket[] buckets = self.PotentialAmbientSpawns;
            for (int i = 0; i < buckets.Length; i++) {
                if (buckets[i].Treasure.Contains(a_treasureActorType)) return true;
            }
            PropActorType[] foragables = self.PotentialAmbientForagables;
            for (int i = 0; i < foragables.Length; i++) {
                if (foragables[i].HasModule<TreasureSpawnSourceModule>(out TreasureSpawnSourceModule module) && module.Contains(a_treasureActorType))
                    return true;
            }
            return false;
        }

        // ======================= AmbientTreasureComponent =======================

        [Restores(AC, "TryGet")]
        public static bool Ambient_TryGet(ref AmbientTreasureComponent self, int a_actorId) =>
            AmbientTreasureComponent.Components.TryGet(a_actorId, out self);

        [Restores(AC, "Add")]
        public static void Ambient_Add(ref AmbientTreasureComponent self, int a_actorId, bool a_replaceIfExists) =>
            AmbientTreasureComponent.Components.Add(a_actorId, self, a_replaceIfExists, false);

        [Restores(AC, "Commit")]
        public static void Ambient_Commit(ref AmbientTreasureComponent self, bool a_triggerChangeEvent) =>
            AmbientTreasureComponent.Components.Commit(self, a_triggerChangeEvent);

        [Restores(AC, "TryGetInChildren")]
        public static bool Ambient_TryGetInChildren(ref AmbientTreasureComponent self, int a_parentId, out IActorComponent a_component, out int a_actorId) {
            bool found = AmbientTreasureComponent.Components.TryGetInChildren(a_parentId, out AmbientTreasureComponent child, out a_actorId);
            a_component = child;
            return found;
        }

        [Restores(AC, "ClearComponents")]
        public static void Ambient_ClearComponents(ref AmbientTreasureComponent self) => AmbientTreasureComponent.Components.ClearComponents();

        [Restores(AC, "Dispose")]
        public static void Ambient_Dispose(ref AmbientTreasureComponent self) => self.Commit(true);

        [Restores(AC, "Serialize")]
        public static void Ambient_Serialize(ref AmbientTreasureComponent self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(AC, "SerializeChild")]
        public static void Ambient_SerializeChild(ref AmbientTreasureComponent self, Serializer a_serializer) =>
            a_serializer.AddInt(91, ref self.AssociatedPlayerId, 0);

        [Restores(AC, "SetDefaultValues")]
        public static void Ambient_SetDefaultValues(ref AmbientTreasureComponent self) { }
    }
}
