using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Cameras;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using Core.Options;
using Core.Player;
using Core.Serialization;
using Core.Sim;
using Core.Sim.Systems;
using Core.Utils;
using Unity.Profiling;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using WildC = Core.Actors.Modules.WildlifeActorModule.Component;

namespace GGT.Recovery.States {
    // Core.Sim.Systems.WildlifeSystem (ambient wildlife pooling / spawning around local players) and the non-AI parts of
    // WildlifeActorModule.Component, translated from isil-annotated/WildlifeSystem*.txt, WildlifeActorModule_NestedType_Component.txt
    // and the objdis output (static array blobs read from global-metadata with LibCpp2IL StaticArrayInitialValue).
    public static class R7SimBWildlife {
        const string T = "Core.Sim.Systems.WildlifeSystem";
        const string OD = "Core.Sim.Systems.WildlifeSystem/IData/ObserverData";
        const string WC = "Core.Actors.Modules.WildlifeActorModule/Component";
        const EOptionsKeys WildlifeOption = (EOptionsKeys)69;

        static WildlifeSystem.IData Data(WildlifeSystem self) => SimSystem<WildlifeSystem.IData>.__f_m_instanceData(self);

        // ---------------- construction ----------------

        [Restores(T, ".ctor")]
        public static void Ctor(WildlifeSystem self) {
            WildlifeSystem.__f_m_appearTimerMin(self) = 2.5f;
            WildlifeSystem.__f_m_appearTimerMax(self) = 7f;
            WildlifeSystem.__f_m_opSpawnAttemptsPerTick(self) = WildlifeSystem.__f_s_spawnAttempts()[2];
            WildlifeSystem.__f_m_opTargetWildlifeNum(self) = WildlifeSystem.__f_s_targetNumArray()[2];
            WildlifeSystem.__f_m_opAppearTimerMul(self) = WildlifeSystem.__f_s_appearTimeMulArray()[2];
            WildlifeSystem.__f_m_opAappearDistanceSq(self) = WildlifeSystem.__f_s_appearDistSqArray()[2];
            // base("Wildlife System"): the placeholder ctor chains with a null id, so redo what SimSystem..ctor derives from it.
            SimSystem.__bf_Id(self) = "Wildlife System";
            self.ProfileMarker = new ProfilerMarker("Wildlife System System");
        }

        // Array literals are the native RuntimeHelpers.InitializeArray blobs.
        [Restores(T, ".cctor")]
        public static void Cctor() {
            WildlifeSystem.__f_s_screenGridProjectionPadding() = 1.5f;
            WildlifeSystem.__f_s_projectionInAnyFrustumCheck() = 1f;
            WildlifeSystem.__f_s_guardBoundOuter() = 0.25f;
            WildlifeSystem.__f_s_spawnAttempts() = new int[] { 0, 1, 1, 1, 1, 2, 4 };
            WildlifeSystem.__f_s_targetNumArray() = new int[] { 0, 4, 8, 16, 24, 128, 256 };
            WildlifeSystem.__f_s_appearTimeMulArray() = new float[] { 1f, 1f, 1f, 0.7f, 0.4f, 0.2f, 0.05f };
            WildlifeSystem.__f_s_appearDistSqArray() = new float[] { 49f, 49f, 25f, 9f, 6f, 0.25f, BitConverter.Int32BitsToSingle(0x3B23D70B) };
        }

        [Restores(OD, ".ctor")]
        public static void ObserverData_Ctor(WildlifeSystem.IData.ObserverData self) { }

        // ---------------- lifecycle / options ----------------

        // No base call natively. The option read is the inlined OnWildlifeTargetChange.
        [Restores(T, "OnGameReadyInternal")]
        public static void OnGameReadyInternal(WildlifeSystem self, bool a_isNewGame) {
            WildlifeActorModule.__f_s_scareKernel() = CellKernelBuilder.GetShuffledCircle(2);
            GameOptions.AddEventListener(WildlifeOption, self.OnWildlifeTargetChange);
            ApplyWildlifeOption(self);
        }

