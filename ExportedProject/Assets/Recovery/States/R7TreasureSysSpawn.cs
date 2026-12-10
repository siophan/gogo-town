using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Actors.Treasure;
using Core.Assets;
using Core.Calendar;
using Core.Common.Data;
using Core.Common.UIDValidation;
using Core.Debugging;
using Core.Events;
using Core.GameLogic;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.RNG;
using Core.Story;
using Core.Utils;
using RNG;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using PosC = Core.Actors.Modules.PositionModule.Component;
using LogicSpawnTrigger = Core.Actors.Treasure.TreasureSpawnRulesSO.LogicSpawnTrigger;
using TreasureBucket = Core.Actors.Treasure.TreasureSpawnRulesSO.LogicSpawnTrigger.TreasureBucket;
using RulesInstance = Core.Actors.Treasure.TreasureSpawnRulesSO.Instance;

namespace GGT.Recovery.States {
    // Treasure spawn rules: TreasureSpawnRulesSO (+Instance, LogicSpawnTrigger, TreasureBucket), the logic-driven spawner
    // (a finished logic group involving a player rolls a treasure that launches from the owner to the agent);
    // TreasureSpawnSourceModule (foragable props that drop a treasure from their bucket table onto a free neighbour cell);
    // GlobalVars_Treasures (rarity defs, rando-group weighted rolls). Translated from the isil-annotated dumps of those types
    // and objdis of TreasureSpawnSourceModule::TrySpawn / HasSafeSpawnPositions (float parts).
    public static class R7TreasureSysSpawn {
        const string SO = "Core.Actors.Treasure.TreasureSpawnRulesSO";
        const string RI = "Core.Actors.Treasure.TreasureSpawnRulesSO/Instance";
        const string LT = "Core.Actors.Treasure.TreasureSpawnRulesSO/LogicSpawnTrigger";
        const string TB = "Core.Actors.Treasure.TreasureSpawnRulesSO/LogicSpawnTrigger/TreasureBucket";
        const string SM = "Core.Actors.Treasure.TreasureSpawnSourceModule";
        const string GV = "Core.Actors.Treasure.GlobalVars_Treasures";
        const string GD = "Core.Actors.Treasure.GlobalVars_Treasures/Def";

        static ref LevelPosition LP(ref PosC a_posC) => ref PosC.__f_m_levelPosition(ref a_posC);
        static int LevelOf(ref LevelPosition a_pos) => LevelPosition.__f_m_level(ref a_pos).LevelIndex;

        static bool IsTreasureFlagOn() => StoryManager.Instance.GetFlagValue(GlobalVars_Flags.Instance.TreasureSystem.ItemId);

        static bool IsPlayer(int a_actorId) => a_actorId >= 1 && a_actorId <= 4;

        // Land or road terrain that is walkable (inlined at every safe-cell check).
        static bool IsWalkableLand(ref GridCell a_cell) {
            TerrainType terrain = a_cell.Terrain;
            if (terrain.m_category != TerrainType.ECategory.Land && terrain.m_category != TerrainType.ECategory.Road) return false;
            return (terrain.m_allowedPathingAgents & Core.Grids.Pathing.PathFilter.WALKABLE) != 0;
        }

        // ======================= TreasureSpawnRulesSO =======================

        // Native body is only the base ScriptableObject ctor call.
        [Restores(SO, ".ctor")]
        public static void SO_Ctor(TreasureSpawnRulesSO self) { }

        // ---------------- Instance ----------------

        [Restores(RI, ".ctor")]
        public static void Instance_Ctor(RulesInstance self) { }

        [Restores(RI, ".cctor")]
        public static void Instance_Cctor() => RulesInstance.__f_s_table() = new WeightedOptionTable<TreasureActorType>();

        [Restores(RI, "OnCreatedInternal")]
        public static void Instance_OnCreatedInternal(RulesInstance self) =>
            GlobalEvents.OnLogicCompleting.AddListener(new Action<int, int, int, LogicGroup, CalendarTime>(self.EVENT_OnLogicComplete));

        [Restores(RI, "OnDisposeInternal")]
        public static void Instance_OnDisposeInternal(RulesInstance self) =>
            GlobalEvents.OnLogicCompleting.RemoveListener(new Action<int, int, int, LogicGroup, CalendarTime>(self.EVENT_OnLogicComplete));

