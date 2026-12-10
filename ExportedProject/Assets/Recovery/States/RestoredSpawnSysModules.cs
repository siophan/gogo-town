using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Spawning;
using Core.Calendar;
using Core.Common;
using Core.Grids;
using Core.Serialization;
using Core.Spawning;
using Core.Tools.Extensions;
using Core.Utils;
using UnityEngine;
using HubC = Core.Actors.Modules.Spawning.SpawnHubModule.Component;
using SpawnerC = Core.Actors.Modules.Spawning.SpawnerModule.Component;
using TargetC = Core.Spawning.SpawnableTargetModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States
{
    // SpawnerModule.Component (isil-annotated/SpawnerModule_NestedType_Component.txt, 0x180e3dc70..0x180e3e310),
    // SpawnableTargetModule (+Component, +_LevelInitData) and ActorPosition (0x180d17e40).
    // SpawnerModule.Component layout: ActorId +0, Source +8, SpawnHubId +0x10, Progress +0x14 (TimeCounter), State +0x24.
    // ActorPosition layout: m_cellOffset +0 (Vector2Int), m_localOffset +8, m_heading +0x10.
    public static class RestoredSpawnSysModules
    {
        const string SP = "Core.Actors.Modules.Spawning.SpawnerModule/Component";
        const string ST = "Core.Spawning.SpawnableTargetModule";
        const string STC = "Core.Spawning.SpawnableTargetModule/Component";
        const string STL = "Core.Spawning.SpawnableTargetModule/_LevelInitData";
        const string AP = "Core.Actors.ActorPosition";

        // ---------------------------------------------------------------- SpawnerModule.Component

        [Restores(SP, "SerializeChild")]
        public static void Spawner_SerializeChild(ref SpawnerC self, Serializer a_serializer)
        {
            a_serializer.AddInt(14, ref self.SpawnHubId, 0);
            a_serializer.AddChildSerialize(14, ref self.Progress);
            a_serializer.AddEnum(14, ref self.State, SpawnerC.EState.Idle); // inlined natively
        }

        [Restores(SP, "SetDefaultValues")]
        public static void Spawner_SetDefaultValues(ref SpawnerC self) { }

        // Starts the In stage (InTime_Minutes) for the given hub and shows the spawner.
        [Restores(SP, "SpawnIn")]
        public static void Spawner_SpawnIn(ref SpawnerC self, int a_spawnHubId)
        {
            TimeCounter progress = default;
            progress.SetTimeRemaining(self.Source.InTime_Minutes);
            self.SpawnHubId = a_spawnHubId;
            self.State = SpawnerC.EState.In;
            self.Progress = progress;
            VisualModule.Component.ShowHide(self.ActorId, true, true);
        }

        // Starts the Out stage (OutTime_Minutes).
        [Restores(SP, "SpawnOut")]
        public static void Spawner_SpawnOut(ref SpawnerC self)
        {
            TimeCounter progress = default;
            progress.SetTimeRemaining(self.Source.OutTime_Minutes);
            self.State = SpawnerC.EState.Out;
            self.Progress = progress;
        }

        // In -> Spawn (docked); Out -> Idle and hidden.
        [Restores(SP, "StageComplete")]
        public static void Spawner_StageComplete(ref SpawnerC self)
        {
            switch (self.State)
            {
                case SpawnerC.EState.In:
                    self.State = SpawnerC.EState.Spawn;
                    return;
                case SpawnerC.EState.Spawn:
                    return;
                case SpawnerC.EState.Out:
                    self.State = SpawnerC.EState.Idle;
                    VisualModule.Component.ShowHide(self.ActorId, false, true);
                    return;
                default:
                    throw new System.ArgumentOutOfRangeException();
            }
        }

        // Places the spawner at its hub's dock position, DockHeight above it.
        [Restores(SP, "SnapToDock")]
        public static void Spawner_SnapToDock(ref SpawnerC self)
        {
            if (!HubC.Components.TryGet(self.SpawnHubId, out HubC hub)) return;
            PositionModule.Component posC = PositionModule.Component.Components.Get(self.SpawnHubId);
            hub.Source.LocalDockPosition.GetPositionAndHeading(self.SpawnHubId, out Vector3 offset, out Quaternion _);
            ref LevelPosition lp = ref PositionModule.Component.__f_m_levelPosition(ref posC);
            // inlined LevelPosition.WorldPosition and LevelPosition(Vector3, Level)
            Vector3 world = LevelPosition.__f_m_localOffsetRotation(ref lp) == 0
                ? LevelPosition.__bf_RawWorldPosition(ref lp)
                : LevelPosition.__bf_RotatedWorldPosition(ref lp);
            Vector3 dock = world + offset + Vector3.up * hub.Source.DockHeight;
            LevelPosition dockPos = new LevelPosition(dock, LevelPosition.__f_m_level(ref lp));
            PositionModule.Component.SetPosition(self.ActorId, dockPos, true, false, false);
        }

        // ---------------------------------------------------------------- SpawnableTargetModule

        // True when any actor with a SpawnableTargetModule accepts the spawnable.
        [Restores(ST, "HasSpawnableTargets")]
        public static bool HasSpawnableTargets(ScriptableObjectWithGUID a_spawnable)
        {
            if (!(a_spawnable is ISpawnable spawnable)) return false;
            using (ThreadSafeListPool<int>.Get(out List<int> actors))
            {
                TargetC.Components.GetActors(actors);
                foreach (int actorId in actors)
                {
                    TargetC targetC = TargetC.Components.Get(actorId);
                    if (targetC.CanSpawn(spawnable)) return true;
                }
            }
            return false;
        }

        [Restores(ST, "TryGetSpawnableTargets")]
        public static bool TryGetSpawnableTargets(ScriptableObjectWithGUID a_spawnable, ref List<int> a_targets)
        {
            if (!(a_spawnable is ISpawnable spawnable)) return false;
            using (ThreadSafeListPool<int>.Get(out List<int> actors))
            {
                TargetC.Components.GetActors(actors);
                foreach (int actorId in actors)
                {
                    TargetC targetC = TargetC.Components.Get(actorId);
                    if (targetC.CanSpawn(spawnable)) a_targets.Add(actorId);
                }
            }
            return a_targets.Count > 0;
        }

        // A random accepting target, -1 when there is none.
        [Restores(ST, "TryGetSpawnableTarget")]
        public static bool TryGetSpawnableTarget(ScriptableObjectWithGUID a_spawnable, out int a_target)
        {
            a_target = -1;
            using (ThreadSafeListPool<int>.Get(out List<int> targets))
            {
                if (!SpawnableTargetModule.TryGetSpawnableTargets(a_spawnable, ref targets)) return false;
                Rando rng = Rando.transitory;
                // inlined Rando.TryGetRandomElement
                if (targets == null || targets.Count == 0) return false;
                a_target = targets[rng.Next(0, targets.Count)];
                return true;
            }
        }

        [Restores(STC, "Serialize")]
        public static void Target_Serialize(ref TargetC self, Serializer a_serializer) { }

        [Restores(STC, "SerializeChild")]
        public static void Target_SerializeChild(ref TargetC self, Serializer a_serializer) { }

        [Restores(STC, "SetDefaultValues")]
        public static void Target_SetDefaultValues(ref TargetC self) { }

        // Native copies a_default into the result (no command is read).
        [Restores(STC, "GetValue")]
        public static T Target_GetValue<T>(ref TargetC self, string a_command, T a_default) => a_default;

        // The level-set Values win; without them the module's DefaultTargets decide.
        [Restores(STC, "CanSpawn")]
        public static bool Target_CanSpawn(ref TargetC self, ISpawnable a_spawnable)
        {
            if (self.Values != null && self.Values.Count > 0)
            {
                foreach (ISpawnable value in self.Values)
                {
                    if (value == a_spawnable) return true;
                }
                return false;
            }
            ScriptableObjectWithGUID[] defaults = self.Source.DefaultTargets;
            if (defaults == null || defaults.Length == 0) return false;
            for (int i = 0; i < defaults.Length; i++)
            {
                ISpawnable candidate = defaults[i] as ISpawnable;
                if (candidate != null && candidate == a_spawnable) return true;
            }
            return false;
        }

        [Restores(STL, ".ctor")]
        public static void LevelInit_Ctor(SpawnableTargetModule._LevelInitData self) { }

        [Restores(STL, "Apply")]
        public static void LevelInit_Apply(SpawnableTargetModule._LevelInitData self, int a_targetId)
        {
            if (self.DefaultTargets == null) return;
            TargetC targetC = TargetC.Components.Get(a_targetId);
            targetC.Values = new List<ISpawnable>();
            ScriptableObjectWithGUID[] targets = self.DefaultTargets;
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] is ISpawnable spawnable) targetC.Values.Add(spawnable);
            }
            TargetC.Components.Commit(targetC, true);
        }

        // ---------------------------------------------------------------- ActorPosition

        [Restores(AP, "get_LocalOffset")]
        public static Vector2 Pos_get_LocalOffset(ref ActorPosition self) => ActorPosition.__f_m_localOffset(ref self);

        [Restores(AP, "get_Heading")]
        public static Vector2 Pos_get_Heading(ref ActorPosition self) => ActorPosition.__f_m_heading(ref self);

        [Restores(AP, "GetValues")]
        public static void Pos_GetValues(ref ActorPosition self, out Vector2Int a_cellOffset, out Vector2 a_localOffset, out Vector2 a_heading)
        {
            a_cellOffset = ActorPosition.__f_m_cellOffset(ref self);
            a_localOffset = ActorPosition.__f_m_localOffset(ref self);
            a_heading = ActorPosition.__f_m_heading(ref self);
        }

        [Restores(AP, "SetCellOffset")]
        public static void Pos_SetCellOffset(ref ActorPosition self, Vector2Int a_cellOffset) => ActorPosition.__f_m_cellOffset(ref self) = a_cellOffset;

        [Restores(AP, "SetLocalOffset")]
        public static void Pos_SetLocalOffset(ref ActorPosition self, Vector2 a_localOffset) => ActorPosition.__f_m_localOffset(ref self) = a_localOffset;

        [Restores(AP, "SetHeading")]
        public static void Pos_SetHeading(ref ActorPosition self, Vector2 a_heading) => ActorPosition.__f_m_heading(ref self) = a_heading;

        // Actor-local offset (cell + local, rotated about the cell centre by the actor's footprint rotation) and the
        // heading as a look rotation, turned by the same footprint rotation.
        [Restores(AP, "GetPositionAndHeading")]
        public static void Pos_GetPositionAndHeading(ref ActorPosition self, int a_actorId, out Vector3 a_position, out Quaternion a_heading)
        {
            Vector2Int cell = ActorPosition.__f_m_cellOffset(ref self);
            Vector2 local = ActorPosition.__f_m_localOffset(ref self);
            Vector2 offset = new Vector2(cell.x + local.x, cell.y + local.y);
            if (FootprintModule.Component.Components.TryGet(a_actorId, out FootprintModule.Component footprintC)
                && footprintC.LocalRotation != 0)
            {
                Vector2 rotated = offset.RotateAroundPoint(GridCell.s_cellAABBHalfExtentV2, footprintC.LocalRotation);
                a_position = new Vector3(rotated.x, 0f, rotated.y);
                Vector2 h = ActorPosition.__f_m_heading(ref self);
                Quaternion look = Quaternion.LookRotation(new Vector3(h.x, 0f, h.y), Vector3.up);
                Quaternion turn = Quaternion.Euler(0f, footprintC.LocalRotation, 0f);
                a_heading = look * turn;
                return;
            }
            a_position = new Vector3(offset.x, 0f, offset.y);
            Vector2 heading = ActorPosition.__f_m_heading(ref self);
            a_heading = Quaternion.LookRotation(new Vector3(heading.x, 0f, heading.y), Vector3.up);
        }
    }
}
