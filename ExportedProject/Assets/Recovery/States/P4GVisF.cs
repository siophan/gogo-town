using System;
using System.Collections.Generic;
using Core;
using Core.Actors;
using Core.Actors.Modules;
using Core.Level;
using Core.Managers;
using Core.Networking;
using Core.Sim;
using Core.Utils;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using MoveC = Core.Actors.Modules.MoveableModule.Component;
using PosC = Core.Actors.Modules.PositionModule.Component;
using RotC = Core.Actors.Modules.RotationModule.Component;

namespace GGT.Recovery.States {
    // Interpolator: network snapshot interpolation. Per actor it keeps timed lists of positions, rotations and
    // velocities (remote time), and every update samples them at "render time" (local time - start - 0.2 s delay) and
    // writes the result into the Position / Rotation / Moveable components.
    // Translated from the native disassembly (objdis); the four generic methods come from their shared instantiations.
    public static class P4GVisF {
        const string T = "Interpolator";

        // LevelPosition.WorldPosition (inlined in native)
        static Vector3 WorldPos(ref LevelPosition a_lp) {
            return LevelPosition.__f_m_localOffsetRotation(ref a_lp) == 0
                ? LevelPosition.__bf_RawWorldPosition(ref a_lp)
                : LevelPosition.__bf_RotatedWorldPosition(ref a_lp);
        }

        static LevelData.Level LevelOf(ref LevelPosition a_lp) => LevelPosition.__f_m_level(ref a_lp);

        [Restores(T, ".cctor")]
        public static void Cctor() {
            Interpolator.__f_s_interpDelay() = 0.2f;
        }

        [Restores(T, ".ctor")]
        public static void Ctor(Interpolator self) {
            Interpolator.__f_m_positions(self) = new Dictionary<int, List<Interpolator.InterpInfo<LevelPosition>>>();
            Interpolator.__f_m_rotations(self) = new Dictionary<int, List<Interpolator.InterpInfo<Quaternion>>>();
            Interpolator.__f_m_velocities(self) = new Dictionary<int, List<Interpolator.InterpInfo<Vector3>>>();
            Interpolator.__f_m_invalidLevelWarned(self) = new HashSet<int>();
        }

        [Restores(T, "get_InterpDelay")]
        public static float get_InterpDelay() {
            return Interpolator.__f_s_interpDelay();
        }

        [Restores(T, "Clear")]
        public static void Clear(Interpolator self) {
            Interpolator.__f_m_positions(self).Clear();
            Interpolator.__f_m_rotations(self).Clear();
            Interpolator.__f_m_velocities(self).Clear();
            Interpolator.__f_m_invalidLevelWarned(self).Clear();
        }

        // Native inlines BaseExtensions.ShallowClone.
        [Restores(T, "CopyInterp")]
        public static void CopyInterp(Interpolator self, int a_actorIdFrom, int a_actorIdTo) {
            if (Interpolator.__f_m_positions(self).TryGetValue(a_actorIdFrom, out List<Interpolator.InterpInfo<LevelPosition>> positions))
                Interpolator.__f_m_positions(self)[a_actorIdTo] = positions.ShallowClone();
            if (Interpolator.__f_m_rotations(self).TryGetValue(a_actorIdFrom, out List<Interpolator.InterpInfo<Quaternion>> rotations))
                Interpolator.__f_m_rotations(self)[a_actorIdTo] = rotations.ShallowClone();
            if (Interpolator.__f_m_velocities(self).TryGetValue(a_actorIdFrom, out List<Interpolator.InterpInfo<Vector3>> velocities))
                Interpolator.__f_m_velocities(self)[a_actorIdTo] = velocities.ShallowClone();
        }

        [Restores(T, "ClearRotation")]
        public static void ClearRotation(Interpolator self, int a_actorId) {
            if (Interpolator.__f_m_rotations(self).TryGetValue(a_actorId, out List<Interpolator.InterpInfo<Quaternion>> rotations)) rotations.Clear();
        }

        [Restores(T, "ClearVelocity")]
        public static void ClearVelocity(Interpolator self, int a_actorId) {
            if (Interpolator.__f_m_velocities(self).TryGetValue(a_actorId, out List<Interpolator.InterpInfo<Vector3>> velocities)) velocities.Clear();
        }

        [Restores(T, "Clear")]
        public static void ClearActor(Interpolator self, int a_actorId) {
            if (Interpolator.__f_m_positions(self).TryGetValue(a_actorId, out List<Interpolator.InterpInfo<LevelPosition>> positions)) positions.Clear();
            if (Interpolator.__f_m_rotations(self).TryGetValue(a_actorId, out List<Interpolator.InterpInfo<Quaternion>> rotations)) rotations.Clear();
            if (Interpolator.__f_m_velocities(self).TryGetValue(a_actorId, out List<Interpolator.InterpInfo<Vector3>> velocities)) velocities.Clear();
        }

