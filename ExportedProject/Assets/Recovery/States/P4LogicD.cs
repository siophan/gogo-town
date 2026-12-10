using System;
using Core.Actors;
using Core.Actors.Actions.Positions;
using Core.Actors.Modules;
using Core.Actors.Modules.FluxOperations;
using Core.Common;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using UnityEngine;
using D_PosC = Core.Actors.Modules.PositionModule.Component;
using D_LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using D_RotC = Core.Actors.Modules.RotationModule.Component;
using D_MoveC = Core.Actors.Modules.MoveableModule.Component;
using D_FootC = Core.Actors.Modules.FootprintModule.Component;
using D_ActionsC = Core.Actors.Modules.ActionsModule.Component;

namespace GGT.Recovery.States {
    // Pass 4, area "logic": LogicElement_Sit.Execute / OnStand (seat placement, flux and rotation), read from the
    // Ghidra pseudocode of the LogicComponent instantiations. 0x180570EA0 = cosf, 0x1805749A0 = sinf,
    // 0x184807DA8 = Deg2Rad, 0x180012130 = SingletonManager<ServerManager>.Instance.
    public static class P4LogicD {
        const string SIT = "Core.GameLogic.Logic.Elements.LogicElement_Sit";

        // inlined LevelPosition.WorldPosition
        static Vector3 World(ref D_LevelPosition a_pos) =>
            D_LevelPosition.__f_m_localOffsetRotation(ref a_pos) == 0
                ? D_LevelPosition.__bf_RawWorldPosition(ref a_pos)
                : D_LevelPosition.__bf_RotatedWorldPosition(ref a_pos);

        // Enter: the agent is moved onto the owner's active action position (plus the optional relative offset,
        // turned with the owner's footprint rotation), rotated and stopped. Leave: OnStand.
        [Restores(SIT, "Execute")]
        public static bool Sit_Execute<T>(LogicElement_Sit self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            D_ActionsC actionsC = D_ActionsC.Components.Get(a_owner.Owner);
            actionsC.Map.TryGetActivePosition(a_owner.SourceGUID, a_owner.Agent, out ActivePosition activePos);
            if (!LogicElement_Sit.__f_m_enter(self)) {
                self.OnStand(a_owner);
                a_success = true;
                return true;
            }
            if (LogicElement_Sit.__f_m_attachTransform(self) && LogicElement_Sit.__f_m_attachTransformTag(self))
                Actor.SetVisualTransformAttach(a_owner.Agent, a_owner.Owner, LogicElement_Sit.__f_m_attachTransformTag(self));
            D_LevelPosition seatPos = actionsC.GetLevelPosition(activePos.ID);
            Quaternion rotation = actionsC.GetRotation(activePos.ID, out Vector3 _);
            // inlined OverrideValue<Vector3>.GetOrElse(Vector3.zero)
            OverrideValue<Vector3> relativeOverride = LogicElement_Sit.__f_m_overrideRelativeFinalPosition(self);
            Vector3 relative = relativeOverride.Override ? OverrideValue<Vector3>.__f_m_value(ref relativeOverride) : Vector3.zero;
            if (D_FootC.Components.TryGet(a_owner.Owner, out D_FootC footC) && footC.LocalRotation != 0) {
                float angle = (float)(-footC.LocalRotation) * Mathf.Deg2Rad;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                relative = new Vector3(cos * relative.x - sin * relative.z, 0f, sin * relative.x + cos * relative.z);
            }
            // inlined LevelPosition.Set(Vector3)
            Vector3 seatWorld = World(ref seatPos) + relative;
            D_LevelPosition.__f_m_position(ref seatPos) = seatWorld;
            D_LevelPosition.__bf_RawWorldPosition(ref seatPos) = D_LevelPosition.__f_m_localOffsets(ref seatPos) + seatWorld;
            D_LevelPosition.__bf_RotatedWorldPosition(ref seatPos) = seatPos.GetRotatedWorldPosition();
            LogicElement_Sit.RotationType rotationType = LogicElement_Sit.__f_m_rotationType(self);
            if (rotationType == LogicElement_Sit.RotationType.Override_WorldAbsolute)
                rotation = Quaternion.Euler(LogicElement_Sit.__f_m_eulerRotation(self));
            else if (rotationType == LogicElement_Sit.RotationType.Override_ActorRelative)
                rotation = rotation * Quaternion.Euler(LogicElement_Sit.__f_m_eulerRotation(self));
            LogicElement_Sit.FluxType fluxType = LogicElement_Sit.__f_m_fluxType(self);
            if (fluxType == LogicElement_Sit.FluxType.Jump) {
                FluxOp_Jump.Create(a_owner.Agent);
            } else if (fluxType == LogicElement_Sit.FluxType.MultiPoint) {
                Vector3 anchor = SingletonManager<GridManager>.Instance.GridToUnityWorldSpace(D_LevelPosition.__f_m_level(ref seatPos), World(ref seatPos));
                FluxOp_MultiPointJump.Create(a_owner.Agent, 0f, anchor, rotation, LogicElement_Sit.__f_m_fluxMultiPoints(self));
            }
            D_PosC.SetPosition(a_owner.Agent, seatPos, true, false, false);
            D_RotC.SetRotation(a_owner.Agent, rotation);
            if (NetworkState.IsOnlineCoopHost) {
                SingletonManager<ServerManager>.Instance.m_interpolator.ClearRotation(a_owner.Agent);
                SingletonManager<ServerManager>.Instance.m_interpolator.ClearVelocity(a_owner.Agent);
            }
            D_MoveC moveC = D_MoveC.Components.Get(a_owner.Agent);
            moveC.ClearMovement();
            D_MoveC.Components.Commit(moveC, true);
            a_success = true;
            return true;
        }

