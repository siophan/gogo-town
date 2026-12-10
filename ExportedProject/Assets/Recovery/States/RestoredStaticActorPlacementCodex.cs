using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Grids;
using Core.Grids.Expandable;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Level;
using UnityEngine;
using Position = Core.Actors.Modules.PositionModule.Component;

namespace GGT.Recovery.States
{
    public static class RestoredStaticActorPlacementCodex
    {
        [Restores("Core.Level.LevelData/DataElement`1","get_ActorType")]
        public static ActorType SourceType<T>(LevelData.DataElement<T> source) where T : ActorType => source.Data;

        [Restores("Core.Grids.Expandable.ExpandableGrid`1","get_DefaultValue")]
        public static T DefaultValue<T>(ExpandableGrid<T> grid) =>
            ExpandableGrid<T>.__f_m_hasDefaultValue(grid) ? ExpandableGrid<T>.__f_m_defaultValue(grid) : default;

        [Restores("Core.Grids.Expandable.ExpandableGrid`1","GetFilledPoints")]
        public static int FilledPoints<T>(ExpandableGrid<T> grid, List<Vector2Int> points, bool ignoreDefault)
        {
            points.Clear();
            for (int i = 0; i < grid.Cells.Count; i++)
            {
                var cell = grid.Cells[i];
                if (cell.Filled && (ignoreDefault || !cell.Data.Equals(grid.DefaultValue)))
                    points.Add(grid.Cells[i].Coords);
            }
            return points.Count;
        }

        [Restores("Core.Actors.ActorManager","LoadLevel_Post")]
        public static void LoadActors(ActorManager manager, LevelData levelData, LevelData.Level level, GridManager.Grid grid)
        {
            foreach (var source in levelData.m_actorData)
            {
                if (manager.m_deletedSourceActors.Contains(source.InstanceUID)) continue;
                if (!manager.GetActorWithStaticUID(source.InstanceUID, out var actor))
                    manager.CreateNewActor(source, level);
                else if (!manager.m_touchedSourceActors.Contains(source.InstanceUID) && !(source.ActorType is AgentActorType))
                    ActorManager.ApplyActorData(actor, source, level);
            }
            foreach (var source in levelData.m_zoneData)
            {
                if (manager.m_deletedSourceActors.Contains(source.InstanceUID)) continue;
                if (!manager.GetActorWithStaticUID(source.InstanceUID, out var zone))
                {
                    manager.CreateNewZoneActor(source, level);
                    continue;
                }
                if (!ActorComponent.Components.TryGet(zone.Id, out var state) || state.IsModified) continue;
                var cells = new List<Vector2Int>();
                source.Coordinates.GetFilledPoints(cells, true);
                FootprintModule.Component.Components.TryGet(zone.Id, out var footprint);
                FootprintModule.Component.__f_m_customFootprint(ref footprint) = cells;
                FootprintModule.Component.__f_m_hasCustomFootprint(ref footprint) = true;
                FootprintModule.Component.Components.Commit(footprint, true);
            }
        }

        [Restores("Core.Actors.ActorManager","ApplyActorData")]
        public static void Apply(Actor actor, LevelData.ActorData source, LevelData.Level level)
        {
            var prop = actor.ActorType as PropActorType;
            if (prop) prop.ClearTerrainPlacement(actor.Id, true);
            int heading = (int)source.Heading;
            if (heading != 0 && actor.ActorType.CanRotate && FootprintModule.Component.Components.TryGet(actor.Id, out var footprint))
            {
                footprint.LocalRotation = heading;
                footprint.UpdateRotation();
                footprint.Commit(true);
                RotationModule.Component.SetRotation(actor.Id, Quaternion.Euler(0f, heading, 0f));
            }
            var origin = new Vector3(source.Position.x, 0f, source.Position.y);
            Position.SetPosition(actor.Id, new Position.LevelPosition(origin, level), false, true, true);
            if (prop) prop.RefreshTerrainPlacement(actor.Id, true);
            if (VehicleModule.Component.Components.TryGet(actor.Id, out var vehicle) && (vehicle.InitialPositionSet || vehicle.InitialRotationSet))
            {
                vehicle.InitialPositionSet = false;
                vehicle.InitialRotationSet = false;
                vehicle.Commit(true);
            }
        }
    }
}
