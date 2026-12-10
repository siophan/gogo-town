using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Serialization;
using Core.ToolActions;

namespace GGT.Recovery.States
{
    public static class RestoredSaveDropToolRepairCodex
    {
        [Restores("Core.Serialization.RepairOperations", "DropTool")]
        public static void DropTool(int toolActorId)
        {
            RequireStore(ToolModule.Components);
            ToolModule.Component tool = ToolModule.Components.Get(toolActorId);
            Actor.DetachChild(toolActorId, false, false);
            RequireStore(PositionModule.Components);
            PositionModule.Component position = PositionModule.Components.Get(toolActorId);
            position.ResampleY(false);
            RequireStore(PositionModule.Component.Components);
            PositionModule.Component.Components.Commit(position, true);
            tool.InteractorId = 0;
            tool.State = ToolModule.ToolState.NONE;
            RequireStore(ToolModule.Component.Components);
            ToolModule.Component.Components.Commit(tool, true);
        }

        [Restores("Core.Serialization.RepairOperations", "DropTool")]
        public static void DropTool(int interactorId, int toolActorId)
        {
            RepairOperations.DropTool(toolActorId);
            RequireStore(ToolInteractorModule.Component.Components);
            ToolInteractorModule.Component interactor = ToolInteractorModule.Component.Components.Get(interactorId);
            interactor.ToolActorId = 0;
            RequireStore(ToolInteractorModule.Component.Components);
            ToolInteractorModule.Component.Components.Commit(interactor, true);
        }

        [Restores("Core.Serialization.RepairOperations", "DropToolIfNoMap")]
        public static void DropToolIfNoMap(ToolActorType toolType)
        {
            ActionMapProviderModule provider = toolType.GetModule<ActionMapProviderModule>();
            if (provider == null)
            {
                return;
            }
            var actionMap = provider.ActionMap;
            using (UnityEngine.Pool.ListPool<int>.Get(out List<int> actorIds))
            {
                RequireStore(ToolInteractorModule.Components);
                ToolInteractorModule.Components.GetActors(actorIds);
                foreach (int actorId in actorIds)
                {
                    RequireStore(ActionMapModule.Components);
                    if (!ComponentCollection<ActionMapModule.Component>.__f_s_actorIdToComponent()
                        .TryGetValue(actorId, out ActionMapModule.Component maps))
                    {
                        continue;
                    }
                    if (ToolUtils.IsHoldingTool(actorId, toolType, out int toolActorId)
                        && !maps.HasMap(actionMap))
                    {
                        RepairOperations.DropTool(actorId, toolActorId);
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
