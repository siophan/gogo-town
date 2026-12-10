using Core.Actors;
using Core.Cameras.Solvers;
using Core.Cinematics;
using Core.Cinematics.Events;
using Core.Commands;
using Core.Debugging;
using Core.Player;
using UnityEngine;
using Position = Core.Actors.Modules.PositionModule.Component;
using Look = Core.Cinematics.Events.CE_SetActorLookAt;

namespace GGT.Recovery.States
{
    public static class RestoredCinematicActorPoseCodex
    {
        [Restores("Core.Cinematics.CinematicEvent_PositionActor", "InternalTriggerEvent")]
        public static bool PositionActor(CinematicEvent_PositionActor step)
        {
            var actor = ActorManager.Instance.GetFirstActorOfType(step.ActorToPosition);
            var anchor = ActorManager.Instance.GetFirstActorOfType(step.PositionAnchorActorType);
            if (actor == null || anchor == null)
                Log.Error(LogFilters.Cinematic, string.Format("CinematicEvent_ExecuteAction: No actors found matching {0}",step.ActorToPosition),null);
            else if (Position.Components.TryGet(actor.Id,out var position) && Position.Components.TryGet(anchor.Id,out var target))
            {
                var placement = Position.__f_m_levelPosition(ref position);
                placement.Set(Position.__f_m_levelPosition(ref target).WorldPosition + step.Offset);
                Position.SetPosition(actor.Id,placement,true,false,false);
            }
            return true;
        }

        [Restores("Core.Cinematics.CinematicEvent_SetActorLookAt", ".ctor")]
        public static void InitializeStep(CinematicEvent_SetActorLookAt step) => step.m_heading = 180;

        [Restores("Core.Cinematics.Events.CE_SetActorLookAt", ".ctor")]
        public static void InitializeLook(Look look) => Look.__f_m_heading(look) = 180;

        [Restores("Core.Cinematics.Events.CE_SetActorLookAt", ".ctor")]
        public static void InitializeLook(Look look, ActorType actor, Look.LookAtType mode, ActorType target, int heading)
        {
            look.ActorToPosition = actor;
            Look.__f_m_lookAtType(look) = mode;
            look.LookAtActorType = target;
            Look.__f_m_heading(look) = heading;
        }

        [Restores("Core.Cinematics.CinematicEvent_SetActorLookAt", "GetEventInternal")]
        public static ICinematicEvent CreateLookEvent(CinematicEvent_SetActorLookAt step,CinematicController controller)
            => new Look(step.ActorToPosition,step.m_lookAtType,step.LookAtActorType,step.m_heading).GetEvent(controller);

        [Restores("Core.Cinematics.Events.CE_SetActorLookAt/Instance", "InternalTriggerEvent")]
        public static bool Face(Look.Instance instance)
        {
            var source = instance.Source;
            var actor = ActorManager.Instance.GetFirstActorOfType(source.ActorToPosition);
            if (actor == null)
            {
                Log.Error(LogFilters.Cinematic,string.Format("CinematicEvent_ExecuteAction: No actors found matching {0}",source.ActorToPosition),null);
                return true;
            }
            if (!Position.Components.TryGet(actor.Id,out var pos)) return true;
            Quaternion rotation;
            switch (Look.__f_m_lookAtType(source))
            {
                case Look.LookAtType.LOOK_AT_ACTOR_TYPE:
                    if (!source.LookAtActorType) return true;
                    var target = ActorManager.Instance.GetFirstActorOfType(source.LookAtActorType);
                    if (target == null || !Position.Components.TryGet(target.Id,out var other)) return true;
                    var direction = other.GridWorldPosition - pos.GridWorldPosition;
                    direction.y = 0f;
                    direction.Normalize();
                    rotation = Quaternion.LookRotation(direction,Vector3.up);
                    break;
                case Look.LookAtType.HEADING:
                    rotation = Quaternion.Euler(0f,Look.__f_m_heading(source),0f);
                    if (Look.__f_m_cameraRelative(source) && actor.Id >= 1 && actor.Id <= 4 &&
                        PlayerManager.Instance.TryGetActorIdToLocalWrapper(actor.Id,out var wrapper) &&
                        wrapper.m_cameraModule.Solver.ActiveSolver is OrbitCameraPreferences.Solver orbit)
                    {
                        var towardActor = pos.GridWorldPosition - pos.ToGridSpace(orbit.GetPosition());
                        towardActor.y = 0f;
                        if (towardActor.sqrMagnitude > 0.0001f)
                            rotation = Quaternion.LookRotation(towardActor.normalized,Vector3.up) * rotation;
                    }
                    break;
                default:
                    return true;
            }
            CMD_LookAt.Run(PlayerManager.Instance.LocalPrimaryPlayer.Id,actor.Id,rotation);
            return true;
        }
    }
}