        // No base call natively.
        [Restores(T, "ResetSystemInternal")]
        public static void ResetSystemInternal(WildlifeSystem self) {
            GameOptions.RemoveEventListener(WildlifeOption, self.OnWildlifeTargetChange);
            foreach (WildlifeSystem.IData.ObserverData observer in Data(self).m_observerData.Values)
                observer.MinTimer = WildlifeSystem.__f_m_appearTimerMax(self);
        }

        [Restores(T, "OnWildlifeTargetChange")]
        public static void OnWildlifeTargetChange(WildlifeSystem self, EOptionsKeys obj) => ApplyWildlifeOption(self);

        static void ApplyWildlifeOption(WildlifeSystem self) {
            int level = GameOptions.Options.GetOption(WildlifeOption, 2);
            int max = WildlifeSystem.__f_s_targetNumArray().Length - 1;
            if (max < level) level = max;
            int index = level < 0 ? 0 : level;
            WildlifeSystem.__f_m_opSpawnAttemptsPerTick(self) = WildlifeSystem.__f_s_spawnAttempts()[index];
            WildlifeSystem.__f_m_opTargetWildlifeNum(self) = WildlifeSystem.__f_s_targetNumArray()[index];
            WildlifeSystem.__f_m_opAppearTimerMul(self) = WildlifeSystem.__f_s_appearTimeMulArray()[index];
            WildlifeSystem.__f_m_opAappearDistanceSq(self) = WildlifeSystem.__f_s_appearDistSqArray()[index];
        }

        // ---------------- pooling ----------------

        [Restores(T, "CanUnPoolActor")]
        public static bool CanUnPoolActor(WildlifeSystem self) =>
            Data(self).m_managedActorIds.Count < WildlifeSystem.__f_m_opTargetWildlifeNum(self);

        [Restores(T, "GetPooledActor")]
        public static bool GetPooledActor(WildlifeSystem self, out int actorOutID, PooledAgentActorType wildlifeAsset, ref LevelPosition a_safePos) {
            if (wildlifeAsset == null) {
                actorOutID = -1;
                return false;
            }
            if (Data(self).m_pooledActorIds.TryGetValue(wildlifeAsset.GUID, out List<int> pooled) && pooled.Count > 0) {
                actorOutID = pooled[pooled.Count - 1];
                pooled.RemoveAt(pooled.Count - 1);
                if (VisualModule.Component.Components.TryGet(actorOutID, out VisualModule.Component visualC)) {
                    visualC.RerollOverride();
                    visualC.Commit(true);
                }
                VisualModule.Component.ShowHide(actorOutID, true, true);
                Data(self).m_managedActorIds.Add(actorOutID);
                return true;
            }
            if (Data(self).m_managedActorIds.Count >= WildlifeSystem.__f_m_opTargetWildlifeNum(self)) {
                actorOutID = -1;
                return false;
            }
            Actor actor = SingletonManager<ActorManager>.Instance.CreateActorWithPosition(wildlifeAsset, a_safePos);
            actorOutID = actor.Id;
            Data(self).m_managedActorIds.Add(actor.Id);
            return true;
        }

        // List.RemoveAtSwapBack-style removal is inlined natively.
        [Restores(T, "PoolActor")]
        public static void PoolActor(WildlifeSystem self, int a_actorId, int a_managedIndex) {
            ActorComponent actorC = ActorComponent.Components.Get(a_actorId);
            actorC.IsActive = false;
            ActorComponent.Components.Commit(actorC, true);
            WildlifeSystem.IData data = Data(self);
            ActorType type = actorC.Type;
            if (!data.m_pooledActorIds.TryGetValue(type.GUID, out List<int> pooled)) {
                pooled = new List<int>();
                pooled.Add(a_actorId);
                data.m_pooledActorIds.Add(type.GUID, pooled);
            } else {
                pooled.Add(a_actorId);
            }
            List<int> managed = data.m_managedActorIds;
            int index = a_managedIndex;
            if (index < 0 || index >= managed.Count || managed[index] != a_actorId)
                index = managed.IndexOf(a_actorId);
            if (index >= 0) {
                int last = managed.Count - 1;
                if (index != last) managed[index] = managed[last];
                managed.RemoveAt(last);
            }
            VisualModule.Component.ShowHide(a_actorId, false, true);
        }

