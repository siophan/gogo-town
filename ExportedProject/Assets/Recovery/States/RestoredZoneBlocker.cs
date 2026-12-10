using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Data;
using Core.Events;
using Core.GameLogic;
using Core.GFX;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Sandbox;
using Core.Serialization;
using Core.Spawning;
using Core.Story;
using Core.Tools.Extensions;
using Core.Transitions;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types.Components.Actions;
using Core.Zones;
using UnityEngine;
using ZB_C = Core.Zones.ZoneBlockerModule.Component;
using ZB_FootC = Core.Actors.Modules.FootprintModule.Component;
using ZB_LevelPos = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using ZB_Mode = Core.Zones.ZoneBlockerModule.Component.ERemoveMode;
using ZB_PosC = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States {
    // Core.Zones.ZoneBlockerCache (+ Host / Client): the multiplayer runtime data that tracks "zone blockers" (the fenced-off
    // town areas that are removed by a story flag, by completing an NPC join request, or bought from the build menu).
    // Translated from isil-annotated/ZoneBlockerCache*.txt. Native inlines Register/DeregisterEventListeners, the
    // NetworkCallback Add/Remove/Invoke bodies and ActorManager.TryGetActor; the inlined bodies of OTHER types are written
    // out as the exact field reads, the inlined bodies of this type call the method itself.
    public static class RestoredZoneBlockerCache {
        const string T = "Core.Zones.ZoneBlockerCache";
        const string TH = "Core.Zones.ZoneBlockerCache/Host";
        const string TC = "Core.Zones.ZoneBlockerCache/Client";

        // ------------------------------------------------------------------ ZoneBlockerCache

        [Restores(T, ".ctor")]
        public static void Ctor(ZoneBlockerCache self) {
            ZoneBlockerCache.__f_m_unlockActors(self) = new Dictionary<int, int>();
            ZoneBlockerCache.__f_m_availableBuildMenuBlockers(self) = new List<int>();
            // public readonly field: no accessor
            s_buildMenuBlockersField.SetValue(self, new List<int>());
        }

        static readonly System.Reflection.FieldInfo s_buildMenuBlockersField = typeof(ZoneBlockerCache).GetField("BuildMenuBlockers");

        // Clients get the passive cache, the host (and single player) the one that removes blockers.
        [Restores(T, "GetInstance")]
        public static ZoneBlockerCache GetInstance(ZoneBlockerCache self) {
            if (NetworkState.IsOnlineCoopClient) return new ZoneBlockerCache.Client();
            return new ZoneBlockerCache.Host();
        }

        [Restores(T, "get_AvailableBuildMenuBlockers")]
        public static List<int> get_AvailableBuildMenuBlockers(ZoneBlockerCache self) {
            if (ZoneBlockerCache.__f_m_buildMenuBlockersDirty(self)) self.RebuildAvailableMenuBlockers();
            return ZoneBlockerCache.__f_m_availableBuildMenuBlockers(self);
        }

        [Restores(T, "OnCreated")]
        public static void OnCreated(ZoneBlockerCache self) { }

        [Restores(T, "OnGameStart")]
        public static void OnGameStart(ZoneBlockerCache self) {
            ZoneBlockerCache.__f_m_buildMenuBlockersDirty(self) = true;
            self.OnGameStartInternal();
        }

        [Restores(T, "OnGameStartInternal")]
        public static void OnGameStartInternal(ZoneBlockerCache self) { }

        [Restores(T, "Dispose")]
        public static void Dispose(ZoneBlockerCache self) {
            ZoneBlockerCache.__f_m_unlockActors(self).Clear();
            self.OnDisposeInternal();
            self.DeregisterEventListeners(); // inlined natively
        }

        [Restores(T, "OnDisposeInternal")]
        public static void OnDisposeInternal(ZoneBlockerCache self) { }

        [Restores(T, "RegisterEventListeners")]
        public static void RegisterEventListeners(ZoneBlockerCache self) {
            if (ZoneBlockerCache.__f_m_listening(self)) return;
            ZoneBlockerCache.__f_m_listening(self) = true;
            GlobalEvents.OnBlockerZoneDirty.AddListener(self.EVENT_OnBlockerZoneDirty);
            self.RegisterEventListenersInternal();
        }

        [Restores(T, "RegisterEventListenersInternal")]
        public static void RegisterEventListenersInternal(ZoneBlockerCache self) { }

        [Restores(T, "DeregisterEventListeners")]
        public static void DeregisterEventListeners(ZoneBlockerCache self) {
            if (!ZoneBlockerCache.__f_m_listening(self)) return;
            ZoneBlockerCache.__f_m_listening(self) = false;
            GlobalEvents.OnBlockerZoneDirty.RemoveListener(self.EVENT_OnBlockerZoneDirty);
            self.DeregisterEventListenersInternal();
        }

        [Restores(T, "DeregisterEventListenersInternal")]
        public static void DeregisterEventListenersInternal(ZoneBlockerCache self) { }

        [Restores(T, "EVENT_OnBlockerZoneDirty")]
        public static void EVENT_OnBlockerZoneDirty(ZoneBlockerCache self) {
            ZoneBlockerCache.__f_m_buildMenuBlockersDirty(self) = true;
        }

        [Restores(T, "RegisterZoneBlocker")]
        public static void RegisterZoneBlocker(ZoneBlockerCache self, int a_actorId) {
            if (!ZB_C.Components.TryGet(a_actorId, out ZB_C zoneBlockerC)) return;
            if (!zoneBlockerC.Source.CanRemove) return;
            if (!zoneBlockerC.Source.UnlockedViaBuildMenu) return;
            self.BuildMenuBlockers.Add(a_actorId);
            ZoneBlockerCache.__f_m_buildMenuBlockersDirty(self) = true;
        }

        [Restores(T, "DeregisterZoneBlocker")]
        public static void DeregisterZoneBlocker(ZoneBlockerCache self, int a_actorId) {
            ZoneBlockerCache.__f_m_buildMenuBlockersDirty(self) = true;
        }

        // m_unlockActors: blocker actor id -> the actor (NPC) whose join request unlocks it.
        [Restores(T, "IsZoneUnlocker")]
        public static bool IsZoneUnlocker(ZoneBlockerCache self, int a_owner, out int a_zoneId) {
            foreach (KeyValuePair<int, int> pair in ZoneBlockerCache.__f_m_unlockActors(self)) {
                if (pair.Value != a_owner) continue;
                a_zoneId = pair.Key;
                return true;
            }
            a_zoneId = -1;
            return false;
        }

        [Restores(T, "RegisterZoneBlocker")]
        public static void RegisterZoneBlocker(ZoneBlockerCache self, ref ZB_C a_zoneBlocker) {
            if (a_zoneBlocker.RemoveMode == ZB_Mode.Actor) {
                if (ZoneBlockerCache.__f_m_unlockActors(self).ContainsKey(a_zoneBlocker.ActorId)) return;
                ZoneBlockerCache.__f_m_unlockActors(self).Add(a_zoneBlocker.ActorId, a_zoneBlocker.UnlockActorId);
            }
            self.RegisterZoneBlockerInternal(ref a_zoneBlocker);
            self.RegisterEventListeners(); // inlined natively
        }

        [Restores(T, "RegisterZoneBlockerInternal")]
        public static void RegisterZoneBlockerInternal(ZoneBlockerCache self, ref ZB_C a_zoneBlocker) { }

        [Restores(T, "RebuildAvailableMenuBlockers")]
        public static void RebuildAvailableMenuBlockers(ZoneBlockerCache self) {
            ZoneBlockerCache.__f_m_availableBuildMenuBlockers(self).Clear();
            foreach (int blockerId in self.BuildMenuBlockers) {
                // inlined ActorManager.TryGetActor
                if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(blockerId, out Actor actor)) continue;
                if (!Actor.__f_m_actorType(actor).HasModule<ZoneBlockerModule>(out ZoneBlockerModule module)) continue;
                if (!self.HasWalkableNeighbour(blockerId, module.ContainerZone)) continue;
                ZoneBlockerCache.__f_m_availableBuildMenuBlockers(self).Add(blockerId);
            }
            ZoneBlockerCache.__f_m_buildMenuBlockersDirty(self) = false;
        }

        // True when a cell next to the blocker's footprint (4 directions) is outside the blocker, outside every other
        // build-menu blocker, and either walkable terrain (no safe zone given) or covered by the safe zone only.
        [Restores(T, "HasWalkableNeighbour")]
        public static bool HasWalkableNeighbour(ZoneBlockerCache self, int a_zone, ZonedPropActorType a_safeZone) {
            if (!ZB_PosC.Components.TryGet(a_zone, out ZB_PosC posC)) return false;
            if (!FootprintModule.Components.TryGet(a_zone, out ZB_FootC footprintC)) return false;
            ref ZB_LevelPos levelPosition = ref ZB_PosC.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[ZB_LevelPos.__f_m_level(ref levelPosition).LevelIndex];
            foreach (Vector2Int footprintCell in footprintC.Footprint) {
                Vector3 worldPosition = levelPosition.WorldPosition; // inlined: raw or rotated world position
                Vector2Int coord = new Vector2Int(
                    Mathf.FloorToInt(footprintCell.x + worldPosition.x),
                    Mathf.FloorToInt(footprintCell.y + worldPosition.z));
                if (!grid.TryGetCellAtCoord(coord, out GridCell cell)) continue;
                Vector2Int[] directions = GridHelper.Directions_NoDiagonal;
                for (int i = 0; i < directions.Length; i++) {
                    Vector2Int neighbourCoord = cell.Coordinates + directions[i];
                    if (!grid.TryGetCellAtCoord(neighbourCoord, out GridCell neighbour)) continue;
                    if (neighbour.Actors.Contains(a_zone)) continue;
                    if (self.BuildMenuBlockers.ContainsAny(neighbour.Actors)) continue;
                    if (a_safeZone != null) {
                        if (neighbour.HasNoZones()) continue;
                        if (!neighbour.ContainsOnlyZone(a_safeZone)) continue;
                        return true;
                    }
                    // inlined TerrainType.IsWalkable(PathFilter.WALKABLE)
                    TerrainType terrain = neighbour.Terrain;
                    TerrainType.ECategory category = terrain.m_category;
                    if (category != TerrainType.ECategory.Land && category != TerrainType.ECategory.Road) continue;
                    if ((terrain.m_allowedPathingAgents & PathFilter.WALKABLE) != 0) return true;
                }
            }
            return false;
        }

        // Build-menu price of removing a blocker: -1 when it cannot be bought (yet), 0 in sandbox mode.
        [Restores(T, "GetCost")]
        public static int GetCost(ZoneBlockerCache self, int a_actorId) {
            if (!ZB_C.Components.TryGet(a_actorId, out ZB_C _)) return -1;
            if (ZoneBlockerCache.__f_m_buildMenuBlockersDirty(self)) self.RebuildAvailableMenuBlockers(); // inlined get_AvailableBuildMenuBlockers
            if (!ZoneBlockerCache.__f_m_availableBuildMenuBlockers(self).Contains(a_actorId)) return -1;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return -1;
            if (!(Actor.__f_m_actorType(actor) is ZonedPropActorType zoneType)) return -1;
            if (SandboxModeHelper.IsSandboxMode) return 0;
            return zoneType.m_placementCost;
        }

        // ------------------------------------------------------------------ ZoneBlockerCache.Client

        [Restores(TC, ".ctor")]
        public static void Client_Ctor(ZoneBlockerCache.Client self) { }

        // ------------------------------------------------------------------ ZoneBlockerCache.Host

        [Restores(TH, ".ctor")]
        public static void Host_Ctor(ZoneBlockerCache.Host self) {
            ZoneBlockerCache.Host.__f_m_flagUnlocks(self) = new Dictionary<UID, List<int>>();
        }

        // Blockers whose story flag was already set when the game starts (loaded saves) are removed straight away.
        [Restores(TH, "OnGameStartInternal")]
        public static void Host_OnGameStartInternal(ZoneBlockerCache.Host self) {
            if (SingletonManager<StoryManager>.Instance == null) return;
            using (ThreadSafeListPool<UID>.Get(out List<UID> flags)) {
                flags.AddRange(ZoneBlockerCache.Host.__f_m_flagUnlocks(self).Keys);
                foreach (UID flag in flags) {
                    if (!SingletonManager<StoryManager>.Instance.GetFlagValue(flag)) continue;
                    self.EVENT_OnFlagChanged(flag, true);
                }
            }
        }

        [Restores(TH, "OnDisposeInternal")]
        public static void Host_OnDisposeInternal(ZoneBlockerCache.Host self) {
            ZoneBlockerCache.Host.__f_m_flagUnlocks(self).Clear();
        }

        [Restores(TH, "RegisterEventListenersInternal")]
        public static void Host_RegisterEventListenersInternal(ZoneBlockerCache.Host self) {
            SingletonManager<NPCJoinRequestManager>.Instance.OnRequestComplete.AddListener(self.EVENT_OnCompleteRequest);
            SingletonManager<StoryManager>.Instance.OnGameFlagStateChanged.AddListener(self.EVENT_OnFlagChanged);
        }

        [Restores(TH, "DeregisterEventListenersInternal")]
        public static void Host_DeregisterEventListenersInternal(ZoneBlockerCache.Host self) {
            SingletonManager<NPCJoinRequestManager>.Instance.OnRequestComplete.RemoveListener(self.EVENT_OnCompleteRequest);
            SingletonManager<StoryManager>.Instance.OnGameFlagStateChanged.RemoveListener(self.EVENT_OnFlagChanged);
        }

        [Restores(TH, "EVENT_OnFlagChanged")]
        public static void Host_EVENT_OnFlagChanged(ZoneBlockerCache.Host self, UID a_flag, bool a_state) {
            if (!a_state) return;
            if (!ZoneBlockerCache.Host.__f_m_flagUnlocks(self).TryGetValue(a_flag, out List<int> blockers)) return;
            foreach (int blockerId in blockers) self.RemoveZoneBlocker(blockerId);
            ZoneBlockerCache.Host.__f_m_flagUnlocks(self).Remove(a_flag);
        }

        [Restores(TH, "EVENT_OnCompleteRequest")]
        public static void Host_EVENT_OnCompleteRequest(ZoneBlockerCache.Host self, int a_actorId) {
            if (!self.IsZoneUnlocker(a_actorId, out int zoneId)) return;
            self.RemoveZoneBlocker(zoneId);
        }

        [Restores(TH, "RegisterZoneBlockerInternal")]
        public static void Host_RegisterZoneBlockerInternal(ZoneBlockerCache.Host self, ref ZB_C a_zoneBlocker) {
            if (a_zoneBlocker.RemoveMode != ZB_Mode.Flag) return;
            ZoneBlockerCache.Host.__f_m_flagUnlocks(self).TryAdd(a_zoneBlocker.RemoveFlag.ItemId, new List<int>());
            ZoneBlockerCache.Host.__f_m_flagUnlocks(self)[a_zoneBlocker.RemoveFlag.ItemId].Add(a_zoneBlocker.ActorId);
        }

        [Restores(TH, "RemoveZoneBlocker")]
        public static void Host_RemoveZoneBlocker(ZoneBlockerCache.Host self, int a_actorId) {
            if (NetworkState.IsOnlineCoopClient) throw new Exception("RemoveZoneBlocker should never be called by a client");
            if (!ZoneBlockerModule.Components.TryGet(a_actorId, out ZB_C zoneBlockerC)) return;
            if (!zoneBlockerC.Source.CanRemove) return;
            GlobalVars.Get<GlobalVars_Logic>(); // result unused natively
            if (zoneBlockerC.RemoveMode == ZB_Mode.Actor
                && self.IsZoneUnlocker(zoneBlockerC.UnlockActorId, out int zoneId)
                && zoneId == a_actorId) {
                ZoneBlockerCache.__f_m_unlockActors(self).Remove(zoneId);
                GlobalVars_FX.TriggerAppearFX(zoneBlockerC.UnlockActorId, true);
                SingletonManager<ActorManager>.Instance.DestroyActor(zoneBlockerC.UnlockActorId, false);
            }
            if (zoneBlockerC.RemoveOnUnlock != null) {
                foreach (int removeId in zoneBlockerC.RemoveOnUnlock) {
                    GlobalVars_FX.TriggerAppearFX(removeId, true);
                    SingletonManager<ActorManager>.Instance.DestroyActor(removeId, false);
                }
            }
            if (zoneBlockerC.Source.BlatOnUnlock != null) ZoneBlockerCache.Host.BlatTerrain(ref zoneBlockerC);
            bool removed = self.BuildMenuBlockers.Remove(a_actorId);
            ZoneBlockerCache.__f_m_availableBuildMenuBlockers(self).Remove(a_actorId);
            ZoneBlockerCache.__f_m_buildMenuBlockersDirty(self) = removed | ZoneBlockerCache.__f_m_buildMenuBlockersDirty(self);
            SingletonManager<ActorManager>.Instance.DestroyActor(a_actorId, false);
            if (ZoneBlockerCache.__f_m_buildMenuBlockersDirty(self)) GlobalEvents.OnBlockerZoneDirty.Invoke(); // inlined natively
        }

        // Replaces the terrain under the blocker with Source.BlatOnUnlock and plays the generic appear FX on each cell.
        // Native uses the footprint cells as grid coordinates as they are (no actor position added).
        [Restores(TH, "BlatTerrain")]
        public static void Host_BlatTerrain(ref ZB_C a_zoneBlockerC) {
            int actorId = a_zoneBlockerC.ActorId;
            ZB_PosC posC = ZB_PosC.Components.Get(actorId);
            ZB_FootC footprintC = ZB_FootC.Components.Get(actorId);
            ref ZB_LevelPos levelPosition = ref ZB_PosC.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[ZB_LevelPos.__f_m_level(ref levelPosition).LevelIndex];
            GlobalVars_FX fx = GlobalVariableManager.Get<GlobalVars_FX>();
            foreach (Vector2Int footprintCell in footprintC.Footprint) {
                if (!GridHelper.GetIndexForCoordinates(grid, footprintCell, out int index)) continue; // inlined natively
                grid.SetCellTerrainType(a_zoneBlockerC.Source.BlatOnUnlock, index, true, true);
                Vector3 cellPosition = Grid2D<GridCell>.__f_m_cells(grid)[index].WorldPosition;
                float fxX = cellPosition.x + 0.5f;
                float fxZ = cellPosition.z + 0.5f;
                float floorHeight = SingletonManager<GridManager>.Instance.SampleFloorHeight(
                    Grid2D.__f_m_level(grid), new Vector3(fxX, cellPosition.y, fxZ));
                PFXHelper.TriggerAtGridPosition(fx.GenericAppearFX, grid, new Vector3(fxX, floorHeight, fxZ), true);
            }
        }
    }

    // Core.Zones.ZoneBlockerModule (+ Component, InitData). .ctor / get_Components / InitInternal / OnDestroyedInternal and
    // the component collection plumbing were restored earlier (RestoredModulesCore.cs).
    public static class RestoredZoneBlockerModule {
        const string T = "Core.Zones.ZoneBlockerModule";
        const string TC = "Core.Zones.ZoneBlockerModule/Component";
        const string TI = "Core.Zones.ZoneBlockerModule/InitData";

        // An actor is blocked when it does not exist or stands in a zone that carries a blocker component. Props that
        // appear in the inventory and have no static (level) UID are never blocked.
        [Restores(T, "IsBlocked")]
        public static bool IsBlocked(int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return true;
            if (Actor.__f_m_actorType(actor) is PropActorType propType && propType.m_appearsInInventory) {
                if (!Actor.__f_m_staticUID(actor).IsValid()) return false;
            }
            // inlined Actor.get_Zones
            if (Actor.__f_m_zonesDirty(actor)) actor.RefreshZones(true);
            foreach (int zoneId in Actor.__f_m_zones(actor)) {
                if (ZB_C.Components.Has(zoneId)) return true;
            }
            return false;
        }

        [Restores(T, "CanAllow")]
        public static bool CanAllow(ZoneBlockerModule self, ActorType a_sourceActor, ActorType a_actorToCheck) {
            if (!a_sourceActor.HasModule<ZoneModule>(out ZoneModule zoneModule)) return false;
            return Enumerable.Contains<ActorType>(ZoneModule.__f_m_allowedSubActors(zoneModule), a_actorToCheck);
        }

        // ------------------------------------------------------------------ Component

        [Restores(TC, "SerializeChild")]
        public static void Component_SerializeChild(ref ZB_C self, Serializer a_serializer) {
            a_serializer.AddSO<NPCJoinRequestSO>(0, ref self.CostToRemove, null);
            a_serializer.AddInt(0, ref self.UnlockActorId, 0);
            a_serializer.AddListInt(0, ref self.RemoveOnUnlock, new List<int>());
            a_serializer.AddEnum<ZB_Mode>(0, ref self.RemoveMode, ZB_Mode.None); // inlined natively
            a_serializer.AddChildSerialize(0, ref self.RemoveFlag);
            if (!a_serializer.IsReading) return;
            if (SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData<ZoneBlockerCache>(out ZoneBlockerCache cache))
                cache.RegisterZoneBlocker(ref self);
        }

        [Restores(TC, "SetDefaultValues")]
        public static void Component_SetDefaultValues(ref ZB_C self) { }

        [Restores(TC, "GetValue")]
        public static TValue Component_GetValue<TValue>(ref ZB_C self, string a_command, TValue a_default) => a_default;

        // ------------------------------------------------------------------ InitData

        [Restores(TI, ".ctor")]
        public static void InitData_Ctor(ZoneBlockerModule.InitData self) {
            ZoneBlockerModule.InitData.__f_m_removeMode(self) = ZB_Mode.Actor;
        }

        [Restores(TI, "Apply")]
        public static void InitData_Apply(ZoneBlockerModule.InitData self, int a_targetId) {
            ZB_C zoneBlockerC = ZB_C.Components.Get(a_targetId);
            zoneBlockerC.RemoveMode = ZoneBlockerModule.InitData.__f_m_removeMode(self);
            switch (ZoneBlockerModule.InitData.__f_m_removeMode(self)) {
                case ZB_Mode.None:
                    break;
                case ZB_Mode.Actor: {
                    zoneBlockerC.CostToRemove = self.CostToRemove;
                    zoneBlockerC.UnlockActorId =
                        SingletonManager<ActorManager>.Instance.GetActorWithStaticID(self.UnlockActor.StaticTarget);
                    // The unlocking NPC gets the join request's introduction dialogue (once).
                    if (zoneBlockerC.CostToRemove != null && zoneBlockerC.CostToRemove.Request.Introduction != null) {
                        if (DialogueModule.Components.TryGet(zoneBlockerC.UnlockActorId, out DialogueModule.Component dialogueC)) {
                            if (!DialogueModule.Component.__f_m_dialogues(ref dialogueC).Contains(zoneBlockerC.CostToRemove.Request.Introduction)) {
                                dialogueC.AddDialogue(zoneBlockerC.CostToRemove.Request.Introduction);
                                dialogueC.Commit(true);
                            }
                        }
                    }
                    zoneBlockerC.RemoveOnUnlock = new List<int>();
                    LevelData.LevelRef[] removeOnUnlock = self.RemoveOnUnlock;
                    for (int i = 0; i < removeOnUnlock.Length; i++) {
                        int removeId = SingletonManager<ActorManager>.Instance.GetActorWithStaticID(removeOnUnlock[i].StaticTarget);
                        if (removeId > 0) zoneBlockerC.RemoveOnUnlock.Add(removeId);
                    }
                    break;
                }
                case ZB_Mode.Flag:
                    zoneBlockerC.RemoveFlag = ZoneBlockerModule.InitData.__f_m_unlockFlag(self);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            ZB_C.Components.Commit(zoneBlockerC, true);
            if (SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData<ZoneBlockerCache>(out ZoneBlockerCache cache))
                cache.RegisterZoneBlocker(ref zoneBlockerC);
        }

        // The blocker itself is gone in the save: its unlock actor and the actors tied to it must go too.
        [Restores(TI, "LoadingMissing")]
        public static void InitData_LoadingMissing(ZoneBlockerModule.InitData self) {
            int unlockActorId = SingletonManager<ActorManager>.Instance.GetActorWithStaticID(self.UnlockActor.StaticTarget);
            if (unlockActorId > 0) SingletonManager<ActorManager>.Instance.DestroyActor(unlockActorId, false);
            LevelData.LevelRef[] removeOnUnlock = self.RemoveOnUnlock;
            for (int i = 0; i < removeOnUnlock.Length; i++) {
                int removeId = SingletonManager<ActorManager>.Instance.GetActorWithStaticID(removeOnUnlock[i].StaticTarget);
                if (removeId > 0) SingletonManager<ActorManager>.Instance.DestroyActor(removeId, false);
            }
        }
    }

    // Core.Zones.LinkedZoneVisualBind: visual bind of a zone transition (door / gate) that switches its "linked" actions
    // on while TransitionManager reports the transition as linked to another zone.
    public static class RestoredZoneBlockerLinkedVisualBind {
        const string T = "Core.Zones.LinkedZoneVisualBind";

        [Restores(T, ".ctor")]
        public static void Ctor(LinkedZoneVisualBind self) { }

        [Restores(T, "OnSetBindsInternal")]
        public static void OnSetBindsInternal(LinkedZoneVisualBind self, bool a_isFreshlyCreated) {
            self.InformActions(false, true); // inlined ClearLinkedStatus
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.m_actorId, out Actor actor)) return;
            if (!Actor.__f_m_actorType(actor).HasModule<TransitionModule>(out TransitionModule transitionModule)) return;
            if (transitionModule.LinkableZones == null) return;
            self.RefreshLinkedStatus(transitionModule.LinkableZones); // inlined natively
            GlobalEvents.OnZoneTransitionUpdated.AddListener(self.EVENT_OnZoneTransitionUpdated);
        }

        [Restores(T, "OnClearBindsInternal")]
        public static void OnClearBindsInternal(LinkedZoneVisualBind self) {
            self.InformActions(false, true); // inlined ClearLinkedStatus
            GlobalEvents.OnZoneTransitionUpdated.RemoveListener(self.EVENT_OnZoneTransitionUpdated);
        }

        [Restores(T, "EVENT_OnZoneTransitionUpdated")]
        public static void EVENT_OnZoneTransitionUpdated(LinkedZoneVisualBind self, int a_transitionId, int a_zoneId, bool a_isAdd) {
            if (a_transitionId != self.m_actorId) return;
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetModule<TransitionManager>(out TransitionManager transitions)) return;
            self.SetLinkedStatus(transitions.IsLinked(self.m_actorId), false);
        }

        [Restores(T, "ClearLinkedStatus")]
        public static void ClearLinkedStatus(LinkedZoneVisualBind self) {
            self.InformActions(false, true);
        }

        [Restores(T, "RefreshLinkedStatus")]
        public static void RefreshLinkedStatus(LinkedZoneVisualBind self, ZonedPropActorType a_zoneMatch) {
            self.InformActions(true, false);
            self.SetLinkedStatus(false, true);
            if (SingletonManager<RuntimeDataManager>.Instance == null) return;
            if (!SingletonManager<RuntimeDataManager>.Instance.TryGetModule<TransitionManager>(out TransitionManager transitions)) return;
            if (!transitions.IsLinked(self.m_actorId)) return;
            self.SetLinkedStatus(true, true);
        }

        [Restores(T, "SetLinkedStatus")]
        public static void SetLinkedStatus(LinkedZoneVisualBind self, bool a_isLinked, bool a_force) {
            VisualBindAction[] actions = self.m_linkedActions;
            for (int i = 0; i < actions.Length; i++) {
                if (a_isLinked) actions[i].Activate(a_force);
                else actions[i].Deactivate(a_force);
            }
        }
    }
}
