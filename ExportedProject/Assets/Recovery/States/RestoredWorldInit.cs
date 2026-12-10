using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Assets;
using Core.Calendar;
using Core.Common;
using Core.Grids;
using Core.Grids.Expandable;
using Core.Grids.Pathing;
using Core.Input.Wrapper;
using Core.Level;
using Core.Level.InitData;
using Core.Managers;
using Core.Sim.Systems;
using Core.Utils;
using Unity.Profiling;
using UnityEngine;

namespace GGT.Recovery.States {
    // World / grid creation on the GameState_Run_In new-game path, translated from native code.
    public static class RestoredWorldInit {
        // ---------------- LevelData.Level (struct wrapping the level index) ----------------
        [Restores("Core.Level.LevelData/Level", "get_IsValid")]
        public static bool Level_IsValid(ref LevelData.Level self) => self.LevelIndex > 0;
        [Restores("Core.Level.LevelData/Level", "op_Implicit")]
        public static int Level_ToInt(LevelData.Level v) => v.LevelIndex;
        [Restores("Core.Level.LevelData/Level", "op_Implicit")]
        public static LevelData.Level Level_FromInt(int v) { var l = default(LevelData.Level); l.LevelIndex = v; return l; }
        [Restores("Core.Level.LevelData/Level", "Equals")]
        public static bool Level_EqualsObj(ref LevelData.Level self, object a_obj) => a_obj is LevelData.Level o && o.LevelIndex == self.LevelIndex;
        [Restores("Core.Level.LevelData/Level", "Equals")]
        public static bool Level_Equals(ref LevelData.Level self, LevelData.Level other) => self.LevelIndex == other.LevelIndex;
        [Restores("Core.Level.LevelData/Level", "Equals")]
        public static bool Level_EqualsRef(ref LevelData.Level self, ref LevelData.Level other) => self.LevelIndex == other.LevelIndex;
        [Restores("Core.Level.LevelData/Level", "GetHashCode")]
        public static int Level_Hash(ref LevelData.Level self) => self.LevelIndex;
        [Restores("Core.Level.LevelData/Level", "op_Equality")]
        public static bool Level_Eq(LevelData.Level a, LevelData.Level b) => a.LevelIndex == b.LevelIndex;
        [Restores("Core.Level.LevelData/Level", "op_Inequality")]
        public static bool Level_Neq(LevelData.Level a, LevelData.Level b) => a.LevelIndex != b.LevelIndex;
        [Restores("Core.Level.LevelData/Level", "ResolveLevel")]
        public static LevelData Level_Resolve(ref LevelData.Level self) => SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(self.LevelIndex, null);
        [Restores("Core.Level.LevelData/Level", "GetGUIDSlow")]
        public static UID Level_Guid(ref LevelData.Level self) {
            var level = SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(self.LevelIndex, null);
            return level != null ? level.GUID : default(UID);
        }
        [Restores("Core.Level.LevelData/Level", "GetLevelName")]
        public static string Level_Name(ref LevelData.Level self) {
            var level = SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(self.LevelIndex, null);
            return level != null ? level.name : null;
        }

        [Restores("Core.Assets.AssetManager", "GetLevelSOByLevelIndex")]
        public static LevelData GetLevelSOByLevelIndex(AssetManager self, int a_index, LevelData a_defaultValue) {
            if (a_index <= 0) return a_defaultValue;
            if (self.m_indexToLevelSO == null) throw new ArgumentNullException("dictionary");
            return self.m_indexToLevelSO.TryGetValue(a_index, out var level) ? level : a_defaultValue;
        }

        [Restores("Core.Assets.AssetManager", "GetAssetWithName")]
        public static T GetAssetWithName<T>(AssetManager self, string a_name, bool a_ignoreCase) where T : ScriptableObjectWithGUID {
            if (a_ignoreCase) a_name = a_name.ToLower();
            foreach (var asset in self.GetAssetsOfType<T>()) {
                var n = asset.m_threadSafeName;
                if (a_ignoreCase) n = n.ToLower();
                if (n == a_name) return asset;
            }
            return null;
        }

        // ---------------- LevelData terrain lookup / ExpandableGrid ----------------
        [Restores("Core.Level.LevelData", "GetTerrainData")]
        public static TerrainType GetTerrainData(LevelData self, int a_index) =>
            self.m_world.TryGetData(a_index, out var terrain) ? terrain : self.m_defaultTerrain;

