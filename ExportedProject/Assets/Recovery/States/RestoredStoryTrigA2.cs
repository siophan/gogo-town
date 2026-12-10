using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Wander;
using Core.Audio;
using Core.Debugging;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Player;
using Core.Recipes;
using Core.Sim.Systems;
using Core.Story;
using Core.Story.Elements.Triggers;
using UnityEngine;
using CommonData = Core.Story.StoryElementBase.CommonData;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using RecipeInv = Core.Actors.Modules.InventoryModuleBase<Core.Recipes.Recipe>.Component;

namespace GGT.Recovery.States
{
    // Story trigger elements A..G, second part: ClearHeldItems, ClearRecipes, ClearWanderTarget, CreateActor.
    // Native evidence: Recovery/isil-annotated/StoryElement_Trigger_*.txt; branch / argument details checked with objdis.
    public static class RestoredStoryTrigA2
    {
        const string NS = "Core.Story.Elements.Triggers.";
        const string HELD = NS + "StoryElement_Trigger_ClearHeldItems";
        const string RECIPES = NS + "StoryElement_Trigger_ClearRecipes";
        const string WANDER = NS + "StoryElement_Trigger_ClearWanderTarget";
        const string CREATE = NS + "StoryElement_Trigger_CreateActor";

        // ---------------- ClearHeldItems ----------------

        [Restores(HELD, ".ctor")]
        public static void ClearHeldItems_Ctor(StoryElement_Trigger_ClearHeldItems self) { }

        // native inlines ClearVehicle, ClearTools and ClearHeldItems into the loop (same bodies as the methods below)
        [Restores(HELD, "ExecuteInternal")]
        public static void ClearHeldItems_ExecuteInternal(StoryElement_Trigger_ClearHeldItems self, StoryExecutor a_executor, CommonData a_data)
        {
            foreach (int playerId in PlayerManager.Instance.ActiveActorIds)
            {
                self.ClearVehicle(playerId);
                self.ClearStorage(playerId);
                self.ClearPersonalTool(playerId);
                self.ClearTools(playerId);
                self.ClearHeldItems(playerId);
            }
            a_executor.CompleteElement(self, true);
        }

        [Restores(HELD, "ClearVehicle")]
        public static void ClearHeldItems_ClearVehicle(StoryElement_Trigger_ClearHeldItems self, int a_playerId)
        {
            if (!VehicleDriverModule.Component.Components.TryGet(a_playerId, out VehicleDriverModule.Component driver)) return;
            // inlined IsDriverOrPassenger
            if (!VehicleDriverModule.Component.__f_m_isDriving(ref driver) && !VehicleDriverModule.Component.__f_m_isPassenger(ref driver)) return;
            int vehicle = driver.VehicleActorId;
            VehicleSystem.DetachDriver(a_playerId, false, true, true);
            ActorManager.Instance.DestroyActor(vehicle, false);
        }

        [Restores(HELD, "ClearStorage")]
        public static void ClearHeldItems_ClearStorage(StoryElement_Trigger_ClearHeldItems self, int a_playerId)
        {
            if (!StorageModule.Component.Components.TryGet(a_playerId, out StorageModule.Component storage)) return;
            using (ThreadSafeListPool<int>.Get(out List<int> items))
            {
                foreach (int item in storage.StoredItems.Values)
                    items.Add(item);
                StorageModule.Component.DropAll(a_playerId, false);
                foreach (int item in items)
                    ActorManager.Instance.DestroyActor(item, false); // inlined natively
            }
        }

        [Restores(HELD, "ClearPersonalTool")]
        public static void ClearHeldItems_ClearPersonalTool(StoryElement_Trigger_ClearHeldItems self, int a_playerId)
        {
            if (!PersonalItemModule.Component.Components.TryGet(a_playerId, out PersonalItemModule.Component personal)) return;
            int tool = personal.StoredToolId;
            if (!ActorManager.Instance.m_actors.TryGetValue(tool, out Actor _)) return; // inlined TryGetActor
            personal.StoredToolId = 0;
            personal.Commit(true);
            ActorManager.Instance.DestroyActor(tool, false);
        }

