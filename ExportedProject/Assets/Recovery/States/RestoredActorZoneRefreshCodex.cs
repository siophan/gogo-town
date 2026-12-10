using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Events;
using Core.Grids;
using Core.Tools.Extensions;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredActorZoneRefreshCodex
    {
        [Restores("Core.Actors.Actor", "RefreshZones")]
        public static void RefreshZones(Actor self, bool triggerEvent)
        {
            Actor.__f_m_zonesDirty(self) = false;
            var components = FootprintModule.Components;
            if (components == null || ComponentCollection<FootprintModule.Component>.__f_s_actorIdToComponent() == null)
            {
                throw new NullReferenceException();
            }
            if (!components.Has(Actor.__f_m_id(self)))
            {
                return;
            }
            Actor.__f_m_prevZones(self).Clear();
            ListExtensions.AddAll(Actor.__f_m_prevZones(self), Actor.__f_m_zones(self));
            Actor.__f_m_zones(self).Clear();
            ZonedPropActorType.GetZones(Actor.__f_m_id(self), true, ref Actor.__f_m_zones(self));
            if (triggerEvent && Actor.__f_m_actorType(self) is PropActorType)
            {
                GlobalEvents.OnPropZonesChanged?.Invoke(Actor.__f_m_id(self), Actor.__f_m_prevZones(self), Actor.__f_m_zones(self));
            }
        }

        [Restores("Core.Actors.Types.ZonedPropActorType", "GetZones")]
        public static void GetZones(int actorId, bool includeLinkedZones, ref HashSet<int> zones)
        {
            var footprints = FootprintModule.Components;
            if (footprints == null || ComponentCollection<FootprintModule.Component>.__f_s_actorIdToComponent() == null)
            {
                throw new NullReferenceException();
            }
            var footprint = footprints.Get(actorId);
            var positions = PositionModule.Components;
            if (positions == null || ComponentCollection<PositionModule.Component>.__f_s_actorIdToComponent() == null)
            {
                throw new NullReferenceException();
            }
            var position = positions.Get(actorId);
            var levelPosition = PositionModule.Component.__f_m_levelPosition(ref position);
            var level = PositionModule.Component.LevelPosition.__f_m_level(ref levelPosition);
            var grid = GridManager.Instance.m_indexToGrid[level.LevelIndex];
            if (grid == null)
            {
                return;
            }
            Vector3 world = levelPosition.WorldPosition;
            var origin = new Vector2Int(
                Mathf.Clamp(Mathf.FloorToInt(world.x), 0, grid.Width - 1),
                Mathf.Clamp(Mathf.FloorToInt(world.z), 0, grid.Height - 1));
            foreach (Vector2Int offset in footprint.Footprint)
            {
                ZonedPropActorType.GetZonesAtPosition(origin + offset, level, includeLinkedZones, ref zones, false);
            }
        }
    }
}