        [Restores("Core.Grids.Expandable.ExpandableGrid`1", "get_Width")]
        public static int EG_Width<T>(ExpandableGrid<T> self) => ExpandableGrid<T>.__f_m_width(self);
        [Restores("Core.Grids.Expandable.ExpandableGrid`1", "get_Height")]
        public static int EG_Height<T>(ExpandableGrid<T> self) => ExpandableGrid<T>.__f_m_height(self);
        [Restores("Core.Grids.Expandable.ExpandableGrid`1", "get_Cells")]
        public static List<ExpandableGrid<T>.Cell> EG_Cells<T>(ExpandableGrid<T> self) => ExpandableGrid<T>.__f_m_cells(self);

        [Restores("Core.Grids.Expandable.ExpandableGrid`1", "TryGetData")]
        public static bool EG_TryGetIndex<T>(ExpandableGrid<T> self, int a_index, out T a_value) {
            var cells = ExpandableGrid<T>.__f_m_cells(self);
            if (a_index >= 0 && a_index < cells.Count) {
                var cell = cells[a_index];
                if (cell.Filled) { a_value = cell.Data; return true; }
            }
            a_value = default(T);
            return false;
        }
        [Restores("Core.Grids.Expandable.ExpandableGrid`1", "TryGetData")]
        public static bool EG_TryGetPos<T>(ExpandableGrid<T> self, Vector2Int a_pos, out T a_value) =>
            EG_TryGetIndex(self, a_pos.y * ExpandableGrid<T>.__f_m_width(self) + a_pos.x, out a_value);
        [Restores("Core.Grids.Expandable.ExpandableGrid`1", "TryGetData")]
        public static bool EG_TryGetXY<T>(ExpandableGrid<T> self, int a_x, int a_y, out T a_value) =>
            EG_TryGetIndex(self, a_y * ExpandableGrid<T>.__f_m_width(self) + a_x, out a_value);

        // ---------------- Grid construction ----------------
        [Restores("Core.Grids.Grid2D", ".ctor")]
        public static void Grid2D_Ctor(Grid2D self, LevelData a_levelData, int a_instance) {
            Grid2D.__f_m_level(self) = Level_FromInt(a_levelData.LevelIndex);
            Grid2D.__bf_LevelAchievementCode(self) = a_levelData.LevelAchievementCode;
            Grid2D.__bf_Width(self) = ExpandableGrid<TerrainType>.__f_m_width(a_levelData.m_world);
            Grid2D.__bf_Height(self) = ExpandableGrid<TerrainType>.__f_m_height(a_levelData.m_world);
            Grid2D.__bf_TotalCells(self) = Grid2D.__bf_Width(self) * Grid2D.__bf_Height(self);
            self.InitGrid();
        }

        static void Grid2DFields<T>(Grid2D<T> self) {
            self.DirtyCells = new HashSet<Grid2D<T>.CellUpdateInfo>();
            self.OnCellUpdated = new Callback<int>();
            self.OnBeforeUpdateDirtyCells = new Callback<Grid2D, HashSet<Grid2D<T>.CellUpdateInfo>>();
        }
        [Restores("Core.Grids.Grid2D`1", ".ctor")]
        public static void Grid2DT_Ctor<T>(Grid2D<T> self) => Grid2DFields(self);
        [Restores("Core.Grids.Grid2D`1", ".ctor")]
        public static void Grid2DT_CtorLevel<T>(Grid2D<T> self, LevelData a_levelData, int a_instance) => Grid2DFields(self);
        [Restores("Core.Grids.Grid2D`1", "InitGrid")]
        public static void Grid2DT_InitGrid<T>(Grid2D<T> self) => Grid2D<T>.__f_m_cells(self) = new T[self.TotalCells];