        // Finds the pair of snapshots around a_renderTime and returns the blend factor between them; snapshots that
        // are entirely in the past are dropped on the way. Returns -1 (indexes -1) when no pair brackets the time.
        [Restores(T, "UpdateInterpolation")]
        public static float UpdateInterpolation<TValue>(Interpolator self, float a_renderTime, List<Interpolator.InterpInfo<TValue>> a_interps, out int a_fromIndex, out int a_toIndex) {
            for (int i = 0; i < a_interps.Count - 1; i++) {
                Interpolator.InterpInfo<TValue> from = a_interps[i];
                Interpolator.InterpInfo<TValue> to = a_interps[i + 1];
                if (a_renderTime >= from.Time) {
                    if (to.Time >= a_renderTime) {
                        a_fromIndex = i;
                        a_toIndex = i + 1;
                        return Mathf.InverseLerp(from.Time, to.Time, a_renderTime);
                    }
                    if (a_interps.Count > 1) {
                        a_interps.RemoveAt(i);
                        i--;
                    }
                }
            }
            a_fromIndex = -1;
            a_toIndex = -1;
            return -1f;
        }

        [Restores(T, "GetRenderTime")]
        public static float GetRenderTime(Interpolator self) {
            return SimThreadSafeVars.UnscaledTime - self.StartingLocalTime - Interpolator.__f_s_interpDelay();
        }

        // Native inlines the LevelPosition(Vector3, Level) constructor.
        [Restores(T, "GetSnapshot")]
        public static (LevelPosition, Quaternion) GetSnapshot(int a_actorId) {
            PosC posC = PosC.Components.Get(a_actorId);
            if (NetworkState.IsOnlineCoopHost) {
                Interpolator interpolator = SingletonManager<ServerManager>.Instance.m_interpolator;
                Vector3 position = interpolator.GetLatestSnapshotPosition(a_actorId);
                LevelPosition levelPosition = new LevelPosition(position, LevelOf(ref PosC.__f_m_levelPosition(ref posC)));
                return (levelPosition, interpolator.GetLatestSnapshotRotation(a_actorId));
            }
            RotC rotC = RotC.Components.Get(a_actorId);
            return (PosC.__f_m_levelPosition(ref posC), rotC.Rotation);
        }

        [Restores(T, "GetLatestSnapshotRotation")]
        public static Quaternion GetLatestSnapshotRotation(Interpolator self, int a_actorId) {
            float renderTime = self.GetRenderTime();
            if (!RotC.Components.TryGet(a_actorId, out RotC rotC)) return Quaternion.identity;
            if (Interpolator.__f_m_rotations(self).TryGetValue(a_actorId, out List<Interpolator.InterpInfo<Quaternion>> rotations) && rotations.Count > 0) {
                Interpolator.InterpInfo<Quaternion> last = rotations[rotations.Count - 1];
                if (last.Time >= renderTime) return last.Value;
            }
            return rotC.Rotation;
        }

        [Restores(T, "GetLatestSnapshotPositionLevel")]
        public static bool GetLatestSnapshotPositionLevel(Interpolator self, int a_actorId, out LevelPosition a_pos) {
            float renderTime = self.GetRenderTime();
            if (Interpolator.__f_m_positions(self).TryGetValue(a_actorId, out List<Interpolator.InterpInfo<LevelPosition>> positions) && positions.Count > 0) {
                Interpolator.InterpInfo<LevelPosition> last = positions[positions.Count - 1];
                if (last.Time >= renderTime) {
                    a_pos = last.Value;
                    return true;
                }
            }
            a_pos = default;
            return false;
        }

        [Restores(T, "GetLatestSnapshotPosition")]
        public static Vector3 GetLatestSnapshotPosition(Interpolator self, int a_actorId) {
            float renderTime = self.GetRenderTime();
            if (!PosC.Components.TryGet(a_actorId, out PosC posC)) return Vector3.zero;
            if (Interpolator.__f_m_positions(self).TryGetValue(a_actorId, out List<Interpolator.InterpInfo<LevelPosition>> positions) && positions.Count > 0) {
                Interpolator.InterpInfo<LevelPosition> last = positions[positions.Count - 1];
                if (last.Time >= renderTime) return WorldPos(ref last.Value);
            }
            return WorldPos(ref PosC.__f_m_levelPosition(ref posC));
        }