        // ---------------- tick ----------------

        [Restores(T, "TickInternal")]
        public static void TickInternal(WildlifeSystem self) {
            WildlifeSystem.IData data = Data(self);
            foreach (KeyValuePair<int, WildlifeSystem.IData.ObserverData> pair in data.m_observerData) {
                WildlifeSystem.IData.ObserverData observer = pair.Value;
                float delta = TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).LastDeltaMinutes;
                if (0f > delta) delta = 0f;
                observer.MinTimer -= delta;
            }
            List<PlayerWrapper_Local> players = SingletonManager<PlayerManager>.Instance.ActiveLocalActors;
            if (players == null || SingletonManager<PlayerManager>.Instance.ActiveLocalActors.Count == 0) return;
            WildlifeSystem.__f_m_slicedTickPerPlayer(self) =
                (WildlifeSystem.__f_m_slicedTickPerPlayer(self) + 1) % SingletonManager<PlayerManager>.Instance.ActiveLocalActors.Count;
            PlayerWrapper_Local player = SingletonManager<PlayerManager>.Instance.ActiveLocalActors[WildlifeSystem.__f_m_slicedTickPerPlayer(self)];
            int playerActorId = player.ActorId;
            data = Data(self);
            if (!data.m_observerData.TryGetValue(playerActorId, out WildlifeSystem.IData.ObserverData obs)) {
                obs = new WildlifeSystem.IData.ObserverData();
                data.m_observerData.Add(playerActorId, obs);
            }
            if (0f >= obs.MinTimer) {
                if (!PositionModule.Component.Components.TryGet(player.ActorId, out PositionModule.Component posC)) return;
                EnviroDataSO enviro = SingletonManager<EnviroManager>.Instance.GetActiveEnviro(player.LocalId);
                if (enviro && enviro.wildLifeActors.Length != 0) {
                    Vector3 pos = posC.UnityWorldPosition;
                    float dx = pos.x - obs.LastUpdatePos.x;
                    float dz = pos.z - obs.LastUpdatePos.z;
                    if (dz * dz + dx * dx >= WildlifeSystem.__f_m_opAappearDistanceSq(self)) {
                        for (int i = 0; i < WildlifeSystem.__f_m_opSpawnAttemptsPerTick(self); i++) {
                            if (Data(self).m_managedActorIds.Count >= WildlifeSystem.__f_m_opTargetWildlifeNum(self)) continue;
                            if (self.InitNewWildlifeActor(posC.GetGridRef(), player.m_cameraModule, enviro)) {
                                obs.MinTimer = UnityEngine.Random.Range(WildlifeSystem.__f_m_appearTimerMin(self), WildlifeSystem.__f_m_appearTimerMax(self))
                                               * WildlifeSystem.__f_m_opAppearTimerMul(self);
                                obs.LastUpdatePos = pos;
                            }
                        }
                    }
                }
            }
            for (int i = Data(self).m_managedActorIds.Count - 1; i >= 0; i--)
                self.TickActiveWildlifeActor(Data(self).m_managedActorIds[i], i, false);
        }