        static void GridFields(GridManager.Grid self) {
            GridManager.Grid.__f_m_searchPosScratch(self) = new List<PathNode>();
            GridManager.Grid.__f_m_terrainOverrides(self) = new Dictionary<int, TerrainType>();
            self.Actors = new HashSet<int>();
            GridManager.Grid.__f_updatePathNodeNeighbours(self) = new ProfilerMarker("UpdatePathNodeNeighbours");
            GridManager.Grid.__f_updatePathingActors(self) = new ProfilerMarker("UpdatePathingActors");
            GridManager.Grid.__f_updateDirtyCells(self) = new ProfilerMarker("UpdateDirtyCell");
            GridManager.Grid.__f_m_collisionsScratch(self) = new Dictionary<PathNode, List<PathNode>>();
        }
        [Restores("Core.Grids.GridManager/Grid", ".ctor")]
        public static void Grid_Ctor(GridManager.Grid self) => GridFields(self);
        [Restores("Core.Grids.GridManager/Grid", ".ctor")]
        public static void Grid_CtorLevel(GridManager.Grid self, LevelData a_levelData, int a_instance, bool a_isStartingLevel) {
            GridFields(self);
            // The placeholder ctor chains to the parameterless base ctor, so redo Grid2D(a_levelData, a_instance)
            // here: without it the grid keeps level 0 and zero width/height/cells.
            Grid2DFields(self);
            Grid2D_Ctor(self, a_levelData, a_instance);
            GridManager.Grid.__bf_IsMaintenanceGrid(self) = a_levelData.m_hasMaintenance;
            GridManager.Grid.__bf_IsTouristLevel(self) = a_levelData.m_hasTourists;
        }

        [Restores("Core.Grids.GridCell", ".ctor")]
        public static void GridCell_Ctor(ref GridCell self, LevelData a_levelData, int a_index) {
            GridCell.__bf_Index(ref self) = a_index;
            GridCell.__bf_Actors(ref self) = new HashSet<int>();
            GridCell.__bf_Agents(ref self) = new HashSet<int>();
            self.LevelData = a_levelData;
            GridCell.__bf_Terrain(ref self) = a_levelData.GetTerrainData(a_index);
            int width = ExpandableGrid<TerrainType>.__f_m_width(a_levelData.m_world);
            int y = Mathf.FloorToInt(a_index / (float)width);
            int x = a_index - y * width;
            GridCell.__bf_Coordinates(ref self) = new Vector2Int(x, y);
            self.TerrainColliderVisDef = TileVisGroupSO.TileVisDef.NONE;
            GridCell.__bf_WorldPosition(ref self) = new Vector3(x, 0f, y);
            var def = new GridCell.CollisionDef();
            def.m_collideActorIDs = new List<int>();
            GridCell.CollisionDef.__f_m_footprintColliders(def) = new Dictionary<int, List<GridColliderShape>>();
            GridCell.__f_m_colliderDef(ref self) = def;
            self.RadiosityColHeight = Vector4.zero;
        }

        // ---------------- GridManager ----------------
        [Restores("Core.Grids.GridManager", ".ctor")]
        public static void GridManager_Ctor(GridManager self) {
            self.m_activeLevels = new Dictionary<ELocalPlayerId, LevelData.Level>();
            self.m_activeGrids = new Dictionary<ELocalPlayerId, GridManager.Grid>();
            self.m_canEditLevel = new Dictionary<ELocalPlayerId, bool>();
            self.m_worldOffsets = new Dictionary<LevelData.Level, Vector3>();
            self.m_grids = new Dictionary<LevelData.Level, GridManager.Grid>();
            self.m_newGrids = new Dictionary<LevelData.Level, GridManager.Grid>();
            self.m_indexToGrid = new GridManager.Grid[256];
            self.m_toFootprintCellsScratch = new List<GridCell>();
            self.m_actorCells = new Dictionary<int, List<GridCell>>();
            self.m_actorCellBounds = new Dictionary<int, GridManager.ActorCellBounds>();
            self.OnActorMoved = new Callback<int, GridManager.Grid, GridManager.Grid>();
            self.OnActorLevelChanged = new Callback<int, GridManager.Grid, GridManager.Grid>();
            self.OnLevelChanged = new Callback<ELocalPlayerId, LevelData.Level>();
            self.OnCellUpdated = new Callback<LevelData.Level, int>();
            self.m_pathFinding = new PathFindingManager();
            self.m_cachedGridLinks = new Dictionary<PathNode, int>();
            self.m_reservedGridPositions = new HashSet<GridManager.GridPos>();
            self.m_ignoreCollisionPairs = new HashSet<KeyValuePair<int, int>>();
            self.m_lookAheadTravelInfo = new Dictionary<GridManager.TravelInfo, int>();
        }