        // Native inlines UpdateInterpolation, LevelPosition.WorldPosition, Vector3.Lerp and the LevelPosition constructor.
        [Restores(T, "UpdatePosition")]
        public static void UpdatePosition(Interpolator self, int a_actorId, float a_renderTime, List<Interpolator.InterpInfo<LevelPosition>> a_positions) {
            float t = self.UpdateInterpolation<LevelPosition>(a_renderTime, a_positions, out int fromIndex, out int toIndex);
            Vector3 position;
            LevelData.Level level;
            if (t >= 0f) {
                Interpolator.InterpInfo<LevelPosition> from = a_positions[fromIndex];
                Interpolator.InterpInfo<LevelPosition> to = a_positions[toIndex];
                level = LevelOf(ref to.Value);
                if (level.LevelIndex <= 0) return;
                if (LevelOf(ref from.Value).LevelIndex == level.LevelIndex) position = Vector3.Lerp(WorldPos(ref from.Value), WorldPos(ref to.Value), t);
                else position = WorldPos(ref to.Value);
            }
            else {
                if (a_positions.Count <= 0) return;
                Interpolator.InterpInfo<LevelPosition> last = a_positions[a_positions.Count - 1];
                level = LevelOf(ref last.Value);
                if (level.LevelIndex <= 0) return;
                position = WorldPos(ref last.Value);
            }
            PosC.SetPosition(a_actorId, new LevelPosition(position, level), true, false, false);
        }

        // Rotation part of Update / Update(int) (inlined in native; Update() tests the component with Has, Update(int)
        // with TryGet).
        static void UpdateRotation(Interpolator self, int a_actorId, float a_renderTime, List<Interpolator.InterpInfo<Quaternion>> a_rotations, bool a_useHas) {
            float t = self.UpdateInterpolation<Quaternion>(a_renderTime, a_rotations, out int fromIndex, out int toIndex);
            if (t >= 0f) {
                if (a_useHas) {
                    if (!RotC.Components.Has(a_actorId)) return;
                }
                else if (!RotC.Components.TryGet(a_actorId, out RotC rotC)) return;
                RotC.SetRotation(a_actorId, Quaternion.Slerp(a_rotations[fromIndex].Value, a_rotations[toIndex].Value, t));
            }
            else if (a_rotations.Count > 0) {
                RotC.SetRotation(a_actorId, a_rotations[a_rotations.Count - 1].Value);
            }
        }

        // Velocity part of Update / Update(int) (inlined in native).
        static void UpdateVelocity(Interpolator self, int a_actorId, float a_renderTime, List<Interpolator.InterpInfo<Vector3>> a_velocities) {
            float t = self.UpdateInterpolation<Vector3>(a_renderTime, a_velocities, out int fromIndex, out int toIndex);
            if (!MoveC.Components.TryGet(a_actorId, out MoveC moveC)) return;
            Vector3 velocity;
            if (t >= 0f) velocity = Vector3.Lerp(a_velocities[fromIndex].Value, a_velocities[toIndex].Value, t);
            else {
                if (a_velocities.Count <= 0) return;
                velocity = a_velocities[a_velocities.Count - 1].Value;
            }
            if (velocity == moveC.Velocity) return;
            moveC.Velocity = velocity;
            moveC.Commit(true);
        }

        // Native inlines UpdatePosition and the rotation / velocity parts.
        [Restores(T, "Update")]
        public static void UpdateActor(Interpolator self, int a_actorId) {
            float renderTime = self.GetRenderTime();
            if (Interpolator.__f_m_positions(self).TryGetValue(a_actorId, out List<Interpolator.InterpInfo<LevelPosition>> positions))
                self.UpdatePosition(a_actorId, renderTime, positions);
            if (Interpolator.__f_m_rotations(self).TryGetValue(a_actorId, out List<Interpolator.InterpInfo<Quaternion>> rotations))
                UpdateRotation(self, a_actorId, renderTime, rotations, false);
            if (Interpolator.__f_m_velocities(self).TryGetValue(a_actorId, out List<Interpolator.InterpInfo<Vector3>> velocities))
                UpdateVelocity(self, a_actorId, renderTime, velocities);
        }

        [Restores(T, "Update")]
        public static void Update(Interpolator self) {
            float renderTime = self.GetRenderTime();
            foreach (KeyValuePair<int, List<Interpolator.InterpInfo<LevelPosition>>> pair in Interpolator.__f_m_positions(self))
                self.UpdatePosition(pair.Key, renderTime, pair.Value);
            foreach (KeyValuePair<int, List<Interpolator.InterpInfo<Quaternion>>> pair in Interpolator.__f_m_rotations(self))
                UpdateRotation(self, pair.Key, renderTime, pair.Value, true);
            foreach (KeyValuePair<int, List<Interpolator.InterpInfo<Vector3>>> pair in Interpolator.__f_m_velocities(self))
                UpdateVelocity(self, pair.Key, renderTime, pair.Value);
        }