        [Restores(T, "InitNewWildlifeActor")]
        public static bool InitNewWildlifeActor(WildlifeSystem self, GridManager.Grid a_grid, PlayerCamera a_playerCamera, EnviroDataSO a_enviro) {
            if (!self.GetGuardBoundVisualPosition(a_playerCamera, out Vector3 visualPos, out float screenPct, WildlifeSystem.__f_s_screenGridProjectionPadding()))
                return false;
            if (self.IsVisualPositionInsideAnyGuardBounds(visualPos, screenPct * WildlifeSystem.__f_s_projectionInAnyFrustumCheck())) return false;
            Vector3 gridSpace = GridHelper.UnityWorldToGridSpace(a_grid, visualPos);
            var coord = new Vector2Int(Mathf.FloorToInt(gridSpace.x), Mathf.FloorToInt(gridSpace.z));
            if (!a_grid.TryGetCellAtCoord(coord, out GridCell cell)) return false;
            if (!cell.IsEmptyCell(true)) return false;
            if (!cell.Terrain.m_NPCCanIdle) return false;
            PooledAgentActorType asset = a_enviro ? a_enviro.GetRandomWildlifeAsset(cell.Terrain) : null;
            // Inlined LevelPosition(cell centre, grid level).
            var spawnPos = new LevelPosition(cell.WorldPosition + GridCell.s_cellAABBHalfExtentV3, Grid2D.__f_m_level(a_grid));
            if (!self.GetPooledActor(out int actorId, asset, ref spawnPos)) return false;
            PositionModule.Component.SetPosition(actorId, spawnPos, true, false, false);
            ActorComponent actorC = ActorComponent.Components.Get(actorId);
            actorC.IsActive = true;
            ActorComponent.Components.Commit(actorC, true);
            WildC wildC = WildC.Components.Get(actorId);
            wildC.Init(Data(self).m_managedActorIds.Count - 1);
            WildC.Components.Commit(wildC, true);
            return true;
        }

        [Restores(T, "GetGuardBoundVisualPosition")]
        public static bool GetGuardBoundVisualPosition(WildlifeSystem self, PlayerCamera a_playerCam, out Vector3 a_result, out float a_screenPct, float a_paddingDist) {
            Vector3 target = a_playerCam.ViewingCameraTargetPosition;
            float x = UnityEngine.Random.value - 0.5f;
            float z = UnityEngine.Random.value - 0.5f;
            if (MoveableModule.Component.Components.TryGet(a_playerCam.Source.ActorId, out MoveableModule.Component moveC)) {
                MoveableModule source = moveC.Source;
                float speed = Mathf.Min(source.MaxVelocity, source.Acceleration / source.DecaySpeed);
                x = moveC.Velocity.x / speed * 0.25f + x;
                z = moveC.Velocity.z / speed * 0.25f + z;
            }
            // Inlined Vector3.normalized (1e-5 threshold), then the Ray ctor normalises again.
            var ray = new Ray(target, new Vector3(x, 0f, z).normalized);
            if (!a_playerCam.IntersectLineToCameraFrustum(ray, 0f, out a_result, a_paddingDist)) {
                a_screenPct = 0f;
                a_result = Vector3.zero;
                return false;
            }
            Camera cam = a_playerCam.Camera;
            Vector3 viewport = cam.WorldToViewportPoint(a_result, Camera.MonoOrStereoscopicEye.Mono);
            if (viewport.z < 0f) {
                a_screenPct = float.PositiveInfinity;
            } else {
                float px = Mathf.Abs(viewport.x + viewport.x - 1f);
                float py = Mathf.Abs(viewport.y + viewport.y - 1f);
                a_screenPct = (px < py ? px : py) - 1f;
            }
            return true;
        }

        [Restores(T, "IsVisualPositionInsideAnyGuardBounds")]
        public static bool IsVisualPositionInsideAnyGuardBounds(WildlifeSystem self, Vector3 a_testPos, float a_guardBound) {
            foreach (PlayerWrapper_Local player in SingletonManager<PlayerManager>.Instance.ActiveLocalActors) {
                Camera cam = player.m_cameraModule.Camera;
                Vector3 viewport = cam.WorldToViewportPoint(a_testPos, Camera.MonoOrStereoscopicEye.Mono);
                if (!(viewport.z >= 0f)) continue;
                if (!(viewport.x > -a_guardBound)) continue;
                if (!(a_guardBound + 1f > viewport.x)) continue;
                if (!(viewport.y > -a_guardBound)) continue;
                if (a_guardBound + 1f > viewport.y) return true;
            }
            return false;
        }