        [Restores(HELD, "ClearTools")]
        public static void ClearHeldItems_ClearTools(StoryElement_Trigger_ClearHeldItems self, int a_playerId)
        {
            if (!ToolInteractorModule.Component.Components.TryGet(a_playerId, out ToolInteractorModule.Component interactor)) return;
            int tool = interactor.ToolActorId;
            if (tool <= 0) return;
            ToolInteractorModule.Component.DropTool(a_playerId, false);
            ActorManager.Instance.DestroyActor(tool, false);
        }

        [Restores(HELD, "ClearHeldItems")]
        public static void ClearHeldItems_ClearHeldItems(StoryElement_Trigger_ClearHeldItems self, int a_playerId)
        {
            if (!HoldModule.Component.Components.TryGet(a_playerId, out HoldModule.Component hold)) return;
            int held = hold.HeldActorId;
            if (held <= 0) return;
            Actor.DetachChild(held, false, false);
            hold.HeldActorId = -1;
            hold.Commit(true);
            ActorManager.Instance.DestroyActor(held, false);
        }

        // ---------------- ClearRecipes ----------------

        [Restores(RECIPES, ".ctor")]
        public static void ClearRecipes_Ctor(StoryElement_Trigger_ClearRecipes self) { }

        [Restores(RECIPES, "ExecuteInternal")]
        public static void ClearRecipes_ExecuteInternal(StoryElement_Trigger_ClearRecipes self, StoryExecutor a_executor, CommonData a_data)
        {
            int actor = ActorManager.Instance.GetActorWithStaticID(StoryElement_Trigger_ClearRecipes.__f_m_actor(self).StaticTarget);
            if (actor > 0 && InventoryModuleHelper.TryGetRecipeInventory(actor, out RecipeInv inventory)
                && RecipeInv.__f_m_slots(ref inventory) != null)
            {
                using (ThreadSafeListPool<int>.Get(out List<int> slots))
                {
                    foreach (KeyValuePair<int, Recipe> pair in RecipeInv.__f_m_slots(ref inventory))
                        slots.Add(pair.Key);
                    foreach (int slot in slots)
                        inventory.EquipItem(slot, 1, null);
                    inventory.Commit(true);
                }
            }
            a_executor.CompleteElement(self, true);
        }

        // ---------------- ClearWanderTarget ----------------

        [Restores(WANDER, ".ctor")]
        public static void ClearWanderTarget_Ctor(StoryElement_Trigger_ClearWanderTarget self)
        {
            StoryElement_Trigger_ClearWanderTarget.__f_m_npcTarget(self) = new VariableActor.Ref();
            StoryElement_Trigger_ClearWanderTarget.__f_m_wanderTarget(self) = new VariableActor.Ref();
        }

        [Restores(WANDER, "ExecuteInternal")]
        public static void ClearWanderTarget_ExecuteInternal(StoryElement_Trigger_ClearWanderTarget self, StoryExecutor a_executor, CommonData a_data)
        {
            int npc = StoryElement_Trigger_ClearWanderTarget.__f_m_npcTarget(self).GetValue(a_executor);       // inlined natively
            int target = StoryElement_Trigger_ClearWanderTarget.__f_m_wanderTarget(self).GetValue(a_executor); // inlined natively
            if (npc > 0)
            {
                if (StoryElement_Trigger_ClearWanderTarget.__f_m_clearAll(self))
                {
                    WanderModule.Component.ClearAllWanderTargets(npc);
                }
                else if (target > 0 && WanderModule.Component.Components.TryGet(npc, out WanderModule.Component wander))
                {
                    if (wander.ClearWanderTarget(target))
                        wander.Commit(true);
                }
            }
            a_executor.CompleteElement(self, true);
        }

        // ---------------- CreateActor ----------------

        [Restores(CREATE, ".ctor")]
        public static void CreateActor_Ctor(StoryElement_Trigger_CreateActor self)
        {
            StoryElement_Trigger_CreateActor.__f_m_actorOut(self) = new VariableActor.Ref();
            StoryElement_Trigger_CreateActor.__f_m_targetPosition(self) = new VariableActor.Ref();
            StoryElement_Trigger_CreateActor.__f_m_heading(self) = 180;
        }