        [Restores(T, "RemoveOldInterps")]
        public static void RemoveOldInterps<TValue>(Interpolator self, float a_renderTime, Dictionary<int, List<Interpolator.InterpInfo<TValue>>> a_interps) {
            foreach (List<Interpolator.InterpInfo<TValue>> list in a_interps.Values) {
                for (int i = 1; i < list.Count; i++) {
                    if (a_renderTime >= list[i].Time) {
                        i--;
                        list.RemoveAt(i);
                    }
                }
            }
        }

        [Restores(T, "SetInterpTarget")]
        public static void SetInterpTarget<TValue>(Interpolator self, int a_actorId, Dictionary<int, List<Interpolator.InterpInfo<TValue>>> m_positions, TValue a_value, float a_offset) {
            if (!m_positions.TryGetValue(a_actorId, out List<Interpolator.InterpInfo<TValue>> list)) {
                list = new List<Interpolator.InterpInfo<TValue>>();
                m_positions[a_actorId] = list;
            }
            float time = self.RemoteTime - self.StartingRemoteTime + a_offset;
            if (list.Count > 0 && list[list.Count - 1].Time >= time) return;
            list.Add(new Interpolator.InterpInfo<TValue> { Time = time, Value = a_value });
        }

        [Restores(T, "SetInterpTargetAtTime")]
        public static void SetInterpTargetAtTime<TValue>(Interpolator self, int a_actorId, Dictionary<int, List<Interpolator.InterpInfo<TValue>>> m_list, TValue a_value, float a_time) {
            if (!m_list.TryGetValue(a_actorId, out List<Interpolator.InterpInfo<TValue>> list)) {
                list = new List<Interpolator.InterpInfo<TValue>>();
                m_list[a_actorId] = list;
            }
            list.Add(new Interpolator.InterpInfo<TValue> { Time = a_time, Value = a_value });
        }

        // Native inlines SetInterpTargetAtTime. An actor without snapshots first gets its current component value at
        // render time, so the interpolation starts from where it is now.
        [Restores(T, "SetInterpPositionTarget")]
        public static void SetInterpPositionTarget(Interpolator self, int a_actorId, LevelPosition a_value, float a_offset) {
            if (LevelOf(ref a_value).LevelIndex <= 0) {
                Interpolator.__f_m_invalidLevelWarned(self).Add(a_actorId);
                return;
            }
            if (!(Interpolator.__f_m_positions(self).TryGetValue(a_actorId, out List<Interpolator.InterpInfo<LevelPosition>> positions) && positions.Count != 0)) {
                if (PosC.Components.TryGet(a_actorId, out PosC posC))
                    self.SetInterpTargetAtTime<LevelPosition>(a_actorId, Interpolator.__f_m_positions(self), PosC.__f_m_levelPosition(ref posC), self.GetRenderTime());
            }
            self.SetInterpTarget<LevelPosition>(a_actorId, Interpolator.__f_m_positions(self), a_value, a_offset);
        }

        [Restores(T, "SetInterpRotationTarget")]
        public static void SetInterpRotationTarget(Interpolator self, int a_actorId, Quaternion a_value, float a_offset) {
            if (!(Interpolator.__f_m_rotations(self).TryGetValue(a_actorId, out List<Interpolator.InterpInfo<Quaternion>> rotations) && rotations.Count != 0)) {
                if (RotC.Components.TryGet(a_actorId, out RotC rotC))
                    self.SetInterpTargetAtTime<Quaternion>(a_actorId, Interpolator.__f_m_rotations(self), rotC.WorldRotation, self.GetRenderTime());
            }
            self.SetInterpTarget<Quaternion>(a_actorId, Interpolator.__f_m_rotations(self), a_value, a_offset);
        }

        [Restores(T, "SetInterpVelocityTarget")]
        public static void SetInterpVelocityTarget(Interpolator self, int a_actorId, Vector3 a_value, float a_offset) {
            if (!(Interpolator.__f_m_velocities(self).TryGetValue(a_actorId, out List<Interpolator.InterpInfo<Vector3>> velocities) && velocities.Count != 0)) {
                if (MoveC.Components.TryGet(a_actorId, out MoveC moveC))
                    self.SetInterpTargetAtTime<Vector3>(a_actorId, Interpolator.__f_m_velocities(self), moveC.Velocity, self.GetRenderTime());
            }
            self.SetInterpTarget<Vector3>(a_actorId, Interpolator.__f_m_velocities(self), a_value, a_offset);
        }
    }
}
