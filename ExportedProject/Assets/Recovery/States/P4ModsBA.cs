using System;
using System.Collections.Generic;
using System.Text;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Actors.Permissions;
using Core.Actors.Schedules;
using Core.Level;
using Core.Managers;
using Core.Player;
using Core.Serialization;
using Core.Stats;
using UnityEngine;

namespace GGT.Recovery.States {
    // par4 / area modsB: Core.Actors.Modules.[J-Z]* leftovers (component save/network serialisation, debug strings).
    // Read from the native disassembly (objdis) of each method; string literals taken from the ISIL dump.
    public static class P4ModsBA {
        const string VDC = "Core.Actors.Modules.VehicleDockModule/Component";
        const string VMC = "Core.Actors.Modules.VehicleModule/Component";
        const string PMC = "Core.Actors.Modules.PermissionsModule/Component";
        const string SMC = "Core.Actors.Modules.ScheduleModule/Component";
        const string POSC = "Core.Actors.Modules.PositionModule/Component";
        const string LP = "Core.Actors.Modules.PositionModule/Component/LevelPosition";

        // ================================================================ VehicleDockModule.Component

        // Single call natively: AddInt(33, ref DockedActorId, 0).
        [Restores(VDC, "SerializeChild")]
        public static void VehicleDock_SerializeChild(ref VehicleDockModule.Component self, Serializer a_serializer) {
            a_serializer.AddInt(33, ref self.DockedActorId, 0);
        }

        // Empty natively (single ret).
        [Restores(VDC, "SetDefaultValues")]
        public static void VehicleDock_SetDefaultValues(ref VehicleDockModule.Component self) { }

        // ================================================================ VehicleModule.Component

        // 0x180E2B260. Save and network share the stream layout except for the three IsNetworking blocks.
        [Restores(VMC, "SerializeChild")]
        public static void Vehicle_SerializeChild(ref VehicleModule.Component self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.DriverActorId, 0);
            a_serializer.AddBool(14, ref self.IsDriving, false);
            if (Serializer.__f_m_isReading(a_serializer) && a_serializer.IsNetworking) {
                // A network read never overwrites the engine state of a vehicle the local player is driving.
                bool isEngineStarted = false;
                a_serializer.AddBool(14, ref isEngineStarted, false);
                if (!self.IsDriving || self.DriverActorId <= 0
                        || !SingletonManager<PlayerManager>.Instance.IsLocalPlayer(self.DriverActorId))
                    self.IsEngineStarted = isEngineStarted;
            } else {
                a_serializer.AddBool(14, ref self.IsEngineStarted, false);
            }
            if (a_serializer.IsNetworking) {
                a_serializer.AddFloat(14, ref self.TrickCooldownTimer, 0f);
                a_serializer.AddInt(75, ref self.TrickSalt, 0);
            }
            if (!a_serializer.IsNetworking)
                a_serializer.AddVec2(14, ref self.Movement, Vector2.zero); // approx: inlined Serializer.AddVec2 (two AddInternal<float> with ReadFloat / WriteFloat)
            a_serializer.AddBool(14, ref self.InitialPositionSet, false);
            a_serializer.AddBool(14, ref self.InitialRotationSet, false);
            a_serializer.AddVec2Int(14, ref self.NextHeading, Vector2Int.zero);
            a_serializer.AddVec2Int(14, ref self.CurrentHeading, Vector2Int.zero);
            a_serializer.AddBool(14, ref self.Accelerate, false);
            a_serializer.AddBool(14, ref self.Brake, false);
            a_serializer.AddBool(14, ref self.FreezeDriving, false);
            a_serializer.AddInt(14, ref self.GarageId, 0);
            a_serializer.AddBool(14, ref self.IsArrivingAtGarage, false);
            a_serializer.AddInt(14, ref self.ReservedById, 0);
            // Native has Serializer.AddChildDictionary<PassengerInfo> inlined (that method is still a placeholder,
            // so its one statement is written out); the default dictionary is allocated on writes too.
            a_serializer.AddDictionary<int, VehicleModule.PassengerInfo>(14, ref self.PassengersActorInfo,
                new Dictionary<int, VehicleModule.PassengerInfo>(),
                Serializer.ChildDictionarySerialize<VehicleModule.PassengerInfo>.Cached);
            if (!a_serializer.IsNetworking) {
                a_serializer.AddInt(14, ref self.SpeedBoostHandle, 0);
                a_serializer.AddFloat(14, ref self.SpeedBoostTimeRemaining, 0f);
                a_serializer.AddInt(14, ref self.SpeedBoostAccelerationHandle, 0);
                a_serializer.AddInt(14, ref self.TerrainSpeedBoostCellIndex, 0);
                a_serializer.AddInt(14, ref self.TerrainSpeedBoostHandle, 0);
            }
            a_serializer.AddBool(14, ref self.HasBeenDriven, false);
        }

        // ================================================================ PermissionsModule.Component

        // <>c.<SerializeChild>b__14_0 (0x180DF6A60; native caches the delegate in <>c.<>9__14_0).
        static readonly Serializer.ActionRefT<PermissionsDef, HashSet<int>> SerializeAssignedPermission =
            (ref PermissionsDef Key, ref HashSet<int> val, Serializer ser) => {
                ser.AddSO<PermissionsDef>(14, ref Key, null);
                ser.AddHashSet(14, ref val, Serializer.__f_m_isReading(ser) ? new HashSet<int>() : null);
            };