        const float GridSpacing = 50f;

        [Restores("Core.Grids.GridManager", "CreateGrid")]
        public static ValueTuple<LevelData.Level, GridManager.Grid> CreateGrid(GridManager self, LevelData a_levelData, int a_instance, bool a_isStartingLevel, bool a_addToGrids) {
            var grid = new GridManager.Grid(a_levelData, a_instance, a_isStartingLevel);
            var cells = Grid2D<GridCell>.__f_m_cells(grid);
            for (int i = 0; i < grid.TotalCells; i++) cells[i] = new GridCell(a_levelData, i);
            var level = Level_FromInt(a_levelData.LevelIndex);
            if (a_addToGrids) self.AddGrid(level, grid);
            var offset = self.m_nextWorldspaceOffset;
            self.m_worldOffsets.TryAdd(level, new Vector3(offset.x + GridSpacing, offset.y, offset.z));
            self.m_nextWorldspaceOffset = new Vector3(offset.x + grid.Width + GridSpacing, offset.y, offset.z);
            return new ValueTuple<LevelData.Level, GridManager.Grid>(level, grid);
        }

        [Restores("Core.Grids.GridManager", "AddGrid")]
        public static void AddGrid(GridManager self, LevelData.Level a_level, GridManager.Grid a_grid) {
            self.m_grids.Add(a_level, a_grid);
            self.m_indexToGrid[a_level.LevelIndex] = a_grid;
            if (MaintenanceSystem.Instance != null) MaintenanceSystem.Instance.AddGrid(a_grid);
            a_grid.GeneratePathNodes();
        }

        [Restores("Core.Grids.GridManager", "CreateLimbo")]
        public static void CreateLimbo(GridManager self, string a_levelName) {
            var limbo = SingletonManager<AssetManager>.Instance.GetAssetWithName<LevelData>(a_levelName, false);
            if (limbo == null) throw new Exception("Unable to find limbo level : " + a_levelName);
            GridManager.__bf_Limbo(self) = self.CreateGrid(limbo, -1, false, true).Item1;
        }

        [Restores("Core.Grids.GridManager", "CreateCustomisation")]
        public static void CreateCustomisation(GridManager self, string a_levelName, bool a_isNew) {
            var level = SingletonManager<AssetManager>.Instance.GetAssetWithName<LevelData>(a_levelName, false);
            if (level == null) throw new Exception("Unable to find customisation level : " + a_levelName);
            GridManager.__bf_Customisation(self) = self.CreateGrid(level, -1, false, true).Item1;
            if (a_isNew) SingletonManager<ActorManager>.Instance.CreateLevel(GridManager.__bf_Customisation(self), level);
        }

        [Restores("Core.Grids.GridManager", "TryGetLevelData")]
        public static bool TryGetLevelData(GridManager self, LevelData.Level a_level, out LevelData a_levelData) {
            a_levelData = SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(a_level.LevelIndex, null);
            return a_levelData != null;
        }

        // ---------------- WorldData ----------------
        [Restores("Core.Level.WorldData", "Init")]
        public static LevelData.Level Init(WorldData self, bool a_isNew) => self.Init(a_isNew, GameModeData.ExpectedPrimaryLevel);

        [Restores("Core.Level.WorldData", "Init")]
        public static LevelData.Level InitWithLevel(WorldData self, bool a_isNew, LevelData a_startingLevel) {
            var calendar = SingletonManager<CalendarManager>.Instance;
            var data = self.m_calendarData;
            calendar.m_data = data;
            calendar.m_time.TotalTimeInSeconds = (double)((float)(data.SecondsPerMinute * data.MinutesPerHour * data.HoursPerDay) * data.StartingTime);
            calendar.m_time.Refresh(calendar.m_data);

            var levels = new Dictionary<int, LevelData>();
            WorldData.BuildLevelData(a_startingLevel, ref levels);
            foreach (var pair in levels) {
                var levelData = pair.Value;
                var gridManager = SingletonManager<GridManager>.Instance;
                var level = gridManager.CreateGrid(levelData, -1, levelData == a_startingLevel, true).Item1;
                if (a_isNew) {
                    SingletonManager<ActorManager>.Instance.CreateLevel(level, levelData);
                    Core.Actors.Permissions.PermissionsDef.AssignLevelPermissions(level, levelData);
                    WorldData.AssignFitouts(level, levelData);
                }
            }
            var grids = SingletonManager<GridManager>.Instance;
            grids.CreateLimbo("LevelData_COMMON_Limbo");
            SingletonManager<GridManager>.Instance.CreateCustomisation("LevelData_COMMON_Customisation", a_isNew);
            if (a_isNew) self.InitNewLevels();
            return Level_FromInt(a_startingLevel.LevelIndex);
        }

