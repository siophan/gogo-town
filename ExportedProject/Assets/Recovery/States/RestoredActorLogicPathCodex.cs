using System;
using Core.Actors;
using Core.Actors.Components;
using Core.Debugging;
using Core.GameLogic.Variables;
using Core.Types;

namespace GGT.Recovery.States
{
    public static class RestoredActorLogicPathCodex
    {
        private const string Target = "Core.Actors.Components.ActorLogicAgentHelper";

        private static Actor FindActor(VariablePath path, int id)
        {
            if (ActorManager.Instance.FindChildWithName(id, path.ActorName, true, out var actor))
                return actor;
            throw new Exception(string.Format("Unable to find child with name {0} on {1}", path.ActorName, id));
        }

        [Restores(Target, "TryResolveComponent")]
        public static bool TryResolveComponent<TComponent>(VariablePath path, int id, out TComponent component, out int actorId)
            where TComponent : IActorComponent, new()
        {
            var actor = FindActor(path, id);
            var prototype = ComponentCache.Get<TComponent>();
            if (prototype.TryGetInChildren(actor.Id, out var found, out actorId))
            {
                component = (TComponent)found;
                return true;
            }
            component = default;
            return false;
        }

        [Restores(Target, "ResolveCommand")]
        public static T ResolveCommand<T>(VariablePath path, int id, T fallback)
        {
            var actor = FindActor(path, id);
            // Original unqualified component names resolve against the game's DWC.Core assembly.
            var type = typeof(Actor).Assembly.GetType(path.Component) ?? Type.GetType(path.Component);
            var component = ComponentCache.Get(type);
            if (!component.TryGet(actor.Id))
                Log.Error(LogFilters.Actors, string.Format("Unable to find {0} on {1}", path.Component, actor), null);
            return component.GetValue(path.Command, fallback);
        }
    }
}
