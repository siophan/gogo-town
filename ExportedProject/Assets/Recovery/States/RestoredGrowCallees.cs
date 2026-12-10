using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Calendar;
using Core.Debugging;
using Core.Grids;
using Core.Managers;
using Core.Produce;
using Core.Seeds;
using Core.Serialization;
using Core.Sim;
using Core.Sim.Systems;
using UnityEngine;

namespace GGT.Recovery.States {
    // Callees of the restored GrowSystem (States/RestoredGrowSystem.cs), translated from native:
    // GrowModule.Component (+SpawnedItem), GrowDefSO (+Node), GrowPhasesSource (+Phase), ComponentActorQueue`1,
    // SprinklerModule.Component.WetCells, ProduceBase / SingleProduceBase.GetProduce and the DebugOptions farm getters.
    // Sources: isil-annotated/GrowModule_NestedType_Component*.txt and objdis of each method (scratchpad grow/).
    public static class RestoredGrowCallees {
        const string GC = "Core.Actors.Modules.GrowModule/Component";
        const string SI = "Core.Actors.Modules.GrowModule/Component/SpawnedItem";
        const string CAQ = "Core.Sim.ComponentActorQueue`1";

        // ======================= GrowModule.Component =======================

        // OverrideGrowDef when set (Unity null check), otherwise the module's default def.
        [Restores(GC, "get_GrowDef")]
        public static GrowDefSO GrowDef(ref GrowModule.Component self) =>
            self.OverrideGrowDef != null ? self.OverrideGrowDef : GrowModule.__f_m_defaultDef(self.Source);

        [Restores(GC, "get_HasGrowDef")]
        public static bool HasGrowDef(ref GrowModule.Component self) => self.GrowDef != null;

        [Restores(GC, "get_RemainingToSpawn")]
        public static int RemainingToSpawn(ref GrowModule.Component self) => self.GrowDef.m_quantity - self.NumSpawned;

        // Destroys every visible produce actor, then clears the node table.
        [Restores(GC, "KillGrowth")]
        public static void KillGrowth(ref GrowModule.Component a_growC) {
            if (a_growC.SpawnedActors == null) return;
            foreach (KeyValuePair<int, GrowModule.Component.SpawnedItem> pair in a_growC.SpawnedActors) {
                if (pair.Value.Type != GrowModule.Component.SpawnedItem.EType.Spawned) continue;
                SingletonManager<ActorManager>.Instance.DestroyActor(pair.Value.Id, false);
            }
            a_growC.SpawnedActors.Clear();
        }

        // Native inlines SpawnedItem.SetEmpty for every node.
        [Restores(GC, "MarkAllNodesAsEmpty")]
        public static void MarkAllNodesAsEmpty(ref GrowModule.Component self) {
            if (self.SpawnedActors == null) return;
            foreach (GrowModule.Component.SpawnedItem item in self.SpawnedActors.Values) item.SetEmpty();
            self.RecentlySpawnedNodes.Clear();
        }

        [Restores(GC, "SetGrowth")]
        public static void SetGrowth(int a_growActorId, GrowDefSO a_grow) {
            if (!GrowModule.Component.Components.TryGet(a_growActorId, out GrowModule.Component growC))
                throw new Exception(string.Format("{0} does not have Growth Component", a_growActorId));
            if (GrowModule.__f_m_defaultDef(growC.Source) != null)
                throw new Exception(string.Format("{0} already has grow def. Unable to set grow def if the source already has one: {1}",
                    a_growActorId, GrowModule.__f_m_defaultDef(growC.Source).name));
            if (growC.OverrideGrowDef != null) {
                GrowModule.Component.ClearGrowth(a_growActorId, false, GrowModule.Component.EState.Empty, true);
                growC = GrowModule.Components.Get(a_growActorId);
            }
            growC.OverrideGrowDef = a_grow;
            growC.ChargesRemaining = a_grow.m_charges;
            // Inlined GrowSystem.SetStateAndMarkForUpdate(Ready).
            GrowSystem.SetStateAndMarkForUpdate(ref growC, GrowModule.Component.EState.Ready);
            growC.Commit(true);
        }