        // Every 4th tick (per managed slot) the actor is pooled once it leaves all players' guard bounds.
        [Restores(T, "TickActiveWildlifeActor")]
        public static void TickActiveWildlifeActor(WildlifeSystem self, int a_actorId, int a_managedIndex, bool a_forceRemoval) {
            ActorComponent actorC = ActorComponent.Components.Get(a_actorId);
            if (!actorC.IsActive) return;
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_actorId);
            if (!a_forceRemoval) {
                bool pool = false;
                if ((SingletonManager<TimeManager>.Instance.AppTime_CurrentTick + a_managedIndex) % 4 == 0) {
                    Vector3 pos = posC.UnityWorldPosition;
                    if (!self.IsVisualPositionInsideAnyGuardBounds(pos, WildlifeSystem.__f_s_guardBoundOuter())) pool = true;
                }
                if (!pool) {
                    WildC wildC = WildC.Components.Get(a_actorId);
                    float delta = TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime).LastDeltaMinutes;
                    float dt = 0f >= delta ? 0f : delta;
                    if (wildC.TickWildlifeAI(a_actorId, dt)) return;
                }
            }
            self.PoolActor(a_actorId, a_managedIndex);
        }

        // ---------------- WildlifeActorModule.Component (non-AI) ----------------

        // Native inlines AddVec3 (three AddInternalFloat with Vector3.zero) and AddEnum.
        [Restores(WC, "SerializeChild")]
        public static void Wild_SerializeChild(ref WildC self, Serializer a_serializer) {
            a_serializer.AddFloat(14, ref self.m_timer, 0f);
            Vector3 zero = Vector3.zero;
            a_serializer.AddInternalFloat(14, ref self.m_wanderDest.x, zero.x);
            a_serializer.AddInternalFloat(14, ref self.m_wanderDest.y, zero.y);
            a_serializer.AddInternalFloat(14, ref self.m_wanderDest.z, zero.z);
            a_serializer.AddInt(14, ref self.m_tickOffset, 0);
            a_serializer.AddEnum(14, ref self.m_currentState, WildC.AIState.IDLE);
        }

        [Restores(WC, "SetDefaultValues")]
        public static void Wild_SetDefaultValues(ref WildC self) { }

        // Native (shared generic default): returns a_default.
        [Restores(WC, "GetValue")]
        public static T1 Wild_GetValue<T1>(ref WildC self, string a_command, T1 a_default) => a_default;

        // Inlines SetState(IDLE, true) (keeps its Random.Range call) and then forces m_timer = -1.
        [Restores(WC, "Init")]
        public static void Wild_Init(ref WildC self, int a_idOffset) {
            self.m_tickOffset = WildlifeActorModule.s_tickRate + a_idOffset;
            self.m_wanderDest = Vector3.zero;
            self.m_timer = UnityEngine.Random.Range(self.Source.minWanderTime, self.Source.maxWanderTime);
            self.m_currentState = WildC.AIState.IDLE;
            self.m_timer = -1f;
            int count = WildlifeActorModule.__f_s_scareKernel().Count;
            self.m_scareSweepIndex = count > 0 ? a_idOffset % count : 0;
            self.m_scareSweepHitCount = 0;
            self.m_scareSweepVecAcc = Vector3.zero;
        }

        [Restores(WC, "SetState")]
        public static void Wild_SetState(ref WildC self, WildC.AIState a_state, bool a_force) {
            if (self.m_currentState == a_state && !a_force) return;
            switch (a_state) {
                case WildC.AIState.IDLE:
                    self.m_timer = UnityEngine.Random.Range(self.Source.minWanderTime, self.Source.maxWanderTime);
                    break;
                case WildC.AIState.FLEE:
                    self.m_timer = UnityEngine.Random.Range(self.Source.fleeMinTime, self.Source.fleeMaxTime);
                    break;
                case WildC.AIState.FOLLOW:
                    self.m_timer = UnityEngine.Random.Range(self.Source.followTimeMinMax.x, self.Source.followTimeMinMax.y);
                    break;
                case WildC.AIState.ESCAPE:
                    self.m_timer = 8f;
                    break;
            }
            self.m_currentState = a_state;
        }
    }
}