        // A finished logic group listed in a trigger, involving one of the trigger's actor types, may launch a treasure
        // from the owner to the agent. Native inlines TreasureBucket.BuildSpawnTable.
        [Restores(RI, "EVENT_OnLogicComplete")]
        public static void Instance_EVENT_OnLogicComplete(RulesInstance self, int a_logicId, int a_agentId, int a_ownerId, LogicGroup a_logicGroup, CalendarTime a_time) {
            if (!IsPlayer(a_agentId) && !IsPlayer(a_ownerId)) return;
            PosC posC = PosC.Components.Get(a_agentId);
            LevelData levelData = SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(LevelOf(ref LP(ref posC)), null);
            if (!levelData.EnableTreasureSpawning) return;
            ETreasureBiomeTag tags = levelData.BiomeTags;
            LogicSpawnTrigger[] triggers = self.Source.m_triggers;
            for (int i = 0; i < triggers.Length; i++) {
                LogicSpawnTrigger trigger = triggers[i];
                if (trigger.Group != a_logicGroup) continue;
                if (!self.Involves(trigger.Involving, a_agentId, a_ownerId)) continue;
                RulesInstance.__f_s_table().Clear();
                TreasureBucket.BuildSpawnTable(trigger.TreasureBuckets, a_time, tags, ref RulesInstance.__f_s_table());
                RulesInstance.__f_s_table().AddOption(null, trigger.EmptyWeight);
                foreach (TreasureActorType treasure in trigger.Treasure) {
                    if (RulesInstance.CanSpawn(treasure, a_time, tags))
                        RulesInstance.__f_s_table().AddOption(treasure, trigger.DefaultWeight);
                }
                self.TrySpawn(a_ownerId, a_agentId, a_time, RulesInstance.__f_s_table());
            }
        }

        // Native inlines IsInValidWindow.
        [Restores(RI, "CanSpawn")]
        public static bool Instance_CanSpawn(TreasureActorType a_type, CalendarTime a_time, ETreasureBiomeTag a_biomeTags) {
            if (!IsTreasureFlagOn()) return false;
            if (a_type.m_isHiddenContent) return false;
            if (a_type.SpawnBiomes == 0) return false;
            if (a_type.SpawnWindows != null && a_type.SpawnWindows.Length > 0 && !RulesInstance.IsInValidWindow(a_type.SpawnWindows, a_time))
                return false;
            return (a_type.SpawnBiomes & a_biomeTags) != 0;
        }

        [Restores(RI, "CanSpawn")]
        public static bool Instance_CanSpawn(TreasureActorType a_type, ETreasureBiomeTag a_biomeTags) {
            if (!IsTreasureFlagOn()) return false;
            if (a_type.m_isHiddenContent) return false;
            if (a_type.SpawnBiomes == 0) return false;
            return (a_type.SpawnBiomes & a_biomeTags) != 0;
        }

        [Restores(RI, "IsInValidWindow")]
        public static bool Instance_IsInValidWindow(TimeWindow[] a_spawnWindow, CalendarTime a_time) {
            foreach (TimeWindow window in a_spawnWindow) {
                if (window == null) continue;
                if (window.IsInTimeWindow(SingletonManager<CalendarManager>.Instance.m_data, a_time)) return true;
            }
            return false;
        }

