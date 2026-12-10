using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using LevelData_Level = Core.Level.LevelData.Level;
using WildC = Core.Actors.Modules.WildlifeActorModule.Component;

namespace GGT.Recovery.States {
    // WildlifeActorModule.Component AI (idle wander, scare sweep -> flee / escape, follow), translated from the objdis output of
    // GameAssembly 0x180e35..0x180e375 (float-heavy; ISIL drops the xmm moves). 0x180611300 = Vector3.Magnitude (inlined
    // Vector3.normalized with the 1e-5 threshold), 0x184807F40 = 0.5f, 0x184807FB0 = 0.75f, 0x184807EB0 = 0.25f.
    public static class R7SimBWildlifeAI {
        const string WC = "Core.Actors.Modules.WildlifeActorModule/Component";

        // Inlined LevelPosition world position (m_localOffsetRotation == 0 ? Raw : Rotated).
        static Vector3 WorldPos(ref PositionModule.Component posC) => PositionModule.Component.__f_m_levelPosition(ref posC).WorldPosition;

        // Inlined SetState(a_state) (no force).
        static void SetStateInline(ref WildC self, WildC.AIState a_state) => self.SetState(a_state, false);

        [Restores(WC, "TickWildlifeAI")]
        public static bool TickWildlifeAI(ref WildC self, int a_actorId, float a_deltaT) {
            self.m_timer -= a_deltaT;
            switch (self.m_currentState) {
                case WildC.AIState.IDLE: {
                    WildlifeActorModule source = self.Source;
                    if (0f > self.m_timer) {
                        self.m_timer = UnityEngine.Random.Range(source.minWanderTime, source.maxWanderTime);
                        self.SetRandomWanderDestination(a_actorId);
                    } else if (source.bCanFlee || source.bCanEscape) {
                        if (source.bCanFollow) TickFollowSearch(ref self, a_actorId);
                        else self.AdvanceScareSweep(a_actorId);
                    } else if (source.bCanFollow) {
                        TickFollowSearch(ref self, a_actorId);
                    }
                    break;
                }
                case WildC.AIState.FLEE:
                    self.AdvanceScareSweep(a_actorId);
                    if (0f > self.m_timer) SetStateInline(ref self, WildC.AIState.IDLE);
                    break;
                case WildC.AIState.FOLLOW:
                    self.CheckFollowSearch(a_actorId);
                    if (0f > self.m_timer) SetStateInline(ref self, WildC.AIState.IDLE);
                    break;
                case WildC.AIState.ESCAPE:
                    if (0f > self.m_timer) return false;
                    break;
            }
            WildC.Components.Commit(self, true);
            return true;
        }

        // Follow search runs only every s_tickRate ticks (offset per actor).
        static void TickFollowSearch(ref WildC self, int a_actorId) {
            int tick = SingletonManager<TimeManager>.Instance.AppTime_CurrentTick;
            if ((self.m_tickOffset + tick) % WildlifeActorModule.s_tickRate != 0) return;
            self.CheckFollowSearch(a_actorId);
        }