        // 0x180DF50C0. After a read, entries whose actor set is missing or empty are dropped.
        [Restores(PMC, "SerializeChild")]
        public static void Permissions_SerializeChild(ref PermissionsModule.Component self, Serializer a_serializer) {
            a_serializer.AddDictionary<PermissionsDef, HashSet<int>>(14, ref self.AssignedPermissions,
                Serializer.__f_m_isReading(a_serializer) ? new Dictionary<PermissionsDef, HashSet<int>>() : null,
                SerializeAssignedPermission);
            if (!Serializer.__f_m_isReading(a_serializer) || self.AssignedPermissions == null) return;
            using (ThreadSafeListPool<PermissionsDef>.Get(out List<PermissionsDef> toRemove)) {
                foreach (KeyValuePair<PermissionsDef, HashSet<int>> entry in self.AssignedPermissions) {
                    if (entry.Value == null || entry.Value.Count == 0) toRemove.Add(entry.Key);
                }
                foreach (PermissionsDef def in toRemove) self.AssignedPermissions.Remove(def);
            }
        }

        // 0x180DF6400 (inspector / debug overlay text).
        [Restores(PMC, "GetDebugInfo")]
        public static void Permissions_GetDebugInfo(ref PermissionsModule.Component self, ref StringBuilder a_builder) {
            if (self.Source.Permissions.Length != 0) {
                a_builder.AppendLine("<b>Default Permissions</b>");
                PermissionsDef[] defaults = self.Source.Permissions;
                for (int i = 0; i < defaults.Length; i++) {
                    PermissionsDef def = defaults[i];
                    a_builder.Append("► ").AppendLine(def.name);
                }
            }
            if (self.AssignedPermissions != null && self.AssignedPermissions.Count > 0) {
                a_builder.AppendLine("<b>Assigned Permissions</b>");
                foreach (KeyValuePair<PermissionsDef, HashSet<int>> entry in self.AssignedPermissions) {
                    a_builder.Append("► ").Append(entry.Key.name).Append(" (").AppendJoin(", ", entry.Value).AppendLine(")");
                }
            }
        }

        // ================================================================ ScheduleModule.Component

        // 0x180E0FF10.
        [Restores(SMC, "SerializeChild")]
        public static void Schedule_SerializeChild(ref ScheduleModule.Component self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Disabled, false);
            a_serializer.AddInt(14, ref self.ActiveLogicId, -1);
            a_serializer.AddChildList<StatValueCollection.ApplyValue>(14, ref self.OnCompleteStats,
                Serializer.__f_m_isReading(a_serializer) ? new List<StatValueCollection.ApplyValue>() : null); // approx: inlined Serializer.AddChildList<T>(int, ref List<T>, List<T>)
            a_serializer.AddChildSerialize<ActorSchedule.GoalMatch>(14, ref self.ActiveGoalMatch); // approx: inlined SerializationExtensions.AddChildSerialize<T>(Serializer, int, ref T)
            a_serializer.AddChildSerialize<SerializedAction>(14, ref self.LastActiveAction);
            a_serializer.AddInt(14, ref self.OnCompleteId, 0);
            a_serializer.AddChildList<ScheduleModule.Component.HistoryInfo>(14, ref self.TaskHistory,
                Serializer.__f_m_isReading(a_serializer) ? new List<ScheduleModule.Component.HistoryInfo>() : null); // approx: inlined Serializer.AddChildList<T>(int, ref List<T>, List<T>)
        }

        // 0x180E10C40 (static): "StatA,StatB," - every stat name followed by a comma.
        [Restores(SMC, "Print")]
        public static string Schedule_Print(List<StatValueCollection.ApplyValue> a_onCompleteStats) {
            string text = "";
            foreach (StatValueCollection.ApplyValue value in a_onCompleteStats)
                text = text + value.Stat.name + ",";
            return text;
        }

        // ================================================================ PositionModule.Component (+ LevelPosition)

        // 0x180E03FA0. Level and the world position getter (LevelPosition.get_WorldPosition) are inlined field reads.
        [Restores(POSC, "ToString")]
        public static string Position_ToString(ref PositionModule.Component self) {
            ref PositionModule.Component.LevelPosition lp = ref PositionModule.Component.__f_m_levelPosition(ref self);
            LevelData.Level level = PositionModule.Component.LevelPosition.__f_m_level(ref lp);
            Vector3 world = PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref lp) == 0
                ? PositionModule.Component.LevelPosition.__bf_RawWorldPosition(ref lp)
                : PositionModule.Component.LevelPosition.__bf_RotatedWorldPosition(ref lp);
            return string.Format("PositionComponent [Level: {0}, World:{1}]", level, world);
        }

        // 0x180E088C0.
        [Restores(LP, "ToString")]
        public static string LevelPosition_ToString(ref PositionModule.Component.LevelPosition self) {
            LevelData.Level level = PositionModule.Component.LevelPosition.__f_m_level(ref self);
            Vector3 world = PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref self) == 0
                ? PositionModule.Component.LevelPosition.__bf_RawWorldPosition(ref self)
                : PositionModule.Component.LevelPosition.__bf_RotatedWorldPosition(ref self);
            return string.Format("[{0}] {1} (Pos:{2} Local:{3})", level, world,
                PositionModule.Component.LevelPosition.__f_m_position(ref self),
                PositionModule.Component.LevelPosition.__f_m_localOffsets(ref self));
        }
    }
}