        // The agent is put on the nearest pathable cell a quarter of a cell in front of the seat (the action
        // position's heading, or its own when the position is gone), rotated and stopped.
        [Restores(SIT, "OnStand")]
        public static void Sit_OnStand<T>(LogicElement_Sit self, T a_owner) where T : ILogicOwner {
            D_ActionsC actionsC = D_ActionsC.Components.Get(a_owner.Owner);
            bool hasPosition = actionsC.Map.TryGetActivePosition(a_owner.SourceGUID, a_owner.Agent, out ActivePosition activePos);
            if (LogicElement_Sit.__f_m_attachTransform(self)) Actor.ClearVisualTransformAttach(a_owner.Agent);
            D_PosC posC = D_PosC.Components.Get(a_owner.Agent);
            D_LevelPosition agentPos = D_PosC.__f_m_levelPosition(ref posC);
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[D_LevelPosition.__f_m_level(ref agentPos).LevelIndex];
            Vector3 world = World(ref agentPos);
            Quaternion seatRotation;
            Vector3 heading;
            if (!hasPosition) {
                D_RotC agentRotC = D_RotC.Components.Get(a_owner.Agent);
                seatRotation = agentRotC.WorldRotation;
                heading = agentRotC.Heading;
            } else {
                seatRotation = actionsC.GetRotation(activePos.ID, out heading);
            }
            D_LevelPosition wanted = new D_LevelPosition(heading * 0.25f + world, D_LevelPosition.__f_m_level(ref agentPos));
            bool noActorsInCell = LogicElement_Sit.__f_m_standChecksNoActorsInCell(self);
            grid.TryGetNearestPathablePos(wanted, out D_LevelPosition standPos, PathFilter.WALKABLE, -1, null, noActorsInCell, -1, false,
                Array.Empty<Type>());
            D_RotC rotC = D_RotC.Components.Get(a_owner.Agent);
            Quaternion rotation;
            LogicElement_Sit.RotationType rotationType = LogicElement_Sit.__f_m_rotationType(self);
            if (rotationType == LogicElement_Sit.RotationType.Override_WorldAbsolute) {
                rotation = Quaternion.Euler(LogicElement_Sit.__f_m_eulerRotation(self));
            } else {
                rotation = rotC.Rotation;
                if (rotationType == LogicElement_Sit.RotationType.Override_ActorRelative)
                    rotation = seatRotation * Quaternion.Euler(LogicElement_Sit.__f_m_eulerRotation(self));
            }
            LogicElement_Sit.FluxType fluxType = LogicElement_Sit.__f_m_fluxType(self);
            if (fluxType == LogicElement_Sit.FluxType.Jump)
                FluxOp_Jump.Create(a_owner.Agent);
            else if (fluxType == LogicElement_Sit.FluxType.MultiPoint)
                FluxOp_MultiPointJump.Create(a_owner.Agent, 0f, World(ref standPos), rotation, LogicElement_Sit.__f_m_fluxMultiPoints(self));
            D_PosC.SetPosition(a_owner.Agent, standPos, true, false, false);
            D_RotC.SetRotation(a_owner.Agent, rotation);
            D_MoveC moveC = D_MoveC.Components.Get(a_owner.Agent);
            moveC.ClearMovement();
            D_MoveC.Components.Commit(moveC, true);
        }
    }
}
