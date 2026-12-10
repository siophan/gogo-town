using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Permissions;
using Core.Actors.Schedules;

namespace GGT.Recovery.States
{
    public static class RestoredOwnerScheduleRepairCodex
    {
        [Restores("Core.Actors.Modules.OwnerScheduleModule", "ProcessSchedulesFromChildren")]
        public static void ProcessChildren(bool apply, int rootActor, int targetActor)
        {
            int actorId = targetActor == -1 ? rootActor : targetActor;
            if (!ActorManager.Instance.m_actors.TryGetValue(actorId, out Actor actor))
            {
                return;
            }

            foreach (int childId in Actor.__f_m_children(actor))
            {
                if (!ActorManager.Instance.m_actors.TryGetValue(childId, out Actor child))
                {
                    continue;
                }

                OwnerScheduleModule module = Actor.__f_m_actorType(child).GetModule<OwnerScheduleModule>();
                if (module != null)
                {
                    module.Process(apply, rootActor);
                }
                OwnerScheduleModule.ProcessSchedulesFromChildren(apply, rootActor, childId);
            }
        }

        [Restores("Core.Actors.Modules.OwnerScheduleModule", "Process")]
        public static void ProcessOwner(OwnerScheduleModule self, bool apply, int actorId)
        {
            var collection = OwnerModule.Component.Components;
            if (collection == null)
            {
                throw new NullReferenceException();
            }
            if (!ComponentCollection<OwnerModule.Component>.__f_s_actorIdToComponent()
                .TryGetValue(actorId, out OwnerModule.Component owner))
            {
                return;
            }

            foreach (var slot in OwnerModule.Component.__f_m_managedSlots(ref owner))
            {
                if (slot.Value <= 0)
                {
                    continue;
                }

                OwnerModule.OwnerSlot definition = owner.Source.GetSlot(slot.Key);
                self.Process(apply, slot.Value, definition.Definition.Value);
            }
        }

        [Restores("Core.Actors.Modules.OwnerScheduleModule", "Process")]
        public static void ProcessActor(OwnerScheduleModule self, bool apply, int actorId, PermissionsDef permissions)
        {
            foreach (OwnerScheduleModule.OwnerSchedule entry in OwnerScheduleModule.__f_m_schedules(self))
            {
                if ((UnityEngine.Object)entry.ApplyToPermissions != (UnityEngine.Object)permissions)
                {
                    continue;
                }

                if (apply)
                {
                    ActorSchedule.Component.InjectSchedule(actorId, entry.InjectedSchedule, false);
                }
                else
                {
                    ActorSchedule.Component.RemoveInjectedSchedule(actorId, entry.InjectedSchedule);
                }
            }
        }
    }
}