        [Restores(GC, "ClearGrowth")]
        public static void ClearGrowth(int a_growActorId, bool a_keepCurrentGrowDef, GrowModule.Component.EState a_newState, bool a_updateState) {
            if (!GrowModule.Component.Components.TryGet(a_growActorId, out GrowModule.Component growC))
                throw new Exception(string.Format("{0} does not have Growth Component", a_growActorId));
            if (!a_keepCurrentGrowDef) {
                growC.OverrideGrowDef = null;
                // Inlined GrowSystem.TryClearChild.
                GrowSystem.TryClearChild(ref growC);
            }
            growC.CurrentPhase = 0;
            growC.EnteredCheckpointTime = 0;
            growC.CurrentPhaseStartTime = 0;
            growC.NumSpawned = 0;
            growC.NumHarvested = 0;
            // Inlined KillGrowth.
            GrowModule.Component.KillGrowth(ref growC);
            GrowSystem.SetStateAndMarkForUpdate(ref growC, a_newState);
            if (a_updateState) growC.Commit(true);
        }

        // Position of a produce actor: its attach node (rotated with the plot footprint) offset by the plot's world position.
        [Restores(GC, "TryGetChildPositionAndRotation")]
        public static bool TryGetChildPositionAndRotation(ref GrowModule.Component self, int a_id, out Vector3 a_position, out Quaternion a_rotation) {
            PositionModule.Component posC = PositionModule.Component.Components.Get(self.ActorId);
            Vector3 worldPos = PositionModule.Component.__f_m_levelPosition(ref posC).WorldPosition;
            Quaternion rotation = RotationModule.Component.Components.Get(self.ActorId).Rotation;
            if (self.GrowDef == null) {
                a_position = worldPos;
                a_rotation = rotation;
                return false;
            }
            foreach (KeyValuePair<int, GrowModule.Component.SpawnedItem> pair in self.SpawnedActors) {
                if (pair.Value.Id != a_id) continue;
                int index = Mathf.Clamp(pair.Key, 0, self.GrowDef.m_attachPoints.Count - 1);
                self.GrowDef.m_attachPoints[index].GetPositionAndRotation(self.ActorId, out a_position, out a_rotation);
                a_position = a_position + worldPos;
                return true;
            }
            a_position = worldPos;
            a_rotation = rotation;
            return false;
        }

        [Restores(GC, "SerializeChild")]
        public static void SerializeChild(ref GrowModule.Component self, Serializer a_serializer) {
            a_serializer.AddSO(14, ref self.OverrideGrowDef, null);
            a_serializer.AddInt(14, ref self.ChargesRemaining, 0);
            a_serializer.AddEnum(14, ref self.State, GrowModule.Component.EState.Empty);
            a_serializer.AddInt(14, ref self.CurrentPhase, 0);
            a_serializer.AddFloat(14, ref self.LEGACY_MinsInCurrentPhase, 0f);
            a_serializer.AddFloat(14, ref self.LEGACY_MinsAtCheckpoint, 0f);
            a_serializer.AddInt(14, ref self.GrowChild, 0);
            a_serializer.AddInt(14, ref self.NumSpawned, 0);
            a_serializer.AddInt(14, ref self.NumHarvested, 0);
            // Native caches this lambda in <>c (<SerializeChild>b__18_0, left unrestored: only this method uses it):
            // AddInt key + AddChildSerialize value.
            a_serializer.AddDictionary(14, ref self.SpawnedActors, new Dictionary<int, GrowModule.Component.SpawnedItem>(), SerializeSpawnedEntry);
            a_serializer.AddListInt(14, ref self.RecentlySpawnedNodes, new List<int>());
            a_serializer.AddInt(70, ref self.EnteredCheckpointTime, 0);
            a_serializer.AddInt(70, ref self.CurrentPhaseStartTime, 0);
            // Saves before version 70 stored minutes-ago floats: convert them to absolute calendar minutes.
            if (!a_serializer.IsNetworking && a_serializer.IsReading && a_serializer.Version < 70) {
                CalendarTime time = CalendarManager.Instance.m_time;
                int now = time.GetTotalTimeInMinutes(CalendarManager.Instance.m_data);
                self.EnteredCheckpointTime = Mathf.FloorToInt(now - self.LEGACY_MinsAtCheckpoint);
                self.CurrentPhaseStartTime = Mathf.FloorToInt(now - self.LEGACY_MinsInCurrentPhase);
            }
        }

        static void SerializeSpawnedEntry(ref int a_key, ref GrowModule.Component.SpawnedItem a_value, Serializer a_dictSerializer) {
            a_dictSerializer.AddInt(14, ref a_key, 0);
            a_dictSerializer.AddChildSerialize(14, ref a_value);
        }

        // ======================= GrowModule.Component.SpawnedItem =======================

        [Restores(SI, "get_IsEmpty")]
        public static bool SpawnedItem_IsEmpty(GrowModule.Component.SpawnedItem self) =>
            self.Type == GrowModule.Component.SpawnedItem.EType.Empty || self.Type == GrowModule.Component.SpawnedItem.EType.Harvested;

