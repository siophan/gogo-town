using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Data;
using Core.Grids;
using Core.Managers.Common;
using Core.Sim.Systems;
using Unity.Profiling;
using UnityEngine;
using Construction = Core.Actors.Types.ConstructionActorType.Component;
using Footprint = Core.Actors.Modules.FootprintModule.Component;
using Position = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States
{
    public static class RestoredConstructionSystemCodex
    {
        private const string Type = "Core.Sim.Systems.ConstructionSystem";

        [Restores(Type, ".ctor")]
        public static void Ctor(ConstructionSystem self)
        {
            ConstructionSystem.__f_m_tempActorCache(self) = new List<int>();
            // The original base call is retained; replace its exported null name.
            SimSystem.__bf_Id(self) = "Construction";
            self.ProfileMarker = new ProfilerMarker("Construction System");
        }

        [Restores(Type, "TickInternal")]
        public static void TickInternal(ConstructionSystem self)
        {
            self.Data.ActorCache.Clear();
            Construction.Components.GetActors(self.Data.ActorCache);
            foreach (int actorId in self.Data.ActorCache)
            {
                self.ProcessConstruction(actorId);
            }
        }

        [Restores(Type, "ProcessConstruction")]
        public static void ProcessConstruction(ConstructionSystem self, int actorId)
        {
            var construction = Construction.Components.Get(actorId);
            switch (construction.State)
            {
                case Construction.EState.Init:
                    self.CaptureConstructionStorage(ref construction);
                    if (construction.CanBegin)
                    {
                        construction.State = Construction.EState.CollectResources;
                    }
                    else
                    {
                        construction.State = Construction.EState.Pending;
                        DisabledActors.DisableActor(construction.StorageActor, true);
                        FootprintCollisionModifierModule.Component.ApplyColliderOverride(construction.StorageActor, false);
                    }
                    Construction.Components.Commit(construction, true);
                    return;

                case Construction.EState.Pending:
                    if (!construction.CanBegin)
                    {
                        return;
                    }
                    DisabledActors.EnableActor(construction.StorageActor, true);
                    FootprintCollisionModifierModule.Component.ApplyColliderOverride(construction.StorageActor, true);
                    construction.State = Construction.EState.CollectResources;
                    Construction.Components.Commit(construction, true);
                    return;

                case Construction.EState.CollectResources:
                    if (!self.AreAllResourcesAdded(construction))
                    {
                        return;
                    }
                    construction.State = Construction.EState.BenchesComplete;
                    Construction.Components.Commit(construction, true);
                    self.ConsumeResources(ref construction);
                    Construction.Components.Commit(construction, true);
                    return;

                case Construction.EState.InteractWithBenches:
                case Construction.EState.ReadyToComplete:
                    return;

                case Construction.EState.BenchesComplete:
                    if (FootprintModule.Components.TryGet(actorId, out var footprint)
                        && PositionModule.Components.TryGet(actorId, out var position))
                    {
                        ConstructionSystem.__f_m_tempActorCache(self).Clear();
                        GridManager.Instance.GetActorsAtFootprint(
                            Position.__f_m_levelPosition(ref position), footprint.Footprint,
                            ref ConstructionSystem.__f_m_tempActorCache(self));
                        for (int index = ConstructionSystem.__f_m_tempActorCache(self).Count - 1; index >= 0; index--)
                        {
                            int otherId = ConstructionSystem.__f_m_tempActorCache(self)[index];
                            if (ActorManager.Instance.m_actors.TryGetValue(otherId, out var other)
                                && GridManager.CanBootActor(ConstructionSystem.__f_m_tempActorCache(self)[index], actorId)
                                && !GridManager.Instance.TryBootActor(ConstructionSystem.__f_m_tempActorCache(self)[index], actorId))
                            {
                                continue;
                            }
                            ConstructionSystem.__f_m_tempActorCache(self).RemoveAt(index);
                        }
                        if (ConstructionSystem.__f_m_tempActorCache(self).Count > 0)
                        {
                            return;
                        }
                    }
                    construction.SetUnderConstruction();
                    Construction.Components.Commit(construction, true);
                    FootprintCollisionModifierModule.Component.ApplyColliderOverride(actorId, true);
                    return;

                case Construction.EState.UnderConstruction_Up:
                    if (construction.TimeRemaining.TryTick(TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime)))
                    {
                        construction.State = Construction.EState.UnderConstruction_Wait;
                        construction.TimeRemaining.SetTimeRemaining(construction.ConstructionDuration);
                    }
                    Construction.Components.Commit(construction, true);
                    return;

                case Construction.EState.UnderConstruction_Wait:
                    if (construction.TimeRemaining.TryTick(TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime)))
                    {
                        construction.State = Construction.EState.ReadyToComplete;
                        self.SpawnConstructionRibbon(construction);
                    }
                    Construction.Components.Commit(construction, true);
                    return;

                case Construction.EState.UnderConstruction_Down:
                    if (construction.TimeRemaining.TryTick(TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime)))
                    {
                        ActorManager.Instance.DestroyActor(actorId, false);
                    }
                    return;

                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(Type, "SpawnConstructionRibbon")]
        public static void SpawnConstructionRibbon(ConstructionSystem self, Construction construction)
        {
            var actors = GlobalVariableManager.Get<GlobalVars_Actors>();
            var position = PositionModule.Components.Get(construction.ActorId);
            // This original lookup is retained even though the result is unused.
            FootprintModule.Components.Get(construction.ActorId);
            ActorManager.Instance.CreateActorWithPosition(
                actors.ConstructionRibbon_1x1,
                Position.__f_m_levelPosition(ref position),
                construction.ActorId,
                actor =>
                {
                    if (!construction.Target.HasModule<FootprintModule>(out var source)
                        || !FootprintModule.Components.TryGet(actor.Id, out var footprint))
                    {
                        return;
                    }
                    RectInt bounds = FootprintModule.GetBounds(source.GridFootprint, true);
                    var cells = new List<Vector2Int>();
                    for (int y = bounds.yMin; y < bounds.yMax; y++)
                    {
                        for (int x = bounds.xMin; x < bounds.xMax; x++)
                        {
                            cells.Add(new Vector2Int(x, y));
                        }
                    }
                    footprint.SetCustomFootprint(cells);
                    footprint.Commit(true);
                },
                "", -1, false, false, false, 0);
        }
    }
}