        // Native inlines ActorManager.TryGetActor.
        [Restores(RI, "Involves")]
        public static bool Instance_Involves(RulesInstance self, ActorType[] a_actors, int a_agentId, int a_ownerId) {
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_agentId, out Actor agent)
                && self.Involves(a_actors, Actor.__f_m_actorType(agent))) return true;
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_ownerId, out Actor owner)
                && self.Involves(a_actors, Actor.__f_m_actorType(owner))) return true;
            return false;
        }

        [Restores(RI, "Involves")]
        public static bool Instance_Involves(RulesInstance self, ActorType[] a_actors, ActorType a_actorType) {
            foreach (ActorType type in a_actors) {
                if (type == a_actorType) return true;
            }
            return false;
        }

        [Restores(RI, "TrySpawn")]
        public static void Instance_TrySpawn(RulesInstance self, int a_fromTarget, int a_toTarget, CalendarTime a_time, WeightedOptionTable<TreasureActorType> a_treasure) {
            if (!PosC.Components.TryGet(a_toTarget, out PosC posC)) return;
            if (!GlobalVars_Treasures.Instance.TryRoll(GlobalVars_Treasures.ESpawnType.Spawn, a_treasure, out TreasureActorType type, false, true)) return;
            if (type == null) return;
            TreasureProxyActorType proxy = type.GetProxy();
            if (proxy == null) return;
            int id = TreasureProxyActorType.GetOrCreateTreasureProxy(type, proxy, LP(ref posC), a_time, -1);
            FluxOp_TreasureLaunch.From(id);
            PosC.ShufflePosition(id, LP(ref posC), 0.25f, 0.5f, true);
            RotationModule.Component.RandomiseRotation(id);
        }

        // ---------------- LogicSpawnTrigger / TreasureBucket ----------------

        [Restores(LT, "Contains")]
        public static bool Trigger_Contains(ref LogicSpawnTrigger self, TreasureActorType a_treasureActorType) {
            if (self.Treasure.Contains(a_treasureActorType)) return true;
            TreasureBucket[] buckets = self.TreasureBuckets;
            for (int i = 0; i < buckets.Length; i++) {
                if (buckets[i].Treasure.Contains(a_treasureActorType)) return true;
            }
            return false;
        }

        [Restores(TB, ".ctor")]
        public static void Bucket_Ctor(TreasureBucket self) { }

        [Restores(TB, "BuildSpawnTable")]
        public static void Bucket_BuildSpawnTable(TreasureBucket[] a_buckets, CalendarTime a_time, ETreasureBiomeTag a_tags, ref WeightedOptionTable<TreasureActorType> a_table) {
            for (int i = 0; i < a_buckets.Length; i++) {
                TreasureBucket bucket = a_buckets[i];
                foreach (TreasureActorType treasure in bucket.Treasure) {
                    if (RulesInstance.CanSpawn(treasure, a_time, a_tags))
                        a_table.AddOption(treasure, treasure.BaseWeight + bucket.Weight);
                }
            }
        }

        // ======================= TreasureSpawnSourceModule =======================

        [Restores(SM, ".ctor")]
        public static void Source_Ctor(TreasureSpawnSourceModule self) => self.Name = "Treasure Spawn Source";

        [Restores(SM, ".cctor")]
        public static void Source_Cctor() {
            TreasureSpawnSourceModule.__f_s_table() = new WeightedOptionTable<TreasureActorType>();
            TreasureSpawnSourceModule.__f_s_cellCache() = new List<int>();
            TreasureSpawnSourceModule.__f_s_safeSpawnPositions() = new List<LevelPosition>();
        }

        // Native inlines GridHelper.GetClosestIndexAtWorldPosition(grid, world, true, out index).
        [Restores(SM, "HasSafeSpawnPositions")]
        public static bool Source_HasSafeSpawnPositions(int a_owner) {
            PosC posC = PosC.Components.Get(a_owner);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelOf(ref LP(ref posC))];
            if (!grid.GetClosestIndexAtWorldPosition(LP(ref posC).WorldPosition, true, out int index)) return false;
            TreasureSpawnSourceModule.__f_s_cellCache().Clear();
            grid.GetNeighbourIndexes(index, ref TreasureSpawnSourceModule.__f_s_cellCache());
            foreach (int neighbour in TreasureSpawnSourceModule.__f_s_cellCache()) {
                if (!grid.TryGetCellAtIndex(neighbour, out GridCell cell)) continue;
                if (!IsWalkableLand(ref cell)) continue;
                if (cell.IsFreeFromProps()) return true;
            }
            return false;
        }

        // Native inlines GetClosestIndexAtWorldPosition and Grid2D.TryGetCellAtIndex.
        [Restores(SM, "GetSafeSpawnPositions")]
        public static bool Source_GetSafeSpawnPositions(int a_owner, ref List<LevelPosition> a_positions) {
            PosC posC = PosC.Components.Get(a_owner);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelOf(ref LP(ref posC))];
            if (!grid.GetClosestIndexAtWorldPosition(LP(ref posC).WorldPosition, true, out int index)) return false;
            TreasureSpawnSourceModule.__f_s_cellCache().Clear();
            grid.GetNeighbourIndexes(index, ref TreasureSpawnSourceModule.__f_s_cellCache());
            foreach (int neighbour in TreasureSpawnSourceModule.__f_s_cellCache()) {
                if (!grid.TryGetCellAtIndex(neighbour, out GridCell cell)) continue;
                if (!IsWalkableLand(ref cell)) continue;
                if (!cell.IsFreeFromProps()) continue;
                a_positions.Add(cell.ToLevelPosition(a_owner));
            }
            return a_positions.Count > 0;
        }

        // A foragable prop (a_owner) drops a rolled treasure from its own position onto a random free neighbour cell.
        [Restores(SM, "TrySpawn")]
        public static void Source_TrySpawn(CalendarTime a_time, int a_owner, int a_agent) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_owner, out Actor actor)) return;
            if (!Actor.__f_m_actorType(actor).HasModule<TreasureSpawnSourceModule>(out TreasureSpawnSourceModule module)) return;
            if (module.PotentialSpawns == null || module.PotentialSpawns.Length == 0) return;
            if (!module.ChanceToCatch.GetTransitoryChance()) return;
            if (!PosC.Components.TryGet(a_owner, out PosC posC)) return;
            TreasureSpawnSourceModule.__f_s_safeSpawnPositions().Clear();
            if (!TreasureSpawnSourceModule.GetSafeSpawnPositions(a_owner, ref TreasureSpawnSourceModule.__f_s_safeSpawnPositions())) return;
            if (!Rando.transitory.TryGetRandomElement(TreasureSpawnSourceModule.__f_s_safeSpawnPositions(), out LevelPosition pos)) return;
            pos.Set(LevelPosition.__f_m_position(ref pos) + new Vector3(0.5f, 0f, 0.5f));
            LevelData levelData = SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(LevelOf(ref LP(ref posC)), null);
            TreasureSpawnSourceModule.__f_s_table().Clear();
            TreasureBucket.BuildSpawnTable(module.PotentialSpawns, a_time, levelData.BiomeTags, ref TreasureSpawnSourceModule.__f_s_table());
            if (TreasureSpawnSourceModule.__f_s_table().Options.Count == 0) return;
            if (!GlobalVars_Treasures.Instance.TryRoll(GlobalVars_Treasures.ESpawnType.Spawn, TreasureSpawnSourceModule.__f_s_table(), out TreasureActorType type, false, false))
                return;
            TreasureProxyActorType proxy = type.GetProxy();
            int id = TreasureProxyActorType.GetOrCreateTreasureProxy(type, proxy, LP(ref posC), a_time, -1);
            FluxOp_TreasureLaunch.From(id);
            PosC.ShufflePosition(id, pos, 0.1f, 0.75f, true);
            RotationModule.Component.RandomiseRotation(id);
        }

        [Restores(SM, "CanSpawn")]
        public static bool Source_CanSpawn(int a_actorId, CalendarTime a_time, bool a_checkPositions, bool a_checkChance) {
            if (!IsTreasureFlagOn()) return false;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            if (!Actor.__f_m_actorType(actor).HasModule<TreasureSpawnSourceModule>(out TreasureSpawnSourceModule module)) return false;
            if (module.PotentialSpawns == null || module.PotentialSpawns.Length == 0) return false;
            if (a_checkChance && !module.ChanceToCatch.GetTransitoryChance()) return false;
            if (a_checkPositions && !TreasureSpawnSourceModule.HasSafeSpawnPositions(a_actorId)) return false;
            PosC posC = PosC.Components.Get(a_actorId);
            LevelData levelData = SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(LevelOf(ref LP(ref posC)), null);
            TreasureSpawnSourceModule.__f_s_table().Clear();
            TreasureBucket.BuildSpawnTable(module.PotentialSpawns, a_time, levelData.BiomeTags, ref TreasureSpawnSourceModule.__f_s_table());
            return TreasureSpawnSourceModule.__f_s_table().Options.Count > 0;
        }

        [Restores(SM, "HasModule")]
        public static bool Source_HasModule(int a_actorId, bool a_checkChance) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            if (!Actor.__f_m_actorType(actor).HasModule<TreasureSpawnSourceModule>(out TreasureSpawnSourceModule module)) return false;
            if (module.PotentialSpawns == null || module.PotentialSpawns.Length <= 0) return false;
            if (!a_checkChance) return true;
            return module.ChanceToCatch.GetTransitoryChance();
        }

        [Restores(SM, "HasValidSpawns")]
        public static bool Source_HasValidSpawns(TreasureSpawnSourceModule self, ETreasureBiomeTag a_tags, CalendarTime a_time) {
            TreasureBucket[] buckets = self.PotentialSpawns;
            for (int i = 0; i < buckets.Length; i++) {
                foreach (TreasureActorType treasure in buckets[i].Treasure) {
                    if (RulesInstance.CanSpawn(treasure, a_time, a_tags)) return true;
                }
            }
            return false;
        }

        [Restores(SM, "HasValidSpawns")]
        public static bool Source_HasValidSpawns(TreasureSpawnSourceModule self, ETreasureBiomeTag a_tags) {
            TreasureBucket[] buckets = self.PotentialSpawns;
            for (int i = 0; i < buckets.Length; i++) {
                foreach (TreasureActorType treasure in buckets[i].Treasure) {
                    if (RulesInstance.CanSpawn(treasure, a_tags)) return true;
                }
            }
            return false;
        }

        [Restores(SM, "Contains")]
        public static bool Source_Contains(TreasureSpawnSourceModule self, TreasureActorType a_treasureActorType) {
            TreasureBucket[] buckets = self.PotentialSpawns;
            for (int i = 0; i < buckets.Length; i++) {
                if (buckets[i].Treasure.Contains(a_treasureActorType)) return true;
            }
            return false;
        }

        // ======================= GlobalVars_Treasures =======================

        [Restores(GV, ".ctor")]
        public static void Vars_Ctor(GlobalVars_Treasures self) { }

        [Restores(GD, ".ctor")]
        public static void Def_Ctor(GlobalVars_Treasures.Def self) { }

        [Restores(GV, "set_Instance")]
        public static void Vars_SetInstance(GlobalVars_Treasures value) => GlobalVars_Treasures.s_instance = value;

        // Native does not call base.OnCreate.
        [Restores(GV, "OnCreate")]
        public static void Vars_OnCreate(GlobalVars_Treasures self) => GlobalVars_Treasures.Instance = self;

        // Native does not call base.OnGameExit.
        [Restores(GV, "OnGameExit")]
        public static void Vars_OnGameExit(GlobalVars_Treasures self) {
            GlobalVars_Treasures.s_rarityWeights = null;
            GlobalVars_Treasures.Instance = null;
        }

        [Restores(GV, "get_RarityWeights")]
        public static int[] Vars_RarityWeights(GlobalVars_Treasures self) {
            if (GlobalVars_Treasures.s_rarityWeights == null) {
                Array values = Enum.GetValues(typeof(ETreasureRarity));
                GlobalVars_Treasures.s_rarityWeights = new int[values.Length];
                for (int i = 0; i < values.Length; i++) {
                    GlobalVars_Treasures.Def def = GlobalVars_Treasures.Instance.GetDef((ETreasureRarity)i);
                    GlobalVars_Treasures.s_rarityWeights[i] = def != null ? def.Weight : 0;
                }
            }
            return GlobalVars_Treasures.s_rarityWeights;
        }

        [Restores(GV, "GetRarityForWeight")]
        public static ETreasureRarity Vars_GetRarityForWeight(GlobalVars_Treasures self, int a_weight) {
            foreach (GlobalVars_Treasures.Def def in self.m_rarities) {
                if (def.Weight == a_weight) return def.Rarity;
            }
            Log.Error((object)string.Format("No def for {0}", a_weight), null);
            return ETreasureRarity.Common;
        }

        static DataSource<DataSourceValue<string>.Data>.Ref RandoGroup(GlobalVars_Treasures self, GlobalVars_Treasures.ESpawnType a_spawnType) {
            switch (a_spawnType) {
                case GlobalVars_Treasures.ESpawnType.Ambient: return self.m_ambientRandoGroup;
                case GlobalVars_Treasures.ESpawnType.Spawn: return self.m_spawnedRandoGroup;
                default: throw new ArgumentOutOfRangeException("a_spawnType", a_spawnType, null);
            }
        }

        // Rolls the table weighted by the spawn type's rando history; unless deferred, reports the result (or a miss).
        [Restores(GV, "TryRoll")]
        public static bool Vars_TryRoll(GlobalVars_Treasures self, GlobalVars_Treasures.ESpawnType a_spawnType, WeightedOptionTable<TreasureActorType> a_table,
            out TreasureActorType a_result, bool a_deferResultReport, bool a_debug) {
            a_result = null;
            if (a_table.Options.Count == 0) return false;
            Rando.transitory.Reinitialise();
            DataSource<DataSourceValue<string>.Data>.Ref group = RandoGroup(self, a_spawnType);
            RandoGameData.Instance.GetHistory(group).ModifyTable(a_table, WeightedOptionTable<TreasureActorType>.Modification.Add);
            if (!a_table.TryRoll(Rando.transitory, out a_result)) return false;
            if (a_result != null) {
                if (!a_deferResultReport)
                    RandoGameData.Instance.GetHistory(group).AddHistory(((IUIDSource)a_result).ID);
                return true;
            }
            if (!a_deferResultReport) RandoGameData.Instance.GetHistory(group).AddMiss();
            return false;
        }

        [Restores(GV, "ReportResult")]
        public static void Vars_ReportResult(GlobalVars_Treasures self, GlobalVars_Treasures.ESpawnType a_spawnType, TreasureActorType a_type) {
            DataSource<DataSourceValue<string>.Data>.Ref group = RandoGroup(self, a_spawnType);
            if (a_type != null) {
                RandoGameData.Instance.GetHistory(group).AddHistory(((IUIDSource)a_type).ID);
                return;
            }
            // Native inlines History.AddMiss.
            RandoGameData.Instance.GetHistory(group).AddMiss();
        }
    }
}