        [Restores(SI, "SetHidden")]
        public static void SpawnedItem_SetHidden(GrowModule.Component.SpawnedItem self, ItemActorType a_item) {
            self.Type = GrowModule.Component.SpawnedItem.EType.Invisible;
            self.Item = a_item;
            self.Id = -1;
        }

        [Restores(SI, "SetVisible")]
        public static void SpawnedItem_SetVisible(GrowModule.Component.SpawnedItem self, int a_spawnedItemId, ItemActorType a_item) {
            self.Type = GrowModule.Component.SpawnedItem.EType.Spawned;
            self.Item = a_item;
            self.Id = a_spawnedItemId;
        }

        [Restores(SI, "SetHarvested")]
        public static void SpawnedItem_SetHarvested(GrowModule.Component.SpawnedItem self) {
            self.Type = GrowModule.Component.SpawnedItem.EType.Harvested;
            self.Item = null;
            self.Id = -1;
        }

        [Restores(SI, "SetEmpty")]
        public static void SpawnedItem_SetEmpty(GrowModule.Component.SpawnedItem self) {
            self.Type = GrowModule.Component.SpawnedItem.EType.Empty;
            self.Item = null;
            self.Id = -1;
        }

        [Restores(SI, "Serialize")]
        public static void SpawnedItem_Serialize(GrowModule.Component.SpawnedItem self, Serializer a_serializer) => a_serializer.SerializeClass(self);

        [Restores(SI, "SerializeChild")]
        public static void SpawnedItem_SerializeChild(GrowModule.Component.SpawnedItem self, Serializer a_serializer) {
            a_serializer.AddEnum(14, ref self.Type, GrowModule.Component.SpawnedItem.EType.Empty);
            a_serializer.AddSO(14, ref self.Item, null);
            a_serializer.AddInt(14, ref self.Id, 0);
        }

        // ======================= GrowDefSO / GrowPhasesSource =======================

        [Restores("Core.Seeds.GrowDefSO", ".ctor")]
        public static void GrowDefSO_Ctor(GrowDefSO self) => self.m_charges = 1;

        [Restores("Core.Seeds.GrowDefSO", "get_Phase")]
        public static GrowPhasesSource.Phase GrowDefSO_Phase(GrowDefSO self) {
            if (self.m_phase.TryResolve(out var data, true)) return data.Value;
            throw new Exception("Unable to resolve phase data");
        }

        [Restores("Core.Seeds.GrowDefSO", "GetProduce")]
        public static IProduce GrowDefSO_GetProduce(GrowDefSO self) => self.m_produce.GetProduce(-1);

        // Rotates the node around the cell centre by the owner's footprint rotation (quarter turns in degrees).
        [Restores("Core.Seeds.GrowDefSO/Node", "GetPositionAndRotation")]
        public static void Node_GetPositionAndRotation(GrowDefSO.Node self, int a_actor, out Vector3 a_position, out Quaternion a_rotation) {
            if (FootprintModule.Component.Components.TryGet(a_actor, out FootprintModule.Component footprintC) && footprintC.LocalRotation != 0) {
                int rotation = footprintC.LocalRotation;
                Vector2 pivot = GridCell.s_cellAABBHalfExtentV2;
                float sin = Mathf.Sin(rotation * Mathf.Deg2Rad);
                float cos = Mathf.Cos(rotation * Mathf.Deg2Rad);
                float dx = self.Position.x - pivot.x;
                float dz = self.Position.z - pivot.y;
                a_position = new Vector3(dx * cos + dz * sin + pivot.x, self.Position.y, -dx * sin + dz * cos + pivot.y);
                a_rotation = Quaternion.Euler(0f, rotation, 0f) * self.Rotation;
                return;
            }
            a_position = self.Position;
            a_rotation = self.Rotation;
        }

        [Restores("Core.Seeds.GrowPhasesSource", "DeathCheck")]
        public static bool GrowPhasesSource_DeathCheck(int a_timeUntilDeath, int a_checkPointTime, CalendarTime a_time) {
            CalendarData data = CalendarManager.Instance.m_data;
            int elapsed = a_time.GetTotalTimeInMinutes(data) - a_checkPointTime;
            return DebugOptions.RapidFarmDeath ? elapsed > 20 : elapsed > a_timeUntilDeath;
        }

        [Restores("Core.Seeds.GrowPhasesSource/Phase", "get_TimePerPhaseOp")]
        public static int Phase_TimePerPhaseOp(GrowPhasesSource.Phase self) => DebugOptions.RapidFarmGrowth ? 10 : self.TimePerPhase;

