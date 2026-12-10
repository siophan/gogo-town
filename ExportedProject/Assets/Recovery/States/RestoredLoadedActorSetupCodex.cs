using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Debugging;

namespace GGT.Recovery.States
{
    public static class RestoredLoadedActorSetupCodex
    {
        const string Manager="Core.Actors.ActorManager";

        [Restores(Manager,"InitLoadedActors")]
        public static void InitializeAll(ActorManager self)
        {
            foreach(var actor in self.m_actors.Values) self.InitLoadedActor(actor);
        }

        [Restores(Manager,"AddActorComponent")]
        public static void AddComponent(ActorManager self,ActorType type,int id)
        {
            if(!ActorComponent.Components.Has(id))
                ActorComponent.Components.Add(id,new ActorComponent(type,id),false,false);
        }

        [Restores(Manager,"InitLoadedActor")]
        public static void Initialize(ActorManager self,Actor actor)
        {
            var type=actor.ActorType;
            self.AddActorComponent(type,actor.Id);
            actor.ActorType.Init(actor);
            self.RegisterActorType(actor.ActorType,actor);
            using(ThreadSafeListPool<Actor>.Get(out List<Actor> processed))
            {
                foreach(var module in type.m_modules)
                {
                    if(!module.CreateActor || !self.FindChildWithName(actor.Id,module.Id,false,out var child)) continue;
                    if(processed.Contains(child))
                        Log.Error(string.Format("Error, FindChildWithName has returned an actor that we have already processed: {0}, {1}",actor,module.Id),null,null);
                    self.AddActorComponent(child.ActorType,child.Id);
                    module.Init(child);
                    processed.Add(child);
                }
                actor.RegisterEventListeners();
            }
        }

        [Restores(Manager,"InitNetworkLoadedActor")]
        public static void InitializeNetwork(ActorManager self,Actor actor) => self.InitLoadedActor(actor);

        [Restores(Manager,"NetworkAddActor")]
        public static void AddNetwork(ActorManager self,Actor actor)
        {
            self.AddActor(actor);
            self.AddActorComponent(actor.ActorType,actor.Id);
        }
    }
}
