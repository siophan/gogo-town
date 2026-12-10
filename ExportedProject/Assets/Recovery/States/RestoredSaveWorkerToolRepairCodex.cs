using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Assets;
using Core.Serialization;
using Core.ToolActions;

namespace GGT.Recovery.States
{
    public static class RestoredSaveWorkerToolRepairCodex
    {
        [Restores("Core.ToolActions.ToolUtils", "IsHoldingTool")]
        public static bool IsHoldingTool(int actorId, ToolActorType toolType, out int toolActorId)
        {
            toolActorId = -1;
            RequireStore(ToolInteractorModule.Component.Components);
            if (!ComponentCollection<ToolInteractorModule.Component>.__f_s_actorIdToComponent()
                .TryGetValue(actorId, out ToolInteractorModule.Component interactor)
                || interactor.ToolActorId <= 0)
            {
                return false;
            }
            if (!ActorManager.Instance.m_actors.TryGetValue(interactor.ToolActorId, out Actor tool))
            {
                return false;
            }

            // Native exposes the found ID even when its type does not match or the actor value is null.
            toolActorId = interactor.ToolActorId;
            return (UnityEngine.Object)Actor.__f_m_actorType(tool) == (UnityEngine.Object)toolType;
        }

        [Restores("Core.Serialization.RepairOperations", "RepairWorkerTools_Always")]
        public static void RepairWorkerTools()
        {
            var tools = new List<ToolActorType>
            {
                AssetManager.Instance.GetAssetWithName<ToolActorType>("ActorType_Tool_Blower", false),
                AssetManager.Instance.GetAssetWithName<ToolActorType>("ActorType_Tool_Chainsaw", false),
                AssetManager.Instance.GetAssetWithName<ToolActorType>("ActorType_Tool_Cleaner", false),
                AssetManager.Instance.GetAssetWithName<ToolActorType>("ActorType_Tool_Drill", false),
                AssetManager.Instance.GetAssetWithName<ToolActorType>("ActorType_Tool_FishingRod", false),
                AssetManager.Instance.GetAssetWithName<ToolActorType>("ActorType_Tool_HoseNozzle", false),
                AssetManager.Instance.GetAssetWithName<ToolActorType>("ActorType_Tool_Trimmer", false)
            };
            foreach (ToolActorType tool in tools)
            {
                RepairOperations.RepairWorkerTools_Always(tool);
            }
        }

        [Restores("Core.Serialization.RepairOperations", "RepairWorkerTools_Always")]
        public static void RepairWorkerTool(ToolActorType toolType)
        {
            ActionMapProviderModule provider = toolType.GetModule<ActionMapProviderModule>();
            if (provider == null)
            {
                return;
            }
            var actionMap = provider.ActionMap;
            using (ThreadSafeListPool<int>.Get(out List<int> actorIds))
            {
                var interactors = ToolInteractorModule.Components;
                RequireStore(interactors);
                interactors.GetActors(actorIds);
                foreach (int actorId in actorIds)
                {
                    if (actorId >= 1 && actorId <= 4)
                    {
                        continue;
                    }

                    RequireStore(ActionMapModule.Components);
                    if (!ComponentCollection<ActionMapModule.Component>.__f_s_actorIdToComponent()
                        .TryGetValue(actorId, out ActionMapModule.Component maps))
                    {
                        continue;
                    }
                    if (ToolUtils.IsHoldingTool(actorId, toolType, out int heldToolId))
                    {
                        continue;
                    }
                    if ((UnityEngine.Object)maps.ActiveActionMapInfo.Map != (UnityEngine.Object)actionMap
                        || heldToolId != maps.ActiveActionMapInfo.Provider)
                    {
                        continue;
                    }
                    if (ActorManager.Instance.m_actors.TryGetValue(maps.ActiveActionMapInfo.Provider, out Actor tool)
                        && (UnityEngine.Object)Actor.__f_m_actorType(tool) != (UnityEngine.Object)toolType)
                    {
                        continue;
                    }

                    maps.PopMap(actionMap);
                    ActionMapModule.Component.__f_m_pendingActionMap(ref maps) = maps.ActiveActionMapInfo.Map;
                    ActionMapModule.Component.__f_m_pendingActionMapId(ref maps) = maps.ActiveActionMapInfo.Provider;
                    maps.Commit(true);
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
