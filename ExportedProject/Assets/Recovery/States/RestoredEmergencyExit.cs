using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling.Components;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Assets;
using Core.Couriers;
using Core.Data;
using Core.Debugging;
using Core.GameData;
using Core.GameLogic;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC;
using Core.Player;
using Core.Sim.Systems;
using Core.Sim.Systems.Emergency;
using Core.Story;
using Core.ToolActions;
using Core.Tools.Extensions;
using Core.Trader;
using Unity.Profiling;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.Sim.Systems.Emergency.EmergencyExitSystem (+SystemData) and Core.Actors.Modules.CustomNameModule, translated from
    // the Ghidra pseudocode + annotated ISIL of GameAssembly.dll (0x180c779e0..0x180c7b7d0, 0x180db8a70..0x180db8e70).
    // Native inlines ActorManager.TryGetActor (m_actors.TryGetValue), ActorType.HasModule<T> (GetModule<T>() != null),
    // the LevelPosition.WorldPosition getter and the LevelPosition(Vector3, Level) constructor; this file writes those
    // inlined bodies out (or calls the identical restored method) per site.
    public static class RestoredEmergencyExit {
        const string T = "Core.Sim.Systems.Emergency.EmergencyExitSystem";
        const string TD = "Core.Sim.Systems.Emergency.EmergencyExitSystem/SystemData";
        const string CN = "Core.Actors.Modules.CustomNameModule";

        static EmergencyExitSystem.SystemData Data(EmergencyExitSystem self) =>
            SimSystem<EmergencyExitSystem.SystemData>.__f_m_instanceData(self);

        static bool IsRuntimeReady() => SingletonManager<RuntimeManager>.Instance.RuntimeState == RuntimeManager.ERuntimeState.Ready;

        static bool TryGetActorInline(int a_actorId, out Actor a_actor) =>
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out a_actor);

        // Inlined LevelPosition.WorldPosition: raw position when unrotated, else the rotated one.
        static Vector3 WorldPosition(ref LevelPosition a_position) =>
            LevelPosition.__f_m_localOffsetRotation(ref a_position) == 0
                ? LevelPosition.__bf_RawWorldPosition(ref a_position)
                : LevelPosition.__bf_RotatedWorldPosition(ref a_position);

        // ---------------- construction ----------------

        [Restores(T, ".ctor")]
        public static void Ctor(EmergencyExitSystem self) {
            // base("EmergencyExit"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "EmergencyExit";
            self.ProfileMarker = new ProfilerMarker("EmergencyExit System");
        }

        [Restores(T, ".cctor")]
        public static void Cctor() {
            EmergencyExitSystem.s_unstuckList = new Queue<int>();
            EmergencyExitSystem.s_unstuckListDeferred = new List<int>();
        }

        [Restores(TD, ".ctor")]
        public static void Data_Ctor(EmergencyExitSystem.SystemData self) {
            self.ActorsToExit = new Dictionary<GridManager.Grid, Queue<int>>();
            self.SafeExitId = new HashSet<int>();
        }

        // Native does not call base.ResetInternal.
        [Restores(TD, "ResetInternal")]
        public static void Data_ResetInternal(EmergencyExitSystem.SystemData self) {
            self.ActorsToExit.Clear();
            self.SafeExitId.Clear();
            EmergencyExitSystem.s_unstuckListDeferred.Clear();
            self.ProcessUnstuck = false;
        }

        // ---------------- tick ----------------

        [Restores(T, "TickInternal")]
        public static void TickInternal(EmergencyExitSystem self) {
            self.RepairStuckNPCs();
            // Native inlines TryTickUnstuck here (identical body).
            self.TryTickUnstuck();
            if (SingletonManager<GridManager>.Instance.m_grids.Count == 1) return;
            foreach (KeyValuePair<LevelData.Level, GridManager.Grid> entry in SingletonManager<GridManager>.Instance.m_grids) {
                LevelData.Level level = entry.Key;
                GridManager.Grid grid = entry.Value;
                if (level.LevelIndex == SingletonManager<GridManager>.Instance.Limbo.LevelIndex) continue;
                LevelData levelData = SingletonManager<AssetManager>.Instance.GetLevelSOByLevelIndex(level.LevelIndex, null);
                if (levelData.DontEscapeIfTrapped || levelData.LevelCategory == ELevelDataCategory.DEBUG) continue;
                if (PathGrid.__f_m_gridLinks(grid.PathGrid).Count == 0) self.TickGrid(grid);
                else Data(self).ActorsToExit.Remove(grid);
            }
            foreach (KeyValuePair<GridManager.Grid, Queue<int>> entry in Data(self).ActorsToExit) {
                Queue<int> queue = entry.Value;
                if (queue.Count == 0) continue;
                int actorId = queue.Dequeue();
                if (!self.TryEscape(actorId, entry.Key)) queue.EnqueueUnique(actorId);
            }
        }

        [Restores(T, "TickGrid")]
        public static void TickGrid(EmergencyExitSystem self, GridManager.Grid a_grid) {
            if (Data(self).ActorsToExit.ContainsKey(a_grid)) return;
            Data(self).ActorsToExit[a_grid] = new Queue<int>();
            foreach (int actorId in a_grid.Actors) {
                if (!TryGetActorInline(actorId, out Actor actor)) continue;
                ActorType type = Actor.__f_m_actorType(actor);
                if (!(type is AgentActorType) && !(type is PlayerActorType)) continue;
                Data(self).ActorsToExit[a_grid].EnqueueUnique(actorId);
            }
        }

        [Restores(T, "TryEscape")]
        public static bool TryEscape(EmergencyExitSystem self, int a_actorId, GridManager.Grid a_grid) {
            if (!a_grid.Actors.Contains(a_actorId)) return true;
            return self.TryEmergencyExit(a_actorId);
        }

        [Restores(T, "TryTickUnstuck")]
        public static void TryTickUnstuck(EmergencyExitSystem self) {
            if (EmergencyExitSystem.s_unstuckList.Count == 0) return;
            int actorId = EmergencyExitSystem.s_unstuckList.Dequeue();
            if (!TryGetActorInline(actorId, out _)) return;
            self.TryEmergencyExit(actorId);
        }

        [Restores(T, "TryEmergencyUnstuck")]
        public static bool TryEmergencyUnstuck(EmergencyExitSystem self, int a_actorId) => self.TryEmergencyExit(a_actorId);

        [Restores(T, "TryUnstuck")]
        public static void TryUnstuck(int a_actorId) {
            if (!IsRuntimeReady()) return;
            EmergencyExitSystem.s_unstuckList.EnqueueUnique(a_actorId);
        }

        [Restores(T, "TryUnstuckDeferred")]
        public static void TryUnstuckDeferred(int a_actorId) {
            if (!IsRuntimeReady()) return;
            if (EmergencyExitSystem.s_unstuckListDeferred.Contains(a_actorId)) return;
            EmergencyExitSystem.s_unstuckListDeferred.Add(a_actorId);
        }

        // ---------------- teleporting ----------------

        [Restores(T, "TryEmergencyExit", IsStatic = false)]
        public static bool TryEmergencyExit(EmergencyExitSystem self, int a_actor) {
            if (!self.TryGetEmergencyExitPosition(out LevelPosition position) && !self.TryGetSafePlayerPosition(a_actor, out position)) {
                Log.Error((object)string.Format("Couldn't teleport {0} back to source - no pos", a_actor));
                return false;
            }
            if (!EmergencyExitSystem.IsIdle(a_actor)) {
                Log.Error((object)string.Format("Couldn't teleport {0} back to source - not idle", a_actor));
                return false;
            }
            if (GlobalVars.Get<GlobalVars_Logic>().TriggerTeleport(a_actor, position)) return true;
            Log.Error((object)string.Format("Couldn't teleport {0} back to source", a_actor));
            return false;
        }

        [Restores(T, "TryEmergencyExit", IsStatic = true)]
        public static void TryEmergencyExit(List<int> a_actors, LevelPosition a_targetPosition) {
            GlobalVars_Logic logic = GlobalVars.Get<GlobalVars_Logic>();
            foreach (int actorId in a_actors) {
                if (!EmergencyExitSystem.IsIdle(actorId)) continue;
                if (!logic.TriggerTeleport(actorId, a_targetPosition))
                    Log.Error((object)string.Format("Couldn't teleport {0} back to source", actorId));
            }
        }

        [Restores(T, "IsIdle")]
        public static bool IsIdle(int a_actorId) {
            if (!ActionMapModule.Component.Components.TryGet(a_actorId, out ActionMapModule.Component actionMapC)) return true;
            ActionMap map = ActionMapModule.Component.__f_m_activeActionMapInfo(ref actionMapC).Map;
            if (map == null) return false;
            if (!map.IsIdleMap) return false;
            if (map is ActionMap_Activated && actionMapC.Activated) return false;
            if (!LogicSystem.IsIdle(a_actorId)) return false;
            if (LogicSystem.IsAnythingInteractingWith(a_actorId)) return false;
            return LogicSystem.CanInterrupt(a_actorId);
        }

        // ---------------- positions ----------------

        [Restores(T, "TryGetSafeExit")]
        public static void TryGetSafeExit(EmergencyExitSystem self) {
            Data(self).SafeExitId.Clear();
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> actors)) {
                ActorType[] types = EmergencyExitSystem.__f_m_safeExitActorTypes(self);
                for (int i = 0; i < types.Length; i++)
                    SingletonManager<ActorManager>.Instance.GetActorsOfType(types[i], ref actors, false);
                foreach (int actorId in actors) Data(self).SafeExitId.Add(actorId);
            }
        }

        [Restores(T, "TryGetPosition")]
        public static bool TryGetPosition(EmergencyExitSystem self, int a_actorId, out LevelPosition a_position) {
            if (self.TryGetEmergencyExitPosition(out a_position)) return true;
            return self.TryGetSafePlayerPosition(a_actorId, out a_position);
        }

        // First safe-exit actor: its position, offset by its EmergencyExitModule offset rotated with the footprint.
        [Restores(T, "TryGetEmergencyExitPosition")]
        public static bool TryGetEmergencyExitPosition(EmergencyExitSystem self, out LevelPosition a_position) {
            a_position = default;
            self.TryGetSafeExit();
            if (Data(self).SafeExitId.Count == 0) return false;
            using (HashSet<int>.Enumerator e = Data(self).SafeExitId.GetEnumerator()) {
                if (!e.MoveNext()) {
                    a_position = default;
                    return false;
                }
                int exitId = e.Current;
                if (!TryGetActorInline(exitId, out Actor actor)) return false;
                if (!PositionModule.Component.Components.TryGet(Actor.__f_m_id(actor), out PositionModule.Component positionC)) return false;
                EmergencyExitModule exitModule = Actor.__f_m_actorType(actor).GetModule<EmergencyExitModule>();
                if (exitModule == null) {
                    a_position = PositionModule.Component.__f_m_levelPosition(ref positionC);
                    return true;
                }
                FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(Actor.__f_m_id(actor));
                Vector2 offset = exitModule.Offset;
                Vector2 pivot = Vector2.zero;
                float radians = footprintC.LocalRotation * Mathf.Deg2Rad;
                float sin = Mathf.Sin(radians);
                float cos = Mathf.Cos(radians);
                float dx = offset.x - pivot.x;
                float dy = offset.y - pivot.y;
                float rx = dx * cos + dy * sin + pivot.x;
                float ry = -dx * sin + dy * cos + pivot.y;
                Vector3 world = WorldPosition(ref PositionModule.Component.__f_m_levelPosition(ref positionC)) + new Vector3(rx, 0f, ry);
                a_position = new LevelPosition(world, LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref positionC)));
                return true;
            }
        }

        // Another active player on the primary level.
        [Restores(T, "TryGetSafePlayerPosition")]
        public static bool TryGetSafePlayerPosition(EmergencyExitSystem self, int a_actorId, out LevelPosition a_position) {
            foreach (int playerId in SingletonManager<PlayerManager>.Instance.ActiveActorIds) {
                if (playerId == a_actorId) continue;
                if (!PositionModule.Component.Components.TryGet(playerId, out PositionModule.Component positionC)) continue;
                GameModeData.Instance mode = SingletonManager<GameDataManager>.Instance.m_worldInstanceData;
                if (GameModeData.Instance.__f_m_primaryLevelData(mode).LevelIndex
                    != LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref positionC)).LevelIndex) continue;
                a_position = PositionModule.Component.__f_m_levelPosition(ref positionC);
                return true;
            }
            a_position = default;
            return false;
        }

        // Closest grid-link start node (by grid distance) on the actor's own level.
        [Restores(T, "TryGetSafePointNearTransition")]
        public static bool TryGetSafePointNearTransition(EmergencyExitSystem self, int a_actorId, out LevelPosition a_position) {
            a_position = default;
            if (!PositionModule.Component.Components.TryGet(a_actorId, out PositionModule.Component positionC)) return false;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance
                .m_indexToGrid[LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref positionC)).LevelIndex];
            if (grid == null) return false;
            if (PathGrid.__f_m_gridLinks(grid.PathGrid).Count == 0) return false;
            int bestIndex = -1;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < PathGrid.__f_m_gridLinks(grid.PathGrid).Count; i++) {
                PathGridLink link = PathGrid.__f_m_gridLinks(grid.PathGrid)[i];
                if (GridHelper.TryGetDistance(PositionModule.Component.__f_m_levelPosition(ref positionC), link.From.LevelPosition, out int distance) && distance < bestDistance) {
                    bestDistance = distance;
                    bestIndex = i;
                }
            }
            if (bestIndex == -1) return false;
            a_position = PathGrid.__f_m_gridLinks(grid.PathGrid)[bestIndex].From.LevelPosition;
            return true;
        }

        // ---------------- stuck NPC repair ----------------

        [Restores(T, "IsValidNPCToUnstuck")]
        public static bool IsValidNPCToUnstuck(EmergencyExitSystem self, int a_actorId) {
            if (Actor.GetRootActor(a_actorId) != a_actorId) return false;
            if (a_actorId >= 1 && a_actorId <= 4) return false;
            if (PermissionsModule.Component.Components.TryGet(a_actorId, out PermissionsModule.Component permissionsC)) {
                var category = GlobalVars.Get<GlobalVars_Actors>().WorkPermission;
                if (permissionsC.GetPermissionsWithCategory(category) > 0
                    && (CourierComponent.Components.Has(a_actorId) || IndustryWorkComponent.Components.Has(a_actorId))
                    && NPCUtils.HasJoinedTown(a_actorId))
                    return true;
            }
            if (TraderModule.Component.Components.Has(a_actorId)) return true;
            ActorType type = SingletonManager<ActorManager>.Instance.GetActorType(a_actorId);
            return type != null && type.Is(EActorTag.Tourist);
        }

        static bool IsOnOtherIsland(int a_actorId, PathNode a_exitNode) {
            PositionModule.Component positionC = PositionModule.Component.Components.Get(a_actorId);
            LevelPosition position = PositionModule.Component.__f_m_levelPosition(ref positionC);
            PathNode node = SingletonManager<GridManager>.Instance.GetPathNodeFromLevelPosition(ref position);
            return node != null && node.PathIslandId != a_exitNode.PathIslandId;
        }

        [Restores(T, "RepairStuckNPCs")]
        public static void RepairStuckNPCs(EmergencyExitSystem self) {
            if (Data(self).ProcessUnstuck && EmergencyExitSystem.s_unstuckListDeferred.Count == 0) return;
            if (!self.TryGetEmergencyExitPosition(out LevelPosition exitPosition)) return;
            PathNode exitNode = SingletonManager<GridManager>.Instance.GetPathNodeFromLevelPosition(ref exitPosition);
            if (exitNode == null || exitNode.PathIslandId == 0) return;
            if (PathGridIslands.__f_s_updating()) return;
            if (!IsRuntimeReady()) return;

            List<int> deferred = EmergencyExitSystem.s_unstuckListDeferred;
            if (deferred.Count > 0) {
                for (int i = EmergencyExitSystem.s_unstuckListDeferred.Count - 1; i >= 0; i--) {
                    int actorId = EmergencyExitSystem.s_unstuckListDeferred[i];
                    if (IsOnOtherIsland(actorId, exitNode)) {
                        if (!ToolModule.Component.Components.TryGet(actorId, out ToolModule.Component toolC)) {
                            if (!EmergencyExitSystem.IsIdle(actorId)) continue;
                            EmergencyExitSystem.TryUnstuck(actorId);
                            EmergencyExitSystem.s_unstuckListDeferred.RemoveAt(i);
                            continue;
                        }
                        if (Actor.GetRootActor(actorId) != actorId) continue;
                        if (ToolUtils.TryFindDockForTool(actorId, out int dockId)
                            && ToolStationModule.Component.Components.TryGet(dockId, out ToolStationModule.Component stationC))
                            ToolStationModule.Component.DockTool(stationC.ActorId, toolC.ActorId);
                    }
                    EmergencyExitSystem.s_unstuckListDeferred.RemoveAt(i);
                }
            }

            if (Data(self).ProcessUnstuck) return;
            Data(self).ProcessUnstuck = true;
            foreach (int actorId in NPCDefinitionModule.Component.Components.Actors.Keys) {
                if (!self.IsValidNPCToUnstuck(actorId)) continue;
                if (!IsOnOtherIsland(actorId, exitNode)) continue;
                if (EmergencyExitSystem.IsIdle(actorId)) EmergencyExitSystem.TryUnstuck(actorId);
                else EmergencyExitSystem.TryUnstuckDeferred(actorId);
            }
            foreach (int actorId in ToolModule.Component.Components.Actors.Keys) {
                if (LimboComponent.Components.Has(actorId)) continue;
                if (!ToolModule.Component.Components.TryGet(actorId, out ToolModule.Component toolC)) continue;
                // Not held by a player (interactor 1..4) and not docked.
                if (toolC.InteractorId >= 1 && toolC.InteractorId <= 4) continue;
                if (toolC.State == ToolModule.ToolState.DOCKED) continue;
                if (IsOnOtherIsland(actorId, exitNode)) EmergencyExitSystem.TryUnstuckDeferred(actorId);
            }
        }

        // ---------------- CustomNameModule ----------------

        [Restores(CN, ".ctor")]
        public static void CustomName_Ctor(CustomNameModule self) { }

        [Restores(CN, "ChangeName")]
        public static void ChangeName(int a_actorId, string a_name, int a_playerId) {
            if (!TryGetActorInline(a_actorId, out Actor actor)) return;
            if (Actor.__f_m_actorType(actor).GetModule<CustomNameModule>() == null) return;
            if (!ActorComponent.Components.TryGet(a_actorId, out ActorComponent actorC)) return;
            if (a_name != null && a_name.Length != 0 && a_name.Length > 32) a_name = a_name.Substring(0, 32);
            actorC.CustomUserString = a_name;
            ActorComponent.__f_m_sanitiseUserString(ref actorC) = SingletonManager<PlayerManager>.Instance.IsRemotePlayer(a_playerId);
            ActorComponent.__f_m_sanitisedUserString(ref actorC) = string.Empty;
            actorC.Commit(true);
        }

        // Rename target: the root actor itself if it has a CustomNameModule, else the fitout it holds if that has one.
        [Restores(CN, "CanChangeName")]
        public static bool CanChangeName(int a_actor, out int a_renameTarget) {
            a_renameTarget = -1;
            if (SingletonManager<StoryManager>.Instance.IsFlagActive("MANAGE_LOCK_RENAME")) return false;
            int root = Actor.GetRootActor(a_actor);
            if (!TryGetActorInline(root, out Actor rootActor)) return false;
            if (Actor.__f_m_actorType(rootActor).GetModule<CustomNameModule>() != null) {
                a_renameTarget = Actor.__f_m_id(rootActor);
                return true;
            }
            if (!FitoutModule.Component.Components.TryGet(root, out FitoutModule.Component fitoutC)) return false;
            if (!fitoutC.TryGetFitout(out int fitoutId)) return false;
            if (!TryGetActorInline(fitoutId, out Actor fitout)) return false;
            if (Actor.__f_m_actorType(fitout).GetModule<CustomNameModule>() == null) return false;
            a_renameTarget = fitoutId;
            return true;
        }
    }
}