        // ======================= DebugOptions farm getters (inlined PlayerPrefBool.Value) =======================

        [Restores("Core.Debugging.DebugOptions", "get_InstantGrow")]
        public static bool DebugOptions_InstantGrow() => PlayerPrefSerializedValue<bool, int>.__f_m_value(DebugOptions.__f_m_instantGrow());

        [Restores("Core.Debugging.DebugOptions", "get_RapidFarmGrowth")]
        public static bool DebugOptions_RapidFarmGrowth() => PlayerPrefSerializedValue<bool, int>.__f_m_value(DebugOptions.__f_m_rapidFarmGrowth());

        [Restores("Core.Debugging.DebugOptions", "get_RapidFarmDeath")]
        public static bool DebugOptions_RapidFarmDeath() => PlayerPrefSerializedValue<bool, int>.__f_m_value(DebugOptions.__f_m_rapidFarmDeath());

        // ======================= Produce =======================

        [Restores("Core.Produce.ProduceBase", "GetProduce")]
        public static IProduce ProduceBase_GetProduce(ProduceBase self, int a_agent) {
            using (ThreadSafeListPool<IProduce>.Get(out List<IProduce> produce)) {
                self.GetProduce(a_agent, ref produce, 1);
                return produce.Count > 0 ? produce[0] : null;
            }
        }

        [Restores("Core.Produce.SingleProduceBase", "GetProduce")]
        public static void SingleProduceBase_GetProduce(SingleProduceBase self, int a_agent, ref List<IProduce> a_outputs, int a_quantity) {
            for (int i = 0; i < a_quantity; i++) a_outputs.Add(self.m_produce);
        }

        // ======================= SprinklerModule.Component =======================

        // Wets every WetModule actor standing on the sprinkler's rule cells (rotated with its footprint).
        [Restores("Core.Actors.Modules.SprinklerModule/Component", "WetCells")]
        public static void Sprinkler_WetCells(ref SprinklerModule.Component self) {
            PositionModule.Component posC = PositionModule.Component.Components.Get(self.ActorId);
            ref PositionModule.Component.LevelPosition levelPos = ref PositionModule.Component.__f_m_levelPosition(ref posC);
            FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(self.ActorId);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[PositionModule.Component.LevelPosition.__f_m_level(ref levelPos).LevelIndex];
            Vector2 half = GridCell.s_cellAABBHalfExtentV2;
            Vector2Int[] cells = self.Source.Cells;
            for (int i = 0; i < cells.Length; i++) {
                float cx = cells[i].x + half.x;
                float cy = cells[i].y + half.y;
                Vector2 pivot = GridCell.s_cellAABBHalfExtentV2;
                float sin = Mathf.Sin(footprintC.LocalRotation * Mathf.Deg2Rad);
                float cos = Mathf.Cos(footprintC.LocalRotation * Mathf.Deg2Rad);
                float dx = cx - pivot.x;
                float dy = cy - pivot.y;
                float rx = dx * cos + dy * sin + pivot.x;
                float ry = -dx * sin + dy * cos + pivot.y;
                Vector3 world = levelPos.WorldPosition;
                Vector2Int coord = new Vector2Int(Mathf.FloorToInt(world.x + rx), Mathf.FloorToInt(world.z + ry));
                if (!grid.TryGetCellAtCoord(coord, out GridCell cell)) continue;
                foreach (int actorId in cell.Actors) {
                    if (!WetModule.Components.TryGet(actorId, out WetModule.Component wetC)) continue;
                    if (wetC.IsWet) continue;
                    wetC.IsWet = true;
                    wetC.Commit(true);
                }
            }
        }

        // ======================= ComponentActorQueue`1 =======================

        [Restores(CAQ, ".ctor")]
        public static void CAQ_Ctor<T>(ComponentActorQueue<T> self) where T : struct, IActorComponent =>
            ComponentActorQueue<T>.__f_m_actors(self) = new List<int>();

        [Restores(CAQ, "Populate")]
        public static void CAQ_Populate<T>(ComponentActorQueue<T> self, ComponentCollection<T> a_componentCollection) where T : struct, IActorComponent {
            foreach (int actorId in a_componentCollection.Actors.Keys) ComponentActorQueue<T>.__f_m_actors(self).Add(actorId);
            ComponentActorQueue<T>.__f_m_count(self) = ComponentActorQueue<T>.__f_m_actors(self).Count;
            self.RegisterEventListeners();
        }