        [Restores(WC, "AdvanceScareSweep")]
        public static bool AdvanceScareSweep(ref WildC self, int a_actorId) {
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_actorId);
            Vector3 myPos = WorldPos(ref posC);
            LevelData_Level level = LevelOf(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[level.LevelIndex];
            if (grid == null) return false;
            int cellX = Mathf.FloorToInt(myPos.x);
            int cellY = Mathf.FloorToInt(myPos.z);
            if (cellX < 0 || cellX >= grid.Width || cellY < 0 || cellY >= grid.Height) return false;
            CellKernel kernel = WildlifeActorModule.__f_s_scareKernel();
            int samples = WildlifeActorModule.s_scareSamplesPerTick;
            Type scareType = typeof(ScareWildlifeModule.Component);
            bool result = false;
            for (int s = 0; s < samples; s++) {
                Vector2Int offset = kernel.Offsets[self.m_scareSweepIndex % kernel.Count];
                var coord = new Vector2Int(offset.x + cellX, offset.y + cellY);
                if (grid.TryGetCellAtCoord(coord, out GridCell cell)) {
                    foreach (int agentId in cell.Agents) {
                        if (!DisabledActors.CanProcessActions(agentId, true)) continue;
                        if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(agentId, out Actor actor)) continue;
                        if (!actor.HasComponent(scareType)) continue;
                        if (!PositionModule.Component.Components.TryGet(agentId, out PositionModule.Component otherPosC)) continue;
                        Vector3 acc = self.m_scareSweepVecAcc;
                        Vector3 other = WorldPos(ref otherPosC);
                        self.m_scareSweepVecAcc = new Vector3(myPos.x - other.x + acc.x, myPos.y - other.y + acc.y, myPos.z - other.z + acc.z);
                        self.m_scareSweepHitCount++;
                    }
                }
                self.m_scareSweepIndex++;
                if (self.m_scareSweepIndex < kernel.Count) continue;
                self.m_scareSweepIndex = 0;
                if (self.m_scareSweepHitCount <= 0) {
                    self.m_scareSweepVecAcc = Vector3.zero;
                    continue;
                }
                float hits = self.m_scareSweepHitCount;
                Vector3 sum = self.m_scareSweepVecAcc;
                var average = new Vector3(sum.x / hits, sum.y / hits, sum.z / hits);
                self.m_scareSweepVecAcc = Vector3.zero;
                self.m_scareSweepHitCount = 0;
                bool resolved = self.ResolveScareDecision(a_actorId, myPos, average);
                result = resolved | result;
            }
            return result;
        }

