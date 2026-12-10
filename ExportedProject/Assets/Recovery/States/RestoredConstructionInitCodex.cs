using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Assets;
using Core.Grids;
using Core.Level;
using Core.Level.InitData;
using UnityEngine;
using Position = Core.Actors.Modules.PositionModule.Component;
using Footprint = Core.Actors.Modules.FootprintModule.Component;
using Construction = Core.Actors.Types.ConstructionActorType.Component;
using Storage = Core.Actors.Modules.Interaction.StorageModule.Component;

namespace GGT.Recovery.States
{
    public static class RestoredConstructionInitCodex
    {
        [Restores("Core.Level.InitData.ConstructionInitData", "PreApply")]
        public static void PreApply(ConstructionInitData self, LevelData.ActorData targetData,
            LevelData.Level level, out bool ignoreDefaultCreate)
        {
            ignoreDefaultCreate = false;
            if (!ConstructionInitData.__f_m_isUnderConstruction(self))
            {
                return;
            }

            var point = new Vector3(targetData.Position.x, 0f, targetData.Position.y);
            float height = GridManager.Instance.SampleFloorHeight(level, point);
            var position = new Position.LevelPosition(
                new Vector3(targetData.Position.x, height, targetData.Position.y), level);
            var type = AssetManager.Instance.GetAssetWithName<ConstructionActorType>("ActorType_Construction", false);
            var actor = ActorManager.Instance.CreateActorWithPosition(
                type, position, -1, null, "", -1, true, true, false, 0);
            actor.StaticUID = targetData.InstanceUID;

            FootprintModule.Components.TryGet(actor.Id, out Footprint footprint);
            footprint.SetCustomFootprint(targetData.Data);
            FootprintModule.Components.Commit(footprint, true);

            Construction.Components.TryGet(actor.Id, out Construction construction);
            construction.Target = (PropActorType)targetData.Data;
            Construction.Components.Commit(construction, true);

            if (Storage.Components.TryGetInChildren(actor.Id, out Storage storage, out int storageId))
            {
                foreach (var ingredient in construction.Target.ConstructionCost)
                {
                    int count = Mathf.CeilToInt(ingredient.Quantity * ConstructionInitData.__f_m_storedResourcePercent(self));
                    for (int index = 0; index < count; index++)
                    {
                        var item = ActorManager.Instance.CreateActorWithPosition(
                            ingredient.Item, position, -1, null, "", -1, false, false, false, 0);
                        Storage.Add(storageId, item.Id);
                    }
                }
            }

            PositionModule.Components.TryGet(actor.Id, out Position currentPosition);
            GridManager.Instance.MoveActor(actor.ActorType, level, level, actor.Id,
                ref currentPosition, ref footprint, false);
            ignoreDefaultCreate = true;
        }
    }
}