        [Restores(CAQ, "Dispose")]
        public static void CAQ_Dispose<T>(ComponentActorQueue<T> self) where T : struct, IActorComponent {
            ComponentActorQueue<T>.__f_m_actors(self).Clear();
            ComponentActorQueue<T>.__f_m_lastCheckedIndex(self) = 0;
            ComponentActorQueue<T>.__f_m_count(self) = 0;
            self.DeregisterEventListeners();
        }

        [Restores(CAQ, "RegisterEventListeners")]
        public static void CAQ_RegisterEventListeners<T>(ComponentActorQueue<T> self) where T : struct, IActorComponent {
            SingletonManager<ActorManager>.Instance.OnActorCreated.AddListener(self.EVENT_OnActorCreated);
            SingletonManager<ActorManager>.Instance.OnActorDestroyed.AddListener(self.EVENT_OnActorDestroyed);
        }

        [Restores(CAQ, "DeregisterEventListeners")]
        public static void CAQ_DeregisterEventListeners<T>(ComponentActorQueue<T> self) where T : struct, IActorComponent {
            SingletonManager<ActorManager>.Instance.OnActorCreated.RemoveListener(self.EVENT_OnActorCreated);
            SingletonManager<ActorManager>.Instance.OnActorDestroyed.RemoveListener(self.EVENT_OnActorDestroyed);
        }

        [Restores(CAQ, "EVENT_OnActorCreated")]
        public static void CAQ_OnActorCreated<T>(ComponentActorQueue<T> self, Actor a_actor) where T : struct, IActorComponent {
            if (!a_actor.ComponentTypes.Contains(typeof(T))) return;
            if (ComponentActorQueue<T>.__f_m_actors(self).Contains(a_actor.Id)) return;
            ComponentActorQueue<T>.__f_m_actors(self).Add(a_actor.Id);
            ComponentActorQueue<T>.__f_m_count(self)++;
        }

        [Restores(CAQ, "EVENT_OnActorDestroyed")]
        public static void CAQ_OnActorDestroyed<T>(ComponentActorQueue<T> self, int a_actorId, ActorType a_type) where T : struct, IActorComponent {
            List<int> actors = ComponentActorQueue<T>.__f_m_actors(self);
            int index = actors.IndexOf(a_actorId);
            if (index == -1) return;
            actors.RemoveAt(index);
            ComponentActorQueue<T>.__f_m_count(self)--;
            ref int last = ref ComponentActorQueue<T>.__f_m_lastCheckedIndex(self);
            if (last >= index && last > 0) last--;
        }

        [Restores(CAQ, "GetAmountToProcess")]
        public static int CAQ_GetAmountToProcessDivisor<T>(ComponentActorQueue<T> self, int a_minAmount, float a_divisor) where T : struct, IActorComponent {
            if (a_divisor <= 0f) throw new Exception("Don't use 0 you silly goose");
            int amount = Mathf.FloorToInt(ComponentActorQueue<T>.__f_m_count(self) / a_divisor);
            return self.GetAmountToProcess(Math.Max(a_minAmount, amount));
        }

        // Native: negative -> 0, otherwise min(a_minAmount, m_count).
        [Restores(CAQ, "GetAmountToProcess")]
        public static int CAQ_GetAmountToProcess<T>(ComponentActorQueue<T> self, int a_minAmount) where T : struct, IActorComponent {
            if (a_minAmount < 0) return 0;
            int count = ComponentActorQueue<T>.__f_m_count(self);
            return a_minAmount > count ? count : a_minAmount;
        }

        [Restores(CAQ, "TryGetNextId")]
        public static bool CAQ_TryGetNextId<T>(ComponentActorQueue<T> self, out int a_id) where T : struct, IActorComponent {
            a_id = -1;
            if (ComponentActorQueue<T>.__f_m_count(self) == 0) return false;
            int index = AdvanceIndex(self);
            a_id = ComponentActorQueue<T>.__f_m_actors(self)[index];
            return true;
        }

        [Restores(CAQ, "TryGetNextIndex")]
        public static bool CAQ_TryGetNextIndex<T>(ComponentActorQueue<T> self, out int a_index) where T : struct, IActorComponent {
            a_index = -1;
            if (ComponentActorQueue<T>.__f_m_count(self) == 0) return false;
            a_index = AdvanceIndex(self);
            return true;
        }

        // Returns the current round-robin index and advances it, wrapping at m_count.
        static int AdvanceIndex<T>(ComponentActorQueue<T> self) where T : struct, IActorComponent {
            ref int last = ref ComponentActorQueue<T>.__f_m_lastCheckedIndex(self);
            int index = last;
            last++;
            if (last >= ComponentActorQueue<T>.__f_m_count(self)) last = 0;
            return index;
        }
    }
}