        [Restores("Core.Level.WorldData", "BuildLevelData")]
        public static void BuildLevelData(LevelData a_startingLocation, ref Dictionary<int, LevelData> a_visited) {
            a_visited.TryAdd(a_startingLocation.LevelIndex, a_startingLocation);
            foreach (var group in a_startingLocation.m_levelInitData) {
                if (!group.Has<TransitionInitData>(out var transition)) continue;
                var target = transition.LevelRef.LevelData;
                if (target != null && !a_visited.ContainsKey(target.LevelIndex)) BuildLevelData(target, ref a_visited);
            }
        }

        [Restores("Core.Level.WorldData", "InitNewLevels")]
        public static void InitNewLevels(WorldData self) {
            var grids = SingletonManager<GridManager>.Instance;
            foreach (var pair in grids.m_newGrids) {
                grids.AddGrid(pair.Key, pair.Value);
                if (grids.TryGetLevelData(pair.Key, out var levelData))
                    SingletonManager<ActorManager>.Instance.CreateLevel(pair.Key, levelData);
            }
            grids.m_newGrids.Clear();
        }

        [Restores("Core.Level.InitData.LevelInitData/Group", "Has")]
        public static bool Group_Has<T>(LevelInitData.Group self, out T a_value) where T : LevelInitData {
            foreach (var data in self.Data) {
                if (data is T typed) { a_value = typed; return true; }
            }
            a_value = null;
            return false;
        }

        // ---------------- InstantiableSO ----------------
        [Restores("Core.Common.InstantiableSO`2", "CreateInstance")]
        public static TInstance InstantiableSO_CreateInstance<TSource, TInstance>(InstantiableSO<TSource, TInstance> self)
            where TSource : InstantiableSO<TSource, TInstance>
            where TInstance : InstantiableSO<TSource, TInstance>._Instance, new() {
            var instance = new TInstance();
            InstantiableSO<TSource, TInstance>._Instance.__bf_Source(instance) = (TSource)self;
            instance.OnCreatedInternal();
            return instance;
        }

        // Online clients get TClientInstance, the host / offline game gets THostInstance.
        [Restores("Core.Common.InstantiableMPSO`4", "CreateInstance")]
        public static TInstance InstantiableMPSO_CreateInstance<TSource, TInstance, THostInstance, TClientInstance>(InstantiableMPSO<TSource, TInstance, THostInstance, TClientInstance> self)
            where TSource : InstantiableMPSO<TSource, TInstance, THostInstance, TClientInstance>
            where TInstance : InstantiableSO<TSource, TInstance>._Instance, new()
            where THostInstance : TInstance, new()
            where TClientInstance : TInstance, new() {
            TInstance instance = (int)Core.Networking.NetworkState.CurrentState == 2 ? (TInstance)new TClientInstance() : new THostInstance();
            InstantiableSO<TSource, TInstance>._Instance.__bf_Source(instance) = (TSource)(object)self;
            instance.OnCreatedInternal();
            return instance;
        }

        // ---------------- LevelPosition / customisation spawn ----------------
        static PositionModule.Component.LevelPosition MakeLevelPosition(Vector3 a_position, LevelData.Level a_level) {
            var pos = default(PositionModule.Component.LevelPosition);
            PositionModule.Component.LevelPosition.__f_m_position(ref pos) = a_position;
            PositionModule.Component.LevelPosition.__f_m_localOffsets(ref pos) = Vector3.zero;
            PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref pos) = 0;
            PositionModule.Component.LevelPosition.__f_m_level(ref pos) = a_level;
            PositionModule.Component.LevelPosition.__bf_RawWorldPosition(ref pos) = a_position + Vector3.zero;
            PositionModule.Component.LevelPosition.__bf_RotatedWorldPosition(ref pos) = a_position + Vector3.zero;
            return pos;
        }