        [Restores(CREATE, "get_ElementEditorDescription")]
        public static string CreateActor_get_ElementEditorDescription(StoryElement_Trigger_CreateActor self)
        {
            ActorType type = StoryElement_Trigger_CreateActor.__f_m_actorType(self);
            return "Spawn " + (type != null ? type.name : "Null");
        }

        [Restores(CREATE, "ExecuteInternal")]
        public static void CreateActor_ExecuteInternal(StoryElement_Trigger_CreateActor self, StoryExecutor a_executor, CommonData a_data)
        {
            if (self.TryGetPosition(a_executor, out LevelPosition position))
            {
                Actor actor = ActorManager.Instance.CreateActorWithPosition(StoryElement_Trigger_CreateActor.__f_m_actorType(self), position,
                    -1, null, "", -1, false, false, false, 0);
                int id = Actor.__f_m_id(actor);
                RotationModule.Component.SetRotation(id, Quaternion.Euler(0f, StoryElement_Trigger_CreateActor.__f_m_heading(self), 0f));
                a_executor.Blackboard.SetValue<int>(VariableRef.__f_m_guid(StoryElement_Trigger_CreateActor.__f_m_actorOut(self)), Actor.__f_m_id(actor));
                self.TriggerEffects(position);
            }
            a_executor.CompleteElement(self, true);
        }

        [Restores(CREATE, "TryGetPosition")]
        public static bool CreateActor_TryGetPosition(StoryElement_Trigger_CreateActor self, StoryExecutor a_executor, out LevelPosition a_position)
        {
            a_position = default;
            int actor;
            PositionModule.Component position;
            switch (StoryElement_Trigger_CreateActor.__f_m_mode(self))
            {
                case StoryElement_Trigger_CreateActor.EMode.Variable:
                    actor = StoryElement_Trigger_CreateActor.__f_m_targetPosition(self).GetValue(a_executor); // inlined natively
                    if (actor < 0)
                    {
                        Log.Error("StoryElement_Trigger_CreateActor: Unable to resolve target position", null);
                        return false;
                    }
                    if (!PositionModule.Component.Components.TryGet(actor, out position))
                        break;
                    a_position = PositionModule.Component.__f_m_levelPosition(ref position);
                    GridHelper.GetSafePosition(a_position, out LevelPosition safe, PathFilter.PLAYER);
                    a_position = safe;
                    return true;
                case StoryElement_Trigger_CreateActor.EMode.LevelRef:
                    actor = ActorManager.Instance.GetActorWithStaticID(StoryElement_Trigger_CreateActor.__f_m_levelRef(self).StaticTarget);
                    if (actor == -1)
                    {
                        Log.Error("StoryElement_Trigger_CreateActor: Unable to resolve level ref", null);
                        return false;
                    }
                    if (!PositionModule.Component.Components.TryGet(actor, out position))
                        break;
                    a_position = PositionModule.Component.__f_m_levelPosition(ref position);
                    return true;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            Log.Error(string.Format("StoryElement_Trigger_CreateActor: Actor {0} does not have a position module", actor), null);
            return false;
        }

        [Restores(CREATE, "TriggerEffects")]
        public static void CreateActor_TriggerEffects(StoryElement_Trigger_CreateActor self, LevelPosition a_position)
        {
            if (!self.WithEffects) return;
            GridManager.Grid grid = GridManager.Instance.m_indexToGrid[a_position.Level.LevelIndex];
            if (grid == null) return;
            Vector3 position = GridHelper.GridToUnityWorldSpace(grid, a_position.WorldPosition); // inlined natively
            if (self.m_teleportFXPrefab != null)
                GenericPooling.GetParticleObjectFromPool(self.m_teleportFXPrefab, position, Quaternion.identity, true, 1);
            if (self.m_teleportSound != null)
                AudioManager.Instance.TriggerSoundPositional(position, self.m_teleportSound, true, false);
        }
    }
}
