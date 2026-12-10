using System;
using System.Collections.Generic;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Calendar;
using Core.Common.Data;
using Core.Data;
using Core.Debugging;
using Core.Enviro;
using Core.Events;
using Core.Managers;
using Core.Managers.Common;
using Core.Produce;
using Core.Seeds;
using Core.Sim;
using Core.Sim.Systems;
using Unity.Profiling;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.States {
    // Core.Sim.Systems.GrowSystem (farm plots / plant growth), translated from the native disassembly
    // (GameAssembly 0x180c19d90..0x180c1df36) plus GrowSystem/_Data (isil-annotated/GrowSystem_NestedType__Data.txt).
    // get_Instance / set_Instance are auto-property accessors with working baseline bodies (not restored here).
    // Native inlines several callees; where the inlined body is identical to a GrowSystem method this file calls
    // that method instead (noted per site). Inlined bodies of OTHER types are written out where the callee is
    // known to be the exact field read (GrowDefSO fields, DebugOptions prefs, ComponentActorQueue field init).
    public static class RestoredGrowSystem {
        const string T = "Core.Sim.Systems.GrowSystem";
        const string TD = "Core.Sim.Systems.GrowSystem/_Data";

        static GrowSystem._Data Data(GrowSystem self) => SimSystem<GrowSystem._Data>.__f_m_instanceData(self);

        // Native: virtual get_Data() -> LocalTime.CalendarTime (inlined copy) -> floor(TotalTimeInSeconds / SecondsPerMinute)
        // (the inlined CalendarTime.GetTotalTimeInMinutes with CalendarManager.Instance.m_data).
        static int NowMinutes(GrowSystem self) {
            var data = Data(self);
            CalendarTime time = TimeManager.LocalTimeTicker.__f_m_calendarTime(data.LocalTime);
            return time.GetTotalTimeInMinutes(CalendarManager.Instance.m_data);
        }

        // ---------------- construction ----------------

        [Restores(T, ".ctor")]
        public static void Ctor(GrowSystem self) {
            var queue = new ComponentActorQueue<SprinklerModule.Component>();
            // ComponentActorQueue..ctor is inlined natively: its only field initialiser is m_actors = new List<int>().
            ComponentActorQueue<SprinklerModule.Component>.__f_m_actors(queue) = new List<int>();
            GrowSystem.__f_m_sprinklerQueue(self) = queue;
            // base("Grow System"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Grow System";
            self.ProfileMarker = new ProfilerMarker("Grow System System");
        }

        [Restores(T, ".cctor")]
        public static void Cctor() {
            GrowSystem.__f_s_processSprinklers() = new ProfilerMarker("GrowSystem.ProcessSprinklers");
            GrowSystem.__f_p_tryDry() = new ProfilerMarker("GrowSystem.TryDry");
            GrowSystem.__f_p_tryDeath() = new ProfilerMarker("GrowSystem.TryDeath");
        }

        [Restores(TD, ".ctor")]
        public static void Data_Ctor(GrowSystem._Data self) => self.ImmediateUpdateRequests = new List<int>();

        // Native inlines CalendarTimeSystemData.ResetInternal (PrevTime = default) then clears the request list.
        [Restores(TD, "ResetInternal")]
        public static void Data_ResetInternal(GrowSystem._Data self) {
            self.__base_ResetInternal();
            self.ImmediateUpdateRequests.Clear();
        }

        // ---------------- lifecycle ----------------

        // Native does not call base.OnGameStartInternal.
        [Restores(T, "OnGameStartInternal")]
        public static void OnGameStartInternal(GrowSystem self, bool a_isNewGame) {
            ref GrowPhasesSource source = ref GrowSystem.__f_m_phaseSource(self);
            source = GlobalDataCollection.Get().GetFirstSource<GrowPhasesSource>();
            if (source.EmptyPlotDryTime.TryResolve(out var dryTime, true))
                GrowSystem.__f_m_emptyPlotDryTime(self) = dryTime.Value;
            if (source.TimeUntilDeath.TryResolve(out var untilDeath, true))
                GrowSystem.__f_m_timeUntilDeath(self) = untilDeath.Value;
            GrowSystem.__f_m_sprinklerQueue(self).Populate(SprinklerModule.Component.Components);
            GrowSystem.Instance = self;
        }

        // Native inlines ComponentActorQueue.Dispose (m_actors.Clear(); counters = 0; DeregisterEventListeners()).
        [Restores(T, "ResetSystemInternal")]
        public static void ResetSystemInternal(GrowSystem self) {
            GrowSystem.__f_m_sprinklerQueue(self).Dispose();
            GrowSystem.Instance = null;
        }

        // ---------------- tick ----------------

        [Restores(T, "TickInternal")]
        public static void TickInternal(GrowSystem self) {
            var data = Data(self);
            data.IsRaining = self.IsRaining();
            if (Data(self).IsRaining) {
                using (ThreadSafeListPool<int>.Get(out List<int> wetActors)) {
                    WetModule.Components.GetActors(wetActors);
                    foreach (int actorId in wetActors) {
                        if (!WetModule.Component.Components.TryGet(actorId, out WetModule.Component wetC)) continue;
                        if (wetC.IsWet) continue;
                        if (!WeatherDataSO.IsActorOnWeatherLevel(actorId)) continue;
                        wetC.IsWet = true;
                        wetC.Commit(true);
                    }
                }
            }
            using (ThreadSafeListPool<int>.Get(out List<int> growActors)) {
                growActors.AddRange(GrowModule.Component.Components.Actors.Keys);
                foreach (int actorId in growActors) self.Process(actorId);
                if (!self.IsRaining()) self.ProcessSprinklers();
            }
        }

        // Native inlines ComponentActorQueue.GetAmountToProcess(20) and TryGetNextId.
        [Restores(T, "ProcessSprinklers")]
        public static void ProcessSprinklers(GrowSystem self) {
            using (GrowSystem.__f_s_processSprinklers().Auto()) {
                int amount = GrowSystem.__f_m_sprinklerQueue(self).GetAmountToProcess(20);
                for (int i = 0; i < amount; i++) {
                    if (!GrowSystem.__f_m_sprinklerQueue(self).TryGetNextId(out int actorId)) continue;
                    if (SprinklerModule.Component.Components.TryGet(actorId, out SprinklerModule.Component sprinklerC))
                        sprinklerC.WetCells();
                }
            }
        }

        [Restores(T, "IsRaining")]
        public static bool IsRaining(GrowSystem self) {
            foreach (EnviroManager.WeatherState state in SingletonManager<EnviroManager>.Instance.m_weatherStack) {
                if (state.m_boundWeatherDataSO.ApplyWet) return true;
            }
            return false;
        }

        [Restores(T, "Process")]
        public static void Process(GrowSystem self, int a_actorId) {
            GrowModule.Component growC = GrowModule.Component.Components.Get(a_actorId);
            bool triggerChangeEvent = true;
            // Native inlines TryDryWetPlots here.
            bool changed = self.TryDryWetPlots(ref growC);
            if (!growC.HasGrowDef) {
                if (changed) growC.Commit(true);
                return;
            }
            switch (growC.State) {
                case GrowModule.Component.EState.Empty:
                    // Charges == -1: inlined SetStateAndMarkForUpdate(Ready). Native marks changed in both branches.
                    if (growC.GrowDef.m_charges == -1)
                        GrowSystem.SetStateAndMarkForUpdate(ref growC, GrowModule.Component.EState.Ready);
                    changed = true;
                    break;
                case GrowModule.Component.EState.Ready:
                    changed = GrowSystem.BeginGrowth(ref growC);
                    break;
                case GrowModule.Component.EState.Checkpoint:
                case GrowModule.Component.EState.Backfill_Checkpoint:
                    if (growC.EnteredCheckpointTime <= 0) {
                        growC.EnteredCheckpointTime = NowMinutes(self);
                        changed = true;
                    }
                    changed |= self.TryPassCheckpoint(ref growC);
                    break;
                case GrowModule.Component.EState.Growing:
                case GrowModule.Component.EState.Backfill_Growing:
                    if (self.TickGrowth(ref growC, out bool tickTrigger)) {
                        changed = true;
                        triggerChangeEvent = tickTrigger;
                    }
                    break;
                case GrowModule.Component.EState.Dead:
                case GrowModule.Component.EState.Barren:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            if ((growC.State == GrowModule.Component.EState.Backfill_Growing || growC.State == GrowModule.Component.EState.Backfill_Checkpoint)
                && self.CheckForComplete(ref growC)) {
                growC.Commit(true);
                return;
            }
            if (changed) growC.Commit(triggerChangeEvent);
        }

        // ---------------- state ----------------

        [Restores(T, "SetStateAndMarkForUpdate")]
        public static void SetStateAndMarkForUpdate(ref GrowModule.Component a_growC, GrowModule.Component.EState a_state) {
            if (a_growC.State == a_state) return;
            GrowModule.Component.EState previous = a_growC.State;
            a_growC.State = a_state;
            switch (a_state) {
                case GrowModule.Component.EState.Empty:
                    a_growC.EnteredCheckpointTime = -1;
                    break;
                case GrowModule.Component.EState.Ready:
                    if (previous == GrowModule.Component.EState.Empty || previous == GrowModule.Component.EState.Barren)
                        a_growC.ChargesRemaining = a_growC.GrowDef.m_charges;
                    break;
                case GrowModule.Component.EState.Checkpoint:
                case GrowModule.Component.EState.Backfill_Checkpoint:
                    a_growC.EnteredCheckpointTime = -1;
                    // Native inlines Instance.ConsumeStats (Instance is null-checked first).
                    if (previous == GrowModule.Component.EState.Growing || previous == GrowModule.Component.EState.Backfill_Growing)
                        GrowSystem.Instance.ConsumeStats(ref a_growC);
                    break;
                case GrowModule.Component.EState.Growing:
                case GrowModule.Component.EState.Backfill_Growing:
                case GrowModule.Component.EState.Barren:
                    break;
                case GrowModule.Component.EState.Dead:
                    GrowModule.Component.KillGrowth(ref a_growC);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(a_state), a_state, null);
            }
        }

        [Restores(T, "BeginGrowth")]
        public static bool BeginGrowth(ref GrowModule.Component a_growC) {
            if (a_growC.ChargesRemaining == 0) return false;
            AssetReferenceGameObject visual = a_growC.GrowDef.m_visualOverride;
            if (visual != null && visual.RuntimeKeyIsValid()) {
                // Native inlines HasValidChild(ref a_growC, visual).
                if (!GrowSystem.HasValidChild(ref a_growC, visual)) {
                    GrowSystem.TryClearChild(ref a_growC);
                    GlobalVars_Actors globals = GlobalVariableManager.Get<GlobalVars_Actors>();
                    PositionModule.Component posC = PositionModule.Component.Components.Get(a_growC.ActorId);
                    ActorManager actorManager = SingletonManager<ActorManager>.Instance;
                    Actor child = actorManager.CreateActorWithPosition(globals.GrowChildActorType,
                        PositionModule.Component.__f_m_levelPosition(ref posC), a_growC.ActorId, null, "", -1,
                        false, true, false, 0);

                    VisualModule.Component visualC = VisualModule.Component.Components.Get(child.Id);
                    visualC.Override = visual;
                    VisualModule.Component.Components.Commit(visualC, false);

                    GrowChildActorType.Component childC = GrowChildActorType.Component.Components.Get(child.Id);
                    childC.GrowSource = a_growC.ActorId;
                    GrowChildActorType.Component.Components.Commit(childC, false);

                    SingletonManager<ActorManager>.Instance.TriggerActorCreated(child);
                    a_growC.GrowChild = child.Id;
                }
            } else if (a_growC.GrowChild > 0) {
                GrowSystem.TryClearChild(ref a_growC);
            }
            if (a_growC.GrowDef.m_charges > 0) a_growC.ChargesRemaining--;
            a_growC.CurrentPhase = 0;
            a_growC.CurrentPhaseStartTime = -1;
            GrowSystem.SetStateAndMarkForUpdate(ref a_growC, GrowModule.Component.EState.Checkpoint);
            return true;
        }

        [Restores(T, "HasValidChild")]
        public static bool HasValidChild(ref GrowModule.Component a_growC, AssetReferenceGameObject a_visual) {
            if (a_growC.GrowChild <= 0) return false;
            if (!GrowChildActorType.Component.Components.TryGet(a_growC.GrowChild, out GrowChildActorType.Component childC)) return false;
            // Plain reference comparison (AssetReference is not a UnityEngine.Object).
            return ReferenceEquals(VisualModule.Component.Components.Get(childC.ActorId).Override, a_visual);
        }

        [Restores(T, "TryClearChild")]
        public static void TryClearChild(ref GrowModule.Component a_growC) {
            if (a_growC.GrowChild <= 0) return;
            SingletonManager<ActorManager>.Instance.DestroyActor(a_growC.GrowChild, false);
            a_growC.GrowChild = -1;
        }

        [Restores(T, "TickGrowth")]
        public static bool TickGrowth(GrowSystem self, ref GrowModule.Component a_growC, out bool a_triggerChangeEvent) {
            bool changed = false;
            a_triggerChangeEvent = false;
            int now = NowMinutes(self);
            if (a_growC.CurrentPhaseStartTime <= 0) {
                a_growC.CurrentPhaseStartTime = now;
                changed = true;
            }
            GrowPhasesSource.Phase phase = a_growC.GrowDef.Phase;
            int elapsed = now - a_growC.CurrentPhaseStartTime;
            if (!DebugOptions.InstantGrow) {
                // Inlined DebugOptions.RapidFarmGrowth (PlayerPrefBool value): 10 minutes per phase.
                bool rapid = PlayerPrefSerializedValue<bool, int>.__f_m_value(DebugOptions.__f_m_rapidFarmGrowth());
                if (elapsed < (rapid ? 10 : phase.TimePerPhase)) return changed;
            }
            a_growC.CurrentPhaseStartTime = -1;
            if (a_growC.CurrentPhase < phase.NumPhases) a_growC.CurrentPhase++;
            if (a_growC.CurrentPhase < phase.NumPhases - 1) {
                GrowSystem.SetStateAndMarkForUpdate(ref a_growC, GrowModule.Component.EState.Checkpoint);
            } else {
                if (a_growC.GrowDef is SeedType && a_growC.State == GrowModule.Component.EState.Growing)
                    GlobalEvents.OnSeedGrown?.Invoke(a_growC.ActorId);
                // Inlined SetStateAndMarkForUpdate(Backfill_Checkpoint).
                GrowSystem.SetStateAndMarkForUpdate(ref a_growC, GrowModule.Component.EState.Backfill_Checkpoint);
                GrowSystem.SpawnBackfill(ref a_growC);
            }
            a_triggerChangeEvent = true;
            return true;
        }

        [Restores(T, "CheckForComplete")]
        public static bool CheckForComplete(GrowSystem self, ref GrowModule.Component a_growC) {
            // Inlined GrowModule.Component.RemainingToSpawn (GrowDef.m_quantity - NumSpawned).
            if (a_growC.GrowDef.m_quantity - a_growC.NumSpawned > 0) return false;
            if (a_growC.NumHarvested < a_growC.GrowDef.m_quantity) return false;
            a_growC.MarkAllNodesAsEmpty();
            switch (a_growC.GrowDef.m_onHarvested) {
                case GrowDefSO.EHarvestBehaviour.Barren:
                    GrowSystem.SetStateAndMarkForUpdate(ref a_growC, GrowModule.Component.EState.Barren);
                    break;
                case GrowDefSO.EHarvestBehaviour.Reset:
                    // Native passes Checkpoint (2), not Ready.
                    GrowSystem.SetStateAndMarkForUpdate(ref a_growC, GrowModule.Component.EState.Checkpoint);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            a_growC.CurrentPhase = 0;
            a_growC.CurrentPhaseStartTime = -1;
            a_growC.NumSpawned = 0;
            a_growC.NumHarvested = 0;
            return true;
        }

        // ---------------- produce spawning ----------------

        [Restores(T, "SpawnBackfill")]
        public static void SpawnBackfill(ref GrowModule.Component a_growC) {
            if (a_growC.SpawnedActors == null) a_growC.SpawnedActors = new Dictionary<int, GrowModule.Component.SpawnedItem>();
            if (a_growC.RecentlySpawnedNodes == null) a_growC.RecentlySpawnedNodes = new List<int>();
            a_growC.RecentlySpawnedNodes.Clear();
            // Inlined RemainingToSpawn here; the in-loop check below is a real call in native.
            if (a_growC.GrowDef.m_quantity - a_growC.NumSpawned <= 0) return;
            for (int i = 0; i < a_growC.GrowDef.m_attachPoints.Count; i++) {
                if (!a_growC.SpawnedActors.TryGetValue(i, out GrowModule.Component.SpawnedItem item)) {
                    item = new GrowModule.Component.SpawnedItem();
                    item.SetEmpty();
                    a_growC.SpawnedActors[i] = item;
                }
                if (item.Type != GrowModule.Component.SpawnedItem.EType.Empty && item.Type != GrowModule.Component.SpawnedItem.EType.Harvested)
                    continue;
                GrowSystem.SpawnBackfill(i, ref a_growC);
                a_growC.RecentlySpawnedNodes.Add(i);
                if (a_growC.RemainingToSpawn <= 0) return;
            }
        }

        [Restores(T, "SpawnBackfill")]
        public static void SpawnBackfillAt(int a_index, ref GrowModule.Component a_growC) {
            IProduce produce = a_growC.GrowDef.m_produce.GetProduce(-1);
            if (!(produce is ItemActorType item))
                throw new Exception(string.Format("{0} Tried to spawn a non-item type: {1}", a_growC.ActorId, produce));
            GrowModule.Component.SpawnedItem spawned = a_growC.SpawnedActors[a_index];
            if (!a_growC.GrowDef.m_hideProduce) {
                Actor actor = GrowSystem.SpawnItemAtNode(item, ref a_growC, a_index);
                int spawnedId = actor.Id;
                // Inlined SpawnedItem.SetVisible(spawnedId, item).
                spawned.Type = GrowModule.Component.SpawnedItem.EType.Spawned;
                spawned.Item = item;
                spawned.Id = spawnedId;
                AchievementStatSO stat = a_growC.GrowDef.m_produceStatUnlock;
                if (stat != null)
                    Singleton<AchievementStats>.Instance.AddValue(-1, a_growC.GrowDef.m_produceStatUnlock, actor.Id, 1);
            } else {
                // Inlined SpawnedItem.SetHidden(item).
                spawned.Type = GrowModule.Component.SpawnedItem.EType.Invisible;
                spawned.Item = item;
                spawned.Id = -1;
            }
            a_growC.NumSpawned++;
        }

        [Restores(T, "SpawnItemAtNode")]
        public static Actor SpawnItemAtNode(ItemActorType a_item, ref GrowModule.Component a_growC, int a_index) {
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_growC.ActorId);
            // Native indexes the attach point (bounds-checked) but never uses it: the item spawns at the plot position.
            _ = a_growC.GrowDef.m_attachPoints[a_index];
            return SingletonManager<ActorManager>.Instance.CreateActorWithPosition(a_item,
                PositionModule.Component.__f_m_levelPosition(ref posC), a_growC.ActorId, null, "", -1, false, false, false, 0);
        }

        // ---------------- checkpoints / water ----------------

        // Native inlines HasPassedCheckpoint; Backfill_Checkpoint -> Backfill_Growing, otherwise -> Growing (inlined setters).
        [Restores(T, "TryPassCheckpoint")]
        public static bool TryPassCheckpoint(GrowSystem self, ref GrowModule.Component a_growC) {
            if (!self.HasPassedCheckpoint(ref a_growC) && !DebugOptions.InstantGrow)
                return self.TryDeath(ref a_growC);
            if (a_growC.State == GrowModule.Component.EState.Backfill_Checkpoint)
                GrowSystem.SetStateAndMarkForUpdate(ref a_growC, GrowModule.Component.EState.Backfill_Growing);
            else
                GrowSystem.SetStateAndMarkForUpdate(ref a_growC, GrowModule.Component.EState.Growing);
            return true;
        }

        [Restores(T, "HasPassedCheckpoint")]
        public static bool HasPassedCheckpoint(GrowSystem self, ref GrowModule.Component a_growC) {
            if (!a_growC.GrowDef.m_requiresWater) return true;
            if (Data(self).IsRaining && WeatherDataSO.IsActorOnWeatherLevel(a_growC.ActorId)) return true;
            return WetModule.Components.TryGet(a_growC.ActorId, out WetModule.Component wetC) && wetC.IsWet;
        }

        [Restores(T, "ConsumeStats")]
        public static void ConsumeStats(GrowSystem self, ref GrowModule.Component a_growC) {
            if (!a_growC.GrowDef.m_requiresWater) return;
            if (!WetModule.Components.TryGet(a_growC.ActorId, out WetModule.Component wetC)) return;
            wetC.IsWet = false;
            wetC.Commit(true);
        }

        [Restores(T, "IsWet")]
        public static bool IsWet(GrowSystem self, ref GrowModule.Component a_growC) =>
            WetModule.Component.Components.TryGet(a_growC.ActorId, out WetModule.Component wetC) && wetC.IsWet;

        // Native inlines IsWet; only Empty / Dead / Barren plots dry out.
        [Restores(T, "TryDryWetPlots")]
        public static bool TryDryWetPlots(GrowSystem self, ref GrowModule.Component a_growC) {
            GrowModule.Component.EState state = a_growC.State;
            if (state != GrowModule.Component.EState.Empty && state != GrowModule.Component.EState.Dead && state != GrowModule.Component.EState.Barren)
                return false;
            if (!self.IsWet(ref a_growC)) return false;
            return self.TryDry(ref a_growC);
        }

        // Reuses CurrentPhaseStartTime as the "wet since" timestamp (native).
        [Restores(T, "TryDry")]
        public static bool TryDry(GrowSystem self, ref GrowModule.Component a_growC) {
            using (GrowSystem.__f_p_tryDry().Auto()) {
                bool changed = false;
                if (WetModule.Component.Components.TryGet(a_growC.ActorId, out WetModule.Component wetC)) {
                    int now = NowMinutes(self);
                    if (a_growC.CurrentPhaseStartTime <= 0) {
                        a_growC.CurrentPhaseStartTime = now;
                        changed = true;
                    }
                    if (now - a_growC.CurrentPhaseStartTime > GrowSystem.__f_m_emptyPlotDryTime(self)) {
                        a_growC.CurrentPhaseStartTime = -1;
                        wetC.IsWet = false;
                        wetC.Commit(true);
                        changed = true;
                    }
                }
                return changed;
            }
        }

        [Restores(T, "TryDeath")]
        public static bool TryDeath(GrowSystem self, ref GrowModule.Component a_growC) {
            using (GrowSystem.__f_p_tryDeath().Auto()) {
                if (a_growC.GrowDef.m_immortal) return false;
                int timeUntilDeath = GrowSystem.__f_m_timeUntilDeath(self);
                int enteredCheckpoint = a_growC.EnteredCheckpointTime;
                int elapsed = NowMinutes(self) - enteredCheckpoint;
                // Inlined DebugOptions.RapidFarmDeath (PlayerPrefBool value): die after 20 minutes.
                bool rapid = PlayerPrefSerializedValue<bool, int>.__f_m_value(DebugOptions.__f_m_rapidFarmDeath());
                bool dead = rapid ? elapsed > 20 : elapsed > timeUntilDeath;
                if (!dead) return false;
                // Inlined SetStateAndMarkForUpdate(Dead) -> KillGrowth.
                GrowSystem.SetStateAndMarkForUpdate(ref a_growC, GrowModule.Component.EState.Dead);
                return true;
            }
        }
    }
}
