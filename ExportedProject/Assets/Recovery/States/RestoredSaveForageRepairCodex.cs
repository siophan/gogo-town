using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Sim.Systems;

namespace GGT.Recovery.States
{
    public static class RestoredSaveForageRepairCodex
    {
        [Restores("Core.Serialization.RepairOperations", "RepairBrokenForage_Always")]
        public static void RepairBrokenForage()
        {
            using (ThreadSafeListPool<int>.Get(out List<int> actorIds))
            {
                var components = ForageModule.Component.Components;
                RequireStore(components);
                components.GetActors(actorIds);
                foreach (int actorId in actorIds)
                {
                    components = ForageModule.Component.Components;
                    RequireStore(components);
                    ForageModule.Component forage = components.Get(actorId);
                    if (forage.Count < forage.Total || forage.Total == 0)
                    {
                        continue;
                    }
                    if (ForageModule.__f_m_onEmptyBehaviour(forage.Source) != ForageModule.EBehaviour.Destroy)
                    {
                        continue;
                    }

                    // Keep native missing-store failures ahead of the old lazy-allocation adapter.
                    RequireStore(LogicComponent.Components);
                    if (!LogicSystem.IsAnythingInteractingWith(actorId))
                    {
                        ActorManager.Instance.DestroyActor(actorId, false);
                    }
                }
            }
        }

        private static void RequireStore<T>(ComponentCollection<T> collection) where T : struct, IActorComponent
        {
            if (collection == null || ComponentCollection<T>.__f_s_actorIdToComponent() == null)
            {
                throw new NullReferenceException();
            }
        }
    }
}