        static LevelData_Level LevelOf(ref PositionModule.Component posC) =>
            LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref posC));

        [Restores(WC, "ResolveScareDecision")]
        public static bool ResolveScareDecision(ref WildC self, int a_actorId, Vector3 a_myPos, Vector3 a_scareVec) {
            float scareSq = a_scareVec.z * a_scareVec.z + a_scareVec.x * a_scareVec.x;
            float destDx = self.m_wanderDest.x - a_myPos.x;
            float destDz = self.m_wanderDest.z - a_myPos.z;
            float destSq = destDz * destDz + destDx * destDx;
            WildlifeActorModule source = self.Source;
            bool escape = source.bCanEscape && source.escapeThresholdSq > scareSq;
            bool tryEscape = escape;
            if (source.bCanFlee && !escape) {
                if (!(scareSq > destSq)) return false;
                if (self.SetFleeDestination(a_actorId, a_scareVec)) {
                    SetStateInline(ref self, WildC.AIState.FLEE);
                    return true;
                }
                tryEscape = self.Source.bCanEscape;
            }
            if (!tryEscape) return false;
            float x = UnityEngine.Random.value - 0.5f;
            float z = UnityEngine.Random.value - 0.5f;
            Vector3 dir = new Vector3(x, 0f, z).normalized;
            float wander = self.Source.wanderDistance;
            self.SetFleeDestination(a_actorId, new Vector3(wander * dir.x, wander * dir.y, wander * dir.z));
            SetStateInline(ref self, WildC.AIState.ESCAPE);
            return true;
        }

        [Restores(WC, "CheckFollowSearch")]
        public static bool CheckFollowSearch(ref WildC self, int a_actorId) {
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_actorId);
            Vector3 myPos = WorldPos(ref posC);
            ActorManager actors = SingletonManager<ActorManager>.Instance;
            Type scareType = typeof(ScareWildlifeModule.Component);
            if (!actors.GetFirstActorSpatial(PositionModule.Component.__f_m_levelPosition(ref posC), 2, out Actor found, scareType)) return false;
            if (!PositionModule.Component.Components.TryGet(found.Id, out PositionModule.Component otherPosC)) return false;
            Vector3 other = WorldPos(ref otherPosC);
            Vector3 dir = new Vector3(myPos.x - other.x, myPos.y - other.y, myPos.z - other.z).normalized;
            float desired = self.Source.followDesiredDist;
            var target = new Vector3(dir.x * desired + other.x, dir.y * desired + other.y, dir.z * desired + other.z);
            if (self.SetFollowDestination(a_actorId, target)) {
                SetStateInline(ref self, WildC.AIState.FOLLOW);
                return true;
            }
            SetStateInline(ref self, WildC.AIState.IDLE);
            return false;
        }

        [Restores(WC, "SetRandomWanderDestination")]
        public static bool SetRandomWanderDestination(ref WildC self, int a_actorId) {
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_actorId);
            Vector3 pos = WorldPos(ref posC);
            self.m_wanderDest = pos;
            float x = UnityEngine.Random.value - 0.5f;
            float z = UnityEngine.Random.value - 0.5f;
            Vector3 dir = new Vector3(x, 0f, z).normalized;
            float wander = self.Source.wanderDistance;
            float sx = wander * dir.x, sy = wander * dir.y, sz = wander * dir.z;
            float r = UnityEngine.Random.value * 0.75f + 0.25f;
            self.m_wanderDest = new Vector3(r * sx + pos.x, r * sy + pos.y, r * sz + pos.z);
            return self.CommitVerifiedDest(a_actorId, ref posC);
        }

        [Restores(WC, "SetFleeDestination")]
        public static bool SetFleeDestination(ref WildC self, int a_actorId, Vector3 a_fleeVec) {
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_actorId);
            self.m_wanderDest = a_fleeVec;
            self.m_wanderDest.y = 0f;
            Vector3 pos = WorldPos(ref posC);
            Vector3 dir = self.m_wanderDest.normalized;
            float wander = self.Source.wanderDistance;
            float sx = wander * dir.x, sy = wander * dir.y, sz = wander * dir.z;
            float r = UnityEngine.Random.value * 0.75f + 0.25f;
            self.m_wanderDest = new Vector3(r * sx + pos.x, r * sy + pos.y, r * sz + pos.z);
            return self.CommitVerifiedDest(a_actorId, ref posC);
        }

        [Restores(WC, "SetFollowDestination")]
        public static bool SetFollowDestination(ref WildC self, int a_actorId, Vector3 a_followPos) {
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_actorId);
            self.m_wanderDest = a_followPos;
            self.m_wanderDest.y = 0f;
            return self.CommitVerifiedDest(a_actorId, ref posC);
        }

        // Clips the destination against blockers (unless the module may pass through them), snaps it to the nearest empty cell and
        // hands it to the movement component.
        [Restores(WC, "CommitVerifiedDest")]
        public static bool CommitVerifiedDest(ref WildC self, int a_actorId, ref PositionModule.Component positionComponent) {
            if (!self.Source.bCanTransitThroughBlocker) {
                Vector3 pos = WorldPos(ref positionComponent);
                float dx = self.m_wanderDest.x - pos.x;
                float dz = self.m_wanderDest.z - pos.z;
                float length = dz * dz + dx * dx;
                Vector2 dir;
                if (length > 0f) {
                    length = Mathf.Sqrt(length);
                    dir = new Vector2(dx / length, dz / length);
                } else {
                    dir = Vector2.zero;
                }
                var ray = new GridRay { origin = new Vector2(pos.x, pos.z), dir = dir, length = length };
                if (SingletonManager<GridManager>.Instance.CollideCastPoint(a_actorId, LevelOf(ref positionComponent), ray, out GridRayHitInfo hit)) {
                    float t = Mathf.Min(length, 0.25f);
                    self.m_wanderDest = new Vector3(t * hit.hitNormal.x + hit.gridHitPos.x, t * 0f + 0f, t * hit.hitNormal.y + hit.gridHitPos.y);
                }
            }
            GridManager.Grid grid = positionComponent.GetGridRef();
            // Inlined LevelPosition(m_wanderDest, level).
            var target = new LevelPosition(self.m_wanderDest, LevelOf(ref positionComponent));
            if (!grid.TryGetNearestEmptyPos(target, out LevelPosition nearest, 3, true, true)) return false;
            MoveableModule.Component moveC = MoveableModule.Component.Components.Get(a_actorId);
            Vector3 current = WorldPos(ref positionComponent);
            Vector3 dest = nearest.WorldPosition;
            float ex = current.x - dest.x;
            float ez = current.z - dest.z;
            if (ez * ez + ex * ex > 0.25f) moveC.SetDestination(dest); // inlined
            else moveC.ClearMovement();
            MoveableModule.Component.Components.Commit(moveC, true);
            return true;
        }
    }
}