        [Restores("Core.Actors.Modules.PositionModule/Component/LevelPosition", ".ctor")]
        public static void LevelPosition_Ctor(ref PositionModule.Component.LevelPosition self, Vector3 a_position, LevelData.Level a_level) =>
            self = MakeLevelPosition(a_position, a_level);

        // First free PositionActorType marker on the customisation grid (cell with at most one actor), else (1,1,1).
        [Restores("Core.UI.Customisation.CustomisationSequenceHelper", "GetCustomisationPosition")]
        public static PositionModule.Component.LevelPosition GetCustomisationPosition() {
            var gridManager = SingletonManager<GridManager>.Instance;
            var customisation = GridManager.__bf_Customisation(gridManager);
            var grid = gridManager.m_indexToGrid[customisation.LevelIndex];
            var actors = SingletonManager<ActorManager>.Instance.m_actors;
            foreach (var actorId in grid.Actors) {
                if (!actors.TryGetValue(actorId, out var actor) || !(Actor.__f_m_actorType(actor) is PositionActorType)) continue;
                var component = PositionModule.Component.Components.Get(actorId);
                var level = PositionModule.Component.__f_m_levelPosition(ref component);
                var world = PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref level) == 0
                    ? PositionModule.Component.LevelPosition.__bf_RawWorldPosition(ref level)
                    : PositionModule.Component.LevelPosition.__bf_RotatedWorldPosition(ref level);
                int x = Mathf.FloorToInt(world.x), z = Mathf.FloorToInt(world.z);
                var cells = Grid2D<GridCell>.__f_m_cells(grid);
                int index = z * grid.Width + x;
                if (x < 0 || z < 0 || x >= grid.Width || index >= cells.Length) continue;
                if (GridCell.__bf_Actors(ref cells[index]).Count > 1) continue;
                return MakeLevelPosition(world, GridManager.__bf_Customisation(gridManager));
            }
            return MakeLevelPosition(Vector3.one, GridManager.__bf_Customisation(gridManager));
        }

        // ---------------- GameDataManager ----------------
        [Restores("Core.GameData.GameDataManager", "SetWorldData")]
        public static void SetWorldData(Core.GameData.GameDataManager self, WorldData a_data) {
            self.m_worldInstanceData = new GameModeData.Instance(a_data);
            self.m_worldInstanceData.ValidateExpected(Core.States.GameState_Run_In.GetActiveGameMode());
            SingletonManager<Core.Lookups.DataLookupManager>.Instance.SetWorldData(a_data);
            Core.GameData.GameDataManager.__bf_GlobalData(self) = self.m_globalDataCollection.CreateInstance();
            Core.Actors.Dockable.DockGrid.__f_s_customSizeDelegate() = Core.Actors.Dockable.DockHelper.GetItemSize;
            var setup = a_data.m_gameDataSetup;
            if (setup.TechTree != null) self.m_techTree = setup.TechTree.CreateInstance();
            if (setup.ImportExports != null) self.m_importExport = setup.ImportExports.CreateInstance();
            if (setup.Leaderboard is Core.Progression.ILeaderboardSource leaderboard) self.m_leaderboard = leaderboard.CreateLeaderboardInstance();
            if (setup.InputOutput != null) self.m_inputOutput = setup.InputOutput.CreateInstance();
            if (setup.Jailbreak != null) self.m_jailbreak = setup.Jailbreak.CreateInstance();
            if (setup.TownSettings != null) self.m_townSettings = setup.TownSettings.CreateInstance();
            var activeSetup = GameModeData.Instance.__f_m_activeWorldData(self.m_worldInstanceData).m_gameDataSetup;
            if (activeSetup.TreasureSpawning != null) self.m_treasureSpawning = activeSetup.TreasureSpawning.CreateInstance();
            self.m_guideInstance = new Core.Guide.GuideCollection.Instance(setup.GuideCollection);
            if (setup.m_discovery != null) self.m_discoveries = setup.m_discovery.CreateInstance();
            if (activeSetup.DataOverrides != null) {
                var registered = Core.GameData.GameDataManager.__bf_GlobalData(self).RegisteredInstances;
                foreach (var dataOverride in setup.DataOverrides) registered[dataOverride.RootSource.GUID] = dataOverride;
            }
            Core.Story.StoryManager.__bf_Collection(SingletonManager<Core.Story.StoryManager>.Instance) = a_data.m_storyCollection;
        }

        // ---------------- CalendarManager ----------------
        [Restores("Core.Calendar.CalendarManager", ".ctor")]
        public static void CalendarManager_Ctor(CalendarManager self) {
            self.OnNewDay = new Callback();
            self.OnNewMinute = new Callback();
        }

        [Restores("Core.Calendar.CalendarManager", "InitInternal")]
        public static void CalendarManager_InitInternal(CalendarManager self) {
            self.__base_InitInternal();
            self.m_pauseTimeOfDay = new Core.Common.StateHandler<bool>(false, self.IsTimeOfDayPaused);
            self.m_pauseTimeOfDay.OnChanged.AddListener(self.OnTimeOfDayPauseChange);
        }

        [Restores("Core.Calendar.CalendarManager", "PostInitInternal")]
        public static void CalendarManager_PostInitInternal(CalendarManager self) {
            self.m_time = default(CalendarTime);
            if (self.m_timeScaleHandle.Value <= 0) self.m_timeScaleHandle = Core.Common.StateHandler.HandleId.Create();
        }

        // ---------------- Calendar ----------------
        [Restores("Core.Calendar.CalendarTime", "Refresh")]
        public static void CalendarTime_Refresh(ref CalendarTime self, CalendarData a_data) {
            double total = self.TotalTimeInSeconds;
            int spm = a_data.SecondsPerMinute, mph = a_data.MinutesPerHour, hpd = a_data.HoursPerDay;
            int days = a_data.DaysOfTheWeek.Length, wpm = a_data.WeeksPerMonth, mps = a_data.MonthsPerSeason;
            int seasons = a_data.SeasonsPerYear.Length;
            self.MinuteCount = (int)Math.Floor(total / spm);
            self.HourCount = (int)Math.Floor(total / (spm * mph));
            self.DayCount = (int)Math.Floor(total / (spm * mph * hpd));
            self.MonthCount = (int)Math.Floor(total / (days * spm * mph * hpd * wpm));
            self.YearCount = (int)Math.Floor(total / (seasons * days * spm * mph * hpd * wpm * mps));
            float tod = (float)(total - spm * mph * hpd * self.DayCount);
            self.TimeOfDayInSeconds = tod;
            int hour = Mathf.FloorToInt(tod / (spm * mph));
            tod -= hour * spm * mph;
            int minute = Mathf.FloorToInt(tod / spm);
            tod -= minute * spm;
            self.Hour = hour;
            self.Minute = minute;
            self.Second = Mathf.FloorToInt(tod);
            int daysPerYear = days * seasons * wpm * mps;
            self.CalendarYear = Mathf.FloorToInt(self.DayCount / (float)daysPerYear);
            self.CalendarDay = self.DayCount - daysPerYear * self.CalendarYear;
            self.CalendarSeasonIndex = Mathf.FloorToInt(self.CalendarDay / (float)(days * wpm * mps));
            self.CalendarSeason = a_data.SeasonsPerYear[self.CalendarSeasonIndex];
            self.CalendarMonth = Mathf.FloorToInt(self.CalendarDay / (float)(days * wpm));
            self.CalendarDay = Mathf.FloorToInt(self.CalendarDay - days * wpm * self.CalendarMonth);
        }

        // ---------------- ActorManager / components ----------------
        [Restores("Core.Actors.ActorManager", ".ctor")]
        public static void ActorManager_Ctor(ActorManager self) {
            self.m_touchedSourceActors = new List<UID>();
            self.m_deletedSourceActors = new List<UID>();
            self.m_actorsByType = new Dictionary<ActorType, HashSet<int>>();
            self.m_actors = new Dictionary<int, Actor>();
            self.m_agents = new HashSet<int>();
            self.m_emergencies = new HashSet<int>();
            self.m_treasures = new HashSet<int>();
            self.m_uidToActors = new Dictionary<UID, Actor>();
            self.m_actorsToDestroy = new List<int>();
            self.m_delayDestroyEventCheck = new DestroyedActorPool();
            self.OnActorDestroyed = new Callback<int, ActorType>();
            self.OnConstructionDestroyed = new Callback<int, ActorType>();
            self.OnActorDestroying = new Callback<int>();
            self.OnActorCreated = new Callback<Actor>();
            self.OnParentChanged = new Callback<Actor, int, int>();
            self.m_reservedIds = new Dictionary<UID, int>();
        }

        [Restores("Core.Actors.DestroyedActorPool", ".ctor")]
        public static void DestroyedActorPool_Ctor(DestroyedActorPool self) {
            // Stack<>/Queue<> are forwarded from mscorlib in DWC.Core's references; build them from the field types.
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            foreach (var name in new[] { "m_pool", "m_queue" }) {
                var field = typeof(DestroyedActorPool).GetField(name, flags);
                field.SetValue(self, Activator.CreateInstance(field.FieldType));
            }
        }

        [Restores("Core.Actors.ActorManager", "AddModulesInternal")]
        public static void ActorManager_AddModules(ActorManager self) {
            self.m_components = new ComponentManager();
            self.AddModule(self.m_components);
        }

        [Restores("Core.Actors.ComponentManager", ".ctor")]
        public static void ComponentManager_Ctor(ComponentManager self) {
            ComponentManager.__bf_Events(self) = new ComponentManagerEvents();
            RestoredActorCreate.EnsureComponentCollections();
        }

        [Restores("Core.Actors.ComponentManagerEvents", ".ctor")]
        public static void ComponentManagerEvents_Ctor(ComponentManagerEvents self) {
            ComponentManagerEvents.__f_m_events(self) = new Dictionary<Type, ComponentManagerEvents.ComponentEvents>();
            ComponentManagerEvents.__f_m_eventsByActor(self) = new Dictionary<int, Dictionary<Type, ComponentManagerEvents.ComponentEvents>>();
        }

        [Restores("Core.Actors.ComponentManager", "get_Instance")]
        public static ComponentManager ComponentManager_Instance() => SingletonManager<ActorManager>.Instance.m_components;

        // ---------------- SimManager ----------------
        // AddSystem<SimSystem> is inlined natively: register, create instance data, then OnCreatedInternal.
        [Restores("Core.Sim.Systems.SimSystem", ".ctor")]
        public static void SimSystem_Ctor(Core.Sim.Systems.SimSystem self, string a_id) {
            self.m_enabled = true;
            self.m_tickRate = 1;
            self.m_tickRateGroupIndex = -1;
            Core.Sim.Systems.SimSystem.__bf_Id(self) = a_id;
            self.ProfileMarker = new ProfilerMarker(a_id + " System");
        }

        [Restores("Core.Sim.Systems.SimSystem", "CreateData")]
        public static Core.Sim.Systems.SimSystem.InstanceData SimSystem_CreateData(Core.Sim.Systems.SimSystem self) => new Core.Sim.Systems.SimSystem.CommonData();

        [Restores("Core.Sim.Systems.SimSystem`1", "CreateData")]
        public static Core.Sim.Systems.SimSystem.InstanceData SimSystemT_CreateData<T>(Core.Sim.Systems.SimSystem<T> self) where T : Core.Sim.Systems.SimSystem.InstanceData, new() {
            Core.Sim.Systems.SimSystem<T>.__f_m_instanceData(self) = new T();
            return Core.Sim.Systems.SimSystem<T>.__f_m_instanceData(self);
        }

        [Restores("Core.Sim.SimManager", ".ctor")]
        public static void SimManager_Ctor(Core.Sim.SimManager self) {
            self.m_timings = new Dictionary<Core.Sim.Systems.SimSystem, List<long>>();
            self.m_stopwatch = new System.Diagnostics.Stopwatch();
            self.m_jobIsReadyStart = new System.Threading.AutoResetEvent(false);
            self.m_jobIsDone = new System.Threading.ManualResetEventSlim(true);
            Core.Sim.SimManager.__bf_Systems(self) = new List<Core.Sim.Systems.SimSystem>();
        }

        [Restores("Core.Sim.SimManager", "Init")]
        public static void SimInit(Core.Sim.SimManager self, Core.Sim.SimConfig a_config) {
            var systems = a_config.m_systems;
            if (systems == null) return;
            foreach (var system in systems) {
                Core.Sim.SimManager.__bf_Systems(self).Add(system);
                system.Data = system.CreateData();
                system.OnCreatedInternal();
            }
        }
    }
}
