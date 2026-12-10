using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Spawning;
using Core.Calendar;
using Core.GameLogic;
using Core.GameLogic.Logic.Comparisons;
using Core.GameLogic.Queries.Elements;
using Core.Managers;
using Core.Recipes;
using Core.Sim.Systems;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Native: Recovery/isil-annotated/{CanCollect,CanInterrupt,HasOnlyJustSpawned,HasTag,IsActorOfType,IsRecipeIngredient,
    // IsRecipeOutput,StatCondition}.txt. EvaluateInternal<T> is shared generic code; a_owner members are reached through rgctx.
    public static class R7GameLogicAQueries
    {
        const string NS = "Core.GameLogic.Queries.Elements.";

        [Restores(NS + "CanCollect", ".ctor")]
        public static void CanCollect_Ctor(CanCollect self) { }

        // Loose items (no parent) for FromGround; items in a storage the agent may withdraw from for FromStorage.
        [Restores(NS + "CanCollect", "EvaluateInternal")]
        public static bool CanCollect_EvaluateInternal<T>(CanCollect self, T a_owner, int a_actor) where T : ILogicOwner
        {
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actor, out Actor actor);
            foreach (CanCollect.ECollectFlags flag in Enum.GetValues(typeof(CanCollect.ECollectFlags)))
            {
                if ((CanCollect.__f_m_flags(self) & flag) != flag) continue;
                if (flag == CanCollect.ECollectFlags.FromGround)
                {
                    if (Actor.__f_m_parentId(actor) > 0) continue;
                    return true;
                }
                if (flag != CanCollect.ECollectFlags.FromStorage) continue;
                if (Actor.__f_m_parentId(actor) <= 0) continue;
                if (!StorageModule.Component.Components.TryGet(Actor.__f_m_parentId(actor), out StorageModule.Component storageC)) continue;
                // approx: the rgctx call is read as ILogicOwner.Agent (same call shape as LogicElement_LocateFreeResource.CanCollect)
                if (storageC.CanAgentWithdraw(a_owner.Agent)) return true;
            }
            return false;
        }

        [Restores(NS + "CanInterrupt", ".ctor")]
        public static void CanInterrupt_Ctor(CanInterrupt self) { }

        [Restores(NS + "CanInterrupt", "get_Text")]
        public static string CanInterrupt_get_Text(CanInterrupt self) =>
            "Can Interrupt" + (self.MustHaveFreeHands ? " (Must Have Free Hands)" : "");

        [Restores(NS + "CanInterrupt", "EvaluateInternal")]
        public static bool CanInterrupt_EvaluateInternal<T>(CanInterrupt self, T a_owner, int a_actor) where T : ILogicOwner
        {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actor, out Actor _)) return false;
            if (!ActionsModule.Component.Components.TryGet(a_actor, out ActionsModule.Component _)) return false;
            if (self.MustHaveFreeHands && HoldModule.Component.GetHeldActor(a_actor) > 0) return false;
            return LogicSystem.CanInterrupt(a_actor);
        }

        [Restores(NS + "HasOnlyJustSpawned", ".ctor")]
        public static void HasOnlyJustSpawned_Ctor(HasOnlyJustSpawned self) { }

        [Restores(NS + "HasOnlyJustSpawned", "get_Text")]
        public static string HasOnlyJustSpawned_get_Text(HasOnlyJustSpawned self) =>
            string.Format("Spawned at least {0} minutes ago", HasOnlyJustSpawned.__f_m_timeSinceSpawn(self));

        // Arrived (in game minutes) less than m_timeSinceSpawn minutes ago.
        [Restores(NS + "HasOnlyJustSpawned", "EvaluateInternal")]
        public static bool HasOnlyJustSpawned_EvaluateInternal<T>(HasOnlyJustSpawned self, T a_owner, int a_actor) where T : ILogicOwner
        {
            if (!SpawnedActorComponent.Components.TryGet(a_actor, out SpawnedActorComponent spawnedC)) return false;
            CalendarManager calendar = SingletonManager<CalendarManager>.Instance;
            int arrival = (int)Math.Floor(spawnedC.ArrivalTime.TotalTimeInSeconds / calendar.m_data.SecondsPerMinute);
            double now = SingletonManager<CalendarManager>.Instance.m_time.TotalTimeInSeconds;
            int nowMinutes = (int)Math.Floor(now / SingletonManager<CalendarManager>.Instance.m_data.SecondsPerMinute);
            return HasOnlyJustSpawned.__f_m_timeSinceSpawn(self) + arrival < nowMinutes;
        }

        [Restores(NS + "HasTag", ".ctor")]
        public static void HasTag_Ctor(HasTag self) { }

        [Restores(NS + "HasTag", "EvaluateInternal")]
        public static bool HasTag_EvaluateInternal<T>(HasTag self, T a_owner, int a_actor) where T : ILogicOwner
        {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actor, out Actor actor)) return false;
            ActorType type = Actor.__f_m_actorType(actor);
            if ((object)type == null) return false;
            return type.m_tags.Contains(HasTag.__f_m_tag(self));
        }

        [Restores(NS + "IsActorOfType", ".ctor")]
        public static void IsActorOfType_Ctor(IsActorOfType self) { }

        [Restores(NS + "IsActorOfType", "EvaluateInternal")]
        public static bool IsActorOfType_EvaluateInternal<T>(IsActorOfType self, T a_owner, int a_actor) where T : ILogicOwner
        {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actor, out Actor actor)) return false;
            Type actorType = Actor.__f_m_actorType(actor).GetType();
            // approx: native reads TypeRef.m_type directly; the restored TypeRef resolves it lazily in get_Type
            Type wanted = IsActorOfType.__f_m_ref(self).Type;
            if (actorType == wanted) return true;
            return actorType.IsSubclassOf(wanted);
        }

        [Restores(NS + "IsRecipeIngredient", ".ctor")]
        public static void IsRecipeIngredient_Ctor(IsRecipeIngredient self) { }

        // Items not already inside the owner that one of the owner's managed recipes still needs.
        [Restores(NS + "IsRecipeIngredient", "EvaluateInternal")]
        public static bool IsRecipeIngredient_EvaluateInternal<T>(IsRecipeIngredient self, T a_owner, int a_actor) where T : ILogicOwner
        {
            // approx: the three rgctx calls on a_owner are read as ILogicOwner.Owner (the recipe inventory lives on the owner)
            int actorParent = Actor.GetParentActor(a_actor);
            if (actorParent == Actor.GetParentActor(a_owner.Owner)) return false;
            InventoryModuleBase<Recipe>.Component inventoryC = InventoryModuleBase<Recipe>.Components.Get(a_owner.Owner);
            foreach (KeyValuePair<int, Recipe> slot in InventoryModuleBase<Recipe>.Component.__f_m_slots(ref inventoryC))
            {
                if (!inventoryC.IsSlotManaged(slot.Key)) continue;
                if (slot.Value.IsPotentialIngredient(a_owner.Owner, a_actor)) return true;
            }
            return false;
        }

        [Restores(NS + "IsRecipeOutput", ".ctor")]
        public static void IsRecipeOutput_Ctor(IsRecipeOutput self) { }

        // The item sits in a storage whose parent has a managed recipe producing the item's type.
        [Restores(NS + "IsRecipeOutput", "EvaluateInternal")]
        public static bool IsRecipeOutput_EvaluateInternal<T>(IsRecipeOutput self, T a_owner, int a_actor) where T : ILogicOwner
        {
            int parent = Actor.GetParentActor(a_actor);
            if (parent == a_actor) return false;
            int maker = Actor.GetParentActor(parent);
            if (!InventoryModuleBase<Recipe>.Components.TryGetInChildren(maker, out InventoryModuleBase<Recipe>.Component inventoryC, out int _)) return false;
            ActorComponent actorC = ActorComponent.Components.Get(a_actor);
            ActorType itemType = actorC.Type;
            foreach (KeyValuePair<int, Recipe> slot in InventoryModuleBase<Recipe>.Component.__f_m_slots(ref inventoryC))
            {
                if (!inventoryC.IsSlotManaged(slot.Key)) continue;
                if (slot.Value.m_output == itemType) return true;
            }
            return false;
        }

        [Restores(NS + "StatCondition", ".ctor")]
        public static void StatCondition_Ctor(StatCondition self) { }

        [Restores(NS + "StatCondition", "get_Text")]
        public static string StatCondition_get_Text(StatCondition self)
        {
            string stat = self.Stat != null ? self.Stat.name : "null";
            return string.Format("{0} {1} {2}%", stat, self.Percent.ComparisonType, self.Percent.Target);
        }

        // Raw stat value against the percentage of the raw cap.
        [Restores(NS + "StatCondition", "EvaluateInternal")]
        public static bool StatCondition_EvaluateInternal<T>(StatCondition self, T a_owner, int a_actor) where T : ILogicOwner
        {
            if (!StatModule.Component.Components.TryGet(a_actor, out StatModule.Component statC)) return false;
            int raw = statC.GetRawStatValue(self.Stat, false);
            int cap = statC.GetCap(self.Stat, true); // inlined natively
            int threshold = Mathf.FloorToInt(cap * self.Percent.Target);
            return FloatComparison.Compare(self.Percent.ComparisonType, raw, threshold);
        }
    }
}
